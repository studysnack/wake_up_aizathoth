using Godot;

namespace WakeUpAizathoth.Game.InGame;

/// <summary>엔딩 암전 오버레이(E01.012). 트랙 B의 임시 도형 삽화(FilmBackdrop) 대신 순수 검은 암전만 표시한다.</summary>
public partial class EndingSequence : ColorRect
{
    public override void _Ready()
    {
        Color = Colors.Black;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Hide();
    }

    public void ShowCut(string id)
    {
        Visible = id == "E01.012";
    }
}
