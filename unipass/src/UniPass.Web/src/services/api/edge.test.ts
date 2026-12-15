import { it, vi, expect, afterEach } from 'vitest'
import { z } from 'zod'
import { request, resetProof } from './client'
afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
  resetProof()
})
it('propagates cancellation without fabricating a success', async () => {
  const abort = new AbortController()
  abort.abort()
  vi.stubGlobal('fetch', async (_: string, o: RequestInit) => {
    o.signal!.throwIfAborted()
  })
  await expect(request('/auth/me', z.unknown(), { signal: abort.signal })).rejects.toHaveProperty(
    'name',
    'AbortError',
  )
})
it('maps an expired deadline to timeout feedback', async () => {
  vi.spyOn(AbortSignal, 'timeout').mockReturnValue(AbortSignal.abort())
  vi.stubGlobal('fetch', async () => {
    throw new TypeError()
  })
  await expect(request('/auth/me', z.unknown())).rejects.toMatchObject({ status: 504 })
})
it('keeps field names, discards untrusted validation text and does not replay a rejected write', async () => {
  const f = vi
    .fn()
    .mockResolvedValueOnce(Response.json({ requestToken: 'unit' }))
    .mockResolvedValueOnce(Response.json({ errors: { Email: ['private'] } }, { status: 400 }))
  vi.stubGlobal('fetch', f)
  await expect(
    request('/auth/login', z.unknown(), { method: 'POST', public: true }),
  ).rejects.toMatchObject({ status: 400, fields: ['Email'] })
  expect(f).toHaveBeenCalledTimes(2)
})
