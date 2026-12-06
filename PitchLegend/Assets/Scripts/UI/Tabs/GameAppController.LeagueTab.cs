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
        // LEAGUE & CUPS TAB — BROWSE ALL LEAGUES, DEEP STATS & TAP CLUB TO INSPECT SQUAD
        // =====================================================================
        private void BuildLeagueTab(Transform content, CareerSaveData s)
        {
            RectTransform filterRow = UIStyle.CreateHorizontalRow("DivFilters", content, 8f);
            string[] names = { "ELITE", "EURO 2", "LIGA 1", "CUPS" };
            int[] values = { 1, 2, 3, 0 };
            for (int i = 0; i < names.Length; i++)
            {
                int val = values[i];
                bool active = _leagueFilterTier == val;
                UIStyle.CreateButton($"F_{val}", filterRow, names[i], active ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard, active ? UIStyle.AccentEmerald : UIStyle.TextMuted, 17, () => { _leagueFilterTier = val; RefreshCareerHub(); }, 54f);
            }

            if (_leagueFilterTier == 0) { BuildCupBracketSection(content, s); return; }

            // Deep League Statistics Sub-View Switcher
            RectTransform statTabs = UIStyle.CreateHorizontalRow("LeagueSubTabs", content, 6f);
            LeagueSubTab[] lSubs = { LeagueSubTab.Table, LeagueSubTab.Scorers, LeagueSubTab.Assists, LeagueSubTab.Gloves, LeagueSubTab.Ratings, LeagueSubTab.TeamStats };
            string[] lNames = { "TABLE", "GOALS", "ASSISTS", "GLOVES", "MVP", "STATS" };
            for (int i = 0; i < lSubs.Length; i++)
            {
                LeagueSubTab lt = lSubs[i];
                bool active = lt == _leagueSubTab;
                UIStyle.CreateButton($"LS_{lt}", statTabs, lNames[i],
                    active ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                    active ? UIStyle.AccentGold : UIStyle.TextMuted, 14,
                    () => { _leagueSubTab = lt; RefreshCareerHub(); }, 48f);
            }

            DivisionConfig div = _world.GetDivision(_leagueFilterTier);
            string divName = div != null ? div.name : $"Division {_leagueFilterTier}";

            if (_leagueSubTab == LeagueSubTab.Table)
            {
                UIStyle.CreateCard("TableCard", content, out _, 18, 6f);
                Transform tCard = content.Find("TableCard");
                UIStyle.CreateEyebrow(tCard, $"SEASON {s.seasonNumber} STANDINGS  •  TAP ANY CLUB FOR SQUAD");
                UIStyle.CreateSectionTitle(tCard, divName);
                UIStyle.CreateDivider(tCard, 2f);

                AddStandingRow(tCard, null, 0, "#", "CLUB", "P", "GD", "FORM", "PTS", Color.clear, UIStyle.TextMuted, true, null);

                List<ClubStanding> table = _engine.GetSortedStandings(_leagueFilterTier);
                for (int i = 0; i < table.Count; i++)
                {
                    ClubStanding row = table[i];
                    string cid = row.clubId;
                    ClubConfig cfg = _world.GetClub(cid);
                    bool isUserClub = cid == s.ActiveClubId;
                    Color bg = isUserClub ? new Color(0.063f, 0.725f, 0.506f, 0.14f) : (i % 2 == 0 ? Color.clear : new Color(1f, 1f, 1f, 0.025f));
                    Color rankCol = UIStyle.TextSecondary;
                    if (_leagueFilterTier == 1 && i < 4) rankCol = UIStyle.AccentEmerald;
                    else if (_leagueFilterTier > 1 && i < 2) rankCol = UIStyle.AccentEmerald;
                    else if (_leagueFilterTier < 3 && i >= table.Count - 2) rankCol = UIStyle.AccentDanger;
                    if (isUserClub) rankCol = UIStyle.AccentGold;
                    string gd = row.GoalDifference >= 0 ? $"+{row.GoalDifference}" : row.GoalDifference.ToString();
                    string formStr = (row.recentForm != null && row.recentForm.Count > 0) ? string.Join("", row.recentForm) : "—";
                    AddStandingRow(tCard, cfg, _leagueFilterTier, (i + 1).ToString(), row.clubName, row.played.ToString(), gd, formStr, row.points.ToString(), bg, rankCol, isUserClub, () => ShowClubSquadModal(cid));
                }

                // Quick Top 5 Scorers preview underneath table
                UIStyle.CreateCard("ScorersPreview", content, out _, 18, 8f);
                Transform sCard = content.Find("ScorersPreview");
                UIStyle.CreateEyebrow(sCard, $"{divName.ToUpperInvariant()}  •  GOLDEN BOOT LEADERS");
                List<LeaguePlayerStatRow> top5 = _engine.GetLeagueTopScorers(_leagueFilterTier, 5);
                for (int i = 0; i < top5.Count; i++)
                {
                    LeaguePlayerStatRow sc = top5[i];
                    RectTransform sr = UIStyle.CreateHorizontalRow($"Sc_{i}", sCard, 10f, false);
                    UIStyle.CreateText("R", sr, $"{i + 1}.", 17, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true).GetComponent<LayoutElement>().minWidth = 30f;
                    Text pn = UIStyle.CreateText("N", sr, $"{sc.playerName}  ({sc.clubShort} • {sc.position})", 18, sc.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, sc.isUser ? FontStyle.Bold : FontStyle.Normal);
                    pn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    UIStyle.CreateText("G", sr, $"{sc.goals}G  {sc.assists}A", 17, sc.isUser ? UIStyle.AccentEmerald : UIStyle.TextSecondary, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
                }
            }
            else if (_leagueSubTab == LeagueSubTab.TeamStats)
            {
                BuildLeagueTeamStatsView(content, divName, _leagueFilterTier, s);
            }
            else
            {
                BuildLeaguePlayerStatsView(content, divName, _leagueFilterTier, _leagueSubTab);
            }
        }

        private void BuildLeaguePlayerStatsView(Transform content, string divName, int tier, LeagueSubTab subTab)
        {
            string title;
            string colHeader;
            List<LeaguePlayerStatRow> rows;
            switch (subTab)
            {
                case LeagueSubTab.Assists:
                    title = "PLAYMAKER RACE (TOP ASSISTS)";
                    colHeader = "AST";
                    rows = _engine.GetLeagueTopAssists(tier, 15);
                    break;
                case LeagueSubTab.Gloves:
                    title = "GOLDEN GLOVE (GOALKEEPER CLEAN SHEETS)";
                    colHeader = "CS";
                    rows = _engine.GetLeagueCleanSheets(tier, 15);
                    break;
                case LeagueSubTab.Ratings:
                    title = "MVP FORM LEADERS (AVG MATCH RATING)";
                    colHeader = "RTG";
                    rows = _engine.GetLeagueTopRatings(tier, 15);
                    break;
                default:
                    title = "GOLDEN BOOT (TOP GOALSCORERS)";
                    colHeader = "GLS";
                    rows = _engine.GetLeagueTopScorers(tier, 15);
                    break;
            }

            UIStyle.CreateCard("LStatCard", content, out _, 18, 6f);
            Transform card = content.Find("LStatCard");
            UIStyle.CreateEyebrow(card, title, UIStyle.AccentGold);
            UIStyle.CreateSectionTitle(card, divName);
            UIStyle.CreateDivider(card, 2f);

            // Header Row
            RectTransform hdr = UIStyle.CreateHorizontalRow("LHdr", card, 6f, false);
            AddCell(hdr, "#", 32f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "POS", 48f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            Text pH = AddCell(hdr, "PLAYER / CLUB", 200f, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            pH.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(hdr, "APP", 48f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "OVR", 48f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, colHeader, 68f, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

            for (int i = 0; i < rows.Count; i++)
            {
                LeaguePlayerStatRow r = rows[i];
                string cid = r.clubId;
                Color bg = r.isUser ? new Color(0.063f, 0.725f, 0.506f, 0.16f) : (i % 2 == 0 ? Color.clear : new Color(1f, 1f, 1f, 0.025f));
                Image rowBg = UIStyle.CreatePanel($"PSR_{i}", card, bg, r.isUser);
                rowBg.gameObject.AddComponent<LayoutElement>().minHeight = 48f;
                Button rowBtn = rowBg.gameObject.AddComponent<Button>();
                rowBtn.targetGraphic = rowBg;
                rowBtn.onClick.AddListener(() => ShowClubSquadModal(cid));

                HorizontalLayoutGroup hlg = rowBg.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(6, 8, 4, 4);
                hlg.spacing = 6f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                Color rankCol = i == 0 ? UIStyle.AccentGold : (i < 3 ? UIStyle.AccentEmerald : UIStyle.TextMuted);
                AddCell(rowBg.transform, (i + 1).ToString(), 32f, rankCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowBg.transform, r.position.ToString(), 48f, UIStyle.AccentSky, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                Text nm = AddCell(rowBg.transform, $"{r.playerName}  ({r.clubShort})", 200f, r.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, r.isUser ? FontStyle.Bold : FontStyle.Normal);
                nm.GetComponent<LayoutElement>().flexibleWidth = 1f;
                AddCell(rowBg.transform, r.apps.ToString(), 48f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Normal, useMono: true);
                AddCell(rowBg.transform, r.overall.ToString(), 48f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

                string primaryVal;
                if (subTab == LeagueSubTab.Assists) primaryVal = r.assists.ToString();
                else if (subTab == LeagueSubTab.Gloves) primaryVal = r.cleanSheets.ToString();
                else if (subTab == LeagueSubTab.Ratings) primaryVal = r.apps > 0 ? r.averageRating.ToString("0.00") : "—";
                else primaryVal = r.goals.ToString();

                AddCell(rowBg.transform, primaryVal, 68f, r.isUser || i == 0 ? UIStyle.AccentGold : UIStyle.AccentEmerald, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            }
        }

        private void BuildLeagueTeamStatsView(Transform content, string divName, int tier, CareerSaveData s)
        {
            LeagueTeamAnalytics an = _engine.GetLeagueTeamAnalytics(tier);
            UIStyle.CreateCard("AnHero", content, out _, 20, 10f, elevated: true);
            Transform ah = content.Find("AnHero");
            UIStyle.CreateEyebrow(ah, $"{divName.ToUpperInvariant()}  •  LEAGUE ANALYTICS", UIStyle.AccentGold);
            RectTransform kpiRow = UIStyle.CreateHorizontalRow("Kpi", ah, 8f);
            AddCleanStatColumn(kpiRow, "TOTAL GOALS", an.totalGoals.ToString(), UIStyle.AccentEmerald);
            AddCleanStatColumn(kpiRow, "GOALS / MATCH", an.avgGoalsPerMatch.ToString("0.00"), UIStyle.AccentGold);
            AddCleanStatColumn(kpiRow, "CLEAN SHEETS", an.totalCleanSheets.ToString(), UIStyle.AccentSky);

            UIStyle.CreateDivider(ah);
            UIStyle.CreateText("BA", ah, $"Best Attack:   {an.bestAttackClub}  ({an.bestAttackGoals} GF)", 18, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BD", ah, $"Best Defense:  {an.bestDefenseClub}  ({an.bestDefenseConceded} GA)", 18, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BF", ah, $"Hottest Form:  {an.topFormClub}  [{an.topFormString}]", 18, UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);

            // Attack vs Defense Table of all 10 Clubs (tappable to inspect squad!)
            UIStyle.CreateCard("TeamBreakdown", content, out _, 18, 6f);
            Transform tb = content.Find("TeamBreakdown");
            UIStyle.CreateEyebrow(tb, "CLUB ATTACK, DEFENSE & CLEAN SHEETS (TAP CLUB FOR SQUAD)");
            UIStyle.CreateDivider(tb, 2f);

            List<ClubStanding> tbl = _engine.GetSortedStandings(tier);
            for (int i = 0; i < tbl.Count; i++)
            {
                ClubStanding row = tbl[i];
                string cid = row.clubId;
                ClubConfig cfg = _world.GetClub(cid);
                bool isUser = cid == s.ActiveClubId;
                Color bg = isUser ? new Color(0.063f, 0.725f, 0.506f, 0.14f) : (i % 2 == 0 ? Color.clear : new Color(1f, 1f, 1f, 0.025f));
                Image rowImg = UIStyle.CreatePanel($"TS_{cid}", tb, bg, isUser);
                rowImg.gameObject.AddComponent<LayoutElement>().minHeight = 52f;
                Button btn = rowImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = rowImg;
                btn.onClick.AddListener(() => ShowClubSquadModal(cid));

                HorizontalLayoutGroup hlg = rowImg.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(8, 8, 4, 4);
                hlg.spacing = 8f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                UIStyle.CreateClubCrest("Cr", rowImg.transform, cfg, 34f, tier);
                Text cn = AddCell(rowImg.transform, row.clubName, 190f, isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, isUser ? FontStyle.Bold : FontStyle.Normal);
                cn.GetComponent<LayoutElement>().flexibleWidth = 1f;
                AddCell(rowImg.transform, $"OVR {s.GetClubRating(cid)}", 76f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowImg.transform, $"{row.goalsFor}GF", 58f, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowImg.transform, $"{row.goalsAgainst}GA", 58f, UIStyle.DangerText, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowImg.transform, $"{row.cleanSheets}CS", 56f, UIStyle.AccentSky, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            }
        }

        private void AddStandingRow(Transform parent, ClubConfig club, int tier, string pos, string clubName, string p, string gd, string form, string pts, Color bg, Color rankCol, bool highlight, UnityEngine.Events.UnityAction onClick)
        {
            Image rowImg = UIStyle.CreatePanel($"Row_{pos}_{clubName}", parent, bg, highlight);
            rowImg.gameObject.AddComponent<LayoutElement>().minHeight = 52f;
            if (onClick != null)
            {
                Button b = rowImg.gameObject.AddComponent<Button>();
                b.targetGraphic = rowImg;
                b.onClick.AddListener(onClick);
            }
            HorizontalLayoutGroup hlg = rowImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 4, 4);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            FontStyle fs = highlight ? FontStyle.Bold : FontStyle.Normal;
            AddCell(rowImg.transform, pos, 32f, rankCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            if (club != null) UIStyle.CreateClubCrest("Cr", rowImg.transform, club, 34f, tier);
            else AddCell(rowImg.transform, "", 34f, Color.clear, TextAnchor.MiddleCenter, FontStyle.Normal);

            Text clubTxt = AddCell(rowImg.transform, clubName, 190f, highlight ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, fs);
            clubTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(rowImg.transform, p, 38f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs, useMono: true);
            AddCell(rowImg.transform, gd, 50f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs, useMono: true);
            AddCell(rowImg.transform, form, 92f, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(rowImg.transform, pts, 48f, highlight ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
        }

        private Text AddCell(Transform parent, string text, float width, Color color, TextAnchor align, FontStyle style, bool useMono = false)
        {
            Text t = UIStyle.CreateText("C", parent, text, 18, color, align, style, useMono: useMono);
            LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            return t;
        }

        private void BuildCupBracketSection(Transform content, CareerSaveData s)
        {
            // National FA Cup Card with trophy_facup
            UIStyle.CreateCard("FACard", content, out _, 20, 10f);
            Transform fa = content.Find("FACard");
            RectTransform fh = UIStyle.CreateHorizontalRow("FH", fa, 14f, false);
            UIStyle.CreateArtThumbnail("FIc", fh, "trophy_facup", 82f, UIStyle.BorderHairline);
            RectTransform fCol = UIStyle.CreateRect("FCol", fh);
            fCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup fv = fCol.gameObject.AddComponent<VerticalLayoutGroup>();
            fv.spacing = 4f;
            UIStyle.CreateEyebrow(fCol, "DOMESTIC KNOCKOUT");
            UIStyle.CreateText("FAT", fCol, _world.nationalCupName, 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            string faRound;
            if (s.nationalCup.userRoundReached == 4) faRound = "CHAMPIONS!";
            else if (s.nationalCup.userEliminated)
                faRound = s.nationalCup.userRoundReached == 3 ? "Runners-Up (Eliminated in Final)" : (s.nationalCup.userRoundReached == 2 ? "Eliminated in Semi-Final" : "Eliminated in Quarter-Final");
            else
                faRound = s.nationalCup.userRoundReached == 3 ? "Final (Week 17)" : (s.nationalCup.userRoundReached == 2 ? "Semi-Final (Week 12)" : "Quarter-Final (Week 6)");
            UIStyle.CreateText("FAD", fCol, $"Status: {faRound}", 18, s.nationalCup.userEliminated ? UIStyle.DangerText : UIStyle.AccentEmerald);

            // Continental Champions Cup
            UIStyle.CreateCard("CupCard", content, out _, 20, 10f);
            Transform card = content.Find("CupCard");
            RectTransform ch = UIStyle.CreateHorizontalRow("CH", card, 14f, false);
            UIStyle.CreateArtThumbnail("CIc", ch, "trophy_continental", 82f, UIStyle.AccentGold);
            RectTransform cCol = UIStyle.CreateRect("CCol", ch);
            cCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup cv = cCol.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 4f;
            UIStyle.CreateEyebrow(cCol, "TOP 4 OF DIVISION 1", UIStyle.AccentGold);
            UIStyle.CreateText("Title", cCol, _world.continentalCupName, 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            CupBracketState cup = s.continentalCup;
            if (cup == null || !cup.active) UIStyle.CreateText("Wait", cCol, "Bracket seeds after Matchday 18.", 17, UIStyle.TextSecondary);
            else
            {
                UIStyle.CreateDivider(card);
                UIStyle.CreateText("S1", card, $"SF 1: {_world.GetClub(cup.semi1HomeId)?.name} {(cup.semi1Played ? $"{cup.semi1HomeGoals}-{cup.semi1AwayGoals}" : "vs")} {_world.GetClub(cup.semi1AwayId)?.name}", 19, UIStyle.TextPrimary);
                UIStyle.CreateText("S2", card, $"SF 2: {_world.GetClub(cup.semi2HomeId)?.name} {(cup.semi2Played ? $"{cup.semi2HomeGoals}-{cup.semi2AwayGoals}" : "vs")} {_world.GetClub(cup.semi2AwayId)?.name}", 19, UIStyle.TextPrimary);
                if (!string.IsNullOrEmpty(cup.finalHomeId) && !string.IsNullOrEmpty(cup.finalAwayId))
                    UIStyle.CreateText("Fin", card, $"FINAL: {_world.GetClub(cup.finalHomeId)?.name} {(cup.finalPlayed ? $"{cup.finalHomeGoals}-{cup.finalAwayGoals}" : "vs")} {_world.GetClub(cup.finalAwayId)?.name}", 19, UIStyle.AccentCyanFocus, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (!string.IsNullOrEmpty(cup.championClubId))
                    UIStyle.CreateText("Ch", card, $"Champion: {_world.GetClub(cup.championClubId)?.name}", 21, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            }

            // World Cup Card
            UIStyle.CreateCard("WCCard", content, out _, 20, 10f);
            Transform wc = content.Find("WCCard");
            RectTransform wh = UIStyle.CreateHorizontalRow("WH", wc, 14f, false);
            UIStyle.CreateArtThumbnail("WIc", wh, "trophy_worldcup", 82f, UIStyle.AccentGold);
            RectTransform wCol = UIStyle.CreateRect("WCol", wh);
            wCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup wv = wCol.gameObject.AddComponent<VerticalLayoutGroup>();
            wv.spacing = 4f;
            UIStyle.CreateEyebrow(wCol, $"INTERNATIONAL  •  {s.nationality.ToUpperInvariant()}", UIStyle.AccentGold);
            UIStyle.CreateText("WT", wCol, "FIFA-Style World Cup", 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            int nextWc = ((s.seasonNumber + 3) / 4) * 4;
            UIStyle.CreateText("WInfo", wCol, $"{(s.international.calledUp ? "Senior Squad" : "Reach OVR 68")} • {s.international.caps} Caps • {s.international.goals}G • Next: S{nextWc}", 17, UIStyle.TextSecondary);
        }

    }
}