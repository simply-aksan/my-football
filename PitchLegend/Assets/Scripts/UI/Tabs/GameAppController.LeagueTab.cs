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
        // v6.0 WORLD LEAGUES, 3 CHAMPIONS CUPS, CLUB WORLD CUP & INTERNATIONAL HUB
        // =====================================================================
        private static int GetRegionIndexForLeague(string leagueId)
        {
            if (leagueId == "lg_liga1" || leagueId == "lg_liga2" || leagueId == "lg_asia_elite") return 1;
            if (leagueId == "lg_americas") return 2;
            return 0;
        }

        private void BuildLeagueTab(Transform content, CareerSaveData s)
        {
            if (string.IsNullOrEmpty(_selectedLeagueId) || _world.TryGetLeague(_selectedLeagueId) == null)
                _selectedLeagueId = _engine.GetUserLeagueId();

            UIStyle.CreateEditorialPageHeader(content, "Explore", "LEAGUES", "11 LEAGUES • 202 CLUBS", UIStyle.SurfaceElevated);

            // Top Confederation / Cups Switcher
            RectTransform regRow = UIStyle.CreateHorizontalRow("RegionTabs", content, 8f);
            string[] regNames = { "UEFA (7)", "AFC & INDO (3)", "AMERICAS", "CUPS & INT'L" };
            for (int i = 0; i < regNames.Length; i++)
            {
                int rIdx = i;
                bool active = _leagueRegionTab == rIdx;
                Action onPick = () =>
                {
                    _leagueRegionTab = rIdx;
                    if (rIdx == 0 && GetRegionIndexForLeague(_selectedLeagueId) != 0) _selectedLeagueId = "lg_epl";
                    else if (rIdx == 1 && GetRegionIndexForLeague(_selectedLeagueId) != 1) _selectedLeagueId = "lg_liga1";
                    else if (rIdx == 2) _selectedLeagueId = "lg_americas";
                    RefreshCareerHub();
                };
                if (active) UIStyle.CreatePrimaryButton($"Reg_{rIdx}", regRow, regNames[i], () => onPick(), 48f);
                else UIStyle.CreateSecondaryButton($"Reg_{rIdx}", regRow, regNames[i], () => onPick(), 48f);
            }

            if (_leagueRegionTab == 3)
            {
                BuildCupBracketSection(content, s);
                return;
            }

            // League Chip Selector for Chosen Region
            List<LeagueConfig> regionLeagues = new List<LeagueConfig>();
            for (int i = 0; i < _world.leagues.Count; i++)
            {
                LeagueConfig lg = _world.leagues[i];
                if (GetRegionIndexForLeague(lg.id) == _leagueRegionTab) regionLeagues.Add(lg);
            }

            if (regionLeagues.Count > 1)
            {
                int perRow = 4;
                for (int r = 0; r < regionLeagues.Count; r += perRow)
                {
                    RectTransform lgRow = UIStyle.CreateHorizontalRow($"LgRow_{r}", content, 6f);
                    for (int k = r; k < Mathf.Min(r + perRow, regionLeagues.Count); k++)
                    {
                        LeagueConfig lg = regionLeagues[k];
                        string lid = lg.id;
                        bool sel = _selectedLeagueId == lid;
                        Button lgBtn = UIStyle.CreateButton($"LgBtn_{lid}", lgRow, lg.shortName,
                            sel ? UIStyle.AccentCyanFocus : UIStyle.SurfaceElevated,
                            sel ? UIStyle.BgCanvas : UIStyle.TextPrimary, 15,
                            () => { _selectedLeagueId = lid; RefreshCareerHub(); }, 42f);
                        LayoutElement lle = UIStyle.EnsureLayoutElement(lgBtn);
                        lle.minWidth = 0f; lle.preferredWidth = 0f; lle.flexibleWidth = 1f;
                    }
                    int countInRow = Mathf.Min(perRow, regionLeagues.Count - r);
                    for (int padCol = countInRow; padCol < perRow; padCol++)
                    {
                        RectTransform sp = UIStyle.CreateRect($"LgPad_{padCol}", lgRow);
                        LayoutElement sle = sp.gameObject.AddComponent<LayoutElement>();
                        sle.minWidth = 0f; sle.preferredWidth = 0f; sle.flexibleWidth = 1f; sle.minHeight = 42f;
                    }
                }
            }

            // Sub-view switcher: TABLE | GOALS | PLAYMAKER | GLOVES | MVP | STATS
            RectTransform statTabs = UIStyle.CreateHorizontalRow("LeagueSubTabs", content, 6f);
            LeagueSubTab[] lSubs = { LeagueSubTab.Table, LeagueSubTab.Scorers, LeagueSubTab.Assists, LeagueSubTab.Gloves, LeagueSubTab.Ratings, LeagueSubTab.TeamStats };
            string[] lNames = { "TABLE", "GOALS", "ASSISTS", "GLOVES", "MVP", "STATS" };
            for (int i = 0; i < lSubs.Length; i++)
            {
                LeagueSubTab lt = lSubs[i];
                bool active = lt == _leagueSubTab;
                if (active) UIStyle.CreatePrestigeButton($"LS_{lt}", statTabs, lNames[i], () => { _leagueSubTab = lt; RefreshCareerHub(); }, 44f);
                else UIStyle.CreateSecondaryButton($"LS_{lt}", statTabs, lNames[i], () => { _leagueSubTab = lt; RefreshCareerHub(); }, 44f);
            }

            LeagueConfig activeLg = _world.GetLeague(_selectedLeagueId);
            string lgName = activeLg != null ? activeLg.name : "League";
            float coeff = activeLg != null ? activeLg.leagueCoefficient : 1.0f;

            if (_leagueSubTab == LeagueSubTab.Table)
            {
                UIStyle.CreateCard("TableCard", content, out _, 18, 6f);
                Transform tCard = content.Find("TableCard");

                RectTransform metaHdr = UIStyle.CreateHorizontalRow("MetaHdr", tCard, 8f, false);
                Text eb = UIStyle.CreateEyebrow(metaHdr, $"S{s.seasonNumber} STANDINGS  •  TAP CLUB FOR 18-MAN SQUAD");
                eb.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                UIStyle.CreatePillBadge("CoeffPill", metaHdr, $"COEFF x{coeff:0.0}", UIStyle.PrestigeSurface, UIStyle.AccentGold, 14, 0f, 32f, useMono: true);

                UIStyle.CreateSectionTitle(tCard, lgName);

                string zoneLegend = "";
                if (activeLg != null)
                {
                    List<string> z = new List<string>();
                    if (activeLg.continentalSpots > 0) z.Add($"Top {activeLg.continentalSpots}: Continental Cup");
                    if (activeLg.promoteCount > 0) z.Add($"Top {activeLg.promoteCount}: Promoted to {_world.TryGetLeague(activeLg.promoteToLeagueId)?.shortName}");
                    if (activeLg.relegateCount > 0) z.Add($"Bottom {activeLg.relegateCount}: Relegated to {_world.TryGetLeague(activeLg.relegateToLeagueId)?.shortName}");
                    zoneLegend = string.Join("  •  ", z);
                }
                if (!string.IsNullOrEmpty(zoneLegend))
                    UIStyle.CreateText("ZLeg", tCard, zoneLegend, 14, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);

                UIStyle.CreateDivider(tCard, 2f);
                AddStandingRow(tCard, null, 0, "#", "CLUB", "P", "GD", "FORM", "PTS", Color.clear, UIStyle.TextMuted, true, null);

                List<ClubStanding> table = _engine.GetSortedStandingsByLeague(_selectedLeagueId);
                for (int i = 0; i < table.Count; i++)
                {
                    ClubStanding row = table[i];
                    string cid = row.clubId;
                    ClubConfig cfg = _world.GetClub(cid);
                    bool isUserClub = cid == s.ActiveClubId;
                    Color bg = isUserClub ? new Color(0.063f, 0.725f, 0.506f, 0.14f) : (i % 2 == 0 ? Color.clear : new Color(1f, 1f, 1f, 0.025f));
                    Color rankCol = UIStyle.TextSecondary;
                    if (activeLg != null)
                    {
                        if (activeLg.continentalSpots > 0 && i < activeLg.continentalSpots) rankCol = UIStyle.AccentEmerald;
                        else if (activeLg.promoteCount > 0 && i < activeLg.promoteCount) rankCol = UIStyle.AccentCyanFocus;
                        else if (activeLg.relegateCount > 0 && i >= table.Count - activeLg.relegateCount) rankCol = UIStyle.AccentDanger;
                    }
                    if (isUserClub) rankCol = UIStyle.AccentGold;
                    string gd = row.GoalDifference >= 0 ? $"+{row.GoalDifference}" : row.GoalDifference.ToString();
                    string formStr = FormatColorCodedForm(row.recentForm);
                    AddStandingRow(tCard, cfg, s.GetClubTier(cid), (i + 1).ToString(), row.clubName, row.played.ToString(), gd, formStr, row.points.ToString(), bg, rankCol, isUserClub, () => ShowClubSquadModal(cid));
                }

                // Quick Top 5 Scorers & Playmakers preview underneath table
                UIStyle.CreateCard("ScorersPreview", content, out _, 18, 8f);
                Transform sCard = content.Find("ScorersPreview");
                UIStyle.CreateEyebrow(sCard, $"{lgName.ToUpperInvariant()}  •  GOLDEN BOOT & PLAYMAKER LEADERS");
                List<LeaguePlayerStatRow> top5 = _engine.GetLeagueTopScorers(_selectedLeagueId, 5);
                for (int i = 0; i < top5.Count; i++)
                {
                    LeaguePlayerStatRow sc = top5[i];
                    RectTransform sr = UIStyle.CreateHorizontalRow($"Sc_{i}", sCard, 10f, false);
                    AddCell(sr, $"{i + 1}.", 28f, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
                    Text pn = UIStyle.CreateText("N", sr, $"{sc.playerName}  ({sc.clubShort} • {sc.position})", 16, sc.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, sc.isUser ? FontStyle.Bold : FontStyle.Normal);
                    UIStyle.EnsureLayoutElement(pn).flexibleWidth = 1f;
                    AddCell(sr, $"{sc.goals}G {sc.assists}A", 92f, sc.isUser ? UIStyle.AccentEmerald : UIStyle.TextSecondary, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
                }
            }
            else if (_leagueSubTab == LeagueSubTab.TeamStats)
            {
                BuildLeagueTeamStatsView(content, lgName, _selectedLeagueId, s);
            }
            else
            {
                BuildLeaguePlayerStatsView(content, lgName, _selectedLeagueId, _leagueSubTab);
            }
        }

        private void BuildLeaguePlayerStatsView(Transform content, string lgName, string leagueId, LeagueSubTab subTab)
        {
            string title;
            string colHeader;
            List<LeaguePlayerStatRow> rows;
            switch (subTab)
            {
                case LeagueSubTab.Assists:
                    title = "PLAYMAKER OF THE SEASON RACE (TOP ASSISTS)";
                    colHeader = "AST";
                    rows = _engine.GetLeagueTopAssists(leagueId, 15);
                    break;
                case LeagueSubTab.Gloves:
                    title = "GOLDEN GLOVE RACE (GOALKEEPER CLEAN SHEETS)";
                    colHeader = "CS";
                    rows = _engine.GetLeagueCleanSheets(leagueId, 15);
                    break;
                case LeagueSubTab.Ratings:
                    title = "LEAGUE MVP FORM LEADERS (AVG RATING)";
                    colHeader = "RTG";
                    rows = _engine.GetLeagueTopRatings(leagueId, 15);
                    break;
                default:
                    title = "GOLDEN BOOT RACE (TOP GOALSCORERS)";
                    colHeader = "GLS";
                    rows = _engine.GetLeagueTopScorers(leagueId, 15);
                    break;
            }

            UIStyle.CreateCard("LStatCard", content, out _, 18, 6f);
            Transform card = content.Find("LStatCard");
            UIStyle.CreateEyebrow(card, title, UIStyle.AccentGold);
            UIStyle.CreateSectionTitle(card, lgName);
            UIStyle.CreateDivider(card, 2f);

            RectTransform hdr = UIStyle.CreateHorizontalRow("LHdr", card, 5f, false);
            AddCell(hdr, "#", 28f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "POS", 44f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            Text pH = AddCell(hdr, "PLAYER / CLUB", 120f, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            pH.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(hdr, "APP", 42f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "OVR", 42f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, colHeader, 56f, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);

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
                hlg.padding = new RectOffset(6, 6, 4, 4);
                hlg.spacing = 5f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                Color rankCol = i == 0 ? UIStyle.AccentGold : (i < 3 ? UIStyle.AccentEmerald : UIStyle.TextMuted);
                AddCell(rowBg.transform, (i + 1).ToString(), 28f, rankCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowBg.transform, r.position.ToString(), 44f, UIStyle.AccentSky, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                Text nm = AddCell(rowBg.transform, $"{r.playerName} ({r.clubShort})", 120f, r.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, r.isUser ? FontStyle.Bold : FontStyle.Normal);
                nm.GetComponent<LayoutElement>().flexibleWidth = 1f;
                AddCell(rowBg.transform, r.apps.ToString(), 42f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Normal, useMono: true);
                AddCell(rowBg.transform, r.overall.ToString(), 42f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

                string primaryVal;
                if (subTab == LeagueSubTab.Assists) primaryVal = r.assists.ToString();
                else if (subTab == LeagueSubTab.Gloves) primaryVal = r.cleanSheets.ToString();
                else if (subTab == LeagueSubTab.Ratings) primaryVal = r.apps > 0 ? r.averageRating.ToString("0.00") : "—";
                else primaryVal = r.goals.ToString();

                AddCell(rowBg.transform, primaryVal, 56f, r.isUser || i == 0 ? UIStyle.AccentGold : UIStyle.AccentEmerald, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            }
        }

        private void BuildLeagueTeamStatsView(Transform content, string lgName, string leagueId, CareerSaveData s)
        {
            LeagueTeamAnalytics an = _engine.GetLeagueTeamAnalytics(leagueId);
            UIStyle.CreateCard("AnHero", content, out _, 20, 10f, elevated: true);
            Transform ah = content.Find("AnHero");
            UIStyle.CreateEyebrow(ah, $"{lgName.ToUpperInvariant()}  •  LEAGUE ANALYTICS", UIStyle.AccentGold);
            RectTransform kpiRow = UIStyle.CreateHorizontalRow("Kpi", ah, 8f);
            AddCleanStatColumn(kpiRow, "TOTAL GOALS", an.totalGoals.ToString(), UIStyle.AccentEmerald);
            AddCleanStatColumn(kpiRow, "GOALS / MATCH", an.avgGoalsPerMatch.ToString("0.00"), UIStyle.AccentGold);
            AddCleanStatColumn(kpiRow, "CLEAN SHEETS", an.totalCleanSheets.ToString(), UIStyle.AccentSky);

            UIStyle.CreateDivider(ah);
            UIStyle.CreateText("BA", ah, $"Best Attack:   {an.bestAttackClub}  ({an.bestAttackGoals} GF)", 18, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BD", ah, $"Best Defense:  {an.bestDefenseClub}  ({an.bestDefenseConceded} GA)", 18, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("BF", ah, $"Hottest Form:  {an.topFormClub}  [{an.topFormString}]", 18, UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);

            UIStyle.CreateCard("TeamBreakdown", content, out _, 18, 6f);
            Transform tb = content.Find("TeamBreakdown");
            UIStyle.CreateEyebrow(tb, "CLUB ATTACK, DEFENSE & CLEAN SHEETS (TAP CLUB FOR SQUAD)");
            UIStyle.CreateDivider(tb, 2f);

            List<ClubStanding> tbl = _engine.GetSortedStandingsByLeague(leagueId);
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
                hlg.padding = new RectOffset(6, 6, 4, 4);
                hlg.spacing = 6f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                UIStyle.CreateClubCrest("Cr", rowImg.transform, cfg, 30f, s.GetClubTier(cid));
                Text cn = AddCell(rowImg.transform, row.clubName, 120f, isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, isUser ? FontStyle.Bold : FontStyle.Normal);
                cn.GetComponent<LayoutElement>().flexibleWidth = 1f;
                AddCell(rowImg.transform, $"OVR {s.GetClubRating(cid)}", 66f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowImg.transform, $"{row.goalsFor}GF", 48f, UIStyle.AccentEmerald, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowImg.transform, $"{row.goalsAgainst}GA", 48f, UIStyle.DangerText, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                AddCell(rowImg.transform, $"{row.cleanSheets}CS", 46f, UIStyle.AccentSky, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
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
            hlg.padding = new RectOffset(6, 6, 4, 4);
            hlg.spacing = 5f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            FontStyle fs = highlight ? FontStyle.Bold : FontStyle.Normal;
            AddCell(rowImg.transform, pos, 28f, rankCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            if (club != null) UIStyle.CreateClubCrest("Cr", rowImg.transform, club, 30f, tier);
            else AddCell(rowImg.transform, "", 30f, Color.clear, TextAnchor.MiddleCenter, FontStyle.Normal);

            Text clubTxt = AddCell(rowImg.transform, clubName, 120f, highlight ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, fs);
            clubTxt.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(rowImg.transform, p, 32f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs, useMono: true);
            AddCell(rowImg.transform, gd, 44f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, fs, useMono: true);
            Text formCell = AddCell(rowImg.transform, form, 82f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            formCell.supportRichText = true;
            AddCell(rowImg.transform, pts, 42f, highlight ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
        }

        private static string FormatColorCodedForm(List<string> recentForm)
        {
            if (recentForm == null || recentForm.Count == 0) return "—";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < recentForm.Count; i++)
            {
                string f = recentForm[i];
                if (f == "W") sb.Append("<color=#B6FF1A>W</color>");
                else if (f == "D") sb.Append("<color=#A3B5AC>D</color>");
                else if (f == "L") sb.Append("<color=#EF4444>L</color>");
                else sb.Append(f);
            }
            return sb.ToString();
        }

        private Text AddCell(Transform parent, string text, float width, Color color, TextAnchor align, FontStyle style, bool useMono = false)
        {
            Text t = UIStyle.CreateText("C", parent, text, 16, color, align, style, useMono: useMono);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = 16;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            return t;
        }

        private void BuildCupBracketSection(Transform content, CareerSaveData s)
        {
            // 1. Country Domestic Cup
            UIStyle.CreateCard("FACard", content, out _, 20, 10f);
            Transform fa = content.Find("FACard");
            RectTransform fh = UIStyle.CreateHorizontalRow("FH", fa, 14f, false);
            UIStyle.CreateArtThumbnail("FIc", fh, "trophy_continental_poty", 76f, UIStyle.AccentCyanFocus);
            RectTransform fCol = UIStyle.CreateRect("FCol", fh);
            fCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup fv = fCol.gameObject.AddComponent<VerticalLayoutGroup>();
            fv.spacing = 4f;
            UIStyle.CreateEyebrow(fCol, "DOMESTIC KNOCKOUT CUP");
            UIStyle.CreateText("FAT", fCol, _engine.GetDomesticCupName(), 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            string faRound = s.nationalCup.userRoundReached == 4 ? "CHAMPIONS!"
                : (s.nationalCup.userEliminated
                    ? $"Eliminated (Champion: {_world.TryGetClub(s.nationalCup.championClubId)?.name ?? "TBD"})"
                    : (s.nationalCup.userRoundReached == 3 ? "Final (Week 33)" : (s.nationalCup.userRoundReached == 2 ? "Semi-Final (Week 24)" : "Quarter-Final (Week 12)")));
            UIStyle.CreateText("FAD", fCol, $"Status: {faRound}", 17, s.nationalCup.userEliminated ? UIStyle.DangerText : UIStyle.AccentEmerald);

            // 2. All 3 Continental Champions Cups (UCL, AFC Elite, Copa Americas)
            Confederation[] confs = { Confederation.UEFA, Confederation.AFC, Confederation.Americas };
            for (int c = 0; c < confs.Length; c++)
            {
                Confederation conf = confs[c];
                CupBracketState cup = _engine.GetContinentalBracket(conf);
                string cTitle = WorldConfig.GetContinentalCupTitle(conf);

                UIStyle.CreateCard($"Cont_{conf}", content, out _, 18, 8f);
                Transform card = content.Find($"Cont_{conf}");
                RectTransform ch = UIStyle.CreateHorizontalRow("CH", card, 14f, false);
                string confArt = conf == Confederation.UEFA ? "trophy_continental" : (conf == Confederation.AFC ? "trophy_euro_intl" : "trophy_playmaker");
                UIStyle.CreateArtThumbnail("CIc", ch, confArt, 72f, UIStyle.AccentGold);
                RectTransform cCol = UIStyle.CreateRect("CCol", ch);
                cCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup cv = cCol.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.spacing = 3f;
                UIStyle.CreateEyebrow(cCol, $"{conf} CONTINENTAL CHAMPIONSHIP", UIStyle.AccentGold);
                UIStyle.CreateText("Title", cCol, cTitle, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

                if (cup == null || !cup.active || string.IsNullOrEmpty(cup.competitionId))
                {
                    UIStyle.CreateText("Wait", cCol, "8-Club Quarter-Final bracket seeds after League Week 38.", 16, UIStyle.TextSecondary);
                }
                else
                {
                    RenderBracketLines(card, cup);
                }
            }

            // 3. FIFA Club World Cup
            UIStyle.CreateCard("CWCCard", content, out _, 18, 8f, UIStyle.PrestigeSurface);
            Transform cwc = content.Find("CWCCard");
            RectTransform cwch = UIStyle.CreateHorizontalRow("CWCH", cwc, 14f, false);
            UIStyle.CreateArtThumbnail("CWCIc", cwch, "trophy_club_worldcup", 76f, UIStyle.AccentGold);
            RectTransform cwcCol = UIStyle.CreateRect("CWCCol", cwch);
            cwcCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup cwcv = cwcCol.gameObject.AddComponent<VerticalLayoutGroup>();
            cwcv.spacing = 3f;
            UIStyle.CreateEyebrow(cwcCol, "INTERCONTINENTAL WORLD CROWN (WEEKS 42–43)", UIStyle.AccentGold);
            UIStyle.CreateText("CWCT", cwcCol, "FIFA Club World Cup", 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (s.clubWorldCup == null || !s.clubWorldCup.active)
                UIStyle.CreateText("CWCWait", cwcCol, "Champions of UEFA, AFC Elite & Copa Americas clash in Weeks 42–43!", 16, UIStyle.TextSecondary);
            else
                RenderBracketLines(cwc, s.clubWorldCup);

            // 4. FIFA International Ecosystem + Live 4-Team Group Table!
            UIStyle.CreateCard("WCCard", content, out _, 20, 10f);
            Transform wc = content.Find("WCCard");
            RectTransform wh = UIStyle.CreateHorizontalRow("WH", wc, 14f, false);
            UIStyle.CreateArtThumbnail("WIc", wh, "trophy_worldcup", 78f, UIStyle.AccentGold);
            RectTransform wCol = UIStyle.CreateRect("WCol", wh);
            wCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup wv = wCol.gameObject.AddComponent<VerticalLayoutGroup>();
            wv.spacing = 4f;
            NationConfig myNat = _world.GetNation(s.nationality);
            UIStyle.CreateEyebrow(wCol, $"FIFA INTERNATIONAL  •  {s.nationality.ToUpperInvariant()} ({myNat.confederation} OVR {myNat.rating})", UIStyle.AccentGold);
            UIStyle.CreateText("WT", wCol, "National Team & 4-Year FIFA Cycle", 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            string statusTxt = s.international.calledUp
                ? (s.international.isWonderkidSeniorFastTrack ? "GENERATIONAL WONDERKID SENIOR CALL-UP!" : "Senior National Team Active")
                : (s.international.calledUpYouth ? "U-20 / U-23 Youth Squad Active" : $"Uncalled (Senior Req ~OVR {Mathf.Max(60, myNat.rating - 6)})");
            UIStyle.CreateText("WInfo", wCol,
                $"{statusTxt}{(s.international.isCaptain ? " • CAPTAIN (C)" : "")}\n" +
                $"Senior: {s.international.caps} Caps, {s.international.goals}G, {s.international.assists}A  •  U-23: {s.international.youthCaps} Caps  •  Titles: {s.international.worldCupTitles} WC / {s.international.continentalTitles} Cont / {s.international.aseanTitles} AFF",
                16, UIStyle.TextSecondary);

            if (s.worldCup != null && s.worldCup.userGroupTable != null && s.worldCup.userGroupTable.Count > 0)
            {
                UIStyle.CreateDivider(wc);
                UIStyle.CreateEyebrow(wc, $"{s.worldCup.tournamentName.ToUpperInvariant()}  •  GROUP A STANDINGS", UIStyle.AccentCyanFocus);
                List<InternationalGroupRow> grp = _engine.GetSortedInternationalGroup();
                for (int i = 0; i < grp.Count; i++)
                {
                    InternationalGroupRow gr = grp[i];
                    RectTransform grRow = UIStyle.CreateHorizontalRow($"GR_{i}", wc, 8f, false);
                    Color rCol = i < 2 ? UIStyle.AccentEmerald : UIStyle.DangerText;
                    AddCell(grRow, $"{i + 1}.", 28f, rCol, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
                    UIStyle.CreateFlagIcon("Flg", grRow, gr.nation, 36f, 24f);
                    Text gn = UIStyle.CreateText("N", grRow, gr.nation, 18, gr.nation == s.nationality ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, gr.nation == s.nationality ? FontStyle.Bold : FontStyle.Normal);
                    gn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    AddCell(grRow, $"{gr.played}P", 40f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Normal, useMono: true);
                    string gd = gr.GoalDifference >= 0 ? $"+{gr.GoalDifference}" : gr.GoalDifference.ToString();
                    AddCell(grRow, gd, 46f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Normal, useMono: true);
                    AddCell(grRow, $"{gr.points} PTS", 74f, UIStyle.AccentGold, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
                }

                if (s.worldCup.knockoutBracketLines != null && s.worldCup.knockoutBracketLines.Count > 0)
                {
                    UIStyle.CreateDivider(wc);
                    UIStyle.CreateEyebrow(wc, "KNOCKOUT STAGE RESULTS", UIStyle.AccentGold);
                    for (int i = 0; i < s.worldCup.knockoutBracketLines.Count; i++)
                        UIStyle.CreateText($"KO_{i}", wc, s.worldCup.knockoutBracketLines[i], 16, UIStyle.TextPrimary, useMono: true);
                }
            }
        }

        private void RenderBracketLines(Transform card, CupBracketState cup)
        {
            UIStyle.CreateDivider(card);
            if (cup.qfHomeIds != null && cup.qfHomeIds.Count == 4)
            {
                for (int q = 0; q < 4; q++)
                {
                    string sc = cup.qfPlayed ? $"{cup.qfHomeGoals[q]}-{cup.qfAwayGoals[q]}" : "vs";
                    UIStyle.CreateText($"QF_{q}", card, $"QF {q + 1}: {_world.TryGetClub(cup.qfHomeIds[q])?.shortName} {sc} {_world.TryGetClub(cup.qfAwayIds[q])?.shortName}", 16, UIStyle.TextSecondary, useMono: true);
                }
            }
            if (!string.IsNullOrEmpty(cup.semi1HomeId))
                UIStyle.CreateText("S1", card, $"SF 1: {_world.TryGetClub(cup.semi1HomeId)?.name} {(cup.semi1Played ? $"{cup.semi1HomeGoals}-{cup.semi1AwayGoals}" : "vs")} {_world.TryGetClub(cup.semi1AwayId)?.name}", 18, UIStyle.TextPrimary);
            if (!string.IsNullOrEmpty(cup.semi2HomeId))
                UIStyle.CreateText("S2", card, $"SF 2: {_world.TryGetClub(cup.semi2HomeId)?.name} {(cup.semi2Played ? $"{cup.semi2HomeGoals}-{cup.semi2AwayGoals}" : "vs")} {_world.TryGetClub(cup.semi2AwayId)?.name}", 18, UIStyle.TextPrimary);
            if (!string.IsNullOrEmpty(cup.finalHomeId))
                UIStyle.CreateText("Fin", card, $"FINAL: {_world.TryGetClub(cup.finalHomeId)?.name} {(cup.finalPlayed ? $"{cup.finalHomeGoals}-{cup.finalAwayGoals}" : "vs")} {_world.TryGetClub(cup.finalAwayId)?.name}", 18, UIStyle.AccentCyanFocus, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (!string.IsNullOrEmpty(cup.championClubId))
                UIStyle.CreateText("Ch", card, $"CHAMPION: {_world.TryGetClub(cup.championClubId)?.name}", 20, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold);
        }
    }
}
