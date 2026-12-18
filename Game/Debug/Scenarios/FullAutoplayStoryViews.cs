using System.Linq;
using Godot;
using System.Threading.Tasks;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Story;
using PlayScreen = WakeUpAizathoth.Game.InGame.InGame;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>M2 전의 화면 통합 검사. 퍼즐을 풀지 않으므로 full_autoplay와 구분한다.</summary>
public sealed class FullAutoplayStoryViews : IScenario
{
    public string Name => "story_views";
    public void Prepare(SaveFileStore files) { }

    public async Task Run(ScenarioContext c)
    {
        c.Router.StartNewGame();
        if (!await c.WaitScene("C01")) return;
        var intro = (OpeningCutscene)c.Router.CurrentScreen;
        c.Check(intro.Player.EntryId == "C01.001", "opening should start on photograph");
        await Capture(c,"C01");
        intro.AskSkip();
        c.Check(intro.Player.Frozen, "skip confirmation pauses playback");
        intro.Skip();
        if (!await c.WaitScene("D01")) return;
        // 창 캡처에서는 건너뛰지 않은 두 컷신의 연결과 음악 복구까지 확인한다.
        if (OS.GetCmdlineUserArgs().Contains("--capture-story"))
        {
            c.Router.StartNewGame();
            if (!await c.WaitScene("C01")) return;
            intro = (OpeningCutscene)c.Router.CurrentScreen;
            foreach (string scene in new[] { "C01", "C02" })
            {
                if (scene == "C02") await Capture(c,scene);
                for (int i = 0; i < 1200 && !c.Router.IsTransitioning; i++)
                {
                    intro.Player.Advance();
                    await c.Frame();
                }
                if (!await c.WaitScene(StoryOrder.Next(scene))) return;
            }
            c.Check(!AudioServer.IsBusMute(AudioServer.GetBusIndex("Music")), "intro mute restored");
        }
        var screen = (PlayScreen)c.Router.CurrentScreen;
        var player = screen.Player;
        foreach (string scene in new[] { "D01", "D02", "D03" })
        {
            int choice = 0;
            int frames = 0;
            while (c.Router.CurrentSceneId == scene && !c.Router.IsTransitioning && frames++ < 1800)
            {
                if (player.Choosing)
                {
                    if (choice == 0) await Capture(c,scene);
                    if (choice == 3) break;
                    int keyNumber = new[] { 2, 3, 1 }[choice++];
                    using var option = new InputEventAction { Action = $"choice_{keyNumber}", Pressed = true };
                    c.Runner.GetViewport().PushInput(option);
                    c.Check(!player.Choosing, $"choice {keyNumber} consumed in {scene}");
                }
                else player.Advance();
                await c.Frame();
            }
            c.Check(choice == (scene == "D03" ? 0 : 3), $"branch count in {scene}: {choice}");
            if (!await c.WaitScene(StoryOrder.Next(scene))) return;
        }
        c.Check(c.State.Progress.CheckpointId=="P01","puzzle checkpoint");
        c.Check(c.MaskText() == "[1,1,1,1]", "P01 arrangement");
        await Capture(c,"P01");
        GD.Print("STORY_VIEWS jump P01->E01 (M2 pending)");
        c.Router.GoTo("E01",RouteMode.Story);
        if (!await c.WaitScene("E01")) return;
        c.Check(player.InSilence && c.Music.ActiveCount == 0 && !c.Music.IsPlaying,"silence started");
        using var key = new InputEventAction { Action = "advance", Pressed = true };
        c.Runner.GetViewport().PushInput(key);
        await c.Frame();
        c.Check(player.BlockedInputs > 0 && player.EntryId == "E01.001","silence blocks advance");
        int blackout = 0;
        for (int i=0; i<1500 && !c.Router.IsTransitioning; i++)
        {
            if (player.EntryId == "E01.012") blackout++;
            if (player.EntryId == "E01.008") await Capture(c,"E01");
            player.Advance();
            await c.Frame();
        }
        c.Check(blackout>0,"ending blackout");
        if (!await c.WaitScene("T1")) return;
        c.Check(c.Music.ActiveCount==0 && c.State.Progress.EndingSeen && !c.State.HasContinue,"ending saved");
        await Capture(c,"T1");
    }

    private static async Task Capture(ScenarioContext c,string scene)
    {
        if (DisplayServer.GetName()=="headless" || !OS.GetCmdlineUserArgs().Contains("--capture-story")) return;
        await c.Runner.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = c.Runner.GetViewport().GetTexture().GetImage();
        c.Check(image.SavePng(c.State.UserPathOf(scene+".png")) == Error.Ok,"capture "+scene);
    }
}
