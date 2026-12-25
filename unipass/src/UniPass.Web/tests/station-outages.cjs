/* global document, window */
const { chromium } = require('playwright-core')
const path = require('node:path')
const { randomUUID, randomBytes } = require('node:crypto')
const assert = require('node:assert/strict')
const root = path.resolve(__dirname, '../../UniPass.Api/wwwroot')
const base = 'https://station.example.invalid'
;(async () => {
  const browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH || undefined })
  try {
    const context = await browser.newContext({ viewport: { width: 390, height: 780 } })
    const p = await context.newPage()
    const errors = []
    p.on('pageerror', (e) => errors.push(e.message))
    p.setDefaultTimeout(9000)
    let calls = 0,
      finish
    const delayed = new Promise((r) => {
      finish = r
    })
    const ticket = randomUUID()
    const key = () => randomBytes(32).toString('hex').toUpperCase()
    await p.route('**/*', async (r) => {
      const url = new URL(r.request().url())
      if (url.origin === base && /^\/station\.(html|css|js)$/.test(url.pathname))
        return r.fulfill({ path: path.join(root, url.pathname) })
      if (url.origin === base && url.pathname.endsWith('/scan')) {
        calls++
        await delayed
        return r
          .fulfill({ json: { correlationId: ticket, nextCredential: key(), mode: 'DEMO MODE' } })
          .catch(() => {})
      }
      errors.push('unexpected request')
      return r.abort()
    })
    await p.addInitScript(() => {
      Object.defineProperty(navigator, 'mediaDevices', {
        value: {
          getUserMedia: async () => {
            const canvas = document.createElement('canvas')
            const track = canvas.captureStream(5)
            window.track = track
            if (window.delay)
              await new Promise((r) => {
                window.release = r
              })
            canvas.getContext('2d').fillRect(0, 0, 100, 100)
            return track
          },
        },
      })
    })
    const status = async (s) => p.locator('#message').filter({ hasText: s }).waitFor()
    await p.goto(base + '/station.html')
    await p.evaluate(() => {
      window.delay = true
    })
    await p.click('#start')
    await p.waitForFunction(() => !!window.release)
    await context.setOffline(true)
    await status('Offline')
    await p.evaluate(() => window.release())
    await p.waitForFunction(() => !window.track.active)
    assert.ok(await p.isDisabled('#submit'))
    await context.setOffline(false)
    await p.evaluate(() => {
      window.delay = false
    })
    await p.click('#start')
    await status('Camera ready')
    await context.setOffline(true)
    await status('Offline')
    assert.equal(await p.evaluate(() => window.track.active), false)
    assert.ok(await p.isDisabled('#submit'))
    await context.setOffline(false)
    await p.click('#readerLink')
    await status('No physical reader')
    await p.waitForFunction(() => navigator.onLine)
    await p.fill('#device', randomUUID())
    await p.fill('#key', key())
    await p.fill('#card', 'DEMO-0001')
    await p.fill('#session', '1')
    const started = p.waitForRequest('**/scan')
    await p.click('#submit')
    await started
    await p.evaluate(() => document.querySelector('form').requestSubmit())
    await context.setOffline(true)
    await status('Check the official record')
    assert.ok(await p.isDisabled('#submit'))
    await context.setOffline(false)
    await p.click('#reset')
    finish()
    await p.waitForTimeout(350)
    assert.equal(calls, 1)
    assert.equal(await p.inputValue('#key'), '')
    assert.equal(await p.textContent('#ticket'), '')
    assert.deepEqual(errors, [])
    console.log(
      'Station passed delayed permission, preview disconnect, interrupted scan, duplicate prevention, reset and late reply checks',
    )
  } finally {
    await browser.close()
  }
})().catch((e) => {
  console.error(e)
  process.exitCode = 1
})
