import {
  LayoutDashboard,
  Users,
  GraduationCap,
  BookOpen,
  CalendarDays,
  CalendarCheck,
  CalendarClock,
  Library,
  Contact,
  MessagesSquare,
  ChartNoAxesCombined,
  ScrollText,
  Settings,
  UserRound,
  Bell,
  DoorOpen,
  BookMarked,
  History,
  Clock,
  ArrowRightLeft,
  type LucideIcon,
} from 'lucide-react'
export const roles = ['Administrator', 'Student', 'Teacher', 'Security Staff', 'Librarian'] as const
export type Role = (typeof roles)[number]
export const prefixes: Record<Role, string> = {
  Administrator: 'admin',
  Student: 'student',
  Teacher: 'teacher',
  'Security Staff': 'security',
  Librarian: 'librarian',
}
export function path(role: Role, key = 'dashboard') {
  return '/' + prefixes[role] + '/' + key
}
type Entry = [key: string, label: string, icon: LucideIcon]
const profile: Entry = ['profile', 'My profile', UserRound],
  notifications: Entry = ['notifications', 'Notifications', Bell],
  leave: Entry = ['leave', 'Leave applications', CalendarClock],
  timetable: Entry = ['timetable', 'My timetable', CalendarDays]
const sections: Record<Role, Record<string, Entry[]>> = {
  Administrator: {
    People: [
      ['users', 'User management', Users],
      ['students', 'Student management', GraduationCap],
      ['teachers', 'Teacher management', BookOpen],
    ],
    Academics: [
      ['timetable', 'Timetable management', CalendarDays],
      ['attendance', 'Attendance management', CalendarCheck],
      ['leave', 'Leave management', CalendarClock],
    ],
    'Campus services': [
      ['library', 'Library oversight', Library],
      ['visitors', 'Visitor management', Contact],
      ['complaints', 'Complaint management', MessagesSquare],
    ],
    'Insights & security': [
      ['reports', 'Reports and analytics', ChartNoAxesCombined],
      ['audit', 'Audit logs', ScrollText],
    ],
    Configuration: [['settings', 'System settings', Settings]],
  },
  Student: {
    'My academics': [profile, timetable, ['attendance', 'My attendance', CalendarCheck]],
    'Campus services': [
      leave,
      ['library', 'Library', Library],
      ['complaints', 'Complaints', MessagesSquare],
    ],
    Communication: [notifications],
  },
  Teacher: {
    Teaching: [
      timetable,
      ['attendance', 'Class attendance', CalendarCheck],
      ['students', 'Student information', GraduationCap],
    ],
    Personal: [profile, leave],
    Communication: [notifications],
  },
  'Security Staff': {
    'Campus access': [
      ['registration', 'Visitor registration', Contact],
      ['visitors', 'Visitor records', Users],
      ['entry', 'Entry and exit records', DoorOpen],
    ],
    Monitoring: [['attendance', 'Attendance monitoring', CalendarCheck]],
  },
  Librarian: {
    'Library operations': [
      ['books', 'Book management', BookOpen],
      ['inventory', 'Book inventory', Library],
      ['borrowing', 'Borrowing records', BookMarked],
      ['returns', 'Returns', ArrowRightLeft],
      ['overdue', 'Overdue records', Clock],
    ],
  },
}
export function groups(role: Role): Record<string, Entry[]> {
  return { Overview: [['dashboard', 'Dashboard', LayoutDashboard]], ...sections[role] }
}
export function pages(role: Role): Entry[] {
  const menu = Object.values(groups(role)).flat()
  const common: Entry[] = [
    profile,
    ['account', 'Account settings', Settings],
    ['activity', 'Account activity', History],
    notifications,
  ]
  return [...menu, ...common.filter(([k]) => !menu.some(([key]) => key === k))]
}
