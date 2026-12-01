# 대각선 쿼터뷰 카메라 설계

## 목적

- 위에서 65도로 내려다보는 지금 카메라를 **대각선 쿼터뷰**(좌우 45도, 내려다보는 각도 약 38도)로 바꾼다.
- 나무의 높이와 쓰러지는 모습이 잘 보여서, 베는 손맛("도파민")이 살아나게 하는 것이 목적이다.

## 목표 / 하지 않을 것

| 목표 | 하지 않을 것 |
|---|---|
| 카메라 회전을 대각선 쿼터뷰로 | 맵 바깥 장식, 나무 배치 변경 |
| WASD를 화면 기준 방향으로 (W = 화면 위쪽) | 카메라 회전 조작(Q/E) |
| 플레이어 첫 방향을 화면 아래쪽으로 | 직교(아이소메트릭) 카메라 |
| 맵 가장자리 빈 공간이 덜 보이게 여백 조정 | |
| 120fps 유지 확인, 문서의 카메라 설명 수정 | |

**실패로 보는 것:** 키를 누른 방향과 화면에서 움직이는 방향이 다른 것. 카메라 각도를 코드 여러 곳에 따로 적어 두는 것.

## 방법 비교 (이동 방향을 어디서 정하나)

| 방법 | 결정 |
|---|---|
| **`ICameraController`가 카메라 좌우 회전을 알려주고, `PlayerSpawner`가 플레이어에 넘김** | **선택.** 카메라가 유일한 기준이라 각도를 바꿔도 이동이 따라온다 |
| `PlayerMovement`가 `Camera.main`을 찾아 씀 | 제외. 찾아 쓰기 금지 규칙 위반 |
| 각도를 데이터(SO)에 따로 적음 | 제외. 카메라와 값이 둘로 갈라짐 |

사용자가 B(대각선 쿼터뷰)를 골랐고, 위 방법은 하나뿐이라 함께 승인받았다.

## 설계

- `GameCamera` 오브젝트 회전: (38, 45, 0). Cinemachine `PositionComposer`가 지금처럼 포커스를 따라간다. 거리(17), FOV(35), Far Clip(60)은 화면을 보며 조정한다. 원근 카메라 유지.
- `ICameraController`에 `Quaternion PlanarRotation`(카메라의 좌우 회전만, 수평면 기준)을 추가한다.
- 입력 변환은 순수 함수로 둔다: `MoveBasis.ToWorld(Vector2 _input, Quaternion _planarRotation) → Vector3` (길이 1 이하로 자름).
- `PlayerMovement`는 이미 `[Inject] Construct(PlayerStats)`로 주입받으므로 여기에 `ICameraController`를 더 받는다(`PlayerSpawner`가 컨테이너로 플레이어를 만들어 자동 주입). 입력이 올 때마다 `PlanarRotation`으로 변환한다. 첫 방향은 `PlanarRotation × 뒤쪽`(화면 아래쪽).
  - 내 결정: 처음엔 `PlayerSpawner`가 회전을 넘기는 방식을 말했지만, 기존 주입 경로를 쓰는 쪽이 코드가 적고 카메라 각도가 바뀌어도 바로 따라간다.
- `GameCamera._edgeInset`을 좌우·앞뒤 같은 값으로 맞춘다(인스펙터 값).
- 문서: `CLAUDE.md`의 "3/4 top-down … ~55°" 문구, `ARCHITECTURE.md`의 `ICameraController` 설명.

## 만드는 사람에게 맡기는 것

- 정확한 각도·거리·여백 수치(화면을 보며).
- `PlanarRotation`을 카메라 Transform에서 계산하는 방식.

## 변경 (2026-12-01, 사용자 결정)

- 대각선으로 플레이해 본 뒤 사용자가 **정면 쿼터뷰**(좌우 회전 없음, 45도로 내려다보기)로 바꾸기로 했다. `GameCamera` 회전 (45, 0, 0), 여백 `_edgeInset` (9, 6).
- 이동 변환(`MoveBasis`, `PlanarRotation`)은 그대로 둔다. 좌우 회전이 0이면 지금과 같고, 나중에 각도를 다시 돌려도 이동이 따라온다.
