import { readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

function waveform(wav) {
  // One peak per column, with equal space for all five sections.
  const columns = 400;
  const step = (wav.length - 44) / columns;
  const peaks = [];
  for (let col = 0; col < columns; col++) {
    let peak = 0;
    for (let i = 44 + col * step; i < 44 + (col + 1) * step; i += 2)
      peak = Math.max(peak, Math.abs(wav.readInt16LE(i)));
    peaks.push(Math.max(2, Math.round(96 * Math.sqrt(peak / 32768))));
  }
  return peaks;
}

export function writeListeningPage(directory, results) {
  const mixes = results.reports.filter(r => r.segments.length).map(r => ({
    name: r.name, file: r.file, seconds: r.segments[1].start,
    wave: waveform(readFileSync(join(directory, r.file))), segments: r.segments
  }));
  if (!mixes.length) return;
  // An optional prior render is only used for local comparisons.
  const prior = join(directory, 'Previous.wav');
  if (existsSync(prior)) {
    const data = readFileSync(prior);
    if (data.length === 44 + 60 * 48000 * 4 && data.toString('ascii', 8, 12) === 'WAVE')
      mixes.push({ name: 'Previous', file: 'Previous.wav', seconds: 12, wave: waveform(data) });
  }
  const page = `<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Beatitude • Listening room</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#f8f3e6;color:#173d3b;font:16px/1.45 system-ui,sans-serif}
main{max-width:940px;margin:auto;padding:34px 24px 56px}h1,h2{font:normal 46px Georgia,serif;margin:0}
header,nav,.time,.bar,.section{display:flex;align-items:center;justify-content:space-between;gap:12px}
small{font:bold 11px system-ui;letter-spacing:.15em;text-transform:uppercase}
header{margin:0 0 26px}header span{color:#955d30}.status{white-space:nowrap;padding:8px 13px;border:1px solid #b3c2ad;border-radius:25px}
article{background:linear-gradient(120deg,#143d3e,#0b5551);color:#fcf7e7;border-radius:24px;padding:28px 34px}
h2{font-size:32px}button,a{font:inherit;color:inherit;cursor:pointer}button{background:none;border:0;padding:10px 16px;border-radius:24px;font-weight:600}
button:focus-visible,a:focus-visible,input:focus-visible{outline:3px solid #e5884e;outline-offset:3px}
button:hover{background:#9cbaa932}nav{gap:0;flex-wrap:wrap;padding:3px;border-radius:26px;background:#06292869;font-size:14px}
nav [aria-pressed=true],#play{background:#ffda94;color:#143d3e}
#play{min-width:110px}#play:hover{background:#ffebbc}.scope{position:relative;height:125px;margin:20px 0 0}
svg,input{position:absolute;width:100%;height:100%;margin:0;inset:0}input{opacity:0;cursor:crosshair}
.scope:focus-within{outline:2px solid #ffda94}#played{clip-path:inset(0 100% 0 0)}.time{font-variant-numeric:tabular-nums;font-size:13px;color:#c5e4d8}
.bar{margin-top:17px}.bar span{flex:1;text-align:center;color:#dfece3;font-size:14px}
.section{margin:28px 0 10px}.section a{font-size:14px}
.row{width:100%;display:grid;grid-template-columns:62px 1fr 132px 80px;align-items:center;gap:10px;
border-radius:10px;text-align:left;padding:13px 14px;font-size:15px;border-bottom:1px solid #ded8c9;font-weight:400}
.row[aria-current=true]{background:#e1ebd9}.row strong{display:block;font-weight:650}.row .cue{color:#54716a;font-size:13px}
.row em{font:normal 13px system-ui;text-align:center;background:#d5e5cb;border-radius:20px;padding:4px}
.row .bad{background:#ffd4c2;color:#802a15}.number{font-variant-numeric:tabular-nums;font-size:13px}
footer{font-size:13px;color:#54716a;margin-top:16px}
@media(max-width:680px){main{padding:22px 14px}article{padding:20px 16px}.time:first-child,.lead{align-items:flex-start;flex-direction:column}
h1{font-size:clamp(24px,8.7vw,34px)}h2{font-size:26px}.row{grid-template-columns:39px 1fr 48px;gap:7px;padding:12px 6px}.peak{display:none}.bar span{display:none}
nav button{font-size:13px;padding:10px 12px}header{gap:6px}.status{font-size:10px;padding:6px;letter-spacing:.07em}.scope{height:95px}}
</style><main>
<header><div><small><span>Beatitude</span> &nbsp; / &nbsp; Studio</small><h1>Listening room</h1></div>
<small class="status">${results.passed ? '10/10 pass' : 'Review required'}</small></header>
<article><div class="section lead" style="margin:0"><h2 id="world">Stone Sanctuary</h2><nav id="mixes" aria-label="Listen to mix"></nav></div>
<div class="scope"><svg viewBox="0 0 1200 200" preserveAspectRatio="none" aria-hidden="true"><path id="background" stroke="#6baca2" stroke-width="2"/><path id="played" stroke="#ffda94" stroke-width="2"/></svg>
<input type="range" id="cursor" min="0" max="60" step=".1" aria-label="Seek in recording"></div>
<div class="time"><span id="position">0:00</span><span>48 kHz &nbsp; / &nbsp; Stereo PCM</span><span id="duration"></span></div>
<div class="bar"><button id="play">Play</button><span id="cue"></span><a id="file" download>Save WAV</a></div>
<audio id="audio" preload="metadata"></audio><div id="notice" role="status"></div></article>
<div class="section"><small>Jump to a biome</small><a href="AudioQuality.md">Full measurements</a></div><div id="chapters"></div>
<footer>Switch mixes to hear the same biome. Peak values refer to the rendered samples. Effects isolates the pearl, mechanisms and collectibles. Previous, when available, plays the earlier soundtrack for comparison.</footer>
</main><script>
const mixes = ${JSON.stringify(mixes)};
const get = id => document.getElementById(id);
const audio = get('audio'), slider = get('cursor');
const names = mixes[0].segments.map(s => s.world);
const descriptions = [
  ['Ceramic taps and the rolling pearl', 'Rising crystals and the gate', 'Glide across the ice', 'Portal sweep and long reflections', 'Wind platform and sand'],
  ['Tap, roll and two wall impacts', 'Three pickups and a gate', 'Stone to ice and back', 'A jump through the portal', 'Wind into sand']
];
let active, rows = [];
const stamp = v => Math.floor(v/60)+':'+String(Math.floor(v%60)).padStart(2,'0');
function sync(){
  const t = audio.currentTime || 0;
  const i = Math.min(4,Math.floor(t/active.seconds));
  get('position').textContent = stamp(t);
  slider.value = t;
  slider.setAttribute('aria-valuetext',stamp(t));
  get('played').style.clipPath='inset(0 '+(100-100*t/slider.max)+'% 0 0)';
  get('world').textContent=names[i];
  get('cue').textContent=descriptions[active.seconds===4?1:0][i];
  rows.forEach((el,k)=>el.setAttribute('aria-current',k===i));
}
function play(){audio.play().catch(e=>{if(e.name!=='AbortError')get('notice').textContent='Open the report in the same folder as the WAV files.'})}
function select(mix){
  if(active===mix)return;
  const offset=active ? (audio.currentTime || 0)/active.seconds : 0, resume=!audio.paused;
  active=mix; audio.src=mix.file; get('file').href=mix.file; get('notice').textContent='';
  slider.max=mix.seconds*5;
  get('duration').textContent=stamp(slider.max);
  const path=mix.wave.map((y,i)=>'M'+(3*i+1)+' '+(100-y)+'v'+(2*y)).join(' ');
  get('background').setAttribute('d',path); get('played').setAttribute('d',path);
  Array.from(get('mixes').children).forEach((b,k)=>b.setAttribute('aria-pressed',mixes[k]===mix));
  rows=names.map((name,i)=>{
    const s=mix.segments?.[i], ok=s&&!s.errors.length;
    const row=document.createElement('button'); row.className='row';
    row.innerHTML='<span class="number">'+stamp(i*mix.seconds)+'</span><span><strong>'+name+'</strong><span class="cue">'+descriptions[mix.seconds===4?1:0][i]+'</span></span>'+
      '<span class="peak number">'+(s?s.peakDbFS.toFixed(1)+' dBFS peak':'')+'</span><em class="'+(s&&!ok?'bad':'')+'">'+(s?(ok?'Pass':'Check'):'Prior')+'</em>';
    row.onclick=()=>{audio.currentTime=i*mix.seconds;play()};return row;
  });
  get('chapters').replaceChildren(...rows);
  audio.currentTime=offset*mix.seconds; sync(); if(resume)play();
}
mixes.forEach(m=>{const b=document.createElement('button');b.textContent=m.name;b.onclick=()=>select(m);get('mixes').append(b)});
get('play').onclick=()=>audio.paused?play():audio.pause();
slider.oninput=()=>{audio.currentTime=Number(slider.value);sync()};
audio.ontimeupdate=sync;audio.onplay=()=>get('play').textContent='Pause';audio.onpause=()=>get('play').textContent='Play';
select(mixes[0]);
</script></html>`;
  writeFileSync(join(directory, 'AudioQuality.html'), page);
}
