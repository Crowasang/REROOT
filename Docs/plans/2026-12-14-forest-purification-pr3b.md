# 숲 정화 PR 3b: 씨앗 심기 엔딩 연출 계획

> 실행: superpowers:executing-plans(직접 실행, 끝에 한 번 검토). 단계는 체크박스(`- [ ]`).

**Goal:** 세계수가 쓰러지면 모든 화면이 까매졌다 밝아지고, 분쇄기 옆에서 마지막에 친 사람이 씨앗을 심고 나머지는 지켜본다. 싹이 트고 초록 물결이 숲 끝과 세계수까지 번진 뒤 엔딩 창이 뜬다.

**Architecture:** 판 상태에 `Planting`(연출 중)을 넣는다. 호스트가 세계수를 쓰러뜨리면 `Planting` + 심는 사람 + 시작 서버 시각을 퍼뜨리고, 모든 컴퓨터가 같은 시간표(`EndingTimeline`)를 서버 시각 기준으로 각자 재생한다(늦게 들어온 사람도 같은 장면). 플레이어 이동만 주인이 자기 캐릭터를 옮겨 NetworkTransform으로 퍼진다. 시간표가 끝나면 호스트가 `Ended`로 바꾸고 지금의 엔딩 창이 뜬다.

**Tech Stack:** Unity 6000.3 URP, NGO, VContainer, R3, UniTask, DOTween, NUnit EditMode.

**Spec:** `Docs/specs/2026-12-11-forest-purification-design.md` 3번(엔딩 연출) 3~6단계. 앞부분은 PR 3a(`Docs/plans/2026-12-14-forest-purification-pr3a.md`).

## Global Constraints

- `Update` 금지: 시간 흐름은 UniTask + DOTween, 매 프레임은 R3 `EveryUpdate`.
- 숫자는 SO(`EndingSettings`)에, 실행 중 SO 값 바꾸지 않기.
- 화면 글자 없음(새 글자 생기면 `LocalizationTable_01_Default`에 한국어).
- 전체 길이 20초 안팎. 연출 중 움직임·도끼질 막기, ESC 메뉴는 열린다.
- 세이브: 연출 중(`Planting`)은 "다 벴음"으로 저장(호스트가 나가면 다시 세계수를 벤다), `Ended`는 연출이 끝나 엔딩 창이 뜰 때.
- 심는 동작은 Unity에서 근육 값으로 새 클립(`Clip_Plant`)을 만든다(사용자 결정). 만들고 나서 캡처로 확인받는다.

## Review Focus

- 연출 중 심는 사람이 나가면: 연출은 이어지고 그 캐릭터와 손의 씨앗만 빠진다(씨앗은 심는 자리에 그대로 나타난다).
- 연출 중 늦게 들어온 사람: 서버 시각으로 지금 단계부터 본다. 플레이어 자리 배치는 들어온 순간 한 번.
- 연출 중 ESC → 나가기: 호스트면 세이브는 Cleared(세계수 다시 베기).
- 엔딩을 본 세이브를 다시 열면 연출 없이 정화된 숲(`Ended` 그대로).
- 개발 메뉴 Back To Playing: `Planting`에서도 되돌릴 수 있어야 한다(카메라·입력이 원래대로).

---

### Task 1: 판 단계 Planting과 세이브

**Files:** `CoopRunState.cs`(끝에 `Planting`), `CoopRunLedger.cs`, `CoopRunSync.cs`, `CoopWorldSaver.cs`, `EndingPresenter.cs`, `WorldTreeSync.cs`, 테스트 `CoopRunLedgerTests`, `EndingPresenterTests`, `CoopWorldSaverTests`(있으면, 없으면 계산을 Ledger로).

**Interfaces (Produces):**
- `CoopRunLedger.TryPlant()` Cleared→Planting, true 한 번. `TryEnd()`는 Planting→Ended로 바뀐다(나무 수 +1은 여기서).
- `ICoopRun.PlanterClientId : ReadOnlyReactiveProperty<ulong>`, `ICoopRun.PlantStartTime : ReadOnlyReactiveProperty<double>`(서버 시각, 초).
- `CoopRunSync.ServerPlant(ulong _planter)`, `ServerEnd()`(Planting에서만).
- 세이브: `IsCleared = State is Cleared or Planting`.

- [ ] 실패 테스트: `TryPlant_FromCleared_PlantsOnce`, `TryPlant_FromPlaying_False`, `TryEnd_FromPlanting_EndsOnce`, `TryEnd_FromCleared_False`, `Restore_Planting_BecomesCleared`(복원 값이 Planting이면 Cleared로), `EndingPresenter`: `PlantingToEnded_ShowsWithStats`, `ClearedToPlanting_DoesNotShow`.
- [ ] 구현: 위 Interfaces. `WorldTreeSync` 쓰러짐 → `_run.ServerPlant(LastHitter)`. Dev 메뉴 Back To Playing은 Planting도 받는다.
- [ ] 전체 테스트 통과, 커밋 `feat: 세계수가 쓰러지면 연출 단계(Planting)로`.

### Task 2: 엔딩 설정과 시간표·자리 계산

**Files:** 새 `Data/EndingSettings.cs` + `Data/Coop/EndingSettings_01_Default.asset`, 새 `Coop/EndingTimeline.cs`, `Coop/EndingStage.cs`, 테스트 `EndingTimelineTests`, `EndingStageTests`.

**Interfaces (Produces):**
- `EndingSettings`: 까매지기 0.8초, 검은 화면 0.6초, 밝아지기 0.8초, 걷기 2.5초(4m), 심기 2.2초, 싹 2초, 물결 9초, 마지막 머묾 1.5초(합 약 19.4초), 심는 자리 = 분쇄기에서 (앞 4m, 옆 3m), 지켜보는 사람 간격 1.6m·심는 자리에서 3m, 카메라 처음 자리(심는 자리 기준 앞 9m·높이 3m), 끝 자리(높이 120m·뒤 160m).
- `EndingPhase` enum: `FadeOut, Black, FadeIn, Walk, Plant, Sprout, Ring, Hold, Done`.
- `EndingTimeline(EndingSettings)`: `Phase PhaseAt(double _elapsed)`, `float ProgressAt(double _elapsed)`(그 단계 안 0~1), `float TotalSeconds`.
- `EndingStage`: `static Vector3 PlantPoint(Vector3 _grinder, Vector3 _grinderForward, EndingSettings)`, `static Vector3 PlanterStart(...)`(심는 자리에서 걷기 거리만큼 뒤), `static Vector3 WatcherSpot(Vector3 _plant, Vector3 _facing, int _index, EndingSettings)`(심는 자리 앞쪽 반원, 0,1,2 → 가운데·좌·우), `static float RingEndRadius(Vector3 _center, Vector3 _worldTree, float _mistRadius)`.

- [ ] 실패 테스트: 단계 경계(0 → FadeOut, 합계 → Done, 각 경계 직후 다음 단계), 진행도 0/0.5/1, 음수 경과는 FadeOut 0, `WatcherSpot` 셋이 서로 1.6m 이상 떨어짐·심는 자리에서 3m, `RingEndRadius`가 세계수 너머(거리 + 안개 반지름).
- [ ] 구현, 테스트 통과, 커밋 `feat: 엔딩 연출 시간표와 자리 계산`.

### Task 3: 심는 동작 클립

**Files:** 새 에디터 스크립트 `Editor/PlantClipBuilder.cs`(메뉴 `REROOT/Coop/Build Plant Clip`), 새 `Animations/Player/Clip_Plant.anim`, `PlayerAnimator.controller` Action 레이어에 `Plant` 상태, `CoopPlayerAnimator.PlayPlant(Animator)`(공개: `PlayPlantOnBody()`).

- [ ] 키 자세(근육 값, 휴머노이드): 0% 서기 → 35% 쪼그려 앉기(엉덩이 내림, 무릎 굽힘, 상체 앞으로) → 55% 오른손을 땅으로 뻗기 → 75% 손 거두기 → 100% 일어서기. `HumanPoseHandler`로 키를 만들고, 서기 자세는 지금 Idle 첫 프레임에서 읽는다. 루트 높이(RootT.y)도 키로 넣어 몸이 내려가게.
- [ ] 캡처(0/35/55/75%, 옆·앞)로 무릎이 땅을 뚫지 않고 손이 땅에 닿는지 확인 → 사용자에게 보여 주기.
- [ ] 커밋 `feat: 쪼그려 씨앗 심는 동작 클립`.

### Task 4: 플레이어 연출 모드

**Files:** `CoopPlayer.cs`, 테스트 없음(네트워크 동작, 계산은 Task 2).

**Interfaces (Produces):**
- `CoopPlayer.EnterCinematic()`: 주인만. 입력 끄기, 1인칭 카메라·팔 끄기, 내 몸 그리기(그림자만 → 켬), 물리 멈춤(kinematic).
- `CoopPlayer.ExitCinematic()`: 되돌리기.
- `CoopPlayer.CinematicPlace(Vector3 _position, Vector3 _lookAt)`: 주인만, 순간이동 + 몸 방향.
- `CoopPlayer.CinematicWalkAsync(Vector3 _to, float _seconds, CancellationToken)`: 주인만, 위치를 DOTween으로 옮긴다(몸 애니는 위치 변화로 걷기).
- `CoopPlayer.BodyRightHand : Transform`(씨앗을 붙일 손).

- [ ] 구현, 컴파일·전체 테스트 통과, 커밋 `feat: 플레이어 연출 모드(조작 막기, 내 몸 보이기, 연출 이동)`.

### Task 5: 엔딩 연출 재생

**Files:** 새 `Coop/EndingCinematicPresenter.cs`(엔트리 포인트, 모든 컴퓨터), 새 `UI/Views/IScreenFadeView.cs` + `UI/ScreenFadeView.cs`(HUD 캔버스 맨 위 검은 판, CanvasGroup), 새 `Coop/EndingCinematicView.cs`(씬: 연출 카메라, 씨앗, 싹), `ForestPurifier.cs`(물결 진행에 맞춰 안개·하늘도 맑게: `SetRingProgress(float _radius, float _cleanFactor)` 또는 `SetRingRadius` + 끝 반지름), `CoopLifetimeScope.cs`.

**흐름(서버 시각 경과 = `NetworkManager.ServerTime.Time - PlantStartTime`):**
- FadeOut: 검은 판 0→1. Black: 그동안 자리 배치(심는 사람은 `PlanterStart`, 나머지 `WatcherSpot`, 모두 심는 자리를 봄) + 모두 `EnterCinematic`, 연출 카메라 켜기(처음 자리, 심는 자리를 봄), 씨앗을 심는 사람 오른손에 붙임(없으면 숨김).
- FadeIn: 1→0. Walk: 심는 사람이 `CinematicWalkAsync`로 심는 자리 앞까지. Plant: 심는 동작(모든 화면에서 그 사람 몸에 `PlayPlant`), 55%에 씨앗을 땅에 내려놓음.
- Sprout: 싹 크기 0→1(DOTween, 살짝 튕김). Ring: 카메라가 끝 자리로 빠지고 `SetRingRadius(0 → RingEndRadius)`, 안개·하늘도 같은 비율로 맑아짐. Hold: 머묾.
- Done: 호스트가 `ServerEnd()` → `Ended` → 엔딩 창(지금 그대로). 모두 `ExitCinematic`, 연출 카메라 끄기, 싹은 그대로 남김.
- 늦게 들어온 사람: 경과가 Black 이후면 검은 판 없이 그 단계부터(걷기·심기 중간이면 끝 상태로 놓고 이어서).
- Back To Playing(개발용)으로 Planting이 풀리면 즉시 정리(카메라·입력·물결 0).

- [ ] 연출 계산이 늘면 Task 2 클래스에 넣고 테스트 추가.
- [ ] 구현, 컴파일·전체 테스트 통과, 커밋 `feat: 씨앗 심기 엔딩 연출`.

### Task 6: 씬 배치·문서

- [ ] `CoopScene`: `EndingCinematic`(카메라 꺼 둠, AudioListener 없음), 씨앗(빛나는 작은 구, `Mat_03_WorldTreeMark` 재사용), 싹(둥근 로우폴리: 캡슐 줄기 + 납작한 구 잎 2장, 초록 재질 `Mat_04_Sprout`, 처음엔 크기 0), HUD 캔버스에 `ScreenFade`, 스코프 연결, `EndingSettings` 연결.
- [ ] 문서: ARCHITECTURE(새 클래스·상태·세이브), GAME_DESIGN 엔딩 줄, CLAUDE.md REROOT 줄. 커밋 `doc: ...`.

### Task 7: 확인

- [ ] 전체 테스트, 콘솔 오류 없음.
- [ ] 최종 검토(새 눈 하나).
- [ ] 사용자 플레이: Clear Forest → Warp → 세계수 10번 → 연출 → 엔딩 창. 끝나면 Back To Playing.
