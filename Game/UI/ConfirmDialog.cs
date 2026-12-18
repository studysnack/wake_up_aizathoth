using System;
using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>확인 창: 메시지 + 확인 / 취소. Esc는 취소.</summary>
public partial class ConfirmDialog : OverlayPanel
{
    protected override float PanelWidth => 640.0f;

    protected override Control InitialFocus => _cancel;

    protected override bool DismissOnDimClick => false;

    private Label _message;
    private Button _confirm;
    private Button _cancel;
    private Action _onConfirm;
    private Action _onCancel;

    public void Setup(string message, string confirmText, string cancelText, Action onConfirm, Action onCancel)
    {
        _message.Text = message;
        _confirm.Text = confirmText;
        _cancel.Text = cancelText;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
    }

    public override void Cancel()
    {
        Action callback = _onCancel;
        Clear();
        Close();
        callback?.Invoke();
    }

    protected override void BuildContent(VBoxContainer content)
    {
        content.AddChild(UiKit.MakeHeading("확인", "CONFIRM"));
        _message = UiKit.MakeLabel("", 20);
        content.AddChild(_message);
        content.AddChild(UiKit.Spacer(14));
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(8));
        content.AddChild(row);
        _confirm = UiKit.MakeButton("확인", OnConfirmPressed, 150);
        _cancel = UiKit.MakeButton("취소", Cancel, 150);
        row.AddChild(_confirm);
        row.AddChild(_cancel);
    }

    private void OnConfirmPressed()
    {
        Action callback = _onConfirm;
        Clear();
        Close();
        callback?.Invoke();
    }

    private void Clear()
    {
        _onConfirm = null;
        _onCancel = null;
    }
}
