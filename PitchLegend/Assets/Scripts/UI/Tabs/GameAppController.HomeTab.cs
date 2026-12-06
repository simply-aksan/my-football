using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;

namespace PitchLegend.UI
{
    public partial class GameAppController : MonoBehaviour
    {
        // =====================================================================
        // v6.0 CAREER CENTRAL HUB: SCOUTING TRIAL, MATCHDAY STAGE, SMART MULTI-SIM,
        // LOAN/NT STATUS BENTO & REACTIVE SOCIAL MEDIA CAROUSEL
        // =====================================================================
        private void BuildEditorialHome(Transform content, CareerSaveData s)
        {
            MatchContext nextMatch = _engine.PrepareCurrentWeekMatch();
            int maxWk = Mathf.Max(18, s.maxLeagueWeeks);

            // #3 Editorial Broadcast Header + #1/#3 Compact Weekly Calendar Strip
            UIStyle.CreateEditorialPageHeader(content, s.manager.isActive ? "Touchline Central" : "Career Central",
                nextMatch != null && nextMatch.isScoutingTrialMatch ? "SCOUTING TRIAL" : "MATCHDAY",
                $"S{s.seasonNumber} • WK {s.currentWeek}/{maxWk}");

            if (!s.awaitingTrialMatch)
            {
                RectTransform wkStrip = UIStyle.CreateHorizontalRow("WeekCalendarStrip", content, 6f, true);
                int startWk = Mathf.Max(1, s.currentWeek - 3);
                if (startWk + 6 > maxWk) startWk = Mathf.Max(1, maxWk - 6);
                for (int w = startWk; w < startWk + 7 && w <= maxWk; w++)
                {
                    bool isCur = w == s.currentWeek;
                    bool isPast = w < s.currentWeek;
                    Image chip = UIStyle.CreatePanel($"Wk_{w}", wkStrip, isCur ? UIStyle.AccentEmerald : UIStyle.SurfaceCard, true);
                    if (!isCur)
                    {
                        Sprite chSp = UIStyle.LoadUISprite("card_hairline");
                        if (chSp != null) { chip.sprite = chSp; chip.type = Image.Type.Sliced; chip.color = Color.white; }
                    }
                    LayoutElement wle = chip.gameObject.AddComponent<LayoutElement>();
                    wle.minWidth = 0f; wle.preferredWidth = 0f; wle.flexibleWidth = 1f;
                    wle.minHeight = 54f; wle.preferredHeight = 54f; wle.flexibleHeight = 0f;

                    VerticalLayoutGroup wv = chip.gameObject.AddComponent<VerticalLayoutGroup>();
                    wv.padding = new RectOffset(4, 4, 6, 6);
                    wv.spacing = 1f;
                    wv.childAlignment = TextAnchor.MiddleCenter;
                    wv.childControlWidth = true;
                    wv.childControlHeight = true;
                    wv.childForceExpandHeight = false;

                    UIStyle.CreateText("L", chip.transform, "WK", 12, isCur ? UIStyle.InkDark : UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                    UIStyle.CreateText("N", chip.transform, w.ToString(), 18, isCur ? UIStyle.InkDark : (isPast ? UIStyle.TextSecondary : UIStyle.TextPrimary), TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                }
            }

            if (nextMatch != null)
            {
                LeagueConfig uLg = _engine.GetUserLeague();
                CompetitionType cType = nextMatch.fixture != null ? nextMatch.fixture.competition : CompetitionType.League;
                string heroBg = nextMatch.isScoutingTrialMatch
                    ? "evt_scouting_trial"
                    : (nextMatch.isRivalryMatch
                        ? "evt_fan_ultras"
                        : UIStyle.GetRegionalStadiumBackdropKey(uLg, cType, nextMatch.isWorldCupMatch || nextMatch.isInternationalMatch));
                Transform hero = UIStyle.CreateIllustratedCard("MatchdayHero", content, heroBg, out _, pad: 22, spacing: 12f, scrimAlpha: 0.62f);

                RectTransform calTop = UIStyle.CreateHorizontalRow("CalTop", hero, 10f, false);
                string calDay = nextMatch.isScoutingTrialMatch
                    ? "CAREER KICKOFF  •  GLOBAL SCOUTING TRIAL"
                    : (s.currentWeek <= s.maxLeagueWeeks ? $"WEEK {s.currentWeek}/{s.maxLeagueWeeks}  •  {nextMatch.competitionTitle}" : nextMatch.competitionTitle);
                Color eyeCol = (nextMatch.isWorldCupMatch || nextMatch.isInternationalMatch || nextMatch.isRivalryMatch || nextMatch.isScoutingTrialMatch)
                    ? UIStyle.AccentGold
                    : UIStyle.AccentCyanFocus;
                Text calTxt = UIStyle.CreateText("CalHdr", calTop, calDay.ToUpperInvariant(), 16, eyeCol, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true, dropShadow: true, outline: true);
                calTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                if (!s.manager.isActive)
                {
                    bool lowHp = !_mod.unlimitedStamina && s.stamina < 48f;
                    string fitLbl = _mod.unlimitedStamina ? "HP ∞" : (lowHp ? $"RISK {Mathf.RoundToInt(s.stamina)}%" : $"HP {Mathf.RoundToInt(s.stamina)}%");
                    UIStyle.CreatePillBadge("FitPill", calTop, fitLbl, lowHp ? UIStyle.DangerSurface : UIStyle.AccentEmerald, lowHp ? UIStyle.DangerText : UIStyle.InkDark, 13, 0f, 32f, useMono: true);
                }

                // DRAMATIC SYMMETRIC TV BROADCAST VS STAGE
                RectTransform vsStage = UIStyle.CreateHorizontalRow("VsStage", hero, 10f, false);

                // Home Column
                RectTransform homeCol = UIStyle.CreateRect("HomeCol", vsStage);
                homeCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup hv = homeCol.gameObject.AddComponent<VerticalLayoutGroup>();
                hv.spacing = 6f;
                hv.childAlignment = TextAnchor.MiddleCenter;
                hv.childControlWidth = true;
                hv.childControlHeight = true;
                hv.childForceExpandWidth = false;
                if (nextMatch.isWorldCupMatch || nextMatch.isInternationalMatch)
                {
                    string hNat = nextMatch.HomeName.Replace(" NT", "").Replace(" U-23", "");
                    UIStyle.CreateFlagIcon("HFlag", homeCol, hNat, 104f, 70f);
                }
                else if (nextMatch.isScoutingTrialMatch)
                {
                    UIStyle.CreateFlagIcon("HFlag", homeCol, s.nationality, 104f, 70f);
                }
                else UIStyle.CreateClubCrest("HCrest", homeCol, nextMatch.homeClub, 106f, s.GetClubTier(nextMatch.fixture.homeClubId));
                UIStyle.CreateText("HomeBig", homeCol, nextMatch.HomeName.ToUpperInvariant(), 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true, outline: true);
                UIStyle.CreatePillBadge("HOvr", homeCol, $"OVR {nextMatch.homeRating}", UIStyle.SurfaceInset, UIStyle.AccentGold, 14, 96f, 28f, useMono: true);

                // Center VS Emblem
                RectTransform vsWrap = UIStyle.CreateRect("VsWrap", vsStage);
                LayoutElement vsLe = vsWrap.gameObject.AddComponent<LayoutElement>();
                vsLe.minWidth = 90f; vsLe.preferredWidth = 90f;
                vsLe.minHeight = 90f; vsLe.preferredHeight = 90f;
                Image vsImg = vsWrap.gameObject.AddComponent<Image>();
                Sprite vsSp = UIStyle.LoadUISprite("game_vs_badge");
                if (vsSp != null) vsImg.sprite = vsSp;
                else { vsImg.sprite = UIStyle.CircleSprite; vsImg.color = UIStyle.PrestigeSurface; }
                vsImg.preserveAspect = true;
                vsImg.raycastTarget = false;
                Text vsTxt = UIStyle.CreateText("VsTxt", vsWrap, "VS", 26, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                UIStyle.StretchFill(vsTxt.rectTransform);

                // Away Column
                RectTransform awayCol = UIStyle.CreateRect("AwayCol", vsStage);
                awayCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup av = awayCol.gameObject.AddComponent<VerticalLayoutGroup>();
                av.spacing = 6f;
                av.childAlignment = TextAnchor.MiddleCenter;
                awayCol.GetComponent<VerticalLayoutGroup>().childControlWidth = true;
                awayCol.GetComponent<VerticalLayoutGroup>().childControlHeight = true;
                awayCol.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
                if (nextMatch.isWorldCupMatch || nextMatch.isInternationalMatch)
                {
                    string aNat = nextMatch.AwayName.Replace(" NT", "").Replace(" U-23", "");
                    UIStyle.CreateFlagIcon("AFlag", awayCol, aNat, 104f, 70f);
                }
                else if (nextMatch.isScoutingTrialMatch)
                {
                    UIStyle.CreateIcon("AScout", awayCol, "star", UIStyle.AccentGold, 82f);
                }
                else UIStyle.CreateClubCrest("ACrest", awayCol, nextMatch.awayClub, 106f, s.GetClubTier(nextMatch.fixture.awayClubId));
                UIStyle.CreateText("AwayBig", awayCol, nextMatch.AwayName.ToUpperInvariant(), 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, dropShadow: true, outline: true);
                UIStyle.CreatePillBadge("AOvr", awayCol, $"OVR {nextMatch.awayRating}", UIStyle.SurfaceInset, UIStyle.AccentSky, 14, 96f, 28f, useMono: true);

                string roleLine;
                if (nextMatch.isScoutingTrialMatch)
                    roleLine = "AUDITION BEFORE 202 CLUB SCOUTS — HIGH RATING UNLOCKS ACADEMY LOAN OFFERS!";
                else if (nextMatch.isManagerMatch)
                    roleLine = $"HEAD COACH ({s.manager.tactic.ToString().ToUpperInvariant()})  •  TOUCHLINE CONTROL";
                else if (nextMatch.userInjured)
                    roleLine = $"SIDELINED ({s.injuryWeeksRemaining}w INJURY) — VISIT MEDICAL OFFICE";
                else if (nextMatch.userIsStarter)
                    roleLine = $"STARTING XI ({s.position})  •  {(nextMatch.isRivalryMatch ? nextMatch.rivalryLabel : (s.international.isCaptain && nextMatch.isInternationalMatch ? "NATIONAL TEAM CAPTAIN (C)" : "READY FOR KICKOFF"))}";
                else
                    roleLine = "IMPACT SUPER-SUB (60')  •  PROVE YOUR WORTH OR REQUEST LOAN";

                UIStyle.CreateText("Role", hero, roleLine, 15, nextMatch.userInjured ? UIStyle.DangerText : UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true, outline: true);

                // KICKOFF CTA + FAST SIM
                RectTransform ctaRow = UIStyle.CreateHorizontalRow("CtaRow", hero, 12f, false);
                string playLbl = nextMatch.isScoutingTrialMatch ? "PLAY 2D TRIAL" : (nextMatch.isManagerMatch ? "KICKOFF — DIRECT 2D" : "KICKOFF — PLAY 2D");
                Button playBtn = UIStyle.CreatePrimaryButton("PlayBtn", ctaRow, playLbl, () =>
                {
                    UISoundFX.PlayWhistle();
                    StartLiveMatch(nextMatch);
                }, 86f, iconKey: "ball", addSheen: true);
                UIStyle.EnsureLayoutElement(playBtn).flexibleWidth = 1f;
                PulseGlow pg = playBtn.gameObject.AddComponent<PulseGlow>();
                pg.Speed = 2.6f;
                pg.ScaleAmp = 0.014f;

                Button simBtn = UIStyle.CreatePrestigeButton("SimBtn", ctaRow, "FAST SIM", () =>
                {
                    UISoundFX.PlayConfirm();
                    MatchSimulator sim = new MatchSimulator(nextMatch, s, _mod);
                    MatchOutcome outcome = sim.FastSimRemaining();
                    _engine.CompleteMatchAndAdvanceWeek(outcome);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    _socialCarouselIndex = 0;
                    bool showPostMatch = !_engine.Save.seasonEndedWaitingSummary && !_engine.Save.isRetired;
                    RefreshCareerHub(suppressAutoModals: showPostMatch);
                    if (showPostMatch) ShowPostMatchModal(outcome);
                }, 86f);
                simBtn.GetComponent<LayoutElement>().minWidth = 205f;
                simBtn.GetComponent<LayoutElement>().preferredWidth = 205f;
            }
            else
            {
                UIStyle.CreateCard("OffWeek", content, out _, 22, 12f, elevated: true);
                Transform ow = content.Find("OffWeek");
                UIStyle.CreateEyebrow(ow, $"CALENDAR  •  OPEN WEEK {s.currentWeek}/{s.maxLeagueWeeks}", UIStyle.AccentCyanFocus, TextAnchor.MiddleCenter);
                UIStyle.CreateText("Msg", ow,
                    s.currentWeek >= 31
                        ? "Your domestic league round has concluded — waiting on 20-club European leagues before Continental Cups & Gala."
                        : "Open week on your domestic schedule — train, visit Barber Studio, or advance calendar.",
                    19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
                RectTransform offRow = UIStyle.CreateHorizontalRow("OffRow", ow, 10f);
                UIStyle.CreatePrimaryButton("FastFwdBtn", offRow, "FAST-FORWARD TO NEXT MATCH / GALA", () =>
                {
                    int skipped = _engine.FastForwardRemainingOffWeeks();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowToast(skipped > 0 ? $"Fast-forwarded {skipped} open week(s)!" : "Calendar ready!");
                    RefreshCareerHub();
                }, 70f, iconKey: "bolt");
                Button oneWk = UIStyle.CreateSecondaryButton("AdvBtn", offRow, "+1 WEEK", () =>
                {
                    _engine.AdvanceWeekWithoutMatch();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    RefreshCareerHub();
                }, 70f);
                oneWk.GetComponent<LayoutElement>().minWidth = 170f;
                oneWk.GetComponent<LayoutElement>().preferredWidth = 170f;
            }

            // SMART CALENDAR MULTI-SIM BAR (Auto-stops on Derbies, Cups, International Call-Ups, Transfer Bids & Drama!)
            if (!s.awaitingTrialMatch && !s.awaitingOpeningClubChoice && !s.seasonEndedWaitingSummary)
            {
                RectTransform multiSimRow = UIStyle.CreateHorizontalRow("SmartSimBar", content, 10f);
                UIStyle.CreateSecondaryButton("SimMonth", multiSimRow, "SIM NEXT MONTH (4W)", () => RunSmartSimFromHub(4), 56f, iconKey: "bolt");
                UIStyle.CreateSecondaryButton("SimBig", multiSimRow, "SIM TO BIG MATCH", () => RunSmartSimFromHub(12), 56f, iconKey: "trophy");
            }

            BuildCentralTasksStack(content, s, nextMatch);
            BuildTwoColumnBentoRow(content, s);
            BuildSocialCarouselAndTimeline(content, s);
        }

        private void RunSmartSimFromHub(int maxWeeks)
        {
            UISoundFX.PlayConfirm();
            SmartSimReport rep = _engine.SimulateUntilNextStop(maxWeeks);
            ConfigAndSaveService.SaveCareer(_engine.Save);
            _socialCarouselIndex = 0;
            ShowToast($"Simulated {rep.weeksSimulated}w • {rep.stopReason}", 3.4f);
            RefreshCareerHub();
        }

        private void BuildCentralTasksStack(Transform content, CareerSaveData s, MatchContext nextMatch)
        {
            RectTransform taskWrap = UIStyle.CreateRect("TasksSection", content);
            VerticalLayoutGroup tv = taskWrap.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.spacing = 8f;
            tv.childControlWidth = true;
            tv.childControlHeight = true;
            tv.childForceExpandHeight = false;

            int taskCount = 0;
            UIStyle.CreateBroadcastSectionHeader(taskWrap, "ACTIVE CAREER MISSIONS & ALERTS", UIStyle.AccentCyanFocus);

            if (!s.manager.isActive && s.awaitingOpeningClubChoice && s.openingOffers != null && s.openingOffers.Count > 0)
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskOpenOffers", taskWrap, $"Review {s.openingOffers.Count} Opening Club Contract Offers!", "SIGN CLUB", true, ShowOpeningClubOffersModal, iconKey: "club");
            }

            if (!s.manager.isActive && s.loan != null && s.loan.isOnLoan && s.loan.loanToBuyOffered)
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskLoanBuy", taskWrap, $"Loan-to-Buy Option Triggered by {s.loan.loanClubName} (${FormatCompactNumber(s.loan.buyoutFee)})!", "PERMANENT", true,
                    () => { _clubSubTab = ClubSubTab.ContractTarget; SwitchCareerTab(CareerTab.Club); }, iconKey: "star");
            }

            if (!s.manager.isActive && s.pendingPopupEvent != null && s.pendingPopupEvent.active)
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskStory", taskWrap, $"Story Event: {s.pendingPopupEvent.headline}", "DECISION", true, ShowStoryEventPopupModal, iconKey: "star");
            }

            if (!s.manager.isActive && s.activeDilemma != null && s.activeDilemma.active)
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskDil", taskWrap, $"{s.activeDilemma.source}: {s.activeDilemma.headline}", "RESPOND", taskCount == 1, ShowDilemmaModal, iconKey: "bolt");
            }

            if (!s.manager.isActive && s.transferOffers != null && s.transferOffers.Count > 0)
            {
                TransferOffer topBid = s.transferOffers[0];
                ClubConfig bidClub = _world.GetClub(topBid.clubId);
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskOffer", taskWrap, $"Bid from {topBid.clubName} (Fee ${FormatCompactNumber(topBid.transferFee)} • ${FormatCompactNumber(topBid.weeklySalary)}/wk)", "TRANSFER ROOM", true,
                    () => { _clubSubTab = ClubSubTab.ContractTarget; SwitchCareerTab(CareerTab.Club); }, crestClub: bidClub);
            }

            if (!s.manager.isActive && s.injuryWeeksRemaining > 0 && !_mod.noInjuries)
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskInj", taskWrap, $"Medical Rehab Required ({s.injuryWeeksRemaining}w Sidelined)", "CLINIC", false,
                    () => { _shopSubTab = ShopSubTab.Medical; SwitchCareerTab(CareerTab.Shop); }, iconKey: "heart");
            }

            int sessionsLeft = s.manager.isActive ? s.manager.squadSessionsLeftThisWeek : s.trainingSessionsLeftThisWeek;
            if (sessionsLeft > 0 && !s.awaitingTrialMatch)
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskTrain", taskWrap,
                    s.manager.isActive ? "Weekly Squad Tactical Session Available" : $"{sessionsLeft} Weekly Training Drill(s) Available",
                    $"{sessionsLeft} LEFT", taskCount == 1, () => SwitchCareerTab(CareerTab.Train), iconKey: "train");
            }

            if (!s.manager.isActive && nextMatch != null && nextMatch.matchObjectives != null && nextMatch.matchObjectives.Count > 0)
            {
                taskCount++;
                string objPreview = nextMatch.matchObjectives[0].description;
                UIStyle.CreateFocusTaskRow("TaskObj", taskWrap, $"Match Objectives: {objPreview}", $"{nextMatch.matchObjectives.Count} TARGETS", false,
                    () => ShowMatchObjectivesModal(nextMatch), iconKey: "trophy");
            }

            if (!s.manager.isActive && !s.awaitingTrialMatch && (s.targetClub == null || string.IsNullOrEmpty(s.targetClub.clubId)))
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskDream", taskWrap, "Select a Dream Target Club Across 11 Real Leagues", "SET TARGET", false, ShowTargetClubPickerModal, iconKey: "club");
            }
        }

        private void BuildTwoColumnBentoRow(Transform content, CareerSaveData s)
        {
            RectTransform bentoRow = UIStyle.CreateHorizontalRow("BentoRow", content, 12f, true);
            bentoRow.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;

            UIStyle.CreateRarityCard("LeftBento", bentoRow, s.manager.isActive ? UIStyle.AccentPurple : UIStyle.AccentGold, out _, 18, 10f);
            Transform left = bentoRow.Find("LeftBento");
            LayoutElement lLe = UIStyle.EnsureLayoutElement(left);
            lLe.minWidth = 0f; lLe.preferredWidth = 0f; lLe.flexibleWidth = 1f;

            if (s.manager.isActive)
            {
                UIStyle.CreateEyebrow(left, "CLUB CONFIDENCE", UIStyle.AccentPurple);
                AddEditorialMetricBar(left, "star", "Board", $"{Mathf.RoundToInt(s.manager.boardConfidence)}%", s.manager.boardConfidence / 100f, UIStyle.AccentSky);
                AddEditorialMetricBar(left, "bolt", "Morale", $"{Mathf.RoundToInt(s.manager.squadMorale)}%", s.manager.squadMorale / 100f, UIStyle.AccentEmerald);
            }
            else
            {
                SquadMember me = FindUserInActiveSquad(s);
                int delta = me != null ? me.formDelta : 0;
                string arrow = delta > 0 ? $"▲+{delta}" : (delta < 0 ? $"▼{delta}" : "STEADY");
                Color dCol = delta > 0 ? UIStyle.AccentEmerald : (delta < 0 ? UIStyle.DangerText : UIStyle.AccentGold);

                RectTransform ovrTop = UIStyle.CreateHorizontalRow("OvrTop", left, 10f, false);
                UIStyle.CreateOvrShield("BentoSh", ovrTop, s.GetOverall() + delta, s.position.ToString(), 68f, 78f);
                RectTransform ovCol = UIStyle.CreateRect("OvCol", ovrTop);
                ovCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup ovv = ovCol.gameObject.AddComponent<VerticalLayoutGroup>();
                ovv.spacing = 3f;
                UIStyle.CreateEyebrow(ovCol, $"VAL ${FormatCompactNumber(s.marketValue)}", UIStyle.AccentGold);
                UIStyle.CreateText("FormDelta", ovCol, arrow, 20, dCol, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true, dropShadow: true, outline: true);

                AddCompactBar(left, "Trust", $"{Mathf.RoundToInt(s.coachTrust)}%", s.coachTrust / 100f, UIStyle.AccentSky);
                AddCompactBar(left, "Morale", $"{Mathf.RoundToInt(s.morale)}%", s.morale / 100f, UIStyle.AccentEmerald);
                bool inf = _mod.unlimitedStamina;
                AddCompactBar(left, "Fitness", inf ? "100%" : $"{Mathf.RoundToInt(s.stamina)}%", inf ? 1f : s.stamina / 100f, (!inf && s.stamina < 45f) ? UIStyle.AccentDanger : UIStyle.AccentEmerald);
            }

            UIStyle.CreateRarityCard("RightBento", bentoRow, UIStyle.AccentEmerald, out _, 18, 10f);
            Transform right = bentoRow.Find("RightBento");
            LayoutElement rLe = UIStyle.EnsureLayoutElement(right);
            rLe.minWidth = 0f; rLe.preferredWidth = 0f; rLe.flexibleWidth = 1f;

            if (s.manager.isActive)
            {
                UIStyle.CreateEyebrow(right, "SEASON RECORD", UIStyle.AccentGold);
                RectTransform r1 = UIStyle.CreateHorizontalRow("MR1", right, 6f);
                AddCleanStatColumn(r1, "WINS", s.manager.seasonWins.ToString(), UIStyle.AccentEmerald);
                AddCleanStatColumn(r1, "DRAWS", s.manager.seasonDraws.ToString(), UIStyle.TextPrimary);
                RectTransform r2 = UIStyle.CreateHorizontalRow("MR2", right, 6f);
                AddCleanStatColumn(r2, "LOSSES", s.manager.seasonLosses.ToString(), UIStyle.AccentDanger);
                AddCleanStatColumn(r2, "HONORS", s.manager.managerTrophies.ToString(), UIStyle.AccentGold);
            }
            else
            {
                LeagueConfig uLg = _engine.GetUserLeague();
                string coeffTag = uLg != null ? $"x{uLg.leagueCoefficient:0.0}" : "x1.0";
                UIStyle.CreateEyebrow(right, $"S{s.seasonNumber} STATS ({coeffTag} COEFF)", UIStyle.AccentEmerald);
                RectTransform r1 = UIStyle.CreateHorizontalRow("PR1", right, 6f);
                AddCleanStatColumn(r1, "APPS", s.currentSeasonStats.appearances.ToString(), UIStyle.TextPrimary);
                AddCleanStatColumn(r1, "GOALS", s.currentSeasonStats.goals.ToString(), UIStyle.AccentEmerald);
                RectTransform r2 = UIStyle.CreateHorizontalRow("PR2", right, 6f);
                AddCleanStatColumn(r2, "ASSISTS", s.currentSeasonStats.assists.ToString(), UIStyle.AccentSky);
                AddCleanStatColumn(r2, "AVG RTG", s.currentSeasonStats.appearances > 0 ? s.currentSeasonStats.AverageRating.ToString("0.00") : "—", UIStyle.AccentGold);
                UIStyle.CreateDivider(right, 1f);

                string ntBadge = s.international.calledUp
                    ? (s.international.isCaptain ? $"NT CAPTAIN ({s.international.caps}c)" : (s.international.isWonderkidSeniorFastTrack ? $"WONDERKID NT ({s.international.caps}c)" : $"SENIOR NT ({s.international.caps}c)"))
                    : (s.international.calledUpYouth ? $"U-23 NT ({s.international.youthCaps}c)" : "NT UNCALLED");
                UIStyle.CreateText("FameLine", right, $"{ntBadge}  •  Fame {FormatCompactNumber(s.fans)}", 14, UIStyle.Hex("#CBD5E1"), TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            }
        }

        private SquadMember FindUserInActiveSquad(CareerSaveData s)
        {
            List<SquadMember> sq = _engine.GetClubSquad(s.ActiveClubId);
            for (int i = 0; i < sq.Count; i++) if (sq[i].isUser) return sq[i];
            return null;
        }

        private void AddCompactBar(Transform parent, string label, string val, float norm, Color col)
        {
            RectTransform r = UIStyle.CreateHorizontalRow($"CB_{label}", parent, 6f, false);
            Text l = UIStyle.CreateText("L", r, label, 15, UIStyle.TextSecondary);
            l.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UIStyle.CreateText("V", r, val, 15, col, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            UIStyle.CreateSmoothProgressBar($"Bar_{label}", parent, norm, col, 7f);
        }

        private void BuildSocialCarouselAndTimeline(Transform content, CareerSaveData s)
        {
            RectTransform feedToggle = UIStyle.CreateHorizontalRow("FeedToggle", content, 10f);
            UIStyle.CreateButton("FT_Soc", feedToggle, $"FC SOCIAL MEDIA ({s.socialFeed.Count})",
                _homeFeedTab == HomeFeedTab.Social ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                _homeFeedTab == HomeFeedTab.Social ? UIStyle.AccentCyanFocus : UIStyle.TextMuted, 16,
                () => { _homeFeedTab = HomeFeedTab.Social; RefreshCareerHub(); }, 48f);
            UIStyle.CreateButton("FT_Time", feedToggle, $"CAREER LOG ({s.newsFeed.Count})",
                _homeFeedTab == HomeFeedTab.Timeline ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                _homeFeedTab == HomeFeedTab.Timeline ? UIStyle.AccentCyanFocus : UIStyle.TextMuted, 16,
                () => { _homeFeedTab = HomeFeedTab.Timeline; RefreshCareerHub(); }, 48f);

            if (_homeFeedTab == HomeFeedTab.Social && s.socialFeed != null && s.socialFeed.Count > 0)
            {
                int cap = Mathf.Min(15, s.socialFeed.Count);
                _socialCarouselIndex = Mathf.Clamp(_socialCarouselIndex, 0, cap - 1);
                SocialPost feat = s.socialFeed[_socialCarouselIndex];
                Color badgeCol = string.IsNullOrEmpty(feat.accentHex) ? UIStyle.AccentCyanFocus : UIStyle.Hex(feat.accentHex);

                UIStyle.CreateCard("SocialFeatureCard", content, out _, 18, 12f, elevated: true);
                Transform sc = content.Find("SocialFeatureCard");

                RectTransform sTop = UIStyle.CreateHorizontalRow("STop", sc, 10f, false);
                UIStyle.CreatePillBadge("SrcTag", sTop, feat.tag ?? "NEWS", new Color(badgeCol.r * 0.3f, badgeCol.g * 0.3f, badgeCol.b * 0.3f, 0.95f), badgeCol, 13, 0f, 30f, useMono: true);
                Text auth = UIStyle.CreateText("Auth", sTop, $"{feat.authorName}  {feat.handle}", 18, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                auth.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                UIStyle.CreateText("Wk", sTop, $"S{feat.season} W{feat.week}", 14, UIStyle.TextMuted, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

                string artKey = !string.IsNullOrEmpty(feat.artKey) ? feat.artKey : "bg_stadium_hero";
                RectTransform photoWrap = UIStyle.CreateRect("SocialPhoto", sc);
                LayoutElement phLe = photoWrap.gameObject.AddComponent<LayoutElement>();
                phLe.minHeight = 250f;
                phLe.preferredHeight = 250f;

                Image maskImg = UIStyle.CreatePanel("Mask", photoWrap, Color.white, true);
                maskImg.sprite = UIStyle.FlatRoundedSprite;
                UIStyle.StretchFill(maskImg.rectTransform);
                Mask m = maskImg.gameObject.AddComponent<Mask>();
                m.showMaskGraphic = false;

                Sprite sp = UIStyle.LoadArtSprite(artKey);
                Image artImg = UIStyle.CreatePanel("PhotoArt", maskImg.transform, sp != null ? Color.white : UIStyle.SurfaceInset, false);
                if (sp != null) artImg.sprite = sp;
                UIStyle.StretchFill(artImg.rectTransform);

                UIStyle.CreateText("Body", sc, feat.body, 18, UIStyle.TextPrimary);

                RectTransform engRow = UIStyle.CreateHorizontalRow("EngRow", sc, 8f, false);
                int comments = feat.commentsCount > 0 ? feat.commentsCount : Mathf.Max(14, feat.likes / 18);
                Text metrics = UIStyle.CreateText("Metrics", engRow, $"♡ {FormatCompactNumber(feat.likes)}   •   {FormatCompactNumber(comments)} REPLIES", 16, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
                metrics.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                Button cmBtn = UIStyle.CreateSecondaryButton("ShowCm", engRow, "+ Show Comments", () => ShowSocialCommentsModal(feat), 46f);
                cmBtn.GetComponent<LayoutElement>().minWidth = 200f;

                if (cap > 1)
                {
                    RectTransform navRow = UIStyle.CreateHorizontalRow("CarNav", sc, 10f, false);
                    Button pBtn = UIStyle.CreateSecondaryButton("PrevPost", navRow, "< Newer", () =>
                    {
                        _socialCarouselIndex = (_socialCarouselIndex - 1 + cap) % cap;
                        RefreshCareerHub();
                    }, 46f);
                    pBtn.GetComponent<LayoutElement>().minWidth = 130f;

                    Text dots = UIStyle.CreateText("Dots", navRow, $"Post {_socialCarouselIndex + 1} of {cap}", 15, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                    dots.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                    Button nBtn = UIStyle.CreateSecondaryButton("NextPost", navRow, "Older >", () =>
                    {
                        _socialCarouselIndex = (_socialCarouselIndex + 1) % cap;
                        RefreshCareerHub();
                    }, 46f);
                    nBtn.GetComponent<LayoutElement>().minWidth = 130f;
                }
            }
            else
            {
                int maxItems = Mathf.Min(12, s.newsFeed.Count);
                for (int i = 0; i < maxItems; i++)
                {
                    NewsItem item = s.newsFeed[i];
                    Color stripe = UIStyle.BorderHairline;
                    string up = item.headline.ToUpperInvariant();
                    if (up.Contains("WORLD CUP") || up.Contains("BALLON") || up.Contains("TRANSFER") || up.Contains("AWARD") || up.Contains("GALA") || up.Contains("WONDERKID")) stripe = UIStyle.AccentGold;
                    else if (up.Contains("SIGNED") || up.Contains("CONTRACT") || up.Contains("LOAN") || up.Contains("MANAGER") || up.Contains("OBJECTIVES")) stripe = UIStyle.AccentEmerald;
                    else if (up.Contains("INJURY") || up.Contains("KNOCK") || up.Contains("EXPIRED")) stripe = UIStyle.AccentDanger;

                    UIStyle.CreateAccentTimelineCard($"TL_{i}", content, stripe, $"S{item.season} W{item.week}", item.headline, item.body);
                }
            }
        }

        private void AddEditorialMetricBar(Transform parent, string iconKey, string label, string value, float norm, Color col)
        {
            RectTransform top = UIStyle.CreateHorizontalRow($"MB_{label}", parent, 8f, false);
            UIStyle.CreateIcon("Ic", top, iconKey, col, 20f);
            Text l = UIStyle.CreateText("L", top, label, 18, UIStyle.TextSecondary, TextAnchor.MiddleLeft);
            l.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UIStyle.CreateText("V", top, value, 19, col, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            UIStyle.CreateSmoothProgressBar($"Bar_{label}", parent, norm, col, 10f);
        }

        private void AddCleanStatColumn(Transform row, string label, string value, Color valueColor)
        {
            RectTransform col = UIStyle.CreateRect($"SC_{label}", row);
            VerticalLayoutGroup v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 3f;
            v.childControlWidth = true;
            v.childControlHeight = true;
            UIStyle.CreateText("V", col, value, 32, valueColor, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true, outline: true);
            UIStyle.CreateEyebrow(col, label, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
        }
    }
}
