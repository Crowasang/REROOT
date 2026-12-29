# 숲 정화 PR 1: 정화 셰이더와 숲·바닥 색 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 숲 나무·땅 소품·바닥이 한 정화 셰이더로 그려져, 분쇄기에서 멀수록 짙은 보라이고 벤 %만큼 조금씩 연두빛이 돌게 한다(엔딩 물결용 초록 원 반지름도 이 PR에서 셰이더에 넣어 둔다).

**Architecture:** 계산은 순수 클래스 `PurifyMath`(테스트), 숫자는 `PurifySettings` SO. 셰이더 `REROOT/Purify`는 URP Lit을 복사해 앞쪽 패스의 albedo만 같은 식으로 물들인다. 재질 에셋은 깃 밖(`Art/Varco/`)이라 고치지 않고, 실행 중에 `PurifyMaterials`가 셰이더만 바꾼 복제본을 만들어 먼 나무(`ForestInstanceRenderer`)·가까운 나무(`TreePool`)·바닥에 끼운다. 전역 셰이더 값은 `ForestPurifier`(엔트리 포인트)가 벤 나무 수와 판 상태로 갱신한다.

**Tech Stack:** Unity 6000.3 URP(Forward+), HLSL, VContainer, R3, EditMode 테스트(NUnit).

**Spec:** `Docs/specs/2026-12-11-forest-purification-design.md` (1. 정화 셰이더와 숲·바닥 색)

## Global Constraints

- Update/FixedUpdate/LateUpdate·ITickable 금지. 값 변화는 R3 구독.
- 수치는 ScriptableObject에, 실행 중에 SO 값을 바꾸지 않는다.
- `Art/Varco/`의 재질 에셋을 고치지 않는다(깃 밖). 실행 중 복제본만 쓴다.
- 100만 그루 GPU 인스턴싱 유지(`enableInstancing = true`), 숲 전체가 보일 때 120fps 이상.
- 이름: 필드·지역변수·매개변수 `_camelCase`, 상수 `UPPER_SNAKE_CASE`. 파일 이름 = 타입 이름. 에셋 `Type_00_Name`. 코드 주석은 한국어.
- 커밋 `feat:`/`doc:` + 한국어, 끝줄 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. `ProjectSettings`, `Packages/manifest.json`, `Assets/DefaultNetworkPrefabs.asset`은 커밋하지 않는다.

## Review Focus

1. 가까운 나무(`TreePool` 오브젝트)와 먼 나무(인스턴싱)가 근처 경계(30m)에서 같은 색이어야 한다 → 둘 다 `PurifyMaterials.Get`의 같은 복제본을 쓴다(Task 3 테스트: 같은 원본이면 같은 복제본).
2. 실행해도 `Art/Varco`의 원본 재질 셰이더가 바뀌면 안 된다 → Task 3 테스트: `Get` 뒤 원본 셰이더 이름 그대로.
3. 엔딩을 본 세이브를 다시 열면 숲이 완전히 정화돼 보여야 한다 → Task 4: 판 상태 `Ended`면 초록 원 반지름 = `PurifyMath.FULL_RING`.
4. 늦게 들어온 참가자도 같은 색 → Task 4: `IForest.OnSpawned`(복원 포함)마다 다시 계산.
5. 환생으로 새 숲이 깔리면 정화 정도가 0으로 → Task 4: `OnSpawned`에서 `FelledCount`로 다시 계산(새 숲은 0).

---

### Task 1: 정화 계산과 설정

**Files:**
- Create: `Assets/_Project/Scripts/Data/PurifySettings.cs`
- Create: `Assets/_Project/Scripts/Coop/PurifyMath.cs`
- Create: `Assets/_Project/Data/Coop/PurifySettings_01_Default.asset`
- Test: `Assets/_Project/Scripts/Editor/Tests/PurifyMathTests.cs`

**Interfaces:**
- Produces:
  - `PurifySettings : ScriptableObject` (`[CreateAssetMenu]`), 읽기 속성: `Color CorruptColor`(기본 (0.55, 0.25, 0.75)), `float NearCorruption`(0.25), `float FarDistance`(1250), `float MaxPurity`(0.35), `float RingEdge`(30), `Color CorruptFogColor`(기본 (0.42, 0.33, 0.52)).
  - `public static class PurifyMath`:
    - `const float FULL_RING = 100000f`
    - `float Purity(long _felled, long _total, float _maxPurity)` = 0(총 0 이하), 아니면 clamp01(felled/total) × maxPurity
    - `float DistanceCorruption(float _distance, float _near, float _farDistance)` = lerp(near, 1, saturate(distance / farDistance)); farDistance ≤ 0이면 1
    - `float RingFactor(float _distance, float _ringRadius, float _ringEdge)` = ringRadius ≤ 0이면 1, 아니면 saturate((distance − ringRadius) / max(ringEdge, 0.001) + 1)
    - `float Corruption(float _distance, float _purity, float _ringRadius, float _ringEdge, float _near, float _farDistance)` = DistanceCorruption × (1 − purity) × RingFactor

- [ ] **Step 1: 실패하는 테스트 쓰기** — `PurifyMathTests`:

```csharp
[Test] public void Purity_ScalesFelledShareToMax() => Assert.AreEqual(0.175f, PurifyMath.Purity(500_000, 1_000_000, 0.35f), 1e-5f);
[Test] public void Purity_ZeroTotal_IsZero() => Assert.AreEqual(0f, PurifyMath.Purity(10, 0, 0.35f));
[Test] public void Purity_ClampsOverTotal() => Assert.AreEqual(0.35f, PurifyMath.Purity(2_000_000, 1_000_000, 0.35f), 1e-5f);
[Test] public void DistanceCorruption_CenterIsNear() => Assert.AreEqual(0.25f, PurifyMath.DistanceCorruption(0f, 0.25f, 1250f), 1e-5f);
[Test] public void DistanceCorruption_FarIsFull() => Assert.AreEqual(1f, PurifyMath.DistanceCorruption(2000f, 0.25f, 1250f), 1e-5f);
[Test] public void RingFactor_NoRing_IsOne() => Assert.AreEqual(1f, PurifyMath.RingFactor(5f, 0f, 30f));
[Test] public void RingFactor_InsideByEdge_IsZero() => Assert.AreEqual(0f, PurifyMath.RingFactor(70f, 100f, 30f), 1e-5f);
[Test] public void RingFactor_OutsideRing_IsOne() => Assert.AreEqual(1f, PurifyMath.RingFactor(100f, 100f, 30f), 1e-5f);
[Test] public void Corruption_CombinesAll() => Assert.AreEqual(0.625f * 0.5f, PurifyMath.Corruption(625f, 0.5f, 0f, 30f, 0.25f, 1250f), 1e-5f);
```

- [ ] **Step 2: 실패 확인** — EditMode `PurifyMathTests` 실행. Expected: 컴파일 실패(CS0103 `PurifyMath` 없음).
- [ ] **Step 3: `PurifySettings`·`PurifyMath` 구현**, 에셋 `PurifySettings_01_Default.asset` 만들기(위 기본값).
- [ ] **Step 4: 통과 확인** — Expected: 9/9 PASS.
- [ ] **Step 5: 커밋** `feat: 숲 정화 계산과 설정 추가`

### Task 2: 정화 셰이더

**Files:**
- Create: `Assets/_Project/Art/Shaders/Shader_01_Purify.shader` (`Shader "REROOT/Purify"`)

**Interfaces:**
- Consumes: Task 1의 식(같은 식을 HLSL로).
- Produces: 전역 셰이더 값 이름(Task 4가 씀): `_PurifyCenter`(Vector4, x·z = 숲 가운데), `_PurifyPurity`, `_PurifyRingRadius`, `_PurifyRingEdge`, `_PurifyNear`, `_PurifyFar`(float), `_PurifyColor`(Color). 프로퍼티 이름은 URP Lit과 같다(`_BaseMap`, `_BaseColor`, `_BumpMap`, `_Smoothness`, `_Metallic` 등) → `new Material(lit) { shader = purify }`로 값이 그대로 옮겨진다.

- [ ] **Step 1:** 설치된 URP의 `Lit.shader`(`Library/PackageCache/com.unity.render-pipelines.universal@*/Shaders/Lit.shader`)를 복사해 이름만 `REROOT/Purify`로. 모든 패스(ShadowCaster, DepthOnly, DepthNormals, Meta, GBuffer 등)·`CustomEditor` 줄은 그대로 두되 `CustomEditor`는 지운다.
- [ ] **Step 2:** 앞쪽 패스(`UniversalForward`)만 자체 조각 함수로: `LitForwardPass.hlsl`의 `LitPassFragment` 본문을 그대로 가져오고, `InitializeStandardLitSurfaceData` 직후 `surfaceData.albedo`를 물들인다. 월드 위치가 필요하면 include 전에 `#define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR`.

```hlsl
float _d = distance(input.positionWS.xz, _PurifyCenter.xz);
float _ring = _PurifyRingRadius <= 0 ? 1 : saturate((_d - _PurifyRingRadius) / max(_PurifyRingEdge, 0.001) + 1);
float _c = lerp(_PurifyNear, 1, saturate(_d / max(_PurifyFar, 0.001))) * (1 - _PurifyPurity) * _ring;
float _lum = dot(surfaceData.albedo, float3(0.299, 0.587, 0.114));
surfaceData.albedo = lerp(surfaceData.albedo, _lum * _PurifyColor.rgb * 2.0, _c);
```

- [ ] **Step 3: 컴파일 확인** — RunCommand로 `ShaderUtil.ShaderHasError(Shader.Find("REROOT/Purify"))`. Expected: false, 콘솔 셰이더 오류 0.
- [ ] **Step 4: 커밋** `feat: 숲 정화 셰이더 추가`

### Task 3: 정화 재질 복제

**Files:**
- Create: `Assets/_Project/Scripts/Coop/PurifyMaterials.cs`
- Modify: `Assets/_Project/Scripts/Tree/ForestInstanceRenderer.cs` (`Construct`에 `PurifyMaterials` 추가, `BindKind`·`BindProps`에서 `_renderer.sharedMaterial` 대신 `_purify.Get(_renderer.sharedMaterial)`)
- Modify: `Assets/_Project/Scripts/Tree/TreeSpawner.cs` (`Construct`에 `PurifyMaterials` 추가, `new TreePool(..., null)`의 onCreated에 `_tree => _purify.Apply(_tree.gameObject)`; 풀은 Construct 이후에 만들어지게)
- Modify: `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs` (`[SerializeField] PurifySettings _purifySettings;` `RegisterInstance`, `_builder.Register<PurifyMaterials>(Lifetime.Scoped)`)
- Test: `Assets/_Project/Scripts/Editor/Tests/PurifyMaterialsTests.cs`

**Interfaces:**
- Produces: `public sealed class PurifyMaterials : IDisposable` — 생성자 `PurifyMaterials()`(셰이더는 `Shader.Find("REROOT/Purify")`), `Material Get(Material _source)`(원본마다 복제본 하나를 캐시, `enableInstancing = true`, 원본 null이면 null, 셰이더를 못 찾으면 원본 그대로), `void Apply(GameObject _root)`(자식 모든 `Renderer.sharedMaterials`를 `Get`으로 바꿈), `Dispose()`(복제본 파괴).

- [ ] **Step 1: 실패하는 테스트 쓰기**

```csharp
[Test] public void Get_UsesPurifyShader_KeepsColor()      // Lit 재질 _BaseColor (0.2,0.6,0.3) → 복제본 shader.name == "REROOT/Purify", _BaseColor 같음
[Test] public void Get_SameSource_ReturnsSameClone()       // 두 번 Get → Assert.AreSame
[Test] public void Get_DoesNotChangeSource()               // Get 뒤 원본 shader.name == "Universal Render Pipeline/Lit"
[Test] public void Get_Null_ReturnsNull()
```

- [ ] **Step 2: 실패 확인** — Expected: 컴파일 실패(`PurifyMaterials` 없음).
- [ ] **Step 3: 구현과 연결**(위 Modify들).
- [ ] **Step 4: 통과 확인** — `PurifyMaterialsTests` 4/4, 전체 EditMode 통과.
- [ ] **Step 5: 커밋** `feat: 숲 나무·소품 재질을 정화 셰이더 복제본으로 그리기`

### Task 4: 정화 값 갱신과 바닥·안개

**Files:**
- Create: `Assets/_Project/Scripts/Coop/ForestPurifier.cs`
- Modify: `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs` (`[SerializeField] Renderer _floorRenderer;`, `_builder.RegisterEntryPoint<ForestPurifier>().WithParameter(_floorRenderer)`)
- Modify: `Assets/_Project/Scenes/CoopScene.unity` (`CoopLifetimeScope`의 `_purifySettings` = `PurifySettings_01_Default`, `_floorRenderer` = `Floor`)

**Interfaces:**
- Consumes: `PurifyMath`, `PurifySettings`, `PurifyMaterials.Apply`, 셰이더 전역 이름(Task 2), `IForest`(`TreeCount`, `FelledCount`, `Grid.Area.center`, `OnTreeFelled`, `OnSpawned`), `ICoopRun.State`.
- Produces: `public sealed class ForestPurifier : IStartable, IDisposable`, 생성자 `(IForest _forest, ICoopRun _run, PurifySettings _settings, PurifyMaterials _materials, Renderer _floor)`. 공개 `void SetRingRadius(float _radius)`(PR 3 엔딩 물결이 쓴다).

- [ ] **Step 1: 구현** — `Start`: 바닥에 `_materials.Apply(_floor.gameObject)`, 시작 안개색을 기억, 고정 전역값(`_PurifyColor`, `_PurifyNear`, `_PurifyFar`, `_PurifyRingEdge`) 설정. `OnSpawned`·`OnTreeFelled`·`State` 구독마다 `Refresh()`: `_PurifyCenter` = 숲 가운데, `_PurifyPurity` = `PurifyMath.Purity(FelledCount, TreeCount, MaxPurity)`, 상태가 `Ended`면 `_PurifyRingRadius` = `FULL_RING`(아니면 `SetRingRadius`로 정한 값, 기본 0), `RenderSettings.fogColor` = lerp(`CorruptFogColor`, 시작 안개색, purity / MaxPurity × 0.5)(Ended면 시작 안개색). `Dispose`: 안개색 되돌리고 구독 해제.
- [ ] **Step 2: 씬·에셋 연결**(위 Modify).
- [ ] **Step 3: 확인** — 전체 EditMode 테스트 통과, 콘솔 오류 0. 사용자에게 알린 뒤 플레이 모드로 숲 캡처 두 장(정화 0%, RunCommand로 `_PurifyPurity` = 0.35 강제): 가까운 곳 연두에 보라 살짝, 먼 곳 짙은 보라, 가까운/먼 나무 경계에 색 끊김 없음. fps 120 이상.
- [ ] **Step 4: 커밋** `feat: 벤 나무 비율로 숲·바닥·안개 정화 갱신`

### Task 5: 문서

**Files:**
- Modify: `Docs/ARCHITECTURE.md` (정화: `PurifySettings`, `PurifyMath`, `PurifyMaterials`, `ForestPurifier`, 셰이더 `REROOT/Purify`)
- Add: `Docs/specs/2026-12-11-forest-purification-design.md`, 이 계획 파일

- [ ] **Step 1:** 구조 문서에 한 줄씩 반영(한국어, 실제 이름만).
- [ ] **Step 2: 커밋** `doc: 숲 정화 설계·계획과 구조 문서 반영`
