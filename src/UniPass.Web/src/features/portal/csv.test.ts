import { test, expect } from 'vitest'
import { csv } from './csv'
test('CSV quotes text, removes control line breaks and neutralizes spreadsheet formulas', () => {
  const rows = ['=2', '+2', '@X', '-2', '\t=1'].map((title, i) => ({
    id: String(i),
    title,
    detail: 'a,"b"\r\nc',
    status: 'Private',
    when: null,
    until: null,
    completed: null,
    course: null,
    term: null,
  }))
  const text = csv(rows)
  expect(text.split('\r\n')).toHaveLength(7)
  for (const item of rows) expect(text).toContain('"\'' + item.title.replace('\t', ' ') + '"')
  expect(text).toContain('"a,""b""  c"')
})
