namespace RealLifeOverhaul.Economy
{
    /// <summary>One item's week at one business: what a sales page of the game shows. Game-free.</summary>
    public struct SaleLine
    {
        public string Business;
        public string Type;
        public string Item;
        public int Units;
        public float Revenue;
    }
}
