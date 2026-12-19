using Godot;
using System.Linq;
using WakeUpAizathoth.Core.Story;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

/// <summary>표시와 시간만 관리한다. 선택지와 장면 이동은 StoryCursor의 결정을 따른다.</summary>
public partial class StoryPlayer : Control
{
    [Signal] public delegate void HistoryVisibilityChangedEventHandler();
    [Signal] public delegate void SceneDoneEventHandler(string next);
    [Signal] public delegate void PresentedEventHandler(string id, string cue);
    private readonly DialoguePanel _panel = new();
    private readonly ChoiceList _choices = new();
    private readonly HistoryPanel _history = new();
    private readonly AudioStreamPlayer _sfx = new() { Bus = "SFX" };
    private PanelContainer _ownStrip;
    private GameState _state;
    private MusicDirector _music;
    private DialogueModel _model;
    private StoryCursor _cursor;
    private double _wait;
    private bool _running;
    private bool _silence;
    private bool _mutedForIntro;
    public bool Frozen
    {
        get => _frozen;
        set
        {
            _frozen = value;
            _sfx.StreamPaused = value;
        }
    }
    private bool _frozen;
    public bool InSilence => _silence;
    public string EntryId => _cursor?.Current?.Id ?? "";
    public bool Choosing => _cursor?.IsWaitingForChoice == true;
    public bool HistoryOpen => _history.Visible;
    public int ReadOptionCount => Choosing ? _cursor.Current.Options.Count(o => _cursor.IsOptionRead(o.Id)) : 0;
    public bool Revealing => _panel.Visible && _panel.Revealing;
    public int HistoryCount => _history.Count;
    public Button HistoryButton { get; private set; }
    private bool Transitioning => GetParent() is Main.ScreenBase screen && screen.Shell?.Router.IsTransitioning == true;
    public int BlockedInputs { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Theme = UiKit.Dark;
        _model = DialogueModel.Parse(FileAccess.GetFileAsString("res://data/dialogue.json"));
        _state = GetNode<GameState>("/root/GameState");
        _music = GetNode<MusicDirector>("/root/MusicDirector");
        _music.FinalSilenceFinished += SilenceEnded;
        AddChild(_panel);
        AddChild(_choices);
        AddChild(_sfx);
        (_ownStrip, HBoxContainer bar) = DialoguePanel.CreateTopRightStrip(this);
        HistoryButton = DialoguePanel.AddStripButton(bar, "대화 기록", _history.Show);
        AddChild(_history);
        _history.VisibilityChanged += OnHistoryVisibilityChanged;
        Hide();
    }

    /// <summary>부모 화면(InGame)이 단일 상단 띠를 소유할 때 대화 기록 버튼을 그 띠 안으로 옮긴다.</summary>
    public void MountHistoryButton(HBoxContainer bar)
    {
        if (HistoryButton.GetParent() != bar)
        {
            HistoryButton.Reparent(bar, false);
            bar.MoveChild(HistoryButton, 0);
        }
        _ownStrip.Visible = false;
    }

    private void OnHistoryVisibilityChanged() => EmitSignal(SignalName.HistoryVisibilityChanged);

    public override void _ExitTree()
    {
        _history.VisibilityChanged -= OnHistoryVisibilityChanged;
        _music.FinalSilenceFinished -= SilenceEnded;
        _sfx.Stop();
        _sfx.Stream = null;
        RestoreIntroMusic();
    }

    // C02에서 라우터의 편성·재생 위치를 유지하고 네 음이 끝날 때까지 음악 버스만 가린다.
    private void MuteIntroMusic()
    {
        int bus = AudioServer.GetBusIndex("Music");
        if (bus < 0 || AudioServer.IsBusMute(bus)) return;
        _mutedForIntro = true;
        AudioServer.SetBusMute(bus, true);
    }

    private void RestoreIntroMusic()
    {
        if (!_mutedForIntro) return;
        _mutedForIntro = false;
        AudioServer.SetBusMute(AudioServer.GetBusIndex("Music"), false);
    }

    public void StartScene(string id)
    {
        _cursor = new StoryCursor(_model,id);
        _history.Hide();
        _panel.ClearOpening();
        _silence = false;
        _running = true;
        BlockedInputs = 0;
        Show();
        Present();
    }

    /// <summary>퍼즐 성공 후 대화(Pxx.OUTRO)를 재생한다. 끝나면 SceneDone(next). 대화가 없으면 false.</summary>
    public bool StartOutro(string puzzleId)
    {
        var cursor = new StoryCursor(_model, puzzleId);
        if (!cursor.StartOutro()) return false;
        _cursor = cursor;
        _history.Hide();
        _panel.ClearOpening();
        _silence = false;
        _running = true;
        BlockedInputs = 0;
        Show();
        GD.Print($"OUTRO_START id={puzzleId}");
        Present();
        return true;
    }

    public bool InOutro => _running && _cursor?.InOutro == true;

    public void SetOpeningVisualMode(bool hasIllustration) => _panel.SetOpeningVisualMode(hasIllustration);

    private void Present()
    {
        DialogueEntry entry = _cursor.Current;
        bool cutscene = _cursor.Scene.Mode == "cutscene";
        bool showHistory = _cursor.Scene.Mode == "dialogue" && !_cursor.RecordsEnabled;
        HistoryButton.Visible = showHistory;
        if (HistoryButton.GetParent()?.GetParent() == _ownStrip) _ownStrip.Visible = showHistory;
        _choices.Hide();
        _panel.Hide();
        _wait = 1.35;
        if (cutscene)
        {
            _panel.PresentOpening(entry);
            _wait = entry.Type == "direction" ? 2.2 : 1.1 + entry.Text.Length * .045;
        }
        else
        {
            switch (entry.Type)
            {
                case "line":
                case "monologue":
                    _panel.Present(entry, Speaker(entry), _cursor.IsAutomatic);
                    _wait = 1.1 + entry.Text.Length * .045;
                    break;
                case "choice":
                    _choices.Present(_cursor, Choose);
                    break;
            }
        }
        switch (entry.Cue)
        {
            case "sfx:shift_chime": Sound("shift_chime"); _wait = 2.9; break;
            case "music:silence": MuteIntroMusic(); break;
            case "music:arrangement":
                Sound("shift_chime");
                _wait = 2.9;
                break;
            case "final_silence":
                _silence = true;
                _music.BeginFinalSilence(_state.Manifest.Ending.SilenceSeconds);
                break;
            case "blackout": _wait = _state.Manifest.Ending.BlackoutSeconds; break;
            case "rig:hand_out_beat": _wait = 2.4; break;
        }
        EmitSignal(SignalName.Presented,entry.Id,entry.Cue ?? "");
    }

    public DialogueEntry PuzzleNote(string stage, string part) =>
        _model.GetScene(stage).Entries.Single(entry => entry.Id == $"{stage}.{part}");

    public void Sound(string name)
    {
        _sfx.Stream = GD.Load<AudioStream>($"res://Audio/Sfx/{name}.wav");
        _sfx.Play();
    }

    private string Speaker(DialogueEntry entry) =>
        entry.Type == "line" ? _model.Speakers[entry.Speaker].Display : "";

    private void SilenceEnded()
    {
        if (!_silence) return;
        _silence = false;
        Step();
    }

    public override void _Process(double delta)
    {
        if (!_running || Frozen || _history.Visible || _silence || Choosing) return;
        if (_panel.Visible && _panel.Revealing)
        {
            _panel.Tick(delta, _state.Settings.TextSpeedCps);
            return;
        }
        if (!_cursor.IsAutomatic && _cursor.Current.Type != "direction") return;
        _wait -= delta;
        if (_wait <= 0) Step();
    }

    public void Advance()
    {
        if (!_running || Frozen || _history.Visible || _silence || Choosing) return;
        if (_cursor.Current.Type == "direction") return;
        if (_panel.Revealing) _panel.Reveal();
        else Step();
    }

    public void Choose(int key)
    {
        if (_running && !Frozen && !_history.Visible && Choosing && _cursor.Choose(key)) Present();
    }

    private void Step()
    {
        string scene = _cursor.Scene.Id;
        var entry = _cursor.Current;
        if (entry.Type is "line" or "monologue") _history.Append(Speaker(entry),entry.Text);
        if (entry.Cue == "music:arrangement")
            RestoreIntroMusic();
        if (!_cursor.Advance()) return;
        if (_cursor.Scene.Id == scene) { Present(); return; }

        _running = false;
        Hide();
        EmitSignal(SignalName.SceneDone, _cursor.Scene.Id);
    }

    public override void _Input(InputEvent e)
    {
        if (!_running || Frozen) return;
        if (_silence || _cursor.Current.Cue == "blackout")
        {
            if (e.IsPressed()) GD.Print($"INPUT_BLOCKED count={++BlockedInputs} entry={EntryId}");
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Transitioning)
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_history.Visible && e.IsActionPressed("pause"))
        {
            _history.Hide();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!_running || Frozen || _history.Visible || _silence) return;
        if (e.IsActionPressed("advance") || e is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left })
        {
            GetViewport().SetInputAsHandled();
            Advance();
        }
        else if (Choosing)
        {
            for (int n=1;n<=3;n++)
                if (e.IsActionPressed($"choice_{n}"))
                {
                    GetViewport().SetInputAsHandled();
                    Choose(n);
                    break;
                }
        }
    }
}
