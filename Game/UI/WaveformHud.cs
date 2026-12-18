using Godot;
using WakeUpAizathoth.Core.Progress;

namespace WakeUpAizathoth.Game.UI;

/// <summary>
/// 악기 아이콘 4개 + 파형 4줄 (기획서 §4.1 퍼즐 상단, §6 "파형 높이도 같은 게인으로 감쇠").
/// 아이콘은 색과 형태를 함께 쓴다: bell = 마름모, box = 원, organ = 삼각형, piano = 사각형.
/// MusicDirector.StemGainChanged를 받아 줄마다 진폭 = 게인으로 그린다. 멎은 스템은 점선 평선 + "정지"(Core WaveformStyle).
/// </summary>
public partial class WaveformHud : Control
{
    private static readonly Color[] StemColors =
    {
        new(0.96f, 0.78f, 0.32f),
        new(0.95f, 0.52f, 0.62f),
        new(0.56f, 0.72f, 1.00f),
        new(0.66f, 0.94f, 0.70f),
    };

    private static readonly float[] WaveCycles = { 3.0f, 5.0f, 2.0f, 4.0f };

    private readonly float[] _gains = { 1.0f, 1.0f, 1.0f, 1.0f };
    private MusicDirector _music;
    private double _time;

    public float GetDisplayedGain(int stem) => stem >= 0 && stem < _gains.Length ? _gains[stem] : 0.0f;

    public override void _Ready()
    {
        if (CustomMinimumSize == Vector2.Zero)
        {
            CustomMinimumSize = new Vector2(540, 192);
        }

        _music = GetNodeOrNull<MusicDirector>("/root/MusicDirector");
        if (_music == null)
        {
            GD.PushWarning("WaveformHud: /root/MusicDirector autoload not found");
            return;
        }

        for (int i = 0; i < _gains.Length; i++)
        {
            _gains[i] = _music.GetGain(i);
        }

        _music.StemGainChanged += OnStemGainChanged;
    }

    public override void _ExitTree()
    {
        if (_music != null)
        {
            _music.StemGainChanged -= OnStemGainChanged;
        }
    }

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float rowHeight = Size.Y / _gains.Length;
        float iconSize = Mathf.Min(rowHeight * 0.6f, 36.0f);
        float waveLeft = iconSize * 2.0f;
        float waveWidth = Mathf.Max(Size.X - waveLeft - 8.0f, 8.0f);

        float stopMarkWidth = 72.0f;
        Font font = ThemeDB.FallbackFont;
        for (int i = 0; i < _gains.Length; i++)
        {
            float midY = rowHeight * (i + 0.5f);
            Color color = StemColors[i];
            StemVisual visual = WaveformStyle.For(_gains[i]);
            Color iconColor = visual.Line == WaveLine.MutedFlat ? color.Darkened(0.6f) : color;
            iconColor.A = visual.IconAlpha;
            DrawIcon(i, new Vector2(iconSize, midY), iconSize * 0.5f, iconColor);

            if (visual.Line == WaveLine.MutedFlat)
            {
                // 멎은 스템: 점선 평선 + "정지" 표식 (색이 아니라 모양으로도 구분).
                Color mutedColor = color.Darkened(0.5f);
                float lineRight = waveLeft + waveWidth - stopMarkWidth;
                DrawDashedLine(new Vector2(waveLeft, midY), new Vector2(lineRight, midY), mutedColor, 3.0f, 10.0f, true, true);
                DrawString(font, new Vector2(lineRight + 8.0f, midY + 8.0f), WaveformStyle.StopMarkText, HorizontalAlignment.Left, stopMarkWidth, 22, mutedColor);
                continue;
            }

            const int Points = 64;
            var line = new Vector2[Points];
            float amplitude = rowHeight * 0.38f * visual.Amplitude;
            for (int p = 0; p < Points; p++)
            {
                float t = p / (float)(Points - 1);
                float phase = (float)(_time * 1.2) + t * WaveCycles[i] * Mathf.Tau;
                line[p] = new Vector2(waveLeft + t * waveWidth, midY + Mathf.Sin(phase) * amplitude);
            }

            DrawPolyline(line, color, 3.0f, true);
        }
    }

    private void DrawIcon(int stem, Vector2 center, float r, Color color)
    {
        switch (stem)
        {
            case 0:
                DrawColoredPolygon(new[] { center + new Vector2(0, -r), center + new Vector2(r, 0), center + new Vector2(0, r), center + new Vector2(-r, 0) }, color);
                break;
            case 1:
                DrawCircle(center, r, color);
                break;
            case 2:
                DrawColoredPolygon(new[] { center + new Vector2(0, -r), center + new Vector2(r, r), center + new Vector2(-r, r) }, color);
                break;
            default:
                DrawRect(new Rect2(center - new Vector2(r, r), new Vector2(r * 2, r * 2)), color);
                break;
        }
    }

    private void OnStemGainChanged(int stem, float gain)
    {
        if (stem >= 0 && stem < _gains.Length)
        {
            _gains[stem] = gain;
        }
    }
}
