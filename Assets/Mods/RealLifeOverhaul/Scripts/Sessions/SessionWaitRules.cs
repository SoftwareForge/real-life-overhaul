using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Sessions
{
    /// <summary>A piece of an office's furniture as the save keeps it: somebody can be put at it, it is a computer, it is a workstation, somebody is on the week's rota at it.</summary>
    public struct SessionSeat
    {
        public bool Assignable, Computer, Workstation, Rostered;
    }

    /// <summary>What the to do list is told of a session that waits (SessionDirector.Waiting). Game-free: EconomyCheck's TechTodoSessionChecks hold it.</summary>
    public static class SessionWaitRules
    {
        public const int Unknown = -1;   // an office whose desks could not be counted: nothing is said to be missing there

        /// <summary>
        /// The desks of an office the player is not in, and those nobody is rostered at. Counted generously, so one is said to be missing only when it is
        /// certain: a desk without its chair counts here, and is noticed in the office itself.
        /// </summary>
        public static void Desks(List<SessionSeat> items, out int desks, out int free)
        {
            desks = free = 0;
            for (int i = 0; i < items.Count; i++)
            {
                SessionSeat s = items[i];
                if (s.Assignable && s.Computer && s.Workstation)
                {
                    desks++;
                    free += s.Rostered ? 0 : 1;
                }
            }
        }

        /// <summary>
        /// The row of a kind that is due and not blocked: <paramref name="rec"/> its record or null, <paramref name="manager"/> who is at work there or null,
        /// and the office's computer workstations with those nobody is rostered at, or <see cref="Unknown"/>. <paramref name="fault"/>: what the kind's own
        /// judgement of its choices threw, for the caller to log; null with none.
        /// </summary>
        public static SessionWait Row(SessionDef def, SessionAsk ask, string title, SessionRecord rec, string manager, int desks, int free, out Exception fault)
        {
            int missing = 0;
            SessionNeed need = desks < 0 ? SessionNeed.None : SessionRules.Missing(def, desks, free, out missing);
            return new SessionWait
            {
                Place = ask.Place,
                Session = def.Id,
                Title = title,
                Minutes = Minutes(def, ask, out fault),
                Delegable = def.Delegable,
                Delegated = def.Delegable && rec != null && rec.Delegated,
                Manager = def.Delegable ? manager : null,
                DesksMissing = missing,
                OwnDeskMissing = need == SessionNeed.OwnDesk
            };
        }

        // With the sound choices; a fault in the kind's own judgement counts its first ones.
        private static int Minutes(SessionDef def, SessionAsk ask, out Exception fault)
        {
            fault = null;
            var choices = new int[def.Steps.Length];
            try
            {
                SessionRules.SoundChoices(def, ask, choices);
            }
            catch (Exception e)
            {
                fault = e;
                Array.Clear(choices, 0, choices.Length);
            }
            return SessionRules.Minutes(def, choices);
        }
    }
}
