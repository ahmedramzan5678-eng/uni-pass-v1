import { createContext, useContext } from 'react'
import { z } from 'zod'
import { roles } from '@/app/navigation'
import { ApiError, request, resetProof } from '@/services/api/client'
export const id = z.number().int().positive()
export const accountSchema = z
  .object({
    id: z.uuid(),
    email: z.email(),
    role: z.enum(roles),
    active: z.boolean(),
    studentId: id.nullable(),
    teacherId: id.nullable(),
  })
  .refine(
    (a) =>
      (a.role === 'Student') === (a.studentId !== null) &&
      (a.role === 'Teacher') === (a.teacherId !== null),
  )
export type Account = z.infer<typeof accountSchema>
export const Session = createContext<Account | null>(null)
export function useAccount() {
  const a = useContext(Session)
  if (!a) throw Error('Missing session')
  return a
}
export async function me(signal?: AbortSignal) {
  try {
    const user = await request('/auth/me', accountSchema, { signal, public: true })
    if (!user.active) throw new ApiError(401)
    return user
  } catch (e) {
    if (e instanceof ApiError && e.status === 401) return null
    throw e
  }
}
export async function signIn(body: { email: string; password: string }) {
  const account = await request('/auth/login', accountSchema, {
    method: 'POST',
    body,
    public: true,
  })
  resetProof()
  const confirmed = await me()
  if (!confirmed || confirmed.id !== account.id || confirmed.role !== account.role)
    throw new ApiError(409)
  return confirmed
}
export async function endSession(change?: { currentPassword: string; newPassword: string }) {
  await request(change ? '/auth/password' : '/auth/logout', z.undefined(), {
    method: 'POST',
    body: change,
  })
  resetProof()
  if (await me()) throw new ApiError(409)
}
export const status = (signal: AbortSignal) =>
  request(
    '/auth/status',
    z.object({ active: z.boolean(), createdUtc: z.string(), lastLoginUtc: z.string().nullable() }),
    { signal },
  )
export const profile = (account: Account, signal: AbortSignal) =>
  request(
    account.studentId ? '/students/' + account.studentId : '/teachers/' + account.teacherId,
    z
      .object({ id, institutionalId: z.string(), displayName: z.string() })
      .refine((p) => p.id === (account.studentId ?? account.teacherId)),
    { signal },
  )
export async function recover(body: { email: string; token: string; password: string }) {
  await request('/auth/recover', z.undefined(), { body, method: 'POST', public: true })
  resetProof()
}
