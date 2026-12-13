using System;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Texts
{
    /// <summary>The hub's account of your own AI: its words mended before the check, its misses counted, and a line a request for the log.</summary>
    public sealed partial class TextsHub
    {
        /// <summary>True while a line a request is wanted in the log ("Developer diagnostics"); null: never.</summary>
        public Func<bool> Detailed;

        /// <summary>Where that line goes; set by TextsDirector.</summary>
        public Action<string> LineLog;

        // The service's words mended for the check, and whether they changed.
        private static string Mend(Waiting w, string words, ref bool cut)
        {
            int most = w.Lang != null ? TextLanguages.MostUnits(w.Intent.MaxLen, w.Lang) : w.Intent.MaxLen;
            bool wasCut = cut;
            bool call = w.Intent.Shape == "call";
            string label = call ? TextCallAnswer.LabelOf(w.Intent.Face, w.Request.Who) : null;
            string own = call ? TextCallAnswer.Own(words, label, w.Request.Who.Name) : words;
            string mended = TextServiceNormal.Normal(own, most, w.Lang, ref cut, !w.Lowercase);
            mended = call ? TextCallFresh.Of(mended, w.Sheet.History, label) : mended;
            w.Mended = !string.Equals(mended, words, StringComparison.Ordinal) || wasCut != cut;
            return mended;
        }

        // A request your own AI did not answer in time, or failed, for the hour's line.
        private void OwnMissed(Waiting w, bool slow)
        {
            if (w.ViaService)
            {
                Tally.ServiceMissed(slow);
            }
        }

        // One request's end for the log, with "Developer diagnostics" only: the line, where its words came from, and why.
        private void Served(Waiting w, string words)
        {
            if (LineLog == null || Detailed == null || !Detailed())
            {
                return;
            }
            LineLog(ServedLine(w.Request, words, w.Mended && words != null && w.ViaService));
        }

        /// <summary>The log line of a request's end: "RLO Texts line: citizen.comment.words (fc:12:3) from the pack in 1.20 s: "...", your own AI first: ...".</summary>
        public string ServedLine(TextRequest r, string words, bool mended)
        {
            var b = new StringBuilder(256);
            b.Append("RLO Texts line: ").Append((r.Source == TextSource.Service ? ServiceCardOf(r) : r.Intent) ?? "?");
            if (r.Key != null)
            {
                b.Append(" (").Append(r.Key).Append(')');
            }
            b.Append(" from ").Append(From(r.Source));
            if (r.Took > 0)
            {
                b.Append(" in ").Append(r.Took.ToString("0.00", CultureInfo.InvariantCulture)).Append(" s");
            }
            if (words != null)
            {
                b.Append(": \"").Append(words).Append('"').Append(mended ? " (mended before the check)" : string.Empty);
            }
            else
            {
                b.Append(" (").Append(TextShown.Name(r.Shown)).Append(')');
                if (r.Why != null)
                {
                    b.Append(": ").Append(r.Why);
                }
            }
            if (r.ServiceMiss != null && r.Source != TextSource.Service)
            {
                b.Append("; your own AI first: ").Append(r.ServiceMiss);
            }
            return b.ToString();
        }
    }
}
