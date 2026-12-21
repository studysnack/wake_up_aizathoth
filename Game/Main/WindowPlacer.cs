using System;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Main;

/// <summary>창 모드의 창 크기·위치를 현재 모니터에 맞추고(계산은 Core의 WindowFit), 화면을 창 모양에 맞춘다.</summary>
public static class WindowPlacer
{
    /// <summary>
    /// 화면을 창 모양에 맞춘다(D-35). 기준 1920×1200은 항상 다 보이고, 창이 더 넓으면 폭이, 더 길면 높이가 늘어난다.
    /// 4:3 ~ 21:9를 벗어난 창에서만 가장 가까운 비율을 유지하고 검은 띠를 둔다.
    /// </summary>
    public static void UpdateContentAspect(Window root)
    {
        if (root.Size.X <= 0 || root.Size.Y <= 0)
        {
            return;
        }

        double ratio = root.Size.X / (double)root.Size.Y;
        Window.ContentScaleAspectEnum aspect = Window.ContentScaleAspectEnum.Expand;
        var size = (Vector2I)UiKit.StageSize;
        if (ratio > WindowFit.WidestFill)
        {
            aspect = Window.ContentScaleAspectEnum.Keep;
            size.X = (int)(size.Y * WindowFit.WidestFill);
        }
        else if (ratio < WindowFit.NarrowestFill)
        {
            aspect = Window.ContentScaleAspectEnum.Keep;
            size.Y = (int)(size.X / WindowFit.NarrowestFill);
        }

        if (root.ContentScaleAspect != aspect)
        {
            root.ContentScaleAspect = aspect;
        }

        if (root.ContentScaleSize != size)
        {
            root.ContentScaleSize = size;
        }
    }

    /// <summary>
    /// 프리셋에 맞춰 창을 놓는다. reset=true(시작, 전체 화면 해제)이면 모니터에 맞는 비율로 화면 가운데에,
    /// 아니면(화질 변경) 사용자가 만든 창 모양과 중심을 유지한다.
    /// </summary>
    public static void Apply(ResolutionPreset preset, bool reset)
    {
        // 최대화된 창은 크기를 바꿀 수 없으므로 먼저 풀고, 모양도 새로 정한다.
        if (DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Windowed)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            reset = true;
        }

        WindowRect area = ContentArea();
        if (area.Width <= 0 || area.Height <= 0)
        {
            return;
        }

        Vector2I current = DisplayServer.WindowGetSize();
        Vector2I middle = DisplayServer.WindowGetPosition() + current / 2;
        WindowRect target = reset
            ? WindowFit.Place(preset, area, ScreenAspect(), area.CenterX, area.CenterY)
            : WindowFit.Place(preset, area, WindowFit.AspectOfWindow(current.X, current.Y), middle.X, middle.Y);
        DisplayServer.WindowSetSize(new Vector2I(target.Width, target.Height));
        DisplayServer.WindowSetPosition(new Vector2I(target.X, target.Y));
    }

    /// <summary>지금 모니터에 맞는 창 비율(16:9 또는 16:10).</summary>
    public static double ScreenAspect()
    {
        Vector2I screen = DisplayServer.ScreenGetSize(DisplayServer.WindowGetCurrentScreen());
        return WindowFit.AspectForScreen(screen.X, screen.Y);
    }

    /// <summary>작업 영역에서 제목 표시줄·테두리를 뺀 영역.</summary>
    public static WindowRect ContentArea()
    {
        Rect2I usable = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        Vector2I before = DisplayServer.WindowGetPosition() - DisplayServer.WindowGetPositionWithDecorations();
        Vector2I border = DisplayServer.WindowGetSizeWithDecorations() - DisplayServer.WindowGetSize();
        return new WindowRect(usable.Position.X + before.X, usable.Position.Y + before.Y, usable.Size.X - border.X, usable.Size.Y - border.Y);
    }
}
