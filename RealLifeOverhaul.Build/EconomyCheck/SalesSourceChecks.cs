using System;

// The weekly sales overview's game side (Economy/Sales/SalesGame.cs, Economy/Company/CompanyDirector.Sales.cs), read as source:
// the week's window, the player's own businesses only, one pass over the vehicles, a buffer change built from what was read,
// and the save's line. Each rule is shown to fail for a variant that breaks it.
internal static partial class Program
{
    private static void SalesSources()
    {
        string game = ModSource(@"Economy\Sales\SalesGame.cs").Replace("\r\n", "\n");
        string dir = SurveySource("CompanyDirector.Sales.cs");
        string main = SurveySource("CompanyDirector.cs"), day = SurveySource("CompanyDirector.Day.cs");
        Check(game.Length > 0 && dir.Length > 0, "sales source: SalesGame.cs and CompanyDirector.Sales.cs are there");

        // The window: the last 7 full days, Day-7 to Day-1, as the game's ProductsSoldLastWeek.
        SalesRule("the week starts at Day-7", game,
            c => MemberText(c, "private static bool InWeek(").Contains("dayNumber >= day - 7"),
            "dayNumber >= day - 7", "dayNumber >= day - 8");
        SalesRule("the week ends at Day-1, today's partial day left out", game,
            c => MemberText(c, "private static bool InWeek(").Contains("dayNumber <= day - 1") || MemberText(c, "private static bool InWeek(").Contains("dayNumber < day"),
            "dayNumber <= day - 1", "dayNumber <= day");
        SalesRule("the walk over a week's entries keeps only the window", game,
            c => MemberText(c, "private static void Week(").Contains("!InWeek(e.dayNumber, day)"),
            "!InWeek(e.dayNumber, day)", "false");
        SalesRule("ReadLines reads the week of the player's own rented businesses only", game,
            c => MemberText(c, "public static void ReadLines(").Contains("if (!GoingPublic.Mine(reg)") && MemberText(c, "public static void ReadLines(").Contains("Week(reg, day);"),
            "if (!GoingPublic.Mine(reg)", "if (reg == null");
        SalesRule("ReadService reads the same week of the same businesses", game,
            c => MemberText(c, "public static void ReadService(").Contains("if (!GoingPublic.Mine(reg)") && MemberText(c, "public static void ReadService(").Contains("Week(reg, day);"),
            "Week(reg, day);\n                for (int k = 0; k < Items.Count; k++)", "for (int k = 0; k < Items.Count; k++)");
        SalesRule("ReadLines and ReadService leave factories out: their order history is exports alone, not sales", game,
            c => MemberText(c, "public static void ReadLines(").Contains("|| reg.businessTypeName == FactoryType)")
                 && MemberText(c, "public static void ReadService(").Contains("|| reg.businessTypeName == FactoryType)"),
            "reg.orderHistory == null || reg.businessTypeName == FactoryType)", "reg.orderHistory == null)");
        SalesRule("ReadTypes offers no buffer for the factory, which sells nothing", game,
            c => !MemberText(c, "public static void ReadTypes(").Contains("FactoryType"),
            "if (BusinessTypeHelper.GetAllProducts(", "if (reg.businessTypeName == FactoryType || BusinessTypeHelper.GetAllProducts(");
        SalesRule("ReadRecipes reads the machines of the player's own rented buildings only", game,
            c => MemberText(c, "public static void ReadRecipes(").Contains("if (!GoingPublic.Mine(reg)"),
            "if (!GoingPublic.Mine(reg) || reg.itemInstances == null)\n                {\n                    continue;\n                }\n                foreach (ItemInstance instance",
            "foreach (ItemInstance instance");
        SalesRule("ReadStock reads the player's own rented buildings only", game,
            c => MemberText(c, "public static void ReadStock(").Contains("if (!GoingPublic.Mine(reg)"),
            "if (!GoingPublic.Mine(reg) || reg.Address == null)", "if (reg == null || reg.Address == null)");
        SalesRule("a business is keyed by its address, the same key everywhere", game,
            c => c.Contains("public static string KeyOf(BuildingRegistration reg) => reg == null ? string.Empty : LogisticsGame.Key(reg.Address);")
                 && MemberText(c, "public static void ReadLines(").Contains("string business = KeyOf(reg);"),
            "string business = KeyOf(reg);", "string business = reg.BusinessName;");

        // On hand: one pass over the buildings, then the vehicles once, outside the building loop.
        SalesRule("ReadStock walks the vehicles once, after the building loop", game,
            c => Occurs(c, "CountParked(") == 2 && MemberText(c, "public static void ReadStock(").Contains("\n            CountParked(save, into);")
                 && !MemberText(c, "private static void CountHeld(").Contains("VehicleInstances") && Occurs(MemberText(c, "private static void CountParked("), "VehicleInstances") == 1,
            "                CountHeld(reg, into);", "                CountHeld(reg, into);\n                CountParked(save, into);");
        SalesRule("a vehicle counts when parked at one of the player's rented places, the one driven left out", game,
            c => MemberText(c, "private static void CountParked(").Contains("v.id == save.ActiveVehicleId || !Spots.Contains(Spot(v.streetName, v.streetNumber))"),
            "v.id == save.ActiveVehicleId || ", string.Empty);
        SalesRule("the building pass counts what the game counts as stock (CountTotalResourcesInStock)", game,
            c => MemberText(c, "private static bool Counted(").Contains("TagRef.Itemtag.isstockcontainer") && MemberText(c, "private static bool Counted(").Contains("TagRef.Itemtag.iswarehousestorage")
                 && MemberText(c, "private static bool Counted(").Contains("(ItemType.PointOfSale | ItemType.ShowcaseShelf)"),
            "TagRef.Itemtag.iswarehousestorage", "TagRef.Itemtag.isbox");

        // Recipes: the base output, machines grouped by recipe id, items the game does not know left out.
        SalesRule("a recipe's output amount is its base output, skill scaling ignored", game,
            c => MemberText(c, "private static SalesRecipe Recipe(").Contains("OutputAmount = recipe.output.amount") && !c.Contains("GetScaledOutputAmount"),
            "OutputAmount = recipe.output.amount", "OutputAmount = recipe.GetScaledOutputAmount(1f)");
        SalesRule("a recipe with an item the game does not know is left out", game,
            c => MemberText(c, "private static SalesRecipe Recipe(").Contains("if (!Known(recipe.output.item))") && MemberText(c, "private static SalesRecipe Recipe(").Contains("if (!Known(name))"),
            "if (!Known(name))", "if (name == null)");
        SalesRule("machines with the same recipe are one recipe with their count", game,
            c => MemberText(c, "public static void ReadRecipes(").Contains("found.Machines++;"),
            "found.Machines++;", string.Empty);

        // The director: the tab, the sheet built from the cache on a buffer change, the save's line.
        Check(dir.Contains("public const int TabSales = 7;"), "sales director: the Sales tab is the 8th (7)");
        SalesRule("SetSalesBuffer builds the sheet from the lines, recipes and stock read before, without reading the game", dir,
            c => MemberText(c, "public void SetSalesBuffer(").Contains("_sales = SalesSheet.Build(_salesLines, _salesRecipes, _salesStock, _salesService, _salesBuffers);")
                 && !MemberText(c, "public void SetSalesBuffer(").Contains("SalesGame.Read") && !MemberText(c, "public void SetSalesBuffer(").Contains("SalesRead("),
            "_sales = SalesSheet.Build(", "SalesRead();\n                _sales = SalesSheet.Build(");
        SalesRule("SetSalesBuffer puts the percent inside its bounds through SalesBuffers.Clamp", dir,
            c => MemberText(c, "public void SetSalesBuffer(").Contains("int p = SalesBuffers.Clamp(percent);"),
            "int p = SalesBuffers.Clamp(percent);", "int p = percent;");
        SalesRule("SetSalesBuffer with no type sets the global buffer, -1 removes a type's override", dir,
            c => SurveyOrder(MemberText(c, "public void SetSalesBuffer("), "if (type == null)", "_salesBuffers.All = percent < 0 ? SalesBuffers.Default : p;", "else if (percent < 0)",
                "_salesBuffers.ByType.Remove(type);", "_salesBuffers.ByType[type] = p;"),
            "else if (percent < 0)", "else if (percent < -1)");
        SalesRule("a global buffer set to -1 goes back to the default, not to 0", dir,
            c => MemberText(c, "public void SetSalesBuffer(").Contains("_salesBuffers.All = percent < 0 ? SalesBuffers.Default : p;"),
            "percent < 0 ? SalesBuffers.Default : p;", "p;");
        SalesRule("no sheet, no types to set a buffer for", dir,
            c => MemberText(c, "public IReadOnlyList<string> SalesTypes").Contains("return Sales != null ? _salesTypes : Array.Empty<string>();"),
            "Sales != null ? _salesTypes : Array.Empty<string>()", "_salesTypes");
        SalesRule("a load clears an earlier fault, as the leases do", dir,
            c => SurveyOrder(MemberText(c, "private void SalesLoad("), "_sales = null;", "_salesBroken = false;", "_salesBuffers = SalesStore.Load("),
            "            _salesBroken = false;\n", string.Empty);
        SalesRule("a delivery bag or box that holds other cargo is not counted as a stray unit under its own name", game,
            c => MemberText(c, "private static void Add(").Contains("cargo.nestedCargoInstances != null && cargo.nestedCargoInstances.Count > 0"),
            "cargo.nestedCargoInstances != null && cargo.nestedCargoInstances.Count > 0", "false");
        SalesRule("the read takes every part from the game, then builds", dir,
            c => SurveyOrder(MemberText(c, "private void SalesRead("), "SalesGame.ReadLines(_salesLines, day);", "SalesGame.ReadRecipes(_salesRecipes);", "SalesGame.ReadStock(_salesStock);",
                "SalesGame.ReadService(_salesService, day);", "SalesGame.ReadTypes(_salesTypes, _salesLines);", "_sales = SalesSheet.Build("),
            "SalesGame.ReadStock(_salesStock);", string.Empty);
        SalesRule("the save writes the buffers under SalesStore.Key", dir,
            c => MemberText(c, "private void SalesSave(").Contains("save.modData[SalesStore.Key] = SalesStore.Write(_salesBuffers);"),
            "save.modData[SalesStore.Key]", "save.modData[\"reallife:sale\"]");
        SalesRule("a line that could not be read is not written over until the player sets a buffer", dir,
            c => MemberText(c, "private void SalesSave(").Contains("if (_salesUnread || _salesBuffers == null")
                 && SurveyOrder(MemberText(c, "public void SetSalesBuffer("), "if (_salesUnread)", "SaveLines.Release(", "_salesUnread = false;"),
            "if (_salesUnread || _salesBuffers == null", "if (_salesBuffers == null");
        SalesRule("the load reads the line through SalesStore.Load and notes when it was kept unread (SaveLines)", dir,
            c => SurveyOrder(MemberText(c, "private void SalesLoad("), "_salesBuffers = SalesStore.Load(save.modData, out int version);",
                "_salesUnread = SaveLines.IsKept(save.modData, SalesStore.Key);"),
            "_salesUnread = SaveLines.IsKept(save.modData, SalesStore.Key);", "_salesUnread = false;");
        SalesRule("the director loads the buffers at start-up", main,
            c => SurveyOrder(MemberText(c, "private void StartUp("), "HierarchyLoad(save);", "SalesLoad(save);", "BuildAlerts(today);"),
            "SalesLoad(save);", string.Empty);
        SalesRule("the director saves the buffers with its other lines", day,
            c => SurveyOrder(MemberText(c, "private void Write("), "HierarchySave(save);", "SalesSave(save);"),
            "SalesSave(save);", string.Empty);
        SalesRule("the director's day builds the sheet again, once", day,
            c => Occurs(MemberText(c, "private void RunDay("), "SalesDay(day);") == 1,
            "SalesDay(day);", string.Empty);
        SalesRule("the sheet is built on first use and again on a new day", dir,
            c => MemberText(c, "public SalesSheet Sales").Contains("if (_sales == null || _salesDay != Save.Day)"),
            "if (_sales == null || _salesDay != Save.Day)", "if (_sales == null)");
    }

    private static void SalesRule(string what, string code, Func<string, bool> rule, string from, string to)
    {
        string variant = code.Replace(from, to);
        Check(rule(code), "sales source: " + what);
        Check(variant != code && !rule(variant), "sales source: a variant breaking it is found (" + what + ")");
    }
}
