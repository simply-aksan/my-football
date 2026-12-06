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
            dockBg.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            dockBg.rectTransform.sizeDelta = new Vector2(-22f, 118f);

            RectTransform row = UIStyle.CreateRect("NavRow", dockBg.transform);
            UIStyle.StretchFill(row, 14f, 10f, 14f, 10f);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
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
            for (int i = _rowRoot.childCount - 1; i >= 0; i--) Destroy(_rowRoot.GetChild(i).gameObject);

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
                else { bg.sprite = UIStyle.FlatRoundedSprite; bg.type = Image.Type.Sliced; bg.color = new Color(0.07f, 0.28f, 0.30f, 0.92f); }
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

            // Luminous top spotlight bar on active pod
            if (active)
            {
                Image topGlow = UIStyle.CreatePanel("ActiveGlow", tabRt, UIStyle.AccentCyanFocus, true);
                topGlow.raycastTarget = false;
                topGlow.rectTransform.anchorMin = new Vector2(0.24f, 1f);
                topGlow.rectTransform.anchorMax = new Vector2(0.76f, 1f);
                topGlow.rectTransform.pivot = new Vector2(0.5f, 1f);
                topGlow.rectTransform.anchoredPosition = new Vector2(0f, -2f);
                topGlow.rectTransform.sizeDelta = new Vector2(0f, 4f);
            }

            // Icon + Crisp Label stack
            RectTransform stack = UIStyle.CreateRect("Stack", tabRt);
            UIStyle.StretchFill(stack, 4f, 8f, 4f, 10f);
            VerticalLayoutGroup vlg = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            Color iconCol = active ? UIStyle.AccentCyanFocus : UIStyle.TextSecondary;
            Color lblCol = active ? Color.white : UIStyle.TextMuted;

            UIStyle.CreateIcon("Icon", stack, iconKey, iconCol, active ? 40f : 34f);
            UIStyle.CreateText("Lbl", stack, label, active ? 15 : 14, lblCol, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: active, outline: active);

            // Pulsing Game Alert Badge
            if (showDot)
            {
                bool urgent = badgeText == "!";
                Image pip = UIStyle.CreatePanel("Pip", tabRt, urgent ? UIStyle.AccentDanger : UIStyle.AccentEmerald, false);
                pip.sprite = UIStyle.CircleSprite;
                pip.raycastTarget = false;
                pip.rectTransform.anchorMin = new Vector2(0.66f, 0.74f);
                pip.rectTransform.anchorMax = new Vector2(0.66f, 0.74f);
                pip.rectTransform.sizeDelta = new Vector2(26f, 26f);
                if (urgent)
                {
                    PulseGlow pg = pip.gameObject.AddComponent<PulseGlow>();
                    pg.Speed = 4.5f;
                    pg.ScaleAmp = 0.08f;
                }
                if (!string.IsNullOrEmpty(badgeText))
                {
                    Text bt = UIStyle.CreateText("BT", pip.transform, badgeText, 14, urgent ? Color.white : UIStyle.BgCanvas, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, outline: urgent);
                    UIStyle.StretchFill(bt.rectTransform);
                }
            }
        }
    }
}
