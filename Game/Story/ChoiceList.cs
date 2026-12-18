using Godot;
using System;
using WakeUpAizathoth.Core.Story;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

/// <summary>대사창 위 선택지 목록. 트랙 A StubScreen 선택지 스타일로 통일.</summary>
public partial class ChoiceList : VBoxContainer
{
    public override void _Ready()
    {
        Theme = UiKit.Dark;
        Position = new(540, 420);
        Size = new(840, 450);
        Alignment = BoxContainer.AlignmentMode.End;
        AddThemeConstantOverride("separation", 10);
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
            int key = option.Key;
            Button button = UiKit.MakeButton($"{key}.  {option.Text}", () => choose(key), 560);
            button.FocusMode = FocusModeEnum.None;
            button.AddThemeFontSizeOverride("font_size", 28);
            button.AddThemeStyleboxOverride("normal", ChoiceBox(0.74f, false));
            button.AddThemeStyleboxOverride("hover", ChoiceBox(0.88f, true));
            button.AddThemeStyleboxOverride("pressed", ChoiceBox(0.92f, true));
            button.AddThemeStyleboxOverride("hover_pressed", ChoiceBox(0.92f, true));
            if (cursor.IsOptionRead(option.Id))
            {
                button.Modulate = new Color(1, 1, 1, 0.5f);
            }
            AddChild(button);
        }
        Show();
    }

    private static StyleBoxFlat ChoiceBox(float alpha, bool accentEdge)
    {
        var box = new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.05f, 0.07f, alpha),
            BorderColor = accentEdge ? UiKit.Accent : Colors.Transparent,
        };
        box.BorderWidthLeft = 3;
        box.SetCornerRadiusAll(3);
        box.ContentMarginLeft = 30;
        box.ContentMarginRight = 24;
        box.ContentMarginTop = 14;
        box.ContentMarginBottom = 14;
        return box;
    }
}
