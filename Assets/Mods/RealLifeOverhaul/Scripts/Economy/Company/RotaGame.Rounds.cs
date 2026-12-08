using System.Collections.Generic;
using Buildings.Office.Headquarters;
using Entities;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The hours of the day a logistics route's goods reach a shop, for <see cref="RotaStock.Round"/>.</summary>
    internal static partial class RotaGame
    {
        private static readonly List<int> RoundHours = new List<int>(4);

        // The hours the goods of a route's stop arrive at, a bit each: the departures of the trips this mod runs plus the drive,
        // else the game's own round at 2. No entry is made for a route the player never set (LogisticsDirector.Departures).
        // With <paramref name="drive"/> off, the departures alone (for the stamp: a drive measured anew never makes a sheet stale; no allocation).
        private static uint RoundBits(LogisticsManagerPlan plan, LogisticsManagerPlanDestination stop, bool drive = true)
        {
            LogisticsDirector director = LogisticsDirector.Instance;
            if (director != null && director.Departures(plan, RoundHours) && LogisticsGame.From(plan) != null)
            {
                string place = drive && stop != null ? LogisticsGame.Key(stop.deliveryTargetAddress) : null;
                uint bits = RotaStock.RoundBits(RoundHours, drive ? director.ArriveHours(plan.id, place) : 0);
                if (bits != 0)
                {
                    return bits;
                }
            }
            return 1u << RotaStock.RoundHour;
        }
    }
}
