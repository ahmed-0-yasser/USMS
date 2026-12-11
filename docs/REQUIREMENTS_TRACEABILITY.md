# Requirements traceability (SRS v1.1)

Status: **Done** = implemented and covered by the automated tests or by the manual test plan,
**Partial** = implemented with a documented limitation.

| SRS | Requirement (short) | Implementation | Verification |
|---|---|---|---|
| FR-001 | Sign in | `AuthController.Login`, `AccountService.LoginAsync` | Manual M-01 |
| FR-002 | Deny protected functions when not authenticated | `[Authorize]` on every controller; JWT middleware | Manual M-02 |
| FR-003 | Identify role and enforce permissions | Role claim in the JWT, `[Authorize(Roles=...)]` | Manual M-03 |
| FR-004 | Admin manages accounts and roles | `AdminController`, `AccountService` (create, list, activate/deactivate) | Manual M-04 |
| FR-005 | One department per Employee | `AccountService.CreateStaffAsync` requires a department; `Employee.DepartmentId` | Manual M-04 |
| FR-006 | Departments create/update/activate | `DepartmentsController`, `CatalogService` | Manual M-05 |
| FR-007, FR-008 | Services and appointment flag | `ServicesController`, `CatalogService` | Manual M-05 |
| FR-009 | No new requests/bookings for inactive services | `ServiceRequestService.Create` checks `IsActive`; `AppointmentService.BookAsync` | `BookAsync_InactiveService_...`, request tests |
| FR-010, BR-12 | Deactivation keeps history | Deactivate flag, FK `Restrict`, no delete endpoints | Manual M-05 |
| FR-011 - FR-015 | Admin maintains service information | `PUT /api/services/{id}/information`, `CatalogService.UpdateInformationAsync` | Manual M-06 |
| FR-016, FR-017 | Students see information before requesting | `GET /api/services/{id}/information`, service detail page | Manual M-06 |
| FR-018 | Only Admin edits information | `[Authorize(Roles = Admin)]` | Manual M-03 |
| FR-019 | Information changes do not alter history | Information is a separate row; requests reference the service only | By design |
| FR-020, FR-021 | Submit Certificate / Enrollment Confirmation requests | `ServiceRequestsController.Create`, `ServiceRequestService` | Existing request tests |
| FR-022, FR-023 | Unique id, owner; student sees own requests | `my-requests` filtered by the student of the token | Existing request tests |
| FR-024 | Employees process their department's requests | `GET /department`, `PUT /{id}/status` | Existing request tests |
| FR-025, FR-026 | Statuses and valid transitions | `ServiceRequestService.UpdateRequestStatusAsync` | Existing request tests |
| FR-027, BR-02 | Cancel only while Submitted | `CancelRequestAsync` | Existing request tests |
| FR-028 | Rejection reason required | `UpdateRequestStatusAsync` | Existing request tests |
| FR-029 | Update times recorded | `UpdatedAt`; **Partial:** no separate status-history table (SRS: optional) | Existing request tests |
| FR-030 | Slots only for appointment services | `AppointmentService.GetAvailableSlotsAsync` | `GetAvailableSlotsAsync_Excludes...` |
| FR-031 | Appointment records student, service, slot, status, time | `Appointment` + `AppointmentSlot` entities | `BookAsync_FreeSlot_...` |
| FR-032, BR-04 | Default capacity 10, Admin can change it | `CreateSlotDto.Capacity = 10`, `UpdateCapacityAsync` | `CreateSlotAsync_DefaultCapacityIsTen`, `UpdateCapacityAsync_Below...` |
| FR-033, FR-034, BR-06 | Capacity respected; cancelled bookings free it | `BookAsync` counts non-cancelled bookings | `BookAsync_SlotFull_...`, `BookAsync_CancelledBookingFreesCapacity` |
| FR-035, BR-05 | Different services may overlap; no blocking of distinct bookings | No overlap check between services | By design |
| FR-036 | No appointments in the past | `BookAsync`, `CreateSlotAsync` | `BookAsync_PastSlot_...` |
| FR-037, BR-03 | Cancel only >= 6 hours before | `CancelAsync` | `CancelAsync_MoreThan...`, `CancelAsync_LessThan...` |
| FR-038 | Appointment statuses | `AppointmentStatuses` | Tests above |
| FR-039, BR-10 | Employee records attendance and no-show after the window | `CheckInAsync`, `MarkNoShowAsync`, `CompleteAsync` | `MarkNoShowAsync_*`, `CheckInAsync_*` |
| FR-040, FR-041, BR-13, NFR-03 | No overbooking or duplicate under concurrency | Serializable transaction + filtered unique index | `BookAsync_DuplicateBooking_...`; concurrency verified manually M-09 |
| FR-042, BR-15 | No queue tickets | None exist | By design |
| FR-043, BR-08 | Submit a general complaint | `ComplaintsController.Create` | `CreateAsync_SetsSubmittedStatus...` |
| FR-044 | Student sees own complaints | `GET /complaints/my` | `GetMyComplaintsAsync_ReturnsOnlyOwn...` |
| FR-045, BR-09 | Employee/Manager assigns department | `PUT /complaints/{id}/department` | `AssignDepartmentAsync_*` |
| FR-046, FR-047 | Complaint statuses; employee of the department updates | `UpdateStatusAsync` | `UpdateStatusAsync_*` |
| FR-048 | Timestamps | `CreatedAt`, `UpdatedAt` | `UpdateStatusAsync_ValidFlow_...` |
| FR-049, FR-050 | Notifications on defined events | Request status, appointment booked/cancelled, complaint received/assigned/updated | `BookAsync_FreeSlot_...`, `CreateAsync_SetsSubmittedStatus...` |
| FR-051, FR-052 | Read and mark own notifications; no access to others | `NotificationService` filters by user id | `MarkReadAsync_OtherUsersNotification_...` |
| FR-053, FR-054 | Dashboard from real data, scoped to permissions | `DashboardService`, `[Authorize(Manager, Admin)]` | `GetAsync_CountsRealData` |
| FR-055 | Swagger/OpenAPI | Swashbuckle with JWT support and XML comments (Development) | Manual M-10 |
| FR-056, FR-057, NFR-10 | Validation and safe error messages | DataAnnotations, service checks, global exception handler | Manual M-11 |
| BR-01, NFR-01, NFR-02 | Ownership and department scope | Services filter by student/department; 404 for others' records | `CancelAsync_OtherStudents...`, `CheckInAsync_OtherDepartment...` |
| BR-07 | One department per employee | `Employee.DepartmentId` (single) | Manual M-04 |
| BR-11 | Manager and Admin are separate roles | Separate `[Authorize]` role lists | Manual M-03 |
| NFR-04, NFR-05 | Clear status and responsive UI | `Frontend` | Manual M-12 |
| NFR-06 | Maintainability | Layered solution, see ARCHITECTURE.md | Review |
| NFR-07 | Automated tests on sensitive rules | `USMS.Tests` | `dotnet test` |
| NFR-08 | Setup and API documentation | `README.md`, `docs/`, Swagger | Review |
