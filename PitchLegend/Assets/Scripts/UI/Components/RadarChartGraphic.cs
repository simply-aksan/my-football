using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;

namespace PitchLegend.UI
{
    public class RadarChartGraphic : MaskableGraphic
    {
        public float[] NormalizedValues = { 0.6f, 0.6f, 0.6f, 0.6f, 0.6f, 0.6f };
        public Color FillColor = new Color(0.714f, 1.0f, 0.102f, 0.28f);
        public Color OutlineColor = new Color(0.714f, 1.0f, 0.102f, 1f);
        public Color GridColor = new Color(0.32f, 0.46f, 0.39f, 0.42f);
        public Color BgHexColor = new Color(0.055f, 0.086f, 0.072f, 0.92f);

        public void SetStats(PlayerStats stats)
        {
            if (stats == null) return;
            NormalizedValues = new[]
            {
                Mathf.Clamp01(stats.shooting.level / 99f),
                Mathf.Clamp01(stats.passing.level / 99f),
                Mathf.Clamp01(stats.dribbling.level / 99f),
                Mathf.Clamp01(stats.pace.level / 99f),
                Mathf.Clamp01(stats.physical.level / 99f),
                Mathf.Clamp01(stats.defending.level / 99f)
            };
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Vector2 center = r.center;
            float radius = Mathf.Min(r.width, r.height) * 0.44f;
            if (radius < 4f) return;

            // 1. Background solid hexagon
            AddPolygonFill(vh, center, radius, new[] { 1f, 1f, 1f, 1f, 1f, 1f }, BgHexColor);

            // 2. Concentric guide rings (33%, 66%, 100%)
            float[] rings = { 0.33f, 0.66f, 1.0f };
            for (int i = 0; i < rings.Length; i++)
            {
                AddHexOutline(vh, center, radius * rings[i], 2.2f, GridColor);
            }

            // 3. Radial spokes
            for (int i = 0; i < 6; i++)
            {
                Vector2 tip = center + AxisDir(i) * radius;
                AddLine(vh, center, tip, 1.8f, GridColor);
            }

            // 4. Stat filled polygon + bright border + vertex nodes
            float[] vals = NormalizedValues != null && NormalizedValues.Length == 6
                ? NormalizedValues
                : new[] { 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f };

            AddPolygonFill(vh, center, radius, vals, FillColor);

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                Vector2 a = center + AxisDir(i) * (radius * Mathf.Clamp(vals[i], 0.08f, 1f));
                Vector2 b = center + AxisDir(next) * (radius * Mathf.Clamp(vals[next], 0.08f, 1f));
                AddLine(vh, a, b, 3.6f, OutlineColor);
                AddDot(vh, a, 5.2f, UIStyle.AccentGold);
            }
        }

        public static Vector2 AxisDir(int idx)
        {
            float deg = 90f - idx * 60f;
            float rad = deg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private void AddPolygonFill(VertexHelper vh, Vector2 center, float radius, float[] scales, Color col)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, col, Vector2.zero);
            for (int i = 0; i < 6; i++)
            {
                Vector2 p = center + AxisDir(i) * (radius * Mathf.Clamp(scales[i], 0.08f, 1f));
                vh.AddVert(p, col, Vector2.zero);
            }
            for (int i = 0; i < 6; i++)
            {
                int a = start + 1 + i;
                int b = start + 1 + ((i + 1) % 6);
                vh.AddTriangle(start, a, b);
            }
        }

        private void AddHexOutline(VertexHelper vh, Vector2 center, float radius, float thickness, Color col)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 a = center + AxisDir(i) * radius;
                Vector2 b = center + AxisDir((i + 1) % 6) * radius;
                AddLine(vh, a, b, thickness, col);
            }
        }

        private void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color col)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
            int idx = vh.currentVertCount;
            vh.AddVert(a - perp, col, Vector2.zero);
            vh.AddVert(a + perp, col, Vector2.zero);
            vh.AddVert(b + perp, col, Vector2.zero);
            vh.AddVert(b - perp, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private void AddDot(VertexHelper vh, Vector2 c, float r, Color col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(c + new Vector2(-r, -r), col, Vector2.zero);
            vh.AddVert(c + new Vector2(-r, r), col, Vector2.zero);
            vh.AddVert(c + new Vector2(r, r), col, Vector2.zero);
            vh.AddVert(c + new Vector2(r, -r), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        public static RectTransform BuildWidget(Transform parent, PlayerStats stats, float height = 310f)
        {
            Image wrap = UIStyle.CreatePanel("RadarWrap", parent, UIStyle.SurfaceCard, true);
            Sprite sp = UIStyle.LoadUISprite("game_panel_obsidian");
            if (sp != null) { wrap.sprite = sp; wrap.type = Image.Type.Sliced; wrap.color = Color.white; }
            LayoutElement le = wrap.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Text hdr = UIStyle.CreateText("RadarHdr", wrap.transform, "ATTRIBUTE HEXAGON", 13, UIStyle.AccentCyanFocus, TextAnchor.UpperLeft, FontStyle.Bold, useMono: true);
            hdr.rectTransform.anchorMin = new Vector2(0f, 1f);
            hdr.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            hdr.rectTransform.pivot = new Vector2(0f, 1f);
            hdr.rectTransform.anchoredPosition = new Vector2(22f, -14f);
            hdr.rectTransform.sizeDelta = new Vector2(0f, 22f);

            RectTransform chartRt = UIStyle.CreateRect("RadarGraphic", wrap.transform);
            chartRt.anchorMin = new Vector2(0.5f, 0.5f);
            chartRt.anchorMax = new Vector2(0.5f, 0.5f);
            chartRt.anchoredPosition = new Vector2(0f, -4f);
            chartRt.sizeDelta = new Vector2(height * 0.80f, height * 0.80f);
            RadarChartGraphic chart = chartRt.gameObject.AddComponent<RadarChartGraphic>();
            chart.raycastTarget = false;
            chart.SetStats(stats);

            string[] labels = { "SHO", "PAS", "DRI", "PAC", "PHY", "DEF" };
            int[] values = stats != null
                ? new[] { stats.shooting.level, stats.passing.level, stats.dribbling.level, stats.pace.level, stats.physical.level, stats.defending.level }
                : new[] { 50, 50, 50, 50, 50, 50 };

            float lblDist = height * 0.40f;
            for (int i = 0; i < 6; i++)
            {
                Vector2 dir = AxisDir(i);
                Vector2 pos = new Vector2(dir.x * (lblDist * 1.32f), dir.y * lblDist - 4f);
                Text t = UIStyle.CreateText($"RL_{i}", wrap.transform, $"{labels[i]} {values[i]}", 19,
                    values[i] >= 80 ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
                t.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.rectTransform.anchoredPosition = pos;
                t.rectTransform.sizeDelta = new Vector2(130f, 34f);
            }
            return wrap.rectTransform;
        }
    }
}
