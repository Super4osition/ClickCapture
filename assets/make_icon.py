"""icon_source.webp 에서 둥근 사각형 아이콘만 잘라 투명 배경의 ClickCapture.ico 를 만든다.
사용: python assets/make_icon.py   (Pillow 필요: python -m pip install pillow)
"""
import os
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "icon_source.webp")
OUT_ICO = os.path.join(HERE, "ClickCapture.ico")
OUT_PNG = os.path.join(HERE, "ClickCapture_256.png")

BOX = (159, 160, 865, 864)   # 원본(1024px)에서 둥근 사각형이 차지하는 영역
RADIUS = 150                  # 원본 기준 모서리 반지름
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]

img = Image.open(SRC).convert("RGBA").crop(BOX)
w, h = img.size

# 4배 크기로 그린 뒤 줄여서 모서리를 부드럽게(안티앨리어싱) 만든다
ss = 4
mask = Image.new("L", (w * ss, h * ss), 0)
ImageDraw.Draw(mask).rounded_rectangle((ss, ss, w * ss - ss, h * ss - ss), radius=RADIUS * ss, fill=255)
mask = mask.resize((w, h), Image.LANCZOS)
img.putalpha(mask)

big = img.resize((256, 256), Image.LANCZOS)
big.save(OUT_PNG)
big.save(OUT_ICO, format="ICO", sizes=[(s, s) for s in SIZES])
print("saved", OUT_ICO)
