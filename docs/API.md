# API reference

Interactive documentation with request/response models: `/swagger` (Development). All endpoints except
`/api/auth/*` require `Authorization: Bearer <token>`.

| Method | Route | Roles | Purpose |
|---|---|---|---|
| POST | /api/auth/login | anonymous | Sign in, returns token and role |
| POST | /api/auth/register | anonymous | Create a student account |
| GET | /api/services | any | List services (Admin also sees inactive ones) |
| GET | /api/services/{id} | any | One service |
| GET | /api/services/{id}/information | any | Description, eligibility, documents, instructions |
| PUT | /api/services/{id}/information | Admin | Maintain service information |
| POST / PUT | /api/services, /api/services/{id} | Admin | Create / update / (de)activate a service |
| GET | /api/departments | any | List departments |
| POST / PUT | /api/departments, /api/departments/{id} | Admin | Create / update / (de)activate a department |
| POST | /api/ServiceRequests | Student | Submit a Certificate or Enrollment Confirmation request |
| GET | /api/ServiceRequests/my-requests | Student | Own requests |
| GET | /api/ServiceRequests/{id} | Student | Own request details |
| POST | /api/ServiceRequests/{id}/cancel | Student | Cancel while Submitted |
| GET | /api/ServiceRequests/department | Employee | Department requests |
| PUT | /api/ServiceRequests/{id}/status | Employee | Change status (reason required for Rejected) |
| GET | /api/appointments/slots?serviceId= | any | Future slots with free capacity |
| POST | /api/appointments/slots | Admin | Create a slot (default capacity 10) |
| PUT | /api/appointments/slots/{id}/capacity | Admin | Change capacity |
| POST | /api/appointments | Student | Book a slot |
| GET | /api/appointments/my | Student | Own appointments |
| POST | /api/appointments/{id}/cancel | Student | Cancel (>= 6 hours before start) |
| GET | /api/appointments/department | Employee | Department appointments |
| POST | /api/appointments/{id}/check-in | Employee | Record attendance |
| POST | /api/appointments/{id}/no-show | Employee | Record no-show (after the window ended) |
| POST | /api/appointments/{id}/complete | Employee | Mark a checked-in appointment completed |
| POST | /api/complaints | Student | Submit a complaint |
| GET | /api/complaints/my | Student | Own complaints |
| GET | /api/complaints | Employee, Manager | Staff view (employee: own department + unassigned) |
| PUT | /api/complaints/{id}/department | Employee, Manager | Assign the responsible department |
| PUT | /api/complaints/{id}/status | Employee | Update status (assigned department only) |
| GET | /api/notifications/my | any | Own notifications |
| PUT | /api/notifications/{id}/read, /api/notifications/read-all | any | Mark as read |
| GET | /api/dashboard | Manager, Admin | Indicators from real data |
| GET | /api/admin/users | Admin | List accounts |
| POST | /api/admin/staff | Admin | Create Employee / Manager / Admin account |
| PUT | /api/admin/users/{id}/status | Admin | Activate / deactivate an account |

## Error format

Failures return `{ "message": "..." }` with a matching status: 400 validation, 401 bad credentials or token,
403 not allowed, 404 not found (also used to hide other users' records), 409 conflict (full slot, duplicate, wrong status).
