import { useEffect, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { CheckCircle2, ScanLine, Radio } from 'lucide-react'
import { Button, Panel } from '@/components/ui'
import { station } from './campus'
import './station.css'
const messages = {
  ready: 'Scan the sample card to begin.',
  suspended: 'Card suspended. A new scan is required after reactivation.',
  retry: 'No match. Attendance has not been recorded. Scan again to retry.',
  expired: 'The 90-second window expired. Scan again.',
  review: 'Five failed comparisons. Teacher review required. No mark was added.',
  waiting: 'Scan accepted. Choose a simulated face result.',
  recorded: 'Present recorded once. Switch to Student and open Notifications to see the result.',
}
export default function StationPanel() {
  const client = useQueryClient()
  const [tick, refresh] = useState(() => Date.now())
  const phase = station.view(tick)
  useEffect(() => {
    if (phase !== 'waiting') return
    const timer = setInterval(() => refresh(Date.now()), 500)
    return () => clearInterval(timer)
  }, [phase])
  function run(action: () => void) {
    action()
    refresh((t) => Math.max(Date.now(), t + 1))
    void client.invalidateQueries()
  }
  const locked = phase === 'recorded' || phase === 'review'
  return (
    <Panel title="RFID attendance simulator">
      <div className="sample-station">
        <p>
          Offline practice only. This exercise uses a fictional card and a simulated face result. No
          camera or reader is used.
        </p>
        <div className="sample-credential">
          <Radio aria-hidden size={32} />
          <div>
            <strong>Areeba Khan</strong>
            <small>DEMO-0001 · CS-204</small>
          </div>
        </div>
        <p role="status">{messages[phase]}</p>
        {phase === 'waiting' && (
          <p>
            <strong>{station.seconds(tick)} seconds left</strong>
          </p>
        )}
        <div className="row">
          {phase === 'waiting' ? (
            <>
              <Button onClick={() => run(() => station.verify(Date.now(), true))}>
                <CheckCircle2 />
                Simulate match
              </Button>
              <Button
                variant="outline"
                onClick={() => run(() => station.verify(Date.now(), false))}
              >
                Simulate mismatch
              </Button>
            </>
          ) : (
            !locked &&
            phase !== 'suspended' && (
              <Button onClick={() => run(() => station.scan(Date.now()))}>
                <ScanLine />
                Scan sample card
              </Button>
            )
          )}
          {!locked && (
            <Button
              variant="outline"
              onClick={() => run(() => station.suspend(phase !== 'suspended'))}
            >
              {phase === 'suspended' ? 'Reactivate sample card' : 'Suspend sample card'}
            </Button>
          )}
        </div>
      </div>
    </Panel>
  )
}
