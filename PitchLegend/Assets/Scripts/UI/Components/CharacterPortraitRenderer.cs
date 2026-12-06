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
            "Porcelain", "Ivory Warm", "Fair Olive", "Mediterranean", "Golden Tan",
            "Honey Bronze", "Caramel", "Rich Amber", "Espresso", "Deep Ebony"
        };

        public static readonly string[] SkinHexes =
        {
            "#FBE2CE", "#F2CCB0", "#E6B48F", "#D99F76", "#C8895E",
            "#B67448", "#9E5E36", "#834926", "#64351B", "#462312"
        };

        public static readonly string[] FaceShapeNames =
        {
            "Athletic Oval", "Chiseled Square", "Sharp V-Taper", "Youthful Compact", "Broad Powerhouse", "High Cheekbone"
        };

        public static readonly string[] EyeShapeNames =
        {
            "Determined Classic", "Fierce Predator", "Expressive Youth", "Almond Maestro", "Deep-Set Stoic", "Hooded Confident"
        };

        public static readonly string[] EyeColorNames =
        {
            "Dark Espresso", "Warm Hazel", "Golden Amber", "Emerald Green",
            "Ice Blue", "Deep Sapphire", "Steel Grey", "Violet Storm"
        };

        public static readonly string[] EyeHexes =
        {
            "#2B1A12", "#7C5228", "#C88A2B", "#10B981",
            "#38BDF8", "#2563EB", "#64748B", "#8B5CF6"
        };

        public static readonly string[] EyebrowNames =
        {
            "Natural Athletic", "Razor Slit", "Fierce Arch", "Thick Powerhouse", "Sharp Flat", "Double Slit"
        };

        public static readonly string[] NoseStyleNames =
        {
            "Classic Straight", "Sharp Aquiline", "Broad Athletic", "Compact Refined", "Strong Sculpted"
        };

        public static readonly string[] MouthStyleNames =
        {
            "Focused Serious", "Confident Smirk", "Victory Grin", "Intense Grit", "Calm Stoic", "Cheeky Smile"
        };

        public static readonly string[] HairStyleNames =
        {
            "Classic Taper Fade", "Textured French Crop", "Slicked Back Undercut", "Curly Top Fade",
            "Dreadlocks & Braids", "Sharp Buzz + Lineup", "Samurai Top Knot", "Mohawk Warrior",
            "Wavy Curtain Flow", "Sculpted Afro Crown", "Street Burst Fade", "Geometric Cornrows",
            "Modern Mullet Flow", "Long Flowing Mane", "Spiky Pompadour", "Clean Shaved Legend"
        };

        public static readonly string[] HairColorNames =
        {
            "Jet Black", "Espresso Brown", "Chestnut", "Ash Brown",
            "Golden Blonde", "Platinum Ice", "Copper Red", "Silver Veteran",
            "Gold Ombre Tips", "Frosted Platinum", "Crimson Volt", "Electric Cyan"
        };

        public static readonly string[] HairHexes =
        {
            "#181B24", "#332219", "#5C3A24", "#7C5B42",
            "#DCAA4A", "#E6EDF5", "#B84A24", "#9BA4B4",
            "#1A1D26", "#231C18", "#DC2626", "#06B6D4"
        };

        public static readonly string[] HairSwatchPreviewHexes =
        {
            "#181B24", "#332219", "#5C3A24", "#7C5B42",
            "#DCAA4A", "#E6EDF5", "#B84A24", "#9BA4B4",
            "#E8B94E", "#CBD5E1", "#DC2626", "#06B6D4"
        };

        public static readonly string[] FacialHairNames =
        {
            "Clean Shaven", "Designer Stubble", "Sharp Goatee", "Sculpted Boxed",
            "Full Captain Beard", "Chevron Mustache", "Chinstrap Razor", "Rugged Anchor"
        };

        public static readonly string[] FaceDetailNames =
        {
            "Clean Skin", "Cheek Battle Scar", "Brow & Bridge Scar", "Sun Freckles",
            "Eye-Black Stripes", "Beauty Mark", "Nose Bridge Tape"
        };

        public static readonly string[] AccessoryNames =
        {
            "None", "White Headband", "Club Headband", "Carbon Face Mask",
            "Sport Goggles", "Diamond Studs", "24K Gold Hoops", "Winged Neck Ink", "Tribal Collar Ink"
        };

        public static readonly string[] KitPatternNames =
        {
            "Modern Aero", "Classic Stripes", "Victory Sash", "Heritage Hoops", "Half & Half"
        };

        public static readonly string[] PresetNames =
        {
            "Garuda Star", "La Masia Kid", "Samba Flair", "EPL Tank", "Nordic Striker", "Club Legend"
        };

        private const int PortraitSize = 512;
        private static readonly Dictionary<string, Color32[]> _layerCache = new Dictionary<string, Color32[]>();
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static readonly List<string> _lruKeys = new List<string>();

        public static int CachedPortraitCount => _spriteCache.Count;
        public static int EvictedPortraitCount { get; private set; }
        public static int LoadedLayerCount => _layerCache.Count;

        public static void ApplyPreset(CharacterAppearance app, int presetIdx)
        {
            if (app == null) return;
            app.isCustom = true;
            switch (((presetIdx % PresetNames.Length) + PresetNames.Length) % PresetNames.Length)
            {
                case 0: // Garuda Star
                    app.skinTone = 4; app.faceShape = 0; app.eyeShape = 0; app.eyeColor = 0;
                    app.eyebrowStyle = 0; app.noseStyle = 0; app.mouthStyle = 0;
                    app.hairStyle = 0; app.hairColor = 0; app.facialHair = 1;
                    app.faceDetail = 0; app.accessory = 0; app.kitPattern = 0;
                    break;
                case 1: // La Masia Wonderkid
                    app.skinTone = 3; app.faceShape = 3; app.eyeShape = 2; app.eyeColor = 0;
                    app.eyebrowStyle = 1; app.noseStyle = 3; app.mouthStyle = 5;
                    app.hairStyle = 3; app.hairColor = 0; app.facialHair = 0;
                    app.faceDetail = 0; app.accessory = 2; app.kitPattern = 1;
                    break;
                case 2: // Samba Flair
                    app.skinTone = 6; app.faceShape = 5; app.eyeShape = 3; app.eyeColor = 1;
                    app.eyebrowStyle = 5; app.noseStyle = 2; app.mouthStyle = 2;
                    app.hairStyle = 4; app.hairColor = 0; app.facialHair = 2;
                    app.faceDetail = 0; app.accessory = 1; app.kitPattern = 2;
                    break;
                case 3: // Premier League Powerhouse
                    app.skinTone = 8; app.faceShape = 1; app.eyeShape = 1; app.eyeColor = 0;
                    app.eyebrowStyle = 2; app.noseStyle = 2; app.mouthStyle = 3;
                    app.hairStyle = 11; app.hairColor = 0; app.facialHair = 3;
                    app.faceDetail = 4; app.accessory = 0; app.kitPattern = 0;
                    break;
                case 4: // Nordic Striker
                    app.skinTone = 0; app.faceShape = 1; app.eyeShape = 1; app.eyeColor = 4;
                    app.eyebrowStyle = 4; app.noseStyle = 1; app.mouthStyle = 0;
                    app.hairStyle = 13; app.hairColor = 4; app.facialHair = 0;
                    app.faceDetail = 1; app.accessory = 1; app.kitPattern = 0;
                    break;
                default: // Club Legend Captain
                    app.skinTone = 2; app.faceShape = 4; app.eyeShape = 4; app.eyeColor = 3;
                    app.eyebrowStyle = 3; app.noseStyle = 4; app.mouthStyle = 1;
                    app.hairStyle = 2; app.hairColor = 1; app.facialHair = 4;
                    app.faceDetail = 2; app.accessory = 0; app.kitPattern = 1;
                    break;
            }
        }

        public static void Randomize(CharacterAppearance app, System.Random rng = null, bool unlockedFreeOnly = true)
        {
            if (app == null) return;
            rng = rng ?? new System.Random();
            app.isCustom = true;
            app.skinTone = rng.Next(SkinToneNames.Length);
            app.faceShape = rng.Next(FaceShapeNames.Length);
            app.eyeShape = rng.Next(EyeShapeNames.Length);
            app.eyeColor = rng.Next(EyeColorNames.Length);
            app.eyebrowStyle = rng.Next(EyebrowNames.Length);
            app.noseStyle = rng.Next(NoseStyleNames.Length);
            app.mouthStyle = rng.Next(MouthStyleNames.Length);
            app.hairStyle = rng.Next(HairStyleNames.Length);
            app.hairColor = rng.Next(unlockedFreeOnly ? 8 : HairColorNames.Length);
            app.facialHair = rng.NextDouble() < 0.42 ? 0 : rng.Next(FacialHairNames.Length);
            app.faceDetail = rng.NextDouble() < 0.60 ? 0 : rng.Next(FaceDetailNames.Length);
            if (unlockedFreeOnly)
            {
                int[] freeAcc = { 0, 0, 0, 1, 2, 4 };
                app.accessory = freeAcc[rng.Next(freeAcc.Length)];
            }
            else
            {
                app.accessory = rng.NextDouble() < 0.45 ? 0 : rng.Next(AccessoryNames.Length);
            }
            app.kitPattern = rng.Next(KitPatternNames.Length);
        }

        public static Sprite GetPortrait(CharacterAppearance app, ClubConfig club = null, string nationality = null, bool isManager = false)
        {
            return GetPortrait(app, club, nationality, isManager ? PortraitOutfitMode.ManagerSuit : PortraitOutfitMode.AutoClub, false, false);
        }

        public static Sprite GetPortrait(
            CharacterAppearance app,
            ClubConfig club,
            string nationality,
            PortraitOutfitMode outfitMode,
            bool showCaptainArmband = false,
            bool showAging = false)
        {
            if (app == null) app = new CharacterAppearance();

            bool useNationColors = outfitMode == PortraitOutfitMode.NationalTeam || club == null;
            string priHex = !useNationColors && !string.IsNullOrEmpty(club.primaryColor) ? club.primaryColor : GetNationKitHex(nationality, true);
            string secHex = !useNationColors && !string.IsNullOrEmpty(club.secondaryColor) ? club.secondaryColor : GetNationKitHex(nationality, false);

            bool effectiveCaptain = showCaptainArmband && (outfitMode == PortraitOutfitMode.AutoClub || outfitMode == PortraitOutfitMode.NationalTeam);
            bool effectiveAging = showAging && app.enableAging;

            string key = app.GetCacheKey(priHex, secHex, outfitMode, effectiveCaptain, effectiveAging);
            if (_spriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                _lruKeys.Remove(key);
                _lruKeys.Add(key);
                return cached;
            }

            if (_spriteCache.Count >= 36)
            {
                int toEvict = Mathf.Min(12, _lruKeys.Count);
                for (int i = 0; i < toEvict; i++)
                {
                    string oldKey = _lruKeys[0];
                    _lruKeys.RemoveAt(0);
                    if (_spriteCache.TryGetValue(oldKey, out Sprite oldSp))
                    {
                        _spriteCache.Remove(oldKey);
                        DestroyRuntimeSprite(oldSp);
                        EvictedPortraitCount++;
                    }
                }
            }

            Sprite built = CompositeModularPortrait(app, UIStyle.Hex(priHex), UIStyle.Hex(secHex), outfitMode, effectiveCaptain, effectiveAging);
            _spriteCache[key] = built;
            _lruKeys.Remove(key);
            _lruKeys.Add(key);
            return built;
        }

        public static int VerifyAllModularLayersExist()
        {
            int count = 0;
            string[] singles = { "bg_club", "bg_intl", "bg_gala", "bg_manager", "outfit_tuxedo", "outfit_manager", "armband_captain", "aging_lines" };
            for (int i = 0; i < singles.Length; i++) if (LoadLayerPixels(singles[i]) != null) count++;
            for (int i = 0; i < 6; i++) if (LoadLayerPixels($"face_{i}") != null) count++;
            for (int i = 0; i < 6; i++)
            {
                if (LoadLayerPixels($"eyes_base_{i}") != null) count++;
                if (LoadLayerPixels($"eyes_iris_{i}") != null) count++;
                if (LoadLayerPixels($"eyes_spec_{i}") != null) count++;
                if (LoadLayerPixels($"brow_{i}") != null) count++;
                if (LoadLayerPixels($"mouth_{i}") != null) count++;
            }
            for (int i = 0; i < 5; i++)
            {
                if (LoadLayerPixels($"nose_{i}") != null) count++;
                if (LoadLayerPixels($"kit_{i}") != null) count++;
            }
            for (int i = 0; i < 16; i++)
            {
                if (LoadLayerPixels($"hair_b_{i}") != null) count++;
                if (LoadLayerPixels($"hair_f_{i}") != null) count++;
            }
            for (int i = 0; i < 8; i++) if (LoadLayerPixels($"beard_{i}") != null) count++;
            for (int i = 0; i < 7; i++) if (LoadLayerPixels($"detail_{i}") != null) count++;
            for (int i = 0; i < 9; i++) if (LoadLayerPixels($"acc_{i}") != null) count++;
            return count;
        }

        private static Color32[] LoadLayerPixels(string layerName)
        {
            if (_layerCache.TryGetValue(layerName, out Color32[] cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>($"Avatar/{layerName}");
            if (tex == null)
            {
                Sprite sp = Resources.Load<Sprite>($"Avatar/{layerName}");
                if (sp != null) tex = sp.texture;
            }
            if (tex == null) return null;
            if (tex.width != PortraitSize || tex.height != PortraitSize) return null;

            Color32[] pixels;
            try
            {
                pixels = tex.GetPixels32();
            }
            catch
            {
                return null;
            }
            _layerCache[layerName] = pixels;
            return pixels;
        }

        private static Sprite CompositeModularPortrait(
            CharacterAppearance app,
            Color kitPrimary,
            Color kitSecondary,
            PortraitOutfitMode outfitMode,
            bool showCaptainArmband,
            bool showAging)
        {
            int total = PortraitSize * PortraitSize;
            Color32[] dst = new Color32[total];

            string bgKey = outfitMode == PortraitOutfitMode.GalaTuxedo ? "bg_gala"
                         : (outfitMode == PortraitOutfitMode.ManagerSuit ? "bg_manager"
                         : (outfitMode == PortraitOutfitMode.NationalTeam ? "bg_intl" : "bg_club"));

            Color32[] bgPx = LoadLayerPixels(bgKey);
            if (bgPx != null)
            {
                Array.Copy(bgPx, dst, total);
                // Subtle dynamic kit-color atmospheric tint on club backdrop rim
                if (outfitMode == PortraitOutfitMode.AutoClub)
                {
                    ApplySubtleBackdropTint(dst, kitPrimary, 0.14f);
                }
            }
            else
            {
                Color32 fallbackBg = new Color32(10, 18, 32, 255);
                for (int i = 0; i < total; i++) dst[i] = fallbackBg;
            }

            int skinIdx = Mathf.Clamp(app.skinTone, 0, SkinHexes.Length - 1);
            int faceIdx = Mathf.Clamp(app.faceShape, 0, FaceShapeNames.Length - 1);
            int eyeIdx = Mathf.Clamp(app.eyeShape, 0, EyeShapeNames.Length - 1);
            int eyeColIdx = Mathf.Clamp(app.eyeColor, 0, EyeHexes.Length - 1);
            int browIdx = Mathf.Clamp(app.eyebrowStyle, 0, EyebrowNames.Length - 1);
            int noseIdx = Mathf.Clamp(app.noseStyle, 0, NoseStyleNames.Length - 1);
            int mouthIdx = Mathf.Clamp(app.mouthStyle, 0, MouthStyleNames.Length - 1);
            int hairIdx = Mathf.Clamp(app.hairStyle, 0, HairStyleNames.Length - 1);
            int hairColIdx = Mathf.Clamp(app.hairColor, 0, HairHexes.Length - 1);
            int beardIdx = Mathf.Clamp(app.facialHair, 0, FacialHairNames.Length - 1);
            int detailIdx = Mathf.Clamp(app.faceDetail, 0, FaceDetailNames.Length - 1);
            int accIdx = Mathf.Clamp(app.accessory, 0, AccessoryNames.Length - 1);
            int kitIdx = Mathf.Clamp(app.kitPattern, 0, KitPatternNames.Length - 1);

            Color skinCol = UIStyle.Hex(SkinHexes[skinIdx]);
            Color hairCol = UIStyle.Hex(HairHexes[hairColIdx]);
            Color eyeCol = UIStyle.Hex(EyeHexes[eyeColIdx]);

            bool hasOmbre = hairColIdx == 8 || hairColIdx == 9;
            Color ombreTip = hairColIdx == 8 ? UIStyle.Hex("#E8B94E") : UIStyle.Hex("#E6F0FA");

            Color skinShadowTint = new Color(0.40f, 0.15f, 0.10f, 1f);
            Color skinHighTint = new Color(1.00f, 0.94f, 0.88f, 1f);
            Color hairShadowTint = new Color(0.05f, 0.05f, 0.08f, 1f);
            Color hairHighTint = new Color(0.92f, 0.96f, 1.00f, 1f);
            Color eyeShadowTint = new Color(0.04f, 0.05f, 0.07f, 1f);
            Color eyeHighTint = Color.white;
            Color goldAccent = new Color(0.97f, 0.80f, 0.29f, 1f);

            // 1. Back Hair Layer
            BlendRampLayer(dst, LoadLayerPixels($"hair_b_{hairIdx}"), hairCol, hairShadowTint, hairHighTint, hasOmbre, ombreTip);

            // 2. Sculpted Face, Ears & Muscular Neck
            BlendRampLayer(dst, LoadLayerPixels($"face_{faceIdx}"), skinCol, skinShadowTint, skinHighTint, false, Color.white);

            // 3. Outfit Layer (Dynamic Club/National Kit, Gala Tuxedo, or Manager Suit!)
            if (outfitMode == PortraitOutfitMode.GalaTuxedo)
            {
                BlendDirectLayer(dst, LoadLayerPixels("outfit_tuxedo"));
            }
            else if (outfitMode == PortraitOutfitMode.ManagerSuit)
            {
                BlendDirectLayer(dst, LoadLayerPixels("outfit_manager"));
            }
            else
            {
                BlendKitRgbLayer(dst, LoadLayerPixels($"kit_{kitIdx}"), kitPrimary, kitSecondary, goldAccent);
                if (showCaptainArmband)
                    BlendDirectLayer(dst, LoadLayerPixels("armband_captain"));
            }

            // 4. Face Details & Optional Veteran Aging Lines
            if (detailIdx > 0) BlendDirectLayer(dst, LoadLayerPixels($"detail_{detailIdx}"));
            if (showAging) BlendDirectLayer(dst, LoadLayerPixels("aging_lines"));

            // 5. Neck Tattoos (rendered beneath beard/chin!)
            if (accIdx == 7 || accIdx == 8)
                BlendDirectLayer(dst, LoadLayerPixels($"acc_{accIdx}"));

            // 6. Facial Hair / Beard
            if (beardIdx > 0)
                BlendRampLayer(dst, LoadLayerPixels($"beard_{beardIdx}"), hairCol, hairShadowTint, hairHighTint, false, Color.white);

            // 7. Eyes (Sclera -> Tinted Iris -> Specular Catchlights & Lash Line)
            BlendDirectLayer(dst, LoadLayerPixels($"eyes_base_{eyeIdx}"));
            BlendRampLayer(dst, LoadLayerPixels($"eyes_iris_{eyeIdx}"), eyeCol, eyeShadowTint, eyeHighTint, false, Color.white);
            BlendDirectLayer(dst, LoadLayerPixels($"eyes_spec_{eyeIdx}"));

            // 8. Nose, Mouth & Eyebrows
            BlendRampLayer(dst, LoadLayerPixels($"nose_{noseIdx}"), skinCol, skinShadowTint, skinHighTint, false, Color.white);
            BlendDirectLayer(dst, LoadLayerPixels($"mouth_{mouthIdx}"));
            BlendRampLayer(dst, LoadLayerPixels($"brow_{browIdx}"), hairCol, hairShadowTint, hairHighTint, false, Color.white);

            // 9. Front Hair Silhouette
            BlendRampLayer(dst, LoadLayerPixels($"hair_f_{hairIdx}"), hairCol, hairShadowTint, hairHighTint, hasOmbre, ombreTip);

            // 10. Face Accessories (Headbands, Carbon Mask, Goggles, Studs)
            if (accIdx == 1 || accIdx == 3 || accIdx == 4 || accIdx == 5 || accIdx == 6)
            {
                BlendDirectLayer(dst, LoadLayerPixels($"acc_{accIdx}"));
            }
            else if (accIdx == 2)
            {
                BlendKitRgbLayer(dst, LoadLayerPixels("acc_2"), kitPrimary, kitSecondary, goldAccent);
            }

            Texture2D outTex = new Texture2D(PortraitSize, PortraitSize, TextureFormat.RGBA32, false);
            outTex.wrapMode = TextureWrapMode.Clamp;
            outTex.filterMode = FilterMode.Bilinear;
            outTex.SetPixels32(dst);
            outTex.Apply(false, true); // makeNoLongerReadable=true saves 1MB CPU RAM per cached portrait!
            return Sprite.Create(outTex, new Rect(0, 0, PortraitSize, PortraitSize), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void ApplySubtleBackdropTint(Color32[] dst, Color tint, float strength)
        {
            float tr = tint.r * 255f;
            float tg = tint.g * 255f;
            float tb = tint.b * 255f;
            float inv = 1f - strength;
            for (int i = 0; i < dst.Length; i++)
            {
                Color32 c = dst[i];
                // Only tint brighter glow pixels slightly so dark obsidian corners stay crisp
                float lum = (c.r + c.g + c.b) / 765f;
                float w = strength * Mathf.Clamp01(lum * 1.8f);
                if (w > 0.005f)
                {
                    float iw = 1f - w;
                    dst[i] = new Color32(
                        (byte)Mathf.Clamp(c.r * iw + tr * w, 0, 255),
                        (byte)Mathf.Clamp(c.g * iw + tg * w, 0, 255),
                        (byte)Mathf.Clamp(c.b * iw + tb * w, 0, 255),
                        255);
                }
            }
        }

        private static void BlendDirectLayer(Color32[] dst, Color32[] src)
        {
            if (src == null) return;
            for (int i = 0; i < src.Length; i++)
            {
                byte a = src[i].a;
                if (a == 0) continue;
                if (a == 255)
                {
                    dst[i] = src[i];
                }
                else
                {
                    int ia = 255 - a;
                    Color32 d = dst[i];
                    Color32 s = src[i];
                    dst[i] = new Color32(
                        (byte)((s.r * a + d.r * ia) / 255),
                        (byte)((s.g * a + d.g * ia) / 255),
                        (byte)((s.b * a + d.b * ia) / 255),
                        255);
                }
            }
        }

        private static void BlendRampLayer(
            Color32[] dst,
            Color32[] src,
            Color baseCol,
            Color shadowTint,
            Color highTint,
            bool hasOmbre,
            Color ombreTip)
        {
            if (src == null) return;

            float br = baseCol.r * 255f, bg = baseCol.g * 255f, bb = baseCol.b * 255f;
            float sr = br * 0.54f + shadowTint.r * 255f * 0.46f;
            float sg = bg * 0.54f + shadowTint.g * 255f * 0.46f;
            float sb = bb * 0.54f + shadowTint.b * 255f * 0.46f;
            float hr = br * 0.68f + highTint.r * 255f * 0.32f;
            float hg = bg * 0.68f + highTint.g * 255f * 0.32f;
            float hb = bb * 0.68f + highTint.b * 255f * 0.32f;

            const float inkR = 20f, inkG = 15f, inkB = 24f;
            float or_r = ombreTip.r * 255f, or_g = ombreTip.g * 255f, or_b = ombreTip.b * 255f;

            for (int i = 0; i < src.Length; i++)
            {
                byte a = src[i].a;
                if (a == 0) continue;

                float lum = src[i].r * (1f / 255f);
                float cbr = br, cbg = bg, cbb = bb;
                float csr = sr, csg = sg, csb = sb;
                float chr = hr, chg = hg, chb = hb;

                if (hasOmbre)
                {
                    // Unity Texture2D y=0 is bottom, y=511 is top! Top 40% of canvas gets frosted/bleached tip gradient!
                    int y = i / PortraitSize;
                    float fromTop = 1f - (y * (1f / (PortraitSize - 1)));
                    float tw = Mathf.Clamp01((0.40f - fromTop) * (1f / 0.22f));
                    if (tw > 0.001f)
                    {
                        float itw = 1f - tw;
                        cbr = br * itw + or_r * tw;
                        cbg = bg * itw + or_g * tw;
                        cbb = bb * itw + or_b * tw;
                        chr = hr * itw + Mathf.Min(255f, or_r * 1.18f) * tw;
                        chg = hg * itw + Mathf.Min(255f, or_g * 1.18f) * tw;
                        chb = hb * itw + Mathf.Min(255f, or_b * 1.18f) * tw;
                        float stw = tw * 0.6f;
                        float istw = 1f - stw;
                        csr = sr * istw + (or_r * 0.65f) * stw;
                        csg = sg * istw + (or_g * 0.65f) * stw;
                        csb = sb * istw + (or_b * 0.65f) * stw;
                    }
                }

                float r, g, b;
                if (lum < 0.18f)
                {
                    float t0 = (lum * (1f / 0.18f)) * 0.35f;
                    float it0 = 1f - t0;
                    r = inkR * it0 + csr * t0;
                    g = inkG * it0 + csg * t0;
                    b = inkB * it0 + csb * t0;
                }
                else if (lum < 0.62f)
                {
                    float t1 = (lum - 0.18f) * (1f / 0.44f);
                    float it1 = 1f - t1;
                    r = csr * it1 + cbr * t1;
                    g = csg * it1 + cbg * t1;
                    b = csb * it1 + cbb * t1;
                }
                else
                {
                    float t2 = (lum - 0.62f) * (1f / 0.38f);
                    float it2 = 1f - t2;
                    r = cbr * it2 + chr * t2;
                    g = cbg * it2 + chg * t2;
                    b = cbb * it2 + chb * t2;
                }

                if (a == 255)
                {
                    dst[i] = new Color32((byte)r, (byte)g, (byte)b, 255);
                }
                else
                {
                    float fa = a * (1f / 255f);
                    float ifa = 1f - fa;
                    Color32 d = dst[i];
                    dst[i] = new Color32(
                        (byte)(r * fa + d.r * ifa),
                        (byte)(g * fa + d.g * ifa),
                        (byte)(b * fa + d.b * ifa),
                        255);
                }
            }
        }

        private static void BlendKitRgbLayer(Color32[] dst, Color32[] src, Color pri, Color sec, Color acc)
        {
            if (src == null) return;
            float pr = pri.r, pg = pri.g, pb = pri.b;
            float sr = sec.r, sg = sec.g, sb = sec.b;
            float ar = acc.r, ag = acc.g, ab = acc.b;

            for (int i = 0; i < src.Length; i++)
            {
                byte a = src[i].a;
                if (a == 0) continue;

                byte srB = src[i].r, sgB = src[i].g, sbB = src[i].b;
                byte mx = srB > sgB ? (srB > sbB ? srB : sbB) : (sgB > sbB ? sgB : sbB);

                float r, g, b;
                if (mx < 42)
                {
                    r = 16f; g = 18f; b = 24f;
                }
                else
                {
                    r = srB * pr + sgB * sr + sbB * ar;
                    g = srB * pg + sgB * sg + sbB * ag;
                    b = srB * pb + sgB * sb + sbB * ab;
                    if (r > 255f) r = 255f;
                    if (g > 255f) g = 255f;
                    if (b > 255f) b = 255f;
                }

                if (a == 255)
                {
                    dst[i] = new Color32((byte)r, (byte)g, (byte)b, 255);
                }
                else
                {
                    float fa = a * (1f / 255f);
                    float ifa = 1f - fa;
                    Color32 d = dst[i];
                    dst[i] = new Color32(
                        (byte)(r * fa + d.r * ifa),
                        (byte)(g * fa + d.g * ifa),
                        (byte)(b * fa + d.b * ifa),
                        255);
                }
            }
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

        public static string GetNationKitHex(string nat, bool primary)
        {
            switch (nat)
            {
                case "Indonesia": return primary ? "#CE1126" : "#FFFFFF";
                case "Malaysia": return primary ? "#FACC15" : "#111827";
                case "Thailand": return primary ? "#1D4ED8" : "#DC2626";
                case "Vietnam": return primary ? "#DA251D" : "#FACC15";
                case "Singapore": return primary ? "#EF4444" : "#FFFFFF";
                case "Philippines": return primary ? "#2563EB" : "#FACC15";
                case "Japan": return primary ? "#1D4ED8" : "#FFFFFF";
                case "South Korea": return primary ? "#DC2626" : "#1E3A8A";
                case "Saudi Arabia": return primary ? "#15803D" : "#FFFFFF";
                case "Australia": return primary ? "#FACC15" : "#15803D";
                case "Iran": return primary ? "#F8FAFC" : "#16A34A";
                case "Qatar": return primary ? "#7F1D1D" : "#FFFFFF";
                case "Iraq": return primary ? "#15803D" : "#FFFFFF";
                case "Uzbekistan": return primary ? "#0284C7" : "#FFFFFF";
                case "China": return primary ? "#DC2626" : "#FACC15";
                case "India": return primary ? "#2563EB" : "#F97316";
                case "Brazil": return primary ? "#FACC15" : "#15803D";
                case "Argentina": return primary ? "#38BDF8" : "#FFFFFF";
                case "Uruguay": return primary ? "#38BDF8" : "#111827";
                case "Colombia": return primary ? "#FACC15" : "#1E3A8A";
                case "Chile": return primary ? "#DC2626" : "#1D4ED8";
                case "Ecuador": return primary ? "#FACC15" : "#1E40AF";
                case "Peru": return primary ? "#F8FAFC" : "#DC2626";
                case "Paraguay": return primary ? "#DC2626" : "#FFFFFF";
                case "USA": return primary ? "#1E3A8A" : "#DC2626";
                case "Mexico": return primary ? "#15803D" : "#DC2626";
                case "Canada": return primary ? "#DC2626" : "#FFFFFF";
                case "France": return primary ? "#1E3A8A" : "#EF4444";
                case "England": return primary ? "#F8FAFC" : "#1E3A8A";
                case "Spain": return primary ? "#DC2626" : "#FACC15";
                case "Germany": return primary ? "#F8FAFC" : "#111827";
                case "Italy": return primary ? "#2563EB" : "#FFFFFF";
                case "Portugal": return primary ? "#B91C1C" : "#15803D";
                case "Netherlands": return primary ? "#F97316" : "#111827";
                case "Belgium": return primary ? "#DC2626" : "#FACC15";
                case "Croatia": return primary ? "#DC2626" : "#FFFFFF";
                case "Norway": return primary ? "#DC2626" : "#1E3A8A";
                case "Denmark": return primary ? "#DC2626" : "#FFFFFF";
                case "Sweden": return primary ? "#FACC15" : "#1D4ED8";
                case "Switzerland": return primary ? "#DC2626" : "#FFFFFF";
                case "Poland": return primary ? "#F8FAFC" : "#DC2626";
                case "Turkey": return primary ? "#DC2626" : "#FFFFFF";
                case "Scotland": return primary ? "#1E3A8A" : "#FFFFFF";
                case "Morocco": return primary ? "#B91C1C" : "#15803D";
                case "Senegal": return primary ? "#15803D" : "#FACC15";
                case "Nigeria": return primary ? "#15803D" : "#FFFFFF";
                case "Egypt": return primary ? "#DC2626" : "#111827";
                case "Ivory Coast": return primary ? "#F97316" : "#15803D";
                default: return primary ? "#10B981" : "#F8FAFC";
            }
        }
    }
}
