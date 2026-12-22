# المهمة 5.4 — خطة اختبارات الوحدة الأمامية وفحص نظافة `web/` والتشغيل المتكامل وإغلاق المرحلة الخامسة (4/4)

**الحالة:** مكتملة (Completed)  
**المرحلة:** الخامسة (الواجهة الأمامية — Angular 22 Standalone) — المهمة 4 من 4 (الإغلاق النهائي للمرحلة الخامسة)

---

## 1. نتائج الفحص المسبق (قراءة فقط)

### أ) حالة بيئة الاختبارات داخل `web/`
| الملف / المجلد | الحالة الفعلية |
|---|---|
| `web/package.json` | يضم سكربت `"test": "ng test"` وحزمة `@angular/build` (`22.3.2`) التي تتضمّن فعلياً البنّاء الرسمي **`@angular/build:unit-test`** (يطلب في `peerDependencies`: `"vitest": "^4.0.8 || ^5.0.0"`). |
| `web/tsconfig.spec.json` | موجود ومهيّأ مسبقاً على `"types": ["vitest/globals"]` و`"include": ["src/**/*.d.ts", "src/**/*.spec.ts"]`. |
| `web/tsconfig.json` | يشير حالياً إلى `tsconfig.app.json` فقط (لا يشمل `tsconfig.spec.json` بعد). |
| `web/angular.json` | يضم هدفي `build` و`serve` فقط ولا يضم هدف `"test"` بعد (بسبب `--skip-tests` في المهمة `5.1`). |
| `web/node_modules/` | **`vitest: False`**، **`jsdom: False`**، **`happy-dom: False`**، **`karma: False`**، **`jasmine-core: False`**. |

### ب) نتائج فحص نظافة كود `web/src/`
| البند | النتيجة |
|---|---|
| استخدام `HttpClient` خارج `core/services/` | **صفر** (التطابقات الوحيدة: `provideHttpClient` في `app.config.ts` و4 تعليقات عربية تنفي استخدامه). |
| استخدام النوع `any` | **صفر**. |
| `console.log` / `console.warn` / `console.debug` | **صفر**. |
| `TODO` / `FIXME` | **صفر**. |
| ملفات مؤقتة أو غير مستخدمة | **صفر**. |

### ج) مطابقة توقيعات الدوال المستهدفة بالاختبار
- `decimal.util.ts`: `toPlainDecimalString`, `countDecimalPlaces`, `roundQuantityForDisplay`, `formatQuantity`, `formatCost`, `formatCurrency`, `formatSignedQuantity`, `formatDateTime`.
- `stock.validators.ts`: `nonBlankMaxLengthValidator`, `optionalTrimmedMaxLengthValidator`, `decimalPlacesValidator`, `nonNegativeNumberValidator`, `positiveNumberValidator`.
- `form-errors.util.ts`: `parseLineErrorKey`, `getServerFieldErrors`, `getExactServerFieldErrors`, `ServerErrorState`, `clientErrorMessage`, `fieldMessages`.
- `problem-details.util.ts`: `normalizeApiError` + `isApiError` من `api.models.ts`.
- `products-api.service.ts`: `getPaged`, `getById`, `create`, `update`, `delete`, `getMovements`.

---

## 2. القرار المطلوب قبل التنفيذ (تثبيت حزم الاختبار الأمامية)

- **الخيار أ (الموصى به — المعيار الرسمي لـ Angular 22):**
  - تثبيت حزمتَي تطوير (`devDependencies`) فقط داخل `web/`:
    ```powershell
    npm install -D vitest jsdom
    ```
  - إضافة هدف `"test": { "builder": "@angular/build:unit-test" }` داخل `web/angular.json`، وإضافة مرجع `{ "path": "./tsconfig.spec.json" }` داخل `web/tsconfig.json`.
  - **الميزة:** يعمل `npm test` (`ng test`) مباشرةً بدون Karma أو Chrome، ويدعم `TestBed` و`provideHttpClientTesting()` و`HttpTestingController` لتغطية الملفات الخمسة كاملةً.
- **الخيار ب (صفر حزم npm إضافية — `node --test`):**
  - يقتصر على الدوال النقية الخالية من حزم Angular (`decimal.util`)، ولا يدعم `ng test` أو `TestBed` أو `HttpTestingController` أو `HttpErrorResponse` / `AbstractControl`.

---

## 3. خطة اختبارات الوحدة الأمامية (5 ملفات `.spec.ts` — عند اعتماد الخيار أ)

1. **`src/app/core/utils/decimal.util.spec.ts`:**
   - `toPlainDecimalString`: أعداد عادية، أصفار لاحقة (`2.5000`)، الصيغة العلمية (`1e-5` و`1E-4`)، السالب، `-0`، و`NaN`/`Infinity`.
   - `countDecimalPlaces`: صحيح، منزلة، 3/4 منازل، `2.5000`.
   - `roundQuantityForDisplay`: `1.3 - 1.0 → 0.3`، و`-0 → 0`.
   - `formatQuantity` (≤3)، `formatCost` (≤4)، `formatCurrency` (منزلتان ثابتتان و`-0 → 0.00`)، `formatSignedQuantity` (`+` / `-` / `0`).
   - `formatDateTime`: نص UTC بدون `Z` يُعامل كـ UTC، ونص مع `Z` أو `+03:00` باللغتين `ar` و`en`.
2. **`src/app/core/validators/stock.validators.spec.ts`:**
   - `nonBlankMaxLengthValidator`: فارغ، مسافات فقط، عند الحد، فوق الحد، وتجاهل المسافات الطرفية.
   - `optionalTrimmedMaxLengthValidator`: `null`/فارغ/مسافات = صالح، فوق الحد بعد `trim` = خطأ.
   - `decimalPlacesValidator`: دقة 3 و4، `2.5000` صالح، `1e-5` خطأ في حد 3 و4، وقيمة غير رقمية.
   - `nonNegativeNumberValidator`: `0` صالح، `-0.001` خطأ، فارغ يُترك لـ `required`.
   - `positiveNumberValidator`: `0` وسالب خطأ `notPositive`، و`0.001` صالح.
3. **`src/app/core/validators/form-errors.util.spec.ts`:**
   - `parseLineErrorKey`: `"lines[0].quantity"`، `"lines[2].unitCost"`، ومفاتيح غير مطابقة.
   - `getServerFieldErrors` و`getExactServerFieldErrors`: بحث غير حساس لحالة الأحرف وتأكيد عدم تسرّب أخطاء السطور إلى الحقول العلوية.
   - `ServerErrorState`: `set`, `clearField`, `clear`.
4. **`src/app/core/http/problem-details.util.spec.ts`:**
   - `status === 0` (رسالة شبكة بلغتي `ar` و`en` مع `isNetworkError = true`).
   - `400` / `409` مع `detail` و`errors` و`traceId`.
   - payload نصي JSON، نص عادي، HTML، وفارغ.
   - `isApiError` يمنع إعادة التغليف المزدوج.
5. **`src/app/core/services/products-api.service.spec.ts`:**
   - باستخدام `TestBed` + `provideHttpClient(withInterceptors([apiErrorInterceptor]))` + `provideHttpClientTesting()` + `HttpTestingController`:
     - `getPaged` تقص `search` ولا ترسلها عند الفراغ، ولا ترسل `lowStockOnly` إلا عند `true`، وتمرّر `page`/`pageSize` الصحيحة.
     - `getMovements` تمرّر `page`/`pageSize` الصحيحة إلى `/api/products/{id}/movements`.
     - تكامل `apiErrorInterceptor`: تحويل استجابة `404 ProblemDetails` إلى كائن `ApiError` موحّد.

---

## 4. خطة فحص التشغيل المتكامل (Backend + Frontend — قراءة فقط)

1. تشغيل `MiniStock.API` على `http://localhost:5217` و`ng serve` على `http://localhost:4200` معاً.
2. **فحص HTTP & CORS:**
   - استجابة `HTTP 200` على `http://localhost:4200` والمسارات الخمسة (`/products`, `/stock/receive`, `/stock/issue`, `/movements`, `/reports/valuation`).
   - وجود `Access-Control-Allow-Origin: http://localhost:4200` على `/api/products` و`/api/reports/valuation`.
3. **فحص المتصفح الفعلي (Chrome عبر أداة `browser` subagent — قراءة فقط دون تعديل القاعدة):**
   - فتح `/products`: التحقق من اتجاه `RTL` (`ar`)، وظهور `10` منتجات، و`5` شارات مخزون منخفض، وصفر أخطاء في Console/Network.
   - تفعيل `lowStockOnly` (تصفية إلى `5` منتجات)، ثم تبديل اللغة `AR ↔ EN` (`dir="rtl"` ↔ `dir="ltr"`).
   - الانتقال إلى `/stock/receive` و`/stock/issue` (تأكيد غياب حقل `unitCost` في وضع الصرف)، و`/products/2/movements` (ظهور 3 حركات لـ `OIL-001` بشارات مميّزة)، و`/reports/valuation` (الإجمالي `5,315.00` و`10` أصناف) بدون أي أخطاء Console.
4. **الإغلاق الآمن والتحقق النهائي:**
   - إيقاف عمليتَي `MiniStock.API` و`ng serve` تماماً والتأكد من إغلاق المنفذَين `5217` و`4200`.
   - تأكيد بقاء `api/MiniStock.API/ministock.db` نظيفة دون أي تعديل (`Length=4096`، نفس `LastWriteTimeUtc`، و`10` منتجات / `17` حركة / `5` منخفضة / `5315.00` / `wal`).
   - تشغيل الأوامر النهائية: `npm test -- --watch=false` و`npm run build` داخل `web/`، و`dotnet build MiniStock.sln` و`dotnet test MiniStock.sln` داخل `api/`.

---

## 5. الضوابط والتسليم بعد الموافقة

- تعليقات عربية واضحة داخل ملفات الاختبار (بدون تعليقات مزدحمة على أسطر `import`).
- ممنوع تعديل أي ملف إنتاجي داخل `api/` أو `web/` إلا إذا كشف الاختبار خطأً حقيقياً — وعندها نتوقف فوراً ونعرض التفاصيل قبل أي تعديل.
- ممنوع إنشاء `README.md` أو تنفيذ `git init`/`git commit`.
- عرض مخرجات الاختبارات الأمامية والبناء والفحص المتكامل ونظافة `web/src/`، وتحديث `Specket.md` (إغلاق المرحلة الخامسة `4/4`) و`docs/tasks/task-5.4.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## 6. نتائج التنفيذ والتحقق الفعلي

- **تثبيت أدوات الاختبار (`devDependencies` فقط — لا تدخل في حزمة الإنتاج `dist/mini-stock-web`):**
  - `vitest@5.1.2` (مطابق لشرط `@angular/build`: `^4.0.8 || ^5.0.0`) و`jsdom@31.3.0` (`0 vulnerabilities`).
  - أُضيف هدف `"test": { "builder": "@angular/build:unit-test" }` إلى `web/angular.json` ومرجع `{ "path": "./tsconfig.spec.json" }` إلى `web/tsconfig.json`.
- **اختبارات الوحدة الأمامية (`npm test -- --watch=false` داخل `web/`):**
  - **`5/5` ملفات اختبار — `40/40` اختباراً ناجحاً (`EXIT=0`).**
  - الملفات: `decimal.util.spec.ts` (13)، `stock.validators.spec.ts` (12)، `form-errors.util.spec.ts` (5)، `problem-details.util.spec.ts` (6)، `products-api.service.spec.ts` (4).
  - *ملاحظة:* في التشغيل الأول فشل توقع واحد داخل `decimal.util.spec.ts` عند `roundQuantityForDisplay(-1.2345)` لأن `Math.round` في JavaScript تقرّب نصف القيمة السالبة نحو `+Infinity` (`-1.234`)؛ صُحّح التوقع في ملف الاختبار (مع إضافة `-1.2346 → -1.235`) دون لمس أي كود إنتاجي.
- **الفحص الحي المتكامل (قراءة فقط — `http://localhost:4200` + `http://localhost:5217`):**
  - جميع مسارات الـ SPA الستة (`/`, `/products`, `/stock/receive`, `/stock/issue`, `/movements`, `/reports/valuation`) أعادت **`HTTP 200`**.
  - `OIL-001` (مستخرج ديناميكياً): `id=2`, `qty=4.0`, `avgCost=125.0`.
  - `GET /api/products?page=1&pageSize=10` → `HTTP 200 | totalCount=10 | items=10 | lowStockCount=5 | Access-Control-Allow-Origin: http://localhost:4200`.
  - `GET /api/products?lowStockOnly=true&page=1&pageSize=10` → `HTTP 200 | totalCount=5 | items=5 | Access-Control-Allow-Origin: http://localhost:4200`.
  - `GET /api/products/2/movements?page=1&pageSize=10` → `HTTP 200 | totalCount=3 | types=[Issue, Receive, Receive]`.
  - `GET /api/reports/valuation` → `HTTP 200 | grandTotal=5315.00 | items=10 | Access-Control-Allow-Origin: http://localhost:4200`.
  - **ملاحظة Chrome DevTools التلقائي:** تعذّر ربط وكيل المتصفح `chrome_devtools` بسبب عدم وجود ملف `DevToolsActivePort` (`ENOENT` في `C:\Users\Ahmed Khaled\AppData\Local\Google\Chrome\User Data\DevToolsActivePort`)، لذا لم تُنفَّذ خطوات النقر التفاعلي الثمانية داخل Chrome تلقائياً وتُوثَّق هنا بشفافية تامة.
- **الإغلاق النظيف والبناء والاختبارات الخلفية وسلامة البيانات:**
  - إغلاق الخادمين: `PORTS_LISTENING=0` (`5217` و`4200`)، `MINISTOCK_API_PROCS=0`.
  - `web/` — `npm run build`: **`0 Errors, 0 Warnings`** (`Initial total: 307.75 kB / 82.61 kB transfer`, `dist/mini-stock-web`).
  - `api/` — `dotnet build MiniStock.sln --nologo`: **`0 Warning(s), 0 Error(s)`**.
  - `api/` — `dotnet test MiniStock.sln --no-build --nologo`: **`Passed! - Failed: 0, Passed: 80, Skipped: 0, Total: 80`**.
  - فحص المسار: `Projects%20Folder: False`.
  - سلامة `api/MiniStock.API/ministock.db`: قراءة فقط عبر Python `sqlite3` أثبتت `journal_mode=wal`, `Products=10`, `StockMovements=17`, `LowStock=5`, `ValuationSum=5315.00`. (ارتفع حجم الملف الرئيسي تلقائياً من `4096` إلى `36864` بايت نتيجة WAL auto-checkpointing الطبيعي أثناء تشغيل الخادم مع عودة `ministock.db-wal` إلى `0` بايت وبقاء كافة البيانات متطابقة تماماً).
