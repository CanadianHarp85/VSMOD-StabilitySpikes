"""Generates the instability (rust) set from the stable set's JSON, plus its textures.
Run from the repo root: python tools/make_unstable.py"""
import json, os, random, copy
from PIL import Image

A = 'resources/assets/stabilityspikes/'
CODES = {  # stable -> unstable
    'temporaltallow': 'fermentedtallow', 'luminescentgrease': 'rancidgrease',
    'glowingbar': 'rustedbar', 'glowingbrick': 'rustedbrick', 'glowingbricks': 'rustedbricks',
    'stablebeacon': 'unstablebeacon', 'stabilityspike': 'instabilityspike', 'stabilitylantern': 'instabilitylantern',
}
TEX = {  # stable texture -> unstable texture
    'block/pole': 'block/rustpole', 'block/joint': 'block/rustjoint', 'block/joint-gold': 'block/rustjoint-gold',
    'block/crystal': 'block/rustcrystal', 'block/crystal-quartz': 'block/rustcrystal-quartz',
    'block/glowingbricks': 'block/rustedbricks',
    'item/temporaltallow': 'item/fermentedtallow', 'item/luminescentgrease': 'item/rancidgrease',
    'item/glowingbar': 'item/rustedbar', 'item/glowingbrick': 'item/rustedbrick',
}
LIGHT_H, LIGHT_S = 3, 5            # reddish brown light
PART_H, PART_S = 12, 190           # particle hue/sat (0-255)

def swap(s):
    if not isinstance(s, str): return s
    for k, v in TEX.items():
        s = s.replace('stabilityspikes:' + k, 'stabilityspikes:' + v)
    for k, v in sorted(CODES.items(), key=lambda kv: -len(kv[0])):
        s = s.replace('stabilityspikes:' + k, 'stabilityspikes:' + v)
    return s

def walk(o):
    if isinstance(o, dict):
        out = {}
        for k, v in o.items():
            if k == 'code' and isinstance(v, str) and v in CODES: v = CODES[v]
            elif k == 'lightHsv': v = [LIGHT_H, LIGHT_S, v[2]]
            elif k == 'lightHsvByType': v = {kk: [LIGHT_H, LIGHT_S, vv[2]] for kk, vv in v.items()}
            elif k == 'hsvaColor': v = [{"avg": PART_H, "var": 6}, {"avg": PART_S, "var": 30}] + v[2:]
            else: v = walk(v)
            out[k] = v
        return out
    if isinstance(o, list): return [walk(i) for i in o]
    return swap(o)

def conv(src, dst, extra=None):
    o = walk(json.load(open(A + src)))
    if extra: extra(o)
    json.dump(o, open(A + dst, 'w'), indent=2)

def mark_unstable(o):
    if 'attributes' in o: o['attributes']['unstable'] = True
    for v in o.get('attributesByType', {}).values(): v['unstable'] = True

for c in ['temporaltallow', 'luminescentgrease', 'glowingbar', 'glowingbrick']:
    conv(f'itemtypes/{c}.json', f'itemtypes/{CODES[c]}.json')
for c in ['stablebeacon', 'stabilityspike', 'stabilitylantern', 'glowingbricks']:
    conv(f'blocktypes/{c}.json', f'blocktypes/{CODES[c]}.json', mark_unstable)

def gear_to_rusty(o):
    for r in (o if isinstance(o, list) else [o]):
        for ing in r.get('ingredients', {}).values() if isinstance(r.get('ingredients'), dict) else r.get('ingredients', []):
            if ing.get('code') == 'game:gear-temporal': ing['code'] = 'game:gear-rusty'
            if ing.get('code') == 'game:fat': ing['code'] = 'game:rot'

conv('recipes/grid/temporaltallow.json', 'recipes/grid/fermentedtallow.json', gear_to_rusty)
conv('recipes/barrel/luminescentgrease.json', 'recipes/barrel/rancidgrease.json')
o = json.load(open(A + 'recipes/barrel/rancidgrease.json')); o['code'] = 'rancidgrease'
json.dump(o, open(A + 'recipes/barrel/rancidgrease.json', 'w'), indent=2)
for c in ['glowingbar', 'stablebeacon', 'stabilitylantern', 'glowingbricks']:
    conv(f'recipes/grid/{c}.json', f'recipes/grid/{CODES[c]}.json')
conv('recipes/grid/stabilityspike.json', 'recipes/grid/instabilityspike.json', gear_to_rusty)

# --- textures ---
random.seed(5)
def img(fn, f, n=16):
    im = Image.new('RGBA', (n, n))
    for x in range(n):
        for y in range(n):
            im.putpixel((x, y), tuple(max(0, min(255, int(v))) for v in f(x, y)) + (255,))
    im.save(A + 'textures/' + fn + '.png')
R = lambda d: random.randint(-d, d)
cols = [R(6) for _ in range(16)]
img('block/rustpole', lambda x, y: [c + R(7) + cols[x] for c in ((92, 52, 34) if x in (6, 7) else (58, 34, 24))])
def joint(base, inlay, edge):
    return lambda x, y: [c + R(6) for c in (inlay if y in (7, 8) else edge if y in (0, 15) else base)]
img('block/rustjoint', joint((96, 60, 40), (190, 80, 40), (60, 38, 28)))
img('block/rustjoint-gold', joint((196, 158, 62), (190, 70, 40), (140, 108, 36)))
def crystal(core, edge):
    def f(x, y):
        t = (max(abs(x - 7.5), abs(y - 7.5)) / 8) ** 1.5
        c = [core[i] - (core[i] - edge[i]) * t for i in range(3)]
        if (x + y) % 7 == 0: c = [v + 8 for v in c]
        return c
    return f
img('block/rustcrystal', crystal((255, 200, 160), (180, 70, 35)))
img('block/rustcrystal-quartz', crystal((255, 235, 215), (215, 140, 100)))
img('item/fermentedtallow', lambda x, y: [c + R(8) for c in ((110, 70, 40) if random.random() < 0.2 else (150, 120, 80))])
img('item/rancidgrease', lambda x, y: [c + R(10) for c in ((230, 150, 100) if random.random() < 0.2 else (160, 75, 40))])
img('item/rustedbar', lambda x, y: [c + R(8) for c in ((215, 120, 75) if y in (3, 4) else (150, 70, 40))])
img('item/rustedbrick', lambda x, y: [c + R(8) for c in ((230, 150, 110) if (x + y) % 5 == 0 else (175, 85, 50))])
def bricks(x, y):
    row = y // 8; off = 0 if row % 2 == 0 else 8
    if y % 8 == 7 or (x + off) % 16 == 15: return (60, 44, 36)
    c = (170 + R(10), 80 + R(8), 45 + R(8))
    return tuple(v + 25 for v in c) if y % 8 == 0 else c
img('block/rustedbricks', bricks, 32)
print('ok')
