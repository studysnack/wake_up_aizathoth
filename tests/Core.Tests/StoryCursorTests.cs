using WakeUpAizathoth.Core.Story;

namespace WakeUpAizathoth.Core.Tests;

public class StoryCursorTests
{
    private readonly DialogueModel _model = DialogueContractTests.LoadDialogue();

    private static void AdvanceToChoice(StoryCursor cursor, string choice, int count)
    {
        string scene = cursor.Scene.Id;
        for (int i = 1; i <= count; i++)
        {
            Assert.Equal($"{scene}.{i:000}", cursor.Current?.Id);
            Assert.Equal(scene == "D01", cursor.IsAutomatic);
            Assert.True(cursor.Advance());
        }
        Assert.Equal(choice, cursor.Current?.Id);
        Assert.True(cursor.IsWaitingForChoice);
        Assert.False(cursor.IsAutomatic);
        Assert.False(cursor.Advance());
        Assert.False(cursor.Choose(4));
        Assert.Equal(choice, cursor.Current?.Id);
    }

    private static void ReadBranch(StoryCursor cursor, string choice, int key, int length)
    {
        Assert.True(cursor.Choose(key));
        Assert.False(cursor.Choose(1));
        for (int i = 1; i <= length; i++)
        {
            Assert.Equal($"{choice}.B{key}.{i:000}", cursor.Current?.Id);
            Assert.False(cursor.IsAutomatic);
            Assert.True(cursor.Advance());
        }
        Assert.True(cursor.IsOptionRead($"{choice}.{key}"));
        Assert.All(cursor.History, entry => Assert.True(entry.Type is "line" or "monologue"));
    }

    [Fact]
    public void Story_D01_Options2And3_ReturnToCH1()
    {
        var cursor = new StoryCursor(_model, "D01");
        AdvanceToChoice(cursor, "D01.CH1", 14);
        ReadBranch(cursor, "D01.CH1", 2, 6);
        Assert.Equal("D01.CH1", cursor.Current?.Id);
        ReadBranch(cursor, "D01.CH1", 3, 4);
        Assert.Equal("D01.CH1", cursor.Current?.Id);
    }

    [Fact]
    public void Story_D01_Option1_GoesToD02()
    {
        var cursor = new StoryCursor(_model);
        for (int i = 0; i < 18; i++)
        {
            Assert.Equal(i < 8 ? "C01" : "C02", cursor.Scene.Id);
            Assert.True(cursor.IsAutomatic);
            Assert.True(cursor.Advance());
        }
        Assert.Equal(11, cursor.History.Count);
        Assert.All(cursor.History, entry => Assert.Equal("monologue", entry.Type));
        AdvanceToChoice(cursor, "D01.CH1", 14);
        ReadBranch(cursor, "D01.CH1", 1, 5);
        Assert.Equal("D02", cursor.Scene.Id);
        Assert.Equal("D02.001", cursor.Current?.Id);
        Assert.False(cursor.IsAutomatic);
    }

    [Fact]
    public void Story_D02_Options2And3_ReturnToCH2()
    {
        var cursor = new StoryCursor(_model, "D02");
        AdvanceToChoice(cursor, "D02.CH2", 18);
        ReadBranch(cursor, "D02.CH2", 2, 4);
        Assert.Equal("D02.CH2", cursor.Current?.Id);
        ReadBranch(cursor, "D02.CH2", 3, 2);
        Assert.Equal("D02.CH2", cursor.Current?.Id);
    }

    [Fact]
    public void Story_D02_Option1_GoesToD03()
    {
        var cursor = new StoryCursor(_model, "D02");
        AdvanceToChoice(cursor, "D02.CH2", 18);
        ReadBranch(cursor, "D02.CH2", 1, 3);
        Assert.Equal("D03", cursor.Scene.Id);
        Assert.Equal("D03.001", cursor.Current?.Id);
        Assert.False(cursor.RecordsEnabled);
    }

    [Fact]
    public void Story_D03_LastLine_EnablesRecordsAndGoesToP01()
    {
        var cursor = new StoryCursor(_model, "D03");
        for (int i = 1; i <= 25; i++)
        {
            Assert.Equal($"D03.{i:000}", cursor.Current?.Id);
            Assert.False(cursor.RecordsEnabled);
            Assert.True(cursor.Advance());
        }
        Assert.Equal("D03.025", cursor.History[^1].Id);
        Assert.True(cursor.RecordsEnabled);
        Assert.Equal("D03.026", cursor.Current?.Id);
        Assert.Equal("rig:turn_over", cursor.Current?.Cue);
        Assert.True(cursor.IsAutomatic);
        Assert.True(cursor.Advance());
        Assert.Equal("P01", cursor.Scene.Id);
        Assert.True(cursor.RecordsEnabled);
        Assert.True(cursor.IsPuzzle);
        Assert.Null(cursor.Current);
        Assert.False(cursor.Advance());
        Assert.Equal("P01", cursor.Scene.Id);
    }

    [Fact]
    public void Story_ReadOptionsAreDimmedButSelectable()
    {
        var cursor = new StoryCursor(_model, "D01");
        AdvanceToChoice(cursor, "D01.CH1", 14);
        Assert.False(cursor.IsOptionRead("D01.CH1.2"));
        ReadBranch(cursor, "D01.CH1", 2, 6);
        Assert.Equal("D01.CH1", cursor.Current?.Id);
        Assert.Equal(new[] { false, true, false },
            cursor.Current!.Options!.Select(option => cursor.IsOptionRead(option.Id)));
        int before = cursor.History.Count;
        ReadBranch(cursor, "D01.CH1", 2, 6);
        Assert.Equal(before + 6, cursor.History.Count);
        Assert.Equal("D01.CH1", cursor.Current?.Id);
        ReadBranch(cursor, "D01.CH1", 1, 5);
        Assert.False(cursor.IsOptionRead("D02.CH2.2"));
        Assert.False(new StoryCursor(_model, "D01").IsOptionRead("D01.CH1.2"));
    }

    [Fact]
    public void Story_P01Outro_PlaysOnceThenGoesToP02()
    {
        var cursor = new StoryCursor(_model, "P01");
        Assert.Null(cursor.Current);
        Assert.True(cursor.StartOutro());
        for (int i = 1; i <= 5; i++)
        {
            Assert.True(cursor.InOutro);
            Assert.Equal($"P01.OUTRO.{i:000}", cursor.Current?.Id);
            Assert.True(cursor.Advance());
        }
        Assert.False(cursor.InOutro);
        Assert.Equal("P02", cursor.Scene.Id);
        Assert.True(cursor.IsPuzzle);
        Assert.Null(cursor.Current);
        Assert.Equal(new[] { "P01.OUTRO.002", "P01.OUTRO.003", "P01.OUTRO.004" }, cursor.History.Select(e => e.Id));
    }

    [Fact]
    public void Story_P04Outro_HandsOffToE01WithoutDuplicateSilence()
    {
        // P04.OUTRO.005~006(정지·숨소리·정적)은 E01.001과 같은 이벤트라 재생하지 않고 E01.001로 넘긴다(spec §7.4).
        var cursor = new StoryCursor(_model, "P04");
        Assert.True(cursor.StartOutro());
        for (int i = 1; i <= 4; i++)
        {
            Assert.Equal($"P04.OUTRO.{i:000}", cursor.Current?.Id);
            Assert.True(cursor.Advance());
        }
        Assert.Equal("E01", cursor.Scene.Id);
        Assert.Equal("E01.001", cursor.Current?.Id);
        Assert.Equal("final_silence", cursor.Current?.Cue);
        int silences = 0, quiet = 0;
        while (cursor.Current is { } entry)
        {
            if (entry.Cue == "final_silence") silences++;
            if (entry.Text == "……조용하구나.") quiet++;
            cursor.Advance();
        }
        Assert.Equal((1, 1), (silences, quiet));
    }

    [Fact]
    public void Story_OutroOnlyFromPuzzleScenes()
    {
        Assert.False(new StoryCursor(_model, "D01").StartOutro());
        Assert.False(new StoryCursor(_model, "E01").StartOutro());
    }
}
