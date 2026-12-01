# REROOT

Unity 6 (6000.3) 3D(URP) 정면 쿼터뷰(카메라 45도로 내려다보기, 좌우 회전 없음) 벌목·강화·환생 게임. 포트폴리오 겸 출시 후보.

- 게임 기획(스테이지, 재화, 강화, 환생, 엔딩): [Docs/GAME_DESIGN.md](GAME_DESIGN.md)
- 코드 작성 규칙: [Docs/CODE_CONVENTION.md](CODE_CONVENTION.md)
- 커밋·브랜치 규칙: [Docs/GIT_CONVENTION.md](GIT_CONVENTION.md)
- 맵·자연물 아트: [Docs/자연물 설계의 기본 원리.md](<자연물 설계의 기본 원리.md>)
- 텍스처(PBR·웨더링): [Docs/텍스쳐관련 기본 가이드라인.md](<텍스쳐관련 기본 가이드라인.md>)
- 프로젝트 에셋은 `Assets/_Project/` 아래에 둔다.
- 비동기는 UniTask, 이벤트·반응형 값은 R3를 쓴다.
- 밸런스 수치는 ScriptableObject(`Assets/_Project/Data/`)에 둔다.
