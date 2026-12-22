# خطة المهمة 2.4: بناء Interfaces و EF Core Repositories و UnitOfWork (`BEGIN IMMEDIATE`) و DI

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `2.4` — الأخيرة في المرحلة الثانية (`4/4`): Interfaces + Repositories + UnitOfWork + DI |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

بناء عقود الوصول للبيانات ووحدة العمل (**Interfaces**) داخل `api/MiniStock.Application/Interfaces/` معزولة تماماً عن EF Core و SQLite وأكواد HTTP، وتنفيذها بكفاءة وأمان داخل `api/MiniStock.Infrastructure/Repositories/` مع معاملات **`BEGIN IMMEDIATE`** وترجمة أخطاء التزامن والقيود إلى `ConflictException`، ثم تسجيلها في `DependencyInjection.cs` لإغلاق **المرحلة الثانية بالكامل (`4/4`)**.

---

## 3. نتائج الفحص المسبق الحاسم (قراءة فقط)

### أ) فحص `SqliteConnection.BeginTransaction(bool deferred)` في `Microsoft.Data.Sqlite 11.0.1`
تم التحقق من التوقيع الرسمي داخل توثيق حزمة NuGet المحلية (`Microsoft.Data.Sqlite.xml`):
- **مؤكد توفره:** `SqliteConnection.BeginTransaction(bool deferred)`
- تمرير **`deferred: false`** يبدأ معاملة **`BEGIN IMMEDIATE`** مباشرةً في SQLite:
  - يحجز قفل الكتابة (`RESERVED`) قبل القراءة، وينتظر حتى `Default Timeout=5` ثوانٍ عند التزامن.
  - يمنع فشل الترقية من معاملة قراءة مؤجّلة (`DEFERRED`) إلى معاملة كتابة (`SQLITE_BUSY`) وهو التحذير الصريح في توثيق Microsoft الرسمي.
- **نمط التكامل الآمن في `EfUnitOfWork`:**
  1. إذا كانت `_context.Database.CurrentTransaction is not null`: تنفيذ `operation` مباشرةً لمنع تداخل المعاملات.
  2. فتح الاتصال إن لم يكن مفتوحاً عبر `OpenConnectionAsync(cancellationToken)` وحفظ `shouldCloseConnection` لإغلاقه في `finally` فقط إن فتحته الدالة.
  3. عند كون الاتصال `SqliteConnection`:
     - `await using var sqliteTransaction = sqliteConnection.BeginTransaction(deferred: false);`
     - `await _context.Database.UseTransactionAsync(sqliteTransaction, cancellationToken);`
     - `await sqliteTransaction.CommitAsync(cancellationToken);` عند النجاح.
     - `await sqliteTransaction.RollbackAsync(CancellationToken.None);` عند أي استثناء (بما فيها `ConflictException` بعد فشل `SaveChangesAsync`).
     - `await _context.Database.UseTransactionAsync(null, CancellationToken.None);` في `finally`.
  4. مسار بديل قياسي (`BeginTransactionAsync`) لو استُخدم مزوّد آخر غير SQLite.

### ب) فحص ترجمة `LowStockOnly` (`p.QuantityOnHand <= p.ReorderLevel`) في EF Core 11 SQLite
تم فحص مكتبة `Microsoft.EntityFrameworkCore.Sqlite.dll` (`11.0.1`) المثبّتة فعلياً:
- **مؤكد وجود الدالة المدمجة `ef_compare`** (و `ef_add`) داخل مزوّد EF Core 11 SQLite.
- يترجم المزوّد شرط `p.QuantityOnHand <= p.ReorderLevel` إلى مقارنة `decimal` دقيقة بـ `ef_compare("p"."QuantityOnHand", "p"."ReorderLevel") <= 0` بدلاً من المقارنة النصية الخاطئة (`'4.0' <= '10.0'` = `FALSE`).
- **مقارنة الأسلوبين:**
  - **في الاستعلامات (LINQ عبر `EF Core`):** استخدام `queryable.Where(p => p.QuantityOnHand <= p.ReorderLevel)` أنظف وأدق لأن `ef_compare` يقارن `decimal` بدقة كاملة (دون أخطاء `REAL` العائمة)، ويتكامل مباشرةً مع `Search` و `CountAsync` و `OrderBy` و `Skip`/`Take` على خادم قاعدة البيانات دون تحميل الجدول في الذاكرة.
  - **في قيود `CHECK` بقاعدة البيانات (DDL):** يبقى `CAST(... AS REAL) >= 0` ضرورياً لأن القيود يجب أن تعمل حتى خارج EF Core (حيث لا تكون دالة `ef_compare` مسجّلة).
- **التحقق العملي المخطط بعد التنفيذ:** طباعة SQL الفعلي عبر `ToQueryString()` وتشغيل `ProductRepository.GetPagedAsync(LowStockOnly = true)` فعلياً على `api/MiniStock.API/ministock.db` لتأكيد ظهور `ef_compare` وإرجاع **المنتجات الـ 5 منخفضة المخزون بالضبط** (`OIL-001`, `MOZ-001`, `COF-001`, `SUG-001`, `SLT-001`).

### ج) سياسة حساسية الأحرف في `ExistsByCodeAsync` وحماية البحث `Search`
- **`ExistsByCodeAsync`:** الفهرس الفريد `IX_Products_Code` في SQLite يستخدم `BINARY` افتراضياً (حساس لحالة الأحرف)، لذا نطبّق `normalized = code.Trim().ToUpperInvariant()` ثم نقارن `p.Code.ToUpper() == normalized` لرفض تكرار الكود بأي حالة أحرف (`flr-001` = `FLR-001`)، بينما يظل `IX_Products_Code` خط دفاع ثانياً على مستوى قاعدة البيانات ضد السباق المتزامن.
- **حماية البحث `Search`:** تطبيع النص عبر `StockValidationRules.NormalizeOptionalText`، وتهريب أحرف البدل `\`, `%`, `_` مع تمرير `escapeCharacter: @"\"` إلى `EF.Functions.Like(...)` لمنع SQL Injection ومنع تفسير `%` أو `_` كرموز بدل غير مقصودة.

---

## 4. الملفات المخطط إنشاؤها وتعديلها (بعد موافقتك فقط)

### أولاً — الواجهات الثلاث داخل `api/MiniStock.Application/Interfaces/`
*(صفر EF Core، صفر SQLite، صفر أكواد HTTP، وصفر تعليقات على أسطر `using`)*

1. **`IProductRepository.cs`** (`namespace MiniStock.Application.Interfaces`):
   - `Task<PagedResult<Product>> GetPagedAsync(ProductQueryParameters query, CancellationToken cancellationToken = default);`
   - `Task<Product?> GetByIdReadOnlyAsync(int id, CancellationToken cancellationToken = default);` *(قراءة فقط `AsNoTracking` لـ `GET /api/products/{id}`)*
   - `Task<Product?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);` *(متتبَّع لـ `PUT`, `DELETE`, `adjust`)*
   - `Task<IReadOnlyList<Product>> GetByIdsForUpdateAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);` *(استعلام واحد متتبَّع بدون N+1 لـ `receive` و `issue`؛ يعالج التكرار والقائمة الفارغة بأمان)*
   - `Task<IReadOnlyList<Product>> GetAllForValuationAsync(CancellationToken cancellationToken = default);` *(قراءة فقط مرتّب بـ `Code` لتقرير التقييم)*
   - `Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);`
   - `Task<bool> HasMovementsAsync(int productId, CancellationToken cancellationToken = default);`
   - `Task AddAsync(Product product, CancellationToken cancellationToken = default);`
   - `void Remove(Product product);`
   - *(لا يستدعي أي مستودع `SaveChangesAsync` مباشرةً — `IUnitOfWork` فقط يملك الحفظ والمعاملات.)*

2. **`IStockMovementRepository.cs`** (`namespace MiniStock.Application.Interfaces`):
   - `Task<PagedResult<StockMovement>> GetPagedByProductIdAsync(int productId, int page, int pageSize, CancellationToken cancellationToken = default);` *(الأحدث أولاً، قراءة فقط مع بيانات المنتج لـ `ProductCode` و `ProductName`)*
   - `Task AddAsync(StockMovement movement, CancellationToken cancellationToken = default);`
   - `Task AddRangeAsync(IEnumerable<StockMovement> movements, CancellationToken cancellationToken = default);`

3. **`IUnitOfWork.cs`** (`namespace MiniStock.Application.Interfaces`):
   - `Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);`
   - `Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);`
   - `Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken = default);`

---

### ثانياً — التنفيذات الثلاثة داخل `api/MiniStock.Infrastructure/Repositories/`

4. **`ProductRepository.cs`** (`namespace MiniStock.Infrastructure.Repositories`):
   - `GetPagedAsync`: `AsNoTracking()` + تطبيع عبر `PaginationDefaults.Normalize` + فلتر `Search` مهرب عبر `EF.Functions.Like` (في `Code` أو `Name` بحساسية أحرف ملغاة) + فلتر `LowStockOnly` (`p.QuantityOnHand <= p.ReorderLevel` عبر `ef_compare`) + `CountAsync` + ترتيب ثابت `OrderBy(p => p.Code).ThenBy(p => p.Id)` + `Skip`/`Take`.
   - `GetByIdReadOnlyAsync`: `AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken)`.
   - `GetByIdForUpdateAsync`: متتبَّع عبر `FirstOrDefaultAsync(p => p.Id == id, cancellationToken)`.
   - `GetByIdsForUpdateAsync`: إذا `ids.Count == 0` يُعيد `Array.Empty<Product>()`؛ وإلا يستخرج `ids.Distinct().ToList()` ثم استعلام واحد `Where(p => uniqueIds.Contains(p.Id)).ToListAsync(cancellationToken)`.
   - `GetAllForValuationAsync`: `AsNoTracking().OrderBy(p => p.Code).ThenBy(p => p.Id).ToListAsync(cancellationToken)`.
   - `ExistsByCodeAsync`: فحص بعد `Trim()` وبصيغة غير حساسة لحالة الأحرف (`ToUpper()`).
   - `HasMovementsAsync`: `AnyAsync(m => m.ProductId == productId, cancellationToken)`.
   - `AddAsync` / `Remove`: تعديل متتبّع EF فقط دون `SaveChangesAsync`.

5. **`StockMovementRepository.cs`** (`namespace MiniStock.Infrastructure.Repositories`):
   - `GetPagedByProductIdAsync`: `PaginationDefaults.Normalize(page, pageSize)` + `AsNoTracking()` + `Include(m => m.Product)` + `Where(m => m.ProductId == productId)` + `CountAsync` + `OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)` (لمطابقة الفهرس المركّب `IX_StockMovements_ProductId_CreatedAt_Id`) + `Skip`/`Take`.
   - `AddAsync` / `AddRangeAsync`: إضافة فقط دون `SaveChangesAsync`.

6. **`EfUnitOfWork.cs`** (`namespace MiniStock.Infrastructure.Repositories`):
   - **`SaveChangesAsync`**: ترجمة أخطاء EF/SQLite إلى `ConflictException` دون تسريب تفاصيل قاعدة البيانات:
     - `DbUpdateConcurrencyException` → `ConflictException` (تعارض تعديل متزامن على نفس المنتج).
     - `DbUpdateException` مع `SqliteException` (`SqliteErrorCode == 19`):
       * قيد التفرد على `Products.Code` (`SqliteExtendedErrorCode == 2067` أو نص `UNIQUE constraint failed: Products.Code`) → `ConflictException`.
       * قيد المفتاح الأجنبي (`SqliteExtendedErrorCode == 787` أو نص `FOREIGN KEY constraint failed`) → `ConflictException`.
     - باقي أخطاء قاعدة البيانات تُترك كما هي لتُسجَّل كخطأ داخلي دون إخفائها.
   - **`ExecuteInTransactionAsync` (النسختان):**
     - `BEGIN IMMEDIATE` عبر `sqliteConnection.BeginTransaction(deferred: false)` + `UseTransactionAsync`.
     - `RollbackAsync(CancellationToken.None)` عند أي استثناء (بما فيها `ConflictException` الصادر من `SaveChangesAsync`) مع إعادة رمي الاستثناء الأصلي بوضوح.
     - تنظيف `UseTransactionAsync(null, CancellationToken.None)` وإغلاق الاتصال فقط إن فتحته الدالة.

---

### ثالثاً — تحديث `api/MiniStock.Infrastructure/DependencyInjection.cs`
7. تسجيل الثلاثة بنطاق **`Scoped`** داخل `AddInfrastructure(...)`:
   ```csharp
   services.AddScoped<IProductRepository, ProductRepository>();
   services.AddScoped<IStockMovementRepository, StockMovementRepository>();
   services.AddScoped<IUnitOfWork, EfUnitOfWork>();
   ```
   *(دون تعديل توقيع `AddInfrastructure` أو سلوك `InitializeDatabaseAsync`.)*

---

## 5. التحقق والتسليم بعد الموافقة والتنفيذ

1. التحقق من المسار الفعلي (`"Projects Folder"`) وعدم وجود `Projects%20Folder`.
2. تشغيل `dotnet build MiniStock.sln` من داخل `api/` → **`0 Warning(s)`** و **`0 Error(s)`**.
3. **فحص عملي حقيقي لاستعلام `LowStockOnly`** عبر برنامج/سكربت اختبار مؤقت خارج المشروع (في `scratch` ثم يُحذف بعد العرض) يتصل بـ `api/MiniStock.API/ministock.db` باستخدام `ProductRepository` مباشرةً:
   - طباعة SQL الفعلي المولّد (`ToQueryString()`).
   - التأكد أن عدد المنتجات المنخفضة العائدة = **`5`** تحديداً (`OIL-001`, `MOZ-001`, `COF-001`, `SUG-001`, `SLT-001`).
4. عرض محتوى الملفات الستة الجديدة كاملة + `DependencyInjection.cs` بعد التحديث (مع تأكيد صفر تعليقات على أسطر `using` وصفر حزم NuGet إضافية).
5. تحديث `Specket.md` (نقل `2.4` وإغلاق **المرحلة الثانية بالكامل `4/4`**) و `docs/tasks/task-2.4.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء Services (`ProductService`, `StockService`, `ValuationService`) أو Controllers أو Middleware أو CORS (المرحلة الثالثة).
- ممنوع تعديل الكيانات أو Fluent API أو Migrations أو `DbInitializer` أو DTOs أو Common أو `Program.cs`.
- ممنوع إنشاء `MiniStock.Tests` أو مشروع Angular (المرحلتان 4 و 5).
- ممنوع عمل `git init` أو `git commit` أو الانتقال للمرحلة الثالثة تلقائياً.

---

## 7. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)` — تم إغلاق **المرحلة الثانية بالكامل (`4/4`)**.
- **الملفات المنشأة/المحدّثة (المسار الفعلي `"Projects Folder"`):**
  1. `api/MiniStock.Application/Interfaces/IProductRepository.cs`
  2. `api/MiniStock.Application/Interfaces/IStockMovementRepository.cs`
  3. `api/MiniStock.Application/Interfaces/IUnitOfWork.cs`
  4. `api/MiniStock.Infrastructure/Repositories/ProductRepository.cs`
  5. `api/MiniStock.Infrastructure/Repositories/StockMovementRepository.cs`
  6. `api/MiniStock.Infrastructure/Repositories/EfUnitOfWork.cs`
  7. `api/MiniStock.Infrastructure/DependencyInjection.cs` (تسجيل الثلاثة بنطاق `Scoped`).
- **التفاصيل الدفاعية الأربع المطبّقة:**
  1. تهريب نص البحث بترتيب آمن: `\` أولاً ثم `%` ثم `_` مع `EF.Functions.Like(..., pattern, @"\")`.
  2. تنفيذ `CountAsync` في `StockMovementRepository.GetPagedByProductIdAsync` بدون `Include`، وإضافة `Include(m => m.Product)` فقط في استعلام جلب الصفحة.
  3. في `EfUnitOfWork`: التحقق من تخصيص `Products.Code` عند ترجمة `UNIQUE` (`2067`) إلى `ConflictException` مع إبقاء `FOREIGN KEY` (`787`)، وعدم استدعاء `Dispose` على `SqliteConnection`.
  4. حراسة `ArgumentException.ThrowIfNullOrWhiteSpace(code)` في `ProductRepository.ExistsByCodeAsync`.
- **نتيجة الفحص العملي المؤقت (من `scratch` وتم حذفه بعد التحقق):**
  - SQL الفعلي (`ToQueryString()`): `WHERE ef_compare("p"."QuantityOnHand", "p"."ReorderLevel") <= 0 ORDER BY "p"."Code", "p"."Id" LIMIT @p1 OFFSET @p`
  - المنتجات المنخفضة العائدة: **`5` بالضبط** (`COF-001`, `MOZ-001`, `OIL-001`, `SLT-001`, `SUG-001`).
  - اختبار تهريب البحث `Search("%")`: `TotalCount = 0`.
  - اختبار حساسية الأحرف `Search("oil")`: `TotalCount = 1` (`OIL-001`).
  - تم حذف مجلد `CheckLowStock` المؤقت (`Test-Path == False`).
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.` — **`0 Warning(s)`** و **`0 Error(s)`**.
- **تأكيد النظافة:** `Projects%20Folder` غير موجود، صفر حزم NuGet إضافية، صفر تعليقات على أسطر `using`، وتوثيق سياسة حساسية الأحرف لـ `Code` ضمن الافتراض رقم `15` في `Specket.md`.
