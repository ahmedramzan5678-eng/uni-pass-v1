// The process only gets temporary fixture values. Never pass them to Vite's client.
const { spawnSync } = require('node:child_process')
const args = process.argv.slice(2)
if (args[0] === 'probe') {
  fetch(process.env.UNIPASS_API_ORIGIN + '/api/health/ready').then((res) => {
    console.log('Isolated health', res.status)
    process.exitCode = res.ok ? 0 : 1
  })
} else {
  const child = spawnSync(
    process.execPath,
    ['node_modules/@playwright/test/cli.js', 'test', ...args],
    { stdio: 'inherit' },
  )
  process.exitCode = child.status ?? 1
}
