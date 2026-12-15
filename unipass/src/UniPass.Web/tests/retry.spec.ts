import { test, expect, type Page } from '@playwright/test'
import { login, fixture } from './support'
test.skip(!fixture, 'Requires the isolated launcher')
async function retry(page: Page, pattern: string | RegExp, open: () => Promise<unknown>) {
  // Start the UI assertion only after the intended request has actually failed.
  const failed = page.waitForEvent('requestfailed', {
    predicate: (r) => {
      const url = new URL(r.url())
      if (pattern instanceof RegExp) return pattern.test(r.url())
      const parts = pattern.replace('**/', '/').split('/')
      const actual = url.pathname.split('/')
      return parts.length === actual.length && parts.every((v, i) => v === '*' || v === actual[i])
    },
    timeout: 20000,
  })
  await page.route(pattern, (route) => route.abort())
  await Promise.all([open(), failed])
  const retry = page.getByRole('button', { name: 'Retry', exact: true }).first()
  await expect(retry).toBeVisible()
  await page.unroute(pattern)
  const answer = page.waitForResponse(pattern)
  await retry.click()
  expect((await answer).status()).toBe(200)
  await expect(retry).toBeHidden()
}

test('teacher refresh reloads active session and roster after recovering both reads', async ({
  page,
}) => {
  await login(page, 'teacher')
  await page.getByLabel('Class attendance', { exact: true }).first().click()
  const selector = page.getByRole('combobox', { name: 'Class session' })
  const details = '**/api/teaching/sessions/*'
  const marks = '**/api/attendance/sessions/*'
  await retry(page, details, () => selector.selectOption({ index: 1 }))
  await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
  await retry(page, marks, () => selector.selectOption({ index: 2 }))
  await expect(page.getByText('No matching records')).toBeVisible()
  await selector.selectOption({ index: 1 })
  await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
  const responses = [page.waitForResponse(details), page.waitForResponse(marks)]
  await page.getByRole('button', { name: 'Refresh', exact: true }).click()
  for (const response of await Promise.all(responses)) expect(response.status()).toBe(200)
  await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
})
test('lookup errors recover without sending changes', async ({ page }) => {
  await login(page, 'admin')
  await retry(page, '**/api/admin/accounts/*', () =>
    page.goto('/admin/users/' + process.env.FIXTURE_SUBJECT),
  )
  await expect(page.getByText('staff@example.invalid', { exact: true })).toBeVisible()
  const role = page.getByLabel('Replacement staff role')
  if (await role.isVisible()) {
    await role.selectOption('Security Staff')
    await page.getByRole('button', { name: 'Replace role' }).click()
    await page.getByLabel('Close', { exact: true }).click()
    await page.getByRole('button', { name: 'Deactivate account' }).click()
    await page.getByRole('button', { name: 'Cancel' }).click()
    await expect(page.getByRole('dialog')).toBeHidden()
  }
  await page.route('**/api/admin/accounts/*', (r) => r.abort())
  await page.reload()
  await page.getByRole('link', { name: 'New lookup' }).click()
  await expect(page.getByLabel('Account ID')).toBeVisible()
  await page.getByLabel('Attendance management').click()
  await page.getByLabel('Device ID').fill(process.env.FIXTURE_DEVICE!)
  await retry(page, '**/api/admin/devices/*', () => page.getByText('Look up device').click())
  await expect(page.getByText(/Test Reader · Reader/)).toBeVisible()
  const revoke = page.getByRole('button', { name: 'Revoke device' })
  if (await revoke.isVisible()) {
    await revoke.click()
    await page.getByLabel('Close', { exact: true }).click()
    await expect(page.getByRole('dialog')).toBeHidden()
  }
})
test('student dashboard, profile, status, calendar and history read retries', async ({ page }) => {
  test.setTimeout(150000)
  await login(page, 'student')
  const who = '**/api/students/*'
  const single = /\/api\/students\/\d+$/
  const paths = [
    '**/api/students/*/enrollments',
    '**/api/students/*/timetable',
    '**/api/attendance/mine',
  ]
  for (const p of [single, ...paths]) {
    await retry(page, p, () => page.goto('/student/dashboard'))
    await expect(page.getByText(/Synthetic student 1/)).toBeVisible()
  }
  await retry(page, who, () => page.goto('/student/profile'))
  await retry(page, '**/api/auth/status', () => page.goto('/student/activity'))
  for (const p of paths.slice(0, 2)) await retry(page, p, () => page.goto('/student/timetable'))
  await retry(page, paths[2], () => page.goto('/student/attendance'))
  await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
})
