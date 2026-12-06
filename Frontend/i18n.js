const translations = {
    ar: {
        // عام & تسجيل الدخول
        appTitle: "نظام العيادة الذكي",
        loginSubtitle: "تسجيل الدخول إلى البوابة الموحدة",
        username: "اسم المستخدم",
        password: "كلمة المرور",
        loginBtn: "تسجيل الدخول",
        logoutBtn: "تسجيل الخروج",
        welcome: "مرحباً،",
        refresh: "تحديث",
        save: "حفظ",
        date: "التاريخ",
        time: "الوقت",
        status: "الحالة",
        action: "إجراء",
        loading: "جاري التحميل...",

        // لوحة المدير (Admin)
        adminNav: "🏥 SCMS | لوحة تحكم مدير النظام",
        statPatients: "إجمالي المرضى",
        statDoctors: "الأطباء المسجلون",
        statTodayApps: "مواعيد اليوم",
        statCompletedNoShow: "مكتمل / غياب (No-Show)",
        addDoctorTitle: "➕ إضافة طبيب جديد",
        fullName: "الاسم الكامل",
        specialty: "التخصص",
        licenseNum: "رقم الرخصة",
        saveDoctorBtn: "حفظ حساب الطبيب",
        addRecepTitle: "➕ إضافة موظف استقبال",
        saveRecepBtn: "حفظ حساب الاستقبال",
        staffTableTitle: "📋 إدارة حسابات الأطباء والاستقبال",
        colUser: "المستخدم",
        colRole: "الدور",
        roleDoctor: "طبيب",
        roleRecep: "استقبال",
        active: "مفعّل",
        disabled: "معطّل",
        enableBtn: "تفعيل",
        disableBtn: "تعطيل",
        auditTitle: "🔐 سجل التدقيق الأمني (SHA-256 Hash Chain)",
        verifyChainBtn: "فحص سلامة السلسلة",
        auditHint: "اضغط على \"فحص سلامة السلسلة\" للتحقق من عدم وجود أي تلاعب في قاعدة البيانات.",
        colOperation: "العملية",
        colHash: "بصمة SHA-256",

        // لوحة الاستقبال (Reception)
        recepNav: "🏥 SCMS | مكتب الاستقبال وإدارة المواعيد",
        bookAppTitle: "📅 حجز موعد جديد (فواصل 30 دقيقة)",
        selectPatient: "اختر المريض",
        selectDoctor: "اختر الطبيب",
        appDate: "تاريخ الموعد",
        availableSlots: "الأوقات المتاحة للطبيب",
        confirmBookBtn: "تأكيد حجز الموعد",
        regPatientTitle: "➕ تسجيل مريض جديد",
        gender: "الجنس",
        male: "ذكر",
        female: "أنثى",
        dob: "تاريخ الميلاد",
        phone: "رقم الهاتف",
        address: "العنوان",
        regPatientBtn: "تسجيل المريض",
        rosterTitle: "📋 جدول المواعيد اليومي (Daily Roster)",
        colPatient: "المريض",
        colDoctor: "الطبيب",
        colNoShowRisk: "احتمال الغياب",
        colUpdateStatus: "تحديث الحالة",
        riskHigh: "مرتفع",
        riskMed: "متوسط",
        riskLow: "منخفض",

        // لوحة الطبيب (Doctor)
        doctorNav: "🩺 SCMS | بوابة الطبيب والملف السريري الذكي",
        myAppsToday: "📅 مواعيدي اليوم",
        selectPatientHint: "👈 اختر مريضاً من قائمة المواعيد لفتح ملفه الطبي",
        activeClinicalFile: "ملف سريري نشط",
        newEncounterTitle: "📝 إضافة لقاء سريري جديد (تشخيص وملاحظات)",
        notesPlaceholder: "اكتب الأعراض، الفحص السريري، والتشخيص...",
        saveRecordBtn: "حفظ السجل الطبي",
        issueRxTitle: "💊 إصدار وصفة إلكترونية",
        recordNum: "رقم السجل الطبي",
        medNamePlaceholder: "اسم الدواء (مثال: Metformin 500mg)",
        dosagePlaceholder: "الجرعة (حبة × 2)",
        durationPlaceholder: "المدة (شهر)",
        addRxBtn: "إضافة الوصفة",
        labOrderTitle: "🧪 طلب / تسجيل فحص مختبر ذكي",
        testTypePlaceholder: "نوع الفحص (HbA1c, FBS, Hb, WBC)",
        resultPlaceholder: "النتيجة (مثال: 7.4 % أو 150)",
        saveLabBtn: "تسجيل وتحليل الفحص",
        prevRecordsTitle: "📚 السجلات الطبية السابقة للمريض",
        aiSummarizeBtn: "🤖 تلخيص AI",
        origNotes: "الملاحظات السريرية الأصلية:",
        approvedSummaryLabel: "✅ الملخص السريري المعتمد من الطبيب:",
        aiDraftLabel: "مسودة الذكاء الاصطناعي (قابلة للتعديل قبل الاعتماد):",
        approveSummaryBtn: "اعتماد وحفظ الملخص",

        // لوحة المريض (Patient)
        patientNav: "💙 SCMS | البوابة الصحية للمريض",
        myUpcomingApps: "📅 مواعيدي القادمة والسابقة",
        myRecordsTitle: "📋 سجلاتي الطبية والوصفات",
        myLabsTitle: "🧪 نتائج الفحوصات المخبرية"
    },
    en: {
        // General & Login
        appTitle: "Smart Clinic Management System",
        loginSubtitle: "Sign in to the Unified Portal",
        username: "Username",
        password: "Password",
        loginBtn: "Sign In",
        logoutBtn: "Logout",
        welcome: "Welcome,",
        refresh: "Refresh",
        save: "Save",
        date: "Date",
        time: "Time",
        status: "Status",
        action: "Action",
        loading: "Loading...",

        // Admin Dashboard
        adminNav: "🏥 SCMS | System Administrator Dashboard",
        statPatients: "Total Patients",
        statDoctors: "Registered Doctors",
        statTodayApps: "Today's Appointments",
        statCompletedNoShow: "Completed / No-Show",
        addDoctorTitle: "➕ Add New Doctor",
        fullName: "Full Name",
        specialty: "Specialty",
        licenseNum: "License Number",
        saveDoctorBtn: "Save Doctor Account",
        addRecepTitle: "➕ Add Receptionist",
        saveRecepBtn: "Save Receptionist Account",
        staffTableTitle: "📋 Medical & Reception Staff Management",
        colUser: "Username",
        colRole: "Role",
        roleDoctor: "Doctor",
        roleRecep: "Receptionist",
        active: "Active",
        disabled: "Disabled",
        enableBtn: "Enable",
        disableBtn: "Disable",
        auditTitle: "🔐 Tamper-Evident Audit Log (SHA-256 Hash Chain)",
        verifyChainBtn: "Verify Chain Integrity",
        auditHint: "Click \"Verify Chain Integrity\" to check for any database tampering.",
        colOperation: "Action",
        colHash: "SHA-256 Hash",

        // Reception Dashboard
        recepNav: "🏥 SCMS | Reception & Appointment Desk",
        bookAppTitle: "📅 Book New Appointment (30-Min Slots)",
        selectPatient: "Select Patient",
        selectDoctor: "Select Doctor",
        appDate: "Appointment Date",
        availableSlots: "Available Time Slots",
        confirmBookBtn: "Confirm Booking",
        regPatientTitle: "➕ Register New Patient",
        gender: "Gender",
        male: "Male",
        female: "Female",
        dob: "Date of Birth",
        phone: "Phone Number",
        address: "Address",
        regPatientBtn: "Register Patient",
        rosterTitle: "📋 Daily Appointment Roster",
        colPatient: "Patient",
        colDoctor: "Doctor",
        colNoShowRisk: "No-Show Risk",
        colUpdateStatus: "Update Status",
        riskHigh: "High",
        riskMed: "Medium",
        riskLow: "Low",

        // Doctor Dashboard
        doctorNav: "🩺 SCMS | Doctor Clinical & AI Portal",
        myAppsToday: "📅 My Appointments",
        selectPatientHint: "👈 Select a patient from the schedule to open their medical file",
        activeClinicalFile: "Active Clinical File",
        newEncounterTitle: "📝 New Clinical Encounter (Diagnosis & Notes)",
        notesPlaceholder: "Enter symptoms, clinical examination, and diagnosis...",
        saveRecordBtn: "Save Medical Record",
        issueRxTitle: "💊 Issue Electronic Prescription",
        recordNum: "Medical Record #",
        medNamePlaceholder: "Medication (e.g., Metformin 500mg)",
        dosagePlaceholder: "Dosage (1 tab x 2)",
        durationPlaceholder: "Duration (30 days)",
        addRxBtn: "Add Prescription",
        labOrderTitle: "🧪 Order / Record Smart Lab Test",
        testTypePlaceholder: "Test Type (HbA1c, FBS, Hb, WBC)",
        resultPlaceholder: "Result Value (e.g., 7.4 % or 150)",
        saveLabBtn: "Save & Analyze Test",
        prevRecordsTitle: "📚 Patient Medical History",
        aiSummarizeBtn: "🤖 AI Summarize",
        origNotes: "Original Clinical Notes:",
        approvedSummaryLabel: "✅ Doctor-Approved Clinical Summary:",
        aiDraftLabel: "AI Draft Summary (Editable before approval):",
        approveSummaryBtn: "Approve & Save Summary",

        // Patient Portal
        patientNav: "💙 SCMS | Patient Health Portal",
        myUpcomingApps: "📅 My Appointments",
        myRecordsTitle: "📋 My Medical Records & Prescriptions",
        myLabsTitle: "🧪 My Laboratory Test Results"
    }
};

function getCurrentLang() {
    return localStorage.getItem("scms_lang") || "ar";
}

function t(key) {
    const lang = getCurrentLang();
    return (translations[lang] && translations[lang][key]) || translations["ar"][key] || key;
}

function applyLanguage(lang) {
    localStorage.setItem("scms_lang", lang);
    const isAr = lang === "ar";

    // 1. تغيير اتجاه الصفحة ولغتها
    document.documentElement.lang = lang;
    document.documentElement.dir = isAr ? "rtl" : "ltr";

    // 2. تبديل ملف Bootstrap بين RTL و LTR تلقائياً
    const bsLink = document.getElementById("bootstrapCss");
    if (bsLink) {
        bsLink.href = isAr
            ? "https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.rtl.min.css"
            : "https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css";
    }

    // 3. ترجمة كل العناصر التي تحمل data-i18n
    document.querySelectorAll("[data-i18n]").forEach(el => {
        const key = el.getAttribute("data-i18n");
        if (translations[lang][key]) {
            el.innerText = translations[lang][key];
        }
    });

    // 4. ترجمة النصوص التوضيحية (Placeholders)
    document.querySelectorAll("[data-i18n-placeholder]").forEach(el => {
        const key = el.getAttribute("data-i18n-placeholder");
        if (translations[lang][key]) {
            el.placeholder = translations[lang][key];
        }
    });

    // 5. تحديث نص زر تبديل اللغة
    const toggleBtn = document.getElementById("langToggleBtn");
    if (toggleBtn) {
        toggleBtn.innerText = isAr ? "🌐 English" : "🌐 عربي";
    }
}

function toggleLanguage() {
    const nextLang = getCurrentLang() === "ar" ? "en" : "ar";
    applyLanguage(nextLang);
    // إعادة تحميل الجداول الديناميكية إن وجدت لتحديث النصوص بداخلها
    if (typeof loadStaff === "function") loadStaff();
    if (typeof loadRoster === "function") loadRoster();
    if (typeof loadAppointments === "function") loadAppointments();
    if (typeof loadPatientData === "function") loadPatientData();
}

document.addEventListener("DOMContentLoaded", () => {
    applyLanguage(getCurrentLang());
});