using System;
using System.Collections.Generic;
using Godot;

namespace WakeUpAizathoth.Game.Characters;

/// <summary>타이틀과 침실은 같은 상태 이름을 쓴다. RigbySkeleton2D·AnimationPlayer가 없으면 임시 도형으로 재생한다.</summary>
public partial class CharacterRig : Node2D
{
    [Signal] public delegate void StateFinishedEventHandler(string state);

    public static readonly string[] States = ["sleep_idle", "talk_sleepy", "yawn", "finger_flick",
        "pull_blanket", "turn_over", "tap_small_bell", "hand_out_beat", "breath_in", "eyes_open", "awake_gaze"];

    private static readonly StringName RigbyClassName = "RigbySkeleton2D";
    private static readonly StringName RigbyPlay = "play";
    private static readonly StringName RigbyGetAnimationNames = "get_animation_names";
    private static readonly StringName RigbyGetLoadError = "get_load_error";
    private static readonly StringName RigbyAnimationCompleted = "animation_completed";

    // 실제 리그를 씬 자식으로 붙이면 재생기와 이름이 다른 클립만 지정한다.
    [Export] public AnimationPlayer RigPlayer { get; set; }
    [Export] public Node2D RigbySkeleton { get; set; }
    [Export] public Godot.Collections.Dictionary<string, string> AnimationMap { get; set; } = new();

    private readonly HashSet<string> _rigbyAnimations = new(StringComparer.Ordinal);
    private PlaceholderRig _body;
    private AnimationPlayer _player;
    private Node2D _rigby;
    private Callable _rigbyCompletedCallable;
    private string _rigbyDefaultAsleep;
    private string _rigbyDefaultAwake;
    private string _rigbyCurrentClip;
    public string State { get; private set; } = "sleep_idle";

    public override void _Ready()
    {
        if (GetParent().Name == "CharacterSlot") Scale = new(1.45f, 1.45f);
        if (GetParent() is Window) Position = GetViewportRect().Size / 2;

        if (RigPlayer != null)
        {
            _player = RigPlayer;
            _player.AnimationFinished += OnFinished;
        }
        else if (TryBindRigby())
        {
            _rigbyCompletedCallable = Callable.From<int, string>(OnRigbyCompleted);
            _rigby.Connect(RigbyAnimationCompleted, _rigbyCompletedCallable);
        }
        else
        {
            _player = BuildPlaceholder();
            _player.AnimationFinished += OnFinished;
        }

        Play(State);
    }

    private bool TryBindRigby()
    {
        Node2D candidate = RigbySkeleton ?? FindRigbyChild();
        if (candidate == null || !candidate.IsClass(RigbyClassName)) return false;
        string error = candidate.Call(RigbyGetLoadError).AsString();
        if (!string.IsNullOrEmpty(error))
        {
            GD.PushWarning($"CharacterRig: RigbySkeleton2D load error: {error}");
            return false;
        }

        string[] names = candidate.Call(RigbyGetAnimationNames).AsStringArray();
        if (names.Length == 0) return false;

        _rigby = candidate;
        _rigbyAnimations.Clear();
        foreach (string name in names) _rigbyAnimations.Add(name);

        // 기본 폴백 클립: 눈 감은 상태(기본 첫 클립) / 눈 뜬 상태(두 번째 클립이 있으면 사용).
        _rigbyDefaultAsleep = names[0];
        _rigbyDefaultAwake = names.Length > 1 ? names[1] : names[0];
        return true;
    }

    private Node2D FindRigbyChild()
    {
        foreach (Node child in GetChildren())
        {
            if (child is Node2D node2D && node2D.IsClass(RigbyClassName)) return node2D;
        }
        return null;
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
            bool loop = IsLoopingState(name);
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
        if (_rigby != null && GodotObject.IsInstanceValid(_rigby) && _rigby.IsConnected(RigbyAnimationCompleted, _rigbyCompletedCallable))
        {
            _rigby.Disconnect(RigbyAnimationCompleted, _rigbyCompletedCallable);
        }
    }

    private static bool IsLoopingState(string state) => state is "sleep_idle" or "awake_gaze" or "talk_sleepy";

    private string ClipName(string state) =>
        RigPlayer != null && AnimationMap.TryGetValue(state, out var mapped) ? mapped : state;

    private string ResolveRigbyClip(string state)
    {
        if (AnimationMap.TryGetValue(state, out string mapped) && _rigbyAnimations.Contains(mapped)) return mapped;
        if (_rigbyAnimations.Contains(state)) return state;
        return state is "eyes_open" or "awake_gaze" ? _rigbyDefaultAwake : _rigbyDefaultAsleep;
    }

    public bool HasState(string state)
    {
        if (Array.IndexOf(States, state) < 0) return false;
        if (_rigby != null) return !string.IsNullOrEmpty(ResolveRigbyClip(state));
        var player = _player ?? RigPlayer;
        return player == null || player.HasAnimation(ClipName(state));
    }

    public void Play(string state)
    {
        if (!HasState(state)) return;
        State = state;
        if (_rigby != null)
        {
            string clip = ResolveRigbyClip(state);
            if (!string.IsNullOrEmpty(clip) && clip != _rigbyCurrentClip)
            {
                // 같은 클립이면 대사 진행에 따라 0초로 초기화하지 않고 이어서 재생한다.
                // animation_completed는 루프 중에도 매 바퀴 끝에 발생하므로 루프로 재생해 끊김을 막는다.
                _rigbyCurrentClip = clip;
                _rigby.Call(RigbyPlay, clip, true, 0.2f);
            }
            return;
        }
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

    private void OnRigbyCompleted(int track, string animName)
    {
        if (track != 0 || IsLoopingState(State)) return;
        string finished = State;
        if (animName != ResolveRigbyClip(finished)) return;
        Play(finished == "eyes_open" ? "awake_gaze" : "sleep_idle");
        EmitSignal(SignalName.StateFinished, finished);
    }
}
