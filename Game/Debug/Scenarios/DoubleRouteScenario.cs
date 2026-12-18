using System.Threading.Tasks;
using WakeUpAizathoth.Core.Progress;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// M3 Pass 조건 4: 전환 중 두 번째 GoTo는 무시된다(ROUTE_IGNORED reason=transitioning). 첫 목적지에만 도착한다.
/// </summary>
public sealed class DoubleRouteScenario : IScenario
{
    public string Name => "double_route";

    public void Prepare(SaveFileStore files)
    {
    }

    public async Task Run(ScenarioContext context)
    {
        context.Check(context.Router.CurrentSceneId == "T0", $"boot title should be T0, was {context.Router.CurrentSceneId}");
        bool first = context.Router.GoTo("C01", RouteMode.Story);
        bool second = context.Router.GoTo("D01", RouteMode.Story);
        context.Check(first, "first GoTo should be accepted");
        context.Check(!second, "second GoTo during the transition should be ignored");

        if (await context.WaitScene("C01"))
        {
            await context.Seconds(0.5);
            context.Check(context.Router.CurrentSceneId == "C01", $"should stay at C01, was {context.Router.CurrentSceneId}");
            context.Check(context.MaskText() == "[0,0,0,1]", $"C01 arrangement should be [0,0,0,1], was {context.MaskText()}");
        }
    }
}
