using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;

// The weekly sales overview's game-free core (Scripts/Economy/Sales): a week's sales summed per item, each business type's
// buffer, the recipes of made goods resolved down to what must be bought, service goods left out, and the buffers' line in
// the save. Values are exact; the figures are rounded up once, at the end.
internal static partial class Program
{
    private static void SalesChecks()
    {
        SalesSums();
        SalesChains();
        SalesEdges();
        SalesBufferChecks();
        SalesStoreChecks();
        SalesSources();
        SalesTab();
        SalesOrderChecks();
    }

    private static SaleLine SLine(string business, string type, string item, int units, float revenue = 0f)
    {
        return new SaleLine { Business = business, Type = type, Item = item, Units = units, Revenue = revenue };
    }

    // inputs as name, amount, name, amount ...
    private static SalesRecipe SRecipe(string id, int machines, string output, float outAmount, params object[] inputs)
    {
        var names = new string[inputs.Length / 2];
        var amounts = new float[inputs.Length / 2];
        for (int i = 0; i < names.Length; i++)
        {
            names[i] = (string)inputs[2 * i];
            amounts[i] = Convert.ToSingle(inputs[2 * i + 1]);
        }
        return new SalesRecipe { Id = id, Machines = machines, Output = output, OutputAmount = outAmount, Inputs = names, InputAmounts = amounts };
    }

    private static SalesSheet SBuild(SaleLine[] lines, SalesRecipe[] recipes = null, SalesBuffers buffers = null, Dictionary<string, int> onHand = null, string[] service = null)
    {
        return SalesSheet.Build(lines, recipes ?? new SalesRecipe[0], onHand ?? new Dictionary<string, int>(), service ?? new string[0], buffers ?? new SalesBuffers());
    }

    private static SalesRow SRow(SalesSheet sheet, string item)
    {
        for (int i = 0; i < sheet.Rows.Count; i++)
        {
            if (sheet.Rows[i].Item == item)
            {
                return sheet.Rows[i];
            }
        }
        return null;
    }

    private static string SDump(SalesSheet sheet)
    {
        var t = new System.Text.StringBuilder();
        for (int i = 0; i < sheet.Rows.Count; i++)
        {
            SalesRow r = sheet.Rows[i];
            t.Append(r.Item).Append('|').Append(r.Source).Append('|').Append(r.Sold).Append('|').Append(r.Businesses).Append('|').Append(r.Used).Append('|').Append(r.Need).Append(';');
        }
        return t.ToString();
    }

    private static void SalesSums()
    {
        SalesSheet sums = SBuild(new[] { SLine("shopA", "Electronics", "Phone", 100, 5000f), SLine("shopB", "Supermarket", "Phone", 50, 2500f) });
        SalesRow phone = SRow(sums, "Phone");
        Check(sums.Rows.Count == 1 && phone != null, "SoldSumsAcrossBusinesses: one row per item");
        Check(phone.Sold == 150 && phone.Businesses == 2 && phone.Need == 180, "SoldSumsAcrossBusinesses: 150 sold, 2 businesses, need 180 at 20 %");
        Check(Math.Abs(phone.Revenue - 7500f) < 0.01f && phone.Source == SalesSource.Bought && !phone.Service, "SoldSumsAcrossBusinesses: revenue summed, bought, not a service");
        Check(phone.Types.Length == 2 && phone.Types[0] == "Electronics" && phone.Types[1] == "Supermarket", "SoldSumsAcrossBusinesses: types listed in order");
        Check(sums.NeedOf("Phone") == 180 && !sums.Makes("Phone"), "SoldSumsAcrossBusinesses: NeedOf and Makes");

        var typed = new SalesBuffers();
        typed.ByType["Electronics"] = 40;
        SalesSheet bat = SBuild(new[] { SLine("elecShop", "Electronics", "Battery", 100), SLine("superShop", "Supermarket", "Battery", 100) }, null, typed);
        Check(bat.NeedOf("Battery") == 260, "TypeBufferAppliesToItsBusinesses: need 260");
        Check(bat.NeedIn("Battery", "elecShop") == 140 && bat.NeedIn("Battery", "superShop") == 120, "TypeBufferAppliesToItsBusinesses: each business's own need");
        Check(bat.NeedIn("Battery", "nobody") == -1 && bat.NeedIn("Nothing", "elecShop") == -1, "TypeBufferAppliesToItsBusinesses: unknown business or item is -1");

        SalesSheet once = SBuild(new[] { SLine("a", "T", "Pin", 1), SLine("b", "T", "Pin", 1), SLine("c", "T", "Pin", 1) });
        Check(once.NeedOf("Pin") == 4, "RoundsOnceAtTheEnd: three single units at 20 % need 4, not 6");
        Check(once.NeedIn("Pin", "a") == 2, "RoundsOnceAtTheEnd: one business alone rounds its own 1.2 up to 2");

        SalesSheet same = SBuild(new[] { SLine("a", "T", "Pin", 3), SLine("a", "T", "Pin", 2) });
        Check(SRow(same, "Pin").Businesses == 1 && SRow(same, "Pin").Sold == 5 && same.NeedIn("Pin", "a") == 6, "one business twice counts once, its lines summed");

        SalesSheet none = SBuild(new SaleLine[0]);
        Check(none.Rows.Count == 0 && none.NeedOf("X") == -1 && none.NeedIn("X", "b") == -1 && !none.Makes("X"), "NoLinesNoRows: empty week, lookups -1");
        SalesSheet nulls = SalesSheet.Build(null, null, null, null, null);
        Check(nulls.Rows.Count == 0, "NoLinesNoRows: null inputs are an empty sheet");
        SalesSheet zero = SBuild(new[] { SLine("a", "T", "Pin", 0) });
        Check(zero.Rows.Count == 1 && zero.NeedOf("Pin") == 0, "a line of 0 units needs nothing, no division by zero");
    }

    private static void SalesChains()
    {
        SalesRecipe[] chain =
        {
            SRecipe("r1", 1, "Phone", 1f, "Copper", 2f, "Chip", 1f),
            SRecipe("r2", 1, "Chip", 1f, "Plastic", 3f),
        };
        SalesSheet s = SBuild(new[] { SLine("shop", "Electronics", "Phone", 100) }, chain);
        SalesRow phone = SRow(s, "Phone");
        SalesRow chip = SRow(s, "Chip");
        Check(phone.Source == SalesSource.Made && phone.Need == 120 && phone.Used == 0, "ResolvesMadeChain: Phone made, need 120");
        Check(chip.Source == SalesSource.Made && chip.Used == 120 && chip.Need == 120 && chip.Sold == 0, "ResolvesMadeChain: Chip made, used 120, need 120");
        Check(SRow(s, "Copper").Source == SalesSource.Bought && SRow(s, "Copper").Need == 240, "ResolvesMadeChain: Copper bought, need 240");
        Check(SRow(s, "Plastic").Source == SalesSource.Bought && SRow(s, "Plastic").Need == 360, "ResolvesMadeChain: Plastic bought, need 360");
        Check(s.NeedIn("Phone", "shop") == -1 && s.Makes("Phone") && s.Makes("Chip") && !s.Makes("Copper"), "ResolvesMadeChain: made goods have no per-business need");
        Check(s.Rows.Count == 4 && SRow(s, "Copper").Businesses == 0 && SRow(s, "Copper").Types.Length == 0, "ResolvesMadeChain: inputs are rows without sales");

        SalesSheet partial = SBuild(new[] { SLine("shop", "Electronics", "Phone", 100) }, new[] { chain[0] });
        Check(SRow(partial, "Chip").Source == SalesSource.Bought && SRow(partial, "Chip").Need == 120 && SRow(partial, "Plastic") == null, "UnmadeIntermediateIsBought: Chip bought, no Plastic row");

        var none = new SalesBuffers { All = 0 };
        SalesSheet gadget = SBuild(new[] { SLine("shop", "T", "Gadget", 10) }, new[] { SRecipe("g", 1, "Gadget", 2f, "Copper", 3f) }, none);
        Check(SRow(gadget, "Copper").Need == 15, "OutputAmountScales: 10 gadgets from batches of 2 need 15 copper");

        // a made good that is sold and also an ingredient
        SalesSheet both = SBuild(new[] { SLine("shop", "T", "Chip", 10), SLine("shop", "T", "Phone", 10) }, chain, none);
        Check(SRow(both, "Chip").Sold == 10 && SRow(both, "Chip").Used == 10 && SRow(both, "Chip").Need == 20 && SRow(both, "Plastic").Need == 60, "a made good sold and used: own sales plus use");

        // two roots needing the same ingredient add up
        SalesSheet shared = SBuild(new[] { SLine("shop", "T", "A", 10), SLine("shop", "T", "B", 10) },
            new[] { SRecipe("a", 1, "A", 1f, "Cu", 1f), SRecipe("b", 1, "B", 1f, "Cu", 2f) }, none);
        Check(SRow(shared, "Cu").Need == 30, "an ingredient of two made goods adds up");

        // rounding happens once on the final figure
        SalesSheet frac = SBuild(new[] { SLine("shop", "T", "A", 1), SLine("shop", "T", "B", 1) },
            new[] { SRecipe("a", 1, "A", 1f, "Cu", 0.3f), SRecipe("b", 1, "B", 1f, "Cu", 0.3f) }, none);
        Check(SRow(frac, "Cu").Need == 1, "ingredient pieces are summed before the one rounding up");
    }

    private static void SalesEdges()
    {
        SalesRecipe[] many =
        {
            SRecipe("b", 2, "Phone", 1f, "Copper", 2f),
            SRecipe("a", 1, "Phone", 1f, "Gold", 5f),
        };
        var none = new SalesBuffers { All = 0 };
        SalesSheet most = SBuild(new[] { SLine("s", "T", "Phone", 10) }, many, none);
        Check(SRow(most, "Copper") != null && SRow(most, "Copper").Need == 20 && SRow(most, "Gold") == null, "MostMachinesRecipeWins: the one on more machines");
        SalesRecipe[] tie =
        {
            SRecipe("b", 1, "Phone", 1f, "Copper", 2f),
            SRecipe("a", 1, "Phone", 1f, "Gold", 5f),
        };
        SalesSheet ties = SBuild(new[] { SLine("s", "T", "Phone", 10) }, tie, none);
        Check(SRow(ties, "Gold") != null && SRow(ties, "Gold").Need == 50 && SRow(ties, "Copper") == null, "MostMachinesRecipeWins: a tie goes to the lower id");

        SalesRecipe[] loop = { SRecipe("1", 1, "A", 1f, "B", 1f), SRecipe("2", 1, "B", 1f, "A", 1f) };
        SalesSheet c1 = SBuild(new[] { SLine("s", "T", "A", 10) }, loop, none);
        SalesSheet c2 = SBuild(new[] { SLine("s", "T", "A", 10) }, loop, none);
        Check(SDump(c1) == SDump(c2) && c1.Rows.Count == 2, "CycleTerminates: returns, the same twice");
        Check(SRow(c1, "A").Need == 20 && SRow(c1, "A").Used == 10 && SRow(c1, "B").Need == 10, "CycleTerminates: the item met again on the path counts as bought, figures set");
        SalesSheet self = SBuild(new[] { SLine("s", "T", "A", 10) }, new[] { SRecipe("1", 1, "A", 1f, "A", 1f) }, none);
        Check(SRow(self, "A").Need == 20, "a recipe that needs its own output terminates");

        SalesSheet zero = SBuild(new[] { SLine("s", "T", "Phone", 10) }, new[] { SRecipe("z", 1, "Phone", 0f, "Copper", 2f) }, none);
        Check(SRow(zero, "Phone").Source == SalesSource.Bought && SRow(zero, "Copper") == null && !zero.Makes("Phone"), "ZeroOutputIsNotMade: output stays bought");
        SalesSheet zeroLoses = SBuild(new[] { SLine("s", "T", "Phone", 10) }, new[] { SRecipe("z", 5, "Phone", 0f, "Gold", 2f), SRecipe("y", 1, "Phone", 1f, "Copper", 2f) }, none);
        Check(SRow(zeroLoses, "Copper") != null && SRow(zeroLoses, "Gold") == null, "a recipe with no output never beats a good one");

        SalesSheet bad = SBuild(new[] { SLine("s", "T", "Phone", 10) }, new[] { new SalesRecipe { Id = "x", Output = "Phone", OutputAmount = 1f, Machines = 1 }, new SalesRecipe { Id = "y", Output = null, OutputAmount = 1f, Inputs = new[] { "Cu" }, InputAmounts = new[] { 1f } } }, none);
        Check(bad.Rows.Count == 1 && SRow(bad, "Phone").Need == 10, "recipes without inputs or output name do no harm");
        SalesSheet nothing = SBuild(new[] { SLine("s", "T", "Phone", 10) }, new[] { SRecipe("w", 1, "Phone", 1f, "Cu", 0f, "Zn", -1f) }, none);
        Check(nothing.Rows.Count == 1, "an ingredient amount of 0 or less adds no row");

        var service = new[] { "Haircut" };
        var onHand = new Dictionary<string, int> { { "Haircut", 9 }, { "Phone", 7 } };
        SalesSheet sv = SBuild(new[] { SLine("salon", "Salon", "Haircut", 50), SLine("shop", "T", "Phone", 10) }, null, null, onHand, service);
        SalesRow cut = SRow(sv, "Haircut");
        Check(cut.Sold == 50 && cut.Need == 0 && cut.OnHand == 0 && cut.Service && sv.NeedOf("Haircut") == -1, "ServiceHasNoNeed");
        Check(sv.NeedIn("Haircut", "salon") == -1 && !SRow(sv, "Phone").Service, "ServiceHasNoNeed: no per-business need either");

        var hand = new Dictionary<string, int> { { "Phone", 7 }, { "Chip", 3 }, { "Stray", 4 } };
        SalesSheet oh = SBuild(new[] { SLine("shop", "T", "Phone", 100) }, new[] { SRecipe("r", 1, "Phone", 1f, "Chip", 1f, "Plastic", 1f) }, null, hand);
        Check(SRow(oh, "Phone").OnHand == 7 && SRow(oh, "Chip").OnHand == 3 && SRow(oh, "Plastic").OnHand == 0 && SRow(oh, "Stray") == null, "OnHandCopied: stock copied, missing is 0, stock of unsold goods adds no row");
    }

    private static void SalesBufferChecks()
    {
        Check(SalesBuffers.Clamp(-5) == 0 && SalesBuffers.Clamp(203) == 200 && SalesBuffers.Clamp(22) == 20 && SalesBuffers.Clamp(23) == 25, "BuffersClamp: 0 to 200, snapped to 5");
        Check(SalesBuffers.Clamp(0) == 0 && SalesBuffers.Clamp(200) == 200 && SalesBuffers.Clamp(1000) == 200 && SalesBuffers.Clamp(2) == 0 && SalesBuffers.Clamp(3) == 5, "BuffersClamp: ends and halves");
        var b = new SalesBuffers();
        Check(b.All == 20 && SalesBuffers.Default == 20 && SalesBuffers.Most == 200 && SalesBuffers.Step == 5 && b.For("Shop") == 20 && b.For(null) == 20, "the default buffer is 20 %");
        b.ByType["Shop"] = 0;
        Check(b.For("Shop") == 0 && b.For("Other") == 20, "a type's override, 0 included, beats the global buffer");
    }

    private static void SalesStoreChecks()
    {
        var b = new SalesBuffers { All = 35 };
        b.ByType["Electronics"] = 40;
        b.ByType["Factory"] = 0;
        b.ByType["Odd^Type|%"] = 15;
        string line = SalesStore.Write(b);
        var data = new Dictionary<string, string> { { SalesStore.Key, line } };
        SalesBuffers back = SalesStore.Load(data, out int version);
        Check(version == 1 && back.All == 35 && back.ByType.Count == 3 && back.ByType["Electronics"] == 40 && back.ByType["Factory"] == 0 && back.ByType["Odd^Type|%"] == 15, "StoreRoundTrip: All and overrides come back");
        Check(SalesStore.Write(back) == line && !SaveLines.IsKept(data, SalesStore.Key), "StoreRoundTrip: the same line again, nothing kept");
        Check(SalesStore.Key == "reallife:sales", "StoreRoundTrip: the key");

        SalesBuffers missing = SalesStore.Load(new Dictionary<string, string>(), out int v0);
        Check(missing.All == 20 && missing.ByType.Count == 0 && v0 == 0, "StoreRoundTrip: a missing key gives the defaults");
        SalesBuffers nul = SalesStore.Load(null, out int vn);
        Check(nul.All == 20 && nul.ByType.Count == 0 && vn == 0, "StoreRoundTrip: no dictionary gives the defaults");

        var junk = new Dictionary<string, string> { { SalesStore.Key, "what is this" } };
        SalesBuffers bad = SalesStore.Load(junk, out int vb);
        Check(bad.All == 20 && bad.ByType.Count == 0 && vb == 0 && SaveLines.IsKept(junk, SalesStore.Key) && junk[SalesStore.Key] == "what is this", "StoreRoundTrip: an unreadable line gives the defaults and is kept as it is");

        var later = new Dictionary<string, string> { { SalesStore.Key, "v=9^a:35" } };
        SalesBuffers newer = SalesStore.Load(later, out int vl);
        Check(newer.All == 20 && newer.ByType.Count == 0 && vl == 9 && SaveLines.IsKept(later, SalesStore.Key), "StoreRoundTrip: an unknown version gives the defaults, says its version and is kept");

        var wild = new Dictionary<string, string> { { SalesStore.Key, "v=1^a:999^t:A|-7;B|x;C|23;|5" } };
        SalesBuffers clamped = SalesStore.Load(wild, out _);
        Check(clamped.All == 200 && clamped.ByType["A"] == 0 && !clamped.ByType.ContainsKey("B") && clamped.ByType["C"] == 25, "StoreRoundTrip: figures read are put inside their bounds, a bad record is skipped");
        var bare = new Dictionary<string, string> { { SalesStore.Key, "v=1" } };
        SalesBuffers defaults = SalesStore.Load(bare, out int vd);
        Check(defaults.All == 20 && defaults.ByType.Count == 0 && vd == 1, "StoreRoundTrip: a line with no parts reads as the defaults");
        Check(SalesStore.Write(new SalesBuffers()) == "v=1^a:20", "StoreRoundTrip: the default line");
    }
}
