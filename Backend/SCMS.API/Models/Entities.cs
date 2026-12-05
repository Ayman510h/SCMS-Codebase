using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SCMS.API.Models
{
    public class User
    {
        [Key]
        public int User_ID { get; set; }
        [Required, MaxLength(100)]
        public string Username { get; set; } = string.Empty;
        [Required]
        public string PasswordHash { get; set; } = string.Empty;
        [Required, MaxLength(20)]
        public string Role { get; set; } = string.Empty; // Admin, Doctor, Receptionist, Patient
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
    }

    [Index(nameof(User_ID), IsUnique = true)] // علاقة 1:1 مع Users
    public class Patient
    {
        [Key]
        public int Patient_ID { get; set; }
        public int User_ID { get; set; }
        [ForeignKey(nameof(User_ID))]
        public User User { get; set; } = null!;
        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty;
        [MaxLength(10)]
        public string Gender { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;
        [MaxLength(250)]
        public string Address { get; set; } = string.Empty;
    }

    [Index(nameof(User_ID), IsUnique = true)] // علاقة 1:1 مع Users
    public class Doctor
    {
        [Key]
        public int Doctor_ID { get; set; }
        public int User_ID { get; set; }
        [ForeignKey(nameof(User_ID))]
        public User User { get; set; } = null!;
        [Required, MaxLength(100)]
        public string Specialty { get; set; } = string.Empty;
        [Required, MaxLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;
    }

    // قيد مركب لمنع حجز موعدين لنفس الدكتور في نفس الوقت (Double-Booking Prevention)
    [Index(nameof(Doctor_ID), nameof(SlotDateTime), IsUnique = true)]
    public class Appointment
    {
        [Key]
        public int Appointment_ID { get; set; }
        public int Patient_ID { get; set; }
        [ForeignKey(nameof(Patient_ID))]
        public Patient Patient { get; set; } = null!;
        public int Doctor_ID { get; set; }
        [ForeignKey(nameof(Doctor_ID))]
        public Doctor Doctor { get; set; } = null!;
        public DateTime SlotDateTime { get; set; }
        [MaxLength(20)]
        public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Canceled, No-Show
        public double? NoShowRiskScore { get; set; }
    }

    public class MedicalRecord
    {
        [Key]
        public int Record_ID { get; set; }
        public int Patient_ID { get; set; }
        [ForeignKey(nameof(Patient_ID))]
        public Patient Patient { get; set; } = null!;
        public int Doctor_ID { get; set; }
        [ForeignKey(nameof(Doctor_ID))]
        public Doctor Doctor { get; set; } = null!;
        public DateTime EncounterDate { get; set; } = DateTime.UtcNow;
        [Required]
        public string ClinicalNotes { get; set; } = string.Empty; // النص الأصلي لا يُمسح أبداً
        public string? ApprovedAISummary { get; set; } // ملخص الـ AI بعد اعتماد الطبيب
    }

    public class Prescription
    {
        [Key]
        public int Prescription_ID { get; set; }
        public int Record_ID { get; set; }
        [ForeignKey(nameof(Record_ID))]
        public MedicalRecord MedicalRecord { get; set; } = null!;
        public int Doctor_ID { get; set; }
        [ForeignKey(nameof(Doctor_ID))]
        public Doctor Doctor { get; set; } = null!;
        [Required]
        public string MedicationDetails { get; set; } = string.Empty;
        [MaxLength(100)]
        public string Dosage { get; set; } = string.Empty;
        [MaxLength(100)]
        public string Duration { get; set; } = string.Empty;
    }

    public class LaboratoryTest
    {
        [Key]
        public int Test_ID { get; set; }
        public int Patient_ID { get; set; }
        [ForeignKey(nameof(Patient_ID))]
        public Patient Patient { get; set; } = null!;
        public int Record_ID { get; set; }
        [ForeignKey(nameof(Record_ID))]
        public MedicalRecord MedicalRecord { get; set; } = null!;
        [Required, MaxLength(100)]
        public string TestType { get; set; } = string.Empty;
        [Required, MaxLength(100)]
        public string ResultValue { get; set; } = string.Empty;
        public DateTime TestDate { get; set; } = DateTime.UtcNow;
    }

    public class AuditLog
    {
        [Key]
        public int Log_ID { get; set; }
        public int User_ID { get; set; }
        [ForeignKey(nameof(User_ID))]
        public User User { get; set; } = null!;
        [Required, MaxLength(250)]
        public string Action { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        [Required]
        public string PreviousHash { get; set; } = string.Empty;
        [Required]
        public string CurrentHash { get; set; } = string.Empty;
    }
}