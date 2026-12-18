using Godot;
using WakeUpAizathoth.Game.Characters;
using WakeUpAizathoth.Game.Debug;

namespace WakeUpAizathoth.Game.InGame;

/// <summary>
/// 인게임 무대 배경 + 캐릭터 리그 슬롯.
/// 최종 배경(bedroom_bg.png)이 오기 전에는 트랙 A가 검수한 인게임 시안 이미지(ingame_mockup.png)를 그대로 쓴다.
/// 시안 이미지에는 아자토스가 이미 그려져 있으므로, 시안 표시 중에는 Rigby2D 리그가 겹치지 않게 숨기고(상태·테스트 계약 유지),
/// 별도 배경(bedroom_bg.png)이 도착하면 Rigby2D 리그를 자동으로 표시한다.
/// </summary>
public partial class BedroomStage : Control
{
    public const string FinalBackgroundPath = "res://Art/Final/Backgrounds/bedroom_bg.png";

    public CharacterRig Rig { get; private set; }
    public int Stopped { get; set; }
    public bool PuzzleActive
    {
        get => _puzzleActive;
        set
        {
            _puzzleActive = value;
            if (_dim != null) _dim.Visible = value;
        }
    }
    public bool Aligned { get; set; }

    private bool _puzzleActive;
    private ColorRect _dim;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        bool hasFinalBg = ResourceLoader.Exists(FinalBackgroundPath);
        string bgPath = hasFinalBg ? FinalBackgroundPath : StubScreen.InGameBackgroundPath;

        var black = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(black);
        black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var bg = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (ResourceLoader.Exists(bgPath))
        {
            bg.Texture = GD.Load<Texture2D>(bgPath);
        }
        AddChild(bg);
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // 캐릭터 리그(Rigby2D): 별도 배경이 있을 때 표시, 시안(아자토스 포함)일 때는 겹치지 않게 숨김.
        Rig = GD.Load<PackedScene>("res://Scenes/Characters/AzathothRig.tscn").Instantiate<CharacterRig>();
        AddChild(Rig);
        Rig.Position = new Vector2(1380, 560);
        Rig.Scale = new Vector2(1.18f, 1.18f);
        Rig.Visible = hasFinalBg;

        // 퍼즐 진입 시 배경을 어둡게 덮기(트랙 A StubScreen._dim 동일).
        _dim = new ColorRect
        {
            Color = new Color(0, 0, 0, 0.38f),
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = _puzzleActive,
        };
        AddChild(_dim);
        _dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
}
