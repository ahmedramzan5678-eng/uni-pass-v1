import { test, expect } from '@playwright/test'
test('anonymous API reads through the real Vite origin', async ({ page, context }) => {
  await page.goto('/')
  for (const [path, code, key] of [
    ['health/live', 200, 'status'],
    ['health/ready', 200, 'status'],
    ['auth/csrf', 200, 'requestToken'],
    ['auth/me', 401, 'traceId'],
  ] as const) {
    const result = await page.evaluate(
      async ([path, key]) => {
        const res = await fetch('/api/' + path, { credentials: 'same-origin' })
        return [res.status, !!(await res.json())[key]]
      },
      [path, key],
    )
    expect(result).toEqual([code, true])
  }
  expect(
    (await context.cookies()).some(
      (c) => c.name === 'UniPass.Csrf' && c.httpOnly && c.sameSite === 'Strict',
    ),
  ).toBeTruthy()
})
