using System.Collections.Generic;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 메인 페이지 (Scenes/Title/Title.tscn, 장면 T0·T1, 기획서 §4.1·§4.2, ARCHITECTURE §10.2·§10.3).
/// 외부 에셋은 고정 경로에서 런타임에 불러오고, 없으면 플레이스홀더를 쓴다(에셋 슬롯 원칙).
/// 배치는 사용자 시작 화면 시안(2026-12-19, HANDOFF D-A12): 캐릭터 왼쪽, 손글씨 로고 오른쪽 위,
/// 손글씨 세로 메뉴 오른쪽 아래(지그재그). 메뉴가 캐릭터를 가리지 않는다(기획서 §4).
/// </summary>
public partial class TitleScreen : ScreenBase
{
    public const string BackgroundPath = "res://Art/Final/Backgrounds/title_bg.png";
    public const string RigPath = "res://Scenes/Characters/AzathothRig.tscn";

    /// <summary>사용자가 손글씨 로고 이미지를 주면 이 경로에 둔다(투명 PNG). 없으면 글꼴로 그린다.</summary>
    public const string LogoPath = "res://Art/Final/Backgrounds/title_logo.png";
    public const string LogoFontPath = "res://Scenes/Title/Fonts/PermanentMarker-Regular.ttf";
    public const string MenuFontPath = "res://Scenes/Title/Fonts/NanumPenScript-Regular.ttf";

    private const int MenuFontSize = 64;
    private const int LogoOutline = 30;

    // 시안처럼 메뉴 줄마다 들여쓰기를 달리한다(보이는 항목 순서대로 반복).
    private static readonly float[] MenuIndents = { 60.0f, 240.0f, 0.0f, 180.0f, 30.0f, 210.0f };
    private static readonly Color Ink = new(0.06f, 0.06f, 0.07f);
    private static readonly Color LogoRed = new(0.86f, 0.02f, 0.02f);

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
    private readonly List<MarginContainer> _menuSlots = new();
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
        _menuFont = ResourceLoader.Exists(MenuFontPath) ? GD.Load<Font>(MenuFontPath) : null;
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

        // 로고 이미지가 없으면 글꼴로 그린다: 검은 마커 글씨 + 빨간 외곽선, 두 줄("wake up" / "aizathoth").
        Font font = ResourceLoader.Exists(LogoFontPath) ? GD.Load<Font>(LogoFontPath) : null;
        int split = GameTitle.LastIndexOf(' ');
        string upper = split > 0 ? GameTitle[..split] : GameTitle;
        string lower = split > 0 ? GameTitle[(split + 1)..] : string.Empty;
        _logo.AddChild(MakeLogoLine(upper, font, 120, new Vector2(330, 10), -0.06f));
        if (lower.Length > 0)
        {
            _logo.AddChild(MakeLogoLine(lower, font, 210, new Vector2(10, 170), -0.03f));
        }
    }

    private static Label MakeLogoLine(string text, Font font, int size, Vector2 position, float rotation)
    {
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.Off,
            Position = position,
            Rotation = rotation,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (font != null)
        {
            label.AddThemeFontOverride("font", font);
        }

        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", Ink);
        label.AddThemeColorOverride("font_outline_color", LogoRed);
        label.AddThemeConstantOverride("outline_size", LogoOutline);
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
        _menu.AddThemeConstantOverride("separation", -6);
        StartButton = AddMenuButton("START", OnStartPressed);
        ContinueButton = AddMenuButton("LOAD", () => Shell.Router.Continue());
        PracticeButton = AddMenuButton("PUZZLES", () => ShowPracticeList(true));
        SettingsButton = AddMenuButton("SETTING", () => Shell.OpenSettings());
        CreditsButton = AddMenuButton("CREDITS", () => Shell.OpenCredits());
        QuitButton = AddMenuButton("EXIT", OnQuitPressed);
    }

    private Button AddMenuButton(string text, System.Action onPressed)
    {
        // 시안의 손글씨 메뉴: 상자 없이 글자만, 마우스를 올리거나 키보드로 고르면 로고와 같은 빨간색.
        var button = new Button
        {
            Text = "> " + text,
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
        button.AddThemeColorOverride("font_hover_color", LogoRed);
        button.AddThemeColorOverride("font_focus_color", LogoRed);
        button.AddThemeColorOverride("font_pressed_color", LogoRed.Darkened(0.3f));
        button.AddThemeColorOverride("font_hover_pressed_color", LogoRed.Darkened(0.3f));
        button.Connect(BaseButton.SignalName.Pressed, Callable.From(onPressed));

        var slot = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        slot.AddChild(button);
        _menu.AddChild(slot);
        _menuSlots.Add(slot);
        return button;
    }

    private static void SetEntryVisible(Button button, bool visible)
    {
        button.Visible = visible;
        if (button.GetParent() is Control slot)
        {
            slot.Visible = visible;
        }
    }

    private void ArrangeMenu()
    {
        int index = 0;
        foreach (MarginContainer slot in _menuSlots)
        {
            if (!slot.Visible)
            {
                continue;
            }

            slot.AddThemeConstantOverride("margin_left", (int)MenuIndents[index % MenuIndents.Length]);
            index++;
        }
    }

    private void BuildPracticeList()
    {
        _practicePanel.AddThemeStyleboxOverride("panel", UiKit.PanelStyle());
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
        _practicePanel.Visible = false;
    }

    private void RefreshMenu()
    {
        GameState state = Shell.State;
        SetEntryVisible(ContinueButton, state.HasContinue);
        SetEntryVisible(PracticeButton, state.CanPractice);
        SetEntryVisible(QuitButton, OS.GetName() != "Web");
        ArrangeMenu();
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
