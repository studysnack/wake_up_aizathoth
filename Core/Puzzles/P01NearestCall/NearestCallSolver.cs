#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace WakeUpAizathoth.Core.Puzzles.P01NearestCall;

/// <summary>위치 튜플 BFS 결과: 최소 호출 수, 최단 해의 수(2에서 자름), 첫 호출 칸(판 칸 번호).</summary>
public readonly record struct NearestCallSolution(int MinCalls, int WaysCapped2, int FirstCell);

/// <summary>
/// 종지기별 위치 튜플을 하나의 정수로 묶어 BFS 한다. 참고 구현 `야!.html`의 explore()·remaining()을 옮겼다.
/// </summary>
public static class NearestCallSolver
{
    public static int Pack(IReadOnlyList<int> pos, int m)
    {
        int s = 0;
        foreach (int x in pos) s = s * m + x;
        return s;
    }

    public static int[] Unpack(int s, int m, int k)
    {
        var p = new int[k];
        for (int i = k - 1; i >= 0; i--) { p[i] = s % m; s /= m; }
        return p;
    }

    private static int[] Powers(int m, int k)
    {
        var pw = new int[k];
        for (int i = 0; i < k; i++) pw[i] = (int)Math.Pow(m, k - 1 - i);
        return pw;
    }

    /// <summary>시작에서 갈 수 있는 모든 상태의 최소 호출 수(dist, 못 가면 -1)와 최단 해의 수(ways), 방문 순서.</summary>
    public static (short[] Dist, double[] Ways, List<int> Order) Explore(ClockYard yard, IReadOnlyList<int> start)
    {
        int m = yard.FreeCount, k = start.Count, size = (int)Math.Pow(m, k);
        var dist = new short[size];
        Array.Fill(dist, (short)-1);
        var ways = new double[size];
        var pw = Powers(m, k);
        int first = Pack(start, m);
        var queue = new List<int> { first };
        dist[first] = 0;
        ways[first] = 1;
        for (int h = 0; h < queue.Count; h++)
        {
            int s = queue[h];
            int[] p = Unpack(s, m, k);
            short nd = (short)(dist[s] + 1);
            for (int c = 0; c < m; c++)
            {
                int b = ClockYard.Far, w = -1;
                for (int i = 0; i < k; i++)
                {
                    int x = yard.Dist[p[i]][c];
                    if (x < b) { b = x; w = i; }
                    else if (x == b) w = -1;
                }
                if (w < 0 || b == 0 || b == ClockYard.Far) continue;
                int t = s + (c - p[w]) * pw[w];
                if (dist[t] < 0) { dist[t] = nd; ways[t] = ways[s]; queue.Add(t); }
                else if (dist[t] == nd) ways[t] += ways[s];
            }
        }
        return (dist, ways, queue);
    }

    /// <summary>집 배치에서 거꾸로: 모든 상태에서 끝까지 남은 최소 호출 수. -1이면 거기서는 끝낼 수 없다.</summary>
    public static short[] Remaining(ClockYard yard, IReadOnlyList<int> home)
    {
        int m = yard.FreeCount, k = home.Count, size = (int)Math.Pow(m, k);
        var left = new short[size];
        Array.Fill(left, (short)-1);
        var pw = Powers(m, k);
        int goal = Pack(home, m);
        var queue = new List<int> { goal };
        left[goal] = 0;
        for (int h = 0; h < queue.Count; h++)
        {
            int s = queue[h];
            int[] p = Unpack(s, m, k);
            short nd = (short)(left[s] + 1);
            for (int w = 0; w < k; w++)
            {
                // 마지막에 w가 c로 왔다면, 그 전에는 다른 종지기보다 c에 가까운 x에 있었다.
                int c = p[w], b = ClockYard.Far;
                for (int i = 0; i < k; i++) if (i != w) b = Math.Min(b, yard.Dist[p[i]][c]);
                for (int x = 0; x < m; x++)
                {
                    if (x == c || yard.Dist[x][c] >= b) continue;
                    int t = s + (x - c) * pw[w];
                    if (left[t] < 0) { left[t] = nd; queue.Add(t); }
                }
            }
        }
        return left;
    }

    /// <summary>현재 배치(pos)에서 남은 최소 호출 수를 1 줄이는 첫 호출 칸(빈칸 순번). 없으면 -1.</summary>
    public static int NextCall(ClockYard yard, short[] left, IReadOnlyList<int> pos)
    {
        int m = yard.FreeCount;
        int t = left[Pack(pos, m)];
        if (t <= 0) return -1;
        var p = pos.ToArray();
        for (int c = 0; c < m; c++)
        {
            var r = NearestCallRules.Reply(yard, pos, c);
            if (r.Who < 0 || r.Distance == 0) continue;
            int old = p[r.Who];
            p[r.Who] = c;
            bool ok = left[Pack(p, m)] == t - 1;
            p[r.Who] = old;
            if (ok) return c;
        }
        return -1;
    }

    /// <summary>
    /// pos에서 끝까지 가는 최소 호출 순서의 수(2에서 자른다). 1이면 "가장 짧은 길은 딱 하나"(spec §5 P01).
    /// 이미 끝났으면 1, 막다른 길이면 0.
    /// </summary>
    public static int CountShortest(ClockYard yard, short[] left, IReadOnlyList<int> pos)
    {
        var memo = new Dictionary<int, int>();
        int Count(int[] p)
        {
            int m = yard.FreeCount, key = Pack(p, m), t = left[key];
            if (t == 0) return 1;
            if (t < 0) return 0;
            if (memo.TryGetValue(key, out int known)) return known;
            int total = 0;
            for (int c = 0; c < m && total < 2; c++)
            {
                var r = NearestCallRules.Reply(yard, p, c);
                if (r.Who < 0 || r.Distance == 0) continue;
                int old = p[r.Who];
                p[r.Who] = c;
                if (left[Pack(p, m)] == t - 1) total = Math.Min(2, total + Count(p));
                p[r.Who] = old;
            }
            memo[key] = total;
            return total;
        }
        return Count(pos.ToArray());
    }

    /// <summary>판 칸 번호로 받은 시작·집 배치를 푼다. 풀 수 없으면 MinCalls = -1.</summary>
    public static NearestCallSolution Solve(ClockYard yard, IReadOnlyList<int> startCells, IReadOnlyList<int> homeCells)
    {
        var start = startCells.Select(yard.IndexOf).ToArray();
        var home = homeCells.Select(yard.IndexOf).ToArray();
        var (dist, ways, _) = Explore(yard, start);
        int goal = Pack(home, yard.FreeCount);
        if (dist[goal] < 0) return new NearestCallSolution(-1, 0, -1);
        var left = Remaining(yard, home);
        int first = NextCall(yard, left, start);
        return new NearestCallSolution(dist[goal], (int)Math.Min(2, ways[goal]), first < 0 ? -1 : yard.Free[first]);
    }
}
