using Godot;
using WakeUpAizathoth.Core.Story;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

/// <summary>대사창 및 스토리 화면 공용 컨트롤. 트랙 A UiKit.Dark / StubScreen 디자인 언어로 통일.</summary>
public partial class DialoguePanel : Panel
{
    public static readonly Color Accent = UiKit.Accent;
    public static readonly Color TextLight = new(0.96f, 0.96f, 0.97f);
    public static readonly Color AzathothName = new(0.94f, 0.58f, 0.58f);
    public static readonly Color ProtagonistName = new(0.74f, 0.80f, 0.88f);

    private Label _name, _line, _prompt;
    private double _shown;
    private bool _automatic;
    public bool Revealing => _line.VisibleCharacters >= 0 && _line.VisibleCharacters < _line.Text.Length;

    public static StyleBoxFlat Surface(Color fill, Color edge)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(3);
        box.SetContentMarginAll(14);
        return box;
    }

    public static Label Caption(Control parent, Vector2 at, Vector2 size, int font, Color color)
    {
        var label = new Label { Position = at, Size = size, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", font);
        label.AddThemeColorOverride("font_color", color);
        parent.AddChild(label);
        return label;
    }

    public static Button ActionButton(Control parent, string text, Vector2 at, Vector2 size, System.Action click)
    {
        var button = new Button { Text = text, Position = at, Size = size, FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand };
        button.AddThemeFontSizeOverride("font_size", 24);
        button.AddThemeColorOverride("font_color", UiKit.TextColor);
        button.AddThemeColorOverride("font_hover_color", UiKit.Accent);
        button.AddThemeColorOverride("font_pressed_color", UiKit.Accent);
        button.AddThemeColorOverride("font_disabled_color", new Color(UiKit.MutedText, 0.5f));
        button.AddThemeStyleboxOverride("normal", BarButtonBox(0.62f, false));
        button.AddThemeStyleboxOverride("hover", BarButtonBox(0.82f, true));
        button.AddThemeStyleboxOverride("pressed", BarButtonBox(0.90f, true));
        button.AddThemeStyleboxOverride("disabled", BarButtonBox(0.45f, false));
        button.Connect(BaseButton.SignalName.Pressed, Callable.From(click));
        parent.AddChild(button);
        return button;
    }

    private static StyleBoxFlat BarButtonBox(float alpha, bool accentEdge)
    {
        var box = new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.04f, 0.06f, alpha),
            BorderColor = accentEdge ? UiKit.Accent : UiKit.Hairline,
        };
        box.SetBorderWidthAll(1);
        if (accentEdge) box.BorderWidthLeft = 3;
        box.SetCornerRadiusAll(4);
        box.ContentMarginLeft = 16;
        box.ContentMarginRight = 16;
        box.ContentMarginTop = 6;
        box.ContentMarginBottom = 6;
        return box;
    }

    public override void _Ready()
    {
        Theme = UiKit.Dark;
        // A 시안(StubScreen)의 책상 영역 반투명 먹회색 대사창.
        Position = new(40, 892);
        Size = new(1840, 284);
        MouseFilter = MouseFilterEnum.Ignore;
        var style = new StyleBoxFlat { BgColor = new Color(0.17f, 0.17f, 0.20f, 0.78f), BorderColor = new Color(1, 1, 1, 0.12f) };
        style.SetCornerRadiusAll(6);
        style.SetBorderWidthAll(1);
        AddThemeStyleboxOverride("panel", style);

        _name = Caption(this, new(60, 28), new(700, 48), 30, AzathothName);
        Font bold = UiKit.LoadFont(UiKit.BodyBoldFontPath, 2);
        if (bold != null) _name.AddThemeFontOverride("font", bold);

        _line = Caption(this, new(60, 82), new(1720, 168), 36, TextLight);
        _line.AddThemeConstantOverride("line_spacing", 10);

        _prompt = Caption(this, new(1500, 224), new(290, 40), 24, UiKit.Accent);
        _prompt.HorizontalAlignment = HorizontalAlignment.Right;

        Tween blink = CreateTween().SetLoops();
        blink.TweenProperty(_prompt, "modulate:a", 0.25f, 0.55);
        blink.TweenProperty(_prompt, "modulate:a", 1.0f, 0.55);
    }

    public void Present(DialogueEntry entry, string speaker, bool automatic)
    {
        _automatic = automatic;
        _name.Text = speaker;
        _name.AddThemeColorOverride("font_color", entry.Speaker == "azathoth" ? AzathothName : ProtagonistName);
        _line.Text = entry.Text;
        _line.HorizontalAlignment = entry.Type == "monologue" ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _line.VisibleCharacters = 0;
        _shown = 0;
        UpdatePrompt();
        Show();
    }

    public void Reveal()
    {
        _line.VisibleCharacters = -1;
        UpdatePrompt();
    }

    public void Tick(double seconds, int speed)
    {
        if (!Revealing) return;
        _shown += seconds * speed;
        _line.VisibleCharacters = (int)_shown;
        if (!Revealing) UpdatePrompt();
    }

    private void UpdatePrompt()
    {
        if (_automatic)
        {
            _prompt.Text = "자동 진행";
            _prompt.AddThemeFontSizeOverride("font_size", 20);
            _prompt.AddThemeColorOverride("font_color", UiKit.MutedText);
            _prompt.Visible = true;
            return;
        }

        _prompt.Text = "▼";
        _prompt.AddThemeFontSizeOverride("font_size", 26);
        _prompt.AddThemeColorOverride("font_color", UiKit.Accent);
        _prompt.Visible = !Revealing;
    }
}
