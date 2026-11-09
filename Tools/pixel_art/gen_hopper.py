"""호퍼 구조 그림 생성 (PRD 2.6, 5.5): 호퍼 본체·앞면(뚜껑 2프레임), 타이머 게이지, 검사 게이트, 목숨 아이콘.
회색 5단계 + 강조색(게이지 마지막 프레임만)만 쓴다. 실행: python gen_hopper.py"""
import math, os
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "Pixel")
C = {"K": (0x1A,) * 3, "D": (0x4A,) * 3, "M": (0x8A,) * 3, "L": (0xC8,) * 3, "W": (0xF0,) * 3, "A": (0xE8, 0xA3, 0x3D)}


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= x < im.width and 0 <= y < im.height:
                im.putpixel((x, y), C[c] + (255,))


def line(im, x0, y0, x1, y1, c):
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    for i in range(n + 1):
        rect(im, round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n),
             round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), c)


def save(im, rel):
    path = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)


def sheet(frames):
    s = new(sum(f.width for f in frames), frames[0].height)
    x = 0
    for f in frames:
        s.paste(f, (x, 0))
        x += f.width
    return s


# --- 호퍼 본체 (뒷면 + 안쪽). 52x72: 다리 6px + 몸통 66px
back = new(52, 72)
rect(back, 4, 66, 9, 71, "K"); rect(back, 5, 66, 8, 70, "D")
rect(back, 42, 66, 47, 71, "K"); rect(back, 43, 66, 46, 70, "D")
rect(back, 0, 0, 51, 65, "K")
rect(back, 2, 6, 49, 63, "M")       # 안쪽 (부품이 보이는 곳)
rect(back, 2, 6, 49, 8, "D")        # 안쪽 윗그늘
rect(back, 2, 2, 49, 4, "L")        # 윗테두리
rect(back, 1, 5, 1, 63, "D"); rect(back, 50, 5, 50, 63, "D")
save(back, "Hopper/hopper_back.png")

# --- 호퍼 앞면 2프레임 (뚜껑 닫힘 / 열림). 52x28, 몸통 아래쪽을 덮는다
def front(open_):
    f = new(52, 28)
    rect(f, 0, 0, 51, 27, "K")
    rect(f, 2, 2, 49, 23, "D")
    rect(f, 2, 2, 49, 2, "M")
    for x, y in ((4, 4), (47, 4), (4, 20), (47, 20)):
        rect(f, x, y, x, y, "L")      # 리벳
    rect(f, 16, 4, 35, 21, "K")       # 게이지가 들어갈 홈
    rect(f, 17, 5, 34, 20, "M")
    if open_:
        rect(f, 2, 24, 49, 27, "K")   # 뚜껑이 열려 어두운 틈
        rect(f, 2, 24, 5, 27, "D")    # 매달린 뚜껑
    else:
        rect(f, 2, 24, 49, 26, "D")
        rect(f, 2, 24, 49, 24, "L")
    return f


save(sheet([front(False), front(True)]), "Hopper/hopper_front_sheet.png")

# --- 타이머 게이지 6프레임 16x16: 바늘 5단계 + 마지막 2초 깜빡임용 강조색 프레임
def dial(i, accent=False):
    f = new(16, 16)
    cx = cy = 7.5
    for y in range(16):
        for x in range(16):
            d = math.hypot(x - cx, y - cy)
            if d <= 7.6:
                f.putpixel((x, y), C["K" if d > 6.2 else "L"] + (255,))
    for k in range(5):  # 눈금
        a = math.radians(225 - 67.5 * k)
        x, y = round(cx + 5.2 * math.cos(a)), round(cy - 5.2 * math.sin(a))
        rect(f, x, y, x, y, "M")
    a = math.radians(225 - 67.5 * i)
    line(f, 7, 7, round(7.5 + 5 * math.cos(a)), round(7.5 - 5 * math.sin(a)), "A" if accent else "K")
    rect(f, 7, 7, 8, 8, "K")
    return f


save(sheet([dial(0), dial(1), dial(2), dial(3), dial(4), dial(4, True)]), "Hopper/hopper_dial_sheet.png")

# --- 검사 게이트 2프레임 14x44 (대기: 팔 올림 / 밀기: 팔이 왼쪽으로 뻗음)
def gate(push):
    f = new(14, 44)
    rect(f, 8, 0, 13, 43, "K"); rect(f, 9, 1, 12, 42, "D"); rect(f, 9, 1, 9, 42, "M")
    rect(f, 8, 40, 13, 43, "K"); rect(f, 9, 41, 12, 42, "M")
    if push:
        rect(f, 0, 19, 8, 26, "K"); rect(f, 1, 20, 7, 25, "L"); rect(f, 1, 20, 7, 20, "W")
    else:
        rect(f, 5, 2, 8, 16, "K"); rect(f, 6, 3, 7, 15, "L")
    rect(f, 10, 5, 11, 6, "L")  # 점검 램프
    return f


save(sheet([gate(False), gate(True)]), "Hopper/gate_sheet.png")

# --- 목숨 아이콘 (플랫캡) 16x16: 채움 / 빈칸
def cap(full):
    mask = set()
    for y in range(5, 11):
        for x in range(2, 14):
            if ((x - 7.5) / 6.2) ** 2 + ((y - 10.5) / 5.5) ** 2 <= 1:
                mask.add((x, y))
    for y in range(10, 13):
        for x in range(7, 16):
            mask.add((x, y))
    f = new(16, 16)
    for (x, y) in mask:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                if (x + dx, y + dy) not in mask:
                    rect(f, x + dx, y + dy, x + dx, y + dy, "K")
    for (x, y) in mask:
        rect(f, x, y, x, y, "L" if full else "D")
    if full:
        for x in range(2, 14):
            if (x, 9) in mask:
                rect(f, x, 9, x, 9, "M")
        rect(f, 5, 6, 7, 6, "W")
    return f


save(cap(True), "UI/life_cap_full.png")
save(cap(False), "UI/life_cap_empty.png")
print("ok")
