// A deliberately small stdio MCP server. The only data source is this public glossary.
import { readFileSync } from 'node:fs'
import { createInterface } from 'node:readline'

const glossary = JSON.parse(readFileSync(new URL('./glossary.json', import.meta.url), 'utf8'))
const tool = {
  name: 'lookup', description: 'Look up an exact workshop term; return definition and source.',
  inputSchema: { type: 'object', properties: { term: { type: 'string' } }, required: ['term'], additionalProperties: false },
  annotations: { readOnlyHint: true },
}
for await (const line of createInterface({ input: process.stdin })) {
  let id = null
  try {
    const req = JSON.parse(line)
    if (req.id === undefined) continue // notifications do not receive replies
    id = req.id
    let result
    switch (req.method) {
      case 'initialize':
        result = { protocolVersion: '2025-06-18', capabilities: { tools: {} }, serverInfo: { name: 'workshop-glossary', version: '1' } }; break
      case 'ping': result = {}; break
      case 'tools/list': result = { tools: [tool] }; break
      case 'tools/call': {
        const key = String(req.params?.arguments?.term ?? '').trim().toLowerCase()
        const found = req.params?.name === 'lookup' && Object.hasOwn(glossary, key)
        result = { isError: !found, content: [{ type: 'text', text: found ? JSON.stringify(glossary[key]) : 'No glossary entry.' }] }; break
      }
      default: console.log(JSON.stringify({ jsonrpc: '2.0', id, error: { code: -32601, message: 'Method not found' } })); continue
    }
    console.log(JSON.stringify({ jsonrpc: '2.0', id, result }))
  } catch { console.log(JSON.stringify({ jsonrpc: '2.0', id, error: { code: -32700, message: 'Invalid request' } })) }
}
