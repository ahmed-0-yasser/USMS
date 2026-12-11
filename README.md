# University Services Management System (USMS)

A web portal for selected university administrative services. Students browse services and requirements,
submit certificate and enrollment-confirmation requests, book appointments, file complaints and receive
in-app notifications. Employees process their department's work, Managers monitor indicators and
Admins manage accounts, departments, services and capacity.

* **Backend:** ASP.NET Core 9 Web API, Entity Framework Core, SQL Server, ASP.NET Core Identity + JWT
* **Frontend:** plain HTML / CSS / JavaScript (no build step), served by the API itself
* **Docs:** Swagger UI, XML documentation, requirements traceability matrix, test plan, demo script

## Run it (5 minutes)

Requirements: .NET 9 SDK and SQL Server LocalDB (installed with Visual Studio) or any SQL Server.

```bash
git clone <repository-url>
cd USMS
dotnet run --project Backend/USMS.API
```

Open **http://localhost:5214** - the API serves the front end from the `Frontend` folder.
Swagger is at **http://localhost:5214/swagger**.

On first start in the Development environment the database is created and filled with demo data
(departments, services, slots, and one account per role):

| Role | Email | Password |
|---|---|---|
| Student | student@usms.edu | Student@123 |
| Employee (Student Affairs) | employee@usms.edu | Employee@123 |
| Employee (Registration) | employee2@usms.edu | Employee@123 |
| Manager | manager@usms.edu | Manager@123 |
| Admin | admin@usms.edu | Admin@123 |

No SQL Server? Open `Frontend/index.html?demo` to try the interface on built-in demo data
(any password works; start the email with `emp`, `man` or `adm` to preview other roles).

## Configuration

`Backend/USMS.API/appsettings.json`:

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string (LocalDB by default) |
| `Jwt:Key` | Signing key, **at least 32 characters. Replace it before deploying** (use user-secrets or an environment variable) |
| `Database:EnsureCreated` | Creates the schema on start (development shortcut) |
| `Database:UseMigrations` | Applies EF migrations on start (use instead of `EnsureCreated`) |
| `Seed:DemoData` | Inserts the demo data above |
| `Cors:Origins` | Allowed browser origins in production (empty = any origin, development only) |

### Using migrations instead of `EnsureCreated`

Agree once as a team who creates the migration, then:

```bash
dotnet ef migrations add InitialCreate --project Backend/USMS.Infrastructure --startup-project Backend/USMS.API
```

and set `Database:UseMigrations` to `true` (and `EnsureCreated` to `false`).

## Tests

```bash
dotnet test
```

The suite covers authorization-sensitive rules, status transitions, capacity, duplicate booking and the
six-hour cancellation rule (see `docs/TEST_PLAN.md`).

## Solution layout

```
Backend/
  USMS.Core            entities, DTOs, service interfaces, Result type, constants
  USMS.Infrastructure  EF Core DbContext + configurations, service implementations, seeder
  USMS.API             controllers, JWT, Swagger, Program.cs
Frontend/              index.html, style.css, app.js
USMS.Tests/            xUnit tests (EF Core in-memory)
docs/                  architecture, traceability matrix, test plan, demo script, ERD
```

Request flow: **Controller -> Service (business rules) -> DbContext**. Controllers never trust identifiers
from the client: the student or employee is always resolved from the signed-in user.

## More documentation

* `docs/ARCHITECTURE.md` - layers, security model, key design decisions
* `docs/REQUIREMENTS_TRACEABILITY.md` - every SRS requirement mapped to code and tests
* `docs/API.md` - endpoint reference
* `docs/TEST_PLAN.md` - automated and manual tests
* `docs/DEMO_SCRIPT.md` - a 10-minute walkthrough for the presentation
* `docs/CHANGELOG_INTEGRATION.md` - what was changed while integrating the team's branches
* ## Core Modules & Test Coverage

The system implements 6 core modules covered by **53 automated xUnit tests** (`dotnet test`):

* **Services Catalog & Information:** Browse active university services, eligibility conditions, required documents, and expected processing times.
* **Service Requests (25 tests):** Submit Certificate and Enrollment Confirmation requests, track status transitions (`Submitted` → `Under Review` → `Approved` → `Ready` → `Completed` / `Rejected`), and cancel pending requests.
* **Appointment Slots & Bookings (16 tests):** Manage time slots and capacity (default 10), prevent duplicate and concurrent overbookings, enforce the 6-hour cancellation rule, and record attendance (`CheckedIn`, `NoShow`, `Completed`).
* **Complaints Management (8 tests):** Submit general complaints, assign responsible departments, and track resolution (`Submitted` → `Under Investigation` → `Resolved`).
* **Notifications & Dashboard (4 tests):** Automatic in-app notifications on status changes and real-time operational KPIs for managers.
* **Authentication & Role-Based Access:** JWT authentication supporting four roles (`Student`, `Employee`, `Manager`, `Admin`).

