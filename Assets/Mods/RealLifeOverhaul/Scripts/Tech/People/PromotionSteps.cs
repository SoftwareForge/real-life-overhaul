namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What a promotion needs, one by one with its figures, read by the same numbers as <see cref="TalentRules.CanPromote"/>:
    /// the Career page ticks each so the player sees which is missing.
    /// </summary>
    public struct PromotionSteps
    {
        public bool RatingMet, DaysMet, SkillMet, LevelLeft, NotLeaving, WindowOpen;
        public int Rating, RatingNeeds, NextReview, Days, DaysNeed, Skill, SkillNeeds;

        /// <summary>Every need met: a promotion is open.</summary>
        public bool All => RatingMet && DaysMet && SkillMet && LevelLeft && NotLeaving && WindowOpen;

        /// <summary>The needs of a promotion for one professional with <paramref name="mainPoints"/> in the main skill.</summary>
        public static PromotionSteps Of(Profile p, int day, int year, int mainPoints)
        {
            var s = new PromotionSteps
            {
                Rating = p.Rating,
                RatingNeeds = TalentCatalogue.PromoteRating,
                NextReview = p.ReviewDay,
                Days = day - p.LevelDay,
                DaysNeed = TalentCatalogue.Scaled(TalentCatalogue.PromoteDaysInLevel, year),
                Skill = mainPoints,
                LevelLeft = p.Level < p.Def.MostLevel && p.Level + 1 < TalentCatalogue.Levels,
                NotLeaving = p.NoticeEnd == 0,
                WindowOpen = p.PromoteEnd >= 0
            };
            s.SkillNeeds = s.LevelLeft ? TalentCatalogue.LevelSkillLeast[p.Level + 1] - 5 : 100;
            s.RatingMet = s.Rating >= s.RatingNeeds;
            s.DaysMet = s.Days >= s.DaysNeed;
            s.SkillMet = s.Skill >= s.SkillNeeds;
            return s;
        }
    }
}
