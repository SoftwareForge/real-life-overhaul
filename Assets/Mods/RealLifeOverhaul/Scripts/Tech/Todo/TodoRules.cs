using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The to do list's own rules: grouping, order, the firms' summaries and the words for a row's day. Game-free: EconomyCheck compiles this file.</summary>
    public static class TodoRules
    {
        public const int GroupFrom = 4;         // this many of one kind at one place become one row
        private const int GroupNames = 6;       // a group names this many of its parts

        // The page a task belongs to, as TechTask.Tab and TodoPress.Tab hold it: Tech's tabs by TechDirector's numbers, and Open Roles, whose own numbers overlap with them.
        public const int TabRoles = -1, TabFirms = 0, TabProducts = 1, TabContracts = 2, TabStartups = 3, TabFunding = 4, TabInfra = 5, TabTodo = 6;

        // What a Pick of those tabs begins with, as TechApp writes it; the place or id follows.
        public const string FirmPick = "firm:", ProductPick = "prod:", ContractPick = "work:", NewProductPick = "newprod:";
        public const string CapPick = "cap:", ExitPick = "exits:", StartupPick = "start:", CentrePick = "dc:", CloudPick = "cloud";
        public const string PersonPick = "pro:", ApplicantPick = "app:";   // of Open Roles, as RolesApp writes them

        private const string Mod = "reallife", P = Mod + "_todo_";   // the keys' start, written so the source holds no key prefix as a literal

        /// <summary>The stable id of a task: the kind's name, the place and what it is about (none for a kind that is one row a place).</summary>
        public static string Id(TodoKind kind, string place, string subject = null) => kind.ToString() + "|" + place + "|" + subject;

        /// <summary>
        /// The task a notice is about, or null when it is news of something else. A pick that names the thing itself (a contract, a product, a startup, a data centre) is enough.
        /// One that names only the firm, or nothing, stands for whatever there is to do there, so the notice must say which kind of task it announces
        /// (<paramref name="about"/>); with no pick at all that is the first of the kind, on whatever page it stands.
        /// </summary>
        public static TechTask Told(TodoList list, int tab, string pick, TodoKind? about)
        {
            if (!string.IsNullOrEmpty(pick))
            {
                return about.HasValue || !FirmOnly(pick) ? list.At(tab, pick, about) : null;
            }
            for (int i = 0; about.HasValue && i < list.Tasks.Count; i++)
            {
                if (list.Tasks[i].Kind == about.Value)
                {
                    return list.Tasks[i];
                }
            }
            return null;
        }

        private static bool FirmOnly(string pick) => Begins(pick, FirmPick) || Begins(pick, CapPick) || Begins(pick, ExitPick) || Begins(pick, NewProductPick);

        private static bool Begins(string pick, string kind) => pick.StartsWith(kind, StringComparison.Ordinal);

        /// <summary>The key of the text a group of this kind says: its count and firm are the pairs.</summary>
        public static string ManyKey(TodoKind kind) => P + kind.ToString().ToLowerInvariant() + "_many";

        /// <summary>Rival offers and late contracts always keep their own row.</summary>
        public static bool Never(TodoKind kind) => kind == TodoKind.RivalOffer || kind == TodoKind.GameOffer || kind == TodoKind.ContractLate;

        /// <summary>Promotions, burnout and applicants are one row a firm, even for one.</summary>
        public static bool Always(TodoKind kind) => kind == TodoKind.Promotion || kind == TodoKind.Burnout || kind == TodoKind.Applicants;

        /// <summary>
        /// Whether the day is a due day: it was the day the thing was due and it is still a task after it, so a day gone by means late.
        /// Of a decision the day is the last one to act: once gone the collector drops the row, so a gone day is never read as late.
        /// </summary>
        public static bool DueDay(TodoKind kind)
        {
            switch (kind)
            {
                case TodoKind.ContractLate:
                case TodoKind.NobodyCanWork:
                case TodoKind.Register:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Marks the late, groups, orders and counts the list. Safe to call again on the same list.</summary>
        public static void Finish(TodoList list, int day)
        {
            RolesOverview.Gather(list);   // before grouping: a group keeps no part's buttons
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (!t.Late && t.Day >= 0 && t.Day < day && DueDay(t.Kind))
                {
                    t.Late = true;
                }
            }
            Group(list);
            Sort(list.Tasks, Before);
            Count(list);
        }

        private static void Group(TodoList list)
        {
            var buckets = new Dictionary<string, List<TechTask>>(StringComparer.Ordinal);
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (t.Group || Never(t.Kind))
                {
                    continue;
                }
                string key = BucketOf(t);
                if (!buckets.TryGetValue(key, out List<TechTask> parts))
                {
                    parts = new List<TechTask>(4);
                    buckets[key] = parts;
                }
                parts.Add(t);
            }
            var rows = new List<TechTask>(list.Tasks.Count);
            var made = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (t.Group || Never(t.Kind))
                {
                    rows.Add(t);
                    continue;
                }
                string key = BucketOf(t);
                List<TechTask> parts = buckets[key];
                if (parts.Count < GroupFrom && !Always(t.Kind))
                {
                    rows.Add(t);
                }
                else if (made.Add(key))
                {
                    rows.Add(Merge(parts));
                }
            }
            list.Tasks.Clear();
            list.Tasks.AddRange(rows);
        }

        // One bucket for a kind at a place; what is under way is not grouped with what is open.
        private static string BucketOf(TechTask t) => t.Kind.ToString() + "|" + t.Place + "|" + (t.Urgency == TodoUrgency.UnderWay ? "under" : "open");

        private static TechTask Merge(List<TechTask> parts)
        {
            Sort(parts, ByUrgentDay);
            TechTask first = parts[0];
            bool under = first.Urgency == TodoUrgency.UnderWay;
            // How, Who and Leave are the first part's (most urgent, then earliest); a kind that needs its own words sets them after Finish. About is one part's figures,
            // so only a part alone lends it
            var g = new TechTask { Kind = first.Kind, Place = first.Place, Firm = first.Firm, Group = true, Urgency = first.Urgency, Tab = first.Tab, Pick = first.Pick, Count = 0,
                How = first.How, Who = first.Who, Leave = first.Leave, About = parts.Count == 1 ? first.About : null };
            g.Id = Id(g.Kind, g.Place, under ? "*under" : "*");
            bool ongoing = false, samePick = true;
            var named = new List<KeyValuePair<int, string>>(parts.Count);
            for (int i = 0; i < parts.Count; i++)
            {
                TechTask p = parts[i];
                g.Count += Math.Max(1, p.Count);
                g.Late |= p.Late;
                ongoing |= p.Ongoing;
                samePick &= string.Equals(p.Pick, first.Pick, StringComparison.Ordinal) && p.Tab == first.Tab;
                if (p.Tab == first.Tab)
                {
                    AddPick(g.Picks, p.Pick);
                }
                if (p.Urgency < g.Urgency)
                {
                    g.Urgency = p.Urgency;
                }
                if (p.Day >= 0 && (g.Day < 0 || p.Day < g.Day))
                {
                    g.Day = p.Day;
                }
                for (int n = 0; n < p.Names.Count; n++)
                {
                    named.Add(new KeyValuePair<int, string>(p.Day, p.Names[n]));
                }
            }
            g.Ongoing = ongoing && g.Day < 0;
            if (!samePick)
            {
                g.Pick = null;   // the parts are dealt with in different places: the button opens the firm, not the first of them
            }
            named.Sort(ByName);
            for (int i = 0; i < named.Count && i < GroupNames; i++)
            {
                g.Names.Add(named[i].Value);
            }
            var lines = new List<TechTask>(parts);
            Sort(lines, ByPart);
            for (int i = 0; i < lines.Count && g.Parts.Count < GroupNames; i++)
            {
                if (lines[i].What != null)
                {
                    g.Parts.Add(lines[i].What);
                }
            }
            g.Main = new TodoPress
            {
                Key = first.Kind == TodoKind.Applicants ? P + "applicants" : P + "open",
                Act = first.Kind == TodoKind.Applicants ? TodoAct.Applicants : first.Tab == TabRoles ? TodoAct.Person : TodoAct.Open,   // Open is a Tech tab's
                Tab = first.Tab, Place = first.Place, Pick = g.Pick
            };
            ViewTone tone = g.Urgency == TodoUrgency.Now ? ViewTone.Bad : g.Urgency == TodoUrgency.Decide ? ViewTone.Warn : ViewTone.Plain;
            g.What = new ViewLine { Key = ManyKey(g.Kind), Tone = tone, Pairs = new[] { "count", g.Count.ToString(CultureInfo.InvariantCulture), "firm", first.Firm ?? string.Empty } };
            return g;
        }

        // A stable sort: what compares equal stays in the order it came in.
        private static void Sort(List<TechTask> rows, Comparison<TechTask> before)
        {
            if (rows.Count < 2)
            {
                return;
            }
            var at = new int[rows.Count];
            for (int i = 0; i < at.Length; i++)
            {
                at[i] = i;
            }
            TechTask[] was = rows.ToArray();
            Array.Sort(at, (a, b) =>
            {
                int c = before(was[a], was[b]);
                return c != 0 ? c : a.CompareTo(b);
            });
            for (int i = 0; i < at.Length; i++)
            {
                rows[i] = was[at[i]];
            }
        }

        // Urgency, late first, then day with none last, then firm, then the firm's one cause, then id.
        private static int Before(TechTask a, TechTask b)
        {
            int c = a.Urgency.CompareTo(b.Urgency);
            if (c == 0)
            {
                c = b.Late.CompareTo(a.Late);
            }
            if (c == 0)
            {
                c = Days(a, b);
            }
            if (c == 0)
            {
                c = string.Compare(a.Firm ?? string.Empty, b.Firm ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            }
            if (c == 0)
            {
                c = (b.Kind == TodoKind.NobodyCanWork).CompareTo(a.Kind == TodoKind.NobodyCanWork);   // the cause above the contracts it holds up
            }
            return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
        }

        private static void AddPick(List<string> picks, string pick)
        {
            if (!string.IsNullOrEmpty(pick) && !picks.Contains(pick))
            {
                picks.Add(pick);
            }
        }

        // The most urgent part first, then the earliest.
        private static int ByUrgentDay(TechTask a, TechTask b)
        {
            int c = a.Urgency.CompareTo(b.Urgency);
            return c != 0 ? c : ByDay(a, b);
        }

        private static int ByDay(TechTask a, TechTask b)
        {
            int c = Days(a, b);
            return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
        }

        // A name sorts by the day of its part, then by itself.
        private static int ByName(KeyValuePair<int, string> a, KeyValuePair<int, string> b)
        {
            int c = Days(a.Key, b.Key);
            return c != 0 ? c : string.CompareOrdinal(a.Value, b.Value);
        }

        // The parts' lines go as their names do.
        private static int ByPart(TechTask a, TechTask b)
        {
            int c = Days(a, b);
            return c != 0 ? c : string.CompareOrdinal(FirstName(a), FirstName(b));
        }

        private static string FirstName(TechTask t)
        {
            string first = null;
            for (int i = 0; i < t.Names.Count; i++)
            {
                first = first == null || string.CompareOrdinal(t.Names[i], first) < 0 ? t.Names[i] : first;
            }
            return first;
        }

        private static int Days(TechTask a, TechTask b) => Days(a.Day, b.Day);

        // Earlier first, none last.
        private static int Days(int a, int b)
        {
            if (a < 0 || b < 0)
            {
                return a < 0 && b < 0 ? 0 : a < 0 ? 1 : -1;
            }
            return a.CompareTo(b);
        }

        // The firms' numbers are rows by urgency, counted anew each time; a place with rows and no entry gets one.
        private static void Count(TodoList list)
        {
            for (int i = 0; i < list.Firms.Count; i++)
            {
                TodoFirm f = list.Firms[i];
                f.Now = f.Decide = f.Other = f.Later = 0;
                f.Why = null;
                list.Firms[i] = f;
            }
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (string.IsNullOrEmpty(t.Place))
                {
                    continue;
                }
                int at = FirmAt(list, t.Place);
                if (at < 0)
                {
                    list.Firms.Add(new TodoFirm { Place = t.Place, Name = t.Firm });
                    at = list.Firms.Count - 1;
                }
                TodoFirm f = list.Firms[at];
                if (t.Urgency == TodoUrgency.Now)
                {
                    f.Now++;
                }
                else if (t.Urgency == TodoUrgency.Decide)
                {
                    f.Decide++;
                }
                else
                {
                    f.Other++;
                    f.Later += t.Urgency == TodoUrgency.Later ? 1 : 0;
                }
                if (t.Urgency <= TodoUrgency.Decide && f.Why == null)
                {
                    f.Why = t.What;
                }
                list.Firms[at] = f;
            }
        }

        private static int FirmAt(TodoList list, string place)
        {
            for (int i = 0; i < list.Firms.Count; i++)
            {
                if (string.Equals(list.Firms[i].Place, place, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// The words for a row's day: red late, orange today, tomorrow and ongoing, grey when you like (the views have no grey, so the plainest tone).
        /// A late row with no day reads as one day, a day gone by that is not late as today.
        /// </summary>
        public static ViewLine When(TechTask t, int day)
        {
            if (t.Late)
            {
                int late = t.Day < 0 ? 1 : Math.Max(1, day - t.Day);
                return late == 1 ? Line("when_late_one", ViewTone.Bad) : Line("when_late", ViewTone.Bad, "days", late.ToString(CultureInfo.InvariantCulture));
            }
            if (t.Day >= 0)
            {
                int left = Math.Max(0, t.Day - day);
                return left == 0 ? Line("when_today", ViewTone.Warn) : left == 1 ? Line("when_tomorrow", ViewTone.Warn)
                    : Line("when_in", ViewTone.Plain, "days", left.ToString(CultureInfo.InvariantCulture));
            }
            return t.Ongoing ? Line("when_ongoing", ViewTone.Warn) : Line("when_free", ViewTone.Plain);
        }

        private static ViewLine Line(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = P + key, Tone = tone, Pairs = pairs.Length == 0 ? null : pairs };
    }
}
