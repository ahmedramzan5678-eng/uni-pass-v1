import { test, expect } from '@playwright/test'
import { fixture, login } from './support'
import { lists, tasks } from '../src/features/portal/actions'
import { pages, prefixes, roles } from '../src/app/navigation'
test.skip(!fixture, 'Use the isolated fixture host')
for (const role of roles) {
  test('portal controls for ' + role, async ({ page }) => {
    test.setTimeout(240000)
    const slug = prefixes[role]
    await login(page, slug)
    const checked = new Set<string>()
    for (const [section] of pages(role)) {
      const names = lists(section, role)
      if (
        !names.length ||
        (section === 'attendance' && slug === 'security') ||
        (section === 'timetable' && slug === 'student')
      )
        continue
      const route = '/' + slug + '/' + section
      await page.goto(route)
      const portal = page.locator('.portal')
      await expect(portal).toContainText('result', { timeout: 18000 })
      const inspect = (name: string, kind: string, behavior: string) =>
        test.info().annotations.push({
          type: 'control',
          description: JSON.stringify([route, name, kind, behavior]),
        })
      for (const area of names) {
        if (names.length > 1) {
          if ((await portal.getByLabel('Record type').inputValue()) !== area) {
            const result = page.waitForResponse(
              (r) => r.url().includes('/api/portal/list/' + area + '?'),
              { timeout: 18000 },
            )
            await portal.getByLabel('Record type').selectOption(area)
            expect((await result).status()).toBe(200)
          }
          await expect(portal).toContainText('result')
          inspect(area, 'Record type', 'Render the scoped list and its page count')
        }
        if (!checked.has(area)) {
          checked.add(area)
          const query = portal.getByLabel('Search records')
          const payload = 'unmatched-77890'
          await query.fill(payload)
          await portal.getByRole('button', { name: 'Apply filters' }).click()
          await expect(portal).toContainText('No records for this selection', { timeout: 12000 })
          await portal.getByRole('button', { name: 'Clear filters' }).click()
          await expect(query).toHaveValue('')
          inspect(area + ' search', 'Filter', 'Exclude unmatched text and clear it')
        }
      }
      for (const action of tasks(section, role)) {
        await portal.getByLabel('Campus action').selectOption({ label: action.title })
        const form = portal.locator('.operation form')
        await expect(form).toHaveAttribute('aria-label', action.title)
        for (const field of action.fields) {
          const control = form.locator('[name="' + field.key + '"]')
          await expect(control).toBeVisible()
          await expect(control).toHaveAccessibleName(new RegExp(field.label.replace(/[()]/g, '.')))
          inspect(
            action.title + ' · ' + field.label,
            field.type ?? (field.choices ? 'Select' : 'Text'),
            'Visible and accessible form control',
          )
        }
        expect(await form.evaluate((el) => !(el as HTMLFormElement).checkValidity())).toBeTruthy()
        await form.getByRole('button', { name: 'Clear form' }).click()
        await portal.getByLabel('Close action').click()
        await expect(form).toHaveCount(0)
        inspect(
          action.title + ' · form',
          'Open, validate, clear and close',
          'Blank form rejected by native validation. No write',
        )
      }
    }
  })
}
