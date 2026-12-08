# 100만 그루 숲 구현 계획

> **에이전트 작업자용:** 필수 하위 스킬: superpowers:subagent-driven-development(추천) 또는 superpowers:executing-plans로 작업별로 진행한다. 단계는 체크박스(`- [ ]`)로 추적한다.

**목표:** 나무 하나가 오브젝트 하나인 숲(1584그루)을, 데이터로 든 정확히 1,000,000그루 숲으로 바꾼다. 저장·중간 참가·REROOT를 지원하고 120fps를 지킨다.

**구조:** 배치·상태·압축은 순수 클래스(`ForestGrid`, `ForestPlacement`, `ForestState`, `ForestBitCodec`, `Forest`)로 두고 EditMode로 테스트한다. `IForest`는 오브젝트가 아니라 번호로 말한다. `TreeSpawner`는 내 근처 나무만 풀 오브젝트로 꺼내고, 새 `ForestInstanceRenderer`가 보이는 거리 안의 칸을 GPU 인스턴싱으로 그린다. 그 너머는 거리 안개가 가린다.

**기술:** Unity 6000.3 URP(Forward+), NGO, VContainer, R3, UniTask, Newtonsoft JSON.

**설계:** [Docs/specs/2026-12-08-million-tree-forest-design.md](../specs/2026-12-08-million-tree-forest-design.md)

## 전체 규칙

- `CLAUDE.md`와 `Docs/CODE_CONVENTION.md`를 따른다. 필드·지역변수·매개변수는 `_camelCase`. `Update`·`ITickable`은 쓰지 않는다(매 프레임 그리기는 R3 `Observable.EveryUpdate`). 싱글턴·`FindObjectOfType`도 쓰지 않는다. 코드 주석은 한국어로 쓴다.
- 수치는 ScriptableObject에 둔다. 숲 배치 값은 `CoopSettings`의 "숲" 칸에, 그리기 값은 새 `ForestRenderSettings`에 둔다.
- 나무 수는 정확히 `CoopSettings.TreeGoal`(1,000,000)이다. 간격 2.5m, 가운데 비움 반지름 14m, 칸 = 20×20 자리(50m).
- 새 스포너를 만들지 않는다. 오브젝트를 꺼내는 곳은 `TreeSpawner` 하나다.
- 각 작업이 끝나면 게임이 컴파일되고 실행돼야 한다.
- 테스트는 EditMode다(Unity MCP RunCommand의 `TestRunnerApi`). 테스트를 먼저 쓰고 실패를 확인한다.
- 커밋은 사용자가 요청했을 때만 한다. 브랜치는 `dev`에서 `feat/million-forest`로 딴다. 커밋 메시지는 `feat:`·`fix:`·`doc:`에 한국어로 쓴다.
- 씬이나 프리팹을 고치기 전에 `EditorApplication.isPlaying`을 확인한다.

## 검토 중점 (테스트로 못 박는다)

1. **숲 가장자리 밖에서의 질의:** 플레이어가 숲 경계나 그 밖에 서 있어도 범위 질의가 예외 없이 빈 결과나 경계 안 나무만 돌려줘야 한다 → 작업 1 `QuerySlots_OutsideGrid_ReturnsOnlyInside`.
2. **스냅샷이 오는 중에 REROOT:** 옛 seed의 조각은 버리고 새 seed 조각만 모아야 한다 → 작업 6 `Assembler_OtherSeed_Discarded`.
3. **스냅샷 조각이 모이기 전에 도착한 타격:** 버리지 않고 보관했다가, 스냅샷을 적용한 뒤 순서대로 적용한다 → 작업 6 `Assembler_HitsBeforeComplete_AppliedAfter`.
4. **배치 버전이 다르거나 세이브에 숲이 없을 때:** 숲만 새로 깔고 돈·강화는 그대로 둔다 → 작업 6 `ForestSave_VersionMismatch_StartsFresh`.
5. **번개처럼 한 번에 여러 그루가 쓰러질 때:** 그루마다 쓰러짐 알림이 한 번씩, 벤 수도 정확히 그만큼 오른다 → 작업 3 `Hit_ManyFelled_EachReportedOnce`.

---

### 작업 1: 숲 격자와 번호 (`ForestGrid`)

**파일:**
- 만들기: `Assets/_Project/Scripts/Tree/ForestGrid.cs`
- 테스트: `Assets/_Project/Scripts/Editor/Tests/ForestGridTests.cs`

**인터페이스:**
- 만드는 것: `public sealed class ForestGrid`
  - `ForestGrid(int _treeGoal, float _spacing, int _chunkCells, float _clearRadius, Vector2 _center)`
  - 읽기 속성: `int SlotCount`, `int TreeCount`, `int ChunksPerSide`, `int SlotsPerChunk`, `float Spacing`
  - `bool Exists(int _slot)`
  - `Vector2 CellCenter(int _slot)` (xz)
  - `int ChunkOf(int _slot)`, `Bounds ChunkBounds(int _chunk)`, `int FirstSlotOfChunk(int _chunk)`
  - `void QuerySlots(Vector3 _center, float _radius, List<int> _results)`: 구에 걸친 칸의 존재하는 자리 중 칸 중심이 반지름+간격/2 안인 것

**번호 규칙:** 한 변의 칸 수 N은 "N×N에서 가운데 비움을 뺀 수 ≥ 목표"를 만족하는 가장 작은 홀수다. 자리 번호는 칸 번호 × `SlotsPerChunk` + 칸 안 순서(행 우선)다. 목표를 넘는 자리는 가장 바깥 고리(체비셰프 거리 최대)에서 각도 순으로 빼서 `Exists=false`로 둔다. 칸이 격자를 넘는 부분도 `Exists=false`다.

- [ ] **1단계: 실패하는 테스트 작성**
  - `TreeCount_EqualsGoal`: `new ForestGrid(1_000_000, 2.5f, 20, 14f, Vector2.zero).TreeCount == 1_000_000`이고, `Exists`가 true인 자리 수도 같다(전체 순회).
  - `CenterIsCleared`: 중심에서 14m 안의 칸은 `Exists == false`다.
  - `ChunkOf_FirstSlotOfChunk_RoundTrip`: 임의 자리 s에 대해 `FirstSlotOfChunk(ChunkOf(s)) <= s < +SlotsPerChunk`.
  - `QuerySlots_ReturnsOnlyCellsInRadius`: 작은 격자(목표 100, 비움 0)에서 결과의 모든 칸이 반지름+간격/2 안이고, 그 안의 칸은 빠짐없이 들어 있다.
  - `QuerySlots_OutsideGrid_ReturnsOnlyInside`: 격자 바깥 먼 곳 → 빈 결과. 경계에 걸친 구 → 예외 없이 안쪽 칸만.
- [ ] **2단계: 테스트를 돌려 실패를 확인** (기대: `ForestGrid` 없음으로 컴파일 실패)
- [ ] **3단계: `ForestGrid` 구현** (위 번호 규칙대로. 존재 여부는 생성자에서 `BitArray` 하나로 미리 계산한다)
- [ ] **4단계: 테스트 통과 확인** (전체 EditMode 녹색)
- [ ] **5단계: 커밋** `feat: 100만 그루 숲 격자와 번호(ForestGrid)`

### 작업 2: 나무 배치 (`ForestPlacement`)

**파일:**
- 만들기: `Assets/_Project/Scripts/Tree/ForestPlacement.cs`
- 수정: `Assets/_Project/Scripts/Tree/StageTreePicker.cs`(새 오버로드)
- 테스트: `Assets/_Project/Scripts/Editor/Tests/ForestPlacementTests.cs`

**인터페이스:**
- 쓰는 것: `ForestGrid`(작업 1)
- 만드는 것: `public readonly struct TreePlacement { Vector3 Position; float Yaw; float Scale; bool IsSecondary; }`
- 만드는 것: `public static class ForestPlacement`
  - `static TreePlacement Place(ForestGrid _grid, int _seed, int _slot, float _jitter, float _baseScale, float _scaleVariation, float _secondaryRatio, float _borderWobble)`
  - `static uint Hash(int _seed, int _slot, int _salt)`: 정수 해시(예: xxHash/PCG 계열). `System.Random`이나 `UnityEngine.Random`은 쓰지 않는다.
- `StageTreePicker.IsSecondary`는 지금 `Bounds` 버전을 그대로 두고, 격자 전체 경계로 부른다.

- [ ] **1단계: 실패하는 테스트**
  - `SameSeed_SamePlacement`: 두 번 부르면 같은 결과다.
  - `DifferentSeed_DifferentPlacement`: 대부분 다르다.
  - `Jitter_StaysInsideCell`: 위치가 칸 중심에서 간격/2 안이다.
  - `Border_IsSecondary`: 격자 가장자리 자리는 `IsSecondary`, 중심 근처는 아니다(`secondaryRatio 0.3`).
- [ ] **2단계: 실패 확인**
- [ ] **3단계: 구현** (크기 = `_baseScale × (1 ± _scaleVariation)`. 기본 변동은 0.2, 설계의 ±20%)
- [ ] **4단계: 통과 확인**
- [ ] **5단계: 커밋** `feat: seed와 번호로 나무 배치 계산(ForestPlacement)`

### 작업 3: 숲 상태·압축·숲 본체 (`ForestState`, `ForestBitCodec`, `Forest`)

**파일:**
- 만들기: `Assets/_Project/Scripts/Tree/ForestState.cs`, `ForestBitCodec.cs`, `Forest.cs`, `ForestHit.cs`
- 테스트: `Assets/_Project/Scripts/Editor/Tests/ForestStateTests.cs`, `ForestBitCodecTests.cs`, `ForestTests.cs`

**인터페이스:**
- 쓰는 것: `ForestGrid`, `ForestPlacement`, `TreePlacement`
- 만드는 것: `public sealed class ForestState`
  - `ForestState(int _slotCount)`
  - `bool IsFelled(int _slot)`, `int FelledCount`
  - `int GetHp(int _slot, int _maxHp)`
  - `bool ApplyDamage(int _slot, int _damage, int _maxHp)`: 쓰러지면 true, 이미 쓰러졌으면 false이고 무시
  - `void Clear()`
  - `IReadOnlyDictionary<int, int> Damaged`
  - `void SetDamaged(int _slot, int _hp)`
  - `void SetFelledBits(byte[] _bits)`, `byte[] GetFelledBits()`
- 만드는 것: `public static class ForestBitCodec`
  - `static byte[] Encode(byte[] _bits)`: 런 길이 압축
  - `static byte[] Decode(byte[] _encoded, int _byteLength)`
- 만드는 것: `public readonly struct ForestHit { int Index; Vector3 Position; int Damage; bool IsCritical; bool IsFelled; }`
- 만드는 것: `public sealed class Forest`(MonoBehaviour 아님). 작업 4에서 `IForest`를 구현한다.
  - `Forest(CoopSettings _settings)`: 격자는 설정에서 만든다.
  - `int Seed`, `int TreeCount`, `int FelledCount`, `ForestGrid Grid`, `ForestState State`
  - `void Spawn(StageData _stage, int _seed)`: 상태를 비우고 seed를 바꾼다. 오브젝트는 만들지 않는다.
  - `bool IsStanding(int _index)`, `TreePlacement PlacementOf(int _index)`, `TreeData DataOf(int _index)`
  - `void QueryStanding(Vector3 _center, float _radius, List<int> _results)`: 서 있는 나무만
  - `ForestHit Hit(int _index, int _damage, bool _isCritical)`: 서버와 원격이 같은 길로 쓴다. `OnTreeHit`을 발행하고, 쓰러지면 `OnTreeFelled`도 발행한다.
  - `Observable<ForestHit> OnTreeHit`, `Observable<ForestHit> OnTreeFelled`, `Observable<Unit> OnSpawned`
  - `void Restore(StageData _stage, int _seed, byte[] _felledBits, IReadOnlyDictionary<int, int> _damaged)`: 연출·이벤트 없이 맞추고 `OnSpawned`를 발행한다.
- `CoopSettings`에 숲 배치 값을 더한다:
  - `_treeSpacing` 2.5, `_treeChunkCells` 20, `_treeClearRadius` 14, `_treeJitter` 0.6, `_treeBaseScale` 2.5, `_treeScaleVariation` 0.2, `_forestLayoutVersion` 1
  - 각 값의 공개 속성도 만든다.
  - `CoopSettings_01_Default.asset`에 값을 넣는다.

- [ ] **1단계: 실패하는 테스트**
  - `ApplyDamage_ReducesHp_ThenFells`: 최대 10에서 4 → 남은 6, 6 더 → 쓰러짐 true, `FelledCount 1`, `Damaged`에서 빠진다.
  - `ApplyDamage_AlreadyFelled_Ignored`
  - `Codec_RoundTrip`: 무작위 비트와 뭉친 비트 둘 다 왕복이 같다. 뭉친 비트 100만 개 중 앞 10%가 1이면 압축 결과가 1KB 미만이다.
  - `Forest_QueryStanding_ExcludesFelled`
  - `Hit_ManyFelled_EachReportedOnce`: 체력 1인 나무 5그루를 각각 두 번 친다 → `OnTreeFelled` 5번, `FelledCount 5`.
  - `Restore_SetsStateWithoutEvents`: `OnTreeHit`과 `OnTreeFelled`가 0번이고 `OnSpawned`가 1번이다.
- [ ] **2단계: 실패 확인**
- [ ] **3단계: 구현**
- [ ] **4단계: 통과 확인**
- [ ] **5단계: 커밋** `feat: 숲 상태·쓰러짐 비트 압축·숲 본체(Forest)`

### 작업 4: 숲을 번호 기반으로 바꾸기 (서버 판정 + 가까운 나무 오브젝트)

가장 큰 작업이다. 끝나면 숲이 데이터로 돌아가고, 내 근처 30m 나무만 보인다(인스턴싱은 작업 5).

**파일:**
- 수정: `Core/Interfaces/IForest.cs`: `Forest`의 공개 멤버로 바꾼다. 오브젝트 멤버(`IndexOf`, `GetAt`, `SetHealthWithoutEffects`, `OnCleared`, `RemainingCount`, `SpawnedCount`)는 지운다.
- 수정: `Coop/CoopLifetimeScope.cs`: `Forest`를 `IForest`와 자신으로 등록한다. `TreeSpawner`는 컴포넌트로만 등록한다(더 이상 `IForest`가 아니다).
- 수정: `Coop/ServerHitDealer.cs`: `DamageHit DealTree(ulong _attacker, int _index, int _damage, float _critChance, float _critMultiplier)`를 더한다. 치명타 굴림은 `PlayerHit`의 규칙을 같이 쓰도록 굴림 부분을 뽑아낸다. 기존 `Deal(IDamageable ...)`은 나무가 아닌 대상용으로 남긴다.
- 수정: `Coop/FirstPersonAttack.cs`, `SplinterSkill.cs`, `LightningSkill.cs`, `AxeThrowSkill.cs`: 나무는 `IForest.QueryStanding` → `DealTree`로 친다. 모양은 지금과 같다(휘두르기 구, 파편 구, 번개 후보는 `PlacementOf(i).Position`, 도끼는 지나간 나무를 `HashSet<int>`로 거름). 물리 질의(`DamageableQuery`)는 나무가 아닌 `IDamageable`용으로 그대로 둔다.
- 수정: `Coop/NetworkForest.cs`: 타격 RPC를 받으면 `_forest.Hit`. 서버 `OnTreeFelledOnServer`는 `IForest.OnTreeFelled`의 번호를 낸다(`FelledGuard` 유지). 스냅샷은 작업 6까지 임시로 seed + `GetFelledBits()`를 한 번에 보낸다(지금 숲 크기에서 동작하는 최소 형태).
- 수정: `Coop/WoodChunkSpawner.cs`: 위치는 `PlacementOf(i).Position`, 보상은 `DataOf(i).Reward`.
- 수정: `Coop/TreeFellEffectPlayer.cs`: `ForestHit`의 위치와 `PlacementOf(i).Scale`을 쓴다. 우듬지 높이는 `TreeData.Prefab`의 렌더러 경계로 계산해 종류별로 캐시한다.
- 수정: `Coop/CoopSoundPresenter.cs`와 테스트: `OnTreeHit`이 `ForestHit`이므로 위치는 `_hit.Position`, 쓰러짐은 `_hit.IsFelled`. 테스트의 가짜 `IForest`도 새 모양으로 바꾼다.
- 수정: `Tree/Trees.cs`: 보이기 전용으로 바꾼다. `IDamageable`을 빼고, `Bind(int _index, TreeData _data, int _hp)`, `PlayHit(int _damage)`, `UniTask PlayFallAsync(CancellationToken)`를 둔다. 콜라이더는 걸어서 못 지나가는 용도로만 남긴다. 기존 `TreeSetHealthTests`와 `TreeViewHpBarTests`도 새 API에 맞춘다.
- 수정: `Tree/TreeSpawner.cs`: 근처 나무 담당.
  - 0.25초마다(`Observable.Interval`) 보는 위치를 확인한다. 보는 위치는 `ILocalPlayer.Player`의 위치이고, 없으면 `LobbyCamera`.
  - 위치가 다른 칸으로 바뀌었거나 숲이 바뀌었을 때(`OnSpawned`, 쓰러짐)만 "반지름 `NearRadius` 안의 서 있는 나무" 집합을 다시 계산한다.
  - 빠진 것은 풀에 돌려주고, 새로 들어온 것은 `TreePool.Get` 후 `Bind`한다. 한 프레임에 꺼내는 수는 `NearSpawnPerFrame`까지만이다.
  - `IForest.OnTreeHit`을 받으면, 그 번호가 근처 오브젝트일 때 `PlayHit`, 쓰러지면 `PlayFallAsync` 뒤 풀로 돌려준다.
  - 공개: `IReadOnlyCollection<int> NearIndices`와 `Observable<Unit> OnNearSetChanged`(작업 5의 인스턴싱이 두 번 그리지 않도록 쓴다).
  - 지금의 배치 코드(`ForestLayout.FillGrid` 호출, `_spawnArea`)는 지운다. `ForestLayout`은 다른 사용처가 없으면 지운다(`ForestLayoutSeedTests` 포함).
- 만들기: `Data/ForestRenderSettings.cs`(ScriptableObject)와 `Data/Forest/ForestRenderSettings_01_Default.asset`
  - `_nearRadius` 30, `_nearSpawnPerFrame` 64, `_nearCheckSeconds` 0.25, `_viewDistance` 150, `_fogStart` 90, `_fogEnd` 150, `_fallAnimationPoolMax` 64
  - `CoopLifetimeScope`에 등록한다.
- 테스트:
  - `CoopSoundPresenterTests`를 갱신한다.
  - 새로 `TreeSpawnerNearSetTests`: 근처 집합 계산을 순수 정적 함수 `NearSet.Compute(ForestGrid, ForestState, Vector3, float, HashSet<int>)`로 빼서 테스트한다. 반지름 안의 서 있는 나무만, 쓰러진 나무 제외.

- [ ] **1단계: 실패하는 테스트** (`NearSet.Compute` 두 개, 바뀐 `CoopSoundPresenterTests`: `OnTreeHit`에 `ForestHit`(IsFelled true) → Chop + TreeFall이 `_hit.Position`에서)
- [ ] **2단계: 실패 확인**
- [ ] **3단계: 위 파일들을 바꾼다**
- [ ] **4단계: 전체 테스트 통과, Unity 콘솔 오류 0**
- [ ] **5단계: 사용자에게 플레이 확인 요청** (혼자 호스트로 나무 베기, 휘두르기·파편·번개·도끼, 목재가 가방에 들어오는지, 근처 나무만 보이는지)
- [ ] **6단계: 커밋** `feat: 숲을 번호 기반 데이터로 바꾸고 근처 나무만 오브젝트로 꺼내기`

### 작업 5: 인스턴싱 그리기와 안개 (`ForestInstanceRenderer`)

**파일:**
- 만들기: `Assets/_Project/Scripts/Tree/ForestInstanceRenderer.cs`(MonoBehaviour. 메시·재질 참조가 필요해서다)
- 만들기: `Assets/_Project/Scripts/Tree/ChunkInstanceCache.cs`(순수)
- 테스트: `Assets/_Project/Scripts/Editor/Tests/ChunkInstanceCacheTests.cs`
- 수정: `Tree/TreeSpawner.cs`: 보이는 거리 안에서 쓰러졌지만 근처 오브젝트가 아닌 나무는 풀에서 잠깐 꺼내 쓰러짐만 보여 주고 돌려준다. 동시 개수는 `_fallAnimationPoolMax`까지만이다.
- 수정: `Scenes/CoopScene.unity`: 렌더러 오브젝트를 추가하고 `CoopLifetimeScope`에 연결한다.

**인터페이스:**
- 쓰는 것: `IForest`(`Grid`, `State`, `PlacementOf`, `DataOf`, `OnTreeFelled`, `OnSpawned`), `ForestRenderSettings`, `TreeSpawner`의 근처 집합(`IReadOnlyCollection<int> NearIndices`. 두 번 그리지 않도록 뺀다)
- 만드는 것: `ChunkInstanceCache`
  - `void Build(int _chunk, ...)`: 종류별로 `List<Matrix4x4>`를 만든다. 서 있고 근처 집합이 아닌 나무만 넣는다.
  - `void MarkDirty(int _chunk)`
  - `void Release(int _chunk)`

**동작:**
- 매 프레임(R3 `Observable.EveryUpdate`) 이렇게 한다.
  - 카메라 시야 평면을 구한다(`GeometryUtility.CalculateFrustumPlanes`).
  - `_viewDistance` 안의 칸 중 시야에 든 칸(`TestPlanesAABB`)만 `Graphics.RenderMeshInstanced(RenderParams, Mesh, 0, List<Matrix4x4>)`로 그린다. 그림자는 켠다.
- 칸 목록은 다음 경우에만 다시 만든다: 칸이 거리 안으로 들어올 때, 그 칸에서 나무가 쓰러졌을 때, 근처 집합이 바뀌었을 때.
- 거리 밖 칸은 `Release`한다.
- 메시와 재질은 `TreeData.Prefab`의 `MeshFilter`·`MeshRenderer`에서 가져온다. 재질은 `enableInstancing`을 켠다.
- 안개는 시작할 때 `RenderSettings.fog = true`, `FogMode.Linear`, 시작·끝을 설정 값으로 맞춘다.

- [ ] **1단계: 실패하는 테스트**
  - `Build_SkipsFelledAndNear`
  - `MarkDirty_RebuildReflectsNewFelled`
  - `Release_FreesChunk`(목록이 없어짐)
- [ ] **2단계: 실패 확인**
- [ ] **3단계: 구현과 씬 연결**
- [ ] **4단계: 전체 테스트 통과, 콘솔 오류 0**
- [ ] **5단계: 사용자 플레이 확인** (숲 가운데에서 화면 가득 숲일 때 fps를 프로파일러로 본다. 120fps가 안 되면 `_viewDistance`·안개 거리를 줄이거나, 중간 거리용으로 지금 모델을 Blender에서 줄인 LOD를 더한다)
- [ ] **6단계: 커밋** `feat: 보이는 칸만 GPU 인스턴싱으로 그리고 먼 숲은 안개로 가리기`

### 작업 6: 중간 참가 스냅샷과 저장

**파일:**
- 만들기: `Assets/_Project/Scripts/Coop/ForestSnapshotAssembler.cs`(순수), `Assets/_Project/Scripts/Core/Save/ForestSaveData.cs`
- 수정: `Coop/NetworkForest.cs`
  - 스냅샷은 seed + `ForestBitCodec.Encode(비트)` + 깎인 체력 표다. 16KB 조각으로 `ForestSnapshotPartRpc(int _seed, int _part, int _partCount, byte[] _data)`로 보낸다.
  - 받는 쪽은 Assembler로 모은다.
  - 서버는 시작할 때 저장된 숲으로 `Restore`한다(없거나 버전이 다르면 새 seed로 `Spawn`).
- 수정: `Core/Save/CoopWorldData.cs`(`ForestSaveData Forest` 속성, `Clone`에 포함), `Coop/CoopWorldSaver.cs`(`Capture`에서 `IForest`로 채운다)
- 테스트: `ForestSnapshotAssemblerTests.cs`, `ForestSaveDataTests.cs`, `CoopWorldDataTests.cs`(갱신)

**인터페이스:**
- 만드는 것: `public sealed class ForestSaveData`
  - `int Seed`, `int LayoutVersion`, `string FelledBits`(압축 후 Base64), `Dictionary<int, int> Damaged`
  - `static ForestSaveData From(IForest _forest, int _layoutVersion)`
  - `bool TryRestore(IForest _forest, StageData _stage, int _layoutVersion)`: 버전이 다르거나 비어 있으면 false
- 만드는 것: `public sealed class ForestSnapshotAssembler`
  - `void Begin(int _seed, int _partCount)`
  - `bool AddPart(int _seed, int _part, byte[] _data)`: 다른 seed면 버리고 false
  - `bool IsComplete`, `byte[] Combine()`
  - `void QueueHit(int _index, int _damage, bool _isCritical)`
  - `IReadOnlyList<(int, int, bool)> TakeQueuedHits()`

- [ ] **1단계: 실패하는 테스트**
  - `Assembler_PartsOutOfOrder_CombineInOrder`
  - `Assembler_OtherSeed_Discarded`
  - `Assembler_HitsBeforeComplete_AppliedAfter`: 조각이 완성되기 전에 큐에 넣은 타격은 `TakeQueuedHits`로 순서대로 나온다.
  - `ForestSave_RoundTrip`: `From` → JSON(Newtonsoft) → `TryRestore` 결과의 비트·체력이 같다.
  - `ForestSave_VersionMismatch_StartsFresh`: `TryRestore`가 false.
  - `CoopWorldData_Clone_CopiesForest`
- [ ] **2단계: 실패 확인**
- [ ] **3단계: 구현** (`NetworkForest`는 조각이 완성되기 전에 온 타격을 Assembler에 넣고, 완성되어 `Restore`한 뒤 꺼내 적용한다)
- [ ] **4단계: 전체 테스트 통과**
- [ ] **5단계: 사용자 확인** (나무를 베고 나간 뒤 다시 호스트로 열면 베어진 그대로인지, 2명이면 중간 참가와 REROOT가 되는지)
- [ ] **6단계: 커밋** `feat: 숲 저장과 중간 참가 스냅샷(조각·압축)`

### 작업 7: 넓은 땅과 숲 경계

**파일:**
- 수정: `Scenes/CoopScene.unity`
  - `Floor`를 숲보다 조금 넓게 한다. 한 변이 약 2.6km이고, 내장 평면 10m 기준으로 scale 260.
  - 바닥 재질의 텍스처 반복을 크기에 맞춰 늘린다(타일링이 늘어져 보이지 않게).
  - 숲 바깥 네 변에 보이지 않는 `BoxCollider` 벽(`ForestBoundary`)을 둔다. 위치는 격자 반 변 + 10m.
  - `TreeSpawner`의 옛 `_spawnArea`와 그 자식은 정리한다.
- 테스트: 없음(씬 작업). 대신 플레이로 확인한다.

- [ ] **1단계: `isPlaying` 확인 후 씬 수정**(에디터 코드로)
- [ ] **2단계: 콘솔 오류 0, 전체 테스트 통과**
- [ ] **3단계: 사용자 확인** (숲 끝까지 가서 벽에 막히는지, 바닥이 끊기지 않는지)
- [ ] **4단계: 커밋** `feat: 숲 크기에 맞춘 넓은 바닥과 경계`

### 작업 8: 문서

**파일:**
- 수정: `Docs/ARCHITECTURE.md`(숲 구조: `Forest`/`ForestGrid`/`ForestState`/`TreeSpawner` 근처/`ForestInstanceRenderer`/저장·스냅샷)
- 수정: `Docs/GAME_DESIGN.md`(다음 계획 1번 완료, 목재가 쓰러지는 순간 들어옴)
- 수정: `CLAUDE.md`(Trees and forest sync 줄, Save 줄의 "The forest ... are not saved" → 숲은 저장됨)

- [ ] **1단계: 문서 고치기** (실제 이름만, 존재 확인)
- [ ] **2단계: 커밋** `doc: 100만 그루 숲 구조 문서 반영`
