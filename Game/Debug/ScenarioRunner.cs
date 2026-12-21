using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Debug.Scenarios;

namespace WakeUpAizathoth.Game.Debug;

/// <summary>
/// 개발 전용 시나리오 실행기 (Scenes/Debug/ScenarioRunner.tscn, docs/MILESTONES.md §M3).
/// Scenario = "all"이면 Scenarios/ 폴더의 IScenario를 이름순으로 모두 실행한다. 시나리오마다
/// user://scenarios/&lt;name&gt;/ 테스트 전용 폴더를 비우고 준비한 뒤 Main.tscn을 띄워 실제 경로로 조작한다.
/// 로그: SCENARIO_START / SCENARIO_PASS / SCENARIO_FAIL(에러) / SCENARIO_DONE passed=N failed=M.
/// </summary>
public partial class ScenarioRunner : Node
{
    public const string MainScenePath = "res://Scenes/Main.tscn";
    public const string ScenarioRoot = "user://scenarios/";

    [Export] public string Scenario { get; set; } = "all";

    public override void _Ready()
    {
        Run();
    }

    public static IReadOnlyList<IScenario> Discover() =>
        typeof(IScenario).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && !t.IsInterface && typeof(IScenario).IsAssignableFrom(t))
            .Select(t => (IScenario)Activator.CreateInstance(t))
            .OrderBy(s => s.Name, StringComparer.Ordinal)
            .ToList();

    private async void Run()
    {
        try
        {
            List<IScenario> selected = Discover()
                .Where(s => Scenario == "all" || s.Name == Scenario)
                .ToList();
            if (selected.Count == 0)
            {
                GD.PushError($"SCENARIO_FAIL name={Scenario} reason=unknown_scenario");
                return;
            }

            int passed = 0;
            foreach (IScenario scenario in selected)
            {
                if (await RunOne(scenario))
                {
                    passed++;
                }
            }

            GD.Print($"SCENARIO_DONE passed={passed} failed={selected.Count - passed}");
            MusicDirector music = GetNodeOrNull<MusicDirector>("/root/MusicDirector");
            if (music != null)
            {
                await music.ShutdownAsync();
            }

            // 정리가 끝나면 스스로 끝낸다(--quit-after가 정리 도중 끊어 종료 누수가 나던 문제). 실패가 있으면 종료 코드 1.
            GD.Print($"SCENARIO_EXIT frames={Engine.GetProcessFrames()}");
            GetTree().Quit(passed == selected.Count ? 0 : 1);
        }
        catch (Exception e)
        {
            GD.PushError($"SCENARIO_FAIL exception={e.GetType().Name}: {e.Message}");
        }
    }

    private async Task<bool> RunOne(IScenario scenario)
    {
        GD.Print($"SCENARIO_START name={scenario.Name}");
        string userDir = ScenarioRoot + scenario.Name + "/";
        string absolute = ProjectSettings.GlobalizePath(userDir);
        if (Directory.Exists(absolute))
        {
            Directory.Delete(absolute, true);
        }

        Directory.CreateDirectory(absolute);
        scenario.Prepare(new SaveFileStore(absolute));

        var state = GetNode<GameState>("/root/GameState");
        var music = GetNode<MusicDirector>("/root/MusicDirector");
        state.UseSaveDirectory(userDir);
        music.ResetForNewRun();
        // `-- --size=1920x1080`: 그 창 크기로 시나리오를 돌린다(headless·창 실행 공통).
        string size = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--size=", StringComparison.Ordinal));
        if (size != null)
        {
            string[] parts = size["--size=".Length..].Split('x');
            GetTree().Root.Size = new Vector2I(int.Parse(parts[0]), int.Parse(parts[1]));
        }

        Main.Main shell = GD.Load<PackedScene>(MainScenePath).Instantiate<Main.Main>();
        AddChild(shell);
        var context = new ScenarioContext(this, shell, state, music);
        try
        {
            if (await context.WaitIdle())
            {
                await scenario.Run(context);
            }
        }
        catch (Exception e)
        {
            context.Check(false, $"exception {e.GetType().Name}: {e.Message}");
        }

        shell.QueueFree();
        await context.Frame();

        if (context.Failures.Count == 0)
        {
            GD.Print($"SCENARIO_PASS name={scenario.Name}");
            return true;
        }

        GD.PushError($"SCENARIO_FAIL name={scenario.Name} reasons={string.Join(" | ", context.Failures)}");
        return false;
    }
}
