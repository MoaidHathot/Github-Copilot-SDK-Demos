// Optional instructor check. Runs the real AXII 0.4.x CLI and a disposable loopback portal.
import { fork, execFile } from 'node:child_process'
import { randomUUID } from 'node:crypto'
import { once } from 'node:events'
import { mkdtemp, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { promisify } from 'node:util'

if (!process.argv[2]) throw Error('Usage: node checks/axii-rehearsal.mjs <AXII checkout> [--live] (from the course directory after dotnet build agent)')
const root = resolve(process.argv[2]), fixture = await mkdtemp(join(tmpdir(), 'workshop-axii-'))
const token = randomUUID()
const portal = fork(join(root, 'server/src/server.mjs'), [], { execArgv: [], stdio: ['ignore', 'ignore', 'inherit', 'ipc'],
  env: { ...process.env, HOST: '127.0.0.1', PORT: '0', AXII_PUBLIC: '', AXII_DATA_DIR: fixture,
    AXII_EXIT_AFTER_SEC: '120', AXII_ADMIN_TOKEN: randomUUID(), AXII_SUBMIT_TOKEN: token } })
const stopped = once(portal, 'exit')
try {
  const [{ port }] = await Promise.race([once(portal, 'message'), stopped.then(() => { throw Error('Portal exited before readiness.') })])
  const origin = `http://127.0.0.1:${port}`
  const suite = await (await fetch(origin + '/api/practice/suite?level=L1', { headers: { authorization: 'Bearer ' + token } })).json()
  for (const skill of process.argv.includes('--live') ? ['transcript', 'text'] : ['transcript']) {
    const example = suite.cases.find(c => c.skill === skill)
    const args = [join(root, 'src/cli.mjs'), 'run', '--level', 'L1', '--case', example.id,
      '--team', 'workshop-demo', '--out', join(fixture, 'runs'), '--', 'dotnet', 'agent/bin/Debug/net10.0/Agent.dll', 'axii']
    try {
      const { stdout } = await promisify(execFile)(process.execPath, args, { timeout: 90000,
        env: { ...process.env, WORKSHOP_PORTAL: origin, AXII_SERVER: origin, AXII_SUBMIT_TOKEN: token } })
      console.log(skill, stdout.split('\n').filter(l => /clean JSON|check +score/.test(l)).map(l => l.trim()).join(' · '))
    } catch (e) { throw Error(`Public ${skill} case failed.\n${e.stdout ?? ''}\n${e.stderr ?? ''}`) }
  }
} finally {
  portal.kill(); await stopped
  await rm(fixture, { recursive: true, force: true })
}
