using Godot;
using WakeUpAizathoth.Game.Characters;
using WakeUpAizathoth.Game.Debug;

namespace WakeUpAizathoth.Game.InGame;

/// <summary>
/// 인게임 무대 레이어 순서:
/// 1) 책장 방 배경 (bedroom_bg.jpg)
/// 2) 리깅된 아이자토스 캐릭터 (AzathothRig.tscn / Rigby2D)
/// 3) 앞쪽 나무 테이블 (bedroom_desk.jpg — 캐릭터보다 위 레이어!)
/// 4) 퍼즐 진입 시 어둡게 덮기 (_dim)
/// </summary>
public partial class BedroomStage : Control
{
    public const string BackgroundPath = "res://Art/Final/Backgrounds/bedroom_bg.jpg";
    public const string DeskPath = "res://Art/Final/Backgrounds/bedroom_desk.jpg";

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

        var black = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(black);
        black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // 1) 책장 방 배경 (맨 아래).
        bool hasSeparatedBg = ResourceLoader.Exists(BackgroundPath);
        string bgPath = hasSeparatedBg ? BackgroundPath : StubScreen.InGameBackgroundPath;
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

        // 2) 리깅된 아이자토스 캐릭터 (배경 위, 테이블 아래).
        Rig = GD.Load<PackedScene>("res://Scenes/Characters/AzathothRig.tscn").Instantiate<CharacterRig>();
        AddChild(Rig);
        Rig.Position = new Vector2(1225, 965);
        Rig.Scale = new Vector2(2.36f, 2.36f);
        Rig.Visible = hasSeparatedBg;

        // 3) 앞쪽 나무 테이블 (캐릭터보다 위 레이어! 1280x207 → 1920x311, y=889~1200).
        if (ResourceLoader.Exists(DeskPath))
        {
            var desk = new TextureRect
            {
                Texture = GD.Load<Texture2D>(DeskPath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                Position = new Vector2(0, 889),
                Size = new Vector2(1920, 311),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            AddChild(desk);
        }

        // 4) 퍼즐 진입 시 배경·캐릭터·테이블 위를 어둡게 덮기(트랙 A StubScreen._dim 동일).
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
