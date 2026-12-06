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
        // FC 26 / FC 27 SQUAD HUB: 4-3-3 PITCH XI + 18-PLAYER ROSTER
        // + TRANSFER ROOM NEGOTIATIONS + TROPHY HONORS
        // =====================================================================
        private void BuildClubTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            int tier = _engine.GetUserDivisionTier();

            // Locker Room Hero framing the FUT-Style Player Card + Edit Appearance Studio Button!
            Transform locker = UIStyle.CreateIllustratedCard("LockerHero", content, "bg_locker_room", out _, pad: 18, spacing: 8f, scrimAlpha: 0.60f);
            PlayerCardWidget.Build(locker, s.playerName, s.nationality, s.position,
                s.manager.isActive ? s.GetClubRating(s.manager.clubId) : s.GetOverall(),
                s.stats, club, tier, s.manager.isActive, height: 335f, avatarArtKey: s.GetAvatarArtKey(), customAppearance: s.appearance);

            RectTransform editBar = UIStyle.CreateHorizontalRow("EditBar", locker, 10f, false);
            UIStyle.CreateFlagIcon("MyNatFlag", editBar, s.nationality, 44f, 30f);
            Text originInfo = UIStyle.CreateText("OrigInfo", editBar, $"{s.nationality}  •  Age {s.age}  •  {ConfigAndSaveService.GetOriginStoryTitle(s.originStory)}", 16, UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold);
            originInfo.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button editLookBtn = UIStyle.CreateSecondaryButton("EditLook", editBar, "Customize Look", ShowEditAppearanceModal, 46f);
            editLookBtn.GetComponent<LayoutElement>().minWidth = 200f;

            // 4-Tab FC 26/27 Squad Hub Switcher: PITCH XI | ROSTER (18) | TRANSFER ROOM | HONORS
            RectTransform cTabs = UIStyle.CreateHorizontalRow("ClubSubTabs", content, 6f);
            ClubSubTab[] subVals = { ClubSubTab.PitchXI, ClubSubTab.MySquad, ClubSubTab.ContractTarget, ClubSubTab.Honors };
            string[] subLbls = { "PITCH XI", "ROSTER", "TRANSFERS", "HONORS" };
            for (int i = 0; i < subVals.Length; i++)
            {
                ClubSubTab st = subVals[i];
                bool active = st == _clubSubTab;
                UIStyle.CreateButton($"CS_{st}", cTabs, subLbls[i],
                    active ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard,
                    active ? UIStyle.AccentCyanFocus : UIStyle.TextMuted, 15,
                    () => { _clubSubTab = st; RefreshCareerHub(); }, 52f);
            }

            if (_clubSubTab == ClubSubTab.PitchXI)
            {
                BuildMyClubPitchSection(content, s, club, tier);
                return;
            }
            if (_clubSubTab == ClubSubTab.MySquad)
            {
                BuildMyClubSquadSection(content, s, club, tier);
                return;
            }
            if (_clubSubTab == ClubSubTab.Honors)
            {
                BuildClubHonorsSection(content, s);
                return;
            }

            // --- TRANSFER ROOM & DREAM TARGET CLUB SECTION ---
            Transform cCard = UIStyle.CreateIllustratedCard("ContractCard", content, "evt_contract_signing", out _, pad: 20, spacing: 10f, scrimAlpha: 0.74f);
            RectTransform cTop = UIStyle.CreateHorizontalRow("CTop", cCard, 14f, false);
            UIStyle.CreateClubCrest("CCrest", cTop, club, 60f, tier);
            RectTransform ccCol = UIStyle.CreateRect("CCol", cTop);
            ccCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup ccv = ccCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ccv.spacing = 3f;
            UIStyle.CreateEyebrow(ccCol, s.manager.isActive ? "CURRENT CLUB (MANAGER)" : $"ACTIVE CONTRACT  •  {s.contract.role.ToString().ToUpperInvariant()}", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("CTitle", ccCol, club?.name ?? "Club", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (s.manager.isActive)
            {
                UIStyle.CreateText("CInfo", cCard, $"Record: {s.manager.totalWins}W-{s.manager.totalDraws}D-{s.manager.totalLosses}L  •  {s.manager.managerTrophies} Trophies  •  {(s.manager.ownsClub ? "Majority Owner" : "Head Coach")}", 18, UIStyle.TextSecondary, useMono: true);
            }
            else
            {
                int invPay = _engine.GetWeeklyInvestmentIncome();
                UIStyle.CreateText("CInfo", cCard, $"Wage ${s.contract.weeklySalary:N0}/wk  •  Goal Bonus ${s.contract.goalBonus:N0}  •  {s.contract.weeksRemaining}w left" + (invPay > 0 ? $"\nOff-Pitch Business Income: +${invPay:N0}/wk" : ""), 17, UIStyle.TextSecondary, useMono: true);
                if (s.contractRenewalAvailable)
                {
                    UIStyle.CreatePrimaryButton("RenewBtn", cCard, $"SIGN EXTENSION (${s.renewalSalaryOffer:N0}/wk)", () =>
                    {
                        ShowToast(_engine.AcceptContractRenewal()); ConfigAndSaveService.SaveCareer(_engine.Save); RefreshCareerHub();
                    }, 64f);
                }
            }

            // DREAM / TARGET CLUB AGENT PATHWAY CARD
            if (!s.manager.isActive)
            {
                UIStyle.CreateCard("TargetCard", content, out _, 20, 10f, UIStyle.PrestigeSurface);
                Transform tc = content.Find("TargetCard");
                UIStyle.CreateEyebrow(tc, "PLAYER AGENT  •  DREAM TARGET CLUB PATHWAY", UIStyle.AccentGold);

                if (s.targetClub != null && !string.IsNullOrEmpty(s.targetClub.clubId))
                {
                    ClubConfig tCfg = _world.GetClub(s.targetClub.clubId);
                    RectTransform tTop = UIStyle.CreateHorizontalRow("TTop", tc, 14f, false);
                    UIStyle.CreateClubCrest("TCr", tTop, tCfg, 60f, s.targetClub.divisionTier);
                    RectTransform tCol = UIStyle.CreateRect("TCol", tTop);
                    tCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup tv = tCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    tv.spacing = 3f;
                    UIStyle.CreateText("TN", tCol, s.targetClub.clubName, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("TD", tCol, s.targetClub.offerSent
                        ? "MILESTONES MET! Official contract bid waiting in TransferRoom below!"
                        : $"Complete all 3 milestones to force a guaranteed TransferRoom bid from {s.targetClub.clubName}.", 16, s.targetClub.offerSent ? UIStyle.AccentEmerald : UIStyle.TextSecondary);

                    int curOvr = s.GetOverall();
                    int curContrib = s.targetClub.usesCleanSheets ? s.currentSeasonStats.cleanSheets : (s.currentSeasonStats.goals + s.currentSeasonStats.assists);
                    float curAvg = s.currentSeasonStats.AverageRating;

                    AddEditorialMetricBar(tc, "star", "Target Overall (OVR)", $"{curOvr} / {s.targetClub.targetOverall}", Mathf.Clamp01((float)curOvr / Mathf.Max(1, s.targetClub.targetOverall)), curOvr >= s.targetClub.targetOverall ? UIStyle.AccentEmerald : UIStyle.AccentGold);
                    AddEditorialMetricBar(tc, "ball", s.targetClub.usesCleanSheets ? "Season Clean Sheets" : "Season Goals + Assists", $"{curContrib} / {s.targetClub.targetContributions}", Mathf.Clamp01((float)curContrib / Mathf.Max(1, s.targetClub.targetContributions)), curContrib >= s.targetClub.targetContributions ? UIStyle.AccentEmerald : UIStyle.AccentSky);
                    AddEditorialMetricBar(tc, "bolt", "Season Avg Rating (Min 3 Apps)", $"{curAvg:0.00} / {s.targetClub.targetAvgRating:0.00}", Mathf.Clamp01(curAvg / Mathf.Max(0.1f, s.targetClub.targetAvgRating)), (s.currentSeasonStats.appearances >= 3 && curAvg >= s.targetClub.targetAvgRating) ? UIStyle.AccentEmerald : UIStyle.AccentGold);

                    RectTransform tBtns = UIStyle.CreateHorizontalRow("TBtns", tc, 10f);
                    UIStyle.CreateSecondaryButton("ViewTSq", tBtns, "Inspect Target Squad", () => ShowClubSquadModal(s.targetClub.clubId), 52f);
                    UIStyle.CreateSecondaryButton("ChgTgt", tBtns, "Change Target Club", ShowTargetClubPickerModal, 52f);
                }
                else
                {
                    UIStyle.CreateText("NoTgt", tc, "Pick any club in the world (Real Madrid, Barcelona, Liverpool, AC Milan, Ajax, Persib, etc.) and your Agent will build a 3-milestone transfer pathway!", 16, UIStyle.TextSecondary);
                    UIStyle.CreatePrestigeButton("PickTgt", tc, "CHOOSE DREAM TARGET CLUB", ShowTargetClubPickerModal, 62f);
                }
            }

            // FC 27 TRANSFER ROOM INBOX (WITH COUNTER-NEGOTIATION!)
            if (!s.manager.isActive)
            {
                UIStyle.CreateCard("OffersCard", content, out _, 20, 12f);
                Transform oCard = content.Find("OffersCard");
                UIStyle.CreateEyebrow(oCard, $"FC TRANSFER ROOM  •  ACTIVE OFFERS ({s.transferOffers.Count})", UIStyle.AccentCyanFocus);
                if (s.transferOffers.Count == 0) UIStyle.CreateText("NoOffers", oCard, "No active bids yet. Perform on the pitch, set a Dream Target Club, or hire a higher-tier Agent.", 17, UIStyle.TextMuted);
                else
                {
                    for (int i = 0; i < s.transferOffers.Count; i++)
                    {
                        if (i > 0) UIStyle.CreateDivider(oCard);
                        TransferOffer offer = s.transferOffers[i];
                        TransferOffer capturedOffer = offer;
                        string offerId = offer.id;
                        ClubConfig ocCfg = _world.GetClub(offer.clubId);
                        RectTransform oTop = UIStyle.CreateHorizontalRow($"OTop_{offerId}", oCard, 12f, false);
                        UIStyle.CreateClubCrest("OCrest", oTop, ocCfg, 52f, offer.divisionTier);
                        RectTransform oInfo = UIStyle.CreateRect("OInf", oTop);
                        oInfo.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                        VerticalLayoutGroup ov = oInfo.gameObject.AddComponent<VerticalLayoutGroup>();
                        ov.spacing = 3f;
                        UIStyle.CreateText("OName", oInfo, $"{offer.clubName}  (Div {offer.divisionTier} • OVR {offer.clubRating})", 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                        UIStyle.CreateText("OTerms", oInfo, $"${offer.weeklySalary:N0}/wk • ${offer.goalBonus:N0}/goal • Role: {offer.promisedRole}", 16, UIStyle.AccentGold, useMono: true);

                        RectTransform row = UIStyle.CreateHorizontalRow($"OBtns_{offerId}", oCard, 8f);
                        UIStyle.CreatePrimaryButton("Neg", row, "TRANSFER ROOM NEGOTIATE", () => ShowTransferRoomNegotiationModal(capturedOffer), 56f);
                        UIStyle.CreateSecondaryButton("Dec", row, "Decline", () =>
                        {
                            _engine.DeclineTransferOffer(offerId);
                            ConfigAndSaveService.SaveCareer(_engine.Save);
                            RefreshCareerHub();
                        }, 56f).GetComponent<LayoutElement>().preferredWidth = 140f;
                    }
                }
            }

            if (!s.manager.isActive)
            {
                UIStyle.CreateSecondaryButton("RetireBtn", content, "Retire & Enter Manager Mode", ShowRetireConfirmationModal, 62f);
            }
            else
            {
                UIStyle.CreateSecondaryButton("SwitchClubMgr", content, "Explore New Manager Offers", () =>
                {
                    _engine.GenerateManagerJobOffers(); ShowManagerJobModal();
                }, 62f);
            }
        }

        private void BuildMyClubPitchSection(Transform content, CareerSaveData s, ClubConfig club, int tier)
        {
            List<SquadMember> squad = _engine.GetClubSquad(s.ActiveClubId);
            int rank = _engine.GetUserClubStandingRank();
            int teamOvr = s.GetClubRating(s.ActiveClubId);
            int fac = s.GetClubFacilities(s.ActiveClubId, club != null ? club.facilities : 1);
            DivisionConfig div = _world.GetDivision(tier);
            SquadMember directRival = _engine.GetUserPositionRival();

            // Compact Club Identity + Position Battle Header
            UIStyle.CreateCard("PitchClubHdr", content, out _, 18, 8f);
            Transform mb = content.Find("PitchClubHdr");
            RectTransform mTop = UIStyle.CreateHorizontalRow("MTop", mb, 14f, false);
            UIStyle.CreateClubCrest("MCr", mTop, club, 60f, tier);
            RectTransform mCol = UIStyle.CreateRect("MCol", mTop);
            mCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup mv = mCol.gameObject.AddComponent<VerticalLayoutGroup>();
            mv.spacing = 3f;
            UIStyle.CreateEyebrow(mCol, $"{(div != null ? div.name.ToUpperInvariant() : "LEAGUE")}  •  RANK #{rank}  •  OVR {teamOvr}", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("MName", mCol, club?.name ?? "My Club", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (!s.manager.isActive && directRival != null)
            {
                bool starter = _engine.IsUserStarter();
                UIStyle.CreateText("RivBattle", mCol,
                    $"{(starter ? "STARTING XI" : "BENCH BATTLE")}: You ({s.GetOverall()}) vs {directRival.name} ({directRival.DynamicOverall})  •  Trust {Mathf.RoundToInt(s.coachTrust)}%  •  Fac Lv.{fac}/5",
                    15, starter ? UIStyle.AccentEmerald : UIStyle.AccentGold, useMono: true);
            }

            // Visual 4-3-3 Squad Formation Pitch + Bench Dock!
            SquadFormationPitchWidget.Build(content, squad, s, club, directRival != null ? directRival.id : "", tapped =>
            {
                string st = tapped.position == PlayerPosition.GK ? $"{tapped.seasonCleanSheets} Clean Sheets" : $"{tapped.seasonGoals}G / {tapped.seasonAssists}A";
                ShowToast($"#{tapped.shirtNumber} {tapped.name} ({tapped.position}, {tapped.age}y) • OVR {tapped.DynamicOverall} • {st}", 3.0f);
            });
        }

        private void BuildMyClubSquadSection(Transform content, CareerSaveData s, ClubConfig club, int tier)
        {
            List<SquadMember> squad = _engine.GetClubSquad(s.ActiveClubId);
            SquadMember directRival = _engine.GetUserPositionRival();

            UIStyle.CreateCard("SquadListCard", content, out _, 16, 6f);
            Transform sc = content.Find("SquadListCard");
            UIStyle.CreateEyebrow(sc, $"{club?.name.ToUpperInvariant()}  •  FULL 18-PLAYER SQUAD TABLE", UIStyle.AccentCyanFocus);
            RenderSquadRosterInto(sc, squad, directRival != null ? directRival.id : "");
        }

        private void RenderSquadRosterInto(Transform parent, List<SquadMember> squad, string rivalId)
        {
            UIStyle.CreateEyebrow(parent, "STARTING XI", UIStyle.AccentEmerald);
            AddSquadHeaderRow(parent);

            bool drewBenchHeader = false;
            for (int i = 0; i < squad.Count; i++)
            {
                SquadMember m = squad[i];
                if (!m.isStarter && !drewBenchHeader)
                {
                    drewBenchHeader = true;
                    UIStyle.CreateDivider(parent, 6f);
                    UIStyle.CreateEyebrow(parent, "SUBSTITUTES & RESERVES", UIStyle.TextMuted);
                    AddSquadHeaderRow(parent);
                }

                bool isRival = !string.IsNullOrEmpty(rivalId) && m.id == rivalId;
                Color bg = m.isUser
                    ? new Color(0.063f, 0.725f, 0.506f, 0.18f)
                    : (isRival ? new Color(0.961f, 0.620f, 0.043f, 0.10f) : (i % 2 == 0 ? Color.clear : new Color(1f, 1f, 1f, 0.025f)));

                Image row = UIStyle.CreatePanel($"SqRow_{i}", parent, bg, m.isUser);
                row.gameObject.AddComponent<LayoutElement>().minHeight = 50f;
                HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(6, 6, 4, 4);
                hlg.spacing = 6f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                Color posCol = GetPositionColor(m.position);
                AddCell(row.transform, m.position.ToString(), 50f, posCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

                string tag = m.isUser ? " [YOU]" : (isRival ? " [RIVAL]" : "");
                string nameStr = $"#{m.shirtNumber} {m.name}{tag} ({m.age}y)";
                Text nm = AddCell(row.transform, nameStr, 220f, m.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, m.isUser || isRival ? FontStyle.Bold : FontStyle.Normal);
                nm.GetComponent<LayoutElement>().flexibleWidth = 1f;

                string formStr = m.formDelta > 0 ? $"▲{m.formDelta}" : (m.formDelta < 0 ? $"▼{Mathf.Abs(m.formDelta)}" : "");
                Color ovrCol = m.formDelta > 0 ? UIStyle.AccentEmerald : (m.formDelta < 0 ? UIStyle.DangerText : UIStyle.AccentGold);
                AddCell(row.transform, $"{m.DynamicOverall}{formStr}", 68f, ovrCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

                string statStr = m.position == PlayerPosition.GK ? $"{m.seasonCleanSheets}CS" : $"{m.seasonGoals}G/{m.seasonAssists}A";
                AddCell(row.transform, statStr, 86f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Normal, useMono: true);

                string rtgStr = m.seasonApps > 0 ? m.AverageRating.ToString("0.0") : "—";
                AddCell(row.transform, rtgStr, 54f, m.AverageRating >= 7.4f ? UIStyle.AccentGold : UIStyle.TextSecondary, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            }
        }

        private void AddSquadHeaderRow(Transform parent)
        {
            RectTransform hdr = UIStyle.CreateHorizontalRow("SqHdr", parent, 6f, false);
            AddCell(hdr, "POS", 50f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            Text nm = AddCell(hdr, "PLAYER (AGE)", 220f, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            nm.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(hdr, "OVR", 68f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "STAT", 86f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "RTG", 54f, UIStyle.TextMuted, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
        }

        private static Color GetPositionColor(PlayerPosition p)
        {
            if (p == PlayerPosition.GK) return UIStyle.AccentGold;
            if (p == PlayerPosition.CB || p == PlayerPosition.LB || p == PlayerPosition.RB) return UIStyle.AccentSky;
            if (p == PlayerPosition.CDM || p == PlayerPosition.CM || p == PlayerPosition.CAM) return UIStyle.AccentEmerald;
            return new Color(0.97f, 0.45f, 0.45f, 1f);
        }

        private void BuildClubHonorsSection(Transform content, CareerSaveData s)
        {
            if (s.lastBallonDorRanking != null && s.lastBallonDorRanking.Count >= 3)
            {
                Transform bc = UIStyle.CreateIllustratedCard("BallonCard", content, "bg_awards_gala", out _, pad: 22, spacing: 10f, scrimAlpha: 0.56f);
                RectTransform bh = UIStyle.CreateHorizontalRow("BH", bc, 14f, false);
                UIStyle.CreateArtThumbnail("BIc", bh, "trophy_ballondor", 74f, UIStyle.AccentGold);
                RectTransform bCol = UIStyle.CreateRect("BCol", bh);
                bCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup bv = bCol.gameObject.AddComponent<VerticalLayoutGroup>();
                bv.spacing = 3f;
                UIStyle.CreateEyebrow(bCol, "WORLD FOOTBALLER OF THE YEAR", UIStyle.AccentGold);
                UIStyle.CreateText("BT", bCol, "Ballon d'Or Top 3", 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                for (int i = 0; i < 3; i++)
                {
                    BallonDorNominee n = s.lastBallonDorRanking[i];
                    UIStyle.CreateText($"BN_{i}", bc, $"#{i + 1}  {n.playerName} ({n.clubName}) — {n.votePoints} pts", 18, n.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, n.isUser ? FontStyle.Bold : FontStyle.Normal, useMono: true);
                }
            }

            UIStyle.CreateCard("AwardsCard", content, out _, 20, 10f);
            Transform awCard = content.Find("AwardsCard");
            UIStyle.CreateEyebrow(awCard, $"TROPHY CABINET & HONORS ({s.awards.Count})", UIStyle.AccentGold);
            UIStyle.CreateText("Totals", awCard, $"{s.careerAppearances} Apps  •  {s.careerGoals}G  •  {s.careerAssists}A  •  {s.potmCount} POTM  •  {s.careerTrophies} Trophies  •  {s.rivalryMatchesWon} Derbies Won", 16, UIStyle.TextSecondary, useMono: true);
            if (s.awards.Count == 0) UIStyle.CreateText("NoneAw", awCard, "Win POTM, Golden Boy, Golden Boot, FA Cup, League, Treble, World Cup, or Ballon d'Or.", 18, UIStyle.TextMuted);
            else
            {
                UIStyle.CreateDivider(awCard, 2f);
                int maxAwards = Mathf.Min(18, s.awards.Count);
                for (int i = s.awards.Count - 1; i >= s.awards.Count - maxAwards; i--)
                {
                    AwardRecord a = s.awards[i];
                    RectTransform aRow = UIStyle.CreateHorizontalRow($"Aw_{i}", awCard, 12f, false);
                    UIStyle.CreateArtThumbnail("AIc", aRow, string.IsNullOrEmpty(a.iconKey) ? "trophy_continental" : a.iconKey, 60f, a.category == AwardCategory.WorldHonor ? UIStyle.AccentGold : UIStyle.BorderHairline);
                    RectTransform aCol = UIStyle.CreateRect("ACol", aRow);
                    aCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup av = aCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    av.spacing = 2f;
                    UIStyle.CreateText("AT", aCol, $"[S{a.seasonNumber}] {a.title}", 19, a.category == AwardCategory.WorldHonor ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("AD", aCol, a.detail, 16, UIStyle.TextSecondary);
                }
            }

            if (s.seasonHistory.Count > 0)
            {
                UIStyle.CreateCard("HistCard", content, out _, 20, 8f);
                Transform hCard = content.Find("HistCard");
                UIStyle.CreateEyebrow(hCard, "SEASON HISTORY");
                for (int i = s.seasonHistory.Count - 1; i >= 0; i--)
                {
                    CareerSeasonRecord r = s.seasonHistory[i];
                    string st = r.isManagerSeason ? $"MGR {r.goals}W-{r.assists}D" : $"{r.appearances}A  {r.goals}G  {r.assists}Ast  ({r.averageRating:0.00})";
                    UIStyle.CreateText($"H_{i}", hCard, $"S{r.seasonNumber} ({r.age}y)  {r.clubName} [D{r.divisionTier} #{r.finalLeaguePosition}]  •  {st}", 17, UIStyle.TextSecondary, useMono: true);
                }
            }
        }
    }
}
