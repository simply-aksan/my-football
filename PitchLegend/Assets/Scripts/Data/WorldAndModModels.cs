using System;
using System.Collections.Generic;
using UnityEngine;

namespace PitchLegend.Data
{
    [Serializable]
    public class ModConfig
    {
        public float xpMultiplier = 1.0f;
        public float salaryMultiplier = 1.0f;
        public bool unlimitedStamina = false;
        public bool noInjuries = false;
        public bool alwaysStarter = false;
        public bool easyTransferOffers = false;
        public bool boostKeyMomentOdds = false;
        public bool freeShopItems = false;
        public bool forceWorldCupThisSeason = false;
        public int fastSimSpeed = 1;

        public ModConfig Clone()
        {
            return new ModConfig
            {
                xpMultiplier = xpMultiplier,
                salaryMultiplier = salaryMultiplier,
                unlimitedStamina = unlimitedStamina,
                noInjuries = noInjuries,
                alwaysStarter = alwaysStarter,
                easyTransferOffers = easyTransferOffers,
                boostKeyMomentOdds = boostKeyMomentOdds,
                freeShopItems = freeShopItems,
                forceWorldCupThisSeason = forceWorldCupThisSeason,
                fastSimSpeed = fastSimSpeed
            };
        }

        public void Clamp()
        {
            xpMultiplier = Mathf.Clamp(xpMultiplier, 0.5f, 10f);
            salaryMultiplier = Mathf.Clamp(salaryMultiplier, 0.5f, 10f);
            fastSimSpeed = Mathf.Clamp(fastSimSpeed, 1, 4);
        }
    }

    [Serializable]
    public class DivisionConfig
    {
        public int tier;
        public string id;
        public string name;
        public string shortName;
        public int promoteCount;
        public int relegateCount;
        public int continentalSpots;
        public int baseSalaryMin;
        public int baseSalaryMax;
        public int championPrize;
    }

    [Serializable]
    public class ClubConfig
    {
        public string id;
        public string name;
        public string shortName;
        public int divisionTier;
        public int rating;
        public int facilities;
        public string primaryColor;
        public string secondaryColor;
    }

    [Serializable]
    public class ShopItemConfig
    {
        public string id;
        public string name;
        public string description;
        public ShopCategory category;
        public int cost;
        public bool isConsumable;
        public string iconKey;

        public int shootingBonus;
        public int passingBonus;
        public int dribblingBonus;
        public int paceBonus;
        public int physicalBonus;
        public int defendingBonus;

        public float xpBonusPct;
        public float staminaDrainReductionPct;
        public float weeklyStaminaBonus;
        public float keyMomentOddsBonus;
        public int extraTrainingSessions;
        public float sponsorPayoutPct;

        public int fanGrant;
        public float moraleGrant;
        public float coachTrustGrant;
        public float instantStamina;
        public bool clearsInjury;
    }

    [Serializable]
    public class WorldConfig
    {
        public string worldName;
        public string continentalCupName;
        public string nationalCupName = "National FA Cup";
        public List<string> nationalities = new List<string>();
        public List<DivisionConfig> divisions = new List<DivisionConfig>();
        public List<ClubConfig> clubs = new List<ClubConfig>();

        public DivisionConfig GetDivision(int tier)
        {
            for (int i = 0; i < divisions.Count; i++)
            {
                if (divisions[i].tier == tier) return divisions[i];
            }
            return divisions.Count > 0 ? divisions[0] : null;
        }

        public ClubConfig TryGetClub(string clubId)
        {
            if (string.IsNullOrEmpty(clubId)) return null;
            for (int i = 0; i < clubs.Count; i++)
            {
                if (clubs[i].id == clubId) return clubs[i];
            }
            return null;
        }

        public ClubConfig GetClub(string clubId)
        {
            if (string.IsNullOrEmpty(clubId)) return null;
            ClubConfig exact = TryGetClub(clubId);
            if (exact != null) return exact;
            return clubs.Count > 0 ? clubs[0] : null;
        }
    }


    [Serializable]
    public class BusinessInvestmentConfig
    {
        public string id;
        public string name;
        public string description;
        public int cost;
        public int weeklyIncome;
        public int fanGrant;
        public PersonalityType personality;
        public int personalityPoints;
        public string iconKey;
    }

}