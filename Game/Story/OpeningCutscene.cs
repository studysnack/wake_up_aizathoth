using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;

namespace WakeUpAizathoth.Game.Story;

public partial class OpeningCutscene : ScreenBase
{
    public StoryPlayer Player { get; } = new();
    private readonly FilmBackdrop _film = new();
    private Button _pause;
    private Panel _question;
    private bool _paused;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Pausable;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_film);
        AddChild(Player);
        Theme = Player.Theme;
        Player.SceneDone += OnDone;
        Player.Presented += OnPresented;
        _pause = DialoguePanel.ActionButton(this,"일시정지",new(1450,46),new(170,68), TogglePause);
        DialoguePanel.ActionButton(this,"건너뛰기",new(1640,46),new(184,68), AskSkip);
        _question = new Panel { Position = new(620,444), Size = new(680,290), Visible = false };
        _question.AddThemeStyleboxOverride("panel",DialoguePanel.Surface(new("151327"),DialoguePanel.Gold));
        AddChild(_question);
        DialoguePanel.Caption(_question,new(64,54),new(560,80),33,Colors.White).Text = "첫 만남으로 건너뛸까요?";
        DialoguePanel.ActionButton(_question,"건너뛰기",new(60,158),new(264,74), Skip);
        DialoguePanel.ActionButton(_question,"취소",new(354,158),new(264,74), Cancel);
        if (Shell == null) Enter("C01",RouteMode.Story);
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
