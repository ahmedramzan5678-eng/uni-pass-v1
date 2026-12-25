import { offlineDemo } from '@/demo/mode'
import Portal from '@/features/portal/Portal'
import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Search } from 'lucide-react'
import { useAccount, accountSchema, type Account } from '@/features/authentication/session'
import { request, problem, ApiError } from '@/services/api/client'
import { Guide } from '@/components/Guide'
import { Input, Button, Note, Panel, Busy, Failure, Overlay, Select } from '@/components/ui'
const students = {
  'Record links':
    'Institutional IDs and account links are permanent. Use the status control for an inactive student.',
  'Card policy':
    'Only an isolated demonstration can assign test cards. Physical reader commissioning is pending.',
}
const teachers = {
  'Employment information':
    'The directory uses department and designation. Private employment documents are outside its scope.',
  'Permanent links': 'Academic links stay fixed after activation.',
}
const users = {
  'Password administration': 'Only the trusted operator can issue private recovery codes.',
  'Email provider':
    'A verified operator collects Development invitations. External email delivery is unverified.',
  'Academic accounts': 'Link an active institutional record only once.',
  'Staff roles': 'Each account holds one role. Only non-academic staff roles may be reassigned.',
  Activation:
    'The invited user sets a password on the activation page. Used or revoked codes cannot be reused.',
  Deactivation: 'Deactivation revokes access. There is no self-service reversal.',
}
const staff = ['Administrator', 'Security Staff', 'Librarian']
function find(id: string, signal?: AbortSignal) {
  return request(
    '/admin/accounts/' + id,
    accountSchema.refine((x) => x.id.toLowerCase() === id.toLowerCase()),
    { signal },
  )
}
function Manage({ record, refresh }: { record: Account; refresh: () => Promise<Account> }) {
  const me = useAccount()
  const [action, ask] = useState(''),
    [role, choose] = useState(''),
    [pending, set] = useState(false),
    [feedback, say] = useState<{ ok: boolean; text: string }>()
  const history = useQuery({
    queryKey: ['portal', 'account-history', record.id],
    queryFn: ({ signal }) =>
      request(
        '/portal/accounts/' + record.id + '/history',
        z.array(
          z.object({
            id: z.string(),
            title: z.string(),
            detail: z.string(),
            when: z.iso.datetime(),
          }),
        ),
        { signal },
      ),
  })
  const eligible = record.active && record.id !== me.id
  const assigned = staff.includes(record.role)
  const update = async () => {
    if (pending || !eligible || !action) return
    set(true)
    say(undefined)
    const change = action === 'Replace role'
    try {
      await request(
        '/admin/accounts/' + record.id + (change ? '/role' : '/deactivate'),
        z.undefined(),
        change ? { method: 'PUT', body: { role } } : { method: 'POST' },
      )
      const after = await refresh()
      if (change ? after.role !== role : after.active) throw new ApiError(409)
      say({
        ok: true,
        text: change ? 'Role updated to ' + after.role + '.' : 'Account deactivated.',
      })
      choose('')
    } catch (e) {
      say({ ok: false, text: 'Change not confirmed. ' + problem(e) })
    } finally {
      ask('')
      set(false)
    }
  }
  return (
    <Panel title="Account details" action={<Link to="/admin/users">New lookup</Link>}>
      <dl className="details">
        {Object.entries({
          Email: record.email,
          'Account ID': record.id,
          Role: record.role,
          Status: record.active ? 'Active' : 'Inactive',
          'Linked record': record.studentId
            ? 'Student ' + record.studentId
            : record.teacherId
              ? 'Teacher ' + record.teacherId
              : 'Standalone',
        }).map(([k, v]) => (
          <div key={k}>
            <dt>{k}</dt>
            <dd>{v}</dd>
          </div>
        ))}
      </dl>
      <details>
        <summary>Account status history</summary>
        {history.error ? (
          <Failure error={history.error} retry={history.refetch} />
        ) : !history.data ? (
          <Busy />
        ) : !history.data.length ? (
          <p>No recorded changes.</p>
        ) : (
          <ol>
            {history.data.map((e) => (
              <li key={e.id}>
                {new Date(e.when).toLocaleString()} · {e.title} · {e.detail}
              </li>
            ))}
          </ol>
        )}
      </details>
      {feedback && <Note kind={feedback.ok ? 'ok' : 'error'}>{feedback.text}</Note>}
      {eligible ? (
        <>
          <p>Changes revoke this account’s trusted devices and invalidate active sessions.</p>
          <div className="row formrow">
            {assigned && (
              <>
                <label>
                  Replacement staff role
                  <Select value={role} onChange={(e) => choose(e.target.value)}>
                    <option value="">Choose a role</option>
                    {staff
                      .filter((v) => v !== record.role)
                      .map((v) => (
                        <option key={v}>{v}</option>
                      ))}
                  </Select>
                </label>
                <Button
                  variant="outline"
                  disabled={!role || pending}
                  onClick={() => ask('Replace role')}
                >
                  Replace role
                </Button>
              </>
            )}
            <Button variant="danger" disabled={pending} onClick={() => ask('Deactivate account')}>
              Deactivate account
            </Button>
          </div>
        </>
      ) : (
        <p>
          {record.active
            ? 'You cannot change your own status or role.'
            : 'Reactivation is unavailable.'}
        </p>
      )}
      <Overlay
        title={action || 'Confirm'}
        description={
          'This will revoke devices and end all sessions for ' +
          record.email +
          '. ' +
          (action === 'Replace role'
            ? 'Replace ' + record.role + ' with ' + role + '?'
            : 'Deactivation cannot be undone here.')
        }
        open={!!action}
        onOpenChange={(v) => {
          if (!v && !pending) ask('')
        }}
      >
        <div className="row end">
          <Button variant="outline" disabled={pending} onClick={() => ask('')}>
            Cancel
          </Button>
          <Button variant="danger" disabled={pending} onClick={update}>
            {pending ? 'Checking…' : 'Confirm'}
          </Button>
        </div>
      </Overlay>
    </Panel>
  )
}
function Lookup() {
  const client = useQueryClient()
  const { pathname } = useLocation(),
    navigate = useNavigate()
  const [value, edit] = useState(''),
    [invalid, set] = useState(false)
  const raw = pathname.split('/')[3],
    id = z.uuid().safeParse(raw)
  const result = useQuery({
    queryKey: ['user', raw],
    enabled: id.success,
    queryFn: ({ signal }) => find(raw, signal),
    staleTime: 0,
  })
  if (raw && id.success)
    return result.isPending ? (
      <Busy />
    ) : result.error ? (
      <Panel>
        <Failure error={result.error} retry={result.refetch} />
        <Link to="/admin/users">New lookup</Link>
      </Panel>
    ) : (
      <Manage
        key={raw}
        record={result.data}
        refresh={async () => {
          await client.invalidateQueries({ queryKey: ['portal'] })
          const q = await result.refetch({ throwOnError: true })
          return q.data!
        }}
      />
    )
  return (
    <Panel title="Find an account">
      <form
        className="row formrow"
        onSubmit={(e) => {
          e.preventDefault()
          const id = z.uuid().safeParse(value.trim())
          set(!id.success)
          if (id.success) navigate('/admin/users/' + id.data)
        }}
      >
        <label>
          Account ID
          <Input
            placeholder="Enter the account GUID"
            value={value}
            onChange={(e) => edit(e.target.value)}
            aria-invalid={invalid}
          />
        </label>
        <Button>
          <Search />
          Find account
        </Button>
      </form>
      {(invalid || raw) && <Note kind="error">Enter a valid account GUID.</Note>}
    </Panel>
  )
}
export default function People({ section }: { section: string }) {
  const teacher = useAccount().role === 'Teacher'
  if (teacher)
    return (
      <div className="stack">
        <h1>Student information</h1>
        <Panel title="Assigned students">
          <p>The directory shows students enrolled in your assigned offerings.</p>
          <Link to="/teacher/attendance">View class attendance</Link>
        </Panel>
        <Portal section={section} />
      </div>
    )
  const user = section === 'users',
    student = section === 'students'
  return (
    <div className="stack">
      <h1>{user ? 'User' : student ? 'Student' : 'Teacher'} management</h1>
      {user && !offlineDemo && <Lookup />}
      <Portal section={section} />
      <Guide
        title="Account and record services"
        items={user ? users : student ? students : teachers}
        description="Select a workflow to check its availability and requirements."
      />
    </div>
  )
}
