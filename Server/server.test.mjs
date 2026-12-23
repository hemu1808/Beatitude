import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readdirSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { once } from 'node:events';
import { createServer, weekly } from './server.mjs';

const today = Date.UTC(2026, 11, 12);
const a = 'a'.repeat(64);
const b = 'b'.repeat(64);
function run(seconds, size = 8) {
  const track = Buffer.alloc(2 * (1 + 12 * seconds));
  for (let i = 0; i <= seconds * 12; i++) {
    const step = i / (seconds * 6);
    track[2 * i] = 8 + Math.round(16 * (size - 1) * Math.min(1, step));
    track[2 * i + 1] = 8 + Math.round(16 * (size - 1) * Math.max(0, step - 1));
  }
  return { seconds, moves: 26, ghost: track.toString('base64') };
}

async function fixture(t, verifier = process.env.BEATITUDE_VERIFIER) {
  const directory = mkdtempSync(join(tmpdir(), 'beatitude-'));
  let now = today;
  const service = createServer(directory, () => now, verifier);
  service.listen(0, '127.0.0.1');
  await once(service, 'listening');
  t.after(() => {
    service.close();
    rmSync(directory, { recursive: true, force: true });
  });
  const request = async (path, key, payload, expected = 200) => {
    const result = await fetch('http://127.0.0.1:' + service.address().port + '/v1/' + path, {
      method: payload ? (path === 'save' ? 'PUT' : 'POST') : 'GET',
      headers: { 'Content-Type': 'application/json', ...(key ? { Authorization: 'Bearer ' + key } : {}) },
      body: JSON.stringify(payload)
    });
    assert.equal(result.status, expected);
    return result.json();
  };
  return { directory, request, nextWeek() { now += 7 * 86400000; } };
}

test('B1 code uses the same Monday UTC boundary as the C# client', () => {
  assert.equal(weekly(today), 'B1-CCCE-CC8E-Q8');
  assert.equal(weekly(Date.UTC(2026, 11, 13, 23, 59, 59)), weekly(today));
  assert.notEqual(weekly(Date.UTC(2026, 11, 14)), weekly(today));
});

test('rivals retrieve a timed ghost, slower repeats do not replace it, expired weeks close', async t => {
  const { request, nextWeek } = await fixture(t);
  const path = 'weekly/' + weekly(today);
  await request(path, a, run(18));
  const tied = await request(path, a, { ...run(18), moves: 22 });
  assert.equal(tied.rows[0].moves, 22);
  await request(path, b, run(15));
  await request(path, a, run(19));
  const { rows } = await request(path);
  assert.deepEqual(rows.map(r => r.seconds), [15, 18]);
  assert.equal(rows[0].ghost, run(15).ghost);
  assert.notEqual(rows[0].player, rows[1].player);
  assert.equal(rows[0].id, undefined);
  const faster = await request(path, a, run(10));
  assert.deepEqual(faster.rows.map(r => r.seconds), [10, 15]);
  assert.equal(faster.rows[0].player, rows[1].player);
  assert.deepEqual((await request('boards/' + weekly(today))).rows, []);
  nextWeek();
  await request(path, a, run(12), 409);
  assert.equal((await request(path)).rows.length, 2);
});

test('accepts both the old and appended finish samples on a fractional tick', async t => {
  const { request } = await fixture(t);
  const path = 'boards/B1-0000-7T80-5K';
  const legacy = { ...run(9, 5), seconds: 9.06 };
  const samples = Buffer.from(legacy.ghost, 'base64');
  const current = { ...legacy, ghost: Buffer.concat([samples, samples.subarray(-2)]).toString('base64') };
  await request(path, a, legacy);
  await request(path, b, current);
  assert.deepEqual((await request(path)).rows.map(r => r.ghost), [legacy.ghost, current.ghost]);
});

test('rejects malformed board codes, absent keys and invalid recordings', async t => {
  const { request } = await fixture(t);
  const path = 'boards/B1-0000-7T80-5K';
  await request(path, a, run(16, 5));
  await request(path, a, { ...run(5), ghost: Buffer.alloc(122, 8).toString('base64') }, 400);
  await request(path.slice(0, -1) + 'Z', a, run(12), 400);
  await request(path, '', run(9), 401);
  await request(path, a, { ...run(16), seconds: 4 }, 400);
  await request(path, a, { ...run(5), ghost: Buffer.alloc(122, 255).toString('base64') }, 400);
  await request(path, a, run(181), 400);
  await request(path, a, { ...run(10), ghost: 'x'.repeat(8500) }, 413);
  assert.equal((await request(path)).rows.length, 1);
});

test('standings retain only the fastest fifty distinct keys', async t => {
  const { request } = await fixture(t);
  const path = 'boards/B1-0000-7T80-5K';
  for (let i = 51; i > 0; --i)
    await request(path, i.toString(16).padStart(64, '0'), run(i + 5, 5));
  const { rows } = await request(path);
  assert.equal(rows.length, 50);
  assert.equal(rows[0].seconds, 6);
  assert.equal(rows.at(-1).seconds, 55);
});

test('a private cloud slot rejects stale writes and keeps credentials out of storage', async t => {
  const { request, directory } = await fixture(t);
  const save = { version: 2, progression: { currentLevel: 22 }, daily: {} };
  await request('save', '', undefined, 401);
  await request('save', a, { revision: 0, save: { ...save, analytics: {} } }, 400);
  await request('save', a, { revision: 0, save });
  assert.deepEqual(await request('save', b), { revision: 0 });
  assert.deepEqual(await request('save', a), { revision: 1, save });
  await request('save', a, { revision: 1, save });
  await request('save', a, { revision: 1, save }, 409);
  assert.equal((await request('save', a)).revision, 2);
  for (const name of readdirSync(directory)) {
    assert.equal(name.includes(a), false);
    assert.equal(readFileSync(join(directory, name), 'utf8').includes(a), false);
  }
});

test('a disabled verifier cannot publish a casual score into verified standings', async t => {
  const { request } = await fixture(t, null);
  await request('verified/' + weekly(today), a, run(12), 503);
  assert.deepEqual((await request('weekly/' + weekly(today))).rows, []);
});

test('verified weekly replays the managed client traces and publishes only derived results', {
  skip: !process.env.BEATITUDE_REPLAY_FIXTURES || !process.env.BEATITUDE_VERIFIER
}, async t => {
  const { request, nextWeek } = await fixture(t);
  for (let week = 0; week < 5; week++) {
    const [code, inputs, ghost, ticks, moves] = readFileSync(
      join(process.env.BEATITUDE_REPLAY_FIXTURES, 'week-' + week + '.txt'), 'utf8').trim().split(/\r?\n/);
    const path = 'verified/' + code;
    await request(path, a, run(10), 400);
    await request(path, a, { rules: 1, inputs: 'AAAAAAAAAAA=' }, 422);
    const { rows } = await request(path, a, { rules: 1, seconds: 1, moves: 1, inputs });
    assert.equal(rows[0].ghost, ghost);
    assert.equal(rows[0].moves, Number(moves));
    assert.equal(rows[0].seconds, ticks / 50);
    assert.equal(rows[0].inputs, undefined);
    assert.deepEqual((await request('weekly/' + code)).rows, []);
    nextWeek();
    await request(path, a, { rules: 1, inputs }, 409);
  }
});
