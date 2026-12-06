using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;

namespace PitchLegend.UI
{
    // FC 26 / FC 27 Visual Tactical Pitch Formation Board (11 Shield Tokens + Substitutes Dock)
    public static class SquadFormationPitchWidget
    {
        // Normalized 4-3-3 coordinates (x: 0..1 left-right, y: 0..1 bottom GK to top Attack)
        private static readonly Vector2[] SlotCoords433 =
        {
            new Vector2(0.50f, 0.13f), // 0: GK
            new Vector2(0.15f, 0.31f), // 1: LB
            new Vector2(0.38f, 0.27f), // 2: LCB
            new Vector2(0.62f, 0.27f), // 3: RCB
            new Vector2(0.85f, 0.31f), // 4: RB
            new Vector2(0.50f, 0.47f), // 5: CDM
            new Vector2(0.24f, 0.59f), // 6: LCM
            new Vector2(0.76f, 0.59f), // 7: RCM / CAM
            new Vector2(0.18f, 0.79f), // 8: LW
            new Vector2(0.50f, 0.85f), // 9: ST
            new Vector2(0.82f, 0.79f)  // 10: RW
        };

        public static void Build(
            Transform parent,
            List<SquadMember> squad,
            CareerSaveData save,
            ClubConfig club,
            string rivalId,
            Action<SquadMember> onPlayerTap = null)
        {
            List<SquadMember> starters = new List<SquadMember>();
            List<SquadMember> bench = new List<SquadMember>();
            for (int i = 0; i < squad.Count; i++)
            {
                if (squad[i].isStarter && starters.Count < 11) starters.Add(squad[i]);
                else bench.Add(squad[i]);
            }
            while (starters.Count < 11 && bench.Count > 0)
            {
                starters.Add(bench[0]);
                bench.RemoveAt(0);
            }

            // Sort starters GK -> DEF -> MID -> FWD to align cleanly with 4-3-3 coordinates
            starters.Sort((a, b) => PosOrder(a.position).CompareTo(PosOrder(b.position)));

            // 1. Formation Header Strip cleanly ABOVE pitch (ZERO overlap with ST shield!)
            RectTransform formBar = UIStyle.CreateHorizontalRow("FormHeaderBar", parent, 8f, false);
            Image formTag = UIStyle.CreatePillBadge("FormBadge", formBar, "4-3-3 TACTICAL XI  •  TAP ANY PLAYER", UIStyle.SurfaceCard, UIStyle.AccentEmerald, 14, 0f, 36f, useMono: true);
            LayoutElement ftle = UIStyle.EnsureLayoutElement(formTag);
            ftle.flexibleWidth = 1f;

            // 2. Tactical Formation Pitch Container
            RectTransform pitchWrap = UIStyle.CreateRect("TacticalPitch433", parent);
            LayoutElement ple = pitchWrap.gameObject.AddComponent<LayoutElement>();
            ple.minHeight = 670f;
            ple.preferredHeight = 670f;

            Image pitchImg = UIStyle.CreatePanel("PitchBoard", pitchWrap, Color.white, false);
            Sprite boardSp = UIStyle.LoadUISprite("pitch_board_vertical");
            if (boardSp != null)
            {
                pitchImg.sprite = boardSp;
                pitchImg.color = Color.white;
            }
            else
            {
                pitchImg.color = new Color(0.05f, 0.16f, 0.14f, 0.96f);
            }
            UIStyle.StretchFill(pitchImg.rectTransform);

            Sprite stdShield = UIStyle.LoadUISprite("pitch_shield_token");
            Sprite goldShield = UIStyle.LoadUISprite("pitch_shield_gold");

            for (int i = 0; i < starters.Count && i < 11; i++)
            {
                SquadMember m = starters[i];
                Vector2 coord = SlotCoords433[i];
                BuildShieldToken(pitchWrap, m, coord, stdShield, goldShield, save, club, m.id == rivalId, onPlayerTap);
            }

            // 2. FC 26/27 Substitutes Bench Dock (2-row horizontal card grid)
            if (bench.Count > 0)
            {
                UIStyle.CreateCard("BenchDock", parent, out _, 16, 10f);
                Transform bd = parent.Find("BenchDock");
                UIStyle.CreateEyebrow(bd, $"SUBSTITUTES & RESERVES ({bench.Count})", UIStyle.TextMuted);

                int perRow = 4;
                for (int r = 0; r < bench.Count; r += perRow)
                {
                    RectTransform bRow = UIStyle.CreateHorizontalRow($"BRow_{r}", bd, 8f);
                    for (int c = 0; c < perRow && (r + c) < bench.Count; c++)
                    {
                        SquadMember sub = bench[r + c];
                        BuildBenchMiniCard(bRow, sub, sub.id == rivalId, onPlayerTap);
                    }
                }
            }
        }

        private static void BuildShieldToken(
            RectTransform pitch,
            SquadMember m,
            Vector2 normPos,
            Sprite stdShield,
            Sprite goldShield,
            CareerSaveData save,
            ClubConfig club,
            bool isRival,
            Action<SquadMember> onTap)
        {
            RectTransform token = UIStyle.CreateRect($"Tok_{m.id}", pitch);
            token.anchorMin = normPos;
            token.anchorMax = normPos;
            token.pivot = new Vector2(0.5f, 0.5f);
            token.sizeDelta = new Vector2(126f, 136f);

            Image shield = token.gameObject.AddComponent<Image>();
            Sprite useSp = m.isUser ? goldShield : stdShield;
            if (useSp != null) { shield.sprite = useSp; shield.color = Color.white; }
            else { shield.sprite = UIStyle.FlatRoundedSprite; shield.type = Image.Type.Sliced; shield.color = m.isUser ? UIStyle.PrestigeSurface : UIStyle.SurfaceElevated; }

            Button btn = token.gameObject.AddComponent<Button>();
            btn.targetGraphic = shield;
            token.gameObject.AddComponent<ButtonPunch>();
            SquadMember captured = m;
            btn.onClick.AddListener(() => onTap?.Invoke(captured));

            // Top row: POS left + Dynamic OVR & Delta Arrow right
            string arrow = m.formDelta > 0 ? "▲" : (m.formDelta < 0 ? "▼" : "");
            Color ovrCol = m.formDelta > 0 ? UIStyle.AccentEmerald : (m.formDelta < 0 ? UIStyle.DangerText : (m.isUser ? UIStyle.AccentGold : Color.white));

            Text posTxt = UIStyle.CreateText("Pos", token, m.position.ToString(), 14, PosColor(m.position), TextAnchor.UpperLeft, FontStyle.Bold, useMono: true);
            posTxt.rectTransform.anchorMin = new Vector2(0.12f, 0.68f);
            posTxt.rectTransform.anchorMax = new Vector2(0.48f, 0.90f);
            posTxt.rectTransform.offsetMin = Vector2.zero;
            posTxt.rectTransform.offsetMax = Vector2.zero;

            Text ovrTxt = UIStyle.CreateText("Ovr", token, $"{m.DynamicOverall}{arrow}", 20, ovrCol, TextAnchor.UpperRight, FontStyle.Bold, useMono: true, dropShadow: true);
            ovrTxt.rectTransform.anchorMin = new Vector2(0.42f, 0.66f);
            ovrTxt.rectTransform.anchorMax = new Vector2(0.88f, 0.92f);
            ovrTxt.rectTransform.offsetMin = Vector2.zero;
            ovrTxt.rectTransform.offsetMax = Vector2.zero;

            // Center: Portrait for User (crisp masked rounded frame without Sliced warning), Jersey Number Circle for NPCs
            if (m.isUser && save != null)
            {
                Sprite pSp = UIStyle.ResolvePlayerPortrait(save, club);
                Image avMask = UIStyle.CreatePanel("AvMask", token, Color.white, true);
                avMask.sprite = UIStyle.FlatRoundedSprite;
                avMask.raycastTarget = false;
                avMask.rectTransform.anchorMin = new Vector2(0.27f, 0.28f);
                avMask.rectTransform.anchorMax = new Vector2(0.73f, 0.68f);
                avMask.rectTransform.offsetMin = Vector2.zero;
                avMask.rectTransform.offsetMax = Vector2.zero;
                Mask msk = avMask.gameObject.AddComponent<Mask>();
                msk.showMaskGraphic = false;

                Image av = UIStyle.CreatePanel("Av", avMask.transform, Color.white, false);
                if (pSp != null) av.sprite = pSp;
                av.preserveAspect = false;
                av.raycastTarget = false;
                UIStyle.StretchFill(av.rectTransform);
            }
            else
            {
                Color kitCol = club != null ? UIStyle.Hex(club.primaryColor) : UIStyle.SurfaceCard;
                float lum = kitCol.r * 0.299f + kitCol.g * 0.587f + kitCol.b * 0.114f;
                Color circleBg = lum > 0.52f ? Color.Lerp(kitCol, UIStyle.BgCanvas, 0.28f) : new Color(kitCol.r * 0.65f, kitCol.g * 0.65f, kitCol.b * 0.65f, 0.94f);
                Color numCol = lum > 0.52f ? UIStyle.Hex("#070B14") : Color.white;
                Image badge = UIStyle.CreatePanel("NumCircle", token, circleBg, false);
                badge.sprite = UIStyle.CircleSprite;
                badge.raycastTarget = false;
                badge.rectTransform.anchorMin = new Vector2(0.32f, 0.31f);
                badge.rectTransform.anchorMax = new Vector2(0.68f, 0.65f);
                badge.rectTransform.offsetMin = Vector2.zero;
                badge.rectTransform.offsetMax = Vector2.zero;

                Text num = UIStyle.CreateText("N", badge.transform, $"#{m.shirtNumber}", 16, numCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: lum <= 0.52f);
                UIStyle.StretchFill(num.rectTransform);
            }

            // Slim Form/Sharpness Bar
            Image bar = UIStyle.CreatePanel("SharpBar", token, m.isUser ? UIStyle.AccentEmerald : (isRival ? UIStyle.AccentGold : UIStyle.AccentSky), false);
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0.20f, 0.23f);
            bar.rectTransform.anchorMax = new Vector2(0.80f, 0.255f);
            bar.rectTransform.offsetMin = Vector2.zero;
            bar.rectTransform.offsetMax = Vector2.zero;

            // Bottom Surname Label
            string shortName = ShortSurname(m.name);
            if (m.isUser) shortName = "★ " + shortName;
            Text nm = UIStyle.CreateText("Name", token, shortName.ToUpperInvariant(), 14, m.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true);
            nm.rectTransform.anchorMin = new Vector2(0.06f, 0.05f);
            nm.rectTransform.anchorMax = new Vector2(0.94f, 0.23f);
            nm.rectTransform.offsetMin = Vector2.zero;
            nm.rectTransform.offsetMax = Vector2.zero;
        }

        private static void BuildBenchMiniCard(Transform row, SquadMember m, bool isRival, Action<SquadMember> onTap)
        {
            Color bg = m.isUser ? UIStyle.PrestigeSurface : (isRival ? new Color(0.08f, 0.24f, 0.28f, 0.92f) : UIStyle.SurfaceElevated);
            Image card = UIStyle.CreatePanel($"Sub_{m.id}", row, bg, true);
            LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 0f;
            le.preferredWidth = 0f;
            le.flexibleWidth = 1f;
            le.minHeight = 88f;
            le.preferredHeight = 88f;

            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            card.gameObject.AddComponent<ButtonPunch>();
            SquadMember captured = m;
            btn.onClick.AddListener(() => onTap?.Invoke(captured));

            VerticalLayoutGroup v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(8, 8, 8, 8);
            v.spacing = 3f;
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;

            string arrow = m.formDelta > 0 ? "▲" : (m.formDelta < 0 ? "▼" : "");
            Color ovrCol = m.formDelta > 0 ? UIStyle.AccentEmerald : (m.formDelta < 0 ? UIStyle.DangerText : UIStyle.AccentGold);
            UIStyle.CreateText("Top", card.transform, $"{m.position}  •  {m.DynamicOverall}{arrow}", 15, ovrCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            UIStyle.CreateText("Nm", card.transform, (m.isUser ? "★ " : "") + ShortSurname(m.name), 15, m.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            string st = m.position == PlayerPosition.GK ? $"{m.seasonCleanSheets} CS" : $"{m.seasonGoals}G {m.seasonAssists}A";
            UIStyle.CreateText("St", card.transform, st, 13, UIStyle.TextSecondary, TextAnchor.MiddleCenter, useMono: true);
        }

        private static string ShortSurname(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "PLAYER";
            string[] parts = fullName.Trim().Split(' ');
            string last = parts[parts.Length - 1];
            return last.Length > 10 ? last.Substring(0, 10) : last;
        }

        private static int PosOrder(PlayerPosition p)
        {
            switch (p)
            {
                case PlayerPosition.GK: return 0;
                case PlayerPosition.LB: return 1;
                case PlayerPosition.CB: return 2;
                case PlayerPosition.RB: return 3;
                case PlayerPosition.CDM: return 4;
                case PlayerPosition.CM: return 5;
                case PlayerPosition.CAM: return 6;
                case PlayerPosition.LW: return 7;
                case PlayerPosition.ST: return 8;
                case PlayerPosition.RW: return 9;
                default: return 10;
            }
        }

        private static Color PosColor(PlayerPosition p)
        {
            if (p == PlayerPosition.GK) return UIStyle.AccentGold;
            if (p == PlayerPosition.CB || p == PlayerPosition.LB || p == PlayerPosition.RB) return UIStyle.AccentSky;
            if (p == PlayerPosition.CDM || p == PlayerPosition.CM || p == PlayerPosition.CAM) return UIStyle.AccentEmerald;
            return new Color(0.98f, 0.48f, 0.48f, 1f);
        }
    }
}
