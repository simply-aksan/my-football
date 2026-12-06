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
        // 5. EDITORIAL MODALS (PLAYER PROFILE, POST-MATCH, CEREMONY, RETIRED, JOBS)
        // =====================================================================
        private void ShowPlayerProfileModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            Transform card = OpenModalCard(s.manager.isActive ? "MANAGER PROFILE" : "PLAYER PROFILE", "bg_locker_room");

            PlayerCardWidget.Build(card, s.playerName, s.nationality, s.position,
                s.manager.isActive ? s.GetClubRating(s.manager.clubId) : s.GetOverall(),
                s.stats, _engine.GetUserClub(), _engine.GetUserDivisionTier(), s.manager.isActive, height: 350f, avatarArtKey: s.GetAvatarArtKey());

            RadarChartGraphic.BuildWidget(card, s.stats, height: 235f);

            UIStyle.CreateText("OwnInfo", card, $"Career: {s.careerAppearances} Apps • {s.careerGoals}G • {s.careerAssists}A • {s.awards.Count} Honors • Agent Tier {s.agentTier}", 17, UIStyle.TextSecondary, TextAnchor.MiddleCenter, useMono: true);
            UIStyle.CreateSecondaryButton("CloseProf", card, "Close", CloseModal, 62f);
        }

        private void ShowPostMatchModal(MatchOutcome o)
        {
            if (o == null) return;
            Transform card = OpenModalCard(o.isWorldCupMatch ? "WORLD CUP FULL TIME" : "FULL TIME REPORT", "bg_matchday_tunnel");
            string hName = !string.IsNullOrEmpty(o.fixture.homeDisplayName) ? o.fixture.homeDisplayName : _world.GetClub(o.fixture.homeClubId)?.name;
            string aName = !string.IsNullOrEmpty(o.fixture.awayDisplayName) ? o.fixture.awayDisplayName : _world.GetClub(o.fixture.awayClubId)?.name;

            UIStyle.CreateText("Score", card, $"{o.homeGoals}  —  {o.awayGoals}", 56, UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
            UIStyle.CreateText("Teams", card, $"{hName}  vs  {aName}", 20, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyle.CreateDivider(card);

            if (o.isManagerMatch) UIStyle.CreateText("MRes", card, "Squad morale, club budget & board confidence updated.", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            else if (o.userPlayed)
            {
                string motm = o.userMotm ? "   ★ MAN OF THE MATCH" : "";
                UIStyle.CreateText("Stats", card, $"Rating {o.userRating:0.0}{motm}\n{o.userGoals} Goals   •   {o.userAssists} Assists   •   +{Mathf.RoundToInt(o.xpEarned * _mod.xpMultiplier * _engine.GetShopXpMultiplier())} XP", 20, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
                if (!string.IsNullOrEmpty(o.objectivesSummary))
                {
                    UIStyle.CreateDivider(card);
                    UIStyle.CreateEyebrow(card, $"MATCH OBJECTIVES ({o.objectivesCompletedCount}/3)", o.objectivesCompletedCount == 3 ? UIStyle.AccentEmerald : UIStyle.AccentGold, TextAnchor.MiddleCenter);
                    UIStyle.CreateText("ObjSum", card, o.objectivesSummary, 16, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
                }
                if (o.maverickEarned > 0 || o.virtuosoEarned > 0 || o.heartbeatEarned > 0)
                {
                    UIStyle.CreateText("PersEarn", card, $"Personality: +{o.maverickEarned} Maverick  •  +{o.virtuosoEarned} Virtuoso  •  +{o.heartbeatEarned} Heartbeat", 15, UIStyle.AccentSky, TextAnchor.MiddleCenter, useMono: true);
                }
            }
            else UIStyle.CreateText("NoPlay", card, "You did not feature in this fixture.", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);

            UIStyle.CreatePrimaryButton("OkBtn", card, "CONTINUE", CloseModal, 72f);
        }

        private void ShowClubSquadModal(string clubId)
        {
            CareerSaveData s = _engine.Save;
            ClubConfig club = _world.GetClub(clubId);
            if (s == null || club == null) return;

            int tier = s.GetClubTier(clubId);
            int rating = s.GetClubRating(clubId);
            int fac = s.GetClubFacilities(clubId, club.facilities);
            DivisionConfig div = _world.GetDivision(tier);
            List<SquadMember> squad = _engine.GetClubSquad(clubId);

            RectTransform scrollContent = OpenScrollableModalCard("CLUB & SQUAD INSPECTOR");
            RectTransform hdr = UIStyle.CreateHorizontalRow("CHdr", scrollContent, 14f, false);
            UIStyle.CreateClubCrest("CCr", hdr, club, 72f, tier);
            RectTransform col = UIStyle.CreateRect("Col", hdr);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.spacing = 4f;
            UIStyle.CreateEyebrow(col, $"{(div != null ? div.name.ToUpperInvariant() : "LEAGUE")}  •  OVR {rating}  •  FAC LV.{fac}/5", UIStyle.AccentEmerald);
            UIStyle.CreateText("CN", col, club.name, 26, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            // Show current standing record + recent form if found
            List<ClubStanding> standings = _engine.GetSortedStandings(tier);
            for (int i = 0; i < standings.Count; i++)
            {
                if (standings[i].clubId == clubId)
                {
                    ClubStanding st = standings[i];
                    string formStr = (st.recentForm != null && st.recentForm.Count > 0) ? string.Join(" ", st.recentForm) : "—";
                    UIStyle.CreateText("CRec", col, $"Rank #{i + 1}  •  {st.won}W-{st.drawn}D-{st.lost}L ({st.points} pts)  •  Form: {formStr}", 16, UIStyle.TextSecondary, useMono: true);
                    break;
                }
            }

            if (!s.manager.isActive && clubId != s.contract.clubId)
            {
                bool alreadyTarget = s.targetClub != null && s.targetClub.clubId == clubId;
                UIStyle.CreatePrestigeButton("SetTgtBtn", scrollContent,
                    alreadyTarget ? "CURRENT DREAM TARGET CLUB ★" : $"SET {club.shortName} AS DREAM TARGET CLUB", () =>
                    {
                        ShowToast(_engine.SetTargetClub(clubId));
                        ConfigAndSaveService.SaveCareer(s);
                        CloseModal();
                        RefreshCareerHub();
                    }, 60f);
            }

            UIStyle.CreateDivider(scrollContent);
            RenderSquadRosterInto(scrollContent, squad, "");
            UIStyle.CreateSecondaryButton("CloseSq", scrollContent, "Close", CloseModal, 60f);
        }

        private void ShowTargetClubPickerModal()
        {
            CareerSaveData s = _engine.Save;
            if (s == null) return;
            RectTransform scrollContent = OpenScrollableModalCard("CHOOSE DREAM TARGET CLUB");
            UIStyle.CreateText("Info", scrollContent, "Select your dream destination across any division. Your Agent will assign 3 concrete milestones to unlock a guaranteed bid!", 17, UIStyle.TextSecondary);

            for (int tier = 1; tier <= 3; tier++)
            {
                DivisionConfig div = _world.GetDivision(tier);
                UIStyle.CreateDivider(scrollContent, 4f);
                UIStyle.CreateEyebrow(scrollContent, div != null ? div.name.ToUpperInvariant() : $"DIVISION {tier}", tier == 1 ? UIStyle.AccentGold : UIStyle.AccentEmerald);

                for (int i = 0; i < _world.clubs.Count; i++)
                {
                    ClubConfig c = _world.clubs[i];
                    if (s.GetClubTier(c.id) != tier || c.id == s.contract.clubId) continue;
                    string cid = c.id;
                    int rtg = s.GetClubRating(cid);
                    RectTransform r = UIStyle.CreateHorizontalRow($"TP_{cid}", scrollContent, 10f, false);
                    UIStyle.CreateClubCrest("Cr", r, c, 44f, tier);
                    Text nm = UIStyle.CreateText("N", r, $"{c.name}  (OVR {rtg})", 19, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    nm.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    Button pick = UIStyle.CreateSecondaryButton("Pick", r, "TARGET", () =>
                    {
                        ShowToast(_engine.SetTargetClub(cid));
                        ConfigAndSaveService.SaveCareer(s);
                        CloseModal();
                        RefreshCareerHub();
                    }, 48f);
                    pick.GetComponent<LayoutElement>().minWidth = 128f;
                    pick.GetComponent<LayoutElement>().preferredWidth = 128f;
                }
            }
            UIStyle.CreateGhostButton("CancelPick", scrollContent, "Cancel", UIStyle.TextSecondary, CloseModal, 56f);
        }

        private RectTransform OpenScrollableModalCard(string title)
        {
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(true);

            Image dim = UIStyle.CreatePanel("Dim", _modalLayer, new Color(0f, 0f, 0f, 0.86f), false);
            UIStyle.StretchFill(dim.rectTransform);

            Image shell = UIStyle.CreatePanel("ModalShell", _modalLayer, UIStyle.SurfaceElevated, true);
            Sprite sp = UIStyle.LoadUISprite("card_elevated");
            if (sp != null) { shell.sprite = sp; shell.type = Image.Type.Sliced; shell.color = Color.white; }

            RectTransform rt = shell.rectTransform;
            rt.anchorMin = new Vector2(0.04f, 0.06f);
            rt.anchorMax = new Vector2(0.96f, 0.94f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            shell.gameObject.AddComponent<PanelFadeIn>();

            ScrollRect sr = UIStyle.CreateVerticalScrollView("ModalScroll", shell.transform, out RectTransform content, 12f, 20);
            UIStyle.StretchFill(sr.GetComponent<RectTransform>());
            UIStyle.CreateEyebrow(content, title, UIStyle.AccentGold, TextAnchor.MiddleCenter);
            return content;
        }

        private void ShowSeasonSummaryModal()
        {
            Transform card = OpenModalCard($"SEASON {_engine.Save.seasonNumber} AWARDS CEREMONY", "bg_awards_gala");
            RectTransform icRow = UIStyle.CreateHorizontalRow("CerIcons", card, 14f, false);
            UIStyle.CreateArtThumbnail("T1", icRow, "trophy_ballondor", 76f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("T2", icRow, "trophy_continental", 76f, UIStyle.BorderHairline);
            UIStyle.CreateArtThumbnail("T3", icRow, "trophy_goldenboot", 76f, UIStyle.AccentGold);

            UIStyle.CreateText("Body", card, _engine.Save.pendingSeasonSummaryText, 19, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            UIStyle.CreatePrimaryButton("NextSeasonBtn", card, "BEGIN NEXT SEASON", () =>
            {
                _engine.StartNextSeason();
                _leagueFilterTier = _engine.GetUserDivisionTier();
                ConfigAndSaveService.SaveCareer(_engine.Save);
                CloseModal();
                RefreshCareerHub();
            }, 74f);
        }

        private void ShowRetiredModal()
        {
            CareerSaveData s = _engine.Save;
            Transform card = OpenModalCard("HALL OF FAME  •  CAREER LEGACY", "bg_awards_gala");
            RectTransform r = UIStyle.CreateHorizontalRow("HR", card, 14f, false);
            UIStyle.CreateArtThumbnail("A", r, "trophy_ballondor", 84f, UIStyle.AccentGold);
            UIStyle.CreateArtThumbnail("B", r, "trophy_worldcup", 84f, UIStyle.AccentGold);

            UIStyle.CreateText("Legacy", card,
                $"{s.playerName} ({s.position})  •  {s.nationality}\n" +
                $"Retired Age {s.age} ({s.seasonNumber} Seasons)  •  Final OVR {s.GetOverall()}\n" +
                $"{s.careerAppearances} Apps  •  {s.careerGoals} Goals  •  {s.careerAssists} Assists\n" +
                $"{s.international.caps} Int'l Caps  •  {s.international.worldCupTitles} World Cups\n" +
                $"{s.awards.Count} Honors  •  Net Worth ${s.money:N0}",
                20, UIStyle.TextPrimary, TextAnchor.MiddleCenter);

            UIStyle.CreatePrimaryButton("GoMgr", card, "TRANSITION TO MANAGER CAREER", ShowManagerJobModal, 74f);
            UIStyle.CreateSecondaryButton("BackTitle", card, "Return to Save Slots", ShowTitleScreen, 64f);
        }

        private void ShowManagerJobModal()
        {
            Transform card = OpenModalCard("MANAGERIAL OFFERS", "km_touchline");
            List<ManagerJobOffer> offers = _engine.Save.manager.jobOffers;
            if (offers == null || offers.Count == 0) offers = _engine.GenerateManagerJobOffers();

            UIStyle.CreateText("Intro", card, "Select a club to take over as Head Coach:", 19, UIStyle.TextSecondary, TextAnchor.MiddleCenter);
            for (int i = 0; i < offers.Count; i++)
            {
                ManagerJobOffer job = offers[i];
                string cid = job.clubId;
                UIStyle.CreateSecondaryButton($"Job_{cid}", card, $"{job.clubName}  (Div {job.divisionTier} • OVR {job.clubRating})\nTransfer Budget: ${job.transferBudget:N0}", () =>
                {
                    string res = _engine.StartManagerCareer(cid);
                    _leagueFilterTier = _engine.GetUserDivisionTier();
                    _activeTab = CareerTab.Home;
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    CloseModal();
                    ShowToast(res);
                    RefreshCareerHub();
                }, 80f);
            }
            UIStyle.CreateGhostButton("CancelMgr", card, "Cancel", UIStyle.TextSecondary, CloseModal, 56f);
        }

        private Transform OpenModalCard(string title, string bgArtKey = null)
        {
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(true);

            Image dim = UIStyle.CreatePanel("Dim", _modalLayer, new Color(0f, 0f, 0f, 0.84f), false);
            UIStyle.StretchFill(dim.rectTransform);

            Transform card;
            if (!string.IsNullOrEmpty(bgArtKey))
            {
                card = UIStyle.CreateIllustratedCard("ModalCard", _modalLayer, bgArtKey, out _, pad: 24, spacing: 14f, scrimAlpha: 0.78f);
            }
            else
            {
                Image cardImg = UIStyle.CreateCard("ModalCard", _modalLayer, out _, 24, 14f, elevated: true);
                card = cardImg.transform;
            }

            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.08f);
            rt.anchorMax = new Vector2(0.95f, 0.92f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            card.gameObject.AddComponent<PanelFadeIn>();

            UIStyle.CreateEyebrow(card, title, UIStyle.AccentGold, TextAnchor.MiddleCenter);
            return card;
        }

        private void CloseModal()
        {
            if (_modalLayer == null) return;
            ClearContainer(_modalLayer);
            _modalLayer.gameObject.SetActive(false);
        }

    }
}