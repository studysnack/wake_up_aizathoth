# AGENTS.md — wake_up_aizathoth (가제: 신이 잠든 사이)

이 파일은 Claude Code, Codex, Antigravity(agy) 등 **모든 에이전트의 공용 진입점**이다. 채팅 기록은 다음 세션에 남지 않는다. 프로젝트의 사실, 결정, 진행 상태는 모두 아래 문서에 있다.

## 0. 세션 시작 순서 (이 순서로만 읽는다)

1. `AGENTS.md` (이 파일) — 규칙, 소유권, 게이트
2. `docs/HANDOFF.md` — **현재 상태, 결정 로그, 다음 작업**. 이 문서가 진행 상황의 단일 진실 공급원이다.
3. `ARCHITECTURE.md` — 폴더·네임스페이스, 데이터 계약, 코어·테스트 분리, 마일스톤별 스킬 매핑
4. `docs/MILESTONES.md` — M1~M5의 입력, 산출물, 결정론적 Pass 조건, 중단 조건
5. `docs/spec_v0.2.md` (기획서 원문), `docs/script_v0.4.md` (대본 원문, 장면·줄 ID 표) — 필요한 절만 읽는다

세션을 시작하면 바로 아래를 확인한다.
- [ ] `docs/HANDOFF.md`의 **상태 줄**과 **다음 작업**을 확인한다. 상태가 "사용자 승인 대기"이면 승인 없이 다음 마일스톤을 시작하지 않는다.
- [ ] `./scripts/verify.sh`를 실행해 시작 상태가 PASS인지 확인한다. FAIL이면 원인부터 HANDOFF에 기록한다.
- [ ] Godot 작업이 필요하면 MCP `ping`으로 `ai-game-developer` 연결을 확인한다(§5).

## 1. 프로젝트 고정값 (변경하려면 사용자 승인)

| 항목 | 값 |
|---|---|
| 제목 | 폴더 이름과 같은 `wake_up_aizathoth` (가제 「신이 잠든 사이」) |
| 엔진 | **Godot 4.8 .NET** (`/Applications/Godot_mono.app`, 버전 4.8) |
| 언어 / 런타임 | **C# / .NET 10** (`TargetFramework net10.0`, `Godot.NET.Sdk/4.8.0`). GDScript는 쓰지 않는다. |
| 장르 | 탐험 없는 **순수 2D 퍼즐**. 정해진 순서대로 풀어 단일 엔딩까지 진행한다. |
| 화면 | 1280×720 (16:9), 마우스 중심 + 키보드 보조, 데스크톱 전용 (Godot 4 C#은 웹 내보내기 불가) |
| 장면 ID | `T0, C01, C02, D01, D02, D03, P01, P02, P03, P04, E01, T1` (이 철자로 통일) |
| 음악 스템 | `0: bell`(P01) `1: box`(P02) `2: organ`(P03) `3: piano`(P04), 72 BPM, D minor, 24마디 80초 루프 |
| 런타임 LLM | 사용하지 않는다 (`runtime_llm: false`) |

## 2. 기준 문서 우선순위

1. **대사·선택지·연기 지시·연출 지시**: `docs/script_v0.4.md` 원문이 최우선이다. 한 글자도 바꾸지 않는다. 줄 ID는 부록 B를 따른다.
2. **규칙·구조·수치·계약**: `docs/spec_v0.2.md` 원문.
3. **해석과 확정 결정**: `docs/HANDOFF.md` 결정 로그 → `ARCHITECTURE.md` → `docs/MILESTONES.md`.
4. 문서끼리 충돌하거나 문서에 없는 결정이 필요하면 추측으로 구현하지 않는다. `docs/HANDOFF.md` §잔여 확인 사항에 기록하고 사용자에게 묻는다. 기본값이 이미 적혀 있으면 그 기본값으로 진행한다.
5. `docs/spec_v0.2.md`, `docs/script_v0.4.md`의 원문 구간은 **수정 금지**다. 새 버전 문서를 받으면 새 파일(`spec_v0.3.md` 등)로 보존하고 HANDOFF에 기록한다.

## 3. Godot 4.8 C# 코드 규약

- 모든 Godot 스크립트는 `public partial class`이고, 클래스 이름 = 파일 이름(대소문자 포함)이며, Godot 타입을 상속한다.
- 메서드와 속성은 PascalCase로 쓴다. 생명주기는 `_Ready()`, `_Process(double delta)`, `_PhysicsProcess(double delta)`, `_Input(InputEvent @event)`, `_ExitTree()`이다.
- 신호는 `[Signal] public delegate void XxxEventHandler(...)`로 선언하고 `EmitSignal(SignalName.Xxx, ...)`로 보낸다. C# 이벤트(`+=`)로 구독하면 `_ExitTree()`에서 `-=`로 해제한다.
- 로그는 `GD.Print` / `GD.PushWarning` / `GD.PushError`로 남긴다(`Console.WriteLine` 금지). 검증용 로그는 `docs/MILESTONES.md`에 정한 고정 접두어를 쓴다(예: `MUSIC_SELFTEST`).
- 문자열 기반 엔진 호출(`Call`, `CallDeferred`, `Connect`)은 `MethodName.Xxx` / `SignalName.Xxx`를 쓴다.
- 네임스페이스와 폴더 구조는 `ARCHITECTURE.md` §2를 따른다.
- **`Core/` 는 순수 C#이다.** `using Godot`과 `Godot.` 참조를 금지한다(`verify.sh` 2단계가 검사한다). 판정, BFS, 되돌리기, 진행 규칙은 모두 `Core/`에 둔다. Godot 뷰는 결과(이벤트)를 받아 연출만 한다.
- **Unity API 절대 금지:** `MonoBehaviour`, `UnityEngine`, `ScriptableObject`, `Debug.Log`, `Start()/Update()`, `Instantiate`, `IEnumerator` 코루틴, `Time.deltaTime`, `GetComponent`, `[SerializeField]`. Godot 대응은 `Node`, `GD.Print`, `_Ready/_Process`, `PackedScene.Instantiate<T>()`, `await ToSignal(...)`, `delta`, `GetNode<T>()`, `[Export]`이다.
- 스킬 예시가 GDScript이면 C#으로 옮겨 쓴다. GDScript 파일(`.gd`)은 만들지 않는다.

## 4. 보호 구역 (수정·삭제·이동 금지)

| 경로 | 이유 / 관리 주체 |
|---|---|
| `addons/` | Godot MCP 플러그인 (`addons/godot_mcp`) |
| `wake_up_aizathoth.csproj`의 MCP NuGet 참조 (`com.IvanMurzak.*`, `Microsoft.CodeAnalysis.CSharp`) | MCP 런타임. **다른 줄**(예: M2의 `<Compile Remove="tests/**" />`)은 마일스톤 계획에 있을 때만 추가한다. |
| `.mcp.json`, `.agents/mcp_config.json`, `.codex/config.toml` | 에이전트별 MCP 연결 설정 |
| `.claude/skills/`, `.agents/skills/` | skillshare 동기화 결과 + Godot MCP 도크가 만든 스킬 |
| `scripts/verify.sh`, `scripts/protected.sha256` | 검증 게이트와 그 기준선 |
| `docs/spec_v0.2.md`, `docs/script_v0.4.md`의 원문 구간 | 기준 원문 |

- `./scripts/verify.sh` 1단계가 `addons/`(`*.import` 제외), MCP 설정 3개, csproj MCP 참조 줄, `verify.sh` 자신의 SHA-256을 `scripts/protected.sha256`과 비교한다.
- `./scripts/verify.sh --init-baseline`(기준선 재생성)은 **사용자의 명시적 승인 후에만** 실행하고, 결정 로그에 남긴다. 예를 들어 사용자가 MCP 플러그인을 업데이트한 경우다.
- 금지 명령: `skillshare sync`, `skillshare push`, `git push`(사용자가 명시적으로 요청한 경우는 예외, §9), force push, 원격 저장소 생성, 그리고 프로젝트 밖 설정(전역 skillshare 설정, `~/.claude` 등)의 변경.

## 5. 수정 소유권 분리 (도구 경로 고정)

| 대상 | 수정 도구 | 검증 |
|---|---|---|
| `.cs` (모든 C#) | **파일 도구**(Read/Edit/Write)만 사용한다. MCP `script-create/script-update/script-delete`로 `.cs`를 쓰지 않는다. `script-read`는 허용한다. | `./scripts/verify.sh` → 에디터 반영은 MCP `script-build` |
| `.tscn`, 노드 추가·삭제·재배치, 인스펙터 속성, 씬 신호 연결, 그룹 | **MCP** `rql-mutate`(+ `rql-query`, `rql-schema`), `script-attach-to-node`. 저장은 `rql-mutate`의 editor `SaveScene()` | `rql-query`로 결과 확인 |
| `project.godot` 설정 (해상도, 스트레치, Input Map, Autoload, 메인 씬, 오디오 버스), 임포트 옵션, `.tres` | **MCP** `rql-mutate`. `project.godot`, `.tscn`, `.tres`, `.import`를 텍스트로 직접 편집하지 않는다. | `rql-query`(`settings`, `inputActions`, `autoloads`, `files`) |
| 실행 검증 (런타임 에러, 로그) | **MCP** `game-run`(필요한 씬 지정, `seconds` 지정) | 출력 로그의 에러·경고 0, 고정 접두어 로그 확인 |
| 화면 확인 | **MCP** `screenshot-viewport` / `screenshot-camera` | 사람 검토용 증거 (자동 Pass 조건으로 쓰지 않음) |
| `data/*.json`, `docs/*`, `tools/*`(생성 스크립트) | 파일 도구 | `./scripts/verify.sh` 3단계(JSON 문법) + 계약 테스트(M3~) |

- MCP 서버는 `ai-game-developer`(`http://localhost:24603/mcp`)이고, Godot 에디터에서 MCP 플러그인이 켜져 있어야 응답한다. `ping`이 실패하면 **작업을 멈추고** 사용자에게 에디터를 열어 달라고 요청한다.
- C# 변경을 실행으로 확인하는 순서: 파일 도구로 수정 → `./scripts/verify.sh` PASS → MCP `script-build` → MCP `game-run`.
- Godot CLI는 PATH에 없다. 헤드리스 실행이 꼭 필요하면 `/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path .`을 쓴다. 기본 경로는 MCP `game-run`이다.

## 6. 스킬 사용 규칙 (awesome-gamedev-agent-skills + Godot MCP 스킬)

- 원본 라우터(`game-common/router`)는 이 프로젝트에 **설치되어 있지 않다**. 라우터의 결론을 이 프로젝트에 맞춰 고정한 것이 `ARCHITECTURE.md` §8 **마일스톤별 스킬 매핑표**다. 이것이 이 프로젝트의 라우터다.
- **라우터 선행 규칙:** 작업 단위를 시작할 때 먼저 §8 매핑표에서 해당 마일스톤과 작업에 맞는 스킬을 고른다. 그 스킬의 `SKILL.md`를 연 뒤 작업을 시작하고, 사용자에게 한 줄로 알린다(예: "`puzzle`, `godot-csharp` 스킬을 열어 P01 코어를 작성합니다").
- 설치된 스킬만 쓴다. Claude Code는 `.claude/skills/`, Codex와 agy는 `.agents/skills/`에서 찾는다.
  - awesome-gamedev 11개: `godot-csharp`, `godot-nodes-scenes`, `godot-signals-groups`, `godot-resources`, `godot-ui-control`, `godot-animation`, `godot-export`, `game-ui-ux`, `save-systems`, `game-feel`, `puzzle`
  - Godot MCP 스킬 22개(`.claude/skills/`에만 있음): `rql-query`, `rql-mutate`, `rql-schema`, `godot-rql`, `game-run`, `script-*`, `screenshot-*`, `csharp-exec`, `ping` 등
- 스킬이나 라우터 본문이 **미설치 스킬**(예: `godot-gdscript`, `godot-audio`, `dialogue-systems`, Unity 계열)을 가리키면 무시한다. 설치가 필요하다고 판단되면 사용자에게 제안만 한다(설치·동기화 금지).
- `SKILL.md`는 frontmatter와 필요한 절만 읽는다. 스킬 안의 스크립트는 내용을 읽어 보고, 프로젝트에 쓰지 않는 읽기 전용 검사일 때만 실행한다.

## 7. 작업 루프와 마일스톤 완료 게이트

1. HANDOFF의 다음 작업 확인 → 2. §8 매핑표의 스킬 열기 → 3. 구현(§5 도구 경로) → 4. `./scripts/verify.sh` → 5. MCP `script-build` + `game-run` → 6. `docs/MILESTONES.md`의 해당 Pass 조건을 **전부** 확인 → 7. HANDOFF 갱신 → 8. **멈추고 사용자에게 보고·승인 요청**
- 마일스톤 하나가 끝나면 반드시 멈춘다. 다음 마일스톤과 커밋은 사용자 승인 뒤에만 한다.
- **중단 조건 (즉시 멈추고 HANDOFF에 블로커 기록 후 보고):**
  - 같은 오류(같은 단계, 같은 메시지)가 **3회** 반복될 때
  - `verify.sh` 1단계(보호 구역)가 FAIL일 때
  - MCP 연결 실패(`ping` 실패)가 재시도 1회 후에도 계속될 때
  - 기준 문서가 충돌하거나 비어 있어, 그 결정이 규칙·대사·수치에 영향을 줄 때
  - Pass 조건을 맞추려면 아래 치팅 금지 항목을 어겨야 할 때
- **치팅 금지:**
  - 테스트 삭제·`Skip`·약화, 기대값을 구현에 맞춰 바꾸기
  - 정답 하드코딩(예: 판정 대신 `8,2,6,0`을 상수로 반환)
  - 검증판 수치 변경, `verify.sh`·기준선 수정, `|| true`로 실패 숨기기
  - 경고 일괄 억제(`#pragma warning disable` 남용, `NoWarn`)
  - 로그 접두어를 실제 동작 없이 찍기, 대본 원문 수정
- 검증판(기획서 §5)이 구현 결과와 다르면 테스트를 고치지 말고 멈춘다. 2026-12-19 사전 분석에서는 네 판 모두 문서 주장과 일치했다(HANDOFF D-05).

## 8. HANDOFF 갱신 의무

작업을 끝내거나 멈추기 전에 `docs/HANDOFF.md`를 반드시 갱신한다.
- **상태 줄**과 **마지막 갱신**(날짜, 에이전트·모델 이름)
- **완료** 항목과 증거: `verify.sh` 결과 줄, `game-run` 요약, 테스트 수
- **진행 중 / 블로커** (재현 명령 포함), **다음 작업** (정확한 첫 행동)
- 새 결정은 **결정 로그**에 `D-xx`로 추가한다. 기존 항목은 지우지 않고 "대체됨: D-yy"로 표시한다.
- **세션 로그**에 한 줄을 추가한다(날짜, 에이전트, 한 일, 결과).

## 9. Git

- 2026-12-19 git 저장소를 초기화했다(브랜치 `main`). 원격은 `origin` = `https://github.com/studysnack/wake_up_aizathoth.git`이고 **PUBLIC**이다. 비밀값(토큰, 키, 계정 정보)은 절대 커밋하지 않는다.
- 커밋은 사용자 승인 뒤에만 한다. `git push`는 사용자가 그 세션에서 명시적으로 요청한 경우에만 한다. force push는 금지다.
- 커밋을 허가받으면 마일스톤 단위로 커밋한다. 메시지는 `M1: …` 형식으로 쓰고, 도구가 요구하는 attribution 줄을 붙인다.
- **저장소에 없는 것** (로컬 `.git/info/exclude`로 제외, 기계마다 다름):
  - skillshare가 동기화한 스킬(`.agents/skills/` 전체, `.claude/skills/`의 awesome-gamedev 11개, `.skillshare-manifest.json`)
  - `.claude/settings.local.json`

  새로 clone한 기계에서는 사용자가 skillshare로 스킬을 동기화해야 §6의 스킬이 생긴다. Godot MCP 스킬 22개(`.claude/skills/`)는 저장소에 포함되어 있다.
