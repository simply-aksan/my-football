"""
Pitch Legend v7.0 - AAA Studio-Illustrated Modular Character Layer Generator (Iteration 2 - Art Director Polish)
Matches avatar_player.png aesthetic:
- Heroic athletic bust proportions (+16% stronger head/shoulder framing, muscular deltoids & trapezius)
- Dramatic 3-tone sculpted athletic cel-shading (cheekbones, nasal bridge, brow ridge, forehead hair shadow, chin cast shadow)
- Realistic intense FC-style footballer eyes & lower-set athletic brows (zero anime roundness)
- Organic feathered hair silhouettes with curved multi-tone lock highlights (zero blocky hats)
- Natural tapered sideburns & textured beards + clean natural athletic mouths
- Crisp athletic jerseys with deltoid sleeve seams, clean V-collar, and properly clipped carbon-fiber mask
"""

import os
import math
import warnings
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

warnings.filterwarnings("ignore", category=DeprecationWarning)

PROJ_ROOT = r"c:\Users\Windows\Desktop\GAME\Football Career\PitchLegend"
OUT_DIR = os.path.join(PROJ_ROOT, "Assets", "Resources", "Avatar")
SHOWCASE_PATH = r"C:\Users\Windows\.gemini\antigravity\brain\cdbe979a-c24b-4e27-aa81-bd60f40254ac\scratch\character_v7_showcase.png"

S = 1024
OUT_S = 512

# Heroic Athletic Proportions matching avatar_player.png closely (on 1024x1024 canvas):
CX = 512.0
CROWN_Y = 148.0
BROW_Y = 368.0
EYE_Y = 408.0          # Tighter brow-to-eye gap for fierce masculine athlete charisma!
EYE_L_X = 426.0
EYE_R_X = 598.0
NOSE_TOP_Y = 398.0
NOSE_TIP_Y = 508.0
MOUTH_Y = 568.0
CHIN_Y = 648.0
EAR_Y = 442.0

L_INK = 22
L_DEEP = 70
L_SHAD = 120
L_BASE = 186
L_HIGH = 232
L_SPEC = 252


def make_canvas():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def save_layer(img, name):
    os.makedirs(OUT_DIR, exist_ok=True)
    final = img.resize((OUT_S, OUT_S), Image.Resampling.LANCZOS)
    final.save(os.path.join(OUT_DIR, f"{name}.png"), "PNG", optimize=True)


def gcol(lum, a=255):
    v = int(max(0, min(255, lum)))
    return (v, v, v, int(max(0, min(255, a))))


def poly_bezier(pts, steps=18):
    if len(pts) < 3:
        return pts
    out = []
    n = len(pts)
    for i in range(n - 1):
        p0 = pts[max(0, i - 1)]
        p1 = pts[i]
        p2 = pts[i + 1]
        p3 = pts[min(n - 1, i + 2)]
        for t_i in range(steps):
            t = t_i / float(steps)
            t2, t3 = t * t, t * t * t
            x = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x, y))
    out.append(pts[-1])
    return out


def draw_tapered_stroke(draw, pts, w_start, w_mid, w_end, color):
    if len(pts) < 2:
        return
    n = len(pts)
    for i in range(n - 1):
        t = i / float(max(1, n - 1))
        r = ((w_start + (w_mid - w_start) * (t * 2.0)) if t < 0.5 else (w_mid + (w_end - w_mid) * ((t - 0.5) * 2.0))) * 0.5
        x0, y0 = pts[i]
        x1, y1 = pts[i + 1]
        draw.line([(x0, y0), (x1, y1)], fill=color, width=max(1, int(round(r * 2))))
        if r >= 1.5:
            draw.ellipse([x0 - r, y0 - r, x0 + r, y0 + r], fill=color)
    xn, yn = pts[-1]
    rn = w_end * 0.5
    if rn >= 1.5:
        draw.ellipse([xn - rn, yn - rn, xn + rn, yn + rn], fill=color)


def add_comic_outline(img, thickness=5, ink_val=L_INK):
    arr = np.array(img)
    alpha = Image.fromarray(arr[:, :, 3])
    dilated = alpha.filter(ImageFilter.MaxFilter(size=thickness * 2 + 1)).filter(ImageFilter.GaussianBlur(radius=0.8))
    out_arr = np.zeros_like(arr)
    out_arr[:, :, 0:3] = ink_val
    out_arr[:, :, 3] = np.array(dilated)
    base = Image.fromarray(out_arr)
    base.alpha_composite(img)
    return base


def blur_layer(img, radius):
    return img.filter(ImageFilter.GaussianBlur(radius=radius))


def clip_to_alpha(layer, mask_alpha_img):
    la = np.array(layer)
    ma = np.array(mask_alpha_img).astype(np.float32) / 255.0
    la[:, :, 3] = np.clip(la[:, :, 3].astype(np.float32) * ma, 0, 255).astype(np.uint8)
    return Image.fromarray(la)


def draw_feathered_lock(draw, root, mid, tip, width, lum, hi_lum=None):
    """Draws an organic pointed hair lock polygon instead of blocky tubes."""
    dx = tip[0] - root[0]
    dy = tip[1] - root[1]
    length = max(1.0, math.hypot(dx, dy))
    nx, ny = -dy / length, dx / length
    pts = poly_bezier([
        (root[0] - nx * width * 0.5, root[1] - ny * width * 0.5),
        (mid[0] - nx * width * 0.62, mid[1] - ny * width * 0.62),
        tip,
        (mid[0] + nx * width * 0.52, mid[1] + ny * width * 0.52),
        (root[0] + nx * width * 0.5, root[1] + ny * width * 0.5),
        (root[0] - nx * width * 0.5, root[1] - ny * width * 0.5),
    ], 10)
    draw.polygon(pts, fill=gcol(lum))
    if hi_lum is not None:
        h_pts = poly_bezier([
            (root[0] - nx * width * 0.12, root[1] - ny * width * 0.12),
            (mid[0] - nx * width * 0.18, mid[1] - ny * width * 0.18),
            ((mid[0] + tip[0]) * 0.5, (mid[1] + tip[1]) * 0.5),
        ], 8)
        draw_tapered_stroke(draw, h_pts, max(3, width * 0.18), max(4, width * 0.24), 2, gcol(hi_lum, 200))
    # Subtle internal dark divider stroke along right edge
    edge = poly_bezier([(root[0] + nx * width * 0.45, root[1] + ny * width * 0.45), (mid[0] + nx * width * 0.48, mid[1] + ny * width * 0.48), tip], 8)
    draw_tapered_stroke(draw, edge, 3, 4, 2, gcol(L_INK, 180))


# =============================================================================
# 1. CINEMATIC STADIUM BACKDROPS (bg_club, bg_intl, bg_gala, bg_manager)
# =============================================================================
def generate_backdrops():
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx - CX) / (S * 0.5)
    ny = (yy - S * 0.46) / (S * 0.5)
    r = np.sqrt(nx * nx + ny * ny)

    specs = [
        ("bg_club",    (14, 28, 46), (5, 10, 18), (56, 224, 240), (16, 185, 129)),
        ("bg_intl",    (14, 24, 48), (5, 9, 18),  (250, 204, 21), (56, 189, 248)),
        ("bg_gala",    (30, 22, 10), (7, 5, 3),   (248, 194, 58), (255, 232, 148)),
        ("bg_manager", (18, 24, 36), (6, 9, 14),  (148, 178, 212),(56, 189, 248)),
    ]

    for name, top_c, bot_c, glow_a, glow_b in specs:
        ty = np.clip(yy / S, 0, 1)
        rgb = np.zeros((S, S, 4), dtype=np.float32)
        for ch in range(3):
            rgb[:, :, ch] = top_c[ch] * (1 - ty) + bot_c[ch] * ty

        # Crisp portal frame like avatar_player.png (dark outer frame + glowing inner stadium arena!)
        in_portal = np.clip((0.90 - r) * 14.0, 0.0, 1.0)
        rim_edge = np.exp(-((r - 0.89) ** 2) / 0.0012) * 0.55
        # Soft back-lighting silhouette glow directly behind head/shoulders
        head_glow = np.exp(-(((xx - CX) / 260.0) ** 2 + ((yy - 430.0) / 310.0) ** 2)) * 0.48
        # Diagonal light beams from top floodlights
        beam_l = np.exp(-(((xx - 190 - (yy - 240) * 0.42) / 95.0) ** 2)) * np.clip(1.0 - yy / 900.0, 0, 1) * 0.14
        beam_r = np.exp(-(((xx - 834 + (yy - 240) * 0.42) / 95.0) ** 2)) * np.clip(1.0 - yy / 900.0, 0, 1) * 0.14

        for ch in range(3):
            arena = rgb[:, :, ch] + glow_a[ch] * (head_glow + beam_l + beam_r) + glow_b[ch] * rim_edge
            outer = bot_c[ch] * 0.72 + glow_a[ch] * (rim_edge * 0.45)
            rgb[:, :, ch] = outer * (1 - in_portal) + arena * in_portal

        # Crisp twin stadium floodlight bank clusters
        for lx, ly, lr, li in [
            (182, 412, 26, 0.42), (218, 418, 20, 0.36), (248, 424, 15, 0.28),
            (842, 412, 26, 0.42), (806, 418, 20, 0.36), (776, 424, 15, 0.28),
        ]:
            d2 = ((xx - lx) ** 2 + (yy - ly) ** 2) / (lr * lr)
            w = np.exp(-d2) * li * in_portal
            for ch in range(3):
                rgb[:, :, ch] += (235 * 0.65 + glow_a[ch] * 0.35) * w

        if name == "bg_gala":
            rng = np.random.default_rng(99)
            for _ in range(70):
                sx, sy, sr = rng.uniform(90, S - 90), rng.uniform(70, S - 140), rng.uniform(2.5, 9.5)
                sp = np.exp(-(((xx - sx) ** 2 + (yy - sy) ** 2) / (sr * sr))) * rng.uniform(0.25, 0.65) * in_portal
                rgb[:, :, 0] += 255 * sp
                rgb[:, :, 1] += 218 * sp
                rgb[:, :, 2] += 112 * sp

        rgb[:, :, 3] = 255.0
        save_layer(Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)), name)


# =============================================================================
# 2. SCULPTED ATHLETIC HEAD, JAWLINE, EARS & MUSCULAR NECK (face_0..5)
# =============================================================================
def get_face_polygon(shape_idx):
    # Heroic +14% wider/taller athletic proportions matching avatar_player.png
    params = [
        (146, 182, 178, 56, 650, 558),  # 0: Athletic Oval (avatar_player classic)
        (162, 184, 180, 74, 652, 568),  # 1: Chiseled Square Jaw
        (132, 176, 174, 44, 656, 552),  # 2: Sharp V-Taper
        (152, 188, 178, 60, 638, 550),  # 3: Youthful Compact
        (172, 194, 186, 78, 654, 570),  # 4: Broad Powerhouse
        (138, 190, 178, 50, 652, 556),  # 5: Sculpted High-Cheekbone
    ][shape_idx]
    jw, cw, tw, chw, cy, jy = params

    right_pts = [
        (CX, CROWN_Y),
        (CX + tw * 0.64, CROWN_Y + 18),
        (CX + tw * 0.99, CROWN_Y + 96),
        (CX + tw, 355),
        (CX + cw, 438),
        (CX + jw, jy),
        (CX + chw, cy - 18),
        (CX, cy),
    ]
    left_pts = [(CX - (x - CX), y) for (x, y) in reversed(right_pts[1:-1])]
    return poly_bezier(right_pts + left_pts + [right_pts[0]], steps=16), params


def generate_faces():
    for idx in range(6):
        pts, (jw, cw, tw, chw, cy, jy) = get_face_polygon(idx)
        canvas = make_canvas()

        # --- A. MUSCULAR ATHLETIC NECK & TRAPEZIUS ---
        neck_layer = make_canvas()
        nd = ImageDraw.Draw(neck_layer)
        neck_w = 104 if idx in (1, 4) else (90 if idx == 2 else 98)
        trap_w = 278 if idx in (1, 4) else 256
        neck_poly = poly_bezier([
            (CX - neck_w, 556),
            (CX - neck_w - 6, 654),
            (CX - neck_w - 42, 704),
            (CX - trap_w, 766),
            (CX - trap_w - 60, 880),
            (CX + trap_w + 60, 880),
            (CX + trap_w, 766),
            (CX + neck_w + 42, 704),
            (CX + neck_w + 6, 654),
            (CX + neck_w, 556),
            (CX - neck_w, 556),
        ], steps=12)
        nd.polygon(neck_poly, fill=gcol(L_BASE))
        neck_mask = neck_layer.split()[3]

        n_sh = make_canvas()
        nsd = ImageDraw.Draw(n_sh)
        # Dramatic left-to-right cylindrical lighting + deep clavicle shadows
        nsd.rectangle([CX + neck_w * 0.28, 560, CX + trap_w + 60, 880], fill=gcol(L_SHAD, 195))
        nsd.rectangle([CX - trap_w - 60, 560, CX - neck_w * 0.42, 880], fill=gcol(L_SHAD, 130))
        nsd.ellipse([CX - 38, 636, CX + 22, 772], fill=gcol(L_HIGH, 175))
        draw_tapered_stroke(nsd, [(CX - neck_w + 8, 636), (CX - 36, 738)], 18, 22, 10, gcol(L_SHAD, 185))
        draw_tapered_stroke(nsd, [(CX + neck_w - 8, 636), (CX + 36, 738)], 20, 24, 12, gcol(L_DEEP, 200))
        # Dramatic V-shaped chin shadow cast onto throat (signature avatar_player look!)
        nsd.polygon([
            (CX - jw * 0.78, cy - 28),
            (CX + jw * 0.78, cy - 28),
            (CX + jw * 0.56, cy + 48),
            (CX, cy + 78),
            (CX - jw * 0.56, cy + 48),
        ], fill=gcol(L_DEEP, 225))
        n_sh = blur_layer(n_sh, 10)
        neck_layer.alpha_composite(clip_to_alpha(n_sh, neck_mask))

        # Crisp ink contours & athletic neck tendons
        nid = ImageDraw.Draw(neck_layer)
        draw_tapered_stroke(nid, [(CX - neck_w, 575), (CX - neck_w - 5, 654), (CX - neck_w - 42, 708)], 6, 7, 4, gcol(L_INK))
        draw_tapered_stroke(nid, [(CX + neck_w, 575), (CX + neck_w + 5, 654), (CX + neck_w + 42, 708)], 6, 7, 4, gcol(L_INK))
        draw_tapered_stroke(nid, [(CX - neck_w + 18, 656), (CX - 38, 732)], 4, 5, 2, gcol(L_DEEP, 195))
        draw_tapered_stroke(nid, [(CX + neck_w - 18, 656), (CX + 38, 732)], 4, 5, 2, gcol(L_DEEP, 210))
        canvas.alpha_composite(neck_layer)

        # --- B. EARS ---
        ear_offset = cw - 8
        for side in (-1, 1):
            ear_l = make_canvas()
            ed = ImageDraw.Draw(ear_l)
            ex = CX + side * ear_offset
            ear_pts = poly_bezier([
                (ex - side * 10, EAR_Y - 54),
                (ex + side * 26, EAR_Y - 46),
                (ex + side * 34, EAR_Y - 8),
                (ex + side * 24, EAR_Y + 46),
                (ex + side * 4, EAR_Y + 66),
                (ex - side * 14, EAR_Y + 46),
                (ex - side * 10, EAR_Y - 54),
            ], 10)
            ed.polygon(ear_pts, fill=gcol(L_SHAD if side > 0 else L_BASE))
            ed.ellipse([ex + side * 2 - 12, EAR_Y - 24, ex + side * 2 + 12, EAR_Y + 28], fill=gcol(L_DEEP, 185))
            draw_tapered_stroke(ed, [(ex + side * 18, EAR_Y - 36), (ex + side * 24, EAR_Y + 2), (ex + side * 15, EAR_Y + 40)], 6, 7, 4, gcol(L_HIGH, 165))
            draw_tapered_stroke(ed, [(ex + side * 8, EAR_Y - 32), (ex + side * 15, EAR_Y - 2), (ex + side * 4, EAR_Y + 30)], 3, 5, 3, gcol(L_INK, 215))
            ear_l = add_comic_outline(ear_l, thickness=4, ink_val=L_INK)
            canvas.alpha_composite(ear_l)

        # --- C. SCULPTED 3-TONE CEL-SHADED FACE (avatar_player.png lighting!) ---
        head_base = make_canvas()
        ImageDraw.Draw(head_base).polygon(pts, fill=gcol(L_BASE))
        head_mask = head_base.split()[3]

        shade = make_canvas()
        sd = ImageDraw.Draw(shade)
        # Sculpted temple & jaw side-planes (both sides slightly contoured, stronger shadow on right for 3D depth!)
        sd.polygon([
            (CX + tw * 0.42, CROWN_Y), (CX + cw + 30, 320), (CX + cw + 30, 575),
            (CX + chw * 0.62, cy + 12), (CX + jw * 0.56, jy - 8),
            (CX + cw * 0.62, 444), (CX + tw * 0.54, 332),
        ], fill=gcol(L_SHAD, 200))
        sd.polygon([
            (CX - tw - 20, 320), (CX - tw * 0.62, 344), (CX - cw * 0.68, 448),
            (CX - jw * 0.64, jy), (CX - chw * 0.62, cy + 12), (CX - cw - 20, 575),
        ], fill=gcol(L_SHAD, 155))
        # Hollow chiseled cheekbone planes
        sd.polygon([(CX - cw * 0.88, 466), (CX - jw * 0.52, 524), (CX - jw * 0.84, 560), (CX - cw * 0.96, 514)], fill=gcol(L_DEEP, 145))
        sd.polygon([(CX + cw * 0.88, 466), (CX + jw * 0.48, 524), (CX + jw * 0.84, 560), (CX + cw * 0.96, 514)], fill=gcol(L_DEEP, 185))
        # Deep athletic eye-socket / brow-ridge shadow
        sd.ellipse([EYE_L_X - 66, EYE_Y - 46, EYE_L_X + 58, EYE_Y + 34], fill=gcol(L_SHAD, 155))
        sd.ellipse([EYE_R_X - 58, EYE_Y - 46, EYE_R_X + 66, EYE_Y + 34], fill=gcol(L_DEEP, 165))
        # Subtle under-hairline ambient shadow across upper forehead
        sd.ellipse([CX - 165, 224, CX + 165, 294], fill=gcol(L_SHAD, 140))
        # Under-chin rim shadow
        sd.ellipse([CX - chw * 1.1, cy - 34, CX + chw * 1.1, cy + 14], fill=gcol(L_DEEP, 145))

        # Sculpted athletic highlight planes (forehead center, zygomatic cheekbones, upper philtrum, chin!)
        sd.ellipse([CX - 92, 266, CX + 76, 354], fill=gcol(L_HIGH, 200))
        sd.ellipse([EYE_L_X - 52, 444, EYE_L_X + 34, 498], fill=gcol(L_HIGH, 195))
        sd.ellipse([EYE_R_X - 30, 446, EYE_R_X + 46, 498], fill=gcol(L_HIGH, 150))
        sd.ellipse([CX - 38, cy - 56, CX + 32, cy - 18], fill=gcol(L_HIGH, 185))
        # Crisp studio rim light hugging both temples/jaw edges!
        draw_tapered_stroke(sd, [(CX - tw + 7, 330), (CX - cw + 9, 442), (CX - jw + 9, jy - 6)], 11, 15, 8, gcol(L_SPEC, 165))
        draw_tapered_stroke(sd, [(CX + tw - 7, 330), (CX + cw - 9, 442), (CX + jw - 9, jy - 6)], 10, 14, 7, gcol(L_SPEC, 145))

        shade = blur_layer(shade, 14)
        head_base.alpha_composite(clip_to_alpha(shade, head_mask))

        # Intense glabella brow furrow + subtle cheekbone ink accents
        fld = ImageDraw.Draw(head_base)
        draw_tapered_stroke(fld, [(CX - 13, 372), (CX - 10, 398)], 4, 5, 2, gcol(L_DEEP, 185))
        draw_tapered_stroke(fld, [(CX + 13, 372), (CX + 10, 398)], 4, 5, 2, gcol(L_DEEP, 185))
        draw_tapered_stroke(fld, [(CX - 22, cy - 42), (CX, cy - 37), (CX + 22, cy - 42)], 2, 4, 2, gcol(L_DEEP, 145))

        head_base = add_comic_outline(head_base, thickness=5, ink_val=L_INK)
        canvas.alpha_composite(head_base)
        save_layer(canvas, f"face_{idx}")


# =============================================================================
# 3. REALISTIC INTENSE ATHLETE EYES (eyes_base_0..5, eyes_iris_0..5, eyes_spec_0..5)
# =============================================================================
def generate_eyes():
    # Sharper, realistic athletic horizontal eye shapes (less cartoony/round!)
    eye_specs = [
        (39, 14.5, 3.0, 0.28, 0.78),  # 0: Determined Classic (avatar_player intense gaze!)
        (41, 11.5, 5.5, 0.38, 0.68),  # 1: Fierce Predator
        (38, 18.0, 0.5, 0.16, 0.88),  # 2: Expressive Wonderkid
        (40, 13.5, 4.5, 0.28, 0.76),  # 3: Almond Maestro
        (36, 13.0, -1.0, 0.34, 0.74), # 4: Deep-Set Stoic
        (40, 12.5, 2.5, 0.42, 0.72),  # 5: Hooded Confident
    ]

    for idx, (rx, ry, tilt, lid_drop, low_c) in enumerate(eye_specs):
        base_img, iris_img, spec_img = make_canvas(), make_canvas(), make_canvas()
        bd, spd = ImageDraw.Draw(base_img), ImageDraw.Draw(spec_img)

        for side in (-1, 1):
            ex = EYE_L_X if side == -1 else EYE_R_X
            ey = EYE_Y
            outer_dy = -math.tan(math.radians(tilt)) * rx
            inner_dy = 4.5

            top_curve = poly_bezier([
                (ex - side * rx, ey + inner_dy),
                (ex - side * rx * 0.40, ey - ry * (1.0 - lid_drop * 0.42)),
                (ex + side * rx * 0.20, ey - ry * (1.02 - lid_drop * 0.48)),
                (ex + side * rx, ey + outer_dy),
            ], 12)
            bot_curve = poly_bezier([
                (ex + side * rx, ey + outer_dy),
                (ex + side * rx * 0.25, ey + ry * low_c),
                (ex - side * rx * 0.45, ey + ry * low_c * 0.86),
                (ex - side * rx, ey + inner_dy),
            ], 12)
            eye_poly = top_curve + bot_curve

            sc = make_canvas()
            ImageDraw.Draw(sc).polygon(eye_poly, fill=(238, 242, 248, 255))
            sc_mask = sc.split()[3]
            sh = make_canvas()
            shd = ImageDraw.Draw(sh)
            shd.rectangle([ex - rx - 6, ey - ry - 6, ex + rx + 6, ey - ry * 0.05], fill=(155, 165, 185, 175))
            shd.ellipse([ex - side * (rx - 4) - 7, ey + inner_dy - 5, ex - side * (rx - 4) + 7, ey + inner_dy + 5], fill=(204, 134, 128, 155))
            sc.alpha_composite(clip_to_alpha(blur_layer(sh, 5), sc_mask))
            base_img.alpha_composite(sc)

            # Iris clipped strictly inside sclera (slightly hooded at top for intense athletic gaze!)
            ir = min(ry * 1.08, 15.2)
            icx = ex + side * 1.0
            icy = ey - 1.5
            single_iris = make_canvas()
            sid = ImageDraw.Draw(single_iris)
            sid.ellipse([icx - ir - 1.5, icy - ir - 1.5, icx + ir + 1.5, icy + ir + 1.5], fill=gcol(L_DEEP))
            sid.ellipse([icx - ir + 2.0, icy - ir + 2.0, icx + ir - 2.0, icy + ir - 2.0], fill=gcol(L_BASE))
            sid.ellipse([icx - ir * 0.62, icy + ir * 0.08, icx + ir * 0.62, icy + ir * 0.86], fill=gcol(L_HIGH, 225))
            sid.ellipse([icx - ir, icy - ir, icx + ir, icy - ir * 0.05], fill=gcol(L_SHAD, 175))
            pr = ir * 0.48
            sid.ellipse([icx - pr, icy - pr, icx + pr, icy + pr], fill=gcol(L_INK))
            iris_img.alpha_composite(clip_to_alpha(single_iris, sc_mask))

            # Bold masculine upper lash line + crease + crisp lower lid shadow
            draw_tapered_stroke(bd, top_curve, 5, 11, 7, (16, 13, 20, 255))
            draw_tapered_stroke(bd, bot_curve, 2, 4, 2, (38, 28, 34, 195))
            crease = [(x, y - (9 if idx != 5 else 5)) for (x, y) in top_curve[4:-3]]
            draw_tapered_stroke(bd, crease, 2, 4, 2, (34, 22, 26, 170))
            # Lower under-eye bag/contour hint
            under = [(x, y + 11) for (x, y) in bot_curve[5:-5]]
            draw_tapered_stroke(bd, under, 1, 3, 1, (54, 34, 34, 85))

            # Crisp white catchlights + re-stamped top lash line over iris
            spd.ellipse([icx - 8.5, icy - 7.5, icx - 1.8, icy - 0.8], fill=(255, 255, 255, 245))
            spd.ellipse([icx + 3.5, icy + 3.0, icx + 7.5, icy + 7.0], fill=(255, 255, 255, 170))
            draw_tapered_stroke(spd, top_curve, 5, 11, 7, (16, 13, 20, 255))

        save_layer(base_img, f"eyes_base_{idx}")
        save_layer(iris_img, f"eyes_iris_{idx}")
        save_layer(spec_img, f"eyes_spec_{idx}")


# =============================================================================
# 4. FIERCE ATHLETIC EYEBROWS (brow_0..5 — lower-set intense look!)
# =============================================================================
def generate_eyebrows():
    for idx in range(6):
        img = make_canvas()
        d = ImageDraw.Draw(img)
        for side in (-1, 1):
            ix = CX + side * 28
            mx = CX + side * 90
            ox = CX + side * 134
            if idx == 0:    # Determined Athletic (avatar_player!)
                pts = poly_bezier([(ix, BROW_Y + 12), (mx, BROW_Y - 2), (ox, BROW_Y + 6)], 12)
                w = (18, 20, 8)
            elif idx == 1:  # Razor Slit
                pts = poly_bezier([(ix, BROW_Y + 13), (mx, BROW_Y - 4), (ox, BROW_Y + 4)], 12)
                w = (19, 21, 8)
            elif idx == 2:  # Fierce Angled Arch
                pts = poly_bezier([(ix, BROW_Y + 16), (mx, BROW_Y - 9), (ox, BROW_Y + 2)], 12)
                w = (19, 22, 8)
            elif idx == 3:  # Thick Powerhouse
                pts = poly_bezier([(ix - side * 5, BROW_Y + 10), (mx, BROW_Y - 3), (ox + side * 4, BROW_Y + 6)], 12)
                w = (24, 27, 12)
            elif idx == 4:  # Sharp Flat Focused
                pts = poly_bezier([(ix, BROW_Y + 9), (mx, BROW_Y + 4), (ox, BROW_Y + 2)], 12)
                w = (17, 18, 8)
            else:           # Double Slit Street Flair
                pts = poly_bezier([(ix, BROW_Y + 13), (mx, BROW_Y - 4), (ox, BROW_Y + 4)], 12)
                w = (19, 22, 8)

            draw_tapered_stroke(d, pts, w[0], w[1], w[2], gcol(L_SHAD))
            draw_tapered_stroke(d, pts[2:-2], w[0] * 0.45, w[1] * 0.52, w[2] * 0.4, gcol(L_BASE, 205))
            draw_tapered_stroke(d, [(x, y + 5) for (x, y) in pts], 5, 6, 3, gcol(L_INK, 230))

            if side == 1 and idx in (1, 5):
                arr = np.array(img)
                cut = Image.new("L", (S, S), 255)
                cd = ImageDraw.Draw(cut)
                cd.line([(CX + 100, BROW_Y - 22), (CX + 108, BROW_Y + 26)], fill=0, width=10)
                if idx == 5:
                    cd.line([(CX + 116, BROW_Y - 18), (CX + 123, BROW_Y + 26)], fill=0, width=8)
                arr[:, :, 3] = np.minimum(arr[:, :, 3], np.array(cut))
                img = Image.fromarray(arr)
                d = ImageDraw.Draw(img)

        save_layer(img, f"brow_{idx}")


# =============================================================================
# 5. SCULPTED ATHLETIC NOSES (nose_0..4 — stronger comic shadow & bridge!)
# =============================================================================
def generate_noses():
    specs = [
        (16, 36, 510, 10),  # 0: Classic Straight
        (12, 31, 516, 8),   # 1: Sharp Aquiline
        (21, 46, 508, 13),  # 2: Broad Athletic
        (13, 30, 502, 9),   # 3: Compact Refined
        (18, 41, 514, 11),  # 4: Strong Sculpted
    ]
    for idx, (bw, ww, ty, hw) in enumerate(specs):
        img = make_canvas()
        sh = make_canvas()
        sd = ImageDraw.Draw(sh)
        # Sculpted shadow down right nasal wall & under tip
        sd.polygon([
            (CX + 3, NOSE_TOP_Y - 4), (CX + bw + 15, ty - 28), (CX + ww + 8, ty + 4),
            (CX + 5, ty + 20), (CX - ww * 0.72, ty + 12), (CX - bw * 0.35, ty - 4),
        ], fill=gcol(L_SHAD, 190))
        sd.polygon([(CX - bw - 8, NOSE_TOP_Y + 8), (CX - bw - 2, ty - 22), (CX - ww - 4, ty + 2), (CX - bw * 0.6, ty - 4)], fill=gcol(L_SHAD, 110))
        # Crisp bright nasal ridge highlight
        draw_tapered_stroke(sd, [(CX - 2, NOSE_TOP_Y + 4), (CX - 3, ty - 14), (CX, ty - 3)], hw, hw + 4, hw + 6, gcol(L_HIGH, 235))
        sd.ellipse([CX - hw - 3, ty - 16, CX + hw + 2, ty + 3], fill=gcol(L_SPEC, 195))
        img.alpha_composite(blur_layer(sh, 6))

        ink = make_canvas()
        id_d = ImageDraw.Draw(ink)
        draw_tapered_stroke(id_d, [(CX + bw * 0.9, NOSE_TOP_Y + 14), (CX + bw * 1.15, ty - 20)], 3, 5, 2, gcol(L_DEEP, 175))
        draw_tapered_stroke(id_d, [(CX - ww, ty - 14), (CX - ww - 4, ty + 3), (CX - ww * 0.45, ty + 11)], 3, 5, 3, gcol(L_INK, 215))
        draw_tapered_stroke(id_d, [(CX + ww, ty - 14), (CX + ww + 4, ty + 3), (CX + ww * 0.45, ty + 11)], 3, 5, 3, gcol(L_INK, 235))
        draw_tapered_stroke(id_d, [(CX - ww * 0.52, ty + 9), (CX, ty + 18), (CX + ww * 0.52, ty + 9)], 4, 6, 4, gcol(L_INK, 240))
        id_d.ellipse([CX - ww * 0.68, ty + 1, CX - ww * 0.24, ty + 11], fill=gcol(L_INK, 245))
        id_d.ellipse([CX + ww * 0.24, ty + 1, CX + ww * 0.68, ty + 11], fill=gcol(L_INK, 245))
        img.alpha_composite(ink)
        save_layer(img, f"nose_{idx}")


# =============================================================================
# 6. NATURAL ATHLETIC MOUTHS (mouth_0..5 — zero dark lipstick!)
# =============================================================================
def generate_mouths():
    for idx in range(6):
        img = make_canvas()
        d = ImageDraw.Draw(img)
        my = MOUTH_Y

        if idx == 0:  # Focused Serious (avatar_player.png exact style!)
            line = poly_bezier([(CX - 48, my + 3), (CX - 18, my - 2), (CX, my + 1), (CX + 18, my - 2), (CX + 48, my + 3)], 10)
            sh = make_canvas(); sd = ImageDraw.Draw(sh)
            sd.polygon([(CX - 44, my + 2), (CX - 14, my - 11), (CX, my - 7), (CX + 14, my - 11), (CX + 44, my + 2)], fill=(96, 56, 52, 85))
            sd.ellipse([CX - 34, my + 3, CX + 34, my + 18], fill=(120, 74, 68, 65))
            sd.ellipse([CX - 20, my + 6, CX + 20, my + 13], fill=(255, 236, 228, 85))
            img.alpha_composite(blur_layer(sh, 3))
            draw_tapered_stroke(d, line, 4, 6, 4, (26, 16, 20, 235))
            draw_tapered_stroke(d, [(CX - 24, my + 20), (CX, my + 23), (CX + 24, my + 20)], 2, 4, 2, (34, 20, 22, 165))

        elif idx == 1:  # Confident Smirk
            line = poly_bezier([(CX - 44, my + 6), (CX - 8, my + 4), (CX + 24, my - 1), (CX + 52, my - 10)], 12)
            sh = make_canvas(); sd = ImageDraw.Draw(sh)
            sd.ellipse([CX - 32, my - 5, CX + 40, my + 15], fill=(108, 66, 62, 68))
            img.alpha_composite(blur_layer(sh, 3))
            draw_tapered_stroke(d, line, 4, 6, 4, (26, 16, 20, 240))
            draw_tapered_stroke(d, [(CX + 55, my - 16), (CX + 59, my - 3)], 3, 4, 2, (34, 20, 22, 175))
            draw_tapered_stroke(d, [(CX - 18, my + 18), (CX + 16, my + 16)], 2, 4, 2, (34, 20, 22, 145))

        elif idx == 2:  # Victory Grin (clean crisp white teeth, subtle outline!)
            top_l = poly_bezier([(CX - 54, my - 4), (CX - 20, my - 10), (CX, my - 8), (CX + 20, my - 10), (CX + 54, my - 4)], 10)
            bot_l = poly_bezier([(CX + 54, my - 4), (CX + 26, my + 18), (CX, my + 21), (CX - 26, my + 18), (CX - 54, my - 4)], 10)
            d.polygon(top_l + bot_l, fill=(246, 248, 252, 255))
            d.line([(CX - 40, my + 4), (CX + 40, my + 4)], fill=(190, 198, 212, 120), width=2)
            draw_tapered_stroke(d, top_l, 3, 5, 3, (32, 20, 24, 225))
            draw_tapered_stroke(d, bot_l, 2, 4, 2, (48, 30, 32, 195))
            draw_tapered_stroke(d, [(CX - 22, my + 29), (CX, my + 32), (CX + 22, my + 29)], 2, 3, 2, (36, 22, 24, 145))

        elif idx == 3:  # Intense Grit
            top_l = poly_bezier([(CX - 50, my + 1), (CX - 18, my - 7), (CX, my - 6), (CX + 18, my - 7), (CX + 50, my + 1)], 10)
            bot_l = poly_bezier([(CX + 50, my + 1), (CX + 22, my + 12), (CX, my + 13), (CX - 22, my + 12), (CX - 50, my + 1)], 10)
            d.polygon(top_l + bot_l, fill=(242, 244, 248, 255))
            d.line([(CX - 42, my + 3), (CX + 42, my + 3)], fill=(160, 166, 178, 165), width=2)
            draw_tapered_stroke(d, top_l, 3, 5, 3, (28, 18, 22, 230))
            draw_tapered_stroke(d, bot_l, 2, 4, 2, (42, 26, 28, 200))

        elif idx == 4:  # Calm Stoic
            line = poly_bezier([(CX - 40, my + 2), (CX, my + 2), (CX + 40, my + 2)], 10)
            sh = make_canvas(); sd = ImageDraw.Draw(sh)
            sd.ellipse([CX - 30, my - 6, CX + 30, my + 14], fill=(104, 64, 60, 65))
            img.alpha_composite(blur_layer(sh, 3))
            draw_tapered_stroke(d, line, 4, 5, 4, (28, 18, 22, 230))
            draw_tapered_stroke(d, [(CX - 16, my + 17), (CX + 16, my + 17)], 2, 3, 2, (36, 22, 24, 130))

        else:  # 5: Cheeky Half-Smile
            line = poly_bezier([(CX - 48, my - 2), (CX - 18, my + 7), (CX, my + 9), (CX + 18, my + 7), (CX + 48, my - 2)], 12)
            sh = make_canvas(); sd = ImageDraw.Draw(sh)
            sd.ellipse([CX - 34, my - 3, CX + 34, my + 19], fill=(115, 70, 66, 68))
            img.alpha_composite(blur_layer(sh, 3))
            draw_tapered_stroke(d, line, 4, 6, 4, (28, 18, 22, 235))
            draw_tapered_stroke(d, [(CX - 20, my + 23), (CX, my + 26), (CX + 20, my + 23)], 2, 4, 2, (36, 22, 24, 145))

        save_layer(img, f"mouth_{idx}")


# =============================================================================
# 7. 16 ORGANIC ILLUSTRATED FOOTBALLER HAIRSTYLES (hair_b_0..15 & hair_f_0..15)
# =============================================================================
def shade_hair_volume(img, shine_y=188):
    mask = img.split()[3]
    sh = make_canvas()
    sd = ImageDraw.Draw(sh)
    # Right side & lower volume shading
    sd.ellipse([CX + 42, 95, CX + 290, 420], fill=gcol(L_SHAD, 195))
    sd.rectangle([CX - 270, 260, CX + 270, 450], fill=gcol(L_SHAD, 120))
    # Soft curved anisotropic hair sheen halo!
    shine = poly_bezier([(CX - 135, shine_y + 34), (CX - 48, shine_y), (CX + 48, shine_y - 4), (CX + 132, shine_y + 28)], 12)
    draw_tapered_stroke(sd, shine, 14, 34, 14, gcol(L_SPEC, 200))
    img.alpha_composite(clip_to_alpha(blur_layer(sh, 16), mask))
    return img


def generate_hairstyles():
    for idx in range(16):
        back, front = make_canvas(), make_canvas()
        bd, fd = ImageDraw.Draw(back), ImageDraw.Draw(front)

        if idx == 0:  # 0: Classic Taper Fade (avatar_player.png iconic cut!)
            cap = poly_bezier([
                (CX - 180, 386), (CX - 196, 294), (CX - 194, 194), (CX - 136, 122),
                (CX - 26, 98), (CX + 114, 114), (CX + 188, 182), (CX + 196, 286),
                (CX + 180, 386), (CX + 162, 316), (CX + 156, 250), (CX + 86, 258),
                (CX, 254), (CX - 94, 262), (CX - 156, 250), (CX - 164, 316), (CX - 180, 386)
            ], 12)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 162)
            # Swept layered locks across crown + sharp feathered side tips!
            draw_feathered_lock(fd, (CX - 150, 238), (CX - 34, 166), (CX + 168, 192), 48, L_BASE, L_HIGH)
            draw_feathered_lock(fd, (CX - 112, 196), (CX + 6, 132), (CX + 148, 152), 44, L_HIGH, L_SPEC)
            draw_feathered_lock(fd, (CX - 158, 262), (CX - 56, 214), (CX + 112, 234), 34, L_SHAD, L_BASE)
            draw_feathered_lock(fd, (CX - 48, 128), (CX + 46, 108), (CX + 144, 126), 30, L_BASE, L_HIGH)
            # Crisp tapered fade temples
            fd.polygon([(CX - 182, 316), (CX - 164, 316), (CX - 170, 396), (CX - 182, 390)], fill=gcol(L_SHAD, 175))
            fd.polygon([(CX + 182, 316), (CX + 164, 316), (CX + 170, 396), (CX + 182, 390)], fill=gcol(L_SHAD, 175))
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 1:  # 1: Textured French Crop (feathered forward locks, zero boxy lines!)
            cap = poly_bezier([
                (CX - 180, 354), (CX - 190, 248), (CX - 166, 156), (CX - 72, 114),
                (CX + 68, 114), (CX + 166, 156), (CX + 190, 248), (CX + 180, 354),
                (CX + 158, 272), (CX, 268), (CX - 158, 272), (CX - 180, 354)
            ], 10)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 164)
            # Pointed choppy forward fringe locks
            for k in range(-5, 6):
                rx = CX + k * 27
                draw_feathered_lock(fd, (rx - k * 3, 178), (rx, 248), (rx + k * 4, 294 + (abs(k) % 2) * 16), 34, L_BASE if k % 2 == 0 else L_SHAD, L_HIGH)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 2:  # 2: Slicked Back Undercut (organic swept-back athletic wave!)
            cap = poly_bezier([
                (CX - 176, 360), (CX - 186, 248), (CX - 172, 154), (CX - 86, 102),
                (CX, 92), (CX + 86, 102), (CX + 172, 154), (CX + 186, 248), (CX + 176, 360),
                (CX + 156, 260), (CX + 98, 232), (CX, 224), (CX - 98, 232), (CX - 156, 260), (CX - 176, 360)
            ], 12)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 148)
            # Flowing curved swept-back locks (NOT vertical stripes!)
            draw_feathered_lock(fd, (CX - 122, 232), (CX - 110, 154), (CX - 64, 102), 54, L_BASE, L_HIGH)
            draw_feathered_lock(fd, (CX - 54, 224), (CX - 34, 144), (CX + 8, 92), 62, L_HIGH, L_SPEC)
            draw_feathered_lock(fd, (CX + 26, 224), (CX + 56, 146), (CX + 94, 102), 58, L_BASE, L_HIGH)
            draw_feathered_lock(fd, (CX + 98, 234), (CX + 132, 166), (CX + 154, 124), 48, L_SHAD, L_BASE)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 3:  # 3: Curly Top Taper Fade (Yamal / Palmer iconic bouncy curls!)
            curl_centers = [
                (CX - 146, 236, 50), (CX - 108, 174, 58), (CX - 46, 134, 62), (CX + 24, 130, 62),
                (CX + 96, 158, 60), (CX + 146, 224, 52), (CX - 122, 264, 42), (CX - 60, 222, 50),
                (CX + 8, 214, 52), (CX + 74, 224, 50), (CX + 126, 258, 42), (CX - 20, 178, 54),
                (CX + 50, 180, 52), (CX - 84, 198, 48), (CX + 108, 200, 46),
            ]
            for i, (cx_c, cy_c, cr) in enumerate(curl_centers):
                lum = L_BASE if i % 3 != 0 else L_SHAD
                fd.ellipse([cx_c - cr, cy_c - cr * 0.88, cx_c + cr, cy_c + cr * 0.88], fill=gcol(lum))
                fd.arc([cx_c - cr * 0.72, cy_c - cr * 0.65, cx_c + cr * 0.72, cy_c + cr * 0.65], 190, 340, fill=gcol(L_HIGH, 220), width=7)
                fd.arc([cx_c - cr * 0.78, cy_c - cr * 0.72, cx_c + cr * 0.78, cy_c + cr * 0.72], 20, 150, fill=gcol(L_INK, 195), width=6)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 4:  # 4: Dreadlocks & Flowing Braids
            for b in range(-5, 6):
                if abs(b) <= 1:
                    continue
                bx = CX + b * 40
                pts = poly_bezier([(bx * 0.82 + CX * 0.18, 262), (bx, 445), (bx + (16 if b > 0 else -16), 618 + (abs(b) % 2) * 30)], 12)
                draw_tapered_stroke(bd, pts, 32, 30, 18, gcol(L_SHAD if b % 2 else L_BASE))
                for sy in range(318, 600, 30):
                    bd.line([(bx - 12, sy), (bx + 12, sy + 4)], fill=gcol(L_INK, 205), width=4)
            back = add_comic_outline(back, 4, L_INK)
            cap = poly_bezier([(CX - 182, 290), (CX - 176, 166), (CX, 114), (CX + 176, 166), (CX + 182, 290), (CX, 250), (CX - 182, 290)], 10)
            fd.polygon(cap, fill=gcol(L_SHAD))
            for b in range(-5, 6):
                tx = CX + b * 32
                pts = poly_bezier([(CX + b * 15, 138), (tx, 222), (tx + b * 8, 316 + (abs(b) % 2) * 24)], 10)
                draw_tapered_stroke(fd, pts, 26, 25, 15, gcol(L_BASE if b % 2 == 0 else L_SHAD))
                draw_tapered_stroke(fd, [(p[0] - 4, p[1] - 3) for p in pts[1:-1]], 5, 7, 3, gcol(L_HIGH, 200))
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 5:  # 5: Sharp Buzz Cut + Crisp Lineup
            cap = poly_bezier([
                (CX - 178, 368), (CX - 184, 256), (CX - 168, 178), (CX - 98, 140),
                (CX, 132), (CX + 98, 140), (CX + 168, 178), (CX + 184, 256), (CX + 178, 368),
                (CX + 164, 276), (CX + 144, 254), (CX, 252), (CX - 144, 254), (CX - 164, 276), (CX - 178, 368)
            ], 10)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 170)
            arr = np.array(front)
            arr[:, :, 3] = (arr[:, :, 3].astype(np.float32) * 0.86).astype(np.uint8)
            front = Image.fromarray(arr)
            ImageDraw.Draw(front).line([(CX - 144, 254), (CX + 144, 254)], fill=gcol(L_INK, 190), width=4)
            front = add_comic_outline(front, 3, L_INK)

        elif idx == 6:  # 6: Samurai Top Knot
            bd.ellipse([CX - 68, 52, CX + 68, 166], fill=gcol(L_BASE))
            bd.arc([CX - 56, 62, CX + 56, 154], 200, 340, fill=gcol(L_HIGH, 220), width=12)
            bd.rectangle([CX - 46, 136, CX + 46, 156], fill=gcol(L_INK))
            back = add_comic_outline(back, 4, L_INK)
            cap = poly_bezier([
                (CX - 176, 346), (CX - 184, 238), (CX - 160, 158), (CX, 128),
                (CX + 160, 158), (CX + 184, 238), (CX + 176, 346),
                (CX + 154, 260), (CX + 92, 238), (CX, 232), (CX - 92, 238), (CX - 154, 260), (CX - 176, 346)
            ], 10)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 156)
            for k in range(-3, 4):
                draw_feathered_lock(fd, (CX + k * 34, 240), (CX + k * 18, 178), (CX + k * 6, 134), 32, L_BASE if k % 2 == 0 else L_SHAD, L_HIGH)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 7:  # 7: Mohawk Warrior Crest
            fd.polygon([(CX - 178, 354), (CX - 182, 228), (CX - 96, 154), (CX + 96, 154), (CX + 182, 228), (CX + 178, 354), (CX + 160, 264), (CX, 246), (CX - 160, 264)], fill=gcol(L_SHAD, 105))
            crest = poly_bezier([(CX - 72, 258), (CX - 82, 160), (CX - 56, 80), (CX, 60), (CX + 56, 80), (CX + 82, 160), (CX + 72, 258), (CX, 242), (CX - 72, 258)], 12)
            fd.polygon(crest, fill=gcol(L_BASE))
            shade_hair_volume(front, 128)
            for k in range(-3, 4):
                draw_feathered_lock(fd, (CX + k * 18, 244), (CX + k * 20, 148), (CX + k * 14, 70 + abs(k) * 16), 28, L_HIGH if k % 2 == 0 else L_BASE, L_SPEC)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 8:  # 8: Wavy Curtain Middle-Part Flow
            bd.ellipse([CX - 222, 200, CX + 222, 504], fill=gcol(L_SHAD))
            back = add_comic_outline(back, 4, L_INK)
            left_curt = poly_bezier([(CX - 4, 114), (CX - 122, 126), (CX - 202, 208), (CX - 210, 366), (CX - 172, 444), (CX - 150, 344), (CX - 118, 248), (CX - 22, 220), (CX - 4, 114)], 12)
            right_curt = poly_bezier([(CX + 4, 114), (CX + 122, 126), (CX + 202, 208), (CX + 210, 366), (CX + 172, 444), (CX + 150, 344), (CX + 118, 248), (CX + 22, 220), (CX + 4, 114)], 12)
            fd.polygon(left_curt, fill=gcol(L_BASE))
            fd.polygon(right_curt, fill=gcol(L_BASE))
            shade_hair_volume(front, 160)
            draw_feathered_lock(fd, (CX - 14, 142), (CX - 118, 194), (CX - 174, 424), 48, L_HIGH, L_SPEC)
            draw_feathered_lock(fd, (CX + 14, 142), (CX + 118, 194), (CX + 174, 424), 48, L_BASE, L_HIGH)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 9:  # 9: Sculpted Afro Crown
            bd.ellipse([CX - 252, 76, CX + 252, 466], fill=gcol(L_SHAD))
            for a_i in range(28):
                ang = (a_i / 28.0) * math.pi * 2.0
                px, py = CX + math.cos(ang) * 228, 272 + math.sin(ang) * 176
                bd.ellipse([px - 44, py - 44, px + 44, py + 44], fill=gcol(L_BASE if a_i % 2 == 0 else L_SHAD))
            back = add_comic_outline(back, 5, L_INK)
            cap = poly_bezier([(CX - 190, 312), (CX - 224, 186), (CX - 150, 98), (CX, 78), (CX + 150, 98), (CX + 224, 186), (CX + 190, 312), (CX + 154, 264), (CX, 250), (CX - 154, 264), (CX - 190, 312)], 10)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 144)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 10:  # 10: Modern Burst Fade / Street Crop (organic textured swoop, NOT a flat hat!)
            cap = poly_bezier([
                (CX - 182, 352), (CX - 196, 256), (CX - 174, 158), (CX - 86, 114),
                (CX + 86, 114), (CX + 174, 158), (CX + 196, 256), (CX + 182, 352),
                (CX + 158, 286), (CX + 98, 280), (CX, 286), (CX - 98, 280), (CX - 158, 286), (CX - 182, 352)
            ], 12)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 160)
            # Sweeping angular textured street-crop fringe
            draw_feathered_lock(fd, (CX - 134, 186), (CX - 94, 254), (CX - 120, 302), 44, L_SHAD, L_BASE)
            draw_feathered_lock(fd, (CX - 68, 174), (CX - 42, 248), (CX - 54, 306), 46, L_BASE, L_HIGH)
            draw_feathered_lock(fd, (CX + 4, 170), (CX + 18, 244), (CX + 8, 304), 48, L_HIGH, L_SPEC)
            draw_feathered_lock(fd, (CX + 78, 176), (CX + 92, 248), (CX + 76, 300), 46, L_BASE, L_HIGH)
            draw_feathered_lock(fd, (CX + 138, 196), (CX + 148, 258), (CX + 134, 294), 38, L_SHAD, L_BASE)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 11:  # 11: Geometric Cornrows
            cap = poly_bezier([(CX - 180, 352), (CX - 188, 236), (CX - 158, 152), (CX, 126), (CX + 158, 152), (CX + 188, 236), (CX + 180, 352), (CX + 154, 256), (CX, 244), (CX - 154, 256), (CX - 180, 352)], 10)
            fd.polygon(cap, fill=gcol(L_SHAD))
            for r in range(-4, 5):
                rx = CX + r * 35
                pts = poly_bezier([(rx, 254), (rx * 0.92 + CX * 0.08, 184), (rx * 0.80 + CX * 0.20, 130)], 10)
                draw_tapered_stroke(fd, pts, 20, 22, 15, gcol(L_BASE))
                draw_tapered_stroke(fd, [(p[0] + 13, p[1]) for p in pts], 5, 5, 4, gcol(L_INK, 235))
                for y_n in range(148, 250, 18):
                    fd.line([(rx - 9, y_n), (rx + 9, y_n + 6)], fill=gcol(L_HIGH, 205), width=4)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 12:  # 12: Modern Mullet Flow
            mullet_b = poly_bezier([(CX - 190, 320), (CX - 234, 488), (CX - 202, 650), (CX - 118, 622), (CX, 640), (CX + 118, 622), (CX + 202, 650), (CX + 234, 488), (CX + 190, 320), (CX - 190, 320)], 12)
            bd.polygon(mullet_b, fill=gcol(L_SHAD))
            for side in (-1, 1):
                draw_feathered_lock(bd, (CX + side * 172, 360), (CX + side * 214, 510), (CX + side * 188, 668), 46, L_BASE, L_HIGH)
            back = add_comic_outline(back, 4, L_INK)
            cap = poly_bezier([(CX - 178, 336), (CX - 186, 232), (CX - 148, 142), (CX, 116), (CX + 148, 142), (CX + 186, 232), (CX + 178, 336), (CX + 148, 264), (CX, 276), (CX - 148, 264), (CX - 178, 336)], 10)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 152)
            for k in range(-3, 4):
                draw_feathered_lock(fd, (CX + k * 36, 174), (CX + k * 34, 246), (CX + k * 32, 294), 38, L_BASE if k % 2 == 0 else L_HIGH, L_SPEC)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 13:  # 13: Long Flowing Mane (layered tapered warrior locks — Modric / Haaland!)
            mane_b = poly_bezier([(CX - 204, 224), (CX - 252, 434), (CX - 234, 676), (CX - 142, 718), (CX, 686), (CX + 142, 718), (CX + 234, 676), (CX + 252, 434), (CX + 204, 224), (CX - 204, 224)], 12)
            bd.polygon(mane_b, fill=gcol(L_SHAD))
            for side in (-1, 1):
                draw_feathered_lock(bd, (CX + side * 186, 260), (CX + side * 238, 466), (CX + side * 204, 704), 68, L_BASE, L_HIGH)
                draw_feathered_lock(bd, (CX + side * 158, 340), (CX + side * 194, 540), (CX + side * 150, 720), 54, L_HIGH, L_SPEC)
            back = add_comic_outline(back, 4, L_INK)
            # Swept front waves parting dynamically around temples!
            cap = poly_bezier([(CX - 196, 404), (CX - 202, 218), (CX - 142, 126), (CX, 108), (CX + 142, 126), (CX + 202, 218), (CX + 196, 404), (CX + 162, 290), (CX + 96, 240), (CX, 232), (CX - 96, 240), (CX - 162, 290), (CX - 196, 404)], 12)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 148)
            draw_feathered_lock(fd, (CX - 24, 134), (CX - 134, 190), (CX - 196, 424), 52, L_HIGH, L_SPEC)
            draw_feathered_lock(fd, (CX + 24, 134), (CX + 134, 190), (CX + 196, 424), 52, L_BASE, L_HIGH)
            front = add_comic_outline(front, 4, L_INK)

        elif idx == 14:  # 14: Spiky Quiff Pompadour
            cap = poly_bezier([(CX - 178, 358), (CX - 188, 236), (CX - 160, 136), (CX - 52, 82), (CX + 62, 88), (CX + 166, 142), (CX + 188, 240), (CX + 178, 358), (CX + 154, 262), (CX + 84, 246), (CX, 250), (CX - 84, 246), (CX - 154, 262), (CX - 178, 358)], 12)
            fd.polygon(cap, fill=gcol(L_BASE))
            shade_hair_volume(front, 134)
            draw_feathered_lock(fd, (CX - 122, 236), (CX - 84, 136), (CX - 34, 76), 54, L_HIGH, L_SPEC)
            draw_feathered_lock(fd, (CX - 42, 234), (CX - 8, 128), (CX + 34, 74), 60, L_BASE, L_HIGH)
            draw_feathered_lock(fd, (CX + 44, 236), (CX + 86, 142), (CX + 128, 96), 54, L_HIGH, L_SPEC)
            draw_feathered_lock(fd, (CX + 114, 248), (CX + 152, 174), (CX + 174, 134), 42, L_SHAD, L_BASE)
            front = add_comic_outline(front, 4, L_INK)

        else:  # 15: Clean Shaved Legend
            fd.ellipse([CX - 94, 178, CX + 52, 242], fill=gcol(L_SPEC, 68))
            front = blur_layer(front, 14)

        save_layer(back, f"hair_b_{idx}")
        save_layer(front, f"hair_f_{idx}")


# =============================================================================
# 8. NATURAL TAPERED FACIAL HAIR (beard_0..7 — matches wider jaw cleanly!)
# =============================================================================
def generate_beards():
    rng = np.random.default_rng(42)
    for idx in range(8):
        img = make_canvas()
        d = ImageDraw.Draw(img)

        if idx == 0:
            save_layer(img, f"beard_{idx}")
            continue

        if idx == 1:  # Designer Stubble (like avatar_player.png!)
            jaw_b = poly_bezier([
                (CX - 160, 494), (CX - 148, 574), (CX - 72, 648), (CX, 658),
                (CX + 72, 648), (CX + 148, 574), (CX + 160, 494),
                (CX + 132, 548), (CX + 68, 542), (CX, 536), (CX - 68, 542), (CX - 132, 548), (CX - 160, 494)
            ], 10)
            d.polygon(jaw_b, fill=gcol(L_SHAD, 122))
            d.ellipse([CX - 54, MOUTH_Y - 14, CX + 54, MOUTH_Y + 24], fill=(0, 0, 0, 0))
            img = blur_layer(img, 5)
            arr = np.array(img)
            ys, xs = np.where(arr[:, :, 3] > 32)
            if len(xs) > 0:
                pick = rng.choice(len(xs), size=min(2200, len(xs)), replace=False)
                arr[ys[pick], xs[pick], 0:3] = L_INK
                arr[ys[pick], xs[pick], 3] = np.minimum(215, arr[ys[pick], xs[pick], 3] + 75)
            img = Image.fromarray(arr)

        elif idx == 2:  # Sharp Goatee & Mustache
            m_pts = poly_bezier([(CX - 60, MOUTH_Y + 5), (CX - 28, MOUTH_Y - 19), (CX, MOUTH_Y - 16), (CX + 28, MOUTH_Y - 19), (CX + 60, MOUTH_Y + 5)], 10)
            draw_tapered_stroke(d, m_pts, 10, 16, 10, gcol(L_BASE))
            g_poly = poly_bezier([(CX - 58, MOUTH_Y + 12), (CX - 54, 632), (CX, 662), (CX + 54, 632), (CX + 58, MOUTH_Y + 12), (CX + 42, MOUTH_Y + 26), (CX, MOUTH_Y + 22), (CX - 42, MOUTH_Y + 26), (CX - 58, MOUTH_Y + 12)], 10)
            d.polygon(g_poly, fill=gcol(L_BASE))
            img = add_comic_outline(img, 3, L_INK)

        elif idx == 3:  # Sculpted Boxed Beard (with tapered sideburns & 3D chin shading!)
            b_poly = poly_bezier([
                (CX - 166, 460), (CX - 156, 574), (CX - 76, 650), (CX, 664),
                (CX + 76, 650), (CX + 156, 574), (CX + 166, 460),
                (CX + 144, 470), (CX + 122, 538), (CX + 62, 540), (CX, 534),
                (CX - 62, 540), (CX - 122, 538), (CX - 144, 470), (CX - 166, 460)
            ], 10)
            d.polygon(b_poly, fill=gcol(L_BASE))
            d.ellipse([CX - 52, MOUTH_Y - 12, CX + 52, MOUTH_Y + 22], fill=(0, 0, 0, 0))
            # Sculpted directional beard shadow & highlight
            b_mask = img.split()[3]
            sh = make_canvas(); sd = ImageDraw.Draw(sh)
            sd.rectangle([CX + 24, 460, CX + 190, 690], fill=gcol(L_SHAD, 180))
            sd.ellipse([CX - 48, 614, CX + 48, 664], fill=gcol(L_DEEP, 140))
            sd.ellipse([CX - 82, 572, CX - 10, 622], fill=gcol(L_HIGH, 145))
            img.alpha_composite(clip_to_alpha(blur_layer(sh, 10), b_mask))
            img = add_comic_outline(img, 3, L_INK)

        elif idx == 4:  # Full Captain Beard (sculpted tapered locks, not a solid bib!)
            b_poly = poly_bezier([
                (CX - 172, 446), (CX - 168, 584), (CX - 98, 682), (CX, 712),
                (CX + 98, 682), (CX + 168, 584), (CX + 172, 446),
                (CX + 148, 458), (CX + 124, 526), (CX + 60, 536), (CX, 532),
                (CX - 60, 536), (CX - 124, 526), (CX - 148, 458), (CX - 172, 446)
            ], 12)
            d.polygon(b_poly, fill=gcol(L_BASE))
            d.ellipse([CX - 50, MOUTH_Y - 10, CX + 50, MOUTH_Y + 20], fill=(0, 0, 0, 0))
            b_mask = img.split()[3]
            sh = make_canvas(); sd = ImageDraw.Draw(sh)
            sd.rectangle([CX + 26, 446, CX + 190, 720], fill=gcol(L_SHAD, 190))
            sd.ellipse([CX - 90, 636, CX + 90, 720], fill=gcol(L_DEEP, 155))
            for k in range(-6, 7):
                bx = CX + k * 23
                draw_tapered_stroke(sd, [(bx, 586), (bx + k * 2, 682 - abs(k) * 9)], 8, 10, 3, gcol(L_HIGH if k % 2 == 0 else L_DEEP, 175))
            img.alpha_composite(clip_to_alpha(blur_layer(sh, 4), b_mask))
            img = add_comic_outline(img, 4, L_INK)

        elif idx == 5:  # Classic Chevron Mustache
            m_pts = poly_bezier([(CX - 68, MOUTH_Y + 8), (CX - 34, MOUTH_Y - 22), (CX, MOUTH_Y - 18), (CX + 34, MOUTH_Y - 22), (CX + 68, MOUTH_Y + 8)], 12)
            draw_tapered_stroke(d, m_pts, 14, 24, 14, gcol(L_BASE))
            draw_tapered_stroke(d, [(p[0], p[1] - 4) for p in m_pts[2:-2]], 5, 7, 4, gcol(L_HIGH, 195))
            img = add_comic_outline(img, 3, L_INK)

        elif idx == 6:  # Chinstrap Razor Line
            strap = poly_bezier([(CX - 162, 464), (CX - 150, 568), (CX - 68, 644), (CX, 656), (CX + 68, 644), (CX + 150, 568), (CX + 162, 464)], 14)
            draw_tapered_stroke(d, strap, 16, 22, 16, gcol(L_BASE))
            img = add_comic_outline(img, 3, L_INK)

        else:  # 7: Rugged Anchor Beard
            m_pts = poly_bezier([(CX - 62, MOUTH_Y + 2), (CX - 28, MOUTH_Y - 18), (CX, MOUTH_Y - 16), (CX + 28, MOUTH_Y - 18), (CX + 62, MOUTH_Y + 2)], 10)
            draw_tapered_stroke(d, m_pts, 10, 17, 10, gcol(L_BASE))
            a_pts = poly_bezier([(CX - 98, 616), (CX - 50, 652), (CX, 666), (CX + 50, 652), (CX + 98, 616)], 12)
            draw_tapered_stroke(d, a_pts, 14, 28, 14, gcol(L_BASE))
            draw_tapered_stroke(d, [(CX, MOUTH_Y + 22), (CX, 658)], 18, 22, 14, gcol(L_BASE))
            img = add_comic_outline(img, 3, L_INK)

        save_layer(img, f"beard_{idx}")


# =============================================================================
# 9. FACE DETAILS (detail_0..6 — refined delicate freckles & clean markings!)
# =============================================================================
def generate_details():
    for idx in range(7):
        img = make_canvas()
        d = ImageDraw.Draw(img)

        if idx == 1:  # Cheekbone Battle Scar
            pts = [(CX + 58, 464), (CX + 100, 512), (CX + 118, 534)]
            draw_tapered_stroke(d, pts, 3, 7, 2, (135, 68, 66, 175))
            draw_tapered_stroke(d, [(x - 3, y + 2) for (x, y) in pts], 2, 4, 1, (244, 212, 204, 145))
        elif idx == 2:  # Eyebrow & Bridge Scar
            pts = [(CX - 106, 336), (CX - 90, 378), (CX - 80, 404)]
            draw_tapered_stroke(d, pts, 3, 7, 3, (135, 68, 66, 185))
            draw_tapered_stroke(d, [(CX - 22, 452), (CX + 20, 442)], 2, 5, 2, (135, 68, 66, 155))
        elif idx == 3:  # Delicate Sun-Kissed Freckles
            rng = np.random.default_rng(123)
            for _ in range(36):
                fx = CX + rng.uniform(-118, 118)
                fy = rng.uniform(446, 492)
                if abs(fx - CX) > 18 or fy > 464:
                    fr = rng.uniform(1.6, 3.2)
                    d.ellipse([fx - fr, fy - fr, fx + fr, fy + fr], fill=(120, 72, 48, int(rng.uniform(55, 98))))
        elif idx == 4:  # Athletic Eye-Black Stripes
            for side in (-1, 1):
                ex = EYE_L_X if side == -1 else EYE_R_X
                d.rounded_rectangle([ex - 36, 446, ex + 36, 464], radius=7, fill=(20, 22, 28, 210))
        elif idx == 5:  # Subtle Beauty Mark / Mole
            d.ellipse([CX + 66, 534, CX + 75, 543], fill=(42, 26, 22, 205))
        elif idx == 6:  # Athletic Nose-Bridge Tape
            d.rounded_rectangle([CX - 34, 434, CX + 34, 456], radius=6, fill=(238, 240, 244, 242), outline=(40, 44, 52, 210), width=3)
            d.line([(CX - 16, 438), (CX - 16, 452)], fill=(180, 188, 200, 180), width=2)
            d.line([(CX + 16, 438), (CX + 16, 452)], fill=(180, 188, 200, 180), width=2)

        save_layer(img, f"detail_{idx}")


# =============================================================================
# 10. ACCESSORIES & TATTOOS (acc_0..8 — CLIPPED Carbon Mask & Tight Neck Ink!)
# =============================================================================
def generate_accessories():
    for idx in range(9):
        img = make_canvas()
        d = ImageDraw.Draw(img)

        if idx == 1 or idx == 2:
            band = poly_bezier([
                (CX - 186, 304), (CX - 94, 288), (CX, 284), (CX + 94, 288), (CX + 186, 304),
                (CX + 186, 342), (CX + 94, 328), (CX, 324), (CX - 94, 328), (CX - 186, 342), (CX - 186, 304)
            ], 12)
            if idx == 1:
                d.polygon(band, fill=(242, 246, 252, 255))
                d.line([(CX - 178, 314), (CX, 302), (CX + 178, 314)], fill=(195, 206, 222, 200), width=6)
                img = add_comic_outline(img, 4, L_INK)
            else:
                d.polygon(band, fill=(220, 0, 0, 255))
                d.line([(CX - 178, 316), (CX, 304), (CX + 178, 316)], fill=(0, 225, 0, 255), width=8)
                img = add_comic_outline(img, 4, 16)

        elif idx == 3:  # 3: Carbon Fiber Protective Face Mask (PROPERLY CLIPPED WEAVE!)
            mask_poly = poly_bezier([
                (CX - 166, 404), (CX - 126, 366), (CX - 36, 368), (CX, 386),
                (CX + 36, 368), (CX + 126, 366), (CX + 166, 404),
                (CX + 158, 484), (CX + 82, 498), (CX + 36, 492), (CX, 512),
                (CX - 36, 492), (CX - 82, 498), (CX - 158, 484), (CX - 166, 404)
            ], 12)
            d.polygon(mask_poly, fill=(32, 37, 46, 250))
            m_alpha = img.split()[3]

            # Carbon weave clipped STRICTLY inside mask_poly!
            weave = make_canvas()
            wd = ImageDraw.Draw(weave)
            for k in range(-12, 14):
                wd.line([(CX + k * 24 - 40, 360), (CX + k * 24 + 40, 520)], fill=(72, 84, 106, 130), width=4)
            draw_tapered_stroke(wd, [(CX, 388), (CX, 504)], 6, 11, 8, (148, 164, 190, 175))
            img.alpha_composite(clip_to_alpha(weave, m_alpha))

            # Cut crisp oval eye openings cleanly!
            arr = np.array(img)
            cut = Image.new("L", (S, S), 255)
            cd = ImageDraw.Draw(cut)
            cd.ellipse([EYE_L_X - 48, EYE_Y - 25, EYE_L_X + 46, EYE_Y + 23], fill=0)
            cd.ellipse([EYE_R_X - 46, EYE_Y - 25, EYE_R_X + 48, EYE_Y + 23], fill=0)
            arr[:, :, 3] = np.minimum(arr[:, :, 3], np.array(cut))
            img = Image.fromarray(arr)
            d = ImageDraw.Draw(img)
            d.ellipse([EYE_L_X - 48, EYE_Y - 25, EYE_L_X + 46, EYE_Y + 23], outline=(14, 16, 22, 255), width=5)
            d.ellipse([EYE_R_X - 46, EYE_Y - 25, EYE_R_X + 48, EYE_Y + 23], outline=(14, 16, 22, 255), width=5)
            d.line([(CX - 182, 412), (CX - 162, 416)], fill=(20, 24, 30, 245), width=14)
            d.line([(CX + 162, 416), (CX + 182, 412)], fill=(20, 24, 30, 245), width=14)
            img = add_comic_outline(img, 4, 14)

        elif idx == 4:  # 4: Pro Sport Goggles
            d.line([(CX - 186, EYE_Y - 2), (CX + 186, EYE_Y - 2)], fill=(26, 32, 44, 245), width=14)
            for side in (-1, 1):
                ex = EYE_L_X if side == -1 else EYE_R_X
                d.rounded_rectangle([ex - 64, EYE_Y - 32, ex + 64, EYE_Y + 32], radius=22, fill=(22, 198, 228, 138), outline=(228, 238, 250, 245), width=8)
                d.line([(ex - 38, EYE_Y - 22), (ex - 8, EYE_Y + 22)], fill=(255, 255, 255, 165), width=8)
                d.line([(ex - 16, EYE_Y - 22), (ex + 8, EYE_Y + 22)], fill=(255, 255, 255, 95), width=4)

        elif idx == 5:  # 5: Diamond Ear Studs
            for side in (-1, 1):
                ex = CX + side * 184
                ey = EAR_Y + 46
                d.polygon([(ex, ey - 14), (ex + 12, ey), (ex, ey + 14), (ex - 12, ey)], fill=(210, 245, 255, 255), outline=(26, 38, 56, 240))
                d.ellipse([ex - 5, ey - 5, ex + 5, ey + 5], fill=(255, 255, 255, 255))

        elif idx == 6:  # 6: Gold Hoops & Studs
            for side in (-1, 1):
                ex = CX + side * 186
                ey = EAR_Y + 52
                d.ellipse([ex - 11, ey - 16, ex + 11, ey + 18], outline=(248, 196, 56, 255), width=7)
                d.ellipse([ex - 14, ey - 19, ex + 14, ey + 21], outline=(38, 24, 8, 200), width=2)

        elif idx == 7:  # 7: Winged Neck Tattoo (fits cleanly inside athletic neck!)
            ink_c = (24, 38, 50, 178)
            for side in (-1, 1):
                for f in range(4):
                    pts = [(CX + side * (18 + f * 5), 676 + f * 12), (CX + side * (56 + f * 7), 658 + f * 13), (CX + side * (86 + f * 5), 668 + f * 13)]
                    draw_tapered_stroke(d, pts, 7, 8, 3, ink_c)
            d.polygon([(CX, 666), (CX + 11, 686), (CX, 706), (CX - 11, 686)], fill=ink_c)

        elif idx == 8:  # 8: Tribal Neck Ink (cleanly contained inside neck bounds!)
            ink_c = (22, 32, 44, 185)
            for side in (-1, 1):
                pts = poly_bezier([(CX + side * 46, 636), (CX + side * 74, 658), (CX + side * 84, 694), (CX + side * 98, 722)], 10)
                draw_tapered_stroke(d, pts, 7, 13, 4, ink_c)
                pts2 = poly_bezier([(CX + side * 56, 666), (CX + side * 34, 696), (CX + side * 76, 720)], 10)
                draw_tapered_stroke(d, pts2, 5, 9, 3, ink_c)

        save_layer(img, f"acc_{idx}")


# =============================================================================
# 11. MUSCULAR ATHLETIC JERSEYS (kit_0..4) + GALA TUXEDO + MANAGER SUIT + ARMBAND
# =============================================================================
def build_jersey_torso_polygon():
    # Broader heroic athletic shoulders matching avatar_player.png!
    return poly_bezier([
        (CX - 122, 696),
        (CX - 282, 742),
        (CX - 418, 822),
        (CX - 468, 956),
        (CX - 478, 1024),
        (CX + 478, 1024),
        (CX + 468, 956),
        (CX + 418, 822),
        (CX + 282, 742),
        (CX + 122, 696),
        (CX + 92, 756),
        (CX, 788),
        (CX - 92, 756),
        (CX - 122, 696),
    ], 12)


def generate_kits_and_outfits():
    torso_poly = build_jersey_torso_polygon()
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)

    mask_img = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask_img).polygon(torso_poly, fill=255)
    mask_arr = np.array(mask_img).astype(np.float32) / 255.0

    # Sculpted 3D athletic deltoid + pectoral lighting!
    dx = (xx - CX) / 460.0
    shade = np.clip(0.86 - 0.34 * (dx * dx) - 0.08 * dx, 0.42, 1.0)
    pec_l = np.exp(-(((xx - (CX - 134)) / 118.0) ** 2 + ((yy - 888.0) / 76.0) ** 2)) * 0.22
    pec_r = np.exp(-(((xx - (CX + 134)) / 118.0) ** 2 + ((yy - 888.0) / 76.0) ** 2)) * 0.17
    valley = np.exp(-(((xx - CX) / 36.0) ** 2 + ((yy - 915.0) / 98.0) ** 2)) * 0.16
    sh_l = np.exp(-(((xx - (CX - 318)) / 98.0) ** 2 + ((yy - 806.0) / 48.0) ** 2)) * 0.25
    sh_r = np.exp(-(((xx - (CX + 318)) / 98.0) ** 2 + ((yy - 806.0) / 48.0) ** 2)) * 0.21
    shade = np.clip(shade + pec_l + pec_r + sh_l + sh_r - valley, 0.40, 1.0)

    for k_idx in range(5):
        arr = np.zeros((S, S, 4), dtype=np.float32)
        is_sec = np.zeros((S, S), dtype=bool)
        is_acc = np.zeros((S, S), dtype=bool)

        if k_idx == 0:  # Modern Aero Panel (avatar_player.png exact bold chest stripe & shoulder yoke!)
            is_sec = (np.abs(xx - CX) < 68) & (yy > 784)
            is_sec |= ((yy < 844) & (np.abs(xx - CX) > 192) & (np.abs(xx - CX) < 284))
            is_acc = (np.abs((yy - 734) - np.abs(xx - CX) * 0.30) < 9) & (np.abs(xx - CX) > 120) & (np.abs(xx - CX) < 388)
        elif k_idx == 1:  # Classic Vertical Stripes
            stripe = ((xx - CX + 480) // 84).astype(np.int32)
            is_sec = (stripe % 2 == 1)
            is_acc = (np.abs((yy - 738) - np.abs(xx - CX) * 0.28) < 7) & (np.abs(xx - CX) > 122) & (np.abs(xx - CX) < 368)
        elif k_idx == 2:  # Diagonal Championship Sash
            diag = (yy - 890) - (xx - CX) * 0.58
            is_sec = np.abs(diag) < 82
            is_acc = np.abs(np.abs(diag) - 86) < 7
        elif k_idx == 3:  # Bold Horizontal Hoops
            hoop = ((yy - 718) // 70).astype(np.int32)
            is_sec = (hoop % 2 == 1)
        else:  # 4: Split Half-and-Half Heritage
            is_sec = (xx > CX)
            is_acc = np.abs(xx - CX) < 7

        # Clean bold V-Collar (solid secondary band + crisp gold inner trim, zero moiré!)
        collar_dist = np.sqrt(((xx - CX) / 136.0) ** 2 + ((yy - 710.0) / 86.0) ** 2)
        in_collar = (collar_dist >= 0.88) & (collar_dist <= 1.12) & (yy > 692)
        is_sec = np.where(in_collar, True, is_sec)
        is_acc = np.where(in_collar, False, is_acc)

        lum255 = shade * 246.0
        arr[:, :, 0] = np.where((~is_sec) & (~is_acc), lum255, 0.0)
        arr[:, :, 1] = np.where(is_sec & (~is_acc), lum255, 0.0)
        arr[:, :, 2] = np.where(is_acc, lum255, 0.0)
        arr[:, :, 3] = mask_arr * 255.0

        kit_img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
        kd = ImageDraw.Draw(kit_img)
        ink_rgb = (16, 16, 16, 255)
        # Clean inner & outer collar ink contours
        draw_tapered_stroke(kd, poly_bezier([(CX - 122, 696), (CX - 92, 756), (CX, 788), (CX + 92, 756), (CX + 122, 696)], 10), 6, 8, 6, ink_rgb)
        draw_tapered_stroke(kd, poly_bezier([(CX - 144, 704), (CX - 106, 774), (CX, 810), (CX + 106, 774), (CX + 144, 704)], 10), 5, 6, 5, ink_rgb)
        # Muscular deltoid/armpit sleeve seams
        draw_tapered_stroke(kd, [(CX - 294, 868), (CX - 326, 968), (CX - 340, 1024)], 6, 9, 7, ink_rgb)
        draw_tapered_stroke(kd, [(CX + 294, 868), (CX + 326, 968), (CX + 340, 1024)], 6, 9, 7, ink_rgb)
        # Athletic chest fabric tension folds
        draw_tapered_stroke(kd, [(CX - 270, 926), (CX - 166, 962)], 4, 6, 2, (20, 20, 20, 175))
        draw_tapered_stroke(kd, [(CX + 270, 926), (CX + 166, 962)], 4, 6, 2, (20, 20, 20, 175))
        kit_img = add_comic_outline(kit_img, 5, 16)
        save_layer(kit_img, f"kit_{k_idx}")

    # --- BALLON D'OR BLACK-GOLD GALA TUXEDO ---
    tux = make_canvas()
    td = ImageDraw.Draw(tux)
    td.polygon(torso_poly, fill=(22, 26, 36, 255))
    td.polygon([(CX - 114, 698), (CX + 114, 698), (CX, 964)], fill=(244, 247, 252, 255))
    td.polygon([(CX - 112, 696), (CX - 14, 772), (CX - 72, 796)], fill=(228, 234, 244, 255), outline=(22, 24, 32, 235))
    td.polygon([(CX + 112, 696), (CX + 14, 772), (CX + 72, 796)], fill=(228, 234, 244, 255), outline=(22, 24, 32, 235))
    td.polygon([(CX - 122, 698), (CX - 216, 812), (CX - 148, 848), (CX, 982), (CX - 94, 774)], fill=(38, 44, 60, 255), outline=(248, 198, 66, 255))
    td.polygon([(CX + 122, 698), (CX + 216, 812), (CX + 148, 848), (CX, 982), (CX + 94, 774)], fill=(38, 44, 60, 255), outline=(248, 198, 66, 255))
    td.polygon([(CX - 58, 750), (CX - 10, 772), (CX - 58, 798)], fill=(26, 28, 36, 255), outline=(248, 198, 66, 250))
    td.polygon([(CX + 58, 750), (CX + 10, 772), (CX + 58, 798)], fill=(26, 28, 36, 255), outline=(248, 198, 66, 250))
    td.rounded_rectangle([CX - 14, 758, CX + 14, 788], radius=5, fill=(248, 198, 66, 255), outline=(24, 18, 8, 255), width=3)
    td.polygon([(CX + 174, 892), (CX + 244, 878), (CX + 234, 912), (CX + 178, 912)], fill=(250, 206, 82, 255))
    td.line([(CX + 166, 914), (CX + 252, 914)], fill=(12, 14, 20, 255), width=6)
    t_arr = np.array(tux).astype(np.float32)
    t_arr[:, :, 0:3] *= (0.72 + shade[:, :, None] * 0.34)
    save_layer(add_comic_outline(Image.fromarray(np.clip(t_arr, 0, 255).astype(np.uint8)), 5, 14), "outfit_tuxedo")

    # --- MANAGER TAILORED SUIT ---
    mgr = make_canvas()
    md = ImageDraw.Draw(mgr)
    md.polygon(torso_poly, fill=(30, 40, 60, 255))
    md.polygon([(CX - 110, 698), (CX + 110, 698), (CX, 968)], fill=(240, 245, 252, 255))
    md.polygon([(CX - 122, 698), (CX - 208, 816), (CX - 146, 852), (CX, 984), (CX - 92, 772)], fill=(44, 58, 84, 255), outline=(14, 18, 28, 255))
    md.polygon([(CX + 122, 698), (CX + 208, 816), (CX + 146, 852), (CX, 984), (CX + 92, 772)], fill=(44, 58, 84, 255), outline=(14, 18, 28, 255))
    md.polygon([(CX - 24, 762), (CX + 24, 762), (CX + 18, 796), (CX - 18, 796)], fill=(16, 176, 130, 255), outline=(12, 18, 24, 245))
    md.polygon([(CX - 16, 796), (CX + 16, 796), (CX + 32, 948), (CX, 986), (CX - 32, 948)], fill=(16, 176, 130, 255), outline=(12, 18, 24, 245))
    md.polygon([(CX + 172, 892), (CX + 236, 880), (CX + 232, 908), (CX + 176, 908)], fill=(242, 246, 252, 255))
    m_arr = np.array(mgr).astype(np.float32)
    m_arr[:, :, 0:3] *= (0.72 + shade[:, :, None] * 0.34)
    save_layer(add_comic_outline(Image.fromarray(np.clip(m_arr, 0, 255).astype(np.uint8)), 5, 14), "outfit_manager")

    # --- GLOWING GOLD CAPTAIN'S ARMBAND ---
    arm = make_canvas()
    ad = ImageDraw.Draw(arm)
    ad.polygon([(CX + 320, 926), (CX + 462, 898), (CX + 474, 962), (CX + 334, 992)], fill=(250, 204, 48, 255))
    ad.line([(CX + 324, 942), (CX + 466, 914)], fill=(255, 244, 172, 235), width=7)
    ad.line([(CX + 330, 974), (CX + 472, 946)], fill=(180, 122, 12, 235), width=7)
    ad.arc([CX + 376, 920, CX + 424, 970], 42, 318, fill=(18, 20, 28, 255), width=10)
    save_layer(add_comic_outline(arm, 4, 14), "armband_captain")


# =============================================================================
# 12. SUBTLE VETERAN AGING OVERLAY (aging_lines)
# =============================================================================
def generate_aging_overlay():
    img = make_canvas()
    d = ImageDraw.Draw(img)
    col = (38, 24, 22, 130)
    draw_tapered_stroke(d, [(CX - 82, 294), (CX, 288), (CX + 82, 294)], 2, 4, 2, (38, 24, 22, 90))
    draw_tapered_stroke(d, [(CX - 66, 316), (CX, 312), (CX + 66, 316)], 2, 3, 2, (38, 24, 22, 80))
    draw_tapered_stroke(d, [(CX - 50, 496), (CX - 76, 546), (CX - 80, 590)], 2, 5, 2, col)
    draw_tapered_stroke(d, [(CX + 50, 496), (CX + 76, 546), (CX + 80, 590)], 2, 5, 2, col)
    for side in (-1, 1):
        ox = CX + side * 132
        draw_tapered_stroke(d, [(ox, EYE_Y - 6), (ox + side * 22, EYE_Y - 14)], 2, 3, 1, col)
        draw_tapered_stroke(d, [(ox, EYE_Y + 4), (ox + side * 24, EYE_Y + 8)], 2, 3, 1, col)
    d.ellipse([CX - 180, 314, CX - 156, 374], fill=(215, 224, 236, 135))
    d.ellipse([CX + 156, 314, CX + 180, 374], fill=(215, 224, 236, 135))
    save_layer(blur_layer(img, 2.5), "aging_lines")


# =============================================================================
# 13. COMPOSITOR + 3x3 VISUAL VERIFICATION SHOWCASE
# =============================================================================
SKIN_HEXES = [
    "#FBE2CE", "#F2CCB0", "#E6B48F", "#D99F76", "#C8895E",
    "#B67448", "#9E5E36", "#834926", "#64351B", "#462312"
]
HAIR_HEXES = [
    "#181B24", "#332219", "#5C3A24", "#7C5B42", "#DCAA4A", "#E6EDF5",
    "#B84A24", "#9BA4B4", "#1A1D26", "#231C18", "#DC2626", "#06B6D4"
]
EYE_HEXES = [
    "#2B1A12", "#7C5228", "#C88A2B", "#10B981", "#38BDF8", "#2563EB", "#64748B", "#8B5CF6"
]


def hex_to_rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)], dtype=np.float32)


def tint_ramp(img, base_rgb, shadow_tint, hi_tint, ombre_tip_rgb=None):
    arr = np.array(img).astype(np.float32)
    a = arr[:, :, 3]
    lum = arr[:, :, 0] / 255.0
    out = np.zeros_like(arr)

    ink_rgb = np.array([20.0, 15.0, 24.0], dtype=np.float32)
    sh_rgb = base_rgb * 0.54 + shadow_tint * 0.46
    hi_rgb = base_rgb * 0.68 + hi_tint * 0.32

    if ombre_tip_rgb is not None:
        yy = np.linspace(0, 1, arr.shape[0])[:, None]
        tip_w = np.clip((0.40 - yy) / 0.22, 0.0, 1.0)
        b_map = base_rgb[None, None, :] * (1.0 - tip_w[:, :, None]) + ombre_tip_rgb[None, None, :] * tip_w[:, :, None]
        h_map = hi_rgb[None, None, :] * (1.0 - tip_w[:, :, None]) + np.minimum(255.0, ombre_tip_rgb * 1.18)[None, None, :] * tip_w[:, :, None]
        s_map = sh_rgb[None, None, :] * (1.0 - tip_w[:, :, None] * 0.6) + (ombre_tip_rgb * 0.65)[None, None, :] * (tip_w[:, :, None] * 0.6)
    else:
        b_map, h_map, s_map = base_rgb[None, None, :], hi_rgb[None, None, :], sh_rgb[None, None, :]

    t0 = np.clip(lum / 0.18, 0.0, 1.0)[:, :, None]
    t1 = np.clip((lum - 0.18) / 0.44, 0.0, 1.0)[:, :, None]
    t2 = np.clip((lum - 0.62) / 0.38, 0.0, 1.0)[:, :, None]

    c_low = ink_rgb[None, None, :] * (1.0 - t0 * 0.35) + s_map * (t0 * 0.35)
    c_mid = s_map * (1.0 - t1) + b_map * t1
    c_hi = b_map * (1.0 - t2) + h_map * t2

    m_ink = (lum < 0.18)[:, :, None]
    m_mid = ((lum >= 0.18) & (lum < 0.62))[:, :, None]
    out[:, :, 0:3] = np.where(m_ink, c_low, np.where(m_mid, c_mid, c_hi))
    out[:, :, 3] = a
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))


def tint_kit_rgb(img, pri_rgb, sec_rgb, acc_rgb=None):
    if acc_rgb is None:
        acc_rgb = np.array([248.0, 204.0, 74.0], dtype=np.float32)
    arr = np.array(img).astype(np.float32)
    r, g, b, a = arr[:, :, 0] / 255.0, arr[:, :, 1] / 255.0, arr[:, :, 2] / 255.0, arr[:, :, 3]
    mx = np.maximum(r, np.maximum(g, b))
    is_ink = (mx < 0.16)[:, :, None]
    col = r[:, :, None] * pri_rgb[None, None, :] + g[:, :, None] * sec_rgb[None, None, :] + b[:, :, None] * acc_rgb[None, None, :]
    ink = np.array([16.0, 18.0, 24.0], dtype=np.float32)[None, None, :]
    out = np.zeros_like(arr)
    out[:, :, 0:3] = np.where(is_ink, ink, col)
    out[:, :, 3] = a
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))


def load_l(name):
    return Image.open(os.path.join(OUT_DIR, f"{name}.png")).convert("RGBA")


def composite_sample(spec):
    canvas = load_l(spec.get("bg", "bg_club"))
    skin_rgb = hex_to_rgb(SKIN_HEXES[spec["skin"]])
    hair_idx = spec["hair_col"]
    hair_rgb = hex_to_rgb(HAIR_HEXES[hair_idx])
    ombre = hex_to_rgb("#E8B94E") if hair_idx == 8 else (hex_to_rgb("#E6F0FA") if hair_idx == 9 else None)
    eye_rgb = hex_to_rgb(EYE_HEXES[spec["eye_col"]])
    pri_rgb = hex_to_rgb(spec.get("pri", "#DC2626"))
    sec_rgb = hex_to_rgb(spec.get("sec", "#F8FAFC"))

    skin_sh_tint = np.array([102.0, 38.0, 26.0], dtype=np.float32)
    skin_hi_tint = np.array([255.0, 240.0, 224.0], dtype=np.float32)
    hair_sh_tint = np.array([12.0, 12.0, 20.0], dtype=np.float32)
    hair_hi_tint = np.array([235.0, 244.0, 255.0], dtype=np.float32)

    canvas.alpha_composite(tint_ramp(load_l(f"hair_b_{spec['hair']}"), hair_rgb, hair_sh_tint, hair_hi_tint, ombre))
    canvas.alpha_composite(tint_ramp(load_l(f"face_{spec['face']}"), skin_rgb, skin_sh_tint, skin_hi_tint))

    outfit = spec.get("outfit", "kit")
    if outfit == "tuxedo":
        canvas.alpha_composite(load_l("outfit_tuxedo"))
    elif outfit == "manager":
        canvas.alpha_composite(load_l("outfit_manager"))
    else:
        canvas.alpha_composite(tint_kit_rgb(load_l(f"kit_{spec.get('kit', 0)}"), pri_rgb, sec_rgb))
        if spec.get("captain", False):
            canvas.alpha_composite(load_l("armband_captain"))

    if spec.get("detail", 0) > 0:
        canvas.alpha_composite(load_l(f"detail_{spec['detail']}"))
    if spec.get("aging", False):
        canvas.alpha_composite(load_l("aging_lines"))

    acc = spec.get("acc", 0)
    if acc in (7, 8):
        canvas.alpha_composite(load_l(f"acc_{acc}"))
    if spec.get("beard", 0) > 0:
        canvas.alpha_composite(tint_ramp(load_l(f"beard_{spec['beard']}"), hair_rgb, hair_sh_tint, hair_hi_tint))

    canvas.alpha_composite(load_l(f"eyes_base_{spec['eyes']}"))
    canvas.alpha_composite(tint_ramp(load_l(f"eyes_iris_{spec['eyes']}"), eye_rgb, np.array([10.0, 12.0, 18.0]), np.array([255.0, 255.0, 255.0])))
    canvas.alpha_composite(load_l(f"eyes_spec_{spec['eyes']}"))
    canvas.alpha_composite(tint_ramp(load_l(f"nose_{spec['nose']}"), skin_rgb, skin_sh_tint, skin_hi_tint))
    canvas.alpha_composite(load_l(f"mouth_{spec['mouth']}"))
    canvas.alpha_composite(tint_ramp(load_l(f"brow_{spec['brow']}"), hair_rgb, hair_sh_tint, hair_hi_tint))
    canvas.alpha_composite(tint_ramp(load_l(f"hair_f_{spec['hair']}"), hair_rgb, hair_sh_tint, hair_hi_tint, ombre))

    if acc in (1, 3, 4, 5, 6):
        canvas.alpha_composite(load_l(f"acc_{acc}"))
    elif acc == 2:
        canvas.alpha_composite(tint_kit_rgb(load_l("acc_2"), pri_rgb, sec_rgb))
    return canvas


def build_showcase():
    samples = [
        {"skin": 4, "face": 0, "eyes": 0, "eye_col": 0, "brow": 0, "nose": 0, "mouth": 0, "hair": 0, "hair_col": 0, "beard": 1, "detail": 0, "acc": 0, "kit": 0, "pri": "#CE1126", "sec": "#FFFFFF", "bg": "bg_intl", "captain": True},
        {"skin": 2, "face": 2, "eyes": 1, "eye_col": 4, "brow": 1, "nose": 1, "mouth": 1, "hair": 3, "hair_col": 8, "beard": 0, "detail": 3, "acc": 2, "kit": 1, "pri": "#004D98", "sec": "#A50044", "bg": "bg_club"},
        {"skin": 6, "face": 5, "eyes": 3, "eye_col": 1, "brow": 5, "nose": 2, "mouth": 2, "hair": 4, "hair_col": 0, "beard": 2, "detail": 0, "acc": 7, "kit": 2, "pri": "#FACC15", "sec": "#15803D", "bg": "bg_intl"},
        {"skin": 9, "face": 1, "eyes": 1, "eye_col": 0, "brow": 2, "nose": 2, "mouth": 3, "hair": 9, "hair_col": 0, "beard": 3, "detail": 0, "acc": 3, "kit": 0, "pri": "#0F172A", "sec": "#38BDF8", "bg": "bg_club"},
        {"skin": 1, "face": 0, "eyes": 5, "eye_col": 3, "brow": 2, "nose": 1, "mouth": 1, "hair": 2, "hair_col": 4, "beard": 4, "detail": 1, "acc": 5, "outfit": "tuxedo", "bg": "bg_gala"},
        {"skin": 3, "face": 4, "eyes": 4, "eye_col": 6, "brow": 3, "nose": 4, "mouth": 4, "hair": 6, "hair_col": 7, "beard": 7, "detail": 0, "acc": 0, "outfit": "manager", "bg": "bg_manager", "aging": True},
        {"skin": 5, "face": 3, "eyes": 2, "eye_col": 2, "brow": 0, "nose": 3, "mouth": 5, "hair": 10, "hair_col": 11, "beard": 0, "detail": 4, "acc": 1, "kit": 3, "pri": "#16A34A", "sec": "#FFFFFF", "bg": "bg_club"},
        {"skin": 7, "face": 1, "eyes": 0, "eye_col": 0, "brow": 1, "nose": 2, "mouth": 0, "hair": 11, "hair_col": 0, "beard": 6, "detail": 6, "acc": 4, "kit": 4, "pri": "#EA580C", "sec": "#111827", "bg": "bg_club"},
        {"skin": 0, "face": 5, "eyes": 3, "eye_col": 5, "brow": 4, "nose": 0, "mouth": 1, "hair": 13, "hair_col": 4, "beard": 5, "detail": 2, "acc": 8, "kit": 1, "pri": "#6CABDD", "sec": "#FFFFFF", "bg": "bg_club", "captain": True},
    ]
    os.makedirs(os.path.dirname(SHOWCASE_PATH), exist_ok=True)
    grid = Image.new("RGBA", (OUT_S * 3, OUT_S * 3), (10, 14, 22, 255))
    for i, sp in enumerate(samples):
        grid.paste(composite_sample(sp), ((i % 3) * OUT_S, (i // 3) * OUT_S))
    grid.resize((1024, 1024), Image.Resampling.LANCZOS).save(SHOWCASE_PATH, "PNG")
    print(f"Iteration 2 Showcase saved to: {SHOWCASE_PATH}")


def main():
    generate_backdrops()
    generate_faces()
    generate_eyes()
    generate_eyebrows()
    generate_noses()
    generate_mouths()
    generate_hairstyles()
    generate_beards()
    generate_details()
    generate_accessories()
    generate_kits_and_outfits()
    generate_aging_overlay()
    count = len([f for f in os.listdir(OUT_DIR) if f.endswith(".png")])
    print(f"Generated {count} Iteration-2 modular 512x512 RGBA PNG layers in {OUT_DIR}")
    build_showcase()


if __name__ == "__main__":
    main()
