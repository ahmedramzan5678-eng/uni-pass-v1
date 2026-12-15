import { test, expect } from '@playwright/test'
import { fixture, login } from './support'
import { topics } from './topics'
test.skip(!fixture, 'Requires disposable test server')
test('read own attendance notice, filter, inspect and close', async ({ page }) => {
  await login(page, 'student')
  await page.getByLabel('Open notifications').click()
  await page.getByLabel('Filter marks').selectOption('Present')
  await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
  await page.getByText('Details', { exact: true }).click()
  await expect(page.getByText('Notification details')).toBeVisible()
  await page.getByText('Close details').click()
  await expect(page.getByText('Notification details')).not.toBeVisible()
  await page.getByText('Refresh', { exact: true }).click()
  for (const b of await page.locator('th button').all()) {
    await b.click()
    await expect(b.locator('..')).not.toHaveAttribute('aria-sort', 'none')
  }
  await topics(page)
})
test('administrator report requirements and communications', async ({ page }) => {
  await login(page, 'admin')
  await page.getByLabel('Reports and analytics').click()
  await expect(page.getByText('Report catalogue')).toBeVisible()
  await topics(page)
  await page.getByLabel('Open notifications').click()
  await expect(page.getByText('Communication services')).toBeVisible()
  await topics(page)
})
