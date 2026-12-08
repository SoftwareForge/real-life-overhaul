using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Flare
{
    /// <summary>Which comments' words were asked: waiting, worded or asked so many times, up to <see cref="Most"/> a session. Game-free.</summary>
    public sealed class FlareCommentAsks
    {
        public const int Most = 4;   // asks of one comment a session at most; past this it waits for the next load

        private struct Entry
        {
            public bool Waiting, Urgent, Worded;
            public bool Recheck;   // its post's words changed while it was asked: words that come are looked at again
            public int Asks;
        }

        private readonly Dictionary<long, Entry> _all = new Dictionary<long, Entry>(256);
        private readonly List<long> _gone = new List<long>(32);

        public int Background { get; private set; }

        public int Count => _all.Count;

        public bool Worded(long id) => _all.TryGetValue(id, out Entry e) && e.Worded;

        public bool Waiting(long id) => _all.TryGetValue(id, out Entry e) && e.Waiting;

        /// <summary>True if it may be asked now: not worded, under <see cref="Most"/> asks, not waiting unless now for the open thread.</summary>
        public bool May(long id, bool urgent)
        {
            if (!_all.TryGetValue(id, out Entry e))
            {
                return true;
            }
            if (e.Worded || e.Asks >= Most)
            {
                return false;
            }
            return !e.Waiting || (urgent && !e.Urgent);
        }

        /// <summary>Its words were found kept (a load, or another look): never asked again.</summary>
        public void Kept(long id)
        {
            _all.TryGetValue(id, out Entry e);
            if (e.Waiting && !e.Urgent)
            {
                Background--;
            }
            e.Waiting = false;
            e.Worded = true;
            _all[id] = e;
        }

        public void Asked(long id, bool urgent)
        {
            _all.TryGetValue(id, out Entry e);
            if (e.Waiting && !e.Urgent)
            {
                Background--;
            }
            e.Waiting = true;
            e.Urgent = urgent;
            e.Asks++;
            if (!urgent)
            {
                Background++;
            }
            _all[id] = e;
        }

        /// <summary>Its request came back: words (worded, never asked again) or none (free to be asked again).</summary>
        public void Ended(long id, bool words)
        {
            if (!_all.TryGetValue(id, out Entry e))
            {
                return;
            }
            if (e.Waiting && !e.Urgent)
            {
                Background--;
            }
            e.Waiting = false;
            e.Urgent = false;
            e.Worded |= words && !e.Recheck;
            e.Recheck = false;
            _all[id] = e;
        }

        /// <summary>
        /// A post's words changed (its model's words came): its worded comments may be asked again, so the walk looks whether
        /// their words were written to another text of the post; one still waiting is looked at again when it comes back.
        /// </summary>
        public void Reopen(int postId)
        {
            for (int slot = 0; slot < FlareCommentRules.WrittenMost; slot++)
            {
                long id = FlareCommentRules.Asked(postId, slot);
                if (!_all.TryGetValue(id, out Entry e))
                {
                    continue;
                }
                e.Recheck = e.Waiting;
                e.Worded = false;
                e.Asks = Math.Min(e.Asks, Most - 1);   // one ask back: a comment that used its asks may still be written to the new text
                _all[id] = e;
            }
        }

        /// <summary>Lets go of the comments of posts that are gone. How many went.</summary>
        public int Prune(Func<int, bool> postKept)
        {
            _gone.Clear();
            foreach (KeyValuePair<long, Entry> kv in _all)
            {
                if (!kv.Value.Waiting && !postKept((int)(kv.Key >> 4)))
                {
                    _gone.Add(kv.Key);
                }
            }
            for (int i = 0; i < _gone.Count; i++)
            {
                _all.Remove(_gone[i]);
            }
            return _gone.Count;
        }

        public void Clear()
        {
            _all.Clear();
            Background = 0;
        }
    }
}
