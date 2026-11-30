using System.Net;
using System.Text.Json;

namespace StardewAlchemy.Core.Story.Cutscenes;

/// <summary>
/// Builds one self-contained HTML page that plays a simulated cutscene: the map's walkable grid (no game art), labelled
/// placeholder actors, emotes, lines, sounds, fades and the camera frame, with play/pause, a scrubber, speeds and the
/// command list. It needs no network, so it opens from disk, on a phone, or published as a page.
/// </summary>
public static class PreviewPage
{
    public static string Build(Cutscene scene, SimResult sim, DateTime built, IReadOnlyList<PlannedKeyframe>? keyframes = null)
    {
        var data = new
        {
            id = scene.Id,
            title = scene.Title,
            location = scene.Location,
            eventId = scene.EventId,
            answers = scene.Answers,
            built = built.ToString("yyyy-MM-dd HH:mm"),
            length = sim.LengthTicks,
            skippable = sim.Skippable,
            map = sim.Map == null ? null : new { width = sim.Map.Width, height = sim.Map.Height, grid = sim.Map.Rows, warps = sim.Map.Warps },
            actors = sim.Actors.ToDictionary(kv => kv.Key, kv => kv.Value.Select(k => new { t = k.Tick, x = k.X, y = k.Y, f = k.Facing, fr = k.Frame, an = k.Anim, ms = k.AnimMs, v = k.Visible, p = k.Pose })),
            sprites = sim.Sprites.Select(sp => new { t = sp.Tick, e = sp.EndTick, n = sp.Sheet, x = sp.X, y = sp.Y, dx = sp.Dx, dy = sp.Dy, c = sp.Command }),
            beats = sim.Beats.Select(b => new { t = b.Tick, e = b.EndTick, k = b.Kind, a = b.Actor, x = b.Text, c = b.Command }),
            camera = sim.Camera.Select(c => new { t = c.Tick, x = c.X, y = c.Y }),
            commands = sim.Script.Commands.Select(c => new { i = c.Index, x = c.Text, t = sim.CommandTicks.TryGetValue(c.Index, out int ct) ? ct : -1 }),
            issues = sim.Issues.Select(i => new { s = i.Severity, c = i.Command, x = i.Text }),
            keys = (keyframes ?? Keyframes.Plan(scene, sim)).Select(k => new { o = k.Order, n = k.Name, t = k.SimTick + CutsceneSim.Ms(k.DelayMs), c = k.Command, l = k.Look, ch = k.Checks }),
            look = Keyframes.For(scene.Id).Look,
        };
        string json = JsonSerializer.Serialize(data).Replace("</", "<\\/");
        return Template
            .Replace("{{TITLE}}", WebUtility.HtmlEncode(scene.Title))
            .Replace("{{DATA}}", json);
    }

    /// <summary>An index page linking every scene's preview, with its length and problem counts.</summary>
    public static string Index(IEnumerable<(Cutscene Scene, SimResult Sim, string File)> scenes, DateTime built)
    {
        var rows = string.Join("\n", scenes.Select(s =>
        {
            int errors = s.Sim.Issues.Count(i => i.Severity == "error"), warnings = s.Sim.Issues.Count(i => i.Severity == "warning");
            string state = errors > 0 ? $"<span class=bad>{errors} error(s)</span>" : warnings > 0 ? $"<span class=warn>{warnings} warning(s)</span>" : "<span class=ok>ok</span>";
            return $"<tr><td><a href=\"{WebUtility.HtmlEncode(s.File)}\">{WebUtility.HtmlEncode(s.Scene.Title)}</a></td><td>{WebUtility.HtmlEncode(s.Scene.Location)}</td><td>{s.Sim.Seconds:0.0} s</td><td>{state}</td></tr>";
        }));
        return IndexTemplate.Replace("{{ROWS}}", rows).Replace("{{BUILT}}", built.ToString("yyyy-MM-dd HH:mm"));
    }

    private const string Style = """
<style>
:root{--bg:#f6f5f2;--panel:#fff;--ink:#1d1d1f;--muted:#6b6b70;--line:#dedcd6;--accent:#6a4fb3;--walk:#e9e4d6;--block:#9c968a;--water:#8fb3d9;--warp:#e7c35a;--door:#d98b4a;--bad:#b3261e;--warnc:#9a6b00;--okc:#2e7d32;--box:#2b2440;--boxink:#fff}
@media (prefers-color-scheme:dark){:root:not([data-theme=light]){--bg:#17161a;--panel:#211f25;--ink:#ecebef;--muted:#a3a1aa;--line:#38353e;--accent:#a990ff;--walk:#3a3630;--block:#1f1d1a;--water:#2c4a6b;--warp:#8a7228;--door:#7d4c24;--bad:#ff8a80;--warnc:#f2c14e;--okc:#81c784;--box:#3b3156;--boxink:#fff}}
:root[data-theme=dark]{--bg:#17161a;--panel:#211f25;--ink:#ecebef;--muted:#a3a1aa;--line:#38353e;--accent:#a990ff;--walk:#3a3630;--block:#1f1d1a;--water:#2c4a6b;--warp:#8a7228;--door:#7d4c24;--bad:#ff8a80;--warnc:#f2c14e;--okc:#81c784;--box:#3b3156;--boxink:#fff}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:15px/1.45 system-ui,-apple-system,Segoe UI,sans-serif}
main{max-width:1100px;margin:0 auto;padding:16px}h1{font-size:20px;margin:0 0 4px}.sub{color:var(--muted);font-size:13px;margin-bottom:12px}
.stage{position:relative;background:var(--panel);border:1px solid var(--line);border-radius:10px;overflow:hidden}
canvas{display:block;width:100%;height:auto}
.box{position:absolute;left:3%;right:3%;bottom:4%;background:var(--box);color:var(--boxink);border-radius:8px;padding:10px 14px;font-size:15px;display:none;box-shadow:0 2px 10px #0006}
.box b{display:block;font-size:12px;opacity:.8;margin-bottom:2px}
.toast{position:absolute;right:10px;top:10px;display:flex;flex-direction:column;gap:4px;align-items:flex-end}
.toast span{background:var(--box);color:var(--boxink);border-radius:999px;padding:2px 10px;font-size:12px}
.controls{display:flex;flex-wrap:wrap;gap:8px;align-items:center;margin:10px 0}
button,select{font:inherit;background:var(--panel);color:var(--ink);border:1px solid var(--line);border-radius:6px;padding:4px 10px;cursor:pointer}
input[type=range]{flex:1;min-width:160px;accent-color:var(--accent)}.time{font-variant-numeric:tabular-nums;color:var(--muted);min-width:96px}
.now{background:var(--panel);border:1px solid var(--line);border-radius:8px;padding:8px 12px;font-family:ui-monospace,Consolas,monospace;font-size:13px;overflow-wrap:anywhere}
.cols{display:grid;grid-template-columns:1fr 1fr;gap:16px;margin-top:16px}@media(max-width:760px){.cols{grid-template-columns:1fr}}
h2{font-size:15px;margin:0 0 6px}ol,ul{margin:0;padding-left:0;list-style:none}
.cmds li{font-family:ui-monospace,Consolas,monospace;font-size:12.5px;padding:3px 6px;border-radius:4px;cursor:pointer;overflow-wrap:anywhere}
.cmds li:hover{background:var(--line)}.cmds li.on{background:var(--accent);color:#fff}.cmds i{color:var(--muted);font-style:normal;margin-right:6px}
.cmds li.on i{color:#fff}.issues li{font-size:13px;padding:3px 0}.bad{color:var(--bad)}.warn{color:var(--warnc)}.ok{color:var(--okc)}.note{color:var(--muted)}
.legend{display:flex;flex-wrap:wrap;gap:10px;font-size:12px;color:var(--muted);margin-top:6px}.legend span::before{content:"";display:inline-block;width:10px;height:10px;border-radius:2px;margin-right:4px;vertical-align:-1px;background:var(--c)}
table{border-collapse:collapse;width:100%}td,th{text-align:left;padding:6px 8px;border-bottom:1px solid var(--line)}a{color:var(--accent)}
</style>
""";

    private const string Template = """
<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{{TITLE}}</title>
""" + Style + """
</head><body><main>
<h1 id="title"></h1><div class="sub" id="sub"></div>
<div class="stage"><canvas id="cv" width="960" height="540"></canvas><div class="box" id="box"><b id="who"></b><span id="say"></span></div><div class="toast" id="toast"></div></div>
<div class="legend" id="legend"></div>
<div class="controls"><button id="play">Play</button><input type="range" id="scrub" min="0" value="0"><span class="time" id="time"></span>
<select id="speed"><option value="0.5">0.5x</option><option value="1" selected>1x</option><option value="2">2x</option><option value="4">4x</option></select></div>
<div class="now" id="now"></div>
<div class="cols"><div><h2>Key moments</h2><ol class="cmds" id="keys"></ol><h2 style="margin-top:14px">Commands</h2><ol class="cmds" id="cmds"></ol></div><div><h2>Problems</h2><ul class="issues" id="issues"></ul><h2 style="margin-top:14px">What the scene gives</h2><ul class="issues" id="gives"></ul></div></div>
</main>
<script type="application/json" id="data">{{DATA}}</script>
<script>
const D=JSON.parse(document.getElementById('data').textContent);
const $=id=>document.getElementById(id);const css=n=>getComputedStyle(document.documentElement).getPropertyValue(n).trim();
$('title').textContent=D.title;
$('sub').textContent=`${D.location} · event ${D.eventId} · ${(D.length/60).toFixed(1)} s (approximate) · ${D.skippable?'skippable':'not skippable'}${D.answers?' · answers '+D.answers:''} · built ${D.built}${D.map?'':' · no map export yet: grid only'}`;
// The area to draw: the map plus wherever actors go and the camera looks, in tiles.
let x0=1e9,y0=1e9,x1=-1e9,y1=-1e9;const grow=(x,y)=>{x0=Math.min(x0,x);y0=Math.min(y0,y);x1=Math.max(x1,x);y1=Math.max(y1,y);};
if(D.map){grow(0,0);grow(D.map.width-1,D.map.height-1);}
for(const k of Object.values(D.actors))for(const p of k)grow(p.x,p.y);
for(const c of D.camera)if(c.x||c.y){grow(c.x-10,c.y-5.6);grow(c.x+10,c.y+5.6);}
x0=Math.floor(x0)-1;y0=Math.floor(y0)-1;x1=Math.ceil(x1)+1;y1=Math.ceil(y1)+1;
const W=x1-x0+1,H=y1-y0+1;const cv=$('cv');const ctx=cv.getContext('2d');
const T=Math.max(8,Math.min(40,Math.floor(1100/W)));cv.width=W*T;cv.height=Math.max(H*T,T*8);
$('legend').innerHTML=(D.map?[['--walk','walkable'],['--block','blocked'],['--water','water'],['--warp','warp'],['--door','door']]:[]).map(([c,n])=>`<span style="--c:var(${c})">${n}</span>`).join('')+'<span style="--c:transparent;border:1px dashed">camera (1280x720)</span>';
const palette=['#c0392b','#2e86c1','#239b56','#b9770e','#7d3c98','#117a65','#a04000','#2c3e50'];
const colorOf=n=>n==='farmer'?'#6a4fb3':palette[[...n].reduce((a,c)=>a+c.charCodeAt(0),0)%palette.length];
const keyAt=(keys,t)=>{let i=0;while(i+1<keys.length&&keys[i+1].t<=t)i++;return i;};
function actorAt(keys,t){const i=keyAt(keys,t),a=keys[i],b=keys[i+1];let x=a.x,y=a.y;
 if(b&&b.t>a.t&&(b.x!==a.x||b.y!==a.y)){const u=Math.min(1,Math.max(0,(t-a.t)/(b.t-a.t)));x=a.x+(b.x-a.x)*u;y=a.y+(b.y-a.y)*u;}
 let fr=a.fr;if(a.an&&a.an.length){fr=a.an[Math.floor((t-a.t)*1000/60/Math.max(1,a.ms))%a.an.length];}return{x,y,f:a.f,fr,v:a.v,p:a.p||''};}
function camAt(t){const c=D.camera;let i=0;while(i+1<c.length&&c[i+1].t<=t)i++;const a=c[i],b=c[i+1];if(b&&b.t>a.t&&t<b.t){const u=(t-a.t)/(b.t-a.t);return{x:a.x+(b.x-a.x)*u,y:a.y+(b.y-a.y)*u};}return a;}
const active=(t,k)=>D.beats.filter(b=>(!k||k.includes(b.k))&&b.t<=t&&t<Math.max(b.e,b.t+1));
const sym={'?':'?','!':'!','...':'…','heart':'♥','happy':'☺','sad':'☹','angry':'✖','music':'♪','sleep':'z','x':'✕','blush':'✿'};
let tick=0,playing=false,speed=1,last=0;$('scrub').max=D.length;
function draw(){const t=tick;ctx.setTransform(1,0,0,1,0,0);ctx.fillStyle=css('--panel');ctx.fillRect(0,0,cv.width,cv.height);
 let sx=0,sy=0;for(const b of active(t,['shake']))if(b.a===''||b.a)sx=(Math.random()-.5)*T*.3,sy=(Math.random()-.5)*T*.3;
 ctx.translate(sx-x0*T,sy-y0*T);
 const col={'.':css('--walk'),'#':css('--block'),'~':css('--water'),'W':css('--warp'),'D':css('--door')};
 if(D.map){for(let y=0;y<D.map.height;y++){const r=D.map.grid[y]||'';for(let x=0;x<r.length;x++){ctx.fillStyle=col[r[x]]||css('--block');ctx.fillRect(x*T,y*T,T,T);}}}
 ctx.strokeStyle=css('--line');ctx.lineWidth=1;for(let x=x0;x<=x1+1;x++){ctx.beginPath();ctx.moveTo(x*T,y0*T);ctx.lineTo(x*T,(y1+1)*T);ctx.stroke();}
 for(let y=y0;y<=y1+1;y++){ctx.beginPath();ctx.moveTo(x0*T,y*T);ctx.lineTo((x1+1)*T,y*T);ctx.stroke();}
 ctx.fillStyle=css('--muted');ctx.font=`${Math.max(8,T*.32)}px system-ui`;for(let x=x0;x<=x1;x+=5)ctx.fillText(x,x*T+2,y0*T+T*.4);for(let y=y0;y<=y1;y+=5)ctx.fillText(y,x0*T+2,y*T+T*.4);
 const c=camAt(t);if(c&&(c.x||c.y)){ctx.setLineDash([6,4]);ctx.strokeStyle=css('--accent');ctx.lineWidth=2;ctx.strokeRect((c.x-10+.5)*T,(c.y-5.625+.5)*T,20*T,11.25*T);ctx.setLineDash([]);}
 const pos={};for(const [n,keys] of Object.entries(D.actors)){const a=actorAt(keys,t);if(!a.v)continue;if(keys[0].t>t)continue;pos[n]=a;
  const px=a.x*T,py=a.y*T;let jump=0;for(const b of active(t,['jump']))if(b.a===n)jump=Math.sin(Math.PI*(t-b.t)/(b.e-b.t))*T*.5;
  ctx.fillStyle=colorOf(n);ctx.beginPath();ctx.roundRect(px+T*.1,py+T*.1-jump,T*.8,T*.8,T*.2);ctx.fill();
  ctx.fillStyle='#fff';const d=[[0,-1],[1,0],[0,1],[-1,0]][a.f]||[0,1];ctx.beginPath();ctx.arc(px+T*.5+d[0]*T*.25,py+T*.5+d[1]*T*.25-jump,T*.12,0,7);ctx.fill();
  ctx.fillStyle=css('--ink');ctx.font=`600 ${Math.max(9,T*.36)}px system-ui`;ctx.textAlign='center';ctx.fillText(n+(a.p?' ['+a.p+']':a.fr>=0?' #'+a.fr:''),px+T*.5,py+T*1.3);ctx.textAlign='left';}
 for(const sp of (D.sprites||[])){if(t<sp.t||t>=sp.e)continue;const u=t-sp.t,sx2=(sp.x+sp.dx*u)*T,sy2=(sp.y+sp.dy*u)*T;ctx.setLineDash([3,3]);ctx.strokeStyle=css('--warnc');ctx.lineWidth=1.5;ctx.strokeRect(sx2,sy2,T,T);ctx.setLineDash([]);ctx.fillStyle=css('--warnc');ctx.font=`${Math.max(8,T*.3)}px system-ui`;ctx.fillText(sp.n,sx2,sy2-2);}
 for(const b of active(t,['emote','above'])){const a=pos[b.a];if(!a)continue;const s=b.k==='emote'?(sym[b.x]||b.x):b.x;ctx.font=`600 ${Math.max(10,T*.5)}px system-ui`;
  const w=ctx.measureText(s).width+T*.4,bx=a.x*T+T*.5-w/2,by=a.y*T-T*.9;ctx.fillStyle='#fff';ctx.strokeStyle='#333';ctx.lineWidth=1.5;ctx.beginPath();ctx.roundRect(bx,by,w,T*.75,T*.2);ctx.fill();ctx.stroke();ctx.fillStyle='#222';ctx.textAlign='center';ctx.fillText(s,a.x*T+T*.5,by+T*.55);ctx.textAlign='left';}
 ctx.setTransform(1,0,0,1,0,0);let fade=0;for(const b of active(t,['fade'])){const u=(t-b.t)/Math.max(1,b.e-b.t);fade=b.x==='fade in'?1-u:u;}
 const lastFade=D.beats.filter(b=>b.k==='fade'&&b.e<=t).pop();if(!active(t,['fade']).length&&lastFade&&lastFade.x==='fade out')fade=1;
 if(fade>0){ctx.fillStyle=`rgba(0,0,0,${fade})`;ctx.fillRect(0,0,cv.width,cv.height);}
 const label=(txt,y)=>{ctx.font=`600 ${Math.max(12,T*.6)}px system-ui`;ctx.fillStyle='#fff';ctx.textAlign='center';ctx.fillText(txt,cv.width/2,y);ctx.textAlign='left';};
 for(const b of active(t,['overlay'])){ctx.fillStyle='rgba(60,40,90,.30)';ctx.fillRect(0,0,cv.width,cv.height);ctx.fillStyle='#fff';ctx.font=`${Math.max(10,T*.4)}px system-ui`;ctx.fillText('overlay: '+b.x,8,cv.height-8);}
 for(const b of active(t,['card'])){ctx.fillStyle='rgba(10,8,16,.92)';ctx.fillRect(0,0,cv.width,cv.height);label('card: '+b.x,cv.height/2);}
 for(const b of active(t,['title'])){ctx.fillStyle='rgba(0,0,0,.55)';ctx.fillRect(0,cv.height*.08,cv.width,T*1.4);label(b.x,cv.height*.08+T);}
 for(const b of active(t,['flash'])){ctx.fillStyle='rgba(255,255,255,.8)';ctx.fillRect(0,0,cv.width,cv.height);}
 const say=active(t,['speak','message','question','answer']).pop();$('box').style.display=say?'block':'none';
 if(say){$('who').textContent=say.k==='answer'?'You choose':say.k==='message'?'':say.k==='question'?'Question':say.a;const shown=Math.floor((t-say.t));$('say').textContent=say.k==='answer'?say.x:say.x.slice(0,Math.max(0,shown));}
 $('toast').innerHTML=active(t,['sound','music']).map(b=>`<span>♪ ${b.x.replace(/</g,'&lt;')}</span>`).join('');
 const cmd=D.commands.filter(c=>c.t>=0&&c.t<=t).pop();document.querySelectorAll('.cmds li').forEach(li=>li.classList.toggle('on',cmd&&+li.dataset.i===cmd.i));
 $('now').textContent=cmd?`#${cmd.i}  ${cmd.x}`:'';$('time').textContent=`${(t/60).toFixed(1)} / ${(D.length/60).toFixed(1)} s`;$('scrub').value=t;}
function frame(now){if(playing){tick+=Math.min(100,now-last)/1000*60*speed;if(tick>=D.length){tick=D.length;playing=false;$('play').textContent='Play';}}last=now;draw();requestAnimationFrame(frame);}
$('play').onclick=()=>{if(tick>=D.length)tick=0;playing=!playing;$('play').textContent=playing?'Pause':'Play';};
$('scrub').oninput=e=>{tick=+e.target.value;};$('speed').onchange=e=>{speed=+e.target.value;};
document.addEventListener('keydown',e=>{if(e.key===' '){e.preventDefault();$('play').click();}if(e.key==='ArrowRight')tick=Math.min(D.length,tick+30);if(e.key==='ArrowLeft')tick=Math.max(0,tick-30);});
$('cmds').innerHTML=D.commands.map(c=>`<li data-i="${c.i}" data-t="${c.t}"><i>${c.i}</i>${c.x.replace(/</g,'&lt;')}</li>`).join('');
$('cmds').onclick=e=>{const li=e.target.closest('li');if(li&&+li.dataset.t>=0)tick=+li.dataset.t;};
$('keys').innerHTML=D.keys.map(k=>`<li data-t="${k.t}"><i>${k.o}</i><b>${k.n.replace(/</g,'&lt;')}</b>${k.l?' &middot; '+k.l.replace(/</g,'&lt;'):''}${k.ch.length?' <span class=note>['+k.ch.join('; ').replace(/</g,'&lt;')+']</span>':''}</li>`).join('')||'<li class=note>none</li>';
$('keys').onclick=e=>{const li=e.target.closest('li');if(li&&+li.dataset.t>=0)tick=+li.dataset.t;};
const cls={error:'bad',warning:'warn',note:'note'};
$('issues').innerHTML=D.issues.length?D.issues.map(i=>`<li class="${cls[i.s]}">${i.s} at #${i.c}: ${i.x.replace(/</g,'&lt;')}</li>`).join(''):'<li class="ok">none found</li>';
const g=D.beats.filter(b=>b.k==='flag');$('gives').innerHTML=g.length?g.map(b=>`<li>#${b.c} ${b.x.replace(/</g,'&lt;')}</li>`).join(''):'<li class="note">nothing in the script (flags set in code when the event ends don\'t show here)</li>';
requestAnimationFrame(frame);
</script></body></html>
""";

    private const string IndexTemplate = """
<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Cutscene previews</title>
""" + Style + """
</head><body><main><h1>Stardew Alchemy cutscene previews</h1><div class="sub">Built {{BUILT}} from the mod's code by tools/CutscenePreview. Timing is approximate; the in-game recording is exact.</div>
<table><tr><th>Scene</th><th>Where</th><th>Length</th><th>Check</th></tr>
{{ROWS}}
</table></main></body></html>
""";
}
