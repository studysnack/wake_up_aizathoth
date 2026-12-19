using System.Linq;
using System.Threading.Tasks;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Characters;
using WakeUpAizathoth.Game.Story;
using WakeUpAizathoth.Game.UI;
using PlayScreen = WakeUpAizathoth.Game.InGame.InGame;

namespace WakeUpAizathoth.Game.Debug.Scenarios;

/// <summary>화면 통합 검사. 퍼즐은 코어 솔버의 해답을 실제 입력 경로로 넣어 푼다.</summary>
public sealed class FullAutoplayStoryViews : IScenario
{
    public string Name => "story_views";
    public void Prepare(SaveFileStore files) { }

    public async Task Run(ScenarioContext c)
    {
        CheckMappedRig(c);
        var title = (TitleScreen)c.Router.CurrentScreen;
        for (int f = 0; f < 30; f++) await c.Frame();
        await Capture(c, "T0");
        ScenarioContext.Press(title.StartButton);
        if (!await c.WaitScene("C01")) return;
        var intro = (OpeningCutscene)c.Router.CurrentScreen;
        intro.AskSkip();
        c.Check(intro.Player.Frozen, "skip confirmation pauses playback");
        Press(c, "pause");
        c.Check(!intro.Player.Frozen && !c.Shell.HasOpenOverlay, "Esc cancels only the skip confirmation");
        intro.AskSkip();
        intro.Skip();
        if (!await c.WaitScene("D01")) return;

        c.Router.StartNewGame();
        if (!await c.WaitScene("C01") || !await RunPreviewFromOpening(c)) return;
        var screen = (PlayScreen)c.Router.CurrentScreen;
        var player = screen.Player;
        foreach ((string stage, string next, string expectedMask) in new[]
        {
            ("P01", "P02", "[0,1,1,1]"),
            ("P02", "P03", "[0,0,1,1]"),
            ("P03", "P04", "[0,0,0,1]"),
            ("P04", "E01", "[0,0,0,0]"),
        })
        {
            var view = screen.Puzzles.Current;
            c.Check(view != null && screen.Puzzles.PuzzleId == stage, $"{stage} puzzle mounted");
            if (view == null) return;
            // 퍼즐이 처음 뜨면 설명(고장 기록)이 먼저 열려 있고, 상단 버튼으로 닫고 다시 열 수 있다.
            c.Check(screen.Puzzles.RecordsOpen && screen.RecordsButton.Visible && !screen.RecordsButton.Disabled, $"{stage} rules shown first");
            for (int f = 0; f < 3; f++) await c.Frame();
            await Capture(c, stage + ".RULES");
            ScenarioContext.Press(screen.Puzzles.RecordsCloseButton);
            await c.Frame();
            c.Check(!screen.Puzzles.RecordsOpen, $"{stage} rules close button");
            ScenarioContext.Press(screen.RecordsButton);
            await c.Frame();
            c.Check(screen.Puzzles.RecordsOpen && screen.RecordsButton.Text == "닫기", $"{stage} rules reopen via top button");
            ScenarioContext.Press(screen.RecordsButton);
            await c.Frame();
            c.Check(!screen.Puzzles.RecordsOpen && screen.RecordsButton.Text == "고장 기록", $"{stage} rules close via top button");
            if (view is WakeUpAizathoth.Game.Puzzles.P03Eye eye)
            {
                // 오답 한 번: 같은 사진 유지 + 비교 사진 표시 + 실수 1회 집계를 확인한다.
                int wrong = System.Array.FindIndex(eye.Puzzle.Board.Cells, k => k == 0);
                if (wrong == eye.Puzzle.Current.Cell) wrong = System.Array.FindLastIndex(eye.Puzzle.Board.Cells, k => k == 0);
                eye.Pick(wrong);
                c.Check(eye.Puzzle.Misses == 1 && eye.Puzzle.Compare != null && eye.Puzzle.Found == 0, "P03 wrong guess keeps photo and shows compare");
                // 세 번 틀리면 실패: 재도전 버튼이 화면 안에 보이고, 누르면 0승 0실수 새 판이 된다.
                var empties = System.Linq.Enumerable.Range(0, eye.Puzzle.Board.Cells.Length)
                    .Where(k => eye.Puzzle.Board.IsEmpty(k) && k != eye.Puzzle.Current.Cell && !eye.Puzzle.IsBlocked(k)).Take(2).ToList();
                foreach (int k in empties) eye.Pick(k);
                await c.Frame();
                await c.Frame();
                var retry = eye.RetryButton;
                var shown = retry.GetGlobalRect();
                c.Check(eye.ExtraLabel == "재도전", "P03 bottom button turns into retry");
                c.Check(eye.Puzzle.IsFailed && retry.IsVisibleInTree() && eye.GetGlobalRect().Encloses(shown) && shown.Size.X > 40,
                    $"P03 retry button visible after 3 misses (rect={shown}, view={eye.GetGlobalRect()})");
                await Capture(c, "P03.FAIL");
                retry.EmitSignal(BaseButton.SignalName.Pressed);
                await c.Frame();
                c.Check(!eye.Puzzle.IsOver && eye.Puzzle.Misses == 0 && eye.Puzzle.Found == 0 && !retry.Visible, "P03 retry resets to 0/0");
            }
            if (view is WakeUpAizathoth.Game.Puzzles.P04Roll roll)
            {
                // 황동 슬라이더: 밀면 폭이 바뀌고(무료), 펼치면 슬라이더가 흐려진다.
                var slider = roll.WidthSlider;
                slider.Value = roll.Puzzle.Level.Lo;
                c.Check(roll.Puzzle.Width == roll.Puzzle.Level.Lo && roll.Puzzle.Folds == 0, "P04 slider changes width for free");
                slider.Value = roll.Puzzle.Level.Hi;
                c.Check(roll.Puzzle.Width == roll.Puzzle.Level.Hi, "P04 slider back to widest");
            }
            for (int f = 0; f < 3; f++) await c.Frame();
            await Capture(c, stage);
            view.DebugSolve();
            c.Check(view.IsFinished, $"{stage} solved by core solver");
            // 성공 후 대화(Pxx.OUTRO)가 한 번 재생된 뒤 다음 장면으로 넘어가야 한다(spec §5.1·§7.4, M4 Pass).
            var outro = new System.Collections.Generic.List<string>();
            void OnShown(string id, string cue) { if (id.StartsWith(stage + ".OUTRO.", System.StringComparison.Ordinal)) outro.Add(id); }
            player.Presented += OnShown;
            bool shot = false;
            for (int i = 0; i < 3000 && !c.Router.IsTransitioning && c.Router.CurrentSceneId == stage; i++)
            {
                if (player.InOutro && outro.Count == 2 && !player.Revealing && !shot)
                {
                    shot = true;
                    await Capture(c, stage + ".OUTRO");
                }
                if (player.InOutro) player.Advance();
                await c.Frame();
            }
            player.Presented -= OnShown;
            int expectedOutro = stage switch { "P01" => 5, "P04" => 4, _ => 6 };
            c.Check(outro.Count == expectedOutro && outro.Distinct().Count() == outro.Count,
                $"{stage}.OUTRO played once ({outro.Count}/{expectedOutro})");
            if (!await c.WaitScene(next, 8.0)) return;
            c.Check(c.MaskText() == expectedMask, $"{next} arrangement after {stage} (got {c.MaskText()})");
        }
        c.Check(player.InSilence && c.Music.ActiveCount == 0 && !c.Music.IsPlaying, "silence started");
        Press(c, "advance");
        Press(c, "pause");
        await c.Frame();
        c.Check(player.BlockedInputs >= 2 && player.EntryId == "E01.001" && !c.Shell.HasOpenOverlay,
            "silence blocks advance and pause");
        int blackout = 0;
        for (int i = 0; i < 1500 && !c.Router.IsTransitioning; i++)
        {
            if (player.EntryId == "E01.012") blackout++;
            if (player.EntryId == "E01.008") await Capture(c, "E01");
            if (player.EntryId == "E01.010")
                c.Check(screen.Stage.Rig.State is "eyes_open" or "awake_gaze", "awake pose after E01.009");
            if (!player.InSilence && blackout == 0) player.Advance();
            await c.Frame();
        }
        c.Check(blackout > 0, "ending blackout");
        if (!await c.WaitScene("T1")) return;
        c.Check(c.Music.ActiveCount == 0 && c.State.Progress.EndingSeen && !c.State.HasContinue, "ending saved");
        await Capture(c, "T1");
    }

    // A의 미리보기 검사에서도 C01 진입 후 이 경로를 호출할 수 있다.
    public static async Task<bool> RunPreviewFromOpening(ScenarioContext c)
    {
        var intro = (OpeningCutscene)c.Router.CurrentScreen;
        c.Check(intro.Player.EntryId == "C01.001", "opening starts on photograph");
        int bus = AudioServer.GetBusIndex("Music");
        bool wasMuted = AudioServer.IsBusMute(bus);
        foreach (string scene in new[] { "C01", "C02" })
        {
            await Capture(c, scene);
            if (scene == "C02") c.Check(AudioServer.IsBusMute(bus), "C02 starts muted");
            var shots = new System.Collections.Generic.HashSet<string> { "C01.006", "C02.004", "C02.008" };
            for (int i = 0; i < 1200 && !c.Router.IsTransitioning; i++)
            {
                intro.Player.Advance();
                await c.Frame();
                if (shots.Remove(intro.Player.EntryId) && OS.GetCmdlineUserArgs().Contains("--capture-story"))
                {
                    // 일러스트 페이드인이 끝난 뒤 찍는다(컷신 배치 확인용).
                    for (int f = 0; f < 70; f++) await c.Frame();
                    await Capture(c, intro.Player.EntryId);
                }
            }
            if (!await c.WaitScene(StoryOrder.Next(scene))) return false;
        }
        c.Check(AudioServer.IsBusMute(bus) == wasMuted, "intro restores prior mute");
        var screen = (PlayScreen)c.Router.CurrentScreen;
        var player = screen.Player;
        CheckRig(c, screen.Stage.Rig);
        foreach (string scene in new[] { "D01", "D02", "D03" })
        {
            int choice = 0;
            bool checkedHistory = false;
            for (int i = 0; i < 1800 && !c.Router.IsTransitioning; i++)
            {
                if (player.Choosing)
                {
                    if (choice == 0) await Capture(c, scene);
                    if (choice == 3) break;
                    c.Check(player.ReadOptionCount == choice, $"{scene} read options after {choice} branches");
                    int keyNumber = choice++ switch { 0 => 2, 1 => 3, _ => 1 };
                    Press(c, $"choice_{keyNumber}");
                    c.Check(!player.Choosing, $"choice {keyNumber} consumed in {scene}");
                }
                else if (!checkedHistory && player.Revealing)
                {
                    checkedHistory = true;
                    string entry = player.EntryId;
                    int count = player.HistoryCount;
                    Press(c, "advance");
                    c.Check(player.EntryId == entry && !player.Revealing && player.HistoryCount == count,
                        "first press reveals only the current line");
                    ScenarioContext.Press(player.HistoryButton);
                    Press(c, "advance");
                    c.Check(player.HistoryOpen && player.EntryId == entry && player.HistoryCount == count,
                        "history blocks advance and contains only completed lines");
                    if (scene == "D02") await Capture(c, "History");
                    Press(c, "pause");
                    c.Check(!player.HistoryOpen && !c.Shell.HasOpenOverlay, "Esc closes history before pause");
                    if (scene == "D01") await Capture(c, "Dialogue");
                    Press(c, "advance");
                    c.Check(player.EntryId != entry && player.HistoryCount == count + 1,
                        "second press advances and records exactly one line");
                }
                else player.Advance();
                await c.Frame();
            }
            c.Check(checkedHistory, $"history tested in {scene}");
            c.Check(choice == (scene == "D03" ? 0 : 3), $"branch count in {scene}: {choice}");
            if (!await c.WaitScene(StoryOrder.Next(scene))) return false;
        }
        c.Check(c.State.Progress.CheckpointId == "P01", "puzzle checkpoint");
        c.Check(c.MaskText() == "[1,1,1,1]", "P01 arrangement");
        await Capture(c, "P01");
        return true;
    }

    private static void Press(ScenarioContext c, string action)
    {
        using var key = new InputEventAction { Action = action, Pressed = true };
        c.Runner.GetViewport().PushInput(key);
        key.Pressed = false;
        c.Runner.GetViewport().PushInput(key);
    }

    private static void CheckRig(ScenarioContext c, CharacterRig rig)
    {
        foreach (string state in CharacterRig.States)
            c.Check(rig.HasState(state), $"rig missing {state}");
        c.Check(!rig.HasState("unknown"), "rig rejects unknown states");
    }

    // 별도 플레이어에서 리그의 클립 이름과 게임의 상태 이름이 다른 경우도 검사한다.
    private static void CheckMappedRig(ScenarioContext c)
    {
        var player = new AnimationPlayer();
        var library = new AnimationLibrary();
        foreach (string clip in new[] { "rest", "open", "look" })
            library.AddAnimation(clip, new Animation { Length = 0.1f });
        player.AddAnimationLibrary("", library);
        var rig = new CharacterRig { RigPlayer = player, Visible = false };
        rig.AnimationMap["sleep_idle"] = "rest";
        rig.AnimationMap["eyes_open"] = "open";
        rig.AnimationMap["awake_gaze"] = "look";
        rig.AddChild(player);
        c.Runner.AddChild(rig);
        string finished = null;
        void OnFinished(string state) => finished = state;
        rig.StateFinished += OnFinished;
        try
        {
            c.Check(player.CurrentAnimation == "rest" && !rig.HasState("yawn"), "mapped rig missing clip");
            rig.Play("eyes_open");
            c.Check(player.CurrentAnimation == "open", "mapped rig opens eyes");
            player.Advance(0.2);
            c.Check(finished == "eyes_open" && player.CurrentAnimation == "look",
                "rig reports game state and holds gaze");
        }
        finally
        {
            rig.StateFinished -= OnFinished;
            rig.QueueFree();
        }
    }

    private static async Task Capture(ScenarioContext c, string scene)
    {
        if (DisplayServer.GetName() == "headless" || !OS.GetCmdlineUserArgs().Contains("--capture-story")) return;
        await c.Runner.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = c.Runner.GetViewport().GetTexture().GetImage();
        c.Check(image.SavePng(c.State.UserPathOf(scene + ".png")) == Error.Ok, "capture " + scene);
    }
}
