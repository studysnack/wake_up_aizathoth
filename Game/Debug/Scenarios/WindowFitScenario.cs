using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// 창 크기 검사(창 실행 전용, headless는 건너뜀): 시작할 때, 화질을 바꿀 때, 창을 끌 때, 화면 끝에서 바꿀 때,
/// 최대화 상태에서 바꿀 때, 전체 화면을 끌 때 모두 창이 작업 영역 안에 있어야 한다.
/// </summary>
public sealed class WindowFitScenario : IScenario
{
    public string Name => "window_fit";

    public void Prepare(SaveFileStore files) => files.SaveSettings(new SettingsData());

    public async Task Run(ScenarioContext context)
    {
        if (DisplayServer.GetName() == "headless")
        {
            GD.Print("WINDOW_FIT skipped driver=headless");
            return;
        }

        await Settle(context, 2.0);
        if (DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Windowed)
        {
            // 개발자 본인의 설정이 전체 화면이면 전환 애니메이션 도중이라 창 모드 요청이 무시된다. 다시 적용한다.
            context.State.UpdateSettings(_ => { }, save: false);
            await Settle(context, 2.5);
        }

        Check(context, "start");
        foreach (string key in new[] { "4K", "QHD", "FHD" })
        {
            context.State.UpdateSettings(s => s.Resolution = key, save: false);
            await Settle(context, 0.5);
            Check(context, key);
        }

        // 창을 끌어 모양을 바꾸면 화면이 따라가고, 화질을 바꿔도 그 모양이 유지된다.
        foreach (Vector2I dragged in new[] { new Vector2I(1600, 900), new Vector2I(1200, 900), new Vector2I(1800, 800) })
        {
            DisplayServer.WindowSetSize(dragged);
            await Settle(context, 0.4);
            CheckFilled(context, $"drag_{dragged.X}x{dragged.Y}");
            context.State.UpdateSettings(s => s.Resolution = s.Resolution == "QHD" ? "FHD" : "QHD", save: false);
            await Settle(context, 0.4);
            Check(context, $"drag_{dragged.X}x{dragged.Y}_quality", dragged.X / (double)dragged.Y);
        }

        Rect2I usable = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        DisplayServer.WindowSetPosition(usable.End - DisplayServer.WindowGetSize());
        await Settle(context, 0.3);
        context.State.UpdateSettings(s => s.Resolution = "4K", save: false);
        await Settle(context, 0.5);
        Check(context, "corner_4K", 1800 / 800.0);

        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized);
        await Settle(context, 1.0);
        context.State.UpdateSettings(s => s.Resolution = "FHD", save: false);
        await Settle(context, 1.0);
        Check(context, "maximized_FHD");

        context.State.UpdateSettings(s => s.Fullscreen = true, save: false);
        await Settle(context, 2.0);
        context.State.UpdateSettings(s => s.Resolution = "4K", save: false);
        context.State.UpdateSettings(s => s.Fullscreen = false, save: false);
        await Settle(context, 2.5);
        Check(context, "leave_fullscreen_4K");
    }

    private static void CheckFilled(ScenarioContext context, string step)
    {
        Vector2 window = DisplayServer.WindowGetSize();
        Vector2 content = context.Runner.GetViewport().GetVisibleRect().Size;
        context.Check(Mathf.Abs(content.X / content.Y - window.X / window.Y) < 0.003f, $"{step}: content {content} should fill the window {window}");
    }

    // aspect = 0이면 모니터에 맞는 기본 비율.
    private static void Check(ScenarioContext context, string step, double aspect = 0)
    {
        CheckFilled(context, step);
        ResolutionPreset preset = SettingsData.FindResolution(context.State.Settings.Resolution);
        WindowRect area = WindowPlacer.ContentArea();
        (int width, int height) = WindowFit.Size(preset, area, aspect > 0 ? aspect : WindowPlacer.ScreenAspect());
        Vector2I size = DisplayServer.WindowGetSize();
        Vector2I at = DisplayServer.WindowGetPosition();
        GD.Print($"WINDOW_FIT step={step} preset={preset.Key} size={size} at={at} area={area} mode={DisplayServer.WindowGetMode()}");
        context.Check(Mathf.Abs(size.X - width) <= 4 && Mathf.Abs(size.Y - height) <= 4, $"{step}: window should be {width}x{height}, was {size}");
        context.Check(
            at.X >= area.X && at.Y >= area.Y && at.X + size.X <= area.X + area.Width && at.Y + size.Y <= area.Y + area.Height,
            $"{step}: window should stay inside {area}, was at {at} size {size}");
    }

    private static async Task Settle(ScenarioContext context, double seconds) =>
        await context.Runner.ToSignal(context.Runner.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
