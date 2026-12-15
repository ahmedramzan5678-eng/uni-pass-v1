import { test, expect } from '@playwright/test'
import { randomBytes } from 'node:crypto'
import { login, fixture } from './support'
test.skip(!fixture, 'Requires isolated server')
for (const [who, slug] of [
  ['admin', 'admin'],
  ['teacher', 'teacher'],
  ['student', 'student'],
  ['security', 'security'],
  ['librarian', 'librarian'],
]) {
  test(
    who + ' changes password, invalidates sibling session and restores original test password',
    async ({ browser, baseURL }) => {
      test.setTimeout(120000)
      const p = await browser.newPage({ baseURL }),
        second = await browser.newPage({ baseURL })
      const original = process.env.FIXTURE_PASS!,
        changed = randomBytes(22).toString('hex') + 'A!g4'
      try {
        await login(p, who)
        await login(second, who)
        async function change(old: string, next: string) {
          await p.goto('/' + slug + '/account')
          await p.getByRole('tab', { name: 'Account security' }).click()
          const form = p.getByRole('tabpanel').locator('form')
          await form.locator('#currentPassword').fill(old)
          await form.locator('#password').fill(next)
          await form.locator('#confirm').fill(next)
          await form.getByRole('button', { name: 'Change password' }).click()
          await expect(p).toHaveURL(/\/login$/)
        }
        await change(original, changed)
        expect((await second.request.get('/api/auth/me')).status()).toBe(401)
        await login(p, who, slug, changed)
        await change(changed, original)
        await login(p, who)
      } finally {
        await p.close()
        await second.close()
      }
    },
  )
}
