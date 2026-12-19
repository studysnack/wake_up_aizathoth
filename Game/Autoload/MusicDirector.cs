using System;
using System.Threading.Tasks;
using Godot;

namespace WakeUpAizathoth.Game;

/// <summary>
/// 4스템 동기 재생기 (기획서 v0.2 §6, ARCHITECTURE.md §4). Autoload 이름: MusicDirector.
/// AudioStreamPlayer 1개 + AudioStreamSynchronized(StreamCount = 4). 스템 순서는 game_manifest.json의 "stems".
/// 소멸: 선형 게인 1→0을 0.6초 동안 Tween으로 보간하고, 매 단계 LinearToDb(Max(gain, 0.0001))를 SetSyncStreamVolume에 전달한다.
/// </summary>
public partial class MusicDirector : Node
{
    public const int StemCount = 4;
    public const double FadeSeconds = 0.6;
    public const float SilentDb = -80.0f;
    private const float MinGain = 0.0001f;
    private const string ManifestPath = "res://data/game_manifest.json";
    private const string StemDirectory = "res://Audio/Stems/";
    private const string MusicBus = "Music";

    [Signal] public delegate void StemGainChangedEventHandler(int stem, float gain);
    [Signal] public delegate void StemMutedEventHandler(int stem);
    [Signal] public delegate void FinalSilenceStartedEventHandler();
    [Signal] public delegate void FinalSilenceFinishedEventHandler();

    private readonly float[] _gains = new float[StemCount];
    private readonly Tween[] _fades = new Tween[StemCount];
    private AudioStreamPlayer _player;
    private AudioStreamSynchronized _sync;
    private int _playCalls;

    // 루프 경계 측정 (M5 Pass 조건 2): 오디오 시계(재생 위치)와 벽시계의 차이가 루프마다 얼마나 벌어지는지.
    private const double DriftBaselineAfterSeconds = 1.0;
    private ulong _playStartUsec;
    private double _lastAudioTime;
    private int _loopCount;
    private double? _baselineOffset;

    /// <summary>스템 이름 (매니페스트 순서: bell, box, organ, piano).</summary>
    public string[] StemNames { get; private set; } = { "bell", "box", "organ", "piano" };

    /// <summary>첫 재생 이후 Play()가 다시 불린 횟수. 4→0 소멸 중에는 0이어야 한다(재시작 없음).</summary>
    public int Restarts => Math.Max(0, _playCalls - 1);

    public bool IsInFinalSilence { get; private set; }

    public bool IsPlaying => _player != null && _player.Playing;

    /// <summary>게인이 0보다 큰 스템 수 (페이드 중인 스템 포함).</summary>
    public int ActiveCount
    {
        get
        {
            int count = 0;
            foreach (float gain in _gains)
            {
                if (gain > 0.0f)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public double PlaybackPosition => _player?.GetPlaybackPosition() ?? 0.0;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        LoadStemNames();

        if (AudioServer.GetBusIndex(MusicBus) < 0)
        {
            GD.PushError($"MUSIC bus '{MusicBus}' is missing (default_bus_layout.tres)");
        }

        _sync = new AudioStreamSynchronized { StreamCount = StemCount };
        for (int i = 0; i < StemCount; i++)
        {
            string path = StemDirectory + StemNames[i] + ".wav";
            var stream = GD.Load<AudioStream>(path);
            if (stream == null)
            {
                GD.PushError($"MUSIC stem not found: {path}");
                continue;
            }

            if (stream is AudioStreamWav wav && wav.LoopMode == AudioStreamWav.LoopModeEnum.Disabled)
            {
                GD.PushWarning($"MUSIC stem is not imported with loop_mode=Forward: {path}");
            }

            _sync.SetSyncStream(i, stream);
            _gains[i] = 1.0f;
            _sync.SetSyncStreamVolume(i, 0.0f);

            // _sync가 참조를 가지므로 C# 래퍼는 바로 놓는다(종료 시 GC 타이밍에 따른 "resources still in use" 방지).
            stream.Dispose();
        }

        _player = new AudioStreamPlayer { Name = "StemPlayer", Stream = _sync, Bus = MusicBus };
        AddChild(_player);
        GD.Print($"MUSIC ready stems={string.Join(",", StemNames)} length={_sync.GetLength():F3}");
    }

    /// <summary>지금까지 지난 루프 경계 수 (재생 시작 이후).</summary>
    public int LoopCount => _loopCount;

    public override void _Process(double delta)
    {
        if (_player == null || !_player.Playing || _sync == null)
        {
            return;
        }

        // Godot 권장 보정: 마지막 믹스 이후 경과 시간을 더하고 출력 지연을 뺀다.
        double audioTime = _player.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix() - AudioServer.GetOutputLatency();
        double length = _sync.GetLength();
        double wall = (Time.GetTicksUsec() - _playStartUsec) / 1_000_000.0;

        if (length > 0 && audioTime + length * 0.5 < _lastAudioTime)
        {
            _loopCount++;
            double offset = wall - (_loopCount * length + audioTime);
            double driftMs = _baselineOffset.HasValue ? (offset - _baselineOffset.Value) * 1000.0 : 0.0;
            GD.Print($"MUSIC_LOOP n={_loopCount} drift_ms={driftMs.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}");
        }
        else if (!_baselineOffset.HasValue && _loopCount == 0 && audioTime >= DriftBaselineAfterSeconds)
        {
            // 재생 시작 지연(첫 믹스·출력 지연)은 상수이므로 1초 지점의 차이를 기준으로 삼고, 이후 벌어짐만 잰다.
            _baselineOffset = wall - audioTime;
        }

        _lastAudioTime = audioTime;
    }

    public override void _ExitTree()
    {
        ReleaseStreams();
    }

    /// <summary>
    /// 정상 종료·시나리오 종료용 비동기 정리(D-A19). 트리의 모든 오디오 플레이어를 멈추고 스트림을 먼저 놓은 뒤,
    /// 오디오 서버가 재생 객체를 치울 수 있게 믹스 여러 번 + 메인 프레임을 기다린다.
    /// (예전 순서 "정지 → 대기 → 스트림 해제 → 즉시 종료"는 해제된 재생 객체가 치워지기 전에 종료되어
    /// 종료 시 AudioStreamWAV·Playback 잔류 경고가 났다.) _ExitTree는 최후 안전망으로 유지한다.
    /// </summary>
    public async Task ShutdownAsync(double timeoutSeconds = 1.0)
    {
        if (!IsInsideTree())
        {
            ReleaseStreams();
            return;
        }

        foreach (Node node in GetTree().Root.FindChildren("*", nameof(AudioStreamPlayer), true, false))
        {
            if (node is AudioStreamPlayer other && other != _player)
            {
                other.Stop();
                other.Stream = null;
            }
        }

        ReleaseStreams();

        double start = Time.GetTicksUsec() / 1_000_000.0;
        double lastMix = start;
        int mixes = 0;
        while (mixes < 3 && Time.GetTicksUsec() / 1_000_000.0 - start < timeoutSeconds)
        {
            if (!IsInsideTree())
            {
                return;
            }

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double stamp = Time.GetTicksUsec() / 1_000_000.0 - AudioServer.GetTimeSinceLastMix();
            if (stamp <= lastMix + 0.001)
            {
                continue;
            }

            lastMix = stamp;
            mixes++;
        }

        // 마지막 믹스에서 지울 표시가 된 재생 객체는 메인 스레드 갱신에서 치워진다.
        for (int i = 0; i < 2 && IsInsideTree(); i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (mixes < 3)
        {
            GD.PushWarning("MUSIC shutdown timed out waiting for audio mix");
        }
    }

    private void ReleaseStreams()
    {
        for (int i = 0; i < StemCount; i++)
        {
            KillFade(i);
        }

        if (_player != null)
        {
            _player.Stop();
            _player.Stream = null;
        }

        _sync?.Dispose();
        _sync = null;
    }

    public float GetGain(int stem) => IsValidStem(stem) ? _gains[stem] : 0.0f;

    public float GetStemDb(int stem) => IsValidStem(stem) && _sync != null ? _sync.GetSyncStreamVolume(stem) : SilentDb;

    public bool IsFading(int stem) => IsValidStem(stem) && _fades[stem] != null && _fades[stem].IsValid() && _fades[stem].IsRunning();

    /// <summary>장면 진입 편성 적용 (§6 표). 페이드 없이 즉시 적용하고, 재생 위치는 리셋하지 않는다.</summary>
    public void ApplyArrangement(int[] mask, string sceneId = "")
    {
        if (mask == null || mask.Length != StemCount)
        {
            GD.PushError($"MUSIC arrangement must have {StemCount} entries");
            return;
        }

        for (int i = 0; i < StemCount; i++)
        {
            KillFade(i);
            SetGain(i, mask[i] != 0 ? 1.0f : 0.0f);
        }

        GD.Print($"MUSIC arrangement=[{string.Join(",", mask)}] scene={sceneId}");
        if (ActiveCount > 0)
        {
            EnsurePlaying();
        }
    }

    /// <summary>
    /// 퍼즐 성공 시 해당 스템을 0.6초 동안 소멸시킨다. 이미 무음이거나 페이드 중이면 무시한다(중복 완료 신호 무시).
    /// 반환값: 새 페이드를 시작했으면 true.
    /// </summary>
    public bool MuteStem(int stem)
    {
        if (!IsValidStem(stem))
        {
            GD.PushError($"MUSIC invalid stem {stem}");
            return false;
        }

        if (_gains[stem] <= 0.0f || IsFading(stem))
        {
            GD.Print($"MUSIC_DUPLICATE_IGNORED stem={stem}");
            return false;
        }

        float from = _gains[stem];
        Tween tween = CreateTween();
        tween.SetProcessMode(Tween.TweenProcessMode.Idle);
        tween.TweenMethod(Callable.From<float>(gain => SetGain(stem, gain)), from, 0.0f, FadeSeconds)
            .SetTrans(Tween.TransitionType.Linear);
        tween.Finished += () => OnFadeFinished(stem);
        _fades[stem] = tween;
        return true;
    }

    /// <summary>P04 해결 후: 재생 정지 → 음량과 무관한 타이머로 정적 유지 → FinalSilenceFinished.</summary>
    public void BeginFinalSilence(double seconds)
    {
        if (IsInFinalSilence)
        {
            GD.Print("MUSIC_DUPLICATE_IGNORED final_silence");
            return;
        }

        IsInFinalSilence = true;
        for (int i = 0; i < StemCount; i++)
        {
            KillFade(i);
            SetGain(i, 0.0f);
        }

        _player.Stop();
        EmitSignal(SignalName.FinalSilenceStarted);
        GD.Print($"MUSIC final_silence_start seconds={seconds:F1}");
        SceneTreeTimer timer = GetTree().CreateTimer(seconds, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
        timer.Timeout += OnFinalSilenceTimeout;
    }

    /// <summary>새 회차 시작 시 최종 정적 상태를 해제한다 (M3에서 사용).</summary>
    public void ResetForNewRun()
    {
        IsInFinalSilence = false;
    }

    private void OnFinalSilenceTimeout()
    {
        GD.Print("MUSIC final_silence_end");
        EmitSignal(SignalName.FinalSilenceFinished);
    }

    private void OnFadeFinished(int stem)
    {
        _fades[stem] = null;
        SetGain(stem, 0.0f);
        EmitSignal(SignalName.StemMuted, stem);
        GD.Print($"MUSIC stem_muted stem={stem} db={GetStemDb(stem):F0} active={ActiveCount}");
    }

    private void SetGain(int stem, float gain)
    {
        gain = Mathf.Clamp(gain, 0.0f, 1.0f);
        _gains[stem] = gain;
        float db = gain <= 0.0f ? SilentDb : Mathf.LinearToDb(Mathf.Max(gain, MinGain));
        _sync?.SetSyncStreamVolume(stem, db);
        EmitSignal(SignalName.StemGainChanged, stem, gain);
    }

    private void KillFade(int stem)
    {
        if (_fades[stem] != null && _fades[stem].IsValid())
        {
            _fades[stem].Kill();
        }

        _fades[stem] = null;
    }

    private void EnsurePlaying()
    {
        if (_player.Playing || IsInFinalSilence)
        {
            return;
        }

        _playCalls++;
        _player.Play();
        _playStartUsec = Time.GetTicksUsec();
        _lastAudioTime = 0.0;
        _loopCount = 0;
        _baselineOffset = null;
    }

    private static bool IsValidStem(int stem) => stem >= 0 && stem < StemCount;

    private void LoadStemNames()
    {
        using FileAccess file = FileAccess.Open(ManifestPath, FileAccess.ModeFlags.Read);
        if (file == null)
        {
            GD.PushError($"MUSIC manifest not found: {ManifestPath}");
            return;
        }

        Variant parsed = Json.ParseString(file.GetAsText());
        if (parsed.VariantType != Variant.Type.Dictionary)
        {
            GD.PushError("MUSIC manifest is not a JSON object");
            return;
        }

        Godot.Collections.Array stems = parsed.AsGodotDictionary()["stems"].AsGodotArray();
        if (stems.Count != StemCount)
        {
            GD.PushError($"MUSIC manifest must list {StemCount} stems");
            return;
        }

        var names = new string[StemCount];
        for (int i = 0; i < StemCount; i++)
        {
            names[i] = stems[i].AsString();
        }

        StemNames = names;
    }
}
