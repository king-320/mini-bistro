# المهمة 5.2 — خطة بناء شاشة المنتجات الكاملة (`/products`)

**الحالة:** مكتملة (Completed) — باعتماد القرارات الخمسة والملاحظات الوقائية  
**المرحلة:** الخامسة (الواجهة الأمامية — Angular 22 Standalone) — المهمة 2 من 4  
**النطاق:** `web/src/` و `docs/tasks/` و `Specket.md` فقط (ممنوع لمس `api/` أو `ministock.db` أو إضافة حزم npm).

---

## 1. نتائج الفحص المسبق (قراءة فقط)

| الملف | ما سنعيد استخدامه / ما يجب الانتباه له |
|---|---|
| `core/services/i18n.service.ts` | `t(key)` يعيد نصاً ثابتاً فقط (بدون معاملات)؛ سنضيف دالة صغيرة `tf(key, ...args)` تستبدل `{0}` و`{1}` لرسائل مثل «حذف المنتج {0}». كذلك `lang()` و`isRtl()` جاهزتان. |
| `core/services/translations.ts` | القاموس `as const` بنوع `TranslationKey` مشتق من `ar`؛ أي مفتاح يُضاف لـ `ar` يجب أن يُضاف لـ `en` وإلا فشل البناء (حماية مفيدة). مفاتيح `productsPageDesc` و`readyBadge` المؤقتة ستُحذف/تُستبدل. |
| `core/services/notification.service.ts` | `success()` / `error()` جاهزتان لإشعارات النجاح بعد الحفظ/الحذف/الجرد، مع إلغاء `clearTimeout` عند الإغلاق. |
| `core/services/stock-api.service.ts` | `adjust(request)` يعيد `StockAdjustResultDto` وسيُستخدم في نافذة الجرد دون أي `HttpClient` في المكوّنات. |
| `core/services/products-api.service.ts` | `getPaged/create/update/delete` جاهزة؛ `getPaged` تُرسل `search` بعد `trim()` و`lowStockOnly` عند `true` فقط. |
| `features/products/products-page.component.ts` | Placeholder سيُستبدل بالكامل (مع ملفات `.html` و`.css` منفصلة). |
| `styles.css` | يحوي المتغيرات (`--color-*`, `--radius-*`, `--shadow-*`) و`.page-card/.page-header/.page-title/.status-pill`. **تنبيه ميزانية:** `anyComponentStyle` تحذير عند 4kB وخطأ عند 8kB، لذا ستوضع أنماط الأزرار والجداول والنماذج والنوافذ **المشتركة** في `styles.css` (قابلة لإعادة الاستخدام في 5.3) وتبقى أنماط كل مكوّن صغيرة. |

**مطابقة عقود الخادم (للتحقق):** حدود الأطوال `Code ≤ 50` و`Name ≤ 150` و`Unit ≤ 30` و`Reason ≤ 250`؛ الكمية حتى 3 منازل؛ رسائل الخادم تأتي في `errors` بمفاتيح camelCase (`code`, `name`, `unit`, `reorderLevel`, `countedQuantity`, `reason`)؛ `409` عند تكرار الكود وعند حذف منتج بحركات؛ `400` لفرق جرد صفري على المفتاح `countedQuantity`.

---

## 2. القرارات التصميمية (بانتظار موافقتك)

1. **فرق الجرد الصفري (طلبتَ توضيحه):**
   - **الموصى به:** عدم منع الإرسال من العميل؛ تُعرض معاينة الفرق بلون محايد مع تنبيه كهرماني «لا يوجد فرق — سيرفض الخادم التسوية»، ويُرسل الطلب عند الضغط فتظهر رسالة `400` الحقيقية من الخادم تحت حقل `countedQuantity`. بذلك يبقى الخادم مصدر الحقيقة الوحيد (القاعدة 4) ولا تُخفى رسالته.
   - البديل: تعطيل زر الحفظ عند الفرق الصفري (أسرع للمستخدم لكنه يخفي رسالة الخادم).
2. **تنسيق الأرقام:** أرقام لاتينية (`en-US`) في اللغتين لتطابق قيم الـ API ولتجنب اختلاط الأرقام العربية-الهندية في الإدخال؛ الكميات حتى 3 منازل والتكاليف حتى 4 منازل بدون أصفار لاحقة (`Intl.NumberFormat` عبر دالة مساعدة `formatQuantity/formatCost`، بدون حزم).
3. **النوافذ المنبثقة:** مكوّن مظلة مشترك `ModalShellComponent` (طبقة تعتيم + `role="dialog"` + `aria-modal` + إغلاق بـ `Esc`/النقر على الخلفية ما لم يكن `busy`) تستخدمه النوافذ الثلاث الآن وشاشات 5.3 لاحقاً — بدون مكتبات.
4. **أسلوب تدفّق البيانات:** `Subject<ProductQueryParameters>` واحد يغذّي `switchMap` إلى `ProductsApiService.getPaged` مع `catchError` **داخل** `switchMap` (حتى لا ينتهي التدفق بعد أول خطأ) و`takeUntilDestroyed()`؛ مربع البحث `FormControl` يمرّ عبر `debounceTime(300)` + `map(trim)` + `distinctUntilChanged()` ثم يعيد الصفحة إلى 1. لا `subscribe` متداخلة إطلاقاً.
5. **تحقق الأرقام:** حقول الأرقام `type="number"` مع `step="any"` كما طلبت؛ ولأن قيمة الحقل تصل كـ `number` (ويُطبع `1e-5` علمياً) سنحوّلها داخل المدقّق إلى نص عشري كامل بدالة `toPlainDecimalString` (توسيع الصيغة العلمية وحذف الأصفار اللاحقة) قبل عدّ المنازل — فلا تظهر أخطاء الفاصلة العائمة ويُقبل `2.5000`.

---

## 3. الملفات المخطط إنشاؤها/تعديلها (داخل `web/src/app/`)

### أ) أدوات مشتركة (`core/validators/` و`core/utils/`)
- `core/validators/stock.validators.ts`:
  - `nonBlankMaxLengthValidator(maxLength)` ← خطأ `blank` أو `maxlength` (بعد `trim()`).
  - `decimalPlacesValidator(maxDecimals)` ← خطأ `decimalPlaces` مع تمرير `max` للرسالة.
  - `nonNegativeNumberValidator()` ← خطأ `negative`؛ وقيمة غير رقمية/`NaN` ← `number`.
  - (القيمة الفارغة تُترك لـ `Validators.required`).
- `core/utils/decimal.util.ts`: `toPlainDecimalString`, `countDecimalPlaces`, `formatQuantity` (≤3)، `formatCost` (≤4)، `formatSignedQuantity` للفرق.
- `core/validators/form-errors.util.ts`: `getServerFieldErrors(apiError, field)` (بحث غير حساس لحالة الأحرف في `ApiError.errors` مع دعم مفاتيح مثل `lines[0].quantity` بمطابقة آخر مقطع)، و`applyServerErrors(form, apiError)` ويضبط خطأ `server` على الحقول المطابقة، و`fieldErrorMessage(control, serverMessages, i18n)` لتوحيد نص الرسالة.

### ب) مكوّنات مشتركة (`shared/ui/`)
- `shared/ui/modal-shell.component.ts`: إطار النافذة (عنوان، محتوى `ng-content`، مدخل `busy`، مخرج `closed`، إغلاق بـ `Esc`).
- `shared/ui/form-field-error.component.ts` (اختياري صغير): يعرض رسائل العميل + رسائل الخادم تحت الحقل.

### ج) شاشة المنتجات (`features/products/`)
- `products-page.component.ts / .html / .css`: الحالة بـ Signals (`items`, `totalCount`, `page`, `pageSize`, `search`, `lowStockOnly`, `loading`, `error`)، و`totalPages = computed(max(1, ceil(total/pageSize)))` ونطاق العرض `from–to`، و`hasActiveFilters` لزر «مسح الفلاتر»، وحالات Loading/Empty/Error (رسالة + `traceId` + «إعادة المحاولة»).
- أعمدة الجدول: الكود، الاسم، الوحدة، حد الطلب، الرصيد، متوسط التكلفة، الحالة (شارة «منخفض/Low»)، الإجراءات (جرد، الحركات عبر `routerLink` إلى `/products/:id/movements`، تعديل، حذف). الجدول داخل حاوية `overflow-x: auto`.
- حجم الصفحة `5/10/20/50` (افتراضي 10) وإعادة الصفحة إلى 1 عند تغيير البحث أو الفلتر أو الحجم.
- بعد حذف آخر عنصر في صفحة > 1 ترجع الشاشة تلقائياً للصفحة السابقة قبل إعادة التحميل.
- `components/product-form-modal.component.ts`: وضعان `create/edit`؛ في `create`: `code` (يُحوَّل عرضاً لأحرف كبيرة ويُقص — يطابق `Trim().ToUpperInvariant()` في الخادم) و`name` و`unit` و`reorderLevel`؛ في `edit`: `code` للقراءة فقط ولا يدخل في `UpdateProductRequest`. `isSubmitting` signal يمنع الإرسال المزدوج والإغلاق أثناء الحفظ، وشريط خطأ عام لـ `409` وأخطاء الحقول من `errors`.
- `components/adjust-stock-modal.component.ts`: بطاقة بيانات المنتج (الكود، الاسم، الوحدة، الرصيد المسجّل، متوسط التكلفة مع ملاحظة «لا يتغير بالتسوية»)؛ `countedQuantity` يبدأ `null` (مطلوب، `≥ 0`، ≤3 منازل)، و`reason` (مطلوب بعد trim، ≤250)؛ معاينة حية للفرق عبر `toSignal(valueChanges)` + `computed` (فائض/عجز/لا فرق)؛ يستدعي `StockApiService.adjust`.
- `components/delete-product-modal.component.ts`: نافذة تأكيد باسم وكود المنتج؛ تبقى مفتوحة عند `409` وتعرض رسالة الخادم و`traceId`.

### د) تعديل ملفات قائمة
- `core/services/translations.ts`: إضافة كل مفاتيح الشاشة والنوافذ ورسائل التحقق (`ar` و`en`) وحذف المفتاحين المؤقتين.
- `core/services/i18n.service.ts`: إضافة `tf(key, ...args)` فقط.
- `styles.css`: أنماط مشتركة (`.btn*`, `.table*`, `.form-*`, `.badge*`, `.modal*`, `.pagination`, `.alert*`, `.spinner`) بالخواص المنطقية.

---

## 4. الضوابط
- لا `HttpClient` في أي مكوّن؛ كل الطلبات عبر `ProductsApiService` و`StockApiService`.
- كل الاشتراكات إما `takeUntilDestroyed()` أو `toSignal` أو طلبات منفردة تنتهي بنفسها داخل `switchMap`/`exhaustMap` (الإرسال عبر `exhaustMap`/حارس `isSubmitting`).
- تعليقات عربية مفصلة على كل مكوّن ودالة وقاعدة تحقق، بدون تعليقات على أسطر `import`.
- لا حزم npm جديدة ولا لمس لـ `api/` أو `ministock.db` (يُعرض حجمها وتاريخها قبل/بعد).
- اختبارات الوحدة الأمامية مؤجلة للمهمة 5.4 (المدققات والدوال المساعدة نقية وقابلة للاختبار مباشرةً).

## 5. التحقق والتسليم بعد الموافقة
1. التحقق من المسار `"Projects Folder"` وعدم وجود `Projects%20Folder`.
2. `npm run build` داخل `web/` بـ `0 Errors` وبدون تحذيرات ميزانية (CSS/Bundle).
3. فحص يدوي مبرمج اختياري لصلاحية المحتوى عبر تشغيل الخادم الخلفي مؤقتاً **غير مطلوب**؛ يُكتفى بالبناء الصارم لأن التجربة الحية الكاملة ضمن المهمة 5.4/المرحلة 6.
4. عرض شجرة الملفات الجديدة/المعدّلة وملخص القرارات.
5. تحديث `Specket.md` (5.2 مكتملة، المرحلة الخامسة 2/4) و`task-5.2.md` ثم التوقف التام بدون `git commit` وبدون المهمة 5.3.

---

## 6. نتائج التنفيذ والتحقق (مكتملة)

- تم بناء أدوات التحقق والأرقام المشتركة:
  - `core/utils/decimal.util.ts` (`toPlainDecimalString` بدعم `e`/`E` و`Number.isFinite` وحذف `-0`، `countDecimalPlaces`، `roundQuantityForDisplay`، `formatQuantity`/`formatCost`/`formatSignedQuantity` بأرقام لاتينية).
  - `core/validators/stock.validators.ts` (`nonBlankMaxLengthValidator`, `decimalPlacesValidator`, `nonNegativeNumberValidator`).
  - `core/validators/form-errors.util.ts` (`getServerFieldErrors`, `ServerErrorState` بعزل أخطاء الخادم في Signals ومسح خطأ الحقل عند التعديل، `clientErrorMessage`, `fieldMessages`).
- تم بناء المكوّنات المشتركة: `shared/ui/modal-shell.component.ts` (`role="dialog"`, `aria-modal="true"`, إغلاق بـ `Esc` والخلفية ما لم يكن `busy`، وتركيز تلقائي على أول حقل) و`shared/ui/field-errors.component.ts`.
- تم بناء شاشة المنتجات `features/products/`:
  - `products-page.component.ts / .html / .css` (تدفّق `Subject` → `switchMap` مع ضبط `loading.set(false)` داخل `tap`/`catchError` فقط، بحث مؤجل `300ms` يقارن بـ `searchTerm` لتعمل إعادة البحث بعد «مسح الفلاتر»، `lowStockOnly`، ترقيم `5/10/20/50`، عودة للصفحة السابقة عند حذف آخر صف، حالات Loading/Empty/Error مع `traceId`).
  - `components/product-form-modal.component.ts / .html` (وضعان `create/edit`، `text-transform: uppercase` للعرض و`trim().toUpperCase()` عند الإرسال، كود معطّل في التعديل، منع الإرسال المزدوج).
  - `components/adjust-stock-modal.component.ts / .html` (`countedQuantity` يبدأ بـ `null`، معاينة حية للفرق مع تقريب 3 منازل وعلاج `-0`، عدم منع الفرق الصفري لعرض رسالة `400` من الخادم).
  - `components/delete-product-modal.component.ts` (بديل مخصص لـ `window.confirm`، يبقى مفتوحاً عند `409` ويعرض رسالة الخادم و`traceId`).
- تم تحديث `core/services/i18n.service.ts` (إضافة `tf` بتعويض مرور واحد)، و`core/services/translations.ts` (إبقاء `readyBadge` لأن الصفحات المؤقتة الأخرى تستخدمه وحذف `productsPageDesc` فقط)، و`styles.css` (أنماط مشتركة بالخواص المنطقية).
- **مخرج `npm run build`:** **`0 Errors`، `0 Warnings` (لا تحذيرات ميزانية CSS أو Bundle)** — `Initial total: 299.87 kB` (`80.85 kB` transfer)، `products-page-component: 73.96 kB` (`16.60 kB` transfer).
- **فحوص النظافة وعدم المساس بالخلفية:**
  - `Projects%20Folder exists: False`
  - لا يوجد أي استيراد أو استخدام فعلي لـ `HttpClient` داخل `features/` أو `shared/`.
  - `api/MiniStock.API/ministock.db` قبل: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z`
  - `api/MiniStock.API/ministock.db` بعد: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z` (مطابقة تامة).
- لم يُعدَّل أي ملف داخل `api/`، ولم يُنفّذ `git commit`.
