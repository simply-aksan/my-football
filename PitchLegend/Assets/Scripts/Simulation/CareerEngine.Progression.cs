using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {        // =====================================================================
        // v3.1 MODERN FC SYSTEMS: PERSONALITY, PLAYSTYLES+, TARGET CLUB,
        // BUSINESS INVESTMENTS, DILEMMAS, SOCIAL FEED, 30-CLUB SQUADS & LEAGUE STATS
        // =====================================================================
        public void EnsureModernCareerState()
        {
            if (Save == null) return;
            if (Save.personality == null) Save.personality = new PersonalityProfile();
            if (Save.equippedPlayStyles == null) Save.equippedPlayStyles = new List<int>();
            if (Save.targetClub == null) Save.targetClub = new TargetClubPlan();
            if (Save.currentMatchObjectives == null) Save.currentMatchObjectives = new List<MatchObjective>();
            if (Save.ownedInvestmentIds == null) Save.ownedInvestmentIds = new List<string>();
            if (Save.activeDilemma == null) Save.activeDilemma = new CareerDilemma();
            if (Save.socialFeed == null) Save.socialFeed = new List<SocialPost>();
            if (Save.clubSquads == null) Save.clubSquads = new List<ClubSquadData>();
            if (Save.appearance == null) Save.appearance = new CharacterAppearance { isCustom = false };
            if (Save.openingOffers == null) Save.openingOffers = new List<OpeningClubOffer>();
            if (Save.pendingPopupEvent == null) Save.pendingPopupEvent = new CareerStoryEvent();
            if (Save.seenStoryEventIds == null) Save.seenStoryEventIds = new List<string>();
            if (Save.unlockedStyleIds == null) Save.unlockedStyleIds = new List<string>();

            EnsureClubSquadsPopulated(false);
            SyncUserInClubSquad();
            AutoEquipUnlockedPlayStyles();
            if (Save.socialFeed.Count == 0)
            {
                ClubConfig myClub = GetUserClub();
                AddSocialPost("@PitchInsider", "Pitch Legend Wire", myClub != null ? myClub.shortName : "PL",
                    myClub != null ? myClub.primaryColor : "#10B981",
                    $"{Save.playerName} is turning heads at {myClub?.name ?? "training"}! Fans watching closely this week. #PitchLegend",
                    _rng.Next(500, 2400));
            }
        }

        public float GetOriginXpMultiplier()
        {
            if (Save == null) return 1f;
            return Save.originStory == OriginStory.ClimbToTheTop ? 1.28f : 1f;
        }

        public float GetPersonalityXpMultiplier()
        {
            if (Save == null || Save.personality == null) return 1f;
            if (Save.personality.GetDominant() == PersonalityType.Virtuoso)
                return 1f + Save.personality.GetDominantLevel() * 0.08f;
            return 1f;
        }

        public float GetPersonalityFanMultiplier()
        {
            if (Save == null || Save.personality == null) return 1f;
            if (Save.personality.GetDominant() == PersonalityType.Maverick)
                return 1f + Save.personality.GetDominantLevel() * 0.10f;
            return 1f;
        }

        public float GetPersonalityTrustMultiplier()
        {
            if (Save == null || Save.personality == null) return 1f;
            if (Save.personality.GetDominant() == PersonalityType.Heartbeat)
                return 1f + Save.personality.GetDominantLevel() * 0.12f;
            return 1f;
        }

        public string GetPersonalityBonusSummary()
        {
            if (Save == null || Save.personality == null) return "Balanced Personality";
            PersonalityType dom = Save.personality.GetDominant();
            int lv = Save.personality.GetDominantLevel();
            switch (dom)
            {
                case PersonalityType.Maverick:
                    return $"MAVERICK Lv.{lv}: +{lv * 10}% Fan Growth & +{lv * 2}% Shooting Confidence";
                case PersonalityType.Virtuoso:
                    return $"VIRTUOSO Lv.{lv}: +{lv * 8}% Training & Match XP Growth";
                default:
                    return $"HEARTBEAT Lv.{lv}: +{lv * 5}% Weekly HP Recovery & +{lv * 12}% Manager Trust";
            }
        }

        public void AddPersonalityPoints(PersonalityType type, int amount)
        {
            if (Save == null || amount <= 0) return;
            if (Save.personality == null) Save.personality = new PersonalityProfile();
            switch (type)
            {
                case PersonalityType.Maverick: Save.personality.maverick += amount; break;
                case PersonalityType.Virtuoso: Save.personality.virtuoso += amount; break;
                default: Save.personality.heartbeat += amount; break;
            }
            AutoEquipUnlockedPlayStyles();
        }

        public PlayStyleRank GetPlayStyleRank(PlayStyleId id)
        {
            if (Save == null) return PlayStyleRank.Locked;
            PlayStyleDefinition def = null;
            for (int i = 0; i < _playStyleDefs.Count; i++)
                if (_playStyleDefs[i].id == id) { def = _playStyleDefs[i]; break; }
            if (def == null) return PlayStyleRank.Locked;

            int statVal = Save.stats.GetByTraining(def.requiredStat).level;
            int pPts = Save.personality != null ? Save.personality.GetPoints(def.personality) : 20;

            if (statVal >= def.plusStatThreshold && pPts >= def.plusPersonalityReq)
                return PlayStyleRank.Plus;

            if (statVal >= def.baseStatThreshold && pPts >= def.basePersonalityReq)
                return PlayStyleRank.Base;

            // ReturnToGlory starts with 1 signature PlayStyle unlocked immediately
            if (Save.originStory == OriginStory.ReturnToGlory && id == GetReturnToGloryStarterPlayStyle())
                return PlayStyleRank.Base;

            return PlayStyleRank.Locked;
        }

        private PlayStyleId GetReturnToGloryStarterPlayStyle()
        {
            if (Save == null) return PlayStyleId.IncisivePass;
            if (Save.position == PlayerPosition.ST) return PlayStyleId.FinesseShot;
            if (Save.position == PlayerPosition.LW || Save.position == PlayerPosition.RW) return PlayStyleId.QuickStep;
            if (Save.position == PlayerPosition.CB || Save.position == PlayerPosition.LB || Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM || Save.position == PlayerPosition.GK)
                return PlayStyleId.SlideTackle;
            return PlayStyleId.IncisivePass;
        }

        public void AutoEquipUnlockedPlayStyles()
        {
            if (Save == null) return;
            if (Save.equippedPlayStyles == null) Save.equippedPlayStyles = new List<int>();
            if (Save.equippedPlayStyles.Count >= 3) return;
            for (int i = 0; i < _playStyleDefs.Count && Save.equippedPlayStyles.Count < 3; i++)
            {
                PlayStyleId ps = _playStyleDefs[i].id;
                if (GetPlayStyleRank(ps) != PlayStyleRank.Locked && !Save.equippedPlayStyles.Contains((int)ps))
                    Save.equippedPlayStyles.Add((int)ps);
            }
        }

        public string ToggleEquipPlayStyle(PlayStyleId id)
        {
            if (Save == null) return "No career active.";
            if (Save.equippedPlayStyles == null) Save.equippedPlayStyles = new List<int>();
            int key = (int)id;
            if (Save.equippedPlayStyles.Contains(key))
            {
                Save.equippedPlayStyles.Remove(key);
                return $"Unequipped {id}.";
            }
            if (GetPlayStyleRank(id) == PlayStyleRank.Locked)
                return "PlayStyle locked — build its required Stat & Personality first!";
            if (Save.equippedPlayStyles.Count >= 3)
                return "Max 3 PlayStyles active! Unequip one first.";
            Save.equippedPlayStyles.Add(key);
            return $"Equipped {id}!";
        }

        // --- BUSINESS INVESTMENTS (PASSIVE WEEKLY INCOME) ---
        public int GetWeeklyInvestmentIncome()
        {
            if (Save == null || Save.ownedInvestmentIds == null) return 0;
            int total = 0;
            for (int i = 0; i < _investmentCatalog.Count; i++)
            {
                if (Save.ownedInvestmentIds.Contains(_investmentCatalog[i].id))
                    total += Mathf.RoundToInt(_investmentCatalog[i].weeklyIncome * Mod.salaryMultiplier);
            }
            return total;
        }

        public string BuyBusinessInvestment(string invId)
        {
            if (Save == null) return "No career active.";
            BusinessInvestmentConfig inv = null;
            for (int i = 0; i < _investmentCatalog.Count; i++)
                if (_investmentCatalog[i].id == invId) { inv = _investmentCatalog[i]; break; }
            if (inv == null) return "Investment not found.";
            if (Save.OwnsInvestment(inv.id)) return "Business already owned!";

            int price = Mod.freeShopItems ? 0 : inv.cost;
            if (Save.money < price) return $"Need ${price:N0} to invest in {inv.name}.";

            Save.money -= price;
            Save.ownedInvestmentIds.Add(inv.id);
            Save.fans += inv.fanGrant;
            AddPersonalityPoints(inv.personality, inv.personalityPoints);
            RefreshSponsorOffers();
            AddNews($"Business Venture: {inv.name}", $"Generating +${inv.weeklyIncome:N0}/wk passive income (+{inv.personalityPoints} {inv.personality})!");
            AddSocialPost("@FootyBusiness", "Sports Biz Insider", "VENTURE", "#F59E0B",
                $"{Save.playerName} launches {inv.name}! Smart off-pitch investment paying ${inv.weeklyIncome:N0}/week. #FootballBusiness",
                _rng.Next(900, 6200));
            return $"Invested in {inv.name}! (+${inv.weeklyIncome:N0}/wk)";
        }

        // --- DREAM / TARGET CLUB AGENT PATHWAY ---
        public string SetTargetClub(string clubId)
        {
            if (Save == null || Save.manager.isActive) return "Available in Player Career.";
            if (clubId == Save.contract.clubId) return "You already play for this club!";
            ClubConfig club = World.GetClub(clubId);
            if (club == null) return "Club not found.";

            string lgId = Save.GetClubLeagueId(clubId, club.leagueId);
            LeagueConfig lg = World.GetLeague(lgId);
            int tier = Save.GetClubTier(clubId);
            int rating = Save.GetClubRating(clubId);
            int curOvr = Save.GetOverall();
            bool isDef = Save.position == PlayerPosition.GK || Save.position == PlayerPosition.CB ||
                         Save.position == PlayerPosition.LB || Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM;

            int reqOvr = Mathf.Clamp(Mathf.Max(curOvr + 2, rating - 5), 58, 91);
            if (rating >= 85) reqOvr = Mathf.Max(reqOvr, Save.provenInTopFootball ? 75 : 78);
            else if (rating >= 79) reqOvr = Mathf.Max(reqOvr, Save.provenInTopFootball ? 68 : 71);
            int reqContrib = isDef ? (rating >= 83 ? 8 : (rating >= 75 ? 5 : 3)) : (rating >= 83 ? 16 : (rating >= 75 ? 11 : 7));
            float reqAvg = rating >= 83 ? 7.45f : (rating >= 75 ? 7.15f : 6.90f);

            Save.targetClub = new TargetClubPlan
            {
                clubId = club.id,
                clubName = club.name,
                leagueId = lgId,
                divisionTier = tier,
                targetOverall = reqOvr,
                targetContributions = reqContrib,
                usesCleanSheets = isDef,
                targetAvgRating = reqAvg,
                completed = false,
                offerSent = false
            };

            AddNews($"Target Club Set: {club.name}", $"Your agent opened talks with {club.name}. Hit all 3 season milestones to trigger a guaranteed contract offer!");
            AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "RUMOR", club.primaryColor,
                $"EXCLUSIVE: {Save.playerName}'s agent has listed {club.name} as the player's DREAM TARGET! Scouts will monitor OVR ({reqOvr}+) & season form closely. #Transfers",
                _rng.Next(1800, 12500));
            EvaluateTargetClubProgress();
            return $"Target Club set to {club.name}!";
        }

        public void ClearTargetClub()
        {
            if (Save != null) Save.targetClub = new TargetClubPlan();
        }

        public void EvaluateTargetClubProgress()
        {
            if (Save == null || Save.manager.isActive || Save.targetClub == null || string.IsNullOrEmpty(Save.targetClub.clubId)) return;
            if (Save.targetClub.clubId == Save.contract.clubId) { Save.targetClub = new TargetClubPlan(); return; }
            if (Save.targetClub.offerSent) return;

            TargetClubPlan plan = Save.targetClub;
            int curOvr = Save.GetOverall();
            int curContrib = plan.usesCleanSheets
                ? Save.currentSeasonStats.cleanSheets
                : (Save.currentSeasonStats.goals + Save.currentSeasonStats.assists);
            float curAvg = Save.currentSeasonStats.AverageRating;
            int apps = Save.currentSeasonStats.appearances;

            bool metOvr = curOvr >= plan.targetOverall;
            bool metContrib = curContrib >= plan.targetContributions;
            bool metRating = apps >= 3 && curAvg >= plan.targetAvgRating;

            if (metOvr && metContrib && metRating)
            {
                ClubConfig target = World.GetClub(plan.clubId);
                if (target == null || !IsClubUnlockedBySteppingStoneGate(target)) return;
                plan.completed = true;
                plan.offerSent = true;
                if (!HasOfferFrom(target.id))
                {
                    string lgId = Save.GetClubLeagueId(target.id, target.leagueId);
                    LeagueConfig lg = World.GetLeague(lgId);
                    int tier = Save.GetClubTier(target.id);
                    int cRating = Save.GetClubRating(target.id);
                    float ratio = Mathf.Clamp01((curOvr - 50f) / 42f);
                    int minSal = lg != null ? lg.baseSalaryMin : 5000;
                    int maxSal = lg != null ? lg.baseSalaryMax : 120000;
                    int salary = Mathf.Max(minSal, Mathf.RoundToInt(Mathf.Lerp(minSal, maxSal, ratio) * GetAgentSalaryMultiplier() * 1.12f));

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
                        goalBonus = Mathf.Max(800, salary / 4),
                        contractWeeks = 52,
                        transferFee = CalculatePlayerMarketValue(),
                        promisedRole = curOvr >= cRating - 2 ? SquadRole.Starter : SquadRole.Rotation,
                        expiresWeek = Save.maxLeagueWeeks + 2
                    });
                    Save.fans += 4000;
                    AddNews($"DREAM CLUB BID: {target.name}!", $"You met every Agent milestone! {target.name} submitted an official ${salary:N0}/wk offer in CLUB -> Contract!");
                    AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "BREAKING", target.primaryColor,
                        $"BREAKING: {target.name} have tabled an official ${salary:N0}/wk contract to sign {Save.playerName} after an electric campaign! Check Transfer Inbox! #HereWeGo",
                        _rng.Next(9500, 42000));
                }
            }
        }

        // --- PRE-MATCH OBJECTIVES & RIVALRY DERBIES ---
        private void EnsureMatchObjectivesForWeek(FixtureData f, bool isRivalry, string rivalName)
        {
            if (Save.currentMatchObjectives == null) Save.currentMatchObjectives = new List<MatchObjective>();
            if (Save.currentMatchObjectives.Count > 0 && Save.currentMatchObjectives[0].id.StartsWith($"w{f.week}_")) return;

            Save.currentMatchObjectives.Clear();
            bool isDef = Save.position == PlayerPosition.GK || Save.position == PlayerPosition.CB ||
                         Save.position == PlayerPosition.LB || Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM;

            Save.currentMatchObjectives.Add(new MatchObjective
            {
                id = $"w{f.week}_rtg",
                description = isRivalry ? "Derby Composure: Match Rating >= 7.5" : "Impress the Boss: Match Rating >= 7.2",
                objectiveType = MatchObjectiveType.MinRating,
                targetValue = isRivalry ? 7.5f : 7.2f,
                rewardXp = isRivalry ? 45 : 28,
                rewardMoney = isRivalry ? 4500 : 1800,
                rewardTrust = isRivalry ? 6f : 3.5f,
                rewardPersonality = PersonalityType.Virtuoso,
                isRivalry = isRivalry
            });

            if (isDef)
            {
                Save.currentMatchObjectives.Add(new MatchObjective
                {
                    id = $"w{f.week}_def",
                    description = "Defensive Fortress: Keep a Clean Sheet",
                    objectiveType = MatchObjectiveType.CleanSheet,
                    targetValue = 1f,
                    rewardXp = 38,
                    rewardMoney = 2800,
                    rewardTrust = 5f,
                    rewardPersonality = PersonalityType.Heartbeat,
                    isRivalry = isRivalry
                });
            }
            else
            {
                Save.currentMatchObjectives.Add(new MatchObjective
                {
                    id = $"w{f.week}_ga",
                    description = Save.position == PlayerPosition.ST ? "Clinical Finisher: Score at least 1 Goal" : "Decisive Impact: Record 1+ Goal or Assist",
                    objectiveType = Save.position == PlayerPosition.ST ? MatchObjectiveType.ScoreGoal : MatchObjectiveType.GoalOrAssist,
                    targetValue = 1f,
                    rewardXp = 36,
                    rewardMoney = 2600,
                    rewardTrust = 4.5f,
                    rewardPersonality = PersonalityType.Maverick,
                    isRivalry = isRivalry
                });
            }

            Save.currentMatchObjectives.Add(new MatchObjective
            {
                id = $"w{f.week}_win",
                description = isRivalry ? $"Win the Derby vs {rivalName}!" : "Collect All 3 Points (Team Victory)",
                objectiveType = isRivalry ? MatchObjectiveType.BeatRival : MatchObjectiveType.WinMatch,
                targetValue = 1f,
                rewardXp = isRivalry ? 65 : 25,
                rewardMoney = isRivalry ? 8500 : 2000,
                rewardTrust = isRivalry ? 8f : 3.5f,
                rewardPersonality = PersonalityType.Heartbeat,
                isRivalry = isRivalry
            });
        }

        private void EvaluateMatchObjectives(MatchOutcome outcome)
        {
            if (Save.currentMatchObjectives == null || Save.currentMatchObjectives.Count == 0 || !outcome.userPlayed) return;

            bool userIsHome = outcome.fixture.homeClubId == Save.contract.clubId;
            int myG = userIsHome ? outcome.homeGoals : outcome.awayGoals;
            int oppG = userIsHome ? outcome.awayGoals : outcome.homeGoals;
            bool won = myG > oppG;
            bool cleanSheet = oppG == 0;

            if (outcome.isRivalryMatch && won) Save.rivalryMatchesWon++;

            int hitCount = 0;
            int totalCash = 0;
            int totalXp = 0;
            List<string> lines = new List<string>();

            for (int i = 0; i < Save.currentMatchObjectives.Count; i++)
            {
                MatchObjective obj = Save.currentMatchObjectives[i];
                bool ok = false;
                switch (obj.objectiveType)
                {
                    case MatchObjectiveType.MinRating: ok = outcome.userRating >= obj.targetValue; break;
                    case MatchObjectiveType.ScoreGoal: ok = outcome.userGoals >= Mathf.RoundToInt(obj.targetValue); break;
                    case MatchObjectiveType.GoalOrAssist: ok = (outcome.userGoals + outcome.userAssists) >= Mathf.RoundToInt(obj.targetValue); break;
                    case MatchObjectiveType.CleanSheet: ok = cleanSheet; break;
                    case MatchObjectiveType.WinMatch:
                    case MatchObjectiveType.BeatRival: ok = won; break;
                }
                obj.completed = ok;
                if (ok)
                {
                    hitCount++;
                    int cash = Mathf.RoundToInt(obj.rewardMoney * Mod.salaryMultiplier);
                    int xp = Mathf.RoundToInt(obj.rewardXp * Mod.xpMultiplier);
                    totalCash += cash;
                    totalXp += xp;
                    Save.money += cash;
                    Save.coachTrust = Mathf.Clamp(Save.coachTrust + obj.rewardTrust, 0f, 100f);
                    DistributeMatchXp(xp);
                    AddPersonalityPoints(obj.rewardPersonality, obj.isRivalry ? 18 : 10);
                    lines.Add($"✓ {obj.description} (+${cash:N0}, +{xp} XP)");
                }
                else
                {
                    lines.Add($"✗ {obj.description}");
                }
            }

            outcome.objectivesCompletedCount = hitCount;
            outcome.objectivesSummary = string.Join("\n", lines);
            if (hitCount == Save.currentMatchObjectives.Count)
            {
                Save.fans += outcome.isRivalryMatch ? 2200 : 750;
                AddNews("3/3 Match Objectives Cleared!", $"Perfect checklist: +${totalCash:N0} bonus & +{totalXp} XP!");
            }
        }

        // --- INTERACTIVE WEEKLY CAREER DILEMMAS ---
        private void TryTriggerWeeklyDilemma()
        {
            if (Save.activeDilemma != null && Save.activeDilemma.active) return;
            if (_rng.NextDouble() > 0.38) return;

            int pick = _rng.Next(5);
            ClubConfig club = GetUserClub();
            string clubName = club != null ? club.name : "the club";
            CareerDilemma d = new CareerDilemma { id = $"dil_s{Save.seasonNumber}_w{Save.currentWeek}", active = true };

            if (pick == 0)
            {
                d.source = "POST-MATCH PRESS";
                d.headline = "Headline Interview Request";
                d.prompt = $"Reporters ask who deserves credit for {clubName}'s recent run of form. How do you respond?";
                d.optionLabels = new[] { "Claim the Spotlight", "Break Down the Tactics", "Praise the Whole Squad" };
                d.optionEffects = new[] { "+22 Maverick • +1,200 Fans • -3 Trust", "+22 Virtuoso • +30 Passing XP • +4 Trust", "+22 Heartbeat • +8 Trust • +6 Morale" };
            }
            else if (pick == 1)
            {
                d.source = "LOCKER ROOM";
                d.headline = "Extra Free-Kick Session";
                d.prompt = $"After training, two senior teammates invite you to stay late for set-piece & tactical drills.";
                d.optionLabels = new[] { "Challenge Them 1v1 Shooting", "Study Keeper Tendencies", "Organize Team Bonding Dinner" };
                d.optionEffects = new[] { "+20 Maverick • +35 Shooting XP • -6 HP", "+22 Virtuoso • +35 Passing/Drib XP • -4 HP", "+24 Heartbeat • +9 Trust • +10 Morale" };
            }
            else if (pick == 2)
            {
                d.source = "COMMERCIAL AGENT";
                d.headline = "Viral Brand Campaign Offer";
                d.prompt = $"A streetwear director wants you to film a midnight commercial shoot right before matchday.";
                d.optionLabels = new[] { "Shoot the Commercial (+$9K)", "Negotiate Off-Day Analytics Collab", "Decline & Focus on Match Prep" };
                d.optionEffects = new[] { "+25 Maverick • +$9,000 • +1,600 Fans • -8 HP", "+20 Virtuoso • +$4,500 • +600 Fans", "+22 Heartbeat • +7 Trust • +8 HP" };
            }
            else if (pick == 3)
            {
                d.source = "FAN COMMUNITY";
                d.headline = "Academy Kids Visit Training";
                d.prompt = $"Local youth academy players are waiting outside {clubName}'s gates hoping to meet you.";
                d.optionLabels = new[] { "Show Off Freestyle Tricks", "Coach Their Passing Technique", "Sign Jerseys & Donate Boots" };
                d.optionEffects = new[] { "+20 Maverick • +1,400 Fans • +5 Morale", "+22 Virtuoso • +25 Dribbling XP • +800 Fans", "+26 Heartbeat • +1,800 Fans • +7 Trust" };
            }
            else
            {
                d.source = "TRANSFER RUMOR MILL";
                d.headline = "Scouts Spotted in the Stands";
                d.prompt = $"Journalists claim scouts from rival European clubs attended {clubName}'s last match to watch you.";
                d.optionLabels = new[] { "\"I'm Built for the Biggest Stage\"", "\"I Let My Stats Speak for Me\"", "\"I'm 100% Committed to This Crest\"" };
                d.optionEffects = new[] { "+24 Maverick • +1,800 Fans • -4 Trust", "+24 Virtuoso • +25 All-Round XP • +5 Morale", "+24 Heartbeat • +10 Trust • +900 Fans" };
            }
            Save.activeDilemma = d;
        }

        public string ResolveDilemma(int choiceIndex)
        {
            if (Save == null || Save.activeDilemma == null || !Save.activeDilemma.active) return "No active dilemma.";
            int idx = Mathf.Clamp(choiceIndex, 0, 2);
            string label = Save.activeDilemma.optionLabels[idx];
            string resMsg;

            if (idx == 0) // Maverick
            {
                AddPersonalityPoints(PersonalityType.Maverick, 24);
                Save.fans += 1400;
                Save.money += Mathf.RoundToInt(4500 * Mod.salaryMultiplier);
                Save.stats.shooting.AddXp(24f * Mod.xpMultiplier);
                Save.coachTrust = Mathf.Clamp(Save.coachTrust - 2f, 0f, 100f);
                resMsg = $"MAVERICK choice: \"{label}\" (+24 Maverick, +1.4K Fans, +$4.5K)";
                AddSocialPost("@FootyBuzz", "Football Viral Clips", "MAVERICK", "#F59E0B",
                    $"\"{label}\" — {Save.playerName} never shies away from the spotlight! Fans are going wild online. #Maverick",
                    _rng.Next(1500, 8800));
            }
            else if (idx == 1) // Virtuoso
            {
                AddPersonalityPoints(PersonalityType.Virtuoso, 24);
                Save.stats.passing.AddXp(30f * Mod.xpMultiplier);
                Save.stats.dribbling.AddXp(26f * Mod.xpMultiplier);
                Save.morale = Mathf.Clamp(Save.morale + 5f, 0f, 100f);
                Save.coachTrust = Mathf.Clamp(Save.coachTrust + 3f, 0f, 100f);
                resMsg = $"VIRTUOSO choice: \"{label}\" (+24 Virtuoso, +XP Passing & Dribbling)";
                AddSocialPost("@TacticalBoard", "Tactical Analysts", "VIRTUOSO", "#38BDF8",
                    $"Impressive football IQ from {Save.playerName}: \"{label}\". Pure technician mentality. #Virtuoso",
                    _rng.Next(900, 5200));
            }
            else // Heartbeat
            {
                AddPersonalityPoints(PersonalityType.Heartbeat, 26);
                Save.coachTrust = Mathf.Clamp(Save.coachTrust + 8f, 0f, 100f);
                Save.morale = Mathf.Clamp(Save.morale + 8f, 0f, 100f);
                Save.fans += 950;
                if (!Mod.unlimitedStamina) Save.stamina = Mathf.Clamp(Save.stamina + 6f, 0f, 100f);
                resMsg = $"HEARTBEAT choice: \"{label}\" (+26 Heartbeat, +8 Trust, +8 Morale)";
                AddSocialPost("@ClubSupporters", "Home End Ultras", "HEARTBEAT", "#10B981",
                    $"Proper team leader! {Save.playerName} won over the dressing room and the stands today. #Heartbeat",
                    _rng.Next(1200, 6500));
            }

            Save.activeDilemma.active = false;
            SyncUserInClubSquad();
            return resMsg;
        }

        // --- REACTIVE SOCIAL MEDIA FEED (WITH VISUAL EDITORIAL ILLUSTRATIONS!) ---
        public void AddSocialPost(string handle, string authorName, string tag, string accentHex, string body, int likes, string artKey = "")
        {
            if (Save == null) return;
            if (Save.socialFeed == null) Save.socialFeed = new List<SocialPost>();
            if (string.IsNullOrEmpty(artKey)) artKey = InferSocialArtKey(tag, handle);
            Save.socialFeed.Insert(0, new SocialPost
            {
                season = Save.seasonNumber,
                week = Save.currentWeek,
                handle = handle,
                authorName = authorName,
                tag = tag,
                accentHex = accentHex,
                artKey = artKey,
                body = body,
                likes = likes,
                commentsCount = Mathf.Max(12, likes / _rng.Next(14, 28))
            });
            if (Save.socialFeed.Count > 28) Save.socialFeed.RemoveRange(28, Save.socialFeed.Count - 28);
        }

        private static string InferSocialArtKey(string tag, string handle)
        {
            string u = (tag ?? "").ToUpperInvariant();
            if (u.Contains("HERE") || u.Contains("OFFICIAL") || u.Contains("BREAKING") || u.Contains("RUMOR")) return "evt_contract_signing";
            if (u.Contains("VENTURE") || u.Contains("GALA") || u.Contains("MAVERICK")) return "evt_luxury_gala";
            if (u.Contains("DEBATE") || u.Contains("PRESS")) return "evt_press_conference";
            if (u.Contains("MOTM") || u.Contains("HEARTBEAT")) return "evt_fan_ultras";
            if (u.Contains("VIRTUOSO")) return "bg_training_pitch";
            return "bg_stadium_hero";
        }

        private void GeneratePostMatchSocialBuzz(MatchOutcome outcome)
        {
            if (outcome == null || !outcome.userPlayed) return;
            ClubConfig myClub = GetUserClub();
            string shortTag = myClub != null ? myClub.shortName : "CLUB";
            string col = myClub != null ? myClub.primaryColor : "#10B981";
            string hName = World.GetClub(outcome.fixture.homeClubId)?.shortName ?? "HOM";
            string aName = World.GetClub(outcome.fixture.awayClubId)?.shortName ?? "AWY";

            if (outcome.userGoals >= 2 || outcome.userMotm)
            {
                AddSocialPost("@OptaPitch", "OptaPitch Stats", "MOTM", "#F59E0B",
                    $"{outcome.userRating:0.0} — {Save.playerName} delivered {outcome.userGoals}G {outcome.userAssists}A in {hName} {outcome.homeGoals}-{outcome.awayGoals} {aName}.{(outcome.isRivalryMatch ? " DERBY HERO!" : "")} Electric. #{shortTag}",
                    _rng.Next(2400, 22000));
            }
            else if (outcome.userGoals >= 1 || outcome.userAssists >= 1)
            {
                AddSocialPost($"@{shortTag}FanTV", $"{myClub?.name} Supporters", shortTag, col,
                    $"What a shift from {Save.playerName} ({outcome.userGoals}G {outcome.userAssists}A, {outcome.userRating:0.0} RTG) against {(outcome.fixture.homeClubId == Save.contract.clubId ? aName : hName)}! Start him every week!",
                    _rng.Next(850, 7400));
            }
            else if (outcome.userRating < 6.4f)
            {
                AddSocialPost("@MatchdayDebate", "Pundits Live", "DEBATE", "#EF4444",
                    $"Quiet afternoon for {Save.playerName} ({outcome.userRating:0.0} RTG) in {hName} {outcome.homeGoals}-{outcome.awayGoals} {aName}. Needs a sharper response in training this week.",
                    _rng.Next(450, 3100));
            }
        }

        private void GenerateWeeklyWorldSocialPost()
        {
            if (Save.currentWeek % 2 != 0 || World.leagues == null || World.leagues.Count == 0) return;
            LeagueConfig lg = World.leagues[_rng.Next(World.leagues.Count)];
            List<ClubStanding> tbl = GetSortedStandingsByLeague(lg.id);
            if (tbl.Count >= 2)
            {
                List<LeaguePlayerStatRow> top = GetLeagueTopScorers(lg.id, 1);
                string scorerTxt = top.Count > 0 && top[0].goals > 0 ? $" Top scorer: {top[0].playerName} ({top[0].clubShort}, {top[0].goals}G)." : "";
                AddSocialPost("@GlobalLeagueWire", $"{lg.shortName} Matchday Digest", lg.shortName, "#38BDF8",
                    $"{lg.name} W{Save.currentWeek}: {tbl[0].clubName} ({tbl[0].points} pts) lead {tbl[1].clubName} ({tbl[1].points} pts)!{scorerTxt}",
                    _rng.Next(1100, 18500));
            }
        }

    }
}