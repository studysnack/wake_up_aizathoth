#nullable enable
using System;
using System.Collections.Generic;

namespace WakeUpAizathoth.Core.Puzzles.Common;

/// <summary>정사각·직사각 격자의 칸 번호(행 우선) 도우미. 이웃 순서는 위 → 오른쪽 → 아래 → 왼쪽이다.</summary>
public static class GridMath
{
    public static readonly (int Dr, int Dc)[] Directions = { (-1, 0), (0, 1), (1, 0), (0, -1) };

    public static int Row(int cell, int width) => cell / width;
    public static int Col(int cell, int width) => cell % width;

    public static IEnumerable<int> Neighbors(int cell, int width, int height)
    {
        int r = cell / width, c = cell % width;
        foreach (var (dr, dc) in Directions)
        {
            int nr = r + dr, nc = c + dc;
            if (nr >= 0 && nc >= 0 && nr < height && nc < width) yield return nr * width + nc;
        }
    }

    public static int Manhattan(int a, int b, int width) =>
        Math.Abs(a / width - b / width) + Math.Abs(a % width - b % width);

    public static void Shuffle<T>(IList<T> items, Random rng)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
