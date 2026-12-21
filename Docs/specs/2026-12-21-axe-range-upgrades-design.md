# 강화 개편: 도끼는 범위

## 왜

- 지금은 공격력·나무 체력·목재 보상이 거리에 맞춰 함께 올라서, 숫자는 커져도 느낌이 비슷하다.
- 원하는 것: 도끼를 바꿀 때마다 한 번에 쓰러지는 나무 수가 확 늘고, 나무를 절반쯤 베었을 때 강화를 다 사서 남은 숲을 쓸어버린다.

## 목표

| 항목 | 목표 | 계산값(아래 가격) |
|---|---|---|
| 엔딩(4명) | 1.9시간쯤 | 1.9시간 |
| 강화를 다 사는 때(4명) | 나무 50%쯤 | 나무 55% |
| 엔딩(3명 / 2명 / 1명) | 한 명 줄 때마다 약 50% 늘어남 | 2.5 / 3.5 / 5.7시간 |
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

| 도끼 | 사는 때(4명) | 베는 반지름 | 한 번에 |
|---|---|---|---|
| 처음 도끼 | 0분 | 0.3m | 1그루 |
| Tempered Axe | 12분 | 3.4m | 3그루 |
| Double-Bit Axe | 46분 | 7m | 14그루 |
| Glacier Axe | 87분 | 11m | 32그루 |
| Worldroot Axe | 113분 | 18m | 86그루 |

- 반지름은 그때까지 산 Long Handle과 씨앗 강화 Wide Cut을 더한 값이다. 둘은 한 칸에 범위 +5%로 낮춘다. 도끼가 주인공이다.
- 세계수는 지금처럼 강화 없이 기본 범위로 친다.

### 치명타는 크게 베기

나무가 모두 한 방이면 치명타 피해는 쓸모가 없다. 그래서 치명타가 뜨면 그 휘두르기 전체가 넓어진다.

- 휘두를 때 한 번 굴리고, 뜨면 넓이가 치명타 배수만큼 커진다(반지름은 배수의 제곱근만큼).
- Weak Spot I·II는 확률 +5%씩, Lethal Blow는 배수 +0.5씩.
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

| 때(4명) | 강화와 가격 |
|---|---|
| 0~10분 | Steel Edge I 260, II 2,700 · Large Pack I 270 · Grinder Overdrive I 260, II 3,600 · Prime Timber I 370 · Sprint Boots I 270 · Bigger Logs 270 · Gale Swing I 370 · Long Handle I 810 · Weak Spot I 1,100 |
| 10~30분 | Tempered Axe 7,500 · Prime Timber II 1.1만, III 14만 · Lucky Lumberjack I 1.1만 · Rapid Feed 3.3만 · Large Pack II 6.1만 · Crew I 6.6만 · Sprint Boots II 7.1만 · Splinter Burst I 11만 · Grinder Overdrive III 13만 |
| 30~60분 | Gale Swing II 17만 · Root Recall 28만 · Long Handle II 48만 · Crew Axe I 120만 · Double-Bit Axe 200만 · Boomerang Axe 220만 · Warp Boost I 240만 · Grinder Overdrive IV 240만 · Weak Spot II 250만 · Storm Call 260만 · Large Pack III 260만 · Crew II 280만 |
| 60~100분 | Prime Timber IV 300만 · Sprint Boots III 320만 · Crew Axe II 360만 · Lucky Lumberjack II 380만 · Lethal Blow 410만 · Crew III 500만 · Glacier Axe 510만 · Grinder Overdrive V 510만 · Thick Roots 520만 · Long Handle III 530만 · Quick Roots I 540만 · Splinter Burst II 540만 · Gale Swing III 550만 · Quick Roots II 550만 · Crew IV 550만 · Crew Axe III 550만 |
| 100분~ | Prime Timber V 570만 · Grinder Overdrive VI 570만 · Warp Boost II 570만 · Crew Axe IV 570만 · Giant Pack 580만 · Full Recall 920만 · Crew V 1,200만 · Splinter Spread 1,200만 · Worldroot Axe 1,400만 · Crew Axe V 1,500만 · Quick Roots III 1,500만 · Cleansing Wave 1,600만 |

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

- **다 산 뒤 엔딩까지 3분쯤이다.** 마지막 도끼, 일꾼, 정화의 물결이 겹쳐 남은 45만 그루가 금방 사라진다. 쓸어버리는 시간을 늘리려면 가격이 아니라 마지막 강화의 세기를 낮춰야 한다.
- 가격은 계산으로 잡은 출발점이다. 플레이해 보고 고친다.
