import { useState, type ReactNode } from 'react'
import {
  useReactTable,
  getCoreRowModel,
  getSortedRowModel,
  flexRender,
  type SortingState,
} from '@tanstack/react-table'
import { ArrowDown, ArrowUp, ArrowUpDown } from 'lucide-react'
import { Empty } from './ui'
export type Cell = string | number | { value: string | number; content: ReactNode }
export function Grid({ caption, head, rows }: { caption: string; head: string[]; rows: Cell[][] }) {
  const [sorting, onSortingChange] = useState<SortingState>([])
  const columns = head.map((label, i) => ({
    id: String(i),
    header: label,
    accessorFn: (r: Cell[]) => (typeof r[i] === 'object' ? r[i].value : r[i]),
  }))
  const table = useReactTable({
    columns,
    data: rows,
    state: { sorting },
    onSortingChange,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
  })
  if (!rows.length) return <Empty>No matching records</Empty>
  return (
    <div className="scroll" role="region" aria-label={caption} tabIndex={0}>
      <table>
        <caption className="sr-only">{caption}</caption>
        <thead>
          {table.getHeaderGroups().map((group) => (
            <tr key={group.id}>
              {group.headers.map((h) => {
                const dir = h.column.getIsSorted()
                const I = dir === 'desc' ? ArrowDown : dir === 'asc' ? ArrowUp : ArrowUpDown
                return (
                  <th
                    key={h.id}
                    scope="col"
                    aria-sort={dir === 'asc' ? 'ascending' : dir === 'desc' ? 'descending' : 'none'}
                  >
                    <button onClick={h.column.getToggleSortingHandler()}>
                      {flexRender(h.column.columnDef.header, h.getContext())}
                      <I size={14} />
                    </button>
                  </th>
                )
              })}
            </tr>
          ))}
        </thead>
        <tbody>
          {table.getRowModel().rows.map((row) => (
            <tr key={row.id}>
              {row.original.map((c, i) => (
                <td key={i}>{typeof c === 'object' ? c.content : c}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
