# خطة المهمة 1.5: توليد ومراجعة `InitialCreate` Migration

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `1.5` من المرحلة الأولى (`5/6`) — توليد ومراجعة أول ترحيل `InitialCreate` |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

توليد أول ترحيل EF Core (**`InitialCreate`**) داخل المسار `api/MiniStock.Infrastructure/Persistence/Migrations/` ومراجعة المخطط العلائقي والقيود والفهارس ودقة الأرقام العشرية ورمز التزامن `Version` بنداً ببند **قبل** إنشاء قاعدة البيانات الفعلية `ministock.db` في المهمة `1.6`، والتأكد من خلو المشروع من `ministock.db` ونجاح البناء بنتيجة `0 Warning(s)` و `0 Error(s)`.

---

## 3. خطوات التنفيذ التفصيلية (تُنفَّذ فقط بعد موافقتك)

### الخطوة 1: توليد الترحيل `InitialCreate`
من داخل مجلد `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock\api` سيتم تشغيل الأمر:
```powershell
dotnet ef migrations add InitialCreate --project MiniStock.Infrastructure --startup-project MiniStock.API --output-dir Persistence/Migrations
```
- عرض مخرج أداة `dotnet ef` **كاملاً** بشفافية تامة.
- **إذا صدر أي تحذير أو خطأ من الأداة:** سأتوقف فوراً وأعرضه عليك للمراجعة قبل إكمال باقي الخطوات.

### الخطوة 2: التحقق من الملفات الثلاثة المولّدة
التأكد من إنشاء الملفات الثلاثة داخل `api/MiniStock.Infrastructure/Persistence/Migrations/`:
1. `<Timestamp>_InitialCreate.cs`
2. `<Timestamp>_InitialCreate.Designer.cs`
3. `AppDbContextModelSnapshot.cs`

> **قاعدة صارمة:** ممنوع تماماً تعديل الملفات المولّدة آلياً داخل `Persistence/Migrations/` أو إضافة تعليقات عربية داخلها — تُترك كما ولّدتها أداة `dotnet ef` تماماً.

### الخطوة 3: المراجعة الدقيقة (Checklist — 11 بنداً)
مراجعة محتوى `<Timestamp>_InitialCreate.cs` و `AppDbContextModelSnapshot.cs` للتحقق بنداً ببند من:

| # | بند التحقق | المطلوب تأكيده |
| :---: | :--- | :--- |
| 1 | جدول `Products` | وجود جميع الأعمدة: `Id`, `Code`, `Name`, `Unit`, `ReorderLevel`, `QuantityOnHand`, `AverageCost`, `Version` |
| 2 | جدول `StockMovements` | وجود جميع الأعمدة: `Id`, `ProductId`, `Type`, `Quantity`, `UnitCost`, `Reference`, `Reason`, `CreatedAt` |
| 3 | قيود `CHECK` الأربعة + عدم تقييد `Quantity` | وجود الأربعة بصيغة `CAST("..." AS REAL) >= 0`: `CK_Products_QuantityOnHand_NonNegative`, `CK_Products_ReorderLevel_NonNegative`, `CK_Products_AverageCost_NonNegative`, `CK_StockMovements_UnitCost_NonNegative` — والتأكيد الصريح **بعدم وجود** أي قيد `CHECK >= 0` على `StockMovements.Quantity` (لأنها موقّعة) |
| 4 | الفهرس الفريد | `IX_Products_Code` مع `unique: true` |
| 5 | الفهرس المركّب | `IX_StockMovements_ProductId_CreatedAt_Id` بالترتيب الصحيح للأعمدة |
| 6 | تخزين `StockMovements.Type` | مخزّن كنص (`TEXT`, `maxLength: 20`) |
| 7 | الدقة العشرية (`Snapshot`/`Designer`) | `(18, 3)` لـ `ReorderLevel`, `QuantityOnHand`, `Quantity` — و `(18, 4)` لـ `AverageCost`, `UnitCost` |
| 8 | رمز التزامن `Version` | نوع `INTEGER`، غير قابل لـ `null`، مُعلَّم بـ `IsConcurrencyToken()` في `Snapshot`/`Designer`، و**بدون `HasDefaultValue`** في قاعدة البيانات |
| 9 | المفتاح الأجنبي | العلاقة بين `StockMovements` و `Products` مضبوطة على `ReferentialAction.Restrict` |
| 10 | ترتيب دالة `Down()` | حذف جدول `StockMovements` أولاً ثم `Products` |
| 11 | نظافة المشروع | عدم إنشاء ملف `ministock.db` أو ملفات `-wal` / `-shm` في أي مكان داخل المشروع |

### الخطوة 4: التحقق من البناء
تشغيل `dotnet build MiniStock.sln` من داخل `api/` والتأكد من النتيجة: **`0 Warning(s)`** و **`0 Error(s)`**.

---

## 4. التسليم المطلوب بعد التنفيذ

1. مخرج أمر `dotnet ef migrations add` كاملاً (مع أي تحذيرات إن وُجدت).
2. أسماء الملفات الثلاثة المولّدة + المحتوى الكامل لملف `<Timestamp>_InitialCreate.cs` + مقتطف خصائص `Product` من `AppDbContextModelSnapshot.cs` (لإظهار `IsConcurrencyToken` و `HasPrecision`).
3. قائمة تحقق (Checklist) بنتيجة مراجعة كل بند من البنود الـ 11 أعلاه.
4. نتيجة `dotnet build MiniStock.sln` وتأكيد عدم وجود `ministock.db` (ولا ملفات `-wal` / `-shm`).
5. تحديث `Specket.md` (نقل المهمة `1.5` إلى `مكتملة (Completed)`) وتحديث `docs/tasks/task-1.5.md` إلى `مكتملة (Completed)` مع قسم نتائج التنفيذ، ثم التوقف التام.

---

## 5. حدود المهمة (ممنوع فعله الآن)

- ممنوع تشغيل `dotnet ef database update` أو تشغيل السيرفر أو إنشاء `ministock.db` (المهمة `1.6`).
- ممنوع إنشاء `DbInitializer.cs` أو تفعيل وضع `WAL` الآن (المهمة `1.6`).
- ممنوع تعديل الملفات المولّدة آلياً داخل `Persistence/Migrations/` أو إضافة تعليقات عربية داخلها.
- ممنوع إضافة أي حزم NuGet أو تعديل أي ملف في `Domain` أو `Application` أو `API` أو `DependencyInjection.cs` أو `appsettings.json` أو `Program.cs`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `1.6`.

---

## 6. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **مخرج `dotnet ef migrations add InitialCreate`:**
  - `Build started...`
  - `Build succeeded.`
  - `Done. To undo this action, use 'ef migrations remove'`
  - **صفر تحذيرات وصفر أخطاء.**
- **الملفات الثلاثة المولّدة داخل `api/MiniStock.Infrastructure/Persistence/Migrations/` (بدون أي تعديل يدوي):**
  1. `20261221122358_InitialCreate.cs`
  2. `20261221122358_InitialCreate.Designer.cs`
  3. `AppDbContextModelSnapshot.cs`
- **نتيجة قائمة التحقق (11/11 ناجحة):**
  - ✅ جدولا `Products` و `StockMovements` بكامل الأعمدة المطلوبة.
  - ✅ قيود `CHECK` الأربعة بصيغة `CAST("..." AS REAL) >= 0`، وعدم وجود أي قيد `CHECK >= 0` على `StockMovements.Quantity`.
  - ✅ الفهرس الفريد `IX_Products_Code` (`unique: true`) والفهرس المركّب `IX_StockMovements_ProductId_CreatedAt_Id`.
  - ✅ `StockMovements.Type` مخزّن كـ `TEXT` مع `maxLength: 20`.
  - ✅ الدقة العشرية `(18, 3)` و `(18, 4)` مؤكدة في `AppDbContextModelSnapshot.cs` لكل من `Product` و `StockMovement`.
  - ✅ `Version` من نوع `INTEGER`، غير قابل لـ `null`، مع `IsConcurrencyToken()`، وبدون `HasDefaultValue`.
  - ✅ المفتاح الأجنبي `FK_StockMovements_Products_ProductId` مضبوط على `ReferentialAction.Restrict`.
  - ✅ ترتيب `Down()`: حذف `StockMovements` أولاً ثم `Products`.
  - ✅ عدم وجود `ministock.db` أو ملفات `-wal` / `-shm` في أي مكان داخل المشروع.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **حدود المهمة:** لم يتم تشغيل `dotnet ef database update` أو إنشاء `DbInitializer.cs` أو `ministock.db` أو تفعيل `WAL` أو عمل `git init`/`git commit`.
