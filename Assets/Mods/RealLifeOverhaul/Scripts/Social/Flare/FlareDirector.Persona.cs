using System;
using RealLifeOverhaul.Population;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// Flare's director, the persona of a speaker only your own AI's card carries: a city person's real resident (when Living population and Flare run
    /// in the city), a friend's own job and tastes, an influencer's niche. Called after the speaker is filled (Fill clears it). Never kept, never part of
    /// what a comment is asked against. COST: array reads and a walk over one household, a request.
    /// </summary>
    public sealed partial class FlareDirector
    {
        // Only your own AI's card carries a persona: worked out when the service may word a request of this use, never for the pack alone.
        private static bool OwnAi(TextUse use)
        {
            Func<TextUse, bool> wants = FlareBridges.TextWantsService;
            return wants != null && wants(use);
        }

        // A city person: the real resident behind voice 'number', else the kind. The age the card names is the face's, whatever the resident's.
        private void CitizenPersona(int number, FlareCitizen c, TextWho who)
        {
            var facts = new FlarePersonaFacts { Kind = c.Persona, Age = who.Age };
            PopulationState s = CityOn ? Residents : null;
            if (s != null && number >= 0 && _city != null && number < _city.Voices.Length)
            {
                int slot = FlareCityRules.Slot(_cityPass.PersonSlot, s, _city.Voices[number]);
                if (slot >= 0)
                {
                    FlareTextsPersona.Read(s, _city, slot, Save != null ? Save.Day : s.Day, ref facts);
                    facts.Employer = BusinessWords(facts.EmployerKey);
                    facts.Regular = BusinessWords(facts.RegularKey);
                }
            }
            FlareTextsPersona.Words(facts, FlareLiveRules.CitySeed(_file) + number, who.Persona);
        }

        // A friend from their own job, tastes and age: the age the card names is theirs, not the guess the pack's card keeps.
        private void FriendPersona(FlarePerson person, TextWho who)
        {
            FlareTextsPersona.FriendWords(person.Job, person.Taste, who.Persona);
            who.ServiceAge = person.Age;
        }

        // An influencer by what they post about.
        private static void InfluencerPersona(FlareInfluencer inf, TextWho who)
        {
            FlareTextsPersona.InfluencerWords(inf.Niche, who.Persona);
        }

        // A business as the game names it by the population's key; null for one the game does not know.
        private static string BusinessWords(string key)
        {
            if (key == null)
            {
                return null;
            }
            string name = FlareCityGame.NameOf(key);
            return string.Equals(name, key, System.StringComparison.Ordinal) ? null : name;
        }
    }
}
