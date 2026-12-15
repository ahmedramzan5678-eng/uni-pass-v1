import { BarChart, Bar, XAxis, YAxis, ResponsiveContainer } from 'recharts'
import type { Lesson, Course, Mark } from '@/features/academics/reads'
export default function Breakdown({
  courses,
  lessons,
  marks,
}: {
  courses: Course[]
  lessons: Lesson[]
  marks: Mark[]
}) {
  const keys = new Map(lessons.map((x) => [x.id, x.offeringId]))
  const data = courses.map((c) => ({
    name: c.courseCode + ' ' + c.sectionCode,
    marks: marks.filter((x) => keys.get(x.sessionId) === c.id).length,
  }))
  return (
    <div>
      <div aria-hidden="true" style={{ height: 148 }}>
        <ResponsiveContainer width="100%" height="100%">
          <BarChart data={data} accessibilityLayer={false}>
            <XAxis dataKey="name" tick={{ fill: 'var(--sub)', fontSize: 11 }} />
            <YAxis allowDecimals={false} width={28} tick={{ fill: 'var(--sub)' }} />
            <Bar
              dataKey="marks"
              fill="var(--link)"
              maxBarSize={42}
              radius={[5, 5, 0, 0]}
              isAnimationActive={false}
            />
          </BarChart>
        </ResponsiveContainer>
      </div>
      {data.map((row) => (
        <small key={row.name}>
          {row.name} · {row.marks} recorded
        </small>
      ))}
      <small>
        Recorded marks only, including demo records. Attendance rates require verified totals.
      </small>
    </div>
  )
}
