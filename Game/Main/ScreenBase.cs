using Godot;
using WakeUpAizathoth.Core.Progress;

namespace WakeUpAizathoth.Game.Main;

/// <summary>
/// 화면 계약 (ARCHITECTURE §1). SceneRouter는 이 계약만 안다.
/// 한 화면이 여러 장면 ID를 담으면(InGame: D01~E01) 같은 인스턴스에 Enter가 여러 번 온다.
/// </summary>
public interface IScreen
{
    void Enter(string sceneId, RouteMode mode);
}

/// <summary>
/// 모든 화면 씬 루트의 기반 클래스. 장면이 끝나면 Finish(nextSceneId)로 Finished 신호를 보낸다.
/// Practice 모드에서는 라우터가 다음 장면을 타이틀로 바꾼다(기획서 §4.2 "스토리와 T1 상태를 덮어쓰지 않음").
/// </summary>
public abstract partial class ScreenBase : Control, IScreen
{
    [Signal] public delegate void FinishedEventHandler(string nextSceneId);

    /// <summary>라우터가 화면을 붙일 때 넣어 준다. 오버레이(설정·확인창)와 라우터에 접근하는 통로.</summary>
    public Main Shell { get; private set; }

    public void Bind(Main shell) => Shell = shell;

    public abstract void Enter(string sceneId, RouteMode mode);

    protected void Finish(string nextSceneId) => EmitSignal(SignalName.Finished, nextSceneId);
}
