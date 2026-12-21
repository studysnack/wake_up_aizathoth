# HANDOFF.md — 단일 상태 문서

> **공통 상태: `main` 단일 브랜치 (D-30) — **v1.0.0 릴리스 완료**(2026-12-21, https://github.com/studysnack/wake_up_aizathoth/releases/tag/v1.0.0). 전체 흐름 T0→C01·C02→D01~D03→P01~P04(+OUTRO)→E01→T1 완성, 컷신 그림 4장, 퍼즐 4종(진입마다 새 `어려움` 판, 시작 시 규칙 설명 먼저), 붕괴 연출(흰 배경·눈뜬 모습), 종료 누수 0, Windows·macOS·Linux CI(릴리스 빌드 부팅) 통과, README.**
> 마지막 갱신(공통): 2026-12-21 · Claude Code (Claude Opus 5.5)
> **빌드:** `./tools/build_release.sh`(배포) · `./tools/build_release.sh --debug`(디버그: `_debug` 이름, `PUZZLE_ANSWER` 정답 출력, `-- --start=P03` 장면 바로 진입, `--autoquit=초`). 결과는 `build/`(git 제외).
> **남은 것(확인 필요):** Windows·Linux 실제 화면과 16:9 모니터 전체 화면은 사람이 확인하지 못함.
> **남은 것(사용자 결정):** `.codex/config.toml` MCP 주소 불일치(ultrareview 지적, Codex 로컬 변경·미커밋) 정리, 연습 모드 진입로(D-A16 기본값: 없음).

읽는 순서: `AGENTS.md` → **이 문서** → `ARCHITECTURE.md` → `docs/MILESTONES.md` → `docs/spec_v1.0.md`, `docs/script_v0.6.md` (원문 `v0.2`·`v0.4` 보존)

## 트랙 표 (각 트랙은 자기 행만 수정)

| 트랙 | 브랜치 접두어 | 현재 단계 | 현재 브랜치 | 상태 | PR |
|---|---|---|---|---|---|
| A | `track-a/` | 3 (M5-a 준비·통합) | `track-a/m5a-prep` | M5-a 준비 + M4-b 통합 완료 · PR 병합 (M1 #1, M3 #2, #3, #5, #6, #7, #8) | [#8](https://github.com/studysnack/wake_up_aizathoth/pull/8) |
| B | `track-b/` | 2 (M4-b 완료) | `track-b/m4b-story-views` | M4-a(#4)·M4-b(#9) 병합 완료 · M2 퍼즐 자료 대기 | [#9](https://github.com/studysnack/wake_up_aizathoth/pull/9) (M4-b) |

단계 배치와 파일 소유권: `docs/MILESTONES.md` §트랙 배치. 편집 규칙: AGENTS.md §10.3.

---

## 트랙 A

- **상태:** 3단계 M5-a 준비 완료 → PR 생성·병합(사용자 위임). M1(PR #1)·M3(PR #2) 병합됨. 시작 배경 이미지는 미도착이라 건너뜀
- **마지막 갱신:** 2026-12-19 · Antigravity (Gemini Neon)
- **다음 작업:** 4단계 M5-a(`track-a/m5a-release`)는 M2·M4-b 병합과 사용자 승인 뒤에 시작한다. 그 전에 `Art/Incoming/`에 시작 배경 이미지가 오면 `Art/Final/Backgrounds/title_bg.png`로 통합한다(ARCHITECTURE §10.2). 트랙 B의 `Core.Tests.csproj`가 main에 병합되면 `./scripts/verify.sh` 5단계에서 M3·M5 테스트 19개가 함께 도는지 확인한다
- **완료 (M5-a 준비, `track-a/m5a-prep`):**
  - `export_presets.cfg`: `macOS`(universal, zip, 서명 없음·임시 서명) · `Windows Desktop`(x86_64). `include_filter="data/*.json"`로 매니페스트 포함. 내보내기 템플릿 4.8.stable.mono를 공식 GitHub 릴리스에서 받아 SHA-512 대조 후 설치(사용자 요청)
  - `MusicDirector`: 루프 경계 로그 `MUSIC_LOOP n=k drift_ms=x`(D-A10). `LoopCount` 조회 추가
  - 음소거 파형: `Core/Progress/WaveformStyle.cs`(게인 0 → 점선 평선 + "정지" + 아이콘 반투명, 페이드 중은 실선) + `WaveformHud`가 그대로 그린다. 테스트 `tests/Core.Tests/WaveformTests.cs` 2개(`Waveform_MutedStemStyle`, `Waveform_GainOutOfRange_IsClamped`)
  - 제목 D-27: 타이틀·제작진 = `TitleScreen.GameTitle` = "wake up aizathoth", `config/name` = "wake up aizathoth", 저장 폴더 고정 `use_custom_user_dir=true`, `custom_user_dir_name=wake_up_aizathoth`(macOS: `~/Library/Application Support/wake_up_aizathoth`), Windows 프리셋 제품 이름도 같은 제목
  - `MusicTestBench`: 버튼 위치를 커진 HUD 아래(y=240)로 옮김. 버튼 연결을 C# `+=` 람다에서 `Connect(BaseButton.SignalName.Pressed, Callable.From(...))`로 바꿈(AGENTS §3, 해제 누락 제거). 오디오 드라이버가 `Dummy`(headless `game-run`)이면 재생 위치 검사를 `MUSIC_POS_MONOTONIC=skipped driver=Dummy`로 남기고 실패로 치지 않음(통과로도 치지 않음, D-23). 그래서 `game-run` 자체 테스트가 에러 0으로 끝난다
  - **시작 화면을 사용자 시안(2026-12-19, 1280×800)대로 재배치(D-A12):** 캐릭터 슬롯 왼쪽 (0, 40) 1080×1160, 로고 슬롯 `Logo` 오른쪽 위 (640, 110) 1120×620, 메뉴 오른쪽 아래 (1020, 730)에 손글씨 메뉴 지그재그(들여쓰기 60/240/0/180/30/210), 연습 목록은 `PracticePanel`(어두운 패널) 안 (1040, 230). 임시 배경은 흰색→옅은 회색, 임시 캐릭터는 무채색. 메뉴 글자는 **영어 6개**(사용자 선택): `> START` / `> LOAD`(이어하기) / `> PUZZLES`(엔딩 후) / `> SETTING` / `> CREDITS` / `> EXIT`, 상자 없이 글자만, 마우스·키보드 포커스 시 빨간색
  - 글꼴·배치(**디자이너 확인 2026-12-19: 시안 손글씨를 따라 하지 말고 분위기에 맞는 글꼴과 배치로**): 오른쪽 한 세로축(x 1140)에 로고 → 빨간 짧은 선 → 메뉴. 로고 = 작은 빨간 이탤릭 `wake up`(**Cormorant Garamond Italic**) 위에 자간 넓은 `AIZATHOTH`(**Cormorant SC Light**), 메뉴 = **Cormorant SC Regular** 자간 넓힘·상자 없음, 고른 항목만 빨강 + 왼쪽 가는 선(마우스를 올리면 포커스). 색은 먹색 + 짙은 빨강(0.62,0.07,0.08) 하나. 모두 OFL 1.1(google/fonts), 파일·라이선스는 `Scenes/Title/Fonts/`. 손글씨 글꼴(Permanent Marker, 나눔손글씨 붓·펜)은 삭제. 창 제목·제작진은 `GameTitle` = "wake up aizathoth"
  - 로고 이미지 슬롯: `res://Art/Final/Backgrounds/title_logo.png`(투명 PNG)가 있으면 글꼴 로고 대신 그 이미지를 `Logo` 슬롯(1120×620)에 맞춰 그린다
  - **미리보기 화면(D-A13, 사용자 요청 "초반 스토리 씬과 인게임 느낌"):** `StubScreen`(A 소유 대체 화면)을 키웠다. C01·C02 = 검은 화면에 연출 지시(회색)와 독백을 대본 원문 그대로 자동 진행(타자 속도 = 설정 `text_speed_cps`). D01~D03·E01 = 사용자 인게임 시안 이미지(`Art/Final/Backgrounds/ingame_mockup.png`, 1280×800) 배경 + 책상 위 반투명 회색 대사창(이름·대사), 선택지는 대사창 위, 읽은 선택지는 흐리게, `[선택지 k로 복귀.]`·`[Dxx로 진행.]` 동작, D01·E01은 첫 선택지 전까지 자동. P01~P04 = 배경 어둡게 + 왼쪽 퍼즐 자리 + "완료". 오른쪽 위 = 일시정지·건너뛰기. 대본은 `Game/Debug/ScriptLines.cs`가 `docs/script_v0.5.md` 부록 B 표를 읽는다(원문 그대로, option의 `〔진행 → …〕`만 숨김; 내보낸 게임에는 docs가 없어 빈 화면)
  - 시나리오 `preview_story` 추가: START → C01 → C02 → D01 선택지 → ②(복귀, 읽음 1) → ①(D02로) → 건너뛰기 → D03 → P01(편성 [1,1,1,1]). 창 실행이면 `user://scenarios/preview_story/*.png` 저장
  - 파형 HUD 위치: 사용자 인게임 시안(오른쪽 위 = 메뉴 자리)에 맞춰 `Main.tscn` `Hud/WaveformHud`를 (1356, 24) → **(48, 32)**(왼쪽 위 = 퍼즐 영역 위쪽, 기획서 §4 "퍼즐 상단에 … 악기 아이콘과 파형")로 옮김(MCP)
- **Pass 조건 증거 (M5-a 준비분, 기준 MILESTONES M5):**
  - 조건 1: `./scripts/verify.sh` → `[verify] PASS`(빌드 경고 0). 임시 xUnit 프로젝트로 **테스트 19/19 통과**(M3 17 + Waveform 2)
  - 조건 2: 실제 오디오 창 실행 860초(D-A10) → `MUSIC_LOOP` 10회 모두 출력, drift_ms = 1.8, 1.5, 3.1, 5.1, 6.2, 7.4, 7.5, 8.6, 9.7, **10.8**(최대) → n=1~10 모두 |x| ≤ 20, 에러·경고 0. 루프마다 약 1.1 ms씩 일정하게 늘어나는 것은 오디오 장치 시계와 시스템 시계의 속도 차(약 14 ppm)로 보인다. 이 속도면 약 18회(24분)에서 20 ms를 넘으므로 M5 플레이테스트에서 실제로 어긋남이 들리는지 확인한다
  - M1 조건 4 재확인(실제 오디오, `--max-fps 60 --quit-after 900`): `MUSIC_POS t=0.006 → 1.974 → 4.986 → 6.502 → 8.034`, `MUSIC_POS_MONOTONIC=true`, `SELFTEST_DONE sequence=4,3,2,1,0 restarts=0 final_db=-80`
  - 조건 3: `Waveform_MutedStemStyle` 통과 + 스크린샷(`--write-movie`, MusicTestBench에서 3스템 정지 시점: 점선 3줄 + "정지" 3개 + 실선 1줄)
  - 조건 4: `full_autoplay`는 트랙 B M4-b 이후. 현재 ScenarioRunner `game-run` 25초 → `SCENARIO_DONE passed=4 failed=0`, 에러 0·경고 0. 메인 씬 `game-run` 3초 에러 0·경고 0
  - 조건 5: `Godot --headless --path . --export-release "macOS" …/wake_up_aizathoth.zip` exit 0(135 MB), `--export-release "Windows Desktop" …/wake_up_aizathoth.exe` exit 0(.exe + .pck + .NET 데이터 폴더). 내보낸 macOS 앱을 실행하면 `SAVE loaded` → `MUSIC ready` → `ROUTE BOOT->T0` → `MUSIC arrangement=[1,1,1,1] scene=T0`, 에러 0. `--export-pack` 결과물에 tests·tools·docs·`Art/Incoming` 없음 확인. Windows 실행 파일은 Windows 기기가 없어 실행 확인 못 함
  - 조건 6: 사람 플레이테스트는 M5-a 본 단계에서
- **완료 (M3):**
  - `Core/Progress/`: `StoryOrder`(+`RouteMode`, `ScreenKind`), `ArrangementRules`(Q-08 승인 전이라 비퍼즐 장면 편성은 상수), `ManifestModel`, `SaveModels`(+`SaveCodec`), `ProgressRules`, `SaveFileStore`
  - `Game/Autoload/GameState.cs`(Autoload 1번), `Game/Main/{Main,SceneRouter,ScreenBase,SaveStore}.cs` + `Scenes/Main.tscn`(SceneRouter, ScreenHost, Hud 10 > WaveformHud, Overlay 20 > 패널 4개, InputBlocker 100 > Blocker·Fader)
  - `Scenes/Title/Title.tscn` + `TitleScreen`: `TitleBackground`(title_bg.png 없으면 남색 그라데이션 + "BACKGROUND"), `CharacterSlot`(AzathothRig.tscn 없으면 `TitleCharacterPlaceholder`: T0 눈 감고 숨쉬기 / T1 눈 뜸), 왼쪽 세로 메뉴(게임 시작 / 이어하기 / 퍼즐 다시 보기 / 설정 / 제작진 / 종료), 연습 목록(최고 기록 표시)
  - `SettingsPanel`(전체·음악·효과음, 대사 속도, 전체 화면, 닫기 — 즉시 적용, 닫을 때 저장), `PauseMenu`(계속 / 설정 / 타이틀로 + 확인), `ConfirmDialog`, `CreditsPanel`(임시 문구). Esc는 위 창부터 닫고, 창이 없으면 일시정지
  - `Scenes/Debug/StubScreen.tscn`, `Scenes/Debug/ScenarioRunner.tscn` + 시나리오 4개(`continue_p03`, `double_route`, `pause_settings`, `practice_after_ending`)
  - 테스트 `tests/Core.Tests/{Progress,Save,Manifest}Tests.cs` 17개(필수 7개 + 보조 10개. Q-03·Q-04 기본값 테스트는 이름 끝에 `_Default`)
  - project 설정: viewport **1920×1200**(D-26), `run/main_scene = res://Scenes/Main.tscn`, Autoload 순서 GameState → MusicDirector, Input Map `pause`=Esc, `advance`=Space, `choice_1~3`=1~3·키패드 1~3
- **Pass 조건 증거 (M3):**
  1. `./scripts/verify.sh` → `[verify] PASS`(빌드 경고 0). **테스트 17/17 통과**는 scratchpad의 임시 xUnit 프로젝트(xunit 2.9.3, Test.Sdk 17.14.1, `Core/**`와 `tests/Core.Tests/*.cs` 링크)로 실행했다. 정식 `Core.Tests.csproj`는 트랙 B 소유라 병합 전까지 `verify.sh` 5단계는 건너뛴다(D-24)
  2. `game-run` ScenarioRunner: `ROUTE T0->P03 mode=Story` → `MUSIC arrangement=[0,0,1,1] scene=P03` → `SCENARIO_PASS name=continue_p03`
  3. `ROUTE T1->P02 mode=Practice` → `MUSIC arrangement=[0,1,1,1] scene=P02` → `PUZZLE_COMPLETE` → `ROUTE P02->T1 mode=Practice` → `MUSIC arrangement=[0,0,0,0] scene=T1` → `SAVE progress unchanged`(progress.json SHA-256 전후 비교) → `SCENARIO_PASS`
  4. `ROUTE_IGNORED reason=transitioning target=D01 current=T0` → C01에만 도착 → `SCENARIO_PASS name=double_route`
  5. ScenarioRunner 25초: `SCENARIO_DONE passed=4 failed=0`, 에러 0·경고 0. 메인 씬 `game-run` 3초: 에러 0·경고 0. 별도 창 실행 3회: 종료 경고 0
  - 화면 확인(사람 검토용): `--write-movie`로 1920×1200 타이틀 프레임을 확인(메뉴 왼쪽, 캐릭터 중앙)
- **완료 (M1):**
  - 생성기 `tools/gen_placeholder_stems.py`(표준 라이브러리만, 결정론적: 두 번 생성해 SHA-256 동일) → `Audio/Stems/{bell,box,organ,piano}.wav`. 임포트 옵션 `edit/loop_mode=2`(Forward)
  - `data/game_manifest.json` = 기획서 §7.2 코드 블록 그대로(Q-08 미승인이라 `scene_music` 없음)
  - `default_bus_layout.tres`: `Master` ← `Music`, `SFX`. project 설정: viewport 1280×720, aspect `keep`, Autoload `MusicDirector`
  - `Game/Autoload/MusicDirector.cs`: `ApplyArrangement`, `MuteStem`(0.6초 선형 Tween, 끝값 -80 dB, 중복 무시), `BeginFinalSilence`, 신호 `StemGainChanged`·`StemMuted`·`FinalSilenceStarted`·`FinalSilenceFinished`
  - `Game/UI/WaveformHud.cs` + `Scenes/UI/WaveformHud.tscn`: 아이콘 4개(색+형태) + 파형 4줄, 높이 = 게인
  - `Game/Debug/MusicTestBench.cs` + `Scenes/Debug/MusicTestBench.tscn`: 완료 버튼 4개, 중복 신호, 리셋, `AutoRunSelfTest`(기본 true)
- **Pass 조건 증거 (M1):**
  1. `./scripts/verify.sh` → `[verify] PASS` (exit 0, 빌드 경고 0)
  2. `python3 -I tools/gen_placeholder_stems.py --check` → `STEMS_OK frames=1764000 rate=22050 count=4` (exit 0)
  3. MCP `game-run`(MusicTestBench, 12초): `active=4 → 3 → DUPLICATE_IGNORED stem=0 → 2 → 1 → 0 → MUSIC_SELFTEST_DONE sequence=4,3,2,1,0 restarts=0 final_db=-80` 순서대로 출력
  4. `MUSIC_POS` 단조 증가: **headless `game-run`에서는 불가**(블로커 1). 실제 오디오 실행 두 번에서 통과:
     - 별도 창 CLI(`Godot --path . res://Scenes/Debug/MusicTestBench.tscn --quit-after 900`): `t=0.006 → 1.968 → 4.986 → 6.478 → 8.005`, `MUSIC_POS_MONOTONIC=true`, 에러 0, 경고 0
     - 에디터 `PlayScene`: `t=0.006 → 2.328 → 5.370 → 6.885 → 8.400`, `MUSIC_POS_MONOTONIC=true`. 엔진 에러 1줄(`Condition "det == 0"`, `affine_invert`)은 에디터 내장 게임 창에서만 나오고 별도 창 실행에서는 0 → 우리 코드가 아님
  5. `rql-query`: `autoloads` = `MusicDirector`(singleton), viewport 1280/720, aspect `keep`. 버스 `0:Master | 1:Music→Master | 2:SFX→Master`
- **진행 중 / 블로커:** 없음
- **다른 트랙에 요청:**
  - (트랙 B) **사용자 인게임 예상 화면(2026-12-19 제공, 1280×800 = 16:10)** — 1920×1200 기준으로 환산한 배치. 배경(책장 방)과 리깅 캐릭터는 나중에 사용자가 따로 제공하고, 그 전에는 플레이스홀더로 둔다:
    - 캐릭터: 화면 가운데~오른쪽(몸통 약 x 1050~1760, 머리카락 끝은 x≈585까지), 책상 위 y 0~880
    - **책상 = 대사 영역:** y 약 880~1200(아래 약 27%). 대사는 이 위에 **반투명 회색 창**으로 표시한다(이름·대사, 선택지는 그 위 — 기획서 §4)
    - **왼쪽 = 퍼즐 영역:** x 0~약 1000, y 0~880. 퍼즐을 풀 때 배경을 약간 어둡게 하고 퍼즐 판을 이곳에 둔다. 파형 HUD(A 소유, `Main.tscn` Hud 레이어)는 이 영역 맨 위 (48, 32), 540×192에 있다 → 퍼즐 판·목표 줄은 그 아래(y ≥ 240)에 배치
    - **오른쪽 위 = 메뉴:** x 약 1500~1900, y 0~100에 필요한 메뉴 버튼(일시정지·설정 등)
    - 나머지 장면 예상 이미지는 사용자가 추가로 보낼 예정
    - 시안 이미지는 `Art/Final/Backgrounds/ingame_mockup.png`(캐릭터가 그려진 한 장)로 넣어 두었다. 진짜 배경·리그가 올 때까지 B의 InGame도 이 파일을 임시 배경으로 써도 된다. A의 `StubScreen` 미리보기(D-A13)에 대사창·선택지·퍼즐 자리 배치 예시가 있다
  - (트랙 B) 시작 화면 리그: 시안에서 캐릭터는 화면 왼쪽(타이틀 `CharacterSlot` (0, 40) 1080×1160)에 크게 들어가고 로고가 오른쪽 머리카락에 살짝 겹친다. `AzathothRig.tscn` 루트가 `Node2D`면 슬롯 가운데에 놓인다. 시작 화면 전용 글꼴(`Scenes/Title/Fonts/`)은 A 소유이고, 대사용 한글 글꼴(Q-12)은 B가 `Fonts/`에 따로 정한다(나눔손글씨 펜이 어울리면 같은 파일을 `Fonts/`에 복사해 써도 된다, OFL)
  - (트랙 B) 화면 루트는 `WakeUpAizathoth.Game.Main.ScreenBase`를 상속하고 `Enter(sceneId, mode)`를 구현한다. 장면이 끝나면 `Finish(nextSceneId)`. 경로는 `res://Scenes/Story/OpeningCutscene.tscn`, `res://Scenes/InGame/InGame.tscn`(있으면 StubScreen 대신 자동으로 쓰인다)
  - (트랙 B) 퍼즐 완료 시 `GameState.ReportPuzzleResult(stageId, metric, value)`로 기록하고, `MusicDirector.MuteStem(stage.Mute)` 후 0.6초 뒤 `Finish(stage.Next)`. 참고 구현은 `Game/Debug/StubScreen.cs`
  - (트랙 B) 화면 배치는 1920×1200 기준(D-26). 대사 진행 속도는 `GameState.Settings.TextSpeedCps`
  - (트랙 B) `Scenes/Characters/AzathothRig.tscn`의 루트는 `Play(string)`, `HasState(string)`을 가져야 한다. 타이틀이 이름으로 호출한다(`sleep_idle`, `awake_gaze`)
- **문서 변경 제안:** ARCHITECTURE §1에 `ScreenBase`(D-A06)를 명시. MILESTONES M3 Pass 1에 "정식 테스트 프로젝트 병합 전에는 임시 프로젝트로 실행" 단서 추가. MILESTONES M5 Pass 2의 "MCP `game-run` 820초"를 "실제 오디오 창 실행 820초 이상"으로 고침(D-23·D-A10: `game-run`은 headless·최대 60초). ARCHITECTURE §10.2에 로고 슬롯 `Art/Final/Backgrounds/title_logo.png`와 시작 화면 글꼴 위치 `Scenes/Title/Fonts/`를 추가. 기획서 §4 "타이틀은 중앙의 아이자토스"를 사용자 시안(캐릭터 왼쪽)으로 해석 갱신(D-A12). 기획서 §4.2·ARCHITECTURE §1/§3·MILESTONES M3 Pass 3의 타이틀 `PUZZLES`(퍼즐 다시 보기) 버튼·목록 제거 반영(D-A16)
- **트랙 결정 (D-A..):**
  - **D-A20** 최종 4스템 WAV 교체(사용자 제공 2026-12-19): `Audio/Stems/{bell,box,organ,piano}.wav`를 사용자 음원(44,100 Hz, 스테레오 2ch, 16비트, 정확히 3,528,000 프레임 = 80.000초, 각 14,112,044 bytes, 4개 일치)으로 교체하고 MCP `Reimport` + `edit/loop_mode=2`(Forward) 유지 확인. `MusicTestBench` headless 12초 및 실제 오디오 창 실행 900프레임 모두 `MUSIC_POS_MONOTONIC=true`, `sequence=4,3,2,1,0 restarts=0 final_db=-80`, 에러 0·경고 0 확인. `CreditsPanel` 음악 항목 갱신(제작자·라이선스 최종 문구는 M5 기입)
  - **D-A19** M4-b 통합 및 트랙 B 전달 사항 3건 반영(2026-12-19): (1) `PreviewStoryScenario`에 `!context.Router.IsStub` 시 `FullAutoplayStoryViews.RunPreviewFromOpening(context)` 분기 연동 → 전체 시나리오 `SCENARIO_DONE passed=5 failed=0` 통과. (2) `MusicDirector.ShutdownAsync()` 추가(`Stop()` 후 실제 오디오 믹스 2회 대기, 타임아웃 시 경고, 이후 스트림 해제)하고 `ScenarioRunner` 종료 및 `TitleScreen` 명시적 게임 종료 시 호출 → 4스템 WAV·ObjectDB 10개 잔류 0건 확인(`--verbose` 확인 시 B 소유 `StoryPlayer`의 `shift_chime.wav` 1건만 별도 잔류). (3) `CreditsPanel`에 `Noto Sans KR — Google LLC (SIL OFL 1.1)` 표기 추가
  - **D-A18** 설정 정렬 및 UI/UX 편의성 일괄 개선(사용자 요청 2026-12-19): `SettingsPanel` `전체 화면` 행을 위 슬라이더·화질 행과 같은 3열(`라벨 120` | `스위치` | `켬/끔 110`) 좌측 정렬로 통일하고 화질 버튼 호버/포커스 여백 흔들림 제거. 모달(`OverlayPanel`·`Main`)에 닫기 시 아래 창/타이틀 포커스 복구, 상하 키보드 포커스 순환 트랩, 어두운 배경 클릭 닫기(확인창 제외), `ConfirmDialog` 기본 포커스를 위험 동작 대신 `취소`로 변경, `TitleScreen` 메뉴 상하 순환, 설정·제작진 `Esc 닫기` 힌트 추가. `PauseSettingsScenario`에 포커스 자동 검증 3건 추가
  - **D-A17** 화질(해상도) 설정 추가(사용자 요청 2026-12-19): 16:10 고정 3단계 — `FHD`(1920×1200, 기본), `QHD`(2560×1600), `4K`(3840×2400). 다른 화면비는 지원하지 않음. `Core/Progress/SaveModels.cs`에 `ResolutionPreset`·`SettingsData.Resolution`(`settings.json` 키 `"resolution"`, 기존 파일에 키가 없어도 `FHD`로 하위 호환, 잘못된 값은 경고+폴백). `GameState`가 창 모드 진입·변경 시 `DisplayServer.WindowSetSize` + 화면 중앙 배치 적용(전체 화면 해제 시에도 선택한 크기 반영). `SettingsPanel` 화면 구역에 `FHD`/`QHD`/`4K` 버튼과 현재 픽셀 크기 표기 추가
  - **D-A16** 타이틀 `PUZZLES` 버튼·목록 제거 및 인게임 미리보기 배지 제거(사용자 지시 2026-12-19): `TitleScreen`과 `Scenes/Title/Title.tscn`에서 `PUZZLES` 버튼과 `PracticePanel`·`PracticeList`를 완전히 제거(메뉴 영어 5개: `START`/`LOAD`/`SETTING`/`CREDITS`/`EXIT`), 이에 맞춰 `Game/Debug/Scenarios/PracticeAfterEndingScenario.cs`도 삭제(`Core/Progress`의 순수 단위 테스트는 유지). `StubScreen` 오른쪽 위 반투명 띠에서 `"미리보기 · {sceneId}"` 배지 라벨만 제거하고 `일시정지`·`건너뛰기` 버튼은 유지
  - **D-A10** 루프 밀림 측정: 오디오 시각 = `GetPlaybackPosition() + GetTimeSinceLastMix() - GetOutputLatency()`. 재생 위치가 루프 길이 절반 넘게 되돌아가면 경계로 센다. drift = (벽시계 − (n×80초 + 오디오 시각)) − 기준값. 기준값은 재생 1초 지점의 차이(시작 지연은 상수라 뺀다). headless `game-run`은 Dummy 드라이버라 재생 위치가 멈추고 최대 60초라서, M1(D-23)처럼 **실제 오디오 창 실행**(`Godot --path . res://Scenes/Debug/MusicTestBench.tscn --max-fps 60 --quit-after 51600`, 약 860초)으로 잰다. `--max-fps 60`이 없으면 120 Hz 화면에서 프레임 수 기준 종료가 일찍 와서 4회에서 끝난다
  - **D-A15** UI 공통 디자인(사용자 요청 "UI 개선", 2026-12-19): `Game/UI/UiKit.cs`의 코드 테마 두 개 — `UiKit.Dark`(오버레이·인게임 미리보기), `UiKit.Light`(시작 화면 위 퍼즐 목록). 먹색 + 빨강 하나, 상자 없는 글자 버튼(포커스 = 왼쪽 빨간 선, 마우스를 올리면 포커스 이동), 머리글 = 영문 소제목(Cormorant SC) + 한글 제목(고운바탕 굵게) + 짧은 빨간 선, 슬라이더·스위치 그림도 코드로 그림. 한글·본문 글꼴 = **고운바탕**(OFL). 글꼴은 모두 `Scenes/UI/Fonts/`로 모음. 테마는 A 소유 노드에만 붙인다(전역 테마 금지 — B 화면이 바뀜). B가 같은 모양을 원하면 `Theme = UiKit.Dark`를 쓰면 된다
  - **D-A14** 시작 화면은 사용자 시안의 손글씨(로고·지그재그 메뉴)를 따르지 않는다(디자이너 확인). 시안에서 유지하는 것은 캐릭터 왼쪽·글자 오른쪽 구도와 메뉴가 캐릭터를 가리지 않는 것뿐이다. 대체: D-A12의 글꼴 부분
  - **D-A13** 트랙 B 화면(M4-b)이 오기 전의 "느낌 보기"는 B 파일(`Scenes/Story/`, `Scenes/InGame/`)을 만들지 않고 A 소유 `StubScreen` 미리보기로 한다. 라우터가 B 화면이 생기면 자동으로 그쪽을 쓰므로 충돌이 없다. 대사 데이터도 B의 `data/dialogue.json` 대신 대본 부록 B를 직접 읽는 미리보기 전용 로더를 쓴다
  - **D-A12** 시작 화면 배치는 사용자 시안을 따른다(기획서 §4 "아이자토스를 가리지 않도록 한쪽에 세로 메뉴"와 일치: 캐릭터 왼쪽, 메뉴 오른쪽). 기획서의 "중앙의 아이자토스"보다 사용자 시안이 새롭다. T1도 같은 구도. 시작 화면 전용 글꼴은 `Scenes/Title/Fonts/`에 둔다(공용 `Fonts/`는 트랙 B 소유이고 대사 글꼴 Q-12용)
  - **D-A11** 게임 제목(D-27) 표시 문자열은 `TitleScreen.GameTitle` 한 곳에서 읽는다. 저장 폴더는 `custom_user_dir_name=wake_up_aizathoth`로 고정해 표시 이름이 바뀌어도 세이브 위치가 바뀌지 않게 했다
  - **D-A01** 게임 스크립트 루트는 `Scripts/Game/`이 아니라 `Game/`이다. 이유: macOS(대소문자 구분 없는 APFS)에서 `Scripts/`와 보호 구역 `scripts/`가 같은 폴더가 된다. 에디터 `MoveResource`로 옮겨 `.uid`를 유지했고 씬 참조와 Autoload 경로를 갱신했다
  - **D-A02** WAV 형식: 22,050 Hz 모노 16비트, 4/4 72 BPM에서 1박 = 18,375 프레임으로 정확히 나누어떨어진다. 스템마다 최대 진폭 0.25로 정규화해서 4개를 합쳐도 클리핑이 없다
  - **D-A03** `MuteStem`은 이미 무음(게인 0)이거나 페이드 중인 스템이면 `MUSIC_DUPLICATE_IGNORED`를 남기고 무시한다. `ApplyArrangement`는 페이드를 취소하고 즉시 적용하며, 재생 중이면 위치를 리셋하지 않는다(`Play()` 재호출 없음)
  - **D-A04** 진행 규칙·저장은 순수 C#(`Core/Progress`)에 둔다. 원자적 쓰기(임시 파일 → `.bak` 보존 교체)와 방어적 읽기(본 파일 → `.bak` → 기본값+경고)도 `SaveFileStore`(System.IO)로 Core에 두어 `dotnet test`로 검증한다. Godot의 `SaveStore`는 `user://`를 절대 경로로 바꾸고 경고를 `GD.PushWarning`으로 옮기기만 한다
  - **D-A05** 체크포인트는 Story 모드에서 C01~E01에 들어갈 때만 갱신한다. 타이틀 진입은 진행을 바꾸지 않는다. 엔딩 완료(`ending_seen=true`, 체크포인트 삭제)는 **E01 → T1 (Story)** 전환에서만 일어난다. 그래서 엔딩 후 새 회차 도중 재시작해도 이어하기가 지워지지 않는다. 진행이 바뀌지 않으면 `progress.json`을 쓰지 않는다
  - **D-A06** 화면 계약: `IScreen` + 추상 기반 `ScreenBase : Control`(신호 `Finished(nextSceneId)`, `Shell`로 `Main`에 접근). 트랙 B의 `OpeningCutscene`·`InGame` 루트는 `ScreenBase`를 상속한다. Practice 모드에서 `Finished`가 오면 라우터가 다음 장면을 타이틀로 바꾸고, 타이틀은 연습 목록을 다시 연다
  - **D-A07** UI는 씬에 슬롯 노드만 두고(MCP) 내용은 코드로 만든다. 크기 인자는 1280 기준 논리값에 `UiKit.Scale = 1.5`를 곱한다(기준 해상도 1920×1200, D-26)
  - **D-A08** `ScenarioRunner`의 기본값은 `Scenario = "all"`이다. `game-run`은 인자를 줄 수 없어서, 한 번 실행으로 `Game/Debug/Scenarios/`의 모든 시나리오(리플렉션으로 자동 발견)를 이름순으로 돌린다. 시나리오마다 `user://scenarios/<name>/`를 비우고 시작한다
  - **D-A09** `MusicDirector`는 스템 WAV의 C# 래퍼를 `SetSyncStream` 직후 `Dispose`하고, `_ExitTree`에서 재생기를 정리한다. 짧은 실행(45프레임)에서 종료 시 "10 ObjectDB instances leaked / 4 resources still in use"가 나던 것을 없앴다(3회 실행 모두 0). `--write-movie` 녹화 모드에서는 여전히 나오지만 화면 확인용 도구 경로에만 해당한다

### 트랙 A — 진행 중 (2026-12-19)
- 브랜치 `track-a/m5a-prep`, PR #8(523caba)·트랙 B M4-b PR #9(b00e260) 병합 완료. 이어서 D-A19(M4-b 통합: `PreviewStoryScenario` 연동, `MusicDirector.ShutdownAsync` 4스템 정리, `CreditsPanel` Noto Sans KR 표기) 반영 완료
- 확인 결과: `./scripts/verify.sh` PASS(빌드 경고 0, xUnit 29/29), MCP `script-build` 0 warnings, CLI headless `ScenarioRunner` 6600프레임 `SCENARIO_DONE passed=5 failed=0`(4스템 WAV 잔류 0건; `StoryPlayer`의 `shift_chime.wav` 1건만 B 쪽 후속 정리 후보)
- **이어서 할 일**
  1. D-A19 통합 PR 생성·병합 후, M2 퍼즐 자료(`docs/puzzles/`, `reference/puzzles/`) 및 최종 에셋(`Art/Incoming/`, 최종 4스템 BGM) 도착 대기
  2. **보류 아이디어 (M2 실제 퍼즐 적용 시 재제안):** 현재 퍼즐 영역 `900×580`(`x=60~960, y=260~840`)이 실제 퍼즐(특히 P03 사진+평면도)에서 좁으면 아래 방안 중 선택 제안 — A안(추천): 책상 위까지 확장 + `WaveformHud` 슬림화(`1100×980`, `x=48~1148, y=176~1156`, 아이자토스 얼굴 노출 유지) / B안: 중앙 집중(`1440×940`) / C안: 파형 HUD 이동 + 좌측 풀하이트(`1100×1104`)
  3. 사용자 미답 질문: Q-01~Q-18 (BGM 새 악기 4개 이름은 `spec_v1.0.md` D-29로 **확정됨**: 태엽 종시계 · 회전식 오르골 · 오카리나 · 클래식 기타)

## 트랙 B

> ### 📌 트랙 A가 남긴 전달 사항 (사용자 지시로 기록, 2026-12-19) — **먼저 읽고 시작**
> 이 블록은 트랙 B가 읽은 뒤 자기 절로 옮기거나 지워도 된다.
>
> **1. 그사이 바뀐 공통 규칙 (main에 반영됨, `git merge origin/main`으로 받는다)**
> - **D-22 폴더:** 게임 스크립트 루트는 `Scripts/Game/`이 아니라 **`Game/`**이다. macOS는 대소문자를 구분하지 않아 `Scripts/`가 보호 구역 `scripts/`(verify.sh 폴더)와 같은 폴더가 된다. 예: `Game/Story/`, `Game/InGame/`, `Game/Characters/`, `Game/Puzzles/`. 네임스페이스는 그대로 `WakeUpAizathoth.Game.*`
> - **D-23 음악 검사:** 재생 위치처럼 실제 소리가 필요한 검사는 headless `game-run`으로 확인할 수 없다(Dummy 드라이버). 별도 창 CLI(`Godot --path . <scene> --quit-after N`)나 에디터 `PlayScene`으로 확인한다
> - **D-25 대사 음성 없음:** 대사를 소리로 읽어 주지 않는다(성우·TTS·낭독 없음, 텍스트 전용). 음성 파일·`Voice` 버스·음성 음량·립싱크를 만들지 않는다. `talk_sleepy`는 음성과 맞추지 않는 시각 동작
> - **D-26 화면:** **16:10, 기준 해상도 1920×1200**(FHD 이상). 모든 화면 배치 좌표는 1920×1200 기준. 시작 배경 이미지 권장 2560×1600
>
> **2. 트랙 A가 만들어 main에 병합한 것 (M1 #1, M3 #2) — B 화면이 붙을 자리**
> - **화면 계약:** 화면 루트는 `WakeUpAizathoth.Game.Main.ScreenBase`(`Control`)를 상속하고 `public override void Enter(string sceneId, RouteMode mode)`를 구현한다. 장면이 끝나면 `Finish(nextSceneId)`를 부른다. `Shell.State`(GameState), `Shell.Router`, `Shell.Confirm(...)`, `Shell.OpenSettings()`를 쓸 수 있다
> - **경로:** `res://Scenes/Story/OpeningCutscene.tscn`(C01·C02), `res://Scenes/InGame/InGame.tscn`(D01~E01). 파일이 생기면 라우터가 `StubScreen` 대신 자동으로 쓴다. InGame은 D01→…→E01 동안 **같은 인스턴스에 `Enter`가 여러 번** 온다
> - **퍼즐 완료 순서:** `Shell.State.ReportPuzzleResult(stageId, metric, value)` → `GetNode<MusicDirector>("/root/MusicDirector").MuteStem(stage.Mute)` → 0.6초 뒤 `Finish(stage.Next)`. 예시: `Game/Debug/StubScreen.cs`. Practice 모드면 라우터가 알아서 타이틀(연습 목록)로 돌린다
> - **음악 편성**은 라우터가 장면 진입 때 적용한다(B가 `ApplyArrangement`를 부르지 않는다). P04 뒤 최종 정적은 `MusicDirector.BeginFinalSilence(3.0)` + 신호 `FinalSilenceFinished`
> - **대사 속도:** `Shell.State.Settings.TextSpeedCps`(초당 글자 수). 설정 변경 신호 `GameState.SettingsChanged`
> - **캐릭터 리그:** 타이틀이 `res://Scenes/Characters/AzathothRig.tscn`을 런타임에 불러와 루트의 `Play(string)`, `HasState(string)`을 **이름으로** 호출한다(`sleep_idle`, `awake_gaze`). 없으면 타이틀 자체 임시 도형을 쓴다
> - **UI 도우미:** `Game/UI/UiKit.cs`(버튼·라벨·패널 모양, `UiKit.Scale = 1.5`)를 써도 된다. 파일 수정이 필요하면 "다른 트랙에 요청"에 적는다
> - **Input Map**(트랙 A 소유, 이미 등록): `advance`=Space, `choice_1~3`=1~3·키패드, `pause`=Esc. Esc는 `Main`이 처리한다(열린 창부터 닫고, 없으면 일시정지). 더 필요한 액션은 요청에 적는다
>
> **3. 테스트 프로젝트(M4-a에서 B가 만드는 `tests/Core.Tests/Core.Tests.csproj`)**
> - `tests/Core.Tests/`에 트랙 A 테스트 파일 3개(`ProgressTests.cs`, `SaveTests.cs`, `ManifestTests.cs`, 테스트 17개)가 **이미 있다**. csproj가 `tests/Core.Tests/*.cs`를 컴파일하면 함께 돈다. A는 xunit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1, xunit.runner.visualstudio 3.1.4로 17/17 통과를 확인했다
> - 네임스페이스 `WakeUpAizathoth.Core.Tests`, 도우미 클래스 `ProgressTestPaths`(저장소 루트 찾기)는 A 것이다. 같은 이름을 만들지 않는다
> - `Core/**/*.cs`를 링크하면 `Core/Progress/`(System.Text.Json 사용)도 함께 컴파일된다
>
> **4. Git·편집기**
> - 원격 `track-b/m4a-story-data`는 아직 커밋이 없어서 트랙 A가 main 최신(D-25·D-26 포함)으로 **앞당겨 두었다**. 로컬에 push 안 한 커밋이 있어 push가 거부되면 `git pull --no-rebase origin track-b/m4a-story-data` 후 다시 push한다
> - `project.godot`은 트랙 A 소유다. B의 에디터가 바꿔 놓았으면 커밋 전에 `git restore project.godot`
> - 트랙 A 파일의 `.uid`는 이미 커밋되어 있다. B 에디터에서 A 파일의 새 `.uid`가 생기면 커밋하지 말고 지운다

- **상태:** M4-a [PR #4](https://github.com/studysnack/wake_up_aizathoth/pull/4) 병합 완료(`b7e145a`). M4-b는 main PR #8까지 동기화·검증 완료 후 사용자 승인으로 PR 생성·병합 진행. M2는 퍼즐 자료 도착까지 보류.
- **마지막 갱신:** 2026-12-19 · Antigravity (Gemini Neon, 트랙 B 인수인계)
- **다음 작업:** A의 미리보기·오디오 수정 후 아래 재현 명령으로 전체 시나리오와 종료 로그를 확인한다. 사용자 지시로 퍼즐 자료 도착 전까지 M2 보류. docs/puzzles/와 reference/puzzles/에 자료 도착 후 Q-18 차이표를 확인하고, M2 연동 후 full_autoplay로 M4 Pass 2~4를 다시 검증한다.
- **완료:**
  - `data/dialogue.json`에 대본 부록 B 154행을 반영했다. 11개 장면에 본문 121개(퍼즐 메모 8개 포함), 선택지 묶음 2개와 옵션 6개를 담았다. 분기 6개는 `branches`, 경로 지시는 `then`으로 표현했다.
  - `Core/Story/DialogueModel.cs`와 `StoryCursor.cs`로 대본 로딩, 진행, 읽은 대사·독백 기록, 선택지 복귀·재선택과 고장 기록 활성화를 구현했다. Godot에서 두 파일의 `.uid`를 생성했다.
  - `tests/Core.Tests/Core.Tests.csproj`는 net10.0에서 `Core/**/*.cs`를 링크한다. SDK 10.0.405 기본 템플릿의 xunit 2.9.3, xunit.runner.visualstudio 3.1.4, Microsoft.NET.Test.Sdk 17.14.1, coverlet.collector 6.0.4를 사용한다.
  - `./scripts/verify.sh` → `[verify] PASS` (exit 0). 보호 579개, JSON 2개, 빌드 경고 0개. `dotnet test tests/Core.Tests/Core.Tests.csproj --list-tests`와 M4 Pass 1의 9개 이름 일치. 계약 3개·진행 6개 통과, 실패 0개, 건너뜀 0개.
  - `.tscn`, `project.godot` 변경 없음. M4-a는 순수 C#·JSON 범위로 `game-run` 미실행.
  - M4-b에 OpeningCutscene·InGame·AzathothRig 씬을 추가했다. 컷신 일시정지·건너뛰기 확인, 대사 표시·기록, 선택지 복귀, 임시 리그 11동작, 침실 변화 미리 보기, 엔딩을 연결했다. 글꼴은 Noto Sans KR(OFL 1.1, Fonts/OFL.txt), 효과음은 임시 WAV 2개다.
  - `./scripts/verify.sh` PASS. 보호 579개, JSON 2개, 빌드 경고 0개, xUnit 28/28(M4-a 9, M3 17, 파형 2). MCP script-build 경고 0개. 새 화면 3개 단독 실행과 `Scenes/Story/StoryViewsTest.tscn` 단독 game-run(60초) 오류·경고 0개.
  - `story_views`는 START → C01 건너뛰기 확인·Esc 취소·재확인 → D01을 검사한다. 다시 C01→C02→D01을 거쳐 음악 버스 복원, 첫 입력 문장 완성·다음 입력 기록, 기록창 입력 차단·Esc, D01·D02 ②→③→① 읽음 개수와 복귀, P01 체크포인트·편성을 검사한다. 테스트에서만 E01로 이동해 정적 중 진행·일시정지 차단(INPUT_BLOCKED 2회), 자동 암전, T1 무음·ending_seen=true를 확인했다. 창 실행 시 `-- --capture-story`로 `user://scenarios/story_views/`에 PNG를 기록한다.
  - 리그의 11개 상태, 테스트용 AnimationPlayer의 다른 클립명 매핑 및 eyes_open 완료 신호→awake_gaze 전환을 확인했다. 실제 리그 도착 시 CharacterRig의 RigPlayer와 AnimationMap을 지정한다. 실제 에셋 검증은 남아 있다.
  - Mac 교차 검증(Godot 4.8 .NET, SDK 10.0.405). `main` 310c934, 트랙 A d6b2d4d, 트랙 B 267fa85에 A의 `Main.cs`·`OverlayPanel.cs`를 조합한 임시 사본에서 각각 `./scripts/verify.sh` PASS, 빌드 경고 0개, xUnit 28/28.
  - 창 실행에서 main과 A 모두 시나리오 5/5 통과. A에서 설정창 배경이 두 번 어두워지는 현상이 해소됐다. 두 버전 모두 종료 시 오디오 4개가 남았다. A+B 사본의 headless 검사는 5/6 통과로 `story_views`는 성공하고 `preview_story`만 C01에서 멈췄다. A 변경은 B 브랜치에 병합하지 않았다.
- **진행 중 / 블로커:** P01~P04에는 스토리용 판정 로직이 없다. 침실 미리 보기는 클리어·기록을 만들지 않는다. 연습 모드는 M3 대체 화면을 유지한다. `full_autoplay`와 P04 해결 직후의 정적 검증, M5-b는 대기 중이다. 이 클론에는 godot-csharp·godot-animation 스킬이 없어 프로젝트 지침을 적용했다.
- **다른 트랙에 요청:** 사용자 지시로 B 소유 파일만 수정했다. 아래 두 변경은 트랙 A에 요청한다.

### 트랙 A 전달 사항 · 2026-12-19

1. **미리보기 테스트 연동** — `track-b/m4b-story-views`에서 `Godot --headless --path . --fixed-fps 60 --quit-after 6600 res://Scenes/Debug/ScenarioRunner.tscn` 실행. 5/6 통과, `preview_story`만 C01에서 멈춘다. `PreviewStoryScenario.Current`는 StubScreen만 인식한다. B가 제공하는 `FullAutoplayStoryViews.RunPreviewFromOpening`은 실제 화면에서 C01→C02→D01→D02→D03→P01과 선택지 복귀·읽음·편성을 검사한다.
   - **B와 통합한 소스**에서 `PreviewStoryScenario.Run`의 `WaitScene("C01")` 성공 직후, 2.5초 대기 **앞**에 아래 분기를 추가한다. 시작 버튼·대본 검사와 기존 StubScreen 경로는 유지한다. B 클래스가 없는 main에는 단독으로 적용하지 않는다. 두 경로를 모두 돌릴 때는 MCP 60초 제한 때문에 위 CLI에서 SCENARIO_DONE까지 확인한다.

   ```csharp
   if (!context.Router.IsStub)
   {
       context.Check(await FullAutoplayStoryViews.RunPreviewFromOpening(context),
           "story screens should reach P01 from the opening");
       return;
   }
   ```

2. **종료 시 4스템 해제** — PR #4 병합 버전에서 `Godot --headless --path . --fixed-fps 60 --quit-after 160 res://Scenes/Main.tscn`으로도 WAV 4개와 ObjectDB 10개 잔류를 재현했다. `MusicDirector._ExitTree`에는 이미 Stop과 Dispose가 있다. 별도 B 진단에서는 Stop 뒤 6프레임 대기로는 잔류했고, 두 번의 실제 믹스를 확인하고 종료하면 Dummy 드라이버에서 3/3 오류·경고가 없었다(133~149 ms).
   - **제안** — MusicDirector에 종료 전용 비동기 정리를 두고, 명시적 게임 종료 및 ScenarioRunner 종료 전에 호출한다. Stop 뒤 아래처럼 프레임을 양보하고, 제한 시간 초과는 로그로 남긴다. _ExitTree는 마지막 정리용으로 유지한다. 강제 종료는 정리 루틴을 거치지 않을 수 있으므로 정상 종료와 구분해 검증한다. 아래는 진단에서 쓴 대기 로직이며 제품 코드에는 미적용이다.

   ```csharp
   _player.Stop();
   double start = Time.GetTicksUsec() / 1e6;
   double lastMix = start;
   int mixes = 0;
   while (mixes < 2 && Time.GetTicksUsec() / 1e6 - start < 1.0)
   {
       await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
       double stamp = Time.GetTicksUsec() / 1e6 - AudioServer.GetTimeSinceLastMix();
       if (stamp <= lastMix + 0.001) continue;
       lastMix = stamp;
       mixes++;
   }
   if (mixes < 2) GD.PushWarning("Audio shutdown timed out");
   ```

- M2 연동 시 PracticeAfterEndingScenario의 StubScreen 의존도 조정이 필요하다. 제작진에 Noto Sans KR(OFL 1.1) 표기를 부탁한다.
- **문서 변경 제안:** —
- **트랙 결정 (D-B..):**
  - **D-B06** 스토리·인게임 화면(배경·테이블·이미지·UI 전부)을 트랙 A `UiKit.Dark` / `StubScreen` 디자인과 사용자 분리 배경으로 전면 교체(사용자 요청 2026-12-19, `track-b/m4b-ui-unify`): (1) `OpeningCutscene`+`DialoguePanel` 컷신 모드 = A의 순수 검은 화면 + 위쪽 중앙 회색 연출 지시 + 중앙 44px 독백 + 하단 힌트 + 오른쪽 위 단일 반투명 띠(`일시정지`/`건너뛰기`, 보라색 `FilmBackdrop` 제거). (2) `BedroomStage` = 보라색 우주·도형 책장·원형 악기 아이콘 4개 제거, 사용자 분리 에셋 레이어 적용 — 1) 책장 방 배경 `Art/Final/Backgrounds/bedroom_bg.jpg`(1280×800), 2) 0.5배속 Rigby2D 아이자토스(`Position=(1225,965), Scale=(2.36,2.36)` — 사용자 시안 일치), 3) 캐릭터 위 레이어 앞쪽 나무 테이블 `Art/Final/Backgrounds/bedroom_desk.jpg`(1280×207 → 1920×311, `y=889~1200`), 4) 퍼즐 시 `0.38` 어둡게 덮기. 원본은 `Art/Incoming/2026-12-19_bedroom_bg/` 보존. (3) `EndingSequence` = 보라색 도형 `FilmBackdrop` 제거, `E01.012` 순수 검은 암전만 표시. (4) `DialoguePanel`·`ChoiceList`·`HistoryPanel`·`InGame`·`StoryPlayer` = A의 대사창(`40,892/1840×284`, 빨간 `▼`, 자동 문구 제거), 단일 반투명 상단 띠(상자 없는 `26px` 버튼), 중앙 선택지, `UiKit.Dark` 대화 기록·건너뛰기 확인창·한글 퍼즐 제목 카드로 100% 통일. 기존 공개 API·테스트 계약 유지
  - **D-B05** Rigby2D 리깅 캐릭터(`aizas.zip`) 수령 및 `addons/rigby2d` 설치(사용자 승인 2026-12-19, `track-b/m4b-rigby-aiza`): 공식 `jaisurya-dev-art/rigby2d` `v0.6.2`(MIT/Apache-2.0, SHA-256 일치)에서 macOS Universal(`librigby_godot.dylib`) + Windows x64(`rigby_godot.dll`)를 `addons/rigby2d/`에 설치하고 사용자 승인으로 `./scripts/verify.sh --init-baseline` 갱신(587항목). 원본 `Art/Incoming/2026-12-19_aizas/aizas.zip` 보존, 게임용 `Art/Final/Characters/Azathoth/`에 `aiza.skel`(7.7KB)·`aiza.atlas`(1.0KB)·`aiza.png`(4096×4096, 2.2MB) 이름 유지 배치. `AzathothRig.tscn`에 `RigbySkeleton2D`(`Position=(-40,360)`, `Scale=(0.3,0.3)`, `speed=0.5`) 연결, `CharacterRig.cs`에서 GDExtension 동적 호출(`play`/`get_animation_names`/`animation_completed`)로 11개 상태 매핑(`animation`=눈 감음 2초 / `animation2`=눈 뜸 2초, 0.5배속 재생). 기존 `AnimationPlayer` 매핑·플레이스홀더 폴백 유지
  - **D-B01** Q-01·Q-02 기본값을 적용했다. D01.001~014는 자동 진행하고 CH1에서 멈춘다. C02.001의 `music:silence`는 음악만 끄고, C02.004의 `music:arrangement`에서 bell 네 음으로 시작하는 전체 편성을 적용한다.
  - **D-B04** 실제 Godot AnimationPlayer를 지정한 경우에만 AnimationMap에서 재생할 클립을 찾고 완료 신호는 게임 상태 이름으로 전달한다. 미지정 시 기존 도형 리그를 쓴다.
  - **D-B03** M2 자료 도착 전에는 P01에서 실제 퍼즐 진행을 멈춘다. 침실 변화 미리 보기에는 정답·기록 저장·다음 퍼즐 이동이 없다. 테스트 전용 story_views의 P01→E01 직접 이동은 full_autoplay 결과로 세지 않는다.
  - **D-B02** D03.025를 넘기면 고장 기록을 열 수 있다. D03.026의 `rig:turn_over`는 자동 연출이며 완료 후 P01로 넘긴다. 퍼즐 메모는 대화로 진행하지 않는다. T1.001은 `ending` 모드의 마지막 지시로 보존했다.

---

> 아래 §1~§5, §7은 **공통 기록**이다. 트랙 에이전트는 §7 세션 로그에 줄을 추가하는 것만 할 수 있다. 나머지는 사용자 요청이 있을 때 `main`에서만 고친다.

---

## 1. 현재 프로젝트 상태 요약

- 게임 코드(`.cs`), 씬(`.tscn`), 에셋, 테스트는 **아직 없다**. 게임 쪽 Godot 리소스는 `res://icon.svg`뿐이다(addons 제외).
- 이번 세션에서 만든 파일(문서와 검증 스크립트만):

| 파일 | 내용 |
|---|---|
| `AGENTS.md` | 공용 규칙, 소유권 분리, 보호 구역, 게이트 |
| `CLAUDE.md` | AGENTS.md를 가리키는 3줄 포인터 |
| `ARCHITECTURE.md` | 구조, 계약, 코어·테스트 분리, 스킬 매핑 |
| `docs/HANDOFF.md` | 이 문서 |
| `docs/MILESTONES.md` | M1~M5 정본 |
| `docs/spec_v0.2.md` | 기획서 원문 바이트 보존 |
| `docs/script_v0.4.md` | 대본 원문 바이트 보존 + 부록 A 장면 ID, 부록 B 줄 ID 154행 |
| `scripts/verify.sh` | 검증 게이트 |
| `scripts/protected.sha256` | 보호 구역 기준선 579항목 |

## 2. 완료된 환경 점검 (2026-12-19, 읽기 전용)

| 항목 | 결과 |
|---|---|
| 폴더 구조 | `addons/godot_mcp`(cs 276·uid 276·png 18·import 18·json 2·cfg 1·md 1), `project.godot`, `wake_up_aizathoth.csproj`, `.sln`, `wake_up_aizathoth.csproj.old`(구 백업. 현재 csproj와 비교하면 Android `TargetFramework` 조건 줄 1개만 다름, 손대지 않음), `.mcp.json`, `.agents/mcp_config.json`, `.codex/config.toml`, `.claude/settings.local.json`, `.editorconfig`(utf-8), `.gitattributes`(eol=lf), `.gitignore`(`.godot/`, `/android/`) |
| `.csproj` | `Godot.NET.Sdk/4.8.0`, `net10.0`, `EnableDynamicLoading`, MCP NuGet 6개(`com.IvanMurzak.McpPlugin` 9.1.1, `.McpPlugin.Rql` 9.1.1, `.Rql` 0.6.1, `.CodeExec` 0.5.1, `.CodeExec.Roslyn` 0.5.1, `Microsoft.CodeAnalysis.CSharp` 4.12.0) + `extensions.catalog.json` EmbeddedResource |
| `.sln` | 프로젝트 1개, 구성 Debug / ExportDebug / ExportRelease |
| .NET SDK | 10.0.405, 11.0.101 설치. **기본값은 11.0.101**(`global.json` 없음) → Q-11 |
| `dotnet build` | **성공, 경고 0, 오류 0** (약 2초) |
| Godot | `/Applications/Godot_mono.app` 4.8. CLI는 PATH에 없음 |
| Git | 점검 당시에는 저장소가 아니었다. 이후 사용자 요청으로 초기화하고 push했다 → D-17 |
| `project.godot` | 메인 씬 없음, viewport 1152×648(기본값), stretch `canvas_items`/`expand`, MCP 플러그인 켜짐, 3D 물리 Jolt(2D 게임이라 무관) |
| Input Map | 사용자 정의 액션 **0개** (내장 `ui_*`만 있음) |
| Autoload | 0개 |
| MCP `ai-game-developer` | **정상.** `rql-query` 1회(읽기 문장 8개): 이름 `wake_up_aizathoth`, mainScene null, features `["4.8","C#","Forward Plus"]`, 재생 중 아님, 편집 중인 씬 없음(빈 unsaved 탭 1개), 사용자 Input 0, Autoload 0, addons 밖 파일 `res://icon.svg` 1개, 콘솔 에러 0 |
| 설치된 스킬 | `.claude/skills` 33개 = awesome-gamedev 11개 + Godot MCP 22개. `.agents/skills` 11개. 원본 라우터 `game-common/router`는 미설치(읽기 참고만, ARCHITECTURE §8로 대체) |
| `verify.sh` | `[verify] PASS`, exit 0. 음성 테스트: 보호 구역 변경 → exit 1, Core에 Godot 참조 → exit 2, 빌드 실패 → exit 4(마지막 30줄 출력) 확인. 음성 테스트는 기준선 사본과 scratchpad의 가짜 프로젝트로만 했고, 기준선은 원본과 동일하게 복구했다. |

## 3. 확정된 결정 사항 (결정 로그 — 지우지 말고 "대체됨"으로 표시)

| ID | 결정 | 근거 / 상태 |
|---|---|---|
| D-01 | Godot 4.8 .NET, C# / .NET 10, 순수 2D 퍼즐, 1280×720, `public partial class`, PascalCase, Unity API 금지 (**해상도 부분 대체됨: D-26**) | 사용자 지시 2026-12-19 · 확정 |
| D-02 | 기준 문서 우선순위: 대본 v0.6(`v0.4` 원문 + D-28 아이자토스 + `spec_v1.0` §5.1·§6.2, D-29) > 기획서 v1.0(`v0.2` 원문 보존, D-29) > 이 결정 로그 (단, D-25~D-28 고정값 우선) | 기획서 §2 · 확정 |
| D-03 | 장면 ID 12개(`story_order` 불변), 줄 ID는 `docs/script_v0.6.md` 부록 B(181행: 기존 154행 + `P01~P04.OUTRO` 27행; `v0.4` 보존, 코드/JSON 반영은 차기 플랜) | 확정 |
| D-04 | 폴더·네임스페이스는 ARCHITECTURE §2. `Core/`는 순수 C#. 테스트 프로젝트는 `tests/Core.Tests`(sln 제외). Godot csproj에는 M2에서 `Compile Remove="tests/**;tools/**"` 추가 | 확정 |
| D-05 | 기획서 §5 검증판 4종을 사전 분석(프로젝트 밖 임시 스크립트): **모두 문서 주장과 일치** — P01 유일해 8,2,6,0 / 8 다음 6은 동률 · P03 유일해 (2,4) 북향 · P04 유일해 w3→6, w5→15, w4→18 | 2026-12-19 · 확정 |
| D-06 | P01 기본값: 경로를 막는 것은 벽뿐이다(다른 종지기는 막지 않음). 검증판 결과는 두 해석에서 같다. | 기본값 · Q-07 확인 대기 |
| D-07 | P02 해석: 인형 X의 조명에 밖에서 들어서면 '나'의 가면과 X의 가면을 교환한다. 기획서 예시(빨강→파랑→빨강 = 3회 일치)를 재현한다. | 기본값 · Q-06 확인 대기 |
| D-08 | P03: 판 밖은 바닥(석상 없음)으로 처리한다. | 기획서 §5 · 확정 |
| D-09 | 저장은 `user://progress.json` / `records.json` / `settings.json` 3파일로 분리하고 원자적으로 쓴다. Practice 모드는 progress를 쓰지 않는다. | ARCHITECTURE §5.3 · 확정 |
| D-10 | `verify.sh` 범위(ARCHITECTURE §9)와 보호 기준선 `scripts/protected.sha256` 최초 생성(579항목). 이후 재생성은 사용자 승인 필요 | 사용자 지시(이번 턴 verify.sh 작성) · 확정 |
| D-11 | 데스크톱 전용. Godot 4 C#은 웹 내보내기 불가(`godot-csharp` 스킬) → 기획서 §4.2의 "웹이면 종료 버튼 숨김" 분기는 적용하지 않는다. | 기본값 · Q-10 확인 대기 |
| D-12 | 스트레치 `canvas_items` + aspect `keep`(16:9 고정, 레터박스) (**비율 대체됨: D-26 → 16:10**) | 기본값 |
| D-13 | C01의 "교대음이 울리고"는 SFX(`shift_chime`)로 처리한다. C01 편성 `[0,0,0,1]`은 유지한다. | 기본값 |
| D-14 | P04 성공 → 기타(`piano.wav`) 유지한 채 `P04.OUTRO` 진행 → 마지막 대사 완료 후 기타 0.6초 감쇠·`Stop()` → 숨소리 → 3초 전면 정적(`P04.OUTRO` 마지막 지문과 `E01.001` 동일 이벤트, 중복 금지) → E01 대사(`……조용하구나.` 1회 출력, 클릭) → 암전 3초 → T1 (`spec_v1.0.md` §5.1·§6.3·§7.4 반영, D-29로 개정) | 확정 |
| D-15 | 독백(`monologue`)은 이름표 없는 자막형으로 표시한다. | 기본값 |
| D-16 | 수정 소유권: `.cs`·JSON·문서는 파일 도구, `.tscn`·노드·인스펙터·project 설정·임포트·`.tres`는 MCP `rql-mutate`, 실행은 `game-run`, 화면은 `screenshot-*` | 사용자 지시 · 확정 |
| D-17 | Git: `main` 브랜치, 원격 `origin` = `https://github.com/studysnack/wake_up_aizathoth.git`(PUBLIC). 첫 커밋 = Pre-production 문서 + 기존 프로젝트 파일. skillshare 동기화 스킬과 `.claude/settings.local.json`은 `.git/info/exclude`로 제외(AGENTS.md §9) | 사용자 요청 2026-12-19 · 확정 (Q-13 해결) |
| D-18 | 2트랙 분업: 트랙은 현재 브랜치의 접두어(`track-a/`, `track-b/`)로 식별한다. 각 트랙은 자기 브랜치에만 push하고 PR을 만들며, `main` 병합은 사용자가 한다. 단계 게이트(두 PR 병합 + 승인), 파일 소유권(MILESTONES §트랙 배치), `.uid` 규칙(AGENTS.md §10.5) | 사용자 요청 2026-12-19 · 확정 |
| D-19 | 화면(물리 씬) 3개 = 메인 페이지(T0·T1) / 초반 스토리 컷신(C01·C02) / 인게임(D01~D03·P01~P04·E01). 장면 ID 12개는 논리 단위로 유지한다. 3개는 최소 단위이고 필요하면 더 나눠도 된다. 화면은 `IScreen` 계약으로 연결한다(ARCHITECTURE §1, §2) | 사용자 구상·허용 2026-12-19 · 확정(세부 묶음은 Q-17) |
| D-20 | 외부 에셋(시작 배경 이미지, 리깅 캐릭터) 수령 계획: 원본은 `Art/Incoming/`(사용자, 수정 금지), 게임용은 고정 경로(`Art/Final/...`)에 둔다. 화면은 런타임 경로 로드로 불러오고 없으면 플레이스홀더를 쓴다. 리그는 `CharacterRig` 래퍼 + 상태 11개(ARCHITECTURE §10) | 사용자 예고 2026-12-19 · 확정 |
| D-21 | 퍼즐 설명·참고 구현 파일(사용자 제공 예정)은 `docs/puzzles/`, `reference/puzzles/`에 둔다(`.gdignore`, `Compile Remove="reference/**"`로 빌드 제외, 깨진 `.cs` 넣고 빌드 성공 확인). M2는 이 파일 도착 + Q-18 확정 후 시작한다. 그래서 트랙 B의 1단계는 M4-a로 바꿨다. 같은 세팅에서 csproj `Compile Remove="tests/**;tools/**;reference/**"`와 `.gitignore`(tests bin/obj)를 미리 반영했다(`verify.sh`의 "M2에서 생성" 문구는 옛 계획 기준이고, 실제로는 M4-a가 테스트 프로젝트를 만든다) | 사용자 예고 2026-12-19 · 확정 |
| D-22 | 게임 스크립트(Godot 계층) 루트는 `Game/`이다(`Scripts/Game/` 대체). macOS APFS는 대소문자를 구분하지 않아 `Scripts/`가 보호 구역 `scripts/`와 같은 폴더가 되고, Godot이 대소문자 불일치 경고와 "does not inherit from 'Node'" 에러를 낸다. 네임스페이스(`WakeUpAizathoth.Game.*`)는 그대로. 트랙 A 결정 D-A01을 공통 결정으로 승격 | 2026-12-19 · 사용자 위임 |
| D-23 | 음악 재생 위치처럼 **실제 오디오 믹싱이 필요한 검사**는 headless `game-run`이 아니라 실제 오디오 드라이버 실행(별도 창 CLI `--quit-after`, 또는 에디터 `PlayScene` + `gameLog`)으로 확인한다. headless는 Dummy 드라이버라 위치가 0에 머문다. M1 조건 4 문구를 이에 맞게 수정 | 2026-12-19 · 사용자 위임 |
| D-24 | 사용자가 트랙 A PR 병합을 에이전트에게 위임했고, 트랙 B 1단계 PR 병합 전에 트랙 A의 2단계(M3) 착수를 지시했다. M3 가운데 `tests/Core.Tests/{Progress,Save,Manifest}*`는 테스트 프로젝트(트랙 B M4-a 소유)가 main에 병합된 뒤에 추가·실행한다 | 2026-12-19 · 사용자 지시 |
| D-25 | **대사 음성 없음.** 대사·독백을 소리로 읽어 주지 않는다(성우·TTS·낭독 없음, 텍스트 전용). 음성 파일, `Voice` 버스, 음성 음량 설정, 립싱크를 만들지 않는다. 연기 지시는 화면 연출·리그 큐의 근거로만 쓴다. 반영: AGENTS.md §1, ARCHITECTURE §5.2. 영향: 트랙 B M4(StoryPlayer·DialoguePanel·CharacterRig) | 2026-12-19 · 사용자 지시 |
| D-26 | **화면 16:10, 기준 해상도 1920×1200**(FHD 이상). 기획서 §2의 1280×720(16:9)과 D-01·D-12의 해당 부분을 대체한다. 스트레치는 `canvas_items` + `keep` 유지(다른 비율은 레터박스). 화면 배치 좌표는 1920×1200 기준. 시작 배경 이미지 규격: 16:10, 최소 1920×1200, 권장 2560×1600. `project.godot` 변경은 트랙 A가 M3에서 MCP로 한다(main에는 M3 PR로 반영). 트랙 B의 화면(OpeningCutscene, InGame, 퍼즐 뷰)도 이 기준으로 배치한다 | 2026-12-19 · 사용자 지시 |
| D-27 | **게임 제목 = wake up aizathoth**(폴더 이름 `wake_up_aizathoth`에서 `_`를 공백으로 바꾼 것, **제목에 `_` 금지**). 플레이어가 보는 곳(타이틀 화면, 제작진, `project.godot`의 `config/name` = 창 제목·앱 이름, 내보내기 제품 이름)에 이 제목을 쓴다. 폴더·파일 이름·코드 식별자·저장 폴더(`custom_user_dir_name`)는 `wake_up_aizathoth`를 유지한다. 기획서·대본 원문에 있는 「신이 잠든 사이」는 옛 가제로 보고 게임 화면·새 문서에 쓰지 않는다(원문 파일은 수정 금지라 그대로 둔다). 트랙 B 화면에 제목을 표시할 일이 있으면 이 값을 쓴다 | 2026-12-19 · 사용자 지시 |
| D-28 | **캐릭터 이름 = 아이자토스**(옛 표기 「아자토스」 대체). 원문 보존 규칙(AGENTS §2.5)에 따라 `docs/spec_v0.2.md`·`docs/script_v0.4.md`는 그대로 보존하고, 이름을 반영한 새 버전 `docs/spec_v0.3.md`·`docs/script_v0.5.md`를 생성했다. 인게임 대사·화자 표기(`data/dialogue.json`), `HistoryPanel`, `ScriptLines`, `BedroomStage`, `DialogueContractTests`, `AGENTS.md`, `ARCHITECTURE.md`, `docs/MILESTONES.md`, `docs/HANDOFF.md`를 모두 `아이자토스`로 통일했다. 코드·파일 내부 식별자(`azathoth`, `AzathothRig`)는 D-27과 동일하게 유지한다 | 2026-12-19 · 사용자 지시 |
| D-29 | **최종 게임 기획서 v1.0 (`game_design_final_v1.0.md`) 반영:** (1) 네 악기 최종 표시명 확정 — `0: bell.wav`(태엽 종시계, P01), `1: box.wav`(회전식 오르골, P02), `2: organ.wav`(오카리나, P03), `3: piano.wav`(클래식 기타, P04). 리소스 파일명·인덱스·루프 길이(80초)는 그대로 호환 유지. (2) `§5.1` 본편 퍼즐 성공 후 침실 대화 4장면(`P01.OUTRO`~`P04.OUTRO`) 추가 및 `§7.4` 전환 계약(별도 장면 ID·저장 스키마 추가 없음, 성공 시 다음 장면 체크포인트 저장·OUTRO 도중 종료 시 다음 장면 복귀, 재도전 모드 OUTRO 생략). (3) 본편 P04는 `P04.OUTRO` 마지막 대사 완료까지 기타를 유지한 뒤 마지막 지문에서 감쇠·`Stop()`·숨소리·3초 정적(`E01.001`과 동일 이벤트, 중복 실행 금지; `……조용하구나.`는 E01 첫 대사로 1회만 출력). (4) `§6.2` 악기 지문(`C01.001`, `C02.004`, `P03.BREAK`, `P04.BREAK`, `E01.001`) 반영. `docs/spec_v1.0.md`·`docs/script_v0.6.md` 신규 생성(원문 `v0.2`·`v0.4` 및 현행 테스트 기준 `v0.5` 보존), `AGENTS.md`·`CLAUDE.md`·`ARCHITECTURE.md`·`docs/MILESTONES.md`·`docs/HANDOFF.md` 갱신. D-25~D-28 고정값(1920×1200, `wake up aizathoth`, `아이자토스`, 대사 음성 없음)은 그대로 유지. `data/dialogue.json`과 C# 코드 반영은 차기 플랜에서 수행 | 2026-12-19 · 사용자 지시 |
| D-30 | **퍼즐 4종(HTML 참고 구현) 이식·리스킨 확정 조건 & 아트 대기:** 사용자 제공 4개 HTML(`/Users/studysnack/Desktop/{야!,앗!,어디게,자벌레}.html`) 분석 완료, 아트 준비 후 작업 재개 예정. 확정 사항: (1) **Q1 규칙(Q-18 확정):** HTML 핵심 규칙 채택 — P01 최단거리 BFS·영역보기·호버경로·막다른길 / P02 최소 스침 우선 + 기획서 §5 중간 전원 일치 즉시 정지 / P03 원근 부채꼴(`[-f,+f]`, 20-ray 각도 가림 `HW=0.28`, 상아·진홍 2색, 오답 비교 사진, 판 90° 돌리기, 2단계 힌트, 지옥 모드 좌우반전 포함) / P04 도달 가능 영역 최단경로 이동·새 폭 이동 시 접기 횟수 +1·120판 `BANK` 내장. (2) **Q2 난이도:** 4개 퍼즐 모두 **`어려움`** 수준 고정 — P01 `5×5` 3종지기·벽8·par 7~9 / P02 `6×6` 나+인형4·벽12·par 8~10 / P03 `7×7` 15석상·lo 4·5승/3패 / P04 `48박` 폭 4~10·최소 4회(`BANK[2]`). (3) **Q3 공간:** 좌측 확장 `1100×960`(`x=48..1148, y=204..1164`), `WaveformHud` 높이 `192→160` 슬림화, 오른쪽 아이자토스 얼굴 노출 유지. (4) **Q4 조작·매뉴얼:** 하단 `되돌리기·처음부터·힌트`(P03은 `판 돌리기·힌트`), 우상단 `고장 기록` 단말기는 1차 기본 글 규칙만 정리하고 실제 시연 화면 완성 후 캡처 이미지 중심 매뉴얼로 보강. (5) 아트 요구 명세서 루트 `ART_REQUESTS.md` 작성(핵심 27장 + 보조 6장, `res://Art/Final/Puzzles/` 고정 슬롯). (6) 별도 지시 전까지 `main` 단일 브랜치 작업 유지 | 2026-12-19 · 사용자 지시 (아트 도착 대기) |
| D-31 | **퍼즐 이식 확정(사용자 답변 2026-12-19):** (1) **P04는 `자벌레.html` 규칙**(접은 모양 안 자유 이동, 새 폭으로 움직일 때만 접기 1회). 기획서 §5 검증판(18박)은 이 규칙에서 폭 4·5·6 중 하나로 1회에 풀리므로, 테스트는 원래 규칙(한 칸=1회)의 유일 3회 주장과 채택 규칙의 1회를 둘 다 검증한다. 본편 판은 `BANK[2]` 30판(전부 최소 4회 테스트). 펼친 상태(폭 0)는 관찰 전용. (2) **판은 들어갈 때마다 새로 생성**(P01·P02·P03 생성기, P04는 BANK 무작위). P03 실패 후 재도전은 새 판·0승 0실수. (3) **아트 없음:** 모든 그림은 코드 벡터 드로잉(앤티크 팔레트 + 문양). `ART_REQUESTS.md` 슬롯은 쓰지 않는다. (4) **고장 기록 = 규칙 글**(에이전트 작성). (5) **시연용 정답 출력:** 디버그 빌드(`OS.IsDebugBuild()`, 에디터 실행 포함)에서만 퍼즐 생성 시 `PUZZLE_ANSWER` 접두어로 터미널에 정답 전체를 찍는다. Release 내보내기에서는 찍지 않는다. (6) 퍼즐 판 영역은 파형 HUD와 겹치지 않게 `x=48..1148, y=240..1164`(Main.tscn 미수정). (7) `.codex/config.toml` 변경(Codex MCP 주소) 유지 + `verify.sh --init-baseline` 기준선 재생성 승인. (8) 크레딧: 팀 `Don`t sleep`, 제작 송윤지(ihojin) 아트 · 최승한(studysnack) 개발 · 안제하(sugarbird11) 개발(글자 길이순), 음악 안제하, 미술 송윤지 | 2026-12-19 · 사용자 지시 |
| D-35 | **창 모양에 따라 자동으로 맞추는 화면**(D-26·D-A17의 "다른 화면비는 지원하지 않음"을 대체). 비율 설정은 두지 않는다. 기준 1920×1200은 항상 다 보이고, 창이 넓으면 폭이(16:9 = 약 2133), 길면 높이가 늘어난다. 배경·암전은 화면 전체, 캐릭터·대사·퍼즐·메뉴는 가운데 1920×1200, 오른쪽 위 띠는 화면 모서리에 둔다. 4:3 ~ 21:9(2.4)를 벗어난 창만 레터박스. 처음 뜨는 창과 전체 화면 해제 때의 창은 모니터가 16:9 이상이면 16:9, 아니면 16:10. 화질을 바꾸면 사용자가 만든 창 모양을 유지한다 | 2026-12-21 · 사용자 지시 |

## 4. 잔여 확인 사항 (사용자 답변 필요. 답이 오기 전에는 "기본값"으로 진행)

**기획서 × 대본**

| ID | 질문 | 기본값 (답이 없을 때) | 영향 |
|---|---|---|---|
| Q-01 | 대본 머리 지시는 "D01에서 대화가 시작되며 첫 선택지가 뜨면 진행권을 넘긴다"(= 선택지 전까지 자동), 기획서 §4.2는 D01~D03을 클릭·Space로 진행한다. D01의 첫 14줄(`D01.001~014`)은 자동인가? | 대본 우선: `D01.001~014`는 자동 진행(클릭으로 빨리 넘기기 허용), `D01.CH1`부터 클릭 진행 | M4 |
| Q-02 | C02 편성: 기획서는 진입 시 `[1,1,1,1]`이다. 대본은 C02.004에서 "교대음과 같은 네 음 … 그 뒤로도 선율이 이어진다"이다. 자장가가 C02 시작부터 나오는가, C02.004부터 나오는가? | C02.001~003은 무음(기계음 SFX만), C02.004 큐에서 bell 네 음 → `[1,1,1,1]` | M1 매니페스트, M4 |
| Q-03 | 진행 중(악기 일부 정지)에 타이틀로 돌아가면 T0 음악은 `[1,1,1,1]`(잠든 신 그대로)인가, 진행 상태 반영인가? | 기획서 §6 그대로 T0 = `[1,1,1,1]`. 이어하기 시 장면 편성 적용 | M3 |
| Q-04 | 엔딩을 본 뒤 "게임 시작"으로 새 회차를 시작하면 C01부터 음악이 다시 나오는가? 타이틀은 계속 T1인가? | 새 회차는 장면 편성대로 음악 재생. 타이틀은 `ending_seen`이면 항상 T1(무음) | M3 |
| Q-05 | 실제 게임에 쓰는 판이 §5 검증판과 같은가? P03은 5문제가 필요한데 검증판은 1개다. | P01·P04는 검증판을 그대로 사용. P03은 같은 5×5 판에서 눈 위치·방향 5개(첫 문제 = 검증판 정답, 나머지 4개는 유일해 검증기로 선정) | M2 |
| Q-06 | P02 실제 판(격자 크기, 벽, 조명 영역, 인형 초기 위치)이 기획서에 없다. D-07 교환 해석이 맞는가? | M2는 예시 테스트 + "placeholder" 임시 판으로 진행하고, 실제 판은 요청 | M2 |
| Q-07 | P01에서 다른 종지기가 경로를 막는가? | 막지 않음(D-06) | M2 |
| Q-08 | 퍼즐이 아닌 장면의 편성을 `game_manifest.json`에 `scene_music` 키로 **추가**해도 되는가? (§7.2 기존 키 불변) | 승인 전에는 `ArrangementRules` 상수로 둔다 | M1, M3 |
| Q-15 | 리깅 캐릭터의 **형식**(Godot `Skeleton2D` 씬 / Spine / Live2D / DragonBones / 기타)과 **대상 인물**(아이자토스만? 주인공도?)과 애니메이션 목록 | 형식을 모르는 동안은 `CharacterRig` 래퍼 + 플레이스홀더. Spine·Live2D는 엔진 바이너리·확장 추가가 필요하므로 도착 시 사용자 승인 | M4-b, 메인 페이지 |
| Q-16 | 시작 배경 이미지에 아이자토스·악기가 **그려져 있는가**(그렇다면 T1 눈 뜬 버전도 필요), 해상도, 메뉴를 둘 쪽(좌/우) | 배경에는 인물이 없고, 캐릭터는 리그로 위에 얹는다. 메뉴는 왼쪽 | M3 Title |
| Q-17 | D01~D03 대화와 E01 엔딩을 "인게임" 화면 안에서 진행해도 되는가? (초반 컷신 = C01·C02만) | 그렇게 진행(D-19) | M3, M4-b |
| Q-18 | 제공될 퍼즐 설명 파일이 기획서 §5(퍼즐 4종·검증판)를 **대체**하는가, **보완**하는가? 퍼즐 개수·순서·악기 대응이 바뀌는가? | 도착하면 차이표를 작성하고 답을 받을 때까지 M2 보류 | M2, 매니페스트 |
| Q-09 | 기획서 §7.3 M3 기준 "P03 도중 종료 후 복귀 시 오카리나·기타 재생, P03 해결 후 P04에서는 기타만 재생" (`[0,0,1,1]` / `[0,0,0,1]`) — **`spec_v1.0.md` §7.3으로 확정됨** | 확정 | M3 |

**기술·환경**

| ID | 질문 | 기본값 |
|---|---|---|
| Q-10 | 내보내기 대상: macOS + Windows? | macOS + Windows (웹 제외) |
| Q-11 | `global.json`으로 .NET SDK 10.0.405를 고정할까? (현재 기본 SDK는 11.0.101이고 빌드는 정상) | 고정하지 않음. 문제가 생기면 제안 |
| Q-12 | 한글 글꼴: Godot 기본 글꼴은 한글이 없어 시스템 폴백에 의존한다. 번들 글꼴(예: Noto Sans KR, OFL)을 써도 되는가? | M4에서 OFL 글꼴 1종 추가, 라이선스 문서 포함 |
| ~~Q-13~~ | ~~`git init`과 첫 커밋 시점~~ → **해결:** 2026-12-19 초기화, 커밋, push (D-17) | — |
| Q-14 | 오디오와 대사 관련 스킬(`godot__godot-audio`, `game-common__dialogue-systems`)이 미설치다. M1·M4 전에 프로젝트 include에 추가할까? (skillshare 설정 변경과 동기화는 사용자 승인 필요) | 추가하지 않고 Godot 클래스 레퍼런스 기준으로 진행 |

## 5. 검증 명령어

```bash
./scripts/verify.sh                       # 공용 게이트 (exit 0 = PASS)
dotnet build wake_up_aizathoth.csproj --nologo -v minimal
dotnet test tests/Core.Tests/Core.Tests.csproj --nologo -v minimal          # M2 이후
dotnet test tests/Core.Tests/Core.Tests.csproj --list-tests                 # M2 필수 테스트 이름 확인
python3 -I tools/gen_placeholder_stems.py --check                           # M1 이후
```
MCP: `ping` → `script-build` → `game-run`(scene, seconds) → `rql-query`(`autoloads`, `settings`, `inputActions`, `console | where logType == "Error" | count`).

## 6. 1단계 다음 작업 (정본: `docs/MILESTONES.md`. 충돌 시 정본 우선)

### 트랙 B 다음 작업: M4-a (`track-b/m4a-story-data`)

- **시작 조건:** 사용자의 1단계 승인, `verify.sh` PASS. Godot 에디터와 MCP는 필요 없다(순수 C#과 JSON만 다룬다).
- **열 스킬:** `godot-csharp`(C# 규약), `game-ui-ux`(대화·선택지 흐름 판단용, 필요할 때)
- **입력:** `docs/script_v0.4.md` 원문 + 부록 A·B, ARCHITECTURE §5.2(dialogue.json 스키마), §6.1(테스트 프로젝트), §10.3(리그 상태 목록 → `rig:*` 큐), MILESTONES §M4의 Pass 1
- **산출물:**
  - `tests/Core.Tests/Core.Tests.csproj`: xUnit, `net10.0`, `Core/**/*.cs` 링크. `tests/.gdignore`는 이미 있다
  - `Core/Story/*`: `DialogueModel`, `StoryCursor`
  - `data/dialogue.json`: 부록 B 154행에서 구조 행과 `flow` 행을 뺀 전부
  - 테스트 9개: `Dialogue_Contract_*` 3개, `Story_*` 6개
- **Pass:**
  1. `verify.sh` 5단계까지 PASS
  2. `dotnet test --list-tests`에 MILESTONES §M4 Pass 1의 테스트 이름 9개가 모두 있다
  3. Godot 파일(`.tscn`, `project.godot`)을 바꾸지 않았다
- **Q-01·Q-02 기본값:** 그대로 진행한다. D01 자동 구간은 `scenes[].entries`의 `"auto": true`, C02 편성은 `cue`로 표시한다.
- **끝나면:** 트랙 표의 B 행과 트랙 B 절을 "M4-a 완료 — PR #n 병합 대기"로 바꾸고, §7 세션 로그에 줄을 추가한다. 그다음 `track-b/m4a-story-data`를 push하고 PR을 만든 뒤 멈춘다(AGENTS.md §10.4).
- **다음 단계 안내:** 2단계에서 B는 퍼즐 파일 도착 여부에 따라 M2 또는 M4-b를 한다(MILESTONES §트랙 배치).

### 트랙 A 다음 작업: M1 (`track-a/m1-audio`)

- **시작 조건:** 사용자가 1단계를 승인하고, MCP `ping`이 성공하고, `verify.sh`가 PASS일 것. Q-02와 Q-08에 답이 있으면 매니페스트에 반영한다.
- **열 스킬:** `godot-csharp`, `godot-nodes-scenes` (+ `godot-signals-groups`, `godot-animation`, `godot-ui-control`)
- **입력:** 기획서 §6, §7.2. ARCHITECTURE §4, §5.1, §7
- **산출물:**
  - `tools/.gdignore`, `tools/gen_placeholder_stems.py`(22,050 Hz, 모노, 16비트, 1,764,000 샘플, 72 BPM D minor 24마디)
  - `Audio/Stems/{bell,box,organ,piano}.wav`(루프 Forward)
  - `default_bus_layout.tres`(Master ← Music, SFX)
  - `data/game_manifest.json`(§7.2 원문)
  - `Game/Autoload/MusicDirector.cs`(+ Autoload 등록)
  - `Game/UI/WaveformHud.cs` + `Scenes/UI/WaveformHud.tscn`
  - `Game/Debug/MusicTestBench.cs` + `Scenes/Debug/MusicTestBench.tscn`
  - viewport 1280×720, aspect keep
- **Pass (모두 충족):**
  1. `verify.sh` PASS
  2. `gen_placeholder_stems.py --check` → `STEMS_OK frames=1764000 rate=22050 count=4`
  3. `game-run` MusicTestBench 12초 → `active=4 → 3 → DUPLICATE_IGNORED stem=0 → 2 → 1 → 0` 순서, `MUSIC_SELFTEST_DONE sequence=4,3,2,1,0 restarts=0 final_db=-80`
  4. `MUSIC_POS` 단조 증가, 에러 0·경고 0
  5. `rql-query`로 Autoload, 해상도, 버스 확인
- **중단:** 재생 중 `SetSyncStreamVolume`이 반영되지 않음(2가지 시도 후), WAV 샘플 수 불일치, 공통 중단 조건(AGENTS.md §7)
- **끝나면:** 트랙 표의 A 행과 트랙 A 절을 "M1 완료 — PR #n 병합 대기"로 바꾸고, §7 세션 로그에 줄을 추가한다. 그다음 `track-a/m1-audio`를 push하고 PR을 만든 뒤 멈춘다(AGENTS.md §10.4). 공통 §2·§3은 고치지 않는다.

## 7. 세션 로그 (추가만)

| 날짜 | 에이전트 | 한 일 | 결과 |
|---|---|---|---|
| 2026-12-19 | Claude Code (Opus 5.5) | skillshare: 이 프로젝트의 include를 39개에서 11개로 축소(godot 7, game-common 3, game-genres `puzzle`). 동기화는 사용자 승인 후 프로젝트 범위에서만 실행 | `.claude/skills` 33개(MCP 22개 보존), `.agents/skills` 11개. 전역 config의 `mcp:` 섹션이 skillshare 저장 과정에서 위치·서식만 바뀜(값 동일) — 사용자에게 보고함, 원복 여부 미정 |
| 2026-12-19 | Claude Code (Opus 5.5) | Pre-production: 환경 진단(읽기 전용), MCP 읽기 1회, 원문 2종 보존, 하네스·아키텍처·마일스톤 문서, `verify.sh` + 기준선 | `verify.sh` PASS(exit 0). 코드·씬·에셋·테스트는 만들지 않음. 사용자 승인 대기 |
| 2026-12-19 | Claude Code (Opus 5.5) | 사용자 요청: `git init`(main), 로컬 제외 설정, 첫 커밋, 원격 `origin` 연결 후 push | D-17. M1은 여전히 미착수(승인 대기) |
| 2026-12-19 | Claude Code (Opus 5.5) · main | 사용자 요청: 2트랙 분업 세팅 + 화면 3개 구상, 에셋(배경·리그)·퍼즐 파일 수령 계획 반영(D-19~21, Q-15~18), 수령 폴더와 빌드 제외 설정. AGENTS.md §0·§4·§7·§9·§10, MILESTONES §트랙 배치, HANDOFF 트랙 표·트랙 절 추가 후 `main`에 커밋·push | D-18. 트랙 브랜치는 아직 없다(각 컴퓨터에서 처음 실행할 때 생성) |
| 2026-12-19 | Claude Code (Opus 5.5) · track-a/m1-audio | M1: 스템 생성기·WAV 4개, 매니페스트, 버스·해상도·Autoload, MusicDirector, WaveformHud, MusicTestBench | Pass 1·2·3·5 통과. 4는 headless에서 불가하고 실제 오디오 실행 두 번에서 통과(문서 변경 제안). `Scripts/`↔`scripts/` 대소문자 충돌로 `Game/` 사용(D-A01) |
| 2026-12-19 | Claude Code (Opus 5.5) · main | 사용자 위임: PR #1 병합, 문서의 `Scripts/Game/` → `Game/`(D-22), M1 조건 4를 실제 오디오 실행 기준으로 수정(D-23), 트랙 A M3 선착수 기록(D-24) | main에 커밋·push |
| 2026-12-19 | Claude Code (Opus 5.5) · main | 사용자 지시: 대사 음성 없음(D-25)을 AGENTS §1·ARCHITECTURE §5.2·결정 로그에 반영, 모든 브랜치에 전달 | main 커밋·push, 트랙 브랜치에 반영 |
| 2026-12-19 | Claude Code (Opus 5.5) · main | 사용자 지시: 화면 16:10, 1920×1200(FHD 이상)(D-26)을 AGENTS §1·ARCHITECTURE §1·§7·§10.2·MILESTONES에 반영, 모든 브랜치에 전달 | main 커밋·push, 트랙 브랜치에 반영. 실제 설정은 M3 PR |
| 2026-12-19 | Claude Code (Opus 5.5) · track-a/m3-router | M3: Core/Progress + 테스트 17개, GameState·SaveStore·SceneRouter·Main, 타이틀·설정·일시정지·확인창·제작진, StubScreen, ScenarioRunner(시나리오 4개), 1920×1200 배치, Input Map, MusicDirector 종료 정리 | verify PASS, 테스트 17/17(임시 프로젝트), SCENARIO_DONE passed=4 failed=0, 에러·경고 0 |
| 2026-12-19 | Claude Code (Opus 5.5) · main | 사용자 지시: 트랙 B 절 맨 위에 트랙 A의 전달 사항(D-22~26, 화면·퍼즐·리그 계약, 테스트 프로젝트 주의, Git) 기록, 트랙 B 브랜치에 전달 | main 커밋·push |
| 2026-12-19 | Claude Code (Opus 5.5) · main | 사용자 지시: 게임 제목을 `wake_up_aizathoth`로 확정(D-27), AGENTS §1의 가제 표기 제거, 모든 브랜치에 전달 | main 커밋·push, 트랙 브랜치에 반영 |
| 2026-12-19 | Claude Code (Opus 5.5) · main | 사용자 지시: 제목에 `_`를 넣지 않음 → D-27을 "wake up aizathoth"로 고침, 모든 브랜치에 전달 | main 커밋·push, 트랙 브랜치에 반영 |
| 2026-12-19 | Claude Code (Opus 5.5) · track-a/m5a-prep | M5-a 준비: 내보내기 프리셋(macOS·Windows, 템플릿 설치, release exit 0), 루프 경계 로그(10회 최대 10.8 ms), 음소거 파형(점선+"정지", 테스트 2개), 제목 D-27 반영, 파형 HUD 왼쪽 위, 시작 화면 시안 반영(손글씨 로고·영어 메뉴, 오픈 라이선스 글꼴) | verify PASS, 테스트 19/19, ScenarioRunner 4/4·에러 0, PR #3 |
| 2026-12-19 | Claude Code (Opus 5.5) · track-a/m5a-prep | 사용자 요청: 초반 스토리·인게임 미리보기(StubScreen, 대본 원문, 시안 배경, 선택지·복귀), 시작 화면 로고 글꼴을 나눔손글씨 붓 + 시안 대소문자로 교체 | verify PASS, ScenarioRunner 5/5(`preview_story` 추가)·에러 0, 창 실행 스크린샷 확인, PR #5 |
| 2026-12-19 | Claude Code (Opus 5.5) · track-a/m5a-prep | 디자이너 확인에 따라 시작 화면 글꼴·배치 재설계(Cormorant 세리프, 오른쪽 한 축 정렬, 손글씨 글꼴 삭제) | verify PASS, ScenarioRunner 5/5·에러 0, 창 실행 캡처(타이틀·퍼즐 목록) 확인 |
| 2026-12-19 | Codex (GPT-6) · track-b/m4a-story-data | 승인된 M4-a 대본 데이터, 순수 C# 모델과 진행 로직, xUnit 프로젝트 및 필수 테스트 9개 구현 | `[verify] PASS`, 9/9 통과. 사용자 지시로 커밋·푸시 보류. PR 미생성 |
| 2026-12-19 | Codex (GPT-6) · track-b/m4a-story-data | M4-a 커밋·푸시 승인. M3와 트랙 A 전달 사항 반영 | [verify] PASS, M4-a 9개 + M3 17개 통과. 로컬 커밋 완료. GitHub 인증 후 PR 게시 예정 |
| 2026-12-19 | Codex (GPT-6) · track-b/m4a-story-data | GitHub 인증 완료, 트랙 A M5-a 준비분 반영 | M4-a 9개, M3 17개, 파형 2개를 포함한 통합 검증 |
| 2026-12-19 | Codex (GPT-6) · track-b/m4a-story-data | M4-a 검증 사본에서 [verify] PASS, 28개 통과. 브랜치 푸시 후 [PR #4](https://github.com/studysnack/wake_up_aizathoth/pull/4) 생성 | main 병합 대기. M2는 사용자 지시로 퍼즐 자료 도착까지 보류 |
| 2026-12-19 | Claude Code (Opus 5.5) · track-a/m5a-prep | UI 공통 디자인(UiKit 테마, 고운바탕, 오버레이·퍼즐 목록·미리보기 재디자인), 오버레이 겹침·포커스 버그 수정, 시나리오 화면 저장. 토큰 소진으로 정리 | verify PASS, 창 실행 ScenarioRunner 5/5, PR #7 병합 |
| 2026-12-19 | Codex (GPT-6) · track-b/m4b-story-views | M4-a #4에 main #5·#6 반영. M4-b 전용 브랜치에서 컷신·대화·침실·리그·엔딩 구현 | verify PASS 28/28, story_views 통과. 전체 5/6(preview_story 연동 요청). M2 자료 대기, M4-b PR 보류 |
| 2026-12-19 | Codex (GPT-6) · track-b/m4b-story-views | 사용자 승인으로 PR #4 병합, #7 동기화. 실제 화면 미리보기·대화 기록·리그 매핑 검증 및 A 수정안 전달 | verify PASS 28/28, story_views 단독 오류·경고 0. 전체 5/6(preview_story). M2·M5-b 보류 |
| 2026-12-19 | Codex (GPT-6) · track-b/m4b-story-views | Mac에서 main·트랙 A·A+B 임시 사본 교차 검증 | 각 verify PASS 28/28. 시나리오 5/5·5/5·5/6. A의 설정창 배경 수정 확인, 기존 미리보기·오디오 이슈 유지 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | 사용자 요청(D-A16): 인게임 오른쪽 위 띠의 `미리보기 · {sceneId}` 배지 제거(`StubScreen`), 타이틀 `PUZZLES` 버튼·`PracticePanel`(`TitleScreen`, `Title.tscn` MCP) 및 `PracticeAfterEndingScenario` 제거 | verify PASS(28/28, 경고 0), `script-build` 0 warnings, `game-run` ScenarioRunner 4/4·Main 3초 에러 0·경고 0 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | 사용자 요청(D-A17): 16:10 화질 설정(FHD 1920×1200 / QHD 2560×1600 / 4K 3840×2400) 추가(`SaveModels`, `GameState`, `SettingsPanel`, 단위 테스트·시나리오 검증) | verify PASS(29/29, 경고 0), `script-build` 0 warnings, `game-run` ScenarioRunner 4/4·Main 3초 에러 0·경고 0 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | 사용자 요청(D-A18): 설정 `전체 화면` 좌측 정렬 수정 + UI/UX 전수 점검·수정(모달 포커스 복구·트랩, 확인창 취소 기본 포커스, 바깥 클릭 닫기, 메뉴 순환, 힌트 통일) | verify PASS(29/29, 경고 0), `script-build` 0 warnings, `game-run` ScenarioRunner 4/4(포커스 검사 3건 포함) 에러 0·경고 0 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-b/m4b-story-views | 트랙 B 인수인계: main PR #8 동기화·검증 후 사용자 승인으로 M4-b PR 생성·병합(M2는 퍼즐 자료 대기 보류) | verify PASS(29/29, 경고 0), `script-build` 0 warnings, `game-run` StoryViewsTest 60초 1/1 에러 0·경고 0 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | M4-b 통합(D-A19): `PreviewStoryScenario` 실제 화면 분기 연동, `MusicDirector.ShutdownAsync` 4스템 종료 정리(`ScenarioRunner`·`TitleScreen`), `CreditsPanel` Noto Sans KR 표기 추가 | verify PASS(29/29, 경고 0), `script-build` 0 warnings, CLI ScenarioRunner 5/5 통과(4스템 WAV 잔류 0건) |
| 2026-12-19 | Antigravity (Gemini Neon) · track-b/m4b-rigby-aiza | 사용자 승인(D-B05): `addons/rigby2d` v0.6.2(macOS·Windows) 설치 및 `--init-baseline`(587항목), `aizas.zip` → `Art/Final/Characters/Azathoth/{aiza.skel,aiza.atlas,aiza.png}` 배치, `AzathothRig.tscn` `RigbySkeleton2D` 연결 및 `CharacterRig.cs` 연동 | verify PASS(587보호·29/29·경고 0), `StoryViewsTest` 1/1(에러 0), CLI `ScenarioRunner` 5/5, 타이틀(`animation2` 눈 뜸)·단독(`animation` 눈 감음) 렌더 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | `AzathothRig.tscn` 탭 리로드로 브랜치 전환 중 발생한 `RigbySkeleton2D` 노드 구성 경고 해소 확인 + `Title.tscn` `CharacterSlot` 오른쪽으로 +120px 이동(`offset_left=120, offset_right=1200`) | verify PASS(587보호·29/29), `game-run` Main 3초 에러 0·경고 0, 1920×1200 타이틀 구도 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-b/m4b-rigby-aiza | 사용자 요청: `AzathothRig.tscn` `RigbySkeleton` 재생 속도 `speed = 0.5`(0.5배속) 적용(MCP) | verify PASS(587보호·29/29), `game-run` StoryViewsTest 1/1 에러 0·경고 0 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-b/m4b-ui-unify | 사용자 요청(D-B06): 스토리·인게임 UI(`DialoguePanel`, `ChoiceList`, `HistoryPanel`, `StoryPlayer`, `OpeningCutscene`, `InGame`)를 트랙 A `UiKit.Dark`/`StubScreen` 디자인으로 전면 통일 | verify PASS(587보호·29/29·경고 0), `StoryViewsTest` 1/1(에러 0), CLI `ScenarioRunner` 5/5, 1920×1200 인게임 렌더 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | 사용자 요청(D-A20): 최종 4스템 WAV(`bell`, `box`, `organ`, `piano`, 44.1kHz 2ch 16bit 3,528,000프레임 80.000초 일치) 적용 및 `edit/loop_mode=2` 확인, `CreditsPanel` 갱신 | verify PASS(587보호·29/29), `MusicTestBench` headless·실제 오디오 모두 `MUSIC_POS_MONOTONIC=true` · `4,3,2,1,0` · 에러 0 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-b/m4b-ui-unify | 사용자 요청(D-B06 보강): 컷신(`OpeningCutscene`, 검은 화면·중앙 독백)·인게임(`BedroomStage` 책장 배경 `bedroom_bg.jpg` + Rigby2D 아자토스 + 위 레이어 테이블 `bedroom_desk.jpg`, `EndingSequence` 순수 암전, `DialoguePanel`·`InGame`·`StoryPlayer` A UI 그대로 100% 교체) | verify PASS(587보호·29/29·경고 0), `StoryViewsTest` 1/1(에러 0), CLI `ScenarioRunner` 5/5, 컷신·인게임 레이어 1920×1200 렌더 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | 사용자 요청: 메인 화면 로고 이미지(`Art/Final/Backgrounds/title_logo.png`, 1518×808 RGBA, 원본 `Art/Incoming/2026-12-19_title_logo/`) 적용 및 `Title.tscn` `Logo` 슬롯 크기·위치 조정(`1090,155 ~ 1860,555`) | verify PASS(587보호·29/29), `game-run` Main 3초 에러 0·경고 0, 1920×1200 타이틀 렌더 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-b/m4b-ui-unify | 사용자 요청: 인게임 Rigby2D 아자토스 위치·크기를 시안 이미지와 일치하도록 조정(`BedroomStage.cs`: `Position=(1225,965)`, `Scale=(2.36,2.36)`) | verify PASS(587보호·29/29), 1920×1200 렌더 시안 대조 일치 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-b/m4b-ui-unify | 사용자 요청: 대사 진행 시 같은 Rigby2D 클립이 0초로 초기화되지 않도록 `CharacterRig.cs`에서 동일 클립 재호출 생략·루프 연속 재생 처리 | verify PASS(587보호·29/29), `game-run` StoryViewsTest 1/1 에러 0·경고 0 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | 사용자 요청: 메인 페이지 새 시안 구도 적용(`TitleScreen.cs`, `Title.tscn`: 순수 흰 배경, `CanvasGroup` 42% 반투명 클로즈업 Rigby2D `Scale=2.8, Pos=(387,1157)`, 로고 `670,130~1730,680`, 메뉴 `1160,730~1740,1140`) | verify PASS(587보호·29/29), `game-run` Main 3초 에러 0·경고 0, 1920×1200 렌더 시안 일치 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · track-a/m5a-prep | 사용자 요청(D-28): 캐릭터 이름 `아자토스` → `아이자토스` 통일(`docs/script_v0.5.md`·`docs/spec_v0.3.md` 신규 생성 및 `v0.4`·`v0.2` 원문 보존, `data/dialogue.json`, `HistoryPanel`, `ScriptLines`, `BedroomStage`, `PreviewStoryScenario`, `Core.Tests`, `AGENTS.md`, `ARCHITECTURE.md`, `MILESTONES.md`, `HANDOFF.md`) | verify PASS(587보호·29/29·경고 0), `script-build` 0 warnings, `StoryViewsTest` 1/1, CLI `ScenarioRunner` 5/5 |
| 2026-12-19 | Antigravity (Gemini Neon) · main | 사용자 지시(단일 `main` 작업): 기존 병합 브랜치 7개 정리 후, `InGame.cs` 퍼즐 임시 화면의 `"침실 변화 미리 보기"`(같은 퍼즐로 복귀)를 `"다음으로 (이 악기 멈추기)"`로 교체해 `P01→P02→P03→P04→E01→T1` 진행·스템 소멸 연동, `FullAutoplayStoryViews`에 4개 퍼즐 버튼 진행 검증 추가 | verify PASS(587보호·29/29·경고 0), CLI `ScenarioRunner` 5/5(`P01→P02→P03→P04→E01→T1` 전 구간 통과) |
| 2026-12-19 | Antigravity (Gemini Neon) · main | 사용자 지시(D-29): 최종 기획서 `game_design_final_v1.0.md` 기준으로 프로젝트 문서 전면 갱신(`docs/spec_v1.0.md`·`docs/script_v0.6.md` 신규 생성, `AGENTS.md`·`CLAUDE.md`·`ARCHITECTURE.md`·`docs/MILESTONES.md`·`docs/HANDOFF.md` 갱신; 원문 `v0.2`·`v0.4` 및 현행 테스트 기준 `v0.5` 보존, D-25~D-28 고정값 유지) | verify PASS(587보호·29/29·경고 0), 차기 통합 플랜(퍼즐+v1.0 대사/OUTRO) 대기 |
| 2026-12-19 | Antigravity (Gemini Neon) · main | 사용자 지시(D-30): 퍼즐 4종 이식 확정 조건(`어려움` 난이도, Q1·Q3·Q4 추천안, 글 규칙 우선·시연 후 이미지 매뉴얼 보강) 기록 및 루트 `ART_REQUESTS.md`(핵심 27장+보조 6장) 작성. 퍼즐 구현은 아트 도착 후 재개 대기 | verify PASS(587보호·29/29·경고 0), 아트 대기 중 |
| 2026-12-19 | Antigravity (Gemini Neon) · main | 인게임 아이자토스 캐릭터 음영(`Art/Final/Characters/Azathoth/aiza_shade.png`, 원본 `Art/Incoming/2026-12-19_aiza_shade/`)을 `BedroomStage.cs`에 `CanvasGroup`+`ShaderMaterial` 클리핑 합성으로 적용(배경·책상 무영향, `reference_ingame.jpg` 대비 좌표 `(140,-160)`·크기 `1700×1700`·강도 `0.90` 보정) | verify PASS(587보호·29/29·경고 0), CLI `ScenarioRunner` 5/5·`InGame` 1920×1200 렌더 시안 일치 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · main | 초반 스토리 컷신(`OpeningCutscene.cs`, `DialoguePanel.cs`, `StoryPlayer.cs`)에 사용자 제공 일러스트 2종(`Art/Final/Cutscene/c01_agi_photo.png`·`c02_city_skyline.png`, 원본 `Art/Incoming/2026-12-19_opening_cutscene/`) 배치·연동: `C01.001~004` AGI 기념사진 페이드인·느린 줌 + `C01.005` 카메라 플래시·퇴장, `C02.006~007` 도시 실루엣 전체폭 배치·서서히 어두워짐 + `C02.008` 소멸, 일러스트 표시 중 하단 시네마 자막·암전 그라데이션 스크림 자동 전환 | verify PASS(587보호·29/29·경고 0), CLI `ScenarioRunner` 5/5, `OpeningCutscene` 1920×1200 C01·C02 렌더 확인 |
| 2026-12-19 | Antigravity (Gemini Neon) · main | Claude Code 퍼즐 4종 인수인계 세팅: HTML 참고 구현 4종(`야!.html`, `앗!.html`, `어디게.html`, `자벌레.html`)을 `reference/puzzles/`에 원본 복사, `docs/PUZZLE_HANDOFF.md` 작성, `docs/HANDOFF.md` 상단 상태·다음 행동을 `main` 단일 브랜치 인수인계 기준으로 최신화 | verify PASS(587보호·29/29·경고 0), Claude Code 즉시 이어받기 준비 완료 |
| 2026-12-19 | Codex (GPT-6) · main | 사용자 요청: Windows 단일 EXE 내보내기. 현재 Windows Desktop 프리셋은 `binary_format/embed_pck=false`, `dotnet/embed_build_outputs=false`; Codex 세션에 Godot MCP 도구가 없어 필수 `ping`·`rql-mutate`를 실행하지 못해 중단. 기존 내보내기 파일은 보존 | 미완료: Godot MCP 연결 후 두 옵션을 켜고 Release 재내보내기. 시작 동기화도 `.git/FETCH_HEAD: Operation not permitted`로 실패 |
| 2026-12-19 | Codex (GPT-6) · main | 사용자 MCP 연결 후 Windows Desktop 프리셋의 PCK·.NET 빌드 출력 포함을 켜고 Godot Release export(exit 0). Godot 기본 export에는 GDExtension `rigby_godot.dll` sidecar가 필요해, 이를 포함해 실행 시 임시 폴더에서 실행·정리하는 self-contained single-file launcher를 만들었다: `build/windows-onefile/wake_up_aizathoth.exe` (PE32+ x86_64, 98 MB; 폴더에 EXE 1개) | launcher publish exit 0; Godot export exit 0(사용자 Library 빌드 로그 접근 관련 경고 포함). Windows 기기에서 실행 확인은 못 함. `./scripts/verify.sh`/테스트는 실행하지 않음 |

| 2026-12-19 | Claude Code (Claude Opus 5.5) · main | D-31: 퍼즐 4종 순수 C# 코어(`Core/Puzzles/` 생성기·솔버·되돌리기) + xUnit 26개(§5 검증판 포함), Godot 뷰 `Game/Puzzles/`(PuzzleShell·P01Clock·P02Masks·P03Eye·P04Roll, 고장 기록 규칙 글), `InGame.cs` 임시 진행 버튼을 실제 퍼즐로 교체, 디버그 정답 출력, 크레딧 기입. 작업 중 `scripts/verify.sh`·기준선이 외부에서 삭제되어 git 원본으로 복구 | verify PASS(587보호·55/55·경고 0), CLI `ScenarioRunner` 5/5(story_views에서 P01→P02→P03→P04를 솔버 해답 입력으로 풀어 E01→T1 완주, 에러·경고 0) || 2026-12-19 | Claude Code (Claude Opus 5.5) · main | P04 해결 후 세상 붕괴(배경·테이블 숨김, 음영 0, 눈뜬 리그 유지), 컷신 일러스트 4장 배치(C01.001 사진 · C01.006 도시 · C02.001 암전 · C02.004 소녀 · C02.008 주인공 · C02.010 퇴장), P02 정답·힌트·디버그 풀이 버그 수정(`SolutionClicks`), P04 최대 폭으로 시작, 파형 HUD `visible=false`(삭제 아님). verify PASS 61/61, ScenarioRunner 5/5(무작위 판 3회 연속). **기획서 v1.0 대조 미충족:** ① §5.1 `P01~P04.OUTRO` 대화 미반영(`dialogue.json`에 OUTRO 0줄) ② 재도전(Practice) 모드가 아직 StubScreen ③ §4.1 퍼즐 상단 악기 아이콘·파형은 사용자 지시로 숨김 ④ P04 황동 슬라이더 대신 폭 −/+ 버튼, manifest `metric: moves`지만 값은 접기 횟수(D-30) ⑤ P03은 3열×4칸 대신 HTML 원근 부채꼴(D-30·Q-18 확정) ⑥ P01 '다음 호출' 힌트가 고장 기록 안이 아니라 공통 힌트 버튼. 종료 시 `ObjectDB leaked` 경고는 헤드리스 `--quit-after`가 MusicDirector 1초 정리보다 먼저 끝날 때만 발생(기존 하네스 문제) |
| 2026-12-19 | Claude Code (Claude Opus 5.5) · main | §5.1 `P01~P04.OUTRO` 반영: `dialogue.json` source를 `script_v0.6.md`로 올리고 OUTRO 23줄 + §6.2 악기 지문 개정 4줄(C01.001·P03.BREAK·P04.BREAK·E01.001)을 부록 B 표에서 그대로 옮김. OUTRO는 별도 장면 ID 없이 퍼즐 장면의 `outro` 목록(§7.4), 성공 → 스템 감쇠 → 침실 대화 → 다음 판. P04는 대화 중 기타 유지, `P04.OUTRO.005`(cue `handoff:E01`)부터는 E01.001(정지·숨소리·정적)과 같은 이벤트라 재생하지 않고 E01로 넘김(중복 0). 계약 테스트 기준 v0.6 181행. **D-32(사용자 지시): P03 목표 5승 → 3승**(`FindObserverPuzzle.Goal=3`, manifest `wins:3`; 대본 원문 P03.BREAK의 '다섯 번째'는 원문 보존). verify PASS 65/65, ScenarioRunner 5/5(OUTRO 4개 각 1회 재생 확인, 캡처 P0x.OUTRO.png) |
| 2026-12-19 | Claude Code (Claude Opus 5.5) · main | 버그 수정: P03 재도전 버튼이 평면도 눈 표시에 묻혀 안 보임(불투명 버튼·아래 줄 '재도전'), 내보낸 게임에서 `aiza.skel` 누락으로 캐릭터 미표시(`export_presets.cfg` include_filter), P04 숨소리가 대화 전에 나옴 → E01.001 정적 시작으로 이동. P04 해결 후 배경 흰색(사용자 지시). 배포 빌드 스크립트 `tools/build_release.sh`(verify → macOS .app + Windows export → `tools/windows_launcher` 단일 exe → 내보낸 앱 헤드리스 실행 검사) 추가, exit 0. Windows 실행은 기기 없어 미확인. verify PASS 65/65, ScenarioRunner 5/5 |
| 2026-12-19 | Claude Code (Claude Opus 5.5) · main | **누수 수정:** 종료 누수 경고는 `--quit-after`가 음악 정리 도중 프로세스를 끊어서였다(헤드리스는 프레임이 거의 공짜라 실시간 수십 ms 대기 중 10만+ 프레임 경과). `MusicDirector.ShutdownAsync`를 "트리의 모든 오디오 플레이어 정지·스트림 해제 → 믹스 3회 + 프레임 2회 대기"로 바꾸고, `ScenarioRunner`는 정리 후 스스로 종료(실패 시 코드 1, `SCENARIO_EXIT frames=`). **권장 명령:** `Godot --headless --path . --fixed-fps 60 --quit-after 300000 res://Scenes/Debug/ScenarioRunner.tscn`(한도는 안전장치) → 5/5, 경고·에러 0. **기획서 차이 결정(사용자 위임):** D-33 P04 −/+ 버튼 → 기획서 황동 슬라이더 채택(4~10 눈금, 펼치기 버튼 유지). D-34 P01 힌트는 공통 힌트 버튼 유지(네 퍼즐 일관성) + 기획서의 "가장 짧은 길은 딱 하나" 표시 추가(`CountShortest`, 테스트 2개). P04 manifest `metric: moves` 이름은 §7.2 계약 유지(값은 D-30 접기 횟수). 연습 모드는 타이틀 진입로가 없어(D-A16) 유지. **build 정리:** `/build/` gitignore, 내보내기 경로 `build/…`, 루트의 옛 Windows 결과물 5개는 `build/old-root-export/`로 이동(삭제 안 함). **Windows CI:** `.github/workflows/windows-smoke.yml`(Godot 4.8 mono SHA-512 확인 → export → 단일 exe → 둘 다 헤드리스 부팅 로그 검사 → 아티팩트). verify PASS 67/67 |
| 2026-12-19 | Claude Code (Claude Opus 5.5) · main | **Windows 실행 확인(CI):** `windows-smoke` 실행 50427906055 성공 — Windows Server에서 Godot 4.8 mono(SHA-512 확인)로 내보낸 exe(226 MB)와 단일 exe 런처(142 MB) 둘 다 `--headless --quit-after 300`으로 `ROUTE BOOT->T0`, 종료 코드 0, 에러 0. **음악 정리 보강:** 창 모드 `--fixed-fps`에서 믹스 세기 방식이 시간 초과 경고를 내서, 해제 후 실제 시간 0.25초(최소 2프레임) 대기로 바꿈 → 헤드리스 2회·창 모드 1회 모두 5/5, 경고·에러 0. **퍼즐 설명 먼저(사용자 요청):** 퍼즐이 처음 뜨면 고장 기록(규칙 설명)이 먼저 열리고, '닫고 시작하기' 또는 오른쪽 위 '고장 기록/닫기' 버튼으로 닫고 다시 열 수 있음(시나리오 검사 4퍼즐 × 4항목, `Pxx.RULES` 캡처). **README:** 루트 `README.md` + `docs/media/`(캡처 11장·트레일러 GIF, `.gdignore`로 Godot 임포트·내보내기 제외) |
| 2026-12-19 | Claude Code (Claude Opus 5.5) · main | **마무리 점검:** 디버그 정답표를 글 그대로 따라 해 푸는 테스트 16개 추가(P01·P02 최소 수로 해결, P03 세 자리·방향 일치, P04 최소 접기) → xUnit 83/83. 내보낸 macOS 디버그 앱에서 `--start=P01~P04`로 네 퍼즐 정답 출력 확인, 배포 앱은 정답·`--start` 모두 무시 확인. **버그 수정:** ① P02 첫 그리기에서 글자 크기 0 → 엔진 에러(`p_size <= 0`), `PuzzleView.Text/TextLeft`에서 건너뜀. ② 창 닫기·Cmd+Q가 음악 정리 없이 끝나 오디오 리소스 잔류 에러 → `AutoAcceptQuit=false` + `Main.QuitGracefully`(타이틀 '종료'도 같은 길), 디버그 앱 Cmd+Q로 에러 0 확인. 디버그 전용 `--start=`/`--autoquit=` 추가, `build_release.sh --debug`, Windows CI에 디버그판 P01~P04 정답 출력 단계 추가. 모든 장면 직접 진입(C01~E01) 에러 0(강제 종료 `--quit-after` 잔류만), 시나리오 헤드리스·창 모드 5/5 경고·에러 0 |
| 2026-12-19 | Claude Code (Claude Opus 5.5) · main | **Windows 디버그 exe 터미널 창(사용자 보고):** 단일 exe 런처가 창 앱(WinExe)이고 게임 exe(GUI)만 품어 더블클릭 시 로그 창이 없었다. `ConsoleLauncher=true`(디버그)일 때 런처를 콘솔 앱으로 만들고 Godot 콘솔 래퍼 `.console.exe`도 품어 실행 → 터미널 창에 로그·`PUZZLE_ANSWER`, 게임 종료 후 Enter로 닫기(더블클릭으로 연 창일 때만). 배포판은 그대로 창 앱. CI에 디버그 단일 exe 콘솔 출력 확인 단계와 디버그 exe 아티팩트 추가 |
| 2026-12-21 | Claude Code (Claude Opus 5.5) · main | 사용자 요청: GitHub 저장소 재생성, 에이전트 폴더(`.claude`·`.agents`·`.codex`)와 `ART_REQUESTS.md`를 전체 기록에서 제거(커밋 해시 변경, 이전 PR 링크 무효). 쓰임이 끝난 문서 `docs/PUZZLE_HANDOFF.md`·`docs/spec_v0.3.md`·`docs/puzzles/README.md` 삭제(`docs/script_v0.5.md`는 디버그 미리보기가 읽어 유지). README 제작진에 프로필 사진 추가 | 기존 clone은 새로 받아야 함 |
| 2026-12-21 | Claude Code (Claude Opus 5.5) · main | 사용자 요청: 로컬 스킬 폴더에서 Godot MCP 스킬 22개를 제거하고 awesome-gamedev 11개만 남김(`.claude/skills`·`.agents/skills` 동일, skillshare 관리). `AGENTS.md` §4·§6·§9를 이에 맞게 수정 | 문서만 변경, `verify.sh`는 실행하지 않음. MCP 연결과 도구는 그대로. §2의 "33개"는 2026-12-19 점검 당시 값 |
| 2026-12-21 | Claude Code (Claude Opus 5.5) · main | 사용자 요청: `.gitignore`에 `/.cursor/`(Cursor 로컬 MCP 설정) 추가 | 코드 변경 없음, `verify.sh`는 실행하지 않음 |
| 2026-12-21 | Claude Code (Claude Opus 5.5) · main | **창 크기 버그 수정(사용자 보고):** 화질 프리셋(D-A17)이 모니터와 상관없이 창 픽셀 크기로 그대로 적용되어 큰 모니터에서는 작게, 작은 모니터에서는 화면 밖까지 크게 떴다. 이제 작업 영역에 16:10으로 들어가는 최대 크기의 **70~90%** 안으로 맞춘다(`Core/Progress/WindowFit.cs`, `Game/Main/WindowPlacer.cs`). 화질을 바꾸면 창 중심을 유지하되 화면 안에 두고, 시작·전체 화면 해제 때는 가운데에 둔다. 최대화 상태에서 화질을 바꾸면 최대화를 푼다. 설정 창은 실제 창 크기를 표시한다. `project.godot` 창 override 1280×800(MCP, 켜질 때 큰 창이 잠깐 보이는 것 방지, 기준 해상도는 1920×1200 그대로). 작은 모니터에서는 QHD와 4K가 같은 크기일 수 있다 | xUnit 92/92(새 테스트 9개), 새 시나리오 `window_fit` 창 실행 2회 통과(맥 내장 화면, 새 저장 폴더 첫 실행 포함), 헤드리스 시나리오 6/6(`window_fit`은 헤드리스에서 건너뜀), `script-build` 경고 0. `verify.sh`는 1단계에서 FAIL: `.codex/config.toml` 로컬 변경(기존 문제). Windows·외부 모니터 실기 확인은 못 함 |
| 2026-12-21 | Claude Code (Claude Opus 5.5) · main | 사용자 요청: 16:9 지원, 이어서 "비율 설정 없이 창 상태에 따라 자동으로"(D-35). `WindowPlacer.UpdateContentAspect`, `UiKit.PinToStage`로 타이틀·컷신·침실(책상·음영 UV)·대사·선택지·퍼즐·StubScreen 배치를 가운데 기준 앵커로 변경. 설정 창 화질 옆에는 지금 창의 실제 픽셀 크기 표시. 창 크기는 짝수로 맞춤(Retina). 새 시나리오 `aspect_fill`(headless), 실행 옵션 `-- --size=가로x세로`. `AGENTS.md` §1·`ARCHITECTURE.md` §5.3·§7 갱신 | xUnit 99/99, headless 시나리오 7/7(1920x1200 · 1920x1080 · 1600x1200), 창 실행 `window_fit` 통과(끌기·화질·최대화·전체 화면), 4:3·16:9·21:9 캡처 확인. `verify.sh` 1단계는 `.codex/config.toml` 로컬 변경으로 계속 FAIL. 실제 16:9 모니터·Windows 확인은 못 함 |
| 2026-12-21 | Claude Code (Claude Opus 5.5) · main | 사용자 요청: 버전 **1.0.0**(`project.godot` `config/version`, macOS·Windows 프리셋, 런처)과 3개 OS CI. `windows-smoke.yml`을 `ci.yml`로 바꾸고 macOS·Linux 작업 추가(Linux는 xUnit·자동 플레이 시나리오 포함), `Linux` 내보내기 프리셋 추가. `addons/`에는 Linux 라이브러리가 없어 CI가 공식 `rigby2d` v0.6.2 Linux 배포본을 SHA-256 확인 후 받아 쓴다(보호 구역 변경 없음, 기존 두 라이브러리는 같은 v0.6.2와 해시 일치). 릴리스는 `ci`가 통과한 실행의 아티팩트를 그대로 `v1.0.0`으로 올린다 | 로컬 사본에서 macOS·Linux 내보내기와 macOS 앱 헤드리스 부팅 확인. CI·릴리스 결과는 GitHub Actions `ci`와 Releases에서 확인 |
| 2026-12-21 | Claude Code (Claude Opus 5.5) · main | **v1.0.0 릴리스:** `ci` 실행 50794967558(커밋 c3db967)이 통과한 파일 3개와 `SHA256SUMS.txt`를 GitHub Releases에 올림. **CI 정리(사용자 요청):** Windows 디버그 빌드 검사 2개와 디버그 아티팩트를 빼고 릴리스 빌드만 검사. 내보내기 뒤 남는 MSBuild·VBCSCompiler 프로세스를 기다리던 15분 대기를 환경 변수 3개로 제거. 디버그판 정답 출력은 이제 CI가 검사하지 않으므로 `./tools/build_release.sh --debug`로 직접 확인한다 | 시험 실행 50799178814에서 3개 OS 통과, Windows 작업 약 18분 40초 → 2분 6초 |
