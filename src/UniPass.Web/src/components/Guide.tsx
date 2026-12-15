import { type ReactNode, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { ChevronRight, Search } from 'lucide-react'
import { Panel, Empty, Input, Unavailable } from '@/components/ui'
import './guide.css'
export type Catalog = Record<string, string>
export function Guide({
  title,
  items,
  description,
  children,
}: {
  title: string
  items: Catalog
  description: string
  children?: ReactNode
}) {
  const [q, set] = useSearchParams(),
    [filter, find] = useState('')
  const names = Object.keys(items),
    selected = q.get('topic') || ''
  const shown = names.filter((n) => n.toLowerCase().includes(filter.trim().toLowerCase()))
  const active = shown.includes(selected) ? selected : shown[0]
  return (
    <Panel title={title} className="guide">
      <p>{description}</p>
      {children}
      <div className="guide-layout">
        <div>
          {names.length >= 2 && (
            <div className="control">
              <Search size={16} />
              <Input
                aria-label="Find a workflow"
                placeholder="Find a workflow"
                type="search"
                value={filter}
                onChange={(e) => find(e.target.value)}
              />
            </div>
          )}
          <nav aria-label={title + ' workflows'}>
            {shown.map((n) => (
              <button
                type="button"
                key={n}
                aria-current={active === n ? 'page' : undefined}
                onClick={() => {
                  const next = new URLSearchParams(q)
                  next.set('topic', n)
                  set(next)
                }}
              >
                {n}
                <ChevronRight size={15} />
              </button>
            ))}
          </nav>
        </div>
        {active ? (
          <section className="guide-detail" aria-live="polite">
            <h3>{active}</h3>
            <Unavailable title="Service scope">{items[active]}</Unavailable>
          </section>
        ) : (
          <Empty>No matching workflows</Empty>
        )}
      </div>
    </Panel>
  )
}
