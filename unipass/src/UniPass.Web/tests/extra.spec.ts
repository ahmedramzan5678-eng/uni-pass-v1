import { test, expect } from '@playwright/test'
import { fixture, login } from './support'
import { topics } from './topics'
test.skip(!fixture, 'Use isolated accounts')
test('unknown routes, read failure retry and notice authorization', async ({ page }) => {
  await login(page, 'student')
  await page.goto('/student/unknown')
  await expect(page).toHaveURL(/404$/)
  await page.getByText('Back to dashboard').click()
  await page.route('**/api/attendance/notices', (route) => route.abort())
  await page.getByLabel('Open notifications').click()
  await expect(page.getByRole('alert')).toBeVisible()
  await page.unroute('**/api/attendance/notices')
  await page.getByText('Retry', { exact: true }).click()
  await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
})
for (const role of ['teacher', 'librarian', 'security']) {
  test(role + ' inbox is scoped and attendance notices are denied', async ({ page }) => {
    await login(page, role)
    await page.getByLabel('Open notifications').click()
    await expect(page.getByText('Communication services')).toBeVisible()
    await topics(page)
    expect((await page.request.get('/api/attendance/notices')).status()).toBe(403)
  })
}
