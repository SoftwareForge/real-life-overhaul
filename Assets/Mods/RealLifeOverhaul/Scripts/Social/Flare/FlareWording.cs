using System;
using System.Collections.Generic;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>Where a Flare text's words came from, as the diagnostics tag names it.</summary>
    public enum FlareWording : byte
    {
        None = 0,      // not known (words kept by a save from before, or sent by the host), or nothing for a model to word: no tag
        Written = 1,   // the written line was shown: a model was asked this session, or the use was off
        Pack = 2,      // the RLO Texts pack on this PC
        Ai = 3         // the player's own AI service
    }

    /// <summary>
    /// The source tag Flare adds to the time of a text a model could have worded, while "Developer diagnostics" is on: "AI",
    /// "Pack" or "Written". Kept words carry their source in the save (TextKept.From); a written line is known only for this
    /// session (FlareWrittenShown). Game-free; the views put the tag in the time they already draw, so nothing moves.
    /// </summary>
    public static class FlareWordingRules
    {
        public const string KeyAi = "reallife_flare_source_ai", KeyPack = "reallife_flare_source_pack", KeyWritten = "reallife_flare_source_written";
        public const string Between = " · ";

        /// <summary>The source of a text: its kept words' (none when not known), else the written line if a model was asked.</summary>
        public static FlareWording Of(bool kept, TextSource? from, bool written)
        {
            if (kept)
            {
                return from == TextSource.Service ? FlareWording.Ai : from == TextSource.Pack ? FlareWording.Pack : FlareWording.None;
            }
            return written ? FlareWording.Written : FlareWording.None;
        }

        /// <summary>The tag's locale key; null for none.</summary>
        public static string Key(FlareWording w)
        {
            switch (w)
            {
                case FlareWording.Ai: return KeyAi;
                case FlareWording.Pack: return KeyPack;
                case FlareWording.Written: return KeyWritten;
                default: return null;
            }
        }

        /// <summary>A time with its tag after it; the time itself, unchanged, without one.</summary>
        public static string Tagged(string time, string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return time;
            }
            return string.IsNullOrEmpty(time) ? tag : time + Between + tag;
        }
    }

    /// <summary>
    /// The Flare texts shown with their written line after a model was asked, by the key their words would be kept under.
    /// This session only (cleared with a load) and bounded: past <see cref="Most"/> it starts again, losing only tags.
    /// </summary>
    public sealed class FlareWrittenShown
    {
        public const int Most = 4096;

        private readonly HashSet<string> _keys = new HashSet<string>(StringComparer.Ordinal);

        public int Count => _keys.Count;

        public void Mark(string key)
        {
            if (key == null)
            {
                return;
            }
            if (_keys.Count >= Most && !_keys.Contains(key))
            {
                _keys.Clear();
            }
            _keys.Add(key);
        }

        public bool Has(string key) => key != null && _keys.Contains(key);

        public void Clear() => _keys.Clear();
    }
}
