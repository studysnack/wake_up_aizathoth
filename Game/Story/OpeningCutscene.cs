using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

/// <summary>초반 컷신(C01·C02). 트랙 A StubScreen 검은 화면 + 중앙 독백 + 단일 상단 띠 디자인 적용.</summary>
public partial class OpeningCutscene : ScreenBase
{
    public StoryPlayer Player { get; } = new();
    private Button _pause;
    private Control _question;
    private bool _paused;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Pausable;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = UiKit.Dark;

        var black = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(black);
        black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        AddChild(Player);
        Player.SceneDone += OnDone;

        (_, HBoxContainer bar) = DialoguePanel.CreateTopRightStrip(this);
        _pause = DialoguePanel.AddStripButton(bar, "일시정지", TogglePause);
        DialoguePanel.AddStripButton(bar, "건너뛰기", AskSkip);

        BuildSkipConfirm();
        if (Shell == null) Enter("C01", RouteMode.Story);
    }

    private void BuildSkipConfirm()
    {
        // 트랙 A ConfirmDialog와 같은 UiKit.Dark 확인창 디자인.
        var dim = new ColorRect { Color = UiKit.DimColor, MouseFilter = MouseFilterEnum.Stop, Visible = false };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        dim.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(UiKit.Px(640), 0) };
        panel.AddThemeStyleboxOverride("panel", UiKit.PanelStyle());
        center.AddChild(panel);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", (int)UiKit.Px(6));
        panel.AddChild(content);

        content.AddChild(UiKit.MakeHeading("확인", "CONFIRM"));
        content.AddChild(UiKit.MakeLabel("첫 만남으로 건너뛸까요?", 20));
        content.AddChild(UiKit.Spacer(14));

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(8));
        content.AddChild(row);
        row.AddChild(UiKit.MakeButton("건너뛰기", Skip, 150));
        row.AddChild(UiKit.MakeButton("취소", Cancel, 150));
        _question = dim;
    }

    public override void _ExitTree()
    {
        Player.SceneDone -= OnDone;
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        Player.StartScene(sceneId);
    }

    private void OnDone(string id)
    {
        if (Shell == null && id == "C02") Enter(id, RouteMode.Story);
        else Finish(id);
    }

    private void TogglePause()
    {
        if (_question.Visible) return;
        _paused = !_paused;
        Player.Frozen = _paused;
        _pause.Text = _paused ? "계속" : "일시정지";
    }

    public void AskSkip()
    {
        Player.Frozen = true;
        _question.Show();
    }

    private void Cancel()
    {
        _question.Hide();
        Player.Frozen = _paused;
    }

    public void Skip()
    {
        if (!_question.Visible) return;
        _question.Hide();
        if (Shell == null)
        {
            GetTree().ChangeSceneToFile(SceneRouter.InGameScenePath);
            return;
        }
        Finish("D01");
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("pause") || (!_question.Visible && !_paused && Shell != null)) return;
        GetViewport().SetInputAsHandled();
        if (_question.Visible) Cancel();
        else TogglePause();
    }
}
