# 튜토리얼 퀘스트 구현 계획

**목표:** 팀이 같이 진행하는 3단계 튜토리얼(나무 베기 → 분쇄기 넣기 → 강화 사기)을 오른쪽 위에 보이고, 단계마다 팀 돈 보상을 준다.

**구조:** 순수 `TutorialLedger`가 규칙, 씬 NetworkObject `TutorialSync`(서버)가 숲·분쇄기·강화 신호를 세어 NetworkVariable로 나누고 돈을 넣는다. HUD는 `CoopHudPresenter`가 그린다.

**설계:** `Docs/specs/2026-12-15-tutorial-quest-design.md`

## 지킬 것
- Update 금지, 수치는 SO, 화면 글은 영어 + 번역표 한국어, 새 파일 = 타입 하나.
- 서버만 돈을 넣는다(`IWallet.AddWood`). 클라이언트는 보기만.

## 리뷰 초점
- 늦게 들어온 사람: 지금 단계·진행이 바로 보이는지(NetworkVariable).
- 세이브를 다시 열 때: 끝낸 단계가 다시 나오지 않고 진행 수가 이어지는지.
- REROOT: 분쇄기 비우기(목재 줄어듦)를 넣기로 세지 않는지, 강화 레벨 0으로 돌아가는 것을 구매로 세지 않는지.
- 다 끝난 뒤: 더 세지 않고 보상도 없는지.
- 엔딩 연출·크레딧 중 숨김.

---

### Task 1: 규칙(TutorialLedger)과 데이터

**파일:** 만들기 `Scripts/Coop/TutorialGoal.cs`(enum `FellTrees, FeedWood, BuyUpgrade`), `Scripts/Coop/TutorialStep.cs`([Serializable] `Goal`, `Target`(int), `Reward`(long), `Text`(string)), `Scripts/Data/TutorialSettings.cs`(SO, `IReadOnlyList<TutorialStep> Steps`), `Scripts/Coop/TutorialLedger.cs`, 테스트 `Scripts/Editor/Tests/TutorialLedgerTests.cs`.

**만드는 것:**
- `TutorialLedger(IReadOnlyList<TutorialStep> _steps)`
- `int StepIndex`, `int Progress`, `bool IsDone`, `TutorialStep Current`(끝나면 null), `int StepCount`
- `void Restore(int _stepIndex, int _progress)` — 범위 밖은 잘라 넣음
- `long Record(TutorialGoal _goal, int _amount)` — 지금 단계 목표와 같으면 진행을 더하고, 목표에 닿으면 보상을 돌려주고 다음 단계(진행 0, 넘친 양은 버림). 아니면 0.

**테스트:** 맞는 목표만 센다 / 다른 목표는 무시 / 목표에 닿으면 보상·다음 단계 / 다 끝나면 0·무시 / Restore 자르기 / 단계 없으면 처음부터 끝.

### Task 2: 세이브와 서버 동기화(TutorialSync)

**파일:** 고치기 `Core/Save/CoopWorldData.cs`(`TutorialStep`, `TutorialProgress`, Clone), `Coop/CoopWorldSaver.cs`(Capture에서 `ITutorial` 값 저장), `Coop/CoopLifetimeScope.cs`(SO·컴포넌트 등록); 만들기 `Coop/ITutorial.cs`, `Coop/TutorialSync.cs`.

- `ITutorial`: `ReadOnlyReactiveProperty<int> StepIndex`, `Progress`; `IReadOnlyList<TutorialStep> Steps`; `Observable<long> OnRewarded`(모든 화면, 마지막 단계면 StepIndex가 Steps.Count).
- `TutorialSync`(NetworkBehaviour): 서버는 스폰 때 세이브에서 Restore, 신호 구독 — `IForest.OnTreeFelled`(1그루씩), `IGrindZone.StoredView` 늘어난 양, `IUpgradeService.OnLevelChanged`(레벨 > 0일 때 1). 보상은 `IWallet.AddWood` 뒤 ClientRpc로 알림. 단계가 바뀌면 저장을 한 번 요청하지 않는다(자동 저장·나가기 저장으로 충분).
- 테스트: `CoopWorldData` Clone이 두 값을 옮기는지(기존 테스트 파일에 추가).

### Task 3: HUD

**파일:** 고치기 `UI/Views/ICoopHudView.cs`(`SetTutorial(bool _isVisible, int _stepNumber, int _stepCount, string _task, int _progress, int _target, long _reward)`, `ShowTutorialReward(long _reward, bool _isLast)`), `UI/CoopHud.cs`, `Coop/CoopHudPresenter.cs`(ITutorial·ICoopRun·로컬 플레이어로 보임 결정, 글은 `ILocalizationService`), 테스트 가짜 뷰들, 씬(오른쪽 위 칸 + 보상 글, `TutorialSync` 오브젝트), 번역표.

- 보임: 내 플레이어 있음 && 단계 남음 && 판 상태가 Planting·Ended 아님.
- 글: "Tutorial {0}/{1}", 단계 글, "{0} / {1}", "Reward {0}", 끝나면 "Tutorial complete!", 보상 "+{0}".

### Task 4: 문서·확인
- CLAUDE.md 표에 한 줄, ARCHITECTURE, GAME_DESIGN.
- 전체 EditMode 테스트, 콘솔 오류 0, 플레이로 세 단계 확인(플레이 모드 전 사용자에게 알림).
