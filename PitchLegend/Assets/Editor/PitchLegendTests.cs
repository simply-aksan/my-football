using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PitchLegend.Data;
using PitchLegend.Simulation;
using PitchLegend.UI;

namespace PitchLegend.Editor
{
    public static class PitchLegendTests
    {
        [MenuItem("PitchLegend/Run Headless Simulation Tests (v3.0 M1)")]
        public static void RunHeadlessVerification()
        {
            int passed = 0;

            void Assert(bool cond, string msg)
            {
                if (!cond) throw new Exception($"[TEST FAILED] {msg}");
                passed++;
                Debug.Log($"[TEST PASS] {msg}");
            }

            // 0. Verify Milestone 1 Fonts, Procedural Crests, Vector Icons & FUT Card Frames
            Font fReg = Resources.Load<Font>("Fonts/Inter-Regular");
            Font fBold = Resources.Load<Font>("Fonts/Inter-Bold");
            Font fMono = Resources.Load<Font>("Fonts/RobotoMono-Bold");
            Assert(fReg != null && fBold != null && fMono != null, "Open-source typography loaded (Inter-Regular, Inter-Bold, RobotoMono-Bold)");

            string[] iconKeys = { "ball", "train", "shop", "league", "club", "home", "gear", "coin", "heart", "trophy", "back", "star" };
            int iconOk = 0;
            for (int i = 0; i < iconKeys.Length; i++) if (ProceduralVectorAssets.GetIcon(iconKeys[i]) != null) iconOk++;
            Assert(iconOk == iconKeys.Length, $"All {iconKeys.Length} transparent vector UI icons generated cleanly");

            int[] cardOvrs = { 58, 70, 80, 87, 94 };
            int cardOk = 0;
            for (int i = 0; i < cardOvrs.Length; i++) if (ProceduralVectorAssets.GetPlayerCardFrame(cardOvrs[i]) != null) cardOk++;
            Assert(cardOk == cardOvrs.Length, "All 5 FUT-style tiered Player Card frames generated cleanly");

            // 1. Verify all 42 Art sprites + 17 4x-AA UI sprites + 15 unique Shop item icon mappings
            string[] artKeys =
            {
                "bg_stadium_hero", "bg_matchday_tunnel", "bg_training_pitch", "bg_locker_room", "bg_awards_gala",
                "pitch_stadium_2d", "avatar_player", "avatar_player_2", "avatar_player_3", "avatar_player_4", "avatar_manager", "manager_clipboard",
                "km_shot", "km_throughpass", "km_dribble", "km_freekick", "km_defense", "km_touchline",
                "trophy_ballondor", "trophy_worldcup", "trophy_continental", "trophy_goldenboot", "trophy_facup", "trophy_potm",
                "icon_agent", "icon_sponsor", "shop_boots", "shop_villa",
                "item_speed_boots", "item_strike_boots", "item_gps_vest", "item_apex_boots",
                "item_fitness_coach", "item_cryo_chamber", "item_video_analyst", "item_private_pitch",
                "item_sport_car", "item_penthouse", "item_private_jet",
                "item_energy_pack", "item_rehab_clinic", "item_charity_camp"
            };
            int loadedSprites = 0;
            for (int i = 0; i < artKeys.Length; i++)
            {
                Sprite sp = Resources.Load<Sprite>($"Art/{artKeys[i]}");
                if (sp != null) loadedSprites++;
                else Debug.LogError($"[ART MISSING] Art/{artKeys[i]}");
            }
            Assert(loadedSprites == artKeys.Length, $"All {artKeys.Length} custom Studio Art Sprites loaded cleanly from Resources/Art");

            string[] uiKeys =
            {
                "card_hairline", "card_elevated", "btn_primary", "btn_secondary", "pill_hairline",
                "nav_home", "nav_train", "nav_shop", "nav_league", "nav_club",
                "ui_settings", "ui_ball", "ui_trophy", "ui_bolt", "ui_coin", "ui_back", "ui_star"
            };
            int uiLoaded = 0;
            for (int i = 0; i < uiKeys.Length; i++)
            {
                if (Resources.Load<Sprite>($"UI/{uiKeys[i]}") != null) uiLoaded++;
                else Debug.LogError($"[UI MISSING] UI/{uiKeys[i]}");
            }
            Assert(uiLoaded == uiKeys.Length, $"All {uiKeys.Length} 4x-AA UI vector icons & hairline 9-slice panels loaded cleanly");

            List<ShopItemConfig> shopCat = ConfigAndSaveService.GetShopCatalog();
            int shopArtOk = 0;
            for (int i = 0; i < shopCat.Count; i++)
            {
                if (Resources.Load<Sprite>($"Art/{shopCat[i].iconKey}") != null) shopArtOk++;
            }
            Assert(shopArtOk == shopCat.Count, $"All {shopCat.Count} Shop items resolve to valid bespoke Art sprites");

            // 2. World & Mod Config + 30 Real 2025/26 Club Crests
            WorldConfig world = ConfigAndSaveService.LoadWorldConfig(true);
            Assert(world != null && world.clubs.Count == 30 && world.divisions.Count == 3 && world.GetClub("c_real_madrid") != null && world.GetClub("c_persib") != null, "WorldConfig loads 30 real 2025/26 clubs (Liga 1 Indonesia + European Challengers + European Super Elite)");

            int resCrestOk = 0;
            int crestOk = 0;
            for (int i = 0; i < world.clubs.Count; i++)
            {
                if (Resources.Load<Sprite>($"Crests/{world.clubs[i].id}") != null) resCrestOk++;
                if (ProceduralVectorAssets.GetClubCrest(world.clubs[i]) != null) crestOk++;
            }
            Assert(resCrestOk == 30 && crestOk == 30, $"All 30 high-res 256x256 club emblems loaded cleanly (Resources={resCrestOk}, Loader={crestOk})");

            ModConfig mod = new ModConfig
            {
                xpMultiplier = 4.0f,
                salaryMultiplier = 3.0f,
                unlimitedStamina = true,
                noInjuries = true,
                alwaysStarter = true,
                easyTransferOffers = true,
                boostKeyMomentOdds = true,
                freeShopItems = false,
                forceWorldCupThisSeason = true
            };
            ConfigAndSaveService.SaveModConfig(mod);
            ModConfig reloadedMod = ConfigAndSaveService.LoadModConfig();
            Assert(reloadedMod.forceWorldCupThisSeason && Mathf.Approximately(reloadedMod.xpMultiplier, 4.0f), "v2.0 ModConfig JSON save/load round-trip");

            // 3. New Career (Origin Story) + Full 30-Club Squad Rosters + Economy/Shop/Investments/Agent/Sponsor
            CareerEngine engine = new CareerEngine(world, reloadedMod, null, seed: 2026);
            CareerSaveData save = engine.CreateNewCareer(3, "Raka Saputra", "Indonesia", PlayerPosition.ST, PlayerArchetype.Finisher, OriginStory.ReturnToGlory);
            Assert(save.age == 19 && save.originStory == OriginStory.ReturnToGlory && engine.GetUserDivisionTier() == 3 && save.fixtures.Count >= 271, "New career applies ReturnToGlory Origin Story (Age 19) + Div 3 league (270) + FA Cup");

            // Verify 30 clubs x 18 players squad rosters + User synced + Position Rival detected
            Assert(save.clubSquads != null && save.clubSquads.Count == 30, "All 30 clubs have full generated squad rosters");
            List<SquadMember> mySquad = engine.GetClubSquad(save.ActiveClubId);
            bool userInMySquad = false;
            for (int i = 0; i < mySquad.Count; i++) if (mySquad[i].isUser) userInMySquad = true;
            SquadMember posRival = engine.GetUserPositionRival();
            Assert(mySquad.Count >= 18 && userInMySquad && posRival != null, $"My Club squad has {mySquad.Count} players with YOU synced & direct Position Rival ({posRival?.name})");

            // Verify ReturnToGlory unlocked early PlayStyle & PlayStyle+ progression
            Assert(engine.GetPlayStyleRank(PlayStyleId.FinesseShot) >= PlayStyleRank.Base && save.equippedPlayStyles.Count >= 1, "Origin Story & Personality unlock & auto-equip initial PlayStyle");
            save.stats.shooting.level = 82;
            engine.AddPersonalityPoints(PersonalityType.Maverick, 160);
            Assert(engine.GetPlayStyleRank(PlayStyleId.FinesseShot) == PlayStyleRank.Plus, "High Stat + Personality upgrades PlayStyle to Gold PlayStyle+");

            // Verify Business Investments (passive weekly income)
            save.money = 750000;
            string invRes = engine.BuyBusinessInvestment("inv_coffee_bar");
            Assert(save.OwnsInvestment("inv_coffee_bar") && engine.GetWeeklyInvestmentIncome() >= 2400, $"Business Investment owned & paying passive weekly income ({invRes})");

            // Give test money to verify real money deductions & perks
            save.money = 600000;
            int paceBefore = save.stats.pace.level;
            string buyBoot = engine.BuyShopItem("gear_speed_boots");
            Assert(save.OwnsItem("gear_speed_boots") && save.money == 585000 && save.stats.pace.level == paceBefore + 2, $"Shop Gear purchase deducts $15k & grants +2 Pace ({buyBoot})");

            // Verify Dream / Target Club Agent Pathway triggers guaranteed bid on milestone completion
            string tgtRes = engine.SetTargetClub("c_real_madrid");
            Assert(save.targetClub != null && save.targetClub.clubId == "c_real_madrid", $"Target Club pathway opened ({tgtRes})");
            int shSnap = save.stats.shooting.level, pcSnap = save.stats.pace.level, drSnap = save.stats.dribbling.level, phSnap = save.stats.physical.level, paSnap = save.stats.passing.level;
            save.stats.shooting.level = 92;
            save.stats.pace.level = 90;
            save.stats.dribbling.level = 88;
            save.stats.physical.level = 85;
            save.stats.passing.level = 80;
            save.currentSeasonStats.appearances = 5;
            save.currentSeasonStats.goals = 15;
            save.currentSeasonStats.ratingSum = 40f; // 8.0 avg
            engine.EvaluateTargetClubProgress();
            bool hasDreamBid = false;
            for (int i = 0; i < save.transferOffers.Count; i++) if (save.transferOffers[i].clubId == "c_real_madrid") hasDreamBid = true;
            Assert(save.targetClub.offerSent && hasDreamBid, $"Hitting Dream Target Club milestones (OVR {save.GetOverall()} >= {save.targetClub.targetOverall}) triggers guaranteed official offer from Real Madrid!");

            // Verify Rivalry detection + Dilemma resolution
            string derb;
            Assert(ConfigAndSaveService.GetRivalClubId("c_persib", out derb) == "c_persija" && ConfigAndSaveService.GetRivalClubId("c_real_madrid", out derb) == "c_barcelona", "Real-world Rivalry/Derby mappings verified (Persib vs Persija, Real Madrid vs Barcelona)");
            save.activeDilemma = new CareerDilemma { id = "t_dil", source = "PRESS", headline = "Test", prompt = "Test", optionLabels = new[] { "A", "B", "C" }, optionEffects = new[] { "1", "2", "3" }, active = true };
            int virtBefore = save.personality.virtuoso;
            engine.ResolveDilemma(1);
            Assert(!save.activeDilemma.active && save.personality.virtuoso > virtBefore, "Interactive Career Dilemma resolves & shifts Personality cleanly");

            // Restore normal testing stats before season sim
            save.stats.shooting.level = shSnap;
            save.stats.pace.level = pcSnap;
            save.stats.dribbling.level = drSnap;
            save.stats.physical.level = phSnap;
            save.stats.passing.level = paSnap;
            save.currentSeasonStats = new SeasonStats();
            save.transferOffers.Clear();
            engine.ClearTargetClub();

            float spMultBefore = engine.GetSponsorPayoutMultiplier();
            engine.BuyShopItem("life_coupe");
            Assert(engine.GetSponsorPayoutMultiplier() > spMultBefore && save.fans >= 3250, "Shop Lifestyle purchase boosts Fans & Sponsor Payout multiplier");

            engine.BuyShopItem("coach_private_pitch");
            Assert(engine.GetWeeklyTrainingAllowance() == 3, "Private Training Ground unlocks 3rd weekly training session");

            string agentRes = engine.HireNextAgent();
            Assert(save.agentTier == 1, $"Hiring Tier 1 Football Agent works ({agentRes})");

            engine.RefreshSponsorOffers();
            string spRes = engine.SignSponsorDeal("sp_local");
            Assert(save.activeSponsor != null && save.activeSponsor.weeksRemaining == 12, $"Signing Sponsor Deal activates weekly pay & goal bonus ({spRes})");

            // Save & reload v3.1 state (verifying JsonUtility round-trip of squads, personality, investments, social feed)
            ConfigAndSaveService.SaveCareer(save);
            CareerSaveData loadedSave = ConfigAndSaveService.LoadCareer(3);
            Assert(loadedSave != null && loadedSave.saveVersion == 3 && loadedSave.OwnsItem("gear_speed_boots") && loadedSave.OwnsInvestment("inv_coffee_bar") && loadedSave.clubSquads.Count == 30 && loadedSave.socialFeed.Count >= 1,
                "v3.1 CareerSaveData JSON save/load preserves 30-club squads, PlayStyles, Investments, Personality & Social Feed");

            // 4. Training & Live 2D Match + Key Moment
            engine = new CareerEngine(world, reloadedMod, loadedSave, seed: 2026);
            int shootBefore = engine.Save.stats.shooting.level;
            engine.PerformTraining(TrainingType.Shooting);
            Assert(engine.Save.stats.shooting.level > shootBefore, $"Training with 4x XP + Shop Coach levels up Shooting ({shootBefore} -> {engine.Save.stats.shooting.level})");

            MatchContext ctx = engine.PrepareCurrentWeekMatch();
            MatchSimulator sim = new MatchSimulator(ctx, engine.Save, reloadedMod, seed: 42);
            int guard = 0;
            while (sim.ActiveKeyMoment == null && !sim.IsFinished && guard < 200)
            {
                sim.Tick(0.25f, 2f);
                guard++;
            }
            Assert(sim.ActiveKeyMoment != null && sim.ActiveKeyMoment.options.Count == 3, "Live 2D MatchSimulator triggers interactive Key Moment");
            sim.ResolveKeyMoment(0);
            engine.CompleteMatchAndAdvanceWeek(sim.FastSimRemaining());

            // 5. Simulate full Season 1 including National FA Cup, Continental Cup, World Cup, Monthly POTM & Ballon d'Or Ceremony
            int stepGuard = 0;
            bool playedWorldCup = false;
            while (!engine.Save.seasonEndedWaitingSummary && stepGuard < 40)
            {
                MatchContext mc = engine.PrepareCurrentWeekMatch();
                if (mc != null)
                {
                    if (mc.isWorldCupMatch) playedWorldCup = true;
                    MatchSimulator ms = new MatchSimulator(mc, engine.Save, reloadedMod, seed: 200 + stepGuard);
                    engine.CompleteMatchAndAdvanceWeek(ms.FastSimRemaining());
                }
                else
                {
                    engine.AdvanceWeekWithoutMatch();
                }
                stepGuard++;
            }
            Assert(playedWorldCup && engine.Save.international.caps >= 1, $"World Cup tournament triggered & played ({engine.Save.international.caps} caps, {engine.Save.international.goals}G)");
            Assert(engine.Save.seasonEndedWaitingSummary && engine.Save.lastBallonDorRanking.Count == 3, "Season 1 finishes with Ballon d'Or Top-3 Voting Ceremony");
            Assert(engine.Save.awards.Count >= 1, $"Realistic Club/Individual Awards awarded ({engine.Save.awards.Count} honors in Season 1)");

            // Verify Deep League Statistics across ALL 3 Divisions (European Super Elite, Challengers, Liga 1)
            List<LeaguePlayerStatRow> d1Goals = engine.GetLeagueTopScorers(1, 10);
            List<LeaguePlayerStatRow> d2Assists = engine.GetLeagueTopAssists(2, 10);
            List<LeaguePlayerStatRow> d3Gloves = engine.GetLeagueCleanSheets(3, 10);
            List<LeaguePlayerStatRow> d1Mvp = engine.GetLeagueTopRatings(1, 10);
            LeagueTeamAnalytics d1TeamStats = engine.GetLeagueTeamAnalytics(1);
            Assert(d1Goals.Count == 10 && d1Goals[0].goals > 0 && d2Assists.Count == 10 && d2Assists[0].assists > 0, $"Cross-league Deep Stats active (Elite Top Scorer: {d1Goals[0].playerName} {d1Goals[0].goals}G, Euro2 Top Assist: {d2Assists[0].playerName} {d2Assists[0].assists}A)");
            Assert(d3Gloves.Count == 10 && d1Mvp.Count == 10 && d1Mvp[0].averageRating > 6.5f && d1TeamStats.totalGoals > 50, $"Golden Glove, MVP Rating ({d1Mvp[0].averageRating:0.00}) & Team Analytics ({d1TeamStats.totalGoals} goals in Div 1) verified across all divisions!");
            Assert(engine.Save.socialFeed.Count >= 5, $"Reactive Social Media Feed populated across season ({engine.Save.socialFeed.Count} posts)");

            // 6. Retire -> Manager Mode -> Tactics, Squad Training, Signing, Facilities, Club Ownership & Manager 2D Match
            engine.StartNextSeason();
            engine.RetireCareer();
            Assert(engine.Save.isRetired && engine.Save.manager.jobOffers.Count >= 1, $"Retirement generates {engine.Save.manager.jobOffers.Count} Manager Job Offers");

            string mgrClubId = engine.Save.manager.jobOffers[0].clubId;
            engine.StartManagerCareer(mgrClubId);
            Assert(engine.Save.manager.isActive && engine.Save.ActiveClubId == mgrClubId, "Transitioned into Manager Mode smoothly");

            engine.ManagerSetTactic(ManagerTactic.Gegenpress);
            engine.ManagerTrainSquad(ManagerTrainFocus.Attacking);
            Assert(engine.Save.manager.tactic == ManagerTactic.Gegenpress && engine.Save.manager.squadSessionsLeftThisWeek == 0, "Manager tactics & squad training execute cleanly");

            engine.Save.manager.clubBudget = 5000000;
            int teamRatingBefore = engine.Save.GetClubRating(mgrClubId);
            if (engine.Save.manager.transferMarket.Count > 0)
            {
                engine.ManagerSignPlayer(engine.Save.manager.transferMarket[0].id);
                Assert(engine.Save.GetClubRating(mgrClubId) > teamRatingBefore, "Manager signing player from transfer market boosts Club Rating");
            }

            engine.Save.money = 3000000;
            engine.BuyClubOwnership();
            Assert(engine.Save.manager.ownsClub, "Personal player wealth can buy majority Club Ownership!");

            MatchContext mgrCtx = engine.PrepareCurrentWeekMatch();
            Assert(mgrCtx != null && mgrCtx.isManagerMatch, "Manager Mode prepares live 2D touchline match");
            MatchSimulator mgrSim = new MatchSimulator(mgrCtx, engine.Save, reloadedMod, seed: 777);
            int mgGuard = 0;
            while (mgrSim.ActiveKeyMoment == null && !mgrSim.IsFinished && mgGuard < 200)
            {
                mgrSim.Tick(0.25f, 2f);
                mgGuard++;
            }
            Assert(mgrSim.ActiveKeyMoment != null && mgrSim.ActiveKeyMoment.momentType == MatchMomentType.ManagerTouchline, "Manager 2D Match triggers interactive Touchline Tactical Call");
            mgrSim.ResolveKeyMoment(0);
            engine.CompleteMatchAndAdvanceWeek(mgrSim.FastSimRemaining());
            Assert(engine.Save.manager.totalMatches == 1, "Manager match outcome updates managerial record cleanly");

            // Cleanup test slot 3 & restore default ModConfig
            ConfigAndSaveService.DeleteCareer(3);
            ConfigAndSaveService.SaveModConfig(new ModConfig());

            Debug.Log($"[PitchLegendTests] ALL {passed} v3.1 HEADLESS SIMULATION, SQUAD, LEAGUE STATS & ART ASSERTIONS PASSED!");
        }
    }
}
