# Integration changelog

What was found when the team's branches were merged, and what was done about it.

## Conflicts and defects fixed

| Problem | Fix |
|---|---|
| Leftover files of the old single-project layout in `Backend/` (`Program.cs`, `USMS.csproj`, `USMS.csproj.Backup.tmp`, `appsettings.json`, `Properties/`) would compile every `.cs` file twice if opened | Removed. The solution now builds only `USMS.Core`, `USMS.Infrastructure`, `USMS.API` and `USMS.Tests` |
| No connection string, no authentication, no CORS, no seeding in `Program.cs` | Added: connection string, Identity + JWT, role seeding, CORS policy, global error handler, front-end hosting |
| Only `ServiceRequests` had endpoints | Added services, information, departments, appointments, complaints, notifications, dashboard and admin endpoints |
| `Complaint.ResponsibleDepartmentId` was required, but the SRS says the department is chosen later by an employee (BR-09) | Made nullable; default status changed from `Pending` to `Submitted` |
| `Appointment` default status was `Pending` (SRS: `Booked`) | Changed to `Booked` |
| Duplicate bookings were only prevented in code | Added a filtered unique index on `(AppointmentSlotId, StudentId)` for non-cancelled bookings |
| Request responses had no rejection reason or student name, and status changes sent no notification | Added `RejectionReason` and `StudentName` to the response and a notification on each status change |
| Missing XML documentation / Swagger comments | Enabled documentation files in every project and wired them into Swagger |
| `appsettings.Development.json` was ignored by Git, so teammates could not run the demo | Removed it from `.gitignore` (it contains no secrets) |

## Decisions to confirm with the team

* The front end calls the existing `ServiceRequestsController` routes (`my-requests`, `department`, `status`).
* `Database:EnsureCreated` is a development shortcut. Before the final delivery one person creates the EF migration and switches to `UseMigrations`.
* The JWT key in `appsettings.json` is a placeholder and must be replaced outside development.
