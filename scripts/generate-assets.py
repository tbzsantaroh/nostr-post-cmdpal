#!/usr/bin/env python3
"""仮アイコンPNGを生成する。バイナリをリポジトリに入れないための生成スクリプト。

Pillow があれば文字入り、無ければ標準ライブラリだけで単色PNGを書く。
"""
import os
import struct
import zlib

ASSETS = os.path.join(os.path.dirname(__file__), "..", "NostrPost", "Assets")

SIZES = {
    "StoreLogo.png": (50, 50),
    "Square44x44Logo.png": (44, 44),
    "Square150x150Logo.png": (150, 150),
    "Wide310x150Logo.png": (310, 150),
    "SmallTile.png": (71, 71),
    "LargeTile.png": (310, 310),
    "SplashScreen.png": (620, 300),
    "BadgeLogo.png": (24, 24),
}

BG = (88, 44, 160)  # 紫
FG = (255, 255, 255)


def write_png_fallback(path, width, height):
    raw = b""
    row = bytes(BG) * width
    for _ in range(height):
        raw += b"\x00" + row

    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw))
    png += chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)


def main():
    os.makedirs(ASSETS, exist_ok=True)
    try:
        from PIL import Image, ImageDraw, ImageFont
        has_pillow = True
    except ImportError:
        has_pillow = False

    for name, (width, height) in SIZES.items():
        path = os.path.join(ASSETS, name)
        if has_pillow:
            img = Image.new("RGB", (width, height), BG)
            draw = ImageDraw.Draw(img)
            text = "no"
            size = max(10, min(width, height) // 2)
            try:
                font = ImageFont.load_default(size=size)
            except TypeError:
                font = ImageFont.load_default()
            bbox = draw.textbbox((0, 0), text, font=font)
            x = (width - (bbox[2] - bbox[0])) / 2 - bbox[0]
            y = (height - (bbox[3] - bbox[1])) / 2 - bbox[1]
            draw.text((x, y), text, fill=FG, font=font)
            img.save(path)
        else:
            write_png_fallback(path, width, height)
        print(f"generated {name} {width}x{height}")


if __name__ == "__main__":
    main()
