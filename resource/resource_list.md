# RE:SPEAR 리소스 목록

런타임의 기준 폴더는 실행 파일 옆의 `Assets/`다. 원본 PNG를 확장하거나 덮어쓰지 않고 Direct2D 최근접 보간으로 출력한다. 좌우 반전 축은 캐릭터의 논리 중심이고, 캐릭터별 아래 여백을 보정해 바닥 y=450에 맞춘다.

## 캐릭터와 무기

아래 경로는 `src/GameCraft/Assets/Characters/` 기준이다. 각 숫자는 실제 PNG 장수다.

| 폴더 | 모션별 프레임 수 | 원본 → 출력 |
| --- | --- | --- |
| `main_character/WithSpear` | Charge 9, Dash 8, Death 8, Fall 6, Idle 8, Jump 8, Push 8, Run 8, Throw 9 | 64×64 → 128×128 |
| `main_character/WithoutSpear` | Dash 8, Death 8, Fall 6, Idle 8, Jump 8, Run 8 | 64×64 → 128×128 |
| `mob/knight` | Attack 7, Death 7, Idle 8, Run 8 | 64×64 → 128×128 |
| `mob/archer` | Arrow 1, Attack 7, Death 7, Idle 4, Run 7 | 64×64 → 128×128 |
| `mob/tanker` | Attack 7, Death 7, Idle 8, Run 8 | 64×64 → 128×128 |
| `mob/boss` | Attack1 9, Attack2 9, Attack3 9, Death 8, Idle 4, Run 8 | 64×64 → 160×160 |

플레이어·기사·궁수·탱커·창·화살은 첨부된 게임 자료에서 가져왔다. 보스는 이번 작업에서 제작한 검은 갑옷과 붉은 망토의 여섯 자세를 기반으로 투명 배경 처리, 픽셀 정리, 자세 사이의 프레임 작업을 거쳤다. 화면에서는 대검 공격 세 종류를 독립된 모션으로 재생한다.

창은 `Assets/spear_icon.png`(512×96)를 104×20으로 출력한다. 궁수 화살은 `mob/archer/Arrow/arrow_01.png`에서 화살이 그려진 영역만 사용한다.

## 스테이지 배경

| 원본 (`resource/background/`) | 사용처 | 크기 |
| --- | --- | --- |
| out_castle.jpg | 시작 화면·외성 | 960×640 |
| in_castle.jpg | 내성 | 960×640 |
| throne.jpg | 왕좌의 방·클리어 화면 | 960×640 |

배경 JPG는 출력 시 `Assets/background/`, WAV는 `Assets/bgm/`에 복사한다. HUD, 체력 게이지, 위험 범위, 충격파와 2페이즈 불씨는 Direct2D에서 그린다.

## 음악 출처

아래 제작자·라이선스는 시작용 프로젝트의 크레디트 표기를 유지했다. 두 파일 모두 스테레오 44.1kHz 16비트 PCM WAV다.

### battle_bgm
- 용도: 일반 전투 배경음
- 원곡: Epic March Loop
- 제작자: Eldritch Grim
- 출처: https://opengameart.org/content/epic-march-loop
- 라이선스: CC0 (퍼블릭 도메인)

### boss_battle_bgm
- 용도: 보스 전투 배경음
- 원곡: Boss Battle Music
- 제작자: SubspaceAudio (Juhani Junkala)
- 출처: https://opengameart.org/content/boss-battle-music
- 라이선스: CC0 (퍼블릭 도메인)

