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
├── CMSEngineV2.Tests/        existing 714-test regression suite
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

Serves <http://localhost:5183>.

- CMS — <http://localhost:5183/> and <http://localhost:5183/account/login>
- Marketplace API — <http://localhost:5183/api/health>, `/api/books`, `/api/listings`

There is a second profile, `https`, which binds **both** `https://localhost:7222` and
`http://localhost:5183`. Use it when running the tests — see below.

```bash
dotnet run --project backend/CMSEngineV2 --launch-profile https
```

## Testing

**Most of both suites are end-to-end tests that drive a running site over HTTP.** They fail
rather than skip when nothing is listening, so a bare `dotnet test` on a fresh checkout
produces a wall of connection failures. That is deliberate — a green run always means the
tests really executed — but it means the site has to be up first.

The two suites expect different addresses:

| Suite | Expects |
|---|---|
| `Marketplace.Tests` | `http://localhost:5183`, overridable with `BOOKNEST_TEST_BASEURL` |
| `CMSEngineV2.Tests` | `https://localhost:7222`, not overridable |

The `https` profile serves both addresses, so it is the one to use for a full run. Note that
under that profile `UseHttpsRedirection` has somewhere to redirect to, so `http://localhost:5183`
answers `307` — which is why the marketplace suite needs the override below.

**1. Start the backend, with the expiry sweep turned off**

```bash
Marketplace__Checkout__ExpirySweepEnabled=false dotnet run --project backend/CMSEngineV2 --launch-profile https
```

The flag matters. The expiry tests create real orders, backdate them and then run the sweep
themselves; the background worker would otherwise expire those fixtures first and the
assertions would race it. See [Order expiry](#order-expiry).

**2. Verify it is up**

```bash
curl -k https://localhost:7222/api/health
```

Expect `{"status":"healthy","component":"marketplace-api",...}`.

**3. Run the marketplace suite**

```bash
BOOKNEST_TEST_BASEURL=https://localhost:7222 dotnet test backend/Marketplace.Tests/Marketplace.Tests.csproj
```

Expect 273 passed.

**4. Run the CMS suite**

```bash
dotnet test backend/CMSEngineV2.Tests/CMSEngineV2.Tests.csproj
```

714 tests. **The CMS suite is a regression baseline — it must stay green, and its tests are
never edited to make a change pass.**

If you only want the marketplace, the `http` profile is simpler: start it the same way, with
`Marketplace__Checkout__ExpirySweepEnabled=false`, then run step 3 without the
`BOOKNEST_TEST_BASEURL` prefix. The CMS end-to-end tests will fail under that profile because
nothing is listening on 7222.

## EF Core tooling

The marketplace owns the `Mkt*` tables through `MarketplaceDbContext`. Restore the pinned
tool first:

```bash
dotnet tool restore
```

Then point EF at the marketplace project **on its own**:

```bash
dotnet ef migrations list --project backend/Marketplace
```

Do not pass `--startup-project backend/CMSEngineV2`. That is the usual pattern for a class
library, and here it fails with *"startup project doesn't reference
Microsoft.EntityFrameworkCore.Design"* — `Marketplace.csproj` references that package with
`PrivateAssets="all"`, so it does not flow to the host.

It is not needed anyway: `MarketplaceDbContextFactory` implements `IDesignTimeDbContextFactory`,
so the tools build the context themselves. It takes the connection string from
`BOOKNEST_CONNECTION` if set, and otherwise reads `backend/CMSEngineV2/appsettings.json` — the
same uncommitted file the application uses. Nothing is hardcoded, and if neither is available
the tools stop with an explanation rather than falling back to a default server.

## Order expiry

Stock is reserved the moment an order is created, so an abandoned checkout holds real
inventory. A background worker inside the application gives it back: every interval it looks
for orders still `Pending` past their window, cancels them and returns the reserved quantity
to the listing.

| Setting (`Marketplace:Checkout`) | Default | What it does |
|---|---|---|
| `OnlineUnpaidExpiryMinutes` | `15` | How long an unpaid online order holds its stock |
| `CashPendingExpiryDays` | `7` | How long a cash-on-delivery order waits for the seller |
| `ExpirySweepEnabled` | `true` | Whether this instance runs the worker |
| `ExpirySweepIntervalSeconds` | `60` | Seconds between sweeps |
| `ExpirySweepBatchSize` | `200` | Most orders expired in one sweep |

The two windows are deliberately different. An online order still `Pending` is a buyer who
closed the tab at the payment provider; a cash order still `Pending` is a seller who has not
opened their dashboard yet. Cancelling the second on the first's timetable would kill
legitimate orders within the hour.

**Safe on more than one instance, with no distributed lock.** Each order is claimed with a
conditional `UPDATE ... WHERE Status = Pending`, so exactly one sweep can take it and only the
sweep that took it returns the stock. A second instance, a second sweep or a restart mid-sweep
all end up doing nothing rather than doing it twice.

**The payment is shared.** One checkout across several sellers produces one order per seller
but a single payment. Expiring one of those orders cancels the payment only once no order from
that checkout is still active — otherwise a confirmed order would be left permanently
unpayable, since a cancelled payment is terminal.

To turn the worker off for one instance, or for a test run:

```bash
Marketplace__Checkout__ExpirySweepEnabled=false dotnet run --project backend/CMSEngineV2 --launch-profile https
```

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
