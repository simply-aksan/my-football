"""
Pitch Legend v7.0 - Full Visual Upgrade Pack Asset Generator
Installs the 3 AI-generated studio images + generates the remaining 20 high-craft game assets into
Assets/Resources/Art/ (bringing Resources/Art from 58 -> 81 studio assets!):
- 4 Regional Stadium Backdrops (16:9, 1024x576): bg_stadium_asia_gbk (AI), bg_stadium_ucl_night (AI),
  bg_stadium_americas, bg_stadium_worldcup
- 6 Illustrated NPC Portraits (512x512, matching our v7.0 character art style + bespoke props!):
  npc_head_coach, npc_super_agent, npc_rival_star, npc_tv_pundit, npc_nt_manager, npc_chief_scout
- 7 Training & Physio Drill Icons (512x512):
  drill_shooting, drill_passing, drill_dribbling, drill_pace, drill_physical, drill_defending, drill_physio
- 6 Business Investments & Barber Flair Icons (512x512):
  inv_boot_brand (AI), inv_esports_team, inv_youth_academy, inv_sports_drink, inv_football_club, icon_barber_studio

Also saves a visual contact sheet to scratch/extra_v7_assets_showcase.png for direct Art Director review.
"""

import os
import sys
import math
import warnings
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

warnings.filterwarnings("ignore", category=DeprecationWarning)

PROJ_ROOT = r"c:\Users\Windows\Desktop\GAME\Football Career\PitchLegend"
ART_DIR = os.path.join(PROJ_ROOT, "Assets", "Resources", "Art")
BRAIN_DIR = r"C:\Users\Windows\.gemini\antigravity\brain\cdbe979a-c24b-4e27-aa81-bd60f40254ac"
SHOWCASE_PATH = os.path.join(BRAIN_DIR, "scratch", "extra_v7_assets_showcase.png")

sys.path.insert(0, os.path.join(PROJ_ROOT, "Tools"))
import generate_v7_character_studio as cs


def save_art(img, name, size=(512, 512)):
    os.makedirs(ART_DIR, exist_ok=True)
    if img.size != size:
        img = img.resize(size, Image.Resampling.LANCZOS)
    img.convert("RGBA").save(os.path.join(ART_DIR, f"{name}.png"), "PNG", optimize=True)


def install_ai_studio_assets():
    mapping = [
        ("bg_stadium_asia_gbk_1796542955932.jpg", "bg_stadium_asia_gbk", (1024, 576)),
        ("bg_stadium_ucl_night_1796542972083.jpg", "bg_stadium_ucl_night", (1024, 576)),
        ("inv_boot_brand_1796542960555.jpg", "inv_boot_brand", (512, 512)),
    ]
    for src_name, dst_name, target_size in mapping:
        src = os.path.join(BRAIN_DIR, src_name)
        if os.path.exists(src):
            img = Image.open(src).convert("RGBA")
            save_art(img, dst_name, target_size)
            print(f"Installed AI studio asset: {dst_name}.png ({target_size})")
        else:
            print(f"WARNING: Missing AI asset {src}")


# =============================================================================
# 1. TWO CINEMATIC 16:9 REGIONAL STADIUM BACKDROPS (Americas & World Cup Final)
# =============================================================================
def generate_stadium_backdrop(name, sky_top, sky_mid, accent_a, accent_b, is_worldcup=False):
    W, H = 1024, 576
    # Use high-res studio-rendered stadium base for cohesive photorealistic architectural depth,
    # then apply bespoke regional atmospheric lighting, sky grading, confetti or World Cup fireworks!
    base_src = os.path.join(ART_DIR, "bg_stadium_ucl_night.png" if is_worldcup else "bg_stadium_hero.png")
    if not os.path.exists(base_src):
        base_src = os.path.join(ART_DIR, "bg_stadium_asia_gbk.png")

    base_im = Image.open(base_src).convert("RGBA").resize((W, H), Image.Resampling.LANCZOS)
    if not is_worldcup:
        # Mirror horizontally so Americas cauldron has distinct architectural composition!
        base_im = base_im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    arr = np.array(base_im).astype(np.float32)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    ty = yy / float(H)

    if is_worldcup:
        # Royal Championship Gold & Emerald FIFA World Cup Final lighting grade!
        arr[:, :, 0] = np.clip(arr[:, :, 0] * 1.18 + (1.0 - ty) * 28.0, 0, 255)
        arr[:, :, 1] = np.clip(arr[:, :, 1] * 1.06 + (1.0 - ty) * 16.0, 0, 255)
        arr[:, :, 2] = np.clip(arr[:, :, 2] * 0.72, 0, 255)
    else:
        # Passionate Americas Golden Sunset & Libertadores Cauldron grade!
        arr[:, :, 0] = np.clip(arr[:, :, 0] * 1.24 + (1.0 - ty) * 48.0, 0, 255)
        arr[:, :, 1] = np.clip(arr[:, :, 1] * 0.96 + (1.0 - ty) * 18.0, 0, 255)
        arr[:, :, 2] = np.clip(arr[:, :, 2] * 0.66, 0, 255)

    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    fx = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(fx)
    rng = np.random.default_rng(2026 if is_worldcup else 1998)

    if is_worldcup:
        # Celebratory golden & emerald fireworks exploding above the World Cup Final arena!
        for fxp, fyp, fr, fcol in [
            (240, 126, 98, (255, 214, 68)),
            (512, 92, 114, (255, 232, 118)),
            (788, 124, 96, (48, 232, 178)),
            (376, 152, 66, (255, 198, 56)),
            (652, 148, 68, (255, 224, 98)),
        ]:
            fd.ellipse([fxp - fr * 0.45, fyp - fr * 0.45, fxp + fr * 0.45, fyp + fr * 0.45], fill=(*fcol, 55))
            for a_i in range(34):
                ang = (a_i / 34.0) * math.pi * 2.0 + rng.uniform(-0.05, 0.05)
                r0 = fr * rng.uniform(0.18, 0.32)
                r1 = fr * rng.uniform(0.72, 1.15)
                x0, y0 = fxp + math.cos(ang) * r0, fyp + math.sin(ang) * r0
                x1, y1 = fxp + math.cos(ang) * r1, fyp + math.sin(ang) * r1
                fd.line([(x0, y0), (x1, y1)], fill=(*fcol, 175), width=2)
                fd.ellipse([x1 - 3, y1 - 3, x1 + 3, y1 + 3], fill=(255, 252, 226, 235))
        # Subtle golden stadium trophy-light beams
        for bx in (260, 512, 764):
            fd.polygon([(bx - 18, 0), (bx + 18, 0), (bx + 115, 420), (bx - 115, 420)], fill=(255, 214, 88, 22))
    else:
        # Passionate golden-sky & cyan Americas confetti ticker-tape rain + warm stadium flares!
        for fx_p, fy_p in [(190, 290), (834, 286), (512, 240)]:
            fd.ellipse([fx_p - 120, fy_p - 85, fx_p + 120, fy_p + 85], fill=(255, 148, 42, 42))
        for _ in range(180):
            cx_c, cy_c = rng.uniform(30, W - 30), rng.uniform(25, 450)
            cc = (250, 204, 21) if rng.random() < 0.45 else ((56, 189, 248) if rng.random() < 0.5 else (255, 248, 220))
            sz = rng.uniform(4.5, 9.5)
            fd.polygon([(cx_c, cy_c), (cx_c + sz, cy_c + sz * 0.35), (cx_c + sz * 0.55, cy_c + sz * 1.15), (cx_c - sz * 0.35, cy_c + sz * 0.75)], fill=(*cc, int(rng.uniform(140, 225))))

    img.alpha_composite(fx.filter(ImageFilter.GaussianBlur(radius=0.6)))
    # Smooth dark foreground gradient for crisp card UI readability
    vig = np.array(img).astype(np.float32)
    bot_fade = np.clip((yy - 380.0) / 196.0, 0.0, 1.0)
    vig[:, :, 0:3] *= (1.0 - bot_fade * 0.58)[:, :, None]
    final = Image.fromarray(np.clip(vig, 0, 255).astype(np.uint8))
    save_art(final, name, (1024, 576))
    print(f"Generated photorealistic regional stadium backdrop: {name}.png")


# =============================================================================
# 2. 6 ILLUSTRATED NPC CHARACTER PORTRAITS (Matching v7.0 Studio Style + Props!)
# =============================================================================
def generate_npc_portraits():
    npcs = [
        # 1. Tactical Head Coach (48yo, salt-and-pepper slick hair, trimmed beard, club tracksuit & sideline headset!)
        ("npc_head_coach", {
            "skin": 2, "face": 1, "eyes": 4, "eye_col": 6, "brow": 2, "nose": 4, "mouth": 0,
            "hair": 2, "hair_col": 7, "beard": 3, "detail": 0, "acc": 0,
            "kit": 0, "pri": "#0F1E3A", "sec": "#10B981", "bg": "bg_manager", "aging": True
        }, "headset"),
        # 2. Luxury Super-Agent (38yo, slick espresso hair, smirk, gold-accent tuxedo blazer & designer glasses!)
        ("npc_super_agent", {
            "skin": 3, "face": 5, "eyes": 5, "eye_col": 1, "brow": 0, "nose": 1, "mouth": 1,
            "hair": 2, "hair_col": 1, "beard": 1, "detail": 0, "acc": 0,
            "outfit": "tuxedo", "bg": "bg_gala", "aging": False
        }, "glasses"),
        # 3. Rival Superstar Winger (22yo, sharp fade, eyebrow slit, fierce smirk, crimson-black away kit!)
        ("npc_rival_star", {
            "skin": 5, "face": 2, "eyes": 1, "eye_col": 2, "brow": 1, "nose": 0, "mouth": 1,
            "hair": 14, "hair_col": 0, "beard": 6, "detail": 1, "acc": 5,
            "kit": 4, "pri": "#DC2626", "sec": "#111827", "bg": "bg_club"
        }, "rival_glow"),
        # 4. TV Broadcast Football Pundit (36yo, sharp crop, victory grin, tailored suit + studio broadcast mic!)
        ("npc_tv_pundit", {
            "skin": 4, "face": 0, "eyes": 2, "eye_col": 0, "brow": 0, "nose": 0, "mouth": 2,
            "hair": 0, "hair_col": 1, "beard": 2, "detail": 0, "acc": 0,
            "outfit": "manager", "bg": "bg_club"
        }, "mic"),
        # 5. National Team Manager (54yo, dignified silver hair, full beard, national coat/suit + scarf!)
        ("npc_nt_manager", {
            "skin": 3, "face": 4, "eyes": 4, "eye_col": 5, "brow": 3, "nose": 4, "mouth": 4,
            "hair": 0, "hair_col": 7, "beard": 4, "detail": 0, "acc": 0,
            "outfit": "manager", "bg": "bg_intl", "aging": True
        }, "scarf"),
        # 6. European Chief Scout (42yo, sharp focus, modern crop, dark jacket & glowing scouting tablet glow!)
        ("npc_chief_scout", {
            "skin": 1, "face": 0, "eyes": 3, "eye_col": 4, "brow": 4, "nose": 1, "mouth": 0,
            "hair": 1, "hair_col": 2, "beard": 7, "detail": 0, "acc": 0,
            "outfit": "manager", "bg": "bg_manager", "aging": True
        }, "scout_glasses"),
    ]

    for name, spec, prop in npcs:
        img = cs.composite_sample(spec)
        d = ImageDraw.Draw(img)
        if prop == "headset":
            # Sleek black & emerald sideline coach headset + boom mic!
            d.arc([164, 78, 348, 250], 195, 345, fill=(28, 36, 48, 255), width=8)
            d.rounded_rectangle([156, 198, 178, 248], radius=7, fill=(22, 28, 38, 255), outline=(16, 214, 152, 245), width=3)
            d.line([(168, 244), (206, 284), (236, 288)], fill=(22, 28, 38, 255), width=4)
            d.ellipse([230, 282, 246, 294], fill=(16, 214, 152, 255), outline=(14, 18, 24, 255), width=2)
        elif prop in ("glasses", "scout_glasses"):
            ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
            od = ImageDraw.Draw(ov)
            frame_c = (242, 196, 72, 255) if prop == "glasses" else (148, 186, 218, 255)
            lens_c = (255, 224, 140, 58) if prop == "glasses" else (56, 212, 240, 56)
            od.rounded_rectangle([182, 190, 242, 220], radius=7, fill=lens_c, outline=frame_c, width=4)
            od.rounded_rectangle([270, 190, 330, 220], radius=7, fill=lens_c, outline=frame_c, width=4)
            od.line([(242, 202), (270, 202)], fill=frame_c, width=4)
            od.line([(168, 200), (182, 202)], fill=frame_c, width=3)
            od.line([(330, 202), (344, 200)], fill=frame_c, width=3)
            img.alpha_composite(ov)
        elif prop == "mic":
            # Broadcast TV mic on lower-right corner
            d.line([(388, 512), (362, 390)], fill=(30, 36, 48, 255), width=16)
            d.rounded_rectangle([344, 344, 388, 396], radius=10, fill=(22, 186, 232, 255), outline=(240, 248, 255, 255), width=3)
            d.ellipse([348, 314, 384, 356], fill=(42, 48, 60, 255), outline=(180, 196, 215, 255), width=3)
        elif prop == "scarf":
            # National Team warm touchline scarf draped over collar
            d.polygon([(180, 342), (332, 342), (318, 398), (194, 398)], fill=(198, 26, 46, 255), outline=(22, 16, 20, 255))
            d.line([(186, 366), (326, 366)], fill=(248, 206, 62, 255), width=9)
            d.polygon([(204, 392), (254, 392), (242, 512), (192, 512)], fill=(198, 26, 46, 255), outline=(22, 16, 20, 255))
            d.line([(226, 394), (216, 512)], fill=(248, 206, 62, 255), width=8)
        elif prop == "rival_glow":
            # Dramatic fiery red competitive rim accent
            arr = np.array(img).astype(np.float32)
            yy, xx = np.mgrid[0:512, 0:512].astype(np.float32)
            r = np.sqrt(((xx - 256) / 256.0) ** 2 + ((yy - 256) / 256.0) ** 2)
            ring = np.exp(-((r - 0.88) ** 2) / 0.008) * 0.65
            arr[:, :, 0] += 245 * ring
            arr[:, :, 1] += 48 * ring
            img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))

        save_art(img, name, (512, 512))
        print(f"Generated NPC portrait: {name}.png")


# =============================================================================
# 3. 7 TRAINING DRILL & PHYSIO + 5 BUSINESS & BARBER STUDIO ICONS (512x512!)
# =============================================================================
def make_obsidian_badge_base(accent_rgb, accent2_rgb):
    W = 512
    yy, xx = np.mgrid[0:W, 0:W].astype(np.float32)
    nx, ny = (xx - 256.0) / 256.0, (yy - 256.0) / 256.0
    r = np.sqrt(nx * nx + ny * ny)
    rgb = np.zeros((W, W, 4), dtype=np.float32)
    # Deep obsidian stadium studio gradient
    for c in range(3):
        rgb[:, :, c] = (14 + c * 4) * (1 - ny * 0.35)
    glow = np.exp(-r * r * 2.2) * 0.45
    ring = np.exp(-((r - 0.82) ** 2) / 0.004) * 0.55
    for c in range(3):
        rgb[:, :, c] += accent_rgb[c] * glow + accent2_rgb[c] * ring
    # Diagonal carbon micro-grid sheen
    grid = (((xx + yy) % 24) < 2).astype(np.float32) * 0.05 * np.clip(1.0 - r, 0, 1)
    for c in range(3):
        rgb[:, :, c] += 255 * grid
    rgb[:, :, 3] = 255.0
    img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    # Chamfered metallic frame accent
    d.rounded_rectangle([18, 18, W - 18, W - 18], radius=48, outline=(*accent_rgb, 210), width=6)
    d.rounded_rectangle([30, 30, W - 30, W - 30], radius=38, outline=(255, 255, 255, 55), width=2)
    return img


def draw_football(d, cx, cy, r, accent=(250, 204, 21)):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(242, 246, 252, 255), outline=(18, 24, 34, 255), width=6)
    # Shading crescent
    d.arc([cx - r + 4, cy - r + 4, cx + r - 4, cy + r - 4], 15, 135, fill=(175, 188, 206, 220), width=12)
    # Center pentagon + spoke panels
    pent = [(cx + math.cos(math.radians(a)) * r * 0.42, cy + math.sin(math.radians(a)) * r * 0.42) for a in range(-90, 270, 72)]
    d.polygon(pent, fill=(22, 28, 40, 255), outline=(*accent, 210))
    for px, py in pent:
        ang = math.atan2(py - cy, px - cx)
        d.line([(px, py), (cx + math.cos(ang) * r * 0.94, cy + math.sin(ang) * r * 0.94)], fill=(22, 28, 40, 255), width=5)


def generate_game_icons():
    # 1. drill_shooting (Blazing target corner + flaming football!)
    img = make_obsidian_badge_base((245, 158, 11), (253, 224, 71))
    d = ImageDraw.Draw(img)
    # Goal frame top-right corner + net mesh
    d.line([(165, 118), (416, 118), (416, 368)], fill=(235, 244, 255, 255), width=14)
    for k in range(1, 6):
        d.line([(185 + k * 42, 126), (185 + k * 42, 340)], fill=(255, 255, 255, 75), width=3)
        d.line([(185, 126 + k * 40), (408, 126 + k * 40)], fill=(255, 255, 255, 75), width=3)
    # Glowing bullseye target
    d.ellipse([268, 146, 388, 266], outline=(251, 146, 60, 240), width=8)
    d.ellipse([298, 176, 358, 236], outline=(253, 224, 71, 255), width=7)
    # Fiery velocity trail from bottom-left to top-right!
    d.polygon([(92, 398), (274, 198), (318, 242), (138, 424)], fill=(245, 158, 11, 160))
    d.polygon([(126, 392), (284, 210), (306, 232), (146, 408)], fill=(254, 240, 138, 215))
    draw_football(d, 316, 216, 64, (251, 146, 60))
    save_art(img, "drill_shooting")

    # 2. drill_passing (Cyan tactical curved vision laser pass!)
    img = make_obsidian_badge_base((6, 182, 212), (56, 232, 248))
    d = ImageDraw.Draw(img)
    # Curved glowing vision arc
    arc_pts = cs.poly_bezier([(98, 390), (195, 260), (312, 192), (404, 156)], 16)
    cs.draw_tapered_stroke(d, arc_pts, 10, 28, 14, (34, 211, 238, 185))
    cs.draw_tapered_stroke(d, arc_pts, 4, 10, 6, (224, 252, 255, 255))
    # Arrowhead at target
    d.polygon([(422, 148), (376, 138), (392, 186)], fill=(56, 238, 255, 255))
    # Target radar rings
    d.ellipse([348, 106, 444, 202], outline=(34, 211, 238, 215), width=5)
    draw_football(d, 148, 344, 62, (34, 211, 238))
    save_art(img, "drill_passing")

    # 3. drill_dribbling (Emerald slalom agility cones + electric zig-zag trail!)
    img = make_obsidian_badge_base((16, 185, 129), (52, 211, 153))
    d = ImageDraw.Draw(img)
    zig = cs.poly_bezier([(94, 386), (186, 286), (264, 340), (344, 224), (406, 150)], 14)
    cs.draw_tapered_stroke(d, zig, 12, 22, 10, (16, 220, 148, 205))
    cs.draw_tapered_stroke(d, zig, 4, 8, 4, (220, 255, 240, 255))
    # 3 crisp glowing training cones!
    for cx, cy in [(146, 354), (256, 286), (362, 344)]:
        d.ellipse([cx - 40, cy + 16, cx + 40, cy + 40], fill=(245, 158, 11, 255), outline=(22, 26, 34, 255), width=4)
        d.polygon([(cx - 32, cy + 26), (cx, cy - 42), (cx + 32, cy + 26)], fill=(251, 146, 60, 255), outline=(22, 26, 34, 255))
        d.line([(cx - 16, cy - 6), (cx + 16, cy - 6)], fill=(255, 250, 235, 240), width=7)
    draw_football(d, 376, 166, 54, (52, 211, 153))
    save_art(img, "drill_dribbling")

    # 4. drill_pace (Explosive orange/gold speed lightning bolt + aero cleat!)
    img = make_obsidian_badge_base((249, 115, 22), (250, 204, 21))
    d = ImageDraw.Draw(img)
    # Velocity wind streaks
    for y_s, x0, x1 in [(148, 74, 320), (206, 60, 280), (268, 70, 340), (332, 86, 300)]:
        d.line([(x0, y_s), (x1, y_s)], fill=(251, 191, 36, 190), width=10)
    # Iconic glowing lightning speed emblem
    bolt = [(286, 86), (176, 260), (256, 260), (214, 424), (366, 224), (282, 224)]
    d.polygon(bolt, fill=(250, 204, 21, 255), outline=(255, 250, 224, 255))
    d.line(bolt + [bolt[0]], fill=(24, 18, 10, 255), width=6)
    save_art(img, "drill_pace")

    # 5. drill_physical (Purple metallic kettlebell + power bar!)
    img = make_obsidian_badge_base((168, 85, 247), (216, 180, 254))
    d = ImageDraw.Draw(img)
    # Barbell plates behind
    d.rounded_rectangle([94, 238, 418, 266], radius=10, fill=(148, 163, 184, 255), outline=(18, 20, 30, 255), width=5)
    for px in (116, 146, 340, 370):
        d.rounded_rectangle([px, 166, px + 26, 338], radius=8, fill=(58, 66, 84, 255), outline=(192, 132, 252, 240), width=4)
    # Heavy matte metallic kettlebell in foreground
    d.arc([196, 134, 316, 254], 180, 360, fill=(203, 213, 225, 255), width=20)
    d.ellipse([162, 210, 350, 396], fill=(38, 42, 58, 255), outline=(192, 132, 252, 255), width=7)
    d.arc([184, 232, 328, 374], 200, 320, fill=(233, 213, 255, 190), width=10)
    save_art(img, "drill_physical")

    # 6. drill_defending (Sky-blue tactical fortress shield + crossed lock!)
    img = make_obsidian_badge_base((14, 165, 233), (56, 189, 248))
    d = ImageDraw.Draw(img)
    shield = [(256, 92), (392, 142), (378, 294), (256, 422), (134, 294), (120, 142)]
    d.polygon(shield, fill=(20, 48, 86, 255), outline=(56, 208, 255, 255))
    d.line(shield + [shield[0]], fill=(56, 208, 255, 255), width=10)
    inner_s = [(256, 124), (362, 162), (350, 282), (256, 386), (162, 282), (150, 162)]
    d.polygon(inner_s, fill=(14, 116, 184, 235), outline=(224, 248, 255, 220))
    # Bold geometric defensive chevron inside shield
    d.polygon([(192, 236), (256, 184), (320, 236), (320, 272), (256, 220), (192, 272)], fill=(236, 250, 255, 255))
    d.polygon([(204, 296), (256, 254), (308, 296), (308, 326), (256, 284), (204, 326)], fill=(125, 211, 252, 255))
    save_art(img, "drill_defending")

    # 7. drill_physio (Soothing emerald-cyan sports recovery cross + heartbeat pulse!)
    img = make_obsidian_badge_base((16, 185, 129), (34, 211, 238))
    d = ImageDraw.Draw(img)
    d.ellipse([116, 116, 396, 396], fill=(12, 54, 62, 235), outline=(52, 236, 192, 255), width=8)
    # Crisp medical cross
    d.rounded_rectangle([222, 156, 290, 356], radius=16, fill=(52, 236, 192, 255))
    d.rounded_rectangle([156, 222, 356, 290], radius=16, fill=(52, 236, 192, 255))
    # EKG stamina heartbeat wave across center!
    ekg = [(126, 256), (198, 256), (222, 198), (252, 316), (278, 228), (298, 256), (386, 256)]
    d.line(ekg, fill=(10, 28, 36, 255), width=14)
    d.line(ekg, fill=(236, 255, 250, 255), width=6)
    save_art(img, "drill_physio")

    # 8. inv_esports_team (Neon cyan-gold pro gaming controller + holographic crown!)
    img = make_obsidian_badge_base((6, 182, 212), (245, 158, 11))
    d = ImageDraw.Draw(img)
    # Holographic crown above
    crown = [(178, 174), (194, 114), (234, 146), (256, 100), (278, 146), (318, 114), (334, 174)]
    d.polygon(crown, fill=(250, 204, 21, 255), outline=(255, 248, 210, 255))
    # Sleek modern game controller
    d.rounded_rectangle([120, 218, 392, 344], radius=58, fill=(28, 36, 52, 255), outline=(56, 224, 248, 255), width=7)
    d.ellipse([104, 260, 196, 392], fill=(28, 36, 52, 255), outline=(56, 224, 248, 255), width=7)
    d.ellipse([316, 260, 408, 392], fill=(28, 36, 52, 255), outline=(56, 224, 248, 255), width=7)
    # D-pad & glowing buttons
    d.rectangle([168, 252, 192, 312], fill=(56, 224, 248, 255))
    d.rectangle([150, 270, 210, 294], fill=(56, 224, 248, 255))
    for bx, by, bc in [(332, 256, (250, 204, 21)), (358, 282, (239, 68, 68)), (332, 308, (16, 185, 129)), (306, 282, (56, 189, 248))]:
        d.ellipse([bx - 12, by - 12, bx + 12, by + 12], fill=(*bc, 255))
    save_art(img, "inv_esports_team")

    # 9. inv_youth_academy (Emerald floodlit academy training complex + rising star!)
    img = make_obsidian_badge_base((16, 185, 129), (250, 204, 21))
    d = ImageDraw.Draw(img)
    # Floodlight pitch diamond
    d.polygon([(256, 232), (416, 316), (256, 404), (96, 316)], fill=(22, 148, 76, 255), outline=(228, 252, 238, 255))
    d.line([(176, 274), (336, 360)], fill=(236, 255, 242, 220), width=4)
    # Modern glass clubhouse pavilion behind
    d.polygon([(154, 246), (256, 186), (358, 246), (358, 276), (154, 276)], fill=(28, 42, 64, 255), outline=(56, 224, 248, 255))
    d.rectangle([196, 226, 316, 266], fill=(56, 212, 240, 185))
    # Golden rising star crest above campus
    star = []
    for k in range(10):
        ang = math.radians(-90 + k * 36)
        rr = 54 if k % 2 == 0 else 24
        star.append((256 + math.cos(ang) * rr, 144 + math.sin(ang) * rr))
    d.polygon(star, fill=(250, 204, 21, 255), outline=(255, 248, 214, 255))
    save_art(img, "inv_youth_academy")

    # 10. inv_sports_drink (Sleek black & volt-cyan hydration bottle with lightning splash!)
    img = make_obsidian_badge_base((6, 182, 212), (16, 185, 129))
    d = ImageDraw.Draw(img)
    # Splash droplets arc
    for sx, sy, sr in [(144, 240, 16), (122, 294, 12), (376, 224, 18), (392, 286, 13), (358, 174, 10)]:
        d.ellipse([sx - sr, sy - sr, sx + sr, sy + sr], fill=(56, 238, 255, 220))
    # Bottle cap + neck + sculpted ergonomic sport flask
    d.rounded_rectangle([226, 88, 286, 134], radius=10, fill=(56, 228, 248, 255), outline=(14, 22, 32, 255), width=5)
    d.polygon([(224, 134), (288, 134), (324, 198), (324, 412), (188, 412), (188, 198)], fill=(20, 28, 42, 255), outline=(56, 228, 248, 255))
    d.line([(188, 198), (188, 412), (324, 412), (324, 198)], fill=(56, 228, 248, 255), width=7)
    # Glowing volt energy band + lightning emblem on bottle
    d.rectangle([194, 244, 318, 344], fill=(16, 185, 129, 235))
    d.polygon([(268, 252), (226, 302), (256, 302), (242, 340), (288, 286), (258, 286)], fill=(250, 204, 21, 255))
    save_art(img, "inv_sports_drink")

    # 11. inv_football_club (Luxury golden football club ownership crest & stadium skyline!)
    img = make_obsidian_badge_base((245, 158, 11), (253, 224, 71))
    d = ImageDraw.Draw(img)
    # Golden ceremonial shield crest + crown + soccer ball
    crest = [(256, 126), (382, 168), (366, 314), (256, 420), (146, 314), (130, 168)]
    d.polygon(crest, fill=(28, 22, 14, 255), outline=(250, 204, 21, 255))
    d.line(crest + [crest[0]], fill=(250, 204, 21, 255), width=11)
    # Laurel gold wreath arcs
    d.arc([94, 160, 418, 434], 125, 225, fill=(250, 204, 21, 220), width=12)
    d.arc([94, 160, 418, 434], -45, 55, fill=(250, 204, 21, 220), width=12)
    # Crown on top
    crown = [(194, 134), (206, 86), (236, 110), (256, 76), (276, 110), (306, 86), (318, 134)]
    d.polygon(crown, fill=(250, 204, 21, 255), outline=(255, 248, 210, 255))
    draw_football(d, 256, 268, 62, (250, 204, 21))
    save_art(img, "inv_football_club")

    # 12. icon_barber_studio (Luxury VIP Gold Barber Scissors + Styling Comb + Neon Sparkles!)
    img = make_obsidian_badge_base((245, 158, 11), (56, 224, 248))
    d = ImageDraw.Draw(img)
    # Luxury styling comb angled top-left to bottom-right
    d.line([(144, 148), (368, 372)], fill=(56, 224, 248, 255), width=24)
    for k in range(9):
        t = k / 8.0
        bx, by = 160 + t * 190, 164 + t * 190
        d.line([(bx, by), (bx + 42, by - 42)], fill=(186, 244, 255, 245), width=8)
    # Gleaming gold pro barber scissors crossing diagonally!
    d.line([(374, 136), (178, 332)], fill=(250, 204, 21, 255), width=20)
    d.line([(342, 112), (206, 362)], fill=(254, 240, 138, 255), width=16)
    d.ellipse([126, 316, 198, 388], outline=(250, 204, 21, 255), width=14)
    d.ellipse([178, 344, 246, 412], outline=(254, 240, 138, 255), width=14)
    d.ellipse([246, 246, 272, 272], fill=(255, 255, 255, 255), outline=(24, 20, 12, 255), width=4)
    # Diamond sparkles
    for sx, sy, sr in [(132, 194, 18), (384, 286, 22), (256, 116, 16)]:
        d.polygon([(sx, sy - sr), (sx + sr * 0.35, sy - sr * 0.35), (sx + sr, sy), (sx + sr * 0.35, sy + sr * 0.35), (sx, sy + sr), (sx - sr * 0.35, sy + sr * 0.35), (sx - sr, sy), (sx - sr * 0.35, sy - sr * 0.35)], fill=(255, 252, 232, 245))
    save_art(img, "icon_barber_studio")
    print("Generated all 12 training drill, physio, business & barber studio icons!")


def build_extra_showcase():
    names = [
        "npc_head_coach", "npc_super_agent", "npc_rival_star", "npc_tv_pundit", "npc_nt_manager", "npc_chief_scout",
        "drill_shooting", "drill_passing", "drill_dribbling", "drill_pace", "drill_physical", "drill_defending",
        "drill_physio", "inv_boot_brand", "inv_esports_team", "inv_youth_academy", "inv_sports_drink", "icon_barber_studio"
    ]
    cell = 256
    cols = 6
    rows = 3
    sheet = Image.new("RGBA", (cols * cell, rows * cell + 288), (10, 14, 22, 255))
    for i, nm in enumerate(names):
        p = os.path.join(ART_DIR, f"{nm}.png")
        if os.path.exists(p):
            im = Image.open(p).convert("RGBA").resize((cell, cell), Image.Resampling.LANCZOS)
            sheet.paste(im, ((i % cols) * cell, (i // cols) * cell))

    # Bottom banner strip: Americas & World Cup 16:9 stadium backdrops
    for idx, st_nm in enumerate(["bg_stadium_americas", "bg_stadium_worldcup"]):
        p = os.path.join(ART_DIR, f"{st_nm}.png")
        if os.path.exists(p):
            im = Image.open(p).convert("RGBA").resize((cols * cell // 2, 288), Image.Resampling.LANCZOS)
            sheet.paste(im, (idx * (cols * cell // 2), rows * cell))

    os.makedirs(os.path.dirname(SHOWCASE_PATH), exist_ok=True)
    sheet.save(SHOWCASE_PATH, "PNG")
    print(f"Extra assets visual showcase saved to: {SHOWCASE_PATH}")


def main():
    install_ai_studio_assets()
    generate_stadium_backdrop("bg_stadium_americas", (28, 16, 42), (168, 72, 34), (250, 204, 21), (56, 189, 248), is_worldcup=False)
    generate_stadium_backdrop("bg_stadium_worldcup", (10, 14, 34), (24, 32, 68), (250, 204, 21), (16, 214, 148), is_worldcup=True)
    generate_npc_portraits()
    generate_game_icons()
    build_extra_showcase()
    total_art = len([f for f in os.listdir(ART_DIR) if f.endswith(".png")])
    print(f"TOTAL Resources/Art PNG count: {total_art}")


if __name__ == "__main__":
    main()
