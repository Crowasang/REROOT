# 정화의 물결 액티브 스킬 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 정화의 물결을 사면 R키 스킬이 생겨, 초록 고리가 퍼지며 반경 안 나무를 다 쓰러뜨리고(유물은 한 대), 프레임 드랍이 없다.

**Architecture:**
- 순수 `CleansingWaveQueue`가 "이번 틱에 쓰러뜨릴 나무"를 거리·경과 시간·틱당 상한으로 고른다.
- 플레이어 프리팹의 `PlayerCleansingWave`(`PlayerWarp`와 같은 구조, 서버 판정)가 R 입력을 받는다. Netcode 틱마다 큐에서 꺼내 `ServerHitDealer.DealTree`로 친다.
- 모든 화면의 초록 고리는 `SkillEffects` RPC로 그린다.
- HUD 칸은 순간이동 칸의 카운트다운을 공용으로 빼서 같이 쓴다.
- 상시 효과(파편 1000그루·범위 +8·파편 +4)는 강화에서 뺀다.
- 나무마다 도는 정화 갱신은 프레임당 한 번으로 모은다.

**Tech Stack:** Unity 6, NGO, VContainer, R3, UniTask, DOTween, New Input System, NUnit EditMode.

**Spec:** `Docs/specs/2026-12-21-cleansing-wave-skill-design.md`

## Global Constraints

- 수치는 `CleansingWaveSettings`(`Data/Coop/CleansingWaveSettings_01_Default`).
  - 기본값: `Radius` 80, `ExpandSeconds` 2, `CooldownSeconds` 10, `MaxFellsPerTick` 60.
  - 고리: `RingColor`(초록, 눈부시지 않게 알파 약 0.6), `RingWidth` 3, `RingHeight` 0.3.
- 새 스탯 `StatType.CleansingWave`는 enum **맨 끝**(`AxeTier` 다음)에 붙인다. 1 이상이면 열림.
- 스킬은 진행 상태 `Playing`/`Cleared`이고 세계수 구역 밖(`!CoopPlayer.IsInPlainZone`)일 때만 쓴다. 아니면 쿨타임도 안 돈다.
- 고리 중심은 누른 자리에 고정한다. 쓰러뜨리는 피해는 `IForest.MaxHpOf(index)`다. 유물(`IForest.IsRelic`)은 보통 한 대 피해(`StatType.AttackDamage` 평가값, `FirstPersonAttack`과 같은 식)를 받는다.
- 입력은 새 액션 `CleansingWave`(`<Keyboard>/r`, `PlayerInputAction.inputactions`, C# 클래스 재생성). 메뉴가 열렸으면(`Cursor.lockState != Locked`) 무시한다.
- Update/ITickable은 쓰지 않는다. 서버 처리는 `NetworkManager.NetworkTickSystem.Tick`(스폰 때 구독, 디스폰 때 해제), 화면 연출은 DOTween을 쓴다.
- 강화 설명은 영어로 쓰고 한국어 번역을 표에 넣는다.
  - 영어: "Unlocks Cleansing Wave (R): a green wave fells every tree around you. Wood goes straight to the grinder."
  - 한국어: "정화의 물결(R)을 쓸 수 있다: 초록 물결이 둘레 나무를 모두 쓰러뜨린다. 목재는 분쇄기로 바로 간다."
- 스킬 칸은 HUD 왼쪽 아래 순간이동 칸 오른쪽에 둔다(위치 (152, 30), 크기 96). 아이콘은 `Art/Varco/Icons/Icon_23_CleansingWave.png`, 키 글자는 "R"이다.

## Review Focus

1. **물결 중 플레이어가 나가거나 디스폰된다:** 서버 처리를 멈추고 틱 구독을 해제한다. 예외가 나면 안 된다(작업 2: 디스폰에서 정리).
2. **물결 도중 다른 사람이나 일꾼이 같은 나무를 먼저 쓰러뜨린다:** `DealTree`가 서 있지 않은 나무를 무시하므로 건너뛴다(작업 1 테스트: 큐는 인덱스만 내준다. 작업 2: `IsStanding` 확인).
3. **두 명이 동시에 물결을 쓴다:** 각자 따로 돌고, 같은 나무는 먼저 친 쪽만 쓰러뜨린다(2번과 같음).
4. **쿨타임 중이나 잠긴 상태에서 R을 누르거나 RPC를 보낸다:** 서버가 무시한다(작업 1 테스트: `CleansingWaveRules`).
5. **반경 안 나무가 상한보다 많다:** 틱당 `MaxFellsPerTick`만 처리하고, 나머지는 다음 틱으로 넘겨 결국 모두 처리한다(작업 1 테스트).

---

### Task 1: 설정·규칙·큐(순수)

**Files:**
- Create: `Scripts/Data/CleansingWaveSettings.cs`, `Data/Coop/CleansingWaveSettings_01_Default.asset`, `Scripts/Coop/CleansingWaveQueue.cs`, `Scripts/Coop/CleansingWaveRules.cs`
- Modify: `Scripts/Core/Stats/StatType.cs` (맨 끝 `CleansingWave` 추가, 주석 한 줄)
- Test: `Scripts/Editor/Tests/CleansingWaveQueueTests.cs`, `Scripts/Editor/Tests/CleansingWaveRulesTests.cs`

**Interfaces:**
- Produces:
  - `CleansingWaveSettings` (메뉴 `REROOT/Cleansing Wave Settings`): `float Radius`, `float ExpandSeconds`, `float CooldownSeconds`, `int MaxFellsPerTick`, `Color RingColor`, `float RingWidth`, `float RingHeight`.
  - `CleansingWaveQueue`:
    - `void Begin(Vector3 _center, IReadOnlyList<int> _indices, Func<int, Vector3> _positionOf)`: 거리 오름차순 정렬, 경과 0.
    - `int Take(float _elapsed, float _radius, float _expandSeconds, int _maxPerTick, List<int> _results)`: 고리 반경 `_radius × min(1, _elapsed/_expandSeconds)` 안의 아직 안 꺼낸 것을 최대 `_maxPerTick`개 담는다.
    - `bool IsDone`: 다 꺼냈는지.
    - `void Clear()`.
  - `CleansingWaveRules` (static):
    - `bool IsUnlocked(float _evaluated)`: ≥1.
    - `bool CanCast(bool _unlocked, bool _ready, CoopRunState _state, bool _inPlainZone)`
    - `int RelicDamage(float _evaluatedAttackDamage)`: `max(1, round)`.

- [ ] **1. 실패하는 테스트**
  - 큐(나무 위치는 중심에서 x = 거리):
    - `Take_OnlyInsideRing`: 거리 10, 50, 70. `Take(elapsed 1, radius 80, expand 2, max 100)` → 10만(고리 40m).
    - `Take_NearestFirst_CappedPerTick`: 거리 5, 1, 3, 4. `Take(2, 80, 2, 2)` → [1, 3]. 다시 Take → [4, 5]. `IsDone` true.
    - `Take_LeftoverCarriesToNextTick`: 100개 모두 1m. max 60이면 60개, 다음 Take에서 40개.
    - `Take_NothingAfterDone`: 다 꺼낸 뒤 Take → 0.
    - `Clear_EmptiesQueue`.
  - 규칙:
    - `IsUnlocked`(0 → false, 1 → true).
    - `CanCast`: 잠김, 쿨타임, `Planting`/`Ended`, 세계수 구역이면 false. `Playing`/`Cleared`이고 밖이면 true.
    - `RelicDamage(0.2f)` → 1, `RelicDamage(12.6f)` → 13.
- [ ] **2. 실행해 컴파일 오류(없는 타입) 확인.**
- [ ] **3. 구현, `StatType.CleansingWave` 추가, 설정 에셋 만들기**(값은 Global Constraints).
- [ ] **4. EditMode 전체 통과 확인.**
- [ ] **5. 커밋** `feat: 정화의 물결 스킬 계산과 설정`

### Task 2: 서버 스킬과 R 입력

**Files:**
- Create: `Scripts/Coop/ICooldownSkill.cs`, `Scripts/Coop/PlayerCleansingWave.cs`
- Modify:
  - `Scripts/Coop/PlayerWarp.cs`: `: ICooldownSkill`, 속성 이름은 그대로.
  - `Scripts/Coop/CoopPlayer.cs`: `[SerializeField] PlayerCleansingWave _cleansingWave`, `public PlayerCleansingWave CleansingWave`, BindInput/UnbindInput에서 `_cleansingWave.Bind(_input.Player.CleansingWave)`·`Unbind()`.
  - `Input/PlayerInputAction.inputactions`: 액션 `CleansingWave` Button, 바인딩 `<Keyboard>/r`.
  - `Prefabs/Coop/CoopPlayer.prefab`: 컴포넌트를 붙이고 연결한다(RunCommand).
  - `Scripts/Coop/CoopLifetimeScope.cs`: `[SerializeField] CleansingWaveSettings _cleansingWaveSettings`, 비면 예외, `RegisterInstance`.
  - `CoopScene.unity`: 연결.

**Interfaces:**
- Consumes: 작업 1 전부. `ServerHitDealer.DealTree(ulong, int, int, float, float)`, `IForest.QueryStanding/IsStanding/IsRelic/MaxHpOf/PlacementOf`, `ICoopRun.State`, `CoopPlayer.IsInPlainZone`, `Cooldown`, `IStatService`, `PlayerStatsData.Damage`.
- Produces:
  - `ICooldownSkill { ReadOnlyReactiveProperty<bool> IsUnlockedView; ReadOnlyReactiveProperty<double> ReadyAtView; }`
  - `PlayerCleansingWave : NetworkBehaviour, ICooldownSkill`, `Bind(InputAction)`, `Unbind()`.
  - 작업 3이 쓰는 호출: `SkillEffects.PlayCleansingWave(Vector3 _center, float _radius, float _seconds)`. 이 작업에서는 빈 공개 메서드만 둔다.

- [ ] **1. `PlayerCleansingWave` 구현**(`PlayerWarp`를 따름).
  - 서버 RPC에서 `CleansingWaveRules.CanCast`를 확인한다.
  - `QueryStanding(center, Radius)`로 큐를 시작한다.
  - 쿨타임을 걸고 `_readyAt`을 쓴다.
  - 틱이 구독돼 있지 않으면 구독하고 `PlayCleansingWave`를 부른다.
  - 틱마다 경과 시간(`NetworkManager.ServerTime.Time` 차이)으로 `Take`하고, 각 인덱스에 대해 `IsStanding`인 것만 친다. 유물이면 `RelicDamage`, 아니면 `MaxHpOf`.
  - `IsDone`이면 틱 구독을 해제한다.
  - 디스폰과 OnDestroy에서 틱을 해제하고 큐를 비운다.
  - 열림은 `StatType.CleansingWave`에서 읽는다(`_stats.OnChanged`).
  - 같은 플레이어가 물결 중에 다시 쓰면 쿨타임이 막는다.
- [ ] **2. 입력 액션을 추가하고, Unity 가져오기로 `PlayerInputAction.cs`를 다시 만든다.** 컴파일 오류가 없는지 확인한다.
- [ ] **3. 프리팹·스코프·씬을 연결한다**(RunCommand). 프리팹 저장과 씬 저장까지 한다.
- [ ] **4. EditMode 전체 통과, 콘솔 오류 0. 커밋** `feat: 정화의 물결 R 스킬(서버)`

### Task 3: 초록 고리 연출

**Files:**
- Create: `Scripts/Coop/CleansingWaveRingView.cs`(땅 위 고리 하나, DOTween으로 반경을 키우고 알파를 끈다), 고리 메시·재질(URP Unlit 투명, `Art/Materials/Mat_CleansingWaveRing`), 에디터 메뉴로 만드는 프리팹 `Prefabs/Coop/CleansingWaveRing.prefab`
- Modify:
  - `Scripts/Coop/SkillEffects.cs`: `PlayCleansingWave` + `[Rpc(SendTo.Everyone)] PlayCleansingWaveRpc`. 풀 최대 4개.
  - `Scripts/Editor/`: 메뉴 `REROOT/Coop/Build Cleansing Wave Ring`. 링 메시는 코드로 만든다(안쪽 반지름 1−`RingWidth`/`Radius` 비율의 납작한 고리, 64분할).

**Interfaces:**
- Consumes: 작업 2 `SkillEffects.PlayCleansingWave` 시그니처, 작업 1 `CleansingWaveSettings`.

- [ ] **1. 고리 뷰와 RPC 구현.**
  - 중심 높이 `RingHeight`, 0 → `Radius`를 `ExpandSeconds` 동안(Ease.OutQuad).
  - 마지막 30%에서 알파를 0으로 줄인다.
  - 끝나면 풀로 돌린다. 씬이 내려가면 트윈을 Kill한다.
- [ ] **2. 메뉴로 프리팹을 만들고 `SkillEffects`에 연결한다. 씬을 저장한다.**
- [ ] **3. 화면 확인:** 에디터 정지 상태에서 고리 프리팹을 씬 뷰로 캡처해 초록 고리가 보이는지 본다. 그 뒤 EditMode 전체 통과, 커밋 `feat: 정화의 물결 초록 고리`.

### Task 4: HUD 스킬 칸

**Files:**
- Create: `Scripts/Coop/CooldownSlotBinding.cs`(`WarpSlotPresenter`의 카운트다운을 옮김), `Scripts/Coop/CleansingWaveSlotPresenter.cs`
- Modify:
  - `Scripts/Coop/WarpSlotPresenter.cs`: `CooldownSlotBinding`을 쓰게 바꾼다. 동작은 같다.
  - `Scripts/Editor/WarpSlotBuilder.cs`: 칸 만들기를 `CreateSlot(Transform, TMP_FontAsset, Sprite, string _name, string _key, Vector2 _position)`으로 일반화한다. 새 메뉴 `REROOT/Coop/Build Cleansing Wave Slot`을 추가하고 `CoopLifetimeScope._cleansingWaveSlotView`에 연결한다.
  - `CoopLifetimeScope.cs`: `[SerializeField] WarpSlotView _cleansingWaveSlotView`, `RegisterEntryPoint<CleansingWaveSlotPresenter>().WithParameter<IWarpSlotView>(_cleansingWaveSlotView)`.

**Interfaces:**
- Consumes: 작업 2 `ICooldownSkill`, `CoopPlayer.CleansingWave`.
- Produces:
  - `CooldownSlotBinding.Bind(IWarpSlotView _view, ILocalPlayer _localPlayer, Func<CoopPlayer, ICooldownSkill> _select, NetworkManager _networkManager) → IDisposable`

- [ ] **1. 옮기기:** 기존 `WarpSlotMath` 테스트가 그대로 통과하는지 확인한다.
- [ ] **2. 새 발표자와 메뉴를 만들고, 메뉴를 실행해 씬을 저장한다.**
- [ ] **3. EditMode 전체 통과, 콘솔 오류 0. 커밋** `feat: 정화의 물결 스킬 칸`

### Task 5: 강화 바꾸기·프레임 모으기·밸런스

**Files:**
- Modify:
  - `Data/Upgrades/Coop/CoopUpgrade_58_CleansingWave.asset`: 효과를 `WoodToGrinder` 1과 `CleansingWave`(새 번호) 1만 남긴다. 설명은 Global Constraints 영어.
  - `LocalizationTable_01_Default`: 옛 설명 키를 새 영어·한국어로 바꾼다.
  - `Scripts/Coop/FinalSweep.cs`: 주석과 `MaxHits`. 파편 한도 이야기를 빼고, `MaxHits`는 계속 쓰이면 남긴다.
  - `Scripts/Coop/ForestPurifier.cs`: `OnTreeFelled`마다 `Refresh`하던 것을 프레임당 한 번으로 모은다(`Chunk(TimeSpan)` 또는 다음 프레임 한 번, R3). 테스트할 계산이 생기면 순수로 뺀다.
  - `ArtSource/Scripts/balance/balance_sim.py`(깃 밖): 새 스탯이 있으면 쿨타임마다 `밀도 × π × Radius² × 0.5`그루를 쓰러뜨린다(플레이어는 숲 가장자리라 반만 숲으로 봄).
- Test: 기존 `REROOT/Validate Upgrade Tree`, `REROOT/Coop/Build Upgrade Panel` 실행.

- [ ] **1. 강화 에셋·설명·번역을 바꾸고, 강화창을 다시 만들고, 강화 트리를 검사한다**(경고 0).
- [ ] **2. 정화 갱신 모으기:** 한 프레임에 쓰러짐이 100번 와도 `Refresh`가 한 번이다. 순수 부분이 있으면 그 테스트를 먼저 쓴다.
- [ ] **3. 시뮬레이터 모델링을 추가하고 4명·1명 엔딩 시간을 본다.** 4명이 1.6~2.4시간을 벗어나면 `Radius`·`CooldownSeconds`를 조정해 설정 에셋에 넣는다. 원장에 값과 결과를 적는다.
- [ ] **4. EditMode 전체 통과. 커밋** `feat: 정화의 물결을 액티브 스킬로 바꾸고 상시 효과 빼기`

### Task 6: 문서와 프레임 확인

- [ ] **1. 문서를 고친다.**
  - `Docs/GAME_DESIGN.md`: 정화의 물결 설명, 엔딩 시간.
  - `Docs/ARCHITECTURE.md`: `PlayerCleansingWave`, `CleansingWaveQueue`, `CleansingWaveRules`, `CleansingWaveSettings`, `CooldownSlotBinding`, `CleansingWaveSlotPresenter`, 스탯.
  - `CLAUDE.md`: Swing skills 줄 근처에 한 마디, Axe 행 아님.
  - 커밋 `doc: 정화의 물결 액티브 스킬 반영`.
- [ ] **2. 플레이 확인을 부탁한다.**
  - 테스트 세이브에는 이미 `coop_cleansing_wave` 1이 들어 있다.
  - R을 누르는 동안 프레임을 잰다. 에디터 전용 메뉴 `REROOT/Dev/Measure Frames 3s`(`Scripts/Editor/DevFrameProbe.cs`, 플레이 중 3초 동안 최대·평균 프레임 ms를 콘솔에 찍는다)를 이 작업에서 만들고, 사용자가 R을 누르기 직전에 실행한다.
  - 최대 프레임이 33ms(30fps)를 넘으면 프로파일러로 가장 비싼 처리를 찾아 모은다. 그 처리는 테스트를 먼저 쓰고, 고친 뒤 다시 잰다.
