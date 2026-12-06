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


def make_matte_panel(filename, w, h, radius, top_col, bot_col, border_col, top_edge_col=None, shadow_alpha=95, border_w=1.5):
    """Opsi A (#3 + #5): Silky matte rounded stadium card with crisp 1px hairline border & zero sci-fi brackets."""
    S = 2
    W, H = w * S, h * S
    r = radius * S
    pad = 6 * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    if shadow_alpha > 0:
        sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(sh).rounded_rectangle([pad, pad + 3 * S, W - pad, H - pad + 3 * S], radius=r, fill=(0, 0, 0, shadow_alpha))
        sh = sh.filter(ImageFilter.GaussianBlur(radius=4 * S))
        img = Image.alpha_composite(img, sh)

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, top_col, bot_col, mask)
    img = Image.alpha_composite(img, body)

    if top_edge_col is not None:
        hl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(hl).line([(pad + r, pad + S), (W - pad - r, pad + S)], fill=top_edge_col, width=2 * S)
        hc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        hc.paste(hl, (0, 0), mask)
        img = Image.alpha_composite(img, hc)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=border_col, width=max(2, int(round(border_w * S))))
    img = Image.alpha_composite(img, bdr)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_tactile_matte_button(filename, w, h, radius, top_col, bot_col, lip_col, rim_col, top_hl_alpha=42):
    """Opsi A (#3 + #5 + #2): Bold modern rounded pill/rect tactile sports CTA button."""
    S = 2
    W, H = w * S, h * S
    r = radius * S
    pad_x = 5 * S
    pad_top = 4 * S
    lip_h = 5 * S
    pad_bot = 5 * S + lip_h

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    # Crisp subtle physical bottom depth lip (tactile game feel from #2, ultra-clean like #3/#5)
    lip = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(lip).rounded_rectangle([pad_x, pad_top + lip_h, W - pad_x, H - pad_bot + lip_h], radius=r, fill=lip_col)
    img = Image.alpha_composite(img, lip)

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad_x, pad_top, W - pad_x, H - pad_bot], radius=r, fill=255)
    face = draw_vertical_grad_masked(W, H, top_col, bot_col, mask)
    img = Image.alpha_composite(img, face)

    # Subtle matte top specular rim (no glossy 2010 plastic shine!)
    if top_hl_alpha > 0:
        hl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(hl).line([(pad_x + r, pad_top + 2 * S), (W - pad_x - r, pad_top + 2 * S)], fill=(255, 255, 255, top_hl_alpha), width=2 * S)
        hc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        hc.paste(hl, (0, 0), mask)
        img = Image.alpha_composite(img, hc)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad_x, pad_top, W - pad_x, H - pad_bot], radius=r, outline=rim_col, width=2 * S)
    img = Image.alpha_composite(img, bdr)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_pill(filename, w, h, top_col, bot_col, rim_col, border_w=1.5):
    S = 2
    W, H = w * S, h * S
    pad = 4 * S
    r = (H - pad * 2) // 2
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, top_col, bot_col, mask)
    img = Image.alpha_composite(img, body)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=rim_col, width=max(2, int(round(border_w * S))))
    img = Image.alpha_composite(img, bdr)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_floating_pill_dock(filename, w=512, h=128):
    """Signature #3 Floating Rounded Pill Bottom Navigation Dock (resolution-scaled)."""
    S = 2
    W, H = w * S, h * S
    sc = w / 512.0
    pad_x, pad_y = int(6 * sc * S), int(8 * sc * S)
    r = (H - pad_y * 2) // 2
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle([pad_x, pad_y + int(4 * sc * S), W - pad_x, H - pad_y + int(4 * sc * S)], radius=r, fill=(0, 0, 0, 175))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=5 * sc * S))
    img = Image.alpha_composite(img, sh)

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad_x, pad_y, W - pad_x, H - pad_y], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, (20, 28, 24, 248), (13, 19, 16, 252), mask)
    img = Image.alpha_composite(img, body)

    hl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(hl).line([(pad_x + r, pad_y + int(2 * sc * S)), (W - pad_x - r, pad_y + int(2 * sc * S))], fill=(255, 255, 255, 34), width=max(2, int(2 * sc * S)))
    hc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    hc.paste(hl, (0, 0), mask)
    img = Image.alpha_composite(img, hc)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad_x, pad_y, W - pad_x, H - pad_y], radius=r, outline=(44, 62, 53, 235), width=max(2, int(2 * sc * S)))
    img = Image.alpha_composite(img, bdr)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_dock_active_pill(filename, w=160, h=112):
    """Signature #3 Solid Electric Volt Lime Capsule for Active Bottom Dock Tab."""
    S = 2
    W, H = w * S, h * S
    sc = w / 160.0
    pad = int(6 * sc * S)
    r = (H - pad * 2) // 2
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, (194, 255, 36, 255), (168, 240, 14, 255), mask)
    img = Image.alpha_composite(img, body)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=(224, 255, 128, 210), width=max(2, int(2 * sc * S)))
    img = Image.alpha_composite(img, bdr)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_vs_badge(filename, size=160):
    """Signature #3 Bold Circular Matte-Black VS Medallion with Crisp Volt Lime Ring."""
    S = 2
    N = size * S
    sc = size / 160.0
    pad = int(12 * sc * S)
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))

    sh = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([pad, pad + int(4 * sc * S), N - pad, N - pad + int(4 * sc * S)], fill=(0, 0, 0, 160))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=6 * sc * S))
    img = Image.alpha_composite(img, sh)

    d = ImageDraw.Draw(img)
    d.ellipse([pad, pad, N - pad, N - pad], fill=(182, 255, 26, 255))

    in_pad = pad + int(6 * sc * S)
    d.ellipse([in_pad, in_pad, N - in_pad, N - in_pad], fill=(12, 18, 15, 255))

    in2 = in_pad + int(4 * sc * S)
    d.ellipse([in2, in2, N - in2, N - in2], outline=(48, 68, 56, 180), width=max(2, int(2 * sc * S)))

    img.resize((size, size), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({size}x{size})")


def make_ovr_shield(filename, w=128, h=148):
    """Clean Modern Stadium Crest Badge (Matte Charcoal + Crisp Brushed Gold/Lime Bezel)."""
    S = 2
    W, H = w * S, h * S
    sc = w / 128.0
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    def shield_pts(inset):
        x0, x1 = inset, W - inset
        y0, y1 = inset, H - inset
        ym = y0 + int((y1 - y0) * 0.66)
        cx = W // 2
        c = int(14 * sc * S)
        return [
            (x0 + c, y0),
            (x1 - c, y0),
            (x1, y0 + c),
            (x1, ym),
            (cx, y1),
            (x0, ym),
            (x0, y0 + c),
        ]

    mask_out = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask_out).polygon(shield_pts(int(8 * sc * S)), fill=255)
    gold_bezel = draw_vertical_grad_masked(W, H, (248, 206, 78, 255), (194, 134, 18, 255), mask_out)
    img = Image.alpha_composite(img, gold_bezel)

    mask_in = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask_in).polygon(shield_pts(int(13 * sc * S)), fill=255)
    core = draw_vertical_grad_masked(W, H, (24, 33, 29, 255), (11, 16, 14, 255), mask_in)
    img = Image.alpha_composite(img, core)

    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rectangle([0, 0, W, int(H * 0.36)], fill=(255, 255, 255, 16))
    sc_img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sc_img.paste(sh, (0, 0), mask_in)
    img = Image.alpha_composite(img, sc_img)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_ribbon_banner(filename, w=512, h=88):
    """Clean Editorial Pill/Rounded Header Strip (resolution-scaled)."""
    S = 2
    W, H = w * S, h * S
    sc = w / 512.0
    pad = int(5 * sc * S)
    r = int(18 * sc * S)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, (23, 33, 28, 246), (15, 22, 19, 252), mask)
    img = Image.alpha_composite(img, body)

    acc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ad = ImageDraw.Draw(acc)
    ax0, ax1 = int(10 * sc * S), int(16 * sc * S)
    ay = int(18 * sc * S)
    ar = max(2, int(3 * sc * S))
    ad.rounded_rectangle([pad + ax0, pad + ay, pad + ax1, H - pad - ay], radius=ar, fill=(182, 255, 26, 235))
    ad.rounded_rectangle([W - pad - ax1, pad + ay, W - pad - ax0, H - pad - ay], radius=ar, fill=(182, 255, 26, 235))
    img = Image.alpha_composite(img, acc)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=(46, 66, 56, 230), width=max(2, int(2 * sc * S)))
    img = Image.alpha_composite(img, bdr)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_progress_sprites():
    w, h = 128, 32
    S = 2
    W, H = w * S, h * S
    r = H // 2 - 2
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([2, 2, W - 2, H - 2], radius=r, fill=255)
    body = draw_vertical_grad_masked(W, H, (10, 15, 13, 248), (16, 24, 20, 248), mask)
    img = Image.alpha_composite(img, body)
    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([2, 2, W - 2, H - 2], radius=r, outline=(36, 52, 44, 190), width=2)
    img = Image.alpha_composite(img, bdr)
    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, "game_progress_track.png"))

    img2 = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    body2 = draw_vertical_grad_masked(W, H, (255, 255, 255, 255), (218, 228, 222, 255), mask)
    img2 = Image.alpha_composite(img2, body2)
    img2.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, "game_progress_fill.png"))

    rb = Image.new("RGBA", (256, 24), (0, 0, 0, 0))
    ImageDraw.Draw(rb).rounded_rectangle([2, 6, 254, 18], radius=6, fill=(255, 255, 255, 230))
    rb.save(os.path.join(OUT_DIR, "game_rarity_bar.png"))
    print("Generated progress & rarity sprites")


def make_minimal_tactical_pitch(filename="pitch_board_vertical.png", w=512, h=680):
    """Signature #3 + #5 Minimalist Matte Dark Tactical Pitch (2K resolution-scaled)."""
    S = 2
    W, H = w * S, h * S
    sc = w / 512.0
    r = int(26 * sc * S)
    pad = int(8 * sc * S)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)

    pitch = Image.new("RGBA", (W, H), (14, 24, 19, 255))
    pd = ImageDraw.Draw(pitch)
    stripes = 10
    sh = (H - pad * 2) / stripes
    for i in range(stripes):
        col = (16, 28, 22, 255) if i % 2 == 0 else (12, 21, 17, 255)
        y0 = int(pad + i * sh)
        y1 = int(pad + (i + 1) * sh) + 1
        pd.rectangle([pad, y0, W - pad, y1], fill=col)

    clipped = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    clipped.paste(pitch, (0, 0), mask)
    img = Image.alpha_composite(img, clipped)

    lines = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ld = ImageDraw.Draw(lines)
    lcol = (54, 82, 67, 190)
    lw = max(2, int(2 * sc * S))
    mx, my = int(28 * sc * S), int(28 * sc * S)
    px0, py0, px1, py1 = mx, my, W - mx, H - my
    pw, ph = px1 - px0, py1 - py0
    cx, cy = (px0 + px1) // 2, (py0 + py1) // 2

    ld.rounded_rectangle([px0, py0, px1, py1], radius=int(10 * sc * S), outline=lcol, width=lw)
    ld.line([(px0, cy), (px1, cy)], fill=lcol, width=lw)
    cr = int(pw * 0.17)
    ld.ellipse([cx - cr, cy - cr, cx + cr, cy + cr], outline=lcol, width=lw)
    spot = int(5 * sc * S)
    ld.ellipse([cx - spot, cy - spot, cx + spot, cy + spot], fill=(182, 255, 26, 175))

    box_w = int(pw * 0.56)
    box_h = int(ph * 0.14)
    six_w = int(pw * 0.28)
    six_h = int(ph * 0.055)
    ld.rectangle([cx - box_w // 2, py0, cx + box_w // 2, py0 + box_h], outline=lcol, width=lw)
    ld.rectangle([cx - six_w // 2, py0, cx + six_w // 2, py0 + six_h], outline=lcol, width=lw)
    ld.rectangle([cx - box_w // 2, py1 - box_h, cx + box_w // 2, py1], outline=lcol, width=lw)
    ld.rectangle([cx - six_w // 2, py1 - six_h, cx + six_w // 2, py1], outline=lcol, width=lw)

    ld.rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=(46, 68, 56, 225), width=lw)
    img = Image.alpha_composite(img, lines)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def make_pitch_token_card(filename, is_user=False, w=160, h=192):
    """Clean Matte Rounded Player Token for 4-3-3 Tactics Board (2K resolution-scaled)."""
    S = 2
    W, H = w * S, h * S
    sc = w / 160.0
    pad = int(8 * sc * S)
    r = int(22 * sc * S)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle([pad, pad + int(4 * sc * S), W - pad, H - pad + int(4 * sc * S)], radius=r, fill=(0, 0, 0, 145))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=4 * sc * S))
    img = Image.alpha_composite(img, sh)

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, fill=255)
    if is_user:
        body = draw_vertical_grad_masked(W, H, (30, 42, 24, 248), (15, 22, 14, 252), mask)
        bdr_col = (182, 255, 26, 255)
        bw = max(3, int(3 * sc * S))
    else:
        body = draw_vertical_grad_masked(W, H, (24, 34, 29, 242), (14, 20, 17, 248), mask)
        bdr_col = (54, 74, 64, 225)
        bw = max(2, int(2 * sc * S))
    img = Image.alpha_composite(img, body)

    bdr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(bdr).rounded_rectangle([pad, pad, W - pad, H - pad], radius=r, outline=bdr_col, width=bw)
    img = Image.alpha_composite(img, bdr)

    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    print(f"Generated {filename} ({w}x{h})")


def main():
    # 1. Opsi A 2K Retina Matte Rounded Panels (2x resolution + spritePixelsPerUnit=200 -> border: 76,76,76,76)
    make_matte_panel(
        "game_panel_obsidian.png", 512, 512, 44,
        top_col=(20, 28, 24, 244), bot_col=(15, 21, 18, 248),
        border_col=(40, 56, 48, 225), top_edge_col=(255, 255, 255, 22), shadow_alpha=85, border_w=3.0
    )
    make_matte_panel(
        "game_panel_elevated.png", 512, 512, 48,
        top_col=(26, 37, 32, 248), bot_col=(18, 26, 22, 252),
        border_col=(54, 74, 64, 235), top_edge_col=(255, 255, 255, 34), shadow_alpha=110, border_w=3.0
    )
    make_matte_panel(
        "game_panel_gold.png", 512, 512, 48,
        top_col=(36, 30, 18, 248), bot_col=(22, 18, 11, 252),
        border_col=(236, 182, 46, 235), top_edge_col=(255, 236, 160, 48), shadow_alpha=110, border_w=3.6
    )
    make_matte_panel(
        "game_panel_cyan_focus.png", 512, 512, 44,
        top_col=(24, 38, 22, 248), bot_col=(15, 24, 15, 252),
        border_col=(182, 255, 26, 245), top_edge_col=(218, 255, 130, 56), shadow_alpha=100, border_w=3.6
    )
    make_matte_panel(
        "game_panel_danger.png", 512, 512, 44,
        top_col=(42, 19, 22, 246), bot_col=(26, 12, 14, 252),
        border_col=(232, 74, 82, 235), top_edge_col=(255, 180, 185, 34), shadow_alpha=95, border_w=3.2
    )

    # Unify card_* & pill_hairline sprites at 2K Retina (256x256, spritePixelsPerUnit=200)
    make_matte_panel(
        "card_hairline.png", 256, 256, 32,
        top_col=(20, 28, 24, 242), bot_col=(15, 21, 18, 248),
        border_col=(42, 58, 50, 220), top_edge_col=(255, 255, 255, 20), shadow_alpha=45, border_w=2.8
    )
    make_matte_panel(
        "card_elevated.png", 256, 256, 36,
        top_col=(27, 38, 33, 248), bot_col=(19, 27, 23, 252),
        border_col=(56, 78, 67, 235), top_edge_col=(255, 255, 255, 30), shadow_alpha=65, border_w=2.8
    )
    make_matte_panel(
        "card_focus_cyan.png", 256, 256, 32,
        top_col=(24, 38, 22, 248), bot_col=(15, 24, 15, 252),
        border_col=(182, 255, 26, 245), top_edge_col=(218, 255, 130, 48), shadow_alpha=55, border_w=3.4
    )
    make_matte_panel(
        "pill_hairline.png", 256, 256, 36,
        top_col=(18, 26, 22, 246), bot_col=(13, 19, 16, 250),
        border_col=(52, 72, 62, 235), top_edge_col=(255, 255, 255, 22), shadow_alpha=24, border_w=2.8
    )

    # 2. Opsi A 2K Retina Tactile Rounded CTA Buttons (512x256, border: 72,64,72,64, PPU=200)
    make_tactile_matte_button(
        "game_btn_volt.png", 512, 256, 48,
        top_col=(196, 255, 42, 255), bot_col=(166, 238, 14, 255),
        lip_col=(112, 168, 6, 255), rim_col=(224, 255, 136, 225), top_hl_alpha=72
    )
    make_tactile_matte_button(
        "game_btn_gold.png", 512, 256, 48,
        top_col=(250, 212, 82, 255), bot_col=(226, 166, 24, 255),
        lip_col=(156, 104, 8, 255), rim_col=(255, 236, 168, 220), top_hl_alpha=64
    )
    make_tactile_matte_button(
        "game_btn_steel.png", 512, 256, 44,
        top_col=(34, 46, 40, 250), bot_col=(24, 33, 29, 252),
        lip_col=(12, 17, 15, 255), rim_col=(62, 82, 72, 225), top_hl_alpha=24
    )
    make_tactile_matte_button(
        "game_btn_danger.png", 512, 256, 44,
        top_col=(236, 74, 82, 255), bot_col=(196, 40, 50, 255),
        lip_col=(124, 20, 28, 255), rim_col=(252, 144, 150, 210), top_hl_alpha=42
    )

    # 3. 2K Retina HUD Bar, Floating Pill Dock, Active Volt Capsule, Scorebug, VS Medallion, OVR Shield, Tactical Pitch
    make_pill("game_pill_glass.png", 384, 128, (22, 31, 27, 244), (15, 22, 19, 250), (50, 68, 59, 230), border_w=3.0)
    make_floating_pill_dock("game_dock_bar.png", 1024, 256)
    make_dock_active_pill("game_dock_active_pill.png", 320, 224)
    make_matte_panel(
        "game_hud_bar.png", 1024, 296, 52,
        top_col=(21, 30, 26, 248), bot_col=(14, 20, 17, 252),
        border_col=(46, 64, 55, 235), top_edge_col=(255, 255, 255, 28), shadow_alpha=115, border_w=3.0
    )
    make_matte_panel(
        "game_scorebug_plate.png", 1024, 256, 48,
        top_col=(22, 32, 27, 250), bot_col=(13, 19, 16, 254),
        border_col=(58, 80, 69, 235), top_edge_col=(182, 255, 26, 85), shadow_alpha=120, border_w=3.0
    )
    make_vs_badge("game_vs_badge.png", 320)
    make_ovr_shield("game_ovr_shield.png", 256, 296)
    make_progress_sprites()
    make_ribbon_banner("game_ribbon_banner.png", 1024, 176)
    make_minimal_tactical_pitch("pitch_board_vertical.png", 1024, 1360)
    make_pitch_token_card("pitch_shield_token.png", is_user=False, w=320, h=384)
    make_pitch_token_card("pitch_shield_gold.png", is_user=True, w=320, h=384)


if __name__ == "__main__":
    main()
