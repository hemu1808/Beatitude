// Cell-based input for the offline walkthrough. The C# exporter supplies the maze and hint maps.
export const directions = { up: [0, 1], right: [1, 0], down: [0, -1], left: [-1, 0] };

export class Walkthrough {
  constructor(board) {
    this.board = board;
    this.pearl = board.start;
    this.moves = 0;
    this.crystals = new Set(board.crystals);
    this.seen = new Set();
    this.gateOpen = false;
    this.jumped = false;
    this.switched = false;
    this.bridgeOpen = false;
    this.wallLeft = this.turnLeft = 0;
    this.illuminate();
  }

  get won() {
    return this.pearl === this.board.goal;
  }

  neighbor(direction) {
    const n = this.board.size;
    const [east, north] = directions[direction];
    const x = this.pearl % n + east;
    const y = Math.floor(this.pearl / n) + north;
    return x >= 0 && y >= 0 && x < n && y < n ? y * n + x : -1;
  }

  linked(a, b) {
    if (this.board.neighbors[a].includes(b)) return true;
    if (this.bridgeOpen) {
      const [plate, pivot, end] = this.board.bridge;
      if ((a === pivot && (b === plate || b === end)) || (b === pivot && (a === plate || a === end))) return true;
    }
    if (!this.gateOpen) return false;
    const [plate, wall] = this.board.gate;
    return (a === plate && b === wall) || (a === wall && b === plate);
  }

  get waiting() { return this.wallLeft > 0 || this.turnLeft > 0; }

  get armed() {
    const { bridge, trigger } = this.board;
    return bridge && (trigger < 0 || this.switched) && ![...this.crystals].some(id => id < bridge[1]);
  }

  advance(ticks) {
    if (!Number.isInteger(ticks) || ticks <= 0) return;
    if (this.wallLeft > 0 && (this.wallLeft = Math.max(0, this.wallLeft - ticks)) === 0)
      this.gateOpen = true;
    if (this.turnLeft > 0 && (this.turnLeft = Math.max(0, this.turnLeft - ticks)) === 0)
      this.bridgeOpen = true;
  }

  gardenRoute(all) {
    const { crystals, trigger } = this.board;
    const state = crystals.reduce((mask, cell, i) => this.crystals.has(cell) ? mask : mask | (1 << i),
      this.switched ? 1 << crystals.length : 0);
    const map = (all ? this.board.collection : this.board.direct)[state];
    const steps = [];
    let current = this.pearl;
    while (current !== this.board.goal && steps.length < 4) {
      const next = map[current];
      if (next < 0 || !this.linked(current, next)) break;
      steps.push(next);
      if ((!this.switched && next === trigger) || this.crystals.has(next)) break;
      current = next;
    }
    return steps;
  }

  route(viaCrystals = false) {
    if (this.board.bridge) return this.gardenRoute(viaCrystals);
    const steps = [];
    let map = this.gateOpen ? this.board.afterGate : this.board.next;
    if (viaCrystals) {
      const layers = this.gateOpen || this.jumped ? this.board.afterTrigger : this.board.detours;
      const remaining = this.board.crystals.reduce((mask, cell, index) =>
        this.crystals.has(cell) ? mask | (1 << index) : mask, 0);
      map = layers[remaining];
    }
    let cell = this.pearl;
    while (cell !== this.board.goal && steps.length < 4) {
      cell = map[cell];
      steps.push(cell);
      // Stop at anything that will change the route on arrival.
      if (!this.jumped && this.board.portal?.[0] === cell) break;
      if (!this.gateOpen && this.board.gate?.[0] === cell) break;
      if (viaCrystals && this.crystals.has(cell)) break;
    }
    return steps;
  }

  illuminate() {
    if (!this.board.light) return;
    this.lit = new Set(this.board.light[this.pearl]);
    for (const cell of this.lit) this.seen.add(cell);
  }

  move(to) {
    if (this.won || !this.linked(this.pearl, to)) return null;
    const gate = this.board.bridge ? !this.switched && to === this.board.trigger
      : !this.gateOpen && to === this.board.gate?.[0];
    const jump = !this.jumped && to === this.board.portal?.[0];
    this.moves++;
    if (gate && this.board.bridge) {
      this.switched = true;
      this.wallLeft = this.board.gateTicks;
    } else if (gate) this.gateOpen = true;
    this.pearl = to;
    let picked = this.crystals.delete(to);
    if (jump) {
      this.jumped = true;
      this.pearl = this.board.portal[1];
      picked = this.crystals.delete(this.pearl) || picked;
    }
    if (this.armed && !this.bridgeOpen && !this.turnLeft && this.board.bridge[0] === to)
      this.turnLeft = this.board.bridgeTicks;
    this.illuminate();
    return { gate, jump, picked };
  }
}
