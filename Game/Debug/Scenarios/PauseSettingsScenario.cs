using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// 보조 검사(기획서 §4.2): "게임 시작" 확인창(체크포인트가 있을 때) → Esc 취소,
/// 이어하기 → 일시정지(트리 정지) → 설정 → Esc가 위 창부터 닫음 → 타이틀로, 설정 저장.
/// </summary>
public sealed class PauseSettingsScenario : IScenario
{
    public string Name => "pause_settings";

    public void Prepare(SaveFileStore files) => files.SaveProgress(new ProgressData { CheckpointId = "D02" });

    public async Task Run(ScenarioContext context)
    {
        var title = context.Router.CurrentScreen as TitleScreen;
        context.Check(title != null, "title screen should be TitleScreen");
        if (title == null)
        {
            return;
        }

        // 진행 중 기록이 있으면 "게임 시작"은 확인을 받는다. Esc는 취소.
        await Shot(context, "title");
        ScenarioContext.Press(title.StartButton);
        context.Check(context.Shell.HasOpenOverlay, "start with a checkpoint should ask for confirmation");
        Control confirmFocus = context.Runner.GetViewport().GuiGetFocusOwner();
        context.Check(confirmFocus is Button { Text: "취소" }, $"confirm dialog should focus cancel by default, was {confirmFocus}");
        await Shot(context, "confirm");
        await PressEscape(context);
        context.Check(!context.Shell.HasOpenOverlay, "Esc should cancel the confirmation");
        context.Check(context.Runner.GetViewport().GuiGetFocusOwner() != null, "closing confirmation should restore focus to title");
        context.Check(context.Router.CurrentSceneId == "T0" && context.State.Progress.CheckpointId == "D02", "cancel should keep T0 and the checkpoint");

        ScenarioContext.Press(title.ContinueButton);
        if (!await context.WaitScene("D02"))
        {
            return;
        }

        // Esc: 열린 창이 없으면 일시정지. 일시정지 중 설정, Esc는 위 창부터 닫는다.
        await PressEscape(context);
        context.Check(context.Shell.HasOpenOverlay && context.Runner.GetTree().Paused, "Esc in game should open pause and pause the tree");
        await Shot(context, "pause");
        context.Shell.OpenSettings();
        await Shot(context, "settings");
        await PressEscape(context);
        context.Check(context.Shell.HasOpenOverlay && context.Runner.GetTree().Paused, "first Esc should close only settings");
        context.Check(context.Runner.GetViewport().GuiGetFocusOwner() != null, "closing settings should restore focus to pause menu");
        await PressEscape(context);
        context.Check(!context.Shell.HasOpenOverlay && !context.Runner.GetTree().Paused, "second Esc should close pause and resume");

        // 설정: 즉시 적용 + 저장. 음악 슬라이더는 Music 버스만 바꾼다.
        context.State.UpdateSettings(s => s.Music = 0.5, save: true);
        float musicDb = AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex("Music"));
        context.Check(Mathf.Abs(musicDb - Mathf.LinearToDb(0.5f)) < 0.01f, $"Music bus should be {Mathf.LinearToDb(0.5f):F2} dB, was {musicDb:F2}");
        string settingsJson = FileAccess.GetFileAsString(context.State.UserPathOf(SaveFileStore.SettingsFile));
        context.Check(settingsJson.Contains("\"music\": 0.5"), "settings.json should contain the new music volume");

        // 화질(16:10 FHD·QHD·4K): 즉시 적용 + 저장.
        context.State.UpdateSettings(s => s.Resolution = SettingsData.ResolutionQhd, save: true);
        settingsJson = FileAccess.GetFileAsString(context.State.UserPathOf(SaveFileStore.SettingsFile));
        context.Check(settingsJson.Contains("\"resolution\": \"QHD\""), "settings.json should contain the new resolution");
        context.State.UpdateSettings(s => s.Resolution = SettingsData.ResolutionFhd, save: true);

        context.Shell.OpenPause();
        context.Shell.ReturnToTitle();
        if (await context.WaitScene("T0"))
        {
            context.Check(!context.Runner.GetTree().Paused, "returning to title should unpause");
            context.Check(context.State.Progress.CheckpointId == "D02", "returning to title keeps the checkpoint");
            context.Check(context.MaskText() == "[1,1,1,1]", $"T0 arrangement should be [1,1,1,1], was {context.MaskText()}");
            context.Shell.OpenCredits();
            await Shot(context, "credits");
            await PressEscape(context);
            context.Check(!context.Shell.HasOpenOverlay, "Esc should close credits");
        }
    }

    /// <summary>창이 떠오르는 동안(0.14초) 기다린 뒤 화면 저장. 일시정지 중에도 프레임은 흐른다.</summary>
    private async Task Shot(ScenarioContext context, string name)
    {
        for (int i = 0; i < 20; i++)
        {
            await context.Frame();
        }

        PreviewStoryScenario.Shot(context, name, Name);
    }

    private static async Task PressEscape(ScenarioContext context)
    {
        Input.ParseInputEvent(new InputEventAction { Action = "pause", Pressed = true });
        await context.Frame();
        Input.ParseInputEvent(new InputEventAction { Action = "pause", Pressed = false });
        await context.Frame();
    }
}
