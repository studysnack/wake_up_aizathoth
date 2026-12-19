#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P04FoldScore;

/// <summary>최소 접기 해의 한 단계: 박 Stand까지 간 뒤 폭 Width로 접어 움직인다(0-based).</summary>
public readonly record struct FoldStep(int Stand, int Width);

public enum FoldMoveOutcome
{
    Moved,
    /// <summary>펼친 상태는 관찰 전용이다. 먼저 접어야 한다.</summary>
    Unfolded,
    Hole,
    NotReachable,
    Invalid,
}

public sealed record FoldMoveResult(FoldMoveOutcome Outcome, IReadOnlyList<int> Path, bool NewFold, bool Solved)
{
    public static FoldMoveResult Refused(FoldMoveOutcome outcome) => new(outcome, Array.Empty<int>(), false, false);
}

public static class FoldScoreSolver
{
    /// <summary>폭 w로 접었을 때 p에서 기어갈 수 있는 박들. 값은 바로 앞 박(p는 -1).</summary>
    public static Dictionary<int, int> Reach(ScoreBoard board, int p, int w)
    {
        var from = new Dictionary<int, int> { [p] = -1 };
        var q = new List<int> { p };
        for (int h = 0; h < q.Count; h++)
            foreach (int y in FoldMath.Near(q[h], w, board.Length))
                if (!board.Holes[y] && !from.ContainsKey(y)) { from[y] = q[h]; q.Add(y); }
        return from;
    }

    /// <summary>
    /// 지금 자리에서 가장 적게 접는 길. now는 접기 횟수 없이 돌아다닐 수 있는 폭(마지막으로 쓴 폭, 없으면 null).
    /// 이미 이어졌으면 빈 목록, 못 가면 null. 참고 구현 solve()를 옮겼다.
    /// </summary>
    public static List<FoldStep>? Solve(ScoreBoard board, int lo, int hi, int p, int? now)
    {
        var layer = new List<int> { p };
        if (now is int w0) layer.AddRange(Reach(board, p, w0).Keys.Where(x => x != p));
        var par = new Dictionary<int, FoldStep?>();
        foreach (int x in layer) par[x] = null;
        if (par.ContainsKey(board.Goal)) return new List<FoldStep>();
        while (layer.Count > 0)
        {
            var next = new List<int>();
            foreach (int x in layer)
                for (int w = lo; w <= hi; w++)
                    foreach (int y in Reach(board, x, w).Keys)
                        if (!par.ContainsKey(y)) { par[y] = new FoldStep(x, w); next.Add(y); }
            if (par.ContainsKey(board.Goal))
            {
                var o = new List<FoldStep>();
                for (int y = board.Goal; par[y] is FoldStep step; y = step.Stand) o.Insert(0, step);
                return o;
            }
            layer = next;
        }
        return null;
    }
}

/// <summary>
/// P04 · 악보 끝의 나방. 띠를 폭 w로 지그재그 접으면 위아래 박이 이웃이 된다. 접은 모양 안에서는 자유롭게 기어가고,
/// 새 폭으로 움직일 때만 접기 1회로 센다(D-30, 참고 구현 `자벌레.html`). 폭 바꾸기는 무료이고 현재 박을 유지한다.
/// 펼친 상태(Width 0)는 관찰 전용이다.
/// </summary>
public sealed class FoldScorePuzzle
{
    public const int Unfolded = 0;

    private readonly List<int> _used = new();
    private readonly UndoHistory<(int Pos, int UsedCount)> _history = new();

    public ScoreBoard Board { get; }
    public FoldScoreLevel Level { get; }
    public int Position { get; private set; }
    public int Width { get; private set; } = Unfolded;
    public IReadOnlyList<int> UsedWidths => _used;
    /// <summary>집계 값: 접기 횟수.</summary>
    public int Folds => _used.Count;
    public int HintsUsed { get; private set; }
    public bool IsSolved => Position == Board.Goal;
    public bool CanUndo => _history.CanUndo && !IsSolved;
    public bool IsFolded => Width != Unfolded;
    /// <summary>지금 폭으로 움직여도 접기 횟수가 늘지 않는가.</summary>
    public bool IsFreeShape => _used.Count > 0 && _used[^1] == Width;

    public FoldScorePuzzle(ScoreBoard board, FoldScoreLevel level)
    {
        Board = board;
        Level = level;
        Position = board.Start;
    }

    /// <summary>폭을 바꾼다(무료, 현재 박 유지). 0은 펼치기.</summary>
    public bool SetWidth(int w)
    {
        if (w != Unfolded) w = Math.Clamp(w, Level.Lo, Level.Hi);
        if (w == Width) return false;
        Width = w;
        return true;
    }

    /// <summary>지금 모양에서 기어갈 수 있는 박. 펼친 상태면 현재 박만.</summary>
    public IReadOnlyDictionary<int, int> Reachable() =>
        IsFolded ? FoldScoreSolver.Reach(Board, Position, Width) : new Dictionary<int, int> { [Position] = -1 };

    public FoldMoveResult MoveTo(int beat)
    {
        if (IsSolved || beat < 0 || beat >= Board.Length || beat == Position) return FoldMoveResult.Refused(FoldMoveOutcome.Invalid);
        if (!IsFolded) return FoldMoveResult.Refused(FoldMoveOutcome.Unfolded);
        if (Board.Holes[beat]) return FoldMoveResult.Refused(FoldMoveOutcome.Hole);
        var go = FoldScoreSolver.Reach(Board, Position, Width);
        if (!go.ContainsKey(beat)) return FoldMoveResult.Refused(FoldMoveOutcome.NotReachable);
        var path = new List<int>();
        for (int x = beat; x != Position; x = go[x]) path.Insert(0, x);
        int k = path.IndexOf(Board.Goal);
        if (k >= 0) path = path.Take(k + 1).ToList();
        bool newFold = !IsFreeShape;
        if (newFold)
        {
            _history.Push((Position, _used.Count));
            _used.Add(Width);
        }
        Position = path[^1];
        return new FoldMoveResult(FoldMoveOutcome.Moved, path, newFold, IsSolved);
    }

    /// <summary>마지막 접기 직전으로 돌아간다(그 접기로 한 이동 전체).</summary>
    public bool Undo()
    {
        if (IsSolved || !_history.TryPop(out var h)) return false;
        Position = h.Pos;
        _used.RemoveRange(h.UsedCount, _used.Count - h.UsedCount);
        if (h.UsedCount > 0) Width = _used[^1];
        return true;
    }

    public void Restart()
    {
        Position = Board.Start;
        Width = Unfolded;
        _used.Clear();
        _history.Clear();
    }

    /// <summary>지금부터의 최소 접기 해. 이미 이어졌으면 빈 목록.</summary>
    public List<FoldStep>? Solution() =>
        IsSolved ? new List<FoldStep>() : FoldScoreSolver.Solve(Board, Level.Lo, Level.Hi, Position, _used.Count > 0 ? _used[^1] : null);

    /// <summary>다음 한 단계 힌트. 힌트를 열 때마다 사용 횟수가 는다.</summary>
    public List<FoldStep>? Hint()
    {
        var s = Solution();
        if (s != null && !IsSolved) HintsUsed++;
        return s;
    }

    public static FoldScorePuzzle Generate(FoldScoreLevel level, Random rng) =>
        new(ScoreBank.LoadHard(rng.Next(ScoreBank.Hard.Length)), level);
}
