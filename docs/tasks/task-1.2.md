# خطة المهمة 1.2: بناء الكيانات والـ Enum داخل `MiniStock.Domain`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `1.2` من المرحلة الأولى (`2/6`) — بناء `MovementType` و `Product` و `StockMovement` |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

بناء نموذج النطاق الأساسي (**Domain Model**) داخل طبقة `MiniStock.Domain` بكود C# صافي `100%`، خالٍ تماماً من أي حزم NuGet أو Data Annotations أو إشارات لـ EF Core، مع الالتزام الكامل بنوع `decimal` لكل الكميات والتكاليف، وتهيئة الخصائص غير القابلة للقيمة الفارغة توافقاً مع `<Nullable>enable</Nullable>` لتجنب أي تحذيرات `CS8618`.

---

## 3. الملفات الثلاثة المطلوب إنشاؤها (بعد موافقتك فقط)

### الملف 1: `api/MiniStock.Domain/Enums/MovementType.cs`
- **النطاق (`namespace`):** `MiniStock.Domain.Enums`
- **النوع:** `public enum MovementType`
- لا يحتاج أي أسطر `using`.
- **القيم الثلاث الرسمية:**

| القيمة | الرقم الصريح | الوصف والقاعدة |
| :--- | :---: | :--- |
| `Receive` | `1` | استلام مشتريات — يزيد كمية المخزون (`+`) ويُحدّث متوسط التكلفة المرجّح (`AverageCost`) |
| `Issue` | `2` | صرف للمطبخ — ينقص كمية المخزون (`-`) بمتوسط التكلفة الحالي دون تغييره |
| `Adjust` | `3` | جرد / تسوية مخزنية — يضبط الكمية بالفرق (`counted - system`) عن المخزون الفعلي دون تغيير المتوسط |

> **سبب الترقيم الصريح بدءاً من `1`:** تجنب القيمة الافتراضية غير المعرّفة `0` التي قد تنشأ عن عدم تهيئة خاصية من نوع `enum`، ولضمان ثبات القيم المخزنة في قاعدة البيانات مستقبلاً عند إضافة أي أنواع جديدة.

---

### الملف 2: `api/MiniStock.Domain/Entities/Product.cs`
- **النطاق (`namespace`):** `MiniStock.Domain.Entities`
- **النوع:** `public class Product`
- لا يحتاج أي أسطر `using` (بالاعتماد على `<ImplicitUsings>enable</ImplicitUsings>`).
- **الخصائص المطلوبة:**

| الخاصية | النوع والقيمة الافتراضية | الدور والقاعدة |
| :--- | :--- | :--- |
| `Id` | `public int Id { get; set; }` | المعرّف الأساسي للمنتج |
| `Code` | `public string Code { get; set; } = string.Empty;` | كود المنتج الفريد (مثل `FLR-001`) — يُفرض تفرده في Fluent API بالمهمة `1.3` |
| `Name` | `public string Name { get; set; } = string.Empty;` | اسم المنتج / الخامة |
| `Unit` | `public string Unit { get; set; } = string.Empty;` | وحدة القياس (مثل `kg`, `L`, `piece`) |
| `ReorderLevel` | `public decimal ReorderLevel { get; set; } = 0m;` | حد إعادة الطلب — حتى **3 منازل عشرية** |
| `QuantityOnHand` | `public decimal QuantityOnHand { get; set; } = 0m;` | الكمية المتاحة حالياً — تبدأ بـ `0`، حتى **3 منازل عشرية**، ولا تصبح سالبة أبداً |
| `AverageCost` | `public decimal AverageCost { get; set; } = 0m;` | متوسط التكلفة المرجّح الحالي — يبدأ بـ `0`، حتى **4 منازل عشرية** |
| `Version` | `public int Version { get; set; } = 1;` | رمز التزامن (**Optimistic Concurrency Token**) لقاعدة SQLite — يُزاد يدوياً مع كل تعديل كمية بدلاً من `byte[] RowVersion` الذي لا تحدّثه SQLite تلقائياً |
| `Movements` | `public ICollection<StockMovement> Movements { get; set; } = new List<StockMovement>();` | علاقة واحد إلى متعدد مع سجل حركات المخزون |

---

### الملف 3: `api/MiniStock.Domain/Entities/StockMovement.cs`
- **النطاق (`namespace`):** `MiniStock.Domain.Entities`
- **سطر `using` المطلوب:** `using MiniStock.Domain.Enums;` (**بدون أي تعليق على سطر `using`**).
- **النوع:** `public class StockMovement`
- **الخصائص المطلوبة:**

| الخاصية | النوع والقيمة الافتراضية | الدور والقاعدة |
| :--- | :--- | :--- |
| `Id` | `public int Id { get; set; }` | المعرّف الأساسي للحركة |
| `ProductId` | `public int ProductId { get; set; }` | المفتاح الأجنبي المرتبط بالمنتج |
| `Type` | `public MovementType Type { get; set; }` | نوع الحركة (`Receive` / `Issue` / `Adjust`) |
| `Quantity` | `public decimal Quantity { get; set; }` | كمية موقّعة حتى **3 منازل عشرية**: موجبة (`+`) للاستلام، سالبة (`-`) للصرف، و `counted - system` للتسوية |
| `UnitCost` | `public decimal UnitCost { get; set; }` | تكلفة الوحدة حتى **4 منازل عشرية**: سعر الشراء في `Receive`، ومتوسط التكلفة الحالي في `Issue` و `Adjust` |
| `Reference` | `public string? Reference { get; set; }` | مرجع الفاتورة أو إذن الصرف (اختياري) |
| `Reason` | `public string? Reason { get; set; }` | سبب التسوية (اختياري في الكيان، وإلزامي في طبقة الخدمة عند `Adjust`) |
| `CreatedAt` | `public DateTime CreatedAt { get; set; }` | تاريخ ووقت تسجيل الحركة بتوقيت `UTC` |
| `Product` | `public Product Product { get; set; } = null!;` | خاصية التنقل إلى المنتج المرتبط |

---

## 4. شروط الدقة والنظافة والتعليقات

1. جميع الكميات والتكاليف من نوع **`decimal`** حصراً (ممنوع استخدام `double` أو `float` أبداً).
2. تهيئة خصائص `string` غير القابلة للقيمة الفارغة بـ `string.Empty`، والمجموعة `Movements` بـ `new List<StockMovement>()`، وخاصية التنقل `Product` بـ `null!` توافقاً مع `<Nullable>enable</Nullable>` لمنع تحذيرات `CS8618`.
3. بقاء `MiniStock.Domain` كود **C# صافي 100%**: صفر حزم NuGet، صفر Data Annotations، صفر إشارات لـ EF Core.
4. تعليقات عربية واضحة ومفصلة (XML documentation comments `/// <summary>` وتعليقات توضيحية عند الحاجة) تشرح كل ملف و`Enum` وكلاس وقيمة وخاصية والغرض منها وقواعدها، **وممنوع تماماً وضع أي تعليقات على أسطر `using`**.
5. الاستفادة من `<ImplicitUsings>enable</ImplicitUsings>` لعدم إضافة أسطر `using` زائدة، والالتزام بأن سطر `using MiniStock.Domain.Enums;` في `StockMovement.cs` سيكون بدون أي تعليق.

---

## 5. معايير التحقق والتسليم بعد الموافقة والتنفيذ

1. تشغيل `dotnet build MiniStock.sln` من داخل `api/` والتأكد من النتيجة: **`0 Warning(s)`** و **`0 Error(s)`**.
2. عرض محتوى الملفات الثلاثة كاملة (`MovementType.cs`, `Product.cs`, `StockMovement.cs`) للمراجعة.
3. تحديث `Specket.md` لنقل المهمة `1.2` إلى `مكتملة (Completed)`، وتحديث `docs/tasks/task-1.2.md` إلى `مكتملة (Completed)` مع قسم نتائج التنفيذ، ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء `AppDbContext` أو ملفات Fluent API Configurations أو `Migrations` أو `DbInitializer` (المهام `1.3` إلى `1.6`).
- ممنوع إنشاء معادلات حساب التكلفة `StockCostingCalculator` أو `CostingRules` الآن (المرحلة الثانية).
- ممنوع تعديل أي ملف في `Application` أو `Infrastructure` أو `API` أو ملفات `.csproj`.
- ممنوع عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `1.3`.

---

## 7. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **الملفات المنشأة (ثلاثة ملفات فقط داخل `api/MiniStock.Domain/`):**
  1. `api/MiniStock.Domain/Enums/MovementType.cs` (`Receive = 1`, `Issue = 2`, `Adjust = 3`).
  2. `api/MiniStock.Domain/Entities/Product.cs` (كامل الخصائص مع `decimal` و `int Version = 1` وتهيئة آمنة لـ Nullable).
  3. `api/MiniStock.Domain/Entities/StockMovement.cs` (كامل الخصائص مع `Quantity` موقّعة و `UnitCost` و `CreatedAt` بتوقيت UTC وتهيئة `Product = null!`).
- **التحقق من شروط الجودة:**
  - كود C# صافي `100%` (صفر حزم NuGet، صفر Data Annotations، صفر إشارات لـ EF Core).
  - جميع الكميات والتكاليف من نوع `decimal` حصراً.
  - تعليقات عربية مفصلة لكل `enum` وكلاس وقيمة وخاصية، و**صفر تعليقات على أسطر `using`**.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **حدود المهمة:** لم يتم إنشاء `AppDbContext` أو Configurations أو `Migrations` أو `DbInitializer`، ولم يتم تعديل أي مشروع آخر أو `.csproj` أو عمل `git init`/`git commit`.
