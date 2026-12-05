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
    [Authorize(Roles = "Patient,Admin")]
    public class PatientController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PatientController(AppDbContext context)
        {
            _context = context;
        }

        // جلب Patient_ID للمريض المسجل دخوله حالياً من التوكن
        private async Task<int?> GetCurrentPatientIdAsync()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                           ?? User.FindFirstValue("sub");

            if (int.TryParse(userIdClaim, out int userId))
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.User_ID == userId);
                if (patient != null) return patient.Patient_ID;
            }

            // احتياط في حال الدخول بحساب Admin للتجربة
            var firstPat = await _context.Patients.FirstOrDefaultAsync();
            return firstPat?.Patient_ID;
        }

        // 1. جلب الملف الشخصي + المواعيد + السجلات + الوصفات + الفحوصات الخاصة بالمريض فقط
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetMyDashboard()
        {
            var patientId = await GetCurrentPatientIdAsync();
            if (patientId == null) return NotFound(new { message = "لم يتم العثور على ملف المريض." });

            var patient = await _context.Patients.FindAsync(patientId);

            var appointments = await _context.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Where(a => a.Patient_ID == patientId)
                .OrderByDescending(a => a.SlotDateTime)
                .Select(a => new
                {
                    a.Appointment_ID,
                    Date = a.SlotDateTime.ToString("yyyy-MM-dd"),
                    Time = a.SlotDateTime.ToString("hh:mm tt"),
                    DoctorName = a.Doctor.User.Username,
                    Specialty = a.Doctor.Specialty,
                    a.Status
                })
                .ToListAsync();

            var records = await _context.MedicalRecords
                .Include(r => r.Doctor).ThenInclude(d => d.User)
                .Where(r => r.Patient_ID == patientId)
                .OrderByDescending(r => r.EncounterDate)
                .Select(r => new
                {
                    r.Record_ID,
                    Date = r.EncounterDate.ToString("yyyy-MM-dd"),
                    DoctorName = r.Doctor.User.Username,
                    r.ClinicalNotes,
                    r.ApprovedAISummary,
                    Prescriptions = _context.Prescriptions
                        .Where(p => p.Record_ID == r.Record_ID)
                        .Select(p => new { p.MedicationDetails, p.Dosage, p.Duration })
                        .ToList(),
                    LabTests = _context.LaboratoryTests
                        .Where(l => l.Record_ID == r.Record_ID)
                        .Select(l => new { l.TestType, l.ResultValue, Date = l.TestDate.ToString("yyyy-MM-dd") })
                        .ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                profile = new { patient!.FullName, patient.Gender, patient.Phone, patient.Address },
                appointments,
                records
            });
        }

        // 2. جلب قائمة الأطباء المفعّلين للحجز
        [HttpGet("doctors")]
        public async Task<IActionResult> GetDoctors()
        {
            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Where(d => d.User.Role == "Doctor")
                .Select(d => new { d.Doctor_ID, Name = d.User.Username, d.Specialty })
                .ToListAsync();

            return Ok(doctors);
        }

        // 3. عرض الأوقات المتاحة لطبيب في تاريخ محدد (30 دقيقة)
        [HttpGet("available-slots")]
        public async Task<IActionResult> GetAvailableSlots([FromQuery] int doctorId, [FromQuery] DateTime date)
        {
            var allSlots = new List<DateTime>();
            var startTime = date.Date.AddHours(9);
            for (int i = 0; i < 16; i++)
                allSlots.Add(startTime.AddMinutes(i * 30));

            var bookedTimes = await _context.Appointments
                .Where(a => a.Doctor_ID == doctorId && a.SlotDateTime.Date == date.Date && a.Status != "Canceled")
                .Select(a => a.SlotDateTime)
                .ToListAsync();

            var available = allSlots
                .Where(slot => !bookedTimes.Any(b => b.Hour == slot.Hour && b.Minute == slot.Minute))
                .Select(slot => new
                {
                    dateTime = slot.ToString("yyyy-MM-ddTHH:mm:ss"),
                    timeLabel = slot.ToString("hh:mm tt")
                });

            return Ok(available);
        }

        // 4. حجز موعد جديد للمريض
        [HttpPost("appointments")]
        public async Task<IActionResult> BookMyAppointment([FromBody] PatientBookRequest request)
        {
            var patientId = await GetCurrentPatientIdAsync();
            if (patientId == null) return BadRequest(new { message = "لم يتم العثور على ملف المريض." });

            bool isTaken = await _context.Appointments.AnyAsync(a =>
                a.Doctor_ID == request.DoctorId &&
                a.SlotDateTime == request.SlotDateTime &&
                a.Status != "Canceled");

            if (isTaken)
                return Conflict(new { message = "عذراً، هذا الموعد لم يعد متاحاً." });

            var appointment = new Appointment
            {
                Patient_ID = patientId.Value,
                Doctor_ID = request.DoctorId,
                SlotDateTime = request.SlotDateTime,
                Status = "Scheduled"
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم حجز موعدك بنجاح." });
        }

        // 5. إلغاء موعد قادم يخص المريض فقط
        [HttpPatch("appointments/{id}/cancel")]
        public async Task<IActionResult> CancelMyAppointment(int id)
        {
            var patientId = await GetCurrentPatientIdAsync();
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Appointment_ID == id && a.Patient_ID == patientId);

            if (appointment == null)
                return NotFound(new { message = "الموعد غير موجود." });

            if (appointment.Status != "Scheduled")
                return BadRequest(new { message = "لا يمكن إلغاء هذا الموعد في حالته الحالية." });

            appointment.Status = "Canceled";
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم إلغاء الموعد بنجاح." });
        }
    }

    public record PatientBookRequest(int DoctorId, DateTime SlotDateTime);
}