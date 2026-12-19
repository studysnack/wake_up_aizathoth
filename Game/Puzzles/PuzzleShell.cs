using System;
using Godot;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Puzzles;

/// <summary>
/// 퍼즐 공통 틀(기획서 §7.1 PuzzleShell/RecordsPanel): 제목·목표·횟수, 판, 안내 한 줄,
/// 하단 버튼(되돌리기 · 처음부터 · 힌트, P03은 판 돌리기 · 힌트), 고장 기록(규칙 글) 창.
/// 판 영역은 화면 왼쪽(아이자토스 얼굴을 가리지 않음, D-30 Q3). 파형 HUD 아래에서 시작한다.
/// </summary>
public partial class PuzzleShell : Control
{
    public const string AnswerPrefix = "PUZZLE_ANSWER";
    public static readonly Rect2 Area = new(48, 240, 1100, 924);

    [Signal] public delegate void SolvedEventHandler(int metric);

    private PanelContainer _panel;
    private Label _title, _goal, _count, _message;
    private Control _boardHost;
    private Button _undo, _restart, _hint, _extra;
    private PanelContainer _records;
    private Label _recordsBody;
    private double _confirmRestart;
    private string _id = "";

    public PuzzleView Current { get; private set; }
    public bool RecordsOpen => _records != null && _records.Visible;
    public Button RecordsCloseButton { get; private set; }
    public string PuzzleId => _id;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Position = Area.Position;
        Size = Area.Size;
        Theme = UiKit.Dark;

        _panel = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        var style = UiKit.PanelStyle();
        style.BgColor = new Color(0.04f, 0.035f, 0.035f, 0.93f);
        style.BorderColor = new Color(PuzzleView.Brass, 0.35f);
        style.SetContentMarginAll(22);
        _panel.AddThemeStyleboxOverride("panel", style);
        AddChild(_panel);
        _panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        _panel.AddChild(column);

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 18);
        column.AddChild(head);
        _title = UiKit.MakeLabel("", 22, PuzzleView.Brass);
        _title.AutowrapMode = TextServer.AutowrapMode.Off;
        head.AddChild(_title);
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _count = UiKit.MakeLabel("", 17, UiKit.TextColor);
        _count.AutowrapMode = TextServer.AutowrapMode.Off;
        head.AddChild(_count);

        _goal = UiKit.MakeLabel("", 14, UiKit.MutedText);
        column.AddChild(_goal);

        _boardHost = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
        column.AddChild(_boardHost);

        _message = UiKit.MakeLabel("", 15, UiKit.TextColor);
        _message.HorizontalAlignment = HorizontalAlignment.Center;
        _message.CustomMinimumSize = new Vector2(0, 52);
        column.AddChild(_message);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 16);
        column.AddChild(buttons);
        _undo = MakeButton("되돌리기", () => { CancelRestart(); Current?.Undo(); });
        _restart = MakeButton("처음부터", AskRestart);
        _extra = MakeButton("", () => { CancelRestart(); Current?.Extra(); });
        _hint = MakeButton("힌트", () => { CancelRestart(); Current?.Hint(); });
        buttons.AddChild(_undo);
        buttons.AddChild(_restart);
        buttons.AddChild(_extra);
        buttons.AddChild(_hint);

        BuildRecords();
    }

    private Button MakeButton(string text, Action action)
    {
        var b = UiKit.MakeButton(text, action, 120);
        b.Alignment = HorizontalAlignment.Center;
        b.CustomMinimumSize = new Vector2(196, 58);
        b.AddThemeFontSizeOverride("font_size", UiKit.Font(15));
        return b;
    }

    private void BuildRecords()
    {
        _records = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, Visible = false };
        var style = UiKit.PanelStyle();
        style.BgColor = new Color(0.03f, 0.03f, 0.04f, 0.97f);
        style.BorderColor = new Color(PuzzleView.Teal, 0.6f);
        _records.AddThemeStyleboxOverride("panel", style);
        AddChild(_records);
        _records.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 14);
        _records.AddChild(col);
        col.AddChild(UiKit.MakeHeading("고장 기록", "MALFUNCTION LOG"));
        _recordsBody = UiKit.MakeLabel("", 15, UiKit.TextColor);
        _recordsBody.SizeFlagsVertical = SizeFlags.ExpandFill;
        col.AddChild(_recordsBody);
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 16);
        col.AddChild(foot);
        var note = UiKit.MakeLabel("이 설명은 오른쪽 위 '고장 기록' 버튼으로 언제든 다시 볼 수 있습니다.", 13, UiKit.MutedText);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(note);
        RecordsCloseButton = MakeButton("닫고 시작하기", () => SetRecords(false));
        foot.AddChild(RecordsCloseButton);
    }

    public void SetRecords(bool open)
    {
        if (_records == null) return;
        _records.Visible = open && Current != null;
        if (_records.Visible) _recordsBody.Text = string.Join("\n\n", Current.Rules);
    }

    public void ToggleRecords() => SetRecords(!RecordsOpen);

    /// <summary>퍼즐을 새로 만들어 붙인다(본편은 들어갈 때마다 새 판, 사용자 결정).</summary>
    public void Load(string id, string title)
    {
        _id = id;
        if (Current != null)
        {
            Current.Solved -= OnSolved;
            Current.Changed -= Refresh;
            Current.QueueFree();
        }
        var rng = new Random(unchecked((int)(Time.GetTicksUsec() ^ (ulong)id.GetHashCode())));
        Current = id switch
        {
            "P01" => new P01Clock(rng),
            "P02" => new P02Masks(rng),
            "P03" => new P03Eye(rng),
            _ => new P04Roll(rng),
        };
        Current.Name = id + "View";
        _boardHost.AddChild(Current);
        Current.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Current.Solved += OnSolved;
        Current.Changed += Refresh;
        _title.Text = $"{id} · {title}";
        SetRecords(false);
        CancelRestart();
        Refresh();
        PrintAnswers();
    }

    /// <summary>디버그 빌드(에디터 실행 포함)에서만 시연용 정답을 터미널에 찍는다. 내보내기 Release에서는 찍지 않는다.</summary>
    public void PrintAnswers()
    {
        if (Current == null || !OS.IsDebugBuild()) return;
        foreach (string line in Current.Answers()) GD.Print($"{AnswerPrefix} {line}");
    }

    public void Clear()
    {
        if (Current != null)
        {
            Current.Solved -= OnSolved;
            Current.Changed -= Refresh;
            Current.QueueFree();
            Current = null;
        }
        SetRecords(false);
    }

    private void OnSolved(int metric) => EmitSignal(SignalName.Solved, metric);

    private void AskRestart()
    {
        if (Current == null || Current.IsFinished) return;
        if (_confirmRestart > 0)
        {
            CancelRestart();
            Current.Restart();
            return;
        }
        _confirmRestart = 3.0;
        _restart.Text = "정말 처음부터?";
    }

    private void CancelRestart()
    {
        _confirmRestart = 0;
        if (_restart != null) _restart.Text = "처음부터";
    }

    public override void _Process(double delta)
    {
        if (_confirmRestart <= 0) return;
        _confirmRestart -= delta;
        if (_confirmRestart <= 0) CancelRestart();
    }

    private void Refresh()
    {
        if (Current == null || _goal == null) return;
        bool done = Current.IsFinished;
        _goal.Text = Current.Goal;
        _count.Text = Current.CountText;
        _message.Text = Current.Message;
        _undo.Visible = Current.HasUndo;
        _restart.Visible = Current.HasUndo;
        _undo.Disabled = done || !Current.CanUndo;
        _restart.Disabled = done;
        _hint.Disabled = done;
        _extra.Visible = Current.ExtraLabel != null;
        _extra.Text = Current.ExtraLabel ?? "";
        _extra.Disabled = done;
    }
}
