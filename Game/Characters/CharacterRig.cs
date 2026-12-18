using Godot;

namespace WakeUpAizathoth.Game.Characters;

/// <summary>타이틀과 침실에서 같은 이름으로 동작을 재생한다. 원본 리그가 없을 때의 표현은 PlaceholderRig가 맡는다.</summary>
public partial class CharacterRig : Node2D
{
    [Signal] public delegate void StateFinishedEventHandler(string state);

    public static readonly string[] States = ["sleep_idle", "talk_sleepy", "yawn", "finger_flick",
        "pull_blanket", "turn_over", "tap_small_bell", "hand_out_beat", "breath_in", "eyes_open", "awake_gaze"];

    private readonly PlaceholderRig _body = new();
    private readonly AnimationPlayer _player = new();
    public string State { get; private set; } = "sleep_idle";

    public override void _Ready()
    {
        if (GetParent().Name == "CharacterSlot") Scale = new(1.45f,1.45f);
        if (GetParent() is Window) Position = GetViewportRect().Size / 2;
        _body.Name = "Silhouette";
        AddChild(_body);
        AddChild(_player);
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
        _player.AddAnimationLibrary("", library);
        _player.AnimationFinished += OnFinished;
        Play(State);
    }

    public override void _ExitTree() => _player.AnimationFinished -= OnFinished;

    public bool HasState(string state) => System.Array.IndexOf(States, state) >= 0;

    public void Play(string state)
    {
        if (!HasState(state)) return;
        State = state;
        _body.Pose = state;
        _body.Phase = 0;
        _player.Stop();
        _player.Play(state);
    }

    private void OnFinished(StringName name)
    {
        string state = name.ToString();
        Play(state == "eyes_open" ? "awake_gaze" : "sleep_idle");
        EmitSignal(SignalName.StateFinished, state);
    }
}
