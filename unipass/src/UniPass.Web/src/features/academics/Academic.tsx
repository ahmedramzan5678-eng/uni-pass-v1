import { offlineDemo } from '@/demo/mode'
import Portal from '@/features/portal/Portal'
import { lazy, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useQuery, useQueryClient, useIsFetching } from '@tanstack/react-query'
import {
  format,
  addDays,
  addMonths,
  addWeeks,
  startOfWeek,
  isSameDay,
  isSameMonth,
  parseISO,
} from 'date-fns'
import { ChevronRight, ChevronLeft, RefreshCw } from 'lucide-react'
import { useAccount } from '@/features/authentication/session'
import { Grid } from '@/components/Grid'
import { Guide } from '@/components/Guide'
import {
  Button,
  Busy,
  DateField,
  Empty,
  Failure,
  Input,
  Note,
  Panel,
  Select,
  Unavailable,
} from '@/components/ui'
import { request } from '@/services/api/client'
import {
  offering,
  useMarks,
  useSchedule,
  lessonDetail,
  roster,
  type Lesson,
  type Course,
  type Mark,
  classNameFor,
} from './reads'
import Devices from './Devices'
const stamp = (raw: string) => format(raw, 'MMM d, yyyy · p')
function Calendar({ classes, courses }: { classes: Lesson[]; courses: Course[] }) {
  const [day, date] = useState(new Date()),
    [mode, view] = useState('Week'),
    [course, pick] = useState('')
  const week = startOfWeek(day, { weekStartsOn: 1 })
  const move = (n: number) =>
    date((mode === 'Week' ? addWeeks : mode === 'Day' ? addDays : addMonths)(day, n))
  const rows = classes.filter(
    (c) =>
      (!course || c.offeringId === Number(course)) &&
      (mode === 'Day'
        ? isSameDay(c.startUtc, day)
        : mode === 'Month'
          ? isSameMonth(c.startUtc, day)
          : isSameDay(startOfWeek(c.startUtc, { weekStartsOn: 1 }), week)),
  )
  const teacher = useAccount().role === 'Teacher'
  return (
    <Panel title="Class calendar">
      <div className="row formrow">
        <label>
          View
          <Select value={mode} onChange={(e) => view(e.target.value)}>
            {['Day', 'Week', 'Month'].map((v) => (
              <option key={v}>{v}</option>
            ))}
          </Select>
        </label>
        <DateField
          label="Date"
          value={format(day, 'yyyy-MM-dd')}
          onChange={(e) => {
            if (e.target.value) date(parseISO(e.target.value))
          }}
        />
        <label>
          Course
          <Select value={course} onChange={(e) => pick(e.target.value)}>
            <option value="">All courses</option>
            {courses.map((c) => (
              <option key={c.id} value={c.id}>
                {classNameFor(c.id, courses)}
              </option>
            ))}
          </Select>
        </label>
      </div>
      <div className="between">
        <h2 aria-live="polite">
          {mode === 'Week'
            ? format(week, 'MMM d') + ' – ' + format(addDays(week, 6), 'MMM d, yyyy')
            : format(day, mode === 'Month' ? 'MMMM yyyy' : 'EEEE, MMM d')}
        </h2>
        <div className="row">
          <Button variant="outline" aria-label="Previous period" onClick={() => move(-1)}>
            <ChevronLeft />
          </Button>
          <Button variant="outline" onClick={() => date(new Date())}>
            Today
          </Button>
          <Button variant="outline" aria-label="Next period" onClick={() => move(1)}>
            <ChevronRight />
          </Button>
        </div>
      </div>
      {rows.length ? (
        rows.map((c) => (
          <article
            style={{
              borderLeft: '3px solid var(--link)',
              padding: '12px 16px',
              background: 'var(--bg)',
              borderRadius: 6,
            }}
            className="between"
            key={c.id}
          >
            <div>
              <strong>{classNameFor(c.offeringId, courses)}</strong>
              <p>
                {stamp(c.startUtc)} – {stamp(c.endUtc)}
              </p>
              <small>
                Attendance · {stamp(c.opensUtc)} – {stamp(c.closesUtc)}
              </small>
            </div>
            <span className="badge">
              {c.cancelled
                ? 'Cancelled'
                : c.active
                  ? 'Attendance open'
                  : 'Outside attendance window'}
            </span>
            {teacher && <Link to={'/teacher/attendance?session=' + c.id}>View attendance</Link>}
          </article>
        ))
      ) : (
        <Empty>No scheduled classes for this period</Empty>
      )}
      <small>
        Times use your device time zone · {Intl.DateTimeFormat().resolvedOptions().timeZone}
      </small>
    </Panel>
  )
}
function History({
  marks,
  courses,
  classes,
  teacher = false,
}: {
  marks: Mark[]
  courses: Course[]
  classes: Lesson[]
  teacher?: boolean
}) {
  const [filter, set] = useState(''),
    [q, edit] = useSearchParams()
  const selected = marks.find((m) => m.id === q.get('record'))
  const visible = marks.filter((m) => !filter || filter === m.status)
  return (
    <Panel title={teacher ? 'Recorded marks' : 'Attendance history'}>
      {teacher && (
        <p>Only recorded marks are shown. A missing record does not establish absence.</p>
      )}
      {marks.length > 0 && (
        <label>
          Attendance status
          <Select value={filter} onChange={(e) => set(e.target.value)}>
            <option value="">All statuses</option>
            {Array.from(new Set(marks.map((m) => m.status))).map((s) => (
              <option key={s}>{s}</option>
            ))}
          </Select>
        </label>
      )}
      <Grid
        caption="Attendance records"
        head={[
          'Recorded',
          teacher ? 'Student ID' : 'Course',
          'Session',
          'Status',
          'Mode',
          'Details',
        ]}
        rows={visible.map((m) => {
          const lesson = classes.find((c) => c.id === m.sessionId)
          return [
            { value: m.recordedUtc, content: stamp(m.recordedUtc) },
            teacher
              ? m.studentId
              : lesson
                ? classNameFor(lesson.offeringId, courses)
                : 'Unavailable',
            m.sessionId,
            m.status,
            m.mode,
            {
              value: m.id,
              content: (
                <Button
                  variant="outline"
                  onClick={() => {
                    const next = new URLSearchParams(q)
                    next.set('record', m.id)
                    edit(next)
                  }}
                >
                  View
                </Button>
              ),
            },
          ]
        })}
      />
      {selected && (
        <div className="stack">
          <div className="between">
            <h3>Attendance details</h3>
            <Button
              variant="outline"
              onClick={() => {
                const next = new URLSearchParams(q)
                next.delete('record')
                edit(next)
              }}
            >
              Close details
            </Button>
          </div>
          <p>
            {selected.status} · Session {selected.sessionId} · {stamp(selected.recordedUtc)} ·{' '}
            {selected.mode}
          </p>
          <small>Record {selected.id}</small>
        </div>
      )}
      <p>
        Correction requests require Administrator review. Pending requests leave marks unchanged.
      </p>
    </Panel>
  )
}
function Roster({ classes, courses }: { classes: Lesson[]; courses: Course[] }) {
  const [q, set] = useSearchParams()
  const lesson = classes.find((c) => c.id === Number(q.get('session')))
  const detail = useQuery({
    queryKey: ['session', lesson?.id],
    enabled: !!lesson,
    queryFn: ({ signal }) => lessonDetail(lesson!.id, signal),
  })
  const marks = useQuery({
    queryKey: ['roster', lesson?.id],
    enabled: !!detail.data,
    queryFn: ({ signal }) => roster(lesson!.id, signal),
  })
  return (
    <>
      <Panel title="Assigned sessions">
        <label>
          Class session
          <Select
            value={lesson?.id ?? ''}
            onChange={(e) => set(e.target.value ? { session: e.target.value } : {})}
          >
            <option value="">Choose a session</option>
            {classes.map((c) => (
              <option key={c.id} value={c.id}>
                {classNameFor(c.offeringId, courses)} · {stamp(c.startUtc)}
              </option>
            ))}
          </Select>
        </label>
        {detail.error ? (
          <Failure error={detail.error} retry={detail.refetch} />
        ) : (
          detail.data && (
            <p>
              {detail.data.cancelled
                ? 'Cancelled'
                : detail.data.active
                  ? 'Attendance open'
                  : 'Outside attendance window'}{' '}
              · {stamp(detail.data.startUtc)}
            </p>
          )
        )}
        {!classes.length && <Empty>No assigned sessions</Empty>}
        <p>
          For an unavailable or unsuccessful verification, use Verify manually after checking
          identity in person.
        </p>
      </Panel>
      {lesson &&
        (marks.error ? (
          <Failure error={marks.error} retry={marks.refetch} />
        ) : marks.data ? (
          <History key={lesson.id} teacher classes={classes} courses={courses} marks={marks.data} />
        ) : (
          !detail.error && <Busy />
        ))}
    </>
  )
}
function Personal({ calendar }: { calendar: boolean }) {
  const client = useQueryClient()
  const readingSession = useIsFetching({ queryKey: ['session'] })
  const readingRoster = useIsFetching({ queryKey: ['roster'] })
  const { courses, schedule } = useSchedule(),
    marks = useMarks(),
    a = useAccount()
  if (courses.error || schedule.error)
    return (
      <Failure
        error={courses.error || schedule.error}
        retry={() => void (courses.error ? courses : schedule).refetch()}
      />
    )
  if (!courses.data || !schedule.data) return <Busy />
  const props = { courses: courses.data, classes: schedule.data }
  return (
    <div className="stack">
      <div className="between">
        <h1>{calendar ? 'My timetable' : a.teacherId ? 'Class attendance' : 'My attendance'}</h1>
        <Button
          variant="outline"
          onClick={() => {
            void courses.refetch()
            void schedule.refetch()
            if (!calendar && a.studentId) void marks.refetch()
            if (!calendar && a.teacherId) {
              void client.refetchQueries({ type: 'active', queryKey: ['session'] })
              void client.refetchQueries({ type: 'active', queryKey: ['roster'] })
            }
          }}
          disabled={
            courses.isFetching ||
            schedule.isFetching ||
            marks.isFetching ||
            !!readingSession ||
            !!readingRoster
          }
        >
          <RefreshCw />
          Refresh
        </Button>
      </div>
      {(a.teacherId || !calendar) && <Portal section={calendar ? 'timetable' : 'attendance'} />}
      {calendar ? (
        <>
          <Calendar {...props} />
          <Panel title={a.teacherId ? 'Teaching assignments' : 'Enrolled courses'}>
            <Grid
              caption="My courses"
              head={['Course', 'Section', 'Term']}
              rows={courses.data.map((c) => [c.courseCode, c.sectionCode, c.termCode])}
            />
          </Panel>
        </>
      ) : a.teacherId ? (
        <Roster {...props} />
      ) : marks.error ? (
        <Failure error={marks.error} retry={marks.refetch} />
      ) : marks.data ? (
        <History {...props} marks={marks.data} />
      ) : (
        <Busy />
      )}
    </div>
  )
}
function Offerings() {
  const [term, edit] = useState(''),
    [limit, pick] = useState('25'),
    [filter, search] = useState(''),
    [invalid, set] = useState(false)
  const result = useQuery({
    queryKey: ['offerings', filter],
    enabled: !!filter,
    queryFn: ({ signal }) => request('/offerings?' + filter, offering.array(), { signal }),
  })
  return (
    <Panel title="Course offerings">
      <form
        className="row formrow"
        onSubmit={(e) => {
          e.preventDefault()
          const t = term.trim()
          const valid = /^[A-Za-z0-9][A-Za-z0-9._-]{0,31}$/.test(t)
          set(!valid)
          if (valid) {
            const next = new URLSearchParams({ term: t, limit }).toString()
            if (filter === next) void result.refetch()
            else search(next)
          }
        }}
      >
        <label>
          Term code
          <Input
            value={term}
            maxLength={32}
            onChange={(e) => edit(e.target.value)}
            aria-invalid={invalid}
          />
        </label>
        <label>
          Result limit
          <Select value={limit} onChange={(e) => pick(e.target.value)}>
            {[10, 25, 50, 100].map((n) => (
              <option key={n}>{n}</option>
            ))}
          </Select>
        </label>
        <Button disabled={result.isFetching}>Search offerings</Button>
        <Button
          type="button"
          variant="outline"
          onClick={() => {
            search('')
            edit('')
            pick('25')
            set(false)
          }}
        >
          Reset
        </Button>
      </form>
      {invalid && <Note kind="error">Enter a term code beginning with a letter or number.</Note>}
      {filter && (
        <>
          <p>
            First {new URLSearchParams(filter).get('limit')} results at most · term{' '}
            {new URLSearchParams(filter).get('term')}. Additional pages and totals are unavailable.
          </p>
          {result.error ? (
            <Failure error={result.error} retry={result.refetch} />
          ) : result.data ? (
            <Grid
              caption="Matching course offerings"
              head={['Course', 'Section', 'Term']}
              rows={result.data.map((c) => [c.courseCode, c.sectionCode, c.termCode])}
            />
          ) : (
            <Busy />
          )}
        </>
      )}
    </Panel>
  )
}
const timetable = {
  'Room capacity': 'Capacity and room equipment are not tracked.',
  Publication:
    'Draft and publication workflows require separate rules. Scheduled sessions appear immediately.',
}
const attendance = {
  'Physical readers': 'Device registration alone cannot verify a physical reader.',
  'Face privacy':
    'References and captures stay out of the portal. Enrollment requires the authorized demo clerk.',
}
const StationPanel = lazy(() => import('@/demo/StationPanel'))
export default function Academic({ section }: { section: string }) {
  const a = useAccount(),
    calendar = section === 'timetable'
  if (a.teacherId || a.studentId) return <Personal calendar={calendar} />
  if (a.role === 'Security Staff')
    return (
      <div className="stack">
        <h1>Attendance monitoring</h1>
        <Unavailable title="Monitoring unavailable">
          Your role has no authorized exception feed. Device and biometric information remains
          private.
        </Unavailable>
      </div>
    )
  return (
    <div className="stack">
      <h1>{calendar ? 'Timetable' : 'Attendance'} management</h1>
      {offlineDemo && !calendar && a.role === 'Administrator' && <StationPanel />}
      <Portal section={section} />
      {calendar ? <Offerings /> : !offlineDemo && <Devices />}
      <Guide
        title={calendar ? 'Scheduling services' : 'Attendance services'}
        description="Check the data and permissions needed for each workflow."
        items={calendar ? timetable : attendance}
      />
    </div>
  )
}
