# Tab 강화창 카드 UI (짧은 설계)

플레이 테스트 목록 8(가독성), 16(글자 강제 줄바꿈), 17(탭 나누기), 18(탭+카드+왼쪽 설명·구매), 25(벤 나무 %).
씨앗(REROOT) 창은 다음 PR.

## 왜
가로 스크롤 트리는 노드가 작아 글자가 줄바꿈되고 무엇을 살지 한눈에 안 보인다. 사용자가 보여 준 참고 화면처럼 탭 + 카드 목록 + 왼쪽 상세로 바꾼다(배치·구조만 참고, 색·그림은 REROOT 스타일).

## 정한 것
| 항목 | 내용 |
|---|---|
| 카드 단위 | 강화 에셋(단계)마다 한 장. 카드마다 레벨 `0/3`. 선행을 안 산 단계는 자물쇠 카드 "Requires ○○" |
| 탭 | 도끼(강철 도끼날 Steel Edge, 거인의 도끼 Giant's Axe, 질풍 베기 Gale Swing, 긴 자루 Long Handle, 충격파 Shockwave, 약점 포착 Weak Spot, 치명적인 일격 Lethal Blow, 연속 베기 Double Chop) · 스킬 Skills(파편 폭발 Splinter Burst, 파편 확산 Splinter Spread, 부메랑 도끼 Boomerang Axe, 뇌운 소환 Storm Call) · 운반(대형 배낭 Large Pack, 거대 배낭 Giant Pack, 질주 장화 Sprint Boots, 워프 가속 Warp Boost, 뿌리 회수 Root Recall → 굵은 뿌리 Thick Roots(양) · 빠른 뿌리 Quick Roots I~III(간격) → 완전 회수 Full Recall(두 갈래 끝), 신속 투입 Rapid Feed) · 분쇄·돈(분쇄기 과부하 Grinder Overdrive, 최상급 목재 Prime Timber, 풍작 Rich Harvest, 행운의 나무꾼 Lucky Lumberjack). 치명타·연속 베기는 도끼 탭(사용자 결정). 탭 이름은 "스킬"(사용자 결정). 이름은 효과를 되풀이하지 않는 짧은 게임 이름(의성어·말장난 없이) |
| 범위 글 | 긴 자루·충격파·씨앗 넓은 베기의 효과 글은 모두 "공격 범위 +N"(휘두르기 폭·닿는 거리를 따로 적지 않음, 사용자 결정). 잠긴 카드를 눌러도 왼쪽에 효과를 보여 주고 구매 버튼 자리에 "OO 구매 시 공개"(사용자 결정) |
| 씨앗 탭 | Tab 창 마지막 탭. 씨앗 강화 24개를 카드로 보여 주고, 씨앗만 있으면 언제든 산다("구매  씨앗 N개", 사용자 결정). 환생 화면에서도 산다. 목재 강화가 씨앗 강화를 먼저 사야 열리면 "OO(씨앗) 구매 시 공개"(사용자 요청: 워프 가속이 요구하는 목재 워프를 찾을 수 있게) |
| 탭 배지 | 그 탭에서 지금 살 수 있는(Affordable) 카드 수. 0이면 숨김 |
| 위쪽 | 팀 돈, 숲 전체 벤 나무 %(`IForest.FelledCount` / `CoopSettings.TreeGoal`, 내림), 닫기 |
| 오른쪽 | 카드 2열 격자(세로 스크롤): 아이콘, 이름, 레벨(1/3), 효과 한 줄, 비용. 다 사면 "MAX". 잠기면 효과 줄 자리에 "○○ 구매 시 공개"(레벨 점은 뺐다: 레벨 글자로 충분) |
| 왼쪽 | 고른 카드의 큰 아이콘, 이름, 설명, 레벨, 구매 버튼(사는 건 이 버튼으로만). 아래에 REROOT 카드(지금 그대로) |
| 구매 흐름 | 그대로: 구매 버튼 → `OnNodeClicked` → `ITeamUpgrades.RequestPurchase`(호스트가 산다) |
| 아이콘 | 아직 없음. 탭 색 동그라미로 대신, 나중에 VARCO 그림으로 바꿔 끼움 |

## 안 하는 것
- "모두 자동 구매", "다 산 강화 숨기기"(사용자: 필요 없음)
- 씨앗 창(`RerootPanel`)은 지금 트리 그대로. `UpgradeTreeView`·`UpgradeNodeView`는 씨앗 창이 계속 쓴다.

## 만드는 방법
- 데이터: `UpgradeCategory`(None, Axe, Skill, Carry, Grinder) 추가, `UpgradeData._category`. 목재 강화 52개에 값을 넣고, `UpgradeTreeValidator`가 분류 없는 목재 강화를 잡는다.
- 계산(테스트 먼저): `ForestProgress.Percent(felled, goal)`(내림, goal 0이면 0), 탭 배지 개수 `UpgradeTabBadge.Count(states, category)`.
- 뷰: `CoopUpgradePanel`이 트리 대신 `UpgradeCardGrid`(탭·카드·상세)를 쓴다. 새 `UpgradeCardView`(카드 하나). `ICoopUpgradeView`에 `SetForestProgress(long felled, long goal)` 추가.
- 프레젠터: `IForest`를 받아 열 때와 나무가 쓰러질 때(0.25초마다 모아서) 진행도를 보낸다.
- 빌더: `REROOT/Coop/Build Upgrade Panel`을 새 배치로 다시 짠다(카드는 빌더가 탭마다 카탈로그 순서대로 프리팹에 놓는다. 지금 트리 노드처럼).
- 새 화면 글자는 `LocalizationTable_01_Default`에 한국어를 넣는다.
