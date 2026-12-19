#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace WakeUpAizathoth.Core.Puzzles.P04FoldScore;

/// <summary>악보 띠 한 판. 0-based 박 번호. Holes[i]는 찢어진 칸, MinFolds는 최소 접기 수.</summary>
public sealed class ScoreBoard
{
    public int Length { get; }
    public bool[] Holes { get; }
    public int Start { get; }
    public int Goal { get; }
    public int MinFolds { get; }

    public ScoreBoard(int length, IEnumerable<int> holes, int start, int goal, int minFolds = -1)
    {
        Length = length;
        Holes = new bool[length];
        foreach (int h in holes) Holes[h] = true;
        Start = start;
        Goal = goal;
        MinFolds = minFolds;
    }
}

/// <summary>난이도: 박 수, 폭 범위.</summary>
public sealed record FoldScoreLevel(int Length, int Lo, int Hi)
{
    /// <summary>본편 고정 난이도 `어려움` (D-30): 48박, 폭 4~10, 최소 4회.</summary>
    public static readonly FoldScoreLevel Hard = new(48, 4, 10);
}

/// <summary>
/// 참고 구현 `자벌레.html`의 BANK[2](어려움, 30판)를 그대로 옮겼다. 한 줄 형식은 `구멍비트(16진).시작.목표.최소접기`.
/// </summary>
public static class ScoreBank
{
    public static readonly string[] Hard =
    {
        "d4f3f7320eda.4.42.4", "2f7e3237c6b5.1.46.4", "93ae7b3d5de3.9.32.4", "d03b5a57ce9d.9.46.4", "34cf17e5b952.4.40.4",
        "5b7b9562e2ac.8.41.4", "ab2f7223b6b5.5.46.4", "f88acbe8fba1.5.27.4", "38987ef59cc7.1.28.4", "b5b7e83b0f71.4.40.4",
        "639ef8e2eecb.0.45.4", "1c5dba7bdd66.1.47.4", "d136fdeba570.6.29.4", "7cfd0b3cea56.7.37.4", "a6bcb28bfe5a.1.45.4",
        "4eae6eaafd11.9.27.4", "7534fbd36e5a.6.45.4", "11379ea75f6a.0.45.4", "c3a6ffb34f2e.9.47.4", "610afefd8dd9.10.42.4",
        "4b79e6cdbf9a.3.45.4", "87f7bc9a27db.2.45.4", "a8ffacd539e8.1.28.4", "645fd96f2793.3.41.4", "feccdff495a.11.40.4",
        "4e3dabeae29d.0.29.4", "b7faa4975db.5.45.4", "534755bd3d56.0.40.4", "1d7d378fdc72.6.47.4", "1b7af674da8e.5.34.4",
    };

    /// <summary>한 줄을 판으로 읽는다. 구멍 비트는 앞자리 0을 떼고 길이에 맞춰 왼쪽을 0으로 채운다(참고 구현 load()).</summary>
    public static ScoreBoard Load(string entry, int length)
    {
        string[] part = entry.Split('.');
        var bits = new StringBuilder();
        foreach (char ch in part[0]) bits.Append(Convert.ToString(Convert.ToInt32(ch.ToString(), 16), 2).PadLeft(4, '0'));
        string b = bits.ToString().TrimStart('0').PadLeft(length, '0');
        if (b.Length != length) throw new FormatException($"구멍 비트가 {length}박보다 깁니다: {entry}");
        var holes = Enumerable.Range(0, length).Where(i => b[i] == '1');
        return new ScoreBoard(length, holes, int.Parse(part[1]), int.Parse(part[2]), int.Parse(part[3]));
    }

    public static ScoreBoard LoadHard(int id) => Load(Hard[id], FoldScoreLevel.Hard.Length);
}
