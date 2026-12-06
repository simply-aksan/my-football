using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.UI
{
    public static class CharacterPortraitRenderer
    {
        public static readonly string[] SkinToneNames =
        {
            "Porcelain", "Fair Warm", "Mediterranean", "Golden Tan",
            "Caramel", "Rich Amber", "Espresso", "Ebony"
        };

        public static readonly string[] FaceShapeNames =
        {
            "Athletic Oval", "Chiseled Jaw", "Sharp Angular", "Youthful Round"
        };

        public static readonly string[] HairStyleNames =
        {
            "Classic Fade", "Textured Crop", "Slicked Back", "Curly Top", "Braids & Locks",
            "Buzz Cut", "Samurai Knot", "Mohawk Crest", "Curtain Part", "Afro Crown"
        };

        public static readonly string[] HairColorNames =
        {
            "Jet Black", "Espresso", "Chestnut", "Golden Blonde",
            "Platinum Ice", "Crimson Dye", "Cyan Volt", "Copper Red"
        };

        public static readonly string[] EyeColorNames =
        {
            "Dark Brown", "Amber Hazel", "Emerald", "Ice Blue", "Slate"
        };

        public static readonly string[] EyebrowNames =
        {
            "Natural", "Razor Slit", "Bold Arch", "Focused Flat"
        };

        public static readonly string[] FacialHairNames =
        {
            "Clean Shaven", "Light Stubble", "Goatee", "Boxed Beard", "Full Beard", "Mustache"
        };

        public static readonly string[] AccessoryNames =
        {
            "None", "White Headband", "Club Headband", "Sport Goggles", "Diamond Studs", "Neck Tattoo"
        };

        private static readonly string[] SkinHexes =
        {
            "#F6DEC9", "#ECC3A1", "#DCA67E", "#C78B5E",
            "#AD6F44", "#8C5431", "#673B21", "#452616"
        };

        private static readonly string[] HairHexes =
        {
            "#151821", "#2B1D16", "#5C3824", "#D8A648",
            "#E2E8F0", "#DC2626", "#06B6D4", "#B45309"
        };

        private static readonly string[] EyeHexes =
        {
            "#2A1B12", "#8B5A2B", "#10B981", "#38BDF8", "#64748B"
        };

        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        private static readonly List<string> _lruKeys = new List<string>();
        public static int CachedPortraitCount => _cache.Count;
        public static int EvictedPortraitCount { get; private set; }

        public static void Randomize(CharacterAppearance app, System.Random rng = null)
        {
            if (app == null) return;
            rng = rng ?? new System.Random();
            app.isCustom = true;
            app.skinTone = rng.Next(SkinToneNames.Length);
            app.faceShape = rng.Next(FaceShapeNames.Length);
            app.hairStyle = rng.Next(HairStyleNames.Length);
            app.hairColor = rng.Next(HairColorNames.Length);
            app.eyeColor = rng.Next(EyeColorNames.Length);
            app.eyebrowStyle = rng.Next(EyebrowNames.Length);
            app.facialHair = rng.NextDouble() < 0.45 ? 0 : rng.Next(FacialHairNames.Length);
            app.accessory = rng.NextDouble() < 0.55 ? 0 : rng.Next(AccessoryNames.Length);
        }

        public static Sprite GetPortrait(CharacterAppearance app, ClubConfig club = null, string nationality = null, bool isManager = false)
        {
            if (app == null) app = new CharacterAppearance();
            string priHex = club != null && !string.IsNullOrEmpty(club.primaryColor) ? club.primaryColor : GetNationKitHex(nationality, true);
            string secHex = club != null && !string.IsNullOrEmpty(club.secondaryColor) ? club.secondaryColor : GetNationKitHex(nationality, false);

            string key = app.GetCacheKey(priHex, secHex, isManager);
            if (_cache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                _lruKeys.Remove(key);
                _lruKeys.Add(key);
                return cached;
            }

            // Evict oldest 16 unused portraits (destroying GPU Texture2D + Sprite) so active on-screen portraits stay valid with zero VRAM leaks
            if (_cache.Count >= 48)
            {
                int toEvict = Mathf.Min(16, _lruKeys.Count);
                for (int i = 0; i < toEvict; i++)
                {
                    string oldKey = _lruKeys[0];
                    _lruKeys.RemoveAt(0);
                    if (_cache.TryGetValue(oldKey, out Sprite oldSp))
                    {
                        _cache.Remove(oldKey);
                        DestroyRuntimeSprite(oldSp);
                        EvictedPortraitCount++;
                    }
                }
            }

            Sprite built = RenderPortraitSprite(app, UIStyle.Hex(priHex), UIStyle.Hex(secHex), isManager);
            _cache[key] = built;
            _lruKeys.Remove(key);
            _lruKeys.Add(key);
            return built;
        }

        private static void DestroyRuntimeSprite(Sprite sp)
        {
            if (sp == null) return;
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

        private static string GetNationKitHex(string nat, bool primary)
        {
            switch (nat)
            {
                case "Indonesia": return primary ? "#CE1126" : "#FFFFFF";
                case "Brazil": return primary ? "#FACC15" : "#15803D";
                case "Argentina": return primary ? "#38BDF8" : "#FFFFFF";
                case "France": return primary ? "#1E3A8A" : "#EF4444";
                case "England": return primary ? "#F8FAFC" : "#1E3A8A";
                case "Spain": return primary ? "#DC2626" : "#FACC15";
                case "Germany": return primary ? "#F8FAFC" : "#111827";
                case "Italy": return primary ? "#2563EB" : "#FFFFFF";
                case "Portugal": return primary ? "#B91C1C" : "#15803D";
                case "Netherlands": return primary ? "#F97316" : "#111827";
                case "Japan": return primary ? "#1D4ED8" : "#F8FAFC";
                default: return primary ? "#10B981" : "#F8FAFC";
            }
        }

        private static Sprite RenderPortraitSprite(CharacterAppearance app, Color kitPrimary, Color kitSecondary, bool isManager)
        {
            const int S = 192;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] px = new Color[S * S];
            Color bgTop = new Color(0.07f, 0.11f, 0.19f, 1f);
            Color bgBot = new Color(0.03f, 0.05f, 0.09f, 1f);
            Color glowCol = Color.Lerp(kitPrimary, UIStyle.AccentEmerald, 0.25f);

            // 1. Studio Backdrop + Radial Kit Rim Glow
            for (int y = 0; y < S; y++)
            {
                float ty = (float)y / (S - 1);
                Color baseBg = Color.Lerp(bgBot, bgTop, ty);
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(S * 0.5f, S * 0.58f)) / (S * 0.55f);
                    float glow = Mathf.Clamp01(1f - d) * 0.34f;
                    px[y * S + x] = Color.Lerp(baseBg, glowCol, glow);
                }
            }

            Color skin = UIStyle.Hex(SkinHexes[Mathf.Clamp(app.skinTone, 0, SkinHexes.Length - 1)]);
            Color skinShadow = Color.Lerp(skin, new Color(0.18f, 0.07f, 0.05f, 1f), 0.26f);
            Color skinDeep = Color.Lerp(skin, new Color(0.12f, 0.04f, 0.03f, 1f), 0.42f);
            Color skinHigh = Color.Lerp(skin, Color.white, 0.14f);

            Color hair = UIStyle.Hex(HairHexes[Mathf.Clamp(app.hairColor, 0, HairHexes.Length - 1)]);
            Color hairHigh = Color.Lerp(hair, Color.white, 0.20f);
            Color hairDark = Color.Lerp(hair, Color.black, 0.35f);
            Color iris = UIStyle.Hex(EyeHexes[Mathf.Clamp(app.eyeColor, 0, EyeHexes.Length - 1)]);

            int hairStyle = Mathf.Clamp(app.hairStyle, 0, HairStyleNames.Length - 1);
            int faceShape = Mathf.Clamp(app.faceShape, 0, 3);
            int beardStyle = Mathf.Clamp(app.facialHair, 0, 5);
            int acc = Mathf.Clamp(app.accessory, 0, 5);

            // 2. Back Hair Layer (for Afro, Curtain, Braids, Topknot)
            if (hairStyle == 9) FillEllipse(px, S, 96f, 126f, 52f, 48f, hairDark);
            else if (hairStyle == 4)
            {
                for (int b = -3; b <= 3; b++)
                    FillCapsule(px, S, 96f + b * 11f, 128f, 96f + b * 13f, 68f, 5.5f, b % 2 == 0 ? hair : hairDark);
            }
            else if (hairStyle == 6)
            {
                FillCircle(px, S, 96f, 168f, 15f, hairDark);
                FillCircle(px, S, 96f, 169f, 12f, hair);
            }

            // 3. Shoulders & Kit Jersey (or Manager Suit)
            for (int y = 0; y < 68; y++)
            {
                float ny = y / 68f;
                float halfW = Mathf.Lerp(80f, 32f, ny * ny);
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Abs(x - 96f);
                    if (dx <= halfW + 1f)
                    {
                        float aa = Mathf.Clamp01(halfW + 1f - dx);
                        Color c = isManager ? new Color(0.11f, 0.14f, 0.21f, 1f) : kitPrimary;
                        // Subtle 3D torso cylindrical shading
                        c = Color.Lerp(c, Color.black, Mathf.Clamp01((dx / Mathf.Max(1f, halfW)) * 0.35f));
                        if (!isManager)
                        {
                            // Shoulder stripes & center V-collar
                            if (y > 42 && dx > halfW - 11f) c = kitSecondary;
                            if (Mathf.Abs(dx - 24f) < 3f && y < 44) c = Color.Lerp(c, kitSecondary, 0.45f);
                        }
                        else
                        {
                            // Crisp white dress shirt V + tie
                            if (dx < 16f * (y / 68f + 0.15f))
                                c = dx < 5f ? kitPrimary : new Color(0.94f, 0.96f, 0.99f, 1f);
                        }
                        BlendPixel(px, S, x, y, c, aa);
                    }
                }
            }

            // Jersey Collar Ring
            FillEllipse(px, S, 96f, 62f, 27f, 11f, isManager ? new Color(0.92f, 0.95f, 0.98f, 1f) : kitSecondary);

            // 4. Neck + Chin Cast Shadow (+ Optional Neck Tattoo)
            FillCapsule(px, S, 96f, 82f, 96f, 58f, 19f, skinShadow);
            if (acc == 5)
            {
                // Subtle geometric wing neck tattoo
                FillCapsule(px, S, 84f, 66f, 92f, 62f, 2.8f, new Color(0.12f, 0.18f, 0.24f, 0.68f));
                FillCapsule(px, S, 108f, 66f, 100f, 62f, 2.8f, new Color(0.12f, 0.18f, 0.24f, 0.68f));
            }
            FillEllipse(px, S, 96f, 75f, 20f, 9f, skinDeep);

            // 5. Ears (+ Optional Diamond Studs)
            FillEllipse(px, S, 55f, 110f, 7.5f, 12f, skinShadow);
            FillEllipse(px, S, 137f, 110f, 7.5f, 12f, skinShadow);
            if (acc == 4)
            {
                FillCircle(px, S, 54f, 101f, 3.2f, new Color(0.88f, 0.97f, 1f, 1f));
                FillCircle(px, S, 138f, 101f, 3.2f, new Color(0.88f, 0.97f, 1f, 1f));
            }

            // 6. Sculpted Head & Jawline Silhouette
            float jawWidth = faceShape == 1 ? 35f : (faceShape == 2 ? 27f : (faceShape == 3 ? 36f : 31f));
            float cheekWidth = faceShape == 3 ? 41f : 39f;
            for (int y = 72; y <= 156; y++)
            {
                float t = (y - 72f) / 84f; // 0 = chin, 1 = crown
                float hw;
                if (t < 0.32f)
                {
                    float jt = t / 0.32f;
                    float curve = faceShape == 2 ? Mathf.Pow(jt, 0.68f) : Mathf.Sqrt(jt);
                    hw = Mathf.Lerp(10f, jawWidth, curve);
                }
                else if (t < 0.72f)
                {
                    float ct = (t - 0.32f) / 0.40f;
                    hw = Mathf.Lerp(jawWidth, cheekWidth, Mathf.Sin(ct * Mathf.PI * 0.5f));
                }
                else
                {
                    float ft = (t - 0.72f) / 0.28f;
                    hw = cheekWidth * Mathf.Sqrt(Mathf.Max(0f, 1f - ft * ft * 0.92f));
                }

                for (int x = 50; x <= 142; x++)
                {
                    float dx = x - 96f;
                    float adx = Mathf.Abs(dx);
                    if (adx <= hw + 1f)
                    {
                        float aa = Mathf.Clamp01(hw + 1f - adx);
                        // Soft studio lighting from top-left
                        float light = Mathf.Clamp01(0.55f - (dx / 85f) * 0.25f + (t - 0.4f) * 0.35f);
                        Color faceCol = light > 0.52f
                            ? Color.Lerp(skin, skinHigh, (light - 0.52f) * 1.4f)
                            : Color.Lerp(skinShadow, skin, light / 0.52f);
                        if (adx > hw - 3.5f) faceCol = Color.Lerp(faceCol, skinShadow, 0.45f);
                        BlendPixel(px, S, x, y, faceCol, aa);
                    }
                }
            }

            // 7. Facial Hair Layer
            if (beardStyle > 0)
            {
                float bAlpha = beardStyle == 1 ? 0.28f : 0.88f;
                if (beardStyle == 1 || beardStyle == 3 || beardStyle == 4)
                {
                    float beardTop = beardStyle == 4 ? 104f : 98f;
                    float beardRadY = beardStyle == 4 ? 28f : 22f;
                    FillLowerJawBeard(px, S, 96f, beardTop, jawWidth + (beardStyle == 4 ? 2.5f : 0f), beardRadY, hairDark, bAlpha);
                    // Cut out clean mouth area inside beard
                    FillEllipse(px, S, 96f, 89f, 13f, 6.5f, skin);
                }
                if (beardStyle == 2) // Goatee
                {
                    FillEllipse(px, S, 96f, 78f, 11f, 7f, hairDark, 0.86f);
                    FillCapsule(px, S, 86f, 94f, 106f, 94f, 2.6f, hairDark, 0.85f);
                }
                if (beardStyle == 3 || beardStyle == 4 || beardStyle == 5) // Mustache
                {
                    FillCapsule(px, S, 85f, 94.5f, 96f, 96f, 3.0f, hairDark, 0.90f);
                    FillCapsule(px, S, 96f, 96f, 107f, 94.5f, 3.0f, hairDark, 0.90f);
                }
            }

            // 8. Mouth & Nose Shading
            FillCapsule(px, S, 88f, 88f, 104f, 89f, 2.0f, skinDeep, 0.85f);
            FillCapsule(px, S, 90f, 86.2f, 102f, 86.5f, 1.8f, Color.Lerp(skin, new Color(0.75f, 0.32f, 0.32f, 1f), 0.28f), 0.7f);
            // Nose bridge & nostrils
            FillCapsule(px, S, 96f, 114f, 95f, 100f, 2.4f, skinHigh, 0.55f);
            FillEllipse(px, S, 96f, 99f, 6.2f, 3.5f, skinShadow, 0.65f);
            FillCircle(px, S, 92.5f, 98f, 1.6f, skinDeep, 0.75f);
            FillCircle(px, S, 99.5f, 98f, 1.6f, skinDeep, 0.75f);

            // 9. Expressive Eyes + Catchlights + Eyebrows
            DrawEye(px, S, 81f, 114f, iris);
            DrawEye(px, S, 111f, 114f, iris);

            int brow = Mathf.Clamp(app.eyebrowStyle, 0, 3);
            float browThick = brow == 2 ? 3.2f : 2.4f;
            float browTilt = brow == 2 ? 2.2f : (brow == 3 ? 0f : 1.2f);
            FillCapsule(px, S, 72f, 122f - browTilt * 0.4f, 89f, 123f + browTilt, browThick, hairDark, 0.92f);
            FillCapsule(px, S, 103f, 123f + browTilt, 120f, 122f - browTilt * 0.4f, browThick, hairDark, 0.92f);
            if (brow == 1) // Cool razor slit on left eyebrow!
            {
                FillCapsule(px, S, 115f, 120f, 117f, 126f, 1.5f, skin);
            }

            // 10. Top / Front Hairstyles (0..9)
            DrawFrontHair(px, S, hairStyle, hair, hairHigh, hairDark);

            // 11. Headbands / Sport Goggles
            if (acc == 1 || acc == 2)
            {
                Color bandCol = acc == 1 ? new Color(0.95f, 0.97f, 1f, 1f) : kitPrimary;
                FillCapsule(px, S, 60f, 134f, 132f, 134f, 5.2f, bandCol, 0.98f);
                FillCapsule(px, S, 62f, 134f, 130f, 134f, 1.4f, kitSecondary, 0.75f);
            }
            else if (acc == 3)
            {
                // Sleek Sport Goggles
                Color lens = new Color(0.08f, 0.75f, 0.92f, 0.58f);
                FillEllipse(px, S, 81f, 114f, 12f, 7.5f, lens, 0.65f);
                FillEllipse(px, S, 111f, 114f, 12f, 7.5f, lens, 0.65f);
                FillCapsule(px, S, 64f, 115f, 128f, 115f, 1.6f, new Color(0.9f, 0.95f, 1f, 0.9f));
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DrawEye(Color[] px, int S, float cx, float cy, Color iris)
        {
            FillEllipse(px, S, cx, cy, 7.5f, 4.4f, new Color(0.96f, 0.98f, 1f, 1f));
            FillCircle(px, S, cx, cy, 3.8f, iris);
            FillCircle(px, S, cx, cy, 1.9f, new Color(0.05f, 0.07f, 0.10f, 1f));
            FillCircle(px, S, cx - 1.3f, cy + 1.3f, 1.1f, Color.white);
            FillCapsule(px, S, cx - 7.5f, cy + 3.2f, cx + 7.5f, cy + 3.0f, 1.3f, new Color(0.08f, 0.06f, 0.07f, 0.85f));
        }

        private static void DrawFrontHair(Color[] px, int S, int style, Color hair, Color hairHigh, Color hairDark)
        {
            switch (style)
            {
                case 0: // Classic Taper Fade
                    FillUpperCap(px, S, 96f, 134f, 39f, 24f, hair, hairHigh);
                    FillCapsule(px, S, 64f, 140f, 126f, 143f, 7f, hair);
                    break;
                case 1: // Textured Crop
                    FillUpperCap(px, S, 96f, 133f, 40f, 23f, hair, hairHigh);
                    for (int i = -3; i <= 3; i++)
                        FillCircle(px, S, 96f + i * 9f, 136f, 7.5f, i % 2 == 0 ? hair : hairDark);
                    break;
                case 2: // Slicked Back Undercut
                    FillUpperCap(px, S, 96f, 138f, 38f, 24f, hairDark, hairHigh);
                    FillCapsule(px, S, 70f, 146f, 122f, 148f, 8f, hairHigh, 0.45f);
                    break;
                case 3: // Curly Top
                    for (int i = -3; i <= 3; i++)
                    {
                        FillCircle(px, S, 96f + i * 9.5f, 144f + (i % 2 == 0 ? 4f : 0f), 11.5f, i % 2 == 0 ? hair : hairDark);
                        FillCircle(px, S, 96f + i * 8f, 154f, 10f, hairHigh, 0.35f);
                    }
                    break;
                case 4: // Braids & Locks
                    FillUpperCap(px, S, 96f, 138f, 41f, 24f, hairDark, hair);
                    for (int i = -3; i <= 3; i++)
                        FillCapsule(px, S, 96f + i * 9f, 154f, 96f + i * 10f, 134f, 4.2f, i % 2 == 0 ? hair : hairHigh);
                    break;
                case 5: // Buzz Cut
                    FillUpperCap(px, S, 96f, 132f, 38.5f, 22f, hairDark, hair, 0.72f);
                    break;
                case 6: // Samurai Knot
                    FillUpperCap(px, S, 96f, 136f, 39f, 22f, hair, hairHigh);
                    break;
                case 7: // Mohawk Crest
                    FillUpperCap(px, S, 96f, 132f, 37f, 18f, hairDark, hair, 0.35f);
                    FillEllipse(px, S, 96f, 152f, 14f, 22f, hair);
                    FillEllipse(px, S, 96f, 156f, 9f, 16f, hairHigh, 0.55f);
                    break;
                case 8: // Wavy Curtain Part
                    FillUpperCap(px, S, 96f, 138f, 42f, 25f, hair, hairHigh);
                    FillCapsule(px, S, 94f, 150f, 62f, 126f, 9.5f, hair);
                    FillCapsule(px, S, 98f, 150f, 130f, 126f, 9.5f, hairDark);
                    break;
                case 9: // Afro Crown
                    FillEllipse(px, S, 96f, 148f, 48f, 30f, hair);
                    FillEllipse(px, S, 90f, 154f, 30f, 16f, hairHigh, 0.28f);
                    break;
            }
        }

        private static void FillUpperCap(Color[] px, int S, float cx, float cy, float rx, float ry, Color baseCol, Color hiCol, float alpha = 1f)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 2)), x1 = Mathf.Min(S - 1, Mathf.CeilToInt(cx + rx + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy)), y1 = Mathf.Min(S - 1, Mathf.CeilToInt(cy + ry + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d <= 1.04f)
                    {
                        float aa = Mathf.Clamp01((1.04f - d) * 14f) * alpha;
                        Color c = Color.Lerp(baseCol, hiCol, Mathf.Clamp01(ny * 0.55f - nx * 0.2f));
                        BlendPixel(px, S, x, y, c, aa);
                    }
                }
            }
        }

        private static void FillLowerJawBeard(Color[] px, int S, float cx, float topY, float rx, float ry, Color col, float alpha)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 2)), x1 = Mathf.Min(S - 1, Mathf.CeilToInt(cx + rx + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(topY - ry - 2)), y1 = Mathf.Min(S - 1, Mathf.CeilToInt(topY));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (topY - y) / ry;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d <= 1.02f)
                    {
                        float aa = Mathf.Clamp01((1.02f - d) * 12f) * alpha;
                        BlendPixel(px, S, x, y, col, aa);
                    }
                }
            }
        }

        private static void FillCircle(Color[] px, int S, float cx, float cy, float r, Color col, float alpha = 1f)
        {
            FillEllipse(px, S, cx, cy, r, r, col, alpha);
        }

        private static void FillEllipse(Color[] px, int S, float cx, float cy, float rx, float ry, Color col, float alpha = 1f)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 2)), x1 = Mathf.Min(S - 1, Mathf.CeilToInt(cx + rx + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 2)), y1 = Mathf.Min(S - 1, Mathf.CeilToInt(cy + ry + 2));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / Mathf.Max(0.5f, rx);
                    float ny = (y - cy) / Mathf.Max(0.5f, ry);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d <= 1.05f)
                    {
                        float aa = Mathf.Clamp01((1.05f - d) * Mathf.Min(rx, ry)) * alpha;
                        BlendPixel(px, S, x, y, col, aa);
                    }
                }
            }
        }

        private static void FillCapsule(Color[] px, int S, float ax, float ay, float bx, float by, float r, Color col, float alpha = 1f)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, bx) - r - 2));
            int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(ax, bx) + r + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, by) - r - 2));
            int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(ay, by) + r + 2));
            Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by);
            Vector2 ab = b - a;
            float abLenSq = Mathf.Max(0.0001f, Vector2.Dot(ab, ab));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLenSq);
                    float d = Vector2.Distance(p, a + ab * t);
                    if (d <= r + 0.8f)
                    {
                        float aa = Mathf.Clamp01(r + 0.8f - d) * alpha;
                        BlendPixel(px, S, x, y, col, aa);
                    }
                }
            }
        }

        private static void BlendPixel(Color[] px, int S, int x, int y, Color src, float alpha)
        {
            if (x < 0 || x >= S || y < 0 || y >= S || alpha <= 0.001f) return;
            int idx = y * S + x;
            float a = Mathf.Clamp01(alpha * src.a);
            Color dst = px[idx];
            px[idx] = new Color(
                dst.r * (1f - a) + src.r * a,
                dst.g * (1f - a) + src.g * a,
                dst.b * (1f - a) + src.b * a,
                1f);
        }
    }
}
