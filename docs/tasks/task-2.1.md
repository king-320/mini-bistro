# خطة المهمة 2.1: بناء `CostingRules` و `StockCostingCalculator` داخل `MiniStock.Domain`

## 1. بطاقة المهمة

| البند | التفاصيل |
| :--- | :--- |
| **المشروع** | Mini Stock — نظام إدارة مخزون لمطبخ مطعم (تقييم Mid-Level Full-Stack بـ .NET + Angular) |
| **المهمة** | `2.1` من المرحلة الثانية (`1/4` من 4 مهام: `2.1` إلى `2.4`) — قواعد وحاسبة متوسط التكلفة المرجّح |
| **الحالة** | `مكتملة (Completed)` |
| **المسار الجذري** | `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` |
| **المرجع** | `Specket.md` و `Mini_Stock_Build_Task.pdf` |

---

## 2. الهدف من المهمة

بناء محرك حسابات متوسط التكلفة المرجّح والتقييم المالي ككود **C# صافي `100%`** داخل `api/MiniStock.Domain/Costing/` بنوع **`decimal`** حصراً، ودون أي اعتماد على EF Core أو قاعدة البيانات أو أكواد HTTP، ليكون قابلاً للاستدعاء المباشر من `StockService` (المراحل القادمة) ومن اختبارات `xUnit` (المرحلة الرابعة).

---

## 3. نتيجة فحص ملف الاختبار المؤقت `verify_db.py` (قراءة فقط)

| الموقع | الحالة |
| :--- | :--- |
| داخل مجلد المشروع `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock\` | **غير موجود** — مجلد المشروع نظيف تماماً من أي ملفات مؤقتة |
| داخل مجلد الـ scratch الخاص بالمحادثة | **موجود** في: `C:\Users\Ahmed Khaled\.gemini\antigravity\brain\a660662d-ca36-4e13-a33e-f5b0c485b8cb\scratch\verify_db.py` |

> سيتم حذف النسخة المؤقتة من مجلد الـ `scratch` **بعد موافقتك فقط** لإبقاء كل شيء نظيفاً تماماً.

---

## 4. القراران التصميميان المقترحان (لموافقتك قبل التنفيذ)

### القرار 1 — تمثيل حالات عدم كفاية الرصيد وفرق الجرد الصفري (دون تسريب أي كود HTTP إلى Domain)
- **الخيار أ (الموصى به):** إنشاء كلاسَي استثناء نطاق نقيَّين في `CostingExceptions.cs` يرثان من `InvalidOperationException`:
  - `InsufficientStockException : InvalidOperationException` (يحتفظ بـ `AvailableQuantity` و `RequestedQuantity`): يُرمى في `CalculateIssue` عند `issuedQuantity > oldQuantity` → يلتقطه `StockService` / Middleware مباشرةً وبأمان تام ليحوّله إلى `409 Conflict` دون أي بحث نصي في رسائل الأخطاء.
  - `ZeroAdjustmentException : InvalidOperationException` (يحتفظ بـ `SystemQuantity`): يُرمى في `CalculateAdjust` عند `difference == 0m` → يلتقطه `StockService` / Middleware ليحوّله إلى `400 Bad Request`.
  - يظل متوافقاً تماماً مع `Assert.Throws<InsufficientStockException>` و `Assert.ThrowsAny<InvalidOperationException>` في اختبارات xUnit.
- **الخيار ب (البديل):** الاكتفاء برمي `InvalidOperationException` قياسي فقط دون كلاسَي استثناء مخصصين.

### القرار 2 — توقيع `CalculateGrandTotal` (القاعدة 7 — التقريب قبل الجمع)
لتفادي أي لبس ولجعل الاستدعاء واضحاً ومريحاً من `ValuationService` ومن الاختبارات:
- `CalculateProductValue(decimal quantityOnHand, decimal averageCost) -> decimal`: تقرّب ناتج الضرب إلى **منزلتين عشريتين** بـ `MidpointRounding.AwayFromZero`.
- `CalculateProductValuation(decimal quantityOnHand, decimal averageCost) -> ProductValuationResult`: تُرجع `ProductValuationResult(quantityOnHand, averageCost, value)`.
- `CalculateGrandTotal(IEnumerable<decimal> roundedProductValues) -> decimal`: تتحقق من عدم كون المجموعة `null`، وتضمن تطبيق `RoundValuation` على كل عنصر قبل الجمع حتى لا يحدث خطأ تقريب حتى لو مرّر المستدعي قيماً غير مقرّبة.
- `CalculateGrandTotal(IEnumerable<ProductValuationResult> valuations) -> decimal`: دالة مساعدة تستدعي التجميع على `valuations.Select(v => v.Value)` مباشرةً.

---

## 5. الملفات المخطط إنشاؤها داخل `api/MiniStock.Domain/Costing/` (بعد موافقتك فقط)

### 1. `api/MiniStock.Domain/Costing/CostingRules.cs`
- **النطاق (`namespace`):** `MiniStock.Domain.Costing`
- **الثوابت الرسمية (بدون أرقام سحرية متناثرة):**
  - `public const int QuantityMaxDecimalPlaces = 3;`
  - `public const int UnitCostMaxDecimalPlaces = 4;`
  - `public const int AverageCostDecimalPlaces = 4;`
  - `public const int ValuationDecimalPlaces = 2;`
  - `public const MidpointRounding RoundingMode = MidpointRounding.AwayFromZero;`
- **الدوال المساعدة الصافية:**
  - `public static bool HasValidDecimalPlaces(decimal value, int maxDecimalPlaces)`  
    تتحقق عبر `ArgumentOutOfRangeException.ThrowIfNegative(maxDecimalPlaces)` ثم تُرجع `decimal.Round(value, maxDecimalPlaces) == value`.  
    *(السبب: قيمة `decimal` قد تحتفظ بأصفار لاحقة غير مؤثرة رياضياً مثل `2.5000m`، بينما قيمتها الحقيقية منزلة عشرية واحدة فقط.)*
  - `public static decimal RoundAverageCost(decimal value)` → `decimal.Round(value, AverageCostDecimalPlaces, RoundingMode)`
  - `public static decimal RoundValuation(decimal value)` → `decimal.Round(value, ValuationDecimalPlaces, RoundingMode)`

### 2. `api/MiniStock.Domain/Costing/CostingResults.cs`
- **النطاق (`namespace`):** `MiniStock.Domain.Costing`
- **الأنواع الثابتة غير القابلة للتغيير (`readonly record struct`):**
  ```csharp
  public readonly record struct StockBalanceResult(
      decimal NewQuantityOnHand,
      decimal NewAverageCost,
      decimal MovementQuantity,
      decimal MovementUnitCost);

  public readonly record struct ProductValuationResult(
      decimal QuantityOnHand,
      decimal AverageCost,
      decimal Value);
  ```

### 3. `api/MiniStock.Domain/Costing/CostingExceptions.cs` *(وفق الخيار أ الموصى به)*
- **النطاق (`namespace`):** `MiniStock.Domain.Costing`
- `public sealed class InsufficientStockException : InvalidOperationException` (مع `AvailableQuantity` و `RequestedQuantity`).
- `public sealed class ZeroAdjustmentException : InvalidOperationException` (مع `SystemQuantity`).

### 4. `api/MiniStock.Domain/Costing/StockCostingCalculator.cs`
- **النطاق (`namespace`):** `MiniStock.Domain.Costing`
- **الكلاس:** `public static class StockCostingCalculator`
- **الدوال (كلها بنوع `decimal` حصراً):**
  - **`CalculateReceive(decimal oldQuantity, decimal oldAverageCost, decimal receivedQuantity, decimal receivedUnitCost) -> StockBalanceResult`**
    - حماية دفاعية بـ `ArgumentOutOfRangeException`: رفض `oldQuantity < 0` أو `oldAverageCost < 0` أو `receivedQuantity <= 0` أو `receivedUnitCost <= 0`.
    - `roundedUnitCost = CostingRules.RoundAverageCost(receivedUnitCost)`
    - `newQuantity = oldQuantity + receivedQuantity`
    - القاعدة 1 و 3: إذا `oldQuantity == 0m` يصبح `newAverageCost = roundedUnitCost` (تجاهل `oldAverageCost` السابق تماماً)؛ وإلا `CostingRules.RoundAverageCost((oldQuantity * oldAverageCost + receivedQuantity * receivedUnitCost) / newQuantity)`.
    - إرجاع `StockBalanceResult(newQuantity, newAverageCost, receivedQuantity, roundedUnitCost)`.
  - **`CalculateIssue(decimal oldQuantity, decimal oldAverageCost, decimal issuedQuantity) -> StockBalanceResult`**
    - حماية دفاعية بـ `ArgumentOutOfRangeException`: رفض `oldQuantity < 0` أو `oldAverageCost < 0` أو `issuedQuantity <= 0`.
    - عند `issuedQuantity > oldQuantity`: رمي `InsufficientStockException(oldQuantity, issuedQuantity)`.
    - القاعدة 2 و 3: `newQuantity = oldQuantity - issuedQuantity` ويبقى `newAverageCost = oldAverageCost` (حتى لو وصلت `newQuantity` إلى `0m`).
    - إرجاع `StockBalanceResult(newQuantity, oldAverageCost, -issuedQuantity, oldAverageCost)`.
  - **`CalculateAdjust(decimal systemQuantity, decimal currentAverageCost, decimal countedQuantity) -> StockBalanceResult`**
    - حماية دفاعية بـ `ArgumentOutOfRangeException`: رفض `systemQuantity < 0` أو `currentAverageCost < 0` أو `countedQuantity < 0`.
    - القاعدة 4: `difference = countedQuantity - systemQuantity`. عند `difference == 0m` يُرمى `ZeroAdjustmentException(systemQuantity)`.
    - إرجاع `StockBalanceResult(countedQuantity, currentAverageCost, difference, currentAverageCost)`.
  - **`CalculateProductValue(decimal quantityOnHand, decimal averageCost) -> decimal`**
    - حماية دفاعية بـ `ArgumentOutOfRangeException`: رفض `quantityOnHand < 0` أو `averageCost < 0`.
    - القاعدة 7: `CostingRules.RoundValuation(quantityOnHand * averageCost)`.
  - **`CalculateProductValuation(decimal quantityOnHand, decimal averageCost) -> ProductValuationResult`**
    - تُرجع `new ProductValuationResult(quantityOnHand, averageCost, CalculateProductValue(quantityOnHand, averageCost))`.
  - **`CalculateGrandTotal(IEnumerable<decimal> roundedProductValues) -> decimal`** و **`CalculateGrandTotal(IEnumerable<ProductValuationResult> valuations) -> decimal`**
    - القاعدة 7: التحقق من `ArgumentNullException.ThrowIfNull`، وتجميع القيم بعد تطبيق `RoundValuation` على كل عنصر.

---

## 6. التحقق الحسابي اليدوي مقابل الأمثلة المحلولة في `Mini_Stock_Build_Task.pdf`

| المثال | الحالة الابتدائية | الدالة المستدعاة | الناتج الحسابي | متوافق؟ |
| :---: | :--- | :--- | :--- | :---: |
| **1** | `Qty=0, Avg=0` | `CalculateReceive(0, 0, 10, 5)` | `NewQty=10`, `NewAvg=5.0000`, `Move=+10 @ 5.0000` | ✅ مطابق |
| **2** | `Qty=10, Avg=5` | `CalculateReceive(10, 5, 10, 8)` | `(50 + 80) / 20 = 6.5000` → `NewQty=20`, `NewAvg=6.5000` | ✅ مطابق |
| **3** | `Qty=20, Avg=6.5` | `CalculateIssue(20, 6.5, 5)` + `CalculateProductValue(15, 6.5)` | `NewQty=15`, `NewAvg=6.5000`, `Move=-5 @ 6.5000`, `Value=97.50` | ✅ مطابق |
| **4** | `Qty=15, Avg=6.5` | `CalculateIssue(15, 6.5, 15)` | `NewQty=0`, `NewAvg=6.5000` (بدون تغيير) | ✅ مطابق |
| **5** | `Qty=0, Avg=6.5` | `CalculateReceive(0, 6.5, 4, 10)` | تجاهل `6.5` → `NewQty=4`, `NewAvg=10.0000` | ✅ مطابق |
| **6** | `Qty=2, Avg=10` | `CalculateReceive(2, 10, 1, 11)` | `(20 + 11) / 3 = 10.3333...` → `NewQty=3`, `NewAvg=10.3333` | ✅ مطابق |
| **9** | `Qty=10, Avg=avg` | `CalculateAdjust(10, avg, 8)` | `Move=-2`, `NewQty=8`, `NewAvg=avg` (بدون تغيير) | ✅ مطابق |

> *ملاحظة:* المثالان **`7`** و **`8`** (معاملات المستند الكامل All-or-Nothing) يُطبّقان في `StockService` بالاعتماد على `CalculateIssue` لكل سطر بالترتيب داخل معاملة قاعدة بيانات واحدة.

---

## 7. شروط الجودة والتعليقات والتسليم بعد الموافقة

1. كود **C# صافي `100%`** بنوع **`decimal`** حصراً (صفر `double`/`float`، صفر NuGet، صفر EF Core/ASP.NET، صفر أكواد HTTP).
2. تعليقات عربية واضحة ومفصلة (**XML comments** وتعليقات توضيحية) تشرح كل كلاس ودالة وقاعدة تقريب وحالة حدّية، و**ممنوع تماماً وضع أي تعليقات على أسطر `using`**.
3. حذف ملف الـ scratch المؤقت `verify_db.py` (بعد موافقتك).
4. تشغيل `dotnet build MiniStock.sln` من داخل `api/` → **`0 Warning(s)`** و **`0 Error(s)`**.
5. عرض محتوى الملفات المنشأة كاملة وتأكيد حذف `verify_db.py`.
6. تحديث `Specket.md` (تحديث المرحلة الثانية لتصبح 4 مهام `2.1`–`2.4` ونقل `2.1` إلى `مكتملة (Completed)`) وتحديث `docs/tasks/task-2.1.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 8. حدود المهمة (ممنوع فعله الآن)

- ممنوع تعديل الكيانات (`Product`, `StockMovement`, `MovementType`) أو أي ملف داخل `Application` أو `Infrastructure` أو `API`.
- ممنوع استخدام أكواد HTTP (`400`/`404`/`409`) داخل `MiniStock.Domain`.
- ممنوع إنشاء مشروع `MiniStock.Tests` الآن (المرحلة الرابعة).
- ممنوع عمل `git init` أو `git commit` أو الانتقال تلقائياً إلى المهمة `2.2`.

---

## 9. نتائج التنفيذ والتحقق

- **الحالة النهائية:** `مكتملة (Completed)`.
- **القرارات المعتمدة والمنفّذة:**
  1. القرار 1 (**الخيار أ**): إنشاء `CostingExceptions.cs` بكلاسَي `InsufficientStockException` و `ZeroAdjustmentException` يرثان من `InvalidOperationException` دون تسريب أي أكواد HTTP.
  2. القرار 2: اعتماد توقيعَي `CalculateGrandTotal` (`IEnumerable<decimal>` و `IEnumerable<ProductValuationResult>`) مع تطبيق `RoundValuation` قبل الجمع.
  3. ملاحظة الأسلوب: تمرير `RoundingMode` صراحةً في `CostingRules.HasValidDecimalPlaces` (`decimal.Round(value, maxDecimalPlaces, RoundingMode) == value`).
- **الملفات الأربعة المنشأة داخل `api/MiniStock.Domain/Costing/`:**
  1. `CostingRules.cs`
  2. `CostingResults.cs`
  3. `CostingExceptions.cs`
  4. `StockCostingCalculator.cs`
- **تنظيف الملفات المؤقتة:** تم حذف `verify_db.py` من مجلد `scratch` (`Test-Path == False`)، ومجلد المشروع `MiniStock/` خالٍ تماماً منه.
- **التحقق من شروط الجودة:**
  - كود C# صافي `100%` بنوع **`decimal`** حصراً (صفر `double`/`float`، صفر أكواد HTTP، صفر EF Core/ASP.NET، صفر حزم NuGet).
  - تعليقات عربية مفصلة، و**صفر أسطر `using`** (بالاعتماد على `ImplicitUsings`).
- **نتيجة البناء (`dotnet build MiniStock.sln`):**
  - `Build succeeded.`
  - `0 Warning(s)`
  - `0 Error(s)`
- **حدود المهمة:** لم يُعدَّل أي ملف خارج `api/MiniStock.Domain/Costing/`، ولم يُنشأ `MiniStock.Tests` أو يُنفَّذ `git init`/`git commit`.
