using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The picked person's pages say what their actions need or do: a promotion's needs ticked one by one, a rise against the going rate,
    /// each skill's value beside its course, what the work arrangement and the restraint clause do, and on the file what needs the player.
    /// </summary>
    public sealed partial class RolesApp
    {
        // The promotion's needs, each ticked or not; true when a promotion is open (its button goes with the rises).
        private bool WritePromotion(InfoBox box, Person person, int day, int year)
        {
            Profile p = person.File;
            PromotionSteps s = PromotionSteps.Of(p, day, year, person.MainPoints);
            if (s.All)
            {
                box.Line(TechText.Fill("reallife_roles_career_promote", "level", TechText.Level(p.Level + 1), "percent", TechText.Bp(TalentCatalogue.PromotePayBp)));
                return true;
            }
            if (!s.LevelLeft)
            {
                box.Line(TechText.T("reallife_roles_promo_top", "level", TechText.Level(p.Level)));
                return false;
            }
            string need = s.RatingNeeds.ToString(), next = s.NextReview.ToString();
            box.Check(s.Rating <= 0 ? TechText.Fill("reallife_roles_promo_rating_none", "need", need, "day", next)
                : s.RatingMet ? TechText.Fill("reallife_roles_promo_rating_met", "have", s.Rating.ToString(), "need", need)
                : TechText.Fill("reallife_roles_promo_rating", "have", s.Rating.ToString(), "need", need, "day", next), s.RatingMet);
            box.Check(TechText.Fill("reallife_roles_promo_days", "have", Mathf.Max(0, s.Days).ToString(), "need", s.DaysNeed.ToString(), "level", TechText.Level(p.Level)), s.DaysMet);
            box.Check(TechText.Fill("reallife_roles_promo_skill", "have", TechText.Percent(s.Skill), "need", TechText.Percent(s.SkillNeeds)), s.SkillMet);
            if (!s.NotLeaving)
            {
                box.Note(TechText.T("reallife_roles_promo_leaving"));
            }
            else if (!s.WindowOpen)
            {
                box.Note(TechText.T("reallife_roles_promo_lapsed", "day", next));
            }
            return false;
        }

        // The rise buttons with the wage now, the going rate and the wage after each; while the last rise rests, when the next can come.
        private void WriteRises(InfoBox box, Person person, int day, bool promote)
        {
            Profile p = person.File;
            string key = p.Id;
            if (!TalentRules.CanRise(p, day))
            {
                box.Note(TechText.T("reallife_wage_rested_line", "day", WageRules.NextDay(p.RecognisedDay).ToString()));
                return;
            }
            PayOf(person, out int paid, out int going);
            box.Line(TechText.Fill("reallife_roles_rise_line", "now", TechText.Rate(paid), "going", TechText.Rate(going),
                "percent", TechText.Bp(300) + " / " + TechText.Bp(800), "after", TechText.Rate(After(paid, 300)) + " / " + TechText.Rate(After(paid, 800))));
            Transform rises = box.ButtonRow();
            if (promote)
            {
                InfoBox.Button(rises, InfoBox.Positive, "reallife_roles_button_promote", () => Do(() => _director.Promote(key)));
            }
            InfoBox.Button(rises, InfoBox.Additional, "reallife_roles_button_rise_3", () => Do(() => _director.GiveRise(key, 300)));
            InfoBox.Button(rises, InfoBox.Additional, "reallife_roles_button_rise_8", () => Do(() => _director.GiveRise(key, 800)));
        }

        private static int After(int cents, int bp)
        {
            return (int)((long)cents * (10000 + bp) / 10000);
        }

        // Each skill's value beside what its course adds and costs (less with the player's own academy).
        private void WriteCourses(InfoBox box, Person person)
        {
            Profile p = person.File;
            RoleDef r = p.Def;
            int share = TechBridges.CourseShare();
            int feeA = (int)((long)Prices.At(TalentRules.CourseFee(p.A / 1000)) * share / 10000), feeB = (int)((long)Prices.At(TalentRules.CourseFee(p.B / 1000)) * share / 10000);
            string days = TalentCatalogue.CourseDays.ToString();
            box.Line(TechText.Fill("reallife_roles_course_line", "skill", TechText.Skill(r.SkillA), "score", TechText.Score(p.A), "days", days,
                "gain", TalentRules.CourseGain(p.A / 1000).ToString(), "fee", TechText.Money(feeA)));
            box.Line(TechText.Fill("reallife_roles_course_line", "skill", TechText.Skill(r.SkillB), "score", TechText.Score(p.B), "days", days,
                "gain", TalentRules.CourseGain(p.B / 1000).ToString(), "fee", TechText.Money(feeB)));
        }

        // Where they would rather work, what it does, and for one the game employs why From home is not on the list.
        private void WriteArrangement(InfoBox box, Person person)
        {
            Profile p = person.File;
            box.Line(TechText.T(TalentRules.Content(p, _director.TalentSeed) ? "reallife_roles_contract_content" : "reallife_roles_contract_wants", "work",
                TechText.Work((int)TalentRules.Wants(p, _director.TalentSeed))));
            box.Note(TechText.Fill("reallife_roles_work_effect", "met", "+" + TechText.Mille(TalentCatalogue.WantedMorale), "unmet", "-" + TechText.Mille(TalentCatalogue.UnwantedMorale)));
            if (person.Game != null && p.Def.Remote)
            {
                box.Note(TechText.T("reallife_roles_work_why_no_home"));
            }
        }

        // The clause they have, or what one would do before it is added.
        private void WriteClause(InfoBox box, Person person)
        {
            if (person.File.NonCompete)
            {
                box.Line(TechText.T("reallife_roles_contract_clause_on"));
                return;
            }
            box.Line(TechText.Fill("reallife_roles_clause_effect", "percent", TechText.Bp(TalentCatalogue.NonCompeteBp),
                "poach", TechText.Mille(1000 - TalentCatalogue.NonCompetePoach), "days", WageRules.PeriodDays.ToString()));
        }

        // Every need of the player's this person has, in the state column's order, with the words the column uses.
        private void WriteAttention(InfoBox box, Person person, int day, int year)
        {
            PayOf(person, out int paid, out int going);
            TeamFlag flags = FlagsOf(person, day, year, paid, going);
            if (!TeamStateRules.Attention(flags))
            {
                return;
            }
            box.Section("reallife_roles_attention_title");
            for (int i = 0; i < 64; i++)
            {
                var flag = (TeamFlag)(1UL << i);
                if ((flags & flag) != 0 && TeamStateRules.Attention(flag))
                {
                    box.Check(StateWords(person, flag, day, paid, going), false);
                }
            }
        }
    }
}
