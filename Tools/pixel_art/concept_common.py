"""컨셉 이미지(hopper_scene_1080p.png, 4배 확대)에서 도트 그림을 잘라 내는 도우미 (2026-11-10 컨셉에 맞춘 위치 수정용)."""
import os
from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..", "..")
BG = Image.open(os.path.join(ROOT, "Assets/Art/Pixel/Background/bg_factory.png")).convert("RGBA")


def load_concept(path):
    im = Image.open(path).convert("RGBA")
    sm = Image.new("RGBA", (480, 270))
    for y in range(270):
        for x in range(480):
            sm.putpixel((x, y), im.getpixel((x * 4 + 1, y * 4 + 1)))
    return sm


def panel_tile(sm):
    """벨트 몸통(190~201행)과 앞판(202~236행)을 30픽셀 주기로 이어 붙인 480×47 그림 (x=74..103을 한 주기로 사용)."""
    out = Image.new("RGBA", (480, 47), (0, 0, 0, 0))
    for y in range(47):
        for x in range(480):
            out.putpixel((x, y), sm.getpixel((74 + (x - 14) % 30, 190 + y)))
    return out


def expected_bg(sm, tile):
    """사람·장치가 없을 때의 배경 (배경 그림 + 벨트·앞판)."""
    e = BG.copy()
    e.paste(tile, (0, 190))
    return e


def extract(sm, exp, box):
    """box = (x0, y0, x1, y1) 포함 범위. 가장자리에서 배경과 같은 픽셀을 따라 번지며 투명 처리한다."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0 + 1, y1 - y0 + 1
    out = sm.crop((x0, y0, x1 + 1, y1 + 1)).copy()
    seen = set()
    stack = [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    while stack:
        x, y = stack.pop()
        if (x, y) in seen or not (0 <= x < w and 0 <= y < h):
            continue
        if sm.getpixel((x0 + x, y0 + y)) != exp.getpixel((x0 + x, y0 + y)):
            continue
        seen.add((x, y))
        out.putpixel((x, y), (0, 0, 0, 0))
        stack += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    return out
