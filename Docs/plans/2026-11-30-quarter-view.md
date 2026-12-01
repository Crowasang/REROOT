# 대각선 쿼터뷰 구현 계획

> **에이전트용:** superpowers:executing-plans로 작업 단위로 진행한다. 단계는 체크박스(`- [ ]`)로 표시한다.

**목표:** 카메라를 대각선 쿼터뷰(좌우 45도, 내려다보기 약 38도)로 바꾸고, WASD를 화면 기준 방향으로 돌린다.

**구조:** 카메라의 좌우 회전을 `ICameraController.PlanarRotation`으로 내보내고, `PlayerMovement`가 주입받아 순수 함수 `MoveBasis.ToWorld`로 입력을 변환한다. 카메라 각도는 씬의 `GameCamera` Transform 한 곳에만 있다.

**기술:** Unity 6000.3, Cinemachine 3, VContainer, R3, Unity Test Framework(EditMode).

**설계서:** [Docs/specs/2026-11-30-quarter-view-design.md](../specs/2026-11-30-quarter-view-design.md)

## 공통 규칙

- 브랜치 `feat/quarter-view` (dev에서). **애니메이션 세션(같은 폴더)이 브랜치를 바꾸거나 커밋 중이 아님을 확인한 뒤** 만든다.
- 커밋 `feat:` / `doc:` 한글. `_camelCase`, Update 금지, 인터페이스 주입.
- 테스트: `Scripts/Editor/Tests/`, Unity Test Runner EditMode 전체 실행.
- 커밋하지 않는 것: `ProjectSettings/ProjectSettings.asset`(DOTWEEN 정의), `Assets/Plugins.meta`, `Art/Varco/`.

## 검토 포인트

1. **대각선 입력(W+D):** 길이가 1을 넘지 않아 대각선이 더 빠르지 않다. (Task 1 테스트)
2. **카메라가 기울어져 있음(피치 38도):** 이동 기준에는 좌우 회전만 들어가고, 위아래로 움직이지 않는다(y = 0). (Task 2 테스트)
3. **입력 없음(0, 0):** 바라보는 방향이 바뀌지 않는다. (기존 동작 유지, Task 2)
4. **카메라 주입 없이 만든 플레이어(테스트·다른 씬):** 회전 없음으로 동작한다. (Task 2)
5. **화면에 나무가 늘어남:** 플레이 모드에서 120fps 이상인지 확인한다. (Task 4)

---

### Task 1: 입력 → 월드 방향 변환

**파일:**
- 만들기: `Assets/_Project/Scripts/Player/MoveBasis.cs`
- 테스트: `Assets/_Project/Scripts/Editor/Tests/MoveBasisTests.cs`

**인터페이스:**
- 만드는 것: `static Vector3 MoveBasis.ToWorld(Vector2 _input, Quaternion _planarRotation)` — `_planarRotation * (x, 0, y)`, 길이 1 이하로 자름.

- [ ] **1단계: 실패하는 테스트**
  - `NoRotation_UpIsForward`: `(0,1)`, `identity` → `(0,0,1)`
  - `Yaw45_UpIsScreenUp`: `(0,1)`, `Euler(0,45,0)` → `(0.7071, 0, 0.7071)`
  - `Yaw45_RightIsScreenRight`: `(1,0)`, `Euler(0,45,0)` → `(0.7071, 0, -0.7071)`
  - `Diagonal_ClampedToOne`: `(1,1)`, `identity` → 길이 1
  - 비교는 `Vector3.Distance < 0.001f`
- [ ] **2단계: 실패 확인 (스텁이 `Vector3.zero` 반환)**
- [ ] **3단계: 구현, 통과 확인**
- [ ] **4단계: 커밋** `feat: 입력을 화면 기준 월드 방향으로 바꾸는 변환 추가`

### Task 2: 카메라 좌우 회전 전달과 이동 연결

**파일:**
- 수정: `Assets/_Project/Scripts/Core/Interfaces/ICameraController.cs` — `Quaternion PlanarRotation { get; }` (주석: 카메라의 좌우 회전만, 수평면 기준)
- 수정: `Assets/_Project/Scripts/Core/GameCamera.cs` — `PlanarRotation => Quaternion.Euler(0f, transform.eulerAngles.y, 0f)`
- 수정: `Assets/_Project/Scripts/Player/PlayerMovement.cs` — `Construct(PlayerStats _stats, ICameraController _camera)`; `OnMove`에서 `MoveBasis.ToWorld(_input, PlanarRotation)`; 카메라가 없으면 `Quaternion.identity`; `Construct`에서 첫 방향 `PlanarRotation * Vector3.back`; 맨 위 주석을 "입력의 위쪽(W)이 화면 위쪽"으로.
- 테스트: `Assets/_Project/Scripts/Editor/Tests/GameCameraTests.cs`

- [ ] **1단계: 실패하는 테스트** — `PlanarRotation_IgnoresPitch`: GameObject에 `GameCamera` 추가, 회전 `(38, 45, 0)` → `PlanarRotation * Vector3.forward`가 `(0.7071, 0, 0.7071)`(y = 0).
- [ ] **2단계: 실패 확인 (컴파일 오류: `PlanarRotation` 없음)**
- [ ] **3단계: 구현, 전체 테스트 통과 확인.** `ICameraController`를 구현하는 다른 클래스(가짜 포함)가 있으면 같이 맞춘다.
- [ ] **4단계: 커밋** `feat: 이동 방향을 카메라 좌우 회전에 맞춤`

### Task 3: 카메라 각도와 여백

**파일:**
- 수정: `Assets/_Project/Scenes/GameScene.unity` — `GameCamera` 회전 `(38, 45, 0)`, `_edgeInset` 좌우·앞뒤 같은 값, 필요하면 `CameraDistance`·FOV 조정.

- [ ] **1단계: 값 바꾸기** (Unity 에디터, 씬 저장).
- [ ] **2단계: 화면 확인** — `Unity_Camera_Capture`로 맵 가운데와 모서리 근처를 찍어 플레이어·나무가 잘 보이는지, 모서리 빈 공간이 과하지 않은지 본다. 스크린샷을 사용자에게 보여준다.
- [ ] **3단계: 커밋** `feat: 카메라를 대각선 쿼터뷰로 변경`

### Task 4: 문서와 확인

**파일:**
- 수정: `CLAUDE.md` — 첫 줄 "3/4 top-down (quarter view)" → "diagonal quarter view (camera yaw 45°, pitch ~38°)", 아트 제약의 "~55°" → "~38° from a 45° diagonal".
- 수정: `Docs/ARCHITECTURE.md` — `GameCamera`(`ICameraController`) 설명에 `PlanarRotation`과 이동 기준.
- 수정: `Docs/CONVENTION.md` 첫 줄의 "3/4 탑다운(쿼터뷰)" 문구.
- 설계서·계획서.

- [ ] **1단계: 문서 수정, 커밋** `doc: 대각선 쿼터뷰 반영`
- [ ] **2단계: 플레이 모드 확인 (사용자에게 미리 알림)** — WASD가 화면 방향대로 가는지, 첫 방향, fps(Stats 또는 `1/Time.unscaledDeltaTime` 평균) 120 이상.
- [ ] **3단계: 최종 검토** (새 검토자), 중요 지적 수정.
