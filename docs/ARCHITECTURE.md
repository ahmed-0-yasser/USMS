# Architecture

## Layers

| Layer | Project | Responsibility |
|---|---|---|
| Presentation | `USMS.API` | HTTP endpoints, authentication (JWT), authorization attributes, Swagger, error handling |
| Application / domain | `USMS.Core` | Entities, DTOs, service interfaces, `Result` type, role and status constants |
| Infrastructure | `USMS.Infrastructure` | EF Core `ApplicationDbContext`, entity configurations, service implementations, `DbSeeder` |
| Client | `Frontend` | Single-page interface that calls the API with `fetch` |

Dependencies point inward: API -> Infrastructure -> Core. Core depends on nothing else in the solution.

## Security model (SRS 3.1, NFR-01, NFR-02)

* ASP.NET Core Identity stores users and roles; passwords are hashed by Identity.
* `POST /api/auth/login` returns a JWT that carries the user id, name, e-mail and role (FR-001, FR-003).
* Every controller requires authentication; role restrictions use `[Authorize(Roles = ...)]`.
* **Ownership and department scope are enforced in the services**, not in the interface:
  * students are looked up from the token (`IUserDirectory`); an id sent by the client is never trusted;
  * a student asking for another student's appointment, request or notification receives `404`;
  * employees are limited to the department of their `Employee` record (FR-005, BR-07).
* Login returns the same message for an unknown e-mail and a wrong password; deactivated accounts cannot sign in.
* Unhandled errors return a generic message; details go to the log (FR-057, NFR-10).

## Business rules and where they live

| Rule | Location |
|---|---|
| Status transitions of requests, rejection reason | `ServiceRequestService` |
| Capacity, duplicates, six-hour cancellation, attendance | `AppointmentService` |
| Complaint flow and department assignment | `ComplaintService` |
| Service information, activation, history preserved | `CatalogService` |
| Notification creation on every business event | `NotificationFactory` (used by the services) |

## Concurrency (FR-040, NFR-03)

Booking runs in a **serializable transaction** that re-counts active bookings before inserting. A filtered unique
index on `(AppointmentSlotId, StudentId)` where `Status <> 'Cancelled'` is a second line of defence in the database.

## Design decisions

* **Result pattern** instead of exceptions for expected failures; the API maps `ErrorKind` to 400/401/403/404/409.
* **Deactivation instead of deletion** for departments and services (FR-010, BR-12); foreign keys use `Restrict`.
* **UTC everywhere**; the front end converts to local time for display.
* **Frontend served by the API** so there is no CORS setup for the demo; CORS stays configurable for production.
* **Demo seeding** is limited to Development and is idempotent.
