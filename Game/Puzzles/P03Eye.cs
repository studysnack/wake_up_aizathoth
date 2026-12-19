using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WakeUpAizathoth.Core.Puzzles;
using WakeUpAizathoth.Core.Puzzles.P03FindObserver;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Puzzles;

/// <summary>
/// P03 · 눈을 감은 관객 (오카리나). 왼쪽은 관객의 눈에 비친 1인칭 사진(코드 렌더링), 오른쪽은 극장 평면도 각인.
/// 사진을 찍은 빈칸을 찍는다. 3번 맞히면 해결, 누적 3번 틀리면 실패 → 재도전(새 판, 0승 0실수).
/// </summary>
public partial class P03Eye : PuzzleView
{
    private static readonly string[] ScreenDirNames = { "위쪽", "오른쪽", "아래쪽", "왼쪽" };
    private static readonly string[] Captions = { "나 어디 있게?", "또 옮겼다. 어디게?", "마지막이야. 어디게?" };
    private const double RevealSeconds = 1.5;
    private const float VW = 360, VH = 250;

    private readonly Random _rng;
    private FindObserverPuzzle _p;
    private Spot? _reveal;
    private double _revealTimer;
    private bool _solvedPending;
    private int _hover = -1;
    private Button _retry;
    public Button RetryButton => _retry;
    private Control _photoA, _photoB;

    public P03Eye(Random rng)
    {
        _rng = rng;
        _p = FindObserverGenerator.Generate(FindObserverLevel.Hard, rng);
    }

    public P03Eye() : this(new Random()) { }

    public FindObserverPuzzle Puzzle => _p;
    public override bool Busy => _reveal != null;
    public override bool HasUndo => false;
    public override bool CanUndo => false;
    public override string ExtraLabel => _p.IsFailed ? "재도전" : "판 돌리기";
    public override string Goal => "목표: 사진을 찍은 눈의 자리를 3번 맞힌다. 누적 3번 틀리면 실패.";
    public override string CountText => $"찾음 {_p.Found}/{FindObserverPuzzle.Goal}  ·  놓침 {_p.Misses}/{FindObserverPuzzle.Lives}";
    public override string[] Rules => new[]
    {
        "목표 — 왼쪽 사진은 관객이 지금 보고 있는 장면이다. 오른쪽 평면도에서 관객이 서 있는 빈칸을 하나 찍는다. 3번 찾으면 오카리나가 멈춘다.",
        "시야 — 관객은 상하좌우 중 한 방향만 본다. 4칸 너머는 어두워서 보이지 않고, 앞 석상에 가린 석상도 보이지 않는다. 멀어질수록 시야가 부채꼴로 넓어진다.",
        "석상 — 상아(●) 석상과 진홍(▲) 석상 두 가지. 바닥 칸을 세어 \"한 칸 앞 왼쪽에 진홍, 두 칸 앞에 상아\"처럼 읽고 같은 모양을 찾는다.",
        "유일함 — 사진과 맞는 자리는 언제나 한 칸뿐이다.",
        "오답 — 틀리면 같은 사진이 남고, 고른 칸에서 보이는 비교 사진이 아래에 나온다. 틀린 칸은 다시 고를 수 없다. 세 번 놓치면 실패하고 새 판으로 재도전한다(0승 0실수부터).",
        "판 돌리기 — 평면도를 90°씩 돌려 사진과 같은 방향으로 맞춰 볼 수 있다. 힌트 1단계는 시선 방향, 2단계는 후보를 네 칸으로 줄인다.",
    };

    public override void _Ready()
    {
        base._Ready();
        _retry = UiKit.MakeButton("재도전", Retry, 160);
        _retry.Alignment = HorizontalAlignment.Center;
        _retry.Visible = false;
        // 판 위에 겹치므로 불투명한 진홍 패널로 그린다(투명 글자 버튼이 눈 표시에 묻히던 버그).
        foreach (string state in new[] { "normal", "hover", "pressed", "focus" })
        {
            var box = new StyleBoxFlat
            {
                BgColor = state == "hover" ? Crimson.Lightened(0.15f) : Crimson.Darkened(0.25f),
                BorderColor = Brass,
                ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 8, ContentMarginBottom = 8,
            };
            box.SetBorderWidthAll(3);
            box.SetCornerRadiusAll(8);
            _retry.AddThemeStyleboxOverride(state, box);
        }
        foreach (string c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            _retry.AddThemeColorOverride(c, Ivory);
        _retry.AddThemeFontSizeOverride("font_size", 28);
        AddChild(_retry);
        _photoA = new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        _photoB = new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        AddChild(_photoA);
        AddChild(_photoB);
        _photoA.Draw += DrawMainPhoto;
        _photoB.Draw += DrawComparePhoto;
        Layout();
        Say("사진은 관객의 눈에 비친 장면입니다. 서 있는 빈칸을 찍으세요.");
    }

    // ---------- 배치 ----------
    private Rect2 PhotoRect(int index)
    {
        float pw = Mathf.Min(Size.X * 0.48f, (Size.Y - 60) / 2 * VW / VH);
        float ph = pw * VH / VW;
        return new Rect2(new Vector2(8, 30 + index * (ph + 30)), new Vector2(pw, ph));
    }

    private float PlanCell => Mathf.Floor(Mathf.Min(Size.X * 0.46f, Size.Y * 0.9f) / _p.Board.Size);
    private Vector2 PlanOrigin => new(Size.X - PlanCell * _p.Board.Size - 12, (Size.Y - PlanCell * _p.Board.Size) / 2);

    private (int R, int C) Disp(int cell)
    {
        int n = _p.Board.Size, r = cell / n, c = cell % n;
        for (int i = 0; i < _p.Rotation; i++) (r, c) = (c, n - 1 - r);
        return (r, c);
    }

    private int FromDisp(int r, int c)
    {
        int n = _p.Board.Size;
        for (int i = 0; i < _p.Rotation; i++) (r, c) = (n - 1 - c, r);
        return r * n + c;
    }

    private Vector2 PlanCenter(int cell)
    {
        var (r, c) = Disp(cell);
        return PlanOrigin + new Vector2(c + 0.5f, r + 0.5f) * PlanCell;
    }

    private int PlanCellAt(Vector2 pos)
    {
        Vector2 l = (pos - PlanOrigin) / PlanCell;
        int c = (int)Mathf.Floor(l.X), r = (int)Mathf.Floor(l.Y), n = _p.Board.Size;
        return c < 0 || r < 0 || c >= n || r >= n ? -1 : FromDisp(r, c);
    }

    public override void _ExitTree()
    {
        if (_photoA != null) _photoA.Draw -= DrawMainPhoto;
        if (_photoB != null) _photoB.Draw -= DrawComparePhoto;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized) Layout();
    }

    private void Layout()
    {
        if (_retry == null) return;
        _retry.Size = new Vector2(240, 64);
        // 눈 표시(정답 칸)를 가리지 않도록 그 반대쪽 절반의 가운데에 둔다.
        int n = _p.Board.Size;
        bool eyeTop = _p.IsFailed && Disp(_p.Current.Cell).R < n / 2;
        float y = PlanCell * n * (eyeTop ? 0.75f : 0.25f) - 32;
        _retry.Position = PlanOrigin + new Vector2(PlanCell * n / 2 - 120, y);
        foreach (var (photo, index) in new[] { (_photoA, 0), (_photoB, 1) })
        {
            var r = PhotoRect(index);
            photo.Position = r.Position;
            photo.Size = r.Size;
        }
    }

    private void DrawMainPhoto() => DrawPhoto(_photoA, new Rect2(Vector2.Zero, _photoA.Size), _reveal ?? _p.Current);

    private void DrawComparePhoto()
    {
        if (_p.Compare is { } compare) DrawPhoto(_photoB, new Rect2(Vector2.Zero, _photoB.Size), compare);
    }

    // ---------- 입력 ----------
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm)
        {
            int cell = PlanCellAt(mm.Position);
            if (cell != _hover) { _hover = cell; QueueRedraw(); }
            return;
        }
        if (IsRelease(e, out Vector2 pos))
        {
            AcceptEvent();
            Pick(PlanCellAt(pos));
        }
    }

    public void Pick(int cell)
    {
        if (cell < 0 || IsFinished || _reveal != null || _p.IsOver) return;
        if (!_p.Board.IsEmpty(cell)) { Say("석상이 있는 칸입니다. 관객은 빈칸에 서 있습니다."); return; }
        var r = _p.Guess(cell);
        switch (r.Outcome)
        {
            case GuessOutcome.Correct:
            case GuessOutcome.Solved:
                _reveal = r.Answer;
                _revealTimer = RevealSeconds;
                _solvedPending = r.Outcome == GuessOutcome.Solved;
                Say(_solvedPending ? "세 번 다 찾아냈다." : "맞았다! 바로 거기.");
                break;
            case GuessOutcome.Wrong:
                Say("거긴 아닙니다. 두 사진을 비교해 보세요.");
                break;
            case GuessOutcome.Failed:
                Layout();
                _retry.Visible = true;
                _retry.GrabFocus();
                Say("세 번 놓쳤다. 눈 표시가 관객이 있던 자리. 재도전하세요.");
                break;
        }
        Touch();
    }

    public override void _Process(double delta)
    {
        if (_reveal == null) return;
        _revealTimer -= delta;
        if (_revealTimer <= 0) EndReveal();
    }

    private void EndReveal()
    {
        if (_reveal == null) return;
        _reveal = null;
        if (_solvedPending) Finish(_p.Misses);
        else Say("관객이 자리를 옮겼다. 다시 찍으세요.");
        Touch();
    }

    private void Retry()
    {
        _p = FindObserverGenerator.Generate(FindObserverLevel.Hard, _rng);
        _retry.Visible = false;
        _hover = -1;
        if (OS.IsDebugBuild())
            foreach (string line in Answers()) GD.Print($"{PuzzleShell.AnswerPrefix} (재도전) {line}");
        Say("새 무대. 0승 0실수부터 다시 찾습니다.");
    }

    public override void Undo() { }
    public override void Restart() { }

    public override void Hint()
    {
        if (IsFinished || _p.IsOver || _reveal != null) return;
        int level = _p.Hint(_rng);
        if (level == 1) Say($"관객은 지금 화면 기준 {ScreenDirNames[_p.ScreenDirection]}을 보고 있습니다.");
        else if (level == 2) Say("네 칸만 남겼습니다. 이 중 하나입니다.");
        else Say("더 줄 힌트가 없습니다.");
    }

    public override void Extra()
    {
        if (_p.IsFailed) { Retry(); Touch(); return; }
        _p.Rotate();
        Touch();
    }

    public override IReadOnlyList<string> Answers() => PuzzleAnswerSheet.ForP03(_p);

    public override void DebugSolve()
    {
        EndReveal();
        while (!IsFinished && !_p.IsOver)
        {
            Pick(_p.Current.Cell);
            EndReveal();
        }
    }

    // ---------- 그리기 ----------
    public override void _Draw()
    {
        bool showCompare = _p.Compare is { } && _reveal == null;
        TextLeft(_reveal != null ? "들켰다!" : _p.IsFailed ? "거기였는데." : Captions[Math.Min(_p.Found, Captions.Length - 1)], new Vector2(10, 22), 22, Brass);
        _photoB.Visible = showCompare;
        if (showCompare) TextLeft("내가 고른 칸에서 보이는 장면", PhotoRect(1).Position + new Vector2(2, -8), 18, UiKit.MutedText);
        _photoA.QueueRedraw();
        _photoB.QueueRedraw();
        DrawPlan();
    }

    private void DrawPlan()
    {
        int n = _p.Board.Size;
        float s = PlanCell;
        Vector2 o = PlanOrigin;
        Frame(new Rect2(o - new Vector2(10, 10), new Vector2(s * n + 20, s * n + 20)), new Color("#e3d6bd"), new Color("#8c6a3c"), 4);
        Spot? shown = _reveal ?? (_p.IsFailed ? _p.Current : null);
        for (int cell = 0; cell < n * n; cell++)
        {
            Vector2 c = PlanCenter(cell);
            var rect = new Rect2(c - new Vector2(s, s) / 2 + new Vector2(2, 2), new Vector2(s - 4, s - 4));
            var (dr, dc) = Disp(cell);
            DrawRect(rect, (dr + dc) % 2 == 0 ? new Color("#d8c8a8") : new Color("#cbb994"));
            int kind = _p.Board.Cells[cell];
            if (kind != 0)
            {
                DrawCircle(c, s * 0.34f, new Color(0, 0, 0, 0.25f));
                Symbol(kind == 1 ? 2 : 1, c, s * 0.3f, kind == 1 ? Ivory : Crimson, InkColor, 2.5f);
                continue;
            }
            if (_p.WrongCells.Contains(cell))
            {
                DrawLine(c - new Vector2(s, s) * 0.2f, c + new Vector2(s, s) * 0.2f, Crimson, 5, true);
                DrawLine(c + new Vector2(-s, s) * 0.2f, c + new Vector2(s, -s) * 0.2f, Crimson, 5, true);
            }
            else if (_p.Eliminated.Contains(cell)) DrawRect(rect, new Color(0.25f, 0.2f, 0.15f, 0.55f));
            if (cell == _hover && !_p.IsBlocked(cell) && !_p.IsOver && _reveal == null)
                DrawRect(rect, Fade(Teal, 0.8f), false, 4);
        }
        if (shown is { } spot) DrawEye(PlanCenter(spot.Cell), (spot.Dir + _p.Rotation) % 4, s);
        // 북쪽 표시(판을 돌리면 함께 돈다)
        Vector2 north = o + new Vector2(s * n / 2, -26);
        string[] arrows = { "북 ↑", "북 →", "북 ↓", "북 ←" };
        Text(arrows[_p.Rotation % 4], north, 18, UiKit.MutedText, 200);
    }

    private void DrawEye(Vector2 c, int screenDir, float s)
    {
        DrawCircle(c, s * 0.36f, new Color(0.08f, 0.06f, 0.05f, 0.85f));
        var eye = new List<Vector2>();
        for (int i = 0; i <= 16; i++) eye.Add(c + new Vector2(Mathf.Lerp(-s * 0.28f, s * 0.28f, i / 16f), -Mathf.Sin(Mathf.Pi * i / 16f) * s * 0.16f));
        for (int i = 15; i >= 1; i--) eye.Add(c + new Vector2(Mathf.Lerp(-s * 0.28f, s * 0.28f, i / 16f), Mathf.Sin(Mathf.Pi * i / 16f) * s * 0.16f));
        DrawColoredPolygon(eye.ToArray(), Ivory);
        DrawCircle(c, s * 0.1f, Crimson);
        Vector2 d = screenDir switch { 0 => Vector2.Up, 1 => Vector2.Right, 2 => Vector2.Down, _ => Vector2.Left };
        Vector2 tip = c + d * s * 0.5f, side = new(-d.Y, d.X);
        DrawColoredPolygon(new[] { tip, c + d * s * 0.32f + side * s * 0.12f, c + d * s * 0.32f - side * s * 0.12f }, Crimson);
    }

    private void DrawPhoto(CanvasItem ci, Rect2 rect, Spot spot)
    {
        float k = rect.Size.X / VW;
        bool flip = _p.Mirror;
        Vector2 Map(float x, float y) => rect.Position + new Vector2(flip ? VW - x : x, y) * k;
        ci.DrawRect(rect, new Color("#050404"));
        const float F = VW / 2 / 1.17f, hz = 96, E = 0.62f;
        float[] dim = { 1, 1, 0.8f, 0.6f, 0.42f };
        Vector2 P(float s, float f, float y = 0) => Map(VW / 2 + F * s / f, hz + F * (E - y) / f);
        var b = _p.Board;
        int n = b.Size;
        for (int f = TheaterSight.Depth; f >= 0; f--)
            for (int s = -f - 1; s <= f + 1; s++)
            {
                int cell = TheaterSight.Project(b, spot.Cell, spot.Dir, f, s);
                if (cell < 0) continue;
                float f0 = Mathf.Max(0.3f, f - 0.5f), f1 = f + 0.5f, dk = dim[f];
                bool odd = (cell / n + cell % n) % 2 == 1;
                Color tile = odd ? new Color(150 / 255f * dk, 128 / 255f * dk, 96 / 255f * dk) : new Color(205 / 255f * dk, 188 / 255f * dk, 152 / 255f * dk);
                var quad = new[] { P(s - 0.5f, f0), P(s + 0.5f, f0), P(s + 0.5f, f1), P(s - 0.5f, f1) };
                ci.DrawColoredPolygon(quad, tile);
                ci.DrawPolyline(new[] { quad[0], quad[1], quad[2], quad[3], quad[0] }, new Color(60 / 255f * dk, 46 / 255f * dk, 34 / 255f * dk), Mathf.Max(1f, 2.4f / f1 * k), true);
            }
        foreach (var o in TheaterSight.InFan(b, spot.Cell, spot.Dir))
        {
            Vector2 baseP = P(o.Side, o.Forward);
            float u = F * (float)TheaterSight.HalfWidth / o.Forward * k, top = F * 0.95f / o.Forward * k, dk = dim[o.Forward];
            Color col = o.Kind switch
            {
                1 => new Color(248 / 255f * dk, 240 / 255f * dk, 222 / 255f * dk),
                2 => new Color(205 / 255f * dk, 38 / 255f * dk, 50 / 255f * dk),
                _ => new Color(70 / 255f * dk, 70 / 255f * dk, 84 / 255f * dk),
            };
            Color edge = new("#0b0706");
            ci.DrawSetTransform(baseP + new Vector2(0, u * 0.12f), 0, new Vector2(1, 0.3f));
            ci.DrawCircle(Vector2.Zero, u * 1.12f, new Color(0, 0, 0, 0.4f));
            ci.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            var body = new[]
            {
                baseP + new Vector2(-u, 0), baseP + new Vector2(-u * 0.62f, -top * 0.2f), baseP + new Vector2(-u * 0.34f, -top * 0.58f),
                baseP + new Vector2(u * 0.34f, -top * 0.58f), baseP + new Vector2(u * 0.62f, -top * 0.2f), baseP + new Vector2(u, 0),
            };
            ci.DrawColoredPolygon(body, col);
            ci.DrawPolyline(body.Append(body[0]).ToArray(), edge, Mathf.Max(1, 2.6f / o.Forward * k), true);
            Vector2 head = baseP + new Vector2(0, -top * 0.8f);
            ci.DrawCircle(head, u * 0.52f, col);
            ci.DrawArc(head, u * 0.52f, 0, Mathf.Tau, 24, edge, Mathf.Max(1, 2.2f / o.Forward * k), true);
            if (o.Kind == 2) // 진홍 석상은 뾰족한 두건(색각 안전)
                ci.DrawColoredPolygon(new[] { head + new Vector2(-u * 0.45f, -u * 0.25f), head + new Vector2(0, -u * 1.05f), head + new Vector2(u * 0.45f, -u * 0.25f) }, col);
        }
        // 눈꺼풀
        var upper = new List<Vector2> { rect.Position - new Vector2(1, 1), rect.Position + new Vector2(rect.Size.X + 1, -1) };
        for (int i = 16; i >= 0; i--)
        {
            float t = i / 16f;
            float y = Mathf.Lerp(60, 60, t) - 98 * 4 * t * (1 - t) * 0.5f;
            upper.Add(rect.Position + new Vector2(t * rect.Size.X, Mathf.Max(0, y) * k));
        }
        ci.DrawColoredPolygon(upper.ToArray(), Colors.Black);
        var lower = new List<Vector2> { rect.End + new Vector2(1, 1), new Vector2(rect.Position.X - 1, rect.End.Y + 1) };
        for (int i = 0; i <= 16; i++)
        {
            float t = i / 16f;
            float y = VH - 34 + 64 * 4 * t * (1 - t) * 0.5f;
            lower.Add(rect.Position + new Vector2(t * rect.Size.X, Mathf.Min(VH, y) * k));
        }
        ci.DrawColoredPolygon(lower.ToArray(), Colors.Black);
        ci.DrawRect(rect, Fade(Brass, 0.5f), false, 2);
    }
}
