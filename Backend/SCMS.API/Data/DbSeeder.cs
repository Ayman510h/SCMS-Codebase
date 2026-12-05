using SCMS.API.Models;

namespace SCMS.API.Data
{
    public static class DbSeeder
    {
        public static void Seed(AppDbContext context)
        {
            // إذا كانت قاعدة البيانات فيها مستخدمين أصلاً، لا تكرر الإضافة
            if (context.Users.Any()) return;

            string defaultPassword = BCrypt.Net.BCrypt.HashPassword("123456");

            var adminUser = new User { Username = "admin", PasswordHash = defaultPassword, Role = "Admin" };
            var doctorUser = new User { Username = "dr.ahmad", PasswordHash = defaultPassword, Role = "Doctor" };
            var recepUser = new User { Username = "recep1", PasswordHash = defaultPassword, Role = "Receptionist" };
            var patientUser = new User { Username = "patient1", PasswordHash = defaultPassword, Role = "Patient" };

            context.Users.AddRange(adminUser, doctorUser, recepUser, patientUser);
            context.SaveChanges();

            context.Doctors.Add(new Doctor
            {
                User_ID = doctorUser.User_ID,
                Specialty = "General Medicine",
                LicenseNumber = "JO-DOC-2026-01"
            });

            context.Patients.Add(new Patient
            {
                User_ID = patientUser.User_ID,
                FullName = "Ali Mohammad",
                Gender = "Male",
                DateOfBirth = new DateTime(1995, 5, 10),
                Phone = "0790000000",
                Address = "Amman, Jordan"
            });

            context.SaveChanges();
        }
    }
}