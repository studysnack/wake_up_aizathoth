using Godot;

namespace WakeUpAizathoth.Game.UI;

/// <summary>제작진 (기획서 §4.2 "팀·음원·에셋 크레딧"). 최종 내용은 M5에서 docs/CREDITS.md 기준으로 채운다.</summary>
public partial class CreditsPanel : OverlayPanel
{
    protected override float PanelWidth => 560.0f;

    protected override void BuildContent(VBoxContainer content)
    {
        content.AddChild(UiKit.MakeLabel("제작진", 28));
        content.AddChild(UiKit.MakeLabel(TitleScreen.GameTitle, 20));
        content.AddChild(UiKit.MakeLabel(
            "팀: (M5에서 기입)\n음악: 임시 생성 스템 — tools/gen_placeholder_stems.py\n미술: 임시 도형 (외부 에셋 수령 전)\n엔진: Godot Engine 4.8 .NET (MIT License)\n글꼴(시작 화면): Permanent Marker — Font Diner (Apache License 2.0), 나눔손글씨 펜 — NAVER (SIL Open Font License 1.1)",
            18,
            UiKit.MutedText));
        content.AddChild(UiKit.MakeButton("닫기", Close));
    }
}
