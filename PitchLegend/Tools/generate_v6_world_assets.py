import os
import json
import math
from PIL import Image, ImageDraw, ImageFont, ImageFilter

BASE_DIR = r"c:\Users\Windows\Desktop\GAME\Football Career\PitchLegend"
FLAGS_DIR = os.path.join(BASE_DIR, "Assets", "Resources", "Flags")
CRESTS_DIR = os.path.join(BASE_DIR, "Assets", "Resources", "Crests")
ART_DIR = os.path.join(BASE_DIR, "Assets", "Resources", "Art")
STREAMING_DIR = os.path.join(BASE_DIR, "Assets", "StreamingAssets")

os.makedirs(FLAGS_DIR, exist_ok=True)
os.makedirs(CRESTS_DIR, exist_ok=True)
os.makedirs(ART_DIR, exist_ok=True)
os.makedirs(STREAMING_DIR, exist_ok=True)


def hex_rgba(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def lerp_col(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(len(c1)))


def star_points(cx, cy, r_outer, r_inner=None, points=5, rot_deg=-90):
    if r_inner is None:
        r_inner = r_outer * 0.382
    pts = []
    for i in range(points * 2):
        r = r_outer if i % 2 == 0 else r_inner
        ang = math.radians(rot_deg + i * (180.0 / points))
        pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    return pts


def finalize_flag(canvas, slug):
    # Add crisp subtle inner glass border matching existing 180x120 flags
    W, H = canvas.size
    bdr = ImageDraw.Draw(canvas)
    bdr.rectangle([0, 0, W - 1, H - 1], outline=(255, 255, 255, 78), width=3)
    out = canvas.resize((180, 120), Image.Resampling.LANCZOS)
    path = os.path.join(FLAGS_DIR, f"flag_{slug}.png")
    out.save(path)


def generate_new_flags():
    W, H = 360, 240

    # 1. Vietnam
    im = Image.new("RGBA", (W, H), hex_rgba("#DA251D"))
    d = ImageDraw.Draw(im)
    d.polygon(star_points(W / 2, H / 2, 72), fill=hex_rgba("#FFFF00"))
    finalize_flag(im, "vietnam")

    # 2. Singapore
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, H // 2], fill=hex_rgba("#EF3340"))
    d.ellipse([52, 22, 142, 112], fill=hex_rgba("#FFFFFF"))
    d.ellipse([70, 22, 156, 112], fill=hex_rgba("#EF3340"))
    for i in range(5):
        ang = math.radians(-90 + i * 72)
        sx = 122 + math.cos(ang) * 24
        sy = 67 + math.sin(ang) * 24
        d.polygon(star_points(sx, sy, 9), fill=hex_rgba("#FFFFFF"))
    finalize_flag(im, "singapore")

    # 3. Philippines
    im = Image.new("RGBA", (W, H), hex_rgba("#0038A8"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, H // 2, W, H], fill=hex_rgba("#CE1126"))
    d.polygon([(0, 0), (170, H // 2), (0, H)], fill=hex_rgba("#FFFFFF"))
    d.ellipse([42, H // 2 - 24, 90, H // 2 + 24], fill=hex_rgba("#FCD116"))
    for ang_d in range(0, 360, 45):
        a = math.radians(ang_d)
        d.line([(66, H // 2), (66 + math.cos(a) * 38, H // 2 + math.sin(a) * 38)], fill=hex_rgba("#FCD116"), width=4)
    for sx, sy in [(22, 34), (22, H - 34), (138, H // 2)]:
        d.polygon(star_points(sx, sy, 11), fill=hex_rgba("#FCD116"))
    finalize_flag(im, "philippines")

    # 4. Iran
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, H // 3], fill=hex_rgba("#239F40"))
    d.rectangle([0, 2 * H // 3, W, H], fill=hex_rgba("#DA0000"))
    d.ellipse([W // 2 - 26, H // 2 - 26, W // 2 + 26, H // 2 + 26], outline=hex_rgba("#DA0000"), width=6)
    d.line([(W // 2, H // 2 - 28), (W // 2, H // 2 + 28)], fill=hex_rgba("#DA0000"), width=5)
    finalize_flag(im, "iran")

    # 5. Qatar
    im = Image.new("RGBA", (W, H), hex_rgba("#8A1538"))
    d = ImageDraw.Draw(im)
    pts = [(0, 0), (105, 0)]
    steps = 9
    for i in range(steps):
        y0 = i * (H / steps)
        ym = y0 + (H / steps) * 0.5
        y1 = (i + 1) * (H / steps)
        pts.append((132, ym))
        pts.append((105, y1))
    pts.append((0, H))
    d.polygon(pts, fill=hex_rgba("#FFFFFF"))
    finalize_flag(im, "qatar")

    # 6. Uzbekistan
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, 76], fill=hex_rgba("#0099B5"))
    d.rectangle([0, 76, W, 84], fill=hex_rgba("#CE1126"))
    d.rectangle([0, 156, W, 164], fill=hex_rgba("#CE1126"))
    d.rectangle([0, 164, W, H], fill=hex_rgba("#1EB53A"))
    d.ellipse([36, 16, 80, 60], fill=hex_rgba("#FFFFFF"))
    d.ellipse([46, 16, 88, 60], fill=hex_rgba("#0099B5"))
    finalize_flag(im, "uzbekistan")

    # 7. Iraq
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, H // 3], fill=hex_rgba("#CE1126"))
    d.rectangle([0, 2 * H // 3, W, H], fill=hex_rgba("#000000"))
    d.rectangle([W // 2 - 58, H // 2 - 10, W // 2 + 58, H // 2 + 10], fill=hex_rgba("#007A3D"))
    finalize_flag(im, "iraq")

    # 8. Turkey
    im = Image.new("RGBA", (W, H), hex_rgba("#E30A17"))
    d = ImageDraw.Draw(im)
    d.ellipse([86, 60, 206, 180], fill=hex_rgba("#FFFFFF"))
    d.ellipse([112, 72, 208, 168], fill=hex_rgba("#E30A17"))
    d.polygon(star_points(218, 120, 30, rot_deg=-18), fill=hex_rgba("#FFFFFF"))
    finalize_flag(im, "turkey")

    # 9. Switzerland
    im = Image.new("RGBA", (W, H), hex_rgba("#D52B1E"))
    d = ImageDraw.Draw(im)
    d.rectangle([W // 2 - 24, 44, W // 2 + 24, H - 44], fill=hex_rgba("#FFFFFF"))
    d.rectangle([W // 2 - 76, H // 2 - 24, W // 2 + 76, H // 2 + 24], fill=hex_rgba("#FFFFFF"))
    finalize_flag(im, "switzerland")

    # 10. Denmark
    im = Image.new("RGBA", (W, H), hex_rgba("#C8102E"))
    d = ImageDraw.Draw(im)
    d.rectangle([108, 0, 144, H], fill=hex_rgba("#FFFFFF"))
    d.rectangle([0, H // 2 - 18, W, H // 2 + 18], fill=hex_rgba("#FFFFFF"))
    finalize_flag(im, "denmark")

    # 11. Austria
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, H // 3], fill=hex_rgba("#ED2939"))
    d.rectangle([0, 2 * H // 3, W, H], fill=hex_rgba("#ED2939"))
    finalize_flag(im, "austria")

    # 12. Poland
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, H // 2, W, H], fill=hex_rgba("#DC143C"))
    finalize_flag(im, "poland")

    # 13. Scotland
    im = Image.new("RGBA", (W, H), hex_rgba("#005EB8"))
    d = ImageDraw.Draw(im)
    d.line([(0, 0), (W, H)], fill=hex_rgba("#FFFFFF"), width=42)
    d.line([(0, H), (W, 0)], fill=hex_rgba("#FFFFFF"), width=42)
    finalize_flag(im, "scotland")

    # 14. Serbia
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, H // 3], fill=hex_rgba("#C6363C"))
    d.rectangle([0, H // 3, W, 2 * H // 3], fill=hex_rgba("#0C4076"))
    d.rectangle([92, 68, 144, 156], fill=hex_rgba("#C6363C"), outline=hex_rgba("#FACC15"), width=4)
    finalize_flag(im, "serbia")

    # 15. Ukraine
    im = Image.new("RGBA", (W, H), hex_rgba("#0057B7"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, H // 2, W, H], fill=hex_rgba("#FFD700"))
    finalize_flag(im, "ukraine")

    # 16. Chile
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, H // 2, W, H], fill=hex_rgba("#D52B1E"))
    d.rectangle([0, 0, 120, H // 2], fill=hex_rgba("#0039A6"))
    d.polygon(star_points(60, 60, 32), fill=hex_rgba("#FFFFFF"))
    finalize_flag(im, "chile")

    # 17. Ecuador
    im = Image.new("RGBA", (W, H), hex_rgba("#FFD100"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, H // 2, W, 3 * H // 4], fill=hex_rgba("#0072CE"))
    d.rectangle([0, 3 * H // 4, W, H], fill=hex_rgba("#EF3340"))
    d.ellipse([W // 2 - 28, H // 2 - 34, W // 2 + 28, H // 2 + 28], fill=hex_rgba("#8B5A2B"), outline=hex_rgba("#FFD100"), width=4)
    finalize_flag(im, "ecuador")

    # 18. Canada
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 90, H], fill=hex_rgba("#FF0000"))
    d.rectangle([W - 90, 0, W, H], fill=hex_rgba("#FF0000"))
    # Crisp stylized maple leaf polygon
    cx, cy = W // 2, H // 2
    leaf = [
        (cx, cy - 64), (cx + 16, cy - 34), (cx + 36, cy - 40), (cx + 28, cy - 12),
        (cx + 58, cy - 16), (cx + 44, cy + 10), (cx + 52, cy + 22), (cx + 14, cy + 28),
        (cx + 6, cy + 64), (cx - 6, cy + 64), (cx - 14, cy + 28), (cx - 52, cy + 22),
        (cx - 44, cy + 10), (cx - 58, cy - 16), (cx - 28, cy - 12), (cx - 36, cy - 40),
        (cx - 16, cy - 34)
    ]
    d.polygon(leaf, fill=hex_rgba("#FF0000"))
    finalize_flag(im, "canada")

    # 19. Ivory Coast
    im = Image.new("RGBA", (W, H), hex_rgba("#FFFFFF"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W // 3, H], fill=hex_rgba("#F77F00"))
    d.rectangle([2 * W // 3, 0, W, H], fill=hex_rgba("#009E60"))
    finalize_flag(im, "ivory_coast")

    # 20. Cameroon
    im = Image.new("RGBA", (W, H), hex_rgba("#CE1126"))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W // 3, H], fill=hex_rgba("#007A5E"))
    d.rectangle([2 * W // 3, 0, W, H], fill=hex_rgba("#FCD116"))
    d.polygon(star_points(W // 2, H // 2, 34), fill=hex_rgba("#FCD116"))
    finalize_flag(im, "cameroon")

    print("Generated 20 new HD flags.")


NATIONS = [
    {"name": "Indonesia", "code": "IDN", "confederation": 1, "rating": 67, "isAsean": True},
    {"name": "England", "code": "ENG", "confederation": 0, "rating": 88, "isAsean": False},
    {"name": "Spain", "code": "ESP", "confederation": 0, "rating": 90, "isAsean": False},
    {"name": "Brazil", "code": "BRA", "confederation": 2, "rating": 87, "isAsean": False},
    {"name": "Argentina", "code": "ARG", "confederation": 2, "rating": 90, "isAsean": False},
    {"name": "France", "code": "FRA", "confederation": 0, "rating": 89, "isAsean": False},
    {"name": "Germany", "code": "GER", "confederation": 0, "rating": 87, "isAsean": False},
    {"name": "Italy", "code": "ITA", "confederation": 0, "rating": 85, "isAsean": False},
    {"name": "Portugal", "code": "POR", "confederation": 0, "rating": 87, "isAsean": False},
    {"name": "Netherlands", "code": "NED", "confederation": 0, "rating": 85, "isAsean": False},
    {"name": "Japan", "code": "JPN", "confederation": 1, "rating": 81, "isAsean": False},
    {"name": "South Korea", "code": "KOR", "confederation": 1, "rating": 79, "isAsean": False},
    {"name": "Belgium", "code": "BEL", "confederation": 0, "rating": 83, "isAsean": False},
    {"name": "Croatia", "code": "CRO", "confederation": 0, "rating": 82, "isAsean": False},
    {"name": "Morocco", "code": "MAR", "confederation": 3, "rating": 82, "isAsean": False},
    {"name": "Nigeria", "code": "NGA", "confederation": 3, "rating": 79, "isAsean": False},
    {"name": "Senegal", "code": "SEN", "confederation": 3, "rating": 80, "isAsean": False},
    {"name": "USA", "code": "USA", "confederation": 2, "rating": 78, "isAsean": False},
    {"name": "Mexico", "code": "MEX", "confederation": 2, "rating": 78, "isAsean": False},
    {"name": "Uruguay", "code": "URU", "confederation": 2, "rating": 84, "isAsean": False},
    {"name": "Colombia", "code": "COL", "confederation": 2, "rating": 84, "isAsean": False},
    {"name": "Norway", "code": "NOR", "confederation": 0, "rating": 80, "isAsean": False},
    {"name": "Sweden", "code": "SWE", "confederation": 0, "rating": 78, "isAsean": False},
    {"name": "Egypt", "code": "EGY", "confederation": 3, "rating": 78, "isAsean": False},
    {"name": "Australia", "code": "AUS", "confederation": 1, "rating": 76, "isAsean": False},
    {"name": "Saudi Arabia", "code": "KSA", "confederation": 1, "rating": 74, "isAsean": False},
    {"name": "Thailand", "code": "THA", "confederation": 1, "rating": 68, "isAsean": True},
    {"name": "Malaysia", "code": "MAS", "confederation": 1, "rating": 65, "isAsean": True},
    {"name": "Vietnam", "code": "VIE", "confederation": 1, "rating": 68, "isAsean": True},
    {"name": "Singapore", "code": "SGP", "confederation": 1, "rating": 62, "isAsean": True},
    {"name": "Philippines", "code": "PHI", "confederation": 1, "rating": 64, "isAsean": True},
    {"name": "Iran", "code": "IRN", "confederation": 1, "rating": 78, "isAsean": False},
    {"name": "Qatar", "code": "QAT", "confederation": 1, "rating": 75, "isAsean": False},
    {"name": "Uzbekistan", "code": "UZB", "confederation": 1, "rating": 74, "isAsean": False},
    {"name": "Iraq", "code": "IRQ", "confederation": 1, "rating": 73, "isAsean": False},
    {"name": "Turkey", "code": "TUR", "confederation": 0, "rating": 81, "isAsean": False},
    {"name": "Switzerland", "code": "SUI", "confederation": 0, "rating": 81, "isAsean": False},
    {"name": "Denmark", "code": "DEN", "confederation": 0, "rating": 80, "isAsean": False},
    {"name": "Austria", "code": "AUT", "confederation": 0, "rating": 80, "isAsean": False},
    {"name": "Poland", "code": "POL", "confederation": 0, "rating": 78, "isAsean": False},
    {"name": "Scotland", "code": "SCO", "confederation": 0, "rating": 76, "isAsean": False},
    {"name": "Serbia", "code": "SRB", "confederation": 0, "rating": 78, "isAsean": False},
    {"name": "Ukraine", "code": "UKR", "confederation": 0, "rating": 78, "isAsean": False},
    {"name": "Chile", "code": "CHI", "confederation": 2, "rating": 77, "isAsean": False},
    {"name": "Ecuador", "code": "ECU", "confederation": 2, "rating": 79, "isAsean": False},
    {"name": "Canada", "code": "CAN", "confederation": 2, "rating": 77, "isAsean": False},
    {"name": "Ivory Coast", "code": "CIV", "confederation": 3, "rating": 79, "isAsean": False},
    {"name": "Cameroon", "code": "CMR", "confederation": 3, "rating": 77, "isAsean": False},
]

LEAGUES = [
    {
        "id": "lg_epl", "name": "Premier League", "shortName": "EPL", "country": "England",
        "confederation": 0, "tier": 1, "legacyTier": 1, "leagueCoefficient": 2.0,
        "promoteCount": 0, "relegateCount": 3, "promoteToLeagueId": "", "relegateToLeagueId": "lg_championship",
        "continentalSpots": 4, "baseSalaryMin": 38000, "baseSalaryMax": 175000, "championPrize": 350000
    },
    {
        "id": "lg_championship", "name": "EFL Championship", "shortName": "CHAMP", "country": "England",
        "confederation": 0, "tier": 2, "legacyTier": 2, "leagueCoefficient": 1.0,
        "promoteCount": 3, "relegateCount": 0, "promoteToLeagueId": "lg_epl", "relegateToLeagueId": "",
        "continentalSpots": 0, "baseSalaryMin": 9000, "baseSalaryMax": 32000, "championPrize": 95000
    },
    {
        "id": "lg_laliga", "name": "LaLiga EA Sports", "shortName": "LALIGA", "country": "Spain",
        "confederation": 0, "tier": 1, "legacyTier": 1, "leagueCoefficient": 2.0,
        "promoteCount": 0, "relegateCount": 0, "promoteToLeagueId": "", "relegateToLeagueId": "",
        "continentalSpots": 4, "baseSalaryMin": 32000, "baseSalaryMax": 170000, "championPrize": 330000
    },
    {
        "id": "lg_seriea", "name": "Serie A Enilive", "shortName": "SERIE A", "country": "Italy",
        "confederation": 0, "tier": 1, "legacyTier": 1, "leagueCoefficient": 2.0,
        "promoteCount": 0, "relegateCount": 0, "promoteToLeagueId": "", "relegateToLeagueId": "",
        "continentalSpots": 4, "baseSalaryMin": 28000, "baseSalaryMax": 145000, "championPrize": 290000
    },
    {
        "id": "lg_bundesliga", "name": "Bundesliga", "shortName": "BUNDES", "country": "Germany",
        "confederation": 0, "tier": 1, "legacyTier": 1, "leagueCoefficient": 2.0,
        "promoteCount": 0, "relegateCount": 0, "promoteToLeagueId": "", "relegateToLeagueId": "",
        "continentalSpots": 4, "baseSalaryMin": 28000, "baseSalaryMax": 150000, "championPrize": 300000
    },
    {
        "id": "lg_ligue1", "name": "Ligue 1 McDonald's", "shortName": "LIGUE 1", "country": "France",
        "confederation": 0, "tier": 1, "legacyTier": 1, "leagueCoefficient": 2.0,
        "promoteCount": 0, "relegateCount": 0, "promoteToLeagueId": "", "relegateToLeagueId": "",
        "continentalSpots": 3, "baseSalaryMin": 22000, "baseSalaryMax": 140000, "championPrize": 260000
    },
    {
        "id": "lg_euro_challengers", "name": "European Challengers", "shortName": "EURO CH", "country": "Europe",
        "confederation": 0, "tier": 1, "legacyTier": 2, "leagueCoefficient": 1.5,
        "promoteCount": 0, "relegateCount": 0, "promoteToLeagueId": "", "relegateToLeagueId": "",
        "continentalSpots": 3, "baseSalaryMin": 14000, "baseSalaryMax": 52000, "championPrize": 145000
    },
    {
        "id": "lg_liga1", "name": "BRI Liga 1 Indonesia", "shortName": "LIGA 1", "country": "Indonesia",
        "confederation": 1, "tier": 1, "legacyTier": 3, "leagueCoefficient": 1.0,
        "promoteCount": 0, "relegateCount": 3, "promoteToLeagueId": "", "relegateToLeagueId": "lg_liga2",
        "continentalSpots": 2, "baseSalaryMin": 2600, "baseSalaryMax": 14500, "championPrize": 55000
    },
    {
        "id": "lg_liga2", "name": "Pegadaian Liga 2", "shortName": "LIGA 2", "country": "Indonesia",
        "confederation": 1, "tier": 2, "legacyTier": 3, "leagueCoefficient": 1.0,
        "promoteCount": 3, "relegateCount": 0, "promoteToLeagueId": "lg_liga1", "relegateToLeagueId": "",
        "continentalSpots": 0, "baseSalaryMin": 1100, "baseSalaryMax": 4200, "championPrize": 22000
    },
    {
        "id": "lg_asia_elite", "name": "Asian Elite League", "shortName": "ASIA", "country": "Asia",
        "confederation": 1, "tier": 1, "legacyTier": 2, "leagueCoefficient": 1.5,
        "promoteCount": 0, "relegateCount": 0, "promoteToLeagueId": "", "relegateToLeagueId": "",
        "continentalSpots": 6, "baseSalaryMin": 12000, "baseSalaryMax": 95000, "championPrize": 180000
    },
    {
        "id": "lg_americas", "name": "Americas Pro League", "shortName": "AMERICAS", "country": "Americas",
        "confederation": 2, "tier": 1, "legacyTier": 2, "leagueCoefficient": 1.5,
        "promoteCount": 0, "relegateCount": 0, "promoteToLeagueId": "", "relegateToLeagueId": "",
        "continentalSpots": 8, "baseSalaryMin": 11000, "baseSalaryMax": 68000, "championPrize": 160000
    },
]

# Format: id|name|shortName|leagueId|legacyTier|rating|facilities|primary|secondary
RAW_CLUBS = [
    # 1. Premier League (20)
    "c_man_city|Manchester City|MCI|lg_epl|1|90|5|#38BDF8|#1E3A8A",
    "c_liverpool|Liverpool FC|LIV|lg_epl|1|89|5|#DC2626|#F8FAFC",
    "c_arsenal|Arsenal FC|ARS|lg_epl|1|88|5|#EF4444|#F8FAFC",
    "c_chelsea|Chelsea FC|CHE|lg_epl|1|85|5|#1D4ED8|#F8FAFC",
    "c_aston_villa|Aston Villa|AVL|lg_epl|1|82|4|#7F1D1D|#38BDF8",
    "c_newcastle|Newcastle United|NEW|lg_epl|1|82|4|#111827|#F8FAFC",
    "c_tottenham|Tottenham Hotspur|TOT|lg_epl|1|82|5|#F8FAFC|#1E293B",
    "c_man_utd|Manchester United|MUN|lg_epl|1|81|5|#DC2626|#111827",
    "c_brighton|Brighton & Hove Albion|BHA|lg_epl|1|79|4|#0284C7|#F8FAFC",
    "c_west_ham|West Ham United|WHU|lg_epl|1|78|4|#7F1D1D|#38BDF8",
    "c_crystal_palace|Crystal Palace|CRY|lg_epl|1|78|4|#1D4ED8|#DC2626",
    "c_fulham|Fulham FC|FUL|lg_epl|1|78|4|#F8FAFC|#111827",
    "c_nottm_forest|Nottingham Forest|NFO|lg_epl|1|78|4|#DC2626|#F8FAFC",
    "c_bournemouth|AFC Bournemouth|BOU|lg_epl|1|77|3|#DC2626|#111827",
    "c_brentford|Brentford FC|BRE|lg_epl|1|77|3|#DC2626|#F8FAFC",
    "c_everton|Everton FC|EVE|lg_epl|1|76|4|#1D4ED8|#F8FAFC",
    "c_wolves|Wolverhampton|WOL|lg_epl|1|76|4|#F59E0B|#111827",
    "c_leeds|Leeds United|LEE|lg_epl|1|75|4|#F8FAFC|#FACC15",
    "c_burnley|Burnley FC|BUR|lg_epl|1|74|3|#7F1D1D|#38BDF8",
    "c_sunderland|Sunderland AFC|SUN|lg_epl|1|74|4|#DC2626|#F8FAFC",

    # 2. EFL Championship (18)
    "c_leicester|Leicester City|LEI|lg_championship|2|75|4|#1D4ED8|#FACC15",
    "c_ipswich|Ipswich Town|IPS|lg_championship|2|74|3|#1D4ED8|#F8FAFC",
    "c_southampton|Southampton FC|SOU|lg_championship|2|74|4|#DC2626|#F8FAFC",
    "c_sheff_utd|Sheffield United|SHU|lg_championship|2|73|3|#DC2626|#111827",
    "c_coventry|Coventry City|COV|lg_championship|2|72|3|#38BDF8|#F8FAFC",
    "c_middlesbrough|Middlesbrough FC|MID|lg_championship|2|72|3|#DC2626|#F8FAFC",
    "c_west_brom|West Bromwich Albion|WBA|lg_championship|2|71|3|#1E3A8A|#F8FAFC",
    "c_norwich|Norwich City|NOR|lg_championship|2|71|3|#FACC15|#15803D",
    "c_birmingham|Birmingham City|BIR|lg_championship|2|71|3|#1D4ED8|#F8FAFC",
    "c_wrexham|Wrexham AFC|WRX|lg_championship|2|70|3|#DC2626|#F8FAFC",
    "c_watford|Watford FC|WAT|lg_championship|2|70|3|#FACC15|#111827",
    "c_blackburn|Blackburn Rovers|ROV|lg_championship|2|70|3|#2563EB|#F8FAFC",
    "c_bristol_city|Bristol City|BRC|lg_championship|2|70|3|#DC2626|#F8FAFC",
    "c_millwall|Millwall FC|MIL|lg_championship|2|69|3|#1E3A8A|#F8FAFC",
    "c_swansea|Swansea City|SWA|lg_championship|2|69|3|#F8FAFC|#111827",
    "c_stoke|Stoke City|STK|lg_championship|2|69|3|#DC2626|#F8FAFC",
    "c_qpr|Queens Park Rangers|QPR|lg_championship|2|68|3|#2563EB|#F8FAFC",
    "c_hull|Hull City|HUL|lg_championship|2|68|3|#F59E0B|#111827",

    # 3. LaLiga EA Sports (20)
    "c_real_madrid|Real Madrid|RMA|lg_laliga|1|91|5|#F8FAFC|#D97706",
    "c_barcelona|FC Barcelona|BAR|lg_laliga|1|89|5|#1D4ED8|#B91C1C",
    "c_atletico|Atletico Madrid|ATM|lg_laliga|1|85|5|#DC2626|#F8FAFC",
    "c_athletic_bilbao|Athletic Club|ATH|lg_laliga|1|82|4|#DC2626|#F8FAFC",
    "c_villarreal|Villarreal CF|VIL|lg_laliga|1|81|4|#FACC15|#1E3A8A",
    "c_real_sociedad|Real Sociedad|RSO|lg_laliga|1|80|4|#2563EB|#F8FAFC",
    "c_real_betis|Real Betis|BET|lg_laliga|1|80|4|#16A34A|#F8FAFC",
    "c_girona|Girona FC|GIR|lg_laliga|1|78|4|#DC2626|#F8FAFC",
    "c_sevilla|Sevilla FC|SEV|lg_laliga|1|78|4|#F8FAFC|#DC2626",
    "c_valencia|Valencia CF|VAL|lg_laliga|1|77|4|#F8FAFC|#111827",
    "c_celta_vigo|Celta Vigo|CEL|lg_laliga|1|77|3|#38BDF8|#F8FAFC",
    "c_osasuna|CA Osasuna|OSA|lg_laliga|1|77|3|#B91C1C|#1E3A8A",
    "c_mallorca|RCD Mallorca|MLL|lg_laliga|1|76|3|#DC2626|#111827",
    "c_rayo|Rayo Vallecano|RAY|lg_laliga|1|76|3|#F8FAFC|#DC2626",
    "c_getafe|Getafe CF|GET|lg_laliga|1|75|3|#1D4ED8|#F8FAFC",
    "c_alaves|Deportivo Alaves|ALA|lg_laliga|1|75|3|#1D4ED8|#F8FAFC",
    "c_espanyol|RCD Espanyol|ESP|lg_laliga|1|75|3|#2563EB|#F8FAFC",
    "c_levante|Levante UD|LUD|lg_laliga|1|74|3|#1E3A8A|#B91C1C",
    "c_elche|Elche CF|ELC|lg_laliga|1|74|3|#F8FAFC|#16A34A",
    "c_real_oviedo|Real Oviedo|OVI|lg_laliga|1|74|3|#1D4ED8|#FACC15",

    # 4. Serie A Enilive (20)
    "c_inter|Inter Milan|INT|lg_seriea|1|88|5|#1D4ED8|#0F172A",
    "c_napoli|SSC Napoli|NAP|lg_seriea|1|85|4|#0EA5E9|#F8FAFC",
    "c_ac_milan|AC Milan|ACM|lg_seriea|1|84|5|#DC2626|#111827",
    "c_juventus|Juventus FC|JUV|lg_seriea|1|84|5|#F8FAFC|#111827",
    "c_atalanta|Atalanta BC|ATA|lg_seriea|1|83|4|#1D4ED8|#111827",
    "c_roma|AS Roma|ROM|lg_seriea|1|81|4|#991B1B|#F59E0B",
    "c_lazio|SS Lazio|LAZ|lg_seriea|1|81|4|#38BDF8|#F8FAFC",
    "c_fiorentina|ACF Fiorentina|FIO|lg_seriea|1|80|4|#7C3AED|#F8FAFC",
    "c_bologna|Bologna FC|BOL|lg_seriea|1|80|4|#B91C1C|#1E3A8A",
    "c_como|Como 1907|COM|lg_seriea|1|77|4|#2563EB|#F8FAFC",
    "c_torino|Torino FC|TOR|lg_seriea|1|77|3|#7F1D1D|#F8FAFC",
    "c_udinese|Udinese Calcio|UDI|lg_seriea|1|76|3|#111827|#F8FAFC",
    "c_genoa|Genoa CFC|GEN|lg_seriea|1|76|3|#B91C1C|#1E3A8A",
    "c_parma|Parma Calcio|PAR|lg_seriea|1|75|3|#FACC15|#1D4ED8",
    "c_cagliari|Cagliari Calcio|CAG|lg_seriea|1|75|3|#B91C1C|#1E3A8A",
    "c_sassuolo|US Sassuolo|SAS|lg_seriea|1|75|3|#16A34A|#111827",
    "c_hellas_verona|Hellas Verona|VER|lg_seriea|1|74|3|#1E3A8A|#FACC15",
    "c_lecce|US Lecce|LEC|lg_seriea|1|74|3|#FACC15|#DC2626",
    "c_pisa|Pisa SC|PIS|lg_seriea|1|73|3|#1E3A8A|#111827",
    "c_cremonese|US Cremonese|CRE|lg_seriea|1|73|3|#DC2626|#94A3B8",

    # 5. Bundesliga (18)
    "c_bayern|Bayern Munich|BAY|lg_bundesliga|1|89|5|#DC2626|#2563EB",
    "c_leverkusen|Bayer Leverkusen|LEV|lg_bundesliga|1|85|5|#111827|#DC2626",
    "c_dortmund|Borussia Dortmund|BVB|lg_bundesliga|1|84|5|#FACC15|#111827",
    "c_leipzig|RB Leipzig|RBL|lg_bundesliga|1|82|5|#F8FAFC|#DC2626",
    "c_frankfurt|Eintracht Frankfurt|SGE|lg_bundesliga|1|81|4|#DC2626|#111827",
    "c_stuttgart|VfB Stuttgart|VFB|lg_bundesliga|1|80|4|#F8FAFC|#DC2626",
    "c_freiburg|SC Freiburg|SCF|lg_bundesliga|1|79|4|#DC2626|#111827",
    "c_wolfsburg|VfL Wolfsburg|WOB|lg_bundesliga|1|78|4|#22C55E|#F8FAFC",
    "c_gladbach|Borussia M'gladbach|BMG|lg_bundesliga|1|78|4|#F8FAFC|#16A34A",
    "c_mainz|Mainz 05|M05|lg_bundesliga|1|77|3|#DC2626|#F8FAFC",
    "c_werder|Werder Bremen|SVW|lg_bundesliga|1|77|4|#16A34A|#F8FAFC",
    "c_hoffenheim|TSG Hoffenheim|TSG|lg_bundesliga|1|76|4|#2563EB|#F8FAFC",
    "c_augsburg|FC Augsburg|FCA|lg_bundesliga|1|76|3|#DC2626|#16A34A",
    "c_union_berlin|Union Berlin|FCU|lg_bundesliga|1|76|3|#DC2626|#F8FAFC",
    "c_koln|1. FC Koln|KOE|lg_bundesliga|1|75|4|#DC2626|#F8FAFC",
    "c_hamburger|Hamburger SV|HSV|lg_bundesliga|1|75|4|#1D4ED8|#F8FAFC",
    "c_st_pauli|FC St. Pauli|STP|lg_bundesliga|1|74|3|#78350F|#F8FAFC",
    "c_heidenheim|FC Heidenheim|HDH|lg_bundesliga|1|74|3|#DC2626|#1D4ED8",

    # 6. Ligue 1 McDonald's (18)
    "c_psg|Paris Saint-Germain|PSG|lg_ligue1|1|88|5|#1E3A8A|#DC2626",
    "c_monaco|AS Monaco|MON|lg_ligue1|1|82|4|#DC2626|#F8FAFC",
    "c_marseille|Olympique Marseille|OM|lg_ligue1|1|82|4|#F8FAFC|#38BDF8",
    "c_lille|LOSC Lille|LIL|lg_ligue1|1|81|4|#DC2626|#1E3A8A",
    "c_lyon|Olympique Lyonnais|OL|lg_ligue1|1|80|4|#F8FAFC|#1D4ED8",
    "c_nice|OGC Nice|NIC|lg_ligue1|1|79|4|#DC2626|#111827",
    "c_lens|RC Lens|RCL|lg_ligue1|1|78|4|#DC2626|#FACC15",
    "c_rennes|Stade Rennais|REN|lg_ligue1|1|78|4|#DC2626|#111827",
    "c_strasbourg|RC Strasbourg|STR|lg_ligue1|1|77|3|#2563EB|#F8FAFC",
    "c_brest|Stade Brestois|SB29|lg_ligue1|1|77|3|#DC2626|#F8FAFC",
    "c_toulouse|Toulouse FC|TFC|lg_ligue1|1|76|3|#7C3AED|#F8FAFC",
    "c_nantes|FC Nantes|FCN|lg_ligue1|1|75|3|#FACC15|#16A34A",
    "c_auxerre|AJ Auxerre|AJA|lg_ligue1|1|74|3|#F8FAFC|#2563EB",
    "c_lorient|FC Lorient|FCL|lg_ligue1|1|74|3|#EA580C|#111827",
    "c_paris_fc|Paris FC|PFC|lg_ligue1|1|74|3|#1E3A8A|#F8FAFC",
    "c_angers|Angers SCO|SCO|lg_ligue1|1|73|3|#111827|#F8FAFC",
    "c_le_havre|Le Havre AC|HAC|lg_ligue1|1|73|3|#38BDF8|#1E3A8A",
    "c_metz|FC Metz|FCM|lg_ligue1|1|73|3|#7F1D1D|#F8FAFC",

    # 7. European Challengers (18)
    "c_sporting|Sporting CP|SCP|lg_euro_challengers|2|82|4|#16A34A|#F8FAFC",
    "c_benfica|SL Benfica|BEN|lg_euro_challengers|2|81|5|#DC2626|#F8FAFC",
    "c_porto|FC Porto|POR|lg_euro_challengers|2|81|4|#1D4ED8|#F8FAFC",
    "c_psv|PSV Eindhoven|PSV|lg_euro_challengers|2|81|4|#DC2626|#F8FAFC",
    "c_galatasaray|Galatasaray SK|GAL|lg_euro_challengers|2|80|4|#B91C1C|#F59E0B",
    "c_ajax|AFC Ajax|AJX|lg_euro_challengers|2|79|5|#F8FAFC|#DC2626",
    "c_feyenoord|Feyenoord|FEY|lg_euro_challengers|2|79|4|#DC2626|#F8FAFC",
    "c_fenerbahce|Fenerbahce SK|FEN|lg_euro_challengers|2|79|4|#1E3A8A|#FACC15",
    "c_celtic|Celtic FC|CELT|lg_euro_challengers|2|77|4|#16A34A|#F8FAFC",
    "c_club_brugge|Club Brugge|BRU|lg_euro_challengers|2|77|4|#1D4ED8|#111827",
    "c_besiktas|Besiktas JK|BJK|lg_euro_challengers|2|77|4|#111827|#F8FAFC",
    "c_rangers|Rangers FC|RAN|lg_euro_challengers|2|76|4|#1D4ED8|#DC2626",
    "c_salzburg|RB Salzburg|RBS|lg_euro_challengers|2|76|4|#DC2626|#F8FAFC",
    "c_shakhtar|Shakhtar Donetsk|SHA|lg_euro_challengers|2|76|4|#EA580C|#111827",
    "c_olympiacos|Olympiacos FC|OLY|lg_euro_challengers|2|76|4|#DC2626|#F8FAFC",
    "c_braga|SC Braga|BRA|lg_euro_challengers|2|76|3|#DC2626|#F8FAFC",
    "c_anderlecht|RSC Anderlecht|AND|lg_euro_challengers|2|75|4|#7C3AED|#F8FAFC",
    "c_az_alkmaar|AZ Alkmaar|AZ|lg_euro_challengers|2|75|4|#DC2626|#F8FAFC",

    # 8. BRI Liga 1 Indonesia (18)
    "c_persib|Persib Bandung|PSB|lg_liga1|3|68|3|#1D4ED8|#F8FAFC",
    "c_persija|Persija Jakarta|PSJ|lg_liga1|3|67|3|#DC2626|#F97316",
    "c_dewa_united|Dewa United|DEW|lg_liga1|3|66|3|#111827|#F59E0B",
    "c_borneo|Borneo FC Samarinda|BOR|lg_liga1|3|66|3|#EA580C|#111827",
    "c_persebaya|Persebaya Surabaya|PER|lg_liga1|3|66|3|#15803D|#FACC15",
    "c_bali_united|Bali United|BAL|lg_liga1|3|65|3|#DC2626|#111827",
    "c_psm_makassar|PSM Makassar|PSM|lg_liga1|3|65|2|#991B1B|#F8FAFC",
    "c_malut_united|Malut United|MLT|lg_liga1|3|64|2|#B91C1C|#111827",
    "c_arema|Arema FC|ARE|lg_liga1|3|64|2|#1E40AF|#EF4444",
    "c_persis|Persis Solo|PSO|lg_liga1|3|63|3|#DC2626|#111827",
    "c_persita|Persita Tangerang|PTA|lg_liga1|3|63|2|#7C3AED|#F8FAFC",
    "c_persik|Persik Kediri|PKD|lg_liga1|3|63|2|#7E22CE|#FACC15",
    "c_madura_united|Madura United|MAD|lg_liga1|3|62|2|#DC2626|#F8FAFC",
    "c_psis|PSIS Semarang|PSI|lg_liga1|3|62|2|#1D4ED8|#F8FAFC",
    "c_pss_sleman|PSS Sleman|PSS|lg_liga1|3|62|2|#15803D|#F8FAFC",
    "c_psbs_biak|PSBS Biak|BIA|lg_liga1|3|61|2|#0284C7|#F8FAFC",
    "c_semen_padang|Semen Padang FC|SPG|lg_liga1|3|61|2|#DC2626|#FACC15",
    "c_barito|PS Barito Putera|BRT|lg_liga1|3|61|2|#FACC15|#111827",

    # 9. Pegadaian Liga 2 Indonesia (16)
    "c_bhayangkara|Bhayangkara Presisi FC|BHY|lg_liga2|3|61|2|#FACC15|#111827",
    "c_psim|PSIM Yogyakarta|PSMY|lg_liga2|3|60|2|#1E3A8A|#F8FAFC",
    "c_persipura|Persipura Jayapura|PPR|lg_liga2|3|60|2|#DC2626|#111827",
    "c_persijap|Persijap Jepara|PJP|lg_liga2|3|59|2|#DC2626|#F8FAFC",
    "c_psms|PSMS Medan|PSMS|lg_liga2|3|59|2|#15803D|#F8FAFC",
    "c_persela|Persela Lamongan|PSL|lg_liga2|3|59|2|#38BDF8|#F8FAFC",
    "c_sriwijaya|Sriwijaya FC|SFC|lg_liga2|3|58|2|#FACC15|#7F1D1D",
    "c_deltras|Deltras FC Sidoarjo|DLT|lg_liga2|3|58|2|#DC2626|#F8FAFC",
    "c_persiraja|Persiraja Banda Aceh|PRJ|lg_liga2|3|58|2|#EA580C|#111827",
    "c_rans|RANS Nusantara FC|RNS|lg_liga2|3|58|2|#7C3AED|#EC4899",
    "c_psps|PSPS Pekanbaru|PSPS|lg_liga2|3|58|2|#1D4ED8|#F8FAFC",
    "c_persibo|Persibo Bojonegoro|PBO|lg_liga2|3|57|2|#EA580C|#F8FAFC",
    "c_gresik|Gresik United|GRS|lg_liga2|3|57|1|#FACC15|#1D4ED8",
    "c_bekasi_city|FC Bekasi City|BKS|lg_liga2|3|57|2|#111827|#D97706",
    "c_adhyaksa|Adhyaksa FC|ADH|lg_liga2|3|56|1|#1E3A8A|#FACC15",
    "c_persewar|Persewar Waropen|PWR|lg_liga2|3|56|1|#DC2626|#FACC15",

    # 10. Asian Elite League (18)
    "c_al_hilal|Al-Hilal SFC|HIL|lg_asia_elite|2|81|5|#1D4ED8|#F8FAFC",
    "c_al_nassr|Al-Nassr FC|NAS|lg_asia_elite|2|80|5|#FACC15|#1D4ED8",
    "c_al_ittihad|Al-Ittihad Club|ITT|lg_asia_elite|2|79|4|#FACC15|#111827",
    "c_al_ahli|Al-Ahli Saudi|AHL|lg_asia_elite|2|79|4|#16A34A|#F8FAFC",
    "c_vissel_kobe|Vissel Kobe|KOB|lg_asia_elite|2|75|4|#7F1D1D|#111827",
    "c_yokohama_fm|Yokohama F. Marinos|YFM|lg_asia_elite|2|74|4|#1D4ED8|#DC2626",
    "c_kawasaki|Kawasaki Frontale|KWF|lg_asia_elite|2|74|4|#38BDF8|#111827",
    "c_urawa|Urawa Red Diamonds|URA|lg_asia_elite|2|74|4|#DC2626|#111827",
    "c_sanfrecce|Sanfrecce Hiroshima|SAN|lg_asia_elite|2|74|4|#7C3AED|#F8FAFC",
    "c_ulsan|Ulsan HD FC|ULS|lg_asia_elite|2|74|4|#1D4ED8|#FACC15",
    "c_al_ain|Al-Ain FC|AIN|lg_asia_elite|2|74|4|#7C3AED|#FACC15",
    "c_jeonbuk|Jeonbuk Hyundai Motors|JEO|lg_asia_elite|2|73|4|#16A34A|#111827",
    "c_al_sadd|Al-Sadd SC|SAD|lg_asia_elite|2|73|4|#F8FAFC|#111827",
    "c_fc_seoul|FC Seoul|SEO|lg_asia_elite|2|72|4|#DC2626|#111827",
    "c_persepolis|Persepolis FC|PRS|lg_asia_elite|2|72|3|#DC2626|#F8FAFC",
    "c_shanghai_port|Shanghai Port FC|SHP|lg_asia_elite|2|72|4|#DC2626|#7F1D1D",
    "c_jdt|Johor Darul Ta'zim|JDT|lg_asia_elite|2|72|4|#1D4ED8|#DC2626",
    "c_buriram|Buriram United|BURM|lg_asia_elite|2|70|4|#1E3A8A|#F8FAFC",

    # 11. Americas Pro League (18)
    "c_flamengo|CR Flamengo|FLA|lg_americas|2|80|4|#DC2626|#111827",
    "c_palmeiras|SE Palmeiras|PAL|lg_americas|2|80|4|#16A34A|#F8FAFC",
    "c_botafogo|Botafogo FR|BOT|lg_americas|2|79|4|#111827|#F8FAFC",
    "c_river_plate|CA River Plate|RIV|lg_americas|2|79|4|#F8FAFC|#DC2626",
    "c_boca_juniors|CA Boca Juniors|BOC|lg_americas|2|78|4|#1E3A8A|#FACC15",
    "c_inter_miami|Inter Miami CF|MIA|lg_americas|2|78|4|#F472B6|#111827",
    "c_atletico_mg|Atletico Mineiro|CAM|lg_americas|2|77|4|#111827|#F8FAFC",
    "c_sao_paulo|Sao Paulo FC|SAO|lg_americas|2|77|4|#F8FAFC|#DC2626",
    "c_corinthians|SC Corinthians|COR|lg_americas|2|77|4|#F8FAFC|#111827",
    "c_racing_club|Racing Club|RAC|lg_americas|2|77|3|#38BDF8|#F8FAFC",
    "c_club_america|Club America|AME|lg_americas|2|77|4|#FACC15|#1E3A8A",
    "c_monterrey|CF Monterrey|MTY|lg_americas|2|76|4|#1E3A8A|#F8FAFC",
    "c_lafc|Los Angeles FC|LAFC|lg_americas|2|76|4|#111827|#D97706",
    "c_la_galaxy|LA Galaxy|LAG|lg_americas|2|76|4|#F8FAFC|#1E3A8A",
    "c_columbus_crew|Columbus Crew|CLB|lg_americas|2|76|4|#FACC15|#111827",
    "c_santos|Santos FC|SAN2|lg_americas|2|75|4|#F8FAFC|#111827",
    "c_penarol|CA Penarol|PEN|lg_americas|2|74|3|#FACC15|#111827",
    "c_colo_colo|CSD Colo-Colo|COL|lg_americas|2|74|3|#F8FAFC|#111827",
]


def load_bold_font(size):
    for fp in [
        r"c:\Users\Windows\Desktop\GAME\Football Career\PitchLegend\Assets\Resources\Fonts\Inter-Bold.ttf",
        r"C:\Windows\Fonts\arialbd.ttf",
        r"C:\Windows\Fonts\segoeuib.ttf",
    ]:
        if os.path.exists(fp):
            return ImageFont.truetype(fp, size)
    return ImageFont.load_default()


def shield_polygon(shape_idx, S):
    # S = 512 supersampled canvas
    if shape_idx == 0:
        # Circle handled separately
        pts = []
        for i in range(64):
            a = math.radians(i * (360.0 / 64))
            pts.append((256 + math.cos(a) * 218, 256 + math.sin(a) * 218))
        return pts
    elif shape_idx == 1:
        # Classic Heater Shield (like Persib)
        pts = [(74, 56), (438, 56), (438, 250)]
        for i in range(1, 20):
            t = i / 20.0
            y = 250 + t * 212
            hw = 182 * ((1.0 - t) ** 0.58)
            pts.append((256 + hw, y))
        pts.append((256, 466))
        for i in range(19, 0, -1):
            t = i / 20.0
            y = 250 + t * 212
            hw = 182 * ((1.0 - t) ** 0.58)
            pts.append((256 - hw, y))
        pts.append((74, 250))
        return pts
    elif shape_idx == 2:
        # Modern Chamfered Shield
        return [(118, 50), (394, 50), (442, 108), (424, 326), (256, 468), (88, 326), (70, 108)]
    elif shape_idx == 3:
        # Diamond / Lozenge Crest (Werder / Valencia / Palmeiras vibe)
        return [(256, 36), (452, 256), (256, 476), (60, 256)]
    else:
        # Hexagonal Modern Badge
        return [(256, 42), (436, 134), (436, 378), (256, 470), (76, 378), (76, 134)]


def scale_poly(pts, cx, cy, scale):
    return [(cx + (x - cx) * scale, cy + (y - cy) * scale) for (x, y) in pts]


def generate_club_crest(club, force=False):
    out_path = os.path.join(CRESTS_DIR, f"{club['id']}.png")
    if os.path.exists(out_path) and not force:
        return False

    S = 512
    cid = club["id"]
    h = 0
    for ch in cid:
        h = (h * 31 + ord(ch)) & 0xFFFFFFFF

    shape_idx = h % 5
    pat_idx = (h // 7) % 6

    p_col = hex_rgba(club["primaryColor"])
    s_col = hex_rgba(club["secondaryColor"])
    rim_hex = "#F59E0B" if club["rating"] >= 80 else ("#E2E8F0" if club["rating"] >= 70 else "#CBD5E1")
    rim_col = hex_rgba(rim_hex)
    dark_stroke = (15, 23, 42, 255)

    outer_pts = shield_polygon(shape_idx, S)
    mid_pts = scale_poly(outer_pts, 256, 256, 0.90)
    inner_pts = scale_poly(outer_pts, 256, 256, 0.855)

    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    # Outer dark border + metallic rim + inner dark border
    d.polygon(scale_poly(outer_pts, 256, 256, 1.025), fill=dark_stroke)
    d.polygon(outer_pts, fill=rim_col)
    d.polygon(mid_pts, fill=dark_stroke)

    # Pattern layer clipped to inner_pts
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).polygon(inner_pts, fill=255)

    pat = Image.new("RGBA", (S, S), p_col)
    pd = ImageDraw.Draw(pat)
    if pat_idx == 0:
        # Vertical stripes
        for i in range(5):
            if i % 2 == 1:
                pd.rectangle([56 + i * 80, 0, 56 + (i + 1) * 80, S], fill=s_col)
    elif pat_idx == 1:
        # Horizontal hoops
        for i in range(5):
            if i % 2 == 1:
                pd.rectangle([0, 56 + i * 80, S, 56 + (i + 1) * 80], fill=s_col)
    elif pat_idx == 2:
        # Diagonal sash
        pd.polygon([(0, 390), (390, 0), (512, 0), (512, 95), (95, 512), (0, 512)], fill=s_col)
    elif pat_idx == 3:
        # Split halves
        pd.rectangle([256, 0, S, S], fill=s_col)
    elif pat_idx == 4:
        # Quartered
        pd.rectangle([256, 0, S, 256], fill=s_col)
        pd.rectangle([0, 256, 256, S], fill=s_col)
    else:
        # Bold V-Chevron
        pd.polygon([(40, 175), (256, 345), (472, 175), (472, 255), (256, 425), (40, 255)], fill=s_col)

    # Center monogram band + club shortName
    band_top, band_bot = 196, 316
    pd.rectangle([0, band_top - 6, S, band_bot + 6], fill=rim_col)
    pd.rectangle([0, band_top, S, band_bot], fill=(15, 23, 42, 232))

    txt = club["shortName"][:4]
    font_sz = 92 if len(txt) <= 3 else 74
    font = load_bold_font(font_sz)
    bbox = pd.textbbox((0, 0), txt, font=font)
    tw = bbox[2] - bbox[0]
    th = bbox[3] - bbox[1]
    tx = (S - tw) / 2 - bbox[0]
    ty = (band_top + band_bot - th) / 2 - bbox[1]
    pd.text((tx + 3, ty + 4), txt, font=font, fill=(0, 0, 0, 180))
    pd.text((tx, ty), txt, font=font, fill=(248, 250, 252, 255))

    # Subtle diagonal specular gloss on upper half
    gloss = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gd.polygon([(0, 0), (420, 0), (140, 260), (0, 260)], fill=(255, 255, 255, 34))
    pat = Image.alpha_composite(pat, gloss)

    img.paste(pat, (0, 0), mask)
    final = img.resize((256, 256), Image.Resampling.LANCZOS)
    final.save(out_path)
    return True


def generate_fallback_trophies():
    # Instant crisp fallback trophy icons in Resources/Art if not already present
    specs = [
        ("trophy_playmaker", "#F59E0B", "#38BDF8", "PM"),
        ("trophy_kopa", "#38D9D9", "#FACC15", "U21"),
        ("trophy_yashin", "#FACC15", "#E2E8F0", "GK"),
        ("trophy_continental_poty", "#E2E8F0", "#F59E0B", "MVP"),
        ("trophy_club_worldcup", "#FBBF24", "#FEF08A", "CWC"),
        ("trophy_euro_intl", "#CBD5E1", "#38BDF8", "INT"),
    ]
    for key, c1_hex, c2_hex, tag in specs:
        out_p = os.path.join(ART_DIR, f"{key}.png")
        if os.path.exists(out_p):
            continue
        S = 512
        im = Image.new("RGBA", (S, S), hex_rgba("#090F1C"))
        glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow)
        c1 = hex_rgba(c1_hex, 95)
        gd.ellipse([116, 86, 396, 366], fill=c1)
        glow = glow.filter(ImageFilter.GaussianBlur(radius=42))
        im = Image.alpha_composite(im, glow)

        d = ImageDraw.Draw(im)
        d.rounded_rectangle([28, 28, S - 28, S - 28], radius=28, outline=hex_rgba(c1_hex, 180), width=4)
        # Pedestal
        d.polygon([(166, 376), (346, 376), (366, 444), (146, 444)], fill=hex_rgba("#162238"), outline=hex_rgba(c1_hex), width=4)
        # Cup / Orb
        d.ellipse([172, 112, 340, 280], fill=hex_rgba(c1_hex), outline=hex_rgba(c2_hex), width=6)
        d.polygon([(226, 272), (286, 272), (312, 376), (200, 376)], fill=hex_rgba(c2_hex))
        font = load_bold_font(56)
        bb = d.textbbox((0, 0), tag, font=font)
        d.text(((S - (bb[2] - bb[0])) / 2 - bb[0], 196 - (bb[3] - bb[1]) / 2 - bb[1]), tag, font=font, fill=(11, 17, 31, 255))
        im.save(out_p)


def export_world_config_json():
    clubs = []
    for line in RAW_CLUBS:
        cid, name, short, lid, leg_tier, rating, fac, pcol, scol = line.split("|")
        clubs.append({
            "id": cid,
            "name": name,
            "shortName": short,
            "leagueId": lid,
            "divisionTier": int(leg_tier),
            "rating": int(rating),
            "facilities": int(fac),
            "primaryColor": pcol,
            "secondaryColor": scol,
        })

    # Legacy divisions kept for backward compatibility alongside full 11 leagues
    divisions = [
        {
            "tier": 1, "id": "div_1", "name": "European Top-5 Elite", "shortName": "TOP 5",
            "promoteCount": 0, "relegateCount": 2, "continentalSpots": 4,
            "baseSalaryMin": 30000, "baseSalaryMax": 175000, "championPrize": 320000
        },
        {
            "tier": 2, "id": "div_2", "name": "Challengers & Global Pro", "shortName": "GLOBAL",
            "promoteCount": 2, "relegateCount": 2, "continentalSpots": 2,
            "baseSalaryMin": 11000, "baseSalaryMax": 75000, "championPrize": 150000
        },
        {
            "tier": 3, "id": "div_3", "name": "Indonesian Pro Pyramid", "shortName": "INDO",
            "promoteCount": 2, "relegateCount": 0, "continentalSpots": 2,
            "baseSalaryMin": 1200, "baseSalaryMax": 14500, "championPrize": 55000
        },
    ]

    world = {
        "worldVersion": 6,
        "worldName": "Real World Football Universe (2025/26)",
        "continentalCupName": "UEFA Champions League",
        "nationalCupName": "Domestic FA Cup",
        "nationalities": [n["name"] for n in NATIONS],
        "nations": NATIONS,
        "leagues": LEAGUES,
        "divisions": divisions,
        "clubs": clubs,
    }

    json_path = os.path.join(STREAMING_DIR, "world_config.json")
    with open(json_path, "w", encoding="utf-8") as f:
        json.dump(world, f, indent=2, ensure_ascii=False)

    created_crests = 0
    for c in clubs:
        if generate_club_crest(c, force=False):
            created_crests += 1

    print(f"Exported world_config.json: {len(NATIONS)} nations, {len(LEAGUES)} leagues, {len(clubs)} clubs. New crests generated: {created_crests}.")


if __name__ == "__main__":
    generate_new_flags()
    generate_fallback_trophies()
    export_world_config_json()
