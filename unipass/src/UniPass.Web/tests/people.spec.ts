import { test, expect } from '@playwright/test'
import { fixture, login } from './support'
test.skip(!fixture, 'Use disposable test runner')
test('account lookup, cancel and confirmed administrator changes', async ({ page }, info) => {
  await login(page, 'admin')
  await page.getByLabel('User management').click()
  await page.getByText('Find account', { exact: true }).click()
  await expect(page.getByRole('alert')).toContainText('valid account')
  await page.getByLabel('Account ID').fill(process.env.FIXTURE_SUBJECT!)
  await page.getByText('Find account', { exact: true }).click()
  await expect(page.getByText('staff@example.invalid', { exact: true })).toBeVisible()
  if (info.project.name === 'Chrome' || process.env.UP_ONE_PROJECT === 'yes') {
    await page.getByLabel('Replacement staff role').selectOption('Security Staff')
    await page.getByRole('button', { name: 'Replace role' }).click()
    await page.getByText('Cancel').click()
    await expect(page.locator('dd').filter({ hasText: /^Librarian$/ })).toBeVisible()
    await page.getByRole('button', { name: 'Replace role' }).click()
    await page.getByText('Confirm', { exact: true }).click()
    await expect(page.getByText('Role updated to Security Staff.')).toBeVisible()
    await page.getByRole('button', { name: 'Deactivate account' }).click()
    await page.getByLabel('Close', { exact: true }).click()
    await page.getByRole('button', { name: 'Deactivate account' }).click()
    await page.getByText('Confirm', { exact: true }).click()
    await expect(
      page.locator('.campus-rows li').filter({ hasText: 'staff@example.invalid' }),
    ).toContainText('Status · Inactive')
    await expect(page.getByText('Account deactivated.')).toBeVisible()
    await page.getByText('Account status history').click()
    await expect(page.locator('details')).toContainText('AccountDeactivated')
    await page.reload()
    await expect(page.getByText('Inactive', { exact: true })).toBeVisible()
  }
  await page.getByText('New lookup').click()
  await expect(page).toHaveURL(/users$/)
  await page.getByLabel('Find a workflow').fill('password')
  await expect(page.getByRole('heading', { name: 'Password administration' })).toBeVisible()
  for (const n of ['Student management', 'Teacher management']) {
    await page.getByLabel(n).click()
    await expect(page.locator('h1')).toHaveText(n)
    for (const button of await page.locator('.guide-layout button').all()) {
      const text = await button.innerText()
      await button.click()
      await expect(page.locator('.guide-detail h3')).toHaveText(text)
    }
  }
})
