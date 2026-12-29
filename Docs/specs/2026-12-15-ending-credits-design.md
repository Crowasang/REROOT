# 엔딩 크레딧 설계 (F 묶음, 26번)

## 왜

백만 그루를 다 베고 씨앗을 심은 뒤 "이걸 다 했네" 하는 뿌듯함과 쾌감이 남게 한다. 크레딧은 이름 목록보다 그 기분을 마무리하는 마지막 장면이다. 1인 개발이라 만든 사람은 한 명이고, 쓴 엔진·라이브러리·글꼴·도구 출처를 함께 밝힌다(스팀 출시).

## 목표 / 안 하는 것

| 목표 | 안 하는 것 |
|---|---|
| 씨앗 심기 연출이 끝나면 크레딧이 자동으로 올라간다 | 엔딩 창의 "크레딧" 버튼(B안) |
| 모두 같은 순간에 같은 줄을 본다 | 크레딧 전용 씬 |
| 모두 ESC를 누르면 다 같이 건너뛴다 | 한 사람만 혼자 건너뛰기 |
| 오른쪽 아래에 `ESC 건너뛰기 누른 수/접속 수` | 표 취소 |

망치는 것: 크레딧 도중 호스트가 나가 세계수를 다시 베야 하는 것, 건너뛰기를 다 눌렀는데 안 끝나는 것.

## 방법 (사용자가 고름: 2)

| 방법 | 장단 | 결정 |
|---|---|---|
| 1. 판이 끝난 뒤 각자 화면에서 크레딧 | 건너뛰기 쉬움, 화면마다 따로 | 안 함 |
| 2. 연출 시간표에 크레딧 단계 | 모두 같이 봄, 건너뛰기는 투표 | **고름** |
| 3. 크레딧 전용 씬 | 멀티 연결 중 씬 전환이 복잡, 숲 장면 잃음 | 뺌 |

## 정한 것

- **흐름**: 씨앗 심기 연출 `Hold` 다음에 `EndingPhase.Credits`(약 40초, `EndingSettings`). 카메라는 끝 장면(초록 숲 위)에 머물고 이름이 아래에서 위로 올라간다. 마지막 줄 "Thanks for playing". 시간이 다 되거나 모두 건너뛰면 호스트가 `ServerEnd` → 지금처럼 엔딩 창.
- **건너뛰기 투표**: 크레딧 중 ESC = 내 표(서버로 요청, 서버가 접속한 사람 id로 모음). 한 번 누르면 취소 안 됨. 크레딧 중에는 ESC 메뉴가 열리지 않는다. 표시: 오른쪽 아래 `ESC 건너뛰기 1/3`(앞 = 표를 낸 접속자 수, 뒤 = 지금 접속자 수). 누가 나가면 두 숫자 모두 다시 세고, 남은 사람이 모두 냈으면 바로 끝난다. 늦게 들어온 사람은 크레딧 중간부터 보고 표도 낼 수 있다.
- **세이브**: 크레딧이 시작되면 호스트가 "엔딩 봄"(`HasSeenEnding`, 걸린 시간)을 저장한다. 크레딧 도중 호스트가 나가면 다시 열 때 정화된 숲에서 이어진다(엔딩 창 없이, 지금 규칙과 같음).
- **크레딧 내용**(2026-12-15 사용자 인터뷰로 정함, 내용은 `CreditsPanelBuilder.CREDITS`, 역할 제목은 한국어 번역 표에도):
  - REROOT
  - GAME DIRECTOR, GAME DESIGN, PROGRAMMING: Crowasang
  - ART & GRAPHICS: CHARACTER DESIGN, 3D MODELING, ENVIRONMENT ART, ANIMATION, UI DESIGN, VISUAL EFFECTS 모두 Crowasang
  - MUSIC & SOUND DESIGN, QUALITY ASSURANCE: Crowasang
  - ENGINE: Unity / TOOLS: VARCO, Blender (에셋은 모두 VARCO, 역할에는 이름만)
  - OPEN-SOURCE LIBRARIES, FONTS: 각 LICENSE·OFL 원문의 저작권 줄 그대로(NuGetForUnity는 에디터 전용이라 뺌)
  - SPECIAL THANKS: And you, for playing.
  - THANK YOU FOR PLAYING / The forest remembers you. / © 2026 Crowasang
- **음악**: 크레딧용 새 곡을 VARCO Sound로 뽑기 전에 가격을 확인해 사용자에게 알린다. 안 뽑으면 타이틀 음악.

## 빌더에게 맡기는 것

글꼴 크기·줄 간격·올라가는 속도, 화면 구성(빌더 메뉴로 만드는 UI), 투표를 둘 NetworkObject(기존 `CoopRunSync`에 붙일지 새로 만들지), 테스트로 나눌 순수 계산(남은 크레딧 시간, 모두 냈는지).
