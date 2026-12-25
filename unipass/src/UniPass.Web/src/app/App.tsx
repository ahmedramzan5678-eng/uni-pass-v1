import { offlineDemo } from '@/demo/mode'
import { lazy, Suspense, useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { Navigate, Route, Routes, useNavigate, useLocation } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { Busy, Note, Unavailable, Button } from '@/components/ui'

import { me, Session, endSession, type Account } from '@/features/authentication/session'
import { problem, resetProof } from '@/services/api/client'
import { useTheme } from './Brand'
import { pages, path } from './navigation'
const Explore = lazy(() => import('@/demo/Explore'))
const Shell = lazy(() => import('./Shell').then((m) => ({ default: m.Shell })))
const AccessPage = lazy(() =>
  import('@/features/authentication/Access').then((m) => ({ default: m.AccessPage })),
)
const AccountPage = lazy(() =>
  import('@/features/authentication/Access').then((m) => ({ default: m.AccountPage })),
)
const Dashboard = lazy(() => import('@/features/dashboard/Dashboard'))
const People = lazy(() => import('@/features/people/People'))
const Academic = lazy(() => import('@/features/academics/Academic'))
const CampusServices = lazy(() => import('@/features/campus/CampusServices'))
const Insights = lazy(() => import('@/features/insights/Insights'))
const Governance = lazy(() => import('@/features/governance/Governance'))
function feature(key: string): ReactNode {
  if (['dashboard'].includes(key)) return <Dashboard />
  if (['users', 'students', 'teachers'].includes(key)) return <People key={key} section={key} />
  if (['attendance', 'timetable'].includes(key)) return <Academic key={key} section={key} />
  if (
    [
      'leave',
      'library',
      'books',
      'inventory',
      'borrowing',
      'returns',
      'overdue',
      'visitors',
      'entry',
      'registration',
      'complaints',
    ].includes(key)
  )
    return <CampusServices key={key} section={key} />
  if (['reports', 'notifications'].includes(key)) return <Insights key={key} section={key} />
  if (['settings', 'audit'].includes(key)) return <Governance key={key} section={key} />

  return (
    <section>
      <h1>{key}</h1>
      <Unavailable>This section is unavailable.</Unavailable>
    </section>
  )
}
export default function App() {
  const expiredSession = useRef(false)
  const client = useQueryClient(),
    navigate = useNavigate(),
    location = useLocation(),
    theme = useTheme()
  const [account, set] = useState<Account | null>(),
    current = useRef<Account | null | undefined>(undefined),
    seq = useRef(0)
  const [issue, setIssue] = useState(''),
    [leaving, busy] = useState(false)
  const channel = useRef<BroadcastChannel | null>(null)
  const replace = useCallback(
    (user: Account | null) => {
      seq.current++
      client.clear()
      resetProof()
      current.current = user
      set(user)
      setIssue('')
    },
    [client],
  )
  const refresh = useCallback(async () => {
    const id = ++seq.current
    try {
      const next = await me()
      if (id !== seq.current) return
      const previous = current.current
      if (!next && previous) {
        expiredSession.current = true
        replace(null)
        navigate('/session-expired', { replace: true })
        return
      }
      if (previous?.id !== next?.id || previous?.role !== next?.role || !previous) replace(next)
      else set(next)
      setIssue('')
    } catch (e) {
      if (id === seq.current) {
        setIssue(problem(e))
        set(undefined)
      }
    }
  }, [navigate, replace])
  useEffect(() => {
    const expired = () => {
      if (current.current) {
        expiredSession.current = true
        replace(null)
        navigate('/session-expired', { replace: true })
      }
    }
    const focus = () => {
      if (!document.hidden && current.current) void refresh()
    }
    const switchRole = () => {
      if (!offlineDemo || !current.current) return
      const id = seq.current
      void endSession()
        .then(() => {
          if (id !== seq.current) return
          replace(null)
          navigate('/login', { replace: true })
        })
        .catch((e) => setIssue(problem(e)))
    }
    if (offlineDemo) window.addEventListener('unipass-demo-switch', switchRole)
    const restore = (event: PageTransitionEvent) => {
      if (event.persisted) {
        set(undefined)
        void refresh()
      }
    }
    const bc =
      typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel('unipass-session')
    channel.current = bc
    if (bc)
      bc.onmessage = () => {
        set(undefined)
        void refresh()
      }
    window.addEventListener('unipass-expired', expired)
    window.addEventListener('pageshow', restore)
    document.addEventListener('visibilitychange', focus)
    const timer = setInterval(focus, 60000)
    if (current.current === undefined) void refresh()
    return () => {
      window.removeEventListener('unipass-demo-switch', switchRole)
      clearInterval(timer)
      bc?.close()
      window.removeEventListener('unipass-expired', expired)
      window.removeEventListener('pageshow', restore)
      document.removeEventListener('visibilitychange', focus)
    }
  }, [refresh, navigate, replace])
  function transition(user: Account | null, message?: string) {
    expiredSession.current = false
    replace(user)
    channel.current?.postMessage('changed')
    navigate(user ? path(user.role) : '/login', { replace: true, state: { message } })
  }
  async function logout() {
    if (leaving) return
    busy(true)
    try {
      await endSession()
      transition(null)
    } catch {
      client.clear()
      resetProof()
      set(undefined)
      setIssue('Sign-out could not be confirmed. Check your connection and verify the session.')
    } finally {
      busy(false)
    }
  }
  if (account === undefined || leaving)
    return (
      <main className="mx-auto max-w-lg p-8">
        {issue ? (
          <>
            <Note kind="error">{issue}</Note>
            <Button
              onClick={() => {
                setIssue('')
                void refresh()
              }}
            >
              Check session
            </Button>
          </>
        ) : (
          <Busy />
        )}
      </main>
    )
  if (offlineDemo && !account) return <Explore onSelect={transition} />
  const publicPages = [
    '/activate',
    '/login',
    '/forgot-password',
    '/reset-password',
    '/session-expired',
    '/auth-error',
    '/403',
    '/404',
    '/locked',
  ]
  const publicRoute = publicPages.includes(location.pathname)
  if (offlineDemo && account && ['/403', '/404'].includes(location.pathname))
    return <Navigate to={path(account.role)} replace />
  if (!account || ['/403', '/404'].includes(location.pathname)) {
    return publicRoute ? (
      <AccessPage theme={theme} user={account} onLogin={transition} />
    ) : (
      <Navigate to={expiredSession.current ? '/session-expired' : '/login'} replace />
    )
  }
  if (location.pathname === '/' || publicRoute) return <Navigate to={path(account.role)} replace />
  if (!location.pathname.startsWith(path(account.role, '')))
    return (
      <Navigate
        to={
          /^\/(admin|security|teacher|student|librarian)\//.test(location.pathname)
            ? '/403'
            : '/404'
        }
        replace
      />
    )
  return (
    <Session.Provider value={account}>
      <Shell
        key={account.id}
        role={account.role}
        email={account.email}
        theme={theme}
        logout={logout}
      >
        <Suspense fallback={<Busy />}>
          <Routes>
            {pages(account.role).map(([key]) => (
              <Route
                key={key}
                path={path(account.role, key) + (key === 'users' ? '/:accountId?' : '')}
                element={
                  ['profile', 'activity', 'account'].includes(key) ? (
                    <AccountPage
                      key={key}
                      section={key}
                      theme={theme}
                      changed={() => transition(null, 'Password changed. Please sign in again.')}
                    />
                  ) : (
                    feature(key)
                  )
                }
              />
            ))}
            <Route path="*" element={<Navigate to="/404" replace />} />
          </Routes>
        </Suspense>
      </Shell>
    </Session.Provider>
  )
}
