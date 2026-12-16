using System;
using RealLifeOverhaul.Tech;

// A lawyer's going rate is the game's own lawyer wage: that wage is already a lawyer's, so the role takes no premium of its own on it.
// It was 1.3 times the game's, so every lawyer hired at the game's wage sat at the floor of morale and their satisfaction slid each day.
internal static partial class Program
{
    private static void LawyerRate()
    {
        RoleDef lawyer = TalentCatalogue.Role(27);
        Check(lawyer.Key == "lawyer" && lawyer.GameSkill == TalentCatalogue.Lawyer, "tech lawyer: role 27 is the lawyer, priced from the game's lawyer wage");
        Check(lawyer.Pay == 1000 && TalentRules.Going(3000, lawyer, 1000, 0) == 3000, "tech lawyer: the going rate is the game's lawyer wage, no premium on it");
        Check(TalentRules.Going(3000, lawyer, 1300, 0) == 3900 && TalentRules.Going(3000, lawyer, 1000, 1000) == 3300, "tech lawyer: a shortage and a certificate still put it up");
        Check(TalentCatalogue.Role(TalentCatalogue.DataProtection).Pay == 1100 && TalentCatalogue.Role(TalentCatalogue.GraphicDesignerRole).Pay == 780,
            "tech lawyer: the other roles keep their pay");
    }
}
