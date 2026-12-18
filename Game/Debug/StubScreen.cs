using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Debug;

/// <summary>
/// 화면 씬(OpeningCutscene·InGame, 트랙 B)이 아직 없을 때 SceneRouter가 쓰는 대체 화면 (Scenes/Debug/StubScreen.tscn).
/// 장면 ID와 "다음" 버튼을 보여 준다. 퍼즐 장면이면 "완료" 버튼이 퍼즐 완료(해당 스템 소멸 → 다음 장면)를 흉내 낸다.
/// </summary>
public partial class StubScreen : ScreenBase
{
    private const double MuteWaitSeconds = MusicDirector.FadeSeconds + 0.1;

    private Label _title;
    private Label _detail;
    private string _sceneId = "";
    private RouteMode _mode;
    private bool _busy;

    public Button NextButton { get; private set; }

    public Button CompleteButton { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var background = new ColorRect { Color = new Color(0.12f, 0.12f, 0.14f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var box = new VBoxContainer { Position = UiKit.Px(80, 200), CustomMinimumSize = UiKit.Px(700, 0) };
        box.AddThemeConstantOverride("separation", (int)UiKit.Px(16));
        AddChild(box);
        _title = UiKit.MakeLabel("", 48);
        _detail = UiKit.MakeLabel("", 18, UiKit.MutedText);
        box.AddChild(_title);
        box.AddChild(_detail);
        NextButton = UiKit.MakeButton("다음", OnNextPressed);
        CompleteButton = UiKit.MakeButton("완료", OnCompletePressed);
        box.AddChild(NextButton);
        box.AddChild(CompleteButton);
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        _sceneId = sceneId;
        _mode = mode;
        _busy = false;
        bool puzzle = StoryOrder.IsPuzzle(sceneId);
        _title.Text = $"STUB  {sceneId}";
        _detail.Text = $"mode={mode} · screen={StoryOrder.ScreenOf(sceneId)}\n화면 씬이 아직 없어 대체 화면을 보여 줍니다(ARCHITECTURE §1).";
        NextButton.Visible = !puzzle;
        CompleteButton.Visible = puzzle;
        NextButton.Disabled = false;
        CompleteButton.Disabled = false;
        UiKit.FocusFirstButton(this);
    }

    private void OnNextPressed()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        NextButton.Disabled = true;
        Finish(StoryOrder.Next(_sceneId));
    }

    private async void OnCompletePressed()
    {
        if (_busy)
        {
            GD.Print($"PUZZLE_DUPLICATE_IGNORED id={_sceneId}");
            return;
        }

        _busy = true;
        CompleteButton.Disabled = true;
        StageModel stage = Shell.State.Manifest.FindStage(_sceneId);
        GD.Print($"PUZZLE_COMPLETE id={_sceneId} mode={_mode} mute={stage.Mute}");
        GetNode<MusicDirector>("/root/MusicDirector").MuteStem(stage.Mute);
        await ToSignal(GetTree().CreateTimer(MuteWaitSeconds), SceneTreeTimer.SignalName.Timeout);
        Finish(stage.Next);
    }
}
