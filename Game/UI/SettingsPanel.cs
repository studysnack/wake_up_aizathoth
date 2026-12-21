using System;
using System.Collections.Generic;
using Godot;
using WakeUpAizathoth.Core.Progress;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 설정 (기획서 §4.2 + D-A17): 전체·음악·효과음 슬라이더 / 대사 속도 / 화질(FHD·QHD·4K) / 전체 화면 / 닫기.
/// 값을 바꾸면 즉시 적용하고, 닫을 때(또는 화질·전체 화면 전환 시) settings.json에 저장한다.
/// 음악 슬라이더는 Music 버스만 바꾼다. 소멸한 스템은 살아나지 않는다.
/// </summary>
public partial class SettingsPanel : OverlayPanel
{
    private readonly Dictionary<string, Button> _resolutionButtons = new();
    private HSlider _master;
    private HSlider _music;
    private HSlider _sfx;
    private HSlider _textSpeed;
    private Label _masterValue;
    private Label _musicValue;
    private Label _sfxValue;
    private Label _textSpeedValue;
    private Label _resolutionValue;
    private Label _fullscreenValue;
    private CheckButton _fullscreen;
    private bool _dirty;

    public Button GetResolutionButton(string key) => _resolutionButtons.TryGetValue(key, out Button button) ? button : null;

    protected override float PanelWidth => 620.0f;

    protected override void BuildContent(VBoxContainer content)
    {
        content.AddChild(UiKit.MakeHeading("설정", "SETTINGS"));
        content.AddChild(Section("소리"));
        (_master, _masterValue) = AddSlider(content, "전체 음량", 0, 1, 0.05, v => Change(s => s.Master = v));
        (_music, _musicValue) = AddSlider(content, "음악", 0, 1, 0.05, v => Change(s => s.Music = v));
        (_sfx, _sfxValue) = AddSlider(content, "효과음", 0, 1, 0.05, v => Change(s => s.Sfx = v));
        content.AddChild(UiKit.Spacer(6));
        content.AddChild(Section("대사"));
        (_textSpeed, _textSpeedValue) = AddSlider(content, "대사 속도", SettingsData.MinTextSpeed, SettingsData.MaxTextSpeed, 5, v => Change(s => s.TextSpeedCps = (int)Math.Round(v)));
        content.AddChild(UiKit.Spacer(6));
        content.AddChild(Section("화면"));
        AddResolutionRow(content);
        AddFullscreenRow(content);
        content.AddChild(UiKit.Spacer(10));
        content.AddChild(UiKit.Divider());
        content.AddChild(UiKit.Spacer(4));
        content.AddChild(UiKit.MakeButton("닫기", Close));
        content.AddChild(UiKit.Spacer(4));
        content.AddChild(UiKit.MakeLabel("Esc  닫기", 14, UiKit.MutedText));
    }

    protected override void OnOpening()
    {
        SettingsData s = Shell.State.Settings;
        _master.SetValueNoSignal(s.Master);
        _music.SetValueNoSignal(s.Music);
        _sfx.SetValueNoSignal(s.Sfx);
        _textSpeed.SetValueNoSignal(s.TextSpeedCps);
        _fullscreen.SetPressedNoSignal(s.Fullscreen);
        UpdateValueLabels();
        _dirty = false;
    }

    /// <summary>화질 옆에는 지금 창(전체 화면이면 모니터)의 실제 픽셀 크기를 보여 준다. 창을 끌어도 따라간다.</summary>
    public override void _Process(double delta)
    {
        if (!Visible) return;
        Vector2I size = GetTree().Root.Size;
        string text = $"{size.X}×{size.Y}";
        if (_resolutionValue.Text != text) _resolutionValue.Text = text;
    }

    protected override void OnClosed()
    {
        if (_dirty)
        {
            Shell.State.SaveSettings();
            _dirty = false;
        }
    }

    private void Change(Action<SettingsData> change)
    {
        Shell.State.UpdateSettings(change, save: false);
        _dirty = true;
        UpdateValueLabels();
    }

    private void UpdateValueLabels()
    {
        SettingsData s = Shell.State.Settings;
        _masterValue.Text = Percent(s.Master);
        _musicValue.Text = Percent(s.Music);
        _sfxValue.Text = Percent(s.Sfx);
        _textSpeedValue.Text = $"초당 {s.TextSpeedCps}자";
        ResolutionPreset current = SettingsData.FindResolution(s.Resolution);
        _fullscreenValue.Text = s.Fullscreen ? "켬" : "끔";
        foreach (KeyValuePair<string, Button> pair in _resolutionButtons)
        {
            bool selected = pair.Key == current.Key;
            pair.Value.AddThemeStyleboxOverride("normal", ResolutionBox(selected, hovered: false));
            pair.Value.AddThemeStyleboxOverride("hover", ResolutionBox(selected, hovered: true));
            pair.Value.AddThemeStyleboxOverride("pressed", ResolutionBox(selected, hovered: true));
            pair.Value.AddThemeStyleboxOverride("hover_pressed", ResolutionBox(selected, hovered: true));
            pair.Value.AddThemeStyleboxOverride("focus", FocusEdgeBox());
            pair.Value.AddThemeColorOverride("font_color", selected ? UiKit.Accent : UiKit.MutedText);
        }
    }

    private void SelectResolution(string key)
    {
        Shell.State.UpdateSettings(s => s.Resolution = key, save: true);
        UpdateValueLabels();
    }

    private void AddFullscreenRow(VBoxContainer content)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(16));
        Label name = UiKit.MakeLabel("전체 화면", 19);
        name.CustomMinimumSize = UiKit.Px(120, 0);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(name);

        _fullscreen = new CheckButton
        {
            FocusMode = FocusModeEnum.All,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseDefaultCursorShape = CursorShape.PointingHand,
        };
        var empty = new StyleBoxEmpty { ContentMarginLeft = UiKit.Px(8), ContentMarginTop = UiKit.Px(4), ContentMarginBottom = UiKit.Px(4) };
        _fullscreen.AddThemeStyleboxOverride("normal", empty);
        _fullscreen.AddThemeStyleboxOverride("hover", empty);
        _fullscreen.AddThemeStyleboxOverride("pressed", empty);
        _fullscreen.AddThemeStyleboxOverride("hover_pressed", empty);
        _fullscreen.AddThemeStyleboxOverride("focus", FocusEdgeBox());
        _fullscreen.Connect(BaseButton.SignalName.Toggled, Callable.From<bool>(on =>
        {
            Shell.State.UpdateSettings(s => s.Fullscreen = on, save: true);
            UpdateValueLabels();
        }));
        row.AddChild(_fullscreen);

        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _fullscreenValue = UiKit.MakeLabel("", 16, UiKit.MutedText);
        _fullscreenValue.CustomMinimumSize = UiKit.Px(110, 0);
        _fullscreenValue.HorizontalAlignment = HorizontalAlignment.Right;
        _fullscreenValue.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_fullscreenValue);
        content.AddChild(row);
    }

    private static StyleBoxFlat FocusEdgeBox()
    {
        var box = new StyleBoxFlat
        {
            BgColor = Colors.Transparent,
            BorderColor = UiKit.Accent,
            DrawCenter = false,
        };
        box.BorderWidthLeft = 3;
        return box;
    }

    private void AddResolutionRow(VBoxContainer content)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(16));
        Label name = UiKit.MakeLabel("화질", 19);
        name.CustomMinimumSize = UiKit.Px(120, 0);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(name);

        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", (int)UiKit.Px(6));
        choices.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (ResolutionPreset preset in SettingsData.Resolutions)
        {
            string key = preset.Key;
            Button button = UiKit.MakeButton(key, () => SelectResolution(key), 0);
            button.CustomMinimumSize = UiKit.Px(74, 36);
            button.Alignment = HorizontalAlignment.Center;
            button.AddThemeFontSizeOverride("font_size", UiKit.Font(18));
            _resolutionButtons[key] = button;
            choices.AddChild(button);
        }

        row.AddChild(choices);
        _resolutionValue = UiKit.MakeLabel("", 16, UiKit.MutedText);
        _resolutionValue.CustomMinimumSize = UiKit.Px(110, 0);
        _resolutionValue.HorizontalAlignment = HorizontalAlignment.Right;
        _resolutionValue.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_resolutionValue);
        content.AddChild(row);
    }

    private static StyleBoxFlat ResolutionBox(bool selected, bool hovered)
    {
        bool hasBg = selected || hovered;
        var box = new StyleBoxFlat
        {
            BgColor = hovered ? new Color(1, 1, 1, 0.08f) : new Color(1, 1, 1, 0.05f),
            BorderColor = selected ? UiKit.Accent : Colors.Transparent,
            DrawCenter = hasBg,
        };
        box.BorderWidthBottom = selected ? 2 : 0;
        box.ContentMarginLeft = UiKit.Px(10);
        box.ContentMarginRight = UiKit.Px(10);
        box.ContentMarginTop = UiKit.Px(6);
        box.ContentMarginBottom = UiKit.Px(6);
        return box;
    }

    private static string Percent(double value) => $"{Math.Round(value * 100)}%";

    private static Label Section(string text)
    {
        Label label = UiKit.MakeLabel(text, 14, UiKit.MutedText);
        return label;
    }

    private static (HSlider Slider, Label Value) AddSlider(VBoxContainer content, string label, double min, double max, double step, Action<double> onChanged)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(16));
        Label name = UiKit.MakeLabel(label, 19);
        name.CustomMinimumSize = UiKit.Px(120, 0);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(name);
        var slider = new HSlider
        {
            MinValue = min,
            MaxValue = max,
            Step = step,
            CustomMinimumSize = UiKit.Px(260, 32),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.All,
        };
        slider.Connect(Godot.Range.SignalName.ValueChanged, Callable.From(onChanged));
        row.AddChild(slider);
        Label value = UiKit.MakeLabel("", 16, UiKit.MutedText);
        value.CustomMinimumSize = UiKit.Px(110, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        value.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(value);
        content.AddChild(row);
        return (slider, value);
    }
}
