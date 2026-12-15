import { test, expect } from '@playwright/test'
import { login, fixture } from './support'
import { topics } from './topics'
test.skip(!fixture, 'Run against an isolated API')
test('governance, health checks and dependency outage', async ({ page }) => {
  await login(page, 'admin')
  await page.getByLabel('Audit logs').click()
  await expect(page.locator('h1')).toHaveText('Audit logs')
  await topics(page)
  await page.getByLabel('System settings').click()
  await expect(page.locator('h1')).toHaveText('System settings')
  await expect(page.getByRole('status')).toContainText('Healthy')
  await expect(page.getByText('Unknown', { exact: true })).toHaveCount(2)
  await page.route('**/api/health/ready', (route) => route.abort())
  await page.getByText('Check again').click()
  await expect(page.getByRole('status')).toContainText('Degraded')
  await page.unroute('**/api/health/ready')
  await page.getByText('Check again').click()
  await expect(page.getByRole('status')).toContainText('Healthy')
  await topics(page)
})
