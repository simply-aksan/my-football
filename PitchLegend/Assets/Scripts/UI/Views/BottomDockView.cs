using System;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI.Views
{
    // Pure 5-Tab Minimalist Bottom Bar (FotMob / EA FC Mobile Style — Zero Boxy Buttons!)
    public class BottomDockView : MonoBehaviour
    {
        private RectTransform _rowRoot;

        public static BottomDockView Build(Transform parent)
        {
            Image dockBg = UIStyle.CreatePanel("BottomBar", parent, UIStyle.SurfaceBar, false);
            dockBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            dockBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            dockBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            dockBg.rectTransform.anchoredPosition = Vector2.zero;
            dockBg.rectTransform.sizeDelta = new Vector2(0f, 118f);

            Image topLine = UIStyle.CreatePanel("DockLine", dockBg.transform, UIStyle.BorderSubtle, false);
            topLine.rectTransform.anchorMin = new Vector2(0f, 1f);
            topLine.rectTransform.anchorMax = new Vector2(1f, 1f);
            topLine.rectTransform.pivot = new Vector2(0.5f, 1f);
            topLine.rectTransform.sizeDelta = new Vector2(0f, 2f);

            RectTransform row = UIStyle.CreateRect("NavRow", dockBg.transform);
            UIStyle.StretchFill(row, 8f, 0f, 8f, 2f);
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
            for (int i = _rowRoot.childCount - 1; i >= 0; i--) Destroy(_rowRoot.GetChild(i).gameObject);

            CareerSaveData s = engine.Save;
            bool isMgr = s.manager.isActive;
            int trainLeft = isMgr ? s.manager.squadSessionsLeftThisWeek : s.trainingSessionsLeftThisWeek;
            bool clubAlert = !isMgr && (s.transferOffers.Count > 0 || s.contractRenewalAvailable);
            bool homeAlert = !isMgr && ((s.pendingPopupEvent != null && s.pendingPopupEvent.active) || (s.activeDilemma != null && s.activeDilemma.active));

            AddMinimalTab("Home", "home", "CENTRAL", activeTabIndex == 0, onHomeTab, homeAlert, homeAlert ? "!" : null);
            AddMinimalTab("Train", isMgr ? "settings" : "train", isMgr ? "TACTICS" : "DEVELOP", activeTabIndex == 1, onTrainTab, trainLeft > 0, trainLeft > 0 ? trainLeft.ToString() : null);
            AddMinimalTab("Shop", "shop", isMgr ? "MARKET" : "OFFICE", activeTabIndex == 2, onShopTab, false, null);
            AddMinimalTab("League", "league", "LEAGUES", activeTabIndex == 3, onLeagueTab, false, null);
            AddMinimalTab("Club", "club", "SQUAD", activeTabIndex == 4, onClubTab, clubAlert, clubAlert ? "!" : null);
        }

        private void AddMinimalTab(string id, string iconKey, string label, bool active, Action onClick, bool showDot, string badgeText)
        {
            RectTransform tabRt = UIStyle.CreateRect($"Nav_{id}", _rowRoot);
            Image hitArea = tabRt.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear; // Zero ugly rectangle background!

            Button btn = tabRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = hitArea;
            tabRt.gameObject.AddComponent<ButtonPunch>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            // Crisp 3px glowing Emerald top indicator bar ONLY on active tab
            if (active)
            {
                Image indicator = UIStyle.CreatePanel("ActiveBar", tabRt, UIStyle.AccentEmerald, true);
                indicator.raycastTarget = false;
                indicator.rectTransform.anchorMin = new Vector2(0.24f, 1f);
                indicator.rectTransform.anchorMax = new Vector2(0.76f, 1f);
                indicator.rectTransform.pivot = new Vector2(0.5f, 1f);
                indicator.rectTransform.anchoredPosition = Vector2.zero;
                indicator.rectTransform.sizeDelta = new Vector2(0f, 5f);
            }

            // Icon + Micro Label vertical stack
            RectTransform stack = UIStyle.CreateRect("Stack", tabRt);
            UIStyle.StretchFill(stack, 4f, 10f, 4f, 14f);
            VerticalLayoutGroup vlg = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            Color iconCol = active ? UIStyle.AccentEmerald : UIStyle.TextMuted;
            Color lblCol = active ? UIStyle.TextPrimary : UIStyle.TextMuted;

            UIStyle.CreateIcon("Icon", stack, iconKey, iconCol, 38f);
            UIStyle.CreateText("Lbl", stack, label, 14, lblCol, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Clean subtle notification pip
            if (showDot)
            {
                Image pip = UIStyle.CreatePanel("Pip", tabRt, badgeText == "!" ? UIStyle.AccentDanger : UIStyle.AccentEmerald, false);
                pip.sprite = UIStyle.CircleSprite;
                pip.raycastTarget = false;
                pip.rectTransform.anchorMin = new Vector2(0.64f, 0.72f);
                pip.rectTransform.anchorMax = new Vector2(0.64f, 0.72f);
                pip.rectTransform.sizeDelta = new Vector2(24f, 24f);
                if (!string.IsNullOrEmpty(badgeText))
                {
                    Text bt = UIStyle.CreateText("BT", pip.transform, badgeText, 13, badgeText == "!" ? Color.white : UIStyle.BgCanvas, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                    UIStyle.StretchFill(bt.rectTransform);
                }
            }
        }
    }
}
