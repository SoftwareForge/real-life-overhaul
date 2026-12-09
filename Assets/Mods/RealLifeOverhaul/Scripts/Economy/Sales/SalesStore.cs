using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The sales buffers in the save: one line of modData under <see cref="Key"/>, game-free.
    ///
    ///     v=1^a:35^t:Electronics|40;Factory|0
    ///
    /// Parts are divided by '^'; a is the global buffer, t the overrides (records by ';', type and percent by '|', the type
    /// escaped). A save from before the feature has no line and loads with the defaults. A line that cannot be read, or is of a
    /// later version, loads with the defaults and is kept as it is (<see cref="SaveLines"/>).
    /// </summary>
    public static class SalesStore
    {
        public const string Key = "reallife:sales";
        public const int Version = 1;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static SalesBuffers Load(Dictionary<string, string> data, out int version)
        {
            version = 0;
            if (data == null || !data.TryGetValue(Key, out string text) || string.IsNullOrEmpty(text))
            {
                return new SalesBuffers();
            }
            SalesBuffers read = SaveLines.Checked(data, Key, Read(text, out version), version, Version);
            return read ?? new SalesBuffers();
        }

        public static string Write(SalesBuffers b)
        {
            var t = new StringBuilder(32 + b.ByType.Count * 24);
            t.Append("v=").Append(Version).Append("^a:").Append(b.All.ToString(Inv));
            if (b.ByType.Count > 0)
            {
                var types = new List<string>(b.ByType.Keys);
                types.Sort(string.CompareOrdinal);   // the same line for the same buffers
                t.Append("^t:");
                for (int i = 0; i < types.Count; i++)
                {
                    t.Append(i > 0 ? ";" : string.Empty).Append(Uri.EscapeDataString(types[i])).Append('|').Append(b.ByType[types[i]].ToString(Inv));
                }
            }
            return t.ToString();
        }

        /// <summary>Reads a line. Null for one that is not this feature's, is damaged, or is of a later version (version still says which).</summary>
        public static SalesBuffers Read(string text, out int version)
        {
            version = 0;
            if (string.IsNullOrEmpty(text) || !text.StartsWith("v=", StringComparison.Ordinal))
            {
                return null;
            }
            string[] parts = text.Split('^');
            if (!int.TryParse(parts[0].Substring(2), NumberStyles.Integer, Inv, out version) || version < 1 || version > Version)
            {
                return null;
            }
            var b = new SalesBuffers();
            for (int i = 1; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length < 2 || part[1] != ':')
                {
                    continue;
                }
                string body = part.Substring(2);
                if (part[0] == 'a' && int.TryParse(body, NumberStyles.Integer, Inv, out int all))
                {
                    b.All = SalesBuffers.Clamp(all);
                }
                else if (part[0] == 't')
                {
                    Overrides(b, body);
                }
            }
            return b;
        }

        private static void Overrides(SalesBuffers b, string body)
        {
            string[] records = body.Split(';');
            for (int i = 0; i < records.Length; i++)
            {
                string[] f = records[i].Split('|');
                if (f.Length < 2 || f[0].Length == 0 || !int.TryParse(f[1], NumberStyles.Integer, Inv, out int percent))
                {
                    continue;
                }
                b.ByType[Uri.UnescapeDataString(f[0])] = SalesBuffers.Clamp(percent);
            }
        }
    }
}
