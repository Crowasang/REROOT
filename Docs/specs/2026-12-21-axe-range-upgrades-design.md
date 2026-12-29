# 강화 개편: 도끼는 범위

## 왜

- 지금은 공격력·나무 체력·목재 보상이 거리에 맞춰 함께 올라서, 숫자는 커져도 느낌이 비슷하다.
- 원하는 것: 도끼를 바꿀 때마다 한 번에 쓰러지는 나무 수가 확 늘고, 나무를 절반쯤 베었을 때 강화를 다 사서 남은 숲을 쓸어버린다.

## 목표

| 항목 | 목표 | 계산값(아래 가격) |
|---|---|---|
| 엔딩(4명) | 1.9시간쯤 | 1.9시간 |
| 강화를 다 사는 때(4명) | 처음엔 나무 50%쯤 → 쓸어버리는 시간이 짧아 더 앞으로 | 나무 14% |
| 엔딩(3명 / 2명 / 1명) | 한 명 줄 때마다 약 50% 늘어남 | 2.5 / 3.7 / 6.2시간 |
| 골드 강화를 못 사고 기다리는 시간(4명) | 짧게 | 가장 길 때 3분 |

계산은 살 수 있는 것 중 가장 싼 강화를 바로 사고 쉬지 않고 벤다고 본다. 실제 플레이는 더 오래 걸린다.

## 규칙

### 나무

- 체력과 목재는 거리와 상관없이 같다. 멀수록 오염된 겉모습만 바뀐다(`CorruptedTreePicker`는 그대로).
- `CoopSettings`의 거리당 단단함과 제곱 증가를 0으로 한다. 거리 계산 코드(`TreeHardness`)는 더 쓰는 곳이 없으면 지운다.
- 유물은 처음 닿을 때 3대쯤 맞도록 체력 배수를 다시 잡는다.

### 공격력은 초반에 끝

- Steel Edge I·II만 남긴다. 4명 기준 10분쯤이면 다 사고, 그때부터 숲 나무는 한 방이다.
- 도끼에 붙어 있던 공격력·공격 속도는 뺀다. 도끼는 범위만 올린다.

### 도끼는 범위

범위는 골드로 사는 긴 자루(Long Handle)와 도끼, 둘 다로 넓어진다(사용자 결정). 둘은 곱해진다.

| 도끼 | 범위 강화 | 사는 때(4명) | 베는 반지름 | 빽빽한 숲에서 한 번에(플레이로 잰 값) |
|---|---|---|---|---|
| 처음 도끼 | — | 0분 | 0.4m | 1그루 |
| Tempered Axe | +500% | 17분 | 2.7m | 4그루 |
| Double-Bit Axe | +600% | 66분 | 6.7m | 30그루 |
| Glacier Axe | +700% | 100분 | 12.6m | 92그루 |
| Worldroot Axe | +800% | 105분 | 18m | 171그루 |

- Long Handle I~III은 한 칸에 +10%(3칸씩), 씨앗 강화 Wide Cut은 +5%씩.
- 이어서 휘두르면 앞으로 나아간 만큼만 새 나무가 닿아 한 번에 10~35그루쯤이다.
- 세계수는 지금처럼 강화 없이 기본 범위로 친다.

### 치명타는 크게 베기

나무가 모두 한 방이면 치명타 피해는 쓸모가 없다. 그래서 치명타가 뜨면 그 휘두르기 전체가 넓어진다.

- 휘두를 때 한 번 굴리고, 뜨면 넓이가 치명타 배수만큼 커진다(반지름은 배수의 제곱근만큼).
- Weak Spot I·II는 Big Swing I·II(확률 +5%씩), Lethal Blow는 Giant Swing(배수 +0.5씩)으로 이름을 바꾼다.
- 유물은 지금처럼 치명타 피해도 받는다.

### 도끼 던지기

날아가는 도끼의 폭을 지금 베는 반지름과 같게 한다(최소 1.2m). 그대로 두면 후반에 휘두르기보다 약하다.

### 없애는 강화 8개

| 강화 | 이유 |
|---|---|
| Steel Edge III·IV, Giant's Axe I·II | 공격력이 더 필요 없다 |
| Double Chop I·II | 한 방이면 두 번 칠 일이 없다 |
| Shockwave I·II | 범위는 도끼가 맡는다 |

골드 강화는 69개에서 61개가 된다. `StatType`은 번호로 저장되므로 지우지 않는다. 씨앗 강화는 개수와 가격이 그대로다.

## 가격

첫 칸 값이다. 여러 칸짜리는 지금처럼 칸마다 1.5배.

| 가격대(골드) | 강화와 첫 칸 값 |
|---|---|
| ~1만 | Steel Edge I 260 · Grinder Overdrive I 260 · Large Pack I 270 · Sprint Boots I 270 · Bigger Logs 270 · Prime Timber I 370 · Gale Swing I 370 · Long Handle I 810 · Big Swing I 1,100 · Steel Edge II 2,700 · Grinder Overdrive II 8,600 |
| 1만~55만 | Tempered Axe 4.2만 · Prime Timber II 6.9만 · Lucky Lumberjack I 6.9만 · Rapid Feed 13만 · Large Pack II 20만 · Crew I 20만 · Sprint Boots II 21만 · Splinter Burst I 27만 · Grinder Overdrive III 30만 · Double-Bit Axe 30만 · Prime Timber III 32만 · Gale Swing II 36만 · Root Recall 48만 · Long Handle II 50만 |
| 55만~85만 | Crew Axe I 58만 · Boomerang Axe 68만 · Large Pack III 71만 · Big Swing II 71만 · Storm Call 71만 · Warp Boost I 71만 · Grinder Overdrive IV 71만 · Prime Timber IV 74만 · Crew II 74만 · Sprint Boots III 77만 · Lucky Lumberjack II 80만 · Crew Axe II 80만 · Giant Swing 83만 |
| 85만~100만 | Thick Roots 89만 · Crew III 89만 · Glacier Axe 89만 · Grinder Overdrive V 89만 · Prime Timber V 92만 · Gale Swing III 92만 · Long Handle III 92만 · Splinter Burst II 92만 · Quick Roots I 92만 · Quick Roots II 92만 · Warp Boost II 92만 · Crew IV 92만 · Crew Axe III 92만 · Crew Axe IV 92만 · Grinder Overdrive VI 92만 · Giant Pack 95만 |
| 그 위 | Full Recall 110만 · Splinter Spread 120만 · Crew V 120만 · Worldroot Axe 130만 · Quick Roots III 140만 · Crew Axe V 140만 · Cleansing Wave 1,000만 |

## 바뀌는 곳

| 곳 | 할 일 |
|---|---|
| `Data/Upgrades/Coop`, `UpgradeCatalog_02_Coop` | 8개 삭제, 가격·효과·설명 수정 |
| `CoopSettings`, `Forest` | 거리당 체력·목재 증가 없앰 |
| `RelicSettings` | 유물 체력 배수 다시 계산 |
| `FirstPersonAttack` | 휘두르기마다 크게 베기 한 번 굴림(계산은 순수 클래스 + 테스트), 두 번 치기 제거 |
| `AxeThrowSkill` | 도끼 폭을 베는 반지름에 맞춤 |
| `CoopUpgradePanel`, `LocalizationTable` | 강화 창 다시 만들기, 영어·한국어 설명 |
| 문서 | `GAME_DESIGN.md`, `ARCHITECTURE.md`, `CLAUDE.md` |

- 저장: 없앤 강화의 레벨은 버려지고, 골드는 돌려주지 않는다. 이미 다 산 세이브로는 새 흐름을 볼 수 없으니 New Game으로 확인한다.
- 프레임: 후반에는 휘두를 때마다 수십~수백 그루가 쓰러진다. 만든 뒤 후반 상태로 재 본다.

## 알아둘 점

- **쓸어버리는 시간(2026-12-21 사용자 의견으로 고침).** 처음 값은 다 산 뒤 2분 만에 끝났다. 한 번에 쓰러지는 수는 그대로 두고, 강화를 나무 14%에서 다 사게 초중반 가격은 올리고 후반 가격은 낮추고, 파편 한도를 200 → 60그루, 일꾼의 공격 범위를 절반(`CrewSettings.AttackRadiusShare`)으로 줄였다. 계산으로 4명 4.9분, 3명 6.4분, 2명 9분, 1명 16분. 정화의 물결은 범위 120m와 쿨타임 10초 그대로 둔다(사용자 결정: 자주 쓸어버리는 게 더 시원하다). 4명이면 물결이 속도의 절반이라 물결을 그대로 두면 5분쯤이 한계다. 에디터에서 잰 값은 쿨타임 20초로 혼자 쉬지 않고 베면 1초에 884그루였다.
- 정화의 물결은 잠금이 없다. 1,000만이면 이것만 모아도 엔딩이 2분쯤 빨라지는 정도다.
- 가격은 계산으로 잡은 출발점이다. 플레이해 보고 고친다.
