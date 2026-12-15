import { type Page, expect, test } from '@playwright/test'
export async function topics(page: Page) {
  const guide = page.locator('.guide-layout')
  await expect(guide).toBeVisible()
  const search = page.getByRole('searchbox', { name: 'Find a workflow' })
  if (await search.isVisible()) {
    await search.fill('unmatched-987')
    await expect(guide.getByText('No matching workflows')).toBeVisible()
    await search.clear()
    await expect(guide.locator('h3')).toBeVisible()
    test.info().annotations.push({
      type: 'control',
      description: JSON.stringify([
        new URL(page.url()).pathname,
        'Find a workflow',
        'Search',
        'Exclude unmatched names, then restore options',
      ]),
    })
  }
  const buttons = guide.getByRole('button')
  const names = await buttons.allTextContents()
  expect(names.length).toBeGreaterThan(0)
  for (const text of names) {
    const button = guide.getByRole('button', { name: text, exact: true })
    await button.click()
    await expect(guide.locator('h3')).toHaveText(text)
    await expect(guide.locator('.blocked')).toBeVisible()
    await expect(button).toHaveAttribute('aria-current', 'page')
    await expect.poll(() => new URL(page.url()).searchParams.get('topic')).toBe(text)
    test.info().annotations.push({
      type: 'control',
      description: JSON.stringify([
        new URL(page.url()).pathname,
        text,
        'Workflow selector',
        'Show matching requirement, current state and URL',
      ]),
    })
  }
}
