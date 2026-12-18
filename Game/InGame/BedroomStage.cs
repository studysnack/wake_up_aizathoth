using Godot;
using WakeUpAizathoth.Game.Characters;

namespace WakeUpAizathoth.Game.InGame;

/// <summary>
/// 인게임 무대 배경 + Rigby2D 아자토스 + 책상 앞판.
/// 트랙 A 시안 톤(먹색 어두운 방 + 책상 영역 y=880~1200 + 퍼즐 시 어둡게 덮기)을 우선 적용한다.
/// 실제 침실 배경 이미지가 도착하면 BackgroundPath 슬롯으로 바로 교체된다.
/// </summary>
public partial class BedroomStage : Control
{
    public const string BackgroundPath = "res://Art/Final/Backgrounds/bedroom_bg.png";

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

        // 1) 배경: 최종 침실 배경이 있으면 로드, 없으면 트랙 A 먹색 톤 그라데이션.
        var bg = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (ResourceLoader.Exists(BackgroundPath))
        {
            bg.Texture = GD.Load<Texture2D>(BackgroundPath);
        }
        else
        {
            var gradient = new Gradient();
            gradient.SetColor(0, new Color(0.06f, 0.06f, 0.08f));
            gradient.SetColor(1, new Color(0.11f, 0.11f, 0.14f));
            bg.Texture = new GradientTexture2D
            {
                Gradient = gradient,
                FillFrom = new Vector2(0, 0),
                FillTo = new Vector2(0, 1),
                Width = 64,
                Height = 64,
            };
        }
        AddChild(bg);
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // 2) 아자토스 캐릭터(Rigby2D): 시안 구도에 맞춰 오른쪽 책상 뒤에 배치.
        Rig = GD.Load<PackedScene>("res://Scenes/Characters/AzathothRig.tscn").Instantiate<CharacterRig>();
        AddChild(Rig);
        Rig.Position = new Vector2(1380, 560);
        Rig.Scale = new Vector2(1.18f, 1.18f);

        // 3) 책상 영역(y=880~1200): 아자토스 앞쪽, 대사창 바로 아래.
        var desk = new ColorRect
        {
            Color = new Color(0.08f, 0.065f, 0.06f, 1.0f),
            Position = new Vector2(0, 880),
            Size = new Vector2(1920, 320),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(desk);
        var edge = new ColorRect
        {
            Color = new Color(1, 1, 1, 0.09f),
            Position = new Vector2(0, 880),
            Size = new Vector2(1920, 1),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(edge);

        // 4) 퍼즐 진입 시 배경을 어둡게 덮기(트랙 A StubScreen._dim 동일).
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
