using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;
using PitchLegend.UI.Views;

namespace PitchLegend.UI
{
    public partial class GameAppController : MonoBehaviour
    {
        private bool _matchWhistlePlayed = false;
        private int _lastBroadcastTotalGoals = 0;

        // =====================================================================
        // 4. NEXT-GEN TV BROADCAST LIVE 2D MATCH SCREEN (TRIAL, CLUB & INT'L!)
        // =====================================================================
        private void StartLiveMatch(MatchContext ctx)
        {
            _screen = AppScreen.LiveMatch;
            _matchResultModalOpen = false;
            _matchWhistlePlayed = false;
            _lastBroadcastTotalGoals = 0;
            _renderedKeyMoment = null;
            _matchSpeed = Mathf.Clamp(_mod.fastSimSpeed, 1, 4);
            _matchSim = new MatchSimulator(ctx, _engine.Save, _mod);

            CloseModal();
            ResetHubCache();
            ClearContainer(_screenContainer);

            CompetitionType liveComp = ctx.fixture != null ? ctx.fixture.competition : CompetitionType.League;
            string liveStadiumBg = ctx.isScoutingTrialMatch
                ? "evt_scouting_trial"
                : UIStyle.GetRegionalStadiumBackdropKey(_engine.GetUserLeague(), liveComp, ctx.isWorldCupMatch || ctx.isInternationalMatch);
            UIStyle.CreateHeroBackdrop(_screenContainer, liveStadiumBg, 0.68f);

            ScrollRect sr = UIStyle.CreateVerticalScrollView("MatchScroll", _screenContainer, out RectTransform content, 14f, 16);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            sr.gameObject.AddComponent<PanelFadeIn>();
            _matchScroll = sr;

            Color homeCol = ctx.hasCustomColors ? ctx.homeColorOverride : (ctx.homeClub != null ? UIStyle.Hex(ctx.homeClub.primaryColor) : UIStyle.AccentEmerald);
            Color awayCol = ctx.hasCustomColors ? ctx.awayColorOverride : (ctx.awayClub != null ? UIStyle.Hex(ctx.awayClub.primaryColor) : UIStyle.AccentSky);
            if (Vector3.Distance(new Vector3(homeCol.r, homeCol.g, homeCol.b), new Vector3(awayCol.r, awayCol.g, awayCol.b)) < 0.35f)
                awayCol = UIStyle.Hex("#F8FAFC");

            Image sbPlate = UIStyle.CreatePanel("ScoreBug", content, Color.white, true);
            Sprite sbSp = UIStyle.LoadUISprite("game_scorebug_plate") ?? UIStyle.LoadUISprite("game_panel_elevated");
            if (sbSp != null) { sbPlate.sprite = sbSp; sbPlate.type = Image.Type.Sliced; }
            else sbPlate.color = UIStyle.SurfaceElevated;

            VerticalLayoutGroup sbVlg = sbPlate.gameObject.AddComponent<VerticalLayoutGroup>();
            sbVlg.padding = new RectOffset(24, 24, 18, 20);
            sbVlg.spacing = 8f;
            sbVlg.childControlWidth = true;
            sbVlg.childControlHeight = true;
            sbVlg.childForceExpandWidth = true;
            sbVlg.childForceExpandHeight = false;
            Transform sb = sbPlate.transform;

            RectTransform liveTop = UIStyle.CreateHorizontalRow("LiveTop", sb, 10f, false);
            Image liveDot = UIStyle.CreatePanel("LiveDot", liveTop, UIStyle.AccentDanger, false);
            liveDot.sprite = UIStyle.CircleSprite;
            liveDot.raycastTarget = false;
            LayoutElement dl = liveDot.gameObject.AddComponent<LayoutElement>();
            dl.minWidth = 14f; dl.preferredWidth = 14f; dl.minHeight = 14f; dl.preferredHeight = 14f;
            PulseGlow dotPg = liveDot.gameObject.AddComponent<PulseGlow>();
            dotPg.Speed = 5.0f; dotPg.ScaleAmp = 0.14f; dotPg.AnimateAlpha = true;

            Text compTxt = UIStyle.CreateText("Comp", liveTop, $"LIVE  •  {ctx.competitionTitle.ToUpperInvariant()}", 15, (ctx.isWorldCupMatch || ctx.isInternationalMatch || ctx.isScoutingTrialMatch) ? UIStyle.AccentGold : UIStyle.AccentCyanFocus, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true, dropShadow: true);
            compTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Image minPill = UIStyle.CreatePillBadge("MinPill", liveTop, "0'", UIStyle.AccentEmerald, UIStyle.InkDark, 20, 88f, 36f, useMono: true);
            _matchMinuteText = minPill.transform.Find("Txt").GetComponent<Text>();

            RectTransform bugRow = UIStyle.CreateHorizontalRow("BugRow", sb, 10f, false);
            Image hStripe = UIStyle.CreatePanel("HStrip", bugRow, homeCol, true);
            LayoutElement hsl = hStripe.gameObject.AddComponent<LayoutElement>();
            hsl.minWidth = 8f; hsl.preferredWidth = 8f; hsl.minHeight = 56f; hsl.preferredHeight = 56f;

            if (ctx.isWorldCupMatch || ctx.isInternationalMatch)
            {
                string hNat = ctx.HomeName.Replace(" NT", "").Replace(" U-23", "");
                UIStyle.CreateFlagIcon("HF", bugRow, hNat, 62f, 42f);
            }
            else if (ctx.isScoutingTrialMatch)
            {
                UIStyle.CreateFlagIcon("HF", bugRow, _engine.Save.nationality, 62f, 42f);
            }
            else
            {
                UIStyle.CreateClubCrest("HC", bugRow, ctx.homeClub, 60f, _engine.Save.GetClubTier(ctx.fixture.homeClubId));
            }

            _matchScoreText = UIStyle.CreateText("Score", bugRow, $"{ctx.HomeShort}  0 - 0  {ctx.AwayShort}", 36, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true, outline: true);
            _matchScoreText.resizeTextForBestFit = true;
            _matchScoreText.resizeTextMinSize = 22;
            _matchScoreText.resizeTextMaxSize = 36;
            _matchScoreText.verticalOverflow = VerticalWrapMode.Truncate;
            _matchScoreText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            if (ctx.isWorldCupMatch || ctx.isInternationalMatch)
            {
                string aNat = ctx.AwayName.Replace(" NT", "").Replace(" U-23", "");
                UIStyle.CreateFlagIcon("AF", bugRow, aNat, 62f, 42f);
            }
            else if (ctx.isScoutingTrialMatch)
            {
                UIStyle.CreateIcon("AC", bugRow, "star", UIStyle.AccentGold, 56f);
            }
            else
            {
                UIStyle.CreateClubCrest("AC", bugRow, ctx.awayClub, 60f, _engine.Save.GetClubTier(ctx.fixture.awayClubId));
            }

            Image aStripe = UIStyle.CreatePanel("AStrip", bugRow, awayCol, true);
            LayoutElement asl = aStripe.gameObject.AddComponent<LayoutElement>();
            asl.minWidth = 8f; asl.preferredWidth = 8f; asl.minHeight = 56f; asl.preferredHeight = 56f;

            _matchUserStatText = UIStyle.CreateText("UserStat", sb, "", 17, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);

            UIStyle.CreateCard("PitchFrame", content, out _, 10, 0f, elevated: true);
            Transform pf = content.Find("PitchFrame");
            _pitchView = TacticalPitchView.Build(pf, homeCol, awayCol);

            RectTransform ctrlRow = UIStyle.CreateHorizontalRow("Controls", content, 10f);
            _matchSpd1Btn = UIStyle.CreateSecondaryButton("Spd1", ctrlRow, "1x", () => { _matchSpeed = 1f; UpdateSpeedButtonHighlights(); }, 58f);
            _matchSpd2Btn = UIStyle.CreateSecondaryButton("Spd2", ctrlRow, "2x", () => { _matchSpeed = 2f; UpdateSpeedButtonHighlights(); }, 58f);
            _matchSpd4Btn = UIStyle.CreateSecondaryButton("Spd4", ctrlRow, "4x", () => { _matchSpeed = 4f; UpdateSpeedButtonHighlights(); }, 58f);
            UIStyle.CreatePrestigeButton("FastSim", ctrlRow, "FAST SIM", () =>
            {
                if (_matchSim != null && !_matchSim.IsFinished)
                {
                    UISoundFX.PlayConfirm();
                    _matchSim.FastSimRemaining();
                    UpdateLiveMatchUI();
                }
            }, 58f);
            UpdateSpeedButtonHighlights();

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
                UISoundFX.PlayConfirm();
                MatchOutcome outcome = _matchSim.BuildOutcome();
                _matchSim = null;
                _engine.CompleteMatchAndAdvanceWeek(outcome);
                ConfigAndSaveService.SaveCareer(_engine.Save);
                _activeTab = CareerTab.Home;
                _socialCarouselIndex = 0;
                bool showPostMatch = !_engine.Save.seasonEndedWaitingSummary && !_engine.Save.isRetired;
                EnterCareerHub(suppressAutoModals: showPostMatch);
                if (showPostMatch) ShowPostMatchModal(outcome);
            }, 86f, iconKey: "ball", addSheen: true);
            _matchContinueBtn.gameObject.SetActive(false);

            UIStyle.CreateCard("CommCard", content, out _, 18, 8f);
            Transform cc = content.Find("CommCard");
            UIStyle.CreateBroadcastSectionHeader(cc, "LIVE BROADCAST COMMENTARY", UIStyle.AccentEmerald);
            _matchCommentaryText = UIStyle.CreateText("CommText", cc, "", 18, UIStyle.TextPrimary);

            UpdateLiveMatchUI();
        }

        private void UpdateLiveMatchUI()
        {
            if (_matchSim == null) return;
            MatchContext ctx = _matchSim.Context;
            _pitchView?.Sync(_matchSim);

            int totalGoals = _matchSim.HomeGoals + _matchSim.AwayGoals;
            if (totalGoals > _lastBroadcastTotalGoals)
            {
                _lastBroadcastTotalGoals = totalGoals;
                UISoundFX.PlayGoal();
            }
            if (_matchSim.IsFinished && !_matchWhistlePlayed)
            {
                _matchWhistlePlayed = true;
                UISoundFX.PlayWhistle();
            }

            if (_matchScoreText != null) _matchScoreText.text = $"{ctx.HomeShort}  {_matchSim.HomeGoals} - {_matchSim.AwayGoals}  {ctx.AwayShort}";
            if (_matchMinuteText != null) _matchMinuteText.text = _matchSim.IsFinished ? "FT" : $"{Mathf.FloorToInt(_matchSim.CurrentMinute)}'";
            if (_matchUserStatText != null)
            {
                _matchUserStatText.text = ctx.isManagerMatch
                    ? $"MANAGER ({ctx.managerTactic.ToString().ToUpperInvariant()})  •  TOUCHLINE CONTROL"
                    : (_matchSim.UserOnPitch
                        ? $"{_engine.Save.playerName.ToUpperInvariant()}  •  RTG {_matchSim.UserRating:0.0}  •  {_matchSim.UserGoals}G  {_matchSim.UserAssists}A"
                        : $"{_engine.Save.playerName.ToUpperInvariant()}  •  {(ctx.userInjured ? "INJURED" : "ON BENCH")}");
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

            Transform kmCard = UIStyle.CreateIllustratedCard("KMCard", _keyMomentBox, GetKeyMomentArtKey(km.momentType), out _, pad: 20, spacing: 12f, scrimAlpha: 0.64f);
            UIStyle.CreateRibbonHeader(kmCard, $"KEY MOMENT  •  {km.minute}'", UIStyle.AccentGold);
            UIStyle.CreateText("KMHdr", kmCard, km.headline, 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true, outline: true);
            UIStyle.CreateText("KMDesc", kmCard, km.narrative, 18, UIStyle.TextPrimary, TextAnchor.MiddleCenter, dropShadow: true);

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
                bool isBest = i == bestIdx;
                Color oddsCol = pct >= 70 ? UIStyle.AccentEmerald : (pct >= 52 ? UIStyle.AccentGold : UIStyle.Hex("#FB923C"));

                Image optPlate = UIStyle.CreatePanel($"OptCard_{i}", kmCard, Color.white, true);
                Sprite opSp = UIStyle.LoadUISprite(isBest ? "game_panel_cyan_focus" : "game_panel_obsidian");
                if (opSp != null) { optPlate.sprite = opSp; optPlate.type = Image.Type.Sliced; }
                else optPlate.color = UIStyle.SurfaceElevated;

                Button b = optPlate.gameObject.AddComponent<Button>();
                b.targetGraphic = optPlate;
                optPlate.gameObject.AddComponent<ButtonPunch>();
                b.onClick.AddListener(() =>
                {
                    if (_matchSim != null)
                    {
                        UISoundFX.PlayConfirm();
                        _matchSim.ResolveKeyMoment(idx);
                        UpdateLiveMatchUI();
                    }
                });

                VerticalLayoutGroup ov = optPlate.gameObject.AddComponent<VerticalLayoutGroup>();
                ov.padding = new RectOffset(18, 18, 12, 16);
                ov.spacing = 6f;
                ov.childControlWidth = true;
                ov.childControlHeight = true;
                ov.childForceExpandWidth = true;
                ov.childForceExpandHeight = false;

                RectTransform top = UIStyle.CreateHorizontalRow("Top", optPlate.transform, 10f, false);
                Text lbl = UIStyle.CreateText("Lbl", top, opt.label.ToUpperInvariant(), 21, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true, outline: true);
                lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                UIStyle.CreatePillBadge("Pct", top, $"{pct}%", UIStyle.SurfaceInset, oddsCol, 18, 86f, 38f, useMono: true);

                UIStyle.CreateText("Desc", optPlate.transform, opt.description, 16, UIStyle.TextSecondary);
                UIStyle.CreateProgressBar("OddsBar", optPlate.transform, opt.successChance, oddsCol, 10f);
            }
        }
    }
}
