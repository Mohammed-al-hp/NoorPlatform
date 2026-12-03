<div dir="rtl">

# قاعدة بيانات منصة نور — قبل التقليص (شرح كل جدول وكل عمود)

> **الغرض:** مرجع للنقاش مع المشرف. يصف قاعدة البيانات كما كانت قبل التقليص، أي الفرع `audit/p0-p4-hardening-redesign`.
> **المصدر:** النسخة الاحتياطية للقاعدة المحلية قبل الترحيل (`db-backups/NoorPlatformDb_before_reduce_2026-11-27.bak`)، وكيانات الكود في ذلك الفرع.
> **التصميم بعد التقليص:** كل جدول وعمود في [DATABASE_SCHEMA_AFTER.md](DATABASE_SCHEMA_AFTER.md)، وما دُمج ولماذا في [DATABASE_REFACTORING_PLAN.md](DATABASE_REFACTORING_PLAN.md).
> **الميزات التي يمكن الاستغناء عنها:** القسم 9 في آخر هذا الملف.

### كيف تقرأ هذا الملف
- **الصف** هو سجل واحد في الجدول. مثال: كل جلسة تسميع صف في HifzRecords، وكل طالب صف في Students. «59 صفاً» تعني أن في الجدول 59 سجلاً.
- **0 صفوف** تعني أن الجدول فارغ: الميزة موجودة في المنصة لكن لم يُسجَّل فيها شيء بعد. هذه الأعداد من قاعدة التطوير المحلية (بيانات تجربة لا بيانات مركز حقيقي)، فهي تبيّن ما جُرّب أثناء التطوير، وليست دليلاً قاطعاً على أهمية الميزة.
- **العمود** هو معلومة واحدة تُحفظ لكل صف، مثل اسم الطالب أو تاريخ الجلسة.
- **PK (المفتاح الأساسي):** رقم يميّز كل صف عن غيره.
- **FK ← X (مفتاح أجنبي):** رقم يربط الصف بصف في الجدول X. مثال: `StudentId` في جلسة التسميع يشير إلى الطالب صاحب الجلسة.
- **يقبل الفراغ (NULL):** يجوز أن يبقى العمود بلا قيمة. مثال: تاريخ الميلاد إن لم يُدخَل، وتاريخ السداد لفاتورة لم تُدفع بعد. العمود الذي لا يقبل الفراغ يجب أن تكون له قيمة دائماً، يُدخلها المستخدم أو تضعها المنصة تلقائياً.

---

## 1. نظرة عامة

| الفئة | الجداول | العدد |
|---|---|---|
| الأشخاص والحسابات | AspNetUsers، Students، Teachers، Parents | 4 |
| الحلقات | Circles، CircleEnrollments | 2 |
| المتابعة اليومية | Attendances، HifzRecords، MatnRecords، Matns | 4 |
| الاختبارات الشفوية | OralExamSessions، OralExamQuestions | 2 |
| التقييم التربوي | EvaluationPeriods، StudentPeriodEvaluations، StudentMonthlyTargets، DressRecords، PrayerDailyLogs، PrayerEntries، ParentHomeFeedbacks | 7 |
| التحفيز | CircleStarAwards | 1 |
| التواصل | Messages، Announcements، UserNotifications، MonthlyParentReports | 4 |
| المالية | Payments، Expenses | 2 |
| الإدارة | LibraryItems، WaitingListEntries، PlatformSettings، AuditLogs، ActivityFeeds | 5 |
| **جداول التطبيق** | | **31** (مع AspNetUsers) |
| جداول Identity المساندة | AspNetRoles، AspNetUserRoles، AspNetRoleClaims، AspNetUserClaims، AspNetUserLogins، AspNetUserTokens | 6 |
| **المجموع** | | **37** |
| نظامية (لا تُحتسب) | `__EFMigrationsHistory`، `sysdiagrams` | 2 |

---

## 2. الأشخاص والحسابات

### 2.1 AspNetUsers — حسابات الدخول (73 صفاً)
كل من يدخل المنصة: المشرف والمحفّظ والطالب وولي الأمر. أنشأه إطار ASP.NET Identity، وأضفنا إليه أعمدة المنصة.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم الحساب |
| FullName | nvarchar(max) | الاسم الكامل (أُضيف للمنصة) |
| Role | int | الدور: 0 مشرف، 1 محفّظ، 2 طالب، 3 ولي أمر (أُضيف للمنصة؛ يُقرأ منه الدور في التوكن) |
| UserName / NormalizedUserName | nvarchar(256) · يقبل الفراغ | اسم الدخول: رقم الهاتف الليبي، أو `st######` للطالب بلا هاتف. النسخة «Normalized» بحروف كبيرة للبحث السريع |
| PhoneNumber | nvarchar(450) · يقبل الفراغ | رقم الهاتف، ويُقبل للدخول أيضاً |
| PhoneNumberConfirmed | bit | من Identity: تأكيد الهاتف (غير مستخدم) |
| Email / NormalizedEmail | nvarchar(256) · يقبل الفراغ | من Identity. **أُلغي البريد من المنصة** وتُفرَّغ قيمه |
| EmailConfirmed | bit | من Identity: تأكيد البريد (غير مستخدم) |
| PasswordHash | nvarchar(max) · يقبل الفراغ | كلمة المرور مشفّرة (لا تُحفظ نصاً) |
| SecurityStamp | nvarchar(max) · يقبل الفراغ | بصمة الأمان: تتغير عند تغيير كلمة المرور فتُبطل التوكنات القديمة |
| ConcurrencyStamp | nvarchar(max) · يقبل الفراغ | يمنع تعارض حفظ تعديلين متزامنين |
| LockoutEnabled / LockoutEnd / AccessFailedCount | bit / datetimeoffset / int | قفل الحساب مؤقتاً بعد 5 محاولات دخول خاطئة |
| TwoFactorEnabled | bit | من Identity: التحقق بخطوتين (غير مستخدم؛ رمز التحقق عبر واتساب منفصل) |
| IsActive | bit | الحساب مفعّل أم معطّل (المعطّل لا يدخل) |
| MustChangePassword | bit | كلمة مرور مؤقتة يجب تغييرها عند أول دخول |
| CreatedAt | datetime2 | تاريخ إنشاء الحساب |
| LastLoginAt | datetime2 · يقبل الفراغ | آخر دخول |
| IsSuperAdmin | bit | المدير العام (كل الصلاحيات) |
| AdminPermissions | int | صلاحيات المشرف العادي (أرقام مجمّعة: المالية، الحذف، الإعدادات) |

### 2.2 Students — ملف الطالب (40 صفاً)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم الطالب |
| UserId | int · FK ← AspNetUsers | حساب الطالب |
| CircleId | int · FK ← Circles · يقبل الفراغ | الحلقة الرسمية |
| ParentId | int · FK ← Parents · يقبل الفراغ | ولي الأمر المرتبط بحساب |
| GuardianName | nvarchar(max) | اسم ولي الأمر نصاً (يبقى حتى بعد أرشفة حساب ولي الأمر) |
| ParentPhone | nvarchar(max) | رقم ولي الأمر للتواصل (إشعارات الغياب) |
| GuardianRelationship | int · يقبل الفراغ | صلة القرابة: أب، أم، عم، أخ، خال، أخرى |
| StudentPhone | nvarchar(max) · يقبل الفراغ | هاتف الطالب (يكرر رقم حسابه) |
| DateOfBirth | datetime2 · يقبل الفراغ | تاريخ الميلاد: يحدد هدف التقييم الشهري حسب العمر |
| Residence | nvarchar(max) · يقبل الفراغ | مكان السكن |
| Level | nvarchar(max) | المستوى (مبتدئ/متوسط/متقدم)، يُحسب تلقائياً من الأجزاء المحفوظة |
| Points | int | رصيد النقاط التراكمي |
| Badges | nvarchar(max) · يقبل الفراغ | الشهادات التي مُنحت للطالب («شهادة إتمام جزء عمّ»…)، محفوظة نصاً واحداً بينها فواصل، وتظهر شارات في صفحته. تُضاف عند إصدار شهادة تقدير. فارغ = لم يُمنح شهادة بعد |
| RegistrationDate | datetime2 | تاريخ التسجيل في المركز |
| CreatedAt | datetime2 | تاريخ إنشاء السجل (يكرر RegistrationDate غالباً) |
| IsDeleted | bit | مؤرشف (حذف ناعم: يختفي مع بقاء سجلاته، ويمكن استعادته) |

### 2.3 Teachers — ملف المحفّظ (6 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم المحفّظ (مستقل عن رقم حسابه) |
| UserId | int · FK ← AspNetUsers | حساب المحفّظ |
| Qualification | nvarchar(max) | المؤهل (حافظ، إجازة...) |
| BirthDate | date · يقبل الفراغ | تاريخ الميلاد |
| AverageRating | float | تقييم المحفّظ من 5 يُدخله المشرف |
| IsDeleted | bit | مؤرشف |

### 2.4 Parents — ولي الأمر (11 صفاً)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم ولي الأمر (مستقل عن رقم حسابه) |
| UserId | int · FK ← AspNetUsers | حساب ولي الأمر |
| Phone | nvarchar(max) | رقم الهاتف (يكرر PhoneNumber في حسابه) |
| IsDeleted | bit | مؤرشف |

> **ملاحظة للنقاش:** Teachers وParents جداول ربط شبه فارغة. معظم بياناتها في AspNetUsers، والباقي عمودان أو ثلاثة.

---

## 3. الحلقات

### 3.1 Circles — الحلقات (7 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم الحلقة |
| Name | nvarchar(max) | اسم الحلقة |
| TeacherId | int · FK ← Teachers · يقبل الفراغ | المحفّظ المسؤول |
| Time | nvarchar(max) | موعدها (نص: «بعد العصر») |
| Location | nvarchar(max) | مكانها |
| Icon | nvarchar(max) | أيقونة للعرض |
| IsExtra | bit | حلقة إضافية (دورة صيفية، مراجعة...) لا رسمية |
| ParentCircleId | int · FK ← Circles · يقبل الفراغ | للحلقة الإضافية: الحلقة الرسمية التابعة لها |
| SessionDate | datetime2 · يقبل الفراغ | تاريخ جلسة الحلقة الإضافية إن كانت ليوم واحد |

### 3.2 CircleEnrollments — تسجيل الطلاب في الحلقات الإضافية (0 صفوف)
الطالب له حلقة رسمية واحدة (`Students.CircleId`)، ويمكن تسجيله في حلقات إضافية (علاقة كثير-لكثير).

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| CircleId | int · FK ← Circles | الحلقة الإضافية |
| StudentId | int · FK ← Students | الطالب |
| EnrolledAt | datetime2 | تاريخ التسجيل |

---

## 4. المتابعة اليومية

### 4.1 Attendances — الحضور (622 صفاً)
سجل واحد لكل (طالب، يوم، حلقة)، ويمنع التكرار قيد فريد.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| CircleId | int · FK ← Circles · يقبل الفراغ | الحلقة (رسمية أو إضافية) |
| Date | datetime2 | اليوم (بتوقيت ليبيا) |
| Status | int | 0 حاضر، 1 متأخر، 2 غائب بإذن، 3 غائب بلا إذن |
| Note | nvarchar(max) · يقبل الفراغ | ملاحظة |
| PointsAwarded | int | النقاط التي مُنحت لهذا السجل (لتعديل الرصيد بالفرق عند التغيير) |

### 4.2 HifzRecords — جلسات تسميع القرآن (59 صفاً)
الحفظ الجديد والمراجعة.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| Date | datetime2 | تاريخ الجلسة |
| Type | int | 0 حفظ جديد، 1 مراجعة |
| SurahName | nvarchar(max) | السورة (أو أول سورة في المقطع) |
| ToSurahName | nvarchar(max) · يقبل الفراغ | آخر سورة إن امتد المقطع على أكثر من سورة |
| Verses | nvarchar(max) | الآيات «من-إلى» مثل 1-10 |
| VerseCount | int | عدد الآيات (يُحسب من Verses) |
| StartVerseText / EndVerseText | nvarchar(max) | نص أول آية وآخر آية للعرض |
| RevisionMode | nvarchar(max) · يقبل الفراغ | نمط المراجعة: تسلسلي أو أسئلة |
| SessionDetailsJson | nvarchar(max) · يقبل الفراغ | تفاصيل المراجعة (السور أو الأسئلة) بصيغة JSON |
| Evaluation | nvarchar(max) | التقدير: ممتاز، جيد جداً، جيد، مقبول، ضعيف ويحتاج مراجعة |
| Notes | nvarchar(max) | ملاحظات المحفّظ |
| PointsAwarded | int | النقاط الممنوحة (الجلسة الراسبة صفر) |
| ClientRequestId | nvarchar(64) · يقبل الفراغ | معرّف فريد من تطبيق الهاتف يمنع تكرار الحفظ عند المزامنة بعد انقطاع الإنترنت |

### 4.3 MatnRecords — تسميع المتون (4 صفوف)
مثل التحفة والجزرية.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| Date | datetime2 | التاريخ |
| MatnName | nvarchar(max) | اسم المتن |
| Portion | nvarchar(max) | الجزء المسمَّع (الأبيات) |
| Type | nvarchar(20) | حفظ أو مراجعة |
| Evaluation | nvarchar(max) | التقدير |
| Notes | nvarchar(max) · يقبل الفراغ | ملاحظات |
| RecordedByUserId | int | من سجّل الجلسة |
| PointsAwarded | int | النقاط الممنوحة |

### 4.4 Matns — قائمة المتون المعتمدة (5 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| Name | nvarchar(450) | اسم المتن (فريد) |
| IsActive | bit | مفعّل يظهر في القوائم، أو معطّل |
| CreatedAt | datetime2 | تاريخ الإضافة |

---

## 5. الاختبارات الشفوية

### 5.1 OralExamSessions — جلسة اختبار شفوي (7 صفوف)
مراجعة بنمط الأسئلة: سرد كامل أو تسمية أثمان.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| CircleId | int · FK ← Circles · يقبل الفراغ | الحلقة |
| Date | datetime2 | تاريخ الاختبار |
| Kind | nvarchar(30) | سرد كامل، أو أثمان/مواضع |
| ScopeLabel | nvarchar(max) | نطاق الاختبار («جزء عمّ») |
| Notes | nvarchar(max) · يقبل الفراغ | ملاحظات |
| MaxOpeningsBeforeFail | int | حد الفتحات الذي يُلغى بعده السؤال |
| OverallPercent | float | الدرجة الكلية % (تُحسب آلياً من الأسئلة) |
| OverallGrade | nvarchar(max) | التقدير المقابل للدرجة |
| IsConsideredMemorized | bit | ناجح (الدرجة ≥ 50%) |
| RecordedByUserId | int | من سجّل |
| CreatedAt | datetime2 | وقت التسجيل |

### 5.2 OralExamQuestions — أسئلة الاختبار (8 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| SessionId | int · FK ← OralExamSessions | الجلسة |
| OrderIndex | int | ترتيب السؤال |
| Label | nvarchar(max) | وصف السؤال («الثمن الأول») |
| HesitationCount | int | عدد مرات التردد (خصم 0.5) |
| AlertCount | int | عدد التنبيهات (خصم 1) |
| OpeningCount | int | عدد الفتحات (خصم 2، وتجاوز الحد يُلغي السؤال) |
| ScorePercent | float | درجة السؤال % |
| Impression | nvarchar(max) | التقدير اللفظي |
| IsPassed | bit | ناجح |
| IsCancelled | bit | مُلغى لتجاوز الفتحات (يُحتسب صفراً) |

---

## 6. التقييم التربوي

### 6.1 EvaluationPeriods — فترات التقييم (0 صفوف)
فترة مثل الفصل الدراسي.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| Name | nvarchar(max) | اسم الفترة |
| StartDate / EndDate | datetime2 | بدايتها ونهايتها |
| CircleId | int · FK ← Circles · يقبل الفراغ | لحلقة محددة أو للمركز كله |
| Notes | nvarchar(max) · يقبل الفراغ | ملاحظات |
| CreatedAt | datetime2 | تاريخ الإنشاء |

### 6.2 StudentPeriodEvaluations — تقييم الطالب في فترة (0 صفوف)
درجة كل محور ثم درجة كلية بأوزان الإعدادات.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| PeriodId | int · FK ← EvaluationPeriods | الفترة |
| StudentId | int · FK ← Students | الطالب |
| AttendanceScore | float | درجة الحضور |
| HifzScore | float | جودة الحفظ (الاختبارات + الحفظ اليومي) |
| RevisionScore | float | جودة المراجعة |
| ProgressScore | float | التقدم في الهدف الشهري |
| MatnScore | float | المتون |
| DressScore | float | اللباس |
| PrayerAdvisoryScore | float · يقبل الفراغ | الصلاة (استرشادية) |
| ParentHomeAdvisoryScore | float · يقبل الفراغ | متابعة البيت (استرشادية) |
| IncludeAdvisoryInOverall | bit | هل تدخل الدرجتان الاسترشاديتان في الكلية |
| OverallScore | float | الدرجة الكلية |
| GradeLabel | nvarchar(max) | التقدير الكلي |
| SheikhNotes | nvarchar(max) · يقبل الفراغ | ملاحظات الشيخ |
| EvaluatedByUserId | int | من قيّم |
| EvaluatedAt | datetime2 | وقت التقييم |

### 6.3 StudentMonthlyTargets — الهدف الشهري بالأثمان (صف واحد)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| Year / Month | int | الشهر (قيد فريد: هدف واحد لكل طالب وشهر) |
| TargetAthmanCount | int | الأثمان المطلوبة |
| AchievedAthmanCount | int | الأثمان المنجزة (تُزامَن من الاختبارات الشفوية) |
| ProgressScoreOutOf10 | float | درجة التقدم من 10 (بنسب الإعدادات) |
| IsSpecialMode / SpecialModeNote | bit / nvarchar(max) | وضع خاص (مسابقة، لوحة مراجعة) وسببه |
| Notes | nvarchar(max) · يقبل الفراغ | ملاحظات |
| SetByUserId | int · يقبل الفراغ | من حدّد الهدف |
| UpdatedAt | datetime2 | آخر تعديل |

### 6.4 DressRecords — الالتزام باللباس (0 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| Date | datetime2 | اليوم (سجل واحد لكل طالب ويوم) |
| IsCompliant | bit | ملتزم |
| ScoreOutOf10 | float | درجة اليوم من 10 |
| Note | nvarchar(max) · يقبل الفراغ | ملاحظة |
| RecordedByUserId | int | من سجّل |

### 6.5 PrayerDailyLogs — سجل الصلاة اليومي (6 صفوف)
يرسله الطالب من بوابته.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| Date | datetime2 | اليوم (سجل واحد لكل طالب ويوم) |
| PrayedCount | int · يقبل الفراغ | عدد الصلوات المؤدّاة (مجمّع من PrayerEntries) |
| OnTimeCount | int · يقبل الفراغ | عدد ما صُلّي في وقته (مجمّع) |
| MosquePrayerCount | int | عدد صلوات الجماعة (مجمّع) |
| PrayedInMosque | bit | صلّى في المسجد مرة على الأقل (مجمّع) |
| OnTime | bit | كل الصلوات في وقتها (مجمّع) |
| IsLocked | bit | مُقفل لا يعدّله الطالب |
| SubmittedAt | datetime2 | وقت الإرسال |
| StudentNote | nvarchar(max) · يقبل الفراغ | ملاحظة الطالب |
| SheikhOverrideNote / OverriddenByUserId / OverriddenAt | nvarchar(max) / int / datetime2 · يقبل الفراغ | تعديل الشيخ: ملاحظته ومن عدّل ومتى |

### 6.6 PrayerEntries — كل صلاة من الخمس (5 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| PrayerDailyLogId | int · FK ← PrayerDailyLogs | سجل اليوم |
| Prayer | int | الفجر 0 … العشاء 4 (قيد فريد مع السجل) |
| Prayed | bit | صلّاها |
| InMosque | bit | في المسجد |
| OnTime | bit | في وقتها |
| RecordedAt | datetime2 | وقت التسجيل |

### 6.7 ParentHomeFeedbacks — تقييم ولي الأمر لمتابعة البيت (صفان)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| ParentId | int · FK ← Parents | ولي الأمر |
| WeekStartDate | datetime2 | بداية الأسبوع (تقييم واحد لكل أسبوع) |
| Rating | nvarchar(20) | ممتاز … ضعيف |
| Notes | nvarchar(max) · يقبل الفراغ | ملاحظات |
| SubmittedAt | datetime2 | وقت الإرسال |

---

## 7. التحفيز والتواصل

### 7.1 CircleStarAwards — تسليم مكافأة نجم الشهر (0 صفوف)
النجم نفسه يُحسب من النقاط ولا يُخزَّن. الجدول يحفظ فقط أن المكافأة سُلّمت. في قاعدة التطوير كان اسمه `WeeklyStarAwards` قبل تحويل النجم إلى شهري.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| CircleId | int · FK ← Circles | الحلقة |
| MonthStart | datetime2 | الشهر المكرَّم (مكافأة واحدة لكل حلقة وشهر) |
| StudentId | int · FK ← Students | الطالب المكرَّم |
| Points | int | نقاطه في ذلك الشهر |
| Reward | nvarchar(200) | المكافأة (مصحف، شهادة...) |
| AwardedByUserId | int · FK ← AspNetUsers | من سلّمها |
| AwardedAt | datetime2 | وقت التسليم |

### 7.2 Messages — الرسائل وطلبات الإذن (صف واحد)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| SenderUserId | int · FK ← AspNetUsers | المرسل |
| RecipientType | int | المستلم: محفّظ، إدارة، أسرة |
| RecipientTeacherId | int · FK ← Teachers · يقبل الفراغ | المحفّظ المستلم |
| RecipientUserId | int · FK ← AspNetUsers · يقبل الفراغ | المستخدم المستلم (ولي أمر أو طالب) |
| ParentMessageId | int · FK ← Messages · يقبل الفراغ | الرسالة الأصلية إن كانت هذه رداً (محادثة) |
| Content | nvarchar(max) | النص |
| IsRead | bit | مقروءة |
| CreatedAt | datetime2 | الوقت |
| Kind | nvarchar(20) | رسالة عادية أو طلب إذن غياب |
| StudentId | int · FK ← Students · يقبل الفراغ | الطالب المعني بطلب الإذن |
| LeaveDate | datetime2 · يقبل الفراغ | يوم الغياب المطلوب |
| LeaveStatus / LeaveDecidedAt | nvarchar(20) / datetime2 · يقبل الفراغ | قرار المحفّظ (قيد الانتظار/موافق/مرفوض) ووقته |

### 7.3 Announcements — الإعلانات العامة (4 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| Title / Content | nvarchar(max) | العنوان والنص |
| Target | int | الفئة: الجميع، المحفّظون، الطلاب، أولياء الأمور |
| TeacherId | int · FK ← Teachers · يقبل الفراغ | إن نشره محفّظ يصل لطلاب حلقته فقط |
| Color | nvarchar(max) | لون البطاقة |
| IsActive | bit | ظاهر أم مخفي |
| CreatedAt | datetime2 | تاريخ النشر |

### 7.4 UserNotifications — إشعارات الجرس (9 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| UserId | int · FK ← AspNetUsers | المستلم |
| Kind | nvarchar(30) | النوع: تسميع، غياب، إعلان، رسالة، تقرير شهري، نظام |
| Title | nvarchar(150) | العنوان |
| Body | nvarchar(1000) | النص |
| Link | nvarchar(100) · يقبل الفراغ | الصفحة التي يفتحها |
| StudentId | int · يقبل الفراغ | الطالب المعني |
| IsRead / ReadAt | bit / datetime2 | مقروء ومتى |
| CreatedAt | datetime2 | الوقت |

### 7.5 MonthlyParentReports — سجل التقرير الشهري لولي الأمر (0 صفوف)
يُرسل عبر واتساب، والسجل يمنع إرساله مرتين لنفس الشهر.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| Year / Month | int | الشهر |
| Phone | nvarchar(30) | الرقم الذي أُرسل إليه |
| Content | nvarchar(4000) | نص التقرير |
| Status | nvarchar(20) | أُرسل، جُهّز، فشل، لا رقم |
| Trigger | nvarchar(10) | تلقائي (مجدول) أو يدوي |
| SentByUserId | int · يقبل الفراغ | من أرسله يدوياً |
| CreatedAt | datetime2 | الوقت |

---

## 8. المالية والإدارة

### 8.1 Payments — رسوم أولياء الأمور (5 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| ParentId | int · FK ← Parents | ولي الأمر المطالَب |
| Amount | decimal(18,2) | المبلغ |
| Description | nvarchar(max) | الوصف («رسوم شهر نوفمبر») |
| DueDate | datetime2 | تاريخ الاستحقاق |
| PaidDate | datetime2 · يقبل الفراغ | تاريخ السداد |
| Status | nvarchar(20) | مستحقة، مدفوعة، متأخرة، ملغاة |

### 8.2 Expenses — مصروفات المركز (0 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| Title / Description | nvarchar(max) | العنوان والتفاصيل |
| Amount | decimal(18,2) | المبلغ |
| Date | datetime2 | تاريخ الصرف |
| Category | nvarchar(30) | راتب، عهدة، صيانة، مكافآت، أخرى |
| RecordedByUserId | int · FK ← AspNetUsers · يقبل الفراغ | من سجّلها |

### 8.3 LibraryItems — المكتبة (6 صفوف)
ملفات PDF: مصاحف، متون، تجويد، مناهج.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| Title / Description | nvarchar(max) | العنوان والوصف |
| Category | nvarchar(max) | التصنيف |
| PdfFilePath | nvarchar(max) | مسار الملف على الخادم |
| UploadedByUserId | int · FK ← AspNetUsers | من رفعه |
| CircleId | int · FK ← Circles · يقبل الفراغ | لحلقة محددة أو للجميع |
| DownloadCount | int | عدد التنزيلات |
| CreatedAt | datetime2 | تاريخ الرفع |

### 8.4 WaitingListEntries — قائمة الانتظار (0 صفوف)
الراغبون في التسجيل قبل توفر مكان.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| FullName | nvarchar(max) | اسم الطالب |
| Phone | nvarchar(450) · يقبل الفراغ | هاتفه |
| ParentName / ParentPhone | nvarchar(max) | ولي الأمر ورقمه |
| Age | int · يقبل الفراغ | العمر |
| RequestedLevel | nvarchar(max) | المستوى المطلوب (معلومة فقط) |
| PreferredTime | nvarchar(max) | الوقت المفضل |
| PreferredCircleId | int · FK ← Circles · يقبل الفراغ | الحلقة المفضلة |
| Notes | nvarchar(max) | ملاحظات |
| Status | int | قيد الانتظار، تم التواصل، مقبول، مرفوض |
| RegistrationDate / CreatedAt / UpdatedAt | datetime2 | تاريخ الطلب، والإنشاء (يكرره)، وآخر تعديل |

### 8.5 PlatformSettings — إعدادات المركز (صف واحد، 50 عموداً)
كل إعداد عمود مستقل، فإضافة إعداد جديد تحتاج تعديل الجدول (Migration).

| مجموعة الأعمدة | الشرح |
|---|---|
| Id، UpdatedAt | الرقم، وآخر تعديل |
| CenterName، ContactPhone، Address، Email | بيانات المركز (Email لم يعد مستخدماً) |
| WorkDays، WorkStartTime، WorkEndTime | أيام الدوام وساعاته |
| DefaultMonthlyFee، Currency | الرسوم الشهرية الافتراضية والعملة |
| OralMaxOpeningsBeforeFail، OralHesitationPenalty، OralAlertPenalty، OralOpeningPenalty | قواعد خصم الاختبار الشفوي |
| DefaultMonthlyAthmanTarget، ProgressThreshold10/9/8/6/4 | الهدف الشهري الافتراضي ونسب تحويله إلى درجة |
| WeightAttendance/Hifz/Revision/Progress/Matn/Dress | أوزان محاور تقييم الفترة |
| EvaluationsVisibleToStudentsAndParents | إظهار التقييمات للطلاب وأولياء الأمور |
| PointsAttendancePresent/Late/Excused/Unexcused | نقاط كل حالة حضور |
| PointsHifzMemorization/MemVeryGood/MemGood، PointsHifzRevision/RevVeryGood/RevGood/RevAcceptable، PointsMatnMemorization | نقاط كل تقدير في الحفظ والمراجعة والمتن |
| EnableMatn، EnableDress، EnablePrayer، EnableParentHome | تفعيل عناصر التقييم الاختيارية للمركز |
| HifzRatingTargetAge5To7/8To10/11Plus، HifzRatingPassingEvaluations | هدف التقييم الشهري حسب العمر، والتقديرات الناجحة (الأخير لم يعد مستخدماً) |
| OtpChannel، StudentRemindersEnabled | قناة رمز التحقق (واتساب/SMS) وتذكيرات الطلاب |

### 8.6 AuditLogs — سجل التدقيق (2202 صفاً)
يُملأ تلقائياً عند كل إضافة أو تعديل أو حذف.

| العمود | النوع | الشرح |
|---|---|---|
| Id | uniqueidentifier · PK | — |
| UserId | nvarchar(450) | من قام بالعملية |
| Action | nvarchar(50) | إضافة، تعديل، حذف |
| EntityName / EntityId | nvarchar(100) | الجدول ورقم السجل |
| OldValues / NewValues | nvarchar(max) · يقبل الفراغ | القيم قبل وبعد (JSON)، بدون كلمات المرور |
| Timestamp | datetime2 | الوقت |

### 8.7 ActivityFeeds — «آخر النشاطات» في لوحة التحكم (384 صفاً)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| UserId | int · FK ← AspNetUsers | من قام بالنشاط |
| UserName | nvarchar(max) | اسمه (يكرر AspNetUsers.FullName) |
| ActivityType | nvarchar(max) | النوع: حضور، تسميع، شهادة، طالب جديد... |
| Description | nvarchar(max) | الوصف المعروض |
| Icon / Color | nvarchar(max) | أيقونة ولون للعرض |
| CreatedAt | datetime2 | الوقت |

### 8.8 جداول Identity المساندة (6 جداول) والجداول النظامية

| الجدول | الصفوف | وظيفته | هل تستخدمه المنصة؟ |
|---|---|---|---|
| AspNetRoles | 4 | أسماء الأدوار | **لا**: الدور يُقرأ من `AspNetUsers.Role` |
| AspNetUserRoles | 73 | ربط المستخدم بدوره | **لا**: تكرار لعمود Role |
| AspNetRoleClaims | 0 | صلاحيات مرتبطة بدور | لا |
| AspNetUserClaims | 0 | صلاحيات مرتبطة بمستخدم | لا |
| AspNetUserLogins | 0 | الدخول بحساب خارجي (Google...) | لا |
| AspNetUserTokens | 0 | رموز مخزنة (تحقق بخطوتين...) | لا: رمز التحقق في الذاكرة المؤقتة |
| `__EFMigrationsHistory` | 41 | سجل الترحيلات المطبّقة (أداة EF Core) | نظامي، لا يُذكر في التصميم |
| `sysdiagrams` | 1 | مخطط العلاقات الذي حفظه SSMS | ليس من المشروع |

---

## 9. ميزات ثانوية يمكن الاستغناء عنها (رأي للنقاش)

### 9.1 المعيار
**جوهر المنصة** هو: الطلاب والحلقات، والحضور، والتسميع (حفظ ومراجعة واختبار شفوي)، والتواصل مع ولي الأمر، والصلاحيات وسجل التدقيق. هذا لا يُمس.

أي ميزة غيرها تُقيَّم بثلاثة أسئلة:
1. هل تخدم هدف المشروع (متابعة الحفظ) مباشرة؟
2. هل طلبها المشرف أو المركز صراحةً؟
3. هل استُخدمت فعلاً؟ (عدد الصفوف في قاعدة التطوير)

> **تنبيه مهم:** بعض هذه الميزات جاء من ملاحظات المشرف نفسه، مثل التقييم التربوي ونسب الهدف الشهري. **ما طلبه المشرف يبقى** إلا إن رأى هو حذفه.

### 9.2 التقييم

| الميزة | جداولها (قبل) | الصفوف | رأيي | السبب |
|---|---|---|---|---|
| **المصروفات** | Expenses | 0 | **حذف** | محاسبة المركز الداخلية خارج هدف المشروع، ولم تُستخدم |
| **قائمة الانتظار** | WaitingListEntries | 0 | **حذف** | إدارية ثانوية تُدار ورقياً أو بجدول بسيط، ولم تُستخدم |
| **الحلقات الإضافية** | CircleEnrollments (+ 3 أعمدة في Circles) | 0 | **حذف** | تعقّد الصلاحيات والحضور كثيراً، ولم تُستخدم. البديل: حلقة عادية مؤقتة |
| **سجل تسليم مكافأة النجم** | CircleStarAwards | 0 | **حذف** | النجم يبقى ويُحسب من النقاط، والذي يُحذف هو تسجيل «سُلّمت المكافأة» فقط |
| **التقرير الشهري عبر واتساب** | MonthlyParentReports | 0 | **حذف** أو تبسيط | بوابة ولي الأمر والإشعارات تعرض المعلومات نفسها، ويحتاج إعداد واتساب API |
| **آخر النشاطات** | ActivityFeeds | 384 | **حذف الجدول** (نُفّذ) | سجل التدقيق يغطيه |
| **اللباس** | DressRecords | 0 | اختياري | عنصر تربوي ثانوي، وله مفتاح تعطيل (EnableDress) |
| **متابعة البيت من ولي الأمر** | ParentHomeFeedbacks | 2 | اختياري | استرشادي فقط ولا يدخل في الدرجة افتراضياً |
| **الصلاة** | PrayerDailyLogs + PrayerEntries | 6 + 5 | اختياري | استرشادي، يعتمد على صدق الطالب، وأكثر ميزة استهلاكاً للجداول (جدولان) |
| **فترات التقييم** | EvaluationPeriods + StudentPeriodEvaluations | 0 | **يقرره المشرف** | ميزة كبيرة (17 عموداً) ولم تُستخدم بعد، لكنها من صميم «التقييم التربوي» |
| **الهدف الشهري بالأثمان** | StudentMonthlyTargets | 1 | يبقى إن طلبه المشرف | من ملاحظاته (نسب 10/9/8...) |
| **المكتبة** | LibraryItems | 6 | يبقى | مستخدمة فعلاً، ومفيدة لتوزيع المتون والمصاحف |
| **الرسوم** | Payments | 5 | يبقى | واقعية في المراكز ومستخدمة |
| **المتون** | MatnRecords + Matns | 4 + 5 | يبقى | جزء من التسميع في مراكز التحفيظ |

### 9.3 أثر الحذف على عدد الجداول

**على التصميم القديم (37 جدولاً):**
- حذف المقترح بـ«حذف» وحده (المصروفات، الانتظار، الحلقات الإضافية، سجل المكافأة، التقرير الشهري، النشاطات): **−6 ← 31**.
- ومع جداول Identity غير المستخدمة (−6): **25**.
- ومع الاختياري (اللباس، متابعة البيت، الصلاة ×2): **21**.

إذن **حذف الميزات وحده لا يكفي للوصول إلى 16**. الدمج (TPH) ضروري في كل الأحوال.

**على التصميم الجديد (15 جدولاً):** كثير من هذه الميزات صار **صفوفاً في جداول مدمجة**، فحذفها يقلل الأعمدة لا الجداول:

| ما يُحذف | أثره |
|---|---|
| قائمة الانتظار | −1 جدول (WaitingListEntries) ← 14 |
| الحلقات الإضافية | −1 جدول (CircleEnrollments) ← 13 |
| المصروفات | 0 جداول، وأعمدة أقل في FinancialTransactions |
| سجل المكافأة، والتقرير الشهري، واللباس، والبيت، والصلاة | 0 جداول؛ تنقص أعمدة StudentEvaluations من 40 إلى نحو 25، وأعمدة Notifications من 21 إلى نحو 12 |
| فترات التقييم (إن قرر المشرف) | −1 جدول (EvaluationPeriods) ← 12، وأعمدة أقل كثيراً في StudentEvaluations |

**الخلاصة المقترحة للنقاش:** التصميم المدمج (15 جدولاً) مع حذف **قائمة الانتظار** و**الحلقات الإضافية** يعطي **13 جدولاً**. وحذف **المصروفات** و**سجل المكافأة** و**التقرير الشهري** يخفف الأعمدة. كل ذلك دون المساس بجوهر المنصة. أما العناصر التربوية (اللباس والصلاة والبيت والفترات) فقرارها للمشرف.

</div>
