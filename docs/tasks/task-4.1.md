# المهمة 4.1 — خطة إنشاء مشروع MiniStock.Tests وبناء اختبارات الوحدة (Unit Tests)

**الحالة:** مكتملة (Completed) — باعتماد القرارَين (حذف `coverlet.collector` + مراجع `Domain` و `Application` فقط)  
**المرحلة:** الرابعة (الاختبارات الآلية — xUnit) — المهمة 1 من 2 (`4.1` اختبارات الوحدة، `4.2` اختبارات التكامل والتزامن مع SQLite حقيقي)  
**المسار الجديد المقترح:** `api/MiniStock.Tests/MiniStock.Tests.csproj` (مربوط داخل `api/MiniStock.sln`)

---

## 1. نتائج الفحص المسبق (قراءة فقط)

### أ) مطابقة ملفات `MiniStock.Domain.Costing`
| الملف | النوع / الدوال المؤكدة | ملاحظات دقيقة للاختبارات |
|---|---|---|
| `CostingRules.cs` | الثوابت: `QuantityMaxDecimalPlaces = 3`, `UnitCostMaxDecimalPlaces = 4`, `AverageCostDecimalPlaces = 4`, `ValuationDecimalPlaces = 2`, `RoundingMode = MidpointRounding.AwayFromZero` — الدوال: `HasValidDecimalPlaces(decimal value, int maxDecimalPlaces)`, `RoundAverageCost(decimal value)`, `RoundValuation(decimal value)` | `HasValidDecimalPlaces` ترمي `ArgumentOutOfRangeException` إذا كان `maxDecimalPlaces < 0`، وتعتمد `decimal.Round(value, maxDecimalPlaces, RoundingMode) == value`. |
| `CostingResults.cs` | `StockBalanceResult(NewQuantityOnHand, NewAverageCost, MovementQuantity, MovementUnitCost)` و `ProductValuationResult(QuantityOnHand, AverageCost, Value)` | كلاهما `readonly record struct`. |
| `CostingExceptions.cs` | `InsufficientStockException` (`AvailableQuantity`, `RequestedQuantity`) و `ZeroAdjustmentException` (`SystemQuantity`) | يرثان من `InvalidOperationException` بدون أي أكواد HTTP. |
| `StockCostingCalculator.cs` | `CalculateReceive(oldQuantity, oldAverageCost, receivedQuantity, receivedUnitCost)`, `CalculateIssue(oldQuantity, oldAverageCost, issuedQuantity)`, `CalculateAdjust(systemQuantity, currentAverageCost, countedQuantity)`, `CalculateProductValue(quantityOnHand, averageCost)`, `CalculateProductValuation(quantityOnHand, averageCost)`, `CalculateGrandTotal(IEnumerable<decimal>)`, `CalculateGrandTotal(IEnumerable<ProductValuationResult>)` | حراس `StockCostingCalculator` تتحقق من السالب/الصفر عبر `ArgumentOutOfRangeException` ومن `null` عبر `ArgumentNullException`؛ بينما التحقق من عدد المنازل العشرية موجود في `CostingRules.HasValidDecimalPlaces` و `StockValidationRules`. |

### ب) مطابقة ملفات `MiniStock.Application.Common`
| الملف | النوع / الدوال المؤكدة | ملاحظات دقيقة للاختبارات |
|---|---|---|
| `PaginationDefaults.cs` | `DefaultPage = 1`, `DefaultPageSize = 10`, `MaxPageSize = 100`, `Normalize(int page, int pageSize)` | تُرجع `(int Page, int PageSize)` بعد التطبيع. |
| `StockValidationRules.cs` | الثوابت: `ProductCodeMaxLength = 50`, `ProductNameMaxLength = 150`, `ProductUnitMaxLength = 30`, `ReferenceMaxLength = 100`, `ReasonMaxLength = 250` — الدوال: `NormalizeOptionalText(string?)`, `HasMaxLength(string, int)`, `IsValidQuantityPrecision(decimal)`, `IsValidUnitCostPrecision(decimal)` | `HasMaxLength` ترمي `ArgumentNullException` عند `null` و `ArgumentOutOfRangeException` عند `maxLength < 0`. |
| `ValidationErrorCollector.cs` | `HasErrors`, `Add(string field, string message)`, `ToDictionary()`, `ThrowIfAny(string? message = null)` | يستخدم مقارن `StringComparer.OrdinalIgnoreCase`، وينسخ كل مصفوفة عبر `ToArray()`، ويرمي `AppValidationException`. |
| `ApplicationExceptions.cs` | `AppValidationException(IDictionary<string, string[]> errors, string? message = null)` و `AppValidationException(string field, string errorMessage)` + `Errors` (`IReadOnlyDictionary<string, string[]>`) | يدمج المفاتيح المتطابقة غير الحساسة لحالة الأحرف وينسخ المصفوفات دفاعياً قبل `AsReadOnly()`. |

### ج) فحص ملف الحل `api/MiniStock.sln` وذاكرة NuGet المحلية
- يحتوي `api/MiniStock.sln` حالياً على المشاريع الأربعة فقط: `MiniStock.Domain`, `MiniStock.Application`, `MiniStock.Infrastructure`, `MiniStock.API`.
- قالب `dotnet new xunit` على `.NET SDK 11.0.101` يدعم افتراضياً **`net11.0`** وإصدار **`xUnit v2`** (`--xunit-version v2`).
- جميع حزم `xUnit v2` الأساسية **موجودة مسبقاً في ذاكرة NuGet المحلية** (`%USERPROFILE%\.nuget\packages`) ولا تتطلب أي تحميل من الإنترنت ومتوافقة مع `net11.0`:
  - `Microsoft.NET.Test.Sdk` (`17.14.1`)
  - `xunit` (`2.9.3`)
  - `xunit.runner.visualstudio` (`3.1.4`)
- ملاحظة: `coverlet.collector` (`6.0.4`) موجود أيضاً في الذاكرة ويُضاف افتراضياً بواسطة قالب `dotnet new xunit` (ومشروعنا لا يحتاجه حالياً — راجع القرار 1 أدناه).

---

## 2. هيكلة مشروع الاختبارات والضوابط

- **إنشاء المشروع:** `api/MiniStock.Tests/MiniStock.Tests.csproj` بإطار `net11.0` (`IsPackable=false`, `Nullable=enable`, `ImplicitUsings=enable`)، ويُضاف إلى `api/MiniStock.sln` عبر:
  `dotnet sln MiniStock.sln add MiniStock.Tests/MiniStock.Tests.csproj`
- **تنظيف القالب:** حذف الملف الافتراضي `UnitTest1.cs` مباشرةً.
- **مراجع المشاريع في 4.1:** راجع القرار 2 أدناه (`MiniStock.Domain` و `MiniStock.Application` فقط الآن، وتأجيل `MiniStock.Infrastructure` إلى 4.2).
- **الحزم:** لا `Moq`، لا `FluentAssertions`، لا `AutoFixture` — استخدام `Assert` القياسية من `xUnit` فقط.
- **قواعد الكود:**
  - تعليقات XML عربية واضحة وتعليقات `Arrange / Act / Assert` داخل كل اختبار تشرح القاعدة أو المثال المحلول المفحوص.
  - **صفر تعليقات على أسطر `using`**.
  - **صفر تعديل** على أي ملف داخل مشاريع الإنتاج (`Domain` / `Application` / `Infrastructure` / `API`) أو قاعدة البيانات `ministock.db`.

---

## 3. خطة ملفات وحالات الاختبار

### الملف الأول: `api/MiniStock.Tests/Costing/StockCostingCalculatorTests.cs`
(`namespace MiniStock.Tests.Costing`)

| الفئة | حالات الاختبار المخطط لها | التحقق الأساسي (`Assert`) |
|---|---|---|
| **مثال 1** | `CalculateReceive(0m, 0m, 10m, 5m)` | `NewQty=10m`, `NewAvg=5m`, `MovementQty=10m`, `MovementUnitCost=5m` |
| **مثال 2** | `CalculateReceive(10m, 5m, 10m, 8m)` | `NewQty=20m`, `NewAvg=6.5m`, `MovementQty=10m`, `MovementUnitCost=8m` |
| **مثال 3** | `CalculateIssue(20m, 6.5m, 5m)` + `CalculateProductValue(15m, 6.5m)` | `NewQty=15m`, `NewAvg=6.5m`, `MovementQty=-5m`, `MovementUnitCost=6.5m`, والقيمة `97.50m` |
| **مثال 4** | `CalculateIssue(15m, 6.5m, 15m)` | `NewQty=0m`, `NewAvg=6.5m` (المتوسط محفوظ عند التصفير) |
| **مثال 5** | `CalculateReceive(0m, 6.5m, 4m, 10m)` | `NewQty=4m`, `NewAvg=10m` (تجاهل `6.5m` السابق) |
| **مثال 6 + تقريب `AwayFromZero`** | `CalculateReceive(2m, 10m, 1m, 11m)` + منتصف المسافة: `CalculateReceive(1m, 10.0002m, 1m, 10.0003m)` + `CostingRules.RoundAverageCost(10.00045m)` | `10.3333m`، و `10.00025m → 10.0003m` (وليس `10.0002m` كما في `ToEven`)، و `10.00045m → 10.0005m` |
| **مثال 9 (التسوية — `Adjust`)** | عجز: `(10m, 5m, 8m)`، فائض: `(10m, 5m, 12.5m)`، إلى الصفر: `(4m, 10m, 0m)` | فرق الكمية الموقّع (`-2m`, `+2.5m`, `-4m`) وبقاء المتوسط ثابتاً في كل حالة وتساوي `MovementUnitCost` مع المتوسط |
| **الاستثناءات والحراس** | `CalculateIssue(5m, 10m, 6m)` → `InsufficientStockException`؛ `CalculateAdjust(10m, 5m, 10m)` → `ZeroAdjustmentException`؛ `[Theory]` لمدخلات سالبة/صفرية في `Receive/Issue/Adjust/ProductValue` → `ArgumentOutOfRangeException`؛ تمرير `null` لحمْلَي `CalculateGrandTotal` → `ArgumentNullException` | مطابقة نوع الاستثناء والخصائص (`AvailableQuantity=5m`, `RequestedQuantity=6m`, `SystemQuantity=10m`) |
| **القاعدة 7 (التقييم)** | `CalculateProductValuation` مع منتصف المسافة (`1m × 10.025m → 10.03m` و `1m × 10.005m → 10.01m`)؛ `CalculateGrandTotal` لكلتا الصيغتين لثلاثة منتجات بقيمة خام `1.004m` لكل منها؛ قائمة فارغة لكلتا الصيغتين | المجموع `3.00m` (وليس `3.01m`)، والقائمة الفارغة `0m` |

### الملف الثاني: `api/MiniStock.Tests/Common/CommonValidationAndPaginationTests.cs`
(`namespace MiniStock.Tests.Common`)

| الفئة | حالات الاختبار المخطط لها | التحقق الأساسي (`Assert`) |
|---|---|---|
| **`PaginationDefaults.Normalize`** | `[Theory]` لقيم `page` أقل من 1 (`0`, `-5`)، و `pageSize` أقل من 1 (`0`, `-10`)، وأكبر من 100 (`101`, `999`)، وقيم طبيعية (`2, 25` و `1, 100`) | `(1, 10)`, `(1, 100)`, `(2, 25)`, `(1, 100)` |
| **`StockValidationRules`** | `NormalizeOptionalText` (`null`, `""`, `"   "` → `null`؛ `"  PO-123  "` → `"PO-123"`)؛ `HasMaxLength` (ضمن الحد، عند الحد، فوق الحد، `null` → `ArgumentNullException`، `maxLength < 0` → `ArgumentOutOfRangeException`)؛ `IsValidQuantityPrecision` (`0`, `5`, `2.5`, `0.125`, `2.5000m` → `true`؛ `0.1234m` → `false`)؛ `IsValidUnitCostPrecision` (`10`, `10.1234`, `10.50000m` → `true`؛ `10.12345m` → `false`) | مطابقة القيم المتوقعة والاستثناءات بدقة |
| **`CostingRules.HasValidDecimalPlaces`** | أعداد صحيحة، أصفار لاحقة زائدة (`1.5000m` مع حد `1` → `true`)، تجاوز الدقة (`1.55m` مع حد `1` → `false`)، وحد سالب (`-1`) → `ArgumentOutOfRangeException` | مطابقة السلوك الرياضي |
| **`ValidationErrorCollector`** | مجمّع فارغ (`HasErrors == false` و `ThrowIfAny()` لا يرمي)؛ تجميع رسالتين لنفس الحقل بحالتَي أحرف مختلفتين (`"Code"` و `"code"`)؛ تعديل المصفوفة العائدة من `ToDictionary()` دون التأثير على الاستدعاءات التالية أو `ThrowIfAny()` | حفظ جميع الرسائل وعدم التأثر بالتعديل الخارجي |
| **`AppValidationException`** | مُنشئ القاموس (دمج المفاتيح غير الحساسة لحالة الأحرف، النسخ الدفاعي للقاموس والمصفوفات الداخلية، والرسالة العربية الافتراضية عند `null`/فراغ)؛ ومُنشئ الحقل الواحد (قص المسافات من اسم الحقل وحفظ الرسالة) | عدم تأثر `ex.Errors` بتعديل المصدر بعد الإنشاء |

---

## 4. قراران سريعان بانتظار موافقتك

1. **القرار 1 (`coverlet.collector`):** هل تحذف `coverlet.collector` من `MiniStock.Tests.csproj` (الموصى به) لإبقاء الحزم محصورة حصرياً في حزم xUnit الثلاث الأساسية فقط (`Microsoft.NET.Test.Sdk 17.14.1`, `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`)؟
2. **القرار 2 (مراجع المشاريع):** اعتماد إضافة مرجعَي `MiniStock.Domain` و `MiniStock.Application` فقط في المهمة 4.1 (الموصى به)، ثم إضافة مرجع `MiniStock.Infrastructure` (و `API` إن لزم) في المهمة 4.2 لاختبارات التكامل والتزامن مع SQLite.

---

## 5. التحقق والتسليم بعد الموافقة والتنفيذ

1. تأكيد الكتابة في المسار الفعلي (`"Projects Folder"`) وعدم وجود `Projects%20Folder`.
2. تشغيل `dotnet build MiniStock.sln` من داخل `api/` → `0 Warning(s)` و `0 Error(s)`.
3. تشغيل `dotnet test MiniStock.sln` من داخل `api/` → نجاح جميع الاختبارات (`0 Failed`).
4. عرض ملخص الملفات المنشأة (بما فيها `MiniStock.Tests.csproj`) ومخرجات `dotnet build` و `dotnet test` كاملةً مع تأكيد صفر تعليقات على أسطر `using` وعدم تعديل أي مشروع إنتاجي أو `ministock.db`.
5. تحديث `Specket.md` (تفصيل المرحلة الرابعة إلى `4.1` و `4.2` ونقل `4.1` إلى مكتملة) و `docs/tasks/task-4.1.md` إلى `مكتملة (Completed)`، ثم التوقف التام بدون `git commit` وبدون الانتقال للمهمة `4.2`.

---

## 6. نتائج التنفيذ والتحقق (مكتملة)

- تم إنشاء مشروع [MiniStock.Tests.csproj](file:///C:/Users/Ahmed%20Khaled/Desktop/Projects%20Folder/MiniStock/api/MiniStock.Tests/MiniStock.Tests.csproj) (`net11.0`) بدون `coverlet.collector` وبدون `UnitTest1.cs`، مع الحزم الثلاث المحلية فقط (`Microsoft.NET.Test.Sdk 17.14.1`, `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`)، وربطه بـ `api/MiniStock.sln` وبمرجعَي `MiniStock.Domain` و `MiniStock.Application`.
- تم إنشاء ملفَي الاختبار:
  - `api/MiniStock.Tests/Costing/StockCostingCalculatorTests.cs` (تغطية الأمثلة `1`–`6` و`9`، منتصف المسافة بـ `AwayFromZero`، `CalculateProductValuation(0m, 6.5m)` والمدخلات السالبة، جميع حراس `ArgumentOutOfRangeException` للقيم المرفوضة فعلياً، `InsufficientStockException`، `ZeroAdjustmentException`، والقاعدة `7` والتقريب قبل الجمع).
  - `api/MiniStock.Tests/Common/CommonValidationAndPaginationTests.cs` (`PaginationDefaults.Normalize` بما فيها `(1, 1)`، `StockValidationRules`، `CostingRules.HasValidDecimalPlaces`، `ValidationErrorCollector`، والنسخ الدفاعي الكامل للقاموس والمصفوفة في `AppValidationException`).
- **ملاحظة جودة تم اكتشافها وتصحيحها:** في التشغيل الأول لاختبارات `[Theory]` فشلت 3 حالات لأن تمرير أرقام عشرية مباشرةً في `[InlineData]` يمر عبر `double` الضمني في C# (مثل `10.005000000000000781597009336`). تم تحويل جميع قيم `[InlineData]` العشرية إلى نصوص تُحوَّل عبر `decimal.Parse(..., CultureInfo.InvariantCulture)` لبقاء جميع الاختبارات بنوع `decimal` صافي.
- **نتائج التشغيل النهائية:**
  - `dotnet build MiniStock.sln`: **`Build succeeded. 0 Warning(s), 0 Error(s)`**
  - `dotnet test MiniStock.sln --no-build`: **`Passed! - Failed: 0, Passed: 65, Skipped: 0, Total: 65, Duration: 203 ms`**
- **فحوص النظافة:**
  - `Projects%20Folder exists: False`
  - `UnitTest1.cs exists: False`
  - `Comments on using lines: 0`
  - `ministock.db exists: True` (لم يُمسّ أي مشروع إنتاجي أو قاعدة البيانات، ولم يُنفّذ `git commit`).
