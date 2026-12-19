using TMPro;
using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>A line with its explanations indented under it (LineGroupRules), as one text so they stand close and the next line keeps the card's gap.</summary>
    public sealed partial class InfoBox
    {
        private string[] _underHex = new string[4];

        /// <summary>
        /// The line in a tone, its label in bold, and the first <paramref name="count"/> of <paramref name="under"/> under it, indented
        /// and smaller: in the note's colour, or in an explanation's own tone (<paramref name="tones"/>) when it is a warning.
        /// </summary>
        public TMP_Text LineWith(string head, CellTone tone, string[] under, CellTone[] tones, int count)
        {
            using var own = Timed();
            if (_underHex.Length < count)
            {
                _underHex = new string[count];
            }
            string muted = ColorUtility.ToHtmlStringRGB(_noteT.GetComponent<TMP_Text>().color);
            for (int i = 0; i < count; i++)
            {
                bool toned = tones != null && i < tones.Length && tones[i] != CellTone.Plain;
                _underHex[i] = toned ? ColorUtility.ToHtmlStringRGB(Ink(tones[i])) : muted;
            }
            TMP_Text text = Text(_bodyT, LineGroupRules.Compose(head, under, _underHex, count));
            if (tone != CellTone.Plain)
            {
                text.color = Ink(tone);
            }
            return text;
        }
    }
}
