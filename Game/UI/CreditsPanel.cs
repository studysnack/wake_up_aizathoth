using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>제작진 (기획서 §4.2 "팀·음원·에셋 크레딧"). 최종 내용은 M5에서 docs/CREDITS.md 기준으로 채운다.</summary>
public partial class CreditsPanel : OverlayPanel
{
    // (역할, 내용). 글꼴·엔진처럼 라이선스 표기가 필요한 항목은 빼지 않는다(M5 중단 조건).
    private static readonly (string Role, string Text)[] Entries =
    {
        ("팀", "Don`t sleep"),
        // 제작자: 글자 길이순(사용자 지시, 2026-12-19)
        ("제작", "송윤지(ihojin): 아트\n최승한(studysnack): 개발\n안제하(sugarbird11): 개발"),
        ("음악", "안제하(sugarbird11)"),
        ("미술", "송윤지(ihojin)"),
        ("엔진", "Godot Engine 4.8 .NET (MIT License)"),
        ("글꼴", "Cormorant Garamond · Cormorant SC — Cormorant Project Authors\n고운바탕 Gowun Batang — Gowun Batang Project Authors\nNoto Sans KR — Google LLC\n(모두 SIL Open Font License 1.1)"),
    };

    protected override float PanelWidth => 640.0f;

    protected override void BuildContent(VBoxContainer content)
    {
        content.AddChild(UiKit.MakeHeading("제작진", "CREDITS"));

        var title = new Label { Text = TitleScreen.GameTitle };
        title.AddThemeFontOverride("font", UiKit.LoadFont(UiKit.ItalicFontPath));
        title.AddThemeFontSizeOverride("font_size", UiKit.Font(26));
        title.AddThemeColorOverride("font_color", UiKit.TextColor);
        content.AddChild(title);
        content.AddChild(UiKit.Spacer(8));

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", (int)UiKit.Px(24));
        grid.AddThemeConstantOverride("v_separation", (int)UiKit.Px(10));
        foreach ((string role, string text) in Entries)
        {
            Label roleLabel = UiKit.MakeLabel(role, 15, UiKit.MutedText);
            roleLabel.CustomMinimumSize = UiKit.Px(64, 0);
            roleLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            grid.AddChild(roleLabel);
            Label value = UiKit.MakeLabel(text, 16);
            value.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            grid.AddChild(value);
        }

        content.AddChild(grid);
        content.AddChild(UiKit.Spacer(12));
        content.AddChild(UiKit.Divider());
        content.AddChild(UiKit.Spacer(4));
        content.AddChild(UiKit.MakeButton("닫기", Close));
        content.AddChild(UiKit.Spacer(4));
        content.AddChild(UiKit.MakeLabel("Esc  닫기", 14, UiKit.MutedText));
    }
}
