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
it.each([200, 401])(
  'discards a previous session response (%i) without expiring the next login',
  async (status) => {
    const expired = vi.fn()
    window.addEventListener('unipass-expired', expired)
    try {
      let finish!: (r: Response) => void
      vi.stubGlobal(
        'fetch',
        () =>
          new Promise<Response>((res) => {
            finish = res
          }),
      )
      const pending = request('/auth/me', z.unknown())
      resetProof()
      finish(Response.json({ private: true }, { status }))
      await expect(pending).rejects.toMatchObject({ status: 409 })
      expect(expired).not.toHaveBeenCalled()
    } finally {
      window.removeEventListener('unipass-expired', expired)
    }
  },
)
it('does not discard a parallel read after a validation error', async () => {
  let finish!: (r: Response) => void
  vi.stubGlobal(
    'fetch',
    vi
      .fn()
      .mockImplementationOnce(
        () =>
          new Promise<Response>((res) => {
            finish = res
          }),
      )
      .mockResolvedValueOnce(Response.json({ requestToken: 'test' }))
      .mockResolvedValueOnce(new Response(null, { status: 400 })),
  )
  const pending = request('/auth/me', z.boolean())
  await expect(request('/portal/apply', z.unknown(), { method: 'POST' })).rejects.toMatchObject({
    status: 400,
  })
  finish(Response.json(true))
  await expect(pending).resolves.toBe(true)
})
