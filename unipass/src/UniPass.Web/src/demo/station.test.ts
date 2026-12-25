import { expect, it, vi } from 'vitest'
import { SampleStation } from './station'
it('requires both steps and records exactly once', () => {
  const commit = vi.fn(),
    s = new SampleStation(commit)
  s.verify(1, true)
  s.scan(5)
  expect(commit).not.toHaveBeenCalled()
  s.scan(500)
  expect(s.seconds(1005)).toBe(89)
  s.verify(1006, true)
  s.verify(1007, true)
  s.scan(1008)
  expect(commit).toHaveBeenCalledOnce()
  expect(s.view(1009)).toBe('recorded')
})
it('discards a pending scan after suspension or expiry', () => {
  const commit = vi.fn(),
    s = new SampleStation(commit)
  s.scan(0)
  s.suspend(true)
  s.verify(2, true)
  s.suspend(false)
  s.verify(3, true)
  s.scan(100)
  s.verify(90100, true)
  expect(s.view(90100)).toBe('expired')
  expect(commit).not.toHaveBeenCalled()
})
it('routes five failed attempts for review', () => {
  const commit = vi.fn(),
    s = new SampleStation(commit)
  for (let i = 0; i < 5; i++) {
    s.scan(i)
    s.verify(i, false)
  }
  s.scan(10)
  s.verify(11, true)
  expect(s.view(12)).toBe('review')
  expect(commit).not.toHaveBeenCalled()
})
