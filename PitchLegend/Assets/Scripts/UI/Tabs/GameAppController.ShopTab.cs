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
        // SHOP, LIFESTYLE, AGENT & SPONSORS (15 UNIQUE BESPOKE ICONS!)
        // =====================================================================
        private void BuildEditorialShopTab(Transform content, CareerSaveData s)
        {
            UIStyle.CreateSectionTitle(content, "Career Office — Gear, Lifestyle & Sponsors");
            UIStyle.CreateText("ShopMeta", content, $"Balance ${s.money:N0}  •  Fans {FormatCompactNumber(s.fans)}  •  Sponsor Multiplier x{_engine.GetSponsorPayoutMultiplier():0.00}", 18, UIStyle.TextSecondary, useMono: true);

            // Clean Minimal Segmented Control (No Rainbow Buttons!)
            RectTransform subRow = UIStyle.CreateHorizontalRow("ShopCats", content, 6f);
            ShopSubTab[] subs = { ShopSubTab.Gear, ShopSubTab.Coaching, ShopSubTab.Lifestyle, ShopSubTab.Medical, ShopSubTab.Invest, ShopSubTab.AgentSponsor };
            string[] subNames = { "GEAR", "COACH", "LIFE", "MED", "INVEST", "AGENT" };
            for (int i = 0; i < subs.Length; i++)
            {
                ShopSubTab st = subs[i];
                bool active = st == _shopSubTab;
                Color bg = active ? UIStyle.SurfaceElevated : UIStyle.SurfaceCard;
                Color fg = active ? UIStyle.AccentEmerald : UIStyle.TextMuted;
                UIStyle.CreateButton($"Sub_{st}", subRow, subNames[i], bg, fg, 15, () => { _shopSubTab = st; RefreshCareerHub(); }, 54f);
            }

            if (_shopSubTab == ShopSubTab.AgentSponsor) { BuildAgentAndSponsorSection(content, s); return; }
            if (_shopSubTab == ShopSubTab.Invest) { BuildInvestmentsSection(content, s); return; }

            ShopCategory catFilter = (ShopCategory)(int)_shopSubTab;
            List<ShopItemConfig> catalog = _engine.GetShopCatalog();
            for (int i = 0; i < catalog.Count; i++)
            {
                ShopItemConfig item = catalog[i];
                if (item.category != catFilter) continue;

                string itemId = item.id;
                bool owned = !item.isConsumable && s.OwnsItem(itemId);
                int price = _mod.freeShopItems ? 0 : item.cost;

                UIStyle.CreateCard($"Item_{itemId}", content, out _, 18, 10f);
                Transform card = content.Find($"Item_{itemId}");
                RectTransform row = UIStyle.CreateHorizontalRow("Row", card, 16f, false);

                UIStyle.CreateArtThumbnail("Icon", row, item.iconKey, 104f, owned ? UIStyle.AccentEmerald : UIStyle.BorderHairline);

                RectTransform col = UIStyle.CreateRect("Col", row);
                col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.spacing = 6f;
                UIStyle.CreateText("Name", col, item.name, 21, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("Desc", col, item.description, 17, UIStyle.TextSecondary);

                Button buyBtn;
                if (owned)
                {
                    buyBtn = UIStyle.CreateGhostButton("Owned", row, "OWNED", UIStyle.AccentEmerald, null, 60f);
                    buyBtn.interactable = false;
                }
                else if (s.money >= price)
                {
                    buyBtn = UIStyle.CreatePrimaryButton("Buy", row, price == 0 ? "FREE" : $"${FormatCompactNumber(price)}", () =>
                    {
                        string res = _engine.BuyShopItem(itemId);
                        ConfigAndSaveService.SaveCareer(_engine.Save);
                        ShowToast(res);
                        RefreshCareerHub();
                    }, 64f);
                }
                else
                {
                    buyBtn = UIStyle.CreateSecondaryButton("CantBuy", row, $"${FormatCompactNumber(price)}", () => ShowToast($"Need ${price:N0}."), 64f);
                }
                buyBtn.GetComponent<LayoutElement>().minWidth = 156f;
                buyBtn.GetComponent<LayoutElement>().preferredWidth = 156f;
            }
        }

        private void BuildInvestmentsSection(Transform content, CareerSaveData s)
        {
            int weeklyInc = _engine.GetWeeklyInvestmentIncome();
            UIStyle.CreateCard("InvSummary", content, out _, 20, 8f, UIStyle.PrestigeSurface);
            Transform sum = content.Find("InvSummary");
            UIStyle.CreateEyebrow(sum, "OFF-PITCH BUSINESS PORTFOLIO", UIStyle.AccentGold);
            UIStyle.CreateText("Inc", sum, $"+${weeklyInc:N0} / week Passive Income", 28, UIStyle.AccentGold, TextAnchor.MiddleLeft, FontStyle.Bold, useMono: true);
            UIStyle.CreateText("Sub", sum, "Own football businesses that pay automatic income every single week & boost your Personality.", 16, UIStyle.TextSecondary);

            List<BusinessInvestmentConfig> list = _engine.GetInvestmentCatalog();
            for (int i = 0; i < list.Count; i++)
            {
                BusinessInvestmentConfig inv = list[i];
                string invId = inv.id;
                bool owned = s.OwnsInvestment(invId);
                int price = _mod.freeShopItems ? 0 : inv.cost;

                UIStyle.CreateCard($"Inv_{invId}", content, out _, 18, 10f);
                Transform card = content.Find($"Inv_{invId}");
                RectTransform row = UIStyle.CreateHorizontalRow("Row", card, 14f, false);
                UIStyle.CreateArtThumbnail("Ic", row, inv.iconKey, 94f, owned ? UIStyle.AccentGold : UIStyle.BorderHairline);

                RectTransform col = UIStyle.CreateRect("Col", row);
                col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.spacing = 4f;
                UIStyle.CreateEyebrow(col, $"+${inv.weeklyIncome:N0}/WK  •  +{inv.personalityPoints} {inv.personality.ToString().ToUpperInvariant()}", owned ? UIStyle.AccentGold : UIStyle.AccentEmerald);
                UIStyle.CreateText("N", col, inv.name, 20, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("D", col, inv.description, 16, UIStyle.TextSecondary);

                Button btn;
                if (owned)
                {
                    btn = UIStyle.CreateGhostButton("Owned", row, "EARNING", UIStyle.AccentGold, null, 58f);
                    btn.interactable = false;
                }
                else if (s.money >= price)
                {
                    btn = UIStyle.CreatePrimaryButton("Invest", row, price == 0 ? "FREE" : $"${FormatCompactNumber(price)}", () =>
                    {
                        ShowToast(_engine.BuyBusinessInvestment(invId));
                        ConfigAndSaveService.SaveCareer(_engine.Save);
                        RefreshCareerHub();
                    }, 62f);
                }
                else
                {
                    btn = UIStyle.CreateSecondaryButton("NoCash", row, $"${FormatCompactNumber(price)}", () => ShowToast($"Need ${price:N0}."), 62f);
                }
                btn.GetComponent<LayoutElement>().minWidth = 152f;
                btn.GetComponent<LayoutElement>().preferredWidth = 152f;
            }
        }

        private void BuildAgentAndSponsorSection(Transform content, CareerSaveData s)
        {
            // Agent Card with custom icon_agent
            UIStyle.CreateCard("AgentCard", content, out _, 22, 12f, elevated: true);
            Transform ac = content.Find("AgentCard");
            RectTransform aTop = UIStyle.CreateHorizontalRow("ATop", ac, 16f, false);
            UIStyle.CreateArtThumbnail("AgIc", aTop, "icon_agent", 92f, UIStyle.BorderHairline);
            RectTransform aCol = UIStyle.CreateRect("ACol", aTop);
            aCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup av = aCol.gameObject.AddComponent<VerticalLayoutGroup>();
            av.spacing = 4f;
            UIStyle.CreateEyebrow(aCol, "REPRESENTATION");
            UIStyle.CreateText("AT", aCol, $"Agent Tier {s.agentTier} / 3", 23, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyle.CreateText("AD", aCol, CareerEngine.GetAgentTitle(s.agentTier), 17, UIStyle.TextSecondary);

            if (s.agentTier < 3)
            {
                int nextTier = s.agentTier + 1;
                int cost = _mod.freeShopItems ? 0 : CareerEngine.GetAgentHireCost(nextTier);
                UIStyle.CreatePrimaryButton("HireAgent", ac, $"HIRE TIER {nextTier} AGENT  (${cost:N0})", () =>
                {
                    string res = _engine.HireNextAgent();
                    ConfigAndSaveService.SaveCareer(_engine.Save);
                    ShowToast(res);
                    RefreshCareerHub();
                }, 68f);
            }
            else
            {
                UIStyle.CreateText("MaxAg", ac, "Global Super-Agent active — maximum contract & sponsor leverage.", 18, UIStyle.AccentEmerald);
            }

            // Active Sponsor Card with custom icon_sponsor
            UIStyle.CreateCard("SpCurCard", content, out _, 22, 12f);
            Transform sc = content.Find("SpCurCard");
            RectTransform sTop = UIStyle.CreateHorizontalRow("STop", sc, 16f, false);
            UIStyle.CreateArtThumbnail("SpIc", sTop, "icon_sponsor", 86f, UIStyle.AccentGold);
            RectTransform sCol = UIStyle.CreateRect("SCol", sTop);
            sCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup sv = sCol.gameObject.AddComponent<VerticalLayoutGroup>();
            sv.spacing = 4f;
            UIStyle.CreateEyebrow(sCol, "ACTIVE ENDORSEMENT", UIStyle.AccentGold);
            if (s.activeSponsor != null && s.activeSponsor.weeksRemaining > 0 && !string.IsNullOrEmpty(s.activeSponsor.brandName))
            {
                UIStyle.CreateText("SN", sCol, s.activeSponsor.brandName, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("SD", sCol, $"${s.activeSponsor.weeklyPay:N0}/wk  •  ${s.activeSponsor.goalBonus:N0}/goal  •  {s.activeSponsor.weeksRemaining}w left", 17, UIStyle.AccentEmerald, useMono: true);
            }
            else
            {
                UIStyle.CreateText("SN", sCol, "No Active Sponsor", 21, UIStyle.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("SD", sCol, "Sign an endorsement deal below for weekly cash.", 17, UIStyle.TextMuted);
            }

            if (s.sponsorOffers.Count == 0) _engine.RefreshSponsorOffers();
            UIStyle.CreateEyebrow(content, "AVAILABLE SPONSOR DEALS");
            for (int i = 0; i < s.sponsorOffers.Count; i++)
            {
                SponsorDeal sp = s.sponsorOffers[i];
                string spId = sp.id;
                bool unlocked = s.fans >= sp.minFansRequired || _mod.freeShopItems;

                UIStyle.CreateCard($"Sp_{spId}", content, out _, 20, 10f);
                Transform card = content.Find($"Sp_{spId}");
                RectTransform row = UIStyle.CreateHorizontalRow("Row", card, 12f, false);
                RectTransform info = UIStyle.CreateRect("Inf", row);
                info.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup iv = info.gameObject.AddComponent<VerticalLayoutGroup>();
                iv.spacing = 4f;
                UIStyle.CreateEyebrow(info, sp.tierLabel, unlocked ? UIStyle.AccentGold : UIStyle.TextMuted);
                UIStyle.CreateText("T", info, sp.brandName, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("D", info, $"${sp.weeklyPay:N0}/wk • ${sp.goalBonus:N0}/goal • {sp.weeksRemaining}w", 17, UIStyle.TextSecondary, useMono: true);

                Button signBtn = unlocked
                    ? UIStyle.CreatePrimaryButton("SignSp", row, "SIGN", () => { ShowToast(_engine.SignSponsorDeal(spId)); ConfigAndSaveService.SaveCareer(_engine.Save); RefreshCareerHub(); }, 60f)
                    : UIStyle.CreateSecondaryButton("LockSp", row, $"{FormatCompactNumber(sp.minFansRequired)} Fans", null, 60f);
                signBtn.GetComponent<LayoutElement>().minWidth = 156f;
                signBtn.interactable = unlocked;
            }
        }


        private void BuildManagerMarketTab(Transform content, CareerSaveData s)
        {
            UIStyle.CreateSectionTitle(content, "Transfer Market");
            UIStyle.CreateText("MBud", content, $"Club Transfer Budget: ${s.manager.clubBudget:N0}  •  Team OVR {s.GetClubRating(s.manager.clubId)}", 18, UIStyle.AccentGold, useMono: true);

            if (s.manager.transferMarket.Count == 0) _engine.RefreshManagerTransferMarket();
            for (int i = 0; i < s.manager.transferMarket.Count; i++)
            {
                ManagerTransferTarget t = s.manager.transferMarket[i];
                string tid = t.id;
                int fee = _mod.freeShopItems ? 0 : t.fee;
                UIStyle.CreateCard($"Tgt_{tid}", content, out _, 18, 8f);
                Transform card = content.Find($"Tgt_{tid}");
                RectTransform row = UIStyle.CreateHorizontalRow("Row", card, 12f, false);
                RectTransform col = UIStyle.CreateRect("Col", row);
                col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                VerticalLayoutGroup cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cv.spacing = 4f;
                UIStyle.CreateEyebrow(col, $"{t.position}  •  AGE {t.age}  •  +{t.squadRatingBoost} TEAM OVR");
                UIStyle.CreateText("N", col, t.playerName, 22, UIStyle.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIStyle.CreateText("O", col, $"Rating {t.rating}", 17, UIStyle.AccentGold, useMono: true);

                Button signBtn = s.manager.clubBudget >= fee
                    ? UIStyle.CreatePrimaryButton("Sign", row, $"${FormatCompactNumber(fee)}", () => { ShowToast(_engine.ManagerSignPlayer(tid)); ConfigAndSaveService.SaveCareer(s); RefreshCareerHub(); }, 62f)
                    : UIStyle.CreateSecondaryButton("NoBud", row, $"${FormatCompactNumber(fee)}", () => ShowToast("Club budget too low."), 62f);
                signBtn.GetComponent<LayoutElement>().minWidth = 160f;
            }
            UIStyle.CreateSecondaryButton("ScoutNew", content, "Refresh Scout Shortlist", () => { _engine.RefreshManagerTransferMarket(); ConfigAndSaveService.SaveCareer(s); ShowToast("Fresh shortlist loaded."); RefreshCareerHub(); }, 62f);
        }

    }
}