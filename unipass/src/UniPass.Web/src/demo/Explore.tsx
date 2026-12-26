import { ArrowUpRight, BookOpen, GraduationCap, Library, ShieldCheck, Users } from 'lucide-react'
import type { Account } from '@/features/authentication/session'
import { Brand } from '@/app/Brand'
import { choose, tapMode } from './campus'
import './explore.css'
const journeys = [
  ['Student', GraduationCap, 'Pass, timetable, leave and attendance'],
  ['Teacher', BookOpen, 'Class rosters and schedules'],
  ['Administrator', Users, 'Approvals, reports and announcements'],
  ['Librarian', Library, 'Books, copies, loans and returns'],
  ['Security Staff', ShieldCheck, 'Visitor registration and entry'],
] as const
export default function Explore({ onSelect }: { onSelect: (a: Account) => void }) {
  return (
    <main className="explore">
      <Brand />
      <div className="explore-intro">
        <span>OFFLINE DEMO</span>
        <h1>Explore campus</h1>
        <p>
          {tapMode
            ? tapMode + ' + face check · CS-204 marked Present. Open Student, then Notifications.'
            : 'Pick a role. Try sending a leave request as a student, then switch to Administrator to review it.'}
        </p>
      </div>
      <div className="journeys">
        {journeys.map(([role, Icon, description]) => (
          <button type="button" key={role} onClick={() => onSelect(choose(role))}>
            <Icon aria-hidden />
            <span>
              <strong>{role}</strong>
              <small>{description}</small>
            </span>
            <ArrowUpRight aria-hidden />
          </button>
        ))}
      </div>
      <p>
        Use fictional details only. Changes stay in memory and reset when you exit the demo or
        reload the app.
      </p>
    </main>
  )
}
