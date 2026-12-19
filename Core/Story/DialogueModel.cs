#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace WakeUpAizathoth.Core.Story;

public sealed record DialogueModel(
    int SchemaVersion,
    string Source,
    IReadOnlyDictionary<string, DialogueSpeaker> Speakers,
    IReadOnlyList<DialogueScene> Scenes)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    public static DialogueModel Parse(string json)
    {
        var model = JsonSerializer.Deserialize<DialogueModel>(json, JsonOptions)
            ?? throw new JsonException("대본이 비어 있습니다.");
        if (model.SchemaVersion != 1)
            throw new JsonException($"지원하지 않는 대본 버전 {model.SchemaVersion}");
        return model;
    }

    public DialogueScene GetScene(string id) =>
        Scenes.SingleOrDefault(scene => scene.Id == id)
        ?? throw new ArgumentException($"대본에 없는 장면 {id}", nameof(id));
}

public sealed record DialogueSpeaker(string Display);

public sealed record DialogueScene(
    string Id,
    string Mode,
    IReadOnlyList<DialogueEntry> Entries,
    IReadOnlyDictionary<string, IReadOnlyList<DialogueEntry>> Branches,
    string? Next,
    IReadOnlyList<DialogueEntry>? Outro = null);

public sealed record DialogueEntry(
    string Id,
    string Type,
    string? Speaker = null,
    string? Text = null,
    string? Cue = null,
    bool Auto = false,
    IReadOnlyList<DialogueOption>? Options = null);

public sealed record DialogueOption(string Id, int Key, string Text, string Branch, string Then);
