# خطة المهمة 1.6: بناء `DbInitializer.cs` و `InitializeDatabaseAsync` والاختبار المزدوج

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `1.6` — الأخيرة في المرحلة الأولى (`6/6`): `DbInitializer.cs` + `InitializeDatabaseAsync` + الاختبار المزدوج |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

تهيئة قاعدة بيانات SQLite آلياً عند بدء تشغيل التطبيق (فحص وتطبيق الترحيلات المعلّقة عبر `MigrateAsync` دون استخدام `EnsureCreatedAsync`، تفعيل وضع `WAL`، وزرع بيانات أولية ذرّية وآمنة **Idempotent** من **10 منتجات** و**17 حركة** بإجمالي تقييم **`5,315.00`** و**5 منتجات منخفضة المخزون**)، ثم إثبات ذلك عملياً بالتشغيل المزدوج والفحص المباشر لملف `ministock.db` لإغلاق المرحلة الأولى (`6/6`) بالكامل.

---

## 3. نتائج فحص الاعتماديات وأدوات التحقق المسبق (قراءة فقط)

| الفحص | النتيجة الفعلية | الملاحظة |
| :--- | :--- | :--- |
| `ILogger` / `ILoggerFactory` | **متاح** تلقائياً | عبر الاعتمادية العابرة `Microsoft.Extensions.Logging/11.0.1` (**صفر حزم NuGet إضافية**) |
| `CreateAsyncScope` / `CreateScope` | **متاح** تلقائياً | عبر الاعتمادية العابرة `Microsoft.Extensions.DependencyInjection/11.0.1` (**صفر حزم NuGet إضافية**) |
| أداة الفحص المباشر لـ SQLite | `Python 3.14.7` + `sqlite3 3.50.4` | متوفرة لفحص `api/MiniStock.API/ministock.db` واختبار قيد `CHECK` بأمان داخل `ROLLBACK` |

---

## 4. الملفات المخطط إنشاؤها وتعديلها (تُنفَّذ فقط بعد موافقتك)

### الملف 1 (جديد): `api/MiniStock.Infrastructure/Persistence/DbInitializer.cs`
- **النطاق (`namespace`):** `MiniStock.Infrastructure.Persistence`
- **التوقيع:**
  ```csharp
  public static class DbInitializer
  {
      public static async Task InitializeAsync(
          AppDbContext context,
          ILogger logger,
          CancellationToken cancellationToken = default)
  }
  ```
- **الخطوات الأربع داخل الدالة بالترتيب:**
  1. **فحص الترحيلات المطبّقة سابقاً:** استدعاء `GetAppliedMigrationsAsync(cancellationToken)` وتسجيل عددها وأسمائها في الـ Log.
  2. **فحص وتطبيق الترحيلات المعلّقة:** استدعاء `GetPendingMigrationsAsync(cancellationToken)`:
     - إذا وُجدت ترحيلات معلّقة: تسجيل عددها وأسمائها ثم استدعاء `MigrateAsync(cancellationToken)` وتسجيل نجاح التطبيق (**ممنوع تماماً استخدام `EnsureCreatedAsync()`**).
     - إذا لم توجد: تسجيل رسالة واضحة بأنه لا توجد ترحيلات معلّقة وتم التخطّي.
  3. **تفعيل وضع `WAL` في SQLite** (خارج أي معاملة صريحة وبعد `MigrateAsync`):
     ```csharp
     await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
     ```
     وتسجيل تفعيل وضع `WAL` في الـ Log.
  4. **زرع البيانات الأولية (Idempotent Seed)** عند فراغ جدول `Products` فقط:
     - الشرط: `if (!await context.Products.AnyAsync(cancellationToken))`
     - إذا لم يكن فارغاً: تسجيل رسالة واضحة بأنه تم تخطّي الزرع دون أي تعديل.
     - إذا كان فارغاً: تُحفَظ المنتجات وحركاتها داخل **معاملة قاعدة بيانات واحدة** (`BeginTransactionAsync` / `CommitAsync`) حتى تكون عملية الزرع ذرّية.
     - أوقات `CreatedAt` بتوقيت **`UTC`** متسلسلة ومتباعدة زمنياً قبل يوم التشغيل (مثلاً بدءاً من `2026-12-01` بتوقيت `UTC`) لضمان ترتيب حتمي وواضح ("الأحدث أولاً") عند الاختبار.
     - قيمة `Version` لكل منتج تساوي **`1 + عدد حركاته`** حتى تكون متسقة مع أسلوب تحديث Concurrency Token الذي ستتبعه طبقة الخدمة.
     - جميع الأرقام بصيغة `decimal` بلاحقة **`m`** حصراً (`18m`, `6.5m`, `0m`, ...).
     - قيم `Reference` واضحة لعمليات `Receive` (مثل `"PO-SEED-001"`) و `Issue` (مثل `"KIT-SEED-001"`)، وملء `Reason` في حركة `Adjust` فقط (`"Spoilage found during stocktake"` مع `Reference = null`).

#### جدول البيانات الأولية المعتمدة (10 منتجات، 17 حركة، إجمالي تقييم `5,315.00`، 5 منخفضة المخزون)

| # | الكود | الاسم | الوحدة | ReorderLevel | الحركات (Receive / Issue / Adjust) | Qty النهائية | Avg النهائية | Value | Version | منخفض؟ |
| :---: | :--- | :--- | :---: | :---: | :--- | :---: | :---: | :---: | :---: | :---: |
| 1 | `FLR-001` | All-Purpose Flour | `kg` | `10` | Receive `+50 @ 18`, Issue `-20 @ 18` | `30.000` | `18.0000` | `540.00` | `3` | لا |
| 2 | `OIL-001` | Olive Oil | `L` | `5` | Receive `+20 @ 120`, Receive `+10 @ 135`, Issue `-26 @ 125` | `4.000` | `125.0000` | `500.00` | `4` | **نعم** |
| 3 | `CHK-001` | Chicken Breast | `kg` | `8` | Receive `+25 @ 95`, Issue `-10 @ 95` | `15.000` | `95.0000` | `1425.00` | `3` | لا |
| 4 | `MOZ-001` | Mozzarella Cheese | `kg` | `6` | Receive `+15 @ 110`, Issue `-11 @ 110` | `4.000` | `110.0000` | `440.00` | `3` | **نعم** |
| 5 | `TOM-001` | Fresh Tomatoes | `kg` | `10` | Receive `+30 @ 14`, Adjust `-2 @ 14` (`Spoilage found during stocktake`) | `28.000` | `14.0000` | `392.00` | `3` | لا |
| 6 | `ONN-001` | Red Onions | `kg` | `8` | Receive `+25 @ 10` | `25.000` | `10.0000` | `250.00` | `2` | لا |
| 7 | `COF-001` | Espresso Beans | `kg` | `4` | Receive `+6 @ 340`, Receive `+4 @ 360`, Issue `-6.5 @ 348` | `3.500` | `348.0000` | `1218.00` | `4` | **نعم** |
| 8 | `MLK-001` | Whole Milk | `L` | `12` | Receive `+40 @ 22`, Issue `-15 @ 22` | `25.000` | `22.0000` | `550.00` | `3` | لا |
| 9 | `SUG-001` | White Sugar | `kg` | `5` | *(بلا حركات)* | `0.000` | `0.0000` | `0.00` | `1` | **نعم** |
| 10 | `SLT-001` | Sea Salt | `kg` | `2` | *(بلا حركات)* | `0.000` | `0.0000` | `0.00` | `1` | **نعم** |
| **الإجمالي** | — | — | — | — | **17 حركة** | — | — | **`5,315.00`** | — | **5 منتجات** |

> **التحقق الحسابي للدمج المرجّح:**  
> - `OIL-001`: `(20 × 120 + 10 × 135) / 30 = 3750 / 30 = 125.0000` → القيمة `4 × 125 = 500.00`.  
> - `COF-001`: `(6 × 340 + 4 × 360) / 10 = 3480 / 10 = 348.0000` → القيمة `3.5 × 348 = 1218.00`.  
> - **المجموع الكلي:** `540 + 500 + 1425 + 440 + 392 + 250 + 1218 + 550 + 0 + 0 = 5,315.00`.

### الملف 2 (تحديث): `api/MiniStock.Infrastructure/DependencyInjection.cs`
- الإبقاء على `AddInfrastructure(this IServiceCollection services, string? connectionString)` دون أي تعديل على توقيعها أو سلوكها.
- إضافة دالة امتداد جديدة:
  ```csharp
  public static async Task InitializeDatabaseAsync(
      this IServiceProvider serviceProvider,
      CancellationToken cancellationToken = default)
  ```
- تنشئ Scope غير متزامن عبر `await using var scope = serviceProvider.CreateAsyncScope();`، وتستخرج `AppDbContext` و `ILoggerFactory` لإنشاء `ILogger` باسم `nameof(DbInitializer)`، ثم تستدعي `await DbInitializer.InitializeAsync(context, logger, cancellationToken);`.

### الملف 3 (تحديث): `api/MiniStock.API/Program.cs`
- إضافة السطر التالي مباشرةً بعد `var app = builder.Build();`:
  ```csharp
  await app.Services.InitializeDatabaseAsync();
  ```
- الإبقاء على `Program.cs` خالياً تماماً من أي إشارة إلى `AppDbContext` أو `Microsoft.EntityFrameworkCore`.
- الإبقاء على باقي إعدادات القالب (`MapOpenApi`, `UseHttpsRedirection`, `UseAuthorization`, `MapControllers`) كما هي.

### شروط التعليقات والنظافة
- تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) تشرح الكلاس والدوال والمنطق وسبب كل خطوة.
- **ممنوع تماماً وضع أي تعليقات على أسطر `using`**.
- **صفر حزم NuGet إضافية**.

---

## 5. خطة الاختبار المزدوج والتحقق المباشر من `ministock.db` (بعد الموافقة والتنفيذ)

1. **البناء:** تشغيل `dotnet build MiniStock.sln` من داخل `api/` والتأكد من: **`0 Warning(s)`** و **`0 Error(s)`**.
2. **التشغيل الأول:** من داخل `api/MiniStock.API/` تشغيل `dotnet run --launch-profile http`، وانتظار اكتمال التهيئة وظهور `Now listening on: http://localhost:5217` ثم إيقافه بأمان.
   - التحقق في السجل من: `0` سابقة → `1` معلّقة → تطبيق `20261221122358_InitialCreate` → تفعيل `WAL` → زرع `10` منتجات و `17` حركة.
3. **التشغيل الثاني (Idempotency):** إعادة تشغيل `dotnet run --launch-profile http` من نفس المجلد ثم إيقافه بأمان.
   - التحقق في السجل من: `1` سابقة → `0` معلّقة → تخطّي التطبيق وتخطّي الزرع دون أي تكرار.
4. **الفحص المباشر لملف `api/MiniStock.API/ministock.db` عبر Python `sqlite3`:**
   - جدول `__EFMigrationsHistory` (صف واحد: `20261221122358_InitialCreate`، الإصدار `11.0.1`).
   - `PRAGMA journal_mode;` (التأكد من عودة `"wal"`).
   - عدد المنتجات `= 10`، عدد الحركات `= 17`، عدد المنتجات منخفضة المخزون (`QuantityOnHand <= ReorderLevel`) `= 5`.
   - عرض جدول الأرصدة النهائية للمنتجات الـ 10 ومجموع `SUM(ROUND(QuantityOnHand * AverageCost, 2))` والتأكد أنه يساوي **`5315.00`**.
   - التأكد أن مجموع `Quantity` الموقّعة لكل منتج في `StockMovements` يساوي `QuantityOnHand` في `Products` تماماً.
   - اختبار عملي لقيد `CHECK`: محاولة `UPDATE` بكمية سالبة `'-0.001'` داخل معاملة تُلغى (`BEGIN` → `IntegrityError` → `ROLLBACK`) للتأكد من رفض SQLite لها فعلياً بفضل `CAST(... AS REAL) >= 0` مع إبقاء `ministock.db` نظيفة تماماً.

---

## 6. التسليم المطلوب بعد التنفيذ

1. محتوى الملفات الثلاثة كاملة (`DbInitializer.cs`, `DependencyInjection.cs`, `Program.cs`).
2. نتيجة `dotnet build MiniStock.sln` ومقتطفات السجلات الفعلية للتشغيل الأول والتشغيل الثاني.
3. مخرجات الفحص المباشر لقاعدة `ministock.db` (الترحيل، `WAL`، الأعداد، الإجمالي `5315.00`، مطابقة `SUM(Quantity)`، ونجاح رفض السالب عبر قيد `CHECK`).
4. تحديث `Specket.md` (نقل المهمة `1.6` وإغلاق المرحلة الأولى `6/6` بالكامل) و `docs/tasks/task-1.6.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 7. حدود المهمة (ممنوع فعله الآن)

- ممنوع تعديل الكيانات أو Fluent API أو ملفات Migrations (المهام `1.2` إلى `1.5`).
- ممنوع إضافة أي حزم NuGet جديدة أو استخدام `EnsureCreatedAsync()`.
- ممنوع إنشاء `StockCostingCalculator` أو DTOs أو Repositories أو Controllers أو CORS أو Middleware (المرحلتان 2 و 3).
- ممنوع إنشاء `MiniStock.Tests` أو مشروع Angular داخل `web/` (المرحلتان 4 و 5).
- ممنوع عمل `git init` أو `git commit` أو الانتقال للمرحلة الثانية تلقائياً.

---

## 8. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)` — تم إغلاق **المرحلة الأولى بالكامل (`6/6`)**.
- **الملفات المنشأة/المحدّثة:**
  1. `api/MiniStock.Infrastructure/Persistence/DbInitializer.cs` (فحص المطبّق والمعلّق + `MigrateAsync` + `PRAGMA journal_mode=WAL;` + زرع ذرّي Idempotent لـ 10 منتجات و17 حركة بصيغة `decimal` `m`).
  2. `api/MiniStock.Infrastructure/DependencyInjection.cs` (إضافة `InitializeDatabaseAsync` باستخدام `CreateAsyncScope` و `ILoggerFactory` دون تعديل `AddInfrastructure`).
  3. `api/MiniStock.API/Program.cs` (استدعاء `await app.Services.InitializeDatabaseAsync();` بعد `builder.Build()` دون أي إشارة إلى `AppDbContext` أو `EF Core`).
- **التحقق من البناء (`dotnet build MiniStock.sln`):** `Build succeeded.` — **`0 Warning(s)`** و **`0 Error(s)`**.
- **الاختبار المزدوج (`dotnet run --launch-profile http`):**
  - التشغيل الأول: `0` مطبّقة ← `1` معلّقة ← تطبيق `20261221122358_InitialCreate` ← تفعيل `WAL` ← زرع `10` منتجات و`17` حركة ← `Now listening on: http://localhost:5217`.
  - التشغيل الثاني: `1` مطبّقة ← `0` معلّقة ← تخطّي الترحيل وتخطّي الزرع ← `Now listening on: http://localhost:5217`.
- **الفحص المباشر لـ `api/MiniStock.API/ministock.db`:**
  - `__EFMigrationsHistory`: صف واحد `('20261221122358_InitialCreate', '11.0.1')`.
  - `PRAGMA journal_mode;`: **`wal`**.
  - الأعداد: `Products = 10`، `StockMovements = 17`، `LowStock = 5`.
  - إجمالي التقييم: **`5315.00`** (مطابق بين SQL و Python).
  - مطابقة `SUM(StockMovements.Quantity)` مع `Products.QuantityOnHand`: **`0` فروقات** على جميع المنتجات الـ 10.
  - اختبار قيد `CHECK`: رُفض التحديث السالب `'-0.001'` بخطأ `CHECK constraint failed: CK_Products_QuantityOnHand_NonNegative`، وبعد `ROLLBACK` بقيت `FLR-001` كما هي (`30.0`, `Version = 3`).
- **شروط النظافة:** صفر حزم NuGet إضافية، صفر تعليقات على أسطر `using`، عدم استخدام `EnsureCreatedAsync()`، وعدم عمل `git init`/`git commit`.
