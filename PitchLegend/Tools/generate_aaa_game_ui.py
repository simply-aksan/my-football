import os
import math
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = r"c:\Users\Windows\Desktop\GAME\Football Career\PitchLegend\Assets\Resources\UI"
os.makedirs(OUT_DIR, exist_ok=True)


def lerp(a, b, t):
    return a + (b - a) * t


def lerp_col(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(lerp(c1[i], c2[i], t)) for i in range(len(c1)))


def chamfer_poly(x0, y0, x1, y1, ch):
    return [
        (x0 + ch, y0),
        (x1 - ch, y0),
        (x1, y0 + ch),
        (x1, y1 - ch),
        (x1 - ch, y1),
        (x0 + ch, y1),
        (x0, y1 - ch),
        (x0, y0 + ch),
    ]


def draw_vertical_grad_masked(w, h, top_col, bot_col, mask_img):
    grad = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = grad.load()
    for y in range(h):
        c = lerp_col(top_col, bot_col, y / max(1, h - 1))
        for x in range(w):
            px[x, y] = c
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(grad, (0, 0), mask_img)
    return out


def make_chamfer_panel(filename, w, h, chamfer, top_col, bot_col, border_col, rim_glow_col, corner_col, lip_col=None, outer_glow=None):
    S = 2  # 2x supersampling -> crisp anti-aliased bevels
    W, H = w * S, h * S
    ch = chamfer * S
    pad = 8 * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    # Optional outer neon aura
    if outer_glow is not None:
        glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow)
        gd.polygon(chamfer_poly(pad - 2 * S, pad - 2 * S, W - pad + 2 * S, H - pad + 2 * S, ch + 2 * S), fill=outer_glow)
        glow = glow.filter(ImageFilter.GaussianBlur(radius=6 * S))
        img = Image.alpha_composite(img, glow)

    # Bottom physical 3D shadow lip
    if lip_col is not None:
        lip_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ld = ImageDraw.Draw(lip_layer)
        ld.polygon(chamfer_poly(pad, pad + 5 * S, W - pad, H - pad + 5 * S, ch), fill=lip_col)
        img = Image.alpha_composite(img, lip_layer)

    # Main chamfered body mask
    mask = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(mask)
    poly = chamfer_poly(pad, pad, W - pad, H - pad, ch)
    md.polygon(poly, fill=255)

    body = draw_vertical_grad_masked(W, H, top_col, bot_col, mask)
    img = Image.alpha_composite(img, body)

    # Top glass specular sheen strip (subtle horizontal highlight inside top edge)
    sheen = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheen)
    sd.rectangle([pad + ch, pad + 2 * S, W - pad - ch, pad + 10 * S], fill=(rim_glow_col[0], rim_glow_col[1], rim_glow_col[2], 42))
    sd.line([(pad + ch, pad + 2 * S), (W - pad - ch, pad + 2 * S)], fill=(rim_glow_col[0], rim_glow_col[1], rim_glow_col[2], 185), width=2 * S)
    # Apply mask so sheen stays strictly inside chamfer
    sheen_clipped = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sheen_clipped.paste(sheen, (0, 0), mask)
    img = Image.alpha_composite(img, sheen_clipped)

    # Crisp 1.5px metallic border outline
    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(bdr)
    pts = poly + [poly[0]]
    bd.line(pts, fill=border_col, width=2 * S, joint="curve")

    # Tech sports corner accent brackets (strictly inside 9-slice corner regions!)
    cl = 14 * S
    cw = 3 * S
    # Top-left bracket
    bd.line([(pad, pad + ch + cl), (pad, pad + ch), (pad + ch, pad), (pad + ch + cl, pad)], fill=corner_col, width=cw)
    # Top-right bracket
    bd.line([(W - pad - ch - cl, pad), (W - pad - ch, pad), (W - pad, pad + ch), (W - pad, pad + ch + cl)], fill=corner_col, width=cw)
    # Bottom-left subtle tick
    bd.line([(pad, H - pad - ch - cl // 2), (pad, H - pad - ch), (pad + ch, H - pad), (pad + ch + cl // 2, H - pad)], fill=(corner_col[0], corner_col[1], corner_col[2], 140), width=2 * S)
    # Bottom-right subtle tick
    bd.line([(W - pad - ch - cl // 2, H - pad), (W - pad - ch, H - pad), (W - pad, H - pad - ch), (W - pad, H - pad - ch - cl // 2)], fill=(corner_col[0], corner_col[1], corner_col[2], 140), width=2 * S)

    img = Image.alpha_composite(img, bdr)
    final = img.resize((w, h), Image.Resampling.LANCZOS)
    final.save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_tactile_button(filename, w, h, chamfer, top_col, mid_col, bot_col, lip_col, rim_col, gloss_alpha=72, outer_glow=None):
    S = 2
    W, H = w * S, h * S
    ch = chamfer * S
    pad_x = 6 * S
    pad_top = 4 * S
    lip_h = 8 * S
    pad_bot = 6 * S + lip_h

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    if outer_glow is not None:
        gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        gd = ImageDraw.Draw(gl)
        gd.polygon(chamfer_poly(pad_x, pad_top, W - pad_x, H - pad_bot + lip_h, ch), fill=outer_glow)
        gl = gl.filter(ImageFilter.GaussianBlur(radius=5 * S))
        img = Image.alpha_composite(img, gl)

    # 3D physical bottom depth extrusion (lip)
    lip_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ld = ImageDraw.Draw(lip_layer)
    ld.polygon(chamfer_poly(pad_x, pad_top + lip_h, W - pad_x, H - pad_bot + lip_h, ch), fill=lip_col)
    img = Image.alpha_composite(img, lip_layer)

    # Main button face mask
    mask = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(mask)
    poly = chamfer_poly(pad_x, pad_top, W - pad_x, H - pad_bot, ch)
    md.polygon(poly, fill=255)

    # 3-stop rich sports gradient
    grad = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = grad.load()
    y0, y1 = pad_top, H - pad_bot
    span = max(1, y1 - y0)
    for y in range(y0, y1 + 1):
        t = (y - y0) / span
        if t < 0.48:
            c = lerp_col(top_col, mid_col, t / 0.48)
        else:
            c = lerp_col(mid_col, bot_col, (t - 0.48) / 0.52)
        for x in range(W):
            px[x, y] = c
    face = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    face.paste(grad, (0, 0), mask)
    img = Image.alpha_composite(img, face)

    # Glossy upper broadcast bevel band (gives unmistakable AAA game button feel!)
    gloss = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gdr = ImageDraw.Draw(gloss)
    gdr.rectangle([pad_x, pad_top, W - pad_x, pad_top + int(span * 0.44)], fill=(255, 255, 255, gloss_alpha))
    gdr.line([(pad_x + ch, pad_top + 2 * S), (W - pad_x - ch, pad_top + 2 * S)], fill=(255, 255, 255, min(240, gloss_alpha * 3)), width=2 * S)
    gloss_c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gloss_c.paste(gloss, (0, 0), mask)
    img = Image.alpha_composite(img, gloss_c)

    # Crisp rim border
    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(bdr)
    pts = poly + [poly[0]]
    bd.line(pts, fill=rim_col, width=2 * S, joint="curve")
    img = Image.alpha_composite(img, bdr)

    final = img.resize((w, h), Image.Resampling.LANCZOS)
    final.save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_pill(filename, w, h, top_col, bot_col, rim_col, glow_col=None):
    S = 2
    W, H = w * S, h * S
    pad = 4 * S
    r = (H - pad * 2) // 2
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    if glow_col is not None:
        gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(gl).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=glow_col)
        gl = gl.filter(ImageFilter.GaussianBlur(radius=4 * S))
        img = Image.alpha_composite(img, gl)

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, top_col, bot_col, mask)
    img = Image.alpha_composite(img, body)

    sheen = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sheen).rectangle([pad, pad, W - pad, pad + (H - pad * 2) // 2], fill=(255, 255, 255, 22))
    sc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sc.paste(sheen, (0, 0), mask)
    img = Image.alpha_composite(img, sc)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=rim_col, width=2 * S)
    img = Image.alpha_composite(img, bdr)
    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_vs_badge(filename, size=160):
    S = 2
    N = size * S
    cx, cy = N / 2, N / 2
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))

    # Outer cyan/gold energy burst glow
    gl = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    gd = ImageDraw.Draw(gl)
    hex_out = [(cx + math.cos(math.radians(a)) * (N * 0.43), cy + math.sin(math.radians(a)) * (N * 0.43)) for a in range(30, 390, 60)]
    gd.polygon(hex_out, fill=(56, 217, 217, 130))
    gl = gl.filter(ImageFilter.GaussianBlur(radius=9 * S))
    img = Image.alpha_composite(img, gl)

    # Metallic Gold outer hexagon
    d = ImageDraw.Draw(img)
    hex_gold = [(cx + math.cos(math.radians(a)) * (N * 0.42), cy + math.sin(math.radians(a)) * (N * 0.42)) for a in range(30, 390, 60)]
    d.polygon(hex_gold, fill=(245, 185, 38, 255))

    # Dark obsidian inner hexagon
    hex_in = [(cx + math.cos(math.radians(a)) * (N * 0.36), cy + math.sin(math.radians(a)) * (N * 0.36)) for a in range(30, 390, 60)]
    d.polygon(hex_in, fill=(10, 18, 32, 255))

    # Diagonal lightning accent stripe across center
    mask = Image.new("L", (N, N), 0)
    ImageDraw.Draw(mask).polygon(hex_in, fill=255)
    stripe = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stripe)
    sd.polygon([(cx + 12 * S, cy - 60 * S), (cx + 28 * S, cy - 60 * S), (cx - 12 * S, cy + 60 * S), (cx - 28 * S, cy + 60 * S)], fill=(16, 185, 129, 75))
    sc = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    sc.paste(stripe, (0, 0), mask)
    img = Image.alpha_composite(img, sc)

    # Crisp inner cyan ring
    d2 = ImageDraw.Draw(img)
    d2.line(hex_in + [hex_in[0]], fill=(56, 217, 217, 220), width=2 * S)

    img.resize((size, size), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({size}x{size})")


def make_ovr_shield(filename, w=128, h=148):
    S = 2
    W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    def shield_pts(inset):
        x0, x1 = inset, W - inset
        y0, y1 = inset, H - inset
        ym = y0 + int((y1 - y0) * 0.64)
        cx = W // 2
        return [
            (x0 + 14 * S, y0),
            (x1 - 14 * S, y0),
            (x1, y0 + 14 * S),
            (x1, ym),
            (cx, y1),
            (x0, ym),
            (x0, y0 + 14 * S),
        ]

    # Subtle gold glow
    gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(gl).polygon(shield_pts(6 * S), fill=(251, 191, 36, 100))
    gl = gl.filter(ImageFilter.GaussianBlur(radius=5 * S))
    img = Image.alpha_composite(img, gl)

    # Gold outer bezel
    mask_out = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask_out).polygon(shield_pts(8 * S), fill=255)
    gold_bezel = draw_vertical_grad_masked(W, H, (254, 240, 138, 255), (180, 110, 12, 255), mask_out)
    img = Image.alpha_composite(img, gold_bezel)

    # Obsidian deep core
    mask_in = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask_in).polygon(shield_pts(14 * S), fill=255)
    core = draw_vertical_grad_masked(W, H, (28, 38, 62, 255), (9, 14, 26, 255), mask_in)
    img = Image.alpha_composite(img, core)

    # Top gloss sheen inside shield
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rectangle([0, 0, W, int(H * 0.42)], fill=(255, 255, 255, 34))
    sc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sc.paste(sh, (0, 0), mask_in)
    img = Image.alpha_composite(img, sc)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_dock_bar(filename, w=512, h=128):
    S = 2
    W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pad_x, pad_y = 8 * S, 8 * S
    r = 26 * S

    # Outer dark shadow
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle([pad_x, pad_y + 3 * S, W - pad_x, H - pad_y + 3 * S], radius=r, fill=(0, 0, 0, 190))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=5 * S))
    img = Image.alpha_composite(img, sh)

    # Smoked obsidian stadium glass body
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad_x, pad_y, W - pad_x, H - pad_y], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, (17, 26, 46, 245), (7, 11, 22, 252), mask)
    img = Image.alpha_composite(img, body)

    # Top cyan-silver rim highlight
    hl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(hl).line([(pad_x + r, pad_y + 2 * S), (W - pad_x - r, pad_y + 2 * S)], fill=(90, 215, 230, 170), width=2 * S)
    hc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    hc.paste(hl, (0, 0), mask)
    img = Image.alpha_composite(img, hc)

    # Crisp glass outline
    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad_x, pad_y, W - pad_x, H - pad_y], radius=r, outline=(48, 72, 112, 210), width=2 * S)
    img = Image.alpha_composite(img, bdr)
    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_dock_active_pill(filename, w=160, h=112):
    S = 2
    W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pad = 8 * S
    r = 22 * S

    gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(gl).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=(16, 215, 165, 120))
    gl = gl.filter(ImageFilter.GaussianBlur(radius=6 * S))
    img = Image.alpha_composite(img, gl)

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, (20, 74, 82, 230), (10, 38, 48, 235), mask)
    img = Image.alpha_composite(img, body)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=(56, 235, 200, 235), width=2 * S)
    img = Image.alpha_composite(img, bdr)
    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_progress_sprites():
    # Track
    w, h = 128, 32
    S = 2
    W, H = w * S, h * S
    r = H // 2 - 2
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([2, 2, W - 2, H - 2], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, (5, 9, 18, 245), (14, 22, 38, 245), mask)
    img = Image.alpha_composite(img, body)
    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([2, 2, W - 2, H - 2], radius=r, outline=(36, 54, 86, 180), width=2)
    img = Image.alpha_composite(img, bdr)
    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, "game_progress_track.png"))

    # Glossy white tintable energy fill
    img2 = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    body2 = draw_vertical_grad_masked(W, H, (255, 255, 255, 255), (188, 204, 220, 255), mask)
    img2 = Image.alpha_composite(img2, body2)
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rectangle([0, 2, W, H // 2], fill=(255, 255, 255, 85))
    sc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sc.paste(sh, (0, 0), mask)
    img2 = Image.alpha_composite(img2, sc)
    img2.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, "game_progress_fill.png"))

    # Tintable glowing rarity bar
    rb = Image.new("RGBA", (256, 24), (0, 0, 0, 0))
    ImageDraw.Draw(rb).rounded_rectangle([2, 4, 254, 20], radius=8, fill=(255, 255, 255, 245))
    rb.save(os.path.join(OUT_DIR, "game_rarity_bar.png"))
    print("Generated progress & rarity sprites")


def make_ribbon_banner(filename, w=512, h=88):
    S = 2
    W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ch = 18 * S
    pad = 6 * S
    mask = Image.new("L", (W, H), 0)
    poly = chamfer_poly(pad, pad, W - pad, H - pad, ch)
    ImageDraw.Draw(mask).polygon(poly, fill=255)
    body = draw_vertical_grad_masked(W, H, (24, 39, 68, 248), (11, 18, 34, 252), mask)
    img = Image.alpha_composite(img, body)

    # Gold left/right chevron accents
    acc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ad = ImageDraw.Draw(acc)
    ad.line([(pad + ch, pad + 2 * S), (W - pad - ch, pad + 2 * S)], fill=(251, 191, 36, 220), width=3 * S)
    ad.line([(pad + ch, H - pad - 2 * S), (W - pad - ch, H - pad - 2 * S)], fill=(56, 217, 217, 170), width=2 * S)
    ac = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ac.paste(acc, (0, 0), mask)
    img = Image.alpha_composite(img, ac)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).line(poly + [poly[0]], fill=(245, 185, 38, 225), width=2 * S)
    img = Image.alpha_composite(img, bdr)
    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def main():
    # 1. Chamfered Game UI Armor Panels (9-slice border: 36,36,36,36)
    make_chamfer_panel(
        "game_panel_obsidian.png", 256, 256, 16,
        top_col=(20, 31, 52, 236), bot_col=(10, 16, 30, 246),
        border_col=(52, 78, 120, 215), rim_glow_col=(160, 215, 255),
        corner_col=(56, 217, 217, 220), lip_col=(4, 7, 14, 210)
    )
    make_chamfer_panel(
        "game_panel_elevated.png", 256, 256, 18,
        top_col=(28, 44, 74, 242), bot_col=(13, 21, 39, 250),
        border_col=(82, 124, 182, 230), rim_glow_col=(180, 245, 255),
        corner_col=(16, 224, 152, 235), lip_col=(5, 9, 18, 225),
        outer_glow=(16, 185, 129, 36)
    )
    make_chamfer_panel(
        "game_panel_gold.png", 256, 256, 18,
        top_col=(56, 42, 18, 244), bot_col=(24, 17, 8, 252),
        border_col=(245, 185, 38, 240), rim_glow_col=(254, 240, 138),
        corner_col=(254, 226, 100, 255), lip_col=(14, 9, 3, 235),
        outer_glow=(245, 158, 11, 68)
    )
    make_chamfer_panel(
        "game_panel_cyan_focus.png", 256, 256, 16,
        top_col=(14, 48, 64, 240), bot_col=(8, 24, 38, 248),
        border_col=(56, 228, 235, 245), rim_glow_col=(180, 255, 255),
        corner_col=(120, 255, 245, 255), lip_col=(4, 14, 22, 230),
        outer_glow=(56, 217, 217, 86)
    )
    make_chamfer_panel(
        "game_panel_danger.png", 256, 256, 16,
        top_col=(62, 20, 28, 242), bot_col=(30, 10, 16, 250),
        border_col=(239, 68, 68, 235), rim_glow_col=(254, 202, 202),
        corner_col=(252, 120, 120, 255), lip_col=(16, 4, 7, 230),
        outer_glow=(239, 68, 68, 60)
    )

    # 2. Tactile 3D Game CTA Buttons (9-slice border: 36,32,36,32)
    make_tactile_button(
        "game_btn_volt.png", 256, 128, 16,
        top_col=(42, 245, 152, 255), mid_col=(16, 198, 128, 255), bot_col=(5, 142, 94, 255),
        lip_col=(3, 88, 58, 255), rim_col=(167, 255, 220, 245), gloss_alpha=68,
        outer_glow=(16, 225, 140, 82)
    )
    make_tactile_button(
        "game_btn_gold.png", 256, 128, 16,
        top_col=(254, 228, 92, 255), mid_col=(245, 174, 24, 255), bot_col=(196, 114, 8, 255),
        lip_col=(122, 68, 4, 255), rim_col=(255, 248, 196, 250), gloss_alpha=76,
        outer_glow=(245, 178, 24, 76)
    )
    make_tactile_button(
        "game_btn_steel.png", 256, 128, 14,
        top_col=(46, 66, 98, 248), mid_col=(28, 42, 68, 250), bot_col=(18, 28, 46, 252),
        lip_col=(7, 12, 22, 255), rim_col=(104, 142, 196, 215), gloss_alpha=36
    )
    make_tactile_button(
        "game_btn_danger.png", 256, 128, 14,
        top_col=(244, 78, 86, 255), mid_col=(204, 38, 48, 255), bot_col=(148, 20, 30, 255),
        lip_col=(88, 10, 16, 255), rim_col=(254, 180, 184, 235), gloss_alpha=54,
        outer_glow=(239, 68, 68, 58)
    )

    # 3. HUD Chrome, Floating Dock, Pills, Scorebug, VS Emblem, OVR Shield, Progress & Ribbon
    make_pill("game_pill_glass.png", 192, 64, (22, 35, 58, 238), (10, 17, 32, 248), (74, 118, 168, 220))
    make_dock_bar("game_dock_bar.png", 512, 128)
    make_dock_active_pill("game_dock_active_pill.png", 160, 112)
    make_chamfer_panel(
        "game_hud_bar.png", 512, 148, 14,
        top_col=(18, 28, 48, 244), bot_col=(8, 13, 25, 252),
        border_col=(62, 98, 148, 225), rim_glow_col=(120, 235, 245),
        corner_col=(56, 217, 217, 235), lip_col=(3, 5, 11, 220)
    )
    make_chamfer_panel(
        "game_scorebug_plate.png", 512, 128, 16,
        top_col=(22, 36, 62, 248), bot_col=(9, 15, 29, 254),
        border_col=(88, 142, 204, 235), rim_glow_col=(255, 255, 255),
        corner_col=(245, 195, 45, 245), lip_col=(4, 7, 14, 235),
        outer_glow=(56, 189, 248, 52)
    )
    make_vs_badge("game_vs_badge.png", 160)
    make_ovr_shield("game_ovr_shield.png", 128, 148)
    make_progress_sprites()
    make_ribbon_banner("game_ribbon_banner.png", 512, 88)


if __name__ == "__main__":
    main()
