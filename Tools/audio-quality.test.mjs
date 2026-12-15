import { test } from 'node:test';
import assert from 'node:assert/strict';
import { inspect } from './audio-quality.mjs';

// A healthy stereo fixture independent of the renderer, followed by deliberately corrupted versions.
const rate = 48000;
const frames = rate * 4;
function fixture() {
  const bytes = frames * 5 * 4;
  const wav = Buffer.alloc(44 + bytes);
  wav.write('RIFF');
  wav.writeUInt32LE(bytes + 36, 4);
  wav.write('WAVEfmt ', 8);
  wav.writeUInt32LE(16, 16);
  wav.writeUInt16LE(1, 20);
  wav.writeUInt16LE(2, 22);
  wav.writeUInt32LE(rate, 24);
  wav.writeUInt32LE(rate * 4, 28);
  wav.writeUInt16LE(4, 32);
  wav.writeUInt16LE(16, 34);
  wav.write('data', 36);
  wav.writeUInt32LE(bytes, 40);
  for (let i = 0; i < bytes / 4; i++) {
    const t = 2 * Math.PI * i / rate;
    wav.writeInt16LE(2200 * Math.sin(250 * t), 44 + 4 * i);
    wav.writeInt16LE(2200 * Math.sin(250 * t + .62), 46 + 4 * i);
  }
  return wav;
}

test('accepts the expected PCM format and rejects broken headers or wrong durations', () => {
  const wav = fixture();
  assert.deepEqual(inspect(wav, true).flatMap(s => s.errors), []);
  assert.throws(() => inspect(wav), /60 s/);
  assert.throws(() => inspect(wav.subarray(0, -4), true), /PCM16/);
  wav.writeUInt32LE(44100, 24);
  assert.throws(() => inspect(wav, true), /PCM16/);
});

test('identifies which biome lost a channel, went mono, cancelled, clicked or lost headroom', () => {
  const wav = fixture();
  for (let i = 0; i < frames; i++) {
    const p = 44 + i * 4;
    wav.writeInt16LE(0, p + 2);
    wav.writeInt16LE(wav.readInt16LE(p + 4 * frames), p + 4 * frames + 2);
    wav.writeInt16LE(-wav.readInt16LE(p + 8 * frames), p + 8 * frames + 2);
  }
  wav.writeInt16LE(12000, 44 + 12 * frames + 120);
  wav.writeInt16LE(32767, 44 + 16 * frames + 120);
  const errors = inspect(wav, true).map(s => s.errors.join(' '));
  assert.match(errors[0], /Channel imbalance/);
  assert.match(errors[0], /Digital dropout/);
  assert.match(errors[1], /Collapsed stereo/);
  assert.match(errors[2], /Mono cancellation/);
  assert.match(errors[3], /Abrupt sample change/);
  assert.match(errors[4], /headroom/);
});

test('checks both sides of a transition and catches silence or a stuck signal', () => {
  const wav = fixture();
  wav.fill(0, 44 + frames * 4 - 400 * 4, 44 + frames * 4 + 400 * 4);
  wav.fill(0, 44 + frames * 8, 44 + frames * 12);
  wav.fill(4, 44 + frames * 16);
  const result = inspect(wav, true);
  assert.ok(result[1].errors.includes('Digital dropout'));
  assert.ok(result[2].errors.includes('RMS outside the mix range'));
  assert.ok(result[4].errors.includes('DC offset'));
});
