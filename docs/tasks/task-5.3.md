# المهمة 5.3 — خطة بناء شاشات الاستلام/الصرف الموحّدة وسجل الحركات وتقرير التقييم المالي

**الحالة:** مكتملة (Completed) — باعتماد القرارَين والملاحظات الوقائية  
**المرحلة:** الخامسة (الواجهة الأمامية — Angular 22 Standalone) — المهمة 3 من 4  
**النطاق:** `web/src/` و`docs/tasks/` و`Specket.md` فقط (ممنوع لمس `api/` أو `ministock.db` أو إضافة حزم npm خارجية أو استخدام `HttpClient` داخل المكوّنات).

---

## 1. نتائج الفحص المسبق (قراءة فقط)

| الملف | ما سنعيد استخدامه / ما يحتاج توسيعاً بسيطاً |
|---|---|
| `core/utils/decimal.util.ts` | يوفّر `toPlainDecimalString`, `countDecimalPlaces`, `roundQuantityForDisplay`, `formatQuantity` (≤3), `formatCost` (≤4), `formatSignedQuantity`. سنضيف `formatCurrency(value)` (منزلتان ثابتتان `en-US` مع تحويل `-0` إلى `0.00`) و`formatDateTime(isoUtc, lang)` لتنسيق توقيت الحركات. |
| `core/validators/stock.validators.ts` | يوفّر `nonBlankMaxLengthValidator`, `decimalPlacesValidator`, `nonNegativeNumberValidator`. سنضيف `positiveNumberValidator()` (`> 0`، خطأ `notPositive`) و`optionalTrimmedMaxLengthValidator(maxLength)` للمرجع الاختياري (≤100 بعد `trim()`). |
| `core/validators/form-errors.util.ts` | سنضيف دعم `notPositive` في `clientErrorMessage`. كما أن `getServerFieldErrors` يطابق `lastSegment` (مناسب للنماذج المسطحة فقط)، لذلك سنضيف دالة تحليل لمفاتيح أخطاء السطور المفهرسة (`lines[i].field`) لربطها بمعرّف سطر ثابت (`rowId`) داخل شاشة الاستلام/الصرف حتى لا تختلط الأخطاء عند حذف سطر. |
| `core/services/stock-api.service.ts` | جاهز بالكامل (`receive`, `issue`, `adjust`) دون أي تعديل. |
| `core/services/reports-api.service.ts` | جاهز بالكامل (`getValuation`) دون أي تعديل. |
| `core/services/products-api.service.ts` | جاهز بالكامل (`getPaged`, `getMovements`) دون أي تعديل. |
| `core/services/translations.ts` | المفاتيح المؤقتة `readyBadge`, `receivePageDesc`, `issuePageDesc`, `movementsPageDesc`, `valuationPageDesc` تُستخدم حالياً في الصفحات المؤقتة الثلاث فقط، وسيتم فحصها وحذف غير المستخدم بعد الاستبدال. |
| `styles.css` | يضم الألوان `--color-receive`, `--color-issue`, `--color-adjust` وأنماط الأزرار والجداول والنماذج والترقيم. سنضيف الأنماط المشتركة الجديدة (شارات الحركات، بطاقات الملخص، سطور `FormArray`، صف تذييل `tfoot`) داخل `styles.css` لإبقاء أنماط كل مكوّن تحت ميزانية `anyComponentStyle` (`4kB`). |

---

## 2. قراران سريعان بانتظار موافقتك

1. **القرار 1 — معالجة `totalCount > 100` في قائمة اختيار المنتجات (شاشتا الاستلام/الصرف والحركات):**
   - **الموصى به:** جلب أول `100` منتج بطلب واحد (`getPaged({ page: 1, pageSize: 100 })`) وعرض تنبيه كهرماني واضح إذا كان `totalCount > 100` يفيد بعرض أول 100 منتج (سريع وخفيف ويلتزم بعدم تحميل جداول ضخمة في الذاكرة دون تعقيد).
2. **القرار 2 — معالجة معرّف غير رقمي في رابط `/products/abc/movements`:**
   - **الموصى به:** التحقق من المعرّف في `paramMap` (`^\d+$` و`> 0`) لعرض حالة خطأ واضحة فوراً مع زر العودة إلى `/movements` لاختيار منتج، بينما المعرّف الرقمي غير الموجود (`/products/99999/movements`) يُرسَل إلى الخادم وتُعرض رسالة `404` و`traceId` الفعلية من الخادم.

---

## 3. خطة الشاشات الثلاث والتوسيعات المشتركة

### أ) توسيعات صغيرة في `core/`
- `core/utils/decimal.util.ts`:
  - `formatCurrency(value)`: منزلتان عشريتان ثابتتان (`en-US`، تحويل `-0` إلى `0.00`).
  - `formatDateTime(isoUtc, lang)`: تنسيق تاريخ ووقت UTC واضح باللغتين (`Intl.DateTimeFormat`).
- `core/validators/stock.validators.ts`:
  - `positiveNumberValidator()`: يرفض `<= 0` بخطأ `notPositive` وغير الرقمي بـ `number`.
  - `optionalTrimmedMaxLengthValidator(maxLength)`: يسمح بالفارغ والمسافات ويرفض فقط إذا تجاوز `maxLength` بعد `trim()`.
- `core/validators/form-errors.util.ts`:
  - دعم `notPositive` في `clientErrorMessage`.
  - دالة `parseLineErrorKey(key)` لتحليل مفاتيح مثل `lines[0].quantity` إلى `{ index, field }`.

### ب) شاشة الاستلام والصرف الموحّدة (`features/stock/stock-operation-page.component.ts / .html / .css`)
- **تفاعلية الوضع (`ActivatedRoute.data`):** قراءة `mode` (`'receive' | 'issue'`) بشكل تفاعلي عبر `route.data` + `distinctUntilChanged` + `takeUntilDestroyed` (وليس `snapshot`). عند التبديل بين `/stock/receive` و`/stock/issue` يُعاد تهيئة النموذج وأخطاء الخادم و`lastResult` وتُبنى الحقول المناسبة للوضع الجديد.
- **قائمة المنتجات:** تحميل عبر `ProductsApiService.getPaged({ page: 1, pageSize: 100 })` مع حالات Loading/Error وزر إعادة المحاولة وتنبيه `totalCount > 100`.
- **النموذج (`Reactive Form`):**
  - `reference`: اختياري، ≤100 حرف بعد `trim()`، يُرسل `null` إذا كان فارغاً.
  - `lines`: `FormArray` يبدأ بسطر واحد، مع أزرار إضافة/حذف سطر وتعطيل الحذف عند بقاء سطر واحد فقط.
  - لكل سطر `rowId` ثابت (لـ `track` في `@for` ولربط أخطاء الخادم بأمان):
    - `productId`: مطلوب (`> 0`).
    - `quantity`: مطلوب، `> 0`، ≤3 منازل عشرية (`type="number" step="any"`).
    - `unitCost`: موجود **في وضع `receive` فقط** (مطلوب، `> 0`، ≤4 منازل عشرية، `step="any"`). **في وضع `issue` لا يوجد `unitCost` لا في القالب ولا في `FormGroup` ولا في الحمولة المُرسَلة إلى `POST /api/stock/issue`.**
- **معلومات مساعدة للمنتج المختار:** عرض الرصيد المتاح والوحدة ومتوسط التكلفة الحالي بجانب السطر.
- **معالجة أخطاء الخادم بدقة:**
  - أخطاء `400`: ربط `reference` و`lines` العامة + ربط `lines[i].productId/quantity/unitCost` بـ **`rowId`** (بحيث لا تختلط رسائل الأخطاء عند حذف سطر، وتُمسح رسالة الحقل تلقائياً عند تغيير قيمته).
  - خطأ `409 Conflict` (نقص الرصيد — All-or-Nothing): شريط خطأ بارز برسالة الخادم و`traceId` مع **عدم مسح السطور المدخلة** ليتمكن المستخدم من التعديل وإعادة الإرسال فوراً.
- **منع الإرسال المزدوج:** `isSubmitting` signal يعطّل الإرسال وإضافة/حذف السطور أثناء تنفيذ الطلب.
- **عند النجاح:** بطاقة ملخص المستند المنجز (عدد الحركات والأرصدة المحدّثة + روابط سريعة لسجل حركات المنتج وتقرير التقييم) + إشعار `NotificationService.success` + تحديث أرصدة قائمة المنتجات المحلية + إعادة تهيئة النموذج لسطر جديد.

### ج) شاشة سجل الحركات (`features/movements/movements-page.component.ts / .html / .css`)
- **تفاعلية المسار (`ActivatedRoute.paramMap`):** قراءة `id` تفاعلياً (`distinctUntilChanged` + `takeUntilDestroyed`) لدعم `/movements` و`/products/:id/movements` والانتقال المباشر بين منتجات مختلفة.
- **قائمة اختيار المنتج:** تحميل عبر `ProductsApiService.getPaged({ page: 1, pageSize: 100 })` (مع تنبيه `totalCount > 100`)، وعند التغيير يُستدعى `Router.navigate(['/products', id, 'movements'])` مع إعادة `page` إلى `1`.
- **الحالات الخاصة:**
  - معرّف غير رقمي → حالة خطأ واضحة وزر العودة إلى `/movements`.
  - معرّف رقمي غير موجود (`404` من `getMovements`) → عرض رسالة الخادم و`traceId` وزر العودة لاختيار منتج.
  - عدم اختيار منتج (`/movements`) → حالة إرشادية لطيفة تطلب اختيار منتج.
- **جدول الحركات (الأحدث أولاً):** التاريخ/الوقت، النوع (شارات مميّزة بصرياً: `Receive` أخضر، `Issue` كهرماني، `Adjust` نيلي)، الكمية الموقّعة (`+` / `-`)، تكلفة الوحدة (≤4 منازل)، المرجع (`—` عند الغياب)، وسبب التسوية (`—` عند الغياب).
- **الترقيم والحالات:** `pageSize: 5/10/20/50` (افتراضي `10`، `totalPages = Math.max(1, Math.ceil(totalCount / pageSize))`)، تدفّق `Subject` → `switchMap` مع `catchError` داخله وضبط `loading.set(false)` داخل `tap`/`catchError` فقط.

### د) شاشة تقرير التقييم المالي (`features/valuation/valuation-page.component.ts / .html / .css`)
- استدعاء `ReportsApiService.getValuation()` عند فتح الصفحة وعند الضغط على زر «تحديث» عبر `Subject` → `switchMap`.
- **بطاقة ملخص بارزة:** الإجمالي الكلي بمنزلتين ثابتتين (`formatCurrency`)، عدد الأصناف، وتوضيح القاعدة `7` (تُقرّب قيمة كل منتج لمنزلتين بأسلوب `AwayFromZero` قبل الجمع).
- **جدول التقييم:** الكود، الاسم، الوحدة، الكمية (≤3 منازل)، متوسط التكلفة (≤4 منازل)، القيمة المالية (منزلتان ثابتتان مثل `10.00`)، وصف تذييل `<tfoot>` يعرض الإجمالي الكلي.
- **الحالات:** Loading / Empty / Error (مع `traceId` وزر إعادة المحاولة).

### هـ) الترجمة وتنظيف المفاتيح المؤقتة و`styles.css`
- إضافة جميع مفاتيح الشاشات الثلاث باللغتين `ar` و`en` داخل `core/services/translations.ts`.
- بعد استبدال الصفحات المؤقتة الثلاث، فحص `web/src/` وحذف المفاتيح غير المستخدمة فعلياً (`readyBadge`, `receivePageDesc`, `issuePageDesc`, `movementsPageDesc`, `valuationPageDesc`).
- إضافة الأنماط المشتركة في `styles.css` (شارات أنواع الحركات، بطاقات الملخص KPI، سطور `FormArray`، صف تذييل `<tfoot>`).

---

## 4. الضوابط والتحقق والتسليم بعد الموافقة

- لا `HttpClient` داخل أي مكوّن؛ كل الطلبات عبر `ProductsApiService` و`StockApiService` و`ReportsApiService`.
- لا حزم npm جديدة، ولا تعديل أي ملف داخل `api/` أو `ministock.db` (عرض حجمها وتاريخ تعديلها قبل وبعد).
- تعليقات عربية واضحة ومفصلة بدون تعليقات مزدحمة على أسطر `import`.
- التحقق من المسار `"Projects Folder"` وعدم وجود `Projects%20Folder`.
- تشغيل `npm run build` داخل `web/` (`0 Errors`، `0 Warnings` بما فيها ميزانيات CSS/Bundle).
- عرض شجرة الملفات الجديدة/المعدّلة ومخرج `npm run build` وملخص أهم المعالجات.
- تحديث `Specket.md` (نقل `5.3` إلى مكتملة ضمن المرحلة الخامسة `3/4`) و`docs/tasks/task-5.3.md` إلى `مكتملة (Completed)`، ثم التوقف التام بدون `git commit` وبدون الانتقال للمهمة `5.4`.

---

## 5. نتائج التنفيذ والتحقق (مكتملة)

- تم توسيع الأدوات المشتركة:
  - `core/utils/decimal.util.ts`: إضافة `formatCurrency` (منزلتان ثابتتان `en-US` مع تحويل `-0` إلى `0.00`) و`formatDateTime` (إضافة `"Z"` عند غياب رمز المنطقة الزمنية لتجنب تفسير UTC بالتوقيت المحلي).
  - `core/validators/stock.validators.ts`: إضافة `positiveNumberValidator()` (`> 0`) و`optionalTrimmedMaxLengthValidator(100)`.
  - `core/validators/form-errors.util.ts`: دعم `notPositive`، وإضافة `getExactServerFieldErrors` و`parseLineErrorKey`.
- تم بناء الشاشات الثلاث كاملةً واستبدال الصفحات المؤقتة:
  - `features/stock/stock-operation-page.component.ts / .html / .css`: قراءة `mode` تفاعلياً من `ActivatedRoute.data`، قائمة منتجات `pageSize: 100` مع تنبيه `totalCount > 100`، `FormArray` بـ `rowId` ثابت و`[ngValue]`، إزالة `unitCost` تماماً في وضع `issue`، ربط أخطاء `lines[i].field` بـ `rowId` ومسحها عند تعديل الحقل، حفظ السطور عند `409`، تحديث الأرصدة المحلية من `result.updatedProducts`، وإبقاء ملخص `lastResult` ظاهراً مع زر إغلاق.
  - `features/movements/movements-page.component.ts / .html / .css`: قراءة `id` تفاعلياً من `paramMap`، التحقق من `^\d+$` و`Number.isSafeInteger(id) && id > 0`، تمرير المعرّفات الرقمية غير الموجودة للخادم لإظهار `404` و`traceId`، مسح الحركات وإعادة `page` إلى `1` عند تغيير المنتج، دعم عرض منتج صالح خارج أول `100` عبر بيانات الحركات، شارات بصرية مميّزة للأنواع الثلاثة، وضبط `loading.set(false)` داخل `tap`/`catchError` فقط.
  - `features/valuation/valuation-page.component.ts / .html / .css`: بطاقة الإجمالي الكلي وعدد الأصناف وتوضيح القاعدة `7`، جدول بقيم ثابتة من منزلتين وصف تذييل `<tfoot>`، وزر «تحديث».
- تم تحديث `translations.ts` (إضافة مفاتيح الشاشات الثلاث وحذف المفاتيح المؤقتة `readyBadge`, `receivePageDesc`, `issuePageDesc`, `movementsPageDesc`, `valuationPageDesc` — `0` مراجع يتيمة) و`styles.css` (أنماط الشارات وبطاقات KPI والملخص وسطـور `FormArray` و`tfoot`).
- **مخرج `npm run build`:** **`0 Errors`، `0 Warnings` (لا تحذيرات ميزانية CSS أو Bundle)** — `Initial total: 307.75 kB` (`82.61 kB` transfer).
- **فحوص النظافة وعدم المساس بالخلفية:**
  - `Projects%20Folder exists: False`
  - لا يوجد أي استخدام فعلي لـ `HttpClient` داخل `features/` أو `shared/`.
  - `Removed key matches: 0`
  - `api/MiniStock.API/ministock.db` قبل: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z`
  - `api/MiniStock.API/ministock.db` بعد: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z` (مطابقة تامة).
- لم يُعدَّل أي ملف داخل `api/`، ولم يُنفّذ `git commit`.
