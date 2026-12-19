#nullable enable
using System.Collections.Generic;

namespace WakeUpAizathoth.Core.Puzzles.Common;

/// <summary>이동 직전의 전체 상태 스냅숏을 쌓는다. 이력이 없으면 되돌릴 수 없다.</summary>
public sealed class UndoHistory<TState>
{
    private readonly List<TState> _stack = new();

    public bool CanUndo => _stack.Count > 0;
    public int Count => _stack.Count;

    public void Push(TState snapshot) => _stack.Add(snapshot);

    public bool TryPop(out TState snapshot)
    {
        if (_stack.Count == 0)
        {
            snapshot = default!;
            return false;
        }
        snapshot = _stack[^1];
        _stack.RemoveAt(_stack.Count - 1);
        return true;
    }

    public void Clear() => _stack.Clear();
}
