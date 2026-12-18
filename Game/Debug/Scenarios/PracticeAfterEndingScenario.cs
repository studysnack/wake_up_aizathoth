using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// M3 Pass 조건 3: 엔딩 후 T1 → 퍼즐 다시 보기 P02(입장 편성 [0,1,1,1]) → 완료 → T1 무음 유지, progress.json 불변.
/// progress.json의 SHA-256을 전후로 비교해서 같을 때만 "SAVE progress unchanged"를 남긴다.
/// </summary>
public sealed class PracticeAfterEndingScenario : IScenario
{
    public string Name => "practice_after_ending";

    public void Prepare(SaveFileStore files) => files.SaveProgress(new ProgressData { EndingSeen = true });

    public async Task Run(ScenarioContext context)
    {
        string progressPath = context.State.UserPathOf(SaveFileStore.ProgressFile);
        string before = FileAccess.GetSha256(progressPath);
        context.Check(!string.IsNullOrEmpty(before), "progress.json should exist before practice");
        context.Check(context.Router.CurrentSceneId == "T1", $"boot title should be T1 after ending, was {context.Router.CurrentSceneId}");
        context.Check(context.MaskText() == "[0,0,0,0]", $"T1 arrangement should be silent, was {context.MaskText()}");

        var title = context.Router.CurrentScreen as TitleScreen;
        context.Check(title != null, "title screen should be TitleScreen");
        if (title == null)
        {
            return;
        }

        context.Check(title.PracticeButton.Visible, "practice button should be visible after ending");
        ScenarioContext.Press(title.PracticeButton);
        context.Check(title.IsPracticeListOpen, "practice list should open");
        await context.Frame();
        await context.Frame();
        PreviewStoryScenario.Shot(context, "practice_list", Name);
        ScenarioContext.Press(title.GetPracticeButton("P02"));

        if (!await context.WaitScene("P02"))
        {
            return;
        }

        context.Check(context.Router.Mode == RouteMode.Practice, $"mode should be Practice, was {context.Router.Mode}");
        context.Check(context.MaskText() == "[0,1,1,1]", $"P02 practice arrangement should be [0,1,1,1], was {context.MaskText()}");

        var stub = context.Router.CurrentScreen as StubScreen;
        context.Check(stub != null, "P02 should use StubScreen until InGame exists");
        if (stub == null)
        {
            return;
        }

        ScenarioContext.Press(stub.CompleteButton);
        if (!await context.WaitScene("T1"))
        {
            return;
        }

        context.Check(context.MaskText() == "[0,0,0,0]", $"T1 after practice should stay silent, was {context.MaskText()}");
        context.Check(context.State.Progress.EndingSeen && context.State.Progress.CheckpointId == null, "progress state should be unchanged");
        var titleAfter = context.Router.CurrentScreen as TitleScreen;
        context.Check(titleAfter != null && titleAfter.IsPracticeListOpen, "practice list should be shown again after practice");

        string after = FileAccess.GetSha256(progressPath);
        if (after == before)
        {
            GD.Print("SAVE progress unchanged");
        }
        else
        {
            context.Check(false, "progress.json changed during practice");
        }
    }
}
