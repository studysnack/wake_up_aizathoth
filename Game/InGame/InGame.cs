using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Debug;
using WakeUpAizathoth.Game.Puzzles;
using WakeUpAizathoth.Game.Story;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.InGame;

/// <summary>인게임: 침실 무대 + 대화 + 퍼즐(PuzzleShell). 연습 모드는 M3의 대체 화면과 완료 동작을 보존한다.</summary>
public partial class InGame : StubScreen
{
    public StoryPlayer Player { get; } = new();
    public BedroomStage Stage { get; } = new();
    public PuzzleShell Puzzles { get; } = new();
    /// <summary>퍼즐 성공 후 결과를 보여 주는 동안 남은 시간(초). 0 이하면 대기 없음.</summary>
    public const double SolvedHoldSeconds = 1.4;
    private readonly EndingSequence _ending = new();
    private readonly Control _practice = new();
    private readonly Control _puzzles = new();
    private MusicDirector _music;
    private PanelContainer _topStrip;
    private Button _records, _pause;
    /// <summary>상단 띠의 '고장 기록'(퍼즐 설명) 버튼. 시나리오 검사용.</summary>
    public Button RecordsButton => _records;
    private double _solvedHold = -1;
    private int _solvedMetric;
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

        Puzzles.Name = "PuzzleShell";
        _puzzles.AddChild(Puzzles);
        Puzzles.Solved += OnPuzzleSolved;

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
        Puzzles.Solved -= OnPuzzleSolved;
        if (_pause != null) Player.HistoryVisibilityChanged -= OnHistoryVisibilityChanged;
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        _id = sceneId;
        _showingResult = false;
        _solvedHold = -1;
        _practice.Visible = mode == RouteMode.Practice;
        if (_pause != null) _pause.Visible = !_practice.Visible;
        _puzzles.Hide();
        _records.Hide();
        _ending.Hide();
        Stage.PuzzleActive = StoryOrder.IsPuzzle(sceneId);
        Stage.Aligned = sceneId == "E01";
        Stage.Collapsed = sceneId == "E01";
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
            string title = TitleScreen.PuzzleTitles.TryGetValue(sceneId, out string name) ? name : sceneId;
            Puzzles.Load(sceneId, title);
            // 퍼즐이 처음 뜨면 설명(고장 기록)을 먼저 보여 준다. 닫으면 판이 그대로 있다(spec §4 P01~P04 고장 기록/닫기).
            Puzzles.SetRecords(true);
            _records.Text = Puzzles.RecordsOpen ? "닫기" : "고장 기록";
            Player.HistoryButton.Hide();
        }
        else
        {
            Puzzles.Clear();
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
        // E01.001(= P04.OUTRO 마지막 지문): 기타 정지 → 짧은 숨소리 → 3초 정적(spec §4.2·§7.4). 이어하기로 E01에 들어와도 같다.
        if (cue == "final_silence") Player.Sound("breath");
        if (cue.StartsWith("rig:")) { if (!Stage.Collapsed) Stage.Rig.Play(cue[4..]); } // 붕괴 후에는 눈뜬 모습 유지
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
        if (!_puzzles.Visible || _showingResult) return;
        Puzzles.ToggleRecords();
        _records.Text = Puzzles.RecordsOpen ? "닫기" : "고장 기록";
    }

    // 퍼즐이 해결을 알리면 결과 한 줄을 잠시 보여 준 뒤 판정 값을 저장하고 침실 변화로 넘어간다. 신호는 한 번만 받는다.
    private void OnPuzzleSolved(int metric)
    {
        if (_showingResult || _solvedHold >= 0 || !_puzzles.Visible) return;
        _solvedMetric = metric;
        _solvedHold = SolvedHoldSeconds;
        Puzzles.SetRecords(false);
        _records.Hide();
        UpdateTopStripVisibility();
    }

    // M2가 판정한 결과만 저장한다. 임시 화면은 이 경로로 들어오지 않는다.
    public void PuzzleSolved(int value)
    {
        if (_showingResult || !_puzzles.Visible || Shell?.Router.IsTransitioning == true) return;
        var stage = _state.Manifest.FindStage(_id);
        _state.ReportPuzzleResult(stage.Id, stage.Metric, value);
        BeginChange(false);
    }

    private void BeginChange(bool previewOnly)
    {
        _previewOnly = previewOnly;
        _settled = false;
        _showingResult = true;
        _records.Hide();
        _puzzles.Hide();
        Puzzles.Clear();
        Stage.PuzzleActive = false;
        UpdateTopStripVisibility();
        int stem = _state.Manifest.FindStage(_id).Mute;
        // P04는 성공 후 대화가 끝날 때까지 기타를 유지하고, E01.001(정지·숨소리·정적)에서 멈춘다(spec §5.1·§7.4).
        if (!previewOnly && _id != "P04") _music.MuteStem(stem);
        _remaining = MusicDirector.FadeSeconds + .05;
    }

    public override void _Input(InputEvent e)
    {
        if (_showingResult) GetViewport().SetInputAsHandled();
        else if (_solvedHold >= 0 && _puzzles.Visible) GetViewport().SetInputAsHandled();
        else if (_puzzles.Visible && Puzzles.RecordsOpen && e.IsActionPressed("pause"))
        {
            ToggleRecords();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (_puzzles.Visible && _records.Visible)
            _records.Text = Puzzles.RecordsOpen ? "닫기" : "고장 기록";
        if (_solvedHold >= 0)
        {
            _solvedHold -= delta;
            if (_solvedHold < 0)
            {
                _solvedHold = -1;
                PuzzleSolved(_solvedMetric);
            }
            return;
        }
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
            if (Stage.Aligned) Stage.Collapsed = true; // 마지막 법칙이 무너지면 세상이 붕괴한다.
            _remaining = Stage.Aligned ? 1.6 : 0.5;
            return;
        }
        _showingResult = false;
        if (_previewOnly) Enter(_id,RouteMode.Story);
        else if (Player.StartOutro(_id)) UpdateTopStripVisibility(); // 끝나면 SceneDone → OnDone(next)
        else OnDone(_state.Manifest.FindStage(_id).Next);
    }
}
