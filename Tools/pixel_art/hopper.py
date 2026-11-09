"""Clock Out! #51 hopper art: belt front panel, inspection gate, hopper, timer gauge, life icons."""
import os, sys, math, pickle
sys.path.insert(0, os.path.dirname(__file__))
from gen import Canvas, K, D, M, L, W, sheet
from worker2 import outline
from PIL import Image

HERE = os.path.dirname(__file__)
A = "A"


# ---------- belt front panel (tiles) ----------
def belt_front():
    top = Canvas(30, 4)
    top.rect(0, 0, 29, 0, K); top.rect(0, 1, 29, 3, D); top.rect(0, 1, 29, 1, M)
    for x in (6, 21):
        top.set(x, 2, L)
    top.save("Belt/belt_front_top.png")
    fill = Canvas(30, 30, D)
    fill.rect(14, 0, 15, 29, K)                 # panel seam
    fill.rect(16, 0, 16, 29, M)
    for y in (4, 25):
        fill.set(10, y, L); fill.set(20, y, L)
    top.save("Belt/belt_front_top.png")
    fill.save("Belt/belt_front_fill.png")
    return top, fill


# ---------- inspection gate (30x44, bottom = belt top), 2 frames ----------
def gate(push):
    c = Canvas(30, 44)
    for x0 in (1, 25):                           # posts
        c.rect(x0, 6, x0 + 3, 43, D); c.rect(x0, 6, x0, 43, M)
        c.rect(x0 - 1, 41, x0 + 4, 43, K)        # feet
    c.rect(0, 2, 29, 7, D); c.rect(0, 2, 29, 2, M); c.rect(0, 7, 29, 7, K)   # beam
    c.rect(12, 0, 17, 1, K); c.rect(13, 0, 16, 0, L if push else M)         # lamp
    c.set(4, 4, L); c.set(25, 4, L)
    c.rect(14, 8, 15, 11, K)                     # hinge
    if not push:   # paddle folded up under the beam
        c.rect(7, 9, 22, 11, M); c.rect(7, 9, 22, 9, L); c.rect(7, 11, 22, 11, K)
    else:          # paddle swung down to the belt, motion marks
        c.rect(9, 12, 20, 38, M); c.rect(9, 12, 9, 38, L); c.rect(20, 12, 20, 38, D)
        c.rect(9, 38, 20, 39, K)
        for (x, y) in ((6, 20), (6, 24), (23, 20), (23, 24)):
            c.set(x, y, W); c.set(x, y + 1, W)
    outline(c)
    return c


# ---------- hopper (40x62): rim at belt top, glass window, trap door at the bottom ----------
def hopper(open_):
    c = Canvas(40, 62)
    c.rect(2, 4, 37, 50, M)                                   # body (lighter than the belt panel)
    c.rect(2, 4, 2, 50, L); c.rect(37, 4, 37, 50, D)
    c.rect(0, 0, 39, 4, D); c.rect(0, 0, 39, 0, L); c.rect(0, 1, 39, 1, M); c.rect(0, 4, 39, 4, K)   # rim
    for (x, y) in ((4, 2), (35, 2), (4, 47), (35, 47)):
        c.set(x, y, L)
    # glass window (transparent: the stacked parts behind show through)
    c.rect(6, 7, 33, 45, K)
    c.rect(7, 8, 32, 44, None)
    for t in range(4):                                        # glare
        c.set(9 + t, 12 - t, W); c.set(27 + t, 43 - t, W)
    # trap door
    c.rect(4, 50, 35, 50, K)
    if not open_:
        c.rect(6, 51, 33, 52, D); c.rect(6, 53, 33, 53, K)
    else:
        for t in range(5):
            c.rect(6 + t, 51 + t, 8 + t, 51 + t, D)
            c.rect(31 - t, 51 + t, 33 - t, 51 + t, D)
    # legs
    c.rect(3, 51, 5, 61, D); c.rect(34, 51, 36, 61, D)
    c.rect(2, 60, 6, 61, K); c.rect(33, 60, 37, 61, K)
    # outline only the outside silhouette (keep the window clear)
    win = [(x, y) for x in range(7, 33) for y in range(8, 45)]
    outline(c)
    for (x, y) in win:
        c.set(x, y, None)
    return c


def hopper_back():
    c = Canvas(40, 62)
    c.rect(7, 8, 32, 44, L)
    for y in range(10, 44, 6):
        c.rect(7, y, 32, y, M)          # inner ribs
    return c


# ---------- timer gauge (14x14): face + 5 needle frames + alert face ----------
def gauge_face(alert=False):
    c = Canvas(14, 14)
    c.mask(lambda x, y: math.hypot(x - 7, y - 7) <= 6.6, A if alert else K)
    c.mask(lambda x, y: math.hypot(x - 7, y - 7) <= 5.4, W)
    for deg in (-210, -165, -120, -75, -30):     # ticks: 0..100%
        a = math.radians(deg)
        c.set(round(6.5 + math.cos(a) * 4.4), round(6.5 + math.sin(a) * 4.4), D)
    c.rect(9, 9, 10, 10, A if alert else M)      # danger zone mark
    return c


def gauge_needle(i):
    c = Canvas(14, 14)
    a = math.radians(-210 + 45 * i)
    for t in range(0, 5):
        c.set(round(6.5 + math.cos(a) * t), round(6.5 + math.sin(a) * t), K)
    c.set(6, 6, K); c.set(7, 7, K); c.set(6, 7, K); c.set(7, 6, K)
    return c


# ---------- life icon: flat cap (16x10) ----------
def life(full):
    c = Canvas(16, 10)
    if full:
        c.rect(3, 1, 12, 1, D); c.rect(2, 2, 13, 5, D); c.rect(4, 2, 9, 2, M)
        c.rect(2, 5, 13, 5, K); c.rect(4, 6, 15, 7, K)
        outline(c)
    else:
        for (x0, y0, x1, y1) in ((3, 1, 12, 1), (2, 2, 2, 5), (13, 2, 13, 5), (2, 6, 15, 6)):
            c.rect(x0, y0, x1, y1, D)
    return c


if __name__ == "__main__":
    os.chdir(HERE)
    top, fill = belt_front()
    g = [gate(False), gate(True)]
    sheet(g).save("Hopper/gate_sheet.png")
    h = [hopper(False), hopper(True)]
    sheet(h).save("Hopper/hopper_sheet.png")
    hb = hopper_back(); hb.save("Hopper/hopper_back.png")
    gauge_face(False).save("Hopper/gauge_face.png")
    gauge_face(True).save("Hopper/gauge_face_alert.png")
    needles = [gauge_needle(i) for i in range(5)]
    sheet(needles).save("Hopper/gauge_needle_sheet.png")
    lf = [life(True), life(False)]
    sheet(lf).save("UI/hud_life_sheet.png")

    # ---------- preview scene ----------
    d = pickle.load(open("assets.pkl", "rb"))
    wk = pickle.load(open("worker_final.pkl", "rb"))
    wx = lambda x: round((x + 8) * 30)

    def scene(open_=False, push=False, alert=False, needle=2, lives=3, pile=3):
        sc = Canvas(480, 270); sc.blit(d["bg"], 0, 0); sc.blit(d["boss"][0], 236, 104)
        by = 190
        sc.blit(wk["work_0"], wx(1.1) - 32, by - 47)
        for x in range(0, 480, 30):
            sc.blit(d["belt"][0], x, by)
            sc.blit(top, x, by + 12)
            for yy in range(by + 16, 214, 30):
                sc.blit(fill, x, yy)
        sc.rect(0, 214, 479, 214, K)
        sc.blit(g[1 if push else 0], wx(-5.4) - 15, by - 44)
        sc.blit(d["parts"][("gear", "idle")], wx(-1.2) - 12, by - 22)
        sc.blit(d["parts"][("spring", "idle")], wx(2.4) - 12, by - 22)
        sc.blit(d["parts"][("screw", "done")], wx(-7.4) - 12, by - 22)
        sc.blit(d["mach"][0], wx(5.0) - 2, by - 66)
        hx, hy = wx(-6.7) - 20, by + 10
        names = ["gear", "screw", "spring", "gear", "screw"]
        sc.blit(hb, hx, hy)
        for n in range(pile):
            sc.blit(d["parts"][(names[n], "pile")], hx + 8 + (n % 2) * 2, hy + 23 - n * 7)
        sc.blit(h[1 if open_ else 0], hx, hy)
        if open_:
            sc.blit(d["parts"][("screw", "pile")], hx + 8, hy + 52)
        sc.blit(gauge_face(alert), hx + 36, hy + 2)
        sc.blit(needles[needle], hx + 36, hy + 2)
        for i in range(5):
            sc.blit(lf[0 if i < lives else 1], 8 + i * 18, 8)
        return sc

    pv = os.path.join(HERE, "preview")
    scene().image().resize((1920, 1080), Image.NEAREST).save(os.path.join(pv, "hopper_scene_1080p.png"))
    frames = [scene(needle=n) for n in range(4)] + [scene(needle=4, alert=True)] * 2 + \
             [scene(needle=4, alert=True, open_=True, lives=2, pile=2)] * 2 + [scene(needle=0, lives=2, pile=2)] * 2
    crop = (0, 130, 240, 270)
    gi = [f.image().crop(crop).resize((960, 560), Image.NEAREST).convert("P", palette=Image.ADAPTIVE) for f in frames]
    gi[0].save(os.path.join(pv, "hopper_anim.gif"), save_all=True, append_images=gi[1:], duration=500, loop=0)
    s = Canvas(220, 70, M)
    s.blit(g[0], 2, 2); s.blit(g[1], 34, 2); s.blit(h[0], 66, 2); s.blit(h[1], 108, 2)
    s.blit(gauge_face(), 152, 2); s.blit(gauge_face(True), 168, 2)
    for i in range(5):
        s.blit(gauge_face(), 152 + (i % 3) * 16, 20 + (i // 3) * 16); s.blit(needles[i], 152 + (i % 3) * 16, 20 + (i // 3) * 16)
    s.blit(lf[0], 200, 4); s.blit(lf[1], 200, 18)
    s.blit(top, 2, 48); s.blit(fill.image and fill, 34, 30)
    s.image().resize((s.w * 5, s.h * 5), Image.NEAREST).save(os.path.join(pv, "hopper_sheet_x5.png"))
    print("ok")
