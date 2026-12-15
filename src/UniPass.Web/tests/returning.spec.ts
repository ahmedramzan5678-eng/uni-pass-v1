import { expect, test } from '@playwright/test'
import { fixture, login } from './support'
import { prefixes } from '../src/app/navigation'
test.skip(!fixture, 'Requires the isolated launcher')

test('same identity after a persisted pageshow, retry and cross-tab logout', async ({
  page,
  context,
}) => {
  await login(page, 'student')
  const name = page.getByText(/Synthetic student 1/)
  await expect(name).toBeVisible()
  const restore = () =>
    page.evaluate(() => {
      window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true }))
    })
  const verified = page.waitForResponse(
    (r) => r.url().endsWith('/api/auth/me') && r.status() === 200,
  )
  await restore()
  await verified
  await expect(name).toBeVisible()
  await page.route('**/api/auth/me', (route) => route.abort())
  await restore()
  await expect(page.getByRole('alert')).toBeVisible()
  await expect(name).toBeHidden()
  await page.unroute('**/api/auth/me')
  await page.getByText('Check session').click()
  await expect(name).toBeVisible()
  const other = await context.newPage()
  await other.goto('/student/profile')
  await expect(other.getByText(/Synthetic student 1/)).toBeVisible()
  await other.getByLabel('Profile menu').click()
  await other.getByRole('menuitem', { name: 'Sign out' }).click()
  await expect(other).toHaveURL(/login$/)
  await expect(page).toHaveURL(/session-expired$/)
  await expect(name).toBeHidden()
  await page.goto('/student/dashboard')
  await expect(page).toHaveURL(/login$/)
})
test('recover from a missing dashboard module', async ({ page }) => {
  const chunk =
    process.env.UP_BUILT_UI === 'yes'
      ? '**/assets/Dashboard-*.js*'
      : '**/src/features/dashboard/Dashboard.tsx*'
  await page.route(chunk, (route) => route.abort())
  await login(page, 'security')
  await expect(page.getByRole('heading', { name: 'Page unavailable' })).toBeVisible()
  await page.unroute(chunk)
  await page.getByRole('button', { name: 'Reload page' }).click()
  await expect(page.getByRole('heading', { name: 'Security Staff dashboard' })).toBeVisible()
})
for (const role of Object.values(prefixes)) {
  test(role + ' foreign role routes and profile menu', async ({ page }) => {
    await login(page, role)
    await page.getByLabel('Use dark theme').click()
    await page.getByLabel('Use light theme').click()
    await page.getByLabel('Profile menu').click()
    await page.getByRole('menuitem', { name: 'Dark theme' }).click()
    await expect(page.locator('html')).toHaveClass('dark')
    await page.getByLabel('Profile menu').click()
    await page.getByRole('menuitem', { name: 'My profile' }).click()
    await expect(page).toHaveURL(new RegExp('/' + role + '/profile$'))
    await page.getByRole('link', { name: 'Account activity' }).click()
    await expect(page.getByText(/Last sign-in/)).toBeVisible()
    await page.getByText('Back to settings').click()
    await expect(page).toHaveURL(/account$/)
    for (const other of Object.values(prefixes).filter((p) => p !== role)) {
      await page.goto('/' + other + '/dashboard')
      await expect(page).toHaveURL(/403$/)
      await expect(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
      await expect(page.locator('.metric')).toHaveCount(0)
    }
    await page.getByText('Back to dashboard').click()
    await page.getByLabel('Profile menu').click()
    await page.getByRole('menuitem', { name: 'Sign out' }).click()
    await expect(page).toHaveURL(/login$/)
  })
}
test('administrator presets, search retry and each offering sort', async ({ page }) => {
  await login(page, 'admin')
  for (const label of ['Last 7 days', 'This month']) {
    await page.getByLabel('Date range').selectOption(label)
    await expect(page.getByText('University overview · ' + label)).toBeVisible()
  }
  await page.getByLabel('Timetable management').click()
  await page.getByLabel('Term code').fill('DEMO-V1')
  await page.route('**/api/offerings?*', (r) => r.abort())
  await page.getByText('Search offerings').click()
  await expect(page.getByRole('alert')).toBeVisible()
  await page.unroute('**/api/offerings?*')
  await page.getByRole('button', { name: 'Retry' }).click()
  await expect(page.getByRole('cell', { name: 'DEMO101' })).toBeVisible()
  await expect(page.locator('th button')).toHaveCount(3)
  for (const button of await page.locator('th button').all()) {
    await button.click()
    await expect(button.locator('..')).not.toHaveAttribute('aria-sort', 'none')
  }
})
