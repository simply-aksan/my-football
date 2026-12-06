using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.UI
{
    public static class ProceduralVectorAssets
    {
        private static readonly Dictionary<string, Sprite> _crestCache = new Dictionary<string, Sprite>();
        private static readonly HashSet<Sprite> _runtimeOwnedCrests = new HashSet<Sprite>();
        private static readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<int, Sprite> _cardFrameCache = new Dictionary<int, Sprite>();
        private static Sprite _bevelCardSprite;

        public static Sprite BevelCardSprite
        {
            get
            {
                if (_bevelCardSprite != null) return _bevelCardSprite;
                int size = 64;
                int r = 14;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                Color[] px = new Color[size * size];

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                        float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01(r + 0.5f - dist);
                        float edge = Mathf.Clamp01(dist - (r - 2.0f));
                        float topGlow = (y >= size - 4 && dist <= r - 1f) ? 0.14f : 0f;
                        float shade = Mathf.Lerp(0.92f, 1.04f, (float)y / size) + topGlow;
                        if (edge > 0.2f) shade += 0.14f * edge;
                        shade = Mathf.Clamp01(shade);
                        px[y * size + x] = new Color(shade, shade, shade, alpha);
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                _bevelCardSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return _bevelCardSprite;
            }
        }

        public static void ClearCrestCache()
        {
            foreach (Sprite sp in _runtimeOwnedCrests)
            {
                if (sp == null) continue;
                Texture2D tex = sp.texture;
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(sp);
                    if (tex != null) UnityEngine.Object.Destroy(tex);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(sp);
                    if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            _runtimeOwnedCrests.Clear();
            _crestCache.Clear();
        }

        private static Sprite TryLoadExternalPngSprite(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                if (bytes == null || bytes.Length < 32) return null;
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    tex.filterMode = FilterMode.Bilinear;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CrestLoader] Failed loading external logo {fullPath}: {ex.Message}");
            }
            return null;
        }

        public static Sprite GetClubCrest(ClubConfig club, int tierOverride = 0)
        {
            if (club == null) return GetIcon("club");
            int tier = tierOverride > 0 ? tierOverride : club.divisionTier;
            string key = $"{club.id}_{tier}";
            if (_crestCache.TryGetValue(key, out Sprite cached)) return cached;

            // Tier 1: User external official logo pack in persistentDataPath/Crests/<clubId>.png
            string persistPath = Path.Combine(ConfigAndSaveService.CrestsDir, $"{club.id}.png");
            Sprite ext = TryLoadExternalPngSprite(persistPath);
            if (ext != null)
            {
                _runtimeOwnedCrests.Add(ext);
                _crestCache[key] = ext;
                return ext;
            }

            // Tier 2: Direct StreamingAssets/Crests/<clubId>.png (Windows Preview drop-in!)
            string streamPath = Path.Combine(Application.streamingAssetsPath, "Crests", $"{club.id}.png");
            ext = TryLoadExternalPngSprite(streamPath);
            if (ext != null)
            {
                _runtimeOwnedCrests.Add(ext);
                _crestCache[key] = ext;
                return ext;
            }

            // Tier 3: Bundled high-res 256x256 club-specific emblem in Resources/Crests/<clubId>
            Sprite bundled = Resources.Load<Sprite>($"Crests/{club.id}");
            if (bundled != null)
            {
                _crestCache[key] = bundled;
                return bundled;
            }

            Color primary = UIStyle.Hex(club.primaryColor);
            Color secondary = UIStyle.Hex(club.secondaryColor);
            Color rim = tier == 1 ? UIStyle.Hex("#FBBF24") : (tier == 2 ? UIStyle.Hex("#CBD5E1") : UIStyle.Hex("#34D399"));

            int hash = 0;
            for (int i = 0; i < club.id.Length; i++) hash = hash * 31 + club.id[i];
            int pattern = Mathf.Abs(hash) % 6;

            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1); // 0 bottom .. 1 top
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1); // 0 left .. 1 right
                    float cx = Mathf.Abs(nx - 0.5f) * 2f; // 0 center .. 1 edge

                    // Classic heraldic shield contour
                    float maxHalfWidth;
                    if (ny > 0.45f)
                    {
                        float topCurve = ny > 0.90f ? (ny - 0.90f) * 1.4f : 0f;
                        maxHalfWidth = 0.86f - topCurve;
                    }
                    else
                    {
                        float t = ny / 0.45f; // 0 at bottom point .. 1 at waist
                        maxHalfWidth = 0.86f * Mathf.Pow(Mathf.Clamp01(t), 0.62f);
                    }

                    // Top arch slight dip at center-top
                    float topLimit = 0.94f - 0.04f * (1f - cx * cx);
                    float bottomLimit = 0.06f;

                    float distEdge = maxHalfWidth - cx;
                    float distTop = topLimit - ny;
                    float distBot = ny - bottomLimit;
                    float inside = Mathf.Min(distEdge, Mathf.Min(distTop, distBot));

                    if (inside < -0.02f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01((inside + 0.02f) / 0.03f);
                    bool isOuterRim = inside < 0.065f;
                    bool isInnerStroke = inside >= 0.065f && inside < 0.088f;

                    Color col;
                    if (isOuterRim)
                    {
                        float metallic = Mathf.Lerp(0.75f, 1.15f, ny);
                        col = new Color(rim.r * metallic, rim.g * metallic, rim.b * metallic, alpha);
                    }
                    else if (isInnerStroke)
                    {
                        col = new Color(0.05f, 0.09f, 0.16f, alpha);
                    }
                    else
                    {
                        bool useSec = false;
                        switch (pattern)
                        {
                            case 0: // Vertical stripes
                                useSec = (Mathf.FloorToInt(nx * 5f) % 2) == 1;
                                break;
                            case 1: // Horizontal hoops
                                useSec = (Mathf.FloorToInt(ny * 5f) % 2) == 1;
                                break;
                            case 2: // Diagonal sash
                                useSec = Mathf.Abs((nx - ny) + 0.05f) < 0.17f;
                                break;
                            case 3: // Split halves
                                useSec = nx > 0.5f;
                                break;
                            case 4: // V-Chevron
                                float chevY = 0.52f + Mathf.Abs(nx - 0.5f) * 0.55f;
                                useSec = Mathf.Abs(ny - chevY) < 0.11f;
                                break;
                            case 5: // Quartered
                                useSec = (nx > 0.5f) ^ (ny > 0.52f);
                                break;
                        }
                        col = useSec ? secondary : primary;

                        // Subtle diagonal glass highlight across upper-left of crest
                        float gloss = Mathf.Clamp01((ny - nx * 0.45f - 0.30f) * 2.2f) * 0.22f;
                        col = Color.Lerp(col, Color.white, gloss);

                        // Top crown stripe dark header for tier stars
                        if (ny > 0.74f && ny < 0.88f)
                        {
                            col = Color.Lerp(col, new Color(0.05f, 0.09f, 0.16f, 1f), 0.55f);
                            int starCount = tier == 1 ? 3 : (tier == 2 ? 2 : 1);
                            for (int s = 0; s < starCount; s++)
                            {
                                float sx = starCount == 1 ? 0.5f : Mathf.Lerp(0.32f, 0.68f, (float)s / (starCount - 1));
                                if (Vector2.Distance(new Vector2(nx, ny), new Vector2(sx, 0.81f)) < 0.038f)
                                {
                                    col = rim;
                                }
                            }
                        }

                        col.a = alpha;
                    }
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            _runtimeOwnedCrests.Add(sp);
            _crestCache[key] = sp;
            return sp;
        }

        public static Sprite GetPlayerCardFrame(int overall)
        {
            int tier = overall >= 90 ? 4 : (overall >= 85 ? 3 : (overall >= 75 ? 2 : (overall >= 65 ? 1 : 0)));
            if (_cardFrameCache.TryGetValue(tier, out Sprite cached)) return cached;

            Color topCol, botCol, rimCol;
            switch (tier)
            {
                case 4: // Obsidian & Gold Legend (90+)
                    topCol = UIStyle.Hex("#1E293B"); botCol = UIStyle.Hex("#090D16"); rimCol = UIStyle.Hex("#FBBF24"); break;
                case 3: // Emerald World Class (85-89)
                    topCol = UIStyle.Hex("#0F5132"); botCol = UIStyle.Hex("#06261B"); rimCol = UIStyle.Hex("#34D399"); break;
                case 2: // Gold First-Team (75-84)
                    topCol = UIStyle.Hex("#B45309"); botCol = UIStyle.Hex("#451A03"); rimCol = UIStyle.Hex("#FCD34D"); break;
                case 1: // Silver Rising Star (65-74)
                    topCol = UIStyle.Hex("#475569"); botCol = UIStyle.Hex("#1E293B"); rimCol = UIStyle.Hex("#CBD5E1"); break;
                default: // Bronze Prospect (<65)
                    topCol = UIStyle.Hex("#7C4426"); botCol = UIStyle.Hex("#361B0D"); rimCol = UIStyle.Hex("#D99B66"); break;
            }

            int w = 256, h = 340;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float cx = Mathf.Abs(nx - 0.5f) * 2f;

                    // FUT-style shield-cut bottom + chamfered shoulders
                    float halfW = 0.94f;
                    if (ny > 0.88f) halfW = 0.94f - (ny - 0.88f) * 1.15f;
                    else if (ny < 0.16f) halfW = 0.94f * Mathf.Pow(Mathf.Clamp01(ny / 0.16f), 0.42f);

                    float distEdge = halfW - cx;
                    float distTop = 0.97f - ny;
                    float distBot = ny - 0.02f;
                    float inside = Mathf.Min(distEdge, Mathf.Min(distTop, distBot));

                    if (inside < -0.015f) { px[y * w + x] = Color.clear; continue; }
                    float alpha = Mathf.Clamp01((inside + 0.015f) / 0.025f);

                    Color col;
                    if (inside < 0.032f)
                    {
                        float sheen = Mathf.Lerp(0.82f, 1.18f, ny);
                        col = new Color(rimCol.r * sheen, rimCol.g * sheen, rimCol.b * sheen, alpha);
                    }
                    else
                    {
                        col = Color.Lerp(botCol, topCol, ny);
                        // Subtle diagonal ray pattern
                        float ray = Mathf.Sin((nx * 6f - ny * 4f) * Mathf.PI) * 0.04f;
                        float gloss = Mathf.Clamp01(1f - Mathf.Abs((nx + ny) - 1.25f) * 4.5f) * 0.16f;
                        col = Color.Lerp(col, rimCol, Mathf.Max(0f, ray + gloss));
                        col.a = alpha;
                    }
                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            _cardFrameCache[tier] = sp;
            return sp;
        }

        public static Sprite GetIcon(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "star";
            if (_iconCache.TryGetValue(name, out Sprite cached)) return cached;

            int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                float ny = (float)y / (s - 1);
                for (int x = 0; x < s; x++)
                {
                    float nx = (float)x / (s - 1);
                    float a = SampleIconAlpha(name, nx, ny);
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            _iconCache[name] = sp;
            return sp;
        }

        private static float SampleIconAlpha(string name, float x, float y)
        {
            float dx = x - 0.5f;
            float dy = y - 0.5f;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            float aa = 0.035f;

            float FillBox(float x0, float y0, float x1, float y1)
            {
                float d = Mathf.Max(Mathf.Max(x0 - x, x - x1), Mathf.Max(y0 - y, y - y1));
                return Mathf.Clamp01((0f - d) / aa);
            }

            float FillCircle(float cx, float cy, float r)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                return Mathf.Clamp01((r - d) / aa);
            }

            switch (name)
            {
                case "ball":
                {
                    float outer = FillCircle(0.5f, 0.5f, 0.42f);
                    float ring = FillCircle(0.5f, 0.5f, 0.34f);
                    float centerPent = FillCircle(0.5f, 0.5f, 0.14f);
                    float spokes = 0f;
                    for (int k = 0; k < 5; k++)
                    {
                        float ang = k * Mathf.PI * 2f / 5f + Mathf.PI * 0.5f;
                        Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        float proj = Vector2.Dot(new Vector2(dx, dy), dir);
                        float perp = Mathf.Abs(dx * (-dir.y) + dy * dir.x);
                        if (proj > 0.10f && proj < 0.36f && perp < 0.032f) spokes = 1f;
                    }
                    return Mathf.Max(outer - ring, Mathf.Max(centerPent, spokes) * outer);
                }

                case "train": // Dumbbell / athletic bar
                {
                    float bar = FillBox(0.24f, 0.45f, 0.76f, 0.55f);
                    float l1 = FillBox(0.14f, 0.28f, 0.25f, 0.72f);
                    float l2 = FillBox(0.06f, 0.35f, 0.14f, 0.65f);
                    float r1 = FillBox(0.75f, 0.28f, 0.86f, 0.72f);
                    float r2 = FillBox(0.86f, 0.35f, 0.94f, 0.65f);
                    return Mathf.Max(bar, Mathf.Max(Mathf.Max(l1, l2), Mathf.Max(r1, r2)));
                }

                case "shop": // Shopping bag with handle
                {
                    float bag = FillBox(0.18f, 0.14f, 0.82f, 0.66f);
                    float handleOuter = FillCircle(0.5f, 0.66f, 0.20f) * (y >= 0.64f ? 1f : 0f);
                    float handleInner = FillCircle(0.5f, 0.66f, 0.12f);
                    return Mathf.Max(bag, Mathf.Clamp01(handleOuter - handleInner));
                }

                case "league": // 3-bar league standings / podium
                {
                    float b1 = FillBox(0.14f, 0.16f, 0.34f, 0.56f);
                    float b2 = FillBox(0.40f, 0.16f, 0.60f, 0.84f);
                    float b3 = FillBox(0.66f, 0.16f, 0.86f, 0.44f);
                    return Mathf.Max(b1, Mathf.Max(b2, b3));
                }

                case "club": // Shield icon
                {
                    float halfW = y > 0.45f ? 0.34f : 0.34f * Mathf.Pow(Mathf.Clamp01((y - 0.12f) / 0.33f), 0.6f);
                    float d = Mathf.Max(Mathf.Abs(dx) - halfW, Mathf.Max(0.12f - y, y - 0.86f));
                    return Mathf.Clamp01(-d / aa);
                }

                case "gear": // Settings / Mod cog
                {
                    float ang = Mathf.Atan2(dy, dx);
                    float teeth = 0.34f + 0.08f * Mathf.Clamp01(Mathf.Cos(ang * 8f) * 2.5f);
                    float body = Mathf.Clamp01((teeth - dist) / aa);
                    float hole = FillCircle(0.5f, 0.5f, 0.14f);
                    return Mathf.Clamp01(body - hole);
                }

                case "home":
                {
                    float roof = (y >= 0.48f && y <= 0.86f && Mathf.Abs(dx) <= (0.86f - y) * 1.15f) ? 1f : 0f;
                    float walls = FillBox(0.24f, 0.14f, 0.76f, 0.52f);
                    float door = FillBox(0.42f, 0.14f, 0.58f, 0.36f);
                    return Mathf.Clamp01(Mathf.Max(roof, walls) - door);
                }

                case "coin":
                {
                    float c = FillCircle(0.5f, 0.5f, 0.40f);
                    float ring = FillCircle(0.5f, 0.5f, 0.30f) - FillCircle(0.5f, 0.5f, 0.24f);
                    float bar = FillBox(0.46f, 0.28f, 0.54f, 0.72f);
                    return Mathf.Clamp01(c - ring * 0.55f - bar * 0.35f);
                }

                case "heart": // Energy lightning bolt for Stamina/HP
                {
                    bool upper = y >= 0.46f && y <= 0.88f && x >= (0.64f - (y - 0.46f) * 0.55f) - 0.16f && x <= (0.64f - (y - 0.46f) * 0.55f) + 0.08f;
                    bool lower = y >= 0.12f && y <= 0.54f && x >= (0.38f + (0.54f - y) * 0.05f) - 0.02f && x <= (0.62f - (0.54f - y) * 0.55f) + 0.06f;
                    return (upper || lower) ? 1f : 0f;
                }

                case "trophy":
                {
                    float cup = FillBox(0.28f, 0.44f, 0.72f, 0.84f);
                    float stem = FillBox(0.44f, 0.22f, 0.56f, 0.46f);
                    float baseBar = FillBox(0.30f, 0.14f, 0.70f, 0.24f);
                    float lh = FillCircle(0.24f, 0.66f, 0.12f) - FillCircle(0.24f, 0.66f, 0.06f);
                    float rh = FillCircle(0.76f, 0.66f, 0.12f) - FillCircle(0.76f, 0.66f, 0.06f);
                    return Mathf.Clamp01(Mathf.Max(Mathf.Max(cup, stem), Mathf.Max(baseBar, Mathf.Max(lh, rh))));
                }

                case "back":
                {
                    float d1 = Mathf.Abs((x - 0.30f) - (y - 0.50f) * 0.85f);
                    float d2 = Mathf.Abs((x - 0.30f) + (y - 0.50f) * 0.85f);
                    bool inX = x >= 0.28f && x <= 0.68f;
                    bool inTop = inX && y >= 0.48f && y <= 0.82f && d1 < 0.075f;
                    bool inBot = inX && y >= 0.18f && y <= 0.52f && d2 < 0.075f;
                    return (inTop || inBot) ? 1f : 0f;
                }

                default: // 5-point star
                {
                    float ang = Mathf.Atan2(dy, dx);
                    float r = 0.24f + 0.18f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(ang * 5f - Mathf.PI * 0.5f), 2f);
                    return Mathf.Clamp01((r - dist) / aa);
                }
            }
        }
    }
}
