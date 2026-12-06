using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {        // =====================================================================
        // MANAGER / COACH MODE (POST-RETIREMENT OR TRANSITION)
        // =====================================================================
        public List<ManagerJobOffer> GenerateManagerJobOffers()
        {
            List<ManagerJobOffer> offers = new List<ManagerJobOffer>();
            if (Save == null) return offers;

            // Offer one club from each eligible tier based on career reputation
            int minTier = (Save.careerTrophies >= 4 || Save.GetOverall() >= 82 || Save.money >= 500000) ? 1
                        : (Save.careerTrophies >= 1 || Save.GetOverall() >= 72 ? 2 : 3);

            for (int tier = 3; tier >= minTier; tier--)
            {
                List<ClubConfig> pool = new List<ClubConfig>();
                for (int i = 0; i < World.clubs.Count; i++)
                {
                    if (Save.GetClubTier(World.clubs[i].id) == tier) pool.Add(World.clubs[i]);
                }
                if (pool.Count == 0) continue;
                ClubConfig chosen = pool[_rng.Next(pool.Count)];
                string lgId = Save.GetClubLeagueId(chosen.id, chosen.leagueId);
                LeagueConfig lg = World.GetLeague(lgId);
                offers.Add(new ManagerJobOffer
                {
                    clubId = chosen.id,
                    clubName = chosen.name,
                    leagueId = lgId,
                    leagueName = lg != null ? lg.name : $"Division {tier}",
                    divisionTier = tier,
                    clubRating = Save.GetClubRating(chosen.id),
                    transferBudget = tier == 1 ? 6500000 : (tier == 2 ? 2200000 : 550000)
                });
            }

            Save.manager.jobOffers = offers;
            return offers;
        }

        public string StartManagerCareer(string clubId)
        {
            if (Save == null) return "No save active.";
            ClubConfig club = World.GetClub(clubId);
            if (club == null) return "Club not found.";

            int tier = Save.GetClubTier(clubId);
            LeagueConfig lg = World.TryGetLeague(Save.GetClubLeagueId(clubId, club.leagueId));
            float coeff = lg != null ? lg.leagueCoefficient : 1.0f;
            Save.isRetired = false;
            Save.seasonEndedWaitingSummary = false;
            Save.awaitingOpeningClubChoice = false;
            if (Save.activeDilemma != null) Save.activeDilemma.active = false;
            if (Save.pendingPopupEvent != null) Save.pendingPopupEvent.active = false;
            Save.currentMatchObjectives.Clear();
            Save.manager.isActive = true;
            Save.manager.clubId = clubId;
            Save.manager.clubBudget = coeff >= 1.95f ? 6500000 : (coeff >= 1.45f ? 2200000 : 650000);
            Save.manager.boardConfidence = 70f;
            Save.manager.squadMorale = 76f;
            Save.manager.squadSessionsLeftThisWeek = 1;
            Save.manager.seasonWins = 0;
            Save.manager.seasonDraws = 0;
            Save.manager.seasonLosses = 0;
            Save.manager.monthWins = 0;
            Save.manager.monthMatches = 0;

            SyncUserInClubSquad();
            RefreshManagerTransferMarket();
            AddNews($"APPOINTED MANAGER: {club.name}",
                $"Club legend {Save.playerName} takes charge of {club.name} in {lg?.name ?? $"Division {tier}"} with a ${Save.manager.clubBudget:N0} transfer warchest!");
            return $"Appointed Head Coach of {club.name}!";
        }

        public void RefreshManagerTransferMarket()
        {
            if (Save == null || !Save.manager.isActive) return;
            Save.manager.transferMarket.Clear();
            int clubRating = Save.GetClubRating(Save.manager.clubId);
            Array posArr = Enum.GetValues(typeof(PlayerPosition));

            for (int i = 0; i < 4; i++)
            {
                int targetRating = Mathf.Clamp(clubRating + _rng.Next(0, 8), 58, 94);
                int boost = targetRating >= clubRating + 5 ? 2 : 1;
                int fee = Mathf.RoundToInt((150000 + Mathf.Pow(Mathf.Max(1, targetRating - 52), 2.35f) * 320f));
                Save.manager.transferMarket.Add(new ManagerTransferTarget
                {
                    id = Guid.NewGuid().ToString("N").Substring(0, 6),
                    playerName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}",
                    position = (PlayerPosition)posArr.GetValue(_rng.Next(posArr.Length)),
                    age = _rng.Next(18, 29),
                    rating = targetRating,
                    fee = fee,
                    squadRatingBoost = boost
                });
            }
        }

        public string ManagerSetTactic(ManagerTactic tactic)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            Save.manager.tactic = tactic;
            return $"Match Tactic set to {tactic}.";
        }

        public string ManagerTrainSquad(ManagerTrainFocus focus)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            if (Save.manager.squadSessionsLeftThisWeek <= 0) return "Squad session already completed this week.";

            Save.manager.squadSessionsLeftThisWeek--;
            Save.manager.trainingFocus = focus;
            Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale + 5f, 20f, 100f);

            string extra = "";
            if (_rng.NextDouble() < 0.28 * Mod.xpMultiplier)
            {
                BoostClubRating(Save.manager.clubId, 1);
                extra = " Squad Rating improved +1!";
            }
            return $"Squad {focus} Training complete (+5 Morale).{extra}";
        }

        public string ManagerSignPlayer(string targetId)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            ManagerTransferTarget target = null;
            for (int i = 0; i < Save.manager.transferMarket.Count; i++)
            {
                if (Save.manager.transferMarket[i].id == targetId) { target = Save.manager.transferMarket[i]; break; }
            }
            if (target == null) return "Player no longer available.";

            int fee = Mod.freeShopItems ? 0 : target.fee;
            if (Save.manager.clubBudget < fee) return $"Club budget too low (Need ${fee:N0}).";

            Save.manager.clubBudget -= fee;
            BoostClubRating(Save.manager.clubId, target.squadRatingBoost);
            Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale + 6f, 0f, 100f);
            AddSignedPlayerToClubSquad(Save.manager.clubId, target);
            Save.manager.transferMarket.Remove(target);
            AddNews($"Club Signing: {target.playerName}", $"{GetUserClub()?.name} signed {target.playerName} ({target.position}, OVR {target.rating}) for ${fee:N0} (+{target.squadRatingBoost} Team OVR)!");
            return $"Signed {target.playerName}! Team Rating +{target.squadRatingBoost}!";
        }

        public string ManagerUpgradeFacilities()
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            int current = Save.GetClubFacilities(Save.manager.clubId, 1);
            if (current >= 5) return "Club facilities are already Level 5 (World Class)!";
            int cost = Mod.freeShopItems ? 0 : current * 450000;
            if (Save.manager.clubBudget < cost) return $"Need ${cost:N0} in Club Budget.";

            Save.manager.clubBudget -= cost;
            for (int i = 0; i < Save.clubStates.Count; i++)
            {
                if (Save.clubStates[i].clubId == Save.manager.clubId)
                {
                    Save.clubStates[i].facilities = Mathf.Min(5, current + 1);
                    Save.clubStates[i].rating = Mathf.Min(96, Save.clubStates[i].rating + 1);
                    break;
                }
            }
            AddNews("Club Facilities Upgraded!", $"{GetUserClub()?.name} upgraded training complex to Level {current + 1}/5 (+1 Team OVR)!");
            return $"Facilities upgraded to Level {current + 1}!";
        }

        public string ManagerInjectPersonalFunds(long amount)
        {
            if (Save == null || !Save.manager.isActive) return "Not in Manager Mode.";
            if (Save.money < amount) return $"You only have ${Save.money:N0} personal funds.";
            Save.money -= amount;
            Save.manager.clubBudget += amount;
            Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence + 10f, 0f, 100f);
            return $"Injected ${amount:N0} personal fortune into Club Budget!";
        }

        public string BuyClubOwnership()
        {
            if (Save == null || !Save.manager.isActive) return "Enter Manager Mode first.";
            if (Save.manager.ownsClub) return "You already own this club!";
            long price = Mod.freeShopItems ? 0 : 2000000;
            if (Save.money < price) return $"Need ${price:N0} personal wealth to buy majority club ownership.";
            Save.money -= price;
            Save.manager.ownsClub = true;
            Save.manager.boardConfidence = 100f;
            Save.manager.clubBudget += 3000000;
            AddAward(AwardCategory.ManagerAward, "Club Owner & Chairman", $"Purchased majority ownership of {GetUserClub()?.name}!", "trophy_ballondor");
            return $"You now OWN {GetUserClub()?.name} (+$3M club capital)!";
        }

        private void BoostClubRating(string clubId, int delta)
        {
            for (int i = 0; i < Save.clubStates.Count; i++)
            {
                if (Save.clubStates[i].clubId == clubId)
                {
                    Save.clubStates[i].rating = Mathf.Clamp(Save.clubStates[i].rating + delta, 50, 97);
                    return;
                }
            }
        }

        private void ApplyManagerMatchResult(MatchOutcome outcome)
        {
            bool isHome = outcome.fixture.homeClubId == Save.manager.clubId;
            int myG = isHome ? outcome.homeGoals : outcome.awayGoals;
            int oppG = isHome ? outcome.awayGoals : outcome.homeGoals;

            Save.manager.totalMatches++;
            Save.manager.monthMatches++;
            if (myG > oppG)
            {
                Save.manager.totalWins++;
                Save.manager.seasonWins++;
                Save.manager.monthWins++;
                Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale + 4f, 0f, 100f);
                Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence + 3.5f, 0f, 100f);
                Save.manager.clubBudget += 75000;
            }
            else if (myG == oppG)
            {
                Save.manager.totalDraws++;
                Save.manager.seasonDraws++;
                Save.manager.clubBudget += 30000;
            }
            else
            {
                Save.manager.totalLosses++;
                Save.manager.seasonLosses++;
                Save.manager.squadMorale = Mathf.Clamp(Save.manager.squadMorale - 4f, 15f, 100f);
                if (!Save.manager.ownsClub)
                    Save.manager.boardConfidence = Mathf.Clamp(Save.manager.boardConfidence - 4.5f, 10f, 100f);
            }
        }

        private void ProcessManagerWeeklyUpkeep()
        {
            int tier = GetUserDivisionTier();
            long mgrSalary = Mathf.RoundToInt((4 - tier) * 18000 * Mod.salaryMultiplier);
            Save.money += mgrSalary;
            Save.manager.clubBudget += (4 - tier) * 45000;
            Save.manager.squadSessionsLeftThisWeek = 1;
            if (Save.currentWeek % 4 == 0) RefreshManagerTransferMarket();
        }

    }
}