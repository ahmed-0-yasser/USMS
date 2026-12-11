# Demo script (about 10 minutes)

Start with `dotnet run --project Backend/USMS.API` and open http://localhost:5214. Keep Swagger open in a second tab.

1. **Idea and scope (1 min).** One portal for certificates, appointments and complaints; four roles; no queue system.
2. **Student journey (3 min)** - `student@usms.edu`
   * Browse Services, open *Enrollment Certificate*: required documents, eligibility, expected time.
   * Submit a Certificate Request. Show it under *My requests* with the progress tracker.
   * Book a *University ID Card* slot; try to cancel the slot that starts in 3 hours (rejected: 6-hour rule); cancel a later one.
   * Send a complaint. Open Notifications: confirmations appear with the unread counter.
3. **Employee (2 min)** - `employee@usms.edu` (Student Affairs)
   * Open Department requests, move the new request to *Under Review*, then reject another with a reason.
   * Attendance: record *No-show* for the past appointment; try it on a future one (rejected).
   * Complaints: assign the new complaint to a department, set it to *Under Investigation*.
   * Switch back to the student: the status change and notifications are visible.
4. **Manager and Admin (2 min)** - `manager@usms.edu`, `admin@usms.edu`
   * Dashboard numbers move after the actions above (calculated from the database).
   * Admin: edit service information, create a slot with capacity 1, deactivate a service, create an employee account.
5. **Quality (2 min).** Show Swagger with the Authorize button, run `dotnet test`, and open the traceability matrix.
6. **Wrap-up.** Innovation and added value: concurrency-safe booking, notifications on every event, role-aware interface,
   demo data seeder, request progress tracker.
