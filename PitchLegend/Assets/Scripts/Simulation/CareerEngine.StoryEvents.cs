using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {
        // =====================================================================
        // v6.0 SCOUTING TRIAL MATCH, STEPPING-STONE GATE, LOANS & MARKET VALUE
        // =====================================================================
        public MatchContext PrepareScoutingTrialMatch()
        {
            if (Save == null) return null;
            int ovr = Save.GetOverall();
            FixtureData trialFix = new FixtureData
            {
                week = 0,
                leagueId = "trial",
                divisionTier = 3,
                competition = CompetitionType.ScoutingTrial,
                homeClubId = "trial_prospects",
                awayClubId = "trial_scouts",
                homeDisplayName = "World Youth Trial XI",
                awayDisplayName = "Global Scouts XI"
            };

            List<PlayStyleId> basePs = new List<PlayStyleId>();
            List<PlayStyleId> plusPs = new List<PlayStyleId>();
            if (Save.equippedPlayStyles != null)
            {
                for (int i = 0; i < Save.equippedPlayStyles.Count; i++)
                {
                    PlayStyleId ps = (PlayStyleId)Save.equippedPlayStyles[i];
                    PlayStyleRank rk = GetPlayStyleRank(ps);
                    if (rk == PlayStyleRank.Plus) plusPs.Add(ps);
                    else if (rk == PlayStyleRank.Base) basePs.Add(ps);
                }
            }

            return new MatchContext
            {
                fixture = trialFix,
                homeNameOverride = "World Youth Trial XI",
                awayNameOverride = "Global Scouts XI",
                homeShortOverride = "YTH",
                awayShortOverride = "SCT",
                homeColorOverride = new Color(0.06f, 0.72f, 0.50f, 1f),
                awayColorOverride = new Color(0.22f, 0.52f, 0.96f, 1f),
                hasCustomColors = true,
                homeRating = Mathf.Clamp(ovr + 2, 58, 76),
                awayRating = Mathf.Clamp(ovr + 1, 58, 75),
                userIsHome = true,
                userIsStarter = true,
                userInjured = false,
                userOverall = ovr,
                competitionTitle = "GLOBAL SCOUTING TRIAL SHOWCASE",
                isScoutingTrialMatch = true,
                gearOddsBonus = 0.06f,
                activeBasePlayStyles = basePs,
                activePlusPlayStyles = plusPs
            };
        }

        private void ResolveScoutingTrialOutcome(MatchOutcome outcome)
        {
            Save.awaitingTrialMatch = false;
            Save.trialCompleted = true;
            Save.trialRating = outcome.userPlayed ? outcome.userRating : 6.6f;
            Save.trialGoals = outcome.userPlayed ? outcome.userGoals : 0;
            Save.trialAssists = outcome.userPlayed ? outcome.userAssists : 0;

            if (outcome.userPlayed)
            {
                DistributeMatchXp(Mathf.Max(20f, outcome.xpEarned * 1.15f));
                if (outcome.maverickEarned > 0) AddPersonalityPoints(PersonalityType.Maverick, outcome.maverickEarned);
                if (outcome.virtuosoEarned > 0) AddPersonalityPoints(PersonalityType.Virtuoso, outcome.virtuosoEarned);
                if (outcome.heartbeatEarned > 0) AddPersonalityPoints(PersonalityType.Heartbeat, outcome.heartbeatEarned);
                Save.fans += 400 + outcome.userGoals * 550 + outcome.userAssists * 350;
            }

            Save.stamina = 100f;
            RefreshPlayerMarketValue();
            GenerateOpeningClubOffers();
            Save.awaitingOpeningClubChoice = true;

            string grade = Save.trialRating >= 8.4f || (Save.trialGoals + Save.trialAssists) >= 2
                ? "SENSATIONAL TRIAL MASTERCLASS"
                : (Save.trialRating >= 7.2f ? "STRONG SCOUTING IMPRESSION" : "GRITTY ACADEMY AUDITION");

            AddNews($"{grade} ({Save.trialRating:0.0} RTG)",
                $"{Save.playerName} recorded {Save.trialGoals}G {Save.trialAssists}A in the Global Scouting Trial! {Save.openingOffers.Count} realistic club offers have arrived (Zero instant Tier-S giant shortcuts).");
            AddSocialPost("@GlobalScoutNetwork", "Scout Radar Live", "TRIAL", "#38D9D9",
                $"TRIAL REPORT: {Save.age}yo {Save.nationality} {Save.position} {Save.playerName} posted a {Save.trialRating:0.0} rating ({Save.trialGoals}G {Save.trialAssists}A)! {Save.openingOffers.Count} clubs have tabled official contracts! #PitchLegend",
                _rng.Next(1800, 9500), "evt_scouting_trial");
        }

        public List<OpeningClubOffer> GenerateOpeningClubOffers()
        {
            if (Save == null) return new List<OpeningClubOffer>();
            if (Save.openingOffers == null) Save.openingOffers = new List<OpeningClubOffer>();
            Save.openingOffers.Clear();

            int ovr = Save.GetOverall();
            NationConfig nat = World.GetNation(Save.nationality);
            bool isIndoOrAsean = nat.isAsean || Save.nationality == "Indonesia";
            float trialComposite = Save.trialCompleted
                ? (Save.trialRating + Save.trialGoals * 0.55f + Save.trialAssists * 0.40f)
                : (ovr >= 63 ? 7.65f : 7.05f);

            // STRICT REALISM: Opening career offers NEVER include clubs rated >= 83 (Real Madrid, Man City, Barca, Bayern, PSG, etc.)!
            // Offer 1: Grassroots / Guaranteed Starter Path (Pegadaian Liga 2 / BRI Liga 1 / Championship Lower)
            ClubConfig c1;
            if (isIndoOrAsean)
            {
                string targetLg = (trialComposite < 7.25f && ovr <= 61) ? "lg_liga2" : "lg_liga1";
                c1 = PickClubInLeagueByRatingRange(targetLg, 55, targetLg == "lg_liga2" ? 61 : 66);
            }
            else if (nat.confederation == Confederation.Americas)
            {
                c1 = PickClubInLeagueByRatingRange("lg_americas", 72, 76);
            }
            else if (nat.confederation == Confederation.AFC)
            {
                c1 = PickClubInLeagueByRatingRange("lg_asia_elite", 69, 74);
            }
            else
            {
                c1 = PickClubInLeagueByRatingRange("lg_championship", 67, 72);
            }
            AddOpeningOfferEntry(c1, SquadRole.Starter,
                "Guaranteed Starting XI minutes every week — build match sharpness, confidence, and stats from day one.");

            // Offer 2: Domestic Top / Regional Stepping-Stone Club
            ClubConfig c2;
            if (isIndoOrAsean)
            {
                c2 = PickClubInLeagueByRatingRange(trialComposite >= 7.5f ? "lg_asia_elite" : "lg_liga1", 64, 74, c1.id);
            }
            else
            {
                string lg2 = nat.confederation == Confederation.UEFA ? "lg_championship" : "lg_americas";
                c2 = PickClubInLeagueByRatingRange(lg2, 71, 76, c1.id);
            }
            AddOpeningOfferEntry(c2, ovr >= Save.GetClubRating(c2.id) - 3 ? SquadRole.Starter : SquadRole.Rotation,
                "Ambitious regional contender with solid training facilities and continental qualification upside.");

            // Offer 3: European Challenger / Emerging Top-5 Club (Max Rating <= 77)
            string[] stepLeagues = { "lg_euro_challengers", "lg_ligue1", "lg_seriea", "lg_bundesliga", "lg_laliga" };
            string pickStepLg = stepLeagues[_rng.Next(stepLeagues.Length)];
            ClubConfig c3 = PickClubInLeagueByRatingRange(pickStepLg, 73, trialComposite >= 8.0f ? 78 : 76, c1.id, c2.id);
            AddOpeningOfferEntry(c3, ovr >= Save.GetClubRating(c3.id) - 2 ? SquadRole.Starter : SquadRole.Rotation,
                "European stepping-stone club — tougher competition for minutes, but scouts from elite leagues watch every match.");

            // Offer 4: Trial Masterclass / Wonderkid -> European Academy Contract + Immediate 1-Season Loan Out!
            bool unlockedAcademyLoan = trialComposite >= 8.2f || (Save.trialGoals + Save.trialAssists) >= 2 ||
                                       Save.originStory == OriginStory.GreatExpectations || ovr >= 64;
            if (unlockedAcademyLoan)
            {
                string[] parentPool = { "c_ajax", "c_benfica", "c_sporting", "c_porto", "c_dortmund", "c_leipzig", "c_brighton" };
                ClubConfig parentClub = PickSpecificDifferentClub(parentPool, c1.id, c2.id, c3.id);
                string loanLg = isIndoOrAsean && ovr <= 61 ? "lg_liga1" : (ovr <= 65 ? "lg_championship" : "lg_euro_challengers");
                ClubConfig loanClub = PickClubInLeagueByRatingRange(loanLg, 63, 76, c1.id, c2.id, c3.id, parentClub.id);

                AddAcademyLoanOpeningOffer(parentClub, loanClub);
            }
            else
            {
                ClubConfig c4 = PickClubInLeagueByRatingRange("lg_americas", 74, 77, c1.id, c2.id, c3.id);
                AddOpeningOfferEntry(c4, SquadRole.Rotation,
                    "Global Pro showcase in the Americas — lively attacking football and strong commercial fan growth.");
            }

            return Save.openingOffers;
        }

        private ClubConfig PickClubInLeagueByRatingRange(string leagueId, int minRtg, int maxRtg, string ex1 = "", string ex2 = "", string ex3 = "", string ex4 = "")
        {
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == ex1 || c.id == ex2 || c.id == ex3 || c.id == ex4) continue;
                string cLg = Save != null ? Save.GetClubLeagueId(c.id, c.leagueId) : c.leagueId;
                int rtg = Save != null ? Save.GetClubRating(c.id) : c.rating;
                if (cLg == leagueId && rtg >= minRtg && rtg <= maxRtg && rtg <= 82)
                    pool.Add(c);
            }
            if (pool.Count == 0)
            {
                for (int i = 0; i < World.clubs.Count; i++)
                {
                    ClubConfig c = World.clubs[i];
                    if (c.id == ex1 || c.id == ex2 || c.id == ex3 || c.id == ex4) continue;
                    string cLg = Save != null ? Save.GetClubLeagueId(c.id, c.leagueId) : c.leagueId;
                    int rtg = Save != null ? Save.GetClubRating(c.id) : c.rating;
                    if (cLg == leagueId && rtg <= 82) pool.Add(c);
                }
            }
            if (pool.Count == 0) return World.clubs[World.clubs.Count - 1];
            return pool[_rng.Next(pool.Count)];
        }

        private ClubConfig PickSpecificDifferentClub(string[] candidateIds, string ex1 = "", string ex2 = "", string ex3 = "")
        {
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < candidateIds.Length; i++)
            {
                string cid = candidateIds[i];
                if (cid == ex1 || cid == ex2 || cid == ex3) continue;
                ClubConfig c = World.TryGetClub(cid);
                if (c != null) pool.Add(c);
            }
            if (pool.Count > 0) return pool[_rng.Next(pool.Count)];
            return PickClubInLeagueByRatingRange("lg_euro_challengers", 74, 80, ex1, ex2, ex3);
        }

        private void AddOpeningOfferEntry(ClubConfig club, SquadRole role, string summary)
        {
            if (club == null) return;
            string lgId = Save.GetClubLeagueId(club.id, club.leagueId);
            LeagueConfig lg = World.GetLeague(lgId);
            int tier = Save.GetClubTier(club.id);
            int clubRating = Save.GetClubRating(club.id);
            int ovr = Save.GetOverall();

            float roleFactor = role == SquadRole.Star ? 0.50f : (role == SquadRole.Starter ? 0.34f : 0.20f);
            float ovrFactor = Mathf.Clamp01((ovr - 52f) / 36f);
            int baseSal = lg != null
                ? Mathf.RoundToInt(Mathf.Lerp(lg.baseSalaryMin, lg.baseSalaryMax * 0.55f, Mathf.Clamp01(roleFactor * 0.5f + ovrFactor * 0.5f)))
                : 3500;
            int signBonus = Mathf.Clamp(baseSal * 3, 2500, 32000);

            int rivalOvr = GetRivalOvrAtClub(club.id, clubRating);

            Save.openingOffers.Add(new OpeningClubOffer
            {
                offerId = "open_" + club.id,
                clubId = club.id,
                clubName = club.name,
                leagueId = lgId,
                divisionTier = tier,
                leagueName = lg != null ? lg.name : $"Division {tier}",
                clubRating = clubRating,
                facilities = Save.GetClubFacilities(club.id, club.facilities),
                promisedRole = role,
                weeklySalary = baseSal,
                goalBonus = Mathf.Max(300, baseSal / 5),
                signingBonus = signBonus,
                rivalOverall = rivalOvr,
                isAcademyLoanOffer = false,
                pitchSummary = summary
            });
        }

        private void AddAcademyLoanOpeningOffer(ClubConfig parentClub, ClubConfig loanClub)
        {
            if (parentClub == null || loanClub == null) return;
            string loanLgId = Save.GetClubLeagueId(loanClub.id, loanClub.leagueId);
            LeagueConfig loanLg = World.GetLeague(loanLgId);
            int loanRating = Save.GetClubRating(loanClub.id);
            int parentSal = _rng.Next(9500, 15500);

            Save.openingOffers.Add(new OpeningClubOffer
            {
                offerId = "open_loan_" + parentClub.id,
                clubId = loanClub.id,
                clubName = $"{loanClub.name} (Loan from {parentClub.shortName})",
                leagueId = loanLgId,
                divisionTier = Save.GetClubTier(loanClub.id),
                leagueName = $"{(loanLg != null ? loanLg.name : "Pro League")} • 1-Yr Loan",
                clubRating = loanRating,
                facilities = Mathf.Max(loanClub.facilities, parentClub.facilities - 1),
                promisedRole = SquadRole.Starter,
                weeklySalary = parentSal,
                goalBonus = 1800,
                signingBonus = 22000,
                rivalOverall = GetRivalOvrAtClub(loanClub.id, loanRating),
                isAcademyLoanOffer = true,
                parentClubId = parentClub.id,
                parentClubName = parentClub.name,
                pitchSummary = $"ACADEMY + LOAN DEAL: Sign long-term with {parentClub.name} & play Season 1 as Starter on loan at {loanClub.name}!"
            });
        }

        private int GetRivalOvrAtClub(string clubId, int fallbackRating)
        {
            ClubSquadData sq = FindClubSquadData(clubId);
            if (sq != null)
            {
                for (int i = 0; i < sq.players.Count; i++)
                {
                    if (!sq.players[i].isUser && sq.players[i].position == Save.position)
                        return Mathf.Max(fallbackRating - 4, sq.players[i].DynamicOverall);
                }
            }
            return fallbackRating;
        }

        public string AcceptOpeningClubOffer(string offerId)
        {
            if (Save == null || Save.openingOffers == null) return "No opening offers available.";
            OpeningClubOffer chosen = null;
            for (int i = 0; i < Save.openingOffers.Count; i++)
            {
                if (Save.openingOffers[i].offerId == offerId || Save.openingOffers[i].clubId == offerId)
                {
                    chosen = Save.openingOffers[i];
                    break;
                }
            }
            if (chosen == null && Save.openingOffers.Count > 0) chosen = Save.openingOffers[0];
            if (chosen == null) return "Offer not found.";

            ClubConfig activeClub = World.GetClub(chosen.clubId);
            Save.contract = new ContractData
            {
                clubId = chosen.clubId,
                weeklySalary = chosen.weeklySalary,
                goalBonus = chosen.goalBonus,
                weeksRemaining = 52,
                role = chosen.promisedRole
            };

            if (chosen.isAcademyLoanOffer && !string.IsNullOrEmpty(chosen.parentClubId))
            {
                Save.loan = new LoanContractState
                {
                    isOnLoan = true,
                    parentClubId = chosen.parentClubId,
                    parentClubName = chosen.parentClubName,
                    parentWeeklySalary = chosen.weeklySalary,
                    loanClubId = chosen.clubId,
                    loanClubName = activeClub != null ? activeClub.name : chosen.clubName,
                    buyoutFee = CalculatePlayerMarketValue() + 650000,
                    loanToBuyOffered = false,
                    loanToBuySalary = Mathf.RoundToInt(chosen.weeklySalary * 1.15f)
                };
            }
            else
            {
                Save.loan = new LoanContractState();
            }

            Save.money += chosen.signingBonus;
            Save.coachTrust = chosen.promisedRole >= SquadRole.Starter ? 62f : (chosen.promisedRole == SquadRole.Rotation ? 48f : 38f);
            Save.awaitingTrialMatch = false;
            Save.awaitingOpeningClubChoice = false;
            Save.currentMatchObjectives.Clear();

            ReseedDomesticCupForUserClub();
            SyncUserInClubSquad();
            RefreshPlayerMarketValue();

            string displayClub = activeClub != null ? activeClub.name : chosen.clubName;
            string loanBanner = Save.loan.isOnLoan ? $" (signed by {Save.loan.parentClubName} & loaned to {displayClub})" : "";
            AddNews($"SIGNED: {displayClub.ToUpperInvariant()}!",
                $"{Save.playerName} (Age {Save.age}, OVR {Save.GetOverall()}) officially begins career at {displayClub}{loanBanner} (+${chosen.signingBonus:N0} signing bonus)!");
            AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "OFFICIAL", activeClub != null ? activeClub.primaryColor : "#10B981",
                $"HERE WE GO! {Save.playerName} ({Save.nationality}, {Save.position}) signs to play at {displayClub}{loanBanner} on ${chosen.weeklySalary:N0}/wk! #Transfers",
                _rng.Next(3800, 24000), "evt_contract_signing");

            Save.openingOffers.Clear();
            return $"Signed with {displayClub}! (+${chosen.signingBonus:N0} bonus)";
        }

        // =====================================================================
        // DYNAMIC PLAYER MARKET VALUE ($ TRANSFERMARKT ENGINE)
        // =====================================================================
        public long CalculatePlayerMarketValue()
        {
            if (Save == null) return 150000;
            int ovr = Save.GetOverall();
            double baseVal;
            if (ovr < 60) baseVal = 90000 + (ovr - 50) * 18000;
            else if (ovr < 66) baseVal = 280000 + (ovr - 60) * 140000;
            else if (ovr < 72) baseVal = 1150000 + (ovr - 66) * 580000;
            else if (ovr < 78) baseVal = 4800000 + (ovr - 72) * 2400000;
            else if (ovr < 84) baseVal = 19500000 + (ovr - 78) * 7800000;
            else if (ovr < 90) baseVal = 66500000 + (ovr - 84) * 14000000;
            else baseVal = 150000000 + (ovr - 90) * 18000000;

            float ageMult = Save.age <= 19 ? 1.45f : (Save.age <= 22 ? 1.28f : (Save.age <= 27 ? 1.12f : (Save.age <= 30 ? 0.92f : 0.62f)));
            int contrib = Save.currentSeasonStats != null ? (Save.currentSeasonStats.goals + Save.currentSeasonStats.assists + Save.currentSeasonStats.cleanSheets / 2) : 0;
            float rtgDelta = Save.currentSeasonStats != null && Save.currentSeasonStats.appearances >= 3 ? (Save.currentSeasonStats.AverageRating - 6.8f) * 0.16f : 0f;
            float formMult = Mathf.Clamp(1f + contrib * 0.018f + rtgDelta, 0.82f, 1.65f);

            LeagueConfig lg = GetUserLeague();
            float coeffMult = lg != null ? (0.72f + lg.leagueCoefficient * 0.28f) : 1.0f;
            long val = (long)(baseVal * ageMult * formMult * coeffMult);
            val = Math.Max(75000L, (val / 25000L) * 25000L);
            return val;
        }

        public void RefreshPlayerMarketValue()
        {
            if (Save == null) return;
            Save.marketValue = CalculatePlayerMarketValue();
            LeagueConfig lg = GetUserLeague();
            if (lg != null && lg.leagueCoefficient >= 1.5f && Save.currentSeasonStats != null)
            {
                int ga = Save.currentSeasonStats.goals + Save.currentSeasonStats.assists;
                if (ga >= 10 || (Save.currentSeasonStats.appearances >= 8 && Save.currentSeasonStats.AverageRating >= 7.30f))
                    Save.provenInTopFootball = true;
            }
            if (Save.international != null && Save.international.caps >= 3)
                Save.provenInTopFootball = true;
        }

        public bool IsClubUnlockedBySteppingStoneGate(ClubConfig targetClub)
        {
            if (targetClub == null || Save == null) return false;
            if (Mod != null && Mod.easyTransferOffers) return true;
            int ovr = Save.GetOverall();
            int cRtg = Save.GetClubRating(targetClub.id);

            // Tier-S Megaclubs (85+ OVR: Real Madrid, Man City, Barca, Bayern, Liverpool, Arsenal, Inter, PSG, Leverkusen, Chelsea, Atletico, Napoli)
            if (cRtg >= 85)
            {
                return ovr >= 78 || (ovr >= 75 && Save.provenInTopFootball);
            }
            // Tier-A Continental Clubs (79-84 OVR)
            if (cRtg >= 79)
            {
                return ovr >= 71 || (ovr >= 68 && Save.provenInTopFootball);
            }
            return true;
        }

        // =====================================================================
        // INTERACTIVE LOAN HUB (REQUEST LOAN, RECALL & LOAN-TO-BUY)
        // =====================================================================
        public string RequestSeasonLoanOut()
        {
            if (Save == null || Save.manager.isActive) return "Loans are for Player Career Mode.";
            if (Save.loan != null && Save.loan.isOnLoan) return $"Already on loan at {Save.loan.loanClubName} (Parent: {Save.loan.parentClubName}).";

            ClubConfig parent = GetUserClub();
            if (parent == null) return "No parent club active.";

            int ovr = Save.GetOverall();
            List<ClubConfig> candidates = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == parent.id) continue;
                int rtg = Save.GetClubRating(c.id);
                if (rtg >= ovr - 5 && rtg <= ovr + 2 && rtg < Save.GetClubRating(parent.id))
                    candidates.Add(c);
            }
            if (candidates.Count == 0)
            {
                for (int i = 0; i < World.clubs.Count; i++)
                {
                    ClubConfig c = World.clubs[i];
                    if (c.id != parent.id && Save.GetClubRating(c.id) <= ovr + 3) candidates.Add(c);
                }
            }
            if (candidates.Count == 0) return "No suitable loan destination found right now.";

            ClubConfig dest = candidates[_rng.Next(candidates.Count)];
            RefreshPlayerMarketValue();
            Save.loan = new LoanContractState
            {
                isOnLoan = true,
                parentClubId = parent.id,
                parentClubName = parent.name,
                parentWeeklySalary = Save.contract.weeklySalary,
                loanClubId = dest.id,
                loanClubName = dest.name,
                buyoutFee = (long)(Save.marketValue * 1.15f),
                loanToBuyOffered = false,
                loanToBuySalary = Mathf.Max(Save.contract.weeklySalary + 1200, Mathf.RoundToInt(Save.contract.weeklySalary * 1.18f))
            };

            string oldClubId = Save.contract.clubId;
            Save.contract.clubId = dest.id;
            Save.contract.role = SquadRole.Starter;
            Save.coachTrust = 65f;
            Save.currentMatchObjectives.Clear();
            RealignCupFixturesAfterMove(oldClubId, dest.id);
            SyncUserInClubSquad();

            LeagueConfig destLg = World.GetLeague(Save.GetClubLeagueId(dest.id, dest.leagueId));
            AddNews($"LOAN DEAL: {dest.name}",
                $"{parent.name} loaned {Save.playerName} to {dest.name} ({destLg?.shortName}) for guaranteed Starting XI minutes (Buy-option: ${Save.loan.buyoutFee:N0}).");
            AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "LOAN DEAL", dest.primaryColor,
                $"OFFICIAL: {Save.playerName} joins {dest.name} on loan from {parent.name} until the end of the season with a ${Save.loan.buyoutFee:N0} buy option! #Loans",
                _rng.Next(2400, 16000), "evt_transfer_room");
            return $"Loaned to {dest.name} as Starter! (Parent: {parent.shortName})";
        }

        public string AcceptLoanToBuyPermanent()
        {
            if (Save == null || Save.loan == null || !Save.loan.isOnLoan || !Save.loan.loanToBuyOffered)
                return "No Loan-to-Buy option currently active.";

            string permClubName = Save.loan.loanClubName;
            string parentName = Save.loan.parentClubName;
            long fee = Save.loan.buyoutFee;
            int newSal = Save.loan.loanToBuySalary;
            int signBonus = Mathf.Clamp(newSal * 3, 5000, 75000);

            Save.contract.clubId = Save.loan.loanClubId;
            Save.contract.weeklySalary = newSal;
            Save.contract.goalBonus = Mathf.Max(600, newSal / 5);
            Save.contract.weeksRemaining = 52;
            Save.contract.role = SquadRole.Star;
            Save.money += signBonus;
            Save.coachTrust = 76f;
            Save.loan = new LoanContractState();
            SyncUserInClubSquad();

            AddNews($"LOAN-TO-BUY TRIGGERED: {permClubName}!",
                $"{permClubName} paid the ${fee:N0} buyout clause to {parentName} to sign {Save.playerName} permanently (${newSal:N0}/wk)!");
            AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "PERMANENT", "#10B981",
                $"BUY OPTION TRIGGERED! {permClubName} pay ${fee:N0} to {parentName} to sign {Save.playerName} on a permanent ${newSal:N0}/wk deal! #HereWeGo",
                _rng.Next(6000, 29000), "evt_contract_signing");
            return $"Joined {permClubName} permanently! (+${signBonus:N0} bonus)";
        }

        public string ReturnToParentClubFromLoan()
        {
            if (Save == null || Save.loan == null || !Save.loan.isOnLoan)
                return "Not currently on loan.";

            string parentId = Save.loan.parentClubId;
            string parentName = Save.loan.parentClubName;
            string loanName = Save.loan.loanClubName;
            int parentSal = Mathf.Max(Save.contract.weeklySalary, Save.loan.parentWeeklySalary);

            Save.contract.clubId = parentId;
            Save.contract.weeklySalary = parentSal;
            Save.contract.weeksRemaining = Mathf.Max(38, Save.contract.weeksRemaining);
            Save.coachTrust = Mathf.Clamp(Save.coachTrust + 10f, 52f, 95f);
            Save.loan = new LoanContractState();
            SyncUserInClubSquad();

            AddNews($"Returned from Loan to {parentName}",
                $"{Save.playerName} completed loan spell at {loanName} and returned to parent club {parentName}!");
            return $"Returned to parent club {parentName}!";
        }

        private void EvaluateLoanAtSeasonEnd(List<string> highlights)
        {
            if (Save == null || Save.loan == null || !Save.loan.isOnLoan) return;
            bool impressed = Save.currentSeasonStats.appearances >= 8 &&
                             (Save.currentSeasonStats.AverageRating >= 7.15f || (Save.currentSeasonStats.goals + Save.currentSeasonStats.assists) >= 8);
            if (impressed)
            {
                Save.loan.loanToBuyOffered = true;
                Save.loan.loanToBuySalary = Mathf.RoundToInt(Mathf.Max(Save.contract.weeklySalary, Save.loan.parentWeeklySalary) * 1.22f);
                highlights.Add($"Loan-to-Buy Triggered by {Save.loan.loanClubName} (${Save.loan.buyoutFee:N0})");
                AddNews($"LOAN-TO-BUY ACTIVATED: {Save.loan.loanClubName}",
                    $"After a standout loan spell, {Save.loan.loanClubName} triggered your ${Save.loan.buyoutFee:N0} permanent option! Accept in CLUB -> Contract or return to {Save.loan.parentClubName}.");
            }
            else
            {
                ReturnToParentClubFromLoan();
                highlights.Add($"Loan ended -> Returned to {Save.contract.clubId}");
            }
        }

        // =====================================================================
        // DYNAMIC IMMERSIVE POPUP DRAMA ENGINE (MONEY + FAME + SKILL + TRUST)
        // =====================================================================
        public void TryTriggerDynamicStoryPopup(MatchOutcome lastMatch = null)
        {
            if (Save == null || Save.manager.isActive || Save.isRetired || Save.seasonEndedWaitingSummary) return;
            if (Save.awaitingTrialMatch || Save.awaitingOpeningClubChoice) return;
            if (Save.pendingPopupEvent != null && Save.pendingPopupEvent.active) return;

            bool dramaticMatch = lastMatch != null && (lastMatch.userGoals >= 2 || lastMatch.isRivalryMatch || lastMatch.userRating <= 5.9f);
            if (!dramaticMatch && _rng.NextDouble() > 0.42) return;

            int ovr = Save.GetOverall();
            long cash = Save.money;
            long fame = Save.fans;
            float trust = Save.coachTrust;
            float hp = Save.stamina;
            ClubConfig myClub = GetUserClub();
            string clubName = myClub != null ? myClub.name : "your club";
            string ctxLine = $"OVR {ovr}  •  VAL ${FormatNum(Save.marketValue)}  •  FAME {FormatNum(fame)}";

            List<CareerStoryEvent> candidates = new List<CareerStoryEvent>();

            if (!Mod.unlimitedStamina && hp < 52f)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_reinjury",
                    categoryTag = "SPORTS SCIENCE ALERT",
                    triggerContext = $"FITNESS {Mathf.RoundToInt(hp)}% (HIGH REINJURY RISK)  •  {ctxLine}",
                    artKey = "evt_injury_medical",
                    npcPortraitKey = "npc_head_coach",
                    headline = "Medical Staff Flag Hamstring Overload!",
                    narrative = $"Head physios at {clubName} show red biometric scans on your legs. Playing full intensity without recovery risks a multi-week tear.",
                    optionLabels = new[] { "Book Private Cryo & Physio (-$4,500)", "Taper Load & Follow Club Protocol", "Ignore Scans — Train Extra Shooting!" },
                    optionSubtitles = new[] { "+38% HP Instantly • +12 Virtuoso • Zero Injury Risk", "+22% HP • +6 Manager Trust • +14 Heartbeat", "+45 Shooting XP • +22 Maverick • 30% Knock Risk!" },
                    optionCosts = new[] { 4500, 0, 0 },
                    active = true
                });
            }

            if (ovr >= 64 || Save.currentSeasonStats.goals >= 4)
            {
                ClubConfig suitor = PickAmbitiousSuitorClub(ovr);
                if (suitor != null)
                {
                    candidates.Add(new CareerStoryEvent
                    {
                        id = "pop_secret_director",
                        categoryTag = "SECRET TRANSFER ROOM CALL",
                        triggerContext = $"SKILL OVR {ovr}  •  GOALS {Save.currentSeasonStats.goals}  •  FAME {FormatNum(fame)}",
                        artKey = "evt_transfer_room",
                        npcPortraitKey = "npc_chief_scout",
                        targetClubId = suitor.id,
                        headline = $"Late-Night Call from {suitor.name}!",
                        narrative = $"{suitor.name}'s Sporting Director calls your private phone directly: \"Keep this quiet — we want to bring you to {suitor.name} immediately.\"",
                        optionLabels = new[] { $"Open Secret Talks with {suitor.shortName}", $"Leak Interest to Demand Raise at {myClub?.shortName}", "Hang Up & Pledge Loyalty to Current Club" },
                        optionSubtitles = new[] { $"Instant Official Bid from {suitor.name}! • +20 Maverick • -5 Trust", "+$2,200/wk Contract Raise Now • +18 Virtuoso • -4 Trust", "+12 Manager Trust • +2,200 Fans • +26 Heartbeat" },
                        optionCosts = new[] { 0, 0, 0 },
                        active = true
                    });
                }
            }

            if (fame >= 3500 || cash >= 45000)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_vip_gala",
                    categoryTag = "CELEBRITY & FAME LIFESTYLE",
                    triggerContext = ctxLine,
                    artKey = "evt_luxury_gala",
                    npcPortraitKey = "npc_super_agent",
                    headline = "A-List Red Carpet Gala Invitation",
                    narrative = $"Your growing fame ({FormatNum(fame)} fans) earned a VIP invite to a luxury brand gala 48 hours before {clubName}'s next match.",
                    optionLabels = new[] { "Arrive in Designer Style (+$12,000 Fee)", "Make Brief Appearance & Study Match Tape", "Turn Invite into Teammates Charity Auction" },
                    optionSubtitles = new[] { "+$12,000 • +3,200 Fans • +26 Maverick • -8 HP & -5 Trust", "+$5,000 • +1,100 Fans • +22 Virtuoso", "+2,400 Fans • +9 Manager Trust • +26 Heartbeat" },
                    optionCosts = new[] { 0, 0, 0 },
                    active = true
                });
            }

            SquadMember rival = GetUserPositionRival();
            if (rival != null && (!IsUserStarter() || trust < 62f))
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_rival_clash",
                    categoryTag = "LOCKER ROOM DRAMA",
                    triggerContext = $"TRUST {Mathf.RoundToInt(trust)}%  •  RIVAL: {rival.name.ToUpperInvariant()} (OVR {rival.DynamicOverall})",
                    artKey = "evt_locker_drama",
                    npcPortraitKey = "npc_rival_star",
                    headline = $"Sparks Fly with {rival.name}!",
                    narrative = $"During tactical walkthroughs, {Save.position} rival {rival.name} questions whether you're ready to lead {clubName}'s line in crunch matches.",
                    optionLabels = new[] { "Challenge Him to 1v1 Finishing Showdown", "Present Tactical Data to Head Coach", "Defuse Tension & Rally the Dressing Room" },
                    optionSubtitles = new[] { "Win Duel: +14 Trust & +40 Shooting XP • +24 Maverick", "+11 Manager Trust • +35 Passing/Drib XP • +22 Virtuoso", "+10 Squad Morale • +8 Trust • +26 Heartbeat" },
                    optionCosts = new[] { 0, 0, 0 },
                    active = true
                });
            }

            if (cash >= 75000)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_wealth_pitch",
                    categoryTag = "HIGH-NET-WORTH VENTURE",
                    triggerContext = ctxLine,
                    artKey = "evt_agent_office",
                    npcPortraitKey = "npc_super_agent",
                    headline = "Exclusive Sports-Tech Equity Pitch",
                    narrative = $"With ${cash:N0} in the bank, your financial advisor brings an exclusive pre-IPO angel allocation in a wearable AI boot sensor startup.",
                    optionLabels = new[] { "Invest $35,000 for Fast Flip Payout", "Co-Design Pro Analytics Firmware (-$20K)", "Host Free Hometown Youth Clinic ($0)" },
                    optionSubtitles = new[] { "72% Chance of +$75,000 Return! • +25 Maverick", "+2 Pace & +2 Passing Permanently! • +26 Virtuoso", "+3,800 Hometown Fans • +10 Morale • +28 Heartbeat" },
                    optionCosts = new[] { 35000, 20000, 0 },
                    active = true
                });
            }

            if (fame >= 1500 || dramaticMatch)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_ultras_oath",
                    categoryTag = "STADIUM ULTRAS",
                    triggerContext = ctxLine,
                    artKey = "evt_fan_ultras",
                    npcPortraitKey = "npc_head_coach",
                    headline = $"{clubName} Ultras Chant Your Name!",
                    narrative = "Hundreds of ultras light emerald flares outside the stadium gates, unveiling a banner of you ahead of the next clash.",
                    optionLabels = new[] { "\"Watch Me Score Next Match!\"", "\"We'll Outsmart Every Opponent\"", "Stay an Hour Signing Every Shirt" },
                    optionSubtitles = new[] { "+2,600 Fans • +35 Shooting XP • +24 Maverick", "+35 Passing XP • +6 Trust • +22 Virtuoso", "+3,200 Fans • +10 Morale • +26 Heartbeat" },
                    optionCosts = new[] { 0, 0, 0 },
                    active = true
                });
            }

            candidates.Add(new CareerStoryEvent
            {
                id = "pop_press_grill",
                categoryTag = "LIVE BROADCAST PRESS",
                triggerContext = ctxLine,
                artKey = "evt_press_conference",
                npcPortraitKey = "npc_tv_pundit",
                headline = "National TV Pundits Put You on the Spot",
                narrative = "On live post-match broadcast, a former legend asks if you have the season output to reach Ballon d'Or & World Cup greatness.",
                optionLabels = new[] { "\"My Stats & Trophies Will Speak\"", "\"Every Week I Upgrade My Game\"", "\"Club Trophies Come Before My Ego\"" },
                optionSubtitles = new[] { "+2,000 Fans • +$4,000 Media Fee • +24 Maverick", "+30 All-Round XP • +5 Trust • +24 Virtuoso", "+10 Manager Trust • +8 Morale • +25 Heartbeat" },
                optionCosts = new[] { 0, 0, 0 },
                active = true
            });

            if (Save.international != null && (Save.international.calledUp || Save.international.calledUpYouth))
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_nt_boss",
                    categoryTag = "NATIONAL TEAM SUMMIT",
                    triggerContext = $"{Save.nationality.ToUpperInvariant()} NT  •  {ctxLine}",
                    artKey = "evt_press_conference",
                    npcPortraitKey = "npc_nt_manager",
                    headline = $"{Save.nationality} Head Coach Visits Your Training!",
                    narrative = $"The {Save.nationality} national boss watched your match from the VIP box and pulls you aside to discuss your international tactical role.",
                    optionLabels = new[] { "Promise Star Goals for the Country", "Review National Tactical Dossier Together", "Focus on Leading Young Teammates" },
                    optionSubtitles = new[] { "+2,800 National Fans • +35 Shooting XP • +24 Maverick", "+35 Passing XP • +8 Trust • +26 Virtuoso", "+10 Morale • +2,200 Fans • +28 Heartbeat" },
                    optionCosts = new[] { 0, 0, 0 },
                    active = true
                });
            }

            Save.pendingPopupEvent = candidates[_rng.Next(candidates.Count)];
        }

        private ClubConfig PickAmbitiousSuitorClub(int userOvr)
        {
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == Save.contract.clubId) continue;
                if (!IsClubUnlockedBySteppingStoneGate(c)) continue;
                int rtg = Save.GetClubRating(c.id);
                if (rtg >= userOvr - 2 && rtg <= userOvr + 9) pool.Add(c);
            }
            return pool.Count > 0 ? pool[_rng.Next(pool.Count)] : null;
        }

        public string ResolveStoryPopupEvent(int optionIndex)
        {
            if (Save == null || Save.pendingPopupEvent == null || !Save.pendingPopupEvent.active)
                return "No active event.";

            CareerStoryEvent ev = Save.pendingPopupEvent;
            int idx = Mathf.Clamp(optionIndex, 0, 2);
            string id = ev.id;

            int requiredCost = (!Mod.freeShopItems && ev.optionCosts != null && idx < ev.optionCosts.Length) ? ev.optionCosts[idx] : 0;
            if (requiredCost > 0 && Save.money < requiredCost)
            {
                return $"Insufficient funds! Need ${requiredCost:N0} (you have ${Save.money:N0}).";
            }

            ev.active = false;
            string resultMsg;

            if (id == "pop_reinjury")
            {
                if (idx == 0)
                {
                    int cost = Mod.freeShopItems ? 0 : 4500;
                    Save.money -= cost;
                    Save.stamina = Mathf.Clamp(Save.stamina + 38f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Virtuoso, 14);
                    resultMsg = "Private Cryo complete: +38% Match Fitness!";
                }
                else if (idx == 1)
                {
                    Save.stamina = Mathf.Clamp(Save.stamina + 22f, 0f, 100f);
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 6f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Heartbeat, 16);
                    resultMsg = "Followed medical protocol: +22% HP & +6 Trust.";
                }
                else
                {
                    Save.stats.shooting.AddXp(45f * Mod.xpMultiplier);
                    AddPersonalityPoints(PersonalityType.Maverick, 22);
                    if (!Mod.noInjuries && _rng.NextDouble() < 0.30)
                    {
                        Save.injuryWeeksRemaining = 1;
                        resultMsg = "Gained +45 Shooting XP, but suffered a 1-week hamstring strain!";
                    }
                    else resultMsg = "Pushed through the limit: +45 Shooting XP & +22 Maverick!";
                }
            }
            else if (id == "pop_secret_director")
            {
                ClubConfig suitor = World.GetClub(ev.targetClubId);
                if (idx == 0 && suitor != null)
                {
                    InjectDirectClubOffer(suitor, 1.15f);
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust - 5f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Maverick, 22);
                    AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "EXCLUSIVE", suitor.primaryColor,
                        $"SECRET TALKS! {suitor.name} have sent a formal contract proposal to {Save.playerName} after direct sporting director contact! #Transfers",
                        _rng.Next(6000, 32000), "evt_transfer_room");
                    resultMsg = $"{suitor.name} sent an official bid to your Transfer Room!";
                }
                else if (idx == 1)
                {
                    Save.contract.weeklySalary += 2200;
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust - 3f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Virtuoso, 18);
                    resultMsg = $"Negotiated immediate +$2,200/wk raise (Now ${Save.contract.weeklySalary:N0}/wk)!";
                }
                else
                {
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 12f, 0f, 100f);
                    Save.fans += 2200;
                    AddPersonalityPoints(PersonalityType.Heartbeat, 26);
                    resultMsg = "Loyalty applauded! +12 Manager Trust & +2,200 Fans!";
                }
            }
            else if (id == "pop_vip_gala")
            {
                if (idx == 0)
                {
                    Save.money += Mathf.RoundToInt(12000 * Mod.salaryMultiplier);
                    Save.fans += 3200;
                    if (!Mod.unlimitedStamina) Save.stamina = Mathf.Clamp(Save.stamina - 8f, 10f, 100f);
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust - 4f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Maverick, 26);
                    AddSocialPost("@VIPFootyStyle", "Football Glamour", "GALA", "#F59E0B",
                        $"{Save.playerName} stole the spotlight on the red carpet last night! Superstar aura off the charts. #Maverick",
                        _rng.Next(4200, 25000), "evt_luxury_gala");
                    resultMsg = "Red Carpet sensation: +$12,000 & +3,200 Fans!";
                }
                else if (idx == 1)
                {
                    Save.money += Mathf.RoundToInt(5000 * Mod.salaryMultiplier);
                    Save.fans += 1100;
                    AddPersonalityPoints(PersonalityType.Virtuoso, 22);
                    resultMsg = "Smart balance: +$5,000, +1,100 Fans & +22 Virtuoso!";
                }
                else
                {
                    Save.fans += 2400;
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 9f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Heartbeat, 26);
                    resultMsg = "Charity auction triumph: +2,400 Fans & +9 Manager Trust!";
                }
            }
            else if (id == "pop_rival_clash")
            {
                if (idx == 0)
                {
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 14f, 0f, 100f);
                    Save.stats.shooting.AddXp(40f * Mod.xpMultiplier);
                    AddPersonalityPoints(PersonalityType.Maverick, 24);
                    resultMsg = "Won the 1v1 finishing duel! +14 Manager Trust & +40 Shooting XP!";
                }
                else if (idx == 1)
                {
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 11f, 0f, 100f);
                    Save.stats.passing.AddXp(24f * Mod.xpMultiplier);
                    Save.stats.dribbling.AddXp(24f * Mod.xpMultiplier);
                    AddPersonalityPoints(PersonalityType.Virtuoso, 22);
                    resultMsg = "Impressed the boss tactically: +11 Trust & +XP!";
                }
                else
                {
                    Save.morale = Mathf.Clamp(Save.morale + 10f, 0f, 100f);
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 8f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Heartbeat, 26);
                    resultMsg = "United the locker room: +10 Morale & +8 Trust!";
                }
            }
            else if (id == "pop_wealth_pitch")
            {
                if (idx == 0)
                {
                    int stake = Mod.freeShopItems ? 0 : 35000;
                    Save.money -= stake;
                    AddPersonalityPoints(PersonalityType.Maverick, 25);
                    if (_rng.NextDouble() < 0.72)
                    {
                        Save.money += 75000;
                        resultMsg = "Startup valuation surged! Cashed out +$75,000!";
                    }
                    else resultMsg = "Market cooled — broke even on publicity (+1,800 Fans).";
                    Save.fans += 1800;
                }
                else if (idx == 1)
                {
                    int cost = Mod.freeShopItems ? 0 : 20000;
                    Save.money -= cost;
                    Save.stats.pace.level = Mathf.Min(99, Save.stats.pace.level + 2);
                    Save.stats.passing.level = Mathf.Min(99, Save.stats.passing.level + 2);
                    AddPersonalityPoints(PersonalityType.Virtuoso, 26);
                    resultMsg = "Custom sensor insights: Permanently +2 Pace & +2 Passing!";
                }
                else
                {
                    Save.fans += 3800;
                    Save.morale = Mathf.Clamp(Save.morale + 10f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Heartbeat, 28);
                    resultMsg = "Hometown hero! Free youth clinic gained +3,800 Fans & +10 Morale!";
                }
            }
            else if (id == "pop_nt_boss")
            {
                if (idx == 0)
                {
                    Save.fans += 2800;
                    Save.stats.shooting.AddXp(35f * Mod.xpMultiplier);
                    AddPersonalityPoints(PersonalityType.Maverick, 24);
                    resultMsg = "National promise ignited headlines! (+2,800 Fans & +35 Shooting XP)";
                }
                else if (idx == 1)
                {
                    Save.stats.passing.AddXp(35f * Mod.xpMultiplier);
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 8f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Virtuoso, 26);
                    resultMsg = "National boss impressed by your tactical IQ! (+35 Passing XP & +8 Trust)";
                }
                else
                {
                    Save.morale = Mathf.Clamp(Save.morale + 10f, 0f, 100f);
                    Save.fans += 2200;
                    AddPersonalityPoints(PersonalityType.Heartbeat, 28);
                    resultMsg = "True national leader! (+10 Morale & +2,200 Fans)";
                }
                CheckNationalTeamCallUp();
            }
            else
            {
                if (idx == 0)
                {
                    Save.fans += 2400;
                    Save.money += Mathf.RoundToInt(4000 * Mod.salaryMultiplier);
                    Save.stats.shooting.AddXp(32f * Mod.xpMultiplier);
                    AddPersonalityPoints(PersonalityType.Maverick, 24);
                    resultMsg = "Headline statement! +2,400 Fans, +$4,000 & +Shooting XP!";
                }
                else if (idx == 1)
                {
                    Save.stats.passing.AddXp(28f * Mod.xpMultiplier);
                    Save.stats.dribbling.AddXp(28f * Mod.xpMultiplier);
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 6f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Virtuoso, 24);
                    resultMsg = "Praised for elite football IQ: +XP & +6 Trust!";
                }
                else
                {
                    Save.fans += 2800;
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + 9f, 0f, 100f);
                    Save.morale = Mathf.Clamp(Save.morale + 8f, 0f, 100f);
                    AddPersonalityPoints(PersonalityType.Heartbeat, 26);
                    resultMsg = "Adored by fans & squad: +2,800 Fans & +9 Trust!";
                }
            }

            UpdateSquadRole();
            RefreshPlayerMarketValue();
            SyncUserInClubSquad();
            return resultMsg;
        }

        private void InjectDirectClubOffer(ClubConfig target, float wageBoost)
        {
            if (target == null || HasOfferFrom(target.id)) return;
            string lgId = Save.GetClubLeagueId(target.id, target.leagueId);
            LeagueConfig lg = World.GetLeague(lgId);
            int tier = Save.GetClubTier(target.id);
            int cRating = Save.GetClubRating(target.id);
            int curOvr = Save.GetOverall();
            float ratio = Mathf.Clamp01((curOvr - 50f) / 42f);
            int minSal = lg != null ? lg.baseSalaryMin : 3000;
            int maxSal = lg != null ? lg.baseSalaryMax : 50000;
            int salary = Mathf.Max(minSal, Mathf.RoundToInt(Mathf.Lerp(minSal, maxSal, ratio) * GetAgentSalaryMultiplier() * wageBoost));

            Save.transferOffers.Insert(0, new TransferOffer
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 8),
                clubId = target.id,
                clubName = target.name,
                leagueId = lgId,
                leagueName = lg != null ? lg.name : $"Division {tier}",
                divisionTier = tier,
                clubRating = cRating,
                weeklySalary = salary,
                goalBonus = Mathf.Max(600, salary / 4),
                contractWeeks = 52,
                transferFee = CalculatePlayerMarketValue(),
                promisedRole = curOvr >= cRating - 2 ? SquadRole.Starter : SquadRole.Rotation,
                expiresWeek = Mathf.Min(Save.maxLeagueWeeks + 2, Save.currentWeek + 5)
            });
        }

        public string NegotiateTransferRoomOffer(string offerId, int demandStyle)
        {
            if (Save == null) return "No save active.";
            TransferOffer offer = null;
            for (int i = 0; i < Save.transferOffers.Count; i++)
                if (Save.transferOffers[i].id == offerId) { offer = Save.transferOffers[i]; break; }
            if (offer == null) return "Offer no longer active.";

            float agentPower = Save.agentTier * 0.10f + Mathf.Clamp((Save.GetOverall() - offer.clubRating) * 0.03f, -0.15f, 0.25f);
            float acceptProb = demandStyle == 0 ? (0.90f + agentPower) : (demandStyle == 1 ? (0.70f + agentPower) : (0.45f + agentPower));
            if (Mod.easyTransferOffers) acceptProb += 0.25f;

            if (_rng.NextDouble() <= acceptProb)
            {
                float mult = demandStyle == 0 ? 1.12f : (demandStyle == 1 ? 1.25f : 1.42f);
                offer.weeklySalary = Mathf.RoundToInt(offer.weeklySalary * mult);
                offer.goalBonus = Mathf.RoundToInt(offer.goalBonus * mult);
                int signBonus = demandStyle == 0 ? 8000 : (demandStyle == 1 ? 16000 : 30000);
                string res = AcceptTransferOffer(offer.id);
                Save.money += signBonus;
                return $"{res} Negotiated ${offer.weeklySalary:N0}/wk + ${signBonus:N0} signing fee!";
            }
            else
            {
                Save.transferOffers.Remove(offer);
                return $"TENSION BROKE! {offer.clubName} walked away from hardball wage demands!";
            }
        }

        public static string FormatNum(long n)
        {
            if (n >= 1000000) return $"{n / 1000000f:0.0}M";
            if (n >= 1000) return $"{n / 1000f:0.0}K";
            return n.ToString();
        }
    }
}
