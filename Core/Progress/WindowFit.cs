using System;

namespace WakeUpAizathoth.Core.Progress;

/// <summary>창 모드의 창 사각형(픽셀, 제목 표시줄 제외).</summary>
public readonly record struct WindowRect(int X, int Y, int Width, int Height)
{
    public int CenterX => X + Width / 2;

    public int CenterY => Y + Height / 2;
}

/// <summary>
/// 화질 프리셋을 모니터에 맞는 창 크기로 바꾼다. 화면에 주어진 비율로 들어가는 최대 크기를 100%로 보고
/// MinRatio~MaxRatio 사이로 자른다. 큰 모니터에서 창이 너무 작게, 작은 모니터에서 화면 밖까지 크게 뜨지 않는다.
/// </summary>
public static class WindowFit
{
    public const double MinRatio = 0.7;
    public const double MaxRatio = 0.9;
    public const double BaseAspect = 16.0 / 10.0;
    public const double WideAspect = 16.0 / 9.0;

    /// <summary>검은 띠 없이 채우는 창 비율 범위(4:3 ~ 21:9 울트라와이드).</summary>
    public const double NarrowestFill = 4.0 / 3.0;
    public const double WidestFill = 2.4;

    /// <summary>처음 뜨는 창의 비율: 16:9 이상으로 넓은 모니터는 16:9, 나머지는 16:10.</summary>
    public static double AspectForScreen(int width, int height) =>
        height > 0 && width / (double)height > (BaseAspect + WideAspect) / 2 ? WideAspect : BaseAspect;

    /// <summary>사용자가 만든 창의 비율. 16:10·16:9에 거의 맞으면 정확한 값으로 붙여, 화질을 바꿀 때마다 반올림이 쌓이지 않게 한다.</summary>
    public static double AspectOfWindow(int width, int height)
    {
        double ratio = Math.Clamp(width / (double)Math.Max(1, height), NarrowestFill, WidestFill);
        foreach (double known in new[] { BaseAspect, WideAspect })
        {
            if (Math.Abs(ratio - known) < 0.01)
            {
                return known;
            }
        }

        return ratio;
    }

    /// <summary>area = 작업 영역(메뉴 막대·Dock·작업 표시줄 제외)에서 창 테두리를 뺀, 창 내용이 놓일 수 있는 영역.</summary>
    public static (int Width, int Height) Size(ResolutionPreset preset, WindowRect area, double aspect)
    {
        double largest = Math.Min(area.Width, area.Height * aspect);
        double width = Math.Clamp(preset.Width, largest * MinRatio, largest * MaxRatio);
        return (Even(width), Even(width / aspect));
    }

    /// <summary>중심을 되도록 유지하되 창 전체가 area 안에 있게 놓는다.</summary>
    public static WindowRect Place(ResolutionPreset preset, WindowRect area, double aspect, int centerX, int centerY)
    {
        (int width, int height) = Size(preset, area, aspect);
        int x = Math.Clamp(centerX - width / 2, area.X, Math.Max(area.X, area.X + area.Width - width));
        int y = Math.Clamp(centerY - height / 2, area.Y, Math.Max(area.Y, area.Y + area.Height - height));
        return new WindowRect(x, y, width, height);
    }

    // Retina 화면은 창 크기를 2픽셀 단위로만 받는다.
    private static int Even(double value) => Math.Max(2, (int)(value / 2 + 1e-6) * 2);
}
