import Portal from '@/features/portal/Portal'
import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { format } from 'date-fns'
import { RefreshCw } from 'lucide-react'
import { z } from 'zod'
import { Guide, type Catalog } from '@/components/Guide'
import { Grid } from '@/components/Grid'
import { Button, Panel, Select, Failure, Busy, Empty } from '@/components/ui'
import { useAccount } from '@/features/authentication/session'
import { request } from '@/services/api/client'
const reports: Catalog = {
  'Aggregate rates': 'A university-wide attendance percentage requires an approved denominator.',
  Confidentiality: 'Export only for authorized use. Store exported records securely.',
}
const inbox = { 'External delivery': 'SMS and external email delivery have not been verified.' }
const admin = {
  'Communication policy':
    'Announcements target one role at a time. Provider configuration stays outside the portal.',
}
const schema = z.object({ recordId: z.uuid(), createdUtc: z.iso.datetime(), status: z.string() })
function Notices() {
  const a = useAccount(),
    [query, set] = useSearchParams(),
    [filter, pick] = useState('')
  const notices = useQuery({
    queryKey: ['notices', a.id],
    queryFn: ({ signal }) => request('/attendance/notices', schema.array(), { signal }),
  })
  const rows = notices.data ?? [],
    active = rows.find((r) => r.recordId === query.get('notice'))
  return (
    <Panel
      title="Attendance notices"
      action={
        <Button
          variant="outline"
          disabled={notices.isFetching}
          onClick={() => void notices.refetch()}
        >
          <RefreshCw />
          Refresh
        </Button>
      }
    >
      <p>
        Each notice shows the current mark for its attendance record. The date is when the notice
        was created. The inbox above tracks read status for new messages.
      </p>
      {notices.isLoading ? (
        <Busy />
      ) : notices.error ? (
        <Failure error={notices.error} retry={notices.refetch} />
      ) : !rows.length ? (
        <Empty>No attendance notices</Empty>
      ) : (
        <>
          <label>
            Filter marks
            <Select
              value={filter}
              onChange={(e) => {
                pick(e.target.value)
                set({})
              }}
            >
              <option value="">All marks</option>
              {Array.from(new Set(rows.map((r) => r.status))).map((s) => (
                <option key={s}>{s}</option>
              ))}
            </Select>
          </label>
          <Grid
            head={['Created', 'Mark', 'Notice']}
            caption="Attendance notices"
            rows={rows
              .filter((r) => !filter || r.status === filter)
              .map((r) => [
                { value: r.createdUtc, content: format(r.createdUtc, 'PPp') },
                r.status,
                {
                  value: r.recordId,
                  content: (
                    <Button variant="outline" onClick={() => set({ notice: r.recordId })}>
                      Details
                    </Button>
                  ),
                },
              ])}
          />
          {active && (
            <div className="stack">
              <div className="between">
                <h3>Notification details</h3>
                <Button variant="outline" onClick={() => set({})}>
                  Close details
                </Button>
              </div>
              <p>
                {active.status} · {format(active.createdUtc, 'PPpp')}
              </p>
              <small>Attendance record {active.recordId}</small>
            </div>
          )}
        </>
      )}
    </Panel>
  )
}
export default function Insights({ section }: { section: string }) {
  const a = useAccount()
  if (section === 'reports')
    return (
      <div className="stack">
        <h1>Reports and analytics</h1>
        <Portal section={section} />
        <Guide
          title="Report catalogue"
          description="Select a record type and apply filters before exporting."
          items={reports}
        />
      </div>
    )
  return (
    <div className="stack">
      <h1>Notifications</h1>
      <Portal section={section} />
      {a.role === 'Student' && <Notices />}
      <Guide
        title="Communication services"
        description="Check which messages and delivery options need additional university services."
        items={a.role === 'Administrator' ? { ...inbox, ...admin } : inbox}
      />
    </div>
  )
}
