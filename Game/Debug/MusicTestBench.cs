using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace WakeUpAizathoth.Game.Debug;

/// <summary>
/// M1 테스트 트리거 (docs/MILESTONES.md §M1). 개발 전용 씬 Scenes/Debug/MusicTestBench.tscn의 루트.
/// AutoRunSelfTest: 시작 → 1.5초 간격으로 스템 0, 0(중복), 1, 2, 3 소멸 → MUSIC_SELFTEST_DONE 로그.
/// 수동 버튼: P01~P04 완료, 중복 신호, 리셋.
/// </summary>
public partial class MusicTestBench : Control
{
    private const double StepSeconds = 1.5;

    [Export] public bool AutoRunSelfTest { get; set; } = true;

    private readonly List<int> _sequence = new();
    private readonly List<double> _positions = new();
    private MusicDirector _music;
    private int _lastMuted;

    public override void _Ready()
    {
        _music = GetNodeOrNull<MusicDirector>("/root/MusicDirector");
        if (_music == null)
        {
            GD.PushError("MUSIC_SELFTEST_FAIL reason=no_music_director");
            return;
        }

        BuildButtons();
        _music.StemMuted += OnStemMuted;
        _music.ApplyArrangement(new[] { 1, 1, 1, 1 }, "TEST");
        Record();

        if (AutoRunSelfTest)
        {
            RunSelfTest();
        }
    }

    public override void _ExitTree()
    {
        if (_music != null)
        {
            _music.StemMuted -= OnStemMuted;
        }
    }

    private async void RunSelfTest()
    {
        try
        {
            int[] steps = { 0, 0, 1, 2, 3 };
            foreach (int stem in steps)
            {
                await ToSignal(GetTree().CreateTimer(StepSeconds), SceneTreeTimer.SignalName.Timeout);
                _lastMuted = stem;
                _music.MuteStem(stem);
            }

            await ToSignal(GetTree().CreateTimer(StepSeconds), SceneTreeTimer.SignalName.Timeout);
            Finish();
        }
        catch (Exception e)
        {
            GD.PushError($"MUSIC_SELFTEST_FAIL exception={e.GetType().Name}: {e.Message}");
        }
    }

    private void OnStemMuted(int stem) => Record();

    private void Record()
    {
        _sequence.Add(_music.ActiveCount);
        _positions.Add(_music.PlaybackPosition);
        GD.Print($"MUSIC_SELFTEST active={_music.ActiveCount}");
        GD.Print($"MUSIC_POS t={_music.PlaybackPosition.ToString("F3", CultureInfo.InvariantCulture)}");
    }

    private void Finish()
    {
        bool monotonic = true;
        for (int i = 1; i < _positions.Count; i++)
        {
            if (_positions[i] <= _positions[i - 1])
            {
                monotonic = false;
            }
        }

        string sequence = string.Join(",", _sequence);
        int finalDb = (int)Math.Round(_music.GetStemDb(3));

        // Dummy 드라이버(headless game-run)는 믹싱을 하지 않아 재생 위치가 멈춘다. 그때는 단조 증가를 잴 수 없으므로
        // 통과로 치지 않고 "건너뜀"으로 남긴다. 단조 증가 판정은 실제 오디오 실행에서만 한다(HANDOFF D-23).
        string driver = AudioServer.GetDriverName();
        bool canMeasurePosition = driver != "Dummy";
        if (canMeasurePosition)
        {
            GD.Print($"MUSIC_POS_MONOTONIC={(monotonic ? "true" : "false")}");
        }
        else
        {
            GD.Print($"MUSIC_POS_MONOTONIC=skipped driver={driver}");
        }

        GD.Print($"MUSIC_SELFTEST_DONE sequence={sequence} restarts={_music.Restarts} final_db={finalDb}");

        if (sequence != "4,3,2,1,0" || _music.Restarts != 0 || finalDb != -80 || (canMeasurePosition && !monotonic))
        {
            GD.PushError($"MUSIC_SELFTEST_FAIL sequence={sequence} restarts={_music.Restarts} final_db={finalDb} monotonic={monotonic}");
        }
    }

    private void BuildButtons()
    {
        var box = new VBoxContainer { Name = "Buttons", Position = new Vector2(24, 240) };
        AddChild(box);
        string[] labels = { "Complete P01 (bell)", "Complete P02 (box)", "Complete P03 (organ)", "Complete P04 (piano)" };
        for (int i = 0; i < labels.Length; i++)
        {
            int stem = i;
            var button = new Button { Text = labels[i] };
            // Godot 연결은 버튼이 해제될 때 함께 끊긴다(C# 이벤트 += 와 달리 -= 해제가 필요 없음, AGENTS §3).
            button.Connect(BaseButton.SignalName.Pressed, Callable.From(() =>
            {
                _lastMuted = stem;
                _music.MuteStem(stem);
            }));
            box.AddChild(button);
        }

        var duplicate = new Button { Text = "Duplicate last signal" };
        duplicate.Connect(BaseButton.SignalName.Pressed, Callable.From(() => _music.MuteStem(_lastMuted)));
        box.AddChild(duplicate);

        var reset = new Button { Text = "Reset [1,1,1,1]" };
        reset.Connect(BaseButton.SignalName.Pressed, Callable.From(() => _music.ApplyArrangement(new[] { 1, 1, 1, 1 }, "TEST")));
        box.AddChild(reset);
    }
}
