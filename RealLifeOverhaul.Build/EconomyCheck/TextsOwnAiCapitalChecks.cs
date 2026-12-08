using RealLifeOverhaul.Texts;

// Your own AI's lowercase habit: a poster who writes in capitals gets each sentence start made a capital before the check,
// instead of the line refused (Capital). The owner's LM Studio answers of 8 December 2026 as fixtures.
internal static partial class Program
{
    private static string Capitalled(string words, bool capitals, string lang = "en")
    {
        bool cut = false;
        return TextServiceNormal.Normal(words, 200, lang, ref cut, capitals);
    }

    private static void OwnAiCapitals()
    {
        const string logged = "another packed train home. when will they add more cars to the subway already.";
        string mended = Capitalled(logged, true);
        Check(mended == "Another packed train home. When will they add more cars to the subway already."
              && TextCheck.Capitals(mended)
              && Capitalled("\"still stuck\" in traffic? yes. 'so' it goes", true) == "\"Still stuck\" in traffic? Yes. 'So' it goes"
              && Capitalled("¿qué tal? bien.", true, "es") == "¿Qué tal? Bien."
              && Capitalled("can't sleep... thunder again", true) == "Can't sleep... Thunder again",
            "your own AI, capitals: a poster who writes in capitals gets each sentence start made one (after quotes and opening marks), the rest untouched");
        const string clean = "Fine by me. See you there.";
        Check(Capitalled(logged, false) == logged && ReferenceEquals(Capitalled(clean, true), clean)
              && Capitalled("太好了。", true, "zh-cn") == "太好了。" && Capitalled("ok then", true) == "Ok then",
            "your own AI, capitals: a lowercase poster keeps their small letters, a line already right is the same string, a language without capitals untouched");
    }
}
