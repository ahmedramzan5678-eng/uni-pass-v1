import { offlineDemo } from '@/demo/mode'
import { z } from 'zod'
const root = import.meta.env.VITE_API_BASE_URL || '/api'
if (root !== '/api') throw new Error('Use the same-origin /api prefix')
const messages: Record<number, string> = {
  400: 'Check your entries. If the problem continues, reload the page and try again.',
  401: 'Sign in to continue.',
  403: 'Your account does not have access to this information.',
  404: 'No matching record is available.',
  409: 'The record or session has changed. Refresh before trying again.',
  410: 'This request has expired.',
  413: 'The file is too large.',
  415: 'This file format is unsupported.',
  422: 'The service could not validate these details.',
  429: 'Too many requests. Please wait before trying again.',
  503: 'The service is temporarily unavailable.',
  504: 'The service timed out. Check the result before retrying.',
  0: 'Unable to connect. Check your connection and verify any changes before retrying.',
  502: 'The service returned an unexpected response.',
}
export class ApiError extends Error {
  constructor(
    public status: number,
    public fields: string[] = [],
  ) {
    super(messages[status] ?? 'Something went wrong. Please try again later.')
  }
}
export const problem = (e: unknown) =>
  e instanceof ApiError ? e.message : 'Unable to complete this request.'
let generation = 0,
  proof: Promise<string> | undefined
export function resetProof() {
  generation++
  proof = undefined
}
type Options = { method?: 'POST' | 'PUT'; body?: unknown; signal?: AbortSignal; public?: boolean }
async function token() {
  const current = generation
  try {
    proof ??= request('/auth/csrf', z.object({ requestToken: z.string().min(1) }), {
      public: true,
    }).then((v) => v.requestToken)
    const value = await proof
    if (current !== generation) throw new ApiError(409)
    return value
  } catch (e) {
    if (current === generation) proof = undefined
    throw e
  }
}
export async function request<T>(
  path: string,
  schema: z.ZodType<T>,
  opts: Options = {},
): Promise<T> {
  if (!/^\/[a-zA-Z0-9_./-]+(\?[^#]*)?$/.test(path) || path.includes('..') || path.includes('//'))
    throw new ApiError(400)
  opts.signal?.throwIfAborted()
  const started = generation
  if (offlineDemo) {
    const { demoResponse } = await import('@/demo/campus')
    opts.signal?.throwIfAborted()
    if (started !== generation) throw new ApiError(409)
    const data = demoResponse(path, opts.method ?? 'GET', opts.body)
    if (path === '/auth/me' && !data) throw new ApiError(401)
    const sample = schema.safeParse(data)
    if (!sample.success) throw new ApiError(502)
    return sample.data
  }
  const headers = new Headers({ Accept: 'application/json' })
  const method = opts.method ?? 'GET'
  if (method !== 'GET') headers.set('X-CSRF-TOKEN', await token())
  if (started !== generation) throw new ApiError(409)
  opts.signal?.throwIfAborted()
  if (opts.body !== undefined) headers.set('Content-Type', 'application/json')
  const clock = AbortSignal.timeout(15000)
  const signal = opts.signal ? AbortSignal.any([clock, opts.signal]) : clock
  try {
    const response = await fetch(root + path, {
      method,
      headers,
      body: JSON.stringify(opts.body),
      credentials: 'same-origin',
      signal,
      cache: 'no-store',
      redirect: 'error',
      mode: 'same-origin',
    })
    if (started !== generation) throw new ApiError(409)
    if (!response.ok) {
      // A rejected form may need a new proof, but other reads still belong to this session.
      if (response.status === 400 && method !== 'GET') proof = undefined
      if (response.status === 401 && !opts.public) {
        resetProof()
        window.dispatchEvent(new Event('unipass-expired'))
      }
      const payload = await response.json().catch(() => null)
      throw new ApiError(
        response.status,
        Object.keys(payload?.errors ?? {}).filter((k) => /^[a-zA-Z]{1,40}$/.test(k)),
      )
    }
    const raw = await response.text()
    if (started !== generation) throw new ApiError(409)
    const parsed = schema.safeParse(raw ? JSON.parse(raw) : undefined)
    if (!parsed.success) throw new ApiError(502)
    return parsed.data
  } catch (e) {
    if (e instanceof ApiError || opts.signal?.aborted) throw e
    throw new ApiError(clock.aborted ? 504 : e instanceof SyntaxError ? 502 : 0)
  }
}
export const health = (check: 'live' | 'ready', signal?: AbortSignal) =>
  request(
    '/health/' + check,
    z.object({ status: z.literal(check === 'live' ? 'alive' : 'ready') }),
    { signal, public: true },
  )
