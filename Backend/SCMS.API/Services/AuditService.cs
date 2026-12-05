using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SCMS.API.Data;
using SCMS.API.Models;

namespace SCMS.API.Services
{
    public class AuditService
    {
        private readonly AppDbContext _context;

        public AuditService(AppDbContext context)
        {
            _context = context;
        }

        // دالة لحساب بصمة SHA-256
        private static string ComputeSha256(string rawData)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            return Convert.ToHexString(bytes); // يرجع نص Hexadecimal من 64 خانة
        }

        // 1. تسجيل عملية جديدة مرتبطة ببصمة العملية السابقة (Hash Chain)
        public async Task LogActionAsync(int userId, string action)
        {
            // جلب آخر سجل في الجدول للحصول على بصمته
            var lastLog = await _context.AuditLogs
                .OrderByDescending(l => l.Log_ID)
                .FirstOrDefaultAsync();

            string previousHash = lastLog != null ? lastLog.CurrentHash : "GENESIS_BLOCK_0000";
            var timestamp = DateTime.UtcNow;

            // دمج البيانات وحساب البصمة الحالية (نثبت صيغة الوقت لضمان تطابق الفحص لاحقاً)
            string timestampStr = timestamp.ToString("yyyy-MM-dd HH:mm:ss");
            string rawPayload = $"{userId}|{action}|{timestampStr}|{previousHash}";
            string currentHash = ComputeSha256(rawPayload);

            var log = new AuditLog
            {
                User_ID = userId,
                Action = action,
                Timestamp = DateTime.ParseExact(timestampStr, "yyyy-MM-dd HH:mm:ss", null),
                PreviousHash = previousHash,
                CurrentHash = currentHash
            };

            _context.AuditLogs.Add(log);
            await _context.SaveChangesAsync();
        }

        // 2. فحص سلامة السلسلة بالكامل واكتشاف أي تلاعب في قاعدة البيانات
        public async Task<(bool IsValid, string Message, int TotalLogs, int? TamperedLogId)> VerifyChainIntegrityAsync()
        {
            var logs = await _context.AuditLogs
                .OrderBy(l => l.Log_ID)
                .ToListAsync();

            if (logs.Count == 0)
                return (true, "سجل التدقيق فارغ حالياً — السلسلة سليمة.", 0, null);

            string expectedPreviousHash = "GENESIS_BLOCK_0000";

            foreach (var log in logs)
            {
                // التحقق 1: هل PreviousHash يطابق CurrentHash للسجل السابق؟
                if (log.PreviousHash != expectedPreviousHash)
                {
                    return (false, $"تم اكتشاف تلاعب! كسر في تسلسل البصمة عند السجل رقم #{log.Log_ID}.", logs.Count, log.Log_ID);
                }

                // التحقق 2: إعادة حساب البصمة ومقارنتها بالمخزنة في الجدول
                string timestampStr = log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
                string rawPayload = $"{log.User_ID}|{log.Action}|{timestampStr}|{log.PreviousHash}";
                string recalculatedHash = ComputeSha256(rawPayload);

                if (log.CurrentHash != recalculatedHash)
                {
                    return (false, $"تم اكتشاف تعديل غير مصرح به في بيانات السجل رقم #{log.Log_ID}!", logs.Count, log.Log_ID);
                }

                expectedPreviousHash = log.CurrentHash;
            }

            return (true, $"السلسلة سليمة 100% — تم التحقق من ({logs.Count}) سجل بنجاح دون أي تلاعب.", logs.Count, null);
        }
    }
}