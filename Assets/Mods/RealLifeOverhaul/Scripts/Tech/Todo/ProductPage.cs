using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A product's first page and its row in the table: where it stands, when its next feature or launch comes at today's pace, what it lacks and how it stands against
    /// its market. What it lacks is read off the firm's to do rows (support, nobody building, testers), so the page, the table and the list never say different things.
    /// Builders have no need of their own: only nobody building at all is a shortage. Game-free. COST: the firm's kept forecast and a pass over the rival products.
    /// </summary>
    public static class ProductPage
    {
        private const string Mod = "reallife", Tech = Mod + "_tech_", P = Tech + "prod_", Over = Tech + "over_";   // the keys' start, so the source holds no key prefix as a literal
        private const string None = "-";
        private const int Unknown = -2, Never = -1, Built = -3;   // a day of the next step that is none
        private const double NeverKey = 100000;                    // by Expected: after every day there is

        // What the page and the row both read of a product.
        private sealed class Seen
        {
            public TodoPlace Firm;
            public ProductAhead Ahead;
            public bool Found;         // the forecast holds it
            public int Day;            // of the next step: a day, or Unknown, Never, Built
            public readonly List<TeamGap> Gaps = new List<TeamGap>(3);   // support, builders, testers, as far as the product asks for them
        }

        // ---------------------------------------------------------------- the page

        /// <summary>
        /// The page of a product that is not a running studio's game. <paramref name="p"/> is its firm, null for none; <paramref name="kind"/> its kind in words;
        /// <paramref name="month"/> what it brings a month, cents at the start's prices.
        /// </summary>
        public static OverPage Of(TodoWorld w, TodoList list, TodoPlace p, Product m, string kind, long month)
        {
            string pick = TodoRules.ProductPick + TodoLines.Number(m.Id);
            var page = new OverPage { Title = m.Name, Subtitle = p != null ? kind + ", " + p.Name : kind, Other = OverPage.Details(P + "settings", TodoRules.TabProducts, pick) };
            page.Chip = Stage(w, m, out page.ChipTone);
            OverCard stands = page.Card(Over + "stands");
            if (m.Stage >= 2)
            {
                stands.Line(Line("withdrawn"));
                return page;
            }
            Seen s = Read(w, list, p, m);
            Stands(stands, w, s, m, month);
            if (p == null)
            {
                return page;
            }
            Needs(page.Card(Over + "needs"), w, s, m);
            Market(page, w, m);
            page.Main = Main(w, list, s, m, pick);
            return page;
        }

        private static string Stage(TodoWorld w, Product m, out CellTone tone)
        {
            tone = CellTone.Plain;
            if (m.Stage >= 2)
            {
                return Tech + "state_withdrawn";
            }
            if (m.Stage == 1)
            {
                bool moving = SegmentRules.Moving(m, w.Day);
                tone = moving ? CellTone.Plain : CellTone.Green;
                return Tech + (moving ? "state_relaunch" : "state_on_sale");
            }
            tone = FirmsRules.CanLaunch(m) ? CellTone.Green : CellTone.Plain;
            return Tech + (FirmsRules.CanLaunch(m) ? "state_ready" : "state_building");
        }

        private static void Stands(OverCard card, TodoWorld w, Seen s, Product m, long month)
        {
            FeatureWait wait = FirmsRules.Wait(m);
            string next = TodoLines.Number(m.Features + 1);
            if (m.Stage == 1 && SegmentRules.Moving(m, w.Day))
            {
                card.Line(Line("moving", "day", w.Format.Day(m.Moving)), CellTone.Orange);
            }
            if (FirmsRules.CanLaunch(m))
            {
                card.Row(P + "launch", Line("now"), CellTone.Green);
            }
            else if (m.Stage == 0 && m.K == ProductKind.Game)
            {
                long scope = FirmsCatalogue.GameScope[TalentCatalogue.Clamp(m.Scope, 0, 2)];
                card.Bar(P + "launch", m.Progress, scope, w.Format.Mille((int)Math.Min(1000L, (long)m.Progress * 1000 / scope)));
            }
            else if (m.Stage == 0)
            {
                card.Bar(P + "launch", m.Features, FirmsCatalogue.LaunchFeatures, Line("feature_of", "feature", next, "launch", TodoLines.Number(FirmsCatalogue.LaunchFeatures)));
            }
            else if (s.Day == Built)
            {
                card.Row(P + "next", Line("all_built"));
            }
            else
            {
                card.Bar(P + "next", wait.Done, 1000, Line("next_of", "share", w.Format.Mille(wait.Done), "feature", next));
            }
            if (s.Firm != null && s.Day >= 0 && !FirmsRules.CanLaunch(m))
            {
                card.Row(Tech + "col_expected", w.Format.Day(s.Day));
            }
            else if (s.Firm != null && s.Day != Built && !FirmsRules.CanLaunch(m))
            {
                card.Row(Tech + "col_expected", OverLine(s.Day == Never ? "never" : "unknown"), s.Day == Never ? CellTone.Orange : CellTone.Plain);
            }
            bool off = m.K == ProductKind.Model && wait.Training > 0 && wait.Days < 0;
            if (s.Day == Never && s.Firm != null && s.Firm.Idle == Idle.None && s.Ahead.PerDay > 0 && !off)
            {
                card.Line(Line("slow", "days", TodoLines.Number(FirmForecast.Horizon)));   // it is built, only too slowly for the days looked at
            }
            if (off)
            {
                card.Line(Line("train_off"), CellTone.Orange);   // the cloud trains nothing at level none, so the model never moves
            }
            else if (wait.Trains)
            {
                card.Line(Line("trains", "days", TodoLines.Number(wait.Days)));
            }
            if (m.Stage == 1)
            {
                card.Row(Tech + "col_customers", w.Format.Whole(m.Users));
                card.Row(Over + "month", w.Format.Money(month));
            }
            int q = w.Sector != null ? SectorRules.Soundness(m.Bugs, FirmsRules.Allowance(m)) : FirmsRules.Quality(m);
            card.Row(Tech + "col_quality", Line("quality_of", "quality", w.Format.Mille(q), "bugs", TodoLines.Number(m.Bugs)), q < 600 ? CellTone.Red : CellTone.Plain);
        }

        private static void Needs(OverCard card, TodoWorld w, Seen s, Product m)
        {
            TodoPlace p = s.Firm;
            TeamGap builders = GapOf(s, ShortRole.Builders);
            if (p.Idle != Idle.None)
            {
                card.Line(TodoLines.Line("about_idle", "why", p.IdleWords), CellTone.Red);
            }
            else if (!s.Ahead.Finished && !p.Forecast.Known)
            {
                card.Row(P + "builders", OverLine("unknown"));
            }
            else if (!s.Ahead.Finished)
            {
                card.Row(P + "builders", Line("per_day", "points", TodoLines.Number(s.Ahead.PerDay)), builders != null ? builders.Tone : CellTone.Plain);
                if (s.Ahead.PerDay == 0 && builders == null)
                {
                    card.Line(Line(m.Share <= 0 ? "share_none" : "first"));   // somebody builds at the firm: no shortage, only why this one gets nothing
                }
            }
            bool bars = false;
            for (int i = 0; i < s.Gaps.Count; i++)
            {
                if (s.Gaps[i].Role != ShortRole.Builders)
                {
                    TeamGaps.Bar(card, s.Gaps[i]);
                    bars = true;
                }
            }
            bool lacks = false;
            for (int i = 0; i < s.Gaps.Count; i++)
            {
                lacks |= s.Gaps[i].State != GapState.Fine;
                TeamGaps.Lines(card, w, s.Gaps[i]);
            }
            if (!lacks && p.Idle == Idle.None && p.Forecast.Known)
            {
                card.Line(OverLine("covered"), CellTone.Green);
            }
            if (bars)
            {
                card.Note(Line("shared"));
            }
        }

        // Features against the rivals' average in its market; with the sector off a product has no market of others, and the card is left out.
        private static void Market(OverPage page, TodoWorld w, Product m)
        {
            int market = SectorRules.MarketOf(m);
            if (w.Sector == null || market < 0)
            {
                return;
            }
            int n = 0;
            long sum = 0;
            for (int i = 0; i < w.Sector.Rivals.Count; i++)
            {
                RivalProduct r = w.Sector.Rivals[i];
                if (r.Market == market)
                {
                    n++;
                    sum += Math.Max(0, r.Features);
                }
            }
            string ours = TodoLines.Number(m.Features);
            OverCard card = page.Card(P + "market");
            if (n == 0)
            {
                card.Row(Tech + "col_features", Line("no_rivals", "ours", ours));
                return;
            }
            long average = (sum + n / 2) / n;
            card.Row(Tech + "col_features", Line("rivals", "ours", ours, "theirs", TodoLines.Number(average)), m.Features < average ? CellTone.Orange : CellTone.Plain);
        }

        // Launch where it can be, as its page always did without a question; else the firm's reason nobody works; else an ad for the first shortage nobody answers,
        // for as many as the page says; else the row of help under way.
        private static TodoPress Main(TodoWorld w, TodoList list, Seen s, Product m, string pick)
        {
            TodoPlace p = s.Firm;
            if (FirmsRules.CanLaunch(m))
            {
                TechTask ready = list.Find(TodoRules.Id(TodoKind.ReadyToLaunch, p.Place, TodoLines.Number(m.Id)));
                return ready != null ? ready.Main : TodoLines.Button("launch", TodoAct.Launch, p, pick);
            }
            TodoPress press = p.Idle != Idle.None ? OverPage.Press(list.Find(TodoRules.Id(TodoKind.NobodyCanWork, p.Place))) : null;
            for (int i = 0; press == null && i < s.Gaps.Count; i++)
            {
                press = s.Gaps[i].State == GapState.Short ? TodoLines.Find(w.Format, p, s.Gaps[i].Role, s.Gaps[i].Count) : null;
            }
            for (int i = 0; press == null && i < s.Gaps.Count; i++)
            {
                press = s.Gaps[i].State == GapState.UnderWay ? OverPage.Press(s.Gaps[i].Task) : null;
            }
            return press;
        }

        // ---------------------------------------------------------------- the table

        /// <summary>A product's cells but for its money a month, the last: the money of a row is the app's to write.</summary>
        public static void Cells(TableRow row, TodoWorld w, TodoList list, TodoPlace p, Product m, string firm)
        {
            row.Set(0, m.Name);
            row.Set(1, firm);
            row.Set(2, w.Format.Text(Stage(w, m, out _)), FirmsRules.CanLaunch(m) || SegmentRules.Moving(m, w.Day) ? CellTone.Green : CellTone.Plain);
            row.Set(6, m.Stage == 1 ? w.Format.Whole(m.Users) : None, m.Users);
            if (m.Stage >= 2 || Studio(w, m))
            {
                CellTone tone = CellTone.Plain;
                row.Set(3, None);
                row.Set(4, None);
                row.Set(5, m.Stage < 2 ? GameNeeds(w, list, m, out tone) : None, tone);
                return;
            }
            Seen s = Read(w, list, p, m);
            row.Set(3, Step(w, s, m), FirmsRules.CanLaunch(m) ? CellTone.Green : CellTone.Plain);
            if (FirmsRules.CanLaunch(m))
            {
                row.Set(4, w.Format.Text(P + "now"), w.Day);
            }
            else if (s.Day >= 0 || s.Day == Never)
            {
                row.Set(4, s.Day >= 0 ? w.Format.Day(s.Day) : w.Format.Text(Over + "never"), s.Day >= 0 ? s.Day : NeverKey, s.Day == Never ? CellTone.Orange : CellTone.Plain);
            }
            else
            {
                row.Set(4, None);
            }
            if (p == null)
            {
                row.Set(5, None);
                return;
            }
            row.Set(5, NeedWords(w, s, out CellTone needs), needs);
        }

        private static string Step(TodoWorld w, Seen s, Product m)
        {
            string next = TodoLines.Number(m.Features + 1);
            if (SegmentRules.Moving(m, w.Day))
            {
                return w.Format.Text(P + "step_moving");
            }
            if (FirmsRules.CanLaunch(m))
            {
                return w.Format.Text(P + "step_ready");
            }
            if (m.Stage == 0)
            {
                return m.K == ProductKind.Game ? w.Format.Text(P + "launch")
                    : StudioViews.Cell(w.Format, P + "feature_of", "feature", next, "launch", TodoLines.Number(FirmsCatalogue.LaunchFeatures));
            }
            if (s.Day == Built)
            {
                return w.Format.Text(P + "step_all");
            }
            return FirmsRules.Wait(m).Trains ? w.Format.Text(P + "step_training") : StudioViews.Cell(w.Format, P + "step_feature", "feature", next);
        }

        // The worst of what it lacks: nobody can work, the first shortage, help under way; else covered once the week is known.
        private static string NeedWords(TodoWorld w, Seen s, out CellTone tone)
        {
            tone = CellTone.Plain;
            if (s.Firm.Idle != Idle.None)
            {
                tone = CellTone.Red;
                return w.Format.Text(Over + "idle");
            }
            bool under = false;
            for (int i = 0; i < s.Gaps.Count; i++)
            {
                TeamGap g = s.Gaps[i];
                if (g.State == GapState.Short)
                {
                    tone = g.Tone;
                    return TodoLines.People(w.Format, g.Role, g.Count);
                }
                under |= g.State == GapState.UnderWay;
            }
            if (under)
            {
                tone = CellTone.Grey;
                return w.Format.Text(Tech + "todo_under");
            }
            if (!s.Firm.Forecast.Known)
            {
                return None;
            }
            tone = CellTone.Green;
            return w.Format.Text(Over + "covered");
        }

        // A running studio's game: what the list's row of nobody building it says, else nothing.
        private static string GameNeeds(TodoWorld w, TodoList list, Product m, out CellTone tone)
        {
            TechTask t = list.At(TodoRules.TabProducts, TodoRules.ProductPick + TodoLines.Number(m.Id), TodoKind.NobodyBuilds);
            tone = t == null ? CellTone.Plain : t.Urgency == TodoUrgency.UnderWay ? CellTone.Grey : CellTone.Red;
            return t == null ? None : t.Urgency == TodoUrgency.UnderWay || t.Main == null || t.Main.Pairs == null ? w.Format.Text(Tech + "todo_under") : t.Main.Pairs[1];
        }

        // ---------------------------------------------------------------- what both read

        private static Seen Read(TodoWorld w, TodoList list, TodoPlace p, Product m)
        {
            var s = new Seen { Firm = p, Day = Unknown };
            for (int i = 0; p != null && i < p.Forecast.Products.Count; i++)
            {
                if (p.Forecast.Products[i].Id == m.Id)
                {
                    s.Ahead = p.Forecast.Products[i];
                    s.Found = true;
                }
            }
            if (p == null || !s.Found)
            {
                return s;
            }
            int day = m.Stage == 0 ? s.Ahead.Launch : s.Ahead.Next;
            s.Day = m.Stage == 1 && s.Ahead.Finished ? Built : p.Idle != Idle.None ? Never : !p.Forecast.Known ? Unknown : day >= 0 ? day : Never;
            // the firm's support on every live product, nobody building, the testers its builders' bugs need: in that order
            foreach (TeamGap g in new[] { TeamGaps.Support(w, list, p), Builders(w, list, s, p.Firm.Team), TeamGaps.Testers(w, list, p) })
            {
                if (g != null)
                {
                    s.Gaps.Add(g);
                }
            }
            return s;
        }

        // Nobody at the firm builds anything (TechShort's rule), or hires to start are all it waits for; null while somebody builds or the product has nothing left to build.
        private static TeamGap Builders(TodoWorld w, TodoList list, Seen s, SectorTeam team)
        {
            TodoPlace p = s.Firm;
            if (s.Ahead.Finished || p.Idle != Idle.None || !p.Forecast.Known || s.Ahead.PerDay > 0)
            {
                return null;
            }
            RoleShort r = TodoLines.ShortOf(p, ShortRole.Builders);
            if (r != null && r.Product != 0)
            {
                TechTask t = TeamGaps.TaskOf(w, list, p, r);
                return new TeamGap { Role = ShortRole.Builders, Count = r.Count, Task = t, State = t != null && t.Urgency == TodoUrgency.UnderWay ? GapState.UnderWay : GapState.Short };
            }
            int day = 0, starting = team.Builders + team.Ml == 0 ? TechShort.Starters(w.Hiring, p.Place, ShortRole.Builders, w.Day, out day) : 0;
            return starting > 0 ? new TeamGap { Role = ShortRole.Builders, Starts = day, State = GapState.UnderWay } : null;
        }

        private static TeamGap GapOf(Seen s, ShortRole role)
        {
            for (int i = 0; i < s.Gaps.Count; i++)
            {
                if (s.Gaps[i].Role == role)
                {
                    return s.Gaps[i];
                }
            }
            return null;
        }

        private static bool Studio(TodoWorld w, Product m) => m.K == ProductKind.Game && w.Studio != null && w.Studio.GameOf(m.Id) != null;

        private static ViewLine Line(string key, params string[] pairs) => new ViewLine { Key = P + key, Pairs = pairs.Length == 0 ? null : pairs };

        private static ViewLine OverLine(string key) => new ViewLine { Key = Over + key };
    }
}
