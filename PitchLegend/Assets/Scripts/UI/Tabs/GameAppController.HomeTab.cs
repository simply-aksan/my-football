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
        // HOME: DRAMATIC MATCHDAY HERO CARD + CLEAN STATUS STRIP + TIMELINE
        // =====================================================================
        private void BuildEditorialHome(Transform content, CareerSaveData s)
        {
            MatchContext nextMatch = _engine.PrepareCurrentWeekMatch();
            if (nextMatch != null)
            {
                string heroBg = nextMatch.isWorldCupMatch ? "bg_stadium_hero" : "bg_matchday_tunnel";
                Transform hero = UIStyle.CreateIllustratedCard("MatchdayHero", content, heroBg, out _, pad: 24, spacing: 14f, scrimAlpha: 0.64f);

                Color eyeCol = (nextMatch.isWorldCupMatch || nextMatch.isRivalryMatch) ? UIStyle.AccentGold : UIStyle.AccentEmerald;
                UIStyle.CreateEyebrow(hero, nextMatch.competitionTitle, eyeCol, TextAnchor.MiddleCenter);

                // Matchup Display with large crests & crisp display typography
                RectTransform vsRow = UIStyle.CreateHorizontalRow("VsRow", hero, 16f, false);
                if (nextMatch.isWorldCupMatch)
                {
                    UIStyle.CreateArtThumbnail("WCIc", vsRow, "trophy_worldcup", 82f, UIStyle.AccentGold);
                }
                else
                {
                    UIStyle.CreateClubCrest("HCrest", vsRow, nextMatch.homeClub, 82f, s.GetClubTier(nextMatch.fixture.homeClubId));
                }

                RectTransform mid = UIStyle.CreateRect("Mid", vsRow);
                mid.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup mv = mid.gameObject.AddComponent<VerticalLayoutGroup>();
                mv.spacing = 4f;
                UIStyle.CreateText("VsShort", mid, $"{nextMatch.HomeShort}  vs  {nextMatch.AwayShort}", 36, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
                UIStyle.CreateText("VsFull", mid, $"{nextMatch.HomeName} — {nextMatch.AwayName}", 17, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

                if (!nextMatch.isWorldCupMatch)
                {
                    UIStyle.CreateClubCrest("ACrest", vsRow, nextMatch.awayClub, 82f, s.GetClubTier(nextMatch.fixture.awayClubId));
                }

                string roleLine = nextMatch.isManagerMatch
                    ? $"Tactic: {s.manager.tactic}  •  Team OVR {nextMatch.homeRating} vs {nextMatch.awayRating}"
                    : (nextMatch.userInjured ? $"Injured ({s.injuryWeeksRemaining}w left) — Visit Medical Shop"
                    : (nextMatch.userIsStarter ? $"Starting XI  •  Team OVR {nextMatch.homeRating} vs {nextMatch.awayRating}" : $"Bench Sub (60')  •  Team OVR {nextMatch.homeRating} vs {nextMatch.awayRating}"));
                UIStyle.CreateText("Role", hero, roleLine, 18, nextMatch.userInjured ? UIStyle.DangerText : UIStyle.TextSecondary, TextAnchor.MiddleCenter);

                // SINGLE unmistakable Emerald Primary CTA + Subtle Secondary Fast Sim!
                RectTransform ctaRow = UIStyle.CreateHorizontalRow("CtaRow", hero, 12f, false);
                Button playBtn = UIStyle.CreatePrimaryButton("PlayBtn", ctaRow, nextMatch.isManagerMatch ? "DIRECT 2D MATCH" : "PLAY 2D MATCH", () => StartLiveMatch(nextMatch), 76f, iconKey: "ball");
                playBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                Button simBtn = UIStyle.CreateSecondaryButton("SimBtn", ctaRow, "FAST SIM", () =>
                {
                    MatchSimulator sim = new MatchSimulator(nextMatch, s, _mod);
                    MatchOutcome outcome = sim.FastSimRemaining();
                    _engine.CompleteMatchAndAdvanceWeek(outcome);
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    RefreshCareerHub();
                    if (!_engine.Save.seasonEndedWaitingSummary) ShowPostMatchModal(outcome);
                }, 76f);
                simBtn.GetComponent<LayoutElement>().minWidth = 200f;
                simBtn.GetComponent<LayoutElement>().preferredWidth = 200f;

                // Match Objectives Checklist Card (FC-style Pre-Match Targets!)
                if (!nextMatch.isManagerMatch && nextMatch.matchObjectives != null && nextMatch.matchObjectives.Count > 0)
                {
                    UIStyle.CreateCard("ObjCard", content, out _, 18, 8f, nextMatch.isRivalryMatch ? UIStyle.PrestigeSurface : UIStyle.SurfaceCard);
                    Transform oc = content.Find("ObjCard");
                    UIStyle.CreateEyebrow(oc, nextMatch.isRivalryMatch ? $"DERBY MATCH OBJECTIVES  •  {nextMatch.rivalryLabel}" : "PRE-MATCH OBJECTIVES", nextMatch.isRivalryMatch ? UIStyle.AccentGold : UIStyle.AccentEmerald);
                    for (int i = 0; i < nextMatch.matchObjectives.Count; i++)
                    {
                        MatchObjective mo = nextMatch.matchObjectives[i];
                        RectTransform orow = UIStyle.CreateHorizontalRow($"MO_{i}", oc, 8f, false);
                        Text desc = UIStyle.CreateText("D", orow, $"•  {mo.description}", 17, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
                        desc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                        UIStyle.CreateText("R", orow, $"+${FormatCompactNumber(mo.rewardMoney)} • +{mo.rewardXp}XP", 15, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
                    }
                }
            }
            else
            {
                UIStyle.CreateCard("OffWeek", content, out _, 24, 14f, elevated: true);
                Transform ow = content.Find("OffWeek");
                UIStyle.CreateEyebrow(ow, "CALENDAR", UIStyle.TextMuted, TextAnchor.MiddleCenter);
                UIStyle.CreateText("Msg", ow, "No fixture scheduled this week.", 22, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
                UIStyle.CreatePrimaryButton("AdvBtn", ow, "ADVANCE WEEK", () =>
                {
                    _engine.AdvanceWeekWithoutMatch();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    RefreshCareerHub();
                }, 74f);
            }

            // Clean Unified Status & Season Card (NO nested boxes — crisp 1px divider!)
            UIStyle.CreateCard("StatusCard", content, out _, 22, 14f);
            Transform sc = content.Find("StatusCard");

            if (s.manager.isActive)
            {
                UIStyle.CreateEyebrow(sc, "CLUB STATUS & SEASON RECORD");
                AddEditorialMetricBar(sc, "star", "Board Confidence", $"{Mathf.RoundToInt(s.manager.boardConfidence)}%", s.manager.boardConfidence / 100f, UIStyle.AccentSky);
                AddEditorialMetricBar(sc, "bolt", "Squad Morale", $"{Mathf.RoundToInt(s.manager.squadMorale)}%", s.manager.squadMorale / 100f, UIStyle.AccentEmerald);
                UIStyle.CreateDivider(sc);
                RectTransform mRow = UIStyle.CreateHorizontalRow("MStats", sc, 8f);
                AddCleanStatColumn(mRow, "WINS", s.manager.seasonWins.ToString(), UIStyle.AccentEmerald);
                AddCleanStatColumn(mRow, "DRAWS", s.manager.seasonDraws.ToString(), UIStyle.TextPrimary);
                AddCleanStatColumn(mRow, "LOSSES", s.manager.seasonLosses.ToString(), UIStyle.AccentDanger);
                AddCleanStatColumn(mRow, "TROPHIES", s.manager.managerTrophies.ToString(), UIStyle.AccentGold);
            }
            else
            {
                RectTransform hdrRow = UIStyle.CreateHorizontalRow("SHdr", sc, 10f, false);
                Text ey = UIStyle.CreateEyebrow(hdrRow, $"{s.playerName}  •  {s.position}  •  AGE {s.age}");
                ey.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                UIStyle.CreateText("FansLbl", hdrRow, $"Fans {FormatCompactNumber(s.fans)}", 16, UIStyle.TextSecondary, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

                bool inf = _mod.unlimitedStamina;
                Color hpCol = (!inf && s.stamina < 30f) ? UIStyle.AccentDanger : UIStyle.AccentEmerald;
                AddEditorialMetricBar(sc, "bolt", "Match Fitness (HP)", inf ? "∞" : $"{Mathf.RoundToInt(s.stamina)}%", inf ? 1f : s.stamina / 100f, hpCol);
                AddEditorialMetricBar(sc, "star", "Manager Trust", $"{Mathf.RoundToInt(s.coachTrust)}%", s.coachTrust / 100f, UIStyle.AccentSky);

                UIStyle.CreateDivider(sc);
                RectTransform pRow = UIStyle.CreateHorizontalRow("PStats", sc, 8f);
                AddCleanStatColumn(pRow, "APPS", s.currentSeasonStats.appearances.ToString(), UIStyle.TextPrimary);
                AddCleanStatColumn(pRow, "GOALS", s.currentSeasonStats.goals.ToString(), UIStyle.AccentEmerald);
                AddCleanStatColumn(pRow, "ASSISTS", s.currentSeasonStats.assists.ToString(), UIStyle.TextPrimary);
                AddCleanStatColumn(pRow, "RATING", s.currentSeasonStats.appearances > 0 ? s.currentSeasonStats.AverageRating.ToString("0.00") : "—", UIStyle.AccentGold);
            }

            // Disciplined Action Alerts (only when genuinely needed)
            if (!s.manager.isActive && (s.transferOffers.Count > 0 || s.contractRenewalAvailable))
            {
                UIStyle.CreateCard("AlertCard", content, out _, 20, 10f, UIStyle.PrestigeSurface);
                Transform ac = content.Find("AlertCard");
                UIStyle.CreateEyebrow(ac, "CONTRACT & TRANSFER INBOX", UIStyle.AccentGold);
                string alertTxt = s.transferOffers.Count > 0
                    ? $"{s.transferOffers.Count} transfer bid(s) waiting for your signature."
                    : $"Your club offered a ${s.renewalSalaryOffer:N0}/wk contract extension.";
                UIStyle.CreateText("AT", ac, alertTxt, 20, UIStyle.TextPrimary);
                UIStyle.CreateSecondaryButton("GoClub", ac, "Review in Club Tab", () => SwitchCareerTab(CareerTab.Club), 58f);
            }

            if (!s.manager.isActive && s.injuryWeeksRemaining > 0 && !_mod.noInjuries)
            {
                UIStyle.CreateCard("InjCard", content, out _, 20, 10f, UIStyle.DangerSurface);
                Transform ic = content.Find("InjCard");
                UIStyle.CreateEyebrow(ic, "MEDICAL REPORT", UIStyle.DangerText);
                UIStyle.CreateText("IT", ic, $"Sidelined for {s.injuryWeeksRemaining} week(s). Rest or book Sports Surgery.", 20, UIStyle.TextPrimary);
                UIStyle.CreateDangerButton("GoMed", ic, "Open Medical Clinic", () => { _shopSubTab = ShopSubTab.Medical; SwitchCareerTab(CareerTab.Shop); }, 58f);
            }

            // Interactive Press / Locker Room / Fan Career Dilemma Card
            if (!s.manager.isActive && s.activeDilemma != null && s.activeDilemma.active)
            {
                UIStyle.CreateCard("DilemmaCard", content, out _, 20, 10f, elevated: true);
                Transform dc = content.Find("DilemmaCard");
                UIStyle.CreateEyebrow(dc, $"CAREER DILEMMA  •  {s.activeDilemma.source}", UIStyle.AccentGold);
                UIStyle.CreateText("DH", dc, s.activeDilemma.headline, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("DP", dc, s.activeDilemma.prompt, 17, UIStyle.TextSecondary);

                string[] pTags = { "MAVERICK", "VIRTUOSO", "HEARTBEAT" };
                for (int i = 0; i < 3; i++)
                {
                    int choiceIdx = i;
                    string lbl = s.activeDilemma.optionLabels != null && i < s.activeDilemma.optionLabels.Length ? s.activeDilemma.optionLabels[i] : "Respond";
                    string eff = s.activeDilemma.optionEffects != null && i < s.activeDilemma.optionEffects.Length ? s.activeDilemma.optionEffects[i] : "";
                    UIStyle.CreateSecondaryButton($"DilOpt_{i}", dc, $"[{pTags[i]}]  {lbl}\n{eff}", () =>
                    {
                        string res = _engine.ResolveDilemma(choiceIdx);
                        ConfigAndSaveService.SaveCareer(_engine.Save);
                        ShowToast(res, 3.0f);
                        RefreshCareerHub();
                    }, 76f);
                }
            }

            // Clean Toggle: CAREER TIMELINE vs REACTIVE SOCIAL FEED
            RectTransform feedToggle = UIStyle.CreateHorizontalRow("FeedToggle", content, 10f);
            UIStyle.CreateButton("FT_Time", feedToggle, "CAREER TIMELINE",
                _homeFeedTab == HomeFeedTab.Timeline ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                _homeFeedTab == HomeFeedTab.Timeline ? UIStyle.AccentEmerald : UIStyle.TextMuted, 17,
                () => { _homeFeedTab = HomeFeedTab.Timeline; RefreshCareerHub(); }, 50f);
            UIStyle.CreateButton("FT_Soc", feedToggle, $"SOCIAL FEED ({s.socialFeed.Count})",
                _homeFeedTab == HomeFeedTab.Social ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                _homeFeedTab == HomeFeedTab.Social ? UIStyle.AccentEmerald : UIStyle.TextMuted, 17,
                () => { _homeFeedTab = HomeFeedTab.Social; RefreshCareerHub(); }, 50f);

            if (_homeFeedTab == HomeFeedTab.Social)
            {
                int maxSoc = Mathf.Min(14, s.socialFeed.Count);
                if (maxSoc == 0)
                {
                    UIStyle.CreateText("NoSoc", content, "Play matches to spark fan buzz and transfer news.", 18, UIStyle.TextMuted);
                }
                for (int i = 0; i < maxSoc; i++)
                {
                    SocialPost post = s.socialFeed[i];
                    Color accent = string.IsNullOrEmpty(post.accentHex) ? UIStyle.AccentSky : UIStyle.Hex(post.accentHex);
                    string header = $"{post.authorName}  {post.handle}  •  S{post.season} W{post.week}";
                    string footerBody = $"{post.body}\n♥ {FormatCompactNumber(post.likes)} likes   •   #{post.tag}";
                    UIStyle.CreateAccentTimelineCard($"SOC_{i}", content, accent, post.tag, header, footerBody);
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
            v.spacing = 4f;
            v.childControlWidth = true;
            v.childControlHeight = true;
            UIStyle.CreateText("V", col, value, 28, valueColor, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            UIStyle.CreateEyebrow(col, label, UIStyle.TextMuted, TextAnchor.MiddleCenter);
        }

    }
}