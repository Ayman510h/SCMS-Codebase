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

        private int GetAdminId()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return int.TryParse(idStr, out int id) ? id : 1;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetAllStaff()
        {
            var doctors = await _context.Doctors.Include(d => d.User).ToListAsync();
            var staff = await _context.Users
                .Where(u => u.Role == "Doctor" || u.Role == "Receptionist"
                         || u.Role == "Disabled_Doctor" || u.Role == "Disabled_Receptionist")
                .ToListAsync();

            var result = staff.Select(u =>
            {
                var doc = doctors.FirstOrDefault(d => d.User_ID == u.User_ID);
                bool isActive = !u.Role.StartsWith("Disabled_");
                return new
                {
                    id = u.User_ID,
                    username = u.Username,
                    fullName = u.Username,
                    role = u.Role.Replace("Disabled_", ""),
                    isActive,
                    specialty = doc != null ? doc.Specialty : "-",
                    licenseNumber = doc != null ? doc.LicenseNumber : "-"
                };
            });
            return Ok(result);
        }

        [HttpPost("doctors")]
        public async Task<IActionResult> CreateDoctor([FromBody] CreateDoctorRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم موجود مسبقاً!" });

            var user = new User { Username = request.Username.Trim(), PasswordHash = request.Password, Role = "Doctor" };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var doctor = new Doctor { User_ID = user.User_ID, Specialty = request.Specialty.Trim(), LicenseNumber = request.LicenseNumber.Trim() };
            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();

            await _audit.LogActionAsync(GetAdminId(), $"Created Doctor account: {user.Username}");
            return Ok(new { message = "تم إضافة حساب الطبيب بنجاح." });
        }

        [HttpPost("receptionists")]
        public async Task<IActionResult> CreateReceptionist([FromBody] CreateReceptionistRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم موجود مسبقاً!" });

            var user = new User { Username = request.Username.Trim(), PasswordHash = request.Password, Role = "Receptionist" };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            await _audit.LogActionAsync(GetAdminId(), $"Created Receptionist account: {user.Username}");
            return Ok(new { message = "تم إضافة حساب موظف الاستقبال بنجاح." });
        }

        [HttpPatch("users/{id}/toggle-status")]
        public async Task<IActionResult> ToggleUserStatus(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "المستخدم غير موجود." });

            bool isCurrentlyActive = !user.Role.StartsWith("Disabled_");
            user.Role = isCurrentlyActive ? "Disabled_" + user.Role : user.Role.Replace("Disabled_", "");
            await _context.SaveChangesAsync();

            await _audit.LogActionAsync(GetAdminId(), $"{(isCurrentlyActive ? "Disabled" : "Enabled")} user: {user.Username}");

            return Ok(new
            {
                message = !isCurrentlyActive ? "تم تفعيل الحساب بنجاح." : "تم تعطيل الحساب بنجاح.",
                isActive = !isCurrentlyActive
            });
        }

        // جلب آخر سجلات التدقيق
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

        // فحص سلامة سلسلة SHA-256
        [HttpGet("verify-audit")]
        public async Task<IActionResult> VerifyAuditChain()
        {
            var result = await _audit.VerifyChainIntegrityAsync();
            return Ok(new
            {
                isValid = result.IsValid,
                message = result.Message,
                totalLogs = result.TotalLogs,
                tamperedLogId = result.TamperedLogId
            });
        }
    }

    public record CreateDoctorRequest(string FullName, string Username, string Password, string Specialty, string LicenseNumber);
    public record CreateReceptionistRequest(string FullName, string Username, string Password);
}