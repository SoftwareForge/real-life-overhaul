using System;
using System.Collections.Generic;
using Buildings.Office.Headquarters;

namespace RealLifeOverhaul.Economy
{
    public sealed partial class LogisticsDirector
    {
        // The minutes a trip took from leaving to each stop, by route and stop: the last one seen. Not saved; the rota's read of the
        // goods asks it where a stop's delivery arrives.
        private readonly Dictionary<(string, string), int> _drive = new Dictionary<(string, string), int>();

        /// <summary>
        /// A route's departure hours as the trips run them (the player's, else the defaults), ascending, without making an entry for the
        /// route. False, with <paramref name="hours"/> empty, while the trips are not running.
        /// </summary>
        public bool Departures(LogisticsManagerPlan plan, List<int> hours)
        {
            hours.Clear();
            if (!TripsOn || _trips == null || plan == null || plan.id == null)
            {
                return false;
            }
            if (_trips.Routes.TryGetValue(plan.id, out RouteTimes r) && r.Set)
            {
                TripRules.Hours(r.First, r.Runs, r.Gap, hours);
            }
            else
            {
                TripRules.Default(ShortLived(plan), out int first, out int runs, out int gap);
                TripRules.Hours(first, runs, gap, hours);
            }
            return hours.Count > 0;
        }

        /// <summary>The whole hours after a departure that goods reach a stop of the route: what its last trip took, at least one.</summary>
        public int ArriveHours(string plan, string place)
        {
            return plan != null && place != null && _drive.TryGetValue((plan, place), out int minutes) ? Math.Max(1, (minutes + 59) / 60) : 1;
        }

        // A trip has left: its stops' arrivals are remembered for ArriveHours.
        private void Remember(Trip t)
        {
            for (int k = 0; k < t.Stops.Count; k++)
            {
                _drive[(t.Plan, t.Stops[k].Place)] = Math.Max(0, t.Stops[k].Arrive - t.Depart);
            }
        }
    }
}
