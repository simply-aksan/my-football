using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {        // --- 30-CLUB 18-PLAYER SQUAD ROSTERS & LIVE STAT ENGINE ---
        private static readonly PlayerPosition[] StarterTemplate =
        {
            PlayerPosition.GK, PlayerPosition.LB, PlayerPosition.CB, PlayerPosition.CB, PlayerPosition.RB,
            PlayerPosition.CDM, PlayerPosition.CM, PlayerPosition.CAM,
            PlayerPosition.LW, PlayerPosition.ST, PlayerPosition.RW
        };

        private static readonly PlayerPosition[] SubTemplate =
        {
            PlayerPosition.GK, PlayerPosition.CB, PlayerPosition.LB, PlayerPosition.CM,
            PlayerPosition.CAM, PlayerPosition.RW, PlayerPosition.ST
        };

        private static readonly int[] StarterNumbers = { 1, 3, 4, 5, 2, 6, 8, 10, 11, 9, 7 };
        private static readonly int[] SubNumbers = { 13, 15, 19, 14, 21, 17, 20 };

        public void EnsureClubSquadsPopulated(bool forceReset)
        {
            if (Save == null) return;
            if (Save.clubSquads == null) Save.clubSquads = new List<ClubSquadData>();
            if (!forceReset && Save.clubSquads.Count >= World.clubs.Count) return;

            Save.clubSquads.Clear();
            for (int c = 0; c < World.clubs.Count; c++)
            {
                ClubConfig club = World.clubs[c];
                int clubRating = Save.GetClubRating(club.id);
                bool isIndoClub = club.divisionTier == 3;
                ClubSquadData sq = new ClubSquadData { clubId = club.id };

                for (int i = 0; i < StarterTemplate.Length; i++)
                {
                    sq.players.Add(GenerateNpcSquadMember(club.id, i, StarterTemplate[i], clubRating, true, isIndoClub, StarterNumbers[i]));
                }
                for (int i = 0; i < SubTemplate.Length; i++)
                {
                    sq.players.Add(GenerateNpcSquadMember(club.id, 11 + i, SubTemplate[i], clubRating - 4, false, isIndoClub, SubNumbers[i]));
                }
                Save.clubSquads.Add(sq);
            }
        }

        private SquadMember GenerateNpcSquadMember(string clubId, int idx, PlayerPosition pos, int baseClubRating, bool starter, bool isIndoClub, int shirt)
        {
            bool useIndoName = isIndoClub && (idx % 5 != 0); // Liga 1 clubs have ~14 local + 4 foreign marquee stars!
            string first = useIndoName ? IndoFirstNames[_rng.Next(IndoFirstNames.Length)] : NpcFirstNames[_rng.Next(NpcFirstNames.Length)];
            string last = useIndoName ? IndoLastNames[_rng.Next(IndoLastNames.Length)] : NpcLastNames[_rng.Next(NpcLastNames.Length)];
            string nat = useIndoName ? "Indonesia" : (World.nationalities.Count > 0 ? World.nationalities[_rng.Next(World.nationalities.Count)] : "Spain");

            int ovrJitter = starter ? _rng.Next(-2, 4) : _rng.Next(-5, 1);
            int age = starter ? _rng.Next(20, 32) : _rng.Next(18, 33);

            return new SquadMember
            {
                id = $"{clubId}_p{idx}",
                name = $"{first} {last}",
                nationality = nat,
                age = age,
                position = pos,
                baseOverall = Mathf.Clamp(baseClubRating + ovrJitter, 54, 94),
                formDelta = 0,
                isStarter = starter,
                isUser = false,
                shirtNumber = shirt
            };
        }

        public void SyncUserInClubSquad(float lastMatchRating = -1f)
        {
            if (Save == null) return;
            EnsureClubSquadsPopulated(false);

            // Remove user from any other club first and restore that club's 11-starter balance
            for (int c = 0; c < Save.clubSquads.Count; c++)
            {
                List<SquadMember> pl = Save.clubSquads[c].players;
                bool removedFromHere = false;
                for (int i = pl.Count - 1; i >= 0; i--)
                {
                    if (pl[i].isUser && (Save.manager.isActive || Save.clubSquads[c].clubId != Save.contract.clubId))
                    {
                        pl.RemoveAt(i);
                        removedFromHere = true;
                    }
                }
                if (removedFromHere) EnsureExactElevenStarters(Save.clubSquads[c], preferKeepUser: false);
            }

            if (Save.manager.isActive) return;

            ClubSquadData mySquad = FindClubSquadData(Save.contract.clubId);
            if (mySquad == null) return;

            SquadMember userMember = null;
            for (int i = 0; i < mySquad.players.Count; i++)
            {
                if (mySquad.players[i].isUser) { userMember = mySquad.players[i]; break; }
            }

            if (userMember == null)
            {
                userMember = new SquadMember
                {
                    id = "user_player",
                    isUser = true,
                    shirtNumber = Save.position == PlayerPosition.ST ? 99 : (Save.position == PlayerPosition.GK ? 30 : 27)
                };
                mySquad.players.Add(userMember);
            }

            bool starter = IsUserStarter();
            userMember.name = Save.playerName;
            userMember.nationality = Save.nationality;
            userMember.age = Save.age;
            userMember.position = Save.position;
            userMember.baseOverall = Save.GetOverall();
            userMember.isStarter = starter;
            userMember.seasonApps = Save.currentSeasonStats.appearances;
            userMember.seasonGoals = Save.currentSeasonStats.goals;
            userMember.seasonAssists = Save.currentSeasonStats.assists;
            userMember.seasonCleanSheets = Save.currentSeasonStats.cleanSheets;
            userMember.ratingSum = Save.currentSeasonStats.ratingSum;

            // Only update formDelta on actual match completion (preserve incremental match form on leaderboard reads!)
            if (lastMatchRating > 0f)
            {
                if (lastMatchRating >= 8.0f) userMember.formDelta = Mathf.Clamp(userMember.formDelta + 1, -2, 4);
                else if (lastMatchRating < 6.4f) userMember.formDelta = Mathf.Clamp(userMember.formDelta - 1, -2, 4);
            }

            // Ensure Starting XI stays cleanly balanced: swap direct position rival to bench when user starts!
            SquadMember rival = GetUserPositionRival();
            if (rival != null)
            {
                rival.isStarter = !starter;
            }
            EnsureExactElevenStarters(mySquad, preferKeepUser: starter);
        }

        private void EnsureExactElevenStarters(ClubSquadData sq, bool preferKeepUser, string protectedStarterId = null)
        {
            if (sq == null || sq.players == null || sq.players.Count == 0) return;

            int targetStarters = Mathf.Min(11, sq.players.Count);
            int currentStarters = 0;
            for (int i = 0; i < sq.players.Count; i++)
                if (sq.players[i].isStarter) currentStarters++;

            // Promote highest-OVR bench players (preferring missing GK or same-position depth) until exact 11 starters
            while (currentStarters < targetStarters)
            {
                bool hasGkStarter = false;
                for (int i = 0; i < sq.players.Count; i++)
                    if (sq.players[i].isStarter && sq.players[i].position == PlayerPosition.GK) { hasGkStarter = true; break; }

                SquadMember best = null;
                for (int i = 0; i < sq.players.Count; i++)
                {
                    SquadMember m = sq.players[i];
                    if (m.isStarter) continue;
                    if (!preferKeepUser && m.isUser) continue;
                    if (!hasGkStarter && m.position == PlayerPosition.GK)
                    {
                        if (best == null || best.position != PlayerPosition.GK || m.baseOverall > best.baseOverall) best = m;
                    }
                    else if (best == null || (hasGkStarter || best.position != PlayerPosition.GK) && m.baseOverall > best.baseOverall)
                    {
                        best = m;
                    }
                }
                if (best == null) break;
                best.isStarter = true;
                currentStarters++;
            }

            // Demote lowest-OVR surplus starters (preferring same-position duplicates) until exact 11 starters
            while (currentStarters > targetStarters)
            {
                SquadMember worst = null;
                for (int i = 0; i < sq.players.Count; i++)
                {
                    SquadMember m = sq.players[i];
                    if (!m.isStarter) continue;
                    if (preferKeepUser && m.isUser) continue;
                    if (!string.IsNullOrEmpty(protectedStarterId) && m.id == protectedStarterId) continue;
                    if (worst == null || m.baseOverall < worst.baseOverall) worst = m;
                }
                if (worst == null) break;
                worst.isStarter = false;
                currentStarters--;
            }
        }

        public SquadMember GetUserPositionRival()
        {
            if (Save == null || Save.manager.isActive) return null;
            ClubSquadData sq = FindClubSquadData(Save.contract.clubId);
            if (sq == null) return null;

            SquadMember bestSamePos = null;
            for (int i = 0; i < sq.players.Count; i++)
            {
                SquadMember m = sq.players[i];
                if (m.isUser) continue;
                if (m.position == Save.position)
                {
                    if (bestSamePos == null || m.baseOverall > bestSamePos.baseOverall) bestSamePos = m;
                }
            }
            return bestSamePos;
        }

        private ClubSquadData FindClubSquadData(string clubId)
        {
            if (Save == null || Save.clubSquads == null) return null;
            for (int i = 0; i < Save.clubSquads.Count; i++)
                if (Save.clubSquads[i].clubId == clubId) return Save.clubSquads[i];
            return null;
        }

        public List<SquadMember> GetClubSquad(string clubId)
        {
            EnsureClubSquadsPopulated(false);
            ClubSquadData sq = FindClubSquadData(clubId);
            if (sq == null) return new List<SquadMember>();

            List<SquadMember> sorted = new List<SquadMember>(sq.players);
            sorted.Sort((a, b) =>
            {
                if (a.isStarter != b.isStarter) return b.isStarter.CompareTo(a.isStarter);
                int pa = PositionSortOrder(a.position);
                int pb = PositionSortOrder(b.position);
                if (pa != pb) return pa.CompareTo(pb);
                return b.DynamicOverall.CompareTo(a.DynamicOverall);
            });
            return sorted;
        }

        private static int PositionSortOrder(PlayerPosition p)
        {
            switch (p)
            {
                case PlayerPosition.GK: return 0;
                case PlayerPosition.LB: return 1;
                case PlayerPosition.CB: return 2;
                case PlayerPosition.RB: return 3;
                case PlayerPosition.CDM: return 4;
                case PlayerPosition.CM: return 5;
                case PlayerPosition.CAM: return 6;
                case PlayerPosition.LW: return 7;
                case PlayerPosition.RW: return 8;
                case PlayerPosition.ST: return 9;
                default: return 10;
            }
        }

        private void AddSignedPlayerToClubSquad(string clubId, ManagerTransferTarget target)
        {
            EnsureClubSquadsPopulated(false);
            ClubSquadData sq = FindClubSquadData(clubId);
            if (sq == null || target == null) return;

            // Replace lowest-rated non-starter or same-position player
            int replaceIdx = -1;
            int lowestOvr = 999;
            for (int i = 0; i < sq.players.Count; i++)
            {
                if (!sq.players[i].isUser && sq.players[i].baseOverall < lowestOvr)
                {
                    lowestOvr = sq.players[i].baseOverall;
                    replaceIdx = i;
                }
            }
            if (replaceIdx >= 0) sq.players.RemoveAt(replaceIdx);

            string signedId = $"sig_{target.id}";
            // Demote lowest-OVR existing starter at same position (if any) so new signing seamlessly enters XI
            SquadMember samePosStarter = null;
            for (int i = 0; i < sq.players.Count; i++)
            {
                SquadMember m = sq.players[i];
                if (m.isStarter && !m.isUser && m.position == target.position)
                {
                    if (samePosStarter == null || m.baseOverall < samePosStarter.baseOverall) samePosStarter = m;
                }
            }
            if (samePosStarter != null) samePosStarter.isStarter = false;

            sq.players.Add(new SquadMember
            {
                id = signedId,
                name = target.playerName,
                nationality = World.nationalities.Count > 0 ? World.nationalities[_rng.Next(World.nationalities.Count)] : "Spain",
                age = target.age,
                position = target.position,
                baseOverall = target.rating,
                formDelta = 1,
                isStarter = true,
                isUser = false,
                shirtNumber = _rng.Next(12, 45)
            });

            EnsureExactElevenStarters(sq, preferKeepUser: false, protectedStarterId: signedId);
        }

        private void SimulateClubSquadStatsForMatch(string clubId, int goalsFor, int goalsAgainst, bool excludeUser, int userGoalsScored = 0, int userAssistsMade = 0)
        {
            EnsureClubSquadsPopulated(false);
            ClubSquadData sq = FindClubSquadData(clubId);
            if (sq == null || sq.players.Count == 0) return;

            List<SquadMember> played = new List<SquadMember>();
            List<SquadMember> attackers = new List<SquadMember>();
            List<SquadMember> creators = new List<SquadMember>();

            for (int i = 0; i < sq.players.Count; i++)
            {
                SquadMember m = sq.players[i];
                if (excludeUser && m.isUser) continue;
                if (m.isStarter || _rng.NextDouble() < 0.35)
                {
                    played.Add(m);
                    m.seasonApps++;
                    if (m.position == PlayerPosition.ST || m.position == PlayerPosition.LW || m.position == PlayerPosition.RW || m.position == PlayerPosition.CAM)
                        attackers.Add(m);
                    if (m.position == PlayerPosition.CAM || m.position == PlayerPosition.CM || m.position == PlayerPosition.LW || m.position == PlayerPosition.RW || m.position == PlayerPosition.LB || m.position == PlayerPosition.RB)
                        creators.Add(m);
                }
            }

            int npcGoals = excludeUser ? Mathf.Max(0, goalsFor - Mathf.Max(0, userGoalsScored)) : goalsFor;
            int assistsToSkip = excludeUser ? Mathf.Max(0, userAssistsMade) : 0;
            for (int g = 0; g < npcGoals; g++)
            {
                SquadMember scorer = attackers.Count > 0 && _rng.NextDouble() < 0.82
                    ? attackers[_rng.Next(attackers.Count)]
                    : (played.Count > 0 ? played[_rng.Next(played.Count)] : null);
                if (scorer != null && scorer.position != PlayerPosition.GK) scorer.seasonGoals++;

                if (assistsToSkip > 0)
                {
                    assistsToSkip--;
                }
                else if (creators.Count > 0 && _rng.NextDouble() < 0.72)
                {
                    SquadMember assister = creators[_rng.Next(creators.Count)];
                    if (assister != scorer) assister.seasonAssists++;
                }
            }

            float baseMatchRtg = goalsFor > goalsAgainst ? 7.15f : (goalsFor == goalsAgainst ? 6.70f : 6.25f);
            for (int i = 0; i < played.Count; i++)
            {
                SquadMember m = played[i];
                if (goalsAgainst == 0 && (m.position == PlayerPosition.GK || m.position == PlayerPosition.CB || m.position == PlayerPosition.LB || m.position == PlayerPosition.RB))
                {
                    m.seasonCleanSheets++;
                }
                float jitter = (float)(_rng.NextDouble() * 1.1 - 0.45);
                float rtg = Mathf.Clamp(baseMatchRtg + jitter + (goalsAgainst == 0 && m.position == PlayerPosition.GK ? 0.5f : 0f), 5.4f, 9.4f);
                m.ratingSum += rtg;
                if (rtg >= 7.7f) m.formDelta = Mathf.Clamp(m.formDelta + 1, -2, 3);
                else if (rtg < 6.1f) m.formDelta = Mathf.Clamp(m.formDelta - 1, -2, 3);
            }
        }

        private void AdvanceAllSquadsForNewSeason()
        {
            EnsureClubSquadsPopulated(false);
            for (int c = 0; c < Save.clubSquads.Count; c++)
            {
                ClubSquadData sq = Save.clubSquads[c];
                int clubRating = Save.GetClubRating(sq.clubId);
                bool isIndo = Save.GetClubTier(sq.clubId) == 3;
                for (int i = 0; i < sq.players.Count; i++)
                {
                    SquadMember m = sq.players[i];
                    m.seasonApps = 0;
                    m.seasonGoals = 0;
                    m.seasonAssists = 0;
                    m.seasonCleanSheets = 0;
                    m.ratingSum = 0f;
                    m.formDelta = 0;
                    if (!m.isUser)
                    {
                        m.age++;
                        if (m.age >= 36)
                        {
                            sq.players[i] = GenerateNpcSquadMember(sq.clubId, i, m.position, clubRating, m.isStarter, isIndo, m.shirtNumber);
                        }
                        else if (m.age <= 22) m.baseOverall = Mathf.Min(94, m.baseOverall + 1);
                        else if (m.age >= 33) m.baseOverall = Mathf.Max(54, m.baseOverall - 1);
                    }
                }
            }
        }

        // --- DEEP LEAGUE STATISTICS ACROSS ALL 3 DIVISIONS ---
        private List<LeaguePlayerStatRow> CollectDivisionPlayerRows(int tier)
        {
            EnsureClubSquadsPopulated(false);
            SyncUserInClubSquad();
            List<LeaguePlayerStatRow> rows = new List<LeaguePlayerStatRow>();

            for (int c = 0; c < Save.clubSquads.Count; c++)
            {
                ClubSquadData sq = Save.clubSquads[c];
                if (Save.GetClubTier(sq.clubId) != tier) continue;
                ClubConfig cfg = World.GetClub(sq.clubId);
                string shortName = cfg != null ? cfg.shortName : sq.clubId;

                for (int i = 0; i < sq.players.Count; i++)
                {
                    SquadMember m = sq.players[i];
                    rows.Add(new LeaguePlayerStatRow
                    {
                        playerName = m.name,
                        clubId = sq.clubId,
                        clubShort = shortName,
                        position = m.position,
                        overall = m.DynamicOverall,
                        apps = m.seasonApps,
                        goals = m.seasonGoals,
                        assists = m.seasonAssists,
                        cleanSheets = m.seasonCleanSheets,
                        averageRating = m.AverageRating,
                        isUser = m.isUser
                    });
                }
            }
            return rows;
        }

        public List<LeaguePlayerStatRow> GetLeagueTopScorers(int tier, int limit = 15)
        {
            List<LeaguePlayerStatRow> rows = CollectDivisionPlayerRows(tier);
            rows.Sort((a, b) =>
            {
                int cmp = b.goals.CompareTo(a.goals);
                if (cmp != 0) return cmp;
                cmp = b.assists.CompareTo(a.assists);
                if (cmp != 0) return cmp;
                return b.averageRating.CompareTo(a.averageRating);
            });
            if (rows.Count > limit) rows.RemoveRange(limit, rows.Count - limit);
            return rows;
        }

        public List<LeaguePlayerStatRow> GetLeagueTopAssists(int tier, int limit = 15)
        {
            List<LeaguePlayerStatRow> rows = CollectDivisionPlayerRows(tier);
            rows.Sort((a, b) =>
            {
                int cmp = b.assists.CompareTo(a.assists);
                if (cmp != 0) return cmp;
                cmp = b.goals.CompareTo(a.goals);
                if (cmp != 0) return cmp;
                return b.averageRating.CompareTo(a.averageRating);
            });
            if (rows.Count > limit) rows.RemoveRange(limit, rows.Count - limit);
            return rows;
        }

        public List<LeaguePlayerStatRow> GetLeagueCleanSheets(int tier, int limit = 15)
        {
            List<LeaguePlayerStatRow> all = CollectDivisionPlayerRows(tier);
            List<LeaguePlayerStatRow> gkAndDef = new List<LeaguePlayerStatRow>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].position == PlayerPosition.GK) gkAndDef.Add(all[i]);
            }
            gkAndDef.Sort((a, b) =>
            {
                int cmp = b.cleanSheets.CompareTo(a.cleanSheets);
                if (cmp != 0) return cmp;
                return b.averageRating.CompareTo(a.averageRating);
            });
            if (gkAndDef.Count > limit) gkAndDef.RemoveRange(limit, gkAndDef.Count - limit);
            return gkAndDef;
        }

        public List<LeaguePlayerStatRow> GetLeagueTopRatings(int tier, int limit = 15)
        {
            List<LeaguePlayerStatRow> all = CollectDivisionPlayerRows(tier);
            int minApps = Save.currentWeek >= 4 ? 2 : 1;
            List<LeaguePlayerStatRow> eligible = new List<LeaguePlayerStatRow>();
            for (int i = 0; i < all.Count; i++)
                if (all[i].apps >= minApps) eligible.Add(all[i]);
            if (eligible.Count == 0) eligible = all;

            eligible.Sort((a, b) =>
            {
                int cmp = b.averageRating.CompareTo(a.averageRating);
                if (cmp != 0) return cmp;
                return (b.goals + b.assists).CompareTo(a.goals + a.assists);
            });
            if (eligible.Count > limit) eligible.RemoveRange(limit, eligible.Count - limit);
            return eligible;
        }

        public LeagueTeamAnalytics GetLeagueTeamAnalytics(int tier)
        {
            List<ClubStanding> tbl = GetSortedStandings(tier);
            LeagueTeamAnalytics res = new LeagueTeamAnalytics();
            if (tbl.Count == 0) return res;

            ClubStanding bestAtk = tbl[0];
            ClubStanding bestDef = tbl[0];
            ClubStanding bestForm = tbl[0];
            int bestFormScore = -1;
            int totalMatches = 0;

            for (int i = 0; i < tbl.Count; i++)
            {
                ClubStanding s = tbl[i];
                res.totalGoals += s.goalsFor;
                res.totalCleanSheets += s.cleanSheets;
                totalMatches += s.played;

                if (s.goalsFor > bestAtk.goalsFor) bestAtk = s;
                if (s.goalsAgainst < bestDef.goalsAgainst) bestDef = s;

                int fScore = 0;
                if (s.recentForm != null)
                {
                    for (int f = 0; f < s.recentForm.Count; f++)
                        fScore += s.recentForm[f] == "W" ? 3 : (s.recentForm[f] == "D" ? 1 : 0);
                }
                if (fScore > bestFormScore)
                {
                    bestFormScore = fScore;
                    bestForm = s;
                }
            }

            res.bestAttackClub = bestAtk.clubName;
            res.bestAttackGoals = bestAtk.goalsFor;
            res.bestDefenseClub = bestDef.clubName;
            res.bestDefenseConceded = bestDef.goalsAgainst;
            res.topFormClub = bestForm.clubName;
            res.topFormString = (bestForm.recentForm != null && bestForm.recentForm.Count > 0) ? string.Join(" ", bestForm.recentForm) : "—";
            res.avgGoalsPerMatch = totalMatches > 0 ? (float)res.totalGoals / (totalMatches * 0.5f) : 0f;
            return res;
        }
    }
}