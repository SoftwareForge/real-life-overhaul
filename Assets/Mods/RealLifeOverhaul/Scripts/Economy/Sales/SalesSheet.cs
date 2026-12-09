using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The week's sales summed per item and what the next week needs: each business's sales plus its type's buffer, resolved down
    /// through the recipes of made goods to what must be bought, and rounded up once on each row's final figure. Game-free.
    /// </summary>
    public sealed class SalesSheet
    {
        private const double Eps = 1e-6;
        private const int MostDepth = 64;

        private sealed class Acc
        {
            public int Sold;
            public float Revenue;
            public double Own;                    // buffered sales of this item
            public HashSet<string> Businesses = new HashSet<string>(StringComparer.Ordinal);
            public HashSet<string> Types = new HashSet<string>(StringComparer.Ordinal);
        }

        private readonly List<SalesRow> _rows = new List<SalesRow>();
        private readonly Dictionary<string, SalesRow> _byItem = new Dictionary<string, SalesRow>(StringComparer.Ordinal);
        private readonly Dictionary<string, SalesRecipe> _made = new Dictionary<string, SalesRecipe>(StringComparer.Ordinal);
        private readonly Dictionary<string, double> _inBusiness = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<string, double> _used = new Dictionary<string, double>(StringComparer.Ordinal);
        private HashSet<string> _service;

        public IReadOnlyList<SalesRow> Rows => _rows;

        public static SalesSheet Build(IReadOnlyList<SaleLine> lines, IReadOnlyList<SalesRecipe> recipes, IReadOnlyDictionary<string, int> onHand, ICollection<string> service, SalesBuffers buffers)
        {
            var sheet = new SalesSheet();
            sheet._service = new HashSet<string>(service ?? new string[0], StringComparer.Ordinal);
            SalesBuffers b = buffers ?? new SalesBuffers();
            var sold = new Dictionary<string, Acc>(StringComparer.Ordinal);
            sheet.Sum(lines, b, sold);
            sheet.Pick(recipes);
            sheet.Resolve(sold);
            sheet.Fill(sold, onHand);
            return sheet;
        }

        /// <summary>True when a recipe set on a machine makes the item.</summary>
        public bool Makes(string item)
        {
            return item != null && _made.ContainsKey(item);
        }

        /// <summary>What one unit of a made good takes, per input in the recipe's order; empty for a bought good. Services are never inputs.</summary>
        public void InputsOf(string item, List<KeyValuePair<string, float>> into)
        {
            into.Clear();
            if (item == null || !_made.TryGetValue(item, out SalesRecipe r))
            {
                return;
            }
            int n = Math.Min(r.Inputs.Length, r.InputAmounts.Length);
            for (int k = 0; k < n; k++)
            {
                string input = r.Inputs[k];
                if (!string.IsNullOrEmpty(input) && r.InputAmounts[k] > 0f && !_service.Contains(input))
                {
                    Add(into, input, r.InputAmounts[k] / r.OutputAmount);
                }
            }
        }

        /// <summary>The made goods that take the item, by name, with what one unit of each takes.</summary>
        public void UsedBy(string item, List<KeyValuePair<string, float>> into)
        {
            into.Clear();
            if (item == null || _service.Contains(item))
            {
                return;
            }
            var outputs = new List<string>(_made.Keys);
            outputs.Sort(string.CompareOrdinal);
            var one = new List<KeyValuePair<string, float>>(4);
            for (int i = 0; i < outputs.Count; i++)
            {
                InputsOf(outputs[i], one);
                for (int k = 0; k < one.Count; k++)
                {
                    if (one[k].Key == item)
                    {
                        Add(into, outputs[i], one[k].Value);
                    }
                }
            }
        }

        // One entry per name: a name met again is added to the first.
        private static void Add(List<KeyValuePair<string, float>> into, string name, float amount)
        {
            for (int i = 0; i < into.Count; i++)
            {
                if (into[i].Key == name)
                {
                    into[i] = new KeyValuePair<string, float>(name, into[i].Value + amount);
                    return;
                }
            }
            into.Add(new KeyValuePair<string, float>(name, amount));
        }

        /// <summary>The item's total need for a week, -1 when it is not on the sheet or is a service.</summary>
        public int NeedOf(string item)
        {
            return item != null && _byItem.TryGetValue(item, out SalesRow row) && !row.Service ? row.Need : -1;
        }

        /// <summary>That business's own buffered sales of the item, rounded up; -1 when the item is made, a service or unknown there.</summary>
        public int NeedIn(string item, string business)
        {
            if (item == null || business == null || Makes(item) || _service.Contains(item) || !_inBusiness.TryGetValue(Key(business, item), out double own))
            {
                return -1;
            }
            return Up(own);
        }

        private static string Key(string business, string item)
        {
            return business + "\u0001" + item;
        }

        private static int Up(double x)
        {
            double r = Math.Ceiling(x - Eps);
            return r <= 0 ? 0 : r >= int.MaxValue ? int.MaxValue : (int)r;
        }

        private void Sum(IReadOnlyList<SaleLine> lines, SalesBuffers b, Dictionary<string, Acc> sold)
        {
            for (int i = 0; lines != null && i < lines.Count; i++)
            {
                SaleLine l = lines[i];
                if (string.IsNullOrEmpty(l.Item))
                {
                    continue;
                }
                if (!sold.TryGetValue(l.Item, out Acc a))
                {
                    a = new Acc();
                    sold[l.Item] = a;
                }
                string business = l.Business ?? string.Empty;
                int units = Math.Max(0, l.Units);
                double buffered = units * (1.0 + b.For(l.Type) / 100.0);
                a.Sold += units;
                a.Revenue += l.Revenue;
                a.Own += buffered;
                a.Businesses.Add(business);
                if (!string.IsNullOrEmpty(l.Type))
                {
                    a.Types.Add(l.Type);
                }
                string key = Key(business, l.Item);
                _inBusiness.TryGetValue(key, out double so);
                _inBusiness[key] = so + buffered;
            }
        }

        // The recipe that makes each output: the one on most machines, a tie to the lower id. One that makes nothing makes nothing.
        private void Pick(IReadOnlyList<SalesRecipe> recipes)
        {
            for (int i = 0; recipes != null && i < recipes.Count; i++)
            {
                SalesRecipe r = recipes[i];
                if (r == null || string.IsNullOrEmpty(r.Output) || !(r.OutputAmount > 0f) || r.Inputs == null || r.InputAmounts == null || _service.Contains(r.Output))
                {
                    continue;
                }
                if (!_made.TryGetValue(r.Output, out SalesRecipe best) || r.Machines > best.Machines
                    || (r.Machines == best.Machines && string.CompareOrdinal(r.Id ?? string.Empty, best.Id ?? string.Empty) < 0))
                {
                    _made[r.Output] = r;
                }
            }
        }

        // Goes down from each made item that is sold; what a batch's ingredients come to is added to their use.
        private void Resolve(Dictionary<string, Acc> sold)
        {
            var roots = new List<string>(sold.Keys);
            roots.Sort(string.CompareOrdinal);
            var path = new List<string>(8);
            for (int i = 0; i < roots.Count; i++)
            {
                if (_made.ContainsKey(roots[i]) && sold[roots[i]].Own > 0)
                {
                    Descend(roots[i], sold[roots[i]].Own, path);
                }
            }
        }

        private void Descend(string item, double quantity, List<string> path)
        {
            SalesRecipe r = _made[item];
            path.Add(item);
            int n = Math.Min(r.Inputs.Length, r.InputAmounts.Length);
            for (int k = 0; k < n; k++)
            {
                string input = r.Inputs[k];
                if (string.IsNullOrEmpty(input) || !(r.InputAmounts[k] > 0f) || _service.Contains(input))
                {
                    continue;
                }
                double add = quantity / r.OutputAmount * r.InputAmounts[k];
                _used.TryGetValue(input, out double u);
                _used[input] = u + add;
                // an item met again on the path counts as bought there
                if (_made.ContainsKey(input) && !path.Contains(input) && path.Count < MostDepth)
                {
                    Descend(input, add, path);
                }
            }
            path.RemoveAt(path.Count - 1);
        }

        private void Fill(Dictionary<string, Acc> sold, IReadOnlyDictionary<string, int> onHand)
        {
            var items = new List<string>(sold.Keys);
            foreach (string used in _used.Keys)
            {
                if (!sold.ContainsKey(used))
                {
                    items.Add(used);
                }
            }
            items.Sort(string.CompareOrdinal);
            for (int i = 0; i < items.Count; i++)
            {
                string item = items[i];
                sold.TryGetValue(item, out Acc a);
                _used.TryGetValue(item, out double used);
                bool service = _service.Contains(item);
                var row = new SalesRow
                {
                    Item = item,
                    Source = _made.ContainsKey(item) ? SalesSource.Made : SalesSource.Bought,
                    Sold = a != null ? a.Sold : 0,
                    Revenue = a != null ? a.Revenue : 0f,
                    Businesses = a != null ? a.Businesses.Count : 0,
                    Types = Sorted(a != null ? a.Types : null),
                    Used = service ? 0 : Up(used),
                    Need = service ? 0 : Up((a != null ? a.Own : 0.0) + used),
                    Service = service,
                };
                if (!service && onHand != null && onHand.TryGetValue(item, out int stock))
                {
                    row.OnHand = Math.Max(0, stock);
                }
                _rows.Add(row);
                _byItem[item] = row;
            }
        }

        private static string[] Sorted(HashSet<string> set)
        {
            if (set == null || set.Count == 0)
            {
                return new string[0];
            }
            var list = new List<string>(set);
            list.Sort(string.CompareOrdinal);
            return list.ToArray();
        }
    }
}
