"""Clock Out! PRD 2.7: waiting rack (stack above the belt) + scrap hopper + gate lift frame."""
import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
from gen import Canvas, K, D, M, L, W, sheet
from worker2 import outline
import hopper as h1
import hopper2 as h2
from PIL import Image

HERE = os.path.dirname(__file__)
RW, RH = 30, 66
STEP = 9                      # px between stacked parts on the rack
WORKER_X = -6.75


def rack(open_):
    """rails + top cap + bottom flap. Parts sit on the flap (flap top = row 62 = belt top)."""
    c = Canvas(RW, RH)
    for x0 in (1, 27):
        c.rect(x0, 2, x0 + 1, 61, D); c.rect(x0, 2, x0, 61, M)
    c.rect(0, 0, RW - 1, 2, D); c.rect(0, 0, RW - 1, 0, M); c.rect(0, 2, RW - 1, 2, K)
    for y in (16, 34, 52):                                 # rail brackets
        c.set(1, y, L); c.set(28, y, L)
    if not open_:
        c.rect(0, 62, RW - 1, 64, D); c.rect(0, 62, RW - 1, 62, M); c.rect(0, 64, RW - 1, 64, K)
        c.set(2, 63, L)
    else:                                                  # flap hinged on the left, hanging down
        c.rect(0, 62, 3, 64, D)
        for t in range(10):
            c.rect(2 + t // 4, 62 + t, 4 + t // 4, 62 + t, D) if 62 + t < RH else None
    outline(c)
    return c


def gate_lift():
    """gate with the paddle swung up and to the left (lifting a rejected part onto the rack)"""
    c = Canvas(30, 44)
    for x0 in (1, 25):
        c.rect(x0, 6, x0 + 3, 43, D); c.rect(x0, 6, x0, 43, M); c.rect(x0 - 1, 41, x0 + 4, 43, K)
    c.rect(0, 2, 29, 7, D); c.rect(0, 2, 29, 2, M); c.rect(0, 7, 29, 7, K)
    c.rect(12, 0, 17, 1, K); c.rect(13, 0, 16, 0, L)
    c.rect(14, 8, 15, 11, K)
    for t in range(12):                                    # paddle angled up-left
        c.rect(13 - t, 12 - t // 2, 15 - t, 14 - t // 2, M)
    for (x, y) in ((4, 14), (6, 16), (8, 18)):
        c.set(x, y, W)
    outline(c)
    return c


def slot(i):
    """top-left of part i (0 = bottom) inside the rack canvas"""
    return 3, 62 - 24 - i * STEP + 1


if __name__ == "__main__":
    os.chdir(HERE)
    rk = [rack(False), rack(True)]
    sheet(rk).save("Hopper/rack_sheet.png")
    gates = [h1.gate(False), gate_lift()]
    sheet(gates).save("Hopper/gate_sheet.png")
    hfront = [h2.funnel(False), h2.funnel(True)]
    hback = h2.funnel_back()

    d = pickle.load(open("assets.pkl", "rb"))
    wk = pickle.load(open("worker_final.pkl", "rb"))
    top, fill = h1.belt_front()
    needles = [h1.gauge_needle(i) for i in range(5)]
    lives = [h1.life(True), h1.life(False)]
    wx = lambda x: round((x + 8) * 30)
    by = 190
    names = ["gear", "screw", "spring", "gear", "screw", "spring"]

    def scene(worker, n=3, scrap=1, open_=False, needle=2, alert=False, lift=False, carry=None, done_x=-7.6):
        sc = Canvas(480, 270); sc.blit(d["bg"], 0, 0); sc.blit(d["boss"][0], 236, 104)
        sc.blit(worker, wx(WORKER_X) - 32, by - 47)
        for x in range(0, 480, 30):
            sc.blit(d["belt"][0], x, by); sc.blit(top, x, by + 12)
            for yy in range(by + 16, 214, 30):
                sc.blit(fill, x, yy)
        sc.rect(0, 214, 479, 214, K)
        sc.blit(d["parts"][("screw", "done")], wx(done_x) - 12, by - 22)        # finished part passing behind
        sc.blit(gates[1 if lift else 0], wx(-5.4) - 15, by - 44)
        sc.blit(d["parts"][("gear", "idle")], wx(-2.0) - 12, by - 22)
        sc.blit(d["mach"][0], wx(5.0) - 2, by - 66)
        # scrap hopper under the rack
        hx, hy = wx(-7.3) - h2.HW // 2, by + 1
        sc.blit(hback, hx, hy)
        for i in range(scrap):
            px, py = h2.slot(i)
            sc.blit(d["parts"][(names[i], "pile")], hx + px, hy + py + 7)
        sc.blit(hfront[1 if open_ else 0], hx, hy)
        sc.blit(h1.gauge_face(alert), hx + h2.HW - 2, hy + 14)
        sc.blit(needles[needle], hx + h2.HW - 2, hy + 14)
        # rack on top of the hopper: bottom flap at belt top
        rx, ry = wx(-7.3) - RW // 2, by - 62
        for i in range(n):
            px, py = slot(i)
            key = (names[i + 1], "idle") if i == 0 else (names[i + 1], "idle")
            sc.blit(d["parts"][key], rx + px, ry + py)
        if carry is not None:
            sc.blit(d["parts"][("spring", "idle")], *carry)
        sc.blit(rk[1 if open_ else 0], rx, ry)
        for i in range(5):
            sc.blit(lives[0 if i < 5 - scrap else 1], 8 + i * 18, 8)
        return sc

    pv = os.path.join(HERE, "preview")
    s = scene(wk["work_0"])
    s.image().resize((1920, 1080), Image.NEAREST).save(os.path.join(pv, "rack_scene_1080p.png"))
    crop = (0, 100, 200, 270)
    s.image().crop(crop).resize((800, 680), Image.NEAREST).save(os.path.join(pv, "rack_crop.png"))
    seq = [scene(wk["work_0"], n=3), scene(wk["work_1"], n=3),
           scene(wk["idle_0"], n=2, lift=True, carry=(wx(-6.6) - 12, by - 70)),
           scene(wk["idle_0"], n=3, needle=4, alert=True, done_x=-7.9),
           scene(wk["idle_0"], n=2, scrap=2, open_=True, needle=4, alert=True, done_x=-8.3),
           scene(wk["idle_1"], n=2, scrap=2, needle=0, done_x=-8.9)]
    g = [f.image().crop(crop).resize((800, 680), Image.NEAREST).convert("P", palette=Image.ADAPTIVE) for f in seq]
    g[0].save(os.path.join(pv, "rack_anim.gif"), save_all=True, append_images=g[1:], duration=[220, 220, 500, 600, 600, 600], loop=0)
    print("ok")
