namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A kind of decision given to, or taken back from, every manager of one type of business at once (CompanyApp.ManagerTypes),
    /// each the way one manager's own switch does it (ManagerTaskSet), and the page drawn again once at the end.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        public const string TypeEvery = ManagerTypeRules.Every;

        private bool _batching;   // while set, Changed waits for the end of the batch

        /// <summary>A place's type of business (the game's businessTypeName); empty for none.</summary>
        internal static string TypeOf(ManagedPlace mp)
        {
            string type = mp != null && mp.Place != null && mp.Place.Reg != null ? mp.Place.Reg.businessTypeName : null;
            return type ?? string.Empty;
        }

        private static bool OfType(ManagedPlace mp, string type)
        {
            return type == TypeEvery ? TypeOf(mp).Length > 0 : TypeOf(mp) == type;
        }

        /// <summary>The places of a type, their managers, and how many of those who could have a kind of decision have it.</summary>
        internal ManagerTypeCount TypeCount(string type, ManagerTask task)
        {
            var n = new ManagerTypeCount();
            for (int i = 0; i < _managed.Count; i++)
            {
                ManagedPlace mp = _managed[i];
                if (OfType(mp, type))
                {
                    ManagerTypeRules.Add(ref n, mp.Own != null, ManagerRules.Kinds(mp.Kind), mp.Own != null ? mp.Own.Tasks : 0, task);
                }
            }
            return n;
        }

        /// <summary>Whether a manager appointed later at a place of this type starts with a kind of decision.</summary>
        internal bool TypeStartsWith(string type, ManagerTask task)
        {
            return ManagerTypeRules.StartsWith(_mgr != null ? _mgr.Types : null, type, task);
        }

        /// <summary>A kind of decision given to every manager of a type of business, or taken back from all of them.</summary>
        public void ManagerTaskSetType(string type, ManagerTask task, bool on)
        {
            if (type == null || task < 0 || task >= ManagerTask.Count)
            {
                return;
            }
            int changed = 0;
            _batching = true;
            try
            {
                for (int i = 0; i < _managed.Count; i++)
                {
                    ManagedPlace mp = _managed[i];
                    if (OfType(mp, type) && ManagerTypeRules.Changes(mp.Own != null, ManagerRules.Kinds(mp.Kind), mp.Own != null ? mp.Own.Tasks : 0, task, on))
                    {
                        ManagerTaskSet(mp.Place.Place, task, on);
                        changed++;
                    }
                }
            }
            finally
            {
                _batching = false;
                if (_mgr != null)
                {
                    ManagerTypeRules.Record(_mgr.Types, type, task, on);   // a manager appointed later starts with it
                }
                Changed();
            }
            Logger?.Info("Company: " + task + (on ? " given to " : " taken back from ") + changed + " manager(s) of " + (type == TypeEvery ? "every business" : type) + ".");
        }
    }
}
