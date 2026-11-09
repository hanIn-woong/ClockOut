"""컨셉 이미지(hopper_scene_1080p.png)에서 호퍼·게이트·벨트 앞판·목숨 아이콘을 잘라 낸다.
컨셉은 480x270을 정확히 4배 확대한 도트 그림이라, 4칸마다 한 픽셀씩 읽으면 원본 도트가 된다.
실행: python gen_concept_assets.py <컨셉 png 경로>"""
import os
import sys
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from concept_common import ROOT, load_concept, panel_tile, expected_bg, extract

OUT = os.path.join(ROOT, "Assets", "Art", "Pixel")
C = {"K": (0x1A,) * 3, "D": (0x4A,) * 3, "M": (0x8A,) * 3, "L": (0xC8,) * 3, "W": (0xF0,) * 3}


def px(im, x, y, c):
    im.putpixel((x, y), C[c] + (255,))


def save(im, rel):
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    im.save(p)


def sheet(frames):
    s = Image.new("RGBA", (sum(f.width for f in frames), frames[0].height), (0, 0, 0, 0))
    x = 0
    for f in frames:
        s.paste(f, (x, 0))
        x += f.width
    return s


sm = load_concept(sys.argv[1])
tile = panel_tile(sm)
exp = expected_bg(sm, tile)

# --- 벨트 앞판: 202~236행 (35줄), 480 폭
front_panel = tile.crop((0, 12, 480, 47))
save(front_panel, "Belt/belt_front.png")

# --- 호퍼: x 20..57, y 200..261 (38x62). 위쪽 판(200~203행)과 오른쪽 가장자리(203~213행)는 다이얼에 가려져 있어 다시 채운다.
H = extract(sm, exp, (20, 200, 57, 261))
W_, H_ = H.size
for y in range(0, 4):                       # 윗판: 200 L / 201 M / 202~203 D
    for x in range(1, 37):
        px(H, x, y, "L" if y == 0 else "M" if y == 1 else "D")
for y in range(3, 14):                      # 오른쪽 가장자리는 215행(로컬 15)의 모양을 복사
    for x in range(32, 38):
        H.putpixel((x, y), H.getpixel((x, 15)))
# 창 안쪽을 비운다: 208~244행, 로컬 x 6..31. 밝은 회색 바탕에 6행마다 중간 회색 줄
for y in range(8, 45):
    for x in range(6, 32):
        px(H, x, y, "M" if (y + 200 - 210) % 6 == 0 else "L")
save(H, "Hopper/hopper_back.png")

# --- 뚜껑 (앞면) 2프레임: 246~250행 (로컬 46~50). 닫힘 = 원래 모양, 열림 = 가운데가 어두운 틈
def lid(open_):
    f = H.crop((0, 46, W_, 51)).copy()
    if open_:
        for y in range(0, 4):
            for x in range(6, 31):
                px(f, x, y, "K")
        for y in range(0, 4):
            for x in range(6, 9):
                px(f, x, y, "D")  # 매달린 뚜껑
    return f


save(sheet([lid(False), lid(True)]), "Hopper/hopper_front_sheet.png")

# --- 검사 게이트: x 63..92, y 146..189. 두 번째 프레임은 안쪽 슬라이드 판을 아래로 내린 모양
G = extract(sm, exp, (60, 144, 95, 189))
bbox = G.getbbox()
G = G.crop(bbox)
gx0, gy0 = bbox[0] + 60, bbox[1] + 144
G2 = G.copy()
# 슬라이드 판(원래 154~158행)을 지우고 20줄 아래에 다시 그린다
slab = [(x, y) for y in range(154 - gy0, 159 - gy0) for x in range(10 - 0, G.width - 6)]
region = G.crop((9, 154 - gy0, G.width - 6, 159 - gy0))
for y in range(154 - gy0, 159 - gy0):
    for x in range(9, G.width - 6):
        G2.putpixel((x, y), (0, 0, 0, 0))
G2.paste(region, (9, 154 - gy0 + 20), region)
save(sheet([G, G2]), "Hopper/gate_sheet.png")

# --- 목숨 아이콘: 컨셉 왼쪽 위 (x 9..23, y 8..16). 채움 = 컨셉 그대로, 빈칸 = 테두리(D)만
icon_box = (9, 8, 24, 16)
full = extract(sm, exp, icon_box)
full = full.crop(full.getbbox())
# 빈칸은 컨셉의 빈 테두리 (x 64..75, y 9..13)에서 테두리색(D) 픽셀만 가져온다
empty = Image.new("RGBA", (12, 5), (0, 0, 0, 0))
for y in range(5):
    for x in range(12):
        p = sm.getpixel((64 + x, 9 + y))
        if p[0] == 0x4A:
            empty.putpixel((x, y), p)
for name, im in (("life_cap_full", full), ("life_cap_empty", empty)):
    canvas = Image.new("RGBA", (16, 10), (0, 0, 0, 0))
    canvas.paste(im, ((16 - im.width) // 2, (10 - im.height) // 2), im)
    save(canvas, f"UI/{name}.png")

print("hopper", H.size, "gate", G.size, "gate pos", gx0, gy0, "full icon", full.size)
