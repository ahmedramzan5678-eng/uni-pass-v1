import { columns, csv } from './csv'
export type Format = 'csv' | 'pdf' | 'xlsx'
type Data = Parameters<typeof csv>[0]
const esc = (s: string) =>
  s
    .replace(/\p{Cc}/gu, ' ')
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
export async function makeReport(format: Format, title: string, rows: Data) {
  if (!rows.length) throw Error('Empty report')
  if (format === 'csv') return new Blob([csv(rows)], { type: 'text/csv;charset=utf-8' })
  const grid = [columns as readonly string[], ...rows.map((x) => columns.map((k) => x[k] ?? ''))]
  if (format === 'xlsx') {
    const { zipSync, strToU8 } = await import('fflate')
    const cells = grid
      .map(
        (row, i) =>
          '<row r="' +
          (i + 1) +
          '">' +
          row
            .map(
              (v, j) =>
                '<c r="' +
                String.fromCharCode(j + 65) +
                (i + 1) +
                '" t="inlineStr"><is><t xml:space="preserve">' +
                esc(v) +
                '</t></is></c>',
            )
            .join('') +
          '</row>',
      )
      .join('')
    const ns = 'http://schemas.openxmlformats.org/'
    const pack = zipSync({
      '[Content_Types].xml': strToU8(
        '<Types xmlns="' +
          ns +
          'package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>',
      ),
      '_rels/.rels': strToU8(
        '<Relationships xmlns="' +
          ns +
          'package/2006/relationships"><Relationship Id="rId1" Type="' +
          ns +
          'officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>',
      ),
      'xl/workbook.xml': strToU8(
        '<workbook xmlns="' +
          ns +
          'spreadsheetml/2006/main" xmlns:r="' +
          ns +
          'officeDocument/2006/relationships"><sheets><sheet name="UniPass" sheetId="1" r:id="rId1"/></sheets></workbook>',
      ),
      'xl/_rels/workbook.xml.rels': strToU8(
        '<Relationships xmlns="' +
          ns +
          'package/2006/relationships"><Relationship Id="rId1" Type="' +
          ns +
          'officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>',
      ),
      'xl/worksheets/sheet1.xml': strToU8(
        '<worksheet xmlns="' +
          ns +
          'spreadsheetml/2006/main"><cols><col min="1" max="10" width="28" customWidth="1"/></cols><sheetData>' +
          cells +
          '</sheetData></worksheet>',
      ),
    })
    return new Blob([new Uint8Array(pack)], {
      type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    })
  }
  const { PDFDocument, StandardFonts, rgb } = await import('pdf-lib')
  const doc = await PDFDocument.create()
  doc.setTitle('UniPass · ' + title)
  const font = await doc.embedFont(StandardFonts.Helvetica)
  const bold = await doc.embedFont(StandardFonts.HelveticaBold)
  const navy = rgb(0.06, 0.17, 0.31)
  let page = doc.addPage(),
    y = 0
  function heading() {
    y = 781
    page.drawText('UniPass    /    ' + title, { x: 36, y, size: 16, font: bold, color: navy })
    page.drawText(
      rows.length +
        ' filtered records   •   Confidential   •   ' +
        new Date().toISOString().slice(0, 10) +
        '   •   Page ' +
        doc.getPageCount(),
      { x: 36, y: y - 20, size: 10, font, color: navy },
    )
    y -= 48
  }
  heading()
  for (const [index, row] of grid.slice(1).entries()) {
    for (const [k, v] of row.entries()) {
      if (!v) continue
      const cleaned = v.replace(/\s/g, ' ')
      const arabic = /\p{Script=Arabic}/u.test(cleaned)
      const lines: string[] = []
      if (arabic) {
        const { shapeArabic } = await import('./arabic')
        lines.push(...(await shapeArabic(cleaned)))
      } else {
        font.encodeText(cleaned)
        let part = '',
          width = 0
        for (const char of cleaned) {
          const advance = font.widthOfTextAtSize(char, 10)
          if (width + advance > 397) {
            lines.push(part)
            part = ''
            width = 0
          }
          width += advance
          part += char
        }
        lines.push(part)
      }
      for (const [n, line] of lines.entries()) {
        if (y < 48) {
          page = doc.addPage()
          heading()
        }
        if (n === 0)
          page.drawText((k === 0 ? String(index + 1) + '   ' : '') + columns[k], {
            x: 36,
            y,
            size: 10,
            font: bold,
            color: navy,
          })
        if (arabic) {
          const image = await doc.embedPng(line)
          page.drawImage(image, { x: 139, y: y - 8, width: 397, height: 22 })
          y -= 22
        } else {
          page.drawText(line, { x: 139, y, size: 10, font, color: navy })
          y -= 14
        }
      }
    }
    y -= 14
  }
  return new Blob([new Uint8Array(await doc.save())], { type: 'application/pdf' })
}
export async function saveReport(blob: Blob, filename: string, signal?: AbortSignal) {
  signal?.throwIfAborted()
  const bridge = (
    window as Window & { UniPassFiles?: { save: (name: string, content: string) => boolean } }
  ).UniPassFiles
  if (bridge) {
    if (blob.size > 8 * 1024 * 1024) throw Error('Use smaller report')
    const data = await new Promise<string>((resolve, reject) => {
      const reader = new FileReader()
      reader.onerror = reject
      reader.onload = () => resolve(String(reader.result).split(',')[1])
      reader.readAsDataURL(blob)
    })
    signal?.throwIfAborted()
    if (!bridge.save(filename, data)) throw Error('Export unavailable')
  } else {
    const a = document.createElement('a')
    a.href = URL.createObjectURL(blob)
    a.download = filename
    a.click()
    setTimeout(() => URL.revokeObjectURL(a.href), 1000)
  }
}
