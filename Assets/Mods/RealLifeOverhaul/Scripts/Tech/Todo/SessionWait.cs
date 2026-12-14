namespace RealLifeOverhaul.Tech
{
    /// <summary>A desk session that waits at one of the player's firms, for the to do list (TechBridges.SessionsWaiting). Game-free: EconomyCheck compiles this file.</summary>
    public sealed class SessionWait
    {
        public string Place, Session, Title;   // the business's place key, the kind's id, its name in the player's language
        public int Minutes;                    // with the sound choices
        public bool Delegable, Delegated;      // a manager can take it; it is handed to the manager there
        public string Manager;                 // who is at work there and can take it, or takes it when Delegated; null with nobody, or for a kind no manager takes
        public int DesksMissing;               // computer workstations the office is certain to be short of; 0 as well when it could not be counted
        public bool OwnDeskMissing;            // desks enough, but somebody is on the rota at every one
    }
}
