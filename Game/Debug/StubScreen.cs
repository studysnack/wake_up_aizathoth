using System.Collections.Generic;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Debug;

/// <summary>
/// 화면 씬(OpeningCutscene·InGame, 트랙 B M4-b)이 아직 없을 때 SceneRouter가 쓰는 대체 화면 (Scenes/Debug/StubScreen.tscn).
/// 사용자 요청(2026-12-19)으로 "느낌을 볼 수 있는" 미리보기로 키웠다(HANDOFF D-A13):
/// - C01·C02: 검은 화면에 대본 부록 B의 연출 지시와 독백을 원문 그대로 자동 진행
/// - D01~D03·E01: 사용자 인게임 시안 이미지 위, 책상 부분의 반투명 회색 창에 대사. 선택지·"선택지 k로 복귀" 동작
/// - P01~P04: 배경을 어둡게 하고 왼쪽에 퍼즐 자리 + "완료"(해당 스템 소멸 → 다음 장면)
/// 트랙 B의 진짜 화면이 생기면 라우터가 자동으로 그쪽을 쓴다.
/// </summary>
public partial class StubScreen : ScreenBase
{
    public const string InGameBackgroundPath = "res://Art/Final/Backgrounds/ingame_mockup.png";

    private const double MuteWaitSeconds = MusicDirector.FadeSeconds + 0.1;
    private const double LineHoldSeconds = 1.4;
    private const double DirectionHoldSeconds = 2.2;

    private static readonly Color TextLight = new(0.96f, 0.96f, 0.97f);
    private static readonly Color DirectionGray = new(0.70f, 0.70f, 0.74f);
    private static readonly Color AzathothName = new(0.80f, 0.74f, 1.0f);
    private static readonly Color ProtagonistName = new(0.80f, 0.86f, 0.92f);

    private readonly List<object> _top = new();
    private readonly Queue<ScriptRow> _queue = new();
    private readonly HashSet<string> _readOptions = new();

    private ColorRect _black;
    private TextureRect _inGameBackground;
    private ColorRect _dim;
    private Label _openingDirection;
    private Label _openingText;
    private Label _openingHint;
    private PanelContainer _dialogBox;
    private Label _speaker;
    private Label _dialogText;
    private VBoxContainer _choices;
    private PanelContainer _puzzlePanel;
    private Label _puzzleTitle;
    private Label _badge;
    private Button _pauseButton;

    private string _sceneId = "";
    private RouteMode _mode;
    private bool _opening;
    private bool _auto;
    private bool _busy;
    private Phase _phase;
    private Label _typingLabel;
    private float _shown;
    private double _hold;
    private int _topIndex;
    private ChoiceGroup _choice;

    private enum Phase
    {
        Idle,
        Typing,
        Waiting,
        Choosing,
        Finished,
    }

    /// <summary>"건너뛰기": 다음 장면으로 (C02 건너뛰기 = D01, 대본 부록 A).</summary>
    public Button NextButton { get; private set; }

    /// <summary>퍼즐 장면의 "완료": 퍼즐 완료(해당 스템 소멸 → 다음 장면)를 흉내 낸다.</summary>
    public Button CompleteButton { get; private set; }

    /// <summary>선택지를 기다리는 중인지 (시나리오 검증용).</summary>
    public bool IsChoosing => _phase == Phase.Choosing;

    /// <summary>이번 장면에서 이미 읽은 선택지 수 (시나리오 검증용).</summary>
    public int ReadOptionCount => _readOptions.Count;

    /// <summary>현재 선택지에서 number번(1부터)을 고른다. 키보드 1~3과 같다.</summary>
    public void Choose(int number)
    {
        if (_phase == Phase.Choosing && number >= 1 && number <= _choice.Options.Count)
        {
            PickOption(_choice.Options[number - 1]);
        }
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        _black = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddFull(_black);
        _inGameBackground = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (ResourceLoader.Exists(InGameBackgroundPath))
        {
            _inGameBackground.Texture = GD.Load<Texture2D>(InGameBackgroundPath);
        }

        AddFull(_inGameBackground);
        _dim = new ColorRect { Color = new Color(0, 0, 0, 0.38f), MouseFilter = MouseFilterEnum.Ignore };
        AddFull(_dim);

        BuildOpening();
        BuildDialogBox();
        BuildChoices();
        BuildPuzzlePanel();
        BuildTopRight();
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        _sceneId = sceneId;
        _mode = mode;
        _busy = false;
        _opening = StoryOrder.ScreenOf(sceneId) == ScreenKind.Opening;
        bool puzzle = StoryOrder.IsPuzzle(sceneId);
        _auto = _opening || sceneId == "E01" || sceneId == "D01";

        _black.Visible = _opening || _inGameBackground.Texture == null;
        _inGameBackground.Visible = !_opening;
        _dim.Visible = puzzle;
        _openingDirection.Visible = _opening;
        _openingText.Visible = _opening;
        _openingHint.Visible = _opening;
        _dialogBox.Visible = !_opening && !puzzle;
        _choices.Visible = false;
        _puzzlePanel.Visible = puzzle;
        NextButton.Visible = !puzzle;
        NextButton.Disabled = false;
        CompleteButton.Disabled = false;
        _badge.Text = $"미리보기 · {sceneId}";
        _openingDirection.Text = string.Empty;
        _openingText.Text = string.Empty;
        _speaker.Text = string.Empty;
        _dialogText.Text = string.Empty;

        _top.Clear();
        _queue.Clear();
        _readOptions.Clear();
        _topIndex = 0;
        _choice = null;
        _phase = Phase.Idle;

        if (puzzle)
        {
            string title = TitleScreen.PuzzleTitles.TryGetValue(sceneId, out string name) ? name : sceneId;
            _puzzleTitle.Text = $"{sceneId} · {title}";
            CompleteButton.GrabFocus();
            return;
        }

        BuildScript(ScriptLines.ForScene(sceneId));
        GD.Print($"PREVIEW scene={sceneId} items={_top.Count} auto={_auto}");
        Next();
    }

    public override void _Process(double delta)
    {
        if (_phase == Phase.Typing && _typingLabel != null)
        {
            _shown += (float)(Shell.State.Settings.TextSpeedCps * delta);
            int total = _typingLabel.GetTotalCharacterCount();
            if (_shown >= total)
            {
                CompleteTyping();
            }
            else
            {
                _typingLabel.VisibleCharacters = (int)_shown;
            }
        }
        else if (_phase == Phase.Waiting && _auto)
        {
            _hold -= delta;
            if (_hold <= 0)
            {
                Next();
            }
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Advance();
            AcceptEvent();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("advance"))
        {
            Advance();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (_phase == Phase.Choosing)
        {
            for (int i = 1; i <= 3; i++)
            {
                if (@event.IsActionPressed($"choice_{i}") && i <= _choice.Options.Count)
                {
                    PickOption(_choice.Options[i - 1]);
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
        }
    }

    // ---- 대본 진행 ----

    private void BuildScript(List<ScriptRow> rows)
    {
        var groups = new Dictionary<string, ChoiceGroup>();
        int prefix = _sceneId.Length + 1;
        foreach (ScriptRow row in rows)
        {
            string rest = row.Id[prefix..];
            if (!rest.StartsWith("CH", System.StringComparison.Ordinal))
            {
                if (row.Type is "direction" or "line" or "monologue" or "flow")
                {
                    _top.Add(row);
                }

                continue;
            }

            string[] parts = rest.Split('.');
            if (!groups.TryGetValue(parts[0], out ChoiceGroup group))
            {
                group = new ChoiceGroup();
                groups[parts[0]] = group;
                _top.Add(group);
            }

            if (parts.Length == 1 || parts[1] == "NOTE")
            {
                continue;
            }

            if (parts[1].StartsWith('B'))
            {
                if (!group.Branches.TryGetValue(parts[1], out List<ScriptRow> branch))
                {
                    branch = new List<ScriptRow>();
                    group.Branches[parts[1]] = branch;
                }

                if (parts.Length > 2)
                {
                    branch.Add(row);
                }
            }
            else if (row.Type == "option")
            {
                group.Options.Add(row);
            }
        }
    }

    private void Next()
    {
        if (_phase == Phase.Finished)
        {
            return;
        }

        if (_queue.Count > 0)
        {
            Show(_queue.Dequeue());
            return;
        }

        if (_topIndex >= _top.Count)
        {
            End();
            return;
        }

        object item = _top[_topIndex++];
        if (item is ChoiceGroup group)
        {
            _choice = group;
            ShowChoices();
        }
        else
        {
            Show((ScriptRow)item);
        }
    }

    private void Show(ScriptRow row)
    {
        switch (row.Type)
        {
            case "flow":
                // "[선택지 k로 복귀.]" → 같은 선택지로, "[D02로 진행.]" → 다음 장면으로.
                if (row.Text.Contains("복귀") && _choice != null)
                {
                    ShowChoices();
                }
                else
                {
                    End();
                }

                return;
            case "direction":
                if (_opening)
                {
                    _openingDirection.Text = row.Text;
                    _openingText.Text = string.Empty;
                    Hold(DirectionHoldSeconds);
                }
                else
                {
                    _speaker.Text = string.Empty;
                    _dialogText.AddThemeColorOverride("font_color", DirectionGray);
                    Type(_dialogText, row.Text);
                }

                return;
            default:
                if (_opening)
                {
                    Type(_openingText, row.Text);
                }
                else
                {
                    string name = ScriptLines.SpeakerName(row.Speaker);
                    _speaker.Text = row.Type == "monologue" ? $"{name} (독백)" : name;
                    _speaker.AddThemeColorOverride("font_color", row.Speaker == "azathoth" ? AzathothName : ProtagonistName);
                    _dialogText.AddThemeColorOverride("font_color", TextLight);
                    Type(_dialogText, row.Text);
                }

                return;
        }
    }

    private void Type(Label label, string text)
    {
        label.Text = text;
        label.VisibleCharacters = 0;
        _typingLabel = label;
        _shown = 0;
        _phase = Phase.Typing;
    }

    private void CompleteTyping()
    {
        if (_typingLabel != null)
        {
            _typingLabel.VisibleCharacters = -1;
        }

        Hold(LineHoldSeconds + (_typingLabel?.Text.Length ?? 0) * 0.02);
    }

    private void Hold(double seconds)
    {
        _phase = Phase.Waiting;
        _hold = seconds;
    }

    /// <summary>클릭·Space와 같다: 글자를 다 보여 주거나 다음 줄로.</summary>
    public void Advance()
    {
        if (_phase == Phase.Typing)
        {
            CompleteTyping();
        }
        else if (_phase == Phase.Waiting)
        {
            Next();
        }
    }

    private void ShowChoices()
    {
        // 첫 선택지가 뜨면 플레이어에게 진행권을 넘긴다(대본 머리말).
        _auto = false;
        _phase = Phase.Choosing;
        foreach (Node child in _choices.GetChildren())
        {
            child.QueueFree();
        }

        int number = 1;
        foreach (ScriptRow option in _choice.Options)
        {
            ScriptRow picked = option;
            Button button = UiKit.MakeButton($"{number}. {ScriptLines.DisplayText(option)}", () => PickOption(picked), 560);
            if (_readOptions.Contains(option.Id))
            {
                // 이미 읽은 선택지는 흐리게, 다시 고를 수 있다(기획서 §4).
                button.Modulate = new Color(1, 1, 1, 0.5f);
            }

            _choices.AddChild(button);
            number++;
        }

        _choices.Visible = true;
        UiKit.FocusFirstButton(_choices);
    }

    private void PickOption(ScriptRow option)
    {
        if (_phase != Phase.Choosing)
        {
            return;
        }

        _readOptions.Add(option.Id);
        _choices.Visible = false;
        string key = "B" + option.Id[(option.Id.LastIndexOf('.') + 1)..];
        if (_choice.Branches.TryGetValue(key, out List<ScriptRow> branch))
        {
            foreach (ScriptRow row in branch)
            {
                _queue.Enqueue(row);
            }
        }

        GD.Print($"PREVIEW choice={option.Id}");
        _phase = Phase.Idle;
        Next();
    }

    private void End()
    {
        if (_phase == Phase.Finished)
        {
            return;
        }

        _phase = Phase.Finished;
        Finish(StoryOrder.Next(_sceneId));
    }

    // ---- 버튼 ----

    private void OnSkipPressed()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        NextButton.Disabled = true;
        _phase = Phase.Finished;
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
        if (IsInstanceValid(this))
        {
            Finish(stage.Next);
        }
    }

    // ---- 화면 구성 (1920×1200, 사용자 인게임 시안) ----

    private void AddFull(Control control)
    {
        AddChild(control);
        control.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private static Label MakeText(int size, Color color, HorizontalAlignment align)
    {
        var label = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = align,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private void BuildOpening()
    {
        _openingDirection = MakeText(26, DirectionGray, HorizontalAlignment.Center);
        _openingDirection.Position = new Vector2(260, 220);
        _openingDirection.Size = new Vector2(1400, 200);
        AddChild(_openingDirection);

        _openingText = MakeText(44, TextLight, HorizontalAlignment.Center);
        _openingText.Position = new Vector2(260, 520);
        _openingText.Size = new Vector2(1400, 200);
        AddChild(_openingText);

        _openingHint = MakeText(20, new Color(0.45f, 0.45f, 0.5f), HorizontalAlignment.Center);
        _openingHint.Text = "자동 진행 · 클릭 / Space: 다음 · Esc: 일시정지";
        _openingHint.Position = new Vector2(260, 1120);
        _openingHint.Size = new Vector2(1400, 40);
        AddChild(_openingHint);
    }

    private void BuildDialogBox()
    {
        // 시안의 책상 부분(y≈880~1200)에 반투명 회색 대사창.
        _dialogBox = new PanelContainer { Position = new Vector2(40, 892), Size = new Vector2(1840, 284), MouseFilter = MouseFilterEnum.Ignore };
        var style = new StyleBoxFlat { BgColor = new Color(0.30f, 0.30f, 0.33f, 0.62f) };
        style.SetCornerRadiusAll(14);
        style.SetBorderWidthAll(1);
        style.BorderColor = new Color(1, 1, 1, 0.15f);
        style.ContentMarginLeft = 44;
        style.ContentMarginRight = 44;
        style.ContentMarginTop = 24;
        style.ContentMarginBottom = 24;
        _dialogBox.AddThemeStyleboxOverride("panel", style);
        AddChild(_dialogBox);

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 12);
        _dialogBox.AddChild(column);
        _speaker = MakeText(30, AzathothName, HorizontalAlignment.Left);
        _dialogText = MakeText(36, TextLight, HorizontalAlignment.Left);
        _dialogText.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(_speaker);
        column.AddChild(_dialogText);
    }

    private void BuildChoices()
    {
        // 선택지는 대사창 위(기획서 §4). 아래쪽 정렬로 대사창 바로 위에 쌓인다.
        _choices = new VBoxContainer { Position = new Vector2(540, 420), Size = new Vector2(840, 450), Alignment = BoxContainer.AlignmentMode.End };
        _choices.AddThemeConstantOverride("separation", 14);
        AddChild(_choices);
    }

    private void BuildPuzzlePanel()
    {
        // 시안의 왼쪽 = 퍼즐 영역. 파형 HUD(48, 32 ~ 224) 아래.
        _puzzlePanel = new PanelContainer { Position = new Vector2(60, 260), Size = new Vector2(900, 580) };
        _puzzlePanel.AddThemeStyleboxOverride("panel", UiKit.PanelStyle());
        AddChild(_puzzlePanel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 24);
        _puzzlePanel.AddChild(column);
        _puzzleTitle = UiKit.MakeLabel("", 30);
        column.AddChild(_puzzleTitle);
        column.AddChild(UiKit.MakeLabel("퍼즐 자리 (미리보기). 실제 퍼즐은 트랙 B M2에서 들어온다.", 18, UiKit.MutedText));
        column.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        CompleteButton = UiKit.MakeButton("완료 (이 악기 멈추기)", OnCompletePressed, 360);
        column.AddChild(CompleteButton);
    }

    private void BuildTopRight()
    {
        // 시안의 오른쪽 위 = 메뉴 자리.
        var bar = new HBoxContainer { Position = new Vector2(1180, 28), Size = new Vector2(712, 60), Alignment = BoxContainer.AlignmentMode.End };
        bar.AddThemeConstantOverride("separation", 12);
        AddChild(bar);
        _badge = MakeText(20, new Color(1, 1, 1, 0.75f), HorizontalAlignment.Right);
        _badge.AutowrapMode = TextServer.AutowrapMode.Off;
        _badge.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        bar.AddChild(_badge);
        _pauseButton = UiKit.MakeButton("일시정지", () => Shell.OpenPause(), 110);
        NextButton = UiKit.MakeButton("건너뛰기", OnSkipPressed, 110);
        foreach (Button button in new[] { _pauseButton, NextButton })
        {
            // Space(advance)가 포커스된 버튼을 누르지 않게 한다.
            button.FocusMode = FocusModeEnum.None;
            button.Alignment = HorizontalAlignment.Center;
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            bar.AddChild(button);
        }
    }

    private sealed class ChoiceGroup
    {
        public List<ScriptRow> Options { get; } = new();

        public Dictionary<string, List<ScriptRow>> Branches { get; } = new();
    }
}
