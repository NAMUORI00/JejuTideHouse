# Korea Island Tide House · 제주 물결집

![별이 뜬 제주 앞바다 위의 2층 수상주택](Previews/Korea-Island-Tide-House.png)

제주 앞바다에 떠 있는 집에서 섬을 바라봅니다. 1층 창가에서는 비가 지나가는 포구를, 맑게 갠 테라스에서는 어선의 불빛 위로 펼쳐진 은하수를 볼 수 있습니다. 이 집에서는 밤이 계속되고 날씨가 바뀝니다.

| 1층 창가에서 비를 기다리며 | 2층 전망실에서 보내는 밤 |
| --- | --- |
| ![빗줄기 너머로 보이는 제주 해안과 포구의 불빛](Previews/NightCabin/Rain-from-the-lounge.jpg) | ![따뜻한 조명 아래 침대와 긴 창이 있는 2층 전망실](Previews/WarmCabin/berth-clear.jpg) |
| 바다 너머 산의 윤곽이 흐려지면 창 가까이에서 빗줄기가 보입니다. | 실내 계단을 오르면 바다를 향한 침실이 나옵니다. 옆 유리문으로 테라스에 갈 수 있습니다. |
| **테라스에서 올려다본 하늘** | **집 아래의 현무암 암초** |
| ![테라스에서 본 은하수와 제주 능선](Previews/NightCabin/Terrace-stars.jpg) | ![달빛이 물결치는 수면 아래로 떠가는 해파리](Previews/NightCabin/Moonlit-reef.jpg) |
| 맑은 밤에는 섬 능선 위를 가로지르는 은하수와 유성을 찾아보세요. | 아래 데크의 사다리를 타고 내려가면 현무암 사이로 해파리가 흐르고 수면에 청록빛이 번집니다. |

### 프로젝트 열기

1. Git LFS를 설치한 뒤 아래 명령으로 비공개 저장소를 복제합니다.

   ```sh
   git lfs install
   git clone https://github.com/NAMUORI00/JejuTideHouse.git
   ```

2. VRChat Creator Companion의 **Add Existing Project**로 폴더를 추가하고 Unity **2022.3.22f1**에서 메인 씬을 엽니다. 릴리스의 `JejuTideHouse-VPM.zip`을 프로젝트 루트에 풀면 백업 당시의 SDK와 패키지를 복원할 수 있습니다.
3. 기존 Windows 빌드는 같은 릴리스의 `JejuTideHouse-PC.vrcw`에서 받을 수 있습니다. 날씨별 촬영 자료는 `JejuTideHouse-weather.zip`에 모았습니다.

[메인 씬](Assets/TideHouse/Scenes/JejuTideHouse.unity) · [패키지 버전](Packages/vpm-manifest.json) · [빌드와 복원 파일](https://github.com/NAMUORI00/JejuTideHouse/releases/tag/backup-2026-12-07) · [마을에서 바다를 보는 자매 월드](https://github.com/NAMUORI00/JejuCozyLoft)

## 집을 둘러보는 순서

| 공간 | 규모와 자리 | 머무는 방식 |
| --- | --- | --- |
| 1층 | 외곽 기준 약 106㎡, 16석 | 이 중 12석은 바다를 향한 전용 창가 자리다. 전면에 6명, 양옆에 각 3명이 앉는다. 뒤쪽 차탁 소파에 3석, 서재에 1석이 있고 주방 옆에 욕실이 있다. |
| 2층 실내 | 외곽 기준 약 17㎡, 2석 | 폭 1.24m의 실내 계단이 침실 겸 전망실로 이어진다. 침대 옆 2인 소파에서 바다를 바라볼 수 있다. |
| 2층 테라스 | 4석 | 전망실의 유리 미닫이문을 열면 별도의 야외 차탁과 두 쌍의 좌석이 나온다. |
| 아래 데크와 바닷속 | 수심 약 4~5m | 우측 난간이 열린 곳에 사다리가 있다. ‘바닷속으로’를 누르면 돌과 해초 사이에서 물고기 떼를 볼 수 있고, 사다리의 ‘데크로’를 누르면 돌아온다. |

날씨는 인스턴스 시각에 맞춰 자동으로 바뀐다. 주방 옆 방명록에서 입퇴실 기록과 프로필을 볼 수 있다.

## 밤바다

앞쪽 전망 거실은 약 58㎡다. 네 소파의 좌석 중심 간격은 92cm이고 앞 소파 사이 중앙 통로는 약 1.42m다. 날이 맑으면 먼 어선의 따뜻한 집어등과 물 위의 반사를 볼 수 있다. 비·눈·강풍·폭풍우에는 출항을 쉬고, 은하수와 유성은 구름에 가려진다. 맑은 밤의 96초 주기 중 24초 동안 유성 빈도가 높아진다.

데크 사다리 아래에는 해파리와 부채꼴 산호, 주황빛 원반 산호, 점멸하는 플랑크톤이 있다. 수면을 올려다보면 해파리의 맥동과 산호 너머로 오로라처럼 물결치는 빛이 보인다.

## 제주 수중 사진

수중 암반의 석회조류와 감태류 잎에는 제주에서 잠수 촬영한 사진의 일부를 잘라 투영하고 색을 조정한 텍스처를 사용했다. 촬영 자료 © 2022 Kyeong-Tae Lee 외, PLOS ONE, 그림 2D·2F. [그림 원본](https://doi.org/10.1371/journal.pone.0275244.g002) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) · [월드 촬영과 현장 사진 비교](Previews/Weather/index.html#reef-walk)

## 건축 참고

본섬의 윤곽은 조천읍과 한경면 앞바다에서 촬영한 한라산 사진을 참고했다. 제주코지의 숲 텍스처와 주택 외관을 사용하고, 가까운 현무암 물가와 방풍림 사이에 포구와 마을을 배치했다. [제주특별자치도 공공디자인 진흥계획 12–13쪽](https://clik.nanet.go.kr/clikr-collection/policyinfo/95/624/2018/CLIKC1466489668261754_img_1.pdf#page=13)

[거실에서 본 밤의 본섬](Previews/Weather/night-watch-clear.jpg) · [밤에 테라스에서 본 포구](Previews/17-harbour-after-dark.jpg)

코펜하겐 항구의 실제 2층 수상주택 사진에서 창턱과 목재 주방이 시야를 나누는 방식을 참고했다. Donsö 20의 설계 도면에서 지붕 테라스와 내부 계단을 연결하는 구성을 참고했다. [Garde Hvalsøe 수상주택 사진](https://gardehvalsoe.dk/en/project/a-floating-home/) · [Donsö 20 평면과 입면](https://donsohouse.com/en/donso20)

## 프로젝트와 촬영본

Unity 2022.3.22f1, VRChat Worlds SDK 3.10.6용 독립 프로젝트다. 권장 인원과 최대 인원은 각각 10명이다. 실내 창가 12석 외에 거실·서재·2층과 테라스에도 좌석이 있다. 

[메인 씬](Assets/TideHouse/Scenes/JejuTideHouse.unity) · [Windows 월드 번들](https://github.com/NAMUORI00/JejuTideHouse/releases/download/backup-2026-12-07/JejuTideHouse-PC.vrcw)

[밤 고정 버전의 날씨 촬영본](Previews/Weather/index.html#photo)

이전 버전 촬영 기록

[외관](Previews/01-open-water.jpg) · [창가의 노을](Previews/02-evening-tea.jpg) · [비 오는 오후](Previews/03-rain-watch.jpg) · [눈 내리는 밤](Previews/04-first-snow.jpg) · [1층 라운지](Previews/05-tea-room.jpg) · [2층 전망실](Previews/06-upper-room.jpg) · [테라스](Previews/07-roof-terrace.jpg) · [주방](Previews/08-galley.jpg) · [바닷속](Previews/09-below-the-hull.jpg)

[12인 창가 거실](Previews/10-observation-lounge.jpg) · [은하수가 보이는 창가](Previews/11-galactic-window.jpg) · [테라스에서 본 유성우](Previews/12-meteor-shower.jpg) · [밤의 산호 정원](Previews/13-midnight-reef.jpg)

[유성우 움직임](Previews/14-meteor-shower.webp) · [해파리와 플랑크톤 움직임](Previews/15-reef-drift.webp)

## VRChat 월드 소개

**Korea Island Tide House**

Spend the night in a floating house off Jeju Island, South Korea. Take a window seat as rain crosses the sea and a lighthouse beam sweeps the coast. When the sky clears, step onto the terrace to see the Milky Way above the fishing boats. A ladder off the deck leads to a quiet reef where moon jellies drift over softly glowing coral.

[월드 썸네일](Previews/Korea-Island-Tide-House.png)
