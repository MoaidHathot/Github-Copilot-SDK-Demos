// Public practice only: a loopback HTTP MCP server shaped like the Work IQ fetch tool.
import { createServer } from 'node:http'

const tool = { name: 'fetch', description: 'Read one relative calendar path', annotations: { readOnlyHint: true },
  inputSchema: { type: 'object', properties: { entityUrls: { type: 'array', items: { type: 'string' } }, query: { type: 'string' } }, required: ['entityUrls'] } }
const server = createServer(async (req, res) => {
  if (req.method !== 'POST' || req.url !== '/mcp') { res.writeHead(405).end(); return }
  try {
    let body = ''; for await (const part of req) body += part
    const { id, method, params } = JSON.parse(body)
    if (id == null) { res.writeHead(202).end(); return }
    let result
    if (method === 'initialize') result = { protocolVersion: '2025-06-18', capabilities: { tools: {} }, serverInfo: { name: 'synthetic-calendar', version: '1' } }
    else if (method === 'tools/list') result = { tools: [tool, { name: 'get_schema', description: 'Describe the practice calendar data', annotations: { readOnlyHint: true }, inputSchema: { type: 'object', properties: {} } }] }
    else if (method === 'ping') result = {}
    else if (method === 'tools/call' && params.name === 'get_schema') result = { content: [{ type: 'text', text: 'Practice calendar events contain subject, start, end, isAllDay and isCancelled. Use the calendar window supplied by the app.' }] }
    else if (method === 'tools/call' && params.name === 'fetch') {
      const path = new URL(params.arguments.entityUrls[0], 'https://fixture.invalid')
      if (path.pathname !== '/me/calendarView') throw Error('Only the calendar is available.')
      const midnight = Date.parse(path.searchParams.get('startDateTime'))
      const time = minutes => ({ dateTime: new Date(midnight + minutes * 60000).toISOString().slice(0, -1), timeZone: 'UTC' })
      const value = ['Workshop planning', 'Design review'].map((subject, i) => ({ subject, start: time(540+i*90), end: time(570+i*90), isAllDay: false, isCancelled: false }))
      const data = { results: [{ data: { value }, statusCode: 200 }] }
      result = { content: [{ type: 'text', text: JSON.stringify(data) }], structuredContent: data }
    } else { res.writeHead(200, { 'content-type':'application/json' }).end(JSON.stringify({ jsonrpc:'2.0', id, error:{ code:-32601, message:'Unknown method' } })); return }
    res.writeHead(200, { 'content-type':'application/json' }).end(JSON.stringify({ jsonrpc:'2.0', id, result }))
  } catch { res.writeHead(400).end('Invalid fixture request') }
})
server.listen(Number(process.env.WORKSHOP_PRACTICE_PORT ?? 4625), '127.0.0.1', () => {
  const { port } = server.address(); console.log(`Synthetic calendar MCP: http://127.0.0.1:${port}/mcp`); process.send?.({ port })
})
