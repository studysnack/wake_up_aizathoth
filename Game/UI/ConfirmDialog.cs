using System;
using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>확인 창: 메시지 + 확인 / 취소. Esc는 취소.</summary>
public partial class ConfirmDialog : OverlayPanel
{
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
        _message = UiKit.MakeLabel("", 22);
        content.AddChild(_message);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", (int)UiKit.Px(12));
        content.AddChild(row);
        _confirm = UiKit.MakeButton("확인", OnConfirmPressed, 200);
        _cancel = UiKit.MakeButton("취소", Cancel, 200);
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
