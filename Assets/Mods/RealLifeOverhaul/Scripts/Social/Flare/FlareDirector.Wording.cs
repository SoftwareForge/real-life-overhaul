using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// Flare's director, the source tag (FlareWordingRules): with "Developer diagnostics" on, a post, comment, reply or
    /// message a model could have worded shows "AI", "Pack" or "Written" after its time; none when not known. Cost: off, one
    /// flag read a row; on, a dictionary look or two a row as a list is filled, never per frame.
    /// </summary>
    public sealed partial class FlareDirector
    {
        private readonly FlareWrittenShown _writtenShown = new FlareWrittenShown();

        /// <summary>The tag of the words under a texts key, in the player's language; null when diagnostics are off or the source is not known.</summary>
        public string WordedTag(string key)
        {
            if (!Meta.Dev.Verbose || key == null)
            {
                return null;
            }
            bool kept = FlareBridges.TextKept != null && FlareBridges.TextKept(key) != null;
            TextSource? from = kept && FlareBridges.TextFrom != null ? FlareBridges.TextFrom(key) : null;
            string tag = FlareWordingRules.Key(FlareWordingRules.Of(kept, from, _writtenShown.Has(key)));
            return tag != null ? FlareText.T(tag) : null;
        }

        /// <summary>A post's tag: a shown comment's, reply's or answer's own, else by its post key; none for typed words.</summary>
        public string PostTag(FlarePost p)
        {
            if (!Meta.Dev.Verbose || p == null)
            {
                return null;
            }
            if (p.Worded != null || p.Text != null || p.Author == FlareAuthor.Player)
            {
                return p.Worded;
            }
            return WordedTag(p.Shared && p.NetId > 0 ? TextsShare.PostKey(p.NetId) : PostKey(p));
        }

        /// <summary>An answer to the player's message: its tag; none for the player's own or a typed one.</summary>
        public string DmTag(FlareDm m)
        {
            return Meta.Dev.Verbose && m != null && !m.Mine && m.Text == null ? WordedTag(FlareTextsMap.DmKey(m)) : null;
        }

        /// <summary>A comment under another's post: its tag (shown comments always have words).</summary>
        public string CommentTag(FlarePost p, FlareComment c) => Meta.Dev.Verbose && p != null ? WordedTag(FlareCommentRules.Key(p, c)) : null;

        /// <summary>A friend's reply under the player's post: its tag.</summary>
        public string FriendTag(int post, int person) => Meta.Dev.Verbose ? WordedTag(FriendKey(post, person)) : null;

        // An item whose words were asked shows its written line: no words came, or the ask was not taken.
        private void WrittenShown(string key, bool words)
        {
            if (!words)
            {
                _writtenShown.Mark(key);
            }
        }
    }
}
