using Godot;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

/// <summary>대화 기록 오버레이. 트랙 A UiKit.Dark 오버레이 패널 디자인으로 통일.</summary>
public partial class HistoryPanel : ColorRect
{
    private RichTextLabel _log;
    public int Count { get; private set; }

    public override void _Ready()
    {
        Theme = UiKit.Dark;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Color = UiKit.DimColor;
        MouseFilter = MouseFilterEnum.Stop;

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(1240, 920) };
        panel.AddThemeStyleboxOverride("panel", UiKit.PanelStyle());
        center.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", (int)UiKit.Px(6));
        panel.AddChild(column);

        column.AddChild(UiKit.MakeHeading("대화 기록", "HISTORY"));

        _log = new RichTextLabel
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            ScrollFollowing = true,
        };
        _log.AddThemeFontSizeOverride("normal_font_size", 26);
        _log.AddThemeColorOverride("default_color", DialoguePanel.TextLight);
        column.AddChild(_log);

        column.AddChild(UiKit.Spacer(8));
        column.AddChild(UiKit.Divider());
        column.AddChild(UiKit.Spacer(4));
        Button close = UiKit.MakeButton("닫기", Hide);
        close.FocusMode = FocusModeEnum.None;
        column.AddChild(close);
        column.AddChild(UiKit.Spacer(4));
        column.AddChild(UiKit.MakeLabel("Esc  닫기", 14, UiKit.MutedText));
        Hide();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            AcceptEvent();
            Hide();
        }
    }

    public void Append(string speaker, string text)
    {
        if (speaker.Length > 0)
        {
            Color color = speaker == "아이자토스" ? DialoguePanel.AzathothName : DialoguePanel.ProtagonistName;
            _log.PushColor(color);
            _log.AddText(speaker + "   ");
            _log.Pop();
        }
        Count++;
        _log.AddText(text + "\n\n");
    }
}
