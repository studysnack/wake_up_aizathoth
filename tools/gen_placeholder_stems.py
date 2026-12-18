#!/usr/bin/env python3
"""M1 임시 4스템 WAV 생성기 (결정론적, 파이썬 표준 라이브러리만 사용).

기획서 v0.2 §6: 4/4박자, 72 BPM, D minor, 24마디(80초) 루프, 스템 0 bell / 1 box / 2 organ / 3 piano.
출력: res://Audio/Stems/{bell,box,organ,piano}.wav — 22,050 Hz, 모노, 16비트, 정확히 1,764,000 프레임.
루프 이음매: 곡 끝을 넘는 음의 꼬리는 곡 처음에 더한다(원형 버퍼). 그래서 반복 재생해도 끊김이 없다.

사용법
  python3 -I tools/gen_placeholder_stems.py            # 4개 파일 생성(덮어씀)
  python3 -I tools/gen_placeholder_stems.py --check    # 형식·길이 검사 → STEMS_OK ... / 실패 시 exit 1
"""
import math
import os
import sys
import wave
from array import array

RATE = 22050
BPM = 72
BEATS_PER_BAR = 4
BARS = 24
BEAT = RATE * 60 // BPM                 # 18,375 프레임 (정수로 나누어떨어짐)
BAR = BEAT * BEATS_PER_BAR              # 73,500 프레임
FRAMES = BAR * BARS                     # 1,764,000 프레임 = 80.000초
PEAK = 0.25                             # 스템별 최대 진폭(4개를 더해도 1.0 이하)
STEMS = ["bell", "box", "organ", "piano"]
OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Audio", "Stems")

# D minor 진행 i – VI – iv – V (Dm, Bb, Gm, A), 4마디 주기 × 6
CHORDS = [[62, 65, 69], [58, 62, 65], [55, 58, 62], [57, 61, 64]]
# 피아노 선율: (마디 안 시작 박, 길이 박, MIDI)
MELODY = [
    [(0, 2, 74), (2, 1, 77), (3, 1, 76)],
    [(0, 2, 74), (2, 2, 70)],
    [(0, 1, 67), (1, 1, 69), (2, 2, 70)],
    [(0, 4, 69)],
]
BELL_MOTIF = [81, 77, 79, 74]           # 교대음 네 음 (A5 F5 G5 D5), 2마디마다 1~4박


def hz(midi):
    return 440.0 * 2.0 ** ((midi - 69) / 12.0)


def add_note(buf, start, length, freq, partials, decay, attack=0.004, release=0.05, sustain=False):
    """원형 버퍼 buf에 음 하나를 더한다. partials = [(배수, 진폭)]."""
    n = int(length * RATE)
    a = max(1, int(attack * RATE))
    r = max(1, int(release * RATE))
    tw = [2.0 * math.pi * freq * m / RATE for m, _ in partials]
    amps = [amp for _, amp in partials]
    for i in range(n):
        if i < a:
            env = i / a
        elif sustain:
            env = 1.0 if i < n - r else (n - i) / r
        else:
            env = math.exp(-(i - a) / (decay * RATE))
            if i >= n - r:
                env *= (n - i) / r
        s = 0.0
        for w, amp in zip(tw, amps):
            s += amp * math.sin(w * i)
        buf[(start + i) % FRAMES] += env * s


def render(name):
    buf = array("d", bytes(8 * FRAMES))
    for bar in range(BARS):
        t0 = bar * BAR
        chord = CHORDS[bar % 4]
        if name == "bell" and bar % 2 == 0:
            for beat, midi in enumerate(BELL_MOTIF):
                add_note(buf, t0 + beat * BEAT, 2.4, hz(midi),
                         [(1.0, 1.0), (2.0, 0.5), (2.76, 0.3), (5.4, 0.12)], decay=0.8)
        elif name == "box":
            pattern = [0, 1, 2, 1, 0, 1, 2, 1]
            for k, idx in enumerate(pattern):
                add_note(buf, t0 + k * (BEAT // 2), 0.7, hz(chord[idx] + 24),
                         [(1.0, 1.0), (4.0, 0.12)], decay=0.3, attack=0.002)
        elif name == "organ":
            for midi in chord:
                add_note(buf, t0, BAR / RATE - 0.02, hz(midi - 12),
                         [(1.0, 1.0), (2.0, 0.5), (3.0, 0.3), (4.0, 0.15)],
                         decay=1.0, attack=0.08, release=0.15, sustain=True)
        elif name == "piano":
            for beat, beats, midi in MELODY[bar % 4]:
                add_note(buf, t0 + beat * BEAT, beats * BEAT / RATE + 0.4, hz(midi),
                         [(1.0, 1.0), (2.0, 0.4), (3.0, 0.2)], decay=1.1, attack=0.003, release=0.12)
    peak = max(abs(v) for v in buf) or 1.0
    scale = PEAK / peak * 32767.0
    return array("h", (int(round(v * scale)) for v in buf))


def write(name, pcm):
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, name + ".wav")
    if sys.byteorder != "little":
        pcm.byteswap()
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    return path


def check():
    for name in STEMS:
        path = os.path.join(OUT_DIR, name + ".wav")
        if not os.path.isfile(path):
            print(f"STEMS_FAIL missing={name}.wav")
            return 1
        with wave.open(path, "rb") as w:
            got = (w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes())
        if got != (1, 2, RATE, FRAMES):
            print(f"STEMS_FAIL {name}.wav channels/width/rate/frames={got}")
            return 1
    print(f"STEMS_OK frames={FRAMES} rate={RATE} count={len(STEMS)}")
    return 0


def main():
    if "--check" in sys.argv[1:]:
        return check()
    for name in STEMS:
        print("wrote", write(name, render(name)))
    return check()


if __name__ == "__main__":
    sys.exit(main())
