import { test, expect } from '@playwright/test'
import { login, fixture } from './support'
import { topics } from './topics'
test.skip(!fixture, 'Requires isolated data')
const scopes: Record<string, string[]> = {
  admin: ['leave', 'library', 'visitors', 'complaints'],
  student: ['leave', 'library', 'complaints'],
  teacher: ['leave'],
  security: ['registration', 'visitors', 'entry'],
  librarian: ['books', 'inventory', 'borrowing', 'returns', 'overdue'],
}
for (const [role, keys] of Object.entries(scopes)) {
  test(role + ' campus service controls', async ({ page }) => {
    test.setTimeout(120000)
    await login(page, role)
    const writes: string[] = []
    page.on('request', (r) => {
      if (r.method() !== 'GET' && r.url().includes('/api/')) writes.push(r.method())
    })
    for (const key of keys) {
      await page.locator('.sidebar a[href="/' + role + '/' + key + '"]').click()
      await expect(page).toHaveURL(new RegExp('/' + key + '$'))
      await expect(page.locator('h1')).toHaveText(
        (await page.locator('.sidebar a[href="/' + role + '/' + key + '"]').innerText()).trim(),
      )
      if (key === 'leave') {
        await page.getByLabel('Leave type').selectOption({ index: 1 })
        await page.getByLabel('Start date').fill('2026-12-10')
        await page.getByLabel('End date').fill('2026-12-09')
        await expect(page.getByRole('alert')).toBeVisible()
        await page.getByLabel('End date').fill('2026-12-11')
        await expect(page.getByText(/2 calendar days/)).toBeVisible()
        await page.getByText('Clear dates and type').click()
        await expect(page.getByLabel('End date')).toHaveValue('')
      }
      await topics(page)
    }
    expect(writes).toEqual([])
  })
}
