// A reserved, network-disabled WebView origin. No query or storage flag can turn a live session into a demo.
export const offlineDemo = window.location.origin === 'https://demo.unipass.invalid'
const enabled = new Set([
  'apply',
  'review',
  'file',
  'answer',
  'read',
  'broadcast',
  'book',
  'copy',
  'lend',
  'return',
  'visit',
  'authorize-visit',
  'enter',
  'exit',
  'cancel',
])
export function demoTask(endpoint: string) {
  return !offlineDemo || enabled.has(endpoint)
}
