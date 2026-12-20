using System;
using System.Collections.Generic;
using Godot;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Puzzles;

/// <summary>
/// 퍼즐 화면 하나의 공통 틀. 판정은 Core/Puzzles가 하고, 뷰는 그리기·입력·연출만 한다.
/// 아트가 없으므로 모든 그림은 앤티크 팔레트 + 색각 안전 문양으로 코드에서 그린다.
/// </summary>
public abstract partial class PuzzleView : Control
{
    [Signal] public delegate void SolvedEventHandler(int metric);
    [Signal] public delegate void ChangedEventHandler();

    // 공통 팔레트 (docs/spec_v1.0.md §6.1)
    public static readonly Color Brass = new("#d6b36a");
    public static readonly Color Wood = new("#3c2b1e");
    public static readonly Color Ivory = new("#ede6d6");
    public static readonly Color Crimson = new("#c9383e");
    public static readonly Color Teal = new("#4a9b9b");
    public static readonly Color InkColor = new("#14151c");
    public static readonly Color Floor = new("#26211d");
    public static readonly Color FloorAlt = new("#2d2722");

    private static Font _font;
    private bool _finished;

    protected static Font BoardFont => _font ??= UiKit.LoadFont(UiKit.BodyFontPath) ?? ThemeDB.FallbackFont;

    /// <summary>판 아래 안내 한 줄.</summary>
    public string Message { get; private set; } = "";
    public abstract string Goal { get; }
    public abstract string CountText { get; }
    public abstract string[] Rules { get; }
    public virtual bool HasUndo => true;
    public abstract bool CanUndo { get; }
    /// <summary>뷰 고유 버튼(영역 보기, 판 돌리기 등). null이면 없음.</summary>
    public virtual string ExtraLabel => null;
    public bool IsFinished => _finished;
    /// <summary>연출(걷기·공개) 중이면 입력을 받지 않는다.</summary>
    public virtual bool Busy => false;

    public abstract void Undo();
    public abstract void Restart();
    public abstract void Hint();
    public virtual void Extra() { }
    /// <summary>시연용 정답표(디버그 빌드에서만 터미널에 출력).</summary>
    public abstract IReadOnlyList<string> Answers();
    /// <summary>검증 시나리오용: 솔버 해답을 실제 입력 경로로 넣어 끝까지 푼다. 연출은 건너뛴다.</summary>
    public abstract void DebugSolve();

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.None;
    }

    protected void Say(string message)
    {
        Message = message ?? "";
        EmitSignal(SignalName.Changed);
        QueueRedraw();
    }

    protected void Touch()
    {
        EmitSignal(SignalName.Changed);
        QueueRedraw();
    }

    /// <summary>해결 신호는 한 번만 보낸다.</summary>
    protected void Finish(int metric)
    {
        if (_finished) return;
        _finished = true;
        EmitSignal(SignalName.Changed);
        EmitSignal(SignalName.Solved, metric);
    }

    protected static bool IsRelease(InputEvent e, out Vector2 position)
    {
        position = Vector2.Zero;
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } mb)
        {
            position = mb.Position;
            return true;
        }
        return false;
    }

    // ---------- 그리기 도우미 ----------
    protected void Text(string text, Vector2 center, int size, Color color, float width = 400)
    {
        if (size <= 0 || string.IsNullOrEmpty(text)) return; // 첫 배치 전(판 크기 0)에는 글자 크기가 0이 되어 엔진 에러가 난다.
        Vector2 pos = new(center.X - width / 2, center.Y + size * 0.35f);
        DrawString(BoardFont, pos, text, HorizontalAlignment.Center, width, size, color);
    }

    protected void TextLeft(string text, Vector2 pos, int size, Color color)
    {
        if (size <= 0 || string.IsNullOrEmpty(text)) return;
        DrawString(BoardFont, pos, text, HorizontalAlignment.Left, -1, size, color);
    }

    /// <summary>색각 안전 문양: 0 마름모, 1 삼각형, 2 원, 3 사각형, 4 육각형, 5 별.</summary>
    protected void Symbol(int kind, Vector2 c, float r, Color fill, Color outline, float width = 2f)
    {
        Vector2[] pts = SymbolPoints(kind, c, r);
        if (pts == null)
        {
            DrawCircle(c, r, fill);
            DrawArc(c, r, 0, Mathf.Tau, 40, outline, width, true);
            return;
        }
        DrawColoredPolygon(pts, fill);
        var loop = new Vector2[pts.Length + 1];
        pts.CopyTo(loop, 0);
        loop[^1] = pts[0];
        DrawPolyline(loop, outline, width, true);
    }

    protected static Vector2[] SymbolPoints(int kind, Vector2 c, float r)
    {
        switch (kind % 6)
        {
            case 0: return new[] { c + new Vector2(0, -r), c + new Vector2(r * 0.8f, 0), c + new Vector2(0, r), c + new Vector2(-r * 0.8f, 0) };
            case 1: return new[] { c + new Vector2(0, -r), c + new Vector2(r * 0.92f, r * 0.7f), c + new Vector2(-r * 0.92f, r * 0.7f) };
            case 2: return null;
            case 3: return new[] { c + new Vector2(-r * 0.78f, -r * 0.78f), c + new Vector2(r * 0.78f, -r * 0.78f), c + new Vector2(r * 0.78f, r * 0.78f), c + new Vector2(-r * 0.78f, r * 0.78f) };
            case 4:
            {
                var p = new Vector2[6];
                for (int i = 0; i < 6; i++) p[i] = c + Vector2.FromAngle(Mathf.Tau * i / 6 - Mathf.Pi / 2) * r;
                return p;
            }
            default:
            {
                var p = new Vector2[10];
                for (int i = 0; i < 10; i++) p[i] = c + Vector2.FromAngle(Mathf.Tau * i / 10 - Mathf.Pi / 2) * (i % 2 == 0 ? r : r * 0.45f);
                return p;
            }
        }
    }

    protected void Frame(Rect2 rect, Color fill, Color border, float width = 3)
    {
        DrawRect(rect, fill);
        DrawRect(rect, border, false, width);
    }

    protected static Color Fade(Color c, float a) => new(c.R, c.G, c.B, a);
}
