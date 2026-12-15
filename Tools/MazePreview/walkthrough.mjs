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
    if (!this.gateOpen) return false;
    const [plate, wall] = this.board.gate;
    return (a === plate && b === wall) || (a === wall && b === plate);
  }

  route(viaCrystals = false) {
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
    const gate = !this.gateOpen && to === this.board.gate?.[0];
    const jump = !this.jumped && to === this.board.portal?.[0];
    this.moves++;
    if (gate) this.gateOpen = true;
    this.pearl = to;
    let picked = this.crystals.delete(to);
    if (jump) {
      this.jumped = true;
      this.pearl = this.board.portal[1];
      picked = this.crystals.delete(this.pearl) || picked;
    }
    this.illuminate();
    return { gate, jump, picked };
  }
}
