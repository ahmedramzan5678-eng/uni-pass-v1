// Build a standalone, local-only copy for reviewing the same sample journeys on a computer.
// No output from this script is read by the live site or Android packaging task.
const path = require('node:path')
const fs = require('node:fs/promises')
const assert = require('node:assert/strict')
const { createHash } = require('node:crypto')
;(async () => {
  const { build } = await import('vite')
  let demoOnly = false
  const result = await build({
    logLevel: 'error',
    plugins: [
      {
        name: 'unipass-sample-only',
        enforce: 'pre',
        transform(code, id) {
          if (id.endsWith('/src/main.tsx')) return code.replaceAll('BrowserRouter', 'HashRouter')
          if (id.endsWith('/src/app/Shell.tsx')) return code.replace('Sign out', 'Switch role')
          if (id.endsWith('/src/demo/mode.ts')) {
            const expression = "window.location.origin === 'https://demo.unipass.invalid'"
            assert.ok(code.includes(expression))
            demoOnly = true
            return code.replace(expression, 'true')
          }
        },
      },
    ],
    build: {
      write: false,
      assetsInlineLimit: 10000000,
      cssCodeSplit: false,
      modulePreload: false,
      rolldownOptions: { output: { codeSplitting: false } },
    },
  })
  const { output } = Array.isArray(result) ? result[0] : result
  const chunks = output.filter((x) => x.type === 'chunk')
  assert.equal(chunks.length, 1)
  let js = chunks[0].code.replace(/<\/script/gi, '<\\/script')
  for (const file of output.filter((x) => x.fileName.endsWith('.png'))) {
    js = js.replaceAll(
      '/' + file.fileName,
      'data:image/png;base64,' + Buffer.from(file.source).toString('base64'),
    )
  }
  const licences = await Promise.all(
    ['@fontsource-variable/inter', '@fontsource/noto-sans-arabic'].map((name) =>
      fs.readFile(path.resolve(__dirname, '../node_modules', name, 'LICENSE'), 'utf8'),
    ),
  )
  const styles = output
    .filter((x) => x.fileName.endsWith('.css'))
    .map((x) => x.source)
    .join('\n')
  assert.ok(styles.length)
  assert.ok(demoOnly)
  const hash = createHash('sha256').update(js).digest('base64')
  const policy =
    "default-src 'none'; connect-src 'none'; script-src 'sha256-" +
    hash +
    "'; style-src 'unsafe-inline'; font-src data:; img-src data:; frame-src 'none'; form-action 'none'; base-uri 'none'"
  const html =
    '<!doctype html><html lang="en"><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="' +
    policy +
    '"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="theme-color" content="#000000"><title>UniPass · Offline demo</title><style>' +
    styles +
    '</style></head><body><div id="root"></div><script type="module">' +
    js +
    '</script><!-- ' +
    licences.join('\n').replaceAll('--', '- -') +
    ' --></body></html>'
  const filename = path.resolve(__dirname, '../build/UniPass-Offline-1.3.0.html')
  await fs.mkdir(path.dirname(filename), { recursive: true })
  await fs.writeFile(filename, html)
  console.log('Created', filename, Buffer.byteLength(html), 'bytes')
})().catch((err) => {
  console.error(err)
  process.exitCode = 1
})
