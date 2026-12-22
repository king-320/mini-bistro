# المهمة 4.2 — خطة اختبارات التكامل والتزامن (Integration & Concurrency Tests) على SQLite حقيقي

**الحالة:** مكتملة (Completed) — إغلاق المرحلة الرابعة بالكامل (2/2)  
**المرحلة:** الرابعة (الاختبارات الآلية — xUnit) — المهمة 2 من 2 (الإغلاق النهائي للمرحلة الرابعة)  
**المسار:** `api/MiniStock.Tests/Integration/`

---

## 1. نتائج الفحص المسبق (قراءة فقط)

### أ) توقيع وسلوك `DbInitializer.InitializeAsync`
```csharp
public static async Task InitializeAsync(
    AppDbContext context,
    ILogger logger,
    CancellationToken cancellationToken = default)
```
- يطبّق الترحيلات المعلّقة عبر `MigrateAsync`، ويفعّل `PRAGMA journal_mode=WAL;`، ثم يزرع البيانات الأولية (10 منتجات و17 حركة) **تلقائياً متى كان جدول `Products` فارغاً**.
- يتوفر `NullLogger.Instance` (`Microsoft.Extensions.Logging.Abstractions`) تلقائياً كاعتماد عابر من `Microsoft.EntityFrameworkCore.Sqlite` داخل `MiniStock.Infrastructure` — **صفر حزم NuGet إضافية**.

### ب) التوقيعات المؤكدة لبناء بيئة الاختبار (`TestServiceHarness`)
- `ProductRepository(AppDbContext)`
- `StockMovementRepository(AppDbContext)`
- `EfUnitOfWork(AppDbContext)` (ينفّذ `BEGIN IMMEDIATE` عبر `SqliteConnection.BeginTransaction(deferred: false)`، ويترجم `DbUpdateConcurrencyException` و`UNIQUE` على `Products.Code` (`2067`) و`FOREIGN KEY` (`787`) إلى `ConflictException`، بينما يترك قيد `CHECK` كما هو كـ `DbUpdateException` يحمل `SqliteException`).
- `ProductService(IProductRepository, IStockMovementRepository, IUnitOfWork)`
- `StockService(IProductRepository, IStockMovementRepository, IUnitOfWork)`
- `ValuationService(IProductRepository)`

---

## 2. مرجع المشروع الإضافي (ولماذا لا نضيف `MiniStock.API`)

سيُضاف **مرجع واحد فقط** إلى `api/MiniStock.Tests/MiniStock.Tests.csproj`:
```xml
<ProjectReference Include="..\MiniStock.Infrastructure\MiniStock.Infrastructure.csproj" />
```
- **صفر حزم NuGet جديدة:** لا `Moq`، لا `FluentAssertions`، لا `Microsoft.EntityFrameworkCore.InMemory`، ولا `Microsoft.AspNetCore.Mvc.Testing`.
- **سبب عدم الحاجة إلى مرجع `MiniStock.API` في المهمة 4.2:** تغطية طبقة HTTP الكاملة (`OpenAPI`, `CORS`, `ProblemDetails`, `Model Binding`, `Over-posting`, وJSON التالف) نُفّذت وحُققت حياً في المهمة `3.4`. أما هنا فنثبّت اختبارات آلية دائمة وسريعة تعمل بأمر `dotnet test` وتغطي قاعدة بيانات SQLite حقيقية، والترحيلات، وقيود `CHECK`/`UNIQUE`/`FOREIGN KEY`، والمستودعات، والخدمات، والأمثلة `1`–`9`، والتزامن الفعلي دون أي حزم إضافية.

---

## 3. تصميم الأداة المساعدة `api/MiniStock.Tests/Integration/TempSqliteDatabase.cs`

- تنشئ ملف SQLite مؤقتاً فريداً داخل `Path.GetTempPath()` باسم `ministock-test-{Guid:N}.db` مع سلسلة الاتصال المطابقة للإنتاج:
  `Data Source={filePath};Default Timeout=5`
- **التعامل الذكي مع القاعدة الفارغة مقابل المزروعة (دون تعديل `DbInitializer`):**
  - `CreateAsync(bool seed = false)`:
    - عند `seed == true`: تستدعي `DbInitializer.InitializeAsync(context, NullLogger.Instance)` (ترحيلات + `WAL` + زرع 10 منتجات و17 حركة).
    - عند `seed == false`: تستدعي `context.Database.MigrateAsync()` ثم `context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;")` مباشرةً لتحصل على نفس المخطط والقيود ووضع `WAL` مع جداول فارغة تماماً لاختبارات معزولة.
  - توفّر كذلك `InitializeWithSeedAsync()` لاستدعاء `DbInitializer.InitializeAsync` مرتين متتاليتين في اختبار `Idempotency`.
- **إنشاء سياقات مستقلة (`CreateHarness()`):**
  - تعيد `TestServiceHarness : IAsyncDisposable, IDisposable` يحتوي على `AppDbContext` جديد تماماً (`Fresh DbContext`) مربوطاً بـ `ProductRepository` و`StockMovementRepository` و`EfUnitOfWork` و`ProductService` و`StockService` و`ValuationService` على نفس ملف SQLite المؤقت.
  - يتيح ذلك قراءة النتائج المحفوظة من سياق جديد (دون خادعة ذاكرة التتبع `ChangeTracker`) وتنفيذ طلبات متوازية حقيقية في اختبار التزامن.
- **التنظيف الآمن (`Dispose` / `DisposeAsync`):**
  - تغلق `AppDbContext`، وتستدعي `SqliteConnection.ClearPool(new SqliteConnection(ConnectionString))` **المحصورة بهذا الملف المؤقت فقط** (بدلاً من `ClearAllPools()` حتى لا تتداخل مع اختبارات xUnit المتوازية)، ثم تحذف ملفات `.db` و`-wal` و`-shm` إن وُجدت حتى لا تبقى أي ملفات مؤقتة عالقة.

---

## 4. مصفوفة ملفات وحالات الاختبار

### الملف الأول: `api/MiniStock.Tests/Integration/DatabaseInitializerAndRepositoryTests.cs`
(`namespace MiniStock.Tests.Integration`)

| # | الاختبار | ما يتحقق منه |
|---|---|---|
| `1` | `DbInitializer_InitializeAsync_CalledTwice_IsIdempotentAndEnablesWal` | استدعاء `InitializeAsync` مرتين على نفس القاعدة المؤقتة يُبقي `10` منتجات، `17` حركة، `5` منخفضة المخزون (`COF-001`, `MOZ-001`, `OIL-001`, `SLT-001`, `SUG-001`)، إجمالي `5315.00m`، ووضع `journal_mode = "wal"`. |
| `2` | `ProductRepository_GetPagedAsync_LowStockOnly_UsesEfCompareAndReturnsExactFiveProducts` | فلتر `LowStockOnly = true` يعيد الـ 5 منتجات فقط ويستبعد صراحةً `CHK-001` و `ONN-001` (تأكيد عمل `ef_compare`). |
| `3` | `ProductRepository_GetPagedAsync_SearchEscapesWildcardAndNormalizesPagination` | `Search = "%"` يعيد `0` (تهريب `%`)، `Search = "oil"` يعيد `OIL-001` فقط، و`Page = -5, PageSize = 999` يطبّع إلى `Page = 1, PageSize = 100`. |
| `4` | `SqliteCheckConstraints_RejectNegativeQuantityAndNegativeAverageCost` | إدراج منتج بـ `QuantityOnHand = -1m` وآخر بـ `AverageCost = -0.01m` مباشرةً عبر `AppDbContext` يرمي `DbUpdateException` يحمل `SqliteException` (`SqliteErrorCode == 19` و`CHECK constraint failed`) — تأكيد فاعلية `CAST(... AS REAL) >= 0`. |
| `5` | `EfUnitOfWork_DuplicateProductCode_TranslatesSqliteUniqueConstraintToConflictException` | إدراج منتجين بنفس `Code` مباشرةً (تجاوزاً لـ `ExistsByCodeAsync`) → يترجم `EfUnitOfWork.SaveChangesAsync()` خطأ SQLite `UNIQUE` (`2067`) إلى `ConflictException`. |
| `6` | `EfUnitOfWork_DeleteProductWithMovements_TranslatesSqliteForeignKeyConstraintToConflictException` | تحميل `FLR-001` (بدون `Include`) ثم `Remove` + `SaveChangesAsync()` (تجاوزاً لـ `HasMovementsAsync`) → يترجم `EfUnitOfWork` خطأ `FOREIGN KEY` (`787`) إلى `ConflictException`. |

### الملف الثاني: `api/MiniStock.Tests/Integration/StockServiceAndConcurrencyIntegrationTests.cs`
(`namespace MiniStock.Tests.Integration`)

| # | الاختبار | ما يتحقق منه |
|---|---|---|
| `1` | `ProductService_FullLifecycle_NormalizesCodeTracksVersionAndEnforcesRules` | إنشاء `"tst-001"` → `"TST-001"`، رصيد `0`، متوسط `0`، `Version == 1` في سياق جديد؛ التكرار → `ConflictException`؛ التعديل يغيّر `Name/Unit/ReorderLevel` ويرفع `Version` إلى `2` مع ثبات `Code/Qty/Avg`؛ حذف منتج بحركات → `ConflictException`؛ حذف منتج بلا حركات ينجح (`GetByIdAsync` → `NotFoundException`)؛ `GetMovementsAsync(99999)` → `NotFoundException`. |
| `2` | `StockService_WorkedExamples1To6And9_PersistAccuratelyAcrossFreshContexts` | تشغيل الأمثلة `1`–`6` و`9` (عجز، فائض، وتصفير) عبر `StockService` والتحقق من الأرصدة والمتوسطات والحركات المحفوظة من خلال `Fresh AppDbContext`. |
| `3` | `StockService_ReceiveWithRepeatedProductId_ProcessesSequentiallyAndOrdersMovementsNewestFirst` | مستند `Receive` واحد بسطرين `(P, 10 @ 5)` ثم `(P, 10 @ 8)` → `Qty = 20m`، `Avg = 6.5m`، حركتان بمعرّفين مختلفين `> 0`، `UpdatedProducts.Count == 1`، وترتيب `GetMovementsAsync` تنازلياً (الأحدث أولاً). |
| `4` | `StockService_Example7_RepeatedProductExceedingBalance_RollsBackCompletely` | منتج برصيد `10`، صرف سطرين `[6, 6]` → `InsufficientStockException`؛ ومن `Fresh DbContext` يبقى الرصيد `10m`، وعدد الحركات `1`، و`Version` ثابتاً. |
| `5` | `StockService_Example8_MultiProductSecondLineFails_RollsBackEntireDocument` | منتجان `P2 = 3` و `P1 = 4`؛ صرف `[(P2, 1), (P1, 99)]` → `InsufficientStockException`؛ ومن `Fresh DbContext` يبقى كلا المنتجين كما هما بدون أي حركة جديدة. |
| `6` | `StockService_UnknownProductInReceiveOrIssue_ThrowsAppValidationAndRollsBackValidLines` | مستند `Receive` ومستند `Issue` يحتوي كل منهما على سطر سليم وسطـر لمنتج غير معروف (`99999`) → `AppValidationException` مع عدم حفظ السطر السليم في `Fresh DbContext`. |
| `7` | `ValuationService_Rule7_RoundsEachProductBeforeSumming` | إنشاء 3 منتجات على قاعدة فارغة واستلام `1 @ 1.004m` لكل منها → `ValuationService.GetReportAsync()` يعيد قيمة كل منتج `1.00m` و`GrandTotal == 3.00m` (وليس `3.01m`). |
| `8` | `StockService_ParallelIssueOnSameProduct_BeginImmediatePreventsNegativeStock` | منتج برصيد `5m`؛ إطلاق مهمّتَين متوازيتين فعلياً عبر `Task.Run` مع `Barrier(2)` (بمهلة `10` ثوانٍ)، وكل مهمة تنشئ `TestServiceHarness` مستقلاً (`Fresh DbContext` + `StockService`) وتطلب `Issue(5m)` → نجاح واحدة ورفض الأخرى بـ `InsufficientStockException` (دون أي `SQLITE_BUSY` غير متوقع)، ورصيد نهائي `0m` وعدد حركات `2` فقط. |
| `9` | `EfUnitOfWork_OptimisticConcurrency_StaleVersionThrowsConflictException` | تحميل نفس المنتج في سياقَين منفصلَين (`A` و`B`)، تعديل وزيادة `Version++` وحفظ في `A`، ثم محاولة التعديل وزيادة `Version++` وحفظ في `B` → رمي `ConflictException`. |

---

## 5. الضوابط والتحقق والتسليم بعد الموافقة

- تعليقات XML عربية وتعليقات `Arrange / Act / Assert` واضحة، **صفر تعليقات على أسطر `using`**، واستخدام `decimal.Parse(..., CultureInfo.InvariantCulture)` لأي `[InlineData]` عشري كسري.
- **عدم تعديل** أي ملف داخل مشاريع الإنتاج (`Domain` / `Application` / `Infrastructure` / `API`) أو لمس `api/MiniStock.API/ministock.db` (سيُقارن حجمها وتاريخ تعديلها قبل وبعد الاختبارات).
- التحقق من المسار (`"Projects Folder"`) وعدم وجود `Projects%20Folder`.
- تشغيل `dotnet build MiniStock.sln` (`0 Warning(s), 0 Error(s)`) و`dotnet test MiniStock.sln` (نجاح جميع اختبارات `4.1` + `4.2`، `0 Failed`).
- تأكيد عدم بقاء أي ملفات `ministock-test-*.db*` داخل `Path.GetTempPath()`.
- عرض محتوى `MiniStock.Tests.csproj` و`TempSqliteDatabase.cs` وملفَي الاختبار ومخرجات `dotnet build` و`dotnet test`.
- تحديث `Specket.md` (نقل `4.2` وإغلاق المرحلة الرابعة بالكامل `2/2`) و`docs/tasks/task-4.2.md` إلى `مكتملة (Completed)`، ثم التوقف التام بدون `git commit` وبدون الانتقال للمرحلة الخامسة.

---

## 6. نتائج التنفيذ والتحقق (مكتملة)

- تم إضافة مرجع `MiniStock.Infrastructure.csproj` فقط إلى [MiniStock.Tests.csproj](file:///C:/Users/Ahmed%20Khaled/Desktop/Projects%20Folder/MiniStock/api/MiniStock.Tests/MiniStock.Tests.csproj) (صفر حزم NuGet جديدة).
- تم إنشاء الملفات الثلاثة داخل `api/MiniStock.Tests/Integration/`:
  - `TempSqliteDatabase.cs` (يتضمن `CreateUninitialized()`، `CreateAsync(bool seed)`، `InitializeWithSeedAsync()`، `TestServiceHarness`، وتحرير `SqliteConnection.ClearPool(poolHandle)` المخصّص للملف المؤقت قبل حذف `.db`/`-wal`/`-shm`).
  - `DatabaseInitializerAndRepositoryTests.cs` (6 اختبارات: `Idempotency` و`WAL` من ملف SQLite جديد تماماً، `ef_compare`، تهريب `%` وتطبيع الترقيم، قيود `CHECK` في سياقين منفصلين، ترجمة `UNIQUE` على `Products.Code` و`FOREIGN KEY` إلى `ConflictException`).
  - `StockServiceAndConcurrencyIntegrationTests.cs` (9 اختبارات: دورة حياة `ProductService`، الأمثلة `1`–`6` و`9` عبر `Fresh DbContext`، تكرار `ProductId` وترتيب الحركات، المثالان `7` و`8`، منتج غير معروف `99999` مع تحقق `lines[1].productId`، القاعدة `7` عبر `ValuationService`، التزامن الفعلي بـ `Barrier(2)` وتهيئة كلا المثيلين قبل الحاجز، والتزامن المتفائل عبر `Version` مع سياق ثالث `C`).
- **نتائج التشغيل النهائية:**
  - `dotnet build MiniStock.sln`: **`Build succeeded. 0 Warning(s), 0 Error(s)`**
  - `dotnet test MiniStock.sln --no-build`: **`Passed! - Failed: 0, Passed: 80, Skipped: 0, Total: 80, Duration: 7 s`** (`65` اختبار وحدة من `4.1` + `15` اختبار تكامل وتزامن من `4.2`).
- **فحوص النظافة وعدم المساس بالقاعدة الفعلية:**
  - `Projects%20Folder exists: False`
  - `Comments on using lines: 0`
  - `Temp ministock-test-*.db* leftovers: 0`
  - `api/MiniStock.API/ministock.db` قبل الاختبارات: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z`
  - `api/MiniStock.API/ministock.db` بعد الاختبارات: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z` (مطابقة تامة).
- لم يُعدَّل أي ملف داخل مشاريع الإنتاج، ولم يُنفّذ `git commit`.
