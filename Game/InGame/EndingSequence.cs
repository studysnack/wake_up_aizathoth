using WakeUpAizathoth.Game.Story;

namespace WakeUpAizathoth.Game.InGame;

public partial class EndingSequence : FilmBackdrop
{
    public void ShowCut(string id)
    {
        FrameId = id;
        Visible = id is "E01.007" or "E01.008" or "E01.010" or "E01.011" or "E01.012";
    }
}
