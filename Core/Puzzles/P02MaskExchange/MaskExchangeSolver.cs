#nullable enable
using System;
using System.Collections.Generic;

namespace WakeUpAizathoth.Core.Puzzles.P02MaskExchange;

/// <summary>
/// 남은 최소 교환 수와 다음에 갈 칸(먼저 들어설 조명 칸, 같은 조명이면 한 걸음 떨어질 칸).
/// TouchCells는 최소 해에서 차례로 들어서는 조명 칸 전체, Path는 그 해의 걸음 전체(출발 칸 제외).
/// </summary>
public readonly record struct MaskHint(int Left, int NextCell, IReadOnlyList<int> TouchCells, IReadOnlyList<int> Path);

/// <summary>
/// 교환 수가 적은 순서로 (내 위치, 가면 배치) 상태를 훑는다. 참고 구현 `앗!.html`의 search()를 옮겼다.
/// </summary>
public static class MaskExchangeSolver
{
    private static string Key(int cell, string hats) => cell + ":" + hats;

    /// <summary>goal까지의 최소 교환 수와 힌트 칸. 갈 수 없으면 null.</summary>
    public static MaskHint? Search(BallroomBoard board, int from, string hats, string goal)
    {
        var (hint, _) = Run(board, from, hats, goal);
        return hint;
    }

    /// <summary>시작에서 닿는 모든 가면 배치의 최소 교환 수(생성기용).</summary>
    public static Dictionary<string, int> Reachable(BallroomBoard board, int from, string hats) => Run(board, from, hats, null).First;

    private static (MaskHint? Hint, Dictionary<string, int> First) Run(BallroomBoard board, int from, string hats, string? goal)
    {
        var seen = new Dictionary<string, (string Prev, int Cell)?> { [Key(from, hats)] = null };
        var first = new Dictionary<string, int>();
        var layer = new List<(int Cell, string Hats)> { (from, hats) };
        for (int d = 0; layer.Count > 0; d++)
        {
            var cur = layer;
            for (int i = 0; i < cur.Count; i++)
            {
                var (c, h) = cur[i];
                first.TryAdd(h, d);
                if (h == goal)
                {
                    string k = Key(c, h);
                    int next = -1, before = -1;
                    var touches = new List<int>();
                    var path = new List<int>();
                    while (seen[k] is { } link)
                    {
                        path.Insert(0, int.Parse(k.Split(':')[0]));
                        if (link.Cell >= 0)
                        {
                            next = link.Cell;
                            before = int.Parse(link.Prev.Split(':')[0]);
                            touches.Insert(0, link.Cell);
                        }
                        k = link.Prev;
                    }
                    // 같은 인형을 다시 스쳐야 하면 먼저 한 걸음 떨어질 칸을 알려준다.
                    int tip = next >= 0 && board.Zone[next] == board.Zone[from] ? before : next;
                    return (new MaskHint(d, tip, touches, path), first);
                }
                foreach (int x in board.Neighbors(c))
                {
                    if (!board.IsFree(x) || board.Touches(c, x)) continue;
                    string k = Key(x, h);
                    if (seen.ContainsKey(k)) continue;
                    seen[k] = (Key(c, h), -1);
                    cur.Add((x, h));
                }
            }
            layer = new List<(int, string)>();
            foreach (var (c, h) in cur)
                foreach (int x in board.Neighbors(c))
                {
                    if (!board.IsFree(x) || !board.Touches(c, x)) continue;
                    string r = Masks.Key(Masks.Swap(Masks.FromKey(h), board.Zone[x]));
                    string k = Key(x, r);
                    if (seen.ContainsKey(k)) continue;
                    seen[k] = (Key(c, h), x);
                    layer.Add((x, r));
                }
        }
        return (null, first);
    }
}
