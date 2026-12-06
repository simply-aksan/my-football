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
        // v6.0 SQUAD, MARKET VALUE, LOAN HUB, TRANSFER ROOM & WORLD GALA HONORS
        // =====================================================================
        private void BuildClubTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            int tier = _engine.GetUserDivisionTier();
            LeagueConfig uLg = _engine.GetUserLeague();

            UIStyle.CreateEditorialPageHeader(content, "Explore", _clubSubTab == ClubSubTab.PitchXI ? "TACTICS" : "MY SQUAD",
                s.manager.isActive ? "HEAD COACH" : $"VAL ${FormatCompactNumber(s.marketValue)}", UIStyle.PrestigeSurface);

            Transform locker = UIStyle.CreateIllustratedCard("LockerHero", content, "bg_locker_room", out _, pad: 18, spacing: 8f, scrimAlpha: 0.64f);
            PortraitOutfitMode lockMode = s.manager.isActive ? PortraitOutfitMode.ManagerSuit : (s.worldCup != null && s.worldCup.active ? PortraitOutfitMode.NationalTeam : PortraitOutfitMode.AutoClub);
            PlayerCardWidget.Build(locker, s.playerName, s.nationality, s.position,
                s.manager.isActive ? s.GetClubRating(s.manager.clubId) : s.GetOverall(),
                s.stats, club, tier, s.manager.isActive, height: 316f, avatarArtKey: s.GetAvatarArtKey(),
                customAppearance: s.appearance, forcedOutfit: lockMode,
                showCaptainArmband: _engine.IsPlayerCaptainForOutfit(lockMode),
                showAging: s.age >= 32 && s.appearance != null && s.appearance.enableAging);

            RectTransform editBar = UIStyle.CreateHorizontalRow("EditBar", locker, 8f, false);
            UIStyle.CreateFlagIcon("MyNatFlag", editBar, s.nationality, 40f, 27f);
            string valTxt = s.manager.isActive ? "HEAD COACH" : $"VAL ${FormatCompactNumber(s.marketValue)}";
            Text originInfo = UIStyle.CreateText("OrigInfo", editBar, $"{s.nationality}  •  Age {s.age}  •  {valTxt}", 15, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
            originInfo.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button editLookBtn = UIStyle.CreatePrestigeButton("EditLook", editBar, "VIP Barber", ShowEditAppearanceModal, 48f);
            editLookBtn.GetComponent<LayoutElement>().minWidth = 166f;
            editLookBtn.GetComponent<LayoutElement>().preferredWidth = 166f;

            RectTransform cTabs = UIStyle.CreateHorizontalRow("ClubSubTabs", content, 8f);
            ClubSubTab[] subVals = { ClubSubTab.PitchXI, ClubSubTab.MySquad, ClubSubTab.ContractTarget, ClubSubTab.Honors };
            string[] subLbls = { "PITCH XI", "ROSTER", "TRANSFERS", "HONORS" };
            for (int i = 0; i < subVals.Length; i++)
            {
                ClubSubTab st = subVals[i];
                bool active = st == _clubSubTab;
                if (active) UIStyle.CreatePrimaryButton($"CS_{st}", cTabs, subLbls[i], () => { _clubSubTab = st; RefreshCareerHub(); }, 56f);
                else UIStyle.CreateSecondaryButton($"CS_{st}", cTabs, subLbls[i], () => { _clubSubTab = st; RefreshCareerHub(); }, 56f);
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

            // --- 1. ACTIVE CONTRACT & MARKET VALUATION CARD ---
            Transform cCard = UIStyle.CreateIllustratedCard("ContractCard", content, "evt_contract_signing", out _, pad: 20, spacing: 10f, scrimAlpha: 0.74f);
            RectTransform cTop = UIStyle.CreateHorizontalRow("CTop", cCard, 14f, false);
            UIStyle.CreateClubCrest("CCrest", cTop, club, 60f, tier);
            RectTransform ccCol = UIStyle.CreateRect("CCol", cTop);
            ccCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup ccv = ccCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ccv.spacing = 3f;
            string lgHdr = uLg != null ? $"{uLg.name.ToUpperInvariant()} (COEFF x{uLg.leagueCoefficient:0.0})" : "LEAGUE";
            UIStyle.CreateEyebrow(ccCol, s.manager.isActive ? "CURRENT CLUB (MANAGER)" : $"{lgHdr}  •  {s.contract.role.ToString().ToUpperInvariant()}", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("CTitle", ccCol, club?.name ?? "Club", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (s.manager.isActive)
            {
                UIStyle.CreateText("CInfo", cCard, $"Record: {s.manager.totalWins}W-{s.manager.totalDraws}D-{s.manager.totalLosses}L  •  {s.manager.managerTrophies} Trophies  •  {(s.manager.ownsClub ? "Majority Owner" : "Head Coach")}", 18, UIStyle.TextSecondary, useMono: true);
            }
            else
            {
                int invPay = _engine.GetWeeklyInvestmentIncome();
                string gateNote = s.GetOverall() >= 78 || (s.GetOverall() >= 75 && s.provenInTopFootball)
                    ? "Tier-S Megaclub Gate: UNLOCKED (Eligible for 85+ OVR World Giants!)"
                    : "Stepping-Stone Gate: Reach OVR 78+ (or OVR 75+ proven in Europe/NT) to unlock 85+ Tier-S Giants.";
                UIStyle.CreateText("CInfo", cCard,
                    $"Market Value: ${s.marketValue:N0}  •  Wage: ${s.contract.weeklySalary:N0}/wk  •  Bonus: ${s.contract.goalBonus:N0}/G  •  {s.contract.weeksRemaining}w left\n" +
                    gateNote + (invPay > 0 ? $"\nPassive Business Income: +${invPay:N0}/wk" : ""),
                    16, UIStyle.TextSecondary, useMono: true);

                if (s.contractRenewalAvailable)
                {
                    UIStyle.CreatePrimaryButton("RenewBtn", cCard, $"SIGN EXTENSION (${s.renewalSalaryOffer:N0}/wk)", () =>
                    {
                        ShowToast(_engine.AcceptContractRenewal()); ConfigAndSaveService.SaveCareer(_engine.Save); RefreshCareerHub();
                    }, 64f);
                }
            }

            // --- 2. INTERACTIVE LOAN & LOAN-TO-BUY HUB ---
            if (!s.manager.isActive)
            {
                UIStyle.CreateRarityCard("LoanHubCard", content, UIStyle.AccentCyanFocus, out _, 20, 10f);
                Transform lh = content.Find("LoanHubCard");
                UIStyle.CreateEyebrow(lh, "LOAN DEVELOPMENT & BUYOUT HUB", UIStyle.AccentCyanFocus);

                if (s.loan != null && s.loan.isOnLoan)
                {
                    ClubConfig pClub = _world.TryGetClub(s.loan.parentClubId);
                    RectTransform lRow = UIStyle.CreateHorizontalRow("LRow", lh, 12f, false);
                    if (pClub != null) UIStyle.CreateClubCrest("PCr", lRow, pClub, 54f, s.GetClubTier(pClub.id));
                    RectTransform lCol = UIStyle.CreateRect("LCol", lRow);
                    lCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    VerticalLayoutGroup lv = lCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    lv.spacing = 3f;
                    UIStyle.CreateText("LT", lCol, $"On Loan at {s.loan.loanClubName}  (Parent: {s.loan.parentClubName})", 20, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIStyle.CreateText("LD", lCol, $"Permanent Buyout Option: ${s.loan.buyoutFee:N0}  •  {(s.loan.loanToBuyOffered ? "BUY OPTION TRIGGERED!" : "Perform well to trigger permanent Loan-to-Buy")}", 15, s.loan.loanToBuyOffered ? UIStyle.AccentEmerald : UIStyle.AccentGold, useMono: true);

                    if (s.loan.loanToBuyOffered)
                    {
                        UIStyle.CreatePrimaryButton("BuyPermBtn", lh, $"SIGN PERMANENT DEAL WITH {s.loan.loanClubName} (${s.loan.loanToBuySalary:N0}/wk)", () =>
                        {
                            string msg = _engine.AcceptLoanToBuyPermanent();
                            SyncSelectedLeagueToUserClub();
                            ConfigAndSaveService.SaveCareer(s);
                            ShowToast(msg, 3.2f);
                            RefreshCareerHub();
                        }, 64f);
                    }
                    UIStyle.CreateSecondaryButton("RecallBtn", lh, $"Return Early to Parent Club ({s.loan.parentClubName})", () =>
                    {
                        string msg = _engine.ReturnToParentClubFromLoan();
                        SyncSelectedLeagueToUserClub();
                        ConfigAndSaveService.SaveCareer(s);
                        ShowToast(msg, 3.0f);
                        RefreshCareerHub();
                    }, 54f);
                }
                else
                {
                    UIStyle.CreateText("LoanDesc", lh, "Struggling for minutes behind a higher-OVR starter? Request a 1-Season Loan to a stepping-stone club for guaranteed Starting XI football & rapid XP!", 16, UIStyle.Hex("#CBD5E1"));
                    UIStyle.CreateSecondaryButton("ReqLoanBtn", lh, "REQUEST 1-SEASON LOAN OUT (GUARANTEED STARTER)", () =>
                    {
                        string msg = _engine.RequestSeasonLoanOut();
                        SyncSelectedLeagueToUserClub();
                        ConfigAndSaveService.SaveCareer(s);
                        ShowToast(msg, 3.2f);
                        RefreshCareerHub();
                    }, 60f);
                }
            }

            // --- 3. DREAM / TARGET CLUB AGENT PATHWAY ---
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
                    UIStyle.CreateText("NoTgt", tc, "Pick any of the 202 clubs across 11 leagues (Real Madrid, Man City, Barcelona, Inter, Ajax, Al-Hilal, Flamengo, Persib, etc.) and your Agent will build a 3-milestone transfer pathway!", 16, UIStyle.Hex("#CBD5E1"));
                    UIStyle.CreatePrestigeButton("PickTgt", tc, "CHOOSE DREAM TARGET CLUB (202 CLUBS)", ShowTargetClubPickerModal, 62f);
                }
            }

            // --- 4. FC TRANSFER ROOM INBOX ---
            if (!s.manager.isActive)
            {
                UIStyle.CreateCard("OffersCard", content, out _, 20, 12f);
                Transform oCard = content.Find("OffersCard");
                UIStyle.CreateEyebrow(oCard, $"FC TRANSFER ROOM  •  ACTIVE OFFERS ({s.transferOffers.Count})", UIStyle.AccentCyanFocus);
                if (s.transferOffers.Count == 0) UIStyle.CreateText("NoOffers", oCard, "No active bids yet. Perform on the pitch, set a Dream Target Club, or reach January/Summer transfer windows.", 17, UIStyle.TextSecondary);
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
                        UIStyle.CreateText("OName", oInfo, $"{offer.clubName}  ({offer.leagueName} • OVR {offer.clubRating})", 20, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                        UIStyle.CreateText("OTerms", oInfo, $"Fee: ${FormatCompactNumber(offer.transferFee)} • Wage: ${offer.weeklySalary:N0}/wk • Role: {offer.promisedRole}", 15, UIStyle.AccentGold, useMono: true);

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
            LeagueConfig lg = _engine.GetUserLeague();
            SquadMember directRival = _engine.GetUserPositionRival();

            UIStyle.CreateCard("PitchClubHdr", content, out _, 18, 8f);
            Transform mb = content.Find("PitchClubHdr");
            RectTransform mTop = UIStyle.CreateHorizontalRow("MTop", mb, 14f, false);
            UIStyle.CreateClubCrest("MCr", mTop, club, 60f, tier);
            RectTransform mCol = UIStyle.CreateRect("MCol", mTop);
            mCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup mv = mCol.gameObject.AddComponent<VerticalLayoutGroup>();
            mv.spacing = 3f;
            UIStyle.CreateEyebrow(mCol, $"{(lg != null ? lg.name.ToUpperInvariant() : "LEAGUE")}  •  RANK #{rank}  •  OVR {teamOvr}", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("MName", mCol, club?.name ?? "My Club", 24, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

            if (!s.manager.isActive && directRival != null)
            {
                bool starter = _engine.IsUserStarter();
                UIStyle.CreateText("RivBattle", mCol,
                    $"{(starter ? "STARTING XI" : "BENCH BATTLE")}: You ({s.GetOverall()}) vs {directRival.name} ({directRival.DynamicOverall})  •  Trust {Mathf.RoundToInt(s.coachTrust)}%  •  Fac Lv.{fac}/5",
                    15, starter ? UIStyle.AccentEmerald : UIStyle.AccentGold, useMono: true);
            }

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
                hlg.childForceExpandHeight = false;

                Color posCol = GetPositionColor(m.position);
                AddCell(row.transform, m.position.ToString(), 44f, posCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

                string tag = m.isUser ? " [YOU]" : (isRival ? " [RIVAL]" : "");
                string nameStr = $"#{m.shirtNumber} {m.name}{tag} ({m.age}y)";
                Text nm = AddCell(row.transform, nameStr, 120f, m.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, m.isUser || isRival ? FontStyle.Bold : FontStyle.Normal);
                nm.GetComponent<LayoutElement>().flexibleWidth = 1f;

                string formStr = m.formDelta > 0 ? $"▲{m.formDelta}" : (m.formDelta < 0 ? $"▼{Mathf.Abs(m.formDelta)}" : "");
                Color ovrCol = m.formDelta > 0 ? UIStyle.AccentEmerald : (m.formDelta < 0 ? UIStyle.DangerText : UIStyle.AccentGold);
                AddCell(row.transform, $"{m.DynamicOverall}{formStr}", 58f, ovrCol, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);

                string statStr = m.position == PlayerPosition.GK ? $"{m.seasonCleanSheets}CS" : $"{m.seasonGoals}G/{m.seasonAssists}A";
                AddCell(row.transform, statStr, 74f, UIStyle.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Normal, useMono: true);

                string rtgStr = m.seasonApps > 0 ? m.AverageRating.ToString("0.0") : "—";
                AddCell(row.transform, rtgStr, 46f, m.AverageRating >= 7.4f ? UIStyle.AccentGold : UIStyle.TextSecondary, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
            }
        }

        private void AddSquadHeaderRow(Transform parent)
        {
            RectTransform hdr = UIStyle.CreateHorizontalRow("SqHdr", parent, 6f, false);
            AddCell(hdr, "POS", 44f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            Text nm = AddCell(hdr, "PLAYER (AGE)", 120f, UIStyle.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            nm.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddCell(hdr, "OVR", 58f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "STAT", 74f, UIStyle.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            AddCell(hdr, "RTG", 46f, UIStyle.TextMuted, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true);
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
                Transform bc = UIStyle.CreateIllustratedCard("BallonCard", content, "evt_luxury_gala", out _, pad: 22, spacing: 10f, scrimAlpha: 0.56f);
                RectTransform bh = UIStyle.CreateHorizontalRow("BH", bc, 14f, false);
                UIStyle.CreateArtThumbnail("BIc", bh, "trophy_ballondor", 74f, UIStyle.AccentGold);
                RectTransform bCol = UIStyle.CreateRect("BCol", bh);
                bCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup bv = bCol.gameObject.AddComponent<VerticalLayoutGroup>();
                bv.spacing = 3f;
                UIStyle.CreateEyebrow(bCol, "0% RAW OVR MERITOCRACY  •  STATS x COEFF + TROPHIES + CLUTCH", UIStyle.AccentGold);
                UIStyle.CreateText("BT", bCol, "Ballon d'Or Top-10 & World Gala", 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);

                int showN = Mathf.Min(5, s.lastBallonDorRanking.Count);
                for (int i = 0; i < showN; i++)
                {
                    BallonDorNominee n = s.lastBallonDorRanking[i];
                    UIStyle.CreateText($"BN_{i}", bc, $"#{i + 1}  {n.playerName} ({n.clubName}, {n.leagueShort} x{n.leagueCoefficient:0.0}) — {n.votePoints} pts", 16, n.isUser ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleLeft, n.isUser ? FontStyle.Bold : FontStyle.Normal, useMono: true);
                }
                UIStyle.CreatePrestigeButton("OpenGalaModalBtn", bc, "OPEN FULL TOP-10 GALA, GOLDEN SHOE & WORLD XI", () =>
                {
                    _galaModalTab = 0;
                    ShowWorldGalaLeaderboardModal();
                }, 60f);
            }

            UIStyle.CreateCard("AwardsCard", content, out _, 20, 10f);
            Transform awCard = content.Find("AwardsCard");
            UIStyle.CreateEyebrow(awCard, $"TROPHY CABINET & INDIVIDUAL HONORS ({s.awards.Count})", UIStyle.AccentGold);
            UIStyle.CreateText("Totals", awCard, $"{s.careerAppearances} Apps  •  {s.careerGoals}G  •  {s.careerAssists}A  •  {s.potmCount} POTM  •  {s.careerTrophies} Trophies  •  {s.rivalryMatchesWon} Derbies Won", 16, UIStyle.TextSecondary, useMono: true);
            if (s.awards.Count == 0)
            {
                UIStyle.CreateText("NoneAw", awCard, "Win POTM, Playmaker Award, Kopa, Yashin, Golden Shoe, Continental POTY, UCL/AFC/Copa, World Cup, or Ballon d'Or!", 18, UIStyle.TextMuted);
            }
            else
            {
                UIStyle.CreateDivider(awCard, 2f);
                int maxAwards = Mathf.Min(24, s.awards.Count);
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
                    string lgTag = !string.IsNullOrEmpty(r.leagueName) ? r.leagueName : $"D{r.divisionTier}";
                    UIStyle.CreateText($"H_{i}", hCard, $"S{r.seasonNumber} ({r.age}y)  {r.clubName} [{lgTag} #{r.finalLeaguePosition}]  •  {st}", 16, UIStyle.TextSecondary, useMono: true);
                }
            }
        }
    }
}
