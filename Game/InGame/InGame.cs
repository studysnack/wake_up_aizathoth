using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Debug;
using WakeUpAizathoth.Game.Story;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.InGame;

/// <summary>퍼즐 화면이 들어오기 전까지 연습 모드에서는 M3의 대체 화면과 완료 동작을 보존한다.</summary>
public partial class InGame : StubScreen
{
    public StoryPlayer Player { get; } = new();
    public BedroomStage Stage { get; } = new();
    public Button AdvancePuzzleButton => _advance;
    private readonly EndingSequence _ending = new();
    private readonly Control _practice = new();
    private readonly Control _puzzles = new();
    private MusicDirector _music;
    private PanelContainer _topStrip;
    private Button _advance, _records, _pause;
    private Label _stageText;
    private string _id;
    private double _remaining;
    private bool _showingResult;
    private bool _previewOnly;
    private bool _settled;
    private GameState _state;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Pausable;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _state = GetNode<GameState>("/root/GameState");
        _music = GetNode<MusicDirector>("/root/MusicDirector");
        AddChild(Stage);
        AddChild(_ending);
        _ending.Hide();
        Player.Name = "DialogueLayer";
        AddChild(Player);
        Theme = UiKit.Dark;
        Player.SceneDone += OnDone;
        Player.Presented += OnPresented;
        _puzzles.Name = "PuzzleLayer";
        AddChild(_puzzles);
        _puzzles.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _puzzles.MouseFilter = MouseFilterEnum.Ignore;

        // 트랙 A StubScreen 퍼즐 패널과 동일한 UiKit.Dark 디자인.
        var puzzleCard = new PanelContainer { Position = new Vector2(60, 260), Size = new Vector2(900, 580) };
        puzzleCard.AddThemeStyleboxOverride("panel", UiKit.PanelStyle());
        _puzzles.AddChild(puzzleCard);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 12);
        puzzleCard.AddChild(column);
        VBoxContainer heading = UiKit.MakeHeading("", "PUZZLE");
        _stageText = heading.GetChild<Label>(1);
        column.AddChild(heading);
        column.AddChild(UiKit.MakeLabel("실제 퍼즐은 M2 자료 도착 후 연결됩니다.", 17, UiKit.MutedText));
        column.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        _advance = UiKit.MakeButton("다음으로 (이 악기 멈추기)", AdvancePlaceholder, 360);
        column.AddChild(_advance);

        // 트랙 A StubScreen.BuildTopRight와 동일한 단일 반투명 어두운 띠.
        (_topStrip, HBoxContainer bar) = DialoguePanel.CreateTopRightStrip(this);
        Player.MountHistoryButton(bar);
        _records = DialoguePanel.AddStripButton(bar, "고장 기록", ToggleRecords);
        _records.Hide();
        if (Shell != null)
        {
            _pause = DialoguePanel.AddStripButton(bar, "일시정지", Shell.OpenPause);
            Player.HistoryVisibilityChanged += OnHistoryVisibilityChanged;
        }
        UpdateTopStripVisibility();
        _puzzles.Hide();
        AddChild(_practice);
        _practice.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _practice.Hide();
        if (Shell == null) Enter("D01", RouteMode.Story);
    }

    public override void _ExitTree()
    {
        Player.SceneDone -= OnDone;
        Player.Presented -= OnPresented;
        if (_pause != null) Player.HistoryVisibilityChanged -= OnHistoryVisibilityChanged;
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        _id = sceneId;
        _showingResult = false;
        _practice.Visible = mode == RouteMode.Practice;
        if (_pause != null) _pause.Visible = !_practice.Visible;
        _puzzles.Hide();
        _records.Hide();
        _ending.Hide();
        Stage.PuzzleActive = StoryOrder.IsPuzzle(sceneId);
        Stage.Aligned = sceneId == "E01";
        Stage.Stopped = sceneId == "E01" ? 4 : StoryOrder.IsPuzzle(sceneId) ? _state.Manifest.FindStage(sceneId).Mute : 0;
        if (_practice.Visible)
        {
            // StubScreen가 생성한 컨트롤만 연습 레이어로 옮겨 스토리 입력과 분리한다.
            if (CompleteButton == null)
            {
                int start = GetChildCount();
                base._Ready();
                while (GetChildCount() > start) GetChild(start).Reparent(_practice,false);
            }
            base.Enter(sceneId,mode);
            return;
        }
        if (StoryOrder.IsPuzzle(sceneId))
        {
            Player.Hide();
            _records.Disabled = false;
            _puzzles.Show();
            _records.Show();
            _advance.Show();
            _advance.GrabFocus();
            string title = TitleScreen.PuzzleTitles.TryGetValue(sceneId, out string name) ? name : sceneId;
            _stageText.Text = $"{sceneId} · {title}";
            _records.Text = "고장 기록";
            Player.HistoryButton.Hide();
        }
        else
        {
            Player.StartScene(sceneId);
        }
        UpdateTopStripVisibility();
    }

    // 미리보기 화면에만 있는 키보드 단축키는 연습 모드에서만 위임한다.
    public override void _UnhandledInput(InputEvent e)
    {
        if (_practice.Visible) base._UnhandledInput(e);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (_practice.Visible) base._GuiInput(e);
    }

    private void OnHistoryVisibilityChanged()
    {
        if (Player.Visible && _id is ("D01" or "D02" or "D03") && _pause != null)
            _pause.Visible = !Player.HistoryOpen;
        UpdateTopStripVisibility();
    }

    private void OnDone(string next)
    {
        if (Shell == null && next != "T1") Enter(next,RouteMode.Story);
        else Finish(next);
    }

    private void OnPresented(string id, string cue)
    {
        if (_pause != null) _pause.Visible = cue is not ("blackout" or "final_silence");
        if (cue.StartsWith("rig:")) Stage.Rig.Play(cue[4..]);
        else if (_id.StartsWith("D") && Stage.Rig.State == "talk_sleepy") Stage.Rig.Play("sleep_idle");
        _records.Visible = id == "D03.026";
        _records.Disabled = _records.Visible;
        _ending.ShowCut(id);
        UpdateTopStripVisibility();
    }

    private void UpdateTopStripVisibility()
    {
        if (_topStrip == null) return;
        bool any = Player.HistoryButton.Visible || _records.Visible || (_pause != null && _pause.Visible);
        _topStrip.Visible = any && !_practice.Visible && !Player.HistoryOpen;
    }

    private void ToggleRecords()
    {
        bool open = _advance.Visible;
        _advance.Visible = !open;
        _records.Text = open ? "닫기" : "고장 기록";
        string title = TitleScreen.PuzzleTitles.TryGetValue(_id, out string name) ? name : _id;
        _stageText.Text = open ? "아직 열람할 고장 기록이 없습니다." : $"{_id} · {title}";
        if (!open) _advance.GrabFocus();
    }

    // M2 실제 퍼즐 연결 전 임시 진행 버튼: 기록(records.json)은 남기지 않고 악기 소멸·침실 변화 후 다음 장면으로 넘긴다.
    public void AdvancePlaceholder()
    {
        if (_showingResult || !_puzzles.Visible || !_advance.Visible || Shell?.Router.IsTransitioning == true) return;
        BeginChange(false);
    }

    // M2가 판정한 결과만 저장한다. 임시 화면은 이 경로로 들어오지 않는다.
    public void PuzzleSolved(int value)
    {
        if (_showingResult || !_puzzles.Visible || Shell == null || Shell.Router.IsTransitioning) return;
        var stage = Shell.State.Manifest.FindStage(_id);
        Shell.State.ReportPuzzleResult(stage.Id, stage.Metric, value);
        BeginChange(false);
    }

    private void BeginChange(bool previewOnly)
    {
        _previewOnly = previewOnly;
        _settled = false;
        _showingResult = true;
        _records.Hide();
        _advance.Hide();
        _puzzles.Hide();
        Stage.PuzzleActive = false;
        UpdateTopStripVisibility();
        _stageText.Text = "";
        int stem = _state.Manifest.FindStage(_id).Mute;
        if (!previewOnly) _music.MuteStem(stem);
        _remaining = MusicDirector.FadeSeconds + .05;
    }

    public override void _Input(InputEvent e)
    {
        if (_showingResult) GetViewport().SetInputAsHandled();
        else if (_puzzles.Visible && !_advance.Visible && e.IsActionPressed("pause"))
        {
            ToggleRecords();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (!_showingResult) return;
        _remaining -= delta;
        if (_remaining > 0) return;
        if (!_settled)
        {
            _settled = true;
            Stage.Stopped++;
            var note = Player.PuzzleNote(_id,"BEDROOM");
            if (note.Cue?.StartsWith("rig:") == true) Stage.Rig.Play(note.Cue[4..]);
            Stage.Aligned = _id == "P04";
            if (Stage.Aligned) Player.Sound("breath");
            _remaining = Stage.Aligned ? 1.6 : 0.5;
            return;
        }
        _showingResult = false;
        if (_previewOnly) Enter(_id,RouteMode.Story);
        else OnDone(_state.Manifest.FindStage(_id).Next);
    }
}
