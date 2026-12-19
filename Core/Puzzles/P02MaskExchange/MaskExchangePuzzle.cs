#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P02MaskExchange;

public enum MoveOutcome
{
    /// <summary>걸어갔다(교환이 없을 수도 있다).</summary>
    Walked,
    /// <summary>이미 그 인형의 조명 안에 서 있다. 한 걸음 떨어졌다가 다시 들어서야 바뀐다.</summary>
    AlreadyAdjacent,
    /// <summary>제자리, 기둥, 길 없음, 해결 후 입력.</summary>
    Invalid,
}

/// <summary>한 걸음. Swapped는 교환한 인형 번호(없으면 -1), Hats는 그 걸음 직후의 가면 배치.</summary>
public readonly record struct MaskStep(int Cell, int Swapped, int[] Hats);

public sealed record MoveResult(MoveOutcome Outcome, IReadOnlyList<MaskStep> Steps, bool StoppedEarly, bool Solved)
{
    public static MoveResult Refused(MoveOutcome outcome) => new(outcome, Array.Empty<MaskStep>(), false, false);
    public IEnumerable<int> SwappedWith => Steps.Where(s => s.Swapped >= 0).Select(s => s.Swapped);
}

/// <summary>
/// P02 · 가면무도회의 마지막 곡. 조명 밖에서 인형의 조명 안으로 들어서는 순간 내 가면과 그 인형의 가면이 바뀐다.
/// 걸음은 무료, 교환만 센다. 경로 중간에 전원이 제 가면을 쓰면 즉시 멈춘다(기획서 §5).
/// </summary>
public sealed class MaskExchangePuzzle
{
    private readonly int _startCell;
    private readonly int[] _startHats;
    private readonly UndoHistory<(int Me, int[] Hats, int Swaps)> _history = new();

    public BallroomBoard Board { get; }
    public int Me { get; private set; }
    public int[] Hats { get; private set; }
    public int Swaps { get; private set; }
    public int Par { get; }
    public int HintsUsed { get; private set; }
    public bool IsSolved => Masks.AllMatch(Hats);
    public bool CanUndo => _history.CanUndo && !IsSolved;

    public MaskExchangePuzzle(BallroomBoard board, int me, IReadOnlyList<int> hats, int par = -1)
    {
        if (hats.Count != board.PersonCount + 1) throw new ArgumentException("가면 수는 인형 수 + 1이어야 합니다.");
        if (!board.IsFree(me)) throw new ArgumentException("시작 칸이 비어 있지 않습니다.");
        Board = board;
        _startCell = me;
        _startHats = hats.ToArray();
        Me = me;
        Hats = hats.ToArray();
        Par = par;
    }

    /// <summary>
    /// 덜 스치는 길을 먼저, 같으면 짧은 길, 그래도 같으면 위 → 오른쪽 → 아래 → 왼쪽 우선(기획서 §5 확정 규칙).
    /// 목표에 닿는 칸 목록(출발 칸 포함)을 돌려준다. 없으면 null.
    /// </summary>
    public List<int>? PlanPath(int from, Func<int, bool> goal)
    {
        int cells = Board.Size * Board.Size;
        var cost = Enumerable.Repeat(int.MaxValue, cells).ToArray();
        var parent = Enumerable.Repeat(-1, cells).ToArray();
        var order = Enumerable.Repeat(int.MaxValue, cells).ToArray();
        var open = new List<int> { from };
        cost[from] = 0;
        order[from] = 0;
        int seq = 1;
        var done = new bool[cells];
        while (open.Count > 0)
        {
            int bi = 0;
            for (int i = 1; i < open.Count; i++)
            {
                int a = open[i], b = open[bi];
                if (cost[a] < cost[b] || (cost[a] == cost[b] && order[a] < order[b])) bi = i;
            }
            int c = open[bi];
            open.RemoveAt(bi);
            if (done[c]) continue;
            done[c] = true;
            if (c != from && goal(c))
            {
                var path = new List<int> { c };
                for (int k = c; k != from;) { k = parent[k]; path.Insert(0, k); }
                return path;
            }
            foreach (int x in Board.Neighbors(c))
            {
                if (!Board.IsFree(x) || done[x]) continue;
                int d = cost[c] + 1 + (Board.Touches(c, x) ? 1000 : 0);
                if (d >= cost[x]) continue;
                cost[x] = d;
                parent[x] = c;
                order[x] = seq++;
                open.Add(x);
            }
        }
        return null;
    }

    /// <summary>바닥 칸이나 인형을 누를 때의 경로 미리보기(출발 칸 포함). 갈 수 없으면 빈 목록.</summary>
    public IReadOnlyList<int> Preview(int target)
    {
        if (IsSolved || target == Me) return Array.Empty<int>();
        int who = Board.PersonAt(target);
        if (who >= 0 && Board.Zone[Me] == who) return Array.Empty<int>();
        if (who < 0 && !Board.IsFree(target)) return Array.Empty<int>();
        return PlanPath(Me, who >= 0 ? c => Board.Zone[c] == who : c => c == target) ?? (IReadOnlyList<int>)Array.Empty<int>();
    }

    public MoveResult Move(int target)
    {
        if (IsSolved || target == Me || target < 0 || target >= Board.Size * Board.Size) return MoveResult.Refused(MoveOutcome.Invalid);
        int who = Board.PersonAt(target);
        if (who >= 0 && Board.Zone[Me] == who) return MoveResult.Refused(MoveOutcome.AlreadyAdjacent);
        if (who < 0 && !Board.IsFree(target)) return MoveResult.Refused(MoveOutcome.Invalid);
        var route = PlanPath(Me, who >= 0 ? c => Board.Zone[c] == who : c => c == target);
        if (route == null) return MoveResult.Refused(MoveOutcome.Invalid);
        _history.Push((Me, Hats.ToArray(), Swaps));
        var steps = new List<MaskStep>();
        bool early = false;
        for (int i = 1; i < route.Count; i++)
        {
            int prev = route[i - 1], cell = route[i];
            int t = Board.Touches(prev, cell) ? Board.Zone[cell] : -1;
            if (t >= 0) { Hats = Masks.Swap(Hats, t); Swaps++; }
            Me = cell;
            steps.Add(new MaskStep(cell, t, Hats.ToArray()));
            if (IsSolved && i < route.Count - 1) { early = true; break; }
        }
        return new MoveResult(MoveOutcome.Walked, steps, early, IsSolved);
    }

    public bool Undo()
    {
        if (IsSolved || !_history.TryPop(out var snap)) return false;
        (Me, Hats, Swaps) = snap;
        return true;
    }

    public void Restart()
    {
        Me = _startCell;
        Hats = _startHats.ToArray();
        Swaps = 0;
        _history.Clear();
    }

    /// <summary>남은 최소 교환 수와 다음에 갈 칸. 이전 힌트와 다른 칸일 때만 힌트 사용 횟수가 는다.</summary>
    public MaskHint? Hint(int previousTip = -1)
    {
        if (IsSolved) return null;
        var h = MaskExchangeSolver.Search(Board, Me, Masks.Key(Hats), Masks.Key(Masks.Identity(Hats.Length)));
        if (h is not { } found) return null;
        // 화면에 짚어 줄 칸은 실제로 그 칸을 눌렀을 때 최소 해대로 걸어가는 첫 클릭이다.
        var clicks = SolutionClicks();
        if (clicks is { Count: > 0 }) found = found with { NextCell = clicks[0] };
        if (found.NextCell != previousTip) HintsUsed++;
        return found;
    }

    /// <summary>
    /// 지금 상태에서 그대로 누르면 최소 교환 수로 풀리는 바닥 칸 클릭 순서. 각 클릭은 다음 조명 진입까지만 맡고,
    /// 이 게임의 실제 길찾기(PlanPath)로 걸었을 때 최소 해와 같은 가면 배치가 되는지 시뮬레이션으로 확인한다.
    /// 이미 풀렸으면 빈 목록, 해가 없으면 null.
    /// </summary>
    public List<int>? SolutionClicks()
    {
        if (IsSolved) return new List<int>();
        var h = MaskExchangeSolver.Search(Board, Me, Masks.Key(Hats), Masks.Key(Masks.Identity(Hats.Length)));
        if (h is not { } found) return null;
        var path = found.Path;
        var touch = new bool[path.Count];
        var keys = new string[path.Count];
        var hats = Hats.ToArray();
        for (int k = 0; k < path.Count; k++)
        {
            int prev = k == 0 ? Me : path[k - 1];
            touch[k] = Board.Touches(prev, path[k]);
            if (touch[k]) hats = Masks.Swap(hats, Board.Zone[path[k]]);
            keys[k] = Masks.Key(hats);
        }

        var clicks = new List<int>();
        var cur = new MaskExchangePuzzle(Board, Me, Hats);
        int i = 0;
        while (i < path.Count)
        {
            int t = i;
            while (t < path.Count - 1 && !touch[t]) t++;
            int accepted = -1;
            for (int j = t; j >= i && accepted < 0; j--)
            {
                var trial = new MaskExchangePuzzle(Board, cur.Me, cur.Hats);
                var r = trial.Move(path[j]);
                if (r.Outcome == MoveOutcome.Walked && trial.Me == path[j] && Masks.Key(trial.Hats) == keys[j])
                {
                    accepted = j;
                    cur = trial;
                }
            }
            if (accepted < 0) return null;
            clicks.Add(path[accepted]);
            i = accepted + 1;
        }
        return clicks;
    }
}
