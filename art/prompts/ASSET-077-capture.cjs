// Captures art/drafts/ASSET-077/<run>/chapel-loop.html scenes as 24 s seamless loops, 1920x1080, 25 fps (600 frames, renderAt(t) per frame),
// encodes H.264 MP4 (review) and VP8 WebM without audio (copy it to unity/Assets/Hardlight/Art/Safehouse/chapel-<scene>-loop.webm; the draft copy is not kept), plus a poster JPEG at POSTER_T.
// Usage: node art/prompts/ASSET-077-capture.cjs <run> <scenes e.g. a,b,c> [frames=600]   (serves art/ over http on a free port)
// Other loops on the same pipeline: DIR=ASSET-083/r1 PAGE=stop-loop.html PREFIX=stop node art/prompts/ASSET-077-capture.cjs r1 bazaar,defector
const path = require('path'), fs = require('fs'), http = require('http'), { execFileSync } = require('child_process');
const pw = require('playwright');
const run = process.argv[2] || 'r1', scenes = (process.argv[3] || 'a,b,c').split(','), N = Number(process.argv[4] || 600), FPS = 25, POSTER_T = 2.0;
const root = path.join(__dirname, '..');   // serves art/ so a loop page can read canon plates (art/ui/canon); pages live under drafts/
const DIR = process.env.DIR || `ASSET-077/${run}`, PAGE = process.env.PAGE || 'chapel-loop.html', PREFIX = process.env.PREFIX || `ASSET-077-${run}`;
const MIME = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.jpg': 'image/jpeg', '.png': 'image/png' };
const srv = http.createServer((q, r) => { const f = path.join(root, decodeURIComponent(q.url.split('?')[0].split('#')[0])); if (!f.startsWith(root) || !fs.existsSync(f)) { r.writeHead(404); return r.end(); } r.writeHead(200, { 'content-type': MIME[path.extname(f)] || 'application/octet-stream' }); fs.createReadStream(f).pipe(r); });
srv.listen(0, async () => {
  const port = srv.address().port, out = path.join(root, 'drafts', DIR);
  const b = await pw.chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  try {
    for (const sc of scenes) {
      const p = await b.newPage({ viewport: { width: 1920, height: 1080 }, deviceScaleFactor: 1 });
      p.on('pageerror', e => console.error('page', e.message)); p.on('console', m => m.type() === 'error' && console.error('console', m.text()));
      await p.goto(`http://127.0.0.1:${port}/drafts/${DIR}/${PAGE}?capture#${sc}`);
      await p.evaluate(() => window.ready);
      const tmp = fs.mkdtempSync(path.join(require('os').tmpdir(), `a077-${sc}-`));
      for (let f = 0; f < N; f++) {
        const data = await p.evaluate(t => { window.renderAt(t); return document.getElementById('c').toDataURL('image/jpeg', 0.93); }, f / FPS);
        fs.writeFileSync(path.join(tmp, String(f).padStart(4, '0') + '.jpg'), Buffer.from(data.split(',')[1], 'base64'));
        if (f % 100 === 0) process.stdout.write(`${sc} ${f}/${N}\n`);
      }
      const poster = await p.evaluate(t => { window.renderAt(t); return document.getElementById('c').toDataURL('image/jpeg', 0.9); }, POSTER_T);
      fs.writeFileSync(path.join(out, `${PREFIX}-${sc}-poster.jpg`), Buffer.from(poster.split(',')[1], 'base64'));
      await p.close();
      const inp = ['-y', '-loglevel', 'error', '-framerate', String(FPS), '-i', path.join(tmp, '%04d.jpg')];
      execFileSync('ffmpeg', [...inp, '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', '-preset', 'slow', '-g', '600', '-keyint_min', '600', '-movflags', '+faststart', path.join(out, `${PREFIX}-${sc}-loop.mp4`)]);
      execFileSync('ffmpeg', [...inp, '-an', '-c:v', 'libvpx', '-b:v', '2600k', '-crf', '8', '-auto-alt-ref', '0', '-g', '600', path.join(out, `${PREFIX}-${sc}-loop.webm`)]);
      fs.rmSync(tmp, { recursive: true, force: true });
      console.log('done', sc);
    }
  } finally { await b.close(); srv.close(); }
});
