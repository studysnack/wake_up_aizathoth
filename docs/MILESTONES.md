# MILESTONES.md — M1~M5 실행 계획 (정본)

기획서 v0.2 §7.3을 실행 단위로 풀어 쓴 문서다. 각 마일스톤은 **입력 → 산출물 → 결정론적 Pass 조건 → 중단 조건** 순서로 적는다. Pass 조건은 사람의 판단 없이 명령 출력만으로 판정할 수 있어야 한다. 스크린샷은 증거로만 첨부한다.

**모든 마일스톤에 공통으로 적용하는 조건**
- 시작 전: `docs/HANDOFF.md` 상태가 해당 마일스톤 "승인됨"인지 확인한다. 아니면 시작하지 않는다.
- Pass 공통: `./scripts/verify.sh` 종료 코드 0(`[verify] PASS`), MCP `game-run` 결과의 에러 0·경고 0, `Core/`에 Godot 참조 없음.
- 중단 공통: 같은 오류 3회, 보호 구역 FAIL, MCP `ping` 재시도 실패, 기준 문서 충돌, 치팅 없이는 통과할 수 없는 경우(AGENTS.md §7).
- 끝나면 `docs/HANDOFF.md`를 갱신하고 **멈춰서 사용자 승인을 받는다**.

---

## M1 — 4스템 임시 WAV, `MusicDirector`, 파형 HUD, 테스트 트리거

**입력**
- 기획서 §6, §7.2. ARCHITECTURE §4(음악), §5.1(매니페스트), §7(표시 설정)
- 스킬: `godot-csharp`, `godot-nodes-scenes` (+ 보조 `godot-signals-groups`, `godot-animation`, `godot-ui-control`)
- 선행 조건: Godot 에디터 실행 + MCP `ping` 성공, `verify.sh` PASS

**산출물**
| 경로 | 도구 | 내용 |
|---|---|---|
| `tools/.gdignore`, `tools/gen_placeholder_stems.py` | 파일 도구 | Python 표준 라이브러리(`wave`, `math`)만 사용하는 결정론적 생성기. 22,050 Hz, 모노, 16비트, **정확히 1,764,000 샘플(80.000초)**, 72 BPM 4/4 24마디 D minor. bell = 교대음 네 음 모티프, box = 고음 오르골 아르페지오, organ = 지속 화음, piano = 선율. `--check` 옵션은 4개 파일의 샘플 수와 형식을 검사한다. |
| `Audio/Stems/{bell,box,organ,piano}.wav` | 생성기 실행 | 위 생성기의 출력. 임포트 옵션 `edit/loop_mode = Forward`(MCP) |
| `default_bus_layout.tres` | MCP | `Master` ← `Music`, `SFX` |
| `data/game_manifest.json` | 파일 도구 | 기획서 §7.2 원문 그대로 (+ Q-08 승인 시 `scene_music`) |
| `Scripts/Game/Autoload/MusicDirector.cs` | 파일 도구 | ARCHITECTURE §4 API: `ApplyArrangement`, `MuteStem`, `BeginFinalSilence`, 신호 `StemGainChanged`, `FinalSilenceFinished` |
| `Scripts/Game/UI/WaveformHud.cs`, `Scenes/UI/WaveformHud.tscn` | 파일 도구 / MCP | 악기 아이콘 4개 + 파형 4줄. 높이 = 스템 게인 |
| `Scripts/Game/Debug/MusicTestBench.cs`, `Scenes/Debug/MusicTestBench.tscn` | 파일 도구 / MCP | P01~P04 완료 버튼, 중복 신호 버튼, `[Export] bool AutoRunSelfTest`(씬 저장값 true). 자동 실행 순서: 시작 → 1.5초 간격으로 스템 0,0(중복),1,2,3 소멸 → 완료 로그 |
| project 설정 | MCP | viewport 1280×720, aspect `keep`, Autoload `MusicDirector` |

**결정론적 Pass 조건**
1. `./scripts/verify.sh` → `[verify] PASS`, 종료 코드 0
2. `python3 -I tools/gen_placeholder_stems.py --check` → `STEMS_OK frames=1764000 rate=22050 count=4`, 종료 코드 0
3. MCP `game-run`(scene=`res://Scenes/Debug/MusicTestBench.tscn`, seconds=12)의 출력이 다음을 **순서대로** 포함한다.
   - `MUSIC_SELFTEST active=4`
   - `MUSIC_SELFTEST active=3`
   - `MUSIC_DUPLICATE_IGNORED stem=0`
   - `MUSIC_SELFTEST active=2`
   - `MUSIC_SELFTEST active=1`
   - `MUSIC_SELFTEST active=0`
   - `MUSIC_SELFTEST_DONE sequence=4,3,2,1,0 restarts=0 final_db=-80`
4. 같은 실행에서 `MUSIC_POS` 로그(소멸할 때마다 재생 위치 출력)가 단조 증가한다. 재시작이 없다는 뜻이다. 에러 0, 경고 0.
5. MCP `rql-query`: `autoloads`에 `MusicDirector`, `settings`의 viewport 1280/720, aspect `keep`, `Music`·`SFX` 버스 존재

**중단 조건 (M1 고유)**
- 재생 중 `SetSyncStreamVolume`이 반영되지 않을 때: 두 가지 방법(볼륨 재설정, 재생 위치 보존 확인)을 시도해도 안 되면 멈춘다. 대안(스템별 `AudioStreamPlayer` 4개 동시 시작)은 기획서 설계 변경이므로 사용자 승인이 필요하다.
- 생성한 WAV의 샘플 수가 서로 다를 때(루프가 밀릴 위험)

---

## M2 — `Core/Puzzles/` 순수 C# + `dotnet test` + P01~P04 도형 프로토타입

**입력**
- 기획서 §5, §4.1~4.2(퍼즐 화면). ARCHITECTURE §2, §6. HANDOFF D-05~D-07, Q-05~Q-07
- 스킬: `puzzle`, `godot-csharp` (+ 보조 `godot-ui-control`, `godot-nodes-scenes`, `godot-signals-groups`)

**산출물**
| 경로 | 내용 |
|---|---|
| `Core/Common/*`, `Core/Puzzles/P01NearestCall/*` … `P04FoldScore/*` | ARCHITECTURE §6.2 API. Godot 참조 금지 |
| `tests/.gdignore`, `tests/Core.Tests/Core.Tests.csproj`, `tests/Core.Tests/P0x*Tests.cs` | xUnit, `Core/**/*.cs` 링크 컴파일. ARCHITECTURE §6.3의 필수 테스트 21개(이름 고정) + 되돌리기 해시 왕복 1,000회(`puzzle` 스킬 규칙) |
| `wake_up_aizathoth.csproj` | `<ItemGroup><Compile Remove="tests/**;tools/**" /></ItemGroup>` 한 블록만 추가(MCP 참조 줄은 건드리지 않음) |
| `.gitignore` | `tests/**/bin/`, `tests/**/obj/` 추가 |
| `Scripts/Game/Puzzles/{PuzzleShell,RecordsPanel,P01Clock,P02Masks,P03Eye,P04Roll}.cs`, `Scenes/Puzzles/P0x*.tscn` | 도형·색·문양 플레이스홀더 뷰. 코어 이벤트로만 연출한다. 상단: 목표 한 줄·횟수·악기 아이콘·파형 / 하단: 조작·한 수 취소·다시 시작(P03은 취소 숨김) |

**결정론적 Pass 조건**
1. `./scripts/verify.sh` → 5단계까지 PASS(`dotnet test` 실패 0, 건너뜀 0)
2. `dotnet test tests/Core.Tests/Core.Tests.csproj --list-tests` 출력에 ARCHITECTURE §6.3의 테스트 이름 21개가 모두 있다.
3. 기획서 §7.3 M2 기준: 동률(P01), 중복 진입(P02), 가림(P03), 불완전 마지막 행(P04) 테스트가 모두 통과한다.
4. MCP `game-run`으로 `Scenes/Puzzles/P01Clock.tscn` … `P04Roll.tscn`을 각 5초 실행해 에러 0, 경고 0
5. 증거: 각 퍼즐의 `screenshot-viewport` 1장씩 (HANDOFF에 경로·설명 기록)

**중단 조건 (M2 고유)**
- 검증판 테스트가 실패하는데 원인이 구현이 아니라 규칙 해석일 때 → 테스트를 고치지 말고 멈춰서 보고한다.
- P02 실제 판 데이터(Q-06)가 없을 때 → 예시 테스트와 임시 판으로 진행한다. 임시 판에는 "placeholder"라고 표시하고, 실제 판 설계는 사용자에게 요청한다.

---

## M3 — `SceneRouter`, `GameState`/`SaveStore`, 이어하기·연습·설정

**입력**
- 기획서 §4.2(화면별 버튼과 전환), §6(편성), §7.1. ARCHITECTURE §1, §3, §5.3, §7. HANDOFF Q-03, Q-04, Q-09
- 스킬: `save-systems`, `godot-nodes-scenes` (+ 보조 `game-ui-ux`, `godot-ui-control`, `godot-signals-groups`)

**산출물**
- `Core/Progress/*`: `StoryOrder`, `ArrangementRules`(장면, 모드, 진행 → 편성), `ManifestModel`, `SaveModels` + 테스트
- `Scenes/Main.tscn` + `Main`, `SceneRouter`, `GameState`(Autoload), `SaveStore`(user:// 3파일 원자적 쓰기)
- `TitleScreen`(T0·T1 변형, 세로 메뉴: 게임 시작 / 이어하기(체크포인트가 있을 때만) / 설정 / 제작진 / 종료), `SettingsPanel`(전체·음악·효과음 슬라이더, 대사 속도, 전체 화면, 닫기), `PauseMenu`, `ConfirmDialog`, `CreditsPanel`, 연습 목록(엔딩 후)
- 스토리 장면(C01~D03, E01)은 M4 전까지 "장면 ID + 다음" 버튼만 있는 임시 화면
- `Scripts/Game/Debug/ScenarioRunner.cs` + `Scenes/Debug/ScenarioRunner.tscn`: `[Export] string Scenario`로 시나리오 실행, 테스트 전용 `user://` 하위 폴더 사용
- MCP 설정: `run/main_scene`, Autoload `GameState`, Input Map `pause`

**결정론적 Pass 조건**
1. `./scripts/verify.sh` PASS. 추가 테스트:
   - `Progress_ContinueAtP03_PlaysOrganAndPianoOnly` → `[0,0,1,1]`
   - `Progress_PracticeP02_UsesEntryArrangement` → `[0,1,1,1]`
   - `Progress_AfterPractice_T1StaysSilent` → `[0,0,0,0]`, `progress.json` 불변
   - `Progress_NewGame_KeepsEndingSeenAndRecords`
   - `Save_RoundTrip_AllThreeFiles`
   - `Save_CorruptFile_FallsBackToDefaults`
   - `Manifest_Contract_MatchesSpec72`
2. MCP `game-run` ScenarioRunner(`continue_p03`): `ROUTE T0->P03 mode=Story`, `MUSIC arrangement=[0,0,1,1] scene=P03`
3. ScenarioRunner(`practice_after_ending`): `ROUTE T1->P02 mode=Practice` → 완료 → `ROUTE P02->T1` → `MUSIC arrangement=[0,0,0,0] scene=T1`, `SAVE progress unchanged`
4. ScenarioRunner(`double_route`): 전환 중 두 번째 `GoTo` → `ROUTE_IGNORED reason=transitioning`
5. 에러 0, 경고 0

**중단 조건 (M3 고유)**: Q-03·Q-04(타이틀 음악 정책)가 미확정이면 기본값으로 진행하고, 해당 테스트 이름 끝에 `_Default`를 붙여 구분한다.

---

## M4 — `StoryPlayer`(대본 JSON), C01~C02, D01~D03, 침실 연출, E01/T1

**입력**
- `docs/script_v0.4.md` 원문 + 부록 A·B, 기획서 §3, §4. ARCHITECTURE §5.2. HANDOFF Q-01, Q-02
- 스킬: `godot-csharp`, `godot-animation` (+ 보조 `godot-ui-control`, `game-ui-ux`, `godot-signals-groups`, `game-feel`)

**산출물**
- `data/dialogue.json`: 부록 B의 `line` / `monologue` / `direction` / `choice` / `option` / `puzzle_note` 행을 전부 담는다(`flow` → `then`, 구조 행 → 계층)
- `Core/Story/*`(`DialogueModel`, `StoryCursor`: 진행·선택지 복귀·읽음 표시) + 테스트
- `StoryPlayer`, `DialoguePanel`(타자기: 첫 입력은 현재 문장 완성, 다음 입력은 다음 줄), `ChoiceList`(읽은 항목 흐림, 1~3키, 자동으로 넘기지 않음), `HistoryPanel`(읽은 줄만), 컷신 자동 진행·일시정지·건너뛰기(확인 후 D01)
- `BedroomInterlude`(P01~P03 성공 후 `Pxx.BEDROOM` 연출 → 자동으로 다음 퍼즐), E01 시퀀스, T1 변형, `Fonts/`의 한글 글꼴(Q-12), `Audio/Sfx/breath.wav`, `shift_chime.wav`(임시)
- MCP: Input Map `advance`, `choice_1~3`

**결정론적 Pass 조건**
1. `./scripts/verify.sh` PASS. 추가 테스트:
   - `Dialogue_Contract_TextMatchesScriptAppendixB` — 모든 `text`가 부록 B 원문과 같다(option은 `〔…〕` 제거본)
   - `Dialogue_Contract_AllRequiredIdsPresentOnce`
   - `Story_D01_Options2And3_ReturnToCH1`, `Story_D01_Option1_GoesToD02`
   - `Story_D02_Options2And3_ReturnToCH2`, `Story_D02_Option1_GoesToD03`
   - `Story_D03_LastLine_EnablesRecordsAndGoesToP01`
   - `Story_ReadOptionsAreDimmedButSelectable`
2. MCP `game-run` ScenarioRunner(`full_autoplay`, 퍼즐은 코어 솔버의 해답으로 자동 진행): `ROUTE` 로그의 장면 순서가 `story_order`와 같다(D01·D02 보조 분기 포함).
3. 같은 실행에서 P04 해결 → `MUSIC final_silence_start` → 3.0초 이상 경과 → `MUSIC final_silence_end`. 그 사이 `INPUT_BLOCKED` 카운트가 1 이상이고 처리된 입력은 0이다. 이어서 E01 → 클릭 없이 암전 → `ROUTE E01->T1`, `SAVE ending_seen=true`, `MUSIC arrangement=[0,0,0,0] scene=T1`.
4. 에러 0, 경고 0. 증거: D01 선택지, P01, E01, T1 스크린샷

**중단 조건 (M4 고유)**: 원문과 다른 문구가 필요해 보이면(줄바꿈, 문장부호 등) 원문을 바꾸지 말고 Q 항목으로 올린다.

---

## M5 — 최종 음악·미술 교체, P03 지옥 모드, 최고 기록 UI, 플레이테스트

**입력**: 사용자가 제공하는 최종 에셋(같은 샘플 수의 4스템), 기획서 §2(MVP와 후순위), §5 P03. 스킬: `godot-export`, `puzzle` (+ `game-feel`, `game-ui-ux`, `godot-animation`, `godot-ui-control`)

**산출물**
- 최종 에셋 교체: 같은 경로 덮어쓰기와 임포트 옵션 유지
- P03 지옥 모드: 좌우 반전 사진. 유일해 검증기를 반전 규칙으로 다시 실행하고, `records.json`의 `P03_hell` 사용
- 최고 기록 UI: 퍼즐 다시 보기 목록과 완료 창
- 데스크톱 내보내기 프리셋(macOS·Windows, Q-10). 웹은 C# 제약으로 제외

**결정론적 Pass 조건**
1. `./scripts/verify.sh` PASS(+ `P03_Hell_*` 테스트: 반전 사진의 유일해, 기존 5문제 유지)
2. 루프 밀림 없음: MCP `game-run` 820초 동안 `MusicDirector`가 루프 경계마다 `MUSIC_LOOP n=k drift_ms=x`를 남긴다. n=1~10 모두 |x| ≤ 20
3. 음소거 파형 식별: `WaveformHud`가 게인 0인 스템을 점선 평선과 "정지" 표식으로 그린다. 단위 테스트(`Waveform_MutedStemStyle`) + 스크린샷
4. ScenarioRunner(`full_autoplay`) 재통과, 에러 0, 경고 0
5. 내보내기: `/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . --export-release <preset> <out>` 종료 코드 0(프리셋마다)
6. 사람 플레이테스트(사용자 수행): 첫 회 15~25분, 결과를 HANDOFF에 기록

**중단 조건 (M5 고유)**: 최종 에셋의 길이·샘플 수가 다를 때, 라이선스 표기가 없을 때(제작진 화면 크레딧 필수)
