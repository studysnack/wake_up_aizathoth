using Godot;

namespace WakeUpAizathoth.Game.Characters;

/// <summary>타이틀과 침실은 같은 상태 이름을 쓴다. 실제 리그가 없으면 임시 도형으로 재생한다.</summary>
public partial class CharacterRig : Node2D
{
    [Signal] public delegate void StateFinishedEventHandler(string state);

    public static readonly string[] States = ["sleep_idle", "talk_sleepy", "yawn", "finger_flick",
        "pull_blanket", "turn_over", "tap_small_bell", "hand_out_beat", "breath_in", "eyes_open", "awake_gaze"];

    // 실제 리그를 씬 자식으로 붙이면 재생기와 이름이 다른 클립만 지정한다.
    [Export] public AnimationPlayer RigPlayer { get; set; }
    [Export] public Godot.Collections.Dictionary<string, string> AnimationMap { get; set; } = new();

    private PlaceholderRig _body;
    private AnimationPlayer _player;
    public string State { get; private set; } = "sleep_idle";

    public override void _Ready()
    {
        if (GetParent().Name == "CharacterSlot") Scale = new(1.45f, 1.45f);
        if (GetParent() is Window) Position = GetViewportRect().Size / 2;
        _player = RigPlayer ?? BuildPlaceholder();
        _player.AnimationFinished += OnFinished;
        Play(State);
    }

    private AnimationPlayer BuildPlaceholder()
    {
        _body = new PlaceholderRig { Name = "Silhouette" };
        AddChild(_body);
        var player = new AnimationPlayer();
        AddChild(player);
        var library = new AnimationLibrary();
        foreach (string name in States)
        {
            bool loop = name is "sleep_idle" or "awake_gaze" or "talk_sleepy";
            var clip = new Animation
            {
                Length = loop ? 3.6f : name == "hand_out_beat" ? 2.4f : 1.35f,
                LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None
            };
            int track = clip.AddTrack(Animation.TrackType.Value);
            clip.TrackSetPath(track, "Silhouette:Phase");
            clip.TrackInsertKey(track, 0, 0f);
            clip.TrackInsertKey(track, clip.Length, 1f);
            library.AddAnimation(name, clip);
        }
        player.AddAnimationLibrary("", library);
        return player;
    }

    public override void _ExitTree()
    {
        if (_player != null) _player.AnimationFinished -= OnFinished;
    }

    private string ClipName(string state) =>
        RigPlayer != null && AnimationMap.TryGetValue(state, out var mapped) ? mapped : state;

    public bool HasState(string state)
    {
        if (System.Array.IndexOf(States, state) < 0) return false;
        var player = _player ?? RigPlayer;
        return player == null || player.HasAnimation(ClipName(state));
    }

    public void Play(string state)
    {
        if (!HasState(state)) return;
        State = state;
        if (_player == null) return;
        if (_body != null)
        {
            _body.Pose = state;
            _body.Phase = 0;
        }
        _player.Stop();
        _player.Play(ClipName(state));
    }

    private void OnFinished(StringName name)
    {
        string finished = State;
        if (name != ClipName(finished)) return;
        Play(finished == "eyes_open" ? "awake_gaze" : "sleep_idle");
        EmitSignal(SignalName.StateFinished, finished);
    }
}
