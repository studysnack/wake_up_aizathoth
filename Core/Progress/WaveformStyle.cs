using System;

namespace WakeUpAizathoth.Core.Progress;

/// <summary>파형 한 줄의 선 모양.</summary>
public enum WaveLine
{
    /// <summary>소리가 나는 스템: 실선 사인파, 진폭 = 게인.</summary>
    Wave,

    /// <summary>멎은 스템(게인 0): 점선 평선 + "정지" 표식 (기획서 §7.3 M5 "음소거 상태 파형 식별").</summary>
    MutedFlat,
}

/// <summary>파형 한 줄을 그리는 데 필요한 값. 색만이 아니라 선 모양·표식으로도 구분한다(기획서 §4.1).</summary>
public readonly struct StemVisual
{
    public StemVisual(WaveLine line, float amplitude, bool showStopMark, float iconAlpha)
    {
        Line = line;
        Amplitude = amplitude;
        ShowStopMark = showStopMark;
        IconAlpha = iconAlpha;
    }

    public WaveLine Line { get; }

    /// <summary>0~1. 페이드 중에는 게인과 같은 비율로 줄어든다(기획서 §6).</summary>
    public float Amplitude { get; }

    public bool ShowStopMark { get; }

    public float IconAlpha { get; }
}

/// <summary>WaveformHud가 쓰는 표시 규칙 (Godot 비의존, 단위 테스트 대상).</summary>
public static class WaveformStyle
{
    public const string StopMarkText = "정지";
    public const float MutedIconAlpha = 0.35f;

    public static StemVisual For(float gain)
    {
        float clamped = Math.Clamp(gain, 0.0f, 1.0f);
        if (clamped <= 0.0f)
        {
            return new StemVisual(WaveLine.MutedFlat, 0.0f, true, MutedIconAlpha);
        }

        return new StemVisual(WaveLine.Wave, clamped, false, 1.0f);
    }
}
