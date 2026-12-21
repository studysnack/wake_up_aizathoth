using WakeUpAizathoth.Core.Progress;
using Xunit;

namespace WakeUpAizathoth.Core.Tests;

/// <summary>모니터 크기별 창 크기·위치 (창이 너무 작거나 화면 밖으로 나가던 문제).</summary>
public class WindowFitTests
{
    public static TheoryData<int, int, int, int> Areas => new()
    {
        { 0, 31, 1366, 697 },     // 1366×768 노트북
        { 0, 31, 1920, 1009 },    // FHD
        { 0, 122, 2560, 1400 },   // 맥북 Retina
        { 0, 31, 2560, 1361 },    // QHD
        { 0, 45, 3840, 2055 },    // 4K
        { -2560, 31, 2560, 1361 }, // 왼쪽 보조 모니터
        { 0, 31, 1080, 1849 },    // 세로 모니터
    };

    [Theory]
    [MemberData(nameof(Areas))]
    public void EveryPresetAndShape_StaysInsideTheScreen_AndIsNeverTiny(int x, int y, int w, int h)
    {
        var area = new WindowRect(x, y, w, h);
        foreach (double aspect in new[] { WindowFit.BaseAspect, WindowFit.WideAspect, WindowFit.NarrowestFill, WindowFit.WidestFill })
        {
            double largestWidth = System.Math.Min(w, h * aspect);
            foreach (ResolutionPreset preset in SettingsData.Resolutions)
            {
                // 창이 화면 모서리에 있던 경우까지 포함한다.
                foreach ((int cx, int cy) in new[] { (x, y), (x + w / 2, y + h / 2), (x + w, y + h) })
                {
                    WindowRect r = WindowFit.Place(preset, area, aspect, cx, cy);
                    Assert.InRange(r.Width / (double)r.Height, aspect - 0.01, aspect + 0.01);
                    Assert.Equal((0, 0), (r.Width % 2, r.Height % 2));
                    Assert.InRange(r.X, x, x + w - r.Width);
                    Assert.InRange(r.Y, y, y + h - r.Height);
                    Assert.InRange(r.Width, largestWidth * WindowFit.MinRatio - 2, largestWidth * WindowFit.MaxRatio);
                }
            }
        }
    }

    [Theory]
    [InlineData(1920, 1080, WindowFit.WideAspect)]
    [InlineData(1366, 768, WindowFit.WideAspect)]
    [InlineData(3440, 1440, WindowFit.WideAspect)]
    [InlineData(1920, 1200, WindowFit.BaseAspect)]
    [InlineData(3420, 2224, WindowFit.BaseAspect)]
    [InlineData(1080, 1920, WindowFit.BaseAspect)]
    public void FirstWindow_FollowsTheMonitorShape(int width, int height, double expected) =>
        Assert.Equal(expected, WindowFit.AspectForScreen(width, height));

    [Fact]
    public void SwitchingQualityRepeatedly_DoesNotDriftTheShape()
    {
        var area = new WindowRect(0, 140, 3420, 2084);
        (int width, int height) = WindowFit.Size(SettingsData.FindResolution("FHD"), area, WindowFit.BaseAspect);
        for (int i = 0; i < 30; i++)
        {
            string key = SettingsData.Resolutions[i % 3].Key;
            (width, height) = WindowFit.Size(SettingsData.FindResolution(key), area, WindowFit.AspectOfWindow(width, height));
        }

        (width, height) = WindowFit.Size(SettingsData.FindResolution("QHD"), area, WindowFit.AspectOfWindow(width, height));
        Assert.Equal((2560, 1600), (width, height));
        Assert.Equal(1.5, WindowFit.AspectOfWindow(1500, 1000));
        Assert.Equal(WindowFit.WidestFill, WindowFit.AspectOfWindow(4000, 1000));
    }

    [Fact]
    public void PresetThatFits_KeepsItsExactSize()
    {
        var qhd = new WindowRect(0, 31, 2560, 1361);
        Assert.Equal((1920, 1200), WindowFit.Size(SettingsData.FindResolution("FHD"), qhd, WindowFit.BaseAspect));
        Assert.Equal((1920, 1080), WindowFit.Size(SettingsData.FindResolution("FHD"), qhd, WindowFit.WideAspect));
        var uhd = new WindowRect(0, 45, 3840, 2055);
        Assert.Equal((2560, 1440), WindowFit.Size(SettingsData.FindResolution("QHD"), uhd, WindowFit.WideAspect));
    }

    [Fact]
    public void ChangingPreset_KeepsTheWindowCenter_WhenThereIsRoom()
    {
        var area = new WindowRect(0, 45, 3840, 2055);
        WindowRect r = WindowFit.Place(SettingsData.FindResolution("QHD"), area, WindowFit.WideAspect, 1800, 1000);
        Assert.Equal((1800, 1000), (r.CenterX, r.CenterY));
    }
}
