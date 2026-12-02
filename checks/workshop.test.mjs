import test from 'node:test'
import assert from 'node:assert/strict'
import { execFileSync, spawn } from 'node:child_process'
import { createServer } from 'node:http'
import { mkdtempSync, rmSync, readFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

const dll = 'agent/bin/Debug/net10.0/Agent.dll'
const env = { ...process.env }
for (const k of Object.keys(env)) if (k.startsWith('AXII_') || k.startsWith('WORKSHOP_')) delete env[k]
const run = (args, vars = {}) => JSON.parse(execFileSync('dotnet', [dll, ...args], { encoding: 'utf8', env: { ...env, ...vars }, stdio: ['ignore', 'pipe', 'pipe'] }))

test('reference passes the C–F lab checkpoints, including rejection and retry exhaustion', () => {
  assert.match(run(['check']), /Passed ALL/)
})
test('calendar preflight computes the next local date without a model or tenant data', () => {
  const out = execFileSync('dotnet', [dll, 'schedule', '--plan'], { encoding: 'utf8',
    env: { ...env, WORKSHOP_TIME_ZONE: 'UTC', WORKIQ_CLIENT_ID: '', WORKIQ_TENANT_ID: '' } })
  const tomorrow = new Date(); tomorrow.setUTCDate(tomorrow.getUTCDate() + 1)
  assert.ok(out.includes(`Tomorrow: ${tomorrow.toISOString().slice(0,10)}`)); assert.match(out, /Time zone: UTC/)
})
test('calendar practice service advertises its catalog and returns the two synthetic meetings over HTTP', async t => {
  const { fork } = await import('node:child_process'); const { once } = await import('node:events')
  const child = fork('checks/calendar-fixture.mjs', [], { execArgv: [], stdio: ['ignore','ignore','pipe','ipc'], env: { ...env, WORKSHOP_PRACTICE_PORT:'0' } })
  const stopped = once(child, 'exit'); t.after(async () => { child.kill(); await stopped })
  const [{port}] = await Promise.race([once(child,'message'),stopped.then(() => { throw Error('Fixture exited before readiness') })])
  const call = async (method,params) => (await (await fetch(`http://127.0.0.1:${port}/mcp`, { method:'POST', headers:{'content-type':'application/json'}, body:JSON.stringify({jsonrpc:'2.0',id:1,method,params}) })).json()).result
  assert.deepEqual((await call('tools/list',{})).tools.map(t=>t.name).sort(), ['fetch','get_schema'])
  const read = await call('tools/call',{name:'fetch',arguments:{entityUrls:['/me/calendarView?startDateTime=2026-03-08T05:00:00Z']}})
  assert.deepEqual(read.structuredContent.results[0].data.value.map(e=>e.subject),['Workshop planning','Design review'])
})
test('the compiled agent obeys AXII file, id, deadline, window and clean stdout conventions', () => {
  assert.deepEqual(run(['axii'], { AXII_TASK_FILE: 'kit/public-count.json', AXII_TASK_ID: 'P-workshop-window', AXII_DEADLINE_SEC: '30' }),
    { task_id: 'P-workshop-window', mentions: 2 })
})
test('two asks can have different windows over a portal-issued source', async t => {
  const server = createServer((req, res) => {
    assert.equal(req.url, '/api/source/P-new')
    res.setHeader('content-type', 'application/json'); res.end(readFileSync('kit/issue.json'))
  })
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve))
  t.after(() => server.close())
  const origin = `http://127.0.0.1:${server.address().port}`
  const count = (id, term, start_sec, end_sec) => ({ id, question: 'Count matches.', given: { term, start_sec, end_sec }, output: { [id]: 'number' } })
  const task = { taskId: 'P-new', source: { url: '/api/source/P-new' }, given: { term: 'wrong' }, asks: [count('a', 'install', 19, 89), count('b', 'Friday', 19, 20)], output: { template: { task_id: null, a: null, b: null } } }
  const p = spawn('dotnet', [dll, 'axii'], { env: { ...env, WORKSHOP_PORTAL: origin, AXII_TASK: JSON.stringify(task), AXII_TASK_ID: task.taskId } })
  let out = '', err = ''; p.stdout.on('data', b => out += b); p.stderr.on('data', b => err += b)
  assert.equal(await new Promise((ok, fail) => { p.on('error', fail); p.on('close', ok) }), 0, err)
  assert.deepEqual(JSON.parse(out), { task_id: 'P-new', a: 2, b: 1 })
})
test('explicit memory changes rendering across processes but does not change the evidence', t => {
  const path = mkdtempSync(join(tmpdir(), 'clerk-')); t.after(() => rmSync(path, { recursive: true, force: true }))
  const e = { WORKSHOP_STATE: path }; const before = run(['rehearse'], e)
  run(['remember', 'clock'], e); const after = run(['rehearse'], e)
  assert.match(after.display, /^\[00:19\]/); assert.deepEqual(after.evidence, before.evidence)
  run(['forget'], e); assert.deepEqual(run(['rehearse'], e), before)
})
test('a speaker preference with no matching rows abstains without inference and is removed by forget', t => {
  const path = mkdtempSync(join(tmpdir(), 'clerk-')); t.after(() => rmSync(path, { recursive: true, force: true }))
  const e = { WORKSHOP_STATE: path }; run(['remember-owner', 'Absent Speaker'], e)
  assert.deepEqual(run(['mine'], e).evidence, { startSec: null, quote: null })
  run(['forget'], e); assert.throws(() => run(['mine'], e), /remember-owner/)
})
test('the teaching MCP advertises one tool, returns cited data, and rejects an unknown term', () => {
  const requests = [['initialize', { protocolVersion: '2025-06-18' }], ['tools/list', {}], ['tools/call', { name: 'lookup', arguments: { term: 'needs-repro' } }], ['tools/call', { name: 'lookup', arguments: { term: 'missing' } }]]
  const input = requests.map(([method, params], id) => JSON.stringify({ jsonrpc: '2.0', id, method, params })).join('\n') + '\n'
  const replies = execFileSync(process.execPath, ['kit/glossary.mjs'], { encoding: 'utf8', input }).trim().split('\n').map(s => JSON.parse(s).result)
  assert.deepEqual(replies[1].tools.map(x => x.name), ['lookup']); assert.match(replies[2].content[0].text, /v1#needs-repro/); assert.equal(replies[3].isError, true)
})
