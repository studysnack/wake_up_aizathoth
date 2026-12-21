using System;
using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 코드로 만드는 UI의 공통 모양(HANDOFF D-A15). 버튼 신호는 Connect(SignalName)로 연결한다(노드와 함께 해제됨).
/// 크기 인자는 1280 기준 논리값이고, 기준 해상도 1920×1200(16:10, HANDOFF D-26)에 맞춰 Scale을 곱한다.
///
/// 디자인 언어(시작 화면과 같음): 먹색 + 짙은 빨강 하나, 상자 없는 글자 버튼, 고른 항목만 빨강 + 왼쪽 가는 선.
/// 글꼴: 한글·본문 = 고운바탕, 영문 머리글 = Cormorant SC (모두 OFL 1.1, Scenes/UI/Fonts/).
/// 테마는 두 가지다. Dark = 어두운 판(일시정지·설정·확인창·제작진·인게임), Light = 밝은 시작 화면 위.
/// 테마는 A 소유 노드에만 붙인다(프로젝트 전역 테마는 트랙 B 화면까지 바꾸므로 쓰지 않는다).
/// </summary>
public static class UiKit
{
    public const float Scale = 1.5f;

    /// <summary>배치 기준 영역(16:10). 창 모양이 다르면 가운데에 놓이고, 배경만 화면 전체를 채운다(D-35).</summary>
    public static readonly Vector2 StageSize = new(1920, 1200);

    /// <summary>1920×1200 기준 좌표의 사각형을 화면 가운데 기준으로 고정한다. 부모는 화면 전체를 덮어야 한다.</summary>
    public static void PinToStage(Control control, Rect2 rect)
    {
        control.AnchorLeft = control.AnchorRight = control.AnchorTop = control.AnchorBottom = 0.5f;
        control.OffsetLeft = rect.Position.X - StageSize.X / 2;
        control.OffsetTop = rect.Position.Y - StageSize.Y / 2;
        control.OffsetRight = control.OffsetLeft + rect.Size.X;
        control.OffsetBottom = control.OffsetTop + rect.Size.Y;
    }

    /// <summary>1920×1200 좌표를 그대로 쓰는 가운데 영역으로 만든다.</summary>
    public static void PinToStage(Control control) => PinToStage(control, new Rect2(Vector2.Zero, StageSize));

    public const string BodyFontPath = "res://Scenes/UI/Fonts/GowunBatang-Regular.ttf";
    public const string BodyBoldFontPath = "res://Scenes/UI/Fonts/GowunBatang-Bold.ttf";
    public const string CapsFontPath = "res://Scenes/UI/Fonts/CormorantSC-Regular.ttf";
    public const string CapsLightFontPath = "res://Scenes/UI/Fonts/CormorantSC-Light.ttf";
    public const string ItalicFontPath = "res://Scenes/UI/Fonts/CormorantGaramond-Italic-VF.ttf";

    // 어두운 판
    public static readonly Color PanelColor = new(0.055f, 0.055f, 0.07f, 0.95f);
    public static readonly Color DimColor = new(0.02f, 0.02f, 0.03f, 0.72f);
    public static readonly Color TextColor = new(0.93f, 0.92f, 0.95f);
    public static readonly Color MutedText = new(0.60f, 0.59f, 0.65f);
    public static readonly Color Accent = new(0.86f, 0.28f, 0.28f);
    public static readonly Color Hairline = new(1.0f, 1.0f, 1.0f, 0.10f);

    // 밝은 판(시작 화면)
    public static readonly Color Ink = new(0.07f, 0.07f, 0.09f);
    public static readonly Color InkMuted = new(0.38f, 0.38f, 0.42f);
    public static readonly Color AccentDeep = new(0.62f, 0.07f, 0.08f);

    private static Theme _dark;
    private static Theme _light;

    /// <summary>어두운 판 테마(오버레이·인게임 미리보기).</summary>
    public static Theme Dark => _dark ??= BuildTheme(false);

    /// <summary>밝은 시작 화면 위의 테마(퍼즐 목록).</summary>
    public static Theme Light => _light ??= BuildTheme(true);

    public static Button MakeButton(string text, Action onPressed, float minWidth = 280.0f)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(Px(minWidth), Px(40.0f)),
            FocusMode = Control.FocusModeEnum.All,
            Alignment = HorizontalAlignment.Left,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        if (onPressed != null)
        {
            button.Connect(BaseButton.SignalName.Pressed, Callable.From(onPressed));
        }

        // 시작 화면 메뉴와 같이, 마우스를 올린 항목이 곧 고른 항목이 된다(빨간 선이 하나만 보임).
        button.Connect(Control.SignalName.MouseEntered, Callable.From(() =>
        {
            if (button.FocusMode != Control.FocusModeEnum.None && button.IsVisibleInTree())
            {
                button.GrabFocus();
            }
        }));
        return button;
    }

    public static Label MakeLabel(string text, int fontSize = 20, Color? color = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", Font(fontSize));
        if (color.HasValue)
        {
            label.AddThemeColorOverride("font_color", color.Value);
        }

        return label;
    }

    /// <summary>
    /// 창 머리글: 작은 영문 소제목(Cormorant SC, 빨강, 자간 넓게) + 한글 제목(고운바탕 굵게) + 짧은 빨간 선.
    /// </summary>
    public static VBoxContainer MakeHeading(string title, string eyebrow, bool light = false)
    {
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", (int)Px(2));
        if (!string.IsNullOrEmpty(eyebrow))
        {
            var small = new Label { Text = eyebrow, MouseFilter = Control.MouseFilterEnum.Ignore };
            small.AddThemeFontOverride("font", LoadFont(CapsFontPath, 6));
            small.AddThemeFontSizeOverride("font_size", Font(15));
            small.AddThemeColorOverride("font_color", light ? AccentDeep : Accent);
            box.AddChild(small);
        }

        var big = new Label { Text = title, MouseFilter = Control.MouseFilterEnum.Ignore };
        big.AddThemeFontOverride("font", LoadFont(BodyBoldFontPath, 2));
        big.AddThemeFontSizeOverride("font_size", Font(28));
        big.AddThemeColorOverride("font_color", light ? Ink : TextColor);
        box.AddChild(big);

        var rule = new ColorRect
        {
            Color = light ? AccentDeep : Accent,
            CustomMinimumSize = new Vector2(Px(44), 2),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        box.AddChild(Spacer(6));
        box.AddChild(rule);
        box.AddChild(Spacer(10));
        return box;
    }

    /// <summary>고정 높이 빈칸(논리 px).</summary>
    public static Control Spacer(float logicalHeight) => new()
    {
        CustomMinimumSize = new Vector2(0, Px(logicalHeight)),
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>가는 구분선.</summary>
    public static ColorRect Divider(bool light = false) => new()
    {
        Color = light ? new Color(0, 0, 0, 0.12f) : Hairline,
        CustomMinimumSize = new Vector2(0, 1),
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public static StyleBoxFlat PanelStyle()
    {
        var style = new StyleBoxFlat { BgColor = PanelColor };
        style.SetCornerRadiusAll(2);
        style.SetContentMarginAll(Px(32));
        style.SetBorderWidthAll(1);
        style.BorderColor = Hairline;
        style.ShadowColor = new Color(0, 0, 0, 0.45f);
        style.ShadowSize = (int)Px(16);
        return style;
    }

    /// <summary>글꼴을 불러와 자간(spacing)을 더한다. 한글이 없는 글꼴이면 고운바탕으로 대체한다. 파일이 없으면 null.</summary>
    public static Font LoadFont(string path, int spacing = 0)
    {
        if (!ResourceLoader.Exists(path))
        {
            return null;
        }

        var font = GD.Load<Font>(path);
        var variation = new FontVariation { BaseFont = font, SpacingGlyph = spacing };
        if (path != BodyFontPath && path != BodyBoldFontPath && ResourceLoader.Exists(BodyFontPath))
        {
            variation.Fallbacks = new Godot.Collections.Array<Font> { GD.Load<Font>(BodyFontPath) };
        }

        return variation;
    }

    public static float Px(float logical) => logical * Scale;

    public static Vector2 Px(float x, float y) => new(x * Scale, y * Scale);

    public static int Font(int logical) => (int)Math.Round(logical * Scale);

    /// <summary>root 아래에서 처음 보이는(누를 수 있는) 버튼에 포커스를 준다. 찾았으면 true.</summary>
    public static bool FocusFirstButton(Node root)
    {
        foreach (Node child in root.GetChildren())
        {
            if (child is Button button && button.Visible && !button.Disabled && button.FocusMode != Control.FocusModeEnum.None)
            {
                button.GrabFocus();
                return true;
            }

            // 화면 밖에 남은 다른 포커스(예: 타이틀 메뉴)와 상관없이 이 창 안에서만 찾는다.
            if (child is Control { Visible: true } && FocusFirstButton(child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>창이 열릴 때 짧게 떠오르게 한다(0.14초). 닫기는 즉시(입력 판정이 Visible에 걸려 있음).</summary>
    public static void FadeIn(CanvasItem item, float seconds = 0.14f)
    {
        item.Modulate = new Color(1, 1, 1, 0);
        Tween tween = item.CreateTween();
        tween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(item, "modulate:a", 1.0f, seconds);
    }

    private static Theme BuildTheme(bool light)
    {
        Color text = light ? Ink : TextColor;
        Color muted = light ? InkMuted : MutedText;
        Color accent = light ? AccentDeep : Accent;
        Color wash = light ? new Color(0, 0, 0, 0.04f) : new Color(1, 1, 1, 0.045f);

        var theme = new Theme();
        Font body = LoadFont(BodyFontPath);
        if (body != null)
        {
            theme.DefaultFont = body;
        }

        theme.DefaultFontSize = Font(20);

        theme.SetColor("font_color", "Label", text);

        // 글자 버튼: 상자 없음. 마우스를 올리면 빨간 글자, 키보드 포커스는 왼쪽 빨간 선(포커스와 호버를 구분).
        foreach (string type in new[] { "Button", "CheckButton" })
        {
            theme.SetStylebox("normal", type, ButtonBox(Colors.Transparent, Colors.Transparent));
            theme.SetStylebox("hover", type, ButtonBox(wash, Colors.Transparent));
            theme.SetStylebox("pressed", type, ButtonBox(wash, accent));
            theme.SetStylebox("hover_pressed", type, ButtonBox(wash, accent));
            theme.SetStylebox("disabled", type, ButtonBox(Colors.Transparent, Colors.Transparent));
            theme.SetStylebox("focus", type, ButtonBox(Colors.Transparent, accent));
            theme.SetColor("font_color", type, text);
            theme.SetColor("font_hover_color", type, accent);
            theme.SetColor("font_focus_color", type, accent);
            theme.SetColor("font_pressed_color", type, accent);
            theme.SetColor("font_hover_pressed_color", type, accent);
            theme.SetColor("font_disabled_color", type, new Color(muted, 0.5f));
        }

        theme.SetStylebox("panel", "PanelContainer", PanelStyle());

        // 켬/끔 스위치(CheckButton): 끔 = 옅은 선 위 왼쪽 원, 켬 = 빨간 판 위 오른쪽 원.
        Color offTrack = light ? new Color(0, 0, 0, 0.18f) : new Color(1, 1, 1, 0.18f);
        theme.SetIcon("unchecked", "CheckButton", Switch(false, offTrack, text));
        theme.SetIcon("checked", "CheckButton", Switch(true, accent, TextColor));
        theme.SetIcon("unchecked_disabled", "CheckButton", Switch(false, offTrack, new Color(muted, 0.5f)));
        theme.SetIcon("checked_disabled", "CheckButton", Switch(true, new Color(accent, 0.5f), new Color(TextColor, 0.5f)));

        // 슬라이더: 가는 선 + 채워진 부분은 빨강, 손잡이는 작은 원.
        var track = new StyleBoxFlat { BgColor = light ? new Color(0, 0, 0, 0.15f) : new Color(1, 1, 1, 0.16f) };
        track.ContentMarginTop = 2;
        track.ContentMarginBottom = 2;
        var filled = (StyleBoxFlat)track.Duplicate();
        filled.BgColor = accent;
        var filledHot = (StyleBoxFlat)track.Duplicate();
        filledHot.BgColor = accent.Lightened(0.15f);
        theme.SetStylebox("slider", "HSlider", track);
        theme.SetStylebox("grabber_area", "HSlider", filled);
        theme.SetStylebox("grabber_area_highlight", "HSlider", filledHot);
        theme.SetIcon("grabber", "HSlider", Dot(text, 22));
        theme.SetIcon("grabber_highlight", "HSlider", Dot(accent.Lightened(0.15f), 26));
        theme.SetStylebox("focus", "HSlider", ButtonBox(Colors.Transparent, accent));
        return theme;
    }

    private static StyleBoxFlat ButtonBox(Color background, Color leftLine)
    {
        var box = new StyleBoxFlat { BgColor = background, BorderColor = leftLine, DrawCenter = background.A > 0 };
        box.BorderWidthLeft = 3;
        box.ContentMarginLeft = Px(18);
        box.ContentMarginRight = Px(14);
        box.ContentMarginTop = Px(7);
        box.ContentMarginBottom = Px(7);
        return box;
    }

    private static ImageTexture Switch(bool on, Color track, Color knob)
    {
        const int width = 64;
        const int height = 34;
        float r = height / 2.0f;
        float knobR = r - 5.0f;
        var knobCenter = new Vector2(on ? width - r : r, r);
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                // 가로 선분(r..width-r)까지의 거리로 알약 모양을 만든다.
                float cx = Mathf.Clamp(p.X, r, width - r);
                float trackA = Mathf.Clamp(r - 1.0f - p.DistanceTo(new Vector2(cx, r)) + 0.5f, 0.0f, 1.0f);
                float knobA = Mathf.Clamp(knobR - p.DistanceTo(knobCenter) + 0.5f, 0.0f, 1.0f);
                Color c = new Color(track, track.A * trackA);
                c = c.Blend(new Color(knob, knob.A * knobA));
                image.SetPixel(x, y, c);
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture Dot(Color color, int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float r = size / 2.0f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - r, y + 0.5f - r).Length();
                float a = Mathf.Clamp(r - 1.0f - d + 0.5f, 0.0f, 1.0f);
                image.SetPixel(x, y, new Color(color, color.A * a));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
