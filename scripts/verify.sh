#!/usr/bin/env bash
# wake_up_aizathoth — 마일스톤 공용 검증 게이트
#
# 사용법
#   ./scripts/verify.sh                  검증 실행 (모든 에이전트가 .cs/JSON 변경 후 반드시 실행)
#   ./scripts/verify.sh --init-baseline  보호 구역 기준선(scripts/protected.sha256) 재생성
#                                        ※ 사용자의 명시적 승인 없이 실행 금지 (AGENTS.md §4)
#
# 단계
#   1) 보호 구역 무결성: addons/, scripts/verify.sh, .mcp.json, .agents/mcp_config.json,
#      .codex/config.toml, wake_up_aizathoth.csproj의 MCP NuGet 참조 줄
#   2) 규약 검사: Core/ 순수 C#(Godot 의존 금지), Unity API 금지
#   3) JSON 계약 파일 문법 검사: data/*.json
#   4) dotnet build --nologo -v minimal   (실패 시 마지막 30줄만 출력)
#   5) dotnet test (tests/Core.Tests가 있을 때만, 실패 시 마지막 30줄만 출력)
# 종료 코드: 0 = 통과, 그 외 = 실패 (실패한 단계 번호를 출력)

set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT" || exit 90

PROJECT_CSPROJ="wake_up_aizathoth.csproj"
TEST_CSPROJ="tests/Core.Tests/Core.Tests.csproj"
BASELINE="scripts/protected.sha256"
PROTECTED_FILES=("scripts/verify.sh" ".mcp.json" ".agents/mcp_config.json" ".codex/config.toml")

if command -v sha256sum >/dev/null 2>&1; then
  hash_stdin() { sha256sum | awk '{print $1}'; }
elif command -v shasum >/dev/null 2>&1; then
  hash_stdin() { shasum -a 256 | awk '{print $1}'; }
else
  echo "[verify] FAIL: sha256sum/shasum 이 없습니다." >&2; exit 91
fi

TMP_DIR="$(mktemp -d "${TMPDIR:-/tmp}/verify.XXXXXX")"
trap 'rm -rf "$TMP_DIR"' EXIT

# 보호 구역의 현재 해시 목록을 "해시  경로" 형식으로 출력한다.
# addons/ 의 *.import 는 Godot 에디터가 재임포트 때 다시 쓰는 메타데이터라 제외한다.
protected_manifest() {
  local f
  if [ -d addons ]; then
    while IFS= read -r -d '' f; do
      printf '%s  %s\n' "$(hash_stdin < "$f")" "$f"
    done < <(find addons -type f ! -name '*.import' ! -name '.DS_Store' -print0 | LC_ALL=C sort -z)
  fi
  for f in "${PROTECTED_FILES[@]}"; do
    if [ -f "$f" ]; then printf '%s  %s\n' "$(hash_stdin < "$f")" "$f"
    else printf '%s  %s\n' "MISSING" "$f"; fi
  done
  printf '%s  %s\n' \
    "$(grep -E '<PackageReference Include="(com\.IvanMurzak\.|Microsoft\.CodeAnalysis)' "$PROJECT_CSPROJ" | sed -e 's/[[:space:]]*$//' | hash_stdin)" \
    "$PROJECT_CSPROJ#mcp-package-references"
}

if [ "${1:-}" = "--init-baseline" ]; then
  protected_manifest > "$BASELINE"
  echo "[verify] 기준선 생성: $BASELINE ($(wc -l < "$BASELINE" | tr -d ' ')개 항목)"
  echo "[verify] 이 작업은 사용자 승인 기록을 docs/HANDOFF.md 결정 로그에 남겨야 합니다."
  exit 0
fi

fail() { echo "[verify] FAIL (단계 $1): $2" >&2; exit "$1"; }

# ---- 1) 보호 구역 무결성 ----------------------------------------------------
[ -f "$BASELINE" ] || fail 1 "$BASELINE 가 없습니다. 사용자 승인 후 './scripts/verify.sh --init-baseline'."
protected_manifest > "$TMP_DIR/now.sha256"
if ! diff -u "$BASELINE" "$TMP_DIR/now.sha256" > "$TMP_DIR/protected.diff"; then
  echo "[verify] 보호 구역 변경 감지 (- 기준선 / + 현재):" >&2
  grep -E '^[+-][^+-]' "$TMP_DIR/protected.diff" | head -n 30 >&2
  fail 1 "보호 구역이 변경되었습니다. 되돌리거나 사용자 승인을 받으세요."
fi
echo "[verify] 1/5 보호 구역 무결성 OK ($(wc -l < "$BASELINE" | tr -d ' ')개 항목)"

# ---- 2) 규약 검사 -----------------------------------------------------------
if [ -d Core ]; then
  if grep -RInE --include='*.cs' '^[[:space:]]*using[[:space:]]+Godot|Godot\.' Core > "$TMP_DIR/core.txt"; then
    head -n 30 "$TMP_DIR/core.txt" >&2
    fail 2 "Core/ 는 순수 C# 이어야 합니다 (Godot 참조 금지)."
  fi
fi
if grep -RInE --include='*.cs' --exclude-dir=addons --exclude-dir=.godot --exclude-dir=.claude \
     --exclude-dir=.agents --exclude-dir=.codex --exclude-dir=.git --exclude-dir=bin --exclude-dir=obj \
     'UnityEngine|MonoBehaviour|ScriptableObject|[^A-Za-z]Debug\.Log\(' . > "$TMP_DIR/unity.txt"; then
  head -n 30 "$TMP_DIR/unity.txt" >&2
  fail 2 "Unity API 사용이 감지되었습니다."
fi
echo "[verify] 2/5 규약 검사 OK"

# ---- 3) JSON 계약 문법 --------------------------------------------------------
json_count=0
if [ -d data ]; then
  command -v python3 >/dev/null 2>&1 || fail 3 "data/*.json 검사에 python3 가 필요합니다."
  while IFS= read -r -d '' f; do
    json_count=$((json_count + 1))
    python3 -I -m json.tool "$f" > /dev/null 2> "$TMP_DIR/json.err" || { cat "$TMP_DIR/json.err" >&2; fail 3 "JSON 문법 오류: $f"; }
  done < <(find data -type f -name '*.json' -print0 | LC_ALL=C sort -z)
fi
echo "[verify] 3/5 JSON 문법 OK (${json_count}개)"

# ---- 4) dotnet build ---------------------------------------------------------
if ! dotnet build "$PROJECT_CSPROJ" --nologo -v minimal > "$TMP_DIR/build.log" 2>&1; then
  tail -n 30 "$TMP_DIR/build.log" >&2
  fail 4 "dotnet build 실패"
fi
echo "[verify] 4/5 dotnet build OK ($(grep -Eo '경고 [0-9]+개|[0-9]+ Warning\(s\)' "$TMP_DIR/build.log" | head -n 1 || true))"

# ---- 5) dotnet test (M2 이후) -------------------------------------------------
if [ -f "$TEST_CSPROJ" ]; then
  if ! dotnet test "$TEST_CSPROJ" --nologo -v minimal > "$TMP_DIR/test.log" 2>&1; then
    tail -n 30 "$TMP_DIR/test.log" >&2
    fail 5 "dotnet test 실패"
  fi
  echo "[verify] 5/5 dotnet test OK ($(grep -E '(통과|Passed|성공)!?' "$TMP_DIR/test.log" | tail -n 1 | sed 's/^[[:space:]]*//'))"
else
  echo "[verify] 5/5 dotnet test 건너뜀 ($TEST_CSPROJ 없음 — M2에서 생성)"
fi

echo "[verify] PASS"
exit 0
