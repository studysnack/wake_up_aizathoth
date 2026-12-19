using Godot;
using WakeUpAizathoth.Core.Story;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

/// <summary>
/// 대사창·컷신 중앙 독백·오른쪽 위 단일 반투명 띠.
/// 트랙 A StubScreen / UiKit.Dark 디자인 그대로 구현한다(D-B06).
/// </summary>
public partial class DialoguePanel : Control
{
    public static readonly Color Accent = UiKit.Accent;
    public static readonly Color TextLight = new(0.96f, 0.96f, 0.97f);
    public static readonly Color DirectionGray = new(0.66f, 0.66f, 0.70f);
    public static readonly Color AzathothName = new(0.94f, 0.58f, 0.58f);
    public static readonly Color ProtagonistName = new(0.74f, 0.80f, 0.88f);

    private PanelContainer _dialogBox;
    private Label _name, _line, _nextMark;
    private Label _openingDirection, _openingText, _openingHint;
    private Label _activeLabel;
    private double _shown;
    private bool _automatic;

    public bool Revealing => _activeLabel != null && _activeLabel.VisibleCharacters >= 0 && _activeLabel.VisibleCharacters < _activeLabel.Text.Length;

    /// <summary>트랙 A StubScreen.BuildTopRight와 동일한 오른쪽 위 단일 반투명 어두운 띠.</summary>
    public static (PanelContainer Strip, HBoxContainer Bar) CreateTopRightStrip(Control parent)
    {
        var strip = new PanelContainer
        {
            AnchorLeft = 1,
            AnchorRight = 1,
            OffsetLeft = -28,
            OffsetRight = -28,
            OffsetTop = 24,
            GrowHorizontal = GrowDirection.Begin,
        };
        var stripStyle = new StyleBoxFlat { BgColor = new Color(0.04f, 0.04f, 0.06f, 0.55f) };
        stripStyle.SetCornerRadiusAll(4);
        stripStyle.ContentMarginLeft = 6;
        stripStyle.ContentMarginRight = 6;
        stripStyle.ContentMarginTop = 4;
        stripStyle.ContentMarginBottom = 4;
        strip.AddThemeStyleboxOverride("panel", stripStyle);
        parent.AddChild(strip);

        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 4);
        strip.AddChild(bar);
        return (strip, bar);
    }

    /// <summary>트랙 A StubScreen 상단 띠용 상자 없는 글자 버튼(26px, FocusMode=None).</summary>
    public static Button AddStripButton(HBoxContainer bar, string text, System.Action click)
    {
        Button button = UiKit.MakeButton(text, click, 0);
        button.FocusMode = FocusModeEnum.None;
        button.Alignment = HorizontalAlignment.Center;
        button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        button.AddThemeFontSizeOverride("font_size", 26);
        bar.AddChild(button);
        return button;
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

    public override void _Ready()
    {
        Theme = UiKit.Dark;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        // 1) 트랙 A StubScreen.BuildOpening: 검은 화면 위 중앙 연출 지시 + 큰 독백 + 하단 힌트.
        _openingDirection = MakeText(26, DirectionGray, HorizontalAlignment.Center);
        ApplySubtitleShadow(_openingDirection);
        _openingDirection.Visible = false;
        AddChild(_openingDirection);

        _openingText = MakeText(44, TextLight, HorizontalAlignment.Center);
        ApplySubtitleShadow(_openingText);
        _openingText.Visible = false;
        AddChild(_openingText);

        _openingHint = MakeText(20, new Color(0.45f, 0.45f, 0.50f), HorizontalAlignment.Center);
        _openingHint.Text = "자동 진행 · 클릭 / Space: 다음 · Esc: 일시정지";
        _openingHint.Size = new Vector2(1400, 40);
        _openingHint.Visible = false;
        AddChild(_openingHint);
        SetOpeningVisualMode(false);

        // 2) 트랙 A StubScreen.BuildDialogBox: 책상 영역 반투명 먹회색 대사창 + 빨간 ▼ 깜빡임.
        _dialogBox = new PanelContainer
        {
            Position = new Vector2(40, 892),
            Size = new Vector2(1840, 284),
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = new StyleBoxFlat { BgColor = new Color(0.17f, 0.17f, 0.20f, 0.74f) };
        style.SetCornerRadiusAll(6);
        style.SetBorderWidthAll(1);
        style.BorderColor = new Color(1, 1, 1, 0.12f);
        style.ContentMarginLeft = 60;
        style.ContentMarginRight = 60;
        style.ContentMarginTop = 30;
        style.ContentMarginBottom = 30;
        _dialogBox.AddThemeStyleboxOverride("panel", style);
        AddChild(_dialogBox);

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 12);
        _dialogBox.AddChild(column);

        _name = MakeText(30, AzathothName, HorizontalAlignment.Left);
        Font bold = UiKit.LoadFont(UiKit.BodyBoldFontPath, 2);
        if (bold != null) _name.AddThemeFontOverride("font", bold);
        _line = MakeText(36, TextLight, HorizontalAlignment.Left);
        _line.AddThemeConstantOverride("line_spacing", 10);
        _line.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(_name);
        column.AddChild(_line);

        _nextMark = MakeText(26, UiKit.Accent, HorizontalAlignment.Right);
        _nextMark.Text = "▼";
        _nextMark.AutowrapMode = TextServer.AutowrapMode.Off;
        _nextMark.Position = new Vector2(1808, 1122);
        _nextMark.Visible = false;
        AddChild(_nextMark);

        Tween blink = CreateTween().SetLoops();
        blink.TweenProperty(_nextMark, "modulate:a", 0.25f, 0.55);
        blink.TweenProperty(_nextMark, "modulate:a", 1.0f, 0.55);
    }

    public void Present(DialogueEntry entry, string speaker, bool automatic)
    {
        _automatic = automatic;
        _openingDirection.Visible = false;
        _openingText.Visible = false;
        _openingHint.Visible = false;

        _dialogBox.Visible = true;
        _name.Text = speaker;
        _name.AddThemeColorOverride("font_color", entry.Speaker == "azathoth" ? AzathothName : ProtagonistName);
        _line.Text = entry.Text;
        _line.HorizontalAlignment = entry.Type == "monologue" ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _line.VisibleCharacters = 0;
        _activeLabel = _line;
        _shown = 0;
        UpdateNextMark();
        Show();
    }

    public void PresentOpening(DialogueEntry entry)
    {
        _automatic = true;
        _dialogBox.Visible = false;
        _nextMark.Visible = false;
        _openingDirection.Visible = true;
        _openingText.Visible = true;
        _openingHint.Visible = true;

        if (entry.Type == "direction")
        {
            _openingDirection.Text = entry.Text;
            _openingText.Text = string.Empty;
            _activeLabel = null;
        }
        else
        {
            _openingText.Text = entry.Text;
            _openingText.VisibleCharacters = 0;
            _activeLabel = _openingText;
            _shown = 0;
        }
        Show();
    }

    public void ClearOpening()
    {
        _openingDirection.Text = string.Empty;
        _openingText.Text = string.Empty;
        _activeLabel = null;
    }

    /// <summary>컷신 일러스트가 떠 있을 때는 자막을 하단 시네마 영역으로 내려 그림을 가리지 않는다.</summary>
    public void SetOpeningVisualMode(bool hasIllustration)
    {
        if (_openingDirection == null || _openingText == null || _openingHint == null) return;
        if (hasIllustration)
        {
            _openingDirection.Position = new Vector2(220, 858);
            _openingDirection.Size = new Vector2(1480, 76);
            _openingDirection.AddThemeFontSizeOverride("font_size", 24);
            _openingText.Position = new Vector2(220, 942);
            _openingText.Size = new Vector2(1480, 140);
            _openingText.AddThemeFontSizeOverride("font_size", 40);
            _openingHint.Position = new Vector2(260, 1134);
        }
        else
        {
            _openingDirection.Position = new Vector2(260, 220);
            _openingDirection.Size = new Vector2(1400, 200);
            _openingDirection.AddThemeFontSizeOverride("font_size", 26);
            _openingText.Position = new Vector2(260, 520);
            _openingText.Size = new Vector2(1400, 200);
            _openingText.AddThemeFontSizeOverride("font_size", 44);
            _openingHint.Position = new Vector2(260, 1120);
        }
    }

    private static void ApplySubtitleShadow(Label label)
    {
        label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.85f));
        label.AddThemeConstantOverride("shadow_offset_x", 0);
        label.AddThemeConstantOverride("shadow_offset_y", 2);
        label.AddThemeConstantOverride("shadow_outline_size", 4);
    }

    public void Reveal()
    {
        if (_activeLabel != null) _activeLabel.VisibleCharacters = -1;
        UpdateNextMark();
    }

    public void Tick(double seconds, int speed)
    {
        if (!Revealing) return;
        _shown += seconds * speed;
        _activeLabel.VisibleCharacters = (int)_shown;
        if (!Revealing) UpdateNextMark();
    }

    private void UpdateNextMark()
    {
        _nextMark.Visible = _dialogBox.Visible && !_automatic && !Revealing;
    }
}
