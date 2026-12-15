using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The kinds of role a firm can lack, in the order the lists show them.</summary>
    public enum ShortRole
    {
        Builders = 0, Designers = 1, Support = 2, Reliability = 3, Security = 4, Testers = 5, Sellers = 6
    }

    /// <summary>One kind of role a firm lacks, why it matters, and what the player (or the firm's manager) is already doing about it.</summary>
    public sealed class RoleShort
    {
        public ShortRole Role;
        public int Count;                      // people short, with the accepted hires who have not started already taken off; 21 is "20 or more"
        public string Place = string.Empty, Firm = string.Empty;
        public int Contract, Product;          // the contract or product it is because of, 0 none
        public bool Harm;                      // work already late, or customers leaving
        public int AdUntil, Applicants;        // the player's own open ad or search for it: its last day, and the applicants still to decide on
        public int Starting, StartDay;         // accepted hires who have not started, and the day the first starts
        public string LooksName;               // the Tech manager is looking (a hiring duty, at work), or null

        /// <summary>Somebody is looking: the player's open ad or search, or the manager. Hires are not part of it; they are taken off <see cref="Count"/>.</summary>
        public bool UnderWay => AdUntil > 0 || LooksName != null;

        /// <summary>The TalentCatalogue role a new ad for this starts with, for a firm of a kind.</summary>
        public int RoleFor(int firmKind)
        {
            switch (Role)
            {
                case ShortRole.Builders: return TechShort.BuilderRole(firmKind);
                case ShortRole.Designers: return TalentCatalogue.UxDesigner;
                case ShortRole.Support: return TalentCatalogue.CustomerSuccess;
                case ShortRole.Reliability: return TalentCatalogue.Sre;
                case ShortRole.Security: return TalentCatalogue.SecurityAnalyst;
                case ShortRole.Testers: return TalentCatalogue.QaTester;
                default: return TalentCatalogue.SalesExecutive;
            }
        }
    }

    /// <summary>
    /// Which roles a firm lacks, the one source for the task list, the contract, product and firm pages and Open Roles. Builders and designers come from the forecast,
    /// support exactly, the other four as the firm's page names them (<see cref="SectorViews.Next"/>). Accepted hires who have not started are taken off; an open ad
    /// or search for that kind of role at the place, or the manager looking, makes the row under way. Game-free. COST: a pass over the ads and applicants.
    /// </summary>
    public static class TechShort
    {
        /// <summary>
        /// Adds a firm's missing roles to <paramref name="into"/> (it is not cleared): builders and designers, then support, and with the sector's rules on
        /// (<paramref name="sector"/>) reliability, security, testers and sellers. Reads of the firm: Place, Name, Kind, Team, Customers and SupportNeeded (the four
        /// others also by Team), and Crew; nothing else, so the caller may fill just those when the sector is off. With no firm (<paramref name="s"/> null) nothing is added.
        /// A firm nobody works at, the owner neither, lacks its first person, known week or not, and no seller beside. <paramref name="full"/> is the crew of a whole
        /// working day each (the forecast's), which the testers' count reads; null reads the firm's Crew.
        /// </summary>
        public static void Of(SectorPlace s, bool sector, Forecast f, HiringFile hiring, ManagerPost post, bool managerThere, int day, List<RoleShort> into, Crew? full = null)
        {
            if (s == null || f == null)
            {
                return;
            }
            int builders = f.Known ? f.Short.Builders : 0, designers = f.Known ? f.Short.Designers : 0, product = 0;
            int because = f.Known ? f.Short.Because : 0, becauseDesign = f.Known ? f.Short.BecauseDesign : 0;
            int nobody = f.Known && s.Team.Builders + s.Team.Ml == 0 ? Unbuilt(f) : 0;
            if (nobody != 0)
            {
                builders = Math.Max(builders, 1);
                product = nobody;
            }
            bool empty = s.Team.People == 0 && !f.Brings && !Worked(s.Crew);
            if (empty && builders == 0 && designers == 0 && (CompetitorRules.Makes(s.Kind) != 0 || CompetitorRules.Takes(s.Kind) != 0))
            {
                bool design = FirstRole(s.Kind) == ShortRole.Designers;
                builders = design ? 0 : 1;
                designers = design ? 1 : 0;
            }
            Put(into, new RoleShort { Role = ShortRole.Builders, Place = s.Place, Firm = s.Name, Contract = because, Product = product, Harm = because != 0 && f.Of(because).Late },
                builders, hiring, post, managerThere, day);
            Put(into, new RoleShort { Role = ShortRole.Designers, Place = s.Place, Firm = s.Name, Contract = becauseDesign, Harm = becauseDesign != 0 && f.Of(becauseDesign).Late },
                designers, hiring, post, managerThere, day);
            Gaps(s, sector, !empty, full ?? s.Crew, hiring, post, managerThere, day, into);
        }

        // Somebody was at work on the last day, if only the owner.
        private static bool Worked(in Crew c) => c.Engineering + c.Design + c.Web + c.Testing + c.Product + c.Selling + c.Support > 0;

        /// <summary>Who a firm of the kind starts with: the first role it wants, or the people its work asks for where no wish is written down.</summary>
        public static ShortRole FirstRole(int firmKind)
        {
            var wanted = new int[3];
            return FirmsRules.Wanted(firmKind, wanted) > 0 ? (Fits(ShortRole.Designers, TalentCatalogue.Role(wanted[0])) ? ShortRole.Designers : ShortRole.Builders)
                : CompetitorRules.Takes(firmKind) == 1 << (int)WorkKind.Branding ? ShortRole.Designers : ShortRole.Builders;
        }

        /// <summary>
        /// So many people of a role wanted for a reason the forecast does not speak of, with the same test of hires, ads and the manager as every other entry.
        /// Null when the hires who have still to start cover them all.
        /// </summary>
        public static RoleShort For(string place, string firm, ShortRole role, int count, HiringFile hiring, ManagerPost post, bool managerThere, int day)
        {
            var found = new List<RoleShort>(1);
            Put(found, new RoleShort { Role = role, Place = place, Firm = firm }, count, hiring, post, managerThere, day);
            return found.Count > 0 ? found[0] : null;
        }

        // A product has no need of builders, so none is invented: only when no product that is still being built gets any points (the owner's own hours count) is one
        // missing. The id of the first such product, 0 when there is none, or when every product has nothing left to build.
        private static int Unbuilt(Forecast f)
        {
            int first = 0;
            for (int i = 0; i < f.Products.Count; i++)
            {
                ProductAhead p = f.Products[i];
                if (p.Finished)
                {
                    continue;
                }
                if (p.PerDay > 0)
                {
                    return 0;
                }
                first = first == 0 ? p.Id : first;
            }
            return first;
        }

        // Support, and with the sector the tests of SectorViews.Gap, each on its own so that every gap shows, not only the first.
        private static void Gaps(SectorPlace s, bool sector, bool sellers, in Crew crew, HiringFile hiring, ManagerPost post, bool there, int day, List<RoleShort> into)
        {
            string place = s.Place, firm = s.Name;
            SectorTeam t = s.Team;
            int kind = SectorRules.Clamp(s.Kind, 0, (int)FirmKind.Count - 1);
            if (s.SupportNeeded > t.Support && s.Customers > 0)
            {
                Put(into, new RoleShort { Role = ShortRole.Support, Place = place, Firm = firm, Harm = true }, (int)TeamNeedRules.Support(s.SupportNeeded, t.Support).More, hiring, post, there, day);
            }
            if (!sector)
            {
                return;
            }
            if ((kind == (int)FirmKind.Software || kind == (int)FirmKind.AiLab) && s.Customers > 0 && t.Reliability == 0)
            {
                Put(into, new RoleShort { Role = ShortRole.Reliability, Place = place, Firm = firm }, 1, hiring, post, there, day);
            }
            if (s.Customers > 1000 && t.Security == 0)
            {
                Put(into, new RoleShort { Role = ShortRole.Security, Place = place, Firm = firm }, 1, hiring, post, there, day);
            }
            if (t.Builders >= 4 && t.Testers == 0 && FirmsCatalogue.MakesProducts[kind] != 0)
            {
                int testers = (int)Math.Max(1L, TeamNeedRules.Testers(crew, t, s.Focus).More);   // as many as the product pages ask for, at least one
                Put(into, new RoleShort { Role = ShortRole.Testers, Place = place, Firm = firm }, testers, hiring, post, there, day);
            }
            if (sellers && t.Sellers == 0 && (FirmsCatalogue.TakesWork[kind] != 0 || kind == (int)FirmKind.Software))
            {
                Put(into, new RoleShort { Role = ShortRole.Sellers, Place = place, Firm = firm }, 1, hiring, post, there, day);
            }
        }

        // Takes the accepted hires off, leaves the row out at none, and says who is looking.
        private static void Put(List<RoleShort> into, RoleShort r, int count, HiringFile hiring, ManagerPost post, bool there, int day)
        {
            if (count <= 0)
            {
                return;
            }
            r.Starting = Starters(hiring, r.Place, r.Role, day, out r.StartDay);
            bool most = (r.Role == ShortRole.Builders || r.Role == ShortRole.Designers) && count > FirmForecast.MostPeople;   // "20 or more": not counted down
            r.Count = most ? count : Math.Max(0, count - r.Starting);
            if (r.Count == 0)
            {
                return;
            }
            for (int i = 0; hiring != null && i < hiring.Ads.Count; i++)
            {
                JobAd ad = hiring.Ads[i];
                if (ad.Place != r.Place || !ad.Open(day) || !Fits(r.Role, TalentCatalogue.Role(ad.Role)) || HireOffers.Full(hiring, ad))
                {
                    continue;
                }
                if (post != null && there && post.Has(FirmManagerCatalogue.DutyHire) && post.Ads.Contains(ad.Id))
                {
                    r.LooksName = post.Name;   // the manager's ad is the manager looking, not the player's
                }
                else
                {
                    r.AdUntil = Math.Max(r.AdUntil, ad.To);
                    r.Applicants += Deciding(hiring, ad.Id);
                }
            }
            into.Add(r);
        }

        // Applicants of an ad who have not been taken on or turned away.
        private static int Deciding(HiringFile hiring, int ad)
        {
            int n = 0;
            for (int i = 0; i < hiring.Applicants.Count; i++)
            {
                Applicant a = hiring.Applicants[i];
                n += a.Ad == ad && a.Live && a.Stage < (int)ApplyStage.Accepted ? 1 : 0;
            }
            return n;
        }

        /// <summary>
        /// How many accepted hires for a kind of role at a place have not started, whichever ad or search brought them, and the day the first starts (today, for one whose
        /// day has come and who could not start yet; 0 with none). A hire whose ad is gone has been withdrawn and does not count.
        /// </summary>
        public static int Starters(HiringFile hiring, string place, ShortRole role, int day, out int startDay)
        {
            startDay = 0;
            int n = 0;
            for (int i = 0; hiring != null && i < hiring.Applicants.Count; i++)
            {
                Applicant a = hiring.Applicants[i];
                JobAd ad = a.Stage == (int)ApplyStage.Accepted ? hiring.AdOf(a.Ad) : null;
                if (ad == null || ad.Place != place || !Fits(role, TalentCatalogue.Role(ad.Role)))
                {
                    continue;
                }
                int starts = Math.Max(a.Start, day);
                startDay = n++ == 0 ? starts : Math.Min(startDay, starts);
            }
            return n;
        }

        /// <summary>True for a role of the kind: builders are everybody whose points build (the team lines count them so), the rest by family or role.</summary>
        public static bool Fits(ShortRole kind, RoleDef r)
        {
            if (r == null)
            {
                return false;
            }
            switch (kind)
            {
                case ShortRole.Builders: return FirmsRules.Builds(r);
                case ShortRole.Designers: return r.Family == Family.Design;
                case ShortRole.Support: return r.Family == Family.Support;
                case ShortRole.Reliability: return r.Id == TalentCatalogue.Sre || r.Id == TalentCatalogue.DevOps;
                case ShortRole.Security: return r.Family == Family.Security;
                case ShortRole.Testers: return r.Id == TalentCatalogue.QaTester;
                default: return r.Family == Family.Commercial;
            }
        }

        /// <summary>The first role a firm of the kind wants that builds, else a software engineer.</summary>
        internal static int BuilderRole(int firmKind)
        {
            var wanted = new int[3];
            int n = FirmsRules.Wanted(firmKind, wanted);
            for (int i = 0; i < n; i++)
            {
                if (FirmsRules.Builds(TalentCatalogue.Role(wanted[i])))
                {
                    return wanted[i];
                }
            }
            return TalentCatalogue.SoftwareEngineer;
        }
    }
}
