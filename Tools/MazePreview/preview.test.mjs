import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { Walkthrough } from './walkthrough.mjs';

const html = readFileSync(new URL('../../artifacts/Beatitude.html', import.meta.url), 'utf8');
const { boards, gardens, finales, sounds } = JSON.parse(html.match(/id="data">([^<]+)<\/script>/)[1]);

test('the chapter export contains the same playable gardens in order without generated challenges', () => {
  const file = readFileSync(new URL('../../artifacts/HangingGarden.html', import.meta.url), 'utf8');
  const chapter = JSON.parse(file.match(/id="data">([^<]+)<\/script>/)[1]);
  assert.doesNotMatch(file, /\/\*BOARD_|<script[^>]+src=/);
  assert.deepEqual(chapter.boards, []);
  assert.deepEqual(chapter.gardens, gardens);
  assert.deepEqual(chapter.sounds, sounds);
});

// Independent forward search. Entering the arch ends play even with pickups left.
function finalePar(board, all) {
  const remaining = all ? (1 << board.crystals.length) - 1 : 0;
  const queue = [[board.start, remaining, false, 0]];
  const seen = new Set();
  for (const [cell, mask, used, moves] of queue) {
    const key = [cell, mask, used].join('/');
    if (seen.has(key)) continue;
    seen.add(key);
    if (cell === board.goal) {
      if (mask === 0) return moves;
      continue;
    }
    for (const aim of board.neighbors[cell]) {
      const jump = !used && board.portal?.[0] === aim;
      const to = jump ? board.portal[1] : aim;
      let left = mask;
      board.crystals.forEach((c,i) => { if (c === aim || c === to) left &= ~(1 << i); });
      queue.push([to, left, used || jump, moves + 1]);
    }
  }
  throw Error('No route on ' + board.title);
}

test('the finale gallery uses the campaign boards and legal routes through every reward', () => {
  const file = readFileSync(new URL('../../artifacts/Finales.html', import.meta.url), 'utf8');
  const gallery = JSON.parse(file.match(/id="data">([^<]+)<\/script>/)[1]);
  const ordered = [...finales, gardens.find(g => g.finale)].sort((a,b) => a.mazeNumber-b.mazeNumber);
  assert.deepEqual(gallery.finales, ordered);
  assert.deepEqual(finales.map(b => [b.mazeNumber, b.title, b.par, b.collectionPar]), [
    [5, 'Sun Vault', 30, 48],
    [15, 'Prism Stair', 20, 44],
    [20, 'Eclipse Well', 27, 61],
    [25, 'Sky Loom', 32, 76]
  ]);
  for (const board of finales) {
    assert.equal(distances(board.neighbors, board.start).size, board.size ** 2);
    const markers = [board.start,board.goal,...board.forks,...board.iceCells,...board.crystals,...(board.portal || []),
      board.wind,...board.sandCells].filter(c => c != null);
    assert.equal(new Set(markers).size, markers.length, board.title);
    for (const all of [false,true]) {
      const par = finalePar(board, all);
      assert.equal(par, all ? board.collectionPar : board.par, board.title);
      const run = new Walkthrough(board);
      for (let i=0; i<par && !run.won; i++) assert.ok(run.move(run.route(all)[0]), board.title);
      assert.ok(run.won);
      assert.equal(run.moves, par);
      assert.equal(run.crystals.size === 0, all);
      assert.equal(run.jumped, !!board.portal);
    }
  }
});

test('Eclipse Well jumps outside lantern range and the collection hint returns for the hidden crystal', () => {
  const board = finales.find(b => b.mazeNumber === 20);
  const run = new Walkthrough(board);
  for (let i=0; i<board.par && !run.jumped; i++) assert.ok(run.move(run.route()[0]));
  assert.equal(run.pearl, board.portal[1]);
  assert.ok(!run.seen.has(62));
  assert.equal(run.route()[0], run.neighbor('left'));
  assert.equal(run.route(true)[0], run.neighbor('right'));
  assert.ok(run.move(run.neighbor('right')));
  assert.ok(run.lit.has(62));
});

test('Sky Loom returns through the wind hub for both side towers', () => {
  const board = finales.find(b => b.mazeNumber === 25);
  assert.deepEqual(new Set(board.neighbors[board.wind]), new Set(board.sandCells));
  assert.equal(board.sandCells.length,4);
  assert.equal(board.iceCells.length,11);
  for (const all of [false,true]) {
    const run = new Walkthrough(board);
    let visits = 0;
    while (!run.won && run.moves < board.collectionPar) {
      assert.ok(run.move(run.route(all)[0]));
      if (run.pearl === board.wind) visits++;
    }
    assert.equal(visits, all ? 3 : 1);
  }
});

test('both Sun Vault forks offer two ways to keep the original opening par', () => {
  const vault = finales.find(b => b.mazeNumber === 5);
  const fromStart = distances(vault.neighbors, vault.start);
  const toEnd = distances(vault.neighbors, vault.goal);
  assert.equal(vault.par, 30);
  assert.equal(vault.forks.length, 2);
  for (const fork of vault.forks) {
    const choices = vault.neighbors[fork].filter(cell =>
      fromStart.get(fork) + 1 + toEnd.get(cell) === vault.par);
    assert.equal(choices.length, 2);
  }
});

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

test('authored gardens follow live hint maps for both objectives and wait for each mechanism', () => {
  assert.deepEqual(gardens.map(g => [g.mazeNumber, g.title, g.par, g.collectionPar, g.finale]), [
    [8, 'Garden Duet',16,16,false], [9, 'Reed Court',21,25,false], [10, 'Bell Garden',31,39,true]
  ]);
  for (const garden of gardens) for (const all of [false,true]) {
    const run = new Walkthrough(garden);
    const [plate,pivot,landing] = garden.bridge;
    assert.equal(garden.lilies.length, garden.crystals.length);
    assert.ok(garden.lilies.every(([x]) => x !== pivot % garden.size));
    for (let i=0; i<100 && !run.won; i++) {
      const route = run.route(all);
      assert.ok(route.length, 'no hint on move ' + i);
      let cell = run.pearl;
      for (const c of route) {
        assert.ok(run.linked(cell, c));
        cell = c;
      }
      assert.ok(run.move(route[0]));
      if (run.wallLeft) {
        assert.equal(run.pearl, garden.trigger);
        run.advance(garden.gateTicks-1);
        assert.equal(run.linked(...garden.gate), false);
        run.advance(1);
        assert.equal(run.linked(...garden.gate), true);
      }
      if (run.turnLeft) {
        assert.equal(run.pearl, plate);
        run.advance(garden.bridgeTicks-1);
        assert.equal(run.move(pivot), null);
        assert.equal(run.linked(pivot, landing), false);
        assert.deepEqual(run.route(all), []);
        run.advance(1);
        assert.equal(run.linked(plate, pivot), true);
        assert.equal(run.linked(landing, pivot), true);
      }
    }
    assert.ok(run.won);
    assert.equal(run.moves, all ? garden.collectionPar : garden.par);
    assert.equal(run.crystals.size, !all && garden.gate ? 1 : 0);
    assert.ok(!new Walkthrough(garden).linked(plate, pivot));
  }
});

test('Reed Court puts the switch one step east and makes the northern reward optional', () => {
  const garden = gardens.find(g => g.mazeNumber === 9);
  const run = new Walkthrough(garden);
  assert.equal(run.route()[0], run.neighbor('right'));
  assert.ok(run.move(run.neighbor('right')).gate);
  run.advance(garden.gateTicks);
  assert.ok(run.linked(...garden.gate));
  assert.ok(!run.armed);
  for (let i = 0; i < garden.par && !run.bridgeOpen; i++) {
    assert.ok(run.move(run.route()[0]));
    run.advance(garden.bridgeTicks);
  }
  assert.ok(run.bridgeOpen);
  assert.equal(run.crystals.size, 1);
  assert.equal(run.route()[0], run.neighbor('up'));
  assert.ok(run.move(run.route()[0]));
  assert.ok(run.move(run.route()[0]));
  assert.equal(run.route()[0], run.neighbor('left'));
  assert.equal(run.route(true)[0], run.neighbor('right'));
});

test('the gold plate cannot bypass the switch or the required south crystals', () => {
  for (const garden of gardens) {
    const run = new Walkthrough(garden);
    const [plate,pivot] = garden.bridge;
    run.pearl = garden.neighbors[plate][0];
    assert.ok(run.move(plate));
    run.advance(100);
    assert.equal(run.linked(plate, pivot), false);
    assert.ok(!run.waiting);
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
