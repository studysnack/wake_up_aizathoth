#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P02MaskExchange;

/// <summary>
/// P02 오르골 무도회장. 인형(People)이 선 칸과 기둥(Walls)은 밟을 수 없다.
/// 인형과 맞닿은 빈칸은 그 인형의 조명(Zone) 안이다. 참고 구현 `앗!.html`의 yard()를 옮겼다.
/// </summary>
public sealed class BallroomBoard
{
    private readonly HashSet<int> _free;

    public int Size { get; }
    public IReadOnlyList<int> People { get; }
    public IReadOnlyList<int> Walls { get; }
    /// <summary>칸별 조명 주인(인형 번호), 조명 밖이면 -1.</summary>
    public int[] Zone { get; }

    public BallroomBoard(int size, IReadOnlyList<int> people, IEnumerable<int> walls)
    {
        Size = size;
        People = people.ToArray();
        Walls = walls.Where(p => !people.Contains(p)).Distinct().OrderBy(p => p).ToArray();
        _free = new HashSet<int>(Enumerable.Range(0, size * size).Where(p => !People.Contains(p) && !Walls.Contains(p)));
        Zone = Enumerable.Repeat(-1, size * size).ToArray();
        foreach (int p in _free)
            Zone[p] = People.Select((q, i) => (q, i)).Where(t => Neighbors(t.q).Contains(p)).Select(t => t.i).DefaultIfEmpty(-1).First();
    }

    public int PersonCount => People.Count;
    public IEnumerable<int> FreeCells => _free.OrderBy(p => p);
    public bool IsFree(int cell) => _free.Contains(cell);
    public bool IsWall(int cell) => Walls.Contains(cell);
    public int PersonAt(int cell) => People.ToList().IndexOf(cell);

    /// <summary>위 → 오른쪽 → 아래 → 왼쪽 순서의 이웃 칸.</summary>
    public IEnumerable<int> Neighbors(int cell) => GridMath.Neighbors(cell, Size, Size);

    /// <summary>a에서 b로 한 걸음 옮길 때 조명 밖(또는 다른 조명)에서 새 조명 안으로 들어서는가.</summary>
    public bool Touches(int a, int b) => Zone[b] >= 0 && Zone[b] != Zone[a];

    /// <summary>모든 빈칸이 이어져 있고 모든 인형에게 들어설 조명 칸이 있는가.</summary>
    public bool IsPlayable()
    {
        var open = FreeCells.ToList();
        if (open.Count == 0) return false;
        var seen = new HashSet<int> { open[0] };
        var queue = new Queue<int>(seen);
        while (queue.Count > 0)
            foreach (int x in Neighbors(queue.Dequeue()))
                if (IsFree(x) && seen.Add(x)) queue.Enqueue(x);
        return seen.Count == open.Count && Enumerable.Range(0, PersonCount).All(i => open.Any(p => Zone[p] == i));
    }
}

/// <summary>가면 배치 도우미. hats[0]은 내가 쓴 가면, hats[i+1]은 인형 i의 가면. hats[i] == i이면 제 가면.</summary>
public static class Masks
{
    public static int[] Swap(IReadOnlyList<int> hats, int person)
    {
        var a = hats.ToArray();
        (a[0], a[person + 1]) = (a[person + 1], a[0]);
        return a;
    }

    public static bool AllMatch(IReadOnlyList<int> hats)
    {
        for (int i = 0; i < hats.Count; i++) if (hats[i] != i) return false;
        return true;
    }

    public static string Key(IReadOnlyList<int> hats) => string.Concat(hats.Select(h => (char)('0' + h)));
    public static int[] FromKey(string key) => key.Select(ch => ch - '0').ToArray();
    public static int[] Identity(int count) => Enumerable.Range(0, count).ToArray();

    /// <summary>길이 막히지 않았다면 필요했을 최소 교환 수(참고 구현 ideal()).</summary>
    public static int Ideal(IReadOnlyList<int> h)
    {
        int s = 0;
        var v = new bool[h.Count];
        for (int i = 0; i < h.Count; i++)
        {
            if (v[i] || h[i] == i) continue;
            int len = 0, j = i;
            while (!v[j]) { v[j] = true; len++; j = h[j]; }
            s += len + (i != 0 ? 1 : -1);
        }
        return s;
    }

    public static int[] Inverse(IReadOnlyList<int> h)
    {
        var s = new int[h.Count];
        for (int i = 0; i < h.Count; i++) s[i] = h.ToList().IndexOf(i);
        return s;
    }
}
