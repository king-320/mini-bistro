# المهمة 3.4 — خطة التحقق الحي الشامل لنقاط النهاية العشر (Live HTTP Testing) وإغلاق المرحلة الثالثة (4/4)

**الحالة:** مكتملة (Completed) — باعتماد الخيار أ (صفر تعديل على الكود الإنتاجي)  
**المرحلة:** الثالثة (طبقة الـ API) — المهمة 4 من 4  
**رابط التشغيل المعتمد:** `http://localhost:5217` (Launch Profile: `http` من `launchSettings.json`)  
**نطاق المسارات:** `/openapi/v1.json` + نقاط النهاية العشر الرسمية تحت `/api/*`

---

## 1. الهدف من المهمة

التحقق العملي الحي (End-to-End HTTP Verification) من سلوك الخادم الحقيقي `MiniStock.API` مع قاعدة البيانات الفعلية `ministock.db` قبل الانتقال إلى المرحلة الرابعة (اختبارات `xUnit`) والمرحلة الخامسة (`Angular`)، ويشمل ذلك:

1. التأكد من نجاح البناء (`0 Warning(s), 0 Error(s)`) وتوليد وثيقة OpenAPI كاملةً للمسارات العشرة.
2. التحقق من صحة البيانات الأولية المزروعة ومنطق البحث والتهريب والتقييم وترتيب الحركات وتطبيع الترقيم.
3. التحقق من سياسة CORS بما في ذلك ترويسات `Access-Control-Allow-Origin` و `Vary` على **استجابات الخطأ** (`400` / `404` / `409` بصيغة `application/problem+json`).
4. التحقق من عمليات CRUD، وحماية Over-posting، والتطبيع، والحذف، وأخطاء `400` / `404` / `409`.
5. التحقق من القواعد الحسابية والأمثلة المحلولة (1 إلى 9)، وتكرار المنتج في مستند واحد، والذرية الكاملة (All-or-Nothing)، وأخطاء التحقق و JSON التالف/الخاطئ.
6. التحقق من القاعدة 7 (التقريب لمنزلتين لكل منتج **قبل** الجمع في تقرير التقييم).
7. التحقق من التزامن الفعلي (`BEGIN IMMEDIATE` + `Version` Concurrency Token) عبر طلبَي صرف متوازيَين متزامنَين لحظياً.
8. إعادة قاعدة البيانات `ministock.db` إلى حالتها الأولية النظيفة تماماً وتأكيد إغلاق الخادم وحذف جميع ملفات الاختبار المؤقتة.

---

## 2. الضوابط والقواعد الصارمة أثناء التنفيذ

- **ممنوع تعديل أي ملف كود إنتاجي** إلا إذا كشف الاختبار خطأً حقيقياً؛ وفي حال اكتشاف أي فشل أو خلل:
  - يتوقف التنفيذ فوراً عند الخطأ المكتشف.
  - تُعرَض التفاصيل الكاملة (الطلب، رمز الحالة، الترويسات، جسم الاستجابة، والسبب المحتمل) قبل تعديل أي ملف.
- **عزل ملفات الاختبار:** يُحفظ سكربت الاختبار المؤقت (Python باستخدام المكتبات القياسية فقط: `urllib`, `http.client`, `json`, `threading`, `sqlite3`) خارج مجلد المشروع داخل مجلد `scratch` للمحادثة فقط، ثم يُحذَف بالكامل بعد انتهاء الاختبارات مع تأكيد الحذف (`Test-Path == False`).
- **المسار الفعلي:** استخدام المسار بمسافة عادية `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock` فقط (ممنوع `%20`).
- **لا تغييرات على git:** ممنوع تنفيذ `git init` أو `git commit`.
- **توقّف بعد الإغلاق:** بعد تحديث `Specket.md` و `docs/tasks/task-3.4.md` إلى `مكتملة (Completed)` يتم التوقف تماماً وعدم الانتقال تلقائياً إلى المرحلة الرابعة.

---

## 3. نقاط النهاية العشر المشمولة في الاختبار

| # | Method | المسار | الاستجابة الناجحة |
|---|---|---|---|
| 1 | `GET` | `/api/products` | `200 OK` (`PagedResult<ProductDto>`) |
| 2 | `GET` | `/api/products/{id}` | `200 OK` (`ProductDto`) |
| 3 | `POST` | `/api/products` | `201 Created` + ترويسة `Location` |
| 4 | `PUT` | `/api/products/{id}` | `200 OK` (`ProductDto`) |
| 5 | `DELETE` | `/api/products/{id}` | `204 No Content` |
| 6 | `GET` | `/api/products/{id}/movements` | `200 OK` (`PagedResult<StockMovementDto>`) |
| 7 | `POST` | `/api/stock/receive` | `200 OK` (`StockDocumentResultDto`) |
| 8 | `POST` | `/api/stock/issue` | `200 OK` (`StockDocumentResultDto`) |
| 9 | `POST` | `/api/stock/adjust` | `200 OK` (`StockAdjustResultDto`) |
| 10 | `GET` | `/api/reports/valuation` | `200 OK` (`ValuationReportDto`) |

---

## 4. المجموعات الثماني للاختبار التفصيلي

### المجموعة 1 — التحقق من البناء والتشغيل وتوثيق OpenAPI

| المعرّف | الإجراء / الطلب | النتيجة المتوقعة |
|---|---|---|
| `T1.1` | `dotnet build MiniStock.sln` من داخل `api/` | `0 Warning(s)` و `0 Error(s)` |
| `T1.2` | تشغيل الخادم بـ `dotnet run --project MiniStock.API --launch-profile http --no-build` في الخلفية وانتظار الاستجابة على `http://localhost:5217` | الخادم يعمل ويستجيب بنجاح على `http://localhost:5217` |
| `T1.3` | `GET /openapi/v1.json` | `200 OK`، JSON صالح، وتأكيد وجود جميع المسارات والعمليات العشر (بما فيها `GET/POST/PUT/DELETE` المناسبة لكل مسار) |

---

### المجموعة 2 — فحص البيانات الأولية (قراءة فقط قبل أي تعديل)

| المعرّف | الطلب | النتيجة المتوقعة |
|---|---|---|
| `T2.1` | `GET /api/products?page=1&pageSize=10` | `200 OK`، `totalCount = 10`، `items.length = 10`، `page = 1`، `pageSize = 10` (ملاحظة: التقاط معرّفي `FLR-001` و `OIL-001` من الرد لاستخدامهما لاحقاً) |
| `T2.2` | `GET /api/products?lowStockOnly=true` | `200 OK`، `totalCount = 5`، الأكواد بالضبط: `COF-001`, `MOZ-001`, `OIL-001`, `SLT-001`, `SUG-001`، وجميعها تحمل `isLowStock = true` |
| `T2.3` | `GET /api/products?search=oil` | `200 OK`، `totalCount = 1`، العنصر الوحيد `OIL-001` |
| `T2.4` | `GET /api/products?search=%25` | `200 OK`، `totalCount = 0` (تأكيد تهريب محرف `%` داخل `EF.Functions.Like`) |
| `T2.5` | `GET /api/products?page=-5&pageSize=999` | `200 OK`، `page = 1`، `pageSize = 100` (تأكيد تطبيع الترقيم via `PaginationDefaults.Normalize`) |
| `T2.6` | `GET /api/products/{oilId}/movements?page=1&pageSize=2` | `200 OK`، `totalCount = 3`، `items.length = 2`، `page = 1`، `pageSize = 2`، مرتبة من الأحدث إلى الأقدم (`createdAt` تنازلي ثم `id` تنازلي) |
| `T2.7` | `GET /api/reports/valuation` | `200 OK`، `items.length = 10`، `grandTotal = 5315.00` (حفظ القيمة الأولية كمرجع لمقارنة القاعدة 7 لاحقاً) |

---

### المجموعة 3 — فحص CORS وترويسات الاستجابات الخاطئة

| المعرّف | الطلب والترويسات | النتيجة المتوقعة |
|---|---|---|
| `T3.1` | `OPTIONS /api/products` مع `Origin: http://localhost:4200` و `Access-Control-Request-Method: POST` و `Access-Control-Request-Headers: content-type` | استجابة preflight ناجحة (`204`/`200`) مع وجود `Access-Control-Allow-Origin: http://localhost:4200` |
| `T3.2` | `GET /api/products` مع `Origin: http://evil.example.com` | `200 OK` **بدون** ترويسة `Access-Control-Allow-Origin` |
| `T3.3` | `GET /api/products/abc` مع `Origin: http://localhost:4200` | `400 Bad Request`، `Content-Type` يحتوي `application/problem+json`، وجود `errors.id` و `traceId`، وجود `Access-Control-Allow-Origin: http://localhost:4200`، و `Vary` يحتوي `Origin` |
| `T3.4` | `GET /api/products/99999` مع `Origin: http://localhost:4200` | `404 Not Found`، `application/problem+json`، وجود `traceId`، `Access-Control-Allow-Origin: http://localhost:4200`، و `Vary` يحتوي `Origin` |
| `T3.5` | `POST /api/products` بكود مكرّر (`tst-001` بعد إنشائه في المجموعة 4) مع `Origin: http://localhost:4200` | `409 Conflict`، `application/problem+json`، وجود `traceId`، `Access-Control-Allow-Origin: http://localhost:4200`، و `Vary` يحتوي `Origin` |
| `T3.6` | `POST /api/stock/issue` بكمية تتجاوز الرصيد (مع `Origin: http://localhost:4200` — يُنفّذ ضمن المجموعة 5) | `409 Conflict`، `application/problem+json`، وجود `traceId`، `Access-Control-Allow-Origin: http://localhost:4200`، و `Vary` يحتوي `Origin` |

> ملاحظة: تُنفَّذ `T3.5` فور إنشاء `TST-001` في المجموعة 4، وتُنفَّذ `T3.6` مع حالة نقص الرصيد في المجموعة 5، لكنهما تُرصَدان صراحةً ضمن جدول نتائج CORS.

---

### المجموعة 4 — فحص CRUD ومنع Over-posting والتحقق والحذف

| المعرّف | الطلب | النتيجة المتوقعة |
|---|---|---|
| `T4.1` | `POST /api/products` بجسم: `{"code":"tst-001","name":"Test Item 1","unit":"kg","reorderLevel":2,"quantityOnHand":999,"averageCost":50}` | `201 Created`، وجود ترويسة `Location` تشير إلى `/api/products/{tstId}`، و `code = "TST-001"` (تطبيع للحروف الكبيرة)، `quantityOnHand = 0`، `averageCost = 0`، `isLowStock = true` |
| `T4.2` | تكرار `POST /api/products` بنفس الكود `"tst-001"` مع `Origin: http://localhost:4200` | `409 Conflict` بصيغة `application/problem+json` + ترويسات CORS (`T3.5`) |
| `T4.3` | `POST /api/products` بمدخلات غير صالحة متعددة معاً: `{"code":" ","name":"","unit":"","reorderLevel":-1}` واختبار آخر بـ `reorderLevel = 1.2345` | `400 Bad Request` بصيغة `application/problem+json` مع وجود عدة مفاتيح داخل `errors` دفعةً واحدة (`code`, `name`, `unit`, `reorderLevel`)، ورفض `1.2345` على `reorderLevel` |
| `T4.4` | `PUT /api/products/{tstId}` بجسم يتضمن حقولاً ممنوعة: `{"name":"Test Item Updated","unit":"box","reorderLevel":1.5,"code":"HACK-999","quantityOnHand":500,"averageCost":99}` | `200 OK`، تتغير فقط `name = "Test Item Updated"`, `unit = "box"`, `reorderLevel = 1.5`، ويبقى `code = "TST-001"` و `quantityOnHand = 0` و `averageCost = 0` |
| `T4.5` | `DELETE /api/products/{flrId}` (منتج له حركات فعلية) | `409 Conflict` بصيغة `application/problem+json` |
| `T4.6` | إنشاء منتج مؤقت `TST-DEL` بلا حركات، ثم `DELETE /api/products/{tstDelId}`، ثم `GET /api/products/{tstDelId}` | الإنشاء `201`، الحذف `204 No Content`، والـ `GET` اللاحق `404 Not Found` |
| `T4.7` | `GET /api/products/abc` | `400 Bad Request` بصيغة `application/problem+json` مع `errors.id` |
| `T4.8` | `GET /api/products/99999` و `GET /api/products/99999/movements` | كلاهما `404 Not Found` بصيغة `application/problem+json` |

---

### المجموعة 5 — فحص القواعد الحسابية (الأمثلة 1 إلى 9) وحالات المخزون والأخطاء

قبل الأمثلة 6–8 يتم إنشاء المنتجات الاختبارية: `TST-002` و `TST-003` و `TST-004` عبر `POST /api/products` (بجانب `TST-001` الموجود).

| المعرّف | السيناريو / الطلب | النتيجة المتوقعة |
|---|---|---|
| `T5.1` | **مثال 1:** `Receive` على `TST-001`: `(10 @ 5)` | `200 OK`، `quantityOnHand = 10`، `averageCost = 5`، `movements[0].quantity = 10`، `unitCost = 5`، `type = "Receive"` |
| `T5.2` | **مثال 2:** `Receive` على `TST-001`: `(10 @ 8)` | `200 OK`، `quantityOnHand = 20`، `averageCost = 6.5` |
| `T5.3` | **مثال 3 + Over-posting:** `Issue` على `TST-001`: `(5)` مع تمرير حقل ممنوع `"unitCost": 999` | `200 OK`، `quantityOnHand = 15`، `averageCost = 6.5`، وحركة الصرف `quantity = -5` و `unitCost = 6.5` (وليس `999`) |
| `T5.4` | **مثال 4:** `Issue` على `TST-001`: `(15)` | `200 OK`، `quantityOnHand = 0`، `averageCost = 6.5` (لا يتغير المتوسط عند التصفير) |
| `T5.5` | **مثال 5:** `Receive` على `TST-001`: `(4 @ 10)` | `200 OK`، `quantityOnHand = 4`، `averageCost = 10` (تجاهل `6.5` السابق لأن الرصيد كان `0`) |
| `T5.6` | **مثال 6 (تقريب 4 منازل):** على `TST-002`: `Receive(2 @ 10)` ثم `Receive(1 @ 11)` | `200 OK`، `quantityOnHand = 3`، `averageCost = 10.3333` |
| `T5.7` | **تكرار `ProductId` في نفس المستند:** على `TST-003`، طلب `Receive` واحد بسطرين `(10 @ 5)` ثم `(10 @ 8)` | `200 OK`، `quantityOnHand = 20`، `averageCost = 6.5`، `movements.length = 2` بمعرّفين مختلفين وكلاهما `id > 0`، و `updatedProducts.length = 1` |
| `T5.8` | **مثال 7 (نقص رصيد داخل نفس المنتج):** على `TST-004`، `Receive(10 @ 5)` ثم `Issue` بسطرين `[(TST-004, 6), (TST-004, 6)]` | `409 Conflict` (`application/problem+json`)، بقاء رصيد `TST-004 = 10` وعدم زيادة عدد حركاته |
| `T5.9` | **مثال 8 (All-or-Nothing بين منتجين):** `Issue` بسطرين `[(TST-002, 1), (TST-001, 99)]` مع `Origin: http://localhost:4200` | `409 Conflict` (`application/problem+json` + ترويسات CORS `T3.6`)، بقاء `TST-002 = 3` و `TST-001 = 4` وعدم زيادة عدد الحركات لأي منهما |
| `T5.10` | **مثال 9 (التسوية):** `Adjust` على `TST-001` بـ `countedQuantity = 2` و `reason = "Physical count variance"`، ثم `Adjust` آخر بـ `countedQuantity = 0` و `reason = "Write-off remaining"` | الأول: `200 OK`، `movement.quantity = -2`، `unitCost = 10`، `quantityOnHand = 2`، `averageCost = 10`. الثاني: `200 OK`، `movement.quantity = -2`، `unitCost = 10`، `quantityOnHand = 0`، `averageCost = 10` (المتوسط ثابت) |
| `T5.11` | **منتج غير معروف (`99999`) في `/api/stock/*`:** (أ) `Receive` بسطرين `[(TST-001, 1 @ 10), (99999, 1 @ 10)]`، (ب) `Issue` بسطرين `[(TST-002, 1), (99999, 1)]`، (ج) `Adjust` للمنتج `99999` | الثلاثة `400 Bad Request` (`application/problem+json`)، وبقاء أرصدة `TST-001 = 0` و `TST-002 = 3` وعدم حفظ السطور السليمة |
| `T5.12` | **غياب `countedQuantity` في `Adjust`:** `{"productId": tst1Id, "reason": "Test"}` | `400 Bad Request` مع `errors.countedQuantity` وبقاء رصيد `TST-001 = 0` |
| `T5.13` | **غياب `reason` في `Adjust`:** `{"productId": tst2Id, "countedQuantity": 1}` | `400 Bad Request` مع `errors.reason` وبقاء رصيد `TST-002 = 3` |
| `T5.14` | **فرق صفري في `Adjust`:** `{"productId": tst2Id, "countedQuantity": 3, "reason": "No diff"}` | `400 Bad Request` مع `errors.countedQuantity` (من `ZeroAdjustmentException`) |
| `T5.15` | **`lines` فارغة `[]`:** في `Receive` و `Issue` | كلاهما `400 Bad Request` (`application/problem+json`) |
| `T5.16` | **تجاوز المنازل العشرية:** في `Receive` بـ `quantity = 1.2345` و `unitCost = 1.23456` | `400 Bad Request` (`application/problem+json` مع خطأَي `quantity` و `unitCost`) |
| `T5.17` | **JSON تالف وأنواع خاطئة:** إرسال `"{bad json"`، و `"quantity": "abc"`، و `"quantity": null` على `POST /api/stock/receive` | جميعها `400 Bad Request` بـ `Content-Type: application/problem+json` (عبر `InvalidModelStateResponseFactory`) |

---

### المجموعة 6 — فحص القاعدة 7 (تقريب كل منتج لمنزلتين قبل الجمع في Valuation)

| المعرّف | الإجراء / الطلب | النتيجة المتوقعة |
|---|---|---|
| `T6.1` | تسجيل قيمة `grandTotal` الحالية من `GET /api/reports/valuation` كـ `beforeTotal` | قيمة عشرية مرجعية دقيقة |
| `T6.2` | إنشاء 3 منتجات اختبارية: `RND-1` و `RND-2` و `RND-3` | `201 Created` لكل منها |
| `T6.3` | `Receive` لوحدة واحدة بسعر `1.004` لكل من `RND-1`, `RND-2`, `RND-3` (بحيث `Round(1.004, 2) = 1.00` لكل منتج، بينما `Round(3 * 1.004, 2) = Round(3.012, 2) = 3.01`) | `200 OK`، وبفحص `GET /api/reports/valuation` تكون قيمة كل منتج `1.00`، والزيادة `afterTotal - beforeTotal == 3.00` تحديداً (وليس `3.01`) |

---

### المجموعة 7 — فحص التزامن الفعلي (`BEGIN IMMEDIATE` + `Version`)

| المعرّف | الإجراء / الطلب | النتيجة المتوقعة |
|---|---|---|
| `T7.1` | إنشاء `TST-CONC` ثم `Receive(5 @ 10)`، وحفظ `beforeMovementsCount = 1` | `quantityOnHand = 5`، `totalCount` للحركات = `1` |
| `T7.2` | إطلاق طلبَي `POST /api/stock/issue` متوازيَين فعلياً باستخدام خيطين (`threading.Thread`) وحاجز مزامنة (`threading.Barrier(2)`) يطلب كل منهما `5` وحدات من `TST-CONC` في نفس اللحظة | أحد الطلبين يعيد `200 OK` والآخر يعيد `409 Conflict`، **صفر** أخطاء `500`، الرصيد النهائي لـ `TST-CONC` يساوي `0` (وليس سالباً)، وإجمالي عدد حركات `TST-CONC` يساوي `2` فقط (زيادة `+1` فقط) |

---

### المجموعة 8 — إعادة قاعدة البيانات لحالتها الأولية النظيفة والتحقق النهائي

| المعرّف | الإجراء | النتيجة المتوقعة |
|---|---|---|
| `T8.1` | إيقاف عملية `MiniStock.API` تماماً | تأكيد توقف العملية وعدم استماع المنفذ `5217` |
| `T8.2` | حذف ملفات `api/MiniStock.API/ministock.db` و `ministock.db-wal` و `ministock.db-shm` (إن وُجدت) | حذف نظيف للملفات المؤقتة وقاعدة الاختبار |
| `T8.3` | تشغيل `MiniStock.API` مرة واحدة نظيفة لإعادة تطبيق `InitialCreate` وتفعيل `WAL` وزرع البيانات الأولية | نجاح الإقلاع بدون أخطاء |
| `T8.4` | فحص سريع عبر HTTP: `GET /api/products` (`totalCount = 10`) و `GET /api/products?lowStockOnly=true` (`totalCount = 5`) و `GET /api/reports/valuation` (`grandTotal = 5315.00`) | تطابق كامل مع البيانات الأولية الرسمية |
| `T8.5` | فحص مباشر للقراءة فقط على `ministock.db` عبر Python `sqlite3` (من سكربت `scratch`): التحقق من عدد `Products = 10` و `StockMovements = 17` و `PRAGMA journal_mode` = `wal` | `10` منتجات، `17` حركة، وضع `wal` |
| `T8.6` | إيقاف عملية `MiniStock.API` نهائياً | عدم بقاء أي عملية `MiniStock.API` تعمل في الخلفية |
| `T8.7` | حذف سكربت الاختبار المؤقت (وملف الفحص إن فُصل) من مجلد `scratch` | تأكيد `Test-Path == False` وعدم وجود أي ملف مؤقت داخل `MiniStock/` أو مجلد خاطئ `Projects%20Folder` |

---

## 5. التسليم المتوقع بعد الموافقة والتنفيذ

1. جدول نتائج شامل لكل اختبار من `T1.1` إلى `T8.7` يوضح (المتوقع مقابل الفعلي وحالة `PASS`/`FAIL`).
2. تأكيد نظافة البيئة: حذف ملفات `scratch`، إغلاق الخادم تماماً، وعودة `ministock.db` للحالة الأولية (`10` منتجات، `17` حركة، `5` منخفضة المخزون، إجمالي `5315.00`، وضع `wal`).
3. تحديث `Specket.md` (نقل المهمة `3.4` إلى مكتملة وإغلاق المرحلة الثالثة بالكامل `4/4`) وتحديث `docs/tasks/task-3.4.md` إلى `مكتملة (Completed)`.
4. التوقف التام دون `git commit` ودون الانتقال للمرحلة الرابعة تلقائياً.

---

## 6. نتائج التنفيذ الفعلية (مكتملة)

تم تنفيذ جميع الاختبارات الحية عبر الخادم الفعلي `http://localhost:5217` (باستخدام سكربت Python مؤقت داخل مجلد `scratch` مع دقة `Decimal` كاملة واتصال HTTP مستقل لكل خيط في اختبار التزامن)، ثم أُعيدت قاعدة البيانات `ministock.db` إلى حالتها الأولية النظيفة وأُوقف الخادم وحُذف سكربت الاختبار المؤقت.

### ملاحظة معتمدة (الخيار أ — صفر تعديل على الكود الإنتاجي)
- **غياب ترويسة `Vary: Origin` مع النطاق الواحد في CORS:** وصلت ترويسة `Access-Control-Allow-Origin: http://localhost:4200` بشكل سليم على جميع استجابات الخطأ (`400`, `404`, `409`)، بما في ذلك `T3.3` الذي عاد عبر `InvalidModelStateResponseFactory` دون المرور بـ `ExceptionHandlingMiddleware` أو `Response.Clear()`. سبب غياب `Vary: Origin` هو السلوك القياسي لـ `CorsService` في ASP.NET Core عند ضبط `WithOrigins` على **نطاق واحد فقط** (`["http://localhost:4200"]`). ويبقى `ExceptionHandlingMiddleware` مهيأً لحفظ `Vary` تلقائياً فور إضافة نطاق ثانٍ مستقبلاً.
- **ملاحظة حول `T5.9` (المثال 8):** نجح الاختبار وظيفياً بنسبة 100% (`409 Conflict`، بقاء `TST-002 = 3` و `TST-001 = 4` وعدم تغيّر عدد حركات أي منهما). وقد رُصد كـ `FAIL` في التشغيل الأول فقط لأن السكربت ربط نتيجته برمجياً بنتيجة `T3.6` (شرط `Vary: Origin`).

### جدول ملخص جميع الاختبارات (`T1.1` إلى `T8.7`)

| الرمز | الوصف | المتوقع | الفعلي | الحالة |
|---|---|---|---|---|
| `T1.1` | `dotnet build MiniStock.sln` | `0 Warning(s), 0 Error(s)` | `Build succeeded. 0 Warning(s), 0 Error(s)` | **PASS** |
| `T1.2` | تشغيل الخادم بملف `http` على `:5217` | استجابة جاهزة | Ready on `http://localhost:5217` | **PASS** |
| `T1.3` | `GET /openapi/v1.json` (عدّ العمليات الفعلية) | `200`, `10` عمليات HTTP مطابقة | `200`, `opsCount=10`, `match=True`, `diff=[]` | **PASS** |
| `T2.1` | `GET /api/products?page=1&pageSize=10` | `200`, `totalCount=10`, `items=10` | `200`, `totalCount=10`, `items=10`, `page=1`, `pageSize=10` | **PASS** |
| `T2.2` | `GET /api/products?lowStockOnly=true` | `200`, `5` منتجات منخفضة كلها `isLowStock=true` | `200`, `5` (`COF-001`, `MOZ-001`, `OIL-001`, `SLT-001`, `SUG-001`), `allLow=True` | **PASS** |
| `T2.3` | `GET /api/products?search=oil` | `200`, `totalCount=1`, `OIL-001` | `200`, `totalCount=1`, `['OIL-001']` | **PASS** |
| `T2.4` | `GET /api/products?search=%25` | `200`, `totalCount=0` | `200`, `totalCount=0` | **PASS** |
| `T2.5` | `GET /api/products?page=-5&pageSize=999` | `200`, `page=1`, `pageSize=100` | `200`, `page=1`, `pageSize=100` | **PASS** |
| `T2.6` | `GET /api/products/2/movements?page=1&pageSize=2` | `200`, `totalCount=3`, `len=2`, تنازلي | `200`, `totalCount=3`, `len=2`, `desc=True` | **PASS** |
| `T2.7` | `GET /api/reports/valuation` (الأولي) | `200`, `items=10`, `grandTotal=5315.00` | `200`, `items=10`, `grandTotal=5315.00` | **PASS** |
| `T3.1` | `OPTIONS /api/products` (preflight مسموح) | `200/204`, `ACAO=http://localhost:4200` | `204`, `ACAO=http://localhost:4200` | **PASS** |
| `T3.2` | `GET /api/products` (`Origin` غير مسموح) | `200`, بدون `ACAO` | `200`, `hasACAO=False` | **PASS** |
| `T3.3` | CORS + ProblemDetails على `400` (`/api/products/abc`) | `400`, `problem+json`, `traceId`, `errors.id`, `ACAO`, `Vary` | `400`, `problem+json; charset=utf-8`, `traceId=True`, `errors.id=True`, `ACAO=http://localhost:4200`, `vary=""` | **PASS (ملاحظة CORS)** |
| `T3.4` | CORS + ProblemDetails على `404` (`/api/products/99999`) | `404`, `problem+json`, `traceId`, `ACAO`, `Vary` | `404`, `problem+json`, `traceId=True`, `ACAO=http://localhost:4200`, `vary=""` | **PASS (ملاحظة CORS)** |
| `T3.5` | CORS + ProblemDetails على `409` (تكرار كود `tst-001`) | `409`, `problem+json`, `traceId`, `ACAO`, `Vary` | `409`, `problem+json`, `traceId=True`, `ACAO=http://localhost:4200`, `vary=""` | **PASS (ملاحظة CORS)** |
| `T3.6` | CORS + ProblemDetails على `409` (نقص رصيد — مثال 8) | `409`, `problem+json`, `traceId`, `ACAO`, `Vary` | `409`, `problem+json`, `traceId=True`, `ACAO=http://localhost:4200`, `vary=""` | **PASS (ملاحظة CORS)** |
| `T4.1` | `POST /api/products` (`tst-001` + حقول ممنوعة) | `201`, `Location` تنتهي بـ `/api/products/{id}`, `TST-001`, `0`/`0` | `201`, `http://localhost:5217/api/products/11`, `TST-001`, `qty=0`, `avg=0` | **PASS** |
| `T4.2` | تكرار `POST /api/products` (`tst-001`) | `409 problem+json` | `409`, `application/problem+json` | **PASS** |
| `T4.3` | `POST` غير صالح (حقول متعددة + `reorderLevel=1.2345`) | `400` بمفاتيح متعددة + `reorderLevel` | `(a) 400 ['code','name','reorderLevel','unit']`؛ `(b) 400 ['reorderLevel']` | **PASS** |
| `T4.4` | `PUT /api/products/11` (منع Over-posting) | `200`، تحديث `name/unit/reorderLevel` فقط | `200`, `code=TST-001`, `name=Test Item Updated`, `unit=box`, `reorder=1.5`, `qty=0.0`, `avg=0.0` | **PASS** |
| `T4.5` | `DELETE /api/products/1` (`FLR-001` بحركات) | `409 problem+json` | `409`, `application/problem+json` | **PASS** |
| `T4.6` | إنشاء `TST-DEL` → حذف → `GET` | `201 → 204 → 404` | `201 → 204 → 404` | **PASS** |
| `T4.7` | `GET /api/products/abc` | `400 problem+json` مع `errors.id` | `400`, `application/problem+json; charset=utf-8`, `['id']` | **PASS** |
| `T4.8` | `GET /api/products/99999` و `/movements` | `404 problem+json` لكليهما | `404` (`problem+json`) و `404` (`problem+json`) | **PASS** |
| `T5.1` | مثال 1: `Receive(10 @ 5)` على `TST-001` | `200`, `qty=10`, `avg=5`, `mv=+10 @ 5` | `200`, `qty=10.0`, `avg=5`, `mv=10 @ 5 (Receive)` | **PASS** |
| `T5.2` | مثال 2: `Receive(10 @ 8)` على `TST-001` | `200`, `qty=20`, `avg=6.5` | `200`, `qty=20.0`, `avg=6.5` | **PASS** |
| `T5.3` | مثال 3 + Over-posting: `Issue(5, unitCost=999)` | `200`, `qty=15`, `avg=6.5`, `mv=-5 @ 6.5` | `200`, `qty=15.0`, `avg=6.5`, `mv=-5 @ 6.5` | **PASS** |
| `T5.4` | مثال 4: `Issue(15)` حتى الصفر | `200`, `qty=0`, `avg=6.5` | `200`, `qty=0.0`, `avg=6.5` | **PASS** |
| `T5.5` | مثال 5: `Receive(4 @ 10)` بعد الصفر | `200`, `qty=4`, `avg=10` | `200`, `qty=4.0`, `avg=10` | **PASS** |
| `T5.6` | مثال 6: تقريب 4 منازل على `TST-002` (`2@10 + 1@11`) | `200`, `qty=3`, `avg=10.3333` | `200`, `qty=3.0`, `avg=10.3333` | **PASS** |
| `T5.7` | تكرار `ProductId` في `Receive` واحد (`TST-003`) | `200`, `qty=20`, `avg=6.5`, حركتان مختلفتان، `updatedProducts=1` | `200`, `qty=20.0`, `avg=6.5`, `mvIds=[25, 26]`, `updatedCount=1` | **PASS** |
| `T5.8` | مثال 7 على منتج مستقل `TST-004`: `Issue([6,6])` على `10` | `409`, `qty=10`, `movs=1` | `409`, `qty=10.0`, `movs=1` | **PASS** |
| `T5.9` | مثال 8: `Issue([(TST-002,1),(TST-001,99)])` | `409`, `TST-002=3`, `TST-001=4`, ثبات الحركات | `409`, `tst2=3.0 (2→2)`, `tst1=4.0 (5→5)` (رُبط في السكربت بشرط `Vary` في `T3.6`) | **PASS (وظيفياً — ملاحظة `T3.6`)** |
| `T5.10` | مثال 9: `Adjust` على `TST-001` (`4 → 2 → 0`) | `200/200`, `mv=-2@10` مرتين، `qty=0`, `avg=10` | `a1=(200, -2.0@10.0, qty=2, avg=10.0)`؛ `a2=(200, -2.0@10.0, qty=0, avg=10.0)` | **PASS** |
| `T5.11` | منتج غير معروف `99999` في `receive/issue/adjust` | `400/400/400`, `TST-001=0`, `TST-002=3` | `400/400/400`, `tst1=0.0`, `tst2=3.0` | **PASS** |
| `T5.12` | `Adjust` مع غياب `countedQuantity` | `400 errors.countedQuantity`, `TST-001=0` | `400`, `['countedQuantity']`, `tst1=0.0` | **PASS** |
| `T5.13` | `Adjust` مع غياب `reason` | `400 errors.reason`, `TST-002=3` | `400`, `['reason']`, `tst2=3.0` | **PASS** |
| `T5.14` | `Adjust` بفرق صفري على `TST-002` | `400 errors.countedQuantity` | `400`, `['countedQuantity']` | **PASS** |
| `T5.15` | `lines: []` في `receive` و `issue` | `400 / 400` | `400 / 400` | **PASS** |
| `T5.16` | تجاوز المنازل العشرية (`1.2345`, `1.23456`) | `400` على الحقلين | `400`, `['lines[0].quantity', 'lines[0].unitCost']` | **PASS** |
| `T5.17` | JSON تالف / `"abc"` / `null` (بدون بادئة `"$."`) | كلها `400 problem+json` بلا `"$."` | `malformed: ['body','request']`; `abc/null: ['lines[0].quantity','request']`, كلها `noDollar=True` | **PASS** |
| `T6.1` | قراءة `beforeTotal` من التقييم | قيمة مرجعية عشرية | `beforeTotal=5526.00` | **PASS** |
| `T6.2` | إنشاء `RND-1`, `RND-2`, `RND-3` | `201, 201, 201` | `[201, 201, 201]` | **PASS** |
| `T6.3` | القاعدة 7: `3 × (1 @ 1.004)` تقريب قبل الجمع | كل منتج `1.00`، والزيادة `+3.00` | `vals={1.00, 1.00, 1.00}`, `5526.00 → 5529.00`, `delta=3.00` | **PASS** |
| `T7.1` | تجهيز `TST-CONC` بـ `Receive(5 @ 10)` | `201, 200, movs=1` | `create=201`, `receive=200`, `movs=1` | **PASS** |
| `T7.2` | صرفَين متوازيَين `Issue(5)` عبر `Barrier(2)` | `[200, 409]`, `qty=0`, `movs=2` | `statuses=[200, 409]`, `qty=0.0`, `movs=2` | **PASS** |
| `T8.1` | التحقق من توقف الخادم قبل حذف القاعدة | إغلاق منفذ `5217` | `portClosed=True` | **PASS** |
| `T8.2` | حذف `ministock.db` / `-wal` / `-shm` | حذف الكل | `removed=['ministock.db','ministock.db-wal','ministock.db-shm']`, `remaining=[]` | **PASS** |
| `T8.3` | إعادة تشغيل نظيفة للخادم | جاهز على `:5217` | `Ready on :5217` | **PASS** |
| `T8.4` | فحص HTTP للبيانات الأولية النظيفة | `10` منتجات، `5` منخفضة، `5315.00` | `totalCount=10`, `low=5`, `grandTotal=5315.00` | **PASS** |
| `T8.5` | فحص SQLite المباشر (قراءة فقط) | `Products=10`, `StockMovements=17`, `wal` | `Products=10`, `StockMovements=17`, `journal_mode=wal` | **PASS** |
| `T8.6` | إيقاف الخادم نهائياً | إغلاق منفذ `5217` | `stopped=True` | **PASS** |
| `T8.7` | حذف `run_task34_tests.py` والتحقق من نظافة البيئة | غياب السكربت والعمليات و`Projects%20Folder` | تأكيد `False` للسكربت وللعمليات ولـ `Projects%20Folder` | **PASS** |

### حالة الإغلاق
- لا توجد أي عملية `MiniStock.API` تعمل في الخلفية.
- تم حذف `run_task34_tests.py` من مجلد `scratch`.
- قاعدة البيانات `api/MiniStock.API/ministock.db` عادت إلى حالتها الأولية النظيفة (`10` منتجات، `17` حركة، `5` منخفضة المخزون، إجمالي `5315.00`، وضع `wal`).
- لم يُجرَ أي تعديل على ملفات الكود الإنتاجي أو تنفيذ `git commit`.
