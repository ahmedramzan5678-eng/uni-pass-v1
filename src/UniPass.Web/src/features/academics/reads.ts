import { useQuery } from '@tanstack/react-query'
import { z } from 'zod'
import { id, profile, useAccount } from '@/features/authentication/session'
import { request } from '@/services/api/client'
export const offering = z.object({
  id,
  courseCode: z.string(),
  sectionCode: z.string(),
  termCode: z.string(),
})
const session = z.object({
  id,
  offeringId: id,
  startUtc: z.iso.datetime(),
  endUtc: z.iso.datetime(),
  cancelled: z.boolean(),
  opensUtc: z.iso.datetime(),
  closesUtc: z.iso.datetime(),
  active: z.boolean(),
})
export const mark = z.object({
  id: z.uuid(),
  sessionId: id,
  studentId: id,
  recordedUtc: z.iso.datetime(),
  status: z.string(),
  mode: z.string(),
})
export type Course = z.infer<typeof offering>
export type Lesson = z.infer<typeof session>
export type Mark = z.infer<typeof mark>
export function useSchedule() {
  const a = useAccount()
  const enabled = !!(a.teacherId || a.studentId)
  const person = useQuery({
    queryKey: ['profile', a.id],
    queryFn: ({ signal }) => profile(a, signal),
    enabled,
  })
  const courses = useQuery({
    queryKey: ['courses', a.id],
    enabled,
    queryFn: ({ signal }) =>
      request(
        a.studentId
          ? '/students/' + a.studentId + '/enrollments'
          : '/teachers/' + a.teacherId + '/assignments',
        offering.array(),
        { signal },
      ),
  })
  const schedule = useQuery({
    queryKey: ['schedule', a.id, courses.data?.map((x) => x.id)],
    enabled: enabled && !!courses.data,
    queryFn: async ({ signal }) => {
      if (a.studentId)
        return request('/students/' + a.studentId + '/timetable', session.array(), { signal })
      const list = courses.data ?? [],
        result: Lesson[] = []
      for (let offset = 0; offset < list.length; offset += 4) {
        const rows = await Promise.all(
          list
            .slice(offset, offset + 4)
            .map((c) =>
              request('/teaching/offerings/' + c.id + '/sessions', session.array(), { signal }),
            ),
        )
        result.push(...rows.flat())
      }
      return result.sort((a, b) => a.startUtc.localeCompare(b.startUtc))
    },
  })
  return { person, courses, schedule }
}
export function useMarks() {
  const a = useAccount()
  return useQuery({
    queryKey: ['mine', a.id],
    enabled: a.role === 'Student',
    queryFn: ({ signal }) => request('/attendance/mine', mark.array(), { signal }),
  })
}
export const classNameFor = (id: number, list?: Course[]) => {
  const c = list?.find((c) => c.id === id)
  return c ? c.courseCode + ' · ' + c.sectionCode : 'Offering ' + id
}
export const lessonDetail = (key: number, signal: AbortSignal) =>
  request(
    '/teaching/sessions/' + key,
    session.refine((row) => row.id === key),
    { signal },
  )
export const roster = (key: number, signal: AbortSignal) =>
  request('/attendance/sessions/' + key, mark.array(), { signal })
