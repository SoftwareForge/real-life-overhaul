using System;
using System.Collections.Generic;
using System.Globalization;
using BigAmbitions.Factories.Recipes;
using BigAmbitions.Items;
using BigAmbitions.Tags;
using Entities;
using Helpers;
using Localizor;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The weekly sales overview's reads of the game: a week of sales of the player's rented businesses, the recipes set on their
    /// machines, the stock in their buildings and at their doors, which sold goods are services, and the business types they run.
    /// Read when the sheet is built (the company's day, the first use), never per frame. The sums are <see cref="SalesSheet"/>'s.
    /// </summary>
    public static class SalesGame
    {
        // A factory has no customers: its order history holds its exports alone, and exports are not sales.
        public const string FactoryType = "ba:businesstype_factory";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // One business's week, per item in the order first met.
        private static readonly List<string> Items = new List<string>(64);
        private static readonly Dictionary<string, int> Units = new Dictionary<string, int>(64, StringComparer.Ordinal);
        private static readonly Dictionary<string, float> Money = new Dictionary<string, float>(64, StringComparer.Ordinal);

        private static readonly Dictionary<string, SalesRecipe> ById = new Dictionary<string, SalesRecipe>(16, StringComparer.Ordinal);
        private static readonly HashSet<string> Spots = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> Seen = new HashSet<string>(StringComparer.Ordinal);

        private static List<BuildingRegistration> Regs
        {
            get
            {
                GameInstance save = SaveGameManager.Current;
                return save != null ? save.BuildingRegistrations : null;
            }
        }

        /// <summary>A business's key on the sheet: its address, as the company's files name a place. Never its name, which two can share.</summary>
        public static string KeyOf(BuildingRegistration reg) => reg == null ? string.Empty : LogisticsGame.Key(reg.Address);

        /// <summary>A business type by the name the game gives it (its id is also its locale key).</summary>
        public static string TypeName(string type)
        {
            return string.IsNullOrEmpty(type) ? string.Empty : LocalizorManager.IsLocalizedKey(type) ? type.GetLocalization() : type;
        }

        /// <summary>An item by the name the game gives it (its id is also its locale key).</summary>
        public static string ItemName(string item)
        {
            return string.IsNullOrEmpty(item) ? "?" : LocalizorManager.IsLocalizedKey(item) ? item.GetLocalization() : item;
        }

        // The last 7 full days, as the game's ProductsSoldLastWeek; today's entry is written at rollover as Day-1.
        private static bool InWeek(int dayNumber, int day) => dayNumber >= day - 7 && dayNumber <= day - 1;

        /// <summary>A line per business and item sold in the last 7 full days, the player's rented businesses (factories left out).</summary>
        public static void ReadLines(List<SaleLine> into, int day)
        {
            into.Clear();
            List<BuildingRegistration> all = Regs;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (!GoingPublic.Mine(reg) || reg.orderHistory == null || reg.businessTypeName == FactoryType)
                {
                    continue;
                }
                Week(reg, day);
                string business = KeyOf(reg);
                string type = reg.businessTypeName ?? string.Empty;
                for (int k = 0; k < Items.Count; k++)
                {
                    string item = Items[k];
                    int units = Units[item];
                    if (units > 0)
                    {
                        into.Add(new SaleLine { Business = business, Type = type, Item = item, Units = units, Revenue = Money[item] });
                    }
                }
            }
        }

        /// <summary>The goods sold in the same week that are services (no stock, no need).</summary>
        public static void ReadService(HashSet<string> into, int day)
        {
            into.Clear();
            Seen.Clear();
            List<BuildingRegistration> all = Regs;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (!GoingPublic.Mine(reg) || reg.orderHistory == null || reg.businessTypeName == FactoryType)
                {
                    continue;
                }
                Week(reg, day);
                for (int k = 0; k < Items.Count; k++)
                {
                    if (!Seen.Add(Items[k]))
                    {
                        continue;
                    }
                    Item item = ItemsGetter.GetByName(Items[k], true);
                    if (item != null && (item.type & ItemType.ServiceProduct) != 0)
                    {
                        into.Add(Items[k]);
                    }
                }
            }
            Seen.Clear();
        }

        private static void Week(BuildingRegistration reg, int day)
        {
            Items.Clear();
            Units.Clear();
            Money.Clear();
            List<OrderHistoryEntry> history = reg.orderHistory;
            for (int i = 0; i < history.Count; i++)
            {
                OrderHistoryEntry e = history[i];
                if (e == null || e.itemSales == null || !InWeek(e.dayNumber, day))
                {
                    continue;
                }
                for (int k = 0; k < e.itemSales.Count; k++)
                {
                    OrderHistoryEntry.ItemReport s = e.itemSales[k];
                    if (s == null || string.IsNullOrEmpty(s.itemName))
                    {
                        continue;
                    }
                    if (!Units.TryGetValue(s.itemName, out int units))
                    {
                        Items.Add(s.itemName);
                        Money[s.itemName] = 0f;
                    }
                    Units[s.itemName] = units + Math.Max(0, s.amountSold);
                    Money[s.itemName] += s.totalPrice;
                }
            }
        }

        /// <summary>
        /// The recipes set on the machines of the player's rented buildings, staffed or not (as MaterialGame.Used walks them), one
        /// per recipe id with how many machines run it. A recipe naming an item the game does not know is left out.
        /// </summary>
        public static void ReadRecipes(List<SalesRecipe> into)
        {
            into.Clear();
            ById.Clear();
            List<BuildingRegistration> all = Regs;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (!GoingPublic.Mine(reg) || reg.itemInstances == null)
                {
                    continue;
                }
                foreach (ItemInstance instance in reg.itemInstances.Values)
                {
                    if (!(instance is FactoryWorkstationInstance machine) || string.IsNullOrEmpty(machine.workstationType) || !machine.IsWorkstationValid())
                    {
                        continue;
                    }
                    Recipe recipe = machine.SelectedRecipe;
                    if (recipe == null || string.IsNullOrEmpty(recipe.id))
                    {
                        continue;
                    }
                    if (ById.TryGetValue(recipe.id, out SalesRecipe found))
                    {
                        if (found != null)
                        {
                            found.Machines++;
                        }
                        continue;
                    }
                    found = Recipe(recipe);
                    ById[recipe.id] = found;   // null too: one left out is not looked at again
                    if (found != null)
                    {
                        into.Add(found);
                    }
                }
            }
            ById.Clear();
        }

        // Null when an item of it is unknown to the game. The base output: skill scaling is left to the buffer.
        private static SalesRecipe Recipe(Recipe recipe)
        {
            if (!Known(recipe.output.item))
            {
                return null;
            }
            int n = recipe.ingredients != null ? recipe.ingredients.Count : 0;
            var made = new SalesRecipe
            {
                Id = recipe.id, Output = recipe.output.item, OutputAmount = recipe.output.amount, Inputs = new string[n], InputAmounts = new float[n], Machines = 1
            };
            for (int i = 0; i < n; i++)
            {
                string name = recipe.ingredients[i].item;
                if (!Known(name))
                {
                    return null;
                }
                made.Inputs[i] = name;
                made.InputAmounts[i] = recipe.ingredients[i].amount;
            }
            return made;
        }

        private static bool Known(string name) => !string.IsNullOrEmpty(name) && ItemsGetter.GetByName(name, true) != null;

        /// <summary>
        /// Every item's units in the player's rented buildings, counted as the game's CountTotalResourcesInStock counts a building
        /// (shelves, tills, storage, pallets, boxes), plus the vehicles parked at them. One pass over the buildings, then one over the vehicles.
        /// </summary>
        public static void ReadStock(Dictionary<string, int> into)
        {
            into.Clear();
            Spots.Clear();
            GameInstance save = SaveGameManager.Current;
            List<BuildingRegistration> all = save != null ? save.BuildingRegistrations : null;
            if (all == null)
            {
                return;
            }
            for (int r = 0; r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (!GoingPublic.Mine(reg) || reg.Address == null)
                {
                    continue;
                }
                Spots.Add(Spot(reg.Address.streetName, reg.Address.streetNumber));
                CountHeld(reg, into);
            }
            CountParked(save, into);
            Spots.Clear();
        }

        private static void CountHeld(BuildingRegistration reg, Dictionary<string, int> into)
        {
            if (reg.itemInstances == null)
            {
                return;
            }
            foreach (ItemInstance holder in reg.itemInstances.Values)
            {
                if (holder == null || holder.cargoInstances == null || holder.cargoInstances.Count == 0 || !Counted(holder.ItemCached))
                {
                    continue;
                }
                for (int c = 0; c < holder.cargoInstances.Count; c++)
                {
                    Add(into, holder.cargoInstances[c]);
                }
            }
        }

        // As the game's ShouldCountResources with producers and pallets.
        private static bool Counted(Item kind)
        {
            return kind != null && (kind.HasTag(TagRef.Itemtag.isstockcontainer) || kind.HasTag(TagRef.Itemtag.iswarehousestorage)
                                    || (kind.type & (ItemType.PointOfSale | ItemType.ShowcaseShelf)) != 0);
        }

        // A vehicle parked at one of the places read; the one the player drives is left out, as the game leaves it out.
        private static void CountParked(GameInstance save, Dictionary<string, int> into)
        {
            List<VehicleInstance> vehicles = save.VehicleInstances;
            for (int i = 0; vehicles != null && i < vehicles.Count; i++)
            {
                VehicleInstance v = vehicles[i];
                if (v == null || v.cargoInstances == null || v.id == save.ActiveVehicleId || !Spots.Contains(Spot(v.streetName, v.streetNumber)))
                {
                    continue;
                }
                for (int c = 0; c < v.cargoInstances.Count; c++)
                {
                    Add(into, v.cargoInstances[c]);
                }
            }
        }

        private static void Add(Dictionary<string, int> into, CargoInstance cargo)
        {
            // A bag or box that holds other cargo is left out, as the rota's stock leaves it, not counted under its own name.
            if (cargo == null || string.IsNullOrEmpty(cargo.itemName) || cargo.amount <= 0 || (cargo.nestedCargoInstances != null && cargo.nestedCargoInstances.Count > 0))
            {
                return;
            }
            into.TryGetValue(cargo.itemName, out int had);
            into[cargo.itemName] = had + cargo.amount;
        }

        private static string Spot(string street, int number) => (street ?? string.Empty) + "#" + number.ToString(Inv);

        /// <summary>
        /// The business types the player runs now that sell goods, and any type sold under this week; in the game's order of its
        /// types, then any it does not list by id.
        /// </summary>
        public static void ReadTypes(List<string> into, IReadOnlyList<SaleLine> lines)
        {
            into.Clear();
            Seen.Clear();
            for (int i = 0; lines != null && i < lines.Count; i++)
            {
                if (!string.IsNullOrEmpty(lines[i].Type))
                {
                    Seen.Add(lines[i].Type);
                }
            }
            List<BuildingRegistration> all = Regs;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (!GoingPublic.Mine(reg) || !reg.HasEstablishedBusiness || string.IsNullOrEmpty(reg.businessTypeName) || Seen.Contains(reg.businessTypeName))
                {
                    continue;
                }
                if (BusinessTypeHelper.GetAllProducts(reg.businessTypeName).Count > 0)
                {
                    Seen.Add(reg.businessTypeName);
                }
            }
            foreach (string type in BusinessTypeHelper.BusinessTypeNames)
            {
                if (Seen.Remove(type))
                {
                    into.Add(type);
                }
            }
            int listed = into.Count;
            foreach (string rest in Seen)
            {
                into.Add(rest);
            }
            into.Sort(listed, into.Count - listed, StringComparer.Ordinal);
            Seen.Clear();
        }
    }
}
