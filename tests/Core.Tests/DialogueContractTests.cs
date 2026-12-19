using System.Text.Json;
using System.Text.RegularExpressions;
using WakeUpAizathoth.Core.Story;

namespace WakeUpAizathoth.Core.Tests;

public class DialogueContractTests
{
    private const string Source = "docs/script_v0.6.md";
    private readonly DialogueModel _model = LoadDialogue();

    internal static DialogueModel LoadDialogue() =>
        DialogueModel.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data/dialogue.json")));

    private record Row(string Id, string Type, string? Speaker, string? Text);

    // JSON과 독립적으로 원본 부록 B의 표를 읽는다. 문장 내부의 공백과 문장부호는 보존한다.
    private static Row[] Appendix()
    {
        var rows = File.ReadLines(Path.Combine(AppContext.BaseDirectory, Source))
            .SkipWhile(line => !line.StartsWith("# 부록 B."))
            .Where(line => line.StartsWith("| `"))
            .Select(line => line.Split(" | "))
            .Select(cells => new Row(cells[0][3..^1], cells[1], cells[2] == "" ? null : cells[2], cells[3]))
            .ToArray();
        // v0.6 = v0.4/v0.5의 154행 + §5.1 성공 후 대화 P01~P04.OUTRO 27행(장면 헤더 4 + 지문·대사 23).
        Assert.Equal(181, rows.Length);
        return rows;
    }

    private static IEnumerable<DialogueEntry> Entries(DialogueScene scene) =>
        scene.Entries.Concat(scene.Branches.OrderBy(pair => pair.Key).SelectMany(pair => pair.Value))
            .Concat(scene.Outro ?? []);

    private static bool IsOutro(string id) => id.Contains(".OUTRO", StringComparison.Ordinal);

    [Fact]
    public void Dialogue_Contract_TextMatchesScriptAppendixB()
    {
        var rows = Appendix().ToDictionary(row => row.Id);
        Assert.Equal(Source, _model.Source);
        Assert.Equal("주인공", _model.Speakers["protagonist"].Display);
        Assert.Equal("아이자토스", _model.Speakers["azathoth"].Display);
        foreach (var entry in _model.Scenes.SelectMany(Entries))
        {
            var row = rows[entry.Id];
            Assert.Equal(row.Type, entry.Type);
            Assert.Equal(row.Speaker, entry.Speaker);
            if (row.Type != "choice")
            {
                Assert.Equal(row.Text, entry.Text);
                Assert.Null(entry.Options);
                continue;
            }

            Assert.Null(entry.Text);
            Assert.NotNull(entry.Options);
            Assert.Equal(new[] { 1, 2, 3 }, entry.Options.Select(option => option.Key));
            foreach (var option in entry.Options)
            {
                Assert.Equal($"{entry.Id}.{option.Key}", option.Id);
                Assert.Equal($"{entry.Id}.B{option.Key}", option.Branch);
                var source = rows[option.Id].Text!;
                Assert.Equal(Regex.Replace(source, @" 〔진행 → D\d{2}〕$", ""), option.Text);
                Assert.Equal(rows[option.Branch].Text, option.Text);
            }
        }
    }

    [Fact]
    public void Dialogue_Contract_AllRequiredIdsPresentOnce()
    {
        var rows = Appendix();
        // OUTRO는 별도 장면 ID가 아니다(spec §7.4): 퍼즐 장면의 outro 목록으로 들어간다.
        string[] scenes = rows.Where(row => row.Type == "scene" && !IsOutro(row.Id)).Select(row => row.Id).ToArray();
        Assert.Equal(scenes, _model.Scenes.Select(scene => scene.Id));
        using var manifest = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data/game_manifest.json")));
        Assert.Equal(scenes, manifest.RootElement.GetProperty("story_order").EnumerateArray()
            .Skip(1).Select(id => id.GetString()));

        foreach (var (index, scene) in _model.Scenes.Index())
        {
            string mode = scene.Id[0] switch
            {
                'C' => "cutscene",
                'D' => "dialogue",
                'P' => "puzzle_notes",
                _ => "ending"
            };
            Assert.Equal(mode, scene.Mode);
            Assert.Equal(scenes.ElementAtOrDefault(index + 1), scene.Next);
            var local = rows.Where(row => row.Id.StartsWith(scene.Id + ".", StringComparison.Ordinal)).ToArray();
            var branches = local.Where(row => row.Type == "branch").Select(row => row.Id);
            Assert.Equal(branches, scene.Branches.Keys.Order());
            var expected = local.Where(row => row.Type is not ("branch" or "choice_note" or "flow" or "scene"))
                .Select(row => row.Id).ToArray();
            var actual = Entries(scene).SelectMany(entry => new[] { entry.Id }
                .Concat(entry.Options?.Select(option => option.Id) ?? []));
            Assert.Equal(expected, actual);
            foreach (var (branch, entries) in scene.Branches)
            {
                Assert.NotEmpty(entries);
                Assert.All(entries, entry => Assert.StartsWith(branch + ".", entry.Id));
            }
        }
    }

    [Fact]
    public void Dialogue_Contract_RigCuesAreKnownStates()
    {
        string[] states = ["sleep_idle", "talk_sleepy", "yawn", "finger_flick", "pull_blanket",
            "turn_over", "tap_small_bell", "hand_out_beat", "breath_in", "eyes_open", "awake_gaze"];
        var cues = _model.Scenes.SelectMany(Entries).Where(e => e.Cue != null)
            .ToDictionary(e => e.Id, e => e.Cue!);
        var used = cues.Values.Where(cue => cue.StartsWith("rig:", StringComparison.Ordinal))
            .Select(cue => cue[4..]).Distinct().Order();
        Assert.Equal(states.Order(), used);
        Assert.Equal("rig:sleep_idle", cues["D01.001"]);
        Assert.Equal("rig:pull_blanket", cues["D03.020"]);
        Assert.Equal("rig:yawn", cues["D02.013"]);
        Assert.Equal("rig:finger_flick", cues["D03.001"]);
        Assert.Equal("rig:finger_flick", cues["E01.004"]);
        Assert.Equal("rig:tap_small_bell", cues["P01.BEDROOM"]);
        Assert.Equal("rig:breath_in", cues["P04.BEDROOM"]);
        Assert.Equal("rig:eyes_open", cues["E01.009"]);
        Assert.Equal("rig:awake_gaze", cues["T1.001"]);
        Assert.Equal("sfx:shift_chime", cues["C01.005"]);
        Assert.Equal("music:silence", cues["C02.001"]);
        Assert.Equal("music:arrangement", cues["C02.004"]);
        Assert.Equal("final_silence", cues["E01.001"]);
        Assert.Equal("handoff:E01", cues["P04.OUTRO.005"]);
    }

    [Fact]
    public void Dialogue_Contract_OutroOnlyInPuzzleScenes()
    {
        foreach (var scene in _model.Scenes)
        {
            if (scene.Mode != "puzzle_notes")
            {
                Assert.Null(scene.Outro);
                continue;
            }
            Assert.NotNull(scene.Outro);
            Assert.NotEmpty(scene.Outro);
            Assert.All(scene.Outro, entry => Assert.StartsWith(scene.Id + ".OUTRO.", entry.Id));
        }
        Assert.Equal(new[] { 5, 6, 6, 6 }, _model.Scenes.Where(s => s.Outro != null).Select(s => s.Outro!.Count));
    }
}
