using RealLifeOverhaul.Population;

namespace RealLifeOverhaul.Flare
{
    public static partial class FlareTextsPersona
    {
        /// <summary>
        /// Reads a resident of Living population into the facts: status, field, age, employer and shop (as keys, named by the director), household,
        /// children and tastes. Nobody (a slot out of the table, or free) leaves the facts as they are. Game-free. COST: a walk over one household.
        /// </summary>
        public static void Read(PopulationState s, FlareCityState c, int slot, int day, ref FlarePersonaFacts f)
        {
            if (s == null || slot < 0 || slot >= s.People.Count || s.People.Id[slot] == 0)
            {
                return;
            }
            f.Resident = true;
            f.Status = (Status)s.People.Status[slot];
            f.Field = (Field)s.People.Field[slot];
            f.Age = FlareCityRules.Age(s, slot, day);
            int job = s.People.Job[slot];
            if (f.Status == Status.Worker && job >= 0 && job < s.Employers.Count)
            {
                int b = s.Employers.Business[job];
                f.EmployerKey = b >= 0 && b < s.Businesses.Count ? s.Businesses.Key[b] : null;
            }
            ReadHome(s, slot, day, ref f);
            f.RegularKey = RegularOf(c, s.People.Id[slot], slot);
        }

        private static void ReadHome(PopulationState s, int slot, int day, ref FlarePersonaFacts f)
        {
            int h = s.People.Household[slot];
            if (h < 0 || !s.Households.Alive(h))
            {
                return;
            }
            var role = (Role)s.People.Role[slot];
            if (role == Role.Head || role == Role.Partner)
            {
                int walked = 0;
                for (int m = s.Households.First[h]; m >= 0 && m < s.People.Count && walked < 64; m = s.People.Next[m], walked++)
                {
                    if ((Role)s.People.Role[m] == Role.Child && FlareCityRules.Age(s, m, day) < PopulationCatalogue.AdultLeast)
                    {
                        f.Children++;
                    }
                }
            }
            f.Home = role == Role.Child ? FlareHome.Parents : s.People.Partner[slot] >= 0 ? FlareHome.Partner : s.Households.Size[h] <= 1 ? FlareHome.Alone : FlareHome.Shared;
            f.Tastes = h < s.Households.Tastes.Length ? s.Households.Tastes[h] : 0u;
        }

        // The key of the first business the resident follows ("street|number"), null for none or without Flare's city.
        private static string RegularOf(FlareCityState c, int id, int slot)
        {
            if (c == null || slot >= c.Owner.Length || c.Owner[slot] != id)
            {
                return null;
            }
            int at = slot * FlareCityCatalogue.Slots;
            for (int i = 0; i < FlareCityCatalogue.Slots && at + i < c.Follows.Length; i++)
            {
                ushort f = c.Follows[at + i];
                if (f != FlareCityCatalogue.None && f < c.Accounts.Count && c.Accounts[f] != null && c.Accounts[f].StartsWith("b:", System.StringComparison.Ordinal))
                {
                    return c.Accounts[f].Substring(2);
                }
            }
            return null;
        }
    }
}
