import { afterEach, describe, it, expect, vi } from 'vitest'
import { z } from 'zod'
import { request, resetProof, health, ApiError } from './client'
afterEach(() => {
  vi.unstubAllGlobals()
  resetProof()
})
describe('HTTP transport in isolation', () => {
  it('refuses external or traversing paths before dispatch', async () => {
    for (const path of ['//example.invalid', 'https://example.invalid', '/../ops', '/x#y'])
      await expect(request(path, z.unknown())).rejects.toMatchObject({ status: 400 })
  })
  it('uses same origin and the returned antiforgery proof for unsafe requests', async () => {
    const call = vi
      .fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'unit-only' }))
      .mockResolvedValueOnce(new Response(null, { status: 200 }))
    vi.stubGlobal('fetch', call)
    await request('/auth/logout', z.undefined(), { method: 'POST' })
    expect(call.mock.calls[0][0]).toBe('/api/auth/csrf')
    expect(call.mock.calls[1][1].headers.get('X-CSRF-TOKEN')).toBe('unit-only')
    expect(call.mock.calls[1][1].credentials).toBe('same-origin')
  })
  it.each([400, 401, 403, 404, 409, 422, 429, 500, 503])(
    'normalizes %s without exposing server details',
    async (status) => {
      const fn = vi
        .fn()
        .mockResolvedValue(
          Response.json({ title: 'private stack', errors: { email: ['private'] } }, { status }),
        )
      vi.stubGlobal('fetch', fn)
      const error = await health('live').catch((e) => e)
      expect(error).toBeInstanceOf(ApiError)
      expect(error.status).toBe(status)
      expect(error.message).not.toContain('private')
      expect(fn).toHaveBeenCalledTimes(1)
    },
  )
  it('rejects unexpected response shapes', async () => {
    vi.stubGlobal('fetch', async () => Response.json({}))
    await expect(health('ready')).rejects.toMatchObject({ status: 502 })
  })
  it('does not retry failed writes', async () => {
    const f = vi
      .fn()
      .mockResolvedValueOnce(Response.json({ requestToken: 'unit' }))
      .mockRejectedValue(new TypeError())
    vi.stubGlobal('fetch', f)
    await expect(request('/auth/logout', z.undefined(), { method: 'POST' })).rejects.toMatchObject({
      status: 0,
    })
    expect(f).toHaveBeenCalledTimes(2)
  })
})
