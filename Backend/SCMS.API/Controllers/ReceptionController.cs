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

        // 1. تسجيل مريض جديد (ينشئ User بصلاحية Patient وسجل في Patients)
        [HttpPost("patients")]
        public async Task<IActionResult> RegisterPatient([FromBody] RegisterPatientRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم مستخدم مسبقاً!" });

            var user = new User
            {
                Username = request.Username.Trim(),
                PasswordHash = request.Password,
                Role = "Patient"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var patient = new Patient
            {
                User_ID = user.User_ID,
                FullName = request.FullName.Trim(),
                Gender = request.Gender,
                DateOfBirth = request.DateOfBirth,
                Phone = request.Phone.Trim(),
                Address = request.Address.Trim()
            };

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم تسجيل المريض بنجاح.", patientId = patient.Patient_ID });
        }

        // 2. جلب قائمة المرضى المسجلين
        [HttpGet("patients")]
        public async Task<IActionResult> GetPatients()
        {
            var patients = await _context.Patients
                .Include(p => p.User)
                .Select(p => new
                {
                    p.Patient_ID,
                    p.FullName,
                    p.Gender,
                    p.Phone,
                    Username = p.User.Username
                })
                .ToListAsync();

            return Ok(patients);
        }

        // 3. جلب قائمة الأطباء المفعّلين فقط
        [HttpGet("doctors")]
        public async Task<IActionResult> GetDoctors()
        {
            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Where(d => d.User.Role == "Doctor")
                .Select(d => new
                {
                    d.Doctor_ID,
                    Name = d.User.Username,
                    d.Specialty
                })
                .ToListAsync();

            return Ok(doctors);
        }

        // 4. عرض الأوقات المتاحة لطبيب في تاريخ محدد (بفواصل 30 دقيقة)
        [HttpGet("available-slots")]
        public async Task<IActionResult> GetAvailableSlots([FromQuery] int doctorId, [FromQuery] DateTime date)
        {
            // ساعات عمل العيادة: من 09:00 صباحاً حتى 16:30 مساءً (16 شريحة × 30 دقيقة)
            var allSlots = new List<DateTime>();
            var startTime = date.Date.AddHours(9); // 09:00 AM
            for (int i = 0; i < 16; i++)
            {
                allSlots.Add(startTime.AddMinutes(i * 30));
            }

            // جلب المواعيد المحجوزة وغير الملغاة لهذا الطبيب في هذا اليوم
            var bookedTimes = await _context.Appointments
                .Where(a => a.Doctor_ID == doctorId
                         && a.SlotDateTime.Date == date.Date
                         && a.Status != "Canceled")
                .Select(a => a.SlotDateTime)
                .ToListAsync();

            // استثناء الأوقات المحجوزة وإرجاع الأوقات المتاحة
            var available = allSlots
                .Where(slot => !bookedTimes.Any(b => b.Hour == slot.Hour && b.Minute == slot.Minute))
                .Select(slot => new
                {
                    dateTime = slot.ToString("yyyy-MM-ddTHH:mm:ss"),
                    timeLabel = slot.ToString("hh:mm tt")
                });

            return Ok(available);
        }

        // 5. حجز موعد جديد مع منع الحجز المزدوج (Double-Booking Prevention)
        [HttpPost("appointments")]
        public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentRequest request)
        {
            // التحقق من أن الدقائق إما 00 أو 30 (نظام 30 دقيقة)
            if (request.SlotDateTime.Minute != 0 && request.SlotDateTime.Minute != 30)
                return BadRequest(new { message = "يجب أن يكون الموعد بفواصل 30 دقيقة (مثال: 09:00 أو 09:30)." });

            // منع الحجز المزدوج لنفس الطبيب في نفس الوقت
            bool isTaken = await _context.Appointments.AnyAsync(a =>
                a.Doctor_ID == request.DoctorId &&
                a.SlotDateTime == request.SlotDateTime &&
                a.Status != "Canceled");

            if (isTaken)
                return Conflict(new { message = "عذراً، هذا الموعد محجوز مسبقاً لهذا الطبيب!" });

            var appointment = new Appointment
            {
                Patient_ID = request.PatientId,
                Doctor_ID = request.DoctorId,
                SlotDateTime = request.SlotDateTime,
                Status = "Scheduled"
            };

            try
            {
                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();
                return Ok(new { message = "تم حجز الموعد بنجاح." });
            }
            catch (DbUpdateException)
            {
                // حماية إضافية من الـ Unique Index في قاعدة البيانات
                return Conflict(new { message = "تعارض في الموعد: تم حجز هذه الفترة للتو." });
            }
        }

        // 6. عرض جدول المواعيد اليومي (Daily Roster)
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
                    a.Status
                })
                .ToListAsync();

            return Ok(roster);
        }

        // 7. تحديث حالة الموعد (Scheduled, Completed, Canceled, No-Show)
        [HttpPatch("appointments/{id}/status")]
        public async Task<IActionResult> UpdateAppointmentStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            var validStatuses = new[] { "Scheduled", "Completed", "Canceled", "No-Show" };
            if (!validStatuses.Contains(request.Status))
                return BadRequest(new { message = "حالة الموعد غير صالحة." });

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound(new { message = "الموعد غير موجود." });

            appointment.Status = request.Status;
            await _context.SaveChangesAsync();

            return Ok(new { message = $"تم تحديث حالة الموعد إلى {request.Status}." });
        }
    }

    public record RegisterPatientRequest(
        string FullName,
        string Username,
        string Password,
        string Gender,
        DateTime DateOfBirth,
        string Phone,
        string Address
    );

    public record BookAppointmentRequest(
        int PatientId,
        int DoctorId,
        DateTime SlotDateTime
    );

    public record UpdateStatusRequest(string Status);
}