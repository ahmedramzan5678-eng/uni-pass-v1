/* global window, document, history, PopStateEvent */
// Standalone Chromium checks against production assets. Every request is intercepted.
const { chromium } = require('playwright-core')
const { randomUUID } = require('node:crypto')
const assert = require('node:assert/strict')
const path = require('node:path')
const origin = 'https://portal.example.invalid'
const roles = {
  Student: 'student',
  Teacher: 'teacher',
  Administrator: 'admin',
  Librarian: 'librarian',
  'Security Staff': 'security',
}
const dist = path.resolve(__dirname, '../dist')
;(async () => {
  const browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH || undefined })
  try {
    const context = await browser.newContext({ viewport: { width: 360, height: 750 } })
    const p = await context.newPage()
    const errors = []
    p.setDefaultTimeout(12000)
    p.on('pageerror', (error) => errors.push(error.message))
    let role,
      authenticated = false,
      offline = false,
      reject = true,
      loginCount = 0,
      user
    await p.route('**/*', async (route) => {
      const req = route.request(),
        u = new URL(req.url())
      if (u.origin !== origin) {
        errors.push('external request')
        return route.abort()
      }
      if (req.isNavigationRequest()) return route.fulfill({ path: path.join(dist, 'index.html') })
      if (/^\/assets\/[a-zA-Z0-9_.-]+$/.test(u.pathname))
        return route.fulfill({ path: path.join(dist, u.pathname) })
      if (offline) return route.abort('internetdisconnected')
      const ok = (json) => route.fulfill({ json })
      const denied = () => route.fulfill({ status: 401, json: {} })
      switch (u.pathname) {
        case '/api/auth/csrf':
          return ok({ requestToken: 'isolated-test' })
        case '/api/auth/login':
          loginCount++
          if (req.headers()['x-csrf-token'] !== 'isolated-test') errors.push('missing proof')
          if (reject) return denied()
          authenticated = true
          return ok(user)
        case '/api/auth/me':
          return authenticated ? ok(user) : denied()
      }
      if (!authenticated) return denied()
      const now = new Date().toISOString()
      if (req.method() !== 'GET') errors.push('unexpected write')
      if (u.pathname === '/api/portal/metrics') return ok({ 'Unread notifications': 0 })
      if (u.pathname === '/api/portal/list/notifications')
        return ok({ total: 0, page: 1, rows: [] })
      if (u.pathname === '/api/students/1' || u.pathname === '/api/teachers/1')
        return ok({ id: 1, institutionalId: 'SAMPLE', displayName: 'Example' })
      if (u.pathname === '/api/auth/status')
        return ok({ active: true, createdUtc: now, lastLoginUtc: now })
      return ok([])
    })
    for (role of Object.keys(roles)) {
      const prefix = roles[role]
      user = {
        id: randomUUID(),
        role,
        active: true,
        email: 'fixture@example.invalid',
        studentId: role === 'Student' ? 1 : null,
        teacherId: role === 'Teacher' ? 1 : null,
      }
      reject = true
      authenticated = false
      loginCount = 0
      offline = true
      await p.goto(origin + '/login?demo=true')
      await p.getByRole('button', { name: 'Check session' }).waitFor()
      offline = false
      await p.getByRole('button', { name: 'Check session' }).click()
      await p.locator('input[name=email]').fill(user.email)
      assert.equal(await p.getByRole('heading', { name: 'Explore campus', exact: true }).count(), 0)
      const submit = p.getByRole('button', { name: 'Sign in', exact: true })
      await p.locator('input[name=password]').fill(randomUUID())
      await submit.click()
      await p.getByText(/Sign-in failed/).waitFor()
      assert.equal(loginCount, 1)
      reject = false
      await p.locator('input[name=password]').fill(randomUUID())
      await submit.click()
      await p.waitForURL('**/' + prefix + '/dashboard')
      await p.locator('#content h1').first().waitFor({ state: 'attached' })
      assert.equal(loginCount, 2)
      offline = true
      await p.evaluate(() => document.dispatchEvent(new Event('visibilitychange')))
      await p.getByRole('button', { name: 'Check session' }).waitFor()
      assert.equal(await p.locator('#content').count(), 0)
      offline = false
      await p.getByRole('button', { name: 'Check session' }).click()
      await p.locator('#content h1').first().waitFor({ state: 'attached' })
      authenticated = false
      await p.evaluate(
        (url) => {
          history.pushState({}, '', url)
          window.dispatchEvent(new PopStateEvent('popstate'))
        },
        '/' + prefix + '/activity',
      )
      await p.waitForURL('**/session-expired')
      await p.getByText('Your session expired', { exact: true }).first().waitFor()
      assert.equal(await p.locator('#content').count(), 0)
      assert.equal(loginCount, 2)
      console.log(
        role,
        'initial outage, denied login, confirmed login, disconnect, recovery and expiry passed',
      )
    }
    assert.deepEqual(errors, [])
  } finally {
    await browser.close()
  }
})().catch((err) => {
  console.error(err)
  process.exitCode = 1
})
