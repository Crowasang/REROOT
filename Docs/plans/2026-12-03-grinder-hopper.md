# 분쇄기 넣기·갈기 나누기 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** E를 꾹 누르면 가방 목재가 분쇄기 안으로 천천히 들어가고, 분쇄기는 안에 든 목재를 혼자 천천히 갈아 팀 돈으로 바꾼다.

**Architecture:** 넣기는 지금 `Grinder`(사람마다, 소수 이월)를 그대로 쓴다. 기계 안 양과 갈기 속도는 새 순수 클래스 `GrinderHopper`가 맡는다. `GrinderMachine`이 NGO 틱마다 넣기 → 갈기 순서로 부르고, 기계 안 양을 `NetworkVariable<int>`로 나눈다.

**Tech Stack:** Unity 6000.3, Netcode for GameObjects 2.14, R3, DOTween.

**Spec:** `Docs/specs/2026-12-03-grinder-hopper-design.md`

## Global Constraints

- CLAUDE.md 규칙 전부. 서버 주기 처리는 `NetworkManager.NetworkTickSystem.Tick`만.
- 수치는 `CoopSettings`: 넣기 2개/초(`FeedWoodPerSecond`), 갈기 1개/초(`MachineGrindWoodPerSecond`). 돈은 지금처럼 갈린 목재 × `MoneyPerWood`.
- 기계 안 양에는 상한이 없다. 세션이 끝나면 비워진다.
- 강화 연결은 하지 않는다(다음 팀 강화 계획). 속도는 SO 값만 읽는다.
- 새 문구: `Hold E to feed`(E를 꾹 눌러 넣기), `In machine {0}`(기계 안 {0}). `Hold E to grind` 항목은 지운다.
- 커밋은 사용자가 요청할 때만. 플레이 확인은 컨트롤러가 사용자에게 알린 뒤.
- EditMode 전체 통과, Unity 콘솔 오류 0.

## Review Focus

- 아무도 없는데 기계 안에 목재가 남아 있음 → 계속 갈려서 돈이 오르고, 비면 연출이 멈춘다. (Task 1 테스트 `Tick_NoFeeding_KeepsGrinding`)
- 넣는 도중 가방이 비거나 범위를 벗어남 → 넣기 소수 이월이 버려지고(지금 `Grinder.Stop`), 다음에 한꺼번에 들어가지 않는다. (기존 `GrinderTests`가 지킴)
- 중간 참가자 → 기계 안 양이 접속 즉시 보인다. (Task 2, `NetworkVariable` 초기값)
- 호스트가 나갔다가 다시 열기 → 기계 안 양이 0에서 시작한다. (Task 2, 디스폰 때 비움)
- 갈기 속도 0 → 기계 안 양만 쌓이고 오류가 없다. (Task 1 테스트 `Tick_ZeroRate_GrindsNothing`)

---

### Task 1: 기계 안 양과 갈기(`GrinderHopper`)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/GrinderHopper.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/GrinderHopperTests.cs`

**Interfaces:**
- Produces: `public sealed class GrinderHopper`
  - 생성자 `(float _grindWoodPerSecond)` — 음수는 0
  - `int Count { get; }`
  - `void Add(int _amount)` — 0 이하는 무시
  - `int Tick(float _deltaSeconds)` — 이번에 갈린 양을 돌려주고 `Count`에서 뺀다. 소수 부분은 다음 틱으로 넘긴다(`Grinder`와 같은 EPSILON 방식). 비어 있으면 이월을 0으로.
  - `void Clear()` — 양과 이월을 0으로

- [ ] **Step 1: 실패하는 테스트 작성** — `GrinderHopperTests`
  - `Tick_Empty_GrindsNothing`: `Tick(1f) == 0`
  - `Tick_GrindsAtRate`: 속도 1, `Add(5)`, `Tick(1f) == 1`, `Count == 4`
  - `Tick_CarriesFraction`: 속도 1, `Add(5)`, 0.5초씩 두 번 → 합 1
  - `Tick_DoesNotGrindMoreThanCount`: 속도 10, `Add(3)`, `Tick(1f) == 3`, `Count == 0`
  - `Tick_NoFeeding_KeepsGrinding`: 속도 1, `Add(3)` 뒤 `Tick(1f)` 세 번 → 1, 1, 1, 그다음 0
  - `Tick_ZeroRate_GrindsNothing`: 속도 0, `Add(3)`, `Tick(10f) == 0`, `Count == 3`
  - `Clear_ResetsCountAndCarry`
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현**
- [ ] **Step 4: 통과 확인**
- [ ] **Step 5: 스냅샷**

### Task 2: 분쇄기를 넣기·갈기로 나누기

**Files:**
- Modify: `Assets/_Project/Scripts/Data/CoopSettings.cs` — `_grindWoodPerSecond`를 `[FormerlySerializedAs("_grindWoodPerSecond")] _feedWoodPerSecond`로 바꾸고 속성 `FeedWoodPerSecond`. 새 `_machineGrindWoodPerSecond`(속성 `MachineGrindWoodPerSecond`). 툴팁 한국어.
- Modify: `Assets/_Project/Data/Coop/CoopSettings_01_Default.asset` — 넣기 2, 갈기 1
- Modify: `Assets/_Project/Scripts/Coop/GrinderMachine.cs`, `Assets/_Project/Scripts/Coop/IGrindZone.cs`, `Assets/_Project/Scripts/Coop/GrinderEffectView.cs`
- Modify: `Assets/_Project/Scripts/UI/Views/ICoopHudView.cs`, `Assets/_Project/Scripts/UI/CoopHud.cs`, `Assets/_Project/Scripts/Coop/CoopHudPresenter.cs`, CoopScene의 HUD(기계 안 문구 하나 추가)
- Modify: `Assets/_Project/Data/Localization/LocalizationTable_01_Default.asset`
- Test: `CoopHudPresenter`에 테스트가 있으면 케이스 추가, 없으면 `CoopHudPresenterTests` 새로(가짜 `IGrindZone`)

**Interfaces:**
- Consumes: `GrinderHopper`(Task 1), `Grinder`(그대로, 넣기 계산)
- Produces:
  - `IGrindZone`에 `ReadOnlyReactiveProperty<int> MachineAmount { get; }` 추가(모든 화면, `NetworkVariable<int>`에서)
  - `GrinderMachine`: `IsFeedingView`(누가 넣는 중, 통나무 들어가는 파티클), `IsGrindingView`(기계 안 양 > 0, 롤러·칩)를 각각 `ReadOnlyReactiveProperty<bool>`로
  - `ICoopHudView.SetMachineAmount(int _amount)`; `SetGrindPrompt`의 문구는 `Hold E to feed`

`GrinderMachine.HandleTick` 순서:
1. 범위 안 플레이어 정리(지금과 같음)
2. 넣기: 각 플레이어 `Grinder(FeedWoodPerSecond)`로 양을 구해 `Backpack.ServerTake` → 실제로 뺀 만큼 `_hopper.Add`
3. 갈기: `_hopper.Tick(delta)` → `_wallet.AddWood(갈린 양 × MoneyPerWood)`
4. `NetworkVariable` 갱신: 넣는 중 여부, 기계 안 양(바뀌었을 때만 쓴다)
- 디스폰 때 `_hopper.Clear()`, 보기용 값들은 0/false로.

- [ ] **Step 1: HUD 프레젠터 실패 테스트** — `MachineAmount_Changes_UpdatesHud`(가짜 존의 값 7 → `SetMachineAmount(7)`), 범위 밖이면 기계 안 문구도 숨기는지는 프레젠터가 정한 대로 한 케이스
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 설정·기계·연출·HUD·번역 구현**
- [ ] **Step 4: EditMode 전체 통과(기존 `GrinderTests` 포함), 콘솔 오류 0**
- [ ] **Step 5: 스냅샷**

### Task 3: 문서와 플레이 확인

- [ ] `Docs/ARCHITECTURE.md`(분쇄기 줄: 넣기·갈기, `GrinderHopper`), `Docs/GAME_DESIGN.md`(협동 분쇄기 설명), `CLAUDE.md`(서버 틱 예외 문구 "grinding"은 그대로 맞는지 확인)
- [ ] 컨트롤러 플레이 확인(사용자에게 먼저 알림): 혼자 호스트 → 가방 채우고 E 꾹 → 2개/초로 들어감, 기계 안 숫자가 오르고 1개/초로 줄며 팀 돈 증가, 손 떼고 떠나도 계속 갈림, 비면 연출 멈춤
- [ ] 사용자에게 커밋·PR 여부를 묻는다
