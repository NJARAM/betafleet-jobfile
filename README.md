# BetaFleet Job File

Full-stack implementation of the BetaFleet Job File prototype. A job file is opened once. Clearing & Forwarding, Warehousing, Distribution & Courier and Transit Transport each work their leg of it. Hand-overs, costs, documents, trips and invoices all roll up to the same file.

| Layer | Stack |
| --- | --- |
| API | ASP.NET Core 11 minimal APIs, EF Core 11, Npgsql |
| Database | PostgreSQL 19 |
| Web | React 19, React Router 8, TanStack Query 5, Vite 8, TypeScript 7 |
| Runtime | Docker Compose (postgres, api, web via nginx) |

## Run it

```powershell
docker compose up -d --build
```

| URL | What |
| --- | --- |
| http://localhost:5181 | Web app |
| http://localhost:5181/docs | API reference (Scalar / OpenAPI) |
| http://localhost:5181/health | Health check |
| localhost:5434 | PostgreSQL (`betafleet` / `betafleet`) |

The ports don't clash with BetaWMS or the TMS demo. On first start the API applies EF migrations and loads the prototype's sample data. To start again from clean data:

```powershell
docker compose down -v; docker compose up -d --build
```

## Modules

- **Job files**: control tower, job list, job 360 (legs, timeline, documents, charges and margin, cargo and trips, hand-overs), open-job wizard, hand-over queue.
- **Clearing & Forwarding**: six-stage customs entries (release automatically hands over to the next unit), container tracking with ISO 6346 check digits and 14-day detention.
- **Transit**: route master with standard trip costs, filling masters (draft → approval → disbursement → shipment order), truck fitness checks, live tracking, GPS alerts, POD.
- **Finance**: billing (consolidated or per unit, VAT on services only, credit-limit warning), "post to SAP" on raise (simulated, as in the prototype), two-level expense approval, profitability by job, unit and customer.
- **Customer portal**: customer view of files, trips, documents and invoices; transport requests that ops review and turn into job files.
- **Fleet**: vehicle and driver register, compliance expiries, workshop (inspection → job card → parts → close), tyre lifecycle, driver app.

## Data model

The app covers only what the prototype has. The schema is normalized: transactions point at reference tables by foreign key, never by typed text.

**Masters:** under **Administration → Masters**, as in the prototype: trucks, trailers, drivers, customers, users, and roles & permissions (what each role can do per module, as the API enforces it). Admins and ops managers edit fleet masters; finance and ops managers edit customers.

**Reference tables:** seeded on first start and used only for dropdowns and keys, with no setup screens. These are business units, countries, currencies, locations, suppliers, entry and container types, job document types, charge and expense types, trip cost items, routes with cost lines and stops, vehicle and compliance document types, mechanics, the inspection checklist, parts, and tyre sizes and positions. Routes are viewed in the Route master.

**Rules the schema enforces:**
- **Foreign keys, not typed text:** every party, unit, vehicle, driver, place and type is a foreign key.
- **One fact in one place:** a job's units are its legs. An expense's unit comes from its expense type. A shipment order points at its filling master.
- **Records in use can't be deleted:** restrict foreign keys protect referenced rows (untick **Active** instead). Only an aggregate's own child rows cascade (job → legs, invoice → lines).
- **Check constraints:** a compliance document belongs to exactly one truck or driver; a tyre is on at most one truck or trailer and a wheel position holds one tyre; stock can't go negative; expense amounts are positive; progress stays 0–100.
- **Snapshots on purpose:** audit entries, invoice lines and portal requests keep text as it was at the time.

**Fixed business rules** (from the prototype, in `AppSettings.cs`): VAT 18% on services only, Finance approval above $1,000, 5% filling-master tolerance, 14 container free days, 4 mm minimum tyre tread.

**Demo data:** the sample customers, fleet and jobs load only when `SEED_SAMPLE_DATA=true`.

## Business rules enforced by the API

- Filling-master lines more than 5% off the route standard need a reason before submission.
- A truck can't be submitted, approved or dispatched if it has an open job card, an overdue service, a tyre under 4 mm, or an expired truck or driver document.
- Expenses over $1,000 need Finance approval after the unit head. Requesters can't approve their own. Rechargeable expenses become disbursement lines once paid.
- Freight becomes billable only after the last POD on the job. A charge can't be invoiced twice.
- A job card closes only when every task is done, and a task can't be marked done while its spare part is still waiting at the store.

## Sign-in and roles

Users sign in with a username and password and get a JWT that lasts 10 hours. The API takes the user's identity only from that signed token. Every `/api` route needs it except `/api/auth/login`.

- **Passwords:** hashed with ASP.NET Identity's PBKDF2 hasher. They must be at least 10 characters and include letters and digits.
- **Lockout:** 5 wrong passwords lock the account for 15 minutes. Sign-in is also limited to 30 attempts per minute per IP.
- **Revocation:** changing a password, an admin reset, a role change or disabling the account cancels the user's existing tokens straight away.
- **Temporary passwords:** new accounts and admin resets get one. Until the user changes it, the account can only reach the change-password screen.
- **Customer accounts:** linked to one customer. They can only see that customer's portal and request transport for it.
- **Driver accounts:** can only see and update their own trips.
- **Staff roles:** clerk, ops manager, unit head, finance, workshop, storekeeper and admin. Each write endpoint checks the role (`Actor.Require`). Admins manage accounts under **Masters → Users**.

**Local demo:** on an empty database, docker compose creates one account per role, all sharing `DEMO_PASSWORD`. The default is in `docker-compose.yml`.

| Username | Role |
| --- | --- |
| `admin` | Administrator |
| `jkimaro` | Ops clerk |
| `smassawe` | Ops manager |
| `asaid`, `mjuma` | Unit heads |
| `lmrema` | Finance |
| `jmollel` | Workshop |
| `nkisanga` | Storekeeper |
| `pbanda`, `sngowi` | Drivers |
| `kmc.portal` | Customer (Kilimanjaro Mining Company) |
| `everdigitio.portal` | Customer (Everdigitio Ltd) |

**Production:** in `.env`, set `JWT_KEY` (`openssl rand -base64 48`), leave `DEMO_PASSWORD` empty and set `ADMIN_PASSWORD`. The first start creates only `admin`, who must change that password at first sign-in and then creates everyone else. Serve it over HTTPS (behind your reverse proxy), because the password and token go over the wire.

## Development

```powershell
docker compose up -d postgres api
cd frontend; npm install; npm run dev
```

The web app runs at http://localhost:5181 with `/api` proxied to the API container. To change the schema, add a migration in a .NET 11 SDK container:

```powershell
docker run --rm -v "${PWD}/backend:/src" mcr.microsoft.com/dotnet/sdk:11.0 bash /src/ef.sh <MigrationName>
```
