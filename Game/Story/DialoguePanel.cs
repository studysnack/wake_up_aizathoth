using Godot;
using WakeUpAizathoth.Core.Story;

namespace WakeUpAizathoth.Game.Story;

public partial class DialoguePanel : Panel
{
    public static readonly Color Gold = new("f5cf91");
    private Label _name, _line, _prompt;
    private double _shown;
    public bool Revealing => _line.VisibleCharacters >= 0 && _line.VisibleCharacters < _line.Text.Length;

    public static StyleBoxFlat Surface(Color fill, Color edge)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
        box.SetBorderWidthAll(2);
        box.SetCornerRadiusAll(14);
        box.SetContentMarginAll(14);
        return box;
    }

    public static Label Caption(Control parent, Vector2 at, Vector2 size, int font, Color color)
    {
        var label = new Label { Position = at, Size = size, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", font);
        label.AddThemeColorOverride("font_color",color);
        parent.AddChild(label);
        return label;
    }

    public static Button ActionButton(Control parent, string text, Vector2 at, Vector2 size, System.Action click)
    {
        var button = new Button { Text = text, Position = at, Size = size, FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand };
        button.AddThemeFontSizeOverride("font_size", 28);
        button.AddThemeColorOverride("font_color", new Color("fff7ee"));
        button.AddThemeStyleboxOverride("normal", Surface(new("1a1932f5"), new("625875")));
        button.AddThemeStyleboxOverride("hover", Surface(new("3c3154"), Gold));
        button.AddThemeStyleboxOverride("pressed", Surface(new("554269"), Gold));
        button.Connect(BaseButton.SignalName.Pressed, Callable.From(click));
        parent.AddChild(button);
        return button;
    }

    public override void _Ready()
    {
        Position = new(214, 894);
        Size = new(1492, 252);
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Surface(new("252732dc"),new("928e99")));
        _name = Caption(this,new(64,26),new(660,50),28,Gold);
        _line = Caption(this,new(64,84),new(1364,122),35,new("fff7ed"));
        _prompt = Caption(this,new(1110,196),new(320,44),21,new("c1bad8"));
        _prompt.HorizontalAlignment = HorizontalAlignment.Right;
    }

    public void Present(DialogueEntry entry, string speaker, bool automatic)
    {
        _name.Text = speaker;
        _line.Text = entry.Text;
        _line.HorizontalAlignment = entry.Type == "monologue" ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _line.VisibleCharacters = 0;
        _shown = 0;
        _prompt.Text = automatic ? "자동 진행" : "클릭  /  Space    ▸";
        Show();
    }

    public void Reveal() => _line.VisibleCharacters = -1;
    public void Tick(double seconds, int speed)
    {
        if (!Revealing) return;
        _shown += seconds * speed;
        _line.VisibleCharacters = (int)_shown;
    }
}
