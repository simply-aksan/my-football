using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PitchLegend.UI
{
    public static class UIStyle
    {
        // Deep stadium-night esports design tokens
        public static readonly Color BgCanvas = Hex("#0B1220");
        public static readonly Color SurfaceCard = Hex("#131E33");
        public static readonly Color SurfaceCardGlass = new Color(0.075f, 0.118f, 0.200f, 0.90f);
        public static readonly Color SurfaceElevated = Hex("#1B2A44");
        public static readonly Color SurfaceInset = Hex("#0E1729");
        public static readonly Color BorderSubtle = Hex("#263859");

        public static readonly Color AccentEmerald = Hex("#10B981");
        public static readonly Color AccentEmeraldDark = Hex("#059669");
        public static readonly Color AccentGold = Hex("#F59E0B");
        public static readonly Color AccentSky = Hex("#38BDF8");
        public static readonly Color AccentPurple = Hex("#8B5CF6");
        public static readonly Color AccentDanger = Hex("#EF4444");

        public static readonly Color TextPrimary = Hex("#F8FAFC");
        public static readonly Color TextSecondary = Hex("#94A3B8");
        public static readonly Color TextMuted = Hex("#64748B");

        private static Font _cachedFont;
        private static Sprite _roundedSprite;
        private static Sprite _circleSprite;
        private static Sprite _ringSprite;
        private static Sprite _pitchSprite;
        private static readonly Dictionary<string, Sprite> _artCache = new Dictionary<string, Sprite>();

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

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont != null) return _cachedFont;
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_cachedFont == null) _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (_cachedFont == null) _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
                return _cachedFont;
            }
        }

        public static Sprite RoundedSprite
        {
            get
            {
                if (_roundedSprite != null) return _roundedSprite;
                int size = 64;
                int r = 14;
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
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01(r + 0.5f - dist);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return _roundedSprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite != null) return _circleSprite;
                int size = 64;
                float half = size * 0.5f;
                float radius = half - 2f;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                        float a = Mathf.Clamp01(radius + 0.8f - d);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, a);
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
                float half = size * 0.5f;
                float outer = half - 2f;
                float inner = half - 8f;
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
                int w = 512;
                int h = 320;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;

                Color grassA = Hex("#157A43");
                Color grassB = Hex("#19874B");
                Color lineCol = new Color(1f, 1f, 1f, 0.86f);
                Color[] px = new Color[w * h];

                int margin = 12;
                int pw = w - margin * 2;
                int stripes = 10;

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

                        int penW = 74, penH = 160;
                        int penYMin = (h - penH) / 2, penYMax = (h + penH) / 2;
                        bool leftPen = (y >= penYMin && y <= penYMax && Mathf.Abs(x - (margin + penW)) <= 1) ||
                                       (x >= margin && x <= margin + penW && (Mathf.Abs(y - penYMin) <= 1 || Mathf.Abs(y - penYMax) <= 1));
                        bool rightPen = (y >= penYMin && y <= penYMax && Mathf.Abs(x - (w - margin - penW)) <= 1) ||
                                        (x >= w - margin - penW && x <= w - margin && (Mathf.Abs(y - penYMin) <= 1 || Mathf.Abs(y - penYMax) <= 1));

                        if (onBorder || onHalfway || onCenterCircle || leftPen || rightPen)
                            col = Color.Lerp(col, lineCol, 0.9f);

                        px[y * w + x] = col;
                    }
                }
                tex.SetPixels(px);
                tex.Apply();
                _pitchSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
                return _pitchSprite;
            }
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
                img.sprite = RoundedSprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static void CreateHeroBackdrop(Transform parent, string artKey, float darkOverlayAlpha = 0.62f)
        {
            Sprite sp = LoadArtSprite(artKey);
            if (sp == null) return;

            Image bgImg = CreatePanel("HeroArtBg", parent, Color.white, false);
            bgImg.sprite = sp;
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;
            StretchFill(bgImg.rectTransform);

            Image dim = CreatePanel("HeroArtDim", parent, new Color(0.03f, 0.06f, 0.12f, darkOverlayAlpha), false);
            dim.raycastTarget = false;
            StretchFill(dim.rectTransform);
        }

        public static Image CreateArtThumbnail(string name, Transform parent, string artKey, float size, Color? borderColor = null)
        {
            Image frame = CreatePanel(name, parent, borderColor ?? BorderSubtle, true);
            LayoutElement le = frame.gameObject.AddComponent<LayoutElement>();
            le.minWidth = size;
            le.preferredWidth = size;
            le.minHeight = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;

            Image innerMask = CreatePanel("Mask", frame.transform, Color.white, true);
            StretchFill(innerMask.rectTransform, 3f, 3f, 3f, 3f);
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

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = CreateRect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = content;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize,
            UnityEngine.Events.UnityAction onClick,
            float preferredHeight = 84f)
        {
            Image bg = CreatePanel(name, parent, bgColor, true);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick);

            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = preferredHeight;
            le.preferredHeight = preferredHeight;

            Text lbl = CreateText("Label", bg.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFill(lbl.rectTransform, 10f, 6f, 10f, 6f);
            return btn;
        }

        public static InputField CreateInputField(string name, Transform parent, string placeholder, string initialValue, float height = 84f)
        {
            Image bg = CreatePanel(name, parent, SurfaceInset, true);
            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Text ph = CreateText("Placeholder", bg.transform, placeholder, 28, TextMuted, TextAnchor.MiddleLeft, FontStyle.Italic);
            StretchFill(ph.rectTransform, 20f, 8f, 20f, 8f);

            Text txt = CreateText("Text", bg.transform, initialValue, 30, TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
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

        public static ScrollRect CreateVerticalScrollView(string name, Transform parent, out RectTransform contentRoot, float spacing = 16f, int pad = 20)
        {
            RectTransform root = CreateRect(name, parent);
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = Color.clear;

            ScrollRect sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 32f;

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
            vlg.padding = new RectOffset(pad, pad, pad, pad + 20);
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

        public static Image CreateCard(string name, Transform parent, out VerticalLayoutGroup layout, int pad = 20, float spacing = 10f, Color? bgOverride = null)
        {
            Image card = CreatePanel(name, parent, bgOverride ?? SurfaceCard, true);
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

        public static Image CreateProgressBar(string name, Transform parent, float normalizedValue, Color fillColor, float height = 18f)
        {
            Image bg = CreatePanel(name, parent, SurfaceInset, true);
            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Image fill = CreatePanel("Fill", bg.transform, fillColor, true);
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalizedValue), 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            return fill;
        }

        public static Image CreatePillBadge(string name, Transform parent, string text, Color bgColor, Color textColor, int fontSize = 20, float minWidth = 0f, float height = 44f)
        {
            Image pill = CreatePanel(name, parent, bgColor, true);
            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            if (minWidth > 0f) { le.minWidth = minWidth; le.preferredWidth = minWidth; }
            Text lbl = CreateText("Txt", pill.transform, text, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFill(lbl.rectTransform, 12f, 2f, 12f, 2f);
            return pill;
        }

        public static Image CreateAccentTimelineCard(string name, Transform parent, Color stripeColor, string tag, string headline, string body)
        {
            Image card = CreatePanel(name, parent, SurfaceCard, true);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(0, 18, 0, 0);
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            Image stripe = CreatePanel("Stripe", card.transform, stripeColor, false);
            LayoutElement sle = stripe.gameObject.AddComponent<LayoutElement>();
            sle.minWidth = 10f;
            sle.preferredWidth = 10f;
            sle.flexibleWidth = 0f;

            RectTransform col = CreateRect("BodyCol", card.transform);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(2, 0, 14, 14);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            RectTransform topRow = CreateHorizontalRow("Top", col, 10f, false);
            Text h = CreateText("Head", topRow, headline, 23, TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            h.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text tg = CreateText("Tag", topRow, tag, 18, stripeColor, TextAnchor.MiddleRight, FontStyle.Bold);
            tg.gameObject.AddComponent<LayoutElement>().minWidth = 110f;

            if (!string.IsNullOrEmpty(body))
            {
                CreateText("Body", col, body, 20, TextSecondary, TextAnchor.MiddleLeft);
            }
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
