import { test, expect } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'
import { fixture, snap } from './support'
test.skip(!fixture, 'Use the disposable test launcher')
test('public routes, keyboard recovery, auth errors and responsive layout', async ({ page }) => {
  for (const w of [1440, 768, 390, 320]) {
    await page.setViewportSize({ width: w, height: w === 1440 ? 900 : 844 })
    await page.goto('/login')
    await expect(page.getByRole('heading', { name: 'Welcome back' })).toBeVisible()
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    if (w === 390) await snap(page, 'mobile-login')
  }
  for (const [slug, title] of [
    ['404', 'Page not found'],
    ['auth-error', 'Sign-in unavailable'],
    ['locked', 'Access temporarily locked'],
    ['session-expired', 'Your session expired'],
    ['forgot-password', 'Forgot password?'],
    ['reset-password', 'Reset password'],
  ]) {
    await page.goto('/' + slug)
    await expect(page.getByRole('heading', { name: title })).toBeVisible()
    if (slug === 'reset-password')
      for (const [label, id] of [
        ['new password', 'password'],
        ['confirm password', 'confirm'],
      ]) {
        await page.getByLabel('Show ' + label).click()
        await expect(page.locator('#' + id)).toHaveAttribute('type', 'text')
        await page.getByLabel('Hide ' + label).click()
        await expect(page.locator('#' + id)).toHaveAttribute('type', 'password')
      }
    await page.getByText('Back to sign in').press('Enter')
    await expect(page).toHaveURL(/login$/)
  }
  const axe = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
    .analyze()
  expect(axe.violations.map((v) => [v.id, v.nodes.map((n) => n.target)])).toEqual([])
})
test('unreachable server fails closed and the session retry recovers', async ({ page }) => {
  await page.route('**/api/auth/me', (route) => route.abort())
  await page.goto('/teacher/dashboard')
  await expect(page.getByRole('alert')).toBeVisible()
  await page.unroute('**/api/auth/me')
  await page.getByText('Check session').click()
  await expect(page).toHaveURL(/login$/)
})
