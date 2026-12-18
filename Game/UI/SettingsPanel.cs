using System;
using Godot;
using WakeUpAizathoth.Core.Progress;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 설정 (기획서 §4.2): 전체·음악·효과음 슬라이더 / 대사 속도 / 전체 화면 / 닫기.
/// 값을 바꾸면 즉시 적용하고, 닫을 때(또는 전체 화면 전환 시) settings.json에 저장한다.
/// 음악 슬라이더는 Music 버스만 바꾼다. 소멸한 스템은 살아나지 않는다.
/// </summary>
public partial class SettingsPanel : OverlayPanel
{
    private HSlider _master;
    private HSlider _music;
    private HSlider _sfx;
    private HSlider _textSpeed;
    private Label _textSpeedValue;
    private CheckButton _fullscreen;
    private bool _dirty;

    protected override float PanelWidth => 560.0f;

    protected override void BuildContent(VBoxContainer content)
    {
        content.AddChild(UiKit.MakeLabel("설정", 28));
        _master = AddSlider(content, "전체 음량", 0, 1, 0.05, v => Change(s => s.Master = v));
        _music = AddSlider(content, "음악", 0, 1, 0.05, v => Change(s => s.Music = v));
        _sfx = AddSlider(content, "효과음", 0, 1, 0.05, v => Change(s => s.Sfx = v));
        _textSpeed = AddSlider(content, "대사 속도", SettingsData.MinTextSpeed, SettingsData.MaxTextSpeed, 5, v => Change(s => s.TextSpeedCps = (int)Math.Round(v)));
        _textSpeedValue = UiKit.MakeLabel("", 16, UiKit.MutedText);
        content.AddChild(_textSpeedValue);

        _fullscreen = new CheckButton { Text = "전체 화면" };
        _fullscreen.AddThemeFontSizeOverride("font_size", UiKit.Font(20));
        _fullscreen.Connect(BaseButton.SignalName.Toggled, Callable.From<bool>(on =>
        {
            Shell.State.UpdateSettings(s => s.Fullscreen = on, save: true);
        }));
        content.AddChild(_fullscreen);
        content.AddChild(UiKit.MakeButton("닫기", Close));
    }

    protected override void OnOpening()
    {
        SettingsData s = Shell.State.Settings;
        _master.SetValueNoSignal(s.Master);
        _music.SetValueNoSignal(s.Music);
        _sfx.SetValueNoSignal(s.Sfx);
        _textSpeed.SetValueNoSignal(s.TextSpeedCps);
        _fullscreen.SetPressedNoSignal(s.Fullscreen);
        UpdateTextSpeedLabel();
        _dirty = false;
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
        UpdateTextSpeedLabel();
    }

    private void UpdateTextSpeedLabel()
    {
        _textSpeedValue.Text = $"초당 {Shell.State.Settings.TextSpeedCps}자";
    }

    private static HSlider AddSlider(VBoxContainer content, string label, double min, double max, double step, Action<double> onChanged)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(16));
        Label name = UiKit.MakeLabel(label, 20);
        name.CustomMinimumSize = UiKit.Px(140, 0);
        row.AddChild(name);
        var slider = new HSlider
        {
            MinValue = min,
            MaxValue = max,
            Step = step,
            CustomMinimumSize = UiKit.Px(300, 32),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.All,
        };
        slider.Connect(Godot.Range.SignalName.ValueChanged, Callable.From(onChanged));
        row.AddChild(slider);
        content.AddChild(row);
        return slider;
    }
}
