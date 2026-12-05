using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCMS.API.Data;
using SCMS.API.Models;
using SCMS.API.Services;

namespace SCMS.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Doctor,Admin")]
    public class DoctorController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ClinicalIntelligenceService _aiService;
        private readonly AuditService _audit;

        public DoctorController(AppDbContext context, ClinicalIntelligenceService aiService, AuditService audit)
        {
            _context = context;
            _aiService = aiService;
            _audit = audit;
        }

        private int GetCurrentUserId()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return int.TryParse(idStr, out int id) ? id : 1;
        }

        private async Task<int?> GetCurrentDoctorIdAsync()
        {
            int userId = GetCurrentUserId();
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.User_ID == userId);
            if (doctor != null) return doctor.Doctor_ID;

            var firstDoc = await _context.Doctors.FirstOrDefaultAsync();
            return firstDoc?.Doctor_ID;
        }

        // 1. جلب مواعيد الطبيب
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

        // 2. جلب الملف الطبي الكامل مع تحليل المختبر الذكي
        [HttpGet("patient-history/{patientId}")]
        public async Task<IActionResult> GetPatientHistory(int patientId)
        {
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null) return NotFound(new { message = "المريض غير موجود." });

            var rawRecords = await _context.MedicalRecords
                .Include(r => r.Doctor).ThenInclude(d => d.User)
                .Where(r => r.Patient_ID == patientId)
                .OrderByDescending(r => r.EncounterDate)
                .ToListAsync();

            var records = new List<object>();
            foreach (var r in rawRecords)
            {
                var prescriptions = await _context.Prescriptions
                    .Where(p => p.Record_ID == r.Record_ID)
                    .Select(p => new { p.Prescription_ID, p.MedicationDetails, p.Dosage, p.Duration })
                    .ToListAsync();

                var labs = await _context.LaboratoryTests
                    .Where(l => l.Record_ID == r.Record_ID)
                    .ToListAsync();

                var analyzedLabs = labs.Select(l =>
                {
                    var analysis = _aiService.AnalyzeLabResult(l.TestType, l.ResultValue);
                    return new
                    {
                        l.Test_ID,
                        l.TestType,
                        l.ResultValue,
                        Date = l.TestDate.ToString("yyyy-MM-dd"),
                        IsAbnormal = analysis.IsAbnormal,
                        ClinicalAlert = analysis.AlertMessage
                    };
                });

                records.Add(new
                {
                    r.Record_ID,
                    Date = r.EncounterDate.ToString("yyyy-MM-dd HH:mm"),
                    DoctorName = r.Doctor.User.Username,
                    r.ClinicalNotes,
                    r.ApprovedAISummary,
                    Prescriptions = prescriptions,
                    LabTests = analyzedLabs
                });
            }

            return Ok(new
            {
                patient = new { patient.Patient_ID, patient.FullName, patient.Gender, patient.Phone, patient.DateOfBirth },
                records
            });
        }

        // 3. إنشاء سجل طبي جديد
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

            await _audit.LogActionAsync(GetCurrentUserId(), $"Created MedicalRecord #{record.Record_ID} for Patient #{request.PatientId}");
            return Ok(new { message = "تم حفظ السجل الطبي بنجاح.", recordId = record.Record_ID });
        }

        // 4. توليد مسودة ملخص بالذكاء الاصطناعي (Draft) دون حفظها إلا بعد موافقة الطبيب
        [HttpPost("records/{recordId}/generate-ai-summary")]
        public async Task<IActionResult> GenerateAiDraft(int recordId)
        {
            var record = await _context.MedicalRecords.FindAsync(recordId);
            if (record == null) return NotFound(new { message = "السجل الطبي غير موجود." });

            string draft = _aiService.GenerateClinicalSummaryDraft(record.ClinicalNotes);
            return Ok(new { draft });
        }

        // 5. اعتماد الطبيب للملخص وحفظه في ApprovedAISummary (Human-in-the-Loop)
        [HttpPatch("records/{recordId}/approve-ai-summary")]
        public async Task<IActionResult> ApproveAiSummary(int recordId, [FromBody] ApproveSummaryRequest request)
        {
            var record = await _context.MedicalRecords.FindAsync(recordId);
            if (record == null) return NotFound(new { message = "السجل الطبي غير موجود." });

            record.ApprovedAISummary = request.ApprovedSummary.Trim();
            await _context.SaveChangesAsync();

            await _audit.LogActionAsync(GetCurrentUserId(), $"Approved AI Summary for Record #{recordId}");
            return Ok(new { message = "تم اعتماد وحفظ ملخص الذكاء الاصطناعي بنجاح." });
        }

        // 6. إصدار وصفة إلكترونية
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

            await _audit.LogActionAsync(GetCurrentUserId(), $"Issued Prescription for Record #{request.RecordId}");
            return Ok(new { message = "تم إصدار الوصفة الإلكترونية بنجاح." });
        }

        // 7. تسجيل فحص مختبر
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
    }

    public record CreateRecordRequest(int PatientId, string ClinicalNotes);
    public record ApproveSummaryRequest(string ApprovedSummary);
    public record CreatePrescriptionRequest(int RecordId, string MedicationDetails, string Dosage, string Duration);
    public record CreateLabTestRequest(int PatientId, int RecordId, string TestType, string? ResultValue);
}