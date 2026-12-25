#!/usr/bin/env python3
"""アイコンPNG/ICOを生成する。

原画は NostrPost/Assets/icon-source.webp（透過背景のダチョウ）。
透過を活かし、背景は敷かずにそのまま各サイズへ縮小する。
各サイズPNGと、EXE/インストーラー用の app.ico を原画から作る。
Pillow が無い環境では、単色PNGだけを書く（ICOは作らない）。
"""
import base64
import os
import struct
import zlib

ASSETS = os.path.join(os.path.dirname(__file__), "..", "NostrPost", "Assets")
SOURCE = os.path.join(ASSETS, "icon-source.webp")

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

BG = (88, 44, 160)  # 原画が無い場合のフォールバック（紫）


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



def fit_on_canvas(src, width, height):
    """原画を縦横比を保って収め、余白は透過のままにする。"""
    from PIL import Image

    scale = min(width / src.width, height / src.height)
    resized = src.resize(
        (max(1, round(src.width * scale)), max(1, round(src.height * scale))),
        Image.LANCZOS,
    )
    canvas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    canvas.alpha_composite(
        resized, ((width - resized.width) // 2, (height - resized.height) // 2)
    )
    return canvas


def main():
    os.makedirs(ASSETS, exist_ok=True)
    try:
        from PIL import Image

        if not os.path.exists(SOURCE) and os.path.exists(SOURCE + ".b64"):
            # リポジトリには原画をbase64テキストで置いている
            with open(SOURCE + ".b64", "rb") as f:
                data = base64.b64decode(f.read())
            with open(SOURCE, "wb") as f:
                f.write(data)
        src = Image.open(SOURCE).convert("RGBA")
        has_source = True
    except Exception:
        has_source = False

    for name, (width, height) in SIZES.items():
        path = os.path.join(ASSETS, name)
        if has_source:
            fit_on_canvas(src, width, height).save(path)
        else:
            write_png_fallback(path, width, height)
        print(f"generated {name} {width}x{height}")

    if has_source:
        ico_path = os.path.join(ASSETS, "app.ico")
        src.save(
            ico_path,
            format="ICO",
            sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)],
        )
        print("generated app.ico")


if __name__ == "__main__":
    main()
