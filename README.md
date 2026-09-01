# BookNest

A consumer-to-consumer marketplace for new and second-hand books.

The platform is being rebuilt from a React + PHP + MySQL prototype onto Next.js, ASP.NET Core
and SQL Server. The existing CMSEngineV2 application is the backend: it keeps doing everything
it does today and gains the BookNest marketplace API alongside it.

## Layout

```
frontend/                     Next.js storefront. Not started yet.

backend/                      ASP.NET Core 8. One application, two responsibilities.
├── CMSEngineV2/              the host - existing CMS, unchanged
├── Marketplace/              NEW - marketplace entities, rules, EF Core, services
├── Marketplace.Tests/        NEW - marketplace tests
├── CMSEngineV2.Tests/        existing 614-test regression suite
└── LogicLayes/ ModelEntities/ CommonServices/ DapperCrud/
    SQLHelpers/ EmailHelpers/ UserAgent/          existing CMS projects, untouched

legacy/                       Reference only. Not part of production.
├── bookstore-frontend/       the React SPA being replaced
└── bookstore-backend/        the PHP endpoints being replaced
```

`BookNest.slnx` covers everything; `backend/CMSEngineV2.sln` is the same set for backend-only
work.

## Requirements

| | |
|---|---|
| .NET SDK | 8.0 or later (the backend targets net8.0) |
| SQL Server | 2022 Express or later, reachable as `SOLVEETECH\SQLEXPRESS` |
| Node.js | 22+ (for the storefront, once it exists) |

## First-time setup

The backend reads its configuration from `backend/CMSEngineV2/appsettings.json`, which is
**not committed** — it holds the database connection string, the reset-token encryption
passphrase and the reCAPTCHA secret. Copy the example beside it and fill in the values:

```bash
cp backend/CMSEngineV2/appsettings.example.json backend/CMSEngineV2/appsettings.json
```

`EncryptionConfig:PassPhrase` signs password-reset links. Generate at least 32 random
characters; the application refuses to issue tokens with a weak or missing key.

## Running

```bash
dotnet run --project backend/CMSEngineV2 --launch-profile http
```

- CMS admin — <http://localhost:5183/account/login>
- Marketplace API — `http://localhost:5183/api/...` (not built yet)

## Testing

```bash
dotnet test
```

Two suites run: `CMSEngineV2.Tests` (614) and `Marketplace.Tests`. **The CMS suite is a
regression baseline — it must stay green, and its tests are never edited to make a change
pass.**

## Architecture

```
Next.js  ──HTTPS──▶  ASP.NET Core (backend)  ──▶  SQL Server "booknest"
                     ├── existing CMS  (cookie auth, Razor, Dapper + stored procedures)
                     └── marketplace API (/api/*, JWT auth, JSON, EF Core)
```

A modular monolith on purpose. The two halves share a process and a database but not their
pipelines: `/api/*` gets JWT authentication, JSON problem details and its own CORS policy,
while every existing CMS route keeps the cookie authentication, Razor views and error pages it
has today.

### Data access

Two stacks, with a strict boundary:

- **EF Core owns the `Mkt*` tables and nothing else**, through `MarketplaceDbContext`. No
  `App*`, `Cms*` or `Movie*` table is mapped, so no generated migration can alter one.
- **The CMS keeps Dapper and its 127 stored procedures.** It is not being converted.
- **Identity is shared, not duplicated.** Marketplace rows reference `AppUser.UserID` directly;
  there is no marketplace user table. `AppUser` is read through the existing stored procedures.

### Book and listing are separate

A `Book` is the work — title, ISBN, authors. A `Listing` is one seller's offer of that book at
a condition and price. Several sellers can list the same book, which the legacy schema could
not express because one row was both.

## Database

`booknest` on `SOLVEETECH\SQLEXPRESS`. It carries the full CMS schema plus, historically, the
tables of several unrelated applications. Nothing existing is renamed, dropped or altered; the
marketplace schema is purely additive.

`backend/scripts/scripts.sql` is a stale 2024 snapshot and does not describe the live schema.
Query the database instead.

**`Pooling=False` is deliberate and required.** It is a known scalability consideration for a
public API — every request pays a full TCP and authentication handshake — and is to be
revisited during load testing, not changed silently.
