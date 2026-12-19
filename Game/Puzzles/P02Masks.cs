using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WakeUpAizathoth.Core.Puzzles;
using WakeUpAizathoth.Core.Puzzles.P02MaskExchange;

namespace WakeUpAizathoth.Game.Puzzles;

/// <summary>P02 · 가면무도회의 마지막 곡 (회전식 오르골). 인형의 조명에 들어서면 내 가면과 그 인형의 가면이 바뀐다.</summary>
public partial class P02Masks : PuzzleView
{
    // 0은 노란 연미복의 나, 1~4는 인형. 가면 k는 색 k + 문양 k(별·삼각·마름모·사각·육각).
    public static readonly string[] Names = { "나", "진홍 인형", "청람 인형", "비취 인형", "자주 인형" };
    private static readonly string[] DollNames = { "진홍 인형", "청람 인형", "비취 인형", "자주 인형" };
    private static readonly Color[] Coats = { new("#e8c04a"), Crimson, new("#4a6fb5"), new("#3f9a6b"), new("#8a5ab5") };
    private static readonly int[] MaskShape = { 5, 1, 0, 3, 4 };
    private const double StepSeconds = 0.11, SwapSeconds = 0.32;

    private readonly MaskExchangePuzzle _p;
    private int _hover = -1, _tip = -1;
    private List<MaskStep> _steps = new();
    private int _shownCell = -1;
    private int[] _shownHats;
    private double _timer;
    private int _flash = -1;

    public P02Masks(Random rng) => _p = MaskExchangeGenerator.Generate(MaskExchangeLevel.Hard, rng);
    public P02Masks() : this(new Random()) { }

    public MaskExchangePuzzle Puzzle => _p;
    public override bool Busy => _steps.Count > 0;
    public override string Goal => "목표: 노란 연미복의 나까지, 모두가 옷과 같은 색·문양의 가면을 쓴다.";
    public override string CountText => $"교환 {_p.Swaps}  ·  최소 {_p.Par}";
    public override bool CanUndo => _p.CanUndo && !Busy;
    public override string[] Rules => new[]
    {
        "목표 — 나(노란 연미복, ★)와 인형 넷이 모두 자기 옷과 같은 색·문양의 가면을 쓰면 오르골이 멈춘다.",
        "교환 — 인형 옆 칸은 그 인형의 조명이다. 조명 밖에서 조명 안으로 들어서는 순간 내 가면과 그 인형의 가면이 바뀐다.",
        "걸음 — 가고 싶은 바닥이나 인형을 누르면 걸어간다. 걸음은 공짜이고 교환 횟수만 센다. 길은 덜 스치는 쪽을 먼저, 같으면 짧은 쪽, 그래도 같으면 위·오른쪽·아래·왼쪽 순으로 고른다.",
        "다시 스치기 — 같은 인형의 조명 안에 서 있으면 다시 바뀌지 않는다. 한 걸음 나갔다가 다시 들어서야 또 바뀐다.",
        "길목 — 지나가는 길에 있는 조명도 들어설 때마다 바뀐다. 경로 중간에 모두 맞으면 그 자리에서 멈춘다.",
        "되돌리기 — 한 번 누르면 클릭 한 번의 경로 전체가 돌아간다. 힌트는 다음에 갈 칸을 표시한다.",
    };

    public override void _Ready()
    {
        base._Ready();
        Say($"최소 {_p.Par}번 스치면 끝납니다. 가고 싶은 칸이나 인형을 누르세요.");
    }

    private int N => _p.Board.Size;
    private float CellSize => Mathf.Floor(Mathf.Min(Size.X, Size.Y) * 0.94f / N);
    private Vector2 Origin => (Size - new Vector2(CellSize, CellSize) * N) / 2;
    private Vector2 CenterOf(int cell) => Origin + new Vector2(cell % N + 0.5f, cell / N + 0.5f) * CellSize;

    private int CellAt(Vector2 pos)
    {
        Vector2 l = (pos - Origin) / CellSize;
        int c = (int)Mathf.Floor(l.X), r = (int)Mathf.Floor(l.Y);
        return c < 0 || r < 0 || c >= N || r >= N ? -1 : r * N + c;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm)
        {
            int cell = CellAt(mm.Position);
            if (cell != _hover) { _hover = cell; QueueRedraw(); }
            return;
        }
        if (IsRelease(e, out Vector2 pos))
        {
            AcceptEvent();
            Walk(CellAt(pos));
        }
    }

    public void Walk(int target)
    {
        if (IsFinished || target < 0) return;
        Settle();
        int who = _p.Board.PersonAt(target);
        var r = _p.Move(target);
        if (r.Outcome == MoveOutcome.AlreadyAdjacent)
        {
            Say($"이미 {DollNames[who]} 옆입니다. 한 걸음 떨어졌다가 다시 들어서야 바뀝니다.");
            return;
        }
        if (r.Outcome != MoveOutcome.Walked) return;
        _tip = -1;
        _steps = r.Steps.ToList();
        _shownHats ??= _p.Hats;
        _timer = StepSeconds;
        var met = r.SwappedWith.Select(i => DollNames[i]).ToList();
        Say(met.Count == 0 ? "아무도 스치지 않았습니다." : $"스침! {string.Join(" → ", met)}" + (r.StoppedEarly ? " — 모두 맞아 그 자리에서 멈췄습니다." : ""));
        Advance();
    }

    // 한 걸음씩 보여준다. 상태는 코어에 이미 반영되어 있다.
    private void Advance()
    {
        if (_steps.Count == 0) { Settle(); return; }
        var step = _steps[0];
        _steps.RemoveAt(0);
        _shownCell = step.Cell;
        _shownHats = step.Hats;
        _flash = step.Swapped >= 0 ? _p.Board.People[step.Swapped] : -1;
        _timer = step.Swapped >= 0 ? SwapSeconds : StepSeconds;
        QueueRedraw();
    }

    private void Settle()
    {
        bool wasBusy = _steps.Count > 0 || _shownCell >= 0;
        _steps.Clear();
        _shownCell = -1;
        _shownHats = null;
        _flash = -1;
        if (!wasBusy) return;
        if (_p.IsSolved)
        {
            Say($"{_p.Swaps}번 스쳐서 모두 제 가면! " + (_p.Swaps == _p.Par && _p.HintsUsed == 0 ? "최소 횟수입니다." : $"최소는 {_p.Par}번."));
            Finish(_p.Swaps);
        }
        Touch();
    }

    public override void _Process(double delta)
    {
        if (_shownCell < 0) return;
        _timer -= delta;
        if (_timer <= 0) Advance();
    }

    public override void Undo()
    {
        Settle();
        if (_p.Undo()) { _tip = -1; Say(""); }
    }

    public override void Restart()
    {
        Settle();
        _p.Restart();
        _tip = -1;
        Say($"최소 {_p.Par}번 스치면 끝납니다.");
    }

    public override void Hint()
    {
        Settle();
        if (IsFinished) return;
        var h = _p.Hint(_tip);
        if (h is not { } hint) return;
        _tip = hint.NextCell;
        Say($"표시한 칸으로 가세요. 앞으로 최소 {hint.Left}번 스치면 끝납니다." + (_tip >= 0 && _p.Board.Zone[_tip] < 0 ? " 떨어졌다가 다시 붙을 차례입니다." : ""));
    }

    public override IReadOnlyList<string> Answers() => PuzzleAnswerSheet.ForP02(_p, DollNames);

    public override void DebugSolve()
    {
        Settle();
        var h = MaskExchangeSolver.Search(_p.Board, _p.Me, Masks.Key(_p.Hats), Masks.Key(Masks.Identity(_p.Hats.Length)));
        if (h is not { } hint) return;
        int lastZone = _p.Board.Zone[_p.Me];
        foreach (int cell in hint.TouchCells)
        {
            // 같은 조명에 연달아 들어서야 하면 먼저 조명 밖 이웃으로 한 걸음 나간다.
            if (_p.Board.Zone[cell] == lastZone && lastZone >= 0)
            {
                int outside = _p.Board.Neighbors(_p.Me).FirstOrDefault(x => _p.Board.IsFree(x) && _p.Board.Zone[x] < 0, -1);
                if (outside >= 0) { Walk(outside); Settle(); }
            }
            Walk(cell);
            Settle();
            lastZone = _p.Board.Zone[_p.Me];
            if (IsFinished) return;
        }
    }

    // ---------- 그리기 ----------
    public override void _Draw()
    {
        float s = CellSize;
        Vector2 o = Origin;
        var b = _p.Board;
        Frame(new Rect2(o - new Vector2(10, 10), new Vector2(s * N + 20, s * N + 20)), new Color("#1b1018"), Fade(Brass, 0.7f), 4);
        for (int cell = 0; cell < N * N; cell++)
        {
            var rect = new Rect2(o + new Vector2(cell % N, cell / N) * s + new Vector2(2, 2), new Vector2(s - 4, s - 4));
            DrawRect(rect, (cell % N + cell / N) % 2 == 0 ? new Color("#2a1c26") : new Color("#221720"));
            if (b.IsWall(cell)) { DrawPillar(rect); continue; }
            int z = b.Zone[cell];
            if (z >= 0)
            {
                DrawRect(rect, Fade(Coats[z + 1], 0.2f));
                DrawArc(rect.GetCenter(), s * 0.42f, 0, Mathf.Tau, 32, Fade(Coats[z + 1], 0.35f), 2, true);
            }
        }
        int[] hats = _shownHats ?? _p.Hats;
        int me = _shownCell >= 0 ? _shownCell : _p.Me;
        if (_hover >= 0 && _shownCell < 0 && !IsFinished)
        {
            var path = _p.Preview(_hover);
            if (path.Count > 1)
            {
                var pts = path.Select(CenterOf).ToArray();
                DrawPolyline(pts, InkColor, 10, true);
                DrawPolyline(pts, Fade(Coats[0], 0.9f), 5, true);
                for (int i = 1; i < path.Count; i++)
                    if (b.Touches(path[i - 1], path[i])) DrawCircle(CenterOf(path[i]), s * 0.1f, Crimson);
            }
        }
        for (int i = 0; i < b.PersonCount; i++) DrawDoll(i + 1, CenterOf(b.People[i]), hats[i + 1], s, b.People[i] == _flash);
        DrawDoll(0, CenterOf(me), hats[0], s, _flash >= 0);
        if (_tip >= 0 && !IsFinished)
            DrawRect(new Rect2(o + new Vector2(_tip % N, _tip / N) * s + new Vector2(5, 5), new Vector2(s - 10, s - 10)), Crimson, false, 6);
        if (_flash >= 0) Text("스침!", (CenterOf(_flash) + CenterOf(me)) / 2 - new Vector2(0, s * 0.45f), (int)(s * 0.26f), Ivory, s * 2);
    }

    private void DrawPillar(Rect2 r)
    {
        float k = r.Size.X;
        DrawRect(new Rect2(r.Position + new Vector2(k * 0.12f, k * 0.08f), new Vector2(k * 0.76f, k * 0.14f)), new Color("#8f8678"));
        DrawRect(new Rect2(r.Position + new Vector2(k * 0.22f, k * 0.2f), new Vector2(k * 0.56f, k * 0.6f)), new Color("#b9b0a0"));
        for (int i = 1; i < 4; i++)
            DrawLine(r.Position + new Vector2(k * (0.22f + 0.14f * i), k * 0.22f), r.Position + new Vector2(k * (0.22f + 0.14f * i), k * 0.78f), new Color("#857c6e"), 2);
        DrawRect(new Rect2(r.Position + new Vector2(k * 0.12f, k * 0.78f), new Vector2(k * 0.76f, k * 0.14f)), new Color("#8f8678"));
    }

    private void DrawDoll(int who, Vector2 c, int mask, float s, bool flash)
    {
        float r = s * 0.3f;
        DrawCircle(c + new Vector2(0, r * 1.05f), r * 0.9f, new Color(0, 0, 0, 0.35f));
        var coat = new[] { c + new Vector2(-r * 0.85f, r * 1.0f), c + new Vector2(-r * 0.45f, -r * 0.05f), c + new Vector2(r * 0.45f, -r * 0.05f), c + new Vector2(r * 0.85f, r * 1.0f) };
        DrawColoredPolygon(coat, Coats[who]);
        DrawPolyline(new[] { coat[0], coat[1], coat[2], coat[3], coat[0] }, InkColor, 2.5f, true);
        // 옷의 문양 = 제 가면 문양(색각 안전)
        Symbol(MaskShape[who], c + new Vector2(0, r * 0.55f), r * 0.26f, Fade(Ivory, 0.85f), InkColor, 1.5f);
        Vector2 head = c + new Vector2(0, -r * 0.48f);
        DrawCircle(head, r * 0.48f, new Color("#e9d6bd"));
        DrawArc(head, r * 0.48f, 0, Mathf.Tau, 28, InkColor, 2, true);
        bool match = mask == who;
        Symbol(MaskShape[mask], head, r * 0.5f, Coats[mask], flash ? Ivory : InkColor, flash ? 4f : 2.5f);
        DrawCircle(head + new Vector2(-r * 0.17f, -r * 0.02f), r * 0.07f, InkColor);
        DrawCircle(head + new Vector2(r * 0.17f, -r * 0.02f), r * 0.07f, InkColor);
        if (match) DrawArc(c, r * 1.5f, 0, Mathf.Tau, 40, Fade(Ivory, 0.75f), 3, true);
        if (who == 0) Text("나", c + new Vector2(0, r * 1.45f), (int)(r * 0.5f), Ivory, r * 3);
    }
}
