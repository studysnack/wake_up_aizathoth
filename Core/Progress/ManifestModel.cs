using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WakeUpAizathoth.Core.Progress;

/// <summary>res://data/game_manifest.json (기획서 §7.2 원문 계약). 키 이름은 원문 snake_case를 그대로 쓴다.</summary>
public sealed class ManifestModel
{
    [JsonPropertyName("schema_version")] public int SchemaVersion { get; set; }
    [JsonPropertyName("story_order")] public List<string> StoryOrder { get; set; } = new();
    [JsonPropertyName("stems")] public List<string> Stems { get; set; } = new();
    [JsonPropertyName("stages")] public List<StageModel> Stages { get; set; } = new();
    [JsonPropertyName("ending")] public EndingModel Ending { get; set; } = new();
    [JsonPropertyName("runtime_llm")] public bool RuntimeLlm { get; set; }

    public static ManifestModel Parse(string json) => JsonSerializer.Deserialize<ManifestModel>(json);

    public StageModel FindStage(string id) => Stages.Find(stage => stage.Id == id);
}

public sealed class StageModel
{
    [JsonPropertyName("id")] public string Id { get; set; }
    [JsonPropertyName("logic")] public string Logic { get; set; }
    [JsonPropertyName("mute")] public int Mute { get; set; }
    [JsonPropertyName("on_enter")] public int[] OnEnter { get; set; }
    [JsonPropertyName("metric")] public string Metric { get; set; }
    [JsonPropertyName("next")] public string Next { get; set; }
    [JsonPropertyName("wins")] public int? Wins { get; set; }
    [JsonPropertyName("losses")] public int? Losses { get; set; }
}

public sealed class EndingModel
{
    [JsonPropertyName("on_enter")] public int[] OnEnter { get; set; }
    [JsonPropertyName("silence_seconds")] public double SilenceSeconds { get; set; }
    [JsonPropertyName("blackout_seconds")] public double BlackoutSeconds { get; set; }
}
