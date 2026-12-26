import { offlineDemo } from './mode'
import { SampleStation } from './station'
import { roles, type Role, prefixes } from '@/app/navigation'
import type { Account } from '@/features/authentication/session'
import { ApiError } from '@/services/api/client'

type Row = {
  id: string
  title: string
  detail: string
  status: string
  when: string | null
  until: string | null
  completed: string | null
  term: string | null
  course: string | null
  owner?: Role
  relatedArea?: string
  relatedId?: string
  category?: string
}
type Fields = Record<string, unknown>
const uid = (i: number) => '00000000-0000-4000-8000-' + String(i).padStart(12, '0')
const iso = (ms = Date.now()) => new Date(ms).toISOString()
const day = 86400000
const dateAt = (hour: number) => new Date().setHours(hour, 0, 0, 0)
const user = (role: Role): Account => ({
  role,
  id: uid(roles.indexOf(role) + 1),
  active: true,
  email: prefixes[role] + '@example.edu',
  studentId: role === 'Student' ? 1 : null,
  teacherId: role === 'Teacher' ? 1 : null,
})
const row = (
  id: number | string,
  title: string,
  detail: string,
  status: string,
  more: Partial<Row> = {},
): Row => ({
  id: String(id),
  title,
  detail,
  status,
  when: iso(),
  until: null,
  completed: null,
  term: null,
  course: null,
  ...more,
})
const now = Date.now()
const courses = ['CS-204', 'CS-301', 'CS-214'].map((courseCode, i) => ({
  id: i + 1,
  courseCode,
  sectionCode: ['A', 'B', 'L1'][i],
  termCode: 'Fall',
}))
const lessons = Array.from({ length: 18 }, (_, i) => {
  const start = dateAt([9, 11, 14][i % 3]) + (Math.floor(i / 3) - 4) * day
  return {
    id: i + 1,
    offeringId: (i % 3) + 1,
    startUtc: iso(start),
    endUtc: iso(start + 3600000),
    opensUtc: iso(start - 1800000),
    closesUtc: iso(start + 1800000),
    active: Math.abs(start - now) < 1800000,
    cancelled: false,
  }
})
const marks = lessons.slice(0, 12).map((l, i) => ({
  id: uid(100 + i),
  sessionId: l.id,
  studentId: 1,
  recordedUtc: l.startUtc,
  status: i === 2 ? 'Absent' : i === 6 ? 'Late' : 'Present',
  mode: 'Demo',
}))
const library = [
  'Database System Concepts',
  'Computer Networks',
  'Clean Code',
  'Designing Data-Intensive Applications',
]
const table: Record<string, Row[]> = {
  users: roles.map((r) => row(user(r).id, user(r).email, r, 'Active')),
  students: [row(1, 'Areeba Khan', 'DEMO-CS-001', 'Active')],
  teachers: [row(1, 'Dr. Ali Raza', 'DEMO-T-001', 'Active')],
  sessions: lessons.map((l) =>
    row(
      l.id,
      courses[l.offeringId - 1].courseCode,
      'Room 20' + l.offeringId,
      l.endUtc < iso() ? 'Ended' : 'Scheduled',
      {
        when: l.startUtc,
        until: l.endUtc,
        course: courses[l.offeringId - 1].courseCode,
        term: 'Fall',
      },
    ),
  ),
  courses: courses.map((c, i) =>
    row(c.courseCode, ['Algorithms', 'Networks', 'Databases'][i], c.courseCode, 'Course'),
  ),
  offerings: courses.map((c) =>
    row(c.id, c.courseCode, c.sectionCode, 'Offering', { term: 'Fall', course: c.courseCode }),
  ),
  enrollments: courses.map((c) =>
    row(c.id, 'Areeba Khan', c.courseCode, 'Enrolled', { term: 'Fall', course: c.courseCode }),
  ),
  assignments: courses.map((c) =>
    row(c.id, 'Dr. Ali Raza', c.courseCode, 'Assigned', { term: 'Fall', course: c.courseCode }),
  ),
  marks: marks.map((m, i) =>
    row(m.id, courses[i % 3].courseCode, 'DEMO-CS-001', m.status, {
      when: m.recordedUtc,
      term: 'Fall',
      course: courses[i % 3].courseCode,
    }),
  ),
  departments: [row(1, 'Computer Science', 'Academic unit', 'Department')],
  programs: [row(1, 'BS Computer Science', 'Computer Science', 'Program')],
  rooms: [1, 2, 3].map((i) => row(i, 'Room 20' + i, 'Main campus', 'Classroom')),
  terms: [row('Fall', 'Fall', 'Sample semester', 'Term')],
  books: library.map((name, i) =>
    row(
      i + 1,
      name,
      ['Silberschatz', 'Tanenbaum', 'Martin', 'Kleppmann'][i],
      i === 0 ? 'Unavailable' : 'Available',
    ),
  ),
  copies: library.map((name, i) =>
    row(i + 1, name, 'LIB-00' + (i + 1), i === 0 ? 'On loan' : 'Available'),
  ),
  loans: [
    row(1, library[0], 'LIB-001 · DEMO-CS-001', 'On loan', {
      owner: 'Student',
      until: iso(now + 3 * day),
    }),
  ],
  leave: [row(1, 'Student · Personal', 'Family event', 'Pending', { owner: 'Student' })],
  cases: [
    row(1, 'Library hours', 'Please confirm Friday opening hours.', 'Open', {
      category: 'Library',
      owner: 'Student',
    }),
  ],
  replies: [],
  visits: [row(1, 'Guest lecturer', 'Dr. Raza · Seminar', 'Approved', { until: iso(now + day) })],
  notifications: roles.map((owner, i) =>
    row(
      i + 1,
      'Campus',
      'Welcome to the sample campus. All changes stay in this session.',
      'Unread',
      { owner },
    ),
  ),
  audit: [row(1, 'Demo started', 'Sample records initialized', 'System')],
}
table.effective = table.marks.map((m) => ({ ...m }))
let selected: Account | null = null
let sequence = 200
export function choose(role: Role) {
  selected = user(role)
  return selected
}
function visible(area: string, role: Role) {
  return (table[area] ?? []).filter(
    (x) =>
      !x.owner ||
      x.owner === role ||
      (role === 'Administrator' && area !== 'notifications') ||
      (role === 'Librarian' && area === 'loans'),
  )
}
function list(area: string, params: URLSearchParams, role: Role) {
  const v = (k: string) => params.get(k) ?? ''
  const rows = visible(area, role).filter(
    (x) =>
      (!v('ref') || x.id === v('ref')) &&
      (!v('q') ||
        (x.title + ' ' + x.detail + ' ' + x.id).toLowerCase().includes(v('q').toLowerCase())) &&
      (!v('status') || x.status === v('status')) &&
      (!v('category') || x.category === v('category')) &&
      (!v('course') || x.course === v('course')) &&
      (!v('term') || x.term === v('term')) &&
      (!v('from') || (x.when ?? '').slice(0, 10) >= v('from')) &&
      (!v('to') || (x.when ?? '').slice(0, 10) <= v('to')),
  )
  rows.sort((a, b) =>
    v('sort') === 'title'
      ? a.title.localeCompare(b.title)
      : (v('sort') === 'old' ? 1 : -1) * (a.when ?? '').localeCompare(b.when ?? ''),
  )
  const page = Number(v('page') || 1)
  return {
    page,
    snapshot: v('snapshot') === 'true',
    total: rows.length,
    rows: v('snapshot') === 'true' ? rows : rows.slice((page - 1) * 20, page * 20),
  }
}
function metrics(role: Role) {
  const count = (k: string, s: string) => visible(k, role).filter((r) => r.status === s).length
  const values: Record<string, number> = {
    'Unread notifications': count('notifications', 'Unread'),
  }
  if (role === 'Administrator')
    Object.assign(values, {
      Students: table.students.length,
      Teachers: table.teachers.length,
      'Pending leave': count('leave', 'Pending'),
      'Open complaints': table.cases.filter((c) => c.status !== 'Resolved').length,
    })
  if (role === 'Student' || role === 'Teacher')
    values['My leave pending'] = count('leave', 'Pending')
  if (role === 'Student' || role === 'Librarian')
    Object.assign(values, {
      'Books on loan': count('loans', 'On loan') + count('loans', 'Overdue'),
      Overdue: count('loans', 'Overdue'),
    })
  if (role === 'Librarian')
    Object.assign(values, {
      'Book titles': table.books.length,
      'Available copies': count('copies', 'Available'),
      'Total copies': table.copies.length,
    })
  if (role === 'Security Staff')
    Object.assign(values, {
      'Visitors inside': count('visits', 'Inside'),
      'Visits completed': count('visits', 'Exited'),
      'Pending approval': count('visits', 'Pending'),
    })
  return values
}
function notify(
  owner: Role,
  title: string,
  detail: string,
  relatedArea?: string,
  relatedId?: string,
) {
  table.notifications.unshift(
    row(++sequence, title, detail, 'Unread', { owner, relatedArea, relatedId }),
  )
}
// Only the isolated offline WebView exposes this one-shot receipt.
const bridge = (window as Window & { UniPassTap?: { take: () => string | null } }).UniPassTap
const result = offlineDemo ? bridge?.take() : null
export const tapMode = result === 'NFC' || result === 'QR' ? result : null
const originLabel = tapMode ? tapMode + ' + face check' : 'RFID simulation'
export const station = new SampleStation(() => {
  const when = iso()
  const id = uid(++sequence)
  const lesson = {
    id: 19,
    offeringId: 1,
    startUtc: when,
    endUtc: iso(Date.now() + 3600000),
    opensUtc: iso(Date.now() - 1800000),
    closesUtc: iso(Date.now() + 1800000),
    active: true,
    cancelled: false,
  }
  lessons.push(lesson)
  table.sessions.unshift(
    row(19, 'CS-204', originLabel, 'In progress', {
      when,
      until: lesson.endUtc,
      term: 'Fall',
      course: 'CS-204',
    }),
  )
  marks.unshift({
    id,
    sessionId: 19,
    studentId: 1,
    recordedUtc: when,
    status: 'Present',
    mode: 'Demo',
  })
  const mark = row(id, 'CS-204', 'DEMO-CS-001 · ' + originLabel, 'Present', {
    when,
    term: 'Fall',
    course: 'CS-204',
  })
  table.marks.unshift(mark)
  table.effective.unshift({ ...mark })
  table.audit.unshift(row(++sequence, 'Attendance recorded', 'Sample station · CS-204', 'Sample'))
  notify('Student', 'Attendance', 'CS-204 · Present · ' + originLabel, 'marks', id)
})
if (tapMode) {
  const time = Date.now()
  station.scan(time)
  station.verify(time, true)
}
function write(endpoint: string, body: Fields, role: Role) {
  const value = (key: string) => String(body[key] ?? '').trim()
  const need = (area: string, statuses?: string[]) => {
    const x = visible(area, role).find((r) => r.id === value('id'))
    if (!x) throw new ApiError(404)
    if (statuses && !statuses.includes(x.status)) throw new ApiError(409)
    return x
  }
  const allowed = (...rs: Role[]) => {
    if (!rs.includes(role)) throw new ApiError(403)
  }
  const add = (area: string, x: Row) => {
    table[area].unshift(x)
    return x
  }
  const id = String(++sequence)
  const saved = value('id') || id
  switch (endpoint) {
    case 'read': {
      const x = need('notifications')
      x.status = 'Read'
      x.completed = iso()
      break
    }
    case 'apply': {
      allowed('Student', 'Teacher')
      if (!value('start') || value('start') > value('end') || !value('reason'))
        throw new ApiError(400)
      add(
        'leave',
        row(
          id,
          role + ' · ' + value('kind'),
          value('start') + ' – ' + value('end') + ' · ' + value('reason'),
          'Pending',
          { owner: role },
        ),
      )
      notify('Administrator', 'Leave', 'New leave application', 'leave', id)
      break
    }
    case 'review':
    case 'authorize-visit': {
      allowed('Administrator')
      const area = endpoint === 'review' ? 'leave' : 'visits'
      const x = need(area, ['Pending'])
      if (!['Approved', 'Rejected'].includes(value('status'))) throw new ApiError(400)
      x.status = value('status')
      x.detail += ' · ' + value('decision')
      if (area === 'leave') x.completed = iso()
      notify(
        x.owner ?? 'Security Staff',
        area === 'leave' ? 'Leave' : 'Visitors',
        x.title + ' · ' + x.status,
        area,
        x.id,
      )
      break
    }
    case 'file': {
      allowed('Student')
      add(
        'cases',
        row(id, value('subject'), value('details'), 'Open', {
          category: value('category'),
          owner: role,
        }),
      )
      notify('Administrator', 'Complaints', 'New complaint', 'cases', id)
      break
    }
    case 'answer': {
      allowed('Administrator')
      const x = need('cases', ['Open', 'Responded'])
      x.status = body.resolve ? 'Resolved' : 'Responded'
      add('replies', row(id, x.title, value('message'), x.status, { owner: 'Student' }))
      notify('Student', 'Complaints', value('message'), 'cases', x.id)
      break
    }
    case 'broadcast': {
      allowed('Administrator')
      const target = roles.find((r) => r === value('role'))
      if (!target) throw new ApiError(400)
      notify(target, 'Campus', value('message'))
      break
    }
    case 'visit': {
      allowed('Security Staff')
      if (!(Date.parse(value('until')) > Date.now())) throw new ApiError(400)
      add(
        'visits',
        row(id, value('visitor'), value('host') + ' · ' + value('purpose'), 'Pending', {
          until: value('until'),
        }),
      )
      notify('Administrator', 'Visitors', 'New visit request', 'visits', id)
      break
    }
    case 'enter':
    case 'exit': {
      allowed('Security Staff')
      const entry = endpoint === 'enter',
        x = need('visits', [entry ? 'Approved' : 'Inside'])
      if (entry && x.until && x.until < iso()) throw new ApiError(410)
      x.status = entry ? 'Inside' : 'Exited'
      if (!entry) x.completed = iso()
      break
    }
    case 'book': {
      allowed('Librarian')
      add('books', row(id, value('title'), value('author'), 'Unavailable'))
      break
    }
    case 'copy': {
      allowed('Librarian')
      const book = table.books.find((b) => b.id === value('bookId'))
      if (!book) throw new ApiError(404)
      if (table.copies.some((c) => c.detail === value('barcode'))) throw new ApiError(409)
      add('copies', row(id, book.title, value('barcode'), 'Available'))
      book.status = 'Available'
      break
    }
    case 'lend':
    case 'return': {
      allowed('Librarian')
      const loan = endpoint === 'return' ? need('loans', ['On loan', 'Overdue']) : null
      const copy = table.copies.find(
        (c) => c.detail === (loan ? loan.detail.split(' · ')[0] : value('barcode')),
      )
      const book = table.books.find((b) => b.title === copy?.title)
      if (!copy || !book) throw new ApiError(404)
      if (loan) {
        loan.status = 'Returned'
        loan.completed = iso()
        copy.status = 'Available'
      } else {
        if (copy.status !== 'Available') throw new ApiError(409)
        if (value('institutionalId') !== 'DEMO-CS-001' || !(Date.parse(value('due')) > Date.now()))
          throw new ApiError(400)
        add(
          'loans',
          row(id, copy.title, copy.detail + ' · DEMO-CS-001', 'On loan', {
            owner: 'Student',
            until: value('due'),
          }),
        )
        copy.status = 'On loan'
      }
      book.status = table.copies.some((c) => c.title === copy.title && c.status === 'Available')
        ? 'Available'
        : 'Unavailable'
      notify(
        'Student',
        'Library',
        copy.title + ' · ' + (loan ? 'Returned' : 'Issued'),
        'loans',
        saved,
      )
      break
    }
    case 'cancel': {
      allowed('Teacher')
      const x = need('sessions', ['Scheduled'])
      const lesson = lessons.find((l) => l.id === Number(x.id))
      if (!lesson) throw new ApiError(404)
      lesson.cancelled = true
      lesson.active = false
      x.status = 'Cancelled'
      notify('Student', 'Academic', 'Class cancelled', 'sessions', x.id)
      break
    }
    default:
      throw new ApiError(403)
  }
  add('audit', row(++sequence, endpoint, role + ' · ' + saved, 'Sample'))
  return { id: saved }
}
export function demoResponse(path: string, method: string, body?: unknown): unknown {
  const { pathname: p, searchParams: params } = new URL(path, 'https://demo.unipass.invalid')
  if (p === '/auth/me') return selected
  if (p === '/auth/logout') {
    selected = null
    return undefined
  }
  if (!selected) throw new ApiError(401)
  const { role } = selected
  if (method !== 'GET') return write(p.replace(/^\/portal\//, ''), (body ?? {}) as Fields, role)
  if (p === '/auth/activity')
    return [
      { event: 'LoginSucceeded', atUtc: iso(now) },
      { event: 'AccountCreated', atUtc: iso(now - 90 * day) },
    ]
  if (p === '/auth/status')
    return { active: true, createdUtc: iso(now - 90 * day), lastLoginUtc: iso(now) }
  if (p === '/health/live' || p === '/health/ready') throw new ApiError(503)
  if (p === '/portal/metrics') return metrics(role)
  if (p.startsWith('/portal/activity/')) {
    const [, , , start, end] = p.split('/')
    return ['sessions', 'marks', 'leave', 'visits'].map(
      (a) =>
        table[a].filter((r) => r.when && r.when.slice(0, 10) >= start && r.when.slice(0, 10) <= end)
          .length,
    )
  }
  if (p.startsWith('/portal/list/')) return list(p.split('/').pop()!, params, role)
  if (p === '/students/1' || p === '/teachers/1')
    return {
      id: 1,
      displayName: p.startsWith('/students') ? 'Areeba Khan' : 'Dr. Ali Raza',
      institutionalId: p.startsWith('/students') ? 'DEMO-CS-001' : 'DEMO-T-001',
    }
  if (p.endsWith('/enrollments') || p.endsWith('/assignments') || p === '/offerings') return courses
  if (p.endsWith('/timetable')) return lessons
  if (p.startsWith('/teaching/offerings/'))
    return lessons.filter((l) => l.offeringId === Number(p.split('/')[3]))
  if (p.startsWith('/teaching/sessions/'))
    return lessons.find((l) => l.id === Number(p.split('/')[3]))
  if (p === '/attendance/mine') return marks
  if (p.startsWith('/attendance/sessions/'))
    return marks.filter((m) => m.sessionId === Number(p.split('/')[3]))
  if (p === '/attendance/notices')
    return marks.map((m) => ({ recordId: m.id, createdUtc: m.recordedUtc, status: m.status }))
  if (p.startsWith('/admin/accounts/')) return roles.map(user).find((a) => a.id === p.split('/')[3])
  if (p.endsWith('/history')) return table.audit
  throw new ApiError(404)
}
