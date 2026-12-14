using System;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Sessions
{
    /// <summary>What the to do list is told of a session that waits (SessionDirector.Waiting). Game-free: EconomyCheck's TechTodoSessionChecks hold it.</summary>
    public static class SessionWaitRules
    {
        /// <summary>
        /// The row of a kind that is due and not blocked: <paramref name="rec"/> its record or null, <paramref name="manager"/> who is at work there or null,
        /// and the office's computer workstations with those nobody is rostered at.
        /// </summary>
        public static SessionWait Row(SessionDef def, SessionAsk ask, string title, SessionRecord rec, string manager, int desks, int free)
        {
            SessionNeed need = SessionRules.Missing(def, desks, free, out int missing);
            return new SessionWait
            {
                Place = ask.Place,
                Session = def.Id,
                Title = title,
                Minutes = Minutes(def, ask),
                Delegable = def.Delegable,
                Delegated = def.Delegable && rec != null && rec.Delegated,
                Manager = def.Delegable ? manager : null,
                DesksMissing = missing,
                OwnDeskMissing = need == SessionNeed.OwnDesk
            };
        }

        // With the sound choices; a fault in the kind's own judgement counts its first ones.
        private static int Minutes(SessionDef def, SessionAsk ask)
        {
            var choices = new int[def.Steps.Length];
            try
            {
                SessionRules.SoundChoices(def, ask, choices);
            }
            catch (Exception)
            {
                Array.Clear(choices, 0, choices.Length);
            }
            return SessionRules.Minutes(def, choices);
        }
    }
}
