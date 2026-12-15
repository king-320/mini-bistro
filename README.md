# Mini Bistro — Full-Stack Restaurant Management System

Full-stack menu & order management system built with **ASP.NET Core (Clean Architecture + EF Core + SQLite)** and **Angular 22 (Zoneless + Signals + Bilingual AR/EN RTL/LTR)**.

## Architecture
- **Backend (backend/)**: MiniBistro.Domain, MiniBistro.Application, MiniBistro.Infrastructure, MiniBistro.API
- **Frontend (frontend/)**: Feature-based structure (core/, shared/, features/) with Lazy Loading and Signals.

## Business Pricing Rules (Enforced Server-Side)
- Orders with subtotal >= **500 EGP** unlock a **10% discount** on **Food** items only (**Drink** items excluded).
- Maximum discount cap is **100 EGP** per order.
- Deleting a menu item referenced in an existing order returns **409 Conflict**.

## Running Locally

### 1. Backend API (http://localhost:5235)

    cd backend/MiniBistro.API
    dotnet run

### 2. Frontend Angular (http://localhost:4200)

    cd frontend
    npm install
    npx ng serve -o