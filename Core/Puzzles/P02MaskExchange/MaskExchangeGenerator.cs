#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P02MaskExchange;

/// <summary>난이도 한 단계: 판 크기, 인형 수, 기둥 수, 최소 교환 범위, 길이 막혀 늘어난 최소 교환 수.</summary>
public sealed record MaskExchangeLevel(int Size, int Dolls, int Walls, int Lo, int Hi, int Gap)
{
    /// <summary>본편 고정 난이도 `어려움` (D-30): 6×6, 나 + 인형 4명, 기둥 12칸, 최소 8~10회.</summary>
    public static readonly MaskExchangeLevel Hard = new(6, 4, 12, 8, 10, 3);
}

/// <summary>참고 구현 `앗!.html`의 makePuzzle()을 옮겼다. 인형끼리는 3칸 이상 떨어뜨려 조명이 겹치지 않는다.</summary>
public static class MaskExchangeGenerator
{
    public static MaskExchangePuzzle Generate(MaskExchangeLevel level, Random rng)
    {
        int n = level.Size;
        for (;;)
        {
            var cells = Enumerable.Range(0, n * n).ToList();
            GridMath.Shuffle(cells, rng);
            var people = new List<int>();
            foreach (int p in cells)
                if (people.Count < level.Dolls && people.All(q => GridMath.Manhattan(p, q, n) >= 3)) people.Add(p);
            if (people.Count < level.Dolls) continue;
            var board = new BallroomBoard(n, people, cells.Where(p => !people.Contains(p)).Take(level.Walls));
            if (!board.IsPlayable()) continue;
            var starts = board.FreeCells.Where(p => board.Zone[p] < 0).ToList();
            if (starts.Count == 0) continue;
            int me = starts[rng.Next(starts.Count)];
            int par = level.Lo + rng.Next(level.Hi - level.Lo + 1);
            string id = Masks.Key(Masks.Identity(level.Dolls + 1));
            var ok = new List<int[]>();
            foreach (var (h, d) in MaskExchangeSolver.Reachable(board, me, id).OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => (kv.Key, kv.Value)))
            {
                if (d != par) continue;
                int[] s = Masks.Inverse(Masks.FromKey(h));
                if (d - Masks.Ideal(s) >= level.Gap && s.Where((x, i) => x == i).Count() < 2) ok.Add(s);
            }
            if (ok.Count > 0) return new MaskExchangePuzzle(board, me, ok[rng.Next(ok.Count)], par);
        }
    }
}
