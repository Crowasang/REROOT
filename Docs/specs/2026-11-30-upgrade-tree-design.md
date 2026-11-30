# 강화 스킬트리 화면 설계

## 목적

- 결과 창 다음에 강화 화면을 넣어 **베기 → 나무로 강화 → 다시 숲** 순환을 완성한다.
- 게임 전체 길이는 엔딩까지 약 1시간. 세션 60~100번, 강화 30~50개를 담을 수 있어야 한다.
- 엔딩은 트리 맨 끝의 **Ending 노드**를 사면 본다.

## 목표 / 하지 않을 것

| 목표 | 하지 않을 것 (이번 작업 밖) |
|---|---|
| 스킬트리 기능(선행 강화, 열림 판정) | 노드 30~50개 채우기, 밸런스 조정 |
| 강화 화면(노드, 연결선, 드래그·줌, 툴팁, 구매) | 엔딩 연출, 타이틀 씬 |
| `ResultState → UpgradeState → ForestState` 흐름 | 세이브 구조 변경 |
| Ending 노드 구매 → 엔딩 씬 전환 | 새 매니저·새 강화 시스템 |
| 노드 누락·순환을 잡는 에디터 검사 | |

**실패로 보는 것:** 기존 `UpgradeService`/`StatService`와 따로 노는 강화 로직이 생기는 것. 노드를 추가할 때마다 코드를 고쳐야 하는 것.

## 제약

- 기존 시스템 위에 짓는다(`IUpgradeService`, `IWallet`, `IGameStateMachine`, `ISceneLoader`).
- 코드 규칙: Update 금지, 인터페이스 주입, `_camelCase`, R3 읽기 전용 노출, UniTask에 `CancellationToken`.
- 연출은 DOTween(설치됨, `Assets/Plugins/Demigiant`, 깃 제외).
- UI 문구는 영어.

## 방법 비교

| 방법 | 장점 | 단점 | 결정 |
|---|---|---|---|
| 1. 노드 좌표를 `UpgradeData`에 적음 | 모든 정보가 데이터에 있음 | 노드 50개 위치를 숫자로 맞춰야 함 | — |
| **2. 노드를 UI 프리팹에 직접 배치** | 씬 뷰에서 보면서 트리 모양을 잡음 | 위치(프리팹)와 관계(데이터)가 나뉨 → 에디터 검사로 보완 | **선택** |
| 3. 선행 관계로 자동 배치 | 배치 작업 없음 | 모양을 못 잡아 단조로움 | 제외 |

사용자가 2번을 골랐다. 트리 모양을 자주 고칠 것이라 눈으로 배치하는 쪽이 빠르다.

## 설계

### 데이터

- `UpgradeData`에 `_prerequisites`(`UpgradeData[]`) 추가. 비어 있으면 처음부터 열려 있다.
- `UpgradeCatalog`에 `_endingUpgrade`(`UpgradeData`) 추가. 이 강화를 사면 엔딩.
- 세이브는 그대로(강화 id → 레벨). 열림은 레벨에서 계산하므로 저장하지 않는다.

### 열림 판정 (`IUpgradeService`에 추가)

- `bool IsUnlocked(UpgradeData)`: 선행 강화가 **모두** 1레벨 이상이면 true. (내 결정: 갈래가 합쳐지는 Ending 노드를 위해 "모두".)
- `CanPurchase`는 `IsUnlocked`도 확인한다.

### 화면 상태

| 노드 상태 | 보이는 모습 |
|---|---|
| 숨김 (선행 미충족) | 안 보임. 연결선도 안 보임 |
| 열림, 살 수 있음 | 밝게 + 비용 |
| 열림, 나무 부족 | 어둡게 + 비용(빨강) |
| 일부 구매 | 밝게 + `Lv n/max` |
| 최대 | 테두리 강조 + `MAX` |

(내 결정: 다음 노드를 미리 "?"로 보여주는 연출은 노드가 채워진 뒤 판단.)

### 조작 (PC)

- 드래그로 이동, 마우스 휠로 확대·축소(범위 제한).
- 노드에 마우스를 올리면 툴팁: 이름, 설명, 레벨, 다음 비용.
- 노드 클릭 = 구매. 성공하면 DOTween 펀치 연출, 실패하면 흔들림.
- 위쪽에 보유 나무, 오른쪽 아래에 `Start` 버튼(숲으로).

### 클래스

| 클래스 | 종류 | 맡는 일 |
|---|---|---|
| `UpgradeState` | `IGameState` | 화면 열기·닫기, 노드 클릭 → `TryPurchase`, 갱신, Ending이면 `ISceneLoader.LoadAsync(SceneId.Ending)`, Start → `ForestState` |
| `IUpgradeTreeView` | 뷰 인터페이스 (`UI/Views/`) | `OnNodeClicked`, `OnStartClicked`, `Show`, `Hide`, `SetWood`, `SetNode(데이터, 상태, 레벨, 비용)`, `PlayPurchased`, `PlayRejected` |
| `UpgradeTreePanel` | MonoBehaviour, 뷰 구현 | 자식 노드 모으기, 연결선 그리기, 드래그·줌, 툴팁 |
| `UpgradeNodeView` | MonoBehaviour | 노드 하나. `UpgradeData` 참조, 상태별 모습, 클릭·호버 알림 |
| `UpgradeNodeState` | enum | Hidden / Affordable / TooExpensive / Owned / Maxed |
| `UpgradeTreeValidator` | 에디터 메뉴 | 카탈로그에 있는데 노드가 없음, 노드는 있는데 카탈로그에 없음, 중복, 선행 순환을 경고 |

- 뷰는 시스템을 모르고 표시와 클릭 알림만 한다(기존 `SessionEndPanel`과 같음).
- `ResultState`의 Continue 목적지를 `UpgradeState`로 바꾼다.
- `GameLifetimeScope`: `UpgradeState` 등록, `UpgradeTreePanel` 뷰 등록.

### 엔딩

- Ending 강화는 `_endingUpgrade`와 `_upgrades` 목록 **둘 다**에 넣는다. 목록에 없으면 `UpgradeService.Load`가 레벨을 버린다. 최대 레벨은 1. 검사기가 둘이 맞는지 확인한다.
- **확인 창 (내 결정):** Ending 노드를 누르면 바로 사지 않고 "End your journey?" 확인 창을 띄운다. 되돌릴 수 없고 바로 씬이 바뀌어서 실수 클릭을 막는다. `IUpgradeTreeView`에 `ShowEndingConfirm()`, `OnEndingConfirmed`, `OnEndingCanceled`를 둔다.
- 확인하면 구매 → `ISceneLoader.LoadAsync(SceneId.Ending)`(저장은 `SceneLoader`가 먼저 한다).
- **엔딩 후 (사용자 결정):** 진행은 그대로 이어진다. 이미 산 Ending 노드는 MAX로 보이지만 누를 수 있고, 누르면 확인 창 없이 엔딩을 다시 본다.
- `EndingScene`은 임시로 만든다: "The End" 문구, `Back to Forest`(GameScene으로), `Quit`. 연출은 나중에.
- **Build Settings (사용자 승인):** `GameScene`, `EndingScene`을 등록하고 옛 `SampleScene`은 뺀다. `ProjectSettings/EditorBuildSettings.asset` 변경은 별도 커밋으로 올린다.

### 예시 트리 (기존 강화 4개 + Ending)

```
Sharp Axe ─┬─ Swift Swing ─┐
           └─ Endurance ───┴─ Wide Swing ── Ending
```

### 소리

- `SoundId` **맨 뒤에** `UpgradeBuy`를 추가한다(중간에 넣으면 `SoundLibrary`에 저장된 번호가 밀린다).
- `AudioManager`가 `IUpgradeService.OnLevelChanged`를 구독해 재생한다. 불러오기 때의 알림은 씬이 뜨기 전에 끝나서 소리가 나지 않는다.
- 소리 파일은 나중에 VARCO로 만든다. 연결 전에는 비어 있어도 오류가 나지 않게 한다.

### 그 밖의 결정 (내 결정)

- 일부 구매했는데 나무가 모자란 노드: `Lv n/max`와 함께 비용을 빨강으로, 누르면 흔들림.
- 구매 직후 저장(`AutoSaveManager`)과 씬 전환 저장이 겹쳐도 `SaveService`가 묶어서 처리한다.

## 만드는 사람에게 맡기는 것

- 노드 프리팹 크기·색, 연결선 두께, 줌 범위 같은 겉모습 수치(SO나 인스펙터 값으로).
- 툴팁 위치 계산 방식.
- 연결선 구현(늘린 `Image` 회전 등 패키지 추가 없는 방식).
