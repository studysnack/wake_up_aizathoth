# Art/Incoming — 외부 제공 원본 에셋 보관

- 시작 배경 이미지, 리깅된 캐릭터 등의 원본을 `Art/Incoming/<YYYYMMDD>_<이름>/`에 넣고 `main`에 커밋한다.
- 이 폴더는 Godot이 임포트하지 않는다(`.gdignore`). 게임용 파일은 담당 트랙이 `Art/Final/…` 고정 경로에 만든다(`ARCHITECTURE.md` §10).
- 에이전트는 이 폴더의 원본을 수정·삭제하지 않는다. 라이선스·제작자 정보를 함께 넣어 주면 `docs/CREDITS.md`에 기록한다.
