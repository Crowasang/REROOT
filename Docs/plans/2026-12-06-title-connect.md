# 메인 화면 접속 (2026-12-06)

메인 화면에서 방을 만들거나 참가 코드로 들어간다. 접속이 끝난 뒤에 협동 씬으로 넘어간다. 접속이 실패하면 숲 씬을 아예 불러오지 않는다.

## 바뀌는 구조

| 항목 | 전 | 후 |
|---|---|---|
| NetworkManager | `CoopScene` 안 오브젝트 | Root가 프리팹(`Prefabs/Core/NetworkManager`)으로 만들어 씬을 넘어 유지 |
| 접속 서비스 | `CoopLifetimeScope`의 `RelayConnectionService` | Root에 등록. `CoopSettings`도 Root가 가진다 |
| 접속 화면 | `CoopScene`의 `ConnectPanel` | `TitleScene`의 `ConnectPanel`(함께 하기 → 창). Back은 창을 닫는다 |
| 협동 씬 이동 | 메인 화면이 `ISceneLoader`로 불러온 뒤 접속 | 호스트가 접속되면 NGO 씬 관리로 `CoopScene`을 불러오고, 참가자는 NGO가 따라 불러온다(중간 참가 포함) |
| 씬 NetworkObject | 씬 관리 끔 + `ScenePlacedObjectHandler` | NGO 씬 관리가 맞춘다. 핸들러와 `_sceneNetworkObjects` 목록 삭제 |
| 플레이어 스폰 | 승인할 때 NGO가 자동 스폰 | 승인은 스폰하지 않는다. 서버의 `CoopPlayerSpawner`가 씬을 다 불러온 사람(호스트는 씬 시작, 참가자는 `OnSynchronizeComplete`)에게 스폰한다 |
| 나가기·끊김 | 협동 씬의 접속 화면으로 돌아감 | 메인 화면으로 돌아가고, 이유("Host left" 등)를 메인 화면 접속 창에 띄운다 |
| 협동 씬을 바로 플레이 | 접속 화면이 뜸 | 접속이 없으면 메인 화면으로 보낸다 |

## 클래스

| 클래스 | 위치 | 맡는 일 |
|---|---|---|
| `RelayConnectionService` | Root | 그대로(로그인, Relay, 승인). 승인은 플레이어를 만들지 않는다 |
| `CoopSessionFlow` | Root(엔트리 포인트) | 호스트가 접속되면 `CoopScene`을 NGO로 불러온다. 협동 씬에서 끊기면 이유를 맡겨 두고 메인 화면으로 간다 |
| `CoopPlayerSpawner` | CoopScene(엔트리 포인트) | 서버에서 플레이어 스폰 |
| `CoopSceneGuard` | CoopScene(엔트리 포인트) | 접속 없이 열리면 메인 화면으로 |
| `ConnectPresenter` | TitleScene | 함께 하기로 창을 열고 Host·Join·Back, 맡겨 둔 끊김 이유를 띄운다 |

## 에디터 작업

- 한 번만 쓰는 메뉴 `REROOT/Coop/Move Network To Root`(옮긴 뒤 삭제): `CoopScene`의 NetworkManager를 프리팹으로 옮기고(씬 관리 켬, 플레이어 프리팹 비움), Root 프리팹에 연결한 뒤 씬에서 NetworkManager와 접속 화면을 지운다.
- 메뉴 `REROOT/Build Title Scene`: 접속 창까지 만든다.

## 확인

- EditMode: `ConnectPresenterTests`(메인 화면 창), `CoopSessionFlow`의 판단은 순수 클래스로 빼서 테스트.
- 플레이: 메인 화면 → 방 만들기 → 숲, 다른 창에서 코드로 참가(중간 참가), 나가기·호스트 종료 시 메인 화면과 이유.
