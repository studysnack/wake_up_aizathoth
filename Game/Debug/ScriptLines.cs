using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace WakeUpAizathoth.Game.Debug;

/// <summary>대본 부록 B 한 줄 (ID, 유형, 화자 코드, 원문).</summary>
public sealed record ScriptRow(string Id, string Type, string Speaker, string Text);

/// <summary>
/// 미리보기 전용: docs/script_v0.5.md 부록 B(줄 ID 표)를 원문 그대로 읽는다.
/// 정식 대사 데이터(data/dialogue.json + Core/Story, 트랙 B M4-a)가 생기면 그 화면들이 이 미리보기를 대신한다.
/// 내보낸 게임에는 docs/가 들어가지 않으므로 그때는 빈 목록이다.
/// </summary>
public static class ScriptLines
{
    public const string ScriptPath = "res://docs/script_v0.5.md";

    private static readonly Regex RowPattern = new(@"^\| `([^`]+)` \| (\w+) \| (\w*) \| (.*) \| \d+ \|$");

    // 부록 B 표시 규칙: option 원문의 〔진행 → D02〕 꼬리표는 화면에 표시하지 않는다.
    private static readonly Regex GotoTag = new(@"\s*〔[^〕]*〕");

    private static List<ScriptRow> _rows;

    public static IReadOnlyList<ScriptRow> All
    {
        get
        {
            _rows ??= Load();
            return _rows;
        }
    }

    public static List<ScriptRow> ForScene(string sceneId) =>
        All.Where(row => row.Id.StartsWith(sceneId + ".", System.StringComparison.Ordinal)).ToList();

    public static string DisplayText(ScriptRow row) => GotoTag.Replace(row.Text, string.Empty);

    public static string SpeakerName(string speaker) => speaker switch
    {
        "azathoth" => "아이자토스",
        "protagonist" => "주인공",
        _ => string.Empty,
    };

    private static List<ScriptRow> Load()
    {
        var rows = new List<ScriptRow>();
        if (!FileAccess.FileExists(ScriptPath))
        {
            GD.PushWarning($"PREVIEW script not found: {ScriptPath}");
            return rows;
        }

        foreach (string line in FileAccess.GetFileAsString(ScriptPath).Split('\n'))
        {
            Match match = RowPattern.Match(line.TrimEnd('\r'));
            if (match.Success)
            {
                rows.Add(new ScriptRow(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value, match.Groups[4].Value));
            }
        }

        GD.Print($"PREVIEW script rows={rows.Count}");
        return rows;
    }
}
