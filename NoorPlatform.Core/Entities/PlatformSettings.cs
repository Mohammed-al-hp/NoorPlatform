namespace NoorPlatform.Core.Entities;

/// <summary>
/// إعدادات المركز مجمّعة في كائن واحد لسهولة الاستخدام في الكود. ليست جدولاً:
/// كل خاصية تُحفظ صفاً في جدول <see cref="Setting"/> باسمها (انظر SettingsStore).
/// </summary>
public class PlatformSettings
{
    public string CenterName { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    // ─── إعدادات الدوام ───
    /// <summary>أيام الدوام — مخزنة كـ CSV مثل "السبت,الأحد,الاثنين,الثلاثاء,الأربعاء"</summary>
    public string WorkDays { get; set; } = "السبت,الأحد,الاثنين,الثلاثاء,الأربعاء,الخميس";
    /// <summary>وقت بداية الدوام مثل "08:00"</summary>
    public string WorkStartTime { get; set; } = "08:00";
    /// <summary>وقت نهاية الدوام مثل "12:00"</summary>
    public string WorkEndTime { get; set; } = "12:00";

    // ─── إعدادات المالية ───
    public decimal DefaultMonthlyFee { get; set; } = 0;
    public string Currency { get; set; } = "د.ل";

    // ─── إعدادات التقييم التربوي (ملاحظات المشرف) ───
    /// <summary>عدد الفتحات عبر أسئلة الجلسة لاعتبار الطالب غير حافظ.</summary>
    public int OralMaxOpeningsBeforeFail { get; set; } = 1;
    /// <summary>وزن التنبيه في خصم درجة السؤال (نقاط لكل تنبيه).</summary>
    public double OralAlertPenalty { get; set; } = 1;
    /// <summary>وزن الفتح في خصم درجة السؤال.</summary>
    public double OralOpeningPenalty { get; set; } = 2;
    /// <summary>وزن التردد (غالباً خفيف).</summary>
    public double OralHesitationPenalty { get; set; } = 0.5;
    /// <summary>الهدف الشهري الافتراضي بالأثمان إن لم يُحدد للطالب.</summary>
    public int DefaultMonthlyAthmanTarget { get; set; } = 8;

    // ─── عتبات تحويل نسبة الإنجاز الشهري إلى درجة من 10 (قابلة للتعديل) ───
    /// <summary>نسبة الإنجاز اللازمة للحصول على 10/10 (افتراضي 75%).</summary>
    public double ProgressThreshold10 { get; set; } = 0.75;
    /// <summary>نسبة الإنجاز اللازمة للحصول على 9/10 (افتراضي 62.5%).</summary>
    public double ProgressThreshold9 { get; set; } = 0.625;
    /// <summary>نسبة الإنجاز اللازمة للحصول على 8/10 (افتراضي 50%).</summary>
    public double ProgressThreshold8 { get; set; } = 0.5;
    /// <summary>نسبة الإنجاز اللازمة للحصول على 6/10 (افتراضي 37.5%).</summary>
    public double ProgressThreshold6 { get; set; } = 0.375;
    /// <summary>نسبة الإنجاز اللازمة للحصول على 4/10 (افتراضي 25%).</summary>
    public double ProgressThreshold4 { get; set; } = 0.25;

    // ─── أوزان أبعاد تقييم الفترة (نسب نسبية؛ تُطبَّع تلقائياً) ───
    public double WeightAttendance { get; set; } = 1;
    public double WeightHifz { get; set; } = 1;
    public double WeightRevision { get; set; } = 1;
    public double WeightProgress { get; set; } = 1;
    public double WeightMatn { get; set; } = 1;
    public double WeightDress { get; set; } = 1;

    /// <summary>هل يظهر تقييم الفترة للطالب وولي الأمر؟</summary>
    public bool EvaluationsVisibleToStudentsAndParents { get; set; } = true;

    // ─── نقاط الحضور (قد تكون سالبة للغياب؛ رصيد الطالب لا ينزل عن صفر) ───
    /// <summary>نقاط الحضور (حاضر).</summary>
    public int PointsAttendancePresent { get; set; } = 10;
    /// <summary>نقاط الحضور المتأخر.</summary>
    public int PointsAttendanceLate { get; set; } = 5;
    /// <summary>نقاط الغياب بإذن.</summary>
    public int PointsAttendanceExcused { get; set; }
    /// <summary>نقاط الغياب دون إذن.</summary>
    public int PointsAttendanceUnexcused { get; set; }

    // ─── نقاط الحفظ الجديد حسب التقدير («ضعيف ويحتاج مراجعة» = صفر دائماً) ───
    /// <summary>حفظ جديد — ممتاز.</summary>
    public int PointsHifzMemorization { get; set; } = 50;
    /// <summary>حفظ جديد — جيد جداً.</summary>
    public int PointsHifzMemVeryGood { get; set; } = 40;
    /// <summary>حفظ جديد — جيد.</summary>
    public int PointsHifzMemGood { get; set; } = 30;

    // ─── نقاط المراجعة حسب التقدير ───
    /// <summary>مراجعة — ممتاز.</summary>
    public int PointsHifzRevision { get; set; } = 20;
    /// <summary>مراجعة — جيد جداً.</summary>
    public int PointsHifzRevVeryGood { get; set; } = 15;
    /// <summary>مراجعة — جيد.</summary>
    public int PointsHifzRevGood { get; set; } = 10;
    /// <summary>مراجعة — مقبول.</summary>
    public int PointsHifzRevAcceptable { get; set; } = 5;

    /// <summary>نقاط حفظ جزء جديد من متن (جلسة ناجحة) — عند تفعيل المتون.</summary>
    public int PointsMatnMemorization { get; set; } = 20;

    // ─── عناصر التقييم الاختيارية (يختار المركز ما يعتمده في التقييم والنقاط) ───
    /// <summary>المتون: تسجيلها، نقاطها، ودخولها في تقييم الفترة.</summary>
    public bool EnableMatn { get; set; } = true;
    /// <summary>متابعة اللباس ودخوله في تقييم الفترة.</summary>
    public bool EnableDress { get; set; } = true;
    /// <summary>سجل الصلاة للطلاب ومؤشره الاسترشادي.</summary>
    public bool EnablePrayer { get; set; } = true;
    /// <summary>متابعة ولي الأمر في البيت ومؤشرها الاسترشادي.</summary>
    public bool EnableParentHome { get; set; } = true;

    // ─── التقييم الشهري بحسب جلسات الحفظ الجديد الناجحة (هدف 10/10 حسب العمر) ───
    /// <summary>عدد جلسات الحفظ الجديد الناجحة المطلوبة شهرياً لعمر 5–7 سنوات (وأقل من 5 أو عمر غير معروف).</summary>
    public int HifzRatingTargetAge5To7 { get; set; } = 4;
    /// <summary>الهدف الشهري لعمر 8–10 سنوات.</summary>
    public int HifzRatingTargetAge8To10 { get; set; } = 6;
    /// <summary>الهدف الشهري لعمر 11 سنة فأكثر.</summary>
    public int HifzRatingTargetAge11Plus { get; set; } = 8;
    /// <summary>مهمل: الجلسة الناجحة تُحدَّد الآن بسلّم التقديرات الموحّد (GradeScale). يُحذف ضمن خطة تحسين قاعدة البيانات.</summary>
    public string HifzRatingPassingEvaluations { get; set; } = "ممتاز,جيد جداً,جيد,مقبول";

    // ─── قناة إرسال رمز التحقق (OTP) ───
    /// <summary>القناة المفعّلة: WhatsApp أو Sms أو Both (يختار المستخدم عند الطلب).</summary>
    public string OtpChannel { get; set; } = "WhatsApp";

    // ─── التذكيرات ───
    /// <summary>تفعيل تذكير الطالب بالورد اليومي وأوقات الصلاة.</summary>
    public bool StudentRemindersEnabled { get; set; } = true;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}