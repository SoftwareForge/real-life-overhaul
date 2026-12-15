using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What a part of a first page is drawn as.</summary>
    public enum OverKind
    {
        Row,     // a label and its value
        Bar,     // the same over a bar
        Line,    // a sentence in a tone
        Note,    // a small muted sentence
        Entry    // a list entry that can be pressed
    }

    /// <summary>One part of a card, made by the card's methods. Words are final where they are a string, and a key with its values where they are a ViewLine.</summary>
    public sealed class OverPart
    {
        public OverKind Kind;
        public string LabelKey, Label;   // the label's key; or the label itself, where it is a name
        public string Value;             // a row's, bar's or entry's figure...
        public ViewLine Says;            // ...or its value in words; of a line or note the sentence; of an entry the small words under it
        public int Share;                // of a bar, 0 to 1000
        public CellTone Tone;
        public TodoPress Press;          // what an entry does when it is pressed...
        public string Task;              // ...or the id of the to do list's task it leads to
    }

    /// <summary>A card of a first page: its heading and its parts in order.</summary>
    public sealed class OverCard
    {
        public string TitleKey;
        public readonly List<OverPart> Parts = new List<OverPart>(6);

        public OverPart Row(string labelKey, string value, CellTone tone = CellTone.Plain) => Put(new OverPart { Kind = OverKind.Row, LabelKey = labelKey, Value = value, Tone = tone });

        public OverPart Row(string labelKey, ViewLine says, CellTone tone = CellTone.Plain) => Put(new OverPart { Kind = OverKind.Row, LabelKey = labelKey, Says = says, Tone = tone });

        /// <summary>A row whose label is a name: a person, a product.</summary>
        public OverPart Named(string label, ViewLine says, CellTone tone = CellTone.Plain) => Put(new OverPart { Kind = OverKind.Row, Label = label, Says = says, Tone = tone });

        /// <summary>A bar filled by so much of so much; a plain one is green.</summary>
        public OverPart Bar(string labelKey, long have, long want, string value, CellTone tone = CellTone.Plain) =>
            Put(new OverPart { Kind = OverKind.Bar, LabelKey = labelKey, Share = Filled(have, want), Value = value, Tone = tone });

        public OverPart Bar(string labelKey, long have, long want, ViewLine says, CellTone tone = CellTone.Plain) =>
            Put(new OverPart { Kind = OverKind.Bar, LabelKey = labelKey, Share = Filled(have, want), Says = says, Tone = tone });

        public OverPart Line(ViewLine says, CellTone tone = CellTone.Plain) => Put(new OverPart { Kind = OverKind.Line, Says = says, Tone = tone });

        public OverPart Note(ViewLine says) => Put(new OverPart { Kind = OverKind.Note, Says = says });

        /// <summary>An entry that can be pressed: it carries out <paramref name="press"/>, or opens the task <paramref name="task"/>.</summary>
        public OverPart Entry(string label, string value, ViewLine under, CellTone tone, TodoPress press, string task = null) =>
            Put(new OverPart { Kind = OverKind.Entry, Label = label, Value = value, Says = under, Tone = tone, Press = press, Task = task });

        private static int Filled(long have, long want) => have >= want ? 1000 : have <= 0 ? 0 : (int)(have * 1000 / want);

        private OverPart Put(OverPart part)
        {
            Parts.Add(part);
            return part;
        }
    }

    /// <summary>
    /// The first page of a contract, a product or a firm as data: what it is, its state, a few cards and at most one button of each colour. Game-free; drawn by
    /// TechApp.DrawOver. The thing's whole page is its second one, which <see cref="Other"/> turns to (<see cref="Details"/>).
    /// </summary>
    public sealed class OverPage
    {
        public const int Second = 100;   // TechApp._page of the second page, and TodoPress.Arg of the button that turns to it; apart from the venture pages (TechView)

        public string Title, Subtitle;
        public string Chip;            // the key of a word
        public CellTone ChipTone;
        public readonly List<OverCard> Cards = new List<OverCard>(4);
        public TodoPress Main, Other, Refuse;   // green, grey and red; null for none

        public OverCard Card(string titleKey)
        {
            var card = new OverCard { TitleKey = titleKey };
            Cards.Add(card);
            return card;
        }

        /// <summary>The grey button to the second page of the thing this page is about: a Tech tab and the pick of its row.</summary>
        public static TodoPress Details(string key, int tab, string pick) => new TodoPress { Key = key, Act = TodoAct.Open, Tab = tab, Pick = pick, Arg = Second };

        /// <summary>A task's button for the page of the thing itself: none where it would only open that page.</summary>
        public static TodoPress Press(TechTask t) => t != null && t.Main != null && t.Main.Act != TodoAct.Open ? t.Main : null;
    }
}
