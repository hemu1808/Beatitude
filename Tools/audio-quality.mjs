import { readFileSync, writeFileSync, appendFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { writeListeningPage } from './audio-report.mjs';

const rate = 48000;
const worlds = ['Stone Sanctuary', 'Hanging Garden', 'Crystal Cavern', 'Obsidian Void', 'Cloud Citadel'];
const db = amplitude => 20 * Math.log10(Math.max(1e-9, amplitude));
const round = x => Number(x.toFixed(3));

// The renderer owns this exact 44-byte header. Reject accidental format/duration changes before reading samples.
export function inspect(wav, effects = false) {
  const duration = effects ? 4 : 12;
  const frames = rate * duration;
  if (wav.length !== 44 + frames * 4 * worlds.length ||
      wav.toString('ascii', 0, 4) !== 'RIFF' || wav.readUInt32LE(4) !== wav.length - 8 ||
      wav.toString('ascii', 8, 16) !== 'WAVEfmt ' || wav.readUInt32LE(16) !== 16 ||
      wav.readUInt16LE(20) !== 1 || wav.readUInt16LE(22) !== 2 || wav.readUInt32LE(24) !== rate ||
      wav.readUInt32LE(28) !== rate * 4 || wav.readUInt16LE(32) !== 4 || wav.readUInt16LE(34) !== 16 ||
      wav.toString('ascii', 36, 40) !== 'data' || wav.readUInt32LE(40) !== wav.length - 44)
    throw new Error('Expected exactly ' + duration * 5 + ' s of stereo 48 kHz PCM16 in the preview WAV');

  let prevL = 0, prevR = 0, quietL = 0, quietR = 0;
  return worlds.map((world, index) => {
    let peak = 0, jump = 0, silent = 0, left = 0, right = 0, sumL = 0, sumR = 0, side = 0, mid = 0;
    let loudestStep = 0;
    for (let i = 0; i < frames; i++) {
      const pos = 44 + (index * frames + i) * 4;
      const l = wav.readInt16LE(pos) / 32768;
      const r = wav.readInt16LE(pos + 2) / 32768;
      const delta = Math.max(Math.abs(l - prevL), Math.abs(r - prevR));
      if (delta > jump) { jump = delta; loudestStep = i; }
      prevL = l;
      prevR = r;
      peak = Math.max(peak, Math.abs(l), Math.abs(r));
      quietL = l === 0 ? quietL + 1 : 0;
      quietR = r === 0 ? quietR + 1 : 0;
      silent = Math.max(silent, quietL, quietR);
      left += l * l;
      right += r * r;
      sumL += l;
      sumR += r;
      side += (l - r) ** 2;
      mid += (l + r) ** 2;
    }
    const rms = Math.sqrt((left + right) / (2 * frames));
    const dc = Math.max(Math.abs(sumL), Math.abs(sumR)) / frames;
    const balance = Math.abs(db(Math.sqrt(left / frames)) - db(Math.sqrt(right / frames)));
    const monoLoss = db(rms) - db(Math.sqrt(mid / (4 * frames)));
    const width = Math.sqrt(side / (4 * frames)) / Math.max(rms, 1e-9);
    const errors = [];
    if (db(peak) > -1) errors.push('Less than 1 dB of peak headroom');
    if (db(rms) < (effects ? -53 : -37) || db(rms) > -12) errors.push('RMS outside the mix range');
    if (dc > .005) errors.push('DC offset');
    if (balance > 5) errors.push('Channel imbalance');
    if (width < .025) errors.push('Collapsed stereo');
    if (monoLoss > 6) errors.push('Mono cancellation');
    if (jump > .16) errors.push('Abrupt sample change at ' + round(index * duration + loudestStep / rate) + ' s');
    if (silent >= rate * .015) errors.push('Digital dropout');
    return { world, start: duration * index, peakDbFS: round(db(peak)), rmsDbFS: round(db(rms)),
      monoLossDb: round(monoLoss), balanceDb: round(balance), width: round(width), dc: Number(dc.toFixed(6)),
      maxStep: round(jump), longestSilenceMs: round(silent * 1000 / rate), errors };
  });
}

export function check(directory) {
  const reports = [];
  for (const [name, file, effects] of [['Journey', 'Beatitude.wav', false], ['Effects', 'Effects.wav', true]]) {
    try {
      const segments = inspect(readFileSync(join(directory, file)), effects);
      reports.push({ name, file, segments });
    } catch (error) {
      reports.push({ name, file, error: error.message, segments: [] });
    }
  }
  const errors = reports.flatMap(r => r.error ? [r.name + ' — ' + r.error] :
    r.segments.flatMap(s => s.errors.map(message => r.name + ' / ' + s.world + ' — ' + message)));
  const report = { passed: !errors.length, errors, reports };
  writeFileSync(join(directory, 'AudioQuality.json'), JSON.stringify(report, null, 2) + '\n');
  const rows = reports.flatMap(r => r.segments.map(s => [r.name, s.world, s.peakDbFS, s.rmsDbFS, s.monoLossDb,
    s.balanceDb, s.maxStep, s.longestSilenceMs, s.errors.length ? 'Fail' : 'Pass'].join(' | ')));
  const summary = ['## Audio quality', '',
    'Mix | Biome | Peak dBFS | RMS dBFS | Mono loss dB | Balance dB | Max step | Silence ms | Result',
    '---|---|---:|---:|---:|---:|---:|---:|---', ...rows, '', ...errors.map(e => '- ' + e), ''].join('\n');
  console.log(summary);
  if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, summary);
  writeFileSync(join(directory, 'AudioQuality.md'), summary);
  writeListeningPage(directory, report);
  return report;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const result = check(resolve(process.argv[2] || 'artifacts'));
  if (!result.passed) process.exitCode = 1;
}
