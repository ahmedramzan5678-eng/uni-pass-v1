import { offlineDemo } from '@/demo/mode'
import { useState, type ComponentProps } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import {
  ArrowRight,
  Eye,
  EyeOff,
  Mail,
  ShieldCheck,
  KeyRound,
  LockKeyhole,
  Check,
  Minus,
} from 'lucide-react'
import { path } from '@/app/navigation'
import { Brand, type Theme } from '@/app/Brand'
import { Input, Button, Note, Panel, Busy, Failure, Tabs } from '@/components/ui'
import { ApiError, problem, request, resetProof } from '@/services/api/client'
import { endSession, profile, recover, signIn, status, useAccount, type Account } from './session'
import { Moon, Sun } from 'lucide-react'
import { Horizon } from '@/components/Horizon'
import { Titanium, reflection } from '@/components/Titanium'
import { Campus } from './Campus'
import { ArrowDown, ArrowUp, CalendarDays, BookOpen, CalendarCheck } from 'lucide-react'
import './access.css'
function reveal(id: string) {
  const target = document.getElementById(id)
  if (!target) return
  target.focus({ preventScroll: true })
  target.scrollIntoView({
    block: id === 'campus' ? 'start' : 'center',
    behavior: window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
      ? 'instant'
      : 'smooth',
  })
}
const email = z.string().trim().max(254).email('Enter a valid university email address.')
const pwd = z.string().min(1, 'Password.').max(128)
const login = z.object({ email, password: pwd })
const rules: [string, (s: string) => boolean][] = [
  ['12 to 128 characters', (s) => s.length >= 12 && s.length <= 128],
  ['Uppercase and lowercase letters', (s) => /[A-Z]/.test(s) && /[a-z]/.test(s)],
  ['A number and a symbol', (s) => /[0-9]/.test(s) && /[^a-zA-Z0-9]/.test(s)],
  ['Five different characters', (s) => new Set(s).size >= 5],
]
function Field({
  label,
  error,
  secret,
  mail,
  ...props
}: ComponentProps<'input'> & { label: string; secret?: boolean; error?: string; mail?: boolean }) {
  const [show, toggle] = useState(false),
    Icon = mail ? Mail : secret ? LockKeyhole : KeyRound
  return (
    <div className="field">
      <label htmlFor={props.name}>{label}</label>
      <div className="control">
        <Icon size={18} aria-hidden />
        <Input
          {...props}
          type={secret ? (show ? 'text' : 'password') : props.type}
          id={props.name}
          aria-invalid={!!error}
          aria-describedby={error ? props.name + '-error' : undefined}
        />
        {secret && (
          <Button
            variant="ghost"
            type="button"
            aria-label={(show ? 'Hide ' : 'Show ') + label.toLowerCase()}
            onClick={() => toggle(!show)}
          >
            {show ? <EyeOff /> : <Eye />}
          </Button>
        )}
      </div>
      {error && (
        <small className="invalid" id={props.name + '-error'}>
          {error}
        </small>
      )}
    </div>
  )
}
function SignIn({ onLogin }: { onLogin: (a: Account) => void }) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm({ resolver: zodResolver(login) })
  const [error, set] = useState('')
  return (
    <form
      className="form"
      noValidate
      onSubmit={handleSubmit(async (values) => {
        if (isSubmitting) return
        set('')
        try {
          onLogin(await signIn(values))
        } catch (e) {
          set(
            e instanceof ApiError && e.status === 401
              ? 'Sign-in failed. Check your details or try again after 15 minutes if access is temporarily locked.'
              : problem(e),
          )
        }
      })}
    >
      <Field
        mail
        label="Email address"
        type="email"
        placeholder="University email"
        autoComplete="username"
        {...register('email')}
        error={errors.email?.message}
      />
      <Field
        label="Password"
        secret
        placeholder="Password"
        autoComplete="current-password"
        {...register('password')}
        error={errors.password?.message}
      />
      <div className="forgot">
        <Link to="/activate">Activate account</Link> ·{' '}
        <Link to="/forgot-password">Forgot password?</Link>
      </div>
      {error && <Note kind="error">{error}</Note>}
      <Button type="submit" disabled={isSubmitting}>
        {isSubmitting ? 'Signing in…' : 'Sign in'}
        <ArrowRight size={18} aria-hidden />
      </Button>
    </form>
  )
}
function Reset({
  change = false,
  activate = false,
  changed,
}: {
  activate?: boolean
  change?: boolean
  changed: () => void
}) {
  const schema = z
    .object({
      email: change ? z.string() : email,
      token: change ? z.string() : z.string().min(1, 'Enter the single-use code.').max(2048),
      currentPassword: change ? pwd : z.string(),
      password: pwd.refine(
        (v) => rules.every(([, test]) => test(v)),
        'Meet all password requirements.',
      ),
      confirm: pwd,
    })
    .refine((v) => v.confirm === v.password, {
      path: ['confirm'],
      message: 'Passwords must match.',
    })
    .refine((v) => !change || v.currentPassword !== v.password, {
      path: ['password'],
      message: 'Choose a different password.',
    })
  const {
    register,
    watch,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { email: '', token: '', currentPassword: '' },
  })
  const [error, set] = useState(''),
    value = watch('password', ''),
    score = rules.filter(([, test]) => test(value)).length
  return (
    <form
      className="form"
      noValidate
      onSubmit={handleSubmit(async (v) => {
        if (isSubmitting) return
        set('')
        try {
          if (change)
            await endSession({ currentPassword: v.currentPassword, newPassword: v.password })
          else if (activate) {
            await request('/portal/activate', z.undefined(), {
              method: 'POST',
              body: { email: v.email, token: v.token, password: v.password },
              public: true,
            })
            resetProof()
          } else await recover({ email: v.email, token: v.token, password: v.password })
          changed()
        } catch (e) {
          set(
            e instanceof ApiError && e.status === 400
              ? change
                ? 'Check your current password and the new password requirements.'
                : activate
                  ? 'Activation failed. Check your invitation, email and password.'
                  : 'Unable to reset. Check your details or request a fresh code from university support.'
              : problem(e),
          )
        }
      })}
    >
      {change ? (
        <Field
          secret
          label="Current password"
          autoComplete="current-password"
          {...register('currentPassword')}
          error={errors.currentPassword?.message}
        />
      ) : (
        <>
          <Field
            mail
            label="Email address"
            type="email"
            autoComplete="username"
            {...register('email')}
            error={errors.email?.message}
          />
          <Field
            label={activate ? 'Invitation code' : 'Recovery code'}
            type="password"
            autoComplete="one-time-code"
            {...register('token')}
            error={errors.token?.message}
          />
        </>
      )}
      <Field
        secret
        label="New password"
        autoComplete="new-password"
        {...register('password')}
        error={errors.password?.message}
      />
      <div className="rules">
        <strong aria-live="polite">
          Password strength · {score === 4 ? 'Meets requirements' : score >= 2 ? 'Fair' : 'Weak'}
        </strong>
        <progress max={4} value={score} aria-label="Password requirements met" />
        {rules.map(([name, test]) => {
          const Icon = test(value) ? Check : Minus
          return (
            <small key={name}>
              <Icon size={14} aria-label={test(value) ? 'Met' : 'Missing'} />
              {name}
            </small>
          )
        })}
      </div>
      <Field
        secret
        label="Confirm password"
        autoComplete="new-password"
        {...register('confirm')}
        error={errors.confirm?.message}
      />
      {error && <Note kind="error">{error}</Note>}
      <Button disabled={isSubmitting}>
        {isSubmitting
          ? 'Checking…'
          : change
            ? 'Change password'
            : activate
              ? 'Activate account'
              : 'Reset password'}
      </Button>
    </form>
  )
}
const copy: Record<string, [string, string]> = {
  '/activate': [
    'Activate account',
    'Enter your invited address and private single-use code. Choose a password only you know.',
  ],
  '/login': ['Welcome back', 'Sign in to your university account to continue.'],
  '/forgot-password': [
    'Forgot password?',
    'Contact university support with your registered email address. After verifying your identity, an operator can give you a single-use recovery code.',
  ],
  '/reset-password': [
    'Reset password',
    'Enter your registered email and the code issued by university support. Codes expire after 15 minutes.',
  ],
  '/locked': [
    'Access temporarily locked',
    'Wait 15 minutes before trying again or contact university support.',
  ],
  '/session-expired': ['Your session expired', 'For your security, please sign in again.'],
  '/403': ['Access denied', 'Your account does not have access to this page.'],
  '/404': ['Page not found', 'Check the address or return to your account.'],
  '/auth-error': ['Sign-in unavailable', 'Please check your connection and try again.'],
}
export function AccessPage({
  theme,
  user,
  onLogin,
}: {
  theme: Theme
  user: Account | null
  onLogin: (a: Account) => void
}) {
  const { pathname: p, state } = useLocation(),
    navigate = useNavigate(),
    [title, description] = copy[p]
  return (
    <main className="access" id="access">
      <div className="access-view">
        <Horizon />
        <header className="between access-top">
          <Brand />
          <Button
            variant="ghost"
            aria-label={theme.dark ? 'Use light theme' : 'Use dark theme'}
            onClick={theme.toggle}
          >
            {theme.dark ? <Sun /> : <Moon />}
          </Button>
        </header>
        <div className="identity">
          <div className="slogan">
            Your campus.
            <br />
            <span>One pass.</span>
          </div>
          <div className="pass-stage display-pass" aria-hidden {...reflection}>
            <Titanium />
          </div>
        </div>
        <div className="sign-area">
          <section className="sign-box" key={p}>
            <h1>{title}</h1>
            <p>{description}</p>
            {p === '/login' && (
              <>
                {typeof state?.message === 'string' && <Note kind="ok">{state.message}</Note>}
                <SignIn onLogin={onLogin} />
              </>
            )}
            {p === '/forgot-password' && (
              <Button asChild>
                <Link to="/reset-password">
                  I have a recovery code <ArrowRight />
                </Link>
              </Button>
            )}
            {p === '/activate' && (
              <Reset
                activate
                changed={() =>
                  navigate('/login', {
                    replace: true,
                    state: { message: 'Account activated. Sign in with your new password.' },
                  })
                }
              />
            )}
            {p === '/reset-password' && (
              <Reset
                changed={() =>
                  navigate('/login', {
                    replace: true,
                    state: { message: 'Password reset. Sign in with your new password.' },
                  })
                }
              />
            )}
            {p !== '/login' && (
              <Link to={user ? path(user.role) : '/login'}>
                {user ? 'Back to dashboard' : 'Back to sign in'}
              </Link>
            )}
            <div className="secure">
              <ShieldCheck size={17} aria-hidden />
              Secure university access
            </div>
          </section>
        </div>
        {p === '/login' && (
          <a
            href="#campus"
            className="explore"
            onClick={(e) => {
              e.preventDefault()
              reveal('campus')
            }}
          >
            <ArrowDown size={16} /> Explore campus services
          </a>
        )}
      </div>
      {p === '/login' && (
        <section className="campus-guide" tabIndex={-1} id="campus">
          <Campus />
          <div>
            <h2>Campus services</h2>
            <p>Use your university account to see the services available to you.</p>
            <details open>
              <summary>
                <CalendarDays />
                Timetable
              </summary>
              <p>See today’s classes and check start times for the rest of your week.</p>
            </details>
            <details>
              <summary>
                <CalendarCheck />
                Attendance
              </summary>
              <p>Review your attendance by course and follow the status of leave applications.</p>
            </details>
            <details>
              <summary>
                <BookOpen />
                Library
              </summary>
              <p>Find books and check when your loans are due.</p>
            </details>
            <a
              href="#access"
              onClick={(e) => {
                e.preventDefault()
                reveal('email')
              }}
            >
              Back to sign in <ArrowUp size={16} />
            </a>
          </div>
        </section>
      )}
    </main>
  )
}
const eventNames = {
  AccountCreated: 'Account created',
  LoginSucceeded: 'Signed in',
  LoginFailed: 'Unsuccessful sign-in',
  Logout: 'Signed out',
  PasswordChanged: 'Password changed',
  PasswordRecovered: 'Password reset',
  RecoveryIssued: 'Recovery code issued',
}
const historySchema = z
  .array(
    z.object({
      event: z.enum(Object.keys(eventNames) as (keyof typeof eventNames)[]),
      atUtc: z.iso.datetime(),
    }),
  )
  .max(20)
export function AccountPage({
  section,
  theme,
  changed,
}: {
  section: string
  theme: Theme
  changed: () => void
}) {
  const a = useAccount()
  const info = useQuery({
    queryKey: ['profile', a.id],
    queryFn: ({ signal }) => profile(a, signal),
    enabled: !!(a.studentId || a.teacherId),
  })
  const details = useQuery({
    queryKey: ['status', a.id],
    queryFn: ({ signal }) => status(signal),
    enabled: section === 'activity',
  })
  const history = useQuery({
    queryKey: ['my-activity', a.id],
    queryFn: ({ signal }) => request('/auth/activity', historySchema, { signal }),
    enabled: section === 'activity',
  })
  if (section === 'activity')
    return (
      <div className="stack">
        <h1>Account activity</h1>
        <Panel title="Account history">
          {details.isPending ? (
            <Busy />
          ) : details.error ? (
            <Failure error={details.error} retry={details.refetch} />
          ) : (
            <>
              <p>Created · {new Date(details.data.createdUtc).toLocaleString()}</p>
              <p>
                Last sign-in ·{' '}
                {details.data.lastLoginUtc
                  ? new Date(details.data.lastLoginUtc).toLocaleString()
                  : 'Unavailable'}
              </p>
            </>
          )}
        </Panel>
        <Panel title="Recent account events">
          <small>
            {offlineDemo
              ? 'Sample events for this role'
              : 'Your latest 20 account events, newest first'}
          </small>
          {history.isPending ? (
            <Busy />
          ) : history.error ? (
            <Failure error={history.error} retry={history.refetch} />
          ) : history.data.length === 0 ? (
            <p>No recent events.</p>
          ) : (
            <ul className="campus-rows">
              {history.data.map((item, i) => (
                <li key={item.atUtc + i}>
                  <strong>{eventNames[item.event]}</strong>
                  <p>
                    <time dateTime={item.atUtc}>{new Date(item.atUtc).toLocaleString()}</time>
                  </p>
                </li>
              ))}
            </ul>
          )}
          <p>
            If you see activity you do not recognize, change your password and contact university
            support.
          </p>
        </Panel>
        <Link to={path(a.role, 'account')}>Back to settings</Link>
      </div>
    )
  return (
    <div className="stack">
      <h1>{section === 'account' ? 'Account settings' : 'My profile'}</h1>
      <Panel>
        <Tabs
          items={{
            Profile: (
              <div className="stack">
                {info.isLoading ? (
                  <Busy />
                ) : info.error ? (
                  <Failure error={info.error} retry={info.refetch} />
                ) : (
                  info.data && (
                    <h2>
                      {info.data.displayName} · {info.data.institutionalId}
                    </h2>
                  )
                )}
                <div>
                  <strong>{a.role}</strong>
                  <p>{a.email}</p>
                </div>
                <p>University identity and contact details are read-only.</p>
                <Link to={path(a.role, 'activity')}>Account activity</Link>
              </div>
            ),
            'Account security': (
              <div className="stack">
                {offlineDemo ? (
                  <p>Passwords are disabled in the offline demo.</p>
                ) : (
                  <>
                    <p>Changing your password signs you out of all sessions.</p>
                    <Reset change changed={changed} />
                  </>
                )}
              </div>
            ),
            Preferences: (
              <Button variant="outline" onClick={theme.toggle}>
                Use {theme.dark ? 'light' : 'dark'} theme
              </Button>
            ),
          }}
        />
      </Panel>
    </div>
  )
}
