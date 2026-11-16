"""Clock Out! payslip v2 (1930s pay envelope + docket). No text baked into sprites.
Outputs (base px, PPU-independent UI sprites):
  payslip_envelope.png      150x120  open envelope (back side, flap up) - decoration behind the docket
  payslip_paper_9slice.png  28x28    docket paper, border 6, ledger ruling every 16px in centre (Image Type = Tiled)
  payslip_rule_9slice.png   24x3     ornamental double rule, L/R border 6 (Image Type = Sliced)
  stamp_ring.png            40x40    unchanged (white, tinted in code)
  payslip_mockup_1080p.png  layout preview (Noto font stands in for the game font)
"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from gen import Canvas, K, D, M, L, W
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(HERE, "out", "payslip")
FONT_DIR = os.environ.get("GALMURI_DIR", HERE)   # Galmuri11.ttf / Galmuri11-Bold.ttf (OFL), mockup only
os.makedirs(OUT, exist_ok=True)


def envelope():
    w, h, flap = 150, 120, 36          # body occupies y=flap..h-1
    c = Canvas(w, h)
    top, bot = flap, h - 1
    # opened flap (inside of flap, darker), triangle pointing up
    for y in range(0, flap + 1):
        half = int((y / flap) * (w / 2 - 2)) + 1
        for x in range(w // 2 - half, w // 2 + half):
            c.set(x, y, D)
    for y in range(0, flap + 1):        # flap outline
        half = int((y / flap) * (w / 2 - 2)) + 1
        c.set(w // 2 - half, y, K); c.set(w // 2 + half - 1, y, K)
    for y in range(6, flap - 2):        # gum strip near the flap edge
        half = int((y / flap) * (w / 2 - 2)) - 3
        if half > 2 and y % 2 == 0:
            c.set(w // 2 - half, y, M); c.set(w // 2 + half - 1, y, M)
    # body
    c.rect(0, top, w - 1, bot, M)
    c.rect(1, top + 1, w - 2, top + 3, K)   # dark mouth of the envelope (inside)
    # seams of the back: side flaps meet the bottom flap
    cx, cy = w // 2, top + 50
    for x in range(1, w - 1):
        # left seam from top-left corner to centre, right seam symmetric
        if x <= cx:
            y = top + 4 + int((cy - top - 4) * x / cx)
        else:
            y = top + 4 + int((cy - top - 4) * (w - 1 - x) / (w - 1 - cx))
        c.set(x, y, D)
        # bottom flap edge shadow below the seam
        if (x % 2) == 0 and y + 1 < bot:
            c.set(x, y + 1, D if x % 4 == 0 else M)
    for y in range(top + 4, bot):       # lower flap slightly lighter tone dots (kraft fibres)
        for x in range(2, w - 2):
            if (x * 7 + y * 11) % 131 == 0:
                c.set(x, y, L)
            elif (x * 5 + y * 3) % 149 == 0:
                c.set(x, y, D)
    # outline
    c.rect(0, top, w - 1, top, K); c.rect(0, bot, w - 1, bot, K)
    c.rect(0, top, 0, bot, K); c.rect(w - 1, top, w - 1, bot, K)
    # worn corners
    for (x, y) in ((0, bot), (w - 1, bot)):
        c.set(x, y, None)
    return c


def paper():
    """28x28, border 6, centre 16x16. Outer K line, inner D rule (double-rule look), corner brackets,
    left perforation (tear-off stub). Centre tile has a dotted ledger line on its last row, so with
    Image Type = Tiled every 16px row (64 canvas units at 1080p) ends with a dotted line."""
    n = 28; e = n - 1
    c = Canvas(n, n, L)
    c.rect(0, 0, e, 0, K); c.rect(0, e, e, e, K); c.rect(0, 0, 0, e, K); c.rect(e, 0, e, e, K)
    c.rect(3, 3, e - 3, 3, D); c.rect(3, e - 3, e - 3, e - 3, D); c.rect(3, 3, 3, e - 3, D); c.rect(e - 3, 3, e - 3, e - 3, D)
    for (x, y, dx, dy) in ((2, 2, 1, 1), (e - 2, 2, -1, 1), (2, e - 2, 1, -1), (e - 2, e - 2, -1, -1)):
        c.set(x, y, K); c.set(x + dx, y, K); c.set(x, y + dy, K)        # corner brackets
    for y in range(1, e, 2):
        c.set(1, y, M)                                                   # perforation on the left
    for x in range(6, 22, 2):
        c.set(x, 21, M)                                                  # ledger ruling (centre tile last row)
    c.set(4, 21, M); c.set(e - 4, 21, M)                                 # ruling meets the inner frame
    c.set(10, 10, W); c.set(16, 14, W)                                   # paper speckle
    return c


def rule():
    """24x3 ornamental double rule (K over D) with a small diamond at each end; L/R border 6.
    Placed so its bottom (D) line covers the dotted ledger line of the row above."""
    c = Canvas(24, 3)
    for x in range(4, 20):
        c.set(x, 0, K); c.set(x, 2, D)
    for (ox, s) in ((0, 1), (23, -1)):
        c.set(ox, 1, K)
        c.set(ox + s, 0, K); c.set(ox + s, 1, D); c.set(ox + s, 2, K)
        c.set(ox + 2 * s, 1, K)
    return c


def stamp_ring():
    c = Canvas(40, 40)
    cx = cy = 19.5
    for y in range(40):
        for x in range(40):
            r = math.hypot(x - cx, y - cy)
            rough = ((x * 7 + y * 13) % 5 == 0)
            if 16.2 <= r <= 19.2 and not (rough and r > 18.6):
                c.set(x, y, W)
            elif 12.6 <= r <= 13.6 and not ((x * 5 + y * 3) % 7 == 0):
                c.set(x, y, W)
    return c


env, pap, rul, stp = envelope(), paper(), rule(), stamp_ring()
env.image().save(f"{OUT}/payslip_envelope.png")
pap.image().save(f"{OUT}/payslip_paper_9slice.png")
rul.image().save(f"{OUT}/payslip_rule_9slice.png")
stp.image().save(f"{OUT}/stamp_ring.png")


# ---------------- base-resolution composition (480x270), text in Galmuri11 at base px, then x4 ----------------
def tiled9(src, w, h, b):
    """Unity Image Type=Tiled: borders tile along edges, centre tiles (not stretched)."""
    sw, sh = src.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    cen = src.crop((b, b, sw - b, sh - b))
    for y in range(b, h - b, cen.height):
        for x in range(b, w - b, cen.width):
            out.paste(cen, (x, y))
    t, bo = src.crop((b, 0, sw - b, b)), src.crop((b, sh - b, sw - b, sh))
    le, ri = src.crop((0, b, b, sh - b)), src.crop((sw - b, b, sw, sh - b))
    for x in range(b, w - b, t.width):
        out.paste(t, (x, 0)); out.paste(bo, (x, h - b))
    for y in range(b, h - b, le.height):
        out.paste(le, (0, y)); out.paste(ri, (w - b, y))
    out.paste(src.crop((0, 0, b, b)), (0, 0)); out.paste(src.crop((sw - b, 0, sw, b)), (w - b, 0))
    out.paste(src.crop((0, sh - b, b, sh)), (0, h - b)); out.paste(src.crop((sw - b, sh - b, sw, sh)), (w - b, h - b))
    return out


def sliced_h(src, w, b):
    sw, sh = src.size
    out = Image.new("RGBA", (w, sh), (0, 0, 0, 0))
    mid = src.crop((b, 0, sw - b, sh))
    for x in range(b, w - b, mid.width):
        out.paste(mid, (x, 0))
    out.paste(src.crop((0, 0, b, sh)), (0, 0)); out.paste(src.crop((sw - b, 0, sw, sh)), (w - b, 0))
    return out


PAL = {"K": (26, 26, 26), "D": (74, 74, 74), "M": (138, 138, 138), "L": (200, 200, 200), "W": (240, 240, 240), "A": (232, 163, 61)}
bg = Image.open("" + os.path.dirname(os.path.abspath(__file__)) + "/out/Background/bg_factory.png").convert("RGB")
bg = Image.blend(bg, Image.new("RGB", bg.size, (0, 0, 0)), 0.6).convert("RGBA")

ROW = 16                     # ledger pitch: 16 base px = 64 canvas units at 1080p
DW, DH = 260, 6 + 13 * ROW + 6
DX, DY = 160, 6
EX, EY = 46, 70              # envelope behind, lower-left, flap visible
bg.alpha_composite(env.image(), (EX, EY))
bg.alpha_composite(Image.new("RGBA", (DW, DH), (0, 0, 0, 110)), (DX + 3, DY + 3))
bg.alpha_composite(tiled9(pap.image(), DW, DH, 6), (DX, DY))
rowy = lambda i: DY + 6 + ROW * i
r1 = sliced_h(rul.image(), DW - 24, 6)
bg.alpha_composite(r1, (DX + 12, rowy(3) - 3))     # rule under the title
bg.alpha_composite(r1, (DX + 12, rowy(8) - 3))     # rule above net pay
CENT_X = DX + DW - 40                               # dollar | cent column rule (plain 1px Image)
for y in range(rowy(3), rowy(8) - 3):
    bg.putpixel((CENT_X, y), PAL["D"] + (255,))

d = ImageDraw.Draw(bg)
d.fontmode = "1"
G = ImageFont.truetype(os.path.join(FONT_DIR, "Galmuri11.ttf"), 12)
GB = ImageFont.truetype(os.path.join(FONT_DIR, "Galmuri11-Bold.ttf"), 12)
GB2 = ImageFont.truetype(os.path.join(FONT_DIR, "Galmuri11-Bold.ttf"), 24)
L0, R0 = DX + 14, DX + DW - 14
DOL_R, CEN_L = CENT_X - 3, CENT_X + 4
ty = lambda i: rowy(i)
def T(x, i, s, f=G, c="K", anchor="la", dy=0):
    d.text((x, ty(i) + dy), s, font=f, fill=PAL[c] + (255,), anchor=anchor)

T(L0, 0, "벨트 공업사", c="D")
T(R0, 0, "No.1936  11/20 마감", c="D", anchor="ra")
T((L0 + R0) // 2, 1, "주급 명세서", f=GB2, anchor="ma", dy=4)
T(L0, 3, "내역", c="M"); T(DOL_R, 3, "달러", c="M", anchor="ra"); T(CEN_L, 3, "센트", c="M")
rows = [("기본급  5일 × $4.00", "$20", "00", "K"), ("성과급  98,250점", "$9", "83", "K"),
        ("공제01  실수 14회", "-$1", "40", "D"), ("공제02  폐기 3개", "-$0", "75", "D")]
for k, (lab, dol, cen, col) in enumerate(rows):
    T(L0, 4 + k, lab, c=col); T(DOL_R, 4 + k, dol, c=col, anchor="ra"); T(CEN_L, 4 + k, cen, c=col)
T(L0, 8, "실수령액", f=GB2, dy=4)
T(R0, 8, "$27.68", f=GB2, anchor="ra", dy=4)
T(L0, 10, "월 21,300  화 19,850  수 18,900", c="D")
T(L0, 11, "목 20,200  금 18,000", c="D")
T(L0, 12, "주간 98,250  최고 104,500", c="D")
# stamp (accent) lower-right, over rows 11-13
st = stp.image()
sx, sy = DX + DW - 54, rowy(10) + 6
tint = Image.new("RGBA", st.size, PAL["A"] + (255,)); tint.putalpha(st.split()[3])
bg.alpha_composite(tint, (sx, sy))
d.text((sx + 20, sy + 19), "지급", font=GB, fill=PAL["A"] + (255,), anchor="mm")
# buttons (existing ui_button style approximated)
for k, lbl in enumerate(("새 주 시작", "TITLE", "QUIT")):
    bx, by = 290 - 115 + k * 80, DY + DH + 8
    d.rectangle((bx, by, bx + 70, by + 18), fill=PAL["K"] + (255,), outline=PAL["W"] + (255,))
    d.text((bx + 35, by + 9), lbl, font=G, fill=PAL["W"] + (255,), anchor="mm")
bg.convert("RGB").resize((1920, 1080), Image.NEAREST).save(f"{OUT}/payslip_mockup_1080p.png")

# asset sheet preview x8
sheet = Image.new("RGBA", (176 + 24 + 24 + 40 + 50, 144), (90, 110, 130, 255))
x = 0
for im in (env.image(), pap.image(), rul.image(), stp.image()):
    sheet.alpha_composite(im, (x, 0)); x += im.width + 10
sheet.resize((sheet.width * 4, sheet.height * 4), Image.NEAREST).save(f"{OUT}/_assets_x4.png")
print("ok")
