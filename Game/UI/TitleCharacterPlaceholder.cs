using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 리깅 캐릭터(Scenes/Characters/AzathothRig.tscn, 트랙 B)가 없을 때 타이틀에 쓰는 임시 도형.
/// T0 = 눈 감음 + 숨쉬기(sleep_idle), T1 = 눈 뜸(awake_gaze). 색과 형태를 함께 쓴다.
/// </summary>
public partial class TitleCharacterPlaceholder : Control
{
    // 시작 화면 시안(흰 바탕, 흑백 캐릭터)에 맞춘 무채색 임시 도형.
    private static readonly Color Body = new(0.20f, 0.20f, 0.23f);
    private static readonly Color Eye = new(0.62f, 0.80f, 0.86f);
    private double _time;

    public bool Awake { get; set; }

    public override void _Ready()
    {
        CustomMinimumSize = UiKit.Px(320, 320);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 center = Size / 2.0f;
        float breath = Awake ? 1.0f : 1.0f + 0.025f * Mathf.Sin((float)_time * 1.6f);
        float radius = Mathf.Min(Size.X, Size.Y) * 0.36f * breath;
        DrawCircle(center, radius, Body);
        DrawArc(center, radius + UiKit.Px(10), 0, Mathf.Tau, 96, Body.Lightened(0.3f), UiKit.Px(2), true);

        float eyeY = center.Y - radius * 0.1f;
        foreach (float side in new[] { -1.0f, 1.0f })
        {
            Vector2 eye = new(center.X + side * radius * 0.38f, eyeY);
            if (Awake)
            {
                DrawCircle(eye, radius * 0.13f, Eye);
                DrawCircle(eye + new Vector2(0, radius * 0.02f), radius * 0.05f, Body.Darkened(0.6f));
            }
            else
            {
                DrawArc(eye, radius * 0.13f, 0.15f * Mathf.Pi, 0.85f * Mathf.Pi, 24, Eye, UiKit.Px(3), true);
            }
        }

        string caption = Awake ? "AZATHOTH · awake_gaze (임시)" : "AZATHOTH · sleep_idle (임시)";
        Font font = ThemeDB.FallbackFont;
        DrawString(font, new Vector2(0, Size.Y - UiKit.Px(8)), caption, HorizontalAlignment.Center, Size.X, UiKit.Font(16), UiKitColors.Caption);
    }
}

/// <summary>임시 도형 전용 색.</summary>
internal static class UiKitColors
{
    public static readonly Color Caption = new(0.40f, 0.40f, 0.45f);
}
