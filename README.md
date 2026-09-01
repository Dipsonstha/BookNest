# BookNest

A consumer-to-consumer marketplace for new and second-hand books.

The platform is being rebuilt from a React + PHP + MySQL prototype onto Next.js,
ASP.NET Core and SQL Server, reusing the CMSEngineV2 engine at `D:\NewCMS` for identity,
roles, categories, media and content. The full audit and migration plan that this work
follows is recorded separately; the summary is in `docs/architecture.md`.

## Layout

```
src/BookNest.Domain           Entities, value objects, enums, domain rules. No framework references.
src/BookNest.Infrastructure   EF Core, SQL Server, storage and external-service adapters.
src/BookNest.Api              ASP.NET Core Web API. The only deployable in this solution today.
tests/BookNest.Tests          Unit and integration tests.

bookstore-frontend            LEGACY React SPA. Still running; decommissioned at the end of the migration.
bookstore-backend             LEGACY PHP endpoints. Do not extend - see the audit's security findings.
```

`BookNest.Web` (Next.js) joins the tree later in the migration.

## Requirements

| | |
|---|---|
| .NET SDK | 10.0 (`dotnet --version`) |
| SQL Server | 2022 Express or later, reachable as `.\SQLEXPRESS` |
| Node.js | 22+ (for the storefront, once it exists) |
| CMSEngineV2 | Expected at `D:\NewCMS`. Required to build the tests, which verify that BookNest and the CMS hash passwords identically. |

## First-time setup

The API refuses to start without a connection string, and there is no default baked into
the source. Set it once per machine:

```bash
dotnet user-secrets set "ConnectionStrings:BookNest" "Data Source=SOLVEETECH\SQLEXPRESS;Initial Catalog=booknest;Integrated Security=True;Persist Security Info=False;Pooling=True;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;" --project src/BookNest.Api
```

Secrets never go in `appsettings.json`. Local development reads them from user-secrets;
deployed environments read them from environment variables
(`ConnectionStrings__BookNest`).

## Running

```bash
dotnet run --project src/BookNest.Api --launch-profile http
```

The API listens on <http://localhost:5280>.

| Endpoint | Purpose |
|---|---|
| `/health/live` | Liveness. Does not touch the database, so an outage never triggers a restart. |
| `/health/ready` | Readiness. Reports every dependency, database included. |
| `/health` | All checks, with per-check timings. |
| `/openapi/v1.json` | OpenAPI document. Development only. |

Keep `/health` off the public reverse-proxy surface: it names failing dependencies.

## Testing

```bash
dotnet test
```

## Database

BookNest shares the `booknest` database with CMSEngineV2 and uses `AppUser` as its single
identity. The boundary is enforced, not conventional:

- EF Core owns the `Mkt*` tables and nothing else.
- The CMS's Dapper and stored-procedure stacks own `App*` and `Cms*` and never touch `Mkt*`.
- Identity is read through a read-only adapter, never mapped as an EF entity.

A third schema (`Movie*`) belonging to an unrelated application also lives in this
database. It has no owner in this project and must be left alone.

`booknest` was created on 1 September 2026 as a copy of the older `CMS` database, so it
carries the full CMS schema — `App*`, `Cms*` and `Movie*` — and 14 development user
accounts. `CMS` itself is superseded; nothing new should be pointed at it.

The API's connection string differs from the CMS's in one respect: `Pooling=True`. The
CMS opens and disposes a connection per call and can afford not to pool, but an API under
load pays a full TCP and authentication handshake on every request without it.

`D:\NewCMS\CMSEngineV2\scripts\scripts.sql` is a stale 2024 snapshot and does not describe
the deployed schema. Query the live database instead.
