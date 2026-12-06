using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {
        // =====================================================================
        // COUNTRY-SCOPED DOMESTIC CUP (Weeks 12, 24, 33)
        // =====================================================================
        public string GetDomesticCupName()
        {
            LeagueConfig lg = GetUserLeague();
            if (lg == null) return World.nationalCupName;
            switch (lg.country)
            {
                case "England": return "Emirates FA Cup";
                case "Spain": return "Copa del Rey";
                case "Italy": return "Coppa Italia";
                case "Germany": return "DFB-Pokal";
                case "France": return "Coupe de France";
                case "Indonesia": return "Piala Indonesia";
                case "Asia": return "Asian Super Cup";
                case "Americas": return "US Open & Americas Cup";
                default: return "Domestic National Cup";
            }
        }

        private void SeedNationalCupQuarterFinal()
        {
            Save.nationalCup = new NationalCupState { active = true, userRoundReached = 1, userEliminated = false };
            ClubConfig opp = PickDomesticCupOpponent(Save.ActiveClubId);
            RegisterAddedFixture(new FixtureData
            {
                week = Mathf.Min(12, Save.maxLeagueWeeks - 6),
                leagueId = GetUserLeagueId(),
                divisionTier = 0,
                competition = CompetitionType.NationalCupQF,
                homeClubId = Save.ActiveClubId,
                awayClubId = opp.id
            });
        }

        private void ReseedDomesticCupForUserClub()
        {
            for (int i = Save.fixtures.Count - 1; i >= 0; i--)
            {
                if (Save.fixtures[i].competition == CompetitionType.NationalCupQF && !Save.fixtures[i].played)
                    Save.fixtures.RemoveAt(i);
            }
            RebuildStandingAndFixtureCaches();
            SeedNationalCupQuarterFinal();
        }

        private ClubConfig PickDomesticCupOpponent(string excludeId, bool preferTopTier = false)
        {
            ClubConfig myClub = World.TryGetClub(excludeId);
            LeagueConfig myLg = World.TryGetLeague(Save.GetClubLeagueId(excludeId, myClub != null ? myClub.leagueId : "lg_liga1"));
            string myCountry = myLg != null ? myLg.country : "";

            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == excludeId) continue;
                LeagueConfig cLg = World.TryGetLeague(Save.GetClubLeagueId(c.id, c.leagueId));
                if (cLg != null && cLg.country == myCountry)
                {
                    if (!preferTopTier || cLg.tier == 1) pool.Add(c);
                }
            }
            if (pool.Count == 0)
            {
                for (int i = 0; i < World.clubs.Count; i++)
                    if (World.clubs[i].id != excludeId) pool.Add(World.clubs[i]);
            }
            return pool.Count > 0 ? pool[_rng.Next(pool.Count)] : World.clubs[0];
        }

        private void ResolveNationalCupMatch(FixtureData f, MatchOutcome outcome = null)
        {
            string winner = DetermineKnockoutWinner(f);
            bool userWon = winner == Save.ActiveClubId;
            string cupName = GetDomesticCupName();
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
                    ClubConfig opp = PickDomesticCupOpponent(Save.ActiveClubId, preferTopTier: true);
                    RegisterAddedFixture(new FixtureData
                    {
                        week = Mathf.Min(24, Save.maxLeagueWeeks - 3),
                        leagueId = GetUserLeagueId(),
                        divisionTier = 0,
                        competition = CompetitionType.NationalCupSF,
                        homeClubId = opp.id,
                        awayClubId = Save.ActiveClubId
                    });
                    AddNews($"{cupName}: Into the Semis!", $"{GetUserClub()?.name} advanced to the Semi-Final!");
                }
                else
                {
                    Save.nationalCup.userEliminated = true;
                    Save.nationalCup.championClubId = PickDomesticCupOpponent(Save.ActiveClubId, true).id;
                    AddNews($"{cupName}: Knocked Out", $"{GetUserClub()?.name} exited in the Quarter-Finals.");
                }
            }
            else if (f.competition == CompetitionType.NationalCupSF)
            {
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 3;
                    ClubConfig opp = PickDomesticCupOpponent(Save.ActiveClubId, preferTopTier: true);
                    RegisterAddedFixture(new FixtureData
                    {
                        week = Mathf.Min(33, Save.maxLeagueWeeks - 1),
                        leagueId = GetUserLeagueId(),
                        divisionTier = 0,
                        competition = CompetitionType.NationalCupFinal,
                        homeClubId = Save.ActiveClubId,
                        awayClubId = opp.id
                    });
                    AddNews($"{cupName}: FINALISTS!", $"{GetUserClub()?.name} reached the {cupName} Final against {opp.name}!");
                }
                else
                {
                    Save.nationalCup.userEliminated = true;
                    Save.nationalCup.championClubId = PickDomesticCupOpponent(Save.ActiveClubId, true).id;
                    AddNews($"{cupName}: Semi-Final Exit", $"{GetUserClub()?.name} fell in the Semi-Finals.");
                }
            }
            else if (f.competition == CompetitionType.NationalCupFinal)
            {
                Save.nationalCup.championClubId = winner;
                Save.nationalCup.runnerUpClubId = winner == f.homeClubId ? f.awayClubId : f.homeClubId;
                if (userWon)
                {
                    Save.nationalCup.userRoundReached = 4;
                    int prize = Mathf.RoundToInt(95000 * Mod.salaryMultiplier);
                    if (Save.manager.isActive)
                    {
                        Save.manager.clubBudget += 750000;
                        Save.manager.managerTrophies++;
                    }
                    else
                    {
                        Save.money += prize;
                        Save.fans += 7500;
                        Save.careerTrophies++;
                    }
                    AddAward(AwardCategory.ClubTrophy, $"{cupName} Winner",
                        $"{GetUserClub()?.name} lifted the {cupName} trophy!", "trophy_facup");
                }
                else
                {
                    Save.nationalCup.userEliminated = true;
                }
            }
        }

        // =====================================================================
        // 3 CONTINENTAL CHAMPIONS CUPS (UCL, AFC ELITE, COPA AMERICAS) + FIFA CLUB WORLD CUP
        // =====================================================================
        private void SetupAllContinentalChampionsCups()
        {
            Save.continentalCups = new List<CupBracketState>();

            // 1. UEFA Champions League (8 qualifiers across EPL, LaLiga, Serie A, Bundesliga, Ligue 1, Euro Challengers)
            List<string> uefaSeeds = CollectTopClubsFromLeagues(
                new[] { "lg_epl", "lg_laliga", "lg_seriea", "lg_bundesliga", "lg_ligue1", "lg_euro_challengers" },
                new[] { 2, 2, 1, 1, 1, 1 });
            if (uefaSeeds.Count < 8) uefaSeeds = CollectTopDivisionFallback(1, 8);
            SeedContinentalBracket("cup_ucl", "UEFA Champions League", Confederation.UEFA, uefaSeeds);

            // 2. AFC Champions League Elite (Top 6 Asian Elite + Top 2 BRI Liga 1 Indonesia!)
            List<string> afcSeeds = CollectTopClubsFromLeagues(
                new[] { "lg_asia_elite", "lg_liga1" },
                new[] { 6, 2 });
            if (afcSeeds.Count >= 8)
                SeedContinentalBracket("cup_afc", "AFC Champions League Elite", Confederation.AFC, afcSeeds);

            // 3. Copa Americas Libertadores (Top 8 Americas Pro League)
            List<string> ameSeeds = CollectTopClubsFromLeagues(
                new[] { "lg_americas" },
                new[] { 8 });
            if (ameSeeds.Count >= 8)
                SeedContinentalBracket("cup_americas", "Copa Americas Libertadores", Confederation.Americas, ameSeeds);

            SyncActiveUserContinentalCupMirror();
        }

        private List<string> CollectTopClubsFromLeagues(string[] leagueIds, int[] counts)
        {
            List<string> res = new List<string>(8);
            for (int i = 0; i < leagueIds.Length; i++)
            {
                List<ClubStanding> tbl = GetSortedStandingsByLeague(leagueIds[i]);
                int take = Mathf.Min(counts[i], tbl.Count);
                for (int k = 0; k < take; k++)
                {
                    if (!res.Contains(tbl[k].clubId)) res.Add(tbl[k].clubId);
                }
            }
            return res;
        }

        private List<string> CollectTopDivisionFallback(int tier, int count)
        {
            List<string> res = new List<string>();
            List<ClubStanding> tbl = GetSortedStandings(tier);
            for (int i = 0; i < tbl.Count && res.Count < count; i++) res.Add(tbl[i].clubId);
            return res;
        }

        private void SeedContinentalBracket(string compId, string compName, Confederation conf, List<string> seeds)
        {
            if (seeds.Count < 4) return;
            while (seeds.Count < 8) seeds.Add(seeds[seeds.Count % 4]);

            CupBracketState b = new CupBracketState
            {
                active = true,
                competitionId = compId,
                competitionName = compName,
                confederation = conf
            };

            int[,] pairings = { { 0, 7 }, { 3, 4 }, { 1, 6 }, { 2, 5 } };
            for (int q = 0; q < 4; q++)
            {
                string h = seeds[pairings[q, 0]];
                string a = seeds[pairings[q, 1]];
                b.qfHomeIds.Add(h);
                b.qfAwayIds.Add(a);
                b.qfHomeGoals.Add(0);
                b.qfAwayGoals.Add(0);
                b.qfWinnerIds.Add("");

                RegisterAddedFixture(new FixtureData
                {
                    week = 39,
                    confederation = conf,
                    competition = CompetitionType.ContinentalQF,
                    homeClubId = h,
                    awayClubId = a
                });
            }
            Save.continentalCups.Add(b);
        }

        private void AdvanceAllContinentalQuarterFinalsToSemis()
        {
            for (int c = 0; c < Save.continentalCups.Count; c++)
            {
                CupBracketState b = Save.continentalCups[c];
                if (!b.active) continue;

                for (int q = 0; q < 4 && q < b.qfHomeIds.Count; q++)
                {
                    FixtureData fx = FindCupFixture(39, CompetitionType.ContinentalQF, b.qfHomeIds[q], b.qfAwayIds[q]);
                    if (fx != null)
                    {
                        b.qfHomeGoals[q] = fx.homeGoals;
                        b.qfAwayGoals[q] = fx.awayGoals;
                        b.qfWinnerIds[q] = DetermineKnockoutWinner(fx);
                    }
                    else
                    {
                        b.qfWinnerIds[q] = b.qfHomeIds[q];
                    }
                }
                b.qfPlayed = true;

                b.semi1HomeId = b.qfWinnerIds[0];
                b.semi1AwayId = b.qfWinnerIds[1];
                b.semi2HomeId = b.qfWinnerIds[2];
                b.semi2AwayId = b.qfWinnerIds[3];

                RegisterAddedFixture(new FixtureData { week = 40, confederation = b.confederation, competition = CompetitionType.ContinentalSemi, homeClubId = b.semi1HomeId, awayClubId = b.semi1AwayId });
                RegisterAddedFixture(new FixtureData { week = 40, confederation = b.confederation, competition = CompetitionType.ContinentalSemi, homeClubId = b.semi2HomeId, awayClubId = b.semi2AwayId });
            }
            SyncActiveUserContinentalCupMirror();
        }

        private void AdvanceAllContinentalSemisToFinals()
        {
            for (int c = 0; c < Save.continentalCups.Count; c++)
            {
                CupBracketState b = Save.continentalCups[c];
                if (!b.active) continue;

                FixtureData s1 = FindCupFixture(40, CompetitionType.ContinentalSemi, b.semi1HomeId, b.semi1AwayId);
                FixtureData s2 = FindCupFixture(40, CompetitionType.ContinentalSemi, b.semi2HomeId, b.semi2AwayId);

                if (s1 != null)
                {
                    b.semi1Played = true;
                    b.semi1HomeGoals = s1.homeGoals;
                    b.semi1AwayGoals = s1.awayGoals;
                    b.semi1WinnerId = DetermineKnockoutWinner(s1);
                }
                if (s2 != null)
                {
                    b.semi2Played = true;
                    b.semi2HomeGoals = s2.homeGoals;
                    b.semi2AwayGoals = s2.awayGoals;
                    b.semi2WinnerId = DetermineKnockoutWinner(s2);
                }

                b.finalHomeId = b.semi1WinnerId;
                b.finalAwayId = b.semi2WinnerId;
                RegisterAddedFixture(new FixtureData
                {
                    week = 41,
                    confederation = b.confederation,
                    competition = CompetitionType.ContinentalFinal,
                    homeClubId = b.finalHomeId,
                    awayClubId = b.finalAwayId
                });
            }
            SyncActiveUserContinentalCupMirror();
        }

        private void CompleteAllContinentalFinalsAndSeedClubWorldCup()
        {
            string uefaChamp = "", uefaRunnerUp = "", afcChamp = "", ameChamp = "";

            for (int c = 0; c < Save.continentalCups.Count; c++)
            {
                CupBracketState b = Save.continentalCups[c];
                if (!b.active) continue;
                FixtureData fin = FindCupFixture(41, CompetitionType.ContinentalFinal, b.finalHomeId, b.finalAwayId);
                if (fin != null)
                {
                    b.finalPlayed = true;
                    b.finalHomeGoals = fin.homeGoals;
                    b.finalAwayGoals = fin.awayGoals;
                    b.championClubId = DetermineKnockoutWinner(fin);
                }
                string runnerUp = b.championClubId == b.finalHomeId ? b.finalAwayId : b.finalHomeId;
                if (b.confederation == Confederation.UEFA) { uefaChamp = b.championClubId; uefaRunnerUp = runnerUp; }
                else if (b.confederation == Confederation.AFC) afcChamp = b.championClubId;
                else if (b.confederation == Confederation.Americas) ameChamp = b.championClubId;
            }
            SyncActiveUserContinentalCupMirror();

            // Seed FIFA Club World Cup (Week 42 Semis -> Week 43 Final)
            if (string.IsNullOrEmpty(uefaChamp)) uefaChamp = "c_real_madrid";
            if (string.IsNullOrEmpty(afcChamp)) afcChamp = "c_al_hilal";
            if (string.IsNullOrEmpty(ameChamp)) ameChamp = "c_flamengo";
            if (string.IsNullOrEmpty(uefaRunnerUp)) uefaRunnerUp = "c_man_city";

            Save.clubWorldCup = new CupBracketState
            {
                active = true,
                competitionId = "cup_cwc",
                competitionName = "FIFA Club World Cup",
                confederation = Confederation.UEFA,
                semi1HomeId = uefaChamp,
                semi1AwayId = afcChamp,
                semi2HomeId = ameChamp,
                semi2AwayId = uefaRunnerUp
            };

            RegisterAddedFixture(new FixtureData { week = 42, competition = CompetitionType.ClubWorldCupSemi, homeClubId = uefaChamp, awayClubId = afcChamp });
            RegisterAddedFixture(new FixtureData { week = 42, competition = CompetitionType.ClubWorldCupSemi, homeClubId = ameChamp, awayClubId = uefaRunnerUp });
        }

        private void AdvanceClubWorldCupSemisToFinal()
        {
            CupBracketState cwc = Save.clubWorldCup;
            if (cwc == null || !cwc.active) return;

            FixtureData s1 = FindCupFixture(42, CompetitionType.ClubWorldCupSemi, cwc.semi1HomeId, cwc.semi1AwayId);
            FixtureData s2 = FindCupFixture(42, CompetitionType.ClubWorldCupSemi, cwc.semi2HomeId, cwc.semi2AwayId);
            if (s1 != null)
            {
                cwc.semi1Played = true;
                cwc.semi1HomeGoals = s1.homeGoals;
                cwc.semi1AwayGoals = s1.awayGoals;
                cwc.semi1WinnerId = DetermineKnockoutWinner(s1);
            }
            if (s2 != null)
            {
                cwc.semi2Played = true;
                cwc.semi2HomeGoals = s2.homeGoals;
                cwc.semi2AwayGoals = s2.awayGoals;
                cwc.semi2WinnerId = DetermineKnockoutWinner(s2);
            }
            cwc.finalHomeId = cwc.semi1WinnerId;
            cwc.finalAwayId = cwc.semi2WinnerId;
            RegisterAddedFixture(new FixtureData { week = 43, competition = CompetitionType.ClubWorldCupFinal, homeClubId = cwc.finalHomeId, awayClubId = cwc.finalAwayId });
        }

        private void CompleteClubWorldCupFinal()
        {
            CupBracketState cwc = Save.clubWorldCup;
            if (cwc == null || !cwc.active) return;
            FixtureData fin = FindCupFixture(43, CompetitionType.ClubWorldCupFinal, cwc.finalHomeId, cwc.finalAwayId);
            if (fin != null)
            {
                cwc.finalPlayed = true;
                cwc.finalHomeGoals = fin.homeGoals;
                cwc.finalAwayGoals = fin.awayGoals;
                cwc.championClubId = DetermineKnockoutWinner(fin);
            }
        }

        private void SyncActiveUserContinentalCupMirror()
        {
            LeagueConfig uLg = GetUserLeague();
            Confederation userConf = uLg != null ? uLg.confederation : Confederation.UEFA;
            for (int i = 0; i < Save.continentalCups.Count; i++)
            {
                if (Save.continentalCups[i].confederation == userConf)
                {
                    Save.continentalCup = Save.continentalCups[i];
                    return;
                }
            }
            if (Save.continentalCups.Count > 0) Save.continentalCup = Save.continentalCups[0];
        }

        public CupBracketState GetContinentalBracket(Confederation conf)
        {
            if (Save != null && Save.continentalCups != null)
            {
                for (int i = 0; i < Save.continentalCups.Count; i++)
                    if (Save.continentalCups[i].confederation == conf) return Save.continentalCups[i];
            }
            return Save != null ? Save.continentalCup : null;
        }

        private FixtureData FindCupFixture(int week, CompetitionType comp, string homeId, string awayId)
        {
            if (_fixturesByWeek != null && _fixturesByWeek.TryGetValue(week, out List<FixtureData> list))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    FixtureData f = list[i];
                    if (f.competition == comp && f.homeClubId == homeId && f.awayClubId == awayId) return f;
                }
            }
            for (int i = 0; i < Save.fixtures.Count; i++)
            {
                FixtureData f = Save.fixtures[i];
                if (f.week == week && f.competition == comp && f.homeClubId == homeId && f.awayClubId == awayId) return f;
            }
            return null;
        }

        private string DetermineKnockoutWinner(FixtureData f)
        {
            if (f.homeGoals > f.awayGoals) return f.homeClubId;
            if (f.awayGoals > f.homeGoals) return f.awayClubId;
            int hr = Save.GetClubRating(f.homeClubId);
            int ar = Save.GetClubRating(f.awayClubId);
            double homeProb = Mathf.Clamp(0.5f + (hr - ar) * 0.015f, 0.35f, 0.65f);
            return _rng.NextDouble() < homeProb ? f.homeClubId : f.awayClubId;
        }

        // =====================================================================
        // FIFA INTERNATIONAL CALL-UPS, LAMINE YAMAL ANOMALY, CAPTAINCY & TOURNAMENTS
        // =====================================================================
        public void CheckNationalTeamCallUp()
        {
            if (Save == null || Save.manager.isActive) return;
            NationConfig nat = World.GetNation(Save.nationality);
            int ovr = Save.GetOverall();
            LeagueConfig uLg = GetUserLeague();
            float lgCoeff = uLg != null ? uLg.leagueCoefficient : 1.0f;

            // 1. LAMINE YAMAL / PAU CUBARSI GENERATIONAL TEENAGE ANOMALY (Ages 16-19!)
            bool wonderkidBreakoutForm = Save.age <= 19 && Save.currentSeasonStats != null &&
                                         Save.currentSeasonStats.appearances >= 5 &&
                                         ((Save.currentSeasonStats.AverageRating >= 7.55f && lgCoeff >= 1.5f) ||
                                          Save.currentSeasonStats.AverageRating >= 7.75f ||
                                          (Save.currentSeasonStats.goals + Save.currentSeasonStats.assists) >= 8);
            bool wonderkidOvrThreshold = Save.age <= 19 && ovr >= nat.rating - 5;

            if (!Save.international.calledUp && (wonderkidBreakoutForm || wonderkidOvrThreshold))
            {
                Save.international.calledUp = true;
                Save.international.calledUpYouth = false;
                Save.international.isWonderkidSeniorFastTrack = true;
                Save.fans += 9500;
                AddNews($"GENERATIONAL WONDERKID CALL-UP: {Save.nationality}!",
                    $"At just {Save.age} years old, {Save.playerName} bypasses the U-20/U-23 youth ranks straight into {Save.nationality}'s Senior National Team!");
                AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "WONDERKID NT", "#F59E0B",
                    $"GENERATIONAL ANOMALY! {Save.age}-year-old {Save.playerName} skips the U-20s & receives an immediate SENIOR {Save.nationality} National Team call-up! Lamine Yamal trajectory! #International",
                    _rng.Next(14000, 58000), "evt_press_conference");
            }

            // 2. Normal Senior National Team Call-Up
            int normalSeniorReq = Mathf.Clamp(nat.rating - 6, 60, 84);
            if (!Save.international.calledUp && (ovr >= normalSeniorReq || Mod.alwaysStarter || Mod.forceWorldCupThisSeason))
            {
                Save.international.calledUp = true;
                Save.international.calledUpYouth = false;
                Save.fans += 4000;
                AddNews($"SENIOR NATIONAL TEAM CALL-UP: {Save.nationality}!",
                    $"The {Save.nationality} head coach called up {Save.playerName} (OVR {ovr}) to the Senior International Squad!");
            }

            // 3. Youth U-20 / U-23 National Team Call-Up (Ages 16-22 before Senior breakthrough)
            int youthReq = Mathf.Clamp(nat.rating - 26, 53, 62);
            if (Save.originStory == OriginStory.GreatExpectations && Save.age <= 19)
                youthReq = Mathf.Min(youthReq, ovr);
            if (!Save.international.calledUp && !Save.international.calledUpYouth && Save.age <= 22 && ovr >= youthReq)
            {
                Save.international.calledUpYouth = true;
                Save.fans += 1400;
                string ageGroup = Save.age <= 19 ? "U-20" : "U-23";
                AddNews($"{Save.nationality} {ageGroup} Youth Call-Up!",
                    $"{Save.playerName} earned a call-up to {Save.nationality} {ageGroup}! Impress to earn promotion to the Senior squad.");
            }

            // 4. Senior National Team Captaincy Armband
            if (Save.international.calledUp && !Save.international.isCaptain &&
                Save.international.caps >= 15 && (ovr >= nat.rating - 1 || Save.careerTrophies >= 4))
            {
                Save.international.isCaptain = true;
                Save.fans += 12000;
                AddAward(AwardCategory.WorldHonor, $"{Save.nationality} National Team Captain",
                    $"Appointed official Captain of {Save.nationality} after {Save.international.caps} international caps!", "trophy_euro_intl");
                AddNews($"CAPTAIN OF {Save.nationality.ToUpperInvariant()}!",
                    $"{Save.playerName} has been handed the permanent captain's armband for {Save.nationality}!");
            }
        }

        private void TrySeedMidSeasonQualifier(int week)
        {
            CheckNationalTeamCallUp();
            if (!Save.international.calledUp && !Save.international.calledUpYouth) return;
            if (!Mod.noInjuries && Save.injuryWeeksRemaining > 0) return;

            NationConfig myNat = World.GetNation(Save.nationality);
            string opp = PickNationOpponent(Save.nationality, myNat.confederation, sameConfedOnly: true);
            RegisterAddedFixture(new FixtureData
            {
                week = week,
                competition = CompetitionType.InternationalQualifier,
                homeClubId = "intl_user",
                awayClubId = "intl_opp",
                homeDisplayName = Save.international.calledUp ? Save.nationality : $"{Save.nationality} U-23",
                awayDisplayName = Save.international.calledUp ? opp : $"{opp} U-23"
            });
        }

        private MatchContext PrepareMidSeasonQualifierMatch(FixtureData qFix)
        {
            bool isSenior = Save.international.calledUp;
            NationConfig myNat = World.GetNation(Save.nationality);
            string oppRaw = qFix.awayDisplayName.Replace(" U-23", "");
            NationConfig oppNat = World.GetNation(oppRaw);

            int homeRtg = isSenior ? Mathf.Max(myNat.rating, Save.GetOverall() - 3) : Mathf.Clamp(myNat.rating - 9, 58, 78);
            int awayRtg = isSenior ? oppNat.rating : Mathf.Clamp(oppNat.rating - 9, 58, 78);

            return new MatchContext
            {
                fixture = qFix,
                homeNameOverride = qFix.homeDisplayName,
                awayNameOverride = qFix.awayDisplayName,
                homeShortOverride = myNat.code,
                awayShortOverride = oppNat.code,
                homeColorOverride = new Color(0.08f, 0.72f, 0.50f, 1f),
                awayColorOverride = new Color(0.90f, 0.28f, 0.28f, 1f),
                hasCustomColors = true,
                homeRating = homeRtg,
                awayRating = awayRtg,
                userIsHome = true,
                userIsStarter = true,
                userInjured = false,
                userOverall = Save.GetOverall(),
                competitionTitle = isSenior ? $"FIFA QUALIFIER • {Save.nationality.ToUpperInvariant()}" : "U-23 INTERNATIONAL SHOWCASE",
                isInternationalMatch = true,
                gearOddsBonus = GetShopKeyMomentBonus(),
                gearStaminaDiscount = GetShopStaminaDrainDiscount()
            };
        }

        private void ResolveMidSeasonQualifierOutcome(MatchOutcome outcome)
        {
            outcome.fixture.played = true;
            outcome.fixture.homeGoals = outcome.homeGoals;
            outcome.fixture.awayGoals = outcome.awayGoals;

            if (Save.international.calledUp)
            {
                Save.international.caps++;
                Save.international.goals += outcome.userGoals;
                Save.international.assists += outcome.userAssists;
                if (outcome.awayGoals == 0) Save.international.cleanSheets++;
                if (Save.international.caps >= 3) Save.provenInTopFootball = true;
            }
            else
            {
                Save.international.youthCaps++;
                Save.international.youthGoals += outcome.userGoals;
                Save.international.youthAssists += outcome.userAssists;
            }

            DistributeMatchXp(Mathf.Max(18f, outcome.xpEarned * GetTotalXpMultiplier()));
            Save.fans += 1800 + outcome.userGoals * 1200 + outcome.userAssists * 700;
            Save.money += Mathf.RoundToInt(12000 * Mod.salaryMultiplier);
            CheckNationalTeamCallUp();
            AddNews($"International Duty: {outcome.fixture.homeDisplayName} {outcome.homeGoals}-{outcome.awayGoals} {outcome.fixture.awayDisplayName}",
                $"{Save.playerName} recorded {outcome.userGoals}G {outcome.userAssists}A ({outcome.userRating:0.0} RTG) on international break!");
        }

        private void TryStartSummerInternationalOrFinalizeSeason()
        {
            CheckNationalTeamCallUp();
            NationConfig myNat = World.GetNation(Save.nationality);
            bool isWcSeason = (Save.seasonNumber % 4 == 0) || Mod.forceWorldCupThisSeason;
            bool isContSeason = !isWcSeason && (Save.seasonNumber % 4 == 2);

            if (!Save.manager.isActive)
            {
                if (isWcSeason && Save.international.calledUp)
                {
                    StartSummerTournament(InternationalTournamentType.WorldCup, "FIFA World Cup", false);
                    return;
                }
                if (isContSeason && Save.international.calledUp)
                {
                    GetConfederationTournament(myNat.confederation, out InternationalTournamentType cType, out string cTitle);
                    StartSummerTournament(cType, cTitle, false);
                    return;
                }
                if (!isWcSeason && !isContSeason)
                {
                    if (Save.international.calledUp && myNat.isAsean)
                    {
                        StartSummerTournament(InternationalTournamentType.AseanCup, "ASEAN Mitsubishi Electric Cup (Piala AFF)", false);
                        return;
                    }
                    if (!Save.international.calledUp && Save.international.calledUpYouth && Save.age <= 22)
                    {
                        StartSummerTournament(InternationalTournamentType.YouthU23Cup, "FIFA U-23 Youth Championship", true);
                        return;
                    }
                }
            }

            // Even if user wasn't in a summer tournament, simulate World Cup / EURO / Copa winner for authentic Ballon d'Or!
            SimulateBackgroundSummerChampionIfNeeded(isWcSeason, isContSeason, myNat.confederation);
            FinalizeSeason();
        }

        private static void GetConfederationTournament(Confederation conf, out InternationalTournamentType tType, out string title)
        {
            switch (conf)
            {
                case Confederation.UEFA: tType = InternationalTournamentType.Euro; title = "UEFA EURO Championship"; break;
                case Confederation.AFC: tType = InternationalTournamentType.AsianCup; title = "AFC Asian Cup"; break;
                case Confederation.Americas: tType = InternationalTournamentType.CopaAmerica; title = "CONMEBOL Copa America"; break;
                default: tType = InternationalTournamentType.Afcon; title = "CAF Africa Cup of Nations"; break;
            }
        }

        private void SimulateBackgroundSummerChampionIfNeeded(bool isWc, bool isCont, Confederation userConf)
        {
            if (isWc)
            {
                string[] wcGiants = { "Spain", "Argentina", "France", "England", "Brazil", "Germany", "Portugal" };
                Save.worldCup = new WorldCupState
                {
                    active = false,
                    tournamentType = InternationalTournamentType.WorldCup,
                    tournamentName = "FIFA World Cup",
                    intlStage = InternationalStage.Complete,
                    stage = 4,
                    championNation = wcGiants[_rng.Next(wcGiants.Length)]
                };
            }
            else if (isCont)
            {
                GetConfederationTournament(userConf, out InternationalTournamentType cType, out string cTitle);
                string champ = PickTopNationInConfed(userConf);
                Save.worldCup = new WorldCupState
                {
                    active = false,
                    tournamentType = cType,
                    tournamentName = cTitle,
                    intlStage = InternationalStage.Complete,
                    stage = 4,
                    championNation = champ
                };
            }
        }

        private void StartSummerTournament(InternationalTournamentType tType, string title, bool isYouth)
        {
            Save.currentWeek = 44;
            Save.international.worldCupGoalsThisTournament = 0;
            Save.international.worldCupAssistsThisTournament = 0;
            Save.international.worldCupCleanSheetsThisTournament = 0;
            Save.international.worldCupRatingSum = 0f;
            Save.international.worldCupAppsThisTournament = 0;
            Save.international.tournamentFinalMotm = false;
            Save.international.tournamentKnockoutContrib = 0;

            NationConfig myNat = World.GetNation(Save.nationality);
            List<string> groupRivals = PickDistinctTournamentGroupOpponents(tType, myNat, 3);

            WorldCupState wc = new WorldCupState
            {
                active = true,
                tournamentType = tType,
                tournamentName = title,
                isYouthU23 = isYouth,
                intlStage = InternationalStage.Group1,
                stage = 1,
                userNation = Save.nationality
            };

            wc.userGroupTable.Add(new InternationalGroupRow { nation = Save.nationality, rating = myNat.rating });
            for (int i = 0; i < groupRivals.Count; i++)
            {
                NationConfig rn = World.GetNation(groupRivals[i]);
                wc.userGroupTable.Add(new InternationalGroupRow { nation = rn.name, rating = rn.rating });
            }

            wc.currentOpponentNation = wc.userGroupTable[1].nation;
            wc.currentOpponentRating = isYouth ? Mathf.Clamp(wc.userGroupTable[1].rating - 8, 58, 79) : wc.userGroupTable[1].rating;
            wc.logLines.Add($"{title} Group A: {wc.userGroupTable[0].nation}, {wc.userGroupTable[1].nation}, {wc.userGroupTable[2].nation}, {wc.userGroupTable[3].nation}");
            Save.worldCup = wc;

            AddNews($"{title.ToUpperInvariant()} KICKOFF!",
                $"{Save.playerName} leads {(isYouth ? Save.nationality + " U-23" : Save.nationality)} into Group A vs {wc.userGroupTable[1].nation}, {wc.userGroupTable[2].nation}, and {wc.userGroupTable[3].nation}!");
        }

        private List<string> PickDistinctTournamentGroupOpponents(InternationalTournamentType tType, NationConfig myNat, int needed)
        {
            List<string> pool = new List<string>();
            for (int i = 0; i < World.nations.Count; i++)
            {
                NationConfig n = World.nations[i];
                if (n.name == myNat.name) continue;
                if (tType == InternationalTournamentType.AseanCup && !n.isAsean) continue;
                if ((tType == InternationalTournamentType.Euro || tType == InternationalTournamentType.AsianCup ||
                     tType == InternationalTournamentType.CopaAmerica || tType == InternationalTournamentType.Afcon) &&
                    n.confederation != myNat.confederation) continue;
                pool.Add(n.name);
            }
            if (pool.Count < needed)
            {
                for (int i = 0; i < World.nationalities.Count; i++)
                {
                    string nm = World.nationalities[i];
                    if (nm != myNat.name && !pool.Contains(nm)) pool.Add(nm);
                }
            }

            List<string> chosen = new List<string>(needed);
            while (chosen.Count < needed && pool.Count > 0)
            {
                int idx = _rng.Next(pool.Count);
                chosen.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return chosen;
        }

        private MatchContext PrepareSummerInternationalMatch()
        {
            WorldCupState wc = Save.worldCup;
            NationConfig myNat = World.GetNation(wc.userNation);
            NationConfig oppNat = World.GetNation(wc.currentOpponentNation);

            CompetitionType ct;
            string stageLabel;
            switch (wc.intlStage)
            {
                case InternationalStage.Group1: ct = CompetitionType.InternationalGroup; stageLabel = "GROUP STAGE • MD 1/3"; break;
                case InternationalStage.Group2: ct = CompetitionType.InternationalGroup; stageLabel = "GROUP STAGE • MD 2/3"; break;
                case InternationalStage.Group3: ct = CompetitionType.InternationalGroup; stageLabel = "GROUP STAGE • MD 3/3"; break;
                case InternationalStage.RoundOf16: ct = CompetitionType.InternationalR16; stageLabel = "ROUND OF 16"; break;
                case InternationalStage.QuarterFinal: ct = CompetitionType.WorldCupQF; stageLabel = "QUARTER-FINAL"; break;
                case InternationalStage.SemiFinal: ct = CompetitionType.WorldCupSF; stageLabel = "SEMI-FINAL"; break;
                default: ct = CompetitionType.WorldCupFinal; stageLabel = "GRAND FINAL"; break;
            }

            int userTeamRtg = wc.isYouthU23
                ? Mathf.Clamp(Mathf.RoundToInt(myNat.rating * 0.65f + Save.GetOverall() * 0.35f - 4f), 60, 82)
                : Mathf.Clamp(Mathf.RoundToInt(myNat.rating * 0.68f + Save.GetOverall() * 0.34f), 65, 92);

            string tagSuffix = wc.isYouthU23 ? " U-23" : "";
            FixtureData wcFix = new FixtureData
            {
                week = Save.currentWeek,
                divisionTier = 0,
                competition = ct,
                homeClubId = "wc_user",
                awayClubId = "wc_opp",
                homeDisplayName = wc.userNation + tagSuffix,
                awayDisplayName = wc.currentOpponentNation + tagSuffix
            };

            List<PlayStyleId> wcBase = new List<PlayStyleId>();
            List<PlayStyleId> wcPlus = new List<PlayStyleId>();
            if (Save.equippedPlayStyles != null)
            {
                for (int i = 0; i < Save.equippedPlayStyles.Count; i++)
                {
                    PlayStyleId ps = (PlayStyleId)Save.equippedPlayStyles[i];
                    PlayStyleRank rk = GetPlayStyleRank(ps);
                    if (rk == PlayStyleRank.Plus) wcPlus.Add(ps);
                    else if (rk == PlayStyleRank.Base) wcBase.Add(ps);
                }
            }

            return new MatchContext
            {
                fixture = wcFix,
                homeNameOverride = wc.userNation + tagSuffix,
                awayNameOverride = wc.currentOpponentNation + tagSuffix,
                homeShortOverride = myNat.code,
                awayShortOverride = oppNat.code,
                homeColorOverride = new Color(0.08f, 0.72f, 0.50f, 1f),
                awayColorOverride = new Color(0.92f, 0.28f, 0.28f, 1f),
                hasCustomColors = true,
                homeRating = userTeamRtg,
                awayRating = wc.currentOpponentRating,
                userIsHome = true,
                userIsStarter = true,
                userInjured = false,
                userOverall = Save.GetOverall(),
                competitionTitle = $"{wc.tournamentName.ToUpperInvariant()} • {stageLabel}",
                isWorldCupMatch = true,
                isInternationalMatch = true,
                gearOddsBonus = GetShopKeyMomentBonus() + (Save.international.isCaptain ? 0.04f : 0f),
                gearStaminaDiscount = GetShopStaminaDrainDiscount(),
                activeBasePlayStyles = wcBase,
                activePlusPlayStyles = wcPlus
            };
        }

        private void ResolveSummerInternationalOutcome(MatchOutcome outcome)
        {
            WorldCupState wc = Save.worldCup;
            if (wc.isYouthU23)
            {
                Save.international.youthCaps++;
                Save.international.youthGoals += outcome.userGoals;
                Save.international.youthAssists += outcome.userAssists;
            }
            else
            {
                Save.international.caps++;
                Save.international.goals += outcome.userGoals;
                Save.international.assists += outcome.userAssists;
                if (outcome.awayGoals == 0) Save.international.cleanSheets++;
                Save.provenInTopFootball = true;
            }

            Save.international.worldCupGoalsThisTournament += outcome.userGoals;
            Save.international.worldCupAssistsThisTournament += outcome.userAssists;
            if (outcome.awayGoals == 0) Save.international.worldCupCleanSheetsThisTournament++;
            Save.international.worldCupRatingSum += outcome.userRating;
            Save.international.worldCupAppsThisTournament++;
            DistributeMatchXp(Mathf.Max(20f, outcome.xpEarned * GetTotalXpMultiplier()));
            Save.fans += 3800 + outcome.userGoals * 2200 + outcome.userAssists * 1400;
            Save.money += Mathf.RoundToInt(32000 * Mod.salaryMultiplier);
            Save.stamina = Mod.unlimitedStamina ? 100f : Mathf.Clamp(Save.stamina + 28f, 35f, 100f);

            // GROUP STAGE RESOLUTION (3 Group Matches + Simulated Parallel Group Match!)
            if (wc.intlStage == InternationalStage.Group1 || wc.intlStage == InternationalStage.Group2 || wc.intlStage == InternationalStage.Group3)
            {
                int oppIdx = wc.intlStage == InternationalStage.Group1 ? 1 : (wc.intlStage == InternationalStage.Group2 ? 2 : 3);
                int otherA = wc.intlStage == InternationalStage.Group1 ? 2 : (wc.intlStage == InternationalStage.Group2 ? 1 : 1);
                int otherB = wc.intlStage == InternationalStage.Group1 ? 3 : (wc.intlStage == InternationalStage.Group2 ? 3 : 2);

                RecordGroupRowResult(wc.userGroupTable[0], wc.userGroupTable[oppIdx], outcome.homeGoals, outcome.awayGoals);
                int gA = SampleGoals(1.25 + (wc.userGroupTable[otherA].rating - wc.userGroupTable[otherB].rating) * 0.035);
                int gB = SampleGoals(1.15 - (wc.userGroupTable[otherA].rating - wc.userGroupTable[otherB].rating) * 0.035);
                RecordGroupRowResult(wc.userGroupTable[otherA], wc.userGroupTable[otherB], gA, gB);

                wc.logLines.Add($"Group MD{(int)wc.intlStage}: {wc.userNation} {outcome.homeGoals}-{outcome.awayGoals} {wc.currentOpponentNation} | {wc.userGroupTable[otherA].nation} {gA}-{gB} {wc.userGroupTable[otherB].nation}");

                if (wc.intlStage == InternationalStage.Group1)
                {
                    wc.intlStage = InternationalStage.Group2;
                    Save.currentWeek++;
                    wc.currentOpponentNation = wc.userGroupTable[2].nation;
                    wc.currentOpponentRating = wc.isYouthU23 ? Mathf.Clamp(wc.userGroupTable[2].rating - 8, 58, 79) : wc.userGroupTable[2].rating;
                    return;
                }
                if (wc.intlStage == InternationalStage.Group2)
                {
                    wc.intlStage = InternationalStage.Group3;
                    Save.currentWeek++;
                    wc.currentOpponentNation = wc.userGroupTable[3].nation;
                    wc.currentOpponentRating = wc.isYouthU23 ? Mathf.Clamp(wc.userGroupTable[3].rating - 8, 58, 79) : wc.userGroupTable[3].rating;
                    return;
                }

                // End of Group Match 3 -> Sort Group Standings! Top 2 Advance to Knockouts!
                List<InternationalGroupRow> sortedGrp = GetSortedInternationalGroup();
                int myGroupRank = 1;
                for (int i = 0; i < sortedGrp.Count; i++)
                {
                    if (sortedGrp[i].nation == wc.userNation) { myGroupRank = i + 1; break; }
                }

                if (myGroupRank > 2)
                {
                    wc.active = false;
                    wc.intlStage = InternationalStage.Complete;
                    wc.stage = 4;
                    wc.championNation = PickTournamentChampionFallback(wc.tournamentType, wc.userNation);
                    AddNews($"{wc.tournamentName}: Group Stage Exit (#{myGroupRank})",
                        $"{wc.userNation} finished #{myGroupRank} in Group A. {wc.championNation} went on to lift the trophy.");
                    FinalizeSeason();
                    return;
                }

                // Qualified for Knockout Stage!
                wc.intlStage = GetInitialKnockoutStage(wc.tournamentType);
                wc.stage = 1;
                Save.currentWeek++;
                string koOpp = PickNationOpponent(wc.userNation, World.GetNation(wc.userNation).confederation,
                    sameConfedOnly: wc.tournamentType != InternationalTournamentType.WorldCup && wc.tournamentType != InternationalTournamentType.YouthU23Cup,
                    aseanOnly: wc.tournamentType == InternationalTournamentType.AseanCup);
                wc.currentOpponentNation = koOpp;
                wc.currentOpponentRating = wc.isYouthU23 ? _rng.Next(68, 78) : Mathf.Clamp(World.GetNation(koOpp).rating, 72, 90);
                AddNews($"{wc.tournamentName}: QUALIFIED FOR KNOCKOUTS!",
                    $"{wc.userNation} finished #{myGroupRank} in Group A and face {koOpp} in the {wc.intlStage}!");
                return;
            }

            // KNOCKOUT STAGE RESOLUTION (R16 -> QF -> SF -> Final)
            Save.international.tournamentKnockoutContrib += outcome.userGoals + outcome.userAssists;
            bool userWon = outcome.homeGoals > outcome.awayGoals;
            if (outcome.homeGoals == outcome.awayGoals)
            {
                userWon = _rng.NextDouble() < (Mod.boostKeyMomentOdds ? 0.74 : 0.56);
                int wPen = _rng.Next(4, 6);
                outcome.penaltySummary = $"PENALTY SHOOTOUT: {(userWon ? wc.userNation : wc.currentOpponentNation)} win {wPen}-{wPen - 1}!";
            }

            string koLabel = wc.intlStage.ToString();
            string resLine = $"{koLabel}: {wc.userNation} {outcome.homeGoals}-{outcome.awayGoals} {wc.currentOpponentNation} ({(userWon ? "ADVANCE" : "OUT")})";
            wc.logLines.Add(resLine);
            wc.knockoutBracketLines.Add(resLine);

            if (!userWon)
            {
                bool lostFinal = wc.intlStage == InternationalStage.Final;
                wc.active = false;
                wc.intlStage = InternationalStage.Complete;
                wc.stage = 4;
                if (lostFinal)
                {
                    wc.championNation = wc.currentOpponentNation;
                    wc.runnerUpNation = wc.userNation;
                }
                else
                {
                    wc.championNation = PickTournamentChampionFallback(wc.tournamentType, wc.userNation);
                }
                AwardInternationalTournamentIndividualHonors(false);
                AddNews($"{wc.tournamentName} Campaign Ends", $"{wc.userNation} bowed out in the {koLabel}. {wc.championNation} won the tournament.");
                FinalizeSeason();
                return;
            }

            if (wc.intlStage != InternationalStage.Final)
            {
                wc.intlStage = GetNextKnockoutStage(wc.intlStage);
                wc.stage = wc.intlStage == InternationalStage.SemiFinal ? 2 : (wc.intlStage == InternationalStage.Final ? 3 : 1);
                Save.currentWeek++;
                string nextOpp = PickNationOpponent(wc.userNation, World.GetNation(wc.userNation).confederation,
                    sameConfedOnly: wc.tournamentType != InternationalTournamentType.WorldCup && wc.tournamentType != InternationalTournamentType.YouthU23Cup,
                    aseanOnly: wc.tournamentType == InternationalTournamentType.AseanCup,
                    preferElite: wc.intlStage >= InternationalStage.SemiFinal,
                    exclude2: wc.currentOpponentNation);
                wc.currentOpponentNation = nextOpp;
                wc.currentOpponentRating = wc.isYouthU23 ? _rng.Next(72, 82) : Mathf.Clamp(World.GetNation(nextOpp).rating + (wc.intlStage == InternationalStage.Final ? 1 : 0), 74, 92);
                AddNews($"{wc.tournamentName}: INTO THE {wc.intlStage.ToString().ToUpperInvariant()}!",
                    $"{wc.userNation} advance to face {nextOpp}!");
                return;
            }

            // TOURNAMENT CHAMPIONS!!
            wc.active = false;
            wc.intlStage = InternationalStage.Complete;
            wc.stage = 4;
            wc.championNation = wc.userNation;
            wc.runnerUpNation = wc.currentOpponentNation;
            if (outcome.userMotm) Save.international.tournamentFinalMotm = true;

            Save.careerTrophies++;
            string trophyArt = wc.tournamentType == InternationalTournamentType.WorldCup ? "trophy_worldcup" : "trophy_euro_intl";
            int cashPrize = wc.tournamentType == InternationalTournamentType.WorldCup ? 550000 : (wc.tournamentType == InternationalTournamentType.AseanCup ? 95000 : 280000);
            Save.money += Mathf.RoundToInt(cashPrize * Mod.salaryMultiplier);
            Save.fans += wc.tournamentType == InternationalTournamentType.WorldCup ? 65000 : 28000;

            if (wc.tournamentType == InternationalTournamentType.WorldCup) Save.international.worldCupTitles++;
            else if (wc.tournamentType == InternationalTournamentType.AseanCup) Save.international.aseanTitles++;
            else if (!wc.isYouthU23) Save.international.continentalTitles++;

            AddAward(AwardCategory.WorldHonor, $"{wc.tournamentName.ToUpperInvariant()} CHAMPION",
                $"Lifted the {wc.tournamentName} with {(wc.isYouthU23 ? wc.userNation + " U-23" : wc.userNation)}! ({Save.international.worldCupGoalsThisTournament}G {Save.international.worldCupAssistsThisTournament}A)",
                trophyArt);

            AwardInternationalTournamentIndividualHonors(true);
            FinalizeSeason();
        }

        private void AwardInternationalTournamentIndividualHonors(bool wonTitle)
        {
            WorldCupState wc = Save.worldCup;
            int apps = Save.international.worldCupAppsThisTournament;
            if (apps <= 0) return;

            float avg = Save.international.worldCupRatingSum / apps;
            int g = Save.international.worldCupGoalsThisTournament;
            int a = Save.international.worldCupAssistsThisTournament;
            int cs = Save.international.worldCupCleanSheetsThisTournament;

            if (Save.international.tournamentFinalMotm)
            {
                AddAward(AwardCategory.WorldHonor, $"{wc.tournamentName} Final MOTM",
                    $"Man of the Match in the {wc.tournamentName} Final!", "trophy_potm");
            }
            if ((wonTitle && avg >= 7.45f) || avg >= 7.85f)
            {
                Save.careerTrophies++;
                AddAward(AwardCategory.WorldHonor, $"{wc.tournamentName} Golden Ball",
                    $"Voted Best Player of the Tournament (Avg {avg:0.00}, {g}G {a}A)!", "trophy_ballondor");
            }
            if (g >= 4)
            {
                AddAward(AwardCategory.WorldHonor, $"{wc.tournamentName} Golden Boot",
                    $"Tournament Top Scorer with {g} goals!", "trophy_goldenboot");
            }
            if (a >= 3)
            {
                AddAward(AwardCategory.WorldHonor, $"{wc.tournamentName} Best Playmaker",
                    $"Tournament Assist Leader with {a} assists!", "trophy_playmaker");
            }
            if (Save.position == PlayerPosition.GK && cs >= 3)
            {
                AddAward(AwardCategory.WorldHonor, $"{wc.tournamentName} Golden Glove",
                    $"Best Goalkeeper of the Tournament ({cs} Clean Sheets)!", "trophy_yashin");
            }
            if (Save.age <= 21 && avg >= 7.35f && apps >= 4)
            {
                AddAward(AwardCategory.WorldHonor, $"{wc.tournamentName} Best Young Player",
                    $"Breakout U-21 sensation of the tournament (Age {Save.age}, Avg {avg:0.00})!", "trophy_kopa");
            }
        }

        private static void RecordGroupRowResult(InternationalGroupRow a, InternationalGroupRow b, int ga, int gb)
        {
            a.played++; b.played++;
            a.goalsFor += ga; a.goalsAgainst += gb;
            b.goalsFor += gb; b.goalsAgainst += ga;
            if (ga > gb) { a.won++; a.points += 3; b.lost++; }
            else if (gb > ga) { b.won++; b.points += 3; a.lost++; }
            else { a.drawn++; b.drawn++; a.points += 1; b.points += 1; }
        }

        public List<InternationalGroupRow> GetSortedInternationalGroup()
        {
            List<InternationalGroupRow> list = new List<InternationalGroupRow>();
            if (Save?.worldCup?.userGroupTable == null) return list;
            list.AddRange(Save.worldCup.userGroupTable);
            list.Sort((x, y) =>
            {
                int c = y.points.CompareTo(x.points);
                if (c != 0) return c;
                c = y.GoalDifference.CompareTo(x.GoalDifference);
                if (c != 0) return c;
                return y.goalsFor.CompareTo(x.goalsFor);
            });
            return list;
        }

        private static InternationalStage GetInitialKnockoutStage(InternationalTournamentType tType)
        {
            if (tType == InternationalTournamentType.WorldCup) return InternationalStage.RoundOf16;
            if (tType == InternationalTournamentType.Euro || tType == InternationalTournamentType.AsianCup) return InternationalStage.QuarterFinal;
            return InternationalStage.SemiFinal;
        }

        private static InternationalStage GetNextKnockoutStage(InternationalStage cur)
        {
            if (cur == InternationalStage.RoundOf16) return InternationalStage.QuarterFinal;
            if (cur == InternationalStage.QuarterFinal) return InternationalStage.SemiFinal;
            return InternationalStage.Final;
        }

        private string PickNationOpponent(string exclude1, Confederation conf, bool sameConfedOnly = false, bool aseanOnly = false, bool preferElite = false, string exclude2 = "")
        {
            List<NationConfig> pool = new List<NationConfig>();
            for (int i = 0; i < World.nations.Count; i++)
            {
                NationConfig n = World.nations[i];
                if (n.name == exclude1 || n.name == exclude2) continue;
                if (aseanOnly && !n.isAsean) continue;
                if (sameConfedOnly && n.confederation != conf) continue;
                if (preferElite && n.rating < 79 && !aseanOnly) continue;
                pool.Add(n);
            }
            if (pool.Count == 0)
            {
                for (int i = 0; i < World.nations.Count; i++)
                    if (World.nations[i].name != exclude1 && World.nations[i].name != exclude2) pool.Add(World.nations[i]);
            }
            return pool.Count > 0 ? pool[_rng.Next(pool.Count)].name : "Brazil";
        }

        private string PickTopNationInConfed(Confederation conf)
        {
            List<NationConfig> pool = new List<NationConfig>();
            for (int i = 0; i < World.nations.Count; i++)
                if (World.nations[i].confederation == conf) pool.Add(World.nations[i]);
            pool.Sort((a, b) => b.rating.CompareTo(a.rating));
            int topK = Mathf.Min(3, pool.Count);
            return topK > 0 ? pool[_rng.Next(topK)].name : "Spain";
        }

        private string PickTournamentChampionFallback(InternationalTournamentType tType, string exclude)
        {
            if (tType == InternationalTournamentType.AseanCup)
            {
                string[] asean = { "Thailand", "Vietnam", "Indonesia", "Malaysia" };
                for (int i = 0; i < asean.Length; i++) if (asean[i] != exclude) return asean[i];
            }
            if (tType == InternationalTournamentType.AsianCup) return exclude == "Japan" ? "South Korea" : "Japan";
            if (tType == InternationalTournamentType.CopaAmerica) return exclude == "Argentina" ? "Brazil" : "Argentina";
            if (tType == InternationalTournamentType.Afcon) return exclude == "Morocco" ? "Senegal" : "Morocco";
            string[] giants = { "Spain", "Argentina", "France", "England", "Brazil", "Germany" };
            string pick = giants[_rng.Next(giants.Length)];
            return pick == exclude ? "France" : pick;
        }

        // =====================================================================
        // MERITOCRATIC BALLON D'OR TOP-10 (0% RAW OVR!) & FULL AWARDS GALA
        // =====================================================================
        private void FinalizeSeason()
        {
            if (Save.seasonEndedWaitingSummary) return;

            SyncActiveUserContinentalCupMirror();
            string userLgId = GetUserLeagueId();
            LeagueConfig userLg = GetUserLeague();
            int userTier = GetUserDivisionTier();

            List<ClubStanding> userLgStandings = GetSortedStandingsByLeague(userLgId);
            if (userLgStandings.Count == 0) userLgStandings = GetSortedStandings(userTier);

            int userClubPos = 1;
            ClubStanding myStanding = null;
            for (int i = 0; i < userLgStandings.Count; i++)
            {
                if (userLgStandings[i].clubId == Save.ActiveClubId)
                {
                    userClubPos = i + 1;
                    myStanding = userLgStandings[i];
                    break;
                }
            }

            // Build lookup of every League Champion & Continental Champion for authentic NPC + User Meritocracy
            HashSet<string> leagueChampClubIds = new HashSet<string>();
            for (int l = 0; l < World.leagues.Count; l++)
            {
                List<ClubStanding> tbl = GetSortedStandingsByLeague(World.leagues[l].id);
                if (tbl.Count > 0) leagueChampClubIds.Add(tbl[0].clubId);
            }

            string uclChamp = GetContinentalBracket(Confederation.UEFA)?.championClubId ?? "";
            string afcChamp = GetContinentalBracket(Confederation.AFC)?.championClubId ?? "";
            string ameChamp = GetContinentalBracket(Confederation.Americas)?.championClubId ?? "";
            string cwcChamp = Save.clubWorldCup != null ? Save.clubWorldCup.championClubId : "";

            List<string> highlights = new List<string>();
            bool wonLeague = userClubPos == 1;
            bool wonNationalCup = Save.nationalCup != null && Save.nationalCup.championClubId == Save.ActiveClubId;
            bool wonContinental = !string.IsNullOrEmpty(Save.ActiveClubId) &&
                                  (Save.ActiveClubId == uclChamp || Save.ActiveClubId == afcChamp || Save.ActiveClubId == ameChamp);
            bool wonClubWorldCup = !string.IsNullOrEmpty(cwcChamp) && cwcChamp == Save.ActiveClubId;
            bool unbeaten = myStanding != null && myStanding.played >= 18 && myStanding.lost == 0;
            string lgTitleName = userLg != null ? userLg.name : $"Division {userTier}";
            string lgShort = userLg != null ? userLg.shortName : $"DIV {userTier}";

            // --- CLUB HONORS ---
            if (wonLeague)
            {
                int prize = Mathf.RoundToInt((userLg != null ? userLg.championPrize : 60000) * Mod.salaryMultiplier);
                if (Save.manager.isActive)
                {
                    Save.manager.managerTrophies++;
                    Save.manager.clubBudget += prize * 4;
                }
                else
                {
                    Save.careerTrophies++;
                    Save.money += prize;
                    Save.fans += Mathf.RoundToInt((userLg != null ? userLg.leagueCoefficient : 1f) * 6500f);
                }
                AddAward(AwardCategory.ClubTrophy, $"{lgTitleName} Champion", $"{GetUserClub()?.name} finished 1st with {myStanding?.points ?? 0} pts!", "trophy_continental");
                highlights.Add($"CHAMPION: {lgTitleName}");
            }

            if (unbeaten)
            {
                AddAward(AwardCategory.ClubTrophy, $"{lgShort} Invincibles Shield", $"{GetUserClub()?.name} completed an UNBEATEN league campaign!", "trophy_continental");
                highlights.Add("INVINCIBLES SEASON (0 Losses)!");
            }

            if (wonContinental)
            {
                string cTitle = WorldConfig.GetContinentalCupTitle(userLg != null ? userLg.confederation : Confederation.UEFA);
                int cupPrize = Mathf.RoundToInt(350000 * Mod.salaryMultiplier);
                if (Save.manager.isActive)
                {
                    Save.manager.managerTrophies++;
                    Save.manager.clubBudget += 2800000;
                }
                else
                {
                    Save.careerTrophies++;
                    Save.money += cupPrize;
                    Save.fans += 20000;
                }
                AddAward(AwardCategory.ClubTrophy, $"{cTitle} Winner", $"Continental Champions with {GetUserClub()?.name}!", "trophy_continental");
                highlights.Add($"{cTitle} WINNER!");
            }

            if (wonClubWorldCup)
            {
                int cwcPrize = Mathf.RoundToInt(420000 * Mod.salaryMultiplier);
                if (Save.manager.isActive) Save.manager.managerTrophies++;
                else { Save.careerTrophies++; Save.money += cwcPrize; Save.fans += 26000; }
                AddAward(AwardCategory.WorldHonor, "FIFA Club World Cup Champion", $"Crowned World Club Champions with {GetUserClub()?.name}!", "trophy_club_worldcup");
                highlights.Add("FIFA CLUB WORLD CUP CHAMPIONS!");
            }

            if (wonLeague && wonNationalCup && wonContinental)
            {
                if (Save.manager.isActive) Save.manager.managerTrophies++;
                else Save.careerTrophies++;
                AddAward(AwardCategory.ClubTrophy, "THE CONTINENTAL TREBLE", $"Historic Triple Crown: {lgShort} + {GetDomesticCupName()} + Continental Champions!", "trophy_ballondor");
                highlights.Add("HISTORIC CONTINENTAL TREBLE!");
            }
            else if (wonLeague && wonNationalCup)
            {
                AddAward(AwardCategory.ClubTrophy, "Domestic Double", $"Won both {lgTitleName} & {GetDomesticCupName()}!", "trophy_continental");
                highlights.Add("DOMESTIC DOUBLE!");
            }

            // --- INDIVIDUAL / MANAGER HONORS ---
            if (Save.manager.isActive)
            {
                if (wonLeague || userClubPos <= 2 || wonContinental)
                {
                    Save.manager.managerTrophies++;
                    AddAward(AwardCategory.ManagerAward, $"{lgShort} Manager of the Season",
                        $"Guided {GetUserClub()?.name} to #{userClubPos} ({Save.manager.seasonWins}W-{Save.manager.seasonDraws}D-{Save.manager.seasonLosses}L)", "manager_clipboard");
                    highlights.Add($"{lgShort} Manager of the Season");
                }
            }
            else
            {
                // 1. Domestic League Individual Awards
                List<LeaguePlayerStatRow> lgScorers = GetLeagueTopScorers(userLgId, 5);
                if (lgScorers.Count > 0 && lgScorers[0].isUser && lgScorers[0].goals > 0)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.IndividualSeason, $"{lgShort} Golden Boot", $"{lgScorers[0].goals} league goals in {lgTitleName}", "trophy_goldenboot");
                    highlights.Add($"{lgShort} Golden Boot ({lgScorers[0].goals}G)");
                }

                List<LeaguePlayerStatRow> lgAssisters = GetLeagueTopAssists(userLgId, 5);
                if (lgAssisters.Count > 0 && lgAssisters[0].isUser && lgAssisters[0].assists >= 6)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.IndividualSeason, $"{lgShort} Playmaker of the Season", $"{lgAssisters[0].assists} league assists in {lgTitleName}!", "trophy_playmaker");
                    highlights.Add($"{lgShort} Playmaker ({lgAssisters[0].assists}A)");
                }

                bool isDefPos = Save.position == PlayerPosition.GK || Save.position == PlayerPosition.CB ||
                                Save.position == PlayerPosition.LB || Save.position == PlayerPosition.RB || Save.position == PlayerPosition.CDM;
                if (isDefPos && Save.currentSeasonStats.appearances >= 12 && Save.currentSeasonStats.AverageRating >= 7.25f && Save.currentSeasonStats.cleanSheets >= 7)
                {
                    string title = Save.position == PlayerPosition.GK ? $"{lgShort} Golden Glove" : $"{lgShort} Defender of the Season";
                    AddAward(AwardCategory.IndividualSeason, title, $"{Save.currentSeasonStats.cleanSheets} clean sheets • Avg {Save.currentSeasonStats.AverageRating:0.00}", "trophy_yashin");
                    highlights.Add(title);
                }

                if (Save.age <= 21 && Save.currentSeasonStats.appearances >= 12 && Save.currentSeasonStats.AverageRating >= 7.25f)
                {
                    AddAward(AwardCategory.IndividualSeason, $"{lgShort} Young Player of the Season", $"Best U-21 talent in {lgTitleName} (Avg {Save.currentSeasonStats.AverageRating:0.00})", "trophy_kopa");
                }

                if (Save.currentSeasonStats.appearances >= 14 && Save.currentSeasonStats.AverageRating >= 7.25f)
                {
                    AddAward(AwardCategory.IndividualSeason, $"{lgShort} Team of the Season (XI)", $"Named best {Save.position} in {lgTitleName}!", "trophy_continental");
                }

                if (Save.currentSeasonStats.appearances >= 14 && Save.currentSeasonStats.AverageRating >= 7.58f)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.IndividualSeason, $"{lgShort} Player of the Season (MVP)", $"Voted #1 Player in {lgTitleName} (Avg {Save.currentSeasonStats.AverageRating:0.00})", "trophy_continental_poty");
                    highlights.Add($"{lgShort} MVP");
                }

                // Continental Club Tournament Individual Honors (when user's club reached Semis/Final)
                if ((wonContinental || Save.currentSeasonStats.knockoutGoals + Save.currentSeasonStats.knockoutAssists >= 3) && Save.currentSeasonStats.AverageRating >= 7.45f)
                {
                    string cShort = userLg != null && userLg.confederation == Confederation.AFC ? "AFC Elite" : (userLg != null && userLg.confederation == Confederation.Americas ? "Copa Americas" : "UCL");
                    if (wonContinental && Save.currentSeasonStats.AverageRating >= 7.55f)
                    {
                        AddAward(AwardCategory.WorldHonor, $"{cShort} Player of the Tournament", $"Dominated continental knockouts ({Save.currentSeasonStats.knockoutGoals}G {Save.currentSeasonStats.knockoutAssists}A)!", "trophy_continental_poty");
                        highlights.Add($"{cShort} MVP");
                    }
                    if (Save.currentSeasonStats.finalMotmCount > 0)
                    {
                        AddAward(AwardCategory.WorldHonor, $"Continental Final MOTM", "Delivered a Man-of-the-Match masterclass in a major Cup Final!", "trophy_potm");
                    }
                }

                if (Save.currentSeasonStats.spectacularGoals >= 2 || Save.currentSeasonStats.goals >= 26)
                {
                    AddAward(AwardCategory.WorldHonor, "FIFA Puskas Award", "Voted most breathtaking wonder-goal of the world football season!", "trophy_goldenboot");
                    highlights.Add("Puskas Award");
                }

                // 2. WORLD GALA CEREMONY: 0%-OVR Meritocratic Ballon d'Or Top-10 + Playmaker + Kopa + Yashin + Gerd Muller + Golden Shoe + World XI + Continental POTYs!
                RunWorldAwardsGalaCeremony(leagueChampClubIds, uclChamp, afcChamp, ameChamp, cwcChamp, highlights);

                // 3. Evaluate Loan Return / Loan-to-Buy Clause
                EvaluateLoanAtSeasonEnd(highlights);
            }

            RefreshPlayerMarketValue();
            string moveNote = ApplyPromotionAndRelegation();
            if (!string.IsNullOrEmpty(moveNote)) highlights.Add(moveNote);

            Save.seasonHistory.Add(new CareerSeasonRecord
            {
                seasonNumber = Save.seasonNumber,
                age = Save.age,
                clubName = GetUserClub()?.name ?? Save.ActiveClubId,
                leagueName = lgTitleName,
                divisionTier = userTier,
                finalLeaguePosition = userClubPos,
                overallAtEnd = Save.GetOverall(),
                appearances = Save.manager.isActive ? (Save.manager.seasonWins + Save.manager.seasonDraws + Save.manager.seasonLosses) : Save.currentSeasonStats.appearances,
                goals = Save.manager.isActive ? Save.manager.seasonWins : Save.currentSeasonStats.goals,
                assists = Save.manager.isActive ? Save.manager.seasonDraws : Save.currentSeasonStats.assists,
                averageRating = Save.currentSeasonStats.AverageRating,
                isManagerSeason = Save.manager.isActive,
                highlights = highlights.Count > 0 ? string.Join(" | ", highlights) : $"Finished #{userClubPos} in {lgTitleName}"
            });

            string uclWinnerName = !string.IsNullOrEmpty(uclChamp) ? World.TryGetClub(uclChamp)?.name : "N/A";
            string cwcWinnerName = !string.IsNullOrEmpty(cwcChamp) ? World.TryGetClub(cwcChamp)?.name : "N/A";

            string ballonBlock = "";
            if (!Save.manager.isActive && Save.lastBallonDorRanking.Count >= 3)
            {
                ballonBlock = "\nBallon d'Or Meritocracy Top 5 (0% Raw OVR):\n";
                int showCnt = Mathf.Min(5, Save.lastBallonDorRanking.Count);
                for (int i = 0; i < showCnt; i++)
                {
                    BallonDorNominee n = Save.lastBallonDorRanking[i];
                    ballonBlock += $"{i + 1}. {n.playerName} ({n.clubName}, {n.leagueShort} x{n.leagueCoefficient:0.0}) — {n.votePoints} pts [Stats:{n.statsScore} Tro:{n.trophyScore} Clu:{n.clutchScore}]\n";
                }
            }

            Save.pendingSeasonSummaryText =
                $"SEASON {Save.seasonNumber} COMPLETE ({(Save.manager.isActive ? "MANAGER" : "PLAYER")})\n" +
                $"Club: {GetUserClub()?.name} (#{userClubPos} in {lgTitleName}) • Value: ${FormatNum(Save.marketValue)}\n" +
                (Save.manager.isActive
                    ? $"Record: {Save.manager.seasonWins}W - {Save.manager.seasonDraws}D - {Save.manager.seasonLosses}L\n"
                    : $"Apps: {Save.currentSeasonStats.appearances}  |  G: {Save.currentSeasonStats.goals}  |  A: {Save.currentSeasonStats.assists}  |  CS: {Save.currentSeasonStats.cleanSheets}  |  Avg: {Save.currentSeasonStats.AverageRating:0.00}\n") +
                $"UCL Winner: {uclWinnerName}  •  Club World Cup: {cwcWinnerName}\n" +
                ballonBlock +
                (highlights.Count > 0 ? "\nHonors & Highlights:\n• " + string.Join("\n• ", highlights) : "");

            Save.seasonEndedWaitingSummary = true;
            AddNews($"Season {Save.seasonNumber} World Gala", Save.seasonHistory[Save.seasonHistory.Count - 1].highlights);
        }

        private void RunWorldAwardsGalaCeremony(
            HashSet<string> leagueChampClubIds,
            string uclChamp,
            string afcChamp,
            string ameChamp,
            string cwcChamp,
            List<string> highlights)
        {
            EnsureClubSquadsPopulated(false);
            SyncUserInClubSquad();

            Save.lastBallonDorRanking.Clear();
            GalaAwardsDigest digest = new GalaAwardsDigest { seasonNumber = Save.seasonNumber };

            string intlWinner = Save.worldCup != null ? Save.worldCup.championNation : "";
            InternationalTournamentType intlType = Save.worldCup != null ? Save.worldCup.tournamentType : InternationalTournamentType.None;

            List<BallonDorNominee> allCandidates = new List<BallonDorNominee>(512);
            List<GoldenShoeEntry> shoeCandidates = new List<GoldenShoeEntry>(256);

            // Best Playmaker, Kopa (U-21), Yashin (GK), Gerd Muller, UEFA/AFC/Americas trackers
            BallonDorNominee bestPlaymaker = null; float bestPmScore = -1f;
            BallonDorNominee bestKopa = null; int bestKopaPts = -1;
            BallonDorNominee bestYashin = null; int bestYashinPts = -1;
            BallonDorNominee bestMuller = null; int bestMullerGoals = -1;
            BallonDorNominee bestUefa = null, bestAfc = null, bestAmericas = null;

            int activeNpcCount = 0;
            for (int c = 0; c < Save.clubSquads.Count && activeNpcCount < 25; c++)
            {
                List<SquadMember> pl = Save.clubSquads[c].players;
                for (int i = 0; i < pl.Count; i++)
                    if (!pl[i].isUser && pl[i].seasonApps >= 8) activeNpcCount++;
            }
            bool requireFullApps = activeNpcCount >= 25;

            for (int c = 0; c < Save.clubSquads.Count; c++)
            {
                ClubSquadData sq = Save.clubSquads[c];
                ClubConfig club = World.TryGetClub(sq.clubId);
                if (club == null) continue;
                string lgId = Save.GetClubLeagueId(club.id, club.leagueId);
                LeagueConfig lg = World.GetLeague(lgId);
                float coeff = lg != null ? lg.leagueCoefficient : 1.0f;
                string lgShort = lg != null ? lg.shortName : "LGE";
                Confederation conf = lg != null ? lg.confederation : Confederation.UEFA;

                bool clubWonLeague = leagueChampClubIds.Contains(club.id);
                bool clubWonUcl = club.id == uclChamp;
                bool clubWonAfc = club.id == afcChamp;
                bool clubWonAme = club.id == ameChamp;
                bool clubWonCwc = club.id == cwcChamp;
                bool clubWonDomCup = Save.nationalCup != null && Save.nationalCup.championClubId == club.id;

                for (int i = 0; i < sq.players.Count; i++)
                {
                    SquadMember m = sq.players[i];
                    int apps = m.isUser ? Save.currentSeasonStats.appearances : m.seasonApps;
                    if (!m.isUser && (requireFullApps ? apps < 8 : !m.isStarter)) continue;

                    int lgGoals = m.isUser ? Save.currentSeasonStats.goals : m.seasonGoals;
                    int lgAssists = m.isUser ? Save.currentSeasonStats.assists : m.seasonAssists;
                    int cs = m.isUser ? Save.currentSeasonStats.cleanSheets : m.seasonCleanSheets;
                    float avg = m.isUser ? Save.currentSeasonStats.AverageRating : m.AverageRating;

                    // International goals/trophies for candidate
                    bool playerWonIntl = !string.IsNullOrEmpty(intlWinner) && m.nationality == intlWinner && (!m.isUser || Save.international.calledUp || Save.international.calledUpYouth);
                    int ntGoals = m.isUser ? Save.international.worldCupGoalsThisTournament : (playerWonIntl && m.position == PlayerPosition.ST ? _rng.Next(2, 6) : 0);
                    int ntAssists = m.isUser ? Save.international.worldCupAssistsThisTournament : (playerWonIntl && (m.position == PlayerPosition.CAM || m.position == PlayerPosition.RW || m.position == PlayerPosition.LW) ? _rng.Next(2, 5) : 0);

                    int totalGoals = lgGoals + ntGoals;
                    int totalAssists = lgAssists + ntAssists;

                    // --- BUCKET 1: 40% ROLE-WEIGHTED SEASON STATS x LEAGUE COEFFICIENT (0% RAW OVR!) ---
                    float roleOutput;
                    switch (m.position)
                    {
                        case PlayerPosition.ST:
                        case PlayerPosition.LW:
                        case PlayerPosition.RW:
                            roleOutput = totalGoals * 6.2f + totalAssists * 4.5f;
                            break;
                        case PlayerPosition.CAM:
                        case PlayerPosition.CM:
                            roleOutput = totalAssists * 6.8f + totalGoals * 5.2f + Mathf.Max(0f, avg - 6.95f) * 58f;
                            break;
                        case PlayerPosition.CDM:
                            roleOutput = totalAssists * 5.8f + cs * 5.4f + totalGoals * 5.0f + Mathf.Max(0f, avg - 6.90f) * 78f;
                            break;
                        case PlayerPosition.CB:
                        case PlayerPosition.LB:
                        case PlayerPosition.RB:
                            roleOutput = cs * 7.4f + totalAssists * 5.6f + totalGoals * 6.5f + Mathf.Max(0f, avg - 6.90f) * 72f;
                            break;
                        default: // GK
                            roleOutput = cs * 9.2f + totalAssists * 8.0f + Mathf.Max(0f, avg - 6.85f) * 88f;
                            break;
                    }
                    float rtgBase = apps > 0 ? Mathf.Max(0f, (avg - 6.45f) * 135f) : 0f;
                    float coeffMult = coeff >= 1.95f ? 1.32f : (coeff >= 1.45f ? 1.00f : 0.68f);
                    int statsScore = Mathf.Clamp(Mathf.RoundToInt((roleOutput * 0.72f + rtgBase * 0.28f) * coeffMult), 0, 420);

                    // --- BUCKET 2: 40% COLLECTIVE SEASON TROPHIES ---
                    int trophyScore = 0;
                    List<string> tTags = new List<string>(4);
                    if (playerWonIntl)
                    {
                        if (intlType == InternationalTournamentType.WorldCup) { trophyScore += 215; tTags.Add("World Cup"); }
                        else if (intlType == InternationalTournamentType.AseanCup) { trophyScore += 55; tTags.Add("AFF Cup"); }
                        else if (intlType != InternationalTournamentType.YouthU23Cup) { trophyScore += 145; tTags.Add(intlType.ToString()); }
                        else { trophyScore += 45; tTags.Add("U23 Cup"); }
                    }
                    if (clubWonUcl) { trophyScore += 175; tTags.Add("UCL"); }
                    if (clubWonAfc) { trophyScore += 115; tTags.Add("AFC Elite"); }
                    if (clubWonAme) { trophyScore += 115; tTags.Add("Libertadores"); }
                    if (clubWonCwc) { trophyScore += 80; tTags.Add("Club WC"); }
                    if (clubWonLeague)
                    {
                        trophyScore += coeff >= 1.95f ? 95 : (coeff >= 1.45f ? 65 : 35);
                        tTags.Add($"{lgShort} Title");
                    }
                    if (clubWonDomCup) { trophyScore += 25; tTags.Add("Cup"); }
                    if (clubWonLeague && clubWonDomCup && (clubWonUcl || clubWonAfc || clubWonAme)) trophyScore += 50;
                    trophyScore = Mathf.Clamp(trophyScore, 0, 420);

                    // --- BUCKET 3: 20% BIG-GAME CLUTCH & LEADERSHIP ---
                    int clutchScore;
                    if (m.isUser)
                    {
                        clutchScore = Save.currentSeasonStats.knockoutGoals * 18 +
                                      Save.currentSeasonStats.knockoutAssists * 14 +
                                      Save.international.tournamentKnockoutContrib * 16 +
                                      Save.currentSeasonStats.finalMotmCount * 35 +
                                      (Save.international.tournamentFinalMotm ? 45 : 0) +
                                      Save.currentSeasonStats.motmCount * 6 +
                                      Save.currentSeasonStats.derbyContributions * 7 +
                                      (Save.international.isCaptain ? 20 : 0);
                    }
                    else
                    {
                        float starShare = Mathf.Clamp01((totalGoals + totalAssists + cs * 0.6f) / 34f);
                        int koBonus = (clubWonUcl ? 75 : (clubWonAfc || clubWonAme ? 50 : 0)) + (playerWonIntl ? 70 : 0) + (clubWonCwc ? 30 : 0);
                        clutchScore = Mathf.RoundToInt(koBonus * (0.45f + starShare * 0.65f) + Mathf.Max(0f, avg - 7.15f) * 55f);
                    }
                    clutchScore = Mathf.Clamp(clutchScore, 0, 210);

                    int totalVotes = statsScore + trophyScore + clutchScore;
                    string troStr = tTags.Count > 0 ? string.Join(" + ", tTags) : "No Major Trophy";

                    BallonDorNominee nom = new BallonDorNominee
                    {
                        playerName = m.name,
                        clubId = club.id,
                        clubName = club.name,
                        nationality = m.nationality,
                        position = m.position,
                        age = m.age,
                        leagueShort = lgShort,
                        leagueCoefficient = coeff,
                        goals = totalGoals,
                        assists = totalAssists,
                        cleanSheets = cs,
                        avgRating = avg,
                        statsScore = statsScore,
                        trophyScore = trophyScore,
                        clutchScore = clutchScore,
                        votePoints = totalVotes,
                        trophiesSummary = troStr,
                        summary = $"{totalGoals}G {totalAssists}A • Avg {avg:0.00} • {troStr}",
                        isUser = m.isUser
                    };

                    allCandidates.Add(nom);

                    if (lgGoals >= 8 || m.isUser)
                    {
                        shoeCandidates.Add(new GoldenShoeEntry
                        {
                            playerName = m.name,
                            clubName = club.name,
                            leagueShort = lgShort,
                            goals = lgGoals,
                            coefficient = coeff,
                            points = lgGoals * coeff,
                            isUser = m.isUser
                        });
                    }

                    // Category trackers
                    float pmScore = totalAssists * coeff * 5.5f + Mathf.Max(0f, avg - 6.8f) * 30f + trophyScore * 0.22f;
                    if (pmScore > bestPmScore) { bestPmScore = pmScore; bestPlaymaker = nom; }
                    if (m.age <= 21 && totalVotes > bestKopaPts) { bestKopaPts = totalVotes; bestKopa = nom; }
                    if (m.position == PlayerPosition.GK && totalVotes > bestYashinPts) { bestYashinPts = totalVotes; bestYashin = nom; }
                    if (totalGoals > bestMullerGoals || (totalGoals == bestMullerGoals && nom.isUser)) { bestMullerGoals = totalGoals; bestMuller = nom; }

                    if (conf == Confederation.UEFA && (bestUefa == null || totalVotes > bestUefa.votePoints)) bestUefa = nom;
                    else if (conf == Confederation.AFC && (bestAfc == null || totalVotes > bestAfc.votePoints)) bestAfc = nom;
                    else if (conf == Confederation.Americas && (bestAmericas == null || totalVotes > bestAmericas.votePoints)) bestAmericas = nom;
                }
            }

            // Sort Top-10 Ballon d'Or Leaderboard
            allCandidates.Sort((a, b) =>
            {
                int cmp = b.votePoints.CompareTo(a.votePoints);
                if (cmp != 0) return cmp;
                return b.avgRating.CompareTo(a.avgRating);
            });

            int topLimit = Mathf.Min(10, allCandidates.Count);
            int userRank = -1;
            for (int i = 0; i < allCandidates.Count; i++)
            {
                allCandidates[i].rank = i + 1;
                if (i < topLimit) Save.lastBallonDorRanking.Add(allCandidates[i]);
                if (allCandidates[i].isUser) userRank = i + 1;
            }
            // If user finished outside Top 10, still include user at bottom of Gala view? Keep Top 10 exact & show user rank!
            if (Save.lastBallonDorRanking.Count > 0)
                digest.ballonDorWinner = $"{Save.lastBallonDorRanking[0].playerName} ({Save.lastBallonDorRanking[0].clubName})";

            // Golden Shoe Table (Goals x League Coefficient!)
            shoeCandidates.Sort((a, b) =>
            {
                int cmp = b.points.CompareTo(a.points);
                if (cmp != 0) return cmp;
                return b.goals.CompareTo(a.goals);
            });
            for (int i = 0; i < Mathf.Min(10, shoeCandidates.Count); i++)
            {
                shoeCandidates[i].rank = i + 1;
                digest.goldenShoeTable.Add(shoeCandidates[i]);
            }
            if (digest.goldenShoeTable.Count > 0)
            {
                GoldenShoeEntry gsWin = digest.goldenShoeTable[0];
                digest.goldenShoeWinner = $"{gsWin.playerName} ({gsWin.goals}G x {gsWin.coefficient:0.0} = {gsWin.points:0.0} pts)";
                if (gsWin.isUser && gsWin.goals > 0)
                {
                    Save.careerTrophies++;
                    Save.money += Mathf.RoundToInt(140000 * Mod.salaryMultiplier);
                    AddAward(AwardCategory.WorldHonor, "World Golden Shoe",
                        $"#1 Scorer by League Coefficient ({gsWin.goals}G x {gsWin.coefficient:0.0} = {gsWin.points:0.0} pts)!", "trophy_goldenboot");
                    highlights.Add($"World Golden Shoe ({gsWin.points:0.0} pts)");
                }
            }

            // World Playmaker of the Year
            if (bestPlaymaker != null)
            {
                digest.worldPlaymakerWinner = $"{bestPlaymaker.playerName} ({bestPlaymaker.assists}A, {bestPlaymaker.clubName})";
                if (bestPlaymaker.isUser && bestPlaymaker.assists >= 8)
                {
                    Save.careerTrophies++;
                    Save.money += Mathf.RoundToInt(110000 * Mod.salaryMultiplier);
                    AddAward(AwardCategory.WorldHonor, "World Playmaker of the Year",
                        $"Voted #1 Creator in World Football ({bestPlaymaker.assists} Assists, Avg {bestPlaymaker.avgRating:0.00})!", "trophy_playmaker");
                    highlights.Add("World Playmaker of the Year!");
                }
            }

            // Kopa Trophy (U-21)
            if (bestKopa != null)
            {
                digest.kopaWinner = $"{bestKopa.playerName} (Age {bestKopa.age}, {bestKopa.clubName})";
                if (bestKopa.isUser)
                {
                    Save.careerTrophies++;
                    Save.money += Mathf.RoundToInt(95000 * Mod.salaryMultiplier);
                    AddAward(AwardCategory.WorldHonor, "Kopa Trophy (World Best U-21)",
                        $"Crowned #1 Under-21 Footballer on Earth (Age {Save.age}, {bestKopa.votePoints} Gala pts)!", "trophy_kopa");
                    highlights.Add("KOPA TROPHY WINNER!");
                }
            }

            // Yashin Trophy (Best GK)
            if (bestYashin != null)
            {
                digest.yashinWinner = $"{bestYashin.playerName} ({bestYashin.cleanSheets} CS, {bestYashin.clubName})";
                if (bestYashin.isUser)
                {
                    Save.careerTrophies++;
                    Save.money += Mathf.RoundToInt(110000 * Mod.salaryMultiplier);
                    AddAward(AwardCategory.WorldHonor, "Yashin Trophy (World Best GK)",
                        $"Voted #1 Goalkeeper in the World ({bestYashin.cleanSheets} Clean Sheets)!", "trophy_yashin");
                    highlights.Add("YASHIN TROPHY WINNER!");
                }
            }

            // Gerd Muller Trophy (Total Club + NT Goals)
            if (bestMuller != null)
            {
                digest.gerdMullerWinner = $"{bestMuller.playerName} ({bestMuller.goals} Total G, {bestMuller.clubName})";
                if (bestMuller.isUser && bestMuller.goals >= 15)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.WorldHonor, "Gerd Muller Trophy",
                        $"Highest Total Club + Country Scorer on Earth ({bestMuller.goals} goals)!", "trophy_goldenboot");
                    highlights.Add($"Gerd Muller Trophy ({bestMuller.goals}G)");
                }
            }

            // Continental Players of the Year (UEFA / AFC / Americas)
            if (bestUefa != null)
            {
                digest.uefaPotyWinner = $"{bestUefa.playerName} ({bestUefa.clubName})";
                if (bestUefa.isUser)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.WorldHonor, "UEFA Player of the Year", $"Voted #1 Footballer in Europe ({bestUefa.votePoints} pts)!", "trophy_continental_poty");
                    highlights.Add("UEFA Player of the Year");
                }
            }
            if (bestAfc != null)
            {
                digest.afcPotyWinner = $"{bestAfc.playerName} ({bestAfc.clubName})";
                if (bestAfc.isUser)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.WorldHonor, "AFC Asian Player of the Year", $"Voted #1 Footballer in Asia ({bestAfc.votePoints} pts)!", "trophy_continental_poty");
                    highlights.Add("AFC Asian Player of the Year!");
                }
            }
            if (bestAmericas != null)
            {
                digest.americasPotyWinner = $"{bestAmericas.playerName} ({bestAmericas.clubName})";
                if (bestAmericas.isUser)
                {
                    Save.careerTrophies++;
                    AddAward(AwardCategory.WorldHonor, "Americas Player of the Year", $"Voted #1 Footballer in the Americas ({bestAmericas.votePoints} pts)!", "trophy_continental_poty");
                    highlights.Add("Americas Player of the Year!");
                }
            }

            // FIFPRO World XI (4-3-3 Best by Position!)
            PlayerPosition[] xiSlots =
            {
                PlayerPosition.GK, PlayerPosition.LB, PlayerPosition.CB, PlayerPosition.CB, PlayerPosition.RB,
                PlayerPosition.CDM, PlayerPosition.CM, PlayerPosition.CAM, PlayerPosition.LW, PlayerPosition.ST, PlayerPosition.RW
            };
            HashSet<string> pickedNames = new HashSet<string>();
            bool userInWorldXi = false;
            for (int s = 0; s < xiSlots.Length; s++)
            {
                PlayerPosition slot = xiSlots[s];
                for (int i = 0; i < allCandidates.Count; i++)
                {
                    BallonDorNominee cand = allCandidates[i];
                    if (cand.position == slot && !pickedNames.Contains(cand.playerName + cand.clubId))
                    {
                        pickedNames.Add(cand.playerName + cand.clubId);
                        digest.fifproWorldXi.Add(new WorldXiEntry
                        {
                            slot = slot,
                            playerName = cand.playerName,
                            clubName = cand.clubName,
                            nationality = cand.nationality,
                            score = cand.votePoints,
                            isUser = cand.isUser
                        });
                        if (cand.isUser) userInWorldXi = true;
                        break;
                    }
                }
            }
            if (userInWorldXi)
            {
                AddAward(AwardCategory.WorldHonor, "FIFPRO World XI", $"Selected in the World Best 11 at {Save.position}!", "trophy_continental_poty");
                highlights.Add("FIFPRO World XI");
            }

            // BALLON D'OR WINNER / PODIUM
            if (Save.lastBallonDorRanking.Count > 0 && Save.lastBallonDorRanking[0].isUser)
            {
                BallonDorNominee me = Save.lastBallonDorRanking[0];
                Save.careerTrophies++;
                Save.fans += 55000;
                Save.money += Mathf.RoundToInt(300000 * Mod.salaryMultiplier);
                AddAward(AwardCategory.WorldHonor, "BALLON D'OR WINNER!",
                    $"#1 in the World ({me.votePoints} pts: Stats {me.statsScore} + Trophies {me.trophyScore} + Clutch {me.clutchScore})!", "trophy_ballondor");
                highlights.Add($"BALLON D'OR WINNER (#1, {me.votePoints} pts)!");
            }
            else if (userRank >= 2 && userRank <= 3)
            {
                BallonDorNominee me = Save.lastBallonDorRanking[userRank - 1];
                AddAward(AwardCategory.WorldHonor, $"Ballon d'Or Podium (#{userRank})",
                    $"Finished #{userRank} in World Ballon d'Or voting ({me.votePoints} pts)!", "trophy_ballondor");
                highlights.Add($"Ballon d'Or Podium (#{userRank})");
            }
            else if (userRank >= 4 && userRank <= 10)
            {
                highlights.Add($"Ballon d'Or Top-10 Nominee (#{userRank})");
            }

            Save.lastGalaDigest = digest;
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
