using System;
using System.IO;
using System.Runtime.CompilerServices;
using WakeUpAizathoth.Core.Progress;
using Xunit;

namespace WakeUpAizathoth.Core.Tests;

/// <summary>M3 진행·편성 규칙 (docs/MILESTONES.md §M3 Pass 조건 1, 기획서 §7.3 M3 기준).</summary>
public class ProgressTests
{
    private static ArrangementRules Rules() => new(ProgressTestPaths.LoadManifest());

    [Fact]
    public void Progress_ContinueAtP03_PlaysOrganAndPianoOnly()
    {
        // P03 도중 타이틀로 나갔다가 이어하기 (HANDOFF Q-09 기본 해석).
        ProgressData progress = ProgressData.Defaults();
        foreach (string id in new[] { "C01", "C02", "D01", "D02", "D03", "P01", "P02", "P03" })
        {
            progress = ProgressRules.OnRoute(progress, "x", id, RouteMode.Story);
        }

        progress = ProgressRules.OnRoute(progress, "P03", "T0", RouteMode.Story);
        Assert.Equal("P03", ProgressRules.ContinueScene(progress));

        string target = ProgressRules.ContinueScene(progress);
        Assert.Equal(new[] { 0, 0, 1, 1 }, Rules().For(target, RouteMode.Story));
    }

    [Fact]
    public void Progress_PracticeP02_UsesEntryArrangement()
    {
        Assert.Equal(new[] { 0, 1, 1, 1 }, Rules().For("P02", RouteMode.Practice));
        Assert.Equal(Rules().For("P02", RouteMode.Story), Rules().For("P02", RouteMode.Practice));
    }

    [Fact]
    public void Progress_AfterPractice_T1StaysSilent()
    {
        string dir = ProgressTestPaths.NewTempDir();
        try
        {
            var store = new SaveFileStore(dir);
            ProgressData ended = ProgressRules.CompleteEnding(ProgressData.Defaults());
            store.SaveProgress(ended);
            byte[] before = File.ReadAllBytes(store.PathOf(SaveFileStore.ProgressFile));

            ProgressData progress = store.LoadProgress().Data;
            Assert.Equal("T1", ProgressRules.TitleScene(progress));
            Assert.True(ProgressRules.CanPractice(progress));

            // T1 → P02 (Practice) → T1: 진행 규칙이 바꾸는 것이 없으면 저장하지 않는다(GameState와 같은 규칙).
            ProgressData afterEnter = ProgressRules.OnRoute(progress, "T1", "P02", RouteMode.Practice);
            ProgressData afterReturn = ProgressRules.OnRoute(afterEnter, "P02", "T1", RouteMode.Practice);
            Assert.Equal(SaveCodec.Serialize(progress), SaveCodec.Serialize(afterReturn));

            Assert.Equal(new[] { 0, 0, 0, 0 }, Rules().For("T1", RouteMode.Practice));
            Assert.Equal(new[] { 0, 0, 0, 0 }, Rules().For(ProgressRules.TitleScene(afterReturn), RouteMode.Story));
            Assert.Equal(before, File.ReadAllBytes(store.PathOf(SaveFileStore.ProgressFile)));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Progress_NewGame_KeepsEndingSeenAndRecords()
    {
        string dir = ProgressTestPaths.NewTempDir();
        try
        {
            var store = new SaveFileStore(dir);
            ProgressData progress = ProgressRules.CompleteEnding(ProgressData.Defaults());
            progress = ProgressRules.OnRoute(progress, "T1", "C01", RouteMode.Story);
            progress = ProgressRules.OnRoute(progress, "C01", "D02", RouteMode.Story);
            Assert.Equal("D02", progress.CheckpointId);

            RecordsData records = RecordsData.Defaults();
            Assert.True(records.TryImprove("P01", "calls", 4));
            store.SaveRecords(records);

            ProgressData fresh = ProgressRules.NewGame(progress);
            Assert.Null(fresh.CheckpointId);
            Assert.True(fresh.EndingSeen);
            Assert.False(ProgressRules.HasContinue(fresh));
            Assert.Equal(4, store.LoadRecords().Data.GetBest("P01", "calls"));
            Assert.Equal("D02", progress.CheckpointId); // 입력은 바뀌지 않는다
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Progress_PracticeNeverWritesCheckpoint()
    {
        ProgressData progress = ProgressRules.CompleteEnding(ProgressData.Defaults());
        foreach (string id in StoryOrder.Puzzles)
        {
            Assert.Null(ProgressRules.OnRoute(progress, "T1", id, RouteMode.Practice).CheckpointId);
        }
    }

    [Fact]
    public void Progress_EndingFromE01_ClearsCheckpointAndSetsEndingSeen()
    {
        ProgressData progress = ProgressRules.OnRoute(ProgressData.Defaults(), "P04", "E01", RouteMode.Story);
        Assert.Equal("E01", progress.CheckpointId);
        ProgressData ended = ProgressRules.OnRoute(progress, "E01", "T1", RouteMode.Story);
        Assert.True(ended.EndingSeen);
        Assert.Null(ended.CheckpointId);
    }

    [Fact]
    public void Progress_TitleAfterQuitMidRun_IsT0FullArrangement_Default()
    {
        // HANDOFF Q-03 기본값: 진행 중 타이틀 복귀 시 T0 = [1,1,1,1].
        ProgressData progress = ProgressRules.OnRoute(ProgressData.Defaults(), "P02", "P03", RouteMode.Story);
        string title = ProgressRules.TitleScene(progress);
        Assert.Equal("T0", title);
        Assert.Equal(new[] { 1, 1, 1, 1 }, Rules().For(title, RouteMode.Story));
    }

    [Fact]
    public void Progress_NewRunAfterEnding_TitleStaysT1_Default()
    {
        // HANDOFF Q-04 기본값: 엔딩 후에는 새 회차 중에도 타이틀은 T1(무음), 새 회차 장면은 편성대로.
        ProgressData progress = ProgressRules.NewGame(ProgressRules.CompleteEnding(ProgressData.Defaults()));
        progress = ProgressRules.OnRoute(progress, "T1", "C01", RouteMode.Story);
        Assert.Equal("T1", ProgressRules.TitleScene(progress));
        Assert.Equal(new[] { 0, 0, 0, 1 }, Rules().For("C01", RouteMode.Story));
    }

    [Fact]
    public void Progress_StoryOrder_NextAndScreens()
    {
        Assert.Equal(12, StoryOrder.All.Count);
        Assert.Equal("C01", StoryOrder.Next("T0"));
        Assert.Equal("T1", StoryOrder.Next("E01"));
        Assert.Null(StoryOrder.Next("T1"));
        Assert.Equal(ScreenKind.Title, StoryOrder.ScreenOf("T1"));
        Assert.Equal(ScreenKind.Opening, StoryOrder.ScreenOf("C02"));
        Assert.Equal(ScreenKind.InGame, StoryOrder.ScreenOf("P04"));
        Assert.Throws<ArgumentException>(() => StoryOrder.ScreenOf("X99"));
    }
}

/// <summary>저장소 루트 찾기와 임시 폴더 (M3 테스트 전용 도우미).</summary>
internal static class ProgressTestPaths
{
    /// <summary>테스트 실행 폴더에서 위로, 없으면 이 소스 파일 위치에서 위로 찾는다.</summary>
    public static string RepoRoot([CallerFilePath] string sourceFile = "")
    {
        return FindUp(AppContext.BaseDirectory)
            ?? FindUp(Path.GetDirectoryName(sourceFile))
            ?? throw new DirectoryNotFoundException("repo root with data/game_manifest.json not found");
    }

    private static string FindUp(string start)
    {
        var dir = string.IsNullOrEmpty(start) ? null : new DirectoryInfo(start);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "data", "game_manifest.json")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName;
    }

    public static string ManifestText() => File.ReadAllText(Path.Combine(RepoRoot(), "data", "game_manifest.json"));

    public static ManifestModel LoadManifest() => ManifestModel.Parse(ManifestText());

    public static string NewTempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "wua_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
