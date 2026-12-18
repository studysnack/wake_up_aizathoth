using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>일시정지 (기획서 §4.2): 계속 / 설정 / 타이틀로. 타이틀 복귀 전 확인.</summary>
public partial class PauseMenu : OverlayPanel
{
    protected override float PanelWidth => 400.0f;

    protected override void BuildContent(VBoxContainer content)
    {
        content.AddChild(UiKit.MakeHeading("일시정지", "PAUSE"));
        content.AddChild(UiKit.MakeButton("계속", Close));
        content.AddChild(UiKit.MakeButton("설정", () => Shell.OpenSettings()));
        content.AddChild(UiKit.MakeButton("타이틀로", OnTitlePressed));
        content.AddChild(UiKit.Spacer(8));
        content.AddChild(UiKit.MakeLabel("Esc  계속하기", 14, UiKit.MutedText));
    }

    private void OnTitlePressed()
    {
        Shell.Confirm("현재 판은 처음부터 다시 시작합니다.", "타이틀로", "취소", () => Shell.ReturnToTitle());
    }
}
