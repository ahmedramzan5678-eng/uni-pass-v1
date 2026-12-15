import { useState } from 'react'
import { z } from 'zod'
import { useQuery } from '@tanstack/react-query'
import { request, problem } from '@/services/api/client'
import { Button, Panel, Failure, Input, Note, Busy, Overlay } from '@/components/ui'
const device = z.object({
  id: z.uuid(),
  type: z.enum(['Reader', 'Camera']),
  name: z.string(),
  registeredUtc: z.string(),
  lastSeenUtc: z.string().nullable(),
  revokedUtc: z.string().nullable(),
})
export default function Devices() {
  const [input, edit] = useState(''),
    [id, set] = useState(''),
    [error, fail] = useState(''),
    [confirm, show] = useState(false),
    [busy, lock] = useState(false)
  const {
    data,
    error: issue,
    isLoading,
    refetch,
  } = useQuery({
    queryKey: ['device', id],
    enabled: !!id,
    queryFn: ({ signal }) =>
      request(
        '/admin/devices/' + id,
        device.refine((d) => d.id.toLowerCase() === id.toLowerCase()),
        { signal },
      ),
  })
  async function revoke() {
    if (busy || !data || data.revokedUtc) return
    lock(true)
    fail('')
    try {
      await request('/admin/devices/' + id + '/revoke', z.undefined(), { method: 'POST' })
      const result = await refetch({ throwOnError: true })
      if (!result.data?.revokedUtc)
        fail('Revocation was not confirmed. Check the device before retrying.')
    } catch (e) {
      fail('Unable to confirm revocation. ' + problem(e))
    } finally {
      show(false)
      lock(false)
    }
  }
  return (
    <Panel title="Your registered devices">
      <p>
        Find a device you own. Registration and the last check-in do not establish current hardware
        health.
      </p>
      <form
        className="row formrow"
        onSubmit={(e) => {
          e.preventDefault()
          const result = z.uuid().safeParse(input.trim())
          fail(result.success ? '' : 'Enter a valid device GUID.')
          if (result.success && id === result.data) void refetch()
          else set(result.data ?? '')
        }}
      >
        <label>
          Device ID
          <Input
            value={input}
            onChange={(e) => {
              edit(e.target.value)
              set('')
              fail('')
            }}
          />
        </label>
        <Button disabled={isLoading || busy}>Look up device</Button>
      </form>
      {error && <Note kind="error">{error}</Note>}
      {isLoading ? (
        <Busy />
      ) : issue ? (
        <Failure error={issue} retry={refetch} />
      ) : (
        data && (
          <div className="between">
            <div>
              <h3>
                {data.name} · {data.type}
              </h3>
              <p>
                Last seen ·{' '}
                {data.lastSeenUtc
                  ? new Date(data.lastSeenUtc).toLocaleString()
                  : 'No check-in recorded'}
              </p>
            </div>
            {data.revokedUtc ? (
              <span className="badge">Revoked</span>
            ) : (
              <Overlay
                title="Revoke device?"
                open={confirm}
                onOpenChange={(v) => {
                  if (!busy) show(v)
                }}
                description={
                  'Permanently stop ' + data.name + ' from authenticating. This cannot be reversed.'
                }
                trigger={<Button variant="danger">Revoke device</Button>}
              >
                <div className="row end">
                  <Button variant="outline" disabled={busy} onClick={() => show(false)}>
                    Cancel
                  </Button>
                  <Button variant="danger" disabled={busy} onClick={revoke}>
                    Confirm revocation
                  </Button>
                </div>
              </Overlay>
            )}
          </div>
        )
      )}
    </Panel>
  )
}
