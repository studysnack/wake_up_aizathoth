using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WakeUpAizathoth.Core.Progress;

/// <summary>user://progress.json (ARCHITECTURE §5.3). Story 모드의 장면 진입과 엔딩만 쓴다.</summary>
public sealed class ProgressData
{
    public const int CurrentSchema = 1;

    [JsonPropertyName("schema_version")] public int SchemaVersion { get; set; } = CurrentSchema;
    [JsonPropertyName("checkpoint_id")] public string CheckpointId { get; set; }
    [JsonPropertyName("ending_seen")] public bool EndingSeen { get; set; }

    public static ProgressData Defaults() => new();

    public ProgressData Clone() => new() { SchemaVersion = SchemaVersion, CheckpointId = CheckpointId, EndingSeen = EndingSeen };

    public bool IsValid() => SchemaVersion == CurrentSchema && (CheckpointId == null || StoryOrder.IsCheckpoint(CheckpointId));
}

/// <summary>user://records.json. 값이 작을수록 좋은 기록이다. null = 기록 없음. P03_hell은 M5 키를 미리 확보한 것.</summary>
public sealed class RecordsData
{
    public const int CurrentSchema = 1;

    [JsonPropertyName("schema_version")] public int SchemaVersion { get; set; } = CurrentSchema;
    [JsonPropertyName("best_metrics")] public Dictionary<string, Dictionary<string, int?>> BestMetrics { get; set; } = DefaultMetrics();

    public static RecordsData Defaults() => new();

    public static Dictionary<string, Dictionary<string, int?>> DefaultMetrics() => new()
    {
        ["P01"] = new() { ["calls"] = null },
        ["P02"] = new() { ["swaps"] = null },
        ["P03"] = new() { ["misses"] = null },
        ["P03_hell"] = new() { ["misses"] = null },
        ["P04"] = new() { ["moves"] = null },
    };

    public RecordsData Clone() => new()
    {
        SchemaVersion = SchemaVersion,
        BestMetrics = BestMetrics.ToDictionary(pair => pair.Key, pair => new Dictionary<string, int?>(pair.Value)),
    };

    public bool IsValid()
    {
        if (SchemaVersion != CurrentSchema || BestMetrics == null)
        {
            return false;
        }

        foreach (KeyValuePair<string, Dictionary<string, int?>> stage in DefaultMetrics())
        {
            if (!BestMetrics.TryGetValue(stage.Key, out Dictionary<string, int?> metrics) || metrics == null)
            {
                return false;
            }

            foreach (string metric in stage.Value.Keys)
            {
                if (!metrics.TryGetValue(metric, out int? value) || value < 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public int? GetBest(string stageKey, string metric) =>
        BestMetrics.TryGetValue(stageKey, out Dictionary<string, int?> metrics) && metrics.TryGetValue(metric, out int? value) ? value : null;

    /// <summary>더 좋은(작은) 기록이면 저장하고 true. 처음 기록도 true.</summary>
    public bool TryImprove(string stageKey, string metric, int value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        if (!BestMetrics.TryGetValue(stageKey, out Dictionary<string, int?> metrics) || !metrics.ContainsKey(metric))
        {
            throw new ArgumentException($"unknown record {stageKey}.{metric}");
        }

        int? best = metrics[metric];
        if (best.HasValue && best.Value <= value)
        {
            return false;
        }

        metrics[metric] = value;
        return true;
    }
}

/// <summary>16:10 고정 화질(해상도) 프리셋 (D-26, D-A17).</summary>
public readonly record struct ResolutionPreset(string Key, int Width, int Height)
{
    public string SizeText => $"{Width}×{Height}";
}

/// <summary>user://settings.json. 설정 창이 즉시 적용하고 저장한다.</summary>
public sealed class SettingsData
{
    public const int CurrentSchema = 1;
    public const int MinTextSpeed = 10;
    public const int MaxTextSpeed = 120;
    public const string ResolutionFhd = "FHD";
    public const string ResolutionQhd = "QHD";
    public const string Resolution4K = "4K";

    public static readonly ResolutionPreset[] Resolutions =
    {
        new(ResolutionFhd, 1920, 1200),
        new(ResolutionQhd, 2560, 1600),
        new(Resolution4K, 3840, 2400),
    };

    [JsonPropertyName("schema_version")] public int SchemaVersion { get; set; } = CurrentSchema;
    [JsonPropertyName("master")] public double Master { get; set; } = 1.0;
    [JsonPropertyName("music")] public double Music { get; set; } = 0.8;
    [JsonPropertyName("sfx")] public double Sfx { get; set; } = 0.8;
    [JsonPropertyName("text_speed_cps")] public int TextSpeedCps { get; set; } = 40;
    [JsonPropertyName("fullscreen")] public bool Fullscreen { get; set; }
    [JsonPropertyName("resolution")] public string Resolution { get; set; } = ResolutionFhd;

    public static SettingsData Defaults() => new();

    public static bool IsValidResolution(string key) => !string.IsNullOrEmpty(key) && Resolutions.Any(r => r.Key == key);

    public static ResolutionPreset FindResolution(string key) => Resolutions.FirstOrDefault(r => r.Key == key, Resolutions[0]);

    public SettingsData Clone() => (SettingsData)MemberwiseClone();

    public bool IsValid() =>
        SchemaVersion == CurrentSchema
        && InUnit(Master) && InUnit(Music) && InUnit(Sfx)
        && TextSpeedCps >= MinTextSpeed && TextSpeedCps <= MaxTextSpeed
        && IsValidResolution(Resolution);

    private static bool InUnit(double value) => value >= 0.0 && value <= 1.0;
}

/// <summary>JSON 직렬화. 기본값(null 포함)도 모두 쓴다. 읽기는 형식·버전·값 검증까지 한다.</summary>
public static class SaveCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static string Serialize<T>(T data) => JsonSerializer.Serialize(data, Options);

    /// <summary>파싱과 검증에 성공하면 true. 실패하면 reason에 이유를 담는다.</summary>
    public static bool TryParse<T>(string text, Func<T, bool> isValid, out T data, out string reason)
        where T : class
    {
        data = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            reason = "empty";
            return false;
        }

        try
        {
            data = JsonSerializer.Deserialize<T>(text, Options);
        }
        catch (JsonException e)
        {
            reason = "invalid_json: " + e.Message;
            return false;
        }

        if (data == null || !isValid(data))
        {
            data = null;
            reason = "invalid_values_or_schema";
            return false;
        }

        reason = null;
        return true;
    }
}
