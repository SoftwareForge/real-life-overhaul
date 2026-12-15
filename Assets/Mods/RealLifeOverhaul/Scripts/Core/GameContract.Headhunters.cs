namespace RealLifeOverhaul
{
    /// <summary>
    /// The game contract's lines for the headhunters' standard deal breakers (Ui/Headhunters/HeadhunterFilters): the plan shown
    /// and its deal breakers, the page's boxes with the player's clicks and Clear all, the game's deal breakers of a job type and
    /// their points, and the page's points bubble. Each part and its members are in this file alone.
    /// </summary>
    public static partial class GameContract
    {
        private const string HuntPlanType = "Buildings.Office.Headquarters.HeadhunterPlan", HuntHelper = "Buildings.Office.Headquarters.HeadhunterHelper";

        public static readonly GamePart HeadhunterFiltersPart = ContractBook.Part("headhunter_filters", null,
            "the headhunters' deal breakers kept for every job type and plan");

        public static readonly GameMember HuntShown = Field(HeadhunterFiltersPart, Game, "HeadhunterPlanUI", "currentPlan", "HeadhunterPlan");
        public static readonly GameMember HuntPlanBreakers = Field(HeadhunterFiltersPart, Game, HuntPlanType, "dealBreakerTypes", "List<String>");
        public static readonly GameMember HuntPlanSkill = Field(HeadhunterFiltersPart, Game, HuntPlanType, "skillRecruiting", "String");
        public static readonly GameMember HuntPlanBusy = Field(HeadhunterFiltersPart, Game, HuntPlanType, "isRecruiting", "Boolean");
        public static readonly GameMember HuntPlanHunter = Field(HeadhunterFiltersPart, Game, HuntPlanType, "assignedEmployeeId", "String");
        public static readonly GameMember HuntPlanPoints = Prop(HeadhunterFiltersPart, Game, HuntPlanType, "AvailableDealBreakersPoints", "Int32", false);
        public static readonly GameMember HuntPageBreakers = Field(HeadhunterFiltersPart, Game, "HeadhuntersDealBreakers", "toggledDealBreakersTypes", "List<String>");
        public static readonly GameMember HuntPagePoints = Field(HeadhunterFiltersPart, Game, "HeadhuntersDealBreakers", "availableDealBreakersPoints", "Int32");
        public static readonly GameMember HuntPageUsed = Field(HeadhunterFiltersPart, Game, "HeadhuntersDealBreakers", "usedDealBreakersPoints", "Int32");
        public static readonly GameMember HuntPageClicked = Field(HeadhunterFiltersPart, Game, "HeadhuntersDealBreakers", "onDealBreakerToggled", null);
        public static readonly GameMember HuntBoxes = Method(HeadhunterFiltersPart, Game, "HeadhuntersDealBreakers", "SetDealBreakersForSkill", "Void", "String", "Boolean");
        public static readonly GameMember HuntClearAll = Field(HeadhunterFiltersPart, Game, "HeadhuntersRecruitingTab", "clearAllDealBreakersButton", "GameObject");
        public static readonly GameMember HuntTypes = StaticMethod(HeadhunterFiltersPart, Game, HuntHelper, "GetDealBreakersForSkill", null, "String");
        public static readonly GameMember HuntData = StaticMethod(HeadhunterFiltersPart, Game, HuntHelper, "GetData", "HeadhunterDealBreakerData", "String");
        public static readonly GameMember HuntCost = Field(HeadhunterFiltersPart, Game,
            "Buildings.BuildingTypes.Office.Headquarters.Headhunter.HeadhunterDealBreakerData", "recruitmentPointCost", "Int32");
        public static readonly GameMember HuntPointsUsed = Optional(Method(HeadhunterFiltersPart, Game, "HeadhuntersRecruitingTab", "SetPointsUsed", "Void", "Int32"));
    }
}
