"""Clock Out! worker — final sheets (design v4). 64x64 per frame, 5 grays.
Animations: idle(2) move(4) work(2) mistake(2) bound_fly(2) bound_boss(2) clockout(2) linestop(2)"""
import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
import worker4 as w4           # patches worker3 with v4 body/arms/ring wrench
import worker3 as w3
from worker2 import outline
from gen import Canvas, K, D, M, L, W, sheet
from PIL import Image

N = 64
HERE = os.path.dirname(__file__)


# ---------- head with options ----------
def head2(face="tired", cap_dy=0, hat=True, sweat_side=0):
    c = Canvas(N, N)
    cx, cy = 31.5, 20.5
    inside = lambda x, y: ((x - cx - .5) / 8.6) ** 2 + ((y - cy - .5) / 8.4) ** 2 <= 1.0
    c.mask(inside, L)
    c.mask(lambda x, y: inside(x, y) and (x > cx + 6.2 or y > cy + 7.0), M)
    c.rect(22, 18, 22, 21, L); c.rect(41, 18, 41, 21, M)
    c.rect(23, 15, 24, 19, M); c.rect(39, 15, 40, 19, M)
    if face in ("tired", "effort"):
        c.rect(27, 17, 29, 17, D); c.rect(34, 17, 36, 17, D)
        c.rect(27, 19, 29, 19, D); c.rect(34, 19, 36, 19, D)
        c.set(28, 20, K); c.set(35, 20, K)
        c.rect(30, 25, 33, 25, D if face == "tired" else K)
    elif face == "surprised":
        c.rect(27, 16, 29, 16, D); c.rect(34, 16, 36, 16, D)
        c.rect(28, 19, 28, 20, K); c.rect(35, 19, 35, 20, K)
        c.rect(31, 25, 32, 26, D)
    elif face == "squint":
        c.rect(27, 17, 29, 17, D); c.rect(34, 17, 36, 17, D)
        c.rect(27, 20, 29, 20, K); c.rect(34, 20, 36, 20, K)
        c.rect(30, 25, 33, 25, D); c.set(33, 24, D)
    elif face == "closed":
        c.rect(27, 18, 29, 18, D); c.rect(34, 18, 36, 18, D)
        c.rect(27, 20, 29, 20, K); c.rect(34, 20, 36, 20, K)
        c.rect(30, 25, 33, 25, D)
    elif face == "smile":
        c.rect(27, 16, 29, 16, D); c.rect(34, 16, 36, 16, D)
        for (x, y) in ((27, 20), (28, 19), (29, 20), (34, 20), (35, 19), (36, 20)):
            c.set(x, y, K)
        c.rect(30, 26, 33, 26, D); c.set(29, 25, D); c.set(34, 25, D)
    elif face == "blank":   # line stop: eyes hidden by the cap
        c.rect(30, 25, 33, 25, D)
    c.rect(32, 20, 32, 23, M); c.set(31, 23, M)
    c.set(26, 23, M); c.set(37, 23, M)
    c.rect(28, 29, 35, 29, M)
    if hat:
        cap(c, 0, cap_dy)
    else:   # thinning hair
        c.rect(25, 12, 38, 12, M); c.rect(23, 13, 40, 14, M)
        c.rect(27, 12, 30, 12, D); c.rect(24, 13, 26, 13, D); c.rect(37, 13, 39, 14, D)
    if sweat_side:
        sx = 20 if sweat_side < 0 else 43
        c.set(sx, 16, W); c.set(sx, 17, L)
    return c


def cap(c, ox, oy):
    c.rect(24 + ox, 8 + oy, 39 + ox, 8 + oy, D)
    c.rect(23 + ox, 9 + oy, 40 + ox, 12 + oy, D)
    c.rect(25 + ox, 9 + oy, 33 + ox, 9 + oy, M)
    c.rect(23 + ox, 12 + oy, 40 + ox, 12 + oy, K)
    c.rect(24 + ox, 13 + oy, 39 + ox, 13 + oy, K)
    c.rect(26 + ox, 14 + oy, 37 + ox, 14 + oy, K)
    if oy <= 0:
        c.rect(24 + ox, 15 + oy, 39 + ox, 15 + oy, M)


def small_cap(c, x, y):
    """cap held in a hand / waved (seen from the side): 9x4"""
    c.rect(x, y, x + 7, y + 2, M); c.rect(x + 1, y, x + 5, y, L)
    c.rect(x, y + 2, x + 7, y + 2, D)
    c.rect(x + 2, y + 3, x + 9, y + 3, K)


def build(arms, face="tired", body_dy=0, head_dy=0, head_dx=0, cap_dy=0, hat=True,
          sweat=0, extra=None, held_cap=None):
    """arms: list of (armfunc, side, wrench) with wrench=(dx,dy,tail,length) or None"""
    c = Canvas(N, N)
    w4.body(c, body_dy)
    layers = []
    for fn, side, wr in arms:
        fx, fy = fn(c, side, body_dy)
        layers.append((fx, fy, wr))
    h = head2(face, cap_dy, hat, sweat)
    c.blit(h, head_dx, head_dy)
    if held_cap:
        small_cap(c, *held_cap)
    if extra:
        extra(c)
    outline(c)
    for fx, fy, wr in layers:
        if wr:
            c.blit(w3.wrench_layer(fx, fy, *wr), 0, 0)
        w3.fist(c, fx, fy)
        for (a, b) in ((-2, -1), (-2, 0), (-2, 1), (2, -1), (2, 0), (2, 1), (-1, -2), (0, -2), (1, -2), (-1, 2), (0, 2), (1, 2)):
            if c.get(fx + a, fy + b) is None:
                c.set(fx + a, fy + b, K)
    return c


def lifted(frame, dy):
    """move the whole frame up by dy pixels (a real hop: feet off the floor)"""
    c = Canvas(N, N)
    c.blit(frame, 0, -dy)
    return c


SH, HG, RA, ST = w4.arm_shoulder, w4.arm_hang, w4.arm_raise, w4.arm_strike

FRAMES = {
    # idle: wrench on the shoulder, breathing 1px
    "idle_0": lambda: build([(SH, -1, (-1, -1, 2, 6)), (HG, +1, (+1, +1, 1, 5))]),
    "idle_1": lambda: build([(SH, -1, (-1, -1, 2, 6)), (HG, +1, (+1, +1, 1, 5))], body_dy=1, head_dy=1),
    # move: both arms down, small hop. 4 frames = take-off, rise, peak, landing
    # (one frame per position step of Worker.moveSteps; 0 and 1 are the original 2-frame cycle)
    "move_0": lambda: build([(HG, -1, (-1, +1, 1, 5)), (HG, +1, (+1, +1, 1, 5))]),
    "move_1": lambda: build([(HG, -1, (-1, +1, 1, 4)), (HG, +1, (+1, +1, 1, 4))], body_dy=-1, head_dy=-2),
    # peak: the whole figure (feet too) leaves the floor by 2px, wrenches trail shorter
    "move_2": lambda: lifted(build([(HG, -1, (-1, +1, 1, 3)), (HG, +1, (+1, +1, 1, 3))], body_dy=-1, head_dy=-2), 2),
    # landing: squash 1px (same as the idle breath), wrenches swing long
    "move_3": lambda: build([(HG, -1, (-1, +1, 1, 5)), (HG, +1, (+1, +1, 1, 5))], body_dy=1, head_dy=1),
    # work: alternating strikes
    "work_0": lambda: build([(ST, -1, (+1, +1, 1, 4)), (RA, +1, (+1, -1, 2, 5))], face="effort", sweat=-1),
    "work_1": lambda: build([(ST, +1, (-1, +1, 1, 4)), (RA, -1, (-1, -1, 2, 5))], face="effort", sweat=+1),
    # mistake: wrenches crossed (tangled), cap pops
    "mistake_0": lambda: build([(ST, -1, (+1, -1, 1, 5)), (ST, +1, (-1, -1, 1, 5))], face="surprised", cap_dy=-2),
    "mistake_1": lambda: build([(ST, -1, (+1, -1, 1, 5)), (ST, +1, (-1, -1, 1, 5))], face="surprised", cap_dy=-1),
    # bound by the fly: shaking head, flailing one arm at a time
    "fly_0": lambda: build([(RA, -1, (-1, -1, 2, 5)), (HG, +1, (+1, +1, 1, 5))], face="squint", head_dx=-1),
    "fly_1": lambda: build([(HG, -1, (-1, +1, 1, 5)), (RA, +1, (+1, -1, 2, 5))], face="squint", head_dx=1),
    # bound by the boss: cap off, held at the chest, bowing
    "boss_0": lambda: build([(SH, -1, None), (HG, +1, (+1, +1, 1, 5))], face="closed", hat=False,
                            held_cap=(27, 36)),
    "boss_1": lambda: build([(SH, -1, None), (HG, +1, (+1, +1, 1, 5))], face="closed", hat=False,
                            body_dy=1, head_dy=3, held_cap=(27, 37)),
    # clock out: smile, waving the cap
    "clockout_0": lambda: build([(HG, -1, None), (RA, +1, None)], face="smile", hat=False,
                                held_cap=(40, 17)),
    "clockout_1": lambda: build([(HG, -1, None), (RA, +1, None)], face="smile", hat=False,
                                body_dy=-1, head_dy=-1, held_cap=(42, 15)),
    # line stop: wrenches dropped, cap slides over the eyes, sinking
    "linestop_0": lambda: build([(HG, -1, None), (HG, +1, None)], face="blank", cap_dy=3, head_dy=1, body_dy=1),
    "linestop_1": lambda: build([(HG, -1, None), (HG, +1, None)], face="blank", cap_dy=4, head_dy=3, body_dy=3),
}

ANIMS = ["idle", "move", "work", "mistake", "fly", "boss", "clockout", "linestop"]

if __name__ == "__main__":
    fr = {k: f() for k, f in FRAMES.items()}
    pickle.dump(fr, open(os.path.join(HERE, "worker_final.pkl"), "wb"))
    for a in ANIMS:
        count = sum(1 for k in fr if k.startswith(a + "_"))   # move has 4 frames, the rest 2
        sheet([fr[f"{a}_{i}"] for i in range(count)]).save(f"Worker/worker_{a}.png")
    pv = os.path.join(HERE, "preview")
    s = Canvas(8 * 68, 2 * 68, M)
    for i, a in enumerate(ANIMS):
        for j in range(2):
            s.blit(fr[f"{a}_{j}"], 2 + i * 68, 2 + j * 68)
    s.image().resize((s.w * 4, s.h * 4), Image.NEAREST).save(os.path.join(pv, "worker_all_x4.png"))
    print("ok")
