"""Clock Out! funnel hopper (rim at belt top) + worker 'reach' frames."""
import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
from gen import Canvas, K, D, M, L, W, sheet
from worker2 import outline
import hopper as h1
import worker_final as wf
from PIL import Image

HERE = os.path.dirname(__file__)
HW, HH = 56, 64          # hopper canvas
TOP, BOT = 4, 54         # funnel body rows


def wall_x(y):
    """left wall x of the funnel at row y (right wall is mirrored)"""
    yy = min(max(y, TOP), BOT)
    return round(2 + (yy - TOP) * 11 / (BOT - TOP))


def in_window(x, y):
    return 7 <= y <= 52 and wall_x(y) + 3 <= x <= HW - 1 - wall_x(y) - 3


def funnel(open_):
    c = Canvas(HW, HH)
    for y in range(TOP, BOT + 1):                       # funnel body
        lx = wall_x(y)
        c.rect(lx, y, HW - 1 - lx, y, M)
        c.set(lx, y, L); c.set(lx + 1, y, L); c.set(HW - 1 - lx, y, D); c.set(HW - 2 - lx, y, D)
    c.rect(0, 0, HW - 1, 4, D); c.rect(0, 0, HW - 1, 0, L); c.rect(0, 1, HW - 1, 1, M); c.rect(0, 4, HW - 1, 4, K)  # rim
    for x in (3, HW - 4):
        c.set(x, 2, L)
    c.rect(13, 55, 42, 59, D); c.rect(13, 55, 42, 55, K); c.set(14, 57, L); c.set(41, 57, L)   # chute
    if not open_:
        c.rect(12, 60, 43, 61, D); c.rect(12, 62, 43, 62, K); c.rect(13, 60, 42, 60, M)       # lid shut
    else:
        for t in range(5):                                                                   # lid swung open
            c.rect(12 + t, 60 + t, 14 + t, 60 + t, D)
    # bracket to the belt frame (upper right)
    c.rect(HW - 6, 5, HW - 2, 7, D); c.rect(HW - 6, 5, HW - 2, 5, M)
    for t in range(4):
        c.set(HW - 3 - t, 8 + t, D); c.set(HW - 2 - t, 8 + t, D)
    outline(c)
    for y in range(HH):                                 # clear glass window
        for x in range(HW):
            if in_window(x, y):
                c.set(x, y, None)
    for y in range(7, 53):                               # window frame
        for x in range(HW):
            if not in_window(x, y) and any(in_window(x + a, y + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                c.set(x, y, K)
    for t in range(5):                                   # glare
        c.set(14 + t, 14 - t, W)
    c.set(36, 46, W); c.set(37, 45, W)
    return c


def funnel_back():
    c = Canvas(HW, HH)
    for y in range(HH):
        for x in range(HW):
            if in_window(x, y):
                c.set(x, y, M if y % 6 == 0 else L)
    return c


def slot(i):
    """top-left of the i-th part (0 = bottom) inside the hopper canvas; 24x24 part sprites"""
    return 16 + ((i % 3) - 1), 29 - i * 7


if __name__ == "__main__":
    os.chdir(HERE)
    fr = [funnel(False), funnel(True)]
    sheet(fr).save("Hopper/hopper_funnel_sheet.png")
    back = funnel_back(); back.save("Hopper/hopper_funnel_back.png")

    # worker: bend over the belt, reaching down into the hopper (alternating hands)
    reach = {
        "reach_0": wf.build([(wf.ST, -1, (+1, +1, 1, 4)), (wf.HG, +1, None)], face="effort", body_dy=2, head_dy=4),
        "reach_1": wf.build([(wf.HG, -1, None), (wf.ST, +1, (-1, +1, 1, 4))], face="effort", body_dy=2, head_dy=4),
    }
    sheet([reach["reach_0"], reach["reach_1"]]).save("Worker/worker_reach.png")

    # ---------- preview ----------
    d = pickle.load(open("assets.pkl", "rb"))
    wk = pickle.load(open("worker_final.pkl", "rb"))
    top, fill = h1.belt_front()
    gates = [h1.gate(False), h1.gate(True)]
    needles = [h1.gauge_needle(i) for i in range(5)]
    lives = [h1.life(True), h1.life(False)]
    wx = lambda x: round((x + 8) * 30)

    def scene(worker, pile=4, open_=False, needle=2, alert=False, nlife=4):
        sc = Canvas(480, 270); sc.blit(d["bg"], 0, 0); sc.blit(d["boss"][0], 236, 104)
        by = 190
        sc.blit(worker, wx(-6.7) - 32, by - 47)
        for x in range(0, 480, 30):
            sc.blit(d["belt"][0], x, by); sc.blit(top, x, by + 12)
            for yy in range(by + 16, 214, 30):
                sc.blit(fill, x, yy)
        sc.rect(0, 214, 479, 214, K)
        sc.blit(gates[0], wx(-5.4) - 15, by - 44)
        sc.blit(d["parts"][("gear", "idle")], wx(-1.2) - 12, by - 22)
        sc.blit(d["mach"][0], wx(5.0) - 2, by - 66)
        hx, hy = wx(-6.7) - HW // 2, by + 1
        sc.blit(back, hx, hy)
        names = ["gear", "screw", "spring", "gear", "screw"]
        for i in range(pile):
            px, py = slot(i)
            sc.blit(d["parts"][(names[i], "pile")], hx + px, hy + py)
        sc.blit(fr[1 if open_ else 0], hx, hy)
        if open_:
            sc.blit(d["parts"][("screw", "pile")], hx + 16, hy + 58)
        sc.blit(h1.gauge_face(alert), hx + HW - 2, hy + 14)
        sc.blit(needles[needle], hx + HW - 2, hy + 14)
        for i in range(5):
            sc.blit(lives[0 if i < nlife else 1], 8 + i * 18, 8)
        return sc

    pv = os.path.join(HERE, "preview")
    s0 = scene(reach["reach_0"])
    s0.image().resize((1920, 1080), Image.NEAREST).save(os.path.join(pv, "funnel_scene_1080p.png"))
    s0.image().crop((0, 120, 200, 270)).resize((800, 600), Image.NEAREST).save(os.path.join(pv, "funnel_crop.png"))
    seq = [scene(reach["reach_0"]), scene(reach["reach_1"]), scene(reach["reach_0"], pile=3), scene(reach["reach_1"], pile=3),
           scene(wk["idle_0"], pile=3, needle=4, alert=True), scene(wk["idle_0"], pile=2, needle=4, alert=True, open_=True, nlife=3),
           scene(wk["idle_1"], pile=2, needle=0, nlife=3)]
    g = [f.image().crop((0, 120, 200, 270)).resize((800, 600), Image.NEAREST).convert("P", palette=Image.ADAPTIVE) for f in seq]
    g[0].save(os.path.join(pv, "funnel_anim.gif"), save_all=True, append_images=g[1:], duration=[200, 200, 200, 200, 600, 600, 600], loop=0)
    print("ok")
