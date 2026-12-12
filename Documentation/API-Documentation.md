# USMS API Documentation

**Project:** University Services Management System (USMS)  
**API:** ASP.NET Core Web API  
**OpenAPI version:** `v1`  
**Authentication:** JWT Bearer Token

> This document was prepared by inspecting the controllers, DTOs, and `Program.cs` in the supplied project ZIP. It documents the endpoints defined in the source code. Runtime response examples and exact validation/error messages may vary by service implementation and database state. For the definitive generated OpenAPI specification, run the API and export `/swagger/v1/swagger.json`.

## 1. Base URL

The project launch settings define these local URLs:

- HTTPS: `https://localhost:7050`
- HTTP: `http://localhost:5214`

Use the URL that is active in your local launch profile. Append the endpoint path shown below.

## 2. Authentication

Most endpoints require a JWT access token.

1. Call `POST /api/auth/login` with a valid email and password.
2. Copy the `token` value from the response.
3. In Swagger, click **Authorize** and enter the token as a Bearer token (Swagger's security scheme is configured as HTTP Bearer).
4. Call the protected endpoints.

Student registration and login are anonymous. Role restrictions are listed per endpoint where they are explicitly configured in the controllers.

### 2.1 Login

`POST /api/auth/login`  
**Access:** Anonymous

Request body:
```json
{
  "email": "student@example.com",
  "password": "YourPassword123!"
}
```

Success response (`AuthResponseDto`):
```json
{
  "token": "<JWT>",
  "expiresAt": "2026-12-11T12:00:00Z",
  "role": "Student",
  "fullName": "Student Name"
}
```

The controller documentation specifies `200` for success, `401` for invalid credentials, and `403` for a deactivated account.

### 2.2 Student registration

`POST /api/auth/register`  
**Access:** Anonymous

Request body:
```json
{
  "fullName": "Student Name",
  "studentNumber": "20260001",
  "email": "student@example.com",
  "password": "YourPassword123!"
}
```

The password DTO requires at least 8 characters. The controller documentation specifies `200` for success, `400` for invalid data, and `409` when the student number is already used. A successful response contains the authentication response fields shown above.

## 3. Admin account management

All endpoints in this section require the **Admin** role.

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/admin/users` | Lists user accounts. |
| POST | `/api/admin/staff` | Creates an Employee, Manager, or Admin account. |
| PUT | `/api/admin/users/{id}/status` | Activates or deactivates an account. |

### Create staff account

`POST /api/admin/staff`

Request body:
```json
{
  "fullName": "Employee Name",
  "email": "employee@example.com",
  "password": "YourPassword123!",
  "role": "Employee",
  "departmentId": 1
}
```

`role` is one of `Employee`, `Manager`, or `Admin`. `departmentId` is required for an Employee according to the DTO documentation.

### Change account status

`PUT /api/admin/users/{id}/status`

Request body:
```json
{
  "accountStatus": "Inactive"
}
```

The controller prevents an Admin from changing their own account status.

## 4. Departments

All endpoints require authentication. Creating and updating departments require the **Admin** role.

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/departments` | Authenticated users | Lists departments. |
| POST | `/api/departments` | Admin | Creates a department. |
| PUT | `/api/departments/{id}` | Admin | Updates or deactivates a department. |

Create/update request body:
```json
{
  "name": "Student Affairs",
  "description": "Handles student services",
  "isActive": true
}
```

## 5. Services and service information

All endpoints require authentication. Creating, updating, and editing service information require the **Admin** role.

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/services` | Authenticated users | Lists services. Inactive services are included for Admins only. |
| GET | `/api/services/{id}` | Authenticated users | Gets one service. |
| GET | `/api/services/{id}/information` | Authenticated users | Gets service description, eligibility, required documents, instructions, and expected processing duration. |
| POST | `/api/services` | Admin | Creates a service. |
| PUT | `/api/services/{id}` | Admin | Updates a service, including activation. |
| PUT | `/api/services/{id}/information` | Admin | Creates or replaces service information. |

### Create/update service request body

```json
{
  "name": "Enrollment Certificate",
  "departmentId": 1,
  "isActive": true,
  "supportsAppointments": true
}
```

### Update service information request body

`PUT /api/services/{id}/information`

```json
{
  "description": "An official certificate confirming student enrollment.",
  "eligibilityConditions": "Registered students",
  "requiredDocuments": "Valid student identification",
  "instructions": "Submit the request and follow the status.",
  "expectedProcessingDuration": "3 working days"
}
```

## 6. Student service requests

The controller route is `/api/ServiceRequests`. All endpoints require authentication. The controller checks that the caller has a Student or Employee record for the corresponding operations. The source does not put explicit `[Authorize(Roles = ...)]` attributes on these individual actions; access is also checked in the action logic.

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/ServiceRequests` | Creates a service request for the signed-in student. |
| GET | `/api/ServiceRequests/my-requests` | Lists the signed-in student's requests. |
| GET | `/api/ServiceRequests/{id}` | Gets details of a request belonging to the signed-in student. |
| POST | `/api/ServiceRequests/{id}/cancel` | Cancels the signed-in student's request, subject to business rules. |
| GET | `/api/ServiceRequests/department` | Lists requests associated with the signed-in employee's department. |
| PUT | `/api/ServiceRequests/{id}/status` | Updates a request status within the employee's department. |

### Create service request

`POST /api/ServiceRequests`

Request body:
```json
{
  "requestType": "Certificate Request",
  "serviceId": 1,
  "certificateType": "Enrollment Certificate",
  "purpose": "University application",
  "academicYear": "2026/2027",
  "semester": "second",
  "notes": "Test request"
}
```

`certificateType`, `academicYear`, `semester`, and `notes` are optional in the DTO. `requestType` and `purpose` are required; `serviceId` must be a positive integer.

The action returns `201 Created` when creation succeeds. It can return `400 Bad Request` for invalid request data, `401 Unauthorized` when there is no authenticated user, or `403 Forbidden` when the authenticated user has no Student record.

### Update request status

`PUT /api/ServiceRequests/{id}/status`

Request body:
```json
{
  "status": "Under Review",
  "rejectionReason": null
}
```

`rejectionReason` is optional and limited to 500 characters by the DTO. The action returns `200` when the update succeeds and `400` when the status transition or rejection reason is invalid.

## 7. Appointments

All endpoints require authentication. The role requirements shown below are explicitly configured in the controller.

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/appointments/slots` | Authenticated users | Lists future slots with available capacity. Optional query parameter: `serviceId`. |
| POST | `/api/appointments/slots` | Admin | Creates an appointment slot. Default capacity is 10. |
| PUT | `/api/appointments/slots/{id}/capacity` | Admin | Changes a slot's capacity. |
| POST | `/api/appointments` | Student | Books a slot. |
| GET | `/api/appointments/my` | Student | Lists the signed-in student's appointments. |
| POST | `/api/appointments/{id}/cancel` | Student | Cancels an appointment, at least six hours before it starts. |
| GET | `/api/appointments/department` | Employee | Lists appointments for the employee's department. |
| POST | `/api/appointments/{id}/check-in` | Employee | Records student attendance. |
| POST | `/api/appointments/{id}/no-show` | Employee | Marks an appointment as NoShow after its appointment window has ended. |
| POST | `/api/appointments/{id}/complete` | Employee | Marks a checked-in appointment as completed. |

### Create appointment slot

`POST /api/appointments/slots`

```json
{
  "serviceId": 1,
  "startTime": "2026-12-15T09:00:00Z",
  "endTime": "2026-12-15T09:30:00Z",
  "capacity": 10
}
```

The DTO default for `capacity` is `10`; the allowed DTO range is 1–1000. Times are documented as UTC.

### Update slot capacity

`PUT /api/appointments/slots/{id}/capacity`

```json
{
  "capacity": 15
}
```

### Book an appointment

`POST /api/appointments`

```json
{
  "slotId": 1
}
```

The controller documentation specifies a conflict response (`409`) if the slot is full or the student has already booked it.

The available-slots endpoint accepts an optional query string, for example:
`GET /api/appointments/slots?serviceId=1`

## 8. Complaints

All endpoints require authentication. Student actions are restricted to the **Student** role. Staff listing/assignment is available to **Employee** and **Manager**; updating complaint status is restricted to **Employee**.

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/complaints` | Student | Submits a general complaint. |
| GET | `/api/complaints/my` | Student | Lists the signed-in student's complaints. |
| GET | `/api/complaints` | Employee, Manager | Lists complaints for staff. Managers see all; Employees see their department's complaints and unassigned complaints. |
| PUT | `/api/complaints/{id}/department` | Employee, Manager | Assigns or changes the responsible department. |
| PUT | `/api/complaints/{id}/status` | Employee | Updates the status of a complaint assigned to the employee's department. |

### Submit complaint

`POST /api/complaints`

```json
{
  "title": "Issue with student service",
  "description": "I need help with my service request.",
  "category": "Service"
}
```

All three fields are required. DTO maximum lengths: title 150, description 700, category 100.

### Assign complaint department

`PUT /api/complaints/{id}/department`

```json
{
  "departmentId": 1
}
```

### Update complaint status

`PUT /api/complaints/{id}/status`

```json
{
  "status": "Under Investigation"
}
```

The complaint DTO describes the statuses as `Submitted`, `Under Investigation`, or `Resolved`.

## 9. Notifications

All endpoints require authentication and operate on the signed-in user's notifications.

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/notifications/my` | Lists the user's notifications, newest first. |
| PUT | `/api/notifications/{id}/read` | Marks one notification as read. |
| PUT | `/api/notifications/read-all` | Marks all the user's notifications as read. |

The notification response contains `id`, `title`, `message`, `type`, `isRead`, and `createdAt`. The documented notification types are `Request`, `Appointment`, `Complaint`, and `General`.

## 10. Dashboard

`GET /api/dashboard`  
**Access:** Manager or Admin

Returns operational indicators calculated from database records:

- `requestsInProgress`
- `requestsCompleted`
- `appointmentsToday`
- `complaintsOpen`
- `complaintsResolved`

## 11. General response and error notes

- Protected endpoints require a valid JWT Bearer token.
- `400 Bad Request` is used for validation or business-rule failures in the actions that explicitly return it.
- `401 Unauthorized` indicates missing/invalid authentication or invalid login credentials, as applicable.
- `403 Forbidden` indicates that the user does not have the required role or associated Student/Employee record.
- `404 Not Found` and `409 Conflict` may be returned by the shared result mapping for service-level not-found and conflict results.
- A successful action using the shared `ToResponse` helper returns `200 OK` when it has a value, or `204 No Content` when it has no value. Some controller actions return their own status codes, such as `201 Created`.

## 12. Export the generated Swagger/OpenAPI JSON

To include the machine-readable API specification in the repository:

1. Run the USMS API project in Development.
2. Open `https://localhost:7050/swagger/v1/swagger.json` (use the active HTTPS port if it differs).
3. Save the response as `swagger.json`.
4. Place it beside this file, for example:

```text
Documentation/
├── API-Documentation.md
└── swagger.json
```

The project configures Swagger document title `USMS API`, version `v1`, and JWT Bearer authentication.
