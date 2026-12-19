using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WakeUpAizathoth.Core.Puzzles;
using WakeUpAizathoth.Core.Puzzles.P04FoldScore;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Puzzles;

/// <summary>
/// P04 · 악보 끝의 나방 (클래식 기타). 악보 띠를 폭 w로 지그재그 접어 찢어진 칸을 건너, 밤나방을 반복 기호 위 등불까지 보낸다.
/// 접은 모양 안에서는 자유롭게 기어가고, 새 폭으로 움직일 때만 접기 1회(D-31).
/// </summary>
public partial class P04Roll : PuzzleView
{
    private const double StepSeconds = 0.08;
    private const float TapeHeight = 56;
    private const float ControlsHeight = 70;

    private readonly FoldScorePuzzle _p;
    private int _hover = -1;
    private List<int> _walk = new();
    private int _shown = -1;
    private double _timer;
    private HBoxContainer _controls;
    private Button _unfold;
    private HSlider _slider;
    /// <summary>황동 슬라이더(spec §5 P04). 값 = 한 줄 칸 수.</summary>
    public HSlider WidthSlider => _slider;
    private Label _widthLabel;

    public P04Roll(Random rng)
    {
        _p = FoldScorePuzzle.Generate(FoldScoreLevel.Hard, rng);
        _p.SetWidth(_p.Level.Hi); // 참고 구현처럼 가장 넓게 접힌 채 시작한다(접기는 움직일 때 센다).
    }

    public P04Roll() : this(new Random()) { }

    public FoldScorePuzzle Puzzle => _p;
    public override bool Busy => _shown >= 0;
    public override string Goal => "목표: 찢어진 칸을 피해 밤나방을 악보 끝 반복 기호 위의 등불까지 보낸다.";
    public override string CountText => $"접기 {_p.Folds}  ·  최소 {_p.Board.MinFolds}";
    public override bool CanUndo => _p.CanUndo && !Busy;
    public override string[] Rules => new[]
    {
        "목표 — 밤나방을 등불(마지막 반복 기호)까지 보내면 기타가 멈춘다. 찢어진 칸은 건널 수 없다.",
        "한 줄 — 펼친 악보는 한 줄(1차원)이라 앞뒤로만 이어진다. 찢어진 칸 하나면 길이 끊긴다. 펼친 상태는 구경만 할 수 있다.",
        "접기 — 아래 황동 슬라이더를 밀어 한 줄 폭을 바꾸면 악보가 지그재그로 접혀 위아래 칸도 이웃이 된다. 나방이 선 박 번호는 그대로다. 폭 바꾸기는 공짜다.",
        "기어가기 — 밝게 빛나는 칸이 지금 갈 수 있는 칸이다. 누르면 기어간다.",
        "횟수 — 새 폭으로 접은 채 움직일 때만 접기 1회로 센다. 같은 폭에서 더 돌아다니는 건 세지 않는다. 되돌리기는 마지막 접기 전체를 되돌린다.",
        "힌트 — 지금 자리에서 가장 적게 접는 다음 한 수(어디로 가서 몇 칸 폭으로 접을지)를 알려준다.",
    };

    public override void _Ready()
    {
        base._Ready();
        _controls = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _controls.AddThemeConstantOverride("separation", 14);
        AddChild(_controls);
        // 기획서 §5 P04 "황동 슬라이더로 한 줄 폭 w를 바꾼다"(D-33: −/+ 버튼 대신 채택).
        _slider = new HSlider
        {
            MinValue = _p.Level.Lo,
            MaxValue = _p.Level.Hi,
            Step = 1,
            TickCount = _p.Level.Hi - _p.Level.Lo + 1,
            TicksOnBorders = true,
            CustomMinimumSize = new Vector2(420, 44),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            FocusMode = FocusModeEnum.All,
        };
        var track = new StyleBoxFlat { BgColor = new Color(0.16f, 0.12f, 0.07f), BorderColor = Fade(Brass, 0.6f), ContentMarginTop = 6, ContentMarginBottom = 6 };
        track.SetBorderWidthAll(2);
        track.SetCornerRadiusAll(6);
        _slider.AddThemeStyleboxOverride("slider", track);
        var fill = new StyleBoxFlat { BgColor = Fade(Brass, 0.75f), ContentMarginTop = 6, ContentMarginBottom = 6 };
        fill.SetCornerRadiusAll(6);
        _slider.AddThemeStyleboxOverride("grabber_area", fill);
        _slider.AddThemeStyleboxOverride("grabber_area_highlight", fill);
        _slider.ValueChanged += OnSliderChanged;
        _widthLabel = UiKit.MakeLabel("", 16, Brass);
        _widthLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        _widthLabel.CustomMinimumSize = new Vector2(220, 0);
        _widthLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _unfold = SmallButton("펼치기", () => Fold(FoldScorePuzzle.Unfolded));
        _controls.AddChild(_slider);
        _controls.AddChild(_widthLabel);
        _controls.AddChild(_unfold);
        Layout();
        UpdateControls();
        Say(Intro);
    }

    private void OnSliderChanged(double value) => Fold((int)value);

    public override void _ExitTree()
    {
        if (_slider != null) _slider.ValueChanged -= OnSliderChanged;
    }

    private const string Intro = "황동 슬라이더로 접는 폭을 바꾸고, 밝은 칸을 눌러 기어가세요. 새 폭으로 움직일 때만 접기 1회입니다.";

    private Button SmallButton(string text, Action action)
    {
        var b = UiKit.MakeButton(text, action, 100);
        b.Alignment = HorizontalAlignment.Center;
        b.CustomMinimumSize = new Vector2(150, 52);
        b.AddThemeFontSizeOverride("font_size", UiKit.Font(14));
        return b;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized) Layout();
    }

    private void Layout()
    {
        if (_controls == null) return;
        _controls.Position = new Vector2(0, Size.Y - ControlsHeight + 8);
        _controls.Size = new Vector2(Size.X, ControlsHeight - 8);
    }

    private void UpdateControls()
    {
        if (_widthLabel == null) return;
        _widthLabel.Text = _p.IsFolded ? $"한 줄 {_p.Width}칸" + (_p.IsFreeShape ? " (무료)" : "") : "펼친 악보";
        bool locked = IsFinished || Busy;
        _slider.Editable = !locked;
        if (_p.IsFolded) _slider.SetValueNoSignal(_p.Width);
        _slider.Modulate = _p.IsFolded ? Colors.White : new Color(1, 1, 1, 0.55f);
        _unfold.Disabled = locked || !_p.IsFolded;
    }

    public void Fold(int width)
    {
        if (IsFinished) return;
        Settle();
        if (!_p.SetWidth(width)) return;
        Say(!_p.IsFolded ? "펼친 악보는 구경만 할 수 있습니다." : _p.IsFreeShape ? "이 모양으로 더 돌아다니는 건 세지 않습니다." : "구경 중입니다. 이 모양으로 움직이면 한 번 접은 걸로 칩니다.");
        UpdateControls();
    }

    // ---------- 배치 ----------
    private Rect2 BoardRect => new(0, TapeHeight + 10, Size.X, Mathf.Max(10, Size.Y - TapeHeight - ControlsHeight - 16));
    private int Cols => _p.IsFolded ? _p.Width : _p.Board.Length;
    private int Rows => (_p.Board.Length + Cols - 1) / Cols;
    private float Cell => Mathf.Floor(Mathf.Min(BoardRect.Size.X / Cols, Mathf.Min(BoardRect.Size.Y / Rows, 110)));
    private Vector2 Origin => BoardRect.Position + (BoardRect.Size - new Vector2(Cols, Rows) * Cell) / 2;

    private Vector2 CenterOf(int beat)
    {
        var (r, x) = _p.IsFolded ? FoldMath.At(beat, _p.Width) : (0, beat);
        return Origin + new Vector2(x + 0.5f, r + 0.5f) * Cell;
    }

    private int BeatAt(Vector2 pos)
    {
        Vector2 l = (pos - Origin) / Cell;
        int c = (int)Mathf.Floor(l.X), r = (int)Mathf.Floor(l.Y);
        if (c < 0 || r < 0 || c >= Cols || r >= Rows) return -1;
        int i = _p.IsFolded ? FoldMath.Index(r, c, _p.Width) : c;
        return i < _p.Board.Length ? i : -1;
    }

    // ---------- 입력 ----------
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm)
        {
            int b = BeatAt(mm.Position);
            if (b != _hover) { _hover = b; QueueRedraw(); }
            return;
        }
        if (IsRelease(e, out Vector2 pos))
        {
            AcceptEvent();
            MoveTo(BeatAt(pos));
        }
    }

    public void MoveTo(int beat)
    {
        if (IsFinished || beat < 0) return;
        Settle();
        var r = _p.MoveTo(beat);
        switch (r.Outcome)
        {
            case FoldMoveOutcome.Unfolded: Say("펼친 상태에서는 움직일 수 없습니다. 먼저 접으세요."); return;
            case FoldMoveOutcome.Hole: Say("찢어진 칸은 못 건넙니다."); return;
            case FoldMoveOutcome.NotReachable: Say("거기까지는 길이 이어지지 않았습니다."); return;
            case FoldMoveOutcome.Invalid: return;
        }
        _walk = r.Path.ToList();
        _shown = _walk[0];
        _walk.RemoveAt(0);
        _timer = StepSeconds;
        Say(r.NewFold ? $"{_p.Width}칸 폭으로 접어 움직였습니다. (접기 {_p.Folds}번)" : "같은 모양이라 세지 않습니다.");
        UpdateControls();
    }

    private void Settle()
    {
        if (_shown < 0) return;
        _shown = -1;
        _walk.Clear();
        if (_p.IsSolved)
        {
            Say($"등불에 닿았다! " + (_p.Folds <= _p.Board.MinFolds ? $"가장 적게 접은 답입니다: {string.Join(" → ", _p.UsedWidths)}" : $"{_p.Folds}번 접어서 도착. 최소는 {_p.Board.MinFolds}번입니다."));
            Finish(_p.Folds);
        }
        UpdateControls();
        Touch();
    }

    public override void _Process(double delta)
    {
        if (_shown < 0) return;
        _timer -= delta;
        if (_timer > 0) return;
        _timer = StepSeconds;
        if (_walk.Count == 0) { Settle(); return; }
        _shown = _walk[0];
        _walk.RemoveAt(0);
        QueueRedraw();
    }

    public override void Undo()
    {
        Settle();
        if (_p.Undo()) Say(_p.Folds == 0 ? "처음 자리로 돌아왔습니다." : "");
        UpdateControls();
    }

    public override void Restart()
    {
        Settle();
        _p.Restart();
        _p.SetWidth(_p.Level.Hi);
        Say(Intro);
        UpdateControls();
    }

    public override void Hint()
    {
        Settle();
        if (IsFinished) return;
        var s = _p.Hint();
        if (s == null) return;
        if (s.Count == 0) { Say(_p.IsFreeShape ? "이미 길이 이어졌습니다. 등불을 누르세요." : $"{_p.UsedWidths[^1]}칸으로 접으면 등불까지 이어져 있습니다."); return; }
        var first = s[0];
        Say(first.Stand == _p.Position ? $"여기서 {first.Width}칸씩 접어 보세요." : $"{_p.UsedWidths[^1]}칸 모양에서 {first.Stand + 1}번으로 간 다음, {first.Width}칸씩 접어 보세요.");
    }

    public override IReadOnlyList<string> Answers() => PuzzleAnswerSheet.ForP04(_p);

    public override void DebugSolve()
    {
        Settle();
        for (int guard = 0; guard < 24 && !_p.IsSolved; guard++)
        {
            var steps = _p.Solution();
            if (steps == null) return;
            if (steps.Count == 0)
            {
                _p.SetWidth(_p.UsedWidths[^1]);
                MoveTo(_p.Board.Goal);
                Settle();
                return;
            }
            var step = steps[0];
            if (step.Stand != _p.Position)
            {
                _p.SetWidth(_p.UsedWidths[^1]);
                MoveTo(step.Stand);
                Settle();
            }
            Fold(step.Width);
            MoveTo(steps.Count > 1 ? steps[1].Stand : _p.Board.Goal);
            Settle();
        }
    }

    // ---------- 그리기 ----------
    public override void _Draw()
    {
        IReadOnlyDictionary<int, int> reach = _shown < 0 && !IsFinished ? _p.Reachable() : new Dictionary<int, int>();
        int pos = _shown >= 0 ? _shown : _p.Position;
        DrawTape(reach, pos);
        float s = Cell;
        for (int i = 0; i < _p.Board.Length; i++)
        {
            Vector2 c = CenterOf(i);
            var rect = new Rect2(c - new Vector2(s, s) / 2 + new Vector2(2, 2), new Vector2(s - 4, s - 4));
            if (_p.Board.Holes[i])
            {
                DrawRect(rect, new Color("#120e0c"));
                DrawPolyline(new[] { rect.Position + new Vector2(s * 0.2f, s * 0.15f), rect.Position + new Vector2(s * 0.45f, s * 0.45f), rect.Position + new Vector2(s * 0.3f, s * 0.6f), rect.Position + new Vector2(s * 0.7f, s * 0.85f) }, Fade(Ivory, 0.25f), 2, true);
                continue;
            }
            bool can = reach.ContainsKey(i) && i != _p.Position && _p.IsFolded;
            DrawRect(rect, can ? new Color("#e8d9a8") : new Color("#bfae88"));
            DrawRect(rect, new Color("#5a4630"), false, 1.5f);
            // 악보 오선
            for (int l = 0; l < 3; l++) DrawLine(rect.Position + new Vector2(3, s * (0.3f + 0.15f * l)), rect.Position + new Vector2(s - 7, s * (0.3f + 0.15f * l)), Fade(InkColor, 0.18f), 1);
            if (s >= 26) TextLeft((i + 1).ToString(), rect.Position + new Vector2(4, Mathf.Min(18, s * 0.3f)), (int)Mathf.Clamp(s * 0.22f, 9, 18), Fade(InkColor, 0.7f));
            if (i == _p.Board.Goal) DrawLantern(c, s);
            if (i == _hover && can) DrawRect(rect, Teal, false, 4);
        }
        // 접힌 모양에서 이어진 위아래 연결을 짙은 선으로
        DrawMoth(CenterOf(pos), s);
    }

    private void DrawTape(IReadOnlyDictionary<int, int> reach, int pos)
    {
        int n = _p.Board.Length;
        float w = Mathf.Floor(Size.X / n);
        float x0 = (Size.X - w * n) / 2;
        TextLeft("펼친 악보 (한 줄)", new Vector2(x0, 16), 16, UiKit.MutedText);
        for (int i = 0; i < n; i++)
        {
            var r = new Rect2(x0 + i * w + 1, 24, w - 2, 26);
            DrawRect(r, _p.Board.Holes[i] ? new Color("#120e0c") : reach.ContainsKey(i) && _p.IsFolded ? new Color("#e8c45a") : new Color("#8d7650"));
        }
        DrawColoredPolygon(new[] { new Vector2(x0 + pos * w + w / 2, 50), new Vector2(x0 + pos * w, 56), new Vector2(x0 + pos * w + w, 56) }, Teal);
        DrawCircle(new Vector2(x0 + _p.Board.Goal * w + w / 2, 37), Mathf.Min(8, w * 0.4f), Crimson);
    }

    private void DrawLantern(Vector2 c, float s)
    {
        float r = s * 0.28f;
        DrawCircle(c, r * 1.6f, new Color(1, 0.8f, 0.35f, 0.25f));
        DrawRect(new Rect2(c - new Vector2(r * 0.6f, r * 0.8f), new Vector2(r * 1.2f, r * 1.5f)), new Color("#f4c860"));
        DrawRect(new Rect2(c - new Vector2(r * 0.6f, r * 0.8f), new Vector2(r * 1.2f, r * 1.5f)), InkColor, false, 2);
        DrawLine(c - new Vector2(0, r * 0.8f), c - new Vector2(0, r * 1.2f), InkColor, 2);
        // 반복 기호 :||
        DrawCircle(c + new Vector2(-r * 1.25f, -r * 0.2f), r * 0.1f, InkColor);
        DrawCircle(c + new Vector2(-r * 1.25f, r * 0.25f), r * 0.1f, InkColor);
    }

    private void DrawMoth(Vector2 c, float s)
    {
        float r = s * 0.3f;
        var left = new[] { c, c + new Vector2(-r * 1.1f, -r * 0.7f), c + new Vector2(-r * 0.9f, r * 0.6f) };
        var right = new[] { c, c + new Vector2(r * 0.9f, r * 0.6f), c + new Vector2(r * 1.1f, -r * 0.7f) };
        DrawColoredPolygon(left, new Color("#6b5a7a"));
        DrawColoredPolygon(right, new Color("#6b5a7a"));
        DrawPolyline(new[] { left[0], left[1], left[2], left[0] }, Ivory, 2, true);
        DrawPolyline(new[] { right[0], right[1], right[2], right[0] }, Ivory, 2, true);
        DrawCircle(c, r * 0.22f, InkColor);
        DrawCircle(c + new Vector2(-r * 0.55f, -r * 0.15f), r * 0.12f, Ivory);
        DrawCircle(c + new Vector2(r * 0.55f, -r * 0.15f), r * 0.12f, Ivory);
    }
}
