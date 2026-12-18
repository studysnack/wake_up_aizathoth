using Godot;
using WakeUpAizathoth.Core.Progress;

namespace WakeUpAizathoth.Game.Main;

/// <summary>
/// user:// 입출력 어댑터. 실제 원자적 쓰기·방어적 읽기는 순수 C# SaveFileStore(Core)가 하고,
/// 여기서는 user:// 경로를 절대 경로로 바꾸고 경고를 Godot 로그로 옮긴다.
/// </summary>
public sealed class SaveStore
{
    private readonly SaveFileStore _files;

    public SaveStore(string userDirectory)
    {
        UserDirectory = userDirectory.EndsWith('/') ? userDirectory : userDirectory + "/";
        _files = new SaveFileStore(ProjectSettings.GlobalizePath(UserDirectory));
    }

    public string UserDirectory { get; }

    public string UserPathOf(string fileName) => UserDirectory + fileName;

    public ProgressData LoadProgress() => Report(_files.LoadProgress());

    public RecordsData LoadRecords() => Report(_files.LoadRecords());

    public SettingsData LoadSettings() => Report(_files.LoadSettings());

    public void SaveProgress(ProgressData data) => _files.SaveProgress(data);

    public void SaveRecords(RecordsData data) => _files.SaveRecords(data);

    public void SaveSettings(SettingsData data) => _files.SaveSettings(data);

    private static T Report<T>(LoadResult<T> result)
    {
        if (result.Warning != null)
        {
            GD.PushWarning("SAVE " + result.Warning);
        }

        return result.Data;
    }
}
