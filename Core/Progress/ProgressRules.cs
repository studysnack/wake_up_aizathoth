namespace WakeUpAizathoth.Core.Progress;

/// <summary>
/// 진행 규칙 (ARCHITECTURE §3, §5.3, 기획서 §4.2). 모든 메서드는 입력을 바꾸지 않고 새 ProgressData를 돌려준다.
/// </summary>
public static class ProgressRules
{
    /// <summary>
    /// 장면에 들어갈 때. Story 모드의 본편 장면(C01~E01)만 체크포인트를 갱신한다.
    /// Practice 모드와 타이틀(T0·T1) 진입은 진행을 바꾸지 않는다.
    /// </summary>
    public static ProgressData EnterScene(ProgressData progress, string sceneId, RouteMode mode)
    {
        ProgressData next = progress.Clone();
        if (mode == RouteMode.Story && StoryOrder.IsCheckpoint(sceneId))
        {
            next.CheckpointId = sceneId;
        }

        return next;
    }

    /// <summary>E01 → T1 (Story): 완주. 엔딩 열람을 기록하고 회차를 닫는다(이어하기 없음).</summary>
    public static ProgressData CompleteEnding(ProgressData progress)
    {
        ProgressData next = progress.Clone();
        next.EndingSeen = true;
        next.CheckpointId = null;
        return next;
    }

    /// <summary>"게임 시작": 체크포인트만 지운다. ending_seen과 records(별도 파일)는 유지한다.</summary>
    public static ProgressData NewGame(ProgressData progress)
    {
        ProgressData next = progress.Clone();
        next.CheckpointId = null;
        return next;
    }

    public static bool HasContinue(ProgressData progress) => progress.CheckpointId != null;

    /// <summary>이어하기 목적지 = 체크포인트 장면의 처음. 없으면 null.</summary>
    public static string ContinueScene(ProgressData progress) => progress.CheckpointId;

    /// <summary>타이틀 장면: 엔딩을 봤으면 항상 T1(무음), 아니면 T0 (HANDOFF Q-04 기본값).</summary>
    public static string TitleScene(ProgressData progress) => progress.EndingSeen ? StoryOrder.TitleAwake : StoryOrder.TitleAsleep;

    /// <summary>퍼즐 다시 보기는 엔딩을 본 뒤에만 열린다(기획서 §4.2 "엔딩 후").</summary>
    public static bool CanPractice(ProgressData progress) => progress.EndingSeen;

    /// <summary>
    /// 장면 전환 시 진행 변화를 한 번에 계산한다. E01 → T1 (Story)이면 엔딩 완료.
    /// </summary>
    public static ProgressData OnRoute(ProgressData progress, string fromSceneId, string toSceneId, RouteMode mode)
    {
        if (mode == RouteMode.Story && fromSceneId == "E01" && toSceneId == StoryOrder.TitleAwake)
        {
            return CompleteEnding(progress);
        }

        return EnterScene(progress, toSceneId, mode);
    }
}
