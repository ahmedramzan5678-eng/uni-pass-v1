import Portal from '@/features/portal/Portal'
import { useState } from 'react'
import { differenceInCalendarDays, parseISO } from 'date-fns'
import { pages } from '@/app/navigation'
import { useAccount } from '@/features/authentication/session'
import { Guide } from '@/components/Guide'
import { Button, DateField, Panel, Select, Note } from '@/components/ui'
function Planner({ student }: { student: boolean }) {
  const [from, start] = useState(''),
    [to, end] = useState(''),
    [kind, pick] = useState('')
  const kinds = student
    ? ['Medical', 'Personal', 'Family emergency', 'University activity', 'Other']
    : ['Annual', 'Sick', 'Casual', 'Emergency', 'Unpaid', 'Other']
  const days = from && to ? differenceInCalendarDays(parseISO(to), parseISO(from)) + 1 : null
  return (
    <Panel title="Plan your dates">
      <p>
        Check calendar days on this device. Nothing is saved or submitted. Eligibility and
        chargeable days require university review.
      </p>
      <div className="row formrow">
        <label>
          Leave type
          <Select value={kind} onChange={(e) => pick(e.target.value)}>
            <option value="">Select a category</option>
            {kinds.map((k) => (
              <option key={k}>{k}</option>
            ))}
          </Select>
        </label>
        <DateField label="Start date" value={from} onChange={(e) => start(e.target.value)} />
        <DateField label="End date" value={to} onChange={(e) => end(e.target.value)} />
        <Button
          variant="outline"
          onClick={() => {
            pick('')
            start('')
            end('')
          }}
          disabled={!from && !to && !kind}
        >
          Clear dates and type
        </Button>
      </div>
      {days !== null &&
        (days < 1 ? (
          <Note kind="error">End date must be on or after the start date.</Note>
        ) : (
          <Note>
            {kind ? kind + ' · ' : ''}
            {days} calendar {days === 1 ? 'day' : 'days'}, including both dates.
          </Note>
        ))}
    </Panel>
  )
}
export default function CampusServices({ section }: { section: string }) {
  const role = useAccount().role,
    title = pages(role).find(([k]) => k === section)?.[1]
  const options: Record<string, string> =
    section === 'leave'
      ? {
          'Leave decisions':
            'Administrators review student and teacher applications. No balance or payroll is calculated.',
        }
      : section === 'complaints'
        ? {
            Confidentiality:
              'Only the submitting student and Administrator may access a complaint. Do not include passwords or identity documents.',
          }
        : ['visitors', 'entry', 'registration'].includes(section)
          ? {
              'Visitor privacy':
                'Record only the visit details. Entry logging does not operate a gate or replace identity checks.',
            }
          : {
              'Circulation rules':
                'Due dates are set at issue. Fines, holds and renewals require separate university rules.',
            }
  return (
    <div className="stack">
      <h1>{title}</h1>
      <Portal section={section} />
      {section === 'leave' && <Planner student={role === 'Student'} />}
      <Guide
        title="Service guidance"
        items={options}
        description="Review the scope of this service."
      />
    </div>
  )
}
