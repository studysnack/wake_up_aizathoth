using System.Collections.Generic;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 메인 페이지 (Scenes/Title/Title.tscn, 장면 T0·T1, 기획서 §4.1·§4.2, ARCHITECTURE §10.2·§10.3).
/// 외부 에셋은 고정 경로에서 런타임에 불러오고, 없으면 플레이스홀더를 쓴다(에셋 슬롯 원칙).
/// 세로 메뉴는 왼쪽에 두어 중앙의 아자토스와 악기를 가리지 않는다.
/// </summary>
public partial class TitleScreen : ScreenBase
{
    public const string BackgroundPath = "res://Art/Final/Backgrounds/title_bg.png";
    public const string RigPath = "res://Scenes/Characters/AzathothRig.tscn";

    /// <summary>게임 제목 = 폴더 이름에서 _를 공백으로 바꾼 것 (AGENTS.md §1, HANDOFF D-27).</summary>
    public const string GameTitle = "wake up aizathoth";

    // 리그 래퍼(트랙 B, CharacterRig)의 공개 API 이름. 타입이 다른 트랙에 있으므로 이름으로 호출한다.
    private static readonly StringName RigPlay = "Play";
    private static readonly StringName RigHasState = "HasState";

    private static readonly Dictionary<string, string> PuzzleTitles = new()
    {
        ["P01"] = "종지기들의 귀가",
        ["P02"] = "가면무도회의 마지막 곡",
        ["P03"] = "눈을 감은 관객",
        ["P04"] = "악보 끝의 나방",
    };

    private static readonly Dictionary<string, string> MetricNames = new()
    {
        ["calls"] = "호출",
        ["swaps"] = "교환",
        ["misses"] = "실수",
        ["moves"] = "이동",
    };

    private readonly Dictionary<string, Button> _practiceButtons = new();
    private TextureRect _background;
    private Control _characterSlot;
    private VBoxContainer _menu;
    private VBoxContainer _practiceList;
    private Node _rig;
    private TitleCharacterPlaceholder _placeholder;
    private string _sceneId = StoryOrder.TitleAsleep;

    public Button StartButton { get; private set; }

    public Button ContinueButton { get; private set; }

    public Button PracticeButton { get; private set; }

    public Button SettingsButton { get; private set; }

    public Button CreditsButton { get; private set; }

    public Button QuitButton { get; private set; }

    public bool IsPracticeListOpen => _practiceList.Visible;

    public Button GetPracticeButton(string stageId) => _practiceButtons.TryGetValue(stageId, out Button button) ? button : null;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _background = GetNode<TextureRect>("TitleBackground");
        _characterSlot = GetNode<Control>("CharacterSlot");
        _menu = GetNode<VBoxContainer>("Menu");
        _practiceList = GetNode<VBoxContainer>("PracticeList");
        SetupBackground();
        SetupCharacter();
        BuildMenu();
        BuildPracticeList();
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        _sceneId = sceneId;
        bool awake = sceneId == StoryOrder.TitleAwake;
        PlayCharacter(awake ? "awake_gaze" : "sleep_idle", awake);
        RefreshMenu();
        ShowPracticeList(mode == RouteMode.Practice && Shell.State.CanPractice);
    }

    private void SetupBackground()
    {
        _background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _background.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        _background.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        _background.MouseFilter = MouseFilterEnum.Ignore;
        if (ResourceLoader.Exists(BackgroundPath))
        {
            _background.Texture = GD.Load<Texture2D>(BackgroundPath);
            return;
        }

        var gradient = new Gradient();
        gradient.SetColor(0, new Color(0.03f, 0.04f, 0.12f));
        gradient.SetColor(1, new Color(0.10f, 0.08f, 0.26f));
        _background.Texture = new GradientTexture2D
        {
            Gradient = gradient,
            FillFrom = new Vector2(0, 0),
            FillTo = new Vector2(0, 1),
            Width = 64,
            Height = 64,
        };
        Label label = UiKit.MakeLabel("BACKGROUND", 18, UiKit.MutedText);
        label.AutowrapMode = TextServer.AutowrapMode.Off;
        label.Position = new Vector2(1680, 1140);
        _background.AddChild(label);
    }

    private void SetupCharacter()
    {
        _characterSlot.MouseFilter = MouseFilterEnum.Ignore;
        if (ResourceLoader.Exists(RigPath))
        {
            _rig = GD.Load<PackedScene>(RigPath).Instantiate();
            _characterSlot.AddChild(_rig);
            if (_rig is Node2D rig2D)
            {
                rig2D.Position = _characterSlot.Size / 2.0f;
            }

            return;
        }

        _placeholder = new TitleCharacterPlaceholder();
        _characterSlot.AddChild(_placeholder);
        _placeholder.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void PlayCharacter(string state, bool awake)
    {
        if (_placeholder != null)
        {
            _placeholder.Awake = awake;
            return;
        }

        if (_rig != null && _rig.HasMethod(RigPlay))
        {
            bool known = !_rig.HasMethod(RigHasState) || _rig.Call(RigHasState, state).AsBool();
            if (known)
            {
                _rig.Call(RigPlay, state);
            }
            else
            {
                GD.PushWarning($"TITLE rig has no state '{state}'");
            }
        }
    }

    private void BuildMenu()
    {
        _menu.AddThemeConstantOverride("separation", (int)UiKit.Px(10));
        Label title = UiKit.MakeLabel(GameTitle, 40);
        title.AutowrapMode = TextServer.AutowrapMode.Off;
        _menu.AddChild(title);
        _menu.AddChild(new Control { CustomMinimumSize = UiKit.Px(0, 24) });
        StartButton = AddMenuButton("게임 시작", OnStartPressed);
        ContinueButton = AddMenuButton("이어하기", () => Shell.Router.Continue());
        PracticeButton = AddMenuButton("퍼즐 다시 보기", () => ShowPracticeList(true));
        SettingsButton = AddMenuButton("설정", () => Shell.OpenSettings());
        CreditsButton = AddMenuButton("제작진", () => Shell.OpenCredits());
        QuitButton = AddMenuButton("종료", OnQuitPressed);
    }

    private Button AddMenuButton(string text, System.Action onPressed)
    {
        Button button = UiKit.MakeButton(text, onPressed);
        _menu.AddChild(button);
        return button;
    }

    private void BuildPracticeList()
    {
        _practiceList.AddThemeConstantOverride("separation", (int)UiKit.Px(10));
        _practiceList.AddChild(UiKit.MakeLabel("퍼즐 다시 보기", 32));
        _practiceList.AddChild(UiKit.MakeLabel("입장 당시의 편성으로 다시 풉니다. 스토리 진행은 바뀌지 않습니다.", 16, UiKit.MutedText));
        foreach (string id in StoryOrder.Puzzles)
        {
            string stageId = id;
            Button button = UiKit.MakeButton("", () => Shell.Router.GoTo(stageId, RouteMode.Practice), 420);
            _practiceButtons[stageId] = button;
            _practiceList.AddChild(button);
        }

        _practiceList.AddChild(UiKit.MakeButton("뒤로", () => ShowPracticeList(false), 420));
        _practiceList.Visible = false;
    }

    private void RefreshMenu()
    {
        GameState state = Shell.State;
        ContinueButton.Visible = state.HasContinue;
        PracticeButton.Visible = state.CanPractice;
        QuitButton.Visible = OS.GetName() != "Web";
        foreach (KeyValuePair<string, Button> pair in _practiceButtons)
        {
            StageModel stage = state.Manifest.FindStage(pair.Key);
            int? best = stage == null ? null : state.Records.GetBest(pair.Key, stage.Metric);
            string metric = stage != null && MetricNames.TryGetValue(stage.Metric, out string name) ? name : "기록";
            string record = best.HasValue ? $"최고 기록: {metric} {best.Value}회" : "최고 기록: —";
            pair.Value.Text = $"{pair.Key} · {PuzzleTitles[pair.Key]}   {record}";
        }
    }

    private void ShowPracticeList(bool show)
    {
        _practiceList.Visible = show;
        _menu.Visible = !show;
        UiKit.FocusFirstButton(show ? _practiceList : _menu);
    }

    private void OnStartPressed()
    {
        if (Shell.State.HasContinue)
        {
            Shell.Confirm("진행 중인 기록이 있습니다. 처음부터 새로 시작할까요?", "새로 시작", "취소", () => Shell.Router.StartNewGame());
            return;
        }

        Shell.Router.StartNewGame();
    }

    private void OnQuitPressed()
    {
        Shell.Confirm("게임을 종료할까요?", "종료", "취소", () => GetTree().Quit());
    }
}
