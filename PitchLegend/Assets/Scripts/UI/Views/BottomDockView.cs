using System;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI.Views
{
    // Floating Sculpted Stadium Console Bottom Navigation Dock (EA FC Mobile Style)
    public class BottomDockView : MonoBehaviour
    {
        private RectTransform _rowRoot;

        public static BottomDockView Build(Transform parent)
        {
            Image dockBg = UIStyle.CreatePanel("BottomBar", parent, Color.white, true);
            Sprite sp = UIStyle.LoadUISprite("game_dock_bar");
            if (sp != null)
            {
                dockBg.sprite = sp;
                dockBg.type = Image.Type.Sliced;
                dockBg.color = Color.white;
            }
            else dockBg.color = UIStyle.SurfaceBar;

            dockBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            dockBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            dockBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            dockBg.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            dockBg.rectTransform.sizeDelta = new Vector2(-24f, 102f);

            RectTransform row = UIStyle.CreateRect("NavRow", dockBg.transform);
            UIStyle.StretchFill(row, 10f, 8f, 10f, 8f);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            BottomDockView view = dockBg.gameObject.AddComponent<BottomDockView>();
            view._rowRoot = row;
            return view;
        }

        public void Refresh(
            CareerEngine engine,
            int activeTabIndex,
            Action onHomeTab,
            Action onTrainTab,
            Action onShopTab,
            Action onLeagueTab,
            Action onClubTab)
        {
            if (_rowRoot == null || engine == null || engine.Save == null) return;
            for (int i = _rowRoot.childCount - 1; i >= 0; i--)
            {
                Transform c = _rowRoot.GetChild(i);
                c.SetParent(null, false);
                c.gameObject.SetActive(false);
                Destroy(c.gameObject);
            }

            CareerSaveData s = engine.Save;
            bool isMgr = s.manager.isActive;
            int trainLeft = isMgr ? s.manager.squadSessionsLeftThisWeek : s.trainingSessionsLeftThisWeek;
            bool clubAlert = !isMgr && (s.transferOffers.Count > 0 || s.contractRenewalAvailable);
            bool homeAlert = !isMgr && ((s.pendingPopupEvent != null && s.pendingPopupEvent.active) || (s.activeDilemma != null && s.activeDilemma.active));

            AddGameTab("Home", "home", "LOBBY", activeTabIndex == 0, onHomeTab, homeAlert, homeAlert ? "!" : null);
            AddGameTab("Train", isMgr ? "settings" : "train", isMgr ? "TACTICS" : "TRAIN", activeTabIndex == 1, onTrainTab, trainLeft > 0, trainLeft > 0 ? trainLeft.ToString() : null);
            AddGameTab("Shop", "shop", isMgr ? "MARKET" : "OFFICE", activeTabIndex == 2, onShopTab, false, null);
            AddGameTab("League", "league", "LEAGUES", activeTabIndex == 3, onLeagueTab, false, null);
            AddGameTab("Club", "club", "SQUAD", activeTabIndex == 4, onClubTab, clubAlert, clubAlert ? "!" : null);
        }

        private void AddGameTab(string id, string iconKey, string label, bool active, Action onClick, bool showDot, string badgeText)
        {
            RectTransform tabRt = UIStyle.CreateRect($"Nav_{id}", _rowRoot);
            Image bg = tabRt.gameObject.AddComponent<Image>();
            if (active)
            {
                Sprite pod = UIStyle.LoadUISprite("game_dock_active_pill");
                if (pod != null) { bg.sprite = pod; bg.type = Image.Type.Sliced; bg.color = Color.white; }
                else { bg.sprite = UIStyle.FlatRoundedSprite; bg.type = Image.Type.Sliced; bg.color = UIStyle.AccentEmerald; }
            }
            else
            {
                bg.color = Color.clear;
            }

            Button btn = tabRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            ButtonPunch punch = tabRt.gameObject.AddComponent<ButtonPunch>();
            punch.PlaySound = false;
            btn.onClick.AddListener(() => { UISoundFX.PlayTab(); onClick?.Invoke(); });

            // Icon + Crisp Label stack (#3 Signature: Solid Volt Lime Active Pill + Dark Ink Icon & Label!)
            RectTransform stack = UIStyle.CreateRect("Stack", tabRt);
            UIStyle.StretchFill(stack, 6f, 8f, 6f, 8f);
            VerticalLayoutGroup vlg = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 3f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            Color iconCol = active ? UIStyle.InkDark : UIStyle.TextSecondary;
            Color lblCol = active ? UIStyle.InkDark : UIStyle.TextMuted;

            UIStyle.CreateIcon("Icon", stack, iconKey, iconCol, active ? 32f : 30f);
            Text navLbl = UIStyle.CreateText("Lbl", stack, label, active ? 13 : 12, lblCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            navLbl.resizeTextForBestFit = true;
            navLbl.resizeTextMinSize = 10;
            navLbl.resizeTextMaxSize = active ? 13 : 12;
            navLbl.verticalOverflow = VerticalWrapMode.Truncate;

            // Clean Alert Badge
            if (showDot)
            {
                bool urgent = badgeText == "!";
                Image pip = UIStyle.CreatePanel("Pip", tabRt, urgent ? UIStyle.AccentDanger : (active ? UIStyle.InkDark : UIStyle.AccentEmerald), false);
                pip.sprite = UIStyle.CircleSprite;
                pip.raycastTarget = false;
                pip.rectTransform.anchorMin = new Vector2(0.70f, 0.76f);
                pip.rectTransform.anchorMax = new Vector2(0.70f, 0.76f);
                pip.rectTransform.sizeDelta = new Vector2(24f, 24f);
                if (urgent)
                {
                    PulseGlow pg = pip.gameObject.AddComponent<PulseGlow>();
                    pg.Speed = 4.5f;
                    pg.ScaleAmp = 0.08f;
                }
                if (!string.IsNullOrEmpty(badgeText))
                {
                    Text bt = UIStyle.CreateText("BT", pip.transform, badgeText, 13, urgent ? Color.white : (active ? UIStyle.AccentEmerald : UIStyle.InkDark), TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                    UIStyle.StretchFill(bt.rectTransform);
                }
            }
        }
    }
}
