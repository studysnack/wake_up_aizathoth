using Godot;
using WakeUpAizathoth.Core.Progress;
using WakeUpAizathoth.Game.Main;
using WakeUpAizathoth.Game.UI;

namespace WakeUpAizathoth.Game.Story;

/// <summary>초반 컷신(C01·C02). 검은 화면 + 일러스트 연출(C01 기념사진, C02 도시 실루엣) + 시네마 자막 + 단일 상단 띠.</summary>
public partial class OpeningCutscene : ScreenBase
{
    public const string PhotoArtPath = "res://Art/Final/Cutscene/c01_agi_photo.png";
    public const string CityArtPath = "res://Art/Final/Cutscene/c02_city_skyline.png";
    public const string GirlArtPath = "res://Art/Final/Cutscene/c02_girl_silhouette.png";
    public const string WorkerArtPath = "res://Art/Final/Cutscene/c02_protagonist_terminal.png";
    // 일러스트 자리(1920×1200 기준). fullWidth이면 창이 넓어져도 폭을 가득 채우고, FullArea는 높이도 채운다.
    private static readonly Rect2 PhotoArea = new(320, 56, 1280, 780), CityArea = new(0, 12, 1920, 1020), FullArea = new(0, 0, 1920, 1200);

    public StoryPlayer Player { get; } = new();
    private TextureRect _artRect;
    private Control _scrim;
    private ColorRect _flashOverlay;
    private Tween _artTween;
    private Tween _flashTween;
    private string _activeArtPath;
    private Button _pause;
    private Control _question;
    private bool _paused;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Pausable;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = UiKit.Dark;

        var black = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(black);
        black.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        BuildVisualStage();

        AddChild(Player);
        Player.SceneDone += OnDone;
        Player.Presented += OnPresented;

        (_, HBoxContainer bar) = DialoguePanel.CreateTopRightStrip(this);
        _pause = DialoguePanel.AddStripButton(bar, "일시정지", TogglePause);
        DialoguePanel.AddStripButton(bar, "건너뛰기", AskSkip);

        BuildSkipConfirm();
        if (Shell == null) Enter("C01", RouteMode.Story);
    }

    private void BuildVisualStage()
    {
        var artClip = new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(artClip);
        artClip.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _artRect = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = new Color(1, 1, 1, 0),
            Visible = false,
        };
        artClip.AddChild(_artRect);

        // 하단 자막 가독성 확보용 부드러운 암전 그라데이션(일러스트 표시 중에만 활성화).
        _scrim = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        artClip.AddChild(_scrim);
        _scrim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var fadeGrad = new Gradient();
        fadeGrad.SetColor(0, new Color(0, 0, 0, 0));
        fadeGrad.SetColor(1, new Color(0, 0, 0, 1));
        var fadeTex = new GradientTexture2D
        {
            Gradient = fadeGrad,
            FillFrom = new Vector2(0, 0),
            FillTo = new Vector2(0, 1),
            Width = 16,
            Height = 256,
        };
        var fadeBand = new TextureRect
        {
            Texture = fadeTex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            AnchorRight = 1,
            AnchorTop = 0.5f,
            AnchorBottom = 0.5f,
            OffsetTop = 100,
            OffsetBottom = 300,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _scrim.AddChild(fadeBand);

        var bottomBlack = new ColorRect
        {
            Color = Colors.Black,
            AnchorRight = 1,
            AnchorTop = 0.5f,
            AnchorBottom = 1,
            OffsetTop = 300,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _scrim.AddChild(bottomBlack);

        _flashOverlay = new ColorRect
        {
            Color = Colors.White,
            Modulate = new Color(1, 1, 1, 0),
            MouseFilter = MouseFilterEnum.Ignore,
            Visible = false,
        };
        AddChild(_flashOverlay);
        _flashOverlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void BuildSkipConfirm()
    {
        // 트랙 A ConfirmDialog와 같은 UiKit.Dark 확인창 디자인.
        var dim = new ColorRect { Color = UiKit.DimColor, MouseFilter = MouseFilterEnum.Stop, Visible = false };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        dim.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(UiKit.Px(640), 0) };
        panel.AddThemeStyleboxOverride("panel", UiKit.PanelStyle());
        center.AddChild(panel);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", (int)UiKit.Px(6));
        panel.AddChild(content);

        content.AddChild(UiKit.MakeHeading("확인", "CONFIRM"));
        content.AddChild(UiKit.MakeLabel("첫 만남으로 건너뛸까요?", 20));
        content.AddChild(UiKit.Spacer(14));

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(8));
        content.AddChild(row);
        row.AddChild(UiKit.MakeButton("건너뛰기", Skip, 150));
        row.AddChild(UiKit.MakeButton("취소", Cancel, 150));
        _question = dim;
    }

    public override void _ExitTree()
    {
        Player.SceneDone -= OnDone;
        Player.Presented -= OnPresented;
        KillTweens();
    }

    public override void Enter(string sceneId, RouteMode mode)
    {
        ResetVisuals();
        Player.StartScene(sceneId);
    }

    private void OnPresented(string id, string cue)
    {
        // 컷신 일러스트 배치(사용자 지시 2026-12-19):
        // [피아노 선율] 기념사진 → [카메라 플래시] 퇴장 → [기술적 특이점] 도시 → 「0. 세계의 진실」 검은 화면
        // → [우주 외부에서 유입되는 파동] 소녀 유지 → [다음 근무 지시] 주인공 → [암전] 퇴장.
        switch (id)
        {
            case "C01.001":
                ShowArt(PhotoArtPath, PhotoArea, false,
                    TextureRect.StretchModeEnum.KeepAspectCentered, fadeIn: 0.65,
                    fromScale: 1.0f, toScale: 1.04f, zoomSeconds: 12.0);
                break;
            case "C01.005":
                PlayCameraFlash();
                HideArt(0.35);
                break;
            case "C01.006":
                ShowArt(CityArtPath, CityArea, true,
                    TextureRect.StretchModeEnum.Scale, fadeIn: 0.50,
                    fromScale: 1.02f, toScale: 1.0f, zoomSeconds: 8.5);
                break;
            case "C02.001":
                HideArt(0.0);
                break;
            case "C02.004":
                ShowArt(GirlArtPath, FullArea, true, TextureRect.StretchModeEnum.KeepAspectCovered, fadeIn: 0.8,
                    fromScale: 1.0f, toScale: 1.03f, zoomSeconds: 14.0);
                break;
            case "C02.008":
                ShowArt(WorkerArtPath, FullArea, true, TextureRect.StretchModeEnum.KeepAspectCovered, fadeIn: 0.6,
                    fromScale: 1.03f, toScale: 1.0f, zoomSeconds: 8.0);
                break;
            case "C02.010":
                HideArt(0.9);
                break;
        }
    }

    private void ShowArt(string path, Rect2 area, bool fullWidth, TextureRect.StretchModeEnum stretch,
        double fadeIn, float fromScale, float toScale, double zoomSeconds)
    {
        if (!ResourceLoader.Exists(path))
        {
            HideArt(0.0);
            return;
        }

        KillArtTween();
        _activeArtPath = path;
        _artRect.Texture = GD.Load<Texture2D>(path);
        _artRect.StretchMode = stretch;
        UiKit.PinToStage(_artRect, area);
        if (fullWidth)
        {
            _artRect.AnchorLeft = 0;
            _artRect.AnchorRight = 1;
            _artRect.OffsetLeft = _artRect.OffsetRight = 0;
        }

        if (area == FullArea) _artRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _artRect.PivotOffsetRatio = new Vector2(0.5f, 0.5f);
        _artRect.Scale = new Vector2(fromScale, fromScale);
        _artRect.Modulate = new Color(1, 1, 1, 0);
        _artRect.Visible = true;
        _scrim.Visible = true;
        Player.SetOpeningVisualMode(true);

        _artTween = CreateTween().SetParallel(true);
        _artTween.TweenProperty(_artRect, "modulate:a", 1.0f, fadeIn)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        _artTween.TweenProperty(_artRect, "scale", new Vector2(toScale, toScale), zoomSeconds)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    }

    private void DimArt(float targetAlpha, double seconds)
    {
        if (string.IsNullOrEmpty(_activeArtPath) || !_artRect.Visible) return;
        KillArtTween();
        _artTween = CreateTween();
        _artTween.TweenProperty(_artRect, "modulate:a", targetAlpha, seconds)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    private void HideArt(double fadeOut)
    {
        KillArtTween();
        _activeArtPath = null;
        Player.SetOpeningVisualMode(false);
        if (!_artRect.Visible || fadeOut <= 0.0)
        {
            _artRect.Visible = false;
            _artRect.Modulate = new Color(1, 1, 1, 0);
            _scrim.Visible = false;
            return;
        }

        _artTween = CreateTween();
        _artTween.TweenProperty(_artRect, "modulate:a", 0.0f, fadeOut)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        _artTween.TweenCallback(Callable.From(() =>
        {
            if (string.IsNullOrEmpty(_activeArtPath))
            {
                _artRect.Visible = false;
                _scrim.Visible = false;
            }
        }));
    }

    private void PlayCameraFlash()
    {
        KillFlashTween();
        _flashOverlay.Visible = true;
        _flashOverlay.Modulate = new Color(1, 1, 1, 0);
        _flashTween = CreateTween();
        _flashTween.TweenProperty(_flashOverlay, "modulate:a", 0.85f, 0.08)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _flashTween.TweenProperty(_flashOverlay, "modulate:a", 0.0f, 0.55)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _flashTween.TweenCallback(Callable.From(() => _flashOverlay.Visible = false));
    }

    private void ResetVisuals()
    {
        KillTweens();
        _activeArtPath = null;
        if (_artRect != null)
        {
            _artRect.Visible = false;
            _artRect.Modulate = new Color(1, 1, 1, 0);
        }
        if (_scrim != null) _scrim.Visible = false;
        if (_flashOverlay != null)
        {
            _flashOverlay.Visible = false;
            _flashOverlay.Modulate = new Color(1, 1, 1, 0);
        }
        Player.SetOpeningVisualMode(false);
    }

    private void SetVisualTweensPaused(bool paused)
    {
        if (_artTween != null && _artTween.IsValid())
        {
            if (paused) _artTween.Pause(); else _artTween.Play();
        }
        if (_flashTween != null && _flashTween.IsValid())
        {
            if (paused) _flashTween.Pause(); else _flashTween.Play();
        }
    }

    private void KillArtTween()
    {
        if (_artTween != null && _artTween.IsValid()) _artTween.Kill();
        _artTween = null;
    }

    private void KillFlashTween()
    {
        if (_flashTween != null && _flashTween.IsValid()) _flashTween.Kill();
        _flashTween = null;
    }

    private void KillTweens()
    {
        KillArtTween();
        KillFlashTween();
    }

    private void OnDone(string id)
    {
        if (Shell == null && id == "C02") Enter(id, RouteMode.Story);
        else Finish(id);
    }

    private void TogglePause()
    {
        if (_question.Visible) return;
        _paused = !_paused;
        Player.Frozen = _paused;
        SetVisualTweensPaused(_paused);
        _pause.Text = _paused ? "계속" : "일시정지";
    }

    public void AskSkip()
    {
        Player.Frozen = true;
        SetVisualTweensPaused(true);
        _question.Show();
    }

    private void Cancel()
    {
        _question.Hide();
        Player.Frozen = _paused;
        SetVisualTweensPaused(_paused);
    }

    public void Skip()
    {
        if (!_question.Visible) return;
        _question.Hide();
        ResetVisuals();
        if (Shell == null)
        {
            GetTree().ChangeSceneToFile(SceneRouter.InGameScenePath);
            return;
        }
        Finish("D01");
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("pause") || (!_question.Visible && !_paused && Shell != null)) return;
        GetViewport().SetInputAsHandled();
        if (_question.Visible) Cancel();
        else TogglePause();
    }
}
