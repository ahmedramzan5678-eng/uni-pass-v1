import { it, expect, vi } from 'vitest'
import { render, screen, within, fireEvent } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import StudentHome from './StudentHome'
import { Session, type Account } from '@/features/authentication/session'
import type { Mark } from '@/features/academics/reads'

vi.mock('@/services/api/client', () => ({ request: async () => ({ rows: [] }) }))
vi.mock('@/features/academics/reads', () => ({
  useSchedule: () => ({
    person: { data: { displayName: 'Demo Student', institutionalId: 'CS-001' } },
  }),
}))
const student: Account = {
  id: '7e8839c9-40cc-4021-bdb8-631165533bbb',
  studentId: 1,
  teacherId: null,
  active: true,
  email: 'student@example.edu',
  role: 'Student',
}
function dashboard(statuses: string[]) {
  const marks: Mark[] = statuses.map((status, i) => ({
    status,
    mode: 'Demo',
    id: String(i),
    sessionId: i + 1,
    studentId: 1,
    recordedUtc: new Date().toISOString(),
  }))
  render(
    <MemoryRouter>
      <QueryClientProvider client={new QueryClient()}>
        <Session.Provider value={student}>
          <StudentHome name="Demo Student" today={[]} marks={marks} />
        </Session.Provider>
      </QueryClientProvider>
    </MemoryRouter>,
  )
}
it('opens the profile pass, flips it and closes it', async () => {
  dashboard([])
  await screen.findByText('No notices yet')
  expect(screen.getByText('No marks recorded')).toBeVisible()
  fireEvent.click(screen.getByTitle('Open student pass'))
  const view = within(screen.getByRole('dialog'))
  expect(view.getByText('Demo Student')).toBeVisible()
  fireEvent.click(view.getByText('Flip card'))
  expect(view.getByText(student.email).parentElement).toHaveAttribute('aria-hidden', 'false')
  fireEvent.click(view.getByRole('button', { name: 'Close' }))
  expect(screen.queryByRole('dialog')).toBeNull()
})
it('shows recorded statuses separately without claiming an official rate', async () => {
  dashboard(['Present', 'Present', 'Late', 'PendingReview', 'OnLeave'])
  await screen.findByText('No notices yet')
  expect(screen.getByText('2 present of 5 recorded')).toBeVisible()
  expect(screen.getByText('1 late · 1 pending review · 1 on leave')).toBeVisible()
  expect(screen.queryByText(/%|absent/)).toBeNull()
})
it('keeps the pass read-only and the schedule reachable on a quiet day', async () => {
  dashboard([])
  await screen.findByText('No notices yet')
  expect(screen.getByText('No classes scheduled today')).toBeVisible()
  expect(screen.getByRole('link', { name: 'View timetable' })).toHaveAttribute(
    'href',
    '/student/timetable',
  )
  expect(screen.queryByText(student.email)).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'View my pass' }))
  const view = within(screen.getByRole('dialog'))
  expect(view.getByText(/For reference only/)).toBeVisible()
  expect(view.getByText(student.email).parentElement).toHaveAttribute('aria-hidden', 'true')
})
