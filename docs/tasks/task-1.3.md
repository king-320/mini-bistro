# خطة المهمة 1.3: بناء `AppDbContext` وإعدادات Fluent API داخل `MiniStock.Infrastructure`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `1.3` من المرحلة الأولى (`3/6`) — بناء `AppDbContext` وإعدادات Fluent API |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

تأسيس طبقة الوصول إلى قاعدة البيانات عبر EF Core (**`AppDbContext`**) وضبط المخطط العلائقي بالكامل باستخدام **Fluent API** (بفصل تام عن طبقة `MiniStock.Domain` الصافية)، مع فرض تفرد كود المنتج، ودقة المنازل العشرية، ورمز التزامن `Version`، وقيود `CHECK` المتوافقة مع طريقة تخزين `decimal` في SQLite، وسياسة الحذف المقيّد `DeleteBehavior.Restrict`، والفهرس المركّب لتسريع استعلام سجل الحركات.

---

## 3. الملفات الثلاثة المطلوب إنشاؤها (بعد موافقتك فقط)

### الملف 1: `api/MiniStock.Infrastructure/Persistence/AppDbContext.cs`
- **النطاق (`namespace`):** `MiniStock.Infrastructure.Persistence`
- **أسطر `using`:** `Microsoft.EntityFrameworkCore` و `MiniStock.Domain.Entities` (**بدون أي تعليقات على أسطر `using`**).
- **التصميم:**
  - يرث من `DbContext` مع المُنشئ:
    ```csharp
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    ```
  - خصائص الجداول:
    - `public DbSet<Product> Products => Set<Product>();`
    - `public DbSet<StockMovement> StockMovements => Set<StockMovement>();`
  - داخل `protected override void OnModelCreating(ModelBuilder modelBuilder)`:
    - استدعاء `base.OnModelCreating(modelBuilder);`
    - تطبيق جميع إعدادات Fluent API تلقائياً من الـ Assembly الحالي:
      ```csharp
      modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
      ```

---

### الملف 2: `api/MiniStock.Infrastructure/Persistence/Configurations/ProductConfiguration.cs`
- **النطاق (`namespace`):** `MiniStock.Infrastructure.Persistence.Configurations`
- **التنفيذ:** `public class ProductConfiguration : IEntityTypeConfiguration<Product>`
- **إعداد الجدول وقيود `CHECK` (باستخدام الصيغة الحديثة `builder.ToTable("Products", tableBuilder => { ... })` لتجنب أي تحذيرات تقادم في EF Core 11):**
  - `CK_Products_QuantityOnHand_NonNegative`: `CAST("QuantityOnHand" AS REAL) >= 0`
  - `CK_Products_ReorderLevel_NonNegative`: `CAST("ReorderLevel" AS REAL) >= 0`
  - `CK_Products_AverageCost_NonNegative`: `CAST("AverageCost" AS REAL) >= 0`

> **لماذا `CAST(... AS REAL) >= 0`؟**  
> لأن مزوّد EF Core لـ SQLite يخزّن قيم `decimal` كنص (`TEXT`). في SQLite تكون نتيجة المقارنة النصية مع الرقم الصفر مثل `'-5.0' >= 0` هي **`true`** بشكل خاطئ لأن أي نص يُرتَّب بعد الأرقام في قواعد مقارنة SQLite. لذلك التحويل العددي عبر `CAST(... AS REAL)` ضروري لضمان فرض القيد فعلياً على مستوى قاعدة البيانات.

- **المفتاح الأساسي:** `builder.HasKey(p => p.Id);`
- **الخصائص والقيود والفهارس:**

| الخاصية | الإعداد في Fluent API | الغرض / القاعدة |
| :--- | :--- | :--- |
| `Code` | `.IsRequired().HasMaxLength(50)` + `HasIndex(p => p.Code).IsUnique()` | فرض عدم تكرار كود المنتج على مستوى قاعدة البيانات لدعم استجابة `409 Conflict` |
| `Name` | `.IsRequired().HasMaxLength(150)` | اسم المنتج إلزامي بحد أقصى 150 حرفاً |
| `Unit` | `.IsRequired().HasMaxLength(30)` | وحدة القياس إلزامية بحد أقصى 30 حرفاً |
| `ReorderLevel` | `.IsRequired().HasPrecision(18, 3)` | حد إعادة الطلب حتى **3 منازل عشرية** |
| `QuantityOnHand` | `.IsRequired().HasPrecision(18, 3)` | الكمية المتاحة حتى **3 منازل عشرية** |
| `AverageCost` | `.IsRequired().HasPrecision(18, 4)` | متوسط التكلفة المرجّح حتى **4 منازل عشرية** |
| `Version` | `.IsRequired().IsConcurrencyToken()` | رمز التزامن المتفائل (**بدون `HasDefaultValue(1)`** حتى يعتمد EF Core على التهيئة الافتراضية `= 1` في كيان `Product` مباشرةً ويتفادى تعارضات القيمة الافتراضية مع Concurrency Token) |

---

### الملف 3: `api/MiniStock.Infrastructure/Persistence/Configurations/StockMovementConfiguration.cs`
- **النطاق (`namespace`):** `MiniStock.Infrastructure.Persistence.Configurations`
- **التنفيذ:** `public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>`
- **إعداد الجدول وقيد `CHECK`:**
  - `builder.ToTable("StockMovements", tableBuilder => { ... })`
  - `CK_StockMovements_UnitCost_NonNegative`: `CAST("UnitCost" AS REAL) >= 0`

> **تنبيه مهم حول `Quantity`:**  
> **ممنوع** وضع قيد `CHECK >= 0` على عمود `Quantity` في جدول `StockMovements` لأن كمية الحركة **موقّعة**: موجبة (`+`) للاستلام، سالبة (`-`) للصرف، وفرق الجرد (`counted - system`) للتسوية.

- **المفتاح الأساسي:** `builder.HasKey(sm => sm.Id);`
- **الخصائص والقيود:**

| الخاصية | الإعداد في Fluent API | الغرض / القاعدة |
| :--- | :--- | :--- |
| `Type` | `.IsRequired().HasConversion<string>().HasMaxLength(20)` | تخزين نوع الحركة كنص مقروء (`"Receive"`, `"Issue"`, `"Adjust"`) في قاعدة البيانات |
| `Quantity` | `.IsRequired().HasPrecision(18, 3)` | كمية موقّعة حتى **3 منازل عشرية** (تقبل الموجب والسالب) |
| `UnitCost` | `.IsRequired().HasPrecision(18, 4)` | تكلفة الوحدة حتى **4 منازل عشرية** |
| `Reference` | `.HasMaxLength(100)` | مرجع الفاتورة أو إذن الصرف (اختياري) |
| `Reason` | `.HasMaxLength(250)` | سبب التسوية (اختياري في قاعدة البيانات وإلزامي في الخدمة عند `Adjust`) |
| `CreatedAt` | `.IsRequired()` | تاريخ ووقت تسجيل الحركة بتوقيت `UTC` |

- **العلاقة مع `Product`:**
  ```csharp
  builder.HasOne(sm => sm.Product)
      .WithMany(p => p.Movements)
      .HasForeignKey(sm => sm.ProductId)
      .OnDelete(DeleteBehavior.Restrict);
  ```
  - **الغرض:** منع حذف أي منتج يمتلك حركات مسجّلة على مستوى قاعدة البيانات أيضاً، مساندةً لقاعدة **`409 Conflict`** في طبقة الخدمة.

- **الفهرس المركّب (Composite Index):**
  ```csharp
  builder.HasIndex(sm => new { sm.ProductId, sm.CreatedAt, sm.Id });
  ```
  - **الغرض:** تسريع استعلام سجل حركات المنتج `GET /api/products/{id}/movements` المرتّب من الأحدث للأقدم دون مسح الجدول كاملاً (يدعم المسح العكسي في فهرس SQLite B-Tree بكفاءة عالية).

---

## 4. شروط الدقة والنظافة والتعليقات

1. تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) تشرح كل كلاس ودالة وقيد `CHECK` وفهرس ودقة عشرية وسبب اختيارها.
2. **ممنوع تماماً وضع أي تعليقات على أسطر `using`**.
3. استخدام صيغة `ToTable(name, tableBuilder => ...)` القياسية لتفادي أي تحذيرات تقادم، وضمان بناء نظيف بنتيجة `0 Warning(s)` و `0 Error(s)`.
4. عدم إضافة أي حزم NuGet وعدم تعديل أي ملف في `Domain` أو `Application` أو `API` أو ملفات `.csproj`.

---

## 5. معايير التحقق والتسليم بعد الموافقة والتنفيذ

1. تشغيل `dotnet build MiniStock.sln` من داخل `api/` والتأكد من النتيجة: **`0 Warning(s)`** و **`0 Error(s)`**.
2. عرض محتوى الملفات الثلاثة كاملة (`AppDbContext.cs`, `ProductConfiguration.cs`, `StockMovementConfiguration.cs`) للمراجعة.
3. تحديث `Specket.md` لنقل المهمة `1.3` إلى `مكتملة (Completed)`، وتحديث `docs/tasks/task-1.3.md` إلى `مكتملة (Completed)` مع قسم نتائج التنفيذ، ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء `DependencyInjection.cs` أو تعديل `appsettings.json` أو `Program.cs` (المهمة `1.4`).
- ممنوع توليد Migrations أو تشغيل أي أمر `dotnet ef` أو إنشاء ملف `ministock.db` (المهمتان `1.5` و `1.6`).
- ممنوع إنشاء `DbInitializer.cs` (المهمة `1.6`).
- ممنوع تعديل أي ملف في `Domain` أو `Application` أو `API` أو ملفات `.csproj`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `1.4`.

---

## 7. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **الملفات المنشأة (ثلاثة ملفات فقط داخل `api/MiniStock.Infrastructure/Persistence/`):**
  1. `api/MiniStock.Infrastructure/Persistence/AppDbContext.cs` (`Products`, `StockMovements`, `ApplyConfigurationsFromAssembly`).
  2. `api/MiniStock.Infrastructure/Persistence/Configurations/ProductConfiguration.cs` (3 قيود `CHECK` بصيغة `CAST(... AS REAL) >= 0`، فهرس فريد لـ `Code`، دقة `(18,3)` و `(18,4)`، و `Version` كـ `IsConcurrencyToken()` بدون `HasDefaultValue(1)`).
  3. `api/MiniStock.Infrastructure/Persistence/Configurations/StockMovementConfiguration.cs` (قيد `CHECK` على `UnitCost` فقط دون `Quantity` الموقّعة، تحويل `Type` إلى نص مقروء، علاقة `DeleteBehavior.Restrict`، وفهرس مركّب `{ ProductId, CreatedAt, Id }`).
- **التحقق من شروط الجودة:**
  - تعليقات عربية مفصلة (XML comments وتعليقات توضيحية)، و**صفر تعليقات على أسطر `using`**.
  - لم تُضَف أي حزم NuGet ولم يُعدَّل أي ملف في `Domain` أو `Application` أو `API` أو `.csproj`.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **حدود المهمة:** لم يتم إنشاء `DependencyInjection.cs` أو `DbInitializer.cs` أو `Migrations`، ولم يتم تعديل `Program.cs` أو `appsettings.json` أو عمل `git init`/`git commit`.
