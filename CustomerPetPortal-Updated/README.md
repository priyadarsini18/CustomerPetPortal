# PawShield Embrace — Enterprise Customer Pet Insurance Portal

Full-stack **ASP.NET Core 10 Web API** + **React 19 / TypeScript / Tailwind CSS** portal backed by **Supabase PostgreSQL**.

## Features Included
- **Customer Registration & Authentication** (`POST /api/customers`, `POST /api/customers/login`) linked to `Customers` and `Users` tables with ASP.NET Core `PasswordHasher`.
- **MyEmbrace Command Center Dashboard** (`GET /api/customers/{id}/dashboard`) with animated dog & cat mascots, annual limit utilization rings, action alerts, and live Supabase telemetry.
- **Pet Lifecycle Management** (`GET/POST/PUT/DELETE /api/customers/{id}/pets`) with weight, vaccination status, microchip number, color, breed presets, and species-aware animated avatars.
- **Interactive Quote Configurator & Approval** (`POST /api/quotes`, `PUT /api/quotes/{id}/approve`, `POST /api/quotes/{id}/convert`, `GET /api/customers/{id}/quotes`) with live monthly/annual pricing & multi-pet/annual discounts.
- **Policies from Supabase** (`GET/POST /api/customers/{id}/policies`, `GET /api/policies/{policyNumber}`, `POST /api/policies/{policyNumber}/renew`, `POST /api/policies/{policyNumber}/cancel`) with Digital Member ID Card and transaction audit history.
- **Enterprise Veterinary Claims & Adjuster Workbench** (`GET/POST /api/customers/{id}/claims`, `GET /api/claims/eligibility/{policyNumber}`, `POST /api/claims/{claimNumber}/review|approve|reject|request-info`) with itemized vet bill builder, document attachments, live EOB payout calculator, and 3-step adjudication tracker.
- **Profile Editing, Excel Exports & DB Diagnostics** (`PUT /api/customers/{id}`, `GET /api/excel/{entity}/export`, `GET /api/test/db`).

## Running the Unified App (Frontend + Backend)

Set your Supabase PostgreSQL connection string in `SUPABASE_CONNECTION_STRING` or `CustomerPetPortal.API/appsettings.json` (`ConnectionStrings:DefaultConnection`):

```powershell
$env:SUPABASE_CONNECTION_STRING = "Host=db.<project-ref>.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=<your-password>;SSL Mode=Require;Trust Server Certificate=true"
dotnet run --project CustomerPetPortal/CustomerPetPortal.API/CustomerPetPortal.API.csproj
```

Then open:
- **Customer Portal UI**: `http://localhost:5278/`
- **Swagger API Explorer**: `http://localhost:5278/swagger`

## Running Frontend in Vite Dev Mode (Optional)

```powershell
cd CustomerPetPortal/CustomerPetPortal.Web
npm.cmd run dev
```

Vite dev server runs at `http://localhost:5173` and proxies `/api/*` to `http://localhost:5278`.
