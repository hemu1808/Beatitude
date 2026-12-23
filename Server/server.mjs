import http from 'node:http';
import { execFile } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { mkdirSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const digits = '0123456789ABCDEFGHJKMNPQRSTVWXYZ';
const weekLength = 7 * 86400000;
const limit = 512 * 1024;
const fail = status => { throw Object.assign(new Error('Request rejected'), { status }); };

function checksum(data) {
  let crc = 0;
  for (let bit = 39n; bit >= 0; bit--) {
    const feedback = (crc >> 9) ^ Number((data >> bit) & 1n);
    crc = (crc << 1) & 1023;
    if (feedback) crc ^= 0x233;
  }
  return crc;
}

export function weekly(now) {
  const week = Math.floor((now - Date.UTC(1970, 0, 5)) / weekLength);
  const seed = (Math.imul(week, 1664525) + 1013904223) >>> 0;
  const data = BigInt(seed) << 8n | BigInt((week % 5) * 32 + (week % 3 + 3) * 4 + 2);
  let packed = data << 10n | BigInt(checksum(data));
  let s = '';
  for (let i = 0; i < 10; i++, packed >>= 5n) s = digits[Number(packed & 31n)] + s;
  return 'B1-' + s.slice(0, 4) + '-' + s.slice(4, 8) + '-' + s.slice(8);
}

function boardSize(code) {
  if (!/^B1-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{2}$/.test(code)) fail(400);
  let packed = 0n;
  for (const digit of code.slice(3).replaceAll('-', '')) {
    const n = digits.indexOf(digit);
    if (n < 0) fail(400);
    packed = packed << 5n | BigInt(n);
  }
  const data = packed >> 10n;
  if (checksum(data) !== Number(packed & 1023n) || Number(data >> 5n & 7n) > 4) fail(400);
  return Number(data >> 2n & 7n) + 5;
}

function verifyRun({ seconds, moves, ghost }, size) {
  if (!Number.isFinite(seconds) || seconds < .5 || seconds > 180 ||
      !Number.isSafeInteger(moves) || moves < size - 2 || moves > 10000 ||
      typeof ghost !== 'string' || ghost.length > 5764) fail(400);
  const samples = Buffer.from(ghost, 'base64');
  if (samples.toString('base64') !== ghost || samples.length % 2 ||
      Math.abs(samples.length / 2 - (1 + Math.floor(seconds * 12))) > 1 ||
      samples.some(p => p > size * 16) || samples[0] !== 8 || samples[1] !== 8) fail(400);
  const end = (size - 1) * 16;
  if (samples.at(-2) < end || samples.at(-1) < end) fail(400);
}

function read(path, fallback) {
  try { return JSON.parse(readFileSync(path, 'utf8')); }
  catch (error) { if (error.code === 'ENOENT') return fallback; throw error; }
}

function persist(path, data) {
  const temp = path + '.' + randomUUID();
  writeFileSync(temp, JSON.stringify(data), { mode: 0o600, flush: true });
  renameSync(temp, path);
}

async function body(req, max) {
  if (req.headers['content-type']?.split(';')[0] !== 'application/json') fail(415);
  let length = 0;
  const chunks = [];
  for await (const chunk of req) {
    length += chunk.length;
    if (length > max) fail(413);
    chunks.push(chunk);
  }
  let data;
  try { data = JSON.parse(Buffer.concat(chunks).toString('utf8')); }
  catch { fail(400); }
  if (!data || typeof data !== 'object' || Array.isArray(data)) fail(400);
  return data;
}

function owner(req) {
  const match = /^Bearer ([a-f0-9]{64})$/.exec(req.headers.authorization || '');
  if (!match) fail(401);
  return createHash('sha256').update(match[1]).digest('hex');
}

// Optional trusted local .NET verifier. Never fall back to accepting client-reported results.
let pending = 0;
async function replay(code, { rules, inputs }, verifier) {
  if (!verifier) fail(503);
  if (rules !== 1 || typeof inputs !== 'string' || !inputs.length || inputs.length > 96000 ||
      !/^[A-Za-z0-9+/]+={0,2}$/.test(inputs)) fail(400);
  if (pending >= 2) fail(429);
  pending++;
  try {
    return await new Promise((resolveResult, reject) => {
      const child = execFile('dotnet', [verifier, code], { timeout: 5000, maxBuffer: 16384, windowsHide: true },
        (error, output) => {
          if (error) return reject(Object.assign(error, { status: error.code === 2 ? 422 : 503 }));
          try { resolveResult(JSON.parse(output)); } catch (invalid) { reject(invalid); }
        });
      child.stdin.on('error', () => {}); // early process exit is handled in the callback
      child.stdin.end(inputs + '\n');
    });
  } finally { pending--; }
}

// Single process. After reading a request, each compare/write pair runs in one event-loop turn.
export function createServer(directory, clock = Date.now, verifier = process.env.BEATITUDE_VERIFIER) {
  mkdirSync(directory, { recursive: true, mode: 0o700 });
  async function route(req) {
    if (req.url === '/v1/save') {
      const path = join(directory, owner(req) + '.save');
      if (req.method === 'GET') return read(path, { revision: 0 });
      if (req.method !== 'PUT') fail(405);
      const { revision, save } = await body(req, limit);
      if (save?.version !== 2 || !save.daily || !Number.isInteger(save.progression?.currentLevel) ||
          save.progression.currentLevel < 0 || save.progression.currentLevel > 1000000 ||
          'analytics' in save || 'settings' in save) fail(400);
      if (read(path, { revision: 0 }).revision !== revision) fail(409);
      persist(path, { revision: revision + 1, save });
      return { revision: revision + 1 };
    }
    const match = /^\/v1\/(boards|weekly|verified)\/(B1-[A-Z0-9-]+)$/.exec(req.url);
    if (!match) fail(404);
    const [, category, code] = match;
    const size = boardSize(code);
    if (category === 'verified' && !verifier) fail(503);
    const path = join(directory, category + '-' + code + '.json');
    if (req.method === 'POST') {
      const id = owner(req);
      const verified = category === 'verified';
      const submission = await body(req, verified ? 97000 : 8192);
      if (category !== 'boards' && code !== weekly(clock())) fail(409);
      const { seconds, moves, ghost } = verified ? await replay(code, submission, verifier) : submission;
      if (verified && code !== weekly(clock())) fail(409);
      verifyRun({ seconds, moves, ghost }, size);
      const rows = read(path, []);
      const best = rows.find(row => row.id === id);
      if (!best || seconds < best.seconds || (seconds === best.seconds && moves < best.moves)) {
        if (best) rows.splice(rows.indexOf(best), 1);
        rows.push({ id, seconds, moves, ghost });
        rows.sort((a, b) => a.seconds - b.seconds || a.moves - b.moves);
        persist(path, rows.slice(0, 50));
      }
    } else if (req.method !== 'GET') fail(405);
    // Public pseudonyms are board-specific. Never expose the private save identifier.
    const rows = read(path, []).map(({ id, ...run }) => ({
      player: createHash('sha256').update(code + id).digest('hex').slice(0, 8), ...run
    }));
    return { code, rows };
  }
  return http.createServer({ requestTimeout: 15000, headersTimeout: 10000 }, async (req, res) => {
    res.setHeader('Content-Type', 'application/json');
    res.setHeader('Cache-Control', 'no-store');
    try { res.end(JSON.stringify(await route(req))); }
    catch (error) {
      res.statusCode = error.status ?? 500;
      res.end(JSON.stringify({ error: res.statusCode }));
    }
  });
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const directory = process.env.BEATITUDE_DATA || fileURLToPath(new URL('./data', import.meta.url));
  const port = Number(process.env.PORT || 8787);
  createServer(directory).listen(port, '127.0.0.1', () => console.log('Beatitude listening on loopback port', port));
}
