/* global window, history, PopStateEvent, document, innerWidth */
// Run after npm run build. Use CHROMIUM_PATH for a system browser or installed Playwright Chromium.
const { chromium } = require('playwright-core')
const path = require('node:path')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const standalone = process.env.STANDALONE === '1'
const local = require('node:url').pathToFileURL(
  path.resolve(__dirname, '../build/UniPass-Offline-1.4.0.html'),
).href
const dist = path.resolve(__dirname, '../dist')
const origin = 'https://demo.unipass.invalid'
const flows = {
  Student:
    'dashboard profile timetable attendance leave library complaints notifications account activity',
  Administrator:
    'dashboard users students teachers timetable attendance leave library visitors complaints reports audit settings profile notifications account activity',
  Teacher: 'dashboard timetable attendance students profile leave notifications account activity',
  Librarian:
    'dashboard books inventory borrowing returns overdue profile notifications account activity',
  'Security Staff':
    'dashboard registration visitors entry attendance profile notifications account activity',
}
const prefixes = {
  Student: 'student',
  Administrator: 'admin',
  Teacher: 'teacher',
  Librarian: 'librarian',
  'Security Staff': 'security',
}
;(async () => {
  const b = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH || undefined })
  const failures = []
  try {
    const ctx = await b.newContext({ viewport: { width: 390, height: 780 }, colorScheme: 'dark' })
    const p = await ctx.newPage()
    p.setDefaultTimeout(12000)
    p.on('pageerror', (e) => failures.push(e.message))
    p.on('console', (m) => {
      if (m.type() === 'error') failures.push(m.text().slice(0, 170))
    })
    await p.route('**/*', async (route) => {
      const u = new URL(route.request().url())
      if (standalone && u.href === local && route.request().isNavigationRequest())
        return route.continue()
      if (
        standalone ||
        u.origin !== origin ||
        u.pathname.startsWith('/api/') ||
        (!route.request().isNavigationRequest() && !/^\/assets\/[a-zA-Z0-9_.-]+$/.test(u.pathname))
      ) {
        failures.push(u.pathname)
        return route.abort()
      }
      const file = path.join(
        dist,
        route.request().isNavigationRequest() ? 'index.html' : u.pathname,
      )
      if (!fs.existsSync(file)) {
        failures.push(file)
        return route.abort()
      }
      await route.fulfill({
        path: file,
        headers: {
          'content-security-policy':
            "default-src 'none'; connect-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'",
        },
      })
    })
    const select = async (role) => {
      if (!(await p.getByText('Explore campus', { exact: true }).isVisible())) {
        await p.evaluate(() => window.dispatchEvent(new Event('unipass-demo-switch')))
      }
      await p.getByRole('button', { name: new RegExp('^' + role) }).click()
      await p.waitForURL('**/' + prefixes[role] + '/dashboard')
      await p.locator('#content h1').first().waitFor({ state: 'attached' })
    }
    const go = async (role, key) => {
      await p.evaluate(
        (to) => {
          history.pushState({}, '', to)
          window.dispatchEvent(new PopStateEvent('popstate'))
        },
        (standalone ? '#/' : '/') + prefixes[role] + '/' + key,
      )
      await p.locator('#content h1').first().waitFor({ state: 'attached' })
      await p.waitForTimeout(135)
      assert.equal(
        standalone ? new URL(p.url()).hash.slice(1) : new URL(p.url()).pathname,
        '/' + prefixes[role] + '/' + key,
      )
      if (process.env.UNIPASS_AXE === '1') {
        const { AxeBuilder } = require('@axe-core/playwright')
        const report = await new AxeBuilder({ page: p })
          .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
          .analyze()
        for (const issue of report.violations) {
          console.log(
            role,
            key,
            issue.id,
            issue.nodes[0].html.slice(0, 120),
            issue.nodes[0].failureSummary,
          )
          failures.push([role, key, issue.id])
        }
      }
      if (await p.locator('[role=alert]').count())
        failures.push([role, key, await p.locator('[role=alert]').allTextContents()])
      if (await p.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1))
        failures.push([role, key, 'overflow'])
    }
    if (process.env.TAP) {
      const mode = process.env.TAP
      await p.addInitScript((method) => {
        let pending = method
        window.UniPassTap = {
          take() {
            const v = pending
            pending = null
            return v
          },
        }
      }, mode)
    }
    await p.goto(standalone ? local : origin + '/login')
    await p.getByText('Explore campus', { exact: true }).waitFor()
    const shot = async (name) => {
      if (process.env.SHOTS)
        await p.screenshot({ path: path.join(process.env.SHOTS, name + '.png') })
    }
    if (process.env.TAP) {
      const mode = process.env.TAP
      if (['QR', 'NFC'].includes(mode)) {
        await p
          .getByText(mode + ' + face check · CS-204 marked Present.', { exact: false })
          .waitFor()
        await select('Student')
        await go('Student', 'notifications')
        assert.equal(
          await p
            .getByText('CS-204 · Present · ' + mode + ' + face check', { exact: true })
            .count(),
          1,
        )
        await select('Administrator')
        await go('Administrator', 'attendance')
        await p.getByText(/Present recorded once/).waitFor()
        assert.equal(await p.getByRole('button', { name: 'Scan sample card' }).count(), 0)
        await select('Student')
        await go('Student', 'notifications')
        assert.equal(
          await p
            .getByText('CS-204 · Present · ' + mode + ' + face check', { exact: true })
            .count(),
          1,
        )
      } else {
        await select('Administrator')
        await go('Administrator', 'attendance')
        await p.getByText('Scan sample card', { exact: true }).waitFor()
      }
      assert.deepEqual(failures, [])
      console.log('Tap receipt test passed', mode)
      return
    }
    await shot('roles')
    let checked = 0
    for (const [role, keys] of Object.entries(flows)) {
      await select(role)
      for (const key of keys.split(' ')) {
        await go(role, key)
        checked++
        if (key === 'dashboard') await shot(prefixes[role])
        if (role === 'Student' && key === 'dashboard') {
          await p.getByRole('button', { name: 'My Pass', exact: true }).click()
          await p.getByText('Flip card').click()
          await p.getByText('Sample · No access').waitFor()
          await p.keyboard.press('Escape')
        }
      }
      console.log(role, 'routes checked')
    }
    await select('Administrator')
    await go('Administrator', 'attendance')
    const press = (name) => p.getByRole('button', { name, exact: true }).click()
    await press('Suspend sample card')
    await press('Reactivate sample card')
    await press('Scan sample card')
    await press('Simulate mismatch')
    await press('Scan sample card')
    await press('Simulate match')
    await p.getByText(/Present recorded once/).waitFor()
    await select('Student')
    await go('Student', 'notifications')
    await p.getByText('CS-204 · Present · RFID simulation', { exact: true }).waitFor()
    await go('Student', 'activity')
    await p.getByText('Signed in', { exact: true }).first().waitFor()
    console.log('RFID simulator, student notification and account history passed')
    async function submit(action, values) {
      await p.getByLabel('Campus action').selectOption({ label: action })
      const form = p.getByRole('form', { name: action })
      for (const [name, value] of Object.entries(values)) {
        const input = form.locator('[name="' + name + '"]')
        if ((await input.evaluate((el) => el.tagName)) === 'SELECT')
          await input.selectOption({ label: value })
        else await input.fill(value)
      }
      await form.getByRole('button', { name: action, exact: true }).click()
      await p
        .getByText(/Saved in demo/)
        .first()
        .waitFor()
      return (
        await p
          .getByText(/Saved in demo/)
          .first()
          .innerText()
      )
        .split(' · ')
        .pop()
    }
    await select('Student')
    await go('Student', 'leave')
    const id = await submit('Apply for leave', {
      kind: 'Medical',
      start: '2027-09-01',
      end: '2027-09-02',
      reason: 'Sample visit',
    })
    await select('Administrator')
    await go('Administrator', 'leave')
    await submit('Review leave', { id, status: 'Approved', decision: 'Sample approval' })
    await select('Student')
    await go('Student', 'leave')
    await p.getByText('Status · Approved', { exact: true }).first().waitFor()
    await go('Student', 'notifications')
    await p.getByText('Student · Medical · Approved', { exact: true }).first().waitFor()
    await go('Student', 'complaints')
    const sampleText = 'کتاب دستیاب نہیں ہے'
    const complaint = await submit('Submit complaint', {
      category: 'Library',
      subject: 'Catalogue issue',
      details: sampleText,
    })
    await select('Administrator')
    await go('Administrator', 'complaints')
    await submit('Respond to complaint', {
      id: complaint,
      message: 'Catalogue updated',
      resolve: 'Resolved',
    })
    await go('Administrator', 'reports')
    await p.getByLabel('Record type').selectOption('cases')
    await p.getByText('Catalogue issue').first().waitFor()
    await p.getByRole('button', { name: 'Show filtered totals' }).click()
    await p.locator('.report-totals').waitFor()
    await p.evaluate(() => {
      window.UniPassFiles = {
        save: (name, bytes) => {
          window.bundle = { name, bytes }
          return true
        },
      }
    })
    for (const ext of ['csv', 'xlsx', 'pdf']) {
      await p.evaluate(() => {
        window.bundle = null
      })
      await p.getByRole('button', { name: 'Export filtered ' + ext.toUpperCase() }).click()
      await p.waitForFunction(() => !!window.bundle)
      const file = await p.evaluate(() => window.bundle)
      assert.ok(file.name.endsWith('.' + ext))
      const bytes = Buffer.from(file.bytes, 'base64')
      if (ext === 'csv') assert.ok(bytes.toString().includes(sampleText))
      if (ext === 'xlsx')
        assert.ok(
          Buffer.from(require('fflate').unzipSync(bytes)['xl/worksheets/sheet1.xml'])
            .toString()
            .includes(sampleText),
        )
      if (ext === 'pdf') {
        assert.ok((await require('pdf-lib').PDFDocument.load(bytes)).getPageCount() > 0)
        assert.ok(bytes.includes(Buffer.from('/Image')))
        if (process.env.SHOTS) fs.writeFileSync(path.join(process.env.SHOTS, 'report.pdf'), bytes)
      }
    }
    console.log('Three report formats checked, including Urdu')
    await go('Administrator', 'notifications')
    await submit('Send announcement', { role: 'Student', message: 'Read in the student inbox' })
    await select('Student')
    await go('Student', 'notifications')
    await p.getByText('Read in the student inbox', { exact: true }).first().waitFor()
    await go('Student', 'complaints')
    await p.getByText('Status · Resolved', { exact: true }).first().waitFor()
    await select('Librarian')
    await go('Librarian', 'borrowing')
    const loan = await submit('Issue loan', {
      barcode: 'LIB-002',
      institutionalId: 'DEMO-CS-001',
      due: '2030-01-02T12:00',
    })
    await submit('Return copy', { id: loan })
    await select('Security Staff')
    await go('Security Staff', 'registration')
    const visit = await submit('Register visitor', {
      visitor: 'Visitor Demo',
      host: 'Demo Office',
      purpose: 'Sample meeting',
      until: '2030-06-01T13:00',
    })
    await select('Administrator')
    await go('Administrator', 'visitors')
    await submit('Review visit', { id: visit, status: 'Approved', decision: 'Sample clearance' })
    await select('Security Staff')
    await go('Security Staff', 'entry')
    await submit('Record entry', { id: visit })
    await submit('Record exit', { id: visit })
    await p.getByText('Status · Exited', { exact: true }).first().waitFor()
    console.log(checked, 'routes and cross-role workflows complete')
    assert.deepEqual(failures, [])
  } catch (e) {
    console.log(failures.slice(0, 8))
    throw e
  } finally {
    await b.close()
  }
})().catch((e) => {
  console.error(e)
  process.exitCode = 1
})
