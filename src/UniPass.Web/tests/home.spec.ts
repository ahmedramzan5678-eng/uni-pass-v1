import { test, expect } from '@playwright/test'
import { fixture, login, snap } from './support'
test.skip(!fixture, 'Requires isolated server')
for (const [account, name] of Object.entries({
  admin: 'Administrator',
  student: 'Student',
  teacher: 'Teacher',
  security: 'Security Staff',
  librarian: 'Librarian',
})) {
  test(account + ' home, menu, navigation, keyboard and mobile', async ({ page }) => {
    const errors: string[] = []
    page.on('pageerror', (e) => errors.push(e.name))
    await login(page, account)
    await expect(page.getByRole('heading', { name: name + ' dashboard' })).toBeVisible()
    await expect(page.locator('.metric')).toHaveCount(account === 'security' ? 4 : 6)
    if (['teacher', 'student'].includes(account))
      await expect(page.getByText(/Synthetic (teacher|student) 1/)).toBeVisible()
    if (account === 'admin') {
      await page.getByLabel('Date range').selectOption('Custom')
      await page.getByLabel('From', { exact: true }).fill('2020-01-01')
      await page.getByLabel('To', { exact: true }).fill('2020-01-02')
      await expect(page.getByText(/University overview · Jan 1/)).toBeVisible()
      await page.getByLabel('Date range').selectOption('Today')
    }
    await page.evaluate(() => document.fonts.ready.then(() => true))
    await snap(page, account)
    await page.getByLabel('Collapse navigation').click()
    await page.getByLabel('Expand navigation').click()
    for (const control of await page.locator('.sidebar .nav-heading').all()) {
      await control.click()
      await expect(control).toHaveAttribute('aria-expanded', 'false')
      await control.click()
      await expect(control).toHaveAttribute('aria-expanded', 'true')
    }
    await page.getByLabel('Find a page').click()
    await page.getByLabel('Search pages').fill('profile')
    await page.locator('.results a').first().click()
    await expect(page).toHaveURL(/profile$/)
    await page.getByLabel('Breadcrumb').getByText('Dashboard').click()
    await page.getByLabel('Use dark theme').click()
    await page.getByLabel('Profile menu').click()
    await page.getByRole('menuitem', { name: 'Light theme' }).click()
    await expect(page.locator('html')).not.toHaveClass('dark')
    for (const width of [768, 390]) {
      await page.setViewportSize({ width, height: 844 })
      await page.getByLabel('Open navigation').click()
      await page.getByRole('dialog').getByLabel('Dashboard').click()
      await expect(page.getByRole('dialog')).not.toBeVisible()
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
        true,
      )
    }
    await page.goto(account === 'admin' ? '/student/dashboard' : '/admin/dashboard')
    await expect(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
    expect(errors).toEqual([])
  })
}
