using System;
using System.IO;
using System.Text;

namespace WakeUpAizathoth.Core.Progress;

/// <summary>한 번 읽은 결과. Warning이 null이 아니면 기본값이나 백업으로 대체한 것이다.</summary>
public sealed class LoadResult<T>
{
    public LoadResult(T data, string warning, bool fromBackup)
    {
        Data = data;
        Warning = warning;
        FromBackup = fromBackup;
    }

    public T Data { get; }

    public string Warning { get; }

    public bool FromBackup { get; }
}

/// <summary>
/// 저장 파일 3개(progress, records, settings)의 원자적 쓰기와 방어적 읽기 (save-systems 스킬, ARCHITECTURE §5.3).
/// 쓰기: 임시 파일 → 기존 파일을 .bak으로 보존하며 교체. 읽기: 본 파일 → 실패 시 .bak → 실패 시 기본값 + 경고.
/// 파일이 아예 없으면(첫 실행) 경고 없이 기본값이다. Godot 쪽은 user:// 를 절대 경로로 바꿔 넘긴다.
/// </summary>
public sealed class SaveFileStore
{
    public const string ProgressFile = "progress.json";
    public const string RecordsFile = "records.json";
    public const string SettingsFile = "settings.json";

    public SaveFileStore(string directory)
    {
        Directory = directory ?? throw new ArgumentNullException(nameof(directory));
    }

    public string Directory { get; }

    public string PathOf(string fileName) => Path.Combine(Directory, fileName);

    public LoadResult<ProgressData> LoadProgress() => Load(ProgressFile, d => d.IsValid(), ProgressData.Defaults);

    public LoadResult<RecordsData> LoadRecords() => Load(RecordsFile, d => d.IsValid(), RecordsData.Defaults);

    public LoadResult<SettingsData> LoadSettings() => Load(SettingsFile, d => d.IsValid(), SettingsData.Defaults);

    public void SaveProgress(ProgressData data) => WriteAtomic(ProgressFile, SaveCodec.Serialize(data));

    public void SaveRecords(RecordsData data) => WriteAtomic(RecordsFile, SaveCodec.Serialize(data));

    public void SaveSettings(SettingsData data) => WriteAtomic(SettingsFile, SaveCodec.Serialize(data));

    public void WriteAtomic(string fileName, string content)
    {
        System.IO.Directory.CreateDirectory(Directory);
        string path = PathOf(fileName);
        string temp = path + ".tmp";
        string backup = path + ".bak";

        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(content);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }

        if (File.Exists(path))
        {
            File.Replace(temp, path, backup);
        }
        else
        {
            File.Move(temp, path);
        }
    }

    private LoadResult<T> Load<T>(string fileName, Func<T, bool> isValid, Func<T> defaults)
        where T : class
    {
        string path = PathOf(fileName);
        if (!File.Exists(path))
        {
            return new LoadResult<T>(defaults(), null, false);
        }

        if (SaveCodec.TryParse(ReadText(path), isValid, out T data, out string reason))
        {
            return new LoadResult<T>(data, null, false);
        }

        string backup = path + ".bak";
        if (File.Exists(backup) && SaveCodec.TryParse(ReadText(backup), isValid, out T backupData, out _))
        {
            return new LoadResult<T>(backupData, $"{fileName} unreadable ({reason}); restored from backup", true);
        }

        return new LoadResult<T>(defaults(), $"{fileName} unreadable ({reason}); using defaults", false);
    }

    private static string ReadText(string path)
    {
        try
        {
            return File.ReadAllText(path, Encoding.UTF8);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
