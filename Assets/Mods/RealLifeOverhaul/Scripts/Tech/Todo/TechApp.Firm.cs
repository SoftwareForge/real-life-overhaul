using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A firm's first page (FirmOverview) drawn in the Tech app's box; its second page, Details, is the firm's whole page as it was.</summary>
    public sealed partial class TechApp
    {
        private void WriteFirmPage(InfoBox box, FirmsFile f, FirmPlace firm, int day)
        {
            if (_page == OverPage.Second)
            {
                WriteFirm(box, f, firm, day);   // Details: every control of the firm's page
                BackToFirst(box);
                return;
            }
            Firm m = firm.File;
            TodoWorld world = _director.TodoSeen();
            OverPage page = FirmOverview.Of(world, _director.Todo(), m.Place, m.Name, TechText.FirmName(m.K));
            OverCards(box, page);
            OverButtons(box, page);
            WorkButtons(box, firm, Idle.None, true);   // the schedule, or the rota where it can be opened, as on Details; a row of its own
            Meta.Guide.Point(box, SectorGuide);
        }
    }
}
