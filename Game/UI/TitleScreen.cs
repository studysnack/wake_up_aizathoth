using System.Collections.Generic;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 메인 페이지 (Scenes/Title/Title.tscn, 장면 T0·T1, 기획서 §4.1·§4.2, ARCHITECTURE §10.2·§10.3).
/// 외부 에셋은 고정 경로에서 런타임에 불러오고, 없으면 플레이스홀더를 쓴다(에셋 슬롯 원칙).
/// 배치(HANDOFF D-A12, 디자이너 확인 2026-12-19): 캐릭터 왼쪽, 오른쪽 한 세로축에 로고(세리프) → 빨간 짧은 선 → 메뉴.
/// 시안의 손글씨는 따라 하지 않고 분위기(잠든 신·자장가·흑백 + 빨간 포인트)에 맞는 Cormorant 글꼴을 쓴다.
/// 메뉴가 캐릭터를 가리지 않는다(기획서 §4).
/// </summary>
public partial class TitleScreen : ScreenBase
{
    public const string BackgroundPath = "res://Art/Final/Backgrounds/title_bg.png";
    public const string RigPath = "res://Scenes/Characters/AzathothRig.tscn";

    /// <summary>로고 이미지를 따로 받으면 이 경로에 둔다(투명 PNG). 없으면 글꼴로 그린다.</summary>
    public const string LogoPath = "res://Art/Final/Backgrounds/title_logo.png";
    public const string LogoItalicFontPath = UiKit.ItalicFontPath;
    public const string LogoCapsFontPath = UiKit.CapsLightFontPath;
    public const string MenuFontPath = UiKit.CapsFontPath;

    /// <summary>로고 두 줄. 창 제목·제작진은 GameTitle("wake up aizathoth").</summary>
    public const string LogoTop = "wake up";
    public const string LogoBottom = "AIZATHOTH";

    private const int MenuFontSize = 44;
    private static readonly Color Ink = new(0.07f, 0.07f, 0.09f);
    private static readonly Color Accent = new(0.62f, 0.07f, 0.08f);

    /// <summary>게임 제목 = 폴더 이름에서 _를 공백으로 바꾼 것 (AGENTS.md §1, HANDOFF D-27).</summary>
    public const string GameTitle = "wake up aizathoth";

    // 리그 래퍼(트랙 B, CharacterRig)의 공개 API 이름. 타입이 다른 트랙에 있으므로 이름으로 호출한다.
    private static readonly StringName RigPlay = "Play";
    private static readonly StringName RigHasState = "HasState";

    public static readonly IReadOnlyDictionary<string, string> PuzzleTitles = new Dictionary<string, string>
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
    private Control _logo;
    private VBoxContainer _menu;
    private PanelContainer _practicePanel;
    private VBoxContainer _practiceList;
    private Font _menuFont;
    private Node _rig;
    private TitleCharacterPlaceholder _placeholder;
    private string _sceneId = StoryOrder.TitleAsleep;

    public Button StartButton { get; private set; }

    public Button ContinueButton { get; private set; }

    public Button PracticeButton { get; private set; }

    public Button SettingsButton { get; private set; }

    public Button CreditsButton { get; private set; }

    public Button QuitButton { get; private set; }

    public bool IsPracticeListOpen => _practicePanel.Visible;

    public Button GetPracticeButton(string stageId) => _practiceButtons.TryGetValue(stageId, out Button button) ? button : null;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _background = GetNode<TextureRect>("TitleBackground");
        _characterSlot = GetNode<Control>("CharacterSlot");
        _logo = GetNode<Control>("Logo");
        _menu = GetNode<VBoxContainer>("Menu");
        _practicePanel = GetNode<PanelContainer>("PracticePanel");
        _practiceList = GetNode<VBoxContainer>("PracticePanel/PracticeList");
        _menuFont = UiKit.LoadFont(MenuFontPath, 8);
        SetupBackground();
        SetupCharacter();
        SetupLogo();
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

        // 시안의 흰 바탕에 맞춘 임시 배경(흰색 → 옅은 회색).
        var gradient = new Gradient();
        gradient.SetColor(0, new Color(1.0f, 1.0f, 1.0f));
        gradient.SetColor(1, new Color(0.88f, 0.88f, 0.90f));
        _background.Texture = new GradientTexture2D
        {
            Gradient = gradient,
            FillFrom = new Vector2(0, 0),
            FillTo = new Vector2(0, 1),
            Width = 64,
            Height = 64,
        };
        Label label = UiKit.MakeLabel("BACKGROUND", 18, new Color(0.55f, 0.55f, 0.58f));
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

    private void SetupLogo()
    {
        _logo.MouseFilter = MouseFilterEnum.Ignore;
        if (ResourceLoader.Exists(LogoPath))
        {
            var image = new TextureRect
            {
                Texture = GD.Load<Texture2D>(LogoPath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            _logo.AddChild(image);
            image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            return;
        }

        // 로고 이미지가 없으면 글꼴로: 작은 이탤릭 "wake up"(빨강) 위에 자간 넓은 "AIZATHOTH", 아래 빨간 짧은 선.
        _logo.AddChild(MakeLogoLine(LogoTop, UiKit.LoadFont(LogoItalicFontPath, 0), 72, Accent, new Vector2(6, 0)));
        _logo.AddChild(MakeLogoLine(LogoBottom, UiKit.LoadFont(LogoCapsFontPath, 6), 118, Ink, new Vector2(0, 66)));
        var rule = new ColorRect { Color = Accent, Position = new Vector2(8, 236), Size = new Vector2(150, 2), MouseFilter = MouseFilterEnum.Ignore };
        _logo.AddChild(rule);
    }

    /// <summary>글꼴을 불러와 자간(spacing)을 더한다. 파일이 없으면 null(기본 글꼴).</summary>
    private static Label MakeLogoLine(string text, Font font, int size, Color color, Vector2 position)
    {
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.Off,
            Position = position,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (font != null)
        {
            label.AddThemeFontOverride("font", font);
        }

        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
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
        // 메뉴 글자는 영어 6개(사용자 결정 2026-12-19). 조건에 맞는 항목만 보인다.
        _menu.AddThemeConstantOverride("separation", 6);
        StartButton = AddMenuButton("START", OnStartPressed);
        ContinueButton = AddMenuButton("LOAD", () => Shell.Router.Continue());
        PracticeButton = AddMenuButton("PUZZLES", () => ShowPracticeList(true));
        SettingsButton = AddMenuButton("SETTING", () => Shell.OpenSettings());
        CreditsButton = AddMenuButton("CREDITS", () => Shell.OpenCredits());
        QuitButton = AddMenuButton("EXIT", OnQuitPressed);
    }

    private Button AddMenuButton(string text, System.Action onPressed)
    {
        // 상자 없는 글자 메뉴. 고른 항목(키보드 포커스, 마우스를 올리면 포커스)만 빨간색 + 왼쪽 가는 선.
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 18);
        var marker = new ColorRect
        {
            Color = Accent,
            CustomMinimumSize = new Vector2(34, 2),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = Colors.Transparent,
        };
        var button = new Button
        {
            Text = text,
            FocusMode = FocusModeEnum.All,
            Alignment = HorizontalAlignment.Left,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
            MouseDefaultCursorShape = CursorShape.PointingHand,
        };
        var empty = new StyleBoxEmpty();
        foreach (string style in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" })
        {
            button.AddThemeStyleboxOverride(style, empty);
        }

        if (_menuFont != null)
        {
            button.AddThemeFontOverride("font", _menuFont);
        }

        button.AddThemeFontSizeOverride("font_size", MenuFontSize);
        button.AddThemeColorOverride("font_color", Ink);
        button.AddThemeColorOverride("font_hover_color", Accent);
        button.AddThemeColorOverride("font_focus_color", Accent);
        button.AddThemeColorOverride("font_pressed_color", Accent.Darkened(0.3f));
        button.AddThemeColorOverride("font_hover_pressed_color", Accent.Darkened(0.3f));
        button.Connect(BaseButton.SignalName.Pressed, Callable.From(onPressed));
        button.Connect(Control.SignalName.MouseEntered, Callable.From(() => button.GrabFocus()));
        button.Connect(Control.SignalName.FocusEntered, Callable.From(() => marker.Modulate = Colors.White));
        button.Connect(Control.SignalName.FocusExited, Callable.From(() => marker.Modulate = Colors.Transparent));

        row.AddChild(marker);
        row.AddChild(button);
        _menu.AddChild(row);
        return button;
    }

    private static void SetEntryVisible(Button button, bool visible)
    {
        button.Visible = visible;
        if (button.GetParent() is Control row)
        {
            row.Visible = visible;
        }
    }

    private void BuildPracticeList()
    {
        // 시작 화면 위에서는 어두운 카드 대신 같은 먹색 글자로(밝은 테마). 로고 자리를 대신 차지한다.
        _practicePanel.Theme = UiKit.Light;
        _practicePanel.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        _practiceList.AddThemeConstantOverride("separation", (int)UiKit.Px(4));
        _practiceList.AddChild(UiKit.MakeHeading("퍼즐 다시 보기", "PUZZLES", light: true));
        _practiceList.AddChild(UiKit.MakeLabel("입장 당시의 편성으로 다시 풉니다.\n스토리 진행은 바뀌지 않습니다.", 16, UiKit.InkMuted));
        _practiceList.AddChild(UiKit.Spacer(10));
        foreach (string id in StoryOrder.Puzzles)
        {
            string stageId = id;
            Button button = UiKit.MakeButton("", () => Shell.Router.GoTo(stageId, RouteMode.Practice), 420);
            _practiceButtons[stageId] = button;
            _practiceList.AddChild(button);
        }

        _practiceList.AddChild(UiKit.Spacer(10));
        _practiceList.AddChild(UiKit.Divider(light: true));
        _practiceList.AddChild(UiKit.Spacer(4));
        _practiceList.AddChild(UiKit.MakeButton("뒤로", () => ShowPracticeList(false), 420));
        _practicePanel.Visible = false;
    }

    private void RefreshMenu()
    {
        GameState state = Shell.State;
        SetEntryVisible(ContinueButton, state.HasContinue);
        SetEntryVisible(PracticeButton, state.CanPractice);
        SetEntryVisible(QuitButton, OS.GetName() != "Web");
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
        _practicePanel.Visible = show;
        _menu.Visible = !show;
        _logo.Visible = !show;
        UiKit.FadeIn(show ? _practicePanel : _menu, 0.18f);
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
