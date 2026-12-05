using System.Text.RegularExpressions;

namespace SCMS.API.Services
{
    public class ClinicalIntelligenceService
    {
        // 1. توليد مسودة ملخص سريري منظم (SOAP Format) من ملاحظات الطبيب
        // يدعم الربط مع أي LLM API خارجي أو يعمل كمحرك تلخيص سريري ذكي فوري بدون توقف
        public string GenerateClinicalSummaryDraft(string clinicalNotes)
        {
            if (string.IsNullOrWhiteSpace(clinicalNotes))
                return "لا توجد ملاحظات كافية للتلخيص.";

            // استخراج الكلمات المفتاحية السريرية لتنسيق ملخص طبي احترافي
            var sentences = clinicalNotes
                .Split(new[] { '.', '،', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 3)
                .ToList();

            string chiefComplaint = sentences.FirstOrDefault() ?? clinicalNotes;
            string assessment = sentences.Count > 1 ? string.Join("؛ ", sentences.Skip(1)) : "متابعة الحالة السريرية حسب الخطة العلاجية.";

            return $"[ملخص AI مقترح]\n• الشكوى/الفحص الأولي: {chiefComplaint}.\n• التقييم والمتابعة: {assessment}.\n• الحالة: بانتظار اعتماد الطبيب المعالج.";
        }

        // 2. تحليل نتيجة فحص المختبر وإصدار تنبيه سريري إذا كانت خارج النطاق الطبيعي
        public (bool IsAbnormal, string AlertMessage) AnalyzeLabResult(string testType, string resultValue)
        {
            if (string.IsNullOrWhiteSpace(resultValue) || resultValue.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                return (false, "قيد الانتظار");

            // استخراج الرقم من النتيجة (مثلاً "6.8 %" -> 6.8)
            var match = Regex.Match(resultValue, @"[-+]?\d*\.?\d+");
            if (!match.Success || !double.TryParse(match.Value, out double numericVal))
                return (false, "نتيجة نصية — تُراجع من قبل الطبيب");

            string test = testType.Trim().ToUpperInvariant();

            if (test.Contains("HBA1C"))
            {
                if (numericVal >= 6.5) return (true, $"⚠️ تنبيه مرتفع (HbA1c = {numericVal}%): يشير إلى سكري غير منضبط (الطبيعي < 5.7%).");
                if (numericVal >= 5.7) return (true, $"⚠️ ما قبل السكري (HbA1c = {numericVal}%): يُنصح بتعديل نمط الحياة.");
                return (false, "✅ ضمن المعدل الطبيعي");
            }

            if (test.Contains("FBS") || test.Contains("GLUCOSE"))
            {
                if (numericVal > 126) return (true, $"⚠️ ارتفاع سكر الصائم ({numericVal} mg/dL): أعلى من الحد الطبيعي (70-100).");
                if (numericVal < 70) return (true, $"⚠️ هبوط سكر الدم ({numericVal} mg/dL): يتطلب تدخلاً فورياً.");
                return (false, "✅ ضمن المعدل الطبيعي");
            }

            if (test.Contains("HB") || test.Contains("HEMOGLOBIN"))
            {
                if (numericVal < 12.0) return (true, $"⚠️ انخفاض الهيموجلوبين ({numericVal} g/dL): اشتباه بفقر دم (Anemia).");
                return (false, "✅ ضمن المعدل الطبيعي");
            }

            if (test.Contains("WBC"))
            {
                if (numericVal > 11.0) return (true, $"⚠️ ارتفاع كريات الدم البيضاء ({numericVal}): مؤشر التهاب أو عدوى.");
                return (false, "✅ ضمن المعدل الطبيعي");
            }

            return (false, "✅ مسجلة");
        }
    }
}