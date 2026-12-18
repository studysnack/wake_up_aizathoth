using System.IO;
using WakeUpAizathoth.Core.Progress;
using Xunit;

namespace WakeUpAizathoth.Core.Tests;

/// <summary>M3 저장 3파일 (ARCHITECTURE §5.3, save-systems 스킬).</summary>
public class SaveTests
{
    [Fact]
    public void Save_RoundTrip_AllThreeFiles()
    {
        string dir = ProgressTestPaths.NewTempDir();
        try
        {
            var store = new SaveFileStore(dir);
            var progress = new ProgressData { CheckpointId = "P03", EndingSeen = true };
            RecordsData records = RecordsData.Defaults();
            records.TryImprove("P02", "swaps", 7);
            records.TryImprove("P03_hell", "misses", 1);
            var settings = new SettingsData { Master = 0.5, Music = 0.25, Sfx = 0.0, TextSpeedCps = 60, Fullscreen = true };

            store.SaveProgress(progress);
            store.SaveRecords(records);
            store.SaveSettings(settings);
            // 두 번째 저장은 기존 파일을 .bak으로 보존하며 교체한다.
            store.SaveProgress(progress);

            LoadResult<ProgressData> p = store.LoadProgress();
            LoadResult<RecordsData> r = store.LoadRecords();
            LoadResult<SettingsData> s = store.LoadSettings();

            Assert.Null(p.Warning);
            Assert.Null(r.Warning);
            Assert.Null(s.Warning);
            Assert.Equal("P03", p.Data.CheckpointId);
            Assert.True(p.Data.EndingSeen);
            Assert.Equal(7, r.Data.GetBest("P02", "swaps"));
            Assert.Equal(1, r.Data.GetBest("P03_hell", "misses"));
            Assert.Null(r.Data.GetBest("P01", "calls"));
            Assert.Equal(SaveCodec.Serialize(settings), SaveCodec.Serialize(s.Data));
            Assert.False(File.Exists(store.PathOf(SaveFileStore.ProgressFile) + ".tmp"));
            Assert.True(File.Exists(store.PathOf(SaveFileStore.ProgressFile) + ".bak"));

            string json = File.ReadAllText(store.PathOf(SaveFileStore.ProgressFile));
            Assert.Contains("\"schema_version\": 1", json);
            Assert.Contains("\"checkpoint_id\": \"P03\"", json);
            Assert.Contains("\"ending_seen\": true", json);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Save_CorruptFile_FallsBackToDefaults()
    {
        string dir = ProgressTestPaths.NewTempDir();
        try
        {
            var store = new SaveFileStore(dir);
            File.WriteAllText(store.PathOf(SaveFileStore.ProgressFile), "{\"schema_version\":1,\"checkpoint_id\":");
            File.WriteAllText(store.PathOf(SaveFileStore.RecordsFile), "{\"schema_version\":99,\"best_metrics\":{}}");
            File.WriteAllText(store.PathOf(SaveFileStore.SettingsFile), "{\"schema_version\":1,\"master\":7.5}");

            LoadResult<ProgressData> p = store.LoadProgress();
            LoadResult<RecordsData> r = store.LoadRecords();
            LoadResult<SettingsData> s = store.LoadSettings();

            Assert.NotNull(p.Warning);
            Assert.NotNull(r.Warning);
            Assert.NotNull(s.Warning);
            Assert.Equal(SaveCodec.Serialize(ProgressData.Defaults()), SaveCodec.Serialize(p.Data));
            Assert.Equal(SaveCodec.Serialize(RecordsData.Defaults()), SaveCodec.Serialize(r.Data));
            Assert.Equal(SaveCodec.Serialize(SettingsData.Defaults()), SaveCodec.Serialize(s.Data));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Save_CorruptFile_RestoresFromBackupWhenPresent()
    {
        string dir = ProgressTestPaths.NewTempDir();
        try
        {
            var store = new SaveFileStore(dir);
            store.SaveProgress(new ProgressData { CheckpointId = "D02" });
            store.SaveProgress(new ProgressData { CheckpointId = "D03" });
            File.WriteAllText(store.PathOf(SaveFileStore.ProgressFile), "not json");

            LoadResult<ProgressData> p = store.LoadProgress();
            Assert.True(p.FromBackup);
            Assert.NotNull(p.Warning);
            Assert.Equal("D02", p.Data.CheckpointId);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Save_MissingFiles_AreDefaultsWithoutWarning()
    {
        string dir = ProgressTestPaths.NewTempDir();
        try
        {
            var store = new SaveFileStore(dir);
            Assert.Null(store.LoadProgress().Warning);
            Assert.Null(store.LoadRecords().Warning);
            Assert.Null(store.LoadSettings().Warning);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Save_InvalidCheckpointId_FallsBackToDefaults()
    {
        string dir = ProgressTestPaths.NewTempDir();
        try
        {
            var store = new SaveFileStore(dir);
            File.WriteAllText(store.PathOf(SaveFileStore.ProgressFile), "{\"schema_version\":1,\"checkpoint_id\":\"T1\",\"ending_seen\":false}");
            Assert.NotNull(store.LoadProgress().Warning);
            Assert.Null(store.LoadProgress().Data.CheckpointId);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Records_TryImprove_KeepsLowest()
    {
        RecordsData records = RecordsData.Defaults();
        Assert.True(records.TryImprove("P04", "moves", 9));
        Assert.False(records.TryImprove("P04", "moves", 9));
        Assert.False(records.TryImprove("P04", "moves", 12));
        Assert.True(records.TryImprove("P04", "moves", 5));
        Assert.Equal(5, records.GetBest("P04", "moves"));
    }
}
