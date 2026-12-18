using System;
using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 코드로 만드는 UI의 공통 모양. 버튼 신호는 Connect(SignalName)로 연결한다(노드와 함께 해제됨).
/// 크기 인자는 1280 기준 논리값이고, 기준 해상도 1920×1200(16:10, HANDOFF D-26)에 맞춰 Scale을 곱한다.
/// </summary>
public static class UiKit
{
    public const float Scale = 1.5f;

    public static readonly Color PanelColor = new(0.08f, 0.07f, 0.14f, 0.96f);
    public static readonly Color DimColor = new(0.0f, 0.0f, 0.0f, 0.6f);
    public static readonly Color TextColor = new(0.92f, 0.90f, 0.98f);
    public static readonly Color MutedText = new(0.65f, 0.62f, 0.75f);

    public static Button MakeButton(string text, Action onPressed, float minWidth = 280.0f)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(Px(minWidth), Px(44.0f)),
            FocusMode = Control.FocusModeEnum.All,
            Alignment = HorizontalAlignment.Left,
        };
        button.AddThemeFontSizeOverride("font_size", Font(20));
        if (onPressed != null)
        {
            button.Connect(BaseButton.SignalName.Pressed, Callable.From(onPressed));
        }

        return button;
    }

    public static Label MakeLabel(string text, int fontSize = 20, Color? color = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", Font(fontSize));
        label.AddThemeColorOverride("font_color", color ?? TextColor);
        return label;
    }

    public static StyleBoxFlat PanelStyle()
    {
        var style = new StyleBoxFlat { BgColor = PanelColor };
        style.SetCornerRadiusAll((int)Px(10));
        style.SetContentMarginAll(Px(28));
        style.SetBorderWidthAll(2);
        style.BorderColor = new Color(0.45f, 0.40f, 0.65f, 0.8f);
        return style;
    }

    public static float Px(float logical) => logical * Scale;

    public static Vector2 Px(float x, float y) => new(x * Scale, y * Scale);

    public static int Font(int logical) => (int)Math.Round(logical * Scale);

    public static void FocusFirstButton(Node root)
    {
        foreach (Node child in root.GetChildren())
        {
            if (child is Button button && button.Visible && !button.Disabled)
            {
                button.GrabFocus();
                return;
            }

            if (child is Control control && control.Visible)
            {
                FocusFirstButton(child);
                if (control.GetViewport()?.GuiGetFocusOwner() != null)
                {
                    return;
                }
            }
        }
    }
}
