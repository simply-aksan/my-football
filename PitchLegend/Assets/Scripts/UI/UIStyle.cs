using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;

namespace PitchLegend.UI
{
    public static class UIStyle
    {
        // Editorial Broadcast Dark Design Tokens (EA FC Mobile / FotMob Pro Discipline)
        public static readonly Color BgCanvas = Hex("#070B14");
        public static readonly Color SurfaceBar = Hex("#0B111F");
        public static readonly Color SurfaceCard = Hex("#101828");
        public static readonly Color SurfaceCardGlass = new Color(0.063f, 0.094f, 0.157f, 0.92f);
        public static readonly Color SurfaceElevated = Hex("#162238");
        public static readonly Color SurfaceInset = Hex("#0B1220");
        public static readonly Color BorderHairline = Hex("#22314D");
        public static readonly Color BorderSubtle = Hex("#1C2A44");

        // Strictly Disciplined Accent Palette
        public static readonly Color AccentEmerald = Hex("#10B981");     // Sole Primary Action CTA
        public static readonly Color AccentEmeraldDark = Hex("#059669");
        public static readonly Color AccentGold = Hex("#F59E0B");        // Strictly Prestige (OVR, Cash, Trophies, World Cup)
        public static readonly Color AccentSky = Hex("#38BDF8");         // Subtle Info / Progress
        public static readonly Color AccentPurple = Hex("#8B5CF6");      // Manager Mode Indicator Only
        public static readonly Color AccentDanger = Hex("#EF4444");      // Warnings / Injury / Relegation
        public static readonly Color DangerSurface = Hex("#2A1217");
        public static readonly Color DangerText = Hex("#FCA5A5");
        public static readonly Color PrestigeSurface = Hex("#231B0E");

        // Clean Typographic Neutrals
        public static readonly Color TextPrimary = Hex("#F8FAFC");
        public static readonly Color TextSecondary = Hex("#94A3B8");
        public static readonly Color TextMuted = Hex("#64748B");

        private static Font _fontRegular;
        private static Font _fontSemiBold;
        private static Font _fontBold;
        private static Font _fontMono;
        private static Sprite _flatRoundedSprite;
        private static Sprite _circleSprite;
        private static Sprite _ringSprite;
        private static Sprite _pitchSprite;
        private static readonly Dictionary<string, Sprite> _artCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> _uiCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> _flagCache = new Dictionary<string, Sprite>();
        public static readonly Color AccentCyanFocus = Hex("#38D9D9");

        public static Sprite LoadFlagSprite(string nationality)
        {
            if (string.IsNullOrEmpty(nationality)) return null;
            string slug = "flag_" + nationality.Trim().ToLowerInvariant().Replace(" ", "_");
            if (_flagCache.TryGetValue(slug, out Sprite cached)) return cached;
            Sprite loaded = Resources.Load<Sprite>($"Flags/{slug}");
            _flagCache[slug] = loaded;
            return loaded;
        }

        public static Image CreateFlagIcon(string name, Transform parent, string nationality, float width = 46f, float height = 31f)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            Sprite sp = LoadFlagSprite(nationality);
            img.sprite = sp != null ? sp : FlatRoundedSprite;
            img.color = sp != null ? Color.white : SurfaceElevated;
            img.preserveAspect = false;
            img.raycastTarget = false;
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleWidth = 0f;
            return img;
        }

        public static Sprite ResolvePlayerPortrait(CareerSaveData save, ClubConfig club = null)
        {
            if (save == null) return LoadArtSprite("avatar_player");
            if (save.appearance != null && save.appearance.isCustom)
            {
                return CharacterPortraitRenderer.GetPortrait(save.appearance, club, save.nationality, save.manager != null && save.manager.isActive);
            }
            return LoadArtSprite(save.GetAvatarArtKey());
        }

        public static Image CreateSpriteThumbnail(string name, Transform parent, Sprite sprite, float size, Color? borderColor = null)
        {
            Image frame = CreatePanel(name, parent, borderColor ?? BorderHairline, true);
            LayoutElement le = frame.gameObject.AddComponent<LayoutElement>();
            le.minWidth = size;
            le.preferredWidth = size;
            le.minHeight = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;

            Image innerMask = CreatePanel("Mask", frame.transform, Color.white, true);
            innerMask.sprite = FlatRoundedSprite;
            StretchFill(innerMask.rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            Mask mask = innerMask.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            Image art = CreatePanel("Art", innerMask.transform, sprite != null ? Color.white : SurfaceElevated, false);
            if (sprite != null) art.sprite = sprite;
            art.preserveAspect = false;
            art.raycastTarget = false;
            StretchFill(art.rectTransform);
            return frame;
        }

        // FC 26/27 Interactive Focus Task Row (cyan glowing border when highlighted!)
        public static Button CreateFocusTaskRow(string name, Transform parent, string title, string rightBadge, bool highlightFocus, UnityEngine.Events.UnityAction onClick, ClubConfig crestClub = null, string iconKey = "bolt")
        {
            Image row = CreatePanel(name, parent, SurfaceCard, true);
            Sprite sp = LoadUISprite(highlightFocus ? "card_focus_cyan" : "card_hairline");
            if (sp != null) { row.sprite = sp; row.type = Image.Type.Sliced; row.color = Color.white; }

            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 68f;
            le.preferredHeight = 68f;

            Button btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;
            row.gameObject.AddComponent<ButtonPunch>();
            if (onClick != null) btn.onClick.AddListener(onClick);

            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            if (crestClub != null) CreateClubCrest("Cr", row.transform, crestClub, 42f, crestClub.divisionTier);
            else CreateIcon("Ic", row.transform, iconKey, highlightFocus ? AccentCyanFocus : AccentEmerald, 28f);

            Text t = CreateText("Title", row.transform, title, 19, TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            if (!string.IsNullOrEmpty(rightBadge))
            {
                CreatePillBadge("Badge", row.transform, rightBadge, highlightFocus ? new Color(0.08f, 0.32f, 0.36f, 0.9f) : SurfaceInset, highlightFocus ? AccentCyanFocus : AccentGold, 14, 0f, 32f, useMono: true);
            }
            return btn;
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.white;
        }

        public static Sprite LoadArtSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_artCache.TryGetValue(key, out Sprite cached)) return cached;
            Sprite loaded = Resources.Load<Sprite>($"Art/{key}");
            _artCache[key] = loaded;
            return loaded;
        }

        public static Sprite LoadUISprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_uiCache.TryGetValue(key, out Sprite cached)) return cached;
            Sprite loaded = Resources.Load<Sprite>($"UI/{key}");
            _uiCache[key] = loaded;
            return loaded;
        }

        public static Font FontRegular
        {
            get
            {
                if (_fontRegular != null) return _fontRegular;
                _fontRegular = Resources.Load<Font>("Fonts/Inter-Regular") ?? FallbackBuiltinFont();
                return _fontRegular;
            }
        }

        public static Font FontSemiBold
        {
            get
            {
                if (_fontSemiBold != null) return _fontSemiBold;
                _fontSemiBold = Resources.Load<Font>("Fonts/Inter-SemiBold") ?? FontBold;
                return _fontSemiBold;
            }
        }

        public static Font FontBold
        {
            get
            {
                if (_fontBold != null) return _fontBold;
                _fontBold = Resources.Load<Font>("Fonts/Inter-Bold") ?? FontRegular;
                return _fontBold;
            }
        }

        public static Font FontMono
        {
            get
            {
                if (_fontMono != null) return _fontMono;
                _fontMono = Resources.Load<Font>("Fonts/RobotoMono-Bold") ?? FontBold;
                return _fontMono;
            }
        }

        public static Font DefaultFont => FontRegular;

        private static Font FallbackBuiltinFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 24);
            return f;
        }

        public static Sprite RoundedSprite => LoadUISprite("card_hairline") ?? FlatRoundedSprite;

        public static Sprite FlatRoundedSprite
        {
            get
            {
                if (_flatRoundedSprite != null) return _flatRoundedSprite;
                int size = 64, r = 14;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                        float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                        float alpha = Mathf.Clamp01(r + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _flatRoundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return _flatRoundedSprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite != null) return _circleSprite;
                int size = 64;
                float half = size * 0.5f, radius = half - 2f;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                        pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius + 0.8f - d));
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                return _circleSprite;
            }
        }

        public static Sprite RingSprite
        {
            get
            {
                if (_ringSprite != null) return _ringSprite;
                int size = 64;
                float half = size * 0.5f, outer = half - 2f, inner = half - 8f;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                        float a = Mathf.Clamp01(outer + 0.8f - d) * Mathf.Clamp01(d - inner + 0.8f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                return _ringSprite;
            }
        }

        public static Sprite PitchSprite
        {
            get
            {
                if (_pitchSprite != null) return _pitchSprite;
                int w = 512, h = 320;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                Color grassA = Hex("#157A43"), grassB = Hex("#19874B"), lineCol = new Color(1f, 1f, 1f, 0.86f);
                Color[] px = new Color[w * h];
                int margin = 12, pw = w - margin * 2, stripes = 10;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int stripeIdx = Mathf.Clamp((x - margin) * stripes / Mathf.Max(1, pw), 0, stripes - 1);
                        Color col = (stripeIdx % 2 == 0) ? grassA : grassB;
                        bool onBorder = (x >= margin && x <= w - margin && (Mathf.Abs(y - margin) <= 1 || Mathf.Abs(y - (h - margin)) <= 1)) ||
                                        (y >= margin && y <= h - margin && (Mathf.Abs(x - margin) <= 1 || Mathf.Abs(x - (w - margin)) <= 1));
                        bool onHalfway = y >= margin && y <= h - margin && Mathf.Abs(x - w / 2) <= 1;
                        float centerDist = Vector2.Distance(new Vector2(x, y), new Vector2(w * 0.5f, h * 0.5f));
                        bool onCenterCircle = Mathf.Abs(centerDist - 42f) <= 1.5f || centerDist <= 3.5f;
                        if (onBorder || onHalfway || onCenterCircle) col = Color.Lerp(col, lineCol, 0.9f);
                        px[y * w + x] = col;
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                _pitchSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
                return _pitchSprite;
            }
        }

        public static Sprite ResolveIconSprite(string key)
        {
            Sprite crisp = LoadUISprite(key);
            if (crisp != null) return crisp;
            // Friendly short aliases -> crisp 4x-AA UI sprites
            switch (key)
            {
                case "home": crisp = LoadUISprite("nav_home"); break;
                case "train": crisp = LoadUISprite("nav_train"); break;
                case "shop": crisp = LoadUISprite("nav_shop"); break;
                case "league": crisp = LoadUISprite("nav_league"); break;
                case "club": crisp = LoadUISprite("nav_club"); break;
                case "gear":
                case "settings": crisp = LoadUISprite("ui_settings"); break;
                case "ball": crisp = LoadUISprite("ui_ball"); break;
                case "trophy": crisp = LoadUISprite("ui_trophy"); break;
                case "heart":
                case "bolt": crisp = LoadUISprite("ui_bolt"); break;
                case "coin": crisp = LoadUISprite("ui_coin"); break;
                case "back": crisp = LoadUISprite("ui_back"); break;
                case "star": crisp = LoadUISprite("ui_star"); break;
            }
            return crisp ?? ProceduralVectorAssets.GetIcon(key);
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static Image CreatePanel(string name, Transform parent, Color color, bool rounded = false)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (rounded)
            {
                img.sprite = FlatRoundedSprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Image CreateDivider(Transform parent, float topBottomPad = 4f)
        {
            RectTransform wrap = CreateRect("DividerWrap", parent);
            LayoutElement wle = wrap.gameObject.AddComponent<LayoutElement>();
            wle.minHeight = 2f + topBottomPad * 2f;
            wle.preferredHeight = 2f + topBottomPad * 2f;

            Image line = CreatePanel("Line", wrap, BorderSubtle, false);
            line.raycastTarget = false;
            line.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            line.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1.5f);
            return line;
        }

        public static Image CreateIcon(string name, Transform parent, string iconKey, Color tint, float size)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = ResolveIconSprite(iconKey);
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = size;
            le.preferredWidth = size;
            le.minHeight = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;
            return img;
        }

        public static Image CreateClubCrest(string name, Transform parent, ClubConfig club, float size, int tierOverride = 0)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = ProceduralVectorAssets.GetClubCrest(club, tierOverride);
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = size;
            le.preferredWidth = size;
            le.minHeight = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;
            return img;
        }

        public static void CreateHeroBackdrop(Transform parent, string artKey, float darkOverlayAlpha = 0.60f)
        {
            Sprite sp = LoadArtSprite(artKey);
            if (sp == null) return;
            Image bgImg = CreatePanel("HeroArtBg", parent, Color.white, false);
            bgImg.sprite = sp;
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;
            StretchFill(bgImg.rectTransform);

            Image dim = CreatePanel("HeroArtDim", parent, new Color(0.028f, 0.043f, 0.078f, darkOverlayAlpha), false);
            dim.raycastTarget = false;
            StretchFill(dim.rectTransform);
        }

        // Dramatic Editorial Banner Card with 16:9 Custom Illustrated Art + Dark Scrim
        public static Transform CreateIllustratedCard(string name, Transform parent, string artKey, out VerticalLayoutGroup layout, int pad = 24, float spacing = 12f, float scrimAlpha = 0.68f)
        {
            Image outer = CreatePanel(name, parent, Color.white, true);
            Sprite hairline = LoadUISprite("card_elevated");
            if (hairline != null) { outer.sprite = hairline; outer.color = Color.white; }
            else { outer.color = SurfaceElevated; }

            // Clipped background artwork inside card
            Image maskImg = CreatePanel("ArtMask", outer.transform, Color.white, true);
            maskImg.sprite = FlatRoundedSprite;
            maskImg.raycastTarget = false;
            LayoutElement mle = maskImg.gameObject.AddComponent<LayoutElement>();
            mle.ignoreLayout = true;
            StretchFill(maskImg.rectTransform, 2f, 2f, 2f, 2f);
            Mask mask = maskImg.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            Sprite sp = LoadArtSprite(artKey);
            if (sp != null)
            {
                Image bg = CreatePanel("Art", maskImg.transform, Color.white, false);
                bg.sprite = sp;
                bg.preserveAspect = false;
                bg.raycastTarget = false;
                StretchFill(bg.rectTransform);
            }
            Image scrim = CreatePanel("Scrim", maskImg.transform, new Color(0.03f, 0.05f, 0.10f, scrimAlpha), false);
            scrim.raycastTarget = false;
            StretchFill(scrim.rectTransform);

            layout = outer.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return outer.transform;
        }

        public static Image CreateArtThumbnail(string name, Transform parent, string artKey, float size, Color? borderColor = null)
        {
            Image frame = CreatePanel(name, parent, borderColor ?? BorderHairline, true);
            LayoutElement le = frame.gameObject.AddComponent<LayoutElement>();
            le.minWidth = size;
            le.preferredWidth = size;
            le.minHeight = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;

            Image innerMask = CreatePanel("Mask", frame.transform, Color.white, true);
            innerMask.sprite = FlatRoundedSprite;
            StretchFill(innerMask.rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            Mask mask = innerMask.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            Sprite sp = LoadArtSprite(artKey);
            Image art = CreatePanel("Art", innerMask.transform, sp != null ? Color.white : SurfaceElevated, false);
            if (sp != null) art.sprite = sp;
            art.preserveAspect = false;
            art.raycastTarget = false;
            StretchFill(art.rectTransform);
            return frame;
        }

        // Strict 5-Step Editorial Typographic Helpers
        public static Text CreateEyebrow(Transform parent, string text, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            return CreateText("Eyebrow", parent, text.ToUpperInvariant(), 14, color ?? TextMuted, align, FontStyle.Bold);
        }

        public static Text CreateSectionTitle(Transform parent, string text, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            return CreateText("SecTitle", parent, text, 26, color ?? TextPrimary, align, FontStyle.Bold);
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal,
            bool useMono = false,
            bool dropShadow = false)
        {
            RectTransform rt = CreateRect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = useMono ? FontMono : (style == FontStyle.Bold ? FontBold : FontRegular);
            t.text = content;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.fontStyle = style == FontStyle.Italic ? FontStyle.Italic : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            if (dropShadow)
            {
                Shadow sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return t;
        }

        // Strict Button Hierarchy: Primary (Emerald), Secondary (Hairline Slate), Ghost, Prestige (Gold), Danger
        public static Button CreatePrimaryButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick, float height = 78f, string iconKey = null)
        {
            Button btn = CreateStyledButton(name, parent, label, "btn_primary", AccentEmerald, Color.white, 22, onClick, height, iconKey);
            return btn;
        }

        public static Button CreateSecondaryButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick, float height = 68f, string iconKey = null)
        {
            return CreateStyledButton(name, parent, label, "btn_secondary", SurfaceElevated, TextPrimary, 20, onClick, height, iconKey);
        }

        public static Button CreatePrestigeButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick, float height = 70f, string iconKey = null)
        {
            return CreateButton(name, parent, label, PrestigeSurface, AccentGold, 21, onClick, height, iconKey);
        }

        public static Button CreateDangerButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick, float height = 64f, string iconKey = null)
        {
            return CreateButton(name, parent, label, DangerSurface, DangerText, 20, onClick, height, iconKey);
        }

        public static Button CreateGhostButton(string name, Transform parent, string label, Color textColor, UnityEngine.Events.UnityAction onClick, float height = 56f, string iconKey = null)
        {
            return CreateButton(name, parent, label, new Color(1f, 1f, 1f, 0.04f), textColor, 19, onClick, height, iconKey);
        }

        private static Button CreateStyledButton(string name, Transform parent, string label, string spriteKey, Color fallbackColor, Color textColor, int fontSize, UnityEngine.Events.UnityAction onClick, float height, string iconKey)
        {
            Sprite sp = LoadUISprite(spriteKey);
            Button btn = CreateButton(name, parent, label, sp != null ? Color.white : fallbackColor, textColor, fontSize, onClick, height, iconKey);
            if (sp != null)
            {
                Image img = btn.GetComponent<Image>();
                img.sprite = sp;
                img.type = Image.Type.Sliced;
            }
            return btn;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize,
            UnityEngine.Events.UnityAction onClick,
            float preferredHeight = 76f,
            string iconKey = null)
        {
            Image bg = CreatePanel(name, parent, bgColor, true);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            bg.gameObject.AddComponent<ButtonPunch>();

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.45f);
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick);

            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = preferredHeight;
            le.preferredHeight = preferredHeight;

            if (!string.IsNullOrEmpty(iconKey))
            {
                HorizontalLayoutGroup hlg = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(14, 14, 6, 6);
                hlg.spacing = 10f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                CreateIcon("Icon", bg.transform, iconKey, textColor, Mathf.Clamp(fontSize + 6f, 22f, 34f));
                if (!string.IsNullOrEmpty(label))
                    CreateText("Label", bg.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            else
            {
                Text lbl = CreateText("Label", bg.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFill(lbl.rectTransform, 12f, 6f, 12f, 6f);
            }
            return btn;
        }

        public static InputField CreateInputField(string name, Transform parent, string placeholder, string initialValue, float height = 76f)
        {
            Image bg = CreatePanel(name, parent, SurfaceInset, true);
            Sprite pill = LoadUISprite("pill_hairline");
            if (pill != null) { bg.sprite = pill; bg.color = Color.white; }
            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Text ph = CreateText("Placeholder", bg.transform, placeholder, 24, TextMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
            StretchFill(ph.rectTransform, 20f, 8f, 20f, 8f);

            Text txt = CreateText("Text", bg.transform, initialValue, 26, TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            StretchFill(txt.rectTransform, 20f, 8f, 20f, 8f);
            txt.supportRichText = false;

            InputField input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = txt;
            input.placeholder = ph;
            input.text = initialValue;
            input.characterLimit = 22;
            return input;
        }

        public static ScrollRect CreateVerticalScrollView(string name, Transform parent, out RectTransform contentRoot, float spacing = 18f, int pad = 22)
        {
            RectTransform root = CreateRect(name, parent);
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = Color.clear;

            ScrollRect sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 44f;

            RectTransform viewport = CreateRect("Viewport", root);
            StretchFill(viewport);
            Image vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = Color.white;
            Mask mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            contentRoot = CreateRect("Content", viewport);
            contentRoot.anchorMin = new Vector2(0f, 1f);
            contentRoot.anchorMax = new Vector2(1f, 1f);
            contentRoot.pivot = new Vector2(0.5f, 1f);
            contentRoot.anchoredPosition = Vector2.zero;
            contentRoot.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(pad, pad, pad, pad + 26);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = viewport;
            sr.content = contentRoot;
            return sr;
        }

        // Airy Editorial Card with crisp 1px hairline sprite
        public static Image CreateCard(string name, Transform parent, out VerticalLayoutGroup layout, int pad = 22, float spacing = 12f, Color? bgOverride = null, bool elevated = false)
        {
            Image card = CreatePanel(name, parent, bgOverride ?? SurfaceCard, true);
            if (!bgOverride.HasValue)
            {
                Sprite sp = LoadUISprite(elevated ? "card_elevated" : "card_hairline");
                if (sp != null)
                {
                    card.sprite = sp;
                    card.type = Image.Type.Sliced;
                    card.color = Color.white;
                }
            }
            layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return card;
        }

        public static RectTransform CreateHorizontalRow(string name, Transform parent, float spacing = 12f, bool expandWidth = true)
        {
            RectTransform row = CreateRect(name, parent);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = expandWidth;
            hlg.childForceExpandHeight = false;
            return row;
        }

        public static SmoothProgressBar CreateSmoothProgressBar(string name, Transform parent, float normalizedValue, Color fillColor, float height = 10f)
        {
            Image bg = CreatePanel(name, parent, SurfaceInset, true);
            bg.sprite = FlatRoundedSprite;
            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Image fill = CreatePanel("Fill", bg.transform, fillColor, true);
            fill.sprite = FlatRoundedSprite;
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalizedValue), 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            SmoothProgressBar spb = bg.gameObject.AddComponent<SmoothProgressBar>();
            spb.Init(fill.rectTransform, normalizedValue);
            return spb;
        }

        public static Image CreateProgressBar(string name, Transform parent, float normalizedValue, Color fillColor, float height = 10f)
        {
            SmoothProgressBar spb = CreateSmoothProgressBar(name, parent, normalizedValue, fillColor, height);
            return spb.transform.Find("Fill").GetComponent<Image>();
        }

        public static Image CreatePillBadge(string name, Transform parent, string text, Color bgColor, Color textColor, int fontSize = 18, float minWidth = 0f, float height = 42f, string iconKey = null, bool useMono = false)
        {
            Image pill = CreatePanel(name, parent, bgColor, true);
            if (bgColor == SurfaceInset)
            {
                Sprite ps = LoadUISprite("pill_hairline");
                if (ps != null) { pill.sprite = ps; pill.color = Color.white; }
            }
            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            if (minWidth > 0f) { le.minWidth = minWidth; le.preferredWidth = minWidth; }

            if (!string.IsNullOrEmpty(iconKey))
            {
                HorizontalLayoutGroup hlg = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(12, 12, 4, 4);
                hlg.spacing = 6f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                CreateIcon("Ic", pill.transform, iconKey, textColor, fontSize + 3f);
                CreateText("Txt", pill.transform, text, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: useMono);
            }
            else
            {
                HorizontalLayoutGroup hlg = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(14, 14, 4, 4);
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = minWidth > 0f;
                hlg.childForceExpandHeight = true;
                CreateText("Txt", pill.transform, text, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: useMono);
            }
            if (minWidth <= 0f) le.flexibleWidth = 0f;
            return pill;
        }

        public static Image CreateAccentTimelineCard(string name, Transform parent, Color stripeColor, string tag, string headline, string body)
        {
            Image card = CreatePanel(name, parent, SurfaceCard, true);
            Sprite sp = LoadUISprite("card_hairline");
            if (sp != null) { card.sprite = sp; card.color = Color.white; }

            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(0, 20, 0, 0);
            hlg.spacing = 16f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            Image stripe = CreatePanel("Stripe", card.transform, stripeColor, false);
            LayoutElement sle = stripe.gameObject.AddComponent<LayoutElement>();
            sle.minWidth = 6f;
            sle.preferredWidth = 6f;
            sle.flexibleWidth = 0f;

            RectTransform col = CreateRect("BodyCol", card.transform);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(2, 0, 16, 16);
            vlg.spacing = 5f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            RectTransform topRow = CreateHorizontalRow("Top", col, 10f, false);
            Text h = CreateText("Head", topRow, headline, 21, TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            h.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text tg = CreateText("Tag", topRow, tag, 15, TextMuted, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            tg.gameObject.AddComponent<LayoutElement>().minWidth = 96f;

            if (!string.IsNullOrEmpty(body)) CreateText("Body", col, body, 18, TextSecondary, TextAnchor.MiddleLeft);
            return card;
        }

        public static void StretchFill(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
