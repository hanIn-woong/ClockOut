"""Clock Out! pixel assets generator (PRD 2.5: 5 grays, PPU 30)."""
import math, os
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "out")
K, D, M, L, W = "K", "D", "M", "L", "W"
PAL = {K: (0x1A, 0x1A, 0x1A), D: (0x4A, 0x4A, 0x4A), M: (0x8A, 0x8A, 0x8A),
       L: (0xC8, 0xC8, 0xC8), W: (0xF0, 0xF0, 0xF0), "A": (0xE8, 0xA3, 0x3D)}


class Canvas:
    def __init__(self, w, h, fill=None):
        self.w, self.h = w, h
        self.p = [[fill] * w for _ in range(h)]

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.p[y][x] = c

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.p[y][x]
        return None

    def rect(self, x0, y0, x1, y1, c):  # inclusive
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, c)

    def mask(self, fn, c):
        for y in range(self.h):
            for x in range(self.w):
                if fn(x + 0.5, y + 0.5):
                    self.set(x, y, c)

    def blit(self, other, ox, oy):
        for y in range(other.h):
            for x in range(other.w):
                if other.p[y][x] is not None:
                    self.set(ox + x, oy + y, other.p[y][x])

    def image(self):
        im = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))
        for y in range(self.h):
            for x in range(self.w):
                c = self.p[y][x]
                if c is not None:
                    im.putpixel((x, y), PAL[c] + (255,))
        return im

    def save(self, rel):
        path = os.path.join(OUT, rel)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        self.image().save(path)


def sheet(frames):
    w = sum(f.w for f in frames)
    s = Canvas(w, frames[0].h)
    x = 0
    for f in frames:
        s.blit(f, x, 0)
        x += f.w
    return s


# ---------- shaded shape renderer ----------
def shape_sprite(size, inside, detail, fill, hi, shade, det_c, outline=K):
    """inside(u,v)/detail(u,v) in local coords centred on canvas."""
    c = Canvas(size, size)
    cx = cy = size / 2
    ins = [[inside(x + 0.5 - cx, y + 0.5 - cy) for x in range(size)] for y in range(size)]
    def I(x, y):
        return 0 <= x < size and 0 <= y < size and ins[y][x]
    for y in range(size):
        for x in range(size):
            if ins[y][x]:
                col = fill
                if not I(x + 1, y + 1) or not I(x + 1, y) or not I(x, y + 1):
                    col = shade
                elif not I(x - 1, y - 1) or not I(x - 1, y) or not I(x, y - 1):
                    col = hi
                if detail and detail(x + 0.5 - cx, y + 0.5 - cy):
                    col = det_c
                c.set(x, y, col)
    for y in range(size):
        for x in range(size):
            if not ins[y][x] and any(I(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                c.set(x, y, outline)
    return c


def rot(fn, deg):
    a = math.radians(deg)
    ca, sa = math.cos(a), math.sin(a)
    return lambda u, v: fn(u * ca + v * sa, -u * sa + v * ca)


# screw (bolt): hex head + threaded shank + tip
def screw_in(u, v):
    if -9 <= v <= -4 and abs(u) <= 6:
        return True
    if -4 < v <= 6 and abs(u) <= 3:
        return True
    if 6 < v <= 9 and abs(u) <= 3 * (9 - v) / 3:
        return True
    return False

def screw_det(u, v):
    if -9 <= v <= -4:
        return abs(u) < 0.6 and v < -6  # head slot
    return -3 < v <= 6 and int(math.floor(v + 30)) % 3 == 0 and abs(u) <= 2.5


# gear: 8 teeth + hole
def gear_in(u, v):
    r = math.hypot(u, v)
    if r <= 2.6:
        return False
    if r <= 7.2:
        return True
    ang = (math.degrees(math.atan2(v, u)) + 360 + 11.25) % 45
    return r <= 10.2 and ang < 22.5

def gear_det(u, v):
    r = math.hypot(u, v)
    return 4.6 <= r <= 5.4


# spring: zigzag coil + end caps
def _seg_dist(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(px - ax - t * dx, py - ay - t * dy)

def _spring(top, bot, coils, cap_top, cap_bot):
    n = coils * 2
    pts = [(-5, top)] + [((5 if i % 2 == 0 else -5), top + (bot - top) * (i + 1) / n) for i in range(n)]
    def f(u, v):
        if abs(u) <= 6.5 and (cap_top <= v <= cap_top + 1.6 or cap_bot - 1.6 <= v <= cap_bot):
            return True
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            if _seg_dist(u, v, ax, ay, bx, by) <= 0.95:
                return True
        return False
    return f

spring_in = _spring(-7.5, 7.5, 3, -10, 10)
spring_done_in = _spring(-1.5, 7.5, 3, -4, 10)  # compressed = assembled


def screw_done_in(u, v):  # bolt with nut + washer
    return screw_in(u, v) or (1 <= v <= 4 and abs(u) <= 5.5) or (4 < v <= 5 and abs(u) <= 6.5)

def screw_done_det(u, v):
    return (abs(u) < 0.6 and -9 <= v < -6) or (v > 4 and v <= 5 and abs(u) <= 6.5) or (1 <= v <= 4 and abs(u) <= 5.5 and abs(u) > 4.5)

def gear_done_in(u, v):  # axle fitted in the hole
    return gear_in(u, v) or math.hypot(u, v) <= 2.6

def gear_done_det(u, v):
    r = math.hypot(u, v)
    return r <= 1.6 or 4.6 <= r <= 5.4

DONE = {"screw": (screw_done_in, screw_done_det), "gear": (gear_done_in, gear_done_det), "spring": (spring_done_in, None)}

PARTS = {"screw": (screw_in, screw_det), "gear": (gear_in, gear_det), "spring": (spring_in, None)}
VARIANTS = {
    # name: fill, highlight, shade, detail, tilt
    "idle": (L, W, M, D, 0),
    "done": (W, W, L, M, 0),
    "pile": (D, M, K, K, -20),
}


def make_parts():
    out = {}
    for pname, (fin, fdet) in PARTS.items():
        for vname, (f, hi, sh, dc, tilt) in VARIANTS.items():
            if vname == "done":
                fin2, fdet2 = DONE[pname]
            else:
                fin2, fdet2 = fin, fdet
            ins = rot(fin2, tilt) if tilt else fin2
            det = (rot(fdet2, tilt) if tilt else fdet2) if fdet2 else None
            spr = shape_sprite(24, ins, det, f, hi, sh, dc)
            spr.save(f"Parts/part_{pname}_{vname}.png")
            out[(pname, vname)] = spr
    return out


# ---------- belt (30x12 tile, 3 frames, moves left) ----------
def make_belt():
    frames = []
    for k in range(3):
        c = Canvas(30, 12)
        c.rect(0, 0, 29, 0, K)
        for y in range(1, 8):
            for x in range(30):
                c.set(x, y, D if (x + 2 * k) % 6 in (0, 1) and 2 <= y <= 6 else M)
        c.rect(0, 1, 29, 1, L)  # top lip highlight
        c.rect(0, 8, 29, 8, K)
        c.rect(0, 9, 29, 11, D)
        for rx in (7, 22):  # rollers
            c.rect(rx - 2, 9, rx + 2, 11, M)
            c.set(rx - 2, 9, D); c.set(rx + 2, 9, D)
            c.set(rx + ((k % 3) - 1), 10, L)
        frames.append(c)
    sheet(frames).save("Belt/belt_sheet.png")
    return frames


# ---------- machine (60x90, 2 frames) ----------
def make_machine():
    frames = []
    for k in range(2):
        c = Canvas(60, 90)
        # chimney / piston on top
        py = 2 if k == 0 else 0
        c.rect(38, py, 47, 14, K); c.rect(39, py + 1, 46, 14, M); c.rect(39, py + 1, 40, 14, L)
        c.rect(36, py, 49, py + 2, K); c.rect(37, py + 1, 48, py + 1, D)
        # body
        c.rect(2, 14, 59, 89, K)
        c.rect(3, 15, 58, 88, D)
        c.rect(3, 15, 58, 16, M)  # top highlight band
        c.rect(3, 30, 58, 30, K)  # panel seam
        for x, y in ((6, 19), (55, 19), (6, 84), (55, 84), (6, 34), (55, 34)):
            c.set(x, y, L)
        # gauge
        gx, gy, gr = 16, 22, 5.6
        c.mask(lambda x, y: math.hypot(x - gx - .5, y - gy - .5) <= gr + 1, K)
        c.mask(lambda x, y: math.hypot(x - gx - .5, y - gy - .5) <= gr, W)
        ang = math.radians(-140 if k == 0 else -60)
        for t in range(0, 5):
            c.set(gx + round(math.cos(ang) * t), gy + round(math.sin(ang) * t), K)
        c.set(gx, gy, K)
        # big gear decoration
        def wheel(u, v, a0=(0 if k == 0 else 30)):
            r = math.hypot(u, v)
            if 8.0 <= r <= 10.5 or r <= 2.2:
                return True
            if r < 8.0:
                ang = (math.degrees(math.atan2(v, u)) - a0) % 60
                return ang < 9 or ang > 51
            return False
        c.blit(shape_sprite(24, wheel, None, M, L, D, K), 30, 36)
        # outlet (parts come out on the left, at belt height ~ bottom)
        c.rect(0, 64, 14, 82, K)
        c.rect(1, 66, 13, 80, K)
        c.rect(0, 64, 14, 65, L)
        c.rect(14, 64, 15, 82, M)
        # stripes warning band (grayscale)
        for x in range(3, 59):
            for y in range(84, 88):
                c.set(x, y, L if (x + y) % 6 < 3 else K)
        frames.append(c)
    sheet(frames).save("Machine/machine_sheet.png")
    return frames


# ---------- fly (8x8, 2 frames) ----------
def make_fly():
    frames = []
    for k in range(2):
        c = Canvas(8, 8)
        if k == 0:  # wings up
            c.rect(1, 0, 2, 2, W); c.rect(5, 0, 6, 2, W)
            c.set(1, 0, L); c.set(6, 0, L)
        else:  # wings out
            c.rect(0, 3, 2, 4, W); c.rect(5, 3, 7, 4, W)
            c.set(0, 3, L); c.set(7, 3, L)
        c.rect(3, 2, 4, 6, K)
        c.set(3, 1, K); c.set(4, 1, K)
        c.set(2, 4, D); c.set(5, 4, D)
        frames.append(c)
    sheet(frames).save("Events/fly_sheet.png")
    return frames


# ---------- boss screen (64x48: off, shout1, shout2) ----------
def boss_face(c, ox, oy, k):
    cx, cy = ox + 32, oy + 22 + (1 if k == 1 else 0)
    # suit + tie
    c.rect(ox + 14, oy + 33, ox + 50, oy + 38, D)
    c.rect(ox + 28, oy + 31, ox + 36, oy + 34, W)
    c.rect(ox + 31, oy + 32, ox + 33, oy + 38, K)
    # head
    c.mask(lambda x, y: ((x - cx) / 11) ** 2 + ((y - cy) / 12.5) ** 2 <= 1.0, K)
    c.mask(lambda x, y: ((x - cx) / 10) ** 2 + ((y - cy) / 11.5) ** 2 <= 1.0, L)
    c.mask(lambda x, y: ((x - cx + 4) / 4) ** 2 + ((y - cy + 8) / 2) ** 2 <= 1.0, W)  # bald shine
    # ears
    for ex in (cx - 11, cx + 10):
        c.rect(ex, cy - 2, ex + 1, cy + 2, L); c.set(ex if ex < cx else ex + 1, cy - 2, K)
    # angry brows
    for i in range(5):
        c.set(cx - 7 + i, cy - 5 + i // 2, K); c.set(cx + 6 - i, cy - 5 + i // 2, K)
    # glasses
    for gx in (cx - 5, cx + 4):
        c.rect(gx - 3, cy - 2, gx + 2, cy + 1, K)
        c.rect(gx - 2, cy - 1, gx + 1, cy, W)
        c.set(gx - 1 + (1 if k else 0), cy, K)  # pupil
    c.rect(cx - 2, cy - 1, cx + 1, cy - 1, K)
    # nose
    c.rect(cx - 1, cy + 2, cx + 1, cy + 3, M)
    # mouth (shouting)
    mw, mh = (4, 3) if k == 0 else (5, 4)
    c.rect(cx - mw, cy + 5, cx + mw - 1, cy + 5 + mh, K)
    c.rect(cx - mw + 1, cy + 5, cx + mw - 2, cy + 5, W)
    c.rect(cx - 1, cy + 4 + mh, cx, cy + 4 + mh, D)
    # moustache (wide, flat) - distinct
    c.rect(cx - 6, cy + 4, cx + 5, cy + 4, D)


def make_boss():
    frames = []
    for state in ("off", "shout1", "shout2"):
        c = Canvas(64, 48)
        c.rect(0, 0, 63, 47, K)
        c.rect(1, 1, 62, 46, D)
        c.rect(1, 1, 62, 1, M)
        c.rect(4, 4, 59, 41, K)
        if state == "off":
            for y in range(5, 41):
                if y % 2 == 0:
                    c.rect(5, y, 58, y, (0x22,) and K)
            c.rect(46, 7, 52, 8, D); c.rect(49, 9, 52, 10, D)  # reflection
        else:
            c.rect(5, 5, 58, 40, M)
            boss_face(c, 0, 1, 0 if state == "shout1" else 1)
            for y in range(5, 41, 3):  # scanlines
                for x in range(5, 59):
                    if c.get(x, y) == M:
                        c.set(x, y, D)
            if state == "shout2":  # shout marks
                for (x, y) in ((8, 9), (9, 10), (10, 11), (55, 9), (54, 10), (53, 11)):
                    c.set(x, y, W)
        c.rect(28, 43, 35, 44, M)  # power led area
        c.set(58, 44, L if state != "off" else K)
        frames.append(c)
    sheet(frames).save("Events/boss_screen_sheet.png")
    return frames


# ---------- HUD + title card ----------
def make_ui():
    e = Canvas(16, 16); e.rect(0, 0, 15, 15, K); e.rect(2, 2, 13, 13, D); e.save("UI/hud_slot_empty.png")
    p = Canvas(16, 16); p.rect(0, 0, 15, 15, K); p.rect(2, 2, 13, 13, L); p.rect(5, 5, 10, 10, K); p.rect(6, 6, 9, 9, D)
    p.save("UI/hud_slot_pile.png")
    n = Canvas(16, 16); n.rect(0, 0, 15, 15, K)
    for y in range(2, 14):
        for x in range(2, 14):
            n.set(x, y, L if (x + y) % 4 < 2 else K)
    n.save("UI/hud_slot_penalty.png")
    b = Canvas(16, 16, K)
    for i in range(16):
        b.set(i, 2, W); b.set(2, i, W); b.set(i, 13, W); b.set(13, i, W)
        b.set(i, 4, M); b.set(4, i, M); b.set(i, 11, M); b.set(11, i, M)
    b.rect(5, 5, 10, 10, K)
    for (x, y) in ((0, 0), (15, 0), (0, 15), (15, 15)):
        b.set(x, y, W)
    b.save("UI/card_border_9slice.png")
    return e, p, n, b


# ---------- background 480x270 ----------
def make_bg():
    c = Canvas(480, 270, M)
    # wall panels: subtle seams
    for x in range(0, 480, 60):
        for y in range(0, 214):
            if y % 2 == 0:
                c.set(x, y, D)
    for y in (70, 142):
        for x in range(480):
            if x % 2 == 0:
                c.set(x, y, D)
    # rivets
    for x in range(30, 480, 60):
        for y in (8, 78, 150):
            c.set(x, y, L)
    # high windows (light source)
    for wx in (40, 160, 340):
        c.rect(wx, 14, wx + 60, 54, D)
        c.rect(wx + 2, 16, wx + 58, 52, L)
        for gx in range(wx + 2, wx + 59, 14):
            c.rect(gx, 16, gx, 52, D)
        c.rect(wx + 2, 34, wx + 58, 34, D)
    # wall clock (top centre-right)
    cx, cy, r = 285, 36, 17
    c.mask(lambda x, y: math.hypot(x - cx - .5, y - cy - .5) <= r + 2, D)
    c.mask(lambda x, y: math.hypot(x - cx - .5, y - cy - .5) <= r, L)
    for i in range(12):
        a = math.radians(i * 30)
        c.set(cx + round(math.cos(a) * (r - 3)), cy + round(math.sin(a) * (r - 3)), D)
    for t in range(9):
        c.set(cx, cy - t, D)
    for t in range(12):
        c.set(cx + round(t * 0.7), cy + round(t * 0.7), D)
    # pipes
    c.rect(0, 92, 479, 97, D); c.rect(0, 93, 479, 93, M)
    for x in range(20, 480, 80):
        c.rect(x, 90, x + 5, 99, D)
    c.rect(420, 97, 425, 213, D); c.rect(421, 97, 421, 213, M)
    # big background gears (silhouettes)
    for px in (60, 196):
        c.rect(px, 97, px + 5, 213, D); c.rect(px + 1, 97, px + 1, 213, M)
        vx, vy = px + 2, 128
        c.mask(lambda x, y, vx=vx, vy=vy: 4.5 <= math.hypot(x - vx - .5, y - vy - .5) <= 6.5, D)
        c.rect(vx - 6, vy, vx + 7, vy, D); c.rect(vx, vy - 6, vx, vy + 7, D)
    # notice board (low contrast)
    c.rect(300, 120, 340, 150, D); c.rect(302, 122, 338, 148, M)
    for y in range(126, 146, 4):
        c.rect(306, y, 330 - (y % 8), y, D)
    # floor
    c.rect(0, 214, 479, 269, D)
    c.rect(0, 214, 479, 215, K)
    for y in range(220, 270, 12):
        for x in range(480):
            if (x // 2) % 2 == 0:
                c.set(x, y, M) if x % 7 else None
    c.save("Background/bg_factory.png")
    return c


def write_palette():
    os.makedirs(OUT, exist_ok=True)
    names = {K: "1 Black", D: "2 Dark", M: "3 Mid", L: "4 Light", W: "5 White", "A": "Accent (feedback only)"}
    with open(os.path.join(OUT, "palette_clockout.gpl"), "w") as f:
        f.write("GIMP Palette\nName: Clock Out!\nColumns: 6\n#\n")
        for k in (K, D, M, L, W, "A"):
            r, g, b = PAL[k]
            f.write(f"{r:3d} {g:3d} {b:3d}\t{names[k]}\n")
    sw = Canvas(6, 1)
    for i, k in enumerate((K, D, M, L, W, "A")):
        sw.set(i, 0, k)
    sw.save("palette_clockout.png")


if __name__ == "__main__":
    write_palette()
    parts = make_parts()
    belt = make_belt()
    mach = make_machine()
    fly = make_fly()
    boss = make_boss()
    ui = make_ui()
    bg = make_bg()
    import pickle
    pickle.dump(dict(parts=parts, belt=belt, mach=mach, fly=fly, boss=boss, ui=ui, bg=bg),
                open(os.path.join(os.path.dirname(__file__), "assets.pkl"), "wb"))
    print("ok")
