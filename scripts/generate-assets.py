#!/usr/bin/env python3
"""アイコンPNG/ICOを生成する。

原画は NostrPost/Assets/icon-source.webp（ダチョウ横顔・紫グラデーション）。
角丸の外側に焼き込まれた白は背景色で敷き直し、四隅に白を残さない。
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


def normalize_source(src):
    """丸角マスクの外側にある白を、原画の背景色で全面に敷き直す。

    原画は角丸の外が白で焼き込まれている。そのまま縮小すると
    アイコンの四隅に白が残るため、背景色のキャンバスへ
    角丸の内側だけを重ねて全面を背景色にする。
    """
    from PIL import Image, ImageDraw

    # 上辺中央は背景色そのもの。角は白なので隅からは取らない。
    bg = src.getpixel((src.width // 2, 0))

    # 上辺で背景色に近い画素が始まる位置から、角丸の半径を推定する。
    radius = 0
    for x in range(src.width // 2):
        pixel = src.getpixel((x, 0))
        if sum((pixel[i] - bg[i]) ** 2 for i in range(3)) < 900:
            radius = x
            break

    canvas = Image.new("RGB", src.size, bg)
    if radius <= 0:
        canvas.paste(src, (0, 0))
        return canvas

    # 角丸の境界には明るい縁取りが焼き込まれているため、
    # マスクを少し内側へ寄せて縁取りごと背景色で置き換える。
    shrink = max(2, round(min(src.width, src.height) * 0.012))
    mask = Image.new("L", src.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle(
        (shrink, shrink, src.width - 1 - shrink, src.height - 1 - shrink),
        radius=max(0, radius - shrink),
        fill=255,
    )
    canvas.paste(src, (0, 0), mask)
    return canvas


def fit_on_canvas(src, width, height):
    """原画を縦横比を保って収め、余白は原画の背景色で埋める。"""
    from PIL import Image

    bg = src.getpixel((0, 0))
    scale = min(width / src.width, height / src.height)
    resized = src.resize(
        (max(1, round(src.width * scale)), max(1, round(src.height * scale))),
        Image.LANCZOS,
    )
    canvas = Image.new("RGB", (width, height), bg)
    canvas.paste(resized, ((width - resized.width) // 2, (height - resized.height) // 2))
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
        src = normalize_source(Image.open(SOURCE).convert("RGB"))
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
