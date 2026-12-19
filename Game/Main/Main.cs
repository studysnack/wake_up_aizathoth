using System;
using System.Collections.Generic;
using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Main;

/// <summary>
/// 메인 씬 루트 (Scenes/Main.tscn, ARCHITECTURE §1). 레이어를 묶고, 오버레이 창 스택과 Esc(pause)를 관리한다.
/// Esc: 열린 창부터 닫는다. 열린 창이 없고 타이틀이 아니면 일시정지 메뉴를 연다.
/// </summary>
public partial class Main : Node
{
    private readonly List<OverlayPanel> _open = new();
    private Control _focusBeforeOverlay;
    private CanvasLayer _hud;
    private SettingsPanel _settings;
    private CreditsPanel _credits;
    private PauseMenu _pause;
    private ConfirmDialog _confirm;

    public SceneRouter Router { get; private set; }

    public GameState State { get; private set; }

    public bool HasOpenOverlay => _open.Count > 0;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        State = GetNode<GameState>("/root/GameState");
        Router = GetNode<SceneRouter>("SceneRouter");
        _hud = GetNode<CanvasLayer>("Hud");
        _settings = GetNode<SettingsPanel>("Overlay/SettingsPanel");
        _credits = GetNode<CreditsPanel>("Overlay/CreditsPanel");
        _pause = GetNode<PauseMenu>("Overlay/PauseMenu");
        _confirm = GetNode<ConfirmDialog>("Overlay/ConfirmDialog");
        foreach (OverlayPanel panel in new OverlayPanel[] { _settings, _credits, _pause, _confirm })
        {
            panel.Bind(this);
        }

        Router.Configure(this, GetNode<Control>("ScreenHost"), GetNode<Control>("InputBlocker/Blocker"), GetNode<ColorRect>("InputBlocker/Fader"));
        Router.Routed += OnRouted;
        _hud.Visible = false;
        // 창 닫기·Cmd+Q도 타이틀의 '종료'처럼 음악을 정리한 뒤 끝낸다(바로 끝내면 오디오 리소스 잔류 에러).
        GetTree().AutoAcceptQuit = false;
        CallDeferred(MethodName.StartAtTitle);
    }

    public override void _ExitTree()
    {
        if (Router != null)
        {
            Router.Routed -= OnRouted;
        }

        GetTree().Paused = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("pause") || Router.IsTransitioning)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (_open.Count > 0)
        {
            _open[^1].Cancel();
            return;
        }

        if (!StoryOrder.IsTitle(Router.CurrentSceneId))
        {
            OpenPause();
        }
    }

    public void OpenSettings() => Show(_settings);

    public void OpenCredits() => Show(_credits);

    public void OpenPause() => Show(_pause);

    /// <summary>확인 창. 확인을 누르면 onConfirm, 취소·Esc면 onCancel(없어도 됨).</summary>
    public void Confirm(string message, string confirmText, string cancelText, Action onConfirm, Action onCancel = null)
    {
        _confirm.Setup(message, confirmText, cancelText, onConfirm, onCancel);
        Show(_confirm);
    }

    /// <summary>일시정지 메뉴 "타이틀로": 현재 판은 처음부터 다시 시작한다(체크포인트는 그대로).</summary>
    public void ReturnToTitle()
    {
        CloseAllOverlays();
        Router.GoToTitle(Router.Mode);
    }

    public void CloseAllOverlays()
    {
        for (int i = _open.Count - 1; i >= 0; i--)
        {
            _open[i].Close();
        }
    }

    internal void NotifyClosed(OverlayPanel panel)
    {
        _open.Remove(panel);
        UpdatePause();
        RestoreFocusAfterClose();
    }

    private void Show(OverlayPanel panel)
    {
        if (_open.Count == 0)
        {
            _focusBeforeOverlay = GetViewport().GuiGetFocusOwner();
        }

        _open.Remove(panel);
        _open.Add(panel);
        // 스택 맨 위 창이 화면에서도 맨 위에 그려지게 한다(일시정지 위에 설정 등).
        panel.GetParent()?.MoveChild(panel, -1);
        panel.Open();
        UpdatePause();
    }

    private void RestoreFocusAfterClose()
    {
        if (_open.Count > 0)
        {
            _open[^1].Focus();
            return;
        }

        Control previous = _focusBeforeOverlay;
        _focusBeforeOverlay = null;
        if (previous != null && GodotObject.IsInstanceValid(previous) && previous.IsVisibleInTree() && previous.FocusMode != Control.FocusModeEnum.None)
        {
            previous.GrabFocus();
            return;
        }

        if (Router.CurrentScreen is Node screen)
        {
            UiKit.FocusFirstButton(screen);
        }
    }

    /// <summary>게임 화면(타이틀 제외)에서 창이 열려 있으면 트리를 멈춘다. 오버레이·라우터·음악은 Always로 계속 동작.</summary>
    private void UpdatePause()
    {
        GetTree().Paused = _open.Count > 0 && !StoryOrder.IsTitle(Router.CurrentSceneId);

        // 창이 겹치면 맨 위 창만 화면을 어둡게 덮는다(두 겹으로 너무 어두워지지 않게).
        for (int i = 0; i < _open.Count; i++)
        {
            _open[i].SetDimVisible(i == _open.Count - 1);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) QuitGracefully();
    }

    private bool _quitting;

    /// <summary>음악을 정리하고 종료한다. 창 닫기·Cmd+Q·타이틀 '종료'가 모두 이 길로 끝난다.</summary>
    public async void QuitGracefully()
    {
        if (_quitting) return;
        _quitting = true;
        MusicDirector music = GetNodeOrNull<MusicDirector>("/root/MusicDirector");
        if (music != null) await music.ShutdownAsync();
        if (IsInsideTree()) GetTree().Quit();
    }

    private void StartAtTitle()
    {
        // 디버그 빌드 전용 테스트 단축: `-- --start=P03` 처럼 주면 그 장면으로 바로 들어간다(배포 빌드는 무시).
        if (OS.IsDebugBuild())
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                // `--autoquit=4`: 4초 뒤 창 닫기와 같은 정상 종료 경로로 끝낸다(CI·자동 확인용).
                if (arg.StartsWith(AutoQuitArg, StringComparison.Ordinal)
                    && double.TryParse(arg[AutoQuitArg.Length..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double seconds))
                {
                    GetTree().CreateTimer(Math.Max(0.1, seconds), processAlways: true).Timeout += QuitGracefully;
                }
            }
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (!arg.StartsWith(DebugStartArg, StringComparison.Ordinal)) continue;
                string id = arg[DebugStartArg.Length..].Trim().ToUpperInvariant();
                if (StoryOrder.IsKnown(id) && !StoryOrder.IsTitle(id))
                {
                    GD.Print($"DEBUG_START {id}");
                    Router.GoTo(id, RouteMode.Story);
                    return;
                }
                GD.PushWarning($"DEBUG_START unknown scene '{id}'");
            }
        }
        Router.GoToTitle(RouteMode.Story);
    }

    private const string DebugStartArg = "--start=";
    private const string AutoQuitArg = "--autoquit=";

    private void OnRouted(string fromSceneId, string toSceneId, int mode)
    {
        _hud.Visible = StoryOrder.IsPuzzle(toSceneId);
    }
}
