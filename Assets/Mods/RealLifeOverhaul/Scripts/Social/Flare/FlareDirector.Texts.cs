using System;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>What Flare asks of RLO Texts (Scripts/Texts), wired by Wiring/TextsLinks. Without it Flare keeps its written lines.</summary>
    public static partial class FlareBridges
    {
        /// <summary>Asks for words (true: they come through the request's Done; false: the written line).</summary>
        public static Func<TextRequest, bool> TextAsk;

        /// <summary>Words kept for a key, or null.</summary>
        public static Func<string, string> TextKept;

        /// <summary>Where the words kept for a key came from (TextKept.From); null with none, or when not known.</summary>
        public static Func<string, TextSource?> TextFrom;

        /// <summary>Whether a use may ask now (shared: the session's shared feed, which only the host or a player alone writes).</summary>
        public static Func<TextUse, bool, bool> TextWants;

        /// <summary>The day and time as a card writes them ("Monday 14:05").</summary>
        public static Func<string> TextWhen;

        /// <summary>A game minute (FlareDirector.Now's count) as a card writes it: a comment's own time.</summary>
        public static Func<long, string> TextWhenAt;

        /// <summary>The mark of the text kept words answer (TextKept.About), or null.</summary>
        public static Func<string, string> TextAbout;

        /// <summary>Marks the words kept under a key with the text they answer.</summary>
        public static Action<string, string> TextTag;

        /// <summary>Lets go of the words kept under a key: they answer a text the post no longer shows.</summary>
        public static Action<string> TextForget;

        /// <summary>Real seconds until something so many game minutes away.</summary>
        public static Func<double, double> TextSeconds;

        /// <summary>The data version of the running pack (TextsHub.Data): which intents may be asked. Default: v2's.</summary>
        public static Func<int> TextData;

        /// <summary>A friend or the partner of the social life as a card's speaker by their number (false: not known).</summary>
        public static TextFriendOf TextFriend;

        /// <summary>The player's listed company's name, or null (a rival's stake or bid names it).</summary>
        public static Func<string> TextListed;

        /// <summary>
        /// Data v6: a review of the player's own business (its place, the stars the game decided) gets the business's real
        /// figures on its card (the slots); false for any other business, or one with no figures yet (the plain card).
        /// </summary>
        public static Func<string, int, TextSlots, bool> TextReview;

        /// <summary>Moves kept words to a new key (a held message's key follows its minute); false with none under the old.</summary>
        public static Func<string, string, bool> TextMove;

        /// <summary>Counts a written line a held item shows after all, by its intent and why (TextsHub.CountWritten).</summary>
        public static Action<string, TextShownWhy> TextWritten;

        /// <summary>Why a use cannot go to a model now; Model when it can (TextsHub.WhyNotWanted).</summary>
        public static Func<TextUse, TextShownWhy> TextWhyNot;

        /// <summary>Whether Your own AI alone could word a use now (TextsHub.WantsService): the city posts only it words are asked only then.</summary>
        public static Func<TextUse, bool> TextWantsService;
    }

    /// <summary>Fills a card's speaker from a person of the social life by their number; false if there is none.</summary>
    public delegate bool TextFriendOf(int index, TextWho who, out bool partner);

    /// <summary>
    /// Flare's director, posts worded by RLO Texts: a post going up later has its words asked at once, its going up the
    /// deadline, and words that come later are not used, so a post never changes before the player. Cost: on the events
    /// that make posts, a walk over the posts not yet up and the messages; nothing per frame.
    /// </summary>
    public sealed partial class FlareDirector
    {
        private readonly FlareTextsAsked<int> _textAsked = new FlareTextsAsked<int>();         // the posts, by number
        private readonly FlareTextsAsked<string> _textDms = new FlareTextsAsked<string>();     // the answers to the player's messages, by key

        // The data version of the pack in use: a v3 intent is asked only of a v3 pack.
        private static int TextData => FlareBridges.TextData != null ? FlareBridges.TextData() : TextIntents.DataV2;

        /// <summary>The model's words for a post, or null for its written line.</summary>
        public string ModelWords(FlarePost p)
        {
            if (p == null || p.Text != null || FlareBridges.TextKept == null)
            {
                return null;
            }
            return FlareBridges.TextKept(p.Shared && p.NetId > 0 ? TextsShare.PostKey(p.NetId) : "fp:" + p.Id);
        }

        /// <summary>A friend's reply under the player's post: the model's words, or null for its written line.</summary>
        public string FriendWords(int post, int person)
        {
            return FlareBridges.TextKept != null ? FlareBridges.TextKept("fr:" + post + ":" + person) : null;
        }

        /// <summary>
        /// A friend's written reply under a post of the player's, never the words they wrote under the player's post before:
        /// the posts they replied to are walked in order and each picks its line after the last (FlareRules.ReplyLine). Asked
        /// as a thread is drawn, never per frame; reads the reactors in place.
        /// </summary>
        public string FriendLine(FlarePost p, int index, FlarePerson person)
        {
            string last = null;
            for (int k = 0; _file != null && k < _file.Posts.Count; k++)
            {
                FlarePost q = _file.Posts[k];
                if (q.Author == FlareAuthor.Player && q.Id < p.Id && FlareLiveRules.Replied(q.Reactors, index))
                {
                    last = FlareText.ReplyKey(FlareRules.ReplyOf(person, q), q, index, last);
                }
            }
            return FlareText.T(FlareText.ReplyKey(FlareRules.ReplyOf(person, p), p, index, last));
        }

        /// <summary>The answer to a message of the player's: the model's words, or null for its written line.</summary>
        public string DmWords(FlareDm m)
        {
            return m != null && m.Text == null && FlareBridges.TextKept != null ? FlareBridges.TextKept(FlareTextsMap.DmKey(m)) : null;
        }

        // Every post that goes up later and has an intent, and every answer to a message of the player's still to come.
        private void TextsAhead()
        {
            if (FlareBridges.TextAsk == null || _file == null || Save == null)
            {
                return;
            }
            long now = Now;
            bool hostShares = Settings.FlareSharePosts;
            int data = TextData;
            for (int i = 0; i < _file.Posts.Count; i++)
            {
                FlarePost p = _file.Posts[i];
                if (data >= TextIntents.DataV3 && p.Author == FlareAuthor.Player && p.Source == FlareSource.Reply)
                {
                    TextsAnswer(p, now);   // the author's answer to a reply of the player's (FlareDirector.Answers)
                }
                if (p.At <= now || p.Text != null || p.Shared || !_textAsked.May(p.Id) || _wordsHold.Holds(PostKey(p)))
                {
                    continue;   // a held post is the hold's to ask (FlareDirector.Hold)
                }
                bool shared = GoingPublic.InSession && FlareNetShare.IsShared(_file, p, hostShares);
                AskPost(p, PostRequest(p, shared), shared, Seconds(p.At - now));
            }
            for (int i = 0; i < _file.Net.Dms.Count; i++)
            {
                FlareDm m = _file.Net.Dms[i];
                if (FlareTextsMap.DmWants(m, now, data))
                {
                    TextsDm(m, FlareTextsMap.DmAsked(_file.Net.Dms, m));
                }
            }
            CommentsAhead(null);   // a few more of the comments under others' posts
        }

        // The friends' replies of a post of the player's, as its reactors say: asked when it is posted.
        private void TextsFriends(FlarePost p)
        {
            string kind = FlareTextsMap.PostKind(p.Source);
            if (FlareBridges.TextAsk == null || kind == null || string.IsNullOrEmpty(p.Reactors))
            {
                return;
            }
            FlareLiveRules.ReadReactors(p.Reactors, _reactions);
            long now = Now;
            for (int i = 0; i < _reactions.Count; i++)
            {
                FlareReaction re = _reactions[i];
                if (re.Kind != 'R' || re.Who.Length < 2 || re.Who[0] != 'f' || !int.TryParse(re.Who.Substring(1), out int index) || !Person(index, out FlarePerson person))
                {
                    continue;
                }
                TextRequest r = FriendReplyRequest(p, index, person, kind);
                if (r == null)
                {
                    continue;
                }
                long at = p.At + re.Delay;
                HoldFriendReply(p, index, at, r);
                AskFriendReply(r, at, Seconds(at - now));
            }
        }

        // A friend's reply under a post of the player's: the card of their reaction; null for a reaction with none.
        private TextRequest FriendReplyRequest(FlarePost p, int index, FlarePerson person, string kind)
        {
            string reaction = FlareTextsMap.Reaction(FlareRules.ReplyOf(person, p), kind);
            if (reaction == null)
            {
                return null;
            }
            var r = new TextRequest { Use = TextUse.Replies, Intent = "citizen.reply." + kind, Key = FriendKey(p.Id, index), Speaker = "f:" + index, Keep = true, Day = p.Day };
            r.Who.First = person.First;
            r.Who.Name = person.First;
            r.Who.Handle = FlareText.HandleOf(person.First);
            r.Who.Age = TextWords.Age(_file.Seed * 13 + index, 21, 48);
            r.Who.District = string.IsNullOrEmpty(person.District) ? FlareGame.DistrictName(null) : person.District;
            r.Who.Style = TextWords.CitizenStyle(_file.Seed * 13 + index);
            r.Who.When = When();
            FriendPersona(person, r.Who);
            r.Slots.Set("reaction", reaction);
            r.History.Add(new TextSaid(MyName, PostWords(p)));
            return r;
        }

        // A friend's reply asked: used if it comes before its time, or while the hold keeps the reply back for it.
        private bool AskFriendReply(TextRequest r, long at, double seconds)
        {
            string key = r.Key;
            r.Seconds = seconds;
            r.HoldsLine = _wordsHold.Holds(key);
            r.Wanted = () => Now < at || _wordsHold.Holds(key);
            r.Done = words =>
            {
                HoldEnded(key, words != null, r.Shown);
                WrittenShown(key, words != null);
            };
            bool asked = FlareBridges.TextAsk(r);
            HoldAsked(key, asked, key, r.Shown);
            WrittenShown(key, asked);
            return asked;
        }

        private static string FriendKey(int post, int index) => "fr:" + post + ":" + index;

        private static string PostKey(FlarePost p) => "fp:" + p.Id;

        // A post's request sent with its key, its kept words and what it waits for; true when asked. A post of the player's
        // own feed (never the session's shared one) holds its line: the hold shows it only with its words.
        private bool AskPost(FlarePost p, TextRequest r, bool shared, double seconds)
        {
            if (r == null)
            {
                return false;
            }
            string key = PostKey(p);
            r.Key = key;
            r.Keep = !shared;
            r.Shared = shared;
            r.Day = p.Day;
            r.Seconds = seconds;
            r.HoldsLine = !shared;
            FlarePost post = p;
            r.Wanted = () => _file != null && _file.Post(post.Id) == post && Now < post.At;   // words after it went up are not used; a held post's time stays ahead
            int id = p.Id;
            r.Done = words =>
            {
                _textAsked.Ended(id, words != null);   // kept by the hub under the post's key; none: asked again on the next event, or by the hold
                HoldEnded(key, words != null, r.Shown);
                WrittenShown(key, words != null);
                if (words != null)
                {
                    _commentAsks.Reopen(id);   // comments written to its line before are looked at again (FlareDirector.CommentsSeen)
                }
                _commentsFreed = true;   // its comments no longer wait for its words
            };
            bool asked = FlareBridges.TextAsk(r);
            if (asked)
            {
                _textAsked.Asked(id);   // not again while it waits
            }
            HoldAsked(key, asked, key, r.Shown);
            WrittenShown(key, asked);
            return asked;
        }

        // The answer to a message of the player's: asked when scheduled, and again while it comes back without words.
        private void TextsDm(FlareDm answer, FlareDm asked)
        {
            int data = TextData;
            if (FlareBridges.TextAsk == null || Save == null || !FlareTextsMap.DmWants(answer, Now, data) || asked == null || string.IsNullOrEmpty(asked.Text) || _wordsHold.Holds(DmHoldKey(answer)))
            {
                return;   // a held answer is the hold's to ask (FlareDirector.Hold)
            }
            string key = FlareTextsMap.DmKey(answer);
            if (!_textDms.May(key) || (FlareBridges.TextKept != null && FlareBridges.TextKept(key) != null))
            {
                return;
            }
            AskDm(answer, DmRequest(answer, asked), Seconds(answer.At - Now));
        }

        // The answer's card: its speaker, its intent and the player's message; null for one with no card or speaker.
        private TextRequest DmRequest(FlareDm answer, FlareDm asked)
        {
            int data = TextData;
            if (Save == null || asked == null || string.IsNullOrEmpty(asked.Text))
            {
                return null;
            }
            FlareDmSpeaker speaker = FlareTextsMap.DmSpeakerOf(answer.With, out int number);
            var r = new TextRequest { Use = TextUse.People, Intent = FlareTextsMap.Dm(answer.Key, speaker, data), Keep = true, Day = Save.Day };
            if (r.Intent == null || !DmWho(answer, speaker, number, r))
            {
                return null;
            }
            InviteCard(answer, data, r);   // an invitation's answer: its own intent and values
            DmHistory(answer, asked, r);
            r.History.Add(new TextSaid(MyName, asked.Text));
            return r;
        }

        // Up to three earlier messages of the thread, before the asked one, for your own AI's card only (not the pack's, not the kept words' key).
        private void DmHistory(FlareDm answer, FlareDm asked, TextRequest r)
        {
            int n = FlareTextsMap.DmEarlier(_file.Net.Dms, asked, _dmEarlier);
            string speaker = !string.IsNullOrEmpty(r.Who.Name) ? r.Who.Name : !string.IsNullOrEmpty(answer.Name) ? answer.Name : AccountName(answer.With);
            for (int i = 0; i < n; i++)
            {
                FlareDm m = _dmEarlier[i];
                FlareTextsMap.DmHistoryLine(r, m.Mine ? MyName : speaker, DmLine(m));
                _dmEarlier[i] = null;
            }
        }

        // The answer asked under its key of now; a held answer's minute moves on, and its words follow it (FlareDirector.Hold).
        private bool AskDm(FlareDm answer, TextRequest r, double seconds)
        {
            if (r == null)
            {
                return false;
            }
            string key = FlareTextsMap.DmKey(answer), hold = DmHoldKey(answer);
            r.Key = key;
            r.Seconds = seconds;
            r.HoldsLine = true;
            r.Wanted = () => Now < answer.At;   // a held answer's time stays ahead while it waits
            r.Done = words =>
            {
                _textDms.Ended(key, words != null);   // kept by the hub under its key; none: asked again on the next event, or by the hold
                HoldEnded(hold, words != null, r.Shown);
                WrittenShown(key, words != null);
            };
            bool asked = FlareBridges.TextAsk(r);
            if (asked)
            {
                _textDms.Asked(key);
            }
            HoldAsked(hold, asked, key, r.Shown);
            WrittenShown(key, asked);
            return asked;
        }

        private static string DmHoldKey(FlareDm m) => "dm:" + m.Id;

        // The card of one post: its speaker, its intent and values, the post it answers. Null for a post with no intent.
        private TextRequest PostRequest(FlarePost p, bool shared)
        {
            var r = new TextRequest { Priority = TextPriority.Background };
            int seed = FlareLiveRules.CitySeed(_file);
            switch (p.Source)
            {
                case FlareSource.Reply:
                    if (p.Author != FlareAuthor.Citizen || !Citizen(p.Who, r, p.At))
                    {
                        return null;
                    }
                    FlarePost parent = _file.Post(p.ReplyTo);
                    r.Intent = FlareTextsMap.Reply(parent, (FlareReplyKind)p.Arg, TextData);   // its words, its kind, or a comment on its kind: the game chose the reply
                    if (r.Intent == null)
                    {
                        return null;
                    }
                    r.Use = TextUse.Replies;
                    r.Priority = TextPriority.Soon;
                    if (r.Intent == "citizen.reply.words")
                    {
                        r.History.Add(new TextSaid(MyName, parent.Text));
                        string reaction = FlareTextsMap.ReactionFact((FlareReplyKind)p.Arg);   // the kind the game chose, for the service's card only
                        if (reaction != null)
                        {
                            r.AddServiceFact(reaction);
                        }
                    }
                    else if (r.Intent.StartsWith("citizen.reply.", StringComparison.Ordinal))
                    {
                        r.Slots.Set("reaction", FlareTextsMap.Reaction((FlareReplyKind)p.Arg, FlareTextsMap.PostKind(parent.Source)));
                        r.History.Add(new TextSaid(MyName, PostWords(parent)));
                    }
                    else
                    {
                        FlareTextsMap.MineSlots(r.Slots, parent, MyName, string.IsNullOrEmpty(parent.District) ? null : FlareGame.DistrictName(parent.District));
                        r.AddServiceLine(MyName, parent.Text ?? WordsFor(parent, MyName));   // the post as shown: the service's card only, the pack's is trained without it
                    }
                    return Use(r, shared);
                case FlareSource.CityTalk:
                    if (p.Author != FlareAuthor.Citizen || !Citizen(p.Who, r, p.At))
                    {
                        return null;
                    }
                    r.Use = TextUse.Posts;
                    r.Intent = FlareTextsMap.Talk(p.Arg / 10);
                    r.Slots.Set("district", r.Who.District);
                    FlareTextsMap.PostFacts(p, r, FlareTextsMap.NamesEvent(p) && !string.IsNullOrEmpty(p.Name) ? FlareText.Named(p.Name) : null);   // the service's card only
                    return r.Intent != null ? Use(r, shared) : ServiceTalkRequest(p, r, shared);
                case FlareSource.Review:
                    if (p.Author != FlareAuthor.Citizen || !Citizen(p.Who, r, p.At) || string.IsNullOrEmpty(p.Name))
                    {
                        return null;
                    }
                    r.Use = TextUse.Posts;
                    r.Intent = "citizen.review";
                    r.Slots.Set("shop", p.Name).Set("stars", FlareRules.Clamp(p.Arg, 1, 5).ToString());
                    if (TextData >= TextIntents.DataV6 && FlareBridges.TextReview != null && FlareBridges.TextReview(p.Place, FlareRules.Clamp(p.Arg, 1, 5), r.Slots))
                    {
                        r.Branch = "mine";   // (the player's own business: its real figures on the card, data v6)
                    }
                    return Use(r, shared);
                case FlareSource.Official:
                    if (p.Author != FlareAuthor.Official)
                    {
                        return null;
                    }
                    r.Use = TextUse.Official;
                    r.Intent = FlareTextsMap.Official(p.Arg / 10, p.Arg % 10);
                    r.Who.Name = FlareText.OfficialName(p.Who);
                    r.Who.When = WhenAt(p.At);   // the post's own time, not the ask's
                    r.Speaker = "o:" + p.Who;
                    if (!string.IsNullOrEmpty(p.District))
                    {
                        r.Slots.Set("district", FlareGame.DistrictName(p.District));
                    }
                    return r.Intent != null ? Use(r, shared) : null;
                case FlareSource.Answer:
                    return AnswerRequest(p, r, shared);
                case FlareSource.BusinessPost:
                    if (p.Author == FlareAuthor.Tycoon)
                    {
                        r.Use = TextUse.Rivals;
                        int move = p.Arg >= FlareLiveRules.TycoonMoveArg ? p.Arg - FlareLiveRules.TycoonMoveArg : -1;
                        r.Intent = FlareTextsMap.Tycoon(move, TextData);
                        Tycoon(p.Who, p.Name, r);
                        TycoonTarget(move, r.Slots);
                        if (!string.IsNullOrEmpty(p.District))
                        {
                            r.Slots.Set("district", FlareGame.DistrictName(p.District));
                        }
                        return r.Intent != null ? Use(r, shared) : null;
                    }
                    if (p.Author != FlareAuthor.Business || string.IsNullOrEmpty(p.Name))
                    {
                        return null;
                    }
                    r.Use = TextUse.Posts;
                    r.Intent = FlareTextsMap.Business(p.Arg);
                    r.Who.Name = p.Name;
                    r.Who.Style = TextWords.BusinessStyle(seed ^ p.Name.GetHashCode());
                    r.Who.When = WhenAt(p.At);
                    r.Speaker = "b:" + p.Name;
                    return r.Intent != null ? Use(r, shared) : null;
                default:
                    return null;
            }
        }

        // An accident, the market, a policy, a fire or a visit: worded by Your own AI alone, never the pack, never a shared feed. Null when it
        // is not up (or not that kind of post): the written line, held for nothing.
        private TextRequest ServiceTalkRequest(FlarePost p, TextRequest r, bool shared)
        {
            r.Intent = FlareTextsMap.ServiceTalk(p.Arg / 10);
            if (r.Intent == null || shared || FlareBridges.TextWantsService == null || !FlareBridges.TextWantsService(r.Use))
            {
                return null;
            }
            if (!string.IsNullOrEmpty(p.District))
            {
                r.Slots.Set("district", FlareGame.DistrictName(p.District));   // where it happened or the business is, not the poster's home
            }
            FlareTextsMap.ServiceFacts(p, r, string.IsNullOrEmpty(p.Name) ? null : FlareText.Named(p.Name));
            return r;
        }

        // The request if its use may ask now; null otherwise.
        private TextRequest Use(TextRequest r, bool shared)
        {
            return FlareBridges.TextWants == null || FlareBridges.TextWants(r.Use, shared) ? r : null;
        }

        // at: the post's own time (a game minute), none (-1) for the time of the ask.
        private bool Citizen(int number, TextRequest r, long at = -1)
        {
            if (number < 0 || number >= _citizens.Count)
            {
                return false;
            }
            FlareCitizen c = _citizens[number];
            FlareTextsMap.Fill(r.Who, c, FlareGame.DistrictName(c.District), FlareLiveRules.CitySeed(_file), at >= 0 ? WhenAt(at) : When());
            CitizenPersona(number, c, r.Who);
            r.Speaker = "c:" + number;
            return true;
        }

        // A post of the player's in words (the typed text, or its built line).
        private string PostWords(FlarePost p)
        {
            if (p == null)
            {
                return string.Empty;
            }
            return p.Text ?? FlareText.Built(p, MyName) ?? FlareText.Post(p, PersonName(p.Tag), string.Empty, string.Empty);
        }

        private static string When() => FlareBridges.TextWhen != null ? FlareBridges.TextWhen() : null;

        private static double Seconds(long gameMinutes) => FlareBridges.TextSeconds != null ? FlareBridges.TextSeconds(gameMinutes) : gameMinutes;
    }
}
