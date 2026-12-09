using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The bulk actions of the Company app's ticked rows (CompanyApp.Marks): each done for every row as the single page does it,
    /// with one log line and one notification for all.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        /// <summary>
        /// A raise to the going rate for each of them who may be given one now, as GiveRaise gives it (StaffRules.CanGive: paid
        /// under the going rate, nothing waiting on their page, the rest since the last raise over); nobody is paid less. How
        /// many were raised; the rest are skipped.
        /// </summary>
        public int GiveRaises(IList<string> ids, out int skipped)
        {
            int raised = 0, more = 0;
            skipped = 0;
            for (int i = 0; i < ids.Count; i++)
            {
                StaffFile f = On(CompanyPart.Staff) ? _state.Employee(ids[i]) : null;
                if (f == null || !StaffRules.CanGive(f, Save.Day))
                {
                    skipped++;
                    continue;
                }
                f.AskDay = Save.Day;
                f.AskTo = f.Going;
                more += StaffRules.RaiseFor(f, RaiseAnswer.Agree);
                StaffRules.Answer(f, RaiseAnswer.Agree, Save.Day);
                raised++;
            }
            if (raised == 0)
            {
                return 0;
            }
            Logger?.Info("Company: " + raised + " ticked member(s) of staff raised to the going rate together, " + more + " more an hour in all (hundredths), "
                         + skipped + " skipped; no wage of the game's is changed.");
            Notify(NotificationType.Success, "reallife_co_note_marks_raised", new Dictionary<string, string>
            {
                { "count", raised.ToString() }, { "raise", CompanyText.Wage(more) }, { "skipped", skipped.ToString() }
            }, 8f);
            Recount();
            Changed();
            return raised;
        }

        /// <summary>
        /// Cover from one insurer for each place and kind not insured yet that the insurer will write, as BuyCover buys it.
        /// How many were taken out; the rest are skipped.
        /// </summary>
        public int BuyCovers(IList<string> places, IList<int> kinds, int insurer, out int skipped)
        {
            int bought = 0, premiums = 0, term = CompanyCatalogue.TermDays(CompanyGame.DaysPerYear);
            skipped = 0;
            bool on = On(CompanyPart.Cover) && insurer >= 0 && insurer < CompanyCatalogue.Insurers;
            for (int i = 0; i < places.Count && i < kinds.Count; i++)
            {
                CompanyShop shop = on ? ShopAt(places[i]) : null;
                int kind = kinds[i];
                Policy p = shop != null && kind >= 0 && kind < CompanyCatalogue.CoverKinds ? shop.File.Cover[kind] : null;
                if (p == null || p.Active || !CoverRules.WillWrite(p, insurer))
                {
                    skipped++;
                    continue;
                }
                int premium = Quote(shop, kind, insurer);
                CoverRules.Buy(p, insurer, premium, Save.Day, term);
                bought++;
                premiums += premium;
            }
            if (bought == 0)
            {
                return 0;
            }
            Logger?.Info("Company: " + bought + " ticked policy(ies) bought together from insurer " + insurer + ", " + premiums + " a day in all, " + skipped + " skipped.");
            Notify(NotificationType.Success, "reallife_co_note_marks_cover", new Dictionary<string, string>
            {
                { "count", bought.ToString() }, { "insurer", CompanyText.Insurer(insurer) }, { "premium", CompanyText.Money(premiums) }, { "skipped", skipped.ToString() }
            }, 8f);
            Changed();
            return bought;
        }
    }
}
