// Launch only from the guarded RoleLab process. No Playwright reporters, trace, screenshots or storage state.
const fs = require('node:fs')
const path = require('node:path')
const { chromium, firefox, expect } = require('@playwright/test')
const profiles = {
  admin: [
    'Administrator',
    'users students teachers timetable attendance leave library visitors complaints reports audit settings',
  ],
  student: ['Student', 'profile timetable attendance leave library complaints notifications'],
  teacher: ['Teacher', 'timetable attendance students profile leave notifications'],
  security: ['Security Staff', 'registration visitors entry attendance'],
  librarian: ['Librarian', 'books inventory borrowing returns overdue'],
}
const keys = Object.keys(profiles)
const email = (k) => k + '@unipass.test'
const nav = (k) => ['dashboard', ...profiles[k][1].split(' ')]
const output = []
let browserName = '',
  scope = '',
  file = ''
function record(label, result = 'Passed') {
  output.push({ browser: browserName, scope, label, result })
  fs.writeFileSync(file, JSON.stringify(output, null, 2))
}
function check(ok) {
  if (!ok) throw new Error('Check failed')
}
async function assertions(browser, base, account, secrets) {
  const context = await browser.newContext({
    baseURL: base,
    serviceWorkers: 'block',
    viewport: { width: 1280, height: 820 },
  })
  const page = await context.newPage()
  page.setDefaultTimeout(12000)
  let errors = 0,
    badRequests = 0,
    stage = 'initial load'
  const unexpected = []
  page.on('pageerror', () => {
    errors++
  })
  page.on('response', (r) => {
    const u = new URL(r.url())
    if (r.status() >= 400 && !(u.pathname === '/api/auth/me' && r.status() === 401))
      unexpected.push(r.status())
  })
  await context.route('**/*', (r) => {
    const req = r.request(),
      u = new URL(req.url())
    if (
      u.origin !== base ||
      (req.method() !== 'GET' &&
        !(req.method() === 'POST' && ['/api/auth/login', '/api/auth/logout'].includes(u.pathname)))
    ) {
      badRequests++
      return r.abort()
    }
    return r.continue()
  })
  const heading = (name) => page.getByRole('heading', { name, exact: true })
  const verify = async (k) => {
    const r = await page.request.get('/api/auth/me')
    check(r.status() === 200)
    const a = await r.json()
    check(
      a.email === email(k) &&
        a.role === profiles[k][0] &&
        a.active === true &&
        (k === 'student' ? a.studentId > 0 : a.studentId === null) &&
        (k === 'teacher' ? a.teacherId > 0 : a.teacherId === null),
    )
    return a
  }
  async function login(k) {
    const submit = page.getByRole('button', { name: 'Sign in', exact: true })
    await expect(heading('Welcome back')).toBeVisible()
    await page.locator('#email').fill(email(k))
    await page.locator('#password').fill(secrets[k])
    const answer = page.waitForResponse((r) => r.url() === base + '/api/auth/login', {
      timeout: 12000,
    })
    await submit.click()
    const response = await answer
    check(response.status() === 200 && !!(await response.request().headerValue('x-csrf-token')))
    await expect(page).toHaveURL(base + '/' + k + '/dashboard')
    await expect(heading(profiles[k][0] + ' dashboard')).toBeVisible()
    const cookies = await context.cookies()
    for (const name of ['UniPass.Session', 'UniPass.Csrf'])
      check(cookies.some((c) => c.name === name && c.httpOnly && c.sameSite === 'Strict'))
    return verify(k)
  }
  async function logout() {
    await page.getByLabel('Profile menu').click()
    await page.getByRole('menuitem', { name: 'Sign out' }).click()
    await expect(page).toHaveURL(base + '/login')
    check((await page.request.get('/api/auth/me')).status() === 401)
    await expect(page.locator('.sidebar')).toHaveCount(0)
  }
  try {
    scope = account || 'Anonymous'
    if (!account) {
      stage = 'anonymous protected routes'
      for (const k of keys) {
        await page.goto('/' + k + '/dashboard')
        await expect(heading('Welcome back')).toBeVisible()
        await expect(page).toHaveURL(base + '/login')
        record('Denied /' + k + '/dashboard')
      }
      for (const [url, status] of [
        ['/api/auth/me', 401],
        ['/api/health/live', 200],
        ['/api/health/ready', 200],
        ['/api/auth/csrf', 200],
      ]) {
        check((await page.request.get(url)).status() === status)
        record(url + ' HTTP ' + status)
      }
      stage = 'missing fields'
      await page.getByRole('button', { name: 'Sign in' }).press('Enter')
      await expect(page.locator('.invalid')).toHaveCount(2)
      record('Required fields and keyboard submit')
      stage = 'recovery navigation'
      await page.getByText('Forgot password?').click()
      await page.getByText('I have a recovery code').click()
      await expect(page.getByLabel('Recovery code')).toBeVisible()
      await page.getByText('Back to sign in').click()
      await expect(heading('Welcome back')).toBeVisible()
      record('Recovery links and return, no reset submission')
      stage = 'transport failure recovery'
      await page.route('**/api/auth/me', (r) => r.abort())
      await page.reload()
      await expect(page.getByRole('alert')).toBeVisible()
      await page.unroute('**/api/auth/me')
      await page.getByText('Check session').click()
      await expect(heading('Welcome back')).toBeVisible()
      record('Authentication outage fails closed and retry recovers')
    } else {
      stage = 'login and session identity'
      await page.goto('/login')
      const current = await login(account)
      record('Login, CSRF, cookie attributes, role, active identity and dashboard')
      stage = 'loading and refresh'
      let release
      const held = new Promise((resolve) => {
        release = resolve
      })
      await page.route(
        '**/api/auth/me',
        async (r) => {
          await held
          await r.continue()
        },
        { times: 1 },
      )
      await page.reload({ waitUntil: 'domcontentloaded' })
      try {
        await expect(page.locator('main .skeleton')).toBeVisible()
        await expect(page.locator('.sidebar')).toHaveCount(0)
      } finally {
        release()
      }
      await expect(heading(profiles[account][0] + ' dashboard')).toBeVisible()
      check((await verify(account)).id === current.id)
      record('Loading hides protected view. Refresh preserves the same account')
      stage = 'navigation scope'
      const items = await page
        .locator('.sidebar a')
        .evaluateAll((a) => a.map((i) => i.getAttribute('href')))
      const wanted = nav(account).map((t) => '/' + account + '/' + t)
      check(JSON.stringify(items) === JSON.stringify(wanted))
      record('Exact ordered role navigation')
      const pages = [
        ...new Set([...nav(account), 'profile', 'notifications', 'account', 'activity']),
      ]
      for (const key of pages) {
        stage = 'page ' + key
        const url = '/' + account + '/' + key
        const link = page.locator('.sidebar a[href="' + url + '"]')
        const title = wanted.includes(url)
          ? await link.getAttribute('aria-label')
          : {
              profile: 'My profile',
              notifications: 'Notifications',
              account: 'Account settings',
              activity: 'Account activity',
            }[key]
        check(title)
        if (wanted.includes(url)) await link.click()
        else await page.goto(url)
        await expect(page).toHaveURL(base + url)
        // The URL can change while the prior page is still visible during a route transition.
        stage = 'destination ' + key
        await expect(page.locator('.crumb span')).toHaveText(title)
        await expect(page.locator('.shell h1')).toHaveText(
          key === 'dashboard' ? profiles[account][0] + ' dashboard' : title,
        )
        stage = 'contents ' + key
        await expect(page.locator('.skeleton')).toHaveCount(0)
        await expect(page.getByRole('alert')).toHaveCount(0)
        if (key === 'profile' || key === 'account') {
          await expect(page.getByText(email(account), { exact: true }).last()).toBeVisible()
          if (current.studentId || current.teacherId)
            await expect(page.getByText(/Synthetic (student|teacher) 1/).last()).toBeVisible()
          if (key === 'account') {
            await page.getByRole('tab', { name: 'Account security' }).click()
            await page.getByRole('button', { name: 'Change password' }).click()
            await expect(page.locator('.invalid')).toHaveCount(3)
            await page.getByRole('tab', { name: 'Preferences' }).click()
            await page.getByRole('tabpanel').getByRole('button').click()
            await expect(page.locator('html')).toHaveClass('dark')
            await page.getByRole('tabpanel').getByRole('button').click()
          }
        }
        if (key === 'activity') await expect(page.getByText(/Last sign-in/)).toBeVisible()
        if (key === 'users') {
          const guid = secrets.subject
          await page.getByLabel('Account ID').fill(guid)
          await page.getByText('Find account', { exact: true }).click()
          await expect(page.getByText(email('librarian'), { exact: true })).toBeVisible()
          record('Lookup by actual Librarian account ID')
          await page.getByLabel('Replacement staff role').selectOption('Security Staff')
          for (const name of ['Replace role', 'Deactivate account']) {
            await page.getByRole('button', { name, exact: true }).click()
            await page.getByRole('button', { name: 'Cancel' }).click()
            await expect(page.getByRole('dialog')).toBeHidden()
            const unchanged = await page.request.get('/api/admin/accounts/' + guid)
            check(unchanged.status() === 200)
            const data = await unchanged.json()
            check(data.active && data.role === 'Librarian')
            record(name + ' dialog, cancellation and unchanged readback')
          }
        }
        if (key === 'timetable' && account === 'admin') {
          await page.getByLabel('Term code').fill('DEMO-V1')
          await page.getByText('Search offerings').click()
          for (const name of ['DEMO101', 'DEMO102'])
            await expect(page.getByRole('cell', { name })).toBeVisible()
          record('Offerings returned from DEMO-V1')
        }
        if (key === 'timetable' && account !== 'admin') {
          await expect(page.getByText('Class calendar')).toBeVisible()
          for (const name of ['DEMO101', 'DEMO102'])
            await expect(page.getByRole('cell', { name })).toBeVisible()
          await page.getByRole('combobox', { name: 'View', exact: true }).selectOption('Day')
          await page.getByLabel('Date', { exact: true }).fill(secrets.classDay)
          await expect(page.locator('article').first()).toBeVisible()
          await page.getByLabel('Date', { exact: true }).fill('2020-01-01')
          await expect(page.getByText('No scheduled classes for this period')).toBeVisible()
          record('Two courses, seeded session and empty calendar day')
        }
        if (key === 'attendance' && ['student', 'teacher'].includes(account)) {
          if (account === 'teacher')
            await page.getByRole('combobox', { name: 'Class session' }).selectOption({ index: 1 })
          await expect(page.getByText('No matching records')).toBeVisible()
          record('Empty recorded marks, no inference about attendance')
        }
        if (key === 'notifications' && account === 'student') {
          await expect(page.getByText('No attendance notices')).toBeVisible()
          record('Student notice empty state')
        }
        if (key === 'settings') {
          await page.getByText('Check again').click()
          await expect(page.getByRole('status')).toContainText('Healthy')
          await expect(page.getByText('Unknown', { exact: true })).toHaveCount(2)
          record('Health and readiness confirmed. Hardware status unknown')
        }
        if (await page.locator('.guide-layout').count()) {
          stage = 'guide ' + key
          const b = page.locator('.guide-layout button').last()
          const label = await b.innerText()
          await b.click()
          await expect(page.locator('.guide-detail h3')).toHaveText(label)
          await expect(page.locator('.guide-detail .blocked')).toBeVisible()
          await expect.poll(() => new URL(page.url()).searchParams.get('topic')).toBe(label)
          record('Availability guide only: ' + key)
        }
        record('Opened ' + url)
      }
      stage = 'recovering interrupted account status'
      await page.route('**/api/auth/status', (r) => r.abort())
      await page.goto('/' + account + '/activity')
      await expect(page.getByRole('alert')).toBeVisible()
      await page.unroute('**/api/auth/status')
      await page.getByText('Retry', { exact: true }).click()
      await expect(page.getByText(/Last sign-in/)).toBeVisible()
      record('Interrupted read reports an error and retry recovers')
      for (const other of keys.filter((k) => k !== account)) {
        stage = 'unauthorized ' + other
        await page.goto('/' + other + '/dashboard')
        await expect(page).toHaveURL(base + '/403')
        await expect(heading('Access denied')).toBeVisible()
        await expect(page.locator('.metric')).toHaveCount(0)
        record('Direct dashboard denied: ' + other)
      }
      stage = 'server authorization'
      const denied =
        account === 'admin' ? '/api/attendance/mine' : '/api/admin/accounts/' + current.id
      check((await page.request.get(denied)).status() === 403)
      record('Server denial 403 on a forbidden resource')
      await page.getByText('Back to dashboard').click()
      stage = 'logout'
      await logout()
      record('Logout and anonymous 401')
      stage = 'role switch'
      const next = keys[(keys.indexOf(account) + 1) % keys.length]
      const changed = await login(next)
      check(changed.id !== current.id)
      await expect(page.locator('.sidebar a[href^="/' + account + '/"]')).toHaveCount(0)
      await page.goto('/' + account + '/dashboard')
      await expect(page).toHaveURL(base + '/403')
      await page.getByText('Back to dashboard').click()
      await logout()
      record('Same-context switch to ' + next + ' denies prior dashboard')
    }
    stage = 'network and page integrity'
    check(!errors && !unexpected.length && !badRequests)
    record('No unexpected page, network or write errors')
  } catch (failure) {
    // Keep sensitive values and Playwright call arguments out of evidence.
    const line = failure.stack?.match(/roles\.cjs:(\d+):/)?.[1]
    record(stage, 'Failed')
    console.log(browserName, scope, 'failed at', stage, 'line', line ?? 'unknown')
  } finally {
    await context.close()
  }
}
async function run() {
  const api = process.env.UNIPASS_API_ORIGIN
  check(/^http:\/\/127\.0\.0\.1:\d+$/.test(api) && process.env.UNIPASS_ROLE_LAB === 'enabled')
  const secrets = JSON.parse(fs.readFileSync(0, 'utf8'))
  const authenticated = Object.keys(secrets).length > 0
  if (authenticated)
    check(keys.every((k) => typeof secrets[k] === 'string') && secrets.subject && secrets.classDay)
  file = path.join('.isolated', 'roles', authenticated ? 'signed.json' : 'public.json')
  const { preview } = await import('vite')
  const server = await preview({
    logLevel: 'silent',
    preview: { host: '127.0.0.1', port: 4196, strictPort: true },
  })
  try {
    for (const [engine, channel, title] of [
      [chromium, 'chrome', 'Chromium (Chrome)'],
      [firefox, undefined, 'Firefox'],
      [chromium, 'msedge', 'Edge'],
    ]) {
      browserName = title
      const browser = await engine.launch({ channel })
      try {
        console.log(title, browser.version())
        for (const account of authenticated ? keys : ['']) {
          await assertions(browser, 'http://127.0.0.1:4196', account, secrets)
        }
      } finally {
        await browser.close()
      }
    }
  } finally {
    await server.close()
  }
  const failures = output.filter((x) => x.result === 'Failed')
  console.log(output.length - failures.length, 'checks passed,', failures.length, 'failed')
  if (failures.length) process.exitCode = 1
}
run().catch(() => {
  console.error('Browser launcher stopped. Check the local build and browser installation.')
  process.exitCode = 1
})
