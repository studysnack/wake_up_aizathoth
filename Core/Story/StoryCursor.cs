#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace WakeUpAizathoth.Core.Story;

/// <summary>대본 한 회차의 진행 상태. 화면은 한 항목의 표시나 연출을 마친 뒤 Advance를 호출한다.</summary>
public sealed class StoryCursor
{
    private readonly DialogueModel _model;
    private readonly HashSet<string> _readOptions = new();
    private readonly List<DialogueEntry> _history = new();
    private int _entryIndex;
    private DialogueOption? _branch;
    private int _branchIndex;
    private bool _outro;

    public DialogueScene Scene { get; private set; }
    public IReadOnlyList<DialogueEntry> History => _history;
    public bool IsFinished { get; private set; }
    public bool IsPuzzle => Scene.Mode == "puzzle_notes";
    /// <summary>퍼즐 성공 후 대화(Pxx.OUTRO)를 재생 중인가. 별도 장면 ID 없이 퍼즐 장면 안에서 재생한다(spec §7.4).</summary>
    public bool InOutro => _outro;
    /// <summary>OUTRO에서 다음 장면으로 넘기는 지문의 cue 접두어. 그 지문부터는 다음 장면의 첫 이벤트와 같아 재생하지 않는다.</summary>
    public const string HandoffCue = "handoff:";
    public bool RecordsEnabled => IsPuzzle || Current?.Id == "D03.026";

    // 퍼즐 진입 시 대화 진행을 멈춘다. BREAK와 BEDROOM은 성공 연출용 메모다.
    public DialogueEntry? Current => IsFinished ? null
        : _outro ? Scene.Outro![_entryIndex]
        : IsPuzzle ? null
        : _branch is null ? Scene.Entries[_entryIndex] : Scene.Branches[_branch.Branch][_branchIndex];

    public bool IsWaitingForChoice => Current?.Type == "choice";
    public bool IsAutomatic => Current is { Type: not "choice" } entry
        && (Scene.Mode == "cutscene" || entry.Auto);

    public StoryCursor(DialogueModel model, string sceneId = "C01")
    {
        _model = model;
        Scene = model.GetScene(sceneId);
    }

    public bool IsOptionRead(string optionId) => _readOptions.Contains(optionId);

    /// <summary>퍼즐 장면의 성공 후 대화를 처음부터 재생한다. 대화가 없으면 false.</summary>
    public bool StartOutro()
    {
        if (!IsPuzzle || Scene.Outro is not { Count: > 0 } outro || IsHandoff(outro[0]))
            return false;
        _outro = true;
        _entryIndex = 0;
        return true;
    }

    private static bool IsHandoff(DialogueEntry entry) =>
        entry.Cue?.StartsWith(HandoffCue, StringComparison.Ordinal) == true;

    public bool Choose(int key)
    {
        if (Current is not { Type: "choice", Options: { } options })
            return false;
        var option = options.SingleOrDefault(item => item.Key == key);
        if (option is null)
            return false;

        _branch = option;
        _branchIndex = 0;
        return true;
    }

    public bool Advance()
    {
        if (Current is not { } entry || entry.Type == "choice")
            return false;
        if (entry.Type is "line" or "monologue")
            _history.Add(entry);

        if (_outro)
        {
            if (_entryIndex + 1 < Scene.Outro!.Count && !IsHandoff(Scene.Outro[_entryIndex + 1]))
            {
                _entryIndex++;
                return true;
            }
            _outro = false;
            if (Scene.Next is null) IsFinished = true;
            else EnterScene(Scene.Next);
            return true;
        }

        if (_branch is not null)
        {
            if (++_branchIndex < Scene.Branches[_branch.Branch].Count)
                return true;

            // 분기를 읽는 동안 본문의 인덱스는 선택지에 그대로 둔다.
            _readOptions.Add(_branch.Id);
            string target = _branch.Then;
            _branch = null;
            if (target != Scene.Entries[_entryIndex].Id)
                EnterScene(target);
        }
        else if (_entryIndex + 1 < Scene.Entries.Count)
        {
            _entryIndex++;
        }
        else if (Scene.Next is not null)
        {
            EnterScene(Scene.Next);
        }
        else
        {
            IsFinished = true;
        }
        return true;
    }

    private void EnterScene(string id)
    {
        Scene = _model.GetScene(id);
        _entryIndex = 0;
    }
}
