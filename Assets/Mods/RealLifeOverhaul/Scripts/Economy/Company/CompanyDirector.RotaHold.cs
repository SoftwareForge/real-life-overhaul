using System.Collections.Generic;
using Entities;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The planner's memory of what it advised and wrote lately (<see cref="RotaHold"/>, owner 2026-12-15), so that the advice does
    /// not swing from day to day: read and written with the save, fed to each ladder before it begins and renewed after it ends.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        private readonly RotaHold _rotaHold = new RotaHold();
        private bool _rotaHoldUnread;   // the save's line is of another version: kept as it is, and nothing is held this session

        // Before a ladder: the hires advised lately and still held.
        private void RotaHoldBegin(RotaPlace place, RotaSheet sheet)
        {
            sheet.Shop.HireHold = _rotaHoldUnread || Save == null ? 0 : _rotaHold.Held(place.Place, Save.Day, sheet.Workers.Count);
        }

        // After a full ladder: the hires of the recommended rung that paid in full renew the note.
        private void RotaHoldKeep(RotaPlace place, RotaSheet sheet)
        {
            RotaLadderResult l = sheet.Ladder;
            if (_rotaHoldUnread || Save == null || l == null || l.Count < 2 || l.Recommended < 0 || l.Recommended >= l.Count)
            {
                return;
            }
            int full = 0;
            for (int i = 0; i <= l.Recommended; i++)
            {
                full += l.Rungs[i].Kind == RotaRungKind.Hire && !l.Rungs[i].Held ? 1 : 0;
            }
            _rotaHold.Advised(place.Place, Save.Day, sheet.Workers.Count, full);
        }

        // A rota written by the player or a manager: a better plan must bring more for some days.
        private void RotaHoldWrote(RotaJob job, string place)
        {
            if (!job.Test && !_rotaHoldUnread && Save != null)
            {
                _rotaHold.Wrote(place, Save.Day);
            }
        }

        private bool RotaHoldHurdle(string place) => !_rotaHoldUnread && Save != null && _rotaHold.Hurdle(place, Save.Day);

        private int RotaHoldMoved(string from, string to) => _rotaHoldUnread ? 0 : _rotaHold.Moved(from, to);

        private void RotaHoldLoad(GameInstance save)
        {
            string text = null;
            _rotaHold.Clear();
            _rotaHoldUnread = save != null && save.modData != null && save.modData.TryGetValue(RotaHold.Key, out text) && !_rotaHold.Read(text);
            if (_rotaHoldUnread)
            {
                SaveLines.Unreadable(save.modData, RotaHold.Key, "its version is not one this version of the mod reads");
                Logger?.Warn("Company: the staff rota planner's memory of its last advice in this save is not of a version this one reads; nothing is held"
                             + " this session, and the line is kept in the save as it is.");
            }
            else if (Verbose)
            {
                Logger?.Info("Company check (rota hold): " + _rotaHold.Count + " business(es) with advice or a rota of the last days read from the save (version "
                             + RotaHold.Version + "): PASS");
            }
        }

        private void RotaHoldSave(GameInstance save)
        {
            if (_rotaHoldUnread || save == null)
            {
                return;
            }
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            string line = _rotaHold.Write(save.Day);
            if (line == "v=" + RotaHold.Version)
            {
                save.modData.Remove(RotaHold.Key);
            }
            else
            {
                save.modData[RotaHold.Key] = line;
            }
        }
    }
}
