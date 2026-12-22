# خطة المهمة 3.3: بناء Controllers العشرة + إصلاح ترويسات CORS في `ExceptionHandlingMiddleware`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `3.3` من المرحلة الثالثة (`3/4`) — الـ Controllers الثلاثة + إصلاح ترويسات CORS |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

بناء الـ **Thin Controllers** الثلاثة لتغطية **نقاط النهاية العشر كاملةً** وفق عقد `Mini_Stock_Build_Task.pdf` دون أي منطق أعمال أو `try/catch` أو إشارات إلى `AppDbContext`/المستودعات، مع إصلاح حفظ ترويسات CORS (`Access-Control-*` و `Vary`) داخل `ExceptionHandlingMiddleware` حتى يتمكن متصفح Angular (`http://localhost:4200`) من قراءة استجابات الأخطاء (`ProblemDetails`) بدلاً من فشلها بخطأ CORS.

---

## 3. نتائج الفحص المسبق والقرارات المقترحة (لموافقتك قبل التنفيذ)

### أ) فحص ملفات القالب الافتراضية (`WeatherForecast`)
تم فحص مجلد `api/MiniStock.API/` (قراءة فقط):
- **خالٍ تماماً** من `WeatherForecast.cs` و `Controllers/WeatherForecastController.cs` و `MiniStock.API.http` (حُذفت جميعها منذ المهمة `1.1`).
- مجلد `api/MiniStock.API/Controllers/` فارغ وجاهز تماماً.

### ب) القرار 1 — قيد المسار `{id}` مقابل `{id:int}`
- **الخيار أ (الموصى به):** استخدام **`"{id}"`** و **`"{id}/movements"`** بدون قيد `:int`.
  - **السبب:** عند إرسال معرّف غير رقمي مثل `GET /api/products/abc` يدخل الطلب إلى Model Binding ويُعيد **`400 Bad Request` بصيغة `ProblemDetails` موحّدة (`application/problem+json`)** عبر `InvalidModelStateResponseFactory` (مع `errors.id` و `traceId`)، بدلاً من `404` فارغة من طبقة التوجيه — وهو ما يضمن شكلاً موحّداً لكل الأخطاء أمام Angular Interceptor، ولا يوجد أي مسار فرعي يتعارض مع `{id}`.
- **الخيار ب (البديل):** استخدام `"{id:int}"` (يُعيد `404` فارغة من طبقة التوجيه عند `/api/products/abc`).

### ج) القرار 2 — ترتيب `UseCors` مقابل `MapOpenApi` في `Program.cs`
- **التوصية:** **إبقاء `Program.cs` كما هو دون تعديل.**
  - **السبب:** دالة `app.MapOpenApi()` في ASP.NET Core تسجّل **Endpoint** (تماماً مثل `MapControllers()`) ولا تنفّذ Middleware فورياً في ذلك الموضع؛ وبالتالي يعمل `app.UseCors("AngularDevPolicy")` بالفعل قبل تنفيذ مسار OpenAPI، مما يُبقي نطاق المهمة `3.3` مركّزاً على الملفات الأربعة فقط.

---

## 4. الملفات الأربعة المخطط إنشاؤها وتعديلها (بعد موافقتك فقط)

*(جميع الـ Controllers تحمل `[ApiController]`، مسارات صريحة بأحرف صغيرة، تحقن واجهات الخدمات فقط، تمرّر `CancellationToken` في كل Action، صفر `try/catch`، وتضم توصيفات `[ProducesResponseType]` كاملة لتوثيق OpenAPI شاملة `ProblemDetails`.)*

### 1. (جديد): `api/MiniStock.API/Controllers/ProductsController.cs`
- **النطاق (`namespace`):** `MiniStock.API.Controllers`
- **المسار الأساسي:** `[Route("api/products")]` — يحقن `IProductService` فقط.
- **العمليات الست:**

| الطريقة | المسار | الدالة | استجابات HTTP الموثّقة |
| :---: | :--- | :--- | :--- |
| `GET` | `/api/products` | `GetPaged([FromQuery] ProductQueryParameters query, CancellationToken cancellationToken)` | `200 OK` (`PagedResult<ProductDto>`) |
| `GET` | `/api/products/{id}` | `GetById(int id, CancellationToken cancellationToken)` | `200 OK` (`ProductDto`) \| `400` \| `404` (`ProblemDetails`) |
| `POST` | `/api/products` | `Create([FromBody] CreateProductRequest request, CancellationToken cancellationToken)` | `201 Created` (`CreatedAtAction(nameof(GetById), new { id = created.Id }, created)` مع ترويسة `Location`) \| `400` \| `409` |
| `PUT` | `/api/products/{id}` | `Update(int id, [FromBody] UpdateProductRequest request, CancellationToken cancellationToken)` | `200 OK` (`ProductDto`) \| `400` \| `404` \| `409` |
| `DELETE` | `/api/products/{id}` | `Delete(int id, CancellationToken cancellationToken)` | `204 No Content` \| `400` \| `404` \| `409` |
| `GET` | `/api/products/{id}/movements` | `GetMovements(int id, [FromQuery] int page = PaginationDefaults.DefaultPage, [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize, CancellationToken cancellationToken = default)` | `200 OK` (`PagedResult<StockMovementDto>`) \| `400` \| `404` |

### 2. (جديد): `api/MiniStock.API/Controllers/StockController.cs`
- **النطاق (`namespace`):** `MiniStock.API.Controllers`
- **المسار الأساسي:** `[Route("api/stock")]` — يحقن `IStockService` فقط.
- **العمليات الثلاث:**

| الطريقة | المسار | الدالة | استجابات HTTP الموثّقة |
| :---: | :--- | :--- | :--- |
| `POST` | `/api/stock/receive` | `Receive([FromBody] ReceiveStockRequest request, CancellationToken cancellationToken)` | `200 OK` (`StockDocumentResultDto`) \| `400` \| `409` |
| `POST` | `/api/stock/issue` | `Issue([FromBody] IssueStockRequest request, CancellationToken cancellationToken)` | `200 OK` (`StockDocumentResultDto`) \| `400` \| `409` |
| `POST` | `/api/stock/adjust` | `Adjust([FromBody] AdjustStockRequest request, CancellationToken cancellationToken)` | `200 OK` (`StockAdjustResultDto`) \| `400` \| `409` |

### 3. (جديد): `api/MiniStock.API/Controllers/ReportsController.cs`
- **النطاق (`namespace`):** `MiniStock.API.Controllers`
- **المسار الأساسي:** `[Route("api/reports")]` — يحقن `IValuationService` فقط.
- **العملية الواحدة:**

| الطريقة | المسار | الدالة | استجابات HTTP الموثّقة |
| :---: | :--- | :--- | :--- |
| `GET` | `/api/reports/valuation` | `GetValuation(CancellationToken cancellationToken)` | `200 OK` (`ValuationReportDto`) |

### 4. (تعديل مهم): `api/MiniStock.API/Middleware/ExceptionHandlingMiddleware.cs`
- المشكلة الحالية: `context.Response.Clear();` يمسح ترويسات `Access-Control-*` و `Vary` التي أضافها `UseCors`.
- **الإصلاح:**
  1. قبل `context.Response.Clear()`، حفظ كل الترويسات التي يبدأ اسمها بـ `"Access-Control-"` (غير حساس لحالة الأحرف) أو تساوي `"Vary"` في قائمة مؤقتة (`List<KeyValuePair<string, StringValues>>`).
  2. استدعاء `context.Response.Clear()`.
  3. إعادة إسناد الترويسات المحفوظة إلى `context.Response.Headers` قبل ضبط `StatusCode` و `ContentType` وكتابة جسم JSON.
  4. الإبقاء على التحقق من `!context.Response.HasStarted`، و**عدم** إضافة أي ترويسات CORS لنطاقات غير مسموح بها أصلاً.

---

## 5. شروط الجودة والتعليقات والتسليم بعد الموافقة

1. المسار الفعلي بمسافة عادية (`"Projects Folder"`) وعدم وجود `Projects%20Folder`.
2. تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) مع **صفر تعليقات على أسطر `using`**.
3. صفر حزم NuGet جديدة، وخلو الـ Controllers تماماً من أي إشارة إلى `AppDbContext` أو `EF Core` أو `Repositories` أو منطق حسابي.
4. `dotnet build MiniStock.sln` من داخل `api/` → **`0 Warning(s)`** و **`0 Error(s)`**.
5. عرض محتوى الملفات الثلاثة الجديدة + `ExceptionHandlingMiddleware.cs` كاملة.
6. تحديث `Specket.md` (نقل `3.3` إلى `مكتملة (Completed)` ضمن المرحلة الثالثة `3/4` وتوثيق قرار قيد `{id}` وإصلاح ترويسات CORS) و `docs/tasks/task-3.3.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع تشغيل اختبارات HTTP الحية الآن (المهمة `3.4`).
- ممنوع تعديل `Domain` أو `Application` أو `Infrastructure` أو `Migrations` أو `DbInitializer` أو `Program.cs`.
- ممنوع إنشاء `MiniStock.Tests` أو مشروع Angular (المرحلتان 4 و 5).
- ممنوع عمل `git init` أو `git commit` أو الانتقال للمهمة `3.4` تلقائياً.

---

## 7. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **القرارات والتفاصيل المعتمدة:**
  1. القرار 1 (**الخيار أ**): استخدام `"{id}"` و `"{id}/movements"` بدون `:int` لإرجاع `400 ProblemDetails` موحّدة عند المعرّفات غير الرقمية.
  2. القرار 2: إبقاء `Program.cs` كما هو دون تعديل.
  3. جعل كل Controller من نوع `public sealed class : ControllerBase` مع `ArgumentNullException.ThrowIfNull` وعدم إضافة `[Produces("application/json")]`.
  4. في `ExceptionHandlingMiddleware.cs`: استيراد `Microsoft.Extensions.Primitives` وحفظ ترويسات `Access-Control-*` و `Vary` قبل `context.Response.Clear()` وإعادتها عبر `Headers[key] = value` مع الإبقاء على `!context.Response.HasStarted`.
  5. استيراد `MiniStock.Application.Common.Models` في `ProductsController.cs` لاستخدام `PaginationDefaults`.
- **الملفات المنشأة/المعدّلة (المسار الفعلي `"Projects Folder"`):**
  1. `api/MiniStock.API/Controllers/ProductsController.cs` (6 عمليات).
  2. `api/MiniStock.API/Controllers/StockController.cs` (3 عمليات).
  3. `api/MiniStock.API/Controllers/ReportsController.cs` (عملية واحدة).
  4. `api/MiniStock.API/Middleware/ExceptionHandlingMiddleware.cs` (حفظ ترويسات CORS).
- **التحقق من المسار والنظافة:**
  - `Projects%20Folder` غير موجود (`False`).
  - صفر ملفات قالب قديمة (`WeatherForecast`).
  - صفر تعليقات على أسطر `using`، صفر حزم NuGet جديدة، وصفر إشارات إلى `AppDbContext`/`EF Core`/`Repositories`/`try-catch`/`[Produces(` داخل الـ Controllers.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.` — **`0 Warning(s)`** و **`0 Error(s)`**.
- **حدود المهمة:** لم تُشغَّل اختبارات HTTP الحية (المهمة `3.4`) ولم يُنفَّذ `git commit`.
