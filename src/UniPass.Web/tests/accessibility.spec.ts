import AxeBuilder from '@axe-core/playwright'
import { test, expect, type Page } from '@playwright/test'
import { fixture, login } from './support'
import { prefixes } from '../src/app/navigation'
test.skip(!fixture, 'Isolated host required')
const accessible = async (page: Page) => {
  const report = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
    .analyze()
  expect.soft(report.violations.map((x) => [x.id, x.nodes.map((n) => n.target)])).toEqual([])
  expect
    .soft(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1))
    .toBe(true)
}
test('anonymous protected deep links, denied return and keyboard form access', async ({ page }) => {
  for (const role of Object.values(prefixes)) {
    await page.goto('/' + role + '/account')
    await expect(page).toHaveURL(/login$/)
    await expect(page.getByRole('heading', { name: 'Welcome back' })).toBeVisible()
  }
  await page.goto('/403')
  await page.getByRole('link', { name: 'Back to sign in' }).press('Enter')
  await expect(page).toHaveURL(/login$/)
  await page.locator('#email').focus()
  await page.keyboard.press('Tab')
  await expect(page.locator('#password')).toBeFocused()
  await page.keyboard.press('Enter')
  await expect(page.locator('.invalid')).toHaveCount(2)
  await accessible(page)
})
test('dark mobile notice and personal attendance controls refresh real data', async ({ page }) => {
  await login(page, 'student')
  await page.getByLabel('Use dark theme').click()
  await page.setViewportSize({ width: 360, height: 800 })
  await page.getByLabel('Open notifications').click()
  for (const [key, route] of [
    ['notifications', 'notices'],
    ['attendance', 'mine'],
  ]) {
    if (key === 'attendance') await page.goto('/student/attendance')
    await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
    await expect(page.locator('html')).toHaveClass('dark')
    const get = page.waitForResponse('**/api/attendance/' + route)
    await page.getByRole('button', { name: 'Refresh', exact: true }).press('Enter')
    expect((await get).status()).toBe(200)
    await page
      .getByRole('button', { name: key === 'notifications' ? 'Details' : 'View', exact: true })
      .press('Enter')
    await expect(page.getByRole('button', { name: 'Close details' })).toBeVisible()
    await accessible(page)
    await page.getByRole('button', { name: 'Close details' }).press('Enter')
  }
})
