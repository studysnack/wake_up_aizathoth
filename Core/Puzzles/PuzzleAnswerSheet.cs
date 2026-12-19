#nullable enable
using System.Collections.Generic;
using System.Linq;
using WakeUpAizathoth.Core.Puzzles.P01NearestCall;
using WakeUpAizathoth.Core.Puzzles.P02MaskExchange;
using WakeUpAizathoth.Core.Puzzles.P03FindObserver;
using WakeUpAizathoth.Core.Puzzles.P04FoldScore;

namespace WakeUpAizathoth.Core.Puzzles;

/// <summary>
/// 시연용 정답표. 디버그 빌드에서만 터미널에 출력한다(뷰가 `PUZZLE_ANSWER` 접두어로 찍는다).
/// 칸은 사람이 읽기 쉽게 1부터 센 "행-열"로, P04 박 번호도 1부터 센다. 정답은 모두 코어 솔버가 계산한다.
/// </summary>
public static class PuzzleAnswerSheet
{
    public static string Cell(int cell, int width) => $"{cell / width + 1}행{cell % width + 1}열";

    public static List<string> ForP01(NearestCallPuzzle puzzle, IReadOnlyList<string> names)
    {
        int w = puzzle.Yard.Width;
        var calls = puzzle.SolutionCalls();
        var lines = new List<string>
        {
            $"P01 최소 {calls.Count}회" + (puzzle.Ways == 1 ? " (최단 해 유일)" : "") + " — 아래 칸을 차례로 누른다",
        };
        var sim = new NearestCallPuzzle(puzzle.Yard,
            Enumerable.Range(0, puzzle.RingerCount).Select(puzzle.PositionOf).ToArray(),
            Enumerable.Range(0, puzzle.RingerCount).Select(puzzle.HomeOf).ToArray());
        for (int i = 0; i < calls.Count; i++)
        {
            var r = sim.TryCall(calls[i]);
            string who = r.Ringer >= 0 && r.Ringer < names.Count ? names[r.Ringer] : $"#{r.Ringer + 1}";
            lines.Add($"  {i + 1}. {Cell(calls[i], w)} → {who} {r.Steps}걸음");
        }
        return lines;
    }

    public static List<string> ForP02(MaskExchangePuzzle puzzle, IReadOnlyList<string> names)
    {
        int n = puzzle.Board.Size;
        var hint = MaskExchangeSolver.Search(puzzle.Board, puzzle.Me, Masks.Key(puzzle.Hats), Masks.Key(Masks.Identity(puzzle.Hats.Length)));
        if (hint is not { } h) return new List<string> { "P02 해 없음" };
        var clicks = puzzle.SolutionClicks();
        if (clicks == null) return new List<string> { "P02 해 없음" };
        var lines = new List<string> { $"P02 최소 {h.Left}회 — 아래 바닥 칸을 차례로 누른다" };
        var sim = new MaskExchangePuzzle(puzzle.Board, puzzle.Me, puzzle.Hats);
        for (int i = 0; i < clicks.Count; i++)
        {
            var r = sim.Move(clicks[i]);
            var who = r.SwappedWith.Select(w => w >= 0 && w < names.Count ? names[w] : $"#{w + 1}").ToList();
            string note = who.Count > 0 ? $" ({string.Join(", ", who)} 조명 진입 → 가면 교환)" : " (걸음만)";
            lines.Add($"  {i + 1}. {Cell(clicks[i], n)}{note}");
        }
        return lines;
    }

    public static List<string> ForP03(FindObserverPuzzle puzzle)
    {
        int n = puzzle.Board.Size;
        var lines = new List<string> { $"P03 관측자 자리 {FindObserverPuzzle.Goal}곳 (판을 돌리기 전 기준, 북 = 위)" };
        for (int i = 0; i < puzzle.Spots.Count; i++)
        {
            var s = puzzle.Spots[i];
            string mark = i < puzzle.Found ? " (맞힘)" : i == puzzle.Found ? " ← 지금" : "";
            lines.Add($"  {i + 1}. {Cell(s.Cell, n)} {TheaterSight.DirNames[s.Dir]}향{mark}");
        }
        return lines;
    }

    public static List<string> ForP04(FoldScorePuzzle puzzle)
    {
        var steps = puzzle.Solution();
        if (steps == null) return new List<string> { "P04 해 없음" };
        var lines = new List<string>
        {
            $"P04 최소 {puzzle.Folds + steps.Count}번 접기 (시작 {puzzle.Board.Start + 1}박 → 등불 {puzzle.Board.Goal + 1}박)",
        };
        if (steps.Count > 0 && steps[0].Stand != puzzle.Position)
            lines.Add($"  0. 지금 모양 그대로 {steps[0].Stand + 1}박까지 기어간다(무료)");
        for (int i = 0; i < steps.Count; i++)
        {
            int to = i + 1 < steps.Count ? steps[i + 1].Stand : puzzle.Board.Goal;
            lines.Add($"  {i + 1}. 폭 {steps[i].Width}로 접고 {to + 1}박{(to == puzzle.Board.Goal ? "(등불)" : "")}을 누른다");
        }
        return lines;
    }
}
