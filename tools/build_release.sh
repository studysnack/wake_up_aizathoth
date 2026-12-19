#!/usr/bin/env bash
# 배포 빌드: macOS 단일 .app + Windows 단일 .exe를 build/ 아래에 만든다.
#   build/macos/wake_up_aizathoth.app
#   build/windows-onefile/wake_up_aizathoth.exe   (Godot exe + rigby_godot.dll을 품은 런처)
# 필요: Godot 4.8 .NET(/Applications/Godot_mono.app), 내보내기 템플릿 4.8.stable.mono, .NET 10 SDK.
set -euo pipefail
cd "$(dirname "$0")/.."
GODOT=/Applications/Godot_mono.app/Contents/MacOS/Godot

./scripts/verify.sh

rm -rf build/macos build/windows-export build/windows-onefile
mkdir -p build/macos build/windows-export build/windows-onefile
touch build/.gdignore  # Godot 에디터가 빌드 결과물을 가져오지 않게 한다

"$GODOT" --headless --path . --export-release "macOS" build/macos/wake_up_aizathoth.app
"$GODOT" --headless --path . --export-release "Windows Desktop" build/windows-export/wake_up_aizathoth.exe
test -f build/windows-export/rigby_godot.dll

# bin/obj(.cs 포함)는 저장소 밖 임시 폴더에 만든다. 저장소 안에 두면 게임 프로젝트가 그 .cs까지 컴파일해 빌드가 깨진다.
ARTIFACTS=$(mktemp -d)
dotnet publish tools/windows_launcher/Launcher.csproj -c Release -o build/windows-onefile \
  --artifacts-path "$ARTIFACTS" -p:PayloadDir="$PWD/build/windows-export/"
rm -rf "$ARTIFACTS"

# 내보낸 macOS 앱이 에러 없이 켜지는지 확인한다(헤드리스, 4초).
LOG=$(mktemp)
"build/macos/wake_up_aizathoth.app/Contents/MacOS/wake up aizathoth" --headless --quit-after 240 >"$LOG" 2>&1
if grep -E "^(ERROR|SCRIPT ERROR)" "$LOG"; then
  echo "[build] FAIL: 내보낸 macOS 앱 실행 중 에러"; exit 1
fi
grep -q "ROUTE BOOT->" "$LOG" || { echo "[build] FAIL: 부팅 로그 없음"; cat "$LOG"; exit 1; }
rm -f "$LOG"

ls -la build/macos build/windows-onefile
echo "[build] OK"
