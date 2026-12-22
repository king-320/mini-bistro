# خطة المهمة 2.2: بناء `Common/` داخل `MiniStock.Application`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `2.2` من المرحلة الثانية (`2/4`) — الاستثناءات + `PagedResult` + `PaginationDefaults` + أدوات التحقق |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

تأسيس الأدوات والعقود المشتركة داخل `api/MiniStock.Application/Common/` لتوحيد تمثيل أخطاء التحقق وعدم الوجود والتعارض (دون أي أكواد HTTP أو اعتماد على EF Core أو ASP.NET)، وتوحيد نموذج الترقيم المطابق حرفياً لعقد الـ API، وتوفير أدوات تجميع أخطاء التحقق وقواعد الأطوال والدقة المرتبطة بمصدر الحقيقة الواحد `CostingRules` في `MiniStock.Domain.Costing`.

---

## 3. الملفات الخمسة المخطط إنشاؤها (بعد موافقتك فقط)

### الملف 1: `api/MiniStock.Application/Common/Exceptions/ApplicationExceptions.cs`
- **النطاق (`namespace`):** `MiniStock.Application.Common.Exceptions`
- خالٍ تماماً من أكواد HTTP (`400`/`404`/`409`) — سيتولى `ExceptionHandlingMiddleware` في المرحلة الثالثة تحويلها إلى `ProblemDetails` موحّد.
- **الكلاسات الثلاثة:**
  1. **`public sealed class AppValidationException : Exception`**  
     *(اعتمدنا الاسم `AppValidationException` لتفادي أي تعارض اسمي مستقبلاً مع `System.ComponentModel.DataAnnotations.ValidationException`.)*
     - خاصية `public IReadOnlyDictionary<string, string[]> Errors { get; }` (نسخة محمية للقراءة فقط عبر `AsReadOnly()` وبمقارن `StringComparer.OrdinalIgnoreCase`).
     - مُنشئ أول: `AppValidationException(IDictionary<string, string[]> errors, string? message = null)` مع رسالة افتراضية واضحة بالعربية (`"فشل التحقق من صحة البيانات المدخلة."`) إذا لم تُمرَّر رسالة مخصصة.
     - مُنشئ ثانٍ لحقل واحد سريع: `AppValidationException(string field, string errorMessage)` يمرّر `errorMessage` كرسالة الاستثناء ويضيف الحقل إلى `Errors`.
  2. **`public sealed class NotFoundException : Exception`**  
     *(يُستخدم عند عدم العثور على مورد في مسارات الاستعلام/التعديل/الحذف مثل `/api/products/{id}`.)*
     - مُنشئ برسالة نصية: `NotFoundException(string message)`.
     - مُنشئ مساعد: `NotFoundException(string resourceName, object key)`.
  3. **`public sealed class ConflictException : Exception`**  
     *(يُستخدم لحالات التعارض مثل تكرار `Code` أو حذف منتج له حركات مسجّلة.)*
     - مُنشئ برسالة نصية: `ConflictException(string message)`.

> **ملاحظة مهمة:** لن نكرّر `InsufficientStockException` أو `ZeroAdjustmentException` هنا لأنهما معرّفان بالفعل في `MiniStock.Domain.Costing` وسيلتقطهما الـ Middleware مباشرةً.

---

### الملف 2: `api/MiniStock.Application/Common/Models/PagedResult.cs`
- **النطاق (`namespace`):** `MiniStock.Application.Common.Models`
- **التعريف:**
  ```csharp
  public sealed record PagedResult<T>(
      IReadOnlyList<T> Items,
      int TotalCount,
      int Page,
      int PageSize);
  ```
- **السبب:** مطابق حرفياً لعقد `GET /api/products` في `Mini_Stock_Build_Task.pdf` (`{ items, totalCount, page, pageSize }`) **دون أي حقول إضافية** مثل `TotalPages` للحفاظ على دقة العقد.

---

### الملف 3: `api/MiniStock.Application/Common/Models/PaginationDefaults.cs`
- **النطاق (`namespace`):** `MiniStock.Application.Common.Models`
- **الثوابت والدالة:**
  - `public const int DefaultPage = 1;`
  - `public const int DefaultPageSize = 10;`
  - `public const int MaxPageSize = 100;`
  - `public static (int Page, int PageSize) Normalize(int page, int pageSize)`
    - إذا `page < 1` → يعيد `DefaultPage` (`1`).
    - إذا `pageSize < 1` → يعيد `DefaultPageSize` (`10`).
    - إذا `pageSize > MaxPageSize` → يعيد `MaxPageSize` (`100`).

> **قرار تصميمي (التطبيع مقابل إرجاع 400 — لتوثيقه في `Specket.md` و `README.md`):**  
> **التوصية: اعتماد التطبيع (`Normalize`).** لأن ملف المهمة لم يدرج `page`/`pageSize` ضمن حالات التحقق التي ترجع `400`، وكثيراً ما ترسل الواجهات الأمامية `?page=&pageSize=` أو قيماً افتراضية. كما أن سقف `MaxPageSize = 100` يحمي الذاكرة ويحقق القاعدة المعمارية (عدم تحميل الجدول كاملاً في الذاكرة) دون مفاجأة المستخدم بأخطاء غير ضرورية. *(إن كنت تفضّل رفض القيم غير الصالحة بـ `400` بدلاً من التطبيع، أخبرني عند الموافقة.)*

---

### الملف 4: `api/MiniStock.Application/Common/Validation/ValidationErrorCollector.cs`
- **النطاق (`namespace`):** `MiniStock.Application.Common.Validation`
- **سطر `using`:** `using MiniStock.Application.Common.Exceptions;` (**بدون أي تعليق على سطر `using`**).
- **الوظيفة:** تجميع عدة أخطاء تحقق لكل حقل في قاموس واحد غير حساس لحالة أحرف اسم الحقل (`StringComparer.OrdinalIgnoreCase`) ثم رمي `AppValidationException` دفعةً واحدة بدلاً من التوقف عند أول خطأ فقط، مما يمكّن الواجهة الأمامية من عرض جميع رسائل الحقول للمستخدم دفعةً واحدة.
- **الخصائص والدوال:**
  - `public bool HasErrors => _errors.Count > 0;`
  - `public void Add(string field, string message)`
  - `public IReadOnlyDictionary<string, string[]> ToDictionary()`
  - `public void ThrowIfAny(string? message = null)`

---

### الملف 5: `api/MiniStock.Application/Common/Validation/StockValidationRules.cs`
- **النطاق (`namespace`):** `MiniStock.Application.Common.Validation`
- **سطر `using`:** `using MiniStock.Domain.Costing;` (**بدون أي تعليق على سطر `using`**).
- **ثوابت الأطوال القصوى المطابقة حرفياً لـ Fluent API في المرحلة الأولى:**
  - `public const int ProductCodeMaxLength = 50;`
  - `public const int ProductNameMaxLength = 150;`
  - `public const int ProductUnitMaxLength = 30;`
  - `public const int ReferenceMaxLength = 100;`
  - `public const int ReasonMaxLength = 250;`
- **الدوال المساعدة الصافية:**
  - `public static string? NormalizeOptionalText(string? value)` — تطبّق `Trim()` وتعيد `null` إذا كان النص فارغاً أو مسافات فقط.
  - `public static bool HasMaxLength(string value, int maxLength)` — تتحقق أن طول النص لا يتجاوز الحد الأقصى المسموح (مع حماية دفاعية `ArgumentNullException.ThrowIfNull` و `ArgumentOutOfRangeException.ThrowIfNegative`).
  - `public static bool IsValidQuantityPrecision(decimal value)` — تعيد `CostingRules.HasValidDecimalPlaces(value, CostingRules.QuantityMaxDecimalPlaces)`.
  - `public static bool IsValidUnitCostPrecision(decimal value)` — تعيد `CostingRules.HasValidDecimalPlaces(value, CostingRules.UnitCostMaxDecimalPlaces)`.

---

## 4. شروط الجودة والتعليقات والتسليم بعد الموافقة

1. تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) تشرح كل كلاس ودالة وخاصية، و**ممنوع تماماً وضع أي تعليقات على أسطر `using`**.
2. صفر حزم NuGet إضافية، صفر إشارات لـ EF Core أو ASP.NET أو أكواد HTTP (`400`/`404`/`409`) داخل `MiniStock.Application`.
3. تشغيل `dotnet build MiniStock.sln` من داخل `api/` → **`0 Warning(s)`** و **`0 Error(s)`**.
4. عرض محتوى الملفات الخمسة كاملة للمراجعة.
5. تحديث `Specket.md` (نقل المهمة `2.2` إلى `مكتملة (Completed)` ضمن المرحلة الثانية `2/4` وتوثيق افتراض تطبيع Pagination ومواءمة وصف `2.3`/`2.4`) وتحديث `docs/tasks/task-2.2.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 5. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء DTOs (المهمة `2.3`) أو واجهات/تنفيذ الـ Repositories (المهمة `2.4`).
- ممنوع تعديل أي ملف داخل `Domain` أو `Infrastructure` أو `API` أو ملفات `.csproj`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `2.3`.

---

## 6. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **الملفات الخمسة المنشأة داخل `api/MiniStock.Application/Common/`:**
  1. `Exceptions/ApplicationExceptions.cs` (`AppValidationException`, `NotFoundException`, `ConflictException`).
  2. `Models/PagedResult.cs` (`Items`, `TotalCount`, `Page`, `PageSize` فقط).
  3. `Models/PaginationDefaults.cs` (`DefaultPage = 1`, `DefaultPageSize = 10`, `MaxPageSize = 100`, `Normalize`).
  4. `Validation/ValidationErrorCollector.cs` (`HasErrors`, `Add`, `ToDictionary`, `ThrowIfAny`).
  5. `Validation/StockValidationRules.cs` (ثوابت الأطوال + `NormalizeOptionalText`, `HasMaxLength`, `IsValidQuantityPrecision`, `IsValidUnitCostPrecision`).
- **التفاصيل الدفاعية الثلاثة المطبّقة:**
  1. نسخ القاموس وكل مصفوفة داخلية (`ToArray()`) بمقارن `OrdinalIgnoreCase` وتغليفه بـ `AsReadOnly()` داخل `AppValidationException`.
  2. إلحاق الرسائل الجديدة بقائمة الحقل عند تكرار المفتاح دون الكتابة فوقها في `ValidationErrorCollector.Add`، وإرجاع نسخ جديدة (`ToArray()`) من `ToDictionary()`.
  3. توضيح ضرورة تمرير النص بعد `Trim()` للنصوص الإلزامية في تعليق `StockValidationRules.HasMaxLength`.
- **توثيق افتراض الترقيم:** أُضيف البند رقم `13` في قسم الافتراضات داخل `Specket.md` حول تطبيع `page`/`pageSize` بدلاً من إرجاع `400`.
- **التحقق من شروط الجودة:**
  - صفر حزم NuGet، صفر إشارات لـ EF Core/ASP.NET، صفر أكواد HTTP (`400`/`404`/`409`)، وصفر تعليقات على أسطر `using`.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **حدود المهمة:** لم تُنشأ DTOs أو Repositories، ولم يُعدَّل أي ملف خارج `api/MiniStock.Application/Common/` أو `Specket.md` أو `task-2.2.md`، ولم يتم عمل `git init`/`git commit`.
