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
    public class NationConfig
    {
        public string name;
        public string code;
        public Confederation confederation;
        public int rating = 74;
        public bool isAsean;
    }

    [Serializable]
    public class LeagueConfig
    {
        public string id;
        public string name;
        public string shortName;
        public string country;
        public Confederation confederation;
        public int tier = 1;
        public int legacyTier = 2;
        public float leagueCoefficient = 1.0f;
        public int promoteCount;
        public int relegateCount;
        public string promoteToLeagueId;
        public string relegateToLeagueId;
        public int continentalSpots;
        public int baseSalaryMin;
        public int baseSalaryMax;
        public int championPrize;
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
        public string leagueId;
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
        public int worldVersion = 6;
        public string worldName;
        public string continentalCupName = "UEFA Champions League";
        public string nationalCupName = "Domestic FA Cup";
        public List<string> nationalities = new List<string>();
        public List<NationConfig> nations = new List<NationConfig>();
        public List<LeagueConfig> leagues = new List<LeagueConfig>();
        public List<DivisionConfig> divisions = new List<DivisionConfig>();
        public List<ClubConfig> clubs = new List<ClubConfig>();

        [NonSerialized] private Dictionary<string, ClubConfig> _clubLookup;
        [NonSerialized] private Dictionary<string, LeagueConfig> _leagueLookup;
        [NonSerialized] private Dictionary<string, NationConfig> _nationLookup;

        public void RebuildLookups()
        {
            _clubLookup = new Dictionary<string, ClubConfig>(clubs != null ? clubs.Count : 16);
            if (clubs != null)
            {
                for (int i = 0; i < clubs.Count; i++)
                {
                    if (clubs[i] != null && !string.IsNullOrEmpty(clubs[i].id))
                        _clubLookup[clubs[i].id] = clubs[i];
                }
            }

            _leagueLookup = new Dictionary<string, LeagueConfig>(leagues != null ? leagues.Count : 12);
            if (leagues != null)
            {
                for (int i = 0; i < leagues.Count; i++)
                {
                    if (leagues[i] != null && !string.IsNullOrEmpty(leagues[i].id))
                        _leagueLookup[leagues[i].id] = leagues[i];
                }
            }

            _nationLookup = new Dictionary<string, NationConfig>(nations != null ? nations.Count : 48, StringComparer.OrdinalIgnoreCase);
            if (nations != null)
            {
                for (int i = 0; i < nations.Count; i++)
                {
                    if (nations[i] != null && !string.IsNullOrEmpty(nations[i].name))
                        _nationLookup[nations[i].name] = nations[i];
                }
            }
        }

        private void EnsureLookups()
        {
            if (_clubLookup == null || (_clubLookup.Count != (clubs != null ? clubs.Count : 0)))
                RebuildLookups();
        }

        public DivisionConfig GetDivision(int tier)
        {
            for (int i = 0; i < divisions.Count; i++)
            {
                if (divisions[i].tier == tier) return divisions[i];
            }
            return divisions.Count > 0 ? divisions[0] : null;
        }

        public LeagueConfig TryGetLeague(string leagueId)
        {
            if (string.IsNullOrEmpty(leagueId)) return null;
            EnsureLookups();
            return _leagueLookup != null && _leagueLookup.TryGetValue(leagueId, out LeagueConfig lg) ? lg : null;
        }

        public LeagueConfig GetLeague(string leagueId)
        {
            LeagueConfig exact = TryGetLeague(leagueId);
            if (exact != null) return exact;
            return leagues != null && leagues.Count > 0 ? leagues[0] : null;
        }

        public NationConfig GetNation(string nationName)
        {
            if (!string.IsNullOrEmpty(nationName))
            {
                EnsureLookups();
                if (_nationLookup != null && _nationLookup.TryGetValue(nationName.Trim(), out NationConfig nc))
                    return nc;
            }
            return new NationConfig
            {
                name = string.IsNullOrEmpty(nationName) ? "Indonesia" : nationName,
                code = !string.IsNullOrEmpty(nationName) && nationName.Length >= 3 ? nationName.Substring(0, 3).ToUpperInvariant() : "NAT",
                confederation = Confederation.AFC,
                rating = 72,
                isAsean = nationName == "Indonesia" || nationName == "Thailand" || nationName == "Malaysia" || nationName == "Vietnam"
            };
        }

        public ClubConfig TryGetClub(string clubId)
        {
            if (string.IsNullOrEmpty(clubId)) return null;
            EnsureLookups();
            return _clubLookup != null && _clubLookup.TryGetValue(clubId, out ClubConfig c) ? c : null;
        }

        public ClubConfig GetClub(string clubId)
        {
            if (string.IsNullOrEmpty(clubId)) return null;
            ClubConfig exact = TryGetClub(clubId);
            if (exact != null) return exact;
            return clubs.Count > 0 ? clubs[0] : null;
        }

        public static string GetContinentalCupTitle(Confederation conf)
        {
            switch (conf)
            {
                case Confederation.UEFA: return "UEFA Champions League";
                case Confederation.AFC: return "AFC Champions League Elite";
                case Confederation.Americas: return "Copa Americas Libertadores";
                default: return "CAF Champions League";
            }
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
