using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.UI;
using PlayScreen = WakeUpAizathoth.Game.InGame.InGame;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// 화면 비율 검사(headless 전용, 창 실행에서는 window_fit이 확인): 4:3 ~ 21:9 창은 검은 띠 없이 가득 차고,
/// 그 밖의 모양은 가장 가까운 비율을 유지한다. 배경은 화면 전체, 대사·퍼즐은 가운데 기준 영역에 있어야 한다.
/// </summary>
public sealed class AspectFillScenario : IScenario
{
    public string Name => "aspect_fill";

    public void Prepare(SaveFileStore files) => files.SaveProgress(new ProgressData { CheckpointId = "P01" });

    public async Task Run(ScenarioContext context)
    {
        if (DisplayServer.GetName() != "headless")
        {
            GD.Print("ASPECT_FILL skipped driver=window");
            return;
        }

        context.Router.Continue();
        if (!await context.WaitScene("P01"))
        {
            return;
        }

        var screen = (PlayScreen)context.Router.CurrentScreen;
        Window root = context.Runner.GetTree().Root;
        Vector2I original = root.Size;
        foreach ((int width, int height, Vector2 content) in new[]
        {
            (1920, 1200, new Vector2(1920, 1200)), (1920, 1080, new Vector2(2133.3f, 1200)), (1366, 768, new Vector2(2134.4f, 1200)),
            (3440, 1440, new Vector2(2866.7f, 1200)), (1600, 1200, new Vector2(1920, 1440)), (3420, 2148, new Vector2(1920, 1205.9f)),
            (3840, 1080, new Vector2(2880, 1200)), (900, 1400, new Vector2(1920, 1440)),
        })
        {
            root.Size = new Vector2I(width, height);
            for (int i = 0; i < 4; i++)
            {
                await context.Frame();
            }

            string step = $"{width}x{height}";
            Vector2 visible = root.GetVisibleRect().Size;
            Rect2 stage = screen.Stage.GetGlobalRect();
            Rect2 puzzle = screen.Puzzles.GetGlobalRect();
            GD.Print($"ASPECT_FILL step={step} content={visible} background={stage} puzzle={puzzle}");
            context.Check((visible - content).Length() < 1.5f, $"{step}: content should be {content}, was {visible}");
            context.Check(stage.Position.Length() < 1 && (stage.Size - visible).Length() < 1, $"{step}: background should fill the screen, was {stage}");
            Vector2 expected = (visible - UiKit.StageSize) / 2 + WakeUpAizathoth.Game.Puzzles.PuzzleShell.Area.Position;
            context.Check((puzzle.Position - expected).Length() < 1.5f, $"{step}: puzzle should start at {expected}, was {puzzle}");
        }

        root.Size = original;
        await context.Frame();
    }
}
