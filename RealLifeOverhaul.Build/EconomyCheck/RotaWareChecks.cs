using RealLifeOverhaul.Economy;

// A warehouse's goods as one shop's rounds count them (RotaWarehouse, read by RotaGame.ReadRounds): its stock and what comes in a
// week shared among the stops it serves by their targets, imports counted with the contracts, a target import topping it up, and
// a product a route of the player's brings into it never short there.
internal static partial class Program
{
    private static void RotaWareChecks()
    {
        RotaWareShare();
        RotaWareRuns();
        RotaWareSource();
    }

    private static void RotaWareShare()
    {
        Check(RotaWarehouse.Share(1200, 3000, 4000) == 900 && RotaWarehouse.Share(3000, 3000, 4000) == 2250
              && RotaWarehouse.Share(1200, 1000, 4000) == 300 && RotaWarehouse.Share(3000, 1000, 4000) == 750,
            "rota ware: 1200 in stock and 3000 a week in, shared by targets 3000 and 1000: 900 and 2250 for the one, 300 and 750 for the other");
        Check(RotaWarehouse.Share(1200, 3000, 3000) == 1200 && RotaWarehouse.Share(1200, 500, 0) == 1200 && RotaWarehouse.Share(0, 3000, 4000) == 0
              && RotaWarehouse.Share(-5, 1, 2) == 0,
            "rota ware: a warehouse serving one shop gives it the whole stock; nothing shares as nothing");
        Check(RotaWarehouse.Give(100, 300, false) == 100 && RotaWarehouse.Give(500, 300, false) == 300 && RotaWarehouse.Give(0, 300, true) == 300
              && RotaWarehouse.Give(-7, 300, false) == 0,
            "rota ware: a round takes what its warehouse holds, all it needs where a route fills the warehouse");
        Check(RotaWarehouse.Restocked(100, 400, 0, 0) == 500 && RotaWarehouse.Restocked(100, 0, 1000, 1000) == 1000
              && RotaWarehouse.Restocked(1500, 0, 1000, 1000) == 1500 && RotaWarehouse.Restocked(300, 400, 600, 600) == 700,
            "rota ware: on a Monday contracts and imports add to the warehouse, a target import tops it up to its amount after them");
        Check(RotaWarehouse.Import(true, true, true, 1500, false, 0) == 1500 && RotaWarehouse.Import(true, true, true, 1500, true, 1000) == 1000
              && RotaWarehouse.Import(false, true, true, 1500, false, 0) == 0 && RotaWarehouse.Import(true, false, true, 1500, false, 0) == 0
              && RotaWarehouse.Import(true, true, false, 1500, false, 0) == 0 && RotaWarehouse.Import(true, true, true, -3, false, 0) == 0,
            "rota ware: an import counts each week while it is on, repeats and has its purchasing agent, at most the importer's limit");
        Check(RotaWarehouse.Import(true, true, true, 1500, true, 0) == 0 && RotaWarehouse.Import(true, true, true, 1500, false, 0) == 1500,
            "rota ware: an item the game limits with a limit of 0 brings nothing; an item it does not limit brings its amount");
        RotaWareTargets();
    }

    // Target imports as the game buys them, line after line: up to the amount less the stock, no more than the importer's limit.
    private static void RotaWareTargets()
    {
        // (a) amount 5000, limit 2000, 3000 in the warehouse: the game buys 2000 and the warehouse holds 5000.
        int upTo = 0;
        long cap = 0;
        RotaWarehouse.TargetLine(5000, RotaWarehouse.Import(true, true, true, 5000, true, 2000), ref upTo, ref cap);
        Check(RotaWarehouse.Restocked(3000, 0, upTo, (int)cap) == 5000 && RotaWarehouse.Restocked(1000, 0, upTo, (int)cap) == 3000,
            "rota ware: a target import of 5000 with a limit of 2000 fills 3000 up to 5000, and 1000 only up to 3000");
        // (b) two target lines of one item, no limit, 1000 each: the second finds the first's delivery there, the warehouse holds 1000.
        upTo = 0;
        cap = 0;
        RotaWarehouse.TargetLine(1000, RotaWarehouse.Import(true, true, true, 1000, false, 0), ref upTo, ref cap);
        RotaWarehouse.TargetLine(1000, RotaWarehouse.Import(true, true, true, 1000, false, 0), ref upTo, ref cap);
        Check(RotaWarehouse.Restocked(0, 0, upTo, (int)cap) == 1000, "rota ware: two target lines of 1000 fill an empty warehouse to 1000, not 2000");
        // (b) two target lines of 10000 limited to 2000 each, 3000 there: 2000 and 2000 come, the warehouse holds 7000.
        upTo = 0;
        cap = 0;
        RotaWarehouse.TargetLine(10000, RotaWarehouse.Import(true, true, true, 10000, true, 2000), ref upTo, ref cap);
        RotaWarehouse.TargetLine(10000, RotaWarehouse.Import(true, true, true, 10000, true, 2000), ref upTo, ref cap);
        Check(RotaWarehouse.Restocked(3000, 0, upTo, (int)cap) == 7000, "rota ware: two target lines of 10000 limited to 2000 each fill 3000 to 7000");
        // A limited item with a limit of 0: the line brings nothing and sets no level.
        upTo = 0;
        cap = 0;
        RotaWarehouse.TargetLine(4000, RotaWarehouse.Import(true, true, true, 4000, true, 0), ref upTo, ref cap);
        Check(upTo == 0 && cap == 0 && RotaWarehouse.Restocked(500, 0, upTo, (int)cap) == 500, "rota ware: a target line of an item limited to 0 brings nothing");
        // A shared top-up: a quarter of the level and of the limit, as a quarter of the warehouse.
        Check(RotaWarehouse.Restocked(RotaWarehouse.Share(3000, 1, 4), 0, RotaWarehouse.Share(5000, 1, 4), RotaWarehouse.Share(2000, 1, 4)) == 1250,
            "rota ware: a quarter share of a target import tops a quarter of the warehouse up to a quarter of its level");
    }

    private static void RotaWareRuns()
    {
        var w = new RotaStockWeek();
        // Fed by a route: an empty warehouse never runs dry, and the shop sells all week.
        RotaStock fed = RotaGoods(0, target: 3000, shelf: 5000, box: 100, boxes: 100);
        fed.Fed[0] = true;
        RotaGoodsWeek(fed, RotaNoon(887), w);
        Check(w.Out[0] < 0 && w.Dry[0] == 0 && RotaLift.Of(fed, w, 0) == RotaLift.None,
            "rota ware: a product a route brings into its warehouse never runs the warehouse dry (" + w.Dry[0] + " short)");
        // The import restock counted: 700 a week from an import keeps a shop that sells 700 supplied; without it the warehouse runs dry.
        RotaStock bare = RotaGoods(0, target: 120);
        bare.Warehouse[0] = 300;
        RotaGoodsWeek(bare, RotaNoon(100), w);
        bool dryBare = RotaLift.Of(bare, w, 0) == RotaLift.Dry;
        RotaStock imported = RotaGoods(0, target: 120);
        imported.Warehouse[0] = 300;
        imported.Restock[0] = RotaWarehouse.Import(true, true, true, 700, false, 0);
        RotaGoodsWeek(imported, RotaNoon(100), w);
        Check(dryBare && w.Out[0] < 0 && w.Sold[0] == 700000, "rota ware: an import of 700 a week counted with the restock keeps the round supplied (" + w.Sold[0] / 1000 + " sold)");
        // A target import of 700 tops an empty warehouse up to 700 each Monday: the same week.
        RotaStock topped = RotaGoods(0, target: 120);
        topped.RestockTo[0] = 700;
        topped.RestockCap[0] = 700;
        RotaGoodsWeek(topped, RotaNoon(100), w);
        Check(w.Out[0] < 0 && w.Sold[0] == 700000, "rota ware: a target import of 700 fills the warehouse up to 700 on a Monday");
        // Shared: the shop with a quarter of the targets gets a quarter of the warehouse and runs dry, the whole would not.
        RotaStock whole = RotaGoods(0, target: 120);
        whole.Warehouse[0] = 1200;
        whole.Restock[0] = 700;
        RotaGoodsWeek(whole, RotaNoon(100), w);
        bool wholeLasts = w.Out[0] < 0;
        RotaStock quarter = RotaGoods(0, target: 120);
        quarter.Warehouse[0] = RotaWarehouse.Share(1200, 1000, 4000);
        quarter.Restock[0] = RotaWarehouse.Share(700, 1000, 4000);
        RotaGoodsWeek(quarter, RotaNoon(100), w);
        Check(wholeLasts && w.Dry[0] > 0 && RotaLift.Of(quarter, w, 0) == RotaLift.Dry,
            "rota ware: a shop with a quarter of a warehouse's targets gets a quarter of it and runs dry where the whole would last");
    }

    // The game-bound read: imports and supply contracts in the restock, the share by targets, an inbound route marks the product, and Drop keeps it.
    private static void RotaWareSource()
    {
        string stock = CompanySource("RotaGame.Stock.cs");
        string ware = CompanySource("RotaGame.Ware.cs");
        Check(InOrder(CompanyMethod(stock, "private static void ReadRounds("), "StockCounted.Clear();", "if ((counted & (1u << p)) == 0)",
                "WarehouseRead(stock, p, warehouse, target.itemName, reg.Address)"),
            "rota ware: a warehouse two rounds come from is counted once for a product");
        Check(InOrder(CompanyMethod(stock, "private static void ReadRounds("), "ReadRoutes(plans);", "int most = PlanServes[i];", "ClearRoutes();")
              && !CompanyMethod(stock, "private static void ReadRounds(").Contains("MaxDestinations"),
            "rota ware: a shop's read goes over the routes once and asks each plan's stops of the game once");
        string read = CompanyMethod(ware, "private static void WarehouseRead(");
        Check(InOrder(read, "stock.Fed[p] |= WareFed.Contains((warehouse.Address, p))", "WareTargets.TryGetValue((warehouse.Address, p)",
                "StopTargets.TryGetValue((warehouse.Address, shop, p)",
                "RotaWarehouse.Share(BuildingHelper.CountTotalResourcesInStock(warehouse, item, false), mine, all)",
                "RotaWarehouse.Share(adds, mine, all)", "RotaWarehouse.Share(upTo, mine, all)", "RotaWarehouse.Share(cap, mine, all)"),
            "rota ware: the stock and what comes in are this shop's share by targets, and a route into the warehouse marks the product");
        string restocks = CompanyMethod(ware, "private static void Restocks(");
        Check(InOrder(restocks, "Save.DeliveryContracts", "Save.importPartnerships", "EmployeeHelper.GetEmployeeById(plan.employeeInstanceId, false)",
                "assignedWarehouse == warehouse.Address", "limits && DeliveryHelper.ShouldLimitImporterMaxAmount(item, plan.importAddress)", "RotaWarehouse.Import(",
                "RotaWarehouse.TargetLine(line.amount, units, ref upTo, ref most)", "CompanyBridges.SupplyComingAt(warehouse, item, Save.Day, Save.Day + 6)")
              && !restocks.Contains("PurchasingAgentInstance"),
            "rota ware: the restock counts the warehouse's contracts, its imports and the supply contracts' week, target imports as a level and a limit");
        string routes = CompanyMethod(ware, "private static void ReadRoutes(");
        Check(InOrder(routes, "AtWork(plan)", "GoingPublic.Mine(", "plan.MaxDestinations", "stop.deliveryTargetAddress != plan.targetAddress",
                "WareFed.Add((stop.deliveryTargetAddress, p))", "if (!plan.isFactory)"),
            "rota ware: a route of the player's from a factory or another warehouse with a stop at the warehouse feeds it");
        Check(stock.Contains("stock.Fed[to] = stock.Fed[p];") && stock.Contains("stock.RestockTo[to] = stock.RestockTo[p];")
              && stock.Contains("stock.RestockCap[to] = stock.RestockCap[p];"),
            "rota ware: a dropped product's place keeps the route mark and the top-up");
        Check(CompanySource("CompanyApp.RotaPlans.cs").Contains("RotaWarehouse.Restocked(0, s.Restock[p], s.RestockTo[p], s.RestockCap[p])"),
            "rota ware: the dry text names this shop's share of what comes in a week");
        Check(RotaFixValues("reallife_guide_economy_rota", "factories", "between warehouses"),
            "rota ware: the guide says the rota does not plan factories or routes between warehouses");
    }
}
