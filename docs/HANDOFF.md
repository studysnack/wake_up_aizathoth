# HANDOFF.md — 단일 상태 문서

> **상태: Pre-production 완료 — 사용자 승인 대기 (M1 미착수, Pre-production 커밋 push 완료)**
> 마지막 갱신: 2026-12-19 · Claude Code (Claude Opus 5.5)
> 다음 행동: 사용자가 승인하기 전에는 아무것도 시작하지 않는다. 승인을 받으면 §6 "다음 작업: M1"부터 진행한다.

읽는 순서: `AGENTS.md` → **이 문서** → `ARCHITECTURE.md` → `docs/MILESTONES.md` → `docs/spec_v0.2.md`, `docs/script_v0.4.md`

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
| D-01 | Godot 4.8 .NET, C# / .NET 10, 순수 2D 퍼즐, 1280×720, `public partial class`, PascalCase, Unity API 금지 | 사용자 지시 2026-12-19 · 확정 |
| D-02 | 기준 문서 우선순위: 대본 v0.4(대사·선택지·연기·연출 지시) > 기획서 v0.2(규칙·구조·계약) > 이 결정 로그 | 기획서 §2 · 확정 |
| D-03 | 장면 ID 12개, 줄 ID는 `docs/script_v0.4.md` 부록 B(154행, 기계 생성) | 확정 |
| D-04 | 폴더·네임스페이스는 ARCHITECTURE §2. `Core/`는 순수 C#. 테스트 프로젝트는 `tests/Core.Tests`(sln 제외). Godot csproj에는 M2에서 `Compile Remove="tests/**;tools/**"` 추가 | 확정 |
| D-05 | 기획서 §5 검증판 4종을 사전 분석(프로젝트 밖 임시 스크립트): **모두 문서 주장과 일치** — P01 유일해 8,2,6,0 / 8 다음 6은 동률 · P03 유일해 (2,4) 북향 · P04 유일해 w3→6, w5→15, w4→18 | 2026-12-19 · 확정 |
| D-06 | P01 기본값: 경로를 막는 것은 벽뿐이다(다른 종지기는 막지 않음). 검증판 결과는 두 해석에서 같다. | 기본값 · Q-07 확인 대기 |
| D-07 | P02 해석: 인형 X의 조명에 밖에서 들어서면 '나'의 가면과 X의 가면을 교환한다. 기획서 예시(빨강→파랑→빨강 = 3회 일치)를 재현한다. | 기본값 · Q-06 확인 대기 |
| D-08 | P03: 판 밖은 바닥(석상 없음)으로 처리한다. | 기획서 §5 · 확정 |
| D-09 | 저장은 `user://progress.json` / `records.json` / `settings.json` 3파일로 분리하고 원자적으로 쓴다. Practice 모드는 progress를 쓰지 않는다. | ARCHITECTURE §5.3 · 확정 |
| D-10 | `verify.sh` 범위(ARCHITECTURE §9)와 보호 기준선 `scripts/protected.sha256` 최초 생성(579항목). 이후 재생성은 사용자 승인 필요 | 사용자 지시(이번 턴 verify.sh 작성) · 확정 |
| D-11 | 데스크톱 전용. Godot 4 C#은 웹 내보내기 불가(`godot-csharp` 스킬) → 기획서 §4.2의 "웹이면 종료 버튼 숨김" 분기는 적용하지 않는다. | 기본값 · Q-10 확인 대기 |
| D-12 | 스트레치 `canvas_items` + aspect `keep`(16:9 고정, 레터박스) | 기본값 |
| D-13 | C01의 "교대음이 울리고"는 SFX(`shift_chime`)로 처리한다. C01 편성 `[0,0,0,1]`은 유지한다. | 기본값 |
| D-14 | P04 성공 → piano 페이드 → `Stop()` → P04 침실 변화(네 악기 정렬, 숨소리) → 3초 전면 정적 → E01 대사 → 암전 3초 → T1. 기획서 §3 E01, 대본 P04·E01을 합친 순서다. | 확정 |
| D-15 | 독백(`monologue`)은 이름표 없는 자막형으로 표시한다. | 기본값 |
| D-17 | Git: `main` 브랜치, 원격 `origin` = `https://github.com/studysnack/wake_up_aizathoth.git`(PUBLIC). 첫 커밋 = Pre-production 문서 + 기존 프로젝트 파일. skillshare 동기화 스킬과 `.claude/settings.local.json`은 `.git/info/exclude`로 제외(AGENTS.md §9) | 사용자 요청 2026-12-19 · 확정 (Q-13 해결) |
| D-16 | 수정 소유권: `.cs`·JSON·문서는 파일 도구, `.tscn`·노드·인스펙터·project 설정·임포트·`.tres`는 MCP `rql-mutate`, 실행은 `game-run`, 화면은 `screenshot-*` | 사용자 지시 · 확정 |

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
| Q-09 | 기획서 §7.3 M3 기준 "P03 종료 후 복귀 시 오르간·피아노만 재생" = "P03 **도중** 타이틀·종료 후 이어하기 → `[0,0,1,1]`"로 해석해도 되는가? (P03 해결 후에는 organ이 멎으므로 P04는 `[0,0,0,1]`) | 이 해석으로 테스트 작성 | M3 |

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

## 6. 다음 작업: M1 (정본: `docs/MILESTONES.md` §M1. 충돌 시 정본 우선)

- **시작 조건:** 사용자가 M1을 승인하고, MCP `ping`이 성공하고, `verify.sh`가 PASS일 것. Q-02와 Q-08에 답이 있으면 매니페스트에 반영한다.
- **열 스킬:** `godot-csharp`, `godot-nodes-scenes` (+ `godot-signals-groups`, `godot-animation`, `godot-ui-control`)
- **입력:** 기획서 §6, §7.2. ARCHITECTURE §4, §5.1, §7
- **산출물:**
  - `tools/.gdignore`, `tools/gen_placeholder_stems.py`(22,050 Hz, 모노, 16비트, 1,764,000 샘플, 72 BPM D minor 24마디)
  - `Audio/Stems/{bell,box,organ,piano}.wav`(루프 Forward)
  - `default_bus_layout.tres`(Master ← Music, SFX)
  - `data/game_manifest.json`(§7.2 원문)
  - `Scripts/Game/Autoload/MusicDirector.cs`(+ Autoload 등록)
  - `Scripts/Game/UI/WaveformHud.cs` + `Scenes/UI/WaveformHud.tscn`
  - `Scripts/Game/Debug/MusicTestBench.cs` + `Scenes/Debug/MusicTestBench.tscn`
  - viewport 1280×720, aspect keep
- **Pass (모두 충족):**
  1. `verify.sh` PASS
  2. `gen_placeholder_stems.py --check` → `STEMS_OK frames=1764000 rate=22050 count=4`
  3. `game-run` MusicTestBench 12초 → `active=4 → 3 → DUPLICATE_IGNORED stem=0 → 2 → 1 → 0` 순서, `MUSIC_SELFTEST_DONE sequence=4,3,2,1,0 restarts=0 final_db=-80`
  4. `MUSIC_POS` 단조 증가, 에러 0·경고 0
  5. `rql-query`로 Autoload, 해상도, 버스 확인
- **중단:** 재생 중 `SetSyncStreamVolume`이 반영되지 않음(2가지 시도 후), WAV 샘플 수 불일치, 공통 중단 조건(AGENTS.md §7)
- **끝나면:** 이 문서의 상태 줄을 "M1 완료 — 사용자 승인 대기 (M2 미착수)"로 바꾸고, §2·§3·§7을 갱신한 뒤 멈춘다.

## 7. 세션 로그 (추가만)

| 날짜 | 에이전트 | 한 일 | 결과 |
|---|---|---|---|
| 2026-12-19 | Claude Code (Opus 5.5) | skillshare: 이 프로젝트의 include를 39개에서 11개로 축소(godot 7, game-common 3, game-genres `puzzle`). 동기화는 사용자 승인 후 프로젝트 범위에서만 실행 | `.claude/skills` 33개(MCP 22개 보존), `.agents/skills` 11개. 전역 config의 `mcp:` 섹션이 skillshare 저장 과정에서 위치·서식만 바뀜(값 동일) — 사용자에게 보고함, 원복 여부 미정 |
| 2026-12-19 | Claude Code (Opus 5.5) | Pre-production: 환경 진단(읽기 전용), MCP 읽기 1회, 원문 2종 보존, 하네스·아키텍처·마일스톤 문서, `verify.sh` + 기준선 | `verify.sh` PASS(exit 0). 코드·씬·에셋·테스트는 만들지 않음. 사용자 승인 대기 |
| 2026-12-19 | Claude Code (Opus 5.5) | 사용자 요청: `git init`(main), 로컬 제외 설정, 첫 커밋, 원격 `origin` 연결 후 push | D-17. M1은 여전히 미착수(승인 대기) |
