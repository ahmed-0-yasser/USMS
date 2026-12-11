/* ====== Settings ====== */
const CFG = {
  // The API serves this folder itself (same origin). When index.html is opened straight from disk, call the API on its dev address.
  BASE: location.protocol === 'file:' ? 'http://localhost:5214' : '',
  // Add ?demo to the address (index.html?demo) to run on built-in demo data without the API.
  MOCK: new URLSearchParams(location.search).has('demo'),
  CERTIFICATE_TYPES: ['Enrollment Certificate', 'Graduation Certificate', 'Good Standing Certificate'],
  SEMESTERS: ['First', 'Second', 'Summer'],
  COMPLAINT_CATEGORIES: ['Administrative services', 'Staff conduct', 'Facilities', 'Other'],
  // Allowed status changes, matching the Backend rules.
  TRANSITIONS: {'Submitted': ['Under Review'], 'Under Review': ['Approved', 'Rejected'], 'Approved': ['Ready'], 'Ready': ['Completed']},
  COMPLAINT_FLOW: {'Submitted': ['Under Investigation'], 'Under Investigation': ['Resolved']}
};

const $ = s => document.querySelector(s);
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
// The API returns UTC times; add the missing "Z" so the browser converts them to local time correctly.
const date = d => new Date(/[zZ]$|[+-]\d\d:\d\d$/.test(d) ? d : d + 'Z');
const fmt = d => date(d).toLocaleString('en-GB', {dateStyle: 'medium', timeStyle: 'short'});
const STEPS = ['Submitted', 'Under Review', 'Approved', 'Ready', 'Completed'];
const label = s => ({CheckedIn: 'Checked in', NoShow: 'No-show'}[s] || s);
const tone = s => ['Rejected', 'Cancelled', 'NoShow'].includes(s) ? 'b' : ['Submitted', 'Booked'].includes(s) ? 'w' : '';
const chip = s => `<span class="chip ${tone(s)}">${esc(label(s))}</span>`;
const tok = () => localStorage.getItem('token');
const role = () => localStorage.getItem('role') || 'Student';
const HOME = {Student: '#/services', Employee: '#/staff-requests', Manager: '#/dashboard', Admin: '#/dashboard'};
const NAV = {
  Student: [['services', 'Services'], ['requests', 'My requests'], ['appointments', 'Appointments'], ['complaints', 'Complaints'], ['notifications', 'Notifications']],
  Employee: [['staff-requests', 'Department requests'], ['staff-appointments', 'Attendance'], ['staff-complaints', 'Complaints'], ['notifications', 'Notifications']],
  Manager: [['dashboard', 'Dashboard'], ['staff-complaints', 'Complaints'], ['notifications', 'Notifications']],
  Admin: [['dashboard', 'Dashboard'], ['admin-services', 'Services'], ['admin-users', 'Accounts'], ['notifications', 'Notifications']]
};
const camel = s => s.replace(/-(.)/g, (_, c) => c.toUpperCase());

const CAMPUS = `<svg viewBox="0 0 640 230" preserveAspectRatio="xMidYMax slice" aria-hidden="true"><g fill="#fff">
<rect x="0" y="206" width="640" height="24" fill-opacity=".1"/>
<g fill-opacity=".16"><rect x="40" y="130" width="120" height="76"/><rect x="480" y="130" width="120" height="76"/><rect x="160" y="110" width="40" height="96"/><rect x="440" y="110" width="40" height="96"/></g>
<g fill-opacity=".2">${[56,88,120,496,528,560].map(x => [146,172].map(y => `<rect x="${x}" y="${y}" width="14" height="16"/>`).join('')).join('')}</g>
<g fill-opacity=".24"><polygon points="200,100 320,50 440,100"/><rect x="206" y="104" width="228" height="12"/>
${[216,248,280,344,376,408].map(x => `<rect x="${x}" y="120" width="16" height="72"/>`).join('')}
<rect x="206" y="192" width="228" height="8"/><rect x="196" y="200" width="248" height="8"/></g>
<circle cx="320" cy="84" r="9" fill-opacity=".35"/>
<g fill-opacity=".14"><circle cx="18" cy="188" r="16"/><rect x="16" y="188" width="4" height="18"/><circle cx="622" cy="188" r="16"/><rect x="620" y="188" width="4" height="18"/></g></g></svg>`;

/* ====== API layer (every Backend call goes through here) ====== */
async function api(m, p, b) {
  if (CFG.MOCK) return mock(m, p, b);
  let r;
  try {
    r = await fetch(CFG.BASE + p, {
      method: m,
      headers: {'Content-Type': 'application/json', ...(tok() ? {Authorization: 'Bearer ' + tok()} : {})},
      body: b ? JSON.stringify(b) : undefined
    });
  } catch { throw Error('Cannot reach the server. Is the API running?'); }
  if (r.status === 401 && p !== '/api/auth/login') { logout(); throw Error('Your session expired. Sign in again.'); }
  const t = await r.text(); let j = null;
  try { j = t ? JSON.parse(t) : null; } catch {}
  if (!r.ok) throw Error(j?.message || (j?.errors ? Object.values(j.errors).flat()[0] : '') || `Something went wrong (${r.status})`);
  return j;
}

/* ====== Demo data (only used with ?demo) ====== */
const t0 = h => new Date(Date.now() + h * 36e5).toISOString();
const D = {
  dep: [{id: 1, name: 'Student Affairs', isActive: true}, {id: 2, name: 'Registration', isActive: true}],
  svc: [{id: 1, name: 'Enrollment Certificate', departmentId: 1, departmentName: 'Student Affairs', isActive: true, supportsAppointments: false, description: 'Official proof of enrollment.'},
        {id: 2, name: 'University ID Card', departmentId: 1, departmentName: 'Student Affairs', isActive: true, supportsAppointments: true, description: 'New or replacement ID card.'}],
  req: [{id: 1, requestType: 'Certificate Request', serviceName: 'Enrollment Certificate', status: 'Under Review', createdAt: t0(-30), studentName: 'Demo student'}],
  ap: [{id: 7, slotId: 9, serviceName: 'University ID Card', studentName: 'Demo student', startTime: t0(-3), endTime: t0(-2), status: 'Booked'}],
  cp: [{id: 5, title: 'Delayed response', category: 'Administrative services', description: 'No reply for a week.', status: 'Submitted', studentName: 'Demo student', responsibleDepartmentId: null}],
  nt: [{id: 1, title: 'Welcome', message: 'Browse the services to get started.', type: 'General', isRead: false, createdAt: t0(-2)}],
  slots: [{id: 1, serviceId: 2, serviceName: 'University ID Card', startTime: t0(48), endTime: t0(49), capacity: 10, bookedCount: 2, remaining: 8},
          {id: 2, serviceId: 2, serviceName: 'University ID Card', startTime: t0(72), endTime: t0(73), capacity: 10, bookedCount: 0, remaining: 10}],
  users: [{id: 'u1', fullName: 'System Admin', email: 'admin@usms.edu', role: 'Admin', accountStatus: 'Active'},
          {id: 'u2', fullName: 'Demo student', email: 'student@usms.edu', role: 'Student', accountStatus: 'Active'}]
};
let nid = 100;
const wait = v => new Promise(r => setTimeout(() => r(structuredClone(v)), 200));
function mock(m, p, b) {
  let x; const f = (a, id) => a.find(e => e.id == id);
  const dash = () => ({requestsInProgress: D.req.filter(r => !['Completed', 'Rejected', 'Cancelled'].includes(r.status)).length, requestsCompleted: D.req.filter(r => r.status === 'Completed').length, appointmentsToday: 1, complaintsOpen: D.cp.filter(c => c.status !== 'Resolved').length, complaintsResolved: D.cp.filter(c => c.status === 'Resolved').length});
  if (p === '/api/auth/login') return wait({token: 'demo', role: {emp: 'Employee', man: 'Manager', adm: 'Admin'}[b.email.slice(0, 3)] || 'Student', fullName: 'Demo user'});
  if (p === '/api/auth/register') return wait({token: 'demo', role: 'Student', fullName: b.fullName});
  if (p === '/api/services' && m === 'GET') return wait(D.svc);
  if (p === '/api/services' && m === 'POST') { D.svc.push({id: ++nid, ...b, departmentName: f(D.dep, b.departmentId)?.name, description: ''}); return wait({}); }
  if (x = p.match(/^\/api\/services\/(\d+)\/information$/)) return wait(m === 'PUT' ? {} : {description: f(D.svc, x[1]).description, eligibilityConditions: 'Enrolled student.', requiredDocuments: 'National ID\nFee receipt', instructions: 'Submit the request and follow its status.', expectedProcessingDuration: '3 working days'});
  if (x = p.match(/^\/api\/services\/(\d+)$/)) { if (m === 'PUT') Object.assign(f(D.svc, x[1]), b); return wait(f(D.svc, x[1])); }
  if (p === '/api/departments') { if (m === 'POST') D.dep.push({id: ++nid, isActive: true, ...b}); return wait(D.dep); }
  if (p === '/api/ServiceRequests/my-requests') return wait(D.req);
  if (p === '/api/ServiceRequests/department') return wait(D.req);
  if (p === '/api/ServiceRequests') { D.req.unshift({id: ++nid, requestType: b.requestType, serviceName: f(D.svc, b.serviceId).name, status: 'Submitted', createdAt: t0(0), studentName: 'Demo student'}); return wait({}); }
  if (x = p.match(/^\/api\/ServiceRequests\/(\d+)\/cancel$/)) { f(D.req, x[1]).status = 'Cancelled'; return wait({}); }
  if (x = p.match(/^\/api\/ServiceRequests\/(\d+)\/status$/)) { Object.assign(f(D.req, x[1]), {status: b.status, rejectionReason: b.rejectionReason}); return wait({}); }
  if (p.startsWith('/api/appointments/slots')) { if (m === 'POST') D.slots.push({id: ++nid, serviceName: f(D.svc, b.serviceId).name, ...b, bookedCount: 0, remaining: b.capacity}); return wait(D.slots); }
  if (p === '/api/appointments/my' || p === '/api/appointments/department') return wait(D.ap);
  if (p === '/api/appointments') { const s = f(D.slots, b.slotId); s.remaining--; D.ap.unshift({id: ++nid, slotId: s.id, serviceName: s.serviceName, studentName: 'Demo student', startTime: s.startTime, endTime: s.endTime, status: 'Booked'}); return wait({}); }
  if (x = p.match(/^\/api\/appointments\/(\d+)\/(cancel|check-in|no-show|complete)$/)) { f(D.ap, x[1]).status = {cancel: 'Cancelled', 'check-in': 'CheckedIn', 'no-show': 'NoShow', complete: 'Completed'}[x[2]]; return wait({}); }
  if (p === '/api/complaints/my' || (p === '/api/complaints' && m === 'GET')) return wait(D.cp);
  if (p === '/api/complaints') { D.cp.unshift({id: ++nid, ...b, status: 'Submitted', studentName: 'Demo student', responsibleDepartmentId: null}); return wait({}); }
  if (x = p.match(/^\/api\/complaints\/(\d+)\/department$/)) { const c = f(D.cp, x[1]); c.responsibleDepartmentId = b.departmentId; c.responsibleDepartmentName = f(D.dep, b.departmentId).name; return wait({}); }
  if (x = p.match(/^\/api\/complaints\/(\d+)\/status$/)) { f(D.cp, x[1]).status = b.status; return wait({}); }
  if (p === '/api/notifications/my') return wait(D.nt);
  if (p === '/api/notifications/read-all') { D.nt.forEach(n => n.isRead = true); return wait({}); }
  if (x = p.match(/^\/api\/notifications\/(\d+)\/read$/)) { f(D.nt, x[1]).isRead = true; return wait({}); }
  if (p === '/api/dashboard') return wait(dash());
  if (p === '/api/admin/users') return wait(D.users);
  if (p === '/api/admin/staff') { D.users.push({id: 'u' + ++nid, fullName: b.fullName, email: b.email, role: b.role, accountStatus: 'Active'}); return wait({}); }
  if (x = p.match(/^\/api\/admin\/users\/(.+)\/status$/)) { f(D.users, x[1]).accountStatus = b.accountStatus; return wait({}); }
  return Promise.reject(Error('Unknown demo route: ' + p));
}

/* ====== UI helpers ====== */
function toast(msg, err) {
  const t = $('#toast'); t.textContent = msg; t.className = 's' + (err ? ' e' : '');
  clearTimeout(toast.t); toast.t = setTimeout(() => t.className = '', 3500);
}
function logout() { ['token', 'role', 'name'].forEach(k => localStorage.removeItem(k)); location.hash = '#/login'; }
const list = (a, empty, fn) => a.length ? a.map(fn).join('') : `<div class="card mute">${empty}</div>`;
const opts = (a, v = x => x, t = x => x) => a.map(x => `<option value="${esc(v(x))}">${esc(t(x))}</option>`).join('');
const field = (id, name, text, extra = '') => `<label for="${id}">${text}</label><input id="${id}" name="${name}" ${extra}>`;

async function nav() {
  const h = location.hash || HOME[role()];
  $('#hero').innerHTML = tok() ? CAMPUS + `<div class="hero-t"><b>Your university services, in one place</b><span>${esc(localStorage.getItem('name') || '')} · ${role()}</span></div>` : '';
  if (!tok()) { $('#top').innerHTML = ''; return; }
  let n = 0; try { n = (await api('GET', '/api/notifications/my')).filter(x => !x.isRead).length; } catch {}
  $('#top').innerHTML = '<b>University Services Portal</b>' + NAV[role()].map(([k, t]) =>
    `<a href="#/${k}" class="${h.startsWith('#/' + k) ? 'on' : ''}">${t}${k === 'notifications' && n ? `<span class="dot">${n}</span>` : ''}</a>`).join('') +
    '<a href="#/login" data-act="logout">Sign out</a>';
}

/* ====== Pages ====== */
const pages = {
  async login() {
    return `<div class="login-wrap"><section class="art"><h1>University Services Portal</h1>
      <p>Request certificates, book appointments and track complaints in one place.</p>${CAMPUS}</section>
      <form class="card login" data-form="login"><h2 style="margin-top:0;font-size:1.5rem">Sign in</h2>
      ${field('em', 'email', 'University email', 'type="email" required autocomplete="username"')}
      ${field('pw', 'password', 'Password', 'type="password" required autocomplete="current-password"')}
      <button style="width:100%">Sign in</button>
      <p class="mute" style="margin:1rem 0 0">New student? <a href="#/register">Create an account</a></p>
      ${CFG.MOCK ? '<p class="mute">Demo mode: any password works. Start the email with emp, man or adm to preview the Employee, Manager or Admin views.</p>' : ''}</form></div>`;
  },
  async register() {
    return `<div class="login-wrap"><section class="art"><h1>Create your student account</h1>
      <p>Use your university student number. You can sign in right after registering.</p>${CAMPUS}</section>
      <form class="card login" data-form="register"><h2 style="margin-top:0;font-size:1.5rem">Register</h2>
      ${field('rn', 'fullName', 'Full name', 'required maxlength="150"')}
      ${field('rs', 'studentNumber', 'Student number', 'required maxlength="50"')}
      ${field('re', 'email', 'University email', 'type="email" required')}
      ${field('rp', 'password', 'Password', 'type="password" required minlength="8"')}
      <p class="mute" style="margin:0 0 .8rem">At least 8 characters with upper and lower case letters, a digit and a symbol.</p>
      <button style="width:100%">Create account</button>
      <p class="mute" style="margin:1rem 0 0"><a href="#/login">Back to sign in</a></p></form></div>`;
  },
  async services() {
    const a = await api('GET', '/api/services');
    return '<h1>Services</h1>' + list(a, 'No services are available right now.', s =>
      `<a class="card" href="#/services/${s.id}"><div class="row"><b>${esc(s.name)}</b><span class="mute">${esc(s.departmentName)}</span></div>
       <div class="mute">${esc(s.description)}</div>${s.supportsAppointments ? '<span class="chip">Appointments available</span>' : ''}</a>`);
  },
  async service(id) {
    const [s, i] = await Promise.all([api('GET', `/api/services/${id}`), api('GET', `/api/services/${id}/information`)]);
    const sec = (t, v) => v ? `<div class="sec"><b>${t}</b>${esc(v).replace(/\n/g, '<br>')}</div>` : '';
    return `<h1>${esc(s.name)}</h1><div class="card">${esc(i.description || s.description)}
      ${sec('Required documents', i.requiredDocuments)}${sec('Eligibility conditions', i.eligibilityConditions)}
      ${sec('Instructions', i.instructions)}${sec('Expected processing time', i.expectedProcessingDuration)}</div>
      <form class="card" data-form="request" data-id="${s.id}"><h2 style="margin-top:0">Submit a request</h2>
      <label for="rt">Request type</label>
      <select id="rt" name="requestType" data-toggle="rt"><option>Certificate Request</option><option>Enrollment Confirmation Request</option></select>
      <div data-rt="Certificate Request"><label for="ct">Certificate type</label><select id="ct" name="certificateType">${opts(CFG.CERTIFICATE_TYPES)}</select></div>
      <div data-rt="Enrollment Confirmation Request" hidden>${field('ay', 'academicYear', 'Academic year', 'placeholder="2026/2027" maxlength="20"')}
        <label for="sm">Semester</label><select id="sm" name="semester">${opts(CFG.SEMESTERS)}</select></div>
      ${field('pu', 'purpose', 'Purpose', 'required maxlength="250"')}
      ${field('nt', 'notes', 'Notes (optional)', 'maxlength="500"')}
      <div class="row"><button>Send request</button>${s.supportsAppointments ? '<a class="btn" href="#/appointments">Book an appointment</a>' : ''}</div></form>`;
  },
  async requests() {
    const a = await api('GET', '/api/ServiceRequests/my-requests');
    return '<h1>My requests</h1>' + list(a, "You haven't submitted any requests yet. Start from Services.", r => {
      const idx = STEPS.indexOf(r.status);
      return `<div class="card"><div class="row"><b>${esc(r.serviceName)} <span class="mute">#${r.id}</span></b>${chip(r.status)}</div>
        <div class="mute">${esc(r.requestType)} · ${fmt(r.createdAt)}${r.updatedAt ? ' · updated ' + fmt(r.updatedAt) : ''}</div>
        ${idx >= 0 ? `<ol class="steps">${STEPS.map((s, k) => `<li class="${k <= idx ? 'd' : ''}">${s}</li>`).join('')}</ol>` : ''}
        ${r.rejectionReason ? `<p><b>Rejection reason:</b> ${esc(r.rejectionReason)}</p>` : ''}
        ${r.status === 'Submitted' ? `<button class="ghost" data-act="cancelReq" data-id="${r.id}">Cancel request</button>` : ''}</div>`;
    });
  },
  async appointments() {
    const [s, m] = await Promise.all([api('GET', '/api/appointments/slots'), api('GET', '/api/appointments/my')]);
    return '<h1>Appointments</h1><h2>Available slots</h2>' + list(s, 'No slots are available right now.', x =>
      `<div class="card row"><div><b>${esc(x.serviceName)}</b><div class="mute">${fmt(x.startTime)} · ${x.remaining} left</div></div>
       <button data-act="book" data-id="${x.id}">Book</button></div>`) +
      '<h2>My appointments</h2>' + list(m, 'You have no booked appointments.', x =>
      `<div class="card row"><div><b>${esc(x.serviceName)}</b><div class="mute">${fmt(x.startTime)}</div>${chip(x.status)}</div>
       ${x.status === 'Booked' ? `<button class="ghost" data-act="cancelAp" data-id="${x.id}">Cancel</button>` : ''}</div>`) +
      '<p class="mute">You can cancel an appointment up to 6 hours before it starts.</p>';
  },
  async complaints() {
    const a = await api('GET', '/api/complaints/my');
    return `<h1>Complaints</h1><form class="card" data-form="complaint">
      ${field('ct', 'title', 'Title', 'required maxlength="150"')}
      <label for="cc">Category</label><select id="cc" name="category">${opts(CFG.COMPLAINT_CATEGORIES)}</select>
      <label for="cd">Details</label><textarea id="cd" name="description" rows="4" required maxlength="700"></textarea>
      <button>Send complaint</button></form><h2>My complaints</h2>` +
      list(a, 'No complaints yet.', c => `<div class="card"><div class="row"><b>${esc(c.title)}</b>${chip(c.status)}</div>
        <div class="mute">${esc(c.category)} · ${fmt(c.createdAt || t0(0))}</div><div>${esc(c.description)}</div>
        ${c.responsibleDepartmentName ? `<div class="mute">Handled by ${esc(c.responsibleDepartmentName)}</div>` : ''}</div>`);
  },
  async notifications() {
    const a = await api('GET', '/api/notifications/my');
    return `<div class="row"><h1>Notifications</h1>${a.some(n => !n.isRead) ? '<button data-act="readAll">Mark all as read</button>' : ''}</div>` +
      list(a, 'No notifications.', n => `<div class="card ${n.isRead ? '' : 'unread'}" ${n.isRead ? '' : `data-act="readN" data-id="${n.id}" tabindex="0"`}>
        ${n.title ? `<b>${esc(n.title)}</b><br>` : ''}${esc(n.message)}<div class="mute">${fmt(n.createdAt)}</div></div>`);
  },

  /* ----- Employee ----- */
  async staffRequests() {
    const a = await api('GET', '/api/ServiceRequests/department');
    return '<h1>Department requests</h1>' + list(a, 'No requests in your department.', r => {
      const nx = CFG.TRANSITIONS[r.status] || [];
      return `<div class="card"><div class="row"><b>${esc(r.serviceName)} <span class="mute">#${r.id}</span></b>${chip(r.status)}</div>
        <div class="mute">${esc(r.studentName || '')} · ${esc(r.requestType)} · ${fmt(r.createdAt)}</div>
        ${r.rejectionReason ? `<p><b>Rejection reason:</b> ${esc(r.rejectionReason)}</p>` : ''}
        ${nx.length ? `<div class="row sec"><select data-sel="${r.id}" style="margin:0;width:auto">${opts(nx)}</select>
        <button data-act="setStatus" data-id="${r.id}">Update status</button></div>` : ''}</div>`;
    });
  },
  async staffAppointments() {
    const a = await api('GET', '/api/appointments/department');
    return '<h1>Appointment attendance</h1>' + list(a, 'No appointments.', x =>
      `<div class="card row"><div><b>${esc(x.studentName)}</b> · ${esc(x.serviceName)}<div class="mute">${fmt(x.startTime)}</div>${chip(x.status)}</div>
       <div>${x.status === 'Booked' ? `<button data-act="checkIn" data-id="${x.id}">Check in</button> <button class="ghost" data-act="noShow" data-id="${x.id}">No-show</button>` : ''}
       ${x.status === 'CheckedIn' ? `<button data-act="complete" data-id="${x.id}">Complete</button>` : ''}</div></div>`) +
      '<p class="mute">No-show can only be recorded after the appointment window has ended.</p>';
  },
  async staffComplaints() {
    const [a, deps] = await Promise.all([api('GET', '/api/complaints'), api('GET', '/api/departments')]);
    return '<h1>Complaints</h1>' + list(a, 'No complaints.', c => {
      const nx = role() === 'Employee' && c.responsibleDepartmentId ? (CFG.COMPLAINT_FLOW[c.status] || []) : [];
      return `<div class="card"><div class="row"><b>${esc(c.title)}</b>${chip(c.status)}</div>
        <div class="mute">${esc(c.studentName)} · ${esc(c.category)}</div><div>${esc(c.description)}</div>
        <div class="row sec"><span>Department: <b>${esc(c.responsibleDepartmentName || 'not assigned')}</b></span>
        <span><select data-dep="${c.id}" style="margin:0;width:auto">${opts(deps.filter(d => d.isActive), d => d.id, d => d.name)}</select>
        <button class="ghost" style="color:var(--ink)" data-act="assign" data-id="${c.id}">Assign</button></span></div>
        ${nx.length ? `<div class="row sec"><select data-selc="${c.id}" style="margin:0;width:auto">${opts(nx)}</select>
        <button data-act="setC" data-id="${c.id}">Update status</button></div>` : ''}</div>`;
    });
  },
  async dashboard() {
    const d = await api('GET', '/api/dashboard');
    const K = [['requestsInProgress', 'Requests in progress'], ['requestsCompleted', 'Completed requests'], ['appointmentsToday', "Today's appointments"], ['complaintsOpen', 'Open complaints'], ['complaintsResolved', 'Resolved complaints']];
    return '<h1>Dashboard</h1><div class="grid">' + K.map(([k, t]) => `<div class="card"><div class="mute">${t}</div><div class="num">${d[k] ?? 0}</div></div>`).join('') + '</div>';
  },

  /* ----- Admin ----- */
  async adminServices() {
    const [s, deps] = await Promise.all([api('GET', '/api/services'), api('GET', '/api/departments')]);
    const ta = (id, n, t) => `<label for="${id}">${t}</label><textarea id="${id}" name="${n}" rows="2"></textarea>`;
    const slotServices = s.filter(x => x.isActive && x.supportsAppointments);
    return `<h1>Services</h1>` + list(s, 'No services yet.', x =>
      `<div class="card row"><div><b>${esc(x.name)}</b> <span class="mute">${esc(x.departmentName)}${x.supportsAppointments ? ' · appointments' : ''}</span><div>${x.isActive ? '<span class="chip">Active</span>' : '<span class="chip b">Inactive</span>'}</div></div>
       <button class="ghost" style="color:var(--ink)" data-act="toggleSvc" data-id="${x.id}" data-deptid="${x.departmentId}" data-name="${esc(x.name)}" data-appt="${x.supportsAppointments}" data-active="${x.isActive}">${x.isActive ? 'Deactivate' : 'Activate'}</button></div>`) +
      `<form class="card" data-form="info"><h2 style="margin-top:0">Service information</h2>
      <label for="is">Service</label><select id="is" name="id" data-load="info">${opts(s, x => x.id, x => x.name)}</select>
      ${ta('i1', 'description', 'Description')}${ta('i2', 'requiredDocuments', 'Required documents')}${ta('i3', 'eligibilityConditions', 'Eligibility conditions')}${ta('i4', 'instructions', 'Instructions')}
      ${field('i5', 'expectedProcessingDuration', 'Expected processing time (optional)')}<button>Save information</button></form>
      <form class="card" data-form="service"><h2 style="margin-top:0">New service</h2>
      ${field('ns', 'name', 'Name', 'required maxlength="200"')}
      <label for="nd">Department</label><select id="nd" name="departmentId">${opts(deps.filter(d => d.isActive), d => d.id, d => d.name)}</select>
      <label><input type="checkbox" name="supportsAppointments" style="width:auto;margin-inline-end:.4rem">Supports appointments</label><br><br><button>Create service</button></form>
      <form class="card" data-form="slot"><h2 style="margin-top:0">New appointment slot</h2>
      <label for="ss">Service</label><select id="ss" name="serviceId">${opts(slotServices, x => x.id, x => x.name)}</select>
      ${field('s1', 'startTime', 'Start', 'type="datetime-local" required')}${field('s2', 'endTime', 'End', 'type="datetime-local" required')}
      ${field('s3', 'capacity', 'Capacity', 'type="number" min="1" value="10" required')}<button>Create slot</button></form>
      <form class="card" data-form="department"><h2 style="margin-top:0">Departments</h2><p class="mute">${deps.map(d => esc(d.name)).join(' · ')}</p>
      ${field('dn', 'name', 'New department name', 'required maxlength="100"')}<button>Add department</button></form>`;
  },
  async adminUsers() {
    const [u, deps] = await Promise.all([api('GET', '/api/admin/users'), api('GET', '/api/departments')]);
    return '<h1>Accounts</h1>' + list(u, 'No accounts.', x =>
      `<div class="card row"><div><b>${esc(x.fullName)}</b> <span class="mute">${esc(x.email)}</span><div><span class="chip">${esc(x.role)}</span> ${x.accountStatus === 'Active' ? '' : '<span class="chip b">Inactive</span>'}</div></div>
       <button class="ghost" style="color:var(--ink)" data-act="toggleUser" data-id="${esc(x.id)}" data-status="${x.accountStatus}">${x.accountStatus === 'Active' ? 'Deactivate' : 'Activate'}</button></div>`) +
      `<form class="card" data-form="staff"><h2 style="margin-top:0">New staff account</h2>
      ${field('uf', 'fullName', 'Full name', 'required maxlength="150"')}${field('ue', 'email', 'Email', 'type="email" required')}
      ${field('up', 'password', 'Initial password', 'type="text" required minlength="8"')}
      <label for="ur">Role</label><select id="ur" name="role" data-toggle="staff"><option>Employee</option><option>Manager</option><option>Admin</option></select>
      <div data-staff="Employee"><label for="ud">Department</label><select id="ud" name="departmentId">${opts(deps.filter(d => d.isActive), d => d.id, d => d.name)}</select></div>
      <button>Create account</button></form>`;
  }
};

/* ====== Router ====== */
function syncToggles() {
  document.querySelectorAll('[data-toggle]').forEach(sel => {
    const k = sel.dataset.toggle;
    document.querySelectorAll(`[data-${k}]`).forEach(el => { if (el !== sel) el.hidden = el.dataset[k] !== sel.value; });
  });
}
async function loadInfo(id) {
  const sel = $('#is'); if (!sel) return;
  try {
    const i = await api('GET', `/api/services/${id || sel.value}/information`);
    for (const k of ['description', 'requiredDocuments', 'eligibilityConditions', 'instructions', 'expectedProcessingDuration']) {
      const el = document.querySelector(`[data-form="info"] [name="${k}"]`); if (el) el.value = i?.[k] ?? '';
    }
  } catch {}
}
async function render() {
  const [, p = 'services', id] = (location.hash || HOME[role()]).split('/');
  const open = ['login', 'register'];
  if (!tok() && !open.includes(p)) return location.hash = '#/login';
  if (tok() && open.includes(p)) return location.hash = HOME[role()];
  if (tok() && !NAV[role()].some(x => x[0] === p)) return location.hash = HOME[role()];
  document.body.classList.toggle('out', !tok());
  const v = $('#v'); v.innerHTML = '<p class="mute">Loading…</p>';
  const fn = p === 'services' && id ? () => pages.service(id) : pages[camel(p)];
  try { v.innerHTML = await (fn || pages[camel(HOME[role()].slice(2))])(); }
  catch (e) { v.innerHTML = `<div class="card"><b>Couldn't load this page</b><div class="mute">${esc(e.message)}</div></div>`; }
  if (p === 'admin-services') loadInfo();
  syncToggles();
  nav();
}

/* ====== Actions ====== */
async function act(fn, ok) {
  try { await fn(); toast(ok); render(); } catch (e) { toast(e.message, true); }
}
document.addEventListener('click', e => {
  const t = e.target.closest('[data-act]'); if (!t) return;
  const a = t.dataset.act, id = t.dataset.id;
  const q = sel => document.querySelector(sel);
  if (a === 'logout') { ['token', 'role', 'name'].forEach(k => localStorage.removeItem(k)); return; }
  if (a === 'cancelReq' && confirm('Cancel this request?')) act(() => api('POST', `/api/ServiceRequests/${id}/cancel`), 'Request cancelled');
  if (a === 'cancelAp' && confirm('Cancel this appointment?')) act(() => api('POST', `/api/appointments/${id}/cancel`), 'Appointment cancelled');
  if (a === 'book') act(() => api('POST', '/api/appointments', {slotId: +id}), 'Appointment booked');
  if (a === 'readN') act(() => api('PUT', `/api/notifications/${id}/read`), 'Marked as read');
  if (a === 'readAll') act(() => api('PUT', '/api/notifications/read-all'), 'All marked as read');
  if (a === 'setStatus') {
    const st = q(`[data-sel="${id}"]`).value; let reason;
    if (st === 'Rejected') { reason = prompt('Enter the rejection reason (required):'); if (!reason?.trim()) return toast('A rejection reason is required', true); }
    act(() => api('PUT', `/api/ServiceRequests/${id}/status`, {status: st, rejectionReason: reason}), 'Status updated');
  }
  if (a === 'checkIn') act(() => api('POST', `/api/appointments/${id}/check-in`), 'Attendance recorded');
  if (a === 'noShow') act(() => api('POST', `/api/appointments/${id}/no-show`), 'No-show recorded');
  if (a === 'complete') act(() => api('POST', `/api/appointments/${id}/complete`), 'Appointment completed');
  if (a === 'setC') act(() => api('PUT', `/api/complaints/${id}/status`, {status: q(`[data-selc="${id}"]`).value}), 'Complaint status updated');
  if (a === 'assign') act(() => api('PUT', `/api/complaints/${id}/department`, {departmentId: +q(`[data-dep="${id}"]`).value}), 'Complaint assigned');
  if (a === 'toggleSvc') act(() => api('PUT', `/api/services/${id}`, {name: t.dataset.name, departmentId: +t.dataset.deptid, isActive: t.dataset.active !== 'true', supportsAppointments: t.dataset.appt === 'true'}), 'Service updated');
  if (a === 'toggleUser') act(() => api('PUT', `/api/admin/users/${id}/status`, {accountStatus: t.dataset.status === 'Active' ? 'Inactive' : 'Active'}), 'Account updated');
});
document.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.matches('[data-act][tabindex]')) e.target.click(); });
document.addEventListener('change', e => {
  if (e.target.dataset.load === 'info') loadInfo(e.target.value);
  if (e.target.dataset.toggle) syncToggles();
});
document.addEventListener('submit', async e => {
  const f = e.target.closest('[data-form]'); if (!f) return;
  e.preventDefault();
  const d = Object.fromEntries(new FormData(f)), k = f.dataset.form, btn = f.querySelector('button'); btn.disabled = true;
  try {
    if (k === 'login' || k === 'register') {
      const r = await api('POST', k === 'login' ? '/api/auth/login' : '/api/auth/register', d);
      localStorage.setItem('token', r.token); localStorage.setItem('role', r.role); localStorage.setItem('name', r.fullName || '');
      location.hash = HOME[r.role] || '#/services'; return;
    }
    if (k === 'request') {
      const body = {requestType: d.requestType, serviceId: +f.dataset.id, purpose: d.purpose, notes: d.notes || null};
      if (d.requestType === 'Certificate Request') body.certificateType = d.certificateType;
      else { body.academicYear = d.academicYear; body.semester = d.semester; }
      await api('POST', '/api/ServiceRequests', body); toast('Request sent'); location.hash = '#/requests'; return;
    }
    if (k === 'complaint') { await api('POST', '/api/complaints', d); toast('Complaint sent'); }
    if (k === 'info') { const {id, ...rest} = d; await api('PUT', `/api/services/${id}/information`, rest); toast('Service information saved'); }
    if (k === 'service') { await api('POST', '/api/services', {name: d.name, departmentId: +d.departmentId, isActive: true, supportsAppointments: d.supportsAppointments === 'on'}); toast('Service created'); }
    if (k === 'slot') { await api('POST', '/api/appointments/slots', {serviceId: +d.serviceId, startTime: new Date(d.startTime).toISOString(), endTime: new Date(d.endTime).toISOString(), capacity: +d.capacity}); toast('Slot created'); }
    if (k === 'department') { await api('POST', '/api/departments', {name: d.name, isActive: true}); toast('Department added'); }
    if (k === 'staff') { await api('POST', '/api/admin/staff', {fullName: d.fullName, email: d.email, password: d.password, role: d.role, departmentId: d.role === 'Employee' ? +d.departmentId : null}); toast('Account created'); }
    render();
  } catch (err) { toast(err.message, true); btn.disabled = false; }
});
addEventListener('hashchange', render);
render();
