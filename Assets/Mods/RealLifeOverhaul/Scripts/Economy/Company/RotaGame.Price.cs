using System;
using System.Collections.Generic;
using AI.Citizens;
using AI.Customers.CustomerEntries;
using BigAmbitions.Neighborhoods;
using Controllers;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What the Rota summary's Demand row reads of the game: the calculator that sends the customers, and an office's price inputs for
    /// RotaOverCapacity. The game's acceptance rule is ItemHelper.CalculateMaxAcceptablePrice, its class mix
    /// CitizenHelper.GetRandomSocialClassInNeighborhood. COST: one pass over the save's registrations, for an office only.
    /// </summary>
    internal static partial class RotaGame
    {
        private static bool _priceWarned;   // one warning a session
        private static readonly SocialClass[] Classes = { SocialClass.Working, SocialClass.Middle, SocialClass.Upper };   // RotaPriceRead's order

        // After ReadWorth. Any fault leaves the price unknown: the row then names no price.
        private static void ReadPrice(RotaSheet sheet, BuildingRegistration reg)
        {
            RotaPriceRead read = sheet.Price;
            read.Known = false;
            read.Managed = false;
            sheet.DemandKind = 0;
            if (!sheet.Shop.HasCustomers)
            {
                return;
            }
            try
            {
                CustomerEntriesCalculator calculator = CustomerEntriesCalculatorFactory.GetCustomerEntriesCalculator(reg);
                // Cinemas and theatres use a subclass of the retail calculator; their figures are not read uncapped, so no row.
                sheet.DemandKind = calculator is CustomerEntriesCalculatorOffice ? 2
                    : calculator is CustomerEntriesCalculatorRetail && !(calculator is CustomerEntriesCalculatorCinemaTheater) ? 1 : 0;
                List<string> products = reg.cachedAvailableProducts;
                string item = products != null && products.Count > 0 ? products[0] : null;   // an office's one order (CustomerEntriesCalculatorOffice.AddProductsToCustomersEntriesList)
                string district = GameRegistrations.District(reg);
                if (sheet.DemandKind != 2 || string.IsNullOrEmpty(item) || district == null)
                {
                    return;
                }
                NeighborhoodData data = DistrictData(district);
                if (data == null)
                {
                    return;
                }
                // The game's reference follows the own price down, so R is the default or another seller's lower price.
                float fallback = ItemHelper.GetDefaultMarketPrice(item), lowest = LowestOther(item, district, reg);
                float reference = lowest < 0f ? fallback : Mathf.Min(fallback, lowest);
                read.Price = Mathf.RoundToInt(ItemHelper.GetPrice(item, reg) * 100f);
                read.Reference = Mathf.RoundToInt(reference * 100f);
                // Each class's limit as ItemHelper.CalculateMaxAcceptablePrice makes it, in floats, with R as the reference.
                bool monopoly = ProductMarketHelper.CanNeighborhoodHaveItemDemand(district, item) && ItemHelper.HasPlayerMonopoly(item, district);
                for (int k = 0; k < 3; k++)
                {
                    float rel = CitizenHelper.MaxAcceptableRelativePrice(Classes[k], district);
                    if (monopoly)
                    {
                        rel += 0.29999998f;   // the game's own figure
                    }
                    read.Limit[k] = RotaOverCapacity.LimitCents(reference, rel);
                }
                RotaOverCapacity.ClassOdds(Mathf.FloorToInt(data.workingClassPercentage), Mathf.FloorToInt(data.middleClassPercentage),
                    Mathf.FloorToInt(data.upperClassClassPercentage), read.Odds);
                read.Managed = ManagerGame.PricingManagerCovers(district);
                read.Known = true;
            }
            catch (Exception e)
            {
                read.Known = false;
                if (!_priceWarned)
                {
                    _priceWarned = true;
                    Logger?.Warn("Rota: the price inputs of " + reg.BusinessName + " could not be read (" + e.Message + "); the Demand row names no price for it. Said once a session.");
                }
            }
        }

        // The district's class percentages; null when the game has none for it.
        private static NeighborhoodData DistrictData(string district)
        {
            NeighborhoodData[] all = NeighborhoodHelper.NeighborhoodsData;
            for (int i = 0; all != null && i < all.Length; i++)
            {
                if (all[i] != null && all[i].neighbourhood == district)
                {
                    return all[i];
                }
            }
            return null;
        }

        // The lowest price of every other registration by ItemHelper.GetLowestMarketPrice's rules; -1 for none. A registration
        // whose building the city lacks is skipped (the game's own walk throws on it).
        private static float LowestOther(string item, string district, BuildingRegistration own)
        {
            float least = -1f;
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration b = all[i];
                if (b == null || b == own || b.temporarilyClosed || b.retailPrices == null || string.IsNullOrEmpty(b.BusinessName))
                {
                    continue;
                }
                for (int k = 0; k < b.retailPrices.Count; k++)
                {
                    RetailPrice price = b.retailPrices[k];
                    if (price == null || price.itemName != item || price.price <= 0f)
                    {
                        continue;
                    }
                    if (GameRegistrations.District(b) != district || (!b.RentedByPlayer && PlayerItemPurchaser.GetShelfFillState(item, b) <= 0f))
                    {
                        continue;
                    }
                    if (least < 0f || price.price < least)
                    {
                        least = price.price;
                    }
                    break;
                }
            }
            return least;
        }
    }
}
