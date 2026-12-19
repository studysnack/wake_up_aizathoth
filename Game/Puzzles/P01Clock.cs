using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WakeUpAizathoth.Core.Puzzles;
using WakeUpAizathoth.Core.Puzzles.P01NearestCall;

namespace WakeUpAizathoth.Game.Puzzles;

/// <summary>P01 · 종지기들의 귀가 (태엽 종시계). 빈칸을 부르면 가장 가까운 종지기 하나가 걸어온다.</summary>
public partial class P01Clock : PuzzleView
{
    public static readonly string[] Names = { "금빛 종지기", "진홍 종지기", "청록 종지기" };
    private static readonly Color[] RingerColors = { Brass, Crimson, Teal };
    private const double StepSeconds = 0.1;

    private readonly NearestCallPuzzle _p;
    private bool _zone = true;
    private int _hover = -1, _tip = -1;
    // 걷기 연출: 화면에서 움직이는 종지기와 남은 경로
    private int _walker = -1;
    private List<int> _path = new();
    private double _stepTimer;
    private int[] _tied = Array.Empty<int>();
    private int _tieCell = -1;
    private double _tieTimer;

    public P01Clock(Random rng) => _p = NearestCallGenerator.Generate(NearestCallLevel.Hard, rng);
    public P01Clock() : this(new Random()) { }

    public NearestCallPuzzle Puzzle => _p;
    public override bool Busy => _walker >= 0;
    public override string Goal => "목표: 종지기 셋을 각자 같은 문양의 펠트 받침대 위에 동시에 세운다.";
    public override string CountText => $"호출 {_p.Calls}  ·  최소 {_p.Par}";
    public override bool CanUndo => _p.CanUndo && !Busy;
    public override string ExtraLabel => _zone ? "영역 보기 끄기" : "영역 보기 켜기";
    public override string[] Rules => new[]
    {
        "목표 — 금빛(◆) · 진홍(▲) · 청록(●) 종지기를 같은 문양의 받침대에 모두 세우면 태엽 종시계가 멈춘다.",
        "호출 — 빈칸을 누르면, 벽을 돌아 상하좌우 걸음 수로 가장 가까운 종지기 하나가 그 칸까지 걸어온다. 누가 올지는 고를 수 없고 어디서 부를지만 고른다.",
        "동률 — 가장 가까운 종지기가 둘 이상이면 서로 눈치만 보고 아무도 오지 않는다(…). 횟수도 세지 않는다.",
        "받침대 — 집에 들어간 종지기도 다음 호출에 응한다. 남의 받침대 위에 잠시 서는 것도 괜찮다.",
        "영역 보기 — 칸마다 부르면 올 종지기의 색이 칠해진다. 마우스를 올리면 걸어올 길이 보인다.",
        "막다른 길 — 더는 끝낼 수 없는 배치가 되면 알려준다. 되돌리기를 누른다. 힌트는 지금부터 최소 호출의 다음 칸을 표시한다.",
    };

    public override void _Ready()
    {
        base._Ready();
        Say(Intro());
    }

    private string Intro() => $"최소 {_p.Par}번. " + (_p.Ways == 1 ? "가장 짧은 길은 딱 하나입니다." : "빈칸을 눌러 불러 보세요.");

    // ---------- 배치 ----------
    private float CellSize => Mathf.Floor(Mathf.Min(Size.X, Size.Y) * 0.94f / _p.Yard.Width);
    private Vector2 Origin => (Size - new Vector2(CellSize, CellSize) * _p.Yard.Width) / 2;
    private Vector2 CenterOf(int cell) => Origin + new Vector2(cell % _p.Yard.Width + 0.5f, cell / _p.Yard.Width + 0.5f) * CellSize;

    private int CellAt(Vector2 pos)
    {
        Vector2 local = (pos - Origin) / CellSize;
        int c = (int)Mathf.Floor(local.X), r = (int)Mathf.Floor(local.Y);
        int n = _p.Yard.Width;
        return c < 0 || r < 0 || c >= n || r >= n ? -1 : r * n + c;
    }

    // ---------- 입력 ----------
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
            CallCell(CellAt(pos));
        }
    }

    public void CallCell(int cell)
    {
        if (IsFinished || cell < 0) return;
        FlushWalk();
        if (_p.Yard.IsWall(cell)) return;
        var r = _p.TryCall(cell);
        switch (r.Outcome)
        {
            case CallOutcome.Occupied:
                Say($"{Names[r.Ringer]}는 이미 거기 서 있습니다.");
                return;
            case CallOutcome.Tie:
                _tied = r.Tied.ToArray();
                _tieCell = cell;
                _tieTimer = 1.3;
                Say(_tied.Length == _p.RingerCount && r.Steps >= ClockYard.Far
                    ? "아무도 닿을 수 없는 칸입니다."
                    : $"{string.Join(", ", _tied.Select(i => Names[i]))} — 똑같이 {r.Steps}걸음이라 서로 눈치만 봅니다.");
                return;
            case CallOutcome.Moved:
                _tip = -1;
                _walker = r.Ringer;
                _path = r.Path.Skip(1).ToList();
                _stepTimer = StepSeconds;
                Say($"{Names[r.Ringer]}가 {r.Steps}걸음 걸어왔습니다.");
                return;
        }
    }

    private void FlushWalk()
    {
        if (_walker < 0) return;
        _walker = -1;
        _path.Clear();
        AfterMove();
    }

    private void AfterMove()
    {
        if (_p.IsSolved)
        {
            Say($"{_p.Calls}번 만에 전원 귀가! " + (_p.Calls == _p.Par && _p.HintsUsed == 0 ? "최소 횟수입니다." : $"최소는 {_p.Par}번."));
            Finish(_p.Calls);
        }
        else if (_p.IsDeadEnd) Say("여기서는 어떻게 불러도 다 못 보냅니다. 되돌리기를 누르세요.");
        Touch();
    }

    public override void _Process(double delta)
    {
        if (_tieTimer > 0)
        {
            _tieTimer -= delta;
            if (_tieTimer <= 0) { _tied = Array.Empty<int>(); _tieCell = -1; QueueRedraw(); }
        }
        if (_walker < 0) return;
        _stepTimer -= delta;
        if (_stepTimer > 0) return;
        _stepTimer = StepSeconds;
        if (_path.Count > 0) _path.RemoveAt(0);
        if (_path.Count == 0) FlushWalk();
        QueueRedraw();
    }

    public override void Undo()
    {
        FlushWalk();
        if (_p.Undo()) { _tip = -1; Say(""); }
    }

    public override void Restart()
    {
        FlushWalk();
        _p.Restart();
        _tip = -1;
        Say(Intro());
    }

    public override void Hint()
    {
        FlushWalk();
        if (IsFinished) return;
        int left = _p.Remaining();
        if (left < 0) { Say("여기서는 어떻게 불러도 다 못 보냅니다. 되돌리기를 누르세요."); return; }
        _tip = _p.Hint(_tip);
        Say(_tip < 0 ? "" : $"표시한 칸을 부르세요. 여기서부터 최소 {left}번 남았습니다."
            + (_p.ShortestIsUnique() ? " 가장 짧은 길은 딱 하나." : ""));
    }

    public override void Extra()
    {
        _zone = !_zone;
        Touch();
    }

    public override IReadOnlyList<string> Answers() => PuzzleAnswerSheet.ForP01(_p, Names);

    public override void DebugSolve()
    {
        FlushWalk();
        foreach (int cell in _p.SolutionCalls())
        {
            CallCell(cell);
            FlushWalk();
        }
    }

    // ---------- 그리기 ----------
    private Vector2 RingerPosition(int i)
    {
        if (i == _walker && _path.Count > 0) return CenterOf(_path[0]);
        return CenterOf(_p.PositionOf(i));
    }

    public override void _Draw()
    {
        int n = _p.Yard.Width;
        float s = CellSize;
        Vector2 o = Origin;
        Frame(new Rect2(o - new Vector2(10, 10), new Vector2(s * n + 20, s * n + 20)), new Color("#1a1410"), Fade(Brass, 0.7f), 4);
        bool showZone = _zone && _walker < 0 && !IsFinished;
        for (int cell = 0; cell < n * n; cell++)
        {
            var rect = new Rect2(o + new Vector2(cell % n, cell / n) * s + new Vector2(2, 2), new Vector2(s - 4, s - 4));
            if (_p.Yard.IsWall(cell)) { DrawWall(rect); continue; }
            Color floor = (cell % n + cell / n) % 2 == 0 ? Floor : FloorAlt;
            DrawRect(rect, floor);
            if (!showZone) continue;
            var who = _p.ResponderAt(cell);
            if (who.Tie)
            {
                for (int k = -1; k <= 1; k++) DrawCircle(rect.GetCenter() + new Vector2(k * s * 0.12f, -s * 0.36f), s * 0.03f, Fade(Ivory, 0.6f));
            }
            else if (who.Who >= 0) DrawRect(rect, Fade(RingerColors[who.Who], 0.22f));
        }
        // 받침대
        for (int i = 0; i < _p.RingerCount; i++)
        {
            Vector2 c = CenterOf(_p.HomeOf(i));
            DrawCircle(c, s * 0.40f, Fade(RingerColors[i], 0.18f));
            DrawArc(c, s * 0.40f, 0, Mathf.Tau, 48, RingerColors[i], 4, true);
            Symbol(i, c + new Vector2(0, s * 0.26f), s * 0.09f, Fade(RingerColors[i], 0.9f), InkColor, 1.5f);
        }
        // 미리보기 경로
        if (_hover >= 0 && _walker < 0 && !IsFinished && _zone)
        {
            var path = _p.PreviewPath(_hover);
            if (path.Count > 1)
            {
                int who = _p.RingerAt(path[0]);
                var pts = path.Select(CenterOf).ToArray();
                DrawPolyline(pts, InkColor, 11, true);
                DrawPolyline(pts, RingerColors[Math.Max(0, who)], 6, true);
            }
        }
        if (_hover >= 0 && !_p.Yard.IsWall(_hover) && !IsFinished)
            DrawRect(new Rect2(o + new Vector2(_hover % n, _hover / n) * s + new Vector2(3, 3), new Vector2(s - 6, s - 6)), Fade(Ivory, 0.5f), false, 2);
        // 종지기
        for (int i = 0; i < _p.RingerCount; i++) DrawRinger(i, RingerPosition(i), s);
        if (_tip >= 0 && !IsFinished)
            DrawRect(new Rect2(o + new Vector2(_tip % n, _tip / n) * s + new Vector2(5, 5), new Vector2(s - 10, s - 10)), Crimson, false, 6);
        if (_tieCell >= 0)
        {
            Text("딩!", CenterOf(_tieCell), (int)(s * 0.3f), Crimson, s);
            foreach (int i in _tied) Text("…", RingerPosition(i) - new Vector2(0, s * 0.42f), (int)(s * 0.3f), Ivory, s);
        }
    }

    private void DrawWall(Rect2 r)
    {
        DrawRect(r, new Color("#4a3a22"));
        DrawRect(r.Grow(-6), new Color("#5e4a2b"));
        DrawRect(r.Grow(-6), Fade(Brass, 0.55f), false, 2);
        float k = r.Size.X;
        foreach (var off in new[] { new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.18f), new Vector2(0.18f, 0.82f), new Vector2(0.82f, 0.82f) })
            DrawCircle(r.Position + off * k, k * 0.035f, Brass);
        DrawArc(r.GetCenter(), k * 0.2f, 0, Mathf.Tau, 24, Fade(Brass, 0.7f), 3, true);
        for (int t = 0; t < 8; t++)
        {
            Vector2 d = Vector2.FromAngle(Mathf.Tau * t / 8);
            DrawLine(r.GetCenter() + d * k * 0.2f, r.GetCenter() + d * k * 0.27f, Fade(Brass, 0.7f), 4);
        }
    }

    private void DrawRinger(int i, Vector2 c, float s)
    {
        bool home = _p.IsHome(i) && i != _walker;
        bool asking = _tied.Contains(i) && _tieCell >= 0;
        float r = s * 0.25f;
        DrawCircle(c + new Vector2(0, r * 0.9f), r * 0.95f, new Color(0, 0, 0, 0.35f));
        // 종 모양 몸통
        var bell = new[]
        {
            c + new Vector2(-r * 0.55f, -r * 0.55f), c + new Vector2(r * 0.55f, -r * 0.55f),
            c + new Vector2(r * 0.95f, r * 0.75f), c + new Vector2(-r * 0.95f, r * 0.75f),
        };
        DrawColoredPolygon(bell, RingerColors[i]);
        DrawPolyline(new[] { bell[0], bell[1], bell[2], bell[3], bell[0] }, InkColor, 2.5f, true);
        DrawCircle(c + new Vector2(0, -r * 0.85f), r * 0.42f, Ivory);
        DrawArc(c + new Vector2(0, -r * 0.85f), r * 0.42f, 0, Mathf.Tau, 24, InkColor, 2, true);
        Symbol(i, c + new Vector2(0, r * 0.18f), r * 0.38f, Ivory, InkColor, 1.5f);
        if (home) DrawArc(c, r * 1.45f, 0, Mathf.Tau, 40, Fade(Ivory, 0.8f), 3, true);
        if (asking) Text("?", c + new Vector2(r, -r * 1.3f), (int)(r * 0.9f), Ivory, r * 2);
    }
}
