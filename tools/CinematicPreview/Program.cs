using System.Globalization;
using System.Text;
using System.Text.Json;
using StardewAlchemy.Core.Cinematics;

// Bakes every cinematic (HollowCinematics) into previews/cinematics/ (git ignores previews/):
//   <id>.html     a player: play, pause, scrub, 0.25x-2x, jump to each beat (open it in a browser from that folder)
//   <id>.json     every frame's draw list at 30 fps (the reel renderer, render_reel.py, draws GIFs and stills from it)
//   index.html    every cinematic with its length and draw cost
//   perf.json     per cinematic: most draws in a frame, sheets and their texture memory
// The player draws exactly the evaluator's output, the same list the game side draws. Exit code 1 if a shot uses a
// sheet that isn't in artwork/exports. See docs/cinematics.md.
// Usage: dotnet run --project tools/CinematicPreview [-- --fps 30]

string root = FindRoot();
string outDir = Path.Combine(root, "previews", "cinematics");
string art = Path.Combine(root, "artwork", "exports");
int fps = 30;
for (int i = 0; i < args.Length; i++)
    if (args[i] == "--fps" && i + 1 < args.Length) fps = int.Parse(args[++i], CultureInfo.InvariantCulture);
Directory.CreateDirectory(outDir);

var tileMaps = new Dictionary<string, object>();
var perf = new List<object>();
var index = new StringBuilder();
int errors = 0;
foreach (var cine in HollowCinematics.All())
{
    var missing = cine.Sheets().Where(s => !File.Exists(Path.Combine(art, s + ".png"))).ToList();
    foreach (var m in missing)
    {
        Console.WriteLine($"  error: {cine.Id} uses {m}.png, which is not in artwork/exports");
        errors++;
    }

    var frames = new List<object>();
    int maxOps = 0;
    float prev = float.NaN;
    var sheetsDrawn = new HashSet<string>();
    for (int f = 0; f <= (int)(cine.Length * fps); f++)
    {
        float t = f / (float)fps;
        var fr = Evaluator.Frame(cine, t, prev);
        prev = t;
        maxOps = Math.Max(maxOps, fr.Ops.Count + fr.Texts.Count);
        foreach (var o in fr.Ops) if (o.Kind == "sprite") sheetsDrawn.Add(o.Sheet);
        frames.Add(new
        {
            t = R(t),
            o = fr.Ops.Select(o => new object[] { o.Kind, o.Sheet, o.Sx, o.Sy, o.Sw, o.Sh, R(o.Dx), R(o.Dy), R(o.Scale), R(o.Rotation), R(o.Px), R(o.Py), R(o.Alpha), o.Color, o.Blend == Blend.Additive ? 1 : 0, o.FlipX ? 1 : 0 }),
            x = fr.Texts.Select(x => new object[] { x.Shown, x.Style, R(x.X), R(x.Y), R(x.Shake), R(x.Age), x.Full }),
            l = R(fr.Letterbox),
            f = R(fr.Fade),
            w = R(fr.Flash),
            c = fr.Cues.Select(q => q.Kind + ":" + q.Name),
        });
    }
    var maps = cine.TileMaps.ToDictionary(m => m.Id, m => (object)new { m.Sheet, m.Tile, m.Columns, m.Width, m.Height, m.Tiles });
    var data = new
    {
        id = cine.Id,
        title = cine.Title,
        length = cine.Length,
        fps,
        maps,
        marks = cine.Marks.Select(m => new { t = m.Time, m.Name, m.Look }),
        cues = cine.Cues.Select(q => new { t = q.Time, q.Kind, q.Name }),
        frames,
    };
    string json = JsonSerializer.Serialize(data);
    File.WriteAllText(Path.Combine(outDir, cine.Id + ".json"), json);
    File.WriteAllText(Path.Combine(outDir, cine.Id + ".html"), Player.Page(cine.Title, json));

    long texBytes = sheetsDrawn.Concat(cine.TileMaps.Select(m => m.Sheet)).Distinct()
        .Sum(s => { var (w, h) = PngSize(Path.Combine(art, s + ".png")); return (long)w * h * 4; });
    perf.Add(new { id = cine.Id, seconds = cine.Length, maxDrawsPerFrame = maxOps, sheets = sheetsDrawn.Count, textureKB = texBytes / 1024 });
    Console.WriteLine($"{cine.Id}: {cine.Length:0.0} s, up to {maxOps} draws a frame, {sheetsDrawn.Count} sheets, {texBytes / 1024} KB of textures");
    index.Append($"<li><a href=\"{cine.Id}.html\">{Esc(cine.Title)}</a> &middot; {cine.Length:0.0} s &middot; up to {maxOps} draws a frame &middot; {texBytes / 1024} KB textures</li>");
}

File.WriteAllText(Path.Combine(outDir, "perf.json"), JsonSerializer.Serialize(perf, new JsonSerializerOptions { WriteIndented = true }));
File.WriteAllText(Path.Combine(outDir, "index.html"),
    $"<!doctype html><meta charset=utf-8><title>Cinematic prototypes</title><body style=\"font:15px system-ui;background:#16131c;color:#e8e4f0;padding:24px\"><h1>Cinematic prototypes</h1><ul>{index}</ul><p>Built {DateTime.Now:yyyy-MM-dd HH:mm}. Art from artwork/exports.</p>");
Console.WriteLine($"Wrote {outDir}");
return errors > 0 ? 1 : 0;

static double R(float v) => Math.Round(v, 2);
static string Esc(string s) => System.Net.WebUtility.HtmlEncode(s);

static (int W, int H) PngSize(string path)
{
    if (!File.Exists(path)) return (0, 0);
    using var fs = File.OpenRead(path);
    var b = new byte[24];
    fs.ReadExactly(b);
    return ((b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19], (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23]);
}

static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "StardewAlchemy.sln")))
        dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Run inside the stardewalchemy checkout.");
}

static class Player
{
    public static string Page(string title, string json) => """
<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>TITLE</title>
<style>
:root{--bg:#121018;--panel:#1d1926;--text:#ece8f4;--muted:#a69fb8;--accent:#b9a6ff}
body{margin:0;background:var(--bg);color:var(--text);font:14px system-ui,sans-serif}
main{max-width:1000px;margin:0 auto;padding:16px}
canvas{width:100%;image-rendering:pixelated;background:#000;display:block;border-radius:6px}
.bar{display:flex;gap:8px;align-items:center;margin:10px 0;flex-wrap:wrap}
button,select{background:var(--panel);color:var(--text);border:1px solid #3a3350;border-radius:6px;padding:6px 10px;font:inherit;cursor:pointer}
input[type=range]{flex:1;min-width:160px}
.marks button{font-size:12px}
small{color:var(--muted)} #cues{color:var(--muted);font-size:12px;min-height:1.4em}
</style></head><body><main>
<h2 style="margin:4px 0 10px">TITLE</h2>
<canvas id="c" width="1280" height="720"></canvas>
<div class="bar"><button id="play">Pause</button><input id="scrub" type="range" min="0" step="1"><span id="time">0.0 s</span>
<select id="speed"><option>0.25</option><option>0.5</option><option selected>1</option><option>2</option></select></div>
<div class="bar marks" id="marks"></div>
<div id="cues"></div>
<p><small>Drawn from the same frame lists the game draws (Core evaluator, baked at the frame rate above). Sounds and music are listed, not played. Boxes are actors the game draws itself.</small></p>
</main>
<script>
const D = JSON;
const cv = document.getElementById('c'), g = cv.getContext('2d'); g.imageSmoothingEnabled = false;
const S = cv.width / 320; const imgs = {};
function img(n){ if(!imgs[n]){ const i = new Image(); i.src = '../../artwork/exports/' + n + '.png'; i.onload = () => draw(); imgs[n] = i; } return imgs[n]; }
for (const f of D.frames) for (const o of f.o) if (o[0] !== 'box') img(o[0] === 'tiles' ? D.maps[o[1]].Sheet : o[1]);
img('spirit-textbox');
const tint = {}; // cache of tinted sheet copies, key sheet|color
function tinted(name, color){
  if (color === 0xFFFFFF) return img(name);
  const k = name + '|' + color; if (tint[k]) return tint[k];
  const i = img(name); if (!i.complete || !i.naturalWidth) return i;
  const c = document.createElement('canvas'); c.width = i.naturalWidth; c.height = i.naturalHeight;
  const x = c.getContext('2d'); x.drawImage(i, 0, 0); x.globalCompositeOperation = 'multiply';
  x.fillStyle = '#' + color.toString(16).padStart(6, '0'); x.fillRect(0, 0, c.width, c.height);
  x.globalCompositeOperation = 'destination-in'; x.drawImage(i, 0, 0); return tint[k] = c;
}
function nine(x, y, w, h){ const i = img('spirit-textbox'); if(!i.complete) return; const k = 16;
  const sx=[0,k,48-k], sw=[k,48-2*k,k], dx=[x,x+k*S,x+w-k*S], dw=[k*S,w-2*k*S,k*S];
  for(let a=0;a<3;a++) for(let b=0;b<3;b++) g.drawImage(i, sx[a], sx[b], sw[a], sw[b], dx[a], [y,y+k*S,y+h-k*S][b], dw[a], [k*S,h-2*k*S,k*S][b]); }
function wrap(text, max){ const words = text.split(' '), lines = []; let cur = '';
  for (const w of words){ const t = cur ? cur + ' ' + w : w; if (g.measureText(t).width > max && cur){ lines.push(cur); cur = w; } else cur = t; }
  if (cur) lines.push(cur); return lines; }
// Text layout shared by every style: wrap the FULL line (so words never jump as letters appear), then show the
// first n letters, each placed by the width of everything before it on its line (kerning stays right).
function layout(full, maxW){ const words = full.split(' '), lines = []; let cur = '';
  for (const w of words){ const t = cur ? cur + ' ' + w : w; if (g.measureText(t).width > maxW && cur){ lines.push(cur); cur = w; } else cur = t; }
  if (cur) lines.push(cur); return lines; }
function reveal(lines, n, x0, y0, lh, center, each){ let left = n;
  lines.forEach((line, li) => { const w = g.measureText(line).width; const lx = center ? x0 - w/2 : x0;
    for (let i = 0; i < line.length && left > 0; i++, left--) each(line[i], lx + g.measureText(line.slice(0, i)).width, y0 + li*lh, li*100 + i);
    left--; }); }
function text(x){ const [shown, style, X, Y, shake, age, full] = x; const n = shown.length; g.textBaseline = 'top';
  if (style === 'spirit'){ const w = 280*S, h = 40*S, left = (X-140)*S, top = Y*S; nine(left, top, w, h);
    g.font = `bold ${8*S}px Georgia, serif`; const lines = layout(full, w - 24*S), lh = 11*S;
    const y0 = top + (h - lines.length*lh)/2 + S;
    g.shadowColor = '#7a5cff'; g.shadowBlur = 3*S; g.fillStyle = '#d8ccff';
    reveal(lines, n, left + 12*S, y0, lh, false, (ch, cx, cy, i) => g.fillText(ch, cx + shake*S*Math.sin(age*31 + i*1.7), cy + shake*S*Math.cos(age*27 + i*2.3)));
    g.shadowBlur = 0; return; }
  if (style === 'bossname' || style === 'title' || style === 'plate'){
    const size = style === 'title' ? 9 : style === 'plate' ? 6 : 6, ink = style === 'plate' ? '#4a2a1a' : style === 'title' ? '#f6ead0' : '#efe6ff';
    g.font = `bold ${size*S}px Georgia, serif`; const lines = layout(full, 300*S);
    const y0 = Y*S - lines.length*size*1.2*S/2;
    reveal(lines, n, X*S, y0, size*1.2*S, true, (ch, cx, cy) => { if (style !== 'plate'){ g.fillStyle = '#000'; g.fillText(ch, cx + S, cy + S); } g.fillStyle = ink; g.fillText(ch, cx, cy); });
    return; }
  g.font = `${6*S}px system-ui, sans-serif`; const lines = layout(full, 250*S);
  const h = (lines.length * 8 + 8) * S, top = Y*S; g.fillStyle = 'rgba(20,14,28,.82)'; g.fillRect((X-132)*S, top, 264*S, h);
  g.strokeStyle = '#6b5a8e'; g.lineWidth = S; g.strokeRect((X-132)*S, top, 264*S, h);
  g.fillStyle = '#f2ecff'; reveal(lines, n, (X-126)*S, top + 4*S, 8*S, false, (ch, cx, cy) => g.fillText(ch, cx, cy)); }
function drawOp(o){
  const [kind, sheet, sx, sy, sw, sh, dx, dy, sc, rot, px, py, a, color, add, flip] = o;
  g.globalAlpha = Math.max(0, Math.min(1, a)); g.globalCompositeOperation = add ? 'lighter' : 'source-over';
  if (kind === 'box'){ g.fillStyle = '#' + color.toString(16).padStart(6,'0'); g.fillRect(dx*S, dy*S, sw*sc*S, sh*sc*S);
    g.strokeStyle = '#ffd36b'; g.setLineDash([3,3]); g.strokeRect(dx*S, dy*S, sw*sc*S, sh*sc*S); g.setLineDash([]);
    g.fillStyle = '#ffd36b'; g.font = `${4*S}px system-ui`; g.fillText(sheet, dx*S + 2, dy*S - 2*S); return; }
  if (kind === 'tiles'){ const m = D.maps[sheet]; const i = tinted(m.Sheet, color); const t = m.Tile;
    for (let y = 0; y < m.Height; y++) for (let x = 0; x < m.Width; x++){ const n = m.Tiles[y*m.Width + x];
      const X = (dx + x*t*sc)*S, Y = (dy + y*t*sc)*S, W = Math.ceil(t*sc*S)+1; if (X > cv.width || Y > cv.height || X + W < 0 || Y + W < 0) continue;
      g.drawImage(i, (n % m.Columns)*t, Math.floor(n / m.Columns)*t, t, t, X, Y, W, W); } return; }
  const i = tinted(sheet, color);
  g.save(); g.translate(px*S, py*S); if (rot) g.rotate(rot);
  let x = (dx - px)*S, y = (dy - py)*S, w = sw*sc*S, h = sh*sc*S;
  if (flip){ g.scale(-1, 1); x = -x - w; }
  try { g.drawImage(i, sx, sy, sw, sh, x, y, w, h); } catch(e) {}
  g.restore(); }
let fi = 0, playing = true, last = performance.now(), acc = 0;
const scrub = document.getElementById('scrub'); scrub.max = D.frames.length - 1;
function draw(){ const f = D.frames[fi]; g.setTransform(1,0,0,1,0,0); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over';
  g.fillStyle = '#000'; g.fillRect(0, 0, cv.width, cv.height);
  for (const o of f.o) drawOp(o); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over';
  if (f.w > 0){ g.fillStyle = `rgba(255,255,255,${f.w})`; g.fillRect(0,0,cv.width,cv.height); }
  if (f.l > 0){ g.fillStyle = '#000'; g.fillRect(0, 0, cv.width, f.l*S); g.fillRect(0, cv.height - f.l*S, cv.width, f.l*S); }
  for (const x of f.x) text(x);
  if (f.f > 0){ g.fillStyle = `rgba(0,0,0,${f.f})`; g.fillRect(0,0,cv.width,cv.height); }
  scrub.value = fi; document.getElementById('time').textContent = f.t.toFixed(1) + ' s / ' + D.length.toFixed(1) + ' s';
  const cues = D.cues.filter(q => q.t <= f.t).slice(-3).map(q => q.Kind + ' ' + q.Name + ' @' + q.t.toFixed(1) + 's');
  document.getElementById('cues').textContent = cues.length ? 'Cues: ' + cues.join(' · ') : ''; }
function tick(now){ const dt = (now - last) / 1000; last = now;
  if (playing){ acc += dt * parseFloat(document.getElementById('speed').value) * D.fps;
    while (acc >= 1){ acc -= 1; fi = (fi + 1) % D.frames.length; } draw(); } requestAnimationFrame(tick); }
document.getElementById('play').onclick = e => { playing = !playing; e.target.textContent = playing ? 'Pause' : 'Play'; };
scrub.oninput = () => { fi = +scrub.value; draw(); };
for (const m of D.marks){ const b = document.createElement('button'); b.textContent = m.t.toFixed(1) + ' s ' + m.Name; b.title = m.Look;
  b.onclick = () => { fi = Math.round(m.t * D.fps); playing = false; document.getElementById('play').textContent = 'Play'; draw(); };
  document.getElementById('marks').appendChild(b); }
requestAnimationFrame(tick);
</script></body></html>
""".Replace("TITLE", System.Net.WebUtility.HtmlEncode(title)).Replace("const D = JSON;", "const D = " + json + ";");
}
