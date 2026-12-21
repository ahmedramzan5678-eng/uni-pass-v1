import { useState, lazy, Suspense } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { request } from '@/services/api/client'
import { z } from 'zod'
import { format, isToday, startOfMonth, subDays } from 'date-fns'
import {
  BookOpen,
  CalendarDays,
  ClipboardList,
  ArrowUpRight,
  BellRing,
  BarChart3,
  type LucideIcon,
} from 'lucide-react'
import { path, type Role } from '@/app/navigation'
import { useAccount } from '@/features/authentication/session'
import { useSchedule, useMarks, classNameFor } from '@/features/academics/reads'
import { Panel, Empty, Busy, Failure, Button, DateField, Select } from '@/components/ui'
import { Horizon } from '@/components/Horizon'
import StudentHome from './StudentHome'
import './dashboard.css'
const Chart = lazy(() => import('./Breakdown'))
type Metric = [string, LucideIcon, number?]
export function Metrics({ items }: { items: Metric[] }) {
  return (
    <div className={'metrics n' + items.length}>
      {items.map(([name, Icon, value]) => (
        <div className="metric panel" key={name}>
          <div className="metric-icon">
            <Icon size={21} aria-hidden />
          </div>
          <div>
            <p>{name}</p>
            {value === undefined ? <small>Unavailable</small> : <strong>{value}</strong>}
          </div>
        </div>
      ))}
    </div>
  )
}
const definitions: Record<Role, { link: [string, string] }> = {
  Administrator: { link: ['users', 'Manage accounts'] },
  Student: { link: ['timetable', 'Full timetable'] },
  Teacher: { link: ['attendance', 'Class attendance'] },
  'Security Staff': { link: ['registration', 'Visitor registration'] },
  Librarian: { link: ['books', 'Book management'] },
}
function Period({ from, to }: { from: string; to: string }) {
  const result = useQuery({
    queryKey: ['overview', from, to],
    queryFn: ({ signal }) =>
      request(
        '/portal/activity/' + from + '/' + to,
        z.array(z.number().int().nonnegative()).length(4),
        { signal },
      ),
  })
  return (
    <Panel title="Activity by UTC date">
      {result.error ? (
        <Failure error={result.error} retry={result.refetch} />
      ) : !result.data ? (
        <Busy />
      ) : (
        <div className="grid2">
          {[
            'Scheduled start dates',
            'Marks recorded',
            'Leave applications submitted',
            'Visits registered',
          ].map((label, i) => (
            <div className="between" key={label}>
              <span>{label}</span>
              <strong>{result.data[i]}</strong>
            </div>
          ))}
        </div>
      )}
    </Panel>
  )
}
export default function Dashboard() {
  const a = useAccount(),
    { role } = a,
    cfg = definitions[role],
    { courses, schedule, person } = useSchedule(),
    marks = useMarks()
  const [range, setRange] = useState('Today'),
    today = format(new Date(), 'yyyy-MM-dd'),
    [start, from] = useState(today),
    [end, to] = useState(today)
  const academic = !!(a.studentId || a.teacherId)
  const active = schedule.data?.filter((r) => !r.cancelled && isToday(r.startUtc))
  const counts = useQuery({
    queryKey: ['metrics', a.id],
    queryFn: ({ signal }) =>
      request('/portal/metrics', z.record(z.string(), z.number().int().nonnegative()), { signal }),
  })
  const cards: Metric[] = academic
    ? [
        ['Classes today', CalendarDays, active?.length],
        [a.studentId ? 'Enrolled courses' : 'Assigned courses', BookOpen, courses.data?.length],
        [
          a.studentId ? 'Attendance records' : 'Open sessions',
          ClipboardList,
          a.studentId ? marks.data?.length : schedule.data?.filter((x) => x.active).length,
        ],
      ]
    : []
  for (const [name, n] of Object.entries(counts.data ?? {})) {
    if (a.studentId && name === 'Overdue') continue
    cards.push([name, name.startsWith('Unread') ? BellRing : BarChart3, n])
  }
  const date =
    range === 'Custom'
      ? format(new Date(start + 'T12:00'), 'MMM d, yyyy') +
        ' – ' +
        format(new Date(end + 'T12:00'), 'MMM d, yyyy')
      : range
  const [dest, label] = cfg.link
  return (
    <div className="stack home">
      {role === 'Student' ? (
        <StudentHome
          name={person.data?.displayName}
          today={active}
          courses={courses.data}
          marks={marks.data}
        />
      ) : (
        <>
          <div className="between">
            <div>
              <h1>{role} dashboard</h1>
              <p>{format(new Date(), 'EEEE, MMMM d, yyyy')}</p>
            </div>
            {role === 'Administrator' ? (
              <div className="row">
                <Select
                  aria-label="Date range"
                  value={range}
                  onChange={(e) => setRange(e.target.value)}
                >
                  {['Today', 'Last 7 days', 'This month', 'Custom'].map((r) => (
                    <option key={r}>{r}</option>
                  ))}
                </Select>
              </div>
            ) : null}
          </div>
          {role === 'Administrator' && range === 'Custom' && (
            <div className="row">
              <DateField
                label="From"
                max={end}
                value={start}
                onChange={(e) => {
                  if (e.target.validity.valid && e.target.value) from(e.target.value)
                }}
              />
              <DateField
                label="To"
                min={start}
                value={end}
                onChange={(e) => {
                  if (e.target.validity.valid && e.target.value) to(e.target.value)
                }}
              />
            </div>
          )}
          <div className="welcome between">
            <Horizon />
            <div>
              <h2>Welcome, {person.data?.displayName ?? a.email.split('@')[0]}</h2>
              <p>
                {person.data?.institutionalId ?? a.email} · {role}
              </p>
            </div>
            <Button asChild variant="outline">
              <Link to={path(role, dest)}>
                {label}
                <ArrowUpRight />
              </Link>
            </Button>
          </div>
        </>
      )}
      {[person, courses, schedule, marks].map((q, i) =>
        q.error ? <Failure key={i} error={q.error} retry={q.refetch} /> : null,
      )}
      {counts.error && <Failure error={counts.error} retry={counts.refetch} />}
      {counts.isLoading ||
      (academic && (person.isLoading || courses.isLoading || schedule.isLoading)) ? (
        <Busy />
      ) : (
        <Metrics items={cards} />
      )}
      {academic && (
        <div className="grid2">
          {role !== 'Student' && (
            <Panel
              title="Today's classes"
              action={<Link to={path(role, 'timetable')}>View timetable</Link>}
            >
              {!schedule.data ? (
                <p>Schedule unavailable</p>
              ) : active?.length ? (
                active.map((r) => (
                  <div className="between" key={r.id}>
                    <div>
                      <strong>{classNameFor(r.offeringId, courses.data)}</strong>
                      <p>
                        {format(r.startUtc, 'p')} – {format(r.endUtc, 'p')}
                      </p>
                    </div>
                    <span className="badge">{r.active ? 'Attendance open' : 'Window closed'}</span>
                  </div>
                ))
              ) : (
                <Empty>No classes scheduled today</Empty>
              )}
            </Panel>
          )}
          <Panel title={a.studentId ? 'Marks by course' : 'Assigned courses'}>
            {!courses.data ? (
              <p>Courses unavailable</p>
            ) : !courses.data.length ? (
              <Empty>No courses returned</Empty>
            ) : a.studentId && marks.data?.length && schedule.data ? (
              <Suspense fallback={<Busy />}>
                <Chart courses={courses.data} lessons={schedule.data} marks={marks.data} />
              </Suspense>
            ) : (
              courses.data.map((c) => (
                <div key={c.id} className="between">
                  <strong>
                    {c.courseCode} · {c.sectionCode}
                  </strong>
                  <span className="badge">{c.termCode}</span>
                </div>
              ))
            )}
          </Panel>
        </div>
      )}
      {role !== 'Student' && (
        <div className="between">
          <h2>{role === 'Administrator' ? 'University overview · ' + date : 'More information'}</h2>
          <Link to={path(role, 'notifications')} className="row">
            <BellRing size={16} />
            Notification center
          </Link>
        </div>
      )}
      {role === 'Administrator' ? (
        <Period
          from={
            range === 'Custom'
              ? start
              : range === 'This month'
                ? format(startOfMonth(new Date()), 'yyyy-MM-dd')
                : range === 'Last 7 days'
                  ? format(subDays(new Date(), 6), 'yyyy-MM-dd')
                  : today
          }
          to={range === 'Custom' ? end : today}
        />
      ) : (
        <Panel title="Account shortcuts">
          <div className="between">
            <Link to={path(role, 'profile')}>University profile</Link>
            <Link to={path(role, 'activity')}>Review sign-in activity</Link>
          </div>
        </Panel>
      )}
    </div>
  )
}
