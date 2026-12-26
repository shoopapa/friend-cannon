#!/usr/bin/env python3
"""Real recordings for the games (see SOUND.md). Run it inside a game folder: python3 sfx.py <command>
  find  <words> [-n 20] [-max 15]        search the CC0 part of FSD50K. "dog bark", "bell|gong", label:Bark, -word excludes
  try   <words or ids> [-n 10] [-max 15] download, cut into events, and let an audio tagger say what each event sounds like
        -want "Bark|Dog" lists only events the tagger hears as that, best first; -len 0.2,2 limits their length; -loop judges steady stretches for loops; try @file runs one search per line
  sheet <words or ids> [-n 12]           picture with waveform + spectrogram of the candidates (path is printed)
  get   <id> <name> [start end]          cut, trim, fade, remove rumble, level -> Assets/Resources/Sfx/<name>/<n>.wav + SOURCES.tsv
  series <id> <name> [-n 6] [-len 0.06,0.9]  the n most typical events of one recording as variations (footsteps, knocks)
  loop  <id> <name> [start end] [-len 12]  seamless crossfaded loop (picks the steadiest part if no times are given); -even 1 levels swells
  check [folder] [-bad]                  tagger + clipping/noise/silence/length warnings for every final clip (-bad: only warnings)
  add   <names>                          ready-made recipes from Kit/sfx_extra.txt (no names = list them)
run   <file>                           many get/series/loop/drop lines at once (much faster)
  drop  <name> [n]                       remove a sound, or one variation of it
  get/loop options: -hp <Hz> high-pass, -db <dB> trim level, -file <wav> -title -by -url for another real CC0 library"""
import sys, os, json, csv, re, shutil, subprocess, urllib.request
HERE = os.path.dirname(os.path.realpath(__file__)); C = os.path.join(HERE, '..', '_cache', 'sfx'); C = os.path.realpath(C); VENV = os.path.join(C, 'venv', 'bin', 'python')
if os.path.realpath(sys.prefix) != os.path.realpath(os.path.join(C, 'venv')):
    if not os.path.exists(VENV):
        subprocess.check_call([sys.executable, '-m', 'venv', os.path.join(C, 'venv')]); subprocess.check_call([VENV, '-m', 'pip', 'install', '-q', 'numpy', 'scipy', 'soundfile', 'pillow', 'torch', 'transformers', 'safetensors'])
    os.execv(VENV, [VENV, '-I', os.path.realpath(__file__)] + sys.argv[1:])
import warnings; warnings.filterwarnings('ignore'); os.environ['HF_HUB_DISABLE_PROGRESS_BARS'] = os.environ['TQDM_DISABLE'] = '1'
import numpy as np, soundfile as sf
from scipy import signal
sys.stdout.reconfigure(line_buffering=True)
OUT, SR = 'Assets/Resources/Sfx', 32000; HF = 'https://huggingface.co/datasets/Fhrozen/FSD50k'
BADWORDS = r'synth|8.?bit|robot|\bgame|gaming|arcade|process|vocod|generat|artificial|retro|sci.?fi|laser|electronic|glitch|chiptune|reverse|granular|\bvst|plugin|pitch.?shift|distort|stretch|sine|oscillat|techno|\bloop\b|\bfx\b.*magic|alien|monster|zombie|space.?ship|effected|\bedited\b|\breverb|autotune|\bsex|orgasm|erotic|porn|text.to.speech|\btts\b'

BADDESC = r'synth|white noise gen|generated|i created some|sfxr|bfxr|reaktor|massive|serum\b|fm8|ableton|fruity|fl studio|psr|keyboard patch|vst|processed alongside|sound design|made from other|mash.?up|grabbed a few|other freesound|taken from|high pitched this|pitched|vocoder|paulstretch|\bsex'

def index():
    p = os.path.join(C, 'index.json')
    if os.path.exists(p): return json.load(open(p))
    size = {}
    for s in ('dev', 'eval'):
        u = HF.replace('/datasets', '/api/datasets') + f'/tree/main/clips/{s}?limit=1000'
        while u:
            with urllib.request.urlopen(u) as r:
                for f in json.load(r): size[os.path.basename(f['path'])[:-4]] = f['size']
                m = re.search(r'<([^>]+)>; rel="next"', r.headers.get('Link') or ''); u = m and m.group(1)
    M = os.path.join(C, 'meta'); lab, out = {}, {}; pp = json.load(open(f'{M}/pp_pnp_ratings_FSD50K.json'));
    for s in ('dev', 'eval'):
        for r in csv.DictReader(open(f'{M}/collection_{s}.csv')): lab[r['fname']] = (r['labels'], s)
        for i, d in json.load(open(f'{M}/{s}_clips_info_FSD50K.json')).items():
            if 'publicdomain/zero' not in d['license']: continue
            r = [x for v in pp.get(i, {}).values() for x in v]; l = lab.get(i, ('', s))[0]
            out[i] = dict(t=d['title'], d=re.sub(r'<[^>]+>|\s+', ' ', d['description'])[:400], g=d['tags'], by=d['uploader'], lic=d['license'], l=l.split(',') if l else [], s=s, r=round(sum(r) / len(r), 2) if r else 0, sec=round((size.get(i, 0) - 44) / 88200, 2))
    json.dump(out, open(p, 'w')); return out

def opt(a, k, d, f=float):
    if k in a: i = a.index(k); v = f(a[i + 1]); del a[i:i + 2]; return v
    return d
def search(a, n=20, mx=15):
    ix = index(); n = int(opt(a, '-n', n)); mx = opt(a, '-max', mx); mn = opt(a, '-min', 0)
    if a and all(re.fullmatch(r'\d+', x) for x in a): return [(i, ix[i]) for i in a if i in ix]
    words = ' '.join(a).lower().split(); res = []
    for i, d in ix.items():
        if not mn <= d['sec'] <= mx or d['sec'] <= 0: continue
        t, g, l, ds = d['t'].lower(), ' '.join(d['g']).lower(), ' '.join(d['l']).lower(), d['d'].lower()
        if re.search(BADWORDS, t + ' ' + g): continue
        if re.search(BADDESC, ds): continue
        s = 0
        for w in words:
            if w[0] == '-' and len(w) > 1:
                if re.search(w[1:], t + ' ' + g + ' ' + l): s = -1; break
                continue
            if w.startswith('label:'):
                if not set(w[6:].split('|')) & set(l.split()): s = -1; break
                s += 5; continue
            r = re.compile('|'.join(f'(?<![a-z])(?:{p})' + ('' if len(p) > 4 else '(?:s|es|ing|ed)?(?![a-z])') for p in w.split('|'))); k = 5 * bool(r.search(l)) + 4 * bool(r.search(t)) + 2 * bool(r.search(g)) + .5 * bool(r.search(ds))
            if k < 1: s = -1; break
            s += k
        if s <= 0: continue
        s += d['r'] * 3 - len(d['l']) * .25 - min(d['sec'], 30) * .08; s += 1.5 * bool(re.search(r'foley|field.?rec|zoom|recorded|close', t + g + ds)); res.append((s, i, d))
    res.sort(key=lambda x: -x[0]); return [(i, d) for _, i, d in res[:n]]
def show(i, d): print(f"{i:>7} {d['sec']:5.1f}s r{d['r']:.1f} [{','.join(d['l'][:4])}] {d['t'][:60]!r} by {d['by']} | {' '.join(d['g'][:8])[:80]}")
def fetch(ids):
    from concurrent.futures import ThreadPoolExecutor
    ix = index(); os.makedirs(f'{C}/wav', exist_ok=True)
    def one(i):
        p = f'{C}/wav/{i}.wav'
        if not os.path.exists(p):
            with urllib.request.urlopen(f"{HF}/resolve/main/clips/{ix[i]['s']}/{i}.wav") as r: b = r.read()
            open(p + '.part', 'wb').write(b); os.replace(p + '.part', p)
        return p
    with ThreadPoolExecutor(12) as e: return list(e.map(one, ids))
def load(p, sr=SR):
    x, r = sf.read(p, dtype='float32', always_2d=True); x = x.mean(1)
    if r != sr: g = np.gcd(r, sr); x = signal.resample_poly(x, sr // g, r // g).astype('float32')
    return x
def env(x, ms=10): h = int(SR * ms / 1000); n = max(1, len(x) // h); y = np.pad(x, (0, max(0, h * n - len(x))))[:h * n].reshape(n, h); return 10 * np.log10((y * y).mean(1) + 1e-10)
def events(x):
    """split a recording into single sounds"""
    e = env(x); pk = e.max(); nf = np.percentile(e, 8); on = e > max(pk - 32, min(nf + 9, pk - 10)); ev = []; i = 0
    while i < len(e):
        if on[i]:
            j = i; gap = 0
            while j < len(e) and gap < 14: gap = 0 if on[j] else gap + 1; j += 1
            j -= gap
            if e[i:j].max() > pk - 18 and j - i >= 2: ev.append((max(0, i * .01 - .012), min(len(x) / SR, j * .01 + .08)))
            i = j + 1
        else: i += 1
    return ev, pk - nf
def kw(x):  # K-weighting, so "equally loud" means to an ear
    b, a = signal.butter(2, 70, 'high', fs=SR); y = signal.lfilter(b, a, x); b1, a1 = signal.butter(1, 1800, 'high', fs=SR); return y + .58 * signal.lfilter(b1, a1, y)
def loud(x, win=.1):
    y = kw(x); w = max(1, int(win * SR)); p = np.convolve(y * y, np.ones(w) / w, 'full' if len(y) < w else 'valid'); return 10 * np.log10(p.max() + 1e-10)
_m = None
def tag(xs):
    """AudioSet tagger (MIT AST, trained on 2 million real clips): top labels for each sound"""
    global _m; import torch
    if _m is None:
        os.environ['HF_HUB_OFFLINE'] = '1'; import transformers; transformers.logging.set_verbosity_error(); D = f'{C}/model'
        if not os.path.exists(D + '/model.safetensors'):
            os.makedirs(D, exist_ok=True)
            for f in ('config.json', 'preprocessor_config.json', 'model.safetensors'): urllib.request.urlretrieve('https://huggingface.co/MIT/ast-finetuned-audioset-10-10-0.4593/resolve/main/' + f, f'{D}/{f}')
        dev = 'mps' if torch.backends.mps.is_available() else 'cpu'; _m = (transformers.ASTFeatureExtractor.from_pretrained(D), transformers.ASTForAudioClassification.from_pretrained(D).eval().to(dev), dev)
    fe, m, dev = _m; out = []
    for k in range(0, len(xs), 8):
        b = []
        for x in xs[k:k + 8]:
            y = signal.resample_poly(x, 1, 2)[:160000]; y = y / (np.abs(y).max() + 1e-6) * .5; r = np.random.default_rng(1)
            y = np.concatenate([np.zeros(3200), y, np.zeros(3200)]) + r.normal(0, 1e-4, len(y) + 6400); b.append(y.astype('float32'))
        with torch.no_grad(): p = torch.sigmoid(m(**{k: v.to(dev) for k, v in fe(b, sampling_rate=16000, return_tensors='pt').items()}).logits).cpu().numpy()
        for q in p: o = np.argsort(-q)[:6]; out.append([(m.config.id2label[int(j)], float(q[j])) for j in o])
    return out
def tops(t, n=4): return ', '.join(f'{a.split(",")[0]} {b:.2f}' for a, b in t[:n])
def steady(x, sec):  # start of the steadiest stretch
    v = env(x, 100); w = int(sec * 10)
    return 0 if len(v) <= w else min(range(len(v) - w), key=lambda k: v[k:k + w].std() + abs(v[k:k + 10].mean() - v[k + w - 10:k + w].mean())) / 10
def cut_try(a):
    if a[0].startswith('@'):
        for l in open(a[0][1:]):
            if l.strip():
                import shlex
                print('=== ' + l.strip())
                try: cut_try(shlex.split(l))
                except Exception as e: print('failed', e)
        return
    if '-loop' in a:
        a.remove('-loop'); c = search((['-min', '7'] if '-min' not in a else []) + (['-max', '30'] if '-max' not in a else []) + a, 20); X = []
        for p in fetch([i for i, _ in c]): x = load(p); k = steady(x, 13.5); X.append((k, x[int(k * SR):int((k + 13.5) * SR)]))
        for (i, d), (k, x), t in zip(c, X, tag([x for _, x in X])): v = env(x, 100); print(f"{i:>7} from {k:4.1f} of {d['sec']:4.1f}s uneven {v.std():3.1f} peaks {v.max() - np.median(v):2.0f} dB  hot {(np.abs(x) > .995).sum()} {tops(t, 4)} | {d['t'][:46]!r}")
        return
    want = opt(a, '-want', '', str); lo, hi = map(float, opt(a, '-len', '0,99', str).split(','))
    top = opt(a, '-top', 14); c = search(a, 10); ps = fetch([i for i, _ in c]); jobs = []
    for (i, d), p in zip(c, ps):
        x = load(p); ev, snr = events(x)
        if len(ev) > 5: ev = sorted(sorted(ev, key=lambda s: -loud(x[int(s[0] * SR):int(s[1] * SR)]))[:5])
        jobs.append((i, d, snr, x, ev))
    jobs = [(i, d, n, x, [v for v in ev if lo <= v[1] - v[0] <= hi]) for i, d, n, x, ev in jobs]; ts = iter(tag([x[int(s * SR):int(e * SR)] for *_, x, ev in jobs for s, e in ev]))
    if want:
        rows = []
        for i, d, snr, x, ev in jobs:
            for s, e in ev:
                t = next(ts); y = x[int(s * SR):int(e * SR)]; v = env(y); k = max(3, int(.05 * 100)); w = max([b for l, b in t if re.search(want, l)] or [0]); syn = max([b for l, b in t if re.search(SYN, l)] or [0]); hot = (np.abs(y) > .995).sum() > 8
                if w > .08 and syn < .2: rows.append((w + min(snr, 45) / 100 - .3 * hot, i, s, e, snr, hot, t, d))
        for r in sorted(rows, key=lambda r: -r[0])[:int(top)]: print(f"{r[1]:>7} {r[2]:6.2f} {r[3]:6.2f} ({r[3] - r[2]:.1f}s) range {r[4]:.0f}{' HOT' if r[5] else ''} {tops(r[6], 3)} | {r[7]['t'][:44]!r}")
        return
    for i, d, snr, x, ev in jobs:
        show(i, d); clip = (np.abs(x) > .995).sum(); print(f'          range {snr:.0f} dB{"  CLIPS " + str(clip) if clip > 8 else ""}')
        for s, e in ev: print(f'          {s:6.2f} {e:6.2f}  {tops(next(ts))}')

def finish(x, hp, target, trim, peak=.84):
    b = signal.butter(3, hp, 'high', fs=SR, output='sos'); x = signal.sosfilt(b, x)
    if trim:
        e = env(x, 5); pk = e.max(); on = np.where(e > pk + trim)[0]; s = max(0, int(on[0] * .005 * SR) - int(.004 * SR)); f = min(len(x), int((on[-1] + 1) * .005 * SR) + int(.03 * SR)); x = x[s:f].copy()
        i, o = int(.003 * SR), min(int(.06 * SR), len(x) // 3); x[:i] *= np.linspace(0, 1, i); x[-o:] *= np.cos(np.linspace(0, np.pi / 2, o)) ** 2
    g = 10 ** ((target - loud(x, .1 if trim else .4)) / 20); return x * min(g, peak / (np.abs(x).max() + 1e-9))
def source(a, i):
    f = opt(a, '-file', '', str); t = opt(a, '-title', '', str); by = opt(a, '-by', '', str); u = opt(a, '-url', '', str)
    if f: return load(f), (i, t, by, 'CC0 1.0', u)
    d = index()[i]; assert 'publicdomain/zero' in d['lic']; return load(fetch([i])[0]), (i, d['t'], d['by'], 'CC0 1.0', f'https://freesound.org/s/{i}/')
def save(x, name, meta, note):
    if name.isdigit(): sys.exit('name first needs letters')
    D = f'{OUT}/{name}'; os.makedirs(D, exist_ok=True); n = 1
    while any(os.path.exists(f'{D}/{n}.{e}') for e in ('wav', 'ogg')): n += 1
    p = f'{D}/{n}.' + ('ogg' if len(x) > 3 * SR else 'wav'); w = np.clip(x, -1, 1).astype('float32')
    if p.endswith('ogg'):
        with sf.SoundFile(p, 'w', SR, 1, format='OGG', subtype='VORBIS', compression_level=.35) as f:
            for k in range(0, len(w), 4096): f.write(w[k:k + 4096])
    else: sf.write(p, w, SR, subtype='PCM_16')
    T = f'{OUT}/SOURCES.tsv'; new = not os.path.exists(T)
    with open(T, 'a') as f:
        if new: f.write('file\tid\ttitle\tuploader\tlicence\tsource\tcut\n')
        f.write('\t'.join([f'{name}/{os.path.basename(p)}'] + [re.sub(r'\s+', ' ', str(m)) for m in meta] + [note]) + '\n')
    print(f'{p}  {len(x) / SR:.2f}s  peak {np.abs(x).max():.2f}  loudness {loud(x):.0f}'); write_index()
def write_index():
    c = {}
    for p in files(OUT): k = os.path.relpath(os.path.dirname(p), OUT); c[k] = c.get(k, 0) + 1
    open(f'{OUT}/index.txt', 'w').write(''.join(f'{k} {c[k]}\n' for k in sorted(c)))
def get(a):
    hp = opt(a, '-hp', 45); tr = opt(a, '-trim', -42); db = opt(a, '-db', -18); i, name, *t = [a[0], a[1]] + a[2:]; x, meta = source(t, i)
    if len(t) >= 2: s, e = float(t[0]), float(t[1])
    else: ev = events(x)[0]; s, e = max(ev, key=lambda v: loud(x[int(v[0] * SR):int(v[1] * SR)]))
    save(finish(x[int(s * SR):int(e * SR)], hp, db, tr), name, meta, f'{s:.2f}-{e:.2f}')
def series(a):
    n = int(opt(a, '-n', 6)); lo, hi = map(float, opt(a, '-len', '0.06,0.9', str).split(',')); i, name, *o = a; x, _ = source([], i); ev = [v for v in events(x)[0] if lo <= v[1] - v[0] <= hi]
    L = {v: loud(x[int(v[0] * SR):int(v[1] * SR)]) for v in ev}; top = np.percentile(list(L.values()), 75); ev = sorted(sorted(ev, key=lambda v: abs(L[v] - top))[:n])
    for s, e in ev: get([i, name, str(s), str(e)] + o)
def loop(a):
    ev = opt(a, '-even', 0); hp = opt(a, '-hp', 45); db = opt(a, '-db', -20); L = opt(a, '-len', 12); F = opt(a, '-fade', 1.5); i, name, *t = [a[0], a[1]] + a[2:]; x, meta = source(t, i); s, e = (float(t[0]), float(t[1])) if len(t) >= 2 else (0, len(x) / SR)
    x = x[int(s * SR):int(e * SR)]; T = len(x) / SR; F = min(F, T * .25); L = min(L, T - F - .02); n, f = int(L * SR), int(F * SR)
    if len(t) < 2 and T > L + F + .5:  # steadiest stretch
        k = steady(x, L + F); x = x[int(k * SR):]; s += k
    b = signal.butter(3, hp, 'high', fs=SR, output='sos'); x = signal.sosfiltfilt(b, x)
    if ev: w = np.hanning(int(ev * SR) | 1); r = np.sqrt(signal.fftconvolve(np.pad(x * x, len(w) // 2, 'reflect'), w / w.sum(), 'valid') + 1e-9); x = x * np.clip(np.median(r) / r, .1, 5)  # same loudness all through
    y = x[:n].copy(); u = np.linspace(0, np.pi / 2, f); y[:f] = x[:f] * np.sin(u) + x[n:n + f] * np.cos(u)
    y *= min(10 ** ((db - loud(y, .4)) / 20), .84 / np.abs(y).max()); save(y, name, meta, f'loop {s:.2f}-{s + L + F:.2f}')
SYN = r'Synthes|Electronic|Techno|Video game|Sine wave|Sampler|Theremin|Drum machine|Beep|Chirp tone|Dial tone|Sidetone|Pulse|Effects unit|Distortion|Echo|Reverberation|Music$|Static|Hum$|Ringtone|Sonar|Harmonic|Dubstep|Ambient music|Chorus effect|Scratching'
def files(D): return sorted((os.path.join(r, f) for r, _, fs in os.walk(D) for f in fs if f.endswith(('.wav', '.ogg'))), key=lambda p: (os.path.dirname(p), len(p), p))
def check(a):
    bad = '-bad' in a; a = [x for x in a if x != '-bad']; D = a[0] if a else OUT; fs = files(D); xs = [load(p) for p in fs]; ts = tag(xs) if xs else []; T = f'{OUT}/SOURCES.tsv'; src = open(T).read() if os.path.exists(T) else ''; warn = 0; cnt = {}
    for p, x, t in zip(fs, xs, ts):
        n = os.path.relpath(p, OUT) if p.startswith(OUT) else p; w = []; e = env(x); sec = len(x) / SR; lp = bool(re.search(re.escape(n) + r'\t.*\tloop ', src)); cnt.setdefault(os.path.dirname(n), []).append(sec)
        if (np.abs(x) > .98).sum() > 3: w.append('CLIPS')
        if (np.abs(np.diff(x)) < 1e-7)[np.abs(x[1:]) > .5 * np.abs(x).max()].sum() > 20: w.append('FLAT TOPS (recorded too hot)')
        q = e[-3:].mean() if len(e) > 12 else -99
        if not lp and q > e.max() - 14: w.append(f'cut off at the end ({q - e.max():.0f} dB)')
        if not lp and len(e) > 30 and np.percentile(e, 5) > e.max() - 22 : w.append('noise floor or steady sound')
        if (e < e.max() - 55).mean() > .35: w.append('much silence')
        if lp and np.abs(x[0] - x[-1]) > .1: w.append('seam')
        if lp and e.reshape(-1)[: len(e) // 10 * 10].reshape(-1, 10).mean(1).std() > 6: w.append('uneven loop')
        if sec > 6 and not lp: w.append('long')
        if loud(x) < -24: w.append(f'quiet ({loud(x):.0f})')
        for l, s in t[:3]:
            if s > .12 and re.search(SYN, l): w.append(f'sounds like {l} {s:.2f}')
        if n not in src and D.startswith(OUT): w.append('NO SOURCE LINE')
        i = re.search(re.escape(n) + r'\t(\d+)\t', src); i = i and index().get(i.group(1)); r = i and re.search(BADDESC + '|' + BADWORDS, (i['t'] + ' ' + ' '.join(i['g']) + ' ' + i['d']).lower())
        if r: w.append(f'its page says "{r.group(0)}": {i["d"][:90]}')
        warn += bool(w)
        if w or not bad: print(f'{n:22} {sec:5.2f}s  {tops(t)}' + ('   ! ' + '; '.join(w) if w else ''))
    for k in sorted(cnt):  # one step alone is just a tap; judge them the way the game plays them
        g = [x for p, x in zip(fs, xs) if os.path.basename(os.path.dirname(p)) == os.path.basename(k)]
        if len(g) > 1 and re.match('step|tick|clap|knock', os.path.basename(k)):
            y = np.zeros(8 * SR, 'float32'); r = np.random.default_rng(2)
            for q in range(17): x = g[(q * 2 + q // len(g)) % len(g)]; a = int((.1 + q * .42 + r.random() * .02) * SR); y[a:a + len(x)] += x[:len(y) - a]
            print(f'{k:22} as a walk: {tops(tag([y])[0], 5)}')
    kb = sum(os.path.getsize(p) for p in fs) // 1024; D == OUT and write_index(); print(f'{len(fs)} clips, {len(cnt)} names, {kb} KB on disk, {warn} with warnings')
def sheet(a):
    from PIL import Image, ImageDraw
    if a and os.path.isdir(a[0]): fs = files(a[0]); it = [(p, os.path.relpath(p, a[0])) for p in fs]
    else: c = search(a, 12); it = list(zip(fetch([i for i, _ in c]), [f"{i} {d['t'][:38]} {d['sec']}s" for i, d in c]))
    W, H = 420, 190; cols = 4; im = Image.new('RGB', (W * cols, H * ((len(it) + cols - 1) // cols)), '#111'); dr = ImageDraw.Draw(im)
    for k, (p, n) in enumerate(it):
        x = load(p); ox, oy = k % cols * W, k // cols * H; _, _, S = signal.spectrogram(x, SR, nperseg=512, noverlap=384 if len(x) < 10 * SR else 0); S = 10 * np.log10(S + 1e-12); S = np.clip((S - S.max() + 80) / 80, 0, 1)[::-1]
        g = Image.fromarray((S * 255).astype('uint8')).resize((W - 8, 110)); im.paste(Image.merge('RGB', (g, g.point(lambda v: v * v // 255), g.point(lambda v: 60 + v // 4 if v > 10 else 20))), (ox + 4, oy + 75)); m = np.abs(x).max() + 1e-9
        for q, seg in enumerate(np.array_split(x, W - 8)):
            if len(seg): dr.line([(ox + 4 + q, oy + 45 - seg.max() / m * 28), (ox + 4 + q, oy + 45 - seg.min() / m * 28)], fill='#7fd0ff')
        dr.text((ox + 6, oy + 2), n, fill='white')
    os.makedirs(f'{C}/sheets', exist_ok=True); o = f"{C}/sheets/{re.sub(r'[^a-z0-9]+', '_', ' '.join(a).lower())[-60:]}.png"; im.save(o); print(o)
def drop(a):
    T = f'{OUT}/SOURCES.tsv'; k = a[0] + '/' + (a[1] + '.' if len(a) > 1 else '')
    if len(a) > 1: [os.remove(p + m) for p in files(f'{OUT}/{a[0]}') if os.path.basename(p).startswith(a[1] + '.') for m in ('', '.meta') if os.path.exists(p + m)]
    else: shutil.rmtree(f'{OUT}/{a[0]}', ignore_errors=True)
    if os.path.exists(T): L = open(T).readlines(); open(T, 'w').writelines(l for l in L if not l.startswith(k))
    write_index()
def lines(L):
    import shlex
    for l in L:
        w = shlex.split(l, comments=True)
        try: w and {'get': get, 'loop': loop, 'series': series, 'drop': drop}[w[0]](w[1:])
        except Exception as e: print('FAILED', l.strip(), repr(e))
if __name__ == '__main__':
    c, a = (sys.argv + [''])[1], sys.argv[2:]
    if c == 'add':  # ready-made recipes: "add gong tick", or no names to list them
        f = next((p for p in (f'{HERE}/sfx_extra.txt', f'{HERE}/../Kit/sfx_extra.txt') if os.path.exists(p)), None); L = [l.strip() for q in (f, f.replace('extra', 'base')) for l in open(q) if l.strip()]; nm = lambda l: l.split()[2]
        if not a: print(' '.join(dict.fromkeys(nm(l) for l in L)))
        for n in a:
            g = [l for l in L if nm(l) in (n, n + '_m', n + '_f')]; have = {nm(l) for l in g if os.path.isdir(f'{OUT}/{nm(l)}')}
            for x in have: print(x, 'is there already')
            g or print('no recipe for', n, '- use find / try / get'); lines([l for l in g if nm(l) not in have])
    elif c == 'run': lines(open(a[0]))  # many commands in one go, one per line: get 123 name 0.1 0.9
    elif c == 'find': [show(i, d) for i, d in search(a)]
    elif c in ('try', 'sheet', 'get', 'series', 'loop', 'check', 'drop'): {'try': cut_try, 'sheet': sheet, 'get': get, 'series': series, 'loop': loop, 'check': check, 'drop': drop}[c](a)
    else: print(__doc__)
