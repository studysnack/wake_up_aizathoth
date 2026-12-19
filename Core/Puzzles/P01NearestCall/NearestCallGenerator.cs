#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P01NearestCall;

/// <summary>난이도 한 단계: 판 크기, 종지기 수, 벽 수, 최소 호출 범위, 후보 판 수.</summary>
public sealed record NearestCallLevel(int Size, int Ringers, int Walls, int Lo, int Hi, int Attempts)
{
    /// <summary>본편 고정 난이도 `어려움` (D-30): 5×5, 종지기 3명, 벽 8칸, 최소 7~9회.</summary>
    public static readonly NearestCallLevel Hard = new(5, 3, 8, 7, 9, 160);
}

/// <summary>
/// 무작위 판을 여러 개 전수 탐색해 최단 해가 적고(되도록 하나) 첫눈에 안 풀리는 판을 고른다.
/// 참고 구현 `야!.html`의 makePuzzle()을 옮겼다. 시간 대신 시도 횟수로 끊어 같은 시드면 같은 판이 나온다.
/// </summary>
public static class NearestCallGenerator
{
    public static NearestCallPuzzle Generate(NearestCallLevel level, Random rng)
    {
        int n = level.Size, k = level.Ringers;
        int par = level.Lo + rng.Next(level.Hi - level.Lo + 1);
        (ClockYard Yard, int[] Start, int[] Home, double Ways, double Score)? best = null;
        for (int attempt = 0; best == null || attempt < level.Attempts; attempt++)
        {
            var cells = Enumerable.Range(0, n * n).ToList();
            GridMath.Shuffle(cells, rng);
            var yard = new ClockYard(n, n, cells.Take(level.Walls));
            if (!yard.Connected) continue;
            int m = yard.FreeCount;
            var order = Enumerable.Range(0, m).ToList();
            GridMath.Shuffle(order, rng);
            int[] start = order.Take(k).ToArray();
            var (dist, ways, queue) = NearestCallSolver.Explore(yard, start);
            var ok = new List<int[]>();
            double low = double.PositiveInfinity;
            foreach (int s in queue)
            {
                if (dist[s] > par) break;
                if (dist[s] < par || ways[s] > low) continue;
                int[] home = NearestCallSolver.Unpack(s, m, k);
                if (home.Any(start.Contains)) continue;
                if (ways[s] < low) { low = ways[s]; ok.Clear(); }
                ok.Add(home);
            }
            if (ok.Count == 0) continue;
            for (int z = 0; z < 40; z++)
            {
                int[] home = ok[rng.Next(ok.Count)];
                int easy = home.Where((h, i) => NearestCallRules.Reply(yard, start, h).Who == i).Count();
                double score = -Math.Log2(low) * 2 - easy * 3;
                if (best == null || score > best.Value.Score) best = (yard, start, home, low, score);
            }
        }
        var b = best!.Value;
        return new NearestCallPuzzle(b.Yard, b.Start.Select(i => b.Yard.Free[i]).ToArray(),
            b.Home.Select(i => b.Yard.Free[i]).ToArray(), par, (int)Math.Min(2, b.Ways));
    }
}
