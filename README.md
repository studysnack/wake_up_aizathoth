<div align="center">

<img src="docs/media/hero.jpg" alt="wake up aizathoth 타이틀 화면" width="100%">

# wake up aizathoth

**인간은 자신이 만든 AI에 대한 통제권을 잃었다.<br>이제 그 인간이 자신을 만든 신의 꿈을 끝낸다.**

<sub>네 개의 악기, 네 개의 법칙 — 퍼즐을 풀 때마다 음악이 하나씩 멈추는 2D 서사 퍼즐</sub>

<br>

[![CI](https://github.com/studysnack/wake_up_aizathoth/actions/workflows/ci.yml/badge.svg)](https://github.com/studysnack/wake_up_aizathoth/actions/workflows/ci.yml)
![Godot 4.8 .NET](https://img.shields.io/badge/Godot-4.8_.NET-478CBF?logo=godotengine&logoColor=white)
![C# .NET 10](https://img.shields.io/badge/C%23-.NET_10-512BD4?logo=dotnet&logoColor=white)
![Platforms](https://img.shields.io/badge/platform-macOS_·_Windows_·_Linux-2b2b2b)
![1920×1200 · 16:10 · 16:9](https://img.shields.io/badge/screen-1920×1200_16:10_·_16:9_auto-8a6d3b)

<br>

<img src="docs/media/trailer.gif" alt="게임 흐름 미리보기: 타이틀, 컷신, 대화, 네 퍼즐, 엔딩" width="760">

</div>

---

## 이야기

연구소에서 개발자가 기념사진을 찍을 때, 소형 클래식 기타가 **레–라–파–미**를 연주한다.
공장에서는 똑같은 네 음이 교대를 알리는 종소리로 돌아온다.
신의 침실에 들어서면, 잠든 신 **아이자토스**의 꿈을 네 악기가 지키고 있다.

플레이어는 세계가 작동하는 원리를 정확히 이해할 때마다 그 원리를 하나씩 지운다.
종지기들은 집에 돌아가고, 인형들은 자기 얼굴을 찾고, 지친 눈은 감기고, 나방은 빛에 닿는다.

> **퍼즐을 잘 풀수록 들리는 음악이 줄어든다.**
> 마지막 퍼즐을 맞히면, 평소라면 성공을 알릴 자리에서 — 아무 소리도 나지 않는다.

<table>
<tr>
<td width="50%"><img src="docs/media/c01_006.jpg" alt="컷신: 기술적 특이점"></td>
<td width="50%"><img src="docs/media/c02_004.jpg" alt="컷신: 우주 외부에서 유입되는 파동"></td>
</tr>
<tr>
<td align="center"><sub>C01 · 기술적 특이점. 한때 우리가 그토록 고대했던 미래.</sub></td>
<td align="center"><sub>C02 · 우주 외부에서 유입되는 파동</sub></td>
</tr>
</table>

## 네 개의 악기, 네 개의 법칙

각 퍼즐은 그 법칙이 살아 있는 동안 그 규칙으로 푼다. 해결하는 순간 악기와 법칙이 함께 멈춘다.

<table>
<tr>
<td width="50%" valign="top">
<img src="docs/media/p01.jpg" alt="P01 종지기들의 귀가">

### P01 · 종지기들의 귀가
**🔔 태엽 종시계**<br>
빈칸을 부르면 **가장 가까운 종지기 하나**가 걸어온다. 누가 올지는 고를 수 없고, 어디서 부를지만 고른다. 가장 가까운 종지기가 둘이면 서로 눈치만 본다.
</td>
<td width="50%" valign="top">
<img src="docs/media/p02.jpg" alt="P02 가면무도회의 마지막 곡">

### P02 · 가면무도회의 마지막 곡
**🎠 회전식 오르골**<br>
인형 옆 칸은 그 인형의 조명이다. 조명 안으로 들어서는 순간 **내 가면과 그 인형의 가면이 바뀐다.** 모두가 옷과 같은 가면을 쓰면 오르골이 멈춘다.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<img src="docs/media/p03.jpg" alt="P03 눈을 감은 관객">

### P03 · 눈을 감은 관객
**🪈 오카리나**<br>
왼쪽은 관객이 지금 보고 있는 장면. 평면도에서 **관객이 서 있는 빈칸**을 찾아낸다. 시야는 4칸, 석상에 가린 석상은 보이지 않는다. 세 번 찾으면 오카리나가 멈춘다.
</td>
<td width="50%" valign="top">
<img src="docs/media/p04.jpg" alt="P04 악보 끝의 나방">

### P04 · 악보 끝의 나방
**🎸 클래식 기타**<br>
펼친 악보는 한 줄이라 찢어진 칸 하나면 길이 끊긴다. **황동 슬라이더로 악보를 접으면** 위아래 칸이 이웃이 된다. 가장 적게 접어 나방을 등불까지.
</td>
</tr>
</table>

퍼즐은 들어갈 때마다 새 판이 만들어지고, 모든 판은 풀이기(BFS)로 **최소 수와 해답 존재를 검증**한 뒤 나온다.
처음 뜰 때는 규칙 설명(**고장 기록**)이 먼저 열리고, 오른쪽 위 버튼으로 언제든 다시 볼 수 있다.

<p align="center"><img src="docs/media/p04_rules.jpg" alt="고장 기록: 퍼즐 규칙 설명 창" width="70%"></p>

## 흐름

```mermaid
flowchart LR
    T0([타이틀]) --> C01[C01<br/>연구소] --> C02[C02<br/>공장] --> D[D01~D03<br/>신의 침실]
    D --> P01{{P01 종시계}} --> P02{{P02 오르골}} --> P03{{P03 오카리나}} --> P04{{P04 기타}}
    P04 --> E01[E01<br/>정적] --> T1([변한 타이틀])
```

<table>
<tr>
<td width="33%"><img src="docs/media/d01.jpg" alt="D01 선택지"></td>
<td width="33%"><img src="docs/media/p04_outro.jpg" alt="P04 이후: 붕괴한 세계"></td>
<td width="33%"><img src="docs/media/e01.jpg" alt="E01 엔딩"></td>
</tr>
<tr>
<td align="center"><sub>도입 대화 · 선택지</sub></td>
<td align="center"><sub>네 번째 악기가 멈춘 뒤</sub></td>
<td align="center"><sub>엔딩</sub></td>
</tr>
</table>

## 조작

| 입력 | 동작 |
|---|---|
| 마우스 왼쪽 | 칸·인형 선택, 버튼 |
| `Space` / 클릭 | 대사 넘기기 |
| `Esc` | 일시정지 · 열린 창 닫기 |
| 화면 오른쪽 위 | 대화 기록 · 고장 기록(퍼즐 설명) · 일시정지 |

퍼즐마다 **되돌리기 · 처음부터 · 힌트**가 있다. 대사는 음성 없이 글로만 나온다.

## 실행하기

### 내려받기

[**최신 릴리스**](https://github.com/studysnack/wake_up_aizathoth/releases/latest)에서 자기 OS 파일을 받는다.

| OS | 파일 | 실행 |
|---|---|---|
| Windows (x64) | `…-windows-x86_64.exe` | 바로 실행. SmartScreen이 막으면 **추가 정보 → 실행** |
| macOS (Apple Silicon · Intel) | `…-macos-universal.zip` | 압축을 풀고 실행. Apple 공증이 없어 처음에는 막히므로 **시스템 설정 → 개인정보 보호 및 보안 → 그래도 열기** |
| Linux (x86_64) | `…-linux-x86_64.tar.gz` | 압축을 풀고 `./wake_up_aizathoth.x86_64` 실행(`.so` 파일과 같은 폴더에 둔다) |

### 소스에서

| 필요 | 버전 |
|---|---|
| [Godot Engine .NET](https://godotengine.org/download) | **4.8** (mono) |
| [.NET SDK](https://dotnet.microsoft.com/download) | **10.0** |

```bash
git clone https://github.com/studysnack/wake_up_aizathoth.git
cd wake_up_aizathoth
# Godot 4.8 .NET으로 project.godot 열기 → 실행(F5)
```

### 배포 빌드 (macOS 단일 `.app` + Windows 단일 `.exe`)

```bash
./tools/build_release.sh
# build/macos/wake_up_aizathoth.app
# build/windows-onefile/wake_up_aizathoth.exe   ← 압축 해제 없이 바로 실행
```

```bash
./tools/build_release.sh --debug
# build/macos-debug/wake_up_aizathoth_debug.app  (+ .command: 터미널에 로그를 띄워 실행)
# build/windows-debug/wake_up_aizathoth_debug.exe
```

디버그 빌드는 퍼즐이 열릴 때마다 정답을 `PUZZLE_ANSWER`로 로그에 찍고, `-- --start=P03`처럼 원하는 장면으로 바로 들어갈 수 있다(배포 빌드는 둘 다 하지 않는다).

내보내기 템플릿 `4.8.stable.mono`가 설치돼 있어야 한다. `build/`는 저장소에 올리지 않는다.
[GitHub Actions](https://github.com/studysnack/wake_up_aizathoth/actions/workflows/ci.yml)가 `main`에 push될 때마다 Windows·macOS·Linux에서 각각 빌드하고 실행해 보며, 결과물은 아티팩트로 7일간 받을 수 있다. Linux 빌드는 CI에서만 만든다(`rigby2d` Linux 라이브러리를 CI가 공식 배포본에서 받는다).

## 개발

```bash
./scripts/verify.sh   # 보호 구역 해시 → Core 순수성 → JSON → 빌드(경고 0) → xUnit
```

```bash
# 타이틀부터 엔딩까지 자동 플레이 시나리오 5종 + 화면 비율 검사 (헤드리스)
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . --fixed-fps 60 \
  --quit-after 300000 res://Scenes/Debug/ScenarioRunner.tscn
# 창 모드 + `-- --capture-story` 로 모든 장면을 PNG로 저장, `-- --size=1920x1080` 으로 창 크기를 바꿔 실행. 창 크기 검사(window_fit)는 창 모드에서만 동작
```

| 폴더 | 내용 |
|---|---|
| `Core/` | 순수 C# 규칙 — 퍼즐 판정·풀이기·생성기, 진행·저장, 대사 커서 (Godot 참조 없음) |
| `Game/` | Godot 뷰 — 화면 라우터, 컷신, 대화, 퍼즐 화면, 음악 감독(4스템 동기 재생) |
| `data/` | `dialogue.json`(대본 줄 ID 그대로), `game_manifest.json` |
| `tests/Core.Tests/` | xUnit — 검증판 정답, 대본 계약, 생성기 해답 존재 |
| `tools/` | 배포 빌드 스크립트, Windows 단일 exe 런처 |
| `docs/` | 기획서 [`spec_v1.0`](docs/spec_v1.0.md) · 대본 [`script_v0.6`](docs/script_v0.6.md) · [`HANDOFF`](docs/HANDOFF.md) |

에이전트와 협업 규칙은 [`AGENTS.md`](AGENTS.md), 구조는 [`ARCHITECTURE.md`](ARCHITECTURE.md)에 있다.

## 제작진

**팀 Don`t sleep**

<table>
<tr>
<td align="center" width="240">
<a href="https://github.com/ihojin"><img src="https://github.com/ihojin.png?size=200" width="110" alt="송윤지 프로필 사진"></a><br>
<b>송윤지</b> (<a href="https://github.com/ihojin">@ihojin</a>)<br>
<sub>아트 · 미술</sub>
</td>
<td align="center" width="240">
<a href="https://github.com/studysnack"><img src="https://github.com/studysnack.png?size=200" width="110" alt="최승한 프로필 사진"></a><br>
<b>최승한</b> (<a href="https://github.com/studysnack">@studysnack</a>)<br>
<sub>개발</sub>
</td>
<td align="center" width="240">
<a href="https://github.com/sugarbird11"><img src="https://github.com/sugarbird11.png?size=200" width="110" alt="안제하 프로필 사진"></a><br>
<b>안제하</b> (<a href="https://github.com/sugarbird11">@sugarbird11</a>)<br>
<sub>개발 · 음악</sub>
</td>
</tr>
</table>

<sub>엔진 Godot Engine 4.8 .NET (MIT) · 글꼴 Cormorant Garamond / Cormorant SC, 고운바탕, Noto Sans KR (SIL OFL 1.1)</sub>

<div align="center">
<br>
<sub><i>“마지막 퍼즐을 맞혔는데, 왜 아무 소리도 나지 않을까요?”</i></sub>
</div>
