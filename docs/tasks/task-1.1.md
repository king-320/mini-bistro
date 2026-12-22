# خطة المهمة 1.1 (مدمجة: 1.1 + 1.2 + 1.3)

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | 1.1 (مدمجة: 1.1 + 1.2 + 1.3 من المرحلة الأولى — لتصبح المرحلة الأولى **6 مهام** إجمالاً: `1.1` إلى `1.6`) |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع الرسمي** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

تأسيس البنية التنظيمية الكاملة لمشروع **MiniStock** وتوثيق جميع القواعد والمواصفات والافتراضات في ملف المرجع الحاكم `Specket.md`، ثم إنشاء الحل `MiniStock.sln` وأربعة مشاريع وفق **Clean Architecture** داخل المجلد الرسمي `api/`، وربط مراجع المشاريع باتجاه الاعتماديات للداخل فقط، وتثبيت حزمتي EF Core + SQLite بإصدار متطابق (`11.0.1`)، والتحقق النهائي من نظافة الحل ونجاح البناء بنتيجة `0 Warning(s)` و `0 Error(s)`.

---

## 3. نتائج فحص البيئة المسبق (قراءة فقط)

تم تنفيذ فحص قراءة فقط لأدوات البيئة والمسار الهدف قبل إعداد هذه الخطة، وجاءت النتائج الفعلية المؤكدة كما يلي:

| الأداة / الفحص | النتيجة الفعلية | الملاحظة |
| :--- | :--- | :--- |
| `.NET SDK` | `11.0.101` | متوفر (`net11.0`) — يحقق شرط `.NET 8+` |
| `dotnet ef` | `11.0.1` | Entity Framework Core .NET Command-line Tools جاهزة |
| `Node.js` | `v24.19.0` | فحص استباقي فقط للتأكد من جاهزية بيئة Angular في المرحلة الخامسة |
| `npm` | `11.17.0` | متوفر لمرحلة Angular الخامسة |
| `dotnet new sln` | الخيار الافتراضي في .NET 11 هو `slnx` | تم التحقق أن الخيار `-f, --format sln` **مدعوم** ويولّد `MiniStock.sln` القياسي |
| `dotnet new webapi` | يدعم `--use-controllers` ويستهدف `net11.0` افتراضياً | يتضمن قالب .NET 11 حزمة `Microsoft.AspNetCore.OpenApi` تلقائياً |
| حزم EF Core المتوافقة | `11.0.1` | أحدث إصدار مستقر مطابق تماماً لـ `net11.0` و `dotnet ef 11.0.1` لكل من `Microsoft.EntityFrameworkCore.Sqlite` و `Microsoft.EntityFrameworkCore.Design` |
| حالة المسار الهدف | غير موجود مسبقاً | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` مشروع جديد ومستقل بالكامل (سيُنشأ فقط مجلد `docs/tasks/` الآن لحفظ هذه الخطة) |

---

## 4. خطة التنفيذ التفصيلية (تُنفَّذ فقط بعد موافقتك)

### أولاً: البنية التنظيمية وملف المرجع الحاكم `Specket.md` (سابقاً 1.1)

1. توثيق نتائج فحص أدوات البيئة (`dotnet`, `dotnet ef`, `node`, `npm`).
2. إنشاء المجلدات التالية داخل `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock`:
   - `api/` — الاسم الرسمي المطلوب في التسليم للواجهة الخلفية (بدلاً من `backend/`).
   - `web/` — فارغ حالياً، وسيُبنى داخله تطبيق Angular في المرحلة الخامسة.
   - `docs/tasks/` — لحفظ خطط وتقارير المهام أولاً بأول.
3. إنشاء ملف `Specket.md` في جذر المشروع ليكون المرجع الكامل والحاكم لكل قواعد `Mini_Stock_Build_Task.pdf`، ويوثق بوضوح البنود التالية:
   1. **هيكل التسليم الرسمي**: `/api` و `/web` و `README.md` في الجذر (يتضمن طريقة تشغيل الاثنين، القرارات التصميمية، الافتراضات، وما تم تخطّيه ولماذا إن وُجد).
   2. **المعمارية والتقنيات**:
      - Clean Architecture بأربعة مشاريع (`Domain`, `Application`, `Infrastructure`, `API`).
      - قاعدة البيانات: SQLite عبر EF Core `11.0.1`.
      - الخلفية: `.NET 11` (`net11.0` — يحقق شرط `.NET 8+`).
      - الواجهة الأمامية: Angular 17+ Standalone ثنائي اللغة (العربية RTL / الإنجليزية LTR) مع إبقاء أسماء حقول الـ API مطابقة تماماً لعقد المهمة.
   3. **الكيانات ودقة الأرقام**:
      - `Product`: `Id`, `Code` (فريد), `Name`, `Unit` (مثل kg, L, piece), `ReorderLevel`, `QuantityOnHand`, `AverageCost`, `Version` (`int` كـ Concurrency Token).
      - `StockMovement`: `Id`, `ProductId`, `Type` (`MovementType`: `Receive`, `Issue`, `Adjust`), `Quantity` (موقّعة: `+` للاستلام، `-` للصرف، `counted - system` للتسوية), `UnitCost`, `Reference`, `Reason`, `CreatedAt`.
      - الكميات حتى **3 منازل عشرية**.
      - جميع الأموال والتكاليف من نوع `decimal` (ممنوع استخدام `double` أو `float` أبداً).
   4. **نقاط النهاية العشر كاملة**:
      - `GET /api/products?search=&lowStockOnly=&page=1&pageSize=10` → `{ items, totalCount, page, pageSize }` (بحث بالاسم أو الكود غير حساس لحالة الأحرف، `lowStockOnly=true` يعيد المنتجات التي فيها `QuantityOnHand <= ReorderLevel`).
      - `GET /api/products/{id}` → منتج واحد أو `404`.
      - `POST /api/products` → إنشاء منتج يبدأ بكمية `0` ومتوسط تكلفة `0`، والكود فريد (`409` عند التكرار).
      - `PUT /api/products/{id}` → تعديل `Name` و `Unit` و `ReorderLevel` فقط (ممنوع تغيير `Code` أو `QuantityOnHand` أو `AverageCost`).
      - `DELETE /api/products/{id}` → حذف المنتج أو `409` إذا كان للمنتج أي حركة.
      - `POST /api/stock/receive` → `{ reference, lines: [{ productId, quantity, unitCost }] }`.
      - `POST /api/stock/issue` → `{ reference, lines: [{ productId, quantity }] }`.
      - `POST /api/stock/adjust` → `{ productId, countedQuantity, reason }` (جرد / stocktake).
      - `GET /api/products/{id}/movements?page=&pageSize=` → سجل حركات المنتج، الأحدث أولاً.
      - `GET /api/reports/valuation` → لكل منتج: الكمية، المتوسط، القيمة + الإجمالي الكلي.
   5. **قواعد التكلفة الثماني حرفياً**:
      1. **Receive**: المتوسط الجديد = `(oldQty * oldAvg + inQty * inCost) / (oldQty + inQty)` مقرّباً إلى **4 منازل عشرية** باستخدام `MidpointRounding.AwayFromZero`؛ وإذا كان `oldQty == 0` يصبح المتوسط الجديد = `inCost` مباشرةً.
      2. **Issue**: تخرج الكمية بالمتوسط الحالي ولا يتغير المتوسط، وتُسجّل `UnitCost` للحركة بنفس المتوسط وقت الصرف؛ نقص الكمية المتاحة يعيد `409` ورسالة واضحة والمخزون لا يصبح سالباً أبداً.
      3. **وصول الكمية إلى 0**: يبقى المتوسط كما كان ولا يُستبدل إلا في عملية `Receive` التالية (القاعدة 1).
      4. **Adjust**: يضبط الكمية على `countedQuantity`، كمية الحركة = `counted - system`، المتوسط لا يتغير، السبب (`reason`) إلزامي، وإذا كان الفرق `0` يعيد `400` (لا يوجد ما يُعدَّل).
      5. **All-or-Nothing**: المستند بالكامل داخل معاملة قاعدة بيانات (`Database Transaction`)؛ فشل أي سطر يلغي المستند كله ولا يُطبَّق أي سطر.
      6. **ترتيب السطور وتكرار المنتج**: تُعالج السطور بالترتيب، ويجوز تكرار نفس المنتج أكثر من مرة في نفس المستند، وفي الصرف يجب ألا يتجاوز مجموع كل سطور المنتج الكمية المتاحة.
      7. **Valuation**: قيمة المنتج = `QuantityOnHand * AverageCost` مقرّباً إلى **منزلتين عشريتين** (`MidpointRounding.AwayFromZero`)، والإجمالي الكلي = مجموع القيم المقرّبة للمنتجات.
      8. **Concurrency**: منع مستخدمَين يصرفان نفس المنتج في وقت واحد من جعله سالباً — باستخدام `int Version` كـ Concurrency Token + معاملة `BEGIN IMMEDIATE` / Retry + `Default Timeout=5` + وضع `WAL` + قيد `CHECK (CAST(... AS REAL) >= 0)` على مستوى قاعدة البيانات، مع شرح الاختيار في `README.md`.
   6. **قواعد التحقق (Validation — جميعها `400` برسالة واضحة)**:
      - قائمة سطور فارغة.
      - كمية `<= 0`.
      - تكلفة وحدة `<= 0` في الاستلام (`Receive`).
      - منتج غير معروف (في مستندات المخزون `/api/stock/*`).
      - اسم أو كود فارغ.
      - `reorderLevel` سالب.
      - غياب `reason` في التسوية (`Adjust`).
      - `countedQuantity` سالبة أو تتجاوز 3 منازل عشرية.
   7. **قواعد المعمارية**:
      - Thin Controllers وبقاء كل منطق الأعمال داخل Services.
      - شكل خطأ موحّد (`ProblemDetails`) ومعالجة مركزية في Middleware واحد (بدون تكرار داخل كل Action).
      - استخدام `async` في كامل السلسلة، وعدم تحميل الجدول كاملاً في الذاكرة في قوائم العرض.
      - زرع 8 منتجات على الأقل (سنزرع **10 منتجات**: 8 بحركات واقعية و2 بكمية 0 بلا حركات).
   8. **الأمثلة المحلولة الـ 9 (معيار القبول الأساسي لاختبارات xUnit عبر `dotnet test`)**:
      | # | الحالة الابتدائية | الإجراء | النتيجة المتوقعة |
      | :--- | :--- | :--- | :--- |
      | 1 | Qty 0, Avg 0 | Receive 10 @ 5 | Qty 10, Avg 5.0000 |
      | 2 | Qty 10, Avg 5 | Receive 10 @ 8 | Qty 20, Avg 6.5000 |
      | 3 | Qty 20, Avg 6.5 | Issue 5 | Qty 15, Avg 6.5000, movement cost 6.5, value 97.50 |
      | 4 | Qty 15, Avg 6.5 | Issue 15 | Qty 0, Avg 6.5000 (unchanged) |
      | 5 | Qty 0, Avg 6.5 | Receive 4 @ 10 | Qty 4, Avg 10.0000 |
      | 6 | Qty 2, Avg 10 | Receive 1 @ 11 | Qty 3, Avg 10.3333 |
      | 7 | Qty 10, Avg 5 | Issue document: سطران لنفس المنتج (6 و 6) | 409, لا يُطبَّق شيء, Qty تبقى 10 |
      | 8 | Product A: Qty 10, Product B: Qty 1 | Issue document: A 4 ثم B 2 | 409 على B, و A تبقى 10 |
      | 9 | Qty 10 (system), counted 8 | Adjust | حركة -2, Qty 8, Avg لا يتغير |
   9. **متطلبات الواجهة الأمامية (Angular 17+ Standalone)**:
      - 4 شاشات:
        1. **Products**: جدول مع بحث مؤجل (debounced)، مفتاح `lowStockOnly`، ترقيم صفحات، شارة مرئية للمخزون المنخفض، إضافة/تعديل (Reactive Form مع رسائل تحقق)، حذف، ونافذة (Modal) لتنفيذ `Adjust`.
        2. **Receive / Issue**: مكوّن واحد قابل لإعادة الاستخدام بوضعين، Reactive Form مع قائمة سطور ديناميكية (`FormArray`) لإضافة/حذف السطور واختيار المنتج وإدخال الكمية (وتكلفة الوحدة عند الاستلام)، مع عرض رسائل التحقق لكل حقل ورسالة السيرفر عند `400` أو `409`.
        3. **Movements**: اختيار منتج وعرض سجل حركاته مع ترقيم صفحات وتمييز بصري واضح بين `Receive` و `Issue` و `Adjust`.
        4. **Valuation**: جدول المنتجات مع القيمة والإجمالي الكلي.
      - توقعات الجودة: HTTP فقط داخل Services (ممنوع `HttpClient` في Components)، Interfaces مطابقة لعقد الـ API، Interceptor واحد للأخطاء، حالات Loading/Error في كل صفحة، Signals أو RxJS نظيف بدون تسريب اشتراكات أو nested subscribes، مسارات Lazy-loaded، منع الإرسال المزدوج (تعطيل زر الإرسال أثناء الطلب)، ثنائية اللغة AR/EN، واختبار وحدة واحد على الأقل في Angular (Bonus).
   10. **الافتراضات الموثّقة صراحةً**:
       1. إرجاع `404` للمنتج غير الموجود في مسارات `/api/products/{id}` مقابل `400` للمنتج غير المعروف في مستندات `/api/stock/*`.
       2. رفض `countedQuantity` السالبة في `Adjust` بحالة `400`.
       3. حد الدقة: حتى 3 منازل عشرية للكميات، وحتى 4 منازل عشرية للتكاليف/المتوسطات.
       4. تسجيل `AverageCost` الحالي للمنتج كقيمة `UnitCost` في حركة `Adjust`.
       5. معالجة سطور `Receive` المتكررة لنفس المنتج بالتسلسل بحيث يبني كل سطر على الكمية والمتوسط المحدّثين من السطر السابق.
       6. منع تعديل `Code` في `PUT /api/products/{id}` (إلى جانب منع تعديل `QuantityOnHand` و `AverageCost`).
       7. تجاهل `oldAvg` تماماً عند `oldQty == 0` في `Receive` ليصبح المتوسط الجديد مساوياً `inCost`.
       8. زرع 10 منتجات عند التشغيل الأول: 8 منتجات بحركات واقعية و2 بكمية `0` وبلا حركات (لتجربة الحذف وأول استلام).
       9. اعتماد شكل الخطأ الموحّد `ProblemDetails` عبر Middleware مركزي.
       10. اختيار SQLite مع تفعيل `WAL` و `Default Timeout=5` ومعاملات `BEGIN IMMEDIATE` مع Retry، وقيد `CHECK (CAST(... AS REAL) >= 0)`، وعمود `int Version` كـ Concurrency Token.
       11. توفير نافذة Modal لعملية الجرد `Adjust` داخل شاشة Products في Angular.
       12. دعم ثنائية اللغة (العربية RTL / الإنجليزية LTR) في الواجهة الأمامية دون تغيير أسماء حقول JSON الخاصة بالـ API.
   11. **خريطة المراحل الست كاملة** (مع تحديث المرحلة الأولى لتصبح **6 مهام**: `1.1` إلى `1.6`) وسجل تتبع حالة المهمة `1.1`.

---

### ثانياً: إنشاء الحل والمشاريع الأربعة داخل `api/` (سابقاً 1.2)

تُنفَّذ الأوامر التالية من داخل `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock\api`:

1. إنشاء ملف الحل بصيغة `sln` القياسية لضمان التوافق الواسع مع كل المحررات والأدوات:
   ```powershell
   dotnet new sln -n MiniStock --format sln
   ```
   *(التحقق أن الملف الناتج هو `MiniStock.sln` فقط وليس `MiniStock.slnx`.)*
2. إنشاء أربعة مشاريع Clean Architecture:
   ```powershell
   dotnet new classlib -n MiniStock.Domain
   dotnet new classlib -n MiniStock.Application
   dotnet new classlib -n MiniStock.Infrastructure
   dotnet new webapi -n MiniStock.API --use-controllers
   ```
3. إضافة المشاريع الأربعة إلى `MiniStock.sln`:
   ```powershell
   dotnet sln MiniStock.sln add MiniStock.Domain/MiniStock.Domain.csproj MiniStock.Application/MiniStock.Application.csproj MiniStock.Infrastructure/MiniStock.Infrastructure.csproj MiniStock.API/MiniStock.API.csproj
   ```
4. حذف الملفات التجريبية المولّدة تلقائياً من القوالب:
   - `Class1.cs` من `MiniStock.Domain` و `MiniStock.Application` و `MiniStock.Infrastructure`.
   - `WeatherForecast.cs` و `Controllers/WeatherForecastController.cs` من `MiniStock.API`.
   - **`MiniStock.API.http`**: سيتم **حذفه** لإبقاء المشروع نظيفاً وخالياً من أي ملفات تجريبية مولّدة من القالب (وإن كنت تفضل إبقاءه مؤقتاً لاختبار الطلبات، يمكنني ذلك بملاحظتك عند الموافقة).

> **ملاحظة شفافة حول قالب Web API**: قالب `dotnet new webapi` في `.NET 11` يُضمّن افتراضياً حزمة `Microsoft.AspNetCore.OpenApi` داخل `MiniStock.API.csproj`. سنُبقي القالب كما وُلّد دون إضافة أي حزم NuGet أخرى غير المطلوبة صراحةً.

---

### ثالثاً: ربط مراجع المشاريع وتثبيت حزم EF Core و SQLite (سابقاً 1.3)

1. ربط مراجع المشاريع باتجاه الاعتماديات **للداخل فقط**:
   ```powershell
   dotnet add MiniStock.Application/MiniStock.Application.csproj reference MiniStock.Domain/MiniStock.Domain.csproj
   dotnet add MiniStock.Infrastructure/MiniStock.Infrastructure.csproj reference MiniStock.Application/MiniStock.Application.csproj
   dotnet add MiniStock.API/MiniStock.API.csproj reference MiniStock.Application/MiniStock.Application.csproj MiniStock.Infrastructure/MiniStock.Infrastructure.csproj
   ```
   - `MiniStock.Domain`: لا يشير لأي مشروع، و**صفر حزم NuGet**.
   - `MiniStock.Application`: يشير إلى `MiniStock.Domain` فقط، و**صفر حزم NuGet**.
   - `MiniStock.Infrastructure`: يشير إلى `MiniStock.Application` فقط (ويرى `Domain` تلقائياً عبره).
   - `MiniStock.API`: يشير إلى `MiniStock.Application` و `MiniStock.Infrastructure`.

2. تثبيت حزم NuGet بإصدار واحد متطابق ومتوافق مع `net11.0` و `dotnet ef 11.0.1`:
   ```powershell
   dotnet add MiniStock.Infrastructure/MiniStock.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Sqlite --version 11.0.1
   dotnet add MiniStock.API/MiniStock.API.csproj package Microsoft.EntityFrameworkCore.Design --version 11.0.1
   ```
   *(إذا ظهر أي تحذير توافق أو خطأ أثناء التثبيت أو الاستعادة، سأتوقف فوراً وأعرضه عليك قبل المتابعة.)*

---

## 5. معايير التحقق والتسليم بعد الموافقة والتنفيذ

1. تشغيل `dotnet build MiniStock.sln` من داخل `api/` والتأكد من النتيجة: **`0 Warning(s)`** و **`0 Error(s)`**.
2. عرض الهيكل الشجري الكامل لمجلد `MiniStock` (`api/` و `web/` و `docs/` و `Specket.md`).
3. عرض محتوى ملفات `.csproj` الأربعة كاملة للتحقق من:
   - صحة اتجاه المراجع بين المشاريع.
   - تطابق إصدار حزمتي EF Core (`11.0.1`).
   - خلو `MiniStock.Domain` و `MiniStock.Application` من أي حزم NuGet تماماً.
4. عرض ملخص إصدارات البيئة (`dotnet`, `dotnet ef`, `node`, `npm`) وتأكيد عدم وجود أي ملفات تجريبية متبقية.
5. تحديث `Specket.md` لنقل المهمة `1.1` المدمجة إلى المهام المنجزة، وتحديث حالة `docs/tasks/task-1.1.md` إلى **`مكتملة`** ثم التوقف التام.

---

## 6. حدود المهمة (ممنوع فعله الآن)

- ممنوع إنشاء الكيانات (`Product`, `StockMovement`) أو `Enums` أو `AppDbContext` أو `Configurations` أو `Migrations` أو `DbInitializer` (ستُنفّذ في المهام `1.2` إلى `1.6`).
- ممنوع تعديل `Program.cs` أو `appsettings.json` الآن (تبقى كما ولّدها القالب حتى المهمة `1.4`).
- ممنوع إنشاء مشروع الاختبارات `MiniStock.Tests` (المرحلة الرابعة) أو مشروع Angular داخل `web/` (المرحلة الخامسة).
- ممنوع كتابة `README.md` النهائي أو عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `1.2`.

---

## 7. القواعد الثابتة طوال المشروع

1. تجهيز خطة/شرح مفصل للمهمة داخل `docs/tasks/task-X.Y.md` والتوقف التام بانتظار موافقتك قبل إنشاء أي مجلدات مشروع أو ملفات كود أو تثبيت حزم أو تعديل أي ملف.
2. في جميع ملفات الكود التي سنكتبها لاحقاً: تعليقات عربية واضحة ومفصلة تشرح كل كلاس ودالة وقاعدة، و**ممنوع تماماً وضع أي تعليقات على أسطر `using` أو `import`**.
3. عدم إضافة أي حزمة NuGet إضافية غير المطلوبة صراحةً، وعدم تعديل أي شيء خارج نطاق المهمة الحالية.
4. بعد التنفيذ وتحديث `Specket.md` وملف المهمة في `docs/tasks/`: التوقف التام بدون `git commit` وبدون الانتقال للمهمة التالية تلقائياً.

---

## 8. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **الإضافات التوثيقية المعتمدة في `Specket.md`:**
  1. قسم التحقق (`Validation`): إضافة رفض `Unit` الفارغة (`400`)، تقييد `quantity` و `reorderLevel` بحد أقصى 3 منازل عشرية (إلى جانب `countedQuantity`)، و`unitCost` بحد أقصى 4 منازل عشرية، مع الإشارة المرجعية لحالات التعارض `409` (بما فيها تكرار `Code`).
  2. خريطة المرحلة الرابعة (`MiniStock.Tests`): النص صراحةً على تضمين **اختبار تزامن فعلي** (صرفَين متوازيَين لنفس المنتج) بجانب الأمثلة المحلولة `1–9`.
  3. توثيق حذف `MiniStock.API.http` لنظافة المشروع، والإبقاء على `Microsoft.AspNetCore.OpenApi` كما ولّدها القالب.
- **البنية والمشاريع المنشأة:**
  - المجلدات: `api/` و `web/` (فارغ حالياً) و `docs/tasks/`.
  - المرجع الحاكم: `Specket.md` في جذر المشروع.
  - ملف الحل: `api/MiniStock.sln` (بصيغة `--format sln` القياسية، بدون `slnx`).
  - المشاريع الأربعة المضافة إلى الحل: `MiniStock.Domain`, `MiniStock.Application`, `MiniStock.Infrastructure`, `MiniStock.API`.
- **حذف الملفات التجريبية (مؤكد):**
  - `MiniStock.Domain/Class1.cs`
  - `MiniStock.Application/Class1.cs`
  - `MiniStock.Infrastructure/Class1.cs`
  - `MiniStock.API/WeatherForecast.cs`
  - `MiniStock.API/Controllers/WeatherForecastController.cs`
  - `MiniStock.API/MiniStock.API.http`
- **المراجع والحزم (مؤكد):**
  - `MiniStock.Domain`: صفر مراجع، صفر حزم NuGet.
  - `MiniStock.Application`: يشير إلى `MiniStock.Domain` فقط، صفر حزم NuGet.
  - `MiniStock.Infrastructure`: يشير إلى `MiniStock.Application` فقط، وحزمة `Microsoft.EntityFrameworkCore.Sqlite` إصدار `11.0.1`.
  - `MiniStock.API`: يشير إلى `MiniStock.Application` و `MiniStock.Infrastructure`، وحزمة `Microsoft.EntityFrameworkCore.Design` إصدار `11.0.1`، مع الإبقاء على `Microsoft.AspNetCore.OpenApi` كما ولّدها القالب.
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **حدود المهمة:** لم يتم تعديل `Program.cs` أو `appsettings.json`، ولم يتم إنشاء كيانات أو `AppDbContext` أو `Migrations` أو `DbInitializer` أو `MiniStock.Tests` أو Angular أو `README.md` النهائي أو `git init`/`git commit`.
