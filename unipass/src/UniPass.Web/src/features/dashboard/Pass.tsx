import { useState } from 'react'
import { RotateCw } from 'lucide-react'
import { Titanium, reflection } from '@/components/Titanium'
import { Busy, Failure, Overlay, Button } from '@/components/ui'
import { useAccount } from '@/features/authentication/session'
import { useSchedule } from '@/features/academics/reads'
function Card({ action }: { action?: () => void }) {
  const expanded = !action
  const { person } = useSchedule()
  const { email } = useAccount()
  const [back, flip] = useState(false)
  if (person.isLoading) return <Busy />
  if (!person.data)
    return expanded && person.error ? (
      <Failure error={person.error} retry={person.refetch} />
    ) : (
      <p>Student pass unavailable</p>
    )
  return (
    <>
      <button
        className={'pass-stage' + (expanded ? ' enlarged' : '')}
        title={expanded ? 'Flip student pass' : 'Open student pass'}
        {...reflection}
        onClick={() => (action ? action() : flip(!back))}
      >
        <span className="sr-only">{expanded ? 'Flip' : 'Open'}</span>
        <Titanium
          name={person.data.displayName}
          number={person.data.institutionalId}
          email={email}
          expanded={expanded}
          back={back}
        />
      </button>
      {expanded && (
        <Button className="flip" variant="outline" onClick={() => flip(!back)}>
          <RotateCw />
          Flip card
        </Button>
      )}
    </>
  )
}
export function PassDialog({
  open,
  onOpenChange,
}: {
  open: boolean
  onOpenChange: (value: boolean) => void
}) {
  return (
    <Overlay
      title="My pass"
      description="For reference only. Use your university ID for campus access."
      open={open}
      onOpenChange={onOpenChange}
    >
      <Card />
    </Overlay>
  )
}
export function StudentPass({ onOpen }: { onOpen: () => void }) {
  return (
    <div className="pass-slot">
      <Card action={onOpen} />
    </div>
  )
}
