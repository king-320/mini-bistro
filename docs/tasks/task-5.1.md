# المهمة 5.1 — خطة الفحص المسبق وتأسيس مشروع Angular وطبقة الاتصال بالـ API والإطار العام

**الحالة:** مكتملة (Completed) — باعتماد القرارات الأربع (`AR RTL / EN LTR`، CSS عادي نظيف، مسارات Lazy-loaded، و`apiBaseUrl: 'http://localhost:5217'`)  
**المرحلة:** الخامسة (الواجهة الأمامية — Angular Standalone) — المهمة 1 من 4 (`5.1` التأسيس وطبقة API والإطار العام، `5.2` شاشة المنتجات ونافذة الجرد، `5.3` شاشات الاستلام/الصرف والحركات والتقييم، `5.4` اختبارات الوحدة الأمامية والمراجعة)  
**المسار:** `C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock\web\`

---

## 1. نتائج الفحص المسبق (قراءة فقط)

### أ) الأدوات المثبّتة على الجهاز
| الأداة | الإصدار الفعلي | الملاحظة |
|---|---|---|
| `Node.js` | `v24.19.0` | جاهز تماماً لتطوير وبناء Angular |
| `npm` | `11.17.0` | جاهز لإدارة الحزم |
| `Angular CLI` | `22.3.0` | مثبّت عالمياً في `C:\Users\Ahmed Khaled\AppData\Roaming\npm\ng.ps1` (يتجاوز شرط Angular 17+) |

**خيارات `ng new` المهمة في Angular CLI 22.3.0 (تم التحقق عبر `ng new --help`):**
- `--skip-git`: يمنع إنشاء مستودع `.git` أو تنفيذ commit داخل `web/`.
- `--ssr=false`: تطبيق SPA خفيف بدون تعقيد SSR.
- `--ai-config=none`: يمنع توليد ملفات إعداد إضافية غير مطلوبة.
- `--file-name-style-guide=2016`: يحافظ على التسمية القياسية `app.component.ts` المتفق عليها في الخطة.
- `--skip-tests`: لتجنب توليد ملفات `spec.ts` فارغة مؤقتاً (مع بقاء دعم `vitest` الافتراضي في Angular 22 جاهزاً لاختبارات المهمة `5.4`).
- `--strict --standalone --routing --style=css`: تفعيل فحص الأنواع الصارم والمكوّنات المستقلة والتوجيه بـ CSS عادي نظيف.

### ب) حالة مجلد `MiniStock` ومجلد `web/`
- الجذر يحتوي: `api/`, `docs/`, `web/`, `Specket.md`.
- مجلد `web/` موجود مسبقاً وفارغ تماماً (`0` عناصر).

### ج) متطلبات الواجهة الأمامية من `Mini_Stock_Build_Task.pdf` (صفحة 3)
- تطبيق Angular 17+ Standalone components؛ وCSS عادي نظيف يكفي تماماً.
- **الشاشات الأربع المطلوبة:**
  1. `Products`: جدول مع بحث مؤجل (**debounced**)، مفتاح **`lowStockOnly`**، ترقيم صفحات، شارة مرئية للمخزون المنخفض، إضافة/تعديل (**Reactive Form** مع رسائل تحقق) + نافذة منبثقة لتنفيذ الجرد **`Adjust`** (وفق الافتراض `11` في `Specket.md`).
  2. `Receive / Issue`: مكوّن واحد قابل لإعادة الاستخدام بوضعين، Reactive Form مع `FormArray` ديناميكي (إضافة/حذف السطور، اختيار المنتج، إدخال الكمية وتكلفة الوحدة في الاستلام)، رسائل تحقق لكل حقل، وعرض رسالة السيرفر عند `400` أو `409`.
  3. `Movements`: اختيار منتج، عرض سجل الحركات مع ترقيم (الأحدث أولاً)، وتمييز بصري واضح بين `Receive` و`Issue` و`Adjust`.
  4. `Valuation`: جدول المنتجات مع الكمية والمتوسط والقيمة + الإجمالي الكلي.
- **معايير الجودة الإلزامية:** كل استدعاءات HTTP داخل Services فقط (ممنوع `HttpClient` داخل Components)، واجهات TypeScript مطابقة لعقد الـ API، HTTP Interceptor واحد موحّد للأخطاء، حالات Loading وError في كل صفحة، إدارة حالة نظيفة بـ Signals أو RxJS بدون تسريب اشتراكات أو nested subscribes، مسارات lazy-loaded، منع الإرسال المزدوج (**Double Submit**)، واختبار وحدة أمامي واحد على الأقل (Bonus في `5.4`).

### د) مطابقة عقود الخادم الفعلية (`DTOs` و `Controllers` و `ProblemDetails`)
- **`PagedResult<T>`:** `{ items, totalCount, page, pageSize }` (بدون `totalPages`).
- **`ProductDto`:** `{ id, code, name, unit, reorderLevel, quantityOnHand, averageCost, isLowStock }` (بدون `version`).
- **`ProductQueryParameters`:** `search?`, `lowStockOnly?`, `page?`, `pageSize?`.
- **`CreateProductRequest`:** `{ code, name, unit, reorderLevel }` (بدون `quantityOnHand`/`averageCost`).
- **`UpdateProductRequest`:** `{ name, unit, reorderLevel }` (بدون `code`/`quantityOnHand`/`averageCost`).
- **`ReceiveStockRequest`:** `{ reference?, lines: [{ productId, quantity, unitCost }] }`.
- **`IssueStockRequest`:** `{ reference?, lines: [{ productId, quantity }] }` (بدون `unitCost`).
- **`AdjustStockRequest`:** `{ productId, countedQuantity, reason }`.
- **`StockMovementDto`:** `{ id, productId, productCode, productName, type: 'Receive' | 'Issue' | 'Adjust', quantity, unitCost, reference?, reason?, createdAt }`.
- **`StockDocumentResultDto`:** `{ operation, reference?, movements, updatedProducts }`.
- **`StockAdjustResultDto`:** `{ product, movement }`.
- **`ValuationReportDto`:** `{ items: [{ productId, code, name, unit, quantityOnHand, averageCost, value }], grandTotal }`.
- **`ProblemDetails` (`application/problem+json`):** `{ title?, status?, detail?, instance?, traceId?, errors?: Record<string, string[]> }`.

---

## 2. القرارات التصميمية الأربع (بانتظار موافقتك)

1. **القرار 1 — لغة الواجهة واتجاهها:**
   - خيار أ: عربية بالكامل (`RTL`).
   - خيار ب: إنجليزية بالكامل (`LTR`).
   - **خيار ج (الموصى به — مطابق لـ `Specket.md`):** ثنائية اللغة خفيفة (`AR RTL` / `EN LTR`) بملف ترجمة TypeScript داخلي وخدمة `I18nService` مبنية على Signals (**صفر حزم خارجية**)، مع زر تبديل فوري في الشريط العلوي يحفظ الاختيار في `localStorage` ويُحدّث `document.documentElement.dir` و`lang`، مع إبقاء حقول JSON الخاصة بالـ API بالإنجليزية مطابقةً للعقد.
2. **القرار 2 — التنسيق البصري:**
   - **الموصى به:** **CSS عادي نظيف (`--style=css`)** مع متغيرات `:root`، ولوحة ألوان هادئة وعملية لمخزون مطبخ، وخواص منطقية (`margin-inline` / `padding-inline`) لتعمل الواجهة بسلاسة في `RTL` و`LTR` ومتجاوبة مع الجوال وسطح المكتب — بدون أي مكتبات تصميم ثقيلة.
3. **القرار 3 — تنظيم المسارات (Lazy-Loaded Routes):**
   - `''` → إعادة توجيه إلى `'/products'`
   - `/products` → شاشة المنتجات (وتضم نافذة الإضافة/التعديل ونافذة الجرد `Adjust` وفق الافتراض `11`)
   - `/stock/receive` → مكوّن عمليات المخزون الموحّد بوضع `data: { mode: 'receive' }`
   - `/stock/issue` → نفس مكوّن عمليات المخزون الموحّد بوضع `data: { mode: 'issue' }`
   - `/movements` و `/products/:id/movements` → شاشة سجل الحركات (اختيار منتج أو الدخول المباشر من صف المنتج)
   - `/reports/valuation` → شاشة تقرير تقييم المخزون
   - `**` → إعادة توجيه إلى `'/products'`
4. **القرار 4 — عنوان الاتصال بالخادم (`environment.ts` مقابل Proxy):**
   - **الموصى به:** عنوان مباشر داخل `src/environments/environment.ts` (`apiBaseUrl: 'http://localhost:5217'`) بدون dev proxy؛ لأن CORS (`AngularDevPolicy`) مفعّل ومُختبر بالفعل على `http://localhost:4200` (بما يشمل `ProblemDetails`)، ويُظهر الطلبات بوضوح في أدوات المتصفح ويبقي إعدادات التطوير منفصلة عن الإنتاج.

---

## 3. هيكلة المشروع والملفات المخطط إنشاؤها داخل `web/`

### أمر التأسيس (بعد الموافقة)
```powershell
ng new mini-stock-web --directory web --force --routing --style=css --standalone --strict --ssr=false --skip-git --skip-tests --ai-config=none --file-name-style-guide=2016 --defaults
```

### الملفات الجديدة داخل `web/src/`
1. **البيئة (`environments/`):**
   - `environment.ts` و`environment.development.ts`: `{ production, apiBaseUrl: 'http://localhost:5217' }`.
2. **النماذج (`app/core/models/`):**
   - `api.models.ts`: `PagedResult<T>`, `ProblemDetails`, `ApiError`.
   - `product.models.ts`: `ProductDto`, `ProductQueryParameters`, `CreateProductRequest`, `UpdateProductRequest`.
   - `stock.models.ts`: `MovementType`, `ReceiveStockLineRequest`, `ReceiveStockRequest`, `IssueStockLineRequest`, `IssueStockRequest`, `AdjustStockRequest`, `StockMovementDto`, `StockDocumentResultDto`, `StockAdjustResultDto`.
   - `valuation.models.ts`: `ValuationItemDto`, `ValuationReportDto`.
3. **طبقة الأخطاء والوسيط (`app/core/http/`):**
   - `problem-details.util.ts`: تحويل أي `HttpErrorResponse` إلى `ApiError` موحّد (يستخرج `status`, `title`, `detail`, `errors`, `traceId`، ويُنتج رسالة واضحة لحالة `status === 0` عند توقف الخادم).
   - `api-error.interceptor.ts`: وسيط HTTP وظيفي (`HttpInterceptorFn`) يمرّر `ApiError` موحّداً لكل خدمة/شاشة عبر `catchError` + `throwError`.
4. **خدمات الاتصال والمساعدة (`app/core/services/`):**
   - `products-api.service.ts`: 6 دوال تطابق `ProductsController` (`getPaged`, `getById`, `create`, `update`, `delete`, `getMovements`).
   - `stock-api.service.ts`: 3 دوال تطابق `StockController` (`receive`, `issue`, `adjust`).
   - `reports-api.service.ts`: دالة واحدة تطابق `ReportsController` (`getValuation`).
   - `notification.service.ts`: خدمة إشعارات خفيفة مبنية على Signals لعرض رسائل النجاح/الخطأ.
   - `i18n.service.ts` + `translations.ts` *(عند اعتماد القرار 1 — الخيار ج)*: تبديل `AR RTL` / `EN LTR` وحفظ الاختيار في `localStorage`.
5. **الإطار العام والمسارات (`app/` + `app/features/`):**
   - `app.config.ts`: تسجيل `provideRouter(routes)` و`provideHttpClient(withInterceptors([apiErrorInterceptor]))`.
   - `app.routes.ts`: جميع المسارات بنظام `loadComponent` (Lazy-loaded).
   - `app.component.ts / .html / .css`: شريط تنقل علوي واضح ومتجاوب، زر تبديل اللغة (إن اعتمد الخيار ج)، منطقة `<router-outlet>`، ومنطقة عرض إشعارات Toast.
   - 4 صفحات مبدئية خفيفة (Placeholders نظيفة بالعنوان والوصف فقط، تُبنى تفاصيلها في `5.2` و`5.3`):
     - `features/products/products-page.component.ts`
     - `features/stock/stock-operation-page.component.ts`
     - `features/movements/movements-page.component.ts`
     - `features/valuation/valuation-page.component.ts`
   - `styles.css`: متغيرات التصميم الأساسية والأنماط المشتركة النظيفة والمتجاوبة.

---

## 4. الضوابط والتحقق والتسليم بعد الموافقة

- تعليقات عربية واضحة ومفصلة تشرح دور كل ملف وكل دالة رئيسية وكل قرار تصميمي (وممنوع وضع تعليقات مزدحمة على أسطر `import`).
- **ممنوع تعديل أي ملف داخل `api/`** (بما في ذلك `MiniStock.API/ministock.db`).
- التحقق من المسار (`"Projects Folder"`) وعدم وجود `Projects%20Folder`.
- تشغيل `npm run build` داخل `web/` والتأكد من نجاح البناء بدون أخطاء أو تحذيرات خطيرة.
- عرض شجرة المجلدات الجديدة داخل `web/src/` ومحتوى الملفات الرئيسية (`environment`, `models`, `interceptor`, `API services`, `app.config`, `app.routes`) ومخرج البناء.
- تحديث `Specket.md` (تفصيل المرحلة الخامسة إلى `5.1`–`5.4` ونقل `5.1` إلى مكتملة) و`docs/tasks/task-5.1.md` إلى `مكتملة (Completed)`، ثم التوقف التام بدون `git commit` وبدون الانتقال للمهمة `5.2`.

---

## 5. نتائج التنفيذ والتحقق (مكتملة)

- تم إنشاء مشروع Angular `22.3.0` (`mini-stock-web`) مباشرةً داخل `web/` (بدون `web/.git` وبدون `web/web/`).
- تم إضافة `fileReplacements` لإعداد `development` داخل `web/angular.json` لاستبدال `environment.ts` بـ `environment.development.ts` (كلاهما يشير إلى `http://localhost:5217` مع توثيق تعديل ملف الإنتاج عند النشر).
- تم بناء جميع الملفات المطلوبة: نماذج TypeScript (`api`, `product`, `stock`, `valuation`)، `problem-details.util.ts` (يعالج `status === 0` والردود غير JSON ويتجنب إعادة التغليف عبر `isApiError`)، `api-error.interceptor.ts`، خدمات الـ API الثلاث (`ProductsApiService`, `StockApiService`, `ReportsApiService`)، `I18nService` (`ar` افتراضياً RTL مع `try/catch` لـ `localStorage`) + `translations.ts`، `NotificationService` (مع إلغاء `clearTimeout`)، `app.config.ts`، `app.routes.ts` (جميع المسارات `loadComponent`)، `App` Shell + CSS نظيف بالخواص المنطقية، و4 صفحات مبدئية خفيفة.
- **مخرج `npm run build`:** نجح بدون أخطاء وبدون تحذيرات (`Initial total: 267.96 kB / 72.47 kB transfer`، مع 4 حزم lazy chunks منفصلة).
- **فحوص النظافة وعدم المساس بالخلفية:**
  - `Projects%20Folder exists: False`
  - `web/.git exists: False`
  - `web/web exists: False`
  - `api/MiniStock.API/ministock.db` قبل التنفيذ: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z`
  - `api/MiniStock.API/ministock.db` بعد التنفيذ: `Length=4096`, `LastWriteTimeUtc=2026-12-21T21:04:51.5265237Z` (مطابقة تامة).
- لم يُعدَّل أي ملف داخل `api/`، ولم يُنفّذ `git commit`.
