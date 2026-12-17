# Builds level backgrounds (floors + walls) and level JSON with furniture placements.
import json, random, math, sys
import numpy as np, cv2
from PIL import Image, ImageDraw
import cairocffi as cairo
sys.path.insert(0, '.')
import art
OUT = '../Assets/RatOEat/Resources/Levels/'
ORIG = 'original_map.png'  # the original 'rat run map 2.png' (used only for the Apartment's wall layout)
U = 0.06          # world units per layout px
BG = 32 * U       # background px per layout px (32 px / unit)
FS = json.load(open('furniture_sizes.json'))
KIND = {'armchair': 'hide', 'sofa': 'hide', 'coffee_table': 'hide', 'bed': 'hide', 'bed_double': 'hide', 'bed_green': 'hide',
        'desk_pc': 'hide', 'l_desk': 'hide', 'dining': 'hide', 'plant': 'plant', 'floor_lamp': 'lamp'}

WOOD_PAL = [(196, 134, 88), (176, 112, 70), (150, 92, 58), (205, 150, 104), (128, 78, 48), (186, 124, 80), (160, 100, 62)]
def wood(w, h, seed=1, tone=1.0, plank=15):
    rng = np.random.default_rng(seed)
    pw = max(4, int(plank * BG)); img = np.zeros((h, w, 3), np.float32)
    # grain noise: stretched vertically
    n = rng.random((h // 24 + 2, w + 2)).astype(np.float32)
    n = cv2.resize(n, (w, h), interpolation=cv2.INTER_CUBIC)
    fine = cv2.resize(rng.random((h // 6 + 2, w // 1 + 2)).astype(np.float32), (w, h), interpolation=cv2.INTER_LINEAR)
    x = 0; col = 0
    while x < w:
        y = -int(rng.integers(0, 300))
        while y < h:
            L = int(rng.integers(int(140 * BG), int(320 * BG)))
            c = np.array(WOOD_PAL[rng.integers(len(WOOD_PAL))], np.float32) * rng.uniform(.9, 1.08) * tone
            y0, y1 = max(0, y), min(h, y + L); x1 = min(w, x + pw)
            if y1 > y0:
                g = (0.82 + 0.3 * n[y0:y1, x:x1] + 0.08 * fine[y0:y1, x:x1])[..., None]
                img[y0:y1, x:x1] = c * g
                img[y0:min(y0 + 2, h), x:x1] *= 0.55  # joint
            y += L
        img[:, x:min(x + 2, w)] *= 0.5  # gap between planks
        x += pw
    return np.clip(img, 0, 255).astype(np.uint8)

def tiles(w, h, c1=(170, 210, 240), c2=(150, 196, 232), s=34, grout=(235, 240, 245), seed=2):
    rng = np.random.default_rng(seed); s = int(s * BG); img = np.zeros((h, w, 3), np.uint8)
    for y in range(0, h, s):
        for x in range(0, w, s):
            c = np.array(c1 if rng.random() < .6 else c2, np.float32) * rng.uniform(.95, 1.04)
            img[y:y + s, x:x + s] = np.clip(c, 0, 255)
    gl = max(2, s // 14)
    for y in range(0, h, s): img[y:y + gl] = grout
    for x in range(0, w, s): img[:, x:x + gl] = grout
    hl = np.linspace(1.05, .95, h)[:, None, None]
    return np.clip(img * hl, 0, 255).astype(np.uint8)

def checker(w, h, c1=(238, 228, 206), c2=(184, 78, 62), s=34): return tiles(w, h, c1, c1, s, (90, 80, 70)) if False else _checker(w, h, c1, c2, s)
def _checker(w, h, c1, c2, s):
    s = int(s * BG); img = np.zeros((h, w, 3), np.uint8)
    for y in range(0, h, s):
        for x in range(0, w, s): img[y:y + s, x:x + s] = c2 if ((x // s + y // s) % 2) else c1
    g = max(2, s // 16); img[::1][[i for i in range(0, h, s) for _ in range(1)]] = 0
    for y in range(0, h, s): img[y:y + g] = (80, 72, 64)
    for x in range(0, w, s): img[:, x:x + g] = (80, 72, 64)
    return img

class Level:
    def __init__(s, id, name, W, H, t=24):
        s.id, s.name, s.W, s.H, s.t = id, name, W, H, t
        s.bw, s.bh = int(W * BG), int(H * BG)
        s.bg = np.zeros((s.bh, s.bw, 3), np.uint8); s.walls = []; s.props = []; s.windows = []; s.rugs = []; s.meta = {}
    def floor(s, x, y, w, h, kind='wood', **kw):
        X, Y, Wp, Hp = int(x * BG), int(y * BG), int(math.ceil(w * BG)), int(math.ceil(h * BG))
        f = {'wood': wood, 'tile': tiles, 'checker': checker}[kind](Wp, Hp, **kw)
        s.bg[Y:Y + Hp, X:X + Wp] = f[:s.bh - Y, :s.bw - X]
    def wall(s, x, y, w, h): s.walls.append([int(x), int(y), int(w), int(h)])
    def hwall(s, x0, x1, y, doors=()):
        cur = x0
        for a, b in sorted(doors) + [(x1, x1)]:
            if a > cur: s.wall(cur, y - s.t // 2, a - cur, s.t)
            cur = b
    def vwall(s, x, y0, y1, doors=()):
        cur = y0
        for a, b in sorted(doors) + [(y1, y1)]:
            if a > cur: s.wall(x - s.t // 2, cur, s.t, a - cur)
            cur = b
    def prop(s, name, x, y, rot=0, kind=None):
        """x,y = top-left of the rotated footprint, in layout px."""
        w, h, m = FS[name]
        rw, rh = (h, w) if rot % 180 else (w, h)
        s.props.append({'name': name, 'kind': kind or KIND.get(name, 'solid'), 'cx': x + rw / 2, 'cy': y + rh / 2, 'w': w, 'h': h, 'rot': rot})
    def rug(s, x, y, w, h, col): s.rugs.append((x, y, w, h, col))
    def render(s):
        img = s.bg.copy()
        # rugs (baked)
        sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, s.bw, s.bh); c = cairo.Context(sf)
        for x, y, w, h, col in s.rugs:
            X, Y, Wd, Hd = x * BG, y * BG, w * BG, h * BG
            c.save(); c.translate(X + Wd / 2, Y + Hd / 2); c.scale(Wd / 2, Hd / 2); c.arc(0, 0, 1, 0, 7); c.restore()
            c.set_source_rgba(*col, .95); c.fill_preserve(); c.set_source_rgba(0, 0, 0, .55); c.set_line_width(5); c.stroke()
            for k, a in ((.82, .5), (.6, .35)):
                c.save(); c.translate(X + Wd / 2, Y + Hd / 2); c.scale(Wd / 2 * k, Hd / 2 * k); c.arc(0, 0, 1, 0, 7); c.restore()
                c.set_source_rgba(1, .9, .65, a); c.set_line_width(6); c.stroke()
        rug = art.to_pil(sf); ra = np.array(rug).astype(np.float32)
        al = ra[:, :, 3:4] / 255; img = (img * (1 - al) + ra[:, :, :3] * al).astype(np.uint8)
        # wall mask & ambient occlusion
        mask = np.zeros((s.bh, s.bw), np.uint8)
        for x, y, w, h in s.walls: cv2.rectangle(mask, (int(x * BG), int(y * BG)), (int((x + w) * BG) - 1, int((y + h) * BG) - 1), 255, -1)
        small = cv2.resize(mask, (s.bw // 4, s.bh // 4), interpolation=cv2.INTER_AREA).astype(np.float32)
        ao = cv2.GaussianBlur(small, (0, 0), 6); ao = cv2.resize(ao, (s.bw, s.bh)) / 255
        img = (img * (1 - 0.5 * ao[..., None])).astype(np.uint8)
        # furniture contact shadows are in sprites; walls: near-black with faint top edge highlight
        wallc = np.array([22, 20, 22], np.uint8)
        img[mask > 0] = wallc
        if hasattr(s, 'void'): v = s.void[:s.bh, :s.bw]; img[:v.shape[0], :v.shape[1]][v > 0] = (12, 11, 12)
        edge = cv2.morphologyEx(mask, cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)) > 0
        img[edge & (mask > 0)] = (52, 48, 50)
        # windows
        for x, y, w, h in s.windows:
            X, Y, X1, Y1 = int(x * BG), int(y * BG), int((x + w) * BG), int((y + h) * BG)
            img[Y:Y1, X:X1] = (238, 242, 246)
            if w > h:
                for k in (.35, .65): yy = int(Y + (Y1 - Y) * k); img[yy - 1:yy + 2, X:X1] = (40, 40, 44)
                img[Y:Y1, X:X + 3] = 30; img[Y:Y1, X1 - 3:X1] = 30
            else:
                for k in (.35, .65): xx = int(X + (X1 - X) * k); img[Y:Y1, xx - 1:xx + 2] = (40, 40, 44)
                img[Y:Y + 3, X:X1] = 30; img[Y1 - 3:Y1, X:X1] = 30
        Image.fromarray(img).save(OUT + s.id + '.png')
        j = dict(id=s.id, name=s.name, width=s.W, height=s.H, unitsPerPx=U, walls=[int(v) for r in s.walls for v in r], windows=[int(v) for r in s.windows for v in r], props=s.props)
        j.update(s.meta)
        json.dump(j, open(OUT + s.id + '.json', 'w'), indent=0)
        # debug overlay
        dbg = Image.fromarray(img).resize((int(s.W), int(s.H)))
        return s

def greedy_rects(mask, cell=3):
    h, w = mask.shape; gh, gw = h // cell, w // cell
    g = cv2.resize(mask.astype(np.uint8), (gw, gh), interpolation=cv2.INTER_AREA) > 0
    used = np.zeros_like(g); rects = []
    for y in range(gh):
        for x in range(gw):
            if g[y, x] and not used[y, x]:
                x1 = x
                while x1 + 1 < gw and g[y, x1 + 1] and not used[y, x1 + 1]: x1 += 1
                y1 = y
                while y1 + 1 < gh and g[y1 + 1, x:x1 + 1].all() and not used[y1 + 1, x:x1 + 1].any(): y1 += 1
                used[y:y1 + 1, x:x1 + 1] = True
                if (x1 - x + 1) * (y1 - y + 1) >= 4: rects.append([x * cell, y * cell, (x1 - x + 1) * cell, (y1 - y + 1) * cell])
    return rects

# --------------------------------------------------------------- Level 1: the original apartment, redrawn
def level1():
    s = Level('level1', 'The Apartment', 1000, 738)
    a = np.array(Image.open(ORIG).convert('RGBA'))
    furn = [(120, 168, 198, 248), (375, 168, 452, 248), (253, 270, 338, 353), (230, 178, 352, 246), (238, 85, 346, 113), (798, 88, 836, 126),
            (580, 315, 615, 350), (900, 395, 935, 430), (165, 390, 205, 430), (850, 82, 942, 248), (650, 128, 728, 295), (818, 308, 938, 362),
            (213, 385, 295, 535), (60, 550, 215, 668), (258, 640, 346, 662), (425, 500, 480, 665), (490, 510, 562, 660), (655, 542, 720, 582),
            (595, 612, 670, 655), (750, 505, 805, 672)]
    blk = (a[:, :, :3].max(2) < 50) & (a[:, :, 3] > 200)
    for x0, y0, x1, y1 in furn: blk[y0 - 2:y1 + 2, x0 - 2:x1 + 2] = False
    for (x0, y0, x1, y1) in [(115, 52, 260, 82), (388, 52, 572, 82), (26, 138, 52, 288)]: blk[y0:y1, x0:x1] = True
    blk = cv2.morphologyEx(blk.astype(np.uint8), cv2.MORPH_OPEN, np.ones((5, 5), np.uint8))
    outside = (a[:, :, 3] < 128)
    n, lab = cv2.connectedComponents(((~(blk > 0)) & (~outside)).astype(np.uint8))
    sx, sy = 560, 440; inside = lab == lab[sy, sx]
    blk = (~inside).astype(np.uint8)   # everything not reachable from the spawn is solid
    s.walls = greedy_rects(blk, 3)
    s.void = cv2.resize(outside.astype(np.uint8), None, fx=BG, fy=BG, interpolation=cv2.INTER_NEAREST)
    s.floor(0, 0, 1000, 738, 'wood', seed=11)
    s.floor(568, 492, 154, 170, 'tile')
    s.windows = [[115, 55, 145, 24], [388, 55, 184, 24], [28, 140, 22, 146]]
    s.rug(150, 120, 270, 190, (0.62, 0.22, 0.2))
    P = s.prop
    P('armchair', 120, 168, 90); P('armchair', 375, 168, -90); P('armchair', 253, 270, 180); P('coffee_table', 230, 178)
    P('tv_unit', 238, 85); P('plant', 798, 88); P('plant', 578, 313); P('plant', 898, 393); P('plant', 163, 390)
    P('bed', 850, 82); P('desk_pc', 650, 128); P('dresser', 818, 308); P('bed_green', 213, 380); P('l_desk', 60, 550)
    P('tv_unit', 258, 638, 180); P('wardrobe', 425, 500); P('bathtub', 490, 510); P('toilet', 655, 540, -90); P('sink', 595, 614, 180)
    P('wardrobe', 750, 505); P('floor_lamp', 60, 90); P('bookshelf', 62, 380, 90)
    s.meta = dict(subtitle='where it all began', spawn=[560, 440], drain=2.8, drainRamp=0.04, cats=1, catDelay=25, traps=3, unlock=0)
    # cut the outside (transparent map) region: keep everything; map is fully enclosed
    s.render(); print('L1', len(s.walls), len(s.props))

# --------------------------------------------------------------- Level 2: the cottage
def level2():
    W, H = 1300, 900; s = Level('level2', 'The Cottage', W, H, 24); t = 24
    s.floor(0, 0, W, H, 'wood', seed=21)
    s.floor(t, t, 520 - t, 430 - t, 'checker')
    s.floor(600, 600, 260, H - t - 600, 'tile')
    s.floor(t, 600, 520 - t, H - t - 600, 'wood', seed=22, tone=.82)
    s.hwall(0, W, t // 2); s.hwall(0, W, H - t // 2); s.vwall(t // 2, 0, H); s.vwall(W - t // 2, 0, H)
    s.vwall(520, t, 430, doors=[(300, 390)])
    s.hwall(t, 520, 430, doors=[(220, 300)])
    s.hwall(t, W - t, 600, doors=[(200, 280), (660, 730), (1000, 1080)])
    s.vwall(600, 600, H - t); s.vwall(860, 600, H - t)
    s.windows = [[120, 0, 160, t], [700, 0, 200, t], [1000, H - t, 160, t], [W - t, 180, t, 150], [0, 650, t, 140]]
    s.rug(740, 130, 360, 210, (0.66, 0.26, 0.22)); s.rug(80, 650, 160, 120, (0.3, 0.45, 0.6))
    P = s.prop
    P('counter_240x52', t + 2, t + 2); P('stove', t + 246, t + 2); P('ksink', t + 320, t + 2); P('fridge', t + 420, t + 2); P('counter_52x150', t + 2, t + 58)
    P('dining', 200, 190); P('plant', 466, 376)
    P('sofa', 810, 350); P('tv_unit', 866, t + 6); P('coffee_table', 860, 205); P('armchair', 660, 195, 90); P('armchair', 1120, 195, -90)
    P('plant', 1240, 34); P('plant', 538, 34); P('bookshelf', 1240, 240, 90); P('floor_lamp', 1070, 360); P('floor_lamp', 560, 470)
    P('plant', 540, 548); P('plant', 1236, 548)
    P('bed_double', 250, 616); P('wardrobe', 34, 620, 0); P('dresser', 380, H - t - 60); P('plant', 476, 620)
    P('bathtub', 612, H - t - 154); P('toilet', 800, 612); P('sink', 760, H - t - 48, 180)
    P('desk_pc', 1210, 612); P('bookshelf', 874, 680, 90); P('armchair', 1000, 770, 180); P('plant', 884, 830); P('floor_lamp', 1130, 830)
    s.meta = dict(subtitle='mind the kitchen', spawn=[650, 520], drain=3.3, drainRamp=0.05, cats=1, catDelay=12, traps=5, unlock=60)
    s.render(); print('L2', len(s.walls), len(s.props))

# --------------------------------------------------------------- Level 3: the manor
def level3():
    W, H = 1560, 1100; t = 26; s = Level('level3', 'The Manor', W, H, t)
    s.floor(0, 0, W, H, 'wood', seed=31)
    s.floor(t, t, 560 - t, 420 - t, 'checker', c1=(230, 230, 225), c2=(60, 62, 70))
    s.floor(1180, t, W - t - 1180, 330 - t, 'tile')
    s.floor(t, 780, 330 - t, H - t - 780, 'tile', c1=(236, 226, 200), c2=(224, 210, 180), grout=(250, 246, 236))
    s.floor(560, 600, 440, H - t - 600, 'wood', seed=33, tone=.78)
    s.floor(1180, 640, W - t - 1180, H - t - 640, 'wood', seed=34, tone=1.08)
    s.hwall(0, W, t // 2); s.hwall(0, W, H - t // 2); s.vwall(t // 2, 0, H); s.vwall(W - t // 2, 0, H)
    s.vwall(560, t, 420, doors=[(170, 250)]); s.hwall(t, 560, 420, doors=[(380, 460)])
    s.vwall(1180, t, 330, doors=[(240, 310)]); s.hwall(1180, W - t, 330)
    s.hwall(560, 1180, 600, doors=[(620, 700), (1080, 1180)])
    s.vwall(1000, 600, H - t, doors=[(820, 900)])
    s.hwall(t, 560, 600, doors=[(120, 200)])
    s.vwall(560, 600, H - t, doors=[(680, 760)])
    s.hwall(t, 330, 780); s.vwall(330, 780, H - t, doors=[(840, 920)])
    s.vwall(1180, 330, 640, doors=[(430, 520)])
    s.hwall(1180, W - t, 640, doors=[(1300, 1380)])
    s.windows = [[140, 0, 180, t], [700, 0, 250, t], [1300, 0, 140, t], [0, 250, t, 140], [W - t, 800, t, 180], [700, H - t, 200, t], [W - t, 420, t, 140]]
    s.rug(690, 130, 380, 270, (0.24, 0.36, 0.56)); s.rug(620, 700, 300, 230, (0.47, 0.24, 0.43)); s.rug(380, 640, 150, 110, (0.6, 0.5, 0.2))
    P = s.prop
    P('counter_300x52', t + 2, t + 2); P('stove', t + 306, t + 2); P('ksink', t + 380, t + 2); P('fridge', t + 480, t + 2); P('counter_52x200', t + 2, t + 58)
    P('dining', 230, 210); P('plant', 500, 360); P('floor_lamp', 100, 370)
    P('sofa', 770, 430); P('coffee_table', 820, 255); P('armchair', 650, 230, 90); P('armchair', 1060, 230, -90); P('tv_unit', 826, t + 6)
    P('plant', 590, 40); P('plant', 1130, 40); P('plant', 590, 540); P('bookshelf', 1136, 390, 90); P('floor_lamp', 1120, 120); P('floor_lamp', 600, 440)
    P('bathtub', W - t - 154, t + 6, 90); P('toilet', 1200, t + 10, 90); P('sink', 1260, 280, 180)
    P('desk_pc', 1440, 348, 0); P('l_desk', 1200, 512); P('bookshelf', 1240, 344); P('plant', 1480, 590)
    P('bed_double', 1370, 660); P('wardrobe', 1470, 900); P('dresser', 1210, 1010); P('plant', 1200, 660); P('armchair', 1250, 800, 90)
    P('bed', 700, 620); P('bed_green', 820, 620); P('wardrobe', 580, 890); P('dresser', 800, 1012); P('plant', 940, 1012)
    P('armchair', 430, 960, 180); P('plant', 360, 640); P('tv_unit', 400, H - t - 32, 180)
    P('bathtub', 40, H - t - 152); P('toilet', 160, 800); P('sink', 230, H - t - 48, 180)
    P('wardrobe', 40, 612, 90); P('plant', 1120, 1012); P('plant', 1040, 620); P('floor_lamp', 1110, 860)
    s.meta = dict(subtitle='two cats, many traps', spawn=[870, 545], drain=3.7, drainRamp=0.06, cats=2, catDelay=8, traps=8, unlock=90)
    s.render(); print('L3', len(s.walls), len(s.props))

def debug(n):
    j = json.load(open(OUT + n + '.json')); bg = Image.open(OUT + n + '.png').convert('RGBA')
    k = bg.width / j['width']
    for p in j['props']:
        im = Image.open(art.ROOT + 'Furniture/' + p['name'] + '.png').convert('RGBA')
        im = im.resize((int(im.width * k / art.SCALE), int(im.height * k / art.SCALE)))
        im = im.rotate(p['rot'], expand=True)
        bg.alpha_composite(im, (int(p['cx'] * k - im.width / 2), int(p['cy'] * k - im.height / 2)))
    d = ImageDraw.Draw(bg); sx, sy = j['spawn']; d.ellipse([sx * k - 8, sy * k - 8, sx * k + 8, sy * k + 8], fill=(255, 0, 255))
    bg.convert('RGB').resize((1200, int(1200 * bg.height / bg.width))).save('preview_' + n + '.jpg', quality=85)

if __name__ == '__main__':
    level1(); level2(); level3()
    for n in ('level1', 'level2', 'level3'): debug(n)
