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
src/BookNest.Api              ASP.NET Core Web API. Serves the storefront.
tests/BookNest.Tests          Unit and integration tests for the API.

cms/                          CMSEngineV2 - the admin and content engine. 9 projects, .NET 8.
cms/CMSEngineV2               The admin web application.
cms/CMSEngineV2.Tests         614-test regression suite.

bookstore-frontend            LEGACY React SPA. Still running; decommissioned at the end of the migration.
bookstore-backend             LEGACY PHP endpoints. Do not extend - see the audit's security findings.
```

`BookNest.Web` (Next.js) joins the tree later in the migration.

`BookNest.slnx` contains everything, so `dotnet build` and `dotnet test` at the root cover
both the API and the CMS. `cms/CMSEngineV2.sln` still works for CMS-only work.

### The CMS was copied in, not referenced

It came from `D:\NewCMS\CMSEngineV2` and now lives here. **This copy is authoritative** -
the original is a read-only reference and changes made there will not reach BookNest.

`cms/Directory.Build.props` deliberately does not import the root one. Without it the CMS
would inherit `net10.0`, warnings-as-errors and nullable reference types, and would stop
building. Raising the CMS to those standards is worth doing, but as its own change with
its own regression run.

## Requirements

| | |
|---|---|
| .NET SDK | 10.0 (`dotnet --version`) |
| SQL Server | 2022 Express or later, reachable as `.\SQLEXPRESS` |
| Node.js | 22+ (for the storefront, once it exists) |
| CMSEngineV2 | In this repository under `cms/`. No external dependency. |

## First-time setup

The API refuses to start without a connection string, and there is no default baked into
the source. Set it once per machine:

```bash
dotnet user-secrets set "ConnectionStrings:BookNest" "Data Source=SOLVEETECH\SQLEXPRESS;Initial Catalog=booknest;Integrated Security=True;Persist Security Info=False;Pooling=True;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;" --project src/BookNest.Api
```

Secrets never go in `appsettings.json`. Local development reads them from user-secrets;
deployed environments read them from environment variables
(`ConnectionStrings__BookNest`).

The CMS reads its own configuration from `cms/CMSEngineV2/appsettings.json`, which is
**not committed** — it holds the database connection string, the reset-token encryption
passphrase and the reCAPTCHA secret. Copy `appsettings.example.json` beside it and fill in
the values:

```bash
cp cms/CMSEngineV2/appsettings.example.json cms/CMSEngineV2/appsettings.json
```

`EncryptionConfig:PassPhrase` signs password-reset links. Generate at least 32 random
characters; the CMS refuses to start issuing tokens with a weak or missing key.

## Running

```bash
dotnet run --project src/BookNest.Api --launch-profile http
```

The API listens on <http://localhost:5280>, the CMS on <http://localhost:5183>:

```bash
dotnet run --project cms/CMSEngineV2 --launch-profile http
```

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
