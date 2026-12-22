# Specket.md — المرجع الكامل والحاكم لمشروع Mini Stock

> **مرجع المشروع الرسمي:** `C:\Users\Ahmed Khaled\Desktop\Projects Folder\Mini_Stock_Build_Task.pdf`  
> **المسار الجذري:** `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock`  
> **الهدف:** بناء نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) مطابق حرفياً لكل قاعدة ومتطلب ومثال محلول في ملف المهمة.

---

## 1. هيكل التسليم الرسمي

```text
MiniStock/
├── api/                  # الحل والمشاريع الأربعة وفق Clean Architecture (الواجهة الخلفية .NET)
├── web/                  # تطبيق Angular 22 Standalone (الواجهة الأمامية — مكتملة 4/4)
├── docs/
│   └── tasks/            # خطط وتقارير المهام التنفيذية أولاً بأول
├── Specket.md            # المرجع الحاكم للمشروع وسجل تتبع المراحل والمهام
├── .gitignore            # قواعد استبعاد مخرجات البناء و SQLite و node_modules و .hintrc
└── README.md             # التوثيق النهائي الكامل للمشروع (إنجليزي)
```

**متطلبات `README.md` النهائي في الجذر:**
- طريقة تشغيل المشروعين (`/api` و `/web`) والاختبارات (`dotnet test`).
- القرارات التصميمية (بما فيها أسلوب منع تعارض التزامن Concurrency واختيار SQLite).
- الافتراضات الموثّقة صراحةً.
- ما تم تخطّيه ولماذا (إن وُجد).

### القواعد الثابتة طوال المشروع
1. تجهيز ملف شرح/خطة مفصلة لكل مهمة داخل `docs/tasks/task-X.Y.md` والتوقف التام بانتظار موافقة المستخدم قبل إنشاء أي مجلدات أو مشاريع أو تثبيت حزم أو تعديل أي ملف.
2. في جميع ملفات الكود المكتوبة لاحقاً: تعليقات عربية واضحة ومفصلة تشرح كل كلاس ودالة وقاعدة، **وممنوع تماماً وضع أي تعليقات على أسطر `using` أو `import`**.
3. عدم إضافة أي حزمة NuGet إضافية غير المطلوبة صراحةً، وعدم تعديل أي شيء خارج نطاق المهمة الحالية.
4. بعد التنفيذ وتحديث `Specket.md` وملف المهمة في `docs/tasks/`: التوقف التام بدون `git commit` وبدون الانتقال تلقائياً للمهمة التالية.

---

## 2. المعمارية والتقنيات وبيئة التشغيل المعتمدة

### بيئة التطوير المؤكدة
| الأداة | الإصدار الفعلي | الملاحظة |
| :--- | :--- | :--- |
| `.NET SDK` | `11.0.101` | `TargetFramework`: `net11.0` (يحقق شرط `.NET 8+`) |
| `dotnet ef` | `11.0.1` | Entity Framework Core .NET CLI |
| `Node.js` | `v24.19.0` | بيئة تشغيل وبناء Angular |
| `npm` | `11.17.0` | إدارة حزم Angular |
| `Angular CLI` | `22.3.0` | مثبّت عالمياً (`--style=css`, `--standalone`, `--ssr=false`, `--file-name-style-guide=2016`) |
| ملف الحل | `MiniStock.sln` | مولّد صراحةً بخيار `--format sln` لضمان التوافق الواسع |
| منفذ HTTP (`launchSettings`) | `http://localhost:5217` | الموصى به لاحقاً لبيئة Angular لتجنب تضارب CORS مع تحويل HTTPS |
| منفذ HTTPS (`launchSettings`) | `https://localhost:7072` | متاح ضمن ملف التشغيل `https` (`https://localhost:7072;http://localhost:5217`) |

### معمارية الواجهة الخلفية (`api/`) — Clean Architecture
تتجه مراجع الاعتماديات **للداخل فقط**:

| المشروع | يشير إلى | حزم NuGet |
| :--- | :--- | :--- |
| `MiniStock.Domain` | لا يشير لأي مشروع | **صفر حزم NuGet** |
| `MiniStock.Application` | `MiniStock.Domain` فقط | **صفر حزم NuGet** |
| `MiniStock.Infrastructure` | `MiniStock.Application` فقط (ويرى `Domain` تلقائياً عبره) | `Microsoft.EntityFrameworkCore.Sqlite` (`11.0.1`) |
| `MiniStock.API` | `MiniStock.Application` و `MiniStock.Infrastructure` | `Microsoft.EntityFrameworkCore.Design` (`11.0.1`) + `Microsoft.AspNetCore.OpenApi` (مضمّنة تلقائياً من قالب `dotnet new webapi`) |

**قرارات نظافة القالب المعتمدة:**
- تم **حذف** جميع الملفات التجريبية المولّدة تلقائياً: `Class1.cs` من مشاريع `Domain` و `Application` و `Infrastructure`، و `WeatherForecast.cs` و `Controllers/WeatherForecastController.cs` من `API`، وكذلك **`MiniStock.API.http`** لإبقاء المشروع نظيفاً.
- تم **الإبقاء** على `Microsoft.AspNetCore.OpenApi` في `MiniStock.API.csproj` كما ولّدها القالب الرسمي.

### الواجهة الأمامية (`web/`)
- **Angular 17+ Standalone Components** (CSS عادي نظيف).
- **ثنائية اللغة:** العربية (`RTL`) والإنجليزية (`LTR`)، مع **إبقاء أسماء حقول JSON الخاصة بالـ API باللغة الإنجليزية مطابقة تماماً لعقد المهمة**.

---

## 3. الكيانات ودقة الأرقام

| الكيان | الحقول |
| :--- | :--- |
| `Product` | `Id`, `Code` (فريد), `Name`, `Unit` (مثل `kg`, `L`, `piece`), `ReorderLevel`, `QuantityOnHand`, `AverageCost`, `Version` (`int` كـ Concurrency Token) |
| `StockMovement` | `Id`, `ProductId`, `Type` (`MovementType`: `Receive`, `Issue`, `Adjust`), `Quantity` (موقّعة: `+` للاستلام، `-` للصرف، `counted - system` للتسوية), `UnitCost`, `Reference`, `Reason`, `CreatedAt` |

### قواعد الدقة الرقمية (إلزامية)
- **`Quantity` (`QuantityOnHand`, `ReorderLevel`, `quantity`, `countedQuantity`):** حتى **3 منازل عشرية** (مثال: `2.5 kg` أو `0.125 kg`).
- **الأموال والتكاليف (`AverageCost`, `UnitCost`, القيم المالية):** من نوع **`decimal`** حصراً (**ممنوع استخدام `double` أو `float` أبداً**).
- **التقريب المعتمد:** `MidpointRounding.AwayFromZero` — `4` منازل عشرية لمتوسط التكلفة في `Receive`، ومنزلتان عشريتان لقيمة المنتج في `Valuation`.
- **التزامن:** عمود `int Version` على `Product` كـ Concurrency Token.

---

## 4. نقاط النهاية العشر (API Endpoints)

| الطريقة | المسار | السلوك وأكواد الاستجابة |
| :--- | :--- | :--- |
| `GET` | `/api/products?search=&lowStockOnly=&page=1&pageSize=10` | قائمة مرقّمة تعيد `{ items, totalCount, page, pageSize }`. البحث في `Name` أو `Code` غير حساس لحالة الأحرف. `lowStockOnly=true` يعيد المنتجات حيث `QuantityOnHand <= ReorderLevel`. |
| `GET` | `/api/products/{id}` | منتج واحد (`200`) أو `404` إذا لم يوجد. |
| `POST` | `/api/products` | إنشاء منتج يبدأ بـ `QuantityOnHand = 0` و `AverageCost = 0`. `Code` فريد (`409` عند التكرار). |
| `PUT` | `/api/products/{id}` | تعديل `Name` و `Unit` و `ReorderLevel` فقط — **ممنوع تغيير `Code` أو `QuantityOnHand` أو `AverageCost`**. (`404` إذا لم يوجد). |
| `DELETE` | `/api/products/{id}` | حذف المنتج أو `409` إذا كان للمنتج أي حركة مسجّلة. (`404` إذا لم يوجد). |
| `POST` | `/api/stock/receive` | `{ reference, lines: [{ productId, quantity, unitCost }] }` — استلام مشتريات وحساب المتوسط المرجّح. |
| `POST` | `/api/stock/issue` | `{ reference, lines: [{ productId, quantity }] }` — صرف للمطبخ بالمتوسط الحالي (`409` عند نقص الرصيد). |
| `POST` | `/api/stock/adjust` | `{ productId, countedQuantity, reason }` — جرد فعلي وتعديل الفرق (`400` إذا الفرق `0` أو `reason` فارغ). |
| `GET` | `/api/products/{id}/movements?page=&pageSize=` | سجل حركات المنتج **الأحدث أولاً** (`404` إذا لم يوجد المنتج). |
| `GET` | `/api/reports/valuation` | لكل منتج: الكمية، المتوسط، القيمة المقرّبة لمنزلتين + الإجمالي الكلي (مجموع القيم المقرّبة). |

---

## 5. قواعد التكلفة الثماني (حرفياً كما في الملف)

1. **Receive (الاستلام):**
   - المتوسط الجديد = `(oldQty * oldAvg + inQty * inCost) / (oldQty + inQty)` مقرّباً إلى **4 منازل عشرية** باستخدام `MidpointRounding.AwayFromZero`.
   - إذا كان `oldQty == 0`، يصبح المتوسط الجديد = `inCost` مباشرةً (مع تجاهل `oldAvg`).
2. **Issue (الصرف):**
   - تخرج الكمية بالمتوسط الحالي ولا يتغير المتوسط.
   - تُسجَّل `UnitCost` للحركة بنفس المتوسط وقت الصرف.
   - إذا لم تكفِ الكمية المتاحة، يفشل الطلب بحالة **`409`** ورسالة واضحة، والمخزون لا يصبح سالباً أبداً.
3. **وصول الكمية إلى `0`:**
   - يبقى المتوسط (`AverageCost`) كما كان، ولا يُستبدَل إلا في عملية `Receive` التالية (وفق القاعدة 1).
4. **Adjust (التسوية / الجرد):**
   - يضبط الكمية على `countedQuantity`.
   - كمية الحركة الموقّعة = `counted - system`.
   - المتوسط (`AverageCost`) لا يتغير.
   - السبب (`reason`) إلزامي.
   - إذا كان الفرق `0`، يعيد **`400`** (لا يوجد ما يُعدَّل).
5. **All-or-Nothing (المستند الكامل):**
   - المستند بالكامل داخل معاملة قاعدة بيانات (`Database Transaction`).
   - فشل أي سطر في `receive` أو `issue` يلغي المستند كله ولا يُطبَّق أي سطر.
6. **معالجة السطور بالترتيب وتكرار المنتج:**
   - تُعالج السطور بالترتيب المرسَل، ويجوز تكرار نفس المنتج أكثر من مرة في نفس المستند.
   - في `Issue`، يجب ألا يتجاوز مجموع كل سطور المنتج الكمية المتاحة.
7. **Valuation (تقييم المخزون):**
   - قيمة المنتج = `QuantityOnHand * AverageCost` مقرّباً إلى **منزلتين عشريتين** باستخدام `MidpointRounding.AwayFromZero`.
   - الإجمالي الكلي = مجموع القيم **المقرّبة** للمنتجات.
8. **Concurrency (التزامن):**
   - منع مستخدمَين يصرفان نفس المنتج في وقت واحد من جعل المخزون سالباً.
   - النهج المعتمد: `int Version` كـ Concurrency Token + معاملة قاعدة بيانات **`BEGIN IMMEDIATE`** مع إعادة المحاولة (**Retry**) + `Default Timeout=5` + وضع **`WAL`** في SQLite + قيد قاعدة بيانات **`CHECK (CAST(QuantityOnHand AS REAL) >= 0)`** (وكذلك لقيم `ReorderLevel` و `AverageCost` غير السالبة)، مع توثيق وشرح هذا الاختيار في `README.md`.

---

## 6. قواعد التحقق (Validation) والتعارض (Conflict)

### قواعد التحقق — تعيد جميعها `400 Bad Request` برسالة واضحة
- قائمة سطور (`lines`) فارغة أو غير موجودة.
- كمية (`quantity`) `<= 0` أو تتجاوز **3 منازل عشرية**.
- تكلفة وحدة (`unitCost`) `<= 0` في الاستلام أو تتجاوز **4 منازل عشرية**.
- منتج غير معروف (في مستندات المخزون `/api/stock/*`).
- **`Name`** فارغ، أو **`Code`** فارغ، أو **`Unit`** فارغة.
- **`reorderLevel`** سالب أو يتجاوز **3 منازل عشرية**.
- غياب **`reason`** في التسوية (`Adjust`).
- **`countedQuantity`** سالبة أو تتجاوز **3 منازل عشرية**.
- فرق الجرد يساوي `0` (`countedQuantity == QuantityOnHand`) في التسوية (`Adjust`).

### مرجع حالات التعارض (`409 Conflict`)
- تكرار **`Code`** عند إنشاء منتج جديد (`POST /api/products`).
- محاولة حذف منتج يمتلك أي حركة مسجّلة (`DELETE /api/products/{id}`).
- عدم كفاية الكمية المتاحة عند الصرف (`POST /api/stock/issue`) — سواء لسطر واحد أو لمجموع سطور لنفس المنتج أو نتيجة تعارض تزامن مستنفد لمحاولات Retry.

---

## 7. قواعد المعمارية

- **Thin Controllers:** تبقى الـ Controllers خفيفة ومسؤولة عن استقبال الطلب وإرجاع الاستجابة فقط؛ كل منطق الأعمال داخل طبقات Services.
- **شكل خطأ موحّد:** استخدام `ProblemDetails` بمعالجة مركزية في Middleware واحد (ممنوع تكرار `try/catch` أو تنسيق الأخطاء داخل كل Action).
- **`async` في كامل السلسلة:** استخدام `async/await` من الـ Controller حتى قاعدة البيانات، وعدم تحميل الجدول كاملاً في الذاكرة في نقاط نهاية القوائم.
- **البيانات الأولية (Seed):** زرع 8 منتجات على الأقل عند التشغيل الأول — سنزرع **10 منتجات** (8 منتجات بحركات واقعية + 2 بكمية `0` وبلا حركات).

---

## 8. الأمثلة المحلولة الـ 9 (معيار القبول الإلزامي لاختبارات `dotnet test`)

| # | الحالة الابتدائية | الإجراء | النتيجة المتوقعة |
| :--- | :--- | :--- | :--- |
| 1 | Qty `0`, Avg `0` | Receive `10` @ `5` | Qty `10`, Avg `5.0000` |
| 2 | Qty `10`, Avg `5` | Receive `10` @ `8` | Qty `20`, Avg `6.5000` |
| 3 | Qty `20`, Avg `6.5` | Issue `5` | Qty `15`, Avg `6.5000`, movement cost `6.5`, value `97.50` |
| 4 | Qty `15`, Avg `6.5` | Issue `15` | Qty `0`, Avg `6.5000` (unchanged) |
| 5 | Qty `0`, Avg `6.5` | Receive `4` @ `10` | Qty `4`, Avg `10.0000` |
| 6 | Qty `2`, Avg `10` | Receive `1` @ `11` | Qty `3`, Avg `10.3333` |
| 7 | Qty `10`, Avg `5` | Issue document بسطرَين لنفس المنتج: `6` و `6` | `409`, لا يُطبَّق شيء, Qty تبقى `10` |
| 8 | Product A: Qty `10`, Product B: Qty `1` | Issue document: A `4` ثم B `2` | `409` على B, و A تبقى `10` |
| 9 | Qty `10` (system), counted `8` | Adjust | حركة `-2`, Qty `8`, Avg لا يتغير |

---

## 9. متطلبات الواجهة الأمامية (Angular 17+ Standalone)

### الشاشات الأربع
1. **Products:** جدول مع بحث مؤجل (**debounced**)، مفتاح **`lowStockOnly`**، ترقيم صفحات، شارة مرئية للمخزون المنخفض، إضافة/تعديل (Reactive Form مع رسائل تحقق)، حذف، ونافذة (**Modal**) لتنفيذ الجرد `Adjust`.
2. **Receive / Issue:** مكوّن واحد قابل لإعادة الاستخدام بوضعين، Reactive Form مع قائمة سطور ديناميكية (`FormArray`): إضافة وحذف السطور، اختيار المنتج، إدخال الكمية (وتكلفة الوحدة عند الاستلام)، رسائل التحقق لكل حقل، وعرض رسالة السيرفر عند `400` أو `409`.
3. **Movements:** اختيار منتج، عرض سجل الحركات مع ترقيم الصفحات (الأحدث أولاً)، وتمييز بصري واضح بين `Receive` و `Issue` و `Adjust`.
4. **Valuation:** جدول المنتجات مع الكمية والمتوسط والقيمة، بالإضافة إلى الإجمالي الكلي.

### معايير الجودة المطلوبة في الواجهة الأمامية
- جميع استدعاءات HTTP داخل **Services** فقط (ممنوع استخدام `HttpClient` داخل Components).
- **Interfaces** مكتوبة بأنواع مطابقة تماماً لعقد الـ API.
- **HTTP Interceptor واحد** لتحويل أخطاء الـ API إلى رسائل واضحة للواجهة (دون تكرار تحليل الأخطاء في كل مكوّن).
- حالات **Loading** و **Error** في كل صفحة.
- إدارة حالة نظيفة باستخدام **Signals** أو **RxJS** بدون تسريب اشتراكات (**No subscription leaks**) وبدون **nested subscribes**.
- توجيه باستخدام **lazy-loaded routes**.
- منع الإرسال المزدوج (**Double Submit**): تعطيل زر الإرسال أثناء تنفيذ الطلب.
- ثنائية اللغة **AR (RTL) / EN (LTR)** مع الحفاظ على أسماء حقول الـ API الإنجليزية كما هي.
- **Bonus:** اختبار وحدة واحد على الأقل في Angular (مثل البحث المؤجل debounced أو إحدى الخدمات).

---

## 10. الافتراضات الموثّقة صراحةً

1. **404 مقابل 400 للمنتج غير الموجود:** تُعيد مسارات `/api/products/{id}` و `/api/products/{id}/movements` الحالة `404`، بينما تُعيد مستندات المخزون `/api/stock/*` الحالة `400` عند الإشارة إلى منتج غير معروف (التزاماً بقسم Validation في ملف المهمة).
2. **الكمية المجردة السالبة:** تُرفض `countedQuantity` السالبة في `Adjust` بحالة `400` لأن المخزون الفعلي لا يكون سالباً.
3. **حدود المنازل العشرية:** حد أقصى **3 منازل عشرية** للكميات (`quantity`, `reorderLevel`, `countedQuantity`)، و**4 منازل عشرية** للتكاليف/المتوسطات (`unitCost`, `AverageCost`).
4. **تكلفة حركة الجرد (`Adjust`):** تُسجَّل قيمة `AverageCost` الحالية للمنتج في حقل `UnitCost` الخاص بحركة `Adjust` للحفاظ على السجل المالي.
5. **تسلسل سطور الاستلام المتكررة:** إذا تكرر نفس المنتج في أكثر من سطر داخل مستند `Receive` واحد، تُعالج السطور بالتسلسل بحيث يُحسب متوسط كل سطر على الحالة المحدّثة من السطر الذي يسبقه.
6. **ثبات كود المنتج (`Code`):** لا يُعدَّل `Code` عبر `PUT /api/products/{id}` (إلى جانب عدم تعديل `QuantityOnHand` و `AverageCost`).
7. **تجاهل المتوسط القديم عند الرصيد الصفري:** عندما تكون `oldQty == 0` في عملية `Receive`، يُتجاهَل `oldAvg` تماماً ويصبح المتوسط الجديد مساوياً `inCost`.
8. **البيانات الأولية (Seed):** زرع **10 منتجات** عند التشغيل الأول — **8 منتجات بحركات واقعية** و**2 بكمية `0` وبلا حركات** (لتسهيل اختبار الحذف المسموح وأول عملية استلام).
9. **شكل الخطأ الموحّد:** اعتماد **`ProblemDetails`** قياسي عبر Middleware مركزي واحد في `MiniStock.API`.
10. **إعدادات SQLite والتزامن:** اختيار SQLite مع تفعيل وضع `WAL` و `Default Timeout=5` ومعاملات `BEGIN IMMEDIATE` مع آلية Retry، وعمود `int Version` كـ Concurrency Token، وقيد `CHECK (CAST(... AS REAL) >= 0)` لضمان عدم تخزين كميات أو قيم سالبة حتى خارج التطبيق.
11. **واجهة الجرد (`Adjust`):** إتاحة عملية الجرد الفعلي عبر **نافذة منبثقة (Modal)** داخل شاشة `Products` في Angular.
12. **ثنائية اللغة:** دعم العربية (`RTL`) والإنجليزية (`LTR`) بالكامل في الواجهة الأمامية دون تعديل أسماء حقول JSON الخاصة بعقد الـ API.
13. **تطبيع معاملات الترقيم (Pagination Normalization):** بدلاً من رفض القيم غير الصالحة بـ `400`، تُطبَّع معاملات `page` و `pageSize` في القوائم المرقّمة عبر `PaginationDefaults.Normalize` (`page < 1` → `1`، `pageSize < 1` → `10`، `pageSize > 100` → `100`) لحماية الذاكرة وضمان تجربة استخدام متماسكة (يُنقل هذا الافتراض أيضاً إلى `README.md` النهائي).
14. **تحسينات عقود الـ DTOs وسلامة الجرد:**
    - إضافة خاصية **`IsLowStock`** المشتقّة (`QuantityOnHand <= ReorderLevel`) داخل `ProductDto` لتوحيد منطق شارة المخزون المنخفض مع فلتر `lowStockOnly` بين الخادم والواجهة.
    - اعتماد هيكلة واضحة لردود `/api/stock/*`: `StockDocumentResultDto` لعمليات `Receive` و `Issue`، و `StockAdjustResultDto` لعملية `Adjust` (لتحديث الواجهة مباشرةً بعد العملية).
    - تعريف `AdjustStockRequest.CountedQuantity` بنوع **`decimal?`** (قابل للـ null) حتى لا يتحوّل غياب الحقل في JSON بصمت إلى `0m` ويُصفّر رصيد المنتج بالخطأ، بل يُكتشف الغياب ويُرفض عبر `ValidationErrorCollector`.
15. **سياسة حساسية الأحرف لـ `Code` وآليات SQLite المعتمدة:**
    - يفحص `ProductRepository.ExistsByCodeAsync` عدم تكرار `Code` بعد `Trim()` وبشكل **غير حساس لحالة الأحرف** (`ToUpper()`)، بينما يعتمد الفهرس الفريد `IX_Products_Code` في SQLite افتراضياً على `BINARY` (حساس لحالة الأحرف) كطبقة حماية ثانية على مستوى قاعدة البيانات — تُراجع سياسة تطبيع `Code` (مثل `Trim()` أو `ToUpperInvariant()` عند الإنشاء) ضمن `ProductService` في المرحلة الثالثة.
    - يعتمد فلتر `LowStockOnly` في `ProductRepository.GetPagedAsync` على مقارنة LINQ الصافية التي يترجمها EF Core 11 SQLite تلقائياً عبر الدالة المدمجة **`ef_compare`** لمقارنة `decimal` بدقة كاملة (بينما تبقى قيود `CHECK` بصيغة `CAST(... AS REAL) >= 0` للعمل حتى خارج EF Core).
    - تنفّذ `EfUnitOfWork.ExecuteInTransactionAsync` معاملات SQLite بصيغة **`BEGIN IMMEDIATE`** عبر `SqliteConnection.BeginTransaction(deferred: false)` لمنع تعارض الترقية من قراءة إلى كتابة عند التزامن.
16. **القرارات المعتمدة في خدمات طبقة التطبيق (المهمة 3.1):**
    - **المنتج غير المعروف في `/api/stock/*` (القرار 1 — الخيار أ):** يرمي `StockService` استثناء `AppValidationException` (تُجمع كل معرّفات السطور المفقودة في `ReceiveAsync`/`IssueAsync` معاً، ويُرمى على `productId` في `AdjustAsync`) ليُعاد `400 Bad Request` مطابقةً لـ PDF والافتراض رقم `1`، بينما تبقى `NotFoundException` (`404`) لمسارات `/api/products/{id}` و `/api/products/{id}/movements` في `ProductService`.
    - **تطبيع `Product.Code` (القرار 2 — الخيار أ):** يُطبّع الكود عبر `Trim().ToUpperInvariant()` عند الإنشاء في `ProductService.CreateAsync` لضمان تطابق فحص التكرار مع فهرس SQLite (`BINARY`) حتى تحت السباق المتزامن.
    - **زيادة `Version` عند `PUT /api/products/{id}` (القرار 3 — الخيار أ):** تُزاد `product.Version++` أيضاً في `ProductService.UpdateAsync` لحماية تعديل البيانات من Lost Update عبر `IsConcurrencyToken()`.
17. **تهيئة طبقة `MiniStock.API` (المهمة 3.2):**
    - **تسجيل خدمات التطبيق (القرار 1 — الخيار أ):** تُسجَّل `IProductService`, `IStockService`, `IValuationService` بنطاق `Scoped` عبر `api/MiniStock.API/Extensions/ApplicationServiceExtensions.cs` لإبقاء `MiniStock.Application` بصفر حزم NuGet.
    - **شكل الخطأ الموحّد (`ProblemDetails` — `application/problem+json`):** عبر `ExceptionHandlingMiddleware` (`AppValidationException` → `400` + `errors`، `ZeroAdjustmentException` → `400` + `errors.countedQuantity`، `NotFoundException` → `404`، `InsufficientStockException` / `ConflictException` → `409`، إلغاء العميل → `499`، خطأ غير متوقع → `500` آمن بدون تفاصيل داخلية) بالإضافة إلى `ApiBehaviorOptions.InvalidModelStateResponseFactory` لتوحيد أخطاء Model Binding و JSON التالف (مع تنظيف بادئة `$.` وتحويل المفتاح الفارغ/`$` إلى `"body"` وتطبيع الحقول إلى `camelCase`).
    - **سياسة CORS:** سياسة `"AngularDevPolicy"` تقرأ `Cors:AllowedOrigins` (`["http://localhost:4200"]`) من `appsettings.json` (بعد تصفية الفراغ و `TrimEnd('/')` وإزالة التكرار) بدون `AllowAnyOrigin` وبدون `AllowCredentials`، مع حصر `UseHttpsRedirection()` خارج بيئة `Development`.
18. **قرارات الـ Controllers وحفظ ترويسات CORS (المهمة 3.3):**
    - **قيد المسار `{id}` بدون `:int` (القرار 1 — الخيار أ):** اعتماد `"{id}"` و `"{id}/movements"` دون `:int` حتى يعود الطلب `/api/products/abc` عبر Model Binding بصيغة **`400 ProblemDetails` موحّدة** بدلاً من `404` فارغة من طبقة التوجيه.
    - **ترتيب `Program.cs` (القرار 2):** بقي `Program.cs` كما هو لأن `MapOpenApi()` يُسجّل Endpoint يعمل بعد `UseCors`.
    - **حفظ ترويسات CORS في الأخطاء:** يحفظ `ExceptionHandlingMiddleware` جميع ترويسات `Access-Control-*` وترويسة `Vary` قبل `context.Response.Clear()` ثم يعيدها بعده قبل كتابة جسم `ProblemDetails` حتى يقرأ متصفح Angular استجابات الأخطاء بسلاسة.
    - **ملاحظة `Vary: Origin` مع النطاق الواحد (المهمة 3.4 — الخيار أ):** عند ضبط `Cors:AllowedOrigins` على نطاق واحد فقط (`["http://localhost:4200"]`)، يرسل ASP.NET Core `CorsService` ترويسة `Access-Control-Allow-Origin: http://localhost:4200` على كل الاستجابات الناجحة والخاطئة (`400`/`404`/`409`) بينما لا يُصدر `Vary: Origin` افتراضياً (وهو سلوكه القياسي مع النطاق الواحد). يحفظ `ExceptionHandlingMiddleware` ترويسة `Vary` تلقائياً فور إضافة نطاق ثانٍ مستقبلاً؛ تُذكَر هذه الملاحظة في `README.md` النهائي إن لزم.
19. **أدوات اختبارات الوحدة الأمامية وملاحظة فحص Chrome التلقائي (المهمة 5.4 — الخيار أ):**
    - ثُبّتت حزمتا **`vitest@5.1.2`** (متوافقة مع شرط `@angular/build`: `^4.0.8 || ^5.0.0`) و**`jsdom@31.3.0`** كـ **`devDependencies` فقط** داخل `web/package.json` لتشغيل البنّاء الرسمي `@angular/build:unit-test` (`npm test -- --watch=false` → **`40/40` اختباراً ناجحاً** عبر 5 ملفات `.spec.ts`)، ولا تدخل أي منهما في حزمة الإنتاج `dist/mini-stock-web`.
    - أثناء الفحص المتكامل الحي (قراءة فقط على `http://localhost:4200` و`http://localhost:5217`)، نجحت جميع فحوص HTTP لمسارات الـ SPA الستة (`200`) والبيانات وترويسات `CORS` (`Access-Control-Allow-Origin: http://localhost:4200`). أما فحص واجهة Chrome التفاعلي عبر `chrome_devtools` فقد تعذّر تلقائياً بسبب غياب ملف `DevToolsActivePort` (`ENOENT` في مسار ملف تعريف Chrome الافتراضي) ولم يُعدَّل أي كود إنتاجي.
20. **تحسينات ما بعد 5.4 وإغلاق التسليم النهائي (المهمة 6.1):**
    - تحويل شريط التنقل في الواجهة إلى قائمة جانبية ثابتة ومتجاوبة (`RTL` يمين / `LTR` يسار، ودرج جانبي عند `<= 860px`).
    - مواءمة `web/tsconfig.json` (`ES2022` / `bundler` / `strict: true`) وإضافة `web/.vscode/settings.json` لتوحيد `TypeScript 6.0.3` داخل VS Code.
    - تصحيح تسميات حقول السطور الديناميكية في `stock-operation-page.component.html` باستخدام `<label class="field-wrap" [attr.for]="...">` مع `[id]`.
    - إنشاء `.gitignore` و`README.md` (بالإنجليزي — الخيار أ)، وإعادة ضبط `ministock.db` إلى حالتها الأولية النظيفة (`10` منتجات / `17` حركة / `5` منخفضة / `5,315.00` / `wal`)، وتهيئة Git على الفرع `main` بأول commit منظم دون `git remote` أو `git push`.

---

## 11. خريطة المراحل الست وسجل التقدم

### المرحلة الأولى: البنية التحتية وقاعدة البيانات (**مكتملة بالكامل 6/6**: `1.1` إلى `1.6`)
| المهمة | الوصف | الحالة |
| :--- | :--- | :--- |
| **1.1 (مدمجة: 1.1 + 1.2 + 1.3)** | تجهيز بنية `MiniStock` وملف `Specket.md` + إنشاء `MiniStock.sln` والمشاريع الأربعة داخل `api/` + ربط المراجع وتثبيت حزمتي EF Core و SQLite (`11.0.1`) | **`مكتملة (Completed)`** |
| **1.2** | إنشاء كيانات Domain (`Product`, `StockMovement`) و `MovementType` enum | **`مكتملة (Completed)`** |
| **1.3** | إنشاء `AppDbContext` و Fluent API Configurations وقيود `CHECK (CAST(... AS REAL) >= 0)` و `int Version` | **`مكتملة (Completed)`** |
| **1.4** | تهيئة SQLite (`WAL`, `Default Timeout=5`, `ConnectionStrings`) في `appsettings.json` و `Program.cs` | **`مكتملة (Completed)`** |
| **1.5** | إنشاء وتطبيق EF Core Migration الأولى والتحقق الفعلي من المخطط والقيود في SQLite | **`مكتملة (Completed)`** |
| **1.6** | إنشاء `DbInitializer` لزراعة 10 منتجات (8 بحركات واقعية + 2 بكمية 0 وبلا حركات) بأمان Idempotent | **`مكتملة (Completed)`** |

### المرحلة الثانية: طبقة الأعمال (**مكتملة بالكامل 4/4**: `2.1` إلى `2.4`)
| المهمة | الوصف | الحالة |
| :--- | :--- | :--- |
| **2.1** | بناء `CostingRules` و `StockCostingCalculator` (و `CostingResults` و `CostingExceptions`) داخل `MiniStock.Domain/Costing/` | **`مكتملة (Completed)`** |
| **2.2** | بناء `Common/` (`ApplicationExceptions`, `PagedResult`, `PaginationDefaults`, `ValidationErrorCollector`, `StockValidationRules`) داخل `MiniStock.Application` | **`مكتملة (Completed)`** |
| **2.3** | بناء DTOs وعقود الطلب/الاستجابة في `MiniStock.Application` | **`مكتملة (Completed)`** |
| **2.4** | بناء واجهات وتنفيذ الـ Repositories وربطها في DI | **`مكتملة (Completed)`** |

### المرحلة الثالثة: طبقة العرض الخلفية والخدمات (**مكتملة بالكامل 4/4**: `3.1` إلى `3.4`)
| المهمة | الوصف | الحالة |
| :--- | :--- | :--- |
| **3.1** | بناء واجهات الخدمات و`MappingExtensions` وخدمات `ProductService`, `StockService`, `ValuationService` داخل `MiniStock.Application` | **`مكتملة (Completed)`** |
| **3.2** | تسجيل الخدمات (`ApplicationServiceExtensions.cs`) + `ExceptionHandlingMiddleware` (`ProblemDetails`) + CORS + تحديث `Program.cs` | **`مكتملة (Completed)`** |
| **3.3** | بناء Thin Controllers لنقاط النهاية العشر كاملة في `MiniStock.API` | **`مكتملة (Completed)`** |
| **3.4** | اختبار تكامل شامل لنقاط النهاية العشر والأمثلة المحلولة والتحقق من `ProblemDetails` و `OpenAPI` | **`مكتملة (Completed)`** |

### المرحلة الرابعة: الاختبارات الآلية (`MiniStock.Tests` — xUnit) (**مكتملة بالكامل 2/2**: `4.1` و `4.2`)
| المهمة | الوصف | الحالة |
| :--- | :--- | :--- |
| **4.1** | إنشاء `api/MiniStock.Tests` (حزم xUnit الثلاث المحلية فقط بدون `coverlet.collector`) + اختبارات الوحدة (`StockCostingCalculatorTests` و `CommonValidationAndPaginationTests` — **65 اختباراً ناجحاً**) | **`مكتملة (Completed)`** |
| **4.2** | اختبارات التكامل والتزامن الفعلي (صرفَين متوازيَين لنفس المنتج بـ `Barrier(2)`) مع SQLite مؤقت حقيقي وتغطية الأمثلة `1`–`9` وقيود قاعدة البيانات والتزامن المتفائل (**15 اختباراً — الإجمالي 80/80 ناجحاً**) | **`مكتملة (Completed)`** |

- إنشاء مشروع اختبارات **xUnit** يعمل بالكامل بأمر واحد **`dotnet test`** باستخدام قاعدة بيانات SQLite حقيقية للاختبار.
- تغطية إلزامية لـ **الأمثلة المحلولة الـ 9 (1 إلى 9)** حرفياً.
- تغطية قواعد التحقق (`400`)، وحالات `404` و `409` (تكرار الكود، حذف منتج بحركات، فرق الجرد `0`، تجاوز المنازل العشرية، `Unit` الفارغة، إلخ).
- **اختبار تزامن فعلي (Real Concurrency Test):** تنفيذ **صرفَين متوازيَين لنفس المنتج** في الوقت نفسه للتحقق عملياً من عدم هبوط المخزون دون الصفر وعدم نجاح كلا الصرفين إذا كان الرصيد لا يكفي.

### المرحلة الخامسة: الواجهة الأمامية (`web/` — Angular 22 Standalone) (**مكتملة بالكامل 4/4**: `5.1` إلى `5.4`)
| المهمة | الوصف | الحالة |
| :--- | :--- | :--- |
| **5.1** | تأسيس مشروع Angular داخل `web/` (`fileReplacements`، نماذج TypeScript، `apiErrorInterceptor` و`problem-details.util.ts`، خدمات الـ API الثلاث، `I18nService` `AR RTL`/`EN LTR`، `NotificationService`، الإطار العام والمسارات الكسولة والصفحات المبدئية) | **`مكتملة (Completed)`** |
| **5.2** | بناء شاشة المنتجات (`Products`: بحث debounced، `lowStockOnly`، ترقيم، شارة مخزون منخفض، إضافة/تعديل Reactive Form، حذف، ونافذة الجرد `Adjust`) | **`مكتملة (Completed)`** |
| **5.3** | بناء شاشات الاستلام/الصرف (مكوّن واحد بوضعَين + `FormArray`)، وسجل الحركات (`Movements`)، وتقرير التقييم (`Valuation`) | **`مكتملة (Completed)`** |
| **5.4** | اختبارات وحدة أمامية (`vitest` + `jsdom` كـ `devDependencies` فقط غير مضمّنة في `dist/mini-stock-web` — **40/40 ناجحاً** عبر 5 ملفات `.spec.ts`)، بناء `0 Errors / 0 Warnings`، فحص نظافة `web/src/`، وفحص HTTP/CORS حي مع إغلاق نظيف وسلامة `ministock.db` | **`مكتملة (Completed)`** |

- تهيئة مشروع Angular Standalone داخل `web/` مع Lazy-loaded routes ودعم ثنائية اللغة AR (`RTL`) / EN (`LTR`).
- Services + Typed Interfaces + HTTP Interceptor موحّد للأخطاء + إدارة حالة نظيفة (Signals / RxJS).
- بناء الشاشات الأربع (Products + Modal Adjust، Receive/Issue بمكوّن واحد + FormArray، Movements، Valuation) مع حالات Loading/Error ومنع الإرسال المزدوج.
- إضافة اختبار وحدة واحد على الأقل في Angular (Bonus).

### المرحلة السادسة: التكامل النهائي والتسليم (**مكتملة بالكامل 1/1**: `6.1`)
| المهمة | الوصف | الحالة |
| :--- | :--- | :--- |
| **6.1** | إيقاف الخادمين وإعادة ضبط `ministock.db` للحالة الأولية النظيفة (`10/17/5/5315.00/wal`) + إنشاء `.gitignore` و`README.md` الشامل (إنجليزي) + `git init -b main` وأول commit نظيف دون `remote`/`push` | **`مكتملة (Completed)`** |

> **حالة المشروع:** مكتمل بالكامل وجاهز للتسليم (المراحل 1–6 جميعها مكتملة: `6/6` + `4/4` + `4/4` + `2/2` + `4/4` + `1/1`).
