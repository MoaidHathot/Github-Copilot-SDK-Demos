// Normalize this recording's WebVTT cues to AXII's public practice source format.
import { readFile, mkdir, writeFile } from 'node:fs/promises'
const vtt = await readFile(new URL('./fosdem-4072.vtt', import.meta.url), 'utf8')
const rows = vtt.trim().split(/\r?\n\s*\r?\n/).flatMap(block => {
  const lines = block.split(/\r?\n/), i = lines.findIndex(l => l.includes(' --> '))
  if (i < 0) return []
  const start = lines[i].split(' --> ')[0].split(':').reduce((n, part) => n * 60 + Number(part), 0)
  return [{ startSec: Math.floor(start), text: lines.slice(i + 1).join(' ') }]
})
const out = new URL('../.workshop/media/', import.meta.url)
await mkdir(out, { recursive: true })
await writeFile(new URL('rows.json', out), JSON.stringify({ rows }))
console.log(`Prepared ${rows.length} public caption rows in .workshop/media/rows.json`)
