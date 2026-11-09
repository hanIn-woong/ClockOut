"""Clock Out! worker v3 — weary, sympathetic middle-aged 1930s worker. 64x64, 5 grays."""
import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
from gen import Canvas, K, D, M, L, W, OUT, sheet
from worker2 import outline
from PIL import Image

N = 64
HERE = os.path.dirname(__file__)

HEAD6 = ["LM..MM",
         "LM..MM",
         "LMMMMM",
         "LMMMMM",
         "..MM..",
         "..MM.."]


def wrench_layer(gx, gy, dx, dy, tail=2, length=6):
    w = Canvas(N, N)
    for t in range(-tail, length + 1):
        x, y = gx + t * dx, gy + t * dy
        w.set(x, y, W); w.set(x + dx, y, M); w.set(x, y + 1, M)      # ~3px thick
    ex, ey = gx + length * dx, gy + length * dy
    rows = HEAD6 if dy < 0 else HEAD6[::-1]
    nx, ny = ex + dx, ey + dy
    oy = ny - (5 if dy < 0 else 0)
    ox = nx - 2 + (1 if dx > 0 else 0)
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != ".":
                w.set(ox + i, oy + j, {"L": L, "M": M}[ch])
    outline(w)
    return w


def fist(c, x, y):
    c.rect(x - 1, y - 1, x + 1, y + 1, L)
    c.set(x + 1, y + 1, M)


def body(c, dy):
    c.rect(23, 60, 30, 63, K); c.rect(33, 60, 40, 63, K)
    c.rect(24, 47, 30, 59, D); c.rect(33, 47, 39, 59, D)
    # narrow, slumped shoulders
    c.rect(22, 33 + dy, 41, 47 + dy, W)
    c.set(22, 33 + dy, None); c.set(41, 33 + dy, None)
    c.rect(22, 44 + dy, 22, 47 + dy, L); c.rect(41, 44 + dy, 41, 47 + dy, L)
    # overalls: bib with a 1px belly bulge, waist
    c.rect(25, 36 + dy, 38, 47 + dy, D)
    c.rect(24, 42 + dy, 39, 46 + dy, D)
    c.rect(22, 45 + dy, 41, 47 + dy, D)
    c.rect(25, 36 + dy, 38, 36 + dy, K)
    c.rect(25, 32 + dy, 26, 36 + dy, D); c.rect(37, 32 + dy, 38, 36 + dy, D)
    c.set(26, 37 + dy, W); c.set(37, 37 + dy, W)
    c.rect(28, 38 + dy, 32, 41 + dy, K); c.rect(29, 39 + dy, 31, 40 + dy, M)   # pocket
    # sewn-on patch (right side of the bib)
    c.rect(34, 40 + dy, 37, 43 + dy, M)
    for (x, y) in ((34, 40), (37, 40), (34, 43), (37, 43), (35, 41), (36, 42)):
        c.set(x, y + dy, D)
    c.set(23, 46 + dy, L); c.set(40, 46 + dy, L)
    c.rect(29, 31 + dy, 34, 33 + dy, W); c.set(31, 33 + dy, L); c.set(32, 33 + dy, L)


def head(c, dy, face="tired", sweat_side=0):
    y0 = dy + 1            # head sits 1px lower = slouch
    # narrower face, softer jaw
    c.rect(24, 13 + y0, 39, 24 + y0, L)
    c.rect(25, 25 + y0, 38, 25 + y0, L)
    c.rect(26, 26 + y0, 37, 26 + y0, L)
    c.rect(28, 27 + y0, 35, 27 + y0, L)
    c.rect(39, 15 + y0, 39, 24 + y0, M); c.set(38, 25 + y0, M); c.set(37, 26 + y0, M)
    c.rect(30, 27 + y0, 35, 27 + y0, M)
    c.rect(23, 17 + y0, 23, 20 + y0, L); c.rect(40, 17 + y0, 40, 20 + y0, M)   # ears
    c.rect(24, 15 + y0, 25, 19 + y0, M); c.rect(38, 15 + y0, 39, 19 + y0, M)   # grey sideburns
    if face == "smile":
        for (x, y) in ((27, 16), (28, 15), (29, 16), (34, 16), (35, 15), (36, 16)):
            c.set(x, y + y0, D)
        for (x, y) in ((27, 19), (28, 18), (29, 19), (34, 19), (35, 18), (36, 19)):
            c.set(x, y + y0, K)
    else:
        # worried brows: inner ends raised
        for (x, y) in ((27, 17), (28, 17), (29, 16), (36, 17), (35, 17), (34, 16)):
            c.set(x, y + y0, D)
        # heavy lids + 2px pupils + bags
        c.rect(27, 18 + y0, 29, 18 + y0, D); c.rect(34, 18 + y0, 36, 18 + y0, D)
        c.rect(28, 19 + y0, 28, 20 + y0, K); c.rect(35, 19 + y0, 35, 20 + y0, K)
        c.set(27, 21 + y0, M); c.set(28, 21 + y0, M); c.set(35, 21 + y0, M); c.set(36, 21 + y0, M)
    # nose (vertical) + nostril
    c.rect(32, 19 + y0, 32, 22 + y0, M); c.set(31, 23 + y0, M)
    # mouth
    if face == "smile":
        c.rect(31, 25 + y0, 32, 25 + y0, D); c.set(30, 24 + y0, D); c.set(33, 24 + y0, D)
    elif face == "effort":
        c.rect(30, 24 + y0, 33, 24 + y0, D)
    else:
        c.rect(31, 24 + y0, 32, 24 + y0, D); c.set(30, 25 + y0, D); c.set(33, 25 + y0, D)
    c.rect(29, 28 + y0, 34, 30 + y0, M)                  # neck
    # flat cap: head-width, flat top, short brim
    c.rect(24, 7 + y0, 39, 7 + y0, D)
    c.rect(23, 8 + y0, 40, 11 + y0, D)
    c.rect(26, 8 + y0, 33, 8 + y0, M)
    c.rect(23, 11 + y0, 40, 11 + y0, K)
    c.rect(24, 12 + y0, 39, 12 + y0, K)
    c.rect(27, 13 + y0, 36, 13 + y0, K)
    c.rect(24, 14 + y0, 39, 14 + y0, M)
    if sweat_side:
        sx = 22 if sweat_side < 0 else 41
        c.set(sx, 15 + y0, W); c.set(sx, 16 + y0, L); c.set(sx + (1 if sweat_side < 0 else -1), 16 + y0, None)


def sleeve(c, side, dy):
    x0 = 19 if side < 0 else 42
    c.rect(x0, 33 + dy, x0 + 2, 37 + dy, W); c.rect(x0, 36 + dy, x0 + 2, 36 + dy, L)
    return x0


def arm_hang(c, side, dy):
    x0 = sleeve(c, side, dy)
    c.rect(x0, 38 + dy, x0 + 2, 43 + dy, L)
    c.rect(x0 + (2 if side > 0 else 0), 38 + dy, x0 + (2 if side > 0 else 0), 43 + dy, M)
    return (x0 + 1, 45 + dy)


def arm_shoulder(c, side, dy):
    sleeve(c, side, dy)
    if side < 0:
        c.rect(20, 38 + dy, 25, 40 + dy, L); c.rect(20, 40 + dy, 25, 40 + dy, M)
        return (26, 38 + dy)
    c.rect(38, 38 + dy, 43, 40 + dy, L); c.rect(38, 40 + dy, 43, 40 + dy, M)
    return (37, 38 + dy)


def arm_raise(c, side, dy):
    x0 = 19 if side < 0 else 42
    c.rect(x0, 32 + dy, x0 + 2, 35 + dy, W)
    c.rect(x0, 24 + dy, x0 + 2, 31 + dy, L)
    c.rect(x0 + (2 if side > 0 else 0), 24 + dy, x0 + (2 if side > 0 else 0), 31 + dy, M)
    return (x0 + 1, 22 + dy)


def arm_strike(c, side, dy):
    x0 = sleeve(c, side, dy)
    c.rect(x0, 38 + dy, x0 + 2, 41 + dy, L)
    if side < 0:
        c.rect(20, 41 + dy, 24, 43 + dy, L); return (24, 43 + dy)
    c.rect(39, 41 + dy, 43, 43 + dy, L); return (39, 43 + dy)


def compose(kind):
    c = Canvas(N, N)
    dy = 1 if kind == "idle1" else 0
    body(c, dy)
    layers = []
    if kind in ("idle0", "idle1"):
        fx, fy = arm_shoulder(c, -1, dy)
        layers.append((wrench_layer(fx, fy, -1, -1, tail=2, length=6), (fx, fy)))
        fx, fy = arm_hang(c, +1, dy)
        layers.append((wrench_layer(fx, fy, +1, +1, tail=1, length=5), (fx, fy)))
        head(c, dy, "tired")
    else:
        lead = -1 if kind == "work_L" else +1
        fx, fy = arm_strike(c, lead, 0)
        layers.append((wrench_layer(fx, fy, -lead, +1, tail=1, length=4), (fx, fy)))
        fx, fy = arm_raise(c, -lead, 0)
        layers.append((wrench_layer(fx, fy, -lead, -1, tail=2, length=5), (fx, fy)))
        head(c, 0, "effort", sweat_side=lead)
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
    pickle.dump(fr, open(os.path.join(HERE, "worker3.pkl"), "wb"))
    d = pickle.load(open(os.path.join(HERE, "assets.pkl"), "rb"))
    pv = os.path.join(HERE, "preview")
    strip = Canvas(4 * 70, 70, M)
    for i, k in enumerate(("idle0", "idle1", "work_L", "work_R")):
        strip.blit(fr[k], 3 + i * 70, 3)
    strip.image().resize((strip.w * 6, strip.h * 6), Image.NEAREST).save(os.path.join(pv, "worker_v3_frames_x6.png"))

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

    scene_with(fr["idle0"]).image().crop((190, 115, 390, 225)).resize((800, 440), Image.NEAREST) \
        .save(os.path.join(pv, "worker_v3_scene.png"))
    seq = ["idle0"] * 2 + ["idle1"] * 2 + ["idle0"] * 2 + ["idle1"] * 2 + ["work_L", "work_R"] * 3
    g = [scene_with(fr[k]).image().crop((190, 115, 390, 225)).resize((800, 440), Image.NEAREST)
         .convert("P", palette=Image.ADAPTIVE) for k in seq]
    g[0].save(os.path.join(pv, "worker_v3_anim.gif"), save_all=True, append_images=g[1:],
              duration=[250] * 8 + [120] * 6, loop=0)
    print("ok")
