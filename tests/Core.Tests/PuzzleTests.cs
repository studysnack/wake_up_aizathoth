using WakeUpAizathoth.Core.Puzzles;
using WakeUpAizathoth.Core.Puzzles.P01NearestCall;
using WakeUpAizathoth.Core.Puzzles.P02MaskExchange;
using WakeUpAizathoth.Core.Puzzles.P03FindObserver;
using WakeUpAizathoth.Core.Puzzles.P04FoldScore;

namespace WakeUpAizathoth.Core.Tests;

public class PuzzleTests
{
    // ---------- P01: 기획서 §5 T자 검증판 (판 칸 10·17이 3 아래 7·8) ----------
    private static readonly int[] Open = { 0, 1, 2, 3, 4, 5, 6, 10, 17 };
    private static ClockYard TYard() => new(7, 3, Enumerable.Range(0, 21).Where(p => !Open.Contains(p)));
    private static int C(int i) => Open[i];
    private static NearestCallPuzzle TBoard() => new(TYard(), new[] { C(1), C(2) }, new[] { C(6), C(0) });

    [Fact]
    public void P01_VerificationBoard_UniqueShortest_8_2_6_0()
    {
        var s = NearestCallSolver.Solve(TYard(), new[] { C(1), C(2) }, new[] { C(6), C(0) });
        Assert.Equal((4, 1, C(8)), (s.MinCalls, s.WaysCapped2, s.FirstCell));
        var p = TBoard();
        Assert.Equal(new[] { C(8), C(2), C(6), C(0) }, p.SolutionCalls());
        Assert.True(p.ShortestIsUnique()); // 힌트의 "가장 짧은 길은 딱 하나"는 전체 탐색의 경로 수와 같아야 한다.
        foreach (int c in new[] { C(8), C(2), C(6), C(0) }) Assert.Equal(CallOutcome.Moved, p.TryCall(c).Outcome);
        Assert.True(p.IsSolved);
        Assert.Equal(4, p.Calls);
    }

    [Fact]
    public void P01_TieAfter8_Press6_NoResponse()
    {
        var p = TBoard();
        var first = p.TryCall(C(8));
        Assert.Equal((CallOutcome.Moved, 1, 3), (first.Outcome, first.Ringer, first.Steps));
        var tie = p.TryCall(C(6));
        Assert.Equal((CallOutcome.Tie, 5), (tie.Outcome, tie.Steps));
        Assert.Equal(new[] { 0, 1 }, tie.Tied);
        Assert.Equal(1, p.Calls);
        Assert.True(p.ResponderAt(C(6)).Tie);
        Assert.Empty(p.PreviewPath(C(6)));
    }

    [Fact]
    public void P01_HomeRingerStillResponds_And_ForeignPedestalAllowed()
    {
        var p = new NearestCallPuzzle(new ClockYard(5, 1, Array.Empty<int>()), new[] { 0, 4 }, new[] { 0, 2 });
        Assert.True(p.IsHome(0));
        Assert.Equal(0, p.TryCall(1).Ringer);
        var foreign = p.TryCall(2);
        Assert.Equal((CallOutcome.Moved, 0), (foreign.Outcome, foreign.Ringer));
        Assert.Equal(1, p.HomeOwnerAt(2));
        Assert.Equal(CallOutcome.Occupied, p.TryCall(2).Outcome);
        Assert.Equal(2, p.Calls);
    }

    [Fact]
    public void P01_UndoRestoresStateAndCount()
    {
        var p = TBoard();
        Assert.False(p.CanUndo);
        p.TryCall(C(8));
        p.TryCall(C(2));
        Assert.True(p.Undo());
        Assert.Equal((1, C(1), C(8)), (p.Calls, p.PositionOf(0), p.PositionOf(1)));
        Assert.True(p.Undo());
        Assert.False(p.CanUndo);
        Assert.Equal(C(2), p.PositionOf(1));
    }

    [Fact]
    public void P01_SolverHint_FirstCell_And_UniqueFlag()
    {
        var p = new NearestCallPuzzle(TYard(), new[] { C(1), C(2) }, new[] { C(6), C(0) }, 4, 1);
        Assert.Equal(C(8), p.Hint());
        Assert.Equal(C(8), p.Hint(C(8)));
        Assert.Equal(1, p.HintsUsed);
        p.TryCall(C(8));
        Assert.Equal(C(2), p.Hint(C(8)));
        Assert.Equal(1, p.Ways);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2026)]
    public void P01_HardGenerator_Solvable(int seed)
    {
        var p = NearestCallGenerator.Generate(NearestCallLevel.Hard, new Random(seed));
        Assert.Equal(8, p.Yard.Walls.Count);
        Assert.InRange(p.Par, 7, 9);
        var calls = p.SolutionCalls();
        Assert.Equal(p.Par, calls.Count);
        Assert.Equal(p.Par + 1, PuzzleAnswerSheet.ForP01(p, new[] { "a", "b", "c" }).Count);
        foreach (int c in calls) Assert.Equal(CallOutcome.Moved, p.TryCall(c).Outcome);
        Assert.True(p.IsSolved);
    }

    // ---------- P02 ----------
    // 5×5, 빨강(0)은 5(1행0열), 파랑(1)은 9(1행4열), 나는 22에서 시작.
    private static MaskExchangePuzzle Example() => new(new BallroomBoard(5, new[] { 5, 9 }, Array.Empty<int>()), 22, new[] { 0, 2, 1 });

    [Fact]
    public void P02_Example_RedBlueRed_MatchesIn3()
    {
        var p = Example();
        Assert.Equal(new[] { 0 }, p.Move(5).SwappedWith);
        Assert.Equal(new[] { 1 }, p.Move(9).SwappedWith);
        var last = p.Move(5);
        Assert.True(last.Solved);
        Assert.Equal(3, p.Swaps);
        Assert.Equal(3, MaskExchangeSolver.Search(Example().Board, 22, "021", "012")!.Value.Left);
    }

    [Fact]
    public void P02_PathPriority_Up_Right_Down_Left()
    {
        var p = new MaskExchangePuzzle(new BallroomBoard(3, Array.Empty<int>(), Array.Empty<int>()), 6, new[] { 0 });
        Assert.Equal(new[] { 6, 3, 0, 1, 2 }, p.PlanPath(6, c => c == 2));
        Assert.Equal(new[] { 0, 1, 2, 5, 8 }, p.PlanPath(0, c => c == 8));
    }

    [Fact]
    public void P02_SameLightFree_ReentrySwapsAgain()
    {
        var p = new MaskExchangePuzzle(new BallroomBoard(5, new[] { 12 }, Array.Empty<int>()), 0, new[] { 1, 0 });
        Assert.False(p.Board.Touches(7, 7));
        var enter = p.Move(7);
        Assert.Equal(1, p.Swaps);
        Assert.True(enter.Solved);
        p = new MaskExchangePuzzle(new BallroomBoard(5, new[] { 12 }, Array.Empty<int>()), 0, new[] { 0, 0 });
        p.Move(7);
        Assert.Equal(MoveOutcome.AlreadyAdjacent, p.Move(12).Outcome);
        p.Move(2);      // 조명 밖으로
        p.Move(7);      // 다시 들어서면 또 교환
        Assert.Equal(2, p.Swaps);
    }

    [Fact]
    public void P02_StopsImmediatelyWhenAllMatch()
    {
        var board = new BallroomBoard(5, new[] { 6 }, new[] { 11, 12, 13, 14 });
        var p = new MaskExchangePuzzle(board, 20, new[] { 1, 0 });
        var r = p.Move(0);
        Assert.True(r.StoppedEarly);
        Assert.True(r.Solved);
        Assert.Equal(5, p.Me);
        Assert.Equal(1, p.Swaps);
    }

    [Fact]
    public void P02_UndoRestoresWholeClickPath()
    {
        var p = Example();
        Assert.False(p.CanUndo);
        p.Move(5);
        int me = p.Me;
        p.Move(9);
        Assert.True(p.Undo());
        Assert.Equal((me, 1), (p.Me, p.Swaps));
        Assert.Equal(new[] { 2, 0, 1 }, p.Hats);
        Assert.True(p.Undo());
        Assert.Equal((22, 0), (p.Me, p.Swaps));
    }

    [Fact]
    public void P02_HardGenerator_Solvable()
    {
        var p = MaskExchangeGenerator.Generate(MaskExchangeLevel.Hard, new Random(3));
        Assert.Equal(4, p.Board.PersonCount);
        Assert.InRange(p.Par, 8, 10);
        var h = p.Hint()!.Value;
        Assert.Equal(p.Par, h.Left);
        Assert.Equal(p.Par, h.TouchCells.Count);
        var clicks = p.SolutionClicks()!;
        Assert.Equal(clicks.Count + 1, PuzzleAnswerSheet.ForP02(p, new[] { "a", "b", "c", "d" }).Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(11)]
    [InlineData(2026)]
    public void P02_SolutionClicks_SolveWithParSwaps(int seed)
    {
        // 정답 클릭을 실제 길찾기로 그대로 누르면 최소 교환 수로 풀려야 한다(다른 조명을 스쳐 가면이 어긋나면 안 됨).
        var p = MaskExchangeGenerator.Generate(MaskExchangeLevel.Hard, new Random(seed));
        var clicks = p.SolutionClicks()!;
        Assert.Equal(clicks[0], p.Hint()!.Value.NextCell);
        foreach (int c in clicks) Assert.Equal(MoveOutcome.Walked, p.Move(c).Outcome);
        Assert.True(p.IsSolved);
        Assert.Equal(p.Par, p.Swaps);
    }

    // ---------- P03: 기획서 §5 검증판 ----------
    private static TheaterBoard VBoard() => TheaterBoard.Parse(new[] { "..B..", ".R.W.", ".BW..", ".R.B.", "....." }, "WRB");

    [Fact]
    public void P03_VerificationBoard_Answer_2_4_North()
    {
        var b = VBoard();
        var photo = TheaterSight.Take(b, b.Cell(2, 4), 0);
        Assert.Contains(photo, o => (o.Forward, o.Side, o.Kind) == (1, -1, 2));
        Assert.Contains(photo, o => (o.Forward, o.Side, o.Kind) == (2, 0, 1));
        Assert.Contains(photo, o => (o.Forward, o.Side, o.Kind) == (1, 1, 3));
        Assert.Equal(new[] { new Spot(b.Cell(2, 4), 0) }, UniqueSolutionValidator.Matches(b, photo));
    }

    [Fact]
    public void P03_Validator_ExactlyOneSolution()
    {
        var b = VBoard();
        Assert.Equal(1, UniqueSolutionValidator.Count(b, TheaterSight.Take(b, b.Cell(2, 4), 0)));
    }

    [Fact]
    public void P03_Occlusion_FirstStatuePerColumn()
    {
        var b = TheaterBoard.Parse(new[] { ".....", ".....", "..R..", "..W..", "....." }, "WR");
        var photo = TheaterSight.Take(b, b.Cell(2, 4), 0);
        Assert.Single(photo);
        Assert.Equal((1, 0, 1), (photo[0].Forward, photo[0].Side, photo[0].Kind));
    }

    [Fact]
    public void P03_OutsideBoardIsFloor()
    {
        var b = VBoard();
        Assert.Empty(TheaterSight.Take(b, b.Cell(0, 0), 0));
        Assert.Equal(-1, TheaterSight.Project(b, b.Cell(0, 0), 0, 1, 0));
        Assert.Empty(TheaterSight.Take(b, b.Cell(0, 0), 3));
    }

    private static FindObserverPuzzle VPuzzle()
    {
        var b = VBoard();
        return new FindObserverPuzzle(b, new[] { new Spot(b.Cell(2, 4), 0), new Spot(0, 2), new Spot(1, 2) });
    }

    [Fact]
    public void P03_WrongKeepsPhoto_BlocksSameCell_ThreeMissesFail_RetryResets()
    {
        var p = VPuzzle();
        var first = p.Guess(p.Board.Cell(0, 4));
        Assert.Equal(GuessOutcome.Wrong, first.Outcome);
        Assert.NotNull(p.Compare);
        Assert.Equal(GuessOutcome.Blocked, p.Guess(p.Board.Cell(0, 4)).Outcome);
        Assert.Equal(GuessOutcome.Blocked, p.Guess(p.Board.Cell(2, 0)).Outcome); // 석상 칸
        Assert.Equal(1, p.Misses);
        Assert.Equal(p.Board.Cell(2, 4), p.Current.Cell);
        Assert.Equal(GuessOutcome.Wrong, p.Guess(p.Board.Cell(1, 4)).Outcome);
        Assert.Equal(GuessOutcome.Failed, p.Guess(p.Board.Cell(3, 4)).Outcome);
        Assert.True(p.IsFailed);
        Assert.Equal(GuessOutcome.Blocked, p.Guess(p.Board.Cell(2, 4)).Outcome);
        p.Retry();
        Assert.Equal((0, 0, false), (p.Found, p.Misses, p.IsOver));
    }

    [Fact]
    public void P03_ThreeCorrectSolves()
    {
        var p = VPuzzle();
        Assert.Equal(3, FindObserverPuzzle.Goal);
        for (int i = 0; i < 2; i++) Assert.Equal(GuessOutcome.Correct, p.Guess(p.Current.Cell).Outcome);
        Assert.Equal(GuessOutcome.Solved, p.Guess(p.Current.Cell).Outcome);
        Assert.True(p.IsSolved);
    }

    [Fact]
    public void P03_HardGenerator_UniqueSpots_And_Hints()
    {
        var p = FindObserverGenerator.Generate(FindObserverLevel.Hard, new Random(5));
        Assert.Equal(15, p.Board.Cells.Count(c => c != 0));
        Assert.Equal(3, p.Spots.Select(s => s.Cell).Distinct().Count());
        foreach (var s in p.Spots)
        {
            var photo = p.Photo(s);
            Assert.True(photo.Count >= 4);
            Assert.All(UniqueSolutionValidator.Matches(p.Board, photo), m => Assert.Equal(s.Cell, m.Cell));
        }
        Assert.Equal(1, p.Hint(new Random(1)));
        Assert.Equal(p.Current.Dir, p.ScreenDirection);
        p.Rotate();
        Assert.Equal((p.Current.Dir + 1) % 4, p.ScreenDirection);
        Assert.Equal(2, p.Hint(new Random(1)));
        var left = Enumerable.Range(0, 49).Where(c => p.Board.IsEmpty(c) && !p.IsBlocked(c)).ToList();
        Assert.Equal(4, left.Count);
        Assert.Contains(p.Current.Cell, left);
        Assert.Equal(4, PuzzleAnswerSheet.ForP03(p).Count);
    }

    // ---------- P04 ----------
    private static ScoreBoard VScore() => new(18, new[] { 6, 7, 9, 11 }, 0, 17);

    [Fact]
    public void P04_CoordFormula_Zigzag()
    {
        Assert.Equal((0, 0), FoldMath.Coord(1, 3));
        Assert.Equal((0, 2), FoldMath.Coord(3, 3));
        Assert.Equal((1, 2), FoldMath.Coord(4, 3));
        Assert.Equal((1, 0), FoldMath.Coord(6, 3));
        Assert.Equal((2, 0), FoldMath.Coord(7, 3));
        Assert.True(FoldMath.Adjacent(0, 5, 3));
    }

    [Fact]
    public void P04_VerificationBoard_Unique3_w3_6_w5_15_w4_18()
    {
        // 기획서 원래 규칙(한 칸 이동마다 1회)으로 본 검증판: 1→6(폭3)→15(폭5)→18(폭4)이 유일한 3회.
        var b = VScore();
        var dist = new Dictionary<int, int> { [0] = 0 };
        var ways = new Dictionary<int, int> { [0] = 1 };
        var q = new Queue<int>(new[] { 0 });
        while (q.Count > 0)
        {
            int x = q.Dequeue();
            for (int y = 0; y < 18; y++)
            {
                if (b.Holes[y] || y == x || !Enumerable.Range(3, 4).Any(w => FoldMath.Adjacent(x, y, w))) continue;
                if (!dist.ContainsKey(y)) { dist[y] = dist[x] + 1; ways[y] = ways[x]; q.Enqueue(y); }
                else if (dist[y] == dist[x] + 1) ways[y] += ways[x];
            }
        }
        Assert.Equal((3, 1), (dist[17], ways[17]));
        Assert.Equal(new[] { 3 }, Enumerable.Range(3, 4).Where(w => FoldMath.Adjacent(0, 5, w)));
        Assert.Equal(new[] { 5 }, Enumerable.Range(3, 4).Where(w => FoldMath.Adjacent(5, 14, w)));
        Assert.Equal(new[] { 4 }, Enumerable.Range(3, 4).Where(w => FoldMath.Adjacent(14, 17, w)));
        // D-31 채택 규칙(접기 횟수): 같은 판은 폭 4·5·6 중 하나로 한 번 접어 바로 닿는다.
        var s = FoldScoreSolver.Solve(b, 3, 6, 0, null)!;
        Assert.Single(s);
        Assert.Equal(new[] { 4, 5, 6 }, Enumerable.Range(3, 4).Where(w => FoldScoreSolver.Reach(b, 0, w).ContainsKey(17)));
    }

    [Fact]
    public void P04_WidthChangeFree_KeepsBeat()
    {
        var p = new FoldScorePuzzle(VScore(), new FoldScoreLevel(18, 3, 6));
        p.SetWidth(5);
        p.SetWidth(3);
        Assert.Equal((0, 0), (p.Position, p.Folds));
        Assert.Equal(FoldMoveOutcome.Moved, p.MoveTo(1).Outcome);
        Assert.Equal(1, p.Folds);
        p.MoveTo(2); // 같은 폭에서 더 움직이면 무료
        Assert.Equal(1, p.Folds);
        p.SetWidth(5);
        Assert.Equal(2, p.Position);
        p.MoveTo(3);
        Assert.Equal(2, p.Folds);
        Assert.True(p.Undo());
        Assert.Equal((2, 1, 3), (p.Position, p.Folds, p.Width));
    }

    [Fact]
    public void P04_IncompleteLastRow_Adjacency()
    {
        Assert.Equal(new[] { 14, 16 }, FoldMath.Near(17, 4, 18).OrderBy(x => x));
    }

    [Fact]
    public void P04_UnfoldedViewIsObservationOnly()
    {
        var p = new FoldScorePuzzle(VScore(), new FoldScoreLevel(18, 3, 6));
        Assert.False(p.IsFolded);
        Assert.Equal(FoldMoveOutcome.Unfolded, p.MoveTo(1).Outcome);
        Assert.Equal((0, 0), (p.Position, p.Folds));
    }

    [Fact]
    public void P04_HardBank_AllBoardsMinFour()
    {
        for (int id = 0; id < ScoreBank.Hard.Length; id++)
        {
            var b = ScoreBank.LoadHard(id);
            Assert.Equal(48, b.Length);
            Assert.False(b.Holes[b.Start]);
            Assert.False(b.Holes[b.Goal]);
            Assert.Equal(b.MinFolds, FoldScoreSolver.Solve(b, 4, 10, b.Start, null)!.Count);
        }
        var p = FoldScorePuzzle.Generate(FoldScoreLevel.Hard, new Random(9));
        foreach (var step in p.Solution()!)
        {
            Assert.True(p.Position == step.Stand || p.Reachable().ContainsKey(step.Stand));
            if (p.Position != step.Stand) p.MoveTo(step.Stand);
            p.SetWidth(step.Width);
            var reach = p.Reachable();
            int target = reach.ContainsKey(p.Board.Goal) ? p.Board.Goal : -1;
            if (target < 0) break;
            p.MoveTo(target);
        }
        Assert.Equal(4, PuzzleAnswerSheet.ForP04(new FoldScorePuzzle(p.Board, FoldScoreLevel.Hard)).Count(l => l.Contains("폭")));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2026)]
    public void P01_UniqueFlag_MatchesSolverWays(int seed)
    {
        var p = NearestCallGenerator.Generate(NearestCallLevel.Hard, new Random(seed));
        Assert.Equal(p.Ways == 1, p.ShortestIsUnique());
    }

    // ---------- 디버그 정답표(PUZZLE_ANSWER): 찍힌 글을 그대로 따라 하면 풀려야 한다 ----------
    private static List<int> CellsIn(IEnumerable<string> lines, int width) => lines
        .Select(l => System.Text.RegularExpressions.Regex.Match(l, @"^\s+\d+\. (\d+)행(\d+)열"))
        .Where(m => m.Success)
        .Select(m => (int.Parse(m.Groups[1].Value) - 1) * width + int.Parse(m.Groups[2].Value) - 1)
        .ToList();

    [Theory]
    [InlineData(1)] [InlineData(7)] [InlineData(42)] [InlineData(2026)]
    public void AnswerSheet_P01_FollowingPrintedCellsSolvesAtPar(int seed)
    {
        var p = NearestCallGenerator.Generate(NearestCallLevel.Hard, new Random(seed));
        var cells = CellsIn(PuzzleAnswerSheet.ForP01(p, new[] { "a", "b", "c" }), p.Yard.Width);
        Assert.Equal(p.Par, cells.Count);
        foreach (int c in cells) Assert.Equal(CallOutcome.Moved, p.TryCall(c).Outcome);
        Assert.True(p.IsSolved);
        Assert.Equal(p.Par, p.Calls);
    }

    [Theory]
    [InlineData(1)] [InlineData(7)] [InlineData(42)] [InlineData(2026)]
    public void AnswerSheet_P02_FollowingPrintedCellsSolvesAtPar(int seed)
    {
        var p = MaskExchangeGenerator.Generate(MaskExchangeLevel.Hard, new Random(seed));
        var lines = PuzzleAnswerSheet.ForP02(p, new[] { "a", "b", "c", "d" });
        foreach (int c in CellsIn(lines, p.Board.Size)) p.Move(c);
        Assert.True(p.IsSolved);
        Assert.Equal(p.Par, p.Swaps);
        Assert.Contains($"최소 {p.Par}회", lines[0]);
    }

    [Theory]
    [InlineData(1)] [InlineData(5)] [InlineData(42)] [InlineData(2026)]
    public void AnswerSheet_P03_PrintedSpotsAreTheAnswers(int seed)
    {
        var p = FindObserverGenerator.Generate(FindObserverLevel.Hard, new Random(seed));
        var lines = PuzzleAnswerSheet.ForP03(p);
        var cells = CellsIn(lines, p.Board.Size);
        Assert.Equal(FindObserverPuzzle.Goal, cells.Count);
        for (int i = 0; i < cells.Count; i++)
        {
            Assert.Contains($"{TheaterSight.DirNames[p.Spots[i].Dir]}향", lines[i + 1]);
            var r = p.Guess(cells[i]);
            Assert.Equal(i + 1 < cells.Count ? GuessOutcome.Correct : GuessOutcome.Solved, r.Outcome);
        }
        Assert.True(p.IsSolved);
    }

    [Theory]
    [InlineData(1)] [InlineData(9)] [InlineData(42)] [InlineData(2026)]
    public void AnswerSheet_P04_FollowingPrintedStepsSolvesWithMinFolds(int seed)
    {
        var p = FoldScorePuzzle.Generate(FoldScoreLevel.Hard, new Random(seed));
        p.SetWidth(p.Level.Hi); // 화면은 가장 넓게 접힌 채 시작한다(P04Roll).
        var lines = PuzzleAnswerSheet.ForP04(p);
        int min = int.Parse(System.Text.RegularExpressions.Regex.Match(lines[0], @"최소 (\d+)번").Groups[1].Value);
        foreach (string line in lines.Skip(1))
        {
            var m = System.Text.RegularExpressions.Regex.Match(line, @"폭 (\d+)로 접고 (\d+)박");
            Assert.True(m.Success, line);
            p.SetWidth(int.Parse(m.Groups[1].Value));
            Assert.Equal(FoldMoveOutcome.Moved, p.MoveTo(int.Parse(m.Groups[2].Value) - 1).Outcome);
        }
        Assert.True(p.IsSolved);
        Assert.Equal(min, p.Folds);
        Assert.Equal(p.Board.MinFolds, p.Folds);
    }
}
