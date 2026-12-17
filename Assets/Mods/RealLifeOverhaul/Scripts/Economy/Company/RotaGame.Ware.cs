using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using Buildings.Office.Headquarters;
using Entities;
using Helpers;
using Streets;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A warehouse of a shop's rounds read into <see cref="RotaStock"/> (<see cref="RotaWarehouse"/>): this shop's share by targets of its
    /// stock and of what comes in a week, and whether a route of the player's fills it. The routes are read once for a shop's read.
    /// </summary>
    internal static partial class RotaGame
    {
        // By plan, for one shop's read: the stops the game serves (LogisticsManagerPlan.GetPlannedDeliveries; 0: none).
        private static readonly List<int> PlanServes = new List<int>(16);
        // (warehouse, stop, product): the stop's highest target from that warehouse (two routes top a stop up to the higher).
        private static readonly Dictionary<(Address, Address, int), int> StopTargets = new Dictionary<(Address, Address, int), int>(64);
        // (warehouse, product): the targets of all the stops it serves.
        private static readonly Dictionary<(Address, int), long> WareTargets = new Dictionary<(Address, int), long>(32);
        // (warehouse, product): a route of the player's from a factory or another warehouse brings it in.
        private static readonly HashSet<(Address, int)> WareFed = new HashSet<(Address, int)>();

        // One pass over the plans for the products this shop sells: what each serves, the targets by warehouse, the routes into warehouses.
        private static void ReadRoutes(List<LogisticsManagerPlan> plans)
        {
            ClearRoutes();
            for (int i = 0; plans != null && i < plans.Count; i++)
            {
                LogisticsManagerPlan plan = plans[i];
                bool runs = plan != null && plan.targetAddress != null && !plan.targetAddress.IsUndefined() && plan.destinations != null && AtWork(plan)
                            && GoingPublic.Mine(BuildingHelper.GetBuildingRegistration(plan.targetAddress));
                int most = runs ? plan.MaxDestinations : 0;
                PlanServes.Add(most);
                for (int k = 0; k < most && k < plan.destinations.Count; k++)
                {
                    LogisticsManagerPlanDestination stop = plan.destinations[k];
                    if (stop == null || stop.deliveryTargetAddress == null || stop.stockTargets == null)
                    {
                        continue;
                    }
                    bool inbound = stop.deliveryTargetAddress != plan.targetAddress;
                    for (int t = 0; t < stop.stockTargets.Count; t++)
                    {
                        ItemAmountTarget target = stop.stockTargets[t];
                        if (target == null || target.targetAmount <= 0 || string.IsNullOrEmpty(target.itemName) || !StockIndex.TryGetValue(target.itemName, out int p))
                        {
                            continue;
                        }
                        if (inbound)
                        {
                            WareFed.Add((stop.deliveryTargetAddress, p));   // only looked up for a warehouse
                        }
                        if (!plan.isFactory)
                        {
                            var key = (plan.targetAddress, stop.deliveryTargetAddress, p);
                            StopTargets.TryGetValue(key, out int had);
                            StopTargets[key] = Math.Max(had, target.targetAmount);
                        }
                    }
                }
            }
            foreach (KeyValuePair<(Address, Address, int), int> stop in StopTargets)
            {
                var key = (stop.Key.Item1, stop.Key.Item3);
                WareTargets.TryGetValue(key, out long all);
                WareTargets[key] = all + stop.Value;
            }
        }

        private static void ClearRoutes()
        {
            PlanServes.Clear();
            StopTargets.Clear();
            WareTargets.Clear();
            WareFed.Clear();
        }

        private static void WarehouseRead(RotaStock stock, int p, Warehouse warehouse, string item, Address shop)
        {
            stock.Fed[p] |= WareFed.Contains((warehouse.Address, p));
            long all = WareTargets.TryGetValue((warehouse.Address, p), out long sum) ? sum : 0;
            long mine = StopTargets.TryGetValue((warehouse.Address, shop, p), out int own) ? own : 0;
            Restocks(warehouse, item, out int adds, out int upTo, out int cap);
            stock.Warehouse[p] += RotaWarehouse.Share(BuildingHelper.CountTotalResourcesInStock(warehouse, item, false), mine, all);
            stock.Restock[p] += RotaWarehouse.Share(adds, mine, all);
            stock.RestockTo[p] += RotaWarehouse.Share(upTo, mine, all);
            stock.RestockCap[p] += RotaWarehouse.Share(cap, mine, all);
        }

        // A route's manager is set and not being replaced: the game runs its round (LogisticsManagerPlan.GetPlannedDeliveries).
        // A day off sick counts as at work, as for guards: sickness lasts the day, the forecast is for the week.
        private static bool AtWork(LogisticsManagerPlan plan)
        {
            EmployeeInstance manager = plan.assignedEmployeeId != null ? EmployeeHelper.GetEmployeeById(plan.assignedEmployeeId) : null;
            return manager != null && !manager.isBeingReplaced && !manager.isReplaced;
        }

        // What comes into a warehouse of a product a week: its repeating contracts and imports and the supply contracts' next week (adds),
        // and the level its target imports top it up to with what they may bring in all (ImportProduct.GetAmountToBuy, line after line).
        private static void Restocks(Warehouse warehouse, string item, out int adds, out int upTo, out int cap)
        {
            long add = 0, most = 0;
            upTo = 0;
            List<DeliveryContract> contracts = Save.DeliveryContracts;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (c == null || !c.enabled || !c.repeatingOrder || c.businessAddress == null || c.businessAddress != warehouse.Address || c.items == null)
                {
                    continue;
                }
                for (int k = 0; k < c.items.Count; k++)
                {
                    add += c.items[k] != null && c.items[k].itemName == item ? Math.Max(0, c.items[k].amount) : 0;
                }
            }
            bool limits = !DeliveryHelper.AreWholesaleAndImportLimitsDisabled();
            List<ImportPartnership> imports = Save.importPartnerships;
            for (int i = 0; imports != null && i < imports.Count; i++)
            {
                ImportPartnership plan = imports[i];
                if (plan == null || plan.products == null)
                {
                    continue;
                }
                EmployeeInstance agent = EmployeeHelper.GetEmployeeById(plan.employeeInstanceId, false);
                for (int k = 0; k < plan.products.Count; k++)
                {
                    ImportProduct line = plan.products[k];
                    Item data = line != null && line.itemName == item && line.assignedWarehouse == warehouse.Address ? line.ItemCached : null;
                    if (data == null)
                    {
                        continue;
                    }
                    // A limited item brings no more than the importer's weekly limit, nothing at 0 (ImportPartnership.DoDeliveries).
                    bool limited = limits && DeliveryHelper.ShouldLimitImporterMaxAmount(item, plan.importAddress);
                    int units = RotaWarehouse.Import(plan.isActive, plan.isRepeatingOrder, agent != null && !agent.isBeingReplaced, line.amount,
                        limited, data.maxOrderAmountPerImporter);
                    if (plan.isTarget)
                    {
                        RotaWarehouse.TargetLine(line.amount, units, ref upTo, ref most);
                    }
                    else
                    {
                        add += units;
                    }
                }
            }
            add += CompanyBridges.SupplyComingAt(warehouse, item, Save.Day, Save.Day + 6);
            adds = (int)Math.Min(int.MaxValue, add);
            cap = (int)Math.Min(int.MaxValue, most);
        }
    }
}
