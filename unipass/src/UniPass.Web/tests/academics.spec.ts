import { test, expect } from '@playwright/test'
import { login, fixture } from './support'
test.skip(!fixture, 'Requires isolated data')
for (const name of ['student', 'teacher']) {
  test(name + ' schedule, filters, record detail and sorting', async ({ page }) => {
    await login(page, name)
    await page.getByLabel('My timetable').click()
    await expect(page.getByText('Class calendar')).toBeVisible()
    await page.getByRole('combobox', { name: 'View', exact: true }).selectOption('Month')
    await page.getByRole('combobox', { name: 'View', exact: true }).selectOption('Day')
    await page.getByLabel('Date', { exact: true }).fill('2020-02-10')
    await expect(page.getByText('No scheduled classes for this period')).toBeVisible()
    await page.getByLabel('Previous period').click()
    await expect(page.getByLabel('Date', { exact: true })).toHaveValue('2020-02-09')
    await page.getByLabel('Next period').click()
    await page.getByText('Today', { exact: true }).click()
    await page.getByRole('combobox', { name: 'Course', exact: true }).selectOption({ index: 1 })
    await page.getByRole('combobox', { name: 'View', exact: true }).selectOption('Week')
    await expect(page.locator('article')).toHaveCount(1)
    await page.getByText('Refresh', { exact: true }).click()
    for (const button of await page.locator('th button').all()) {
      await button.click()
      await expect(button.locator('..')).not.toHaveAttribute('aria-sort', 'none')
    }
    if (name === 'teacher') {
      await page.getByText('View attendance', { exact: true }).click()
      await expect(page.getByRole('heading', { name: 'Recorded marks' })).toBeVisible()
      await page
        .getByRole('combobox', { name: 'Class session', exact: true })
        .selectOption({ index: 2 })
      await expect(page.getByText('No matching records')).toBeVisible()
      await page
        .getByRole('combobox', { name: 'Class session', exact: true })
        .selectOption({ index: 1 })
    } else await page.getByLabel('My attendance', { exact: true }).click()
    await page.getByLabel('Attendance status').selectOption('Present')
    await expect(page.getByRole('cell', { name: 'Present' })).toBeVisible()
    await page.getByText('View', { exact: true }).click()
    await expect(page.getByText('Attendance details')).toBeVisible()
    await page.getByText('Close details').click()
    await expect(page.getByText('Attendance details')).not.toBeVisible()
    await page.getByText('Refresh', { exact: true }).click()
    for (const button of await page.locator('th button').all()) {
      await button.click()
      await expect(button.locator('..')).not.toHaveAttribute('aria-sort', 'none')
    }
  })
}
test('term search and owned device lookup with revocation readback', async ({ page }, info) => {
  await login(page, 'admin')
  await page.getByLabel('Timetable management').click()
  await page.getByText('Search offerings').click()
  await expect(page.getByRole('alert')).toBeVisible()
  await page.getByLabel('Term code').fill('DEMO-V1')
  await page.getByLabel('Result limit').selectOption('10')
  await page.getByText('Search offerings').click()
  await expect(page.getByRole('cell', { name: 'DEMO101' })).toBeVisible()
  await page.getByText('Reset', { exact: true }).click()
  await expect(page.getByLabel('Term code')).toHaveValue('')
  await page.getByLabel('Attendance management').click()
  await page.getByText('Look up device').click()
  await expect(page.getByRole('alert')).toBeVisible()
  await page.getByLabel('Device ID').fill(process.env.FIXTURE_DEVICE!)
  await page.getByText('Look up device').click()
  await expect(page.getByText(/Test Reader · Reader/)).toBeVisible()
  if (info.project.name === 'Chrome' || process.env.UP_ONE_PROJECT === 'yes') {
    await page.getByText('Revoke device', { exact: true }).click()
    await page.getByText('Cancel').click()
    await page.getByText('Revoke device', { exact: true }).click()
    await page.getByText('Confirm revocation').click()
    await expect(page.getByText('Revoked', { exact: true })).toBeVisible()
  }
})
