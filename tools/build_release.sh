#!/usr/bin/env bash
# 배포 빌드: macOS 단일 .app + Windows 단일 .exe를 build/ 아래에 만든다.
#   ./tools/build_release.sh          → build/macos/wake_up_aizathoth.app
#                                       build/windows-onefile/wake_up_aizathoth.exe
#   ./tools/build_release.sh --debug  → build/macos-debug/wake_up_aizathoth_debug.app (+ .command: 터미널 로그 창)
#                                       build/windows-debug/wake_up_aizathoth_debug.exe (더블클릭하면 터미널 창에 로그)
#   디버그 빌드는 퍼즐 정답을 `PUZZLE_ANSWER`로 로그에 찍고, `-- --start=P03`처럼 장면으로 바로 들어갈 수 있다.
# Windows 단일 exe = Godot exe + rigby_godot.dll을 품은 런처(tools/windows_launcher).
# 필요: Godot 4.8 .NET(/Applications/Godot_mono.app), 내보내기 템플릿 4.8.stable.mono, .NET 10 SDK.
set -euo pipefail
cd "$(dirname "$0")/.."
GODOT=/Applications/Godot_mono.app/Contents/MacOS/Godot

EXPORT=--export-release
SUFFIX=""
CONSOLE=false
MAC=build/macos
WIN_EXPORT=build/windows-export
WIN_ONE=build/windows-onefile
if [[ "${1:-}" == "--debug" ]]; then
  EXPORT=--export-debug
  SUFFIX=_debug
  CONSOLE=true  # 디버그 단일 exe는 터미널 창에 로그를 띄운다
  MAC=build/macos-debug
  WIN_EXPORT=build/windows-export-debug
  WIN_ONE=build/windows-debug
fi
APP="$MAC/wake_up_aizathoth$SUFFIX.app"

./scripts/verify.sh

rm -rf "$MAC" "$WIN_EXPORT" "$WIN_ONE"
mkdir -p "$MAC" "$WIN_EXPORT" "$WIN_ONE"
touch build/.gdignore  # Godot 에디터가 빌드 결과물을 가져오지 않게 한다

"$GODOT" --headless --path . "$EXPORT" "macOS" "$APP"
# 런처는 안쪽 exe 이름을 wake_up_aizathoth.exe로 고정해 품는다. 바깥 런처 이름만 바꾼다.
"$GODOT" --headless --path . "$EXPORT" "Windows Desktop" "$WIN_EXPORT/wake_up_aizathoth.exe"
test -f "$WIN_EXPORT/rigby_godot.dll"
if [[ "$CONSOLE" == true ]]; then test -f "$WIN_EXPORT/wake_up_aizathoth.console.exe"; fi

# bin/obj(.cs 포함)는 저장소 밖 임시 폴더에 만든다. 저장소 안에 두면 게임 프로젝트가 그 .cs까지 컴파일해 빌드가 깨진다.
ARTIFACTS=$(mktemp -d)
dotnet publish tools/windows_launcher/Launcher.csproj -c Release -o "$WIN_ONE" \
  --artifacts-path "$ARTIFACTS" -p:PayloadDir="$PWD/$WIN_EXPORT/" -p:ConsoleLauncher=$CONSOLE
rm -rf "$ARTIFACTS"
if [[ -n "$SUFFIX" ]]; then
  mv "$WIN_ONE/wake_up_aizathoth.exe" "$WIN_ONE/wake_up_aizathoth$SUFFIX.exe"
fi

# 내보낸 macOS 앱이 에러 없이 켜지는지 확인한다(헤드리스, 4초).
LOG=$(mktemp)
"$APP/Contents/MacOS/wake up aizathoth" --headless --quit-after 240 >"$LOG" 2>&1
if grep -E "^(ERROR|SCRIPT ERROR)" "$LOG"; then
  echo "[build] FAIL: 내보낸 macOS 앱 실행 중 에러"; exit 1
fi
grep -q "ROUTE BOOT->" "$LOG" || { echo "[build] FAIL: 부팅 로그 없음"; cat "$LOG"; exit 1; }
rm -f "$LOG"

ls -la "$MAC" "$WIN_ONE"
echo "[build] OK"
