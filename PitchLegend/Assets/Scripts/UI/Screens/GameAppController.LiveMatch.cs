using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;
using PitchLegend.UI.Views;

namespace PitchLegend.UI
{
    public partial class GameAppController : MonoBehaviour
    {        // =====================================================================
        // 4. BROADCAST-STYLE LIVE 2D MATCH SCREEN (WITH ACTION KEY-MOMENT ART!)
        // =====================================================================
        private void StartLiveMatch(MatchContext ctx)
        {
            _screen = AppScreen.LiveMatch;
            _matchResultModalOpen = false;
            _renderedKeyMoment = null;
            _matchSpeed = Mathf.Clamp(_mod.fastSimSpeed, 1, 4);
            _matchSim = new MatchSimulator(ctx, _engine.Save, _mod);

            CloseModal();
            ResetHubCache();
            ClearContainer(_screenContainer);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("MatchScroll", _screenContainer, out RectTransform content, 14f, 18);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            sr.gameObject.AddComponent<PanelFadeIn>();
            _matchScroll = sr;

            // TV Broadcast Score Bug
            UIStyle.CreateCard("ScoreBug", content, out _, 18, 8f, elevated: true);
            Transform sb = content.Find("ScoreBug");
            UIStyle.CreateEyebrow(sb, ctx.competitionTitle, ctx.isWorldCupMatch ? UIStyle.AccentGold : UIStyle.AccentEmerald, TextAnchor.MiddleCenter);

            RectTransform bugRow = UIStyle.CreateHorizontalRow("BugRow", sb, 12f, false);
            if (ctx.isWorldCupMatch) UIStyle.CreateFlagIcon("HF", bugRow, _engine.Save.worldCup.userNation, 58f, 39f);
            else UIStyle.CreateClubCrest("HC", bugRow, ctx.homeClub, 56f, _engine.Save.GetClubTier(ctx.fixture.homeClubId));

            _matchScoreText = UIStyle.CreateText("Score", bugRow, $"{ctx.HomeShort}  0 - 0  {ctx.AwayShort}", 40, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
            _matchScoreText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            if (ctx.isWorldCupMatch) UIStyle.CreateFlagIcon("AF", bugRow, _engine.Save.worldCup.currentOpponentNation, 58f, 39f);
            else UIStyle.CreateClubCrest("AC", bugRow, ctx.awayClub, 56f, _engine.Save.GetClubTier(ctx.fixture.awayClubId));

            _matchMinuteText = UIStyle.CreateText("Min", bugRow, "0'", 26, UIStyle.AccentEmerald, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            _matchMinuteText.gameObject.AddComponent<LayoutElement>().minWidth = 78f;

            _matchUserStatText = UIStyle.CreateText("UserStat", sb, "", 18, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

            // 2D Tactical Stadium (null-safe kit colors)
            Color homeCol = ctx.hasCustomColors ? ctx.homeColorOverride : (ctx.homeClub != null ? UIStyle.Hex(ctx.homeClub.primaryColor) : UIStyle.AccentEmerald);
            Color awayCol = ctx.hasCustomColors ? ctx.awayColorOverride : (ctx.awayClub != null ? UIStyle.Hex(ctx.awayClub.primaryColor) : UIStyle.AccentSky);
            if (Vector3.Distance(new Vector3(homeCol.r, homeCol.g, homeCol.b), new Vector3(awayCol.r, awayCol.g, awayCol.b)) < 0.35f)
                awayCol = UIStyle.Hex("#F8FAFC");
            _pitchView = TacticalPitchView.Build(content, homeCol, awayCol);

            // Clean neutral speed controls with live active highlight
            RectTransform ctrlRow = UIStyle.CreateHorizontalRow("Controls", content, 10f);
            _matchSpd1Btn = UIStyle.CreateSecondaryButton("Spd1", ctrlRow, "1x", () => { _matchSpeed = 1f; UpdateSpeedButtonHighlights(); }, 54f);
            _matchSpd2Btn = UIStyle.CreateSecondaryButton("Spd2", ctrlRow, "2x", () => { _matchSpeed = 2f; UpdateSpeedButtonHighlights(); }, 54f);
            _matchSpd4Btn = UIStyle.CreateSecondaryButton("Spd4", ctrlRow, "4x", () => { _matchSpeed = 4f; UpdateSpeedButtonHighlights(); }, 54f);
            UIStyle.CreatePrestigeButton("FastSim", ctrlRow, "Fast Sim", () =>
            {
                if (_matchSim != null && !_matchSim.IsFinished) { _matchSim.FastSimRemaining(); UpdateLiveMatchUI(); }
            }, 54f);
            UpdateSpeedButtonHighlights();

            // Key Moment Container (dynamically populated with 16:9 Action Art!)
            RectTransform kmWrap = UIStyle.CreateRect("KeyMomentWrap", content);
            VerticalLayoutGroup kmVlg = kmWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            kmVlg.childControlWidth = true;
            kmVlg.childControlHeight = true;
            kmVlg.childForceExpandWidth = true;
            kmVlg.childForceExpandHeight = false;
            _keyMomentBox = kmWrap;
            _keyMomentBox.gameObject.AddComponent<PanelFadeIn>();
            _keyMomentBox.gameObject.SetActive(false);

            _matchContinueBtn = UIStyle.CreatePrimaryButton("ContinueMatchBtn", content, "FULL TIME — CONTINUE", () =>
            {
                if (_matchSim == null || _matchResultModalOpen) return;
                _matchResultModalOpen = true;
                MatchOutcome outcome = _matchSim.BuildOutcome();
                _matchSim = null;
                _engine.CompleteMatchAndAdvanceWeek(outcome);
                ConfigAndSaveService.SaveCareer(_engine.Save);
                _activeTab = CareerTab.Home;
                _socialCarouselIndex = 0;
                bool showPostMatch = !_engine.Save.seasonEndedWaitingSummary && !_engine.Save.isRetired;
                EnterCareerHub(suppressAutoModals: showPostMatch);
                if (showPostMatch) ShowPostMatchModal(outcome);
            }, 78f);
            _matchContinueBtn.gameObject.SetActive(false);

            UIStyle.CreateCard("CommCard", content, out _, 18, 8f);
            Transform cc = content.Find("CommCard");
            UIStyle.CreateEyebrow(cc, "LIVE MATCH FEED");
            _matchCommentaryText = UIStyle.CreateText("CommText", cc, "", 18, UIStyle.TextSecondary);

            UpdateLiveMatchUI();
        }

        private void UpdateLiveMatchUI()
        {
            if (_matchSim == null) return;
            MatchContext ctx = _matchSim.Context;
            _pitchView?.Sync(_matchSim);

            if (_matchScoreText != null) _matchScoreText.text = $"{ctx.HomeShort}  {_matchSim.HomeGoals} - {_matchSim.AwayGoals}  {ctx.AwayShort}";
            if (_matchMinuteText != null) _matchMinuteText.text = _matchSim.IsFinished ? "FT" : $"{Mathf.FloorToInt(_matchSim.CurrentMinute)}'";
            if (_matchUserStatText != null)
            {
                _matchUserStatText.text = ctx.isManagerMatch
                    ? $"MANAGER ({ctx.managerTactic})  •  Touchline Control"
                    : (_matchSim.UserOnPitch
                        ? $"{_engine.Save.playerName}  •  RTG {_matchSim.UserRating:0.0}  •  {_matchSim.UserGoals}G  {_matchSim.UserAssists}A"
                        : $"{_engine.Save.playerName}  •  {(ctx.userInjured ? "Injured" : "On Bench")}");
            }
            if (_matchCommentaryText != null) _matchCommentaryText.text = string.Join("\n", _matchSim.Commentary);

            if (_matchSim.ActiveKeyMoment != _renderedKeyMoment)
            {
                _renderedKeyMoment = _matchSim.ActiveKeyMoment;
                RebuildKeyMomentPanel(_renderedKeyMoment);
            }
            if (_matchContinueBtn != null) _matchContinueBtn.gameObject.SetActive(_matchSim.IsFinished);
        }

        private static string GetKeyMomentArtKey(MatchMomentType t)
        {
            switch (t)
            {
                case MatchMomentType.FreeKick: return "km_freekick";
                case MatchMomentType.DefensiveDuel: return "km_defense";
                case MatchMomentType.ManagerTouchline: return "km_touchline";
                case MatchMomentType.ThroughPass: return "km_throughpass";
                case MatchMomentType.DribbleRun: return "km_dribble";
                default: return "km_shot";
            }
        }

        private void UpdateSpeedButtonHighlights()
        {
            SetSpeedBtnColor(_matchSpd1Btn, Mathf.Approximately(_matchSpeed, 1f));
            SetSpeedBtnColor(_matchSpd2Btn, Mathf.Approximately(_matchSpeed, 2f));
            SetSpeedBtnColor(_matchSpd4Btn, _matchSpeed >= 3.5f);
        }

        private static void SetSpeedBtnColor(Button btn, bool active)
        {
            if (btn == null) return;
            Text lbl = btn.GetComponentInChildren<Text>();
            if (lbl != null) lbl.color = active ? UIStyle.AccentCyanFocus : UIStyle.TextPrimary;
        }

        private void RebuildKeyMomentPanel(MatchKeyMoment km)
        {
            if (_keyMomentBox == null) return;
            ClearContainer(_keyMomentBox);
            if (km == null) { _keyMomentBox.gameObject.SetActive(false); return; }

            _keyMomentBox.gameObject.SetActive(true);
            PanelFadeIn f = _keyMomentBox.GetComponent<PanelFadeIn>();
            if (f != null) f.Play();
            if (_matchScroll != null) _matchScroll.verticalNormalizedPosition = 1f;

            // Dramatic Illustrated Action Card!
            Transform kmCard = UIStyle.CreateIllustratedCard("KMCard", _keyMomentBox, GetKeyMomentArtKey(km.momentType), out _, pad: 22, spacing: 12f, scrimAlpha: 0.72f);
            UIStyle.CreateEyebrow(kmCard, $"KEY MOMENT  •  {km.minute}'", UIStyle.AccentGold, TextAnchor.MiddleCenter);
            UIStyle.CreateText("KMHdr", kmCard, km.headline, 24, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true);
            UIStyle.CreateText("KMDesc", kmCard, km.narrative, 18, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            // Highlight only the highest-odds option as Primary Emerald, others crisp Secondary!
            int bestIdx = 0;
            float bestVal = -1f;
            for (int i = 0; i < km.options.Count; i++)
            {
                if (km.options[i].successChance > bestVal) { bestVal = km.options[i].successChance; bestIdx = i; }
            }

            for (int i = 0; i < km.options.Count; i++)
            {
                int idx = i;
                MatchChoiceOption opt = km.options[i];
                int pct = Mathf.RoundToInt(opt.successChance * 100f);
                string txt = $"{opt.label}   [{pct}%]\n{opt.description}";
                if (i == bestIdx)
                    UIStyle.CreatePrimaryButton($"Opt_{i}", kmCard, txt, () => { if (_matchSim != null) { _matchSim.ResolveKeyMoment(idx); UpdateLiveMatchUI(); } }, 80f);
                else
                    UIStyle.CreateSecondaryButton($"Opt_{i}", kmCard, txt, () => { if (_matchSim != null) { _matchSim.ResolveKeyMoment(idx); UpdateLiveMatchUI(); } }, 80f);
            }
        }

    }
}