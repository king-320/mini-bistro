# خطة المهمة 2.3: بناء عقود نقل البيانات (DTOs) داخل `MiniStock.Application`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `2.3` من المرحلة الثانية (`3/4`) — بناء DTOs لنقاط النهاية العشر كاملة |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

بناء جميع عقود الطلبات والاستجابات (**DTOs**) لنقاط النهاية العشر داخل `api/MiniStock.Application/DTOs/` (مقسّمة إلى 3 مجلدات: `Products`، `Stock`، `Reports`) باستخدام `sealed record` غير قابلة للتغيير، ونوع **`decimal`** حصراً لجميع الكميات والتكاليف والقيم، مع حماية صريحة ضد **Over-posting** ومطابقة حرفية لأسماء حقول عقد `Mini_Stock_Build_Task.pdf`.

---

## 3. القرارات التصميمية (لموافقتك قبل التنفيذ)

### 1. أسلوب `sealed record`: خصائص `init` للطلبات/الاستعلام مقابل Positional للردود
- **الطلبات ومعاملات الاستعلام (`ProductQueryParameters` وجميع `*Request`):**
  نستخدم `public sealed record` بخصائص `{ get; init; }` (بدون معاملات مُنشئ إلزامية).
  - **السبب:** توافق مثالي مع ربط `[FromQuery]` في ASP.NET Core ومع `System.Text.Json` (`camelCase <-> PascalCase`)، ويسمح بوصول الحقول المفقودة كـ `null` أو قيم افتراضية بأمان إلى طبقة Services بدلاً من أخطاء deserialization غير موحّدة، مع الحفاظ على عدم القابلية للتعديل (`init`).
- **الاستجابات (`ProductDto`, `StockMovementDto`, `StockDocumentResultDto`, `StockAdjustResultDto`, `ValuationItemDto`, `ValuationReportDto`):**
  نستخدم Positional `public sealed record(...)`.
  - **السبب:** ضمان وقت الترجمة عدم نسيان أي حقل في الرد، إيجاز ونظافة، تساوٍ قيمي جاهز للاختبارات، وتسلسل `camelCase` تلقائي في JSON.

### 2. استخدام `string?` و `IReadOnlyList<...>?` في نصوص وقوائم الطلبات
- **السبب:** تمرير الحقول الناقصة أو `null` بسلاسة إلى طبقة Services لتُعالَج جميعاً عبر `ValidationErrorCollector` → `AppValidationException` بنفس شكل الخطأ الموحّد (`ProblemDetails`) بدلاً من فشل JSON deserialization برسالة غير موحّدة.

### 3. الإضافات المفيدة في الردود (تُوثَّق في `Specket.md` ولاحقاً `README.md`)
- **`IsLowStock`** داخل `ProductDto`: قيمة مشتقّة من `QuantityOnHand <= ReorderLevel` لتوحيد منطق شارة المخزون المنخفض مع فلتر `lowStockOnly` بين الخادم والواجهة.
- **هيكلة ردود `/api/stock/*`** (`StockDocumentResultDto` و `StockAdjustResultDto`): تُعيد الحركات المنفّذة والمنتجات المحدّثة مباشرةً لتسهيل تحديث صف المنتج في Angular فور نجاح العملية أو إغلاق نافذة الجرد.

---

## 4. الملفات الخمسة المخطط إنشاؤها (بعد موافقتك فقط)

### المجلد 1: `api/MiniStock.Application/DTOs/Products/`

#### أ) `ProductDtos.cs` (`namespace MiniStock.Application.DTOs.Products`)
- سطر `using`: `using MiniStock.Application.Common.Models;` (**بدون أي تعليق على سطر `using`**).
- **`ProductDto`** *(positional sealed record — لنقاط النهاية `GET /api/products` و `GET/POST/PUT /api/products/{id}`)*:
  - `int Id`, `string Code`, `string Name`, `string Unit`, `decimal ReorderLevel`, `decimal QuantityOnHand`, `decimal AverageCost`, `bool IsLowStock`.
- **`ProductQueryParameters`** *(`init` sealed record — لـ `GET /api/products`)*:
  - `string? Search { get; init; }` (افتراضي `null`).
  - `bool LowStockOnly { get; init; }` (افتراضي `false`).
  - `int Page { get; init; } = PaginationDefaults.DefaultPage;`
  - `int PageSize { get; init; } = PaginationDefaults.DefaultPageSize;`

#### ب) `ProductRequests.cs` (`namespace MiniStock.Application.DTOs.Products`)
- صفر أسطر `using`.
- **`CreateProductRequest`** *(`init` sealed record — لـ `POST /api/products`)*:
  - `string? Code`, `string? Name`, `string? Unit`, `decimal ReorderLevel`.
  - **حماية Over-posting:** لا يحتوي على `QuantityOnHand` أو `AverageCost` لأن كل منتج جديد يبدأ دائماً برصيد `0` ومتوسط تكلفة `0` على الخادم فقط.
- **`UpdateProductRequest`** *(`init` sealed record — لـ `PUT /api/products/{id}`)*:
  - `string? Name`, `string? Unit`, `decimal ReorderLevel`.
  - **حماية Over-posting:** يُمنع وجود `Code` أو `QuantityOnHand` أو `AverageCost` في الطلب نهائياً.

---

### المجلد 2: `api/MiniStock.Application/DTOs/Stock/`

#### أ) `StockRequests.cs` (`namespace MiniStock.Application.DTOs.Stock`)
- صفر أسطر `using`.
- **`ReceiveStockLineRequest`**: `int ProductId`, `decimal Quantity`, `decimal UnitCost`.
- **`ReceiveStockRequest`** *(لـ `POST /api/stock/receive`)*: `string? Reference`, `IReadOnlyList<ReceiveStockLineRequest>? Lines`.
- **`IssueStockLineRequest`**: `int ProductId`, `decimal Quantity`.
  - **حماية Over-posting:** ممنوع وجود `UnitCost` هنا لأن الصرف يتم دائماً بمتوسط التكلفة الحالي المحسوب على الخادم فقط.
- **`IssueStockRequest`** *(لـ `POST /api/stock/issue`)*: `string? Reference`, `IReadOnlyList<IssueStockLineRequest>? Lines`.
- **`AdjustStockRequest`** *(لـ `POST /api/stock/adjust`)*: `int ProductId`, `decimal CountedQuantity`, `string? Reason`.

#### ب) `StockResponses.cs` (`namespace MiniStock.Application.DTOs.Stock`)
- سطر `using`: `using MiniStock.Application.DTOs.Products;` (**بدون أي تعليق على سطر `using`**).
- **`StockMovementDto`** *(لـ `GET /api/products/{id}/movements` وضمن ردود عمليات المخزون)*:
  - `int Id`, `int ProductId`, `string ProductCode`, `string ProductName`, `string Type` (`"Receive"` / `"Issue"` / `"Adjust"` نصاً لوضوح العرض), `decimal Quantity` (موقّعة: `+` للاستلام، `-` للصرف، والفرق للتسوية), `decimal UnitCost`, `string? Reference`, `string? Reason`, `DateTime CreatedAt` (UTC).
- **`StockDocumentResultDto`** *(نتيجة `POST /api/stock/receive` و `POST /api/stock/issue`)*:
  - `string Operation` (`"Receive"` أو `"Issue"`), `string? Reference`, `IReadOnlyList<StockMovementDto> Movements`, `IReadOnlyList<ProductDto> UpdatedProducts`.
- **`StockAdjustResultDto`** *(نتيجة `POST /api/stock/adjust`)*:
  - `ProductDto Product`, `StockMovementDto Movement`.

---

### المجلد 3: `api/MiniStock.Application/DTOs/Reports/`

#### أ) `ValuationDtos.cs` (`namespace MiniStock.Application.DTOs.Reports`)
- صفر أسطر `using`.
- **`ValuationItemDto`**:
  - `int ProductId`, `string Code`, `string Name`, `string Unit`, `decimal QuantityOnHand`, `decimal AverageCost`, `decimal Value` (مقرّب لمنزلتين عشريتين بـ `AwayFromZero`).
- **`ValuationReportDto`** *(استجابة `GET /api/reports/valuation`)*:
  - `IReadOnlyList<ValuationItemDto> Items`, `decimal GrandTotal` (مجموع القيم المقرّبة).

---

## 5. جدول مطابقة أسماء الحقول مع عقد `Mini_Stock_Build_Task.pdf`

| اسم الحقل في PDF (`camelCase`) | الخاصية في C# (`PascalCase`) | الحالة |
| :--- | :--- | :---: |
| `search`, `lowStockOnly`, `page`, `pageSize` | `Search`, `LowStockOnly`, `Page`, `PageSize` | ✅ مطابق |
| `items`, `totalCount`, `page`, `pageSize` | `Items`, `TotalCount`, `Page`, `PageSize` (`PagedResult<T>`) | ✅ مطابق |
| `id`, `code`, `name`, `unit`, `reorderLevel`, `quantityOnHand`, `averageCost` | `Id`, `Code`, `Name`, `Unit`, `ReorderLevel`, `QuantityOnHand`, `AverageCost` | ✅ مطابق |
| `reference`, `lines`, `productId`, `quantity`, `unitCost` | `Reference`, `Lines`, `ProductId`, `Quantity`, `UnitCost` | ✅ مطابق |
| `countedQuantity`, `reason` | `CountedQuantity`, `Reason` | ✅ مطابق |
| `items`, `grandTotal` | `Items`, `GrandTotal` (`ValuationReportDto`) | ✅ مطابق |

---

## 6. شروط الجودة والتعليقات والتسليم بعد الموافقة

1. تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) تشرح كل `record` وخاصية وسبب إخفاء/وجود كل حقل (مثل منع Over-posting)، و**ممنوع تماماً وضع أي تعليقات على أسطر `using`**.
2. نوع **`decimal`** حصراً لكل الكميات والتكاليف والقيم (ممنوع `double`/`float`).
3. صفر حزم NuGet، صفر إشارات لـ EF Core أو ASP.NET، صفر أكواد HTTP (`400`/`404`/`409`).
4. التحقق من استخدام المسار الفعلي بمسافة عادية (`"Projects Folder"`) وعدم وجود أي مجلد خاطئ باسم `Projects%20Folder`.
5. تشغيل `dotnet build MiniStock.sln` من داخل `api/` → **`0 Warning(s)`** و **`0 Error(s)`**.
6. عرض محتوى الملفات الخمسة كاملة للمراجعة.
7. تحديث `Specket.md` (نقل `2.3` إلى `مكتملة (Completed)` ضمن المرحلة الثانية `3/4` وتوثيق إضافة `IsLowStock` وهيكلة ردود `/api/stock/*`) وتحديث `docs/tasks/task-2.3.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 7. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء واجهات أو تنفيذ الـ Repositories أو `UnitOfWork` (المهمة `2.4`).
- ممنوع إنشاء Services أو Controllers أو Middleware (المرحلة الثالثة).
- ممنوع تعديل أي ملف داخل `Domain` أو `Common` أو `Infrastructure` أو `API` أو ملفات `.csproj`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `2.4`.

---

## 8. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **الملفات الخمسة المنشأة داخل `api/MiniStock.Application/DTOs/` (المسار الصحيح بمسافة عادية `"Projects Folder"`):**
  1. `Products/ProductDtos.cs` (`ProductDto` مع `IsLowStock` و `ProductQueryParameters`).
  2. `Products/ProductRequests.cs` (`CreateProductRequest`, `UpdateProductRequest`).
  3. `Stock/StockRequests.cs` (`ReceiveStockLineRequest`, `ReceiveStockRequest`, `IssueStockLineRequest`, `IssueStockRequest`, `AdjustStockRequest` مع **`decimal? CountedQuantity`**).
  4. `Stock/StockResponses.cs` (`StockMovementDto`, `StockDocumentResultDto`, `StockAdjustResultDto`).
  5. `Reports/ValuationDtos.cs` (`ValuationItemDto`, `ValuationReportDto`).
- **قرار الأمان المطبّق:** جعل `AdjustStockRequest.CountedQuantity` من نوع `decimal?` لمنع التصفير الصامت للرصيد عند غياب الحقل في JSON، مع إبقاء `ProductId`, `Quantity`, `UnitCost` غير قابلة لـ null لأن `<= 0` مرفوض تلقائياً في التحقق، و`ReorderLevel` قيمتها الافتراضية `0m` صالحة.
- **التحقق من المسارات والنظافة:**
  - `Projects%20Folder` غير موجود (`False`).
  - صفر `double`/`float`، صفر حزم NuGet، صفر إشارات لـ EF Core/ASP.NET، صفر أكواد HTTP (`400`/`404`/`409`)، وصفر تعليقات على أسطر `using`.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **توثيق `Specket.md`:** أُضيف الافتراض رقم `14` (يشمل `IsLowStock`، هيكلة ردود `/api/stock/*`، و `decimal? CountedQuantity`) ونُقلت المهمة `2.3` إلى `مكتملة (Completed)`.
