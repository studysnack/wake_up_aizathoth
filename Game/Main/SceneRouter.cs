using System;
using Godot;
using WakeUpAizathoth.Core.Progress;

namespace WakeUpAizathoth.Game.Main;

/// <summary>
/// 장면 ID·모드 관리, 화면 교체, 전환 중 입력 차단 (ARCHITECTURE §1, §3).
/// 화면 전환은 GoTo 하나로만 한다. 전환 중 중복 호출은 무시하고 ROUTE_IGNORED를 남긴다.
/// 화면 씬이 없으면(다른 트랙 작업 전) StubScreen으로 대체한다.
/// </summary>
public partial class SceneRouter : Node
{
    public const string TitleScenePath = "res://Scenes/Title/Title.tscn";
    public const string OpeningScenePath = "res://Scenes/Story/OpeningCutscene.tscn";
    public const string InGameScenePath = "res://Scenes/InGame/InGame.tscn";
    public const string StubScenePath = "res://Scenes/Debug/StubScreen.tscn";

    [Signal] public delegate void RoutedEventHandler(string fromSceneId, string toSceneId, int mode);
    [Signal] public delegate void TransitionFinishedEventHandler(string sceneId);

    /// <summary>암전 시간(나가기 + 들어오기 각각).</summary>
    [Export] public double FadeSeconds { get; set; } = 0.15;

    private Main _shell;
    private Control _screenHost;
    private Control _blocker;
    private ColorRect _fader;
    private GameState _state;
    private MusicDirector _music;
    private ScreenKind? _currentKind;

    public string CurrentSceneId { get; private set; } = "";

    public RouteMode Mode { get; private set; } = RouteMode.Story;

    public bool IsTransitioning { get; private set; }

    public ScreenBase CurrentScreen { get; private set; }

    /// <summary>현재 화면이 StubScreen 대체인지.</summary>
    public bool IsStub { get; private set; }

    public void Configure(Main shell, Control screenHost, Control blocker, ColorRect fader)
    {
        ProcessMode = ProcessModeEnum.Always;
        _shell = shell;
        _screenHost = screenHost;
        _blocker = blocker;
        _fader = fader;
        _state = GetNode<GameState>("/root/GameState");
        _music = GetNode<MusicDirector>("/root/MusicDirector");
        _blocker.Visible = false;
        _fader.Color = new Color(0, 0, 0, 0);
    }

    public override void _ExitTree()
    {
        if (CurrentScreen != null)
        {
            CurrentScreen.Finished -= OnScreenFinished;
        }
    }

    /// <summary>장면 전환. 받아들였으면 true, 무시했으면 false(ROUTE_IGNORED 로그).</summary>
    public bool GoTo(string sceneId, RouteMode mode)
    {
        if (IsTransitioning)
        {
            GD.Print($"ROUTE_IGNORED reason=transitioning target={sceneId} current={CurrentSceneId}");
            return false;
        }

        if (!StoryOrder.IsKnown(sceneId))
        {
            GD.PushError($"ROUTE unknown scene id '{sceneId}'");
            return false;
        }

        if (mode == RouteMode.Practice && !StoryOrder.IsPuzzle(sceneId) && !StoryOrder.IsTitle(sceneId))
        {
            GD.PushError($"ROUTE Practice mode cannot enter '{sceneId}'");
            return false;
        }

        IsTransitioning = true;
        _blocker.Visible = true;
        RunTransition(sceneId, mode);
        return true;
    }

    /// <summary>"게임 시작": 체크포인트를 지우고 C01부터.</summary>
    public bool StartNewGame()
    {
        if (IsTransitioning)
        {
            GD.Print("ROUTE_IGNORED reason=transitioning target=C01 current=" + CurrentSceneId);
            return false;
        }

        _state.StartNewGame();
        _music.ResetForNewRun();
        return GoTo(StoryOrder.FirstStoryScene, RouteMode.Story);
    }

    /// <summary>"이어하기": 체크포인트 장면의 처음으로.</summary>
    public bool Continue()
    {
        string target = _state.ContinueSceneId;
        if (target == null)
        {
            GD.PushWarning("ROUTE continue requested without a checkpoint");
            return false;
        }

        return GoTo(target, RouteMode.Story);
    }

    /// <summary>타이틀로 (일시정지 메뉴, 연습 목록). 엔딩을 봤으면 T1, 아니면 T0.</summary>
    public bool GoToTitle(RouteMode mode) => GoTo(_state.TitleSceneId, mode);

    private async void RunTransition(string sceneId, RouteMode mode)
    {
        try
        {
            await Fade(1.0f);

            string from = CurrentSceneId;
            GD.Print($"ROUTE {(from == "" ? "BOOT" : from)}->{sceneId} mode={mode}");
            ScreenKind kind = StoryOrder.ScreenOf(sceneId);
            if (CurrentScreen == null || _currentKind != kind)
            {
                ReplaceScreen(kind);
            }

            CurrentSceneId = sceneId;
            Mode = mode;
            _state.OnRoute(from, sceneId, mode);
            _music.ApplyArrangement(_state.ArrangementFor(sceneId, mode), sceneId);
            CurrentScreen.Enter(sceneId, mode);
            EmitSignal(SignalName.Routed, from, sceneId, (int)mode);

            await Fade(0.0f);
        }
        catch (Exception e)
        {
            GD.PushError($"ROUTE transition failed: {e.GetType().Name}: {e.Message}");
        }
        finally
        {
            IsTransitioning = false;
            _blocker.Visible = false;
            EmitSignal(SignalName.TransitionFinished, CurrentSceneId);
        }
    }

    private async System.Threading.Tasks.Task Fade(float alpha)
    {
        Tween tween = CreateTween();
        tween.TweenProperty(_fader, "color:a", alpha, FadeSeconds);
        await ToSignal(tween, Tween.SignalName.Finished);
    }

    private void ReplaceScreen(ScreenKind kind)
    {
        if (CurrentScreen != null)
        {
            CurrentScreen.Finished -= OnScreenFinished;
            CurrentScreen.QueueFree();
            CurrentScreen = null;
        }

        string path = PathOf(kind);
        ScreenBase screen = null;
        IsStub = false;
        if (ResourceLoader.Exists(path))
        {
            screen = GD.Load<PackedScene>(path).Instantiate() as ScreenBase;
            if (screen == null)
            {
                GD.PushError($"ROUTE screen root of {path} does not derive from ScreenBase");
            }
        }

        if (screen == null)
        {
            screen = GD.Load<PackedScene>(StubScenePath).Instantiate<ScreenBase>();
            IsStub = true;
            GD.Print($"ROUTE stub screen={kind}");
        }

        screen.Bind(_shell);
        screen.Finished += OnScreenFinished;
        _screenHost.AddChild(screen);
        CurrentScreen = screen;
        _currentKind = kind;
    }

    private void OnScreenFinished(string nextSceneId)
    {
        if (Mode == RouteMode.Practice)
        {
            // 연습은 완료 후 목록(타이틀)으로. E01을 건너뛰고 스토리·T1 상태를 덮어쓰지 않는다.
            GoToTitle(RouteMode.Practice);
            return;
        }

        if (string.IsNullOrEmpty(nextSceneId))
        {
            GD.PushError($"ROUTE screen {CurrentSceneId} finished without a next scene");
            return;
        }

        GoTo(nextSceneId, RouteMode.Story);
    }

    private static string PathOf(ScreenKind kind) => kind switch
    {
        ScreenKind.Title => TitleScenePath,
        ScreenKind.Opening => OpeningScenePath,
        _ => InGameScenePath,
    };
}
