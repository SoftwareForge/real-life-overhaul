namespace RealLifeOverhaul
{
    /// <summary>
    /// The game contract's lines for the count of people picked in My Employees (Ui/Employees/PickedCount): the mass actions'
    /// drop-down and the label it writes its words in. Each part and its members are in this file alone.
    /// </summary>
    public static partial class GameContract
    {
        public static readonly GamePart PickedCountPart = ContractBook.Part("picked_count", null, "the count of people picked in the game's My Employees");

        public static readonly GameMember PickedDrop = Field(PickedCountPart, Game, "UI.Smartphone.Apps.MyEmployees.MyEmployeesMassActionsUI", "massActionDropdown", "Dropdown");
        public static readonly GameMember PickedLabel = Field(PickedCountPart, Game, "UI.Elements.Dropdown", "selectedOptionPlaceholderLabel", "TMP_Text");
    }
}
