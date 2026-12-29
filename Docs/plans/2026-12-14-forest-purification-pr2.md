# 숲 정화 PR 2: 세계수·보라 안개 구역·막는 알림 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 숲 북쪽 끝 너머에 짙은 보라 안개에 싸인 거대한 세계수가 시작부터 보이고, 숲을 다 베기 전에 안개 경계(북쪽 벽)에 다가가면 "남은 나무 N그루" 알림이 뜬다.

**Architecture:** 위치·크기·거리 숫자는 `WorldTreeSettings` SO, 계산은 순수 클래스 `WorldTreeMath`·`WorldTreeGate`(테스트). 씬의 `WorldTreeView`(모델 + 안개 덩어리 렌더러)를 `WorldTreePresenter`(엔트리 포인트)가 숲이 깔릴 때 숲 구역(`IForest.Grid.Area`) 북쪽 너머에 세우고, 정화 복제본 재질(`PurifyMaterials`)을 끼우고, 안개를 덜 받게(`_PurifyFogScale`) 한다. 알림은 `WorldTreeGatePresenter`가 내 플레이어 위치를 0.25초마다 보고 `ICoopHudView.ShowGateNotice`로 띄운다. 막는 벽은 지금 있는 `ForestBoundary/Wall_North`를 그대로 쓴다(여는 것은 PR 3).

**Tech Stack:** Unity 6000.3 URP, HLSL, VContainer, R3, Blender(MCP), EditMode 테스트(NUnit).

**Spec:** `Docs/specs/2026-12-11-forest-purification-design.md` (2. 세계수·보라 안개 구역·막는 벽)

## Global Constraints

- Update/FixedUpdate/LateUpdate·ITickable 금지. 주기 확인은 R3 `Observable.Interval`, 값 변화는 R3 구독.
- 수치는 ScriptableObject에, 실행 중에 SO 값을 바꾸지 않는다.
- `Art/Varco/` 원본 재질은 고치지 않는다(실행 중 복제본만). Blender 원본은 `ArtSource/`, 결과 FBX는 `Art/Varco/`(둘 다 깃 밖).
- 세계수는 둥근 로우폴리(사실적 X, 각지지 않게). 실루엣(넓게 퍼진 뿌리, 굵은 몸통, 갈라진 가지, 덩어리 잎) 유지.
- 숲 전체가 보일 때 120fps 이상. 세계수·안개는 그림자를 드리우지 않는다.
- 화면 글자는 영어 + `LocalizationTable_01_Default` 한국어.
- 이름 규칙(`_camelCase`, `UPPER_SNAKE_CASE`), 파일 이름 = 타입 이름, 에셋 `Type_00_Name`, 주석 한국어.
- 커밋 `feat:`/`doc:` + 한국어, 끝줄 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. `ProjectSettings`, `Packages/`, `Assets/DefaultNetworkPrefabs.asset`은 커밋하지 않는다.

## Review Focus

1. 숲 어디에 서 있어도(남쪽 끝 모서리 포함, 약 3km) 세계수가 잘리지 않고 보여야 한다 → Task 5: 플레이어·로비 카메라 `farClipPlane` 3200, 테스트로 고정.
2. 알림이 벽에 붙어 서 있는 동안 계속 깜빡이면 안 된다 → Task 3: `WorldTreeGate`는 들어오는 순간에만 true.
3. 엔딩을 본 세이브(Ended)에서는 안개 덩어리가 없고 알림도 없다 → Task 4·3 테스트.
4. 환생으로 새 숲이 깔려도 세계수 자리가 그대로 → Task 4: `OnSpawned`마다 다시 놓는다(같은 값).
5. 세계수 재질 값(`_PurifyFogScale`)을 바꿔도 숲 나무 재질에 번지면 안 된다 → Task 4: 숲 나무 복제본의 값은 1 그대로.

---

### Task 1: 세계수 둥근 로우폴리 모델 (Blender)

**Files:**
- Source: `ArtSource/Blender/Trees/Tree_11_WorldTree.blend` (깃 밖)
- Create: `Assets/_Project/Art/Varco/Trees/Tree_11_WorldTree/Tree_11_WorldTree_Low.fbx` (깃 밖)

**Interfaces:**
- Produces: 높이 1m 기준(바닥 중심이 원점, Y 위)으로 들어오는 메시 하나, 재질 슬롯 1개(`Mat_11_WorldTree` 그대로).

- [ ] **Step 1:** Blender에서 원본을 열고 정점 합치기(0.0001) 뒤 줄이기. 삼각형 약 6천~8천 개 목표, 실루엣 유지. 각진 면은 부드러운 음영(Shade Smooth + Auto Smooth 40°)으로 둥글게.
- [ ] **Step 2:** `look`으로 앞·옆 두 장 확인: 뿌리·가지 덩어리가 남았는지, 구멍이 없는지.
- [ ] **Step 3:** 루트 +90° X 보정해 FBX로 내보내기(크기 적용, 바닥 중심 원점).
- [ ] **Step 4:** Unity에서 불러온 메시 확인. Expected: 삼각형 8천 개 이하, bounds가 Y 위로 약 1m.

(깃 밖이라 커밋 없음.)

### Task 2: 안개를 덜 받는 재질 값과 보라 안개 셰이더

**Files:**
- Modify: `Assets/_Project/Art/Shaders/PurifyLitInput.hlsl` (CBUFFER에 `half _PurifyFogScale;`)
- Modify: `Assets/_Project/Art/Shaders/Shader_01_Purify.shader` (프로퍼티 `_PurifyFogScale("Purify Fog Scale", Float) = 1.0`)
- Modify: `Assets/_Project/Art/Shaders/PurifyForwardPass.hlsl:64` (`color.rgb = lerp(color.rgb, MixFog(color.rgb, inputData.fogCoord), _PurifyFogScale);`)
- Create: `Assets/_Project/Art/Shaders/Shader_02_PurpleMist.shader` (`REROOT/PurpleMist`: URP 불투명 아님, Transparent, ZWrite Off, Cull Back, 언릿. 색 `_Color`, 알파 = `_Color.a` × 가장자리 부드럽게(시선과 법선 내적) × 위로 갈수록 옅게(오브젝트 Y 0→1). 안개는 `_FogScale`만큼만. GPU 인스턴싱 pragma.)
- Create: `Assets/_Project/Art/Materials/Mat_01_PurpleMist.mat` (색 0.45, 0.2, 0.65, 0.55)
- Test: `Assets/_Project/Scripts/Editor/Tests/PurifyBuildTests.cs`

- [ ] **Step 1: 실패하는 테스트**

```csharp
[Test] public void PurifyShader_HasFogScaleDefaultOne()
{
    Shader _s = Shader.Find("REROOT/Purify");
    int _i = _s.FindPropertyIndex("_PurifyFogScale");
    Assert.GreaterOrEqual(_i, 0);
    Assert.AreEqual(1f, _s.GetPropertyDefaultFloatValue(_i), 1e-5f);
}
[Test] public void PurpleMistMaterial_UsesMistShader()
{
    Material _m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_01_PurpleMist.mat");
    Assert.AreEqual("REROOT/PurpleMist", _m.shader.name);
    Assert.IsTrue(_m.enableInstancing);
}
```

- [ ] **Step 2:** 실행. Expected: 둘 다 FAIL(프로퍼티·재질 없음).
- [ ] **Step 3:** 위 파일 수정·생성.
- [ ] **Step 4:** 실행 + 셰이더 오류 확인(`ShaderUtil.ShaderHasError` 두 셰이더 모두 false). Expected: PASS, 기존 테스트 전부 PASS.
- [ ] **Step 5:** 커밋 `feat: 세계수용 안개 줄이기 값과 보라 안개 셰이더 추가`

### Task 3: 세계수 설정과 위치·알림 계산

**Files:**
- Create: `Assets/_Project/Scripts/Data/WorldTreeSettings.cs` + `Assets/_Project/Data/Coop/WorldTreeSettings_01_Default.asset`
- Create: `Assets/_Project/Scripts/Coop/WorldTreeMath.cs`, `Assets/_Project/Scripts/Coop/WorldTreeGate.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/WorldTreeMathTests.cs`, `WorldTreeGateTests.cs`

**Interfaces:**
- Produces:
  - `WorldTreeSettings`: `Height`(300), `MistRadius`(150, 안개 덩어리 반지름 = 숲 끝에서 세계수까지), `FogScale`(0.35), `WarnDistance`(40, 안개 경계에서 이만큼 안이면 알림), `CheckSeconds`(0.25), `MistColor`(0.45, 0.2, 0.65, 0.55).
  - `static Vector3 WorldTreeMath.PositionFor(Bounds _forestArea, float _mistRadius)` → `(center.x, 0, max.z + mistRadius)`.
  - `static bool WorldTreeMath.IsNear(Vector3 _player, Vector3 _tree, float _mistRadius, float _warnDistance)` → 수평 거리 < `mistRadius + warnDistance`.
  - `WorldTreeGate(float _mistRadius, float _warnDistance)`, `bool Check(Vector3 _player, Vector3 _tree, int _remaining)` → 남은 나무 > 0이고 가까운데 직전 확인 때는 가깝지 않았을 때만 true.

- [ ] **Step 1: 실패하는 테스트**

```csharp
// WorldTreeMathTests
[Test] public void PositionFor_NorthBeyondEdge() =>
    Assert.AreEqual(new Vector3(0f, 0f, 1412.5f), WorldTreeMath.PositionFor(new Bounds(Vector3.zero, new Vector3(2525f, 0f, 2525f)), 150f));
[Test] public void IsNear_InsideWarn() => Assert.IsTrue(WorldTreeMath.IsNear(new Vector3(0f, 2f, 1230f), new Vector3(0f, 0f, 1412.5f), 150f, 40f));
[Test] public void IsNear_FarAway() => Assert.IsFalse(WorldTreeMath.IsNear(Vector3.zero, new Vector3(0f, 0f, 1412.5f), 150f, 40f));
[Test] public void IsNear_IgnoresHeight() => Assert.IsTrue(WorldTreeMath.IsNear(new Vector3(0f, 500f, 1300f), new Vector3(0f, 0f, 1412.5f), 150f, 40f));
// WorldTreeGateTests (tree = (0,0,1412.5), near = (0,0,1250), far = (0,0,0))
[Test] public void Check_TrueOnEnter()        // far → near: false, true
[Test] public void Check_FalseWhileStaying()  // near, near: true, false
[Test] public void Check_TrueAgainAfterLeaving() // near, far, near: true, false, true
[Test] public void Check_FalseWhenNoTreesLeft()  // remaining 0, near: false
```

- [ ] **Step 2:** 실행. Expected: 컴파일 실패(타입 없음).
- [ ] **Step 3:** 구현 + SO 에셋 생성(위 기본값).
- [ ] **Step 4:** 실행. Expected: PASS.
- [ ] **Step 5:** 커밋 `feat: 세계수 설정과 위치·알림 계산 추가`

### Task 4: 세계수 보이기 (`WorldTreeView`, `WorldTreePresenter`)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/WorldTreeView.cs` (MonoBehaviour: `[SerializeField] Transform _model; Renderer[] _modelRenderers; Renderer[] _mistRenderers;`)
- Create: `Assets/_Project/Scripts/Coop/WorldTreePresenter.cs` (IStartable, IDisposable)
- Modify: `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs` (`_worldTreeSettings`, `_worldTreeView` 직렬화 필드, `RegisterInstance(_worldTreeSettings)`, `RegisterEntryPoint<WorldTreePresenter>().WithParameter(_worldTreeView)`)
- Test: `Assets/_Project/Scripts/Editor/Tests/WorldTreePresenterTests.cs`

**Interfaces:**
- Consumes: Task 3 `WorldTreeSettings`, `WorldTreeMath.PositionFor`; PR 1 `PurifyMaterials.Apply(GameObject)`, `PurifySettings.Shader`; `IForest.OnSpawned`, `IForest.Grid.Area`; `ICoopRun.State`.
- Produces:
  - `WorldTreeView.Place(Vector3 _position, float _height, float _mistRadius)`: 루트를 자리에, 모델 크기 = 높이, 안개 덩어리 크기 = 반지름.
  - `WorldTreeView.SetMistVisible(bool)`, `WorldTreeView.ModelRenderers`, `WorldTreeView.Position`.
  - `WorldTreePresenter(IForest, ICoopRun, WorldTreeSettings, PurifySettings, PurifyMaterials, WorldTreeView)`.
  - Start: 모델에 정화 복제본 끼우기 → 복제본(정화 셰이더인 것만)에 `_PurifyFogScale = FogScale`, 모델·안개 그림자 끄기, 안개 재질 색 = `MistColor`(MaterialPropertyBlock). `OnSpawned`마다 `Place(PositionFor(Grid.Area, MistRadius), Height, MistRadius)`. `State`가 `Ended`면 안개 숨김.

- [ ] **Step 1: 실패하는 테스트** (FakeForest, FakeCoopRun, `new GameObject` + `WorldTreeView` + 자식 큐브 2개)

```csharp
[Test] public void Spawned_PlacesTreeNorthBeyondForest()   // Spawned.OnNext → view.Position == PositionFor(area, MistRadius)
[Test] public void Start_ModelUsesPurifyCloneWithFogScale() // 모델 sharedMaterial.shader == PurifySettings.Shader, GetFloat("_PurifyFogScale") == FogScale
[Test] public void Start_ForestCloneKeepsFogScaleOne()     // 다른 Lit 원본의 Get 결과는 1 그대로
[Test] public void Start_TurnsShadowsOff()                  // 모델·안개 shadowCastingMode == Off
[Test] public void Ended_HidesMist()                         // StateValue = Ended → 안개 렌더러 enabled false; Playing → true
```

- [ ] **Step 2:** 실행. Expected: 컴파일 실패.
- [ ] **Step 3:** 구현.
- [ ] **Step 4:** 실행. Expected: PASS, 전체 PASS.
- [ ] **Step 5:** 커밋 `feat: 숲 북쪽 너머에 보라 안개에 싸인 세계수 세우기`

### Task 5: 다가가면 알림 + 씬 배치 + 먼 거리

**Files:**
- Modify: `Assets/_Project/Scripts/UI/Views/ICoopHudView.cs` (`void ShowGateNotice(int _remaining);`)
- Modify: `Assets/_Project/Scripts/UI/CoopHud.cs` (알림 글자칸 `_noticeText`를 같이 쓰되 글자만 바꿈: 영어 `"Fell every tree to enter ({0} left)"`, 숫자는 `ShortNumber.Format`)
- Modify: `Assets/_Project/Data/Localization/LocalizationTable_01_Default.asset` (한국어 `"숲을 모두 베어야 들어갈 수 있어요 (남은 나무 {0}그루)"`)
- Create: `Assets/_Project/Scripts/Coop/WorldTreeGatePresenter.cs` (IStartable, IDisposable: `ILocalPlayer`, `IForest`, `WorldTreeSettings`, `WorldTreeView`, `ICoopHudView`; `Observable.Interval(CheckSeconds)`로 내 플레이어가 있으면 `WorldTreeGate.Check(player, view.Position, TreeCount − FelledCount)`, true면 `ShowGateNotice`)
- Modify: `CoopLifetimeScope.cs` (`RegisterEntryPoint<WorldTreeGatePresenter>()`)
- Modify: `CoopScene.unity` (`WorldTree` 오브젝트: `WorldTreeView`, 자식 모델 = Task 1 FBX(-90° 없이, 크기 1), 자식 안개 = 구 3개(지름 1·0.8·0.6, 납작하게 Y 0.6, `Mat_01_PurpleMist`); `CoopLifetimeScope` 필드 연결; 로비 카메라 far 3200)
- Modify: `Assets/_Project/Prefabs/Coop/CoopPlayer.prefab` (카메라 far 3200)
- Modify: `Docs/ARCHITECTURE.md`(세계수 표), `Docs/GAME_DESIGN.md`(세계수가 보인다·알림)
- Test: `Assets/_Project/Scripts/Editor/Tests/PurifyBuildTests.cs`

- [ ] **Step 1: 실패하는 테스트**

```csharp
[Test] public void PlayerCamera_FarEnoughForWorldTree()
{
    GameObject _p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Coop/CoopPlayer.prefab");
    Assert.GreaterOrEqual(_p.GetComponentInChildren<Camera>(true).farClipPlane, 3200f);
}
[Test] public void GateNotice_HasKoreanEntry() // LocalizationTable에 "Fell every tree to enter ({0} left)" 한국어 있음
```

- [ ] **Step 2:** 실행. Expected: FAIL(far 1000, 항목 없음).
- [ ] **Step 3:** 구현·씬 배치(RunCommand로, Unity 켜진 상태에서 씬 저장).
- [ ] **Step 4:** 실행 + 콘솔 오류 0. Expected: 전체 PASS.
- [ ] **Step 5:** 커밋 `feat: 세계수 안개 경계에 다가가면 남은 나무 알림` → 문서 커밋 `doc: 세계수와 안개 경계 알림 반영`
- [ ] **Step 6:** 사용자 플레이 확인 요청: 시작 자리에서 세계수가 보이는지, 숲 남쪽 끝에서도 보이는지, 북쪽 벽 가운데로 가면 알림이 한 번 뜨는지, fps 120 이상.
