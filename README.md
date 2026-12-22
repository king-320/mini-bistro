# Mini Stock

A full-stack restaurant kitchen inventory management system built with **.NET (Clean Architecture + EF Core + SQLite)** and **Angular 22 (Standalone + Signals)**. Designed for strict financial precision, atomic multi-line transactions, concurrency safety, and bilingual UX (**Arabic RTL / English LTR**).

---

## Project Structure

```text
MiniStock/
├── api/
│   ├── MiniStock.sln
│   ├── MiniStock.Domain/          # Pure entities, enums, costing calculator & rules (0 NuGet packages)
│   ├── MiniStock.Application/     # DTOs, validation, pagination, interfaces, services (0 NuGet packages)
│   ├── MiniStock.Infrastructure/  # AppDbContext, Fluent API, migrations, DbInitializer, repositories, UoW
│   ├── MiniStock.API/             # Thin controllers, ProblemDetails middleware, CORS, OpenAPI
│   └── MiniStock.Tests/           # xUnit unit + real SQLite integration & concurrency tests
├── web/                           # Angular 22 Standalone app (lazy-loaded routes, CSS logical properties)
├── .gitignore
└── README.md
```

---

## Prerequisites

Verified toolchain versions used to build and test this project:

| Tool | Version |
| :--- | :--- |
| .NET SDK | `11.0.101` (`net11.0`) |
| EF Core CLI (`dotnet ef`) | `11.0.1` |
| Node.js | `v24.19.0` |
| npm | `11.17.0` |
| Angular CLI | `22.3.0` |
| TypeScript | `6.0.3` |

---

## Getting Started

### 1. Run the Backend API (`http://localhost:5217`)

From the `api/` directory:

```powershell
dotnet restore MiniStock.sln
dotnet build MiniStock.sln
dotnet run --project MiniStock.API --launch-profile http
```

- On startup, `DbInitializer` automatically applies EF Core migrations, enables SQLite `WAL` mode, and seeds initial data if the database is empty.
- OpenAPI specification: `http://localhost:5217/openapi/v1.json`
- HTTPS launch profile is also available (`https://localhost:7072;http://localhost:5217`), while Angular dev uses `http://localhost:5217` to avoid HTTPS redirect conflicts with CORS.

### 2. Run the Frontend App (`http://localhost:4200`)

From the `web/` directory:

```powershell
npm install
npm start
```

Open `http://localhost:4200` in your browser.

> **VS Code tip:** `web/.vscode/settings.json` sets `"typescript.tsdk": "node_modules/typescript/lib"` to align editor diagnostics with the workspace `TypeScript 6.0.3` SDK. If VS Code shows stale schema warnings on `tsconfig.json`, run **TypeScript: Select TypeScript Version → Use Workspace Version**.

---

## API Endpoints

All validation, not-found, conflict, and unexpected errors are returned centrally as **RFC 7807 `ProblemDetails`** (`application/problem+json`) with a `traceId` extension via `ExceptionHandlingMiddleware` and `InvalidModelStateResponseFactory`.

| Method | Route | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/products?search=&lowStockOnly=&page=1&pageSize=10` | Paged list (`{ items, totalCount, page, pageSize }`). Case-insensitive search on `Name`/`Code`; `lowStockOnly=true` filters `QuantityOnHand <= ReorderLevel`. | `200` |
| `GET` | `/api/products/{id}` | Retrieve a single product (includes derived `isLowStock`, hides `version`). | `200`, `400`, `404` |
| `POST` | `/api/products` | Create a product starting at `QuantityOnHand = 0`, `AverageCost = 0`. `Code` normalized to uppercase and must be unique. | `201`, `400`, `409` |
| `PUT` | `/api/products/{id}` | Update `Name`, `Unit`, and `ReorderLevel` only (`Code`, `QuantityOnHand`, `AverageCost` cannot be changed). | `200`, `400`, `404`, `409` |
| `DELETE` | `/api/products/{id}` | Delete a product only if it has no stock movements. | `204`, `400`, `404`, `409` |
| `POST` | `/api/stock/receive` | `{ reference, lines: [{ productId, quantity, unitCost }] }` — atomic purchase receipt & weighted average recalculation. | `200`, `400`, `409` |
| `POST` | `/api/stock/issue` | `{ reference, lines: [{ productId, quantity }] }` — atomic kitchen issue at current server average cost. | `200`, `400`, `409` |
| `POST` | `/api/stock/adjust` | `{ productId, countedQuantity, reason }` — stocktake adjustment (`reason` required, non-zero diff required). | `200`, `400`, `409` |
| `GET` | `/api/products/{id}/movements?page=&pageSize=` | Paged movement history for a product, newest first. | `200`, `400`, `404` |
| `GET` | `/api/reports/valuation` | Per-product rounded valuation plus grand total (sum of rounded values). | `200` |

---

## Costing, Valuation & Concurrency Rules

- **Numeric precision:** All quantities, unit costs, averages, and values use `decimal` (never `double`/`float`). Quantities allow up to **3 decimal places**; costs/averages allow up to **4 decimal places**.
- **Receive (Weighted Average):**
  - If `oldQty == 0`, `newAvg = inCost` (ignoring prior `oldAvg`).
  - Otherwise, `newAvg = (oldQty * oldAvg + inQty * inCost) / (oldQty + inQty)` rounded to **4 decimal places** with `MidpointRounding.AwayFromZero`.
- **Issue:** Issued strictly at the server's current `AverageCost` without modifying it. Insufficient stock (single line or combined across duplicate lines) returns `409 Conflict` and never drives stock negative.
- **Zero Stock:** Reaching `QuantityOnHand == 0` preserves `AverageCost` until the next `Receive`.
- **Adjust (Stocktake):** Records signed delta (`counted - system`) at current `AverageCost` without changing it. Rejects negative `countedQuantity`, blank `reason`, or `0` diff (`400 Bad Request`).
- **All-or-Nothing Transactions:** Every `receive` / `issue` document runs sequentially inside one database transaction; any failing line rolls back the entire document.
- **Valuation:** Each product value (`QuantityOnHand * AverageCost`) is rounded to **2 decimal places** (`AwayFromZero`) **before** summing the grand total.
- **Concurrency Safety (SQLite):**
  - `int Version` column configured as an EF Core concurrency token (`IsConcurrencyToken()`), incremented on mutations.
  - Transactions started with **`BEGIN IMMEDIATE`** (`BeginTransaction(deferred: false)`) and automatic retry loop on contention.
  - SQLite **`WAL` journal mode** with `Default Timeout=5`.
  - Database-level **`CHECK (CAST(... AS REAL) >= 0)`** constraints on `QuantityOnHand`, `ReorderLevel`, and `AverageCost` as a final guardrail even outside EF Core.
- **Over-posting protection:** Dedicated request/response DTOs prevent callers from supplying `QuantityOnHand`, `AverageCost`, or `Version` on create/update or `unitCost` on issue.

---

## Seed Data & Database Reset

On first startup against an empty database, `DbInitializer` runs idempotently and seeds:
- **10 products** (8 with realistic movement history + 2 at zero stock with no movements)
- **17 stock movements**
- **5 low-stock products** (`QuantityOnHand <= ReorderLevel`)
- **Grand total valuation:** `5,315.00`
- **Journal mode:** `wal`

To reset the database back to its clean initial state:
1. Stop `MiniStock.API`.
2. Delete `api/MiniStock.API/ministock.db`, `ministock.db-wal`, and `ministock.db-shm`.
3. Restart `MiniStock.API` (`dotnet run --project MiniStock.API --launch-profile http`).

---

## Running Tests & Production Builds

### Backend (`api/`)

```powershell
dotnet build MiniStock.sln
dotnet test MiniStock.sln --no-build
```

- **80 tests passing** (`65` unit tests covering costing rules/validation/pagination + `15` integration tests on real temporary SQLite files covering `DbInitializer`, CHECK constraints, Worked Examples `1–9`, and a parallel `Barrier(2)` concurrency test issuing the same product simultaneously).

### Frontend (`web/`)

```powershell
npm test -- --watch=false
npm run build
```

- **40 Vitest unit tests passing** across 5 spec files (`decimal.util`, `stock.validators`, `form-errors.util`, `problem-details.util`, and `products-api.service` with `HttpTestingController` + `apiErrorInterceptor`).
- Production build outputs cleanly to `web/dist/mini-stock-web` with **`0 Errors, 0 Warnings`**.

---

## Frontend Screens & UX

- **Responsive Collapsible Sidebar App Shell:** Fixed sidebar on desktop positioned using CSS logical properties (**right in Arabic RTL**, **left in English LTR**), collapsible between an expanded `244px` menu and a compact `74px` icon-only rail (persisted in `localStorage`), and transforming into a slide-in drawer with a compact top bar at `<= 860px`. Styled with **`Cairo`** + **`Plus Jakarta Sans`** typography, color-coded pill action buttons with inline SVG icons, instant **AR ↔ EN** toggle, toast notifications, and lazy-loaded routes.
- **Products (`/products`):** Debounced search, `lowStockOnly` switch, server-side pagination, low-stock badges, Create/Edit Reactive Form modals, Delete confirmation modal, and Stocktake (`Adjust`) modal.
- **Receive / Issue (`/stock/receive`, `/stock/issue`):** Single reusable component driven by route mode with dynamic `FormArray` lines, row-level server error mapping (`rowId`), double-submit prevention, and no `unitCost` field anywhere in `issue` mode. Dynamic form labels wrap each control via `<label class="field-wrap" [attr.for]="...">` alongside `[id]` for full accessibility and clean static analysis.
- **Movements (`/movements`, `/products/:id/movements`):** Product selector, route ID validation, distinct visual badges for `Receive` / `Issue` / `Adjust`, UTC timestamps formatted cleanly, and pagination.
- **Valuation (`/reports/valuation`):** Grand total KPI card, product count, 2-decimal valuation table with footer total, and refresh action.

---

## Design Decisions & Technical Notes

- **Production deployment configuration:** Before deploying outside localhost, update **both** `apiBaseUrl` in `web/src/environments/` (`environment.ts` / `environment.development.ts`) **and** `Cors:AllowedOrigins` in `api/MiniStock.API/appsettings.json`.
- **Unknown product status codes:** `/api/products/{id}` and `/api/products/{id}/movements` return **`404 Not Found`**, whereas `/api/stock/*` documents return **`400 Bad Request`** (matching the task specification).
- **Pagination normalization:** Out-of-range `page` / `pageSize` parameters are normalized via `PaginationDefaults.Normalize` (`page < 1 → 1`, `pageSize < 1 → 10`, `pageSize > 100 → 100`).
- **Safe `Adjust` payload:** `AdjustStockRequest.CountedQuantity` is `decimal?` so an omitted JSON field never silently defaults to `0`.
- **Route `{id}` binding:** Routes omit `:int` so invalid IDs like `/api/products/abc` return a unified `400 ProblemDetails` response instead of an empty `404`.
- **Single-origin CORS `Vary: Origin`:** ASP.NET Core `CorsService` omits `Vary: Origin` for single-origin policies while still sending `Access-Control-Allow-Origin: http://localhost:4200` on `200`/`400`/`404`/`409` responses. `ExceptionHandlingMiddleware` preserves all `Access-Control-*` and `Vary` headers across `Response.Clear()`.
- **Display rounding note:** `roundQuantityForDisplay` in the frontend uses JS `Math.round` (rounds `-1.2345` toward `+∞` to `-1.234`) strictly for preview display; all authoritative financial math runs on the backend with C# `decimal` and `MidpointRounding.AwayFromZero`.
- **Lean dependencies:** Zero third-party runtime/UI libraries added (no AutoMapper, FluentValidation, Moq, FluentAssertions, Angular Material, or Tailwind). `xUnit` (backend) and `vitest`/`jsdom` (frontend) are strictly test/dev dependencies and are excluded from production bundles.
- **TypeScript 6.0.3 compatibility:** `web/tsconfig.json` explicitly configures `"module": "ES2022"`, `"moduleResolution": "bundler"`, `"strict": true`, and `"forceConsistentCasingInFileNames": true` (also enabled in `tsconfig.app.json` and `tsconfig.spec.json`) alongside `web/.vscode/settings.json` for seamless IDE, cross-OS, and CLI builds.

---

## What Was Skipped

To keep the assessment focused, accurate, and thoroughly tested within the time box, the following items were intentionally omitted:

- **Authentication & Role-Based Access Control:** Not requested in the specification; skipped so effort stayed focused on costing accuracy, transactional safety, concurrency enforcement, and automated tests.
- **Multi-Warehouse, Supplier Management & CSV/PDF Exports:** Out of scope for the core single-kitchen inventory workflow.
- **Dockerization & Cloud CI/CD Pipelines:** Kept local-first (`dotnet run` + `npm start` with automatic SQLite migration and seeding) for straightforward local evaluation.
- **Automated Interactive Browser E2E Suite (Playwright/Cypress):** Automated Chrome DevTools UI clicking could not connect locally (`DevToolsActivePort` `ENOENT` in the default Chrome profile); integration was verified instead through live HTTP/CORS checks across all 6 SPA routes and API endpoints, `80` backend xUnit tests (including real parallel SQLite concurrency), `40` frontend Vitest unit tests, and manual browser inspection.
