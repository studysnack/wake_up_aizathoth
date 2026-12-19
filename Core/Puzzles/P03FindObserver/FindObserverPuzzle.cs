#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P03FindObserver;

public enum GuessOutcome
{
    /// <summary>맞혔다. 다음 자리로 옮긴다.</summary>
    Correct,
    /// <summary>마지막(세 번째) 정답. 해결.</summary>
    Solved,
    /// <summary>틀렸다. 같은 사진 유지, 그 칸은 다시 고를 수 없다.</summary>
    Wrong,
    /// <summary>세 번째 오답. 실패 창 → 재도전.</summary>
    Failed,
    /// <summary>석상 칸, 이미 틀린 칸, 힌트로 지운 칸, 끝난 판.</summary>
    Blocked,
}

public readonly record struct GuessResult(GuessOutcome Outcome, Spot Answer, Spot? Compare);

/// <summary>난이도: 판 크기, 석상 수, 사진에 보여야 할 최소 석상 수.</summary>
public sealed record FindObserverLevel(int Size, int Statues, int MinVisible)
{
    /// <summary>본편 고정 난이도 `어려움` (D-30): 7×7, 석상 15개, 최소 4개 보임, 3승/3패(사용자 지시로 5승 → 3승, D-32).</summary>
    public static readonly FindObserverLevel Hard = new(7, 15, 4);
}

/// <summary>
/// P03 · 눈을 감은 관객. 1인칭 사진을 보고 관측자가 선 빈칸을 찍는다. 3번 맞히면 해결, 누적 3번 틀리면 실패.
/// 참고 구현 `어디게.html`의 규칙(2단계 힌트, 판 90° 돌리기, 지옥 모드 좌우 반전 표시 플래그 포함).
/// </summary>
public sealed class FindObserverPuzzle
{
    /// <summary>맞힐 자리 수. 기획서는 5였으나 사용자 지시로 3(D-32).</summary>
    public const int Goal = 3;
    public const int Lives = 3;

    private readonly List<int> _wrong = new();
    private readonly HashSet<int> _eliminated = new();

    public TheaterBoard Board { get; }
    public IReadOnlyList<Spot> Spots { get; }
    public int Found { get; private set; }
    public int Misses { get; private set; }
    /// <summary>평면도 표시 회전(90° 단위). 규칙에는 영향이 없다.</summary>
    public int Rotation { get; private set; }
    /// <summary>지옥 모드: 사진 좌우 반전(표시 전용, M5 후순위).</summary>
    public bool Mirror { get; }
    public int HintLevel { get; private set; }
    public IReadOnlyList<int> WrongCells => _wrong;
    public IReadOnlyCollection<int> Eliminated => _eliminated;
    /// <summary>마지막 오답의 비교 사진 자리(고른 칸에서 가장 비슷해 보이는 방향).</summary>
    public Spot? Compare { get; private set; }
    public bool IsSolved => Found >= Goal;
    public bool IsFailed => Misses >= Lives;
    public bool IsOver => IsSolved || IsFailed;
    public Spot Current => Spots[Math.Min(Found, Goal - 1)];

    public FindObserverPuzzle(TheaterBoard board, IReadOnlyList<Spot> spots, bool mirror = false)
    {
        if (spots.Count != Goal) throw new ArgumentException($"관측 자리는 {Goal}개여야 합니다.");
        Board = board;
        Spots = spots.ToArray();
        Mirror = mirror;
    }

    public List<SeenStatue> Photo(Spot spot) => TheaterSight.Take(Board, spot.Cell, spot.Dir);
    public bool IsBlocked(int cell) => _wrong.Contains(cell) || _eliminated.Contains(cell);

    public GuessResult Guess(int cell)
    {
        var answer = Current;
        if (IsOver || cell < 0 || cell >= Board.Cells.Length || !Board.IsEmpty(cell) || IsBlocked(cell))
            return new GuessResult(GuessOutcome.Blocked, answer, null);
        if (cell == answer.Cell)
        {
            Found++;
            _wrong.Clear();
            _eliminated.Clear();
            HintLevel = 0;
            Compare = null;
            return new GuessResult(IsSolved ? GuessOutcome.Solved : GuessOutcome.Correct, answer, null);
        }
        // 틀리면 고른 칸에서 가장 비슷하게 보이는 방향의 장면을 비교 사진으로 보여준다.
        var photo = Photo(answer);
        int bestDir = 0;
        double best = -1;
        for (int d = 0; d < 4; d++)
        {
            double k = TheaterSight.Like(photo, TheaterSight.Take(Board, cell, d));
            if (k > best) { best = k; bestDir = d; }
        }
        Misses++;
        _wrong.Add(cell);
        Compare = new Spot(cell, bestDir);
        return new GuessResult(IsFailed ? GuessOutcome.Failed : GuessOutcome.Wrong, answer, Compare);
    }

    public void Rotate() => Rotation = (Rotation + 1) % 4;

    /// <summary>1단계: 화면 기준 시선 방향(0 위, 1 오른쪽, 2 아래, 3 왼쪽). 판 돌리기를 반영한다.</summary>
    public int ScreenDirection => ((Current.Dir + Rotation) % 4 + 4) % 4;

    /// <summary>
    /// 힌트 한 단계를 연다. 1단계는 방향(ScreenDirection), 2단계는 정답 포함 4칸만 남기고 지운다.
    /// 반환값은 연 단계(0이면 더 열 힌트 없음).
    /// </summary>
    public int Hint(Random rng)
    {
        if (IsOver || HintLevel >= 2) return 0;
        HintLevel++;
        if (HintLevel == 2)
        {
            var others = Enumerable.Range(0, Board.Cells.Length)
                .Where(p => Board.IsEmpty(p) && p != Current.Cell && !IsBlocked(p)).ToList();
            GridMath.Shuffle(others, rng);
            foreach (int p in others.Skip(3)) _eliminated.Add(p);
        }
        return HintLevel;
    }

    /// <summary>재도전: 0승 0실수부터(같은 판). 본편은 새 판을 만들어 다시 시작한다.</summary>
    public void Retry()
    {
        Found = 0;
        Misses = 0;
        _wrong.Clear();
        _eliminated.Clear();
        HintLevel = 0;
        Compare = null;
    }
}

/// <summary>참고 구현 `어디게.html`의 makePuzzle(): 판 하나에서 장면이 겹치지 않는 자리 Goal개를, 쉬운 것부터 고른다.</summary>
public static class FindObserverGenerator
{
    public static FindObserverPuzzle Generate(FindObserverLevel level, Random rng, bool mirror = false)
    {
        int n = level.Size;
        for (;;)
        {
            var cells = new int[n * n];
            for (int placed = 0; placed < level.Statues;)
            {
                int p = rng.Next(n * n);
                if (cells[p] != 0) continue;
                cells[p] = 1 + rng.Next(2);
                placed++;
            }
            var board = new TheaterBoard(n, cells);
            var all = new List<(Spot Spot, List<SeenStatue> View, string Code)>();
            for (int p = 0; p < n * n; p++)
            {
                if (cells[p] != 0) continue;
                for (int d = 0; d < 4; d++)
                {
                    var v = TheaterSight.Take(board, p, d);
                    all.Add((new Spot(p, d), v, TheaterSight.Code(v)));
                }
            }
            var where = all.GroupBy(a => a.Code).ToDictionary(g => g.Key, g => g.Select(a => a.Spot.Cell).Distinct().Count());
            // 살짝만 삐져나와 헷갈리는 장면은 쓰지 않는다.
            var ok = all.Where(a => where[a.Code] == 1 && a.View.Count >= level.MinVisible && a.View.All(o => o.Visible >= 0.35))
                .Select(a => (a.Spot, Hard: all.Count(b => b.Spot.Cell != a.Spot.Cell && TheaterSight.Like(a.View, b.View) >= 0.5) + rng.NextDouble()))
                .OrderByDescending(a => a.Hard).ToList();
            var spots = new List<Spot>();
            foreach (var a in ok)
                if (spots.Count < FindObserverPuzzle.Goal && spots.All(s => s.Cell != a.Spot.Cell)) spots.Add(a.Spot);
            if (spots.Count < FindObserverPuzzle.Goal) continue;
            spots.Reverse();
            return new FindObserverPuzzle(board, spots, mirror);
        }
    }
}
