using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCMS.API.Data;
using SCMS.API.Models;

namespace SCMS.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Receptionist,Admin")]
    public class ReceptionController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReceptionController(AppDbContext context)
        {
            _context = context;
        }

        // 1. البحث عن مريض بالاسم أو الهاتف
        [HttpGet("patients")]
        public async Task<IActionResult> SearchPatients([FromQuery] string? search)
        {
            var query = _context.Patients.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p => p.FullName.Contains(search) || p.Phone.Contains(search));
            }

            var patients = await query
                .OrderByDescending(p => p.Patient_ID)
                .Select(p => new
                {
                    p.Patient_ID,
                    p.FullName,
                    p.Gender,
                    p.Phone,
                    DateOfBirth = p.DateOfBirth.ToString("yyyy-MM-dd")
                })
                .ToListAsync();

            return Ok(patients);
        }

        // 2. تسجيل مريض جديد + إنشاء حساب دخول للمريض
        [HttpPost("patients")]
        public async Task<IActionResult> RegisterPatient([FromBody] RegisterPatientRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم مستخدم مسبقاً." });

            var user = new User
            {
                Username = request.Username.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "Patient",
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var patient = new Patient
            {
                User_ID = user.User_ID,
                FullName = request.FullName.Trim(),
                DateOfBirth = request.DateOfBirth,
                Gender = request.Gender,
                Phone = request.Phone.Trim()
            };

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم تسجيل المريض وإنشاء حسابه بنجاح.", patientId = patient.Patient_ID });
        }

        // 3. جلب قائمة الأطباء المفعّلين
        [HttpGet("doctors")]
        public async Task<IActionResult> GetActiveDoctors()
        {
            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Where(d => d.User.IsActive)
                .Select(d => new
                {
                    d.Doctor_ID,
                    Name = d.User.Username,
                    d.Specialty
                })
                .ToListAsync();

            return Ok(doctors);
        }

        // 4. جلب المواعيد المحجوزة لطبيب في يوم محدد
        [HttpGet("booked-slots")]
        public async Task<IActionResult> GetBookedSlots([FromQuery] int doctorId, [FromQuery] DateTime date)
        {
            var bookedTimes = await _context.Appointments
                .Where(a => a.Doctor_ID == doctorId && a.SlotDateTime.Date == date.Date && a.Status != "Canceled")
                .Select(a => a.SlotDateTime.ToString("HH:mm"))
                .ToListAsync();

            return Ok(bookedTimes);
        }

        // 5. حجز موعد جديد + حساب نسبة احتمال الغياب (No-Show Risk Prediction)
        [HttpPost("appointments")]
        public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentRequest request)
        {
            if (request.SlotDateTime.Minute != 0 && request.SlotDateTime.Minute != 30)
                return BadRequest(new { message = "يجب أن يكون الموعد بفواصل 30 دقيقة (مثال: 09:00 أو 09:30)." });

            bool isTaken = await _context.Appointments.AnyAsync(a =>
                a.Doctor_ID == request.DoctorId &&
                a.SlotDateTime == request.SlotDateTime &&
                a.Status != "Canceled");

            if (isTaken)
                return Conflict(new { message = "عذراً، هذا الموعد محجوز مسبقاً لهذا الطبيب!" });

            // حساب درجة خطورة الغياب (No-Show Risk Score) من 0.0 إلى 1.0
            var pastAppointments = await _context.Appointments
                .Where(a => a.Patient_ID == request.PatientId && a.Status != "Scheduled")
                .ToListAsync();

            double riskScore = 0.15; // نسبة أساسية للمريض الجديد (15%)
            if (pastAppointments.Count > 0)
            {
                int noShowCount = pastAppointments.Count(a => a.Status == "No-Show");
                riskScore = Math.Round((double)noShowCount / pastAppointments.Count, 2);
                if (riskScore < 0.10) riskScore = 0.10;
            }
            // المواعيد الصباحية الباكرة (9:00) أو نهاية الدوام (16:00+) تزيد الاحتمال قليلاً
            if (request.SlotDateTime.Hour == 9 || request.SlotDateTime.Hour >= 16)
                riskScore = Math.Min(0.95, Math.Round(riskScore + 0.10, 2));

            var appointment = new Appointment
            {
                Patient_ID = request.PatientId,
                Doctor_ID = request.DoctorId,
                SlotDateTime = request.SlotDateTime,
                Status = "Scheduled",
                NoShowRiskScore = riskScore
            };

            try
            {
                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();
                return Ok(new { message = $"تم حجز الموعد بنجاح (نسبة احتمال الغياب المتوقعة: {(int)(riskScore * 100)}%)." });
            }
            catch (DbUpdateException)
            {
                return Conflict(new { message = "تعارض في الموعد: تم حجز هذه الفترة للتو." });
            }
        }

        // 6. عرض جدول المواعيد اليومي (Daily Roster) مع مؤشر خطورة الغياب
        [HttpGet("roster")]
        public async Task<IActionResult> GetDailyRoster([FromQuery] DateTime? date)
        {
            var targetDate = (date ?? DateTime.Today).Date;

            var roster = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Where(a => a.SlotDateTime.Date == targetDate)
                .OrderBy(a => a.SlotDateTime)
                .Select(a => new
                {
                    a.Appointment_ID,
                    Time = a.SlotDateTime.ToString("hh:mm tt"),
                    PatientName = a.Patient.FullName,
                    PatientPhone = a.Patient.Phone,
                    DoctorName = a.Doctor.User.Username,
                    Specialty = a.Doctor.Specialty,
                    a.Status,
                    NoShowRiskPercent = (int)((a.NoShowRiskScore ?? 0.15) * 100)
                })
                .ToListAsync();

            return Ok(roster);
        }

        // 7. تحديث حالة الموعد
        [HttpPatch("appointments/{id}/status")]
        public async Task<IActionResult> UpdateAppointmentStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            var validStatuses = new[] { "Scheduled", "Completed", "Canceled", "No-Show" };
            if (!validStatuses.Contains(request.Status))
                return BadRequest(new { message = "حالة الموعد غير صالحة." });

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null) return NotFound(new { message = "الموعد غير موجود." });

            appointment.Status = request.Status;
            await _context.SaveChangesAsync();

            return Ok(new { message = $"تم تحديث حالة الموعد إلى {request.Status}." });
        }
    }

    public record RegisterPatientRequest(string FullName, string Username, string Password, DateTime DateOfBirth, string Gender, string Phone);
    public record BookAppointmentRequest(int PatientId, int DoctorId, DateTime SlotDateTime);
    public record UpdateStatusRequest(string Status);
}