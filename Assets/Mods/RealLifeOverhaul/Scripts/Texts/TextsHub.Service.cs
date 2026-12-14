using System;

namespace RealLifeOverhaul.Texts
{
    /// <summary>The hub's request to the AI service: its card, why it cannot go, and the reasons a request is not asked.</summary>
    public sealed partial class TextsHub
    {
        private int _openings;   // citizens' posts sent to the service: each begins another way (TextOpenings)

        // The request to the AI service with the newest card, in the game's language; false, with why, when it cannot go. A
        // spoken line waits for the service, the end of the wait kept for the pack.
        private bool ToService(TextRequest r, double now)
        {
            string card = ServiceCardOf(r);
            TextIntent intent = TextIntents.FindService(card, r.Branch, Newest);
            var sheet = new TextSheet();
            bool built = BuildService(intent, r, sheet);
            if (!built)
            {
                r.Why = "a value the card " + card + " needs is missing";
                return false;
            }
            for (int i = (r.ServiceHistory?.Count ?? 0) - 1; i >= 0; i--)
            {
                sheet.History.Insert(0, new TextSaid(TextIntents.Plain(r.ServiceHistory[i].Who), TextIntents.Plain(r.ServiceHistory[i].Said)));   // the service's card only
            }
            TextServiceExtras.Add(r, sheet);   // the service's persona and facts, capped
            double reserve = Spoken(r) ? PackReserve(r) : 0.0;
            double waits = Spoken(r) ? SpokenWait(r.Seconds, _serviceQueue.Expect, reserve) : r.Seconds;
            var job = new TextJob { Key = r.Key ?? card, Priority = r.Priority, Deadline = now + waits - reserve, Guess = r.Guess };
            var w = new Waiting { Request = r, Intent = intent, Sheet = sheet, Job = job, ViaService = true, Until = now + waits };
            if (intent.Data >= TextIntents.DataV6)
            {
                Six(r, intent, sheet, w, Language);
            }
            if (TextOpenings.Has(intent))
            {
                TextOpenings.Put(sheet, _openings++);
            }
            job.Card = w.Card = TextCard.Card(sheet);
            job.System = TextServicePrompt.For(intent, Language);   // the service's own turn: the card explained
            job.Examples = TextServicePrompt.ExamplesFor(intent);   // ...and the examples, as turns of their own before the card
            GiveWay(r.Key);
            if (!_serviceQueue.Add(job, now))
            {
                r.Why = "the service's queue: " + job.Why + " (a reply is expected to take " + _serviceQueue.Expect.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s"
                        + (Spoken(r) ? ", more than a spoken line waits, " + SpokenMost.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s at most" : string.Empty) + ")";
                return false;
            }
            r.Waits = waits;
            _waiting.Add(w);
            Service.Nudge();
            return true;
        }

        /// <summary>The card Your own AI is asked for a request: its service intent, else its intent (the pack's card).</summary>
        public static string ServiceCardOf(TextRequest r) => r.ServiceIntent ?? r.Intent;

        // What a service-only request not taken is counted as: the first reason ServiceWhy gave, else why the card or the queue refused it.
        private TextShownWhy ServiceUnasked(TextRequest r)
        {
            if (Service == null || _serviceQueue == null)
            {
                return TextShownWhy.NoPack;
            }
            if (r.Shared || (Allowed != null && !Allowed(r.Use, false)))
            {
                return TextShownWhy.Off;
            }
            if (!ServiceWrites)
            {
                return TextShownWhy.Language;
            }
            if (!ServiceUp)
            {
                return Service.State == TextServerState.Loading ? TextShownWhy.Loading : TextShownWhy.Failed;
            }
            string why = r.Why ?? string.Empty;
            return why.Contains("a value the card") || why.Contains("no card ") ? TextShownWhy.NoCard : why.Contains("the queue was full") ? TextShownWhy.Busy : TextShownWhy.Slow;
        }

        // The service's card built with the speaker's true age where there is one, the pack's age back on the speaker whatever happens.
        internal static bool BuildService(TextIntent intent, TextRequest r, TextSheet sheet)
        {
            int packAge = r.Who.Age;
            if (r.Who.ServiceAge > 0)
            {
                r.Who.Age = r.Who.ServiceAge;
            }
            try
            {
                return TextIntents.Build(intent, r.Who, r.Slots, r.History, sheet);
            }
            finally
            {
                r.Who.Age = packAge;
            }
        }

        /// <summary>Why a request would not go to the AI service now; null when it would.</summary>
        public string ServiceWhy(TextUse use, bool shared, string intent, string branch)
        {
            if (Service == null || _serviceQueue == null)
            {
                return "no AI service is chosen";
            }
            if (shared)
            {
                return "shared text never goes to your own AI service";
            }
            if (Allowed != null && !Allowed(use, false))
            {
                return "RLO Texts is off for this kind of message";
            }
            if (!ServiceWrites)
            {
                return "your own AI is not asked in " + Language + ": the mod cannot check a reply in it, so its written lines are kept";
            }
            if (!ServiceUp)
            {
                return "your own AI service is " + (Service.State == TextServerState.Failed ? "stopped" : Service.Resting ? "resting after a fault" : "not ready yet");
            }
            TextIntent card = TextIntents.FindService(intent, branch, Newest);
            if (card == null)
            {
                return "no card " + intent;
            }
            return card.Data < TextIntents.DataV6 && Language != TextLanguages.English ? "the card " + intent + " is English only, and the game is in " + Language : null;
        }

        /// <summary>Why a request would not be asked now, before anything is built; null when it would, though the queue may be full.</summary>
        public string WhyNot(TextUse use, bool shared, string intent, string branch, TextPriority priority, bool guess, double seconds)
        {
            return WhyNot(use, shared, intent, branch, priority, guess, seconds, out _);
        }

        /// <summary>The same, with what the written line shown for it is counted as.</summary>
        public string WhyNot(TextUse use, bool shared, string intent, string branch, TextPriority priority, bool guess, double seconds, out TextShownWhy why)
        {
            string service = ServiceWhy(use, shared, intent, branch);
            if (service == null && seconds >= _serviceQueue.Expect)
            {
                why = TextShownWhy.Model;
                return null;
            }
            string pack = PackWhy(use, shared, intent, branch, priority, guess, seconds, out why);
            return pack != null && Service != null ? pack + "; " + (service ?? "your own AI service is expected to take longer than that") : pack;
        }

        // The pack's own reasons, with what the written line shown for it is counted as.
        private string PackWhy(TextUse use, bool shared, string intent, string branch, TextPriority priority, bool guess, double seconds, out TextShownWhy why)
        {
            bool off = Allowed != null && !Allowed(use, shared);
            if (!PackUp || off || !WritesLanguage)
            {
                why = !PackUp ? (Runner == null && Pack == NoPack ? TextShownWhy.NoPack : TextShownWhy.Failed) : off ? TextShownWhy.Off : TextShownWhy.Language;
                return why == TextShownWhy.Language ? "not asked: the pack does not write the game's language (" + Language + ")"
                    : "not asked: RLO Texts is off, has no pack or is not running";
            }
            if (!TextSpeed.Allows(AheadOnly, priority, guess, seconds))
            {
                why = TextShownWhy.Slow;
                return "not asked: this machine's model writes only what is asked well ahead";
            }
            if (Runner.State == TextServerState.Loading && seconds < TextSpeed.AheadSeconds)
            {
                why = TextShownWhy.Loading;
                return "not asked: the model is still loading";   // what is due soon takes its written line now rather than wait for nothing
            }
            if (TextIntents.Find(intent, branch, _packData) == null)
            {
                why = TextShownWhy.NoCard;
                return "not asked: the pack (data v" + _packData + ") has no card " + intent + (branch != null ? " " + branch : string.Empty);
            }
            why = TextShownWhy.Model;
            return null;
        }
    }
}
