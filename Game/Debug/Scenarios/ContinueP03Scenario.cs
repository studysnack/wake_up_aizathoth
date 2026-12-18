using System.Threading.Tasks;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// M3 Pass 조건 2: P03 도중 종료 → 타이틀(T0)의 "이어하기" → P03 처음, 오르간·피아노만 [0,0,1,1].
/// 기대 로그: ROUTE T0->P03 mode=Story, MUSIC arrangement=[0,0,1,1] scene=P03.
/// </summary>
public sealed class ContinueP03Scenario : IScenario
{
    public string Name => "continue_p03";

    public void Prepare(SaveFileStore files) => files.SaveProgress(new ProgressData { CheckpointId = "P03" });

    public async Task Run(ScenarioContext context)
    {
        context.Check(context.Router.CurrentSceneId == "T0", $"boot title should be T0, was {context.Router.CurrentSceneId}");
        context.Check(context.MaskText() == "[1,1,1,1]", $"T0 arrangement should be [1,1,1,1], was {context.MaskText()}");

        var title = context.Router.CurrentScreen as TitleScreen;
        context.Check(title != null, "title screen should be TitleScreen");
        if (title == null)
        {
            return;
        }

        context.Check(title.ContinueButton.Visible, "continue button should be visible with a checkpoint");
        ScenarioContext.Press(title.ContinueButton);

        if (await context.WaitScene("P03"))
        {
            context.Check(context.Router.Mode == RouteMode.Story, $"mode should be Story, was {context.Router.Mode}");
            context.Check(context.MaskText() == "[0,0,1,1]", $"P03 arrangement should be [0,0,1,1], was {context.MaskText()}");
            context.Check(context.State.Progress.CheckpointId == "P03", "checkpoint should stay P03");
        }
    }
}
