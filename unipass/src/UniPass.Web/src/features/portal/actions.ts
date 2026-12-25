import { roles, type Role } from '@/app/navigation'
export const categories = ['Academic', 'Attendance', 'Library', 'Campus Services', 'Other'] as const
export interface Field {
  key: string
  label: string
  type?: string
  limit?: number
  choices?: readonly string[]
  optional?: boolean
}
export interface Action {
  title: string
  endpoint: string
  fields: Field[]
  fixed?: Record<string, string>
  note?: string
}
const text = (key: string, label: string, limit = 100, optional = false): Field => ({
  key,
  label,
  limit,
  optional,
})
const number = (key: string, label: string, optional = false): Field => ({
  key,
  label,
  type: 'number',
  optional,
})
const options = (key: string, label: string, choices: readonly string[]): Field => ({
  key,
  label,
  choices,
})
const date = (key: string, label: string, time = false): Field => ({
  key,
  label,
  type: time ? 'datetime-local' : 'date',
})
const id = (label: string) => number('id', label)
const abc = (
  title: string,
  endpoint: string,
  fields: Field[],
  fixed?: Record<string, string>,
  note?: string,
): Action => ({ title, endpoint, fields, fixed, note })
const reason = text('reason', 'Reason', 500)
const role = options('role', 'Recipient role', roles)
const decision = [
  options('status', 'Decision', ['Approved', 'Rejected']),
  text('decision', 'Decision reason', 500),
]
const guid = (label: string) => ({ ...text('id', label, 36), type: 'guid' })
const barcode = text('barcode', 'Copy barcode', 48)
const offer = number('offeringId', 'Offering number')
const name = text('name', 'Name')
const code = text('code', 'Code', 32)
const student = number('studentId', 'Student number')
const schedule = [
  offer,
  number('teacherId', 'Teacher number'),
  number('roomId', 'Room number'),
  date('start', 'Class starts', true),
  date('end', 'Class ends', true),
]
const cat = (kind: string, fields: Field[]) =>
  abc('Add ' + kind.toLowerCase(), 'catalogue', fields, { kind })
const review = abc('Review leave', 'review', [id('Request number'), ...decision])
const approve = abc('Review correction', 'decide', [id('Request number'), ...decision])
const borrow = abc('Issue loan', 'lend', [
  barcode,
  text('institutionalId', 'Student institutional ID', 48),
  date('due', 'Due at', true),
])
const ret = abc('Return copy', 'return', [id('Loan number')])
const visit = abc('Register visitor', 'visit', [
  text('visitor', 'Visitor name'),
  text('host', 'Host'),
  text('purpose', 'Visit purpose', 240),
  date('until', 'Valid until', true),
])
const movements = [
  abc('Record entry', 'enter', [id('Visit number')]),
  abc('Record exit', 'exit', [id('Visit number')]),
]
const change = options('active', 'Record status', ['Active', 'Inactive'])
const profiles = (kind: string) => {
  const who = { role: kind }
  const profile = [
    text('name', 'Display name', 160),
    number('unitId', kind === 'Student' ? 'Program number' : 'Department number', true),
  ]
  if (kind === 'Teacher') profile.push(text('designation', 'Designation', 100, true))
  return [
    abc('Register ' + kind.toLowerCase(), 'person', profile, who),
    abc(
      'Update ' + kind.toLowerCase(),
      'person',
      [id(kind + ' number'), ...profile, change],
      who,
      'Enter the complete profile. Blank optional fields clear previous values. The institutional ID and account link stay fixed.',
    ),
    abc(
      kind === 'Student' ? 'Enroll student' : 'Assign teacher',
      'assign',
      [number('personId', kind + ' number'), offer],
      who,
    ),
  ]
}
export function tasks(section: string, r: Role): Action[] {
  const admin = r === 'Administrator',
    teacher = r === 'Teacher'
  switch (section) {
    case 'users':
      return [
        abc(
          'Create invitation',
          'invite',
          [
            { ...text('email', 'University email', 254), type: 'email' },
            role,
            text('institutionalId', 'Institutional ID', 48, true),
          ],
          undefined,
          'Enter an existing institutional ID only for a Student or Teacher. Codes expire after 24 hours. Private codes require operator collection. Accepted means the email relay accepted the message.',
        ),
        abc(
          'Manage invitation',
          'manage',
          [guid('Invitation reference'), options('operation', 'Operation', ['Resend', 'Revoke'])],
          undefined,
          'Either action invalidates the previous code.',
        ),
      ]
    case 'students':
      return admin ? profiles('Student') : []
    case 'teachers':
      return profiles('Teacher')
    case 'timetable':
      return admin
        ? [
            abc('Schedule class', 'schedule', schedule),
            abc('Reschedule class', 'schedule', [id('Session number'), ...schedule]),
            cat('Department', [name]),
            cat('Program', [name, number('departmentId', 'Department number')]),
            cat('Term', [code, date('start', 'First day'), date('end', 'Last day')]),
            cat('Course', [code, name]),
            cat('Room', [text('name', 'Room name', 80)]),
            cat('Offering', [
              text('code', 'Course code', 32),
              text('term', 'Academic term', 32),
              text('section', 'Section', 32),
            ]),
          ]
        : teacher
          ? [abc('Cancel class', 'cancel', [id('Session number'), reason])]
          : []
    case 'attendance':
      return admin
        ? [
            approve,
            abc(
              'Assign demo card',
              'card',
              [text('code', 'Demo code', 29), student],
              undefined,
              'Requires the isolated station demo. Use DEMO- followed by 4 to 24 uppercase letters or digits.',
            ),
            abc(
              'Change demo card',
              'cardStatus',
              [
                id('Card number'),
                options('status', 'Card state', [
                  'Active',
                  'Inactive',
                  'Lost',
                  'Suspended',
                  'Replaced',
                  'Revoked',
                  'Released',
                ]),
              ],
              undefined,
              'Requires an enabled demo. Revoke retires a card. Release ends its assignment.',
            ),
          ]
        : teacher
          ? [
              abc(
                'Request correction',
                'correct',
                [
                  guid('Attendance reference'),
                  options('status', 'Proposed mark', [
                    'Present',
                    'Absent',
                    'Late',
                    'On Leave',
                    'Pending Review',
                  ]),
                  reason,
                ],
                undefined,
                'A request leaves the existing mark unchanged until Administrator approval.',
              ),
              abc(
                'Verify manually',
                'manual',
                [
                  number('sessionId', 'Session number'),
                  student,
                  options('verification', 'Verification result', ['Unavailable', 'Unsuccessful']),
                  text('reason', 'Reason', 450),
                  {
                    key: 'personallyVerified',
                    label: 'I personally verified this student',
                    type: 'checkbox',
                  },
                ],
                undefined,
                'Only for your own class within the attendance window when verification cannot succeed.',
              ),
            ]
          : []
    case 'leave':
      return admin
        ? [review]
        : [
            abc('Apply for leave', 'apply', [
              options(
                'kind',
                'Category',
                teacher
                  ? ['Annual', 'Sick', 'Casual', 'Emergency', 'Unpaid', 'Other']
                  : ['Medical', 'Personal', 'Family emergency', 'University activity', 'Other'],
              ),
              date('start', 'First day'),
              date('end', 'Last day'),
              reason,
            ]),
          ]
    case 'books':
      return [
        abc('Add title', 'book', [text('title', 'Book title', 180), text('author', 'Author', 120)]),
      ]
    case 'inventory':
      return [abc('Add copy', 'copy', [number('bookId', 'Title number'), barcode])]
    case 'borrowing':
      return [borrow, ret]
    case 'returns':
    case 'overdue':
      return [ret]
    case 'registration':
      return [visit]
    case 'entry':
      return movements
    case 'visitors':
      return admin
        ? [abc('Review visit', 'authorize-visit', [id('Visit number'), ...decision])]
        : [visit, ...movements]
    case 'complaints':
      return admin
        ? [
            abc('Respond to complaint', 'answer', [
              id('Complaint number'),
              text('message', 'Response', 1200),
              options('resolve', 'Outcome', ['Responded', 'Resolved']),
            ]),
          ]
        : [
            abc('Submit complaint', 'file', [
              options('category', 'Complaint category', categories),
              text('subject', 'Subject', 120),
              text('details', 'Confidential details', 1600),
            ]),
          ]
    case 'notifications':
      return [
        abc('Mark as read', 'read', [id('Message number')]),
        ...(admin
          ? [abc('Send announcement', 'broadcast', [role, text('message', 'Message', 400)])]
          : []),
      ]
    default:
      return []
  }
}

export const titles: Record<string, string> = {
  users: 'Accounts',
  invitations: 'Invitations',
  students: 'Students',
  teachers: 'Teachers',
  programs: 'Programs',
  departments: 'Departments',
  terms: 'Terms',
  rooms: 'Classrooms',
  enrollments: 'Enrollments',
  assignments: 'Teaching assignments',
  courses: 'Courses',
  offerings: 'Offerings',
  history: 'Academic changes',
  sessions: 'Class sessions',
  marks: 'Attendance records',
  effective: 'Class register',
  cards: 'Card assignments',
  references: 'Enrollment status',
  devices: 'Devices',
  reviews: 'Pending verification',
  corrections: 'Correction requests',
  leave: 'Leave applications',
  books: 'Book catalogue',
  loans: 'Loans',
  copies: 'Book copies',
  visits: 'Visits',
  cases: 'Complaints',
  replies: 'Complaint responses',
  notifications: 'Inbox',
  audit: 'Audit events',
}
export function lists(section: string, r: Role): string[] {
  const admin = r === 'Administrator'
  const map: Record<string, string> = {
    users: 'users invitations',
    students: admin ? 'students programs departments enrollments history cards' : 'students',
    teachers: 'teachers departments assignments history',
    timetable: admin
      ? 'sessions offerings courses terms rooms departments programs assignments enrollments history'
      : 'sessions',
    attendance: admin
      ? 'corrections marks effective reviews cards references devices'
      : r === 'Teacher'
        ? 'marks corrections effective reviews sessions students'
        : 'effective marks',
    leave: 'leave',
    library: admin ? 'books copies loans' : 'books loans',
    books: 'books copies',
    inventory: 'copies books',
    borrowing: 'loans copies',
    returns: 'loans',
    overdue: 'loans',
    registration: 'visits',
    entry: 'visits',
    visitors: 'visits',
    complaints: 'cases replies',
    notifications: 'notifications',
    audit: 'audit',
    reports:
      'marks effective sessions students teachers offerings enrollments assignments leave loans books visits cases users audit',
  }
  return map[section]?.split(' ') ?? []
}
