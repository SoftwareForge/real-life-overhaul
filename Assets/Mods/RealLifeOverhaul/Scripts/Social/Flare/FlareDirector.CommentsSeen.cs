namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// Flare's director, the post a comment answers as the player sees it: a post's comments wait while its own words may
    /// still come, a kept comment written to another text of its post is let go and asked again, and a comment's card has
    /// its own time. Cost: on the comments' walk a look a post, and its visible text once a kept comment of it is looked at
    /// (once a session, and again after its words came); nothing per frame.
    /// </summary>
    public sealed partial class FlareDirector
    {
        // True while a post's own words may still come (FlareCommentRules.PostPending); its kept words are looked up only then.
        private bool PostPending(FlarePost p, long now)
        {
            if (p.Text != null)
            {
                return false;
            }
            bool asking = _textAsked.Waiting(p.Id), held = _wordsHold.Holds(PostKey(p));   // (Waiting stays true once its words came)
            return (asking || held) && FlareCommentRules.PostPending(false, ModelWords(p) != null, asking, held, p.At, now);
        }

        // The post's text as the feed shows it: what was typed, else the model's words, else the built line.
        private string PostShown(FlarePost p)
        {
            return p.Text ?? WordsFor(p, PosterNames(p, out _));
        }

        // Kept words of a comment written to another text than its post shows now: let go when not shown yet, so the comment
        // is asked again; a due one keeps its words, marked with the text shown. Words with no mark (a save from before) stay.
        private bool CommentStale(FlarePost p, FlareComment c, string key, long now, ref string shown)
        {
            string about = FlareBridges.TextAbout?.Invoke(key);
            if (about == null || FlareBridges.TextForget == null)
            {
                return false;
            }
            shown = shown ?? PostShown(p);
            switch (FlareCommentRules.StaleStep(about, shown, c.At, now))
            {
                case FlareStale.Drop:
                    FlareBridges.TextForget(key);
                    return true;
                case FlareStale.Mark:
                    FlareBridges.TextTag?.Invoke(key, FlareCommentRules.About(shown));
                    return false;
                default:
                    return false;
            }
        }

        // The poster's name as a comment's card says it, and their handle.
        private string PosterNames(FlarePost p, out string handle)
        {
            string first;
            switch (p.Author)
            {
                case FlareAuthor.Citizen:
                    bool known = p.Who >= 0 && p.Who < _citizens.Count;
                    first = known ? _citizens[p.Who].First : null;
                    handle = known ? _citizens[p.Who].Handle : null;
                    return first;
                case FlareAuthor.Friend:
                    first = PersonName(p.Who);
                    handle = first != null ? FlareText.HandleOf(first) : null;
                    return first;
                case FlareAuthor.Influencer:
                    FlareInfluencer inf = _file.Influencer(p.Who);
                    handle = inf?.Handle;
                    return inf != null ? InfluencerName(inf) : null;
                case FlareAuthor.Network:
                    handle = FlareText.HandleOf(p.AuthorId);
                    return p.AuthorName;
                case FlareAuthor.Official:
                    handle = FlareText.OfficialHandle(p.Who);
                    return FlareText.OfficialName(p.Who);
                default:
                    handle = p.Name != null ? FlareText.HandleOf(p.Name) : null;
                    return p.Name;
            }
        }

        // A game minute as a card's when line: a comment's own time.
        private static string WhenAt(long at) => FlareBridges.TextWhenAt != null ? FlareBridges.TextWhenAt(at) : When();
    }
}
