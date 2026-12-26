#!/usr/bin/env python3
"""Realistic assets -> Assets/Resources/Art. Several per call:
  ./fetch.py model ArmChair_01 ...     Poly Haven scans (CC0)      ./fetch.py tex brick_wall_001 ...   surfaces (CC0)
  ./fetch.py hdri moonlit_golf ...     sky + lighting (CC0)        ./fetch.py human Chef_Female_01 ... Rocketbox people (MIT)
  ./fetch.py animal Cow_Black_01 ...   Rocketbox animals (MIT)     ./fetch.py anim m_walk_drunk ...    mocap for humans (MIT)
  ./fetch.py find <word>               search every catalogue"""
import sys, os, json, subprocess, shutil, urllib.request, concurrent.futures as cf, re
H = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(H); CAT = ROOT + '/_catalog'; CACHE = ROOT + '/_cache'; ART = H + '/Assets/Resources/Art'
def get(u, f=None):
    c = CACHE + '/' + re.sub(r'[^\w.]+', '_', u.split('://')[1])
    if not os.path.exists(c):
        os.makedirs(CACHE, exist_ok=True); b = urllib.request.urlopen(urllib.request.Request(u, headers={'User-Agent': 'asset-fetch'}), timeout=60).read(); t = c + f'.{os.getpid()}'; open(t, 'wb').write(b); os.replace(t, c)
    if f: os.makedirs(os.path.dirname(f), exist_ok=True); shutil.copyfile(c, f)
    return c
api = lambda n: json.load(open(get('https://api.polyhaven.com/files/' + n)))
RB = 'https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/'
tree = [x['path'] for x in json.load(open(CAT + '/rb.json'))['tree']]
def model(n):
    d = api(n); o = f'{ART}/Models/{n}'; get(d['fbx']['1k']['fbx']['url'], f'{o}/{n}.fbx'); jobs = {}
    for k, v in {**d['fbx']['1k']['fbx'].get('include', {}), **d['gltf']['1k']['gltf'].get('include', {})}.items():
        if re.search(r'\.(jpg|png)$', k) and re.search(r'_(diff|diffuse|nor_gl|arm|alpha|opacity|col|color)\w*\.', k, re.I): jobs[os.path.basename(k)] = v['url']
    for k, u in jobs.items(): get(u, f'{o}/{k}')
def tex(n):
    d = api(n)
    for k, s in (('Diffuse', 'diff'), ('nor_gl', 'nor'), ('arm', 'arm')):
        if k in d: get(d[k]['2k']['jpg']['url'], f'{ART}/Tex/{n}/{n}_{s}.jpg')
def hdri(n): get(api(n)['hdri']['2k']['hdr']['url'], f'{ART}/Sky/{n}.hdr')
def rocket(n, top, out):
    fs = [p for p in tree if p.startswith('Assets/' + top) and f'/{n}/' in p]; fb = [p for p in fs if p.endswith(f'/{n}.fbx')]
    if not fb: raise Exception('not found')
    get(RB + fb[0], f'{ART}/{out}/{n}/{n}.fbx')
    for p in fs:
        if p.lower().endswith('.tga') and 'specular' not in p.lower():
            b = os.path.basename(p)[:-4]; png = 'opacity' in b.lower() or top == 'Animals'; f = f'{ART}/{out}/{n}/{b}.' + ('png' if png else 'jpg')
            if not os.path.exists(f): c = get(RB + p); subprocess.run(['sips', '-s', 'format', 'png' if png else 'jpeg', *([] if png else ['-s', 'formatOptions', '90']), c, '--out', f], check=True, capture_output=True)
def anim(n):
    p = [p for p in tree if p.endswith(f'/{n}.max.fbx') or p.endswith(f'/{n}.fbx')]
    if not p: raise Exception('not found')
    get(RB + p[0].replace(' ', '%20'), f'{ART}/Anim/{n}.fbx')
if len(sys.argv) < 3: sys.exit(__doc__)
k, names = sys.argv[1], sys.argv[2:]
if k == 'find':
    w = names[0].lower()
    for t, f in (('model', 'ph_models'), ('tex', 'ph_tex'), ('hdri', 'ph_hdr')): print(t + ':', *[n for n, v in json.load(open(f'{CAT}/{f}.json')).items() if w in n.lower() or any(w in x.lower() for x in v.get('tags', []) + v.get('categories', []))])
    for t, r in (('human', r'Assets/Avatars/.*/(\w+)/Export/\1\.fbx$'), ('animal', r'Assets/Animals/.*/(\w+)\.fbx$'), ('anim', r'Assets/Animations/.*/(\w+)(?:\.max)?\.fbx$')): print(t + ':', *sorted({m[1] for p in tree if (m := re.search(r, p)) and w in m[1].lower()}))
    sys.exit()
F = {'model': model, 'tex': tex, 'hdri': hdri, 'anim': anim, 'human': lambda n: rocket(n, 'Avatars', 'Humans'), 'animal': lambda n: rocket(n, 'Animals', 'Animals')}[k]; bad = 0
with cf.ThreadPoolExecutor(8) as ex:
    fu = {ex.submit(F, n): n for n in names}
    for x in cf.as_completed(fu):
        try: x.result(); print('ok', fu[x])
        except Exception as e: bad = 1; print('FAILED', fu[x], repr(e)[:200])
sys.exit(bad)
