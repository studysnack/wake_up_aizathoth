using System;
using System.Collections.Generic;

namespace WakeUpAizathoth.Core.Progress;

/// <summary>본편(Story)과 엔딩 후 퍼즐 다시 보기(Practice). Practice는 progress.json을 쓰지 않는다.</summary>
public enum RouteMode
{
    Story,
    Practice,
}

/// <summary>장면 ID가 속한 물리 화면 (ARCHITECTURE §1 표).</summary>
public enum ScreenKind
{
    Title,
    Opening,
    InGame,
}

/// <summary>기획서 §7.2 story_order와 장면 분류. 장면 ID 철자는 AGENTS.md §1을 따른다.</summary>
public static class StoryOrder
{
    public const string TitleAsleep = "T0";
    public const string TitleAwake = "T1";
    public const string FirstStoryScene = "C01";

    private static readonly string[] Ids = { "T0", "C01", "C02", "D01", "D02", "D03", "P01", "P02", "P03", "P04", "E01", "T1" };
    private static readonly string[] PuzzleIds = { "P01", "P02", "P03", "P04" };

    public static IReadOnlyList<string> All => Ids;

    public static IReadOnlyList<string> Puzzles => PuzzleIds;

    public static bool IsKnown(string sceneId) => Array.IndexOf(Ids, sceneId) >= 0;

    public static bool IsPuzzle(string sceneId) => Array.IndexOf(PuzzleIds, sceneId) >= 0;

    public static bool IsTitle(string sceneId) => sceneId == TitleAsleep || sceneId == TitleAwake;

    /// <summary>체크포인트로 저장할 수 있는 장면: 타이틀을 뺀 본편 장면(C01~E01).</summary>
    public static bool IsCheckpoint(string sceneId) => IsKnown(sceneId) && !IsTitle(sceneId);

    public static ScreenKind ScreenOf(string sceneId)
    {
        if (!IsKnown(sceneId))
        {
            throw new ArgumentException($"unknown scene id '{sceneId}'", nameof(sceneId));
        }

        if (IsTitle(sceneId))
        {
            return ScreenKind.Title;
        }

        return sceneId == "C01" || sceneId == "C02" ? ScreenKind.Opening : ScreenKind.InGame;
    }

    /// <summary>story_order에서 다음 장면. T1 다음은 없다(null).</summary>
    public static string Next(string sceneId)
    {
        int index = Array.IndexOf(Ids, sceneId);
        if (index < 0)
        {
            throw new ArgumentException($"unknown scene id '{sceneId}'", nameof(sceneId));
        }

        return index + 1 < Ids.Length ? Ids[index + 1] : null;
    }
}
