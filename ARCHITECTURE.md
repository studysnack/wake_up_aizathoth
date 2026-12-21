# ARCHITECTURE.md — wake_up_aizathoth

최종 기획서 v1.0(`docs/spec_v1.0.md` §7, 원문 v0.2 보존)의 책임 분리·진행 데이터 계약을 Godot 4.8 C# 프로젝트 구조로 옮긴 설계다. 이 문서는 **설계만** 담는다. 진행 상태는 `docs/HANDOFF.md`, 마일스톤별 Pass 조건은 `docs/MILESTONES.md`에 있다.

## 1. 런타임 구조

```
Main.tscn (메인 씬, run/main_scene)
└─ Main (Node, Main.cs)
   ├─ SceneRouter (Node, SceneRouter.cs)    장면 ID·모드 관리, 화면 교체, 전환 중 입력 차단
   ├─ ScreenHost (Control, 1920×1200 전체)    현재 화면 하나만 자식으로 둔다
   ├─ Hud (CanvasLayer 10)                   WaveformHud (악기 아이콘 4개 + 파형 4줄)
   ├─ Overlay (CanvasLayer 20)               PauseMenu, SettingsPanel, ConfirmDialog, RecordsPanel
   └─ InputBlocker (CanvasLayer 100 > Control, MouseFilter=Stop)  전환·결과 연출·최종 정적 중 전면 차단

Autoload (project.godot, MCP로 등록. 등록 순서 = 아래 순서)
1. GameState     (Game/Autoload/GameState.cs)   진행·설정·기록 상태 보유, SaveStore로 저장
2. MusicDirector (Game/Autoload/MusicDirector.cs) 4스템 동기 재생, 개별 페이드, 3초 정적, 파형 신호
```

**화면(물리 씬) 3개 ↔ 장면 ID 12개** (사용자 구상 2026-12-19, HANDOFF D-19)

| 화면 | 씬 파일 | 담는 장면 ID | 구성 |
|---|---|---|---|
| 메인 페이지 | `Scenes/Title/Title.tscn` | T0, T1 | 시작 배경 이미지(`TitleBackground`), 캐릭터 슬롯(`CharacterSlot`, T0 잠듦 / T1 눈 뜸), 한쪽 세로 메뉴, 설정·제작진·퍼즐 다시 보기 |
| 초반 스토리 컷신 | `Scenes/Story/OpeningCutscene.tscn` | C01, C02 | 자동 진행 컷신(독백 자막, 연출 컷), 일시정지·건너뛰기 |
| 인게임 | `Scenes/InGame/InGame.tscn` | D01, D02, D03, P01~P04(+`OUTRO`), E01 | 침실 무대(책장 방 배경, 아이자토스 캐릭터, 앞쪽 나무 테이블) 위에 `DialogueLayer`(D01~D03, P01~P04.OUTRO, E01 대사), `PuzzleLayer`(P01~P04 판, 시작할 때 화면 전환 없이 끼움), 침실 변화 연출, E01 암전 |

- `SceneRouter`는 장면 ID를 받아 **화면이 바뀔 때만** 씬을 교체한다. 같은 화면 안의 이동(D01→D02→…→P04→E01)은 `InGame` 내부 상태 전환이다. 따라서 캐릭터 리그와 무대가 장면 사이에 유지되고, 침실의 변화가 누적된다(기획서 §5 "소멸은 침실·음악·파형에 누적").
- **`IScreen` 계약:** 세 화면(과 이후 나누는 씬)은 모두 `IScreen`을 구현한다. 메서드는 `Enter(string sceneId, RouteMode mode)`, 신호는 `Finished(string nextSceneId)`이다. `SceneRouter`는 이 계약만 안다. 화면 씬이 아직 없으면(다른 트랙 작업 전) `Scenes/Debug/StubScreen.tscn`(장면 ID 표시 + "다음" 버튼)으로 대체한다. 그래서 트랙끼리 서로의 파일을 기다리지 않는다.
- **에셋 슬롯 원칙:** 화면은 외부 에셋을 **고정 경로에서 런타임에 불러온다**. `ResourceLoader.Exists(path)`가 거짓이면 플레이스홀더(도형·색)를 쓴다. 그래서 에셋이 도착하면 같은 경로에 넣기만 하면 되고 코드는 바꾸지 않는다. 경로와 요구 사항은 §10을 따른다.
- **모드**는 `Story`(본편)와 `Practice`(엔딩 후 퍼즐 다시 보기) 두 가지다. `Practice`는 `progress.json`을 절대 쓰지 않는다(§5.3).
- 화면 전환은 `SceneRouter.GoTo(string sceneId, RouteMode mode)` 하나로만 한다. 전환 중에는 `InputBlocker`를 켜고, 중복 호출은 무시하고 로그를 남긴다.
- 결과 연출, 모달, 최종 정적 중에는 판 입력을 막는다(기획서 §4.1, §4.2, §6).

## 2. 폴더 · 네임스페이스 구조 (기획서 §7.1)

루트 네임스페이스는 `WakeUpAizathoth`이다(어셈블리 이름은 `wake_up_aizathoth`). 폴더와 네임스페이스는 1:1로 대응한다.

```
res://
├─ project.godot / wake_up_aizathoth.csproj / .sln      (csproj의 MCP 참조 줄은 보호 구역)
├─ Core/                         ── 순수 C# (Godot 참조 금지, verify.sh 2단계가 검사)
│  ├─ Common/                    WakeUpAizathoth.Core.Common   GridPos, Direction, UndoHistory<T>, Metrics
│  ├─ Puzzles/                   WakeUpAizathoth.Core.Puzzles
│  │  ├─ P01NearestCall/         NearestCallBoard, NearestCallState, NearestCallPuzzle, NearestCallSolver
│  │  ├─ P02MaskExchange/        MaskBoard, MaskState, MaskExchangePuzzle, MaskPathPlanner
│  │  ├─ P03FindObserver/        ObserverBoard, Photo, FindObserverPuzzle, UniqueSolutionValidator
│  │  └─ P04FoldScore/           FoldBoard, FoldMath, FoldScorePuzzle, FoldSolver
│  ├─ Progress/                  WakeUpAizathoth.Core.Progress  StoryOrder, ArrangementRules, ManifestModel, SaveModels
│  └─ Story/                     WakeUpAizathoth.Core.Story     DialogueModel, StoryCursor(진행·선택지·읽음 상태)
├─ Game/                        ── Godot 계층 (public partial class). `Scripts/`가 아니다: macOS에서 보호 구역 `scripts/`와 같은 폴더가 된다(D-22)
│  ├─ Autoload/                  WakeUpAizathoth.Game           GameState, MusicDirector
│  ├─ Main/                      WakeUpAizathoth.Game.Main      Main, SceneRouter, SaveStore(user:// 입출력)
│  ├─ Story/                     WakeUpAizathoth.Game.Story     StoryPlayer, OpeningCutscene, DialoguePanel, ChoiceList, HistoryPanel
│  ├─ InGame/                    WakeUpAizathoth.Game.InGame    InGame(침실 무대·레이어 관리), BedroomStage(누적 변화), EndingSequence
│  ├─ Characters/                WakeUpAizathoth.Game.Characters CharacterRig(리그 래퍼, §10.3), PlaceholderRig
│  ├─ Puzzles/                   WakeUpAizathoth.Game.Puzzles   PuzzleShell, RecordsPanel, P01Clock, P02Masks, P03Eye, P04Roll
│  ├─ UI/                        WakeUpAizathoth.Game.UI        TitleScreen, SettingsPanel, PauseMenu, ConfirmDialog, WaveformHud, CreditsPanel
│  └─ Debug/                     WakeUpAizathoth.Game.Debug     MusicTestBench, ScenarioRunner (개발 전용 씬에서만 사용)
├─ Scenes/                       Main.tscn, Title/Title.tscn, Story/OpeningCutscene.tscn, InGame/InGame.tscn,
│                                Characters/AzathothRig.tscn, Puzzles/, UI/, Debug/   (.tscn은 MCP로만 수정)
├─ data/                         game_manifest.json, dialogue.json                   (§5)
├─ Audio/Stems/                  bell.wav, box.wav, organ.wav, piano.wav (M1 임시 → M5 최종)
├─ Audio/Sfx/                    breath.wav, shift_chime.wav 등
├─ Art/Placeholder/              도형·색·문양 플레이스홀더 (M2~M4)
├─ Art/Incoming/                 사용자가 넣는 원본 에셋 보관(가공 전, 에이전트 수정 금지) — §10
├─ Art/Final/Backgrounds/        title_bg.png 등 (게임이 읽는 고정 경로) — §10.2
├─ Art/Final/Characters/Azathoth/ 리그 원본에서 만든 게임용 파일 — §10.3
├─ Fonts/                        한글 글꼴 (M4, 라이선스 확인 후)
├─ tools/                        .gdignore + 오프라인 생성 스크립트 (M1 임시 WAV 생성기)
├─ reference/puzzles/            .gdignore + 사용자가 제공할 퍼즐 "간단 구현" 파일 (읽기 전용 참고, 빌드 제외) — §11
├─ docs/puzzles/                 사용자가 제공할 퍼즐 설명 파일 (원문 보존, 읽기 전용) — §11
└─ tests/                        .gdignore
   └─ Core.Tests/                Core.Tests.csproj (xUnit, net10.0) — Core/**/*.cs를 링크 컴파일
```

- `Core/`는 Godot 프로젝트 csproj에도 기본 glob으로 함께 컴파일된다. 같은 소스를 테스트 프로젝트가 링크해 Godot 없이 `dotnet test`로 검증한다(§6).
- `tests/`, `tools/`, `reference/`, `Art/Incoming/`에는 `.gdignore`를 둬서 Godot 에디터가 스캔·임포트하지 않게 한다. Godot csproj에는 `<Compile Remove="tests/**;tools/**;reference/**" />`를 넣어 그 아래 `.cs`가 게임 어셈블리에 섞이지 않게 한다. 이 줄은 2026-12-19 분업 세팅 때 미리 넣었다. 보호 구역(MCP 참조 줄)은 아니다.
- 씬 분할: §1의 화면 3개는 **최소 단위**다. 필요하면 더 나눠도 된다(사용자 허용). 예: 퍼즐 판마다 별도 `.tscn`, E01 컷 삽입을 별도 씬으로. 나눌 때는 `IScreen` 계약(§1)과 파일 소유권(MILESTONES §트랙 배치)을 지키고, 새 씬 경로를 HANDOFF의 자기 트랙 절에 적는다.

## 3. 장면 흐름과 상태 기계

```
T0 ─게임 시작→ C01 ─자동→ C02 ─자동→ D01 ─①→ D02 ─①→ D03 ─마지막 문장→ P01 → P01.OUTRO → P02 → P02.OUTRO → P03 → P03.OUTRO → P04 → P04.OUTRO
   └─이어하기→ checkpoint_id 장면의 처음 / 미완료 퍼즐의 초기 배치        C01·C02 건너뛰기 확인 → D01
P01~P03 성공(본편) → 해당 스템 0.6초 감쇠 → 침실 대화(Pxx.OUTRO, 클릭·Space) → 다음 퍼즐 자동 전환 (성공 시 다음 장면 체크포인트 저장, OUTRO 중 종료 시 다음 장면부터 재개)
P04 성공(본편) → 기타(`piano.wav`) 유지한 채 P04.OUTRO 진행 → 마지막 지문에서 기타 0.6초 감쇠·Stop() + 숨소리 + 3초 전면 정적(E01.001과 동일 이벤트, 중복 금지) → E01(첫 대사 "……조용하구나." 1회 출력, 클릭) → 암전 3초(자동) → ending_seen 저장 → T1
재도전(Practice) 모드: OUTRO·E01 생략, 입장 당시 편성 유지, T1 상태·progress.json 불변
```

- D01의 ②·③과 D02의 ②·③은 답변 분기를 읽은 뒤 같은 선택지 목록으로 돌아간다. 읽은 항목은 흐리게 표시하되 다시 고를 수 있다. 숫자키 1~3을 지원한다.
- 체크포인트는 1개 슬롯이다. `checkpoint_id`는 `story_order`의 ID이고, 장면에 들어갈 때 갱신한다. 이어하기는 그 장면의 처음(퍼즐이면 초기 배치)에서 시작한다.
- Esc는 열린 창부터 닫는다. 열린 창이 없으면 일시정지(계속 / 설정 / 타이틀로)를 연다. 타이틀로 갈 때는 "현재 판은 처음부터 다시 시작합니다"를 확인받는다.

## 4. 음악 시스템 (기획서 §6)

| 항목 | 설계 |
|---|---|
| 재생기 | `MusicDirector`(Autoload, `Node`)에 `AudioStreamPlayer` 1개. `Stream = AudioStreamSynchronized`(`StreamCount = 4`), `Bus = "Music"` |
| 스템 | `SetSyncStream(i, wav)`, 파일명·인덱스 유지(`0: bell.wav` / `1: box.wav` / `2: organ.wav` / `3: piano.wav`), 플레이어 표시명 = **태엽 종시계 · 회전식 오르골 · 오카리나 · 클래식 기타**(D-29). 4개 WAV는 샘플 수가 같고, 임포트 `loop_mode = Forward` |
| 버스 | `Master` 아래 `Music`, `SFX` (`default_bus_layout.tres`, MCP로 생성) |
| 소멸 | `MuteStem(int i)`: 입력 잠금 → 선형 게인 1.0→0.0을 0.6초 Tween(`TweenMethod`). 매 단계 `SetSyncStreamVolume(i, Mathf.LinearToDb(Mathf.Max(gain, 0.0001f)))`, 끝값 −80 dB. `StemGainChanged(i, gain)` 신호로 파형 높이를 같은 게인으로 감쇠. P01~P03은 성공 즉시, **본편 P04는 `P04.OUTRO` 마지막 대사 완료 후** 감쇠 |
| 중복 무시 | 이미 0이거나 페이드 중인 스템에 대한 `MuteStem`은 무시하고 `MUSIC_DUPLICATE_IGNORED stem=i`를 로그로 남긴다 |
| 편성 적용 | `ApplyArrangement(int[] mask)`: 장면 진입 시 즉시 적용한다(페이드 없음). 재생 위치는 리셋하지 않는다(재시작 없음) |
| 최종 정적 | 본편 P04 `P04.OUTRO` 마지막 대사 완료 → 기타(`piano.wav`) 감쇠 0.6초 → `Stop()` → 숨소리(SFX) → `BeginFinalSilence(3.0)`: 음량 설정과 무관한 `SceneTreeTimer` 3초. 그동안 BGM·SFX·UI 입력을 전면 차단한다. 끝나면 `FinalSilenceFinished` 신호. `P04.OUTRO` 마지막 지문과 `E01.001`은 동일 이벤트로 1회만 실행. E01·T1에서는 음악을 재개하지 않는다 |
| 볼륨 설정 | 설정의 음악 슬라이더는 `Music` 버스 볼륨만 바꾼다. 소멸한 스템은 되살아나지 않는다 |

**장면별 편성 (§6, `[bell, box, organ, piano]`):** T0 `[1,1,1,1]`, C01 `[0,0,0,1]`, C02·D01·D02·D03·P01 `[1,1,1,1]`, P02 `[0,1,1,1]`, P03 `[0,0,1,1]`, P04 `[0,0,0,1]`, E01·T1 `[0,0,0,0]`.

## 5. 데이터 계약

### 5.1 `res://data/game_manifest.json` (기획서 §7.2 원문 계약, M1에서 생성)

기획서 §7.2의 JSON을 **그대로** 쓴다. 키, 값, 순서를 바꾸지 않는다.

```json
{"schema_version":1,
 "story_order":["T0","C01","C02","D01","D02","D03","P01","P02","P03","P04","E01","T1"],
 "stems":["bell","box","organ","piano"],
 "stages":[{"id":"P01","logic":"nearest_call","mute":0,"on_enter":[1,1,1,1],"metric":"calls","next":"P02"}, "…P02~P04 (§7.2 원문)…"],
 "ending":{"on_enter":[0,0,0,0],"silence_seconds":3,"blackout_seconds":3},
 "runtime_llm":false}
```

- **추가 키 제안 (사용자 확인 대기, HANDOFF Q-08):** 퍼즐이 아닌 장면의 편성은 §7.2에 없다. 그래서 `"scene_music": {"T0":[1,1,1,1],"C01":[0,0,0,1],"C02":[1,1,1,1],"D01":[1,1,1,1],"D02":[1,1,1,1],"D03":[1,1,1,1],"E01":[0,0,0,0],"T1":[0,0,0,0]}`를 **추가만** 한다(기존 키 불변, `schema_version` 1 유지). 승인 전까지는 같은 표를 `Core/Progress/ArrangementRules`의 상수로 둔다.
- 계약 테스트(M3): `story_order` 12개, `stages[].mute`가 0~3을 한 번씩 쓰는지, `on_enter`가 §6 표와 같은지 검사한다.

### 5.2 `res://data/dialogue.json` (M4에서 생성)

출처는 `docs/script_v0.6.md` 부록 B다(원문 `v0.4` 보존, D-28·D-29. 현행 `data/dialogue.json`은 `v0.5` 기준이며 차기 구현 플랜에서 `v0.6`의 §6.2 개정 지문 및 `P01~P04.OUTRO`로 갱신한다). **모든 `text`는 원문과 정확히 같아야 한다**(계약 테스트로 검사).

| 필드 | 설명 |
|---|---|
| `schema_version` | `1` |
| `source` | `"docs/script_v0.6.md"` (코드 반영 전 현행 `"docs/script_v0.5.md"`) |
| `speakers` | `{"protagonist":{"display":"주인공"},"azathoth":{"display":"아이자토스"}}` |
| `scenes[]` | `{ "id", "mode", "entries", "branches", "next" }` — `mode`: `cutscene`(자동 진행: C01, C02) / `dialogue`(클릭: D01~D03, `P01.OUTRO`~`P04.OUTRO`) / `ending`(E01) / `puzzle_notes`(P01~P04의 BREAK·BEDROOM 연출). `P01~P04.OUTRO`는 별도 `story_order` ID나 저장 스키마를 추가하지 않는다(`spec_v1.0.md` §7.4) |
| `entries[]` | `{ "id", "type", "speaker"?, "text", "cue"? }` — `type`: `line` / `monologue` / `direction` / `choice`. `id`는 부록 B의 ID. `direction`의 `text`는 대괄호까지 원문 그대로 두고 화면에는 표시하지 않는다. `cue`는 구현자가 붙이는 연출 키(예: `"sfx:shift_chime"`, `"music:arrangement"`) |
| `choice.options[]` | `{ "id", "key": 1~3, "text", "branch", "then" }` — `text`는 원문에서 `〔진행 → …〕` 꼬리표만 뺀 것. `then`은 분기를 끝낸 뒤 갈 곳(`"D02"` 또는 자기 선택지 `"D01.CH1"`) |
| `branches` | `{ "D01.CH1.B1": [entries…] }` — 부록 B의 `flow` 행(`[D02로 진행.]`)은 넣지 않고 `then`으로 표현한다 |

샘플 (3줄):
```json
{"id":"D01.002","type":"line","speaker":"protagonist","text":"……저기요."}
{"id":"D01.CH1","type":"choice","options":[{"id":"D01.CH1.1","key":1,"text":"당신을 깨우러 왔습니다.","branch":"D01.CH1.B1","then":"D02"},{"id":"D01.CH1.2","key":2,"text":"여기가 어디인지 알고 싶습니다.","branch":"D01.CH1.B2","then":"D01.CH1"}]}
{"id":"E01.001","type":"direction","text":"[기타의 마지막 현 진동이 잦아든다. ‘고장 기록’ 아이콘과 네 줄의 파형이 사라진다. 아이자토스가 짧게 숨을 들이마신다. 3초간 정적.]","cue":"final_silence"}
```

- **대사 음성 없음 (D-25):** 대사·독백을 소리로 읽어 주지 않는다. 음성 파일·TTS·`Voice` 버스·음성 음량 설정·립싱크를 만들지 않는다. 진행 속도는 설정의 대사 속도(`text_speed_cps`)와 클릭으로만 정한다. 대본의 연기 지시(`direction`)는 화면 연출과 리그 큐(`rig:*`)의 근거로만 쓴다. 아이자토스의 `talk_sleepy`는 음성과 동기화하지 않는 시각 동작이다. 효과음(SFX)과 음악은 그대로다.
- 독백(`monologue`)은 이름표 없이 자막형으로 표시한다(기본값). 대사(`line`)는 하단 이름·대사창에 표시한다.
- 대화 기록에는 읽은 `line` / `monologue`만 표시한다. 타자기 효과는 첫 입력에 현재 문장을 완성하고, 다음 입력에 다음 줄로 넘어간다.

### 5.3 저장 (`user://`, 기획서 §7.1 "분리 저장")

세 파일로 나누고, 각 파일은 임시 파일에 쓴 뒤 이름을 바꾸는 원자적 쓰기로 저장한다(`save-systems` 스킬). 읽기에 실패하거나 `schema_version`이 맞지 않으면 기본값으로 시작하고 `PushWarning`을 남긴다.

| 파일 | 내용 | 쓰는 주체 |
|---|---|---|
| `user://progress.json` | `{"schema_version":1,"checkpoint_id":null,"ending_seen":false}` | Story 모드의 장면 진입, 엔딩 |
| `user://records.json` | `{"schema_version":1,"best_metrics":{"P01":{"calls":null},"P02":{"swaps":null},"P03":{"misses":null},"P03_hell":{"misses":null},"P04":{"moves":null}}}` | 퍼즐 완료(Story·Practice). `P03_hell`은 M5 키를 미리 확보한 것 |
| `user://settings.json` | `{"schema_version":1,"master":1.0,"music":0.8,"sfx":0.8,"text_speed_cps":40,"fullscreen":false,"resolution":"FHD"}` | 설정 창(즉시 적용 + 저장) |

- "게임 시작"으로 새 회차를 시작하면 `checkpoint_id`만 초기화한다. `ending_seen`과 `records`는 유지한다.

## 6. 순수 C# 코어와 `dotnet test` 분리 (기획서 §5, M2)

### 6.1 프로젝트 구성
- `tests/Core.Tests/Core.Tests.csproj`: `net10.0`, xUnit(`dotnet new xunit` 템플릿의 기본 패키지 버전. 확정 버전은 HANDOFF에 기록)
  - `<Compile Include="../../Core/**/*.cs" Link="Core/%(RecursiveDir)%(Filename)%(Extension)" />`
  - 계약 테스트용 `data/*.json`, `docs/script_v0.6.md`(현행 `v0.5`)는 `<None Include=… CopyToOutputDirectory="PreserveNewest" />`로 복사하거나 저장소 루트 상대 경로로 읽는다.
- 테스트 프로젝트는 `.sln`에 **넣지 않는다**. Godot 에디터와 내보내기 빌드에 섞이지 않게 하기 위해서다. `verify.sh` 5단계가 `dotnet test tests/Core.Tests/Core.Tests.csproj`를 따로 실행한다.
- Godot csproj의 `<Compile Remove="tests/**;tools/**;reference/**" />`와 `.gitignore`의 `tests/**/bin/`, `tests/**/obj/`는 2026-12-19 분업 세팅 때 **이미 반영했다**. 테스트 프로젝트를 처음 만드는 트랙(1단계 트랙 B, M4-a)은 `tests/.gdignore`가 있는지만 확인한다.

### 6.2 코어 API 윤곽 (구현 시 이름 유지, 세부 시그니처는 자유)
- 공통: 모든 퍼즐은 불변 상태 + `Apply(move) → Result(events)`로 동작한다. `UndoHistory<TState>`는 이동 직전의 전체 상태와 집계를 스냅숏으로 저장하고, 이력이 없으면 `CanUndo = false`다. `Restart()`는 초기 배치로 돌아간다.
- P01 `NearestCallPuzzle`: `TryCall(cell)` → `Moved(ringer, path)` / `NoResponse(Tie | Unreachable | Occupied)`. 이동했을 때만 `Calls += 1`이다. `ResponderMap()`은 영역 보기용으로 칸마다 응답자 또는 동률을 돌려준다. `NearestCallSolver.Solve(state)`는 위치 튜플 BFS로 `(MinCalls, WaysCapped2, FirstCell)`을 돌려준다.
- P02 `MaskExchangePuzzle`: `PlanPath(target)`은 동일 길이일 때 **위→오른쪽→아래→왼쪽** 우선 BFS다. `Move(target)`은 칸마다 판정해, 조명 밖에서 안으로 들어설 때 교환하고 `Swaps += 1`, 전원이 일치하면 즉시 정지한다. 되돌리기 한 번은 클릭 한 번의 경로 전체를 복원한다.
- P03 `FindObserverPuzzle`: `Photo.Take(board, pos, dir)`는 좌·중·우 3열 × 깊이 4칸에서 열마다 첫 석상만 담는다(판 밖은 바닥). `UniqueSolutionValidator.Count(board, photo)`가 1인 문제만 채택한다. `Guess(cell)` → `Correct` / `Wrong`(같은 사진 유지, 그 칸 재입력 차단) / `Failed`(누적 3오답) / `Solved`(5정답). `Retry()`는 0승 0실수로 돌아간다.
- P04 `FoldScorePuzzle`: `FoldMath.Coord(i, w)`는 `r=(i-1)/w, c=(i-1)%w`, 짝수 행 `x=c`, 홀수 행 `x=w-1-c`다. 맨해튼 거리가 1이면 인접이다. `SetWidth(w)`는 무료이고 현재 박을 유지한다. `MoveTo(i)`는 접힌 판에서만, 인접하고 구멍이 아닐 때만 가능하며 `Moves += 1`이다.

### 6.3 §5 검증판 → 필수 자동 테스트 (M2 Pass 조건, 이름 고정 — 잠정: §11 퍼즐 파일 확정 시 재검토)

| 테스트 이름 | 검증 내용 (기획서 §5) |
|---|---|
| `P01_VerificationBoard_UniqueShortest_8_2_6_0` | T자 판(0~6 가로, 3 아래 7·8), 누렁 1→6, 검은 2→0. 솔버 최소 호출 4회, 경로 수 1, 순서 8,2,6,0 |
| `P01_TieAfter8_Press6_NoResponse` | 8 호출 직후 6: 두 종지기 모두 5칸 → 이동 없음, 집계 없음 |
| `P01_HomeRingerStillResponds_And_ForeignPedestalAllowed` | 집에 들어간 종지기도 응답하고, 남의 받침대에 서는 것도 허용 |
| `P01_UndoRestoresStateAndCount` | 되돌리기 시 위치와 횟수 복원, 이력이 없으면 비활성 |
| `P01_SolverHint_FirstCell_And_UniqueFlag` | 다음 호출 힌트 = 최소 해의 첫 칸, 유일할 때만 "가장 짧은 길은 딱 하나" |
| `P02_Example_RedBlueRed_MatchesIn3` | 인형(나·빨강·파랑), 가면(노랑·파랑·빨강), 빨강→파랑→빨강 진입 → 3회 만에 일치 |
| `P02_PathPriority_Up_Right_Down_Left` | 같은 길이 경로의 우선순위 |
| `P02_SameLightFree_ReentrySwapsAgain` | 같은 조명 안 이동은 무료, 나갔다 들어오면 다시 교환(중복 진입) |
| `P02_StopsImmediatelyWhenAllMatch` | 경로 중간에 전원 일치 → 즉시 정지 |
| `P02_UndoRestoresWholeClickPath` | 취소 한 번 = 클릭 한 번의 경로 전체 |
| `P03_VerificationBoard_Answer_2_4_North` | 5×5 판, 사진 (좌1 R, 중2 W, 우1 B) → 정답 (2,4) 북향 |
| `P03_Validator_ExactlyOneSolution` | 위 사진에 대응하는 (빈칸 × 4방향) 위치가 정확히 1개 |
| `P03_Occlusion_FirstStatuePerColumn` | 앞 석상이 뒤 석상을 가림 |
| `P03_OutsideBoardIsFloor` | 판 밖 칸은 바닥으로 처리 |
| `P03_WrongKeepsPhoto_BlocksSameCell_ThreeMissesFail_RetryResets` | 오답 규칙, 3오답 실패, 재도전 0승 0실수 |
| `P03_FiveCorrectSolves` | 5승이면 해결 |
| `P04_CoordFormula_Zigzag` | 구현식(짝수·홀수 행) 표 검사 |
| `P04_VerificationBoard_Unique3_w3_6_w5_15_w4_18` | 18박, 구멍 7·8·10·12, 1→18, 폭 3~6 → 유일한 최단 3회 |
| `P04_WidthChangeFree_KeepsBeat` | 폭 변경은 무료이고 현재 박 유지 |
| `P04_IncompleteLastRow_Adjacency` | 불완전 마지막 행의 인접 판정(예: 폭 4, 18박) |
| `P04_UnfoldedViewIsObservationOnly` | 펼친 상태에서 이동 불가 |

사전 분석(2026-12-19, 프로젝트 밖 임시 스크립트): P01은 종지기끼리 길을 막든 안 막든 유일 해 `8,2,6,0`, 8 다음 6은 동률이다. P03은 일치 위치가 `(2,4,N)` 하나뿐이다. P04는 `w3→6, w5→15, w4→18` 하나뿐이다. **문서 주장과 모두 일치한다.**

## 7. 표시 설정과 Input Map (MCP `rql-mutate`로 설정)

| 설정 | 값 | 시점 |
|---|---|---|
| `display/window/size/viewport_width/height` | **1920 / 1200** (16:10, D-26. M1에서 1280×720으로 설정했던 것을 M3에서 변경) | M1 → M3 |
| `display/window/stretch/mode` / `aspect` | `canvas_items` / `keep`. 실행 중에는 `WindowPlacer.UpdateContentAspect`가 창 모양에 맞춰 바꾼다: 4:3~21:9는 `expand`(1920×1200은 항상 다 보이고 폭이나 높이가 늘어남), 그 밖은 `keep`(레터박스). 새 화면의 배경은 `FullRect`, 1920×1200 좌표로 놓는 것은 `UiKit.PinToStage`를 쓴다(D-35) | M1 → D-35 |
| Autoload | `GameState`, `MusicDirector` (§1 순서) | M1(MusicDirector), M3(GameState) |
| `run/main_scene` | `res://Scenes/Main.tscn` | M3 |
| Input Map | `advance` = Space · `choice_1/2/3` = 1/2/3(+키패드) · `pause` = Escape. 마우스 클릭은 각 Control의 `GuiInput`에서 처리 | M3(pause) / M4(advance, choice) |

## 8. 마일스톤별 스킬 매핑 (이 프로젝트의 라우터)

설치된 스킬만 쓴다(AGENTS.md §6). **주 스킬**은 작업 시작 전에 반드시 연다. **보조 스킬**은 해당 문제가 생길 때 연다.

| 마일스톤 | 주 스킬 | 보조 스킬 | Godot MCP 도구 | 미설치·주의 |
|---|---|---|---|---|
| **M1** 음악·파형 | `godot-csharp`, `godot-nodes-scenes`(Autoload) | `godot-signals-groups`(완료 신호·중복 무시), `godot-animation`(Tween 게인 보간), `godot-ui-control`(파형 HUD) | `rql-mutate`(버스 레이아웃, Autoload, 해상도, WAV 루프 임포트), `script-build`, `game-run`, `rql-query`, `screenshot-viewport` | `godot-audio`·`audio-design` 미설치 → `AudioStreamSynchronized`는 Godot 4.8 클래스 레퍼런스 기준 |
| **M2** 순수 코어·테스트·도형 프로토 | `puzzle`, `godot-csharp` | `godot-ui-control`, `godot-nodes-scenes`, `godot-signals-groups`, `godot-resources`(판 데이터를 `.tres`로 둘 때만) | `rql-mutate`(프로토 씬), `script-build`, `game-run`, `screenshot-viewport` | `godot-gdscript-headless-testing`은 GDScript용이라 쓰지 않는다 → `dotnet test` |
| **M3** 라우터·저장·메뉴 | `save-systems`, `godot-nodes-scenes`(SceneRouter) | `game-ui-ux`(메뉴 흐름·확인창), `godot-ui-control`(설정·포커스), `godot-signals-groups` | `rql-mutate`(메인 씬, Autoload, Input Map), `game-run`, `screenshot-viewport` | — |
| **M4** 대본·컷신·엔딩 | `godot-csharp`, `godot-animation`(타자기·컷신·암전) | `godot-ui-control`(대사창·선택지·기록), `game-ui-ux`, `godot-signals-groups`, `game-feel`(침실 연출) | `rql-mutate`, `game-run`, `screenshot-viewport` | `dialogue-systems` 미설치 → 자체 JSON(§5.2) |
| **M5** 교체·지옥 모드·기록·출시 | `godot-export`(데스크톱), `puzzle`(좌우 반전 유일해 검증) | `game-feel`, `game-ui-ux`(최고 기록 UI), `godot-animation`, `godot-ui-control` | `game-run`, `screenshot-*` | 최종 에셋은 사용자가 제공한다(`create-game-assets` 미설치). C# 웹 내보내기 불가 |

## 9. 검증 파이프라인

1. `./scripts/verify.sh` — 보호 구역 → 규약(Core 순수성, Unity API) → JSON 문법 → `dotnet build wake_up_aizathoth.csproj --nologo -v minimal`(실패 시 마지막 30줄) → `dotnet test`(M2 이후). 종료 코드 0이 통과다.
2. MCP `script-build` → `game-run`(대상 씬, 초 단위). 에러 0, 경고 0, 그리고 고정 접두어 로그(`docs/MILESTONES.md`)를 확인한다.
3. 시나리오 자동 진행: `Scenes/Debug/ScenarioRunner.tscn`(M3~)이 `[Export]`로 지정한 시나리오를 실행하고 `ROUTE`, `MUSIC`, `INPUT_BLOCKED` 로그를 남긴다. 이 로그로 결정론적 판정을 한다.
4. 스크린샷은 사람 검토용 증거로만 쓴다.

## 10. 외부 제공 에셋 수령 계획 (시작 배경 이미지, 리깅 캐릭터)

2026-12-19 기준 이미지 에셋은 아직 없다. 사용자가 **시작 배경 이미지**와 **리깅된 캐릭터**를 제공할 예정이다. 그 전까지 모든 화면은 §1의 "에셋 슬롯 원칙"대로 플레이스홀더로 동작하고, 도착하면 코드 변경 없이 교체되도록 만든다.

### 10.1 수령 절차
1. 사용자가 원본을 `Art/Incoming/<날짜>_<이름>/`에 넣어 `main`에 커밋한다(`.gdignore` 폴더라 Godot이 임포트하지 않는다). 에이전트는 이 폴더의 파일을 **수정·삭제하지 않는다.**
2. 담당 트랙(MILESTONES §트랙 배치)이 원본을 확인하고 아래 수령 점검표를 HANDOFF 자기 절에 기록한다. 점검표에 빈칸이 있으면 사용자에게 묻는다.
3. 게임용 파일을 §10.2·§10.3의 **고정 경로**에 만든다(복사·변환). 임포트 옵션은 MCP로 설정한다.
4. 라이선스와 제작자 표기를 `docs/CREDITS.md`(최초 수령 시 생성)에 적는다. 제작진 화면이 이 파일을 근거로 한다.

**수령 점검표:** 파일 형식, 픽셀 크기, 투명 여부, 원본 툴과 버전, 라이선스·제작자, 의도한 화면, (리그) 포함된 애니메이션 목록과 이름, 기준 해상도에서의 크기·피벗

### 10.2 시작 배경 이미지 → 메인 페이지
| 항목 | 값 |
|---|---|
| 게임 경로 | `res://Art/Final/Backgrounds/title_bg.png` (형식이 다르면 확장자만 바꾸고 HANDOFF에 기록) |
| 권장 규격 | **16:10, 최소 1920×1200, 권장 2560×1600**(D-26). 비율이 다르면 `TextureRect`의 `StretchMode = KeepAspectCovered`로 채운다(잘림 허용) |
| 사용처 | `Title.tscn`의 `TitleBackground`(`TextureRect`, 전체 화면, 최하단). T0·T1 공용이다. T1의 차이(아이자토스가 눈을 뜸)는 캐릭터 슬롯이 표현한다 |
| 레이아웃 제약 | 기획서 §4.1에 따라 세로 메뉴는 화면 한쪽에 둔다. 중앙의 아이자토스와 네 악기를 가리지 않는다. 배경의 시각적 중심이 중앙이 아니면 메뉴 쪽을 HANDOFF에서 확정한다(Q-16) |
| 플레이스홀더 | 짙은 남색 그라데이션 `ColorRect` + "BACKGROUND" 라벨 |
| 담당 | 트랙 A (메인 페이지 소유, M3 이후 언제든) |

### 10.3 리깅된 캐릭터 → `CharacterRig` 래퍼
리그 형식(Godot `Skeleton2D`/`Bone2D`, Spine, Live2D, DragonBones 등)은 아직 모른다(Q-15). 형식에 따라 필요한 플러그인과 C# 연동 방식이 크게 다르다. 그래서 **게임 코드는 리그를 직접 부르지 않고 래퍼 하나만 거친다.**

- `Scenes/Characters/AzathothRig.tscn` — 루트 `CharacterRig`(`Node2D`, `Game/Characters/CharacterRig.cs`). 공개 API는 `Play(string state)`, `HasState(string state)`, 신호 `StateFinished(string state)`이다.
- 실제 리그는 이 씬의 자식으로 들어간다. 래퍼가 아래 **상태 이름**을 리그의 애니메이션 이름에 매핑한다(매핑표는 래퍼의 `[Export] Godot.Collections.Dictionary<string, string>`).
- 리그가 없으면 `PlaceholderRig`(도형 + `AnimationPlayer`)가 같은 상태 이름으로 동작한다. `Title.tscn`(트랙 A)과 `InGame.tscn`(트랙 B)은 `res://Scenes/Characters/AzathothRig.tscn`을 런타임에 불러오고, 없으면 플레이스홀더를 쓴다.
- **형식별 영향 (Q-15 답에 따라):**
  - `Skeleton2D`/`Bone2D`(Godot 씬): 추가 의존성이 없어 바로 통합할 수 있다.
  - Spine: spine-godot의 C# 지원 에디터 빌드가 필요하다. 엔진 바이너리를 교체해야 하므로 사용자 승인 필요.
  - Live2D: GDExtension(GDCubism 등)을 `Call()`로 연동하므로 사용자 승인 필요.
  - 그 밖의 형식: 변환 경로를 제안하고 멈춘다.
- 대본에서 뽑은 **필수 상태 이름**(아이자토스 기준. 대본 줄 ID는 `docs/script_v0.6.md` 부록 B):

| 상태 | 근거 (줄 ID) | 비고 |
|---|---|---|
| `sleep_idle` | T0, D01.001 ("대화 내내 눈을 감고 있다") | 기본 루프, 숨쉬기 |
| `talk_sleepy` | D01~D03 아이자토스 대사 | 눈 감은 채 말하기(입·고개) |
| `yawn` | D02.013 | |
| `finger_flick` | D03.001, E01.004 | 악기를 부르는 손짓(같은 동작) |
| `pull_blanket` | D03.020 | |
| `turn_over` | D03.026 | 돌아눕기 → P01 시작 |
| `tap_small_bell` | P01.BEDROOM | |
| `hand_out_beat` | E01.002 | 이불 밖으로 손, 박자 따라 까딱 → 종 차례에 멈춤 |
| `breath_in` | P04.BEDROOM | 숨소리 SFX와 동기 |
| `eyes_open` | E01.009 | 처음으로 눈 뜸(1회) |
| `awake_gaze` | T1 | 눈 뜬 채 주인공이 있던 자리를 바라봄(루프) |

- 제공 캐릭터가 아이자토스가 아니거나(예: 주인공) 여러 명이면, 같은 방식으로 `<Name>Rig.tscn`을 추가한다. 상태 목록은 대본에서 다시 뽑아 이 표에 덧붙인다(Q-15).
- `dialogue.json`의 `direction` 항목에 `"cue":"rig:yawn"`처럼 상태 이름을 붙인다. M4 계약 테스트가 모든 `rig:*` 큐가 위 상태 목록 안에 있는지 검사한다.
- 담당: 트랙 B (`Scenes/Characters/`, `Game/Characters/`, `Art/Final/Characters/`)

## 11. 퍼즐 설명·참고 구현 파일 수령 계획

사용자가 **어떤 퍼즐을 넣을지 설명한 파일**과 **간단히 구현한 파일**을 나중에 제공한다(2026-12-19 예고). 이 파일들은 기획서 §5(검증판 4종 포함)를 바꾸거나 보완할 수 있다.

1. 설명 파일은 `docs/puzzles/`에 원문 그대로 보존한다(파일명 유지, 상단에 수령일 주석만 추가). 참고 구현은 `reference/puzzles/`에 원본 그대로 둔다(빌드 제외, Godot 스캔 제외). 에이전트는 둘 다 **수정하지 않는다.**
2. 받은 쪽 트랙(기본은 트랙 B)이 기획서 §5·ARCHITECTURE §6과 **차이표**(퍼즐 종류, 규칙, 검증판, 집계, 악기·법칙 대응)를 HANDOFF에 작성한다. 이어서 사용자에게 우선순위를 확인한다(Q-18). **확인 전에는 M2 코어를 시작하지 않는다.**
3. 참고 구현이 다른 언어나 엔진이면 로직만 `Core/Puzzles/`의 순수 C#으로 옮긴다. 참고 구현의 출력은 테스트의 **기대값 근거**로 쓸 수 있다. 근거로 쓸 때는 어떤 입력으로 얻었는지 테스트 주석에 남긴다.
4. 확정되면 §6.2(API 윤곽)와 §6.3(필수 테스트 표)을 갱신한다. 이 문서는 트랙 작업 중 수정 금지이므로, 사용자가 `main`에서 반영하거나 반영을 요청한다. 퍼즐 개수·순서가 바뀌면 `game_manifest.json`의 `stages`, 대본의 악기 대응까지 영향을 주므로 사용자 확인이 필요하다.

> 현재 §6.3의 필수 테스트 21개는 **기획서 §5 기준 잠정안**이다. §11의 참고 구현 파일과 Q-18 차이표가 확정되면 갱신한다.
