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
            hudBg.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            hudBg.rectTransform.sizeDelta = new Vector2(-24f, 126f);

            TopHudView view = hudBg.gameObject.AddComponent<TopHudView>();
            view.Construct(hudBg.transform, onAvatarClick, onSettingsClick);
            return view;
        }

        private void Construct(Transform root, Action onAvatarClick, Action onSettingsClick)
        {
            HorizontalLayoutGroup hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 14, 14);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // #5 Circular Illustrated Portrait Spotlight + #2 Game OVR Badge (0% overlap!)
            RectTransform profileCluster = UIStyle.CreateRect("ProfileCluster", root);
            HorizontalLayoutGroup pcHlg = profileCluster.gameObject.AddComponent<HorizontalLayoutGroup>();
            pcHlg.spacing = 8f;
            pcHlg.childAlignment = TextAnchor.MiddleCenter;
            pcHlg.childControlWidth = true;
            pcHlg.childControlHeight = true;
            pcHlg.childForceExpandWidth = false;
            pcHlg.childForceExpandHeight = false;
            LayoutElement pcLe = profileCluster.gameObject.AddComponent<LayoutElement>();
            pcLe.minWidth = 144f;
            pcLe.preferredWidth = 144f;
            pcLe.minHeight = 82f;
            pcLe.preferredHeight = 82f;
            pcLe.flexibleWidth = 0f;
            pcLe.flexibleHeight = 0f;

            _avatarFrame = UIStyle.CreateCircularPortrait("AvatarBtn", profileCluster, UIStyle.LoadArtSprite("avatar_player"), 80f, UIStyle.AccentEmerald);
            _avatarArt = _avatarFrame.transform.Find("Mask/Art").GetComponent<Image>();

            Image ovrSh = UIStyle.CreateOvrShield("HudOvrShield", profileCluster, 64, "OVR", 54f, 64f);
            _ovrNumText = ovrSh.transform.Find("OvrNum").GetComponent<Text>();
            _ovrSubText = ovrSh.transform.Find("OvrSub").GetComponent<Text>();

            Image clusterHit = profileCluster.gameObject.AddComponent<Image>();
            clusterHit.color = Color.clear;
            Button avBtn = profileCluster.gameObject.AddComponent<Button>();
            avBtn.targetGraphic = _avatarFrame;
            profileCluster.gameObject.AddComponent<ButtonPunch>();
            avBtn.onClick.AddListener(() => onAvatarClick?.Invoke());

            RectTransform centerRow = UIStyle.CreateHorizontalRow("CenterInfo", root, 10f, false);
            LayoutElement crLe = centerRow.gameObject.AddComponent<LayoutElement>();
            crLe.flexibleWidth = 1f;
            crLe.flexibleHeight = 0f;

            _clubCrestImg = UIStyle.CreateClubCrest("ClubCrest", centerRow, null, 48f);

            RectTransform txtCol = UIStyle.CreateRect("TxtCol", centerRow);
            LayoutElement tcLe = txtCol.gameObject.AddComponent<LayoutElement>();
            tcLe.flexibleWidth = 1f;
            tcLe.flexibleHeight = 0f;
            VerticalLayoutGroup tv = txtCol.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 4f;
            tv.childAlignment = TextAnchor.MiddleLeft;
            tv.childControlWidth = true;
            tv.childControlHeight = true;
            tv.childForceExpandWidth = true;
            tv.childForceExpandHeight = false;

            _clubNameText = UIStyle.CreateText("ClubName", txtCol, "CLUB NAME", 20, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            _clubNameText.resizeTextForBestFit = true;
            _clubNameText.resizeTextMinSize = 13;
            _clubNameText.resizeTextMaxSize = 20;
            _clubNameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _clubNameText.verticalOverflow = VerticalWrapMode.Truncate;
            LayoutElement cnLe = _clubNameText.gameObject.AddComponent<LayoutElement>();
            cnLe.minHeight = 24f; cnLe.preferredHeight = 24f; cnLe.flexibleHeight = 0f;

            _metaLineText = UIStyle.CreateText("MetaLine", txtCol, "S1 • WK 1/38 • LIGA 1 #1", 13, UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
            _metaLineText.resizeTextForBestFit = true;
            _metaLineText.resizeTextMinSize = 10;
            _metaLineText.resizeTextMaxSize = 13;
            _metaLineText.verticalOverflow = VerticalWrapMode.Truncate;
            LayoutElement mlLe = _metaLineText.gameObject.AddComponent<LayoutElement>();
            mlLe.minHeight = 18f; mlLe.preferredHeight = 18f; mlLe.flexibleHeight = 0f;

            _trustBar = UIStyle.CreateSmoothProgressBar("TrustBar", txtCol, 0.5f, UIStyle.AccentEmerald, 7f);
            _trustBarFill = _trustBar.transform.Find("Fill").GetComponent<Image>();

            Image cashPill = UIStyle.CreatePillBadge("CashPill", root, "$5K", UIStyle.SurfaceInset, UIStyle.AccentGold, 17, 142f, 44f, iconKey: "coin", useMono: true);
            _cashText = cashPill.transform.Find("Txt").GetComponent<Text>();
            _cashText.resizeTextForBestFit = true;
            _cashText.resizeTextMinSize = 12;
            _cashText.resizeTextMaxSize = 17;

            // Circular Matte Settings Button (#3 / #5 style)
            Image setBg = UIStyle.CreatePanel("SettingsBtn", root, UIStyle.SurfaceElevated, false);
            setBg.sprite = UIStyle.CircleSprite;
            LayoutElement sLe = setBg.gameObject.AddComponent<LayoutElement>();
            sLe.minWidth = 52f;
            sLe.preferredWidth = 52f;
            sLe.minHeight = 52f;
            sLe.preferredHeight = 52f;
            sLe.flexibleWidth = 0f;
            sLe.flexibleHeight = 0f;

            Button setBtn = setBg.gameObject.AddComponent<Button>();
            setBtn.targetGraphic = setBg;
            setBg.gameObject.AddComponent<ButtonPunch>();
            setBtn.onClick.AddListener(() => onSettingsClick?.Invoke());

            _settingsIcon = UIStyle.CreateIcon("Ic", setBg.transform, "settings", UIStyle.TextPrimary, 26f);
            _settingsIcon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _settingsIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _settingsIcon.rectTransform.anchoredPosition = Vector2.zero;
            _settingsIcon.rectTransform.sizeDelta = new Vector2(26f, 26f);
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

            Sprite avSp = UIStyle.ResolvePlayerPortrait(s, club);
            if (avSp != null) _avatarArt.sprite = avSp;
            _avatarFrame.color = isMgr ? UIStyle.AccentPurple : UIStyle.AccentEmerald;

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
