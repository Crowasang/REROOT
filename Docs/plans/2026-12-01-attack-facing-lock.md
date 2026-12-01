# 베는 동안 방향 고정 구현 계획

> **에이전트용:** superpowers:executing-plans로 진행한다.

**목표:** 공격 버튼을 누르고 있는 동안 바라보는 방향을 고정하고, 이동은 위치만 바꾼다.

**설계서:** [Docs/specs/2026-12-01-attack-facing-lock-design.md](../specs/2026-12-01-attack-facing-lock-design.md)

## 공통 규칙

- 브랜치 `fix/attack-direction`. 커밋 `fix:` / `doc:` 한글. `_camelCase`.
- 커밋하지 않는 것: `ProjectSettings/*`, `Assets/Plugins.meta`, 쿼터뷰 설계·계획 파일(다음 작업).

## 검토 포인트

1. 아주 작은 입력(스틱 떨림)으로 방향이 바뀌지 않는다. (Task 1)
2. 고정 중 반대 방향 이동 → 방향 그대로. (Task 1)
3. 서 있는 채로 풀림 → 방향 그대로. (Task 1)
4. 일시정지·세션 종료로 입력이 꺼져도 고정이 풀린다(`finally`). (Task 2, 플레이 확인)

### Task 1: PlayerFacing

- 만들기: `Assets/_Project/Scripts/Player/PlayerFacing.cs`
  - `PlayerFacing(Vector3 _initial)`, `Vector3 Direction`, `bool IsLocked`, `void OnMove(Vector3 _moveDirection)`, `void Lock()`, `void Unlock(Vector3 _currentMove)`
  - 움직임으로 인정하는 기준: `sqrMagnitude > 0.01f` (지금 `PlayerMovement`와 같음)
- 테스트: `Assets/_Project/Scripts/Editor/Tests/PlayerFacingTests.cs`
  - `Move_UpdatesDirection`: 동쪽 이동 → `Direction == right`
  - `TinyMove_KeepsDirection`: `(0.05,0,0)` → 처음 방향 그대로
  - `Locked_MoveKeepsDirection`: 북쪽에서 `Lock`, 남쪽 이동 → 북쪽
  - `UnlockWhileMoving_FacesMove`: 고정 중 남쪽 이동 → `Unlock(남쪽)` → 남쪽
  - `UnlockStanding_KeepsDirection`: `Unlock(zero)` → 그대로
- 커밋 `fix: 바라보는 방향 규칙을 PlayerFacing으로 분리하고 고정 기능 추가`

### Task 2: 이동·공격 연결

- 수정: `PlayerMovement.cs` — `_facingDirection` 대신 `PlayerFacing`, `LockFacing()`, `UnlockFacing()` 추가, `FacingDirection => _facing.Direction`
- 수정: `PlayerAttack.cs` — `HoldAttackAsync` 시작에 `LockFacing()`, `finally`에 `UnlockFacing()`; "휘두르는 도중에 방향을 바꾸면…" 주석 수정
- 확인: 컴파일, EditMode 전체 통과, 플레이 모드(사용자에게 미리 알림)
- 커밋 `fix: 베는 동안 방향을 고정하고 이동만 하게 함`

### Task 3: 문서

- `Docs/ARCHITECTURE.md`의 `PlayerController` 줄에 `PlayerFacing` 추가, 설계서·계획서
- 커밋 `doc: 베는 동안 방향 고정 반영`
