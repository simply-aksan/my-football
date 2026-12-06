using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {        // =====================================================================
        // NATIONAL FA CUP (Weeks 6, 12, 17)
        // =====================================================================
        private void SeedNationalCupQuarterFinal()
        {
            Save.nationalCup = new NationalCupState { active = true, userRoundReached = 1, userEliminated = false };
            ClubConfig opp = PickRandomOpponentClub(Save.ActiveClubId);
            Save.fixtures.Add(new FixtureData
            {
                week = 6,
                divisionTier = 0,
                competition = CompetitionType.NationalCupQF,
                homeClubId = Save.ActiveClubId,
                awayClubId = opp.id
            });
        }

        private void ResolveNationalCupMatch(FixtureData f, MatchOutcome outcome = null)
        {
            string winner = DetermineKnockoutWinner(f);
            bool userWon = winner == Save.ActiveClubId;
            if (f.homeGoals == f.awayGoals && outcome != null)
            {
                int winPens = _rng.Next(4, 6);
                int losePens = winPens - 1;
                string winName = World.TryGetClub(winner)?.shortName ?? "Winner";
                outcome.penaltySummary = $"PENALTIES: {winName} advance {winPens}-{losePens} on spot-kicks!";
            }

            if (f.competition == CompetitionType.NationalCupQF)
            {
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 2;
                    ClubConfig opp = PickRandomOpponentClub(Save.ActiveClubId, preferHigherTier: true);
                    Save.fixtures.Add(new FixtureData
                    {
                        week = 12,
                        divisionTier = 0,
                        competition = CompetitionType.NationalCupSF,
                        homeClubId = opp.id,
                        awayClubId = Save.ActiveClubId
                    });
                    AddNews($"{World.nationalCupName}: Into the Semis!", $"{GetUserClub()?.name} advanced to the Semi-Final!{(outcome != null && !string.IsNullOrEmpty(outcome.penaltySummary) ? " " + outcome.penaltySummary : "")}");
                }
                else
                {
                    Save.nationalCup.userEliminated = true;
                    Save.nationalCup.championClubId = PickRandomDiv1ClubId(Save.ActiveClubId);
                    AddNews($"{World.nationalCupName}: Knocked Out", $"{GetUserClub()?.name} exited in the Quarter-Finals.{(outcome != null && !string.IsNullOrEmpty(outcome.penaltySummary) ? " " + outcome.penaltySummary : "")}");
                }
            }
            else if (f.competition == CompetitionType.NationalCupSF)
            {
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 3;
                    ClubConfig opp = World.GetClub(PickRandomDiv1ClubId(Save.ActiveClubId));
                    Save.fixtures.Add(new FixtureData
                    {
                        week = 17,
                        divisionTier = 0,
                        competition = CompetitionType.NationalCupFinal,
                        homeClubId = Save.ActiveClubId,
                        awayClubId = opp.id
                    });
                    AddNews($"{World.nationalCupName}: FINALISTS!", $"{GetUserClub()?.name} reached the {World.nationalCupName} Final against {opp.name}!");
                }
                else
                {
                    Save.nationalCup.userEliminated = true;
                    Save.nationalCup.championClubId = PickRandomDiv1ClubId(Save.ActiveClubId);
                    AddNews($"{World.nationalCupName}: Semi-Final Heartbreak", $"{GetUserClub()?.name} fell in the Semi-Finals.");
                }
            }
            else if (f.competition == CompetitionType.NationalCupFinal)
            {
                Save.nationalCup.championClubId = winner;
                Save.nationalCup.runnerUpClubId = winner == f.homeClubId ? f.awayClubId : f.homeClubId;
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 4;
                    int prize = Mathf.RoundToInt(120000 * Mod.salaryMultiplier);
                    if (Save.manager.isActive)
                    {
                        Save.manager.clubBudget += 650000;
                        Save.manager.managerTrophies++;
                    }
                    else
                    {
                        Save.money += prize;
                        Save.fans += 7500;
                        Save.careerTrophies++;
                    }
                    AddAward(AwardCategory.ClubTrophy, $"{World.nationalCupName} Winner",
                        $"{GetUserClub()?.name} lifted the domestic cup trophy!", "trophy_facup");
                }
                else
                {
                    Save.nationalCup.userEliminated = true;
                }
            }
        }

        private ClubConfig PickRandomOpponentClub(string excludeId, bool preferHigherTier = false)
        {
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                if (World.clubs[i].id == excludeId) continue;
                if (preferHigherTier && Save.GetClubTier(World.clubs[i].id) > 2) continue;
                pool.Add(World.clubs[i]);
            }
            if (pool.Count == 0) return World.clubs[0];
            return pool[_rng.Next(pool.Count)];
        }

        private string PickRandomDiv1ClubId(string excludeId)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                string id = World.clubs[i].id;
                if (id != excludeId && Save.GetClubTier(id) == 1) ids.Add(id);
            }
            return ids.Count > 0 ? ids[_rng.Next(ids.Count)] : World.clubs[0].id;
        }

        // =====================================================================
        // NATIONAL TEAM & WORLD CUP (Weeks 21..23)
        // =====================================================================
        private void TryStartWorldCupOrFinalizeSeason()
        {
            bool isWorldCupSeason = (Save.seasonNumber % 4 == 0) || Mod.forceWorldCupThisSeason;
            if (!Save.manager.isActive && isWorldCupSeason)
            {
                if (!Save.international.calledUp && (Save.GetOverall() >= 68 || Mod.alwaysStarter || Mod.forceWorldCupThisSeason))
                {
                    Save.international.calledUp = true;
                }

                if (Save.international.calledUp)
                {
                    StartWorldCupTournament();
                    return;
                }
            }
            FinalizeSeason();
        }

        private void StartWorldCupTournament()
        {
            Save.currentWeek = 21;
            Save.international.worldCupGoalsThisTournament = 0;
            Save.international.worldCupAssistsThisTournament = 0;
            Save.international.worldCupRatingSum = 0f;
            Save.international.worldCupAppsThisTournament = 0;

            string opp = PickWorldCupOpponent(Save.nationality);
            Save.worldCup = new WorldCupState
            {
                active = true,
                stage = 1,
                userNation = Save.nationality,
                currentOpponentNation = opp,
                currentOpponentRating = _rng.Next(75, 83)
            };
            Save.worldCup.logLines.Add($"Called up for {Save.nationality} in the World Cup Quarter-Final vs {opp}!");
            AddNews("WORLD CUP KICKOFF!", $"{Save.playerName} joins {Save.nationality} for the World Cup Quarter-Final against {opp}!");
        }

        private void ResolveWorldCupMatchOutcome(MatchOutcome outcome)
        {
            Save.international.caps++;
            Save.international.goals += outcome.userGoals;
            Save.international.assists += outcome.userAssists;
            Save.international.worldCupGoalsThisTournament += outcome.userGoals;
            Save.international.worldCupAssistsThisTournament += outcome.userAssists;
            Save.international.worldCupRatingSum += outcome.userRating;
            Save.international.worldCupAppsThisTournament++;
            Save.fans += 4500 + outcome.userGoals * 2500;
            Save.money += Mathf.RoundToInt(40000 * Mod.salaryMultiplier);

            bool userWon = outcome.homeGoals > outcome.awayGoals;
            if (outcome.homeGoals == outcome.awayGoals)
            {
                // Penalty shootout!
                userWon = _rng.NextDouble() < (Mod.boostKeyMomentOdds ? 0.72 : 0.55);
                Save.worldCup.logLines.Add(userWon ? "Won dramatic Penalty Shootout!" : "Lost on penalties.");
            }

            string stageName = Save.worldCup.stage == 1 ? "Quarter-Final" : (Save.worldCup.stage == 2 ? "Semi-Final" : "Final");
            Save.worldCup.logLines.Add($"{stageName}: {Save.worldCup.userNation} {outcome.homeGoals}-{outcome.awayGoals} {Save.worldCup.currentOpponentNation} ({(userWon ? "WIN" : "OUT")})");

            if (!userWon)
            {
                Save.worldCup.active = false;
                Save.worldCup.stage = 4;
                Save.worldCup.championNation = PickWorldCupOpponent(Save.nationality);
                AddNews("World Cup Campaign Ends", $"{Save.nationality} exited in the {stageName}. {Save.worldCup.championNation} won the trophy.");
                FinalizeSeason();
                return;
            }

            if (Save.worldCup.stage < 3)
            {
                Save.worldCup.stage++;
                Save.currentWeek++;
                string nextOpp = PickWorldCupOpponent(Save.nationality, Save.worldCup.currentOpponentNation);
                Save.worldCup.currentOpponentNation = nextOpp;
                Save.worldCup.currentOpponentRating = Save.worldCup.stage == 2 ? _rng.Next(80, 87) : _rng.Next(84, 91);
                Save.stamina = Mathf.Clamp(Save.stamina + 35f, 0f, 100f);
                AddNews($"World Cup {(Save.worldCup.stage == 2 ? "Semi-Final" : "FINAL")}!",
                    $"{Save.nationality} advance to face {nextOpp}!");
            }
            else
            {
                // WORLD CUP CHAMPIONS!!
                Save.worldCup.active = false;
                Save.worldCup.stage = 4;
                Save.worldCup.championNation = Save.nationality;
                Save.international.worldCupTitles++;
                Save.careerTrophies++;
                Save.fans += 50000;
                Save.money += Mathf.RoundToInt(500000 * Mod.salaryMultiplier);

                AddAward(AwardCategory.WorldHonor, "WORLD CUP CHAMPION",
                    $"Lifted the World Cup with {Save.nationality}! ({Save.international.worldCupGoalsThisTournament}G {Save.international.worldCupAssistsThisTournament}A)",
                    "trophy_worldcup");

                float wcAvg = Save.international.worldCupAppsThisTournament > 0
                    ? Save.international.worldCupRatingSum / Save.international.worldCupAppsThisTournament
                    : 0f;
                if (wcAvg >= 7.5f)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.WorldHonor, "World Cup Golden Ball",
                        $"Best Player of the Tournament (Avg {wcAvg:0.00})", "trophy_ballondor");
                }
                if (Save.international.worldCupGoalsThisTournament >= 3)
                {
                    AddAward(AwardCategory.WorldHonor, "World Cup Golden Boot",
                        $"Top Scorer with {Save.international.worldCupGoalsThisTournament} goals!", "trophy_goldenboot");
                }

                FinalizeSeason();
            }
        }

        private string PickWorldCupOpponent(string exclude1, string exclude2 = "")
        {
            List<string> pool = new List<string>();
            for (int i = 0; i < World.nationalities.Count; i++)
            {
                string n = World.nationalities[i];
                if (n != exclude1 && n != exclude2) pool.Add(n);
            }
            return pool.Count > 0 ? pool[_rng.Next(pool.Count)] : "Brazil";
        }

        // =====================================================================
        // REALISTIC END-OF-SEASON CLUB, INDIVIDUAL & BALLON D'OR AWARDS
        // =====================================================================
        private void FinalizeSeason()
        {
            if (Save.seasonEndedWaitingSummary) return;

            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week == 20 && f.competition == CompetitionType.ContinentalFinal && f.played)
                {
                    Save.continentalCup.finalPlayed = true;
                    Save.continentalCup.finalHomeGoals = f.homeGoals;
                    Save.continentalCup.finalAwayGoals = f.awayGoals;
                    Save.continentalCup.championClubId = DetermineKnockoutWinner(f);
                }
            }

            int userTier = GetUserDivisionTier();
            List<ClubStanding> userDivStandings = GetSortedStandings(userTier);
            int userClubPos = 1;
            ClubStanding myStanding = null;
            for (int i = 0; i < userDivStandings.Count; i++)
            {
                if (userDivStandings[i].clubId == Save.ActiveClubId)
                {
                    userClubPos = i + 1;
                    myStanding = userDivStandings[i];
                    break;
                }
            }

            List<string> highlights = new List<string>();
            DivisionConfig userDiv = World.GetDivision(userTier);
            bool wonLeague = userClubPos == 1;
            bool wonNationalCup = Save.nationalCup != null && Save.nationalCup.championClubId == Save.ActiveClubId;
            bool wonContinental = Save.continentalCup != null && Save.continentalCup.finalPlayed && Save.continentalCup.championClubId == Save.ActiveClubId;
            bool unbeaten = myStanding != null && myStanding.played >= 18 && myStanding.lost == 0;

            // --- CLUB HONORS ---
            if (wonLeague)
            {
                int prize = Mathf.RoundToInt((userDiv != null ? userDiv.championPrize : 50000) * Mod.salaryMultiplier);
                if (Save.manager.isActive)
                {
                    Save.manager.managerTrophies++;
                    Save.manager.clubBudget += prize * 4;
                }
                else
                {
                    Save.careerTrophies++;
                    Save.money += prize;
                    Save.fans += (4 - userTier) * 3000;
                }
                string title = $"{(userDiv != null ? userDiv.name : "League")} Champion";
                AddAward(AwardCategory.ClubTrophy, title, $"{GetUserClub()?.name} finished 1st with {myStanding?.points ?? 0} pts!", "trophy_continental");
                highlights.Add($"CHAMPION: {title}");
            }

            if (unbeaten)
            {
                AddAward(AwardCategory.ClubTrophy, "Invincibles Shield", $"{GetUserClub()?.name} went all 18 league matches UNBEATEN!", "trophy_continental");
                highlights.Add("INVINCIBLES SEASON (0 Losses)!");
            }

            if (wonContinental)
            {
                int cupPrize = Mathf.RoundToInt(350000 * Mod.salaryMultiplier);
                if (Save.manager.isActive)
                {
                    Save.manager.managerTrophies++;
                    Save.manager.clubBudget += 2500000;
                }
                else
                {
                    Save.careerTrophies++;
                    Save.money += cupPrize;
                    Save.fans += 16000;
                }
                AddAward(AwardCategory.ClubTrophy, World.continentalCupName, $"Champions of the Continent with {GetUserClub()?.name}!", "trophy_continental");
                highlights.Add($"CONTINENTAL CHAMPIONS!");
            }

            if (wonLeague && wonNationalCup && wonContinental && userTier == 1)
            {
                if (Save.manager.isActive) Save.manager.managerTrophies++;
                else Save.careerTrophies++;
                AddAward(AwardCategory.ClubTrophy, "THE CONTINENTAL TREBLE", $"Historic Triple Crown: Div 1 + {World.nationalCupName} + {World.continentalCupName}!", "trophy_ballondor");
                highlights.Add("HISTORIC CONTINENTAL TREBLE!");
            }
            else if (wonLeague && wonNationalCup)
            {
                AddAward(AwardCategory.ClubTrophy, "Domestic Double", $"Won both League Title & {World.nationalCupName} in Season {Save.seasonNumber}!", "trophy_continental");
                highlights.Add("DOMESTIC DOUBLE!");
            }

            // --- INDIVIDUAL / MANAGER HONORS ---
            if (Save.manager.isActive)
            {
                if (wonLeague || userClubPos <= 2 || wonContinental)
                {
                    Save.manager.managerTrophies++;
                    AddAward(AwardCategory.ManagerAward, $"Div {userTier} Manager of the Season",
                        $"Guided {GetUserClub()?.name} to #{userClubPos} ({Save.manager.seasonWins}W-{Save.manager.seasonDraws}D-{Save.manager.seasonLosses}L)", "manager_clipboard");
                    highlights.Add($"Div {userTier} Manager of the Season");
                }
            }
            else
            {
                List<ScorerEntry> scorers = GetSortedScorers(userTier);
                if (scorers.Count > 0 && scorers[0].isUser && scorers[0].goals > 0)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Golden Boot", $"{scorers[0].goals} league goals in Season {Save.seasonNumber}", "trophy_goldenboot");
                    highlights.Add($"Golden Boot ({scorers[0].goals}G)");

                    if (userTier == 1 && scorers[0].goals >= 14)
                    {
                        Save.careerTrophies++;
                        AddAward(AwardCategory.WorldHonor, "Continental Golden Shoe", $"Top marksman in top-flight football ({scorers[0].goals} goals)!", "trophy_goldenboot");
                        highlights.Add("Continental Golden Shoe!");
                    }
                }

                // Playmaker Award (Most Assists — directly from full league assist leaderboard!)
                List<LeaguePlayerStatRow> topAssisters = GetLeagueTopAssists(userTier, 1);
                if (topAssisters.Count > 0 && topAssisters[0].isUser && topAssisters[0].assists >= 6)
                {
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Playmaker of the Season", $"{topAssisters[0].assists} league assists!", "trophy_goldenboot");
                    highlights.Add($"Playmaker Award ({topAssisters[0].assists}A)");
                }

                // Golden Glove / Best Defender
                bool isDefPos = Save.position == PlayerPosition.GK || Save.position == PlayerPosition.CB ||
                                Save.position == PlayerPosition.LB || Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM;
                if (isDefPos && Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.3f && Save.currentSeasonStats.cleanSheets >= 5)
                {
                    string title = Save.position == PlayerPosition.GK ? "Golden Glove Award" : "Defender of the Season";
                    AddAward(AwardCategory.IndividualSeason, title, $"{Save.currentSeasonStats.cleanSheets} clean sheets • Avg {Save.currentSeasonStats.AverageRating:0.00}", "trophy_continental");
                    highlights.Add(title);
                }

                // Golden Boy (U21)
                if (Save.age <= 21 && Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.30f)
                {
                    AddAward(AwardCategory.IndividualSeason, "Golden Boy Award (U21)", $"Best young talent of Season {Save.seasonNumber} (Age {Save.age}, Avg {Save.currentSeasonStats.AverageRating:0.00})", "trophy_ballondor");
                    highlights.Add("Golden Boy (U21)");
                }

                // Team of the Season (TOTS XI)
                if (Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.25f)
                {
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Team of the Season (XI)", $"Selected as best {Save.position} in Division {userTier}!", "trophy_continental");
                }

                // League MVP
                if (Save.currentSeasonStats.appearances >= 10 && Save.currentSeasonStats.AverageRating >= 7.60f)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.IndividualSeason, $"Div {userTier} Player of the Season", $"League MVP (Avg {Save.currentSeasonStats.AverageRating:0.00})", "trophy_ballondor");
                    highlights.Add($"Div {userTier} MVP");
                }

                // Puskas Goal of the Season
                if (Save.currentSeasonStats.spectacularGoals >= 2 || Save.currentSeasonStats.goals >= 20)
                {
                    AddAward(AwardCategory.WorldHonor, "Puskas Goal of the Season", "Awarded for breathtaking wonder-strikes across the season!", "trophy_goldenboot");
                    highlights.Add("Puskas Goal of the Season");
                }

                // BALLON D'OR TOP-3 CEREMONY
                string ballonMsg = RunBallonDorCeremony(userTier, wonLeague, wonContinental, Save.worldCup?.championNation == Save.nationality);
                if (!string.IsNullOrEmpty(ballonMsg)) highlights.Add(ballonMsg);
            }

            // Promotion / Relegation
            string moveNote = ApplyPromotionAndRelegation();
            if (!string.IsNullOrEmpty(moveNote)) highlights.Add(moveNote);

            // Archive season record
            Save.seasonHistory.Add(new CareerSeasonRecord
            {
                seasonNumber = Save.seasonNumber,
                age = Save.age,
                clubName = GetUserClub()?.name ?? Save.ActiveClubId,
                divisionTier = userTier,
                finalLeaguePosition = userClubPos,
                overallAtEnd = Save.GetOverall(),
                appearances = Save.manager.isActive ? (Save.manager.seasonWins + Save.manager.seasonDraws + Save.manager.seasonLosses) : Save.currentSeasonStats.appearances,
                goals = Save.manager.isActive ? Save.manager.seasonWins : Save.currentSeasonStats.goals,
                assists = Save.manager.isActive ? Save.manager.seasonDraws : Save.currentSeasonStats.assists,
                averageRating = Save.currentSeasonStats.AverageRating,
                isManagerSeason = Save.manager.isActive,
                highlights = highlights.Count > 0 ? string.Join(" | ", highlights) : $"Finished #{userClubPos} in Div {userTier}"
            });

            string cupChampName = !string.IsNullOrEmpty(Save.continentalCup.championClubId)
                ? World.GetClub(Save.continentalCup.championClubId)?.name
                : "N/A";

            string ballonBlock = "";
            if (!Save.manager.isActive && Save.lastBallonDorRanking.Count >= 3)
            {
                ballonBlock = $"\nBallon d'Or Top 3:\n" +
                    $"1. {Save.lastBallonDorRanking[0].playerName} ({Save.lastBallonDorRanking[0].votePoints} pts)\n" +
                    $"2. {Save.lastBallonDorRanking[1].playerName} ({Save.lastBallonDorRanking[1].votePoints} pts)\n" +
                    $"3. {Save.lastBallonDorRanking[2].playerName} ({Save.lastBallonDorRanking[2].votePoints} pts)\n";
            }

            Save.pendingSeasonSummaryText =
                $"SEASON {Save.seasonNumber} COMPLETE ({(Save.manager.isActive ? "MANAGER" : "PLAYER")})\n" +
                $"Club: {GetUserClub()?.name} (Finished #{userClubPos} in Div {userTier})\n" +
                (Save.manager.isActive
                    ? $"Record: {Save.manager.seasonWins}W - {Save.manager.seasonDraws}D - {Save.manager.seasonLosses}L\n"
                    : $"Apps: {Save.currentSeasonStats.appearances}  |  Goals: {Save.currentSeasonStats.goals}  |  Assists: {Save.currentSeasonStats.assists}  |  Avg: {Save.currentSeasonStats.AverageRating:0.00}\n") +
                $"{World.continentalCupName} Winner: {cupChampName}\n" +
                ballonBlock +
                (highlights.Count > 0 ? "\nHonors & Highlights:\n• " + string.Join("\n• ", highlights) : "");

            Save.seasonEndedWaitingSummary = true;
            AddNews($"Season {Save.seasonNumber} Ceremony", Save.seasonHistory[Save.seasonHistory.Count - 1].highlights);
        }

        private string RunBallonDorCeremony(int userTier, bool wonLeague, bool wonContinental, bool wonWorldCup)
        {
            Save.lastBallonDorRanking.Clear();

            // Compute realistic voting score for User
            int userScore = 0;
            if (userTier == 1) userScore += 180;
            else if (userTier == 2) userScore += 65;
            else userScore += 15;

            userScore += Mathf.RoundToInt(Save.currentSeasonStats.AverageRating * 30f);
            userScore += Save.currentSeasonStats.goals * 8 + Save.currentSeasonStats.assists * 6;
            if (wonLeague && userTier == 1) userScore += 85;
            if (wonContinental) userScore += 130;
            if (wonWorldCup) userScore += 160;

            // 2 rival world-class NPC stars from Div 1 clubs
            List<ClubStanding> d1 = GetSortedStandings(1);
            string c1Name = d1.Count > 0 ? d1[0].clubName : "Real Madrid";
            string c2Name = d1.Count > 1 ? d1[1].clubName : "Manchester City";

            int npc1Score = _rng.Next(415, 520);
            int npc2Score = _rng.Next(370, 470);

            Save.lastBallonDorRanking.Add(new BallonDorNominee
            {
                playerName = Save.playerName,
                clubName = GetUserClub()?.name ?? "Club",
                votePoints = userScore,
                summary = $"{Save.currentSeasonStats.goals}G {Save.currentSeasonStats.assists}A • Avg {Save.currentSeasonStats.AverageRating:0.00}",
                isUser = true
            });
            Save.lastBallonDorRanking.Add(new BallonDorNominee
            {
                playerName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}",
                clubName = c1Name,
                votePoints = npc1Score,
                summary = "World Superstar • Div 1 Standout",
                isUser = false
            });
            Save.lastBallonDorRanking.Add(new BallonDorNominee
            {
                playerName = $"{NpcFirstNames[_rng.Next(NpcFirstNames.Length)]} {NpcLastNames[_rng.Next(NpcLastNames.Length)]}",
                clubName = c2Name,
                votePoints = npc2Score,
                summary = "Continental Star • Elite Playmaker",
                isUser = false
            });

            Save.lastBallonDorRanking.Sort((a, b) => b.votePoints.CompareTo(a.votePoints));

            if (Save.lastBallonDorRanking[0].isUser)
            {
                Save.careerTrophies++;
                Save.fans += 45000;
                Save.money += Mathf.RoundToInt(250000 * Mod.salaryMultiplier);
                AddAward(AwardCategory.WorldHonor, "BALLON D'OR WINNER!",
                    $"Voted #1 World Footballer of the Year ({userScore} votes)!", "trophy_ballondor");
                return $"BALLON D'OR WINNER! (#1 with {userScore} pts)";
            }
            if (Save.lastBallonDorRanking[1].isUser || Save.lastBallonDorRanking[2].isUser)
            {
                int pos = Save.lastBallonDorRanking[1].isUser ? 2 : 3;
                AddAward(AwardCategory.WorldHonor, $"Ballon d'Or Podium (#{pos})",
                    $"Finished #{pos} in World Footballer of the Year voting ({userScore} pts)!", "trophy_ballondor");
                return $"Ballon d'Or Top-3 Finalist (#{pos})";
            }
            return "";
        }

        private void AddAward(AwardCategory cat, string title, string detail, string iconKey)
        {
            Save.awards.Add(new AwardRecord
            {
                seasonNumber = Save.seasonNumber,
                week = Save.currentWeek,
                category = cat,
                title = title,
                detail = detail,
                iconKey = iconKey
            });
        }

    }
}