# خطة المهمة 1.4: إعداد `appsettings.json` و `DependencyInjection.cs` و `Program.cs`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `1.4` من المرحلة الأولى (`4/6`) — ربط إعدادات SQLite وتهيئة `DependencyInjection.cs` و `Program.cs` |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

إضافة سلسلة اتصال SQLite داخل `appsettings.json`، وبناء نقطة تسجيل مركزية (`AddInfrastructure`) داخل `MiniStock.Infrastructure/DependencyInjection.cs`، واستدعاؤها في `Program.cs` بحيث تبقى طبقة `MiniStock.API` مفصولة تماماً عن `AppDbContext` و `Microsoft.EntityFrameworkCore`، مع توثيق منافذ التشغيل الفعلية من `launchSettings.json`.

---

## 3. نتائج فحص الملفات الحالية والاعتماديات (قراءة فقط)

### أ) منافذ التشغيل الفعلية من `api/MiniStock.API/Properties/launchSettings.json`
| ملف التشغيل (Profile) | الروابط الفعلية (`applicationUrl`) | البيئة | الملاحظة |
| :--- | :--- | :--- | :--- |
| **`http`** | `http://localhost:5217` | `Development` | **الموصى به لاحقاً لبيئة Angular** لتفادي تضارب CORS مع إعادة التوجيه إلى HTTPS |
| **`https`** | `https://localhost:7072;http://localhost:5217` | `Development` | يتيح الاتصال عبر HTTPS أو HTTP (`launchBrowser: false`) |

### ب) فحص توفر `IServiceCollection` و `IConfiguration` داخل `MiniStock.Infrastructure`
بعد فحص ملف `obj/project.assets.json` (قراءة فقط):

| النوع | الحالة | المصدر |
| :--- | :--- | :--- |
| `IServiceCollection` | **متاح** تلقائياً | عبر الاعتمادية العابرة `Microsoft.Extensions.DependencyInjection/11.0.1` القادمة من `Microsoft.EntityFrameworkCore.Sqlite/11.0.1` |
| `IConfiguration` | **غير متاح** حالياً | غير موجود ضمن الاعتماديات العابرة لحزمة `Microsoft.EntityFrameworkCore.Sqlite`، ويحتاج إضافة حزمة `Microsoft.Extensions.Configuration.Abstractions` |

### القرار المقترح لتوقيع `AddInfrastructure`
- **الخيار أ (الموصى به — صفر حزم NuGet إضافية):**
  استخدام التوقيع التالي في `MiniStock.Infrastructure/DependencyInjection.cs`:
  ```csharp
  public static IServiceCollection AddInfrastructure(
      this IServiceCollection services,
      string? connectionString)
  ```
  واستدعاؤه من `Program.cs` هكذا:
  ```csharp
  builder.Services.AddInfrastructure(
      builder.Configuration.GetConnectionString("DefaultConnection"));
  ```
  **المزايا:** يحافظ على صفر حزم إضافية، ويتفادى تحذير `CS8604` (بفضل `string?`)، ويُبقي التحقق من الفراغ/الغياب داخل `AddInfrastructure` مع رمي `InvalidOperationException` برسالة واضحة، ويُبقي `Program.cs` خالياً تماماً من `AppDbContext` و `Microsoft.EntityFrameworkCore`.

- **الخيار ب (فقط في حال طلبت ذلك صراحةً):**
  تثبيت حزمة `Microsoft.Extensions.Configuration.Abstractions` بإصدار `11.0.1` داخل `MiniStock.Infrastructure` لاستخدام التوقيع `AddInfrastructure(this IServiceCollection services, IConfiguration configuration)`.

> *(أنتظر موافقتك على **الخيار أ** — أو توجيهك بالخيار ب إن رغبت.)*

### ج) حالة `appsettings.json` و `Program.cs` الحالية
- `api/MiniStock.API/appsettings.json`: يحتوي حالياً على `Logging` و `AllowedHosts` فقط (لا يوجد قسم `ConnectionStrings`).
- `api/MiniStock.API/Program.cs`: قالب Web API القياسي لـ .NET 11 (`AddControllers`, `AddOpenApi`, `MapOpenApi`, `UseHttpsRedirection`, `UseAuthorization`, `MapControllers`, `app.Run`).

---

## 4. التغييرات المخططة (تُنفَّذ فقط بعد موافقتك)

### 1. تحديث `api/MiniStock.API/appsettings.json`
إضافة قسم `ConnectionStrings` مع الإبقاء على `Logging` و `AllowedHosts` كما هما:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=ministock.db;Default Timeout=5"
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
> **لماذا `Default Timeout=5`؟**  
> لمنح SQLite مهلة انتظار تصل إلى **5 ثوانٍ** عند تصادم عمليتَي كتابة متزامنتَين (مثل صرفَين متوازيَين لنفس المنتج) بدلاً من الفشل الفوري بخطأ `SQLITE_BUSY`.

### 2. إنشاء `api/MiniStock.Infrastructure/DependencyInjection.cs`
- **النطاق (`namespace`):** `MiniStock.Infrastructure`
- **أسطر `using`:** `Microsoft.EntityFrameworkCore` و `Microsoft.Extensions.DependencyInjection` و `MiniStock.Infrastructure.Persistence` (**بدون أي تعليقات على أسطر `using`**).
- **المحتوى:**
  - `public static class DependencyInjection`
  - دالة الامتداد `AddInfrastructure(this IServiceCollection services, string? connectionString)` (وفق الخيار أ الموصى به):
    - التحقق من أن `connectionString` ليست `null` أو فارغة أو مسافات عبر `string.IsNullOrWhiteSpace(connectionString)` ورمي `InvalidOperationException` برسالة عربية/واضحة تشير إلى فقدان `ConnectionStrings:DefaultConnection`.
    - تسجيل `AppDbContext` باستخدام:
      ```csharp
      services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
      ```
    - إرجاع `services`.
  - تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) تشرح الكلاس والدالة وسبب `Default Timeout=5` وملاحظة أن تسجيلات الـ Repositories ودالة `InitializeDatabaseAsync` ستُضاف لاحقاً في هذا الملف.

### 3. تحديث `api/MiniStock.API/Program.cs`
- إضافة `using MiniStock.Infrastructure;` (**بدون أي تعليق على سطر `using`**).
- استدعاء `builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("DefaultConnection"));` بعد `var builder = WebApplication.CreateBuilder(args);`.
- بقاء `Program.cs` نظيفاً تماماً بدون أي إشارة مباشرة إلى `AppDbContext` أو `Microsoft.EntityFrameworkCore`.
- الإبقاء على باقي إعدادات القالب (`AddControllers`, `AddOpenApi`, `MapOpenApi`, `UseHttpsRedirection`, `UseAuthorization`, `MapControllers`) كما هي حالياً إلى المرحلة الثالثة.

---

## 5. معايير التحقق والتسليم بعد الموافقة والتنفيذ

1. تشغيل `dotnet build MiniStock.sln` من داخل `api/` والتأكد من النتيجة: **`0 Warning(s)`** و **`0 Error(s)`**.
2. عرض محتوى الملفات الثلاثة كاملة (`DependencyInjection.cs` و `appsettings.json` و `Program.cs`) وملخص منافذ `launchSettings.json`.
3. تحديث `Specket.md` لنقل المهمة `1.4` إلى `مكتملة (Completed)` مع تسجيل منافذ التشغيل الفعلية (`http://localhost:5217` و `https://localhost:7072`) للمرجع، وتحديث `docs/tasks/task-1.4.md` إلى `مكتملة (Completed)` ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع توليد Migrations أو تشغيل أي أمر `dotnet ef` أو إنشاء ملف `ministock.db` (المهمتان `1.5` و `1.6`).
- ممنوع إنشاء `DbInitializer.cs` أو تفعيل `WAL` الآن (المهمة `1.6`).
- ممنوع إضافة CORS أو `ExceptionHandlingMiddleware` أو Controllers أو Repositories (المراحل القادمة).
- ممنوع تعديل أي ملف في `Domain` أو `Application` أو ملفات `.csproj` أو `appsettings.Development.json`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `1.5`.

---

## 7. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **القرار المعتمد:** **الخيار أ** — استخدام التوقيع `AddInfrastructure(this IServiceCollection services, string? connectionString)` بصفر حزم NuGet إضافية.
- **الملفات المنشأة/المحدّثة:**
  1. `api/MiniStock.API/appsettings.json` — إضافة `ConnectionStrings:DefaultConnection = "Data Source=ministock.db;Default Timeout=5"`.
  2. `api/MiniStock.Infrastructure/DependencyInjection.cs` — كلاس `DependencyInjection` مع دالة `AddInfrastructure` والتحقق من عدم الفراغ (`InvalidOperationException`) وتسجيل `AppDbContext` مع `UseSqlite`.
  3. `api/MiniStock.API/Program.cs` — استدعاء `builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("DefaultConnection"))` دون أي إشارة مباشرة إلى `AppDbContext` أو `Microsoft.EntityFrameworkCore`.
- **منافذ التشغيل المثبتة في `Specket.md`:**
  - `http://localhost:5217` (ملف `http` — الموصى به لـ Angular).
  - `https://localhost:7072` (ملف `https`: `https://localhost:7072;http://localhost:5217`).
- **التحقق من شروط الجودة:**
  - تعليقات عربية مفصلة، و**صفر تعليقات على أسطر `using`**.
  - لم تُضَف أي حزم NuGet ولم يُعدَّل أي ملف `.csproj` أو `Domain` أو `Application` أو `appsettings.Development.json`.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **حدود المهمة:** لم يتم إنشاء `Migrations` أو `DbInitializer.cs` أو `ministock.db` أو تفعيل `WAL` أو عمل `git init`/`git commit`.
