using Godot;
using System;
using WakeUpAizathoth.Core.Story;

namespace WakeUpAizathoth.Game.Story;

public partial class ChoiceList : VBoxContainer
{
    public override void _Ready()
    {
        Position = new(66, 541);
        Size = new(831, 0);
        AddThemeConstantOverride("separation", 12);
    }

    public void Present(StoryCursor cursor, Action<int> choose)
    {
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }
        foreach (var option in cursor.Current.Options)
        {
            var button = DialoguePanel.ActionButton(this, $"  {option.Key}      {option.Text}", Vector2.Zero,
                new(831,86), () => choose(option.Key));
            button.Alignment = HorizontalAlignment.Left;
            button.CustomMinimumSize = new(831,86);
            if (cursor.IsOptionRead(option.Id))
                button.AddThemeColorOverride("font_color",new Color("aca2bf"));
        }
        Show();
    }
}
