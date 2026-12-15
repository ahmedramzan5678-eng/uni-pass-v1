import { test, expect, type Page } from '@playwright/test'
import { fixture, login } from './support'

// Run after zz-campus in the same disposable WebFixture. The first case creates the
// approved, rejected and legacy record states that this cross-role check reads.
test.skip(!fixture, 'Start the isolated WebFixture')
type Notice = {
  id: string
  title: string
  status: string
  relatedArea?: string
  relatedId?: string
}
async function notices(p: Page) {
  const rows: Notice[] = []
  for (let i = 1; ; i++) {
    const r = await p.request.get('/api/portal/list/notifications?page=' + i)
    expect(r.status()).toBe(200)
    const data = await r.json()
    expect(data.page).toBe(i)
    rows.push(...data.rows)
    if (rows.length === data.total) break
    expect(data.rows.length).toBeGreaterThan(0)
  }
  expect(new Set(rows.map((x) => x.id)).size).toEqual(rows.length)
  return rows
}
test('workflow inbox references, owner isolation and pagination after campus transactions', async ({
  browser,
  baseURL,
}) => {
  test.setTimeout(180000)
  let foreign = '',
    privateCase = ''
  const topics = new Set<string>(),
    areas = new Set<string>()
  for (const [account, role] of [
    ['admin', 'admin'],
    ['student', 'student'],
    ['teacher', 'teacher'],
    ['security', 'security'],
    ['activate', 'student'],
  ]) {
    const p = await browser.newPage({ baseURL })
    try {
      await login(p, account, role)
      const rows = await notices(p)
      expect(rows.length).toBeGreaterThan(0)
      if (account === 'student') {
        const complaint = rows.find((x) => x.relatedArea === 'cases')
        expect(complaint).toBeTruthy()
        foreign = complaint!.id
        privateCase = complaint!.relatedId!
      }
      if (account === 'activate') {
        expect(rows.some((x) => x.title === 'Account')).toBe(true)
        for (const [area, id] of [
          ['notifications', foreign],
          ['cases', privateCase],
        ]) {
          expect(id).toBeTruthy()
          const denied = await p.request.get('/api/portal/list/' + area + '?ref=' + id)
          expect(denied.status()).toBe(200)
          expect((await denied.json()).total).toBe(0)
        }
      }
      for (const row of rows) {
        topics.add(row.title)
        const detail = await p.request.get('/api/portal/list/notifications?ref=' + row.id)
        expect(detail.status()).toBe(200)
        expect((await detail.json()).rows).toEqual([row])
        if (!row.relatedArea) continue
        expect(row.relatedId).toBeTruthy()
        const linked = await p.request.get(
          '/api/portal/list/' + row.relatedArea + '?ref=' + encodeURIComponent(row.relatedId!),
        )
        expect(linked.status(), row.relatedArea).toBe(200)
        const item = await linked.json()
        expect(item.total, row.relatedArea).toBe(1)
        const actual: string = item.rows[0].id
        if (row.relatedArea === 'marks' && actual !== row.relatedId) {
          // SQL uniqueidentifier and .NET Guid can use different hexadecimal casing.
          const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
          expect(actual).toMatch(guid)
          expect(row.relatedId).toMatch(guid)
          expect(actual.toLowerCase()).toBe(row.relatedId!.toLowerCase())
          test.info().annotations.push({
            type: 'control',
            description: JSON.stringify(['marks', 'Same GUID with different hexadecimal case']),
          })
        } else expect(actual).toBe(row.relatedId)
        if (!areas.has(row.relatedArea)) {
          await p.goto('/' + role + '/notifications?message=' + row.id)
          await p.getByRole('button', { name: 'Open related record' }).click()
          await expect(p.locator('.inbox-detail [role=status]')).toContainText(item.rows[0].title)
          await p.getByRole('button', { name: 'Hide related record' }).click()
          await p.getByRole('button', { name: 'Close message' }).click()
          await expect(p.locator('.inbox-detail')).toHaveCount(0)
        }
        areas.add(row.relatedArea)
      }
      test.info().annotations.push({
        type: 'control',
        description: JSON.stringify([
          account,
          rows.length +
            ' inbox records checked · ' +
            [...new Set(rows.map((x) => x.title))].join(', '),
        ]),
      })
    } finally {
      await p.close()
    }
  }
  expect([...topics].sort()).toEqual([
    'Academic',
    'Account',
    'Announcement',
    'Attendance',
    'Complaints',
    'Leave',
    'Library',
    'Visitors',
  ])
  for (const key of [
    'sessions',
    'assignments',
    'marks',
    'corrections',
    'leave',
    'loans',
    'visits',
    'cases',
  ])
    expect(areas.has(key), key).toBe(true)
  test.info().annotations.push({
    type: 'control',
    description: JSON.stringify(['Linked records', [...areas].sort().join(', ')]),
  })
  const admin = await browser.newPage({ baseURL }),
    recipient = await browser.newPage({ baseURL })
  try {
    await login(admin, 'admin')
    await login(recipient, 'librarian')
    const token = await admin.request.get('/api/auth/csrf')
    expect(token.ok()).toBe(true)
    const headers = { 'X-CSRF-TOKEN': (await token.json()).requestToken }
    for (let i = 0; i < 21; i++) {
      const r = await admin.request.post('/api/portal/broadcast', {
        headers,
        data: { role: 'Librarian', message: 'Page test ' + i },
      })
      expect(r.status()).toBe(200)
    }
    const rows = await notices(recipient)
    expect(rows.filter((x) => x.title === 'Announcement')).toHaveLength(21)
    await recipient.goto('/librarian/notifications')
    const host = recipient.locator('.portal')
    await host.getByLabel('Search records').fill('Page test')
    await host.getByLabel('Exact status').fill('Unread')
    await host.getByText('Apply filters').click()
    await expect(host).toContainText('21 results')
    await expect(host.locator('.campus-rows li')).toHaveCount(20)
    await host.getByText('Next records').click()
    await expect(host.locator('.campus-rows li')).toHaveCount(1)
    await host.getByText('Earlier page').click()
    await expect(host.locator('.campus-rows li')).toHaveCount(20)
    test.info().annotations.push({
      type: 'control',
      description: JSON.stringify([
        'Librarian',
        '21 announcements · search, unread filter, next and earlier page',
      ]),
    })
  } finally {
    await admin.close()
    await recipient.close()
  }
})
