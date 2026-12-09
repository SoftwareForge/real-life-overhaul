namespace RealLifeOverhaul.Economy
{
    /// <summary>Whether a sheet row's item is bought in or made by the player's own factories.</summary>
    public enum SalesSource
    {
        Bought = 0,
        Made = 1,
    }

    /// <summary>One item of the sales sheet. Need = what a week of buffered sales (and of use as an ingredient) calls for.</summary>
    public sealed class SalesRow
    {
        public string Item;
        public SalesSource Source;
        public int Sold;
        public float Revenue;
        public int Businesses;
        public string[] Types;
        public int Used;
        public int Need;
        public int OnHand;
        public bool Service;
    }
}
