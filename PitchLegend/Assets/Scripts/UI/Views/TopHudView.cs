using System;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI.Views
{
    // Floating Stadium Broadcast Glass Top HUD (v6.0 Multi-League & Loan Ready)
    public class TopHudView : MonoBehaviour
    {
        private Image _clubEnergyStrip;
        private Image _avatarFrame;
        private Image _avatarArt;
        private Text _ovrNumText;
        private Text _ovrSubText;

        private Image _clubCrestImg;
        private Text _clubNameText;
        private Text _metaLineText;
        private SmoothProgressBar _trustBar;
        private Image _trustBarFill;

        private Text _cashText;
        private Image _settingsIcon;

        public static TopHudView Build(Transform parent, Action onAvatarClick, Action onSettingsClick)
        {
            Image hudBg = UIStyle.CreatePanel("TopStatus", parent, Color.white, true);
            Sprite plate = UIStyle.LoadUISprite("game_hud_bar");
            if (plate != null)
            {
                hudBg.sprite = plate;
                hudBg.type = Image.Type.Sliced;
                hudBg.color = Color.white;
            }
            else hudBg.color = UIStyle.SurfaceBar;

            hudBg.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            hudBg.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            hudBg.rectTransform.sizeDelta = new Vector2(-18f, 146f);

            TopHudView view = hudBg.gameObject.AddComponent<TopHudView>();
            view.Construct(hudBg.transform, onAvatarClick, onSettingsClick);
            return view;
        }

        private void Construct(Transform root, Action onAvatarClick, Action onSettingsClick)
        {
            _clubEnergyStrip = UIStyle.CreatePanel("ClubRim", root, UIStyle.AccentCyanFocus, true);
            Sprite rb = UIStyle.LoadUISprite("game_rarity_bar");
            if (rb != null) { _clubEnergyStrip.sprite = rb; _clubEnergyStrip.type = Image.Type.Sliced; }
            _clubEnergyStrip.raycastTarget = false;
            _clubEnergyStrip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _clubEnergyStrip.rectTransform.anchorMin = new Vector2(0.05f, 1f);
            _clubEnergyStrip.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            _clubEnergyStrip.rectTransform.pivot = new Vector2(0.5f, 1f);
            _clubEnergyStrip.rectTransform.anchoredPosition = new Vector2(0f, -5f);
            _clubEnergyStrip.rectTransform.sizeDelta = new Vector2(0f, 4f);

            HorizontalLayoutGroup hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 16, 18);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            RectTransform avWrap = UIStyle.CreateRect("AvatarWrap", root);
            LayoutElement avLe = avWrap.gameObject.AddComponent<LayoutElement>();
            avLe.minWidth = 104f;
            avLe.preferredWidth = 104f;
            avLe.minHeight = 104f;
            avLe.preferredHeight = 104f;

            _avatarFrame = UIStyle.CreateArtThumbnail("AvatarBtn", avWrap, "avatar_player", 86f, UIStyle.AccentCyanFocus);
            _avatarFrame.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _avatarFrame.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _avatarFrame.rectTransform.pivot = new Vector2(0f, 0.5f);
            _avatarFrame.rectTransform.anchoredPosition = Vector2.zero;
            _avatarArt = _avatarFrame.transform.Find("Mask/Art").GetComponent<Image>();

            Image ovrSh = UIStyle.CreateOvrShield("HudOvrShield", avWrap, 64, "OVR", 54f, 62f);
            ovrSh.rectTransform.anchorMin = new Vector2(1f, 0f);
            ovrSh.rectTransform.anchorMax = new Vector2(1f, 0f);
            ovrSh.rectTransform.pivot = new Vector2(1f, 0f);
            ovrSh.rectTransform.anchoredPosition = new Vector2(4f, -4f);
            _ovrNumText = ovrSh.transform.Find("OvrNum").GetComponent<Text>();
            _ovrSubText = ovrSh.transform.Find("OvrSub").GetComponent<Text>();

            Button avBtn = avWrap.gameObject.AddComponent<Button>();
            avBtn.targetGraphic = _avatarFrame;
            avWrap.gameObject.AddComponent<ButtonPunch>();
            avBtn.onClick.AddListener(() => onAvatarClick?.Invoke());

            RectTransform centerRow = UIStyle.CreateHorizontalRow("CenterInfo", root, 10f, false);
            centerRow.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _clubCrestImg = UIStyle.CreateClubCrest("ClubCrest", centerRow, null, 56f);

            RectTransform txtCol = UIStyle.CreateRect("TxtCol", centerRow);
            txtCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup tv = txtCol.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 4f;
            tv.childControlWidth = true;
            tv.childControlHeight = true;

            _clubNameText = UIStyle.CreateText("ClubName", txtCol, "CLUB NAME", 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true, outline: true);
            _metaLineText = UIStyle.CreateText("MetaLine", txtCol, "S1 • WK 1/38 • LIGA 1 #1", 15, UIStyle.AccentCyanFocus, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true, dropShadow: true);
            _trustBar = UIStyle.CreateSmoothProgressBar("TrustBar", txtCol, 0.5f, UIStyle.AccentEmerald, 10f);
            _trustBarFill = _trustBar.transform.Find("Fill").GetComponent<Image>();

            Image cashPill = UIStyle.CreatePillBadge("CashPill", root, "$5K", UIStyle.SurfaceInset, UIStyle.AccentGold, 20, 166f, 54f, iconKey: "coin", useMono: true);
            _cashText = cashPill.transform.Find("Txt").GetComponent<Text>();
            Outline cashOl = _cashText.gameObject.AddComponent<Outline>();
            cashOl.effectColor = new Color(0.04f, 0.02f, 0f, 0.85f);
            cashOl.effectDistance = new Vector2(1.2f, -1.2f);

            Image setBg = UIStyle.CreatePanel("SettingsBtn", root, Color.white, true);
            Sprite steelSp = UIStyle.LoadUISprite("game_btn_steel");
            if (steelSp != null) { setBg.sprite = steelSp; setBg.type = Image.Type.Sliced; }
            else setBg.color = UIStyle.SurfaceElevated;

            LayoutElement sLe = setBg.gameObject.AddComponent<LayoutElement>();
            sLe.minWidth = 62f;
            sLe.preferredWidth = 62f;
            sLe.minHeight = 62f;
            sLe.preferredHeight = 62f;

            Button setBtn = setBg.gameObject.AddComponent<Button>();
            setBtn.targetGraphic = setBg;
            setBg.gameObject.AddComponent<ButtonPunch>();
            setBtn.onClick.AddListener(() => onSettingsClick?.Invoke());

            _settingsIcon = UIStyle.CreateIcon("Ic", setBg.transform, "settings", UIStyle.TextPrimary, 32f);
            _settingsIcon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _settingsIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _settingsIcon.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            _settingsIcon.rectTransform.sizeDelta = new Vector2(32f, 32f);
        }

        public void Refresh(CareerEngine engine, ModConfig mod, bool isModScreenOpen)
        {
            if (engine == null || engine.Save == null) return;
            CareerSaveData s = engine.Save;
            bool isMgr = s.manager.isActive;
            ClubConfig club = engine.GetUserClub();
            int tier = engine.GetUserDivisionTier();
            int rank = engine.GetUserClubStandingRank();
            LeagueConfig uLg = engine.GetUserLeague();
            string lgTag = uLg != null ? uLg.shortName : $"D{tier}";

            if (_clubEnergyStrip != null)
            {
                Color cCol = isMgr ? UIStyle.AccentPurple : (club != null ? UIStyle.Hex(club.primaryColor) : UIStyle.AccentCyanFocus);
                _clubEnergyStrip.color = Color.Lerp(cCol, Color.white, 0.18f);
            }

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
            if (_ovrNumText != null) _ovrNumText.text = ovrVal.ToString();
            if (_ovrSubText != null) _ovrSubText.text = isMgr ? "MGR" : s.position.ToString();

            _clubCrestImg.sprite = s.awaitingTrialMatch ? UIStyle.ResolveIconSprite("ball") : ProceduralVectorAssets.GetClubCrest(club, tier);
            string loanSuffix = (!isMgr && s.loan != null && s.loan.isOnLoan) ? " [LOAN]" : "";
            _clubNameText.text = s.awaitingTrialMatch ? "SCOUTING TRIAL XI" : ((club?.name ?? "Club").ToUpperInvariant() + loanSuffix);

            int maxWk = Mathf.Max(18, s.maxLeagueWeeks);
            string wkStr;
            if (s.awaitingTrialMatch) wkStr = $"S{s.seasonNumber} • GLOBAL SCOUTING TRIAL";
            else if (s.currentWeek <= maxWk) wkStr = $"S{s.seasonNumber} • WK {s.currentWeek}/{maxWk} • {lgTag} #{rank}";
            else if (s.currentWeek <= 41) wkStr = $"S{s.seasonNumber} • CONTINENTAL KNOCKOUTS";
            else if (s.currentWeek <= 43) wkStr = $"S{s.seasonNumber} • FIFA CLUB WORLD CUP";
            else wkStr = $"S{s.seasonNumber} • {(s.worldCup != null && !string.IsNullOrEmpty(s.worldCup.tournamentName) ? s.worldCup.tournamentName.ToUpperInvariant() : "INTERNATIONAL CUP")}";

            _metaLineText.text = wkStr;
            _metaLineText.color = s.currentWeek > maxWk ? UIStyle.AccentGold : UIStyle.AccentCyanFocus;

            long moneyShown = isMgr ? s.manager.clubBudget : s.money;
            _cashText.text = $"${FormatCompact(moneyShown)}";
            _settingsIcon.color = isModScreenOpen ? UIStyle.AccentEmerald : UIStyle.TextPrimary;
        }

        private static string FormatCompact(long n)
        {
            if (n >= 1000000) return $"{n / 1000000f:0.0}M";
            if (n >= 10000) return $"{n / 1000f:0.0}K";
            return n.ToString("N0");
        }
    }
}
