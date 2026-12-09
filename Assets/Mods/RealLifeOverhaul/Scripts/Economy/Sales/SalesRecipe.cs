namespace RealLifeOverhaul.Economy
{
    /// <summary>A recipe set on a machine: its output and the ingredients for one batch. Machines = how many machines run it.</summary>
    public sealed class SalesRecipe
    {
        public string Output;
        public float OutputAmount;
        public string[] Inputs;
        public float[] InputAmounts;
        public int Machines;
        public string Id;
    }
}
