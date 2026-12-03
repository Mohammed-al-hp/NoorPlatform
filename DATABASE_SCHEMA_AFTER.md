<div dir="rtl">

# قاعدة بيانات منصة نور — بعد التقليص (15 جدولاً: شرح كل جدول وكل عمود)

> **الغرض:** مرجع للنقاش مع المشرف وللكتاب النظري. يصف قاعدة البيانات الحالية في الفرع `db/reduce-tables`.
> **المصدر:** قاعدة التطوير المحلية بعد تطبيق الترحيلات، وكيانات الكود.
> **للمقارنة:** الوضع قبل التقليص في [DATABASE_SCHEMA_BEFORE.md](DATABASE_SCHEMA_BEFORE.md)، وما دُمج ولماذا في [DATABASE_REFACTORING_PLAN.md](DATABASE_REFACTORING_PLAN.md).

### كيف تقرأ هذا الملف
- **الصف:** سجل واحد في الجدول، مثل جلسة تسميع أو طالب. **العمود:** معلومة واحدة تُحفظ لكل صف.
- **PK (المفتاح الأساسي):** رقم يميّز كل صف عن غيره.
- **FK ← X (مفتاح أجنبي):** رقم يربط الصف بصف في الجدول X.
- **يقبل الفراغ:** يجوز أن يبقى العمود بلا قيمة.
- **عدد الصفوف:** من قاعدة التطوير المحلية (بيانات تجربة).
- **عمود «يُستخدم في»:** يظهر في الجداول المدمجة فقط، ويبيّن أي نوع من الصفوف يملأ هذا العمود. الأعمدة الخاصة بنوع واحد تكون فارغة في صفوف الأنواع الأخرى، ولذلك تقبل الفراغ.

---

## 1. نظرة عامة

| # | الجدول | وظيفته | الصفوف | الأعمدة |
|---|---|---|---|---|
| 1 | **AspNetUsers** | كل الحسابات: مشرف، محفّظ، طالب، ولي أمر | 73 | 27 |
| 2 | **Students** | ملف الطالب | 40 | 16 |
| 3 | **Circles** | الحلقات الرسمية والإضافية | 7 | 9 |
| 4 | **CircleEnrollments** | تسجيل الطلاب في الحلقات الإضافية | 0 | 4 |
| 5 | **Attendances** | الحضور اليومي | 622 | 7 |
| 6 | **HifzRecords** | سجلات التسميع: حفظ ومراجعة، متن، اختبار شفوي | 70 | 28 |
| 7 | **StudentEvaluations** | تقييمات الطالب: لباس، صلاة، متابعة البيت، هدف شهري، تقييم فترة، نجم الشهر | 9 | 40 |
| 8 | **EvaluationPeriods** | فترات التقييم | 0 | 7 |
| 9 | **FinancialTransactions** | المعاملات المالية: رسوم (إيراد) ومصروفات | 5 | 12 |
| 10 | **Messages** | الرسائل والردود وطلبات الإذن | 1 | 14 |
| 11 | **Notifications** | إشعارات المستخدمين، الإعلانات، التقارير الشهرية | 13 | 21 |
| 12 | **LibraryItems** | ملفات المكتبة | 6 | 9 |
| 13 | **WaitingListEntries** | قائمة الانتظار | 0 | 14 |
| 14 | **AuditLogs** | سجل التدقيق ونشاطات لوحة التحكم | 2614 | 8 |
| 15 | **Settings** | إعدادات المركز (مفتاح/قيمة) وقائمة المتون | 48 | 3 |

الجدول النظامي `__EFMigrationsHistory` (سجل الترحيلات) لا يُحتسب لأنه ليس من تصميم المنصة.

**طريقة العرض المقترحة في المخطط:** أربع وحدات بدل مخطط واحد كبير.
1. **الأشخاص والحلقات:** AspNetUsers، Students، Circles، CircleEnrollments
2. **المتابعة التعليمية:** Attendances، HifzRecords، StudentEvaluations، EvaluationPeriods
3. **التواصل:** Messages، Notifications
4. **الإدارة:** FinancialTransactions، LibraryItems، WaitingListEntries، Settings، AuditLogs

---

## 2. فكرة الدمج: «جدول واحد لعدة أنواع» (Table-Per-Hierarchy)

أربعة جداول (HifzRecords، StudentEvaluations، FinancialTransactions، Notifications) يحفظ كل منها **عدة أنواع متشابهة**، ويميّز بينها **عمود نوع**.

**مثال:** جلسة حفظ قرآن، وجلسة متن، واختبار شفوي، كلها «طالب سمّع في تاريخ وأخذ تقديراً». لذلك هي صفوف في جدول واحد:

| Id | RecordKind | StudentId | Date | Evaluation | SurahName | MatnName | OverallPercent |
|---|---|---|---|---|---|---|---|
| 1 | Hifz | 22 | 2026-11-18 | ممتاز | الملك | — | — |
| 2 | Matn | 22 | 2026-11-18 | جيد | — | تحفة الأطفال | — |
| 3 | OralExam | 22 | 2026-11-20 | جيد جداً | — | — | 82.5 |

**القواعد:**
- **الأعمدة المشتركة** (الطالب، التاريخ، التقدير، الملاحظات، النقاط) عمود واحد للأنواع كلها.
- **الأعمدة الخاصة بنوع واحد** تبقى فارغة في صفوف الأنواع الأخرى.
- **القيود القديمة** (مثل «سجل صلاة واحد لكل طالب في اليوم») صارت **فهارس فريدة مقيّدة بالنوع**، فلا يتعارض لباس اليوم مع صلاة اليوم.
- **في الكود** يبقى لكل نوع صنفه الخاص، وإطار EF Core يضيف شرط النوع تلقائياً في كل استعلام.

**التفاصيل التابعة بصيغة JSON:** أسئلة الاختبار الشفوي، والصلوات الخمس لليوم، لا تُقرأ ولا تُحفظ إلا مع صفّها الأب. لذلك صارت عموداً نصياً بصيغة JSON داخل الصف بدل جدول مستقل.

---

## 3. الأشخاص والحلقات

### 3.1 AspNetUsers — كل الحسابات (73 صفاً)
المحفّظ وولي الأمر **هما حساباهما**، فلا جدول مستقل لهما. يميّز بينهم عمود `Role`، وبيانات المحفّظ الإضافية أعمدة هنا.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم الحساب، وهو نفسه «رقم المحفّظ» و«رقم ولي الأمر» في الجداول الأخرى |
| FullName | nvarchar(max) | الاسم الكامل |
| Role | int | الدور: 0 مشرف، 1 محفّظ، 2 طالب، 3 ولي أمر (يُقرأ منه الدور في التوكن) |
| UserName / NormalizedUserName | nvarchar(256) · يقبل الفراغ | اسم الدخول: رقم الهاتف الليبي، أو `st######` للطالب بلا هاتف |
| PhoneNumber | nvarchar(450) · يقبل الفراغ | رقم الهاتف، ويُقبل للدخول، وهو رقم التواصل مع ولي الأمر |
| PasswordHash | nvarchar(max) · يقبل الفراغ | كلمة المرور مشفّرة |
| SecurityStamp | nvarchar(max) · يقبل الفراغ | بصمة الأمان: تتغير عند تغيير كلمة المرور فتُبطل الجلسات القديمة |
| ConcurrencyStamp | nvarchar(max) · يقبل الفراغ | يمنع تعارض تعديلين متزامنين |
| LockoutEnabled / LockoutEnd / AccessFailedCount | bit / datetimeoffset / int | قفل الحساب مؤقتاً بعد 5 محاولات دخول خاطئة |
| IsActive | bit | مفعّل أو معطّل (المعطّل لا يدخل) |
| MustChangePassword | bit | كلمة مرور مؤقتة يجب تغييرها عند أول دخول |
| CreatedAt / LastLoginAt | datetime2 | تاريخ الإنشاء وآخر دخول |
| IsSuperAdmin / AdminPermissions | bit / int | المدير العام، وصلاحيات المشرف العادي (المالية، الحذف، الإعدادات) |
| **IsArchived** | bit | **جديد:** أرشفة حساب المحفّظ أو ولي الأمر (يختفي من القوائم مع بقاء سجلاته). كان `IsDeleted` في Teachers وParents |
| **Qualification** | nvarchar(max) · يقبل الفراغ | **جديد** (من Teachers): مؤهل المحفّظ |
| **BirthDate** | date · يقبل الفراغ | **جديد** (من Teachers): تاريخ ميلاد المحفّظ |
| **AverageRating** | float | **جديد** (من Teachers): تقييم المحفّظ من 5 يُدخله المشرف |
| Email / NormalizedEmail / EmailConfirmed | — | أعمدة ثابتة في إطار Identity. البريد أُلغي من المنصة وتُفرَّغ قيمه |
| PhoneNumberConfirmed / TwoFactorEnabled | bit | أعمدة ثابتة في إطار Identity، غير مستخدمة |

### 3.2 Students — ملف الطالب (40 صفاً)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم الطالب |
| UserId | int · FK ← AspNetUsers | حساب الطالب |
| CircleId | int · FK ← Circles · يقبل الفراغ | الحلقة الرسمية |
| ParentId | int · FK ← AspNetUsers · يقبل الفراغ | **حساب** ولي الأمر (كان يشير إلى جدول Parents) |
| GuardianName / ParentPhone | nvarchar(max) | اسم ولي الأمر ورقمه نصاً، ويبقيان حتى بعد أرشفة حسابه لإشعارات الغياب |
| GuardianRelationship | int · يقبل الفراغ | صلة القرابة: أب، أم، عم، أخ، خال، أخرى |
| StudentPhone | nvarchar(max) · يقبل الفراغ | هاتف الطالب |
| DateOfBirth | datetime2 · يقبل الفراغ | تاريخ الميلاد: يحدد هدف التقييم الشهري حسب العمر |
| Residence | nvarchar(max) · يقبل الفراغ | مكان السكن |
| Level | nvarchar(max) | المستوى: مبتدئ (أقل من 5 أجزاء)، متوسط (5–15)، متقدم (15 فأكثر). يُحسب تلقائياً |
| Points | int | رصيد النقاط التراكمي |
| Badges | nvarchar(max) · يقبل الفراغ | الشهادات الممنوحة للطالب، بينها فواصل، وتظهر شارات في صفحته |
| RegistrationDate / CreatedAt | datetime2 | تاريخ التسجيل في المركز وتاريخ إنشاء السجل |
| IsDeleted | bit | مؤرشف (يختفي مع بقاء سجلاته، ويمكن استعادته) |

### 3.3 Circles — الحلقات (7 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | رقم الحلقة |
| Name | nvarchar(max) | اسمها |
| TeacherId | int · FK ← AspNetUsers · يقبل الفراغ | **حساب** المحفّظ المسؤول |
| Time / Location / Icon | nvarchar(max) | الموعد والمكان وأيقونة العرض |
| IsExtra | bit | حلقة إضافية (دورة، مراجعة) لا رسمية |
| ParentCircleId | int · FK ← Circles · يقبل الفراغ | للإضافية: الحلقة الرسمية التابعة لها |
| SessionDate | datetime2 · يقبل الفراغ | تاريخها إن كانت ليوم واحد |

### 3.4 CircleEnrollments — تسجيل الطلاب في الحلقات الإضافية (0 صفوف)
علاقة كثير-لكثير: الطالب في حلقة رسمية واحدة، ويمكن تسجيله في حلقات إضافية.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| CircleId | int · FK ← Circles | الحلقة الإضافية |
| StudentId | int · FK ← Students | الطالب |
| EnrolledAt | datetime2 | تاريخ التسجيل |

---

## 4. المتابعة التعليمية

### 4.1 Attendances — الحضور (622 صفاً)
سجل واحد لكل (طالب، يوم، حلقة)، بقيد فريد.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| StudentId | int · FK ← Students | الطالب |
| CircleId | int · FK ← Circles · يقبل الفراغ | الحلقة |
| Date | datetime2 | اليوم بتوقيت ليبيا |
| Status | int | 0 حاضر، 1 متأخر، 2 غائب بإذن، 3 غائب بلا إذن |
| Note | nvarchar(max) · يقبل الفراغ | ملاحظة |
| PointsAwarded | int | النقاط الممنوحة لهذا السجل |

### 4.2 HifzRecords — سجلات التسميع (70 صفاً)
يجمع ثلاثة أنواع بعمود **`RecordKind`**:

| RecordKind | ما يمثله | الصفوف | كان سابقاً |
|---|---|---|---|
| `Hifz` | جلسة حفظ جديد أو مراجعة للقرآن | 59 | HifzRecords |
| `Matn` | جلسة تسميع متن | 4 | MatnRecords |
| `OralExam` | اختبار شفوي بالأسئلة، والأسئلة نفسها في `QuestionsJson` | 7 | OralExamSessions + OralExamQuestions |

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | رقم السجل |
| RecordKind | nvarchar(10) | الكل | نوع السجل (انظر الجدول السابق) |
| StudentId | int · FK ← Students | الكل | الطالب |
| Date | datetime2 | الكل | تاريخ الجلسة |
| Evaluation | nvarchar(max) · يقبل الفراغ | الكل | التقدير: ممتاز، جيد جداً، جيد، مقبول، ضعيف ويحتاج مراجعة |
| Notes | nvarchar(max) · يقبل الفراغ | الكل | ملاحظات المحفّظ |
| Type | int · يقبل الفراغ | Hifz، Matn | 0 حفظ جديد، 1 مراجعة |
| PointsAwarded | int · يقبل الفراغ | Hifz، Matn | النقاط الممنوحة (الجلسة الراسبة صفر) |
| RecordedByUserId | int · يقبل الفراغ | Matn، OralExam | من سجّل الجلسة |
| SurahName | nvarchar(max) · يقبل الفراغ | Hifz | السورة (أو أولها) |
| ToSurahName | nvarchar(max) · يقبل الفراغ | Hifz | آخر سورة إن امتد المقطع |
| Verses | nvarchar(max) · يقبل الفراغ | Hifz | الآيات «من-إلى» |
| VerseCount | int · يقبل الفراغ | Hifz | عدد الآيات |
| StartVerseText / EndVerseText | nvarchar(max) · يقبل الفراغ | Hifz | نص أول آية وآخرها للعرض |
| RevisionMode | nvarchar(max) · يقبل الفراغ | Hifz | نمط المراجعة: تسلسلي |
| SessionDetailsJson | nvarchar(max) · يقبل الفراغ | Hifz | تفاصيل المراجعة (السور) بصيغة JSON |
| ClientRequestId | nvarchar(64) · يقبل الفراغ | Hifz | معرّف من تطبيق الهاتف يمنع تكرار الحفظ عند المزامنة بعد انقطاع الإنترنت |
| MatnName | nvarchar(max) · يقبل الفراغ | Matn | اسم المتن |
| Portion | nvarchar(max) · يقبل الفراغ | Matn | الجزء المسمَّع (الأبيات) |
| CircleId | int · FK ← Circles · يقبل الفراغ | OralExam | الحلقة |
| Kind | nvarchar(30) · يقبل الفراغ | OralExam | سرد كامل، أو أثمان/مواضع |
| ScopeLabel | nvarchar(max) · يقبل الفراغ | OralExam | نطاق الاختبار («جزء عمّ») |
| MaxOpeningsBeforeFail | int · يقبل الفراغ | OralExam | حد الفتحات الذي يُلغى بعده السؤال |
| OverallPercent | float · يقبل الفراغ | OralExam | الدرجة الكلية %، تُحسب آلياً من الأسئلة |
| IsConsideredMemorized | bit · يقبل الفراغ | OralExam | ناجح (≥ 50%) |
| QuestionsJson | nvarchar(max) · يقبل الفراغ | OralExam | **الأسئلة بصيغة JSON:** لكل سؤال الترتيب والوصف والتردد والتنبيه والفتح والدرجة والتقدير وهل نجح أو أُلغي |
| CreatedAt | datetime2 · يقبل الفراغ | OralExam | وقت التسجيل |

### 4.3 StudentEvaluations — تقييمات الطالب (9 صفوف)
يجمع ستة أنواع بعمود **`EvaluationKind`**:

| EvaluationKind | ما يمثله | الصفوف | قيد التفرد | كان سابقاً |
|---|---|---|---|---|
| `Dress` | الالتزام باللباس في يوم | 0 | واحد لكل (طالب، يوم) | DressRecords |
| `Prayer` | سجل صلاة يوم، والصلوات الخمس في `EntriesJson` | 6 | واحد لكل (طالب، يوم) | PrayerDailyLogs + PrayerEntries |
| `ParentHome` | تقييم ولي الأمر لمتابعة البيت في أسبوع | 2 | واحد لكل (طالب، أسبوع) | ParentHomeFeedbacks |
| `MonthlyTarget` | الهدف الشهري بالأثمان | 1 | واحد لكل (طالب، شهر) | StudentMonthlyTargets |
| `Period` | تقييم الطالب في فترة تقييم | 0 | واحد لكل (فترة، طالب) | StudentPeriodEvaluations |
| `CircleStar` | تسليم مكافأة نجم الشهر | 0 | واحد لكل (حلقة، شهر) | CircleStarAwards |

**الأعمدة المشتركة:**

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | رقم السجل |
| EvaluationKind | nvarchar(20) | الكل | نوع التقييم |
| StudentId | int · FK ← Students | الكل | الطالب |
| Date | datetime2 · يقبل الفراغ | Dress، Prayer، ParentHome، CircleStar | اليوم، أو بداية الأسبوع (البيت)، أو بداية الشهر (النجم) |
| Score | float · يقبل الفراغ | Dress، MonthlyTarget، Period | الدرجة: درجة اليوم من 10، أو درجة التقدم من 10، أو الدرجة الكلية للفترة |
| Grade | nvarchar(50) · يقبل الفراغ | ParentHome، Period | التقدير: تقييم ولي الأمر (ممتاز…ضعيف) أو تقدير الفترة |
| Notes | nvarchar(max) · يقبل الفراغ | Dress، Prayer، ParentHome، MonthlyTarget، Period | الملاحظة: للصلاة ملاحظة الطالب، وللفترة ملاحظات الشيخ |
| RecordedByUserId | int · FK ← AspNetUsers · يقبل الفراغ | Dress، MonthlyTarget، Period، CircleStar | من سجّل أو قيّم أو سلّم المكافأة |
| RecordedAt | datetime2 · يقبل الفراغ | Prayer، ParentHome، MonthlyTarget، Period، CircleStar | وقت الإرسال أو التقييم أو التسليم |

**أعمدة كل نوع:**

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| IsCompliant | bit · يقبل الفراغ | Dress | ملتزم باللباس |
| EntriesJson | nvarchar(max) · يقبل الفراغ | Prayer | **الصلوات الخمس بصيغة JSON:** لكل صلاة هل صلّاها، وفي المسجد، وفي وقتها، ووقت التسجيل |
| PrayedCount / OnTimeCount / MosquePrayerCount | int · يقبل الفراغ | Prayer | عدد ما صُلّي، وما كان في وقته، وصلوات الجماعة (مجمّعة من الصلوات للعرض السريع) |
| PrayedInMosque / OnTime | bit · يقبل الفراغ | Prayer | صلّى جماعة مرة على الأقل، وكل الصلوات في وقتها |
| IsLocked | bit · يقبل الفراغ | Prayer | مُقفل لا يعدّله الطالب |
| SheikhOverrideNote / OverriddenByUserId / OverriddenAt | يقبل الفراغ | Prayer | تعديل الشيخ: ملاحظته ومن عدّل ومتى |
| ParentId | int · FK ← AspNetUsers · يقبل الفراغ | ParentHome | حساب ولي الأمر الذي قيّم |
| Year / Month | int · يقبل الفراغ | MonthlyTarget | الشهر |
| TargetAthmanCount / AchievedAthmanCount | int · يقبل الفراغ | MonthlyTarget | الأثمان المطلوبة والمنجزة |
| IsSpecialMode / SpecialModeNote | bit / nvarchar(max) · يقبل الفراغ | MonthlyTarget | وضع خاص (مسابقة، مراجعة) وسببه |
| PeriodId | int · FK ← EvaluationPeriods · يقبل الفراغ | Period | الفترة |
| AttendanceScore / HifzScore / RevisionScore / ProgressScore / MatnScore / DressScore | float · يقبل الفراغ | Period | درجات المحاور: الحضور، الحفظ، المراجعة، التقدم، المتون، اللباس |
| PrayerAdvisoryScore / ParentHomeAdvisoryScore | float · يقبل الفراغ | Period | درجتا الصلاة ومتابعة البيت (استرشاديتان) |
| IncludeAdvisoryInOverall | bit · يقبل الفراغ | Period | هل تدخل الدرجتان الاسترشاديتان في الكلية |
| CircleId | int · FK ← Circles · يقبل الفراغ | CircleStar | الحلقة |
| Points | int · يقبل الفراغ | CircleStar | نقاط الطالب في ذلك الشهر |
| Reward | nvarchar(200) · يقبل الفراغ | CircleStar | المكافأة المسلّمة |

### 4.4 EvaluationPeriods — فترات التقييم (0 صفوف)
بقي مستقلاً لأن الفترة مشتركة بين طلاب كثيرين، ودمجها يكرر اسمها وتواريخها في كل تقييم.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| Name | nvarchar(max) | اسم الفترة (الفصل الأول…) |
| StartDate / EndDate | datetime2 | بدايتها ونهايتها |
| CircleId | int · FK ← Circles · يقبل الفراغ | لحلقة محددة أو للمركز كله |
| Notes | nvarchar(max) · يقبل الفراغ | ملاحظات |
| CreatedAt | datetime2 | تاريخ الإنشاء |

---

## 5. التواصل

### 5.1 Messages — الرسائل والردود وطلبات الإذن (صف واحد)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| SenderUserId | int · FK ← AspNetUsers | المرسل |
| RecipientType | int | المستلم: محفّظ، إدارة، أسرة |
| RecipientTeacherId | int · FK ← AspNetUsers · يقبل الفراغ | **حساب** المحفّظ المستلم |
| RecipientUserId | int · FK ← AspNetUsers · يقبل الفراغ | المستخدم المستلم (ولي أمر أو طالب) |
| ParentMessageId | int · FK ← Messages · يقبل الفراغ | الرسالة الأصلية إن كانت هذه رداً (محادثة) |
| Content | nvarchar(max) | النص |
| IsRead / CreatedAt | bit / datetime2 | مقروءة، ووقت الإرسال |
| Kind | nvarchar(20) | رسالة عادية أو طلب إذن غياب |
| StudentId | int · FK ← Students · يقبل الفراغ | الطالب المعني بطلب الإذن |
| LeaveDate | datetime2 · يقبل الفراغ | يوم الغياب المطلوب |
| LeaveStatus / LeaveDecidedAt | nvarchar(20) / datetime2 · يقبل الفراغ | قرار المحفّظ (قيد الانتظار/موافق/مرفوض) ووقته |

### 5.2 Notifications — الإشعارات والإعلانات والتقارير الشهرية (13 صفاً)
يجمع ثلاثة أنواع بعمود **`NotificationType`**:

| NotificationType | ما يمثله | الصفوف | كان سابقاً |
|---|---|---|---|
| `User` | إشعار لمستخدم واحد (جرس الإشعارات) | 9 | UserNotifications |
| `Announcement` | إعلان عام لفئة (الجميع، المحفّظون، الطلاب، أولياء الأمور) | 4 | Announcements |
| `MonthlyReport` | سجل التقرير الشهري المرسل لولي الأمر عبر واتساب | 0 | MonthlyParentReports |

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | — |
| NotificationType | nvarchar(20) | الكل | النوع |
| CreatedAt | datetime2 | الكل | الوقت |
| Body | nvarchar(max) · يقبل الفراغ | الكل | النص: نص الإشعار أو الإعلان أو التقرير |
| Title | nvarchar(max) · يقبل الفراغ | User، Announcement | العنوان |
| StudentId | int · FK ← Students · يقبل الفراغ | User، MonthlyReport | الطالب المعني |
| UserId | int · FK ← AspNetUsers · يقبل الفراغ | User | المستلم |
| Kind | nvarchar(30) · يقبل الفراغ | User | سبب الإشعار: تسميع، غياب، إعلان، رسالة، تقرير، نظام |
| Link | nvarchar(100) · يقبل الفراغ | User | الصفحة التي يفتحها |
| IsRead / ReadAt | bit / datetime2 · يقبل الفراغ | User | مقروء ومتى |
| Target | int · يقبل الفراغ | Announcement | الفئة المستهدفة |
| TeacherId | int · FK ← AspNetUsers · يقبل الفراغ | Announcement | إن نشره محفّظ يصل لطلاب حلقته فقط |
| Color / IsActive | nvarchar(max) / bit · يقبل الفراغ | Announcement | لون البطاقة، وظاهر أم مخفي |
| Year / Month | int · يقبل الفراغ | MonthlyReport | شهر التقرير (يمنع إرساله مرتين) |
| Phone | nvarchar(30) · يقبل الفراغ | MonthlyReport | الرقم الذي أُرسل إليه |
| Status | nvarchar(20) · يقبل الفراغ | MonthlyReport | أُرسل، جُهّز، فشل، لا رقم |
| Trigger | nvarchar(10) · يقبل الفراغ | MonthlyReport | تلقائي (مجدول) أو يدوي |
| SentByUserId | int · يقبل الفراغ | MonthlyReport | من أرسله يدوياً |

---

## 6. الإدارة

### 6.1 FinancialTransactions — المعاملات المالية (5 صفوف)
يجمع نوعين بعمود **`Direction`**: `Income` لرسوم أولياء الأمور (5 صفوف، كانت Payments)، و`Expense` لمصروفات المركز (0 صفوف، كانت Expenses).

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | — |
| Direction | nvarchar(10) | الكل | إيراد أو مصروف |
| Amount | decimal(18,2) | الكل | المبلغ |
| Description | nvarchar(max) | الكل | الوصف |
| Date | datetime2 · يقبل الفراغ | الكل | تاريخ الاستحقاق (للرسوم) أو تاريخ الصرف (للمصروف) |
| StudentId | int · FK ← Students · يقبل الفراغ | Income | الطالب |
| ParentId | int · FK ← AspNetUsers · يقبل الفراغ | Income | **حساب** ولي الأمر المطالَب |
| PaidDate | datetime2 · يقبل الفراغ | Income | تاريخ السداد (فارغ = لم تُدفع) |
| Status | nvarchar(20) · يقبل الفراغ | Income | مستحقة، مدفوعة، متأخرة، ملغاة |
| Title | nvarchar(max) · يقبل الفراغ | Expense | عنوان المصروف |
| Category | nvarchar(30) · يقبل الفراغ | Expense | راتب، عهدة، صيانة، مكافآت، أخرى |
| RecordedByUserId | int · FK ← AspNetUsers · يقبل الفراغ | Expense | من سجّله |

### 6.2 LibraryItems — المكتبة (6 صفوف)
ملفات PDF: مصاحف، متون، تجويد، مناهج.

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| Title / Description / Category | nvarchar(max) | العنوان والوصف والتصنيف |
| PdfFilePath | nvarchar(max) | مسار الملف على الخادم |
| UploadedByUserId | int · FK ← AspNetUsers | من رفعه |
| CircleId | int · FK ← Circles · يقبل الفراغ | لحلقة محددة أو للجميع |
| DownloadCount | int | عدد التنزيلات |
| CreatedAt | datetime2 | تاريخ الرفع |

### 6.3 WaitingListEntries — قائمة الانتظار (0 صفوف)

| العمود | النوع | الشرح |
|---|---|---|
| Id | int · PK | — |
| FullName / Phone | nvarchar · Phone يقبل الفراغ | اسم الطالب وهاتفه |
| ParentName / ParentPhone | nvarchar(max) | ولي الأمر ورقمه |
| Age | int · يقبل الفراغ | العمر |
| RequestedLevel / PreferredTime | nvarchar(max) | المستوى المطلوب (معلومة فقط) والوقت المفضل |
| PreferredCircleId | int · FK ← Circles · يقبل الفراغ | الحلقة المفضلة |
| Notes | nvarchar(max) | ملاحظات |
| Status | int | قيد الانتظار، تم التواصل، مقبول، مرفوض |
| RegistrationDate / CreatedAt / UpdatedAt | datetime2 | تاريخ الطلب، والإنشاء، وآخر تعديل |

### 6.4 AuditLogs — سجل التدقيق ونشاطات لوحة التحكم (2614 صفاً)
يُملأ تلقائياً عند كل إضافة أو تعديل أو حذف. **ونشاطات «آخر النشاطات»** في لوحة التحكم صفوف فيه بالإجراء `Activity`، بعد أن كانت جدولاً مستقلاً (ActivityFeeds).

| العمود | النوع | الشرح |
|---|---|---|
| Id | uniqueidentifier · PK | — |
| UserId | nvarchar(450) | من قام بالعملية |
| Action | nvarchar(50) | إضافة (644)، تعديل (1586)، حذف، أو **نشاط** (384) |
| EntityName | nvarchar(100) | الجدول المعدَّل، أو نوع النشاط (حضور، تسميع، شهادة...) |
| EntityId | nvarchar(100) · يقبل الفراغ | رقم السجل المعدَّل |
| OldValues / NewValues | nvarchar(max) · يقبل الفراغ | القيم قبل وبعد (JSON، بدون كلمات المرور). للنشاط: الوصف والأيقونة واللون |
| Timestamp | datetime2 | الوقت |

### 6.5 Settings — إعدادات المركز (48 صفاً)
جدول **مفتاح/قيمة**: كل إعداد صف، بدل جدول بعمود لكل إعداد (كان 50 عموداً). إضافة إعداد جديد لا تحتاج تعديل الجدول.

| العمود | النوع | الشرح |
|---|---|---|
| Key | nvarchar(100) · PK | اسم الإعداد |
| Value | nvarchar(max) | قيمته نصاً بصيغة ثابتة (`true`، `0.5`، `08:00`…) |
| UpdatedAt | datetime2 | آخر تعديل |

**أمثلة على المفاتيح (47 إعداداً + قائمة المتون):**

| المفاتيح | الشرح |
|---|---|
| CenterName، ContactPhone، Address | بيانات المركز |
| WorkDays، WorkStartTime، WorkEndTime | أيام الدوام وساعاته |
| DefaultMonthlyFee، Currency | الرسوم الشهرية والعملة |
| OralMaxOpeningsBeforeFail، OralHesitationPenalty، OralAlertPenalty، OralOpeningPenalty | قواعد خصم الاختبار الشفوي |
| DefaultMonthlyAthmanTarget، ProgressThreshold10…4 | الهدف الشهري ونسب تحويله إلى درجة |
| WeightAttendance…WeightDress | أوزان محاور تقييم الفترة |
| PointsAttendance…، PointsHifz…، PointsMatnMemorization | نقاط الحضور وكل تقدير |
| EnableMatn، EnableDress، EnablePrayer، EnableParentHome | تفعيل عناصر التقييم الاختيارية |
| HifzRatingTargetAge5To7/8To10/11Plus | هدف التقييم الشهري حسب العمر |
| EvaluationsVisibleToStudentsAndParents، OtpChannel، StudentRemindersEnabled | إظهار التقييمات، وقناة رمز التحقق، والتذكيرات |
| **Matns** | **قائمة المتون المعتمدة بصيغة JSON** (رقم واسم ومفعّل/معطّل لكل متن)، بعد أن كانت جدول Matns |

---

## 7. العلاقات الرئيسية (للمخطط)

| من | إلى | المعنى |
|---|---|---|
| Students.UserId | AspNetUsers | حساب الطالب |
| Students.ParentId | AspNetUsers | ولي أمر الطالب (حسابه) |
| Students.CircleId | Circles | الحلقة الرسمية |
| Circles.TeacherId | AspNetUsers | محفّظ الحلقة (حسابه) |
| CircleEnrollments | Circles + Students | الحلقات الإضافية (كثير-لكثير) |
| Attendances / HifzRecords / StudentEvaluations | Students | سجلات الطالب |
| StudentEvaluations.PeriodId | EvaluationPeriods | تقييم الفترة |
| FinancialTransactions | Students + AspNetUsers | رسوم الطالب على ولي أمره |
| Messages | AspNetUsers (+ Students) | المرسل والمستلم (والطالب في طلب الإذن) |
| Notifications | AspNetUsers + Students | المستلم والطالب المعني |
| LibraryItems / WaitingListEntries | Circles | الحلقة المعنية |

</div>
