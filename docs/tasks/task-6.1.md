# المهمة 6.1 — خطة الختام والتسليم النظيف (`.gitignore` + `README.md` + `git init` وأول Commit)

**الحالة:** مكتملة (Completed)  
**المرحلة:** السادسة (التكامل النهائي والتسليم) — المهمة 1 من 1

---

## أولاً — نتائج الفحص المسبق (قراءة فقط)

### 1) محتويات الجذر (`C:\Users\Ahmed Khaled\Desktop\Projects Folder\MiniStock`)
| العنصر | الحالة / التفاصيل |
| :--- | :--- |
| المجلدات | `api/`، `web/`، `docs/` (`docs/tasks/` يضم 20 ملف خطة من `task-1.1.md` إلى `task-5.4.md`) |
| `Specket.md` | موجود (`35,983` بايت) |
| `.hintrc` | موجود (`40` بايت) — أنشأته إضافة Webhint / Edge Tools تلقائياً: `{"extends": ["development"]}` |
| `.git/` | غير موجود (`False`) |
| `.gitignore` (في الجذر) | غير موجود (`False`) |
| `README.md` (في الجذر) | غير موجود (`False`) |
| `Mini_Stock_Build_Task.pdf` | غير موجود داخل الجذر (`False`) — موجود في المجلد الأب `Projects Folder\Mini_Stock_Build_Task.pdf` (خارج مستودع المشروع أصلاً) |
| `web/.gitignore` | موجود — مولّد من Angular CLI ويتضمن `.vscode/*` مع استثناءات `!.vscode/settings.json` و`tasks.json` و`launch.json` و`extensions.json` و`mcp.json` |
| `web/README.md` | موجود — قالب Angular الافتراضي (يُترك دون تعديل التزاماً بقاعدة عدم تعديل ملفات `web/`) |
| `Projects%20Folder` (مجلد خاطئ) | غير موجود (`False`) |

### 2) بيئة Git
- الإصدار: `git version 2.55.0.windows.3` (يدعم `git init -b main`).
- الهوية العالمية مضبوطة مسبقاً:
  - `user.name`: `Ahmed Al-masni`
  - `user.email`: `ahmedalmasany53@gmail.com`

### 3) حالة الخادمين العاملَين (لم يُوقَفا بعد)
| المنفذ | رقم العملية (PID) | الخدمة |
| :--- | :--- | :--- |
| `5217` | `12120` | `MiniStock.API` (عملية واحدة) |
| `4200` | `6876` | `ng serve` |

### 4) حالة قاعدة البيانات `api/MiniStock.API/ministock.db` (قراءة فقط)
- الحجم: `36,864` بايت | آخر تعديل UTC: `2026-12-22T08:10:52.3516475Z`
- الوضع: `journal_mode=wal`
- الأعداد الفعلية: **`Products=11`**, **`StockMovements=19`**, **`LowStock=6`**, **`ValuationSum=5429.00`**
- **ملاحظة مهمة:** تغيّرت القاعدة عن حالتها الأولية (`10` منتجات / `17` حركة / `5` منخفضة المخزون / `5315.00`) أثناء المعاينة اليدوية، لذا يلزم إعادة ضبطها نظيفاً بعد إيقاف الخادمين (بعد موافقتك).

### 5) الواقع الفعلي للواجهة وإعداد TypeScript في VS Code
- **`web/src/app/app.component.html`:** قائمة تنقل **جانبية ثابتة** (`<aside class="app-sidebar">`) تظهر على اليمين في العربية (`RTL`) وعلى اليسار في الإنجليزية (`LTR`)، وتتحوّل على الشاشات الصغيرة (`<= 860px`) إلى درج جانبي مع شريط علوي مختصر وزر قائمة (`☰`)، وتضم شعار `Mini Stock` وروابط الصفحات الخمس وزر تبديل اللغة الفوري `AR ↔ EN` ومنطقة إشعارات `Toast`.
- **`web/.vscode/settings.json`:** يحتوي `{ "typescript.tsdk": "node_modules/typescript/lib" }` لتوحيد إصدار `TypeScript 6.0.3` داخل VS Code.
- **`web/tsconfig.json`:** مضبوط على `"module": "ES2022"` و`"moduleResolution": "bundler"` و`"strict": true`.
- **`stock-operation-page.component.html`:** تم تصحيح تسميات الحقول الديناميكية باستخدام `<label class="field-wrap" [attr.for]="...">` مع `[id]`.

### 6) فحص الأسرار والملفات المؤقتة
- **صفر** ملفات `.env` أو مفاتيح أو شهادات أو أسرار أو ملفات مؤقتة (`.tmp`/`.bak`/`.log`/`.py`) خارج `node_modules`/`bin`/`obj`/`dist`/`.angular`.

---

## ثانياً — القرارات المطلوبة لموافقتك

1. **لغة `README.md`:**
   - **الخيار أ *(الموصى به)*:** **إنجليزي بالكامل** — يطابق لغة وثيقة المتطلبات (`Mini_Stock_Build_Task.pdf`) والمعيار المهني لتقييم Mid-Level Full-Stack.
   - **الخيار ب:** عربي بالكامل.
   - **الخيار ج:** ثنائي اللغة (إنجليزي أساسي كامل مع ملخص عربي سريع في البداية).

2. **مصير `docs/` و`Specket.md` و`.hintrc` في Git:**
   - ملف `Mini_Stock_Build_Task.pdf` موجود خارج جذر المشروع أصلاً فلن يدخل المستودع.
   - **التوصية:** إبقاء `Specket.md` و`docs/tasks/` متتبَّعة داخل Git كسجل هندسي منظم يُبرز انضباط التنفيذ، وتجاهل **`.hintrc`** في `.gitignore` (لأنه ملف أداة محلية). *(الخيار البديل: استثناء `docs/tasks/` أو إبقاء `.hintrc` متتبَّعاً).*

3. **مصير `web/.vscode/settings.json` في `.gitignore`:**
   - **التوصية:** إبقاء **`web/.vscode/settings.json`** متتبَّعاً في Git (عبر `**/.vscode/*` ثم `!web/.vscode/settings.json` في `.gitignore` الجذري مع التحقق بـ `git check-ignore -v` والتأكد من سلوك `web/.gitignore` المصاحب، مع إبقاء ملفات `web/.vscode/` الأربعة الأخرى غير معدّلة كما ولّدها Angular CLI)، لتوحيد إصدار `TypeScript 6.0.3` على أي جهاز.
   - *(الخيار البديل: تجاهل `.vscode/` بالكامل عبر `**/.vscode/` مع تعديل قواعد الجذر فقط).*

4. **قاعدة بيانات `ministock.db`:**
   - **التوصية:** تجاهل **`*.db`** و**`*.db-wal`** و**`*.db-shm`** بالكامل في `.gitignore` لأن `DbInitializer` ينشئ القاعدة ويرحّلها ويزرع البيانات الأولية (`10` منتجات / `17` حركة / `5` منخفضة / `5,315.00`) تلقائياً عند أول تشغيل.

---

## ثالثاً — خطة ملف `.gitignore` (في جذر المشروع)

```gitignore
# .NET / Visual Studio
**/bin/
**/obj/
*.user
*.suo
.vs/
TestResults/

# SQLite databases & WAL companion files
*.db
*.db-wal
*.db-shm

# Angular / Node
web/node_modules/
web/dist/
web/.angular/
coverage/
*.log
npm-debug.log*

# OS / Local editor tooling
.DS_Store
Thumbs.db
.hintrc
**/.vscode/*
!web/.vscode/settings.json
```

> **ملاحظة تقنية حول `web/.gitignore`:** لأن Angular CLI ولّد ملف `web/.gitignore` مسبقاً ويتضمّن `! .vscode/tasks.json` و`!.vscode/launch.json` و`!.vscode/extensions.json`، فقد تُلغي قواعد الملف الفرعي قاعدة `**/.vscode/*` في الجذر للملفات الثلاثة الأخرى داخل `web/.vscode/` (دون تعديل `web/.gitignore`). سنعرض النتيجة الفعلية عبر `git status` و`git check-ignore -v` أثناء التنفيذ للشفافية الكاملة.

---

## رابعاً — هيكل `README.md` المقترح

1. **Overview & Architecture:** نبذة عن Mini Stock وهيكل المستودع (`Clean Architecture`: `Domain` / `Application` / `Infrastructure` / `API` + `MiniStock.Tests` + `Angular 22 Standalone` داخل `web/`).
2. **Prerequisites:** الإصدارات الفعلية المؤكدة (`.NET SDK 11.0.101`, `dotnet ef 11.0.1`, `Node.js v24.19.0`, `npm 11.17.0`, `Angular CLI 22.3.0`, `TypeScript 6.0.3`).
3. **Getting Started (Running Locally):**
   - تشغيل الخلفية من `api/` على `http://localhost:5217` (وتوثيق OpenAPI على `http://localhost:5217/openapi/v1.json`).
   - تشغيل الواجهة من `web/` عبر `npm install` ثم `npm start` على `http://localhost:4200`.
   - ملاحظة اختيار `TypeScript: Use Workspace Version` في VS Code عند الحاجة (بفضل `web/.vscode/settings.json`).
4. **API Endpoints & Error Contract:** جدول نقاط النهاية العشر (`/api/products`, `/api/stock`, `/api/reports/valuation`) مع رموز HTTP (`200`/`201`/`204`/`400`/`404`/`409`) وشكل `ProblemDetails` (`application/problem+json`).
5. **Costing, Valuation & Concurrency Rules:** ملخص قواعد متوسط التكلفة المرجّح (`Receive` / `Issue` / `Adjust`)، `MidpointRounding.AwayFromZero` (`4` منازل للمتوسط ومنزلتان للتقييم قبل الجمع)، `All-or-Nothing`، معاملة `BEGIN IMMEDIATE` + `Default Timeout=5` + `WAL` + `int Version` Concurrency Token + قيود `CHECK (CAST(... AS REAL) >= 0)`، ومنع Over-posting.
6. **Automatic Seed Data & Reset:** تفاصيل البيانات الأولية (`10` منتجات، `17` حركة، `5` منخفضة المخزون، إجمالي `5,315.00`، وضع `WAL`) وكيفية إعادة ضبطها بحذف `api/MiniStock.API/ministock.db` وملفات `-wal`/`-shm` ثم إعادة تشغيل الخادم.
7. **Tests & Production Builds:**
   - الخلفية (`api/`): `dotnet build MiniStock.sln` و`dotnet test MiniStock.sln` (`80` اختباراً: `65` وحدة + `15` تكامل وتزامن فعلي بـ `Barrier(2)`).
   - الواجهة (`web/`): `npm test -- --watch=false` (`40` اختبار وحدة عبر `Vitest`) و`npm run build`.
8. **Frontend Screens & UX:** الشاشات الأربع (القائمة الجانبية المتجاوبة `RTL/LTR` وزر `AR ↔ EN`، شاشة المنتجات + نافذة الجرد، شاشة الاستلام/الصرف الموحّدة بـ `FormArray`، سجل الحركات، وتقرير التقييم المالي).
9. **Design Decisions & Known Notes:**
   - اختيار SQLite مع `WAL` + `BEGIN IMMEDIATE` + `Version` + قيود `CHECK`.
   - سلوك `Vary: Origin` القياسي في ASP.NET Core مع نطاق CORS واحد (`http://localhost:4200`).
   - تغيير `apiBaseUrl` في `src/environments/` قبل النشر الإنتاجي.
   - سلوك `Math.round` مع الأعداد السالبة في دالة العرض فقط `roundQuantityForDisplay` (دون تأثير على حسابات `decimal` في الخادم).
   - خلو حزمة الإنتاج من أي مكتبات خارجية ثقيلة، واقتصار `xUnit` و`vitest`/`jsdom` على الاختبار والتطوير فقط.
   - توثيق تعذّر ربط `chrome_devtools` تلقائياً (`DevToolsActivePort` `ENOENT`) في المهمة `5.4` مقابل نجاح جميع فحوص HTTP/CORS والمعاينة اليدوية.
   - الافتراضات الأساسية (بما فيها تطبيع معاملات الترقيم `PaginationDefaults.Normalize`).

---

## خامساً — خطة التنفيذ والتحقق النهائي (بعد موافقتك فقط)

1. **إيقاف الخادمين:** إغلاق عمليتَي `MiniStock.API` (`12120`) و`ng serve` (`6876`) ومرافقاتها، وتأكيد `PORTS_LISTENING=0` (`5217` و`4200`) و`MiniStock.API procs=0`.
2. **إعادة ضبط `ministock.db`:** حذف `api/MiniStock.API/ministock.db` وملفات `-wal`/`-shm`، ثم تشغيل نظيف واحد لـ `MiniStock.API` لإعادة الإنشاء والزرع، ثم إيقافه تماماً والتحقق (قراءة فقط) من: `Products=10`, `StockMovements=17`, `LowStock=5`, `ValuationSum=5315.00`, `journal_mode=wal` (وتأكيد إغلاق `5217` مرة أخرى).
3. **إنشاء `.gitignore` و`README.md`** وفق القرارات التي تعتمدها.
4. **تهيئة Git والفحص قبل Commit:**
   - `git init -b main`
   - فحص `git status` و`git check-ignore -v` لتأكيد تجاهل `bin/`, `obj/`, `web/node_modules/`, `web/dist/`, `web/.angular/`, `api/MiniStock.API/ministock.db*`, `.hintrc` وعدم تسلّل أي أسرار.
   - تنفيذ أول commit منظّم (بدون `git remote` أو `git push`).
   - عرض محتوى `.gitignore` ومخرجات `git log -1 --stat`.
5. **إغلاق التوثيق والتوقف التام:** تحديث `Specket.md` (إغلاق المرحلة السادسة `1/1` وإعلان اكتمال المشروع) وتحديث `docs/tasks/task-6.1.md` إلى `مكتملة (Completed)`، ثم التوقف التام.

---

## سادساً — نتائج التنفيذ والتحقق الفعلي

- **إيقاف الخادمين:** أُغلقت عمليتا `MiniStock.API` (`5217`) و`ng serve` (`4200`) بالكامل (`PORTS_LISTENING=0`, `MINISTOCK_API_PROCS=0`).
- **إعادة ضبط `api/MiniStock.API/ministock.db`:** حُذفت الملفات القديمة (`ministock.db`, `ministock.db-wal`, `ministock.db-shm`) وأُعيد تشغيل `MiniStock.API` مرةً واحدةً نظيفةً ثم أُغلق (`PORTS_LISTENING=0`, `MINISTOCK_API_PROCS=0`). أثبت فحص Python `sqlite3` (قراءة فقط): **`journal_mode=wal`**, **`Products=10`**, **`StockMovements=17`**, **`LowStock=5`**, **`ValuationSum=5315.00`**.
- **إنشاء `.gitignore` و`README.md`:**
  - `.gitignore` في الجذر يتجاهل `**/bin/`، `**/obj/`، `*.db`، `*.db-wal`، `*.db-shm`، `web/node_modules/`، `web/dist/`، `web/.angular/`، `.hintrc`، و`**/.vscode/*` مع استثناء `!web/.vscode/settings.json`.
  - `README.md` بالإنجليزية الكاملة (الخيار أ) يغطي المعمارية، الإصدارات الفعلية، التشغيل، جدول نقاط النهاية العشر و`ProblemDetails`، قواعد التكلفة والتقييم والتزامن، البيانات الأولية وإعادة ضبطها، الاختبارات (`80` خلفي + `40` أمامي)، تصميم الشاشات والقائمة الجانبية المتجاوبة `RTL/LTR` وتصحيح تسميات الحقول في `stock-operation-page`، إعداد `TypeScript 6.0.3` في VS Code، تحديث `apiBaseUrl` و`Cors:AllowedOrigins` عند النشر الإنتاجي، وملاحظات `Vary: Origin` و`Math.round` و`Chrome DevTools`.
- **تحديث التوثيق قبل Commit:** تم تحديث `Specket.md` (إغلاق المرحلة السادسة `1/1` وإعلان اكتمال المشروع) وهذا الملف إلى `مكتملة (Completed)` قبل تنفيذ `git add` و`git commit`.
- **تهيئة Git وأول Commit:** `git init -b main` وتنفيذ أول commit نظيف محلياً (دون `git remote` أو `git push`) مع التحقق بـ `git check-ignore -v` و`git status` و`git log -1 --stat` و`Projects%20Folder: False`.
- **عدم لمس كود الإنتاج والاختبارات:** لم يُعدَّل أي ملف داخل `api/` أو `web/` (ولا `web/README.md` أو `web/.gitignore`).
