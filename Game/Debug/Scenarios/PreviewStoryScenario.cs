using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// 미리보기 흐름(HANDOFF D-A13): 타이틀 START → C01 → C02(대본 원문 자동 진행) → D01 선택지 →
/// ②(확인 후 선택지 1로 복귀, 읽은 항목 1개) → ①(공통 대화, D02로 진행) → 건너뛰기 2번 → P01.
/// 창 실행이면 user://scenarios/preview_story/*.png로 화면을 저장한다(headless는 렌더링이 없어 건너뜀).
/// </summary>
public sealed class PreviewStoryScenario : IScenario
{
    public string Name => "preview_story";

    public void Prepare(SaveFileStore files)
    {
    }

    public async Task Run(ScenarioContext context)
    {
        var title = context.Router.CurrentScreen as TitleScreen;
        context.Check(title != null, "title screen should be TitleScreen");
        if (title == null)
        {
            return;
        }

        context.Check(ScriptLines.ForScene("C01").Count > 0, "script rows for C01 should load from docs/script_v0.4.md");
        ScenarioContext.Press(title.StartButton);
        if (!await context.WaitScene("C01"))
        {
            context.Check(false, "START should reach C01");
            return;
        }

        if (!context.Router.IsStub)
        {
            context.Check(await FullAutoplayStoryViews.RunPreviewFromOpening(context),
                "story screens should reach P01 from the opening");
            return;
        }

        await context.Seconds(2.5);
        Shot(context, "c01");

        // C01 → C02 → D01 첫 선택지까지 클릭으로 넘긴다.
        bool tookD01 = false;
        if (!await AdvanceUntil(context, stub =>
            {
                if (!tookD01 && context.Router.CurrentSceneId == "D01")
                {
                    tookD01 = true;
                }

                return context.Router.CurrentSceneId == "D01" && stub.IsChoosing;
            }))
        {
            context.Check(false, $"should reach the D01 choice, stopped at {context.Router.CurrentSceneId}");
            return;
        }

        context.Check(tookD01, "C02 should hand over to D01");
        Shot(context, "d01_choice");

        // ② 여기가 어디인지 → 확인 후 선택지 1로 복귀.
        Current(context).Choose(2);
        await context.Seconds(1.2);
        Shot(context, "d01_line");
        if (!await AdvanceUntil(context, stub => stub.IsChoosing))
        {
            context.Check(false, "option 2 should return to choice 1");
            return;
        }

        context.Check(context.Router.CurrentSceneId == "D01", $"option 2 should stay in D01, was {context.Router.CurrentSceneId}");
        context.Check(Current(context).ReadOptionCount == 1, "one option should be marked as read");

        // ① 깨우러 왔다 → 공통 대화 후 D02로 진행.
        Current(context).Choose(1);
        if (!await AdvanceUntil(context, _ => context.Router.CurrentSceneId == "D02"))
        {
            context.Check(false, "option 1 should lead to D02");
            return;
        }

        await context.Seconds(1.5);
        Shot(context, "d02");

        // 건너뛰기 2번: D02 → D03 → P01.
        foreach (string target in new[] { "D03", "P01" })
        {
            await context.WaitIdle();
            ScenarioContext.Press(Current(context).NextButton);
            context.Check(await context.WaitScene(target), $"skip should reach {target}");
        }

        await context.Seconds(1.0);
        context.Check(context.MaskText() == "[1,1,1,1]", $"P01 arrangement should be [1,1,1,1], was {context.MaskText()}");
        Shot(context, "p01");
    }

    private static StubScreen Current(ScenarioContext context) => context.Router.CurrentScreen as StubScreen;

    private static async Task<bool> AdvanceUntil(ScenarioContext context, System.Func<StubScreen, bool> done, int maxSteps = 400)
    {
        for (int i = 0; i < maxSteps; i++)
        {
            await context.WaitIdle();
            StubScreen stub = Current(context);
            if (stub != null && GodotObject.IsInstanceValid(stub))
            {
                if (done(stub))
                {
                    return true;
                }

                stub.Advance();
            }

            await context.Frame();
            await context.Frame();
        }

        return false;
    }

    /// <summary>창 실행이면 user://scenarios/{folder}/{name}.png로 화면을 저장한다(headless는 건너뜀).</summary>
    internal static void Shot(ScenarioContext context, string name, string folder = "preview_story")
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        string path = ProjectSettings.GlobalizePath($"user://scenarios/{folder}/{name}.png");
        context.Runner.GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"PREVIEW_SHOT {path}");
    }
}
