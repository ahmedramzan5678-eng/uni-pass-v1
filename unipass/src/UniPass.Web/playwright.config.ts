import { defineConfig } from '@playwright/test'
// Each parallel local run gets an independent fixture, browser origin and report.
const lane = process.env.UP_BROWSER_LANE
const port = lane === 'Edge' ? 5174 : lane === 'Firefox' ? 5175 : 5173
const baseURL = 'http://127.0.0.1:' + port
const dir = port === 5173 ? 'test-results' : 'test-results-' + port
export default defineConfig({
  testDir: 'tests',
  timeout: 90000,
  workers: 1,
  // Failure snapshots can include live form values. Keep only the result metadata.
  preserveOutput: 'never',
  outputDir: dir,
  reporter: [['./tests/results.ts', { outputFile: dir + '/summary.json' }]],
  use: { actionTimeout: 15000, baseURL, trace: 'off', screenshot: 'off', video: 'off' },
  projects: [
    { name: 'Chrome', use: { channel: 'chrome' } },
    { name: 'Edge', use: { channel: 'msedge' } },
    { name: 'Firefox', use: { browserName: 'firefox' } },
  ],
  webServer: {
    command:
      'node node_modules/vite/bin/vite.js ' +
      (process.env.UP_BUILT_UI === 'yes' ? 'preview ' : '') +
      '--port ' +
      port,
    url: baseURL,
    reuseExistingServer: false,
    timeout: 90000,
  },
})
