import { writeFileSync, mkdirSync } from 'node:fs'
import { dirname, basename } from 'node:path'
import type { Reporter, TestCase, TestResult, FullResult } from '@playwright/test/reporter'

// Whitelist only static case identifiers. Errors and snapshots can contain form values.
export default class Results implements Reporter {
  private results: object[] = []
  constructor(private options: { outputFile: string }) {}
  onTestEnd(test: TestCase, result: TestResult) {
    const row = {
      project: test.parent.project()?.name,
      title: test.title,
      file: basename(test.location.file),
      line: test.location.line,
      status: result.status,
      duration: result.duration,
      fault: result.error?.stack?.match(/(?:spec|support)\.ts:\d+:\d+/)?.[0],
      controls: test.annotations.filter((a) => a.type === 'control').map((a) => a.description),
    }
    this.results.push(row)
    console.log(row.file, row.line, row.status, row.fault ?? '')
    this.save('running')
  }
  onEnd(result: FullResult) {
    this.save(result.status)
  }
  private save(status: string) {
    mkdirSync(dirname(this.options.outputFile), { recursive: true })
    writeFileSync(
      this.options.outputFile,
      JSON.stringify({ status, results: this.results }, null, 2),
    )
  }
}
