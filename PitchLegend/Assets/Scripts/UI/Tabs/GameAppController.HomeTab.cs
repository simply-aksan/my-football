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
        // FC 26 / FC 27 CAREER CENTRAL HUB (MATCHDAY LOCKUP + CYAN FOCUS TASKS
        // + 2-COLUMN BENTO PILLARS + VISUAL ILLUSTRATED SOCIAL CAROUSEL)
        // =====================================================================
        private void BuildEditorialHome(Transform content, CareerSaveData s)
        {
            MatchContext nextMatch = _engine.PrepareCurrentWeekMatch();

            // 1. FC 26/27 MATCHDAY BROADCAST LOCKUP
            if (nextMatch != null)
            {
                string heroBg = nextMatch.isWorldCupMatch
                    ? "bg_stadium_hero"
                    : (nextMatch.isRivalryMatch ? "evt_fan_ultras" : "bg_matchday_tunnel");
                Transform hero = UIStyle.CreateIllustratedCard("MatchdayHero", content, heroBg, out _, pad: 22, spacing: 12f, scrimAlpha: 0.66f);

                // Bold FC 26 Calendar Header + Sharpness / Reinjury Badge
                RectTransform calTop = UIStyle.CreateHorizontalRow("CalTop", hero, 10f, false);
                string calDay = s.currentWeek <= 18 ? $"SATURDAY, MATCHDAY {s.currentWeek}" : "CUP KNOCKOUT NIGHT";
                Text calTxt = UIStyle.CreateText("CalHdr", calTop, calDay, 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true);
                calTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                if (!s.manager.isActive)
                {
                    bool lowHp = !_mod.unlimitedStamina && s.stamina < 48f;
                    string fitLbl = _mod.unlimitedStamina ? "FITNESS: ∞" : (lowHp ? $"REINJURY RISK ({Mathf.RoundToInt(s.stamina)}%)" : $"FITNESS {Mathf.RoundToInt(s.stamina)}%");
                    UIStyle.CreatePillBadge("FitPill", calTop, fitLbl, lowHp ? UIStyle.DangerSurface : new Color(0.05f, 0.22f, 0.18f, 0.9f), lowHp ? UIStyle.DangerText : UIStyle.AccentEmerald, 13, 0f, 30f, useMono: true);
                }

                Color eyeCol = (nextMatch.isWorldCupMatch || nextMatch.isRivalryMatch) ? UIStyle.AccentGold : UIStyle.AccentCyanFocus;
                UIStyle.CreateEyebrow(hero, nextMatch.competitionTitle, eyeCol);
                UIStyle.CreateDivider(hero, 1f);

                // Authentic FC 26 Side-by-Side Crests + Vertical Rule + Stacked Bold Club Names!
                RectTransform lockup = UIStyle.CreateHorizontalRow("FCLockup", hero, 16f, false);
                if (nextMatch.isWorldCupMatch)
                {
                    UIStyle.CreateFlagIcon("HFlag", lockup, s.worldCup.userNation, 74f, 50f);
                    UIStyle.CreateFlagIcon("AFlag", lockup, s.worldCup.currentOpponentNation, 74f, 50f);
                }
                else
                {
                    UIStyle.CreateClubCrest("HCrest", lockup, nextMatch.homeClub, 76f, s.GetClubTier(nextMatch.fixture.homeClubId));
                    Image vRule = UIStyle.CreatePanel("VRule", lockup, UIStyle.BorderHairline, false);
                    LayoutElement vrLe = vRule.gameObject.AddComponent<LayoutElement>();
                    vrLe.minWidth = 2f; vrLe.preferredWidth = 2f; vrLe.minHeight = 66f; vrLe.preferredHeight = 66f;
                    UIStyle.CreateClubCrest("ACrest", lockup, nextMatch.awayClub, 76f, s.GetClubTier(nextMatch.fixture.awayClubId));
                }

                RectTransform namesStack = UIStyle.CreateRect("NamesStack", lockup);
                namesStack.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup nsv = namesStack.gameObject.AddComponent<VerticalLayoutGroup>();
                nsv.spacing = 3f;
                UIStyle.CreateText("HomeBig", namesStack, nextMatch.HomeName.ToUpperInvariant(), 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true);
                UIStyle.CreateText("AwayBig", namesStack, nextMatch.AwayName.ToUpperInvariant(), 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true);

                string roleLine = nextMatch.isManagerMatch
                    ? $"Tactic: {s.manager.tactic}  •  OVR {nextMatch.homeRating} vs {nextMatch.awayRating}"
                    : (nextMatch.userInjured ? $"SIDELINED ({s.injuryWeeksRemaining}w Injury) — Visit Medical Office"
                    : (nextMatch.userIsStarter ? $"STARTING XI ({s.position})  •  Team OVR {nextMatch.homeRating} vs {nextMatch.awayRating}" : $"IMPACT SUB (60')  •  Team OVR {nextMatch.homeRating} vs {nextMatch.awayRating}"));
                UIStyle.CreateText("Role", hero, roleLine, 16, nextMatch.userInjured ? UIStyle.DangerText : UIStyle.TextSecondary, useMono: true);

                RectTransform ctaRow = UIStyle.CreateHorizontalRow("CtaRow", hero, 12f, false);
                Button playBtn = UIStyle.CreatePrimaryButton("PlayBtn", ctaRow, nextMatch.isManagerMatch ? "DIRECT 2D MATCH" : "PLAY 2D MATCH", () => StartLiveMatch(nextMatch), 74f, iconKey: "ball");
                playBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                Button simBtn = UIStyle.CreateSecondaryButton("SimBtn", ctaRow, "FAST SIM", () =>
                {
                    MatchSimulator sim = new MatchSimulator(nextMatch, s, _mod);
                    MatchOutcome outcome = sim.FastSimRemaining();
                    _engine.CompleteMatchAndAdvanceWeek(outcome);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    _socialCarouselIndex = 0;
                    bool showPostMatch = !_engine.Save.seasonEndedWaitingSummary && !_engine.Save.isRetired;
                    RefreshCareerHub(suppressAutoModals: showPostMatch);
                    if (showPostMatch) ShowPostMatchModal(outcome);
                }, 74f);
                simBtn.GetComponent<LayoutElement>().minWidth = 195f;
                simBtn.GetComponent<LayoutElement>().preferredWidth = 195f;
            }
            else
            {
                UIStyle.CreateCard("OffWeek", content, out _, 22, 12f, elevated: true);
                Transform ow = content.Find("OffWeek");
                UIStyle.CreateEyebrow(ow, "CALENDAR  •  OPEN WEEK", UIStyle.AccentCyanFocus, TextAnchor.MiddleCenter);
                UIStyle.CreateText("Msg", ow, "No fixture scheduled this week.", 21, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
                UIStyle.CreatePrimaryButton("AdvBtn", ow, "ADVANCE WEEK", () =>
                {
                    _engine.AdvanceWeekWithoutMatch();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    RefreshCareerHub();
                }, 72f);
            }

            // 2. FC 26 INTERACTIVE TASKS & NOTIFICATIONS STACK (GLOWING CYAN FOCUS ROWS!)
            BuildCentralTasksStack(content, s, nextMatch);

            // 3. FC 27 2-COLUMN BENTO TILES: DYNAMIC OVR PILLARS (LEFT) + SEASON STATS (RIGHT)
            BuildTwoColumnBentoRow(content, s);

            // 4. FC 26 VISUAL ILLUSTRATED SOCIAL MEDIA CAROUSEL CARD + NEWS SWITCHER
            BuildSocialCarouselAndTimeline(content, s);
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
            UIStyle.CreateEyebrow(taskWrap, "CAREER CENTRAL  •  ACTIVE TASKS & DECISIONS", UIStyle.AccentCyanFocus);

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
                UIStyle.CreateFocusTaskRow("TaskOffer", taskWrap, $"Contract Offer from {topBid.clubName} (${FormatCompactNumber(topBid.weeklySalary)}/wk)", "TRANSFER ROOM", true,
                    () => { _clubSubTab = ClubSubTab.ContractTarget; SwitchCareerTab(CareerTab.Club); }, crestClub: bidClub);
            }

            if (!s.manager.isActive && s.injuryWeeksRemaining > 0 && !_mod.noInjuries)
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskInj", taskWrap, $"Medical Rehab Required ({s.injuryWeeksRemaining}w Sidelined)", "CLINIC", false,
                    () => { _shopSubTab = ShopSubTab.Medical; SwitchCareerTab(CareerTab.Shop); }, iconKey: "heart");
            }

            int sessionsLeft = s.manager.isActive ? s.manager.squadSessionsLeftThisWeek : s.trainingSessionsLeftThisWeek;
            if (sessionsLeft > 0)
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

            if (!s.manager.isActive && (s.targetClub == null || string.IsNullOrEmpty(s.targetClub.clubId)))
            {
                taskCount++;
                UIStyle.CreateFocusTaskRow("TaskDream", taskWrap, "Select a Dream Target Club with Your Agent", "SET TARGET", false, ShowTargetClubPickerModal, iconKey: "club");
            }
        }

        private void BuildTwoColumnBentoRow(Transform content, CareerSaveData s)
        {
            RectTransform bentoRow = UIStyle.CreateHorizontalRow("BentoRow", content, 12f, true);

            // LEFT BENTO TILE: FC 27 Dynamic OVR, Form, Morale & Trust Pillars
            UIStyle.CreateCard("LeftBento", bentoRow, out _, 18, 10f);
            Transform left = bentoRow.Find("LeftBento");
            left.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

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
                string arrow = delta > 0 ? $" ▲+{delta}" : (delta < 0 ? $" ▼{delta}" : " •");
                Color dCol = delta > 0 ? UIStyle.AccentEmerald : (delta < 0 ? UIStyle.DangerText : UIStyle.AccentGold);

                UIStyle.CreateEyebrow(left, "DYNAMIC OVR & PILLARS", UIStyle.AccentGold);
                UIStyle.CreateText("DynOvr", left, $"OVR {s.GetOverall() + delta}{arrow}", 28, dCol, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
                AddCompactBar(left, "Trust", $"{Mathf.RoundToInt(s.coachTrust)}%", s.coachTrust / 100f, UIStyle.AccentSky);
                AddCompactBar(left, "Morale", $"{Mathf.RoundToInt(s.morale)}%", s.morale / 100f, UIStyle.AccentEmerald);
                bool inf = _mod.unlimitedStamina;
                AddCompactBar(left, "Fitness", inf ? "100%" : $"{Mathf.RoundToInt(s.stamina)}%", inf ? 1f : s.stamina / 100f, (!inf && s.stamina < 45f) ? UIStyle.AccentDanger : UIStyle.AccentEmerald);
            }

            // RIGHT BENTO TILE: Season Box Score + Fame & Passive Income
            UIStyle.CreateCard("RightBento", bentoRow, out _, 18, 10f);
            Transform right = bentoRow.Find("RightBento");
            right.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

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
                UIStyle.CreateEyebrow(right, $"SEASON {s.seasonNumber} STATS", UIStyle.AccentEmerald);
                RectTransform r1 = UIStyle.CreateHorizontalRow("PR1", right, 6f);
                AddCleanStatColumn(r1, "APPS", s.currentSeasonStats.appearances.ToString(), UIStyle.TextPrimary);
                AddCleanStatColumn(r1, "GOALS", s.currentSeasonStats.goals.ToString(), UIStyle.AccentEmerald);
                RectTransform r2 = UIStyle.CreateHorizontalRow("PR2", right, 6f);
                AddCleanStatColumn(r2, "ASSISTS", s.currentSeasonStats.assists.ToString(), UIStyle.AccentSky);
                AddCleanStatColumn(r2, "AVG RTG", s.currentSeasonStats.appearances > 0 ? s.currentSeasonStats.AverageRating.ToString("0.00") : "—", UIStyle.AccentGold);
                UIStyle.CreateDivider(right, 1f);
                UIStyle.CreateText("FameLine", right, $"Fame {FormatCompactNumber(s.fans)}  •  +${FormatCompactNumber(_engine.GetWeeklyInvestmentIncome())}/wk", 14, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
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

                // Featured FC 26 Visual Social Card (like GOAL card in FC 26 Central!)
                UIStyle.CreateCard("SocialFeatureCard", content, out _, 18, 12f, elevated: true);
                Transform sc = content.Find("SocialFeatureCard");

                RectTransform sTop = UIStyle.CreateHorizontalRow("STop", sc, 10f, false);
                UIStyle.CreatePillBadge("SrcTag", sTop, feat.tag ?? "NEWS", new Color(badgeCol.r * 0.3f, badgeCol.g * 0.3f, badgeCol.b * 0.3f, 0.95f), badgeCol, 13, 0f, 30f, useMono: true);
                Text auth = UIStyle.CreateText("Auth", sTop, $"{feat.authorName}  {feat.handle}", 18, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                auth.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                UIStyle.CreateText("Wk", sTop, $"S{feat.season} W{feat.week}", 14, UIStyle.TextMuted, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

                // Embedded 16:9 Editorial Illustration inside Social Card!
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

                // Engagement & Carousel Footer (< Prev  •  ♡ Likes  💬 Comments  •  Next >)
                RectTransform engRow = UIStyle.CreateHorizontalRow("EngRow", sc, 8f, false);
                int comments = feat.commentsCount > 0 ? feat.commentsCount : Mathf.Max(14, feat.likes / 18);
                Text metrics = UIStyle.CreateText("Metrics", engRow, $"♡ {FormatCompactNumber(feat.likes)}     💬 {FormatCompactNumber(comments)}", 17, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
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
                    if (up.Contains("WORLD CUP") || up.Contains("BALLON") || up.Contains("TRANSFER") || up.Contains("AWARD") || up.Contains("DREAM CLUB")) stripe = UIStyle.AccentGold;
                    else if (up.Contains("SIGNED") || up.Contains("CONTRACT") || up.Contains("PURCHASED") || up.Contains("MANAGER") || up.Contains("OBJECTIVES")) stripe = UIStyle.AccentEmerald;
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
            UIStyle.CreateText("V", col, value, 26, valueColor, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            UIStyle.CreateEyebrow(col, label, UIStyle.TextMuted, TextAnchor.MiddleCenter);
        }
    }
}
