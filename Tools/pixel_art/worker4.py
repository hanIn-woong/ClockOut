"""Clock Out! worker v4 — chubby middle-aged worker, round face, rounded shoulders, deadpan face."""
import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
import worker3 as w3
from gen import Canvas, K, D, M, L, W
from PIL import Image

HERE = os.path.dirname(__file__)


def body(c, dy):
    c.rect(23, 60, 30, 63, K); c.rect(33, 60, 40, 63, K)
    c.rect(24, 47, 30, 59, D); c.rect(33, 47, 39, 59, D)
    # rounded shoulders, pear-shaped torso
    c.rect(24, 31 + dy, 39, 31 + dy, W)
    c.rect(22, 32 + dy, 41, 32 + dy, W)
    c.rect(21, 33 + dy, 42, 47 + dy, W)
    c.rect(21, 43 + dy, 21, 47 + dy, L); c.rect(42, 43 + dy, 42, 47 + dy, L)
    # overalls: bib with a 2px belly bulge
    c.rect(25, 36 + dy, 38, 47 + dy, D)
    c.rect(24, 40 + dy, 39, 47 + dy, D)
    c.rect(23, 42 + dy, 40, 46 + dy, D)
    c.rect(21, 45 + dy, 42, 47 + dy, D)
    c.rect(25, 36 + dy, 38, 36 + dy, K)
    c.rect(25, 32 + dy, 26, 36 + dy, D); c.rect(37, 32 + dy, 38, 36 + dy, D)
    c.set(26, 37 + dy, W); c.set(37, 37 + dy, W)
    c.rect(28, 38 + dy, 32, 41 + dy, K); c.rect(29, 39 + dy, 31, 40 + dy, M)
    c.rect(34, 41 + dy, 37, 44 + dy, M)
    for (x, y) in ((34, 41), (37, 41), (34, 44), (37, 44), (35, 42), (36, 43)):
        c.set(x, y + dy, D)
    c.set(22, 46 + dy, L); c.set(41, 46 + dy, L)
    c.rect(28, 30 + dy, 35, 32 + dy, W); c.set(31, 32 + dy, L); c.set(32, 32 + dy, L)


def head(c, dy, face="tired", sweat_side=0):
    y0 = dy
    cx, cy = 31.5, 20.5
    inside = lambda x, y: ((x - cx - .5) / 8.6) ** 2 + ((y - cy - .5) / 8.4) ** 2 <= 1.0
    c.mask(inside, L)
    c.mask(lambda x, y: inside(x, y) and (x > cx + 6.2 or y > cy + 7.0), M)    # shade + under-chin
    # move everything by y0
    if y0:
        for y in range(63, 11, -1):
            for x in range(20, 44):
                if c.get(x, y - y0) in (L, M) and inside(x + .5, y - y0 + .5):
                    pass
    c.rect(22, 18 + y0, 22, 21 + y0, L); c.rect(41, 18 + y0, 41, 21 + y0, M)    # ears
    c.rect(23, 15 + y0, 24, 19 + y0, M); c.rect(39, 15 + y0, 40, 19 + y0, M)    # grey sideburns
    if face == "smile":
        c.rect(27, 17 + y0, 29, 17 + y0, D); c.rect(34, 17 + y0, 36, 17 + y0, D)
        for (x, y) in ((27, 20), (28, 19), (29, 20), (34, 20), (35, 19), (36, 20)):
            c.set(x, y + y0, K)
        c.rect(30, 26 + y0, 33, 26 + y0, D); c.set(29, 25 + y0, D); c.set(34, 25 + y0, D)
    else:
        # deadpan: flat brows, half-closed lids, small pupils, flat mouth
        c.rect(27, 17 + y0, 29, 17 + y0, D); c.rect(34, 17 + y0, 36, 17 + y0, D)
        c.rect(27, 19 + y0, 29, 19 + y0, D); c.rect(34, 19 + y0, 36, 19 + y0, D)
        c.set(28, 20 + y0, K); c.set(35, 20 + y0, K)
        c.rect(30, 25 + y0, 33, 25 + y0, D if face == "tired" else K)
    # nose (vertical) + nostril, cheeks
    c.rect(32, 20 + y0, 32, 23 + y0, M); c.set(31, 23 + y0, M)
    c.set(26, 23 + y0, M); c.set(37, 23 + y0, M)
    # short, thick neck mostly hidden by the collar
    c.rect(28, 29 + y0, 35, 29 + y0, M)
    # flat cap
    c.rect(24, 8 + y0, 39, 8 + y0, D)
    c.rect(23, 9 + y0, 40, 12 + y0, D)
    c.rect(25, 9 + y0, 33, 9 + y0, M)
    c.rect(23, 12 + y0, 40, 12 + y0, K)
    c.rect(24, 13 + y0, 39, 13 + y0, K)
    c.rect(26, 14 + y0, 37, 14 + y0, K)
    c.rect(24, 15 + y0, 39, 15 + y0, M)
    if sweat_side:
        sx = 20 if sweat_side < 0 else 43
        c.set(sx, 16 + y0, W); c.set(sx, 17 + y0, L)


def head_at(c, dy, face="tired", sweat_side=0):
    tmp = Canvas(64, 64)
    head(tmp, 0, face, sweat_side)
    c.blit(tmp, 0, dy)


def sleeve(c, side, dy):
    x0 = 18 if side < 0 else 43
    c.rect(x0, 34 + dy, x0 + 2, 38 + dy, W)
    c.set(x0 if side < 0 else x0 + 2, 34 + dy, None)        # rounded shoulder
    c.rect(x0 + (1 if side < 0 else 0), 33 + dy, x0 + (2 if side < 0 else 1), 33 + dy, W)
    c.rect(x0, 37 + dy, x0 + 2, 37 + dy, L)
    return x0


def arm_hang(c, side, dy):
    x0 = sleeve(c, side, dy)
    c.rect(x0, 39 + dy, x0 + 2, 44 + dy, L)
    c.rect(x0 + (2 if side > 0 else 0), 39 + dy, x0 + (2 if side > 0 else 0), 44 + dy, M)
    return (x0 + 1, 46 + dy)


def arm_shoulder(c, side, dy):
    sleeve(c, side, dy)
    if side < 0:
        c.rect(19, 39 + dy, 25, 41 + dy, L); c.rect(19, 41 + dy, 25, 41 + dy, M)
        return (26, 39 + dy)
    c.rect(38, 39 + dy, 44, 41 + dy, L); c.rect(38, 41 + dy, 44, 41 + dy, M)
    return (37, 39 + dy)


def arm_raise(c, side, dy):
    x0 = 18 if side < 0 else 43
    c.rect(x0, 33 + dy, x0 + 2, 36 + dy, W)
    c.rect(x0, 25 + dy, x0 + 2, 32 + dy, L)
    c.rect(x0 + (2 if side > 0 else 0), 25 + dy, x0 + (2 if side > 0 else 0), 32 + dy, M)
    return (x0 + 1, 23 + dy)


def arm_strike(c, side, dy):
    x0 = sleeve(c, side, dy)
    c.rect(x0, 39 + dy, x0 + 2, 42 + dy, L)
    if side < 0:
        c.rect(19, 42 + dy, 23, 44 + dy, L); return (23, 44 + dy)
    c.rect(40, 42 + dy, 44, 44 + dy, L); return (40, 44 + dy)


w3.HEAD6 = [".LMMM.",
            "LM..MM",
            "LM..MM",
            ".MMMM.",
            "..MM..",
            "..MM.."]
w3.body = body
w3.head = head_at
w3.sleeve = sleeve
w3.arm_hang = arm_hang
w3.arm_shoulder = arm_shoulder
w3.arm_raise = arm_raise
w3.arm_strike = arm_strike

if __name__ == "__main__":
    fr = {k: w3.compose(k) for k in ("idle0", "idle1", "work_L", "work_R")}
    pickle.dump(fr, open(os.path.join(HERE, "worker4.pkl"), "wb"))
    d = pickle.load(open(os.path.join(HERE, "assets.pkl"), "rb"))
    pv = os.path.join(HERE, "preview")
    strip = Canvas(4 * 70, 70, M)
    for i, k in enumerate(("idle0", "idle1", "work_L", "work_R")):
        strip.blit(fr[k], 3 + i * 70, 3)
    strip.image().resize((strip.w * 6, strip.h * 6), Image.NEAREST).save(os.path.join(pv, "worker_v4_frames_x6.png"))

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
        .save(os.path.join(pv, "worker_v4_scene.png"))
    seq = ["idle0"] * 2 + ["idle1"] * 2 + ["idle0"] * 2 + ["idle1"] * 2 + ["work_L", "work_R"] * 3
    g = [scene_with(fr[k]).image().crop((190, 115, 390, 225)).resize((800, 440), Image.NEAREST)
         .convert("P", palette=Image.ADAPTIVE) for k in seq]
    g[0].save(os.path.join(pv, "worker_v4_anim.gif"), save_all=True, append_images=g[1:],
              duration=[250] * 8 + [120] * 6, loop=0)
    print("ok")
