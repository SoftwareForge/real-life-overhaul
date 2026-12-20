using System;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Tech;

// The game's web development agency hires programmers only, but the sector asks it for support people (customer service) for its
// apps: the rota gave them 0 hours and called them surplus, and the hour's seating left them out (owner, 20 Dec 2026). The sector
// now seats customer service there (SeatRules.DeskOf) and the rota counts it at the agency's desks while the sector runs it.
internal static partial class Program
{
    private static void WebAgencySupport()
    {
        int web = (int)FirmKind.WebAgency, design = (int)FirmKind.Design;
        string[] desk = SeatRules.DeskOf(web);
        Check(Array.IndexOf(desk, TalentCatalogue.Programmer) >= 0 && Array.IndexOf(desk, TalentCatalogue.CustomerService) >= 0,
            "web agency: the sector seats programmers and customer service at the game's web development agency");
        Check(SeatRules.PrimaryOf(web).Length == 1 && SeatRules.PrimaryOf(web)[0] == TalentCatalogue.Programmer,
            "web agency: what the game's type is hired under is still its own (programmers); only the sector's seating adds to it");
        bool same = true;
        for (int kind = 0; kind < (int)FirmKind.Count; kind++)
        {
            same &= kind == web || ReferenceEquals(SeatRules.DeskOf(kind), SeatRules.PrimaryOf(kind));
        }
        Check(same && SeatRules.DeskOf(-1).Length == 0, "web agency: every other kind seats what it is hired under, as before");
        Check(SeatRules.Seats(web, TalentCatalogue.CustomerService) && SeatRules.Seats(web, TalentCatalogue.Programmer) && !SeatRules.Seats(web, TalentCatalogue.Lawyer)
              && !SeatRules.Seats(design, TalentCatalogue.CustomerService),
            "web agency: the hour's seating gives a customer service hire a desk at the agency; a lawyer there, or support at the graphic designer, are still left alone");
        Check(SeatRules.Seats(web, TalentCatalogue.Role(TalentCatalogue.ItSupport).GameSkill) && SeatRules.Seats(web, TalentCatalogue.Role(TalentCatalogue.CustomerSuccess).GameSkill),
            "web agency: IT support and customer success, the roles a support gap asks for, are seated there");

        // the rota's rule at an office desk: the game's own list leaves customer service out, the sector's takes it
        string[] item = SeatRules.WithModDesk(SeatRules.GameDesk);
        string[] gameOwn = { TalentCatalogue.Programmer };
        string[] before = RotaSkillRules.Taken(item, gameOwn, null, true), now = RotaSkillRules.Taken(item, desk, null, true);
        Check(before != null && !RotaSkillRules.Has(before, TalentCatalogue.CustomerService), "web agency: by the game's list alone a customer service hand takes no desk there (the fault)");
        Check(now != null && RotaSkillRules.Has(now, TalentCatalogue.CustomerService) && RotaSkillRules.Has(now, TalentCatalogue.Programmer) && !RotaSkillRules.Has(now, TalentCatalogue.Lawyer),
            "web agency: by the sector's list the rota stands customer service and programmers at a desk there, still no lawyer");
        Check(RotaSkillRules.Pick(item, desk, null) == TalentCatalogue.Programmer, "web agency: the desks' group is still named and priced by programmers");
    }
}
