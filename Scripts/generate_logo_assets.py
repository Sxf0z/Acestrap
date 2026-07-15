"""Generate Acestrap logo: transparent canvas + slightly rotated black plate + white mark."""
from pathlib import Path
import io
import struct
import math

from PIL import Image, ImageDraw, ImageFont, ImageOps, ImageFilter

root = Path(__file__).resolve().parents[1]
src = Image.open(root / "Acestrap logo.png").convert("RGBA")
print("src", src.size)


def extract_white_mark(img: Image.Image) -> Image.Image:
    """Keep only the bright mark; everything else transparent."""
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sp, op = img.load(), out.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = sp[x, y]
            lum = max(r, g, b)
            if lum < 40:
                continue
            # rebuild white with alpha from luminance
            alpha = min(255, int(lum * (a / 255.0 if a else 1)))
            if alpha < 12:
                continue
            op[x, y] = (255, 255, 255, alpha)
    bbox = out.getbbox()
    return out.crop(bbox) if bbox else out


def make_logo(size: int = 512, rotate_deg: float = -12.0, pad: float = 0.12) -> Image.Image:
    """
    Transparent background.
    Slightly rotated rounded black square plate.
    White spade + curve on top (from source logo).
    """
    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    mark = extract_white_mark(src)

    # Plate size
    plate = int(size * (1 - 2 * pad))
    # Draw rounded rect plate larger, then rotate
    plate_img = Image.new("RGBA", (plate, plate), (0, 0, 0, 0))
    draw = ImageDraw.Draw(plate_img)
    radius = int(plate * 0.18)
    draw.rounded_rectangle((0, 0, plate - 1, plate - 1), radius=radius, fill=(0, 0, 0, 255))

    # Rotate plate (expand so corners aren't clipped)
    plate_rot = plate_img.rotate(rotate_deg, expand=True, resample=Image.Resampling.BICUBIC)
    # Center plate on canvas
    px = (size - plate_rot.width) // 2
    py = (size - plate_rot.height) // 2
    canvas.paste(plate_rot, (px, py), plate_rot)

    # Fit mark inside the un-rotated plate area (then rotate mark with same angle so it sits on plate)
    inner = int(plate * 0.72)
    ratio = min(inner / mark.width, inner / mark.height)
    mw, mh = max(1, int(mark.width * ratio)), max(1, int(mark.height * ratio))
    mark_r = mark.resize((mw, mh), Image.Resampling.LANCZOS)

    # Place mark on a plate-sized transparent layer, center, then rotate same as plate
    mark_layer = Image.new("RGBA", (plate, plate), (0, 0, 0, 0))
    mx = (plate - mw) // 2
    my = (plate - mh) // 2
    mark_layer.paste(mark_r, (mx, my), mark_r)
    mark_rot = mark_layer.rotate(rotate_deg, expand=True, resample=Image.Resampling.BICUBIC)
    # Align with plate_rot (same expand size ideally — re-center)
    mx2 = (size - mark_rot.width) // 2
    my2 = (size - mark_rot.height) // 2
    canvas.paste(mark_rot, (mx2, my2), mark_rot)
    return canvas


def write_ico(path: Path, image: Image.Image, sizes: list[int]) -> None:
    frames = []
    for s in sizes:
        im = image.resize((s, s), Image.Resampling.LANCZOS)
        buf = io.BytesIO()
        im.save(buf, format="PNG")
        frames.append((s, buf.getvalue()))
    count = len(frames)
    offset = 6 + 16 * count
    parts = [struct.pack("<HHH", 0, 1, count)]
    blobs = []
    for s, png in frames:
        w = 0 if s >= 256 else s
        h = 0 if s >= 256 else s
        parts.append(struct.pack("<BBBBHHII", w, h, 0, 0, 1, 32, len(png), offset))
        blobs.append(png)
        offset += len(png)
    path.write_bytes(b"".join(parts) + b"".join(blobs))
    print("ico", path, path.stat().st_size)


logo512 = make_logo(512, rotate_deg=-12.0, pad=0.10)
logo256 = logo512.resize((256, 256), Image.Resampling.LANCZOS)

png_path = root / "Acestrap" / "Resources" / "AcestrapLogo.png"
logo512.save(png_path, "PNG")
print("png", png_path)

(root / "Images").mkdir(exist_ok=True)
logo512.save(root / "Images" / "Acestrap.png", "PNG")

sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
write_ico(root / "Acestrap" / "Acestrap.ico", logo256, sizes)
write_ico(root / "Acestrap" / "Resources" / "IconAcestrap.ico", logo256, sizes)


def banner(dark: bool, w=1200, h=400):
    bg = (10, 10, 12, 255) if dark else (245, 245, 247, 255)
    b = Image.new("RGBA", (w, h), bg)
    side = int(h * 0.78)
    mark = logo512.resize((side, side), Image.Resampling.LANCZOS)
    if not dark:
        # invert only non-transparent for light banner
        r, g, bch, a = mark.split()
        inv = ImageOps.invert(Image.merge("RGB", (r, g, bch))).convert("RGBA")
        inv.putalpha(a)
        mark = inv
    x = int(w * 0.06)
    y = (h - side) // 2
    b.paste(mark, (x, y), mark)
    draw = ImageDraw.Draw(b)
    color = (255, 255, 255, 255) if dark else (20, 20, 24, 255)
    font = None
    for fp in (r"C:\Windows\Fonts\segoeuib.ttf", r"C:\Windows\Fonts\arialbd.ttf"):
        try:
            font = ImageFont.truetype(fp, size=int(h * 0.22))
            break
        except OSError:
            pass
    font = font or ImageFont.load_default()
    text = "Acestrap"
    bb = draw.textbbox((0, 0), text, font=font)
    th = bb[3] - bb[1]
    draw.text((x + side + int(w * 0.03), (h - th) // 2 - bb[1]), text, font=font, fill=color)
    return b


banner(True).save(root / "Images" / "Acestrap-full-dark.png", "PNG")
banner(False).save(root / "Images" / "Acestrap-full-light.png", "PNG")
print("done")
