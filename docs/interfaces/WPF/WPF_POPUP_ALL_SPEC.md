# WPF 팝업 전체 기능 버전 정의서

- 문서 성격: All Feature Specification / Implemented WPF Scope
- 작성 기준: 2026-10-13 (KST)
- 기준 소스: `WpfNextPopupResponseDto`, `PopupResponseDto`, `WpfResultDtos`, `PopupOptions`, 유형별 Content DTO, `PopupFactory`, 각 View 및 서비스
- 대응 문서: [WPF 에이전트 사양서](WPF_AGENT_SPEC.md) (최소 기능 버전 정의서는 2026-11-11 삭제)

## 1. 문서 목적

현재 WPF가 구현한 전체 기능을 관리한다.
구현 기능은 ALL, 정책·동작 설명은 [WPF 에이전트 사양서](WPF_AGENT_SPEC.md), HTTP·JSON의 상세 필수값과 예제는
[인터페이스 계약서](POPUP_INTERFACE_SPEC.md)를 기준으로 확인한다.

표의 필드명은 C# 속성 기준이며 JSON은 camelCase를 사용한다. `content.` 또는
`questions[].`를 붙인 항목은 실제 전달 위치를 나타낸다. 기본값은 별도 설명이 없으면
응답 DTO 또는 Factory의 생략 처리 기준이다. 필수값은 계약상 제공 의무이며 C#이
기본값을 갖는다고 생략해도 된다는 뜻은 아니다. 명시적 null은 nullable 필드만 사용한다.
ID·필수 응답·채점 관련 서버 보장 조건은 계약서 6.4절을 함께 적용한다.
`필수값 여부`의 `N`은 "생략하면 Default 값으로 동작"한다는 뜻이다. 계약서 6.3 표가 `O`(권장 출력)로
적은 필드라도 C# 기본값이 있으면 이 문서에서는 `N`으로 적으며 의미는 같다(계약서 6.4 "필수 여부 표기 기준").
Default의 "계약 기본값 없음(C# 초기값 …)"은 C# DTO 초기값이 있어도 백엔드가 생략해서는 안 되는 값이다.

## 2. 전체 기능 적용 원칙

| 구분 | 전체 버전 원칙 |
|---|---|
| 기능 노출 | 구현된 기능을 기록한다 |
| 창 크기 | 최상위 Width/Height. IMAGE FIT_TO_IMAGE만 이미지 콘텐츠 영역 크기로 해석(TODO58) |
| IMAGE 예외 | FULLSCREEN은 모니터 전체 영역 우선 |
| 기본값 | 응답 DTO·Factory 기본값과 Demo·관리자 화면의 초기값을 구분 |
| 고정 동작 | UI·드래그·결과 큐 등의 동작을 가상의 API 필드로 만들지 않음 |
| 필드 이름 | 계약 이름 하나만 수신. legacy 수신 별칭(`showCloseButton` 등)은 삭제(설계 29-11) |
| 미구현 | 구현되지 않은 기능은 전체 기능에도 지원으로 적지 않음 |

## 3. 공통 기능 범위

### 3.1 공통 표시 및 정책

| 항목 | 전체 버전 | 필수값 여부 | Default 값 | 비고 |
|---|---|---:|---|---|
| DeliveryId | 지원(설계 35) | Y | 계약 기본값 없음(C# 초기값 `""`) | 조회 응답 `popup.deliveryId`. 서버가 조회마다 발급·재사용하는 전달 건 ID이며 결과 요청에 그대로 보냄. 빈 값이면 결과가 `REJECTED`(`R4000(INVALID_RESULT)`) |
| PopupId | 지원 | Y | 계약 기본값 없음(C# 초기값 `""`) | 식별·숨김·결과 연결 ID. 서버가 유효값 보장. 빈 값이면 결과 연결 생략 |
| PopupType | 지원 | Y | 계약 기본값 없음(C# 초기값 `""`) | TEXT / IMAGE / VIDEO / SURVEY / QUIZ. 빈 값·미지원 값은 Factory 오류 |
| Content | 지원 | Y | 없음(생략·null 시 화면 생성 실패) | 유형별 `content` object. null 금지. 유형별 필수값은 각 절 적용 |
| Title | 지원 | Y(계약) | `""` | 공통 Header 제목. Header 숨김 여부와 별개로 백엔드 응답 계약상 제공 |
| DisplayStartAt / DisplayEndAt | 삭제(설계 29) | - | - | 기간·대상·숨김·완료 판정은 서버 책임. 조회 응답·DTO에 없음 |
| DisplayMode | 계약 필드만 유지 | N | `SEQUENTIAL` | SEQUENTIAL / SIMULTANEOUS. 조회 응답이 1건이라 WPF는 값을 읽지 않고 항상 1건씩 표시(동시 표시 경로 삭제, 모르는 값도 팝업 실패 없음) |
| DisplayOrder | 응답에서 삭제(설계 35) | - | - | 관리자 표시 순서는 서버 정렬 기준으로만 사용하고 조회 응답에 싣지 않음. 서버가 순서상 첫 1건을 내려줌 |
| ShowHeader | 지원 | N | `true` | 제목·고정 로고 및 Header 영역 |
| ShowFooterButton | 지원 | N | `true` | `showFooterButton`. 일반 콘텐츠 Footer 버튼 표시 |
| ShowFooter | 지원 | N | `true` | Footer 전체 표시. SURVEY/QUIZ 제출 버튼 위치에도 영향 |
| ShowDoNotShowAgain | 지원 | N | `false` | 응답 DTO 기준. 직접 PopupOptions 생성 시 기본값은 true |
| SurveyTitleBlocks · DescriptionBlocks · questions[].TitleBlocks · DescriptionBlocks · options[].TextBlocks | 지원(TODO55) | N | `null` | 설문·퀴즈 서식(TEXT textBlocks 구조). 있으면 일반 문자열 대신 표시, 없거나 깨졌으면 일반 문자열. 답변·채점은 ID 그대로. 서버는 서식이 있으면 일반 문자열을 서식에서 파생해 함께 보낸다(2026-10-19 서버·관리자 웹 반영) |
| ShowLater | 지원 | N | `false` | "나중에 보기" 버튼 표시(TODO52-2, Footer 왼쪽 끝). `ShowFooter=true`일 때만 보이며 모든 유형에 적용. 누르면 결과 LATER |
| HideDays | 지원 | N | `null` → 결과에서 30일 | 다시 보지 않기(HIDDEN) 결과의 숨김 일수. 1~3650(관리자 저장 시 서버 검증). 체크박스 문구도 같은 값으로 `{N}일간 보지 않기` 표시 |
| FooterAction | 지원 | N | `CLOSE`(SURVEY/QUIZ는 SUBMIT) | 최상위 `footerAction`(설계 30). CLOSE 확인(동작은 닫기) / LINK_AND_CLOSE 바로가기 / SUBMIT 제출. SURVEY·QUIZ·VIDEO+QUIZ는 SUBMIT 고정, 일반 유형의 그 밖의 값은 CLOSE |
| FooterLinkUrl | 조건부 지원 | 조건부 | `""` | 최상위 `footerLinkUrl`. LINK_AND_CLOSE에서 유효한 HTTP/HTTPS 절대 URL |
| UseBackgroundOverlay | 지원 | N | `true` | 최상위 `useBackgroundOverlay`(설계 31). 별도 Overlay 창 사용. 켜지면 Alt+F4·시스템 메뉴 닫기·외부 닫기 요청을 막고 앱 내 닫기·제출과 앱 종료만 허용한다. 화면에 닫기·제출 수단이 없으면 막지 않는다(설계 44) |
| BackgroundOverlayOpacity | 지원 | N | `0.45` | 최상위. 0~1로 보정(서버 저장 검증). 뒤쪽 마우스 입력을 막으며 키보드 전체 차단은 아님 |
| HeaderFontSize | 지원 | N | `null` | 최상위. 미지정 시 Header 17. 지정 시 10~40 보정 |
| BodyFontSize | 지원 | N | `null` | 최상위. 미지정 시 View 기본. 지원 View에 본문 크기 전달 |
| FooterFontSize | 지원 | N | `null` | 최상위. 미지정 시 Footer 14. 지정 시 10~40 보정 |
| CompletionRatio | 지원 | N | `null` → VIDEO `1.0` / VIDEO+QUIZ `0.8` | VIDEO / VIDEO+QUIZ 누적 시청 완료 기준. 미설정 기본값은 유형별(PU001 B-7, 서버 판정·관리자 미리보기와 같음) |
| ~~AllowCloseBeforeComplete~~ | 폐기(TODO57) | - | - | 새 WPF는 읽지 않는다(구 서버가 보내도 무시). 화면 버튼은 `CompletionRatio`, Alt+F4 등 외부 닫기는 `UseBackgroundOverlay`, 완료 전 연기는 `ShowLater`로 판단한다. 구 WPF는 필드가 없으면 기본 `true`(완료 전 닫기 허용)로 동작하므로 서버 필드 제거 전 새 WPF 배포를 확인한다 |
| PassingScore | QUIZ에서 지원 | Y(QUIZ) | `null` | 합격점은 서버가 0~총점 범위로 제공. 누락 시 WPF는 0점 통과 기준으로 처리할 수 있음 |
| RequiresPassing | QUIZ에서 지원 | N | `null` → `PassingScore` 기준 판정 | 합격해야 제출·완료되는지(PU001 §7). `false` 참여형, `true` 커트라인형·만점형. 상세는 §4.4 |

Footer 버튼 표시는 서버 응답(Java `WpfPopupItem`)과 C# 모두 `showFooterButton` 하나만 사용한다. legacy `showCloseButton` 수신 별칭은 삭제했다(설계 29-11). 관리자 API·DB는 기존 이름(showCloseButton·SHOW_CLOSE_BUTTON_YN)을 유지하고 WPF 응답 조립 시 변환한다.

Header에는 닫기 버튼이 없고 로고에는 닫기 동작을 연결하지 않는다.
SURVEY·QUIZ·VIDEO+QUIZ는 `ShowFooterButton=false`여도 제출을 유지한다.
Footer가 있으면 공통 제출 버튼, 없으면 콘텐츠 내부 제출 버튼을 사용한다.

완료 조건 버튼 표현(설계 43, 계약 필드 추가 없음):

- 버튼은 숨기지 않고 **비활성 + 사유 표시**로 표현한다. 사유 문구는 Footer 진행 문구 위치에 표시하며 스크린리더 Live Region(Polite)이고, 비활성 버튼의 HelpText에도 같은 사유를 둔다.
- 일반 VIDEO(TODO57 — 항상 적용): 기준 미달이면 닫기 비활성 + `영상 {현재}% 시청 · 기준 {기준}% 이상 시청하면 닫을 수 있습니다`. 표시 %는 내림이라 비활성인데 기준 이상으로 보이지 않는다. 기준 도달·재생 실패 시 활성. 예전 '필수 영상 시청' 안내창은 없앴다.
- VIDEO+QUIZ 잠금 중: 제출·다시 보지 않기 비활성(기존 계약) + `영상 {현재}% · 기준 {기준}% 이상 시청하면 퀴즈와 제출이 활성화됩니다`. 해제 뒤에는 필수 문항 진행 문구로 바뀌고 첫 문항으로 포커스를 옮긴다.
- SURVEY/QUIZ 제출은 필수 미응답일 때만 비활성이다. 통과 점수로 제출을 막지 않는다(채점 전 교착 방지). QUIZ 불합격 안내에는 틀린 채점 문항 번호(예: `틀린 문항: 2, 4번`)를 표시한다. QUIZ 결과 안내는 `passingScore`로 유형을 나눈다(PU001 Q3, 신규 JSON 없음): 0 이하·미설정 = 참여형("퀴즈를 완료하여 {팝업 제목}을 종료합니다." + 정답 `N/M개` + 확인, 항상 제출), 만점 이상 = 만점형(성공 "퀴즈를 모두 맞추셨습니다." + 확인 / 실패 "문제를 모두 맞춰야 퀴즈를 종료할 수 있습니다. 다시 풀어주세요." + 다시 풀기), 그 밖 = 커트라인형(성공 "퀴즈를 통과하여 … 종료합니다." + `N/M개` + 확인 / 실패 "퀴즈를 통과하지 못하였습니다. 문제를 다시 풀어주세요. (통과 기준: N개 이상)" + `N/M개` + 다시 풀기). `N/M개`는 정답 채점 문항 수/채점 문항 수, 통과 기준은 모든 채점 문항이 1점이면 개수·아니면 점수로 적는다. 실패 안내에는 틀린 문항 번호를 함께 표시한다. 결과 창은 상단 제목 없이 본문과 버튼만 표시한다. 모든 공통 안내창(QUIZ·VIDEO+QUIZ 완료, 미통과·다시 풀기, 입력 검증, 저장 오류, 설문 완료)은 검은 외곽선 없이 흰 판(모서리 22)에 섀도우(검정·불투명도 0.16·Blur 20·Depth 4 아래 방향)를 두고 창 둘레 24 DIP 투명 여백으로 잘림을 막는다(흰 판 너비 430, 창 478). 외곽선 1.2 DIP는 배율(DPI)에 따라 두께가 달라 보여 2026-11-24 섀도우로 대체했다(섀도우 수치는 실화면 확인 후 확정). VIDEO+QUIZ도 같은 안내를 쓴다. SURVEY는 제출 후 같은 형식으로 "설문조사가 완료되었습니다." + 확인을 보여 주고 닫는다(결과는 안내 전 큐 적재). 결과 계약(`score`·`passed`)은 바뀌지 않는다.
- 보조 닫기(제출 버튼과 구분되는 밝은 버튼)는 정책상 제출 전 이탈이 허용될 때만 Footer에 표시한다. VIDEO+QUIZ는 재생 실패(TODO57 — 완료 전 닫기 허용 기반 표시 폐기), QUIZ(영상 없음)는 불합격 1회 이후이면서 Background Overlay가 꺼진 경우다. SURVEY·TEXT·IMAGE·VIDEO와 `ShowFooter=false`에서는 표시하지 않는다. 결과는 Alt+F4 닫기와 같은 CLOSED(영상은 VIDEO_WATCHED)다.
- 나중에 보기(TODO52-2): `ShowFooter`·`ShowLater`가 모두 true면 Footer 왼쪽 끝에 "나중에 보기" 버튼을 둔다(다시 보지 않기·확인/제출은 그 오른쪽). 누르면 결과 LATER로 닫히며 다시 보지 않기 체크·영상 시청량보다 우선한다(hideDays·video 미포함). 완료 기준 전(VIDEO 시청 기준·VIDEO+QUIZ 잠금·QUIZ 통과 전)과 Background Overlay 중에도 누를 수 있고, Overlay의 화면 출구로 인정한다. 서버는 완료 처리 없이 다음 조회 주기까지 유예한다. 완료 기준 전 화면 버튼으로 나가는 수단은 이 버튼뿐이다(TODO57).
- 푸터 버튼·푸터 크기(TODO61-18, 2026-11-18): 나중에 보기·보조 닫기·확인·바로가기·제출(푸터를 숨긴 본문 제출 영역 포함)의 높이는 34다. 푸터 행은 64(기존 80)이고 버튼 위아래 여백은 15씩이다. 진행 문구가 붙는 SURVEY·QUIZ·VIDEO+QUIZ·VIDEO 푸터는 자동 높이·최소 64. IMAGE 창 크기 계산의 푸터 높이도 64다. 비교 이미지: `docs/reviews/TODO61-18_footer_button_size/`. 너비 하한은 기존과 같다(나중에 보기·확인·바로가기 118, 제출 132). 결과 안내창 버튼은 44 그대로. 관리자 미리보기도 같은 크기로 그린다.

Background Overlay와 닫기 경로(설계 44, 고정 동작·관리자 옵션 없음):

- `UseBackgroundOverlay=true`: Footer 닫기·보조 닫기·바로가기·제출 완료 후 닫기 등 앱이 시작한 닫기와 앱 종료(`--tray` 트레이 종료·426 종료·Windows 로그오프)만 허용하고 Alt+F4·시스템 메뉴 닫기·외부 WM_CLOSE는 무시한다.
- 교착 방지: 화면에 닫기·제출 수단이 하나도 없으면(TEXT/IMAGE/VIDEO의 `ShowFooter=false` 또는 `ShowFooterButton=false`, 푸터 없는 VIDEO+QUIZ가 잠긴 채 재생 실패) 키보드 닫기를 막지 않는다. 시청 기준으로 다시 막지 않는다(TODO57). SURVEY/QUIZ는 제출 버튼이 항상 보이므로 제출로 닫는다(QUIZ는 통과해야 닫힘).
- `UseBackgroundOverlay=false`: Alt+F4 등 외부 닫기를 허용한다. 시청 기준 전 VIDEO·VIDEO+QUIZ도 닫히며 결과는 시청 기록(VIDEO_WATCHED)으로 남고 LATER로 바꾸지 않는다(TODO57).
- `UseBackgroundOverlay=true`는 시청 기준을 채운 뒤에도 Alt+F4를 자동 허용하지 않는다. 강제 시청은 Overlay 켜짐 + 정상 푸터 + `ShowLater=false` 조합이며 재생 실패·앱 종료 예외는 남는다(TODO57).
- Esc는 팝업을 닫지 않는다(아무 동작 없음). 영상 전체화면 해제·공통 안내창의 Esc는 그대로다.
- 앱 종료 중에는 닫기 제한을 적용하지 않으며 결과(CLOSED/VIDEO_WATCHED·시청량)를 큐에 저장한다. 창 제목은 팝업 제목이며(Alt+Tab·스크린리더) 첫 포커스는 SURVEY/QUIZ의 첫 입력 또는 본문의 첫 포커스 가능 요소다. Enter·Space로 의도치 않게 닫히지 않도록 Footer 버튼에는 첫 포커스와 IsDefault를 두지 않는다.
Footer 버튼 이름은 CLOSE '확인'(2026-10-29 '닫기'에서 변경, 동작은 닫기), LINK_AND_CLOSE '바로가기', SUBMIT '제출'이다.
LINK_AND_CLOSE는 일반 콘텐츠에서만 링크를 연 뒤 종료하며 URL 오류나 실행 실패 시 창을 유지한다.
설문·퀴즈의 제출 후 링크 열기는 제거했다(설계 30).

### 3.2 크기·위치

| 항목 | 전체 버전 | 필수값 여부 | Default 값 | 비고 |
|---|---|---:|---|---|
| Width / Height | 지원 | N | `900` / `620` | FIXED 공통 창 크기. 일반 IMAGE 예외는 4.2 참조 |
| SizeMode | 지원 | N | `FIXED` | FIXED / RATIO / FULLSCREEN / AUTO. AUTO는 WPF 지원이며 서버·웹 허용과 구분 |
| WidthRatio / HeightRatio | 지원 | N | `0.7` / `0.75` | RATIO 모니터 작업 영역 비율 |
| MinimumWidth / MinimumHeight | 지원 | N | `300` / `300` | 최종 창 하한 300 x 300(TODO68). 300 미만 값은 300으로 올리고 화면 작업 영역 상한과 함께 보정. IMAGE는 헤더·푸터 포함 최종 창 기준 |
| MaximumWidth / MaximumHeight | 지원 | N | `1200` / `900` | 창 최대 크기(관리자 화면 정책값, IMAGE 포함 공통). 현재 작업 영역 90%를 넘으면 90% 적용(2026-11-25) |
| PopupPosition | 지원 | N | `CENTER` | 최상위 `popupPosition`(설계 31). 9개 위치. 알 수 없는 값은 CENTER |
| DragMove | 고정 동작 | 해당 없음 | 설정 필드 없음 | Header 또는 Header 없는 상단 이동 영역 사용 |

위치 값: CENTER, TOP_LEFT, TOP_CENTER, TOP_RIGHT, CENTER_LEFT, CENTER_RIGHT,
BOTTOM_LEFT, BOTTOM_CENTER, BOTTOM_RIGHT. 위치·크기 계산은 대상 모니터의 DPI와
작업 영역을 사용하며 FULLSCREEN은 주 모니터 전체 영역을 사용한다. 팝업 표시 중 배율·작업
영역·해상도가 바뀌거나 세션이 잠금 해제·재연결되면 크기 상한을 다시 계산하고 위치를 다시 정한다.
사용자가 끌어 옮기지 않은 창은 설정 위치로, 끌어 옮긴 창은 그 위치가 현재 작업 영역에 들어가면
그 위치로, 들어가지 않으면 설정 위치로 둔다(푸터 닫기 버튼을 화면 안에 유지). 배경 Overlay도
같은 시점에 현재 모니터 영역으로 다시 맞추고 팝업을 Overlay 위로 올린다. 이벤트 직후와 1초 뒤
두 번 적용하며, 각 시점의 모니터·창 좌표를 `%LOCALAPPDATA%\Popup\logs\display-*.log`에
남긴다(`Logging.DisplayDiagnosticsEnabled=false`면 기록하지 않음, 설계 76, VM 복귀 시 기존 팝업·Overlay 좌상단 쏠림 대응).

### 3.3 공통 외형

| 항목 | 구현 상태 | API 설정 여부 |
|---|---|---|
| Header | 검은 배경·흰 제목·고정 로고·높이 40 | 표시·제목·폰트만 설정. 색·높이·로고 URL 옵션 없음 |
| 외곽 | BorderThickness 0 / Radius 6 | 고정 외형. FULLSCREEN은 Radius 0 |
| 일반 팝업 Clip | 실제 본문 크기와 안쪽 반경으로 계산 | 별도 옵션 없음 |
| VIDEO / VIDEO+QUIZ | AllowsTransparency=false, 내부 WPF Radius 0 | 고정 정책. 작은 모서리 창으로 외곽 곡선 보완 |
| VIDEO 모서리 이동 | Win32 레이어드 모서리 창 4개를 본 창 DPI 기준 물리 픽셀로 직접 그림. 모서리 창은 본 창 첫 화면(ContentRendered) 뒤에 표시해 저사양 PC에서 모서리만 먼저 보이지 않게 함(2026-11-18). DPI 변경 시 HWND 재사용·즉시 재배치, 드래그 중 본 창과 묶음 이동. 앱은 PerMonitorV2로 실행 | 별도 옵션 없음. 실제 다중 DPI 모니터·Horizon 품질 및 CPU 실측은 남아 있음 |
| 스크롤바·스크롤 영역 | 팝업 안 모든 스크롤바는 폐쇄망 웹 기준 공통 모양(폭 15, Thumb #C4C4C4 채색 7·사방 4 투명·반원 끝, 위아래 화살표·트랙 색·hover 변화 없음, 최소 Thumb 17). 본문 스크롤 영역은 창 본문 끝까지 넓고 여백 28/24는 내용과 함께 스크롤(스크롤바가 본문 오른쪽 끝, 머리글 아래~푸터 위). TEXT 하단 설명·SURVEY/QUIZ 제목·설명도 스크롤 안. 본문 제출 영역(공통 푸터를 끈 설문·VIDEO+QUIZ)만 고정. IMAGE 설명은 설명 상자 안쪽 끝. TEXT 본문 아래에는 따로 여백이 없고(본문 끝 아래 공통 24뿐), 하단 설명은 본문과 16 간격·안쪽 16·테두리 1·모서리 4. 관리자 웹 미리보기와 같음(2026-12-04, TODO61-23 후속). 같은 스크롤바를 Demo·옵션 설정·JSON 검증기·관리 화면 등 앱의 모든 창에도 적용(`PopupScrollBarStyles.xaml`, App 리소스) | 별도 옵션 없음. 가로 스크롤 정책(본문 가로 스크롤 없음)은 그대로 |
| VIDEO 영상 영역 모서리 | 영상 영역 테두리(1px #D1D5DB, Radius 8) 안쪽 VideoSurface를 안쪽 반경 7.5로 둥글게 Clip(크기 변경 시에만 재생성, 전체화면은 0). 사각형 영상 엔진이 모서리를 검정 직각으로 덮지 않게 함(2026-11-17) | 별도 옵션 없음. 저사양 모의(2코어·WebView2 GPU 끔)에서 재생 CPU 차이 없음 |

## 4. 팝업 유형별 전체 기능

### 4.1 TEXT

| 항목(content) | 전체 버전 | 필수값 여부 | Default 값 | 비고 |
|---|---|---:|---|---|
| PlainText | 지원 | 조건부 | `""` | TextBlocks가 없을 때 표시하는 일반 문자열 본문. TextBlocks가 있으면 서버가 TextBlocks에서 만든 파생 값이며 표시는 TextBlocks 우선. 이 저장소 서버는 TEXT 응답에 항상 키를 채움(저장 본문이 없으면 `null` 가능) |
| TextBlocks | 지원 | N | 없음 | 문단·Run 서식 본문(굵게·기울임·밑줄·취소선(`runs[].strikethrough`, TODO62. 글꼴의 취소선 위치가 0.15~0.45em 밖이면 기준선 위 0.3em으로 보정해 그림, TODO62-5), 허용 색·크기·글꼴(기존 4 ID 또는 Windows 글꼴 패밀리 이름 — 이름은 `이름, 기본 글꼴`로 적용, TODO28 후속), 문단 정렬·들여쓰기 0 이상 정수 단계 × 40(단계 수 제한 없음, TODO63), 설계 49). 콘텐츠 제목·설명도 앞 문단으로 포함. 있으면 PlainText 대신 표시. 허용 값은 서버가 검증하고 WPF는 표시 방어(안전 범위·변환 실패 시 기본값·구조 오류 시 PlainText)만 한다(설계 48). 상세는 인터페이스 계약 8.1 |
| ShowPlainText | 지원 | N | `true` | 본문 영역 표시 |
| BottomDescription | 지원 | N | `""` | 하단 설명 |
| BottomDescriptionUrl | 지원 | 링크 사용 시 제공 | `""` | 하단 설명 링크 |
| ShowBottomDescription | 지원 | N | `false` | 하단 설명 표시 |

창 크기는 공통 Width/Height를 사용한다. MarkdownMode·MarkdownContent는 삭제된 기능이다. 강조 문구 HighlightText·ShowHighlight도 삭제했다(2026-10-29, 서버 JSON에 남아 있어도 무시).
ContentTitle·Description·ShowContentHeader와 별도 내부 제목 영역은 설계 37에서 삭제했다. 콘텐츠 제목·설명은 본문(TextBlocks/PlainText)의 앞 문단으로 전달된다.

### 4.2 IMAGE

| 항목(content) | 전체 버전 | 필수값 여부 | Default 값 | 비고 |
|---|---|---:|---|---|
| ImageUrl | 지원 | Y | `""` | 이미지 URL 또는 로컬 경로 |
| ImageSizeMode | 지원 | N | `ADAPTIVE` | ADAPTIVE / FIT_TO_IMAGE. 필드 생략 시 ADAPTIVE이며 관리자 신규 등록 기본 선택도 ADAPTIVE |
| ImageTitle | 일반 모드에서 지원 | N | `""` | 이미지 내부 제목 |
| Description / ShowDescription | 일반 모드에서 지원 | N | `""` / `true` | 하단 설명·스크롤. |
| (최상위) Width / Height | 지원 | N | 원본 기준 | content가 아니라 최상위 값(TODO58). ADAPTIVE 창 전체, FIT_TO_IMAGE 이미지 콘텐츠 영역. 일반 모드는 축별 생략 시 원본 기준. 새 WPF는 구 서버의 content.width/height를 최상위 값이 없을 때만 임시로 읽음 |
| KeepAspectRatio | FIT_TO_IMAGE에서 지원 | N | `true` | true면 콘텐츠 영역 안에 원본 비율로 맞춤(여백 가능), false면 영역을 채워 왜곡 허용 |

- ADAPTIVE: 창 우선, 비율을 유지해 이미지 표시.
- FIT_TO_IMAGE: 이미지 콘텐츠 영역 우선. 지정 영역에 헤더·푸터·제목·설명·여백을 더해 창을 계산하며 설명은 영역을 침범하지 않는다. 치수 생략 시 원본 DIP 크기 사용.
- 두 모드 모두 최상위 Width/Height 한 쌍을 사용하고 content.width/height는 쓰지 않는다(TODO58). 같은 값에서 TEXT·ADAPTIVE 창 크기는 같다.
- 최대 창 크기는 설정 최대(maximumWidth/Height)와 현재 모니터 작업 영역 90% 중 작은 값(2026-11-25 다른 유형과 통일). 지정 이미지가 넘치면 축소하지 않고 중앙 Clip.
- FULLSCREEN은 전체 모니터 크기가 우선이다. FILL 및 과거 IMAGE FIXED는 삭제된 값이다.

### 4.3 VIDEO

| 항목(content) | 전체 버전 | 필수값 여부 | Default 값 | 비고 |
|---|---|---:|---|---|
| VideoUrl | 지원 | Y | `""` | 로컬 파일 경로 또는 HTTP(S) 직접 재생 URL. 엔진별 동작 차이는 아래 참고 |
| VideoTitle | 지원 | N | `""` | 콘텐츠 내부 제목 |
| Description / ShowDescription | 지원 | N | `""` / `true` | 영상 설명 |
| ShowControls | 지원 | N | `true` | 공통 WPF 컨트롤 |
| DefaultVolume | 지원 | N | `0.7` | Windows 음량 연결 전·실패 시 대체값 |
| AllowFullScreen | 지원 | N | `true` | 영상 플레이어 자체 전체화면 |
| AllowPlaybackRateChange | 지원 | N | `true` | false면 HTML5 포함 1.0배로 제한 |
| AllowSeek | 지원 | N | `true` | false면 진행바 탐색 금지, 진행률 표시 유지. VIDEO+QUIZ 공통 |
| AutoPlay | 지원 | N | `false` | 자동 재생 |
| IsLoop | 지원 | N | `false` | 반복 재생 |

CompletionRatio는 최상위 필드다(AllowCloseBeforeComplete는 TODO57에서 폐기). content 안에 중복 정의하지 않는다.
시청 기준 도달은 일반 VIDEO·VIDEO+QUIZ·Demo 모두 서버와 같은 식(누적 시청/길이를 소수점 4자리에서 내림, 1 상한 ≥ CompletionRatio)으로 판정한다(설계 53-16). VIDEO+QUIZ는 영상 영역에 보인 제목과 같은 퀴즈 머리말 제목을 반복 표시하지 않는다. 설명은 영상 아래에 그리지 않고(내부 영상 `showDescription` 미적용) 퀴즈 머리말에 한 번만 표시한다(`descriptionBlocks` 서식 우선, 없으면 `description`, 빈 설명은 자리 없이 숨김, 2026-11-18). 단독 VIDEO 설명도 `descriptionBlocks`가 있으면 문단 정렬·서식(`PopupRichText`)으로 그리고 없으면 `description` 일반 텍스트다(2026-11-24). 관리자 웹이 저장하는 VMware 사운드 안내 문단(오른쪽 정렬)도 이 서식으로 표시된다.
시청량은 단순 재생 위치와 구분해 누적하며 완료 기준은 콘텐츠·결과에 연결한다.
로컬 MediaElement와 WebView2 HTML5 경로의 공통 컨트롤·진행바·버퍼 표시·hover 표시를 지원한다.
로컬·UNC 경로 영상도 파일 폴더를 WebView2 가상 호스트에 연결해 같은 HTML5 video로 재생한다(2026-11-10, 회전 메타데이터 반영). WebView2 초기화에 실패한 로컬 파일만 MediaElement로 재생하며 이때는 회전 메타데이터가 반영되지 않는다.
키보드(2026-11-10): `allowSeek=true`이면 진행바에서 ←/→(↓/↑) 5초, PageDown/PageUp 10초, Home 처음, End 끝으로 이동하며 마우스 탐색과 같이 건너뛴 구간은 시청시간에 더하지 않는다. `allowSeek=false`이면 진행바가 Tab 포커스를 받지 않고 키 입력도 위치를 바꾸지 않는다. 영상 영역(WebView2)은 키보드 포커스를 받지 않으며, 재생 중 자동으로 숨긴 컨트롤바는 Tab 입력 시 다시 표시되어 Tab 순서에 들어온다. 전체화면에서 Esc로 나오면 포커스는 전체 화면 버튼으로 돌아온다. 컨트롤 버튼·슬라이더는 화면 읽기 이름(재생/일시정지·재생 위치·음소거·음량·재생 속도·전체 화면)을 가진다.
`allowSeek=false`이면 진행바 클릭·드래그·키보드·UI Automation으로 재생 위치를 바꿀 수 없고 HTML5 seek 명령도 무시한다. 진행률·현재/전체 시간 표시와 루프·종료 후 재시작은 유지하며 전체화면에서도 같은 정책을 적용한다.
Windows Master Volume/Mute 연결 성공 시 현재 시스템 값이 우선하며 종료 후 이전 값으로 복원하지 않는다.
연결 실패 시 내부 음량을 사용한다. IsMuted라는 별도 계약 필드는 없다.

AllowFullScreen과 공통 SizeMode=FULLSCREEN은 별도 기능이다.

### 4.4 SURVEY / QUIZ

| 항목 | 전체 버전 | 필수값 여부 | Default 값 | 비고 |
|---|---|---:|---|---|
| SurveyTitle | 지원 | N | `""` | content 안 설문·퀴즈 제목. 공통 Header 제목과 별개. VIDEO+QUIZ는 영상 제목과 같은 값 |
| Description | 지원 | N | `""` | content 안 제목 아래 설명 |
| Questions | 지원 | Y | `[]` | 최상위 문항 목록 |
| questions[].QuestionId | 지원 | Y | `0` | 실제 ID는 서버가 보장 |
| questions[].Title | 지원 | Y | `""` | 문항 제목. 앞에 자동 번호(`01`·`02`)를 붙이지 않는다(2026-11-18, 필요하면 제목에 직접 입력) |
| questions[].Description | 지원 | N | `""` | 문항 설명 |
| questions[].QuestionType | 지원 | Y | `""` | SINGLE_CHOICE / MULTIPLE_CHOICE / TEXT. QUIZ MULTIPLE_CHOICE는 `isCorrect=true` 선택지 수까지만 선택 가능하며 한도 도달 시 남은 선택지 비활성·`최대 N개 선택` 안내(TODO52-5). SURVEY 복수 선택은 `minSelections`·`maxSelections`가 없으면 제한 없음 |
| questions[].IsRequired | 지원 | Y(서버가 항상 true/false 제공) | `false` | 누락 시 false로 보아 필수 검증 없음 |
| questions[].Options | 선택형에서 지원 | 조건부 | `[]` | TEXT는 빈 배열 |
| questions[].OptionLayout | 지원 | N | `VERTICAL` | VERTICAL / HORIZONTAL. HORIZONTAL 단일 선택의 선택지가 O·X이면 같은 크기의 칸 2개가 폭을 나눠 표시(높이 56 이상, 글자 24·굵게, 가운데 정렬, 간격 8 — 2026-11-13 88·36에서 축소). JSON 변경 없음 |
| questions[].MinSelections / MaxSelections | SURVEY 복수 선택에서 지원 | N | `null` = 제한 없음 | 최대 도달 시 남은 선택지 비활성, 최소 미달 시 제출 불가(필수 문항 max(1, 최소), 선택 문항 0개 또는 최소 이상). 안내 `N~M개 선택`·`N개 선택`·`최소 N개 선택`·`최대 M개 선택`. QUIZ는 정답 수 한도가 우선(2026-10-29) |
| questions[].IsScored | QUIZ에서 지원 | Y(QUIZ 계약) | `false` | 채점 문항은 true 명시. 현재 서버 저장 규칙은 최소 1개 true 존재까지는 보장하지 않으므로 응답 검증 필요 |
| questions[].QuestionScore | QUIZ에서 지원 | Y(QUIZ 계약) | `null` → 1 | 관리자 저장 시 채점 문항 최소 1개, 문항당 1점. 비채점 주관식은 총점에서 제외 |
| questions[].CorrectAnswer | TEXT QUIZ에서 지원 | Y(채점 TEXT QUIZ) | `null` | 공백 아닌 주관식 정답. 최소 버전에서는 TEXT QUIZ 미제공 |
| questions[].AnswerMatchMode | TEXT QUIZ에서 지원 | Y(채점 TEXT QUIZ) | `null` | EXACT / CONTAINS |
| options[].OptionId | 지원 | Y(선택형) | `0` | 응답 OPTION_ID 연결. 양수·문항 내 고유 ID를 서버가 보장 |
| options[].Value / Text | 지원 | Value N · Text Y(선택형) | `""` | 업무 값(선택)·화면 문구. 응답 식별은 OptionId |
| options[].IsCorrect | QUIZ에서 지원 | Y(QUIZ 선택형) | `null` | 정답 true, 오답 false를 명시. SURVEY는 채점하지 않음 |
| PassingScore | QUIZ에서 지원 | Y(QUIZ) | `null` | 최상위 합격점. 0~총점 범위. 참여형도 합격 기준(통계용 `passed`)으로 양수를 가질 수 있음 |
| RequiresPassing | QUIZ에서 지원 | N | `null` → `PassingScore` 기준 판정 | 최상위 `requiresPassing`(PU001 §7). `false` 참여형: 미달이어도 `passed=false`로 제출·완료 안내. `true` 커트라인형·만점형: 미달이면 창 유지·재채점. 생략 시 `PassingScore` 0 이하·미설정 = 참여형 |

선택형은 VERTICAL 전체 폭 Row·우측 체크 Path, HORIZONTAL 공통 Chip으로 표시한다.
선택지 기본 크기(2026-11-17, 관리자 미리보기와 같음): 한 줄 최소 높이 32(테두리 1 + 위아래 여백 6 + 줄 높이 18), 글자 = 본문 - 2(본문 기본 14 → 12), 줄 높이 = 선택지 글자 × 1.5. OX 문항(가로 배치 단일 선택 O·X)도 같은 크기이며 두 칸 같은 폭·굵게·가운데 정렬만 다르다. `bodyFontSize`를 주면 주관식 = 본문, 선택지 = 본문 - 2, 문항 제목 = 본문 + 4, 문항 설명 = 본문 + 1이고, 주지 않으면 주관식 14·선택지 12·문항 제목 16·문항 설명 13이다. 서식(Run)에 지정한 글자 크기는 그대로 우선한다.
긴 문장 줄바꿈, 단일/복수 선택, 필수 미응답 검증, 주관식 입력·스크롤을 지원한다. 주관식 입력칸은 높이 96에서 시작해 입력한 내용에 맞춰 최대 180까지 커지고, 넘치면 칸 안에서 스크롤한다(끌어서 늘이지 않음, `SurveyPopupView.TextAnswerMinHeight/MaxHeight`, 관리자 미리보기와 같음).
주관식(SURVEY·QUIZ TEXT) 입력은 UTF-8 **1,000 Byte**까지다(DB `VARCHAR2(1000 BYTE)` 기준, 한글 약 333자). 키보드·한글 IME·붙여넣기 모두 넘는 입력은 반영하지 않고 직전 값·커서로 되돌리며(잘라 넣지 않음), 입력칸 툴팁에 한도를 안내한다. 제출 직전 검증도 같은 기준으로 막는다(TODO73-37, `Utf8ByteLimit`).
제출 영역은 스크롤 밖에 고정한다. QUIZ는 필수 검증·로컬 채점 후 통과 시(참여형 `RequiresPassing=false`는 합불과 무관하게) 제출하며
서버 결과 전송을 기다리기 전에 결과 큐 적재를 완료한다. **미통과 시 별도 `CloseOnFail` JSON 필드 없이 창을 유지하고 수정·재채점한다.** RATING5·correctAnswers는 삭제된 계약이다.

### 4.5 VIDEO+QUIZ

별도 PopupType이 아니라 `PopupType=QUIZ + content.videoEnabled=true` 조합이다.
VideoEnabled 기본값은 false이며 4.3의 영상 content와 4.4의 최상위 Questions를 함께 사용한다.

| 항목 | 전체 버전 | 필수값 여부 | Default 값 | 비고 |
|---|---|---:|---|---|
| VideoEnabled | VIDEO+QUIZ에서 지원 | N | `false` | `content.videoEnabled=true`이면 영상 시청 후 QUIZ를 푸는 결합형 화면 |
CompletionRatio 도달 전에는 QUIZ 및 제출을 잠그고 도달 후 활성화한다. 영상과 퀴즈 사이에는 시스템 안내를 두지 않고(TODO59), 잠금 사유는 Footer 진행 문구(Footer를 숨기면 본문 제출 영역)에만 표시한다.
영상·문항을 부모의 단일 세로 스크롤로 표시한다. 재생 영역 높이는 원본 영상 비율(메타데이터의 표시 크기) × 실제 가용 너비이며, 메타데이터 전·읽기 실패는 16:9, 세로 영상은 스크롤 가용 높이의 70%로 제한(하한 180)하고 제목·설명은 별도 공간을 차지한다(TODO60, API 필드 없음). 제출 결과 한 항목에 answers와 video를 포함한다.
VIDEO+SURVEY라는 별도 조합은 현재 계약에 없다.

## 5. API·클라이언트 고정 동작 및 주의사항

| 기능 | 전체 구현 범위 | 설정·계약 구분 |
|---|---|---|
| 인증 | SSO XML → 로그인 → Bearer, 토큰 만료 시 재로그인·재시도 | 인증 URL·실환경 통합 정책은 별도 연동 조건 |
| API | 로그인·단건 조회(`POST /p/api/wpf/popups`)·결과 1건 전송(`POST /p/api/wpf/popups/results`) (설계 35) | 요청·응답·경로는 인터페이스 계약서 참조 |
| 조회 | 한 번에 팝업 1건 표시. 표시 중에는 다른 조회 없음. 결과 저장 응답 `nextStatus`=AVAILABLE이면 즉시 조회, EMPTY·`popup=null`이면 가장 최근 `pollingIntervalSeconds`(30~60분) 대기, `nextStatus` 없음은 즉시 조회. 조회 실패 후 재조회 복구: DNS/연결 오류·타임아웃·500/502/503/504와 1회 재인증 후에도 실패한 401(로그인 실패 포함)은 10초×3회를 최대 3사이클(사이클 사이 30분), 이후 1시간마다 재시도. 400·403은 정상 조회 간격, 426은 업데이트 안내 후 종료(TODO45, 2026-11-11). HTTP 200 조회 응답을 처리하지 못하면(빈 본문·JSON 오류·표시 변환 실패) 장애 결과(`resultCode=400`·`resultDesc` UTF-8 1,000 Byte·확보한 `deliveryId`·`popupId`, `resultType` 없음)를 바로 전송하고, deliveryId가 있으면 저장 응답 `nextStatus`, 없으면 조회 간격 대기(계약서 §10.10) | 팝업 content의 옵션이 아님. 대기는 기동 시점 기준이 아니라 해당 응답 시점부터 계산 |
| 결과 | 닫기·숨김·제출 및 영상 정보, 메모리 결과 큐에 적재 후 1건씩 순서대로 전송(파일 미사용, 프로세스 종료 시 미전송분 유실 수용 — 2026-10-28 결정). 결과에 조회 응답의 `deliveryId` 포함. "다시 보지 않기"를 체크하고 닫으면 영상을 시청했어도 HIDDEN이 우선하며 video 블록을 보내지 않아 시청 정보·시청 완료가 기록되지 않음. "나중에 보기" 버튼으로 닫으면 LATER(체크 여부 무관, video 미포함) | 재전송은 같은 resultId 유지. ACCEPTED·DUPLICATE·REJECTED만 큐에서 제거하고 RETRYABLE_ERROR·INTERNAL_ERROR(실행당 3회)·응답 누락은 보관(설계 34). 일반 결과도 창이 닫히기 전에 큐에 적재 |
| 미전송 결과 복구 | 미종결 결과(전송 실패(401 재인증 실패 포함)·RETRYABLE_ERROR·재시도 남은 INTERNAL_ERROR)가 남으면 다음 팝업을 조회하지 않고 복구 간격(10초×3회 …) 뒤 재시도(결과 우선 A안은 2026-11-11 확정). 400 결과는 종결·삭제(45-3 확정), HTTP 2xx인데 응답 내용이 잘못된 결과(빈 본문·JSON 오류·resultId 불일치·status 누락/미지원 값)는 3회 재전송 후 삭제하고 조회 허용(INTERNAL_ERROR도 3회 후 삭제, TODO45 45-3, 2026-11-11), 배열 일괄 재전송 없음. 복구 재전송 결과의 EMPTY도 조회 간격 대기(설계 39-2). 큐 파일 읽기 불가 시 조회 보류(설계 39-1)는 메모리 전용 전환으로 해당 없음 | 2026-11-11 확정(TODO45 A안·45-3) |
| 제출 실패 | 필수 미응답·QUIZ 불합격·로컬 저장 실패 시 창 유지. QUIZ 불합격 안내에 유형별 문구(PU001 Q3)와 틀린 문항 번호 표시(설계 43) | 별도 JSON 제어 필드 없음 |
| 실행 | 개발 기본 백그라운드 실행(트레이 없음, `--tray`·`WPF_POPUP_TRAY_ENABLED=true`일 때만 트레이), **운영 빌드(2026-12-02)는 트레이 강제 true, 일반 실행은 버전정보 단일 메뉴·더블클릭(`-Demo` 시연은 기존 메뉴 유지)**, 전용 WPF Window는 검정 Header·상단 X·하단 닫기(Height 32 DIP·좌우 Padding 24 DIP·MinWidth 88 DIP), Window·버튼 Radius 0·로고 없음, 제품명 AssemblyProduct(없으면 어셈블리 이름)·버전 ClientVersion.Value, 개발·Demo 트레이는 기존 진단 메뉴 맨 위에 같은 버전정보 항목 추가(2026-12-03)·기존 업무 PopupAlert는 유지·최초 실행 HKCU 자동 시작 1회 등록(`WPF_POPUP_AUTOSTART_ENABLED`, 사용자 해제 존중)·개발/운영 빌드 설정 분리(운영 빌드는 EXE 옆 `appsettings.json`·앱 설정용 환경변수를 읽지 않고 내장 설정만 사용, 설계 75)·개발 빌드 전용 탈출키 `Ctrl+Alt+Shift+Q`(트레이 종료와 같은 정상 종료, 운영 빌드 없음)·단일 인스턴스·Demo 모드·예외 로그(`Logging.CrashLogEnabled`, 기본 true) 및 제한된 재시작·화면 변경 진단 로그(`Logging.DisplayDiagnosticsEnabled`, 기본 true, 설계 76). 인메모리 Demo 샘플 IMAGE·VIDEO는 appsettings `PopupApi.DemoMedia.ImageUrl`·`VideoUrl` 외부 URL을 우선 쓰고, 빈 값이면 EXE 옆 `Media` 파일(데모 미디어는 EXE에 내장하지 않음 — 2026-12-04, Debug 빌드만 테스트용 파일 복사), 둘 다 없으면 미디어 오류 표시(데모 미디어 없이도 빌드 가능). Demo 로그는 조회(POST /p/api/wpf/popups 요청과 Header·Footer·content를 포함한 단건 응답 JSON)와 결과 전송 요청·응답 JSON을 함께 쌓음. Demo도 AVAILABLE이면 같은 샘플 유형의 다음 1건을 이어서 표시. API Demo(`-Demo -Api` 또는 appsettings `DemoMode=true`+`DemoType=Api`, 설계 51·51-11, 인자 우선·`DemoMode=false`+`DemoType=Api`는 설정 오류)는 Demo 화면에서 Base URL·인증(입력 모드 로그인 JSON / SSO 프로세스 모드 `Auth.SsoUrl` 고정 GET → 로그인 API, 설계 51-12)·조회 요청 JSON을 입력해(`로컬 서버 사용` 체크박스로 Base URL·로그인 경로를 appsettings `PopupApi.DemoApiTargets.Local`·`Dev` 값으로 함께 전환, 입력칸 직접 수정 가능) 실제 단건 조회·결과 API를 수동 호출하고 실제 HTTP 요청·응답을 기록하며(HTTP 원문 보기: 요청줄·헤더·본문 원문 / JSON 보기: 본문 들여쓰기, 상태·시간 요약 칸, 토큰 값만 마스킹, 참고 서버 전용 장애 주입 헤더 X-Reference-*, 장애 주입 칸은 참고 서버 식별 헤더 X-Reference-Server를 받은 Base URL에서만 표시, 2026-11-30) 결과 전송 단계는 업무 status ACCEPTED·DUPLICATE(같은 resultId)일 때만 성공 표시, 조회 응답 처리 실패는 일반 실행과 같은 판정(`PopupErrorResult.FromQueryFailure`)으로 장애 결과(400)를 전송하고, 자동 폴링·nextStatus 연속 조회를 하지 않음. Demo JSON Validator는 WPF 수신/3117 저장 JSON을 로컬 검사해 ERROR·WARNING(누락 기본값)·PASS로 분류하고 유형별 예시를 제공(WPF 수신 모드는 WPF DTO 기본값·SizeMode AUTO 허용, 3117 모드는 서버 기본값 YAML·deliveryId/pollingIntervalSeconds 제거). "샘플" 창(2026-11-30 통합)은 유형별 JSON 예시(WPF 수신, 최소·전체 12건)와 3117 옵션 샘플(유형별 이론 가짓수, 기본 1건+옵션 1개 변경 샘플·규칙 위반 예시)을 한 창에서 고르며 적용 시 그룹에 맞게 검증 모드를 바꾸고, Validator 옆 "Error Sample"(장애 샘플) 버튼은 결과 수신(조회 응답 장애 9건: 빈 본문·깨진 JSON·width 타입 오류·미지원 popupType·deliveryId 없음·content 없음·showHeader 문자열·HTTP 401·500)과 결과 저장(결과 응답 11건: RETRYABLE R5030·INTERNAL R5000·REJECTED R4001·DUPLICATE(같은 resultId 재전송)·REJECTED R4002(다른 resultId 재저장)·R4004·ACCEPTED+R2001·resultId 불일치·HTTP 400·401·500) 카테고리로 나눠 HTTP 교환 1번을 WPF·Server 2열 × 요청·수신 2행(WPF 요청 / Server 수신·서버 처리 / WPF 수신·WPF 처리 / Server 응답, "JSON만 보기" 체크 시 요청·응답 본문만, "코드표" 버튼으로 응답 code·결과 status·장애 결과 400과 WPF 처리 표)으로 보여 주고, 결과 수신의 WPF 처리는 실제 역직렬화·표시 변환·장애 결과 생성 코드를 실행한 결과를 표시하며(API·결과 큐 미호출)([산정 문서](../examples/DTIY3117-option-samples.md)), "팝업 띄우기"는 ERROR 없는 정규화 JSON을 실제 팝업으로 표시하되 결과를 저장·전송하지 않음 | 인메모리 Demo 결과는 실제 서버·DB 저장과 구분(요청 JSON에 인증 헤더 없음, 샘플 유형 선택은 로그 줄에만 표시). API Demo는 개발계/검증계 검증 도구로 실제 전달 건·결과를 생성하며 계약 필드·외부 제공 범위를 바꾸지 않음. JSON Validator는 API·결과 큐를 호출하지 않는 진단 도구로 계약 일부만 검사하며 실제 표시를 보증하지 않음 |
| 전체화면 | 영상이 있는 모니터에서 재생, 전체화면 시 공통 Radius 0 | 플레이어와 창의 전체화면을 구분 |
| 자동 업데이트 | 구현 기능으로 포함하지 않음 | 설계 17은 폐기(2026-10-12) |

서버가 기간·대상·숨김·완료·재노출 유예를 판정하고 WPF에는 표시 순서상 첫 1건을 내려준다. TEXT·IMAGE 닫기(CLOSED)는 서버에서 완료로 처리하고, 미완료로 끝난 SURVEY·QUIZ·VIDEO와 나중에 보기(LATER, 모든 유형)는 결과 저장 시각부터 `pollingIntervalSeconds` 동안 조회에서 제외된다.
서버 DB·관리자 API·웹 입력 범위는 이 전체 WPF 기능 정의서의 지원 판정과 구분한다.
전체 기능 지원 표시는 모든 영상 엔진·Horizon·DPI 조합의 실환경 검증 완료를 뜻하지 않는다.
현재 남은 실측은 [설계 25](../../design/25_WPF_팝업_Header_외곽_UI_개선_TODO.md)와
[성능 측정 가이드](../../reviews/20261007_저사양_PC_VIDEO_측정_가이드.md)를 참고한다.

## 6. 전체 버전 한눈에 보기

| 유형 | 전체 제공 기능 | 최소 버전과의 주요 차이 |
|---|---|---|
| 공통 | 단건 순차 표시·크기 모드·9개 위치·폰트·Footer 링크·숨김·Overlay | 최소는 기본 표시 방식·위치·폰트 및 FIXED 중심 |
| TEXT | 서식 본문(제목·설명 문단 포함)·강조·하단 설명 및 링크 | 최소는 일반 본문(PlainText) 중심 |
| IMAGE | ADAPTIVE / FIT_TO_IMAGE, 이미지 치수·비율·설명·화면 상한 | 공통 창 크기 |
| VIDEO | 공통 컨트롤·시청량·음량·전체화면·배속·자동 및 반복 재생 | 최소는 기본 컨트롤·음량·전체화면·완료 비율 중심 |
| SURVEY | 문항 설명·필수 검증·선택 Row/Chip·주관식 | 최소 제공 범위와 공통 기능 확장 구분 |
| QUIZ | 객관식·주관식 채점·배점·합격점·재채점 | 최소는 주관식 정답·자동 채점 미제공 |
| VIDEO+QUIZ | 영상 시청 잠금·단일 스크롤·영상 및 답안 통합 결과 | 최소에서도 결합 모드 지원, 영상 확장 옵션은 별도 |

## 7. 기능 정의서의 관리 기준

기능 추가·수정·삭제 시 ALL과 WPF 에이전트 사양서를 함께 검토한다. ALL에는 구현 상태를 기록한다.
이름·JSON 위치·기본값·ENUM·고정 동작 변경은 이 문서·에이전트 사양서·인터페이스 계약서를 함께 갱신한다.
예제와 옵션 가이드가 영향을 받으면 같이 갱신하고 검증·미실행 항목을 CHANGELOG에 기록한다.
Word 생성 스크립트는 인터페이스 계약서와 이 정의서를 포함하며, 문서의 지원 여부만으로 배포·검증 완료를 선언하지 않는다.
