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
        // MODS & SETTINGS TAB (CLEAN DISCIPLINED CONTROLS)
        // =====================================================================
        private void BuildModTab(Transform content, CareerSaveData s)
        {
            UIStyle.CreateEditorialPageHeader(content, "Live Config", "SANDBOX & MODS", "JSON SYNC", UIStyle.SurfaceElevated);
            UIStyle.CreateText("ModSub", content, "Customize progression freely — auto-saved to external mod_config.json.", 16, UIStyle.TextSecondary, TextAnchor.MiddleLeft);

            UIStyle.CreateCard("MultCard", content, out _, 20, 12f);
            Transform mc = content.Find("MultCard");
            UIStyle.CreateEyebrow(mc, "PROGRESSION MULTIPLIERS");
            AddMultiplierRow(mc, "XP Multiplier", $"{_mod.xpMultiplier:0.0}x",
                () => { _mod.xpMultiplier = Mathf.Clamp(_mod.xpMultiplier - 0.5f, 0.5f, 10f); ApplyAndSaveMod(); },
                () => { _mod.xpMultiplier = Mathf.Clamp(_mod.xpMultiplier + 0.5f, 0.5f, 10f); ApplyAndSaveMod(); });
            AddMultiplierRow(mc, "Salary & Prize Multiplier", $"{_mod.salaryMultiplier:0.0}x",
                () => { _mod.salaryMultiplier = Mathf.Clamp(_mod.salaryMultiplier - 0.5f, 0.5f, 10f); ApplyAndSaveMod(); },
                () => { _mod.salaryMultiplier = Mathf.Clamp(_mod.salaryMultiplier + 0.5f, 0.5f, 10f); ApplyAndSaveMod(); });

            UIStyle.CreateDivider(mc);
            UIStyle.CreateEyebrow(mc, "AUDIO & GAMEPLAY MOD TOGGLES");
            AddModToggle(mc, "UI & Stadium Sound Effects", !UISoundFX.Muted, () => { UISoundFX.Muted = !UISoundFX.Muted; RefreshCareerHub(); });
            AddModToggle(mc, "Unlimited Stamina (∞ HP)", _mod.unlimitedStamina, () => { _mod.unlimitedStamina = !_mod.unlimitedStamina; ApplyAndSaveMod(); });
            AddModToggle(mc, "No Injuries", _mod.noInjuries, () => { _mod.noInjuries = !_mod.noInjuries; ApplyAndSaveMod(); });
            AddModToggle(mc, "Always Starting XI", _mod.alwaysStarter, () => { _mod.alwaysStarter = !_mod.alwaysStarter; ApplyAndSaveMod(); });
            AddModToggle(mc, "Frequent Transfer Offers", _mod.easyTransferOffers, () => { _mod.easyTransferOffers = !_mod.easyTransferOffers; ApplyAndSaveMod(); });
            AddModToggle(mc, "Boost Key Moment Odds (+18%)", _mod.boostKeyMomentOdds, () => { _mod.boostKeyMomentOdds = !_mod.boostKeyMomentOdds; ApplyAndSaveMod(); });
            AddModToggle(mc, "Free Shop, Agent & Upgrades", _mod.freeShopItems, () => { _mod.freeShopItems = !_mod.freeShopItems; ApplyAndSaveMod(); });
            AddModToggle(mc, "Force World Cup This Season", _mod.forceWorldCupThisSeason, () => { _mod.forceWorldCupThisSeason = !_mod.forceWorldCupThisSeason; ApplyAndSaveMod(); });

            UIStyle.CreateCard("SandboxCard", content, out _, 20, 12f);
            Transform sb = content.Find("SandboxCard");
            UIStyle.CreateEyebrow(sb, "INSTANT SANDBOX ACTIONS");
            RectTransform sbRow1 = UIStyle.CreateHorizontalRow("SBR1", sb, 10f);
            UIStyle.CreateSecondaryButton("FullStam", sbRow1, "Full HP & Heal", () => { s.stamina = 100f; s.injuryWeeksRemaining = 0; ConfigAndSaveService.SaveCareer(s); ShowToast("HP 100% & healed!"); RefreshCareerHub(); }, 58f);
            UIStyle.CreateSecondaryButton("AddCash", sbRow1, "+$500,000", () => { s.money += 500000; if (s.manager.isActive) s.manager.clubBudget += 1000000; ConfigAndSaveService.SaveCareer(s); ShowToast("+$500,000 added!"); RefreshCareerHub(); }, 58f);

            RectTransform sbRow2 = UIStyle.CreateHorizontalRow("SBR2", sb, 10f);
            UIStyle.CreateSecondaryButton("BoostStats", sbRow2, "+3 All Stats", () =>
            {
                s.stats.shooting.level = Mathf.Min(99, s.stats.shooting.level + 3);
                s.stats.passing.level = Mathf.Min(99, s.stats.passing.level + 3);
                s.stats.dribbling.level = Mathf.Min(99, s.stats.dribbling.level + 3);
                s.stats.pace.level = Mathf.Min(99, s.stats.pace.level + 3);
                s.stats.physical.level = Mathf.Min(99, s.stats.physical.level + 3);
                s.stats.defending.level = Mathf.Min(99, s.stats.defending.level + 3);
                _engine.SyncUserInClubSquad();
                _engine.RefreshPlayerMarketValue();
                _engine.CheckNationalTeamCallUp();
                _engine.EvaluateTargetClubProgress();
                ConfigAndSaveService.SaveCareer(s); ShowToast("+3 all stats!"); RefreshCareerHub();
            }, 58f);
            UIStyle.CreateSecondaryButton("AddFans", sbRow2, "+10,000 Fans", () => { s.fans += 10000; _engine.RefreshSponsorOffers(); ConfigAndSaveService.SaveCareer(s); ShowToast("+10,000 Fans!"); RefreshCareerHub(); }, 58f);

            if (!s.manager.isActive)
                UIStyle.CreatePrestigeButton("JumpMgr", sb, "Enter Manager Mode Now", () => { _engine.GenerateManagerJobOffers(); ShowManagerJobModal(); }, 60f);

            UIStyle.CreateCard("JsonCard", content, out _, 18, 10f);
            Transform jc = content.Find("JsonCard");
            UIStyle.CreateEyebrow(jc, "EXTERNAL JSON & OFFICIAL LOGO PACK FOLDER");
            UIStyle.CreateText("JPath", jc, $"JSON: {ConfigAndSaveService.PersistentDir}\nCustom PNG Logos: {ConfigAndSaveService.CrestsDir}", 15, UIStyle.TextMuted, useMono: true);
            RectTransform jRow = UIStyle.CreateHorizontalRow("JRow", jc, 10f);
            UIStyle.CreateSecondaryButton("ReloadJson", jRow, "Reload JSON & Logos", () =>
            {
                _mod = ConfigAndSaveService.LoadModConfig(); _world = ConfigAndSaveService.LoadWorldConfig();
                ProceduralVectorAssets.ClearCrestCache();
                _engine.SetModConfig(_mod); _engine.SetWorldConfig(_world);
                ShowToast("Reloaded JSON & external club logos!"); RefreshCareerHub();
            }, 56f);
            UIStyle.CreateDangerButton("ResetMods", jRow, "Reset Defaults", () => { _mod = new ModConfig(); ApplyAndSaveMod(); ShowToast("Mods reset."); }, 56f);

            UIStyle.CreateSecondaryButton("SaveExit", content, "Save & Return to Title Screen", () => { ConfigAndSaveService.SaveCareer(_engine.Save); ShowTitleScreen(); }, 66f);
        }

        private void AddMultiplierRow(Transform parent, string label, string valueStr, UnityEngine.Events.UnityAction onDec, UnityEngine.Events.UnityAction onInc)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"Mult_{label}", parent, 10f, false);
            Text lbl = UIStyle.CreateText("Lbl", row, label, 19, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            LayoutElement decLe = UIStyle.EnsureLayoutElement(UIStyle.CreateSecondaryButton("Dec", row, "-", onDec, 48f));
            decLe.minWidth = 64f; decLe.preferredWidth = 64f;
            Text val = UIStyle.CreateText("Val", row, valueStr, 20, UIStyle.AccentGold, TextAnchor.MiddleCenter, FontStyle.Bold, useMono: true);
            val.gameObject.AddComponent<LayoutElement>().minWidth = 76f;
            LayoutElement incLe = UIStyle.EnsureLayoutElement(UIStyle.CreateSecondaryButton("Inc", row, "+", onInc, 48f));
            incLe.minWidth = 64f; incLe.preferredWidth = 64f;
        }

        private void AddModToggle(Transform parent, string label, bool isOn, UnityEngine.Events.UnityAction onToggle)
        {
            RectTransform row = UIStyle.CreateHorizontalRow($"Tog_{label}", parent, 10f, false);
            Text lbl = UIStyle.CreateText("Lbl", row, label, 19, UIStyle.TextPrimary, TextAnchor.MiddleLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button btn = isOn
                ? UIStyle.CreatePrimaryButton("State", row, "ON", onToggle, 48f)
                : UIStyle.CreateSecondaryButton("State", row, "OFF", onToggle, 48f);
            btn.GetComponent<LayoutElement>().minWidth = 104f;
            btn.GetComponent<LayoutElement>().preferredWidth = 104f;
        }

        private void ApplyAndSaveMod()
        {
            _engine.SetModConfig(_mod);
            ConfigAndSaveService.SaveModConfig(_mod);
            if (_engine.Save != null) ConfigAndSaveService.SaveCareer(_engine.Save);
            RefreshCareerHub();
        }

    }
}