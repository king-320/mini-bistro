# خطة المهمة 3.2: تسجيل خدمات التطبيق + `ExceptionHandlingMiddleware` + CORS + `Program.cs`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `3.2` من المرحلة الثالثة (`2/4`) — DI للخدمات + `ExceptionHandlingMiddleware` + CORS + `Program.cs` |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

تهيئة البنية التشغيلية لطبقة **`MiniStock.API`**: تسجيل خدمات التطبيق في حاوية DI، توحيد جميع استجابات الأخطاء بصيغة **`ProblemDetails`** (`application/problem+json`) عبر Middleware مركزي ومصنع موحّد لأخطاء ربط النموذج (Model Binding / JSON)، إعداد سياسة **CORS** مقيّدة لواجهة Angular، وضبط ترتيب خط الأنابيب في `Program.cs` مع بقائه معزولاً تماماً عن `AppDbContext` و `EF Core`.

---

## 3. نتيجة فحص `project.assets.json` والقرارات المقترحة (لموافقتك قبل التنفيذ)

### القرار 1 — تسجيل خدمات التطبيق (`IProductService`, `IStockService`, `IValuationService`)
- **نتيجة فحص `api/MiniStock.Application/obj/project.assets.json` (قراءة فقط):**
  يحتوي المشروع على `MiniStock.Domain/1.0.0` **فقط** (صفر حزم NuGet) — وبالتالي فإن `Microsoft.Extensions.DependencyInjection.Abstractions` و `IServiceCollection` **غير متاحين** داخل `MiniStock.Application` دون إضافة حزمة NuGet جديدة.
- **الخيار أ (الموصى به — صفر حزم NuGet إضافية):**
  إنشاء دالة امتداد نظيفة في `api/MiniStock.API/Extensions/ApplicationServiceExtensions.cs`:
  ```csharp
  public static IServiceCollection AddApplicationServices(this IServiceCollection services)
  ```
  لتسجيل الخدمات الثلاث بنطاق `Scoped`، مع إبقاء `MiniStock.Application` بصفر حزم NuGet وإبقاء `Program.cs` مرتباً ومتسقاً مع `AddInfrastructure(...)`.
- **الخيار ب (فقط إن طلبت ذلك صراحةً):**
  تثبيت `Microsoft.Extensions.DependencyInjection.Abstractions` بإصدار `11.0.1` داخل `MiniStock.Application` لإنشاء `api/MiniStock.Application/DependencyInjection.cs`.

### القرار 2 — `ZeroAdjustmentException` وتوحيد أخطاء Model Binding / JSON
- **`ZeroAdjustmentException` (`400 Bad Request`):**
  نوصي بتضمين `errors: { "countedQuantity": [ex.Message] }` إلى جانب `detail` حتى يعرض نموذج الجرد في Angular رسالة الخطأ تحت حقل `countedQuantity` مباشرةً.
- **أخطاء Model Binding / JSON غير الصالح (مثل JSON مكسور أو `"quantity": "abc"` أو `"quantity": null`):**
  نوصي بضبط `ApiBehaviorOptions.InvalidModelStateResponseFactory` ليعيد **نفس شكل `ProblemDetails`** (`application/problem+json`, `title`, `status: 400`, `detail`, `instance`, `traceId`, `errors` مع تنظيف بادئة `$.` من أسماء الحقول)، دون أي تعارض مع `ValidationErrorCollector` (لأن الطلبات الصالحة بنيوياً بنصوص أو قوائم ناقصة تمر عبر `string?` / `decimal?` / `IReadOnlyList?` إلى طبقة Services مباشرةً).

### القرار 3 — موقع قسم `Cors:AllowedOrigins`
- فحص الملفات الحالية: `appsettings.json` يحتوي `ConnectionStrings`, `Logging`, `AllowedHosts` فقط، و `appsettings.Development.json` يحتوي `Logging` فقط.
- **التوصية:** إضافة قسم `Cors:AllowedOrigins` داخل **`api/MiniStock.API/appsettings.json`** (`"http://localhost:4200"`) مع إبقاء `appsettings.Development.json` نظيفاً لتفادي أي مفاجأة عند تشغيل التقييم بأي ملف بيئة، ودون استخدام `AllowAnyOrigin()` أو `AllowCredentials()` (لأن التطبيق لا يستخدم Cookies).

---

## 4. الملفات المخطط إنشاؤها وتعديلها (بعد موافقتك فقط)

### 1. (جديد — وفق الخيار أ): `api/MiniStock.API/Extensions/ApplicationServiceExtensions.cs`
- **النطاق (`namespace`):** `MiniStock.API.Extensions`
- يضم دالتي امتداد نظيفتين:
  1. `AddApplicationServices(this IServiceCollection services)`: تسجّل `IProductService -> ProductService`, `IStockService -> StockService`, `IValuationService -> ValuationService` بنطاق `Scoped`.
  2. `ConfigureUnifiedValidationProblemDetails(this IServiceCollection services)`: تضبط `ApiBehaviorOptions.InvalidModelStateResponseFactory` لإرجاع `ProblemDetails` موحّد (`application/problem+json`) مع `traceId` و `errors` عند فشل Model Binding أو إرسال JSON غير صالح.

### 2. (جديد): `api/MiniStock.API/Middleware/ExceptionHandlingMiddleware.cs`
- **النطاق (`namespace`):** `MiniStock.API.Middleware`
- يعالج الاستثناءات مركزياً ويعيد `application/problem+json` متسقاً باستخدام `JsonSerializerOptions(JsonSerializerDefaults.Web)` (`CamelCase`):
  `title`, `status`, `detail`, `instance`, `traceId` (داخل الجذر أو `extensions.traceId` — نضعها عبر `ProblemDetails.Extensions["traceId"]` ليظهر `"traceId"` بمحاذاة المعيار)، و `errors` لأخطاء التحقق.
- **خريطة الاستثناءات:**

| الاستثناء | رمز HTTP | `errors` | سلوك التسجيل |
| :--- | :---: | :--- | :--- |
| `AppValidationException` | `400 Bad Request` | `ex.Errors` كاملة | `LogInformation` |
| `ZeroAdjustmentException` | `400 Bad Request` | `{ "countedQuantity": [ex.Message] }` | `LogInformation` |
| `NotFoundException` | `404 Not Found` | *(لا يوجد)* | `LogInformation` |
| `InsufficientStockException` | `409 Conflict` | *(لا يوجد)* | `LogInformation` |
| `ConflictException` | `409 Conflict` | *(لا يوجد)* | `LogInformation` |
| `OperationCanceledException` (`RequestAborted.IsCancellationRequested`) | `499` (إن لم تبدأ الاستجابة) | *(لا يوجد)* | `LogInformation` (لا يُسجَّل كـ `500`!) |
| أي `Exception` غير متوقع آخر | `500 Internal Server Error` | *(لا يوجد)* | `LogError` كامل + رسالة عامة آمنة فقط **بدون** `StackTrace` أو مسارات ملفات أو تفاصيل SQLite |

- التحقق الصريح من `!context.Response.HasStarted` قبل محاولة ضبط `StatusCode` أو كتابة الجسم.

### 3. (تحديث): `api/MiniStock.API/appsettings.json`
إضافة قسم `Cors`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=ministock.db;Default Timeout=5"
  },
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:4200"
    ]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### 4. (تحديث): `api/MiniStock.API/Program.cs`
- إبقاء `Program.cs` **خالياً تماماً** من أي إشارة إلى `AppDbContext` أو `Microsoft.EntityFrameworkCore`.
- تسجيل الخدمات:
  - `AddInfrastructure(builder.Configuration.GetConnectionString("DefaultConnection"))`
  - `AddApplicationServices()`
  - `AddControllers()`
  - `ConfigureUnifiedValidationProblemDetails()`
  - `AddCors` بسياسة `"AngularDevPolicy"` تقرأ `Cors:AllowedOrigins` (مع `AllowAnyHeader()` و `AllowAnyMethod()`، **وبدون** `AllowAnyOrigin()` و **بدون** `AllowCredentials()`).
  - `AddOpenApi()`
- استدعاء `await app.Services.InitializeDatabaseAsync();`
- **ترتيب خط الأنابيب بدقة:**
  1. `app.UseMiddleware<ExceptionHandlingMiddleware>();` *(أولاً ليلتقط أخطاء كامل خط الأنابيب)*
  2. `if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }`
  3. `if (!app.Environment.IsDevelopment()) { app.UseHttpsRedirection(); }` *(حتى لا تتعثر طلبات `http://localhost:4200 -> http://localhost:5217` أو CORS preflight `OPTIONS` بإعادة توجيه HTTPS أثناء التطوير)*
  4. `app.UseCors(corsPolicyName);` *(قبل `UseAuthorization` و `MapControllers`)*
  5. `app.UseAuthorization();`
  6. `app.MapControllers();`

### 5. (تنظيف تعليق فقط): `api/MiniStock.Infrastructure/DependencyInjection.cs`
- حذف الجملة القديمة من تعليق XML داخل `AddInfrastructure`:
  `"ستُضاف هنا لاحقاً تسجيلات الـ Repositories في المهام القادمة."`
  *(دون أي تعديل في الكود التنفيذي أو التوقيع.)*

---

## 5. شروط الجودة والتعليقات والتسليم بعد الموافقة

1. المسار الفعلي بمسافة عادية (`"Projects Folder"`) وعدم وجود `Projects%20Folder`.
2. تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) مع **صفر تعليقات على أسطر `using`**.
3. صفر حزم NuGet جديدة (وفق الخيار أ).
4. `dotnet build MiniStock.sln` من داخل `api/` → **`0 Warning(s)`** و **`0 Error(s)`**.
5. عرض محتوى الملفات المنشأة والمعدّلة كاملة.
6. تحديث `Specket.md` (نقل `3.2` إلى `مكتملة (Completed)` ضمن المرحلة الثالثة `2/4` وتوثيق سياسة CORS و `ExceptionHandlingMiddleware` وقرار تسجيل خدمات التطبيق) و `docs/tasks/task-3.2.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء Controllers (`ProductsController`, `StockController`, `ReportsController` — المهمة `3.3`).
- ممنوع تشغيل اختبار نقاط النهاية العشر (المهمة `3.4`) أو إنشاء `MiniStock.Tests` أو مشروع Angular.
- ممنوع تعديل `Domain` أو الخدمات أو DTOs أو Repositories أو Migrations أو `DbInitializer`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال للمهمة `3.3` تلقائياً.

---

## 7. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **القرارات الثلاثة المعتمدة:**
  1. القرار 1 (**الخيار أ**): تسجيل خدمات التطبيق الثلاث (`Scoped`) في `api/MiniStock.API/Extensions/ApplicationServiceExtensions.cs` (صفر حزم NuGet إضافية).
  2. القرار 2: تضمين `errors: { "countedQuantity": [ex.Message] }` لحالة `ZeroAdjustmentException` وضبط `InvalidModelStateResponseFactory`.
  3. القرار 3: وضع `Cors:AllowedOrigins` (`["http://localhost:4200"]`) في `appsettings.json` بدون `AllowAnyOrigin` وبدون `AllowCredentials`.
- **التفاصيل الدفاعية الأربع المطبّقة:**
  1. في `InvalidModelStateResponseFactory`: ضبط `ContentTypes.Add("application/problem+json")`، تجاهل إدخالات `Errors.Count == 0`، إزالة بادئة `$.`، تحويل الفارغ أو `$` إلى `"body"`، وتطبيع المقاطع إلى `camelCase`.
  2. في `ExceptionHandlingMiddleware`: ضبط `StatusCode = 499` و `LogInformation` دون كتابة جسم JSON عند إلغاء العميل، حقن `ILogger<ExceptionHandlingMiddleware>`، واستخدام `Activity.Current?.Id ?? context.TraceIdentifier` لـ `traceId`.
  3. تطبيع `Cors:AllowedOrigins` بتصفية الفراغ وإزالة `/` الأخيرة (`TrimEnd('/')`) وإزالة التكرار بـ `OrdinalIgnoreCase`.
  4. تنظيف الجملة القديمة فقط في تعليق XML داخل `Infrastructure/DependencyInjection.cs` دون أي تعديل تنفيذي.
- **الملفات المنشأة/المعدّلة (المسار الفعلي `"Projects Folder"`):**
  1. `api/MiniStock.API/Extensions/ApplicationServiceExtensions.cs`
  2. `api/MiniStock.API/Middleware/ExceptionHandlingMiddleware.cs`
  3. `api/MiniStock.API/appsettings.json`
  4. `api/MiniStock.API/Program.cs`
  5. `api/MiniStock.Infrastructure/DependencyInjection.cs`
- **التحقق من المسار والنظافة:**
  - `Projects%20Folder` غير موجود (`False`).
  - صفر تعليقات على أسطر `using`، صفر حزم NuGet جديدة، ويبقى `Program.cs` خالياً تماماً من أي إشارة كودية إلى `AppDbContext` أو `Microsoft.EntityFrameworkCore`.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.` — **`0 Warning(s)`** و **`0 Error(s)`**.
