import fontUrl from '@fontsource/noto-sans-arabic/files/noto-sans-arabic-arabic-400-normal.woff2?url'

// Use the device shaping engine for connected Urdu and Arabic letters. Canvas renders
// these runs visually. The CSV and XLSX versions retain the original Unicode text.
let loading: Promise<FontFace> | undefined
export async function shapeArabic(text: string) {
  if (
    !/\p{Script=Arabic}/u.test(text) ||
    /[^\u0020-\u007e\u00a0-\u00ff\u0600-\u06ff\u0750-\u077f\u08a0-\u08ff\u2000-\u206f]/u.test(text)
  )
    throw Error('Use XLSX for this script')
  loading ??= new FontFace('UniPassArabic', 'url("' + fontUrl + '")').load().catch((err) => {
    loading = undefined
    throw err
  })
  document.fonts.add(await loading)
  const canvas = document.createElement('canvas')
  const scale = 3
  canvas.width = 397 * scale
  canvas.height = 22 * scale
  const c = canvas.getContext('2d')
  if (!c) throw Error('No drawing context')
  c.scale(scale, scale)
  c.font = '10px UniPassArabic, sans-serif'
  c.fillStyle = '#0f2b4f'
  const rtl = /\p{Script=Arabic}/u.test(text.match(/\p{Letter}/u)?.[0] ?? '')
  c.direction = rtl ? 'rtl' : 'ltr'
  c.textAlign = 'start'
  const lines: string[] = []
  let part = ''
  for (const { segment } of new Intl.Segmenter('ur', { granularity: 'grapheme' }).segment(text)) {
    if (part && c.measureText(part + segment).width > 388) {
      const split = part.lastIndexOf(' ')
      if (split > 0) {
        lines.push(part.slice(0, split))
        part = part.slice(split + 1)
      } else {
        lines.push(part)
        part = ''
      }
    }
    part += segment
  }
  lines.push(part)
  return lines.map((line) => {
    c.clearRect(0, 0, 397, 22)
    c.fillText(line, rtl ? 393 : 4, 14, 389)
    return canvas.toDataURL('image/png')
  })
}
