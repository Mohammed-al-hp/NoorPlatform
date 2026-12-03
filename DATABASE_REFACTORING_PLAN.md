<div dir="rtl">

# قاعدة بيانات منصة نور — بعد التقليص

> **الحالة:** مُنفَّذ في الفرع `db/reduce-tables` (2026-11-27)، ولم يُدمج في الفرع الرئيسي بعد.
> **الدافع:** ملاحظة لجنة المناقشة والمشرف أن عدد الجداول كبير، والمطلوب ألا يتجاوز 16 جدولاً.
> **النتيجة:** من **37 جدولاً إلى 15**، ومن **370 عموداً إلى 219**، دون حذف أي ميزة.
> **الجداول الخمسة عشر بالتفصيل** (كل جدول وكل عمود ووظيفته): [DATABASE_SCHEMA_AFTER.md](DATABASE_SCHEMA_AFTER.md).
> **الوضع قبل التقليص** (كل جدول وكل عمود ووظيفته)، ورأي في **الميزات الثانوية** التي يمكن حذفها: [DATABASE_SCHEMA_BEFORE.md](DATABASE_SCHEMA_BEFORE.md).

---

## 1. قبل وبعد

| | قبل | بعد |
|---|---|---|
| جداول التطبيق | 30 | **14** |
| جداول ASP.NET Identity | 7 | **1** (AspNetUsers) |
| **المجموع** | **37** | **15** |
| الأعمدة | 370 | 219 |
| جداول نظامية لا تُحتسب | `__EFMigrationsHistory`، `sysdiagrams` | `__EFMigrationsHistory` فقط |

`__EFMigrationsHistory` تنشئه أداة الترحيل (EF Core) لتتبّع الإصدارات، ولا يحوي بيانات المنصة. أما `sysdiagrams` فينشئه SSMS عند فتح المخطط، وقد حُذف.

---

## 2. الجداول الخمسة عشر

| # | الجدول | ما يحفظه | الأعمدة |
|---|---|---|---|
| 1 | **AspNetUsers** | كل الحسابات: المشرف، المحفّظ، ولي الأمر، الطالب (عمود `Role`). بيانات المحفّظ (المؤهل، تاريخ الميلاد، التقييم) والأرشفة (`IsArchived`) أعمدة فيه | 27 |
| 2 | **Students** | ملف الطالب: الحلقة، ولي الأمر، النقاط، المستوى، بيانات التواصل | 16 |
| 3 | **Circles** | الحلقات الرسمية والإضافية ومحفّظ كل حلقة | 9 |
| 4 | **CircleEnrollments** | تسجيل الطلاب في الحلقات الإضافية (علاقة كثير-لكثير) | 4 |
| 5 | **Attendances** | الحضور: سجل واحد لكل (طالب، يوم، حلقة) | 7 |
| 6 | **HifzRecords** | سجلات التسميع بأنواعها الثلاثة: حفظ ومراجعة، متن، اختبار شفوي (عمود `RecordKind`) | 28 |
| 7 | **StudentEvaluations** | تقييمات الطالب بأنواعها الستة: اللباس، الصلاة، متابعة البيت، الهدف الشهري، تقييم الفترة، نجم الشهر (عمود `EvaluationKind`) | 40 |
| 8 | **EvaluationPeriods** | فترات التقييم المشتركة بين الطلاب | 7 |
| 9 | **FinancialTransactions** | المعاملات المالية: رسوم أولياء الأمور (إيراد) والمصروفات (عمود `Direction`) | 12 |
| 10 | **Messages** | المراسلات والردود وطلبات الإذن | 14 |
| 11 | **Notifications** | الإشعارات الشخصية والإعلانات العامة والتقارير الشهرية لأولياء الأمور (عمود `NotificationType`) | 21 |
| 12 | **LibraryItems** | ملفات المكتبة | 9 |
| 13 | **WaitingListEntries** | قائمة الانتظار | 14 |
| 14 | **AuditLogs** | سجل التدقيق (كل إضافة وتعديل وحذف)، ونشاطات لوحة التحكم | 8 |
| 15 | **Settings** | إعدادات المركز مفتاح/قيمة، ومنها قائمة المتون | 3 |

**طريقة العرض المقترحة للجنة:** أربع وحدات بدل مخطط واحد كبير:
1. **الأشخاص والحلقات:** AspNetUsers، Students، Circles، CircleEnrollments
2. **المتابعة التعليمية:** Attendances، HifzRecords، StudentEvaluations، EvaluationPeriods
3. **التواصل:** Messages، Notifications
4. **الإدارة:** FinancialTransactions، LibraryItems، WaitingListEntries، Settings، AuditLogs

---

## 3. ماذا دُمج وكيف

### 3.1 الأسلوب: وراثة «جدول واحد للتسلسل» (Table-Per-Hierarchy)

الأنواع المتشابهة في الشكل (طالب + تاريخ + تقدير + ملاحظة) صارت صفوفاً في جدول واحد، ويميّز بينها **عمود نوع**. في الكود يبقى لكل نوع صنفه (`HifzRecord`، `MatnRecord`، `OralExamSession`...)، و EF Core يضيف شرط النوع تلقائياً في كل استعلام. لذلك بقي منطق المنصة كما هو.

الأعمدة ذات المعنى الواحد **مشتركة** بين الأنواع، مثل `Date` و`Score` و`Grade` و`Notes` و`RecordedByUserId` و`RecordedAt` و`PointsAwarded`، بدل تكرارها لكل نوع.

القيود الفريدة القديمة بقيت **فهارس فريدة مصفّاة بالنوع**. مثال: لباس واحد لكل (طالب، يوم) بشرط `EvaluationKind = 'Dress'`، وصلاة واحدة لكل (طالب، يوم) بشرط `'Prayer'`.

| الجدول الجديد | عمود النوع | الجداول القديمة المدمجة فيه |
|---|---|---|
| HifzRecords | `RecordKind`: Hifz / Matn / OralExam | HifzRecords، MatnRecords، OralExamSessions، OralExamQuestions |
| StudentEvaluations | `EvaluationKind`: Dress / Prayer / ParentHome / MonthlyTarget / Period / CircleStar | DressRecords، PrayerDailyLogs، PrayerEntries، ParentHomeFeedbacks، StudentMonthlyTargets، StudentPeriodEvaluations، CircleStarAwards |
| FinancialTransactions | `Direction`: Income / Expense | Payments، Expenses |
| Notifications | `NotificationType`: User / Announcement / MonthlyReport | UserNotifications، Announcements، MonthlyParentReports |

### 3.2 التفاصيل التابعة صارت عمود JSON في الصف نفسه

| قبل | بعد | المبرر |
|---|---|---|
| جدول `OralExamQuestions` (سؤال لكل صف) | عمود `QuestionsJson` في صف الاختبار | الأسئلة لا تُقرأ ولا تُحفظ إلا مع جلستها، ولا يُبحث بها منفردة |
| جدول `PrayerEntries` (صلاة لكل صف) | عمود `EntriesJson` في صف يوم الصلاة | الصلوات الخمس جزء من سجل اليوم الواحد |

### 3.3 المحفّظ وولي الأمر هما حساباهما

| قبل | بعد |
|---|---|
| `Teachers` (Id, UserId, Qualification, BirthDate, AverageRating, IsDeleted) | أعمدة في `AspNetUsers`، والمحفّظ = مستخدم بدور Teacher |
| `Parents` (Id, UserId, Phone, IsDeleted) | ولي الأمر = مستخدم بدور Parent، ورقمه هو `PhoneNumber` |

`TeacherId` و`ParentId` في الجداول الأخرى صارا رقمي مستخدمين، ونقلت الترحيلات القيم القديمة إليهما.

### 3.4 جداول حُذفت لأن غيرها يؤدي عملها

| الجدول | البديل |
|---|---|
| `AspNetRoles`، `AspNetUserRoles`، `AspNetRoleClaims` | الدور عمود `Role` في المستخدم، ويُقرأ منه في التوكن |
| `AspNetUserClaims`، `AspNetUserLogins`، `AspNetUserTokens` | غير مستخدمة (لا دخول خارجي ولا Claims؛ رمز التحقق في الذاكرة المؤقتة) |
| `ActivityFeeds` (آخر النشاطات) | صفوف في `AuditLogs` بالإجراء `Activity` |
| `PlatformSettings` (47 عموداً) | `Settings` مفتاح/قيمة: إعداد جديد لا يحتاج تعديل الجدول |
| `Matns` | إعداد واحد في `Settings` (المفتاح `Matns`) |

---

## 4. لماذا لم نقلّص أكثر

| الدمج الممكن | سبب الرفض |
|---|---|
| `EvaluationPeriods` داخل `StudentEvaluations` | الفترة كيان مشترك بين طلاب كثيرين، ودمجها يكرر اسمها وتواريخها في كل تقييم |
| `WaitingListEntries` داخل `Students` | المنتظر ليس له حساب ولا حلقة بعد، فيصير نصف أعمدة الطالب فارغاً |
| `Notifications` داخل `Messages` | المحادثة لها مرسل ومستلم وردود، والإشعار ليس كذلك |
| `Attendances` داخل `StudentEvaluations` | الحضور جوهر النظام وله قيد فريد خاص بالحلقة |

ما دون ذلك يتحول إلى «جدول عام لكل شيء» (EAV)، وهو نمط يُنتقد أكثر من كثرة الجداول.

---

## 5. الترحيلات (Migrations)

ثمانية ترحيلات بالترتيب. كل ترحيل ينشئ البنية الجديدة، ثم **ينقل البيانات بـ SQL**، ثم يحذف القديم:

| الترحيل | ما يفعله |
|---|---|
| `TrimIdentityAndActivityIntoAudit` | ينقل النشاطات إلى AuditLogs، ويحذف جداول الأدوار والـ Claims و`sysdiagrams` |
| `SettingsKeyValueWithMatns` | يحوّل صف الإعدادات إلى صفوف مفتاح/قيمة، والمتون إلى JSON |
| `RecitationRecordsSingleTable` | ينقل المتون والاختبارات وأسئلتها إلى HifzRecords، مع النقاط |
| `StudentEvaluationsSingleTable` | يعيد تسمية تقييمات الفترات وينقل الأنواع الخمسة الأخرى إليها |
| `FinancialTransactionsSingleTable` | يعيد تسمية الرسوم وينقل المصروفات إليها |
| `NotificationsSingleTable` | يعيد تسمية الإشعارات وينقل الإعلانات والتقارير الشهرية إليها |
| `ParentsIntoUsers` | يحوّل كل ParentId إلى رقم المستخدم، وينقل الأرشفة ورقم التواصل |
| `TeachersIntoUsers` | ينقل بيانات المحفّظ، ويحوّل كل TeacherId إلى رقم المستخدم |

**التحقق:** طُبّقت الترحيلات كلها على نسخة من قاعدة البيانات المحلية (`NoorReduceTest`). تطابقت أعداد الصفوف ومجموع النقاط قبل النقل وبعده، ثم قُرئت كل نقاط الـ API للأدوار الأربعة على النسخة المرحَّلة دون أي خطأ.

**قبل التطبيق على قاعدة حقيقية:** يجب أخذ نسخة احتياطية كاملة. ترحيلات Down تعيد البنية لكنها لا تعيد البيانات المنقولة.

</div>
