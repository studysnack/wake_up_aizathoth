# reference/puzzles — 퍼즐 "간단 구현" 참고 파일 (사용자 제공 예정)

- 사용자가 제공하는 간단한 구현 파일을 **원본 그대로** 넣는 곳이다. 언어는 무엇이든 된다. 에이전트는 수정하지 않는다.
- 이 폴더는 Godot 스캔(`reference/.gdignore`)과 게임 빌드(`wake_up_aizathoth.csproj`의 `Compile Remove="reference/**"`)에서 제외되어 있다. `.cs` 파일을 넣어도 게임 어셈블리에 섞이지 않는다.
- 로직은 `Core/Puzzles/`의 순수 C#으로 옮긴다(`ARCHITECTURE.md` §11).
