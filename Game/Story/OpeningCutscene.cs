using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

public partial class OpeningCutscene : ScreenBase
{
    public StoryPlayer Player { get; } = new();
    private readonly FilmBackdrop _film = new();
    private Button _pause;
    private Control _question;
    private bool _paused;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Pausable;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = UiKit.Dark;
        AddChild(_film);
        AddChild(Player);
        Player.SceneDone += OnDone;
        Player.Presented += OnPresented;
        _pause = DialoguePanel.ActionButton(this, "일시정지", new(1560, 24), new(154, 54), TogglePause);
        DialoguePanel.ActionButton(this, "건너뛰기", new(1726, 24), new(154, 54), AskSkip);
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
        Player.Presented -= OnPresented;
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        Player.StartScene(sceneId);
    }

    private void OnPresented(string id, string cue) => _film.FrameId = id;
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
