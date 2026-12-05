using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCMS.API.Data;
using SCMS.API.Models;

namespace SCMS.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        // 1. جلب جميع حسابات الأطباء وموظفي الاستقبال (المفعّلة والمعطّلة)
        [HttpGet("users")]
        public async Task<IActionResult> GetAllStaff()
        {
            var doctors = await _context.Doctors
                .Include(d => d.User)
                .ToListAsync();

            var staff = await _context.Users
                .Where(u => u.Role == "Doctor" || u.Role == "Receptionist" 
                         || u.Role == "Disabled_Doctor" || u.Role == "Disabled_Receptionist")
                .ToListAsync();

            var result = staff.Select(u =>
            {
                var doc = doctors.FirstOrDefault(d => d.User_ID == u.User_ID);
                bool isActive = !u.Role.StartsWith("Disabled_");
                string cleanRole = u.Role.Replace("Disabled_", "");

                return new
                {
                    id = u.User_ID,
                    username = u.Username,
                    fullName = u.Username, // لأن جدول Users يحتوي Username فقط
                    role = cleanRole,
                    isActive = isActive,
                    specialty = doc != null ? doc.Specialty : "-",
                    licenseNumber = doc != null ? doc.LicenseNumber : "-"
                };
            });

            return Ok(result);
        }

        // 2. إضافة حساب طبيب جديد
        [HttpPost("doctors")]
        public async Task<IActionResult> CreateDoctor([FromBody] CreateDoctorRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم موجود مسبقاً!" });

            var user = new User
            {
                Username = request.Username.Trim(),
                PasswordHash = request.Password,
                Role = "Doctor"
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

            return Ok(new { message = "تم إضافة حساب الطبيب بنجاح." });
        }

        // 3. إضافة حساب موظف استقبال جديد
        [HttpPost("receptionists")]
        public async Task<IActionResult> CreateReceptionist([FromBody] CreateReceptionistRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "اسم المستخدم موجود مسبقاً!" });

            var user = new User
            {
                Username = request.Username.Trim(),
                PasswordHash = request.Password,
                Role = "Receptionist"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم إضافة حساب موظف الاستقبال بنجاح." });
        }

        // 4. تفعيل أو تعطيل الحساب
        [HttpPatch("users/{id}/toggle-status")]
        public async Task<IActionResult> ToggleUserStatus(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { message = "المستخدم غير موجود." });

            bool isCurrentlyActive = !user.Role.StartsWith("Disabled_");

            if (isCurrentlyActive)
                user.Role = "Disabled_" + user.Role;
            else
                user.Role = user.Role.Replace("Disabled_", "");

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = !isCurrentlyActive ? "تم تفعيل الحساب بنجاح." : "تم تعطيل الحساب بنجاح.",
                isActive = !isCurrentlyActive
            });
        }
    }

    public record CreateDoctorRequest(
        string FullName,
        string Username,
        string Password,
        string Specialty,
        string LicenseNumber
    );

    public record CreateReceptionistRequest(
        string FullName,
        string Username,
        string Password
    );
}