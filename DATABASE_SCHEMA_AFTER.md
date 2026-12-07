<div dir="rtl">

# قاعدة بيانات منصة نور — التصميم النهائي (10 جداول: شرح كل جدول وكل عمود)

> **الغرض:** المرجع المعتمد للكتاب النظري والمناقشة. يصف قاعدة البيانات النهائية للمنصة.
> **المصدر:** قاعدة التطوير بعد تطبيق كل الترحيلات، وكيانات الكود.
> **للمقارنة:** الوضع قبل التقليص (37 جدولاً) في [DATABASE_SCHEMA_BEFORE.md](DATABASE_SCHEMA_BEFORE.md)، ومراحل الدمج وأسبابها في [DATABASE_REFACTORING_PLAN.md](DATABASE_REFACTORING_PLAN.md).

### كيف تقرأ هذا الملف
- **الصف:** سجل واحد في الجدول، مثل جلسة تسميع أو طالب. **العمود:** معلومة واحدة تُحفظ لكل صف.
- **PK (المفتاح الأساسي):** رقم يميّز كل صف عن غيره.
- **FK ← X (مفتاح أجنبي):** رقم يربط الصف بصف في الجدول X.
- **يقبل الفراغ:** يجوز أن يبقى العمود بلا قيمة.
- **عدد الصفوف:** من قاعدة التطوير المحلية (بيانات تجربة).
- **عمود «يُستخدم في»:** يظهر في الجداول المدمجة، ويبيّن أي نوع من الصفوف يملأ العمود. الأعمدة الخاصة بنوع واحد تبقى فارغة في صفوف الأنواع الأخرى، ولذلك تقبل الفراغ.

---

## 1. نظرة عامة

| # | الجدول | وظيفته | الأعمدة |
|---|---|---|---|
| 1 | **AspNetUsers** | كل الحسابات: مشرف، محفّظ، طالب، ولي أمر | 27 |
| 2 | **Students** | الطلاب المسجّلون، والمتقدّمون في قائمة الانتظار | 23 |
| 3 | **Circles** | الحلقات الرسمية والإضافية، وتسجيلات الطلاب في الحلقات الإضافية | 13 |
| 4 | **Attendances** | الحضور اليومي | 7 |
| 5 | **HifzRecords** | سجلات التسميع: حفظ ومراجعة، متن، اختبار شفوي | 28 |
| 6 | **StudentEvaluations** | التقييمات: فترات التقييم، ولباس، وصلاة، ومتابعة البيت، وهدف شهري، وتقييم فترة، ونجم الشهر | 42 |
| 7 | **FinancialTransactions** | المعاملات المالية: رسوم (إيراد) ومصروفات | 12 |
| 8 | **Messages** | التواصل والسجلات: رسائل، إشعارات، إعلانات، تقارير شهرية، وسجل التدقيق | 30 |
| 9 | **LibraryItems** | ملفات المكتبة | 9 |
| 10 | **Settings** | إعدادات المركز (مفتاح/قيمة) وقائمة المتون | 3 |
| | **المجموع** | | **194** |

الجدول النظامي `__EFMigrationsHistory` (سجل الترحيلات) لا يُحتسب لأنه ليس من تصميم المنصة.

**طريقة العرض المقترحة في المخطط:** ثلاث وحدات.
1. **الأشخاص والحلقات:** AspNetUsers، Students، Circles
2. **المتابعة التعليمية:** Attendances، HifzRecords، StudentEvaluations
3. **التواصل والإدارة:** Messages، FinancialTransactions، LibraryItems، Settings

---

## 2. فكرة التصميم: «جدول واحد لعدة أنواع» (Table-Per-Hierarchy)

سبعة جداول يحفظ كل منها **عدة أنواع متشابهة من الصفوف**، ويميّز بينها **عمود نوع**:

| الجدول | عمود النوع | الأنواع |
|---|---|---|
| Students | `StudentType` | Student، WaitingList |
| Circles | `RowType` | Circle، Enrollment |
| HifzRecords | `RecordKind` | Hifz، Matn، OralExam |
| StudentEvaluations | `EvaluationKind` | PeriodDefinition، Period، Dress، Prayer، ParentHome، MonthlyTarget، CircleStar |
| FinancialTransactions | `Direction` | Income، Expense |
| Messages | `EntryType` | Message، Notification، Announcement، MonthlyReport، Audit |

(AspNetUsers يميّز الأدوار بعمود `Role`.)

**مثال:** جلسة حفظ قرآن، وجلسة متن، واختبار شفوي، كلها «طالب سمّع في تاريخ وأخذ تقديراً»، فهي صفوف في جدول واحد:

| Id | RecordKind | StudentId | Date | Evaluation | SurahName | MatnName | OverallPercent |
|---|---|---|---|---|---|---|---|
| 1 | Hifz | 22 | 2026-11-18 | ممتاز | الملك | — | — |
| 2 | Matn | 22 | 2026-11-18 | جيد | — | تحفة الأطفال | — |
| 3 | OralExam | 22 | 2026-11-20 | جيد جداً | — | — | 82.5 |

**القواعد:**
- **الأعمدة المشتركة** (الطالب، التاريخ، التقدير، الملاحظات…) عمود واحد للأنواع كلها.
- **الأعمدة الخاصة بنوع واحد** تبقى فارغة في صفوف الأنواع الأخرى.
- **القيود القديمة** (مثل «سجل صلاة واحد لكل طالب في اليوم») صارت **فهارس فريدة مقيّدة بالنوع**.
- **في الكود** يبقى لكل نوع صنفه الخاص (Student، WaitingListEntry، Message…)، وإطار EF Core يضيف شرط النوع تلقائياً في كل استعلام. فاستعلام «الطلاب» مثلاً لا يرى المتقدّمين في قائمة الانتظار أبداً.

**التفاصيل التابعة بصيغة JSON:** أسئلة الاختبار الشفوي، والصلوات الخمس لليوم، لا تُقرأ ولا تُحفظ إلا مع صفّها، فهي عمود نصي بصيغة JSON داخل الصف.

**إشارة الصف إلى صف في الجدول نفسه:** تسجيل الطالب في حلقة إضافية يشير إلى صف الحلقة في Circles، وتقييم الطالب في فترة يشير إلى صف الفترة في StudentEvaluations، والرد في Messages يشير إلى الرسالة الأصلية.

---

## 3. الأشخاص والحلقات

### 3.1 AspNetUsers — كل الحسابات (73 صفاً)
المحفّظ وولي الأمر **هما حساباهما**. يميّز بينهم عمود `Role`، وبيانات المحفّظ الإضافية أعمدة هنا.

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
| IsArchived | bit | أرشفة حساب المحفّظ أو ولي الأمر (يختفي من القوائم مع بقاء سجلاته) |
| Qualification / BirthDate / AverageRating | nvarchar(max) / date / float | بيانات المحفّظ: المؤهل، وتاريخ الميلاد، والتقييم من 5 يُدخله المشرف |
| Email / NormalizedEmail / EmailConfirmed | — | أعمدة ثابتة في إطار Identity. البريد أُلغي من المنصة وتُفرَّغ قيمه |
| PhoneNumberConfirmed / TwoFactorEnabled | bit | أعمدة ثابتة في إطار Identity، غير مستخدمة |

### 3.2 Students — الطلاب وقائمة الانتظار (41 صفاً)
نوعان بعمود **`StudentType`**:

| StudentType | ما يمثله | كان سابقاً |
|---|---|---|
| `Student` | طالب مسجّل في المركز، له حساب دخول | Students |
| `WaitingList` | متقدّم لم يُقبل بعد، بلا حساب | WaitingListEntries |

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | الرقم |
| StudentType | nvarchar(12) | الكل | النوع |
| IsDeleted | bit | الكل | مؤرشف (فلتر عام يخفيه من كل الاستعلامات، ويمكن استعادته) |
| GuardianName | nvarchar(max) · يقبل الفراغ | الكل | اسم ولي الأمر |
| ParentPhone | nvarchar(max) · يقبل الفراغ | الكل | رقم ولي الأمر (للمسجّل يبقى حتى بعد أرشفة حساب ولي الأمر لإشعارات الغياب) |
| StudentPhone | nvarchar(450) · يقبل الفراغ | الكل | هاتف الطالب |
| Level | nvarchar(max) · يقبل الفراغ | الكل | للمسجّل: المستوى المحسوب من الأجزاء (مبتدئ < 5، متوسط 5–15، متقدم ≥ 15). للمتقدّم: المستوى الذي ذكره (معلومة فقط) |
| CircleId | int · FK ← Circles · يقبل الفراغ | الكل | للمسجّل: حلقته الرسمية. للمتقدّم: الحلقة المفضلة |
| RegistrationDate / CreatedAt | datetime2 · يقبل الفراغ | الكل | تاريخ التسجيل أو الطلب، وتاريخ إنشاء السجل |
| Notes | nvarchar(max) · يقبل الفراغ | WaitingList | ملاحظات الطلب |
| UserId | int · FK ← AspNetUsers · يقبل الفراغ | Student | حساب الطالب |
| ParentId | int · FK ← AspNetUsers · يقبل الفراغ | Student | حساب ولي الأمر |
| GuardianRelationship | int · يقبل الفراغ | Student | صلة القرابة: أب، أم، عم، أخ، خال، أخرى |
| DateOfBirth | datetime2 · يقبل الفراغ | Student | تاريخ الميلاد: يحدد هدف التقييم الشهري حسب العمر |
| Residence | nvarchar(max) · يقبل الفراغ | Student | مكان السكن |
| Points | int · يقبل الفراغ | Student | رصيد النقاط التراكمي |
| Badges | nvarchar(max) · يقبل الفراغ | Student | الشهادات الممنوحة، بينها فواصل، وتظهر شارات في صفحته |
| FullName | nvarchar(max) · يقبل الفراغ | WaitingList | اسم المتقدّم (للمسجّل يُقرأ الاسم من حسابه) |
| Age | int · يقبل الفراغ | WaitingList | العمر |
| PreferredTime | nvarchar(max) · يقبل الفراغ | WaitingList | الوقت المفضل |
| Status | int · يقبل الفراغ | WaitingList | قيد الانتظار، تم التواصل، مقبول، مرفوض |
| UpdatedAt | datetime2 · يقبل الفراغ | WaitingList | آخر تعديل على الطلب |

### 3.3 Circles — الحلقات وتسجيلات الحلقات الإضافية (7 صفوف)
نوعان بعمود **`RowType`**:

| RowType | ما يمثله | كان سابقاً |
|---|---|---|
| `Circle` | حلقة رسمية أو إضافية (دورة، مراجعة) | Circles |
| `Enrollment` | تسجيل طالب في حلقة إضافية، يشير إلى صف الحلقة في الجدول نفسه | CircleEnrollments |

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | الرقم |
| RowType | nvarchar(12) | الكل | النوع |
| Name | nvarchar(max) · يقبل الفراغ | Circle | اسم الحلقة |
| TeacherId | int · FK ← AspNetUsers · يقبل الفراغ | Circle | حساب المحفّظ المسؤول |
| Time / Location / Icon | nvarchar(max) · يقبل الفراغ | Circle | الموعد والمكان وأيقونة العرض |
| IsExtra | bit · يقبل الفراغ | Circle | حلقة إضافية لا رسمية |
| ParentCircleId | int · FK ← Circles · يقبل الفراغ | Circle | للإضافية: الحلقة الرسمية التابعة لها |
| SessionDate | datetime2 · يقبل الفراغ | Circle | تاريخ الإضافية إن كانت ليوم واحد |
| CircleId | int · FK ← Circles · يقبل الفراغ | Enrollment | الحلقة الإضافية المسجَّل فيها (تسجيل واحد لكل حلقة وطالب) |
| StudentId | int · FK ← Students · يقبل الفراغ | Enrollment | الطالب |
| EnrolledAt | datetime2 · يقبل الفراغ | Enrollment | تاريخ التسجيل |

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
ثلاثة أنواع بعمود **`RecordKind`**:

| RecordKind | ما يمثله | كان سابقاً |
|---|---|---|
| `Hifz` | جلسة حفظ جديد أو مراجعة للقرآن | HifzRecords |
| `Matn` | جلسة تسميع متن | MatnRecords |
| `OralExam` | اختبار شفوي بالأسئلة، والأسئلة في `QuestionsJson` | OralExamSessions + OralExamQuestions |

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | رقم السجل |
| RecordKind | nvarchar(10) | الكل | النوع |
| StudentId | int · FK ← Students | الكل | الطالب |
| Date | datetime2 | الكل | تاريخ الجلسة |
| Evaluation | nvarchar(max) · يقبل الفراغ | الكل | التقدير: ممتاز، جيد جداً، جيد، مقبول، ضعيف ويحتاج مراجعة |
| Notes | nvarchar(max) · يقبل الفراغ | الكل | ملاحظات المحفّظ |
| Type | int · يقبل الفراغ | Hifz، Matn | 0 حفظ جديد، 1 مراجعة |
| PointsAwarded | int · يقبل الفراغ | Hifz، Matn | النقاط الممنوحة (الجلسة الراسبة صفر) |
| RecordedByUserId | int · يقبل الفراغ | Matn، OralExam | من سجّل الجلسة |
| SurahName / ToSurahName | nvarchar(max) · يقبل الفراغ | Hifz | السورة، وآخر سورة إن امتد المقطع |
| Verses / VerseCount | nvarchar(max) / int · يقبل الفراغ | Hifz | الآيات «من-إلى» وعددها |
| StartVerseText / EndVerseText | nvarchar(max) · يقبل الفراغ | Hifz | نص أول آية وآخرها للعرض |
| RevisionMode / SessionDetailsJson | nvarchar(max) · يقبل الفراغ | Hifz | نمط المراجعة وتفاصيلها (السور) بصيغة JSON |
| ClientRequestId | nvarchar(64) · يقبل الفراغ | Hifz | معرّف من تطبيق الهاتف يمنع تكرار الحفظ عند المزامنة بعد انقطاع الإنترنت |
| MatnName / Portion | nvarchar(max) · يقبل الفراغ | Matn | اسم المتن والجزء المسمَّع |
| CircleId | int · FK ← Circles · يقبل الفراغ | OralExam | الحلقة |
| Kind / ScopeLabel | nvarchar · يقبل الفراغ | OralExam | نوع الاختبار (سرد كامل أو أثمان) ونطاقه |
| MaxOpeningsBeforeFail | int · يقبل الفراغ | OralExam | حد الفتحات الذي يُلغى بعده السؤال |
| OverallPercent / IsConsideredMemorized | float / bit · يقبل الفراغ | OralExam | الدرجة الكلية المحسوبة آلياً، وناجح (≥ 50%) |
| QuestionsJson | nvarchar(max) · يقبل الفراغ | OralExam | الأسئلة بصيغة JSON: الترتيب والوصف والتردد والتنبيه والفتح والدرجة والتقدير ونجح أو أُلغي |
| CreatedAt | datetime2 · يقبل الفراغ | OralExam | وقت التسجيل |

### 4.3 StudentEvaluations — التقييمات (10 صفوف)
سبعة أنواع بعمود **`EvaluationKind`**:

| EvaluationKind | ما يمثله | قيد التفرد | كان سابقاً |
|---|---|---|---|
| `PeriodDefinition` | فترة تقييم (الفصل الأول…) مشتركة بين الطلاب، بلا طالب | — | EvaluationPeriods |
| `Period` | تقييم طالب في فترة، يشير إلى صف الفترة في الجدول نفسه | واحد لكل (فترة، طالب) | StudentPeriodEvaluations |
| `Dress` | الالتزام باللباس في يوم | واحد لكل (طالب، يوم) | DressRecords |
| `Prayer` | سجل صلاة يوم، والصلوات الخمس في `EntriesJson` | واحد لكل (طالب، يوم) | PrayerDailyLogs + PrayerEntries |
| `ParentHome` | تقييم ولي الأمر لمتابعة البيت في أسبوع | واحد لكل (طالب، أسبوع) | ParentHomeFeedbacks |
| `MonthlyTarget` | الهدف الشهري بالأثمان | واحد لكل (طالب، شهر) | StudentMonthlyTargets |
| `CircleStar` | تسليم مكافأة نجم الشهر | واحد لكل (حلقة، شهر) | CircleStarAwards |

**الأعمدة المشتركة:**

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | رقم السجل |
| EvaluationKind | nvarchar(20) | الكل | النوع |
| StudentId | int · FK ← Students · يقبل الفراغ | الكل عدا PeriodDefinition | الطالب |
| Date | datetime2 · يقبل الفراغ | PeriodDefinition، Dress، Prayer، ParentHome، CircleStar | بداية الفترة، أو اليوم، أو بداية الأسبوع، أو بداية الشهر |
| Score | float · يقبل الفراغ | Dress، MonthlyTarget، Period | درجة اليوم من 10، أو درجة التقدم من 10، أو الدرجة الكلية للفترة |
| Grade | nvarchar(50) · يقبل الفراغ | ParentHome، Period | تقييم ولي الأمر (ممتاز…ضعيف) أو تقدير الفترة |
| Notes | nvarchar(max) · يقبل الفراغ | PeriodDefinition، Dress، Prayer، ParentHome، MonthlyTarget، Period | الملاحظة (للصلاة ملاحظة الطالب، وللفترة ملاحظات الشيخ) |
| CircleId | int · FK ← Circles · يقبل الفراغ | PeriodDefinition، CircleStar | الحلقة (فارغ في الفترة = للمركز كله) |
| RecordedByUserId | int · FK ← AspNetUsers · يقبل الفراغ | Dress، MonthlyTarget، Period، CircleStar | من سجّل أو قيّم أو سلّم المكافأة |
| RecordedAt | datetime2 · يقبل الفراغ | الكل عدا Dress | وقت الإنشاء أو الإرسال أو التقييم أو التسليم |

**أعمدة كل نوع:**

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Name / EndDate | nvarchar(200) / datetime2 · يقبل الفراغ | PeriodDefinition | اسم الفترة وتاريخ نهايتها |
| PeriodId | int · FK ← StudentEvaluations · يقبل الفراغ | Period | صف الفترة |
| AttendanceScore / HifzScore / RevisionScore / ProgressScore / MatnScore / DressScore | float · يقبل الفراغ | Period | درجات المحاور |
| PrayerAdvisoryScore / ParentHomeAdvisoryScore / IncludeAdvisoryInOverall | float / bit · يقبل الفراغ | Period | الدرجتان الاسترشاديتان، وهل تدخلان في الكلية |
| IsCompliant | bit · يقبل الفراغ | Dress | ملتزم باللباس |
| EntriesJson | nvarchar(max) · يقبل الفراغ | Prayer | الصلوات الخمس بصيغة JSON: صلّاها، في المسجد، في وقتها، وقت التسجيل |
| PrayedCount / OnTimeCount / MosquePrayerCount / PrayedInMosque / OnTime | int / bit · يقبل الفراغ | Prayer | قيم مجمّعة من الصلوات للعرض السريع |
| IsLocked / SheikhOverrideNote / OverriddenByUserId / OverriddenAt | يقبل الفراغ | Prayer | القفل وتعديل الشيخ |
| ParentId | int · FK ← AspNetUsers · يقبل الفراغ | ParentHome | حساب ولي الأمر الذي قيّم |
| Year / Month / TargetAthmanCount / AchievedAthmanCount / IsSpecialMode / SpecialModeNote | يقبل الفراغ | MonthlyTarget | الشهر، والأثمان المطلوبة والمنجزة، والوضع الخاص وسببه |
| Points / Reward | int / nvarchar(200) · يقبل الفراغ | CircleStar | نقاط الطالب في الشهر، والمكافأة المسلّمة |

---

## 5. التواصل والإدارة

### 5.1 Messages — التواصل والسجلات (أكثر من 2600 صف)
خمسة أنواع بعمود **`EntryType`**:

| EntryType | ما يمثله | كان سابقاً |
|---|---|---|
| `Message` | رسالة بين الأسرة والمحفّظ أو الإدارة، وطلب إذن غياب، والردود (المحادثة) | Messages |
| `Notification` | إشعار لمستخدم واحد (جرس الإشعارات) | UserNotifications |
| `Announcement` | إعلان عام لفئة (الجميع، المحفّظون، الطلاب، أولياء الأمور) | Announcements |
| `MonthlyReport` | سجل التقرير الشهري المرسل لولي الأمر (يمنع إرساله مرتين) | MonthlyParentReports |
| `Audit` | سجل التدقيق: كل إضافة وتعديل وحذف، ونشاطات لوحة التحكم | AuditLogs + ActivityFeeds |

**الأعمدة المشتركة:**

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | الرقم |
| EntryType | nvarchar(20) | الكل | النوع |
| CreatedAt | datetime2 · يقبل الفراغ | الكل | وقت الإرسال أو النشر أو العملية |
| Content | nvarchar(max) · يقبل الفراغ | Message، Notification، Announcement، MonthlyReport | النص |
| Kind | nvarchar(30) · يقبل الفراغ | Message، Notification، Audit | للرسالة: عادية أو طلب إذن. للإشعار: سببه (تسميع، غياب، إعلان، رسالة…). للتدقيق: الإجراء (إضافة، تعديل، حذف، نشاط) |
| SenderUserId | int · FK ← AspNetUsers · يقبل الفراغ | Message، Announcement، MonthlyReport | المرسل، أو المحفّظ ناشر الإعلان (فارغ = الإدارة)، أو من أرسل التقرير يدوياً |
| RecipientUserId | int · FK ← AspNetUsers · يقبل الفراغ | Message، Notification | المستلم |
| StudentId | int · FK ← Students · يقبل الفراغ | Message، Notification، MonthlyReport | الطالب المعني |
| Title | nvarchar(max) · يقبل الفراغ | Notification، Announcement | العنوان |
| IsRead | bit · يقبل الفراغ | Message، Notification | مقروء |
| Status | nvarchar(20) · يقبل الفراغ | Message، MonthlyReport | قرار طلب الإذن (قيد الانتظار/موافق/مرفوض)، أو حالة إرسال التقرير (أُرسل، جُهّز، فشل، لا رقم) |

**أعمدة كل نوع:**

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| RecipientType | int · يقبل الفراغ | Message | المستلم: محفّظ، إدارة، أسرة |
| RecipientTeacherId | int · FK ← AspNetUsers · يقبل الفراغ | Message | حساب المحفّظ المستلم |
| ParentMessageId | int · FK ← Messages · يقبل الفراغ | Message | الرسالة الأصلية إن كانت هذه رداً |
| LeaveDate / LeaveDecidedAt | datetime2 · يقبل الفراغ | Message | يوم الغياب المطلوب، ووقت القرار |
| Link / ReadAt | nvarchar(100) / datetime2 · يقبل الفراغ | Notification | الصفحة التي يفتحها الإشعار، ووقت قراءته |
| Target / Color / IsActive | int / nvarchar / bit · يقبل الفراغ | Announcement | الفئة المستهدفة، ولون البطاقة، وظاهر أم مخفي |
| Year / Month / Phone / Trigger | يقبل الفراغ | MonthlyReport | شهر التقرير، والرقم المرسل إليه، وتلقائي أو يدوي |
| ActorId | nvarchar(450) · يقبل الفراغ | Audit | من قام بالعملية (رقم المستخدم أو System) |
| EntityName / EntityId | nvarchar(100) · يقبل الفراغ | Audit | الجدول ورقم السجل المعدَّل، أو نوع النشاط |
| OldValues / NewValues | nvarchar(max) · يقبل الفراغ | Audit | القيم قبل وبعد بصيغة JSON (بدون كلمات المرور). للنشاط: الوصف والأيقونة واللون |

### 5.2 FinancialTransactions — المعاملات المالية (5 صفوف)
نوعان بعمود **`Direction`**: `Income` لرسوم أولياء الأمور (كانت Payments)، و`Expense` لمصروفات المركز (كانت Expenses).

| العمود | النوع | يُستخدم في | الشرح |
|---|---|---|---|
| Id | int · PK | الكل | — |
| Direction | nvarchar(10) | الكل | إيراد أو مصروف |
| Amount | decimal(18,2) | الكل | المبلغ |
| Description | nvarchar(max) | الكل | الوصف |
| Date | datetime2 · يقبل الفراغ | الكل | تاريخ الاستحقاق (للرسوم) أو تاريخ الصرف (للمصروف) |
| StudentId | int · FK ← Students · يقبل الفراغ | Income | الطالب |
| ParentId | int · FK ← AspNetUsers · يقبل الفراغ | Income | حساب ولي الأمر المطالَب |
| PaidDate | datetime2 · يقبل الفراغ | Income | تاريخ السداد (فارغ = لم تُدفع) |
| Status | nvarchar(20) · يقبل الفراغ | Income | مستحقة، مدفوعة، متأخرة، ملغاة |
| Title / Category | nvarchar · يقبل الفراغ | Expense | عنوان المصروف وتصنيفه (راتب، عهدة، صيانة، مكافآت، أخرى) |
| RecordedByUserId | int · FK ← AspNetUsers · يقبل الفراغ | Expense | من سجّله |

### 5.3 LibraryItems — المكتبة (6 صفوف)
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

### 5.4 Settings — إعدادات المركز (48 صفاً)
جدول **مفتاح/قيمة**: كل إعداد صف، فإضافة إعداد جديد لا تحتاج تعديل الجدول.

| العمود | النوع | الشرح |
|---|---|---|
| Key | nvarchar(100) · PK | اسم الإعداد |
| Value | nvarchar(max) | قيمته نصاً بصيغة ثابتة (`true`، `0.5`، `08:00`…) |
| UpdatedAt | datetime2 | آخر تعديل |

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
| **Matns** | قائمة المتون المعتمدة بصيغة JSON (رقم واسم ومفعّل/معطّل لكل متن) |

---

## 6. العلاقات الرئيسية (للمخطط)

| من | إلى | المعنى |
|---|---|---|
| Students.UserId / ParentId | AspNetUsers | حساب الطالب، وحساب ولي أمره |
| Students.CircleId | Circles | الحلقة الرسمية (أو المفضلة للمتقدّم) |
| Circles.TeacherId | AspNetUsers | محفّظ الحلقة |
| Circles (Enrollment).CircleId / StudentId | Circles / Students | تسجيل الطالب في حلقة إضافية |
| Attendances / HifzRecords / StudentEvaluations | Students | سجلات الطالب |
| StudentEvaluations (Period).PeriodId | StudentEvaluations | تقييم الطالب في فترة |
| FinancialTransactions | Students + AspNetUsers | رسوم الطالب على ولي أمره، ومن سجّل المصروف |
| Messages.SenderUserId / RecipientUserId | AspNetUsers | المرسل والمستلم |
| Messages.StudentId | Students | الطالب المعني بطلب الإذن أو الإشعار أو التقرير |
| Messages.ParentMessageId | Messages | الرد على رسالة |
| LibraryItems | AspNetUsers + Circles | من رفع الملف، والحلقة المعنية |

</div>
