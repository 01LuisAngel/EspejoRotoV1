#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Extrae los gráficos de Espejo_Roto_v6.html y los guarda como PNG en Assets/Sprites/.

Uso:
    python extract_assets.py "ruta/a/Espejo_Roto_v6.html"

Requisitos:
    pip install Pillow resvg-py
(resvg-py rasteriza los SVG; si no está instalado se intenta con cairosvg.)
"""
import argparse
import base64
import io
import math
import random
import re
import sys
import urllib.parse
from pathlib import Path

try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:
    sys.exit("Falta Pillow. Ejecuta:  pip install Pillow resvg-py")

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "Assets" / "Sprites"
B64 = r"[A-Za-z0-9+/=]+"


# ---------------------------------------------------------------- rasterizado
def render_svg(svg_text, width):
    """Devuelve una imagen RGBA a partir de un SVG."""
    try:
        import resvg_py
        data = bytes(resvg_py.svg_to_bytes(svg_string=svg_text, width=width))
    except ImportError:
        try:
            import cairosvg
        except (ImportError, OSError):
            sys.exit("Para convertir los SVG instala:  pip install resvg-py")
        data = cairosvg.svg2png(bytestring=svg_text.encode("utf-8"), output_width=width)
    return Image.open(io.BytesIO(data)).convert("RGBA")


def decode_uri(uri, svg_width=1920):
    header, payload = uri.split(",", 1)
    if "base64" in header:
        raw = base64.b64decode(payload)
    else:
        raw = urllib.parse.unquote(payload).encode("utf-8")
    if "svg" in header:
        return render_svg(raw.decode("utf-8"), svg_width)
    return Image.open(io.BytesIO(raw)).convert("RGBA")


def cover(img, w, h):
    """Equivalente a background-size:cover; background-position:center."""
    scale = max(w / img.width, h / img.height)
    nw, nh = max(w, round(img.width * scale)), max(h, round(img.height * scale))
    img = img.resize((nw, nh), Image.LANCZOS)
    x, y = (nw - w) // 2, (nh - h) // 2
    return img.crop((x, y, x + w, y + h))


def on_black(img):
    """En el navegador, las zonas transparentes de un fondo se ven negras (#stage)."""
    base = Image.new("RGBA", img.size, (0, 0, 0, 255))
    base.alpha_composite(img)
    return base.convert("RGB")


def save(img, name):
    OUT.mkdir(parents=True, exist_ok=True)
    img.save(OUT / (name + ".png"), optimize=True)
    print(f"  {name}.png  {img.width}x{img.height}")


# ---------------------------------------------------------------- extracción
def need(pattern, text, what):
    m = re.search(pattern, text, re.S)
    if not m:
        sys.exit(f"No se encontró {what} en el HTML. ¿Es Espejo_Roto_v6.html?")
    return m


def extract_embedded(html):
    print("Imágenes incrustadas:")

    # Pantalla de título y panel de pausa (CSS)
    for selector, name in (("title", "pantalla_titulo"), ("pz", "panel_pausa")):
        uri = need(r'#%s\{[^}]*?url\("(data:image/[^"]+)"\)' % selector, html, "#" + selector).group(1)
        img = decode_uri(uri)
        if selector == "title":
            h = img.height
            img = cover(img, round(h * 16 / 9), h)
        save(img.convert("RGB"), name)

    # Fondos: const A={...}
    block = need(r"const A=\{(.*?)\};", html, "const A").group(1)
    backgrounds = dict(re.findall(r'(\w+):"(data:image/[^"]+)"', block))
    names = {
        "cab": "fondo_cabana", "caf": "fondo_cafe", "pue": "fondo_pueblo",
        "sal": "fondo_interrogatorio", "hos": "fondo_hospital", "inv": "fondo_investigacion",
    }
    for key, name in names.items():
        save(on_black(cover(decode_uri(backgrounds[key]), 1920, 1080)), name)

    # "sen" es una hoja doble (background-size:200% 100%): izquierda tarde, derecha noche
    sheet = on_black(decode_uri(backgrounds["sen"], 3840).resize((3840, 1080), Image.LANCZOS))
    save(sheet.crop((0, 0, 1920, 1080)), "fondo_sendero_tarde")
    save(sheet.crop((1920, 0, 3840, 1080)), "fondo_sendero_noche")

    # Sprites: const SP={...}
    block = need(r"const SP=\{(.*?)\};", html, "const SP").group(1)
    sprites = dict(re.findall(r'(\w+):"(data:image/[^"]+)"', block))
    for key, name in (("D", "sprite_douglas"), ("A", "sprite_alina"),
                      ("X0", "sprite_detective_sombra"), ("X1", "sprite_detective_revelado")):
        save(decode_uri(sprites[key]), name)

    # Retratos: const PO={D:[..],A:[..],X:[..]}
    block = need(r"const PO=\{(.*?)\};", html, "const PO").group(1)
    portraits = {k: re.findall(r'"(data:image/[^"]+)"', v)
                 for k, v in re.findall(r"(\w+):\[(.*?)\]", block)}
    for key, name in (("D", "retrato_douglas"), ("A", "retrato_alina"), ("X", "retrato_inspector")):
        for i, uri in enumerate(portraits[key]):
            save(decode_uri(uri), f"{name}_{i}")

    # SVG incrustados en el CSS (codificados como URL)
    found = re.findall(r'url\("(data:image/svg\+xml,[^"]+)"\)', html)
    for uri in found:
        text = urllib.parse.unquote(uri)
        if "viewBox='0 0 240 140'" in text:
            save(decode_uri(uri, 960), "ui_grietas_cuadro")
        elif "viewBox='0 0 40 30'" in text:
            save(decode_uri(uri, 160), "ui_chevron_menu")


# ---------------------------------------------------------------- degradados CSS
def radial(w, h, stops, cx=0.5, cy=0.5, rx=0.5, ry=0.5):
    """stops = [(posición 0..1, (r,g,b,a)), ...] sobre una elipse."""
    img = Image.new("RGBA", (w, h))
    px = img.load()
    for y in range(h):
        for x in range(w):
            d = math.hypot((x / (w - 1) - cx) / rx, (y / (h - 1) - cy) / ry)
            px[x, y] = lerp_stops(stops, d)
    return img


def lerp_stops(stops, t):
    if t <= stops[0][0]:
        return stops[0][1]
    for (p0, c0), (p1, c1) in zip(stops, stops[1:]):
        if t <= p1:
            k = (t - p0) / (p1 - p0) if p1 > p0 else 1
            return tuple(round(a + (b - a) * k) for a, b in zip(c0, c1))
    return stops[-1][1]


def rays(size):
    """repeating-conic-gradient con máscara radial (#fx .fx-rays)."""
    img = Image.new("RGBA", (size, size))
    px = img.load()
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - c, y - c) / c
            ang = math.degrees(math.atan2(y - c, x - c)) % 22.5
            edge = max(0.0, min(1.0, min(ang, 5 - ang) + 0.5)) if ang < 5.5 else 0.0
            mask = 1.0 if d <= 0.08 else max(0.0, 1 - (d - 0.08) / 0.88)
            px[x, y] = (255, 226, 165, round(255 * 0.17 * edge * mask))
    return img


def star(size, four_points):
    """Partícula (mota) o destello de 4 puntas del expediente 3D."""
    reach = 16 if four_points else 30
    img = radial(size, size, [(0, (255, 255, 255, 255)), (0.3, (255, 230, 170, 191)),
                              (1, (255, 200, 110, 0))],
                 rx=reach / 64, ry=reach / 64)
    if four_points:
        layer = Image.new("RGBA", (size, size), (255, 244, 214, 0))
        d = ImageDraw.Draw(layer)
        k, m = size / 64, size / 2
        for poly in ([(0, -31), (3, 0), (0, 31), (-3, 0)], [(-31, 0), (0, -3), (31, 0), (0, 3)]):
            d.polygon([(m + x * k, m + y * k) for x, y in poly], fill=(255, 244, 214, 242))
        img.alpha_composite(layer)
    return img


def load_font(size):
    candidates = [
        ROOT / "Assets" / "Fonts" / "SpecialElite-Regular.ttf",
        Path("C:/Windows/Fonts/courbd.ttf"),
        Path("/System/Library/Fonts/Supplemental/Courier New Bold.ttf"),
        Path("/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf"),
    ]
    for path in candidates:
        if path.exists():
            return ImageFont.truetype(str(path), size)
    return ImageFont.load_default()


def folder_cover(front):
    """Reproduce coverTex() del módulo Three.js (portada del expediente)."""
    rnd = random.Random(54862)
    w, h = 512, 680
    img = Image.new("RGBA", (w, h), (176, 138, 88, 255))
    grain = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    g = ImageDraw.Draw(grain)
    for _ in range(2600):
        x, y = rnd.random() * w, rnd.random() * h
        color = (60, 35, 10, 23) if rnd.random() < 0.5 else (255, 230, 190, 23)
        g.rectangle([x, y, x + 2, y + 2], fill=color)
    img.alpha_composite(grain)
    d = ImageDraw.Draw(img)
    d.rectangle([18, 18, w - 19, h - 19], outline=(96, 70, 41, 255), width=5)
    if front:
        ink = (31, 27, 22, 255)
        d.rectangle([70, 90, w - 70, 320], fill=(239, 230, 208, 255))
        d.text((w / 2, 155), "INFORME", font=load_font(40), fill=ink, anchor="ms")
        d.text((w / 2, 202), "FORENSE", font=load_font(40), fill=ink, anchor="ms")
        d.rectangle([110, 225, w - 110, 228], fill=ink)
        d.text((w / 2, 278), "EXP. N.º 54862", font=load_font(28), fill=ink, anchor="ms")
        red = (150, 24, 16, 224)
        stamp = Image.new("RGBA", (420, 130), (150, 24, 16, 0))
        s = ImageDraw.Draw(stamp)
        s.rectangle([20, 17, 399, 112], outline=red, width=7)
        s.text((210, 80), "CONFIDENCIAL", font=load_font(42), fill=red, anchor="ms")
        stamp = stamp.rotate(math.degrees(0.2), expand=True, resample=Image.BICUBIC)
        img.alpha_composite(stamp, (w // 2 - stamp.width // 2, 470 - stamp.height // 2))
    return img.convert("RGB")


def generate_ui():
    """Convierte a PNG los degradados CSS que uGUI no puede dibujar."""
    print("Elementos de interfaz:")
    save(radial(256, 144, [(0, (13, 18, 25, 237)), (1, (4, 5, 7, 247))], rx=0.707, ry=0.707),
         "ui_fondo_menu")
    save(radial(256, 144, [(0, (35, 40, 48, 247)), (0.75, (3, 4, 6, 252))],
                cy=0.35, rx=0.707, ry=0.92), "ui_fondo_creditos")
    save(radial(256, 256, [(0, (255, 255, 255, 255)), (1, (255, 255, 255, 0))]), "ui_brillo_suave")
    save(radial(256, 144, [(0, (2, 4, 7, 224)), (0.55, (2, 4, 7, 140)), (1, (2, 4, 7, 0))],
                rx=0.36, ry=0.62), "ui_sombra_objeto")
    save(radial(384, 384, [(0, (255, 226, 160, 107)), (0.42, (220, 189, 128, 46)),
                           (0.7, (110, 170, 225, 18)), (1, (110, 170, 225, 0))]), "ui_halo")
    save(rays(512), "ui_rayos")
    save(star(64, False), "ui_mota")
    save(star(64, True), "ui_destello")

    vertical = Image.new("RGBA", (4, 64))
    for y in range(64):
        for x in range(4):
            vertical.putpixel((x, y), (0, 0, 0, round(221 * (1 - y / 63))))
    save(vertical, "ui_degradado_hud")

    horizontal = Image.new("RGBA", (128, 4))
    fade = Image.new("RGBA", (128, 4))
    for x in range(128):
        for y in range(4):
            horizontal.putpixel((x, y), (255, 255, 255, round(255 * x / 127)))
            fade.putpixel((x, y), (255, 255, 255, round(255 * (1 - abs(x - 63.5) / 63.5))))
    save(horizontal, "ui_linea_menu")
    save(fade, "ui_linea_titulo")

    circle = Image.new("RGBA", (256, 256), (255, 255, 255, 0))
    ImageDraw.Draw(circle).ellipse([0, 0, 255, 255], fill=(255, 255, 255, 255))
    save(circle.resize((64, 64), Image.LANCZOS), "ui_circulo")

    save(folder_cover(True), "tex_expediente_portada")
    save(folder_cover(False), "tex_expediente_contraportada")


def main():
    parser = argparse.ArgumentParser(description="Extrae los gráficos de Espejo Roto a PNG.")
    parser.add_argument("html", nargs="?", default=str(ROOT / "Espejo_Roto_v6.html"),
                        help="ruta al archivo Espejo_Roto_v6.html")
    args = parser.parse_args()
    path = Path(args.html)
    if not path.is_file():
        sys.exit(f"No existe el archivo: {path}")
    extract_embedded(path.read_text(encoding="utf-8"))
    generate_ui()
    print(f"\nListo. PNG guardados en: {OUT}")


if __name__ == "__main__":
    main()
