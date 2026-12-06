using System;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI.Views
{
    // Ultra-Clean Slim Editorial Broadcast Header (~144px height)
    public class TopHudView : MonoBehaviour
    {
        private Image _avatarFrame;
        private Image _avatarArt;
        private Text _ovrText;
        private Image _ovrPill;

        private Image _clubCrestImg;
        private Text _clubNameText;
        private Text _metaLineText;
        private SmoothProgressBar _trustBar;
        private Image _trustBarFill;

        private Text _cashText;
        private Image _settingsIcon;

        public static TopHudView Build(Transform parent, Action onAvatarClick, Action onSettingsClick)
        {
            Image hudBg = UIStyle.CreatePanel("TopStatus", parent, UIStyle.SurfaceBar, false);
            hudBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            hudBg.rectTransform.anchoredPosition = Vector2.zero;
            hudBg.rectTransform.sizeDelta = new Vector2(0f, 144f);

            TopHudView view = hudBg.gameObject.AddComponent<TopHudView>();
            view.Construct(hudBg.transform, onAvatarClick, onSettingsClick);
            return view;
        }

        private void Construct(Transform root, Action onAvatarClick, Action onSettingsClick)
        {
            // Crisp 1px bottom hairline
            Image line = UIStyle.CreatePanel("HudLine", root, UIStyle.BorderSubtle, false);
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0f, 2f);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            HorizontalLayoutGroup hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 18, 16, 16);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // 1. LEFT: Tappable Avatar + Compact Gold OVR Pill
            RectTransform avWrap = UIStyle.CreateRect("AvatarWrap", root);
            LayoutElement avLe = avWrap.gameObject.AddComponent<LayoutElement>();
            avLe.minWidth = 96f;
            avLe.preferredWidth = 96f;
            avLe.minHeight = 104f;
            avLe.preferredHeight = 104f;

            _avatarFrame = UIStyle.CreateArtThumbnail("AvatarBtn", avWrap, "avatar_player", 86f, UIStyle.BorderHairline);
            _avatarFrame.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            _avatarFrame.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _avatarFrame.rectTransform.pivot = new Vector2(0.5f, 1f);
            _avatarFrame.rectTransform.anchoredPosition = Vector2.zero;
            _avatarArt = _avatarFrame.transform.Find("Mask/Art").GetComponent<Image>();

            Button avBtn = avWrap.gameObject.AddComponent<Button>();
            avBtn.targetGraphic = _avatarFrame;
            avWrap.gameObject.AddComponent<ButtonPunch>();
            avBtn.onClick.AddListener(() => onAvatarClick?.Invoke());

            _ovrPill = UIStyle.CreatePillBadge("OvrTag", avWrap, "64", UIStyle.PrestigeSurface, UIStyle.AccentGold, 16, 72f, 28f, useMono: true);
            _ovrPill.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            _ovrPill.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _ovrPill.rectTransform.pivot = new Vector2(0.5f, 0f);
            _ovrPill.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            _ovrText = _ovrPill.transform.Find("Txt").GetComponent<Text>();

            // 2. CENTER: Club Crest + Identity & Season/Week Meta
            RectTransform centerRow = UIStyle.CreateHorizontalRow("CenterInfo", root, 12f, false);
            centerRow.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _clubCrestImg = UIStyle.CreateClubCrest("ClubCrest", centerRow, null, 50f);

            RectTransform txtCol = UIStyle.CreateRect("TxtCol", centerRow);
            txtCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup tv = txtCol.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 4f;
            tv.childControlWidth = true;
            tv.childControlHeight = true;

            _clubNameText = UIStyle.CreateText("ClubName", txtCol, "Club Name", 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            _metaLineText = UIStyle.CreateText("MetaLine", txtCol, "S1 • WK 1/18 • DIV 3 #1", 15, UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Normal, useMono: true);
            _trustBar = UIStyle.CreateSmoothProgressBar("TrustBar", txtCol, 0.5f, UIStyle.AccentEmerald, 6f);
            _trustBarFill = _trustBar.transform.Find("Fill").GetComponent<Image>();

            // 3. RIGHT: Gold Cash Pill + Minimal Settings/Mods Icon Button
            Image cashPill = UIStyle.CreatePillBadge("CashPill", root, "$5K", UIStyle.SurfaceInset, UIStyle.AccentGold, 19, 170f, 52f, iconKey: "coin", useMono: true);
            _cashText = cashPill.transform.Find("Txt").GetComponent<Text>();

            RectTransform setBtnRt = UIStyle.CreateRect("SettingsBtn", root);
            LayoutElement sLe = setBtnRt.gameObject.AddComponent<LayoutElement>();
            sLe.minWidth = 64f;
            sLe.preferredWidth = 64f;
            sLe.minHeight = 64f;
            sLe.preferredHeight = 64f;

            Image setBg = setBtnRt.gameObject.AddComponent<Image>();
            setBg.color = new Color(1f, 1f, 1f, 0.03f);
            setBg.sprite = UIStyle.FlatRoundedSprite;
            setBg.type = Image.Type.Sliced;

            Button setBtn = setBtnRt.gameObject.AddComponent<Button>();
            setBtn.targetGraphic = setBg;
            setBtnRt.gameObject.AddComponent<ButtonPunch>();
            setBtn.onClick.AddListener(() => onSettingsClick?.Invoke());

            _settingsIcon = UIStyle.CreateIcon("Ic", setBtnRt, "settings", UIStyle.TextSecondary, 34f);
            _settingsIcon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _settingsIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _settingsIcon.rectTransform.sizeDelta = new Vector2(34f, 34f);
        }

        public void Refresh(CareerEngine engine, ModConfig mod, bool isModScreenOpen)
        {
            if (engine == null || engine.Save == null) return;
            CareerSaveData s = engine.Save;
            bool isMgr = s.manager.isActive;
            ClubConfig club = engine.GetUserClub();
            int tier = engine.GetUserDivisionTier();
            int rank = engine.GetUserClubStandingRank();

            Sprite avSp = UIStyle.ResolvePlayerPortrait(s, club);
            if (avSp != null) _avatarArt.sprite = avSp;
            _avatarFrame.color = isMgr ? UIStyle.AccentPurple : UIStyle.AccentCyanFocus;

            if (_trustBar != null && _trustBarFill != null)
            {
                float trustNorm = Mathf.Clamp01((isMgr ? s.manager.boardConfidence : s.coachTrust) / 100f);
                _trustBar.SetTarget(trustNorm);
                _trustBarFill.color = trustNorm >= 0.58f ? UIStyle.AccentEmerald : (trustNorm >= 0.35f ? UIStyle.AccentGold : UIStyle.AccentDanger);
            }

            int ovrVal = isMgr ? s.GetClubRating(s.manager.clubId) : s.GetOverall();
            _ovrText.text = isMgr ? $"T{ovrVal}" : $"OVR {ovrVal}";
            _ovrText.color = isMgr ? UIStyle.TextPrimary : UIStyle.AccentGold;
            _ovrPill.color = isMgr ? UIStyle.AccentPurple : UIStyle.PrestigeSurface;

            _clubCrestImg.sprite = ProceduralVectorAssets.GetClubCrest(club, tier);
            _clubNameText.text = club?.name ?? "Club";

            string wkStr = s.currentWeek <= 18 ? $"S{s.seasonNumber} • WK {s.currentWeek}/18 • D{tier} #{rank}"
                : (s.currentWeek <= 20 ? $"S{s.seasonNumber} • CONTINENTAL CUP" : $"S{s.seasonNumber} • WORLD CUP");
            _metaLineText.text = wkStr;
            _metaLineText.color = s.currentWeek >= 21 ? UIStyle.AccentGold : UIStyle.TextSecondary;

            long moneyShown = isMgr ? s.manager.clubBudget : s.money;
            _cashText.text = $"${FormatCompact(moneyShown)}";
            _settingsIcon.color = isModScreenOpen ? UIStyle.AccentEmerald : UIStyle.TextSecondary;
        }

        private static string FormatCompact(long n)
        {
            if (n >= 1000000) return $"{n / 1000000f:0.0}M";
            if (n >= 10000) return $"{n / 1000f:0.0}K";
            return n.ToString("N0");
        }
    }
}
