import { expect, test } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'
import { login, fixture, snap } from './support'
import { topics } from './topics'
import { groups, pages, prefixes, roles, path } from '../src/app/navigation'
test.skip(!fixture, 'Disposable test data only')
for (const role of roles) {
  const slug = prefixes[role]
  test(slug + ' complete navigation and disclosure audit', async ({ page }) => {
    test.setTimeout(150000)
    const faults: string[] = []
    page.on('pageerror', (e) => faults.push(e.name))
    page.on('console', (m) => {
      if (m.type() === 'error' && !/401|Failed to load resource|Unauthorized/.test(m.text()))
        faults.push('console: ' + m.text().slice(0, 110))
    })
    page.on('response', (r) => {
      if (
        r.url().includes('/api/') &&
        r.status() >= 400 &&
        !(r.url().endsWith('/auth/me') && r.status() === 401)
      )
        faults.push(new URL(r.url()).pathname + ' ' + r.status())
    })
    await login(page, slug)
    const home = page.getByRole('heading', { name: role + ' dashboard' })
    await expect(home).toBeVisible()
    const annotate = (key: string, label: string, type: string, outcome: string) =>
      test.info().annotations.push({
        type: 'control',
        description: JSON.stringify([path(role, key), label, type, outcome]),
      })
    const targets = Object.values(groups(role)).flat()
    const checkSize = async () =>
      expect(
        await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1),
      ).toBe(true)
    await page.locator('.skip').press('Enter')
    await expect(page.locator('#content')).toBeFocused()
    await page.locator('.welcome a').click()
    await expect(home).toBeHidden()
    await page.getByLabel('Breadcrumb').getByText('Dashboard').click()
    await expect(home).toBeVisible()
    if (slug === 'student' || slug === 'teacher') {
      await page.getByRole('link', { name: 'View timetable' }).click()
      await expect(page.getByText('Class calendar')).toBeVisible()
      await page.getByLabel('Breadcrumb').getByText('Dashboard').click()
      await expect(home).toBeVisible()
    }
    await page.getByRole('link', { name: 'Notification center' }).click()
    await expect(page.getByText('Communication services')).toBeVisible()
    for (const [key, label] of targets) {
      const href = path(role, key)
      const link = page.locator('.sidebar a[href="' + href + '"]')
      await link.click()
      await expect(link).toHaveClass(/active/)
      await expect(page.locator('h1')).toBeVisible()
      await expect(page.locator('.crumb span')).toHaveText(label)
      annotate(key, label, 'Sidebar link', 'Navigate to matching route and active breadcrumb')
      if (
        slug === 'admin' &&
        ['users', 'teachers', 'students', 'timetable', 'attendance'].includes(key)
      )
        await topics(page)
      if (slug === 'teacher' && key === 'students') {
        await page.getByText('View class attendance').click()
        await expect(page.getByText('Assigned sessions')).toBeVisible()
      }
      await checkSize()
    }
    for (const [key, label] of pages(role)) {
      await page.getByLabel('Find a page').click()
      const dialog = page.getByRole('dialog')
      const dest = dialog.locator('a[href="' + path(role, key) + '"]')
      await dest.press('Enter')
      await expect(page).toHaveURL(new RegExp('/' + key + '$'))
      await expect(dialog).not.toBeVisible()
      await expect(page.locator('.crumb span')).toHaveText(label)
      await expect(page.locator('h1')).toBeVisible()
      annotate(key, label, 'Page search link', 'Open matching role page by keyboard')
    }
    await page.getByLabel('Find a page').click()
    await page.getByRole('button', { name: 'Close', exact: true }).click()
    await expect(page.getByLabel('Find a page')).toBeFocused()
    await page.setViewportSize({ width: 390, height: 844 })
    for (const [key, label] of targets) {
      await page.getByLabel('Open navigation').click()
      const dialog = page.getByRole('dialog')
      await dialog.locator('a[href="' + path(role, key) + '"]').click()
      await expect(page.locator('.crumb span')).toHaveText(label)
      await expect(page.locator('h1')).toBeVisible()
      await expect(dialog).toBeHidden()
      await checkSize()
      annotate(
        key,
        label,
        'Mobile navigation link',
        'Reach destination, close drawer, no page overflow',
      )
    }
    await page.getByLabel('Open navigation').click()
    for (const button of await page.locator('.mobile-nav .nav-heading').all()) {
      await button.click()
      await expect(button).toHaveAttribute('aria-expanded', 'false')
      await button.click()
      await expect(button).toHaveAttribute('aria-expanded', 'true')
    }
    await page.getByRole('button', { name: 'Close', exact: true }).click()
    await expect(page.getByRole('dialog')).not.toBeVisible()
    await page.getByLabel('Profile menu').click()
    await page.getByRole('menuitem', { name: 'Account settings' }).click()
    await page.getByRole('tab', { name: 'Account security' }).click()
    for (const [name, id] of [
      ['current password', 'currentPassword'],
      ['new password', 'password'],
      ['confirm password', 'confirm'],
    ]) {
      await page.getByLabel('Show ' + name).click()
      await expect(page.locator('#' + id)).toHaveAttribute('type', 'text')
      await page.getByLabel('Hide ' + name).click()
      await expect(page.locator('#' + id)).toHaveAttribute('type', 'password')
    }
    await page.getByRole('button', { name: 'Change password' }).click()
    await expect(page.locator('.invalid')).toHaveCount(3)
    await checkSize()
    await page.getByRole('tab', { name: 'Preferences' }).click()
    await page.getByRole('tabpanel').getByRole('button').click()
    await expect(page.locator('html')).toHaveClass(/dark/)
    await page.getByRole('tabpanel').getByRole('button').click()
    await expect(page.locator('html')).not.toHaveClass(/dark/)
    await page.goto(path(role))
    await expect(home).toBeVisible()
    await expect(page.locator('.metric')).toHaveCount(slug === 'security' ? 4 : 6)
    await checkSize()
    if (slug === 'student') await snap(page, 'phone-student')
    const issues = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
      .analyze()
    expect
      .soft(
        issues.violations.map((v) => [v.id, v.nodes.map((n) => [n.target, n.html.slice(0, 180)])]),
      )
      .toEqual([])
    expect(faults).toEqual([])
    const denied = slug === 'admin' ? '/api/students/1' : '/api/offerings?term=DEMO-V1'
    expect((await page.request.get(denied)).status()).toBe(403)
    if (slug === 'student') expect((await page.request.get('/api/students/2')).status()).toBe(403)
    expect(
      await page.evaluate(() => Object.keys(localStorage).filter((k) => k !== 'unipass-theme')),
    ).toEqual([])
  })
}
test('restoring a verified identity after an interrupted sign-out', async ({ page }) => {
  await login(page, 'security')
  await page.route('**/api/auth/logout', (route) => route.abort())
  await page.getByLabel('Profile menu').click()
  await page.getByRole('menuitem', { name: 'Sign out' }).click()
  await expect(page.getByRole('alert')).toContainText('could not be confirmed')
  await page.getByText('Check session').click()
  await expect(page.getByRole('heading', { name: 'Security Staff dashboard' })).toBeVisible()
})
