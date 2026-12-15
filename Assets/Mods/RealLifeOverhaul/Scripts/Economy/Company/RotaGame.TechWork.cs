namespace RealLifeOverhaul.Economy
{
    internal static partial class RotaGame
    {
        /// <summary>
        /// The game's web development agency or graphic designer while the tech sector runs it as a firm (CompanyBridges.TechWork): planned for its walk-in
        /// customers alone, the people its contracts and products need came out as surplus (owner 2026-12-15: five of a design studio's 22). It is planned as
        /// a business of work, as the sector's own types are; the customers still come, and its managers keep a shop's tasks (RotaPlace.GameFirm).
        /// </summary>
        private static bool GameFirm(BuildingRegistration reg)
        {
            return CompanyBridges.TechWork != null && CompanyBridges.TechWork(reg);
        }
    }
}
