using System;
using System.Collections.Generic;

namespace WakeUpAizathoth.Core.Progress;

/// <summary>
/// 장면 진입 편성 [bell, box, organ, piano] (기획서 §6, ARCHITECTURE §4).
/// 퍼즐 장면은 매니페스트 stages[].on_enter, 나머지는 아래 상수 표(HANDOFF Q-08 승인 전까지 상수).
/// Practice는 퍼즐의 "입장 당시 편성"을 그대로 쓴다(기획서 §4.2). 타이틀 정책은 Q-03·Q-04 기본값.
/// </summary>
public sealed class ArrangementRules
{
    public static readonly IReadOnlyDictionary<string, int[]> SceneMusic = new Dictionary<string, int[]>
    {
        ["T0"] = new[] { 1, 1, 1, 1 },
        ["C01"] = new[] { 0, 0, 0, 1 },
        ["C02"] = new[] { 1, 1, 1, 1 },
        ["D01"] = new[] { 1, 1, 1, 1 },
        ["D02"] = new[] { 1, 1, 1, 1 },
        ["D03"] = new[] { 1, 1, 1, 1 },
        ["E01"] = new[] { 0, 0, 0, 0 },
        ["T1"] = new[] { 0, 0, 0, 0 },
    };

    private readonly ManifestModel _manifest;

    public ArrangementRules(ManifestModel manifest)
    {
        _manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
    }

    /// <summary>장면에 들어갈 때 적용할 편성. 반환 배열은 호출자가 바꿔도 되는 사본이다.</summary>
    public int[] For(string sceneId, RouteMode mode)
    {
        if (!StoryOrder.IsKnown(sceneId))
        {
            throw new ArgumentException($"unknown scene id '{sceneId}'", nameof(sceneId));
        }

        if (StoryOrder.IsPuzzle(sceneId))
        {
            StageModel stage = _manifest.FindStage(sceneId)
                ?? throw new InvalidOperationException($"manifest has no stage '{sceneId}'");
            return (int[])stage.OnEnter.Clone();
        }

        if (mode == RouteMode.Practice && !StoryOrder.IsTitle(sceneId))
        {
            throw new InvalidOperationException($"Practice mode only visits puzzles and the title, not '{sceneId}'");
        }

        if (sceneId == "E01" && _manifest.Ending?.OnEnter != null)
        {
            return (int[])_manifest.Ending.OnEnter.Clone();
        }

        return (int[])SceneMusic[sceneId].Clone();
    }
}
