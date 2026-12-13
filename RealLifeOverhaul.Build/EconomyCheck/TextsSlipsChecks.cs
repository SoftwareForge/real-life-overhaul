using System;
using System.Collections.Generic;
using RealLifeOverhaul.Texts;

// What the log of an evening with Your own AI showed (day 209 and 210): good posts refused for a street's number, a new day's posts past the queue's
// end, and Mom's example call taken for the player's own.
internal static partial class Program
{
    private static void TextsSlipsChecks()
    {
        SlipsStreets();
        SlipsQueue();
        SlipsExample();
    }

    private static void SlipsStreets()
    {
        TextIntent post = TextIntents.FindService("citizen.post.accident", null, TextIntents.DataV6);
        TextVerdict Of(string words) => TextCheck.JudgeSix(words, post, new TextSheet(), "who: Sam\nlang: en", null, "en", false, null, true);
        var refused = new List<string>();
        foreach (string words in new[]
        {
            "just saw the mess on 5th and 42nd. glad i took an uber last night.", "some idiot ran a red on 5th. glad nobody is hurt.", "stuck listening to them talk about the accident on 7th. They have opinions.",
            "have you tried that new food truck on 5th and 34th?", "Nothing moves near West 23rd again.", "The corner of 1st and 2nd is closed.", "7th Avenue is a car park today.", "Sirens all down 111th Street.",
            "It was between 11th and 12th, as always."
        })
        {
            if (Of(words) != TextVerdict.Ok)
            {
                refused.Add(words + " (" + Of(words) + ")");
            }
        }
        Check(refused.Count == 0, "texts slips: a numbered street is no figure, so the words stand (refused: " + string.Join(" | ", refused) + ")");
        var passed = new List<string>();
        foreach (string words in new[]
        {
            "i was up til 3am again.", "Staring at spreadsheets since 7pm.", "Everything is 2 for 1 today.", "It is on the 5th, be there.", "It is on 5th June.", "See you on 5th of May.",
            "That is my 4th coffee.", "They live on 5th floor.", "He came in on 5th place.", "On 5th and 42nd it cost 40 to park.", "A fine of $5th and more.", "on 52th they say so.", "On 5 and 42 nothing moves.",
            "The 2nd crash this week.", "It was on 5th and 6th of May."
        })
        {
            if (Of(words) != TextVerdict.Number)
            {
                passed.Add(words + " (" + Of(words) + ")");
            }
        }
        Check(passed.Count == 0, "texts slips: a time, a price, a date, a place in a row and a bare figure are refused as before (passed: " + string.Join(" | ", passed) + ")");
    }

    private static void SlipsQueue()
    {
        const int posts = 62, replyTenths = 4;   // a new day's posts in the log, and the tenths of a second each took
        int Missed(TextQueue q)
        {
            for (int i = 0; i < posts; i++)
            {
                q.Add(new TextJob { Key = "fp:" + i, Priority = TextPriority.Background, Deadline = 120 + i * 10, Prompt = "x" }, 0);
            }
            q.Expected(replyTenths / 10.0);
            q.SetBudget(TextQueue.PerMinuteMost, TextQueue.PerMinuteMost);
            int written = 0;
            for (int tenths = 0; tenths < 1200; tenths += replyTenths)
            {
                written += q.Take(tenths / 10.0, true) != null ? 1 : 0;
            }
            return posts - written;
        }
        int before = Missed(new TextQueue()), now = Missed(new TextQueue(TextQueue.ServiceMost));
        Check(before == posts - TextQueue.Most && now == 0 && ModSource(@"Texts\TextsDirector.cs").Contains("ServiceQueue = new TextQueue(TextQueue.ServiceMost);"),
            "texts slips: Your own AI's queue keeps a whole new day's posts and writes each in its time (" + before + " lost in the pack's queue, " + now + " in the service's)");
        var small = new TextQueue(0);
        Check(small.Add(new TextJob { Key = "a", Deadline = 60 }, 0) && small.Count == 1, "texts slips: a queue holds one request at least");
    }

    private static void SlipsExample()
    {
        bool ill = false;
        foreach (TextServicePrompt.Kind kind in (TextServicePrompt.Kind[])Enum.GetValues(typeof(TextServicePrompt.Kind)))
        {
            foreach (string turn in TextServicePrompt.Examples(kind))
            {
                foreach (string word in new[] { " cold", "flu", "fever", " ill", " sick", "doctor", "blanket", "hospital" })
                {
                    ill |= turn.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
        }
        Check(!ill, "texts slips: no example speaks of an illness, which a small model took for the player's");
    }
}
