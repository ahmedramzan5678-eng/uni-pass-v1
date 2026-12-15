import { expect, type Page } from '@playwright/test'
export const fixture = !!process.env.FIXTURE_PASS && !!process.env.FIXTURE_SUBJECT
export async function login(
  page: Page,
  name: string,
  role = name,
  password = process.env.FIXTURE_PASS!,
) {
  if (!fixture) throw Error('Start the dedicated fixture runner')
  await page.goto('/login')
  await page.locator('#email').fill(name + '@example.invalid')
  await page.locator('#password').fill(password)
  const response = page.waitForResponse(
    (r) => r.url().endsWith('/api/auth/login') && r.request().method() === 'POST',
  )
  await page.getByRole('button', { name: 'Sign in' }).click()
  expect((await response).status()).toBe(200)
  await expect(page).toHaveURL(new RegExp('/' + role + '/dashboard$'), { timeout: 12000 })
}
export async function snap(page: Page, label: string) {
  if (!process.env.UP_EVIDENCE) return
  await page.evaluate(() => document.fonts.ready.then(() => true))
  if (label === 'student')
    await page
      .locator('.recharts-wrapper')
      .first()
      .waitFor({ timeout: 6000 })
      .catch(() => undefined)
  await page.screenshot({
    path: process.env.UP_EVIDENCE + '/' + label + '.png',
    animations: 'disabled',
  })
}
