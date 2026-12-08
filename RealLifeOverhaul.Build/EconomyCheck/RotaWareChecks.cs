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
        Check(RotaWarehouse.Restocked(100, 400, 0) == 500 && RotaWarehouse.Restocked(100, 0, 1000) == 1000 && RotaWarehouse.Restocked(1500, 0, 1000) == 1500
              && RotaWarehouse.Restocked(300, 400, 600) == 700,
            "rota ware: on a Monday contracts and imports add to the warehouse, a target import tops it up to its amount after them");
        Check(RotaWarehouse.Import(true, true, true, 1500, 0) == 1500 && RotaWarehouse.Import(true, true, true, 1500, 1000) == 1000
              && RotaWarehouse.Import(false, true, true, 1500, 0) == 0 && RotaWarehouse.Import(true, false, true, 1500, 0) == 0
              && RotaWarehouse.Import(true, true, false, 1500, 0) == 0 && RotaWarehouse.Import(true, true, true, -3, 0) == 0,
            "rota ware: an import counts each week while it is on, repeats and has its purchasing agent, at most the importer's limit");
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
        imported.Restock[0] = RotaWarehouse.Import(true, true, true, 700, 0);
        RotaGoodsWeek(imported, RotaNoon(100), w);
        Check(dryBare && w.Out[0] < 0 && w.Sold[0] == 700000, "rota ware: an import of 700 a week counted with the restock keeps the round supplied (" + w.Sold[0] / 1000 + " sold)");
        // A target import of 700 tops an empty warehouse up to 700 each Monday: the same week.
        RotaStock topped = RotaGoods(0, target: 120);
        topped.RestockTo[0] = 700;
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
        string read = CompanyMethod(ware, "private static void WarehouseRead(");
        Check(InOrder(read, "stock.Fed[p] |= Inbound(warehouse, item)", "Served(warehouse, item, shop, out long mine)",
                "RotaWarehouse.Share(BuildingHelper.CountTotalResourcesInStock(warehouse, item, false), mine, all)",
                "RotaWarehouse.Share(adds, mine, all)", "RotaWarehouse.Share(upTo, mine, all)"),
            "rota ware: the stock and what comes in are this shop's share by targets, and a route into the warehouse marks the product");
        string restocks = CompanyMethod(ware, "private static void Restocks(");
        Check(InOrder(restocks, "Save.DeliveryContracts", "Save.importPartnerships", "assignedWarehouse == warehouse.Address", "RotaWarehouse.Import(",
                "CompanyBridges.SupplyComingAt(warehouse, item, Save.Day, Save.Day + 6)"),
            "rota ware: the restock counts the warehouse's contracts, its imports and the supply contracts' week");
        string inbound = CompanyMethod(ware, "private static bool Inbound(");
        Check(inbound.Contains("plan.targetAddress == warehouse.Address") && inbound.Contains("GoingPublic.Mine(") && inbound.Contains("AtWork(plan)")
              && inbound.Contains("plan.MaxDestinations") && !inbound.Contains("isFactory"),
            "rota ware: a route of the player's from a factory or another warehouse with a stop at the warehouse feeds it");
        Check(stock.Contains("stock.Fed[to] = stock.Fed[p];") && stock.Contains("stock.RestockTo[to] = stock.RestockTo[p];"),
            "rota ware: a dropped product's place keeps the route mark and the top-up");
        Check(CompanySource("CompanyApp.RotaPlans.cs").Contains("RotaWarehouse.Restocked(0, s.Restock[p], s.RestockTo[p])"),
            "rota ware: the dry text names this shop's share of what comes in a week");
        Check(RotaFixValues("reallife_guide_economy_rota", "factories", "between warehouses"),
            "rota ware: the guide says the rota does not plan factories or routes between warehouses");
    }
}
