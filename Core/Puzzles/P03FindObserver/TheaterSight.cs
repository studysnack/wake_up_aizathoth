#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace WakeUpAizathoth.Core.Puzzles.P03FindObserver;

/// <summary>P03 소극장 평면도. Cells[칸] = 0 빈칸, 1 상아 석상, 2 진홍 석상(검증판은 3 이상 종류도 쓴다).</summary>
public sealed class TheaterBoard
{
    public int Size { get; }
    public int[] Cells { get; }

    public TheaterBoard(int size, IReadOnlyList<int> cells)
    {
        if (cells.Count != size * size) throw new ArgumentException("칸 수가 판 크기와 다릅니다.");
        Size = size;
        Cells = cells.ToArray();
    }

    /// <summary>문자 판(`.` 빈칸, 그 밖의 글자는 legend 순서대로 1, 2, 3…)을 읽는다.</summary>
    public static TheaterBoard Parse(IReadOnlyList<string> rows, string legend)
    {
        int n = rows.Count;
        var cells = rows.SelectMany(r => r.Select(ch => ch == '.' ? 0 : legend.IndexOf(ch) + 1)).ToArray();
        return new TheaterBoard(n, cells);
    }

    public bool InBounds(int r, int c) => r >= 0 && c >= 0 && r < Size && c < Size;
    public bool IsEmpty(int cell) => Cells[cell] == 0;
    public int Cell(int x, int y) => y * Size + x;
}

/// <summary>사진에 보이는 석상: F칸 앞, 오른쪽으로 S칸, 종류 Kind, 가려지지 않은 비율 Visible(0~1).</summary>
public readonly record struct SeenStatue(int Forward, int Side, int Kind, double Visible);

/// <summary>관측자 자리: 칸과 바라보는 방향(0 북·위, 1 동·오른쪽, 2 남·아래, 3 서·왼쪽).</summary>
public readonly record struct Spot(int Cell, int Dir);

/// <summary>
/// 원근 부채꼴 시야. f칸 앞에서는 좌우 [-f, +f]칸이 보이고, 가까운 석상이 각도 구간으로 먼 석상을 가린다.
/// 참고 구현 `어디게.html`의 sight()를 옮겼다(D-30: 시야 4칸, 반너비 0.28, 20등분).
/// </summary>
public static class TheaterSight
{
    public const int Depth = 4;
    public const double HalfWidth = 0.28;
    public const int Rays = 20;
    public static readonly string[] DirNames = { "북", "동", "남", "서" };
    private static readonly (int Dr, int Dc)[] Dir = { (-1, 0), (0, 1), (1, 0), (0, -1) };

    /// <summary>cell에서 dir를 볼 때 f칸 앞, 오른쪽 s칸의 판 칸 번호. 판 밖이면 -1(바닥 없음, 아무것도 없음).</summary>
    public static int Project(TheaterBoard board, int cell, int dir, int f, int s)
    {
        var (a, b) = Dir[dir];
        var (e, g) = Dir[(dir + 1) % 4];
        int r = cell / board.Size + a * f + e * s, c = cell % board.Size + b * f + g * s;
        return board.InBounds(r, c) ? r * board.Size + c : -1;
    }

    /// <summary>시야 안의 모든 석상(가림 무시, 그리기용). 먼 것부터.</summary>
    public static List<SeenStatue> InFan(TheaterBoard board, int cell, int dir)
    {
        var all = new List<SeenStatue>();
        for (int f = Depth; f >= 1; f--)
            for (int s = -f; s <= f; s++)
            {
                int p = Project(board, cell, dir, f, s);
                if (p >= 0 && board.Cells[p] != 0) all.Add(new SeenStatue(f, s, board.Cells[p], 1));
            }
        return all;
    }

    /// <summary>사진에 실제로 보이는 석상(조금이라도 보이는 것만), 가까운 것부터.</summary>
    public static List<SeenStatue> Take(TheaterBoard board, int cell, int dir)
    {
        var raw = new List<SeenStatue>();
        for (int f = 1; f <= Depth; f++)
            for (int s = -f; s <= f; s++)
            {
                int p = Project(board, cell, dir, f, s);
                if (p >= 0 && board.Cells[p] != 0) raw.Add(new SeenStatue(f, s, board.Cells[p], 0));
            }
        var result = new List<SeenStatue>();
        foreach (var o in raw)
        {
            int free = 0;
            for (int i = 0; i < Rays; i++)
            {
                double x = (o.Side - HalfWidth + HalfWidth * 2 * (i + 0.5) / Rays) / o.Forward;
                if (!raw.Any(q => q.Forward < o.Forward && Math.Abs(x * q.Forward - q.Side) < HalfWidth)) free++;
            }
            if (free > 0) result.Add(o with { Visible = free / (double)Rays });
        }
        return result;
    }

    public static string Code(IEnumerable<SeenStatue> photo) => string.Join("|", photo.Select(o => $"{o.Forward},{o.Side},{o.Kind}"));

    /// <summary>두 사진이 같은 석상을 담은 비율(오답 비교·헷갈림 측정용).</summary>
    public static double Like(IReadOnlyList<SeenStatue> a, IReadOnlyList<SeenStatue> b)
    {
        var keys = new HashSet<(int, int, int)>(b.Select(o => (o.Forward, o.Side, o.Kind)));
        return a.Count(o => keys.Contains((o.Forward, o.Side, o.Kind))) / (double)Math.Max(Math.Max(a.Count, b.Count), 1);
    }
}

/// <summary>사진 하나에 대응하는 (빈칸 × 4방향) 자리를 센다. 1이어야 유일해.</summary>
public static class UniqueSolutionValidator
{
    public static List<Spot> Matches(TheaterBoard board, IReadOnlyList<SeenStatue> photo)
    {
        string code = TheaterSight.Code(photo);
        var found = new List<Spot>();
        for (int p = 0; p < board.Cells.Length; p++)
        {
            if (!board.IsEmpty(p)) continue;
            for (int d = 0; d < 4; d++)
                if (TheaterSight.Code(TheaterSight.Take(board, p, d)) == code) found.Add(new Spot(p, d));
        }
        return found;
    }

    public static int Count(TheaterBoard board, IReadOnlyList<SeenStatue> photo) => Matches(board, photo).Count;
}
