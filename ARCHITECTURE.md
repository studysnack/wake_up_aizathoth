# ARCHITECTURE.md — wake_up_aizathoth

기획서 v0.2 §7(책임 분리, 진행 데이터 계약)을 Godot 4.8 C# 프로젝트 구조로 옮긴 설계다. 이 문서는 **설계만** 담는다. 진행 상태는 `docs/HANDOFF.md`, 마일스톤별 Pass 조건은 `docs/MILESTONES.md`에 있다. 2026-12-19 현재 코드·씬·에셋은 하나도 없다(Pre-production).

## 1. 런타임 구조

```
Main.tscn (메인 씬, run/main_scene)
└─ Main (Node, Main.cs)
   ├─ SceneRouter (Node, SceneRouter.cs)    장면 ID·모드 관리, 화면 교체, 전환 중 입력 차단
   ├─ ScreenHost (Control, 1280×720 전체)    현재 화면 하나만 자식으로 둔다
   ├─ Hud (CanvasLayer 10)                   WaveformHud (악기 아이콘 4개 + 파형 4줄)
   ├─ Overlay (CanvasLayer 20)               PauseMenu, SettingsPanel, ConfirmDialog, RecordsPanel
   └─ InputBlocker (CanvasLayer 100 > Control, MouseFilter=Stop)  전환·결과 연출·최종 정적 중 전면 차단

Autoload (project.godot, MCP로 등록. 등록 순서 = 아래 순서)
1. GameState     (Scripts/Game/Autoload/GameState.cs)   진행·설정·기록 상태 보유, SaveStore로 저장
2. MusicDirector (Scripts/Game/Autoload/MusicDirector.cs) 4스템 동기 재생, 개별 페이드, 3초 정적, 파형 신호
```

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
├─ Scripts/Game/                 ── Godot 계층 (public partial class)
│  ├─ Autoload/                  WakeUpAizathoth.Game           GameState, MusicDirector
│  ├─ Main/                      WakeUpAizathoth.Game.Main      Main, SceneRouter, SaveStore(user:// 입출력)
│  ├─ Story/                     WakeUpAizathoth.Game.Story     StoryPlayer, DialoguePanel, ChoiceList, HistoryPanel, BedroomInterlude
│  ├─ Puzzles/                   WakeUpAizathoth.Game.Puzzles   PuzzleShell, RecordsPanel, P01Clock, P02Masks, P03Eye, P04Roll
│  ├─ UI/                        WakeUpAizathoth.Game.UI        TitleScreen, SettingsPanel, PauseMenu, ConfirmDialog, WaveformHud, CreditsPanel
│  └─ Debug/                     WakeUpAizathoth.Game.Debug     MusicTestBench, ScenarioRunner (개발 전용 씬에서만 사용)
├─ Scenes/                       Main.tscn, Title/, Story/, Puzzles/, UI/, Debug/   (.tscn은 MCP로만 수정)
├─ data/                         game_manifest.json, dialogue.json                   (§5)
├─ Audio/Stems/                  bell.wav, box.wav, organ.wav, piano.wav (M1 임시 → M5 최종)
├─ Audio/Sfx/                    breath.wav, shift_chime.wav 등
├─ Art/Placeholder/              도형·색·문양 플레이스홀더 (M2~M4), Art/Final/ (M5)
├─ Fonts/                        한글 글꼴 (M4, 라이선스 확인 후)
├─ tools/                        .gdignore + 오프라인 생성 스크립트 (M1 임시 WAV 생성기)
└─ tests/                        .gdignore
   └─ Core.Tests/                Core.Tests.csproj (xUnit, net10.0) — Core/**/*.cs를 링크 컴파일
```

- `Core/`는 Godot 프로젝트 csproj에도 기본 glob으로 함께 컴파일된다. 같은 소스를 테스트 프로젝트가 링크해 Godot 없이 `dotnet test`로 검증한다(§6).
- `tests/`와 `tools/`에는 `.gdignore`를 둬서 Godot 에디터가 스캔하지 않게 한다. Godot csproj에는 M2에서 `<Compile Remove="tests/**;tools/**" />`를 추가한다. 이 줄은 보호 구역(MCP 참조)이 아니며 MILESTONES M2에 명시되어 있다.

## 3. 장면 흐름과 상태 기계

```
T0 ─게임 시작→ C01 ─자동→ C02 ─자동→ D01 ─①→ D02 ─①→ D03 ─마지막 문장→ P01 → (침실) → P02 → (침실) → P03 → (침실) → P04
   └─이어하기→ checkpoint_id 장면의 처음 / 미완료 퍼즐의 초기 배치        C01·C02 건너뛰기 확인 → D01
P04 성공 → piano 페이드 0.6초 → Stop() → P04 침실 변화(네 악기 정렬 + 숨소리) → 3초 전면 정적 → E01(대사 클릭) → 암전 3초(자동) → ending_seen 저장 → T1
T1 ─퍼즐 다시 보기→ Practice(P01~P04 중 선택, 입장 당시 편성) → 완료 시 기록 표시 → 다시 도전 / 목록으로   (E01 생략, T1 상태 유지)
```

- D01의 ②·③과 D02의 ②·③은 답변 분기를 읽은 뒤 같은 선택지 목록으로 돌아간다. 읽은 항목은 흐리게 표시하되 다시 고를 수 있다. 숫자키 1~3을 지원한다.
- 체크포인트는 1개 슬롯이다. `checkpoint_id`는 `story_order`의 ID이고, 장면에 들어갈 때 갱신한다. 이어하기는 그 장면의 처음(퍼즐이면 초기 배치)에서 시작한다.
- Esc는 열린 창부터 닫는다. 열린 창이 없으면 일시정지(계속 / 설정 / 타이틀로)를 연다. 타이틀로 갈 때는 "현재 판은 처음부터 다시 시작합니다"를 확인받는다.

## 4. 음악 시스템 (기획서 §6)

| 항목 | 설계 |
|---|---|
| 재생기 | `MusicDirector`(Autoload, `Node`)에 `AudioStreamPlayer` 1개. `Stream = AudioStreamSynchronized`(`StreamCount = 4`), `Bus = "Music"` |
| 스템 | `SetSyncStream(i, wav)`, i = 0 bell / 1 box / 2 organ / 3 piano. 4개 WAV는 샘플 수가 같고, 임포트 `loop_mode = Forward` |
| 버스 | `Master` 아래 `Music`, `SFX` (`default_bus_layout.tres`, MCP로 생성) |
| 소멸 | `MuteStem(int i)`: 입력 잠금 → 선형 게인 1.0→0.0을 0.6초 Tween(`TweenMethod`). 매 단계 `SetSyncStreamVolume(i, Mathf.LinearToDb(Mathf.Max(gain, 0.0001f)))`, 끝값 −80 dB. `StemGainChanged(i, gain)` 신호로 파형 높이를 같은 게인으로 감쇠 |
| 중복 무시 | 이미 0이거나 페이드 중인 스템에 대한 `MuteStem`은 무시하고 `MUSIC_DUPLICATE_IGNORED stem=i`를 로그로 남긴다 |
| 편성 적용 | `ApplyArrangement(int[] mask)`: 장면 진입 시 즉시 적용한다(페이드 없음). 재생 위치는 리셋하지 않는다(재시작 없음) |
| 최종 정적 | P04 성공 → piano 페이드 → `Stop()` → 숨소리(SFX) → `BeginFinalSilence(3.0)`: 음량 설정과 무관한 `SceneTreeTimer` 3초. 그동안 BGM·SFX·UI 입력을 전면 차단한다. 끝나면 `FinalSilenceFinished` 신호. E01·T1에서는 음악을 재개하지 않는다 |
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

출처는 `docs/script_v0.4.md` 부록 B다. **모든 `text`는 원문과 정확히 같아야 한다**(계약 테스트로 검사).

| 필드 | 설명 |
|---|---|
| `schema_version` | `1` |
| `source` | `"docs/script_v0.4.md"` |
| `speakers` | `{"protagonist":{"display":"주인공"},"azathoth":{"display":"아자토스"}}` |
| `scenes[]` | `{ "id", "mode", "entries", "branches", "next" }` — `mode`: `cutscene`(자동 진행: C01, C02) / `dialogue`(클릭: D01~D03) / `ending`(E01) / `puzzle_notes`(P01~P04의 BREAK·BEDROOM 연출) |
| `entries[]` | `{ "id", "type", "speaker"?, "text", "cue"? }` — `type`: `line` / `monologue` / `direction` / `choice`. `id`는 부록 B의 ID. `direction`의 `text`는 대괄호까지 원문 그대로 두고 화면에는 표시하지 않는다. `cue`는 구현자가 붙이는 연출 키(예: `"sfx:shift_chime"`, `"music:arrangement"`) |
| `choice.options[]` | `{ "id", "key": 1~3, "text", "branch", "then" }` — `text`는 원문에서 `〔진행 → …〕` 꼬리표만 뺀 것. `then`은 분기를 끝낸 뒤 갈 곳(`"D02"` 또는 자기 선택지 `"D01.CH1"`) |
| `branches` | `{ "D01.CH1.B1": [entries…] }` — 부록 B의 `flow` 행(`[D02로 진행.]`)은 넣지 않고 `then`으로 표현한다 |

샘플 (3줄):
```json
{"id":"D01.002","type":"line","speaker":"protagonist","text":"……저기요."}
{"id":"D01.CH1","type":"choice","options":[{"id":"D01.CH1.1","key":1,"text":"당신을 깨우러 왔습니다.","branch":"D01.CH1.B1","then":"D02"},{"id":"D01.CH1.2","key":2,"text":"여기가 어디인지 알고 싶습니다.","branch":"D01.CH1.B2","then":"D01.CH1"}]}
{"id":"E01.001","type":"direction","text":"[자동 피아노의 마지막 건반이 제자리로 돌아온다. ‘고장 기록’ 아이콘과 네 줄의 파형이 사라진다. 클리어 효과음 없이 3초간 정적.]","cue":"final_silence"}
```

- 독백(`monologue`)은 이름표 없이 자막형으로 표시한다(기본값). 대사(`line`)는 하단 이름·대사창에 표시한다.
- 대화 기록에는 읽은 `line` / `monologue`만 표시한다. 타자기 효과는 첫 입력에 현재 문장을 완성하고, 다음 입력에 다음 줄로 넘어간다.

### 5.3 저장 (`user://`, 기획서 §7.1 "분리 저장")

세 파일로 나누고, 각 파일은 임시 파일에 쓴 뒤 이름을 바꾸는 원자적 쓰기로 저장한다(`save-systems` 스킬). 읽기에 실패하거나 `schema_version`이 맞지 않으면 기본값으로 시작하고 `PushWarning`을 남긴다.

| 파일 | 내용 | 쓰는 주체 |
|---|---|---|
| `user://progress.json` | `{"schema_version":1,"checkpoint_id":null,"ending_seen":false}` | Story 모드의 장면 진입, 엔딩 |
| `user://records.json` | `{"schema_version":1,"best_metrics":{"P01":{"calls":null},"P02":{"swaps":null},"P03":{"misses":null},"P03_hell":{"misses":null},"P04":{"moves":null}}}` | 퍼즐 완료(Story·Practice). `P03_hell`은 M5 키를 미리 확보한 것 |
| `user://settings.json` | `{"schema_version":1,"master":1.0,"music":0.8,"sfx":0.8,"text_speed_cps":40,"fullscreen":false}` | 설정 창(즉시 적용 + 저장) |

- "게임 시작"으로 새 회차를 시작하면 `checkpoint_id`만 초기화한다. `ending_seen`과 `records`는 유지한다.

## 6. 순수 C# 코어와 `dotnet test` 분리 (기획서 §5, M2)

### 6.1 프로젝트 구성
- `tests/Core.Tests/Core.Tests.csproj`: `net10.0`, xUnit(`dotnet new xunit` 템플릿의 기본 패키지 버전. 확정 버전은 HANDOFF에 기록)
  - `<Compile Include="../../Core/**/*.cs" Link="Core/%(RecursiveDir)%(Filename)%(Extension)" />`
  - 계약 테스트용 `data/*.json`, `docs/script_v0.4.md`는 `<None Include=… CopyToOutputDirectory="PreserveNewest" />`로 복사하거나 저장소 루트 상대 경로로 읽는다.
- 테스트 프로젝트는 `.sln`에 **넣지 않는다**. Godot 에디터와 내보내기 빌드에 섞이지 않게 하기 위해서다. `verify.sh` 5단계가 `dotnet test tests/Core.Tests/Core.Tests.csproj`를 따로 실행한다.
- Godot csproj에는 `<ItemGroup><Compile Remove="tests/**;tools/**" /></ItemGroup>`를 추가한다. `.gitignore`에는 `tests/**/bin/`, `tests/**/obj/`를 추가한다.

### 6.2 코어 API 윤곽 (구현 시 이름 유지, 세부 시그니처는 자유)
- 공통: 모든 퍼즐은 불변 상태 + `Apply(move) → Result(events)`로 동작한다. `UndoHistory<TState>`는 이동 직전의 전체 상태와 집계를 스냅숏으로 저장하고, 이력이 없으면 `CanUndo = false`다. `Restart()`는 초기 배치로 돌아간다.
- P01 `NearestCallPuzzle`: `TryCall(cell)` → `Moved(ringer, path)` / `NoResponse(Tie | Unreachable | Occupied)`. 이동했을 때만 `Calls += 1`이다. `ResponderMap()`은 영역 보기용으로 칸마다 응답자 또는 동률을 돌려준다. `NearestCallSolver.Solve(state)`는 위치 튜플 BFS로 `(MinCalls, WaysCapped2, FirstCell)`을 돌려준다.
- P02 `MaskExchangePuzzle`: `PlanPath(target)`은 동일 길이일 때 **위→오른쪽→아래→왼쪽** 우선 BFS다. `Move(target)`은 칸마다 판정해, 조명 밖에서 안으로 들어설 때 교환하고 `Swaps += 1`, 전원이 일치하면 즉시 정지한다. 되돌리기 한 번은 클릭 한 번의 경로 전체를 복원한다.
- P03 `FindObserverPuzzle`: `Photo.Take(board, pos, dir)`는 좌·중·우 3열 × 깊이 4칸에서 열마다 첫 석상만 담는다(판 밖은 바닥). `UniqueSolutionValidator.Count(board, photo)`가 1인 문제만 채택한다. `Guess(cell)` → `Correct` / `Wrong`(같은 사진 유지, 그 칸 재입력 차단) / `Failed`(누적 3오답) / `Solved`(5정답). `Retry()`는 0승 0실수로 돌아간다.
- P04 `FoldScorePuzzle`: `FoldMath.Coord(i, w)`는 `r=(i-1)/w, c=(i-1)%w`, 짝수 행 `x=c`, 홀수 행 `x=w-1-c`다. 맨해튼 거리가 1이면 인접이다. `SetWidth(w)`는 무료이고 현재 박을 유지한다. `MoveTo(i)`는 접힌 판에서만, 인접하고 구멍이 아닐 때만 가능하며 `Moves += 1`이다.

### 6.3 §5 검증판 → 필수 자동 테스트 (M2 Pass 조건, 이름 고정)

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
| `display/window/size/viewport_width/height` | 1280 / 720 (현재 기본값 1152×648) | M1 |
| `display/window/stretch/mode` / `aspect` | `canvas_items` / `keep` (현재 `expand`. 16:9 고정 판 배치를 위해 `keep`) | M1 |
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
