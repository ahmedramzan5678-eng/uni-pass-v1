import { useEffect, useState, type ReactNode } from 'react'
import { Link, NavLink, useLocation } from 'react-router-dom'
import {
  Bell,
  ChevronDown,
  ChevronRight,
  LogOut,
  Menu,
  Moon,
  PanelLeft,
  Search,
  Settings,
  Sun,
  UserRound,
} from 'lucide-react'
import * as M from '@radix-ui/react-dropdown-menu'
import { Button, Empty, Input, Overlay } from '@/components/ui'
import { groups, pages, path, type Role } from './navigation'
import { House, CalendarDays, IdCard, LayoutGrid, Mail } from 'lucide-react'
import { PassDialog } from '@/features/dashboard/Pass'
import { Brand, type Theme } from './Brand'
export function Shell({
  role,
  email,
  theme,
  logout,
  children,
}: {
  role: Role
  email: string
  theme: Theme
  logout: () => void
  children: ReactNode
}) {
  const loc = useLocation(),
    [compact, setCompact] = useState(false),
    [mobile, setMobile] = useState(false),
    [search, setSearch] = useState(false),
    [text, setText] = useState(''),
    [fold, setFold] = useState<string[]>([])
  const entries = pages(role),
    current = entries.find(([key]) => loc.pathname.split('/')[2] === key)
  const title = current?.[1] ?? 'Page not found'
  const results = entries.filter(([, label]) =>
    label.toLowerCase().includes(text.trim().toLowerCase()),
  )
  useEffect(() => {
    setFold((f) =>
      f.filter((name) => !groups(role)[name]?.some(([key]) => key === loc.pathname.split('/')[2])),
    )
    document.title = title + ' · UniPass'
    document.getElementById('content')?.focus({ preventScroll: true })
    window.scrollTo(0, 0)
  }, [loc.pathname, title, role])
  const nav = (
    <nav aria-label="Main navigation">
      {Object.entries(groups(role)).map(([group, items]) => {
        const expanded = !fold.includes(group)
        return (
          <section key={group}>
            {group !== 'Overview' && (
              <button
                className="nav-heading"
                aria-expanded={expanded}
                onClick={() =>
                  setFold((a) => (a.includes(group) ? a.filter((x) => x !== group) : [...a, group]))
                }
              >
                {group}
                {expanded ? <ChevronDown /> : <ChevronRight />}
              </button>
            )}
            {(expanded || (compact && !mobile)) &&
              items.map(([key, label, Icon]) => (
                <NavLink
                  key={key}
                  onClick={() => setMobile(false)}
                  to={path(role, key)}
                  title={label}
                  aria-label={label}
                >
                  <Icon aria-hidden />
                  <span>{label}</span>
                </NavLink>
              ))}
          </section>
        )
      })}
    </nav>
  )
  const student = role === 'Student'
  const [pass, setPass] = useState(false)
  const initials = email.slice(0, 2).toUpperCase()
  const ThemeIcon = theme.dark ? Sun : Moon
  return (
    <div className={'shell ' + (student ? 'student ' : '') + (compact ? 'compact' : '')}>
      <a className="skip" href="#content">
        Skip to content
      </a>
      {!student && (
        <aside className="sidebar">
          <Brand />
          {nav}
          <span className="role">{role}</span>
        </aside>
      )}
      <div className="workspace">
        <header className="top">
          {student && (
            <div className="student-brand">
              <Brand />
            </div>
          )}
          {student && (
            <nav className="sidebar strip" aria-label="Student navigation">
              {Object.values(groups(role))
                .flat()
                .map(([key, label, Icon]) => (
                  <NavLink key={key} to={path(role, key)} title={label} aria-label={label}>
                    {compact ? key === 'notifications' ? <Mail /> : <Icon /> : label}
                  </NavLink>
                ))}
            </nav>
          )}
          <Button
            className="desktop"
            variant="ghost"
            aria-label={compact ? 'Expand navigation' : 'Collapse navigation'}
            onClick={() => setCompact(!compact)}
          >
            <PanelLeft />
          </Button>
          <Overlay
            drawer
            title="UET Lahore"
            description={role + ' navigation'}
            open={mobile}
            onOpenChange={setMobile}
            trigger={
              <Button className="mobile" variant="ghost" aria-label="Open navigation">
                <Menu />
              </Button>
            }
          >
            <div className="mobile-nav">{nav}</div>
          </Overlay>
          {!student && (
            <div className="mobile wordmark">
              <Brand />
            </div>
          )}
          <Overlay
            title="Find a page"
            description="Search the pages available to your role."
            open={search}
            onOpenChange={(s) => {
              setSearch(s)
              setText('')
            }}
            trigger={
              <Button variant="outline" className="search" aria-label="Find a page">
                <Search />
                <span>Find a page</span>
              </Button>
            }
          >
            <Input
              placeholder="Search pages"
              aria-label="Search pages"
              value={text}
              onChange={(e) => setText(e.target.value)}
            />
            <div className="results">
              {results.map(([k, n, I]) => (
                <Link
                  onClick={() => {
                    setSearch(false)
                    setText('')
                  }}
                  key={k}
                  to={path(role, k)}
                >
                  <I />
                  {n}
                </Link>
              ))}
              {!results.length && <Empty>No pages found</Empty>}
            </div>
          </Overlay>
          <div className="tools">
            <Button
              variant="ghost"
              aria-label={theme.dark ? 'Use light theme' : 'Use dark theme'}
              onClick={theme.toggle}
            >
              <ThemeIcon />
            </Button>
            <Button asChild variant="ghost">
              <Link aria-label="Open notifications" to={path(role, 'notifications')}>
                <Bell />
              </Link>
            </Button>
            <M.Root>
              <M.Trigger
                className="avatar-btn"
                aria-label={'Profile menu · ' + initials + ' ' + email + ' ' + role}
              >
                <span className="avatar">{initials}</span>{' '}
                <span className="user-name">
                  {email} <small>{role}</small>
                </span>
                <ChevronDown size={16} />
              </M.Trigger>
              <M.Portal>
                <M.Content align="end" className="popup" sideOffset={12}>
                  <M.Label>
                    {email}
                    <small>{role}</small>
                  </M.Label>
                  <M.Item asChild>
                    <Link to={path(role, 'profile')}>
                      <UserRound />
                      My profile
                    </Link>
                  </M.Item>
                  <M.Item asChild>
                    <Link to={path(role, 'account')}>
                      <Settings />
                      Account settings
                    </Link>
                  </M.Item>
                  <M.Item onSelect={theme.toggle}>
                    <ThemeIcon />
                    {theme.dark ? 'Light' : 'Dark'} theme
                  </M.Item>
                  <M.Item onSelect={logout}>
                    <LogOut />
                    Sign out
                  </M.Item>
                </M.Content>
              </M.Portal>
            </M.Root>
          </div>
        </header>
        <main id="content" tabIndex={-1}>
          <nav className="crumb" aria-label="Breadcrumb">
            {current?.[0] !== 'dashboard' && (
              <>
                <Link to={path(role)}>Dashboard</Link>
                <ChevronRight size={14} />
              </>
            )}
            <span>{title}</span>
          </nav>
          {children}
        </main>
        {student && (
          <>
            <nav aria-label="Quick access" className="dock">
              <NavLink to={path(role)}>
                <House />
                Home
              </NavLink>
              <NavLink to={path(role, 'timetable')}>
                <CalendarDays />
                Schedule
              </NavLink>
              <button onClick={() => setPass(true)}>
                <IdCard />
                My Pass
              </button>
              <button onClick={() => setMobile(true)}>
                <LayoutGrid />
                Services
              </button>
            </nav>
            {pass && <PassDialog open={pass} onOpenChange={setPass} />}
          </>
        )}
      </div>
    </div>
  )
}
