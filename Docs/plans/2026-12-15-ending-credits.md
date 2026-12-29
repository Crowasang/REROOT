# 엔딩 크레딧 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 씨앗 심기 연출 뒤에 모두가 같이 보는 크레딧(약 40초)을 올리고, 모두 ESC를 누르면 건너뛰며, 크레딧이 시작될 때 엔딩을 본 것으로 저장한다.

**Architecture:** 크레딧은 연출 시간표(`EndingTimeline`)의 새 단계 `Credits`라서 모든 컴퓨터가 서버 시각으로 같은 줄을 본다. 건너뛰기 표는 새 씬 NetworkObject `CreditsSkipSync`가 서버에서 모으고(계산은 순수 클래스 `SkipVote`), 화면·투표·조기 종료는 `CreditsPresenter`가 맡는다. 크레딧 중 ESC는 `CoopCursorState`의 메뉴 막기로 메뉴 대신 표가 된다.

**Tech Stack:** Unity 6000.3, Netcode for GameObjects, VContainer, R3, TextMeshPro, NUnit(EditMode)

**Spec:** `Docs/specs/2026-12-15-ending-credits-design.md`

## Global Constraints

- 답·주석·커밋은 한국어. 화면 글은 영어로 쓰고 `LocalizationTable_01_Default`에 한국어(`ILocalizationService.Text`/`Format`, 고정 글은 `LocalizedText`).
- `Update`/`FixedUpdate`/`LateUpdate`/`ITickable` 금지. 매 프레임은 R3 `Observable.EveryUpdate()` + `AddTo`/Dispose.
- 수치는 SO(`EndingSettings`)에, 실행 중 SO 값 바꾸지 않기.
- 테스트 먼저(RED 확인). 네트워크 동작은 순수 클래스로 빼서 테스트.
- 크레딧 내용(영어): `REROOT` / `Created by Crowasang` / `Engine: Unity (Universal Render Pipeline, Netcode for GameObjects, Unity Relay)` / `Libraries: VContainer, UniTask, R3, DOTween, Newtonsoft JSON, NuGetForUnity` / `Fonts: Cinzel, Nunito, Noto Sans KR — SIL Open Font License` / `3D models, icons, textures, sound and music: made with VARCO` / `Tools: Blender · Made with Claude Code` / `Thanks for playing`. 제목 줄(`Created by`, `Engine`, `Libraries`, `Fonts`, `Tools`, `Thanks for playing`, VARCO 줄)만 번역하고 고유 이름은 그대로.
- 건너뛰기 표시: 오른쪽 아래 `ESC to skip {0}/{1}` → 한국어 `ESC 건너뛰기 {0}/{1}`({0} = 표를 낸 접속자 수, {1} = 지금 접속자 수).
- 크레딧 길이 기본 40초(`EndingSettings.CreditsSeconds`).
- 커밋 금지: ProjectSettings, Packages, `DefaultNetworkPrefabs.asset`, `Art/Varco`, `ArtSource`. 파일은 이름으로 골라 stage.

## Review Focus

1. 크레딧 중 호스트가 나감 → 다시 열면 정화된 숲, 엔딩 창 없음(크레딧 시작 때 저장). Task 4의 `SavesAsEnded_PlantingAfterCredits` 테스트.
2. 표를 낸 사람이 나감 → 두 숫자 모두 다시 세고, 남은 사람이 다 냈으면 바로 끝. Task 3의 `AllVoted_AfterNonVoterLeaves` 테스트.
3. 크레딧 중간에 들어온 사람 → 맞는 위치부터 보고 표도 낼 수 있음(표는 접속자 기준이라 자동). Task 3의 `Count_OnlyConnectedVoters` 테스트.
4. 크레딧 중 ESC는 메뉴를 열지 않고, 크레딧이 끝나거나(Ended) 개발 메뉴로 되돌려도 ESC 메뉴가 다시 열림. Task 2의 `Unblock_EscapeOpensMenuAgain` 테스트.
5. 엔딩 창의 걸린 시간은 크레딧 시작 때 멈춘 값(크레딧 길이를 더하지 않음). Task 4의 `EndingSeconds_KeepsFirstFreeze` 테스트.

---

### Task 1: 시간표에 크레딧 단계

**Files:**
- Modify: `Assets/_Project/Scripts/Coop/EndingPhase.cs` (`Hold`와 `Done` 사이에 `Credits`)
- Modify: `Assets/_Project/Scripts/Data/EndingSettings.cs` (`_creditsSeconds` 기본 40, `[Min(1f)]`, 프로퍼티 `CreditsSeconds`)
- Modify: `Assets/_Project/Data/Coop/EndingSettings_01_Default.asset` (`_creditsSeconds: 40`)
- Modify: `Assets/_Project/Scripts/Coop/EndingTimeline.cs` (`_durations` 끝에 `CreditsSeconds`)
- Modify: `Assets/_Project/Scripts/Coop/EndingCinematicPresenter.cs` (카메라·물결·싹이 `Hold`처럼 `Credits`에서도 끝 장면 유지: `_phase >= EndingPhase.Hold` 꼴로)
- Test: `Assets/_Project/Scripts/Editor/Tests/EndingTimelineTests.cs`

**Interfaces:**
- Produces: `EndingPhase.Credits`, `EndingSettings.CreditsSeconds`(float), `EndingTimeline.StartOf(EndingPhase.Credits)`

- [ ] **Step 1: 실패 테스트**

```csharp
[Test] public void Credits_AfterHold_LastsCreditsSeconds()
{
    var _timeline = new EndingTimeline(_settings);
    double _start = _timeline.StartOf(EndingPhase.Credits);
    Assert.AreEqual(_timeline.StartOf(EndingPhase.Hold) + _settings.HoldSeconds, _start, 1e-6);
    Assert.AreEqual(EndingPhase.Credits, _timeline.PhaseAt(_start + 0.01));
    Assert.AreEqual(_start + _settings.CreditsSeconds, _timeline.TotalSeconds, 1e-6);
    Assert.AreEqual(0.5f, _timeline.ProgressAt(_start + _settings.CreditsSeconds * 0.5), 1e-4f);
}
```
기존 테스트가 `TotalSeconds`를 단계 합으로 검사하면 `CreditsSeconds`를 더하게 고친다.

- [ ] **Step 2: Unity 컴파일 오류(`EndingPhase.Credits` 없음) 확인**
- [ ] **Step 3: 구현** (위 Files)
- [ ] **Step 4: EditMode 전체 통과 확인**
- [ ] **Step 5: 커밋** `feat: 엔딩 연출 시간표에 크레딧 단계`

### Task 2: 크레딧 중 ESC는 메뉴 대신 건너뛰기

**Files:**
- Modify: `Assets/_Project/Scripts/Coop/CoopCursorState.cs`
- Modify: `Assets/_Project/Scripts/Coop/ICoopCursor.cs`, `Assets/_Project/Scripts/Coop/CoopCursorLock.cs`
- Test: `Assets/_Project/Scripts/Editor/Tests/CoopCursorStateTests.cs`

**Interfaces:**
- Produces: `ICoopCursor.SetMenuBlocked(bool _isBlocked)`, `ICoopCursor.OnBlockedEscape`(`Observable<Unit>`), 같은 이름을 `CoopCursorState`에도.
- 막는 순간 열려 있던 ESC 메뉴는 닫는다. 막힌 동안 `PressEscape`는 메뉴·잠금을 바꾸지 않고 `OnBlockedEscape`만 낸다.

- [ ] **Step 1: 실패 테스트**

```csharp
[Test] public void Blocked_EscapeDoesNotOpenMenu_RaisesBlockedEscape()
{   // 플레이어 있음, 막음 → ESC: 메뉴 안 열림, 이벤트 1번
    _state.SetHasPlayer(true); int _count = 0;
    using var _ = _state.OnBlockedEscape.Subscribe(__ => _count++);
    _state.SetMenuBlocked(true);
    _state.PressEscape(10);
    Assert.IsFalse(_state.IsMenuOpen.CurrentValue);
    Assert.AreEqual(1, _count);
}
[Test] public void Block_ClosesOpenMenu() { /* 메뉴 연 뒤 SetMenuBlocked(true) → IsMenuOpen false, IsLocked true */ }
[Test] public void Unblock_EscapeOpensMenuAgain() { /* 막았다 풀고 ESC → IsMenuOpen true, 이벤트 0 */ }
```

- [ ] **Step 2: 컴파일 오류 확인**
- [ ] **Step 3: 구현** (`CoopCursorLock`은 상태로 넘기기만)
- [ ] **Step 4: 전체 통과**
- [ ] **Step 5: 커밋** `feat: 크레딧 중 ESC는 메뉴 대신 건너뛰기 표`

### Task 3: 건너뛰기 표 모으기(서버)

**Files:**
- Create: `Assets/_Project/Scripts/Coop/SkipVote.cs` (순수)
- Create: `Assets/_Project/Scripts/Coop/ICreditsSkip.cs`, `Assets/_Project/Scripts/Coop/CreditsSkipSync.cs` (NetworkBehaviour)
- Modify: `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs` (`[SerializeField] CreditsSkipSync _creditsSkipSync` → `RegisterComponent(...).As<ICreditsSkip>()`, 빈 값 검사 메시지에 이름 추가)
- Modify: `Assets/_Project/Scenes/CoopScene.unity` (`CreditsSkipSync` 오브젝트: NetworkObject + CreditsSkipSync, 씬 범위에 연결)
- Test: `Assets/_Project/Scripts/Editor/Tests/SkipVoteTests.cs`

**Interfaces:**
- `SkipVote`: `void Add(ulong _clientId)`, `void Clear()`, `int Count(IReadOnlyCollection<ulong> _connected)`(접속자 중 표 낸 수), `bool AllVoted(IReadOnlyCollection<ulong> _connected)`(접속자 1명 이상이고 모두 냄).
- `ICreditsSkip`: `ReadOnlyReactiveProperty<int> Votes`, `ReadOnlyReactiveProperty<int> Players`, `bool IsAllVoted`(서버에서만 의미), `void RequestSkip()`(아무나, 서버로), `void ServerReset()`.
- 서버는 표가 들어오거나 접속·끊김(`NetworkManager.OnClientConnectedCallback`/`OnClientDisconnectCallback`, 스폰 때 구독·디스폰 때 해제) 때 `NetworkVariable<int>` 두 개(표 수, 접속자 수)를 다시 쓴다. 클라이언트는 그 값을 R3로 본다.

- [ ] **Step 1: 실패 테스트**

```csharp
[Test] public void Count_OnlyConnectedVoters()        // 표 1,5 / 접속 1,2 → 1
[Test] public void AllVoted_FalseWithNoVotes()        // 접속 1,2, 표 없음 → false
[Test] public void AllVoted_FalseWhenNobodyConnected() // 접속 없음 → false
[Test] public void AllVoted_AfterNonVoterLeaves()     // 표 1 / 접속 1,2 → false; 접속 1 → true
[Test] public void Add_SameClientTwice_CountsOnce()   // Add(1) 두 번 → Count 1
[Test] public void Clear_RemovesVotes()               // Clear 뒤 Count 0
```

- [ ] **Step 2: 컴파일 오류 확인**
- [ ] **Step 3: 구현** (`SkipVote`는 `HashSet<ulong>`; `CreditsSkipSync`는 `[Rpc(SendTo.Server)]`로 표, 보낸 사람 id는 `RpcParams.Receive.SenderClientId`)
- [ ] **Step 4: 전체 통과, 콘솔 오류 없음(씬 참조 빈 값 경고 없음)**
- [ ] **Step 5: 커밋** `feat: 크레딧 건너뛰기 표를 서버에서 모으기`

### Task 4: 크레딧이 시작되면 엔딩 본 것으로 저장

**Files:**
- Modify: `Assets/_Project/Scripts/Coop/CoopRunStates.cs` (`static bool SavesAsEnded(CoopRunState _state, double _endingSeconds)`: Ended이거나, Planting이면서 `_endingSeconds > 0`)
- Create: `Assets/_Project/Scripts/Coop/EndingClock.cs` (순수, `static double Freeze(double _frozen, double _now)`: 이미 멈춘 값(>0)이 있으면 그대로, 아니면 지금)
- Modify: `Assets/_Project/Scripts/Coop/CoopRunSync.cs` (`public void ServerBeginCredits()`: 서버·Planting일 때 `_endingPlaySeconds.Value = EndingClock.Freeze(...)`; `ServerEnd`도 `EndingClock.Freeze` 사용; `ICoopRun`에는 넣지 않고 `AsSelf`로 받음)
- Modify: `Assets/_Project/Scripts/Coop/CoopWorldSaver.cs` (`HasSeenEnding = CoopRunStates.SavesAsEnded(State, EndingPlaySeconds)`; 저장 트리거에 `_run.EndingPlaySeconds.Skip(1)` 추가)
- Test: `Assets/_Project/Scripts/Editor/Tests/CoopRunStatesTests.cs`(없으면 만듦), `Assets/_Project/Scripts/Editor/Tests/EndingClockTests.cs`

**Interfaces:**
- Produces: `CoopRunSync.ServerBeginCredits()`, `CoopRunStates.SavesAsEnded`, `EndingClock.Freeze`

- [ ] **Step 1: 실패 테스트**

```csharp
[Test] public void SavesAsEnded_PlantingAfterCredits() => Assert.IsTrue(CoopRunStates.SavesAsEnded(CoopRunState.Planting, 120d));
[Test] public void SavesAsEnded_PlantingBeforeCredits() => Assert.IsFalse(CoopRunStates.SavesAsEnded(CoopRunState.Planting, 0d));
[Test] public void SavesAsEnded_Ended() => Assert.IsTrue(CoopRunStates.SavesAsEnded(CoopRunState.Ended, 0d));
[Test] public void SavesAsEnded_Cleared() => Assert.IsFalse(CoopRunStates.SavesAsEnded(CoopRunState.Cleared, 0d));
[Test] public void EndingSeconds_KeepsFirstFreeze() => Assert.AreEqual(100d, EndingClock.Freeze(100d, 140d));
[Test] public void EndingSeconds_FreezesNowWhenEmpty() => Assert.AreEqual(140d, EndingClock.Freeze(0d, 140d));
```

- [ ] **Step 2: 컴파일 오류 확인**
- [ ] **Step 3: 구현**. 다시 열 때 `HasSeenEnding`이면 이미 `Ended`로 복원되는지(`CoopRunSync` 복원 코드) 확인만.
- [ ] **Step 4: 전체 통과**
- [ ] **Step 5: 커밋** `feat: 크레딧이 시작되면 엔딩 본 것으로 저장`

### Task 5: 크레딧 화면과 진행

**Files:**
- Create: `Assets/_Project/Scripts/UI/Views/ICreditsView.cs`, `Assets/_Project/Scripts/UI/CreditsView.cs`(MonoBehaviour)
- Create: `Assets/_Project/Scripts/Editor/CreditsPanelBuilder.cs` (메뉴 `REROOT/Coop/Build Credits Panel`, `EndingPanelBuilder`처럼 프리팹 `Prefabs/UI/CreditsPanel` 저장 후 CoopScene HUD에 넣기; 글꼴은 엔딩 창과 같게)
- Create: `Assets/_Project/Scripts/Coop/CreditsRules.cs` (순수: `static bool IsRolling(EndingPhase _phase)` = Credits, `static bool ShouldEndEarly(EndingPhase _phase, bool _allVoted)` = Credits && allVoted)
- Create: `Assets/_Project/Scripts/Coop/ICreditsRoll.cs`, `Assets/_Project/Scripts/Coop/CreditsPresenter.cs` (`IStartable, IDisposable, ICreditsRoll`)
- Modify: `Assets/_Project/Scripts/Coop/CoopLifetimeScope.cs` (뷰 SerializeField, `RegisterEntryPoint<CreditsPresenter>().As<ICreditsRoll>()`)
- Modify: `Assets/_Project/Data/Localization/LocalizationTable_01_Default.asset` (Global Constraints의 번역 줄)
- Test: `Assets/_Project/Scripts/Editor/Tests/CreditsRulesTests.cs`

**Interfaces:**
- Consumes: Task 1 `EndingPhase.Credits`·`EndingTimeline`; Task 2 `ICoopCursor.SetMenuBlocked`/`OnBlockedEscape`; Task 3 `ICreditsSkip`; Task 4 `CoopRunSync.ServerBeginCredits()`, `ServerEnd()`
- `ICreditsView`: `void Show()`, `void Hide()`, `void SetScroll(float _progress)`(0 = 첫 줄이 화면 아래, 1 = 마지막 줄 "Thanks for playing"이 화면 가운데), `void SetSkipCount(int _votes, int _players)`
- `ICreditsRoll`: `ReadOnlyReactiveProperty<bool> IsRolling`
- `CreditsPresenter` 동작: 판이 Planting인 동안 `EveryUpdate`로 서버 시각 경과 → 단계. Credits에 들어서면 뷰 보이기·메뉴 막기·`IsRolling` true, 호스트는 `ServerBeginCredits()` 한 번. 매 프레임 `SetScroll(progress)`, `SetSkipCount(Votes, Players)`. `OnBlockedEscape` → `RequestSkip()`. 호스트는 `CreditsRules.ShouldEndEarly`면 `ServerEnd()`. Planting이 아니게 되면(Ended, 되돌리기) 뷰 숨기기·막기 풀기·`IsRolling` false·호스트 `ServerReset()`. Planting이 새로 시작될 때도 `ServerReset()`.

- [ ] **Step 1: 실패 테스트**

```csharp
[Test] public void IsRolling_OnlyInCredits() { Assert.IsTrue(CreditsRules.IsRolling(EndingPhase.Credits)); Assert.IsFalse(CreditsRules.IsRolling(EndingPhase.Hold)); Assert.IsFalse(CreditsRules.IsRolling(EndingPhase.Done)); }
[Test] public void ShouldEndEarly_OnlyWhenAllVotedInCredits() { Assert.IsTrue(CreditsRules.ShouldEndEarly(EndingPhase.Credits, true)); Assert.IsFalse(CreditsRules.ShouldEndEarly(EndingPhase.Credits, false)); Assert.IsFalse(CreditsRules.ShouldEndEarly(EndingPhase.Hold, true)); }
```

- [ ] **Step 2: 컴파일 오류 확인**
- [ ] **Step 3: 구현**, `REROOT/Coop/Build Credits Panel` 실행, 씬 저장
- [ ] **Step 4: 전체 통과, 콘솔 오류 없음**
- [ ] **Step 5: 커밋** `feat: 엔딩 크레딧 화면과 모두 ESC로 건너뛰기`

### Task 6: 크레딧 음악

**Files:**
- Modify: `Assets/_Project/Scripts/Audio/MusicId.cs` (맨 뒤 `Credits`)
- Modify: `Assets/_Project/Scripts/Coop/CoopSoundPresenter.cs` (`ICreditsRoll.IsRolling` true → `PlayMusic(MusicId.Credits)`, false로 바뀌면 `PlayMusic(MusicId.Forest)`)
- Modify: SoundLibrary 에셋 (Credits 곡 연결)

- [ ] **Step 1:** VARCO Sound 계정·가격 확인(`varco_account`) → **사용자에게 가격 알리고 승인받기**. 승인 시 잔잔하고 벅찬 피아노·현악 곡(약 60초, 루프 아님) 생성 → `Art/Varco/Audio/Music/Bgm_Credits_01`. 거절이면 Credits에 타이틀 곡 연결.
- [ ] **Step 2:** 위 Files 구현, 전체 테스트 통과
- [ ] **Step 3: 커밋** `feat: 크레딧 음악` (Art/Varco 파일은 커밋 안 함)

### Task 7: 문서와 플레이 확인

- [ ] **Step 1:** `Docs/ARCHITECTURE.md`(`EndingCinematicPresenter` 줄의 단계, `CreditsPresenter`·`CreditsSkipSync`·`ICreditsRoll`·`CreditsView` 줄, 세이브 줄의 엔딩 저장 시점), `Docs/GAME_DESIGN.md` 엔딩 줄, `CLAUDE.md` REROOT 줄(크레딧 단계) 고치기 → 커밋 `doc: 엔딩 크레딧 반영`
- [ ] **Step 2:** 사용자에게 알리고 플레이 모드: 호스트 → Dev/Clear Forest → Dev/Replay Planting → 크레딧이 올라가는지, ESC로 `1/1` 뒤 바로 엔딩 창, ESC 메뉴가 크레딧 중엔 안 열리고 뒤엔 열리는지, 캡처로 확인
- [ ] **Step 3:** 메모리 갱신
