import { test, expect } from '@playwright/test'
import { readFile } from 'node:fs/promises'
import { unzipSync, strFromU8 } from 'fflate'
import { PDFDocument } from 'pdf-lib'
import { fixture, login } from './support'
test.skip(!fixture, 'Start with WebFixture on a fresh disposable database')
const headings = 'id title category detail status when until completed term course'.split(' ')
const areas =
  'marks effective sessions students teachers offerings enrollments assignments leave loans books visits cases users audit'.split(
    ' ',
  )
const types = {
  csv: 'text/csv;charset=utf-8',
  pdf: 'application/pdf',
  xlsx: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
}
function note(title: string, outcome: string) {
  test.info().annotations.push({ type: 'control', description: JSON.stringify([title, outcome]) })
}
test('all report options reconcile with authorized rows and status counts', async ({ page }) => {
  test.setTimeout(240000)
  await login(page, 'admin')
  await page.goto('/admin/reports')
  const host = page.locator('.portal')
  const choice = host.getByLabel('Record type')
  await expect(choice).toBeVisible()
  expect(
    await choice
      .locator('option')
      .evaluateAll((xs) => xs.map((x) => (x as HTMLOptionElement).value)),
  ).toEqual(areas)
  await page.evaluate(() => {
    const original = URL.createObjectURL
    URL.createObjectURL = (source) => {
      if (source instanceof Blob) document.documentElement.dataset.mime = source.type
      return original.call(URL, source)
    }
  })
  for (const area of areas) {
    const rows: Record<string, string | null>[] = []
    let total: number
    do {
      const res = await page.request.get(
        '/api/portal/list/' + area + '?page=' + (1 + rows.length / 20),
      )
      expect(res.status()).toBe(200)
      const data = await res.json()
      total = data.total
      expect(data.rows.length > 0 || total === 0).toBe(true)
      rows.push(...data.rows)
    } while (rows.length < total)
    expect(rows.length).toEqual(total)
    expect(new Set(rows.map((x) => x.id)).size).toEqual(total)
    await choice.selectOption(area)
    await expect(host.locator('strong[aria-live=polite]')).toContainText(total + ' result')
    if (total === 0) {
      await expect(host.getByText(/Export filtered/)).toHaveCount(3)
      for (const ext of Object.keys(types))
        await expect(host.getByText('Export filtered ' + ext.toUpperCase())).toBeDisabled()
      note(area, 'Empty. Three downloads disabled')
      continue
    }
    await host.getByText('Show filtered totals').click()
    const counts = new Map<string, number>()
    for (const r of rows) counts.set(r.status!, 1 + (counts.get(r.status!) ?? 0))
    await expect(host.locator('meter')).toHaveCount(counts.size)
    for (const [name, n] of counts) {
      const meter = host.getByRole('meter', { name, exact: true })
      await expect(meter).toHaveAttribute('value', String(n))
      await expect(meter).toHaveAttribute('max', String(total))
    }
    await host.getByText('Hide totals').click()
    const expected = rows.map((r) => headings.map((k) => (r[k] ?? '').replace(/\p{Cc}/gu, ' ')))
    for (const ext of ['csv', 'xlsx', 'pdf'] as const) {
      const pending = page.waitForEvent('download', { timeout: 20000 })
      await host.getByText('Export filtered ' + ext.toUpperCase()).click()
      const file = await pending
      try {
        expect(file.suggestedFilename()).toMatch(
          new RegExp('^UniPass-' + area + '-\\d{4}-\\d\\d-\\d\\d\\.' + ext + '$'),
        )
        await expect(page.locator('html')).toHaveAttribute('data-mime', types[ext])
        const data = await readFile(await file.path())
        if (ext === 'csv') {
          const [header, ...lines] = data.toString().trimEnd().split('\r\n')
          expect(header).toBe(headings.join(','))
          const records = lines.map((line) =>
            [...line.matchAll(/(?:^|,)"((?:""|[^"])*)"/g)].map((x) => x[1].replaceAll('""', '"')),
          )
          expect(records).toEqual(
            expected.map((row) => row.map((v) => (/^[=@+-]/.test(v.trimStart()) ? "'" + v : v))),
          )
        } else if (ext === 'xlsx') {
          const contents = unzipSync(data)
          const sheet = strFromU8(contents['xl/worksheets/sheet1.xml'])
          const cells = await page.evaluate((source) => {
            const xml = new DOMParser().parseFromString(source, 'application/xml')
            if (xml.querySelector('parsererror,f')) throw Error('Invalid spreadsheet')
            return Array.from(xml.querySelectorAll('row'), (row) =>
              Array.from(row.querySelectorAll('c t'), (c) => c.textContent),
            )
          }, sheet)
          expect(cells).toEqual([headings, ...expected])
        } else {
          const doc = await PDFDocument.load(data)
          expect(doc.getPageCount()).toBeGreaterThan(0)
          expect(doc.getTitle()).toMatch(/^UniPass · /)
        }
      } finally {
        await file.delete()
      }
    }
    note(area, total + ' rows · counts, names, MIME, CSV values, XLSX values, PDF metadata')
  }
  await host.getByLabel('Search records').fill('NoMatchesForThisSyntheticAuditRecord')
  await host.getByText('Apply filters').click()
  await expect(host.locator('strong[aria-live=polite]')).toContainText('0 results')
  for (const ext of Object.keys(types))
    await expect(host.getByText('Export filtered ' + ext.toUpperCase())).toBeDisabled()
  note('empty filter', 'All three exports disabled')
})
for (const role of ['admin', 'teacher', 'student', 'security', 'librarian']) {
  test(role + ' dashboard counts agree with scoped lists and access rules', async ({ page }) => {
    await login(page, role)
    const metrics = await page.request.get('/api/portal/metrics')
    const inbox = await page.request.get('/api/portal/list/notifications?status=Unread')
    expect(metrics.status()).toBe(200)
    expect(inbox.status()).toBe(200)
    const count = (await inbox.json()).total
    const expected: Record<string, number> = { 'Unread notifications': count }
    async function list(area: string, status?: string) {
      const res = await page.request.get(
        '/api/portal/list/' + area + (status ? '?status=' + encodeURIComponent(status) : ''),
      )
      expect(res.status(), area).toBe(200)
      const data = await res.json()
      return data.total as number
    }
    if (role === 'admin') {
      expected['Active accounts'] = await list('users', 'Active')
      expected['Active students'] = await list('students', 'Active')
      expected['Leave pending'] = await list('leave', 'Pending')
      expected['Corrections pending'] = await list('corrections', 'Pending')
      expected['Open complaints'] = (await list('cases')) - (await list('cases', 'Resolved'))
    }
    if (role === 'teacher' || role === 'student')
      expected['My leave pending'] = await list('leave', 'Pending')
    if (role === 'teacher')
      expected['My corrections pending'] = await list('corrections', 'Pending')
    if (role === 'student' || role === 'librarian') {
      expected.Overdue = await list('loans', 'Overdue')
      expected['Books on loan'] = (await list('loans', 'On loan')) + expected.Overdue
    }
    if (role === 'librarian') {
      expected['Book titles'] = await list('books')
      expected['Total copies'] = await list('copies')
      expected['Available copies'] = await list('copies', 'Available')
    }
    if (role === 'security') {
      expected['Visits completed'] = await list('visits', 'Exited')
      expected['Visitors inside'] = await list('visits', 'Inside')
      expected['Awaiting entry'] = await list('visits', 'Approved')
    }
    expect(await metrics.json()).toEqual(expected)
    for (const [name, num] of Object.entries(expected)) {
      if (role === 'student' && name === 'Overdue') continue
      const metric = page
        .locator('.metric')
        .filter({ has: page.getByText(name, { exact: true }) })
        .locator('strong')
      await expect(metric).toHaveText(String(num))
    }
    note(
      role + ' metrics',
      Object.keys(expected).length + ' values compared with scoped lists and applicable cards',
    )
    if (role === 'admin') {
      const labels = [
        'Scheduled start dates',
        'Marks recorded',
        'Leave applications submitted',
        'Visits registered',
      ]
      const times: string[][] = []
      for (const area of ['sessions', 'marks', 'leave', 'visits']) {
        const rows: string[] = []
        for (let i = 1; ; i++) {
          const res = await page.request.get('/api/portal/list/' + area + '?page=' + i)
          expect(res.status()).toBe(200)
          const obj = await res.json()
          rows.push(...obj.rows.map((r: { when: string }) => r.when.slice(0, 10)))
          if (rows.length === obj.total) break
          expect(obj.rows.length).toBeGreaterThan(0)
        }
        times.push(rows)
      }
      async function period(label: string, from: string, to: string) {
        const r = await page.request.get('/api/portal/activity/' + from + '/' + to)
        const totals = times.map((ds) => ds.filter((d) => from <= d && d <= to).length)
        expect(await r.json()).toEqual(totals)
        for (const [i, text] of labels.entries())
          await expect(
            page.getByText(text, { exact: true }).locator('..').locator('strong'),
          ).toHaveText(String(totals[i]))
        note(label, 'Four UTC activity counts and visible cards matched the dated rows')
      }
      const day = (d: Date) =>
        [
          d.getFullYear(),
          String(d.getMonth() + 1).padStart(2, '0'),
          String(d.getDate()).padStart(2, '0'),
        ].join('-')
      const today = new Date(),
        prior = new Date(today),
        start = new Date(today)
      prior.setDate(today.getDate() - 6)
      start.setDate(1)
      await period('Today', day(today), day(today))
      await page.getByLabel('Date range').selectOption('Last 7 days')
      await period('Last 7 days', day(prior), day(today))
      await page.getByLabel('Date range').selectOption('This month')
      await period('This month', day(start), day(today))
      await page.getByLabel('Date range').selectOption('Custom')
      await page.locator('input[type=date]').first().fill('2001-01-01')
      await page.locator('input[type=date]').last().fill('2001-01-02')
      await period('Empty date range', '2001-01-01', '2001-01-02')
      expect((await page.request.get('/api/portal/activity/2001-01-02/2001-01-01')).status()).toBe(
        400,
      )
      note('Reversed dates', 'HTTP 400')
    } else
      expect((await page.request.get('/api/portal/activity/2001-01-01/2001-01-02')).status()).toBe(
        403,
      )
    if (role !== 'admin') {
      await page.goto('/' + role + '/dashboard')
      expect((await page.request.get('/api/portal/list/audit')).status()).toBe(403)
    }
    note(
      role,
      'Scoped read count matched. ' +
        (role === 'admin' ? 'Administrator' : 'Direct audit access denied'),
    )
  })
}
