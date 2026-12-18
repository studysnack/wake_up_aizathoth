using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// Overlay 레이어의 모달 창 기반 (설정·제작진·일시정지·확인창). 열리면 화면 전체를 어둡게 덮어 뒤쪽 입력을 막는다.
/// 일시정지 중에도 동작한다(ProcessMode Always). 열고 닫기는 Main이 스택으로 관리한다.
/// </summary>
public abstract partial class OverlayPanel : Control
{
    private Main.Main _shell;

    protected Main.Main Shell => _shell;

    protected VBoxContainer Content { get; private set; }

    public void Bind(Main.Main shell) => _shell = shell;

    private PanelContainer _panel;
    private ColorRect _dim;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Theme = UiKit.Dark;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;

        _dim = new ColorRect { Color = UiKit.DimColor, MouseFilter = MouseFilterEnum.Stop };
        AddChild(_dim);
        _dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _panel = new PanelContainer { CustomMinimumSize = new Vector2(UiKit.Px(PanelWidth), 0) };
        center.AddChild(_panel);

        Content = new VBoxContainer();
        Content.AddThemeConstantOverride("separation", (int)UiKit.Px(6));
        _panel.AddChild(Content);
        BuildContent(Content);
    }

    protected virtual float PanelWidth => 480.0f;

    public void Open()
    {
        OnOpening();
        Visible = true;
        UiKit.FadeIn(this);
        UiKit.FocusFirstButton(Content);
    }

    /// <summary>뒤쪽 창의 어둡게 덮기를 끈다. 입력은 계속 막는다(투명하게만 바뀜).</summary>
    public void SetDimVisible(bool visible)
    {
        _dim.SelfModulate = visible ? Colors.White : Colors.Transparent;
    }

    public void Close()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        OnClosed();
        _shell?.NotifyClosed(this);
    }

    /// <summary>Esc. 기본은 닫기.</summary>
    public virtual void Cancel() => Close();

    protected abstract void BuildContent(VBoxContainer content);

    protected virtual void OnOpening()
    {
    }

    protected virtual void OnClosed()
    {
    }
}
