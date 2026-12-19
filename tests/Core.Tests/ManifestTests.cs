using System.Linq;
using WakeUpAizathoth.Core.Progress;
using Xunit;

namespace WakeUpAizathoth.Core.Tests;

/// <summary>data/game_manifest.json ↔ 기획서 §7.2 계약 (ARCHITECTURE §5.1).</summary>
public class ManifestTests
{
    [Fact]
    public void Manifest_Contract_MatchesSpec72()
    {
        ManifestModel manifest = ProgressTestPaths.LoadManifest();

        Assert.Equal(1, manifest.SchemaVersion);
        Assert.Equal(new[] { "T0", "C01", "C02", "D01", "D02", "D03", "P01", "P02", "P03", "P04", "E01", "T1" }, manifest.StoryOrder);
        Assert.Equal(StoryOrder.All, manifest.StoryOrder);
        Assert.Equal(new[] { "bell", "box", "organ", "piano" }, manifest.Stems);
        Assert.False(manifest.RuntimeLlm);

        Assert.Equal(new[] { "P01", "P02", "P03", "P04" }, manifest.Stages.Select(s => s.Id));
        Assert.Equal(new[] { 0, 1, 2, 3 }, manifest.Stages.Select(s => s.Mute).OrderBy(m => m));
        Assert.Equal(new[] { "nearest_call", "mask_exchange", "find_observer", "fold_score" }, manifest.Stages.Select(s => s.Logic));
        Assert.Equal(new[] { "calls", "swaps", "misses", "moves" }, manifest.Stages.Select(s => s.Metric));
        Assert.Equal(new[] { "P02", "P03", "P04", "E01" }, manifest.Stages.Select(s => s.Next));

        // 기획서 §6 장면별 편성.
        Assert.Equal(new[] { 1, 1, 1, 1 }, manifest.FindStage("P01").OnEnter);
        Assert.Equal(new[] { 0, 1, 1, 1 }, manifest.FindStage("P02").OnEnter);
        Assert.Equal(new[] { 0, 0, 1, 1 }, manifest.FindStage("P03").OnEnter);
        Assert.Equal(new[] { 0, 0, 0, 1 }, manifest.FindStage("P04").OnEnter);

        // 각 퍼즐은 자기 mute 스템이 입장 때 켜져 있고, 앞선 퍼즐의 스템은 꺼져 있다.
        foreach (StageModel stage in manifest.Stages)
        {
            Assert.Equal(1, stage.OnEnter[stage.Mute]);
            Assert.All(Enumerable.Range(0, stage.Mute), i => Assert.Equal(0, stage.OnEnter[i]));
        }

        Assert.Equal(3, manifest.FindStage("P03").Wins); // 사용자 지시 5 → 3 (D-32)
        Assert.Equal(3, manifest.FindStage("P03").Losses);
        Assert.Equal(new[] { 0, 0, 0, 0 }, manifest.Ending.OnEnter);
        Assert.Equal(3, manifest.Ending.SilenceSeconds);
        Assert.Equal(3, manifest.Ending.BlackoutSeconds);
    }

    [Fact]
    public void Manifest_ArrangementTable_CoversEveryScene()
    {
        var rules = new ArrangementRules(ProgressTestPaths.LoadManifest());
        var expected = new (string Id, int[] Mask)[]
        {
            ("T0", new[] { 1, 1, 1, 1 }), ("C01", new[] { 0, 0, 0, 1 }), ("C02", new[] { 1, 1, 1, 1 }),
            ("D01", new[] { 1, 1, 1, 1 }), ("D02", new[] { 1, 1, 1, 1 }), ("D03", new[] { 1, 1, 1, 1 }),
            ("P01", new[] { 1, 1, 1, 1 }), ("P02", new[] { 0, 1, 1, 1 }), ("P03", new[] { 0, 0, 1, 1 }),
            ("P04", new[] { 0, 0, 0, 1 }), ("E01", new[] { 0, 0, 0, 0 }), ("T1", new[] { 0, 0, 0, 0 }),
        };
        foreach ((string id, int[] mask) in expected)
        {
            Assert.Equal(mask, rules.For(id, RouteMode.Story));
        }
    }
}
