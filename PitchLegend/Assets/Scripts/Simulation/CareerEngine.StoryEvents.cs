using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {
        // =====================================================================
        // v4.0 OPENING SCOUTING SHOWCASE OFFERS (MULTI-LEAGUE, SKILL-DRIVEN)
        // =====================================================================
        public List<OpeningClubOffer> GenerateOpeningClubOffers()
        {
            if (Save == null) return new List<OpeningClubOffer>();
            if (Save.openingOffers == null) Save.openingOffers = new List<OpeningClubOffer>();
            Save.openingOffers.Clear();

            int ovr = Save.GetOverall();
            bool isSoutheastAsian = Save.nationality == "Indonesia" || Save.nationality == "Thailand" || Save.nationality == "Malaysia";

            // 1. Immediate First-Team Starter Offer (Liga 1 Top Club OR Lower European Academy depending on OVR & Nationality)
            ClubConfig c1 = PickOpeningClubByTier(isSoutheastAsian || ovr <= 61 ? 3 : 2, preferLowerRating: !isSoutheastAsian);
            AddOpeningOfferEntry(c1, ovr >= Save.GetClubRating(c1.id) - 1 ? SquadRole.Star : SquadRole.Starter,
                "Guaranteed Starting XI minutes to build rapid match XP and early career confidence.");

            // 2. European Talent Factory (Ajax / Benfica / Dortmund — Elite Facilities Lv.4)
            string[] academyIds = { "c_ajax", "c_benfica", "c_dortmund", "c_aston_villa" };
            ClubConfig c2 = PickSpecificDifferentClub(academyIds, c1.id);
            SquadRole r2 = ovr >= Save.GetClubRating(c2.id) - 3 ? SquadRole.Starter : SquadRole.Rotation;
            AddOpeningOfferEntry(c2, r2,
                "Renowned European talent developer (Lv.4 Facilities) — fast attribute growth & Continental scouts.");

            // 3. European Challengers Heavyweight (AC Milan / Juventus / Napoli / Leverkusen / Tottenham / Newcastle)
            string[] challengerIds = { "c_ac_milan", "c_juventus", "c_napoli", "c_leverkusen", "c_tottenham", "c_newcastle" };
            ClubConfig c3 = PickSpecificDifferentClub(challengerIds, c1.id, c2.id);
            SquadRole r3 = ovr >= Save.GetClubRating(c3.id) - 2 ? SquadRole.Starter : SquadRole.Rotation;
            AddOpeningOfferEntry(c3, r3,
                "High-pressure European Challenger pushing for promotion into the Super Elite.");

            // 4. Super Elite Giant Audition (Chelsea / Barcelona / PSG / Arsenal / Liverpool / Real Madrid)
            string[] eliteIds = ovr >= 66
                ? new[] { "c_real_madrid", "c_barcelona", "c_liverpool", "c_arsenal", "c_psg", "c_chelsea" }
                : new[] { "c_chelsea", "c_psg", "c_atletico", "c_barcelona", "c_arsenal" };
            ClubConfig c4 = PickSpecificDifferentClub(eliteIds, c1.id, c2.id, c3.id);
            SquadRole r4 = ovr >= 72 ? SquadRole.Rotation : SquadRole.Youth;
            AddOpeningOfferEntry(c4, r4,
                "World-class Lv.5 facilities & massive wages, but you start behind an 85+ OVR superstar rival!");

            return Save.openingOffers;
        }

        private ClubConfig PickOpeningClubByTier(int tier, bool preferLowerRating)
        {
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
                if (World.clubs[i].divisionTier == tier) pool.Add(World.clubs[i]);
            if (pool.Count == 0) return World.clubs[World.clubs.Count - 1];
            if (preferLowerRating)
                pool.Sort((a, b) => a.rating.CompareTo(b.rating));
            int limit = preferLowerRating ? Mathf.Min(4, pool.Count) : pool.Count;
            return pool[_rng.Next(limit)];
        }

        private ClubConfig PickSpecificDifferentClub(string[] candidateIds, string ex1 = "", string ex2 = "", string ex3 = "")
        {
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < candidateIds.Length; i++)
            {
                string cid = candidateIds[i];
                if (cid == ex1 || cid == ex2 || cid == ex3) continue;
                ClubConfig c = World.GetClub(cid);
                if (c != null && c.id == cid) pool.Add(c);
            }
            if (pool.Count > 0) return pool[_rng.Next(pool.Count)];
            return PickRandomOpponentClub(ex1);
        }

        private void AddOpeningOfferEntry(ClubConfig club, SquadRole role, string summary)
        {
            int tier = Save.GetClubTier(club.id);
            DivisionConfig div = World.GetDivision(tier);
            int clubRating = Save.GetClubRating(club.id);
            int ovr = Save.GetOverall();

            float roleFactor = role == SquadRole.Star ? 0.55f : (role == SquadRole.Starter ? 0.38f : (role == SquadRole.Rotation ? 0.22f : 0.12f));
            float ovrFactor = Mathf.Clamp01((ovr - 52f) / 36f);
            int baseSal = div != null ? Mathf.RoundToInt(Mathf.Lerp(div.baseSalaryMin, div.baseSalaryMax, Mathf.Clamp01(roleFactor * 0.5f + ovrFactor * 0.5f))) : 4000;
            int signBonus = tier == 1 ? _rng.Next(22000, 38000) : (tier == 2 ? _rng.Next(10000, 20000) : _rng.Next(3500, 8000));

            int rivalOvr = clubRating;
            List<SquadMember> sq = GetClubSquad(club.id);
            for (int i = 0; i < sq.Count; i++)
            {
                if (!sq[i].isUser && sq[i].position == Save.position)
                {
                    rivalOvr = Mathf.Max(rivalOvr - 4, sq[i].DynamicOverall);
                    break;
                }
            }

            Save.openingOffers.Add(new OpeningClubOffer
            {
                offerId = "open_" + club.id,
                clubId = club.id,
                clubName = club.name,
                divisionTier = tier,
                leagueName = div != null ? div.name : $"Division {tier}",
                clubRating = clubRating,
                facilities = Save.GetClubFacilities(club.id, club.facilities),
                promisedRole = role,
                weeklySalary = baseSal,
                goalBonus = Mathf.Max(400, baseSal / 5),
                signingBonus = signBonus,
                rivalOverall = rivalOvr,
                pitchSummary = summary
            });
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

            Save.contract = new ContractData
            {
                clubId = chosen.clubId,
                weeklySalary = chosen.weeklySalary,
                goalBonus = chosen.goalBonus,
                weeksRemaining = 36,
                role = chosen.promisedRole
            };
            Save.money += chosen.signingBonus;
            Save.coachTrust = chosen.promisedRole >= SquadRole.Starter ? 62f : (chosen.promisedRole == SquadRole.Rotation ? 48f : 36f);
            Save.awaitingOpeningClubChoice = false;
            Save.currentMatchObjectives.Clear();

            // Re-seed National Cup QF for the selected club if Week 1 hasn't been played yet
            for (int i = Save.fixtures.Count - 1; i >= 0; i--)
            {
                if (Save.fixtures[i].competition == CompetitionType.NationalCupQF && !Save.fixtures[i].played)
                    Save.fixtures.RemoveAt(i);
            }
            SeedNationalCupQuarterFinal();

            SyncUserInClubSquad();
            FindOrCreateUserScorerEntry(chosen.divisionTier);

            ClubConfig club = World.GetClub(chosen.clubId);
            AddNews($"SIGNED FOR {chosen.clubName.ToUpperInvariant()}!",
                $"{Save.playerName} (Age {Save.age}, OVR {Save.GetOverall()}) rejected other suitors to join {chosen.clubName} in {chosen.leagueName} (+${chosen.signingBonus:N0} signing bonus)!");
            AddSocialPost("@FabrizioPitch", "Fabrizio Pitch", "OFFICIAL", club != null ? club.primaryColor : "#10B981",
                $"OFFICIAL & CONFIRMED: {Save.playerName} ({Save.nationality}, {Save.position}) signs for {chosen.clubName} on ${chosen.weeklySalary:N0}/wk as {chosen.promisedRole}! Exciting chapter ahead. #HereWeGo",
                _rng.Next(3800, 24000), "evt_contract_signing");

            Save.openingOffers.Clear();
            return $"Signed with {chosen.clubName}! (+${chosen.signingBonus:N0} bonus)";
        }

        // =====================================================================
        // v4.0 DYNAMIC IMMERSIVE POPUP DRAMA ENGINE (MONEY + FAME + SKILL + TRUST)
        // =====================================================================
        public void TryTriggerDynamicStoryPopup(MatchOutcome lastMatch = null)
        {
            if (Save == null || Save.manager.isActive || Save.isRetired || Save.seasonEndedWaitingSummary) return;
            if (Save.awaitingOpeningClubChoice) return;
            if (Save.pendingPopupEvent != null && Save.pendingPopupEvent.active) return;

            // High-drama trigger cadence: ~52% chance weekly or guaranteed on major match moments
            bool dramaticMatch = lastMatch != null && (lastMatch.userGoals >= 2 || lastMatch.isRivalryMatch || lastMatch.userRating <= 5.9f);
            if (!dramaticMatch && _rng.NextDouble() > 0.50) return;

            int ovr = Save.GetOverall();
            long cash = Save.money;
            long fame = Save.fans;
            float trust = Save.coachTrust;
            float hp = Save.stamina;
            ClubConfig myClub = GetUserClub();
            string clubName = myClub != null ? myClub.name : "your club";
            string ctxLine = $"OVR {ovr}  •  FAME {FormatNum(fame)}  •  BANK ${FormatNum(cash)}";

            List<CareerStoryEvent> candidates = new List<CareerStoryEvent>();

            // 1. FC 27 Sports Science Reinjury Overload Alert (Triggered by low Stamina < 52)
            if (!Mod.unlimitedStamina && hp < 52f)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_reinjury",
                    categoryTag = "SPORTS SCIENCE ALERT",
                    triggerContext = $"FITNESS {Mathf.RoundToInt(hp)}% (HIGH REINJURY RISK)  •  {ctxLine}",
                    artKey = "evt_injury_medical",
                    headline = "Medical Staff Flag Hamstring Overload!",
                    narrative = $"Head physios at {clubName} show red biometric scans on your legs. Playing full intensity without recovery risks a multi-week tear.",
                    optionLabels = new[] { "Book Private Cryo & Physio (-$4,500)", "Taper Load & Follow Club Protocol", "Ignore Scans — Train Extra Shooting!" },
                    optionSubtitles = new[] { "+38% HP Instantly • +12 Virtuoso • Zero Injury Risk", "+22% HP • +6 Manager Trust • +14 Heartbeat", "+45 Shooting XP • +22 Maverick • 30% Knock Risk!" },
                    optionCosts = new[] { 4500, 0, 0 },
                    active = true
                });
            }

            // 2. Secret Rival Sporting Director Call (Triggered by High Skill OVR >= 64 or Hot Goal Form)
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
                        targetClubId = suitor.id,
                        headline = $"Late-Night Call from {suitor.name}!",
                        narrative = $"{suitor.name}'s Sporting Director calls your private phone directly: \"Keep this quiet — we want to bring you to {suitor.name} immediately.\"",
                        optionLabels = new[] { $"Open Secret Talks with {suitor.shortName}", $"Leak Interest to Demand Raise at {myClub?.shortName}", "Hang Up & Pledge Loyalty to Current Club" },
                        optionSubtitles = new[] { $"Instant Official Bid from {suitor.name}! • +20 Maverick • -5 Trust", "+$2,200/wk Contract Raise Now • +18 Virtuoso • -4 Trust", "+12 Manager Trust • +2,200 Fans • +26 Heartbeat" },
                        active = true
                    });
                }
            }

            // 3. Celebrity VIP Gala & Supercar Night (Triggered by High Fame >= 3,500 OR High Wealth >= $45,000)
            if (fame >= 3500 || cash >= 45000)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_vip_gala",
                    categoryTag = "CELEBRITY & FAME LIFESTYLE",
                    triggerContext = ctxLine,
                    artKey = "evt_luxury_gala",
                    headline = "A-List Red Carpet Gala Invitation",
                    narrative = $"Your growing fame ({FormatNum(fame)} fans) earned a VIP invite to a luxury brand gala 48 hours before {clubName}'s next match. Paparazzi will be everywhere.",
                    optionLabels = new[] { "Arrive in Designer Style (+$12,000 Fee)", "Make Brief Appearance & Study Match Tape", "Turn Invite into Teammates Charity Auction" },
                    optionSubtitles = new[] { "+$12,000 • +3,200 Fans • +26 Maverick • -8 HP & -5 Trust", "+$5,000 • +1,100 Fans • +22 Virtuoso", "+2,400 Fans • +9 Manager Trust • +26 Heartbeat" },
                    active = true
                });
            }

            // 4. Dressing Room Position Rival Showdown (Triggered when fighting for Starter spot or mid Trust)
            SquadMember rival = GetUserPositionRival();
            if (rival != null && (!IsUserStarter() || trust < 62f))
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_rival_clash",
                    categoryTag = "LOCKER ROOM DRAMA",
                    triggerContext = $"TRUST {Mathf.RoundToInt(trust)}%  •  RIVAL: {rival.name.ToUpperInvariant()} (OVR {rival.DynamicOverall})",
                    artKey = "evt_locker_drama",
                    headline = $"Sparks Fly with {rival.name}!",
                    narrative = $"During tactical walkthroughs, {Save.position} rival {rival.name} questions whether you're ready to lead {clubName}'s line in crunch matches.",
                    optionLabels = new[] { "Challenge Him to 1v1 Finishing Showdown", "Present Tactical Data to Head Coach", "Defuse Tension & Rally the Dressing Room" },
                    optionSubtitles = new[] { "Win Duel: +14 Trust & +40 Shooting XP • +24 Maverick", "+11 Manager Trust • +35 Passing/Drib XP • +22 Virtuoso", "+10 Squad Morale • +8 Trust • +26 Heartbeat" },
                    active = true
                });
            }

            // 5. Wealthy Player Angel Venture Pitch (Triggered when Money >= $75,000)
            if (cash >= 75000)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_wealth_pitch",
                    categoryTag = "HIGH-NET-WORTH VENTURE",
                    triggerContext = ctxLine,
                    artKey = "evt_agent_office",
                    headline = "Exclusive Sports-Tech Equity Pitch",
                    narrative = $"With ${cash:N0} in the bank, your financial advisor brings an exclusive pre-IPO angel allocation in a wearable AI boot sensor startup.",
                    optionLabels = new[] { "Invest $35,000 for Fast Flip Payout", "Co-Design Pro Analytics Firmware (-$20K)", "Host Free Hometown Youth Clinic ($0)" },
                    optionSubtitles = new[] { "72% Chance of +$75,000 Return! • +25 Maverick", "+2 Pace & +2 Passing Permanently! • +26 Virtuoso", "+3,800 Hometown Fans • +10 Morale • +28 Heartbeat" },
                    optionCosts = new[] { 35000, 20000, 0 },
                    active = true
                });
            }

            // 6. Ultras Curva Flare Night / Live Press Spotlight (Always eligible fallback drama)
            if (fame >= 1500 || dramaticMatch)
            {
                candidates.Add(new CareerStoryEvent
                {
                    id = "pop_ultras_oath",
                    categoryTag = "STADIUM ULTRAS",
                    triggerContext = ctxLine,
                    artKey = "evt_fan_ultras",
                    headline = $"{clubName} Ultras Chant Your Name!",
                    narrative = $"Hundreds of ultras light emerald flares outside the stadium gates, unveiling a banner of you and asking for a promise ahead of the next clash.",
                    optionLabels = new[] { "\"Watch Me Score Next Match!\"", "\"We'll Outsmart Every Opponent\"", "Stay an Hour Signing Every Shirt" },
                    optionSubtitles = new[] { "+2,600 Fans • +35 Shooting XP • +24 Maverick", "+35 Passing XP • +6 Trust • +22 Virtuoso", "+3,200 Fans • +10 Morale • +26 Heartbeat" },
                    active = true
                });
            }

            candidates.Add(new CareerStoryEvent
            {
                id = "pop_press_grill",
                categoryTag = "LIVE BROADCAST PRESS",
                triggerContext = ctxLine,
                artKey = "evt_press_conference",
                headline = "National TV Pundits Put You on the Spot",
                narrative = $"On live post-match broadcast, a former legend asks if you have the mentality to reach Ballon d'Or & World Cup greatness.",
                optionLabels = new[] { "\"I'm Aiming to Be #1 in the World\"", "\"Every Week I Upgrade My Game\"", "\"Club Trophies Come Before My Ego\"" },
                optionSubtitles = new[] { "+2,000 Fans • +$4,000 Media Fee • +24 Maverick", "+30 All-Round XP • +5 Trust • +24 Virtuoso", "+10 Manager Trust • +8 Morale • +25 Heartbeat" },
                active = true
            });

            Save.pendingPopupEvent = candidates[_rng.Next(candidates.Count)];
        }

        private ClubConfig PickAmbitiousSuitorClub(int userOvr)
        {
            int targetTier = userOvr >= 74 ? 1 : (userOvr >= 63 ? 2 : 2);
            List<ClubConfig> pool = new List<ClubConfig>();
            for (int i = 0; i < World.clubs.Count; i++)
            {
                ClubConfig c = World.clubs[i];
                if (c.id == Save.contract.clubId) continue;
                int t = Save.GetClubTier(c.id);
                if (t == targetTier || (userOvr >= 68 && t == 1)) pool.Add(c);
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

            // Enforce strict cash validation so paid choices cannot be exploited at $0 balance!
            int requiredCost = (!Mod.freeShopItems && ev.optionCosts != null && idx < ev.optionCosts.Length) ? ev.optionCosts[idx] : 0;
            if (requiredCost > 0 && Save.money < requiredCost)
            {
                return $"Insufficient funds! Need ${requiredCost:N0} (you have ${Save.money:N0}).";
            }

            ev.active = false;
            string resultMsg = "Decision recorded!";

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
            else
            {
                // Generic Ultras / Press Conference resolution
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
            SyncUserInClubSquad();
            return resultMsg;
        }

        private void InjectDirectClubOffer(ClubConfig target, float wageBoost)
        {
            if (target == null || HasOfferFrom(target.id)) return;
            int tier = Save.GetClubTier(target.id);
            DivisionConfig div = World.GetDivision(tier);
            int cRating = Save.GetClubRating(target.id);
            int curOvr = Save.GetOverall();
            float ratio = Mathf.Clamp01((curOvr - 50f) / 42f);
            int salary = Mathf.Max(div.baseSalaryMin, Mathf.RoundToInt(Mathf.Lerp(div.baseSalaryMin, div.baseSalaryMax, ratio) * GetAgentSalaryMultiplier() * wageBoost));

            Save.transferOffers.Insert(0, new TransferOffer
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 8),
                clubId = target.id,
                clubName = target.name,
                divisionTier = tier,
                clubRating = cRating,
                weeklySalary = salary,
                goalBonus = Mathf.Max(600, salary / 4),
                contractWeeks = 36,
                promisedRole = curOvr >= cRating - 2 ? SquadRole.Starter : SquadRole.Rotation,
                expiresWeek = Mathf.Min(20, Save.currentWeek + 5)
            });
        }

        // =====================================================================
        // FC 27 TRANSFER ROOM COUNTER-NEGOTIATION ENGINE
        // =====================================================================
        public string NegotiateTransferRoomOffer(string offerId, int demandStyle)
        {
            // demandStyle: 0 = Safe (+12% wage + signing bonus), 1 = Assertive (+24% wage), 2 = Hardball (+40% wage, risk of walkout!)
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

        private static string FormatNum(long n)
        {
            if (n >= 1000000) return $"{n / 1000000f:0.0}M";
            if (n >= 1000) return $"{n / 1000f:0.0}K";
            return n.ToString();
        }
    }
}
