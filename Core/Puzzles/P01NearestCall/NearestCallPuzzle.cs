#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.Common;

namespace WakeUpAizathoth.Core.Puzzles.P01NearestCall;

public enum CallOutcome
{
    /// <summary>종지기 하나가 걸어왔다. 호출 1회 집계.</summary>
    Moved,
    /// <summary>가장 가까운 종지기가 둘 이상이라 서로 눈치만 본다.</summary>
    Tie,
    /// <summary>이미 종지기가 서 있는 칸.</summary>
    Occupied,
    /// <summary>벽·판 밖·해결 후 입력 등 받을 수 없는 호출.</summary>
    Invalid,
}

/// <summary>호출 결과. Path는 판 칸 번호로 된 걸음 경로(출발 칸 포함), Tied는 동률인 종지기 번호.</summary>
public sealed record CallResult(CallOutcome Outcome, int Ringer, int Steps, IReadOnlyList<int> Path, IReadOnlyList<int> Tied, bool Solved)
{
    public static CallResult Refused(CallOutcome outcome, IReadOnlyList<int>? tied = null, int steps = 0, int ringer = -1) =>
        new(outcome, ringer, steps, Array.Empty<int>(), tied ?? Array.Empty<int>(), false);
}

/// <summary>영역 보기용: 칸을 부르면 누가 오는지(Who, 동률이면 -1)와 걸음 수.</summary>
public readonly record struct Responder(int Who, int Distance, bool Tie);

/// <summary>
/// P01 · 종지기들의 귀가. 빈칸을 부르면 상하좌우 최단 거리로 가장 가까운 종지기 하나가 온다.
/// 동률이면 아무도 오지 않는다. 모든 종지기를 자기 받침대에 세우면 해결.
/// </summary>
public sealed class NearestCallPuzzle
{
    private readonly int[] _start;
    private readonly int[] _home;
    private int[] _pos;
    private readonly UndoHistory<(int[] Pos, int Calls)> _history = new();
    private short[]? _left;

    public ClockYard Yard { get; }
    public int RingerCount => _start.Length;
    public int Calls { get; private set; }
    /// <summary>최소 호출 수(생성기가 측정). 모르면 -1.</summary>
    public int Par { get; }
    /// <summary>최단 해의 수(생성기가 측정). 1이면 "가장 짧은 길은 딱 하나".</summary>
    public int Ways { get; }
    public int HintsUsed { get; private set; }
    public bool IsSolved => _pos.SequenceEqual(_home);
    public bool CanUndo => _history.CanUndo && !IsSolved;

    public NearestCallPuzzle(ClockYard yard, IReadOnlyList<int> startCells, IReadOnlyList<int> homeCells, int par = -1, int ways = -1)
    {
        if (startCells.Count != homeCells.Count) throw new ArgumentException("시작과 받침대 수가 다릅니다.");
        Yard = yard;
        _start = startCells.Select(yard.IndexOf).ToArray();
        _home = homeCells.Select(yard.IndexOf).ToArray();
        if (_start.Contains(-1) || _home.Contains(-1)) throw new ArgumentException("벽 위에는 종지기나 받침대를 둘 수 없습니다.");
        _pos = (int[])_start.Clone();
        Par = par;
        Ways = ways;
    }

    public int PositionOf(int ringer) => Yard.Free[_pos[ringer]];
    public int HomeOf(int ringer) => Yard.Free[_home[ringer]];
    public int StartOf(int ringer) => Yard.Free[_start[ringer]];
    public bool IsHome(int ringer) => _pos[ringer] == _home[ringer];
    public int RingerAt(int cell)
    {
        int c = Yard.IndexOf(cell);
        return c < 0 ? -1 : Array.IndexOf(_pos, c);
    }

    public int HomeOwnerAt(int cell)
    {
        int c = Yard.IndexOf(cell);
        return c < 0 ? -1 : Array.IndexOf(_home, c);
    }

    /// <summary>칸을 부르면 누가 오는지. 이미 서 있는 칸은 그 종지기, 동률이면 Tie.</summary>
    public Responder ResponderAt(int cell)
    {
        int c = Yard.IndexOf(cell);
        if (c < 0) return new Responder(-1, ClockYard.Far, false);
        var r = NearestCallRules.Reply(Yard, _pos, c);
        if (r.Distance == 0) return new Responder(r.Tied[0], 0, false);
        return new Responder(r.Who, r.Distance, r.Who < 0);
    }

    /// <summary>호출하면 걸어올 경로(판 칸 번호). 아무도 안 오면 빈 목록.</summary>
    public IReadOnlyList<int> PreviewPath(int cell)
    {
        int c = Yard.IndexOf(cell);
        if (c < 0 || IsSolved) return Array.Empty<int>();
        var r = NearestCallRules.Reply(Yard, _pos, c);
        if (r.Who < 0 || r.Distance == 0) return Array.Empty<int>();
        return NearestCallRules.Route(Yard, _pos[r.Who], c).Select(a => Yard.Free[a]).ToArray();
    }

    public CallResult TryCall(int cell)
    {
        if (IsSolved) return CallResult.Refused(CallOutcome.Invalid);
        int c = Yard.IndexOf(cell);
        if (c < 0) return CallResult.Refused(CallOutcome.Invalid);
        var r = NearestCallRules.Reply(Yard, _pos, c);
        if (r.Distance == 0) return CallResult.Refused(CallOutcome.Occupied, r.Tied, 0, r.Tied[0]);
        if (r.Who < 0) return CallResult.Refused(CallOutcome.Tie, r.Tied, r.Distance);
        var path = NearestCallRules.Route(Yard, _pos[r.Who], c).Select(a => Yard.Free[a]).ToArray();
        _history.Push(((int[])_pos.Clone(), Calls));
        _pos[r.Who] = c;
        Calls++;
        return new CallResult(CallOutcome.Moved, r.Who, r.Distance, path, r.Tied, IsSolved);
    }

    public bool Undo()
    {
        if (IsSolved || !_history.TryPop(out var snap)) return false;
        _pos = snap.Pos;
        Calls = snap.Calls;
        return true;
    }

    public void Restart()
    {
        _pos = (int[])_start.Clone();
        Calls = 0;
        _history.Clear();
    }

    /// <summary>지금부터 끝까지 남은 최소 호출 수. -1이면 막다른 길(되돌려야 함).</summary>
    public int Remaining()
    {
        _left ??= NearestCallSolver.Remaining(Yard, _home);
        return _left[NearestCallSolver.Pack(_pos, Yard.FreeCount)];
    }

    public bool IsDeadEnd => !IsSolved && Remaining() < 0;

    /// <summary>지금 배치에서 끝까지의 최소 호출 순서(판 칸 번호). 막다른 길이면 빈 목록. 상태는 바꾸지 않는다.</summary>
    public IReadOnlyList<int> SolutionCalls()
    {
        var calls = new List<int>();
        if (IsSolved || Remaining() <= 0) return calls;
        var p = (int[])_pos.Clone();
        while (_left![NearestCallSolver.Pack(p, Yard.FreeCount)] > 0)
        {
            int c = NearestCallSolver.NextCall(Yard, _left, p);
            if (c < 0) break;
            p[NearestCallRules.Reply(Yard, p, c).Who] = c;
            calls.Add(Yard.Free[c]);
        }
        return calls;
    }

    /// <summary>지금부터의 최소 호출 순서가 하나뿐인가(2에서 자른 개수가 1).</summary>
    public bool ShortestIsUnique() => !IsSolved && Remaining() > 0 && NearestCallSolver.CountShortest(Yard, _left!, _pos) == 1;

    /// <summary>다음에 부를 칸(판 칸 번호). 처음 보는 칸을 알려줄 때만 힌트 사용 횟수가 는다.</summary>
    public int Hint(int previousTip = -1)
    {
        if (IsSolved || Remaining() <= 0) return -1;
        int c = NearestCallSolver.NextCall(Yard, _left!, _pos);
        if (c < 0) return -1;
        int cell = Yard.Free[c];
        if (cell != previousTip) HintsUsed++;
        return cell;
    }
}
