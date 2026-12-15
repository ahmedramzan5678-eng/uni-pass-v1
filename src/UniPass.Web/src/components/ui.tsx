import { useId, useState, type ComponentProps, type ReactNode } from 'react'
import * as D from '@radix-ui/react-dialog'
import { Slot } from '@radix-ui/react-slot'
import { cva } from 'class-variance-authority'
import {
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  CircleAlert,
  Inbox,
  LockKeyhole,
  RefreshCw,
  X,
} from 'lucide-react'
import { cn } from '@/lib/utils'
import { problem, ApiError } from '@/services/api/client'
const buttons = cva('btn', {
  variants: {
    variant: { primary: 'primary', outline: 'outline-btn', ghost: 'ghost', danger: 'danger' },
  },
  defaultVariants: { variant: 'primary' },
})
export function Button({
  asChild = false,
  variant,
  className,
  ...props
}: ComponentProps<'button'> & {
  variant?: 'primary' | 'outline' | 'ghost' | 'danger'
  asChild?: boolean
}) {
  const C = asChild ? Slot : 'button'
  return <C className={cn(buttons({ variant }), className)} {...props} />
}
export function Input(props: ComponentProps<'input'>) {
  return <input {...props} className={cn('input', props.className)} />
}
export function Select(props: ComponentProps<'select'>) {
  return <select {...props} className={cn('input', props.className)} />
}
export function DateField({ label, ...props }: ComponentProps<'input'> & { label: string }) {
  return (
    <label>
      {label}
      <Input {...props} type="date" />
    </label>
  )
}
export function Panel({
  title,
  children,
  action,
  className,
}: {
  title?: string
  children: ReactNode
  action?: ReactNode
  className?: string
}) {
  return (
    <section className={cn('panel', className)}>
      {title && (
        <div className="between">
          <h2>{title}</h2>
          {action}
        </div>
      )}
      {children}
    </section>
  )
}
export function Note({
  children,
  kind = 'info',
}: {
  children: ReactNode
  kind?: 'info' | 'error' | 'ok'
}) {
  const Icon = kind === 'ok' ? CheckCircle2 : CircleAlert
  return (
    <div className={'note ' + kind} role={kind === 'error' ? 'alert' : 'status'}>
      <Icon size={18} aria-hidden />
      <div>{children}</div>
    </div>
  )
}
export function Empty({ children }: { children: ReactNode }) {
  return (
    <div className="empty">
      <Inbox aria-hidden />
      {children}
    </div>
  )
}
export function Unavailable({
  children,
  title = 'Service unavailable',
}: {
  children: ReactNode
  title?: string
}) {
  return (
    <div className="blocked">
      <LockKeyhole aria-hidden size={18} />
      <div>
        <strong>{title}</strong>
        <p>{children}</p>
      </div>
    </div>
  )
}
export function Busy() {
  return (
    <div className="skeleton" role="status">
      <span className="sr-only">Loading</span>
    </div>
  )
}
export function Failure({ error, retry }: { error: unknown; retry?: () => void }) {
  return (
    <Note kind="error">
      {problem(error)}{' '}
      {retry && (!(error instanceof ApiError) || ![400, 401, 403, 404].includes(error.status)) && (
        <Button type="button" variant="outline" onClick={retry}>
          <RefreshCw size={15} />
          Retry
        </Button>
      )}
    </Note>
  )
}
export function Overlay({
  title,
  open,
  onOpenChange,
  children,
  drawer = false,
  trigger,
  description,
}: {
  title: string
  open: boolean
  onOpenChange: (v: boolean) => void
  children: ReactNode
  drawer?: boolean
  trigger?: ReactNode
  description: string
}) {
  return (
    <D.Root open={open} onOpenChange={onOpenChange}>
      {trigger && <D.Trigger asChild>{trigger}</D.Trigger>}
      <D.Portal>
        <D.Overlay className="veil" />
        <D.Content className={drawer ? 'drawer' : 'modal'}>
          <div className="between">
            <D.Title>{title}</D.Title>
            <D.Close asChild>
              <Button variant="ghost" aria-label="Close">
                <X />
              </Button>
            </D.Close>
          </div>
          <D.Description>{description}</D.Description>
          {children}
        </D.Content>
      </D.Portal>
    </D.Root>
  )
}
export function Tabs({ items }: { items: Record<string, ReactNode> }) {
  const names = Object.keys(items),
    [chosen, set] = useState(names[0]),
    id = useId()
  const active = names.includes(chosen) ? chosen : names[0]
  return (
    <div>
      <div className="tabs" role="tablist" aria-label="Sections">
        {names.map((n, i) => (
          <button
            key={n}
            role="tab"
            id={id + i}
            aria-selected={active === n}
            aria-controls={id + 'panel'}
            tabIndex={n === active ? 0 : -1}
            onClick={() => set(n)}
            onKeyDown={(e) => {
              const index = (
                {
                  ArrowRight: (i + 1) % names.length,
                  ArrowLeft: (i + names.length - 1) % names.length,
                  Home: 0,
                  End: names.length - 1,
                } as Record<string, number>
              )[e.key]
              if (index !== undefined) {
                e.preventDefault()
                set(names[index])
                document.getElementById(id + index)?.focus()
              }
            }}
          >
            {n}
          </button>
        ))}
      </div>
      <div
        id={id + 'panel'}
        role="tabpanel"
        tabIndex={0}
        aria-labelledby={id + names.indexOf(active)}
      >
        {items[active]}
      </div>
    </div>
  )
}
export function Pager({
  page,
  total,
  move,
}: {
  page: number
  total: number
  move: (p: number) => void
}) {
  return (
    <nav aria-label="Pages" className="row">
      <Button
        variant="outline"
        disabled={page <= 1}
        onClick={() => move(page - 1)}
        aria-label="Previous page"
      >
        <ChevronLeft />
      </Button>
      Page {page} of {total}
      <Button
        variant="outline"
        disabled={page >= total}
        onClick={() => move(page + 1)}
        aria-label="Next page"
      >
        <ChevronRight />
      </Button>
    </nav>
  )
}
