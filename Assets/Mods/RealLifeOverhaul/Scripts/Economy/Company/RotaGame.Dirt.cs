using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using BigAmbitions.Tags;
using Buildings.Retail.Businesses.Gym;
using Buildings.Retail.Simulation;
using Entities;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What a customer dirties, spot by spot, as the game's own day does it (RetailBusinessSimulator.ProcessCustomer and the
    /// simulators made from it): the shelf of everything bought, the till, half the time a toilet and then mostly a sink, and by the
    /// kind of shop a basket, a seat and a bin, or two machines. What is bought is read from the last days' books, else from the
    /// prices. Cost: two passes over the items of one business, when its rota is read.
    /// </summary>
    internal static partial class RotaGame
    {
        private const float ToiletShare = 0.5f, SinkShare = 0.45f;   // AddDirtToToiletsAndSinks
        private const float MachinesUsed = 2f;                       // GymBusinessSimulator.AddDirtToUsedFurniture: one to three
        private const int DirtTill = 0, DirtToilet = 1, DirtSink = 2, DirtBasket = 3, DirtSeat = 4, DirtBin = 5, DirtMachine = 6, DirtNone = -1;
        private const int DirtUses = 7;

        private static readonly Dictionary<string, float> DirtBought = new Dictionary<string, float>(64, StringComparer.Ordinal);      // units a customer
        private static readonly Dictionary<string, int> DirtShelves = new Dictionary<string, int>(64, StringComparer.Ordinal);       // shelves of a product
        private static readonly int[] DirtItems = new int[DirtUses];
        private static readonly float[] DirtUsed = new float[DirtUses];
        private static float[] _dirtSpots = new float[0];
        private static bool _dirtSaid;

        // After ReadCleaning found something to clean and somewhere to clean from. Any fault leaves the floor to the mean dirt read there.
        private static void ReadDirt(RotaSheet sheet, BuildingRegistration reg, int force)
        {
            RotaShop shop = sheet.Shop;
            BusinessType type = BusinessTypeHelper.GetData(reg);
            if (!shop.HasCustomers || type == null || !(type.simulator is RetailBusinessSimulator))
            {
                return;
            }
            try
            {
                ReadBought(sheet, reg, type);
                DirtShelves.Clear();
                Array.Clear(DirtItems, 0, DirtUses);
                foreach (ItemInstance item in reg.itemInstances.Values)
                {
                    string product = DirtProduct(item);
                    if (product != null)
                    {
                        DirtShelves.TryGetValue(product, out int n);
                        DirtShelves[product] = n + 1;
                    }
                    int use = DirtUse(item, type);
                    if (use != DirtNone)
                    {
                        DirtItems[use]++;
                    }
                }
                bool gym = type.simulator is GymBusinessSimulator, full = type.simulator is FullServiceBusinessSimulator;
                DirtUsed[DirtTill] = gym ? 0f : 1f;
                DirtUsed[DirtToilet] = ToiletShare;
                DirtUsed[DirtSink] = DirtItems[DirtToilet] > 0 ? SinkShare : 0f;
                DirtUsed[DirtBasket] = type.simulator is SelfServiceBusinessSimulator && type.CustomersNeedShoppingContainer ? 1f : 0f;
                DirtUsed[DirtSeat] = DirtUsed[DirtBin] = full ? 1f : 0f;
                DirtUsed[DirtMachine] = gym ? MachinesUsed : 0f;
                int spots = reg.dirtSpots.Count;
                _dirtSpots = RotaProblem.Room(_dirtSpots, spots);
                foreach (ItemInstance item in reg.itemInstances.Values)
                {
                    string product = DirtProduct(item);
                    int use = DirtUse(item, type);
                    float times = use != DirtNone ? DirtUsed[use] / DirtItems[use] : 0f;
                    times += product != null && DirtBought.TryGetValue(product, out float bought) ? bought / DirtShelves[product] : 0f;
                    AddDirt(item, times, spots);
                }
                shop.Dirt.Read(_dirtSpots, spots, force);
                if (shop.Dirt.Known)
                {
                    // The planner's plain rates go by the same floor: one dirtying a customer, the mean of it.
                    shop.DirtPerCustomer = Mathf.Max(1, shop.Dirt.Mean());
                    shop.DirtEvents = 100;
                    shop.CleanHours = Mathf.Max(1, Mathf.RoundToInt(1000f * shop.DirtPerCustomer / shop.CleanPerHour));
                }
            }
            catch (Exception e)
            {
                shop.Dirt.Clear();
                if (!_dirtSaid)
                {
                    _dirtSaid = true;
                    Logger?.Error(e);
                    Logger?.Warn("Rota: what customers dirty at " + reg.BusinessName + " could not be read (the error above); its cleaning is planned by the mean dirt. Said once a session.");
                }
            }
            finally
            {
                DirtBought.Clear();
                DirtShelves.Clear();
            }
        }

        // What a customer buys of each product: the books of the last days, as ReadWorth takes them, else the game's own arithmetic.
        private static void ReadBought(RotaSheet sheet, BuildingRegistration reg, BusinessType type)
        {
            DirtBought.Clear();
            if (!sheet.FromBooks)
            {
                List<string> products = reg.cachedAvailableProducts;
                float content = Calculator.Satisfaction(reg);
                for (int i = 0; products != null && i < products.Count; i++)
                {
                    Item item = ItemsGetter.GetByName(products[i], true);
                    if (item != null && products[i] != type.defaultEntranceFee && products[i] != type.weekendOnlyEntranceFee)
                    {
                        DirtBought[products[i]] = Taken(item, products[i], type, reg, content);
                    }
                }
                return;
            }
            int today = Save.Day, customers = 0;
            List<OrderHistoryEntry> history = reg.orderHistory;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                OrderHistoryEntry entry = history[i];
                if (entry == null || entry.dayNumber >= today || entry.totalCustomers <= 0)
                {
                    continue;
                }
                if (entry.dayNumber < today - RotaCatalogue.BooksDays)
                {
                    break;
                }
                customers += entry.totalCustomers;
                for (int k = 0; entry.itemSales != null && k < entry.itemSales.Count; k++)
                {
                    OrderHistoryEntry.ItemReport sale = entry.itemSales[k];
                    if (sale != null && !string.IsNullOrEmpty(sale.itemName))
                    {
                        DirtBought.TryGetValue(sale.itemName, out float sold);
                        DirtBought[sale.itemName] = sold + sale.amountSold;
                    }
                }
            }
            var names = new List<string>(DirtBought.Keys);
            for (int i = 0; i < names.Count; i++)
            {
                DirtBought[names[i]] /= Math.Max(1, customers);
            }
        }

        // The product a customer takes off an item, which dirties round it; null for anything else.
        private static string DirtProduct(ItemInstance item)
        {
            Item data = item != null ? item.ItemCached : null;
            if (data == null || (data.type & ItemType.ShowcaseShelf) == 0 || item.cargoInstances == null || item.cargoInstances.Count == 0 || item.cargoInstances[0] == null)
            {
                return null;
            }
            string name = item.cargoInstances[0].itemName;
            return string.IsNullOrEmpty(name) ? null : name;
        }

        // What else a customer uses an item for.
        private static int DirtUse(ItemInstance item, BusinessType type)
        {
            Item data = item != null ? item.ItemCached : null;
            if (data == null)
            {
                return DirtNone;
            }
            bool full = type.simulator is FullServiceBusinessSimulator;
            return (data.type & ItemType.Sink) != 0 ? DirtSink
                : (data.type & ItemType.Toilet) != 0 ? DirtToilet
                : data.HasTag(TagRef.Itemtag.isshoppingcontainerprovider) ? DirtBasket
                : data.HasTag(TagRef.Itemtag.istrashbin) ? DirtBin
                : (full ? data.HasTag(TagRef.Itemtag.isfullservicecashregister) : (data.type & ItemType.PointOfSale) != 0) ? DirtTill
                : (data.type & ItemType.WorkoutMachine) != 0 ? DirtMachine
                : (data.type & ItemType.Seat) != 0 ? DirtSeat : DirtNone;
        }

        // One dirtying goes to a share of the spots an item touches, picked at random: on average so much to each (BuildingCleanliness.ApplyDirt).
        private static void AddDirt(ItemInstance item, float times, int spots)
        {
            List<int> affects = item != null ? item.dirtSpotsThatAffects : null;
            if (affects == null || affects.Count == 0 || times <= 0f)
            {
                return;
            }
            float each = DirtPerTime * Mathf.Ceil(DirtShare * affects.Count) / affects.Count * times;
            for (int i = 0; i < affects.Count; i++)
            {
                if (affects[i] >= 0 && affects[i] < spots)
                {
                    _dirtSpots[affects[i]] += each;
                }
            }
        }
    }
}
