using System;
using System.Collections.Generic;
using System.Globalization;
using Entities;
using Extensions;
using Localizor;
using Localizor.LanguageChangeEvent;
using RealLifeOverhaul.Ui;
using UI.Smartphone.Apps.Contacts;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul
{
    /// <summary>
    /// On every copy <see cref="TalkThreadWatch"/> puts in the game's thread, so it takes out its own and nothing else.
    /// COST: nothing a frame.
    /// </summary>
    internal sealed class TalkThreadMark : MonoBehaviour
    {
    }

    /// <summary>
    /// A contact's past calls (<see cref="TalkLogGame"/>) in the game's own Contacts thread: blocks between the texts, a header
    /// like the game's time stamp and the lines as the game's own bubbles (<see cref="TalkThreadRules"/>). Built once for each
    /// thread the game builds: the game switches the thread's panel off as it empties it and fills it a frame later, after every
    /// Update, so this always sees it off. Nothing is added to a thread that stands: a call's live lines stay in it after the call,
    /// and it is a block the next time the contact is opened, so no line ever stands twice. The game empties the thread by
    /// destroying what is active in it, these copies too. Nothing is done while the kit draws the app.
    /// COST: the panel's state and two references compared a frame while the app shows; a thread's blocks once as it opens.
    /// </summary>
    internal sealed class TalkThreadWatch : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("phone", "TalkThreadWatch", typeof(TalkThreadWatch));
        private static readonly int HotUpdate = HotSpots.Slot("Phone: TalkThreadWatch.Update");

        private ContactsApp _app;
        private GameObject _panel;
        private Transform _theirs, _mine, _time, _thread;   // the game's templates and the parent they and the whole thread share
        private Dictionary<TextMessage, Transform> _stamps;  // the game's own: the time stamp each text shown stands under
        private Button _clear;
        private bool _put;           // copies of this stand in the thread
        private Contact _built;      // whose thread was looked at since the game built it
        private Contact _clearing;   // whose Clear chat was pressed: the game asks first
        private bool _scroll;        // to the thread's end once more, when the new bubbles have their final height

        /// <summary>Puts the watch on the game's Contacts app; without the game's pieces the thread stays as the game has it. Never throws.</summary>
        internal static void On(ContactsApp app)
        {
            try
            {
                Put(app);   // a method of its own: a type of the game's it names and the game lacks is caught here too
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
                SwitchOff();
            }
        }

        private static void Put(ContactsApp app)
        {
            if (app == null || FrameGuard.Off || GameContract.ContactsThread.Off || app.GetComponent<TalkThreadWatch>() != null)
            {
                return;
            }
            var theirs = GameContract.ThreadTheirs.Field.GetValue(app) as CanvasGroup;
            var mine = GameContract.ThreadMine.Field.GetValue(app) as CanvasGroup;
            var time = GameContract.ThreadTime.Field.GetValue(app) as Transform;
            var panel = GameContract.ThreadPanel.Field.GetValue(app) as GameObject;
            var stamps = GameContract.ThreadStamps.Field.GetValue(app) as Dictionary<TextMessage, Transform>;
            var clear = GameContract.KitClearChat.Field?.GetValue(app) as Button;   // without it a cleared chat's calls would come back
            Transform thread = theirs != null ? theirs.transform.parent : null;
            if (thread == null || mine == null || time == null || panel == null || stamps == null || clear == null || mine.transform.parent != thread || time.parent != thread)
            {
                Guard.Logger?.Info("Contacts: the game's thread is not built as expected, so it shows no past calls.");
                return;
            }
            TalkThreadWatch watch = app.gameObject.AddComponent<TalkThreadWatch>();
            watch._app = app;
            watch._panel = panel;
            watch._theirs = theirs.transform;
            watch._mine = mine.transform;
            watch._time = time;
            watch._thread = thread;
            watch._stamps = stamps;
            watch._built = app.selectedContact;   // a thread open already may hold a call's live lines: left alone until it is built again
            watch._clear = clear;
            clear.onClick.AddListener(Guard.Listener(watch.ClearPressed));
        }

        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                StandDown();
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
                SwitchOff();
                StandDown();
            }
        }

        // Off at the first fault: the game's thread without the calls is better than a broken one.
        private static void SwitchOff()
        {
            FrameGuard.SwitchOff();
            Guard.Logger?.Warn("Contacts: past calls are off in the game's thread until the game is restarted.");
        }

        // Switched off, here or with the phone's feature: the thread as the game has it. Never throws.
        private void StandDown()
        {
            try
            {
                Remove();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
            }
            enabled = false;
        }

        private void OnUpdate()
        {
            Contact open = _app.selectedContact;
            if (open == null || !_panel.activeSelf)
            {
                Forget();   // emptied, and filled again after this frame's updates
                return;
            }
            if (ContactsKit.Showing)
            {
                _built = open;   // left alone until the game builds it again: a call's live lines may stand in it by then
                if (_put)
                {
                    Remove();
                }
                return;
            }
            if (!ReferenceEquals(open, _built))
            {
                _built = open;
                Build(open);
            }
            else if (_scroll)
            {
                _scroll = false;
                _app.ScrollConversationToBottom();
            }
            if (_clearing != null)
            {
                Cleared(open);
            }
        }

        private void Build(Contact open)
        {
            Remove();
            List<TalkLine> lines = TalkLogGame.Lines(open);
            if (lines == null || open.messagesQueue == null)
            {
                return;
            }
            float began = Time.realtimeSinceStartup;
            var texts = new List<TextMessage>(Contact.MaxMessages);
            var minutes = new List<int>(Contact.MaxMessages);
            foreach (TextMessage text in open.messagesQueue)
            {
                if (text != null && text.timestamp != null && _stamps.TryGetValue(text, out Transform stamp) && stamp != null)   // one the game has not drawn has no place
                {
                    texts.Add(text);
                    minutes.Add((int)text.timestamp.GetTotalMinutes());
                }
            }
            List<TalkBlock> blocks = TalkThreadRules.Plan(minutes, lines, TalkLogGame.RunningSince(open));
            if (blocks.Count == 0)
            {
                return;
            }
            Transform end = End(texts);
            int put = 0;
            _put = true;
            foreach (TalkBlock block in blocks)
            {
                Transform before = block.Before < texts.Count ? Top(texts[block.Before]) : end;
                Head(block.Minute, before);
                for (int i = block.From; i < block.From + block.Count; i++)
                {
                    Line(lines[i], before);
                }
                put += block.Count;
            }
            _app.ScrollConversationToBottom();   // where the game opens a thread
            _scroll = true;
            if (Meta.Dev.Verbose)
            {
                Guard.Logger?.Info("Contacts check (thread): " + open.id + ": " + blocks.Count + " call block(s), " + put + " line(s) put in: PASS ("
                                   + ((Time.realtimeSinceStartup - began) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms)");
            }
        }

        // What a text starts with in the thread: its time stamp, or the line the game draws above the stamp of a new interaction.
        private Transform Top(TextMessage text)
        {
            Transform stamp = _stamps[text];
            int at = stamp.GetSiblingIndex();
            Transform above = text.isNewInteraction && at > 0 ? _thread.GetChild(at - 1) : null;
            return above != null && above.gameObject.activeSelf && above.GetComponent<TalkThreadMark>() == null ? above : stamp;
        }

        // What follows the thread's last text: the first line of a call that began as the thread opened. Null for nothing.
        private Transform End(List<TextMessage> texts)
        {
            if (texts.Count > 0)
            {
                Transform stamp = _stamps[texts[texts.Count - 1]];
                int under = 0;   // texts of one minute share their stamp
                foreach (Transform other in _stamps.Values)
                {
                    under += other == stamp ? 1 : 0;
                }
                int next = stamp.GetSiblingIndex() + under + 1;
                return next < _thread.childCount ? _thread.GetChild(next) : null;
            }
            for (int i = 0; i < _thread.childCount; i++)
            {
                if (_thread.GetChild(i).gameObject.activeSelf)   // the templates are off
                {
                    return _thread.GetChild(i);
                }
            }
            return null;
        }

        private void Head(int minute, Transform before)
        {
            Transform head = Copy(_time, before);
            head.GetComponent<TextLocalizationComponent>().SetData("reallife_contacts_call_head".Localize(new Dictionary<string, string>(1) { { "when", When(minute) } }));
            head.gameObject.SetActive(true);
        }

        // A bubble as ContactsApp.ShowMessage fills one, without what a text can do: no delete button, nothing to press.
        private void Line(TalkLine line, Transform before)
        {
            Transform entry = Copy(line.Mine ? _mine : _theirs, before);
            CanvasGroup group = entry.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            Hide(entry.Find("SpecialMessage"));
            Hide(entry.Find("Buttons"));
            Transform message = entry.Find("Message"), delete = message.Find("DeleteButton");
            if (delete != null)
            {
                Hide(delete);
                Destroy(delete.gameObject);
            }
            // The words go in as they are: through a locale key, a line that is a key itself would be translated.
            TextLocalizationComponent words = message.Find("MessageText").GetComponent<TextLocalizationComponent>();
            words.SetData(default);
            words.TextContainer.richText = false;
            words.TextContainer.parseCtrlCharacters = false;
            words.SetValue(line.Text, true);
            message.gameObject.SetActive(true);
            entry.gameObject.SetActive(true);   // on, or the game would not take it out with the thread
        }

        private Transform Copy(Transform template, Transform before)
        {
            Transform copy = Instantiate(template, _thread);
            copy.gameObject.AddComponent<TalkThreadMark>();
            if (before != null)
            {
                copy.SetSiblingIndex(before.GetSiblingIndex());
            }
            return copy;
        }

        private static void Hide(Transform part)
        {
            if (part != null)
            {
                part.gameObject.SetActive(false);
            }
        }

        // As the game writes a text's time stamp, in its own words.
        private static string When(int minute)
        {
            return LocalizorManager.GetLocalization("timestamp_full", new Dictionary<string, string>(2)
            {
                { "day", TalkLogRules.DayOf(minute).ToString(CultureInfo.InvariantCulture) },
                { "time", TalkLogRules.HourOf(minute).GetFormattedTime(TalkLogRules.MinuteOf(minute)) }
            });
        }

        private void Remove()
        {
            _put = false;
            _scroll = false;
            for (int i = _thread != null ? _thread.childCount - 1 : -1; i >= 0; i--)
            {
                GameObject child = _thread.GetChild(i).gameObject;
                if (child.GetComponent<TalkThreadMark>() != null)
                {
                    child.SetActive(false);   // out of the layout now; destroyed at the frame's end
                    Destroy(child);
                }
            }
        }

        // Clear chat was pressed; the game asks first, so nothing is forgotten yet. (Under the kit its screen does this.)
        private void ClearPressed()
        {
            _clearing = ContactsKit.Showing ? null : _app.selectedContact;
        }

        // The game has cleared the chat once nothing is left in the thread: the last text deleted alone leaves the calls standing.
        private void Cleared(Contact open)
        {
            if (!ReferenceEquals(open, _clearing))
            {
                _clearing = null;
                return;
            }
            if (_clear.interactable || (open.messagesQueue != null && open.messagesQueue.Count > 0))
            {
                return;
            }
            for (int i = 0; i < _thread.childCount; i++)
            {
                if (_thread.GetChild(i).gameObject.activeSelf)
                {
                    return;
                }
            }
            TalkLogGame.Clear(open);
            _clearing = null;
        }

        private void Forget()
        {
            _put = false;
            _built = null;
            _clearing = null;
            _scroll = false;
        }

        // The app closes, and the game empties the thread itself.
        private void OnDisable() => Forget();
    }
}
