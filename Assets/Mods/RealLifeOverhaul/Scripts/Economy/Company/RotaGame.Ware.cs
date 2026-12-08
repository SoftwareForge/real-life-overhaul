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
    /// stock and of what comes in a week, and whether a route of the player's fills it.
    /// </summary>
    internal static partial class RotaGame
    {
        // The served stops' targets for one product of one warehouse, each stop once at its highest (two routes top a stop up to the higher).
        private static readonly Dictionary<Address, int> StopTargets = new Dictionary<Address, int>(16);

        private static void WarehouseRead(RotaStock stock, int p, Warehouse warehouse, string item, Address shop)
        {
            stock.Fed[p] |= Inbound(warehouse, item);
            long all = Served(warehouse, item, shop, out long mine);
            Restocks(warehouse, item, out int adds, out int upTo);
            stock.Warehouse[p] += RotaWarehouse.Share(BuildingHelper.CountTotalResourcesInStock(warehouse, item, false), mine, all);
            stock.Restock[p] += RotaWarehouse.Share(adds, mine, all);
            stock.RestockTo[p] += RotaWarehouse.Share(upTo, mine, all);
        }

        // The targets for a product of all the stops the warehouse's managed routes serve; this shop's in mine.
        private static long Served(Warehouse warehouse, string item, Address shop, out long mine)
        {
            StopTargets.Clear();
            List<LogisticsManagerPlan> plans = Save.logisticsManagerPlans;
            for (int i = 0; plans != null && i < plans.Count; i++)
            {
                LogisticsManagerPlan plan = plans[i];
                if (plan == null || plan.isFactory || plan.destinations == null || plan.targetAddress == null || plan.targetAddress != warehouse.Address || !AtWork(plan))
                {
                    continue;
                }
                int most = plan.MaxDestinations;
                for (int k = 0; k < plan.destinations.Count && k < most; k++)
                {
                    LogisticsManagerPlanDestination stop = plan.destinations[k];
                    int target = TargetOf(stop, item);
                    if (target > 0)
                    {
                        StopTargets.TryGetValue(stop.deliveryTargetAddress, out int had);
                        StopTargets[stop.deliveryTargetAddress] = Math.Max(had, target);
                    }
                }
            }
            long all = 0;
            foreach (KeyValuePair<Address, int> stop in StopTargets)
            {
                all += stop.Value;
            }
            mine = StopTargets.TryGetValue(shop, out int own) ? own : 0;
            StopTargets.Clear();
            return all;
        }

        // True if a route of the player's from a factory or another warehouse serves a stop at this warehouse with a target for the product:
        // the player runs that chain, so the warehouse never limits the product (the rota plans no factories).
        private static bool Inbound(Warehouse warehouse, string item)
        {
            List<LogisticsManagerPlan> plans = Save.logisticsManagerPlans;
            for (int i = 0; plans != null && i < plans.Count; i++)
            {
                LogisticsManagerPlan plan = plans[i];
                if (plan == null || plan.destinations == null || plan.targetAddress == null || plan.targetAddress.IsUndefined() || plan.targetAddress == warehouse.Address)
                {
                    continue;
                }
                int at = -1;
                for (int k = 0; k < plan.destinations.Count && at < 0; k++)
                {
                    LogisticsManagerPlanDestination stop = plan.destinations[k];
                    at = stop != null && stop.deliveryTargetAddress == warehouse.Address && TargetOf(stop, item) > 0 ? k : -1;
                }
                if (at >= 0 && AtWork(plan) && GoingPublic.Mine(BuildingHelper.GetBuildingRegistration(plan.targetAddress)) && at < plan.MaxDestinations)
                {
                    return true;
                }
            }
            return false;
        }

        // A route's manager is set and at work: the game runs its round (LogisticsManagerPlan.GetPlannedDeliveries).
        private static bool AtWork(LogisticsManagerPlan plan)
        {
            EmployeeInstance manager = plan.assignedEmployeeId != null ? EmployeeHelper.GetEmployeeById(plan.assignedEmployeeId) : null;
            return manager != null && manager.IsEmployeeAvailable();
        }

        // A stop's target for a product; 0: none.
        private static int TargetOf(LogisticsManagerPlanDestination stop, string item)
        {
            int most = 0;
            for (int t = 0; stop != null && stop.deliveryTargetAddress != null && stop.stockTargets != null && t < stop.stockTargets.Count; t++)
            {
                ItemAmountTarget target = stop.stockTargets[t];
                most = target != null && target.itemName == item ? Math.Max(most, target.targetAmount) : most;
            }
            return most;
        }

        // What comes into a warehouse of a product a week: its repeating contracts and imports and the supply contracts' next week (adds),
        // and what its target imports then top it up to (ImportProduct.GetAmountToBuy).
        private static void Restocks(Warehouse warehouse, string item, out int adds, out int upTo)
        {
            long add = 0, to = 0;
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
                EmployeeInstance agent = !string.IsNullOrEmpty(plan.employeeInstanceId) ? plan.PurchasingAgentInstance : null;
                for (int k = 0; k < plan.products.Count; k++)
                {
                    ImportProduct line = plan.products[k];
                    if (line != null && line.itemName == item && line.assignedWarehouse == warehouse.Address)
                    {
                        Item data = line.ItemCached;
                        int limit = limits && data != null && DeliveryHelper.ShouldLimitImporterMaxAmount(item, plan.importAddress) ? data.maxOrderAmountPerImporter : 0;
                        int units = RotaWarehouse.Import(plan.isActive, plan.isRepeatingOrder, agent != null && !agent.isBeingReplaced, line.amount, limit);
                        to += plan.isTarget ? units : 0;
                        add += plan.isTarget ? 0 : units;
                    }
                }
            }
            add += CompanyBridges.SupplyComingAt(warehouse, item, Save.Day, Save.Day + 6);
            adds = (int)Math.Min(int.MaxValue, add);
            upTo = (int)Math.Min(int.MaxValue, to);
        }
    }
}
