// A finite-state simulator for one fictional card and a single sample class.
export class SampleStation {
  private until = 0
  private rejected = 0
  private suspended = false
  private recorded = false
  constructor(private readonly onPresent: () => void) {}

  view(now: number) {
    if (this.recorded) return 'recorded'
    if (this.rejected >= 5) return 'review'
    if (this.suspended) return 'suspended'
    if (!this.until) return this.rejected ? 'retry' : 'ready'
    return now >= this.until ? 'expired' : 'waiting'
  }
  seconds(now: number) {
    return Math.max(0, Math.ceil((this.until - now) / 1000))
  }
  scan(now: number) {
    if (['ready', 'retry', 'expired'].includes(this.view(now))) this.until = now + 90000
  }
  suspend(value: boolean) {
    this.suspended = value
    this.until = 0
  }
  verify(now: number, matched: boolean) {
    if (this.view(now) !== 'waiting') return
    this.until = 0
    if (!matched) {
      this.rejected++
      return
    }
    this.recorded = true
    this.onPresent()
  }
}
