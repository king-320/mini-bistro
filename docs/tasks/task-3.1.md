# خطة المهمة 3.1: بناء خدمات طبقة التطبيق وواجهاتها و `MappingExtensions`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `3.1` من المرحلة الثالثة (`1/4` من 4 مهام: `3.1` إلى `3.4`) — Services + Service Interfaces + Manual Mapping |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

بناء كامل منطق الأعمال داخل `api/MiniStock.Application/` (خدمات `ProductService` و `StockService` و `ValuationService`، وواجهاتها، ودوال التحويل اليدوي الصريح `MappingExtensions`) معزولاً تماماً عن EF Core و SQLite وأكواد HTTP، وبدون إضافة أي حزم NuGet (لا AutoMapper ولا FluentValidation).

---

## 3. القرارات التصميمية الثلاثة (لموافقتك قبل التنفيذ)

### القرار 1 (مهم — مطابقة `Mini_Stock_Build_Task.pdf` والافتراض رقم 1 في `Specket.md`)
**نوع الاستثناء عند الإشارة إلى منتج غير معروف داخل `StockService` (`/api/stock/*`):**
> **تنبيه دقيق:** نصّ ملف `Mini_Stock_Build_Task.pdf` (صفحة 2 — قسم Validation) على: *"Validation (all return 400 with a clear message): ... unknown product ..."*، ووثّقنا ذلك صراحةً في **الافتراض رقم 1 بملف `Specket.md`** (`404` لمسارات `/api/products/{id}` مقابل `400` للمنتج غير المعروف في `/api/stock/*`).

- **الخيار أ (الموصى به بشدة — مطابق تماماً لـ PDF و `Specket.md`):**
  رمي **`AppValidationException`** داخل `StockService` عند عدم وجود منتج (على الحقل `lines[i].productId` في `Receive`/`Issue` وعلى `productId` في `Adjust`) حتى يعيد Middleware الحالة **`400 Bad Request`** مع إلغاء المعاملة بالكامل All-or-Nothing، بينما تبقى **`NotFoundException`** (`404`) لمسارات `/api/products/{id}` و `/api/products/{id}/movements` في `ProductService`.
- **الخيار ب (البديل):**
  رمي `NotFoundException` (`404`) في `StockService` أيضاً (مما يستدعي تعديل الافتراض رقم 1 في `Specket.md` وتوثيق ذلك بوضوح في `README.md`).

### القرار 2 — تطبيع حالة أحرف `Product.Code` عند الإنشاء (`CreateAsync`)
- **الخيار أ (الموصى به):** تطبيع الكود عبر **`request.Code.Trim().ToUpperInvariant()`** عند الحفظ، لضمان تطابق فحص `ExistsByCodeAsync` غير الحساس لحالة الأحرف مع فهرس SQLite الفريد `IX_Products_Code` (`BINARY`) حتى تحت السباق المتزامن، واتساقاً مع أكواد البيانات الأولية (`FLR-001`, `OIL-001`, ...).
- **الخيار ب (البديل):** الاكتفاء بـ `Trim()` مع الاحتفاظ بحالة الأحرف الأصلية.

### القرار 3 — زيادة `product.Version++` عند `PUT /api/products/{id}` (`UpdateAsync`)
- **الخيار أ (الموصى به):** زيادة **`product.Version++`** في `UpdateAsync` أيضاً لحماية تعديل الاسم/الوحدة/حد إعادة الطلب من التعديل المتزامن (Lost Update) مع أي حركة مخزون أو تعديل آخر عبر `IsConcurrencyToken()`.
- **الخيار ب (البديل):** اقتصار زيادة `Version` على حركات المخزون فقط.

### ملاحظة تصميمية حول `CreatedAt` في المستندات متعددة السطور
التقاط `var baseTimestamp = DateTime.UtcNow;` عند بداية معالجة المستند وتعيين **`CreatedAt = baseTimestamp.AddTicks(i)`** لكل سطر `i` بالترتيب، لضمان حتمية الترتيب التنازلي مع الفهرس المركّب `(ProductId, CreatedAt, Id)` حتى لو تساوت دقة ساعة النظام بين سطرين متتاليين.

---

## 4. الملفات السبعة المخطط إنشاؤها داخل `api/MiniStock.Application/` (بعد موافقتك فقط)

### أولاً — الواجهات الثلاث داخل `api/MiniStock.Application/Interfaces/`
1. **`IProductService.cs`**:
   - `Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParameters query, CancellationToken cancellationToken = default);`
   - `Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);`
   - `Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);`
   - `Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default);`
   - `Task DeleteAsync(int id, CancellationToken cancellationToken = default);`
   - `Task<PagedResult<StockMovementDto>> GetMovementsAsync(int productId, int page, int pageSize, CancellationToken cancellationToken = default);`
2. **`IStockService.cs`**:
   - `Task<StockDocumentResultDto> ReceiveAsync(ReceiveStockRequest request, CancellationToken cancellationToken = default);`
   - `Task<StockDocumentResultDto> IssueAsync(IssueStockRequest request, CancellationToken cancellationToken = default);`
   - `Task<StockAdjustResultDto> AdjustAsync(AdjustStockRequest request, CancellationToken cancellationToken = default);`
3. **`IValuationService.cs`**:
   - `Task<ValuationReportDto> GetReportAsync(CancellationToken cancellationToken = default);`

### ثانياً — التحويل اليدوي الصريح داخل `api/MiniStock.Application/Services/`
4. **`MappingExtensions.cs`** (`internal static class MappingExtensions`):
   - `Product.ToDto()` → `ProductDto` (يحسب `IsLowStock = product.QuantityOnHand <= product.ReorderLevel`).
   - `StockMovement.ToDto(Product? product = null)` → `StockMovementDto` (يعتمد على `product ?? movement.Product` لملء `ProductCode` و `ProductName` بأمان، ويحوّل `movement.Type.ToString()` إلى `"Receive"` / `"Issue"` / `"Adjust"`).
   - `Product.ToValuationItemDto(decimal roundedValue)` → `ValuationItemDto`.

### ثالثاً — تنفيذ الخدمات الثلاث داخل `api/MiniStock.Application/Services/`
5. **`ProductService.cs`** (يعتمد على `IProductRepository`, `IStockMovementRepository`, `IUnitOfWork`):
   - حراسة `ArgumentNullException.ThrowIfNull` للطلبات والتبعيات.
   - `GetPagedAsync`: يمرّر `query` للمستودع ويحوّل العناصر عبر `ToDto()`.
   - `GetByIdAsync`: `GetByIdReadOnlyAsync(id)`؛ إن كان `null` → `NotFoundException("Product", id)`.
   - `CreateAsync`:
     - تحقق كامل عبر `ValidationErrorCollector` (كل الأخطاء دفعةً واحدة): `Code` مطلوب بعد `Trim()` (حد 50)، `Name` مطلوب بعد `Trim()` (حد 150)، `Unit` مطلوب بعد `Trim()` (حد 30)، `ReorderLevel >= 0m` وبحد أقصى 3 منازل عشرية (`IsValidQuantityPrecision`).
     - تطبيع `Code` (حسب القرار 2)، فحص `ExistsByCodeAsync` → `ConflictException`.
     - إنشاء `Product` بـ `QuantityOnHand = 0m` و `AverageCost = 0m` و `Version = 1` → `AddAsync` → `SaveChangesAsync`.
   - `UpdateAsync`:
     - تحقق من `Name` و `Unit` و `ReorderLevel` فقط (دون `Code`/`QuantityOnHand`/`AverageCost`).
     - `GetByIdForUpdateAsync(id)` → `NotFoundException("Product", id)` إن لم يوجد.
     - تحديث الحقول الثلاثة فقط + `Version++` (حسب القرار 3) → `SaveChangesAsync` → `ToDto()`.
   - `DeleteAsync`:
     - `GetByIdForUpdateAsync(id)` → `NotFoundException("Product", id)` إن لم يوجد.
     - `HasMovementsAsync(id)` → `ConflictException` إن كان للمنتج أي حركة.
     - `Remove` → `SaveChangesAsync`.
   - `GetMovementsAsync`:
     - التحقق أولاً من وجود المنتج عبر `GetByIdReadOnlyAsync(productId)` (إن لم يوجد → `NotFoundException("Product", productId)` حتى لا تظهر قائمة فارغة بدلاً من `404`).
     - استدعاء `_movementRepository.GetPagedByProductIdAsync(productId, page, pageSize)` وتحويل العناصر عبر `ToDto(product)`.

6. **`StockService.cs`** (يعتمد على `IProductRepository`, `IStockMovementRepository`, `IUnitOfWork`):
   - **`ReceiveAsync`:**
     - التحقق قبل فتح المعاملة عبر `ValidationErrorCollector`: `Reference` (بعد `NormalizeOptionalText` وبحد `100`)، `Lines` غير `null` وغير فارغة، ولكل سطر `i` (مع فحص `line is null` دفاعياً): `lines[i].productId > 0`, `lines[i].quantity > 0m` (حد 3 منازل), `lines[i].unitCost > 0m` (حد 4 منازل).
     - داخل `_unitOfWork.ExecuteInTransactionAsync(...)` (`BEGIN IMMEDIATE` — All-or-Nothing):
       * جلب `uniqueIds` باستعلام واحد عبر `GetByIdsForUpdateAsync`.
       * التحقق من وجود كل منتج (وفق القرار 1 — تُلغى المعاملة كاملة عند أي معرّف غير معروف).
       * معالجة السطور **بالتسلسل بالترتيب** عبر `StockCostingCalculator.CalculateReceive` (دعم تكرار نفس المنتج في نفس المستند بحيث يبني كل سطر على الرصيد والمتوسط المحدّثين من السطر السابق).
       * تحديث `QuantityOnHand` و `AverageCost` وزيادة `Version++` لكل حركة.
       * إنشاء `StockMovement` (`Type = Receive`, `Reference = normalizedRef`, `Reason = null`, `CreatedAt = baseTimestamp.AddTicks(i)`).
       * `AddRangeAsync(movements)` ثم `SaveChangesAsync()`، ثم بناء `StockMovementDto` **بعد الحفظ** لضمان امتلاء `movement.Id` المولّد عبر `Autoincrement`، مع إزالة تكرار المنتجات في `UpdatedProducts` مع حفظ ترتيب أول ظهور.
   - **`IssueAsync`:**
     - نفس قواعد التحقق (بدون `UnitCost`!).
     - داخل `ExecuteInTransactionAsync` (`BEGIN IMMEDIATE` — All-or-Nothing): جلب `uniqueIds` باستعلام واحد، التحقق من وجود كل منتج (وفق القرار 1)، معالجة السطور بالتسلسل عبر `StockCostingCalculator.CalculateIssue` (فشل أي سطر بـ `InsufficientStockException` يلغي المعاملة كاملة — مطابقة المثالين `7` و `8`!)، تحديث `QuantityOnHand` مع ثبات `AverageCost` وزيادة `Version++`، إنشاء `StockMovement` (`Quantity` سالبة)، `AddRangeAsync` ثم `SaveChangesAsync()`، ثم بناء `StockDocumentResultDto` بعد الحفظ.
   - **`AdjustAsync`:**
     - تحقق عبر `ValidationErrorCollector`: `ProductId > 0`، `CountedQuantity.HasValue` و `>= 0m` وبحد 3 منازل عشرية، `Reason` مطلوبة بعد `NormalizeOptionalText` وبحد `250`.
     - داخل `ExecuteInTransactionAsync` (`BEGIN IMMEDIATE`): جلب `GetByIdForUpdateAsync`، التحقق من وجود المنتج (وفق القرار 1)، استدعاء `StockCostingCalculator.CalculateAdjust` (يرمي `ZeroAdjustmentException` إذا الفرق `0`)، تحديث `QuantityOnHand` مع ثبات `AverageCost` وزيادة `Version++`، إنشاء `StockMovement` (`Reference = null`, `Reason = normalizedReason`, `UnitCost = currentAverageCost`)، `AddAsync` ثم `SaveChangesAsync()`، ثم إرجاع `StockAdjustResultDto(product.ToDto(), movement.ToDto(product))`.

7. **`ValuationService.cs`** (يعتمد على `IProductRepository`):
   - `GetReportAsync`: `GetAllForValuationAsync()` → لكل منتج `StockCostingCalculator.CalculateProductValuation(p.QuantityOnHand, p.AverageCost)` ثم `ToValuationItemDto` → `GrandTotal` عبر `StockCostingCalculator.CalculateGrandTotal` (القاعدة 7) → إرجاع `ValuationReportDto`.

---

## 5. شروط الجودة والتعليقات والتسليم بعد الموافقة

1. المسار الفعلي بمسافة عادية (`"Projects Folder"`) وعدم وجود `Projects%20Folder`.
2. تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) مع **صفر تعليقات على أسطر `using`**.
3. نوع `decimal` حصراً، صفر حزم NuGet، صفر إشارات لـ EF Core / SQLite / أكواد HTTP (`400`/`404`/`409`) داخل `MiniStock.Application`.
4. `dotnet build MiniStock.sln` من داخل `api/` → **`0 Warning(s)`** و **`0 Error(s)`**.
5. عرض محتوى الملفات السبعة الجديدة كاملة.
6. تحديث `Specket.md` (تنظيم المرحلة الثالثة كـ 4 مهام `3.1`–`3.4`، نقل `3.1` إلى `مكتملة (Completed)`، وتوثيق القرارات المعتمدة) و `docs/tasks/task-3.1.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء `Application/DependencyInjection.cs` أو `ExceptionHandlingMiddleware` أو CORS أو تعديل `Program.cs` أو `Infrastructure/DependencyInjection.cs` (المهمة `3.2`).
- ممنوع إنشاء Controllers (المهمة `3.3`).
- ممنوع تعديل `Domain` أو `Common` أو `DTOs` أو `Repositories` أو `Migrations` أو `DbInitializer`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال للمهمة `3.2` تلقائياً.

---

## 7. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **القرارات المعتمدة (الخيار أ للثلاثة) والتحسينات الدفاعية:**
  1. القرار 1 (**الخيار أ**): `AppValidationException` في `StockService` عند عدم وجود منتج (`400 Bad Request` لاحقاً)، مع جمع كل معرّفات السطور المفقودة (`lines[i].productId`) دفعةً واحدة عبر `ValidationErrorCollector.ThrowIfAny()`.
  2. القرار 2 (**الخيار أ**): تطبيع `Product.Code` عبر `Trim().ToUpperInvariant()` عند الإنشاء.
  3. القرار 3 (**الخيار أ**): زيادة `product.Version++` أيضاً في `ProductService.UpdateAsync`.
  4. فحص `if (line is null)` مع تسجيل خطأ على `lines[i]` ثم `continue` لتجنب `NullReferenceException`.
  5. رمي `InvalidOperationException` واضحة في `MappingExtensions.ToDto(StockMovement, Product?)` إذا كان كل من `product` و `movement.Product` يساوي `null`.
  6. استخدام `baseTimestamp.AddTicks(i)` في المستندات متعددة السطور وبناء الـ DTOs بعد `SaveChangesAsync()` لضمان امتلاء `movement.Id`.
- **الملفات السبعة الجديدة (المسار الفعلي `"Projects Folder"`):**
  1. `api/MiniStock.Application/Interfaces/IProductService.cs`
  2. `api/MiniStock.Application/Interfaces/IStockService.cs`
  3. `api/MiniStock.Application/Interfaces/IValuationService.cs`
  4. `api/MiniStock.Application/Services/MappingExtensions.cs`
  5. `api/MiniStock.Application/Services/ProductService.cs`
  6. `api/MiniStock.Application/Services/StockService.cs`
  7. `api/MiniStock.Application/Services/ValuationService.cs`
- **التحقق من المسار والنظافة:**
  - `Projects%20Folder` غير موجود (`False`).
  - صفر `double`/`float`، صفر حزم NuGet، صفر إشارات كودية لـ EF Core/SQLite/ASP.NET، صفر أكواد HTTP (`400`/`404`/`409`)، وصفر تعليقات على أسطر `using`.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.` — **`0 Warning(s)`** و **`0 Error(s)`**.
- **حدود المهمة:** لم يُنشأ `Application/DependencyInjection.cs` أو Middleware أو CORS أو Controllers، ولم يُعدَّل أي ملف خارج النطاق أو يُنفَّذ `git commit`.
