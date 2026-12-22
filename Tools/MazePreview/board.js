// Bundled after walkthrough.mjs in the exported HTML module.
const { boards, sounds, gardens = [], finales = [] } = JSON.parse(document.getElementById('data').textContent);
const chapter = !boards.length && gardens.length > 0 && gardens.every(g => g.mazeNumber);
const cleared = new Set();
boards.push(...gardens, ...finales);
let mechanismFrame;
const byId = id => document.getElementById(id);
const canvas = document.querySelector('canvas');
const ctx = canvas.getContext('2d');
const names = ['Stone Sanctuary','Hanging Garden','Crystal Cavern','Obsidian Void','Cloud Citadel'];
const guides = [
  'Guide the pearl to the golden arch. Take a detour for the crystals if you like.',
  'Step on the amber plate to open a passage. The gate stays open for this run.',
  'The blue tile marks slippery ice. Study the turn before you reach it.',
  'Light follows open paths. The solid violet diamond jumps to the hollow one once.',
  'Find the teal wind platform and amber sand. In Unity they push and slow the pearl.'
];
// Sky, horizon, distant stone, tile, parapet, wall, base.
const palettes = [
  ['#f6d4ae','#fff3d5','#c47058','#ffebca','#de956c','#a14c37','#74392e'],
  ['#9ccbc0','#fbedd0','#4e907c','#e8f1d0','#8ab287','#3e745f','#284d46'],
  ['#abc8e4','#e8e2f6','#7367a6','#e7f2ff','#9d9ad9','#665fb1','#3f427d'],
  ['#17192f','#514364','#28203e','#71618d','#b59dcc','#504369','#201934'],
  ['#93c7d9','#faf2e2','#7f9eac','#f8f7ed','#b9d6db','#6e95a3','#466673']
];

let board, walk, index, n, palette;
let hint, timer, motion, frame, audio, pointer;
let still = matchMedia('(prefers-reduced-motion: reduce)').matches;
let reveal = false;
const clips = {};
const playing = new Set();
const W = 1000, H = 918;
const topY = 144, sideX = 116, span = W - 2 * sideX;
let dx, dy;

function sound(name) {
  if (!audio || byId('sound').getAttribute('aria-pressed') !== 'true') return;
  if (!clips[name]) {
    const bytes = Uint8Array.from(atob(sounds[name]), x => x.charCodeAt(0));
    const pcm = new DataView(bytes.buffer);
    const buffer = audio.createBuffer(1, bytes.length / 2, 24000);
    const channel = buffer.getChannelData(0);
    for (let i = 0; i < channel.length; i++) channel[i] = pcm.getInt16(i * 2, true) / 32768;
    clips[name] = buffer;
  }
  const cue = audio.createBufferSource();
  cue.buffer = clips[name];
  cue.connect(audio.destination);
  playing.add(cue);
  cue.onended = () => playing.delete(cue);
  cue.start();
}

function circle(x,y,r,fill,sy=1) {
  ctx.fillStyle = fill;
  ctx.beginPath(); ctx.ellipse(x,y,r,r*sy,0,0,Math.PI*2); ctx.fill();
}
function rect(x,y,w,h,fill) {
  ctx.fillStyle = fill;
  ctx.fillRect(x,y,w,h);
}
function polygon(points, fill) {
  ctx.fillStyle = fill;
  ctx.beginPath();
  points.forEach(([x,y],i) => i ? ctx.lineTo(x,y) : ctx.moveTo(x,y));
  ctx.closePath(); ctx.fill();
}
function diamond(x,y,rx,ry,fill) {
  polygon([[x,y-ry],[x+rx,y],[x,y+ry],[x-rx,y]],fill);
}
function glow(x,y,r,color) {
  const gradient = ctx.createRadialGradient(x,y,0,x,y,r);
  gradient.addColorStop(0,color);
  gradient.addColorStop(1,color.slice(0,7)+'00');
  circle(x,y,r,gradient);
}
function world(cell) {
  return [sideX + (cell%n + .5)*dx, topY + (n - Math.floor(cell/n) - .5)*dy];
}
const route = () => walk.route(byId('collect').checked);
// Keep all large silhouettes behind the board and the small flourishes off the paths.
function skyline(hill) {
  const sunlit = palette[3], shade = palette[6];
  ctx.save();
  for (const [x,y,scale] of [[392,105,.46],[650,64,.63],[786,103,.52],[932,72,.86],
                              [40,204,1.1],[964,405,1.17],[42,570,.91]]) {
    ctx.save();
    ctx.translate(x,y); ctx.scale(scale,scale);
    ctx.globalAlpha = scale > 1 ? .66 : .49;
    switch(board.biome) {
      case 0: { // A stepped aqueduct
        rect(-29,22,58,48,hill);
        rect(6,22,23,48,shade);
        polygon([[-38,22],[0,-8],[38,22]],shade);
        rect(-39,22,78,6,sunlit);
        ctx.lineWidth=16; ctx.strokeStyle=hill;
        for (const u of [-43,43]) {
          ctx.beginPath(); ctx.arc(u,112,42,Math.PI,2*Math.PI);
          ctx.lineTo(u+42,324); ctx.moveTo(u-42,112); ctx.lineTo(u-42,324); ctx.stroke();
        }
        rect(-91,54,182,9,hill);
        rect(-91,52,182,3,sunlit);
        break;
      }
      case 1: { // Hanging terraces
        for (const [u,v,r] of [[0,0,46],[-28,98,27],[38,156,19]]) {
          polygon([[u-r,v],[u+r,v],[u+r*.36,v+r],[u-r*.43,v+r]],shade);
          for (let i=0;i<5;i++) {
            const xx=u+r*(i-2)*.38, len=r*(1.55+Math.sin(i*5)*.8);
            rect(xx,v,2,len,hill);
            for(let j=8;j<len;j+=11) circle(xx+(j%2?3:-3),v+j,4,hill,1.4);
            circle(xx,v-7-i%2*10,r*.34,hill);
          }
          circle(u,v,r,sunlit,.11);
          rect(u-2,v-70,4,62,shade);
          circle(u,v-62,r*.52,hill);
          circle(u-14,v-55,r*.39,hill);
        }
        break;
      }
      case 2:
        for(const [u,v,r] of [[-37,82,23],[27,57,24],[0,0,32]]) {
          polygon([[u,v],[u+r,v+53],[u+r*.7,366],[u-r,360],[u-r,v+53]],hill);
          polygon([[u,v],[u+8,v+63],[u-r, v+53]],sunlit);
          polygon([[u+8,v+63],[u+r,v+53],[u+r*.7,366],[u+8,366]],shade);
          polygon([[u,v],[u+r,v+53],[u+8,v+63]],'#92eeff');
        }
        break;
      case 3:
        ctx.strokeStyle='#d7a6ff'; ctx.lineWidth=2;
        for(const r of [33,42]) {
          ctx.beginPath();ctx.arc(0,0,r,-.2,Math.PI*1.74);ctx.stroke();
        }
        diamond(0,0,12,25,'#eac6ff');diamond(4,0,8,21,hill);
        polygon([[-29,74],[0,46],[29,74],[12,294],[-12,294]],shade);
        polygon([[0,46],[29,74],[12,294],[0,294]],hill);
        rect(-29,83,58,4,'#ba92ff');
        break;
      case 4:
        rect(-4,-36,8,203,shade);
        for(let j=0;j<3;j++){
          const r=33+12*j,v=j*49;
          rect(-r*.53,v,r*1.06,54,sunlit);
          rect(0,v,r*.53,54,hill);
          polygon([[-r,v+20],[0,v-17],[r,v+20],[0,v+11]],shade);
          polygon([[-r,v+20],[0,v-17],[0,v+11]],'#63a8ac');
        }
        for(const [u,v,r] of [[-38,166,40],[27,152,36],[7,182,61]])circle(u,v,r,'#fffaf1',.67);
        break;
    }
    ctx.restore();
  }
  ctx.restore();
}

function sky() {
  const [upper,lower,hill] = palette;
  const wash = ctx.createLinearGradient(0,0,0,H);
  wash.addColorStop(0,upper); wash.addColorStop(.62,lower); wash.addColorStop(1,upper);
  rect(0,0,W,H,wash);
  glow(192,91,174,'#fff8d579');
  circle(192,91,54,'#fff3c8');
  if (board.biome === 3) circle(214,79,47,upper);
  for (let i=0; i<3; i++) {
    ctx.globalAlpha = .07 + i*.05;
    polygon([[0,246+i*164],[93,188+i*161],[339,420+i*120],[624,390+i*125],
      [924,203+i*144],[1000,249+i*120],[1000,H],[0,H]],hill);
  }
  ctx.globalAlpha = 1;
  // Light the sky in discrete steps so a stationary board never needs a frame loop.
  const progress = 1 - walk.crystals.size / Math.max(1, board.crystals.length);
  const tint = ['#ffbc55','#77f5c5','#86f3ff','#bc8aff','#fff9bd'][board.biome];
  ctx.save();
  ctx.globalAlpha = walk.won ? .96 : progress * .7;
  glow(192,91,352,walk.won ? '#ffed99' : tint);
  glow(872,203,299,tint);
  ctx.restore();
  skyline(hill);
  for(let i=0; i<board.crystals.length-walk.crystals.size; i++) {
    const offset = i - (board.crystals.length - 1) / 2;
    const x = 500 + offset * 66, y = 41 + offset * offset * 6;
    glow(x,y,52,tint);
    diamond(x,y,7,16,'#fffbea');
    diamond(x,y,14,4,'#fffbea');
  }
  for(let i=0;i<39;i++){
    const x=(i*397+81)%W, y=(i*157+59)%H;
    diamond(x,y,1+i%4,2+(i%4)*2,'#fff5d9ae');
  }
  ctx.save();
  ctx.shadowColor = '#34223b75';
  ctx.shadowBlur = 52*canvas.width/W; ctx.shadowOffsetY = 32*canvas.height/H;
  rect(sideX-2,topY+35,span+4,n*dy+20,palette[6]);
  ctx.restore();
  const bottom = topY+n*dy;
  rect(sideX-12,topY+10,span+24,n*dy+36,palette[6]);
  rect(sideX-18,topY-4,span+36,n*dy+40,palette[5]);
  const accent = ['#ffc477','#a3d18b','#97edff','#ca99ff','#fff8df'][board.biome];
  rect(sideX-18,bottom+20,span+36,4,accent);
  for (let i=0;i<n;i++) {
    const x=sideX+dx*(i+.5);
    if (board.biome===0) rect(x-dx*.33,bottom+24,dx*.66,10,palette[4]);
    else if (board.biome===1) {
      const len=26+i%3*11;
      rect(x,bottom+24,2,len,palette[5]);
      for(let j=0;j<len;j+=9) diamond(x+(j%2?4:-4),bottom+28+j,6,8,accent);
    } else diamond(x,bottom+32,5,board.biome===2?14:7,accent);
  }
  rect(sideX-18,topY-13,span+36,n*dy+26,palette[4]);
}

function wall(x,y,w,h,gate=false) {
  const fraction = gate && board.bridge && walk.wallLeft && !still ? walk.wallLeft / board.gateTicks : 1;
  const lift = dx*.135*fraction;
  rect(x+4,y+h,w,6,'#3926342e');
  rect(x,y-lift,w,h+lift,gate?'#ab5c19':palette[5]);
  rect(x,y-lift,w,h,gate?'#fdb037':palette[4]);
  rect(x,y-lift,w,2,'#fff3cf82');
  rect(x,y-lift+h-2,w,2,'#7639321f');
}
function jewel(x,y) {
  const s = dx*.135;
  circle(x,y+s*.72,s*.75,'#63372b47',.42);
  glow(x,y,s*2.1,'#fff185cf');
  diamond(x,y-s*.27,s,s*1.46,'#99510c');
  diamond(x,y-s*.34,s*.86,s*1.29,'#ffb11b');
  polygon([[x-s*.88,y-s*.34],[x,y-s*1.63],[x+s*.25,y-s*.34]],'#fff7b3');
  polygon([[x+s*.25,y-s*.34],[x+s*.88,y-s*.34],[x,y+s*.95]],'#e67212');
}
function arch(x,y) {
  const r=dx*.205, base=y+dy*.26, mid=y;
  glow(x,mid,r*2,'#ffda52ce');
  for (const [color,width,offset] of [['#9e5521',.53,.13],['#ffbe42',.43,0],['#fff4ab',.094,-.1]]){
    ctx.lineWidth = width*r; ctx.strokeStyle = color;
    ctx.beginPath(); ctx.moveTo(x-r,base);
    ctx.arc(x,mid+offset*r,r,Math.PI,2*Math.PI);
    ctx.lineTo(x+r,base); ctx.stroke();
  }
  diamond(x,mid-r,dx*.065,dx*.088,'#fff6c4');
}
function orb(x,y,turn) {
  const r = dx*.252;
  circle(x+r*.12,y+r*.21,r*1.1,'#33263250',.55);
  y -= r*.33;
  const glass = ctx.createRadialGradient(x-r*.35,y-r*.5,0,x,y,r);
  glass.addColorStop(0,'#f4ffff'); glass.addColorStop(.21,'#82f1dc');
  glass.addColorStop(.68,'#069594'); glass.addColorStop(1,'#054f58');
  circle(x,y,r,glass);
  ctx.save(); ctx.translate(x,y); ctx.rotate(turn);
  ctx.strokeStyle='#f6db88'; ctx.lineWidth=r*.065;
  ctx.beginPath(); ctx.moveTo(-r*.97,r*.17);
  ctx.bezierCurveTo(-r*.45,r*.76,r*.15,-r*.69,r*.95,-r*.21); ctx.stroke();
  ctx.restore();
  circle(x-r*.39,y-r*.48,r*.123,'#ffffff');
}

function river() {
  const [x,y] = world(board.bridge[1]);
  const water = ctx.createLinearGradient(0,y-dy/2,0,y+dy/2);
  water.addColorStop(0,'#184753');
  water.addColorStop(.42,'#358782');
  water.addColorStop(.95,'#53aaa0');
  water.addColorStop(1,'#247777');
  rect(sideX,y-dy/2,span,dy,water);
  for (let i=0;i<56;i++) {
    const a=sideX+6+(i*83)%(span-42), b=y+dy*((i*37%87)/100-.42);
    rect(a,b,8+i%24,1.6,'#c4f6e33d');
  }
  for (let i=0;i<n;i++) {
    const px=sideX+(i+.38)*dx;
    if (Math.abs(px-x)<dx*.74 || board.lilies.some(([col]) => col===i)) continue;
    const py=y+dy*(i%2 ? .16 : -.18);
    circle(px,py+4,dx*.16,'#13455388',.64);
    circle(px,py,dx*.16,'#73a656',.64);
    circle(px+dx*.2,py+dy*.13,dx*.086,'#9bbc62',.64);
  }
  board.lilies.forEach(([col,row],i)=>{
    const px=sideX+(col+.5)*dx, py=topY+(n-row-.5)*dy;
    const r=dx*(board.lilies.length>=5 ? .155 : .21);
    circle(px,py+4,r,'#13455388',.69);
    circle(px,py,r,'#8bb764',.69);
    polygon([[px,py],[px+r,py-r*.23],[px+r,py+r*.24]],'#338480');
    if (walk.crystals.has(board.crystals[i])) {
      diamond(px,py-3,r*.22,r*.39,'#f49a8d');
      diamond(px,py-5,r*.15,r*.29,'#fff2cf');
    } else {
      glow(px,py,r*1.75,'#ffdf9588');
      for(let k=0;k<8;k++)
        circle(px+Math.cos(k*Math.PI/4)*r*.48,py+Math.sin(k*Math.PI/4)*r*.34,
          r*.29,k%2?'#fff1da':'#ffb0a1',.84);
      circle(px,py,r*.26,walk.bridgeOpen?'#fffce6':'#f7bc47',.88);
    }
  });
  // Draw the turntable in board space so the deck spans both banks only after locking.
  ctx.save();
  ctx.translate(x,y);
  ctx.scale(dx,dy);
  circle(0,.04,.46,'#173b43');
  circle(0,0,.45,'#d3a451');
  circle(0,0,.405,'#195353');
  const t=walk.bridgeOpen ? 1 : still || !walk.turnLeft ? 0 : 1-walk.turnLeft/board.bridgeTicks;
  ctx.rotate((1-t*t*(3-2*t))*Math.PI/2);
  rect(-.33,-.53,.66,1.06,'#8c552b');
  for(let i=0;i<7;i++) rect(-.26,-.516+i*.15,.52,.136,i%2?'#f7dda7':'#edd1a0');
  for(const a of [-.32,.27]) {
    rect(a,-.53,.05,1.06,'#ffc658');
    for(const b of [-.44,0,.44]) circle(a+.024,b,.028,'#fff3ba');
  }
  diamond(0,0,.125,.125,'#216763');
  diamond(0,0,.068,.068,'#ffd676');
  ctx.restore();
}

function face(c,x,y) {
  const { gateOpen, jumped, crystals } = walk;
  if(board.forks?.includes(c)) {
    ctx.save();
    ctx.translate(x,y);
    ctx.scale(dx,dy);
    for (let i=0;i<8;i++) {
      polygon([[-.051,-.207],[0,-.355],[.051,-.207]],'#a44924');
      ctx.rotate(Math.PI/4);
    }
    circle(0,0,.19,'#9d491f');
    circle(0,0,.145,'#feb329');
    circle(0,0,.07,'#fff4b8');
    ctx.restore();
  }
  if(c===board.start) diamond(x,y,dx*.33,dy*.34,'#72cbb3');
  if(c===board.goal) {
    if (board.light) {
      ctx.lineWidth = dx*.055;
      for (let i=0; i<32; i++) {
        ctx.beginPath();
        ctx.strokeStyle = i%4 ? '#d6b6ff' : '#ffcb65';
        ctx.ellipse(x,y,dx*.415,dy*.415,0,i*Math.PI/16,(i+.78)*Math.PI/16);
        ctx.stroke();
      }
    }
    arch(x,y);
  }
  if (c===board.trigger) {
    diamond(x,y,dx*.39,dy*.4,'#1c546a');
    diamond(x,y,dx*.31,dy*.33,walk.switched?'#477774':'#27bed3');
    diamond(x,y,dx*.18,dy*.20,'#c6ffff');
    diamond(x,y,dx*.085,dy*.1,'#16798a');
  }
  if(board.bridge ? c===board.bridge[0] : c===board.gate?.[0] && !gateOpen) {
    if (walk.armed) glow(x,y,dx*.64,'#f5c744cf');
    diamond(x,y,dx*.35,dy*.37,'#b85f16');
    diamond(x,y,dx*.28,dy*.3,'#ffbc39');
    diamond(x,y,dx*.12,dy*.13,'#ffef9a');
  }
  if (board.portal?.includes(c) && !jumped) {
    diamond(x,y,dx*.39,dy*.39,'#cb92ff');
    diamond(x,y,dx*.30,dy*.30,'#392060');
    if (c===board.portal[0]) diamond(x,y,dx*.155,dy*.155,'#faf1ec');
  }
  if (c===board.wind && board.guide) {
    ctx.save();
    ctx.translate(x,y);
    ctx.scale(dx,dy);
    circle(0,0,.408,'#145d64');
    circle(0,0,.364,'#7dd3c7');
    for (let k=0; k<4; k++) {
      polygon([[0,-.342],[.132,-.14],[.04,-.17],[0,-.065],[-.062,-.20]],'#136567');
      ctx.rotate(Math.PI/2);
    }
    circle(0,0,.085,'#ffdc80');
    ctx.restore();
    return;
  }
  const tile=board.iceCells?.includes(c)?'#67c9ff':board.sandCells?.includes(c)?'#e59134':c===board.wind?'#1f938b':null;
  if(tile) {
    diamond(x,y,dx*.36,dy*.35,tile);
    for(const k of [-1,0,1]) diamond(x+k*dx*.096,y,dx*.035,dy*.11,'#fffcea');
  }
  if (crystals.has(c)) jewel(x,y);
}

function draw(now=performance.now()) {
  const { pearl, won, lit, seen } = walk;
  cancelAnimationFrame(frame);
  ctx.setTransform(canvas.width/W,0,0,canvas.height/H,0,0);
  sky();
  const fog=board.light && !reveal && !still;
  const visible=c=>!fog || seen.has(c) || c===board.goal;
  const thickness=Math.max(7,dx*.107);
  for(let c=0;c<n*n;c++) {
    const [x,y]=world(c);
    rect(x-dx/2,y-dy/2,dx+1,dy+1,visible(c)?palette[3]:'#201b34');
    if(!visible(c)) continue;
    rect(x-dx/2,y-dy/2,dx,1.5,'#5f3a3321');
    rect(x-dx/2,y-dy/2,1.5,dy,'#5f3a3321');
    if(fog && lit.has(c)) glow(x,y,dx*.65,'#6cbeff69');
    face(c,x,y);
    if(fog && !lit.has(c) && c!==board.goal) rect(x-dx/2,y-dy/2,dx,dy,'#1e1b3a84');
  }
  if (board.bridge) river();
  const beacon = walk.won ? board.goal : walk.bridgeOpen ? board.bridge?.[1] :
    walk.gateOpen ? board.gate?.[0] : null;
  if (beacon != null && visible(beacon)) {
    const [x,y] = world(beacon);
    glow(x,y,dx*.9,walk.won ? '#ffe482a6' : '#91ffe375');
  }
  // Draw a closed edge once, including edges touching a corridor in memory.
  for(let c=0;c<n*n;c++) {
    const [x,y]=world(c), left=x-dx/2, top=y-dy/2;
    function edge(other,vertical) {
      if (other!=null && walk.linked(c,other)) return;
      if (vertical && other!=null && board.bridge && Math.floor(c/n)===Math.floor(board.bridge[1]/n)) return;
      if (other!=null && !visible(c) && !visible(other)) return;
      const gate=board.gate && board.gate.includes(c) && board.gate.includes(other);
      const ox=left+(vertical ? dx : 0), oy=top;
      wall(ox-thickness/2,oy-thickness/2,vertical?thickness:dx+thickness,vertical?dy+thickness:thickness,gate);
    }
    edge(c%n===n-1?null:c+1,true);
    edge(c+n>=n*n?null:c+n,false);
    if(c%n===0) wall(left-thickness/2,top-thickness/2,thickness,dy+thickness);
    if(c<n) wall(left-thickness/2,top+dy-thickness/2,dx+thickness,thickness);
  }
  if(hint && !won) {
    let prev=world(pearl);
    for(const c of route()) {
      const pos=world(c);
      for(const ratio of [.38,.65]) {
        const x=prev[0]+(pos[0]-prev[0])*ratio, y=prev[1]+(pos[1]-prev[1])*ratio;
        diamond(x,y,dx*.072,dx*.06,'#593d34');
        diamond(x,y,dx*.051,dx*.04,'#ffdb4b');
      }
      prev=pos;
    }
  }
  let [x,y]=world(pearl), angle=-.5;
  if (motion && !still) {
    const t=Math.max(0,Math.min(1,(now-motion.time)/175));
    const blend=t*t*(3-2*t);
    if (motion.jump && t<1) {
      glow(x,y,dx*(1-t),'#dbbfffec');
    } else if (!motion.jump) {
      x=motion.x+(x-motion.x)*blend; y=motion.y+(y-motion.y)*blend;
      angle+=Math.PI*(1-blend);
    }
    if (t<1) frame=requestAnimationFrame(draw);
    else motion=null;
  }
  orb(x,y,angle);
  if (won && !motion) {
    // The arch can be in the middle of the maze. Keep the pearl and the solved path visible.
    ctx.fillStyle='#113a3aed'; ctx.beginPath(); ctx.roundRect(681,27,288,72,36);ctx.fill();
    ctx.font='38px Georgia';ctx.textAlign='center';ctx.fillStyle='#fff7e4';ctx.fillText('Arch reached',825,76);
  }
}


const keys = { ArrowUp:'up', ArrowRight:'right', ArrowDown:'down', ArrowLeft:'left',
  w:'up', d:'right', s:'down', a:'left' };
const number = x => String(x).padStart(2,'0');

function refresh(message = '') {
  const { pearl, won, moves, crystals } = walk;
  const collected = board.crystals.length - crystals.size;
  byId('moves').textContent = moves;
  byId('count').textContent = collected + ' / ' + board.crystals.length;
  byId('hint').setAttribute('aria-pressed', hint);
  byId('hint').disabled = won;
  const complete = chapter && cleared.size === boards.length;
  byId('auto').textContent = won ? (complete ? 'Replay chapter' : boards.length>1?'Next maze':'Play again') : timer?'Pause':'Follow route';
  byId('still').setAttribute('aria-pressed', still);
  byId('full').checked = still || reveal;
  byId('full').disabled = still;
  const choices = Object.keys(directions).filter(dir => walk.linked(pearl,walk.neighbor(dir)));
  const position = 'Column ' + (pearl%n+1) + ', row ' + (Math.floor(pearl/n)+1) + ' from bottom.';
  const first = hint && route()[0];
  const hintText = hint && Number.isInteger(first) ? ' Move ' + choices.find(d => walk.neighbor(d)===first) + ' next.' : '';
  if (board.bridge) {
    const south = [...crystals].filter(c => c < board.bridge[1]).length;
    const finish = complete ? 'Hanging Garden complete. All three crossings are open.'
      : chapter ? 'Crossing complete. Next up is ' + boards[nextPuzzle()].title + '.'
      : crystals.size ? 'The arch is open. Try the longer route to find every crystal.' : 'Every water lily is in bloom.';
    byId('guide').textContent = won ? finish
      : walk.bridgeOpen ? (crystals.size ? 'The bridge is open. Look for optional crystals on the far bank.' : 'Follow the path to the golden arch.')
      : walk.turnLeft ? 'The deck is turning. Wait for the bridge to lock.'
      : board.trigger >= 0 && !walk.switched ? 'Find the blue switch to lower the amber wall.'
      : walk.wallLeft ? 'The amber wall is sliding down.'
      : south ? 'Collect the ' + (south===1 ? 'last crystal' : south + ' crystals') + ' on this bank to power the bridge.'
      : 'Roll onto the gold diamond to turn the bridge.';
    const par = byId('collect').checked ? board.collectionPar : board.par;
    const label = board.finale ? 'Garden finale' : board.mazeNumber ? 'Maze ' + number(board.mazeNumber) : 'Workshop';
    byId('code').textContent = label + '   ·   Par ' + par;
  }
  if (board.guide) {
    const par = byId('collect').checked ? board.collectionPar : board.par;
    byId('code').textContent = 'Maze ' + number(board.mazeNumber) + '   ·   Par ' + par;
    byId('guide').textContent = won ? names[board.biome] + ' complete.'
      : board.portal && walk.jumped ? 'The portal is spent. The outer bend now opens both ways.'
      : board.guide;
  }
  canvas.setAttribute('aria-label', 'Maze. Move with arrow keys or WASD. ' + position);
  byId('message').textContent = won
    ? 'Arch reached in ' + moves + ' moves with ' + collected + ' of ' + board.crystals.length + ' crystals.'
    : (message || (timer?'Following the route.':'You can go ' + choices.join(' or ') + '.')) + hintText;
  draw();
}
function pauseRoute() {
  clearInterval(timer);
  timer = null;
}
function nextPuzzle() {
  if (!chapter) return index + 1;
  for (let i=1; i<=boards.length; i++) {
    const next = (index + i) % boards.length;
    if (!cleared.has(next)) return next;
  }
  return 0;
}
function choose(i) {
  pauseRoute();
  cancelAnimationFrame(mechanismFrame);
  index = (i + boards.length) % boards.length;
  board = boards[index];
  n = board.size;
  dx = span/n;
  dy = 595/n;
  palette = palettes[board.biome];
  walk = new Walkthrough(board);
  hint = false;
  motion = pointer = null;
  byId('title').textContent = board.title || names[board.biome];
  byId('number').textContent = chapter ? 'Hanging Garden' : 'Maze ' + number(index+1) + ' / ' + number(boards.length);
  byId('island').selectedIndex = index;
  byId('guide').textContent = guides[board.biome];
  byId('size').textContent = n + ' × ' + n;
  byId('code').textContent = board.code || '';
  byId('code').style.color = board.light ? '#fff5da' : '#483324';
  byId('vision').hidden = !board.light;
  Array.from(byId('stops').children).forEach((dot,i) => {
    dot.setAttribute('aria-current', i===index);
    dot.classList.toggle('cleared', cleared.has(i));
  });
  refresh();
}

function animateMechanisms() {
  let last = performance.now();
  const ms = 1000 / board.tickRate;
  function step(now) {
    const ticks = Math.floor((now - last) / ms);
    if (ticks > 0) {
      last += ticks * ms;
      const wall = walk.wallLeft, bridge = walk.turnLeft;
      walk.advance(ticks);
      if (bridge && !walk.turnLeft) {
        sound('gate');
        refresh('Bridge locked. You can cross.');
      } else if (wall && !walk.wallLeft) refresh('The wall is down.');
      else if (!still) draw(now);
    }
    if (walk.waiting) mechanismFrame = requestAnimationFrame(step);
  }
  mechanismFrame = requestAnimationFrame(step);
}

function move(to) {
  if (walk.won) return;
  const [x,y] = world(walk.pearl);
  const waiting = walk.waiting;
  const event = walk.move(to);
  if (!event) {
    refresh('That way is closed. Choose a connected tile.');
    return;
  }
  const { gate, jump, picked } = event;
  motion = still ? null : { x, y, time:performance.now(), jump };
  let message = '';
  if (gate) {
    message = board.bridge ? 'Switch activated.' : 'Passage open. The gold wall is down.';
    sound('gate');
  }
  if (jump) {
    message = 'Portal used. You can now walk back.';
    sound('jump');
  }
  if (picked) {
    message += board.bridge ? ' A water lily opened.' : walk.crystals.size ? ' Crystal collected.' : ' All crystals collected.';
    sound(walk.crystals.size ? 'gem' : 'full');
  }
  if (walk.waiting && !waiting) animateMechanisms();
  if (walk.won) {
    pauseRoute();
    hint = false;
    if (chapter) {
      cleared.add(index);
      byId('stops').children[index].classList.add('cleared');
    }
    sound('finish');
  }
  refresh(message.trim());
}

boards.forEach((item,i) => {
  const id = chapter ? item.mazeNumber : i+1;
  byId('island').add(new Option(number(id) + ' · ' + (item.title || names[item.biome]), i));
  const dot = document.createElement('button');
  dot.setAttribute('aria-label','Maze ' + id + ', ' + (item.title || names[item.biome]));
  dot.onclick = () => choose(i);
  byId('stops').append(dot);
});
byId('stops').hidden = boards.length>5;
byId('island').hidden = document.querySelector('.navigation').hidden = boards.length===1;
byId('island').onchange = event => {
  choose(event.target.selectedIndex);
  canvas.focus({preventScroll:true});
};
byId('prev').onclick = () => choose(index-1);
byId('next').onclick = () => choose(index+1);
byId('restart').onclick = () => choose(index);
byId('auto').onclick = () => {
  if (walk.won) {
    const next = nextPuzzle();
    if (chapter && cleared.size === boards.length) cleared.clear();
    return choose(next);
  }
  if (timer) pauseRoute();
  else timer = setInterval(() => {
    const next = route()[0];
    if (Number.isInteger(next)) move(next);
    else if (!walk.waiting) { pauseRoute(); refresh('No route from here. Restart the maze.'); }
  }, 360);
  refresh();
};
byId('hint').onclick = () => {
  hint = !hint;
  refresh();
};
byId('collect').onchange = event => {
  refresh(event.target.checked ? 'Route set to collect all crystals.' : 'Route set to the arch.');
};
byId('sound').onclick = async event => {
  const button = event.currentTarget;
  const enable = button.getAttribute('aria-pressed')!=='true';
  button.setAttribute('aria-pressed', enable);
  button.textContent = enable ? 'Sound on' : 'Sound off';
  try {
    if (!audio) audio = new AudioContext();
    if (enable) {
      await audio.resume();
      sound('gem');
    } else {
      for (const cue of playing) cue.stop();
      await audio.suspend();
    }
  } catch {
    button.setAttribute('aria-pressed', false);
    button.textContent = 'No audio';
    button.disabled = true;
  }
};
byId('still').onclick = () => {
  still = !still;
  motion = null;
  refresh();
};
byId('full').onchange = event => {
  reveal = event.target.checked;
  refresh();
};
document.addEventListener('visibilitychange', () => {
  if (document.hidden && timer) {
    pauseRoute();
    refresh('Route paused.');
  }
});
document.addEventListener('keydown', event => {
  if (event.altKey || event.ctrlKey || event.metaKey || event.target.tagName==='SELECT') return;
  const dir = keys[event.key.length===1 ? event.key.toLowerCase() : event.key];
  if (!dir) return;
  event.preventDefault();
  pauseRoute();
  move(walk.neighbor(dir));
});
canvas.onpointerdown = event => {
  if (!event.isPrimary || event.button!==0) return;
  canvas.setPointerCapture(event.pointerId);
  pointer = { id:event.pointerId, x:event.clientX, y:event.clientY };
};
canvas.onpointercancel = () => { pointer = null; };
canvas.onpointerup = event => {
  if (pointer?.id!==event.pointerId) return;
  const sx = event.clientX-pointer.x, sy = event.clientY-pointer.y;
  pointer = null;
  pauseRoute();
  if (Math.max(Math.abs(sx),Math.abs(sy))>18) {
    const dir = Math.abs(sx)>Math.abs(sy) ? (sx>0?'right':'left') : (sy>0?'down':'up');
    move(walk.neighbor(dir));
  } else {
    const bounds = canvas.getBoundingClientRect();
    const x = Math.floor(((event.clientX-bounds.left)*W/bounds.width-sideX)/dx);
    const y = n-1-Math.floor(((event.clientY-bounds.top)*H/bounds.height-topY)/dy);
    move(x>=0 && y>=0 && x<n && y<n ? y*n+x : -1);
  }
};
choose(0);
new ResizeObserver(() => {
  const ratio = Math.min(3,window.devicePixelRatio || 1);
  canvas.width = Math.round(canvas.clientWidth*ratio);
  canvas.height = Math.round(canvas.clientHeight*ratio);
  draw();
}).observe(canvas);
