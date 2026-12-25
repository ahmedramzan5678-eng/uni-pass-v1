import { offlineDemo } from '@/demo/mode'
import Portal from '@/features/portal/Portal'
import { useQuery } from '@tanstack/react-query'
import { RefreshCw } from 'lucide-react'
import { Guide } from '@/components/Guide'
import { Button, Panel } from '@/components/ui'
import { ApiError, health } from '@/services/api/client'
const audit = {
  'Audit policy':
    'Event retention and archival need an institutional policy. Records here are read-only.',
  'Sensitive changes': 'Secrets and biometric content are excluded.',
}
const policies = {
  'University profile':
    'Official identity, contact information and institutional time zone are unavailable.',
  'Academic configuration':
    'Sessions, terms, programs, degrees and semesters require versioned administration.',
  Departments: 'Manage academic departments in Timetable management.',
  'Roles and permissions':
    'Student, Teacher, Administrator, Security Staff and Librarian are the five supported roles. Policy editing is unavailable.',
  'Account policies':
    'Password and lockout requirements are enforced by the identity service. No policy editor is available.',
  'Session security': 'The server manages session expiry, cookie security and revocation.',
  'Attendance policies':
    'Thresholds, late rules, duplicate handling, windows and review deadlines cannot be configured here.',
  'Timetable policies':
    'Conflict and publication policies require an authorized scheduling service.',
  'Leave policies':
    'Leave types, balances and approval chains require an authorized policy service.',
  'Library policies':
    'Borrowing limits, due dates, reservations and fines require central enforcement.',
  'Visitor policies':
    'Identity verification, pass validity and campus access require security policy support.',
  'Complaint policies':
    'Confidentiality, resolution and appeal deadlines require case management support.',
  'Notification settings':
    'Channel permissions, audience rules and delivery policies are unavailable.',
  'File and upload settings':
    'File limits, content checks and protected storage are server responsibilities.',
  'Integration settings':
    'Integration configuration and secret rotation are not available in the portal.',
  'Data retention': 'Retention periods and disposal actions require governance controls.',
  'Configuration history': 'A versioned change log with redacted settings is unavailable.',
}
function Health() {
  const live = useQuery({
    queryKey: ['live'],
    queryFn: ({ signal }) => health('live', signal),
    staleTime: 0,
  })
  const ready = useQuery({
    queryKey: ['ready'],
    queryFn: ({ signal }) => health('ready', signal),
    staleTime: 0,
  })
  const running = live.isFetching || ready.isFetching
  const result = (q: typeof live | typeof ready) =>
    q.isFetching
      ? 'Checking…'
      : q.error
        ? q.error instanceof ApiError && q.error.status === 502
          ? 'Unknown'
          : 'Unavailable'
        : q.data
          ? 'Healthy'
          : 'Unknown'
  const status = running
    ? 'Checking…'
    : live.isSuccess && ready.isSuccess
      ? 'Healthy'
      : live.isSuccess
        ? 'Degraded'
        : result(live)
  return (
    <Panel
      title="System health"
      action={
        <Button
          variant="outline"
          disabled={running}
          onClick={() => {
            void live.refetch()
            void ready.refetch()
          }}
        >
          <RefreshCw />
          Check again
        </Button>
      }
    >
      <div className="between" role="status">
        <strong>API and database</strong>
        <span className="badge">{status}</span>
      </div>
      <dl className="details">
        {[
          ['API process', result(live)],
          ['Database readiness', result(ready)],
          ['Face verification', 'Unknown'],
          ['Physical readers', 'Unknown'],
        ].map(([k, v]) => (
          <div key={k}>
            <dt>{k}</dt>
            <dd>{v}</dd>
          </div>
        ))}
      </dl>
      <p>
        Readiness checks database connectivity and pending migrations. No device or verifier checks
        are available in this portal.
      </p>
    </Panel>
  )
}
export default function Governance({ section }: { section: string }) {
  const settings = section === 'settings'
  return (
    <div className="stack">
      <h1>{settings ? 'System settings' : 'Audit logs'}</h1>
      {settings ? (
        offlineDemo ? (
          <p>Live service checks are unavailable in the offline demo.</p>
        ) : (
          <Health />
        )
      ) : (
        <Portal section={section} />
      )}
      <Guide
        title={settings ? 'Configuration' : 'Audit services'}
        items={settings ? policies : audit}
        description={
          settings
            ? 'Browse the scope of each policy. Configuration changes are unavailable.'
            : 'Use the audit list above to inspect recorded activity.'
        }
      />
    </div>
  )
}
