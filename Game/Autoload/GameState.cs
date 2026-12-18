using System;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;

namespace WakeUpAizathoth.Game;

/// <summary>
/// 진행·기록·설정 상태 (Autoload 이름: GameState, 등록 순서 1). 규칙은 Core/Progress, 파일은 SaveStore.
/// Practice 모드는 progress.json을 쓰지 않는다. 진행이 바뀌지 않으면 파일도 쓰지 않는다.
/// </summary>
public partial class GameState : Node
{
    public const string DefaultSaveDirectory = "user://";
    private const string ManifestPath = "res://data/game_manifest.json";

    [Signal] public delegate void SettingsChangedEventHandler();

    private SaveStore _store;
    private string _appliedResolution;
    private bool? _appliedFullscreen;

    public ProgressData Progress { get; private set; } = ProgressData.Defaults();

    public RecordsData Records { get; private set; } = RecordsData.Defaults();

    public SettingsData Settings { get; private set; } = SettingsData.Defaults();

    public ManifestModel Manifest { get; private set; }

    public ArrangementRules Arrangements { get; private set; }

    public string SaveDirectory => _store?.UserDirectory ?? DefaultSaveDirectory;

    public string TitleSceneId => ProgressRules.TitleScene(Progress);

    public bool HasContinue => ProgressRules.HasContinue(Progress);

    public bool CanPractice => ProgressRules.CanPractice(Progress);

    public string ContinueSceneId => ProgressRules.ContinueScene(Progress);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        LoadManifest();
        UseSaveDirectory(DefaultSaveDirectory);
    }

    /// <summary>저장 폴더를 바꾸고 3파일을 다시 읽는다(ScenarioRunner가 테스트 전용 폴더를 쓸 때).</summary>
    public void UseSaveDirectory(string userDirectory)
    {
        _store = new SaveStore(userDirectory);
        Progress = _store.LoadProgress();
        Records = _store.LoadRecords();
        Settings = _store.LoadSettings();
        ApplySettings();
        GD.Print($"SAVE loaded dir={_store.UserDirectory} checkpoint={Progress.CheckpointId ?? "none"} ending_seen={Lower(Progress.EndingSeen)}");
    }

    public string UserPathOf(string fileName) => _store.UserPathOf(fileName);

    public int[] ArrangementFor(string sceneId, RouteMode mode) => Arrangements.For(sceneId, mode);

    /// <summary>SceneRouter가 장면을 바꿀 때 부른다. 진행이 바뀌었을 때만 progress.json을 쓴다.</summary>
    public void OnRoute(string fromSceneId, string toSceneId, RouteMode mode)
    {
        ProgressData next = ProgressRules.OnRoute(Progress, fromSceneId, toSceneId, mode);
        SetProgress(next);
    }

    /// <summary>"게임 시작": 체크포인트만 지운다. ending_seen과 기록은 유지한다.</summary>
    public void StartNewGame() => SetProgress(ProgressRules.NewGame(Progress));

    /// <summary>퍼즐 완료 기록(Story·Practice 공통). 더 좋은 기록이면 records.json에 저장하고 true.</summary>
    public bool ReportPuzzleResult(string stageKey, string metric, int value)
    {
        bool improved = Records.TryImprove(stageKey, metric, value);
        if (improved)
        {
            _store.SaveRecords(Records);
        }

        GD.Print($"RECORD {stageKey} {metric}={value} best={Records.GetBest(stageKey, metric)} improved={Lower(improved)}");
        return improved;
    }

    /// <summary>설정 변경: 즉시 적용한다. save=true이면 settings.json에도 쓴다.</summary>
    public void UpdateSettings(Action<SettingsData> change, bool save)
    {
        SettingsData next = Settings.Clone();
        change(next);
        next.Master = Math.Clamp(next.Master, 0.0, 1.0);
        next.Music = Math.Clamp(next.Music, 0.0, 1.0);
        next.Sfx = Math.Clamp(next.Sfx, 0.0, 1.0);
        next.TextSpeedCps = Math.Clamp(next.TextSpeedCps, SettingsData.MinTextSpeed, SettingsData.MaxTextSpeed);
        if (!SettingsData.IsValidResolution(next.Resolution))
        {
            next.Resolution = SettingsData.ResolutionFhd;
        }

        Settings = next;
        ApplySettings();
        if (save)
        {
            SaveSettings();
        }
    }

    public void SaveSettings()
    {
        _store.SaveSettings(Settings);
        GD.Print("SAVE settings");
    }

    private void SetProgress(ProgressData next)
    {
        if (SaveCodec.Serialize(next) == SaveCodec.Serialize(Progress))
        {
            return;
        }

        Progress = next;
        _store.SaveProgress(Progress);
        GD.Print($"SAVE progress checkpoint={Progress.CheckpointId ?? "none"} ending_seen={Lower(Progress.EndingSeen)}");
    }

    /// <summary>버스 볼륨과 전체 화면. 소멸한 스템은 버스 볼륨과 무관하게 되살아나지 않는다(MusicDirector가 스템별로 관리).</summary>
    private void ApplySettings()
    {
        SetBusVolume("Master", Settings.Master);
        SetBusVolume("Music", Settings.Music);
        SetBusVolume("SFX", Settings.Sfx);

        if (DisplayServer.GetName() != "headless")
        {
            DisplayServer.WindowMode wanted = Settings.Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
            DisplayServer.WindowMode current = DisplayServer.WindowGetMode();
            bool isFull = current == DisplayServer.WindowMode.Fullscreen || current == DisplayServer.WindowMode.ExclusiveFullscreen;
            bool modeChanged = isFull != Settings.Fullscreen || _appliedFullscreen != Settings.Fullscreen;
            if (isFull != Settings.Fullscreen)
            {
                DisplayServer.WindowSetMode(wanted);
            }

            bool resolutionChanged = _appliedResolution != Settings.Resolution;
            if (!Settings.Fullscreen && (resolutionChanged || modeChanged))
            {
                ApplyWindowResolution(SettingsData.FindResolution(Settings.Resolution));
            }

            _appliedFullscreen = Settings.Fullscreen;
            _appliedResolution = Settings.Resolution;
        }

        EmitSignal(SignalName.SettingsChanged);
    }

    private static void ApplyWindowResolution(ResolutionPreset preset)
    {
        var target = new Vector2I(preset.Width, preset.Height);
        if (DisplayServer.WindowGetSize() == target)
        {
            return;
        }

        DisplayServer.WindowSetSize(target);
        int screen = DisplayServer.WindowGetCurrentScreen();
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        if (usable.Size.X > 0 && usable.Size.Y > 0)
        {
            int x = usable.Position.X + Math.Max(0, (usable.Size.X - target.X) / 2);
            int y = usable.Position.Y + Math.Max(0, (usable.Size.Y - target.Y) / 2);
            DisplayServer.WindowSetPosition(new Vector2I(x, y));
        }
    }

    private static void SetBusVolume(string bus, double linear)
    {
        int index = AudioServer.GetBusIndex(bus);
        if (index < 0)
        {
            GD.PushError($"SETTINGS bus '{bus}' is missing");
            return;
        }

        AudioServer.SetBusMute(index, linear <= 0.0);
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb((float)Math.Max(linear, 0.0001)));
    }

    private void LoadManifest()
    {
        using FileAccess file = FileAccess.Open(ManifestPath, FileAccess.ModeFlags.Read);
        if (file == null)
        {
            GD.PushError($"GAMESTATE manifest not found: {ManifestPath}");
            Manifest = new ManifestModel();
        }
        else
        {
            Manifest = ManifestModel.Parse(file.GetAsText());
        }

        Arrangements = new ArrangementRules(Manifest);
    }

    private static string Lower(bool value) => value ? "true" : "false";
}
