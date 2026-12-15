using System;
using System.Globalization;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The rota planner's lines in Player.log: the self-check of each working out and a business's ladder.</summary>
    public sealed partial class CompanyDirector
    {
        private void RotaCheck(RotaPlace place, RotaSheet sheet)
        {
            if (!Verbose)
            {
                return;
            }
            RotaOutlook o = sheet.Outlook;
            double now = _rotaClock.Elapsed.TotalMilliseconds, longest = Math.Max(_rotaLongest, now);
            Logger?.Info("Company check (rota, " + place.Name + "): " + sheet.Stations.Count + " station(s) in " + sheet.Shop.Groups + " group(s), "
                         + sheet.Workers.Count + " employee(s), " + sheet.FixedCount + " left as they are, " + o.CustomersWeek
                         + " customers a week by the game's calculator, " + sheet.Shop.Margin + " a customer in hundredths ("
                         + (sheet.FromBooks ? "the books" : "the prices") + "); hours now " + o.HoursNow + ", with the staff " + o.HoursStaffed
                         + ", with all it takes " + o.HoursBest + (o.Barred ? ", with a late opening permit " + o.HoursFree : string.Empty)
                         + "; a week in hundredths " + o.ProfitNow + ", " + o.ProfitStaffed + ", " + o.ProfitBest + "; the rota it has covers "
                         + sheet.Now.CoveredHours + " of " + sheet.Now.WantedHours + " wanted hours with " + sheet.Now.UnmetCount
                         + " demand(s) unmet; worked out in " + (_rotaSpent + now).ToString("0.0", CultureInfo.InvariantCulture) + " ms over "
                         + (_rotaFrames + 1) + " frame(s), the longest share of a frame " + longest.ToString("0.0", CultureInfo.InvariantCulture)
                         + " ms (wanted: about " + _rotaSliceMs.ToString("0") + " ms, the frame that reads the game apart): "
                         + (longest <= _rotaSliceMs * 4 ? "PASS" : "SLOW"));
        }

        // One rung in a line of the log: its hours, what its week comes to and what that is made of, in whole money.
        private static string RotaRungLog(RotaSheet sheet, RotaRung r)
        {
            RotaWeekSum s = r.Sum;
            string what = r.Kind == RotaRungKind.AsItIs ? "as it is"
                : r.Kind == RotaRungKind.Best ? "best with the people (" + (r.Source == 0 ? "the week as it is" : r.Source == 1 ? "the hours kept, a new rota"
                    : r.Source == 2 ? "the hours kept less those nobody can keep" : r.Source == 4 ? "the hours kept and more, so everybody has their hours"
                    : "the hours worth opening") + ")"
                : "hire " + r.Hires;
            for (int i = 0; i < r.Hires; i++)
            {
                what += (i == 0 ? " (" : ", ") + RotaGame.GroupSkill(sheet, r.Hire[i]) + " at "
                        + (RotaLadder.Going(sheet.Shop, r.Hire[i]) / 100f).ToString("0.00", CultureInfo.InvariantCulture) + (i == r.Hires - 1 ? ")" : string.Empty);
            }
            return what + ": " + s.Hours + " h open, " + s.Manned + " manned, " + s.StaffHours + " staff h (" + s.CleanHours + " cleaning), " + s.Served
                   + " of " + s.Come + " customers served (" + s.LostUnmanned + " found nobody, " + s.LostFull + " over what the stations serve), sales "
                   + s.Sales / 100 + " (dirt takes " + s.Clean / 100 + "), wages " + s.Wages / 100 + ", fees " + s.Fees / 100 + ", theft " + s.Theft / 100
                   + ", night risk " + s.Night / 100 + ", demands " + s.Demands / 100 + ", net " + s.Net / 100
                   + (r.Kind != RotaRungKind.AsItIs ? ", gain " + r.Gain / 100 : string.Empty) + ", " + r.Plan.UnmetCount + " demand(s) unmet"
                   + (r.CleanLow >= 0 ? ", the floor at " + r.CleanLow + " at its dirtiest and under " + RotaDirt.Least + " in " + r.CleanShort + " open h" : string.Empty);
        }

        // A business's ladder in the log: the self-check line of each working out (verbose), and every rung for the test.
        private void RotaPlansLog(RotaPlace place, RotaSheet sheet, bool always)
        {
            if (!always && !Verbose)
            {
                return;
            }
            RotaLadderResult l = sheet.Ladder;
            RotaShop shop = sheet.Shop;
            bool pass = l.Count >= 1;
            int left = l.FillLeft.Count;
            for (int i = 1; i < l.Count; i++)
            {
                RotaRung r = l.Rungs[i];
                left += r.Left.Count;
                for (int w = 0; w < sheet.Workers.Count && w < r.Workers; w++)
                {
                    pass &= RotaFit.Inside(sheet.Problem.Worker[w], r.HoursOf[w]);
                }
            }
            string hours = string.Empty, rungs = string.Empty;
            for (int h = 0; h < RotaCatalogue.Hours; h++)
            {
                hours += (h > 0 ? " " : string.Empty) + l.Hourly[h];
            }
            for (int i = 0; i < l.Count; i++)
            {
                RotaRung r = l.Rungs[i];
                pass &= r.Kind != RotaRungKind.Hire || r.Gain >= RotaLadder.GainLeast || r.ForGuard || r.ForClean || r.Held;   // security, cleaning and a held hire may add too little
                rungs += (i > 0 ? " > " : string.Empty) + (r.Kind == RotaRungKind.AsItIs ? "now" : r.Kind == RotaRungKind.Best ? "best" : "hire " + r.Hires)
                         + " " + r.Sum.Hours + " h " + r.Sum.Net / 100 + (r.ForGuard ? " for security" : r.ForClean ? " for cleaning" : r.Held ? " held" : string.Empty);
            }
            string lets = string.Empty;
            for (int i = 0; i < l.LetCount && l.Lets[i].Worker < sheet.Workers.Count; i++)
            {
                lets += (i == 0 ? "; better without " : ", then ") + RotaGame.WorkerName(sheet.Workers[l.Lets[i].Worker]) + " +" + l.Lets[i].Gain / 100;
            }
            string stop = RotaLadder.Loses(l) ? "one more for " + RotaGame.GroupSkill(sheet, l.StopGroup) + " would cost " + -l.StopGain / 100 + " a week more than it brings"
                : l.Stop == RotaEnd.TooLittle ? "one more for " + RotaGame.GroupSkill(sheet, l.StopGroup) + " would add " + l.StopGain / 100
                                                        + ", under the " + l.StopNeed / 100 + " a rung must"
                : l.Stop == RotaEnd.Most ? "as many people as one ladder advises"
                : l.Stop == RotaEnd.NoAdvice ? "no hours are advised here"
                : l.Stop == RotaEnd.Stock ? "one more for " + RotaGame.GroupSkill(sheet, l.StopGroup) + " would add " + l.StopGain / 100 + ", under the "
                                            + l.StopNeed / 100 + " a rung must, because the goods run out first"
                : "everybody the paying hours take is there";
            string line = "Company check (rota plans, " + place.Name + "): " + rungs + "; recommended rung " + l.Recommended + lets + "; ends because " + stop + "; "
                          + (l.Mode == RotaMode.StaffFirst ? "staff first" : "lean")
                          + (l.ModeAuto ? " (chosen by the week: lean " + l.LeanNet / 100 + ", staff first " + l.StaffNet / 100 + ")" : " (the player's choice)")
                          + (shop.Cleaned ? "; the cleaning service cleans it" : string.Empty)
                          + "; everybody in every plan inside the hours a week they ask for or without hours (" + left + " left without, over the plans and the fill)"
                          + "; customers a week by the hour of the day (the game's calculator): " + hours + "; a customer " + shop.Margin
                          + " hundredths, satisfaction " + shop.Content + ", cleanliness " + shop.CleanNow + ", dirt a customer " + shop.DirtPerCustomer
                          + " and a cleaner's hour " + shop.CleanPerHour + " (thousandths of a point, " + (shop.Dirt.Known ? "its floor known spot by spot" : "by its mean dirt")
                           + "), theft a customer " + shop.TheftRate
                          + " hundredths up to " + shop.TheftLimit + " an hour, a night shut " + shop.NightRisk + " hundredths; " + l.Steps + " step(s): "
                          + (pass ? "PASS" : "FAIL");
            if (always)
            {
                Logger?.Warn(line);
            }
            else
            {
                Logger?.Info(line);
            }
            for (int i = 0; always && i < l.Count; i++)
            {
                Logger?.Warn("Company test (rota plans, " + place.Name + "), rung " + i + ", " + RotaRungLog(sheet, l.Rungs[i]) + ".");
            }
        }
    }
}
