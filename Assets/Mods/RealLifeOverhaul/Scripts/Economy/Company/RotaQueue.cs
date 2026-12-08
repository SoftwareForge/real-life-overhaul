using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The order of the rota planner's jobs. The head runs; every job but a survey goes before the queued surveys, and the
    /// player's click on a business also goes before a survey under way, which then waits at the front of the surveys.
    /// Game-free.
    /// </summary>
    public static class RotaQueue
    {
        public const int Show = 0, Fill = 1, FillHours = 2, Tell = 3, Manager = 4, Survey = 5;

        /// <summary>
        /// Puts a job into the queue. <paramref name="stepping"/>: called from inside the head's step, which is never moved.
        /// True when the head changed, so the job that runs now starts from its beginning.
        /// </summary>
        public static bool Add<T>(List<T> jobs, T job, Func<T, int> kindOf, bool stepping)
        {
            int kind = kindOf(job);
            if (kind == Survey)
            {
                jobs.Add(job);
                return false;
            }
            if (kind == Show && !stepping && jobs.Count > 0 && kindOf(jobs[0]) == Survey)
            {
                T head = jobs[0];
                jobs.RemoveAt(0);
                jobs.Insert(FirstSurvey(jobs, 0, kindOf), head);   // the interrupted survey is the next survey
                jobs.Insert(0, job);
                return true;
            }
            jobs.Insert(FirstSurvey(jobs, Math.Min(1, jobs.Count), kindOf), job);
            return false;
        }

        // The first survey from an index on, or the end.
        private static int FirstSurvey<T>(List<T> jobs, int from, Func<T, int> kindOf)
        {
            for (int i = from; i < jobs.Count; i++)
            {
                if (kindOf(jobs[i]) == Survey)
                {
                    return i;
                }
            }
            return jobs.Count;
        }
    }
}
