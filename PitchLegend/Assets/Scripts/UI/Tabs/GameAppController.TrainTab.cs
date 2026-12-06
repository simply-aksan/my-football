using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PitchLegend.Data;
using PitchLegend.Simulation;
using PitchLegend.UI.Views;

namespace PitchLegend.UI
{
    public partial class GameAppController : MonoBehaviour
    {        // =====================================================================
        // TRAIN: ILLUSTRATED TRAINING BANNER + HEXAGON RADAR + AIRY 2x3 GRID
        // =====================================================================
        private void BuildEditorialTrainTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            int fac = s.GetClubFacilities(s.contract.clubId, club != null ? club.facilities : 1);
            int maxSlots = _engine.GetWeeklyTrainingAllowance();

            // #3 Editorial Broadcast Header
            UIStyle.CreateEditorialPageHeader(content, "Pro Performance", "TRAINING", $"{s.trainingSessionsLeftThisWeek}/{maxSlots} READY");

            // Illustrated Training Pitch Hero Stage + Glowing Drill Counter
            Transform hero = UIStyle.CreateIllustratedCard("TrainBanner", content, "bg_training_pitch", out _, pad: 22, spacing: 8f, scrimAlpha: 0.66f);
            RectTransform tHdr = UIStyle.CreateHorizontalRow("THdr", hero, 14f, false);
            RectTransform tLeft = UIStyle.CreateRect("TLeft", tHdr);
            tLeft.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup tlv = tLeft.gameObject.AddComponent<VerticalLayoutGroup>();
            tlv.spacing = 6f;
            tlv.childControlWidth = true;
            tlv.childControlHeight = true;
            tlv.childForceExpandHeight = false;
            UIStyle.CreateEyebrow(tLeft, "PRO TRAINING GROUND", UIStyle.AccentCyanFocus);
            UIStyle.CreateText("TTitle", tLeft, $"{s.trainingSessionsLeftThisWeek} / {maxSlots} SESSIONS READY", 28, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, dropShadow: true, outline: true);
            UIStyle.CreateText("Sub", tLeft, $"XP x{_engine.GetTotalXpMultiplier():0.00}  •  Facilities Lv.{fac}/5  •  Cost: {(_mod.unlimitedStamina ? "0 HP" : $"{Mathf.RoundToInt(18f * (1f - _engine.GetShopStaminaDrainDiscount() * 0.5f))} HP")}", 16, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true, dropShadow: true);
            UIStyle.CreateOvrShield("TrOvr", tHdr, s.GetOverall(), "OVR", 74f, 84f);

            // Live Hexagon 6-Attribute Radar Chart
            RadarChartGraphic.BuildWidget(content, s.stats, height: 286f);

            // Rarity-Accented 2x3 Attribute Drill Game Tiles!
            UIStyle.CreateBroadcastSectionHeader(content, "ATTRIBUTE TRAINING DRILLS", UIStyle.AccentEmerald);
            TrainingType[] drills = { TrainingType.Shooting, TrainingType.Passing, TrainingType.Dribbling, TrainingType.Pace, TrainingType.Physical, TrainingType.Defending };
            string[] drillArtKeys = { "drill_shooting", "drill_passing", "drill_dribbling", "drill_pace", "drill_physical", "drill_defending" };
            Color[] drillAccents = { UIStyle.AccentGold, UIStyle.AccentCyanFocus, UIStyle.AccentEmerald, UIStyle.Hex("#FB923C"), UIStyle.AccentPurple, UIStyle.AccentSky };
            for (int r = 0; r < 3; r++)
            {
                RectTransform row = UIStyle.CreateHorizontalRow($"TRow_{r}", content, 12f);
                for (int c = 0; c < 2; c++)
                {
                    int idx = r * 2 + c;
                    TrainingType drill = drills[idx];
                    Color accent = drillAccents[idx];
                    AttributeValue attr = s.stats.GetByTraining(drill);

                    UIStyle.CreateRarityCard($"Drill_{drill}", row, accent, out _, 18, 10f);
                    Transform card = row.Find($"Drill_{drill}");
                    LayoutElement cardLe = UIStyle.EnsureLayoutElement(card);
                    cardLe.minWidth = 0f; cardLe.preferredWidth = 0f; cardLe.flexibleWidth = 1f;

                    RectTransform top = UIStyle.CreateHorizontalRow("Top", card, 10f, false);
                    UIStyle.CreateArtThumbnail("DrillIc", top, drillArtKeys[idx], 56f, accent);
                    Text nt = UIStyle.CreateEyebrow(top, drill.ToString(), accent);
                    nt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    UIStyle.CreateText("Lv", top, attr.level.ToString(), 36, attr.level >= 80 ? UIStyle.AccentGold : Color.white, TextAnchor.MiddleRight, FontStyle.Bold, useMono: true, dropShadow: true, outline: true);

                    UIStyle.CreateProgressBar("Bar", card, attr.NormalizedProgress(), accent, 12f);

                    Button btn = s.trainingSessionsLeftThisWeek > 0
                        ? UIStyle.CreatePrimaryButton("Btn", card, "TRAIN DRILL", () =>
                        {
                            UISoundFX.PlayConfirm();
                            string res = _engine.PerformTraining(drill);
                            ConfigAndSaveService.SaveCareer(_engine.Save);
                            ShowToast(res);
                            RefreshCareerHub();
                        }, 58f)
                        : UIStyle.CreateSecondaryButton("Btn", card, "DONE", null, 58f);
                    btn.interactable = s.trainingSessionsLeftThisWeek > 0;
                }
            }

            // Clean Recovery Strip
            UIStyle.CreateCard("RestCard", content, out _, 20, 10f);
            Transform rc = content.Find("RestCard");
            RectTransform rr = UIStyle.CreateHorizontalRow("RR", rc, 14f, false);
            UIStyle.CreateArtThumbnail("PhysIc", rr, "drill_physio", 74f, UIStyle.AccentEmerald);
            RectTransform rCol = UIStyle.CreateRect("RCol", rr);
            rCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup rv = rCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rv.spacing = 4f;
            UIStyle.CreateEyebrow(rCol, "RECOVERY", UIStyle.AccentEmerald);
            UIStyle.CreateText("RT", rCol, "Physio & Rest Session", 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("RD", rCol, "+34% HP, +5 Morale, reduces injury by 1 week.", 17, UIStyle.TextSecondary);

            Button restBtn = UIStyle.CreateSecondaryButton("RestBtn", rr, "REST", () =>
            {
                string res = _engine.PerformTraining(TrainingType.RestRecovery);
                ConfigAndSaveService.SaveCareer(_engine.Save);
                ShowToast(res);
                RefreshCareerHub();
            }, 64f, iconKey: "bolt");
            restBtn.GetComponent<LayoutElement>().minWidth = 175f;
            restBtn.interactable = s.trainingSessionsLeftThisWeek > 0;

            // Personality Profile Card (Maverick / Virtuoso / Heartbeat)
            UIStyle.CreateCard("PersCard", content, out _, 20, 10f);
            Transform pc = content.Find("PersCard");
            PersonalityProfile pp = s.personality ?? new PersonalityProfile();
            UIStyle.CreateEyebrow(pc, $"PLAYER PERSONALITY  •  {pp.GetDominant().ToString().ToUpperInvariant()} LV.{pp.GetDominantLevel()}", UIStyle.AccentGold);
            UIStyle.CreateText("Perk", pc, _engine.GetPersonalityBonusSummary(), 17, UIStyle.AccentEmerald, TextAnchor.MiddleLeft, FontStyle.Bold);
            float pTot = pp.TotalPoints;
            AddEditorialMetricBar(pc, "star", "Maverick (Flair, Shots & Lifestyle)", $"{pp.maverick} pts ({Mathf.RoundToInt(pp.maverick * 100f / pTot)}%)", pp.maverick / pTot, UIStyle.AccentGold);
            AddEditorialMetricBar(pc, "bolt", "Virtuoso (Vision, Craft & Analytics)", $"{pp.virtuoso} pts ({Mathf.RoundToInt(pp.virtuoso * 100f / pTot)}%)", pp.virtuoso / pTot, UIStyle.AccentSky);
            AddEditorialMetricBar(pc, "heart", "Heartbeat (Teamwork, Defense & Club)", $"{pp.heartbeat} pts ({Mathf.RoundToInt(pp.heartbeat * 100f / pTot)}%)", pp.heartbeat / pTot, UIStyle.AccentEmerald);

            // PlayStyles & PlayStyles+ Manager Card
            UIStyle.CreateCard("PSCard", content, out _, 20, 10f);
            Transform psc = content.Find("PSCard");
            int eqCount = s.equippedPlayStyles != null ? s.equippedPlayStyles.Count : 0;
            UIStyle.CreateEyebrow(psc, $"PLAYSTYLES & PLAYSTYLES+  ({eqCount}/3 EQUIPPED)", UIStyle.AccentGold);
            UIStyle.CreateText("PSHint", psc, "Equip up to 3 unlocked traits to actively boost Live 2D Match Key Moments.", 16, UIStyle.TextSecondary);

            List<PlayStyleDefinition> defs = _engine.GetPlayStyleDefinitions();
            for (int i = 0; i < defs.Count; i++)
            {
                PlayStyleDefinition def = defs[i];
                PlayStyleId psId = def.id;
                PlayStyleRank rank = _engine.GetPlayStyleRank(psId);
                bool equipped = s.HasEquippedPlayStyle(psId);
                if (i > 0) UIStyle.CreateDivider(psc, 2f);

                RectTransform psRow = UIStyle.CreateHorizontalRow($"PS_{psId}", psc, 12f, false);

                // Authentic FC Hexagonal PlayStyle / Gold PlayStyle+ Game Badge!
                Sprite hexSp = UIStyle.LoadUISprite(rank == PlayStyleRank.Plus ? "hex_playstyle_plus" : "hex_playstyle_base");
                Image hexImg = UIStyle.CreatePanel("HexBadge", psRow, rank == PlayStyleRank.Locked ? new Color(1f, 1f, 1f, 0.28f) : Color.white, false);
                if (hexSp != null) hexImg.sprite = hexSp;
                LayoutElement hexLe = hexImg.gameObject.AddComponent<LayoutElement>();
                hexLe.minWidth = 64f; hexLe.preferredWidth = 64f; hexLe.minHeight = 64f; hexLe.preferredHeight = 64f;
                string badgeCode = rank == PlayStyleRank.Plus ? $"{def.shortCode}+" : def.shortCode;
                Text hexTxt = UIStyle.CreateText("HC", hexImg.transform, badgeCode, 15, rank == PlayStyleRank.Plus ? UIStyle.AccentGold : UIStyle.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true, dropShadow: true);
                UIStyle.StretchFill(hexTxt.rectTransform);

                RectTransform psCol = UIStyle.CreateRect("Col", psRow);
                psCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup psv = psCol.gameObject.AddComponent<VerticalLayoutGroup>();
                psv.spacing = 3f;

                string title = rank == PlayStyleRank.Plus ? $"{def.plusName}  ★ PLAYSTYLE+" : def.name;
                Color titleCol = rank == PlayStyleRank.Plus ? UIStyle.AccentGold : (rank == PlayStyleRank.Base ? UIStyle.TextPrimary : UIStyle.TextMuted);
                UIStyle.CreateText("PN", psCol, title, 19, titleCol, TextAnchor.MiddleLeft, FontStyle.Bold);
                string reqLine = rank == PlayStyleRank.Locked
                    ? $"Unlock: {def.requiredStat} {def.baseStatThreshold}+ & {def.personality} {def.basePersonalityReq}+"
                    : (rank == PlayStyleRank.Base
                        ? $"{def.description}  (PlayStyle+: {def.requiredStat} {def.plusStatThreshold}+ & {def.personality} {def.plusPersonalityReq}+)"
                        : def.description);
                UIStyle.CreateText("PD", psCol, reqLine, 15, UIStyle.TextSecondary);

                Button psBtn;
                if (rank == PlayStyleRank.Locked)
                {
                    psBtn = UIStyle.CreateGhostButton("Lock", psRow, "LOCKED", UIStyle.TextMuted, null, 52f);
                    psBtn.interactable = false;
                }
                else if (equipped)
                {
                    psBtn = rank == PlayStyleRank.Plus
                        ? UIStyle.CreatePrestigeButton("EqP", psRow, "ACTIVE+", () => { ShowToast(_engine.ToggleEquipPlayStyle(psId)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 54f)
                        : UIStyle.CreatePrimaryButton("Eq", psRow, "ACTIVE", () => { ShowToast(_engine.ToggleEquipPlayStyle(psId)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 54f);
                }
                else
                {
                    psBtn = UIStyle.CreateSecondaryButton("UnEq", psRow, "EQUIP", () => { ShowToast(_engine.ToggleEquipPlayStyle(psId)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 54f);
                }
                psBtn.GetComponent<LayoutElement>().minWidth = 138f;
                psBtn.GetComponent<LayoutElement>().preferredWidth = 138f;
            }
        }


        // =====================================================================
        // MANAGER TACTICS & TRANSFER MARKET TABS
        // =====================================================================
        private void BuildManagerTacticsTab(Transform content, CareerSaveData s)
        {
            ClubConfig club = _engine.GetUserClub();
            int fac = s.GetClubFacilities(s.manager.clubId, club != null ? club.facilities : 1);

            Transform hero = UIStyle.CreateIllustratedCard("MgrHero", content, "km_touchline", out _, pad: 22, spacing: 6f, scrimAlpha: 0.68f);
            UIStyle.CreateEyebrow(hero, "HEAD COACH TACTICAL BOARD", UIStyle.AccentPurple);
            UIStyle.CreateSectionTitle(hero, $"{club?.name}  •  {s.manager.tactic}");
            UIStyle.CreateText("Sub", hero, $"Facilities Lv.{fac}/5  •  Squad Sessions Left: {s.manager.squadSessionsLeftThisWeek}", 17, UIStyle.TextSecondary, useMono: true);

            UIStyle.CreateCard("TacCard", content, out _, 20, 12f);
            Transform tc = content.Find("TacCard");
            UIStyle.CreateEyebrow(tc, "MATCH MENTALITY");
            RectTransform tRow1 = UIStyle.CreateHorizontalRow("TR1", tc, 10f);
            RectTransform tRow2 = UIStyle.CreateHorizontalRow("TR2", tc, 10f);
            ManagerTactic[] tacs = { ManagerTactic.Balanced, ManagerTactic.Gegenpress, ManagerTactic.FastCounter, ManagerTactic.LowBlock };
            for (int i = 0; i < tacs.Length; i++)
            {
                ManagerTactic mt = tacs[i];
                bool sel = s.manager.tactic == mt;
                if (sel) UIStyle.CreatePrimaryButton($"T_{mt}", i < 2 ? tRow1 : tRow2, mt.ToString(), () => { ShowToast(_engine.ManagerSetTactic(mt)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 62f);
                else UIStyle.CreateSecondaryButton($"T_{mt}", i < 2 ? tRow1 : tRow2, mt.ToString(), () => { ShowToast(_engine.ManagerSetTactic(mt)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 62f);
            }

            UIStyle.CreateDivider(tc);
            UIStyle.CreateEyebrow(tc, $"WEEKLY SQUAD DRILL ({s.manager.squadSessionsLeftThisWeek} LEFT)");
            RectTransform sRow1 = UIStyle.CreateHorizontalRow("SR1", tc, 10f);
            RectTransform sRow2 = UIStyle.CreateHorizontalRow("SR2", tc, 10f);
            ManagerTrainFocus[] foci = { ManagerTrainFocus.Attacking, ManagerTrainFocus.Defensive, ManagerTrainFocus.Fitness, ManagerTrainFocus.YouthAcademy };
            for (int i = 0; i < foci.Length; i++)
            {
                ManagerTrainFocus f = foci[i];
                Button b = UIStyle.CreateSecondaryButton($"F_{f}", i < 2 ? sRow1 : sRow2, f.ToString(), () => { ShowToast(_engine.ManagerTrainSquad(f)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 60f);
                b.interactable = s.manager.squadSessionsLeftThisWeek > 0;
            }

            UIStyle.CreateCard("FacCard", content, out _, 20, 12f);
            Transform fc = content.Find("FacCard");
            UIStyle.CreateEyebrow(fc, "CLUB INFRASTRUCTURE & OWNERSHIP", UIStyle.AccentGold);
            UIStyle.CreateText("FInfo", fc, $"Club Budget: ${s.manager.clubBudget:N0}  •  Personal Fortune: ${s.money:N0}", 18, UIStyle.TextSecondary, useMono: true);
            int facCost = _mod.freeShopItems ? 0 : fac * 450000;
            Button upFac = UIStyle.CreatePrimaryButton("UpFac", fc, fac >= 5 ? "MAX FACILITIES (LV.5)" : $"UPGRADE FACILITIES (${FormatCompactNumber(facCost)})", () =>
            {
                ShowToast(_engine.ManagerUpgradeFacilities()); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub();
            }, 66f);
            upFac.interactable = fac < 5;

            RectTransform invRow = UIStyle.CreateHorizontalRow("InvRow", fc, 10f);
            UIStyle.CreateSecondaryButton("InjectBtn", invRow, "Inject $250K Personal", () => { ShowToast(_engine.ManagerInjectPersonalFunds(250000)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 60f);
            if (!s.manager.ownsClub)
                UIStyle.CreatePrestigeButton("BuyClubBtn", invRow, "Buy Club ($2M)", () => { ShowToast(_engine.BuyClubOwnership()); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 60f);
        }

    }
}