using WakeUpAizathoth.Core.Progress;
using Xunit;

namespace WakeUpAizathoth.Core.Tests;

/// <summary>M5 Pass 조건 3: 음소거 파형 식별 (docs/MILESTONES.md §M5).</summary>
public class WaveformTests
{
    [Fact]
    public void Waveform_MutedStemStyle()
    {
        StemVisual muted = WaveformStyle.For(0.0f);
        Assert.Equal(WaveLine.MutedFlat, muted.Line);
        Assert.Equal(0.0f, muted.Amplitude);
        Assert.True(muted.ShowStopMark);
        Assert.True(muted.IconAlpha < 1.0f);
        Assert.Equal("정지", WaveformStyle.StopMarkText);

        StemVisual playing = WaveformStyle.For(1.0f);
        Assert.Equal(WaveLine.Wave, playing.Line);
        Assert.Equal(1.0f, playing.Amplitude);
        Assert.False(playing.ShowStopMark);

        // 페이드 중(0 < 게인 < 1)은 아직 소리가 나므로 실선, 진폭 = 게인.
        StemVisual fading = WaveformStyle.For(0.25f);
        Assert.Equal(WaveLine.Wave, fading.Line);
        Assert.Equal(0.25f, fading.Amplitude);
        Assert.False(fading.ShowStopMark);
    }

    [Fact]
    public void Waveform_GainOutOfRange_IsClamped()
    {
        Assert.Equal(WaveLine.MutedFlat, WaveformStyle.For(-0.5f).Line);
        Assert.Equal(1.0f, WaveformStyle.For(3.0f).Amplitude);
    }
}
