#nullable enable
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P01NearestCall;

/// <summary>
/// P01 종시계 내부 격자. 벽이 아닌 칸(빈칸)만 번호를 매기고, 빈칸끼리의 상하좌우 걸음 수를 미리 잰다.
/// 종지기의 위치는 내부적으로 빈칸 순번(free index)으로 다룬다. 참고 구현 `야!.html`의 yard()를 옮겼다.
/// </summary>
public sealed class ClockYard
{
    public const int Far = 99;

    private readonly HashSet<int> _walls;
    private readonly Dictionary<int, int> _indexOf = new();

    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<int> Walls { get; }
    /// <summary>빈칸 순번 → 판 칸 번호.</summary>
    public int[] Free { get; }
    /// <summary>빈칸 순번별 이웃(빈칸 순번), 위 → 아래 → 왼쪽 → 오른쪽 순서는 참고 구현과 같다.</summary>
    public int[][] Adj { get; }
    /// <summary>빈칸 순번 a에서 b까지의 걸음 수. 닿을 수 없으면 Far.</summary>
    public int[][] Dist { get; }

    public ClockYard(int width, int height, IEnumerable<int> wallCells)
    {
        Width = width;
        Height = height;
        _walls = new HashSet<int>(wallCells.Where(p => p >= 0 && p < width * height));
        Walls = _walls.OrderBy(p => p).ToArray();
        Free = Enumerable.Range(0, width * height).Where(p => !_walls.Contains(p)).ToArray();
        for (int i = 0; i < Free.Length; i++) _indexOf[Free[i]] = i;
        Adj = Free.Select(p =>
        {
            int c = p % width;
            var o = new List<int>(4);
            if (_indexOf.TryGetValue(p - width, out int up)) o.Add(up);
            if (_indexOf.TryGetValue(p + width, out int down)) o.Add(down);
            if (c > 0 && _indexOf.TryGetValue(p - 1, out int left)) o.Add(left);
            if (c < width - 1 && _indexOf.TryGetValue(p + 1, out int right)) o.Add(right);
            return o.ToArray();
        }).ToArray();
        Dist = new int[Free.Length][];
        for (int s = 0; s < Free.Length; s++)
        {
            var d = Enumerable.Repeat(Far, Free.Length).ToArray();
            var q = new List<int> { s };
            d[s] = 0;
            for (int h = 0; h < q.Count; h++)
                foreach (int v in Adj[q[h]])
                    if (d[v] == Far) { d[v] = d[q[h]] + 1; q.Add(v); }
            Dist[s] = d;
        }
    }

    public int FreeCount => Free.Length;
    public bool IsWall(int cell) => _walls.Contains(cell);
    public bool IsFree(int cell) => _indexOf.ContainsKey(cell);
    public int IndexOf(int cell) => _indexOf.TryGetValue(cell, out int i) ? i : -1;
    public bool Connected => Free.Length > 0 && Dist[0].All(d => d != Far);
    public int Row(int cell) => GridMath.Row(cell, Width);
    public int Col(int cell) => GridMath.Col(cell, Width);
}

/// <summary>호출 한 번의 응답. Who는 오는 종지기(동률·도달 불가면 -1), Distance는 걸음 수, Tied는 가장 가까운 종지기들.</summary>
public readonly record struct CallReply(int Who, int Distance, int[] Tied);

public static class NearestCallRules
{
    /// <summary>빈칸 순번 c를 부를 때 누가 오는지. pos는 종지기별 빈칸 순번.</summary>
    public static CallReply Reply(ClockYard yard, IReadOnlyList<int> pos, int c)
    {
        int best = ClockYard.Far;
        var tied = new List<int>();
        for (int i = 0; i < pos.Count; i++)
        {
            int x = yard.Dist[pos[i]][c];
            if (x < best) { best = x; tied.Clear(); tied.Add(i); }
            else if (x == best) tied.Add(i);
        }
        int who = tied.Count == 1 && best != ClockYard.Far ? tied[0] : -1;
        return new CallReply(who, best, tied.ToArray());
    }

    /// <summary>a에서 c까지 최단 경로(빈칸 순번). 갈림길에서는 이웃 순서상 먼저인 칸을 고른다.</summary>
    public static List<int> Route(ClockYard yard, int a, int c)
    {
        var r = new List<int> { a };
        if (yard.Dist[a][c] == ClockYard.Far) return r;
        while (a != c)
        {
            int cur = a;
            a = yard.Adj[cur].First(v => yard.Dist[v][c] == yard.Dist[cur][c] - 1);
            r.Add(a);
        }
        return r;
    }
}
