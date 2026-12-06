using System;
using System.Collections.Generic;
using UnityEngine;
using PitchLegend.Data;

namespace PitchLegend.Simulation
{
    public partial class CareerEngine
    {        // =====================================================================
        // ECONOMY: SHOP, GEAR, LIFESTYLE, AGENTS & SPONSORS
        // =====================================================================
        public float GetShopXpMultiplier()
        {
            float mult = 1f;
            if (Save == null) return mult;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    mult += _shopCatalog[i].xpBonusPct;
            }
            return mult;
        }

        public float GetShopStaminaDrainDiscount()
        {
            float d = 0f;
            if (Save == null) return d;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    d += _shopCatalog[i].staminaDrainReductionPct;
            }
            return Mathf.Clamp(d, 0f, 0.65f);
        }

        public float GetShopWeeklyStaminaBonus()
        {
            float bonus = 0f;
            if (Save == null) return bonus;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    bonus += _shopCatalog[i].weeklyStaminaBonus;
            }
            return bonus;
        }

        public float GetShopKeyMomentBonus()
        {
            float bonus = 0f;
            if (Save == null) return bonus;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    bonus += _shopCatalog[i].keyMomentOddsBonus;
            }
            return bonus;
        }

        public float GetSponsorPayoutMultiplier()
        {
            if (Save == null) return 1f;
            float mult = 1f + Save.agentTier * 0.15f;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    mult += _shopCatalog[i].sponsorPayoutPct;
            }
            return mult;
        }

        public float GetTotalXpMultiplier()
        {
            if (Save == null) return Mod != null ? Mod.xpMultiplier : 1f;
            return Mod.xpMultiplier * GetShopXpMultiplier() * GetOriginXpMultiplier() * GetPersonalityXpMultiplier();
        }

        public int GetWeeklyTrainingAllowance()
        {
            int slots = 2;
            if (Save == null) return slots;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (!_shopCatalog[i].isConsumable && Save.OwnsItem(_shopCatalog[i].id))
                    slots += _shopCatalog[i].extraTrainingSessions;
            }
            return slots;
        }

        public string BuyShopItem(string itemId)
        {
            if (Save == null) return "No active career.";
            ShopItemConfig item = null;
            for (int i = 0; i < _shopCatalog.Count; i++)
            {
                if (_shopCatalog[i].id == itemId) { item = _shopCatalog[i]; break; }
            }
            if (item == null) return "Item not found.";
            if (!item.isConsumable && Save.OwnsItem(item.id)) return "Already owned!";

            int price = Mod.freeShopItems ? 0 : item.cost;
            if (Save.money < price) return $"Need ${price:N0} (you have ${Save.money:N0}).";

            Save.money -= price;
            if (!item.isConsumable) Save.ownedShopItemIds.Add(item.id);

            if (item.shootingBonus > 0) Save.stats.shooting.level = Mathf.Min(99, Save.stats.shooting.level + item.shootingBonus);
            if (item.passingBonus > 0) Save.stats.passing.level = Mathf.Min(99, Save.stats.passing.level + item.passingBonus);
            if (item.dribblingBonus > 0) Save.stats.dribbling.level = Mathf.Min(99, Save.stats.dribbling.level + item.dribblingBonus);
            if (item.paceBonus > 0) Save.stats.pace.level = Mathf.Min(99, Save.stats.pace.level + item.paceBonus);
            if (item.physicalBonus > 0) Save.stats.physical.level = Mathf.Min(99, Save.stats.physical.level + item.physicalBonus);
            if (item.defendingBonus > 0) Save.stats.defending.level = Mathf.Min(99, Save.stats.defending.level + item.defendingBonus);

            if (item.fanGrant > 0) Save.fans += item.fanGrant;
            if (item.moraleGrant > 0f) Save.morale = Mathf.Clamp(Save.morale + item.moraleGrant, 0f, 100f);
            if (item.coachTrustGrant > 0f) Save.coachTrust = Mathf.Clamp(Save.coachTrust + item.coachTrustGrant, 0f, 100f);
            if (item.instantStamina > 0f) Save.stamina = Mathf.Clamp(Save.stamina + item.instantStamina, 0f, 100f);
            if (item.clearsInjury) Save.injuryWeeksRemaining = 0;
            if (item.extraTrainingSessions > 0) Save.trainingSessionsLeftThisWeek += item.extraTrainingSessions;

            // Shop purchases also shape your Personality (FC-style)
            if (item.category == ShopCategory.Lifestyle) AddPersonalityPoints(PersonalityType.Maverick, 16);
            else if (item.category == ShopCategory.Coaching) AddPersonalityPoints(PersonalityType.Virtuoso, 14);
            else if (item.category == ShopCategory.Medical) AddPersonalityPoints(PersonalityType.Heartbeat, 12);
            else AddPersonalityPoints(PersonalityType.Maverick, 8);

            if (item.shootingBonus > 0 || item.passingBonus > 0 || item.dribblingBonus > 0 ||
                item.paceBonus > 0 || item.physicalBonus > 0 || item.defendingBonus > 0)
            {
                SyncUserInClubSquad();
            }

            SyncUserInClubSquad();
            RefreshSponsorOffers();
            AddNews($"Purchased: {item.name}", item.description);
            return $"Bought {item.name}!";
        }

        public static string GetAgentTitle(int tier)
        {
            switch (tier)
            {
                case 1: return "Regional Agent (+18% Salary & Better Bids)";
                case 2: return "Continental Agent (+38% Salary & Div 1/2 Access)";
                case 3: return "Global Super-Agent (+65% Salary & Top Sponsors)";
                default: return "Self-Represented (No Agent Bonus)";
            }
        }

        public static int GetAgentHireCost(int nextTier)
        {
            switch (nextTier)
            {
                case 1: return 15000;
                case 2: return 85000;
                case 3: return 320000;
                default: return 0;
            }
        }

        public float GetAgentSalaryMultiplier()
        {
            switch (Save != null ? Save.agentTier : 0)
            {
                case 1: return 1.18f;
                case 2: return 1.38f;
                case 3: return 1.65f;
                default: return 1.0f;
            }
        }

        public string HireNextAgent()
        {
            if (Save == null) return "No active career.";
            if (Save.agentTier >= 3) return "You already have a Global Super-Agent!";
            int nextTier = Save.agentTier + 1;
            int cost = Mod.freeShopItems ? 0 : GetAgentHireCost(nextTier);
            if (Save.money < cost) return $"Need ${cost:N0} to hire {GetAgentTitle(nextTier)}.";

            Save.money -= cost;
            Save.agentTier = nextTier;
            RefreshSponsorOffers();
            TryGenerateTransferOffer();
            AddNews($"Hired {GetAgentTitle(nextTier)}", "Your new agent is already negotiating bigger contracts, transfer bids, and sponsor deals!");
            return $"Hired Tier {nextTier} Agent!";
        }

        public void RefreshSponsorOffers()
        {
            if (Save == null) return;
            Save.sponsorOffers.Clear();
            float mult = GetSponsorPayoutMultiplier();
            long fans = Save.fans;

            // Tier 1 (always accessible), Tier 2 (2,500+ fans), Tier 3 (18,000+ fans)
            Save.sponsorOffers.Add(new SponsorDeal
            {
                id = "sp_local",
                brandName = SponsorBrands[_rng.Next(0, 3)],
                tierLabel = "Local Brand",
                weeklyPay = Mathf.RoundToInt(1400 * mult),
                goalBonus = Mathf.RoundToInt(400 * mult),
                weeksRemaining = 12,
                minFansRequired = 0
            });
            Save.sponsorOffers.Add(new SponsorDeal
            {
                id = "sp_national",
                brandName = SponsorBrands[_rng.Next(2, 5)],
                tierLabel = "National Partner",
                weeklyPay = Mathf.RoundToInt((4200 + Math.Min(fans / 10, 4000)) * mult),
                goalBonus = Mathf.RoundToInt(1200 * mult),
                weeksRemaining = 14,
                minFansRequired = 2500
            });
            Save.sponsorOffers.Add(new SponsorDeal
            {
                id = "sp_global",
                brandName = SponsorBrands[_rng.Next(4, SponsorBrands.Length)],
                tierLabel = "Global Icon Deal",
                weeklyPay = Mathf.RoundToInt((14500 + Math.Min(fans / 6, 25000)) * mult),
                goalBonus = Mathf.RoundToInt(3500 * mult),
                weeksRemaining = 18,
                minFansRequired = 18000
            });
        }

        public string SignSponsorDeal(string sponsorId)
        {
            if (Save == null) return "No active career.";
            SponsorDeal found = null;
            for (int i = 0; i < Save.sponsorOffers.Count; i++)
            {
                if (Save.sponsorOffers[i].id == sponsorId) { found = Save.sponsorOffers[i]; break; }
            }
            if (found == null) return "Sponsor offer not found.";
            if (Save.fans < found.minFansRequired && !Mod.freeShopItems)
                return $"Requires {found.minFansRequired:N0} fans (buy Lifestyle assets or score goals to grow fans!).";

            Save.activeSponsor = new SponsorDeal
            {
                id = found.id,
                brandName = found.brandName,
                tierLabel = found.tierLabel,
                weeklyPay = found.weeklyPay,
                goalBonus = found.goalBonus,
                weeksRemaining = found.weeksRemaining,
                minFansRequired = found.minFansRequired
            };
            AddNews($"Signed Sponsor: {found.brandName}", $"${found.weeklyPay:N0}/wk + ${found.goalBonus:N0} per goal for {found.weeksRemaining} weeks!");
            return $"Signed with {found.brandName}!";
        }

        // =====================================================================
        // v7.0 VIP BARBER & STYLE STUDIO UNLOCKS + CAPTAINCY VISUAL CHECK
        // =====================================================================
        public List<BarberStyleItem> GetBarberUnlockCatalog()
        {
            return ConfigAndSaveService.GetBarberUnlockCatalog();
        }

        public BarberStyleItem FindBarberLock(string category, int optionIndex)
        {
            List<BarberStyleItem> list = ConfigAndSaveService.GetBarberUnlockCatalog();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].category == category && list[i].optionIndex == optionIndex)
                    return list[i];
            }
            return null;
        }

        public bool IsBarberStyleUnlocked(string category, int optionIndex)
        {
            BarberStyleItem item = FindBarberLock(category, optionIndex);
            if (item == null) return true; // All standard haircuts, faces, eyes, noses, mouths, beards & basic accessories are 100% FREE!
            if (Save == null) return true; // Unlocked during preview? Lock VIP styles during active career until Fame/Cash unlocked, or allow free preview in Create?
            if (Mod != null && Mod.freeShopItems) return true;
            if (Save.OwnsBarberStyle(item.styleId)) return true;
            if (Save.fans >= item.freeAtFans) return true;
            return false;
        }

        public string UnlockBarberStyle(string styleId)
        {
            if (Save == null) return "No active career.";
            List<BarberStyleItem> list = ConfigAndSaveService.GetBarberUnlockCatalog();
            BarberStyleItem item = null;
            for (int i = 0; i < list.Count; i++)
                if (list[i].styleId == styleId) { item = list[i]; break; }
            if (item == null) return "Style item not found.";
            if (Save.unlockedStyleIds == null) Save.unlockedStyleIds = new List<string>();
            if (Save.OwnsBarberStyle(styleId) || Save.fans >= item.freeAtFans) return $"{item.displayName} is already unlocked!";

            int price = Mod != null && Mod.freeShopItems ? 0 : item.cost;
            if (Save.money < price) return $"Need ${price:N0} (or reach {item.freeAtFans:N0} Fans to unlock free!).";

            Save.money -= price;
            Save.unlockedStyleIds.Add(styleId);
            Save.fans += 1200;
            AddPersonalityPoints(PersonalityType.Maverick, 10);
            AddNews($"VIP Barber Studio: {item.displayName}", $"Unveiled a signature new look! Fans love the swagger (+1,200 Fans).");
            return $"Unlocked {item.displayName}! (+1,200 Fans)";
        }

        public bool IsPlayerCaptainForOutfit(PortraitOutfitMode mode)
        {
            if (Save == null || Save.manager.isActive) return false;
            if (mode == PortraitOutfitMode.NationalTeam)
                return Save.international != null && Save.international.isCaptain;
            if (mode == PortraitOutfitMode.AutoClub)
                return (Save.contract != null && Save.contract.role == SquadRole.Star && Save.coachTrust >= 82f) ||
                       (Save.international != null && Save.international.isCaptain);
            return false;
        }

    }
}