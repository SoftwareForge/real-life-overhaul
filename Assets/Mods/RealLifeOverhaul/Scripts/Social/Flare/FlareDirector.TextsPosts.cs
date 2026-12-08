using System;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>The cards of the posts asked of RLO Texts (see FlareDirector.Texts).</summary>
    public sealed partial class FlareDirector
    {
        // The card of one post: its speaker, its intent and values, the post it answers. Null for a post with no intent.
        private TextRequest PostRequest(FlarePost p, bool shared)
        {
            var r = new TextRequest { Priority = TextPriority.Background };
            int seed = FlareLiveRules.CitySeed(_file);
            switch (p.Source)
            {
                case FlareSource.Reply:
                    if (p.Author != FlareAuthor.Citizen || !Citizen(p.Who, r, TextUse.Replies, p.At))
                    {
                        return null;
                    }
                    FlarePost parent = _file.Post(p.ReplyTo);
                    r.Intent = FlareTextsMap.Reply(parent, (FlareReplyKind)p.Arg, TextData);   // its words, its kind, or a comment on its kind: the game chose the reply
                    if (r.Intent == null)
                    {
                        return null;
                    }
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
                    if (p.Author != FlareAuthor.Citizen || !Citizen(p.Who, r, TextUse.Posts, p.At))
                    {
                        return null;
                    }
                    r.Intent = FlareTextsMap.Talk(p.Arg / 10);
                    r.Slots.Set("district", r.Who.District);
                    FlareTextsMap.PostFacts(p, r, FlareTextsMap.NamesEvent(p) && !string.IsNullOrEmpty(p.Name) ? FlareText.Named(p.Name) : null);   // the service's card only
                    return r.Intent != null ? Use(r, shared) : ServiceTalkRequest(p, r, shared);
                case FlareSource.Review:
                    if (p.Author != FlareAuthor.Citizen || !Citizen(p.Who, r, TextUse.Posts, p.At) || string.IsNullOrEmpty(p.Name))
                    {
                        return null;
                    }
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

        // The request's use is set here, as its persona depends on it. at: the post's own time (a game minute), none (-1) for the time of the ask.
        private bool Citizen(int number, TextRequest r, TextUse use, long at = -1)
        {
            if (number < 0 || number >= _citizens.Count)
            {
                return false;
            }
            FlareCitizen c = _citizens[number];
            FlareTextsMap.Fill(r.Who, c, FlareGame.DistrictName(c.District), FlareLiveRules.CitySeed(_file), at >= 0 ? WhenAt(at) : When());
            r.Use = use;
            if (OwnAi(use))
            {
                CitizenPersona(number, c, r.Who);
            }
            r.Speaker = "c:" + number;
            return true;
        }
    }
}
