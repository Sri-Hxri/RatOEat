# RatOEat Remastered - vector art library (cairo). All art is drawn from scratch.
import math, random, os
import numpy as np, cv2
import cairocffi as cairo
from PIL import Image

ROOT = '../Assets/RatOEat/Resources/Art/'
os.makedirs(ROOT + 'Furniture', exist_ok=True)

INK = (0.10, 0.09, 0.10)
def hexc(h): h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) / 255 for i in (0, 2, 4))

def surface(w, h):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, int(w), int(h)); return s, cairo.Context(s)

def to_pil(s):
    w, h = s.get_width(), s.get_height()
    a = np.frombuffer(s.get_data(), np.uint8).reshape(h, s.get_stride() // 4, 4)[:, :w].astype(np.float32)
    al = a[:, :, 3:4]
    rgb = np.where(al > 0, a[:, :, [2, 1, 0]] * 255 / np.maximum(al, 1), 0)
    return Image.fromarray(np.dstack([np.clip(rgb, 0, 255), al]).astype(np.uint8))

def with_shadow(img, off=(0.0, 0.0), blur=0.04, strength=0.45):
    """Soft contact shadow under a sprite (keeps sprite centred; canvas already has margin)."""
    a = np.array(img).astype(np.float32)
    h, w = a.shape[:2]
    k = max(3, int(min(w, h) * blur) | 1)
    sh = cv2.GaussianBlur(a[:, :, 3], (k, k), 0) * strength
    M = np.float32([[1, 0, off[0] * w], [0, 1, off[1] * h]])
    sh = cv2.warpAffine(sh, M, (w, h))
    out_a = a[:, :, 3] / 255
    sa = sh / 255
    tot = out_a + sa * (1 - out_a)
    rgb = np.where(tot[..., None] > 0, a[:, :, :3] * out_a[..., None] / np.maximum(tot[..., None], 1e-4), 0)
    return Image.fromarray(np.dstack([rgb, tot * 255]).clip(0, 255).astype(np.uint8))

def save(img, name):
    img.save(ROOT + name + '.png'); return img

def rr(c, x, y, w, h, r):
    r = min(r, w / 2, h / 2)
    c.new_sub_path()
    c.arc(x + w - r, y + r, r, -math.pi / 2, 0); c.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    c.arc(x + r, y + h - r, r, math.pi / 2, math.pi); c.arc(x + r, y + r, r, math.pi, 1.5 * math.pi)
    c.close_path()

def ell(c, cx, cy, rx, ry):
    c.save(); c.translate(cx, cy); c.scale(rx, ry); c.new_sub_path(); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore()

def fs(c, col, lw, ink=INK):
    c.set_source_rgb(*col); c.fill_preserve(); c.set_source_rgb(*ink); c.set_line_width(lw); c.stroke()

def grad_fill(c, x0, y0, x1, y1, stops, lw=None):
    g = cairo.LinearGradient(x0, y0, x1, y1)
    for o, col in stops: g.add_color_stop_rgba(o, *(col + (1,) if len(col) == 3 else col))
    c.set_source(g); c.fill_preserve()
    if lw: c.set_source_rgb(*INK); c.set_line_width(lw); c.stroke()
    else: c.new_path()

def rad_fill(c, cx, cy, r, stops, lw=None):
    g = cairo.RadialGradient(cx, cy, 0, cx, cy, r)
    for o, col in stops: g.add_color_stop_rgba(o, *(col + (1,) if len(col) == 3 else col))
    c.set_source(g); c.fill_preserve()
    if lw: c.set_source_rgb(*INK); c.set_line_width(lw); c.stroke()
    else: c.new_path()

# ------------------------------------------------------------------ characters
RAT_G = hexc('5f6066'); RAT_D = hexc('46474d'); RAT_L = hexc('82838a'); PINK = hexc('f2a0a8'); PINK_D = hexc('d97a86')

def rat_body():
    W, H = 512, 640; s, c = surface(W, H); lw = 9
    cx = W / 2
    # ears (behind head)
    for sx in (-1, 1):
        ell(c, cx + sx * 118, 200, 70, 66); fs(c, RAT_G, lw)
        ell(c, cx + sx * 122, 204, 46, 42); c.set_source_rgb(*PINK); c.fill()
    # body
    c.move_to(cx, 205)
    c.curve_to(cx + 175, 205, cx + 190, 420, cx + 150, 520)
    c.curve_to(cx + 115, 610, cx - 115, 610, cx - 150, 520)
    c.curve_to(cx - 190, 420, cx - 175, 205, cx, 205); c.close_path()
    rad_fill(c, cx, 360, 260, [(0, RAT_L), (0.55, RAT_G), (1, RAT_D)], lw)
    # back stripe shading
    ell(c, cx, 430, 60, 120); c.set_source_rgba(1, 1, 1, 0.06); c.fill()
    # head
    c.move_to(cx, 40)
    c.curve_to(cx + 40, 40, cx + 120, 150, cx + 118, 230)
    c.curve_to(cx + 115, 300, cx - 115, 300, cx - 118, 230)
    c.curve_to(cx - 120, 150, cx - 40, 40, cx, 40); c.close_path()
    rad_fill(c, cx, 190, 170, [(0, RAT_L), (0.7, RAT_G), (1, RAT_D)], lw)
    # nose
    ell(c, cx, 52, 24, 20); fs(c, PINK, 6)
    ell(c, cx - 7, 46, 7, 5); c.set_source_rgba(1, 1, 1, .7); c.fill()
    # eyes
    for sx in (-1, 1):
        ell(c, cx + sx * 52, 140, 20, 24); c.set_source_rgb(.05, .05, .06); c.fill()
        ell(c, cx + sx * 52 - 6, 132, 7, 8); c.set_source_rgb(1, 1, 1); c.fill()
    # whiskers
    c.set_line_width(4); c.set_source_rgba(.12, .12, .14, .9); c.set_line_cap(cairo.LINE_CAP_ROUND)
    for sx in (-1, 1):
        for a, l in ((-0.35, 120), (-0.1, 135), (0.15, 115)):
            x0, y0 = cx + sx * 26, 82
            c.move_to(x0, y0); c.curve_to(x0 + sx * l * .5, y0 + a * 60 - 10, x0 + sx * l * .8, y0 + a * 90, x0 + sx * l, y0 + a * 130 + 8); c.stroke()
    return save(with_shadow(to_pil(s), (0, .015)), 'rat_body')

def rat_foot():
    s, c = surface(64, 64); ell(c, 32, 32, 22, 26); fs(c, PINK, 5, hexc('7a4a50'))
    for i in (-1, 0, 1): ell(c, 32 + i * 10, 12, 5, 6); c.set_source_rgb(*PINK_D); c.fill()
    return save(to_pil(s), 'rat_foot')

CAT_O = hexc('e08a3c'); CAT_OD = hexc('b4652a'); CAT_OL = hexc('f6b26b'); CAT_W = hexc('fbe9d2')
def cat_body():
    W, H = 640, 880; s, c = surface(W, H); lw = 10; cx = W / 2
    # body
    c.move_to(cx, 300)
    c.curve_to(cx + 220, 300, cx + 230, 600, cx + 170, 760)
    c.curve_to(cx + 120, 860, cx - 120, 860, cx - 170, 760)
    c.curve_to(cx - 230, 600, cx - 220, 300, cx, 300); c.close_path()
    rad_fill(c, cx, 480, 360, [(0, CAT_OL), (0.6, CAT_O), (1, CAT_OD)], lw)
    # stripes on back
    c.set_source_rgba(*CAT_OD, .9); c.set_line_cap(cairo.LINE_CAP_ROUND)
    for i, y in enumerate(range(420, 780, 62)):
        wv = 150 - abs(i - 2) * 18
        c.set_line_width(26); c.move_to(cx - wv, y + 20); c.curve_to(cx - wv * .4, y - 18, cx + wv * .4, y - 18, cx + wv, y + 20); c.stroke()
    # ears
    for sx in (-1, 1):
        c.move_to(cx + sx * 60, 150); c.line_to(cx + sx * 165, 40); c.line_to(cx + sx * 175, 190); c.close_path(); fs(c, CAT_O, lw)
        c.move_to(cx + sx * 85, 148); c.line_to(cx + sx * 155, 80); c.line_to(cx + sx * 160, 170); c.close_path(); c.set_source_rgb(*PINK); c.fill()
    # head
    ell(c, cx, 230, 180, 150); rad_fill(c, cx, 200, 220, [(0, CAT_OL), (0.65, CAT_O), (1, CAT_OD)], lw)
    for sx in (-1, 0, 1):  # forehead stripes
        c.set_source_rgba(*CAT_OD, 1); c.set_line_width(18); c.move_to(cx + sx * 40, 100); c.line_to(cx + sx * 34, 150 + (20 if sx == 0 else 0)); c.stroke()
    ell(c, cx, 300, 90, 62); c.set_source_rgb(*CAT_W); c.fill()  # muzzle
    ell(c, cx, 272, 22, 15); fs(c, PINK_D, 5)
    # closed-ish eyes (the glow is a separate sprite)
    for sx in (-1, 1):
        ell(c, cx + sx * 72, 215, 34, 26); fs(c, hexc('c9e86a'), 6)
        ell(c, cx + sx * 72, 215, 8, 22); c.set_source_rgb(.05, .05, .05); c.fill()
    c.set_source_rgba(.15, .1, .08, .85); c.set_line_width(4)
    for sx in (-1, 1):
        for k in (-1, 0, 1):
            c.move_to(cx + sx * 70, 300 + k * 10); c.line_to(cx + sx * 230, 285 + k * 30); c.stroke()
    return save(with_shadow(to_pil(s), (0, .012)), 'cat_body')

def cat_eyes():
    W, H = 320, 120; s, c = surface(W, H)
    for sx in (-1, 1):
        rad_fill(c, W / 2 + sx * 72, 60, 58, [(0, (0.85, 1, 0.55, 1)), (0.35, (0.6, 1, 0.3, .6)), (1, (0.3, 1, 0.2, 0))])
        ell(c, W / 2 + sx * 72, 60, 58, 58); c.new_path()
        c.arc(W / 2 + sx * 72, 60, 58, 0, 7); rad_fill(c, W / 2 + sx * 72, 60, 58, [(0, (0.85, 1, 0.55, 1)), (0.3, (0.6, 1, 0.3, .55)), (1, (0.3, 1, 0.2, 0))])
        ell(c, W / 2 + sx * 72, 60, 6, 18); c.set_source_rgb(.02, .05, .02); c.fill()
    return save(to_pil(s), 'cat_eyes')

# ------------------------------------------------------------------ cheese & pickups
CH = hexc('ffd23f'); CH_L = hexc('fff08a'); CH_D = hexc('e8a317'); CH_DD = hexc('c27c0e')
def cheese(name='cheese', base=CH, light=CH_L, dark=CH_D, deep=CH_DD, sparkle=False):
    W, H = 300, 240; s, c = surface(W, H); lw = 7
    # wedge: top face, front face, side face (3/4 view)
    top = [(40, 92), (200, 34), (262, 90)]
    front = [(40, 92), (262, 90), (262, 186), (40, 200)]
    c.move_to(*front[0]); [c.line_to(*p) for p in front[1:]]; c.close_path()
    grad_fill(c, 0, 90, 0, 200, [(0, light), (0.4, base), (1, dark)], lw)
    c.move_to(*top[0]); [c.line_to(*p) for p in top[1:]]; c.close_path()
    grad_fill(c, 40, 34, 262, 92, [(0, light), (1, base)], lw)
    # holes on front
    random.seed(3)
    for hx, hy, r in [(80, 130, 18), (140, 150, 14), (200, 125, 20), (110, 178, 9), (236, 165, 10), (170, 110, 8), (60, 170, 8)]:
        ell(c, hx, hy, r * 1.1, r); rad_fill(c, hx + r * .3, hy + r * .3, r * 1.4, [(0, dark), (0.8, deep), (1, deep)])
        ell(c, hx - r * .2, hy - r * .25, r * .5, r * .35); c.set_source_rgba(1, 1, 1, .25); c.fill()
    for hx, hy, r in [(150, 66, 9), (205, 58, 6), (110, 80, 6)]:
        ell(c, hx, hy, r * 1.4, r * .7); c.set_source_rgb(*dark); c.fill()
    # bite mark on left edge
    c.arc(40, 150, 14, -math.pi / 2, math.pi / 2); c.set_source_rgb(*deep); c.fill()
    # gloss
    c.move_to(55, 100); c.line_to(250, 98); c.set_line_width(5); c.set_source_rgba(1, 1, 1, .55); c.stroke()
    if sparkle:
        for (x, y, r) in [(230, 40, 20), (60, 60, 13), (270, 140, 12)]:
            c.move_to(x, y - r); c.line_to(x + r * .25, y - r * .25); c.line_to(x + r, y); c.line_to(x + r * .25, y + r * .25)
            c.line_to(x, y + r); c.line_to(x - r * .25, y + r * .25); c.line_to(x - r, y); c.line_to(x - r * .25, y - r * .25); c.close_path()
            c.set_source_rgb(1, 1, .9); c.fill()
    return save(with_shadow(to_pil(s), (.01, .03), .06, .5), name)

def crumb():
    s, c = surface(32, 32); ell(c, 16, 16, 12, 10); fs(c, CH, 3, CH_DD); return save(to_pil(s), 'crumb')

def glow():
    s, c = surface(128, 128); c.arc(64, 64, 64, 0, 7)
    rad_fill(c, 64, 64, 64, [(0, (1, 1, 1, 1)), (0.4, (1, 1, 1, .45)), (1, (1, 1, 1, 0))]); return save(to_pil(s), 'glow')

def dot():
    s, c = surface(64, 64); c.arc(32, 32, 30, 0, 7); c.set_source_rgb(1, 1, 1); c.fill(); return save(to_pil(s), 'dot')

def trap(sprung=False):
    W, H = 240, 340; s, c = surface(W, H); lw = 7
    rr(c, 20, 20, 200, 300, 14); grad_fill(c, 0, 0, 240, 0, [(0, hexc('c98f55')), (.5, hexc('dcaa6e')), (1, hexc('b47a43'))], lw)
    c.set_source_rgba(.45, .28, .12, .5); c.set_line_width(2.5)
    for i in range(7): c.move_to(28 + i * 29, 28); c.curve_to(40 + i * 29, 120, 20 + i * 29, 220, 32 + i * 29, 312); c.stroke()
    # spring & pins
    for sx in (-1, 1): ell(c, 120 + sx * 70, 170, 16, 16); fs(c, hexc('c0c4c8'), 5)
    c.set_line_width(8); c.set_source_rgb(*hexc('9aa0a6'))
    if not sprung:
        rr(c, 40, 170, 160, 130, 8); c.set_source_rgb(.1, .1, .1); c.set_line_width(9); c.stroke()  # bar armed (back)
        rr(c, 95, 230, 50, 36, 6); fs(c, hexc('8a8f95'), 5)  # bait plate
        c.move_to(102, 262); c.line_to(120, 236); c.line_to(140, 262); c.close_path(); fs(c, CH, 4)  # bait cheese
        c.move_to(120, 170); c.line_to(120, 232); c.set_line_width(6); c.set_source_rgb(.15, .15, .15); c.stroke()
    else:
        rr(c, 40, 40, 160, 130, 8); c.set_source_rgb(.1, .1, .1); c.set_line_width(10); c.stroke()
        rr(c, 95, 230, 50, 36, 6); fs(c, hexc('8a8f95'), 5)
    return save(with_shadow(to_pil(s), (.01, .02)), 'trap_sprung' if sprung else 'trap')

def firefly_jar():
    W, H = 200, 260; s, c = surface(W, H); lw = 7
    rr(c, 40, 60, 120, 170, 30); c.set_source_rgba(.75, .95, 1, .35); c.fill_preserve(); c.set_source_rgb(*INK); c.set_line_width(lw); c.stroke()
    c.arc(100, 150, 70, 0, 7); rad_fill(c, 100, 150, 70, [(0, (1, 1, .6, .95)), (.5, (1, .9, .3, .5)), (1, (1, .8, .2, 0))])
    for (x, y) in [(80, 130), (120, 170), (105, 115), (90, 185), (125, 135)]:
        c.arc(x, y, 7, 0, 7); c.set_source_rgb(1, 1, .75); c.fill()
    rr(c, 50, 30, 100, 38, 8); fs(c, hexc('b07a45'), lw)
    c.move_to(58, 155); c.line_to(58, 210); c.set_line_width(6); c.set_source_rgba(1, 1, 1, .6); c.stroke()
    return save(with_shadow(to_pil(s)), 'pu_lantern')

def coffee_bean():
    W, H = 200, 240; s, c = surface(W, H); lw = 7
    ell(c, 100, 120, 70, 95); rad_fill(c, 80, 90, 130, [(0, hexc('9a5a33')), (.6, hexc('6b3a1f')), (1, hexc('3e2010'))], lw)
    c.move_to(100, 30); c.curve_to(60, 90, 140, 150, 100, 212); c.set_line_width(10); c.set_source_rgb(*hexc('2a140a')); c.stroke()
    ell(c, 70, 80, 14, 26); c.set_source_rgba(1, 1, 1, .3); c.fill()
    return save(with_shadow(to_pil(s)), 'pu_coffee')

def bell():  # "cat bell" power-up: freezes cats briefly
    W, H = 200, 220; s, c = surface(W, H); lw = 7
    c.arc(100, 120, 75, 0, 7); rad_fill(c, 75, 95, 110, [(0, hexc('fff3a0')), (.5, hexc('f2c230')), (1, hexc('b8860b'))], lw)
    c.move_to(30, 112); c.line_to(170, 112); c.set_line_width(6); c.set_source_rgb(*INK); c.stroke()
    c.arc(100, 160, 13, 0, 7); c.set_source_rgb(*INK); c.fill()
    c.move_to(100, 160); c.line_to(100, 192); c.set_line_width(8); c.stroke()
    rr(c, 70, 30, 60, 26, 10); fs(c, hexc('d23b3b'), lw)
    return save(with_shadow(to_pil(s)), 'pu_bell')

# ------------------------------------------------------------------ furniture
# Each entry: name -> (w, h in layout px (1 px = 0.06 world units), draw(c, w, h)). Drawn at SCALE px per layout px.
SCALE = 3.84
FUR = {}
def furniture(name, w, h):
    def deco(fn): FUR[name] = (w, h, fn); return fn
    return deco

WOOD1 = hexc('9b6234'); WOOD2 = hexc('7a4a26'); WOODL = hexc('c48a55')
ORANGE = hexc('f0a35a'); ORANGE_D = hexc('d9783a')
def plank_lines(c, x, y, w, h, n=6, vertical=False, alpha=.25):
    c.set_source_rgba(0, 0, 0, alpha); c.set_line_width(.8)
    for i in range(1, n):
        if vertical: c.move_to(x + w * i / n, y + 2); c.line_to(x + w * i / n, y + h - 2)
        else: c.move_to(x + 2, y + h * i / n); c.line_to(x + w - 2, y + h * i / n)
        c.stroke()

@furniture('armchair', 78, 80)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 10); fs(c, ORANGE_D, 2.6)
    rr(c, 4, 4, w - 8, 20, 8); grad_fill(c, 0, 4, 0, 24, [(0, hexc('e8894a')), (1, ORANGE_D)], 2.2)  # back
    for x in (4, w - 18): rr(c, x, 18, 14, h - 24, 6); grad_fill(c, x, 0, x + 14, 0, [(0, ORANGE), (1, ORANGE_D)], 2.2)
    rr(c, 18, 24, w - 36, h - 32, 6); rad_fill(c, w / 2, h / 2, w * .5, [(0, hexc('ffc27e')), (1, ORANGE)], 2.2)

@furniture('sofa', 220, 82)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 12); fs(c, ORANGE_D, 2.6)
    rr(c, 4, 4, w - 8, 22, 9); grad_fill(c, 0, 4, 0, 26, [(0, hexc('e8894a')), (1, ORANGE_D)], 2.2)
    for x in (4, w - 20): rr(c, x, 18, 16, h - 24, 7); grad_fill(c, x, 0, x + 16, 0, [(0, ORANGE), (1, ORANGE_D)], 2.2)
    n = 3; cw = (w - 40) / n
    for i in range(n):
        rr(c, 20 + i * cw + 1, 26, cw - 2, h - 34, 6); rad_fill(c, 20 + i * cw + cw / 2, h / 2, cw * .7, [(0, hexc('ffc27e')), (1, ORANGE)], 2.2)
    rr(c, 30, 30, 26, 18, 5); fs(c, hexc('5aa0b4'), 1.8)  # cushion

@furniture('coffee_table', 122, 68)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 4); fs(c, WOOD2, 2.4)
    rr(c, 8, 8, w - 16, h - 16, 3); c.set_source_rgba(.85, .93, .97, .95); c.fill_preserve(); c.set_source_rgb(*INK); c.set_line_width(1.4); c.stroke()
    c.set_source_rgba(1, 1, 1, .8); c.set_line_width(2)
    for o in (0, 16): c.move_to(20 + o, h - 14); c.line_to(48 + o, 14); c.stroke()
    rr(c, w - 44, h / 2 - 9, 26, 18, 2); fs(c, (1, 1, 1), 1.4)  # magazine
    c.arc(w - 60, 20, 6, 0, 7); fs(c, hexc('e05a4a'), 1.4)  # mug

@furniture('tv_unit', 108, 28)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 3); grad_fill(c, 0, 0, 0, h, [(0, WOODL), (1, WOOD1)], 2.2)
    rr(c, 14, h / 2 - 4, w - 28, 8, 2); fs(c, hexc('20242a'), 1.6)
    c.move_to(18, h / 2); c.line_to(w - 18, h / 2); c.set_source_rgb(.3, .8, .9); c.set_line_width(1.5); c.stroke()

def bed_draw(c, w, h, blanket=hexc('c8242a'), pillows=1):
    rr(c, 2, 2, w - 4, h - 4, 5); fs(c, WOOD2, 2.6)               # frame
    rr(c, 6, 10, w - 12, h - 16, 4); fs(c, (0.98, 0.98, 0.96), 1.6)  # sheet
    pw = (w - 18) / pillows
    for i in range(pillows):
        rr(c, 9 + i * pw, 14, pw - 4, 26, 8); rad_fill(c, 9 + i * pw + pw / 2, 27, pw, [(0, (1, 1, 1)), (1, hexc('e2e2ea'))], 1.6)
    c.move_to(6, h * .42); c.curve_to(w * .4, h * .38, w * .6, h * .46, w - 6, h * .42)
    c.line_to(w - 6, h - 12); c.line_to(6, h - 12); c.close_path()
    grad_fill(c, 0, h * .4, 0, h, [(0, tuple(min(1, v * 1.15) for v in blanket)), (1, blanket)], 1.8)
    c.move_to(6, h * .5); c.line_to(w - 6, h * .5); c.set_source_rgba(1, 1, 1, .35); c.set_line_width(2); c.stroke()
    rr(c, 2, h - 14, w - 4, 12, 3); fs(c, hexc('f3d9c4'), 1.8)    # footboard

@furniture('bed', 92, 166)
def _(c, w, h): bed_draw(c, w, h)
@furniture('bed_double', 140, 172)
def _(c, w, h): bed_draw(c, w, h, hexc('3b6fb6'), 2)
@furniture('bed_green', 92, 160)
def _(c, w, h): bed_draw(c, w, h, hexc('4f9a5a'))

@furniture('desk_pc', 78, 167)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 3); grad_fill(c, 0, 0, w, 0, [(0, WOOD1), (1, hexc('8c5a30'))], 2.4)
    plank_lines(c, 2, 2, w - 4, h - 4, 4, True, .15)
    rr(c, 40, 48, 26, 52, 2); fs(c, hexc('1e1f24'), 1.8); rr(c, 44, 52, 14, 44, 1); c.set_source_rgb(.55, .78, .86); c.fill()
    rr(c, 16, 50, 14, 48, 2); fs(c, hexc('dcdcdc'), 1.4)  # keyboard
    for i, col in enumerate(['3a9a4a', 'e0b030', 'd84a3a', '3a6ab8']): rr(c, 10, 108 + i * 5, 24, 5, 1); fs(c, hexc(col), 1)
    c.arc(58, 128, 7, 0, 7); fs(c, hexc('f2e04a'), 1.4)  # lamp
    c.arc(48, 150, 10, 0, 7); fs(c, hexc('1a1a1a'), 1.4)  # chair seat/bin
    c.move_to(14, 20); c.line_to(26, 10); c.set_line_width(2); c.set_source_rgb(*INK); c.stroke()

@furniture('l_desk', 155, 118)
def _(c, w, h):
    c.move_to(2, 2); c.line_to(52, 2); c.line_to(52, 60); c.curve_to(52, 70, 60, 74, 70, 74); c.line_to(w - 2, 74); c.line_to(w - 2, h - 2); c.line_to(2, h - 2); c.close_path()
    grad_fill(c, 0, 0, w, h, [(0, WOODL), (1, WOOD1)], 2.4)
    rr(c, 8, 20, 18, 40, 3); fs(c, hexc('9fe0f0'), 1.6); rr(c, 4, 30, 8, 20, 2); fs(c, hexc('5a6a78'), 1.4)
    rr(c, 70, 84, 40, 22, 2); fs(c, (1, 1, 1), 1.2)  # papers
    c.arc(130, 95, 8, 0, 7); fs(c, hexc('6ab04a'), 1.4)

@furniture('dresser', 120, 54)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 3); grad_fill(c, 0, 0, 0, h, [(0, WOODL), (1, WOOD2)], 2.4)
    for i in range(1, 4): c.move_to(w * i / 4, 6); c.line_to(w * i / 4, h - 6); c.set_source_rgba(0, 0, 0, .5); c.set_line_width(1.4); c.stroke()
    for i in range(4): c.arc(w * (i + .5) / 4, h * .55, 2.6, 0, 7); fs(c, hexc('e8c060'), 1)
    c.arc(w * .15, h * .3, 7, 0, 7); fs(c, hexc('c0e0f0'), 1.2)

@furniture('wardrobe', 55, 165)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 3); grad_fill(c, 0, 0, w, 0, [(0, WOOD1), (.5, WOODL), (1, WOOD1)], 2.6)
    c.move_to(w / 2, 6); c.line_to(w / 2, h - 6); c.set_source_rgb(*INK); c.set_line_width(1.8); c.stroke()
    plank_lines(c, 4, 4, w - 8, h - 8, 9, False, .18)
    for y in (h * .45, h * .55): c.arc(w / 2 - 5, y, 2.4, 0, 7); c.arc(w / 2 + 5, y, 2.4, 0, 7); c.set_source_rgb(*hexc('e8c060')); c.fill()

@furniture('bathtub', 72, 150)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 10); fs(c, hexc('f4f6f8'), 2.6)
    rr(c, 10, 12, w - 20, h - 22, 22); rad_fill(c, w / 2, h / 2, h * .6, [(0, hexc('d6eef8')), (1, hexc('9ccbe0'))], 2)
    c.arc(w / 2, h - 26, 4, 0, 7); fs(c, hexc('7a8a96'), 1.4)
    rr(c, w / 2 - 6, 4, 12, 10, 3); fs(c, hexc('b8c0c8'), 1.4)
    for (x, y) in [(26, 50), (40, 70), (30, 92)]: c.arc(x, y, 5, 0, 7); c.set_source_rgba(1, 1, 1, .7); c.fill()

@furniture('toilet', 44, 64)
def _(c, w, h):
    rr(c, 2, 2, w - 4, 20, 4); fs(c, hexc('f4f6f8'), 2.2)
    ell(c, w / 2, 42, w / 2 - 4, 20); fs(c, hexc('f4f6f8'), 2.2)
    ell(c, w / 2, 44, w / 2 - 12, 13); rad_fill(c, w / 2, 44, 16, [(0, hexc('b8dff0')), (1, hexc('dfeff6'))], 1.6)
    rr(c, w / 2 - 6, 6, 12, 6, 2); fs(c, hexc('b8c0c8'), 1.2)

@furniture('sink', 75, 43)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 4); fs(c, hexc('e8ecef'), 2.4)
    rr(c, 14, 10, w - 28, h - 18, 10); rad_fill(c, w / 2, h / 2, w * .4, [(0, hexc('ffffff')), (1, hexc('c8d6de'))], 1.8)
    c.arc(w / 2, h / 2 + 4, 3, 0, 7); fs(c, hexc('7a8a96'), 1); rr(c, w / 2 - 3, 4, 6, 10, 2); fs(c, hexc('b8c0c8'), 1.2)

@furniture('plant', 38, 38)
def _(c, w, h):
    c.arc(w / 2, h / 2, w / 2 - 3, 0, 7); fs(c, hexc('b5643a'), 2.2)
    c.arc(w / 2, h / 2, w / 2 - 8, 0, 7); c.set_source_rgb(*hexc('4a3020')); c.fill()
    random.seed(len(FUR))
    for i in range(11):
        a = i * 2 * math.pi / 11 + random.uniform(-.2, .2); L = random.uniform(13, 18)
        c.save(); c.translate(w / 2, h / 2); c.rotate(a)
        c.move_to(0, 0); c.curve_to(L * .4, -4, L * .8, -3, L, 0); c.curve_to(L * .8, 3, L * .4, 4, 0, 0)
        c.set_source_rgb(*random.choice([hexc('3f8f3a'), hexc('58a84a'), hexc('2f6e2c')])); c.fill_preserve(); c.set_source_rgba(.05, .2, .05, .8); c.set_line_width(.7); c.stroke()
        c.restore()

@furniture('floor_lamp', 30, 30)
def _(c, w, h):
    c.arc(w / 2, h / 2, w / 2 - 2, 0, 7); rad_fill(c, w / 2, h / 2, w / 2, [(0, hexc('fff6d0')), (1, hexc('e8c880'))], 2)
    c.arc(w / 2, h / 2, 4, 0, 7); fs(c, hexc('8a7040'), 1.2)

@furniture('stove', 70, 70)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 4); grad_fill(c, 0, 0, 0, h, [(0, hexc('4a4c52')), (1, hexc('2e3034'))], 2.4)
    for (x, y) in [(.3, .32), (.7, .32), (.3, .72), (.7, .72)]:
        c.arc(x * w, y * h, 11, 0, 7); fs(c, hexc('1a1a1c'), 1.6)
        c.arc(x * w, y * h, 6, 0, 7); c.set_source_rgba(.85, .3, .15, .9); c.set_line_width(1.6); c.stroke()
    rr(c, 22, 4, 26, 6, 2); c.set_source_rgb(.7, .7, .72); c.fill()

@furniture('fridge', 64, 72)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 6); grad_fill(c, 0, 0, w, 0, [(0, hexc('dfe6ea')), (.5, hexc('ffffff')), (1, hexc('c6d0d6'))], 2.4)
    c.move_to(4, h * .36); c.line_to(w - 4, h * .36); c.set_source_rgb(*INK); c.set_line_width(1.4); c.stroke()
    rr(c, w * .72, h * .45, 5, h * .3, 2); fs(c, hexc('9aa4aa'), 1); rr(c, w * .72, h * .1, 5, h * .18, 2); fs(c, hexc('9aa4aa'), 1)
    for (x, y, col) in [(14, 14, 'e05a4a'), (24, 18, '4a8ae0'), (16, 50, 'f2c230')]: rr(c, x, y, 7, 7, 1); c.set_source_rgb(*hexc(col)); c.fill()

@furniture('ksink', 96, 60)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 3); grad_fill(c, 0, 0, 0, h, [(0, hexc('d8d8d2')), (1, hexc('bcbcb6'))], 2.4)
    for x in (10, w / 2 + 3): rr(c, x, 16, w / 2 - 13, h - 26, 7); rad_fill(c, x + w / 4, h / 2, w * .3, [(0, hexc('e8eef2')), (1, hexc('98a6ae'))], 1.6)
    rr(c, w / 2 - 4, 4, 8, 14, 2); fs(c, hexc('a0a8ae'), 1.2)

@furniture('dining', 150, 96)
def _(c, w, h):
    for (x, y) in [(.3, 0), (.7, 0), (.3, 1), (.7, 1)]:
        rr(c, x * w - 13, (3 if y == 0 else h - 27), 26, 24, 5); grad_fill(c, 0, 0, 0, h, [(0, WOODL), (1, WOOD1)], 2)
    for x in (0, 1):
        rr(c, (3 if x == 0 else w - 27), h / 2 - 13, 24, 26, 5); grad_fill(c, 0, 0, w, 0, [(0, WOODL), (1, WOOD1)], 2)
    rr(c, 22, 20, w - 44, h - 40, 6); grad_fill(c, 0, 20, 0, h - 20, [(0, hexc('d29a62')), (1, WOOD1)], 2.6)
    plank_lines(c, 22, 20, w - 44, h - 40, 4, False, .18)
    c.arc(w / 2, h / 2, 9, 0, 7); fs(c, (1, 1, 1), 1.4); c.arc(w / 2, h / 2, 5, 0, 7); c.set_source_rgb(*hexc('e05a4a')); c.fill()
    for (x, y) in [(.32, .35), (.68, .35), (.32, .65), (.68, .65)]: c.arc(x * w, y * h, 6, 0, 7); fs(c, hexc('f4f4f4'), 1)

@furniture('bookshelf', 160, 36)
def _(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 2); fs(c, WOOD2, 2.4)
    random.seed(5); x = 6
    cols = ['c0392b', '2e6db4', 'e2b13c', '3c8d4f', '8e44ad', 'e67e22', 'ecf0f1']
    while x < w - 10:
        bw = random.randint(5, 9); rr(c, x, 6, bw, h - 12, 1); fs(c, hexc(random.choice(cols)), 1); x += bw + 1

def counter_fn(c, w, h):
    rr(c, 2, 2, w - 4, h - 4, 3); grad_fill(c, 0, 0, w, h, [(0, hexc('e4e2dc')), (1, hexc('c6c3ba'))], 2.4)
    random.seed(int(w * h)); c.set_source_rgba(.5, .5, .5, .25); c.set_line_width(.8)
    for i in range(int(w * h / 900) + 3):
        x, y = random.uniform(6, w - 6), random.uniform(6, h - 6); c.move_to(x, y); c.rel_curve_to(5, 2, 10, -3, random.uniform(10, 24), random.uniform(-6, 6)); c.stroke()
for (cw, ch) in [(240, 52), (52, 150), (300, 52), (52, 200)]:
    FUR[f'counter_{cw}x{ch}'] = (cw, ch, counter_fn)

def render_furniture():
    out = {}
    for name, (w, h, fn) in FUR.items():
        m = 6
        s, c = surface((w + 2 * m) * SCALE, (h + 2 * m) * SCALE)
        c.scale(SCALE, SCALE); c.translate(m, m); c.set_line_join(cairo.LINE_JOIN_ROUND)
        fn(c, w, h)
        img = with_shadow(to_pil(s), (0.0, 0.0), 0.06, 0.55)
        img.save(ROOT + 'Furniture/' + name + '.png')
        out[name] = (w, h, m)
    return out

# ------------------------------------------------------------------ UI
def ui_art():
    # 9-slice panel: cream card with dark outline
    s, c = surface(128, 128); rr(c, 6, 6, 116, 116, 28); fs(c, hexc('fff4e6'), 6, hexc('5b5656')); save(to_pil(s), 'ui_panel')
    s, c = surface(128, 128); rr(c, 6, 6, 116, 116, 40); fs(c, hexc('5b5656'), 0.1, hexc('5b5656')); save(to_pil(s), 'ui_button')
    s, c = surface(128, 128); rr(c, 4, 4, 120, 120, 40); c.set_source_rgb(1, 1, 1); c.fill(); save(to_pil(s), 'ui_round')
    # vignette
    W = 512; s, c = surface(W, W); c.rectangle(0, 0, W, W)
    g = cairo.RadialGradient(W / 2, W / 2, W * .25, W / 2, W / 2, W * .72); g.add_color_stop_rgba(0, 0, 0, 0, 0); g.add_color_stop_rgba(1, 0, 0, 0, 1)
    c.set_source(g); c.fill(); save(to_pil(s), 'ui_vignette')
    # light-meter icon: little bulb
    s, c = surface(128, 128); c.arc(64, 54, 36, 0, 7); rad_fill(c, 56, 46, 50, [(0, hexc('fffbe0')), (1, hexc('ffd23f'))], 6)
    rr(c, 46, 84, 36, 26, 6); fs(c, hexc('9aa0a6'), 6); save(to_pil(s), 'ui_bulb')
    # paw print (decoration / level select)
    s, c = surface(128, 128); c.set_source_rgb(*hexc('5b5656'))
    ell(c, 64, 80, 30, 26); c.fill()
    for (x, y) in [(30, 46), (52, 28), (76, 28), (98, 46)]: ell(c, x, y, 11, 13); c.fill()
    save(to_pil(s), 'ui_paw')
    # lock icon
    s, c = surface(128, 128); c.arc(64, 54, 26, math.pi, 0); c.set_line_width(12); c.set_source_rgb(*hexc('5b5656')); c.stroke()
    rr(c, 28, 54, 72, 56, 10); c.fill(); save(to_pil(s), 'ui_lock')
    # title "rat O eat" in the curly lettering, grey like the original, with a cheese "O"
    W, H = 1600, 420; s, c = surface(W, H)
    c.select_font_face('Emilys Candy'); c.set_font_size(300)
    def word(t, x):
        c.move_to(x, 300); c.text_path(t)
        c.set_source_rgb(*hexc('5b5656')); c.fill_preserve(); c.set_source_rgb(*hexc('3a3636')); c.set_line_width(6); c.stroke()
        return c.text_extents(t)
    e = word('rat', 40); x = 40 + e[4] + 70
    # cheese-wheel "O"
    c.arc(x + 120, 200, 125, 0, 7); rad_fill(c, x + 90, 160, 190, [(0, CH_L), (.6, CH), (1, CH_D)], 10)
    c.arc(x + 120, 200, 68, 0, 7); c.set_source_rgb(*hexc('f4a272')); c.fill_preserve(); c.set_source_rgb(*INK); c.set_line_width(8); c.stroke()
    for (dx, dy, r) in [(-70, -50, 16), (75, -55, 12), (70, 70, 15), (-60, 75, 10), (0, -100, 9)]:
        c.arc(x + 120 + dx, 200 + dy, r, 0, 7); c.set_source_rgb(*CH_D); c.fill()
    x += 240 + 70
    word('eat', x)
    img = to_pil(s); a = np.array(img); ys, xs = np.where(a[:, :, 3] > 5)
    img.crop((xs.min() - 10, ys.min() - 10, xs.max() + 10, ys.max() + 10)).save(ROOT + 'title.png')

def ui_extra():
    s, c = surface(128, 128)  # arrow pointing up
    c.move_to(64, 10); c.line_to(112, 92); c.curve_to(90, 80, 38, 80, 16, 92); c.close_path(); fs(c, hexc('ffd23f'), 8, hexc('3a3636')); save(to_pil(s), 'ui_arrow')
    s, c = surface(96, 96)  # cursor reticle
    c.arc(48, 48, 30, 0, 7); c.set_source_rgba(1, .95, .8, .95); c.set_line_width(7); c.stroke()
    c.arc(48, 48, 30, 0, 7); c.set_source_rgba(.2, .18, .18, .9); c.set_line_width(2.5); c.stroke()
    c.arc(48, 48, 6, 0, 7); c.set_source_rgb(1, .82, .25); c.fill(); save(to_pil(s), 'ui_cursor')
    s, c = surface(128, 128)  # eye (hidden indicator)
    c.move_to(8, 64); c.curve_to(40, 16, 88, 16, 120, 64); c.curve_to(88, 112, 40, 112, 8, 64); c.close_path(); fs(c, hexc('fff4e6'), 7, hexc('3a3636'))
    c.arc(64, 64, 22, 0, 7); c.set_source_rgb(*hexc('3a3636')); c.fill(); c.move_to(14, 112); c.line_to(114, 16); c.set_line_width(10); c.stroke(); save(to_pil(s), 'ui_hidden')
    s, c = surface(128, 128)  # clock
    c.arc(64, 64, 52, 0, 7); fs(c, hexc('fff4e6'), 8, hexc('3a3636')); c.move_to(64, 64); c.line_to(64, 28); c.move_to(64, 64); c.line_to(90, 74); c.set_line_width(8); c.set_line_cap(cairo.LINE_CAP_ROUND); c.stroke(); save(to_pil(s), 'ui_clock')
    s, c = surface(128, 128)  # star
    c.move_to(64, 8)
    for i in range(1, 10):
        a = -math.pi / 2 + i * math.pi / 5; r = 56 if i % 2 == 0 else 24; c.line_to(64 + r * math.cos(a), 68 + r * math.sin(a))
    c.close_path(); fs(c, hexc('ffd23f'), 7, hexc('3a3636')); save(to_pil(s), 'ui_star')

if __name__ == '__main__':
    ui_extra()
    rat_body(); rat_foot(); cat_body(); cat_eyes()
    cheese(); cheese('cheese_gold', hexc('ffcc33'), hexc('fff7c0'), hexc('f0a020'), hexc('b86e00'), True)
    crumb(); glow(); dot(); trap(); trap(True); firefly_jar(); coffee_bean(); bell()
    info = render_furniture(); ui_art()
    import json; json.dump({k: list(v) for k, v in info.items()}, open('furniture_sizes.json', 'w'))
    print('furniture', len(info))
