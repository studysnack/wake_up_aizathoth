using Godot;
using WakeUpAizathoth.Game.Characters;
using WakeUpAizathoth.Game.Debug;
using WakeUpAizathoth.Game.UI;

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
    public const string ShadePath = "res://Art/Final/Characters/Azathoth/aiza_shade.png";

    private static readonly Vector2 ShadeOrigin = new(140f, -160f);
    private static readonly Vector2 ShadeSize = new(1700f, 1700f);
    private const float ShadeStrength = 0.90f;

    private const string CharacterShadeShaderCode = """
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform sampler2D shade_texture : source_color, repeat_disable, filter_linear;
uniform vec2 shade_uv_origin = vec2(0.072917, -0.133333);
uniform vec2 shade_uv_size = vec2(0.885417, 1.416667);
uniform float shade_strength : hint_range(0.0, 1.0) = 0.90;

void fragment() {
    vec4 c = textureLod(screen_texture, SCREEN_UV, 0.0);
    if (c.a > 0.0001) {
        c.rgb /= c.a;
    }
    vec2 shade_uv = clamp((SCREEN_UV - shade_uv_origin) / shade_uv_size, vec2(0.0), vec2(1.0));
    vec4 shade = texture(shade_texture, shade_uv);
    float mask = clamp(shade.a * shade_strength, 0.0, 1.0);
    c.rgb = mix(c.rgb, shade.rgb, mask);
    COLOR = c;
}
""";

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

    /// <summary>
    /// 세상 붕괴(P04 해결 후 · E01): 책장 배경과 테이블을 없애고 음영을 빼 흰 허공에 눈뜬 아이자토스만 남긴다.
    /// 끄면 원래 침실로 돌아가고 잠든 모습으로 복귀한다.
    /// </summary>
    public bool Collapsed
    {
        get => _collapsed;
        set
        {
            if (_collapsed == value) return;
            _collapsed = value;
            ApplyCollapse(true);
        }
    }

    private bool _puzzleActive;
    private bool _collapsed;
    private ColorRect _dim;
    private ColorRect _void;
    private TextureRect _bg;
    private TextureRect _desk;
    private CanvasGroup _rigGroup;
    private ShaderMaterial _shadeMaterial;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var black = _void = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(black);
        black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // 1) 책장 방 배경 (맨 아래).
        bool hasSeparatedBg = ResourceLoader.Exists(BackgroundPath);
        string bgPath = hasSeparatedBg ? BackgroundPath : StubScreen.InGameBackgroundPath;
        var bg = _bg = new TextureRect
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
        // CanvasGroup으로 캐릭터 실루엣만 합성한 뒤 aiza_shade.png 음영을 캐릭터 영역에만 클리핑 적용한다.
        var rigGroup = _rigGroup = new CanvasGroup { Name = "AzathothShadeGroup", Visible = hasSeparatedBg };
        if (ResourceLoader.Exists(ShadePath))
        {
            var shader = new Shader { Code = CharacterShadeShaderCode };
            var mat = new ShaderMaterial { Shader = shader };
            mat.SetShaderParameter("shade_texture", GD.Load<Texture2D>(ShadePath));
            mat.SetShaderParameter("shade_strength", ShadeStrength);
            rigGroup.Material = _shadeMaterial = mat;
        }
        // 캐릭터는 기준 영역 안에 두어 창 모양이 달라도 가운데 배치를 유지한다.
        var rigArea = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(rigArea);
        UiKit.PinToStage(rigArea);
        rigArea.AddChild(rigGroup);

        Rig = GD.Load<PackedScene>("res://Scenes/Characters/AzathothRig.tscn").Instantiate<CharacterRig>();
        rigGroup.AddChild(Rig);
        Rig.Position = new Vector2(1225, 965);
        Rig.Scale = new Vector2(2.36f, 2.36f);
        Rig.Visible = hasSeparatedBg;

        // 3) 앞쪽 나무 테이블 (캐릭터보다 위 레이어! 1280x207 → 화면 폭, y=889~화면 아래).
        if (ResourceLoader.Exists(DeskPath))
        {
            var desk = _desk = new TextureRect
            {
                Texture = GD.Load<Texture2D>(DeskPath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            AddChild(desk);
            // 윗변은 캐릭터에 맞춰 y=889에 두고, 좌우와 아래는 화면 끝까지 채운다.
            desk.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            desk.AnchorTop = 0.5f;
            desk.OffsetTop = 889 - UiKit.StageSize.Y / 2;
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
        ApplyCollapse(false);
        UpdateShadeArea();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized) UpdateShadeArea();
    }

    /// <summary>음영은 화면 UV로 그리므로 화면 크기가 바뀌면 캐릭터에 맞춰 다시 계산한다.</summary>
    private void UpdateShadeArea()
    {
        if (_shadeMaterial == null || Size.X <= 0 || Size.Y <= 0) return;
        Vector2 stageOrigin = (Size - UiKit.StageSize) / 2;
        _shadeMaterial.SetShaderParameter("shade_uv_origin", (stageOrigin + ShadeOrigin) / Size);
        _shadeMaterial.SetShaderParameter("shade_uv_size", ShadeSize / Size);
    }

    private void ApplyCollapse(bool animate)
    {
        if (_rigGroup == null) return;
        if (_bg != null) _bg.Visible = !_collapsed;
        if (_desk != null) _desk.Visible = !_collapsed;
        // 세상이 무너진 뒤에는 흰 허공만 남는다(사용자 지시 2026-12-19).
        if (_void != null) _void.Color = _collapsed ? Colors.White : Colors.Black;
        // 머티리얼은 노드에 붙인 채 강도만 0으로 내린다(떼어 두면 종료 시 리소스가 남는다).
        _shadeMaterial?.SetShaderParameter("shade_strength", _collapsed ? 0.0f : ShadeStrength);
        if (Rig == null) return;
        if (_collapsed) Rig.Play(animate ? "eyes_open" : "awake_gaze");
        else if (Rig.State is "eyes_open" or "awake_gaze") Rig.Play("sleep_idle");
    }
}
