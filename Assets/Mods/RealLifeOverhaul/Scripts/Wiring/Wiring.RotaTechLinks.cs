using System;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The rota with the tech sector: the game's own web development agency and graphic designer are firms of the sector while it runs (Tech/Firms/FirmsGame.KindOf), their
        /// people working its contracts and products in the hours of their shifts. The rota plans them as it plans the sector's own types (every workstation every open hour).
        /// </summary>
        internal static class RotaTechLinks
        {
            internal static bool Works(BuildingRegistration at)
            {
                try
                {
                    return at != null && TechDirector.Instance != null && GoingPublic.Mine(at) && !TechTypes.Is(at.businessTypeName) && FirmsGame.KindOf(at.businessTypeName) >= 0;
                }
                catch (Exception e)
                {
                    Fault("RotaTechLinks.Works", e);
                    return false;
                }
            }
        }
    }
}
