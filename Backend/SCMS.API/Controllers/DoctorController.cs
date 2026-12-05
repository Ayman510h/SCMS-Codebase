using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCMS.API.Data;
using SCMS.API.Models;

namespace SCMS.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Doctor,Admin")]
    public class DoctorController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DoctorController(AppDbContext context)
        {
            _context = context;
        }

        // دالة مساعدة لجلب Doctor_ID للطبيب المسجل دخوله حالياً من التوكن
        private async Task<int?> GetCurrentDoctorIdAsync()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) 
                           ?? User.FindFirstValue("sub");

            if (int.TryParse(userIdClaim, out int userId))
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.User_ID == userId);
                if (doctor != null) return doctor.Doctor_ID;
            }

            // احتياط في حال الدخول بحساب Admin للتجربة
            var firstDoc = await _context.Doctors.FirstOrDefaultAsync();
            return firstDoc?.Doctor_ID;
        }

        // 1. جلب مواعيد الطبيب لليوم (أو كل المرضى)
        [HttpGet("my-appointments")]
        public async Task<IActionResult> GetMyAppointments([FromQuery] DateTime? date)
        {
            var doctorId = await GetCurrentDoctorIdAsync();
            if (doctorId == null) return BadRequest(new { message = "لم يتم العثور على ملف الطبيب." });

            var targetDate = (date ?? DateTime.Today).Date;

            var appointments = await _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.Doctor_ID == doctorId && a.SlotDateTime.Date == targetDate)
                .OrderBy(a => a.SlotDateTime)
                .Select(a => new
                {
                    a.Appointment_ID,
                    a.Patient_ID,
                    PatientName = a.Patient.FullName,
                    Gender = a.Patient.Gender,
                    Phone = a.Patient.Phone,
                    Time = a.SlotDateTime.ToString("hh:mm tt"),
                    a.Status
                })
                .ToListAsync();

            return Ok(appointments);
        }

        // 2. جلب الملف الطبي الكامل لمريض محدد (السجلات + الوصفات + الفحوصات)
        [HttpGet("patient-history/{patientId}")]
        public async Task<IActionResult> GetPatientHistory(int patientId)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null) return NotFound(new { message = "المريض غير موجود." });

            var records = await _context.MedicalRecords
                .Include(r => r.Doctor).ThenInclude(d => d.User)
                .Where(r => r.Patient_ID == patientId)
                .OrderByDescending(r => r.EncounterDate)
                .Select(r => new
                {
                    r.Record_ID,
                    Date = r.EncounterDate.ToString("yyyy-MM-dd HH:mm"),
                    DoctorName = r.Doctor.User.Username,
                    r.ClinicalNotes,
                    r.ApprovedAISummary,
                    Prescriptions = _context.Prescriptions
                        .Where(p => p.Record_ID == r.Record_ID)
                        .Select(p => new { p.Prescription_ID, p.MedicationDetails, p.Dosage, p.Duration })
                        .ToList(),
                    LabTests = _context.LaboratoryTests
                        .Where(l => l.Record_ID == r.Record_ID)
                        .Select(l => new { l.Test_ID, l.TestType, l.ResultValue, Date = l.TestDate.ToString("yyyy-MM-dd") })
                        .ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                patient = new { patient.Patient_ID, patient.FullName, patient.Gender, patient.Phone, patient.DateOfBirth },
                records
            });
        }

        // 3. إنشاء سجل طبي جديد (تشخيص وملاحظات سريرية)
        [HttpPost("records")]
        public async Task<IActionResult> CreateMedicalRecord([FromBody] CreateRecordRequest request)
        {
            var doctorId = await GetCurrentDoctorIdAsync();
            if (doctorId == null) return BadRequest(new { message = "لم يتم العثور على ملف الطبيب." });

            var record = new MedicalRecord
            {
                Patient_ID = request.PatientId,
                Doctor_ID = doctorId.Value,
                EncounterDate = DateTime.UtcNow,
                ClinicalNotes = request.ClinicalNotes.Trim()
            };

            _context.MedicalRecords.Add(record);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم حفظ السجل الطبي بنجاح.", recordId = record.Record_ID });
        }

        // 4. إصدار وصفة إلكترونية مرتبطة بسجل طبي
        [HttpPost("prescriptions")]
        public async Task<IActionResult> AddPrescription([FromBody] CreatePrescriptionRequest request)
        {
            var doctorId = await GetCurrentDoctorIdAsync();
            if (doctorId == null) return BadRequest(new { message = "لم يتم العثور على ملف الطبيب." });

            var prescription = new Prescription
            {
                Record_ID = request.RecordId,
                Doctor_ID = doctorId.Value,
                MedicationDetails = request.MedicationDetails.Trim(),
                Dosage = request.Dosage.Trim(),
                Duration = request.Duration.Trim()
            };

            _context.Prescriptions.Add(prescription);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم إصدار الوصفة الإلكترونية بنجاح." });
        }

        // 5. طلب فحص مختبر أو إدخال نتيجته
        [HttpPost("lab-tests")]
        public async Task<IActionResult> AddLabTest([FromBody] CreateLabTestRequest request)
        {
            var test = new LaboratoryTest
            {
                Patient_ID = request.PatientId,
                Record_ID = request.RecordId,
                TestType = request.TestType.Trim(),
                ResultValue = string.IsNullOrWhiteSpace(request.ResultValue) ? "Pending" : request.ResultValue.Trim(),
                TestDate = DateTime.UtcNow
            };

            _context.LaboratoryTests.Add(test);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم تسجيل فحص المختبر بنجاح." });
        }

        // 6. تحديث نتيجة فحص مختبر سابق
        [HttpPatch("lab-tests/{testId}")]
        public async Task<IActionResult> UpdateLabResult(int testId, [FromBody] UpdateLabResultRequest request)
        {
            var test = await _context.LaboratoryTests.FindAsync(testId);
            if (test == null) return NotFound(new { message = "الفحص غير موجود." });

            test.ResultValue = request.ResultValue.Trim();
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم تحديث نتيجة الفحص بنجاح." });
        }
    }

    public record CreateRecordRequest(int PatientId, string ClinicalNotes);
    public record CreatePrescriptionRequest(int RecordId, string MedicationDetails, string Dosage, string Duration);
    public record CreateLabTestRequest(int PatientId, int RecordId, string TestType, string? ResultValue);
    public record UpdateLabResultRequest(string ResultValue);
}