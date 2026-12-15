import { test, expect, type Page } from '@playwright/test'
import { login, fixture } from './support'
import { readFile } from 'node:fs/promises'
import AxeBuilder from '@axe-core/playwright'
test.skip(!fixture, 'Isolated local database only')
async function open(p: Page, slug: string) {
  const restored = p.waitForResponse(
    (r) => r.url().endsWith('/api/auth/me') && r.request().method() === 'GET',
  )
  await p.goto('/' + slug)
  expect((await restored).status()).toBe(200)
  await expect(p.locator('.portal')).toBeVisible()
  await expect(p.locator('.portal')).toContainText('result')
}
async function perform(p: Page, title: string, fields: Record<string, string>, alternate?: string) {
  const host = p.locator('.portal')
  if ((await host.getByLabel('Campus action').inputValue()) !== title)
    await host.getByLabel('Campus action').selectOption({ label: title })
  const form = host.locator('form').first()
  await expect(form).toHaveAttribute('aria-label', title)
  for (const [field, value] of Object.entries(fields)) {
    const item = form.locator('[name="' + field + '"]')
    if ((await item.evaluate((e) => e.tagName)) === 'SELECT')
      await item.selectOption({ label: value })
    else if ((await item.getAttribute('type')) === 'checkbox') await item.check()
    else await item.fill(value)
  }
  const sent = p.waitForResponse(
    (r) => ['POST', 'PUT'].includes(r.request().method()) && r.url().includes('/api/'),
  )
  await form.getByRole('button', { name: title, exact: true }).click()
  const result = await sent
  expect(result.status(), title).toBe(200)
  await expect(host.locator('.receipt')).toContainText(alternate ?? 'Saved')
  await expect(host.getByRole('button', { name: 'Reload records' })).toBeEnabled()
  test.info().annotations.push({
    type: 'control',
    description: JSON.stringify([
      new URL(p.url()).pathname,
      title,
      'Submit',
      Object.keys(fields).join(', ') + ' · HTTP 200',
    ]),
  })
  return String((await result.json().catch(() => null))?.id ?? '')
}
async function table(p: Page, area: string, text: string) {
  const records = p.locator('.portal')
  await expect(records).toBeVisible()
  const selector = records.getByLabel('Record type')
  if (await selector.count()) await selector.selectOption(area)
  await expect(records.locator('.campus-rows')).toContainText(text)
}
test('real campus services, role handoffs, filtered export and responsive forms', async ({
  browser,
  baseURL,
}) => {
  test.setTimeout(480000)
  const opened: Page[] = []
  async function account(who: string) {
    const p = await (
      await browser.newContext({ baseURL, viewport: { width: 1280, height: 820 } })
    ).newPage()
    opened.push(p)
    await login(p, who)
    return p
  }
  // Keep only the role sessions needed for each handoff open.
  try {
    const activated = await browser.newPage({ baseURL })
    await activated.goto('/login')
    await activated.getByRole('link', { name: 'Activate account' }).click()
    await activated.locator('#email').fill('activate@example.invalid')
    await activated.locator('#token').fill(process.env.FIXTURE_ACTIVATION!)
    for (const id of ['password', 'confirm'])
      await activated.locator('#' + id).fill(process.env.FIXTURE_PASS!)
    await activated.getByRole('button', { name: 'Activate account' }).click()
    await expect(activated).toHaveURL(/\/login$/)
    await login(activated, 'activate', 'student')
    await activated.close()
    const admin = await account('admin')
    const student = await account('student')
    const teacher = await account('teacher')
    await open(student, 'student/leave')
    const dates = { start: '2031-01-20', end: '2031-01-21', reason: 'Synthetic leave' }
    const leave = await perform(student, 'Apply for leave', { ...dates, kind: 'Personal' })
    await table(student, 'leave', 'Pending')
    await open(teacher, 'teacher/leave')
    const other = await perform(teacher, 'Apply for leave', { ...dates, kind: 'Annual' })
    await open(admin, 'admin/leave')
    const accepted = { status: 'Approved', decision: 'Checked in fixture' }
    await perform(admin, 'Review leave', { id: leave, ...accepted })
    await perform(admin, 'Review leave', { id: other, ...accepted, status: 'Rejected' })
    await student.reload()
    await table(student, 'leave', 'Approved')
    await teacher.reload()
    await table(teacher, 'leave', 'Rejected')
    const library = await account('librarian')
    await open(library, 'librarian/books')
    const bookId = await perform(library, 'Add title', {
      title: '=2+3',
      author: 'Synthetic author',
    })
    await open(library, 'librarian/inventory')
    const barcode = 'DEMO-LAB-1'
    await perform(library, 'Add copy', { bookId, barcode })
    await table(library, 'copies', 'Available')
    await open(library, 'librarian/borrowing')
    const loan = await perform(library, 'Issue loan', {
      barcode,
      institutionalId: 'DEMO-S01',
      due: '2031-01-01T09:00',
    })
    await open(student, 'student/library')
    await table(student, 'loans', 'On loan')
    await open(library, 'librarian/returns')
    await perform(library, 'Return copy', { id: loan })
    await table(library, 'loans', 'Returned')
    await library.context().close()
    const security = await account('security')
    await open(security, 'security/registration')
    const visit = await perform(security, 'Register visitor', {
      visitor: 'Synthetic visitor',
      host: 'Library',
      purpose: 'Research',
      until: '2031-01-01T12:00',
    })
    await open(admin, 'admin/visitors')
    await perform(admin, 'Review visit', { id: visit, ...accepted })
    await open(security, 'security/entry')
    await perform(security, 'Record entry', { id: visit })
    await table(security, 'visits', 'Inside')
    await perform(security, 'Record exit', { id: visit })
    await table(security, 'visits', 'Exited')
    await security.context().close()
    await open(student, 'student/complaints')
    const issue = await perform(student, 'Submit complaint', {
      category: 'Academic',
      subject: 'Synthetic case',
      details: '<b>Literal text only</b>',
    })
    await open(admin, 'admin/complaints')
    await table(admin, 'cases', '<b>Literal text only</b>')
    await perform(admin, 'Respond to complaint', {
      id: issue,
      message: 'Received',
      resolve: 'Responded',
    })
    await perform(admin, 'Respond to complaint', {
      id: issue,
      message: 'Completed',
      resolve: 'Resolved',
    })
    await student.reload()
    await table(student, 'replies', 'Completed')
    await open(admin, 'admin/notifications')
    await perform(admin, 'Send announcement', { role: 'Student', message: 'Fixture announcement' })
    await open(student, 'student/notifications')
    await table(student, 'notifications', 'Fixture announcement')
    await student
      .locator('.campus-rows li')
      .filter({ hasText: 'Fixture announcement' })
      .getByRole('button', { name: 'Use reference' })
      .click()
    await perform(student, 'Mark as read', {})
    await expect(
      student.locator('.campus-rows li').filter({ hasText: 'Fixture announcement' }),
    ).toContainText('Status · Read')
    const complaint = student
      .locator('.campus-rows li')
      .filter({ hasText: /Complaint #.*Resolved/ })
      .first()
    await complaint.getByText('View message').click()
    await student.getByRole('button', { name: 'Open related record' }).click()
    await expect(student.getByRole('region', { name: 'Message details' })).toContainText(
      'Synthetic case',
    )
    await student.getByText('Close message').click()
    await open(admin, 'admin/complaints')
    await admin.getByLabel('Filter by category').selectOption('Academic')
    await admin.getByText('Apply filters').click()
    await table(admin, 'cases', 'Category · Academic')
    await open(admin, 'admin/reports')
    await table(admin, 'books', 'Synthetic author')
    const area = admin.locator('.portal')
    await area.getByLabel('Search records').fill('Synthetic author')
    await area.getByLabel('Exact status').fill('Available')
    await area.getByText('Apply filters').click()
    await expect(area).toContainText('1 result ·')
    // Observe the real download Blob without changing its creation or content.
    await admin.evaluate(() => {
      const original = URL.createObjectURL
      URL.createObjectURL = (source) => {
        if (source instanceof Blob) document.documentElement.dataset.exportType = source.type
        return original.call(URL, source)
      }
    })
    const download = admin.waitForEvent('download')
    await area.getByText('Export filtered CSV').click()
    const file = await download
    expect(file.suggestedFilename()).toMatch(/^UniPass-books-.*\.csv$/)
    await expect(admin.locator('html')).toHaveAttribute(
      'data-export-type',
      'text/csv;charset=utf-8',
    )
    const csv = await readFile(await file.path(), 'utf8')
    expect(csv.trim().split('\r\n')).toHaveLength(2)
    expect(csv).toContain("'=2+3")
    await area.getByText('Show filtered totals').click()
    await expect(area).toContainText('Available · 1 of 1')
    for (const [format, mime, magic] of [
      ['pdf', 'application/pdf', '%PDF'],
      ['xlsx', 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', 'PK'],
    ]) {
      const ready = admin.waitForEvent('download')
      await area.getByText('Export filtered ' + format.toUpperCase()).click()
      const output = await ready
      expect(output.suggestedFilename().endsWith('.' + format)).toBeTruthy()
      expect((await readFile(await output.path())).subarray(0, magic.length).toString()).toBe(magic)
      await expect(admin.locator('html')).toHaveAttribute('data-export-type', mime)
    }
    await area.getByText('Clear filters').click()
    await open(admin, 'admin/audit')
    await area.getByText('Next records').click()
    await expect(area).toContainText('Page 2')
    await area.getByText('Earlier page').click()
    await area.getByLabel('Sort records').selectOption('old')
    await area.getByLabel('From day (UTC)').fill('2020-01-01')
    await area.getByLabel('Through day (UTC)').fill('2031-01-01')
    await area.getByText('Apply filters').click()
    await expect(area).toContainText('Page 1')
    await open(admin, 'admin/users')
    const invited = await perform(
      admin,
      'Create invitation',
      { email: 'invite@example.invalid', role: 'Librarian' },
      'queued',
    )
    await table(admin, 'invitations', 'Pending')
    await perform(admin, 'Manage invitation', { id: invited, operation: 'Resend' }, 'queued')
    await perform(admin, 'Manage invitation', { id: invited, operation: 'Revoke' })
    await table(admin, 'invitations', 'Revoked')
    await area.getByText('Clear form').click()
    await area.getByLabel('Close action').click()
    await area.getByRole('button', { name: 'Reload records' }).click()
    await open(teacher, 'teacher/attendance')
    const ref = (await teacher.locator('.campus-rows li strong small').first().innerText())
      .split('·')
      .pop()!
      .trim()
    await perform(
      teacher,
      'Request correction',
      { id: ref, status: 'Late', reason: 'Teacher review' },
      'submitted',
    )
    await open(admin, 'admin/attendance')
    await table(admin, 'corrections', 'Pending')
    await admin.locator('.campus-rows li').first().getByText('Use reference').click()
    await perform(admin, 'Review correction', accepted)
    await table(admin, 'corrections', 'Approved')
    await perform(admin, 'Assign demo card', { code: 'DEMO-WEB2', studentId: '2' }, 'Demo card')
    await perform(admin, 'Change demo card', { id: '2', status: 'Suspended' }, 'Suspended')
    await perform(teacher, 'Verify manually', {
      sessionId: '1',
      studentId: '2',
      verification: 'Unavailable',
      personallyVerified: 'true',
      reason: 'Test supervised exception',
    })
    await table(teacher, 'marks', 'Teacher verified')
    await open(admin, 'admin/timetable')
    const departmentId = await perform(admin, 'Add department', { name: 'Technology' })
    const unitId = await perform(admin, 'Add program', { name: 'Engineering', departmentId })
    const roomId = await perform(admin, 'Add room', { name: 'North lab' })
    await perform(admin, 'Add term', { code: 'LAB', start: '2031-01-01', end: '2031-06-01' })
    await perform(admin, 'Add course', { code: 'ENG', name: 'Engineering' })
    const offeringId = await perform(admin, 'Add offering', {
      code: 'ENG',
      term: 'LAB',
      section: 'A',
    })
    await open(admin, 'admin/students')
    const personId = await perform(admin, 'Register student', { name: 'Sample person', unitId })
    await perform(admin, 'Update student', {
      id: personId,
      name: 'Updated student',
      unitId,
      active: 'Active',
    })
    await perform(admin, 'Enroll student', { personId, offeringId })
    await table(admin, 'enrollments', 'Updated student')
    await open(admin, 'admin/teachers')
    const member = await perform(admin, 'Register teacher', {
      name: 'Sample faculty',
      unitId: departmentId,
      designation: 'Professor',
    })
    await perform(admin, 'Update teacher', {
      id: member,
      name: 'Updated faculty',
      unitId: departmentId,
      active: 'Active',
    })
    await perform(admin, 'Assign teacher', { personId: '1', offeringId })
    await open(admin, 'admin/timetable')
    const plan = {
      roomId,
      offeringId,
      teacherId: '1',
      start: '2031-02-01T12:00',
      end: '2031-02-01T13:00',
    }
    const session = await perform(admin, 'Schedule class', plan)
    await perform(admin, 'Reschedule class', { ...plan, id: session, end: '2031-02-01T14:00' })
    await area.getByLabel('Filter by course').fill('ENG')
    await area.getByLabel('Filter by term').fill('LAB')
    await area.getByText('Apply filters').click()
    await table(admin, 'sessions', 'North lab')
    await area.getByText('Open class calendar').click()
    await area.getByLabel('Calendar month (UTC)').fill('2031-02')
    await area.getByRole('button', { name: '2031-02-01 · 1 sessions' }).click()
    await expect(area.getByRole('region', { name: 'Administration calendar' })).toContainText(
      'North lab',
    )
    await area.getByText('Close calendar').click()
    await open(teacher, 'teacher/timetable')
    await perform(teacher, 'Cancel class', { id: session, reason: 'Test cancelled' })
    await table(teacher, 'sessions', 'Cancelled')
    for (const width of [360, 768, 1024, 1440]) {
      await admin.setViewportSize({ width, height: 850 })
      expect(
        await admin.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1),
        'form width ' + width,
      ).toBeTruthy()
    }
    const scan = await new AxeBuilder({ page: admin })
      .include('.portal')
      .withTags(['wcag2a', 'wcag2aa', 'wcag21aa'])
      .analyze()
    expect(scan.violations.map((x) => x.id)).toEqual([])
  } finally {
    for (const p of opened) if (!p.isClosed()) await p.context().close()
  }
})
