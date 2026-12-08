using System;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// Flare's director, the author's answer to the player's typed reply under their post (RLO Texts data v3): whether and
    /// when is the game's, the words the model's, and one not worded in time is not shown. Never saved or sent. Also the
    /// cards of an account's answer under a post, of a rival as speaker and of who answers a message. Cost: a few rolls a
    /// waiting reply on Flare's events, a look-up a reply when a thread is drawn.
    /// </summary>
    public sealed partial class FlareDirector
    {
        private readonly FlareTextsAsked<int> _textAnswers = new FlareTextsAsked<int>();   // by the reply's number

        // An answer still to come under a reply of the player's: its words asked now, its time the deadline.
        private void TextsAnswer(FlarePost reply, long now)
        {
            if (FlareBridges.TextAsk == null || !_textAnswers.May(reply.Id))
            {
                return;
            }
            FlarePost parent = _file.Post(reply.ReplyTo);
            if (!FlareCommentRules.AuthorAnswer(reply, parent, out long at) || at <= now)
            {
                return;
            }
            string key = FlareCommentRules.AnswerKey(reply);
            if (FlareBridges.TextKept != null && FlareBridges.TextKept(key) != null)
            {
                return;
            }
            TextRequest r = AnswerOf(reply, parent);
            if (r == null)
            {
                return;
            }
            int id = reply.Id;
            r.Key = key;
            r.Keep = true;
            r.Day = (int)(at / 1440);
            r.Seconds = Seconds(at - now);
            r.Wanted = () => _file != null && _file.Post(id) == reply && Now < at;   // words after its time are not used: it never appears late
            r.HoldsLine = true;   // never shown without its words: no written line to count
            r.Done = words => _textAnswers.Ended(id, words != null);
            if (FlareBridges.TextAsk(r))
            {
                _textAnswers.Asked(id);
            }
        }

        // The answer's card: the post's author as the speaker, their post and the player's reply as the thread.
        private TextRequest AnswerOf(FlarePost reply, FlarePost parent)
        {
            var r = new TextRequest { Intent = FlareTextsMap.Said(parent.Author, TextData), Priority = TextPriority.Soon };
            if (r.Intent == null)
            {
                return null;
            }
            switch (parent.Author)
            {
                case FlareAuthor.Citizen:
                    if (!Citizen(parent.Who, r, TextUse.Replies))
                    {
                        return null;
                    }
                    r.Slots.Set("topic", FlareTextsMap.AnswerTopic(parent));
                    break;
                case FlareAuthor.Official:
                    r.Use = TextUse.Official;
                    r.Who.Name = FlareText.OfficialName(parent.Who);
                    r.Who.When = When();
                    r.Speaker = "o:" + parent.Who;
                    break;
                case FlareAuthor.Business:
                case FlareAuthor.Brand:
                    if (string.IsNullOrEmpty(parent.Name))
                    {
                        return null;
                    }
                    r.Use = TextUse.Posts;
                    r.Who.Name = parent.Name;
                    r.Who.Style = TextWords.BusinessStyle(FlareLiveRules.CitySeed(_file) ^ parent.Name.GetHashCode());
                    r.Who.When = When();
                    r.Speaker = "b:" + parent.Name;
                    break;
                case FlareAuthor.Tycoon:
                    if (parent.Who < 0 || string.IsNullOrEmpty(parent.Name))
                    {
                        return null;
                    }
                    r.Use = TextUse.Rivals;
                    Tycoon(parent.Who, parent.Name, r);
                    break;
                default:
                    return null;
            }
            string author = AuthorName(parent);
            r.History.Add(new TextSaid(author, WordsFor(parent, author)));   // its own post as the reader sees it
            r.History.Add(new TextSaid(MyName, reply.Text));
            return Use(r, false);   // the player's own: never the shared feed's
        }

        /// <summary>The author's answer under a reply of the player's, made for display once its time has come and its words are here.</summary>
        public FlarePost AnswerShown(FlarePost reply, long now)
        {
            if (_file == null || FlareBridges.TextKept == null || reply == null || reply.Author != FlareAuthor.Player || reply.Source != FlareSource.Reply)
            {
                return null;
            }
            FlarePost parent = _file.Post(reply.ReplyTo);
            if (!FlareCommentRules.AuthorAnswer(reply, parent, out long at) || at > now)
            {
                return null;
            }
            string key = FlareCommentRules.AnswerKey(reply);
            string words = FlareBridges.TextKept(key);
            if (words == null)
            {
                return null;
            }
            var answer = new FlarePost
            {
                Id = FlareCommentRules.AnswerDisplayId(reply.Id), Author = parent.Author, Who = parent.Who, Name = parent.Name, Place = parent.Place, Source = FlareSource.Reply,
                ReplyTo = parent.Id, Text = words, Reach = 30, Likes = FlareRules.Roll(reply.Seed, reply.Id, 853) % 6, Worded = WordedTag(key)
            };
            FlareLiveRules.SetAt(answer, at);
            return answer;
        }


        // An account's answer under a post (a business thanking a review, an official account, a rival): the post as the feed shows it.
        private TextRequest AnswerRequest(FlarePost p, TextRequest r, bool shared)
        {
            FlarePost parent = _file.Post(p.ReplyTo);
            if (parent == null)
            {
                return null;
            }
            r.Priority = TextPriority.Soon;
            bool typed = FlareTextsMap.AnswersMention((FlareAnswer)p.Arg) && parent.Author == FlareAuthor.Player && !string.IsNullOrEmpty(parent.Text);
            r.Intent = (typed ? FlareTextsMap.Said(p.Author, TextData) : null) ?? FlareTextsMap.Answer((FlareAnswer)p.Arg, p.Author);   // data v3: what was typed, answered
            typed &= r.Intent != null && r.Intent.EndsWith(".said", StringComparison.Ordinal);
            if (r.Intent == null)
            {
                return null;
            }
            string author = AuthorName(parent);
            r.History.Add(new TextSaid(author, parent.Text ?? WordsFor(parent, author)));   // the post as the reader sees it: the model's words if it has them
            switch (p.Author)
            {
                case FlareAuthor.Official:
                    r.Use = TextUse.Official;
                    r.Who.Name = FlareText.OfficialName(p.Who);
                    r.Who.When = When();
                    r.Speaker = "o:" + p.Who;
                    string district = FlareGame.DistrictName(p.District);
                    r.Slots.Set("district", district).Set("address", p.Name ?? district).Set("days", p.When > 0 ? p.When.ToString() : "1").Set("shop", p.Name);
                    return Use(r, shared);
                case FlareAuthor.Business:
                    r.Use = TextUse.Posts;
                    r.Who.Name = p.Name;
                    r.Who.Style = TextWords.BusinessStyle(FlareLiveRules.CitySeed(_file) ^ (p.Name ?? string.Empty).GetHashCode());
                    r.Who.When = When();
                    r.Speaker = "b:" + p.Name;
                    return string.IsNullOrEmpty(p.Name) ? null : Use(r, shared);
                case FlareAuthor.Brand:
                    if (!typed || string.IsNullOrEmpty(p.Name))
                    {
                        return null;   // a brand answers in its own words only what was typed to it
                    }
                    r.Use = TextUse.Posts;
                    r.Who.Name = p.Name;
                    r.Who.Style = TextWords.BusinessStyle(FlareLiveRules.CitySeed(_file) ^ p.Name.GetHashCode());
                    r.Who.When = When();
                    r.Speaker = "b:" + p.Name;
                    return Use(r, shared);
                case FlareAuthor.Tycoon:
                    r.Use = TextUse.Rivals;
                    Tycoon(p.Who, p.Name, r);
                    r.Slots.Set("shop", parent.Name);
                    return p.Who < 0 || (!typed && string.IsNullOrEmpty(parent.Name)) ? null : Use(r, shared);
                default:
                    return null;
            }
        }

        // A rival tycoon as the card's speaker: their name, company and manner by their voice.
        private void Tycoon(int voice, string name, TextRequest r)
        {
            int v = FlareRules.Clamp(voice, 0, FlareTextsMap.TycoonCompanies.Length - 1);
            r.Who.Name = name;
            r.Who.Job = FlareTextsMap.TycoonCompanies[v];
            r.Who.Style = TextsMapRules.TycoonStyles[v];
            r.Who.When = When();
            r.Speaker = "t:" + v;
        }

        // A rival's stake or bid names the player's listed company; a suit names the player.
        private void TycoonTarget(int move, TextSlots slots)
        {
            if (move == 3 || move == 4)
            {
                string listed = FlareBridges.TextListed != null ? FlareBridges.TextListed() : null;
                if (!string.IsNullOrEmpty(listed))
                {
                    slots.Set("target", listed);   // none: the card is not built, the written line
                }
            }
            else if (move == 6)
            {
                slots.Set("player", MyName);
            }
        }

        private string AuthorName(FlarePost p)
        {
            switch (p.Author)
            {
                case FlareAuthor.Player: return MyName;
                case FlareAuthor.Citizen: return p.Who >= 0 && p.Who < _citizens.Count ? _citizens[p.Who].Handle : "?";
                case FlareAuthor.Network: return p.AuthorName ?? "?";
                case FlareAuthor.Official: return FlareText.OfficialName(p.Who);
                default: return p.Name ?? "?";
            }
        }

        // The speaker of an answer to a message, by the account; false for one the model has no card for (the written line).
        private bool DmWho(FlareDm answer, FlareDmSpeaker speaker, int number, TextRequest r)
        {
            int citySeed = FlareLiveRules.CitySeed(_file);
            switch (speaker)
            {
                case FlareDmSpeaker.Citizen:
                    if (number < 0 || number >= _citizens.Count)
                    {
                        return false;
                    }
                    FlareCitizen c = _citizens[number];
                    FlareTextsMap.Fill(r.Who, c, FlareGame.DistrictName(c.District), citySeed, When());
                    if (OwnAi(r.Use))
                    {
                        CitizenPersona(number, c, r.Who);
                    }
                    r.Who.Mood = FlareInviteRules.CardMood(answer.Key, FlareTextsMap.Mood(citySeed, number, Save.Day, c.Persona == FlarePersona.Grumpy));
                    r.Speaker = "c:" + number;   // as the city person's posts and replies name them, for the repeat check
                    return true;
                case FlareDmSpeaker.Influencer:
                    FlareInfluencer inf = _file.Influencer(number);
                    if (inf == null)
                    {
                        return false;
                    }
                    r.Who.Name = r.Who.First = answer.Name ?? inf.Handle;
                    r.Who.Handle = inf.Handle;
                    r.Who.Age = TextWords.Age(_file.Seed * 17 + number, 21, 40);
                    r.Who.District = FlareGame.DistrictName(inf.District);
                    r.Who.Style = TextWords.CitizenStyle(_file.Seed * 17 + number);
                    r.Who.Mood = FlareInviteRules.CardMood(answer.Key, FlareTextsMap.Mood(_file.Seed * 17, number, Save.Day, false));
                    r.Who.When = When();
                    if (OwnAi(r.Use))
                    {
                        InfluencerPersona(inf, r.Who);
                    }
                    r.Speaker = answer.With;
                    return true;
                case FlareDmSpeaker.Friend:
                case FlareDmSpeaker.Partner:
                    if (FlareBridges.TextFriend == null || !FlareBridges.TextFriend(number, r.Who, out bool partner))
                    {
                        return false;
                    }
                    r.Intent = partner ? "partner.dm.answer" : "friend.dm.answer";   // who they are to the player now, whatever the conversation's key
                    r.Speaker = (partner ? "p" : "f") + number;
                    return true;
                case FlareDmSpeaker.Official:
                    r.Use = TextUse.Official;
                    r.Who.Name = FlareText.OfficialName(FlareRules.Clamp(number, 0, (int)FlareOfficial.Bank));
                    r.Who.When = When();
                    r.Speaker = "o:" + number;
                    return true;
                case FlareDmSpeaker.Business:
                    string shop = FlareTextsMap.DmName(answer.With);
                    r.Who.Name = shop;
                    r.Who.Style = TextWords.BusinessStyle(citySeed ^ shop.GetHashCode());
                    r.Who.When = When();
                    r.Speaker = "b:" + shop;
                    return true;
                case FlareDmSpeaker.Tycoon:
                    string name = FlareTextsMap.DmName(answer.With);
                    r.Use = TextUse.Rivals;
                    Tycoon(TycoonVoice(name), name, r);
                    return true;
                default:
                    return false;
            }
        }
    }
}
