export const columns = [
  'id',
  'title',
  'category',
  'detail',
  'status',
  'when',
  'until',
  'completed',
  'term',
  'course',
] as const
function cell(value: string | null | undefined) {
  const raw = (value ?? '')
    .split('')
    .map((ch) => (ch.charCodeAt(0) < 32 ? ' ' : ch))
    .join('')
  const safe = /^[\s\uFEFF]*[=+@-]/u.test(raw) ? "'" + raw : raw
  return '"' + safe.replaceAll('"', '""') + '"'
}
export function csv(
  rows: (Record<Exclude<(typeof columns)[number], 'category'>, string | null> & {
    category?: string | null
  })[],
) {
  return (
    [columns.join(','), ...rows.map((x) => columns.map((k) => cell(x[k])).join(','))].join('\r\n') +
    '\r\n'
  )
}
