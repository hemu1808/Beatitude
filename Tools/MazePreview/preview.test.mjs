import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { Walkthrough } from './walkthrough.mjs';

const html = readFileSync(new URL('../../artifacts/Beatitude.html', import.meta.url), 'utf8');
const { boards, sounds } = JSON.parse(html.match(/id="data">([^<]+)<\/script>/)[1]);

function distances(graph, start) {
  const distance = new Map([[start, 0]]);
  for (const [cell, steps] of distance) {
    for (const next of graph[cell]) {
      if (!distance.has(next)) distance.set(next, steps + 1);
    }
  }
  return distance;
}

test('the walkthrough embeds all five Challenges and audible, faded PCM cues', () => {
  assert.doesNotMatch(html, /\/\*BOARD_|<script[^>]+src=/);
  assert.deepEqual(boards.map(b => b.biome), [0, 1, 2, 3, 4]);
  assert.deepEqual(boards.map(b => b.size), [5, 7, 8, 8, 9]);
  for (const name of ['gem', 'full', 'gate', 'jump', 'finish']) {
    const bytes = Buffer.from(sounds[name], 'base64');
    assert.ok(bytes.length > 24000);
    assert.equal(bytes.readInt16LE(bytes.length - 2), 0);
    let peak = 0;
    for (let i = 0; i < bytes.length; i += 2) peak = Math.max(peak, Math.abs(bytes.readInt16LE(i)));
    assert.ok(peak > 100 && peak < 32767, name);
  }
});

test('hints take a shortest connected step from every cell before and after the gate', () => {
  for (const board of boards) {
    const graph = board.neighbors.map(edges => [...edges]);
    for (const map of [board.next, board.afterGate]) {
      if (!map) continue;
      if (map === board.afterGate) {
        const [plate, wall] = board.gate;
        assert.ok(!graph[plate].includes(wall));
        graph[plate].push(wall);
        graph[wall].push(plate);
      }
      const steps = distances(graph, board.goal);
      assert.equal(steps.size, board.size ** 2);
      for (const [cell, distance] of steps) {
        if (cell === board.goal) continue;
        assert.ok(graph[cell].includes(map[cell]));
        assert.equal(steps.get(map[cell]), distance - 1);
      }
    }
  }
});

test('each route ends at the arch, walls and further input never add moves', () => {
  const totals = boards.map(board => {
    const run = new Walkthrough(board);
    assert.equal(run.move(run.neighbor('left')), null);
    assert.equal(run.moves, 0);
    while (!run.won) {
      const steps = run.route();
      assert.ok(steps.length >= 1 && steps.length <= 4);
      assert.ok(run.moves < board.size ** 2, board.code);
      assert.ok(run.move(steps[0]));
    }
    assert.equal(run.gateOpen, !!board.gate);
    assert.equal(run.jumped, !!board.portal);
    assert.equal(run.move(board.neighbors[board.goal][0]), null);
    assert.deepEqual(run.route(), []);
    return run.moves;
  });
  assert.deepEqual(totals, [10, 12, 22, 18, 58]);
});

test('the pressure plate opens the gate in both directions for one attempt', () => {
  const garden = boards[1];
  const [plate, wall] = garden.gate;
  const run = new Walkthrough(garden);
  assert.ok(!run.linked(plate, wall));
  assert.equal(run.route().at(-1), plate);
  for (const cell of run.route()) run.move(cell);
  assert.equal(run.pearl, plate);
  assert.ok(run.move(wall));
  assert.equal(run.move(plate).gate, false);
  assert.ok(!new Walkthrough(garden).linked(wall, plate));
});

test('the optional route takes every crystal, reroutes at pickups and keeps each step legal', () => {
  const totals = boards.map(board => {
    const run = new Walkthrough(board);
    while (!run.won) {
      assert.ok(run.moves < board.size ** 2 * 3, board.code);
      const steps = run.route(true);
      let here = run.pearl;
      for (const cell of steps) {
        assert.ok(run.linked(here, cell));
        if (run.crystals.has(cell)) assert.equal(cell, steps.at(-1));
        here = cell;
      }
      assert.ok(run.move(steps[0]));
    }
    assert.equal(run.crystals.size, 0);
    return run.moves;
  });
  assert.deepEqual(totals, [24, 34, 54, 34, 84]);
});

test('switching to crystals after a gate or jump uses the current board state', () => {
  for (const board of [boards[1], boards[3]]) {
    const run = new Walkthrough(board);
    while (!run.gateOpen && !run.jumped) {
      assert.ok(run.moves < board.size ** 2);
      assert.ok(run.move(run.route()[0]));
    }
    const initial = run.route();
    assert.ok(run.route(true).length);
    assert.deepEqual(run.route(), initial);
    while (!run.won) {
      assert.ok(run.moves < board.size ** 2 * 3);
      assert.ok(run.move(run.route(true)[0]));
    }
    assert.equal(run.crystals.size, 0);
  }
});

test('lantern follows corridors, remembers exploration and jumps only on first entry', () => {
  const maze = boards[3];
  for (const [cell, light] of maze.light.entries()) {
    const visible = [...distances(maze.neighbors, cell)].filter(([, n]) => n <= 4).map(([c]) => c);
    assert.deepEqual(new Set(light), new Set(visible));
  }
  const [entry, landing] = maze.portal;
  const run = new Walkthrough({ ...maze, crystals: [entry, landing] });
  for (let i = 0; i < maze.size ** 2 && !run.jumped; i++) {
    const hint = run.route();
    if (hint.includes(entry)) assert.equal(hint.at(-1), entry);
    run.move(hint[0]);
  }
  assert.equal(run.pearl, landing);
  assert.equal(run.crystals.size, 0);
  assert.ok(run.seen.has(maze.start) && !run.lit.has(maze.start));
  assert.ok(run.move(maze.next[entry]));
  assert.deepEqual(run.move(entry), { jump: false, gate: false, picked: false });
  assert.equal(run.pearl, entry);
  assert.ok(!new Walkthrough(maze).seen.has(landing));
});
