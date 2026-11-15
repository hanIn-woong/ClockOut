"""Clock Out! 바깥 화면·HUD용 UI 도트 그림 (2026-11-16, 9-slice 용).
기존 자막 카드 테두리(card_border_9slice, gen.py make_ui)와 같은 팔레트를 쓴다.
- ui_button / ui_button_hover / ui_button_pressed : 12x12, 테두리 3px (버튼 보통 / 마우스 올림 / 누름)
- ui_plate : 8x8, 테두리 2px (HUD 글자 뒤 어두운 판)
강조색(#E8A33D)은 "지금 여기를 봐" 용도라 마우스를 올린 버튼의 테두리에만 쓴다 (PRD 5.1).
실행: python gen_ui.py  (Assets/Art/Pixel/UI 에 바로 저장)"""
import os
from PIL import Image

K = (0x1A, 0x1A, 0x1A, 255)
D = (0x4A, 0x4A, 0x4A, 255)
M = (0x8A, 0x8A, 0x8A, 255)
L = (0xC8, 0xC8, 0xC8, 255)
A = (0xE8, 0xA3, 0x3D, 255)  # 강조색

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "Pixel", "UI")


def button(outline, fill, top, bottom):
    """1px 외곽선, 안쪽 위 1줄은 밝게(top), 아래 1줄은 어둡게(bottom) 해서 살짝 볼록한 버튼."""
    im = Image.new("RGBA", (12, 12), outline)
    for y in range(1, 11):
        for x in range(1, 11):
            im.putpixel((x, y), fill)
    for x in range(1, 11):
        im.putpixel((x, 1), top)
        im.putpixel((x, 10), bottom)
    return im


def plate():
    """어두운 판: 1px 어두운 회색 테두리 + 검정 안쪽."""
    im = Image.new("RGBA", (8, 8), D)
    for y in range(1, 7):
        for x in range(1, 7):
            im.putpixel((x, y), K)
    return im


if __name__ == "__main__":
    button(K, D, M, K).save(os.path.join(OUT, "ui_button.png"))
    button(A, D, M, K).save(os.path.join(OUT, "ui_button_hover.png"))
    button(K, K, K, D).save(os.path.join(OUT, "ui_button_pressed.png"))  # 눌림: 밝은 줄이 사라지고 아래가 밝아져 들어간 느낌
    plate().save(os.path.join(OUT, "ui_plate.png"))
    print("ok")
