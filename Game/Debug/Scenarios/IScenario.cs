using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>
/// ScenarioRunner가 실행하는 시나리오 하나. 이 폴더에 파일 하나당 클래스 하나를 두면 러너가 자동으로 찾는다
/// (트랙 B의 FullAutoplay도 파일만 추가하면 된다). Name은 소문자_밑줄 형식.
/// </summary>
public interface IScenario
{
    string Name { get; }

    /// <summary>Main을 띄우기 전에 테스트 전용 저장 폴더를 준비한다(파일은 비어 있는 상태로 시작).</summary>
    void Prepare(SaveFileStore files);

    Task Run(ScenarioContext context);
}

/// <summary>시나리오가 쓰는 도구: 대기, 검사, 현재 편성.</summary>
public sealed class ScenarioContext
{
    private readonly List<string> _failures = new();

    public ScenarioContext(Node runner, Main.Main shell, GameState state, MusicDirector music)
    {
        Runner = runner;
        Shell = shell;
        State = state;
        Music = music;
    }

    public Node Runner { get; }

    public Main.Main Shell { get; }

    public SceneRouter Router => Shell.Router;

    public GameState State { get; }

    public MusicDirector Music { get; }

    public IReadOnlyList<string> Failures => _failures;

    public void Check(bool ok, string what)
    {
        if (!ok)
        {
            _failures.Add(what);
            GD.Print($"SCENARIO_CHECK_FAILED {what}");
        }
    }

    /// <summary>현재 MusicDirector의 게인을 [0/1] 마스크로.</summary>
    public int[] ActiveMask()
    {
        var mask = new int[MusicDirector.StemCount];
        for (int i = 0; i < mask.Length; i++)
        {
            mask[i] = Music.GetGain(i) > 0.0f ? 1 : 0;
        }

        return mask;
    }

    public string MaskText() => "[" + string.Join(",", ActiveMask()) + "]";

    public async Task Frame() => await Runner.ToSignal(Runner.GetTree(), SceneTree.SignalName.ProcessFrame);

    public async Task Seconds(double seconds) =>
        await Runner.ToSignal(Runner.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    /// <summary>라우터가 sceneId에 도착하고 전환이 끝날 때까지. 시간 초과면 실패로 기록하고 false.</summary>
    public async Task<bool> WaitScene(string sceneId, double timeoutSeconds = 5.0)
    {
        ulong deadline = Time.GetTicksMsec() + (ulong)(timeoutSeconds * 1000);
        while (Time.GetTicksMsec() < deadline)
        {
            if (Router.CurrentSceneId == sceneId && !Router.IsTransitioning)
            {
                return true;
            }

            await Frame();
        }

        Check(false, $"timeout waiting for scene {sceneId} (current={Router.CurrentSceneId})");
        return false;
    }

    /// <summary>첫 장면(타이틀) 진입이 끝날 때까지.</summary>
    public async Task<bool> WaitIdle(double timeoutSeconds = 5.0)
    {
        ulong deadline = Time.GetTicksMsec() + (ulong)(timeoutSeconds * 1000);
        while (Time.GetTicksMsec() < deadline)
        {
            if (Router.CurrentSceneId != "" && !Router.IsTransitioning)
            {
                return true;
            }

            await Frame();
        }

        Check(false, "timeout waiting for the first route");
        return false;
    }

    public static void Press(BaseButton button) => button.EmitSignal(BaseButton.SignalName.Pressed);
}
