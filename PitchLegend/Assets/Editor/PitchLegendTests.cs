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
        [MenuItem("PitchLegend/Run Headless Simulation Tests (v4.1 Audit Suite)")]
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

            // Helper to assert exact 11 starters on all 30 clubs (and zero retired user ghosts in Manager Mode)
            void AssertAllClubsElevenStarters(CareerEngine eng, string phase, bool expectNoUserAnywhere = false)
            {
                int badCount = 0;
                int userGhostCount = 0;
                for (int ci = 0; ci < eng.Save.clubSquads.Count; ci++)
                {
                    ClubSquadData csd = eng.Save.clubSquads[ci];
                    int starters = 0;
                    for (int pi = 0; pi < csd.players.Count; pi++)
                    {
                        if (csd.players[pi].isStarter) starters++;
                        if (expectNoUserAnywhere && csd.players[pi].isUser) userGhostCount++;
                    }
                    if (starters != 11) badCount++;
                }
                Assert(badCount == 0 && userGhostCount == 0, $"[AUDIT] All 30 clubs have exact 11 starters after {phase} (bad={badCount}, userGhosts={userGhostCount})");
            }

            // 1. Verify all 52 Art sprites + 23 UI game plates + 28 Country Flags + 15 Shop item icons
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
                "item_energy_pack", "item_rehab_clinic", "item_charity_camp",
                "evt_contract_signing", "evt_press_conference", "evt_locker_drama", "evt_luxury_gala", "evt_agent_office",
                "evt_injury_medical", "evt_fan_ultras", "evt_scouting_trial", "evt_transfer_room", "bg_fc_hub_backdrop"
            };
            int loadedSprites = 0;
            for (int i = 0; i < artKeys.Length; i++)
            {
                Sprite sp = Resources.Load<Sprite>($"Art/{artKeys[i]}");
                if (sp != null) loadedSprites++;
                else Debug.LogError($"[ART MISSING] Art/{artKeys[i]}");
            }
            Assert(loadedSprites == artKeys.Length, $"All {artKeys.Length} custom Studio & Cutscene Art Sprites loaded cleanly from Resources/Art");

            string[] uiKeys =
            {
                "card_hairline", "card_elevated", "card_focus_cyan", "btn_primary", "btn_secondary", "pill_hairline",
                "nav_home", "nav_train", "nav_shop", "nav_league", "nav_club",
                "ui_settings", "ui_ball", "ui_trophy", "ui_bolt", "ui_coin", "ui_back", "ui_star",
                "pitch_shield_token", "pitch_shield_gold", "hex_playstyle_base", "hex_playstyle_plus", "pitch_board_vertical"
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

            // 2. World & Mod Config + 28 National Flags + 30 Real 2025/26 Club Crests
            WorldConfig world = ConfigAndSaveService.LoadWorldConfig(true);
            Assert(world != null && world.clubs.Count == 30 && world.divisions.Count == 3 && world.nationalities.Count == 28 && world.GetClub("c_real_madrid") != null && world.GetClub("c_persib") != null,
                $"WorldConfig loads 30 real clubs & {world.nationalities.Count} countries");

            // 2.1 Audit Regressions: Null-safe Economy, Legacy v2 Save Migration & Portrait LRU Cache
            CareerEngine nullSaveEng = new CareerEngine(world, new ModConfig(), null);
            Assert(Mathf.Approximately(nullSaveEng.GetSponsorPayoutMultiplier(), 1f), "[AUDIT] GetSponsorPayoutMultiplier() is null-safe when Save == null");
            Assert(world.TryGetClub("nonexistent_club") == null && world.GetClub("") == null, "[AUDIT] WorldConfig TryGetClub/GetClub safely returns null for empty/missing IDs");

            string legacyJson = "{\"saveVersion\":2,\"slotIndex\":3,\"playerName\":\"Legacy Hero\",\"avatarIndex\":2,\"contract\":{\"clubId\":\"c_pinewood\"},\"continentalCup\":{\"active\":true,\"championClubId\":\"c_solaris\"},\"nationalCup\":{\"active\":true,\"championClubId\":\"c_albion\"},\"clubSquads\":[{\"clubId\":\"c_pinewood\",\"players\":[]}]}";
            System.IO.Directory.CreateDirectory(ConfigAndSaveService.PersistentDir);
            System.IO.File.WriteAllText(ConfigAndSaveService.GetSaveSlotPath(3), legacyJson);
            CareerSaveData migrated = ConfigAndSaveService.LoadCareer(3);
            Assert(migrated != null && migrated.saveVersion == 4 && migrated.appearance != null && !migrated.appearance.isCustom,
                "[AUDIT] Legacy v2/v3 save migration preserves static avatar (isCustom=false) and bumps saveVersion to 4");
            Assert(migrated.contract.clubId == "c_persib" && migrated.continentalCup.championClubId == "c_real_madrid" && migrated.nationalCup.championClubId == "c_man_city" && migrated.clubSquads[0].clubId == "c_persib",
                "[AUDIT] Legacy v2/v3 club ID migration covers contract, continentalCup, nationalCup & clubSquads");
            ConfigAndSaveService.DeleteCareer(3);

            int evictBefore = CharacterPortraitRenderer.EvictedPortraitCount;
            for (int i = 0; i < 54; i++)
            {
                CharacterAppearance tmpApp = new CharacterAppearance { skinTone = i % 8, hairStyle = (i / 8) % 10, hairColor = i % 8, facialHair = i % 6 };
                CharacterPortraitRenderer.GetPortrait(tmpApp, null, "Indonesia", false);
            }
            Assert(CharacterPortraitRenderer.CachedPortraitCount <= 48 && CharacterPortraitRenderer.EvictedPortraitCount > evictBefore,
                $"[AUDIT] CharacterPortraitRenderer LRU eviction works cleanly (Cached={CharacterPortraitRenderer.CachedPortraitCount}, Evicted={CharacterPortraitRenderer.EvictedPortraitCount})");

            int flagOk = 0;
            for (int i = 0; i < world.nationalities.Count; i++)
            {
                if (UIStyle.LoadFlagSprite(world.nationalities[i]) != null) flagOk++;
                else Debug.LogError($"[FLAG MISSING] {world.nationalities[i]}");
            }
            Assert(flagOk == world.nationalities.Count, $"All {flagOk} HD Country Flag sprites loaded cleanly for Country Picker Modal & FUT Cards");

            CharacterAppearance testApp = new CharacterAppearance { skinTone = 3, faceShape = 1, hairStyle = 4, hairColor = 3, eyeColor = 2, eyebrowStyle = 1, facialHair = 3, accessory = 2 };
            Sprite customPort = CharacterPortraitRenderer.GetPortrait(testApp, world.GetClub("c_real_madrid"), "Brazil", false);
            Assert(customPort != null && customPort.texture.width == 192, "Modular CharacterPortraitRenderer composites layered custom avatar cleanly");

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

            // 3. New Career (Custom Age + Custom Appearance + Multi-League Opening Club Offers + Dynamic Drama Popups!)
            CareerEngine engine = new CareerEngine(world, reloadedMod, null, seed: 2026);
            CareerSaveData save = engine.CreateNewCareer(3, "Raka Saputra", "Brazil", PlayerPosition.ST, PlayerArchetype.Finisher, OriginStory.ReturnToGlory, customStartingAge: 21, customAppearance: testApp);
            Assert(save.age == 21 && save.originStory == OriginStory.ReturnToGlory && save.openingOffers.Count == 4,
                $"New career supports custom Starting Age ({save.age}) & generates {save.openingOffers.Count} multi-league Opening Club Offers");

            // Accept an European Challenger / Super Elite opening offer (proving player is NOT forced into Liga 1!)
            string euroOfferId = save.openingOffers[1].offerId; // Tier 2 European Talent Factory (e.g. Ajax / Benfica / Dortmund)
            long cashBeforeSign = save.money;
            string openSignMsg = engine.AcceptOpeningClubOffer(euroOfferId);
            Assert(engine.GetUserDivisionTier() <= 2 && save.money > cashBeforeSign && save.fixtures.Count >= 271,
                $"Accepting European Opening Offer starts career in Div {engine.GetUserDivisionTier()} with signing bonus ({openSignMsg})");

            // Verify Dynamic Immersive Story Event Popup conditioned on Wealth/Fame/Skill + TransferRoom negotiation!
            save.fans = 12000;
            save.money = 120000;
            int guardPopup = 0;
            while ((save.pendingPopupEvent == null || !save.pendingPopupEvent.active) && guardPopup < 12)
            {
                engine.TryTriggerDynamicStoryPopup();
                guardPopup++;
            }
            Assert(save.pendingPopupEvent != null && save.pendingPopupEvent.active && !string.IsNullOrEmpty(save.pendingPopupEvent.artKey),
                $"Dynamic Story Popup Engine triggers wealth/fame-reactive cutscene event ({save.pendingPopupEvent.headline})");
            string popRes = engine.ResolveStoryPopupEvent(0);
            Assert(!save.pendingPopupEvent.active && !string.IsNullOrEmpty(popRes), $"Story Event Popup choice resolves with tangible career impact ({popRes})");

            // [AUDIT] Story Event Popup $0 cash-exploit rejection test
            save.money = 100;
            save.pendingPopupEvent = new CareerStoryEvent
            {
                id = "pop_wealth_pitch",
                headline = "Test Equity Pitch",
                optionLabels = new[] { "Invest $35k", "Firmware $20k", "Free Clinic" },
                optionSubtitles = new[] { "A", "B", "C" },
                optionCosts = new[] { 35000, 20000, 0 },
                active = true
            };
            string rejectMsg = engine.ResolveStoryPopupEvent(0);
            Assert(save.pendingPopupEvent.active && save.money == 100 && rejectMsg.Contains("Insufficient"),
                $"[AUDIT] Story Popup strictly rejects unaffordable cash option ({rejectMsg})");
            string freeMsg = engine.ResolveStoryPopupEvent(2);
            Assert(!save.pendingPopupEvent.active && !string.IsNullOrEmpty(freeMsg),
                $"[AUDIT] Story Popup $0 free option resolves cleanly ({freeMsg})");

            // [AUDIT] Verify exact 11 starters on all 30 clubs + formDelta survives leaderboard reads
            AssertAllClubsElevenStarters(engine, "Opening Club Offer");
            List<SquadMember> preReadSq = engine.GetClubSquad(save.ActiveClubId);
            SquadMember meRow = null;
            for (int i = 0; i < preReadSq.Count; i++) if (preReadSq[i].isUser) meRow = preReadSq[i];
            if (meRow != null) meRow.formDelta = 3;
            save.currentSeasonStats.appearances = 4;
            save.currentSeasonStats.ratingSum = 26.0f; // avg 6.5 (would have clobbered formDelta -> 0 under old bug!)
            engine.GetLeagueTopRatings(engine.GetUserDivisionTier(), 10);
            Assert(meRow != null && meRow.formDelta == 3, "[AUDIT] Leaderboard reads preserve user formDelta without clobbering");
            save.currentSeasonStats = new SeasonStats();
            if (meRow != null) meRow.formDelta = 0;

            // [AUDIT] Verify mid-season Transfer preserves exact 11 starters on BOTH old and new clubs!
            string prevClubId = save.contract.clubId;
            save.transferOffers.Add(new TransferOffer { id = "aud_tr", clubId = "c_liverpool", clubName = "Liverpool", divisionTier = 1, clubRating = 86, weeklySalary = 25000, goalBonus = 3000, contractWeeks = 36, promisedRole = SquadRole.Starter, expiresWeek = 20 });
            engine.AcceptTransferOffer("aud_tr");
            AssertAllClubsElevenStarters(engine, $"Mid-Season Transfer ({prevClubId} -> c_liverpool)");
            // Transfer back to previous club so rest of test flow remains identical
            save.transferOffers.Add(new TransferOffer { id = "aud_back", clubId = prevClubId, clubName = world.GetClub(prevClubId).name, divisionTier = save.GetClubTier(prevClubId), clubRating = save.GetClubRating(prevClubId), weeklySalary = 12000, goalBonus = 2000, contractWeeks = 36, promisedRole = SquadRole.Starter, expiresWeek = 20 });
            engine.AcceptTransferOffer("aud_back");
            AssertAllClubsElevenStarters(engine, "Transfer Back");

            // [AUDIT] Verify MatchSimulator injured xpEarned == 0 AND GK position key moments never trigger DribbleRun/FreeKick
            MatchContext injCtx = engine.PrepareCurrentWeekMatch();
            injCtx.userInjured = true;
            MatchSimulator injSim = new MatchSimulator(injCtx, save, reloadedMod, seed: 55);
            MatchOutcome injOut = injSim.FastSimRemaining();
            Assert(!injOut.userPlayed && Mathf.Approximately(injOut.xpEarned, 0f), "[AUDIT] Injured/unplayed MatchOutcome awards 0 XP instead of fake 15 XP");

            CareerEngine gkEng = new CareerEngine(world, reloadedMod, null, seed: 99);
            CareerSaveData gkSave = gkEng.CreateNewCareer(3, "Keeper Test", "Germany", PlayerPosition.GK, PlayerArchetype.Playmaker, OriginStory.CleanSlate, 20);
            gkEng.AcceptOpeningClubOffer(gkSave.openingOffers[0].offerId);
            MatchContext gkCtx = gkEng.PrepareCurrentWeekMatch();
            gkCtx.userIsStarter = true;
            MatchSimulator gkSim = new MatchSimulator(gkCtx, gkSave, reloadedMod, seed: 101);
            bool gkBadMoment = false;
            int gkGuard = 0;
            while (!gkSim.IsFinished && gkGuard < 200)
            {
                if (gkSim.ActiveKeyMoment != null)
                {
                    if (gkSim.ActiveKeyMoment.momentType != MatchMomentType.DefensiveDuel && gkSim.ActiveKeyMoment.momentType != MatchMomentType.ThroughPass)
                        gkBadMoment = true;
                    gkSim.ResolveKeyMoment(0);
                }
                else gkSim.Tick(0.5f, 4f);
                gkGuard++;
            }
            Assert(!gkBadMoment, "[AUDIT] GK MatchSimulator only generates DefensiveDuel (1v1 Saves) and ThroughPass (Distribution) key moments");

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

            // Save & reload v4.0 state (verifying JsonUtility round-trip of custom appearance, squads, personality, investments, social feed)
            ConfigAndSaveService.SaveCareer(save);
            CareerSaveData loadedSave = ConfigAndSaveService.LoadCareer(3);
            Assert(loadedSave != null && loadedSave.appearance != null && loadedSave.appearance.hairStyle == 4 && loadedSave.OwnsItem("gear_speed_boots") && loadedSave.OwnsInvestment("inv_coffee_bar") && loadedSave.clubSquads.Count == 30 && loadedSave.socialFeed.Count >= 1,
                "v4.0 CareerSaveData JSON save/load preserves Custom Character Appearance, 30-club squads, PlayStyles, Investments & Social Feed");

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
            AssertAllClubsElevenStarters(engine, "Manager Mode Transition (Zero Player Ghosts)", expectNoUserAnywhere: true);

            engine.ManagerSetTactic(ManagerTactic.Gegenpress);
            engine.ManagerTrainSquad(ManagerTrainFocus.Attacking);
            Assert(engine.Save.manager.tactic == ManagerTactic.Gegenpress && engine.Save.manager.squadSessionsLeftThisWeek == 0, "Manager tactics & squad training execute cleanly");

            engine.Save.manager.clubBudget = 5000000;
            int teamRatingBefore = engine.Save.GetClubRating(mgrClubId);
            if (engine.Save.manager.transferMarket.Count > 0)
            {
                engine.ManagerSignPlayer(engine.Save.manager.transferMarket[0].id);
                if (engine.Save.manager.transferMarket.Count > 0) engine.ManagerSignPlayer(engine.Save.manager.transferMarket[0].id);
                Assert(engine.Save.GetClubRating(mgrClubId) > teamRatingBefore, "Manager signing player from transfer market boosts Club Rating");
                AssertAllClubsElevenStarters(engine, "Manager Multi-Signings", expectNoUserAnywhere: true);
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

            Debug.Log($"[PitchLegendTests] ALL {passed} v4.1 FULL AUDIT & REGRESSION ASSERTIONS PASSED!");
        }
    }
}
