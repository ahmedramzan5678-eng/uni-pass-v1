import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { ChevronRight, ArrowUpRight, CalendarDays, Bell, CalendarRange } from 'lucide-react'
import { format } from 'date-fns'
import { z } from 'zod'
import { request } from '@/services/api/client'
import { useAccount } from '@/features/authentication/session'
import { Busy, Failure } from '@/components/ui'
import { classNameFor, type Course, type Lesson, type Mark } from '@/features/academics/reads'
import { Horizon } from '@/components/Horizon'
import { StudentPass, PassDialog } from './Pass'

const messages = z.object({
  rows: z.array(z.object({ id: z.string(), title: z.string(), status: z.string() })),
})
function Notices() {
  const account = useAccount()
  const inbox = useQuery({
    queryKey: ['home-notices', account.id],
    queryFn: ({ signal }) => request('/portal/list/notifications?page=1', messages, { signal }),
    staleTime: 0,
  })
  return (
    <section className="headlines">
      <div className="between">
        <h2>
          <Bell aria-hidden />
          Notices
        </h2>
        <Link to="/student/notifications">Notification center</Link>
      </div>
      {inbox.isLoading ? (
        <Busy />
      ) : inbox.error ? (
        <Failure error={inbox.error} retry={inbox.refetch} />
      ) : inbox.data?.rows.length ? (
        inbox.data.rows.slice(0, 2).map((row) => (
          <Link
            className="headline"
            key={row.id}
            to={'/student/notifications?message=' + encodeURIComponent(row.id)}
          >
            <span className={row.status === 'Unread' ? 'unread' : ''}>{row.title}</span>
            <small>{row.status}</small>
            <ChevronRight size={16} />
          </Link>
        ))
      ) : (
        <p>No notices yet</p>
      )}
    </section>
  )
}
function Records({ marks }: { marks?: Mark[] }) {
  const present = marks?.filter((m) => m.status === 'Present').length ?? 0
  const fraction = marks?.length ? present / marks.length : 0
  const breakdown = new Map<string, number>()
  for (const { status } of marks ?? []) breakdown.set(status, (breakdown.get(status) ?? 0) + 1)
  return (
    <Link to="/student/attendance" className="records">
      <span className="gauge">
        <svg viewBox="0 0 100 100" aria-hidden>
          <defs>
            <linearGradient id="ice" x1="0" y1="0" x2="1" y2="1">
              <stop stopColor="#8ad1ff" />
              <stop offset=".52" stopColor="#acafff" />
              <stop offset="1" stopColor="#b58af6" />
            </linearGradient>
          </defs>
          <circle cx="50" cy="50" r="42" fill="none" stroke="var(--line)" strokeWidth="11" />
          {fraction > 0 && (
            <g transform="rotate(-90 50 50)" strokeLinecap="round" fill="none">
              <circle
                cx="50"
                cy="50"
                r="42"
                pathLength="100"
                stroke="url(#ice)"
                strokeWidth="11"
                className="dial-value"
                strokeDasharray={fraction * 100 + ' 100'}
              />
              <circle
                cx="50"
                cy="50"
                r="45"
                pathLength="100"
                stroke="#ffffffa3"
                strokeWidth="1.6"
                className="dial-value"
                strokeDasharray={fraction * 100 + ' 100'}
              />
            </g>
          )}
        </svg>
        <strong>{marks ? present : '—'}</strong>
      </span>
      <span>
        <strong>Attendance</strong>
        <small>
          {marks?.length
            ? present + ' present of ' + marks.length + ' recorded'
            : marks
              ? 'No marks recorded'
              : 'Records unavailable'}
        </small>
        {marks?.length ? (
          <small>
            {[...breakdown]
              .filter(([k]) => k !== 'Present')
              .map(([k, n]) => n + ' ' + k.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase())
              .join(' · ')}
          </small>
        ) : null}
      </span>
      <ChevronRight size={19} />
    </Link>
  )
}
export default function StudentHome({
  name,
  today,
  courses,
  marks,
}: {
  name?: string
  today?: Lesson[]
  courses?: Course[]
  marks?: Mark[]
}) {
  const hour = new Date().getHours()
  const [open, setOpen] = useState(false)
  return (
    <div className="student-home">
      <div className="hero-scene">
        <Horizon />
        <div className="hello">
          <p>
            <CalendarDays size={16} aria-hidden />
            {format(new Date(), 'EEEE, d MMMM')}
          </p>
          <h1 className="sr-only">Student dashboard</h1>
          <div className="salute">
            Good {hour < 12 ? 'morning' : hour < 17 ? 'afternoon' : 'evening'}
            {name && (
              <>
                , <em>{name.trim().split(/\s+/)[0]}.</em>
              </>
            )}
          </div>
          <button
            type="button"
            className="hero-action"
            aria-haspopup="dialog"
            onClick={() => setOpen(true)}
          >
            View my pass <ArrowUpRight size={18} aria-hidden />
          </button>
        </div>
        <StudentPass onOpen={() => setOpen(true)} />
        {open && <PassDialog open={open} onOpenChange={setOpen} />}
      </div>
      <section className="agenda welcome">
        <div className="between">
          <h2>
            <CalendarRange aria-hidden />
            Today’s classes
          </h2>
          <Link to="/student/timetable">
            View timetable <ArrowUpRight size={15} aria-hidden />
          </Link>
        </div>
        {!today ? (
          <p>Schedule unavailable</p>
        ) : today.length ? (
          today
            .slice()
            .sort((a, b) => a.startUtc.localeCompare(b.startUtc))
            .map((r) => (
              <div className="lesson-row" key={r.id}>
                <time dateTime={r.startUtc}>{format(r.startUtc, 'p')}</time>
                <strong>{classNameFor(r.offeringId, courses)}</strong>
                <small className={r.active ? 'live-session' : ''}>
                  {r.active ? 'Attendance open' : 'Until ' + format(r.endUtc, 'p')}
                </small>
              </div>
            ))
        ) : (
          <p>No classes scheduled today</p>
        )}
      </section>
      <Records marks={marks} />
      <Notices />
    </div>
  )
}
