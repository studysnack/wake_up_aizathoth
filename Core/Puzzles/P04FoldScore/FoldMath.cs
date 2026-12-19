#nullable enable
using System.Collections.Generic;

namespace WakeUpAizathoth.Core.Puzzles.P04FoldScore;

/// <summary>
/// 지그재그 접기 좌표. 짝수 행은 왼쪽→오른쪽, 홀수 행은 오른쪽→왼쪽.
/// 기획서 §5 구현식: 1-based 번호 i에 대해 r = (i-1)/w, c = (i-1)%w, 짝수 행 x = c, 홀수 행 x = w-1-c.
/// </summary>
public static class FoldMath
{
    /// <summary>0-based 박 i의 (행, 열).</summary>
    public static (int Row, int X) At(int i, int w)
    {
        int r = i / w, k = i % w;
        return (r, r % 2 == 1 ? w - 1 - k : k);
    }

    /// <summary>기획서 표기(1-based 박 번호)의 (행, x).</summary>
    public static (int Row, int X) Coord(int beat, int w) => At(beat - 1, w);

    /// <summary>(행, 열) 자리의 0-based 박 번호.</summary>
    public static int Index(int r, int c, int w) => r * w + (r % 2 == 1 ? w - 1 - c : c);

    /// <summary>폭 w로 접었을 때 박 i의 상하좌우 이웃(0-based). 마지막 행이 덜 찬 경우 없는 칸은 뺀다.</summary>
    public static List<int> Near(int i, int w, int n)
    {
        var (r, c) = At(i, w);
        var o = new List<int>(4);
        foreach (var (a, b) in new[] { (-1, 0), (0, 1), (1, 0), (0, -1) })
        {
            int R = r + a, C = c + b;
            if (R < 0 || C < 0 || C >= w) continue;
            int j = Index(R, C, w);
            if (j < n) o.Add(j);
        }
        return o;
    }

    /// <summary>맨해튼 거리 1이면 인접(폭 w).</summary>
    public static bool Adjacent(int i, int j, int w)
    {
        var (r1, c1) = At(i, w);
        var (r2, c2) = At(j, w);
        return System.Math.Abs(r1 - r2) + System.Math.Abs(c1 - c2) == 1;
    }
}
