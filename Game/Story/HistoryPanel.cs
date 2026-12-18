using Godot;

namespace WakeUpAizathoth.Game.Story;

public partial class HistoryPanel : ColorRect
{
    private RichTextLabel _log;
    public int Count { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Color = new("080819f9");
        var header = DialoguePanel.Caption(this,new(320,110),new(960,90),38,DialoguePanel.Gold);
        header.Text = "대화 기록";
        DialoguePanel.ActionButton(this, "닫기   Esc", new(1400,100),new(210,68),Hide);
        _log = new RichTextLabel { Position = new(320,230), Size = new(1280,808), ScrollFollowing = true };
        _log.AddThemeFontSizeOverride("normal_font_size",29);
        AddChild(_log);
        Hide();
    }

    public void Append(string speaker,string text)
    {
        if (speaker.Length > 0)
        {
            _log.PushColor(DialoguePanel.Gold);
            _log.AddText(speaker+"    ");
            _log.Pop();
        }
        Count++;
        _log.AddText(text+"\n\n");
    }
}
