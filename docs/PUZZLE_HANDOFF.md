# PUZZLE_HANDOFF.md — 퍼즐 4종 이식 + v1.0 통합 인수인계 가이드

> **대상:** 이어서 작업할 에이전트 (Claude Code 등)
> **작성일:** 2026-12-19 · Antigravity (Gemini Neon)
> **기준 브랜치:** **`main` 단일 브랜치** (`HANDOFF.md` `D-30` 사용자 지시 — 2트랙 분업 종료·통합 완료. `main`에서 바로 작업하고, 별도 지시가 없는 한 트랙 질문 없이 진행한다)

---

## 1. 현재 프로젝트 상태 (완료·안정선)

아래 요소는 이미 구현·검증 완료되어 `main`에 안정적으로 동작 중입니다. 불필요하게 수정하지 마세요.

- **타이틀·오디오·라우터·저장·설정·화질:** `TitleScreen.cs`, `Title.tscn`, `MusicDirector.cs`(최종 4스템 WAV 44.1kHz 80초), `Main.tscn`, `SceneRouter.cs`, `GameState.cs`, `SaveStore.cs`, `SettingsPanel.cs`(FHD/QHD/4K), `CreditsPanel.cs`
- **오프닝 컷신 (`C01`·`C02`):** `OpeningCutscene.cs`, `DialoguePanel.cs`, `StoryPlayer.cs` — 일러스트 2종(`Art/Final/Cutscene/c01_agi_photo.png`, `c02_city_skyline.png`) + 시네마 하단 자막 + `C01.005` 카메라 플래시 적용 완료
- **인게임 무대·대화·엔딩 (`D01`~`D03`, `E01`):** `BedroomStage.cs`(책장 배경 + 0.5배속 Rigby2D 아이자토스 + `aiza_shade.png` `CanvasGroup` 클리핑 음영 + 앞쪽 테이블), `EndingSequence.cs`
- **현재 게이트 통과 기준:**
  - `./scripts/verify.sh` → `[verify] PASS` (보호 구역 587개 OK, 빌드 경고 0, xUnit 29/29)
  - CLI `ScenarioRunner.tscn` → `SCENARIO_DONE passed=5 failed=0`

---

## 2. 참고 구현 원본 위치 (이미 저장소 내 복사 완료, 읽기 전용)

`ARCHITECTURE.md` §11 규칙에 따라 사용자 제공 HTML 4종을 원본 그대로 `reference/puzzles/`에 복사해 두었습니다(`reference/.gdignore` 및 `.csproj` `Compile Remove="reference/**"`로 Godot/C# 빌드에서 제외됨). **절대 수정하지 말고 읽기 전용 참고로만 사용하세요.**

| 퍼즐 ID | 게임 제목 · 악기 (`D-29`) | 스템 인덱스 | 원본 HTML 참고 파일 | 순수 코어 경로 (`Core/`) | Godot 뷰 경로 (`Game/`, `Scenes/`) |
|---|---|---|---|---|---|
| **P01** | 종지기들의 귀가 · **태엽 종시계** | `0` (`bell`) | `reference/puzzles/야!.html` | `Core/Puzzles/P01NearestCall/` | `Game/Puzzles/P01Clock.cs`, `Scenes/Puzzles/P01Clock.tscn` |
| **P02** | 가면무도회의 마지막 곡 · **회전식 오르골** | `1` (`box`) | `reference/puzzles/앗!.html` | `Core/Puzzles/P02MaskExchange/` | `Game/Puzzles/P02Masks.cs`, `Scenes/Puzzles/P02Masks.tscn` |
| **P03** | 눈을 감은 관객 · **도자기 오카리나** | `2` (`organ`) | `reference/puzzles/어디게.html` | `Core/Puzzles/P03FindObserver/` | `Game/Puzzles/P03Eye.cs`, `Scenes/Puzzles/P03Eye.tscn` |
| **P04** | 악보 끝의 나방 · **소형 클래식 기타** | `3` (`piano`) | `reference/puzzles/자벌레.html` | `Core/Puzzles/P04FoldScore/` | `Game/Puzzles/P04Roll.cs`, `Scenes/Puzzles/P04Roll.tscn` |

- 공통 코어: `Core/Common/` (`GridPos`, `Direction`, `UndoHistory<T>` 등 — **`using Godot` / `Godot.` 참조 절대 금지**, `verify.sh` 2단계 검사)
- 공통 뷰: `Game/Puzzles/PuzzleShell.cs`, `Game/Puzzles/RecordsPanel.cs`

---

## 3. 사용자 확정 조건 (`HANDOFF.md` D-30 & D-29)

### 3.1 퍼즐 규칙·난이도·공간·조작 (D-30 확정)
1. **규칙 (Q1 확정):** 각 HTML 핵심 규칙을 채택하되, **P02는 기획서 §5 "경로 중간에 전원 일치 시 즉시 정지"** 규칙을 결합한다.
   - **P01 (`야!.html`):** 최단거리 BFS 응답자 판정, 동률 무응답, 영역 보기(ResponderMap), 호버 경로 미리보기, 막다른 길(남은 수 없음) 표시, 솔버 힌트.
   - **P02 (`앗!.html`):** 최소 스침 우선 경로 탐색(`route`), 인형 조명 밖→안 진입 시 가면 교환(`Swaps += 1`), 경로 중간 전원 일치 시 즉시 정지, 클릭 한 번 경로 전체 Undo.
   - **P03 (`어디게.html`):** 원근 부채꼴 시야(`[-f, +f]`, 20-ray 각도 가림 `HW = 0.28`), 상아·진홍 2색 석상, 1인칭 투시 사진은 코드로 실시간 렌더링(오답 비교 사진 포함), 판 90° 돌리기, 2단계 힌트(1단계 방향 / 2단계 4칸 압축), 5승 완료 / 3오답 실패(재도전 시 0승 0실수), 지옥 모드 좌우반전(`P03_hell`) 지원 구조 포함.
   - **P04 (`자벌레.html`):** 지그재그 접기 좌표식(`at`/`idx`), 도달 가능 영역 최단경로 이동, 새 폭으로 이동 시 접기 횟수 +1(같은 폭 이동 무료), 내장 120판 `BANK` 데이터 포함, BFS 솔버 힌트.
2. **본편 난이도 (Q2 확정):** 4종 모두 **`어려움`** 수준으로 고정한다.
   - P01: `5×5`, 종지기 3명, 벽 8칸, `par 7~9` (`LEVEL[2]`)
   - P02: `6×6`, 나 + 인형 4명(총 5명), 벽 12칸, `par 8~10` (`LEVEL[2]`)
   - P03: `7×7`, 석상 15개, `lo 4`, 5승 / 3패 (`LEVEL[2]`)
   - P04: `48박`, 폭 `4~10`, 최소 4회 (`LEVEL[2]`, `BANK[2]`)
   - *(단, `spec_v1.0.md` §5 / `ARCHITECTURE.md` §6.3 검증판 및 핵심 경계 테스트는 `tests/Core.Tests/P0*Tests.cs`에서 모두 결정론적 단위 테스트로 검증한다.)*
3. **화면 공간 & HUD (Q3 확정):**
   - 퍼즐 영역을 좌측 확장 **`1100×960` (`x = 48..1148`, `y = 204..1164`)**로 배치하고, 오른쪽 아이자토스 얼굴 노출을 유지한다.
   - `Scenes/Main.tscn`의 `Hud/WaveformHud` 높이를 **`192 → 160`**으로 슬림화(`offset_top = 24, offset_bottom = 184`, MCP `rql-mutate` 사용)하고, `Game/UI/WaveformHud.cs`의 기본 높이(`CustomMinimumSize`)도 맞춘다.
4. **하단 조작 & 우상단 `고장 기록` (Q4 확정):**
   - 하단 버튼: `되돌리기 · 처음부터 · 힌트` (P03은 `판 돌리기 · 힌트`, 되돌리기 숨김).
   - 우상단 `고장 기록` 단말기(`RecordsPanel`): 1차 구현에서는 **기본 글 규칙**만 깔끔하게 정리한다(실제 퍼즐 시연 화면 완성 후 캡처 이미지 중심 매뉴얼로 보강 예정).

### 3.2 아트 슬롯 & 폴백 원칙 (`ART_REQUESTS.md`)
- `ART_REQUESTS.md`의 퍼즐 아트 핵심 27장(`res://Art/Final/Puzzles/p01~p04/...`)과 보조 HUD 아이콘 4장(`res://Art/Final/UI/stem_0~3.png`)은 **아직 도착 전**입니다.
- **코드 작성 시 반드시 `ResourceLoader.Exists(path)`로 텍스처를 조회**하고, 파일이 없으면 `UiKit.Dark` 앤티크 톤 팔레트(`#d6b36a` 황동, `#3c2b1e` 짙은 나무, `#ede6d6` 상아, `#c9383e` 진홍, `#4a9b9b` 청록, `#14151c` 먹색) + **색각 안전 문양(마름모/삼각형/원/사각형)** 기반의 깔끔한 고해상도 벡터 드로잉으로 폴백하세요.
- 이렇게 만들면 아트가 나중에 도착했을 때 해당 경로에 PNG만 배치하면 코드 수정 없이 바로 반영됩니다.

### 3.3 최종 기획서 `v1.0` / 대본 `v0.6` 통합 (D-29)
퍼즐 구현과 함께(또는 직후 단계로) 아래 `v1.0` 계약을 코드·데이터에 반영합니다.
1. **`data/dialogue.json` 갱신 (`v0.5` → `v0.6`):**
   - 출처: `docs/script_v0.6.md` 부록 B (181행 = 기존 154행 + `P01.OUTRO`~`P04.OUTRO` 27행, 악기 지문 5건 `C01.001`, `C02.004`, `P03.BREAK`, `P04.BREAK`, `E01.001` 개정 포함).
   - `tests/Core.Tests/Core.Tests.csproj` 20행의 `docs/script_v0.5.md` 참조를 `docs/script_v0.6.md`로 갱신하고 `DialogueContractTests.cs`가 181행을 검증하도록 업데이트.
2. **`InGame.cs` 퍼즐 완료 및 `OUTRO` 전환 흐름 (`spec_v1.0.md` §5.1·§7.4):**
   - 현재 `Game/InGame/InGame.cs` 50~62행의 임시 `puzzleCard` / `AdvancePlaceholder`를 실제 `PuzzleShell` + P01~P04 뷰로 교체.
   - **본편 `P01~P03` 성공:** `GameState.ReportPuzzleResult` → 해당 스템 `MuteStem` 0.6초 감쇠 → 침실 변화 + **`Pxx.OUTRO` 대화 재생**(클릭/Space) → 다음 퍼즐 전환(성공 시점에 다음 장면 체크포인트 저장, OUTRO 도중 종료 시 다음 장면부터 재개).
   - **본편 `P04` 성공:** 기타(`piano.wav`, 인덱스 3) **유지한 채** `P04.OUTRO` 진행 → 마지막 대사 완료 후 마지막 지문에서 기타 0.6초 감쇠·`Stop()` + 숨소리(`breath.wav`) + **3초 전면 정적**(`E01.001`과 동일 이벤트, 중복 실행 금지) → `E01` 첫 대사 `"……조용하구나."` 1회 출력 → 암전 3초 → `T1`.
   - **재도전(`Practice`) 모드:** `OUTRO`·`E01` 생략, 입장 편성 유지, `progress.json` 불변.
3. **`WaveformHud.cs` 악기 표시 갱신:**
   - 스템 표시명·아이콘: `0: 태엽 종시계(bell)` · `1: 회전식 오르골(box)` · `2: 오카리나(organ)` · `3: 클래식 기타(piano)`.
   - `Art/Final/UI/stem_0~3.png`가 있으면 아이콘 텍스처 사용(상태별 틴트/투명도), 없으면 기존 벡터 도형 폴백.

---

## 4. 기존 핵심 파일 연동 포인트

| 파일 | 역할 / 수정 포인트 |
|---|---|
| `Game/InGame/InGame.cs` | 현재 임시 `puzzleCard`·`AdvancePlaceholder` 위치(L49~63, L113~130, L175~246). 실제 `PuzzleShell`·`RecordsPanel`·`P01~P04` 마운트 및 `P01~P04.OUTRO` 연결 |
| `Game/InGame/BedroomStage.cs` | 이미 완성(배경 + Rigby2D + `aiza_shade.png` + 테이블 + 퍼즐 `_dim`). `PuzzleActive`, `Stopped`, `Aligned` 프로퍼티 유지 |
| `Game/UI/WaveformHud.cs` & `Scenes/Main.tscn` | 높이 `192 → 160` 슬림화(`Scenes/Main.tscn`은 MCP `rql-mutate`), `UI/stem_0~3.png` 슬롯 추가 |
| `Game/Autoload/GameState.cs` & `MusicDirector.cs` | `ReportPuzzleResult(stageId, metric, value)`, `MuteStem(int)`, `BeginFinalSilence(double)` 이미 준비됨 |
| `Game/Debug/Scenarios/FullAutoplayStoryViews.cs` | 현재 `AdvancePuzzleButton` 클릭(L37~49) → 실제 퍼즐 코어 솔버 해답 입력으로 자동 클리어하는 `full_autoplay` 검증으로 확장 |
| `tests/Core.Tests/Core.Tests.csproj` | `Core/**/*.cs` 자동 링크. 새 `tests/Core.Tests/P01~P04Tests.cs` 파일만 추가하면 `verify.sh` 5단계에서 자동 실행 |

---

## 5. 작업 순서 권장안

1. **스킬 열기 (`AGENTS.md` §6):** `puzzle`, `godot-csharp` (UI/씬 작업 시 `godot-ui-control`, `godot-nodes-scenes`, `godot-signals-groups`)
2. **1단계 — 순수 C# 코어 + xUnit 테스트 (`Core/Common/`, `Core/Puzzles/P01~P04/`, `tests/Core.Tests/P01~P04Tests.cs`):**
   - `reference/puzzles/{야!,앗!,어디게,자벌레}.html`의 로직을 순수 C#으로 이식 + P02 중간 전원 일치 즉시 정지 반영.
   - `./scripts/verify.sh` PASS 확인(빌드 경고 0, 신규 퍼즐 테스트 전부 통과).
3. **2단계 — 퍼즐 Godot 뷰 + `PuzzleShell` + `RecordsPanel` + `WaveformHud` 슬림화:**
   - `Game/Puzzles/{PuzzleShell,RecordsPanel,P01Clock,P02Masks,P03Eye,P04Roll}.cs` + `Scenes/Puzzles/P0x*.tscn` (`.tscn`은 MCP `rql-mutate`).
   - `ART_REQUESTS.md` 경로 슬롯 + 고해상도 벡터 폴백 구현.
   - 각 퍼즐 씬 단독 실행(`game-run`) 에러 0·경고 0 + 1920×1200 스크린샷 시각 확인.
4. **3단계 — `InGame.cs` 통합 + `v1.0`/`script_v0.6` (`data/dialogue.json`, `P01~P04.OUTRO`) + `full_autoplay` 검증:**
   - `./scripts/verify.sh` PASS + MCP `script-build` 0 warnings + CLI `ScenarioRunner.tscn` 전 시나리오 통과.
   - `docs/HANDOFF.md` 갱신 후 사용자 보고.

---

## 6. 잊지 말아야 할 프로젝트 제약 (`AGENTS.md`)

- **보호 구역 절대 수정 금지:** `addons/`, `scripts/verify.sh`, `scripts/protected.sha256`, `.csproj`의 MCP NuGet 참조 줄, `.mcp.json` 등, `docs/spec_v0.2.md`, `docs/script_v0.4.md`, `reference/puzzles/*`
- **도구 소유권:** `.cs`·JSON·문서 = 파일 도구 / `.tscn`·`project.godot`·`.tres` = MCP `rql-mutate`
- **규약:** `Core/`에 Godot 참조 금지, Unity API 금지, GDScript 금지, 게임 제목 `wake up aizathoth`, 캐릭터 이름 `아이자토스`, 기준 해상도 `1920×1200`, 대사 음성 없음
- **검증 명령:**
  ```bash
  ./scripts/verify.sh
  /Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . --fixed-fps 60 --quit-after 6600 res://Scenes/Debug/ScenarioRunner.tscn
  ```
