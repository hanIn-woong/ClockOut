import os, pickle, sys
sys.path.insert(0, os.path.dirname(__file__))
from gen import Canvas, K, D, M, L, W
from PIL import Image

d = pickle.load(open(os.path.join(os.path.dirname(__file__), "assets.pkl"), "rb"))
OUT = os.path.join(os.path.dirname(__file__), "preview")
os.makedirs(OUT, exist_ok=True)

FONT = {"A": ["010", "101", "111", "101", "101"], "S": ["011", "100", "010", "001", "110"],
        "D": ["110", "101", "101", "101", "110"]}

def text(c, s, x, y, col):
    for ch in s:
        for j, row in enumerate(FONT[ch]):
            for i, b in enumerate(row):
                if b == "1":
                    c.set(x + i, y + j, col)
        x += 4

def outline_accent(c, spr, ox, oy):
    for y in range(-1, spr.h + 1):
        for x in range(-1, spr.w + 1):
            if spr.get(x, y) is None and any(spr.get(x + dx, y + dy) is not None for dx, dy in ((1,0),(-1,0),(0,1),(0,-1))):
                c.set(ox + x, oy + y, "A")

def wx(x):  # world x -> pixel
    return round((x + 8) * 30)

scene = Canvas(480, 270)
scene.blit(d["bg"], 0, 0)
# boss screen on the wall
scene.blit(d["boss"][1], 236, 104)
# worker placeholder (zone 2, x=+1.1) — silhouette box only
px = wx(1.1)
scene.rect(px - 11, 150, px + 10, 200, D)
scene.rect(px - 10, 151, px + 9, 199, M)
text(scene, "S", px - 1, 165, D)  # placeholder mark
# fly near the worker head
scene.blit(d["fly"][0], px + 12, 146)
# belt from x=-5.4 to the machine
by = 190
x = wx(-5.4)
i = 0
while x < wx(6.0):
    scene.blit(d["belt"][0], x, by)
    x += 30
# belt legs
for lx in range(wx(-5.4) + 10, wx(6.0), 60):
    scene.rect(lx, by + 12, lx + 2, 213, K)
# parts on the belt (bottom of 24px sprite ~ belt top)
parts = [("screw", -4.3, "A"), ("gear", -1.2, "SA"), ("spring", 1.6, "DDS"), ("gear", 3.9, "AD")]
for name, x, keys in parts:
    spr = d["parts"][(name, "idle")]
    ox, oy = wx(x) - 12, by - 22
    scene.blit(spr, ox, oy)
    if name == "spring":
        outline_accent(scene, spr, ox, oy)
    tx = wx(x) - (len(keys) * 4 - 1) // 2
    scene.rect(tx - 2, oy - 9, tx + len(keys) * 4, oy - 1, K)
    for j, ch in enumerate(keys):
        text(scene, ch, tx + j * 4, oy - 7, "A" if (name == "spring" and j == 0) else W)
# a finished part leaving
scene.blit(d["parts"][("screw", "done")], wx(-6.6) - 12, by - 22)
# pile at x=-6.7 (left of belt, on floor)
pile = [("gear", 0), ("screw", 1), ("spring", -1)]
for n, (name, off) in enumerate(pile):
    scene.blit(d["parts"][(name, "pile")], wx(-6.7) - 12 + off, 214 - 22 - n * 15)
# machine on the right
scene.blit(d["mach"][0], wx(5.0) - 2, by - 66)
# HUD slots (top-left)
ui = d["ui"]
for i, s in enumerate((ui[1], ui[1], ui[2], ui[0], ui[0])):
    scene.blit(s, 8 + i * 18, 8)

scene.image().resize((1920, 1080), Image.NEAREST).save(os.path.join(OUT, "scene_mockup_1080p.png"))

# asset sheet
sheet = Canvas(300, 170, M)
y = 6
for r, var in enumerate(("idle", "done", "pile")):
    for cidx, name in enumerate(("screw", "gear", "spring")):
        sheet.blit(d["parts"][(name, var)], 6 + cidx * 30, 6 + r * 30)
sheet.blit(d["mach"][0], 104, 6); sheet.blit(d["mach"][1], 168, 6)
for i, f in enumerate(d["boss"]):
    sheet.blit(f, 104 + i * 66, 102)
for i, f in enumerate(d["belt"]):
    sheet.blit(f, 6 + i * 32, 104)
for i, f in enumerate(d["fly"]):
    sheet.blit(f, 6 + i * 12, 124)
for i, s in enumerate(ui):
    sheet.blit(s, 6 + i * 20, 140)
sheet.blit(d["boss"][0], 234, 6)
sheet.image().resize((1200, 680), Image.NEAREST).save(os.path.join(OUT, "asset_sheet_x4.png"))
print("ok")
