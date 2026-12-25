import { offlineDemo, demoTask } from '@/demo/mode'
import { useState, useRef, useEffect, type FormEvent } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { Download, ChevronLeft, ChevronRight, RefreshCw, Plus, X } from 'lucide-react'
import { z } from 'zod'
import { path, pages } from '@/app/navigation'
import { useAccount } from '@/features/authentication/session'
import { Panel, Button, Input, Select, Busy, Empty, Note, Failure } from '@/components/ui'
import { request, problem, ApiError } from '@/services/api/client'
import { lists, tasks, titles, categories, type Action, type Field } from './actions'
import { makeReport, saveReport, type Format } from './files'
import { useSearchParams } from 'react-router-dom'
import './portal.css'
const row = z.object({
  id: z.string(),
  title: z.string(),
  detail: z.string(),
  status: z.string(),
  category: z.string().nullish(),
  relatedArea: z.string().nullish(),
  relatedId: z.string().nullish(),
  when: z.string().nullable(),
  until: z.string().nullable(),
  completed: z.string().nullable(),
  term: z.string().nullable(),
  course: z.string().nullable(),
})
const schema = z.object({
  total: z.number().int().nonnegative(),
  page: z.number().int().positive(),
  rows: z.array(row),
})
const reportLimit = 2000
const snapshotSchema = schema.extend({
  snapshot: z.literal(true),
  page: z.literal(1),
  rows: z.array(row).max(reportLimit),
})
async function snapshot(endpoint: string, total: number, signal: AbortSignal) {
  if (total > reportLimit) throw new ApiError(413)
  const result = await request(endpoint + 'snapshot=true&page=1', snapshotSchema, { signal })
  if (
    result.total !== total ||
    result.rows.length !== total ||
    new Set(result.rows.map((r) => r.id)).size !== total
  )
    throw new ApiError(409)
  return result.rows
}
const receipt = z.object({ id: z.string().min(1) })
const card = z.object({ id: z.number(), status: z.string(), mode: z.literal('DEMO MODE') })
function control(f: Field, preset: string) {
  const attrs = {
    name: f.key,
    required: !f.optional,
    defaultValue: f.key === 'id' ? preset : undefined,
  }
  return (
    <label key={f.key}>
      <span>
        {f.label}
        {f.optional ? ' (optional)' : ''}
      </span>
      {f.choices ? (
        <Select {...attrs}>
          <option value="">Choose…</option>
          {f.choices.map((c) => (
            <option key={c}>{c}</option>
          ))}
        </Select>
      ) : f.type === 'checkbox' ? (
        <input type="checkbox" name={f.key} required />
      ) : (f.limit ?? 0) > 300 ? (
        <textarea className="input" rows={3} {...attrs} maxLength={f.limit} />
      ) : (
        <Input
          {...attrs}
          type={f.type === 'guid' ? 'text' : (f.type ?? 'text')}
          maxLength={f.limit}
          min={f.type === 'number' ? 1 : undefined}
          max={f.type === 'number' ? Number.MAX_SAFE_INTEGER : undefined}
          pattern={
            f.type === 'guid'
              ? '[a-fA-F0-9]{8}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}'
              : undefined
          }
        />
      )}
    </label>
  )
}
function values(action: Action, form: HTMLFormElement) {
  const data = new FormData(form)
  const body: Record<string, string | boolean | number> = { ...action.fixed }
  for (const field of action.fields) {
    const k = field.key,
      v = String(data.get(k) ?? '').trim()
    if (!v && field.optional) continue
    if (!v) throw new Error('required')
    body[k] =
      field.type === 'checkbox'
        ? true
        : field.type === 'number'
          ? Number(v)
          : field.type === 'datetime-local'
            ? new Date(v).toISOString()
            : k === 'active'
              ? v === 'Active'
              : k === 'resolve'
                ? v === 'Resolved'
                : v
  }
  return body
}
async function save(action: Action, form: HTMLFormElement) {
  const body = values(action, form)
  const { id, ...rest } = body
  if (action.endpoint === 'correct') {
    await request('/attendance/' + id + '/corrections', z.undefined(), {
      method: 'POST',
      body: rest,
    })
    return 'Correction submitted for Administrator review. The mark is unchanged.'
  }
  if (action.endpoint === 'card' || action.endpoint === 'cardStatus') {
    const edit = action.endpoint === 'cardStatus'
    const record = await request('/admin/demo/cards' + (edit ? '/' + id : ''), card, {
      method: edit ? 'PUT' : 'POST',
      body: edit ? rest : body,
    })
    return 'Demo card ' + record.id + ' · ' + record.status
  }
  const record = await request('/portal/' + action.endpoint, receipt, { method: 'POST', body })
  if (action.endpoint === 'invite' || body.operation === 'Resend')
    return 'Invitation saved. Check Invitations for delivery status. Reference ' + record.id
  return action.title + (offlineDemo ? ' · Saved in demo · ' : ' · Saved · ') + record.id
}
function Operations({
  actions,
  choice,
  choose,
  preset,
}: {
  actions: Action[]
  choice: string
  choose: (v: string) => void
  preset: string
}) {
  const client = useQueryClient()
  const [saving, setSaving] = useState(false),
    [error, setError] = useState(''),
    [message, setMessage] = useState('')
  const action = actions.find((x) => x.title === choice)
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    if (!action || saving) return
    setError('')
    setMessage('')
    setSaving(true)
    const form = e.currentTarget
    try {
      const confirmation = await save(action, form)
      form.reset()
      setMessage(confirmation)
      await client.invalidateQueries()
    } catch (err) {
      setError(
        err instanceof ApiError
          ? err.status === 409
            ? 'Conflict. Check the latest records and eligibility before trying again.'
            : err.status === 404
              ? 'Record or isolated demo unavailable. Check the reference and service configuration.'
              : problem(err)
          : 'Complete the required fields with valid values.',
      )
    } finally {
      setSaving(false)
    }
  }
  return (
    <div className="operation">
      <div className="row">
        <label>
          Action
          <Select
            aria-label="Campus action"
            value={choice}
            disabled={saving}
            onChange={(e) => {
              choose(e.target.value)
              setMessage('')
              setError('')
            }}
          >
            <option value="">Choose an action…</option>
            {actions.map((a) => (
              <option key={a.title}>{a.title}</option>
            ))}
          </Select>
        </label>
        {action && (
          <Button
            variant="ghost"
            aria-label="Close action"
            disabled={saving}
            onClick={() => {
              choose('')
              setError('')
              setMessage('')
            }}
          >
            <X />
            Close
          </Button>
        )}
      </div>
      {action && (
        <form aria-label={action.title} key={choice + preset} onSubmit={submit}>
          {action.note && <p>{action.note}</p>}
          <div className="portal-fields">{action.fields.map((f) => control(f, preset))}</div>
          {action.fields.some((f) => f.type === 'datetime-local') && (
            <small>Enter local times. Records are stored in UTC.</small>
          )}
          <div className="row">
            <Button disabled={saving}>
              <Plus />
              {saving ? 'Saving…' : action.title}
            </Button>
            <Button
              variant="outline"
              disabled={saving}
              type="reset"
              onClick={() => {
                setError('')
                setMessage('')
              }}
            >
              Clear form
            </Button>
          </div>
        </form>
      )}
      {error && <Note kind="error">{error}</Note>}
      {message && (
        <div className="receipt">
          <Note kind="ok">{message}</Note>
        </div>
      )}
    </div>
  )
}
const date = (s: string) => new Date(s).toLocaleString()
const related: Record<string, string> = {
  Leave: 'leave',
  Library: 'library',
  Academic: 'timetable',
  Attendance: 'attendance',
  Visitors: 'visitors',
  Complaints: 'complaints',
  Account: 'account',
}
const shortcuts: Record<string, string> = {
  invitations: 'manage',
  marks: 'correct',
  corrections: 'decide',
  leave: 'review',
  loans: 'return',
  cases: 'answer',
  visits: 'authorize-visit',
  notifications: 'read',
  sessions: 'cancel',
}
export default function Portal({ section }: { section: string }) {
  const [params, setParams] = useSearchParams()
  const account = useAccount(),
    choices = lists(section, account.role),
    actions = tasks(section, account.role).filter((a) => demoTask(a.endpoint))
  const [area, setArea] = useState(choices[0]),
    [page, setPage] = useState(1)
  const [choice, setChoice] = useState(''),
    [preset, setPreset] = useState('')
  const [filter, setFilter] = useState(''),
    [exporting, setExporting] = useState(false),
    [error, setError] = useState('')
  const top = useRef<HTMLDivElement>(null)
  const overdue = section === 'overdue',
    report = section === 'reports' || (section === 'books' && account.role === 'Librarian')
  const dated =
    !'students teachers departments programs rooms terms courses offerings enrollments assignments books copies'
      .split(' ')
      .includes(area)
  const academic = 'sessions marks effective offerings assignments enrollments'
    .split(' ')
    .includes(area)
  const endpoint = '/portal/list/' + area + '?' + (overdue ? 'status=Overdue&' : '') + filter
  const get = (i: number, signal?: AbortSignal) =>
    request(endpoint + 'page=' + i, schema, { signal })
  const result = useQuery({
    queryKey: ['portal', account.id, endpoint, page],
    queryFn: ({ signal }) => get(page, signal),
    enabled: !!area,
  })
  const data = result.data
  function apply(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const params = new URLSearchParams()
    for (const [k, v] of new FormData(e.currentTarget))
      if (String(v).trim()) params.set(k, String(v).trim())
    setFilter(params.size ? params.toString() + '&' : '')
    setPage(1)
    setError('')
  }
  const activeExport = useRef<AbortController | null>(null)
  useEffect(() => () => activeExport.current?.abort(), [endpoint])
  async function download(format: Format) {
    if (activeExport.current || !data) return
    const task = new AbortController()
    activeExport.current = task
    setExporting(true)
    setError('')
    try {
      const all = await snapshot(endpoint, data.total, task.signal)
      task.signal.throwIfAborted()
      const blob = await makeReport(format, titles[area], all)
      if (!top.current || task.signal.aborted || endpoint !== top.current.dataset.query) return
      await saveReport(
        blob,
        'UniPass-' + area + '-' + new Date().toISOString().slice(0, 10) + '.' + format,
        task.signal,
      )
    } catch {
      if (!task.signal.aborted)
        setError(
          'Export stopped. Refresh records, narrow the selection or try XLSX for extended characters.',
        )
    } finally {
      activeExport.current = null
      setExporting(false)
    }
  }
  const selected = section === 'notifications' ? params.get('message') : null
  const action = actions.find((x) => x.endpoint === shortcuts[area])
  if (!area) return null
  return (
    <div className="portal" ref={top} data-query={endpoint}>
      <Panel
        title={report ? 'Report explorer' : 'Records and actions'}
        action={
          <Button
            variant="outline"
            disabled={result.isFetching}
            onClick={() => void result.refetch()}
          >
            <RefreshCw />
            Reload records
          </Button>
        }
      >
        {offlineDemo && (
          <Note>
            {section === 'borrowing'
              ? 'Sample account DEMO-CS-001 · Available barcodes start at LIB-002.'
              : 'Offline sample records. Only supported practice actions are shown.'}
          </Note>
        )}
        {actions.length > 0 && (
          <Operations
            actions={actions}
            choice={choice}
            preset={preset}
            choose={(v) => {
              setChoice(v)
              setPreset('')
            }}
          />
        )}
        {selected && <MessageDetail key={selected} id={selected} close={() => setParams({})} />}
        {section === 'timetable' && account.role === 'Administrator' && area === 'sessions' && (
          <MonthView />
        )}
        <div className="record-bar">
          {choices.length > 1 ? (
            <label>
              Record type
              <Select
                value={area}
                onChange={(e) => {
                  setArea(e.target.value)
                  setPage(1)
                  setFilter('')
                  setError('')
                }}
              >
                {choices.map((x) => (
                  <option key={x} value={x}>
                    {titles[x]}
                  </option>
                ))}
              </Select>
            </label>
          ) : (
            <h3>{overdue ? 'Overdue loans' : titles[area]}</h3>
          )}
          <form key={area} onSubmit={apply} aria-label="Record filters" className="record-filters">
            <label>
              Search records
              <Input type="search" maxLength={100} name="q" placeholder="Name, text or ID" />
            </label>
            {!overdue && (
              <label>
                Exact status
                <Input name="status" maxLength={48} placeholder="Any" />
              </label>
            )}
            {area === 'cases' && (
              <label>
                Filter by category
                <Select name="category">
                  <option value="">All categories</option>
                  {categories.map((c) => (
                    <option key={c}>{c}</option>
                  ))}
                </Select>
              </label>
            )}
            {academic && (
              <>
                <label>
                  Filter by term
                  <Input name="term" maxLength={32} />
                </label>
                <label>
                  Filter by course
                  <Input name="course" maxLength={32} />
                </label>
              </>
            )}
            {dated && (
              <>
                <label>
                  From day (UTC)
                  <Input type="date" name="from" />
                </label>
                <label>
                  Through day (UTC)
                  <Input type="date" name="to" />
                </label>
              </>
            )}
            {dated && (
              <label>
                Sort records
                <Select name="sort">
                  <option value="new">Newest first</option>
                  <option value="old">Oldest first</option>
                  <option value="title">Title</option>
                </Select>
              </label>
            )}
            <Button>Apply filters</Button>
            <Button
              type="reset"
              variant="outline"
              onClick={() => {
                setPage(1)
                setFilter('')
                setError('')
              }}
            >
              Clear filters
            </Button>
          </form>
        </div>
        {error && <Note kind="error">{error}</Note>}
        {report && data && data.total > reportLimit && (
          <Note>
            Narrow the filters to 2,000 records or fewer to see totals and download reports.
          </Note>
        )}
        {report && data && data.total > 0 && data.total <= reportLimit && (
          <Summary key={endpoint} endpoint={endpoint} total={data.total} />
        )}
        {result.error ? (
          <Failure error={result.error} retry={result.refetch} />
        ) : !data ? (
          <Busy />
        ) : (
          <>
            <div className="between">
              <strong aria-live="polite">
                {data.total} {data.total === 1 ? 'result' : 'results'} · Page {page} of{' '}
                {Math.max(1, Math.ceil(data.total / 20))}
              </strong>
              {report && (
                <div className="row">
                  {(['csv', 'pdf', 'xlsx'] as const).map((f) => (
                    <Button
                      key={f}
                      variant="outline"
                      disabled={exporting || !data.total || data.total > reportLimit}
                      onClick={() => void download(f)}
                    >
                      <Download />
                      {exporting ? 'Preparing…' : 'Export filtered ' + f.toUpperCase()}
                    </Button>
                  ))}
                </div>
              )}
            </div>
            {!data.rows.length ? (
              <Empty>No records for this selection</Empty>
            ) : (
              <ul className="campus-rows">
                {data.rows.map((x) => {
                  const dest = area === 'notifications' && related[x.title]
                  return (
                    <li key={x.id}>
                      <div>
                        <div className="between">
                          <strong>
                            {x.title} <small> · {x.id}</small>
                          </strong>
                          <span className="badge">Status · {x.status}</span>
                        </div>
                        {x.category && <small>Category · {x.category}</small>}
                        <p>{x.detail}</p>
                        {area === 'users' && !offlineDemo && (
                          <Link to={'/admin/users/' + x.id}>View account</Link>
                        )}
                        {area === 'notifications' && (
                          <Link to={'?message=' + x.id}>View message</Link>
                        )}
                        <small>
                          {[
                            x.term,
                            x.course,
                            x.when && (area === 'invitations' ? 'Expires · ' : '') + date(x.when),
                            x.until && (area === 'loans' ? 'Due · ' : 'Until · ') + date(x.until),
                            x.completed &&
                              (area === 'devices' ? 'Last seen · ' : 'Completed · ') +
                                date(x.completed),
                          ]
                            .filter(Boolean)
                            .join(' · ')}
                        </small>
                        {dest && pages(account.role).some(([key]) => key === dest) && (
                          <Link to={path(account.role, dest)}>Open {x.title.toLowerCase()}</Link>
                        )}
                      </div>
                      {action &&
                        ![
                          'Read',
                          'Used',
                          'Revoked',
                          'Returned',
                          'Approved',
                          'Rejected',
                          'Cancelled',
                          'Resolved',
                        ].includes(x.status) && (
                          <Button
                            variant="outline"
                            onClick={() => {
                              setChoice(action.title)
                              setPreset(x.id)
                              top.current?.scrollIntoView({ block: 'start' })
                              requestAnimationFrame(() =>
                                top.current
                                  ?.querySelector<HTMLInputElement>('form input[name=id]')
                                  ?.focus(),
                              )
                            }}
                          >
                            Use reference
                          </Button>
                        )}
                    </li>
                  )
                })}
              </ul>
            )}
            {(page > 1 || data.total > 20) && (
              <div className="row">
                <Button variant="outline" disabled={page === 1} onClick={() => setPage(page - 1)}>
                  <ChevronLeft />
                  Earlier page
                </Button>
                <Button
                  variant="outline"
                  disabled={page * 20 >= data.total}
                  onClick={() => setPage(page + 1)}
                >
                  Next records
                  <ChevronRight />
                </Button>
              </div>
            )}
          </>
        )}
      </Panel>
    </div>
  )
}

function MessageDetail({ id, close }: { id: string; close: () => void }) {
  const me = useAccount()
  const message = useQuery({
    queryKey: ['portal', me.id, 'message', id],
    queryFn: async ({ signal }) => {
      if (!/^[0-9]{1,19}$/.test(id)) throw new ApiError(404)
      const item = (await request('/portal/list/notifications?ref=' + id, schema, { signal }))
        .rows[0]
      if (!item) throw new ApiError(404)
      return item
    },
  })
  const item = message.data
  const [show, toggle] = useState(false)
  const linked = useQuery({
    queryKey: ['portal', me.id, 'related', item?.relatedArea, item?.relatedId],
    enabled: !!item && show,
    queryFn: async ({ signal }) => {
      if (
        !item?.relatedArea ||
        ![
          'sessions',
          'enrollments',
          'assignments',
          'marks',
          'corrections',
          'loans',
          'cases',
          'leave',
          'visits',
        ].includes(item.relatedArea) ||
        !item.relatedId?.match(/^[a-zA-Z0-9-]+$/)
      )
        throw new ApiError(404)
      const x = (
        await request('/portal/list/' + item.relatedArea + '?ref=' + item.relatedId, schema, {
          signal,
        })
      ).rows[0]
      if (!x) throw new ApiError(404)
      return x
    },
  })
  return (
    <section aria-label="Message details" className="inbox-detail">
      <div className="between">
        <h3>Message details</h3>
        <Button variant="outline" onClick={close}>
          Close message
        </Button>
      </div>
      {message.error ? (
        <Failure error={message.error} retry={message.refetch} />
      ) : !item ? (
        <Busy />
      ) : (
        <>
          <strong>
            {item.title} · {item.status}
          </strong>
          <p>{item.detail}</p>
          {item.relatedId && (
            <Button variant="outline" aria-expanded={show} onClick={() => toggle(!show)}>
              {show ? 'Hide related record' : 'Open related record'}
            </Button>
          )}
          {show &&
            (linked.error ? (
              <Failure error={linked.error} retry={linked.refetch} />
            ) : !linked.data ? (
              <Busy />
            ) : (
              <div role="status">
                <strong>
                  {linked.data.title} · {linked.data.status}
                </strong>
                <p>{linked.data.detail}</p>
              </div>
            ))}
        </>
      )}
    </section>
  )
}
async function collect(endpoint: string, signal: AbortSignal, total?: number) {
  const items: z.infer<typeof row>[] = []
  let i = 1
  do {
    const result = await request(endpoint + 'page=' + i, schema, { signal })
    total ??= result.total
    if (result.page !== i++ || total !== result.total || (!result.rows.length && total > 0))
      throw new ApiError(409)
    items.push(...result.rows)
  } while (items.length < total)
  if (items.length !== total || new Set(items.map((x) => x.id)).size !== total)
    throw new ApiError(409)
  return items
}
function Summary({ endpoint, total }: { endpoint: string; total: number }) {
  const me = useAccount()
  const [open, set] = useState(false)
  const stats = useQuery({
    enabled: open,
    queryKey: ['portal', me.id, 'totals', endpoint, total],
    queryFn: async ({ signal }) => {
      const rows = await snapshot(endpoint, total, signal)
      const counts = new Map<string, number>()
      for (const r of rows) counts.set(r.status, (counts.get(r.status) ?? 0) + 1)
      return Array.from(counts.entries())
    },
  })
  return (
    <div>
      <Button variant="outline" aria-expanded={open} onClick={() => set(!open)}>
        {open ? 'Hide totals' : 'Show filtered totals'}
      </Button>
      {open &&
        (stats.error ? (
          <Failure error={stats.error} retry={stats.refetch} />
        ) : !stats.data ? (
          <Busy />
        ) : (
          <div className="report-totals">
            {stats.data.map(([name, n]) => (
              <div key={name}>
                <span>
                  {name} · {n} of {total}
                </span>
                <meter aria-label={name} min={0} max={total} value={n} />
              </div>
            ))}
          </div>
        ))}
    </div>
  )
}
function MonthView() {
  const a = useAccount()
  const [month, set] = useState(() => new Date().toISOString().slice(0, 7))
  const [day, pick] = useState('')
  const [open, expand] = useState(false)
  const [y, m] = month.split('-').map(Number)
  const days = new Date(Date.UTC(y, m, 0)).getUTCDate()
  const offset = new Date(Date.UTC(y, m - 1, 1)).getUTCDay()
  const rows = useQuery({
    enabled: open,
    queryKey: ['portal', a.id, 'calendar', month],
    queryFn: ({ signal }) =>
      collect(
        '/portal/list/sessions?sort=old&from=' + month + '-01&to=' + month + '-' + days + '&',
        signal,
      ),
  })
  return (
    <div>
      <Button variant="outline" aria-expanded={open} onClick={() => expand(!open)}>
        {open ? 'Close calendar' : 'Open class calendar'}
      </Button>
      {open && (
        <section aria-label="Administration calendar">
          <label>
            Calendar month (UTC)
            <Input
              type="month"
              min="1900-01"
              max="9999-12"
              value={month}
              onChange={(e) => {
                if (e.target.value && e.target.validity.valid) {
                  set(e.target.value)
                  pick('')
                }
              }}
            />
          </label>
          {rows.error ? (
            <Failure error={rows.error} retry={rows.refetch} />
          ) : !rows.data ? (
            <Busy />
          ) : (
            <>
              <p>
                All classes in this month, independent of the list filters. Select a day to see its
                sessions.
              </p>
              <div className="month-grid">
                {['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa'].map((k) => (
                  <span key={k}>{k}</span>
                ))}
                {Array.from({ length: days }, (_, i) => {
                  const date = month + '-' + String(i + 1).padStart(2, '0'),
                    count = rows.data.filter((x) => x.when?.startsWith(date)).length
                  return (
                    <button
                      key={date}
                      style={i === 0 ? { gridColumnStart: offset + 1 } : undefined}
                      type="button"
                      aria-pressed={day === date}
                      aria-label={date + ' · ' + count + ' sessions'}
                      onClick={() => pick(day === date ? '' : date)}
                    >
                      {i + 1}
                      {count > 0 && <small>{count}</small>}
                    </button>
                  )
                })}
              </div>
              <div role="status">
                {rows.data.filter((x) => !day || x.when?.startsWith(day)).length === 0
                  ? 'No sessions for this selection'
                  : rows.data
                      .filter((x) => !day || x.when?.startsWith(day))
                      .map((x) => (
                        <p key={x.id}>
                          {x.when?.slice(0, 16).replace('T', ' ')} UTC · {x.title} · {x.status} ·{' '}
                          {x.detail}
                        </p>
                      ))}
              </div>
            </>
          )}
        </section>
      )}
    </div>
  )
}
