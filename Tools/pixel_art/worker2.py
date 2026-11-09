"""Clock Out! worker v2 — tired middle-aged 1930s factory worker. 64x64, 5 grays.
Frames: idle0, idle1 (wrench on shoulder), work_L, work_R."""
import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
from gen import Canvas, K, D, M, L, W, OUT, sheet
from PIL import Image

N = 64
HERE = os.path.dirname(__file__)


def outline(c, col=K):
    f = [[c.p[y][x] is not None for x in range(c.w)] for y in range(c.h)]
    for y in range(c.h):
        for x in range(c.w):
            if not f[y][x] and any(0 <= x + a < c.w and 0 <= y + b < c.h and f[y + b][x + a]
                                   for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                c.set(x, y, col)


HEAD = ["LM.LM",
        "LM.MM",
        "LMMMM",
        ".MMM.",
        "..M.."]


def wrench_layer(gx, gy, dx, dy, tail=2, length=7):
    """grip at (gx,gy); diagonal handle (dx,dy); open-jaw head opening up/down"""
    w = Canvas(N, N)
    for t in range(-tail, length + 1):
        x, y = gx + t * dx, gy + t * dy
        w.set(x, y, W); w.set(x + dx, y, M)          # 2px-thick diagonal
    ex, ey = gx + length * dx, gy + length * dy      # handle end
    rows = HEAD if dy < 0 else HEAD[::-1]
    # neck pixel (row 4 / row 0) sits one step past the handle end
    nx, ny = ex + dx, ey + dy
    oy = ny - (4 if dy < 0 else 0)
    ox = nx - 2
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != ".":
                w.set(ox + i, oy + j, {"L": L, "M": M}[ch])
    outline(w)
    return w


def fist(c, x, y):
    c.rect(x - 1, y - 1, x + 1, y + 1, L)
    c.set(x + 1, y + 1, M)


# ---------- body ----------
def body(c, dy):
    c.rect(22, 60, 30, 63, K); c.rect(33, 60, 41, 63, K)          # boots
    c.rect(24, 47, 30, 59, D); c.rect(33, 47, 39, 59, D)          # legs
    # shirt (slumped shoulders, slight belly)
    c.rect(21, 32 + dy, 42, 47 + dy, W)
    c.set(21, 32 + dy, None); c.set(42, 32 + dy, None)
    c.rect(20, 40 + dy, 43, 47 + dy, W)
    c.rect(20, 42 + dy, 21, 47 + dy, L); c.rect(42, 42 + dy, 43, 47 + dy, L)
    # overalls bib (wider at the belly) + waist
    c.rect(25, 35 + dy, 38, 47 + dy, D)
    c.rect(24, 41 + dy, 39, 47 + dy, D)
    c.rect(21, 45 + dy, 42, 47 + dy, D)
    c.rect(25, 35 + dy, 38, 35 + dy, K)
    c.rect(24, 31 + dy, 25, 35 + dy, D); c.rect(38, 31 + dy, 39, 35 + dy, D)   # straps
    c.set(25, 36 + dy, W); c.set(38, 36 + dy, W)                               # buckles
    c.rect(29, 38 + dy, 34, 41 + dy, K); c.rect(30, 39 + dy, 33, 40 + dy, M)   # pocket
    c.set(22, 46 + dy, L); c.set(41, 46 + dy, L)
    # collar
    c.rect(28, 30 + dy, 35, 32 + dy, W); c.set(31, 32 + dy, L); c.set(32, 32 + dy, L)


# ---------- head ----------
def head(c, dy, face="tired"):
    y0 = dy
    # square face, narrower jaw
    c.rect(24, 13 + y0, 39, 26 + y0, L)
    c.rect(25, 27 + y0, 38, 27 + y0, L)
    c.rect(27, 28 + y0, 36, 28 + y0, L)
    c.rect(39, 15 + y0, 39, 26 + y0, M); c.rect(38, 27 + y0, 38, 27 + y0, M)     # shade side
    c.rect(28, 28 + y0, 36, 28 + y0, M)                                          # jaw shade
    # ears
    c.rect(23, 17 + y0, 23, 20 + y0, L); c.rect(40, 17 + y0, 40, 20 + y0, M)
    # greying sideburns
    c.rect(24, 14 + y0, 25, 19 + y0, M); c.rect(38, 14 + y0, 39, 19 + y0, M)
    c.set(24, 14 + y0, D); c.set(39, 14 + y0, D)
    # brows (thick, furrowed: inner ends lower)
    for (x, y) in ((27, 16), (28, 16), (29, 17), (36, 16), (35, 16), (34, 17)):
        c.set(x, y + y0, K)
    if face == "smile":   # relieved: brows up
        for (x, y) in ((27, 16), (28, 16), (29, 17), (36, 16), (35, 16), (34, 17)):
            c.set(x, y + y0, L)
        for (x, y) in ((27, 16), (28, 15), (29, 16), (36, 16), (35, 15), (34, 16)):
            c.set(x, y + y0, K)
    # eyes: heavy lids + pupil + under-eye shadow
    if face == "smile":
        for (x, y) in ((27, 19), (28, 18), (29, 19), (34, 19), (35, 18), (36, 19)):
            c.set(x, y + y0, K)
    else:
        c.rect(27, 18 + y0, 29, 18 + y0, K); c.rect(34, 18 + y0, 36, 18 + y0, K)
        c.set(28, 19 + y0, K); c.set(35, 19 + y0, K)
        c.set(27, 20 + y0, M); c.set(28, 20 + y0, M); c.set(35, 20 + y0, M); c.set(36, 20 + y0, M)
    # nose: vertical ridge on the shaded side + nostril
    c.rect(32, 18 + y0, 32, 21 + y0, M)
    c.set(31, 22 + y0, M); c.set(32, 22 + y0, D)
    # nasolabial lines
    c.set(29, 23 + y0, M); c.set(28, 24 + y0, M); c.set(35, 23 + y0, M); c.set(36, 24 + y0, M)
    # mouth
    if face == "tired":
        c.rect(30, 25 + y0, 33, 25 + y0, D); c.set(29, 26 + y0, D); c.set(34, 26 + y0, D)
    elif face == "effort":
        c.rect(29, 25 + y0, 34, 25 + y0, K)
    elif face == "smile":
        c.rect(30, 26 + y0, 33, 26 + y0, D); c.set(29, 25 + y0, D); c.set(34, 25 + y0, D)
    # neck (thick)
    c.rect(28, 29 + y0, 35, 30 + y0, M)
    # flat cap: narrow, flat crown, short brim
    c.rect(24, 7 + y0, 39, 7 + y0, D)
    c.rect(23, 8 + y0, 40, 11 + y0, D)
    c.rect(25, 8 + y0, 33, 8 + y0, M)            # top highlight
    c.rect(23, 11 + y0, 40, 11 + y0, K)          # crown seam / band
    c.rect(24, 12 + y0, 39, 12 + y0, K)          # brim
    c.rect(26, 13 + y0, 37, 13 + y0, K)          # brim lip over the brow
    c.rect(24, 14 + y0, 39, 14 + y0, M)          # brim shadow on forehead
    c.set(24, 14 + y0, D); c.set(39, 14 + y0, D)


# ---------- arms ----------
def sleeve(c, side, dy):
    x0 = 18 if side < 0 else 43
    c.rect(x0, 32 + dy, x0 + 2, 36 + dy, W)
    c.rect(x0, 35 + dy, x0 + 2, 35 + dy, L)
    return x0


def arm_hang(c, side, dy):
    x0 = sleeve(c, side, dy)
    c.rect(x0, 37 + dy, x0 + 2, 42 + dy, L)
    c.rect(x0 + (2 if side > 0 else 0), 37 + dy, x0 + (2 if side > 0 else 0), 42 + dy, M)
    return (x0 + 1, 44 + dy)


def arm_shoulder(c, side, dy):
    """forearm across the chest, fist near the strap (wrench rests on the shoulder)"""
    x0 = sleeve(c, side, dy)
    if side < 0:
        c.rect(19, 37 + dy, 24, 39 + dy, L); c.rect(19, 39 + dy, 24, 39 + dy, M)
        return (25, 37 + dy)
    c.rect(39, 37 + dy, 44, 39 + dy, L); c.rect(39, 39 + dy, 44, 39 + dy, M)
    return (38, 37 + dy)


def arm_raise(c, side, dy):
    x0 = 18 if side < 0 else 43
    c.rect(x0, 31 + dy, x0 + 2, 34 + dy, W)
    c.rect(x0, 23 + dy, x0 + 2, 30 + dy, L)
    c.rect(x0 + (2 if side > 0 else 0), 23 + dy, x0 + (2 if side > 0 else 0), 30 + dy, M)
    return (x0 + 1, 21 + dy)


def arm_strike(c, side, dy):
    x0 = sleeve(c, side, dy)
    c.rect(x0, 37 + dy, x0 + 2, 40 + dy, L)
    if side < 0:
        c.rect(19, 40 + dy, 23, 42 + dy, L)
        return (23, 42 + dy)
    c.rect(40, 40 + dy, 44, 42 + dy, L)
    return (40, 42 + dy)


def compose(kind):
    c = Canvas(N, N)
    dy = 1 if kind == "idle1" else 0
    body(c, dy)
    layers = []   # (wrench layer, fist pos) drawn after arms
    if kind in ("idle0", "idle1"):
        fx, fy = arm_shoulder(c, -1, dy)
        layers.append((wrench_layer(fx, fy, -1, -1, tail=2, length=8), (fx, fy)))
        fx, fy = arm_hang(c, +1, dy)
        layers.append((wrench_layer(fx, fy, +1, +1, tail=1, length=6), (fx, fy)))
        face = "tired"
    else:
        lead = -1 if kind == "work_L" else +1
        fx, fy = arm_strike(c, lead, 0)
        layers.append((wrench_layer(fx, fy, -lead, +1, tail=1, length=5), (fx, fy)))
        fx, fy = arm_raise(c, -lead, 0)
        layers.append((wrench_layer(fx, fy, -lead, -1, tail=2, length=6), (fx, fy)))
        face = "effort"
    head(c, dy, face)
    outline(c)
    for w, (fx, fy) in layers:
        c.blit(w, 0, 0)
        fist(c, fx, fy)
        for (a, b) in ((-2, -1), (-2, 0), (-2, 1), (2, -1), (2, 0), (2, 1), (-1, -2), (0, -2), (1, -2), (-1, 2), (0, 2), (1, 2)):
            if c.get(fx + a, fy + b) is None:
                c.set(fx + a, fy + b, K)
    return c


if __name__ == "__main__":
    fr = {k: compose(k) for k in ("idle0", "idle1", "work_L", "work_R")}
    pickle.dump(fr, open(os.path.join(HERE, "worker2.pkl"), "wb"))
    d = pickle.load(open(os.path.join(HERE, "assets.pkl"), "rb"))
    pv = os.path.join(HERE, "preview")

    strip = Canvas(4 * 70, 70, M)
    for i, k in enumerate(("idle0", "idle1", "work_L", "work_R")):
        strip.blit(fr[k], 3 + i * 70, 3)
    strip.image().resize((strip.w * 6, strip.h * 6), Image.NEAREST).save(os.path.join(pv, "worker_v2_frames_x6.png"))

    def scene_with(f):
        sc = Canvas(480, 270); sc.blit(d["bg"], 0, 0); sc.blit(d["boss"][0], 236, 104)
        px = round((1.1 + 8) * 30); by = 190
        sc.blit(f, px - 32, by - 47)
        x0, x1 = round((-5.4 + 8) * 30), round((6.0 + 8) * 30) - 1
        x = x0
        while x < x1:
            sc.blit(d["belt"][0], x, by); x += 30
        sc.rect(x0, by + 12, x1, 213, D); sc.rect(x0, by + 12, x1, by + 12, K)
        for lx in range(x0 + 14, x1, 30):
            sc.rect(lx, by + 15, lx + 1, 210, K)
        sc.blit(d["parts"][("gear", "idle")], px - 12, by - 22)
        sc.blit(d["mach"][0], round((5.0 + 8) * 30) - 2, by - 66)
        return sc

    scene_with(fr["work_L"]).image().crop((190, 115, 390, 225)).resize((800, 440), Image.NEAREST) \
        .save(os.path.join(pv, "worker_v2_scene.png"))
    seq = ["idle0"] * 2 + ["idle1"] * 2 + ["idle0"] * 2 + ["idle1"] * 2 + ["work_L", "work_R"] * 3
    g = [scene_with(fr[k]).image().crop((190, 115, 390, 225)).resize((800, 440), Image.NEAREST)
         .convert("P", palette=Image.ADAPTIVE) for k in seq]
    g[0].save(os.path.join(pv, "worker_v2_anim.gif"), save_all=True, append_images=g[1:],
              duration=[250] * 8 + [120] * 6, loop=0)
    print("ok")
