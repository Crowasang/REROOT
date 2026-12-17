# 일꾼(Crew) 설계

플레이 테스트 목록 21번 "AI 벌목꾼". 2026-12-15 사용자와 정한 내용이다.

## 왜

- 게임을 **켜 둔 채 자리를 비워도** 골드가 쌓이게 하고, 직접 할 때도 조금 더 편하게 한다.
- 게임을 끈 동안 쌓이는 수익(오프라인 수익)은 하지 않는다.

## 목표 / 하지 않을 것 / 실패로 보는 것

| 구분 | 내용 |
|---|---|
| 목표 | 일꾼이 스스로 숲 가장자리 나무를 베어 자기 가방에 담고, 가방이 차면 분쇄기로 걸어가 넣는다. 그만큼 팀 골드가 오른다 |
| 목표 | 일꾼을 다 모으고 일꾼 강화를 다 사면 일꾼 전체가 **플레이어 약 1명 몫**을 한다(사용자 결정) |
| 하지 않을 것 | 오프라인 수익, 일꾼 길 찾기 시스템(NavMesh), 일꾼 스킬, 일꾼 개별 조작·명령, 일꾼 이름표·HUD |
| 실패로 보는 것 | 일꾼이 플레이어보다 효율이 좋아 직접 할 이유가 사라짐 / 120fps 아래로 떨어짐 / 일꾼이 팀원과 헷갈림 / 보이는 일꾼과 실제로 쓰러지는 나무가 어긋남 |

## 사용자가 정한 것

| 항목 | 결정 |
|---|---|
| 겉모습 | VARCO로 새로 뽑는 **작은 치비 나무꾼**(사람 뼈대, Humanoid). 주황 큰 모자, 초록 멜빵바지, 빨간 체크 셔츠, 갈색 수염. 플레이어 애니메이션(대기·걷기·베기)과 플레이어 도끼를 그대로 쓴다 |
| 탭 이름 | 영어 **Crew**, 한국어 **일꾼** |
| 공유하는 팀 강화 | 공격력(`AttackDamage`), 공격 속도(`AttacksPerSecond`), 이동 속도(`MoveSpeed`), 가방(`BackpackCapacity`)을 **100%** 그대로 받는다. 목재당 골드(`WoodGain`)는 원래 분쇄기·보상 계산에 들어가므로 저절로 같이 받는다 |
| 받지 않는 것 | 스킬(번개·도끼 던지기·파편·두 번 치기·치명타)과 공격 범위. 일꾼은 한 번에 한 그루만 친다 |
| 일꾼 탭 | **일꾼 고용**(수를 늘림)과 **일꾼 도끼 I~V**(일꾼 효율을 곱으로 올림, Kittens Game 방식) |
| 효율 목표 | 다 모으면 약 1명 몫. 직접 하는 쪽이 늘 더 빨라야 한다 |
| 운반 강화 | **뿌리 회수만** 일꾼 가방에도 걸린다. 순간이동(Q)은 받지 않는다 |
| 만드는 방법 | 아래 접근 A |

## 접근

| 안 | 내용 | 결과 |
|---|---|---|
| **A. 호스트가 일꾼을 실제로 움직임** | 일꾼마다 네트워크 오브젝트. 호스트가 판단·이동·베기를 하고 위치를 보낸다. 베기는 플레이어와 같은 `ServerHitDealer` | **채택**. 보이는 것과 실제가 맞고, 나무 수·정화·빨간 번쩍임·튜토리얼이 그대로 된다 |
| B. 계산만 하고 겉모습은 각 화면에서 흉내 | 호스트가 시간마다 가장자리 나무를 쓰러뜨림, 몸은 연출 | 버림. 일꾼이 없는 곳에서 나무가 쓰러져 어긋나 보인다 |
| C. Unity NavMesh | 나무를 피해 길 찾기 | 버림. 숲 99만 그루는 데이터이고 근처에만 오브젝트가 생겨 NavMesh와 맞지 않는다 |

## 동작 (내 결정은 ★)

### 얻기와 수

- ★ 최대 5명. 일꾼 고용 카드 5장(I~V), 다음 장은 앞 장이 선행. 한 장 = 1명.
- ★ 고용은 골드(`UpgradeCurrency.Wood`) 강화라 환생(REROOT)하면 0명으로 돌아간다(다른 골드 강화와 같다). 세이브는 기존 강화 레벨 저장으로 끝난다(새 세이브 값 없음).
- ★ 일꾼 수 = 새 스탯 `CrewCount`(`StatType` 끝에 추가, 기본 0, 고용 카드가 +1씩).

### 효율

- ★ 새 스탯 `CrewEfficiency`(`StatType` 끝에 추가). 기본값은 `CrewSettings`, 일꾼 도끼 I~V가 Percent로 올린다.
- ★ 효율은 **휘두르는 빠르기**에 곱한다: 일꾼 휘두르기 간격 = 1 / (`AttacksPerSecond` 평가값 × `CrewEfficiency`). 피해는 `AttackDamage` 평가값 그대로(정수 반올림으로 약한 피해가 1로 커지는 문제를 피한다).
- ★ "1명 몫"의 기준: **혼자 할 때**, 같은 골드 강화를 산 플레이어 1명이 **분쇄기에 넣는 목재 양**(초당). 비교하는 플레이어는 **스킬(번개·파편·도끼 던지기·두 번 치기·치명타)을 뺀다** — 스킬은 직접 하는 사람만의 장점으로 남긴다. 판 후반(목재 강화를 거의 다 산 때) 기준으로 맞춘다.
- ★ 목표: 일꾼 5명 + 일꾼 도끼 V일 때 일꾼 전체가 분쇄기에 넣는 목재 ≈ 위 기준 플레이어 1명(걷기·넣기 시간 포함). 정확한 기본값·카드 수치는 시뮬레이터(`ArtSource/Scripts/balance/balance_sim.py`)에 일꾼 모델을 넣어 정한다. 기존 기준 "모든 인원이 마지막 판 약 90%에서 목재 강화를 다 산다"를 다시 맞춘다(일꾼 카드도 "목재 강화"에 포함).

### 한 일꾼의 하루(호스트)

상태: `Idle` → `GoToTree` → `Chop` → (가방 참) `GoToGrinder` → `Unload` → `GoToTree` …

1. ★ **나무 고르기**: **일꾼 자신에게서** 가장 가까운, 서 있고, 다른 일꾼이 맡지 않은 나무(같은 거리면 번호 작은 쪽). 분쇄기 옆에서 출발하면 분쇄기에서 가장 가까운 나무가 되고, 숲 가장자리에서 한 그루를 쓰러뜨린 뒤에는 바로 옆 나무로 이어서 간다(가장자리 반대편으로 건너가지 않는다). 맡은 나무 목록(예약)은 서버만 가진다.
2. **걷기**: 직선으로 걷는다(물리 없음, 키네마틱, ★ 나무·플레이어와 부딪치지 않고 지나간다 — 숲은 가운데부터 비어 있어 거의 걸리지 않고, 걸려도 몇 걸음이다). 속도 = `MoveSpeed` 평가값. ★ 나무 앞 `CrewSettings.ChopDistance`(약 1.6m)에서 멈춘다. 높이는 바닥(y=0) 고정.
3. **베기**: 휘두르기 간격마다 `ServerHitDealer.DealTree(일꾼 번호, 나무, 피해, 치명타 0, 배율 1)`. 다른 사람이 먼저 쓰러뜨리면 예약을 풀고 1로.
4. **쓰러뜨리면**: 목재는 **마지막에 친 일꾼의 가방**에 들어간다(플레이어와 같은 규칙). 가방 용량은 플레이어와 같은 `BackpackCapacity` 평가값. ★ 플레이어처럼 용량을 넘어도 넣는다. 가방이 용량 이상이면 2로 가지 않고 `GoToGrinder`.
5. **넣기**: 분쇄기 투입구 앞 `CrewSettings.UnloadDistance`에 닿으면 서서 넣는다. ★ **플레이어 E 넣기와 같은 시간**(`FeedEmptySeconds`, 넣기 속도 강화 `FeedSpeed` 포함)에 걸쳐 넣고, 다 넣으면 2로. 넣는 연출은 기존 `GrinderFeedView`(다른 사람 화면 연출)를 쓴다.
6. **뿌리 회수**(사용자 결정): `WoodRecaller`가 회수할 때 일꾼 가방에서도 같은 비율을 분쇄기로 보낸다. 그래서 회수 강화가 오를수록 일꾼은 가방이 잘 안 차서 가장자리에서 오래 벤다.
7. **순간이동(Q)**: 일꾼은 쓰지 않는다(사용자 결정).
8. ★ **마지막 운반 강화(`WoodToGrinder`)**: 일꾼에게는 걸지 않는다 — 일꾼이 벤 목재는 늘 일꾼 가방으로 간다(사용자가 "뿌리 회수만"이라고 해서 그에 맞춤). 이 경우 일꾼 가방은 뿌리 회수와 걸어 넣기로만 비워진다.

### 판 상태

| 상태 | 일꾼 |
|---|---|
| `Playing` | 일한다 |
| `Rerooting` / 환생 직후 | 모두 사라진다(고용이 0이 되므로). 가방 목재는 버린다(플레이어 가방과 같다) |
| `Cleared` | 숲 나무가 없으므로 분쇄기 옆에서 쉰다(`Idle`). **세계수는 치지 않는다** |
| `Planting` / `Ended` | 숨긴다(연출·엔딩 화면을 가리지 않게) |

### 네트워크

- ★ 프리팹 `Prefabs/Coop/CrewWorker`: `NetworkObject` + 서버 권한 `NetworkTransform`(위치·Y 회전만, 보간) + 일꾼 스크립트 + 몸(Animator, `PlayerAnimator.controller` 재사용) + 오른손에 플레이어 도끼 모델.
- 호스트(서버)만 판단·이동한다. 매 순간 일은 Netcode `NetworkTickSystem.Tick`(서버 작업 예외, 스폰 때 구독·디스폰 때 해제)이나 R3 `EveryUpdate`로 한다(`Update` 금지).
- 일꾼 수가 바뀌면(고용·환생·세이브 불러오기) 서버가 수에 맞게 스폰/디스폰한다. 늦게 들어온 사람은 NGO가 알아서 받는다. 위치는 저장하지 않는다(불러오면 분쇄기 옆에서 시작).
- 네트워크 프리팹은 `CoopNetworkBootstrap`의 `InjectingPrefabHandler` 목록에 넣는다(주입 필요 시).
- 몸 동작: 서버가 걷기 속도와 휘두르기 횟수를 `NetworkVariable`로 알리고, 각 화면이 `Speed`·`Chop`을 재생한다(`CoopPlayerAnimator`와 같은 방식).

### 기존 코드에 더할 기능 (Rule #1: 새 시스템 없이 넓힌다)

| 곳 | 더할 것 |
|---|---|
| `TreeFellerLedger` / `WoodChunkSpawner` | 벤 사람 번호가 일꾼이면 그 일꾼 가방에 넣는다(`WoodToGrinder`와 상관없이). ★ 일꾼 번호는 플레이어 clientId와 겹치지 않는 예약 범위(예: `ulong.MaxValue - 일꾼 순번`)를 쓰고, 서버의 일꾼 명단(`ICrewRoster`, 일꾼 순번 → 가방)에서 찾는다. ★ 일꾼 가방은 서버 전용 순수 `Backpack`(기존 클래스)이고, 개수만 `NetworkVariable`로 알린다(위에 보이는 표시는 없음) |
| `WoodRecaller` | 플레이어 가방에 더해 `ICrewRoster`의 일꾼 가방도 회수한다 |
| `GrinderMachine` | 플레이어가 아닌 넣는 쪽(일꾼)도 같은 넣기 시간으로 넣을 수 있게 한다(지금은 사람별 제한이 `CoopPlayer` 기준) |
| `StatType` | 끝에 `CrewCount`, `CrewEfficiency` |
| `UpgradeCategory` | 끝에 `Crew`(탭 이름 Crew / 일꾼) |
| `CoopUpgradePanelBuilder` | `Crew` 탭(카테고리 목록에 한 줄) |
| `CoopRunSync.ResetRun` | 일꾼 가방 비우기·예약 풀기(일꾼 명단에 서버 함수 하나) |

### 강화 데이터

- `Data/Upgrades/Coop/`에 `CoopUpgrade_NN_CrewHire1~5`(`CrewCount` Flat +1, Category `Crew`), `CoopUpgrade_NN_CrewAxe1~5`(`CrewEfficiency` Percent, Category `Crew`). 다음 단계는 앞 단계 선행. 일꾼 도끼 I은 일꾼 고용 I이 선행.
- 설명은 % 규칙을 따른다: 고용 "Hire 1 crew member"(일꾼 1명 고용), 도끼 "Crew work speed +N%"(일꾼 작업 속도 +N%). 한국어는 `LocalizationTable_01_Default`.
- `REROOT/Coop/Build Upgrade Panel` → `REROOT/Validate Upgrade Tree`.

### 숫자 (`Data/Coop/CrewSettings_01_Default`, 새 SO)

| 값 | 처음 값(시뮬레이터로 조정) |
|---|---|
| 기본 효율 `BaseEfficiency` | 0.2 |
| 나무 앞 멈춤 거리 `ChopDistance` | 1.6m |
| 분쇄기 넣는 거리 `UnloadDistance` | 2.0m |
| 분쇄기 옆 시작·쉬는 자리 반지름 | 3m |
| 나무 찾기 최대 반지름 | 숲 반지름 |

### 겉모습 에셋

- VARCO 3D "REROOT" 새 플로우: 이미지(프롬프트 아래) → 3D → 리깅 → Blender(정점 합치기 뒤 줄이기, 루트 +90° X) → Unity Humanoid 아바타.
- ★ 삼각형 5,000개 이하, 텍스처 1장(1024). 그림체는 둥근 로우폴리.
- 원본은 `ArtSource/`, 결과는 `Assets/_Project/Art/Varco/Crew/`(깃 밖).
- 프롬프트: "A cute chibi lumberjack gnome, short stocky body, big round head, large floppy orange felt hat, green overalls with suspenders over a red plaid shirt, small brown beard, chunky boots, T-pose with arms straight out, full body front view, rounded low-poly stylized 3D game character, soft matte colors, simple smooth shapes, no weapon, plain white background"

### 성능

- 일꾼 최대 5명 = 스킨 메시 5개 + `NetworkTransform` 5개. ★ 위치 보내기 빈도는 플레이어보다 낮게(예: 10Hz).
- 나무 고르기는 매 프레임이 아니라 일꾼이 나무를 찾을 때만, 분쇄기 중심 반지름을 키워 가며 `IForest.QueryStanding`으로 찾는다.

## 테스트 (EditMode, 순수 클래스)

| 클래스 | 확인 |
|---|---|
| `CrewBrain` | 상태 넘어가기: 나무 없음→Idle, 도착→Chop, 가방 참→GoToGrinder, 넣음→GoToTree, 맡은 나무가 남에게 쓰러짐→다시 고르기, `Cleared`→Idle |
| `CrewTargetPicker` | 분쇄기에서 가장 가까운 서 있는 나무, 예약된 나무 건너뛰기, 같은 거리면 번호 작은 쪽 |
| `CrewMath` | 휘두르기 간격 = 1 / (공격 속도 × 효율), 효율 0 이하 방어 |
| `CrewRoster`(또는 번호 계산) | 일꾼 번호 ↔ 순번, 플레이어 clientId와 안 겹침 |

## 문서

- `ARCHITECTURE.md`(일꾼 클래스·명단·프리팹·스탯), `GAME_DESIGN.md`(일꾼 탭·동작), `CLAUDE.md` 표에 일꾼 줄, 같은 PR에 `doc:` 커밋.

## 빌더에게 맡기는 것

- 상태 기계 코드 모양, 일꾼 스크립트 쪼개기, 몸 동작 동기화 세부.
- 직선 경로가 다른 일꾼과 겹칠 때 살짝 비켜 걷기를 넣을지(없어도 됨).
- VARCO 결과물 손질 방법(결함은 그림을 고쳐 다시 뽑는다).
