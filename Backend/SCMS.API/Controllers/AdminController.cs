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
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly AuditService _audit;

        public AdminController(AppDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        private int GetCurrentUserId()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return int.TryParse(idStr, out int id) ? id : 1;
        }

        // 1. جلب قائمة الأطباء وموظفي الاستقبال
        [HttpGet("users")]
        public async Task<IActionResult> GetStaffUsers()
        {
            var users = await _context.Users
                .Where(u => u.Role == "Doctor" || u.Role == "Receptionist")
                .Select(u => new
                {
                    Id = u.User_ID,
                    FullName = u.Username,
                    u.Username,
                    u.Role,
                    u.IsActive,
                    Specialty = _context.Doctors
                        .Where(d => d.User_ID == u.User_ID)
                        .Select(d => d.Specialty)
                        .FirstOrDefault() ?? "-"
                })
                .ToListAsync();

            return Ok(users);
        }

        // 2. إضافة طبيب جديد
        [HttpPost("doctors")]
        public async Task<IActionResult> AddDoctor([FromBody] CreateDoctorRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم مستخدم مسبقاً." });

            var user = new User
            {
                Username = request.Username.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "Doctor",
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var doctor = new Doctor
            {
                User_ID = user.User_ID,
                Specialty = request.Specialty.Trim(),
                LicenseNumber = request.LicenseNumber.Trim()
            };

            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();

            await _audit.LogActionAsync(GetCurrentUserId(), $"Created Doctor account: {user.Username} ({doctor.Specialty})");
            return Ok(new { message = "تم إضافة حساب الطبيب بنجاح." });
        }

        // 3. إضافة موظف استقبال جديد
        [HttpPost("receptionists")]
        public async Task<IActionResult> AddReceptionist([FromBody] CreateReceptionistRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم مستخدم مسبقاً." });

            var user = new User
            {
                Username = request.Username.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "Receptionist",
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            await _audit.LogActionAsync(GetCurrentUserId(), $"Created Receptionist account: {user.Username}");
            return Ok(new { message = "تم إضافة حساب موظف الاستقبال بنجاح." });
        }

        // 4. تفعيل أو تعطيل حساب
        [HttpPatch("users/{id}/toggle-status")]
        public async Task<IActionResult> ToggleUserStatus(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "المستخدم غير موجود." });

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogActionAsync(GetCurrentUserId(), $"Toggled status for {user.Username} to {(user.IsActive ? "Active" : "Disabled")}");
            return Ok(new { message = $"تم {(user.IsActive ? "تفعيل" : "تعطيل")} الحساب بنجاح." });
        }

        // 5. جلب آخر 20 سجل من سجل التدقيق الأمني
        [HttpGet("audit-logs")]
        public async Task<IActionResult> GetAuditLogs()
        {
            var logs = await _context.AuditLogs
                .Include(l => l.User)
                .OrderByDescending(l => l.Log_ID)
                .Take(20)
                .Select(l => new
                {
                    l.Log_ID,
                    Username = l.User.Username,
                    l.Action,
                    Timestamp = l.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                    ShortHash = l.CurrentHash.Substring(0, 16) + "..."
                })
                .ToListAsync();

            return Ok(logs);
        }

        // 6. فحص سلامة سلسلة SHA-256
        [HttpGet("verify-audit")]
        public async Task<IActionResult> VerifyAuditChain()
        {
            var result = await _audit.VerifyChainIntegrityAsync();
            return Ok(new { isValid = result.IsValid, message = result.Message });
        }

        // 7. إحصائيات لوحة التحكم التشغيلية (Operational Dashboard)
        [HttpGet("stats")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var totalPatients = await _context.Patients.CountAsync();
            var totalDoctors = await _context.Doctors.CountAsync();
            var todayAppointments = await _context.Appointments.CountAsync(a => a.SlotDateTime.Date == DateTime.Today);
            var completedCount = await _context.Appointments.CountAsync(a => a.Status == "Completed");
            var noShowCount = await _context.Appointments.CountAsync(a => a.Status == "No-Show");

            return Ok(new
            {
                totalPatients,
                totalDoctors,
                todayAppointments,
                completedCount,
                noShowCount
            });
        }
    }

    public record CreateDoctorRequest(string FullName, string Username, string Password, string Specialty, string LicenseNumber);
    public record CreateReceptionistRequest(string FullName, string Username, string Password);
}