using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCMS.API.Controllers;
using SCMS.API.Data;
using SCMS.API.Models;
using SCMS.API.Services;
using Xunit;

namespace SCMS.Tests
{
    public class ScmsCoreTests
    {
        private AppDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public async Task BookAppointment_ShouldPreventDoubleBookingForSameDoctorAndSlot()
        {
            using var context = GetInMemoryDbContext();
            var user = new User { User_ID = 1, Username = "dr.test", PasswordHash = "hash", Role = "Doctor", IsActive = true };
            var doctor = new Doctor { Doctor_ID = 1, User_ID = 1, Specialty = "General", LicenseNumber = "LIC-1" };
            var patient1 = new Patient { Patient_ID = 1, User_ID = 2, FullName = "Patient One", Gender = "Male", Phone = "0791111111" };
            var patient2 = new Patient { Patient_ID = 2, User_ID = 3, FullName = "Patient Two", Gender = "Female", Phone = "0792222222" };

            context.Users.Add(user);
            context.Doctors.Add(doctor);
            context.Patients.AddRange(patient1, patient2);
            await context.SaveChangesAsync();

            var controller = new ReceptionController(context);
            var slot = DateTime.Today.AddDays(1).AddHours(10);

            var firstBooking = await controller.BookAppointment(new BookAppointmentRequest(1, 1, slot));
            var secondBooking = await controller.BookAppointment(new BookAppointmentRequest(2, 1, slot));

            Assert.IsType<OkObjectResult>(firstBooking);
            Assert.IsType<ConflictObjectResult>(secondBooking);
        }

        [Fact]
        public async Task AuditService_ShouldVerifyValidHashChain_AndDetectTampering()
        {
            using var context = GetInMemoryDbContext();
            var user = new User { User_ID = 1, Username = "admin", PasswordHash = "hash", Role = "Admin", IsActive = true };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            var auditService = new AuditService(context);
            await auditService.LogActionAsync(1, "Created Doctor Account");
            await auditService.LogActionAsync(1, "Approved Medical Record");

            var validResult = await auditService.VerifyChainIntegrityAsync();
            Assert.True(validResult.IsValid);

            var logToTamper = await context.AuditLogs.FirstAsync();
            logToTamper.Action = "Hacked Action";
            await context.SaveChangesAsync();

            var tamperedResult = await auditService.VerifyChainIntegrityAsync();
            Assert.False(tamperedResult.IsValid);
        }

        [Fact]
        public void ClinicalIntelligence_ShouldFlagHighHbA1cAsAbnormal()
        {
            var aiService = new ClinicalIntelligenceService();

            var abnormal = aiService.AnalyzeLabResult("HbA1c", "7.8 %");
            var normal = aiService.AnalyzeLabResult("HbA1c", "5.2 %");

            Assert.True(abnormal.IsAbnormal);
            Assert.False(normal.IsAbnormal);
        }

        [Fact]
        public void ClinicalIntelligence_ShouldGenerateStructuredSummaryDraft()
        {
            var aiService = new ClinicalIntelligenceService();
            string notes = "Patient complains of persistent headache and fatigue. Blood pressure is 140/90.";

            string draft = aiService.GenerateClinicalSummaryDraft(notes);

            Assert.Contains("Patient complains of persistent headache", draft);
            Assert.Contains("بانتظار اعتماد الطبيب المعالج", draft);
        }
    }
}