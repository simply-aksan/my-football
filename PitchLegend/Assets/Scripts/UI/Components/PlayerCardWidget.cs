using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;

namespace PitchLegend.UI
{
    public static class PlayerCardWidget
    {
        public static RectTransform Build(
            Transform parent,
            string playerName,
            string nationality,
            PlayerPosition position,
            int overall,
            PlayerStats stats,
            ClubConfig club = null,
            int clubTier = 3,
            bool isManager = false,
            float height = 410f,
            string avatarArtKey = null,
            CharacterAppearance customAppearance = null,
            PortraitOutfitMode? forcedOutfit = null,
            bool showCaptainArmband = false,
            bool showAging = false)
        {
            RectTransform holder = UIStyle.CreateRect("PlayerCardHolder", parent);
            LayoutElement hle = holder.gameObject.AddComponent<LayoutElement>();
            hle.minHeight = height;
            hle.preferredHeight = height;

            float cardWidth = height * 0.78f;
            Image cardBg = UIStyle.CreatePanel("CardFrame", holder, Color.white, false);
            cardBg.sprite = ProceduralVectorAssets.GetPlayerCardFrame(overall);
            cardBg.preserveAspect = false;
            cardBg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            cardBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            cardBg.rectTransform.sizeDelta = new Vector2(cardWidth, height);

            // Top Half: Left OVR + Pos + Flag + Crest, Right Portrait
            RectTransform topArea = UIStyle.CreateRect("TopArea", cardBg.transform);
            topArea.anchorMin = new Vector2(0.08f, 0.44f);
            topArea.anchorMax = new Vector2(0.92f, 0.90f);
            topArea.offsetMin = Vector2.zero;
            topArea.offsetMax = Vector2.zero;

            HorizontalLayoutGroup topH = topArea.gameObject.AddComponent<HorizontalLayoutGroup>();
            topH.spacing = 10f;
            topH.childAlignment = TextAnchor.MiddleCenter;
            topH.childControlWidth = true;
            topH.childControlHeight = true;
            topH.childForceExpandWidth = false;
            topH.childForceExpandHeight = false;

            // Left identity column
            RectTransform leftCol = UIStyle.CreateRect("LeftCol", topArea);
            LayoutElement lcLe = leftCol.gameObject.AddComponent<LayoutElement>();
            lcLe.minWidth = cardWidth * 0.30f;
            lcLe.preferredWidth = cardWidth * 0.30f;
            lcLe.flexibleHeight = 0f;
            VerticalLayoutGroup lv = leftCol.gameObject.AddComponent<VerticalLayoutGroup>();
            lv.spacing = 4f;
            lv.childAlignment = TextAnchor.MiddleCenter;
            lv.childControlWidth = true;
            lv.childControlHeight = true;
            lv.childForceExpandWidth = false;
            lv.childForceExpandHeight = false;

            UIStyle.CreateText("OVR", leftCol, overall.ToString(), 46, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
            UIStyle.CreateText("POS", leftCol, isManager ? "MGR" : position.ToString(), 21, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true);
            UIStyle.CreateFlagIcon("Flag", leftCol, nationality, 44f, 29f);

            if (club != null)
            {
                UIStyle.CreateClubCrest("ClubCrest", leftCol, club, 48f, clubTier);
            }

            // Right portrait (supports live 512x512 layered CharacterAppearance with Dynamic Outfit, Captain Armband & Aging!)
            if (customAppearance != null && customAppearance.isCustom)
            {
                PortraitOutfitMode mode = forcedOutfit ?? (isManager ? PortraitOutfitMode.ManagerSuit : PortraitOutfitMode.AutoClub);
                Sprite dynSp = CharacterPortraitRenderer.GetPortrait(customAppearance, club, nationality, mode, showCaptainArmband, showAging);
                UIStyle.CreateSpriteThumbnail("Portrait", topArea, dynSp, cardWidth * 0.48f, new Color(1f, 1f, 1f, 0.35f));
            }
            else
            {
                string portKey = !string.IsNullOrEmpty(avatarArtKey) ? avatarArtKey : (isManager ? "avatar_manager" : "avatar_player");
                UIStyle.CreateArtThumbnail("Portrait", topArea, portKey, cardWidth * 0.48f, new Color(1f, 1f, 1f, 0.35f));
            }

            // Name Banner
            Image nameBand = UIStyle.CreatePanel("NameBand", cardBg.transform, new Color(0.04f, 0.07f, 0.14f, 0.72f), true);
            nameBand.sprite = UIStyle.FlatRoundedSprite;
            nameBand.rectTransform.anchorMin = new Vector2(0.08f, 0.32f);
            nameBand.rectTransform.anchorMax = new Vector2(0.92f, 0.43f);
            nameBand.rectTransform.offsetMin = Vector2.zero;
            nameBand.rectTransform.offsetMax = Vector2.zero;

            Text nameTxt = UIStyle.CreateText("Name", nameBand.transform, (playerName ?? "PLAYER").ToUpperInvariant(), 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true);
            nameTxt.resizeTextForBestFit = true;
            nameTxt.resizeTextMinSize = 14;
            nameTxt.resizeTextMaxSize = 24;
            nameTxt.verticalOverflow = VerticalWrapMode.Truncate;
            UIStyle.StretchFill(nameTxt.rectTransform, 10f, 2f, 10f, 2f);

            // Bottom 2x3 Stats Grid
            RectTransform statGrid = UIStyle.CreateRect("StatGrid", cardBg.transform);
            statGrid.anchorMin = new Vector2(0.11f, 0.08f);
            statGrid.anchorMax = new Vector2(0.89f, 0.31f);
            statGrid.offsetMin = Vector2.zero;
            statGrid.offsetMax = Vector2.zero;

            VerticalLayoutGroup sgv = statGrid.gameObject.AddComponent<VerticalLayoutGroup>();
            sgv.spacing = 2f;
            sgv.childControlWidth = true;
            sgv.childControlHeight = true;
            sgv.childForceExpandWidth = true;

            if (stats != null)
            {
                AddStatPairRow(statGrid, "PAC", stats.pace.level, "DRI", stats.dribbling.level);
                AddStatPairRow(statGrid, "SHO", stats.shooting.level, "DEF", stats.defending.level);
                AddStatPairRow(statGrid, "PAS", stats.passing.level, "PHY", stats.physical.level);
            }

            return holder;
        }

        private static void AddStatPairRow(Transform parent, string k1, int v1, string k2, int v2)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"SR_{k1}_{k2}", parent, 10f);
            UIStyle.CreateText("L", row, $"{v1}  {k1}", 20, v1 >= 80 ? UIStyle.AccentGold : Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
            UIStyle.CreateText("R", row, $"{v2}  {k2}", 20, v2 >= 80 ? UIStyle.AccentGold : Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
        }
    }
}
