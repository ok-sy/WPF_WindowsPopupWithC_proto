# 변경 이력

## 2026-12-05-01 — chore: 로컬 XE 재설치·스키마 복원

- 이유: 로컬 개발 DB(Oracle 21c XE) 유실. 설치본·서비스·데이터 파일이 모두 없고 덤프 백업도 없어, Oracle XE를 다시 설치하고 저장소 스크립트로 로컬 스키마·샘플·개발 데이터를 재구성. 유실 전 로컬에서 직접 만든 테스트 데이터는 복원 대상이 아님.
- 변경(로컬 환경, 저장소 밖):
  - Oracle 21c XE(`OracleXE213_Win64.zip`, Oracle 서명 확인)를 `E:\Server\Oracle\`에 무인 설치(리스너 1521, EM Express 5550, AL32UTF8). 응답 파일의 빈 `DB_DOMAIN`이 깨진 문자로 넘어가 dbca가 실패(`DBT-10325`)해, 도메인 없이 dbca를 다시 실행해 CDB `XE`·PDB `XEPDB1` 생성. `XEPDB1` 상태 저장(SAVE STATE).
  - 스크립트 실행 순서: `00`(SYSTEM) → `01`·`02`·`21 POPUP.`(POPUP) → `10`(ZERO_RULE) → `03 ZERO_RULE`(POPUP) → `04`·`20`·`22`·`27`(ZERO_RULE). 이관 스크립트(06~26)는 01에 반영돼 있어 실행하지 않음.
- 변경(저장소): `db/oracle/README.md`에 「로컬 XE 재구성」 절 추가(실행 순서, 설치 옵션, 빈 `DB_DOMAIN`으로 인한 dbca 실패와 재실행 방법).
- 주요 파일: `db/oracle/README.md`.
- 검증: 각 스크립트 출력에 ORA·SP2·PLS 오류 0. POPUP 테이블 19·시퀀스 12·인덱스 46, ZERO_RULE 테이블 53·시퀀스 12, 샘플 팝업 4·사용자 4(샘플 3 + `master`)·문항 3, 공통코드 `0089` 2·`0090` 3·`0101` 23건, 메뉴 페이지 `/rgst-pop`·`/popup-common-guide`, ZERO_RULE의 POPUP 객체 권한 88건. 실DB 테스트(롤백 전용) `PopupQuestionDatabaseTest` 5·`WpfPopupDatabaseTest.nextPopupAndResultRoundTripOnOracle` 1·`WpfDeliveredResultDatabaseTest` 1 통과(skip 0, JDK 17 `D:\Apps\Java\jdk-17.0.12`). 후속: 전체 서버를 로컬 XE(`ZERO_RULE`, `CUSTOM_POPUP_SCHEMA=POPUP`)로 `:app:bootRun -Pprofile=local` 기동 → `Started App`. HTTP 확인: `POST /p/api/wpf/auth/login`(E1001) 200·Bearer 발급, 토큰으로 `POST /p/api/wpf/popups` 200(`SAMPLE-TEXT-001` TEXT, 전달 건 생성), 토큰 없이 401, `X-Client-Version` 없이 426, `/p/api-doc` 200. 로그의 ORA 오류는 `PK_BATCH_NODE` 중복(ORA-00001)뿐으로 README에 적힌 로컬 공통 스키마 기존 현상. WPF 앱 실연동·관리자 웹 화면 확인은 미실행. 확인용 조회로 로컬 E1001에 OPEN 전달 건 1건이 남음.
- 상태: 로컬 DB 복원 완료. 저장소 변경(README·이 기록) 커밋, 원격 미반영.

## 2026-12-04-08 — dev: 14_데모미디어EXE내장_삭제

- 이유: 1.0.0 배포 용량 점검. 단일 EXE 91.9MB 중 데모 샘플 미디어(내장 `demo-video.mp4` 9.4MB·`demo-image.jpg` 0.12MB)가 약 9.9MB를 차지하고, 데모 코드는 압축 후 약 0.08MB, 나머지 약 82MB는 self-contained .NET·WPF 런타임. 모든 사용자 PC에 .NET 런타임을 설치·관리하는 방식보다 런타임 포함 배포 유지가 비용이 적어, 데모 기능은 유지하고 샘플 미디어만 배포물에서 제외.
- 변경:
  - `popup-frameWork/Popup/Media/demo-image.jpg`·`demo-video.mp4`를 `scripts/fixtures/media/`로 이동(개발 저장소 전용·반입 제외), `Media/.gitkeep` 삭제.
  - `Popup.csproj`: 데모 미디어 EmbeddedResource 삭제. Debug 빌드만 `scripts/fixtures/media/*`를 출력 폴더 `Media\`로 복사(폴더가 없으면 생략 — 반입 소스 빌드 영향 없음).
  - `DemoMediaPathService`: 내장 리소스를 사용자 캐시(`%LOCALAPPDATA%/Popup/DemoMedia`)에 추출하던 단계 삭제. 순서는 설정 URL → EXE 옆 Media 파일 → 없으면 미디어 오류 화면(예외 없음).
  - 하네스 미디어 경로: `verify-popup-parity.cjs`·`verify-completion-ux-43.cjs` → `scripts/fixtures/media`.
  - 주석·문서: appsettings·`PopupClientSettings`·`DemoPopupDataService` 주석, WPF README 「폐쇄망 Demo 미디어」, `OFFLINE_WPF_BUILD.md`, WPF ALL·AGENT 사양, TODO14 후속 절(용량 측정·결정·결과).
- 측정(임시 사본 Release publish, 반입본과 같은 옵션): 단일 EXE 91,915,598 → 82,009,948 Byte(−9.9MB), 폴더형 publish 215.6MB → 206.1MB, `popupSample.dll` 10.16MB → 0.64MB. 데모 코드는 DLL 메타데이터 기준 추정(IL 83KB·문자열 약 75KB·Demo 창 BAML 15KB, 압축 후 약 0.08MB)이며 삭제하지 않음. WebView2(약 0.9MB)는 VIDEO 재생용이라 대상 아님.
- 주요 파일: `popup-frameWork/Popup/Popup.csproj`, `popup-frameWork/Popup/Services/DemoMediaPathService.cs`, `scripts/fixtures/media/*`, `scripts/verify-popup-parity.cjs`·`verify-completion-ux-43.cjs`, 문서.
- 검증: Popup Debug 빌드 경고·오류 0, Debug 출력 `Media\`에 두 파일 복사 확인. PopupWindowTests 801(`CheckCloseButtonAfterDisplayChange` 보조 모니터 환경 문제로 제외), ApiDemoTests 207, RichTextTests 141, BehaviorTests 1,452, `verify-popup-parity` 149, `verify-completion-ux-43` 86 통과. `build-wpf-offline.ps1 -SingleFile`(PROD) 결과 `popupSample.exe` 82,009,948 Byte, 출력에 Media 폴더 없음. 폐쇄망 Demo 미디어 표시(URL 설정 시)는 미실행.
- 상태: 커밋·원격 반영. 1.0.0 반입본 20261205에는 미반영(미디어 포함 상태) — 다음 반입본부터 적용.

## 2026-12-04-07 — docs: 20261205 반입본(1.0.0) 생성

- 이유: 반입 준비. 1.0.0 정식 버전(태그 `v1.0.0`, a1dce30)을 폐쇄망에 제공. 20261203(5ceab00)은 폐쇄망 적용 결과를 받지 못해, 적용이 확인된 20261126(53d4d41)을 직전 기준으로 20261203 내용까지 모두 포함해 대체.
- 변경:
  - 변경 요약 `.offline-cache/notes-20261205.md`: `notes-20261203.md`를 바탕으로 "1.0.0 — 2026-12-03 이후 변경" 절 추가(1.0.0 채택, 스크롤바 공통화 웹·WPF 앱 전체, WPF 스크롤 영역 구조 변경, TEXT 본문 아래 여백·하단 설명 상자, 설문 디자인 V1 삭제와 `SurveyDesigns` 폴더 삭제 안내, 개발·Demo 트레이 버전정보, `list-wpf-font-faces.ps1` 포함, PPT·Word·PDF 갱신, 1.0.0 기준 미실행 항목).
  - 옵션 `-Date 20261205 -PreviousExport 20261126 -PreviousCommit 53d4d41 -NotesFile -VerifyBuild`(서버·DB 제외, 53d4d41 이후 서버·DB 변경 없음). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 61·M 22·D 3, WPF 소스 109, 문서 227 + CI 이미지 2. 주석 간략화 웹 55개 파일·805줄, WPF 84개 파일·1,689줄. npm 변경 없음.
- 검증: 주석 간략화 검증 불일치 0, WPF 원본·간략화본 Release·Debug DLL 해시 동일. 폴더형 publish·단일 EXE(91,916,622 Byte) 빌드(`-VerifyBuild`). TAR 3개 검증, TGZ SHA256 `e2a9d73c9cda7081536b76bafb7076d37860f81fae630cae172b680bd94006ec`(18,320,975 Byte). 누락 점검: `popupScrollbar.ts`·`PopupScrollBarStyles.xaml`·`PopupScrollBar.cs`·`SurveyStyles.xaml`·`list-wpf-font-faces.ps1`·PPT 2종·Word·PDF·CI 이미지 포함, DELETE 목록에 `SurveyDesigns/SurveyStyles.V1·V2.xaml`, `globalStyle.ts`·RgstPop 없음, 반입 appsettings에 `SurveyDesignVersion` 없음, 반입 PDF가 작업 트리와 같음.
- 미완료: 폐쇄망 반입·적용(로컬 수정본 기준 diff 반영), Closed 프리셋 값 입력 후 Release 빌드, 폐쇄망 확인 요청(스크롤바 모양·배율, 취소선, 기본 글꼴, 실제 크기 보기 전체 화면, 운영 트레이 버전정보).
- 상태: 반입본 생성·검증 완료(`offline-export/20261205`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.

## 2026-12-04-06 — docs: 1.0.0_정식버전_채택

- 이유: 웹 미리보기·WPF 팝업의 요구 기능과 웹·WPF 화면 정합(스크롤바·본문 간격 포함)이 로컬 검증 기준으로 갖춰져 프로토타입 단계를 마치고 1.0.0을 정식 버전으로 채택. 이 저장소는 1.0.0 제공(폐쇄망 반입본)까지 맡고, 운영자·운영 단계는 폐쇄망 담당자가 폐쇄망에서 진행.
- 변경:
  - 버전 번호는 이미 1.0.0(WPF `Popup.csproj` `Version` 1.0.0·`AssemblyVersion`/`FileVersion` 1.0.0.0, 웹 `package.json` 1.0.0)이라 값은 바꾸지 않음. 이 기록을 포함한 커밋에 Git 태그 `v1.0.0`을 붙임.
  - `README.md` 머리에 1.0.0 채택·범위(1.0.0 제공까지, 운영은 폐쇄망)·버전 위치 안내. 저장소 이름 `_proto`는 원격 주소 유지를 위해 그대로.
  - `AGENTS.md` 변경 이력 문체 규칙의 "프로토타입 단계" 문구를 "1.0.0 정식 버전 제공까지가 범위, 운영자·운영 단계는 폐쇄망에서 진행"으로 수정(없는 역할·절차를 지어내지 않는 규칙은 유지).
  - `ACTIVE_TASKS` 반입본 행을 1.0.0 반입본(20261205) 기준으로 갱신.
  - 인터페이스 `WPF_Popup_API_Interface_v3.7.docx`·`.pdf` 재생성(부록 B 원본 `WPF_POPUP_ALL_SPEC.md` 3.3 스크롤바·본문 간격·앱 전체 스크롤바 행이 바뀜, 계약 버전 3.7 유지). Excel `WPF_SPEC_v3.11.xlsx`는 원본(`POPUP_INTERFACE_SPEC.md`) 변경이 없어 그대로.
- 주요 파일: `README.md`, `AGENTS.md`, `docs/policies/ACTIVE_TASKS.md`, `docs/interfaces/WPF/WPF_Popup_API_Interface_v3.7.docx`·`.pdf`.
- 검증: Word 생성(표 39·제목 103)·Word 필드 갱신 후 PDF 내보내기 완료. 1.0.0 기준 미실행 항목(알려진 잔여): 관리자·WPF 실화면, Windows 배율 125% 이상, Release 빌드 실서버 호출, 폐쇄망 반입·적용과 폐쇄망 확인 요청(취소선·기본 글꼴·실제 크기 보기 전체 화면·운영 트레이 버전정보·스크롤바), 보조 모니터 환경 검사 1건(`CheckCloseButtonAfterDisplayChange`, 테스트 판정 기준 문제로 보류).
- 상태: 커밋·원격 반영, 태그 `v1.0.0` 원격 반영.

## 2026-12-04-05 — dev: 61-23_앱전체스크롤바_공통화_수정

- 이유: 팝업 범위로 적용한 공통 스크롤바(2026-12-04-03)를 Demo 창 등 앱의 다른 창에도 같게 맞춰 앱 안 스크롤 모양을 하나로 통일.
- 변경:
  - WPF: 스크롤바 리소스(Thumb 브러시·뷰포트 변환기·페이지 버튼·Thumb·세로/가로 템플릿·`PopupScrollBarStyle`·암시적 ScrollBar 스타일)를 `PopupStyles.xaml`에서 `Views/Windows/PopupScrollBarStyles.xaml`로 분리. `App.xaml` 리소스가 이 사전을 합쳐 Demo·옵션 설정·JSON 검증기·관리 화면 등 모든 창의 ScrollBar(ScrollViewer·TextBox·ListBox·ComboBox 기본 템플릿 포함)에 적용. `PopupStyles.xaml`도 같은 사전을 합쳐 App 리소스가 없는 테스트·외부 호스트에서도 팝업 모양 유지(키 이름 변화 없음).
  - 테스트: ApiDemoTests `CheckAppScrollBars61_23` 추가(App 리소스를 올린 뒤 인메모리 Demo 창·옵션 설정 창의 모든 ScrollBar가 공통 템플릿·폭 15인지 확인).
  - 문서: TODO61-23 결과(결정 2 범위 확대), ACTIVE_TASKS, WPF ALL 사양 3.3·AGENT 사양 5.1.
- 주요 파일: `popup-frameWork/Popup/App.xaml`, `popup-frameWork/Popup/Views/Windows/PopupScrollBarStyles.xaml`·`PopupStyles.xaml`, `scripts/ApiDemoTests/Program.cs`, 문서.
- 검증: Popup Debug 빌드 경고·오류 0. ApiDemoTests 207건, PopupWindowTests 801건(`CheckCloseButtonAfterDisplayChange` 보조 모니터 환경 문제로 제외), RichTextTests 141건 통과. 인메모리 Demo 실행 후 창 캡처로 왼쪽 패널 스크롤바 모양 확인. 배율 125% 이상·폐쇄망 반입은 미실행.
- 상태: 커밋·원격 반영. 폐쇄망 반입 시 WPF 재빌드 필요.

## 2026-12-04-04 — dev: 61-23_TEXT본문하단여백_수정

- 이유: 스크롤 영역 공통화(2026-12-04-03) 후 남은 TEXT 본문 치수 차이 정리. WPF 본문 아래 Margin 16 때문에 본문 끝 아래 빈 공간이 웹 24·WPF 40으로 달랐고, 하단 설명 간격(웹 16·WPF 32)과 상자 안쪽 여백·테두리도 달랐음. 본문이 거의 꽉 찰 때 WPF에만 스크롤바가 생겨 줄바꿈까지 달라질 수 있어 웹 값을 기준으로 통일. 스크롤바 공통화로 웹 캡처가 바뀐 가이드 PPT·그림도 함께 갱신.
- 변경:
  - WPF `TextPopupView.xaml`: `PlainTextBlock`·`RichTextPanel` 아래 Margin 16 삭제. 하단 설명을 `BottomDescriptionBox`(Border, 위 간격 16·Padding 16·테두리 1 #1F000000·모서리 4·배경 #F8F9FC — 웹 MUI outlined Paper `p:2`와 같음) 안 `BottomDescriptionText`로 변경(기존 TextBlock Padding 14·테두리 없음·#FAFAFB). 표시 여부는 상자에 적용.
  - 테스트: `CheckPopupScrollBar61_23`에 간격 검사 추가(본문·하단 설명 끝 아래 공통 24만, 하단 설명 간격 16·안쪽 16·테두리 1·모서리 4).
  - 가이드 PPT: 「공통 팝업 UI 가이드 · WEB과 WPF (화면 기본값).pptx」를 새 캡처로 `build-ui-guide-default-deck.py` 재생성(스크롤바 15로 문항 너비 446 → 441, 스크롤바 모양 갱신). 예시판 「공통 팝업 UI 가이드 · WEB과 WPF.pptx」는 1~3장 그림의 헤더 아래 본문만 새 캡처로 교체(헤더 제목·치수선·참고 글 유지, 치수 값 변화 없음 — TEXT 줄 높이·좁은 창 스크롤바 모양만 바뀜). PPT는 웹 미리보기 캡처라 WPF 간격 변경 자체로 바뀌는 그림은 없음.
  - 레이아웃 가이드 그림: `PARITY-TEXT-560x750`·`PARITY-TEXT-NARROW-LONG`의 guide/side, `PARITY-VIDEO`·`PARITY-VIDEO-QUIZ` side를 새 실측 캡처로 교체(수치 표는 변화 없음).
  - 문서: TODO61-23 결과, ACTIVE_TASKS, WPF ALL 사양 3.3·AGENT 사양 5.1, 레이아웃 가이드 TEXT 행.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/TextPopupView.xaml(.cs)`, `scripts/PopupWindowTests/Program.cs`, `docs/design/61_popup_layout_guide/*.pptx`·`*.png`, 문서.
- 검증: Popup Debug 빌드 오류 0. PopupWindowTests 801건 통과(`CheckCloseButtonAfterDisplayChange`는 보조 모니터 환경 문제로 제외), RichTextTests 141, `verify-popup-parity` 149 통과. PPT 캡처(`PARITY_DECK=1`·`default`) 재실행 후 이전 실측과 비교: 예시판 치수 변화 없음, 기본값 판 문항·선택지·영상 너비 446 → 441. LibreOffice로 두 PPT 렌더링해 1·3·6장 겹침·넘침 없음 확인. 실화면·배율 125% 이상·폐쇄망 반입은 미실행.
- 상태: 커밋·원격 반영. 폐쇄망 반입 시 WPF 재빌드 필요.

## 2026-12-04-03 — dev: 61-23_팝업스크롤바_공통화_수정

- 이유: 스크롤바 디자인 일치를 필수 요건으로 확정(2026-12-04-01). 폐쇄망 웹 전역 CSS 스크롤바를 기준으로 관리자 미리보기와 WPF 팝업 안 스크롤바를 같게 맞추고, 스크롤 영역 위치·여백은 UI/UX 기준으로 웹 구조(스크롤바가 본문 오른쪽 끝, 여백이 내용과 함께 스크롤)에 WPF를 맞춤.
- 변경:
  - 실측(Edge, 100%, 오버레이 스크롤바 끔): 폭·가로 높이 15, Thumb 채색 7(사방 4 투명)·#C4C4C4·반원 끝, 화살표·트랙 색·hover/active 변화 없음, 최소 Thumb 17.
  - 웹: `popupScrollbar.ts` 신규(`POPUP_SCROLLBAR`·`popupScrollbarSx`), `PopupPreview` 창 루트에 적용해 본문·이미지 설명·주관식 입력 등 팝업 안 모든 스크롤에 같은 규칙. 설문 전용 `scrollbarWidth: thin`·8px 규칙 삭제(표준 속성은 Chromium에서 webkit 규칙을 무시시키므로 쓰지 않음). 로컬 폐쇄망 재현 `styles/globalStyle.ts`에 확인된 스크롤바 규칙 추가(반입 제외 파일). 포팅 가이드에 파일 추가.
  - WPF: `PopupStyles.xaml` `PopupScrollBarStyle`(팝업 리소스 범위 암시적 ScrollBar 스타일, 세로·가로 템플릿, 투명 페이지 버튼·Thumb 15 클릭 영역 유지), `PopupScrollBar.cs`(치수, Thumb 최소 17 뷰포트 보정 `PopupScrollViewportConverter`, 스크롤 영역 확장 `BleedToBody`). SurveyStyles 설문 전용 8 폭 스크롤바·10 간격·관련 브러시 삭제. 스크롤 영역을 창 본문 끝까지 넓히고 28/24 여백을 내용 안쪽으로: TEXT(하단 설명도 스크롤 안으로 이동), SURVEY/QUIZ(제목·설명 머리말을 스크롤 안으로 이동, 760 최대 너비는 머리말·문항·제출 영역에 각각), VIDEO+QUIZ(공용 스크롤, 영상 높이 상한은 기존 가용 높이 유지), IMAGE 설명(여백 16을 글자 Margin으로). 본문 제출 영역(공통 푸터를 끈 경우)만 고정. 관리 화면 등 팝업 밖 UI는 영향 없음.
  - 테스트·하네스: `scripts/verify-popup-scrollbar-61.cjs`(+entry) 신규, PopupWindowTests `CheckPopupScrollBar61_23` 신규, `CheckVideoQuizAspect60` 가용 높이 기준을 확장 전 높이로 보정. 로컬 전용 BehaviorTests의 V1 전용 디자인 검사 실행 제외(V1 삭제 후속).
  - 문서: TODO61-23 결정·구현 결과, ACTIVE_TASKS, WPF ALL 사양 3.3·AGENT 사양 5.1, popup-frameWork README 설문 절, 레이아웃 가이드 760 설명.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupScrollbar.ts`·`PopupPreview.tsx`, `zero-rule-web/main/styles/globalStyle.ts`, `popup-frameWork/Popup/Views/Windows/PopupStyles.xaml`·`PopupScrollBar.cs`, `popup-frameWork/Popup/Views/Contents/TextPopupView.xaml(.cs)`·`SurveyPopupView.xaml(.cs)`·`SurveyStyles.xaml`·`VideoQuizPopupView.cs`·`ImagePopupView.xaml(.cs)`, `scripts/verify-popup-scrollbar-61*.`, `scripts/PopupWindowTests/Program.cs`, 문서.
- 검증: Popup Debug 빌드 경고·오류 0. 웹 `tsc --noEmit`·eslint 오류 0. `verify-popup-scrollbar-61` 46건(TEXT·아주 긴 TEXT·SURVEY·IMAGE 설명 × 전역 CSS 유무: 폭 15, 채색 x 4~10, 화살표 없음, Thumb = max(17, 비율), 본문 끝·머리글 아래·푸터 위, 글자 28/24 시작). PopupWindowTests 34개 검사 738건 통과(신규 21건: 같은 관계 + 트랙 페이지 이동·Thumb 끌기·최소 Thumb 끝 위치; `CheckCloseButtonAfterDisplayChange`는 기존 보조 모니터 환경 문제로 제외). RichTextTests 141, BehaviorTests 1,452(V1 전용 제외), `verify-popup-parity` 149, `verify-popup-preview-61` 486, `verify-popup-guide-registry` 676, `verify-image-preview` 49, `verify-survey-rich-text-55` 81, `verify-completion-ux-43` 86, `verify-strike-62` 343 통과. `measure-text-wrap-61` 168문단 줄 수 차이 0·줄바꿈 위치 차이 4·높이 2px 초과 16(기존 16과 같음). WPF 캡처(PopupParityCapture)로 TEXT·SURVEY 스크롤바 위치 육안 확인. 실화면 확인·배율 125% 이상·Release 빌드·폐쇄망 반입은 미실행.
- 상태: 커밋·원격 반영. 폐쇄망 반입 시 WPF 재빌드 필요. 폐쇄망 웹은 전역 규칙과 팝업 루트 규칙이 같은 값이라 중복 적용되어도 모양 동일.

## 2026-12-04-02 — dev: 56_설문디자인V1_삭제

- 이유: SURVEY·QUIZ 문항 디자인을 V2로 확정. 원복용으로 보존하던 V1과 버전 선택 구조를 폐기하고 V2를 고정 사용(이후 팝업 스크롤바 공통화에서 V1 스크롤 스타일까지 맞출 필요가 없어짐).
- 변경:
  - WPF: `SurveyDesigns/SurveyStyles.V1.xaml` 삭제, `SurveyStyles.V2.xaml` → `Views/Contents/SurveyStyles.xaml` 이동(내용 동일, V1 비교 주석만 정리). `SurveyDesign.cs`는 `CreateResources()`만 남김(`Versions`·`Latest`·`Current`·`Normalize` 삭제). V1 전용 분기 삭제: 디자인 키 `SurveyReserveSelectedBold`·`SurveyShowChoiceHint`, 굵은 글자 높이 예약 `StableChoiceText`(선택 안내는 항상 표시, 선택지는 일반 TextBlock). appsettings `PopupApi.SurveyDesignVersion`·`PopupClientSettings.SurveyDesignVersion`·`MainWindow` 읽기 삭제(옛 설정 파일에 키가 남아 있어도 무시되어 오류 없음).
  - 웹: `SurveyPreview.tsx`의 `surveyDesigns{V1,V2}`·`SURVEY_DESIGN_VERSION`·`SurveyDesignVersion` 타입을 V2 값의 `surveyDesign`(choiceRadius·colors) 하나로 정리하고 `flatQuestions`·`selectedBold`·`selectedRing`·`rowCheckAlways`·`choiceHint` 분기를 V2 동작으로 고정. 화면 결과는 기존 V2와 같음.
  - 테스트·검사: PopupWindowTests V1 회귀 검사를 "버전 선택·V1 리소스 없음" 검사로 교체, RichTextTests V1 서식 상속 검사 삭제, `verify-popup-guide-registry.cjs` 주관식 높이 검사를 단일 `SurveyStyles.xaml` 기준으로 변경.
  - 문서: `popup-frameWork/README.md`(설정 예시·표·설문 디자인 절), TODO56 진행 기록(V2 고정 메모, 당시 V1 서술은 이력으로 유지), `61_POPUP_LAYOUT_GUIDE.md` 경로. WPF ALL·AGENT 사양·인터페이스 계약은 디자인 버전·설정 키 기술이 없어 변경 없음(검토만). API·DB·저장 JSON 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/SurveyDesign.cs`·`SurveyStyles.xaml`·`SurveyPopupView.xaml(.cs)`, `popup-frameWork/Popup/MainWindow.xaml.cs`·`Models/PopupClientSettings.cs`·`appsettings.json`, `zero-rule-web/main/src/features/PopupcommonComponent/SurveyPreview.tsx`, `scripts/PopupWindowTests/Program.cs`, `scripts/RichTextTests/Program.cs`, `scripts/verify-popup-guide-registry.cjs`, `popup-frameWork/README.md`, `docs/design/56_SURVEY_QUIZ_선택상태_응답안내_UX_TODO.md`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`.
- 검증: PopupWindowTests·RichTextTests Debug 빌드 경고·오류 0. RichTextTests 141건 통과. PopupWindowTests 전체 실행은 `CheckCloseButtonAfterDisplayChange`에서 기존 환경 문제(주 모니터 아래 보조 모니터)로 중단 → 나머지 33개 검사 이름 지정 실행 717건 통과(설문 색·OX·선택 한도·안내 문구·디자인 고정 포함). 웹 `tsc --noEmit`·`eslint SurveyPreview.tsx` 오류 0, `verify-popup-guide-registry` 674·`verify-survey-rich-text-55` 81·`verify-completion-ux-43` 86·`verify-popup-preview-61` 486건 통과. 실화면 확인·Release 빌드는 미실행.
- 상태: 커밋(ce1fe4f)·원격 반영. 폐쇄망 반입 시 WPF 재빌드 필요(appsettings `SurveyDesignVersion` 키는 남아 있어도 무시됨). 로컬 전용 BehaviorTests의 V1 참조 정리는 2026-12-04-03에서 수행.

## 2026-12-04-01 — doc: 61-23_폐쇄망웹기준_팝업스크롤바_공통화_TODO

- 이유: 폐쇄망 관리자 TEXT 미리보기와 WPF 스크롤바 외형 차이 확인. 외형 통일을 필수 요구사항으로 변경하고 실제 적용 WEB CSS를 기준으로 WPF를 맞출 필요.
- 변경: TODO61-23 SCR-04 및 외형 통일 결정표 갱신, 12-04 후속에 폐쇄망 `globalStyle.ts` 79~80행 CSS(15px/#C4C4C4/투명 4px/radius 8px/padding-box), WEB·WPF 스크롤 구조 대조, 공통 스타일 적용 범위 및 구현·결정·회귀 검증 항목 기록. 기존 줄 높이 보정 유지, Track/hover/active 등 미확인 값과 영역 위치/여백은 실측 후 결정. ACTIVE_TASKS 기존 SCR 진행 항목에 구현 대기 명시.
- 주요 파일: `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: 제공 폐쇄망 CSS 소스·DevTools 사진과 Git main c8a38a5 코드/기존 TODO 정적 대조. Astra 자문 미실행(도구 미제공). 구현·빌드·실행·폐쇄망 반입 미실행.
- 상태: TODO 문서 반영(b52826d)·원격 반영. 구현은 2026-12-04-03. 코드·API·DB 변경 없음.

## 2026-12-03-03 — dev: 운영트레이_개발Demo버전정보메뉴_추가

- 이유: 버전정보 창이 운영 빌드 일반 실행에서만 열려, 개발 빌드·`-Demo`에서는 확인할 수 없었음. 개발 중 같은 안내창(제품명·버전)을 확인할 필요.
- 변경: `App.CreateTrayIcon()` 개발·Demo 분기 메뉴 맨 위에 「버전정보」(+구분선) 추가 — 운영과 같은 `ShowVersionInfoMenuItem_Click`(중복 열기 방지 동일). 기존 관리 화면·재조회·자동 실행·종료 메뉴와 더블클릭(관리 화면)은 그대로. 운영 일반 실행 메뉴(버전정보 단일)는 변경 없음. 문서: WPF README, ALL·AGENT 사양, POL-15-04, TODO(20261028 후속) 합의·검증 항목.
- 주요 파일: `popup-frameWork/Popup/App.xaml.cs`, `popup-frameWork/README.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/policies/POL-15.md`.
- 검증: `Popup.csproj` Debug·Release 빌드 경고·오류 0, PopupWindowTests `CheckVersionInfo20261202`·`CheckBackgroundStartupA16` 25건, BehaviorTests 1,717건 통과. 트레이 메뉴를 띄우는 실화면 확인은 미실행(메뉴 구성은 자동 검사 대상 아님).
- 상태: 커밋·원격 반영. 다음 반입본부터 포함(20261203에는 없음).

## 2026-12-03-02 — dev: 62-5_글꼴값확인스크립트반입_추가

- 이유: 폐쇄망 Youandi 글꼴(YouandiNewKr Text·YouandiModern TextRegular)의 취소선 위치·두께를 확인할 때 쓰는 `scripts/list-wpf-font-faces.ps1`이 지금까지 어느 반입본에도 들어가지 않았음을 확인(TODO28·62 문서에는 폐쇄망 실행 명령만 안내). WPF 실제 팝업은 범위 밖 취소선 위치를 0.3em으로 보정하므로 급하지 않아 다음 반입부터 포함.
- 변경: `scripts/export-offline-package.ps1` 3-popup-frameWork 고정 포함 파일에 `scripts/list-wpf-font-faces.ps1` 추가. 주석 간략화 대상(.cs·.xaml·.ts·.tsx)이 아니라 스크립트 설명 주석은 그대로 반입된다. 이미 생성한 20261203 반입본은 다시 만들지 않음.
- 주요 파일: `scripts/export-offline-package.ps1`.
- 검증: PowerShell 구문 분석 오류 0, 스크립트에 개인 PC 경로 없음 확인. 반입본 생성은 미실행(다음 반입 때 적용).
- 상태: 커밋·원격 반영. 다음 반입본부터 포함.

## 2026-12-03-01 — docs: 20261203 반입본 생성

- 이유 · 반입 준비. 20261202 반입본을 반입하지 못해 삭제(2026-12-02-07)했으므로, 폐쇄망 적용이 확인된 20261126(53d4d41)을 직전 기준으로 다시 생성. 20261202 내용에 운영 트레이·버전정보 창, 반입 소스 주석 간략화, Git 이력 번들 폐기·로컬 수정본 기준 반영 안내, 이름 변경 README가 더해짐.
- 변경 ·
  - 인터페이스 `WPF_Popup_API_Interface_v3.7.docx`·`.pdf` 재생성(5ceab00) — 부록 B 원본 `WPF_POPUP_ALL_SPEC.md` 실행 행(운영 트레이·버전정보)이 바뀜. Excel `WPF_SPEC_v3.11.xlsx`는 원본 변경이 없어 그대로.
  - 변경 요약 `.offline-cache/notes-20261203.md`: `notes-20261202.md`를 바탕으로 반입 방식 변경(번들 없음·폐쇄망 로컬 수정본 기준 diff 반영), 주석 간략화(`COMMENTS-*.txt`, diff에 주석 차이가 많이 보임), 운영 트레이·버전정보, 폐쇄망에서 바꾸는 이름(README 안내)을 추가하고 9-git-history 항목을 "넣지 않음"으로 교체.
  - 옵션 `-Date 20261203 -PreviousExport 20261126 -PreviousCommit 53d4d41 -NotesFile -VerifyBuild`(서버·DB 제외, 53d4d41 이후 서버·DB 변경 없음). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 60·M 22·D 3, WPF 소스 107, 문서 227 + CI 이미지 2. 주석 간략화 웹 54개 파일·801줄, WPF 83개 파일·1,675줄. npm 변경 없음, 새 삭제 0(누적 24).
- 검증 · 주석 간략화 검증 불일치 0, WPF 원본·간략화본 Release·Debug DLL 해시 동일. 폴더형 publish·단일 EXE(91,922,766 Byte) 빌드(`-VerifyBuild`). TAR 3개 검증, TGZ SHA256 `f4136a2dbf62574a9d24f25c7021b044144c3f91e66dc927bd59f94c88408e25`(18,292,748 Byte). 누락 점검: `set-wpf-api-target.ps1`·`wpf-api-targets.json`·Word·PDF·Excel·CI 이미지·`COMMENTS-*.txt` 포함, RgstPop·`globalStyle.ts`·`wpf-api-reference`·9-git-history 없음, scene-router RgstPop 참조 0, 반입 PDF가 작업 트리와 같음. README-IMPORT 기준 5ceab00·직전 20261126(53d4d41).
- 미완료 · 폐쇄망 반입·적용(로컬 수정본 기준 diff 반영), Closed 프리셋 값 입력 후 Release 빌드, 폐쇄망 확인 요청(취소선·기본 글꼴·실제 크기 보기 전체 화면·운영 트레이 버전정보 창).
- 상태 · 반입본 생성·검증 완료(`offline-export/20261203`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.

## 2026-12-02-07 — docs: 20261202 반입본 미반입·삭제

- 이유: 20261202 반입본(기준 1594813)을 폐쇄망에 반입하지 못해, 다음 반입은 폐쇄망 적용이 확인된 20261126(53d4d41)을 직전 기준으로 다시 만들 필요.
- 변경: 로컬 산출물 `offline-export/20261202/`(약 90MB)와 `.offline-cache/git-history-20261202/`(약 8.1MB, 번들 폐기로 사용처 없음) 삭제. 변경 요약 `.offline-cache/notes-20261202.md`는 다음 반입 요약의 바탕으로 유지. 문서의 "마지막 번들 20261202"를 "마지막으로 반입된 번들 20261126"으로 정정(TODO14 결정표·`OFFLINE_WPF_BUILD.md`·2026-12-02-03 항목). ACTIVE_TASKS 반입본 재생성 행 갱신, 2026-12-01-04 상태에 미반입·삭제 표시.
- 주요 파일: `docs/policies/ACTIVE_TASKS.md`, `OFFLINE_WPF_BUILD.md`, `docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md`, `version-history/CHANGELOG.md`(삭제한 산출물은 Git 제외 대상).
- 검증: 삭제 전 두 폴더가 Git 무시 대상임을 확인, 삭제 후 `offline-export` 최신 폴더 20261126 확인.
- 상태: 커밋·원격 반영. 다음 반입본은 `-PreviousExport 20261126 -PreviousCommit 53d4d41`로 생성 예정(미생성).

## 2026-12-02-05 — dev: 운영트레이_제품명레지스트리명안내_추가

- 이유: 배포 제품명과 자동 시작 레지스트리 이름은 개발 저장소에서 확정하지 않고 폐쇄망에서 직접 정하기로 결정. 코드는 그대로 두고 수정 위치·영향만 문서로 남김.
- 변경: `popup-frameWork/README.md` 운영 트레이·버전정보 절에 「폐쇄망에서 바꾸는 이름」 추가 — 제품명(`Popup.csproj` `<Product>` 추가), 자동 시작 Run 값 이름(`WindowsStartupService.StartupValueName`), 이력 키(`DefaultStateRegistryKeyPath`), 선택 사항으로 중복 실행 방지 이름(`App.SingleInstanceMutexName`)의 현재 값·위치·영향. `<AssemblyName>`은 XAML pack URI 때문에 바꾸지 말 것, 이름 변경 시 옛 Run 값·이력 키 정리 명령 안내. 기존 "실제 배포명 결정 시 `<Product>`로 지정" 문구 대체. TODO(20261028 후속) 결정표·ACTIVE_TASKS 갱신.
- 주요 파일: `popup-frameWork/README.md`, `docs/design/20261028_WPF_백그라운드기본_자동시작_TRAY옵션_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: 안내한 위치·현재 값을 소스(`Popup.csproj`, `WindowsStartupService.cs`, `App.xaml.cs`, `VersionInfoDialog.xaml.cs`)와 대조. 코드 변경 없음, 빌드·실행 불필요.
- 상태: 커밋·원격 반영. 폐쇄망 수정·빌드는 폐쇄망 측 작업.
- 후속 보완(같은 날): 「AssemblyName은 바꾸지 않는다」를 변경 절차로 교체 — csproj, pack URI 8곳(6개 파일) 일괄 치환 명령, 선택 항목(app.manifest·Demo 안내 글자), bin/obj 삭제 후 재빌드, 유형별 팝업·로고·버전정보 확인, 자동 시작 Run 값·이력 키 정리. EXE 파일 속성 표 추가(Release 빌드 `VersionInfo` 실측: 파일 설명·제품 이름·회사 = AssemblyName 기본값, 원래 파일 이름·내부 이름 = `popupSample.dll`, 제품 버전 `1.0.0+커밋`) — `<AssemblyTitle>`·`<Product>`·`<Company>`·`<Copyright>`·`<FileVersion>`·`<Version>`으로 AssemblyName 변경 없이 바꿀 수 있고, 원래 파일 이름만 AssemblyName 변경이 필요함을 정리. 검증: 참조 위치를 소스 검색(`popupSample;component` 8건)으로 대조, `ClientVersion.ReadVersion`이 `+` 앞만 쓰는 것 확인. 임시 사본에서 절차 수행(AssemblyName `renamedPopup` + 경로 치환, bin·obj 삭제 후 빌드) → PopupWindowTests 6개 검사 240건 통과(설문·이미지·OX·영상 푸터·버전정보 창), EXE 속성 원래 파일 이름 `renamedPopup.dll` 확인. csproj만 빠진 상태(경로만 치환)에서는 팝업 생성 시 XAML 리소스 오류로 실패함도 확인. 폐쇄망 빌드 스크립트·단일 EXE로는 미수행.

## 2026-12-02-04 — dev: 14_운영반입소스_주석간략화_추가

- 이유: 폐쇄망에 전달하는 소스는 기능 설명 1~2줄 수준의 주석만 두고, 로컬·Git 원본의 설계 근거·이력 주석은 유지하기 위한 TODO14 후속 구현. 방식은 반입 패키지 사본에서 변환, 범위는 웹·WPF, Git 이력 번들은 폐기(2026-12-02-03)로 결정.
- 변경:
  - `scripts/simplify-export-comments.cjs` 신규: `simplify`는 묶음 폴더의 `.cs`·`.xaml`·`.ts`·`.tsx` 주석 덩어리(연속 `//`, `///`, 여러 줄 `/* */`·`<!-- -->`)마다 기능 설명 2줄만 남김. 정책 번호만 있는 줄·`- in/out` 줄·구분선은 다른 설명이 없을 때만 남기고, 블록 여닫는 줄·문서 주석 XML 태그 줄은 항상 유지. `[실연동]`·`[옵션]`·`[주의]` 등 표식과 보안·라이선스 줄 보존, 도구 지시어 덩어리 통째 보존. `--keep` 경로·`--baseline`(웹 M 파일의 원래 주석) 제외. `verify`는 원본 사본과 결과를 비교(TS는 TypeScript 토큰 열, C#·XAML은 주석 제거 후 코드, 대상 외 파일 바이트·파일 목록·BOM·줄바꿈).
  - `scripts/export-offline-package.ps1`: WPF 묶음 생성 뒤 간략화 단계 추가. 원본 사본·웹 baseline 파일을 `.offline-verify\comments-<날짜>`에 두고 simplify·verify 실행, WPF 원본·결과를 NuGet 반입본으로 Release·Debug(`DebugType=none`, `XamlDebuggingInformation=false`) 빌드해 `popupSample.dll` 해시 비교. 하나라도 어긋나면 중단. `COMMENTS-<묶음>.txt`를 TGZ에 넣고 README-IMPORT에 안내. 옵션 `-KeepFullComments`·`-CommentMaxLines`·`-CommentKeepPaths`(기본: 웹 인계 샘플 `features/PopupcommonComponent/sample/`).
  - 문서: TODO14 후속(결정·구현·검증), ACTIVE_TASKS, `OFFLINE_WPF_BUILD.md` 4절.
- 주요 파일: `scripts/simplify-export-comments.cjs`, `scripts/export-offline-package.ps1`, `docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md`, `OFFLINE_WPF_BUILD.md`.
- 검증:
  - DLL 비교 방식 사전 확인: 같은 소스를 다른 경로에서 빌드해도 Release DLL 동일, 주석만 지우면 동일, 실제 리터럴을 바꾸면 달라짐. Debug는 XAML 줄 정보 때문에 달라져 `XamlDebuggingInformation=false`로 끄고 동일 확인.
  - 20261202 반입본 사본 대상 단독 실행: 웹 56·WPF 83 파일 간략화, verify 불일치 0, WPF Release·Debug DLL 해시 원본과 동일.
  - 반입 스크립트 시험 생성(HEAD 71cc241, `-Date 20261203`, 임시 출력 폴더): 웹 대상 63개 중 54개·801줄, WPF 대상 94개 중 83개·1,675줄 삭제, 검증 불일치 0, Release·Debug DLL 동일, TAR·TGZ 검사 통과. 생성 전후 `popup-frameWork`·`zero-rule-web` 작업 트리 변경 없음.
  - 짧은 경로(8.3 이름)를 `-OutputRoot`로 주면 기존 TAR 목록 대조에서 상대 경로 계산이 어긋나 실패함(이번 변경과 무관, 긴 경로로 실행).
- 상태: 커밋·원격 반영. 실제 `offline-export` 반입본 생성(`-VerifyBuild` 포함)과 폐쇄망 적용 확인은 다음 반입 때 진행.

## 2026-12-02-03 — dev: 14_Git이력번들반입_삭제

- 이유: 폐쇄망 반입에서 Git 이력 번들(9-git-history)을 더 이상 쓰지 않기로 결정. TODO14 후속(반입 소스 주석 간략화)에서 번들은 원본 주석·이력을 그대로 담아 간략화 사본과 충돌하고, 폐쇄망 웹·WPF 폴더도 TAR 소스로 갱신할 수 있어 번들 유지 비용(필터 규칙 고정·연속성 확인)이 필요 없어짐.
- 변경:
  - `scripts/export-offline-package.ps1`: `-GitHistoryDir` 인자와 9-git-history 묶음 생성·MANIFEST·README 행·반입 절차 7번 삭제. README-IMPORT에 번들 폐기 안내 추가.
  - `scripts/export-git-history-bundle.sh` 삭제(마지막으로 반입된 번들은 20261126, 이력은 Git에 남음).
  - `OFFLINE_WPF_BUILD.md` 4절 번들 명령·설명을 폐기 안내로 교체, `popup-frameWork/.gitignore` Media 무시 사유 주석 정정.
- 주요 파일: `scripts/export-offline-package.ps1`, `scripts/export-git-history-bundle.sh`(삭제), `OFFLINE_WPF_BUILD.md`, `popup-frameWork/.gitignore`.
- 검증: 스크립트 PowerShell 구문 분석 오류 0. 반입본 시험 생성은 다음 항목(주석 간략화 포함본)에서 함께 실행.
- 상태: 커밋·원격 반영.
- 후속 정정(같은 날): 폐쇄망 웹·WPF 폴더를 "TAR 소스로 덮어씀"으로 안내했던 것을 "폐쇄망 로컬 수정본을 기준으로 이어 감(반입 TAR를 별도 폴더에 풀어 MANIFEST·diff로 비교해 반영, 폐쇄망 수정 유지, 통째 덮어쓰기 금지)"으로 정정. README-IMPORT 번들 안내·3-popup-frameWork 행·반입 절차 3번, `OFFLINE_WPF_BUILD.md` 4절, TODO14 결정표 수정. 검증: 스크립트 구문 분석 오류 0.

## 2026-12-02-02 — doc: 14_운영반입소스_주석간략화_TODO_추가

- 이유: 로컬 개발 근거·상세 주석을 유지하되 폐쇄망 전달 소스의 일반 설명은 1~2줄 수준으로 간략화하기 위한 구현 전 검토사항 정의.
- 변경: 기존 `docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md`에 후속 TODO 추가. 적용 범위·변환 시점·Git Bundle 연속성·필수 주석 예외·검증 방식은 **미결**로 남기고 `docs/policies/ACTIVE_TASKS.md`에 대기 항목 등록.
- 근거: `scripts/export-offline-package.ps1`의 `Export-TreeBundle()`는 WPF 소스를 원본 복사하며, `scripts/export-git-history-bundle.sh`의 별도 Git 이력은 원본 주석을 보존. 후속 구현에서는 주석 제외 코드 불변과 폐쇄망 subtree 동기화를 확인해야 함.
- 검증: Git main 기준 관련 스크립트·TODO·정책의 정적 검토 및 문서 반영 확인. 컴파일·테스트·패키지 생성·실환경 검증은 미실행.
- 상태: **TODO 문서만 Git 반영**. 소스 주석·빌드·반입 스크립트·기능 코드는 변경하지 않음.


## 2026-12-02-01 — dev: 운영트레이_버전정보안내창_구현

- 이유: 운영 EXE의 트레이를 기본 표시하고 사용자 메뉴를 버전정보로 제한하며, 클라이언트가 선호하는 Windows 기본 알림창에 가까운 직각형 버전정보 창 제공.
- 변경:
  - `StartupOptions.Resolve`: 운영 빌드(`BuildProfile.AllowsExternalConfiguration=false`)는 내장 `Startup.TrayEnabled=false`에도 tray=true 고정. 개발/Debug는 명령행·환경변수·설정 우선순위 유지.
  - `App.CreateTrayIcon`: 운영 일반 모드는 「버전정보」 한 항목만 노출, 트레이 더블클릭도 동일 창. 운영 `-Demo` 시연 메뉴는 기존 유지. 개발·Demo 트레이의 관리 화면·재조회·자동 실행 토글·종료는 유지. 창 중복 생성 방지·앱 종료 처리.
  - `VersionInfoDialog.xaml(.cs)`: 전용 Window, 검정 Header·상단 X·하단 닫기, Window·버튼 Radius 0, 하단 Height 32 DIP·MinWidth 88 DIP·좌우 Padding 24 DIP, 로고 없음. 제품명 AssemblyProduct 메타데이터(없으면 어셈블리 이름), 버전 ClientVersion.Value. 일반 팝업 및 PopupAlert 수정 없음.
  - `PopupWindowTests.CheckVersionInfo20261202`: 빌드별 TrayEnabled·안내창의 외곽·버튼·버전 표시 속성 검사 추가. 기존 CheckBackgroundStartupA16의 운영 프로필 기본 Tray 기대값 보완.
  - TODO(20261028)·설계75·POL-15·ACTIVE_TASKS·WPF 사양 2종·WPF README·설정 주석을 정합성 갱신.
- 주요 파일: `popup-frameWork/Popup/App.xaml.cs`, `Services/StartupOptions.cs`, `Views/Windows/VersionInfoDialog.xaml(.cs)`, `scripts/PopupWindowTests/Program.cs`.
- 검증: Git 기준 소스 정적 검토 및 변경 파일·설정·문서 참조 대조. 실행 환경에 Windows .NET SDK가 없어 컴파일, PopupWindowTests 실행, 운영 EXE·단일 파일 빌드, Windows/폐쇄망 실화면은 미검증.
- 검증 보완(로컬 Windows): `Popup.csproj` Debug·Release 빌드 경고·오류 0. PopupWindowTests는 `CheckCloseButtonAfterDisplayChange`를 뺀 33개 검사 721건 통과(`CheckVersionInfo20261202`·`CheckBackgroundStartupA16` 포함), BehaviorTests 1717·RecoveryTests 255 통과. 제외 1건은 주 모니터 아래 보조 모니터(DISPLAY4, Y=1440) 때문에 "화면 밖으로 밀린 창"이 다른 모니터 위에 놓이는 환경 요인으로, 변경 전 커밋 028ffaa 워크트리에서도 같은 위치에서 실패해 이번 변경과 무관함을 확인. 단일 EXE 게시·트레이 실표시·버전정보 창 실화면·폐쇄망은 미실행. TODO(20261028 후속)·ACTIVE_TASKS 검증 상태 갱신.
- 남은 사항: **공식 배포 제품명 미확정**. 현재는 프로젝트 어셈블리 Product 값 사용; 확정 시 `Popup.csproj`의 `<Product>`를 승인된 값으로 지정. 실제 트레이 메뉴·X/하단 닫기·Esc·Enter·DPI·업무 폴링 연속성을 실기기에서 검증.
- 상태: 구현 소스·테스트 정의·문서 Git 반영, 빌드·자동 회귀 완료, 실화면·폐쇄망 검증 대기. 서버·Oracle·관리자 웹·API 계약 변경 없음. 검증 보완 커밋 원격 반영.

## 2026-12-01-04 — docs: 20261202 반입본 생성

- 이유 · 반입 준비. 폐쇄망 적용이 확인된 20261126(53d4d41) 이후 API 경로 설정화·Demo 도구(TODO51), IS063 공통코드 스토어·import 진입점(TODO68·69), 미리보기 표시 모드·본문 줄높이·기본 글꼴(TODO61-23·24), 취소선 위치(TODO62-5), 샘플 저장 검증·0101 기본 크기 검증이 쌓임.
- 변경 ·
  - 인터페이스 `WPF_Popup_API_Interface_v3.7.docx`·`.pdf` 재생성(`export-interface-word.ps1`·`export-interface-pdf.vbs`) — 부록 B 원본 `WPF_POPUP_ALL_SPEC.md`가 바뀜. Excel `WPF_SPEC_v3.11.xlsx`는 원본(계약서·서버 분기 가이드) 변경이 없어 그대로.
  - `scripts/export-offline-package.ps1`: 3-popup-frameWork에 `scripts/set-wpf-api-target.ps1`·`scripts/wpf-api-targets.json` 추가. `OFFLINE_WPF_BUILD.md` 3절이 빌드 전 이 스크립트 실행을 안내하는데 반입 목록에 없었음. 참고 서버 `wpf-api-reference`·`run-wpf-api-reference.ps1`는 서버 성격이라 기본 제외 유지.
  - 변경 요약 `.offline-cache/notes-20261202.md`(API 경로 설정·빌드 전 스크립트와 Closed 프리셋 최초 입력, Demo 화면, 취소선 보정, 기본 글꼴, 줄 간격, 실제 크기 보기, IS063 0101 스토어·초기값, `loadPopupDefaultCodes` 삭제, 0101 기본 ≤ 최대, IS063 저장 검사, import 진입점, 문서·Word·PDF, 폐쇄망 확인 요청 3건).
  - 히스토리 번들 `bash scripts/export-git-history-bundle.sh -d 20261202 -p (20261126 번들)`: 연속(main 6ba5040 → 7495df3, 32개 추가), 민감값·제외 경로·트리 차이 점검 0.
  - 옵션 `-Date 20261202 -PreviousExport 20261126 -PreviousCommit 53d4d41 -NotesFile -GitHistoryDir -VerifyBuild`(서버·DB 제외). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 60·M 22·D 3, WPF 소스 105(설정 스크립트 2 포함), 문서 227 + CI 이미지 2, 히스토리 번들 5. npm 변경 없음, 새 삭제 0(누적 24).
- 검증 · 폴더형 publish·단일 EXE(91,918,158 Byte). TAR 4개 검증, TGZ SHA256 `ec2319a76c832350738e1cb7d0349b468fee04e7acbdccb8d3cb024961b3d763` 일치(26,745,798 Byte). 누락 점검: `set-wpf-api-target.ps1`·`wpf-api-targets.json`·Word·PDF·`WPF_SPEC_v3.11.xlsx`·CI 이미지 포함, RgstPop·`globalStyle.ts`·`wpf-api-reference`·`run-wpf-api-reference.ps1` 없음, scene-router RgstPop 참조 0. `IS063M02Sample.tsx`·`popupDefaults.ts`·`popupSampleData.ts`·`PopupPreview.tsx`·`DemoWindow.Api.cs`·`appsettings.json`이 작업 트리와 같음(줄바꿈 제외). README-IMPORT 기준 1594813·직전 20261126(53d4d41).
- 미완료 · 폐쇄망 반입·적용, Closed 프리셋 값 입력, 폐쇄망 확인 요청(취소선·기본 글꼴·전체 화면).
- 상태 · 반입본 생성·검증 완료(`offline-export/20261202`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음. **2026-12-02 미반입·삭제**(2026-12-02-07).

## 2026-12-01-03 — dev: 68_0101기본크기최대검증_추가

- 이유: PopupcommonComponent 점검에서 공통코드 0101의 WIDTH=900·MAXW=800이 둘 다 적용돼 기본 가로 900px과 최대 가로 800px이 함께 반환되는 것을 확인. `applyPopupDefaultCodes`는 최소 ≤ 최대, 기본 ≥ 최소만 확인하고 기본 ≤ 최대는 확인하지 않아, IS063 등 최대 초과를 막는 화면에서 새 폼이 만들자마자 저장 조건을 위반함.
- 변경:
  - `popupDefaults.ts` `applyPopupDefaultCodes`: 관계 확인에 "기본 크기 ≤ 최대 크기" 단계 추가(최소 ≤ 최대 다음, 기본 ≥ 최소 앞). 어긋나면 그 축의 기본 크기·최대를 파일 값으로 되돌리고 `ignored`에 `WIDTH/MAXW`(`HEIGHT/MAXH`)·'기본 크기가 최대 크기보다 큼'을 남김. 되돌린 기본 크기가 MINW보다 작으면 다음 단계가 최소도 되돌려 축마다 최소 ≤ 기본 ≤ 최대가 유지됨.
  - 테스트 `scripts/verify-rgstpop-quiz-rule.cjs`: WIDTH 900·MAXW 800 → 가로 축만 파일 값(560·1200), 세로 코드는 유지 / MINW 600 + WIDTH 900 + MAXW 800 → 최소까지 되돌림 검사 2건 추가.
  - 문서: `ADMIN_POPUP_PREVIEW_COMPONENTS.md` popupDefaults 행.
- 보류: 미리보기 전용 타입 분리(`withPreviewFallback` 반환 타입)는 미리보기 props·공통 크기 함수 시그니처·가이드 전반을 바꿔야 해 효과 대비 범위가 커 제외. 이미지 자동 맞춤 반영 코드의 공통화(RgstPop·IS063 중복)는 RgstPop이 반입 대상이 아니라 급하지 않아 제외.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupDefaults.ts`, `scripts/verify-rgstpop-quiz-rule.cjs`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 검증: 웹 `tsc` 0·eslint 0, `verify-rgstpop-quiz-rule` 54건, `verify-popup-common-sample-69` 86건 통과. 폐쇄망 0101 실값 적용 확인은 미실행(다음 반입 대상).
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-12-01-02 — dev: 69_IS063저장검증_수정

- 이유: 개발분 점검에서 IS063M02 샘플의 저장 예시가 화면과 다른 값을 내는 경우 두 가지를 확인. (1) 동영상+퀴즈 또는 동영상에서 일반 퀴즈로 바꾸면 영상 입력칸은 사라지지만 `changeSampleType`이 `videoEnabled`만 지우고 `SAMPLE_CONTENT_KEYS.QUIZ`에 `videoUrl`이 있어, 이전 영상 URL이 저장 JSON에 남음. (2) 저장 처리가 퀴즈 점수 규칙만 확인해 문항이 없는 설문도 저장 예시가 열림(등록 화면 `PopupEditorDialog`는 `validatePopupQuestions` 사용).
- 변경:
  - `sample/popupSampleData.ts` `toSampleScreenValues`: QUIZ는 `content.videoEnabled === true`일 때만 `videoEnabled`·`videoUrl`을 저장 값에 담음. 편집값은 유지해 동영상+퀴즈로 다시 바꾸면 입력한 영상 URL이 돌아옴.
  - `sample/IS063M02Sample.tsx` `save`: 설문·퀴즈는 퀴즈 규칙 확인 다음에 규칙 적용값(`effective`) 기준 `validatePopupQuestions`를 호출해 기존 공통 오류 문구로 안내. `[옵션]` 주석을 실제 동작 설명으로 변경.
  - 테스트 `scripts/verify-popup-common-sample-69.cjs`: 빈 설문 저장 → '문항을 한 개 이상' 안내·저장 예시 미표시, 동영상+퀴즈 영상 URL 저장 → 일반 퀴즈 전환 시 입력칸 숨김·저장 값에 `videoUrl`·`videoEnabled` 없음 → 동영상+퀴즈 복귀 시 URL 복원 검사 추가.
  - 문서: `POPUP_FRONT_SAMPLE_HANDOVER.md` 샘플 저장 값·저장 행.
- 보류: 로컬 첨부의 `blob:` 주소가 저장 예시에 표시되고 교체 시 해제되지 않는 점은 미리보기 전용 샘플이며 `[실연동]` 주석(업로드 응답 URL로 교체)이 있어 이번 범위에서 제외.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/sample/popupSampleData.ts`, `sample/IS063M02Sample.tsx`, `scripts/verify-popup-common-sample-69.cjs`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`.
- 검증: 웹 `tsc` 0·eslint 0(변경 파일), `verify-popup-common-sample-69` 86건(기존 81 + 신규 5), `verify-popup-pick-fields` 34건 통과. 실화면 확인은 미실행.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-12-01-01 — dev: 51_Demo로그인로그분류_수정

- 이유: 개발분 점검에서 로그인 경로를 `/p/api/closed/login`처럼 `/auth/`가 없는 경로로 바꾸면 로그인에 성공해도 Demo HTTP 로그가 `[HTTP]`로 표시되는 것을 확인. 로그 구분(`HttpCategory`)이 조회·결과는 설정 경로로 판정하면서 로그인만 `/auth/` 포함 여부로 판정해 2026-11-30-14·18의 경로 설정화와 어긋남.
- 변경:
  - `DemoWindow.Api.cs`: 연결 적용 시 사용한 LoginPath를 `_apiLoginPath`로 보관. `HttpCategory(url, loginPath)`는 요청 경로 끝이 현재 LoginPath와 같으면 `[로그인]`(앞 `/` 보정·끝 `/` 제거), 경로를 모를 때만 기존 `/auth/` 포함 판정. HTTP 로그 줄과 상세 보기 상태 줄(`DemoWindow.xaml.cs`)이 같은 값을 넘김.
  - 테스트 `scripts/ApiDemoTests`: `/p/api/closed/login` 설정 경로 → `[로그인]`, 경로 미지정 시 `[HTTP]`, 기존 `/auth/` 경로 유지 검사. 모의 서버 로그인(`/p/api/demo/login`) 흐름에서 HTTP 로그 줄이 `[로그인] POST /p/api/demo/login`인지 검사.
- 주요 파일: `popup-frameWork/Popup/DemoWindow.Api.cs`, `popup-frameWork/Popup/DemoWindow.xaml.cs`, `scripts/ApiDemoTests/Program.cs`.
- 검증: Debug `popupSample.exe` 실행 중이라 별도 출력 폴더로 빌드 — 경고·오류 0, ApiDemoTests 205 통과(참고 서버 연동은 미실행). 영상 root 절대경로 지적은 `application-local.yml` 로컬 전용 설정(2026-10-18-03, 커밋 대상 아님)이라 변경하지 않음.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-11-30-18 — dev: 51_참고서버_경로설정화·appsettings경로_실행스크립트_추가

- 이유: WPF 조회·저장·로그인 경로를 appsettings로 바꿔도 참고 서버(wpf-api-reference)는 경로가 코드(컨트롤러·토큰 필터·테스트)에 고정돼 있어 같은 경로로 연동 검증하려면 Java를 고치고 다시 빌드해야 했음.
- 변경:
  - 참고 서버: `application.properties`에 `reference.query-path`·`result-path`·`login-path`(기본 기존 경로). `ReferenceController`는 클래스 경로 대신 `@PostMapping("${reference.…}")`, `ReferenceTokenFilter`는 같은 설정값으로 토큰 검사. 필터 경로 비교를 `getServletPath()`에서 요청 URI(컨텍스트 경로 제외)로 변경 — MockMvc 등에서 서블릿 경로가 비어 필터 검사가 건너뛰어지던 문제(토큰 없는 깨진 본문이 401 대신 400) 보완. `ReferencePathConfigTest`(설정 경로 응답·토큰 필터 401·기본 경로 404) 추가. `api-test.http`에 기본 경로 기준 안내.
  - `scripts/run-wpf-api-reference.ps1`(신규): `popup-frameWork/Popup/appsettings.json`의 `QueryPath`·`ResultPath`·`Auth.LoginPath`를 읽어 `--reference.*-path`로 jar 실행. `-Background`(PID 출력)·`-WhatIf`·`-Port`·`-SettingsPath`·`-JavaHome`, JDK 탐색(JAVA_HOME → `C:\Program Files\Java\jdk-17*` → PATH). 문구 ASCII(PowerShell 5.1).
  - WPF `MainWindow.xaml.cs`: 경로 적용(`ConfigurePaths`)을 설정 읽기 함수에서 앱 시작(생성자)으로 이동 — 설정만 읽는 검증 코드가 전역 경로를 되돌리지 않게 함.
  - 테스트 `scripts/ApiDemoTests`: 참고 서버 연동 로그인 경로를 `WPF_TEST_LOGIN_PATH`로 지정 가능, 경로를 바꿔 실행하면 끝까지 그 경로였는지 검사.
  - 문서: `wpf-api-reference/README.md` 'WPF appsettings 경로로 실행하기 (단계별)'(실행 위치·파일 위치·1 빌드 → 2 경로 → 3 실행 → 4 Demo 연결 → 5 자동 검증), `popup-frameWork/README.md` 4-1 안내.
- 주요 파일: `wpf-api-reference/src/main/java/reference/wpf/controller/ReferenceController.java`, `ReferenceTokenFilter.java`, `src/main/resources/application.properties`, `src/test/java/reference/wpf/ReferencePathConfigTest.java`, `scripts/run-wpf-api-reference.ps1`, `popup-frameWork/Popup/MainWindow.xaml.cs`, `scripts/ApiDemoTests/Program.cs`, `wpf-api-reference/README.md`.
- 검증: 참고 서버 `mvn package` 9건 통과·jar 재빌드. 스크립트로 변경 경로(`/p/api/closed/popup/next`·`/result`·`/p/api/closed/login`) 기동 시 변경 로그인 200·기본 조회 경로 404 확인. WPF 빌드 경고·오류 0, ApiDemoTests 기본 203 / 변경 경로(모의) 204 / 변경 경로 + 스크립트로 띄운 참고 서버 연동 214, BehaviorTests 1717, RecoveryTests 255 통과. 폐쇄망 실제 경로는 미적용.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-11-30-17 — dev: 51_API주소·경로_설정스크립트·가이드_추가

- 이유: 로컬과 폐쇄망의 BaseUrl·조회/저장/로그인 경로·SSO 주소가 달라 환경을 옮길 때마다 appsettings 여러 줄을 손으로 고쳐야 했고, Release EXE는 빌드 때 설정만 읽어 빌드 전에 값이 맞는지 확인할 수단이 필요함.
- 변경:
  - `scripts/set-wpf-api-target.ps1`(신규): `-Target Local|Closed`로 `scripts/wpf-api-targets.json` 프리셋 값을 `Popup/appsettings.json`의 `PopupApi.BaseUrl`·`QueryPath`·`ResultPath`·`Auth.LoginPath`·`Auth.SsoUrl` 줄에 반영. 값 직접 지정(`-BaseUrl` 등, 프리셋보다 우선), `-Show`(현재 값), `-WhatIf`(미리보기). 줄 단위 치환으로 주석·배치 유지, UTF-8(BOM 없음)·원래 줄바꿈 유지. 프리셋의 BaseUrl·QueryPath·ResultPath가 비면 오류로 중단(로컬 주소가 남은 채 빌드 방지), 경로는 앞 `/` 보정·끝 `/` 제거, BaseUrl은 http(s) 검사. PowerShell 5.1 호환을 위해 스크립트 문구는 ASCII.
  - `scripts/wpf-api-targets.json`(신규): Local(현재 로컬 값)·Closed(LoginPath만 `/p/api/auth/sso/login`, 나머지 빈 값 — 폐쇄망 값은 최초 1회 입력).
  - 문서: `popup-frameWork/README.md` 4-1 'API 주소·경로 설정 (로컬 / 폐쇄망)'(실행 위치 = 저장소 루트, 관련 파일 위치표, `$PSScriptRoot` 기준이라 전체 경로 실행 가능), `OFFLINE_WPF_BUILD.md` 3절 빌드 전 설정, 루트 `README.md` 안내.
- 주요 파일: `scripts/set-wpf-api-target.ps1`, `scripts/wpf-api-targets.json`, `popup-frameWork/README.md`, `OFFLINE_WPF_BUILD.md`, `README.md`.
- 검증: appsettings 사본으로 `-Show`, 빈 Closed 프리셋 오류 중단, `-Target Closed` + 값 지정(경로 `/` 보정·BaseUrl 끝 `/` 제거, SsoUrl 유지), `-Target Local` 복귀 후 원본과 파일 해시 동일 확인(Windows PowerShell 5.1). 실제 폐쇄망 값 적용·Release 빌드는 미실행.
- 상태: 구현·검증 완료(폐쇄망 값 미입력), 커밋·원격 반영.

## 2026-11-30-16 — dev: 51_API_Demo_장애주입_참고서버연결시만_표시_수정

- 이유: '장애 주입'은 참고 서버(wpf-api-reference)에서만 동작하는데 개발계·검증계 연결에서도 항상 보여 혼동 여지가 있고, 실서버 요청에 시나리오 헤더가 붙을 수 있음. 장애 동작 설명은 Error Sample 창이 맡고, 장애 주입은 참고 서버 연결에서만 쓰도록 한정.
- 변경:
  - 참고 서버 `ReferenceTokenFilter.java`: 모든 응답(401·400 포함)에 `X-Reference-Server: wpf-api-reference` 헤더 추가(식별용, 실제 계약 아님). `ReferenceApiTest`에 로그인 200·조회 401 응답 헤더 검사 추가.
  - `DemoWindow.xaml`·`DemoWindow.Api.cs`: 장애 주입 칸 기본 숨김. 현재 Base URL 응답에서 `X-Reference-Server`를 받으면 표시하고 로그 `[장애 주입] 참고 서버 … 확인`. 다른 Base URL로 연결을 바꾸면 숨기고 고른 장애를 '꺼짐'으로 되돌림(같은 주소에서 인증 대상만 바꾸면 유지).
  - 테스트 `scripts/ApiDemoTests`: 모의 서버 식별 헤더(기본 켬), 첫 응답 전 숨김·응답 후 표시, 인증 대상만 바꾸면 유지, 헤더 없는 서버는 숨김, 다른 Base URL 전환 시 숨김·꺼짐 검사.
  - 문서: `wpf-api-reference/README.md`, `WPF_POPUP_ALL_SPEC.md`.
- 주요 파일: `wpf-api-reference/src/main/java/reference/wpf/controller/ReferenceTokenFilter.java`, `wpf-api-reference/src/test/java/reference/wpf/ReferenceApiTest.java`, `popup-frameWork/Popup/DemoWindow.Api.cs`, `DemoWindow.xaml`, `scripts/ApiDemoTests/Program.cs`.
- 검증: 참고 서버 — JDK 17·Maven(IntelliJ 포함본, 오프라인 캐시 `D:\Apps\maven-repo`) `mvn package` 테스트 8건 통과·jar 재빌드, jar 기동 후 로그인 응답 헤더 확인. WPF — 빌드 경고·오류 0, ApiDemoTests 203(모의 서버) / 213(새 jar 참고 서버 연동 포함), BehaviorTests 1717 통과. Demo 화면 실조작은 미실행.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-11-30-15 — dev: 51_Demo_모드전환버튼_추가

- 이유: 인메모리 Demo와 API Demo를 오갈 때마다 실행 인자를 바꿔 다시 실행해야 해 확인 흐름이 끊김. 모드마다 결과 큐·HTTP 연결·로그가 달라 창 안 전환 대신 프로세스 재실행으로 상태 혼합을 피함.
- 변경:
  - `DemoWindow.ModeSwitch.cs`(신규)·`DemoWindow.xaml`·`DemoWindow.xaml.cs`: 상단 모드 배지 옆 전환 버튼(인메모리 → 'API 모드로 전환', API → '로컬 샘플로 전환'). 확인 창(API 모드는 미전송 결과 건수 안내) 후 반대 모드 인자(`--demo` ↔ `-Demo -Api`) + `--restarted`로 같은 EXE를 실행하고 `App.ExitAgent`로 정상 종료. 단일 실행 잠금은 기존 `--restarted` 대기(최대 5초)를 사용, 그 밖의 인자(`--tray` 등)는 유지.
  - 테스트 `scripts/ApiDemoTests`: 전환 인자 계산(모드 인자 교체·`--restarted` 중복 제거·기타 인자 유지) 검사.
  - 문서: `popup-frameWork/README.md` Demo Mode 설명.
- 주요 파일: `popup-frameWork/Popup/DemoWindow.ModeSwitch.cs`, `DemoWindow.xaml`, `DemoWindow.xaml.cs`, `scripts/ApiDemoTests/Program.cs`.
- 검증: WPF 빌드 경고·오류 0, BehaviorTests 1714, ApiDemoTests 197 통과. Debug EXE에서 버튼 클릭·확인으로 `--demo` → `-Demo -Api --restarted`('Popup Demo Mode — API'), 다시 `--demo --restarted`('Popup Demo Mode') 전환과 이전 프로세스 종료 확인. 단일 EXE(Release) 전환은 미실행.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-11-30-14 — dev: 51_조회·결과저장_API경로_설정화_수정

- 이유: 로컬과 폐쇄망의 단건 조회·결과 저장 API 경로가 달라 환경을 옮길 때마다 코드 문자열을 고쳐야 했고, 같은 경로가 실제 호출·API Demo 판정·장애 샘플 창 등 여러 곳에 중복돼 하나만 바꾸면 Demo 로그 구분·단계 표시가 어긋남.
- 변경:
  - `Services/PopupApiService.cs`: 경로를 `QueryPath`·`ResultPath`(기본 `DefaultQueryPath`·`DefaultResultPath`) 한 곳으로 모으고 `ConfigurePaths`로 설정값 적용(앞 `/` 보정, 끝 `/` 제거, 빈 값은 기본값). 조회 2곳·결과 저장 1곳 호출이 이 값을 사용.
  - `appsettings.json`·`Models/PopupClientSettings.cs`·`MainWindow.xaml.cs`: `PopupApi.QueryPath`·`ResultPath` 항목 추가, 설정 로드 시 `ConfigurePaths` 호출.
  - 경로 판정 통일: `DemoWindow.Api.cs`(로그 구분 `HttpCategory`, 단계 표시), `Services/HttpExchangeRecorder.cs`(`IsResultRequest`), `Services/DemoFaultHeaderHandler.cs`(장애 주입 헤더 대상), `DemoWindow.xaml.cs`(로컬 Demo 조회 로그 url), `DemoFaultScenarios.cs`(장애 샘플 창 표시)가 위 값을 참조. 기존 `…/popups`·`…/popups/results` 끝 문자열 비교를 설정 경로 비교로 변경.
  - 테스트 `scripts/ApiDemoTests`: 설정 경로로 로그 구분이 바뀌는지, 빈 값이 기본값으로 돌아가는지 검사.
  - 후속: 테스트 모의 서버(`MockServer`)가 고정 경로 대신 `PopupApiService.QueryPath`·`ResultPath`로 조회·저장을 받고, 테스트의 경로 기대값도 같은 값을 참조. 환경변수 `WPF_TEST_QUERY_PATH`·`WPF_TEST_RESULT_PATH`로 경로를 바꿔 API Demo 흐름 전체를 돌릴 수 있음(참고 서버 연동은 기본 경로 전용). 경로 설정 검사는 끝나면 원래 값으로 복원.
  - 문서: `popup-frameWork/README.md` 설정표, `WPF_AGENT_SPEC.md` 3.1·설정 예시.
- 주요 파일: `popup-frameWork/Popup/Services/PopupApiService.cs`, `appsettings.json`, `Models/PopupClientSettings.cs`, `MainWindow.xaml.cs`, `DemoWindow.Api.cs`, `DemoWindow.xaml.cs`, `DemoFaultScenarios.cs`, `Services/HttpExchangeRecorder.cs`, `Services/DemoFaultHeaderHandler.cs`, `scripts/ApiDemoTests/Program.cs`.
- 검증: WPF 빌드 경고·오류 0, BehaviorTests 1714, RecoveryTests 255, ApiDemoTests 196 통과. 후속: ApiDemoTests 기본 경로 203 / 변경 경로 203 통과로 기록했으나, 검사 중 설정 읽기(`LoadPopupClientSettings`)가 경로를 appsettings 값으로 되돌려 변경 경로 실행의 후반부는 기본 경로로 돌았음 — 2026-11-30-18에서 수정·재검증. 폐쇄망 실제 경로 값 적용·실서버 호출은 미실행(폐쇄망 경로 값은 appsettings에 직접 입력). 기본값은 기존 경로와 같아 로컬 동작 변화 없음.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-11-30-13 — dev: 51_JSON_Validator_샘플창통합·장애샘플창_추가

- 이유: JSON Validator의 '유형별 JSON 예시'와 '3117 옵션 샘플'이 별도 창으로 나뉘어 있고, 조회 응답 장애 형태를 참고 서버 없이 확인할 샘플이 없었음. 내장 서버 방식은 범위가 커 채택하지 않고 검증기 샘플로 한정.
- 변경:
  - `DemoJsonValidator.cs`: `FaultSamples()` 추가 — 조회 응답 장애 샘플 7건(HTTP 200 빈 본문, 깨진 JSON, width 객체, popupType UNSUPPORTED, deliveryId 없음, content 없음, showHeader 문자열). 응답 envelope 형태이며 WPF 수신 모드에서 ERROR 기대.
  - `DemoWindow.JsonValidator.cs`: '유형별 JSON 예시'·'3117 옵션 샘플' 버튼을 '샘플' 하나로 통합. 그룹 필터(유형별 예시 / 3117 전체·유형별·규칙 위반), 그룹 설명(3117은 기존 가짓수 산정), JSON 보기·복사, 입력창 적용 시 그룹에 맞게 검증 모드(WPF 수신 / 3117) 전환, 검증 후 팝업 띄우기. 기존 예시 창·`ShowSamples3117Dialog` 제거. 장애 샘플 창(`FaultSamplesButton_Click`, 버튼·창 이름 'Error Sample') 추가: 카테고리(결과 수신 / 결과 저장) → 샘플 선택 → WPF·Server 2열 × 요청·수신 2행(WPF 요청 · Server 수신+서버 처리 · WPF 수신+WPF 처리 · Server 응답). 'JSON만 보기' 체크 시 1행은 요청 본문, 2행은 응답 본문만 표시(HTTP 줄·헤더·처리 설명 제외, 본문 없으면 안내 문구). '코드표' 버튼: 서버 응답 code(E4000·E4010·E4030·E4260·E5000, R2001·R4000~R4006·R5000·R5030)·결과 status(ACCEPTED·DUPLICATE)·장애 결과 resultCode 400과 WPF 처리를 표(`DemoFaultScenarios.CodeTable`, DataGrid)로 표시. 첫 열은 결과 status(HTTP 오류 본문·장애 결과는 -), 응답 열은 HTTP 상태.
  - 표시 JSON 이스케이프 보정: `DemoJsonValidator`의 예시·정규화 결과·장애 본문·이슈 문구가 기본 인코더로 직렬화돼 한글이 `예시`처럼 보이던 문제를 `UnsafeRelaxedJsonEscaping`(`Readable`·`ReadableIndented`)으로 수정. JSON 값은 같고 표시만 바뀜.
  - `DemoFaultScenarios.cs`(신규): 결과 수신 9건(Validator 장애 본문 7건 + HTTP 401·500), 결과 저장 11건(RETRYABLE R5030, INTERNAL R5000, REJECTED R4001, DUPLICATE(같은 resultId 재전송 — 정상 종결), REJECTED R4002(다른 resultId로 재저장)·R4004, ACCEPTED+R2001, resultId 불일치, HTTP 400·401·500). 결과 수신의 WPF 처리 칸은 일반 실행과 같은 역직렬화 옵션 → `PopupService.CreatePopupOptions` → `PopupErrorResult.FromQueryFailure`를 실제로 실행해 장애 결과 본문(확보 ID·resultDesc)을 표시. 결과 저장의 서버·WPF 처리 문장은 참고 서버 결과 규칙과 `PopupResultQueue` 종결/보관 규칙을 옮긴 것.
  - 확인 사항: deliveryId 없는 조회 응답(FAULT-05)은 Validator에서는 ERROR지만 Agent 역직렬화·표시 변환은 통과해 장애 결과가 생기지 않음(현행 동작 그대로 표시, 코드 변경 없음).
  - `DemoWindow.xaml`: 'JSON Validator' 버튼 옆에 '장애 샘플' 버튼(`FaultSamplesButton`) 추가. 아래 여백(기본 버튼 스타일 Margin 0,0,0,8)을 맞춰 Validator 버튼과 높이 통일.
  - 테스트 `Popup.BehaviorTests`(`CheckJsonSamples3117`): 통합 샘플 구성(예시 12 + 3117 전체, 예시는 WPF 수신 모드 통과), 장애 본문 7건 ERROR 판정, 장애 시나리오 구성(수신 9·저장 11, 네 칸 채움, SAVE-04 DUPLICATE·SAVE-05 R4002 구분)과 실제 처리 결과(빈 본문 → ID 없는 장애 결과, width 타입 오류 → ID 확보, HTTP 401·500 → 장애 결과 없음).
  - 문서: `DTIY3117-option-samples.md` 진입 경로, `WPF_POPUP_ALL_SPEC.md` Demo JSON Validator 설명.
- 주요 파일: `popup-frameWork/Popup/DemoJsonValidator.cs`, `DemoFaultScenarios.cs`, `DemoWindow.JsonValidator.cs`, `DemoWindow.xaml`, `Popup.BehaviorTests/Program.cs`, `docs/interfaces/examples/DTIY3117-option-samples.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`.
- 검증: WPF 빌드 경고·오류 0, BehaviorTests 1717(DUPLICATE 샘플·코드표·이스케이프 검사 포함), ApiDemoTests 197 통과. 샘플 창·장애 샘플 창 화면 실조작은 미실행. 결과 저장 칸은 설명용 고정 응답이며 실제 서버 호출 검증은 API Demo 장애 주입·참고 서버로 함.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-11-30-12 — dev: 51_Demo_HTTP포함_체크박스_보기전환

- 이유: 상세 영역의 'HTTP 원문 / JSON' 라디오 전환이 HTTP 포함·미포함 여부를 직관적으로 드러내지 못해 체크박스로 정리.
- 변경:
  - `DemoWindow.xaml`: `HttpViewRadio`·`JsonViewRadio` → `HttpIncludeCheck`("HTTP 포함 (요청줄·헤더, 해제 시 본문 JSON만)", 기본 체크). 체크 = HTTP 원문, 해제 = 본문 JSON 들여쓰기(기존 `HttpViewFormat` 그대로).
  - `DemoWindow.xaml.cs`: 보기 형식 판정을 체크박스 기준으로 변경, 하단 안내 문구를 'HTTP 포함 / HTTP 미포함'으로 표기.
  - `Services/HttpExchangeRecorder.cs`: JSON 보기 요약 문구의 원문 안내를 'HTTP 포함' 체크로 정정.
  - 테스트 `scripts/ApiDemoTests`: 보기 전환 검사를 체크박스 조작으로 변경.
- 주요 파일: `popup-frameWork/Popup/DemoWindow.xaml`, `DemoWindow.xaml.cs`, `Services/HttpExchangeRecorder.cs`, `scripts/ApiDemoTests/Program.cs`.
- 검증: WPF 빌드 경고·오류 0, ApiDemoTests 194 통과(참고 서버 연동 건은 미실행). Demo 화면 실조작 미실행.
- 상태: 구현·자동 테스트 완료, 커밋·원격 반영.

## 2026-11-30-11 — dev: 51_Demo장애주입·HTTP_JSON보기·참고서버연동검증_추가

- 이유: API Demo에서 관련 장애를 직접 주입해 실제로 오가는 요청·응답을 확인하고, 같은 교환을 HTTP 메시지 형태와 JSON 형태로 모두 볼 수 있어야 함. 참고 서버(wpf-api-reference)의 빌드·실행·Agent 연동 검증도 미실행 상태였음.
- 변경:
  - `Services/DemoFaultHeaderHandler.cs`(신규): 선택한 장애 시나리오를 참고 서버 호출별 헤더(`X-Reference-Query`·`X-Reference-Result`·`X-Reference-Omit-Code`)로 조회·결과 저장 요청에만 부착. HTTP 기록 바깥에 두어 붙인 헤더가 로그에 그대로 남음. 클라이언트에서 응답을 지어내지 않음.
  - `DemoWindow.xaml`·`DemoWindow.Api.cs`: '장애 주입' 칸(조회 8종·결과 15종·code 생략, 머리글에 현재 값), 로그 줄 `[주입 …]` 표시. 오래된 안내 문구(미전송 결과 파일 보관 → 연결별 메모리 큐) 정정.
  - `DemoWindow.xaml(.cs)`·`HttpExchangeRecorder.cs`: 상세 영역 'HTTP 원문 / JSON' 보기 전환. `ToRawView` → `ToDetailView(revealSecrets, HttpViewFormat)`(HTTP 요청줄·Host·헤더·빈 줄·본문 원문 / 상태줄·응답 헤더·본문 원문, JSON 들여쓰기·토큰 가림), 요약 칸(시각·상태·시간·본문 종류·업무 결과·마스킹), 요청·응답 HTTP 버전 기록.
  - 테스트 `scripts/ApiDemoTests`: 보기 전환·장애 주입 헤더 검사, 모의 서버 헤더 기록, 선택 실행 참고 서버 연동 시나리오(`WPF_REFERENCE_BASE_URL`).
  - 문서: TODO51 후속 기록, TODO45 참고 서버 검증 체크, `wpf-api-reference/README.md`, `WPF_AGENT_SPEC.md`·`WPF_POPUP_ALL_SPEC.md`, ACTIVE_TASKS.
- 주요 파일: `popup-frameWork/Popup/Services/DemoFaultHeaderHandler.cs`, `Services/HttpExchangeRecorder.cs`, `DemoWindow.Api.cs`, `DemoWindow.xaml`, `DemoWindow.xaml.cs`, `scripts/ApiDemoTests/Program.cs`, `wpf-api-reference/README.md`.
- 검증: 참고 서버 — JDK 17.0.12·Maven 3.9.16(IntelliJ 포함본, 캐시 `D:\Apps\maven-repo`)으로 `mvn test` 7건 통과, jar 기동 후 curl 시나리오 확인. WPF — 빌드 경고·오류 0, ApiDemoTests 194(모의 서버) + 새로 시작한 참고 서버 실제 연동 10건 = 204 통과(서버 로그로 같은 resultId 재전송 확인), BehaviorTests 1689, RecoveryTests 255. Demo 화면 실조작·개발계/검증계 실서버·폐쇄망 인계는 미실행. 계약·서버 업무 코드·DB 변경 없음(참고 서버 코드 미변경).
- 상태: 원격 반영(main 푸시).

## 2026-11-30-10 — dev: 51_API_Demo장애결과전송·HTTP원문로그_수정

- 이유: API Demo가 조회 응답 처리 실패 시 장애 결과를 보내지 않아 일반 Agent와 결과 계약 검증 경로가 달랐고, HTTP 로그가 본문을 가공한 JSON wrapper(외부 status=HTTP 상태)로 보여 응답 본문의 업무 `status`와 혼동되며, 결과 전송 단계가 HTTP 2xx만으로 성공 표시되던 문제 보완(TODO51 후속, 결정 4건 추천안 A).
- 변경:
  - `PopupErrorResult.FromQueryFailure`: 장애 결과 판정(조회 응답 처리 실패·받은 팝업의 변환/표시 실패만, HTTP 오류·통신 실패·시간 초과·popup=null 제외)을 `MainWindow.BuildErrorResult`에서 옮겨 일반 실행·API Demo 공통 사용.
  - `DemoWindow.Api.cs`: 조회 해석 실패·팝업 생성 실패 시 `SendQueryErrorResultAsync`로 장애 결과(resultCode=400, resultType 없음, 확보한 ID만)를 연결별 큐에 넣고 바로 전송, 로그 `[장애 결과]`. 결과 전송 단계는 업무 status(ACCEPTED·DUPLICATE·같은 resultId)일 때만 ✓, 팝업 조회 단계는 2xx+JSON 본문일 때만 ✓, 로그 줄·'최근 HTTP'에 업무 결과 별도 표시.
  - `HttpExchangeRecorder.cs`: `ToDisplayJson`(가공 wrapper) 삭제 → `ToRawView`(본문 원문 + 메타데이터), 응답 헤더 기록, 토큰 값만 제자리 마스킹(`x-custom-authorization` 헤더 추가), `ReadResultOutcome`(status 필수·허용 값·문자열, resultId 필수·일치, code·message 선택).
  - `DemoWindow.xaml(.cs)`: 요청·응답 탭에 메타데이터 칸 추가, 본문 칸은 원문, 복사 버튼은 '본문 복사'. 로컬 샘플(비 HTTP) 로그는 기존 표시 유지.
  - `MainWindow.xaml.cs`: 장애 결과 생성 호출을 공통 함수로 교체(동작 동일).
  - 테스트 `scripts/ApiDemoTests`: 원문·마스킹·본문 없음/빈 본문/응답 없음/HTML 구분, 업무 판정 표, 모의 서버 조회 HTML·타입 오류·ID 일부·403과 결과 REJECTED(코드 생략)·RETRYABLE·INTERNAL·status 숫자·resultId 불일치·DUPLICATE, 장애 결과 전송·재전송, 실제 DemoWindow 원문 칸 검사.
  - 문서: TODO51 구현 기록·체크, `WPF_AGENT_SPEC.md`·`WPF_POPUP_ALL_SPEC.md` API Demo 설명, ACTIVE_TASKS F300.
- 주요 파일: `popup-frameWork/Popup/Services/PopupErrorResult.cs`, `Services/HttpExchangeRecorder.cs`, `DemoWindow.Api.cs`, `DemoWindow.xaml`, `DemoWindow.xaml.cs`, `MainWindow.xaml.cs`, `scripts/ApiDemoTests/Program.cs`.
- 검증: WPF 빌드 경고·오류 0. ApiDemoTests 182(신규 32), BehaviorTests 1689, RecoveryTests 255, RichTextTests 142, PopupWindowTests 715(`CheckCloseButtonAfterDisplayChange` 제외 — 이 PC 모니터 환경 요인, 기존과 같음) 통과. 개발계/검증계 실제 서버(51-9)·Demo 화면 실조작·T01~T05·T19·T20·T24·T26은 미실행. API·DB·계약·관리자 웹 변경 없음.
- 상태: 원격 반영(main 푸시).

## 2026-11-30-09 — dev: 45-51_DB없는_조회결과_API_참고프로젝트_추가

- 이유: 백엔드 결과 계약의 실행 가능한 최소 참고 서버 및 Agent API Demo 연동 대상 필요.
- 변경: 독립 Maven Java 17/Spring Boot 3.4.1 프로젝트 wpf-api-reference 추가. 단건 TEXT 샘플 조회, 메모리 결과/영수증/중복/장애 분기, 고정 토큰 stub, 테스트 시나리오, MockMvc 테스트 및 HTTP 요청 예제. 원본 DTO/코드/예외 분류 복사. 기존 업무 모듈·DB·API 계약 미변경. TODO45/51/ACTIVE_TASKS 연계.
- 검증: 원본 DTO와 조회 계약, API Demo 로그인 경로 소스 대조. Maven 미설치 및 외부 의존성 접근 불가로 빌드/자동 테스트/Agent 실행/폐쇄망 미실행.
- 상태: 샘플 소스 등록, 실행 검증 대기. Astra 자문 미실행.

## 2026-11-30-08 — doc: 45-51_백엔드결과계약_API_Demo_원문로그_TODO_추가

- 이유: HTTP 200과 업무 status, Agent 장애 resultCode의 혼동 방지 및 실제 결과 API 연동 검증 보완.
- 변경: TODO45에 정상/장애 요청, 필수 resultId/status, 선택 code/message, nextStatus, 코드표·저장/중복/예외 분기와 백엔드 확인 항목 정리. TODO51에 일반 Agent 대비 API Demo 장애 결과 전송 누락, HTTP 본문 가공 wrapper와 상태 표시 차이, REQ/RES 원문 표시·보안·회귀 T01~T30 및 구현 전 결정 항목 추가. ACTIVE_TASKS 연계.
- 주요 파일: docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md, docs/design/51_DEMO_API_수동호출_팝업검증_TODO.md, docs/policies/ACTIVE_TASKS.md.
- 검증: main 5825d2c 기준 C# 구현 및 실제 WPF_SPEC_v3.11.xlsx RESULT_REQUEST/RESULT_RESPONSE 셀, 백엔드 장애 분기 정의서 대조. 문서만 변경; 소스/정책/API/Excel/DB 변경 없음, 빌드·자동 테스트·실환경 미실행.
- 상태: 구현 대기. 백엔드 가이드 설명 보강 및 실제 연동 검증은 후속 작업. Astra 자문 미실행.

## 2026-11-30-07 — dev: 61-24_미리보기기본글꼴공통화_수정

- 이유: 폐쇄망에서 전역 MUI 테마 `typography.fontFamily`가 미리보기 창 안 Typography에 먼저 적용되어 기본 글꼴 지정이 일부 글자에 반영되지 않음(TODO61-24 원인 확인). 기본 글꼴을 한곳에서 정하고 미리보기 창 안에서만 상속되게 보정(선택지 A, 웹만).
- 변경:
  - `popupDefaults.ts`: `POPUP_DEFAULTS.font.family = '"YouandiModern", "Malgun Gothic", sans-serif'`(웹 미리보기 표시 전용, 공통코드·저장값 무관). 맑은 고딕은 별칭이 없는 로컬에서 WPF 한글 대체 글꼴과 글자 폭을 맞추기 위한 대체 글꼴(`sans-serif`만 두면 popup-parity 버튼 폭·strike-62가 WPF와 어긋남).
  - `PopupPreview.tsx`: 팝업 창 `<Paper>`에 기본 글꼴, 안쪽 `.MuiTypography-root`·`.MuiButton-root`·`.MuiFormControlLabel-label`·`.MuiInputBase-root`에 `'&&'`로 `fontFamily: inherit`(글꼴 속성만, 서식 Run span은 대상 아님). VIDEO 설명의 테마 글꼴 고정 삭제(굵기 400 유지).
  - `SurveyPreview.tsx`: 선택지의 테마 글꼴 고정 삭제(창 글꼴 상속).
  - 하네스: `verify-popup-preview-61.cjs` 기본 글꼴 검사 13건(6유형 × body1 규칙 꺼짐·켜짐 × 인라인·모달, 창 바깥 테마 글꼴 유지, 서식 Run 미지정·바탕 지정·굵게). `verify-rich-text-49.cjs` 미지정 Run 기대값을 미리보기 기본 글꼴로 갱신.
  - 문서: TODO61-24 구현 기록·체크리스트, `ADMIN_POPUP_PREVIEW_COMPONENTS.md`, ACTIVE_TASKS, 가이드 공지.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupDefaults.ts`, `PopupPreview.tsx`, `SurveyPreview.tsx`, `guide/guideNotices.ts`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-rich-text-49.cjs`.
- 검증: preview-61 486·rich-text-49 116·popup-parity 149·strike-62 343·survey-rich-text-55 81·image-preview 49·common-sample-69 81·completion-ux-43 86·guide-registry 674·guide-render 34 통과, `tsc --noEmit`·eslint 오류 0. `measure-text-wrap-61`(100%) 줄바꿈 차이 1·높이 차 2px 초과 4건으로 변경 전과 같음. `verify-closed-net-global-style`은 변경 전 코드에서도 같은 4건 실패(하네스 환경 요인). 폐쇄망 Rendered Fonts 재검증·로컬 실화면·WPF 기본 글꼴 변경(선택지 B)은 미실행.
- 후속 보완(2026-11-30, 에디터): 팝업 CK 에디터 편집 본문이 테마·미리보기와 다른 CKEditor 자체 글꼴(`Helvetica, Arial, Tahoma, Verdana, sans-serif`)로 그려져 입력 중 글자 폭·줄바꿈이 미리보기와 달라, TODO61-24 범위를 편집기까지 넓힘. `PopupRichTextEditor.tsx` 편집 본문(`.ck.ck-editor__editable`)에 `POPUP_DEFAULTS.font.family` 지정(툴바·메뉴 미변경, 서식 지정 글꼴은 인라인 style로 우선). `verify-rich-text-49.cjs` 편집기 글꼴 검사 1건 추가(117). survey-rich-text-55 81·strike-62 343·common-sample-69 81·transform-64 79·rgstpop-quiz-rule 52·quiz-option-byte-73 44·completion-ux-43 86·bbs-ckeditor-source 5·guide-registry 675·guide-render 34, `tsc`·eslint 통과. 폐쇄망 편집기 확인 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-30-06 — doc: 61-24_미리보기기본글꼴공통화_TODO_추가

- 이유: 등록 화면과 인라인 미리보기에서 기본 글꼴 설정이 중복·상속되면서 실제 표시 글꼴이 달라질 수 있어, 웹 미리보기 기본 글꼴의 단일 출처와 적용·검증 범위를 TODO61에 정의.
- 변경: 기존 `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`에 61-24 추가. `popupDefaults.ts`의 `POPUP_DEFAULTS.font.family` 기본값(`YouandiModern` CSS 별칭), `PopupPreview.tsx` 공통 렌더러 적용, MUI Typography 상속·Run 명시 서식 우선순위·인라인/모달 회귀 검증 명시. WPF 기본 글꼴과 정합성은 선택지 A(웹만)/B(양쪽 변경)로 구분하고 B는 승인 대기.
- 주요 파일: `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: Git main 실제 렌더러·기본값 코드 정적 확인 및 TODO/변경이력 구성 검토만 수행. 웹 코드 수정·타입 검사·빌드·실행·폐쇄망 화면 검증 없음.
- 후속 보완(2026-11-30): 폐쇄망 `createTheme().typography.fontFamily`를 일시 주석 처리하면 미리보기 기본 글꼴 적용이 정상화되는 비교 결과를 **TODO61-24 확인된 원인**으로 기록. Git `PopupPreview.tsx` 내부 MUI `Typography`, `SurveyPreview.tsx` 선택지, VIDEO 설명의 테마 직접 참조와 `PopupRichBlocks.tsx` 명시 Run 우선순위를 대조해, 전역 테마는 복구·유지하고 미리보기 범위만 국소 보정하도록 구현 및 검증 조건 구체화. 폐쇄망 원인 확인 외 수정·빌드·재검증 미실행.
- 후속 보완(2026-11-30, 폐쇄망 임시 적용 위치): `PopupPreview.tsx` 헤더 `Typography`(644행 부근)에서 `&&&`로 `YouandiNewKr` 적용 확인, TEXT 본문 `Box`의 조건부 스타일(폐쇄망 697행)에 지정해 동일 글꼴 적용 확인(사용자 관찰). 헤더·TEXT 본문의 별도 스타일 경로를 TODO61-24에 기록하고 명시적 Run 글꼴·기타 유형·실제 크기 모달 회귀는 미검증으로 분리. `YouandiNewKr`는 시험 글꼴이며 합의된 TODO 기본값 `YouandiModern`과 구분함. Git 구현 코드는 변경하지 않음.
- 상태: TODO 문서 반영(main). 구현 미착수.


## 2026-11-30-05 — dev: 61-23_Demo글자배치비교샘플_추가

- 이유: TEXT 본문 줄 높이 정합(2026-11-30-04) 후 실제 WPF 팝업에서 같은 문장을 바로 띄워 관리자 「실제 크기로 보기」와 비교할 샘플이 필요.
- 변경:
  - `DemoPopupDataService.cs`: TEXT 비교 샘플 5종 추가(측정 도구와 같은 문장) — `DEMO-TEXT-PLAIN-LONG` 긴 일반 본문 560×520, `DEMO-TEXT-BODY18` 본문 크기 18 640×560, `DEMO-TEXT-FONTS` 서식 글꼴 6종(미지정·맑은 고딕·굴림·돋움·바탕·Noto Sans KR) 720×640, `DEMO-TEXT-SIZES` 서식 크기 12~32·가운데/오른쪽 정렬·굵게/기울임/밑줄/취소선/색·빈 문단 720×820, `DEMO-TEXT-NARROW` 좁은 창 360×520. 시나리오 전용 판정 `ScenarioFilters`·`MatchesFilter` 추가.
  - `DemoPopupGateway.cs`·`DemoWindow.Settings.cs`: 시나리오 판정을 위 함수로 통일(새 샘플은 popupId를 필터 값으로 사용, 예전 VIDEO_QUIZ·FOOTER_LINK·SURVEY_PLAIN 유지).
  - `DemoWindow.xaml`: 시연할 샘플 목록에 5종 추가.
  - 테스트: PopupWindowTests `CheckTextLayoutDemos61_23`(선택 시 그 샘플만, TEXT 유형 필터 제외, 창 크기·본문 크기/줄 높이·서식 문단 수), PopupWindowTests·BehaviorTests의 `DemoPopups` 필터를 `MatchesFilter`로 교체, BehaviorTests `CheckDemoOptions`의 TEXT 샘플 선택을 `DEMO-TEXT-001`로 고정.
  - 문서: `WPF_AGENT_SPEC.md` 로컬 Demo 샘플 설명, TODO61-23, ACTIVE_TASKS.
- 주요 파일: `popup-frameWork/Popup/Services/DemoPopupDataService.cs`, `Services/DemoPopupGateway.cs`, `DemoWindow.Settings.cs`, `DemoWindow.xaml`, `scripts/PopupWindowTests/Program.cs`, `popup-frameWork/Popup.BehaviorTests/Program.cs`.
- 검증: WPF 빌드 경고·오류 0. PopupWindowTests 715(전체 중 `CheckCloseButtonAfterDisplayChange` 제외 — 변경 전 코드에서도 이 PC 모니터 2561×1393에서 같은 실패, 환경 요인), BehaviorTests 1689, RichTextTests 142, ApiDemoTests 150 통과. Demo 화면 직접 조작·관리자 화면 나란히 비교·폐쇄망은 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-30-04 — dev: 61-23_TEXT본문줄높이측정·WPF정합_수정

- 이유: 같은 글꼴을 지정해도 미리보기와 실제 팝업(WPF)의 글자 배치가 달라 보여, 줄바꿈·줄 높이 차이를 Windows 배율별로 측정하고 차이가 큰 곳만 맞출 필요. 배율에 따라 차이가 달라지면 고쳐도 의미가 없으므로 배율 100~175%를 함께 측정.
- 측정 도구:
  - `scripts/PopupParityCapture/LineCapture.cs`(`--lines`): 실제 `PopupWindow`를 `SetRootDpi`로 배율을 주어 그리고, 본문 `TextBlock`마다 글자 위치(`GetCharacterRect`)로 줄을 나눠 줄 글자·위치·문단 높이·Run 정보를 기록.
  - `scripts/measure-text-wrap-61.cjs`: 같은 데이터를 웹 `PopupPreview`(headless Edge, `deviceScaleFactor`)에 그려 Range로 줄을 나누고 WPF와 문단별 대조(줄 수·첫 차이 줄·높이·줄 간격·위치). 판정 없이 report.md·report.json 생성.
- 결과(수정 전): 배율 100~175% 결과 동일. 줄바꿈 42문단 중 41 일치(Noto Sans KR 한 글자), 설문 일치. TEXT 본문 줄 간격 WPF 24 / 웹 22.5(줄마다 1.5px), 큰 글자 구간 20px 26.6/30·32px 42.6/48·24px 31.9/36. 측정 중 데이터의 글자 크기 22는 편집기 선택지(`RICH_SIZES`)에 없어 웹이 무시함을 확인하고 24로 교체(렌더링 차이 아님).
- 변경(웹):
  - `popupCommon.ts`: `textBodyLineHeight(size)` = round(size × 1.6)(WPF `TextPopupView.ApplyBodyFontSize`).
  - `PopupPreview.tsx`: TEXT 본문 상자 줄 높이를 이 값(px)으로, 하위 Typography는 상속. 서식 본문에 `lineHeight` 전달.
  - `PopupRichBlocks.tsx`: `lineHeight` prop — 문단 줄 높이·빈 문단 높이를 그 값으로, 크기 지정 구간은 `line-height: normal`(WPF `LineStackingStrategy.MaxHeight`). 설문·퀴즈 호출부는 그대로.
- 결과(수정 후): 문단 높이 차 2px 초과 168건 중 72 → 16건. 남은 차이 20px 문단 줄당 +1.4px, 32px +0.5px, Noto Sans KR +1px(작아 미수정).
- 하네스: `verify-popup-preview-61.cjs` TEXT 본문 줄 높이 검사 4건(기본 24·본문 20 → 32, 폐쇄망 body1 12px 규칙 포함, 큰 글자 구간 줄 확장).
- 문서: `docs/reviews/TODO61-23_text_wrap_measure/`(README·전후 보고서), `POPUP_PREVIEW_WPF_PARITY.md`, `ADMIN_POPUP_PREVIEW_COMPONENTS.md`, TODO61-23, ACTIVE_TASKS, 가이드 공지.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupCommon.ts`, `PopupPreview.tsx`, `PopupRichBlocks.tsx`, `guide/guideNotices.ts`, `scripts/measure-text-wrap-61.cjs`, `scripts/PopupParityCapture/LineCapture.cs`, `scripts/PopupParityCapture/Program.cs`, `scripts/verify-popup-preview-61.cjs`.
- 검증: `tsc --noEmit` 통과, eslint 오류 0. preview-61 449·popup-parity 149·rich-text-49 116·image-preview 49·common-sample-69 81·completion-ux-43 86·survey-rich-text-55 81·strike-62 343·guide-render 34·guide-registry 670 통과. 폐쇄망 글꼴(Youandi)·실화면 미실행. WPF 제품 코드·서버·저장 데이터 변경 없음.
- 상태: 원격 반영(main 푸시).

## 2026-11-30-03 — dev: 61-23_기본표시모드화면비율확인_수정

- 이유: 실제 크기 미리보기를 열면 전체 화면(2026-11-30-02)이 되므로, 선택한 해상도 화면이 모니터를 채우는 화면 비율 확인을 첫 화면으로 쓰고 1:1 레이아웃 확인은 필요할 때 전환하도록 정리(2026-11-28 레이아웃 확인 기본 결정 대체).
- 변경:
  - `popupPreviewDialogLayout.ts`: `DEFAULT_PREVIEW_DISPLAY_MODE` = `fit`. 닫으면 화면 비율 확인으로 복귀.
  - `PopupPreviewDialog.tsx`: `PREVIEW_DISPLAY_MODE_LABEL` 키 순서를 화면 비율 확인 → 레이아웃 확인으로(토글 순서), 주석 갱신.
  - 하네스 `verify-popup-preview-61.cjs`: 열 때마다 기본 모드(fit 눌림)·토글 순서 검사, 1:1을 재는 기존 검사는 열고 나서 레이아웃 확인으로 전환, 재열기는 화면 비율 확인으로 시작하는지 확인.
  - 가이드 공지·컴포넌트 설명·값 목록, TODO61-23, ACTIVE_TASKS, `POPUP_USER_OPTION_GUIDE.md`(표 행 순서·기본값), `61_POPUP_LAYOUT_GUIDE.md`, `ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupPreviewDialogLayout.ts`, `PopupPreviewDialog.tsx`, `guide/guideData.ts`, `guide/guideNotices.ts`, `scripts/verify-popup-preview-61.cjs`, 문서 5종.
- 검증: `tsc --noEmit` 통과, eslint 오류 0. preview-61 445·image-preview 49·common-sample-69 81·completion-ux-43 86·guide-registry 665·guide-render 34 통과. 실화면 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-30-02 — dev: 61-23_실제크기미리보기전체화면_추가

- 이유: 실제 크기 미리보기가 브라우저 표시 영역 기준이라 주소창·탭·작업 표시줄만큼 화면이 줄고, 모니터 전체로 보려면 F11을 따로 눌러야 했다(2026-11-30-01 화면 비율 확인 채움의 후속).
- 변경:
  - `PopupPreviewDialog.tsx`: 열릴 때 `document.documentElement.requestFullscreen()` 요청('실제 크기로 보기' 클릭 직후라 사용자 동작으로 인정). 닫힐 때 이 모달이 켠 전체 화면만 해제(열기 전부터 전체 화면이면 유지), `fullscreenchange`로 사용자가 전체 화면을 끄면 미리보기도 닫음(Esc 한 번으로 둘 다 종료). 거부(권한·iframe `allow="fullscreen"` 없음 등)되면 미리보기는 열린 채 도구 패널에 '전체 화면' 버튼(`data-testid=preview-fullscreen`) 표시. 화면 비율 확인 안내의 F11 문구 삭제.
  - 하네스 `verify-popup-preview-61.cjs`(+entry): 전체 화면 대체(요청·해제 횟수·상태, 거부 재현)와 FS 검사 6건 추가.
  - 가이드: 2026-11-30 공지·컴포넌트 값 목록. 문서: TODO61-23, ACTIVE_TASKS, `POPUP_USER_OPTION_GUIDE.md`, `ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreviewDialog.tsx`, `guide/guideNotices.ts`, `guide/guideData.ts`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-preview-61-entry.tsx`, 문서 4종.
- 검증: `tsc --noEmit` 통과, eslint 오류 0. preview-61 353·image-preview 49·common-sample-69 81·completion-ux-43 86·guide-registry 661·guide-render 34 통과. 하네스는 전체 화면 API를 대체해 검사하므로 실제 브라우저 전체 화면 전환·Esc 동작, 폐쇄망 관리자 웹(iframe 여부·브라우저 정책)은 미확인.
- 상태: 원격 반영(main 푸시).

## 2026-11-30-01 — dev: 61-23_화면비율확인확대채움_수정

- 이유: 2560×1440 모니터에서 기준 화면 1920×1080을 고르면 「화면 비율 확인」이 확대 없이 1:1(브라우저의 약 75%)로 그려져, 실제 1920×1080 모니터에서 팝업이 화면을 차지하는 비율을 그대로 보기 어려움. 작업 영역을 브라우저에 실제 크기로 그리는 것은 「레이아웃 확인」의 역할로 정리하고, 화면 비율 확인은 선택한 화면이 브라우저 전체를 차지하도록 변경(2026-11-28 "확대 없음" 결정 대체).
- 변경:
  - `popupPreviewDialogLayout.ts`: `previewFitScale`을 `min(브라우저 가로/화면 가로, 브라우저 세로/화면 세로)`로 변경(상한 1·사방 여백 16 제거). `PREVIEW_FIT_INSET` 삭제.
  - `PopupPreviewDialog.tsx`: 안내 문구를 축척에 따라 "균일 확대 / 균일 축소"로 표시하고 모니터 전체로 보려면 F11 안내 추가. 주석 갱신.
  - 하네스 `verify-popup-preview-61.cjs`: UX-01을 작은 화면 확대(1920×1080 브라우저에서 1366×768 → 141%로 채움)·같은 크기 1:1·합성 축척(1320×900 → 1080/900 확대)으로 교체, UX-02는 여백 없이 한 축이 브라우저와 같은지 확인.
  - 가이드: 2026-11-30 공지 추가, 2026-11-28 공지·컴포넌트 설명·값 목록 문구 정정. 문서: TODO61-23 변경 기록, ACTIVE_TASKS, `POPUP_USER_OPTION_GUIDE.md`, `61_POPUP_LAYOUT_GUIDE.md`, `ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupPreviewDialogLayout.ts`, `PopupPreviewDialog.tsx`, `guide/guideNotices.ts`, `guide/guideData.ts`, `scripts/verify-popup-preview-61.cjs`, 문서 5종.
- 검증: `tsc --noEmit` 통과, eslint 오류 0. preview-61 344·guide-registry 657·guide-render 34 통과. 2560×1440 실제 모니터·F11 실화면 확인, 폐쇄망 확인은 미실행. WPF·서버·저장 데이터 변경 없음.
- 후속(가로·세로 각각 채움): 작은 비율 하나로 맞추면 브라우저 비율이 화면과 다를 때 가로에 빈 영역이 남아, `previewFitScale`을 `{ x, y }`(브라우저 폭/화면 폭, 브라우저 높이/화면 높이)로 바꾸고 transform을 `scale(x, y)`로 변경. 기존 '가로·세로 독립 늘이기 금지'를 대체(브라우저 비율이 다르면 그만큼 늘어나 보임, F11이면 왜곡 없음). 안내 문구 '가로 N% · 세로 N%', `data-fit-scale-x/y`·`data-visual-scale-x/y`. 하네스 UX-02(화면 = 브라우저 1000×900)·UX-04(팝업 축별 배율 = 화면)·합성 축척 갱신, 가이드 공지·문서 문구 정정. 검증: preview-61 344·guide-registry 657·guide-render 34 통과, tsc 통과·eslint 오류 0. 2560 실제 모니터·F11 실화면 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-29-01 — dev: 62-5·61-23_문서가이드정합_수정

- 이유: TODO62-5(취소선)·TODO61-23(실제 크기 미리보기 표시 모드) 반영 후 문서·가이드 대조에서 누락 확인. 웹 미리보기 취소선 구조가 웹 인터페이스·정합성 문서에 없고, 11-28 취소선 공지가 이후 변경(글꼴 미지정 구간 근사값, WPF 보정)과 맞지 않으며, 관리자 사용 가이드에 「실제 크기로 보기」 설명이 없음. 기존 d211d03(재작성 후 5c7d662)에서 로컬 대조용 사내 글꼴 파일 3개(약 6.5MB)가 저장소에 함께 커밋됨. TODO 문서 커밋 4개는 접두사가 AGENTS 규칙(`dev:`)과 달랐음.
- 변경:
  - 이력 재작성(88e2f11 이후 11개 커밋, `git filter-branch`): 글꼴 파일 `docs/design/61_popup_layout_guide/YouandiModernHEB.ttf`·`YouandiModernTR.ttf`·`Youandi_Modern_TextBold.ttf`를 모든 커밋에서 제거(로컬 파일 유지, 참조하는 문서·코드 없음). 같은 작업에서 `doc:` 커밋 4개 메시지를 `dev:` 형식으로 정정 — c60ad52 → 80c1b0f `dev: 62-5_취소선_재귀검증_추가`, 35c9416 → 070dd31 `dev: 61-23_해상도스크롤재귀검증_추가`, 8b20e06 → 918e4e4 `dev: 61-23·62-5_활성작업_수정`, a261b9a → c796eb9 `dev: 61-23·62-5_변경이력_추가`. 나머지 커밋 ID 대응: 4e7b6d3 → 67b5ac0, 7deede3 → 05b423e, b6cf4be → 4da7086, a497aba → d73f57b, d211d03 → 5c7d662, 748d398 → fa2dddb, 70ba3b6 → dbb30c5. 파일 내용은 글꼴 3개 외 동일.
  - `.gitignore`에 `docs/design/61_popup_layout_guide/*.ttf` 추가. CHANGELOG·TODO62의 기존 커밋 ID 언급을 새 ID로 교체(재작성된 과거 커밋 안의 문서에는 이전 ID가 남음).
  - `POPUP_PREVIEW_WPF_PARITY.md` 알려진 차이에 취소선 절 추가(`data-rich-strike`·`richStrikeStyle`·`RICH_STRIKE_METRICS`/`RICH_STRIKE_FALLBACK`, WPF 0.15~0.45em 범위 밖 보정, 검증 기준, 미실측 항목).
  - `ADMIN_POPUP_PREVIEW_COMPONENTS.md` 구성 표에 `PopupRichBlocks.tsx`·`popupRichText.ts` 행 추가(취소선 그리는 방식, 검사 시 `data-rich-strike`로 찾음).
  - `guide/guideNotices.ts` 2026-11-28 취소선 공지: 글꼴 미지정 구간도 근사값(0.3/0.05em)임을 보완하고, "WPF는 바뀌지 않음" 문구를 같은 날 WPF 보정(범위 밖 → 기준선 위 0.3em) 안내로 정정.
  - `POPUP_USER_OPTION_GUIDE.md`에 4.5 「실제 크기로 보기」 추가(기준 화면 13종 × 배율 4종, 레이아웃 확인 / 화면 비율 확인, 안내 문구, 물리 크기 오인·브라우저 확대율·글꼴 렌더링 차이 주의).
- 주요 파일: `.gitignore`, `docs/design/62_취소선_문단서식_편집메뉴_TODO.md`(커밋 ID), `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`, `docs/POPUP_USER_OPTION_GUIDE.md`, `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts`.
- 검증: guide-registry 653·guide-render 34 통과, `tsc --noEmit` 통과. 문서 내용은 `PopupPreviewDialog.tsx`·`popupRichText.ts`·`PopupRichText.cs` 현행 코드와 정적 대조. 재작성 전후 `git diff --stat` 결과가 글꼴 3개 삭제뿐임을 확인. 재작성 전 상태는 로컬 브랜치 `backup/before-font-history-rewrite-20261129`(70ba3b6)에 보존. 원격 저장소 서버 쪽 캐시·다른 클론에 남은 이전 커밋은 확인 불가.
- 상태: 커밋 포함. 원격 반영 여부는 Git 이력으로 확인. main 이력이 바뀌었으므로 다른 PC·클론은 `git fetch` 후 `git reset --hard origin/main`으로 맞춰야 한다.

## 2026-11-28-05 — dev: 62-5_WPF취소선범위밖보정_추가

- 이유: 폐쇄망 WPF 실제 팝업에서 `Noto Sans 32` 기울임·`유앤아이Modern 32` 취소선이 글자 윗부분에 그려져 취소선 역할을 못 함. WPF는 글꼴 파일의 취소선 위치를 그대로 쓰므로, 값이 비정상인 글꼴이면 웹은 정상인데 실제 팝업만 틀어진다. 폐쇄망 글꼴 값 확인 전이라도 범위 밖 값은 보정하기로 결정.
- 변경:
  - `popup-frameWork/Popup/Views/Contents/PopupRichText.cs`: `StrikethroughMin`(0.15)·`StrikethroughMax`(0.45)·`StrikethroughFallback`(0.3em), `IsSafeStrikethrough`, `CreateStrikethroughAt`(기준선 기준 PenOffset, 글꼴 권장 두께·글자 색), `ApplySafeStrikethrough` 추가. 취소선 구간이 있는 문단은 `Loaded`에서 Run의 실제 글꼴 값을 확인해 범위 밖이면 보정 선으로 바꾼다. 범위 안 글꼴·밑줄은 그대로.
  - `scripts/RichTextTests/Program.cs`: `CheckStrikethroughFallback62_5` 추가 — 범위 판정, 보정 선 = 기본 취소선(맑은 고딕 픽셀 동일), 이 PC의 값 비정상 글꼴 Noto Sans Tai Le(0.512em)·Kunstler Script(0.098em) 실제 렌더링 보정 전후, 밑줄 유지, 실제 TEXT 팝업 창 표시 경로.
  - 문서: TODO62-5 보정 기록, `WPF_POPUP_ALL_SPEC.md`·`WPF_AGENT_SPEC.md` 취소선 설명, ACTIVE_TASKS.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/PopupRichText.cs`, `scripts/RichTextTests/Program.cs`, `docs/design/62_취소선_문단서식_편집메뉴_TODO.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: WPF 빌드 오류 0. RichTextTests 142(Noto Sans Tai Le 보정 전 0.506em → 후 0.288em, Kunstler Script 0.085 → 0.304em), PopupWindowTests 689, BehaviorTests 1644, verify-strike-62 343, popup-parity 149 통과. 폐쇄망 글꼴 값 확인·WPF 재빌드 반입·실제 팝업 확인·배율 125%+ 미실행. 서버·저장 데이터·웹 변경 없음.
- 상태: 원격 반영(main 푸시).

## 2026-11-28-04 — dev: 62-5_취소선사진정정·글꼴값확인도구_수정

- 이유: 2026-11-28-03 후속에서 폐쇄망 사진 2장을 반대로 해석해 기록함. 취소선이 글자 윗부분에 걸려 역할을 못 한 쪽은 WPF 실제 팝업이고 웹 「실제 크기로 보기」는 정상이었다. 원인 후보인 폐쇄망 글꼴 파일의 취소선 값을 확인할 도구가 필요.
- 변경:
  - 기록 정정: TODO62-5(정정 절 추가, 기존 문장은 취소선 표시로 보존), ACTIVE_TASKS, CHANGELOG 2026-11-28-03 후속 문구, 하네스 주석.
  - `scripts/list-wpf-font-faces.ps1`: 글꼴별 `Strike`·`StrikeThk`·`Underline`(em, WPF Typeface 값)·`Check`(0.15 미만·0.45 초과 '취소선 위치 이상')·`File` 열 추가, 넓은 출력.
- 판단: 웹 보정(d73f57b·5c7d662)은 이 PC 기준 WPF 정상 동작에 맞춘 것으로 유지. 폐쇄망 실제 팝업 이상은 로컬 미재현(같은 이름 글꼴로 WPF 정상) → 폐쇄망 글꼴 파일 값 비정상 또는 서체 대체 의심, 미확정. WPF 보정은 스크립트 결과 확인 후 결정.
- 주요 파일: `scripts/list-wpf-font-faces.ps1`, `docs/design/62_취소선_문단서식_편집메뉴_TODO.md`, `docs/policies/ACTIVE_TASKS.md`, `scripts/verify-strike-62.cjs`, `scripts/verify-strike-62-entry.tsx`, `version-history/CHANGELOG.md`.
- 검증: 이 PC에서 `list-wpf-font-faces.ps1 -Filter Youandi` 실행 — YouandiModern Head·HeadExtraBold 0.3/0.02, TextBold 0.263/0.05 출력, '이상' 없음. 폐쇄망 실행·WPF 수정 미실행. 제품 코드 변경 없음.
- 상태: 원격 반영(main 푸시).

## 2026-11-28-03 — dev: 62-5_미리보기취소선WPF위치_수정

- 이유: 2026-11-28-02 실측에서 웹 미리보기 취소선이 WPF 실제 팝업보다 1~3.5px 위·32px에서 1px 굵게 그려짐을 확인(글자·전달값은 동일). 실제 팝업(WPF)을 기준으로 미리보기만 맞추기로 결정.
- 변경:
  - `PopupRichBlocks.tsx`: 취소선 구간을 안쪽 span(`data-rich-strike`)으로 감싸 그리고, 브라우저 `line-through` 대신 `richStrikeStyle`(글꼴 취소선 위치에 그린 밑줄, skip-ink 끔)을 적용. 밑줄은 바깥 span 일반 밑줄 유지.
  - `popupRichText.ts`: `RICH_STRIKE_METRICS`(WPF `Typeface.StrikethroughPosition·Thickness` 실측: 맑은 고딕·Noto Sans KR·Noto Serif KR·굴림·돋움·바탕), 근사값 `RICH_STRIKE_FALLBACK`(0.3/0.05em), 기본 글꼴 `RICH_STRIKE_DEFAULT_FONT`, `richStrikeStyle` 추가.
  - 하네스: `verify-strike-62.cjs`에 허용 오차 검사(중심 ±1px·두께 ±1px) 추가, `verify-rich-text-49.cjs` 취소선 표시 검사를 안쪽 span 기준으로 갱신.
  - 문서: TODO62-5 보정 기록·체크, 실측 보고서 전후(`report-before.md`·`report-after.md`, 캡처 `*.before.png`·`*.after.png`), ACTIVE_TASKS, 가이드 공지 2026-11-28.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupRichBlocks.tsx`, `popupRichText.ts`, `guide/guideNotices.ts`, `scripts/verify-strike-62.cjs`, `scripts/verify-rich-text-49.cjs`, `docs/reviews/TODO62-5_strike_measure/`, `docs/design/62_취소선_문단서식_편집메뉴_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: verify-strike-62 230(중심 차이 최대 0.5px, 수정 전 코드는 허용 오차 검사 실패), rich-text-49 116, survey-rich-text-55 81, preview-61 343, parity 149, completion-ux-43 86, common-sample-69 81, guide-registry 653, guide-render 34 통과. `tsc --noEmit` 통과, eslint 오류 0(기존 경고 1). 폐쇄망 유앤아이 글꼴 값·Windows 배율 125%+·로컬 실화면·폐쇄망 미실행. WPF·서버 변경 없음.
- 후속(폐쇄망 사진 대조, 2026-11-28-04에서 정정 — 아래 사진 방향은 반대로 읽은 것): 웹 「실제 크기로 보기」에서 `Noto Sans 32`·`유앤아이Modern 32` 취소선이 글자 윗부분에 걸리고 WPF는 가운데. 마지막 줄 `Noto Serif 32`는 실제로 글꼴 미지정(폐쇄망 기본 Youandi New Kr Text)이라, 글꼴 미지정 구간을 맑은 고딕 값으로 두던 것을 근사값(0.3/0.05em, WPF 미설치 글꼴 기본값과 같음)으로 변경. 표에 `Noto Sans`·`Noto Serif`(0.322/0.05), 이 PC 설치본 YouandiModern Head·HeadExtraBold(0.3/0.02)·TextBold(0.263/0.05), Text(TextBold 값 추정) 추가. 하네스 STR-07(폐쇄망 글꼴 이름)·STR-08(Youandi 설치본) 추가, 허용 오차를 '중심 ≤ 1px + (두께 차 + 잉크 높이 차)/2'로 정리 → 343건 통과(Youandi 0px). 수정 전 코드로 재측정한 표를 `report-before.md`로 교체. 사진 수준의 어긋남은 이 PC 같은 글꼴로 미재현(폐쇄망 환경 요인 추정, 확인 필요). Youandi Head 밑줄 웹 3px 위는 별도 관찰. 회귀: rich-text-49 116·survey-55 81·parity 149·guide-registry 653, tsc 통과.
- 상태: 원격 반영(main 푸시).

## 2026-11-28-02 — dev: 62-5_취소선위치실측_추가

- 이유: 폐쇄망에서 웹 「실제 크기로 보기」와 WPF 실제 팝업의 취소선 위치·굵기가 달라 보이는 관찰(TODO62-5)을 같은 데이터로 재현·계측할 필요. 기존 `CheckStrikethrough62`는 Run 속성만 확인하고 선의 화면 위치는 검사하지 않음.
- 변경:
  - `scripts/verify-strike-62.cjs`(+`verify-strike-62-entry.tsx`) 추가: STR-01~05 케이스(글꼴 미지정·Noto Sans KR·Noto Serif KR·유앤아이Modern, 12/16/28/32, 굵게·기울임, LEFT/CENTER/RIGHT)를 장식 변형 G·S·U·C로 웹 미리보기와 WPF PopupWindow(PopupParityCapture)에 그려, 차이 행으로 선·글자 잉크 상자를 잰다. STR-06 웹 DOM 검사. 결과 `report.md`·`report.json`.
  - 실측 결과와 대표 캡처를 `docs/reviews/TODO62-5_strike_measure/`에 보관. TODO62-5 실측 기록·체크, ACTIVE_TASKS 갱신.
- 결과: 글자 잉크 높이는 동일, 취소선 중심은 웹이 WPF보다 12·16px 1px, 28px 2px, 32px 1.5~3.5px 위(잉크 대비 0.04~0.09). 32px 두께 웹 3 / WPF 2. WPF는 한글 가운데(잉크 0.47~0.55). 제품 코드 변경 없음, 보정 소유 결정 대기.
- 주요 파일: `scripts/verify-strike-62.cjs`, `scripts/verify-strike-62-entry.tsx`, `docs/reviews/TODO62-5_strike_measure/`, `docs/design/62_취소선_문단서식_편집메뉴_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: verify-strike-62 199건 통과(WPF 캡처 68장). 유앤아이Modern 미설치(대체 글꼴), Windows 배율 125% 이상·폐쇄망 실측·SCR-01~06 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-28-01 — dev: 61-23_실제크기미리보기표시모드_추가

- 이유: 큰 모니터에서 더 작은 해상도 프리셋을 고르면 가상 화면이 작거나 일부 잘린 채 보여, 관리자 화면 표시를 실제 단말의 물리 크기로 오인할 위험이 있다(2026-11-27 TODO61-23 후속 설계). 승인된 B+A안(표시 모드 분리 + 안내) 구현.
- 변경:
  - `PopupPreviewDialog.tsx`: 도구 패널에 표시 모드 토글(레이아웃 확인 기본 / 화면 비율 확인)과 안내 문구(모드·해상도·배율, 실제 모니터 크기·확대 설정에 따라 다를 수 있음, 잘림 시 가상 화면 일부·본문 스크롤과 별개) 추가. 화면 비율 확인은 DIP 레이아웃을 다시 계산하지 않고 가상 화면 전체에 한 축척을 곱해 축소(확대 없음, 바깥 스크롤 없음). 닫으면 모드만 기본으로 복귀.
  - 같은 파일: 가운데 스크롤·스크롤바 폭 측정을 rAF `useEffect` → 콜백 ref + `useLayoutEffect`로 변경(처음 열 때 Portal 부착 전 측정 누락, 보이지 않는 탭에서 rAF 미실행으로 도구 패널이 스크롤바와 겹치던 경로).
  - `popupPreviewDialogLayout.ts`: `PreviewDisplayMode`, `previewFitScale`, `PREVIEW_FIT_INSET` 추가.
  - 하네스 `verify-popup-preview-61.cjs`(+entry): UX-01·02·04·05 검사 16건 추가. Edge 158 headless에서 화면보다 큰 뷰포트를 에뮬레이션하면 페이지가 hidden이 되어 프레임·resize·스크린샷이 멈추던 문제 대응(화면 ≥ 뷰포트, hidden이면 bringToFront, 남은 프로필 삭제, 미지 경로 404, CDP 30초 제한). 이 문제로 변경 전 코드에서도 같은 하네스가 실패·무한 대기했음을 확인.
  - 가이드: 컴포넌트 설명·값 목록 갱신, 2026-11-28 공지 추가. 문서: TODO61-23 구현 기록·체크, ACTIVE_TASKS, `61_POPUP_LAYOUT_GUIDE.md`, `ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreviewDialog.tsx`, `popupPreviewDialogLayout.ts`, `guide/guideData.ts`, `guide/guideNotices.ts`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-preview-61-entry.tsx`, 문서 4종.
- 검증: `tsc --noEmit` 통과, eslint 오류 0. preview-61 343(3회 연속)·image-preview 49·popup-parity 149·guide-registry 649·guide-render 34·common-sample-69 81 통과. UX-03 배율×모드 조합, 브라우저 줌·Windows 고DPI 실측, 로컬 실화면, 폐쇄망 확인은 미실행. TODO62-5 취소선 측정(STR-01~06)·SCR-01~06은 미착수.
- 상태: 원격 반영(main 푸시).

## 2026-11-27-01 — dev: 62-5·61-23_서식스크롤재귀검증_해상도미리보기설계_추가

- 이유: 폐쇄망 WPF 실제 팝업과 관리자 「실제 크기로 보기」에서 취소선 위치·본문 스크롤 표현이 달라 보이는 관찰, 고해상도 관리자 화면에서 저해상도 가상 화면을 실제 물리 크기로 오인할 위험을 기존 TODO에 반영.
- 변경: TODO62-5에 취소선 STR-01~06 측정/재귀 검증 절차, TODO61-23에 승인된 레이아웃 확인/화면 비율 확인 모드·해상도 안내, SCR-01~06·UX-01~05·전 유형 회귀 기준 추가. ACTIVE_TASKS의 해당 진행 상태와 다음 작업 갱신.
  - 후속: c796eb9에서 CHANGELOG가 이 항목만 남기고 기존 이력 5,619줄이 덮어써져, 88e2f11 시점 전체 이력을 복구하고 이 항목을 기존 형식(`## 날짜-순번 — 제목`, 이유/변경/주요 파일/검증/상태)으로 맨 위에 다시 기록.
- 주요 파일: `docs/design/62_취소선_문단서식_편집메뉴_TODO.md`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`, `version-history/CHANGELOG.md`.
- 검증: main 88e2f11 코드·문서 정적 대조 및 폐쇄망 화면 사진 관찰. 문서 반영만 수행. 타입 검사, 테스트 하네스, Windows 빌드, 로컬 실화면, 원격 DB, 폐쇄망 반입본 검증은 미실행. API·서버·WPF·웹 실행 코드와 정책 변경 없음. 복구 후 88e2f11 대비 diff가 이 항목 추가뿐임을 확인.
- 상태: TODO 문서 변경은 원격 반영(80c1b0f·070dd31·918e4e4·c796eb9). CHANGELOG 복구는 원격 반영(main 푸시). 기존 TODO 완료 표시 변경 없음.

## 2026-11-26-09 — dev: 68_공통코드0101적용경로통일_삭제

- 이유: 0101 적용 경로가 조회 함수(`searchCodes` → `api.clCode.search` → `loadPopupDefaultCodes`)와 받아 둔 목록(`defaultCodes`) 두 가지였다. 폐쇄망은 공통코드 스토어(`useCommonCodeStore`의 `code0101`)를 쓰고 조회 API 경로는 쓰지 않아, 목록 하나로 통일.
- 변경:
  - 공통 `popupDefaults.ts`에서 `loadPopupDefaultCodes` 삭제(공통 모듈은 조회 API를 부르지 않음). `applyPopupDefaultCodes(목록)`만 공개.
  - `sample/IS063M02Sample.tsx`에서 `searchCodes` prop·조회 effect 삭제, `defaultCodes`만 사용.
  - `scene/scene-router.tsx`: 로컬에는 공통코드 스토어가 없어 라우트가 0101을 한 번 받아 `defaultCodes`로 넘김(코드 그룹은 문자열 '0101' — 공통 모듈 값 import 시 에디터 묶음이 라우터에 딸려 오는 것 방지).
  - `RgstPop/PopupEditorDialog.tsx`: 받은 0101 목록을 `applyPopupDefaultCodes`에 넘기도록 교체(동작 동일, 조회 실패면 빈 목록 = 파일 기본값).
  - 가이드: 프로세스 P1 단계·함수 목록·0101 공지 영향 이름·조치·11-26 공지 문구 갱신. 하네스 진입점 `#is063-codes`는 목록을 처음부터 넘김.
  - 문서: TODO68, 웹 샘플 인계 문서, 미리보기 이식 가이드(`ADMIN_POPUP_PREVIEW_COMPONENTS`).
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupDefaults.ts`, `sample/IS063M02Sample.tsx`, `guide/guideData.ts`, `guide/guideNotices.ts`, `zero-rule-web/main/src/scene/scene-router.tsx`, `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`, `scripts/verify-popup-common-sample-69*.{cjs,tsx}`, 문서 3종.
- 검증: `tsc --noEmit` 통과, eslint 오류 0(기존 경고 2). common-sample-69 81·rgstpop-quiz-rule 52·guide-registry 645·guide-render 34·transform-64 79·pick-fields 34 통과. 로컬 라우트 실화면·폐쇄망 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-26-08 — dev: 68_폐쇄망반영기준20261126·공지_수정

- 이유: 20261126 반입본(기준 53d4d41)이 폐쇄망에서 정상 동작함을 확인(공통코드 조회 API 경로 제외 — 폐쇄망은 공통코드 스토어 사용). 가이드 NEW 기준을 올리고, 반입 이후 변경(신규 폼 기본 크기·스토어 code0101 연결)을 공지로 안내할 필요.
- 변경: `guide/guideNotices.ts` `CLOSED_NET_APPLIED`를 20261126 / 2026-11-25로 변경, 2026-11-26 공지(신규 폼 가로·세로 기본값·`applyPopupDefaultCodes(code0101)` 스토어 연결·진입점 import) 추가, 0101 공지 조치에 스토어 경로 보완. `verify-popup-guide-render.cjs` NEW 기대값 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts`, `scripts/verify-popup-guide-render.cjs`.
- 검증: guide-render 34(11-26 공지만 NEW, 11-25 이전 NEW 없음, 20261126 표기)·guide-registry 648 통과.
- 상태: 원격 반영(main 푸시).

## 2026-11-26-07 — dev: 69_공통함수이름export_수정

- 이유: 2026-11-26-05에서 진입점에 `normalizePopupLink`·`popupDemoQuestions`를 `default as`로 추가해, 가이드 등록 검사(`verify-popup-guide-registry`)가 두 함수를 컴포넌트로 보고 실패했다(05 검증 때 이 하네스 미실행).
- 변경: 두 파일에 이름 export(`export { normalizePopupLink }`·`export { popupDemoQuestions }`)를 추가하고 `index.ts`는 이름으로 다시 내보냄. 기존 default export와 호출부는 그대로.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/index.ts`, `normalizePopupLink.ts`, `popupDemoQuestions.ts`.
- 검증: `tsc --noEmit` 통과, eslint 오류 0. guide-registry 648·guide-render 34·common-sample-69 81·rgstpop-quiz-rule 52·transform-64 79 통과.
- 상태: 원격 반영(main 푸시).

## 2026-11-26-06 — dev: 68_IS063공통코드스토어0101연결_추가

- 이유: 폐쇄망 업무 화면은 `useCommonCodeStore`가 `codeList`('0101' 포함)를 `Common_Select_Code`로 일괄 조회해 `code0101`로 제공한다. 샘플은 조회 함수(`searchCodes`) 경로만 있어 스토어 목록을 그대로 넘기는 연결 방법과 검증이 필요했다.
- 변경:
  - `sample/IS063M02Sample.tsx`에 `defaultCodes` prop 추가(`searchCodes`와 둘 중 하나). 목록이 오면 `applyPopupDefaultCodes()`로 적용하고 다시 그린다. `undefined`는 로딩 전(파일 기본값), 배열은 로딩 완료. 목록·길이 의존으로 제자리 갱신에도 재적용. 기존 폼 값은 유지.
  - 하네스 진입점 `#is063-store`(300ms 늦게 스토어 목록 전달)와 검사 1건 추가.
  - 문서: TODO68에 폐쇄망 스토어 구조·`IS063M02.tsx`의 `code1001` → `code0101` 정정 필요·연결 코드 기록, 인계 문서 0101 행 보완.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02Sample.tsx`, `scripts/verify-popup-common-sample-69-entry.tsx`, `scripts/verify-popup-common-sample-69.cjs`, `docs/design/68_팝업최소크기_300x300_공통화_TODO.md`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`.
- 검증: `tsc --noEmit` 통과, sample eslint 0건. `verify-popup-common-sample-69.cjs` 81건 통과(늦은 스토어 목록으로 신규 TEXT 폼 650×490, 입력 하한 320/330). 폐쇄망 실제 스토어 연결·저장은 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-26-05 — dev: 69_팝업공통import진입점일원화_수정

- 이유: TODO69에서 샘플만 공통 진입점(`@/features/PopupcommonComponent`)으로 바꿔, 등록 화면(RgstPop)·라우트·가이드·다른 샘플은 하위 파일 직접 경로와 `'..'`·`'../..'`가 섞여 있었다. 이식 시 import 기준을 하나로 맞출 필요가 있었다.
- 변경:
  - 진입점 import로 교체: `features/RgstPop/RgstPop.tsx`·`PopupTemplateDialog.tsx`·`PopupEditorDialog.tsx`(개별 21줄 → 1개), `scene/scene-router.tsx`, `sample/PopupIndependentSamples.tsx`·`popupSampleData.ts`, `guide/guideData.ts`·`guideRunners.tsx`·`GuideSavePartsTab.tsx`·`tabs/GuideLiveTab.tsx`. 공통 모듈 내부 파일끼리와 guide·sample 전용 파일 참조는 순환 참조 방지를 위해 상대경로 유지.
  - `index.ts` 추가 공개: `displayImageSize`, `previewOverlay`, `POPUP_LAYOUT`·`POPUP_COLORS`, `normalizePopupLink`, `popupDemoQuestions`.
  - 하네스 `verify-rgstpop-quiz-rule`·`verify-popup-guide-render`·`verify-popup-transform-64`·`verify-popup-parity` webpack에 `@/features/PopupcommonComponent$` 별칭 추가.
  - 문서: `ADMIN_POPUP_EDITOR_TRANSFORM.md`·`ADMIN_POPUP_PREVIEW_COMPONENTS.md` 예제 import를 진입점으로 정정, TODO69에 후속 기록.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/index.ts`, `features/RgstPop/*.tsx`, `scene/scene-router.tsx`, `PopupcommonComponent/sample/*`, `PopupcommonComponent/guide/*`, `scripts/verify-*.cjs`, `docs/design/69_PopupcommonComponent_공통화_샘플페이지_TODO.md`, `docs/interfaces/Web/ADMIN_POPUP_*.md`.
- 검증: `tsc --noEmit` 통과, eslint 오류 0(기존 경고 2건). 하네스 69(80)·rgstpop-quiz-rule(52)·guide-render(34)·transform-64(79)·pick-fields(34) 통과. `verify-popup-parity`(WPF 대조)·Next 빌드·폐쇄망 빌드 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-26-04 — dev: 68_IS063신규폼가로세로코드초기값_추가

- 이유: IS063 신규 폼의 가로·세로가 비어 있어 입력칸과 우측 미리보기·실제 크기 보기(기본 560×420 대체 표시)가 서로 다른 값을 보이고, 공통코드 0101 WIDTH·HEIGHT가 입력값에 반영되지 않았다. 기본값·레이아웃 파일의 하드코딩 수치도 공통코드 대상인지 점검할 필요가 있었다.
- 변경:
  - `sample/IS063M02Sample.tsx` `newPopup()`이 '폼 생성' 시점의 `POPUP_DEFAULTS.window.width/height`(0101 반영값, 없으면 파일 값 560×420)를 `popup.width/height`에 한 번 채운다. IMAGE는 가로만 채우고 세로는 '세로 자동'이 이미지 비율로 계산한다. 유형 전환·불러오기·코드 재조회는 덮어쓰지 않고, 지운 빈칸과 저장 시 '가로·세로를 입력해 주세요' 검사는 유지한다.
  - `imagePreviewLayout.ts` 설명 글자 기본값 `?? 14`를 `POPUP_DEFAULT_FONT_SIZES.imageDescription`으로 교체(같은 값 중복 제거).
  - `popupPreviewFallback.ts` `PREVIEW_VIDEO_QUIZ_COMPLETION_RATIO`에 `@deprecated` 표시. 모듈 로드 시점 고정값이라 0101 VQRATIO가 반영되지 않는다(내부 사용처 없음, 폐쇄망 호환을 위해 이름 유지).
  - `scripts/verify-popup-common-sample-69.cjs`: TODO69 `@/features/PopupcommonComponent` import에 맞춰 webpack 별칭을 추가하고, 신규 TEXT 폼 560×420 채움·지운 빈칸 유지, 0101 WIDTH 650·HEIGHT 490 주입 시 신규 IMAGE 가로 650·세로 빈칸 검사로 기대값을 갱신.
  - 문서: TODO68에 구현 결과·하드코딩 수치 점검표(정책 기본값/계약 범위/WPF 창 구조/미리보기 환경 구분과 코드화하지 않는 이유)를 추가하고, '신규 빈 입력칸 유지' 문구를 정정. 웹 샘플 인계 문서에 신규 폼 초기값과 폐쇄망 스토어 `code0101` → `applyPopupDefaultCodes` 연결 방법을 반영. ACTIVE_TASKS 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02Sample.tsx`, `imagePreviewLayout.ts`, `popupPreviewFallback.ts`, `scripts/verify-popup-common-sample-69.cjs`, `docs/design/68_팝업최소크기_300x300_공통화_TODO.md`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: `tsc --noEmit` 통과, eslint 오류 0(기존 `popupRichText.ts` 경고 1건). `verify-popup-common-sample-69.cjs` 80건 통과(TODO69 import 변경 후 별칭 누락으로 빌드 실패하던 것 포함 해소), `verify-rgstpop-quiz-rule.cjs` 52건 통과. 0101 적용 TEXT 폼의 650×490 저장 왕복, `verify-popup-parity.cjs`(WPF 대조), Next 빌드, 실화면, 폐쇄망 저장은 미실행.
- 상태: 원격 반영(main 푸시).

## 2026-11-26-03 — doc: TODO68 신규 등록 폼 가로·세로 초기값 범위 확정

- IS063 최초 폼 생성에서 공통코드 0101의 WIDTH·HEIGHT 적용값을 실제 입력 상태에 채우는 요건을 정의했다.
- 등록 화면의 기본값·범위·미리보기 사용처를 정적 대조하고 기존 데이터 불러오기와 재편집 검증 기준을 기록했다. 구현 및 폐쇄망 실화면 검증은 대기 중이다.

## 2026-11-26-02 — doc: TODO68 폐쇄망 IS063M02 공통코드 0101 스토어 연동

- 이유 · 폐쇄망 업무 화면은 공통코드를 일괄 조회해 스토어에서 읽으므로, 샘플의 조회 콜백 연결 절차를 업무 화면에 맞게 보완한다.
- 변경 · TODO68에 `code0101` 연결, 초기 로딩·빈 응답·폼 생성 순서, 기존 값 보존 및 폐쇄망 확인 항목을 추가한다. 활성 작업표에 후속 확인을 연결한다.
- 주요 파일 · `docs/design/68_팝업최소크기_300x300_공통화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · 폐쇄망 제공 캡처와 Git `main` 공통 파서·샘플의 정적 대조. 코드 구현·폐쇄망 실행 검증 대기.

## 2026-11-26-01 — dev: TODO69 IS063M02 Sample 공통 import 진입점 일원화

- 이유: IS063M02 Sample에서 공통 팝업 모듈을 개별 파일별로 import하던 구조를 `PopupcommonComponent/index.ts` 단일 공개 진입점으로 정리해 샘플 이식과 호출 위치를 단순화.
- 변경: `sample/IS063M02Sample.tsx`, `sample/PopupSampleEditor.tsx`, `sample/PopupListSample.tsx`의 공통 기능 import를 `from '..'`로 일원화. `index.ts`에서 기존 사용 중이던 `imageSizeMode`를 추가 공개. 샘플 전용 데이터(`./popupSampleData`)와 MUI·React import는 유지. 공통 로직·컴포넌트 구현·API 계약 변경 없음.
- 검증: Git main 소스의 기존 공개 export와 신규 import 정적 대조, 업데이트된 파일 재조회. 타입검사·Next 빌드·로컬 실행·폐쇄망 화면 검증은 미실행.
- 후속 보완: 샘플 3개 파일의 `from '..'`를 `from '@/features/PopupcommonComponent'`로 수정. `main/tsconfig.json`의 `@/* → src/*` 경로 별칭을 확인해 프로젝트 내 다른 화면에서도 동일 import 문구 사용 가능하게 함. 외부 프로젝트는 해당 별칭을 별도로 설정하거나 상대/패키지 경로를 사용해야 함.
- 상태: Git main 반영 완료. 실환경 회귀 검증 대기.


## 2026-11-25-21 — IS063 샘플 가로·세로 빈 값 저장 검사

- 이유: 정합성 보완. IS063 저장 검사가 가로·세로 최소·최대만 보고 빈 값은 통과시켜(`?? 최소`·`?? 0`), IMAGE가 아닌 팝업을 크기 없이 저장할 수 있었음. 서버(`PopupService` 관리자 저장)는 IMAGE 외 너비·높이를 필수로 거절하고, 미리보기는 빈 칸을 화면 기본값 560×420으로 보여 줘 크기가 들어간 것처럼 보임.
- 변경: IS063 저장에 'IMAGE가 아니면 가로·세로 필수' 검사('가로·세로를 입력해 주세요.') 추가. IMAGE는 빈 가로 = 이미지 원본 크기 기준이라 그대로 허용. 폼 생성·유형 변경 때 기본값으로 입력칸을 채우는 방식은 검토 후 넣지 않음(입력한 값·이전 값을 덮어쓰지 않음). 인계 문서 입력 검증 행 갱신.
- 주요 파일: `sample/IS063M02Sample.tsx`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`, `scripts/verify-popup-common-sample-69.cjs`.
- 검증: tsc·eslint 통과. common-sample-69 77(새 TEXT 폼 빈 크기 저장 거절, 입력한 세로 420 저장 — 하네스의 세로 입력에 포커스 이동을 넣어 입력 중 글자가 IMAGE 단계까지 남던 문제 정리), guide-registry 643. 변경 전 컴포넌트로는 빈 크기 저장 검사가 실패함을 확인.
- 상태: 커밋·원격 반영. 20261126 반입본 이후 변경(반입본 미포함).
- 보완(IMAGE 포함): IMAGE도 가로·세로 필수로 변경(조건에서 IMAGE 예외 삭제). 서버는 IMAGE 빈 값을 '이미지 원본 크기 기준'으로 받지만 이 화면은 크기를 넣게 함(세로 자동·'이미지 크기에 맞추기'가 값을 채움, 빈 칸 미리보기 560×420과 실제 크기 불일치 방지). 인계 문서 갱신. common-sample-69 78(IMAGE 빈 크기 저장 거절 추가), image-preview 49, guide-registry 643, tsc·eslint 통과.

## 2026-11-25-20 — docs: 20261126 반입본 생성(20261125 대체)

- 이유 · 반입 준비. 20261125 반입본(2a97149) 이후 같은 날 0101 SIZEMIN 삭제·MINW/MINH 통합(27 closednet 24→23건), 정수 칸 소수점 방어, 주관식 칸 높이 자동(웹·WPF), 완료 팝업·버튼 가이드, 공통 팝업 UI 가이드 PPT 2종, 인터페이스 Word·PDF·Excel 재생성이 추가됨. 20261125는 폐쇄망 미반입·27 미실행 상태라 날짜 관례(생성일 다음 날)대로 20261126으로 다시 만들고 20261125는 삭제.
- 변경 ·
  - 삭제: `offline-export/20261125`(폴더·TAR·TGZ), `.offline-cache/git-history-20261125`, `.offline-cache/notes-20261125.md`.
  - 변경 요약 `.offline-cache/notes-20261126.md`(20261125 내용 + 20261125 대체·그 27 실행 금지 안내, 0101 23건·MINW/MINH 입력 하한, 정수 방어와 폐쇄망 코드이름 소수 입력 확인 요청, 주관식 높이 자동, PPT 2종, Word·PDF·Excel v3.11).
  - 히스토리 번들 `bash scripts/export-git-history-bundle.sh -d 20261126`: 20261124 번들에서 연속(main 5701e97 → 9fce238, 34개 추가), 민감값·제외 경로·트리 차이 점검 0.
  - 옵션 `-Date 20261126 -NotesFile .offline-cache/notes-20261126.md -GitHistoryDir .offline-cache/git-history-20261126 -DbFiles 27 closednet·26 -VerifyBuild -Force`(서버 제외, 첫 시도의 -File 인자 오류로 생긴 빈 폴더 덮어씀). 직전 반입본 자동 20261124(1eca966). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 60·M 22·D 3, WPF 소스 100, 문서 214 + DB 스크립트 2 + CI 이미지 2, 히스토리 번들 5. npm 변경 없음.
- 검증 · 폴더형 publish·단일 EXE(91,833,678 Byte). TAR 4개 검증, TGZ SHA256 `17a62b2b481d51910ca280b48738a5d6c157639abdd1036a7d8b5da68e476f99` 일치(26,519,687 Byte). 누락 점검: PPT 2종·27 closednet(23건, SIZEMIN 코드 행 없음)·26·`WPF_SPEC_v3.11.xlsx`·Word·PDF·61 레이아웃 가이드·buttons.md·CI 이미지 포함, `popupDefaults.ts`·`PopupNumberField.tsx`·`IS063M02Sample.tsx`·가이드 2종·`SurveyPopupView.xaml.cs`·SurveyStyles V1·V2가 작업 트리와 같음(줄바꿈 제외). 28 삭제 스크립트·`WPF_SPEC_v3.10.xlsx`·RgstPop·`globalStyle.ts` 없음, scene-router RgstPop 참조 0. README-IMPORT 기준 5473671·직전 20261124(1eca966).
- 미완료 · 폐쇄망 반입·적용, 폐쇄망 DB 26·27 실행.
- 상태 · 반입본 생성·검증 완료(`offline-export/20261126`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.
- 재생성(같은 날): IS063 가로·세로 빈 값 저장 거절(39735b3·53d4d41, IMAGE 포함)을 넣기 위해 20261126을 기준 53d4d41로 다시 만듦(-Force). 변경 요약에 '컨텐츠 등록 샘플 가로·세로 필수' 항목 추가, 히스토리 번들 다시 생성(20261124 번들에서 연속, main 5701e97 → 6ba5040, 36개). 구성 동일(웹 A 60·M 22·D 3, WPF 100, 문서 214 + DB 2 + CI 이미지 2, 번들 5). 단일 EXE 빌드 확인, TGZ SHA256 `4b7079e7a8ec46f888a76e9ed4147d5b7f781f0f0dc788cc4748e9b5229f2a37` 일치(26,520,002 Byte). 누락 점검 재실행: PPT 2종·27 closednet·26·Excel v3.11·Word·PDF·인계 문서·CI 이미지 포함, 웹 5개 파일 작업 트리와 같음(IS063 빈 값 검사 포함), 28·v3.10·RgstPop 없음.

## 2026-11-25-19 — docs: 인터페이스 산출물(Word·PDF·Excel) 최신화

- 이유 · 반입 준비. 계약서 `POPUP_INTERFACE_SPEC.md`가 2026-11-23 이후 창 최소·최대 공통(5a46b9d)·화면 상한 90%(ab1ebf9)·글꼴 ID 삭제(18b45bb)·VIDEO descriptionBlocks(3ee8f39)로 바뀌었으나 Word·PDF·Excel은 2026-11-23 상태로 남음.
- 변경 · 계약서 최신화 2026-11-22 → 2026-11-25, 머리에 「3.7 보완(2026-11-25, 창 최소·최대 공통)」 추가(계약 버전 3.7 유지, JSON 변경 없음). `scripts/export-wpf-spec-xlsx.py` VERSIONS에 v3.11(창 최소·최대 공통, 글꼴 ID 삭제, VIDEO descriptionBlocks) 추가 후 `WPF_SPEC_v3.11.xlsx` 생성(v3.10 삭제). `export-interface-word.ps1`·`export-interface-pdf.vbs`로 `WPF_Popup_API_Interface_v3.7.docx`·`.pdf` 재생성.
- 주요 파일 · `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.11.xlsx`, `WPF_Popup_API_Interface_v3.7.docx`·`.pdf`.
- 검증 · Excel 생성(버전 이력 9행), Word 표 39·제목 103, PDF 내보내기 성공. 옛 파일명 `WPF_SPEC_v3.10.xlsx` 참조 0건. 같은 시점 웹·WPF 정합성 점검: PopupWindowTests 689, BehaviorTests 1644, popup-parity 149, 웹 하네스 13종(preview-61 309·completion-ux-43 86·survey-55 81·rich-text-49 116·common-sample-69 75·rgstpop 52·transform-64 79·image-preview 49·guide 643·34·quiz-byte-73 44·pick-fields 34) 통과.
- 상태 · 커밋·원격 반영.

## 2026-11-25-18 — 정수 입력칸·정수 공통코드 소수점 방어

- 이유: 창 크기·우선순위·퀴즈 통과 개수 같은 정수 값에 소수가 들어오는 것을 막는 처리가 없었음. 숫자 입력칸(type=number)이 560.5를 받아 저장 값으로 넘겼고(서버·DB NUMBER(10,2)도 그대로 저장), 공통코드 0101도 숫자이기만 하면 WIDTH 560.5·HIDEDAYSMAX 30.5를 받아들임. 코드 관리 화면은 코드(CODE)만 영문·숫자로 검사하고 코드이름(CODE_NM, 값)은 길이만 검사함.
- 변경: 공통 `PopupNumberField`에 `integer` 옵션 — 소수점·지수 키(. , e E + -) 차단, 붙여 넣은 정수 아닌 값은 화면·값 모두 반영 안 함. IS063 샘플 가로·세로, 퀴즈 통과 기준 개수, RgstPop 표시 우선순위·이미지 너비/높이에 적용, RgstPop 창 최소·최대 입력(`PopupDimensionField`)도 같은 방어. IS063 저장 검사에 정수 확인('크기는 소수점 없이 정수로 입력해 주세요.'). `popupDefaults.ts` `POPUP_INTEGER_CODES`(WIDTH·HEIGHT·MINW·MINH·MAXW·MAXH·FONTMIN/MAX·HIDEDAYSMIN/MAX)는 소수면 무시(정수가 아님). 비율·배경 어둡기·음량·완료 비율은 소수가 정상이라 제외. 가이드 함수 설명에 integer 추가.
- 주요 파일: `PopupNumberField.tsx`, `popupDefaults.ts`, `IS063M02Sample.tsx`, `PopupQuizRuleFields.tsx`, `RgstPop/PopupEditorDialog.tsx`, `guide/guideData.ts`, `scripts/verify-popup-common-sample-69.cjs`, `scripts/verify-rgstpop-quiz-rule.cjs`.
- 검증: tsc·eslint 통과. common-sample-69 75(세로 칸 '.'·'e' 키 차단·'5' 허용, 붙여 넣은 480.5 미반영), rgstpop-quiz-rule 52(HEIGHT 420.5·HIDEDAYSMAX 30.5 무시, OVERLAY 0.5 반영), guide-registry 643·render 34, image-preview 49, transform-64 79.
- 상태: 커밋·원격 반영. 실제 키보드 입력(헤드리스 이벤트로 대체)·폐쇄망 코드 관리 화면 CODE_NM 소수 입력 가능 여부 미확인.

## 2026-11-25-17 — 공통코드 0101 SIZEMIN 삭제·MINW/MINH로 입력 하한 통합

- 이유: 창 크기 입력 하한(SIZEMIN)과 기본 창 최소 크기(MINW·MINH)가 둘 다 300이고, 최소 크기 입력 칸이 없는 관리자 화면(IS063 샘플)에서는 모든 팝업이 MINW·MINH로 저장돼 역할이 겹침. 둘을 어긋나게 설정(SIZEMIN 400·MINW 300 등)할 여지만 남아 정합성 보완.
- 변경: 웹 `popupDefaults.ts` 범위 코드 접두어에서 SIZE 제거(SIZEMIN은 알 수 없는 코드로 무시), `popupSizeInputMin()`(MINW·MINH, 계약 300 이상) 추가, 기본 크기 < 최소 크기면 그 축을 파일 값으로 되돌리는 관계 확인 추가. IS063 샘플 가로·세로 입력 min·placeholder·저장 검사를 축별 MINW·MINH로(오류 문구 '가로 Wpx·세로 Hpx 이상'). RgstPop은 최소·최대 입력 칸이 있어 계약 범위(300) 그대로. 27 스크립트 2종 24→23건(폐쇄망 SORT_SEQ 1~23 재번호), MINW·MINH 설명에 '가로/세로 입력 하한' 추가. 이미 24건을 넣은 DB용 `28_popup_default_code_sizemin_delete_oracle.sql`(SIZEMIN 삭제 + MINW·MINH 설명이 이전 문구일 때만 갱신) 추가. 가이드 공지·인계 문서·db README, UI 가이드 PPT(화면 기본값 판) 12장(입력 범위 표 대신 가로·세로 입력 설명) 갱신.
- 주요 파일: `popupDefaults.ts`, `IS063M02Sample.tsx`, `guideNotices.ts`, `db/oracle/27_*`, `db/oracle/28_popup_default_code_sizemin_delete_oracle.sql`, `db/oracle/README.md`, `POPUP_FRONT_SAMPLE_HANDOVER.md`, `scripts/verify-popup-common-sample-69.cjs`, `scripts/build-ui-guide-default-deck.py`, 화면 기본값 판 PPT.
- 검증: 원격 개발 DB에 28 실행(SIZEMIN 1건 삭제, 재실행 시 0건·MINW/MINH 설명 각 1건 갱신), 새 연결로 0101 23건·SIZEMIN 0건 확인. tsc·eslint 통과. common-sample-69 73(MINW 320·MINH 330이 가로·세로 입력 min, 남아 있는 SIZEMIN 500 무시), guide-registry 643, guide-render 34. PPT OOXML 검증·12장 렌더링 확인.
- 상태: 커밋·원격 반영. 폐쇄망은 27 미실행 — 2026-11-25 반입본의 27(24건)은 실행하지 말고 다음 반입본의 23건 파일로 실행(28 불필요). 로컬 XE 미적용(27 미실행 상태) → 같은 날 후속: 로컬 XE `ZERO_RULE` 계정에 0101이 없는 것을 확인하고 23건 27 실행(그룹 1·코드 23건 병합, 새 연결로 23건·SIZEMIN 0건 확인, 28 불필요). db README 반영.
## 2026-11-25-16 — dev: 61_공통팝업UI가이드PPT화면기본값판_추가

- 이유 · 예시판(창 720×900) PPT는 그대로 고정하고, 폐쇄망 현재 정책인 화면 기본값(관리자 화면이 새 팝업에 넣는 POPUP_DEFAULTS, 창 560×420) 기준 판이 따로 필요.
- 변경 ·
  - `verify-popup-parity.cjs` PPT 캡처 모드에 `PARITY_DECK=default` 추가: 창 크기를 `popupDefaults.ts`에서 읽어(공통코드 0101로 바뀌는 값이라 숫자를 적지 않음) `deck-default/`에 캡처·deck.json(좁은 창은 360×480 유지).
  - `docs/design/61_popup_layout_guide/공통 팝업 UI 가이드 · WEB과 WPF (화면 기본값).pptx`: 예시판 복사본의 1~8장 캡처를 기본 창 캡처로, 치수선·숫자·참고 글을 실측 위치로 다시 그림(축척 1인치당 110px). 기본 창에서 스크롤로 가려지는 요소(설문 주관식, 퀴즈 두 번째 문항, 영상+퀴즈 문항)는 치수선 대신 참고 글로, 설문·OX의 버튼 치수선은 스크롤 내용과 겹쳐 빼고 9장·참고 글로. 모든 장 제목 오른쪽에 「화면 기본값 기준 · 창 560 × 420」.
  - 생성 스크립트 `scripts/build-ui-guide-default-deck.py`(기본값이 바뀌면 캡처 → 예시판 복사 → 스크립트로 다시 생성).
- 확인된 정책 내용 · 기본 창(흰 판 512×372)에서 VIDEO는 설명까지, 설문·OX·영상+퀴즈는 문항이 넘쳐 세로 스크롤이 생기고 문항 너비는 스크롤바만큼 446으로 줄어듦. IMAGE 이미지 칸 456×175, 영상+퀴즈 영상 188.
- 주요 파일 · `scripts/verify-popup-parity.cjs`, `scripts/build-ui-guide-default-deck.py`, `docs/design/61_popup_layout_guide/공통 팝업 UI 가이드 · WEB과 WPF (화면 기본값).pptx`.
- 검증 · OOXML 검증 통과, LibreOffice 렌더링으로 11장 겹침·넘침 확인(설문·OX 버튼 치수 겹침 발견 후 제외). 예시판 파일은 변경 없음.
- 상태 · 커밋·원격 반영.
- 보완(사용자용 용어): 화면 기본값 판은 개발자용이 아닌 사용자용 가이드라 슬라이드 글자에서 개발 용어(폐쇄망·ADAPTIVE·POPUP_DEFAULTS·공통코드 0101·WEB/WPF·CSS px/DIP/96 DPI·min()/max() 수식·글자 굵기 600)를 쉬운 말로 바꾸고(예: 관리자 미리보기 / 실제 팝업, 설정한 최대 크기와 화면의 90% 중 작은 값), 슬라이드 노트(개발 문서 경로)를 비움. 캡처 헤더 제목도 비교용 이름(TEXT 비교 등) 대신 공지사항·이미지 공지·영상 공지·설문조사·OX 퀴즈·영상 퀴즈로(PPT 캡처 모드 공통). 생성 스크립트에 반영해 다시 만들어도 같음. 예시판은 개발자 기준 파일이라 그대로 둠. 용어 검사(정규식) 0건, OOXML 검증 통과, LibreOffice 렌더링 확인.
- 보완(버튼 고정 크기): 관리자 화면(공통 컴포넌트·IS063 샘플)에 버튼 글자·푸터 글자 크기 입력이 없어(푸터 글자 입력은 미반입 RgstPop 프로토타입에만 있음) 버튼 크기는 고정값 하나. 화면 기본값 판 9장 표 머리글을 「최소 너비 × 높이」→「너비 × 높이」, 나중에 보기 행을 실측 121 × 34로, 아래 참고에 「창 크기와 상관없이 항상 같음 · 설문 보조 닫기 118 × 34」 추가. 생성 스크립트에 반영. 예시판(개발 기준 최소 너비)은 그대로. OOXML 검증 통과, 9장 렌더링 확인.
- 보완(공통코드 표): 화면 기본값 판 마지막(12장)에 「팝업 기본값 공통코드 (0101)」 표 추가 — 기본값 11건·입력 범위 13건(코드·값·설명), 아래 참고 「코드 관리 화면에서 값만 바꾸면 적용 · 이미 만든 팝업은 바뀌지 않음 · 범위 밖·숫자 아닌 값은 무시」. 값은 생성 스크립트가 db/oracle/27_popup_default_code_closednet_oracle.sql에서 읽음(24건 검사). OOXML 검증 통과, 12장 렌더링 확인. 후속: 입력 범위 표는 관리자 화면(IS063 샘플)에 입력 칸이 있는 SIZEMIN(창 크기 입력 하한)만 남김 — 나머지 12건은 코드를 읽지만 입력 칸이 미반입 RgstPop에만 있음.

## 2026-11-25-15 — dev: 61_공통팝업UI가이드PPT_추가

- 이유 · 레이아웃 가이드(61) 내용을 발표·공유용 슬라이드(11장)로 정리한 파일을 저장소에 추가하면서 점검에서 확인한 차이 반영: 4장 IMAGE가 설명 있는 옛 캡처, 6장 설문이 주관식 손잡이가 보이는 옛 캡처, 9장 제출 행 좌우 여백·반지름 빈칸, 장마다 캡처 축척이 달라(1인치당 76~150px) 헤더·버튼·로고 크기가 장마다 다르게 보임.
- 변경 · `docs/design/61_popup_layout_guide/공통 팝업 UI 가이드 · WEB과 WPF.pptx`: 1~8장 캡처를 최신 웹 캡처(설명 없는 IMAGE, 손잡이 없는 주관식)로 교체하고 헤더 로고를 헤더색으로 가림. 1~8장 축척을 1인치당 160px로 통일(원본 해상도, 왼쪽 영역 가운데 정렬)하고 표시 상자를 같은 비율로 재배치. 1장 로고 항목·상자 삭제와 항목 간격 정리, 4장 설명 영역 상자 삭제·이미지 칸 상자를 새 위치(x 28~563, y 109~423)로, 9장 제출 행 24 / 11 추가.
- 주요 파일 · `docs/design/61_popup_layout_guide/공통 팝업 UI 가이드 · WEB과 WPF.pptx`.
- 검증 · OOXML 검증(원본 기준) 통과, 슬라이드 밖 도형 0, 슬라이드 글자 추출로 수치 확인(가이드·코드와 일치), 각 장 표시 상자를 이미지 위에 다시 그려 위치 일치 확인, 9장 버튼 모형 색이 실측(buttons.md)과 같음. PowerPoint 자동화·LibreOffice가 없어 슬라이드 전체 렌더링은 미실행.
- 상태 · 커밋·원격 반영.
- 보완(같은 창 크기 재캡처): 팝업 크기가 유형마다 달라(창 560×750~720×900) 장마다 모양이 들쭉날쭉해 1~8장 캡처를 같은 창 720×900(흰 판 672×852)으로 다시 만듦(좁은 창 3장은 주제상 360×480 유지). `verify-popup-parity.cjs`에 PPT 캡처 모드(`PARITY_DECK=1`) 추가 — 같은 크기로 그리고 헤더 로고는 그리기 단계에서 숨기며(이전 덧칠 대체), 표시 상자용 요소 위치(`deck/deck.json`)를 함께 잼. 표시 상자는 잰 위치로 다시 놓고 2장 예시 창 글자를 720 × 900으로, TEXT 헤더 제목을 'TEXT 비교'로. 검증: OOXML 검증 통과, LibreOffice(E:\Apps\LibreOffice, 이번에 설치)로 11장 렌더링해 겹침·넘침 없음 확인. PowerPoint 자동화(COM)는 E_NOINTERFACE로 사용 불가.
- 보완(배경·그림자): 흰 판만 잘라 넣어 그림자 여백이 잘리고 흰 슬라이드에서 팝업 경계가 보이지 않아, PPT 캡처 모드가 기본 배경 어둡기(검정 0.45를 흰 바탕에 겹친 #8C8C8C) 위에 창(그림자 여백 24 포함)과 둘레 24를 함께 찍도록 변경(768×948, 좁은 창 408×528, 흰 판 위치 48,48을 deck.json plateOffset으로 기록). 1~8장 그림 교체·축척 1인치당 180px·표시 상자 이동. LibreOffice 렌더링으로 그림자·둥근 모서리·표시 상자 위치 확인.
- 보완(배경 통일): 슬라이드와 캡처 사이 경계가 보이지 않도록 11장 모두 슬라이드 배경을 #E5E7EB로, PPT 캡처 모드 배경도 #E5E7EB로 바꿈(완료 팝업 그림 AlertCapture 배경과 같은 색). 9장은 비활성 확인(#E5E7EB)이 배경에 묻히지 않게 버튼 표 뒤에 흰 판(실제 버튼이 놓이는 흰 푸터와 같음). 10·11장 완료 팝업 그림을 아래 흰 여백이 붙은 잘린 그림에서 원본 캡처(ALERT-*.png)로 바꾸고 높이를 비율대로. LibreOffice 렌더링으로 11장 확인.
- 보완(치수선): 1~8장·10장의 색 테두리 상자와 오른쪽 이름/값 글자를 없애고, 양쪽 화살표 치수선과 숫자(헤더·푸터·영상·문항 영역 등 큰 영역은 이름 포함, 빨강 #DC2626 한 색)로 표시. 좌표는 캡처 실측(deck.json·alerts.json)에서 계산하고 세로 치수는 가능한 한 팝업 오른쪽 바깥에 모음. 치수로 나타낼 수 없는 규칙(말줄임·줄바꿈·원본 100% 이하·30% 규칙 등)만 오른쪽 참고 글로 남김. PowerPoint에서 고칠 수 있는 도형(연결선·글상자)으로 넣음. OOXML 검증 통과, LibreOffice 렌더링으로 겹침 확인(3장 좌우 28은 본문 아래 빈 곳으로 옮김).

## 2026-11-25-14 — dev: 61_레이아웃가이드버튼표·IMAGE기준·영상모서리_수정

- 이유 · 요구사항 반영·정합성 보완. 레이아웃 가이드(61)의 IMAGE 그림이 설명 있는 버전이었고, 버튼별 크기·상태(활성·비활성) 표가 없었으며, VIDEO+QUIZ 나란히 그림의 WPF 쪽 모서리가 직각으로 캡처됨. 점검 중 그림 아래 최소·최대 칸 글자(그림 생성기 `layoutLimits`)가 5a46b9d 이전 정책(IMAGE 설정 maximum 미사용·RATIO 100%·웹 주관식 96~180)으로 남아 문서 그림이 옛 문구로 나가던 것도 확인.
- 변경 ·
  - `verify-popup-parity.cjs`: IMAGE 세트를 설명 없는 기본형으로. 버튼 세트 3개(바로가기·나중에 보기, 제출 활성, 시청 전 확인 비활성 — WPF 전용) 추가, WPF `footerAction`을 데이터에서 받게 함. 웹·WPF 푸터 버튼 크기·비활성·배경/글자색 측정, 같은 글자 버튼 크기 차이 1 이하·높이 34 판정, `buttons.md` 생성. `layoutLimits` 문구를 공통 정책(설정 maximum과 화면 90%, RATIO 포함 / 주관식 96~180 자동)으로 정정.
  - `PopupParityCapture`: 영상 창(불투명) 캡처에 실제 화면의 모서리 창(`OpaqueWindowCorners`)이 빠져 직각으로 나오던 것을 같은 반지름(XAML `PopupBodyBorder`, 6)으로 잘라 맞춤. 버튼 측정에 활성 여부·템플릿 배경색·글자색 추가.
  - `61_POPUP_LAYOUT_GUIDE.md`: 「버튼 크기·상태」 절(확인·바로가기·나중에 보기·제출 활성/비활성·완료 팝업 버튼의 W×H·색·모양·웹/WPF 근거, 마우스·초점 색, 전체 실측 `61_popup_layout_guide/buttons.md`), IMAGE 절 설명 없는 기준·번호표, 다시 만들기·한계(영상 창 모서리 처리) 보완. 유형별 그림 7종·나란히 그림 재생성.
  - `verify-popup-guide-registry`: 그림 생성기 파일도 옛 정책 문구 검사 대상에 넣고 공통 최대 규칙 문장을 확인.
- 주요 파일 · `scripts/verify-popup-parity.cjs`, `scripts/PopupParityCapture/Program.cs`, `scripts/verify-popup-guide-registry.cjs`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_popup_layout_guide/*.png`·`buttons.md`.
- 검증 · `verify-popup-parity` 149(버튼 15행 웹=WPF 크기·색, 차이는 시청 전 확인 비활성 1건 — 웹 미리보기는 잠금 미시연), WPF 영상 창 캡처 모서리 픽셀 투명 확인, `verify-popup-guide-registry` 643, 생성 번호표와 문서 표 대조 일치. 제품 코드 변경 없음.
- 상태 · 커밋·원격 반영. 20261125 반입본에는 없음.

## 2026-11-25-13 — dev: 61_주관식칸높이자동_수정

- 이유 · 정합성 보완. 설문·퀴즈 주관식 칸이 웹 미리보기에서만 96 고정 + 끌어서 180까지 늘이는 손잡이(`resize: vertical`)가 있었고, WPF는 손잡이 없이 내용에 맞춰 96~180으로 커져 동작이 달랐음. 높이 값도 웹(SurveyPreview)·WPF(코드 96, 스타일 V1·V2의 MaxHeight 180) 여러 곳에 흩어져 있었음.
- 변경 ·
  - 웹: `SurveyPreview`의 주관식 칸을 `SurveyTextAnswer`로 분리. 손잡이 없이 글자·글자 크기·칸 너비가 바뀔 때 scrollHeight로 높이를 재서 96~180 사이로 맞추고 넘치면 칸 안 스크롤. 높이 값은 `popupLayout.ts` `POPUP_LAYOUT.textAnswer`(96·180) 한 곳.
  - WPF: `SurveyPopupView.TextAnswerMinHeight`(96)·`TextAnswerMaxHeight`(180) 상수로 TextBox에 지정, `SurveyStyles.V1·V2`의 `MaxHeight 180` 세터 삭제(동작 동일).
  - 가이드: 레이아웃 표 SURVEY·QUIZ 행을 상수에서 표시, 공지 1건(컴포넌트 탭). 문서: 61 레이아웃 가이드(유형 표·확인 기준·유형별 3곳), UI 기본값 사양, `WPF_POPUP_ALL_SPEC.md` 설문 절.
  - 하네스: `verify-completion-ux-43`에 빈 칸 96·손잡이 없음 → 4줄 96~180 → 12줄 180·스크롤 → 지우면 96 검사(이전 코드로 실패 재현). `verify-popup-guide-registry`에 웹·WPF 값 일치, WPF TextBox 상수 사용, 스타일 자체 높이 금지, 웹 손잡이·96/180 직접 기재 금지, 옛 문구 금지 검사.
  - 로컬 `Popup.BehaviorTests`(Git 제외)의 `CheckImageSizing23`이 5a46b9d 이전 정책(IMAGE는 설정 최대 무시·화면 90%)을 검사해 실패하던 것을 새 정책(설정 최대와 화면 90% 중 작은 값)으로 고침. 5a46b9d 때 이 테스트를 실행하지 않아 남아 있었음.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/SurveyPreview.tsx`·`popupLayout.ts`·`guide/guideData.ts`·`guide/guideNotices.ts`, `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs`·`SurveyDesigns/SurveyStyles.V1·V2.xaml`, `scripts/verify-completion-ux-43.cjs`, `scripts/verify-popup-guide-registry.cjs`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`.
- 검증 · `verify-completion-ux-43` 86, `verify-popup-guide-registry` 629, `verify-popup-guide-render` 34, `verify-popup-parity` 101, `verify-survey-rich-text-55` 81, `verify-popup-preview-61` 309, WPF 빌드 오류 0·`PopupWindowTests` 689·로컬 `BehaviorTests` 1644, `tsc --noEmit`·변경 파일 eslint 오류 0.
- 미실행 · 관리자·WPF 실화면 입력(한글 IME 줄바꿈 포함), 폐쇄망.
- 상태 · 커밋·원격 반영. 20261125 반입본에는 없음.

## 2026-11-25-12 — dev: 61_완료팝업UI가이드_추가

- 이유 · 정합성 보완. 레이아웃 가이드(61)에 유형별 팝업만 있고 완료·안내 팝업(WPF `PopupAlert`) 구조·수치·종류별 문구가 없었음.
- 변경 · `61_POPUP_LAYOUT_GUIDE.md`에 「완료·안내 팝업」 절(구조 그림, 창 478·흰 판 430·여백 30·제목 25/700·본문 15/400 줄 24·버튼 118×44 표, 종류 8가지 그림과 제목 표시·버튼·닫은 뒤 동작 표, 문구 변경 시 함께 고칠 파일), 범위·다시 만들기·알려진 차이(웹은 결과 창 없이 안내 문구) 보완. `PopupParityCapture --alerts`(신규 `AlertCapture.cs`): 실제 호출과 같은 값(퀴즈 결과는 `QuizResultNotice.Build`, 설문 완료 상수)으로 `PopupAlert.CreateDialog`를 96 DPI로 그려 종류별 PNG·모음·구조 그림·`alerts.json`을 남김. `verify-popup-parity.cjs`가 함께 실행하고 수치를 판정.
- 주요 파일 · `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_popup_layout_guide/ALERT-ANATOMY.png`·`ALERTS.sheet.png`, `scripts/PopupParityCapture/AlertCapture.cs`·`Program.cs`, `scripts/verify-popup-parity.cjs`.
- 검증 · `verify-popup-parity` 101(완료 팝업 41 추가: 8종 창 478·흰 판 430·여백 24, 제목 25/700, 본문 15/400·줄 24·너비 370, 버튼 ≥118×44·14/600·오른쪽 정렬, 본문→버튼 26·버튼→아래 30), `verify-popup-guide-registry` 609. WPF 코드 변경 없음.
- 상태 · 커밋·원격 반영. 20261125 반입본에는 없음.

## 2026-11-25-11 — docs: 20261125 반입본 생성

- 이유 · 반입 준비. 직전 반입본 20261124(1eca966) 이후 변경(TODO68 창 최소·최대 공통·이미지 맞춤·숫자 입력·기본값 0101, TODO28 글꼴 ID 삭제·굵기별 서체, TODO60·61 영상 창, 가이드·문서 정정)과 폐쇄망 0101 등록 쿼리를 전달. 0101 그룹이 비어 있음을 폐쇄망에서 확인.
- 변경 ·
  - 변경 요약 `.offline-cache/notes-20261125.md`(20261124 반입 결과 대기 안내, 0101 실행·확인 쿼리, 글꼴 ID 삭제에 따른 DB 26 실행 조건과 서버 미반입 영향, Modern 700 Win32Family 확인 요청).
  - 히스토리 번들 `bash scripts/export-git-history-bundle.sh -d 20261125`: 20261124 번들에서 연속(main 5701e97 → ad1d5c1, 31개 추가), 민감값·제외 경로·트리 차이 점검 0.
  - 옵션 `-Date 20261125 -NotesFile .offline-cache/notes-20261125.md -GitHistoryDir .offline-cache/git-history-20261125 -DbFiles db/oracle/27_popup_default_code_closednet_oracle.sql,db/oracle/26_rich_font_id_to_name_oracle.sql -VerifyBuild`(서버 제외). 직전 반입본은 README-IMPORT에서 자동으로 20261124(1eca966). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 60·M 22·D 3(baseline f66e8ed 누적, RgstPop·전역 CSS 재현본 제외), WPF 소스 100, 문서 209 + DB 스크립트 2 + CI 이미지 2, 히스토리 번들 5. npm 변경 없음(5-npm-ckeditor 미포함).
- 검증 · 오프라인 운영 빌드, 폴더형 publish·단일 EXE(91,833,166 Byte). TAR 4개 SHA256 OK, TGZ SHA256 `d760d86b7d782ec0b83e4f7aed2b7ff915300119d5d55f09691eeb16926d711e` 일치(25,284,763 Byte). 목록에 서버·RgstPop·`globalStyle.ts`·`_app.tsx`·MockSso·Popup.slnx·EXE·PDB 0건. DB 26·27 closednet·`popupDefaults.ts`·`PopupNumberField.tsx`·`IS063M02Sample.tsx` 포함. 반입 scene-router에 RgstPop 참조 0건, IS063 라우트의 `api.clCode.search` 연결 포함. README-IMPORT 기준 커밋 2a97149·직전 20261124(1eca966).
- 미완료 · 폐쇄망 반입·적용, 폐쇄망 DB 26·27 실행 미실행.
- 상태 · 반입본 생성·검증 완료(`offline-export/20261125`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음. 후속: 같은 날 0101 SIZEMIN 통합·정수 방어·UI 가이드 PPT·Word/PDF/Excel 재생성을 넣어 20261126으로 다시 만들고 20261125 폴더·번들·요약은 삭제(2026-11-25-20). 폐쇄망 미반입 상태에서 대체.

## 2026-11-25-10 — dev: 68_공통코드0101_폐쇄망쿼리·IS063연결_추가

- 이유 · 반입 준비. 폐쇄망 0101 그룹이 비어 있음을 확인해 폐쇄망 구조(`CLOVER_CODE.SORT_SEQ`)에 맞춘 등록 쿼리가 필요하고, 폐쇄망에 반입하는 컨텐츠 등록 샘플(IS063M02)이 0101을 읽도록 연결해 실제 등록 화면 연동 예시로 전달.
- 변경 ·
  - `db/oracle/27_popup_default_code_closednet_oracle.sql`(신규): 27과 같은 24건 + `SORT_SEQ` 1~24, 그룹 행은 필수 컬럼만(code_type·code_type_nm·일시), MERGE로 없을 때만 넣음, 실행 후 확인 쿼리 주석.
  - `IS063M02Sample`: 선택 prop `searchCodes`(PopupCodeSearch). 있으면 열 때 `loadPopupDefaultCodes`로 0101 적용 후 다시 그림. 가로·세로 입력칸 `min`·placeholder를 고정 300 대신 `POPUP_INPUT_RANGES.size.min`으로(저장 검사와 같은 값, 하네스로 확인한 불일치 수정).
  - `scene-router.tsx`: `/popup-common-sample/is063m02` 라우트가 `useApi()`의 `api.clCode.search`를 `searchCodes`로 넘김. 가이드 예시 탭은 넘기지 않아 파일 기본값.
  - `export-offline-package.ps1`: `-DbFiles`(db 전체 대신 지정 스크립트만 4-docs에 넣음, 없는 파일이면 중단, README-IMPORT에 파일 목록 표시).
  - 문서: `db/oracle/README.md` 폐쇄망 실행 안내, `POPUP_FRONT_SAMPLE_HANDOVER.md` §5 실연동 표에 0101 행.
- 주요 파일 · `db/oracle/27_popup_default_code_closednet_oracle.sql`, `zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02Sample.tsx`, `zero-rule-web/main/src/scene/scene-router.tsx`, `scripts/export-offline-package.ps1`, `scripts/verify-popup-common-sample-69(.cjs, -entry.tsx)`, `db/oracle/README.md`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`.
- 검증 · `verify-popup-common-sample-69` 72(신규: 코드 SIZEMIN 320이 입력 하한에 반영 — 수정 전 300으로 실패 재현, 코드 MAXW 900·MAXH 700에서 이미지 맞춤 300×698로 파일 기본값 300×898보다 작게 제한·안내 = 입력), `verify-popup-guide-registry` 609, `verify-popup-guide-render` 34, `verify-rgstpop-quiz-rule` 52, `tsc --noEmit`·변경 파일 eslint 오류 0, 반입 스크립트 PowerShell 구문 분석 오류 0.
- 미실행 · 폐쇄망 쿼리 실행(폐쇄망 `CLOVER_CODE_TYPE` 필수 컬럼은 미확인), 관리자 실화면, `-DbFiles` 반입본 생성.
- 상태 · 커밋·원격 반영.

## 2026-11-25-09 — dev: 68_가이드정책문구하네스검사_추가

- 이유 · 정책 변경 뒤 가이드·레이아웃 문서·이식 가이드에 옛 정책 문구가 남는 누락이 반복되어 하네스로 차단. 점검 중 61 레이아웃 가이드 IMAGE 절의 "설정 maximum 미사용"·"브라우저 90%" 문구가 추가로 남은 것을 확인.
- 변경 · `guideData.ts` 레이아웃 표의 화면 상한을 `POPUP_SCREEN_SAFE_AREA_RATIO`에서 만든 `SAFE`로 표시(숫자 직접 기재 제거). `verify-popup-guide-registry`에 6) 정책 문구 검사 추가: 웹·WPF 창 하한(300)·화면 상한(0.90) 상수 일치, 레이아웃 표 창·미리보기 행의 %·300 직접 기재 금지와 FIXED·RATIO·AUTO·IMAGE 공통 최대 규칙, 가이드·61 문서·이식 가이드의 옛 정책 문구 금지, 61 문서 유형별 창·웹 미리보기 줄과 창 모드 표의 규칙 문장, 공통 폴더 루트 파일이 모두 이식 가이드 파일 표에 있는지. 61 문서 IMAGE 절 정정, 이식 가이드에 누락 파일 6개(`popupPreviewFallback.ts`·`PopupQuizRuleFields.tsx`·`popupQuizRule.ts`·`popupQuestionCodes.ts`·`popupQuizResultNotice.ts`·`popupByteLimit.ts`) 추가.
- 주요 파일 · `scripts/verify-popup-guide-registry.cjs`, `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 검증 · `verify-popup-guide-registry` 609(523 → 609), `verify-popup-guide-render` 34, `tsc --noEmit`·`guideData.ts` eslint 오류 0. 변조 확인: 표 IMAGE 행 "화면의 90%" 직접 기재, 61 문서 옛 문구, WPF 상한 0.95 각각 실패로 검출 후 원복. 코드 동작 변경 없음.
- 상태 · 커밋·원격 반영.

## 2026-11-25-08 — dev: 68_가이드창최대정책문구_수정

- 이유 · 창 최소·최대 공통 적용(5a46b9d)·공통코드 0101(9e063ba) 이후 가이드 점검에서 예전 정책 문구가 남은 곳 확인: 가이드 레이아웃 표 RATIO "화면의 100%", IMAGE "입력한 최대값 대신 화면 90%", 61 레이아웃 가이드 창 모드 표의 비IMAGE/IMAGE 구분, 이식 가이드의 하한 설명.
- 변경 · `guideData.ts` LAYOUT_LIMITS RATIO·IMAGE 행을 "입력한 최대값과 화면의 90% 중 작은 값"으로, `withPreviewFallback`·`createDefaultPopup` 설명에 POPUP_DEFAULTS·공통코드 0101 반영, P1 새 팝업 만들기 단계에 `loadPopupDefaultCodes` 추가. `guideNotices.ts` 11-24 이미지 맞춤 공지 action에 cappedByMaximum 시 가로 반영 보완. `docs/design/61_POPUP_LAYOUT_GUIDE.md` 창 모드 표·IMAGE 행을 공통 규칙으로 정리. `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`에 `popupDefaults.ts`·`PopupNumberField.tsx` 행 추가, adaptiveWindowForImage·하한 설명 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts`, `guideNotices.ts`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 검증 · `verify-popup-guide-registry` 523, `verify-popup-guide-render` 34 통과. 코드 동작 변경 없음.
- 상태 · 커밋·원격 반영.

## 2026-11-25-07 — dev: 68_팝업기본값공통코드0101_추가

- 이유 · 화면 기본값(popupDefaults.ts)과 입력 허용 범위를 배포 없이 코드 관리 화면에서 바꿀 수 있게 폐쇄망 공통코드 구조(CLOVER_CODE: CODE_TYPE·CODE·CODE_NM·DTL_EXPL, 폐쇄망은 SORT_SEQ 추가)를 확인하고 그룹 0101로 연결.
- 변경 · `popupDefaults.ts`에 `POPUP_CONTRACT_RANGES`(서버·WPF 계약 범위: 창 300 이상, 비율 0.1~1, 글자 10~40, 어둡기·음량·완료 비율 0~1, 숨김 1~3650), `POPUP_INPUT_RANGES`(화면 입력 범위), `applyPopupDefaultCodes`·`loadPopupDefaultCodes`(코드 0101 → 기본값·범위, 계약 범위 안에서만 좁힘, 숫자 아님·범위 밖·최소 > 최대·알 수 없는 코드 무시, 매번 파일 값에서 재시작) 추가. `PREVIEW_FALLBACK`은 getter로 바꿔 코드 적용 후 값을 읽음, 동영상+퀴즈 완료 비율도 쓸 때 읽음. RgstPop 등록 화면이 열릴 때 0101을 조회하고(고치지 않은 신규 폼은 반영 값으로 다시 생성), 글자 크기·비율·배경 어둡기·음량·완료 비율·숨김 일수·창 최소/최대 입력 min/max와 저장 전 검사를 입력 범위로 변경(비율·어둡기·음량 저장 검사 추가). IS063M02 샘플 크기 하한도 입력 범위 사용. DB `27_popup_default_code_oracle.sql`(그룹 0101 + 코드 24건, 없을 때만). 가이드 함수 목록·공지, db README, 68·책임분리 설계 문서 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/popupDefaults.ts`, `popupPreviewFallback.ts`, `PopupPreview.tsx`, `sample/IS063M02Sample.tsx`, `guide/guideData.ts`·`guideNotices.ts`, `RgstPop/PopupEditorDialog.tsx`, `db/oracle/27_popup_default_code_oracle.sql`, `db/oracle/README.md`, `scripts/verify-rgstpop-quiz-rule(.cjs, -entry.tsx)`, `docs/design/68_*`, `docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md`.
- 검증 · 원격 개발 DB에 27 실행(그룹 1·코드 24 병합, 기존 0101 없음). `verify-rgstpop-quiz-rule` 52(신규: 코드 반영·넓히는 범위/숫자 아님/알 수 없는 코드/좁힌 범위 밖 기본값 무시, 재적용 시 파일 값 재시작·최소 > 최대 되돌림, 코드 없음 = 파일 값, 신규 폼이 0101 값(최대 너비 1000)으로 열림, 숨김 일수 입력 상한 365로 좁힘). `verify-popup-transform-64` 79, `verify-popup-preview-61` 309, `verify-image-preview` 49, `verify-popup-common-sample-69` 70, `verify-survey-rich-text-55` 81, `verify-rich-text-49` 116, `verify-popup-guide-registry` 523, `verify-popup-guide-render` 34, `tsc --noEmit`·변경 파일 eslint 오류 0.
- 상태 · 커밋·원격 반영. 폐쇄망 0101 그룹 확인·입력 미실행. 서버·WPF는 0101을 읽지 않음(화면 정책 전용).

## 2026-11-25-06 — dev: 68_화면기본값단일파일_추가

- 이유 · 창 크기·최소·최대·비율 등 웹 기본값이 `createDefaultPopup`·`PREVIEW_FALLBACK`·`previewDialogSize`·`changePopupType`·`PopupPreview`·`previewOverlay`에 같은 숫자로 흩어져 있어 정책 출처가 불명확(주석에 `createDefaultPopup`을 출처로 잘못 적음). 웹 기본값을 한 파일로 모으고, 나중에 서버(공통코드)가 정할 때 그 파일만 교체하도록 준비.
- 변경 · `PopupcommonComponent/popupDefaults.ts`(`POPUP_DEFAULTS`: window 560×420·0.7/0.75·최소 300·최대 1200×900, chrome 헤더·닫기·푸터 표시, overlay 사용·0.45, video 음량 0.7·동영상+퀴즈 완료 0.8) 추가·index export. 위 6곳이 이 값을 읽도록 변경(값 변경 없음). `popupMaximumSize` 주석·68 설계 문서·책임분리 문서의 출처 표기 정정. 가이드 함수 목록에 추가.
- 주요 파일 · `popupDefaults.ts`(신규), `popupEditorTransform.ts`, `popupPreviewFallback.ts`, `popupPreviewDialogLayout.ts`, `PopupPreview.tsx`, `popupCommon.ts`, `index.ts`, `guide/guideData.ts`, `docs/design/68_*`, `docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md`.
- 검증 · `tsc --noEmit`·변경 파일 eslint 오류 0, `verify-popup-transform-64` 79(createDefaultPopup 결과 기존과 동일), `verify-popup-preview-61` 309, `verify-image-preview` 49, `verify-popup-common-sample-69` 70, `verify-rgstpop-quiz-rule` 47, `verify-popup-guide-registry` 503, `verify-popup-guide-render` 34. 서버·WPF 기본값은 변경 없음(같은 값 유지).
- 상태 · 커밋·원격 반영. 서버 공통코드 연동은 미착수(`[실연동]` 표시).

## 2026-11-25-05 — dev: 68_숫자입력지우기·이미지자동높이최대_수정

- 이유 · 등록 화면(RgstPop) 숫자 입력에서 마지막 자리가 지워지지 않는 불편과, 5a46b9d 이후 이미지 세로 자동 경로가 설정 최대에 걸린 세로형 이미지에서 입력 너비를 유지해 안내·저장 너비가 버튼 경로와 달라지는 문제 확인.
- 변경 · 공통 `PopupNumberField`(입력 중 글자 보관, 빈 칸 처리 commit/onBlur/keep) 추가. RgstPop 표시 우선순위·너비/높이 비율·기본 음량·배경 어둡기·이미지 너비/높이, 공통 퀴즈 통과 기준 개수, IS063M02 샘플 가로/세로에 적용(빈 칸 → 0 표시와 세로 자동의 즉시 재입력 방지). 세로 자동 effect가 `cappedByMaximum`이면 너비도 결과 값으로 넣고, 의존성에 입력 너비를 넣어 이미 최대에 걸린 상태에서 너비만 바꿔도 다시 맞춤(RgstPop·IS063M02). 최대 안내는 원본 기준 결과(여백 없는 가장 큰 크기)로 표시해 자동 적용 뒤에도 유지. `adaptiveWindowForImage` 결과 창 가로를 최소 크기 이상으로 보정(이전 280처럼 300 미만 가능). 가이드 컴포넌트·공지·실행기 안내 추가.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/PopupNumberField.tsx`(신규), `PopupQuizRuleFields.tsx`, `imagePreviewLayout.ts`, `index.ts`, `sample/IS063M02Sample.tsx`, `guide/guideData.ts`·`guideNotices.ts`·`guideRunners.tsx`, `RgstPop/PopupEditorDialog.tsx`, `scripts/verify-rgstpop-quiz-rule.cjs`, `scripts/verify-popup-common-sample-69.cjs`, `scripts/verify-popup-preview-61.cjs`.
- 검증 · `verify-rgstpop-quiz-rule` 47(신규: 자동 체크 경로 두 축 축소·안내=입력=저장, 최대 상태에서 너비 재입력 재맞춤, 너비 마지막 자리 삭제·blur 후 재맞춤, 버튼 경로 같은 값·저장, 표시 우선순위 빈 칸), `verify-popup-common-sample-69` 70(IS063M02 같은 시나리오, 의존성 누락 수정 전 실패 재현), `verify-popup-preview-61` 309, `verify-image-preview` 49, `verify-survey-rich-text-55` 81, `verify-popup-guide-registry` 492, `verify-popup-guide-render` 34, `tsc --noEmit`·변경 파일 eslint 오류 0. 미실행: 관리자 실화면 키보드 입력(헤드리스 입력 이벤트로 대체), 폐쇄망 반입.
- 상태 · 커밋·원격 반영.

## 2026-11-25-04 — dev: 68_창최소최대공통적용_수정

- 이유 · 창 최소·최대(최상위 `minimumWidth/Height`·`maximumWidth/Height`)가 IMAGE에서만 최대값을 쓰지 않아(2026-10-06 예외) 최상위 공통 옵션의 의미가 유형마다 달랐다. 최소·최대·비율은 관리자 화면 정책값으로 두고, 에이전트는 화면 밖 출력만 막는 보호선(하한 300·상한 작업 영역 90%)으로 역할을 정리.
- 변경 · WPF `PopupWindow`: IMAGE 분기를 없애 모든 유형·FIXED/RATIO/AUTO에서 min(설정 최대, 작업 영역 90%)·max(설정 최소, 300) 적용, RATIO 상한 100% → 90%(FULLSCREEN 제외). Demo 옵션 화면에 IMAGE 최대 입력·최소 ≤ 최대 검사 복원. 서버 `validateAdminPopup`의 IMAGE 최대 ≥ 최소 예외 삭제. 웹: `popupMaximumSize`·`popupWindowBounds` 추가(popupCommon.ts), 실제 크기 모달(`previewDialogSize`)·FIT_TO_IMAGE 권장 크기(`fitToImageLayout`)·ADAPTIVE 창 보정(`PopupPreview`)을 같은 규칙으로 계산. `adaptiveWindowForImage`는 결과가 설정 최대를 넘으면 띠가 생기지 않게 가로·세로를 함께 줄이고 `cappedByMaximum` 반환. 등록 화면(RgstPop)은 IMAGE에도 최대 입력·최소 ≤ 최대 검사, 창 우선 너비·높이 ≤ 최대 검사, 안내 문구 갱신. 공통 샘플(IS063M02)은 최대 초과 저장 차단·자동 높이 축소 안내. 가이드 공지·함수 목록, 인터페이스 계약·ALL·AGENT 사양·옵션 가이드·61·68 설계·대조 문서·WPF README 갱신.
- 주요 파일 · `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs`, `DemoOptionsWindow(.Fields).cs`, `zero-rule-server/.../PopupService.java`, `PopupAdminQuestionsTest.java`, `zero-rule-web/.../PopupcommonComponent/popupCommon.ts`, `imagePreviewLayout.ts`, `popupPreviewDialogLayout.ts`, `PopupPreview.tsx`, `sample/IS063M02Sample.tsx`, `guide/guideData.ts`, `guide/guideNotices.ts`, `RgstPop/PopupEditorDialog.tsx`, `scripts/PopupWindowTests/Program.cs`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-image-preview(.cjs, -entry.tsx)`, `docs/interfaces/WPF/*`, `docs/design/61_*`·`68_*`, `docs/POPUP_OPTION_GUIDE.md`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`.
- 검증 · WPF `PopupWindowTests` 689(신규: RATIO 1.0 → 90%, IMAGE 설정 최대 500×450 적용, 설정 최대가 크면 90%), `ApiDemoTests` 150, 서버 `:service:core:test` 203건 중 194 통과·9 skip·실패 0(IMAGE 최소 > 최대 거부로 테스트 변경), 웹 `tsc --noEmit` 통과·변경 파일 eslint 오류 0, `verify-popup-preview-61` 309(신규: IMAGE 설정 최대 900·2000일 때 900·936, RATIO 90%, 세로 이미지 자동 높이가 최대를 넘으면 양축 축소), `verify-image-preview` 49, `verify-popup-common-sample-69` 63, `verify-popup-guide-registry` 486, `verify-popup-guide-render` 34. 미실행: 관리자 실화면, WPF 실화면(다중 모니터·DPI), 인터페이스 Word·PDF·Excel 재생성, 폐쇄망 반영.
- 영향 · 원본이 1200×900보다 큰 이미지는 기본 설정에서 그 크기 이하로 표시된다. 크게 보이려면 등록 화면에서 최대값을 올린다. 화면 비율 0.95·1.0 팝업은 작업 영역 90%로 표시된다.
- 상태 · 커밋·원격 반영.

## 2026-11-25-03 — dev: 28_폐쇄망글꼴확인문서_추가

- 이유 · TODO28 폐쇄망 전역 CSS·Youandi 글꼴 캡처 기록을 GitHub 이슈 대신 저장소 문서로 관리.
- 변경 · GitHub 이슈 #1 본문을 `docs/design/20261125_폐쇄망_전역CSS_Youandi글꼴_확인.md`로 옮김(본문 원문 유지, 링크만 상대 경로, 처리 현황 머리말 추가). TODO28 문서·반입 당일 이슈 문서·재현본 `globalStyle.ts` 주석의 이슈 참조를 새 문서로 변경, `docs/design/README.md` P400 목차에 추가.
- 주요 파일 · `docs/design/20261125_폐쇄망_전역CSS_Youandi글꼴_확인.md`, `docs/design/28_TEXT_FONT_EDITING_TODO.md`, `docs/design/20261030_폐쇄망_FRONT_반입_당일_이슈_정리.md`, `docs/design/README.md`, `zero-rule-web/main/styles/globalStyle.ts`(주석만).
- 검증 · 문서 링크 대상 파일 존재 확인. 코드 동작 변경 없음.
- 상태 · 커밋·원격 반영. GitHub 이슈 #1 삭제는 저장소 관리자 권한 작업이라 별도 처리.
- 후속(Modern 사용 조건 변경) · 6f8126c의 "Modern 미사용" 결정을 "한 글꼴 안에서 Text 또는 Head 계열 하나로 맞추는 조건으로 `faces` 등록해 사용 가능"으로 변경. 전역 별칭(`css`) 등록은 400 부재로 계속 제외, 계열 혼합(일반 Text·굵게 HeadBold)은 WPF가 한 패밀리만 받아 제외. 폐쇄망에서 각 패밀리 700 서체(`Win32Family`) 확인 대기. TODO28 판단표·확인 문서 갱신, 코드 변경 없음(`dev: 28_Modern글꼴사용조건_수정`).

## 2026-11-25-02 — dev: 28_폐쇄망전역CSS재현본_수정

- 이유 · 폐쇄망 캡처(GitHub 이슈 #1)로 전역 CSS(`globalStyle.ts`)·`_app.tsx` 적용 방식과 Youandi 글꼴의 WPF 패밀리 구성이 확인되어, 로컬 재현본을 맞추고 팝업 공통 컴포넌트 영향과 글꼴 등록값을 판단할 필요.
- 변경 · 재현본 `globalStyle.ts`에 NewKr 700·800, `body` 글꼴 YouandiNewKr·굵기 700·크기 12px, `.ck-content` 기울임·굵기 규칙 추가. `_app.tsx`를 원본과 같이 페이지 뒤 Emotion `<Global>`로 변경(두 파일 반입 제외 유지). 재현본 상태에서 VIDEO 설명 미리보기가 body 굵기 700·글꼴을 이어받아 일반 글자도 굵게 보이고, SURVEY·QUIZ 선택지가 body 글꼴을 이어받는 문제를 발견해 `PopupPreview.tsx`(VIDEO 설명: 테마 본문 글꼴·굵기 400)·`SurveyPreview.tsx`(선택지: 테마 본문 글꼴) 수정. 하네스에 전역 CSS 전후 비교·편집기 표시 검사 추가, 실행 중 웹 검사 기대값 갱신. TODO28 문서의 400 = Light 가정 정정(실제 300 Light·400 Regular·700 Bold)과 판단 기록: NewKr Text는 한 패밀리에 400·700이 있어 `{ family: 'YouandiNewKr Text', css: 'YouandiNewKr' }`로 충분(`faces`·`boldFamily` 불필요), Title은 웹 별칭이 없어 사용 시 `faces` 필요, Modern은 웹 별칭에 400이 없어 웹·WPF가 어긋나므로 팝업 서식 글꼴 목록에 넣지 않기로 결정(후속 문서 보완, `dev: 28_Modern글꼴미사용결정_수정`).
- 주요 파일 · `zero-rule-web/main/styles/globalStyle.ts`, `zero-rule-web/main/pages/_app.tsx`, `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx`, `SurveyPreview.tsx`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-rich-text-49(.cjs, -entry.tsx)`, `scripts/verify-closed-net-global-style.cjs`, `docs/design/28_TEXT_FONT_EDITING_TODO.md`, `docs/design/20261030_폐쇄망_FRONT_반입_당일_이슈_정리.md`.
- 검증 · `verify-popup-preview-61` 303(신규 비교 검사는 수정 전 VIDEO 설명 700·선택지 글꼴 차이로 실패 재현), `verify-rich-text-49` 116, `verify-survey-rich-text-55` 81, `verify-popup-common-sample-69` 63, 로컬 `next dev` 대상 `verify-closed-net-global-style` 4건 통과. `tsc --noEmit` 통과, 변경 파일 eslint 오류 0. 로컬 개발 모드에서 `@font-face` 목록이 중복 집계됨(표시 영향 없음, 원인 미확인). 미실행: 실제 Youandi 서체 렌더링(로컬 미설치), 폐쇄망 DevTools·실화면, 로그인 관리자 화면, WPF 실화면, 저장·재조회 왕복.
- 상태 · 커밋·원격 반영. 폐쇄망 실화면 확인 남음.

## 2026-11-25-01 — dev: 60_영상합성화면재그리기_수정

- 이유 · 61 레이아웃 가이드 VIDEO+QUIZ 비교 그림(bf9e8d6 커밋본)에서 WPF 영상이 플레이어 왼쪽 위에 작게 그려지고 나머지가 검게 보였고, 같은 데이터 재캡처는 정상이라 원인 확인 필요.
- 원인 · 작게 보이는 순간에도 브라우저 안 video는 플레이어 크기(614×261)·메타데이터 로드·멈춤 상태로 정상. `WebView2CompositionControl`이 로드 중 크기 변경(비율 높이 345 → 261) 전의 프레임을 유지하고, 멈춘 영상은 새 프레임이 없어 재생 전까지 남음(6초 뒤 동일). 문서 다시 그리기로는 회복되지 않고 컨트롤 크기 변경으로 회복. 이번 영상 창 크기 변경 이전(c69f693 단독 VIDEO 그림)에도 있던 간헐적 현상.
- 변경 · `VideoPopupView.CompositionRefresh.cs` 추가: `VideoWebView` 크기 변경마다 250ms 디바운스 후 너비를 1 DIP 줄였다 되돌려 합성 화면을 다시 받음(되돌리는 중 재예약 없음, 재생·시청량·비율 계산 무관), 생성자에서 연결. `PopupParityCapture`가 영상 창은 1.5초 더 기다린 뒤 영상 영역 채움(videoFill)·원래 시점 값(videoFillEarly)을 기록, `verify-popup-parity`가 videoFill ≥ 0.5 검사. `PopupWindowTests`에 다시 그리기 실행·너비 복원·반복 없음 검사. 61 가이드 VIDEO·VIDEO+QUIZ 그림 4장 재생성(정상 프레임). TODO60 후속 절·대조 문서 기록.
- 주요 파일 · `popup-frameWork/Popup/Views/Contents/VideoPopupView.CompositionRefresh.cs`, `VideoPopupView.xaml.cs`, `scripts/PopupParityCapture/Program.cs`, `scripts/verify-popup-parity.cjs`, `scripts/PopupWindowTests/Program.cs`, `docs/design/61_popup_layout_guide/PARITY-VIDEO*.png`, `docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`.
- 검증 · 비교 캡처 반복: 수정 전 12회 중 4회 고착(0.07 유지), 수정 후 22회 모두 1초 안에 회복. WPF 빌드 0/0, `PopupWindowTests` 686, 로컬 BehaviorTests 1644, `verify-popup-parity` 56(videoFill VIDEO 0.77·VIDEO+QUIZ 1.0) 통과. 미실행: Windows 실화면 재생 전 화면 확인, 폐쇄망.
- 상태 · 커밋·원격 반영.
- 후속(CPU 측정) · 측정용 실행기를 논리 CPU 2개로 제한해 VIDEO+QUIZ 수정 전·후를 단계별 36초 측정(전체 16코어 기준 tree 평균): 멈춤 0.06 → 0.07, 재생 0.82 → 0.86, 0.3초마다 폭 변경(최악) 0.66 → 0.85. 멈춤·재생은 잡음 수준, 연속 크기 변경 중에만 약 0.2%p 증가. 측정 중 `scripts/measure-popup-performance.ps1`의 `[math]::Max(0, …)`가 정수 버전으로 해석돼 1초 미만 CPU 증가분이 0으로 잘리는 결함을 발견해 수정(저장소에 이 스크립트로 기록된 수치 없음), 측정 가이드에 안내. 1회 측정·실제 저사양 PC 미측정. 커밋 `dev: 60_영상합성화면CPU측정_추가`, 원격 반영.
- 후속(검토 반영) · 단독 VIDEO 영상이 위로 49px 붙은 자동 캡처 지적 확인: 중앙 정렬 코드는 정상, 이전 크기 프레임 고착 계열로 판단(현재 빌드 20회 재현 0, 해당 캡처는 같은 WebView2 데이터 폴더를 쓰는 CPU 측정 실행과 시간 겹침). 정렬 코드 미변경. `PopupParityCapture`에 영상 위·아래 여백(videoTop/videoBottom) 기록, `verify-popup-parity`에 영상 측정값 필수·여백 대칭(±4px) 검사 추가 → 60건 통과, 수정 끈 빌드에서 실패 검출 확인. 커밋 `dev: 60_영상세로위치검사_추가`, 원격 반영.

## 2026-11-24-19 — dev: 61_영상창판크기맞춤_수정

- 이유 · VIDEO·VIDEO+QUIZ 창은 저사양 PC 부하 때문에 그림자 없는 불투명 창이라 그림자 여백 24도 없어, 같은 설정 크기에서 판이 다른 유형(창 - 48)보다 48 크게 보였다. 그림자 유무보다 크기 차이가 눈에 띄어 크기만 맞춤.
- 변경 · WPF `PopupWindow`: 기존 크기 계산을 `ApplyRequestedWindowSize`로 분리하고 `ApplyWindowSize`에서 영상 창(전체 화면 제외)의 최소·최대·크기를 사방 `VideoWindowInset` 24씩 줄임(AUTO는 최소·최대만). `ApplyPosition`은 영상 창일 때 작업 영역을 24 안쪽으로 좁혀 위치 계산. 그림자는 계속 없음. 웹: `previewShadowMargin`이 영상 창에도 24(FULLSCREEN만 0), 그림자는 새 `previewWindowShadow`/`previewHostsVideo`로 판단. 61 레이아웃 가이드(공통 창 구조 표·VIDEO 그림 4장 재생성·VIDEO+QUIZ 비교 창 720×840), UI 기본값 사양, 미리보기·WPF 대조 문서, 코드 가이드 공지 갱신.
- 주요 파일 · `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs`, `scripts/PopupWindowTests/Program.cs`, `zero-rule-web/main/src/features/PopupcommonComponent/popupPreviewDialogLayout.ts`, `PopupPreview.tsx`, `guide/guideNotices.ts`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-parity.cjs`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_popup_layout_guide/PARITY-VIDEO*.png`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`.
- 검증 · WPF 빌드 0/0, `PopupWindowTests` 신규 `CheckVideoWindowInset` 13건(FIXED 3위치·RATIO·720×900·90% 상한·최소 300 → 252·FULLSCREEN 유지, TEXT 흰 판과 화면 좌표 일치) 포함 전체 통과, 로컬 BehaviorTests 1644, 웹 `verify-popup-parity` 54(VIDEO·VIDEO+QUIZ 흰 판 웹=WPF)·`verify-popup-preview-61` 294·completion-ux-43 82·common-sample-69 63·image-preview 48·guide-render·guide-registry, `tsc --noEmit`·eslint 통과. 미실행: Windows 실화면·고DPI, 관리자 웹 실화면, 폐쇄망 반입본.
- 상태 · 커밋·원격 반영.
- 보완(2026-11-25) · `verify-popup-parity` VIDEO+QUIZ(720×900, 최대 높이 900)에서 WPF 판이 804로 나와 원인 추적. 측정 환경 작업 영역은 2560×1392로 상한과 무관했고, 표시된 창의 재계산(`RefreshForDisplayChange` → `ApplyWindowSize`)에서 `MaxHeight`를 먼저 줄이는 순간 WPF가 `Height`를 새 최대값(852)으로 낮춘 뒤 다시 48을 빼 두 번 줄어든 결함이었다(요청 높이 = 최대 높이일 때만 발생). 요청 크기를 최대값 축소 전에 읽도록 수정하고, 비교 데이터 높이 840 임시 변경을 900으로 되돌림. `CheckVideoWindowInset`에 표시 후 재계산 검사 추가. WPF 테스트 685(재계산 회귀 검사는 수정 전 코드에서 804로 실패 확인)·BehaviorTests 1644·parity 54(VIDEO+QUIZ 900 복원) 통과, VIDEO+QUIZ 가이드 그림 재생성. 커밋 `dev: 61_영상창재계산중복축소_수정`, 원격 반영.

## 2026-11-24-18 — dev: PopupAlert_전체섀도우_수정

- 이유 · 공통 안내창의 검은 외곽선(1.2 DIP)이 배율(DPI)에 따라 두께가 달라 보여 DPI 대응을 섀도우로 하기로 했으나, 2026-11-24-05에서는 퀴즈 완료창에만 섀도우를 적용해 나머지 안내창은 외곽선이 남아 있었음.
- 변경 · `PopupAlert.CreateDialog()`를 항상 섀도우 형식(흰 판 모서리 22·`DropShadowEffect` 검정 0.16·Blur 20·Depth 4·아래, 본문 효과 없는 형제 레이어, 투명 여백 24 DIP, 창 478·흰 판 430)으로 통일하고 외곽선 분기·`PopupAlertStyle`·`style` 인자 삭제, `PopupManager` 완료 안내 호출 인자 정리. 테스트 기대값(완료·재응시·SURVEY 완료 안내 모두 섀도우)과 로컬 BehaviorTests 측정 폭(478) 갱신. TODO 문서 후속 절, WPF 전체 기능 명세, ACTIVE_TASKS(외곽선 두께·완료창 섀도우 두 행을 공통 안내창 섀도우 한 행으로) 갱신.
- 주요 파일 · `popup-frameWork/Popup/Views/Windows/PopupAlert.cs`, `popup-frameWork/Popup/Managers/PopupManager.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/design/20261116_WPF_PopupAlert_외곽선두께_조정_TODO.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · WPF 빌드 경고·오류 0, `scripts/PopupWindowTests` `PASS: 662`, 로컬 `Popup.BehaviorTests`(Git 제외) 1644 통과. 미실행: Windows 100%·고DPI·화면 가장자리 실화면, 폐쇄망 반입본.
- 상태 · 커밋·원격 반영. 섀도우 최종 수치는 실화면 확인 후 확정.

## 2026-11-24-17 — dev: 폐쇄망전역CSS재현본_추가

- 이유 · 폐쇄망 `main/styles/globalStyle.ts`의 전역 규칙(body·em·i 등)이 팝업 공통 컴포넌트를 덮어쓰는 현상이 로컬에는 재현 수단이 없어 폐쇄망 반입 후에야 드러나므로, 같은 경로의 재현본을 두고 로컬 화면·하네스에서 미리 확인할 필요.
- 변경 · `zero-rule-web/main/styles/globalStyle.ts` 추가(확인 규칙: Youandi @font-face 7개·`// NewFont 설정` 줄 포함, `body { background: #ebebeb }`, `em, i { font-style: normal }` / 가정 규칙 `assumedGlobalStyle`: `strong, b` 굵기 리셋, Dialog Paper `border-radius: 0`). `pages/_app.tsx`에서 `CssBaseline` 뒤 `GlobalStyles`로 적용, `NEXT_PUBLIC_CLOSED_NET_GLOBAL_STYLE`(on 기본·assumed·off). 반입 스크립트에서 두 파일 제외(폐쇄망 원본 보호). 실제 웹 확인 하네스 `verify-closed-net-global-style.cjs` 추가, `verify-popup-preview-61`에 재현본 적용 상태 검사 추가. 반입 이슈 문서 후속 절 기록.
- 주요 파일 · `zero-rule-web/main/styles/globalStyle.ts`, `zero-rule-web/main/pages/_app.tsx`, `scripts/export-offline-package.ps1`, `scripts/verify-closed-net-global-style.cjs`, `scripts/verify-popup-preview-61(-entry)`, `docs/design/20261030_폐쇄망_FRONT_반입_당일_이슈_정리.md`.
- 검증 · 실행 중 로컬 웹(localhost:3000, next dev)에서 `verify-closed-net-global-style` 3건 통과(body 배경 #ebebeb, 전역 em·i 리셋 활성, @font-face 7개 등록 — emotion 적용 시 `//` 줄 뒤 NewKr 300도 유지). `verify-popup-preview-61` 294건 통과(재현본 확인+가정 규칙 적용 상태에서 인라인·실제 크기 미리보기 기울임·굵게 유지). `tsc --noEmit`·eslint 통과. 미실행: `off`·`assumed` 모드로 웹 재기동 확인, 반입 스크립트 실행(제외 동작은 다음 반입본 생성 때 확인), 폐쇄망 원본 대조.
- 상태 · 커밋·원격 반영. 폐쇄망 globalStyle.ts 원본·적용 코드 대기.

## 2026-11-24-16 — dev: 28_글꼴굵기별서체지정_추가

- 이유 · 폐쇄망 전역 CSS 별칭(YouandiModern: 400 없음·700은 Head 디자인, YouandiNewKr: 700 미확인)으로는 편집기·미리보기가 WPF(저장 family 안의 Regular·Bold)와 다른 서체를 그려 웹과 WPF를 맞출 방법이 필요.
- 변경 · `registerPopupRichFonts`에 선택 항목 `faces: { regular, bold? }` 추가. 지정하면 팝업 전용 `@font-face`(별칭 `PopupRichFaceN`, 400 → regular, 700 → bold, `src: local()`)를 `<style id="popup-rich-font-faces">`에 만들고 편집기·미리보기가 그 별칭을 쓴다. 서체 이름은 글꼴 이름 규칙으로 확인. 기존 `css` 등록·저장값(family·bold)·서버·WPF는 변경 없음. 코드 가이드 함수 설명·공지, 프런트 인계 문서, TODO28 후속 기록 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/popupRichText.ts`, `guide/guideData.ts`, `guide/guideNotices.ts`, `scripts/verify-rich-text-49.cjs`, `scripts/verify-popup-preview-61(-entry)`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/design/28_TEXT_FONT_EDITING_TODO.md`.
- 검증 · `verify-popup-preview-61` 292건(인라인 미리보기·실제 크기 미리보기 Dialog에서도 지정 서체 실측 일치), `verify-rich-text-49` 112건 통과(지정 서체 실측: 일반 Georgia·굵게 Arial Bold가 편집기·미리보기 모두 적용, 저장 family+bold 유지, 700 규칙 조건, 틀린 이름 제외, 재등록 정리), guide-registry·guide-render, `tsc --noEmit`·eslint(기존 경고 1건 외) 통과. 미실행: 폐쇄망 Youandi 서체로 등록값 확정·실화면 비교.
- 상태 · 커밋·원격 반영. 폐쇄망 `list-wpf-font-faces.ps1 -Filter Youandi` 결과 대기.
- 후속(서체 파일 확인) · 공개 웹에서 받은 YouandiModern 파일 3개(HeadExtraBold·HeadRegular(파일명 TR)·TextBold)를 WPF GlyphTypeface와 name 테이블로 확인한 결과 모두 usWeightClass 400이고 서체마다 별도 패밀리(HeadRegular만 상위 패밀리 `YouandiModern`)라, `font + bold` 저장 시 WPF는 인위적 굵게로 그린다. `list-wpf-font-faces.ps1`에 파일 지정(`-Path`)·굵게 선택 표를 추가했다가(`f4e6f62`), 폐쇄망 설치 글꼴 기준으로 판단하기로 해 기존 스크립트로 되돌림(`dev: 28_글꼴서체확인스크립트_삭제`, 원격 반영). 굵게 서체 전환 저장(`boldFamily`)은 폐쇄망 `-Filter Youandi` 결과 확인 후 결정.

## 2026-11-24-15 — dev: 공통가이드_NEW표시_폐쇄망반영기준_수정

- 이유 · 공통 컴포넌트 가이드 공지의 NEW가 게시 후 14일 기준이라, 폐쇄망에 이미 반영한 2026-11-17 이전 공지에도 붙고 반영 여부와 맞지 않음.
- 변경 · NEW 기준을 '폐쇄망 미반영 공지'로 변경. `guideNotices.ts`에 `CLOSED_NET_APPLIED`(마지막 반영 반입본 20261118, 2026-11-17 게시분까지)를 두고 `isUnappliedNotice()`로 그보다 늦게 게시된 공지에만 NEW 칩·공지 탭 배지를 붙인다. 14일 기간(`RECENT_NOTICE_DAYS`·`isRecentNotice`)과 공지 탭 `now` prop 삭제, 공지 탭 안내 문구 갱신. 반입본이 반영될 때마다 이 상수를 올린다.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts`, `guide/PopupCommonGuide.tsx`, `guide/tabs/GuideNoticeTab.tsx`, `scripts/verify-popup-guide-render.cjs`.
- 검증 · `verify-popup-guide-render` 34건 통과(11-17 이전 공지 NEW 없음·이후 공지 NEW 있음 검사 추가), guide-registry 460건, `tsc --noEmit`·eslint 통과. 관리자 웹 가이드 실화면 미확인.
- 상태 · 커밋·원격 반영.

## 2026-11-24-14 — dev: 28_글꼴ID_삭제

- 이유 · 사용자 지정 글꼴 이름 직접 전달(TODO28 후속) 이후 기본 4종 글꼴 ID(MALGUN_GOTHIC·GULIM·DOTUM·BATANG)가 웹·서버·WPF에 각각 매핑 표로 남아 중복. 폐쇄망 반입 시 웹·서버·WPF·DB를 한 번에 반영하는 전제로 ID를 삭제.
- 변경 · 웹 `RICH_FONTS` 저장값을 Windows 글꼴 이름(`Malgun Gothic`·`Gulim`·`Dotum`·`Batang`)으로 바꾸고 `RichFontId` 타입 삭제. 서버 `PopupRichText.FONTS` 허용 목록 삭제(이름 규칙만). WPF `PopupRichText.Fonts` ID 매핑 삭제(기본 4종도 "이름, 기본 글꼴"), Demo 데이터·Demo 저장 검증 목록을 이름으로. DB 스크립트 `db/oracle/26_rich_font_id_to_name_oracle.sql`(서식 JSON CLOB 4개 컬럼의 ID → 이름 치환, 멱등) 추가. 테스트·하네스의 ID 기대값을 이름으로 바꾸고, 세 계층 ID 목록 대조 검사를 'ID 목록 없음 + 웹 기본 4종이 이름 규칙 통과' 검사로 교체. 인터페이스·WPF 사양·UI 기본값 사양·TODO28·DB README·코드 가이드 공지 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/popupRichText.ts`, `popupRichTextFormat.ts`, `guide/guideData.ts`, `guide/guideNotices.ts`, `zero-rule-server/service/core/src/main/java/server/service/core/popup/PopupRichText.java`, `PopupRichTextTest.java`, `PopupQuestionDatabaseTest.java`, `popup-frameWork/Popup/Views/Contents/PopupRichText.cs`, `DemoOptionsWindow.cs`, `Services/DemoPopupDataService.cs`, `scripts/RichTextTests/Program.cs`, `scripts/verify-rich-text-49.cjs`, `db/oracle/26_rich_font_id_to_name_oracle.sql`, `db/oracle/README.md`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `WPF_AGENT_SPEC.md`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/design/28_TEXT_FONT_EDITING_TODO.md`.
- 검증 · 서버 `:service:core:test` popup 통과, WPF 빌드 0/0·RichTextTests 127·로컬 BehaviorTests 1644·PopupWindowTests 663 통과, 웹 `verify-rich-text-49` 107·guide-registry·`tsc --noEmit`·eslint 통과. 원격 개발 DB에 스크립트 26 적용(변환 대상 0행, 남은 ID 0). 미실행: 폐쇄망 DB 변환, 실화면 글꼴 확인.
- 상태 · 커밋·원격 반영. 폐쇄망 반입 시 웹·서버·WPF와 DB 스크립트 26을 함께 적용해야 함.

## 2026-11-24-13 — dev: 61-23_코드가이드UI가이드_반영

- 이유 · 2026-11-24-10·11·12 변경이 관리자 웹 공통 컴포넌트 가이드(코드 가이드)와 61 레이아웃 가이드(UI 가이드)에 빠져 있었음.
- 변경 · 코드 가이드: `PopupPreviewDialog` 설명(기준 화면 해상도·배율, `recommendedSize` 호환용)·`PopupPreview` `workArea` prop·서식 필드 목록(VIDEO `descriptionBlocks`) 갱신, 함수 목록에 `applyVideoFixedDescription / stripVideoFixedDescription`·`VIDEO_FIXED_DESCRIPTION`·`adaptiveWindowForImage`·`useNaturalImageSize` 추가(`index.ts` 공개 export 추가, `useNaturalImageSize` 이름 있는 export 추가), 변경 공지 4건(기준 화면·VIDEO 설명 서식/고정 문구·IMAGE 창 맞춤·시간대 정렬) 추가. UI 가이드: VIDEO·VIDEO+QUIZ 번호표에서 삭제된 컨트롤 줄 항목을 빼고 그림 4장(guide·side) 재생성.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts`, `guide/guideNotices.ts`, `index.ts`, `useNaturalImageSize.ts`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_popup_layout_guide/PARITY-VIDEO*.png`.
- 검증 · `verify-popup-guide-registry` 453건 통과(새 export·공지 대상 검사 포함), `tsc --noEmit`·eslint 통과, 재생성 그림 육안 확인(컨트롤 줄 없음). 관리자 웹 가이드 실화면 미확인.
- 상태 · 커밋·원격 반영.

## 2026-11-24-12 — dev: 팝업일정_종료시간정렬_수정

- 이유 · 노출 시간대 입력에서 종료 시각 칸에만 helperText(빈 문자열 포함)가 붙어 칸 아래 빈 `<p>`가 생기고 시작 칸·`~`·삭제 버튼과 줄이 어긋남.
- 변경 · `PopupScheduleFields` 종료 칸의 helperText를 없애고, 자정 초과일 때만 같은 줄 오른쪽에 '다음 날까지(자정 초과)'를 표시.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/PopupScheduleFields.tsx`, `scripts/verify-popup-transform-64.cjs`.
- 검증 · `verify-popup-transform-64` 79건 통과(시작·종료 칸 같은 줄·helperText 없음 검사 추가), `tsc --noEmit`·eslint 통과. 로그인 관리자 실화면 미확인.
- 상태 · 커밋·원격 반영.

## 2026-11-24-11 — dev: IMAGE창크기맞춤_VIDEO설명서식_추가

- 이유 · ① IMAGE ADAPTIVE(창 우선)는 입력값이 창 크기라 이미지 칸 비율이 이미지와 다르면 칸 바탕이 띠로 보이고, 띠 없는 창 크기를 사용자가 계산하기 어려움(IS063M02 샘플 방식 요건). ② 동영상·동영상+퀴즈 설명 앞에 VMware 사운드 조절 안내를 오른쪽 정렬로 고정 표시하고, 에디터에는 사용자 입력만 보이게 하는 요건. VIDEO 설명이 일반 텍스트뿐이라 정렬을 줄 수 없어 VIDEO 설명 서식(`descriptionBlocks`)을 추가. ③ 영상 아래 컨트롤 모형 줄 삭제 요건.
- 변경 ·
  - IMAGE: `adaptiveWindowForImage()`(가로 → 띠 없는 세로, 가로가 원본보다 크면 원본 기준·limited)와 `useNaturalImageSize()` 추가. RgstPop('창 우선'·FIXED)·IS063 샘플에 '이미지에 맞춰 세로/높이 자동'(세로 잠금)·'이미지 크기에 맞추기'·안내 문구 추가. 신규·폼 생성은 자동 켬, 수정·템플릿·불러오기는 저장값을 바꾸지 않도록 끈 채 시작.
  - VIDEO 설명 서식: 서버 `PopupSurveyRichText`가 VIDEO의 `descriptionBlocks`만 허용·검증하고 `description` 파생(`surveyTitleBlocks`는 거부 유지). WPF `VideoPopupContentDto.DescriptionBlocks`·`VideoPopupView`가 서식 문단(정렬·구간 서식, 본문 글자 크기 적용)으로 표시하고 없으면 일반 텍스트. 웹 RgstPop VIDEO 설명을 서식 에디터로 바꾸고 IS063 샘플에 VIDEO 설명 에디터 추가, 미리보기 VIDEO 설명 서식 표시, 저장 키에 VIDEO `descriptionBlocks` 추가.
  - 고정 안내 문구: `videoFixedDescription.ts`(`※ 소리가 작다면 VMware 공간 외부 설정에서 볼륨을 올려 주세요.`). 웹 effective(미리보기·저장 값)에서 `descriptionBlocks` 맨 앞에 오른쪽 정렬 문단으로 붙이고, 불러올 때 뗀다. WPF는 문구 없이 받은 서식을 그대로 표시.
  - 미리보기 영상 아래 컨트롤 모형 줄(▶ 00:00 / 00:00 · 1.0× · 전체화면) 삭제. 설문 머리말 설명 줄바꿈(`pre-line`) 표시(WPF와 같음).
  - 인터페이스 사양(VIDEO `descriptionBlocks`, 서버 VIDEO 예외)·WPF 사양·관리자 미리보기 컴포넌트 문서 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/imagePreviewLayout.ts`, `useNaturalImageSize.ts`, `videoFixedDescription.ts`, `PopupPreview.tsx`, `SurveyPreview.tsx`, `popupEditorTransform.ts`, `sample/IS063M02Sample.tsx`, `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`, `popup-frameWork/Popup/Dtos/VideoPopupContentDto.cs`, `Factories/PopupFactory.cs`, `Views/Contents/VideoPopupView.xaml(.cs)`, `zero-rule-server/service/core/src/main/java/server/service/core/popup/PopupSurveyRichText.java`, `PopupSurveyRichTextTest.java`, `scripts/PopupWindowTests/Program.cs`, `scripts/verify-popup-preview-61(-entry)`, `scripts/verify-popup-transform-64-entry.tsx`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `WPF_AGENT_SPEC.md`, `WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`.
- 검증 · 웹 `tsc --noEmit`·eslint 통과, `verify-popup-preview-61` 290건(IMAGE 맞춤 계산·고정 문구 붙이기/떼기/중복 없음·VIDEO 서식 오른쪽 정렬·컨트롤 줄 없음 검사 추가), transform-64 79건(VIDEO 서식은 분리 전 코드 비교에서 의도된 차이로 제외). WPF 빌드 0/0, `PopupWindowTests` 663건(VIDEO 서식 문단 정렬·굵게·본문 크기·빈 서식 대체 추가), 로컬 BehaviorTests 1644건. 서버 `:service:core:test` popup 203건(9 skip, 실DB) 통과(VIDEO descriptionBlocks 허용·파생·제목 서식 거부 추가). 미실행: 재기동한 로컬 서버로 VIDEO 저장·재조회 왕복, 관리자 실화면, WPF 실화면, 폐쇄망 백엔드 반영(서버 변경 전달 필요).
- 상태 · 커밋·원격 반영.

## 2026-11-24-10 — dev: 61-23_기준화면해상도배율_수정

- 이유 · 실제 크기 미리보기에서 해상도를 바꿔도 차이가 보이지 않고, '현재 모니터'·1:1·축척 표시가 섞여 비교가 어려움. 같은 화면에서 해상도·Windows 배율별 팝업 크기·배치를 비교할 필요.
- 변경 · '현재 모니터' 분기 삭제. 기준 화면 = 해상도 13종 × 배율 4종, DIP 작업 영역(해상도 ÷ 배율, 작업 표시줄 40 제외)으로 크기·위치 계산. 선택한 해상도의 가상 데스크톱(작업 영역 흰색·작업 표시줄 검정·바깥 검정 30%)을 물리 크기로 그리고 배율은 안쪽 확대로 표현. 브라우저보다 크면 스크롤, 해상도 변경 시 팝업 가운데로 스크롤. 내 모니터와 같은 해상도·배율 `*` 표시·처음 선택. 도구 패널 흰 바탕·스크롤바 회피. 레이아웃 가이드·UI 기본값 사양·가이드 표시 문구·WPF 대조 기록 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreviewDialog.tsx`, `popupPreviewDialogLayout.ts`, `guide/guideData.ts`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `verify-popup-preview-61` 290건(재작성), image-preview·guide-render·completion-ux-43·survey-rich-text-55·rich-text-49·common-sample-69·popup-parity 통과, `tsc --noEmit`·eslint 통과. 로그인 관리자 실화면·폐쇄망 미확인.
- 상태 · 커밋·원격 반영.

## 2026-11-24-09 — dev: 61-23_기준화면실제크기스크롤_수정

- 이유 · 축소 표시(2026-11-24-08)로는 해상도별 비교는 되지만 1920 화면에서 2560 화면을 실제 크기로 볼 수 없었음. 브라우저보다 큰 화면·팝업은 스크롤을 허용하기로 결정해 이전의 바깥 스크롤 금지·1:1 안내 방식을 대체.
- 변경 · 해상도 프리셋 화면을 축소 없이 실제 크기로 그리고 브라우저보다 크면 화면 영역에 가로·세로 스크롤, 해상도·팝업 크기 변경 시 처음 스크롤을 팝업 가운데로 맞춤. 현재 모니터도 목표 크기가 브라우저보다 크면 줄이지 않고 모달 컨테이너 스크롤(넘치는 축은 시작점 정렬). '1:1' 표기·안내 문구와 '가상 화면'·축척 표시 문구, `previewDisplaySize()`·`previewVirtualScale()` 제거, Paper 최대 크기 제한 해제.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreviewDialog.tsx`, `popupPreviewDialogLayout.ts`, `scripts/verify-popup-preview-61.cjs`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `verify-popup-preview-61` 278건 통과(실제 크기 해상도 화면, 큰 화면 스크롤·끝 도달, 해상도 전환 시 팝업 가운데 스크롤, 현재 모니터 큰 팝업 세로 스크롤, 페이지 자체 스크롤 없음, 문구 제거). image-preview 48·guide-render 33·completion-ux-43 82·common-sample-69 63건, `tsc --noEmit`·eslint 통과. 미실행: 로그인 관리자 실화면, 폐쇄망.
- 보완 · 2560 모니터에서 2560×1440 선택 시 가로 스크롤 발생(스크롤 영역 좌우 여백 16과 도구 자리 64로 생긴 세로 스크롤바 폭). 여백·도구 자리를 없애고 도구를 화면 위에 띄우며, 화면 폭이 브라우저에 들어가면 가로 스크롤을 만들지 않도록 수정(세로 스크롤바가 있으면 오른쪽 끝 그 폭만큼 가려짐). `verify-popup-preview-61` 280건(2560 브라우저 F11 스크롤 없음·일반 모드 세로만 추가), image-preview 48·common-sample-69 63·completion-ux-43 82, `tsc --noEmit`·eslint 통과. 커밋 `dev: 61-23_기준화면가로스크롤_수정`, 원격 반영.
- 보완 · 해상도 화면 바깥 배경(0.92)과 회색 바탕이 관리자 화면을 가려 현재 모니터 모드와 이질감이 있어, 배경을 팝업 Background Overlay(기본 0.45, 끄면 투명)로 맞추고 해상도 화면 바탕을 투명하게 변경. 경계는 점선 테두리와 작업 표시줄로 표시. `verify-popup-preview-61` 283건(배경 Overlay 검사 추가), `tsc --noEmit`·eslint 통과. 커밋 `dev: 61-23_기준화면배경투명도_수정`, 원격 반영.
- 상태 · 커밋·원격 반영.

## 2026-11-24-08 — dev: 61-23_기준화면가상화면_추가

- 이유 · 실제 크기 미리보기에서 기준 화면 프리셋을 바꿔도 FIXED 팝업은 어느 해상도에서든 상한 아래라 크기가 같고, 모달을 브라우저에 1:1로 그려 해상도별로 팝업이 화면 대비 커지거나 줄어드는 차이를 비교할 수 없었음.
- 변경 · 프리셋 선택 시 그 해상도의 가상 화면(작업 영역 + 작업 표시줄)을 그리고 팝업을 WPF와 같은 크기·위치로 놓은 뒤 화면 전체를 같은 축척으로 줄여 표시(`previewVirtualScale`). Overlay는 가상 화면 전체, FULLSCREEN은 표시 해상도 크기. 도구 묶음에 '가상 화면 · 팝업 크기 · 축척' 표시. 90% 상한으로 줄어드는 경우를 보기 위해 프리셋 1366×768(작업 영역 1366×728) 추가. '현재 모니터'는 기존 1:1 표시 유지.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreviewDialog.tsx`, `popupPreviewDialogLayout.ts`, `scripts/verify-popup-preview-61.cjs`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `verify-popup-preview-61` 273건 통과(가상 화면 축척·팝업 크기, FIXED 1300×900이 1366×768에서 1229×655로 축소, 해상도별 화면 대비 비율, FULLSCREEN, FIT_TO_IMAGE, 현재 모니터 복귀, 바깥 스크롤·종료 버튼). 프리셋별 캡처 육안 확인. image-preview 48·guide-render 33·completion-ux-43 82·common-sample-69 63·popup-parity 54건, `tsc --noEmit`·eslint 통과. 미실행: 로그인 관리자 실화면, 폐쇄망.
- 상태 · 커밋·원격 반영.

## 2026-11-24-07 — dev: 61-23_화면상한90통일_수정

- 이유 · WPF 팝업 화면 상한이 FIXED 95%·AUTO 90%·IMAGE 90%로 나뉘어 있었고 설계 11·15·23 어디에도 값이 다른 근거가 없음(TODO61-23 대조 중 확인). 화면 가장자리 여유와 VM 복귀·해상도 변경 시 버튼 가시성을 위해 90%로 통일.
- 변경 · WPF `PopupWindow.xaml.cs`의 `FixedSizeSafeAreaRatio`(0.95)·`ImageSafeAreaRatio`(0.90)·AUTO 0.9를 `ScreenSafeAreaRatio = 0.90`으로 통합(FIXED만 95→90%로 동작 변경). RATIO 100%·FULLSCREEN 화면 전체는 유지. 웹 실제 크기 미리보기 FIXED 상한 90%, RgstPop 최대 크기 입력 안내·관리자 가이드 표시 문구, 레이아웃 가이드 그림 7종 재생성, WPF 인터페이스·정책 사양·레이아웃 가이드·UI 기본값 사양 갱신.
- 주요 파일 · `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs`, `scripts/PopupWindowTests/Program.cs`, `zero-rule-web/main/src/features/PopupcommonComponent/popupPreviewDialogLayout.ts`, `guide/guideData.ts`, `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-guide-render.cjs`, `scripts/verify-popup-parity.cjs`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_popup_layout_guide/`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `PopupWindowTests` 660건 통과(FIXED 큰 요청 → 작업 영역 90% 검사 추가), 로컬 `Popup.BehaviorTests`(Git 제외) 1644건 통과, `verify-popup-preview-61` 255·guide-render 33·image-preview 48·popup-parity 54건 통과, `tsc --noEmit`·변경 파일 eslint 통과. 미실행: WPF·관리자 웹 실화면, 고DPI·다중 모니터, 폐쇄망.
- 상태 · 커밋·원격 반영.

## 2026-11-24-06 — dev: 61-23_실제크기미리보기작업영역_수정

- 이유 · IMAGE 730×900 실제 크기 미리보기가 브라우저 일반 모드에서 730×851, F11에서 730×900으로 달라지는 차이(TODO61-23). 미리보기가 브라우저 내부 크기를 작업 영역으로 써서 WPF(모니터 작업 영역 기준)와 계산 기준이 다르고, 비IMAGE 화면 상한도 WPF(FIXED 95%·RATIO 100%)와 달리 96%였음. 여러 모니터 크기를 같은 화면에서 비교할 기준 화면 선택 요건 포함.
- 변경 · 실제 크기 모달 팝업 크기를 작업 영역(현재 모니터 `screen.availWidth/availHeight`, 또는 기준 화면 프리셋 1920×1080→작업 영역 1920×1040, 2560×1440→2560×1400) 기준으로 계산하고 브라우저 표시 영역은 표시 한계로만 사용. 목표 크기가 들어가면 1:1, 넘치는 축만 줄이고 '1:1로 표시하지 못했습니다(목표 W×H)' 안내. 비IMAGE 상한을 WPF와 같은 FIXED 95%·RATIO 100%로, RATIO 비율을 0.1~1.0으로 보정. Paper 96vw/96vh 이중 제한 제거. '기준 화면' 선택박스를 종료 버튼 옆 떠 있는 도구 묶음에 추가(FULLSCREEN 제외, 선택은 미리보기 상태로만 유지). `PopupPreview`에 선택 prop `workArea` 추가(없으면 현재 모니터 작업 영역)로 FIT_TO_IMAGE 권장 크기도 같은 기준. 화면 값이 0·누락이면 브라우저 표시 영역으로 대체. 가이드 표시 문구와 관련 문서의 '브라우저 96%' 표기 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/popupPreviewDialogLayout.ts`, `PopupPreviewDialog.tsx`, `PopupPreview.tsx`, `guide/guideData.ts`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-preview-61-entry.tsx`, `scripts/verify-popup-guide-render.cjs`, `scripts/verify-popup-parity.cjs`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `verify-popup-preview-61` 255건 통과(61-23 신규 29건: 일반 모드·F11 730×900 1:1, 90% 상한 936, 바깥 스크롤 없음, 프리셋 전환·1:1 안내·복귀, FIT_TO_IMAGE 작업 영역 추종, 모드별 상한, 화면 값 대체. 기존 기대값 3건 갱신). `tsc --noEmit` 통과, 변경 파일 eslint 오류 없음. image-preview 48, guide-render 33, completion-ux-43 82, transform-64 78, survey-rich-text-55 81, rich-text-49 107, common-sample-69 63, popup-parity 54건 통과. 화면 조건은 CDP 에뮬레이션(배율 1). 미실행: 실브라우저 확대율·Windows 고DPI·다중 모니터·작업 표시줄 숨김 실측, 같은 데이터 WPF 창 실측 비교, 전 유형 실화면, `next build`, 로그인 관리자 화면, 폐쇄망. WPF·API·DB 변경 없음.
- 상태 · 커밋·원격 반영.

## 2026-11-24-05 — dev: 퀴즈완료창섀도우_추가

- 이유 · 흰 퀴즈 본문 위에 뜨는 완료 안내가 검은 외곽선으로만 구분되어, QUIZ·VIDEO+QUIZ 완료창을 섀도우로 구분하는 후속 TODO 구현.
- 변경 · `PopupAlertStyle`(Default·QuizCompletion) 추가, `PopupAlert.Show()`·`CreateDialog()`에 선택 인자(기본 Default)로 반영. QuizCompletion은 외곽선 없이 흰 판에만 섀도우(검정·0.16·Blur 20·Depth 4·아래 방향)를 두고 본문은 효과 없는 레이어로 분리, 창 둘레 투명 여백 24 DIP(창 478·흰 판 430 유지). `PopupManager.SubmitSurveyResult()`의 QUIZ 완료 안내(단독 QUIZ·VIDEO+QUIZ)만 QuizCompletion 지정, 미통과·검증·저장 오류·SURVEY 안내는 기존 형식. 결과 생성·큐 적재·닫기 순서와 `score/passed` 계약은 변경 없음.
- 주요 파일 · `popup-frameWork/Popup/Views/Windows/PopupAlert.cs`, `popup-frameWork/Popup/Managers/PopupManager.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/20261116_WPF_PopupAlert_외곽선두께_조정_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `scripts/PopupWindowTests` 빌드·실행 `PASS: 659`(완료 형식 구조·수치, 확인 버튼 닫기, QUIZ·VIDEO_QUIZ 완료 안내 섀도우·재응시/SURVEY 안내 기존 외곽선). 보완: 로컬 `Popup.BehaviorTests`(Git 제외)의 `CreateDialog` 리플렉션 호출이 추가 인자로 실패해 인자 보정 후 1644건 통과. 미실행: Windows 100%·고DPI·화면 가장자리 그림자 잘림 실화면, 부모 창 중심·모달 포커스 실화면, 폐쇄망 반입본.
- 상태 · 커밋·원격 반영. 섀도우 최종 수치는 실화면 확인 후 확정.

## 2026-11-24-04 — doc: TODO61-23 실제 크기 미리보기 기준 화면 선택 추가

- 이유 · 실제 크기 미리보기에서 여러 모니터 작업 영역을 같은 화면에서 비교할 필요가 있다.
- 변경 · TODO61-23에 현재 모니터·해상도 프리셋 선택, 크기 계산 적용 범위, 1:1 표시 조건과 회귀 검증을 추가했다. 활성 작업 설명을 보완했다.
- 주요 파일 · `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · 기존 미리보기 크기 계산 경로와 문서 범위를 대조했다. 구현과 실행 검증은 대기.
- 상태 · TODO 문서 보완.

## 2026-11-24-03 — doc: TODO61-23 미리보기 배경과 팝업 크기 검증 보완

- 이유 · Windows 작업 영역을 팝업 크기에 적용할 때 배경 확장과 바깥 스크롤을 방지하는 기준이 필요하다.
- 변경 · TODO61-23에 모달 외곽 이중 제한, 작은 창에서의 잘림, 배율·모니터 전환, 권장 크기 갱신 검증을 추가했다. 활성 작업 설명도 보완했다.
- 주요 파일 · `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · 기존 모달 크기 제한과 브라우저 실측 기록을 대조했다. 구현 및 실행 검증은 대기.
- 상태 · TODO 문서 보완.

## 2026-11-24-02 — doc: 퀴즈 완료창 섀도우 적용 TODO 추가

- 이유 · 흰 퀴즈 본문 위에 뜨는 완료창을 부드러운 섀도우로 구분할 필요가 있다.
- 변경 · QUIZ·VIDEO+QUIZ 완료 경로의 테두리 교체, 섀도우 초기값, DPI 및 공통 안내 회귀 확인을 기존 PopupAlert TODO 후속에 추가했다. 활성 작업에 연결했다.
- 주요 파일 · `docs/design/20261116_WPF_PopupAlert_외곽선두께_조정_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · PopupAlert 렌더링 및 완료 호출 경로 정적 대조. 구현·빌드·실화면 검증은 대기.
- 상태 · TODO 문서 등록.

## 2026-11-24-01 — doc: TODO61-23 팝업 미리보기 작업 영역 회귀 검증 추가

- 이유 · IMAGE 730×900 실제 크기 미리보기에서 브라우저 일반 모드 730×851, F11 730×900으로 관찰된 차이와 회귀 범위를 기록.
- 변경 · TODO61-23에 재현 조건, 화면 작업 영역과 모달 표시 한계, 전체 팝업 유형 회귀 검증 및 후속 수정 기준을 추가. 활성 작업에 연결.
- 주요 파일 · `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · 관리자 측정 기록과 Git 크기 계산 정적 대조. WPF 실측, 전 유형 실행 비교, 웹 빌드·폐쇄망 검증은 후속 작업.
- 상태 · TODO 문서 등록. 구현 대기.

## 2026-11-23-11 — dev: 61_레이아웃최소최대_가이드표시_추가

- 이유 · 61 레이아웃 가이드의 최소·최대 값이 문서 표에만 있고, 유형별 그림과 관리자 웹 공통 컴포넌트 가이드 화면에는 표시되지 않음.
- 변경 ·
  - `scripts/verify-popup-parity.cjs`: 웹 측정에 설문·퀴즈 콘텐츠(`maxWidth 760` 요소)·영상 영역(`aspect/fill-video-area`) 상자 추가. 가이드 그림에 콘텐츠 너비(최대 760)·영상 높이(최소 180·최대 70% / 웹 최소 170) 표시와 그림 아래 유형별 최소·최대 칸(창·본문·이미지·영상·설문·퀴즈·푸터·웹 미리보기) 추가. `guide-figures.md`에도 같은 목록 출력. 화면 높이를 넘는 그림은 `captureBeyondViewport`로 전체 캡처.
  - `docs/design/61_popup_layout_guide/*.guide.png` 7장 재생성, `61_POPUP_LAYOUT_GUIDE.md` 유형별 절에 최소·최대 목록 추가.
  - 관리자 웹 가이드: `guideData.ts` `LAYOUT_LIMITS`(창 모드·유형·미리보기 13행, 300·푸터 64·버튼 118×34/132×34는 `POPUP_MIN_WINDOW_SIZE`·`POPUP_LAYOUT` 상수 참조), `GuideProcessTab.tsx`에 「팝업 크기 최소·최대」 절과 바로가기 칩 추가.
- 주요 파일 · `scripts/verify-popup-parity.cjs`, `scripts/verify-popup-guide-render.cjs`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_popup_layout_guide/`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts`, `guide/tabs/GuideProcessTab.tsx`.
- 검증 · `verify-popup-parity` 54건 통과, 가이드 그림 육안 확인(VIDEO+QUIZ·좁은 폭 TEXT). `verify-popup-guide-render` 33건(최소·최대 표 13행·주요 수치·위치 검사 추가)·`verify-popup-guide-registry` 413건, `tsc --noEmit`, 변경 파일 eslint 통과. 관리자 웹 가이드 실화면은 확인하지 않음.
- 상태 · 커밋·원격 반영.

## 2026-11-23-10 — dev: 28_굵기별글꼴_로컬실측_추가

- 이유 · TODO28 §15 — 폐쇄망의 CSS 별칭 하나에 굵기별 `@font-face`·`local()`를 연결한 구조에서 편집기·미리보기·WPF가 같은 서체를 고르는지 로컬에서 재현·실측할 필요.
- 변경 · `verify-rich-text-49.cjs`에 [28-15] 측정 추가(같은 패밀리·굵기별 다른 패밀리·400 없는 Modern형·700 없는 NewKr형, 실제 사용 서체를 `CSS.getPlatformFontsForNode`로 기록, 편집기=미리보기·재편집 보존 검사). `scripts/RichTextTests`에 `CheckFontWeight28_15`(같은 저장값의 WPF 서체·굵기·잉크 양 측정). 폐쇄망 PC용 `scripts/list-wpf-font-faces.ps1`(WPF 기준 패밀리·서체·굵기 나열) 추가. TODO28 §15에 실측 표·해석·폐쇄망 확인 방법 기록. 제품 코드 변경 없음.
- 주요 파일 · `scripts/verify-rich-text-49.cjs`, `scripts/RichTextTests/Program.cs`, `scripts/list-wpf-font-faces.ps1`, `docs/design/28_TEXT_FONT_EDITING_TODO.md`.
- 검증 · `verify-rich-text-49` 107건, `RichTextTests` 127건 통과. 실측: 같은 패밀리는 웹·WPF 일치, 굵기별 다른 패밀리는 굵게 불일치, Modern형은 웹 일반체가 500, NewKr형은 웹 굵게가 500·WPF Semilight 굵게 미표시. `list-wpf-font-faces.ps1 -Filter "Segoe UI"` 로컬 실행 확인. 폐쇄망 회사 글꼴 실측·서버 왕복·실화면은 미실행.
- 상태 · 커밋·원격 반영.

## 2026-11-23-09 — dev: 28_CKEditor기울임표시_수정

- 이유 · 폐쇄망 전역 스타일 `em, i { font-style: normal }`이 팝업 서식 편집기 본문의 기울임 표시를 덮는 현상(TODO28 §16). 팝업 편집기는 공용 `CommonCKEditor`를 거치지 않아 그쪽 `sx` 보완이 적용되지 않았다.
- 변경 · `PopupRichTextEditor.tsx` 편집 영역 `sx`에 `.ck-content em/i` 기울임, `strong/b` 굵기 700 보완. 미리보기·변환·WPF·저장 계약은 변경 없음(미리보기는 인라인 style이라 영향 없음).
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/PopupRichTextEditor.tsx`, `scripts/verify-rich-text-49.cjs`, `docs/design/28_TEXT_FONT_EDITING_TODO.md`.
- 검증 · 전역 리셋 재현 검사 추가 — 수정 전 실패, 수정 후 `verify-rich-text-49` 103건 통과. `survey-rich-text-55` 81건·`common-sample-69` 63건, `tsc --noEmit`, eslint 통과. 로그인 관리자 화면·폐쇄망 실화면·WPF 실화면은 미실행.
- 상태 · 커밋·원격 반영.

## 2026-11-23-08 — doc: TODO28 글꼴 표시 정합성·CKEditor 서식 회귀 검증 추가

- 이유 · 폐쇄망의 굵기별 글꼴 별칭과 CKEditor 기울임 표시의 재현·검증 범위를 구체화.
- 변경 · TODO28 §15에 웹 편집기·미리보기·WPF의 글꼴 선택과 저장 왕복 검증을, §16에 폐쇄망 전역 CSS 영향과 기울임 회귀 검증을 추가.
- 주요 파일 · `docs/design/28_TEXT_FONT_EDITING_TODO.md`.
- 검증 · 기준 형상에서 기존 TODO 절 번호와 문서 반영 위치 확인. 웹 빌드·로컬 실행·Windows Agent·폐쇄망 실화면 검증은 후속 작업.
- 상태 · TODO 문서 반영. 구현 대기.

## 2026-11-23-07 — dev: 61_TEXT본문최소크기_수정

- 이유 · 2026-11-23-05 코드 대조에서 WPF 창 최소 너비 300보다 `TextPopupView` 루트 `MinWidth 320`이 커서, 너비 300~319인 TEXT 창에서는 본문 오른쪽이 잘릴 수 있음을 확인. 창 최소 300×300(TODO68) 정책과 정합성 보완.
- 변경 · `TextPopupView.xaml` 루트의 `MinWidth="320"`·`MinHeight="240"` 제거. 본문은 기존 `ScrollViewer` 안에서 창 크기를 따라 줄바꿈·스크롤된다. 61 레이아웃 가이드·UI 기본값 사양의 TEXT 행을 "자체 최소 없음, 창 최소 300을 따르고 본문은 스크롤"로 수정.
- 주요 파일 · `popup-frameWork/Popup/Views/Contents/TextPopupView.xaml`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`.
- 검증 · 로컬 `Popup.BehaviorTests`에 TEXT 뷰 자체 최소 0·250×200 영역 배치 검사 추가, 전체 1643건 통과(클립보드 1건 SKIP). WPF 실화면·DPI 확인은 미실행.
- 상태 · 커밋·원격 반영.

## 2026-11-23-06 — dev: 공통 컴포넌트 가이드 함수 목록 누락 항목 추가

- 이유 · TODO28 가이드 누락 확인을 계기로 `PopupcommonComponent` 공개 export(`index.ts`)와 가이드 함수 탭을 전수 대조. 공개 값 export 중 함수 탭에 없는 49개 가운데, 부모 화면(RgstPop·IS063 샘플·샘플 편집기)이 실제로 쓰는 함수·상수 16개가 빠져 있거나 컴포넌트 설명 안에만 언급돼 있어 정합성 보완.
- 변경 · `guide/guideData.ts` 함수 탭(COMMON)에 13개 항목 추가: `richBlocksOrNull`, `POPUP_TYPE_LABELS`, `FONT_SIZE_MIN / FONT_SIZE_MAX`, `POPUP_MIN_WINDOW_SIZE`, `popupDateMillis`, `isSubmitPopupType`, `withDefaultAnswerMatchMode`, `normalizeImageSizeMode`(ORIGINAL 삭제 명시), `loadPopupQuestionCodes`, `usePopupQuizRule`, `isScoredQuizQuestion / scoredQuestionCount`, `QUIZ_QUESTION_SCORE / SCORED_QUESTION_REQUIRED`, `QUESTION_MAX`. 나머지 33개(서식 팔레트·들여쓰기·편집기 설정·코드 매핑·결과 안내 문구 등)는 공통 컴포넌트 내부에서만 쓰여 함수 탭에 넣지 않음.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts`.
- 검증 · `verify-popup-guide-registry.cjs` 413건(함수 이름 ↔ 실제 export 대조 포함)·`verify-popup-guide-render.cjs` 31건 통과, `tsc --noEmit` 통과, 변경 파일 eslint 오류 0. 가이드 실화면은 확인하지 않음.
- 상태 · 커밋·원격 반영.

## 2026-11-23-05 — doc: TODO61 전체 레이아웃 min/max 가이드 보완

- 이유: VIDEO+QUIZ 문항의 최대 가로 길이 질의에서 콘텐츠 영역의 `MaxWidth=760`과 창 전체 최소·최대 크기가 혼동될 수 있어, 모든 팝업 유형별 제한을 61 UI 가이드에 명시.
- 변경:
  - `docs/design/61_POPUP_LAYOUT_GUIDE.md`: 공통 창 기본값과 FIXED/RATIO/AUTO/FULLSCREEN 모드별 유효 최소·최대, TEXT·IMAGE·VIDEO·SURVEY·QUIZ·VIDEO+QUIZ 내부 min/max, 인라인·실제 크기 모달 상한, WPF/WEB 차이를 표로 추가. 760은 설문·퀴즈 콘텐츠 상한이지 팝업 창 상한이 아님을 강조.
  - `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`: 유형별 최소·최대 요약과 상세 가이드 연결.
- 검증: `PopupWindow.ApplyWindowSize()`, `SurveyPopupView.xaml`, `SurveyPreview.tsx`, `VideoPopupView.CalculateAspectHeight()`, `AspectVideoArea.aspectVideoHeight()`, `popupPreviewDialogLayout.previewDialogSize()` 등 Git `main` 구현과 문서 수치 정적 대조. 이미지·기존 UI 캡처는 재생성하지 않음.
- 범위: **문서만 변경**. 타입검사·빌드·실행·원격 DB·폐쇄망 실화면 검증은 미실행. 기존 61 UI 캡처(2026-11-19)와 별개로 기록.
- 대조 검증(2026-11-23): 문서 수치를 코드와 다시 대조해 모두 일치 확인 — WPF `PopupOptions` 900×620·최소 300·최대 1200×900·RATIO 0.7/0.75, `PopupWindow` FIXED 0.95·RATIO 1.0(비율 0.1~1.0 보정)·AUTO 0.9·IMAGE 0.90, XAML 시작값 760×620/Min 620×480, `TextPopupView` Min 320×240, `SurveyPopupView` MaxWidth 760·선택지 32·주관식 96, 영상 최소 180·상한 0.7, 이미지 설명 30%. 웹 `popupPreviewFallback` 560×420, `SurveyPreview` 760·주관식 96~180, `AspectVideoArea` 170·0.7, `InlinePopupPreview` 320, 모달 0.96, 이미지 0.90. 관찰: WPF 창 최소 300보다 `TextPopupView` 루트 최소 너비 320이 커서 300~319 폭 TEXT 창은 본문이 잘릴 수 있음(실화면 미확인, 수정하지 않음). 20261124 반입본 4-docs에 포함.

## 2026-11-23-04 — dev: TODO28 사용자 지정 글꼴 가이드 추가

- 이유 · TODO28 사용자 지정 글꼴 이름 전달(2026-11-19-06)은 코드·인계 문서에 반영됐으나 관리자 웹 공통 컴포넌트 가이드에는 등록 함수와 사용 방법이 없고 서식 안내가 "글꼴 4가지"로 남아 정합성 보완.
- 변경 ·
  - `guideData.ts` 함수 목록에 `registerPopupRichFonts`(family = 저장·WPF 전달 값, css = 웹 표시용 `@font-face` 별칭, 앱 시작 시 1회, 호출마다 목록 교체, 제외 조건)·`richFonts`(미등록 이름 "(미등록)" 보존)·`isRichFontName`(이름 규칙, 서버·WPF 동일) 추가.
  - 서식 본문 프로세스 안내를 "기본 4가지 + 등록 글꼴"로 갱신하고 등록 방법 한 줄 추가.
  - `guideNotices.ts`에 2026-11-19 추가 공지(호출 예시, 굵기·미등록·WPF 미설치 동작, 서버 이름 규칙 반영 필요) 추가.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts`, `guideNotices.ts`.
- 검증 · `tsc --noEmit` 통과, 변경 파일 eslint 오류 0, `verify-popup-guide-registry.cjs` 334건·`verify-popup-guide-render.cjs` 31건 통과. 가이드 실화면은 확인하지 않음.
- 상태 · 커밋·원격 반영. 20261124 반입본에 반영(2026-11-23-02 보완 참조).

## 2026-11-23-03 — docs: 인터페이스 산출물(Word·PDF·Excel) 최신화

- 이유 · 계약서 `POPUP_INTERFACE_SPEC.md`는 2026-11-22까지 갱신됐으나 생성 산출물이 이전 상태(Word·PDF 2026-11-11, Excel v3.9 2026-11-17)로 남아 20261124 반입본 문서와 원본이 어긋남.
- 변경 · `scripts/export-wpf-spec-xlsx.py` VERSIONS에 v3.10(2026-11-23: IMAGE ORIGINAL 삭제, QUIZ 채점 문항 최소 1개·문항당 1점, 서식 글꼴 패밀리 이름 직접 전달, 개발 빌드 탈출키) 추가 후 `WPF_SPEC_v3.10.xlsx` 생성(v3.9는 스크립트 규칙대로 삭제). `export-interface-word.ps1`·`export-interface-pdf.vbs`로 `WPF_Popup_API_Interface_v3.7.docx`·`.pdf` 재생성(계약 버전 3.7 유지, 최신화 2026-11-22 반영).
- 주요 파일 · `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.10.xlsx`, `docs/interfaces/WPF/WPF_Popup_API_Interface_v3.7.docx`·`.pdf`.
- 검증 · Excel 생성 성공(버전 이력 8행), Word 표 39·제목 103, PDF 내보내기 성공. Word 본문에 「최신화: 2026-11-22」·「2026-11-22 변경」 문구 포함 확인. `SERVER_ERROR_BRANCH_v1.6.xlsx`는 원본(2026-11-17)과 같은 시점이라 재생성하지 않음.
- 상태 · 커밋·원격 반영. 20261124 반입본에 반영(2026-11-23-02 보완 참조).

## 2026-11-23-02 — docs: 20261124 반입본 생성

- 이유 · 반입 준비. 20261119 반입본은 반입하지 못해 삭제했으므로 직전 반입본 20261118(3e1a7ff) 기준으로 20261119 내용과 이후 변경 — TODO61-19~22(미리보기 헤더 글자 크기·UI 기본값 실측·레이아웃 공통화·레이아웃 가이드), TODO28 사용자 지정 글꼴 이름 전달, 2026-11-22-01 편집·채점·활성화 정합성 보완 및 ORIGINAL 이미지 모드 삭제, TODO75 개발 빌드 탈출키 — 를 폐쇄망에 전달.
- 변경 ·
  - 반입 전 미커밋 작업을 요건별로 커밋: c5285c7(2026-11-22-01), 1c61b13(TODO75).
  - 변경 요약 `.offline-cache/notes-20261124.md`: `notes-20261119.md`를 바탕으로 20261119 미반입·20261118 기준 안내, 신규 항목 「[신규]」 표시. ORIGINAL 수신 시 WPF 변환 실패 → 폐쇄망 DB의 ORIGINAL 팝업 정리 필요(DB 25 스크립트는 미반입·개념 참고), 서버 검증(채점 규칙·활성 URL·글꼴 이름 형식)은 미반입이라 폐쇄망 서버 반영 여부 판단 필요, 미리보기 헤더 17px·글꼴 Text·Title 패밀리 확인 요청 기재.
  - 히스토리 번들 `bash scripts/export-git-history-bundle.sh -d 20261124`: 20261118 번들(RULES 2)에서 연속(main 6694d37 → 56ab25e, 14개 추가, 커밋 299), 민감값·제외 경로·트리 차이 점검 0.
  - 옵션 `-Date 20261124 -PreviousExport 20261118 -PreviousCommit 3e1a7ff -NotesFile .offline-cache/notes-20261124.md -GitHistoryDir .offline-cache/git-history-20261124 -VerifyBuild`(서버·DB 제외 기본). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 56·M 22·D 3(baseline f66e8ed 누적, RgstPop 제외), WPF 소스 99, 문서 206+CI 이미지 2, 히스토리 번들 5. npm 변경 없음(5-npm-ckeditor 미포함). 삭제 목록에 `ImageFillPopupView.xaml`·`.xaml.cs` 포함.
- 검증 · 20261006 NuGet 반입본만으로 오프라인 빌드(운영 설정), 폴더형 publish·단일 EXE(91,830,606 Byte). TAR 4개 SHA256 OK, TGZ SHA256 `bded287c9afd88b95d8396234217d6f6b619e94ce6a7ad5b3ef1cb8052a7fb0c` 일치(24,927,989 Byte). 목록에 서버·`db/`·RgstPop·MockSso·Popup.slnx·EXE·PDB 0건, `popupLayout.ts`·`PopupFooter.tsx`·`DevEscapeHotkey.cs`·레이아웃 가이드·CI 이미지 포함, README-IMPORT 기준 커밋 1c61b13·직전 20261118(3e1a7ff).
- 미완료 · 폐쇄망 반입·적용 미실행.
- 상태 · 반입본 생성·검증 완료(`offline-export/20261124`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.
- 보완(2026-11-23 재생성): 반입 문서의 Word·PDF·Excel 산출물이 원본 계약서보다 오래된 상태(Word·PDF 11-11, Excel v3.9 11-17)임을 확인해 산출물을 최신화(2026-11-23-03, 5d41089)하고 같은 날짜로 다시 생성. 변경 요약 문서 항목에 `WPF_SPEC_v3.10.xlsx`(v3.9 대체)·계약서 Word·PDF 재생성 추가. 히스토리 번들은 같은 날짜로 재생성(문서 커밋은 번들 범위 밖이라 main 56ab25e 동일). 옵션은 같고 `-Force` 추가, CI 이미지 블록은 생성 후 원복. 구성 동일(웹 A 56·M 22·D 3, WPF 99, 문서 206+CI 2, 번들 5), 삭제 목록에 `WPF_SPEC_v3.9.xlsx` 추가. 검증: 오프라인 운영 빌드·단일 EXE(91,830,606 Byte), TAR 4개 SHA256 OK, TGZ SHA256 `2cd19a36353a38eb44ad0bca010d2acb4076afcd4047f63ca20cfbfd34f403ad` 일치(24,951,495 Byte), 반입 PDF가 저장소 파일과 동일, README-IMPORT 기준 커밋 5d41089. 이전 생성의 검증 폴더 삭제. 폐쇄망 적용 미실행.
- 보완(2026-11-23 2차 재생성): TODO28 사용자 지정 글꼴 가이드 추가(2026-11-23-04, 069be2f)를 포함하도록 같은 날짜로 다시 생성. 변경 요약 TODO28 항목에 가이드 반영 문구 추가. 히스토리 번들 재생성(20261118 번들에서 연속, main 6694d37 → bbea8b0, 15개 추가, 커밋 300, 점검 0). 구성 동일(웹 A 56·M 22·D 3, WPF 99, 문서 206+CI 2, 번들 5). 검증: 오프라인 운영 빌드·단일 EXE(91,830,606 Byte), TAR 4개 SHA256 OK, TGZ SHA256 `358f66c35405f2e94c2bee3a3d81fff559e201b0cd9c2242169469fcc244ff7b` 일치(24,955,351 Byte), 반입 `guideData.ts`에 `registerPopupRichFonts` 포함, README-IMPORT 기준 커밋 069be2f. 이전 검증 폴더 삭제. 폐쇄망 적용 미실행.
- 보완(2026-11-23 3차 재생성): 가이드 함수 목록 누락 보강(2026-11-23-06, 718a051)과 TODO61 최소·최대값 문서(2026-11-23-05, e120c78·dbc5afb·71dd65b, 코드 대조 1eca966)를 포함하도록 같은 날짜로 다시 생성. 변경 요약 문서·TODO28 항목 보완. 히스토리 번들 재생성(main 6694d37 → 5701e97, 16개 추가, 커밋 301, 점검 0). 구성 동일(웹 A 56·M 22·D 3, WPF 99, 문서 206+CI 2, 번들 5). 검증: 오프라인 운영 빌드·단일 EXE(91,830,606 Byte), TAR 4개 SHA256 OK, TGZ SHA256 `ddac4677eb7d3650848b9995c31c139156b21bd52f1d74fde9e566038c223d38` 일치(24,961,914 Byte), 반입본에 61 최소·최대 절과 가이드 추가 함수 포함, README-IMPORT 기준 커밋 1eca966. 이전 검증 폴더 삭제. 폐쇄망 적용 미실행.

## 2026-11-23-01 — dev: TODO75 개발 빌드 탈출키 추가

- 이유 · 개발 빌드 테스트 중 Overlay·영상 시청 기준·화면 출구 없는 팝업 조합에서 Alt+F4도 막혀 앱을 빠져나올 수단이 없어, 개발 빌드에만 강제 종료 수단이 필요.
- 변경 · 개발 빌드(`POPUP_EXTERNAL_CONFIG`)에서 전역 단축키 `Ctrl+Alt+Shift+Q`를 메시지 전용 창에 `RegisterHotKey`로 등록하고, 누르면 트레이 `종료`와 같은 `App.ExitAgent`(닫기 제한 해제·닫힘 결과 보관 후 종료)를 호출한다. 운영 빌드는 `#if`로 등록 코드가 없고 `BuildProfile.AllowsDevEscapeHotkey=false`다. 다른 프로그램이 같은 조합을 쓰면 등록하지 않고 Debug 출력만 남긴다. WPF README·ALL/AGENT 사양서·설계 75에 반영.
- 주요 파일 · `popup-frameWork/Popup/Services/DevEscapeHotkey.cs`(신규), `App.xaml.cs`, `Services/BuildProfile.cs`, `popup-frameWork/README.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/design/75_WPF_개발운영_빌드설정분리_TODO.md`.
- 검증 · Debug·Release 빌드 경고·오류 0. Debug `popupSample.exe -Demo` 실행 후 키 입력(keybd_event)으로 종료 코드 0 확인. Release는 같은 입력에 종료하지 않음 확인. Overlay·영상 팝업이 열린 상태의 실화면 종료와 BehaviorTests 재실행은 하지 않았다.
- 상태 · 커밋·원격 반영.

## 2026-11-22-01 — 팝업 편집·채점·활성화 정합성 보완 및 ORIGINAL 이미지 모드 삭제

- 이유 · 팝업 전환 중 이전 데이터가 저장될 수 있고, 제목만 수정해도 비채점 주관식이 채점 대상으로 바뀌는 문제를 확인했다. 미디어 활성화 조건과 이미지 표시 모드도 웹·서버·WPF에서 일치시킬 필요가 있었다.
- 변경 ·
  - 웹 편집기는 요청한 팝업과 조회를 마친 폼의 ID가 일치해야 저장할 수 있다. 다른 팝업의 조회가 실패한 경우에도 이전 폼의 저장을 차단한다.
  - 웹·서버에서 채점 문항은 각 1점으로 계산하고 비채점 주관식을 저장·재조회할 때 채점 여부를 보존한다. 비채점 문항은 만점과 통과 점수 상한에서 제외한다.
  - 웹 공통 문항 편집기에서도 가변 배점 옵션과 입력을 삭제했다. 관리자 등록·단독 편집기·샘플은 채점 문항 수로 만점을 계산한다. 명시한 2점 배점과 비채점 객관식은 공통 검증에서 거절하며, 비채점 주관식을 객관식으로 변경하면 1점 채점 문항으로 전환한다. 사용 가이드와 인계 문서에 같은 규칙을 반영했다.
  - 웹·서버에서 활성 IMAGE·VIDEO 저장 시 URL을 검사하고, 서버의 별도 활성화 경로에서도 저장된 URL을 검사한다. 비활성 초안은 URL 없이 저장할 수 있다.
  - 웹·서버·WPF에서 ORIGINAL 모드 선택·처리와 전용 WPF 뷰를 제거하고 인터페이스 사양 및 예제를 갱신했다.
  - 만점형·참여형·커트라인형과 영상 퀴즈의 등록·수정에는 채점 문항이 최소 1개 필요하다. 비채점 주관식만 있으면 관리자 웹과 서버에서 저장을 차단한다. 3117 등록·수정은 같은 조건에서 `$.questions`에 `MISSING_REQUIRED`를 반환한다. WPF Demo 저장 JSON 검증기와 옵션별 예제에도 반영했다.
- 주요 파일 · `PopupEditorDialog.tsx`, `popupQuizRule.ts`, `PopupQuestionEditor.tsx`, `PopupService.java`, `PopupQuestionRules.java`, `PopupMapper.xml`, `PopupFactory.cs`, `docs/interfaces/WPF/`, `scripts/PopupWindowTests/Program.cs`.
- 검증 · 웹 타입 검사 및 편집기 33건·이미지 미리보기 48건·데이터 변환 78건·공통 미리보기 226건 통과. 서버 3개 모듈 테스트 279건 통과, 9건 건너뜀. WPF 빌드 및 회귀 검사 650건 통과. 유지한 두 이미지 모드에서 정상 PNG 표시와 전송 중단 시 오류 표시를 확인했다.
- 후속 검증 · 웹 타입 검사와 브라우저 검사 176건(단독 문항 편집기 등 80건, 관리자 등록 33건, 공통 샘플 63건) 통과. Edge의 CSS 정렬값 표기에 의존하던 샘플 검사는 버튼의 실제 왼쪽 위치를 비교하도록 수정했다.
- 채점 문항 필수 검증 · 웹 타입 검사 및 브라우저 180건(관리자 등록 36, 문항 편집기 등 81, 공통 샘플 63) 통과. 서버 3개 모듈 281건 통과·9건 건너뜀. 별도 로컬 Oracle XE 롤백 테스트에서 혼합 문항 저장·재조회, 비채점 문항만 남긴 수정 거절, 기존 문항 보존을 확인했다. 3117 등록·수정 오류 시 매퍼 호출 0건을 확인했다. WPF 동작 검사 1,642건(3117 예제 포함)과 창 검사 650건 통과.
- 정합성 보완(2026-11-23) · 서버 조회 조립이 저장된 ORIGINAL을 그대로 내려 WPF 변환이 실패하고 관리자 웹은 ADAPTIVE로 표시하는 불일치를 확인했다. ORIGINAL은 변환하지 않고 삭제하기로 하고 `db/oracle/25_delete_original_image_popups_oracle.sql`을 추가했다(IMAGE + ORIGINAL 팝업과 응답·API 로그·결과 영수증·전달 건 삭제, 나머지는 CASCADE). 정책 POL-04·POLICY의 삭제된 `ImageFillPopupView` 링크, 인터페이스 사양서의 채점 문항 보장 서술(저장 검증 완료·조회 검증 잔여로 분리)과 변경 날짜(11-21 → 11-22)를 고쳤다. WPF README·옵션 가이드 2종·미리보기 정합 문서·개발 가이드·도메인 모델 주석·서버 샘플 기본값 YAML 주석·Excel 생성 스크립트의 ORIGINAL 설명을 삭제했다. 분리 전 비교 기준 `verify-popup-transform-64-legacy.ts`, 설계·검토 이력 문서, 거절 확인 테스트의 ORIGINAL은 유지했다.
- 정합성 보완 검증 · 로컬 XE(POPUP)와 원격 개발 DB에서 25 스크립트 실행: 두 곳 모두 대상 0행·삭제 0행·잔여 0(IMAGE 팝업 없음). 웹 타입 검사 통과. 서버·WPF는 주석·문서만 바뀌어 재실행하지 않았다. Word·PDF·Excel 산출물은 재생성하지 않았다.
- 상태 · 커밋·원격 반영. 원격 개발 Oracle 연동 검증은 수행하지 않았다. `application-local.yml` 영상 경로와 `zero-rule-server/popup-videos/`는 로컬 전용으로 커밋 대상이 아니다.

## 2026-11-19-11 — dev: TODO61-22 팝업 레이아웃 가이드 추가

- 이유 · 웹 미리보기와 WPF의 레이아웃 수치가 공통화(TODO61-21)로 정리되어, 영역·수치를 캡처 위에 표시한 가이드로 한곳에서 확인할 필요가 있음.
- 변경 ·
  - `scripts/verify-popup-parity.cjs` 6단계 추가: 웹 흰 판 캡처에 헤더·본문 여백·푸터·버튼 영역과 글자 번호(크기/굵기 조합별, 푸터 글자는 별도)를 SVG로 표시한 `<ID>.guide.png`, 유형별 번호표(웹·WPF 실측) `guide-figures.md` 생성.
  - `docs/design/61_POPUP_LAYOUT_GUIDE.md` 작성: 다시 만들기 방법, 공통 창 구조 표(값·웹 상수·WPF 선언), 푸터 배치 규칙, 유형별 그림 7종과 번호표, 알려진 차이, 레이아웃 변경 절차. 그림·나란히 캡처 14장은 `docs/design/61_popup_layout_guide/`.
  - 기능 목차·UI 기본값 사양·TODO61(61-22)·활성 작업에 연결.
- 주요 파일 · `scripts/verify-popup-parity.cjs`, `docs/design/61_POPUP_LAYOUT_GUIDE.md`, `docs/design/61_popup_layout_guide/`, `docs/design/README.md`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `verify-popup-parity.cjs` 54건 통과, 가이드 그림 육안 확인. 코드 동작 변경 없음.
- 미실행 · 폐쇄망 배율·전역 CSS 환경 캡처.
- 상태 · 원격 반영.

## 2026-11-19-10 — dev: TODO28 웹 400=Light 매핑과 WPF 굵기 대조 확인 항목 추가

- 이유 · 폐쇄망 전역 CSS가 같은 `font-family` 아래 400 → Light, 700 → Bold 파일을 선언하고 있어, 웹(일반 = Light)과 WPF(굵기 400으로 패밀리 안 서체 선택)의 일반 글자 굵기가 Windows 패밀리 구성에 따라 달라질 수 있음.
- 변경 · TODO28 후속 §14 구현 시 확인할 사항에 WPF 패밀리 구성 확인 명령(PowerShell)과 구성별 판단표(Light·Bold만 / Light·Regular·Bold / Light 별도 패밀리) 추가. 코드 변경 없음.
- 주요 파일 · `docs/design/28_TEXT_FONT_EDITING_TODO.md`.
- 검증 · 문서 변경만. 폐쇄망 확인은 미실행.
- 상태 · 원격 반영.

## 2026-11-19-09 — dev: TODO61-21 미리보기 레이아웃 공통화

- 이유 · 웹 미리보기와 WPF의 버튼·푸터·여백이 거의 같아져, 같은 값·모양을 한곳에서 관리하고 TODO61-20 실측 차이 2건을 WPF 기준으로 정합성 보완.
- 변경 ·
  - 웹 `popupLayout.ts` 추가: `POPUP_LAYOUT`(창 여백·헤더·본문·푸터·버튼 수치), `POPUP_COLORS`(버튼·테두리·설명 색). `imagePreviewLayout.ts`·`popupPreviewDialogLayout.ts`·`AspectVideoArea.tsx`·`PopupPreview.tsx`의 직접 기재 값을 대체.
  - 웹 `PopupFooter.tsx` 추가: `PopupFooter`(WPF FooterArea 배치)·`PopupFooterButton kind="primary|secondary|submit"`. `PopupPreview`의 일반·설문 푸터 두 분기를 하나로 합침. 푸터 안 체크박스 MUI 기본 여백 제거로 WPF와 글자 위치 일치.
  - TEXT 서식 본문이 `PopupRichBlocks`(`paragraph="div"`)를 쓰도록 중복 렌더링 제거.
  - 콘텐츠 제목 유형별 표(`CONTENT_TITLE_SX`), 설문·퀴즈 제목 굵기 800 → 600. 설문 푸터 좌우 24 → 28, 응답 진행 문구 13 → 12.
  - WPF: `FooterActionButtonStyle`·`FooterSecondaryButtonStyle`(PopupStyles.xaml), `SurveyFooterSubmitButtonStyle`(SurveyStyles V1·V2) 추가, 푸터·본문 제출 버튼의 직접 `Height`·`Padding` 제거. 결과 안내창 `ActionButtonStyle` 44 유지.
  - 문서: TODO61-21 등록, UI 기본값 사양·비교 문서·컴포넌트 이식 파일 목록·활성 작업 갱신, 반영 후 실측 `docs/reviews/TODO61-20_popup_ui_parity/MEASURES_61-21.md`.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/popupLayout.ts`·`PopupFooter.tsx`·`PopupPreview.tsx`·`PopupRichBlocks.tsx`·`imagePreviewLayout.ts`·`popupPreviewDialogLayout.ts`·`AspectVideoArea.tsx`, `popup-frameWork/Popup/Views/Windows/PopupStyles.xaml`·`PopupWindow.xaml`·`PopupWindow.xaml.cs`, `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml`·`SurveyDesigns/SurveyStyles.V1.xaml`·`V2.xaml`, 문서.
- 검증 · 웹 `tsc`·eslint 오류 0, 하네스 13종 통과(preview-61 234 등). `verify-popup-parity.cjs` 54건 통과, 글자 대조 차이 8 → 1건(기존 기록 VIDEO+QUIZ 상단 제목). WPF 빌드 0/0, BehaviorTests 1,740·RichTextTests 116·RecoveryTests 255·ApiDemoTests 150 통과, PopupWindowTests는 `CheckCloseButtonAfterDisplayChange` 제외 602건 통과(해당 검사는 변경 전 코드에서도 현재 주 모니터 작업 영역 2561×1393에서 실패 — 환경 요인).
- 미실행 · 로그인 관리자 화면, 브라우저 확대·Windows 배율, 폐쇄망 실화면.
- 상태 · 커밋 8443080, 원격 반영. 폐쇄망 실화면 확인 대기.

## 2026-11-19-08 — docs: 활성 작업 P100 잔여 항목 분류

- 이유 · 활성 작업 표의 P100 다음 할 일("미체크 7건 확인")이 원본 문서 상태와 맞는지 정합성 확인.
- 변경 · 원본(20261030 WEB 표시 기본값·SERVER 정책 분리 TODO) 대조 결과 미체크는 3건: proto 저장 경로 유지 상시 원칙 1건(완료 대상 아님), 서버 명시값 거절·누락 기본값 적용과 정규화 후 재조회 2건(SERVER 구현 의존). P100 상태를 대기로 바꾸고 다음 할 일을 서버 대응 후 재조회 검증으로 정리.
- 주요 파일 · `docs/policies/ACTIVE_TASKS.md`.
- 검증 · 문서 대조만 수행(코드·테스트 변경 없음).
- 상태 · 원격 반영.

## 2026-11-19-07 — dev: TODO61-20 팝업 UI 기본값 웹·WPF 캡처·실측

- 이유 · 팝업 UI 기본값 사양(61_POPUP_UI_DEFAULTS_SPEC)의 수치를 같은 데이터의 관리자 미리보기·WPF 실측으로 확인할 필요가 있음.
- 변경 ·
  - `scripts/verify-popup-parity.cjs`: TEXT 560×750·좁은 폭 긴 제목/본문(나중에 보기·다시 보지 않기)·헤더/푸터 숨김·IMAGE(ADAPTIVE)·VIDEO·VIDEO+QUIZ 세트 추가(총 11). 미디어는 WPF Demo 파일을 웹에는 HTTP, WPF에는 로컬 경로로 전달. 같은 글자끼리 크기·굵기·패밀리·흰 판 기준 위치와 헤더 높이·주 버튼 크기·버튼 아래 간격을 대조해 `texts.md`·`texts.json` 생성, 헤더 제목·주 버튼·TEXT 본문 첫 줄은 자동 판정.
  - `scripts/PopupParityCapture`: 보이는 TextBlock·Run(서식 문단은 Inlines 글자, 단일 Run은 Run 값)과 헤더·본문·푸터·버튼 상자를 기록, 지연 레이아웃 대기 보강.
  - 결과 반입: `docs/reviews/TODO61-20_popup_ui_parity/`(나란히 캡처 11장, MEASURES.md, measures.json, README). 사양·TODO61·활성 작업에 결과 연결.
- 결과 · 일치: 헤더 40·제목 17/600, 주 버튼 118×34(제출 132×34)·글자 14, 버튼 아래 15(TEXT 560×750 포함 — 61-18의 폐쇄망 약 15px 차이는 로컬 컴포넌트 기준 미재현), TEXT 본문 15, 선택지. 차이(미수정, 결정 대기): SURVEY·QUIZ 콘텐츠 제목 굵기 웹 800/WPF 600, 설문·퀴즈 푸터 응답 진행 문구 웹 13px·왼쪽 24/WPF 12·왼쪽 28. VIDEO+QUIZ 상단 제목 차이는 기존 기록 항목.
- 주요 파일 · `scripts/verify-popup-parity.cjs`, `scripts/PopupParityCapture/Program.cs`, `docs/reviews/TODO61-20_popup_ui_parity/`, `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `verify-popup-parity.cjs` 54건 통과(기존 22건 포함), 캡처 육안 확인(IMAGE·VIDEO+QUIZ). 한계: WPF 영상(WebView2)은 캡처에 그려지지 않고 영상 높이는 메타데이터 전 16:9.
- 미실행 · 등록 편집기(PopupQuestionEditor·PopupRichTextEditor) 비교, 브라우저 확대·Windows 배율, 로그인 관리자 화면, 폐쇄망.
- 상태 · 커밋 5fd206a, 원격 반영. 차이 2건 반영 여부·편집기 비교·폐쇄망 대기.

## 2026-11-19-06 — dev: TODO28 폐쇄망 사용자 지정 폰트 이름 직접 전달

- 이유 · 폐쇄망 회사 글꼴(Text·Title)을 서식 본문에 쓰기 위해 기존 4개 글꼴 ID 외에 Windows 글꼴 패밀리 이름을 그대로 저장·전달할 필요가 있음(TODO28 후속).
- 변경 ·
  - 이름 규칙(웹·서버·WPF 공통): 1~64자, 앞뒤 공백 없음, 제어 문자와 CSS 목록·경로·URI 문자(`, ; : ' " \ / < > { } ( ) # & = ? * |`) 제외. 기존 4 ID는 그대로 호환.
  - 관리자 웹: `registerPopupRichFonts`(family = 저장할 Windows 패밀리 이름, css = 전역 `@font-face` 별칭)·`richFonts`·`isRichFontName` 추가. 편집기·서식 패널·미리보기가 등록 글꼴을 쓰고, 저장 데이터의 미등록 이름은 '(미등록)' 선택지로 재편집 시 보존. 붙여넣은 미등록 CSS 글꼴은 기존처럼 제외.
  - 서버: `PopupRichText.FONT_NAME`/`isFont`로 형식만 검증(허용 목록·설치 여부 미확인, 값 변경 없음).
  - WPF: 이름을 `이름, 기본 글꼴(SystemFonts.MessageFontFamily)`로 적용해 미설치 시 기본 글꼴과 같은 모양으로 표시(WPF 기본 대체만 쓰면 폭이 141.37 대 146.84로 달랐음). 형식이 틀린 값은 그 구간만 기본 글꼴. Demo 저장 검증도 같은 규칙.
  - 반영 순서: 서버 → WPF → 관리자 웹(글꼴 등록). 구버전 관리자 웹은 새 이름을 재편집 때 지우고, 구버전 서버는 거부, 구버전 WPF는 기본 글꼴로 표시.
  - 기존 테스트 정합성 보완: `RichTextTests`의 `CollapseHeaderShownAbove` 호출(2026-11-18 d4cd3ef로 설명 인자 삭제)과 선택지 글자 크기 기대값(2026-11-17 8a96d3b, 본문-2)이 현재 코드와 달라 실패하던 2건을 현재 동작 기준으로 갱신. 로컬 전용 `Popup.BehaviorTests`(Git 제외)의 글꼴 검사도 새 규칙으로 갱신.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/popupRichText.ts`·`popupRichTextFormat.ts`·`PopupRichTextEditor.tsx`·`PopupRichTextMenu.tsx`, `zero-rule-server/.../popup/PopupRichText.java`·`PopupRichTextTest.java`, `popup-frameWork/Popup/Views/Contents/PopupRichText.cs`·`DemoOptionsWindow.cs`, `scripts/RichTextTests/Program.cs`, `scripts/verify-rich-text-49.cjs`·`-entry.tsx`, `docs/design/28_TEXT_FONT_EDITING_TODO.md`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`(§8.1)·`WPF_AGENT_SPEC.md`·`WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/Web/ADMIN_POPUP_EDITOR_TRANSFORM.md`·`POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/policies/POL-03.md`·`ACTIVE_TASKS.md`.
- 검증 · 웹 `tsc` 통과, 변경 파일 eslint 오류 0(기존 경고 1건 유지). 하네스 rich-text-49 94건(신규 [28] 10건), survey-rich-text-55 74, preview-61 234, guide-registry 311, guide-render 31, common-sample-69 63, transform-64 78, quiz-option-byte-73 44건 통과. 서버 `PopupRichTextTest` 11건 포함 popup 테스트 실패 0. WPF 빌드 경고·오류 0, RichTextTests 116(신규 이름 적용·형식 오류·미설치 시 기본 글꼴 폭 일치), BehaviorTests 1,740, PopupWindowTests 651, RecoveryTests 255, ApiDemoTests 150건 통과.
- 미실행 · 로컬 서버 HTTP 저장·재조회 왕복, 관리자 웹 실화면, 인터페이스 계약 Word·PDF·Excel 재생성, 폐쇄망 실제 글꼴 Text·Title 패밀리 이름·400/700 표시.
- 상태 · 커밋 7fba333, 원격 반영. 폐쇄망 글꼴 확인 대기.

## 2026-11-19-05 — dev: TODO61-19 미리보기 헤더 글자 크기 수정

- 이유 · 폐쇄망 theme의 `MuiTypography` root `&.MuiTypography-body1`(12px) 규칙이 미리보기 헤더 제목의 `sx.fontSize`보다 선택자 우선순위가 높아 기본 17px 헤더가 12px로 표시됨.
- 변경 · 공통 `PopupPreview` 헤더 제목의 글자 크기를 `sx['&&'].fontSize`로 옮겨 우선순위를 올림(값은 `headerFontSize ?? 17` 그대로). 미리보기 하네스에 폐쇄망 전역 body1 12px 규칙을 재현한 테마 전환을 추가하고, TEXT·IMAGE·VIDEO·SURVEY·QUIZ·VIDEO+QUIZ × 기본 17/명시 14·22에서 인라인·실제 크기 모달 헤더 Computed `font-size`, 전역 규칙 활성(본문 body1 12px), `showHeader=false` 숨김을 검사.
- 주요 파일 · `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-preview-61-entry.tsx`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증 · `verify-popup-preview-61.cjs` 234건 통과(수정 전 코드로 되돌리면 `[61-19] TEXT header 17px` 검사가 인라인·모달 12px로 실패함을 확인). `tsc --noEmit` 통과, 변경 파일 eslint 오류 없음, `verify-popup-parity.cjs` 22건 통과. 폐쇄망 실화면 확인은 미실행.
- 상태 · 커밋 0984c11, 원격 반영. 폐쇄망 반입·실화면 확인 대기.

## 2026-11-19-04 — doc: TODO28 폐쇄망 사용자 지정 폰트 이름 직접 전달 추가

- 기존 TODO28에 웹 전역 CSS 굵기 매핑, 폐쇄망 웹의 별칭·Windows 패밀리 설정, 기존 4개 ID 호환 및 서버·WPF 처리 범위를 기록했다.
- Text·Title의 실제 WPF 패밀리와 400/700 서체 확인, 저장·조회·재편집·표시 왕복, 구버전 배포 순서를 검증 항목으로 등록했다.
- 현행 코드와 계약을 정적으로 대조했다. 기능 구현·테스트 실행·폐쇄망 글꼴 실측은 대기 중이다.

## 2026-11-19-03 — doc: TODO61-20 팝업 UI 기본값 사양 및 캡처 검증

- 이유 · 관리자 웹 편집기·미리보기와 WPF 팝업의 영역별 UI 기본값을 한 문서에서 확인할 수 있도록 정리.
- 변경 · 글꼴 크기·패밀리, margin/padding, 영역·입력·버튼 치수와 적용 조건을 정리하고 기존 WPF 공지·영상·설문 캡처를 본문에 연결했다. 동일 데이터 웹·WPF 실측 및 캡처 회귀를 TODO61-20과 활성 작업에 등록했다.
- 주요 파일 · `docs/design/61_POPUP_UI_DEFAULTS_SPEC.md`, TODO61, 기능 목차, 활성 작업.
- 검증 · 기준 커밋 정적 대조와 기존 이미지 경로 확인. 웹·WPF 신규 실행, 빌드, 폐쇄망 실화면 대조는 대기.

## 2026-11-19-02 — doc: TODO61-19 폐쇄망 미리보기 헤더 글자 크기

- 이유 · 폐쇄망 전역 `body1` 규칙으로 관리자 미리보기 헤더가 12px로 표시됐다.
- 변경 · 헤더 제목의 `&&` 적용 범위와 기본 17px·명시값 확인 기준을 TODO61-19 및 활성 작업에 등록했다.
- 검증 · Git 기준 `PopupPreview.tsx` 정적 대조 및 폐쇄망 DevTools 관찰 기록. 코드 적용·타입 검사·빌드·실화면 재검증 대기.

## 2026-11-19-01 — doc: TODO61-18 설문·텍스트 푸터 하단 여백 통일

- 폐쇄망 화면에서 관찰한 버튼 아래 여백 차이와 푸터 최소 64·좌우 28·버튼 아래 15 기준을 기록했다. 줄바꿈 시 푸터가 위로 확장되고 버튼은 하단에 정렬되도록 웹·WPF 수정 범위와 회귀 검증 조건을 추가했다.
- TEXT 560×750에서 보고된 웹 미리보기 하단 약 15px 차이를 재현 조건으로 추가했다. 외곽·패널·푸터 높이 및 버튼 하단 간격을 따로 측정한다.
- 추가 DevTools 관찰 · 상하 패딩 0px인 인라인 푸터의 계산 높이도 64px이었다. 버튼 하단 간격과 패널 높이를 구분해 기존 약 15px 차이의 원인을 확인한다.
- 문서 등록. 후속 구현과 실화면 검증은 대기 중이다.

## 2026-11-18-13 — docs: 20261119 반입본 생성

- 이유: 2026-11-18 작업분(TODO61-18 푸터 버튼·높이, TODO60 미리보기 스크롤바 진동 방지, 20261110 후속 6~8, 편집기 라벨·서식 버튼 옵션)을 폐쇄망에 반입하기 위해 다음 날짜(20261119)로 반입본 생성. 직전 반입본 20261118은 폐쇄망 적용 확인.
- 변경: `offline-export/20261119/`(기준 커밋 63a7c03, 직전 20261118/3e1a7ff). 웹 A 54·M 22·D 3(baseline f66e8ed 누적, RgstPop 제외), WPF 소스 100, 4-docs 177(비교 이미지 `docs/reviews/TODO61-18_footer_button_size/` 7개·CI 이미지 2개 포함), 9-git-history(20261118 번들 main 6694d37 → 96ac991, 9개 추가, 민감값 점검 0건). 서버·DB·npm은 3e1a7ff 이후 변경이 없어 넣지 않음. 새 삭제 0개. 변경 요약은 README-IMPORT.md에 반영. CI 이미지는 생성 시에만 스크립트에 복사 블록을 넣고 원복.
- 검증: 묶음 tar 4개 SHA256 OK, 통합 TGZ SHA256 025d941e…1722(22,827,037 Byte) 일치.
- 미완료: 폐쇄망 반입·적용 미실행. WPF 단일 EXE 빌드는 이번 생성에서 하지 않음(폐쇄망에서 `scripts/build-wpf-offline.ps1`로 빌드).
- 상태: 커밋·원격 반영.
- 후속(2026-11-23): 20261119는 폐쇄망에 반입하지 못해 `offline-export/20261119/`와 히스토리 번들 `.offline-cache/git-history-20261119/`를 삭제했다. 해당 변경분은 다음 반입본에 20261118(3e1a7ff) 기준으로 함께 포함하며, 변경 요약 `.offline-cache/notes-20261119.md`는 다음 반입 요약의 바탕으로 남겼다.

## 2026-11-18-12 — dev: 60 미리보기 동영상+퀴즈 스크롤바 진동 방지

- 이유: 폐쇄망(1920×1080) 우측 미리보기 높이 600px 부근에서 VIDEO+QUIZ 미리보기의 세로 스크롤바가 무한 반복으로 생겼다 없어지는 이슈. 웹 `AspectVideoArea`가 너비로 영상 높이를 계산하면서 WPF의 진동 방지(`RecordAspectWidth`)가 없어, 넘침 경계 높이(약 4~6px 범위)에서 스크롤바 표시 → 너비 감소 → 높이 감소 → 스크롤바 숨김이 매 프레임 반복됨. headless Edge에서 폭 6종 × 문항 1·2개 모두 재현.
- 변경: `AspectVideoArea.tsx`에 WPF와 같은 너비 이력 규칙 `recordAspectWidth`·`SCROLLBAR_WIDTH_TOLERANCE`(32px) 추가. 직전 너비로 스크롤바 폭 이내 되돌아오면 높이 계산 너비를 유지하고, 큰 너비 변화는 다시 계산. 가이드 공지, TODO60 후속 기록. preview-61 진입점에 호스트 크기 지정(`window.hostSize`) 추가.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/AspectVideoArea.tsx`, `guide/guideNotices.ts`, `scripts/verify-popup-preview-61{.cjs,-entry.tsx}`, `docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md`.
- 검증: 수정 후 재현 조건 12건 모두 전환 없음. preview-61 195(경계 높이 안정성 2폭·큰 너비 변화 재계산 검사 추가, 수정 전 코드에서 실패 확인)·completion-ux-43 82·common-sample-69 63·image-preview 54·survey-rich-text-55 74·guide-render 31, 웹 `tsc --noEmit`·eslint 통과.
- 미완료: 폐쇄망 1920×1080 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-18-11 — dev: TODO61-18 푸터 버튼 34·푸터 높이 64 웹·WPF

- 이유: 버튼 높이 32·34·36과 푸터 높이 80·72·64·56을 실제 WPF 화면으로 비교한 결과에 따라 버튼 34, 푸터 64(버튼 위아래 15)로 확정. 기존 푸터는 버튼 아래 여백(27)이 위(19)보다 넓었음.
- 변경:
  - WPF: 푸터 버튼 3종·본문 제출 버튼 높이 34. `FooterRow` 80 → 64(`MinHeight` 64, 푸터 숨김 시 0), `FooterArea` 여백 28,8,28,16 → 28,15,28,15. VIDEO 푸터는 시청 진행 문구 때문에 자동 높이(최소 64). 결과 안내창 `ActionButtonStyle` 44 유지.
  - 웹: `FOOTER_BUTTON_HEIGHT` 34, `POPUP_FOOTER_HEIGHT` 80 → 64(IMAGE 권장 창 크기 계산 포함), 일반·설문 푸터 위아래 15·최소 64. IMAGE 푸터를 고정 높이에서 최소 높이로 바꿔 좁은 폭·확대 배율 줄바꿈 잘림 해소.
  - 비교 이미지 6장과 설명을 `docs/reviews/TODO61-18_footer_button_size/`에 추가(반입본 4-docs에 포함). 사양 `POPUP_INTERFACE_SPEC.md`·`WPF_POPUP_ALL_SPEC.md`, TODO61-18 후속, 활성 작업, 가이드 공지 갱신.
  - 검사: PopupWindowTests `CheckFooterButtonHeight61_18`에 푸터 행 64·내용 수용 검사 추가, BehaviorTests 제출 높이 34·FIT_TO_IMAGE 창 높이 318 → 302, preview-61 버튼 34·푸터 64·IMAGE 잘림 예외 제거, image-preview 크롬 418 → 402.
- 주요 파일: `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml(.cs)`, `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml`, `zero-rule-web/main/src/features/PopupcommonComponent/{PopupPreview.tsx,imagePreviewLayout.ts,guide/guideNotices.ts}`, `scripts/{PopupWindowTests/Program.cs,verify-popup-preview-61.cjs,verify-image-preview.cjs}`, `docs/reviews/TODO61-18_footer_button_size/`.
- 검증: 같은 데이터 실측 웹·WPF 모두 ‘나중에 보기’ 120.9×34, ‘확인’·‘바로가기’ 118×34, ‘제출’ 132×34. WPF 빌드 경고·오류 0, PopupWindowTests 595(`CheckVideoQuizAspect60` 제외)·BehaviorTests 1,740 통과. 웹 `tsc --noEmit`·eslint, preview-61 192·image-preview 54·completion-ux-43 82·common-sample-69 63·survey-rich-text-55 74·guide-render 31 통과.
- 미완료: `CheckVideoQuizAspect60`(주 모니터 1280×720 환경 제약)·폐쇄망 실화면 미실행. 반입본은 생성하지 않음(다음 반입본 생성 시 포함).
- 상태: 커밋·원격 반영.

## 2026-11-18-10 — dev: TODO61-18 푸터 버튼 높이 32 웹·WPF 통일

- 이유: TODO61-18 후속으로 ‘나중에 보기’와 ‘확인’·‘제출’ 버튼 높이를 32로 맞추고 WPF 실제 팝업에도 같은 크기를 적용하기로 결정.
- 변경:
  - WPF: `PopupWindow.xaml` 푸터 버튼 3종(`FooterLaterButton`·`FooterAuxCloseButton`·`FooterCloseButton`)과 `SurveyPopupView.xaml` 본문 `SubmitButton`에 높이 32·위아래 여백 0 지정. 결과 안내창(`PopupAlert`)과 공유하는 `ActionButtonStyle`(높이 44)은 변경하지 않음.
  - 웹: `PopupPreview.tsx`에 `FOOTER_BUTTON_HEIGHT`(32)를 두고 확인·바로가기·제출·나중에 보기·보조 닫기에 적용. 너비 하한·색·모서리 유지.
  - 사양 `WPF_POPUP_ALL_SPEC.md`, TODO61-18 후속 기록, 활성 작업, 가이드 공지 갱신.
  - 검사: PopupWindowTests `CheckFooterButtonHeight61_18` 추가, BehaviorTests 제출 높이 고정값 46→32, preview-61 높이 기대값 44→32.
- 주요 파일: `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml`, `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml`, `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx`, `guide/guideNotices.ts`, `scripts/PopupWindowTests/Program.cs`, `scripts/verify-popup-preview-61.cjs`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`.
- 검증: 같은 데이터 실측 웹·WPF 모두 ‘나중에 보기’ 120.9×32, ‘확인’·‘바로가기’ 118×32, ‘제출’ 132×32. WPF 빌드 경고·오류 0, PopupWindowTests 563(`CheckVideoQuizAspect60` 제외, 신규 33 포함)·BehaviorTests 1,740 통과. 웹 `tsc --noEmit`·eslint, preview-61 192·completion-ux-43 82·common-sample-69 63·image-preview 54·survey-rich-text-55 74·guide-render 31 통과.
- 미완료: `CheckVideoQuizAspect60`(주 모니터 1280×720 환경 제약)·폐쇄망 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-18-09 — dev: TODO61-18 미리보기 나중에 보기 버튼 크기 WPF 정렬

- 이유: 폐쇄망 VIDEO 실제 크기 미리보기에서 ‘나중에 보기’가 93.45 × 32px로 ‘확인’보다 작게 보이는 이슈(TODO61-18). 웹 미리보기가 크기 지정 없는 MUI 글자 버튼으로 그려 WPF `SecondaryActionButtonStyle`(최소 118 × 44)과 달랐음.
- 변경: `PopupPreview.tsx`에 WPF `SecondaryActionButtonStyle`과 같은 치수·모양의 `SECONDARY_FOOTER_BUTTON_SX`를 두고 일반·설문 푸터 ‘나중에 보기’와 설문 푸터 보조 ‘닫기’에 적용. 클릭 핸들러·표시 조건·‘확인’·‘제출’·WPF는 변경 없음. 가이드 공지 추가, TODO61-18 체크·구현 기록, 활성 작업 상태 진행.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx`, `guide/guideNotices.ts`, `scripts/verify-popup-preview-61.cjs`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: 같은 데이터 실측에서 웹·WPF 모두 ‘나중에 보기’ 120.9 × 44, ‘확인’·‘바로가기’ 118 × 44, ‘제출’ 132 × 46. 웹 `tsc --noEmit`·eslint 통과. preview-61 192(신규 34: 유형 6종 × 인라인·Dialog 크기·모양·배치·세로 정렬·겹침/잘림, 좁은 폭·확대 배율·푸터 글자 18, 표시 조합, 클릭 동작)·completion-ux-43 82·common-sample-69 63·image-preview 54·survey-rich-text-55 74·guide-render 31 통과.
- 확인된 기존 동작: IMAGE 푸터 높이 80 고정으로 좁은 인라인(520) + 푸터 글자 18 + 다시 보지 않기에서 줄바꿈 시 아래 잘림. 변경 전과 같은 결과라 이번 범위에서 수정하지 않음.
- 미완료: 폐쇄망 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-18-08 — doc: TODO61-18 나중에 보기 크기 및 푸터 회귀 검증

- 폐쇄망 미리보기에서 확인한 ‘나중에 보기’ 크기 차이와 WPF의 최소 너비 118·높이 44 기준을 기록했다. 유형별 인라인·Dialog와 WPF 비교, 좁은 폭·확대 배율·표시 및 잠금 조건 회귀를 등록했다.
- 문서 등록. 구현과 실행 검증은 대기 중이다.

## 2026-11-18-07 — dev: 문항 제목·설명 편집기 라벨·서식 버튼 숨김 적용

- 이유: 2026-11-18-06에 추가한 `hideLabel`·`hideFormatButton`을 문항 제목과 설명 편집기에 적용해 입력 영역을 간결하게 정리.
- 변경: `PopupQuestionEditor` 문항 제목 편집기, IS063 샘플·`PopupSampleEditor`·RgstPop `PopupEditorDialog`의 설명 편집기에 두 옵션 적용. 문항 제목 라벨은 문항별로 구분되도록 `N번 문항 제목(필수)`(화면 낭독기용)로 변경. 서식은 우클릭 패널로 지정. 가이드 공지·툴바 TODO 후속 기록 갱신. common-sample-69에 라벨·버튼 미표시·접근 이름 검사 추가.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx`, `sample/{IS063M02Sample,PopupSampleEditor}.tsx`, `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`, `guide/guideNotices.ts`, `scripts/verify-popup-common-sample-69.cjs`.
- 검증: 웹 `tsc --noEmit`·eslint 통과. common-sample-69 63·survey-rich-text-55 74·rgstpop-quiz-rule 25·question-template-picker 7·quiz-option-byte-73 44·guide-render 31·guide-registry 300·transform-64 78·rich-text-49 85 통과.
- 미완료: 로그인 관리자 화면·폐쇄망 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-18-06 — dev: PopupRichTextEditor 위 라벨·서식 버튼 숨김 옵션

- 이유: 편집기를 쓰는 화면마다 입력칸 위 라벨과 '서식' 버튼이 항상 표시되어, 화면 구성에 맞게 켜고 끌 수 있는 옵션이 필요.
- 변경: `PopupRichTextEditor`에 `hideLabel`(위 라벨 글자 숨김, 라벨은 `role=group`의 `aria-label`로 유지)·`hideFormatButton`('서식' 버튼 숨김, 일반·compact·한 줄 배치 공통) 추가. 둘 다 켜면 라벨 줄을 그리지 않음. 기본값 false로 기존 호출부 변경 없음. 서식은 우클릭·키보드 서식 패널·상단 툴바로 계속 지정. 가이드 props·실행기·공지, 인계 문서, 20261104 툴바 TODO 후속 기록 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupRichTextEditor.tsx`, `guide/{guideData.ts,guideRunners.tsx,guideNotices.ts}`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/design/20261104_PopupRichTextEditor_Toolbar_TODO.md`, `scripts/verify-rich-text-49{.cjs,-entry.tsx}`.
- 검증: 웹 `tsc --noEmit`·eslint 통과. verify-rich-text-49 85건(조합 6종의 라벨·버튼 표시, 라벨 줄 유무, 접근 이름, 버튼 숨김 시 우클릭 서식 패널), guide-render 31·guide-registry 300·survey-rich-text-55 74·common-sample-69 62·quiz-option-byte-73 44 통과.
- 미완료: 로그인 관리자 화면·폐쇄망 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-18-05 — dev: 20261110 후속 6 미첨부 영상 영역 자리 유지

- 이유: 2026-11-18-03에서 예시 표시 OFF일 때 미첨부 영상 영역 전체를 접도록 했으나, 영상을 첨부하는 순간 미리보기 배치가 크게 바뀌어 첨부 전에도 영역을 잡아 두는 편이 낫다고 판단.
- 변경: `PopupPreview` VIDEO·VIDEO+QUIZ는 URL 유무와 관계없이 영상 영역과 컨트롤 줄(`showControls` 기준)을 그린다. `FillVideoArea`·`AspectVideoArea`에 `showCaption`(기본 true)을 추가해 예시 OFF면 '영상 재생 영역' 문구만 숨기고 검정 영역 + 재생 아이콘은 유지(읽기 실패 문구는 항상 표시). 가이드 공지·props 설명·`ADMIN_POPUP_PREVIEW_COMPONENTS.md`·TODO 구현 기록 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/{PopupPreview,AspectVideoArea,InlinePopupPreview,PopupPreviewDialog}.tsx`, `guide/{guideNotices.ts,guideData.ts,guideRunners.tsx}`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-common-sample-69.cjs`.
- 검증: 웹 `tsc --noEmit`·eslint 통과. preview-61 148(미첨부 영역·재생 아이콘 유지, 첨부 전후 영역 위치·크기·컨트롤 동일)·completion-ux-43 82·common-sample-69 62·guide-render 31·guide-registry 297 통과.
- 미완료: 로그인 관리자 화면·폐쇄망 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-18-04 — dev: 20261110 후속 8 WPF 문항 자동 번호 삭제

- 이유: 문항 제목이 서식 편집기로 입력되면서 자동 번호(`01`·`02`)가 제목 서식과 어울리지 않고 통일성을 해쳐, 관리자 미리보기(2026-11-18-03)에 이어 WPF 실제 팝업에서도 제거하기로 확정.
- 변경: `SurveyPopupView.CreateQuestionCard`의 번호 열(Grid 2열 + 12 SemiBold 번호 TextBlock)과 `questionNumber` 인자를 삭제하고 제목 요소만 카드에 추가. 선택 안내 주석의 번호 참조 정리. QUIZ 미달 안내의 `틀린 문항: N번`(문항 순서 기준)은 유지. 사양(`WPF_POPUP_ALL_SPEC.md`·`WPF_AGENT_SPEC.md`)·TODO 후속 8·활성 작업 갱신. PopupWindowTests에 번호 TextBlock 미생성 검사 추가.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF/{WPF_POPUP_ALL_SPEC,WPF_AGENT_SPEC}.md`.
- 검증: WPF 빌드 경고·오류 0. BehaviorTests 1,740 통과. PopupWindowTests는 `CheckVideoQuizAspect60`을 뺀 30개 검사 530건 통과(신규 번호 검사 포함). `CheckVideoQuizAspect60`은 주 모니터가 1280×720으로 바뀐 환경에서 이번 변경을 되돌려도 같은 단계에서 실패해 환경 요인으로 판단. `verify-popup-parity.cjs`는 같은 이유로 WPF 창(720×820)이 화면 높이에 맞춰 줄어 흰 판 크기 비교에서 중단됐고, 생성된 QUIZ 나란히 이미지에서 웹·WPF 모두 번호 없이 같은 제목 위치를 육안 확인.
- 미완료: 1920×1080 이상 화면에서 `CheckVideoQuizAspect60`·parity 전체 재실행, 폐쇄망 실화면.
- 상태: 커밋·원격 반영.

## 2026-11-18-03 — dev: 20261110 후속 6~8 미리보기 예시 OFF·동영상+퀴즈 설명·문항 번호

- 이유: 폐쇄망 등록 미리보기에서 입력란이 없거나 빈 항목의 예시 문구와 미첨부 영상의 검정 영역·예시 컨트롤이 보이고, 인라인과 실제 크기 Dialog의 기준이 달랐다. 동영상+퀴즈는 서식 설명이 영상 아래(일반 문자열)와 퀴즈 머리말(서식)에 두 번 보였다. 미리보기 문항 제목 앞 자동 번호(`01`·`02`)는 제거하기로 확정.
- 변경:
  - 웹 미리보기: `InlinePopupPreview`·`PopupPreviewDialog`·`PopupPreview`에 `showPlaceholders`(기본 false) 추가. 예시 OFF면 빈 제목·설명·이미지 안내 문구를 숨기고, 영상 URL이 없으면 영상 영역·예시 재생 컨트롤 전체를 접는다. `PopupPreview` `hidePlaceholders`는 호환용으로만 유지. 가이드 실행기는 예시 표시를 켬. 가이드 공지·컴포넌트 props 설명 추가.
  - 동영상+퀴즈 설명(웹·WPF): 영상 아래 설명을 그리지 않고(내부 `showDescription` 미적용) 퀴즈 머리말에 한 번 표시(`descriptionBlocks` 서식 우선, 없으면 `description`, 빈 설명은 자리 없이 숨김). WPF는 `VideoPopupView.HideDescription()`, `SurveyPopupView.CollapseHeaderShownAbove(title)`(제목만 비교)·`CollapseEmptyDescription()`. 요청·저장 형식 변경 없음.
  - `SurveyPreview` 문항 제목 앞 자동 번호와 여백 제거.
  - 사양: `WPF_POPUP_ALL_SPEC.md`·`WPF_AGENT_SPEC.md`·`POPUP_INTERFACE_SPEC.md`·`ADMIN_POPUP_PREVIEW_COMPONENTS.md` 갱신. TODO 후속 6~8 체크·구현 기록, 활성 작업 상태 진행으로 변경.
  - 검증 도구: preview-61(예시 ON/OFF·첨부/제거·인라인/Dialog 일치), completion-ux-43(서식·빈 설명), common-sample-69(IS063 미첨부 영상 접힘), survey-rich-text-55·popup-parity(번호 노드 의존 제거), PopupWindowTests D3(설명 표시 규칙) 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/{PopupPreview,PopupPreviewDialog,InlinePopupPreview,SurveyPreview}.tsx`, `guide/{guideRunners.tsx,guideData.ts,guideNotices.ts}`, `popup-frameWork/Popup/Views/Contents/{VideoQuizPopupView.cs,VideoPopupView.xaml.cs,SurveyPopupView.xaml.cs}`, `scripts/PopupWindowTests/Program.cs`, `scripts/verify-*.cjs`.
- 검증: 웹 `tsc --noEmit`·eslint(변경 파일) 통과. 하네스 preview-61 152·completion-ux-43 82·common-sample-69 62·survey-rich-text-55 74·guide-render 31·guide-registry 297·popup-parity 22 통과. WPF 빌드 경고·오류 0, PopupWindowTests 585·BehaviorTests 1,740 통과.
- 미완료: 나란히 비교에서 WPF 실제 팝업은 아직 `01`·`02` 번호를 표시(제거 여부 결정 대기). VIDEO+QUIZ 웹·WPF 나란히 화면 비교, 로그인 관리자 화면·폐쇄망 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-18-02 — doc: 폐쇄망 팝업 표시 후속 TODO 추가

- 변경: 폐쇄망 등록 미리보기 예시 기본 OFF·영상 미첨부 영역 접기, 동영상+퀴즈 설명 웹·WPF 한 번 표시, 미리보기 문항 자동 채번 삭제 미진행을 기존 TODO와 활성 작업에 기록.
- 검증·상태: Git main 표시 경로 정적 확인. 문서 등록, 구현·빌드·실화면 검증 대기.

## 2026-11-18-01 — dev: WPF VIDEO 모서리 창 첫 화면 뒤 표시

- 이유: 저사양 환경에서 VIDEO 팝업의 모서리 4개가 본 창보다 먼저 보이는 현상. 모서리 창(`OpaqueWindowCorners`, 미리 그린 레이어드 창)은 본 창 표시(`IsVisibleChanged`) 즉시 나타나지만 본 창 첫 화면(WPF 렌더링·WebView2 초기화)은 늦게 그려지는 것이 원인.
- 변경: `OpaqueWindowCorners`가 본 창 `ContentRendered`(첫 렌더링 완료) 뒤에 모서리를 표시. 그 전의 표시 요청은 보류하고 숨김은 그대로 반영. 해제 시 이벤트 제거. `WPF_POPUP_ALL_SPEC.md` VIDEO 모서리 행에 표시 시점 추가.
- 주요 파일: `popup-frameWork/Popup/Views/Windows/OpaqueWindowCorners.cs`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`.
- 검증: 1코어 제한으로 표시 시점 측정(별도 스레드 1ms 간격으로 모서리 창 표시 확인, 수정 전후 번갈아 3회) — 수정 전 모서리 158~226ms·첫 화면 499~859ms(모서리가 약 300~640ms 먼저), 수정 후 모서리 580~587ms·첫 화면 574~581ms(첫 화면 뒤 약 5ms). WPF 빌드 경고·오류 0, PopupWindowTests 566·BehaviorTests 1740건 통과. 실제 저사양 PC·Horizon·다중 DPI 미확인.
- 상태: 커밋 / 원격 반영. 다음 반입본 대상(WPF 재빌드 필요).

## 2026-11-17-20 — dev: WPF 영상 영역 둥근 모서리 Clip

- 이유: 관리자 미리보기 영상 모서리 번짐(2026-11-17-19)과 같은 항목을 WPF에서 확인한 결과, VIDEO 팝업 영상 영역(`VideoContainer`, 1px #D1D5DB·Radius 8)의 네 모서리가 검정 직각으로 덮여 둥근 테두리가 보이지 않음. `ClipToBounds`는 사각형으로만 자르므로 사각형 영상 엔진(WebView2 문서 배경 #000·MediaElement)이 모서리 밖까지 그려지는 것이 원인. 설계 19 §6 공통 본문 Clip(2026-10-02)과 같은 유형으로, 영상 영역 안쪽은 그 범위에 포함되지 않았음.
- 변경:
  - `VideoPopupView.xaml`: `VideoSurface`에 `SizeChanged` 연결. `VideoPopupView.xaml.cs`: `UpdateVideoSurfaceClip` — WPF Border 안쪽 반경(CornerRadius - BorderThickness / 2 = 7.5)의 `RectangleGeometry`(Freeze)를 크기 변경 시에만 `VideoSurface.Clip`에 설정. 전체화면 진입(모서리 0)·복귀 때도 다시 맞춤.
  - `scripts/PopupWindowTests`: VIDEO+QUIZ 영상 영역 Clip 반경 7.5·크기 일치 검사 1건 추가.
  - `WPF_POPUP_ALL_SPEC.md` §3 외곽 표에 영상 영역 모서리 항목 추가. `WPF_AGENT_SPEC.md`는 해당 서술이 없어 검토만 함.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml`, `popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`.
- 검증:
  - 실제 화면 캡처(배율 100%, happyfit2.mp4 HTTP 영상, WebView2 경로, 재생 중): 수정 전 네 모서리 검정 직각, 수정 후 둥근 곡선.
  - 저사양 모의 CPU(2코어 제한 + WebView2 `--disable-gpu`, 재생 30초, 수정 전후 번갈아 3회): 본 프로세스+WebView2 합계 1코어 기준 평균 수정 전 11.7% / 수정 후 11.9%, WPF 프로세스 4.7% / 5.0% — 측정 오차 범위.
  - WPF Release 빌드 경고·오류 0, PopupWindowTests 566, BehaviorTests 1740, RecoveryTests 255, ApiDemoTests 150건 통과.
  - 확인 사항(이번 변경과 무관, 수정 전도 동일): WPF 소프트웨어 렌더링(`RenderMode.SoftwareOnly`)으로 강제하면 WebView2CompositionControl 영상이 검정으로 표시되고 소리만 남. GPU 없는 VM 등 WPF가 소프트웨어 렌더링으로 내려가는 환경에서 같은 증상 가능성 — 실제 저사양·Horizon 환경 미확인.
  - 미실행: 로컬 파일(MediaElement 경로) 화면 캡처, 확대 DPI, 실제 저사양 PC·Horizon.
- 상태: 커밋 / 원격 반영. 다음 반입본 대상(WPF 재빌드 필요).

## 2026-11-17-19 — dev: 61-17_미리보기영상영역모서리검정번짐_수정

- 이유: 관리자 미리보기 영상 영역(VIDEO+QUIZ 결합·단독 VIDEO)의 둥근 모서리 1px 회색 테두리에 검정이 번져 보이는 현상 확인. 영역 Box의 검정 배경이 기본값(`background-clip: border-box`)으로 테두리 아래까지 칠해지고, `overflow: hidden`으로 잘린 영상 가장자리 아래에도 깔려 안티앨리어싱된 모서리에서 두 번 섞이는 것이 원인.
- 변경:
  - `AspectVideoArea.tsx`: `AspectVideoArea`·`FillVideoArea` 영역 Box의 `bgcolor: '#000'` 제거. 검정은 한 겹만 둔다 — 영상이 있으면 video 자체 배경(#000)이 레터박스·로딩 전 검정을 맡고, 주소가 없거나 읽지 못하면 `VideoBlackLayer`(absolute, inset 0, #000)를 깐다. 원인·방식 주석 추가.
  - `scripts/verify-popup-preview-61.cjs`: VIDEO 영역 검사를 「영역 배경 투명 + 안쪽 검정 레이어 1개」로 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/AspectVideoArea.tsx`, `scripts/verify-popup-preview-61.cjs`.
- 검증: headless Edge(100%)로 같은 1px #D1D5DB·모서리 8 상자를 세 방식으로 그려 모서리를 확대 비교 — 기존(검정 border-box) 번짐, padding-box 적용은 테두리 쪽만 감소, 영역 배경 제거·검정 한 겹은 번짐 없음. 웹 tsc·eslint 통과, verify-popup-preview-61 126건, completion-ux-43 78건, popup-common-sample-69 62건 통과. 실제 영상이 있는 로그인 관리자 화면·확대 배율·폐쇄망은 미확인. WPF는 변경 없음.
- 상태: 커밋 / 원격 반영. 다음 반입본 대상.

## 2026-11-17-18 — 20261118 폐쇄망 반입본 생성(웹·WPF·문서, 서버·DB 제외)

- 이유: 반입 준비. 20261116 반입본은 반입하지 못해 삭제했으므로 직전 반입본 20261112(9113308) 기준으로 20261116 내용과 이후 변경 — 설문·퀴즈 선택지 32px·12px(OX 포함), 문항 제목 서식 편집기 상시 사용, 영역별 기본 글자 크기, 관리자 미리보기 WPF 정렬(TODO61-17), 응답 code 5 Byte, 백엔드 전달용 장애별 분기 정의서, TODO78 문서 체계 — 을 폐쇄망에 전달.
- 변경:
  - 변경 요약 `.offline-cache/notes-20261118.md`: `notes-20261116.md`를 바탕으로 맨 앞에 20261116 미반입·20261112 기준 안내, 신규 항목에 「[신규]」 표시. TODO73 OX 56·24 항목을 선택지 32·12(OX 포함)로 대체, TODO77 폐기 반영, 백엔드 확인 요청 3건(401 토큰 필터, 400 유지, ORA 예외 형식)과 Dialog Paper 전역 CSS 확인 요청 기재.
  - 히스토리 번들 `bash scripts/export-git-history-bundle.sh -d 20261118`: 직전 20261112 번들(RULES 2)에서 연속(main df4d1f0 → 4ba8e2d, 19개 추가, 커밋 282), 민감값·제외 경로·트리 차이 점검 0.
  - 옵션 `-Date 20261118 -PreviousExport 20261112 -PreviousCommit 9113308 -NotesFile .offline-cache/notes-20261118.md -GitHistoryDir .offline-cache/git-history-20261118 -VerifyBuild`(서버·DB 제외 기본). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 54·M 22·D 3(baseline f66e8ed 누적), WPF 소스 100, 문서 168+CI 이미지 2, 히스토리 번들 5. npm 변경 없음(5-npm-ckeditor 미포함). 20261112 이후 새 삭제 1건(`WPF_SPEC_v3.8.xlsx`).
- 검증: 20261006 NuGet 반입본만으로 오프라인 빌드(운영 설정), 폴더형 publish·단일 EXE(91,831,118 Byte). TAR 4개 파일 수 검증, TGZ SHA256 `77b999ae344fcf57eade58e5553d6632e1533ba987ec9832ec65fe08fa8569a7` 일치(21,261,625 Byte). 추출 목록에 서버·`db/`·RgstPop·MockSso·Popup.slnx·EXE·PDB·비교 도구 0건, 장애별 분기 정의서·`SERVER_ERROR_BRANCH_v1.6.xlsx`·`WPF_SPEC_v3.9.xlsx`·문서 목차·CI 이미지 포함, README-IMPORT 기준 커밋 4118ba0·직전 20261112(9113308). 폐쇄망 적용·실호출은 미실행.
- 상태: 반입본 생성·검증 완료(`offline-export/20261118`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.
- 보완(2026-11-18 재생성): 생성 뒤 반영한 관리자 미리보기 영상 모서리 번짐 수정(6b0cc86), WPF 영상 영역 둥근 Clip(33705a4), WPF VIDEO 모서리 창 첫 화면 뒤 표시(3e1a7ff)를 포함하도록 같은 날짜로 다시 생성. 변경 요약에 세 항목(「[신규]」, WPF 재빌드 필요)과 저사양 PC·VM 영상 표시 확인 요청(WPF 소프트웨어 렌더링 시 WebView2 영상 검정·소리만, 기존 동작) 추가. 히스토리 번들을 같은 날짜로 재생성(직전 20261112에서 연속, main df4d1f0 → 6694d37, 22개 추가, 점검 0). 옵션은 같고 `-Force` 추가, CI 이미지 블록은 생성 후 원복. 구성 동일(웹 A 54·M 22·D 3, WPF 100, 문서 168+CI 2, 번들 5). 검증: 오프라인 운영 빌드·단일 EXE(91,831,630 Byte), TAR 4개 파일 수, TGZ SHA256 `a515ee78fcf73690a0a89bf98b19c6cf97220afbd67a3aedaeec7be5b31160f6` 일치(21,267,850 Byte), 추출본에 세 수정 포함·서버·`db/`·RgstPop·MockSso·EXE·PDB·테스트 도구 0건, README-IMPORT 기준 커밋 3e1a7ff. 이전 생성의 검증 폴더 삭제. 폐쇄망 적용 미실행.

## 2026-11-17-17 — doc: 장애별 분기 정의서 v1.6 — HTTP 오류 기본 응답을 상태 코드만으로 명시

- 이유: HTTP_ERROR 샘플이 JSON 본문만 보여 줘 본문 작성이 기본처럼 읽힘. 필수 HTTP 오류는 상태 코드만 맞으면 되므로 기본 형태를 상태 줄만으로 정정.
- 변경:
  - 정의서 §3: 기본은 상태 코드만 보내는 응답(본문 없음), 기존 처리기의 기본 본문(Spring Boot 기본 오류 JSON 등)은 그대로 둬도 된다고 명시. 표의 본문 열을 「없음(기본). 있어도 무관」으로, 원칙 표를 「상태 코드만(본문 없음이 기본)」으로 변경.
  - 401·400·426(선택) 샘플마다 기본 응답(`HTTP/1.1 401 Unauthorized`, `Content-Length: 0`)을 먼저 두고 JSON 본문은 「본문을 줄 경우(선택)」로 분리.
  - Excel 생성 스크립트가 http 코드 블록과 한 예시 안의 여러 블록(기본 응답·선택 본문)을 출력하도록 변경. `SERVER_ERROR_BRANCH_v1.6.xlsx`(v1.5 대체), Excel 파일명 참조 갱신·`WPF_SPEC_v3.9.xlsx` 재생성.
- 주요 파일: `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md`, `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.6.xlsx`, `scripts/export-server-error-branch-xlsx.py`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.9.xlsx`.
- 검증: 엑셀 HTTP_ERROR 시트에서 샘플마다 상태 줄 → 안내 → 선택 본문 순서를 확인, 결과 예시 시트(Q1·R1~R8) 변동 없음 확인. 코드 변경 없음.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-16 — doc: 장애별 분기 정의서 v1.5 — RETRYABLE_ERROR 실제 오류 예시

- 이유: RETRYABLE_ERROR 판정 기준이 「DB 연결·데드락·잠금 대기·타임아웃」 수준의 설명뿐이라 백엔드가 실제 오류와 대조하기 어려워 ORA 코드 단위 예시 보완.
- 변경:
  - 정의서 §4에 RETRYABLE_ERROR 예시 표 추가: DB 연결(ORA-12170·12541·12514·12537·17002·03113·03114·03135), DB 상태(ORA-01033·01034·01089), 연결 풀(Hikari 연결 획득 시간 초과, ORA-00018·00020), 잠금(ORA-00060·00054·30006·02049), 직렬화(ORA-08177), 타임아웃(ORA-01013, 트랜잭션 제한 시간 초과)과 각 Spring·JDBC 예외 형식.
  - 대비용 INTERNAL_ERROR 예시 표 추가: 무결성(ORA-00001·01400·02291), 데이터(ORA-12899·01722), SQL·스키마(ORA-00942·00904), 권한(ORA-01031), 애플리케이션 예외. 판정은 예외 형식으로 하고 폐쇄망 드라이버에서 실제 예외 형식을 확인하라는 안내, 원인 보존·ORA 코드 비노출 안내 추가.
  - §2 판정 순서·§4 status 표의 RETRYABLE_ERROR 설명에 예시 참조 추가. Excel `SERVER_ERROR_BRANCH_v1.5.xlsx`(v1.4 대체), Excel 파일명 참조 갱신·`WPF_SPEC_v3.9.xlsx` 재생성.
- 주요 파일: `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md`, `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.5.xlsx`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.9.xlsx`.
- 검증: 엑셀 RESULT_STATUS 시트에서 두 예시 표와 안내가 status 표 뒤·응답 본문 전체 앞에 원문 순서로 들어간 것을 확인. 예외 형식은 Spring 기본 오류 코드 매핑·JDBC 예외 계층 기준이며 폐쇄망 드라이버에서 실행 확인하지 않음. 코드 변경 없음.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-15 — doc: 장애별 분기 정의서 v1.4 — 응답 본문 전체 예시·참고 소스 제거

- 이유: 정의서는 폐쇄망 백엔드 전달용 문서이고 저장소 참고 소스는 반입하지 않으므로 소스 위치·WPF 내부 처리 설명을 제외. 응답은 실제 payload 형태로 필드 전체를 보여 줘야 구현 시 바로 대조할 수 있어 예시 형식 변경.
- 변경:
  - 정의서에서 참고 소스 절, 판정 순서·개발 범위 표의 구현 위치·참고 소스 열, WPF 처리 설명(HTTP 오류 표의 WPF 처리·문제 열, 원칙 표의 WPF가 보는 것), 트랜잭션 항목 삭제.
  - 응답·요청 예시를 jsonc 형식으로 바꿔 본문 필드를 전부 나열하고 필드마다 필수·선택·조건부 필수를 주석으로 표기. 해당 경우에 보내지 않는 필드도 `// "필드": 보내지 않음` 줄로 표시. 결과 응답 본문 전체(§4)와 장애 결과 요청 본문 전체(§6) 추가. 예시는 저장소 테스트 출력 대신 문서에서 직접 정의.
  - 절 번호 정리(참고 소스 삭제로 §8 적용 확인, §9 하지 말 것, §10 버전 이력). 계약서 §13 참조 문구 수정.
  - Excel `SERVER_ERROR_BRANCH_v1.4.xlsx`(v1.3 대체): 참고 소스 시트 삭제, jsonc 블록·`POST` 요청 블록 인식, 절 끝 본문 전체 블록을 해당 시트에 출력. WPF_SPEC의 Excel 파일명 참조 갱신·`WPF_SPEC_v3.9.xlsx` 재생성.
- 주요 파일: `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md`, `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.4.xlsx`, `scripts/export-server-error-branch-xlsx.py`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.9.xlsx`.
- 검증: 엑셀 셀을 읽어 HTTP_ERROR(401·400 SAMPLE 주석 포함), RESULT_STATUS(응답 본문 전체·code 값·장애 결과 요청 본문 전체), 결과 예시(Q1·R1~R8) 시트가 정의서와 같음을 확인. 코드 변경 없음.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-14 — doc: 장애별 분기 정의서 v1.3 — 백엔드 주요 개발 범위·필수 HTTP 오류 401·400

- 이유: 폐쇄망에서 클라이언트 버전 분기(426)를 사실상 구현하기 어렵다는 확인. WPF는 426을 받지 않으면 업데이트 안내·중단만 동작하지 않고 조회·결과 처리는 정상이므로 426은 선택으로 내리고, 백엔드가 실제로 개발할 범위(결과 API HTTP 200 분기)를 맨 앞에 정리.
- 변경:
  - 정의서 §1을 「백엔드 주요 개발 범위와 원칙」으로 변경: 결과 API HTTP 200 분기의 개발 항목 표(예외 분류·중복 처리(영수증)·트랜잭션 롤백·다음 후보·장애 결과·응답 형식, WPF 기대 결과·참고 소스)와 공수가 큰 부분(영수증·트랜잭션) 안내 추가. 원칙 표의 HTTP 오류를 필수 2가지(401·400)로 변경하고 426은 버전 검증을 쓸 때만 보내는 선택으로 안내.
  - §2 판정 순서의 426 단계를 선택으로 표시. §3을 「필수 HTTP 오류(401·400)」로 바꾸고 426 행을 선택 안내 문장으로 이동, 400은 Spring 기본 동작 확인·500이면 조회까지 막힌다는 영향, 401은 토큰 필터의 302·200 처리 확인 항목 추가. 샘플 순서 401 → 400 → 426(선택). §9 공통 예외 처리기 행을 2가지 기준으로 수정. 버전 이력 v1.3.
  - Excel `SERVER_ERROR_BRANCH_v1.3.xlsx`: 생성 스크립트가 절의 문단·표·안내를 원문 순서대로 옮기도록 변경(표와 안내가 번갈아 나오는 §1 대응), 개요·HTTP_ERROR·시트 구성 문구 갱신. 계약서·WPF_SPEC 생성 스크립트의 Excel 파일명 참조를 v1.3으로 맞추고 `WPF_SPEC_v3.9.xlsx` 재생성.
- 주요 파일: `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md`, `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.3.xlsx`, `scripts/export-server-error-branch-xlsx.py`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.9.xlsx`.
- 검증: 엑셀 셀을 읽어 개요 시트(개발 범위 표 → 원칙 표 → 안내 순서)와 HTTP_ERROR 시트(401·400 표, 426 선택 안내, SAMPLE)가 정의서와 같음을 확인. 코드 변경 없음.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-13 — doc: 장애별 분기 정의서 HTTP 오류 필수 항목 정리·샘플 추가

- 이유: WPF는 HTTP 오류를 상태 코드로만 판정하고 본문은 로그·안내 문구에만 써서(426 본문도 없으면 안내 창 버전 칸 '-'), 백엔드가 그대로 보내도 문제없는 오류까지 정의서에 있으면 구현 범위가 불필요하게 커짐. 반드시 지켜야 하는 것만 남기기로 함.
- 변경:
  - 정의서 v1.2(`SERVER_WPF_ERROR_BRANCH_GUIDE.md`): HTTP 오류를 필수 3가지로 축소 — 401(인증 실패, 302·로그인 HTML·403 금지), 426(버전 미지원, 인증보다 먼저), 400(결과 API 본문 해석 불가, 500이면 같은 본문을 계속 재전송). 각각 '다른 상태로 보내면 생기는 문제'를 명시하고 본문은 선택(E 코드 권장)으로 정리. 403·404·405·500·502~504·타임아웃은 기존 처리기가 내는 그대로 허용(한 줄 안내). 판정 순서 표에서 403·500 단계 제거. §3에 SAMPLE(401·426·400, 본문 없이 상태만 보내도 됨) 추가, §7은 결과 API·조회 예시만. §5 코드표는 결과 응답 R 코드만. 적용 확인의 '공통 예외 처리기' 행을 '3가지만 이 상태로, 나머지는 기존 그대로'로 수정.
  - Excel `SERVER_ERROR_BRANCH_v1.2.xlsx`: HTTP_ERROR 시트를 필수 3가지 표 + SAMPLE(JSON·상황·본문 생략 가능 안내)로 구성. 생성 스크립트에 예시 뒤 안내 문장 처리·시트 구성 반영.
  - 2026-11-17-12 치환 결함 수정: 문서 모드가 줄 단위 치환 뒤 전체 치환을 한 번 더 해 `CLIENT_VERSION_NOT_SUPPORTED`만 `E4260(E4260(…))`으로 두 번 바뀐 4곳(정의서·서버 중계 샘플 인계 문서·WPF_SPEC 생성 스크립트)을 `E4260(CLIENT_VERSION_NOT_SUPPORTED)`로 정정하고 `WPF_SPEC_v3.9.xlsx` 재생성.
- 주요 파일: `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md`, `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.2.xlsx`, `scripts/export-server-error-branch-xlsx.py`, `docs/interfaces/Server/SERVER_SAMPLE_BACKEND_RELAY_API.md`, `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.9.xlsx`.
- 검증: WPF `PopupApiService.EnsureWpfSuccessAsync`·`WpfClientVersionException.TryCreate`·`PopupResultQueue`로 HTTP 오류 판정이 상태 코드 기준임을 확인. 엑셀 셀을 읽어 HTTP_ERROR 시트 표·SAMPLE과 결과 code 표(R 코드만)가 정의서와 같음을 확인. 이중 치환 흔적 저장소 전체 0건. 코드 변경 없음(서버·WPF 테스트 재실행 안 함).
- 상태: 커밋 / 원격 반영.

## 2026-11-17-12 — dev: WPF API 응답 code 5 Byte 코드로 변경

- 이유: 폐쇄망 백엔드의 코드 컬럼이 VARCHAR2(5 BYTE)(UTF-8)로 확인됨. 기존 이름형 응답 code(`WPF_INVALID_DELIVERY` 20 Byte 등)는 저장·응답할 수 없어 5 Byte 코드로 정리. 영향 판단: WPF는 응답 code를 판정에 쓰지 않고(로그 전용) HTTP 상태·`status`로만 분기하므로 Agent 동작 변경 없음. `status` 값(ACCEPTED 등)은 5 Byte를 넘지만 응답 값은 유지(DB 저장이 필요하면 서버에서 저장용 코드로 바꾸도록 정의서에 명시). 장애 결과 `resultCode=400`은 3 Byte라 영향 없음.
- 변경:
  - 코드 체계: 「구분 1자 + HTTP 상태 기반 3자리 + 일련 1자리」. HTTP 오류 본문 E4000(BAD_REQUEST)·E4010(UNAUTHORIZED)·E4030(USER_INACTIVE)·E4260(CLIENT_VERSION_NOT_SUPPORTED)·E5000(INTERNAL), 결과 응답 R2001(NEXT_STATUS_UNKNOWN)·R4000~R4006(INVALID_RESULT·INVALID_DELIVERY·DELIVERY_COMPLETED·NOT_ELIGIBLE·TYPE_MISMATCH·INVALID_ANSWER·INVALID_VIDEO)·R5000(RESULT_INTERNAL)·R5030(RETRYABLE). 같은 `WPF_INTERNAL`이 HTTP 500과 결과 INTERNAL_ERROR에 함께 쓰이던 것을 E5000·R5000으로 분리.
  - 서버: 코드표 `WpfResponseCodes`(domain) 신규, WPF API 예외 처리기·버전 인터셉터 응답·결과 분류(`WpfResultFailures`)·컨트롤러·샘플(단건 조회·전체 JSON·중계) 예외 처리기가 상수 사용. 테스트 기대값 갱신.
  - WPF: Demo 게이트웨이 거절 code, Demo API 화면의 403 판별 문자열(E4030), 테스트(ApiDemo·PopupWindow·Behavior)의 가짜 서버 응답·기대값 갱신. Agent 판정 코드 변경 없음.
  - 문서: 계약서 code 표(5 Byte 형식 설명, 발생하지 않는 WPF_INVALID_HIDE_DAYS 행 삭제)·§13 예시, WPF 사양서 2종, 정책 POL-09·POL-10·POLICY, 서버 샘플 인계 문서 3종, 장애별 분기 정의서 v1.1(§5 5 Byte 코드표 전체, 예시 재생성), 예제 JSON·개발 DB 스크립트 주석·WPF README. Excel `SERVER_ERROR_BRANCH_v1.1.xlsx`, `WPF_SPEC_v3.9.xlsx`(v3.8 대체) 재생성. 과거 설계 TODO·변경 이력의 이전 코드 이름은 기록으로 두고 바꾸지 않음.
- 주요 파일: `zero-rule-server/domain/src/main/java/server/domain/popup/wpf/WpfResponseCodes.java`, `WpfClientVersionErrorResponse.java`, `zero-rule-server/service/core/src/main/java/server/service/core/popup/wpf/WpfResultFailures.java`, `zero-rule-server/web/api/src/main/java/server/web/api/popup/wpf/WpfApiExceptionHandler.java`, 샘플 예외 처리기 3종, `popup-frameWork/Popup/Services/DemoPopupGateway.cs`, `popup-frameWork/Popup/DemoWindow.Api.cs`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md`, `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.1.xlsx`, `docs/interfaces/WPF/WPF_SPEC_v3.9.xlsx`, `scripts/export-wpf-spec-xlsx.py`.
- 검증: 서버 `gradlew --offline test` 290건 통과·13 skip(Oracle)·실패 0(예시 테스트가 새 코드로 응답 확인). WPF 빌드 경고·오류 0, ApiDemoTests 150건·Popup.RecoveryTests 255건·Popup.BehaviorTests 1,740건(Git 제외 폴더, 로컬만 갱신)·PopupWindowTests 565건 통과. 문서 감사 816건 통과. 폐쇄망 백엔드 적용·실서버 호출 미실행.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-11 — dev: 서버 WPF API 장애별 분기 처리 정의서·참고 소스·결과 예시

- 이유: 폐쇄망 백엔드 전달 준비. 오류를 HTTP 상태로 그대로 응답할 경우와 결과 API에서 HTTP 200 + status·code를 만들어 응답할 경우의 기준이 계약서 여러 절과 서버 코드에 흩어져 있어, 백엔드가 그대로 구현할 수 있는 단일 정의서와 실제 응답 예시가 필요.
- 변경:
  - 정의서 `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md` 신규: 원칙(HTTP 오류 / HTTP 200 status / 오류 아님), 요청 1건의 판정 순서(버전 426 → 인증 401 → 본문 해석 400 → 사용자 403 → 결과 형식 REJECTED → 업무 REJECTED → 일시 장애 RETRYABLE_ERROR → 미확정 INTERNAL_ERROR → 후보 확인 실패 WPF_NEXT_STATUS_UNKNOWN), HTTP 오류·status·code 정의와 WPF 처리, WPF 장애 결과(resultCode=400), 실제 응답 예시 14건, 참고 소스 위치, 폐쇄망 적용 확인 항목, 하지 말 것.
  - Excel `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.0.xlsx` 신규: 생성 스크립트 `scripts/export-server-error-branch-xlsx.py`가 정의서 Markdown의 표·안내·예시를 읽어 WPF_SPEC과 같은 서식(SheetWriter 재사용)으로 생성. 시트: 개요·HTTP_ERROR·RESULT_STATUS·결과 예시·참고 소스·적용 확인·버전 이력.
  - 참고 소스: 결과 status 분류(일시 장애 판정·REJECTED 세부 code·고정 code/message)를 `WpfPopupService`에서 `WpfResultFailures`로 분리(동작 동일). `WpfPopupService`·`WpfPopupController`가 이 클래스의 상수·판정을 사용.
  - 결과 예시 테스트 `WpfErrorBranchExamplesTest` 신규: 실제 컨트롤러·서비스·`WpfApiExceptionHandler`·`WpfClientVersionInterceptor`를 거쳐(매퍼·결과 처리기만 mock) 14개 경우의 HTTP 상태·status·code를 단언하고 응답을 `web/api/build/wpf-error-branch-examples/`에 저장. web/api 테스트 의존성에 `repo:core` 추가(운영 classpath 영향 없음).
  - 연결: 계약서 §13·WPF_SPEC v3.8 RESULT_RESPONSE 서버 참고 문구·활성 작업 P300 행에서 새 정의서를 가리킴(WPF_SPEC v3.8 재생성).
- 주요 파일: `docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md`, `docs/interfaces/Server/SERVER_ERROR_BRANCH_v1.0.xlsx`, `scripts/export-server-error-branch-xlsx.py`, `zero-rule-server/service/core/src/main/java/server/service/core/popup/wpf/WpfResultFailures.java`·`WpfPopupService.java`, `zero-rule-server/web/api/src/main/java/server/web/api/popup/wpf/WpfPopupController.java`, `zero-rule-server/web/api/src/test/java/server/web/api/popup/wpf/WpfErrorBranchExamplesTest.java`, `zero-rule-server/web/api/build.gradle.kts`, `docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`, `docs/interfaces/WPF/WPF_SPEC_v3.8.xlsx`, `scripts/export-wpf-spec-xlsx.py`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: 서버 `gradlew --offline test` 290건 통과·13 skip(Oracle 연동)·실패 0(신규 예시 14건 포함, 분리한 분류는 기존 `WpfPopupServiceTest`의 REJECTED code·RETRYABLE/INTERNAL 구분 검사로 동작 동일 확인). Excel 생성 후 셀 내용을 읽어 정의서 표·예시와 일치 확인. 문서 감사 816건 통과. 폐쇄망 백엔드 적용·실서버 HTTP 호출은 미실행.
- 상태: 커밋 / 원격 반영. 폐쇄망 백엔드 전달·기존 예외 처리기 대조 대기.

## 2026-11-17-10 — dev: 61-17_미리보기창여백버튼설문머리말_WPF정렬_수정

- 이유: 같은 데이터 나란히 비교(2026-11-17-09)에서 확인된 미리보기·WPF 차이 4건을 WPF 기준으로 맞추기로 결정.
- 변경(관리자 미리보기만, WPF 변경 없음):
  - 흰 판 크기: `previewShadowMargin`(영상 창·FULLSCREEN 0, 그 밖 24)을 모든 유형에 적용해 `PopupPreview`가 창 크기 안에 WPF 그림자 여백을 두고 흰 판에 WPF `DropShadowEffect`와 같은 그림자를 그림. Dialog Paper는 창 크기·투명·여백 0·그림자 없음(영상 창도 WPF처럼 그림자 없음). 이전 IMAGE 전용 규칙과 Dialog 바깥 여백 24(`previewEdgeMargin`)를 대체.
  - 확인 버튼: WPF `ActionButtonStyle`과 같은 #111827·흰 글자·SemiBold·모서리 9(hover·누름·비활성 색 포함).
  - 설문·퀴즈 푸터 위 구분선 제거.
  - 설문 머리말: 제목 위 4, 설명 줄 높이 22·아래 14, 빈 설명도 한 줄 자리 유지(VIDEO+QUIZ 중복 숨김 때만 접음, `SurveyPreview.reserveDescription`).
  - 비교 도구는 웹 흰 판을 직접 잘라 WPF 흰 판과 크기까지 자동 대조. 비교 기록·가이드 공지 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx`·`PopupPreviewDialog.tsx`·`SurveyPreview.tsx`·`popupPreviewDialogLayout.ts`·`guide/guideNotices.ts`, `scripts/verify-popup-parity.cjs`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-survey-rich-text-55.cjs`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`.
- 검증: `tsc --noEmit`·변경 파일 eslint 통과. `verify-popup-parity` 22건(5종 흰 판 크기 웹=WPF, 선택지 17개), 나란히 이미지에서 첫 문항 위치·버튼 색·구분선·빈 설명 자리 일치 확인. `TODO61 preview` 126건(Dialog 구조·그림자 여백 검사를 새 규칙으로 갱신), `survey rich text 55` 74건(Dialog Paper 검사 갱신), `completion UX 43` 78건, `IMAGE preview` 54건, `TODO69 sample` 62건, `rich text 49` 78건, `guide render` 31건, `guide registry` 313건, `RgstPop quiz rule` 25건, `TODO64 transform` 78건 통과. 로그인 관리자 화면·확대 DPI·폐쇄망 미실행.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-09 — dev: 관리자 미리보기·WPF 같은 데이터 나란히 비교 도구 추가

- 이유: 20261110 후속(선택지 32/12·영역별 기본 글자)과 61-17 정렬의 남은 확인 항목인 같은 데이터의 웹·WPF 화면 비교 수행.
- 변경: `scripts/verify-popup-parity.cjs`(+ `verify-popup-parity-entry.tsx`) 추가 — 고정 데이터 5종을 관리자 미리보기(`hidePlaceholders`, 테마 body1 0.85rem, Edge 100%)로 그리고, 같은 데이터를 서버 응답 형식으로 바꿔 `scripts/PopupParityCapture`(신규 WPF 콘솔, 실제 `PopupWindow`를 96 DPI로 렌더링해 그림자 여백 밖 흰 판만 자름)로 그린 뒤 세 장을 나란히 합성하고 선택지 높이·글자를 자동 대조. `.gitignore`에 캡처 프로젝트 bin/obj 추가. 결과를 비교 기록·TODO·활성 작업에 반영.
- 주요 파일: `scripts/verify-popup-parity.cjs`, `scripts/verify-popup-parity-entry.tsx`, `scripts/PopupParityCapture/Program.cs`, `scripts/PopupParityCapture/PopupParityCapture.csproj`, `.gitignore`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`, `docs/design/20261110_QUIZ_문항제목_RichTextEditor_선택지채번제거_TODO.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: 선택지 17개 높이·글자 웹·WPF 일치(기본 32/12, `bodyFontSize` 18 → 38/16, 긴 선택지 두 줄 62). 이미지 육안 비교로 헤더 17·22, TEXT 본문 15·지정 20·본문 12, 문항 제목·설명 크기 일치 확인. 범위 밖 차이 4건(흰 판 크기 웹 720×820 / WPF 672×772, 확인 버튼 색, 설문 푸터 구분선, 빈 설명 자리·문항 간격) 발견, 미수정. 로그인 관리자 화면·확대 DPI·폐쇄망 미실행.
- 상태: 커밋 / 원격 반영. 차이 4건 수정 여부 결정 대기.

## 2026-11-17-08 — dev: TODO78 기능·정책 F/P 문서 체계 정리

- 이유: 문서 진입점을 기능(F100~F300)과 정책(P100~P400)으로 나누고 활성 작업을 대기·진행·완료 세 단계로 한 곳에서 관리하기로 한 TODO78 반영.
- 변경:
  - `docs/design/README.md` 신규: 설계 폴더 원본 전부를 F100 WPF 팝업·F200 관리자 웹·F300 개발 도구, 정책 성격 원본(P100~P400), 기반·문서 체계로 연결. 원본 파일·번호·경로는 그대로.
  - `docs/policies/README.md`: 정책 대단위 목차(P100 = POL-01~08, P200 = POL-09·10·11·13, P300 = POL-12, P400 = POL-14·15·16) 추가.
  - `docs/policies/ACTIVE_TASKS.md`: 맨 앞에 활성 작업 표(대단위·작업·상태·다음 할 일·원본) 추가, 기존 A~D 분류는 2026-11-03 기준 이력으로 보존. 61-17 → F200, 오류 응답 정의서 전달 → P300. 결과 큐 최종 정책은 POL-12-02(2026-11-11 확정)로 결정 완료 처리, TODO77 폐기 반영.
  - `docs/README.md`: 기능·정책·상태 목차 연결. `AGENTS.md`: F/P 번호는 목차용이고 커밋에는 TODO 번호를 쓴다는 규칙, 상태는 ACTIVE_TASKS 한 곳에서 관리한다는 규칙 추가.
  - `scripts/audit-policy-docs-71.py`: 착수 시 이미 166건 실패(인터페이스 문서 `WPF·Web·Server/` 이동, 이후 작업으로 갱신된 원본 TODO 20건, 기능 변경된 소스 3개, POL-12-04 추가). 이동 경로 매핑·삭제 문서 처리, 원본 갱신은 CHANGELOG 기록이 있으면 허용, 주석 전용 검사는 TODO71 결과 커밋 `ec000a2` 기준, 정책 항목은 01부터 연속·최소 3개(총 49개)로 현행화. POL-12 표 03·04 행 순서 정정(`POL-12.md`·`POLICY.md`, ID 변경 없음). `LINKS.md` 재생성.
- 주요 파일: `docs/design/README.md`, `docs/policies/README.md`, `docs/policies/ACTIVE_TASKS.md`, `docs/README.md`, `AGENTS.md`, `scripts/audit-policy-docs-71.py`, `docs/policies/POL-12.md`, `docs/policies/POLICY.md`, `docs/reviews/TODO71/LINKS.md`, `docs/design/78_기능정책_F_P_문서체계_정리_TODO.md`.
- 검증: `python scripts/audit-policy-docs-71.py` 816건 통과(정책 ID 49, 신규 깨진 링크 0, 기존 깨진 링크 17). 새·수정 목차 4개 파일의 파일 링크·문서 내 앵커 별도 확인 오류 0, 설계 폴더 원본 전부 목차 연결 확인.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-07 — dev: TODO77 관리자 웹 메인 버튼 탭 닫기 검증 폐기

- 이유: 2026-11-16 정적 추적에서 저장소 기준 재현 경로가 없었고, 발생 버튼·환경 정보 없이 더 진행하지 않기로 결정.
- 변경: TODO77 머리말 상태를 폐기(2026-11-17)로 바꾸고 미체크 항목은 진행하지 않음을 명시. 같은 현상이 다시 보고되면 새 TODO로 등록.
- 주요 파일: `docs/design/77_관리자웹_메인버튼_탭닫기_회귀검증_TODO.md`.
- 검증: 문서만 변경. 코드 변경 없음.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-06 — dev: 편집기·미리보기 영역별 기본 글자 크기 명시

- 이유: 후속 TODO 2번(CKEditor 기본 글자와 미리보기 Dialog 일치, B안 공통 기본값 명시)·5번(에디터 없는 표시 영역 기본 스타일 회귀 검증). 관리자 웹 테마 `body1`이 0.85rem(13.6px)이라 크기 미지정 글자가 상위 CSS 상속에 따라 WPF 기본값(TEXT 본문 15 등)과 달라질 수 있음.
- 변경: `popupCommon.ts`에 WPF XAML 기본값과 같은 `POPUP_DEFAULT_FONT_SIZES`(헤더 17, 푸터 14, TEXT 본문 15, IMAGE·VIDEO·설문 설명 14, 문항 제목 16, 문항 설명 13, 선택지 12, 설문 본문 14) 추가. `PopupRichTextEditor` 편집 영역 기본 글자 명시·`baseFontSize` prop(생략 시 선택지 12, compact 14, 그 밖 15), 문항 제목 편집기 16. `PopupPreview`는 SURVEY·QUIZ 외 본문에 `bodyFontSize ?? 유형별 기본값`, 푸터에 `footerFontSize ?? 14`를 항상 명시. 데이터에 크기를 저장하지 않고 서식 `size`가 우선. 웹 헤더가 `bodyFontSize`를 받는 경로는 저장소 기준 재현되지 않아 회귀 검사로 고정. 가이드 props·공지, WPF 사양서, TODO 문서 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupCommon.ts`·`PopupRichTextEditor.tsx`·`PopupQuestionEditor.tsx`·`PopupPreview.tsx`·`guide/guideData.ts`·`guide/guideNotices.ts`, `scripts/verify-rich-text-49.cjs`, `scripts/verify-survey-rich-text-55.cjs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/design/20261110_QUIZ_문항제목_RichTextEditor_선택지채번제거_TODO.md`.
- 검증: headless Edge 실측(하네스 기본 테마 16px 상속, 테마 body 13.6px 주입 시에도 수정 후 헤더 17·TEXT 본문 15·푸터 14). `tsc --noEmit`·변경 파일 eslint 통과. 하네스 `rich text 49` 78건, `survey rich text 55` 74건, `TODO61 preview` 126건, `completion UX 43` 78건, `TODO69 sample` 62건, `IMAGE preview` 54건, `TODO64 transform` 78건, `quiz option byte 73` 44건, `RgstPop quiz rule` 25건, `guide render` 31건, `question template picker` 7건, `guide registry` 309건, `pickPopupFields` 34건 통과. WPF PopupWindowTests 565건(TEXT 헤더·본문·푸터 기본·`bodyFontSize`만·각자 값) 통과. 실제 관리자 화면·WPF 실화면 나란히 비교·폐쇄망 미실행. IMAGE·VIDEO 영역별 값은 기존 하네스 회귀 통과로만 확인.
- 상태: 커밋 / 원격 반영.

## 2026-11-17-05 — dev: 설문·퀴즈 선택지 기본 크기 32px·12px(편집기·미리보기·WPF)

- 이유: 후속 TODO 3·4번 요건(선택지 한 줄 기본 높이 32, 기본 글자 12를 편집기·미리보기·WPF에 같은 단위로 반영). 선택지 글자는 `bodyFontSize - 2`(미지정 시 12), OX도 같은 크기로 통일하기로 결정.
- 변경:
  - 관리자 웹 편집기: 일반 선택지 입력칸 글자 12·줄 18·여백 7(한 줄 32), `PopupRichTextEditor` `optionSize` prop 추가(서식 선택지 바깥 32·글자 12), 정답·삭제 칸 32. 문항 제목·주관식 정답 입력은 변경 없음.
  - 관리자 미리보기: `SurveyPreview` 선택지 최소 높이 32·여백 6, 글자 본문 - 2·줄 높이 × 1.5, OX 56·24 → 32·12. `bodyFontSize`를 받아 문항 제목 +4·설명 +1·주관식 = 본문으로 직접 지정하고, `PopupPreview`는 SURVEY·QUIZ에 Typography 상속 규칙을 쓰지 않게 해 WPF 매핑과 맞춤.
  - WPF: `SurveyStyles.V1/V2.xaml` 선택지 `MinHeight` 32·여백 6, `SurveyPopupView` 선택지 글자 본문 - 2·줄 높이 × 1.5, `ApplyBodyFontSize`에서 선택지 글자·줄 높이 갱신, OX 전용 크기 상수 제거, 재구성 시 서식 선택지 문단 목록 초기화.
  - 문서: WPF 사양서 2종, 가이드 props·공지, TODO 문서 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx`·`PopupRichTextEditor.tsx`·`SurveyPreview.tsx`·`PopupPreview.tsx`·`guide/guideData.ts`·`guide/guideNotices.ts`, `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs`·`SurveyDesigns/SurveyStyles.V1.xaml`·`SurveyStyles.V2.xaml`, `scripts/verify-survey-rich-text-55.cjs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/20261110_QUIZ_문항제목_RichTextEditor_선택지채번제거_TODO.md`.
- 검증: 웹 `tsc --noEmit`·eslint(기존 `popupRichText.ts` 경고 1건 외 없음). 하네스 `survey rich text 55` 71건, `TODO61 preview` 126건, `completion UX 43` 78건, `TODO69 sample` 62건, `IMAGE preview` 54건, `rich text 49` 75건, `TODO64 transform` 78건, `quiz option byte 73` 44건, `RgstPop quiz rule` 25건, `guide registry` 304건, `guide render` 31건, `question template picker` 7건 통과. WPF 빌드 경고·오류 0, PopupWindowTests 562건, Popup.BehaviorTests 1740건(긴 선택지 검사를 새 높이 기준으로 고침, 이 테스트 프로젝트는 Git 제외라 로컬에만 반영), Popup.RecoveryTests 255건, ApiDemoTests 150건 통과. 같은 데이터의 브라우저·WPF 실화면 나란히 비교, 확대 DPI, 폐쇄망은 미실행.
- 상태: 커밋 / 원격 반영. 후속 항목은 2026-11-17-06까지 반영.

## 2026-11-17-04 — dev: 설문·퀴즈 문항 제목 서식 편집기 상시 사용

- 이유: SURVEY 문항 제목이 `quiz=false`·`richQuestionText=false`에서 일반 입력으로 바뀌는 문제. 후속 TODO 1번 요건(제목은 항상 서식 편집기, `richQuestionText`는 선택지 입력 방식만 제어) 반영.
- 변경: `PopupQuestionEditor`의 `richTitle = quiz || richQuestionText` 분기와 일반 `TextField` 제목을 제거하고 제목을 항상 `PopupRichTextEditor`(compact)로 렌더링. 저장 형식(`title`·`titleBlocks`, `initialRich`·`richValue`)은 그대로. props·함수 주석, 가이드(요약·props·힌트·시작 탭)·공지·인계 문서 갱신. 하네스 `verify-survey-rich-text-55.cjs`를 설문 제목 서식 편집기 기준으로 수정.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx`, `zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts`·`guideNotices.ts`·`guideRunners.tsx`·`tabs/GuideStartTab.tsx`, `scripts/verify-survey-rich-text-55.cjs`, `docs/interfaces/Web/POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/design/20261110_QUIZ_문항제목_RichTextEditor_선택지채번제거_TODO.md`.
- 검증: `tsc --noEmit`·변경 파일 eslint 통과. 하네스 `survey rich text 55` 67건, `quiz option byte 73` 44건, `guide registry` 299건, `guide render` 31건, `TODO69 sample` 62건, `RgstPop quiz rule` 25건, `question template picker` 7건 통과. 서버 저장→재조회 실화면·폐쇄망 미실행.
- 상태: 커밋 / 원격 반영. 후속 항목은 2026-11-17-06까지 반영.

## 2026-11-17-03 — doc: TODO78 F/P 문서 체계 정리 계획

- 변경: 기능·정책 대단위 번호, 대기·진행·완료 상태, 다음 할 일 및 기존 참조 보존 기준 기록.
- 주요 파일: `docs/design/78_기능정책_F_P_문서체계_정리_TODO.md`.
- 검증·상태: 현행 색인과 번호 참조 정적 확인. TODO 등록, 문서 구조 반영 및 검증 대기.

## 2026-11-17-02 — doc: 관리자 WEB 문항 제목·기본 폰트 정합성 TODO 추가

- 이유: SURVEY 문항 제목 편집기가 `quiz=false`·`richQuestionText=false`에서 일반 입력으로 전환되는 현상과 CKEditor 기본 글자 크기·미리보기 Dialog 간 불일치에 대한 후속 요건 정리.
- 변경: 기존 QUIZ 문항 제목 TODO에 후속 항목 2건 추가. (1) QUIZ/SURVEY와 `richQuestionText` 값에 관계없이 제목은 항상 RichTextEditor, 해당 props는 선택지 입력 방식만 제어. (2) CKEditor·미리보기 공통 기본 font-size를 명시하는 B안 확정, 구체 px 수치는 실제 computed style 확인 후 결정. 구현 전 확인·회귀 검증·기존 데이터 보존·계약 영향 분리 기준 기재.
- 주요 파일: `docs/design/20261110_QUIZ_문항제목_RichTextEditor_선택지채번제거_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: Git 문서·관련 편집기 소스 정적 확인. 타입 검사·빌드·브라우저 실화면·원격 DB·폐쇄망 검증 미실행.
- 상태: TODO 정의만 원격 main 반영. 코드·설정·API·DB·WPF 변경 없음. 구현 및 실제 폰트 px 확정 대기.

- 후속 요건: SURVEY·QUIZ 선택지 입력의 기본 한 줄 높이 32px·기본 글자 크기 12px를 3번으로 추가. 일반·서식 선택지 편집 경로 적용 및 확인 대기.

- 후속 적용 범위: 선택지 기본 32px·12px와 실제 팝업 레이아웃 변경을 관리자 미리보기·WPF에 함께 적용하고 동일 데이터로 비교 검증하도록 TODO 보완. 구현·빌드·실화면 검증 대기.

- 후속 검증 범위: 에디터가 없는 표시 영역의 기본 스타일을 웹 CSS와 WPF에 각각 적용하고, 헤더 기본 17 및 헤더·본문·푸터 글자 크기 매핑을 팝업 유형별로 회귀 검증하도록 TODO 보완. 인터페이스의 헤더 기본값 확인. 구현·빌드·실화면 검증 대기.

## 2026-11-17-01 — doc: WPF 오류 응답 판정 기준 Excel 보완

- 변경: WPF_SPEC v3.8 RESULT_RESPONSE에 서버의 HTTP 오류·결과 status 생성과 WPF의 판정 기준, 조회 응답 처리 실패 시 장애 결과 요청 예시, 참고 코드 위치를 추가. 엑셀 생성 스크립트에 같은 내용을 반영.
- 검증: 기존 통합 문서와 비교해 RESULT_RESPONSE 이외 파일 구성 요소가 동일함을 확인. 추가 셀과 레이아웃 확인.
- 전달안: 폐쇄망 백엔드팀에 Excel 응답 정의서와 프로토타입의 HTTP 예외 매핑·결과 status 분류 코드 위치를 함께 제공하는 안으로 정리. 공통 예외 처리 모듈 반입은 기존 처리기로 응답 계약을 충족하기 어려울 때 검토.
- 상태: Excel 및 생성 스크립트 `ef81eec` 원격 반영 완료. Excel 내용 확인 및 폐쇄망 백엔드 기존 처리기의 응답 매핑 가능 여부 확인 대기. 폐쇄망 연동은 미검증.

## 2026-11-16-09 — 20261116 폐쇄망 반입본 생성(웹·WPF·문서, 서버·DB 제외)

- 이유: 반입 준비. 20261112(9113308) 이후 변경 — TODO74 BaseUrl `/p` 이동, TODO75 개발·운영 빌드 설정 분리, TODO51-11·51-12 API Demo, TODO76 VM 복귀 재배치·로그 플래그, TODO73 OX 축소, TODO43·61-17 관리자 미리보기, 관리자 웹 정적 Export 고정, PopupAlert 외곽선, Demo 미디어 외부 URL — 을 폐쇄망에 전달.
- 변경:
  - 변경 요약 `.offline-cache/notes-20261116.md`: 맨 앞에 필수 항목 2개(appsettings `BaseUrl` 끝 `/p` 제거 + `Auth.LoginPath=/p/api/auth/sso/login` 동시 변경, 운영 빌드는 EXE 옆 appsettings를 읽지 않으므로 폐쇄망 값을 빌드 전 소스 appsettings에 넣기), Demo 미디어 `VideoUrl`(localhost) 교체 안내, 웹 `next.config.mjs` `output` 줄만 병합 안내 등.
  - 히스토리 번들 `bash scripts/export-git-history-bundle.sh -d 20261116`: 직전 20261112 번들(RULES 2)에서 연속(main df4d1f0 → fe67ea8, 14개 추가, 커밋 277), 민감값·제외 경로·트리 차이 점검 0.
  - 옵션 `-Date 20261116 -PreviousExport 20261112 -PreviousCommit 9113308 -NotesFile .offline-cache/notes-20261116.md -GitHistoryDir .offline-cache/git-history-20261116 -VerifyBuild`(서버·DB 제외 기본). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 54·M 22·D 3(baseline f66e8ed 누적), WPF 소스 100, 문서 164+CI 이미지 2, 히스토리 번들 5. npm 변경 없음(5-npm-ckeditor 미포함). 삭제 목록 신규 0.
- 검증: 20261006 NuGet 반입본만으로 오프라인 빌드(운영 설정), 폴더형 publish·단일 EXE(91,830,606 Byte). TAR 4개 파일 수 검증, TGZ SHA256 `4860a8142080f96785367545ca5ebe0db133ebfdf2ece9fda55abf2df27f7ed0` 일치(21,146,913 Byte). 추출본에 서버·`db/`·RgstPop·MockSso·Popup.slnx·EXE·PDB 0건, `BuildProfile.cs`·`DemoMediaPathService.cs`·CI 이미지 포함, README-IMPORT 기준 커밋 54e6f81·직전 20261112(9113308)·BaseUrl 안내 포함, 삭제 목록 서버·DB 경로 0건. 폐쇄망 적용·실호출은 미실행.
- 상태: 반입본 생성·검증 완료(`offline-export/20261116`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.
- 후속(2026-11-17): 20261116 반입본은 폐쇄망에 반입하지 못해 `offline-export/20261116`(폴더·TGZ)·히스토리 번들 `.offline-cache/git-history-20261116`·검증 폴더 `.offline-verify/package-20261116-*`를 삭제. 변경 요약 `.offline-cache/notes-20261116.md`는 다음 반입 작성용으로 보존. 다음 반입은 직전 반입본 20261112(9113308) 기준으로 다시 만든다.


## 2026-11-16-08 — dev: Demo 미디어 외부 URL 설정

- 이유: 인메모리 Demo의 IMAGE·VIDEO가 로컬 데모 파일(EXE 옆 Media → 내장 리소스)만 쓰고, 내장 리소스가 없으면 `FileNotFoundException`으로 Demo 샘플 생성이 실패했다. 데모 미디어 파일은 Git 제외 대상이라 반입·새 환경에서 없을 수 있어, 외부 URL로 지정하고 파일이 없어도 빌드·실행되도록 정리.
- 변경: appsettings `PopupApi.DemoMedia.ImageUrl`·`VideoUrl` 추가(코드 기본값은 빈 값, 개발 파일은 `VideoUrl`에 로컬 서버 영상 경로 `http://localhost:8080/zero-rule-server/p/api/popups/video/demo-video.mp4`, `ImageUrl`은 빈 값 — 서버 영상 경로가 이미지를 제공하지 않음). `DemoMediaPathService`는 `GetImageSource`·`GetVideoSource`로 바꾸고 순서를 설정 URL → EXE 옆 Media → 내장 리소스 추출 → (모두 없으면) EXE 옆 Media 경로 반환으로 정해 예외를 던지지 않는다(IMAGE·VIDEO 화면이 "불러올 수 없음" 오류 표시). `MainWindow`가 설정 로딩 후 URL을 서비스에 넣고, 인메모리 Demo 샘플(`DemoPopupDataService`)과 JSON 검증기 미리보기 토큰 치환(`DemoJsonSamples3117`)이 같은 주소를 쓴다. `Popup.csproj` 데모 미디어 EmbeddedResource에 `Exists('Media')` 조건 추가. 일반 실행·API Demo(서버 응답 URL)는 변경 없음. README·`OFFLINE_WPF_BUILD.md`·WPF 사양서 2종 갱신.
- 주요 파일: `popup-frameWork/Popup/Services/DemoMediaPathService.cs`, `popup-frameWork/Popup/Models/PopupClientSettings.cs`, `popup-frameWork/Popup/MainWindow.xaml.cs`, `popup-frameWork/Popup/Services/DemoPopupDataService.cs`, `popup-frameWork/Popup/DemoJsonSamples3117.cs`, `popup-frameWork/Popup/Popup.csproj`, `popup-frameWork/Popup/appsettings.json`, `scripts/ApiDemoTests/Program.cs`, `popup-frameWork/README.md`, `OFFLINE_WPF_BUILD.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`.
- 검증: Debug 빌드 오류 0. ApiDemoTests `PASS: 150`(신규 5건: DemoMedia 설정 읽기·기본 빈 값, 설정 URL이 모든 Demo IMAGE·VIDEO·동영상+퀴즈에 적용(앞뒤 공백 제거), 빈 URL이면 예외 없이 로컬 경로), PopupWindowTests `PASS: 560`, Popup.BehaviorTests `PASS: 1740`, Popup.RecoveryTests `PASS: 255`. `Popup/Media`의 데모 파일을 임시로 뺀 상태에서 Release 빌드 경고·오류 0, ApiDemoTests 150 통과, Media 폴더 자체를 뺀 Debug 빌드 오류 0(확인 후 원복). 데모 영상이 없으면 PopupWindowTests의 설계 43 VIDEO 시청 기준 검사는 영상 재생 실패 상태(닫기 허용)로 중단 — 재생 가능한 로컬 영상이 전제인 검사. 로컬 서버 미기동으로 외부 URL 실제 재생·실화면 확인은 미실행.
- 상태: 커밋 / 원격 반영.


## 2026-11-16-07 — dev: TODO76 WPF 로그 기록 플래그 추가

- 이유: 오류 로그·화면 변경 진단 로그를 항상 기록하던 구조라 환경별로 기록 여부를 정할 수 있는 설정 필요.
- 변경: appsettings 최상위 `Logging.CrashLogEnabled`·`Logging.DisplayDiagnosticsEnabled`(둘 다 기본 true) 추가. `LoadPopupClientSettings()`가 읽고 `MainWindow`가 `CrashGuard.FileLogEnabled`·`DisplayDiagnostics.Enabled`에 반영. false면 해당 파일만 쓰지 않고 예외 처리·자동 재시작·`restart-history.txt`·화면 변경 재배치는 그대로. 설정을 읽기 전 시작 직후 예외는 기본값대로 기록될 수 있음. appsettings 주석·README·WPF 사양서 2종·TODO76 갱신.
- 주요 파일: `popup-frameWork/Popup/Services/CrashGuard.cs`, `popup-frameWork/Popup/Services/DisplayDiagnostics.cs`, `popup-frameWork/Popup/Models/PopupClientSettings.cs`, `popup-frameWork/Popup/MainWindow.xaml.cs`, `popup-frameWork/Popup/appsettings.json`, `scripts/PopupWindowTests/Program.cs`, `scripts/ApiDemoTests/Program.cs`, `popup-frameWork/README.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/76_WPF_VM복귀_팝업배치_회귀검증_TODO.md`.
- 검증: PopupWindowTests `PASS: 560`(진단 로그 끔 → 기록 없음·재배치 유지), ApiDemoTests `PASS: 145`(설정 읽기·기본값), Popup.BehaviorTests `PASS: 1740`, Popup.RecoveryTests `PASS: 255`, Release 빌드 경고·오류 0. `CrashLogEnabled=false` 파일 미기록은 자동 테스트 미실행(고정 로그 경로). 실환경 미실행.
- 상태: 커밋 / 원격 반영.


## 2026-11-16-06 — dev: TODO77 관리자 웹 메인페이지 탭 닫기 검증

- 이유: 메인페이지 버튼으로 연 탭에 닫기 버튼이 표시되지 않는 현상 접수.
- 변경: 버튼·메뉴 진입 비교, 탭 등록·재사용·닫기 버튼 표시 조건 및 회귀 검증 기준 기록. 이후 Git `main` 기준 정적 추적 결과를 TODO77에 추가: 모든 진입 경로(사이드바·페이지 번호·`PageToScene`·`replaceScene`)가 같은 `SceneTab`을 그리고 닫기 버튼은 모든 탭에서 마우스 오버 때만 표시(`display: none` → hover `inline-flex`), 저장소 메인페이지(`/clover-main`)에는 다른 페이지를 탭으로 여는 버튼이 없음. 저장소 기준 재현 경로가 없어 코드는 변경하지 않고 발생 환경·버튼·오버 시 표시 여부 확인 항목 기록.
- 주요 파일: `docs/design/77_관리자웹_메인버튼_탭닫기_회귀검증_TODO.md`.
- 검증: `SceneTab.tsx`·`SceneTabs.tsx`·`SceneManager.tsx`·`scene-router.tsx`·`Sidebar.tsx`·`Topbar.tsx`·`CloverMainHome` 정적 확인. 실화면 재현은 미실행.
- 상태: 커밋 / 원격 반영. 발생 환경·버튼 정보 확인 후 원인 판단 대기.


## 2026-11-16-05 — dev: TODO61-17 미리보기 VIDEO 레이아웃·공통 헤더/푸터 WPF 정렬

- 이유: VIDEO 실제 크기 미리보기와 WPF 팝업의 레이아웃 차이 피드백 접수.
- 변경: TODO61에 캡처 대조·유형별 회귀 검증 기준을 추가한 뒤 웹과 WPF 코드를 대조. 가장 유력한 원인은 단독 VIDEO 영상 영역이 남은 높이를 채우지 못하고 170px에 머문 것(WPF는 `VideoRow *`). 미기록 차이 전체를 수정 대상으로 정해 VIDEO 영상 영역 높이 채움, 순서를 제목 → 영상 → 설명으로 변경, 웹 전용 완료 기준·기본 음량 안내 삭제, 영상 영역 검정·1px `#D1D5DB`·모서리 8, VIDEO 제목 22/600, 설명 14px로 맞춤. 동영상+퀴즈 영상 높이를 WPF `AspectSizing`과 같은 테두리 포함 식으로 바꾸고 바깥 폭으로 측정. 공통 Header 제목 17/600, 본문 여백 28/24, Footer 높이 80(IMAGE 외 최소 높이)·여백 28/8/28/16·구분선 제거·확인 버튼 118×44. 영향 낮은 남은 차이(모달 상한 0.96, RATIO 보정, 동영상+퀴즈 상한 패딩)는 PARITY 문서에 기록하고 미수정. 후속으로 단독 VIDEO 미리보기에도 실제 영상을 음소거·메타데이터만 읽어 contain으로 표시(`FillVideoArea`, WPF Uniform과 같은 레터박스, 영역 높이는 비율 계산 없이 남은 높이 채움), 레터박스 배경을 검정으로 통일.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx`, `zero-rule-web/main/src/features/PopupcommonComponent/AspectVideoArea.tsx`, `scripts/verify-popup-preview-61.cjs`, `scripts/verify-completion-ux-43.cjs`, `scripts/verify-popup-common-sample-69.cjs`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`, `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`.
- 검증: `tsc --noEmit` 통과, 변경 파일 eslint 경고·오류 없음. 하네스 `TODO61 preview` 126건(신규 4건), `completion UX 43` 78건(단독 VIDEO 실제 영상 2건 추가, 1회 메타데이터 대기 시간 초과 후 2회 연속 통과), `TODO69 sample` 62건, `IMAGE preview` 54건, `survey rich text 55` 67건, `guide render` 31건·`guide registry` 296건, `rich text 49` 75건, `RgstPop quiz rule` 25건, `TODO64 transform` 78건, `quiz option byte 73` 44건, `question template picker` 7건, `pickPopupFields` 34건 통과. 관리자 웹 실화면·WPF 캡처 나란히 비교는 미실행.
- 상태: 커밋 / 원격 반영(단독 VIDEO 실제 영상 보완 포함).


## 2026-11-16-04 — dev: TODO76 VM 복귀 시 기존 팝업·Overlay 재배치

- 이유: 호스트 잠금 해제 후 VM으로 복귀할 때 표시 중이던 팝업과 Overlay만 좌상단으로 쏠리고 후속 팝업은 정상 표시되는 현상 확인.
- 변경: TODO76에 재현 절차·비교 로그·회귀 기준을 기록한 뒤, 코드 추적으로 설명되는 추정 원인(게스트 해상도 일시 축소로 Windows가 창을 좌상단으로 이동, Overlay는 생성 때만 모니터 영역에 맞춤, 팝업은 작업 영역을 벗어날 때만 재배치)을 기준으로 진단 로그와 수정을 함께 반영. `PopupManager`가 팝업 표시 중에만 `DisplaySettingsChanged`·`SessionSwitch`를 구독해 이벤트 직후와 1초 뒤 Overlay 재맞춤(`BackgroundOverlayManager.Refit`) → 팝업 위치 재결정 → 팝업을 Overlay 위로 올림. `PopupWindow`는 실제로 끌어 옮긴 위치만 기억해, 옮기지 않은 창은 설정 위치로, 옮긴 창은 화면 안이면 그 위치로 복원. `DisplayDiagnostics`가 모니터·창 좌표와 팝업의 끌어 옮긴 위치(`userPlacement`, 후속 보완)를 `%LOCALAPPDATA%\Popup\logs\display-*.log`에 기록. WPF 사양서 2종·TODO76 결과·VM 확인 절차 갱신.
- 주요 파일: `popup-frameWork/Popup/Managers/PopupManager.cs`, `popup-frameWork/Popup/Managers/BackgroundOverlayManager.cs`, `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs`, `popup-frameWork/Popup/Services/DisplayDiagnostics.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/design/76_WPF_VM복귀_팝업배치_회귀검증_TODO.md`.
- 검증: PopupWindowTests `PASS: 559`(신규 11건: 진단 로그 userPlacement 기록, 밀린 창 설정 위치 복귀, 끌어 놓은 위치 복원·영역 밖이면 설정 위치, Overlay 재맞춤, 팝업이 Overlay 위, 진단 로그, 1초 뒤 재적용, 닫힘 시 구독 해제), Popup.BehaviorTests `PASS: 1740`, ApiDemoTests `PASS: 143`, Release 빌드 경고·오류 0. VMware 실환경 잠금·복귀 재현과 로그 기반 원인 확인은 미실행.
- 상태: 커밋 / 원격 반영(userPlacement 로그 보완 포함).


## 2026-11-16-03 — dev: TODO51-12 API Demo 입력 모드 / SSO 프로세스 모드

- 이유: API Demo에서 로그인 JSON 직접 입력뿐 아니라 appsettings의 `PopupApi.Auth.SsoUrl`을 이용한 사내 SSO 인증 절차를 선택할 수 있도록 확장.
- 변경: TODO51에 51-12를 정의한 뒤 구현. 결정 사항은 인증 선택지를 입력 모드/SSO 프로세스 모드 2가지로 단순화(토큰 직접 입력 제거), SSO 주소는 `Auth.SsoUrl` 고정, 401은 확인한 사용자로 로그인 API만 재호출하고 `로그인` 버튼은 SSO부터 재호출. `DemoApiAuthHeaderProvider.ForSso()` 추가(`ForToken`·`NormalizeAuthorization` 제거), SSO 단계 실패를 `DemoSsoException`(인증 실패·호출 실패·통신 실패·응답 해석 실패·시간 초과)으로 구분하고 로그인 API 실패·426은 기존 예외로 유지. `SsoClient`에 핸들러 래핑 생성자를 추가해 SSO GET을 HTTP 로그(`[SSO]`)에 기록. `DemoWindow` 인증 UI를 모드별로 분리(로그인 경로 공통, SSO 주소 읽기 전용), 진행 표시에 SSO 단계 추가, 초기 선택은 `Auth.Mode=SsoPrototype`이면 SSO. SSO 모드는 입력 JSON을 인증에 쓰지 않고, 모드 전환 시 새 결과 큐를 만든다. README·WPF 사양서 2종·TODO51 결정/결과 기록. 관리자 웹·서버·DB·API JSON 계약 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Services/Auth/DemoApiAuthHeaderProvider.cs`, `popup-frameWork/Popup/Services/Auth/SsoClient.cs`, `popup-frameWork/Popup/DemoWindow.xaml`, `popup-frameWork/Popup/DemoWindow.Api.cs`, `scripts/ApiDemoTests/Program.cs`, `popup-frameWork/README.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/51_DEMO_API_수동호출_팝업검증_TODO.md`.
- 검증: ApiDemoTests `PASS: 143`(SSO GET→로그인→조회, 입력 JSON 미사용, 401 SSO 재호출 없음, 로그인 버튼 SSO 재호출, SSO 401·필드 누락·로그인 실패·426 구분, SsoUrl 없음 입력 오류, 모드 전환 새 큐, 토큰 로그 미노출). Popup.BehaviorTests `PASS: 1740`, Popup.RecoveryTests `PASS: 255`, PopupWindowTests `PASS: 548`, Popup Debug·Release 빌드 경고·오류 0. 실제 사내 SSO(Negotiate)·폐쇄망 실행은 미검증.
- 상태: 커밋 / 원격 반영.


## 2026-11-16-02 — dev: TODO51-11 appsettings만으로 API Demo 실행

- 이유: API Demo가 실행 인자 `-Api`에만 의존해 appsettings 단독으로 실행 모드를 선택할 수 없는 제약 개선.
- 변경: TODO51에 51-11 후속 작업을 정의한 뒤 구현. 결정 사항은 설정 키를 `PopupApi.DemoType` 열거형(`InMemory`|`Api`, 생략 시 `InMemory`)으로 두고, 실행 인자를 우선하며, `DemoMode=false`+`DemoType=Api`·모르는 값은 설정 오류로 처리. `LaunchArguments.ResolveDemo()`를 추가하고 `LoadPopupClientSettings()`가 그 결과로 `DemoMode`·`DemoApi`를 결정. `-Demo -Api`·`-Demo`·`DemoMode=true`+`-Api` 기존 동작 유지, `-Demo`는 `DemoType=Api`보다 우선. `appsettings.json`에 `DemoType` 항목·주석 추가, README·WPF 사양서 2종·TODO51 결정/결과 기록. Debug/Release 설정 로딩 경계(설계 75)는 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Services/LaunchArguments.cs`, `popup-frameWork/Popup/MainWindow.xaml.cs`, `popup-frameWork/Popup/Models/PopupClientSettings.cs`, `popup-frameWork/Popup/appsettings.json`, `scripts/ApiDemoTests/Program.cs`, `popup-frameWork/README.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/51_DEMO_API_수동호출_팝업검증_TODO.md`.
- 검증: ApiDemoTests `PASS: 133`(51-11 검사 9건 추가: 설정만으로 진입, 인자 우선, `-Api` 보강, 충돌·모르는 값 예외). Popup Release 빌드 경고·오류 0. EXE를 설정만으로 실행하는 로컬·폐쇄망 실화면 확인은 미실행.
- 상태: 커밋 / 원격 반영.


## 2026-11-16-01 — dev: PopupAlert 공통 안내창 외곽선 1.2 DIP 조정

- 이유: 퀴즈 완료 안내 등 공통 안내 모달의 검은 외곽선이 두껍게 표시되는 문제 개선.
- 변경: TODO 문서로 범위 정의 후 `PopupAlert.CreateDialog()`의 `BorderThickness`를 2→1.2 DIP로 조정. 모든 PopupAlert 안내창에 공통 적용되며 TextBlock 여백·줄바꿈·모서리 반경·버튼 스타일은 유지. 안내창 외곽선 수치는 WPF 사양서에 없어 사양서는 미변경.
- 주요 파일: `popup-frameWork/Popup/Views/Windows/PopupAlert.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/design/20261116_WPF_PopupAlert_외곽선두께_조정_TODO.md`.
- 검증: PopupWindowTests `PASS: 548`(외곽선 1.2 DIP·검은 선·모서리 22 검사 추가). Windows 실화면 100%·고DPI 배율 확인은 미실행.
- 상태: 커밋 / 원격 반영.


## 2026-11-13-07 — dev: TODO43 관리자 미리보기 시청 비율 슬라이더 삭제

- 이유: 동영상 등록 화면 미리보기 상단의 재생 진행 상태에 따른 버튼 활성화 시연(시청 비율 슬라이더)을 관리자 화면에서 사용하지 않기로 해 제거.
- 변경: `PopupPreview`에서 슬라이더·시청 비율 상태·기준 미달 사유 문구·VIDEO+QUIZ 잠금 문구 삭제. 미리보기는 VIDEO·VIDEO+QUIZ를 시청 기준 충족 상태(Footer 버튼 활성, 퀴즈 입력 가능, 제출 영역은 문항 진행 문구)로 표시. 시청 기준 전 잠금은 WPF 실제 팝업 동작으로 유지(WPF 변경 없음). 가이드 문구·모달 주석·미리보기 대조 문서·설계 43 기록 정리.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx`, `PopupPreviewDialog.tsx`, `guide/guideData.ts`, `scripts/verify-completion-ux-43.cjs`, `scripts/verify-popup-preview-61.cjs`, `docs/reviews/POPUP_PREVIEW_WPF_PARITY.md`, `docs/interfaces/Web/ADMIN_POPUP_PREVIEW_COMPONENTS.md`, `docs/design/43_완료조건_버튼활성화_UX_TODO.md`.
- 검증: `tsc --noEmit` 통과, 변경 파일 eslint 경고·오류 없음. 하네스 `completion UX 43` 76건, `TODO61 preview` 121건, `IMAGE preview` 54건, `TODO69 sample` 62건, `guide render` 31건·`guide registry` 296건 통과. 로컬 관리자 웹 실화면 확인은 미실행.
- 상태: 커밋 / 원격 반영.

## 2026-11-13-06 — dev: TODO73 퀴즈·설문 OX 칸 크기 축소

- 이유: 퀴즈·설문 OX 문항의 칸과 글자가 과하게 커서 크기 축소 요구사항 반영.
- 변경: OX 칸 최소 높이 88→56, 글자 36→24(줄 높이 44→32). 폭을 똑같이 나누는 2칸 배치·굵게·가운데 정렬·간격 8·선택 동작은 유지. WPF `SurveyPopupView`와 관리자 미리보기 `SurveyPreview`를 같은 값으로 변경하고 사양서·설계 73 기록 갱신.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs`, `zero-rule-web/main/src/features/PopupcommonComponent/SurveyPreview.tsx`, `scripts/PopupWindowTests/Program.cs`, `scripts/verify-survey-rich-text-55.cjs`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`.
- 검증: WPF BehaviorTests `PASS: 1740`, PopupWindowTests `PASS: 547`(OX 높이 56 이상·88 미만, 글자 24 검사). 웹 하네스 `survey rich text 55` 67건 통과(미리보기 OX 높이 56·글자 24px 확인). 실제 PC 화면 확인은 미실행.
- 상태: 커밋 / 원격 반영.

## 2026-11-13-05 — build: 폐쇄망 관리자 WEB 정적 Export 빌드 고정

- 이유: 폐쇄망 배포 정책(`main/out/` 정적 Export를 Nginx로 제공, standalone 미사용)과 `next.config.mjs`의 `NODE_ENV === 'standalone'` 조건이 어긋나 일반 `next build`가 standalone을 고를 수 있는 불일치 해소.
- 변경: `main/next.config.mjs`의 `PRODUCTION` 분기 제거, `output: 'export'` 고정(`basePath: ''`·`trailingSlash: true` 유지). `zero-rule-web/turbo.json` build `outputs`에 `out/**` 추가(캐시 적중 시 `out/` 복원). TODO 문서에 구현 결과와 동적 경로(`pds/edit/[pdsId]`) Nginx 새로고침 확인 항목 기록.
- 주요 파일: `zero-rule-web/main/next.config.mjs`, `zero-rule-web/turbo.json`, `docs/design/20261113_폐쇄망_WEB_Nginx_정적Export_배포방식_TODO.md`.
- 검증: `main` 직접 `next build` 성공(전 페이지 Static), 루트 `turbo build`(캐시 0) 성공, `main/out/index.html`·`_next/static` 갱신 시각과 최신 소스 반영 확인, `.next/standalone/` 미생성. 폐쇄망 Nginx 실환경·정적 배포 경로 회귀는 미실행.
- 상태: 커밋 / 원격 반영.

## 2026-11-13-04 — dev: TODO75 WPF 개발·운영 빌드 설정 분리 구현

- 이유: 운영 단일 EXE의 통신 대상·시작 옵션이 EXE 옆 `appsettings.json`이나 앱 설정용 환경변수로 바뀌지 않도록 설계 75 정책을 컴파일 단계에 반영.
- 변경: `Popup.csproj`에 `PopupAllowExternalConfig`(Debug 기본 true, Release 기본 false)와 컴파일 상수 `POPUP_EXTERNAL_CONFIG` 추가. `Services/BuildProfile.cs` 신규. 운영 빌드는 `LoadPopupClientSettings()`의 외부 파일 분기, `POPUP_DEV_USER_ID` 읽기, `StartupOptions`의 `WPF_POPUP_TRAY_ENABLED`·`WPF_POPUP_AUTOSTART_ENABLED` 읽기를 제외. `scripts/build-wpf-offline.ps1`에 `-DevConfig` 스위치(출력 `-dev` 폴더) 추가, 기본은 운영 빌드 명시. 명령행 인자(`-Demo`·`-Api`·`--tray`)는 유지(추천안 채택).
- 주요 파일: `popup-frameWork/Popup/Popup.csproj`, `Services/BuildProfile.cs`, `MainWindow.xaml.cs`, `Services/StartupOptions.cs`, `scripts/build-wpf-offline.ps1`, `popup-frameWork/README.md`, `docs/interfaces/WPF/WPF_AGENT_SPEC.md`, `docs/interfaces/WPF/WPF_POPUP_ALL_SPEC.md`, `docs/design/75_WPF_개발운영_빌드설정분리_TODO.md`.
- 검증: Debug 빌드 경고·오류 0, BehaviorTests `PASS: 1740`(빌드 프로필·환경변수 우선순위 검사 추가, 테스트 프로젝트는 Git 제외 로컬 하네스). Release 운영/개발 빌드 각각 경고·오류 0, `popupSample.dll` 문자열 비교로 운영 빌드의 `POPUP_DEV_USER_ID`·외부 설정 경로 제거 확인. 단일 EXE 실실행 비교(외부 JSON·환경변수 제공, 잘못된 JSON 배치)는 미실행.
- 상태: 커밋 / 원격 반영.

## 2026-11-13-03 — doc: 폐쇄망 Nginx 정적 Export 배포 방식 TODO

- 이유: 폐쇄망 관리자 WEB은 `main/out/` 정적 산출물을 Nginx에 복사해 제공하므로 standalone 배포와 혼용되지 않도록 배포 방식을 명시.
- 변경: `docs/design/20261113_폐쇄망_WEB_Nginx_정적Export_배포방식_TODO.md` 신규. `output: 'export'` 요구, `main/out/` 산출물, 루트/main 빌드, SceneRouter 반영, Nginx 경로·정적 자산 검증 정의.
- 형상 대조: `main/next.config.mjs`의 `NODE_ENV === 'standalone'` 조건과 `output: PRODUCTION ? 'export' : 'standalone'`가 일반적인 `next build`에서 정적 Export를 보장하지 않는 불일치 확인. 실제 빌드 결과는 미확인.
- 검증: GitHub main 설정·package.json·기존 폐쇄망 반입 문서 정적 확인. 코드 변경·타입 검사·빌드·폐쇄망 Nginx 실화면 미실행.
- 상태: TODO 문서 반영 / 구현 대기.

## 2026-11-13-02 — doc: TODO75 WPF 개발·운영 빌드 설정 분리

- 이유: 운영 단일 EXE의 통신 대상과 시작 설정이 외부 파일·앱 환경변수에 의해 바뀌는 경로를 차단하기 위해 빌드 정책 정의.
- 변경: 개발 빌드는 외부 JSON·앱 환경변수 허용, 운영 빌드는 내장 설정 고정. 적용 위치, 게시 산출물 검증, 명령행 옵션의 별도 결정 범위를 TODO에 기록.
- 주요 파일: `docs/design/75_WPF_개발운영_빌드설정분리_TODO.md`.
- 검증·상태: 설정 로더·시작 옵션·프로젝트 파일 정적 대조. 문서 반영, 구현·빌드·실행 검증 대기.

## 2026-11-13-01 — doc: TODO45 타임라인 정정 원복

- 이유: 현재 구현된 복구 흐름이 최종 결정사항임을 재확인하여 직전 타임라인 정정을 철회.
- 변경: TODO45를 정정 전 내용으로 복원. 10초 간격 3회×3사이클(총 9회), 사이클 사이 30분+10초 대기 두 번, 이후 60분마다 1회라는 현행 구현·결정 유지. 직전 추가한 7번째 단일 시도 전환 및 구현 불일치 표기를 제거.
- 주요 파일: `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: TODO45의 정정 전 본문과 복원 내용 일치 확인. 과거 커밋 이력은 재작성하지 않음.
- 상태: 문서만 원격 반영. 코드·API 명세·DB 변경 없음. 빌드·실행 검증 미실행. 외부 appsettings의 개발/운영 빌드 분리는 설계 검토만 수행하고 이번 변경에 포함하지 않음.

## 2026-11-12-01 — dev: TODO74 WPF BaseUrl의 /p를 API 경로로 이동

- 이유: 정합성 보완. 서버는 context-path가 `/zero-rule-server`이고 `/p`는 컨트롤러 매핑(`/p/api/wpf/**`, `/admin/p/**`)에 들어 있으며 관리자 웹도 경로 쪽에 `/p`를 붙이는데, WPF만 `BaseUrl`에 `/p`를 넣고 경로를 `/api/wpf/...`로 나눠 기준이 달랐다. 문서 표기(`p/api/...`, `BaseUrl(/p 포함)`)도 섞여 있었다.
- 변경:
  - WPF: `BaseUrl` 기본·예시를 `http://localhost:8080/zero-rule-server`(/p 제외)로, 조회·결과 경로를 `/p/api/wpf/popups`·`/p/api/wpf/popups/results`로, `Auth.LoginPath` 기본을 `/p/api/wpf/auth/login`(폐쇄망 `/p/api/auth/sso/login`)으로, `DemoApiTargets` Local·Dev 값을 같은 기준으로 변경. Demo 화면 툴팁·버튼 문구, 로그 단계 판정 경로, 주석 정리. 최종 요청 URL은 같다.
  - 옛 설정 자동 보정은 넣지 않았다. 옛 `BaseUrl`(끝 `/p`)을 새 빌드에 쓰면 `/p/p/api/...`로 404가 나므로 폐쇄망은 새 WPF 반입 때 `BaseUrl`·`Auth.LoginPath`를 함께 바꿔야 한다.
  - 테스트: `scripts/ApiDemoTests`(모의 서버 BaseUrl·로그인 경로·SSO 경로), `scripts/PopupWindowTests`(기본 LoginPath), 로컬 검증 프로젝트(Git 제외) `Popup.BehaviorTests`·`Popup.RecoveryTests`의 BaseUrl을 새 기준으로 변경.
  - 문서: 인터페이스 계약서(§3 경로·BaseUrl 설명·예시, WPF-00~02 경로, 3.7 보완 기록), WPF 에이전트 사양서, ALL 정의서, POL-09·POLICY POL-09-01, `POPUP_OPTION_GUIDE.md`, `README.md`, `popup-frameWork/README.md`, `shell/start-dev.ps1` 주석, 반입 안내 문구(`export-offline-package.ps1`), Excel 생성 스크립트 문구(`export-wpf-spec-xlsx.py`). TODO74 문서 신설. 설계·검토 문서와 이전 변경 이력의 표기는 당시 기록으로 둔다.
- 주요 파일: `popup-frameWork/Popup/Services/PopupApiService.cs`, `Models/PopupClientSettings.cs`, `Services/Auth/WpfLoginClient.cs`, `MainWindow.xaml.cs`, `DemoWindow.xaml`·`.xaml.cs`·`.Api.cs`, `Services/HttpExchangeRecorder.cs`, `appsettings.json`, `scripts/ApiDemoTests/Program.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF/*.md`, `docs/design/74_WPF_BaseUrl_p경로_API경로이동_TODO.md`.
- 검증: `Popup.csproj` 빌드 경고 0·오류 0. `Popup.RecoveryTests` 255건, `Popup.BehaviorTests` 1,736건, `scripts/ApiDemoTests` 124건, `scripts/PopupWindowTests` 547건 통과. 로컬 서버 기동 상태 실호출, 폐쇄망 확인, Excel·Word·PDF 산출물 재생성은 미실행.
- 상태: 커밋·원격 반영. 반입본(20261112)에는 들어가지 않았다 — 다음 반입 때 폐쇄망 `appsettings.json`의 `BaseUrl`(끝 `/p` 제거)·`Auth.LoginPath`(`/p/api/auth/sso/login`)를 함께 바꿔야 한다.

## 2026-11-11-20 — docs: ERD 문서 깨진 링크 정리

- 이유: ERD 문서의 상대 링크 7개가 삭제·이동된 파일을 가리켜 열리지 않았다(서버 폴더 `zero-rule-server-main` → `zero-rule-server`, 공통 미리보기·문항 편집 컴포넌트 이동, 설계 18 소스 정리에서 삭제된 파일).
- 변경:
  - `ERD/README.md`: 삭제된 PostgreSQL 전체 데이터 스냅샷(`2026hyundaicard_popup_data_insert.sql`) 링크를 바로 위 DDL 스냅샷 항목처럼 경로·삭제 사실·Git 이력 안내 문구로 바꿈.
  - `ERD/STRUCTURE_REVIEW.md` 근거 파일: `PopupService.java`·`PopupMapper.xml`·`ApiLogInterceptor.java` 경로를 `zero-rule-server/`로, `PopupQuestionEditor.tsx`·`PopupPreview.tsx`를 `features/PopupcommonComponent/`로 고치고, 삭제된 `PopupController.java`는 관리자 API를 맡은 `PopupAdminController.java`로 바꾸고 작성 당시 이름을 함께 적음. 검토 내용 자체는 바꾸지 않았다.
- 주요 파일: `ERD/README.md`, `ERD/STRUCTURE_REVIEW.md`.
- 검증: `ERD/` 아래 Markdown 상대 링크 전체를 파일 존재 여부로 검사해 깨진 링크 0건.
- 상태: 커밋·원격 반영. 반입본(20261112)에는 들어가지 않았다.

## 2026-11-11-19 — docs: WPF 인터페이스 Excel 정의서 WPF_SPEC_v3.8 재작성·버전 관리

- 이유: Excel 정의서 피드백 반영. 파일명에 버전이 없고 버전 이력이 없었으며, 개요 시트 레이아웃(고정 높이·병합 화살표 도식)이 깨지고, TODO·설계 번호가 문구에 남고, 삭제·폐기된 필드 행이 남아 있었다. JSON 위치가 `...runs[].text`처럼 생략되고 행 순서도 일정하지 않았다. 일부 값은 계약서와 달랐다(동영상+퀴즈 completionRatio 기본값, 이미 제거된 TEXT 강조 문구 필드).
- 변경:
  - 생성 스크립트 `scripts/export-wpf-spec-xlsx.py` 신설: 인터페이스 계약서(`docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md`) 필드 표를 읽어 시트를 만들고, 계약서 표에 없는 항목(설문 콘텐츠 필드, `answers[]` 하위 필드)과 시트별 동작 설명은 스크립트에 둔다. JSON 위치는 전체 경로로 만들고 필드 표를 오름차순으로 나열한다. TODO·설계·요구사항 번호와 계약서 내부 절 번호 표기를 문구에서 지우고, 폐기·삭제 행은 넣지 않는다.
  - 파일 `docs/interfaces/WPF/WPF_SPEC_v3.8.xlsx`(시트: 개요·버전 이력·조회 응답·TEXT·IMAGE·VIDEO·SURVEY_QUIZ·결과 요청·결과 응답·예시). 버전은 스크립트의 VERSIONS에 추가해 관리하고, 생성하면 같은 폴더의 이전 `WPF_SPEC_v*.xlsx`를 지운다. v3.7은 이전 파일(`WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx`)로 기록하고 그 파일은 삭제했다.
  - 레이아웃: 개요는 표(문서 정보·API 목록·처리 흐름·팝업 유형·시트 안내)로 바꾸고, 열이 적은 표는 열을 병합해 빈 열 없이 쓰며, 행 높이는 글자 폭으로 계산한다. 예시 JSON은 한 줄을 한 행으로 둔다.
  - 참조: `README.md`의 docs/interfaces 설명(폴더 구분·최소 기능 정의서 문구 정정 포함), `.gitignore` 주석.
  - 후속 수정(레이아웃·색상 원복): 재작성본의 파란 계열 색상·시트 이름·열 구성이 이전 정의서와 달라 이전 형태로 되돌렸다. 색상은 이전 정의서와 같게(제목 띠 #2F343B·흰 글자, 구역 #E9ECEF, 표 머리 #D9DEE3, 흐름 상자 #F7F8FA, 설명·예시 #F7F7F7, 눈금선 표시), 시트는 개요·공통·TEXT·IMAGE·VIDEO·SURVEY_QUIZ·Sample·RESULT_REQUEST·RESULT_RESPONSE에 버전 이력을 마지막에 추가, 필드 표 열은 `필드 | JSON 위치 | 형식 | 필수 | Default | 설명 | 비고`(필드는 시트 범위 기준 상대 이름, JSON 위치는 전체 경로·오름차순, 계약서 문구의 첫 문장은 설명·나머지는 비고). 개요는 ① 처리 프로세스 화살표 도식(상자·화살표를 별도 열에 두고 병합 없이 배치, 상세 흐름은 한 행 병합)·② 처리 단계·③ 팝업 유형 요약·④ WPF API·⑤ 시트 구성으로 두고, 이전 개요의 고정 22pt 행 높이로 잘리던 부분은 글자 폭으로 계산한 높이로 바꿨다. 제목 행 아래 버전·날짜·기준 문서를 적고, 필드 시트는 표 머리 아래로 틀 고정.
- 주요 파일: `scripts/export-wpf-spec-xlsx.py`, `docs/interfaces/WPF/WPF_SPEC_v3.8.xlsx`, `docs/interfaces/WPF/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx`(삭제), `README.md`, `.gitignore`.
- 검증: 생성 결과 검사 — 필드 표 7개 모두 JSON 위치 오름차순, TODO·설계·PU001·'...' 표기 0건(예시 JSON 문자열 값 안의 '...' 제외), 폐기 필드 0건. Excel로 개요·TEXT·SURVEY_QUIZ·결과 응답·버전 이력·예시 시트를 이미지로 내보내 잘림·빈 열이 없는지 확인. 계약서 값과 대조해 completionRatio(VIDEO 1.0 / 동영상+퀴즈 0.8) 등 기본값 확인. 후속 수정 후 다시 생성해 같은 검사(필드 표 7개 오름차순, TODO·설계·폐기 표기 0건)를 통과했고, 개요·공통·TEXT·VIDEO·SURVEY_QUIZ·Sample·RESULT_REQUEST·RESULT_RESPONSE·버전 이력 시트를 Excel 이미지로 내보내 잘림·겹침이 없는지 확인.
- 상태: 커밋·원격 반영. 반입본(20261112)에는 들어가지 않았다.

## 2026-11-11-18 — docs: 인터페이스 문서 영역별 폴더 재구성·최소 기능 정의서 삭제

- 이유: `docs/interfaces/` 아래 WPF·관리자 웹·서버 샘플 문서가 한 폴더에 섞여 있어 영역별로 나눠 찾기 쉽게 하고, WPF 에이전트 사양서로 대체된 최소 기능 정의서를 정리한다.
- 변경:
  - 폴더 재구성: `docs/interfaces/WPF/`(인터페이스 계약서 `POPUP_INTERFACE_SPEC.md`, `WPF_AGENT_SPEC.md`, `WPF_POPUP_ALL_SPEC.md`, Excel·Word·PDF 산출물), `docs/interfaces/Web/`(`ADMIN_POPUP_EDITOR_TRANSFORM.md`, `ADMIN_POPUP_PREVIEW_COMPONENTS.md`, `POPUP_FRONT_SAMPLE_HANDOVER.md`), `docs/interfaces/Server/`(`SERVER_SAMPLE_*` 3개, `popup_api_proposal_v0.3.docx`), `DTIY3111_SCHEMA_OCR.md`는 `docs/interfaces/examples/`로 이동.
  - `WPF_POPUP_MINIMAL_SPEC.md`(최초 외부 제공 범위) 삭제. 현재 기준 문서의 참조를 정리: AGENTS.md WPF 변경 규칙을 ALL 정의서·WPF 에이전트 사양서 검토로 변경, 정책 POL-01·02·04·06·09·POLICY의 '계약/실행 안내' 링크를 에이전트 사양서로, `POPUP_OPTION_GUIDE.md`·인터페이스 계약서·ALL 정의서·에이전트 사양서의 MINIMAL 링크·관리 기준 문구 정정. 과거 기록(design TODO, CHANGELOG 이전 항목, TODO71 csv)의 언급은 이력으로 그대로 둔다.
  - 이동에 따른 참조 갱신(43개 파일): Markdown 상대 링크(옮긴 파일 안의 링크 포함)와 `docs/interfaces/<파일>` 경로 문자열을 새 위치로 고쳤다. 대상: docs 정책·가이드·README·리뷰, AGENTS.md, WPF·서버·관리자 웹 코드 주석(`PopupApiService.cs`, 서버 샘플 Java·매퍼·테스트, 웹 샘플 TSX), Word 생성 스크립트 경로. 코드 동작 변경 없음.
  - Word 생성 스크립트(`export-interface-word.cjs`)에서 최소 기능 부록을 빼고 전체 기능을 부록 B로, Word·PDF를 `docs/interfaces/WPF/`에 다시 만듦(표 39·제목 103, PDF Word 내보내기).
- 주요 파일: `docs/interfaces/WPF/*`, `docs/interfaces/Web/*`, `docs/interfaces/Server/*`, `docs/interfaces/examples/DTIY3111_SCHEMA_OCR.md`, `AGENTS.md`, `docs/README.md`, `docs/POPUP_OPTION_GUIDE.md`, `docs/policies/*`, `scripts/export-interface-word.cjs`·`.ps1`, 코드 주석 파일 9개.
- 검증: 저장소 Markdown 링크 전수 검사에서 인터페이스 관련 깨진 링크 0(이번 변경과 무관한 ERD 문서의 예전 링크 7개는 그대로). 코드 파일 변경은 주석·경로 문자열뿐임을 diff로 확인, 줄바꿈 변화 없음. Word 본문에서 최소 기능 부록 0·§10.10 유지 확인. 앱·서버 빌드와 PDF 화면 대조는 미실행.
- 상태: 커밋·원격 반영. 반입본(20261112)에는 들어가지 않았다 — 다음 반입 때 4-docs 경로가 바뀌므로 폐쇄망에서 이전 위치 파일 정리가 필요하다.

## 2026-11-11-17 — docs: WPF 에이전트 정책·인터페이스 통합 사양서 추가

- 이유: WPF 에이전트의 동작 정책과 HTTP·JSON 계약을 기능별로 함께 읽을 수 있도록 설명형 사양서를 구성하고, 과거 설명과 최신 확정 기준의 혼동을 줄일 필요가 있음.
- 변경:
  - `WPF_AGENT_SPEC.md` 신설. 구성·책임, 실행 흐름, 인증·API, 조회 구조, 공통 화면·버튼, 유형별 기능, 결과 생성·완료, 중복 처리, 장애 결과, 재전송·복구, 실행 설정, 검증 기대 동작을 13개 절로 정리.
  - 쉬운 용어 설명, 화면·데이터 구성도, Mermaid 도식 6개, JSON 예제 12개, 확인 시나리오 20개와 정책·계약·구현 근거 연결을 제공.
  - 동영상+퀴즈 기본 80%, 참여형 퀴즈 합불·완료 분리, 메모리 결과 큐, HTTP 400 종결·삭제, 결과별 오류 3회 상한, 통합 복구 3사이클, 조회 응답 처리 실패 장애 결과를 최신 확정 기준으로 설명. 원본의 과거 표현과 적용 기준은 별도 표로 구분.
  - `docs/README.md`에 CS의 세 번째 문서로 사양서 진입점 추가. 기존 정책·인터페이스와 최소·전체 기능 정의서를 검토했으며 계약·코드·최초 제공 범위 변경 없음.
- 주요 파일: `docs/interfaces/WPF/WPF_AGENT_SPEC.md`(2026-11-11-18 폴더 재구성으로 이동), `docs/README.md`, `version-history/CHANGELOG.md`.
- 검증: 사양서·문서 목차의 로컬 링크 62개와 대상 Markdown 앵커 확인, JSON 예제 12개 파싱 성공, 코드 블록 짝·Mermaid 블록 6개 구성 확인, UTF-8 대체 문자·비의도 가나 문자 없음. `PopupResultBuilder`·`PopupResultQueue`·`PopupPollingRecovery`·`VideoCompletion`·실행 설정 코드 및 원본 계약과 주요 정책·기본값 대조. `git diff --check` 통과. Mermaid 실제 렌더링, 앱 빌드·실행, 서버·DB·폐쇄망 통합 시험은 이번 문서 작업에서 미실행.
- 상태: 문서 작성·정적 확인 완료. 2026-11-11-18 폴더 재구성과 같은 커밋으로 원격 반영, 배포 미수행.

## 2026-11-11-16 — dev: TODO45 45-7 인터페이스 Word·PDF·Excel·ERD 산출물 동기화

- 이유: TODO45 45-7. 오늘 확정·구현한 복구 3사이클, 401·로그인 실패 복구, 장애 결과(resultCode=400·resultDesc, 계약서 §10.10), 45-3(결과 400 종결·삭제, INTERNAL_ERROR·잘못된 2xx 응답 3회 후 삭제)이 Markdown 명세에만 있고 배포용 산출물에는 없었다.
- 변경:
  - Word: `scripts/export-interface-word.cjs` 표지 날짜를 2026-11-11로 바꾸고 `export-interface-word.ps1`로 현행 Markdown(계약서·MINIMAL·ALL)에서 재생성(표 47·제목 124, §10.10 포함).
  - PDF: `export-interface-pdf.vbs`(Word 필드·목차 갱신 후 내보내기)로 재생성, 92쪽.
  - Excel `WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx`(시트 9개 유지): 개요 제목 동기화 날짜·최신 변경 2줄, RESULT_REQUEST에 `resultCode`·`resultDesc` 행 추가(아래 병합 영역·행 높이를 함께 이동)와 deliveryId·popupId·resultType 필수 조건 주석·저장 정책 장애 결과 문단, RESULT_RESPONSE INTERNAL_ERROR·HTTP 400·요청 실패 처리 기준 정정(임시값·파일 보관·설계 35 임시 기준 문구 제거)과 '잘못된 2xx 응답' 행 추가.
  - ERD: `scripts/export-popup-erwin.cjs` 한글 논리명 사전에 테이블 2개(`WPF_POPUP_DELIVERY`·`POPUP_DISPLAY_TIME`)·컬럼 14개 추가, 테이블 수 검사 17→19. 스냅샷 `ERD/model/popup_oracle_20261111_*`(19 테이블·245 컬럼·PK 19·FK 26·UNIQUE 11·CHECK 56·인덱스 16·시퀀스 12)와 README 생성, 20260928 스냅샷 삭제. `.erwin` 바이너리는 변경하지 않았다.
  - 문서: TODO45 45-7 하위 기록·남은 확인 정정, 계약서 변경 이력의 '산출물 미반영' 문구 정정.
- 주요 파일: `docs/interfaces/WPF_Popup_API_Interface_v3.7.docx`·`.pdf`, `docs/interfaces/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx`, `scripts/export-interface-word.cjs`, `scripts/export-popup-erwin.cjs`, `ERD/model/popup_oracle_20261111_*`·`README_popup_oracle_20261111.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`.
- 검증: docx 본문에서 §10.10·resultDesc·최대 3사이클·종결·삭제 문구 확인, 예전 '5 Cycle·5사이클' 0건. PDF는 Word 내보내기 성공(92쪽)만 확인했고 PDF 텍스트·화면 대조는 도구(pypdf·poppler) 부재로 미실행. Excel은 수정 전후 비교로 시트 9개·병합 수 유지, 수정 대상 외 시트 셀 변경 0, 새 행·이동한 병합(A29:G29·A30:G35·A37:G37·A38:G52) 확인. Excel 화면 렌더 확인은 미실행. ERD 스크립트 생성 성공·manifest 개수 확인, ERwin에서 열기는 미실행(ERwin 없음).
- 상태: 커밋·원격 반영. 45-7은 45-6 실환경 검증 뒤 닫는다.

## 2026-11-11-15 — dev: TODO45 45-3 결과 400 종결·임시 예외 최종 정책 확정

- 이유: TODO45 45-3 결정. 결과 전송의 임시 예외(HTTP 400 실행 중 격리, INTERNAL_ERROR 실행당 3회, 같은 resultId 다른 본문)를 최종 정책으로 정한다.
- 변경:
  - HTTP 400 결과: 요청 JSON 문법·역직렬화 오류라 재전송해도 같으므로 종결로 보고 큐에서 지운다(이전: 이번 실행에서만 제외하고 메모리 보관). `PopupResultQueue`의 `_quarantined` 집합 제거, 400 분기에서 항목과 INTERNAL_ERROR·잘못된 응답 횟수 기록 삭제, resultId·deliveryId·popupId 로그. 뒤 결과·조회를 막지 않는 동작과 장애 결과 400의 조회 간격 대기(HoldNextQuery)는 같다.
  - INTERNAL_ERROR 실행당 3회 후 조회 허용, 같은 resultId 다른 본문은 비교 없이 DUPLICATE — 현행 확정(코드 변경 없음). 다중 PC는 미결 유지.
  - 문서: TODO45 45-3 결정 절·체크 항목, `POL-12.md`·`POLICY.md` POL-12-02와 결정 문단, `POPUP_INTERFACE_SPEC.md` §12.1, `WPF_POPUP_ALL_SPEC.md` 미전송 결과 복구 행(임시 기준 → 확정), `popup-frameWork/README.md`. `WPF_POPUP_MINIMAL_SPEC.md`는 400 처리를 적지 않아 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Services/PopupResultQueue.cs`, `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`, `docs/policies/POL-12.md`, `docs/policies/POLICY.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `docs/interfaces/WPF_POPUP_ALL_SPEC.md`, `popup-frameWork/README.md`.
- 검증: `Popup.csproj` 빌드 경고 0·오류 0. 로컬 검증 프로젝트(Git 제외) `Popup.RecoveryTests` 254건(400 결과 종결·삭제와 나머지 종결, 재전송 없음, 이후 결과 막지 않음으로 기대값 변경), `Popup.BehaviorTests` 1,736건, `scripts/ApiDemoTests` 124건 통과. 실환경·폐쇄망 미실행.
- 상태: 커밋·원격 반영. 20261112 반입본에는 들어가지 않았다(다음 반입 대상).
- 후속: TODO45 문서에 새 절을 넣을 때 줄바꿈이 LF로 섞여 들어가 CRLF로 정리(내용 변경 없음).
- 후속(상한 도달 시 삭제): INTERNAL_ERROR 3회·잘못된 2xx 응답 3회 상한에 이른 결과도 실행 동안 메모리에 남기지 않고 큐에서 지운다(400과 같은 기준: 저장되거나 지운다). 3번째 응답을 받은 그 Flush에서 지우고 다음 결과·조회로 넘어가 보류가 한 번 줄어든다. `PopupResultQueue.Discard()`·`ReachedRetryLimit()` 추가, 전송 대상 필터 제거. 문서: TODO45 45-3 절, POL-12·POLICY, 인터페이스 명세(결과 status 행·§12.1), WPF_POPUP_ALL_SPEC, WPF README. 검증: 빌드 경고·오류 0, `Popup.RecoveryTests` 255건(INTERNAL_ERROR 2회 보류 후 3회째 삭제·조회 허용 검사 추가, 상한 결과 삭제로 기대값 변경), `Popup.BehaviorTests` 1,736건, `scripts/ApiDemoTests` 124건 통과. 커밋·원격 반영, 20261112 반입본 미포함.

## 2026-11-11-14 — 20261112 폐쇄망 반입본 생성(20261111 대체, 웹·WPF·문서, 서버·DB 제외)

- 이유: 반입 준비. 20261111 반입본을 반입하지 못해 폐기하고, 같은 비교 기준(20261106/9403689)으로 다음 날짜 반입본을 다시 만든다. 20261111 이후 TODO45 변경(WPF 복구 3사이클·401 복구 진입·결과/조회 복구 횟수 분리·잘못된 결과 응답 3회 상한·조회 응답 처리 실패 장애 결과, 정책·인터페이스 문서)을 포함한다.
- 변경:
  - 20261111 반입본(`offline-export/20261111`)·히스토리 번들(`.offline-cache/git-history-20261111`)·검증 폴더 3개 삭제.
  - `.offline-cache/notes-20261112.md`: 20261111 요약 + 20261111 폐기 안내 + TODO45 WPF 항목 5개(복구 3사이클, 401·로그인 실패 복구, 결과·조회 복구 횟수 분리, 잘못된 결과 응답 3회 상한, 장애 결과 — 폐쇄망 서버의 resultCode·resultDesc 수용 확인 요청) + TODO45 정책 문서.
  - 히스토리 번들 `bash scripts/export-git-history-bundle.sh -d 20261112`: 직전 번들 없음 → RULES 2 첫 번들(기준 4c87cb9 → main e1d343a, 커밋 260), 민감값·제외 경로 점검 0.
  - 옵션 `-Date 20261112 -PreviousExport 20261106 -PreviousCommit 9403689 -NotesFile .offline-cache/notes-20261112.md -GitHistoryDir .offline-cache/git-history-20261112 -VerifyBuild -Force`(서버·DB 제외 기본). CI 이미지는 506e3ec 블록을 작업 트리 스크립트에만 넣어 생성하고 원복.
  - 구성: 웹 A 54·M 22·D 3, WPF 소스 98, 문서 158(+CI 이미지 2, db 제외), 히스토리 번들 5개 파일. npm 변경 없음(5-npm-ckeditor 미포함). 삭제 목록 신규 0.
- 검증: 20261006 NuGet 반입본만으로 오프라인 빌드, 폴더형 publish·단일 EXE(91,809,614바이트). TAR 4개 파일 수 검증, TGZ SHA256 `b22a794fdfde8b44abd3374d4682fae6c18e53520a4e6fd8bac5e369e9638147` 일치(21,145,051바이트). 추출본에 서버·`db/`·RgstPop·MockSso·Popup.slnx·EXE·PDB 0건, DELETE 목록의 서버·DB 경로 0건, `PopupErrorResult.cs`·`WpfResponseFormatException.cs`·CI 이미지 포함, README-IMPORT에 기준 4c87cb9·비교 20261106과 TODO45 안내 포함. 폐쇄망 적용·실호출은 미실행.
- 상태: 반입본 생성·검증 완료(`offline-export/20261112`). 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.
- 2차 재생성(`-Force`): TODO45 45-3 결정(결과 400 종결·삭제 eccbe89, INTERNAL_ERROR·잘못된 응답 상한 도달 시 삭제 86f6e4e)을 넣어 다시 만든다. 변경 요약에 45-3 항목 추가, 잘못된 응답 상한 문구를 삭제 기준으로 정정. 히스토리 번들도 같은 날짜로 다시 만들었다(직전 번들 없음, RULES 2 첫 번들 유지: 기준 24a2630 → main 8ad436f, 커밋 262, 점검 0). 결과: 기준 커밋 24a2630, 구성은 1차와 같음(웹 A 54·M 22·D 3, WPF 98, 문서 158+CI 이미지 2, 번들 5). 오프라인 빌드·단일 EXE 91,809,614바이트, TGZ SHA256 `366bd5dcff7580fd518b2c452372ea4f0194edd95e6f53a12186fbbb53fb10e9`(21,151,095바이트) 일치. 추출본에 서버·db·RgstPop·MockSso·EXE·PDB 0건, `PopupResultQueue.cs`에 `Discard` 반영·`_quarantined` 없음, README-IMPORT에 45-3 안내 포함, 삭제 목록 서버·DB 0건. 1차본(4c87cb9)을 대체한다. CI 이미지 블록은 생성 후 원복.
- 3차 재생성(`-Force`): 인터페이스 산출물 동기화(28b8094), 문서 폴더 재구성·WPF 에이전트 사양서·최소 기능 정의서 삭제(3aad22b), Excel 정의서 WPF_SPEC_v3.8(d0b846d, 레이아웃·색상 원복 9113308)을 넣어 기준 커밋 9113308로 다시 만들었다. 변경 요약에 폴더 재구성(옛 파일 삭제 안내)·Excel 교체·Word/PDF·웹 주석 경로 항목 추가. 결과: 히스토리 번들(RULES 2, 웹·WPF) 재생성, tar 검증(2-zero-rule-web 76·3-popup-frameWork 98·4-docs 160·9-git-history 5 파일), VERIFY_BUILD 통과(단일 EXE 91,809,614 Byte), TGZ SHA256 488e8362ab670870a0ac0effd17bf788d924635d583aad824a003f3ed247cc9d(sha256sum 확인). 압축을 풀어 서버·DB 스크립트·RgstPop·exe·pdb 0건, CI 이미지 포함, WPF_SPEC_v3.8.xlsx가 저장소 파일과 같고, DELETE-SINCE 목록에 docs/interfaces 바로 아래 옛 파일(MINIMAL·ALL·LATEST_MAIN.xlsx·v3.7 docx/pdf 등)이 잡힌 것을 확인. 작업 트리의 CI 블록은 원복.

## 2026-11-11-13 — dev: TODO45 조회 응답 처리 실패 장애 결과(resultCode=400) 전송·서버 수용

- 이유: TODO45 장애 결과 정책 구현. HTTP 200 조회 응답이 비었거나 JSON이 깨져 WPF가 처리하지 못하면 데이터 오류로만 보고 조회 간격을 기다려 서버에 원인이 남지 않았다. 확정 정책(`resultCode=400`·`resultDesc` UTF-8 1,000 Byte·확보한 식별자만·`resultType` 없음)대로 결과 API로 알리고, 깨진 응답을 즉시 다시 받는 반복을 막는다.
- 변경:
  - 서버: `WpfResultRequest`에 `resultCode`·`resultDesc` 추가. `resultCode`가 있으면 장애 결과 검사(400만, `resultDesc` 필수·UTF-8 1,000 Byte 이하, `resultType` 동봉 금지, deliveryId·popupId 선택 — 일반 결과 필수 항목은 `NormalResult` 검증 그룹으로 분리해 기존 검사 유지). 새 `WpfErrorResultCommand`, `WpfPopupService.processErrorResult()`, `WpfResultProcessor.processError()`(완료·숨김·표시 정보 미변경, deliveryId가 있으면 소유·팝업 일치·미종료 확인 후 그 전달 건만 `RESULT_TYPE=ERROR`로 종료·재노출 유예, 없으면 영수증만), 매퍼 `insertErrorReceipt`. 응답·nextStatus 규칙은 일반 결과와 같다.
  - DB: `db/oracle/24_wpf_error_result_oracle.sql`(영수증 `POPUP_ID` NULL 허용, `RESULT_DESC VARCHAR2(1000 BYTE)`, `CK_WPF_RESULT_TYPE`에 `ERROR`, 멱등)과 `01_popup_schema_oracle.sql` 반영. 확인 쿼리는 11g(LONG `SEARCH_CONDITION`)에 맞춰 조건문을 목록으로 출력.
  - WPF: `PopupApiService`가 2xx 본문을 문자열로 읽어 역직렬화하고 빈 본문·JSON 오류를 `WpfResponseFormatException`(위치 Path·Line·BytePosition, 구문이 맞으면 `popup.deliveryId`·`popupId`, 원본 JSON 미포함)으로 올린다. `MainWindow.BuildErrorResult()`가 이 예외와 받은 팝업의 표시 변환·표시 실패에서 `PopupErrorResult.Create()`로 장애 결과를 만들어 큐에 넣고 바로 전송한다(`TruncateUtf8`: 문자·서로게이트 쌍을 중간에서 자르지 않음). `WpfResultItemDto`에 `ResultCode`·`ResultDesc`, `ResultType`·`DeliveryId`·`PopupId`는 null이면 생략. `ResultFlushOutcome.HoldNextQuery`: deliveryId 없이 저장됐거나 저장되지 못하고 종결된 장애 결과면 nextStatus와 관계없이 조회 간격 대기, deliveryId가 있으면 nextStatus를 따른다. `DemoPopupGateway` 같은 처리, API Demo 오류 로그는 새 예외도 빈 응답·잘못된 JSON으로 구분.
  - 문서: TODO45 추가 결정·구현 절과 체크 항목, `POPUP_INTERFACE_SPEC.md` 결과 필드·§10.10 신설·변경 이력, `WPF_POPUP_ALL_SPEC.md` 조회 행, `POL-12.md`·`POLICY.md`, `popup-frameWork/README.md`, `db/oracle/README.md`. `WPF_POPUP_MINIMAL_SPEC.md`는 최소 제공 범위를 넓히지 않아 변경 없음.
- 주요 파일: `zero-rule-server/web/api/.../WpfResultRequest.java`·`WpfPopupController.java`, `zero-rule-server/service/core/.../WpfPopupService.java`·`WpfResultProcessor.java`, `zero-rule-server/domain/.../WpfErrorResultCommand.java`, `zero-rule-server/repo/core/.../WpfPopupMapper.java`·`WpfPopupMapper.xml`, `db/oracle/24_wpf_error_result_oracle.sql`, `popup-frameWork/Popup/Services/PopupApiService.cs`·`PopupErrorResult.cs`·`WpfResponseFormatException.cs`·`PopupResultQueue.cs`·`DemoPopupGateway.cs`, `popup-frameWork/Popup/MainWindow.xaml.cs`·`DemoWindow.Api.cs`, `popup-frameWork/Popup/Dtos/WpfResultDtos.cs`.
- 검증: 서버 `:domain:test`·`:repo:core:test`·`:service:core:test`(197건, DB 실연동 9건 건너뜀)·`:web:api:test`(64건) 통과 — 처리기 장애 결과 3건·컨트롤러 2건 추가. 원격 개발 DB에 24번 적용(컬럼 1·POPUP_ID NULL 허용 Y·제약에 ERROR)), 이후 로컬 XE(`POPUP.` 스키마)에도 24번 적용 — 6개 문장 OK, 확인 결과 같음. WPF `Popup.csproj` 빌드 경고 0·오류 0, 로컬 검증 프로젝트(Git 제외) `Popup.RecoveryTests` 254건·`Popup.BehaviorTests` 1,736건(실제 MainWindow 흐름: 구문 오류 → deliveryId 없는 장애 결과·재조회 없이 1,800초 대기, 형식 오류+EMPTY → deliveryId 포함·대기, 형식 오류+AVAILABLE → 1회 재조회), `scripts/ApiDemoTests` 124건, `scripts/PopupWindowTests` 547건 통과. 실서버 기동 상태의 장애 결과 왕복, 로컬 XE 24번 적용, 폐쇄망 서버 수용 여부, 인터페이스 Excel·Word·PDF·ERD 반영은 미실행.
- 상태: 커밋·원격 반영. 반입본은 기본 서버·DB 제외라 폐쇄망 서버에는 들어가지 않는다(WPF만 반영 시 폐쇄망 서버의 장애 결과 수용 여부 확인 필요).
- 후속 검증(로컬 서버 + 원격 개발 DB 왕복): 74ddaf2로 로컬 서버(`start-dev.ps1 -SkipFrontend`, 원격 개발 DB)를 다시 띄우고 E1001 프로토타입 로그인 토큰으로 결과 API를 호출. 테스트 사용자(E1001·E1002·E1003·master) 모두 표시 대상 팝업이 없어 E1001용 임시 OPEN 전달 건(`E2E-DLV-ERR-1`, `SAMPLE-TEXT-001`)을 넣고 조회 없이 진행. 결과: deliveryId 있는 장애 결과 ACCEPTED(nextStatus EMPTY) → 전달 건 DONE·`RESULT_TYPE=ERROR`·유예 30분, 영수증 `ERROR`·`400`·한글 설명 정상 저장(81 Byte), 팝업 완료 상태 `N` 유지 / 같은 resultId DUPLICATE / 종료된 전달 건 REJECTED(`WPF_DELIVERY_COMPLETED`) / 팝업 불일치 REJECTED(`WPF_INVALID_DELIVERY`) / 식별자 없음 ACCEPTED·영수증 `POPUP_ID` NULL / 1,000 Byte 경계 ACCEPTED(저장 1,000 Byte) / 1,002 Byte·resultType 동봉·코드 500 REJECTED(`WPF_INVALID_RESULT`, 영수증 없음). 임시 전달 건·영수증 4행·요청 로그 10행 삭제(잔여 0). WPF 실행 파일이 실제 서버의 깨진 응답을 받아 보내는 흐름은 서버가 정상 응답만 내므로 실행하지 않았다(가짜 HTTP 동작 테스트로 확인).

## 2026-11-11-12 — dev: TODO45 잘못된 2xx 결과 응답 실행당 3회 상한

- 이유: 복구 무한 루프 방지. 결과 전송에서 HTTP 2xx인데 응답 내용이 잘못된 경우(빈 본문·JSON 오류·응답 resultId 불일치·status 누락/미지원 값)는 미종결로 보관하고 조회를 보류했으며 상한이 없어, 서버 응답 오류가 계속되면 그 실행 동안 새 팝업을 받지 못했다. 즉시 무시하면 서버 미저장 시 전달 건이 OPEN으로 남아 같은 팝업이 바로 다시 내려오고 결과도 유실되므로, 제한 재전송 후 무시로 결정.
- 변경:
  - `PopupResultQueue.MaxInvalidResponseAttemptsPerSession = 3`과 resultId별 횟수 추가. `FlushAsync()`의 `JsonException`·`InvalidOperationException`(빈 본문), `Settle()`의 resultId 불일치·응답 null·status 누락/미지원 값을 센다. 3번째에 이번 실행의 전송 대상에서 빼고(메모리 보관 유지) 같은 Flush에서 다음 결과로 넘어가 조회를 막지 않는다. 종결 시 횟수 삭제. 상한 도달 로그에 resultId·deliveryId·popupId·응답 요지.
  - 응답 없음(타임아웃·연결 끊김)·5xx·401·RETRYABLE_ERROR는 상한 없이 기존 통합 복구 주기. HTTP 400 격리·INTERNAL_ERROR 3회 상한(45-3 임시 예외)은 변경 없음.
  - 문서: TODO45 추가 결정·구현 절, `POL-12.md`·`POLICY.md` POL-12-02, `POPUP_INTERFACE_SPEC.md`(결과 응답 status 행·미종결 결과 설명·HTTP 401 행, 500/502/503/504 행에 남아 있던 `5 Cycle`을 3으로 정정), `WPF_POPUP_ALL_SPEC.md` 미전송 결과 복구 행, `popup-frameWork/README.md`. `WPF_POPUP_MINIMAL_SPEC.md`는 재전송 상한을 적지 않아 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Services/PopupResultQueue.cs`, `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`, `docs/policies/POL-12.md`, `docs/policies/POLICY.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `docs/interfaces/WPF_POPUP_ALL_SPEC.md`, `popup-frameWork/README.md`.
- 검증: `Popup.csproj` 빌드 경고 0·오류 0. 로컬 검증 프로젝트(Git 제외) `Popup.RecoveryTests` 231건(잘못된 응답 6종 각각 3회 재전송·2회 보류 후 3회째 조회 허용·보관 유지·뒤 결과 전송, RETRYABLE_ERROR·503은 5회 모두 재전송, 잘못된 응답 뒤 ACCEPTED 정상 종결), `Popup.BehaviorTests` 1,730건, `scripts/ApiDemoTests` 124건 통과. 실제 서버 응답 오류 재현·폐쇄망 확인 미실행.
- 상태: 커밋·원격 반영. 상한 도달 결과가 서버 미저장이면 같은 팝업이 다시 내려올 수 있는 위험은 남음(서버 응답 오류 원인).

## 2026-11-11-11 — dev: TODO45 401·로그인 실패 통합 복구 진입

- 이유: TODO45 통합 복구 주기 결정 반영. 조회 단계에서 1회 재인증 후에도 401이면 복구 대상에서 빠져 정상 조회 간격(30~60분)으로 돌아갔고, SSO·로그인 실패로 토큰을 얻지 못한 경우도 같은 401로 끝나 복구 사이클을 타지 못했다.
- 변경:
  - `PopupPollingRecovery.IsRecoverable()` 추가: 기존 일시 오류(`IsTransient`) + HTTP 401. `MainWindow.LoadAndShowAvailablePopupsAsync()`의 조회 예외 분기를 이 판정으로 바꿔 401도 10초×3회×3사이클 → 1시간 주기로 다시 조회한다. 로그인 단계의 실패 전파 기준(`IsTransient`)은 그대로라 SSO 거절·로그인 4xx는 토큰 없는 요청 → 서버 401 → 재로그인 1회 → 401 경로로 같은 복구에 들어간다.
  - 결과 전송 401은 `PopupResultQueue.FlushAsync()`가 이미 미종결(Blocked)로 보관하고 조회를 보류한 뒤 복구 예약하므로 코드 변경 없음(같은 resultId 유지).
  - 400·403·데이터 오류는 정상 조회 간격, 426은 기존 업데이트 안내·종료 유지. 타이머는 기존 일회성 타이머 하나만 쓰고 401 재인증은 요청당 1회 그대로다.
  - 문서: TODO45 구현 절 추가·상태 갱신, `POL-12.md`·`POLICY.md`·`POPUP_INTERFACE_SPEC.md`의 '구현 대기' 문구를 반영 상태로 정정, `WPF_POPUP_ALL_SPEC.md` 조회·미전송 결과 복구 행, `popup-frameWork/README.md` 복구 설명. `WPF_POPUP_MINIMAL_SPEC.md`는 복구 대상·횟수를 적지 않아 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Services/PopupPollingRecovery.cs`, `popup-frameWork/Popup/MainWindow.xaml.cs`, `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`, `docs/policies/POL-12.md`, `docs/policies/POLICY.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `docs/interfaces/WPF_POPUP_ALL_SPEC.md`, `popup-frameWork/README.md`.
- 검증: `Popup.csproj` 빌드 경고 0·오류 0. 로컬 검증 프로젝트(Git 제외) `Popup.RecoveryTests` 210건(반복 401 응답 예외의 복구 판정, HTTP 상태별 분류, 426·JSON 제외), `Popup.BehaviorTests` 1,728건(실제 `MainWindow` 흐름: 조회 401 → 10초 복구 예약, 403·400 → 1,800초 정상 간격, 결과 전송 401 → 조회 보류·10초 복구 예약) 통과. `scripts/ApiDemoTests` 124건 통과. 실제 SSO·서버로 401·로그인 실패를 만드는 실환경 실행과 폐쇄망 확인은 미실행.
- 상태: 커밋·원격 반영. 45-3(400 격리·INTERNAL_ERROR 3회 상한) 최종 정책과 45-6 실환경 검증은 대기.
- 후속 보완(결과→조회 단계 복구 횟수 분리): 결과 재전송 저장 성공 시 EMPTY만 횟수를 초기화하고 AVAILABLE·nextStatus 생략은 이어지는 조회 성공까지 결과 단계 횟수를 이어 세던 것을, 저장 성공이면 nextStatus와 무관하게 초기화하도록 변경(`MainWindow.LoadAndShowAvailablePopupsAsync()`). 이어진 조회 실패는 1회(10초)부터 따로 센다. 빈 큐(저장 결과 없음)는 조회 복구 횟수를 건드리지 않는다. 문서: TODO45 구현 절, `POL-12.md`·`POLICY.md`·`popup-frameWork/README.md`.
- 후속 검증: `Popup.csproj` 빌드 경고 0·오류 0, `Popup.BehaviorTests` 1,730건(결과 단계 3회 소진 후 AVAILABLE·nextStatus 생략 저장 성공 → 이어진 조회 503의 다음 대기 10초 추가), `Popup.RecoveryTests` 210건 통과. 실환경·폐쇄망 미실행. 커밋·원격 반영.

## 2026-11-11-10 — dev: TODO45 복구 사이클 3회로 변경

- 이유: 요구사항 반영. 같은 날 확정한 복구 사이클 최대 2회를 3회로 다시 조정. 대기 순서는 10초 간격 3회 → 30분 → 10초 간격 3회 → 30분 → 10초 간격 3회, 이후 1시간마다 1회.
- 변경: `PopupPollingRecovery.MaxCycles` 5→3(복구 재시도 총 9회, 사이클 사이 기존 계산 30분+10초 유지, 소진 후 3,600초 반복, 처음 사이클로 자동 복귀 없음). 클래스 주석에 대기 순서 명시. TODO45에 3사이클 추가 결정을 넣고 2사이클 결정은 대체됨으로 표시, 확정 정책·구현 확인 문구 정정. `POL-12.md`·`POLICY.md`·`POPUP_INTERFACE_SPEC.md`·`popup-frameWork/README.md`의 5사이클 설명을 3사이클로 정합화. API 필드·응답 상태·DB 변경 없음. `WPF_POPUP_MINIMAL_SPEC.md`·`WPF_POPUP_ALL_SPEC.md`는 사이클 수를 적지 않아 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Services/PopupPollingRecovery.cs`, `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`, `docs/policies/POL-12.md`, `docs/policies/POLICY.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `popup-frameWork/README.md`.
- 검증: `Popup.csproj` 빌드 경고 0·오류 0. 로컬 검증 프로젝트 `Popup.RecoveryTests`(Git 제외)의 대기 순서 검사를 12회 순서(3·4회, 6·7회, 9·10회 경계와 1시간 반복)와 0~11단계 성공 초기화로 바꿔 실행, 144건 통과. 실제 서버 장애 상황 실행·폐쇄망 확인은 미실행.
- 상태: 사이클 수 변경만 구현. 조회 401 재인증 실패·로그인 실패·결과 전송 401 실패의 통합 복구 진입은 TODO45 구현 대기. 커밋·원격 반영.

## 2026-11-11-09 — doc: TODO45 통합 장애 복구 주기·결과 우선(A안) 결정 반영

- 이유: 인증·조회·결과 전송 장애의 복구 간격을 통일하고, 결과 전송 장애 중 다음 단건 팝업 조회를 병행하지 않는 원칙을 확정해 임시 예외와 구분.
- 변경: 로그인 실패 및 조회·결과 전송 401 재인증 실패를 복구 대상에 포함. 10초×3회·최대 5사이클, 사이클 간 30분(현행 30분+10초), 소진 후 60분마다 1회 재시도(사이클 재시작 없음), 성공 시 초기화. 미종결 결과의 메모리 보관·동일 resultId 재전송·다음 조회 보류(A안) 확정. HTTP 400 격리·INTERNAL_ERROR 3회 제한 및 소진 후 조회 허용은 임시 예외로 유지하고 TODO45에 별도 결정·검증 항목으로 남김. 저장 성공 시 nextStatus 생략은 즉시 조회하는 기존 계약 유지.
- 주요 파일: `docs/policies/POL-12.md`, `docs/policies/POLICY.md`, `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`.
- 검증: Git main의 정책·TODO·인터페이스 문서와 WPF `PopupPollingRecovery.NextDelay()`, `PopupResultQueue.FlushAsync()` 정적 대조. WPF 코드·서버·DB 변경 없음. 빌드·테스트·로컬 실행·원격 DB·폐쇄망 실화면 검증 미실행.
- 상태: 문서만 Git 반영. 조회 401 재인증 실패의 통합 복구 진입 등 WPF 구현 대기. 미결 예외 정책은 미확정.
- 후속 결정(TODO45 장애 결과 식별·설명 길이): 별도 조회 requestId 채번·헤더 계약을 추가하지 않고 확보한 popup.deliveryId로 전달 건을 식별한다. 식별 불가능한 popupId·deliveryId는 null/생략하며 임의 전달 건 완료는 금지한다. 오류 종결과 사용자 완료를 구분하고 결과 자체 ID는 생성 후 재전송 시 유지한다. 폐쇄망 결과 requestId와 Git resultId 명칭은 혼용·개명하지 않는다.
- 후속 변경: resultDesc를 VARCHAR2(1000 BYTE), UTF-8 최대 1,000 Byte로 확정. 오류·확보 가능한 JSON 위치만 담고 원본 JSON 전체는 제외한다. TODO45에 관련 함수·API 호환성·Byte 경계·문자 손상·동일 본문 재전송 확인 항목과 구현 전 추가 결정 없음 상태를 추가했다.
- 후속 주요 파일: `docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md`, `version-history/CHANGELOG.md`.
- 후속 검증·상태: 기준 857cc82885237db2dd2f89de259983c8e6e64641의 정적 검토·Astra 자문과 후속 확정 내용을 대조한 문서 보완. 코드·API 명세·DB 미변경, 빌드·자동 테스트·로컬 실행·원격 DB·폐쇄망 실화면 미실행. 문서만 원격 반영하며 구현·실환경 검증은 대기.

- 추가 요건(복구 사이클 축소): 최대 5사이클을 2사이클로 변경. 10초 간격 3회×2사이클(총 6회 복구 재시도), 사이클 사이 1,810초 한 번, 소진 후 3,600초마다 1회 유지. 초기 정상 요청 실패는 복구 횟수에 미포함. 성공 시 해당 단계 초기화 및 수동 실패·신규 결과의 기존 예약 보존 기준 유지.
- 추가 변경·검증: TODO45의 확정값·구현 확인사항·기존 주기 수정 불필요 문구를 정정하고 경계 검증 기준을 추가. Astra 설계 자문 및 문구 대조 수행. WPF MaxCycles=5는 미변경이며 구현 대기. POLICY/POL-12/API 명세의 5사이클 문구는 후속 정합화 대상으로 명시. 코드·API 필드·DB 변경 없음, 빌드·자동 테스트·로컬 실행·폐쇄망 검증 미실행. TODO·변경 이력만 원격 반영.

## 2026-11-11-08 — scripts: 반입본 서버·DB 스크립트 기본 제외

- 이유: 반입 기준 변경. 폐쇄망 DB 구조가 로컬·원격 개발 DB와 많이 달라 DB 스크립트는 개념 참고 이상으로 쓰이지 않고, 서버 소스도 같은 이유로 그대로 반영되지 않는다. 서버·DB는 필요할 때만 반입하고 그 밖에는 이전 반입본에서 복원한다.
- 변경: `scripts/export-offline-package.ps1`에 `-IncludeServer`·`-IncludeDb` 스위치 추가(기본 꺼짐). 꺼져 있으면 `1-zero-rule-server` 묶음을 만들지 않고 `4-docs`에서 `db/`를 뺀다. 삭제 목록(DELETE-SINCE) 범위에서도 `zero-rule-server`·`db`를 뺀다. README-IMPORT 표·절차는 넣은 범위에 맞춰 바뀐다(서버 행은 "넣지 않음", DB 단계는 "이번 반입에 넣지 않음").
- 주요 파일: `scripts/export-offline-package.ps1`.
- 검증: PowerShell 구문 오류 0. 20261111 반입본을 기본 옵션으로 다시 만들어 확인(2026-11-11-06 항목).
- 상태: 커밋·원격 반영.

## 2026-11-11-07 — dev: API Demo 연결 대상 로컬·개발 서버 전환 체크박스 추가

- 이유: 요구사항 반영. API Demo에서 로컬 서버와 개발 서버를 오갈 때 Base URL을 매번 입력해야 했고, 로컬(`/api/wpf/auth/login`)과 폐쇄망 개발 서버(`/api/auth/sso/login`)의 로그인 경로가 달라 주소만 바꾸면 로그인이 실패한다.
- 변경:
  - `DemoWindow`: Base URL 위에 `로컬 서버 사용` 체크박스(`ApiLocalTargetCheck`). 체크 = `DemoApiTargets.Local`, 해제 = `Dev` 값으로 Base URL·로그인 경로 입력칸을 함께 채운다. 입력칸은 계속 직접 수정 가능, 연결은 기존처럼 `연결 적용`·`팝업 조회` 때 적용(팝업 표시 중 변경 안 함). 시작 시 appsettings `BaseUrl`·`LoginPath`는 그대로 두고 `BaseUrl`이 Local과 같을 때만 체크 표시. `Dev.BaseUrl`이 비어 있으면 Base URL을 비우고 직접 입력 안내.
  - 설정 `PopupApi.DemoApiTargets.Local`·`Dev`(`BaseUrl`·`LoginPath`, 선택 항목). 기본값 Local `http://localhost:8080/zero-rule-server/p`·`/api/wpf/auth/login`, Dev 빈 주소·`/api/auth/sso/login`. 폐쇄망 주소는 코드·설정에 넣지 않음. `PopupClientSettings`·`MainWindow` 설정 읽기, `appsettings.json` 주석.
  - `popup-frameWork/README.md` 설정 표·API Demo 절, `WPF_POPUP_ALL_SPEC.md` 실행 행. `WPF_POPUP_MINIMAL_SPEC.md`는 Demo가 최소 제공 범위 밖이라 변경 없음.
  - `scripts/ApiDemoTests` `CheckApiTargetSwitch` 6건(appsettings 읽기, 시작 값 유지·체크 표시, 해제·체크 시 두 입력 동시 전환, 비로컬 시작 주소 유지, 빈 Dev 주소 안내).
- 주요 파일: `popup-frameWork/Popup/DemoWindow.xaml`, `DemoWindow.Api.cs`, `MainWindow.xaml.cs`, `Models/PopupClientSettings.cs`, `appsettings.json`, `scripts/ApiDemoTests/Program.cs`.
- 검증: `Popup.csproj` 빌드 경고·오류 0(솔루션 빌드는 실행 중인 MockSso.exe 잠금으로 MockSso만 복사 실패). ApiDemoTests 123건·PopupWindowTests 547건 통과. 실화면·실서버 확인 미실행.
- 보완(실화면 확인): 체크 해제 시 Dev 주소가 비었다는 안내가 아래쪽 연결 오류 칸에 나와, Base URL로 포커스가 가면 화면 밖이라 보이지 않았다(로그에만 표시). 안내를 Base URL 바로 아래 `ApiTargetHintText`로 옮기고, 주소를 직접 입력하면 숨긴다. ApiDemoTests 124건 통과.
- 실화면 확인(로컬, -Demo -Api, UI 자동화로 체크 전환):
  - 시작 시 체크·로컬 주소.
  - Dev 주소가 빈 내장 설정에서 해제하면 Base URL이 비고 로그인 경로가 `/api/auth/sso/login`으로 바뀌며, 안내가 입력칸 아래에 보인다. 주소를 입력하면 안내가 사라진다.
  - 다시 체크하면 로컬 값으로 돌아오고, `연결 적용` 결과 요약이 `대상 http://localhost:8080/zero-rule-server/p`로 바뀐다.
  - EXE 옆에 임시 `appsettings.json`(Dev 주소 지정)을 두고 해제하면 Dev 주소·경로가 채워진다. 임시 파일은 확인 후 삭제했다.
  - 개발 서버 실제 호출은 미실행.
- 상태: 커밋·원격 반영. 20261111 반입본(3차)에 포함, 폐쇄망 반영 미실행.

## 2026-11-11-06 — 20261111 폐쇄망 반입본 생성(웹·WPF·문서, 서버·DB 제외)

- 이유: 반입 준비. 20261106 반입본(기준 9403689) 이후의 웹·WPF 변경(PU001 참여형 퀴즈 웹·WPF 분기, TODO73 UTF-8 Byte 제한·오류 사유 표시, TODO69·61 편집기·미리보기, DEV_SCENES, TODO60 로컬·UNC 영상 WebView2 재생, TODO54-10 키보드 접근, API Demo 연결 대상 전환)을 반입한다. 히스토리 번들은 RULES 2 첫 번들이다.
- 변경:
  - 1차(기준 6caaecf): 서버·DB 포함으로 생성.
  - 2차(기준 40d5c4c, `-Force`): 반입 기준 변경(2026-11-11-08)에 따라 서버·DB를 빼고 API Demo 체크박스(2026-11-11-07)를 넣었다.
  - 3차(기준 0585ba2, `-Force`): API Demo 빈 주소 안내 위치 보완을 넣었다. 1·2차본을 대체한다.
  - 옵션 `-PreviousExport 20261106 -PreviousCommit 9403689 -GitHistoryDir .offline-cache/git-history-20261111 -VerifyBuild -Force`.
  - 구성: 웹 A 54·M 22·D 3, WPF 소스 96, 문서 158(+CI 이미지 2, db 제외), 히스토리 번들 5개 파일(main 9677f00, 커밋 255).
  - 변경 요약에 적은 것:
    - 서버·DB 미반입과 서버가 필요한 동작;
    - `error.ts` 블록만 병합, `scene-router.tsx` 덮어쓰기 금지;
    - `DemoApiTargets.Dev.BaseUrl` 설정 필요;
    - 이전 번들 clone은 버리고 새로 연결 시작.
  - CI 이미지는 506e3ec 블록을 작업 트리에만 넣어 생성하고 원복했다(스크립트가 바뀌어 `git apply`가 맞지 않아 같은 블록을 직접 삽입). npm 변경이 없어 5-npm-ckeditor는 넣지 않았다.
- 검증:
  - 20261006 NuGet 반입본만으로 오프라인 빌드, 폴더형 publish와 단일 EXE(91,803,982바이트) 생성 확인.
  - TAR 4개 파일 수 검증, 통합 TGZ 체크섬 일치.
  - 추출본에 서버·`db/` 파일 0건, DELETE 목록의 서버·DB 경로 0건.
  - DB 비밀번호(자리표시만 있음)·`features/RgstPop`·MockSso·Popup.slnx·EXE·PDB 0건. CI 이미지 2개와 `ApiLocalTargetCheck`·`ApiTargetHintText` 포함 확인.
  - 번들 민감값·제외 경로 점검 0건.
  - 폐쇄망 적용·실호출은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.
- 폐기: 20261111 당일 반입하지 못해 반입본(`offline-export/20261111`)·히스토리 번들(`.offline-cache/git-history-20261111`)·검증 폴더를 지우고 20261112로 다시 만든다(2026-11-11-14). 같은 날 이후 TODO45 변경까지 포함한다.

## 2026-11-11-05 — scripts: 히스토리 번들 기본 날짜를 한국 시간으로 수정

- 이유: 반입 준비 중 확인된 오류. Git Bash(Windows)는 zoneinfo가 없어 `TZ=Asia/Seoul`을 UTC로 처리해, 한국 시간 오전 9시 전에 실행하면 번들 날짜(`git-history-<날짜>`·번들 파일명)가 전날로 찍혔다(2026-11-11 08:5x 실행 시 20261110).
- 변경: `scripts/export-git-history-bundle.sh` 기본 날짜를 POSIX 형식 `TZ=KST-9`로 계산. `-d` 지정 시 동작은 같다.
- 주요 파일: `scripts/export-git-history-bundle.sh`.
- 검증: Git Bash에서 `TZ=Asia/Seoul date`는 GMT, `TZ=KST-9 date`는 KST로 출력됨을 확인. 수정 후 스크립트 실행 시 `.offline-cache/git-history-20261111` 생성, 민감값·제외 경로 점검 0건.
- 상태: 커밋·원격 반영.

## 2026-11-11-04 — dev: TODO73 관리자 팝업 API 입력 오류 400·사유 표시

- 이유: 정합성 보완. 관리자 저장 API가 서버 검증 오류(`IllegalArgumentException`)를 따로 매핑하지 않아 HTTP 500(로컬은 오류 추적 정보 포함)으로 응답했고, 관리자 웹은 HTTP 오류 본문을 버려 사유("현재 301 Byte", "노출 종료일은 시작일 이후" 등) 없이 일반 오류만 표시함(2026-11-11 R1 확인). 입력 오류와 서버 장애를 구분하고 WPF API(400)와 기준을 맞춘다.
- 변경:
  - 서버 `PopupAdminExceptionHandler`(새 파일, `PopupAdminController` 전용): `IllegalArgumentException`·`@Valid` 실패·본문 해석 실패 → HTTP 400 + 기존 응답 형식(`msgId=FW00000003`(기존 '올바르지 않은 파라미터' 코드), `msgCn`=검증 문구, `msgClsf=ER`, `body=null`). 다른 예외는 500 그대로, 다른 컨트롤러·프레임워크 공통 처리 변경 없음.
  - 웹 공통 `sub/domain/src/error.ts` `createAppError`: HTTP 오류 응답 본문에 `msgCn`이 있으면 그 문구·`msgId`로 오류를 만든다. 본문에 `msgCn`이 없는 기존 오류는 예전과 같다. `handleError`가 이 문구를 토스트로 표시.
  - 서버 테스트 `PopupAdminExceptionHandlerTest` 3건. 인터페이스 명세 3.7 보완·표, TODO73 결정 기록, 가이드 공지.
- 주요 파일: `zero-rule-server/web/api/src/main/java/server/web/api/popup/PopupAdminExceptionHandler.java`, `zero-rule-server/web/api/src/test/java/server/web/api/popup/PopupAdminExceptionHandlerTest.java`, `zero-rule-web/sub/domain/src/error.ts`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`.
- 검증: 서버 `gradlew test` 271건 통과·13 skip·실패 0(신규 3, 처리기를 빼면 실패 확인). 웹 tsc 오류 0·eslint 0. 로컬 서버(원격 개발 DB) 재기동 후 저장 API 301 Byte → 400·사유 문구·오류 추적 정보 없음, 등록 화면 서버 전용 검증(노출 종료 < 시작) 저장 시 서버 문구 토스트 1건 표시.
- 반입 주의: `sub/domain/src/error.ts`는 기준선 이후 처음 바뀌는 공통 파일이라 폐쇄망 파일에 HTTP 오류 본문 처리 블록만 병합한다(통째 덮어쓰기 금지).
- 상태: 커밋·원격 반영. 폐쇄망 반입 대기.

## 2026-11-11-03 — dev: TODO73 설문 선택지 UTF-8 300 Byte 제한 확대

- 이유: 요구사항 반영. 등록 에디터에서 설문 선택지가 300 Byte를 넘게 입력됨. 설문 선택지도 QUIZ와 같은 `OPTION_TEXT` 컬럼(폐쇄망 `VARCHAR2(300 BYTE)`)이라 넘으면 ORA-12899가 날 수 있어 같은 상한을 적용(2026-11-11 결정, 기존 "설문 선택지까지 자동 확대하지 않는다" 대체). 설문 문항 제목은 QUIZ와 같이 CLOB으로 보고 제한하지 않음.
- 변경: 웹 `popupByteLimit` 상수 `QUIZ_OPTION_TEXT_MAX_BYTES` → `OPTION_TEXT_MAX_BYTES`, `PopupQuestionEditor` 설문 선택지도 `ByteLimitedTextField`·서식 편집기 `maxPlainBytes`, `validatePopupQuestions` 설문 포함. 서버 `PopupUtf8Limits.OPTION_TEXT_MAX_BYTES`, `PopupQuestionRules` 설문 포함(문구 "선택지 내용은 UTF-8 300 Byte 이하…"). 하네스 `verify-quiz-option-byte-73` 설문 검사로 교체, `PopupUtf8LimitTest` 설문 거부·제목 제외로 갱신. 가이드(props·reuse·공지)·인계 문서·인터페이스 명세·TODO73 정책 갱신.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupByteLimit.ts`, `PopupQuestionEditor.tsx`, `guide/guideData.ts`, `guide/guideNotices.ts`, `zero-rule-server/service/core/src/main/java/server/service/core/popup/PopupUtf8Limits.java`, `PopupQuestionRules.java`, `PopupUtf8LimitTest.java`, `scripts/verify-quiz-option-byte-73.cjs`, `docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`.
- 검증: 웹 tsc·eslint 0, `verify-quiz-option-byte-73` 44건(설문 300 Byte 허용·초과 입력·붙여넣기·IME 거부·저장 전 확인·제목 제외; 설문 입력칸을 예전으로 되돌리면 실패 확인), guide-registry 275·guide-render 31·survey-rich-text-55 67·common-sample-69 62·rgstpop-quiz-rule 25·template-picker 7·preview-61 121 통과. 서버 `PopupUtf8LimitTest` 6건 포함 전체 실패 0. 실화면: 설문 템플릿 새 등록에서 101자 거부·100자 허용·초과 1자 거부·안내.
- 상태: 커밋·원격 반영. 폐쇄망 반입 대기(서버·웹).

## 2026-11-11-02 — dev: TODO54-10·60 150% 배율 실화면 확인 기록

- 이유: 검증 필요. 2026-11-10 점검에서 150% 이상 배율이 남아 Windows 배율을 150%(주 모니터 2560×1440)로 바꾼 뒤 확인.
- 결과: Demo 메인 창(물리 1620×1170)·상세옵션(문항·선택지 탭 포함)·텍스트 팝업·동영상+퀴즈 팝업 글자 잘림·겹침 없음. 동영상+퀴즈는 재생 영역이 상한(가용 높이 × 0.7)까지 커져 첫 문항이 아래쪽에 걸침(정책대로, 스크롤로 접근). 전체화면은 주 모니터 전체(0,0,2560,1440)를 덮고 버튼 이름 '전체 화면 종료', 다시 누르면 원래 크기·위치로 복귀.
- 주요 파일: `docs/design/54_Demo_UI_UX_상세옵션_정리_TODO.md`, `docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md`.
- 미실행: 화면 읽기 프로그램 낭독, 200% 배율, 폐쇄망. 코드 변경 없음.
- 상태: 커밋·원격 반영.

## 2026-11-11-01 — dev: R1 로컬 통합 실화면 점검(TODO59·60·73) 결과 기록·관리자 API 응답 코드 정정

- 이유: 검증 필요. TODO59 API 수신 데이터 화면, TODO60 로그인 후 실제 관리자 웹 화면, TODO73 실화면·서버 저장이 미실행으로 남아 R1(로컬 서버 + 원격 개발 DB + 로컬 관리자 웹 + WPF 일반 실행) 회차로 확인.
- 실행:
  - `shell/start-dev.ps1 -MockSso -DevScenes popup`(원격 개발 DB, VPN)으로 백엔드·관리자 웹·모의 SSO 기동. 화면에 보이는 Edge(별도 프로필)를 자동화 연결로 조작해 `master` 로그인 → 팝업 등록.
  - 원격 개발 DB에 테스트 팝업 `R1-VQ-1110`(`[R1 점검 1110] 동영상 퀴즈`, 퀴즈 템플릿 + 동영상+퀴즈, 서버 영상 `popup-videos/r1-rot90.mp4`, 노출 2026-11-10 23:00~11-12 23:00, 대상 D110·P01) 등록 → 점검 후 비활성 처리. E1001 제출 결과 1건이 남음.
  - WPF는 빌드 출력 폴더에만 임시 설정(DemoMode·자동 시작 끔, Git 제외)을 두고 `--show-main`으로 실행, 점검 후 삭제(HKCU 자동 시작 등록 없음 확인).
- 결과:
  - TODO60: 관리자 등록 화면 미리보기가 회전 세로 영상을 720×1280으로 읽고, 실제 크기 보기에서 상한 211(=302×0.7)·contain으로 표시. WPF가 서버 HTTP로 받은 같은 영상도 세로로 바르게 표시.
  - TODO59: 서버가 내려준 VIDEO+QUIZ에 중간 안내 없음·푸터 사유 1회, 시청 기준 충족 후 해제 → 답변 → 제출 → '퀴즈를 통과했어요' → 재조회 시 '현재 표시할 팝업이 없습니다'(결과 저장·완료 제외).
  - TODO73: 관리자 화면 선택지 입력 101자 거부·100자(300 Byte) 허용·초과 1자 거부·안내 문구, 300 Byte 저장 성공. 저장 API 직접 호출 301 Byte → 거부(메시지 `현재 301 Byte`)이나 **HTTP 500**.
- 정정: TODO73 문서·`POPUP_INTERFACE_SPEC`(3.7 보완·표)에 "관리자 저장도 400"으로 적었던 부분을 실제 동작(관리자 저장 API는 `IllegalArgumentException`을 다른 관리자 검증 오류와 같이 HTTP 500으로 응답, WPF 결과 API만 400)으로 고침. 관리자 API 오류 응답 코드 정리는 별도 판단.
- 주요 파일: `docs/design/59_VIDEO_QUIZ_중간안내제거_TODO.md`, `docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md`, `docs/design/54_Demo_UI_UX_상세옵션_정리_TODO.md`(54-10 체크), `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`.
- 미실행: WPF 주관식 1,000 Byte 실서버 전송, 실제 한글 IME 수동 입력, 150% 이상 배율, 화면 읽기 프로그램 낭독, 폐쇄망.
- 상태: 커밋·원격 반영. 코드 변경 없음.

## 2026-11-10 — doc: QUIZ 선택지·WPF 주관식 UTF-8 BYTE 제한 TODO

- DB 담당자 확인: QUIZ 선택지 `VARCHAR2(300 BYTE)`, SURVEY/QUIZ 주관식 응답 `VARCHAR2(1000 BYTE)`. QUIZ 문항 제목 `CLOB`은 제외.
- TODO73 §10(73-36~39): WEB 선택지 300 Byte, WPF 주관식 1,000 Byte 입력 초과 차단, IME·붙여넣기·경계값·저장/API/DB 정합성 검증 정의.
- 주요 파일: `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`.
- 검증: 요구사항 및 기존 TODO와 문서 대조. 코드 변경·타입 검사·빌드·로컬/원격 DB·폐쇄망 실화면 미실행.
- 상태: TODO 문서 반영 / 구현 대기.

## 2026-11-10-15 — dev: TODO54-10 Demo 화면 접근성 보완

- 이유: 실화면 점검(TODO54-10, 125% 배율)에서 확인된 이슈. Demo 샘플 콤보·로그 영역 높이 조절 막대·요청/응답 JSON 칸과 상세옵션 입력칸에 화면 읽기 이름이 없고, 상세옵션 창 Tab이 하단 취소/적용부터 시작하며, 비어 있는 비활성 칸이 활성 칸과 똑같이 보임.
- 변경: `DemoWindow.xaml` 이름 지정(시연할 샘플·로그·상세 영역 높이 조절·요청 JSON·응답 JSON). `DemoOptionsWindow`: 입력칸 이름 = 라벨, Tab 순서 탭 내용 → 하단 버튼, 창을 열면 선택 탭에 포커스, 비활성 입력칸 배경 #ECEEF1. ApiDemoTests 3건 추가.
- 주요 파일: `popup-frameWork/Popup/DemoWindow.xaml`, `popup-frameWork/Popup/DemoOptionsWindow.cs`, `scripts/ApiDemoTests/Program.cs`.
- 검증: ApiDemoTests 117건 통과. 125% 배율 실화면(UI 자동화·키보드)에서 메인 창 Tab 11곳 이름 확인, 상세옵션 첫 포커스 '창·배치' 탭·입력칸 라벨 이름·비활성 칸 회색 캡처 확인. Demo 전용이라 ALL/MINIMAL 명세 영향 없음.
- 상태: 커밋·원격 반영.

## 2026-11-10-14 — dev: TODO54-10 팝업 키보드 접근·화면 읽기 이름 보완

- 이유: 실화면 점검(TODO54-10)에서 확인된 이슈. ① VIDEO+QUIZ 잠금 해제 뒤 Tab이 영상 영역(WebView2)에서 컨트롤바를 건너뛰고, 재생 중 자동 숨김된 컨트롤바는 Tab 순서에서 빠져 키보드로 일시정지할 수 없음. ② 전체화면에서 Esc로 나오면 포커스가 창으로 감. ③ 컨트롤 버튼·슬라이더·주관식 입력칸에 화면 읽기 이름이 없음. ④ 본문 그릇(`PopupContent`)이 빈 Tab 칸이 됨. 또한 진행바 키보드 입력이 위치를 바꾸지 않아(Slider 값만 이동) `allowSeek`와 무관하게 키보드 탐색이 없었고, 탐색 금지 시 키보드도 막혀야 한다는 요건을 함께 반영.
- 변경:
  - `VideoPopupView`: 영상 영역 `Focusable/IsTabStop=False`. 팝업·전체화면 창에서 Tab 입력 시 숨겨진 컨트롤바를 먼저 표시. 진행바 키보드 탐색(←/→·↓/↑ 5초, PageDown/PageUp 10초, Home/End) — `allowSeek=true`일 때만 마우스와 같은 경로로 이동(건너뛴 구간 시청시간 미합산), false면 진행바 비활성·키 입력 무시. 전체화면 종료 후 전체 화면 버튼에 포커스. 아이콘 버튼 이름을 툴팁(재생/일시정지·음소거·재생 속도·전체 화면)과 동기화, 슬라이더 이름(재생 위치·음량).
  - `PopupWindow.xaml`: `PopupContent` Tab 제외. `TextPopupView`·`ImagePopupView`: 본문·이미지 설명 스크롤 영역이 Tab 포커스를 받아 키보드로 스크롤(이름 '본문'·'이미지 설명'). `SurveyPopupView`: 주관식 입력칸 이름 = 문항 제목.
  - PopupWindowTests `CheckVideoKeyboardAccess` 추가. `WPF_POPUP_ALL_SPEC` 키보드 동작, `POPUP_INTERFACE_SPEC` allowSeek(마우스·키보드 공통) 설명 보완. MINIMAL_SPEC은 키보드 세부가 범위 밖이라 변경 없음, 필드·계약 변경 없음.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml(.cs)`, `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml`, `popup-frameWork/Popup/Views/Contents/TextPopupView.xaml`, `ImagePopupView.xaml`, `SurveyPopupView.xaml.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`.
- 검증: PopupWindowTests 547건(신규 `CheckVideoKeyboardAccess` 20건) 통과 — 진행바 키 처리·Tab 표시·Tab 제외를 각각 빼면 해당 검사 실패 확인 후 복원. ApiDemoTests 117·RichTextTests 113·RecoveryTests 154·로컬 BehaviorTests 1,724 통과. 125% 배율 실화면(UI 자동화·키보드): 재생 중 컨트롤바 숨김 상태에서 Tab으로 '일시정지'까지 이동, 진행바 → 12.6→18.4초·Home 0.7초·PageUp +10초, 탐색 금지 시 진행바 Tab 제외·포커스 불가, 전체화면 Esc 후 '전체 화면' 버튼 포커스, 버튼 이름 표시, TEXT 팝업 Tab '본문 → 확인'. 미실행: 실제 화면 읽기 프로그램 낭독, 150% 이상 배율.
- 상태: 커밋·원격 반영. 폐쇄망 반입 대기.

## 2026-11-10-13 — dev: TODO54 Demo 상세옵션 빈 문자열 변경 표시 수정

- 이유: 실화면 점검에서 확인된 이슈. 퀴즈·동영상+퀴즈 샘플은 아무것도 바꾸지 않고 상세옵션을 열어도 "샘플 기본값과 다른 항목 5개"가 표시됨. 선택형 문항의 `correctAnswer`(값 없음, null)를 빈 입력칸에서 읽을 때 빈 문자열("")로 만들어 기본값과 다르다고 셈.
- 변경: `DemoOptionsWindow` 문자열 칸은 원래 값이 null이고 입력이 비어 있으면 null로 읽는다(변경 개수·적용 결과 모두 원래 값 유지). ApiDemoTests에 퀴즈·동영상+퀴즈 샘플을 그대로 열면 변경 0개·적용 시 정답 null 유지 검사 4건 추가.
- 주요 파일: `popup-frameWork/Popup/DemoOptionsWindow.cs`, `scripts/ApiDemoTests/Program.cs`.
- 검증: ApiDemoTests 114건 통과(신규 4). 수정 전 코드로 되돌리면 신규 검사가 "다른 항목 5개"로 실패 확인 후 복원. 데모 실행(`--demo`)으로 퀴즈 샘플 상세옵션이 "모든 항목이 샘플 기본값과 같습니다."로 표시됨을 화면 캡처로 확인. Demo 전용 화면이라 ALL/MINIMAL 명세 영향 없음.
- 상태: 커밋·원격 반영.

## 2026-11-10-12 — dev: TODO60 로컬·UNC 경로 영상 WebView2 재생 전환

- 이유: 시연 전 검증에서 확인된 이슈. 2026-11-10-11 실제 파일 검증에서 MediaElement(로컬·UNC 경로)가 회전 표시 메타데이터를 무시해 휴대폰 세로 촬영 영상이 누운 채 재생되고 재생 영역도 가로 비율로 계산됨. 계약상 `videoUrl`은 경로도 허용해 폐쇄망 공유 폴더 경로에서 발생 가능.
- 변경:
  - `VideoPopupView`: 로컬·UNC 경로도 WebView2 HTML5 video로 재생. 생성자에서 로컬 경로를 전체 경로로 풀고(해석 불가 값은 그대로 두어 생성 예외 없음), WebView2 초기화 뒤 파일 폴더를 가상 호스트 `popup-local-video.example`(DenyCors)에 연결해 video src를 가상 호스트 + URL 인코딩 파일 이름으로 둔다. 파일이 없으면 기존 안내로 실패. WebView2 초기화 실패 시에만 로컬 파일을 MediaElement로 재생(회전 미반영 한계 유지).
  - PopupWindowTests `CheckLocalVideoWebPlayer60` 추가(로컬·UNC·상대 경로·HTTP src·해석 불가 경로).
  - `POPUP_INTERFACE_SPEC`·`WPF_POPUP_ALL_SPEC`·`POPUP_OPTION_GUIDE`·`popup-frameWork/README.md`의 재생 엔진 설명 갱신(MINIMAL_SPEC은 엔진 설명이 없어 변경 없음, `videoUrl` 계약 변경 없음). TODO60 실제 파일 검증 절에 전환 기록, ACTIVE_TASKS·검토 문서 메모 갱신.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs`, `scripts/PopupWindowTests/Program.cs`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `docs/interfaces/WPF_POPUP_ALL_SPEC.md`, `docs/POPUP_OPTION_GUIDE.md`, `popup-frameWork/README.md`, `docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md`.
- 검증: WPF 빌드 경고·오류 0. 일회성 실파일 하네스 재실행 — 로컬·UNC·한글·공백·`#` 파일명 모두 WebView2로 재생, 회전 90° 파일 720×1280 보고·세로 표시(캡처), 15건 기대값 일치, 로컬·UNC·한글 파일명·HTTP 실제 재생 2.4초·4초 위치 이동 확인. PopupWindowTests 527건(신규 6) 통과 — src를 원래 경로로 되돌리면 신규 검사 실패 확인 후 복원. ApiDemoTests 110·RichTextTests 113·RecoveryTests 154·로컬 BehaviorTests 1,724 통과(로컬 전용 BehaviorTests의 MediaElement 음량 검사는 대체 경로 상태를 직접 만들도록 조정, Git 제외). 미실행: WebView2 런타임 없는 PC의 MediaElement 대체 경로 실재생, 폐쇄망 UNC 권한 환경, 실화면 수동 조작.
- 상태: 커밋·원격 반영. 폐쇄망 반입 대기.

## 2026-11-10-11 — dev: TODO60-8·12 실제 영상 파일 비율 검증

- 이유: 검증 필요. TODO60의 비율·실패 예외(60-8)와 실제 WebView2·브라우저 측정(60-12)이 계산값·가짜 메타데이터 자동 검증만 있고 실제 영상 파일 확인이 없었음.
- 변경:
  - ffmpeg 9.0.1(winget `Gyan.FFmpeg.Essentials`, 개발 PC 설치)로 16:9·4:3·9:16·정사각·회전 90° 테스트 영상을 만들고, 로컬 HTTP 서버(Range·4초 지연 경로)와 일회성 하네스(저장소 밖)로 실제 VIDEO+QUIZ 창(MediaElement 로컬 경로·WebView2 HTTP)과 관리자 미리보기(Edge headless)를 측정·캡처.
  - TODO60에 "실제 영상 파일 검증" 절(엔진별 결과표) 추가, 60-8·60-12 체크(잔여 표기 유지), 머리말 갱신. 검토 문서 §10·ACTIVE_TASKS D 행에 후속 기록.
  - 코드 변경 없음.
- 주요 파일: `docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md`, `docs/reviews/20261103_활성작업_D상태대조_검토.md`, `docs/policies/ACTIVE_TASKS.md`.
- 검증: WPF 13건(5개 영상 × 2엔진, 4초 지연, 없는 파일 × 2엔진) 모두 재생 행 높이 = 계산 기대값(±0.6), 상한·contain·메타데이터 전 16:9·실패 시 16:9·느린 응답 뒤 갱신 확인. 관리자 미리보기 7건 모두 기대값(±1). **발견: MediaElement(로컬·UNC 경로)는 회전 표시 메타데이터를 무시해 세로 촬영 영상이 누운 채 재생**(WebView2·브라우저는 정상) — 수정 여부 판단 대기. 미실행: DPI 125~200%·전체화면 왕복 실조작, 로그인 후 실제 관리자 웹 화면, 실제 휴대폰 촬영 파일.
- 상태: 커밋·원격 반영. MediaElement 회전 문제는 2026-11-10-12에서 로컬·UNC 경로 WebView2 재생 전환으로 해결.

## 2026-11-10-10 — docs: 활성작업 D 상태 대조 TODO54·59·60

- 이유: 상태 정리. ACTIVE_TASKS D에 미대조로 남은 TODO54·59·60의 머리말에 "계획 등록·코드 미변경" 등록 당시 문구가 남아 본문 구현 기록과 모순되고, 미체크 항목이 실제로 미구현인지 실화면 잔여인지 구분되지 않음.
- 변경:
  - 2026-11-03 D 대조 결정(체크+`실화면 잔여` 표기)을 그대로 적용. 머리말을 현재 상태로 정정하고 옛 문구는 `(등록 당시 기록)`으로 표시.
  - TODO54: 상태 "진행 중" → 구현 완료·54-10 실조작 잔여. 54-10은 유지하고 자동 회귀·캡처 완료와 DPI·Tab 순서·키보드 잔여를 표기. 54-6의 연결별 결과 큐 파일 설명에 메모리 전용 전환(2026-11-03) 대체 메모.
  - TODO59: 59-6 체크(자동 검증·Demo 실창 캡처, API 수신 데이터·스크롤 실화면 잔여 표기).
  - TODO60: 수치 정책 미확정 문구를 등록 당시 기록으로 표시(확정값 16:9·상한 0.7·하한 180, WPF·웹 상수 일치). 60-8·60-12 유지하고 자동 검증 범위와 실영상·실측 잔여 표기.
  - 검토 문서 §10 추가(판정표·요약), ACTIVE_TASKS D 행 "54·59·60 2026-11-10 정리 완료".
  - `DemoWindow.Api.cs` `EnsureApiConnection` 주석의 "미전송 결과가 연결 전용 파일에 남음"을 메모리 전용 동작(확인 후 버림)에 맞게 정정. 동작·명세 변경 없음.
- 주요 파일: `docs/design/54_Demo_UI_UX_상세옵션_정리_TODO.md`, `docs/design/59_VIDEO_QUIZ_중간안내제거_TODO.md`, `docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md`, `docs/reviews/20261103_활성작업_D상태대조_검토.md`, `docs/policies/ACTIVE_TASKS.md`, `popup-frameWork/Popup/DemoWindow.Api.cs`.
- 검증: 현재 main 코드·추적 테스트 정적 대조(`_notice` 부재, `LockedReason`·`SetLockedReason`, `CheckVideoQuizNotice59`·`CheckVideoQuizAspect60`, ApiDemoTests `[54-*]` 검사, verify-completion-ux-43 TODO59 검사, `AspectVideoArea.tsx`·`VideoPopupView.AspectSizing.cs` 상수, `PopupResultQueue` 파일 I/O 없음). 결과: 미체크 4건 중 체크 1·유지+잔여 표기 3, 미구현 0. 테스트·빌드 재실행 안 함(문서·주석만 변경). 실화면 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-10-09 — scripts: 히스토리 번들에서 WPF 데모 미디어 제외(RULES 2)

- 이유: 반입 준비. 웹·WPF 히스토리 번들(약 26MB)의 약 70%가 `popup-frameWork/Popup/Media/demo-video.mp4` 두 버전(약 18.9MB)이었다. 빌드 결과물(`publish`·`bin`·`obj`·`node_modules`·`.next`)은 이력에 없음을 확인. 폐쇄망은 아직 번들 clone에서 subtree split·폴더 연결을 하지 않아 커밋 ID가 바뀌어도 다시 연결할 비용이 없으므로, 다음 반입본부터 새 기준으로 시작.
- 변경:
  - `export-git-history-bundle.sh`: 제외 경로에 데모 미디어 폴더 `popup-frameWork/Popup/Media`(영상·이미지·.gitkeep) 추가(제외 경로 점검·트리 비교에도 반영). 필터 규칙 버전 `RULES=2`를 출력 폴더 `RULES.txt`에 남기고(SHA256SUMS 포함), 직전 번들 자동 탐색은 같은 RULES 폴더만 고름. RULES.txt가 없는 20261105·20261106(RULES 1)은 고르지 않아 첫 RULES 2 번들은 연속성 확인 없이 만든다. README-IMPORT에 RULES·미디어 제외·전달 방식 안내 추가. 1차(9689e76)는 영상만 제외했고 아직 반입에 쓰지 않아 같은 RULES 2에서 범위를 넓힘(8e450c9).
  - `popup-frameWork/.gitignore`: `Popup/Media/*`(`.gitkeep` 제외) 추가. 개발 저장소의 기존 `demo-video.mp4`·`demo-image.jpg`는 새 clone 빌드·데모에 필요해 계속 추적하고(새 미디어는 `git add -f`), 폐쇄망 연결 폴더에서는 3-popup-frameWork.tar로 전달된 미디어 파일이 변경으로 보이지 않게 한다. 반입 패키지는 커밋된 HEAD를 꺼낸 작업 폴더(`.offline-verify/wt-<날짜>`) 기준이라 추적 중인 기존 미디어는 그대로 들어가고, 새로 넣는 미디어는 `git add -f`로 추적해야 반입된다.
- 주요 파일: `scripts/export-git-history-bundle.sh`, `popup-frameWork/.gitignore`.
- 검증: 영상만 제외한 1차 규칙으로 `d2eb659` 기준 scratchpad 출력 실행 — 번들 8,206,410 B(기존 규칙 약 27MB), 같은 커밋을 직전 번들로 지정해 재생성하면 main(`0510207`)·COMMIT-MAP 동일·연속성 확인 통과. Media 폴더 전체 제외로 넓힌 뒤 `9689e76` 기준 재실행 — 커밋 245개, 번들 8,095,667 B, 민감값·작성자·제외 경로 점검 0건, 치환 파일 4개 외 트리 차이 0, clone 이력에 `Popup/Media` 0건. `.gitignore`가 새 미디어 파일은 무시하고 `.gitkeep`은 무시하지 않음 확인. 미실행: 폐쇄망 split·폴더 연결.
- 상태: 커밋·원격 반영. 20261105·20261106 번들 clone은 쓰지 않고 다음 반입본(RULES 2)부터 split·연결 시작.

## 2026-11-10-08 — dev: TODO73-38 서버 UTF-8 바이트 저장 전 검증 추가

- 이유: TODO73 §10 정합성 보완. 관리자 웹·WPF 입력 제한(2026-11-10-06·07)만으로는 이전 WPF 클라이언트·직접 호출·기존 데이터 재저장 시 폐쇄망 BYTE 컬럼(`VARCHAR2(300 BYTE)`·`VARCHAR2(1000 BYTE)`)에 넘는 값이 들어가 ORA-12899가 날 수 있어 서버에서도 같은 상한을 저장 전에 확인.
- 변경:
  - `PopupUtf8Limits` 추가(`QUIZ_OPTION_TEXT_MAX_BYTES`=300, `TEXT_ANSWER_MAX_BYTES`=1000, `utf8Length`).
  - `PopupQuestionRules.validate`: QUIZ 선택지(서식이면 정규화 뒤 파생 일반 문자열) 300 Byte 초과 시 거부(현재 Byte 포함 메시지). 기존 1~1000자 규칙 유지, 설문 선택지·문항 제목 제외.
  - `PopupService.validateAnswer`: TEXT 문항 `textAnswer` 저장값(trim 후) 1000 Byte 초과 시 저장 전 거부. WPF API는 기존 핸들러로 400 `WPF_BAD_REQUEST`.
  - 자르지 않음. 로컬 스키마·DTO·필드 변경 없음. TODO73 §10·`POPUP_INTERFACE_SPEC` 3.7 보완 갱신.
- 주요 파일: `zero-rule-server/service/core/src/main/java/server/service/core/popup/PopupUtf8Limits.java`, `PopupQuestionRules.java`, `PopupService.java`, `zero-rule-server/service/core/src/test/java/server/service/core/popup/PopupUtf8LimitTest.java`, `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`.
- 검증: 서버 `gradlew test` 268건 통과·13 skip(Oracle 연동)·실패 0. 새 `PopupUtf8LimitTest` 6건(바이트 계산, 퀴즈 선택지 300/301·이모지 경계, 설문 선택지·퀴즈 제목 제외, 서식 선택지 파생 문자열, 주관식 1000/1001 SURVEY·QUIZ·거부 시 저장 0건, trim 후 계산). 상한을 풀면 거부 검사 3건 실패 확인 후 복원. 미실행: 로컬 서버 HTTP 왕복, 원격 개발 DB, 폐쇄망 DB(BYTE 컬럼) 저장.
- 상태: 구현 완료. 커밋·원격 반영. 서버 반입 대기.

## 2026-11-10-07 — dev: TODO73-37 WPF 주관식 응답 UTF-8 1,000 Byte 입력 제한

- 이유: TODO73 §10 확정 정책 구현. 폐쇄망 DB 주관식 응답 컬럼이 `VARCHAR2(1000 BYTE)`라 WPF SURVEY/QUIZ 주관식 입력을 글자 수가 아니라 UTF-8 바이트로 제한해야 함.
- 변경:
  - `Services/Utf8ByteLimit` 추가(`TextAnswerMaxBytes`=1000, `Count`, `Exceeds`).
  - `SurveyPopupView.CreateTextControl`에 `AttachTextAnswerByteLimit` 연결: `TextChanged`에서 1,000 Byte를 넘으면 같은 입력 처리 직후(Dispatcher Send) 직전 유효 값·커서로 되돌림(키보드·IME·붙여넣기·끌어 놓기 공통, 잘라 넣지 않음). 커서 이동만 있을 때도 되돌릴 위치 갱신. 입력칸 툴팁·접근성 도움말에 한도 표시.
  - `ValidateRequiredQuestions`에 제출 직전 바이트 확인 추가(초과 시 현재 Byte 안내 후 제출 중단).
  - `WPF_POPUP_ALL_SPEC`·`WPF_POPUP_MINIMAL_SPEC`(SURVEY 주관식), `POPUP_INTERFACE_SPEC` 3.7 보완(`textAnswer` 1,000 Byte·QUIZ 선택지 300 Byte, 필드 변경 없음), TODO73 §10 체크·구현 결과 기록.
  - 서버 `WpfResultRequest.textAnswer`·선택지 1~1000자 검증과 로컬 스키마(`TEXT_ANSWER CLOB`, `OPTION_TEXT VARCHAR2(1000 CHAR)`)는 변경하지 않음. 폐쇄망 BYTE 컬럼에 넘는 값이 오면 ORA-12899 가능성이 있어 서버 바이트 검증 추가 여부는 결정 대기로 TODO에 기록.
- 주요 파일: `popup-frameWork/Popup/Services/Utf8ByteLimit.cs`, `popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs`, `docs/interfaces/WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/WPF_POPUP_MINIMAL_SPEC.md`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`.
- 검증: `Popup` 빌드 경고·오류 0. `Popup.BehaviorTests`(로컬 전용, Git 제외) 1,724건 통과(새 `CheckTextAnswerByteLimit73`: Byte 계산, 1000/1001 경계, 한글 중간 삽입 거부·커서 복원, 한글→영문 치환, 이모지 경계, 클립보드 붙여넣기 전체 거부, 삭제 후 재입력, 제출 직전 검증 1000/1001, 결과 DTO 값 유지). 제한 연결을 빼면 첫 경계 검사 실패 확인 후 복원. 미실행: 실제 한글 IME 수동 입력, WPF 실화면, 결과 API 실제 전송·원격 개발 DB·폐쇄망 DB 저장.
- 상태: 구현 완료. 커밋·원격 반영. 서버 바이트 검증은 2026-11-10-08에서 추가. 폐쇄망 반입 대기.

## 2026-11-10-06 — dev: TODO73-36 관리자 웹 QUIZ 선택지 UTF-8 300 Byte 입력 제한

- 이유: TODO73 §10 확정 정책 구현. 폐쇄망 DB 선택지 컬럼이 `VARCHAR2(300 BYTE)`라 관리자 웹 QUIZ 선택지 입력을 UTF-8 바이트로 제한해야 함. 착수 전 점검에서 로컬 스키마(`OPTION_TEXT VARCHAR2(1000 CHAR)`)·서버 검증(1~1000자)이 폐쇄망 컬럼과 다름을 확인해 서버·DB는 바꾸지 않고 입력·저장 전 확인만 구현.
- 변경:
  - `popupByteLimit.ts` 추가(`QUIZ_OPTION_TEXT_MAX_BYTES`=300, `utf8ByteLength`, `acceptsByteLimitedChange`, `byteLimitMessage`).
  - `PopupQuestionEditor`: QUIZ 일반 선택지 입력을 `ByteLimitedTextField`로 교체 — 넘는 키보드 입력·붙여넣기 거부(직전 값·커서 유지), IME 조합 중에는 그대로 두고 `compositionend`에서 재확인, 막히면 안내 문구. 이미 넘은 기존 값은 그대로 표시·현재 Byte 안내, 줄이는 편집만 허용. `validatePopupQuestions`에 QUIZ 선택지 300 Byte 확인 추가. 설문 선택지·QUIZ 제목(CLOB)·OX 고정 선택지는 제외.
  - `PopupRichTextEditor`: 선택 prop `maxPlainBytes` 추가 — 서식 없는 문자열이 넘는 편집을 `onChange`로 보내지 않고 직전 내용·커서(모델 경로)로 되돌림, 조합 종료(`change:isComposing`) 시 재확인, 안내 문구 표시(inline 배치 줄바꿈 허용). `richQuestionText=true` QUIZ 선택지에 300 전달.
  - 가이드 `guideData`(props·재사용 안내·함수 설명)·`guideNotices`(`2026-11-10-quiz-option-300-byte`), `POPUP_FRONT_SAMPLE_HANDOVER.md` 갱신.
  - 하네스 `scripts/verify-quiz-option-byte-73.cjs` 추가. `verify-popup-common-sample-69.cjs`는 2026-11-10-03(선택지 자동 번호 제거·QUIZ 제목 서식 편집기) 뒤 낡은 검사(번호 표시 기대·제목 textarea 조회)와 300 Byte를 넘는 긴 선택지(360 Byte) 입력을 새 정책에 맞게 정정.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/popupByteLimit.ts`, `PopupQuestionEditor.tsx`, `PopupRichTextEditor.tsx`, `guide/guideData.ts`, `guide/guideNotices.ts`, `docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md`, `scripts/verify-quiz-option-byte-73.cjs`, `scripts/verify-popup-common-sample-69.cjs`.
- 검증: 웹 `tsc --noEmit` 통과, 변경 파일 eslint 오류 0. `verify-quiz-option-byte-73` 39건 통과(Windows headless Edge, CDP `Input.insertText`·`Input.imeSetComposition`: 300/301 경계, 한글·영문·이모지, 끝·중간 입력과 커서, 붙여넣기, IME 한도 안/초과 확정·조합 중 임시 표시, 삭제 후 재입력, 이전 초과 데이터, 저장 전 확인, 설문·제목 제외, 서식 편집기 경로 전부). 상한을 100000으로 바꾸면 첫 경계 검사 실패 확인 후 복원. 기존 하네스 55(67)·61(121)·69(62)·guide-render(31)·guide-registry(270)·rgstpop-quiz-rule(25)·question-template-picker(7) 통과. 미실행: 실제 한글 IME 수동 입력·관리자 웹 실화면, 서버 저장·재조회, 원격 개발 DB·폐쇄망 DB 저장.
- 상태: 구현 완료. 커밋·원격 반영. 폐쇄망 반입 대기.

## 2026-11-10-05 — scripts: 웹·WPF Git 히스토리 번들 생성 스크립트 추가

- 이유: 폐쇄망에서 웹(2-zero-rule-web)·WPF(3-popup-frameWork) 폴더를 히스토리 번들 clone의 `git subtree split` 브랜치(`web-only`·`fw-only`)에 연결해 pull로 동기화하기로 함(서버는 기존 반입본 방식 유지). 이 방식은 번들마다 커밋 ID가 이어져야 하는데, 번들 재생성 절차가 저장소 밖 임시 스크립트로만 있어 규칙이 바뀔 위험이 있었음.
- 변경:
  - `scripts/export-git-history-bundle.sh` 추가(Git Bash). 1104~1106 번들에 쓴 규칙을 그대로 옮김: 범위 `zero-rule-web`·`popup-frameWork`(MockSso·Popup.slnx·테스트 프로젝트 제외), mailmap 작성자 통일, 개발 DB IP·웹 암호화 키·LoginForm 기본 비밀번호 치환, Co-Authored-By·생성 도구 표기 제거. git-filter-repo 2.47.0 고정.
  - 생성 전 점검을 실패 시 중단으로 강화: 민감값·개인 메일·트레일러·제외 경로·다른 작성자 0건, 치환 대상 4개 파일 외 트리 차이 0건, 직전 번들 HEAD가 새 이력의 조상(연속성). `-r` 커밋 지정, `-p` 직전 번들 지정·`none`, `-o` 출력 폴더 옵션.
  - 번들 README-IMPORT에 폐쇄망 연결 절차(subtree split, init·fetch·reset), 다음 번들 반영 절차, 사용하지 않을 명령(`reset --hard` 등), 치환 파일 `skip-worktree` 안내 추가.
  - `export-offline-package.ps1` 머리 주석·README 7단계, `OFFLINE_WPF_BUILD.md`에 생성 스크립트와 커밋 ID 연속성 조건 기록.
  - `.gitattributes`에 `scripts/*.sh text eol=lf` 추가(`core.autocrlf=true` 체크아웃 시 CRLF로 바뀌어 bash 실행이 실패하지 않도록).
- 주요 파일: `scripts/export-git-history-bundle.sh`, `scripts/export-offline-package.ps1`, `OFFLINE_WPF_BUILD.md`, `.gitattributes`.
- 검증:
  - 재현: `-r 9403689`로 실행 시 1106 번들과 같은 main `3aab7a9`(커밋 231)·같은 COMMIT-MAP 생성.
  - 현재 main(173ae0a): 직전 1106 번들 자동 탐색, 연속성 확인(`3aab7a9` → `4c0ce0c`, 11개 추가), 점검 항목 모두 0건.
  - 폐쇄망 절차 모의: 1106 번들 clone → `web-only` split → 새 번들 `git pull`(fast-forward) → 다시 split 시 이전 `web-only`가 새 브랜치의 조상임을 확인.
  - `bash -n` 구문 확인, `export-offline-package.ps1` PowerShell 구문 오류 0.
  - 미실행: 새 번들의 반입본 포함(`-GitHistoryDir`)·폐쇄망 적용.
- 상태: 커밋·원격 반영. 다음 반입본에서 사용.

## 2026-11-10-04 — dev: 관리자 웹 개발 서버 화면 묶음 필터(DEV_SCENES) 추가

- 이유: 폐쇄망 관리자 웹 `pnpm dev`(Turbopack) 첫 화면 컴파일이 60초대로 확인됨. 로컬 분석 결과 `/`(대시보드)를 컴파일할 때 `scene-router.tsx`의 `dynamic()` 업무 화면 27개(CKEditor·xlsx·date-pickers·Rule 포함)가 모두 함께 컴파일됨(캐시 없음 `/`만 요청해도 기능 청크 27종·197개 생성). 임시로 대시보드만 남기면 컴파일 7.0초 → 2.9초로 일괄 컴파일이 약 60%를 차지. Next 15.5.21 정식판은 Turbopack 영구 캐시(`experimental.turbopackPersistentCaching`)가 canary 전용이라 적용 불가.
- 변경:
  - `scene-router.tsx`: 화면을 SYSTEM·LOG·PDS·RULE·POPUP 묶음으로 나누고 각 화면을 `process.env.DEV_SCENE_OFF_<묶음> === '1' ? DevSceneOff : dynamic(...)`로 감쌈. 대시보드·NotReady는 항상 등록. 꺼진 화면은 제외 안내 문구로 열림. 머리 주석에 동작·화면 추가 방법(조건을 줄마다 직접 써야 상수로 접힘) 기록.
  - `next.config.mjs`: 설정을 phase 함수로 내보내고 `next dev`(PHASE_DEVELOPMENT_SERVER)에서만 `DEV_SCENES`(쉼표 구분, 대소문자 무관, 비우거나 `all`이면 전체)를 묶음별 `DEV_SCENE_OFF_*` env 상수로 변환. `next build`·미지정이면 전부 `'0'`이라 전체 화면이 등록되고 안내 컴포넌트도 번들에서 빠짐. 알 수 없는 묶음은 경고, 켬/끔 묶음을 기동 로그에 출력.
  - `turbo.json` dev 작업 `passThroughEnv: ["DEV_SCENES"]`(turbo 2.x strict env 모드에서 루트 `pnpm dev`로 전달). `main/.env.development.local`로도 지정 가능.
  - `shell/start-dev.ps1`에 `-DevScenes` 옵션 추가. 프론트엔드 개발 가이드에 사용법·측정값 기록.
- 주요 파일: `zero-rule-web/main/src/scene/scene-router.tsx`, `zero-rule-web/main/next.config.mjs`, `zero-rule-web/turbo.json`, `shell/start-dev.ps1`, `docs/developers/frontend/01_개발가이드.md`.
- 검증(로컬 Windows, 캐시 없는 개발 서버에서 `/`만 요청):
  - 미지정: 컴파일 6.9초·응답 10.8초·청크 197·기능 27종(변경 전과 같음).
  - `DEV_SCENES=popup`: 컴파일 3.7초·응답 4.7초·청크 97·기능 3종(CloverMainHome·RgstPop·PopupcommonComponent).
  - `DEV_SCENES=popup,pds,bogus`: PDS·POPUP만 컴파일, BOGUS 경고 출력.
  - 루트 `turbo dev --filter=@zerorule/web`(strict 모드)에서 `DEV_SCENES` 전달·적용 확인.
  - `DEV_SCENES=popup`을 준 채 `next build`(webpack) 성공(28.1초), 필터 미적용(룰 화면 포함, 안내 문구 번들 0건).
  - 웹 `tsc` 오류 0, 변경 파일 eslint 오류 0. `start-dev.ps1` PowerShell 구문 오류 0.
  - 미실행: 꺼진 화면을 사이드바에서 여는 실화면 확인, 폐쇄망 적용·실측(폐쇄망 `scene-router.tsx`는 등록 화면이 달라 묶음 조건을 그쪽 화면에 맞춰 반영 필요).
- 상태: 구현 완료. 커밋·원격 반영. 폐쇄망 반입 대기.

## 2026-11-10-03 — dev: QUIZ 문항 제목 RichTextEditor 통일·선택지 자동 번호 제거

- 이유: 2026-11-10 확정 TODO 구현. 퀴즈 문항 제목 입력 방식을 OX 여부와 무관하게 하나로 맞추고 선택지 입력칸의 자동 번호 표시를 제거. 착수 전 정합성 점검에서 TODO 파일명(`일반입력`)과 본문(RichTextEditor 통일)이 어긋나고 가이드·인계 문서에 「퀴즈 OX 제목만 서식 편집기」 기준이 남아 있음을 확인해 함께 정리.
- 변경:
  - `PopupQuestionEditor`: 제목 분기를 `quiz || richQuestionText`로 변경. QUIZ 제목은 항상 `PopupRichTextEditor`(compact), SURVEY 제목은 기존 동작(기본 일반 입력) 유지. `title`·`titleBlocks` 저장 방식(`initialRich`·`richValue`)은 그대로. 일반 선택지 `startAdornment` 번호 제거, `aria-label`·`optionId`·「N번 문항」 표시 유지. props·함수 주석 갱신.
  - `richQuestionText=true` 선택지 편집기의 `inlineLabel` 번호는 TODO 범위(일반 `TextField`) 밖이라 유지.
  - 가이드 `guideData`·`GuideStartTab` 설명 갱신, `guideNotices`에 2026-11-10 변경 공지 추가. `POPUP_FRONT_SAMPLE_HANDOVER.md` 편집기 설명 갱신. TODO73 요약 항목에 대체 연결 추가.
  - TODO 문서 파일명을 본문에 맞게 정정하고 체크·구현 결과 기록.
  - 하네스에 설문 선택지 번호 미표시, 퀴즈 선다형 새 문항 제목 서식 편집기, 기존 퀴즈(복수·주관식·OX) 제목 전체 서식 편집기 검사 추가.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx`, `guide/guideData.ts`·`guideNotices.ts`·`tabs/GuideStartTab.tsx`, `scripts/verify-survey-rich-text-55.cjs`, `docs/design/20261110_QUIZ_문항제목_RichTextEditor_선택지채번제거_TODO.md`, `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`, `docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md`.
- 검증: `tsc --noEmit` 통과, 변경 파일 eslint 통과, `node scripts/verify-survey-rich-text-55.cjs` 67건 통과(Windows headless Edge). 이전 편집기 코드로 되돌려 실행 시 새 검사 실패 확인 후 복원. 서버 저장·재조회 실화면, 폐쇄망 반입 미실행. 서버·DB·WPF·API 계약 변경 없음(WPF MINIMAL·ALL 스펙 영향 없음).
- 상태: 구현 완료. 커밋·원격 반영.

## 2026-11-10-02 — doc: QUIZ 문항 제목 RichTextEditor·선택지 채번 제거 TODO

- 이유: 관리자 퀴즈 문항 제목 편집 방식과 선택지 입력 자동 번호 표시를 단순화할 요구사항 확정.
- 변경: 문항 제목 RichText/TextField 삼항 분기를 QUIZ에서 제거하고 RichTextEditor로 통일하도록 TODO 정의. title/titleBlocks 저장 유지, SURVEY 제목 동작 보존, 선택지 startAdornment 채번 제거, aria-label·optionId 유지 및 검증 기준을 명시. 최초 문서의 일반 TextField 통일 표현을 RichTextEditor로 정정.
- 주요 파일: `docs/design/20261110_QUIZ_문항제목_RichTextEditor_선택지채번제거_TODO.md`(2026-11-10-03에서 본문과 맞게 파일명 정정, 최초 `…_일반입력_…`), `version-history/CHANGELOG.md`.
- 검증: Git 기준 `PopupQuestionEditor.tsx` 분기·선택지 입력 코드 정적 확인. 구현·타입 검사·실화면 검증 미실행.
- 상태: TODO 문서 반영·정정. 구현 대기.

## 2026-11-10-01 — docs: PU001 확정 정책·검증 시나리오 정리

- 이유: 참여형 합불·완료 분리 이후 남은 이전 정책 표현과 검증 예시를 정리한다.
- 변경: TEXT·IMAGE 스크롤은 별도 정책 없이 화면 확인으로 관리. Q3는 확정 정책의 실연계 확인으로 분류하고 참여형의 미달·동점·초과 검증 사례를 추가. WPF 합불과 서버 완료 책임을 구분.
- 주요 파일: PU001 요구사항·확인요청 문서, ACTIVE_TASKS, POL-06, POLICY, POPUP_INTERFACE_SPEC.
- 검증: WPF 채점→결과 생성→서버 저장 경로와 문서 정적 대조. Windows·실서버 미실행.
- 상태: 문서 정리 완료.

## 2026-11-09-12 — dev: PU001 참여형 퀴즈 계약·스펙 문서 반영

- 이유: 조회 `requiresPassing` 추가와 참여형 `passed` 의미 변화를 인터페이스 계약·WPF 스펙·인계 문서에 맞춤(AGENTS 규칙: WPF 기능 변경 시 MINIMAL·ALL 함께 갱신).
- 변경: `POPUP_INTERFACE_SPEC` 3.7 보완 항목, popup 필드표 `requiresPassing`, QUIZ 실패/성공 흐름, 결과 `passed`·§10.6 완료 처리 문구. `WPF_POPUP_MINIMAL_SPEC`(미통과 동작·통과 판정), `WPF_POPUP_ALL_SPEC`(RequiresPassing 행·제출 조건). WPF 예제 JSON(`WPF-01-popup-types*.json`, 계약서·MINIMAL 예시)에 `requiresPassing: true`. `POPUP_FRONT_SAMPLE_HANDOVER` 퀴즈 유형 행, TODO73 §3-1 갱신 표기, PU001 TODO §7 체크·구현 결과.
- 주요 파일: `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `WPF_POPUP_MINIMAL_SPEC.md`, `WPF_POPUP_ALL_SPEC.md`, `docs/interfaces/examples/WPF-01-popup-types.json`, `WPF-01-popup-types-minimal.json`, `POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md`.
- 검증: 예제 JSON 파싱 확인. Word·PDF·Excel(v3.7 산출물) 미갱신.
- 상태: 커밋 완료, 원격 반영.

## 2026-11-09-11 — dev: PU001 참여형 퀴즈 관리자 웹 기준 개수·quizTypeCode

- 이유: PU001 TODO §7 구현. 참여형 합격 기준 입력과 3개 유형의 저장·복원(유형 코드)이 필요.
- 변경:
  - `AdminPopupDetail.quizTypeCode`. `popupQuestionCodes`에 `QUIZ_RULE_TO_TYPE_CODE`·`quizRuleOfCode`.
  - `popupQuizRule`: `readQuizRule` 코드 우선(없으면 기존 점수 판정), `withQuizRule`이 `passingScore`(참여형·커트라인 N, 만점 문항 수)와 `quizTypeCode` 기록, 참여형도 1~문항 수 검증, `quizRequiresPassing` 추가. `PopupQuizRuleFields` 참여형 기준 개수 입력 복원.
  - 미리보기 `PopupPreview`·`popupQuizResultNotice`: 참여형 미달은 실패·재응시·보조 닫기 없이 완료 안내. `toSaveRequestPopup`은 비QUIZ에서 `quizTypeCode` 제거.
  - `PopupEditorDialog`: 문항 템플릿 적용 시 퀴즈 유형·개수가 초기화되던 기존 문제 수정(적용 전 `withQuizRule` 반영).
  - 샘플(`popupSampleData`·IS063M02Sample)·가이드(데이터·공지·실행기·타입 예시·시작 탭) 반영.
  - 하네스: `verify-rgstpop-quiz-rule`(참여형 저장·재조회, 커트라인 N=문항 수 보존, 코드 없음 대체), `verify-popup-common-sample-69`, `verify-popup-transform-64`, `verify-completion-ux-43`(참여형 미달 미리보기) 갱신.
- 주요 파일: `zero-rule-web/sub/domain/src/model/PopupAdmin.ts`, `zero-rule-web/main/src/features/PopupcommonComponent/popupQuizRule.ts`, `PopupQuizRuleFields.tsx`, `PopupPreview.tsx`, `popupQuizResultNotice.ts`, `popupEditorTransform.ts`, `RgstPop/PopupEditorDialog.tsx`, `scripts/verify-rgstpop-quiz-rule.cjs`.
- 검증: 웹 tsc·eslint 통과. rgstpop-quiz-rule 25·common-sample-69 62·transform-64 78·completion-ux-43 86·survey-rich-text-55 64·preview-61 121·guide-render 31·guide-registry 261·pick-fields 34·rich-text-49 75·image-preview 54 통과. 템플릿 적용 수정은 하네스 스텁에 템플릿이 없어 미검증. 실서버 연동·실화면 미실행.
- 상태: 커밋 완료, 원격 반영.

## 2026-11-09-10 — dev: PU001 참여형 퀴즈 WPF requiresPassing 제출 분기

- 이유: PU001 TODO §7 구현. 참여형은 기준 미달이어도 제출·완료하고 실제 합불을 `passed`로 보내야 함.
- 변경:
  - 조회 `PopupResponseDto.RequiresPassing`(bool?) → `PopupFactory` → `SurveyPopupView` → `SurveySubmission.RequiresPassing`(QUIZ·VIDEO+QUIZ만).
  - `PopupManager.SubmitSurveyResult` 차단 조건 `isQuiz && passed == false && QuizResultNotice.RequiresPassing(submission)`(값 없으면 기존 passingScore 판정). 참여형 미달은 `score`·`passed:false`로 적재하고 참여 완료 안내 후 종료(실패·보조 닫기 경로 미진입).
  - `QuizResultNotice.Classify`에 requiresPassing 분기(false 참여형, true 만점/커트라인, null 기존). `QuizGrader`는 기존 `score >= passingScore` 유지.
  - Demo: `DemoPopupGateway`는 유효한 QUIZ 제출을 합불 무관 완료, `DemoJsonValidator.KnownTop`·boolean 검사에 `requiresPassing`, DEMO-QUIZ-001에 `requiresPassing: true`(DEMO-VIDEO-QUIZ는 필드 없는 대체 판정 샘플). `popup-frameWork/README.md` 흐름 갱신.
  - `scripts/PopupWindowTests` `CheckRequiresPassingS7` 추가(참여형 5·3점 제출, 기준 동일 점수, 커트라인·만점 차단, 필드 없음 대체 판정, QUIZ·VIDEO+QUIZ 창 실제 제출, 데모 완료 처리).
- 주요 파일: `popup-frameWork/Popup/Managers/PopupManager.cs`, `Managers/QuizResultNotice.cs`, `Dtos/PopupResponseDto.cs`, `Views/Contents/SurveyPopupView.xaml.cs`, `Services/DemoPopupGateway.cs`, `DemoJsonValidator.cs`, `scripts/PopupWindowTests/Program.cs`.
- 검증: `dotnet build popup-frameWork\Popup.slnx` 경고·오류 0. PopupWindowTests 521건(CheckVideoQuizAspect60 포함) 통과, ApiDemoTests 110·RichTextTests 113 통과. 실화면·실서버 연동 미실행.
- 상태: 커밋 완료, 원격 반영.

## 2026-11-09-09 — dev: PU001 참여형 퀴즈 유형 코드 저장·제출 완료 분리(서버·DB)

- 이유: PU001 TODO §7 구현. 참여형에도 합격 기준을 두고 합불을 기록하되 유효한 제출은 완료로 처리해야 하며, 관리자 화면이 3개 유형을 점수만으로 구분할 수 없어 유형 코드 저장이 필요.
- 변경:
  - DB `23_popup_quiz_type_oracle.sql` 신규: `POPUP_NOTICE.QUIZ_TYPE_CD VARCHAR2(2 CHAR)`·`CK_POPUP_QUIZ_TYPE_CD`(NULL 또는 00·01·02)·COMMENT, 기존 QUIZ 이관(PASSING_SCORE NULL·0 이하 → 00, 배점 합 이상 → 01, 그 외 → 02), 멱등. `01_popup_schema_oracle.sql`·`db/oracle/README.md` 반영.
  - `PopupQuizType` 신규(코드 상수·`requiresPassing` 파생). 관리자 저장·상세 `quizTypeCode`(QUIZ만, 없으면 점수로 파생, `01`은 통과 점수 = 총점만 허용, 알 수 없는 코드 거부). WPF 조회 `WpfPopupItem.requiresPassing`(00 false, 01·02 true, 코드 없음·비QUIZ 생략).
  - 제출 완료 분리: `markPopupCompleted` 인자를 `completedYn`으로 바꾸고 유효한 제출은 항상 `Y`. `TOTAL_SCORE`·`PASSED_YN`은 WPF `score`·`passed` 그대로. 결과 API JSON 변경 없음. 전체 JSON 샘플·검증기에 `requiresPassing` 규칙 추가.
  - 테스트: `PopupSubmitScoreTest`(불합격 제출 완료 기대값 Y, 참여형 기준 5·3점), `PopupAdminQuestionsTest` 9건, `WpfResultProcessorTest`, `WpfPopupControllerTest`(requiresPassing 직렬화), `PopupQuestionDatabaseTest`(참여형 왕복·미달 완료).
- 주요 파일: `db/oracle/23_popup_quiz_type_oracle.sql`, `zero-rule-server/domain/.../PopupQuizType.java`, `PopupResponseDto.java`, `wpf/WpfPopupItem.java`, `repo/core/.../PopupMapper.xml`, `service/core/.../PopupService.java`, `PopupQuestionRules.java`.
- 검증: gradle 단위 테스트 repo/core 10·service/core 188(실DB 9 건너뜀)·web/api 59·app 5 실패 0. 로컬 XE에 23 적용(QUIZ 1행 01 이관, 재실행 SKIP) 후 실DB 테스트 PopupQuestionDatabaseTest 5/5·WpfDeliveredResult 1/1·WpfQuizRegression 1/1 통과, WpfPopupDatabaseTest 2건 실패(로컬 샘플 게시 기간 2026-10-19 종료로 조회 null, 이번 변경과 무관). 원격 개발 DB는 첫 시도 `ORA-12170` 접속 시간 초과 후 같은 날 재실행해 적용(컬럼·제약·COMMENT 추가, QUIZ 1행 `01` 이관, 유형 없는 QUIZ 0).
- 상태: 커밋 완료, 원격 반영. 원격 개발 DB 적용 완료.

## 2026-11-09-08 — PU001 참여형 퀴즈 채점·완료 분리 정의

- 이유: 참여형에서 통계 기준 미달도 기록하면서 유효한 제출을 완료로 처리할 필요.
- 변경: POPUP_NOTICE E0090 유형 코드 저장, 조회 응답 최상위 `requiresPassing`(참여형 false; 조회 필드를 `passed`로 바꾸는 안은 결과 `passed`와 의미가 반대로 읽혀 미채택), WPF 미달 전송 차단 분기, 유효한 SUBMITTED 완료 처리와 채점값 저장 분리, 결과 JSON 유지 및 구버전 배포 순서 정의. 전달 건 정책 스냅샷은 범위에서 제외.
- 주요 파일: docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md.
- 검증: 현행 WPF·서버의 passed 사용 경로와 결과 DTO 대조.
- 보완: 필드 이름 결정 기록, 스펙 문서·데모 검사기·DB 스크립트·TODO73 정리 항목 추가.
- 상태: TODO 반영, 원격 반영 / 구현 대기.

## 2026-11-09-07 — dev: TODO73 문항 편집기 richQuestionText·maxQuestions props

- 이유: 일반 텍스트 입력(-05)과 최대 30문항(-04)이 편집기 안에 고정돼 화면마다 선택할 수 없어 선택 props로 전환 가능하게 함(TODO73-34·35).
- 변경:
  - `PopupQuestionEditor`: `richQuestionText?: boolean`(기본 false, true면 모든 제목·선택지 서식 편집기 + 서식 블록 저장, 정답·삭제 칸 높이 36px), `maxQuestions?: number`(기본 `QUESTION_MAX` 30; 헤더·추가 비활성·초과 안내).
  - `validatePopupQuestions`: 네 번째 인자 `maxQuestions`(기본 30) 추가. 기존 호출부는 인자 생략으로 동작 동일.
  - 가이드 컴포넌트 표·실행기 입력·공지, 인계 문서 `PopupQuestionEditor` 행, TODO73 §9 추가.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx`, `guide/guideData.ts`, `guide/guideRunners.tsx`, `guide/guideNotices.ts`, `scripts/verify-survey-rich-text-55.cjs`, `scripts/verify-survey-rich-text-55-entry.tsx`, `docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md`, TODO73 문서.
- 검증: 웹 `tsc`·eslint 통과. `verify-survey-rich-text-55` 64건(서식 편집기 모드·선택지 서식 저장, `maxQuestions=3` 표시·추가 비활성·초과 안내·검증 인자, 기본 30 유지 추가), `verify-popup-common-sample-69` 61건, `verify-popup-preview-61` 121건, `verify-popup-guide-render` 31건, `verify-popup-guide-registry` 276건 통과. 로컬 관리자 웹 실화면 미실행.
- 상태: 커밋 완료, 원격 반영. Trello 카드 73 갱신.

## 2026-11-09-06 — dev: TODO73 가이드 시작 탭 PopupAdmin 타입 안내

- 이유: TODO73 §8(73-31~33) 구현. 공통 컴포넌트를 쓰는 화면에서 관리자 팝업 타입의 역할·포함 관계와 입력·상세·저장 값 차이를 가이드에서 바로 확인할 수 있도록 함.
- 변경:
  - `GuideStartTab`: `3. 데이터 타입(PopupAdmin.ts)` 절 추가(기존 `기존 팝업 등록 화면`은 4번). `@local/domain` import, `PopupType`·`AdminPopupDetail`·`PopupQuestion`·`PopupOption` 역할, 포함 관계 트리, `Partial<AdminPopupDetail>`·`AdminPopupDetail`·저장 요청(`pickPopupFields`/`toSaveRequest` → `PopupSaveRequest`) 차이, 최소 입력·퀴즈(OX형+선다형) 예시, `title`·`text`와 서식 블록 관계(-05 일반 입력 반영), OX 판별, 최대 30문항 안내.
  - `guide/guideTypeExamples.ts` 신규: 예시 값을 실제 타입으로 선언해 웹 `tsc`가 모델 변경 시 예시 불일치를 잡게 하고, 화면은 그 값을 코드 문자열로 표시. 별도 가이드 예제 타입 검사 스크립트는 없어 웹 타입 검사에 연결.
  - `verify-popup-guide-render`: 시작 탭 타입 안내·예시 검사 2건 추가.
  - TODO73 문서 상태 줄에 §6~§8 완료 일자 반영.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/guide/tabs/GuideStartTab.tsx`, `guide/guideTypeExamples.ts`, `scripts/verify-popup-guide-render.cjs`, TODO73 문서.
- 검증: 웹 `tsc`·eslint 통과. `verify-popup-guide-render` 31건(기존 탭·실습 이동·시작 탭 문구 규칙 포함), `verify-popup-guide-registry` 272건 통과. 로컬 관리자 웹 실화면 미실행.
- 상태: 커밋 완료, 원격 반영. Trello 카드 73 갱신.

## 2026-11-09-05 — dev: TODO73 설문·퀴즈 문항 제목·선택지 일반 텍스트 입력

- 이유: TODO73 §7(73-28~30) 구현. OX 외 문항은 서식 없이 일반 문자열로 입력하기로 정해 문항 편집기를 분기.
- 변경:
  - `PopupQuestionEditor`: `quiz && isOxQuestion(q)`인 문항만 제목 서식 편집기를 유지하고, 그 외 문항(설문 전체·퀴즈 선다형·기존 복수/주관식)의 제목과 선택지는 `TextField multiline`으로 입력. 설문은 OX 답안 유형이 없어(0089는 퀴즈 전용) 선택지가 O·X여도 일반 입력으로 둠 — 입력 도중 편집기가 바뀌는 문제 회피.
  - 표시값은 `title`·`text` 우선, 비어 있으면 `blocksToPlainText`로 서식 글자 복원. 입력 시 해당 `titleBlocks`·`textBlocks`를 `null`로 비워 이전 서식이 미리보기·저장에서 우선되지 않게 함. 열기만 한 문항은 객체를 바꾸지 않음. 줄바꿈 그대로 저장. 접근성 이름 `N번 문항 제목`·`N번 문항 선택지 M`, 선택지 번호는 입력칸 앞 표시, 정답·삭제 칸 높이 40px로 정렬.
  - 가이드: `PopupQuestionEditor` 설명과 공지(일반 텍스트 입력·최대 30문항·인라인 미리보기 크기 안내, -04 변경 포함) 추가. 인계 문서 `PopupQuestionEditor` 행 갱신.
  - 하네스: `verify-survey-rich-text-55` 1~6절을 일반 입력 기준으로 교체하고 30문항 상한 절(-04 요건) 추가. `verify-popup-common-sample-69`의 제목·선택지 측정 대상을 입력칸으로 바꾸고 `문항 추가` 정렬 검사를 감싼 요소 기준으로 조정.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx`, `guide/guideData.ts`, `guide/guideNotices.ts`, `scripts/verify-survey-rich-text-55.cjs`, `scripts/verify-popup-common-sample-69.cjs`, `docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md`, TODO73 문서.
- 검증: 웹 `tsc`·eslint 통과. `verify-survey-rich-text-55` 59건(서식 문항 열기·블록 복원·데이터 무변경, 선택지·제목 수정 시 해당 블록만 null, 줄바꿈, 삭제 후 ID 유지, 빈 제목·1000자 차단, 주관식 제목, 퀴즈 OX 서식 제목·정답, 유형 전환, 기존 유형 보존, 미리보기), `verify-popup-common-sample-69` 61건, `verify-rich-text-49` 75건, `verify-popup-pick-fields` 34건, `verify-popup-transform-64` 77건, `verify-image-preview` 54건, `verify-popup-guide-registry` 272건 통과. 로컬 관리자 웹 실화면·서버 저장 왕복·WPF 표시 확인·폐쇄망 미실행.
- 상태: 커밋 완료, 원격 반영. Trello 카드 73 갱신.

## 2026-11-09-04 — dev: TODO73 MUI slotProps 전환·최대 30문항·인라인 미리보기 크기 안내

- 이유: TODO73 §6(73-19~27) 구현. 설문·퀴즈 편집기의 MUI v7 제거 예정 속성 정리, 관리자 편집기 문항 수 상한 고정, 축소 표시되는 인라인 미리보기의 크기 차이 안내.
- 변경:
  - `PopupQuestionEditor`: 통과 점수 `inputProps` → `slotProps.htmlInput`, 배점 `InputLabelProps` → `slotProps.inputLabel`(MUI 6.5.0, 값·동작 동일). 해당 편집기에 `InputProps`·`FormHelperTextProps`·`SelectProps` 사용은 없었고, Radio·Checkbox `inputProps`는 6.x에서 deprecated가 아니어서 유지. 다른 공통 파일은 범위 제한으로 미변경.
  - `QUESTION_MAX = 30`(index.ts 공개). 헤더 `문항 N/30`, 30개면 `문항 추가` 비활성과 사유 표시, 29개 이하로 줄면 재활성. 30개 초과 유입(템플릿·기존 자료)은 자르지 않고 `role=alert` 안내, `validatePopupQuestions`가 같은 문구로 저장 차단. 서버·WPF·저장 JSON 미변경.
  - `InlinePopupPreview`: 제목과 `실제 크기로 보기` 사이에 `실제 팝업 크기와 다를 수 있습니다.`(caption·회색). 줄바꿈 허용 행, 버튼은 오른쪽 끝 유지, 실제 크기 모달에는 미표시. `title=""`이면 제목 요소 생략.
- 주요 파일: `zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx`, `InlinePopupPreview.tsx`, `index.ts`, `scripts/verify-popup-preview-61.cjs`, `docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md`, `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`.
- 검증: 웹 `tsc --noEmit`·eslint 통과(기존 `popupRichText.ts` 경고 1건). `verify-popup-preview-61` 121건 통과(안내 위치·240px 줄바꿈 겹침 없음·모달 미표시 추가). 30문항 상한 하네스(29→30→29, 31문항 유입·저장 차단)는 `verify-survey-rich-text-55`에 넣어 다음 항목(-05) 커밋에 포함, 전체 작업 기준 59건 통과. 로컬 관리자 웹 실화면·서버 저장 왕복·폐쇄망 미실행.
- 상태: 커밋 완료, 원격 반영. Trello 카드 73 갱신.

## 2026-11-09-03 — TODO73 PopupAdmin 타입 가이드 정의

- 이유: 공통 컴포넌트 가이드에서 관리자 팝업 타입의 역할과 데이터 구조를 확인할 수 있도록 요건 정의.
- 변경: TODO73 §8에 타입 관계, 예제 및 검증 항목 추가.
- 주요 파일: docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md.
- 검증: 현행 모델과 가이드 시작 탭 정적 대조. 구현 및 타입 검사 대기.
- 상태: 정의서 반영 / 구현 대기.

## 2026-11-09-02 — TODO73 설문·퀴즈 일반 텍스트 입력 정의

- 이유: OX 외 문항을 일반 텍스트 입력으로 편집할 수 있도록 요구사항 정리.
- 변경: TODO73 §7에 73-28~73-30 추가. OX 분기, 기존 서식 데이터 처리, 검증 기준 정의.
- 주요 파일: docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md.
- 검증: 현행 문항 편집기와 툴바 옵션 정적 대조. 타입 검사·화면 검증은 구현 단계에서 수행.
- 상태: 정의서 반영 / 구현 대기.

## 2026-11-09-01 — dev: TODO73 MUI 속성·30문항 상한·미리보기 안내 정의

- 이유: 설문·퀴즈 에디터의 MUI deprecated 속성을 정리하고, 문항 최대 개수 30개 및 우측 인라인 미리보기 크기 차이 안내를 UI 요구사항으로 고정.
- 변경: TODO73 §6에 73-19~73-27 추가. `inputProps`·`InputProps`·`InputLabelProps`·`FormHelperTextProps`·`SelectProps`의 `slotProps` 전환 점검, 설문·퀴즈 최대 30문항/개수 표시/초과 데이터 처리, 우측 제목·실제 크기 버튼 사이 '실제 팝업 크기와 다를 수 있습니다.' 문구 및 반응형 표시 정의. 기존 3분할·JSON·서버/WPF 계약 유지.
- 주요 파일: `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: 요구사항과 기존 TODO73/61의 관련 범위 정적 대조. 코드·UI 변경, 타입 검사, 빌드, 로컬·폐쇄망 실화면 검증 미실행.
- 상태: TODO 문서 반영 및 원격 커밋 완료. 구현 미착수. 변경 이력은 후속 문서 커밋으로 기록.


## 2026-11-06-06 — dev: TODO61 IMAGE 실제 크기 미리보기 모서리·그림자 수정

- 이유: 폐쇄망 관리자 웹의 IMAGE 실제 크기 미리보기에서 모서리가 직각, 그림자가 이중으로 표시됨. 로컬 재현 결과 그림자 이중 표시는 규칙 유무와 무관한 저장소 코드 문제이고, 직각은 `.MuiDialog-root .MuiPaper-root` 계열 규칙이 내부 Paper를 덮는 충돌로 확인. IMAGE만 틀 패딩 24px(WPF 그림자 여백 대응) 때문에 내부 Paper 모서리가 드러남.
- 변경: IMAGE 일반 창의 Dialog Paper `boxShadow: none`으로 그림자를 내부 Paper 하나로 정리. 내부 Paper 둥글기를 `'&&&'`로 지정해 같은 규칙보다 우선 적용(FULLSCREEN 0 유지, `!important` 미사용). 24px 패딩·창 크기·다른 유형의 Dialog 그림자 변경 없음. 폐쇄망 CSS 미변경.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx, zero-rule-web/main/src/features/PopupcommonComponent/PopupPreviewDialog.tsx, scripts/verify-popup-preview-61.cjs, docs/design/61_관리자_미리보기_컴포넌트화_TODO.md.
- 검증: `tsc`·변경 파일 eslint 오류 0. 폐쇄망 규칙을 가정해 주입한 headless Edge 측정에서 IMAGE ADAPTIVE·FIT_TO_IMAGE·ORIGINAL·RATIO 모서리 직각 → 6px, 그림자 2겹 → 1겹, 창 560×420·내부 512×372 유지, FULLSCREEN 0 유지, TEXT·VIDEO·SURVEY·QUIZ 크기·Dialog 그림자 유지. `verify-popup-preview-61` 118건(신규 52건, 수정 전 코드에서는 그림자 검사 실패 확인), `verify-image-preview` 54건, `verify-popup-common-sample-69` 61건, `verify-completion-ux-43` 84건, `verify-survey-rich-text-55` 53건, `verify-popup-transform-64` 77건, `verify-popup-guide-render` 29건 통과. 폐쇄망 규칙 원본 확인, 폐쇄망 실화면, 로컬 관리자 웹 실화면, `next build`는 미실행.
- 상태: 커밋에 포함, 원격 반영. 61-12 폐쇄망 CSS 원본 추적과 61-15·16의 폐쇄망 비교는 미완료. 폐쇄망 반입 대기.

## 2026-11-06-05 — dev: TODO61 IMAGE 실제 크기 미리보기 radius·shadow 충돌 정의

- 이유: 폐쇄망 관리자 웹에서 IMAGE 타입의 실제 크기 미리보기만 모서리 둥글기가 0으로 표시되고, Dialog와 내부 Paper의 그림자가 중첩되어 보이는 증상을 확인.
- 변경: TODO61에 61-12~61-16 추가. 폐쇄망 CSS의 `.MuiDialog-root .MuiPaper-root` 적용 원본 추적, Dialog Paper와 PopupPreview Paper의 `border-radius`/그림자 책임 비교, IMAGE 모드별·FULLSCREEN·다른 팝업 유형 회귀검증을 정의. 잘못된 테스트 이미지 경로로 인한 깨진 이미지는 이번 이슈에서 제외.
- 주요 파일: `docs/design/61_관리자_미리보기_컴포넌트화_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: 제공된 DevTools·화면 사진과 GitHub 현재 소스의 관련 설정을 정적 대조. 폐쇄망 CSS 선언 원본 미확인, 실화면 추가 재현·코드 수정·테스트 미실행.
- 상태: TODO 문서 커밋 `4bd2c59e` 반영. 구현 및 원인 확정 미완료. 변경 이력은 후속 커밋으로 보완.


## 2026-11-06-04 — dev: API Demo 일반 로그인 검증·비밀번호 처리 삭제

- 이유: 에이전트 로그인 요청은 `lgonId`·`classCode`·`linkYn`뿐이고 SSO는 Windows 자격 증명을 사용해 비밀번호 개념이 없음. API Demo 일반 로그인 검증에만 쓰이던 비밀번호 처리가 에이전트에 비밀번호가 있는 것처럼 보여 정리.
- 변경: `HttpExchangeRecord`의 `PasswordProperties`·`RedactPasswords`·`RedactNode` 삭제. ApiDemoTests의 비밀번호 가리기 검사와 실제 서버 회귀(`POPUP_DEMO_REAL_*`) 삭제, 로그인 흐름 검사는 비밀번호 없는 본문과 테스트 전용 경로 `/api/demo/login`으로 전환해 입력 검증·실패 구분·401 재로그인·연결 변경·토큰 마스킹 검사 유지. README·인터페이스 명세의 일반 로그인 안내 삭제. 토큰 입력용 `PasswordBox`, 토큰 마스킹, 웹이 쓰는 서버 `/api/auth/login`은 유지. API Demo 로그인 JSON은 자유 입력이라 민감값을 넣으면 HTTP 상세에 그대로 표시되며 README에 입력 금지 안내 추가.
- 주요 파일: popup-frameWork/Popup/Services/HttpExchangeRecorder.cs, popup-frameWork/Popup/Services/Auth/WpfLoginClient.cs, popup-frameWork/Popup/DemoWindow.Api.cs, popup-frameWork/README.md, scripts/ApiDemoTests/Program.cs, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/20261104_DEMO_API_master로그인_팝업연동_입력UI_회귀검증_TODO.md.
- 검증: WPF 빌드 성공, `ApiDemoTests` 110건 통과(비밀번호 전용 검사 삭제로 114건에서 감소). 소스에 `PasswordProperties`·`RedactPasswords`·`POPUP_DEMO_REAL` 참조 없음을 확인. `PopupWindowTests`, 실제 서버·폐쇄망 호출은 미실행. 인터페이스 명세 Word·PDF는 재생성하지 않음.
- 상태: 커밋에 포함, 원격 반영. 폐쇄망 반입 대기.

## 2026-11-06-03 — 팝업 헤더 로고 리사이즈 스크립트 추가

- 이유: 반입한 CI 이미지(240×240, 여백 많음)를 헤더 로고 칸(100×24, Uniform)에 그대로 넣으면 그림이 약 15×4로 작게 표시되어, 여백을 자르고 칸 비율에 맞춘 이미지가 필요.
- 변경: `scripts/resize-popup-header-logo.ps1` 추가(System.Drawing, 추가 설치 없음). 왼쪽 위 픽셀 색을 배경으로 판단해 투명 처리하고 그림 영역만 잘라 비율을 유지한 채 칸 오른쪽 가운데에 배치. 기본 출력 400×96(4배). 원본 덮어쓰기 차단, 기존 출력은 `-Force`일 때만 교체. `hyundaiCi.png`로 `docs/interfaces/examples/hyundaiCi.header.png`(Git 제외)를 생성. WPF `HeaderLogo.png`와 웹 `popup-header-logo.png`는 교체하지 않음.
- 주요 파일: scripts/resize-popup-header-logo.ps1, version-history/CHANGELOG.md.
- 검증: 원본 그림 영역 150×44 → 출력 400×96(그림 327×96), 모서리 투명·그림 불투명 확인. 검은 배경 합성 이미지로 400×96·100×24 표시 형태 확인. 기존 출력 차단·입출력 동일 경로 차단 확인. WEBP 입력은 오류로 중단됨을 확인(PNG 입력 전용). WPF 실행·관리자 웹 표시는 미실행.
- 상태: 커밋에 포함, 원격 반영. 생성 이미지는 Git 제외이며 반입본에 미포함.

## 2026-11-06-02 — dev: TODO69 설문·퀴즈 3분할 입력 밀도 조정

- 이유: IS063M02 중앙 문항 편집 열에서 입력칸이 세로로 길어 한 번에 보이는 문항 수가 적음. 측정 결과 compact 편집기의 40px 지정이 CKEditor 기본 패딩(상하 16px)·문단 여백(12px)에 밀려 실제 80px로 표시되고 있었음.
- 변경: 3열 구조를 유지하고 입력 크기·간격·정렬만 조정. compact 입력칸 최소 높이 34와 선택자 우선순위 수정, 문항 제목 라벨 행 축소, Select `size=small`과 flex 줄바꿈, 선택지 번호·입력칸·서식·삭제 한 줄 배치(`PopupRichTextEditor.inlineLabel` 추가), 편집기 OX 칸 높이 52 → 44, 삭제 버튼 32px·추가 버튼 왼쪽 정렬, 카드 여백 축소. compact를 쓰는 콘텐츠 설명 입력칸도 함께 낮아짐. 저장 형식·업무 로직·미리보기·WPF 변경 없음.
- 측정: 퀴즈 문항 카드 559 → 329px, 입력칸 80 → 34px, 선택지 한 줄 113 → 36px, Select 56 → 40px(샘플 1번 문항, 중앙 열 472px).
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupQuestionEditor.tsx, PopupRichTextEditor.tsx, sample/IS063M02Sample.tsx, guide/guideData.ts, guide/GuideSavePartsTab.tsx, guide/guideNotices.ts), scripts/(verify-popup-common-sample-69.cjs, verify-survey-rich-text-55.cjs, verify-rich-text-49.cjs), docs/design/69_PopupcommonComponent_공통화_샘플페이지_TODO.md, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md.
- 검증: `tsc`·변경 파일 eslint 오류 0. `verify-popup-common-sample-69` 61건(1400·1024px 3열 유지, 가로 넘침·Select 잘림 없음, 선택지 한 줄 정렬, 긴 선택지 줄바꿈, 편집기 재마운트 없음, 크기 변경 후 저장값 동일, 미리보기 반영), `verify-survey-rich-text-55` 53건, `verify-rich-text-49` 75건, `verify-completion-ux-43` 84건, `verify-popup-preview-61` 66건, `verify-question-template-picker` 7건, `verify-popup-guide-render` 29건, `verify-popup-guide-registry` 241건, `verify-rgstpop-quiz-rule` 15건, `verify-popup-transform-64` 77건 통과. 하네스 스크린샷으로 화면 형태 확인. 69-17의 폐쇄망 `n*` CSS 우선순위·브라우저 확대 배율, 로컬 관리자 웹 실화면, `next build`는 미실행.
- 상태: 커밋에 포함, 원격 반영. 폐쇄망 반입 대기.

## 2026-11-06-01 — dev: TODO69 설문·퀴즈 3분할 입력 레이아웃 조정 정의

- 이유: IS063M02 3분할 등록 화면에서 중앙 설문·퀴즈 에디터의 입력창 높이·너비 및 SelectBox 배치가 공간 대비 비효율적인 문제를 개선할 필요.
- 변경: TODO69에 69-11~69-18 추가. 좌측 설정 / 중앙 문항 편집 / 우측 미리보기 3분할을 유지하면서 문항 제목·선택 항목 행 배치·선택지·OX 입력·카드 간격을 조정하고 공통 컴포넌트 및 폐쇄망 화면에 대한 영향/회귀 검증을 정의. 전체 너비 편집 영역 분리, JSON·업무 로직 변경은 제외.
- 주요 파일: `docs/design/69_PopupcommonComponent_공통화_샘플페이지_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: 화면 사진과 기존 TODO69·IS063M02Sample·PopupQuestionEditor 연결 구조 정적 대조. 실제 스타일 변경, 빌드, UI 실행 검증은 미실행.
- 상태: TODO 문서 커밋 `6e4675e2` 원격 반영. 구현 미착수. 변경 이력은 후속 커밋으로 보완.


## 2026-11-05-21 — dev: 73_가이드 공통코드 조회 안내 추가

- 이유: 공통코드 조회 방법이 가이드 공지 탭에만 있고, 폐쇄망 DB에 코드가 없을 때 입력이 막힌다는 안내가 없어 연동 시 누락 우려.
- 변경: 가이드 컴포넌트 탭의 `PopupQuestionEditor` `answerTypeOptions`, `PopupQuizRuleFields` `options` 설명에 `loadPopupQuestionCodes(api.clCode.search)` 호출, 넘길 결과(`answerTypes`, `quizTypes`), DB 코드 `0089`·`0090` 필요 조건 추가. 동작 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts.
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-popup-guide-registry` 237건, `verify-popup-guide-render` 29건 통과. 실화면 미수행.
- 상태: 커밋에 포함, 원격 반영. 20261106 반입본 포함, 폐쇄망 반영 미실행.

## 2026-11-05-20 — 20261106 폐쇄망 전체 반입본 생성

- 이유: 2026-11-06 반입 예정분으로 OX 큰 칸 표시, 서식 패널 툴팁 수정, 실제 크기 미리보기 안내 문구 제거를 포함한 반입본 필요. 20261105 묶음은 폐쇄망에 적용되지 않아 비교 기준은 20261103을 유지.
- 변경: `scripts/export-offline-package.ps1 -Date 20261106 -PreviousExport 20261103 -PreviousCommit 71f58ae -NotesFile <변경 요약> -GitHistoryDir .offline-cache/git-history-20261106 -VerifyBuild -Force` 실행(기준 커밋 9403689, 가이드 공통코드 안내 반영을 위해 a97c924 기준 생성본을 같은 날짜로 대체). 히스토리 번들을 같은 커밋으로 재생성. CI 이미지는 506e3ec 내용을 작업 트리에만 적용해 포함하고 생성 후 원복. npm 변경 없음. 20261106이 20261105의 파일·커밋을 모두 포함함을 대조한 뒤 `offline-export/20261105` 삭제.
- 주요 파일: offline-export/20261106(Git 제외), .offline-cache/git-history-20261106(Git 제외), .offline-cache/notes-20261106.md(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 153·M 11·D 0, 웹 A 52·M 20·D 3(baseline 누적, RgstPop 제외), WPF 소스 95, 문서 187(CI 이미지 2 포함), 9-git-history 4개 파일. TGZ 40,286,847바이트, SHA256 `94efda75e8a4da11dfb21d6663587463c7c395da1407f7f022985385950409a8`. 번들은 커밋 231개, 27,041,621바이트, SHA256 `1c59dc60277d705498ba95e253486b90706f9f327eb16e71a15f171987895b9c`.
- 검증: 20261006 NuGet 반입본만으로 오프라인 빌드, 폴더형 publish와 단일 EXE(91,795,278바이트) 생성 확인. TGZ·TAR 체크섬 일치. 추출본 522개 파일에 원격 개발 DB 비밀번호·RgstPop·MockSso·Popup.slnx·EXE·PDB 0건, CI 이미지 2개와 OX·툴팁·가이드 안내 수정 포함 확인. 번들은 `git bundle verify`·클론 성공, 민감값·제외 경로 0건, 최신 트리에서 치환 대상 4개만 원본과 다름. 폐쇄망 적용·실호출은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영. 이 기록 자체는 반입본의 CHANGELOG에 없음.

## 2026-11-05-19 — dev: 73_OX 큰 칸 미리보기·실제 팝업 적용

- 이유: 큰 O·X 칸은 편집 화면이 아니라 응답자가 보는 미리보기·실제 팝업에 적용하는 것으로 방향 변경(TODO73-14의 미리보기 변경 금지를 대체).
- 변경: `SurveyPreview`와 WPF `SurveyPopupView`의 OX 문항을 같은 크기 칸 2개가 폭을 나누는 형태로 변경(높이 88 이상, 글자 36·굵게, 가운데 정렬, 간격 8, WPF는 `UniformGrid`). 선택 표시는 문항 디자인의 기존 칩 스타일 유지. `PopupQuestionEditor` OX 칸은 높이 52·글자 20으로 되돌리고 가로만 2등분, 칸 전체 클릭·화살표 키·단일 정답 유지. TODO73 73-16~18, ALL 명세, 인계 문서, 가이드 공지 갱신. MINIMAL 명세는 OX 표시 항목이 없어 변경 없음. JSON·저장 형식·서버·DTO 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupQuestionEditor.tsx, SurveyPreview.tsx, guide/guideNotices.ts), popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs, scripts/(verify-survey-rich-text-55.cjs, PopupWindowTests/Program.cs), docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md, docs/interfaces/(WPF_POPUP_ALL_SPEC.md, POPUP_FRONT_SAMPLE_HANDOVER.md).
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-survey-rich-text-55` 53건, `verify-popup-preview-61` 66건, `verify-completion-ux-43` 84건, `verify-popup-common-sample-69` 45건 통과. `PopupWindowTests` 497건 통과(`CheckOxQuestion73` 포함). 실화면·서버 저장 왕복 미수행.
- 상태: 커밋에 포함, 원격 반영. 20261106 반입본 포함, 폐쇄망 반영 미실행.

## 2026-11-05-18 — dev: 66_서식 패널 툴팁 수정

- 이유: 서식 패널 버튼을 클릭하면 MUI 툴팁이 패널 좌표(측정값 -560, -55)만큼 어긋나 좌측 사이드바 부근에 남는 시연 이슈 확인.
- 변경: `PopupRichTextMenu`의 MUI Tooltip을 색 칸과 같은 네이티브 `title`로 교체. 비활성 버튼 설명은 바깥 `span`의 `title`로 유지. 어긋남의 내부 원인은 확정하지 않았고 측정으로 증상을 확인.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/PopupRichTextMenu.tsx, scripts/verify-rich-text-49.cjs.
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-rich-text-49` 75건 통과(클릭 후 MUI 툴팁 없음·패널 위치 유지 포함). 실화면 미수행.
- 상태: 커밋에 포함, 원격 반영. 20261106 반입본 포함, 폐쇄망 반영 미실행.

## 2026-11-05-17 — dev: 73_OX 정답 선택 UI 수정

- 이유: TODO73-10~15 구현. OX형 정답 선택이 일반 선택지와 비슷해 설정용 정답 지정임을 구분하기 어려움.
- 변경: `PopupQuestionEditor` OX형 문항 영역을 `정답 선택 *`과 같은 크기의 큰 O·X 칸 2개(높이 88, 글자 36)로 변경. 칸 전체 클릭, 정답 1개, 선택 칸만 배경·테두리 표시, 화살표 키 이동과 포커스 표시 추가. 저장은 기존 `SINGLE_CHOICE` O·X 선택지와 `isCorrect`. 선다형 입력과 미리보기 응답 버튼, 서버·WPF는 변경 없음. 가이드 공지·인계 문서 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupQuestionEditor.tsx, guide/guideNotices.ts), scripts/verify-survey-rich-text-55.cjs, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md.
- 검증: `verify-survey-rich-text-55` 53건(같은 크기 2칸, 글자만 표시, 칸 모서리 클릭, 단일 정답, 화살표 키·포커스, 300px 너비, 편집값 재로딩, 저장 형식, 미리보기 응답 독립 추가), `verify-popup-common-sample-69` 45건, `verify-popup-guide-render` 29건, `verify-popup-preview-61` 66건, `verify-popup-transform-64` 77건, `verify-rgstpop-quiz-rule` 15건, `verify-popup-guide-registry` 236건 통과. `tsc`·변경 파일 eslint 오류 0. 하네스 스크린샷으로 화면 형태 확인. 로컬 관리자 웹 실화면 조작과 서버 저장·재조회 왕복은 미실행.
- 상태: 커밋에 포함, 원격 반영. 20261106 반입본 포함, 폐쇄망 반영 미실행.

## 2026-11-05-16 — dev: TODO73 OX 정답 선택 UI 추가 정의

- 이유: 퀴즈 에디터의 OX형 정답 선택 UI가 일반 선택지 UI와 비슷해 설정용 정답 지정인지 구분하기 어려워 화면 요구사항을 보완.
- 변경: TODO73 §5에 O/X 2개 큰 선택 칸을 가로 배치하고 글자를 중앙 정렬, 칸 전체 클릭, 단일 정답/선택 상태 표시, 기존 `SINGLE_CHOICE`·`isCorrect` 매핑 유지, 에디터 외 미리보기 범위 제외, 회귀검증 항목을 추가. 기존 TODO 완료 이력 보존.
- 주요 파일: `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: 요구사항 및 문서 정합성 확인. UI 구현·테스트·실화면 확인은 미실행.
- 상태: TODO 문서 커밋 `ca2d1122` 반영. 구현 미착수. 변경 이력은 후속 커밋으로 보완.


## 2026-11-05-15 — dev: 73_원격 개발 DB 퀴즈·설문 공통코드 등록

- 이유: 관리자 웹이 조회하는 답안 유형(`0089`)·퀴즈 유형(`0090`) 공통코드가 원격 개발 DB에 없어 등록.
- 변경: `db/oracle/22_popup_question_code_oracle.sql`을 원격 개발 DB에 실행해 코드 그룹 2건, 코드 5건 추가. 스크립트는 변경 없음. `db/oracle/README.md`에 적용 현황 기록.
- 주요 파일: db/oracle/README.md, version-history/CHANGELOG.md.
- 검증: 실행 전 해당 코드 0건, 실행 후 새 연결에서 코드 5건·그룹 2건 조회. 관리자 웹 화면에서 코드 표시 확인은 미실행. 폐쇄망은 실행 대상이 아님.
- 상태: 커밋에 포함, 원격 반영.

## 2026-11-05-14 — dev: 실제 크기 미리보기 null 항목 안내 문구 제거

- 이유: 실제 크기 미리보기가 실제 WPF 팝업과 같아야 하는데, null인 항목에 입력 안내 문구가 채워져 표시됨. WPF는 값 없는 제목·설명을 비워 둔다.
- 변경: `PopupPreview`에 `hidePlaceholders`(기본 false)를 추가하고 `PopupPreviewDialog`에서 사용. 모달에서 `팝업 제목`, `콘텐츠 제목`, `팝업 설명이 여기에 표시됩니다.`, `이미지 URL을 입력하면 여기에 표시됩니다.`를 표시하지 않고, 값 없는 영상 설명 줄도 그리지 않음. 인라인 미리보기와 저장 값은 변경 없음. 가이드 공지·인터페이스 문서 갱신.
- 유지: 영상 자리 표시(`영상 재생 영역`, 재생 컨트롤, 완료 기준 안내)와 시청 비율 슬라이더는 null 대체 문구가 아니라 미리보기 시연 요소라 유지. `withPreviewFallback`의 표시 기본값과 WPF 기본값이 있는 값(숨김 일수 30일 등)도 유지.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupPreview.tsx, PopupPreviewDialog.tsx, guide/guideNotices.ts), docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, scripts/verify-popup-preview-61.cjs.
- 검증: `verify-popup-preview-61` 66건(유형 4종 null 값에서 모달 문구 0건·인라인 안내 유지, 입력값 표시 검사 추가), `verify-image-preview` 54건, `verify-completion-ux-43` 84건, `verify-popup-common-sample-69` 45건, `verify-popup-guide-render` 29건, `verify-popup-transform-64` 77건 통과. `tsc`·변경 파일 eslint 오류 0. 로컬 관리자 웹 실화면 확인은 미실행.
- 상태: 커밋에 포함, 원격 반영. 20261106 반입본 포함, 폐쇄망 반영 미실행.

## 2026-11-05-13 — 20261105 폐쇄망 전체 반입본 재생성(인라인 미리보기 수정 포함)

- 이유: 인라인 미리보기 이미지 높이 0 수정과 OX 문항 표시 개선을 폐쇄망에 반입. 같은 날짜 규칙에 따라 6120b29 기준 반입본(2026-11-05-10)을 대체.
- 변경: `scripts/export-offline-package.ps1 -Date 20261105 -PreviousExport 20261103 -PreviousCommit 71f58ae -NotesFile <변경 요약> -GitHistoryDir .offline-cache/git-history-20261105 -VerifyBuild -Force` 실행(기준 커밋 d030349). 히스토리 번들을 같은 커밋으로 재생성. CI 이미지는 506e3ec 내용을 작업 트리에만 적용해 포함하고 생성 후 원복. 변경 요약에 인라인 미리보기·OX 문항 항목 추가. npm 변경 없음.
- 주요 파일: offline-export/20261105(Git 제외), .offline-cache/git-history-20261105(Git 제외), .offline-cache/notes-20261105.md(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 153·M 11·D 0, 웹 A 52·M 20·D 3(baseline 누적, RgstPop 제외), WPF 소스 95, 문서 187(CI 이미지 2 포함), 9-git-history 4개 파일. TGZ 40,276,201바이트, SHA256 `79ec8768689ca91f8138d01838f0981c478abcff57a023eefc0bc25256353d39`. 번들은 커밋 226개, 27,035,053바이트, SHA256 `54c3cabc942b71a13fa6694d363f917c2982a7ee692b5ec05db19358ab8615c2`.
- 검증: 20261006 NuGet 반입본만으로 오프라인 빌드, 폴더형 publish와 단일 EXE(91,795,278바이트) 생성 확인. TGZ·TAR 체크섬 일치. 추출본 518개 파일에 원격 개발 DB 비밀번호·RgstPop·MockSso·Popup.slnx·EXE·PDB 0건, CI 이미지 2개와 `InlinePopupPreview` 수정 포함 확인. 번들은 `git bundle verify`·클론 성공, 민감값·제외 경로 0건, 최신 트리에서 치환 대상 4개만 원본과 다름. 폐쇄망 적용·실호출은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-05-12 — dev: 인라인 미리보기 이미지 높이 0 수정

- 이유: 미리보기 이미지 높이가 0으로 전달되어 보이지 않는다는 요건. 측정 결과 `popup.height` 값이 아니라 `InlinePopupPreview`의 높이 구조가 원인. 바깥 Stack이 부모 높이를 받지 못해 grid가 아닌 부모(flex·일반 div)에서 이미지 칸이 내용 높이 0으로 접히고, `ADAPTIVE` 이미지 0px, `FIT_TO_IMAGE` 이미지 칸 2px(테두리)로 표시. 인터페이스 문서의 `flex` + `height: 600` 예시도 동일.
- 변경: `InlinePopupPreview`가 남은 높이를 채우고 absolute 상자로 미리보기 높이를 확정. 부모 높이가 없으면 미리보기 영역 최소 320px. 이미지 계산·`PopupPreview`·모달·저장 값은 변경 없음. 인터페이스 문서 갱신. 일반 div 부모에서는 긴 내용이 부모를 늘리지 않고 미리보기 안에서 스크롤됨.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/InlinePopupPreview.tsx, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, scripts/verify-image-preview.cjs, scripts/verify-image-preview-entry.tsx, scripts/verify-popup-common-sample-69.cjs.
- 검증: 수정 전 임시 측정에서 flex·일반 div 부모의 `ADAPTIVE` 이미지 0px, grid 부모만 정상 확인. 수정 후 부모 구조 6종 × 크기 모드 3종 이미지 표시, `popup.height` 0, 고정 높이 부모 채움 검사 추가. `verify-image-preview` 54건, `verify-popup-preview-61` 52건, `verify-popup-common-sample-69` 45건(IS063 우측 미리보기 포함), `verify-popup-guide-render` 29건, `verify-completion-ux-43` 84건, `verify-popup-transform-64` 77건, `verify-question-template-picker` 7건 통과. `tsc`·변경 파일 eslint 오류 0. 로컬 관리자 웹 실화면과 폐쇄망 화면 확인은 미실행. 같은 시점 원격 개발 DB 접속·읽기 조회 정상 확인.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함, 폐쇄망 반영 미실행.

## 2026-11-05-11 — dev: 73_OX문항 표시 개선·미리보기 모서리 수정

- 이유: 화면 검토에서 확인된 이슈. OX 문항의 정답 입력과 표시가 작고 구분이 약했고, 미리보기 바깥 틀(4px·회색)과 대화상자 배경(흰색)이 창의 둥근 모서리(8px)로 비쳤으며, 긴 제목에서 문항 번호가 두 줄로 깨짐.
- 변경: 편집기 OX 문항을 라디오에서 `정답` 라벨과 O·X 버튼(폭 96·높이 52, 선택 시 진한 배경)으로 변경하고 미선택 안내 추가. 관리자 미리보기와 WPF는 가로 배치 O·X 단일 선택을 폭 96·높이 52 이상, 글자 20·SemiBold 가운데 정렬로 표시. OX 판별은 `isOxQuestion`으로 공유. 미리보기 창·바깥 틀·대화상자 둥글기를 WPF와 같은 6px(FULLSCREEN 창·바깥 틀 0)로 맞추고 바깥 틀·대화상자 배경을 투명으로 변경. 문항 번호 줄바꿈 방지. 저장 형식·채점·결과 계약 변경 없음. ALL 명세 갱신, MINIMAL은 최소 제공 범위 표시 변경이 아니라 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupQuestionEditor.tsx, SurveyPreview.tsx, PopupPreview.tsx, PopupPreviewDialog.tsx, popupQuestionCodes.ts, guide/guideNotices.ts), popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs, docs/interfaces/WPF_POPUP_ALL_SPEC.md, scripts/(PopupWindowTests/Program.cs, verify-survey-rich-text-55.cjs, verify-survey-rich-text-55-entry.tsx, verify-popup-preview-61.cjs).
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-survey-rich-text-55` 42건, `verify-popup-preview-61`, `verify-image-preview` 34건, `verify-completion-ux-43` 84건, `verify-popup-common-sample-69` 44건, `verify-rgstpop-quiz-rule` 15건, `verify-popup-guide-registry` 229건, `verify-popup-guide-render` 29건 통과. `verify-popup-preview-61`의 대화상자 둥글기 기대값을 4px에서 6px로 변경. `PopupWindowTests`는 `CheckOxQuestion73`(신규)·`CheckQuizResultNoticeQ3`·`CheckVideoQuizFooter43` 22건만 이름 지정 실행해 통과. 주 모니터 해상도가 1707×960이라 전체 실행은 미실행. 하네스 캡처로 편집기·대화상자 모양 확인, WPF 실제 화면은 미확인.
- 상태: 커밋에 포함, 원격 반영. 20261105 반입본(6120b29) 미포함.

## 2026-11-05-10 — 20261105 폐쇄망 전체 반입본 재생성(TODO73 포함)

- 이유: TODO73 에디터 정리·공통코드 연결과 예제 문항 보기 삭제를 폐쇄망에 반입. 같은 날짜 규칙에 따라 7686eda 기준 반입본(2026-11-05-03)을 대체.
- 변경: `scripts/export-offline-package.ps1 -Date 20261105 -PreviousExport 20261103 -PreviousCommit 71f58ae -NotesFile <변경 요약> -GitHistoryDir .offline-cache/git-history-20261105 -VerifyBuild -Force` 실행(기준 커밋 6120b29). 히스토리 번들을 같은 커밋으로 재생성. CI 이미지는 506e3ec 내용을 작업 트리에만 적용해 포함하고 생성 후 원복. 변경 요약에 TODO73, 공통코드 연결 위치, 개발 전용 SQL 21·22 미실행을 추가. npm 변경 없음.
- 주요 파일: offline-export/20261105(Git 제외), .offline-cache/git-history-20261105(Git 제외), .offline-cache/notes-20261105.md(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 153·M 11·D 0, 웹 A 52·M 20·D 3(baseline 누적, RgstPop 제외), WPF 소스 95, 문서 187(CI 이미지 2 포함), 9-git-history 4개 파일. TGZ SHA256 `4a146700f785df248e6221545080c187813be7c1457c20bd304172ea8a7e59d7`. 번들은 커밋 224개, 27,031,197바이트, SHA256 `ea6a86e28aa667f08baddf2d23f25577333958f123972cbfba2a99e90876d191`.
- 검증: 20261006 NuGet 반입본만으로 오프라인 빌드, 폴더형 publish와 단일 EXE(91,794,766바이트) 생성 확인. TGZ·TAR 체크섬 일치. 추출본에 원격 개발 DB 비밀번호·RgstPop·MockSso·EXE·PDB 0건, TODO73 코드 포함 확인. 번들은 `git bundle verify`·클론 성공, 민감값·제외 경로 0건, 최신 트리에서 치환 대상 4개만 원본과 다름. 폐쇄망 적용·실호출은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-05-09 — dev: 73_미리보기 예제 문항 보기 삭제·참여형 통계 소관 정리

- 이유: 설문·퀴즈 미리보기의 예제 문항 보기가 불필요하다는 요구사항 반영. 참여형은 항상 통과하고, 기획서의 합격 기준 개수는 서버가 관리하는 출력용 통계값으로 확정.
- 변경: `PopupPreview`의 `예제 문항 보기` 버튼·상태와 안내 문구 삭제, `SurveyPreview` 빈 문항 안내 수정. `popupDemoQuestions`는 샘플 화면 전용으로 유지. 인터페이스 명세·Word 생성 스크립트·미리보기 문서·가이드 공지 갱신(JSON 변경 없음, Word 산출물은 재생성하지 않음). TODO73에 참여형 통계 소관을 기록. WPF 에이전트와 웹 편집기는 이 통계값을 다루지 않으며 서버 구현은 범위 밖.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupPreview.tsx, SurveyPreview.tsx, popupDemoQuestions.ts, guide/guideNotices.ts), docs/interfaces/(POPUP_INTERFACE_SPEC.md, ADMIN_POPUP_PREVIEW_COMPONENTS.md), docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md, scripts/export-interface-word.cjs.
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-popup-preview-61` 52건, `verify-completion-ux-43` 84건, `verify-survey-rich-text-55` 36건, `verify-popup-common-sample-69` 44건, `verify-rgstpop-quiz-rule` 15건, `verify-popup-guide-registry` 224건, `verify-popup-guide-render` 29건, `verify-image-preview` 34건 통과. 로컬 XE의 `CLOVER_BATCH_NODE` 빈 행 삭제 후 약 1분 안에 `node_id`가 채워진 행이 다시 생성됨을 확인(저장소 변경 아님). 실화면 미확인.
- 상태: 커밋에 포함, 원격 반영.

## 2026-11-05-08 — dev: 73_참여형_항상통과·퀴즈_단일객관식 정리

- 이유: 정책 확정. 컷트라인형은 미달이면 통과하지 못하고, 참여형은 항상 통과하며 `passed`로 구분한다. 퀴즈 문항은 단일 객관식만 있고 OX형은 웹 프리셋이다. 설문·퀴즈는 `surveyTitle` 없이 콘텐츠의 `description`만 쓴다.
- 변경: 2026-11-05-07에서 넣은 참여형 기준 개수 입력을 제거하고 참여형을 통과 점수 0으로 고정(WPF `QuizGrader`가 `passed=true`로 판정). 컷트라인형은 통과 점수 N을 유지하며 미달이면 `passed=false`로 제출되지 않음. WPF·서버 코드 변경 없음. 퀴즈 유형 입력 안내 문구 수정. `popupDemoQuestions(true)`를 단일 선택 문항만 반환하도록 변경. 기존 복수 선택·주관식 퀴즈 문항은 값을 유지해 표시. TODO73·가이드·인계 문서 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(popupQuizRule.ts, PopupQuizRuleFields.tsx, popupDemoQuestions.ts, guide/guideNotices.ts, guide/guideRunners.tsx), docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, scripts/(verify-popup-common-sample-69.cjs, verify-rgstpop-quiz-rule.cjs).
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-popup-common-sample-69` 44건, `verify-rgstpop-quiz-rule` 15건, `verify-survey-rich-text-55` 36건, `verify-completion-ux-43` 84건, `verify-popup-preview-61` 52건, `verify-popup-guide-registry` 220건, `verify-popup-guide-render` 29건 통과. `PopupWindowTests` `CheckQuizResultNoticeQ3` 8건 통과(코드 변경 없음). 실화면, 서버 저장, 원격 개발 DB, 폐쇄망 확인은 미실행.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-05-07 — dev: 73_답안유형·퀴즈유형 공통코드 연결, 설문 입력 정리

- 이유: 요청 원문 3·4와 기획서 4장(퀴즈)·5장(설문) 반영. 답안 유형은 공통코드 0089, 퀴즈 유형은 0090으로 확인.
- 변경: `popupQuestionCodes.ts` 추가(코드 조회·코드값 → 내부 값 매핑). `PopupQuestionEditor` 퀴즈는 답안 유형 SelectBox(OX형은 O·X 단일 선택·가로 배치, 선다형은 선택지 편집, 정답 라디오), 설문은 응답 유형·레이아웃·응답 수(복수 개수 → `maxSelections`)로 변경. `OX 문항 추가` 버튼(2026-11-05-04) 제거. 기존 복수 선택·주관식 퀴즈 문항은 값을 유지해 표시하고 새로 만들 수 없음. `PopupQuizRuleFields`는 0090 조회 결과를 표시하고 `PASS_FAIL`을 삭제, 참여형에 기준 개수 입력 추가(0이면 제출하면 완료). 초과 입력 문구는 기획서 문구로 변경. `PopupEditorDialog`가 `api.clCode.search`로 코드를 조회하고, 조회 전·실패 시 선택을 막음. 저장 형식은 기존 `questionType`·`options`·`passingScore`로 서버·WPF·API 계약 변경 없음. 개발 DB용 `22_popup_question_code_oracle.sql` 추가, TODO73·가이드·인계 문서 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(popupQuestionCodes.ts, PopupQuestionEditor.tsx, PopupQuizRuleFields.tsx, popupQuizRule.ts, index.ts, guide/*, sample/IS063M02Sample.tsx), zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, db/oracle/(22_popup_question_code_oracle.sql, README.md), docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, scripts/(verify-survey-rich-text-55.cjs, verify-popup-common-sample-69.cjs, verify-rgstpop-quiz-rule.cjs).
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-survey-rich-text-55` 36건, `verify-popup-common-sample-69` 43건, `verify-rgstpop-quiz-rule` 16건, `verify-popup-guide-registry` 220건, `verify-popup-guide-render` 29건, `verify-popup-preview-61` 52건, `verify-completion-ux-43` 84건, `verify-popup-transform-64` 77건, `verify-popup-pick-fields` 34건 통과. 로컬 XE에 22 스크립트 실행 후 로컬 서버 `code/search`에서 0089 2건·0090 3건 조회 확인. 실화면, 원격 개발 DB 적용, 폐쇄망 조회, WPF 표시는 미실행.
- 남은 항목: 새 퀴즈 문항의 복수 선택·주관식 제외는 담당자 확인 중. 참여형 기준 개수 1 이상은 저장 값이 `passingScore`뿐이라 컷트라인형과 구분되지 않음(동작·WPF 결과 문구 동일, 다시 열면 컷트라인형 표시).
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-05-06 — dev: 73_설문퀴즈 콘텐츠 제목·문항 설명 입력 제거, TEXT 툴바 숨김

- 이유: 요청 원문 2·5·6 반영. 설문·퀴즈의 콘텐츠 제목(`surveyTitleBlocks`)과 문항 설명이 불필요하고, TEXT 편집기 상단 툴바를 표시하지 않기로 확정.
- 변경: `PopupQuestionEditor`의 문항 설명 입력, `PopupEditorDialog`·`PopupSampleEditor`의 콘텐츠 제목 입력 제거. `PopupSampleEditor`에는 기획서 항목인 설명 입력을 추가. TEXT 본문 편집기 3곳에 `hideToolbar` 적용(서식은 우클릭 패널). 샘플 저장 값·기본 데이터에서 `surveyTitle`·`surveyTitleBlocks`와 문항 `description`·`descriptionBlocks` 제외. 미리보기는 제목이 비면 '콘텐츠 제목' 안내 없이 표시. 이미 저장된 값은 편집값에 남아 등록 화면 저장 시 유지되고 그대로 표시됨. 서버·WPF·API 계약 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupQuestionEditor.tsx, PopupPreview.tsx, sample/PopupSampleEditor.tsx, sample/IS063M02Sample.tsx, sample/PopupIndependentSamples.tsx, sample/popupSampleData.ts, guide/guideNotices.ts), zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, scripts/verify-survey-rich-text-55.cjs.
- 검증: 웹 `tsc`·변경 파일 eslint 오류 0. `verify-survey-rich-text-55` 39건, `verify-popup-common-sample-69` 39건, `verify-rgstpop-quiz-rule` 15건, `verify-popup-preview-61` 52건, `verify-completion-ux-43` 84건, `verify-popup-transform-64` 77건, `verify-popup-guide-registry` 218건, `verify-popup-guide-render` 29건 통과. 제목 없는 팝업의 WPF 실제 표시는 미실행.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-05-05 — dev: TODO73 관리자 웹 퀴즈·설문 에디터 요구사항 정의

- 이유: 퀴즈·설문 편집 화면의 문항 설명 제거, 선다형/OX형 선택 및 공통코드 E0089/E0090 연동 요구에 대한 구현 범위와 데이터 보존 조건을 분리해 정의.
- 변경: TODO73 문서 신규 작성. 문항 설명 입력 제거, 답안·퀴즈 유형 SelectBox와 코드 조회/기존 모델 매핑, 참여형/만점형/커트라인형 통과 점수 연계, 기존 데이터 손실 방지, 검증 체크리스트를 기록. 메일의 콘텐츠 제목·CKEditor 헤더 제거는 자동 확장하지 않고 별도 확인으로 구분.
- 주요 파일: `docs/design/73_관리자웹_퀴즈설문_에디터_공통코드매핑_TODO.md`, `version-history/CHANGELOG.md`.
- 검증: 기존 `PopupQuestionEditor.tsx`와 관련 요구 이미지의 항목을 정적 대조. 공통코드 실제 세부값과 실화면·저장 동작은 미검증. 코드·설정·API·인터페이스 변경 없음.
- 상태: TODO 등록 커밋 `32394672` 원격 반영. 구현 미착수. 이 변경 이력 보완은 별도 후속 커밋.


## 2026-11-05-04 — dev: 설문·퀴즈 OX 문항 프리셋 추가

- 이유: 설문·퀴즈 작성 시 OX 문항을 매번 선택지 입력으로 만들어야 해 프리셋 요구사항 반영.
- 변경: `PopupQuestionEditor`에 `OX 문항 추가` 버튼 추가. 누르면 O·X 선택지를 채운 단일 선택 문항을 가로 배치로 만들고 정답은 비워 둔다. 퀴즈는 기존 저장 전 확인대로 정답 체크가 필요하다. 기존 `문항 추가`의 빈 선택지 2개·세로 배치, 기존 문항은 변경 없음. 저장 형식이 일반 객관식과 같아 서버·WPF·API 계약 변경 없음. 가이드 공지·컴포넌트 설명과 인계 문서에 반영.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx, guide/guideData.ts, guide/guideNotices.ts, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, scripts/verify-survey-rich-text-55.cjs, scripts/verify-survey-rich-text-55-entry.tsx. WPF 기능 변경이 없어 ALL·MINIMAL 명세는 변경 없음.
- 검증: 웹 `tsc`·eslint 오류 0. `verify-survey-rich-text-55` 39건 통과(설문·퀴즈 프리셋 검사 포함), `verify-popup-common-sample-69` 39건, `verify-popup-guide-registry` 214건, `verify-popup-guide-render` 29건, `verify-rgstpop-quiz-rule` 15건 통과. 실화면 확인, 서버 저장·WPF 표시 연동 확인은 미실행.
- 상태: 커밋에 포함, 원격 반영. 20261105 반입본(7686eda) 미포함.

## 2026-11-05-03 — 20261105 폐쇄망 전체 반입본 생성

- 이유: 20261103 반입본(71f58ae) 이후 변경을 폐쇄망에 반입. 11월 4일에 만든 CI 이미지 단독 20261105 묶음은 같은 날짜 규칙에 따라 전체 반입본으로 대체.
- 변경: `scripts/export-offline-package.ps1 -Date 20261105 -PreviousExport 20261103 -PreviousCommit 71f58ae -NotesFile <변경 요약> -GitHistoryDir .offline-cache/git-history-20261105 -VerifyBuild -Force`로 offline-export/20261105 생성(기준 커밋 7686eda). CI 이미지 `hyundaiCi.png`·`webp`(Git 제외)는 506e3ec 내용을 작업 트리에만 적용해 4-docs에 포함하고 생성 후 원복(스크립트 변경 없음). 변경 요약에 `Auth.LoginPath`=`/api/auth/sso/login`, 서버 설정 false 2건·`APP_USER` 활성 행, §6 폐쇄망 실호출 항목, `ZERO_RULE_DB_PASSWORD` 필수, 실행할 DB 스크립트 없음과 개발 전용 SQL 21 미실행, 메뉴 SQL 04·20 주의, RgstPop 미반입, 나중에 보기·`hideToolbar`·API Demo 입력 UI·배율 변경 동작을 기재. npm 변경이 없어 5-npm-ckeditor 미포함(20261102 묶음 유효).
- 주요 파일: offline-export/20261105(Git 제외), .offline-cache/git-history-20261105(Git 제외), .offline-cache/notes-20261105.md(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 153·M 11·D 0, 웹 A 51·M 20·D 3(baseline 누적, RgstPop 제외), WPF 소스 95, 문서 185(CI 이미지 2 포함), 9-git-history 4개 파일. DELETE 누적 22개, 20261103 이후 신규 0개. TGZ 40,245,051바이트, SHA256 `59110d098312563c10effebd07f2a609e9223ac93ef16da83c943dd8b333212f`. 번들은 기준 7686eda, 커밋 219개, 27,017,174바이트, SHA256 `5d2e60676a959fac8f87bfbcd28e4e18f6c08d2d3a6423d65215b917d4898ae2`.
- 검증: 20261006 NuGet 반입본만으로 오프라인 빌드, 폴더형 publish와 단일 EXE(91,794,766바이트) 생성 확인. TGZ·TAR 체크섬 일치. 추출본 기준 원격 개발 DB 비밀번호 0건, RgstPop 파일·`scene-router.tsx` 참조 0건, MockSso·AGENTS.md·EXE·PDB 0건, CI 이미지 2개, 배율 변경 코드 포함 확인. 번들은 `git bundle verify`·클론 성공, 전체 이력에 개발 DB IP·치환한 웹 키·기본 비밀번호·원격 개발 DB 비밀번호·기존 이메일·제외 경로 0건, 최신 트리에서 치환 대상 4개만 원본과 다름. 폐쇄망 적용·실호출은 미실행. 반입 `appsettings.json`의 `LoginPath`는 로컬 프로토타입 값이라 폐쇄망 값 유지가 필요.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-05-02 — dev: 배율 변경 시 닫기 버튼 화면 유지

- 이유: 팝업 표시 중 배율을 올리면 IMAGE 외 유형은 이전 배율의 크기 상한이 유지되어 창이 화면을 넘고 푸터 닫기 버튼이 밀릴 수 있음. 배율과 관계없이 닫기 버튼이 보이도록 보완.
- 변경: `PopupWindow`가 배율(`DpiChanged`)·작업 영역 변경 때 IMAGE 외 유형의 크기 상한을 다시 계산하고, 창이 작업 영역을 벗어난 경우에만 설정 위치로 되돌림. 작업 영역 안이면 드래그한 위치 유지. FULLSCREEN은 화면 크기 계산을 `ApplyFullscreenBounds`로 분리해 다시 적용. API·설정 변경 없음. MINIMAL은 배율 동작을 다루지 않아 변경 없음.
- 주요 파일: popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs, scripts/PopupWindowTests/Program.cs, docs/interfaces/WPF_POPUP_ALL_SPEC.md.
- 검증: `PopupWindowTests` 493건 통과(신규 17건: TEXT FIXED·RATIO·AUTO, SURVEY·QUIZ·VIDEO·IMAGE FIXED, FULLSCREEN, 드래그 위치 유지, 최소 창). 복구 코드를 끈 상태에서 신규 검사 실패 확인. `ApiDemoTests` 114건 통과. 실제 배율은 테스트에서 바꿀 수 없어 커진 창 상태를 만들어 DPI 변경 경로를 호출함. 실제 배율 변경 화면 확인은 미실행. `showFooter=false`는 푸터가 없는 설정이라 대상 외.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-05-01 — dev: 폐쇄망 SSO 로그인 경로 변경 반영·계약 TODO 정리

- 이유: 폐쇄망 SSO 로그인 경로가 `p/api/ssoLogin`에서 `p/api/auth/sso/login`으로 바뀌어 이전 경로를 폐기(요청 형식과 SSO 로그인 흐름은 유지). 추가된 계약 TODO가 이미 구현된 헤더 토큰 처리를 불일치로 기록하고 있어 정합성 보완 필요.
- 변경: 설정 주석·코드 주석·README·인터페이스 명세 WPF-00·`ApiDemoTests` 모의 서버와 호출 경로를 새 경로로 변경. API Demo 로그인 분류 검사에 새 경로 추가. `WpfLoginClient`의 426 주석을 서버 버전 검사 범위에 맞게 수정. API Demo TODO §6을 구조 변경 불필요로 정리하고 폐쇄망 실호출 항목만 미완료로 유지. WPF·서버 로직, 기본 `LoginPath`, DTO, 인증 설정은 변경 없음. 과거 이력·검토 문서의 이전 경로는 당시 기록으로 유지.
- 주요 파일: popup-frameWork/Popup/(appsettings.json, Services/Auth/WpfLoginClient.cs), popup-frameWork/README.md, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/(20261104_DEMO_API_master로그인_팝업연동_입력UI_회귀검증_TODO.md, 20261027_DB조회_최소샘플_WPF로그인_연동_TODO_GUIDE.md), scripts/ApiDemoTests/Program.cs, zero-rule-server/web/api/.../(WpfLoginRequest.java, WpfAuthPrototypeControllerTest.java). ALL·MINIMAL은 로그인 경로를 다루지 않아 변경 없음. Word·PDF·Excel 미갱신.
- 검증: WPF 소스·서버 Java·appsettings의 변경 줄이 주석뿐임을 diff로 확인. `ApiDemoTests` 114건 통과(모의 서버를 새 경로로 변경: 헤더·본문 토큰, SSO → 로그인 → 401 재로그인, API Demo 로그인 → 조회, 분류 표시). `PopupWindowTests`는 주 모니터 1280×720 환경에서 `CheckVideoQuizAspect60`(TODO60)에서 중단됐고, 배율 복구(2560×1440) 후 재실행해 전체 476건 통과. 서버 컴파일·테스트, 폐쇄망 `p/api/auth/sso/login` 실제 호출은 미실행.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함, 폐쇄망 반영·실호출 미실행.

## 2026-11-04-14 — docs: 환경별 변경 지점 주석 추가

- 이유: 도메인 호출 등 환경 변경에 대비해 주소·API 경로·헤더·제한 시간을 바꾸는 위치를 코드에서 바로 찾을 필요.
- 변경: `[변경 지점]` 표식 주석을 WPF(appsettings·API·로그인·SSO·버전 헤더), 관리자 웹(환경변수·토큰 헤더·관리 API 경로), 서버(포트·컨텍스트 경로·토큰 헤더·허용 Origin·공개 주소·WPF API 경로·DB 접속)에 추가. 함께 바꿀 다른 위치도 주석에 명시. 동작 변경 없음.
- 제외: 미커밋 로컬 변경이 있는 `application-local.yml`, 공통 원본 그대로인 `DBConnection.java`·`UserLoginController.java`는 수정하지 않음.
- 검증: 변경 줄이 주석뿐임을 diff로 확인. WPF 빌드 오류 0, `ApiDemoTests` 114건, appsettings 파싱 포함 `CheckBackgroundStartupA16` 19건 통과. 관리자 웹 `tsc` 오류 0, 서버 `compileJava` 성공. 변경한 yml을 읽는 서버 기동은 미실행.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-04-13 — dev: API Demo 인증 방식 2가지로 정리·조회 JSON 접기

- 이유: 단건 조회 JSON은 기본이 빈 객체라 항상 펼칠 필요가 없고, 로그인 JSON 입력이 프로토타입·`ssoLogin`·일반 로그인을 모두 호출할 수 있어 인증 방식을 줄일 수 있음.
- 변경: 인증 방식을 `로그인 API 호출 후 토큰 사용`과 `토큰 직접 입력`만 남김. `인증 헤더 없음`과 ID/비밀번호 전용 입력(비밀번호 칸·Enter 로그인)을 삭제. appsettings `Auth.Mode=None`이면 로그인 방식으로 시작. 단건 조회 JSON을 접기 영역에 넣고 입력 오류 시 펼침. HTTP 기록의 비밀번호 제거는 유지.
- 주요 파일: popup-frameWork/Popup/(DemoWindow.xaml, DemoWindow.Api.cs, Services/Auth/DemoApiAuthHeaderProvider.cs, Services/Auth/WpfLoginClient.cs), popup-frameWork/README.md, scripts/ApiDemoTests/Program.cs, docs/design/20261104_DEMO_API_master로그인_팝업연동_입력UI_회귀검증_TODO.md. 일반 실행의 `Auth.Mode`는 변경 없음.
- 검증: WPF 빌드 오류 0. `ApiDemoTests` 114건 통과(인증 방식 2가지, 조회 JSON 접기·오류 시 펼침, JSON 일반 로그인 성공·실패, 비밀번호 기록 제외, 토큰 직접 입력). 임시 서버 + 원격 개발 DB에서 JSON으로 `master` 일반 로그인 → 조회 200(`popup=null`) 포함 118건 통과. `PopupWindowTests` 전체 476건 통과. 화면 육안 확인은 미실행.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-04-12 — dev: 테스트 계정 master APP_USER 영구 등록

- 이유: `master`로 팝업 API를 호출하면 `APP_USER`에 없어 403 `WPF_USER_INACTIVE`로 끝나, 개발 환경에 활성 사용자로 상시 등록.
- 변경: 재실행 가능한 `db/oracle/21_dev_master_app_user_oracle.sql` 추가(부서 `D110`, 직위 `P01`, 활성). 대상 조건과 팝업은 추가하지 않음. `db/oracle/README.md`와 API Demo TODO 갱신.
- 주요 파일: db/oracle/21_dev_master_app_user_oracle.sql, db/oracle/README.md, docs/design/20261104_DEMO_API_master로그인_팝업연동_입력UI_회귀검증_TODO.md.
- 검증: 로컬 XE 실행·재실행과 원격 개발 DB 실행 후 `master` 활성 행 확인. 로컬 프로토타입 서버에서 `master` 조회 HTTP 200(`popup=null`) 확인. 원격 개발 DB에서는 서버 호출 미실행.
- 상태: 커밋에 포함, 원격 반영. 스크립트는 다음 반입본 4-docs에 포함되나 폐쇄망 실행 대상이 아님.

## 2026-11-04-11 — dev: WPF 로그인 응답 헤더 토큰 지원

- 이유: 폐쇄망 `p/api/ssoLogin`은 기존 로그인에서 인증 수단만 SSO로 바뀐 형태로 토큰을 응답 헤더 `x-custom-authorization`으로 준다(2026-10-27 연동 가이드). 폐쇄망에 적용한 헤더 읽기 수정이 저장소에 없어, `3-popup-frameWork` 소스 덮어쓰기 때 일반 실행 로그인이 실패할 수 있음.
- 변경: `WpfLoginClient`가 헤더 토큰을 먼저 읽고 없으면 본문 `accessToken`을 사용. 토큰 없는 2xx는 `WpfLoginFailedException`으로 서버 메시지와 함께 실패 처리. `DemoCredentialLoginClient`를 삭제하고 API Demo ID/비밀번호 방식도 같은 클라이언트 사용. `expiresAt`이 없으면 `(응답에 없음)`으로 표시. 로그인 경로 기본값은 유지하고 `appsettings` 설명에 폐쇄망 값 추가. 인터페이스 명세 5.2·README·연동 가이드 갱신.
- 주요 파일: popup-frameWork/Popup/Services/Auth/(WpfLoginClient.cs, DemoApiAuthHeaderProvider.cs), popup-frameWork/Popup/(DemoWindow.Api.cs, DemoWindow.AuthTest.cs, MainWindow.xaml.cs, appsettings.json), scripts/ApiDemoTests/Program.cs, docs/interfaces/POPUP_INTERFACE_SPEC.md, popup-frameWork/README.md. ALL·MINIMAL은 로그인 응답 형식을 다루지 않아 변경 없음. Word·PDF·Excel 미갱신.
- 검증: WPF 빌드 경고·오류 0. `ApiDemoTests` 114건 통과(헤더 토큰, 헤더 우선, `Bearer` 접두사, 본문 fallback, 토큰 없음·빈 응답·비JSON 실패, SSO → 로그인 → 401 재로그인, API Demo의 ssoLogin 경로). `PopupWindowTests` 전체 476건 통과. 원격 개발 DB에 연결한 임시 서버에서 일반 로그인 헤더 토큰 수신과 팝업 API 인증 통과 확인(`master` 미등록으로 조회는 403 `WPF_USER_INACTIVE`). 폐쇄망 `p/api/ssoLogin` 실제 호출, 로컬 프로토타입 서버의 이번 빌드 수동 확인, 일반 실행 화면 확인은 미실행.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함, 폐쇄망 반영 미실행.

## 2026-11-04-10 — dev: API Demo X-Dev-User-Id 입력 제거

- 이유: 폐쇄망 서버 인증은 이 프로젝트 관리 범위가 아니고 API Demo는 로그인·토큰 방식으로 검증하므로, Demo의 개발용 사용자 헤더 입력이 불필요.
- 변경: `DemoWindow`에서 `X-Dev-User-Id` 입력·전송·연결 키 구성·상태 표시를 제거. appsettings `DevUserId`도 API Demo에서는 사용하지 않음. 서버 `DevHeaderWpfUserResolver`, 일반 실행의 `DevUserId`, `PopupApiService`의 헤더 기능은 변경 없음.
- 주요 파일: popup-frameWork/Popup/(DemoWindow.xaml, DemoWindow.Api.cs), popup-frameWork/README.md, scripts/ApiDemoTests/Program.cs. 설계 51은 당시 기록으로 유지.
- 검증: 별도 출력 폴더 빌드 경고·오류 0, `ApiDemoTests` 102건 통과(입력 없음, appsettings `DevUserId`가 있어도 모든 조회에 헤더 미전송 확인). 실제 서버 회귀와 화면 육안 확인은 미실행.
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-04-09 — 20261105 CI 이미지 단독 반입 묶음 생성

- 이유: 소스 반입 없이 CI 이미지만 다음 날 반입할 수 있도록 별도 준비.
- 변경: `offline-export/20261105/`(Git 제외)에 `hyundaiCi.png`·`hyundaiCi.webp`와 `README-CI.md`, `20261105.tgz` 생성. 스크립트는 사용하지 않았고 저장소 코드 변경 없음. `README-IMPORT.md`가 없어 다음 전체 반입본의 직전 반입본은 20261103(71f58ae)으로 유지.
- 검증: TGZ 항목 확인. 두 이미지는 20261103 반입본의 파일과 SHA-256 동일. TGZ 1,480바이트, SHA256 `88bd897b4d8c54d1d06ea50058a48b36cc7cbe4caba232797083c90cbd58ab2e`. 폐쇄망 반영은 미실행.
- 상태: 이 기록은 커밋에 포함, 원격 반영. 추가 작업이 있으면 2026-11-05에 포함 여부를 정하고, 전체 반입본을 만들면 같은 날짜 규칙으로 이 묶음을 대체.

## 2026-11-04-08 — 20261104 폐쇄망 반입본 삭제

- 이유: 당일 반입을 진행하지 못해 생성한 20261104 반입본을 폐기. 2026-11-04-01·03·04·06의 반입본 생성 기록은 이력으로 유지하되 폐쇄망에 반입되지 않음.
- 변경: `offline-export/20261104/`(기준 c459a82, Git 제외) 삭제. 재생성 입력인 `.offline-cache/git-history-20261104/`와 `.offline-cache/notes-20261104.md`는 유지. 스크립트의 같은 날짜 통합·RgstPop 제외 동작은 유지.
- 검증: `offline-export`의 최신 반입본이 20261103(71f58ae)임을 확인. 다음 반입본은 이를 직전 반입본으로 잡고, 서버·웹은 누적 diff, WPF·문서는 전체 복사라 11/4 변경이 포함됨.
- 상태: 커밋에 포함, 원격 반영.

## 2026-11-04-07 — dev: API Demo ID/비밀번호 로그인(SSO 미사용)과 입력 UI 개선

- 이유: SSO 없이 테스트 계정으로 로그인해 팝업 조회·표시·결과 저장을 회귀 검증할 필요. 기존 Demo 로그인은 SSO 기반 프로토타입 API라 비밀번호 로그인과 응답 형식이 다름.
- 조사: 일반 로그인 `POST /p/api/auth/login`은 토큰을 응답 헤더 `x-custom-authorization`으로 주고 실패도 HTTP 200으로 응답. 이 토큰은 `custom.wpf-auth-prototype.enabled=false`, `custom.wpf-popup.dev-user-header=false`일 때 기존 `SecurityContextWpfUserResolver`로 팝업 API를 통과. 서버 코드·인증 정책은 변경하지 않음.
- 변경: API Demo 인증 방식에 `ID/비밀번호 로그인` 추가(`DemoCredentialLoginClient`, `DemoApiAuthHeaderProvider.ForCredential`). 성공은 토큰 헤더로 판단하고 401이면 1회 재로그인. HTTP 기록에서 비밀번호를 수집 단계에 제거해 `토큰 평문 표시`와 무관하게 남지 않게 함. 입력을 연결·인증·조회로 묶고, 방식별 입력만 표시, 입력란 오류 표시, Enter 로그인, 단계별 상태와 최근 HTTP 상태 표시 추가. `ApiDemoTests`에 모의 서버 흐름과 환경변수로 켜는 실제 서버 회귀 추가.
- 주요 파일: popup-frameWork/Popup/(DemoWindow.Api.cs, DemoWindow.xaml, Services/Auth/DemoCredentialLoginClient.cs, Services/Auth/DemoApiAuthHeaderProvider.cs, Services/HttpExchangeRecorder.cs, ../README.md), scripts/ApiDemoTests/Program.cs, docs/design/20261104_DEMO_API_master로그인_팝업연동_입력UI_회귀검증_TODO.md. ALL·MINIMAL 명세는 API Demo를 다루지 않아 변경 없음.
- 검증: WPF Release 빌드 경고·오류 0. `ApiDemoTests` 102건 통과(모의 서버). 로컬 Spring 서버 + 로컬 XE에서 실제 로그인 → TEXT 조회·표시 → 결과 저장(`nextStatus=EMPTY`) → 수동 재조회(`popup=null`) 포함 107건 통과, 미인증·잘못된 토큰 401과 미등록 사용자 403은 HTTP 호출로 확인. 임시 권한·사용자·팝업 행은 검증 후 삭제. PopupWindowTests는 주 모니터 복구 후 전체 476건 통과(1280×720 상태에서는 `CheckVideoQuizAspect60`만 실패). 원격 개발 DB에는 `master`가 `APP_USER`에 없어 조회가 403 `WPF_USER_INACTIVE`로 끝나고 화면에 원인이 표시됨을 먼저 확인. 이후 `master` 전용 임시 사용자·샘플 복사 팝업으로 TEXT·VIDEO·SURVEY·QUIZ의 로그인 → 조회 → 화면 생성 → 결과 저장 → 수동 재조회 통과, 임시 행 삭제 확인(남은 행 0건). TEXT 4회 중 첫 1회는 결과 단계 대기 시간 초과로 실패(서버에 결과 행은 저장됨)했고 재실행 3회는 통과, 원인 미확정.
- 미실행: IMAGE·VIDEO+QUIZ 실제 서버 렌더링(원격 샘플 없음), 신규 로그인 경로의 타임아웃·연결 실패, 화면 육안 확인. Popup.BehaviorTests·RecoveryTests와 폐쇄망 반영도 미실행.
- 보안: TODO 문서의 테스트 계정 비밀번호 평문 제거(Git 이력에는 남음).
- 상태: 커밋에 포함, 원격 반영. 반입본 미포함.

## 2026-11-04-06 — dev: TODO52-2 나중에 보기 버튼 Footer 왼쪽 끝 배치

- 이유: 화면설계서 V0.5(`recieve_plan0.5.md`)의 Footer 배치는 왼쪽 `나중에 보기`, 오른쪽 `확인`/`제출`인데, WPF와 관리자 미리보기 모두 오른쪽 버튼 묶음에 있어 불일치.
- 변경: WPF `PopupWindow.xaml` Footer를 3열(나중에 보기 / 진행 문구·다시 보지 않기 / 닫기·확인·제출)로 변경. 관리자 미리보기 `PopupPreview.tsx`의 설문·퀴즈 Footer와 일반 Footer도 같은 순서로 이동. 일반 Footer는 줄이 바뀌어도 확인 버튼이 오른쪽에 남도록 조정. 표시 조건과 결과 `LATER` 동작은 변경 없음. ALL·MINIMAL 명세와 `recieve_plan0.5.md`에 위치 반영.
- 주요 파일: popup-frameWork/Popup/Views/Windows/PopupWindow.xaml, zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx, scripts/PopupWindowTests/Program.cs, scripts/verify-completion-ux-43.cjs, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/interfaces/WPF_POPUP_MINIMAL_SPEC.md, docs/design/recieve_plan0.5.md.
- 검증: WPF Release 빌드 경고·오류 0. PopupWindowTests 전체 476건 통과(`CheckLater52`에 7개 유형 위치 검사 추가). `CheckVideoQuizAspect60`은 주 모니터 배율이 바뀐 상태에서 실패했고, 배율 복구 후 전체 실행에서 통과. 웹 `tsc`·eslint 오류 0, `verify-completion-ux-43` 84건, `verify-popup-preview-61` 52건, `verify-image-preview` 34건 통과. WPF·관리자 웹 실화면 육안 확인, Popup.BehaviorTests·RecoveryTests, 폐쇄망 반영은 미실행. Word·Excel 계약 산출물은 재생성하지 않음.
- 반입: 같은 날짜 규칙에 따라 `offline-export/20261104/`와 `20261104.tgz`를 다시 생성(de3875f 기준본 대체). `hideToolbar`·가이드 스위치·나중에 보기 위치 포함, RgstPop 제외 유지. `9-git-history`는 기준 c8023f9, 커밋 212개로 재생성(번들 27,002,881바이트, SHA256 `50d5240b1bafe5497928a4d45ad27bbf137c912712067af0ee6a3549923bb4c1`). 번들 검증: `git bundle verify`·클론·`blame` 성공, 전체 이력에 개발 DB IP·치환한 웹 키·기본 비밀번호·원격 개발 DB 비밀번호·기존 이메일·제외 경로 0건, 최신 트리 1,295개 파일 중 치환 대상 4개만 원본과 다름. 반입본 기준 커밋 c459a82, TGZ 40,207,419바이트, SHA256 `f31090b86b85f6a1070eae749897cba26ef4c7dd7cd995744248ba6f8c029e9c`. TGZ·TAR 체크섬 일치, TGZ에서 꺼낸 번들 `git bundle verify` 통과, 소스 묶음의 원격 개발 DB 비밀번호 0건, RgstPop 파일 0건. `-VerifyBuild`는 미실행.
- 상태: 커밋에 포함, 원격 반영.

## 2026-11-04-05 — PopupRichTextEditor 상단 툴바 숨김 TODO

- 이유: 본문 편집 영역 크기와 상단 툴바 표시 여부를 별도로 제어할 필요.
- 변경: 선택 prop `hideToolbar`의 동작, 기존 `compact`와의 조합, 우클릭 서식 유지 및 완료 기준 정의.
- 주요 파일: docs/design/20261104_PopupRichTextEditor_Toolbar_TODO.md.
- 검증: 현행 컴포넌트의 툴바 렌더링과 본문 높이 조건 대조. 타입 체크와 화면 검증은 구현 단계에서 수행.
- 구현: `PopupRichTextEditor`에 선택 prop `hideToolbar` 추가. 툴바 Box와 본문·편집 영역 상단 모서리는 `compact || hideToolbar`, 본문 높이·문단 간격은 기존 `compact` 조건을 따름. 표시 상태만 바꾸므로 값이 바뀌어도 입력 내용·선택 범위 유지. 가이드 props·실행기·저장 부품 표와 `POPUP_FRONT_SAMPLE_HANDOVER.md` 갱신, `verify-rich-text-49`에 호출 조건·켜고 끄기·숨김 상태 입력·서식 검사 추가.
- 구현 파일: zero-rule-web/main/src/features/PopupcommonComponent/(PopupRichTextEditor.tsx, guide/guideData.ts, guide/guideRunners.tsx, guide/GuideSavePartsTab.tsx), scripts/verify-rich-text-49.cjs, scripts/verify-rich-text-49-entry.tsx, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md.
- 구현 검증: `tsc --noEmit` 오류 0, 변경 파일 eslint 오류 0. `verify-rich-text-49` 73건, `verify-popup-guide-render` 26건, `verify-popup-transform-64` 77건, `verify-question-template-picker` 7건 통과. 로컬 관리자 웹 실화면 확인과 폐쇄망 반영은 미실행.
- 후속(가이드): 가이드 실습 탭의 본문 편집기에 `상단 툴바 표시` 스위치를 넣어 `hideToolbar` 켜고 끄기를 확인할 수 있게 하고, 컴포넌트 재사용 안내와 공지 추가. 검증: `tsc`·변경 파일 eslint 오류 0, `verify-popup-guide-render` 29건, `verify-popup-common-sample-69` 39건 통과.
- 확인 사항: 하네스에서 `compact` 문단 상단 여백이 코드의 6px가 아니라 12px로 계산되며, 변경 범위 밖이라 수정하지 않음.
- 상태: 구현·하네스 검증 완료. 커밋에 포함, 원격 반영. 20261104 반입본 포함 여부는 2026-11-04-06 참조.

## 2026-11-04-04 — 폐쇄망 반입본에서 프로토타입 등록 화면 RgstPop 제외

- 이유: 폐쇄망 실제 등록 기능은 폐쇄망 프론트에서 개발하기로 정리되어, 프로토타입 `features/RgstPop`은 로컬·Git에만 유지하고 반입본에서 제외. 누적 diff 방식 반입에서 파일이 되살아나는 문제도 함께 차단.
- 변경: `export-offline-package.ps1`에서 `features/RgstPop` 제외, 반입 `scene-router.tsx`에서 참조 2줄 제거(2줄이 아니면 생성 중단), DELETE 목록에 현재 RgstPop 파일 추가, TAR 제외 검사에 경로 추가. `OFFLINE_WPF_BUILD.md`·`POPUP_FRONT_SAMPLE_HANDOVER.md`에 범위 명시. 저장소의 RgstPop 코드·경로·검증 스크립트는 변경 없음.
- 주요 파일: scripts/export-offline-package.ps1, OFFLINE_WPF_BUILD.md, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md.
- 미변경: 메뉴 SQL 04·20은 폐쇄망 `SCRE_TPCD`·`UP_PAGE_ID` 규칙이 미확인이라 수정하지 않고 README-IMPORT에 실행 주의만 기재. 가이드 화면 문구도 저장소 프로토타입 기준으로 유지. 9-git-history 번들은 조회 전용이라 RgstPop 이력을 유지.
- 결과: 같은 날짜 규칙에 따라 `offline-export/20261104/`와 `20261104.tgz`를 다시 생성(이전 ea7e024 기준본 대체). 기준 커밋 de3875f, 웹 A 51·M 19·D 3, TAR 70개 파일(RgstPop 제외). TGZ 40,202,219바이트, SHA256 `99aa55c5000fb96b5ca05787a8fa664cd2bd4a8f055c0426ad8b819b7454723a`.
- 검증: 웹 TAR의 RgstPop 파일·import·경로 참조 0건, 반입 `scene-router.tsx` 참조 0건, DELETE 목록에 RgstPop 절 포함, README-IMPORT 안내 포함, TGZ·TAR 체크섬 일치. HEAD 사본에서 RgstPop을 지우고 반입 `scene-router.tsx`를 적용해 `main` `tsc --noEmit` 오류 0. `next build`와 폐쇄망 반영은 미실행. 생성 과정에서 scene-router 참조 수 검사가 34행 주석까지 3건을 잡아 중단되어, 주석 문장 제거 후 재생성.
- 상태: 반입본 재생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-04-03 — 같은 날짜 반입본 단일 폴더·TGZ 통합

- 이유: 같은 날짜 반입물이 폴더·압축으로 나뉘면 폐쇄망 `7-archaiv/반입파일`의 날짜별 보관 구조와 맞지 않아 하나로 통합.
- 변경: `export-offline-package.ps1`에 `-GitHistoryDir` 추가. 지정한 폴더의 조회 전용 번들을 `9-git-history` 묶음으로 같은 날짜 TGZ에 포함하고 README-IMPORT 표·절차에 반영. 폐쇄망 `E:\Workspace`의 1~8번 폴더와 겹치지 않도록 9번 사용. `OFFLINE_WPF_BUILD.md`에 같은 날짜 통합 규칙 추가. 별도 폴더였던 히스토리 번들은 재생성 원본으로 `.offline-cache/git-history-20261104/`(Git 제외)로 이동.
- 주요 파일: scripts/export-offline-package.ps1, OFFLINE_WPF_BUILD.md.
- 결과: `offline-export/20261104/` 폴더 하나와 `20261104.tgz` 하나로 생성. 기준 커밋 ea7e024, 직전 반입본 20261103(71f58ae). 서버 A 153·M 10·D 0, 웹 A 51·M 23·D 6, WPF 소스 95, 문서 180, 9-git-history 4개 파일. TGZ 40,219,932바이트, SHA256 `b79af418ac8ae2da249b0917eb80617b8c3cc6284152735366416a801aca6fc1`. README-IMPORT에 `ZERO_RULE_DB_PASSWORD` 설정 안내 포함.
- 검증: 스크립트의 TAR 파일 수·경로·제외 대상 검사 통과, TGZ·TAR 체크섬 일치. TGZ를 풀어 번들 체크섬·`git bundle verify` 통과, 소스 TAR 전체에서 원격 개발 DB 비밀번호 0건, `JndiResource` 빈 기본값 확인. `-VerifyBuild`는 WPF 소스 변경이 없어 미실행. 폐쇄망 반영은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-04-02 — dev: TODO50-S1 원격 개발 DB 비밀번호 저장소 제거(2026-10-15 유지 결정 번복)

- 이유: 원격 개발 DB 비밀번호가 추적 파일(`JndiResource` 기본값, `application-dev_db.yml` 주석)에 평문으로 남아 있어, 2026-10-15 유지 결정을 번복하고 환경변수·Git 제외 파일로 분리.
- 변경: `JndiResource` 비밀번호 기본값 제거(환경변수 `ZERO_RULE_DB_PASSWORD`만 사용, 없으면 빈 값으로 DB 로그인 실패). `application-dev_db.yml` 비밀번호 주석 삭제. Git 제외 파일 `shell/dev-db.local.env`와 예시 `shell/dev-db.local.env.example`, 읽기 함수 `shell/dev-db-env.ps1` 추가(설정된 환경변수 우선). `start-dev.ps1`·`apply-dev-db.ps1`이 이 파일을 읽도록 수정하고, `start-dev.ps1`의 로컬 XE 비밀번호 기본값도 `ZERO_RULE_LOCAL_DB_PASSWORD`로 분리. README·db/oracle/README·설계 50 S1 갱신.
- 주요 파일: zero-rule-server/app/src/main/(java/server/app/config/JndiResource.java, resources/application-dev_db.yml), shell/(start-dev.ps1, dev-db-env.ps1, dev-db.local.env.example), db/oracle/tools/apply-dev-db.ps1, .gitignore, README.md, db/oracle/README.md, docs/design/50_*.
- 검증: `:app:compileJava` 성공. PowerShell 스크립트 3개 구문 오류 0. `Import-DevDbEnv`로 두 비밀번호 로드 확인. `shell/dev-db.local.env`의 Git 제외 확인. 추적·미추적 작업 파일에서 해당 비밀번호 문자열 0건. 원격 개발 DB 로그인은 ORA-12170(접속 시간 초과)으로 미확인. 백엔드 기동·`apply-dev-db.ps1`·`start-dev.ps1` 실제 실행은 미실행.
- 남은 항목: 비밀번호 교체 미실행(Git 이력과 GitHub 원격에 기존 값이 남아 있음), 이력 재작성 미실행. 폐쇄망은 다음 반입본 적용 시 `ZERO_RULE_DB_PASSWORD` 설정 필요. `DBConnection.java`(업스트림 파일)의 비밀번호 상수와 관리자 웹 `authentication.ts` 암호화 키, `LoginForm.tsx` 기본 비밀번호는 변경하지 않음.
- 상태: 커밋에 포함, 원격 반영.

## 2026-11-04-01 — 웹·WPF Git 히스토리 정리 번들 생성

- 이유: 폐쇄망에서 웹·WPF 코드의 `blame`·diff 조회가 필요해, 민감정보를 정리한 이력을 조회 전용 번들로 반입 준비.
- 변경: 저장소 복제본에서 `git filter-repo`로 `zero-rule-web`, `popup-frameWork`만 남김(MockSso·Popup.slnx·Popup.BehaviorTests·Popup.RecoveryTests 제외). 작성자 통일, Co-Authored-By·생성 도구 표기 제거, 개발 DB IP를 `<DEV-HOST>`로 치환. 폐쇄망 기존 소스와의 일치 여부를 확인할 수 없어 관리자 웹 `authentication.ts` 암호화 키를 `<REDACTED>`로, `LoginForm.tsx` 기본 비밀번호를 빈 값으로 전체 이력에서 치환. 원본 저장소 이력은 변경 없음.
- 결과: `offline-export/20261104-git-history/`(Git 제외)에 번들·`COMMIT-MAP.txt`·`README-IMPORT.md`·`SHA256SUMS.txt` 생성. 기준 04aeb62, 커밋 209개, 번들 26,999,252바이트, SHA256 `99f314a374ab77f325bd7df0c6a247d9f1ab0c5cb9bf63df2ff9e50c6a7cff5b`.
- 검증: `git bundle verify`와 클론·`log`·`blame` 조회 성공. 최신 트리 1,295개 파일을 원본과 대조해 치환 대상 4개(`zero-rule-web/Dockerfile`, `_build-docker-dev.sh`, `main/src/auth/authentication.ts`, `main/src/components/LoginForm/LoginForm.tsx`)만 다름 확인. 이력에 제외 경로·서버 경로·개발 DB IP·원격 개발 DB 비밀번호·기존 작성자 이메일·치환한 웹 키·기본 비밀번호 0건. 폐쇄망 반영은 미실행.
- 남은 항목: 번들 코드는 조회 전용으로, 치환한 키로 빌드·실행하지 않음. `userSampleData.ts`의 샘플 비밀번호는 치환하지 않음.
- 상태: 번들 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-03-33 — 개발자용 문서 프론트·백엔드·CS 영역별 통합

- 이유: 사용자용 문서가 날짜형 TODO·검토 문서와 혼재되어 접근 경로가 과다. 에이전트·계약·이력 자료는 유지하되 담당 개발자가 보는 문서는 영역별 최대 3개로 제한.
- 변경: docs/developers/frontend·backend·cs 각각 개발 가이드/검증 체크리스트 2개 신규 작성(총 6개). docs/README.md를 영역별 2문서 목차로 축소. 수신 화면설계 V0.5는 docs/design/recieve_plan0.5.md, 활성 작업 3단계 통합 진입점은 docs/reviews/20261103_활성작업_통합검토.md에 연결.
- 범위: 기존 TODO·POL-01~16·API 계약·기존 사용자 옵션 가이드·검토 기록은 원본 경로 보존(삭제 없음). 소스/정책/테스트 변경 없음. 사진의 GitHub 이미지 업로드는 미완료.

## 2026-11-03-32 — dev: WPF appsettings 전 항목 주석·Startup(트레이·자동 시작) 설정 추가

- 이유: 트레이 표시·자동 시작을 환경변수·실행 인자로만 바꿀 수 있어, 단일 EXE·폐쇄망 배포에서 설정 파일 하나로 실행 옵션을 정하고 각 항목의 의미를 파일에서 바로 확인할 필요가 있었음.
- 변경: `appsettings.json`에 모든 항목(DemoMode·DemoSsoLoginTest·BaseUrl·AutoLoadOnStartup·PollingIntervalSeconds·SurveyDesignVersion·Auth.*·DevUserId)의 의미·허용 값·기본값·적용 모드 주석과, 파일 밖에서 바꾸는 실행 인자(`-Demo`·`-Demo -Api`·`--show-main`·`--tray`)·환경변수(`WPF_POPUP_TRAY_ENABLED`·`WPF_POPUP_AUTOSTART_ENABLED`·`POPUP_DEV_USER_ID`)·우선순위 머리 주석 추가(값은 기존 그대로). 최상위 `Startup` 항목(`TrayEnabled` 기본 false·`AutostartEnabled` 기본 true) 신설. `MainWindow.LoadPopupClientSettings`가 주석·끝 쉼표를 허용(`JsonCommentHandling.Skip`, `AllowTrailingCommas`)하고 `Startup`을 `PopupClientSettings.TrayEnabled`·`AutostartEnabled`(bool?, 없으면 null)로 읽음, `MainWindow.Settings` 공개. `StartupOptions.Resolve`가 명령행 > 환경변수 > appsettings > 기본값으로 결정(환경변수가 잘못된 값이면 appsettings), `App`은 MainWindow 생성 뒤 결정. 기존 `Startup` 없는 설정 파일은 기존 동작 그대로. README 4장 설정 설명·표, 백그라운드 실행 설정 표 갱신.
- 주요 파일: popup-frameWork/Popup/appsettings.json, MainWindow.xaml.cs, Models/PopupClientSettings.cs, Services/StartupOptions.cs, App.xaml.cs, scripts/PopupWindowTests/Program.cs, popup-frameWork/README.md, version-history/CHANGELOG.md.
- 검증: WPF Release 빌드 경고·오류 0. PopupWindowTests `CheckBackgroundStartupA16` 19건(appsettings 우선순위 3건·주석 든 실제 appsettings.json 파싱·Startup 값 1건 추가), 환경 문제 검사 제외 433건 통과. BehaviorTests 1,711·RecoveryTests 154·ApiDemoTests 71 통과. 주석 39줄이 든 appsettings.json(DemoMode=false)을 EXE 옆에 두고 실행 — 6초 동안 프로세스 유지·보이는 창 없음. 미실행: `Startup.TrayEnabled=true`일 때 트레이 아이콘 실표시 확인.
- 상태: 커밋·원격 반영.

## 2026-11-03-31 — dev: WPF 백그라운드 기본 실행·최초 실행 자동 시작 등록·--tray 선택(A-1 6번)

- 이유: A 실행 순서 6번. 2026-10-28 결정(기본 백그라운드 실행·트레이 선택)과 2026-11-03 결정(사용자 세션 첫 실행 시 HKCU 1회 자동 시작 등록·사용자 해제 존중, 일반 사용자 종료 기능 신규 개발 제외)이 구현 대기였고, 코드는 트레이를 항상 만들고 관리 화면을 한 번 보였다 숨겼으며 자동 시작은 트레이 메뉴 토글로만 등록했음.
- 변경:
  - `Services/StartupOptions.cs` 신규: `--tray` > `WPF_POPUP_TRAY_ENABLED` > 기본 false, `WPF_POPUP_AUTOSTART_ENABLED` 기본 true, bool true/false·1/0·yes/no·on/off(그 밖은 기본값+Debug 로그). `LaunchArguments`에 `Tray` 추가.
  - `App.xaml.cs`: 트레이는 `--tray`·환경변수 true·Demo 모드일 때만 생성. 일반 실행 관리 화면은 화면 밖·비활성·작업 표시줄 없이 Show(Loaded로 자동 조회 시작) 후 Hide·가운데 위치 복원(깜빡임 제거). 일반 실행 시작 때 자동 시작 정책 적용·트레이 체크 상태 갱신. `--show-main`·Demo·종료·단일 실행·CrashGuard 경로는 그대로.
  - `Services/WindowsStartupService.cs`: `ApplyFirstRunPolicy` — 이력(`HKCU\Software\OksyPopupClient\AutostartInitialized=1`)이 없으면 Run `OksyPopupClient`에 따옴표 EXE 경로(--tray 없음) 등록 후 이력 기록, 이력이 있으면 재등록 안 함, false면 이 앱 값만 삭제(이력 유지), `%TEMP%`·`in\` 빌드 출력·경로 불명·SYSTEM 계정은 등록·이력 없음, 실패는 예외 없이 Failed. 트레이 토글(`SetEnabled`)도 이력 기록. 검증용 생성자(키 경로·실행 경로·계정 판정 주입).
  - 테스트: PopupWindowTests `CheckBackgroundStartupA16`(인자·환경변수 우선순위·잘못된 값, 테스트 전용 HKCU 키로 최초 등록·사용자 삭제 존중·토글 재등록·false 삭제·다른 Run 값 유지·임시/빌드/경로 없음/SYSTEM 제외, 숨김 시작 화면 밖·비활성·작업 표시줄 없음·복원) 15건.
  - 문서: 백그라운드 TODO 구현 항목 체크·검증 메모·상태, ACTIVE_TASKS 6번·상태표, popup-frameWork/README 시작 순서·설정 표·종료 설명·파일 표, ALL_SPEC 실행 행·종료 설명. MINIMAL_SPEC은 팝업 JSON 최소 범위라 변경 없음.
- 주요 파일: popup-frameWork/Popup/App.xaml.cs, Services/StartupOptions.cs(신규), Services/WindowsStartupService.cs, Services/LaunchArguments.cs, scripts/PopupWindowTests/Program.cs, docs/design/20261028_WPF_백그라운드기본_자동시작_TRAY옵션_TODO.md, docs/policies/ACTIVE_TASKS.md, popup-frameWork/README.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md, version-history/CHANGELOG.md.
- 검증: WPF Release 빌드 경고·오류 0. PopupWindowTests `CheckBackgroundStartupA16` 15건 통과, 기존 환경 문제 검사(`CheckVideoQuizAspect60`) 제외 25개 검사 이름 지정 실행 429건 통과, 테스트 HKCU 키 정리 확인. BehaviorTests 1,711·RecoveryTests 154·ApiDemoTests 71 통과. 실행 확인: 빌드 출력(appsettings DemoMode=true)은 Demo 화면 표시, 임시 폴더 복사본(DemoMode=false) 실행 6초 동안 관리 화면 미표시·프로세스 유지(서버 없음으로 기존 '팝업 조회 오류' 안내 표시), 두 경우 모두 실제 Run 키·이력 키 미생성(빌드/임시 경로 제외). 미실행: 설치 경로 실행의 실제 HKCU 등록, Windows 로그인 자동 시작·작업 관리자 해제, `--tray` 아이콘 표시·메뉴, 서버 연동 업무 팝업(R4), 제거 설치 시 정리(설치 프로그램 없음).
- 후속(같은 날, 시작 오류 안내): 트레이 없는 백그라운드 실행에서 서버 연결 실패 시 시작 자동 조회가 '팝업 조회 오류' 안내 창을 띄우던 것을, `MainWindow_Loaded`의 시작 조회가 `--show-main`일 때만 안내하도록 변경(`showErrorMessage: LaunchArguments.Current.ShowMain`). 실패 시 복구 간격 재조회는 그대로, 수동 재조회(관리 화면·트레이) 안내·426 업데이트 안내·CrashGuard 오류 안내는 유지. README·백그라운드 TODO 메모 갱신. 검증: WPF Release 빌드 경고·오류 0, 임시 폴더(DemoMode=false·서버 없음) 실행 시 기본은 안내 창 없음·프로세스 유지, `--show-main`은 '팝업 조회 오류' 표시. 9초 동안 20ms 간격 관찰에서 관리 화면은 시작 약 0.8초에 화면 밖(-16384, -16384)으로 약 30ms만 존재 후 숨김. BehaviorTests 1,711·RecoveryTests 154·ApiDemoTests 71 통과. 커밋·원격 반영.
- 상태: 커밋·원격 반영.

## 2026-11-03-30 — 20261103 폐쇄망 반입본 생성(11/3 작업 전체·MockSso 제외·로고 포함)

- 이유: 20261102 반입본(8986689) 이후 변경을 폐쇄망에 반입. 오전에 만든 20261103 반입본(7917c0d)은 폐쇄망에 쓰지 않고 삭제해(2026-11-03-29 뒤 기록 철회) 같은 날짜로 다시 생성.
- 변경: `scripts/export-offline-package.ps1 -Date 20261103 -PreviousExport 20261102 -PreviousCommit 8986689 -NotesFile <변경 요약> -VerifyBuild`로 offline-export/20261103 생성(기준 커밋 e938bf5). 변경 요약: 관리자 웹 CommonCKEditor 폴더 이동(최상위 파일 삭제·View 유지·`.next` 삭제 후 재기동)·퀴즈유형 참여형·미리보기 결과 문구, WPF 결과 큐 메모리 전용·QUIZ 결과 창 3유형·SURVEY 완료 안내·영상+퀴즈 완료 비율 기본 0.8·Demo 3117 옵션 샘플·MockSso/Popup.slnx 미반입과 빌드 방법, 서버 QUIZ 재채점 제거·SURVEY 선택 수 검증·완료 비율 기본값·3117 정책 버전, 실행할 DB 스크립트 없음. 로고 `hyundaiCi.png`·`webp`(Git 제외)는 2026-11-03 오전과 같은 임시 처리(506e3ec 내용을 작업 트리에만 적용 → 생성 후 원복, 커밋 없음)로 4-docs에 포함(MANIFEST-4-docs `L`). npm 변경이 없어 5-npm-ckeditor 미포함(20261102 묶음 유효).
- 주요 파일: offline-export/20261103(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 153·M 10·D 0, 웹 A 51·M 23·D 6(baseline 누적), WPF 소스 94(MockSso·Popup.slnx 없음), 문서 174(로고 2 포함). DELETE 누적 22개 + 20261102 이후 신규 1개(`zero-rule-web/main/src/components/CommonCKEditor.tsx`) + 미반입 개발용 절 3개(MockSso 2·Popup.slnx). TGZ 13,215,237바이트, SHA256 `7977345ac43194f47df23883241913c7024a515304b84870e8205801680f916e`.
- 검증: TAR 4개 파일 수·경로 대조, 제외 대상 누출 검사(MockSso·Popup.slnx 포함), TGZ 체크섬 일치, `-VerifyBuild`로 20261006 NuGet 반입본 + 3-popup-frameWork만으로 폴더형·단일 EXE(91,778,382바이트) publish 성공(Popup.csproj 직접 복원). 폐쇄망 반영은 미실행.
- 재생성(같은 날, WPF 백그라운드 실행 포함): 2026-11-03-31(8ef379c·6ecb950) 반영을 위해 `-Force`로 같은 옵션에 다시 생성(기준 커밋 6ecb950), 변경 요약에 기본 백그라운드 실행·`--tray`·로그인 자동 시작 1회 등록·시작 조회 실패 안내 숨김과 폐쇄망 확인 순서(설치 위치 실행 → Run 값 → 재로그인 자동 실행 → `--tray`) 추가. 로고는 같은 임시 처리(생성 후 스크립트 원복). 결과: 서버 A 153·M 10, 웹 A 51·M 23·D 6, WPF 소스 95(StartupOptions.cs 추가, MockSso·Popup.slnx 없음), 문서 174(로고 2), DELETE 동일. TGZ 13,225,075바이트, SHA256 `937608fa0d0d5a4358bafee532209c3305db75b68d608b759afe2b04c04adc6d`(오후 1차본 `7977345a…`는 대체). 검증: TAR 4개 대조·누출 검사·TGZ 체크섬, `-VerifyBuild` 폴더형·단일 EXE publish 성공. 폐쇄망 반영은 미실행.
- 재생성 2(같은 날, appsettings Startup 포함): 2026-11-03-32(a809916)와 원격 문서 2건(recieve_plan0.5·활성작업 3단계 통합검토) 반영을 위해 `-Force`로 다시 생성(기준 커밋 a809916). 변경 요약에 appsettings `Startup.TrayEnabled`·`AutostartEnabled`와 우선순위, 전 항목 주석·주석 허용, 폐쇄망 설정 파일은 덮어쓰지 말고 `Startup`만 추가·저장소 기본 `DemoMode: true` 주의 추가. 로고는 같은 임시 처리(생성 후 스크립트 원복). 결과: 서버 A 153·M 10, 웹 A 51·M 23·D 6, WPF 소스 95, 문서 176(로고 2), DELETE 동일. TGZ 13,234,684바이트, SHA256 `512bd8c56f90e9b9ae7c70d46e777308b547f59bfdfa31b11b7beca5b0421241`(`937608fa…` 대체). 검증: TAR 4개 대조·누출 검사·TGZ 체크섬, `-VerifyBuild` 폴더형·단일 EXE publish 성공. 폐쇄망 반영은 미실행.
- 재생성 3(같은 날, 개발자 가이드 문서 포함): 재생성 2 직후 원격에 올라온 문서 커밋 8건(영역별 개발자 가이드 통합 `docs/developers/frontend·backend·cs`, 3b10fb1까지)을 넣기 위해 기준 커밋 71f58ae로 `-Force` 재생성, 변경 요약 문서 항목에 개발자 가이드 통합 추가. 결과: 서버·웹·WPF·DELETE 재생성 2와 같음, 문서 182(로고 2 포함). TGZ SHA256 `2698be83b6266312a83d4eda80f9120cde118677471a76b9ec65c62f711e4c9c`(`512bd8c5…` 대체). 검증: TAR 4개 대조·누출 검사·TGZ 체크섬, `-VerifyBuild` 폴더형·단일 EXE publish 성공. 로고 임시 처리 후 스크립트 원복. 폐쇄망 반영은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-03-29 — docs: 폐쇄망 반입본에서 MockSso·Popup.slnx 제외

- 이유: 반입 준비. 폐쇄망 SSO·로그인을 폐쇄망 정책에 맞춰 반영해 개발용 임시 SSO 서버(MockSso)가 폐쇄망에서 필요 없어짐. MockSso를 포함한 솔루션(Popup.slnx)으로 복원하던 폐쇄망 빌드 스크립트는 MockSso가 없으면 복원이 실패하므로 함께 정리.
- 변경: `scripts/export-offline-package.ps1` 3-popup-frameWork 묶음 루트를 `popup-frameWork/Popup`만으로 줄이고 `Popup.slnx`를 추가 파일에서 제외, 누출 검사 정규식에 `MockSso/`·`Popup.slnx` 추가, 머리말·README-IMPORT 표 설명 갱신. `scripts/build-wpf-offline.ps1`는 `Popup.slnx` 대신 `Popup/Popup.csproj`를 직접 restore(publish는 기존과 같음). `OFFLINE_WPF_BUILD.md` 묶음 설명 갱신. 개발 저장소의 MockSso·Popup.slnx·`prepare-offline-packages.ps1`(외부망 NuGet 수집)은 그대로 둔다. 폐쇄망에 이전 반입된 MockSso 폴더는 DELETE 목록에 넣지 않았으며 빌드에 쓰이지 않는다.
- 주요 파일: scripts/export-offline-package.ps1, scripts/build-wpf-offline.ps1, OFFLINE_WPF_BUILD.md, version-history/CHANGELOG.md.
- 검증: 두 스크립트 PowerShell 구문 분석 오류 0. 반입 3-popup-frameWork와 같은 구성(Popup 소스·global.json·NuGet.config·build-wpf-offline.ps1, MockSso·Popup.slnx 없음) + 20261006 NuGet 반입본만으로 `.offline-verify`에서 오프라인 빌드 — 폴더형 publish(`popupSample.exe`)·단일 EXE(91,777,870 bytes) 생성 확인. 미실행: 실제 반입본 생성(`export-offline-package.ps1`, 다음 반입 때), 폐쇄망 PC 빌드.
- 후속(같은 날, 삭제 목록): 폐쇄망에 이전 반입된 MockSso를 정리하도록 `export-offline-package.ps1`이 DELETE-SINCE 목록 끝에 "2026-11-03부터 반입하지 않는 개발용 파일" 절을 추가 — HEAD의 `popup-frameWork/MockSso/MockSso.csproj`·`Program.cs`와 `popup-frameWork/Popup.slnx`(MockSso를 참조하는 솔루션이라 함께 삭제, 반입한 적 없는 개인 launchSettings.json 제외). 저장소에는 파일이 남아 있어 기존 git diff 삭제 목록에 잡히지 않으므로 `git ls-files`로 적는다. README-IMPORT 표·`cleanup-after-import.ps1` 설명·OFFLINE_WPF_BUILD.md 갱신. 검증: 두 스크립트 구문 분석 오류 0, 같은 줄을 담은 DELETE 파일과 `cleanup-after-import.ps1 -Root <임시> -Apply -SkipNodeModules -SkipStore`로 임시 폴더에서 MockSso 두 파일·Popup.slnx 삭제, Popup 소스 유지 확인(첫 실행이 CKEDITOR-KEEP.txt 누락으로 2단계에서 멈췄으나 1단계 삭제는 완료). 실제 반입본 생성·폐쇄망 적용은 미실행. 커밋·원격 반영.
- 상태: 커밋·원격 반영.

## 2026-11-03-28 — dev: SURVEY 제출 완료 안내 추가

- 이유: 요구사항 반영. SURVEY는 제출 후 안내 없이 바로 닫혀 제출 완료를 알 수 없었고, 관리자 웹 미리보기는 `미리보기: 제출 완료`를 표시해 문구도 달랐음. "설문조사가 완료되었습니다." 안내 표시로 확정.
- 변경: WPF `PopupManager.SubmitSurveyResult`가 SURVEY 결과(SUBMITTED)를 큐에 넣은 뒤 퀴즈 결과 창과 같은 형식(상단 제목 없음, 창 이름 "설문조사 완료")으로 "설문조사가 완료되었습니다." + 확인을 띄우고 닫음(`SurveyCompletedMessage`). 관리자 웹 `PopupPreview` SURVEY 제출 문구를 같은 값(`SURVEY_COMPLETED_MESSAGE`, popupQuizResultNotice.ts)으로 변경. ALL_SPEC·인터페이스 계약서 제출 설명, README 제출 흐름 갱신. 결과 계약·큐 적재 시점 변경 없음.
- 주요 파일: popup-frameWork/Popup/Managers/PopupManager.cs, zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx·popupQuizResultNotice.ts, scripts/PopupWindowTests/Program.cs, scripts/verify-completion-ux-43.cjs, docs/interfaces/WPF_POPUP_ALL_SPEC.md·POPUP_INTERFACE_SPEC.md, popup-frameWork/README.md, version-history/CHANGELOG.md.
- 검증: WPF Release 빌드 경고·오류 0. PopupWindowTests `CheckSurveyCompletedNotice`(안내 문구·제목 미표시·SUBMITTED 1건·닫힘, 모달은 HwndSource로 찾아 닫음) 추가 — 기존 환경 문제 검사(`CheckVideoQuizAspect60`) 제외 24개 검사 이름 지정 실행 414건 통과. BehaviorTests 1,711·RecoveryTests 154·ApiDemoTests 71 통과(새 모달로 멈춤 없음). 웹 `verify-completion-ux-43` 79건(SURVEY 제출 문구 1건 추가)·`verify-popup-preview-61` 52·`verify-popup-common-sample-69` 39·`verify-survey-rich-text-55` 23 통과, tsc·ESLint 0. 미실행: WPF 실기동·관리자 웹 실화면.
- 상태: 커밋·원격 반영.

## 2026-11-03-27 — dev: PU001 B-2/B-3/B-5/B-6 현행 유지 경로 회귀 테스트 추가

- 이유: PU001 B-2(passingScore 누락·비양수 항상 통과)·B-3(불합격 후 HIDDEN은 완료 아님·만료 후 재노출)·B-5(LATER는 showLater 재검사 없이 유예)·B-6(VIDEO+QUIZ 재생 실패 시 잠금 유지·닫기만 허용)을 현행 유지로 결정해, 이후 변경에서 깨지지 않도록 회귀 검사 필요.
- 변경(테스트만, 동작 코드 변경 없음):
  - WPF `scripts/PopupWindowTests` `CheckRegressionB2356`: B-2 passingScore null·0·-5·NaN 통과·점수 0·참여형 안내, B-3 불합격 판정 후 다시 보지 않기 + 보조 닫기 → HIDDEN(hideDays 7) 1건·SUBMITTED 없음, B-6 재생 실패 → 퀴즈 잠금·제출 비활성·다시 보지 않기 비활성·보조 닫기 표시, 닫으면 VIDEO_WATCHED(시청 30초)만 저장.
  - 서버 `WpfResultProcessorTest.closingWithoutSubmissionDoesNotCompleteQuizSurveyOrVideo`(QUIZ·SURVEY·VIDEO CLOSED와 QUIZ HIDDEN은 완료 처리 없음), `PopupDeliveredResultTest.videoQuizWatchAloneDoesNotCompleteThePopup`(영상+퀴즈 시청 기준 충족도 완료 아님), `WpfQuizRegressionDatabaseTest`(롤백 전용 실DB: QUIZ 전달 건 HIDDEN ACCEPTED·POPUP_STATUS=HIDDEN·미완료·후보 제외 → 숨김 기간을 과거로 옮기면 재노출·미완료). 실DB 테스트는 샘플 게시 기간이 지난 로컬 데이터에서도 돌도록 트랜잭션 안에서 QUIZ 게시 기간을 늘리고 롤백.
  - B-5는 기존 `laterDefersWithoutCompletionForEveryType`·`CheckLater52`가 확인하므로 추가하지 않음. PU001 TODO 회귀 항목 완료 표기.
- 주요 파일: scripts/PopupWindowTests/Program.cs, zero-rule-server/service/core/src/test/java/server/service/core/popup/wpf/WpfResultProcessorTest.java, PopupDeliveredResultTest.java, wpf/WpfQuizRegressionDatabaseTest.java(신규), docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test` 248건 통과·12 skip(Oracle 연동)·실패 0. 로컬 XE(POPUP) 실DB `WpfQuizRegressionDatabaseTest` 통과, 실행 후 SAMPLE-QUIZ-003 게시 기간이 원래 값(2026-10-19 종료) 그대로임을 확인(롤백). PopupWindowTests는 기존 환경 문제 검사(`CheckVideoQuizAspect60`)를 뺀 23개 검사 이름 지정 실행 412건 통과, BehaviorTests 1,711 통과. 참고: 로컬 샘플 팝업 4건의 게시 기간이 2026-10-19에 끝나 있어 기존 `WpfPopupDatabaseTest` 2건이 로컬에서 popup=null로 실패하던 원인이 데이터 상태임을 확인. 미실행: 원격 개발 DB(192.168.114.71:4004 접속 불가), WPF 실기동.
- 상태: 커밋·원격 반영.

## 2026-11-03-26 — dev: 관리자 웹 퀴즈 미리보기 결과 문구 WPF 정렬(PU001 Q3)

- 이유: WPF QUIZ 결과 안내를 커트라인형·만점형·참여형으로 나눴으나(2026-11-03-25) 관리자 웹 미리보기는 `미리보기: N점 · 통과/미통과 · 틀린 문항` 한 줄을 표시해 같은 팝업의 결과 문구가 달랐음.
- 변경: `PopupcommonComponent/popupQuizResultNotice.ts` 신규(WPF `QuizResultNotice`와 같은 유형 판별·문구·을/를 조사·통과 기준 개수/점수·틀린 문항 `[옵션]` 표시·보조 닫기 안내), `index.ts`에서 공개. `PopupPreview` 제출 채점이 채점 문항 수·정답 수·만점·전 문항 1점 여부를 계산해 이 모듈의 본문을 상태 문구로 표시(`white-space: pre-line`), 통과 점수 없음·0 이하·비정상은 0으로 보고 채점 문항이 없으면 통과(WPF QuizGrader와 같음). 보조 닫기 안내는 미리보기의 보조 닫기 표시 조건(영상 없는 QUIZ·배경 어둡기 꺼짐·푸터 표시·미달)과 같게 붙임. PU001 TODO 메모 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/popupQuizResultNotice.ts(신규), PopupPreview.tsx, index.ts, scripts/verify-completion-ux-43.cjs, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: `verify-completion-ux-43` 78건 통과(만점형 실패·통과 문구, 보조 닫기 안내 유무, 커트라인형 통과 2/4·실패 `(통과 기준: 75점 이상)`, 참여형 2/4 완료 — 기존 문구 검사 3건 교체·4건 추가). `tsc --noEmit` 오류 0, 변경 파일 ESLint 0, `verify-popup-preview-61` 52·`verify-popup-common-sample-69` 39·`verify-rgstpop-quiz-rule` 15·`verify-survey-rich-text-55` 23 통과. 미실행: 관리자 웹 실화면.
- 상태: 커밋·원격 반영.

## 2026-11-03-25 — dev: WPF QUIZ 결과 안내 커트라인형·만점형·참여형 분리(PU001 Q3)

- 이유: 기획서(106·109) QUIZ 결과 화면이 커트라인형·만점형·참여형별로 문구·버튼·정답 개수 표시가 다르나, WPF는 유형 구분 없이 성공 "점수 N점 / 평가를 통과했어요"(완료), 실패 "점수·통과 점수 / 다시 도전해 주세요"(답안 수정) 한 가지만 표시했음.
- 변경:
  - `Managers/QuizResultNotice.cs` 신규: passingScore로 유형 판별(0 이하·미설정·채점 문항 없음 = 참여형, 만점 이상 = 만점형, 그 밖 = 커트라인형)하고 기획서 문구로 (제목, 본문, 버튼) 생성. 성공 버튼 "확인", 실패 "다시 풀기". 커트라인형·참여형은 `N/M개`(정답 채점 문항 수/채점 문항 수), 커트라인 실패는 `(통과 기준: N개 이상)`(전 문항 1점이 아니면 `N점 이상`). 실패 안내에 틀린 문항 번호·보조 닫기 안내 유지. 퀴즈 이름은 팝업 제목(비면 "퀴즈")에 받침 기준 을/를(비한글 "을(를)").
  - `QuizGrader.Result`·`SurveySubmission`에 CorrectCount·ScoredCount·MaxScore·UnitScored 추가(안내 전용, 결과 계약 미포함), `SurveyPopupView`가 전달. `PopupManager.SubmitSurveyResult`가 성공·실패 모두 `QuizResultNotice` 사용, 기존 `BuildQuizFailedMessage` 삭제. 결과 큐 적재 시점(안내 전)·score/passed 계약·창 유지/재채점 흐름은 그대로. VIDEO+QUIZ도 같은 경로.
  - 테스트: PopupWindowTests `CheckQuizResultNoticeQ3`(10문항 1점: 커트라인 6 기준 7/10 성공·3/10 실패, 만점 10/10 성공·9/10 실패, 참여형 2/10 passed=true·score 2, 조사, 배점 10점일 때 점수 기준) 추가, `CheckQuizFailedMessage43` 새 문구로 갱신, 검사 이름 인자로 일부만 실행하는 옵션 추가. BehaviorTests(로컬 전용) 모달 제목 갱신.
  - 문서: `WPF_POPUP_ALL_SPEC.md`(제출 규칙·제출 실패 행), `WPF_POPUP_MINIMAL_SPEC.md`(QUIZ 미통과 동작 행, 고정 동작 설명만), `POPUP_INTERFACE_SPEC.md` 제출 설명, `popup-frameWork/README.md` 제출 흐름, PU001 TODO Q3 두 항목 완료 표기.
- 주요 파일: popup-frameWork/Popup/Managers/QuizResultNotice.cs(신규), Managers/PopupManager.cs, Services/QuizGrader.cs, Models/SurveySubmission.cs, Views/Contents/SurveyPopupView.xaml.cs, scripts/PopupWindowTests/Program.cs, docs/interfaces/WPF_POPUP_ALL_SPEC.md·WPF_POPUP_MINIMAL_SPEC.md·POPUP_INTERFACE_SPEC.md, popup-frameWork/README.md, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md. 로컬 전용(Git 제외): popup-frameWork/Popup.BehaviorTests/Program.cs.
- 검증: WPF Release 빌드 경고·오류 0. PopupWindowTests는 전체 실행 시 기존 `CheckVideoQuizAspect60`에서 중단(원격 접속 작업 영역 1280×672, 2026-11-03-13과 같은 환경 문제)해 그 검사를 뺀 나머지 22개 검사를 이름 지정으로 실행 — 399건 통과(`CheckQuizResultNoticeQ3`·`CheckQuizFailedMessage43` 포함). BehaviorTests 1,711(QUIZ 실패 → 다시 풀어 주세요 창 유지·미저장, 정답 재제출 → 통과 안내 후 닫힘·SUBMITTED 1건)·RecoveryTests 154·ApiDemoTests 71 통과. 미실행: 실제 WPF 실기동 화면 확인(모달 문구·줄바꿈 표시), 원격 개발 DB 연동, 관리자 웹 미리보기 문구 정렬.
- 후속(같은 날): 결과 창 상단 굵은 제목을 그리지 않도록 `PopupAlert.Show/CreateDialog`에 `showHeading`(기본 true) 추가, 퀴즈 결과 안내만 false — 제목 문자열은 창 이름(Window.Title)으로만 남아 스크린리더·자동화 식별에 쓰이고 다른 안내 모달은 그대로. 틀린 문항 번호 표시는 `QuizResultNotice.Build`의 `[옵션] 틀린 문항 번호` 주석 아래 두 줄만 주석 처리하면 빠지도록 분리. PopupWindowTests에 제목 미표시·창 이름 유지 검사 추가(이름 지정 실행 400건 통과), BehaviorTests의 `CreateDialog` 리플렉션 호출 인자 갱신 후 1,711건 통과. 커밋·원격 반영.
- 상태: 커밋·원격 반영.

## 2026-11-03-24 — dev: 관리자 웹 퀴즈유형 참여형 추가(PU001 Q3)

- 이유: PU001 Q3 참여형을 기존 계약의 QUIZ `passingScore=0`으로 표현하기로 했으나, 관리자 등록 화면은 퀴즈유형(만점·커트라인·통과/실패, 기준 1~문항 수)으로만 통과 점수를 만들어 0을 저장할 수 없었고, 0으로 저장된 팝업을 열면 커트라인 1개로 복원돼 다시 저장 시 1로 바뀌었음(2026-11-03-23 확인).
- 변경: 공통 `popupQuizRule.ts`에 `PARTICIPATION`('참여형')과 `PARTICIPATION_PASSING_SCORE=0` 추가 — `withQuizRule`은 문항 1점·채점 대상 유지 후 통과 점수 0, `readQuizRule`은 0을 참여형으로 복원, `validateQuizRule`은 참여형에 기준 개수 검사 생략. `PopupQuizRuleFields`에 참여형 안내 문구(정답 개수 무관 제출 완료·실제 점수 전송). 가이드 데이터·실행 예시 힌트, `POPUP_FRONT_SAMPLE_HANDOVER.md`·`ADMIN_POPUP_PREVIEW_COMPONENTS.md` 퀴즈유형 설명, PU001 TODO Q3 진행 기록 갱신. RgstPop 등록 화면과 IS063M02 전달 샘플이 같은 코드를 사용. JSON 계약·서버·WPF 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/popupQuizRule.ts, PopupQuizRuleFields.tsx, guide/guideData.ts, guide/guideRunners.tsx, scripts/verify-rgstpop-quiz-rule.cjs, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: `verify-rgstpop-quiz-rule` 15건 통과(참여형 선택 시 기준 개수 입력 없음·통과 점수 0점 표시·저장 passingScore 0·전 문항 1점 채점, passingScore 0 데이터 참여형 복원·재저장 0 유지 4건 추가). `tsc --noEmit` 오류 0, 변경 파일 ESLint 0, `verify-popup-common-sample-69` 39·`verify-popup-preview-61` 52·`verify-completion-ux-43` 75 통과. 미실행: 관리자 웹 실화면, 원격 개발 DB 저장·조회, WPF 참여형 완료 모달(별도 작업).
- 상태: 커밋·원격 반영.

## 2026-11-03-23 — dev: Q3 참여형 passingScore=0 저장·전달 경로 확인

- 이유: PU001 Q3 참여형을 기존 계약의 `popupType=QUIZ`·`passingScore=0`으로 표현하기로 해, 관리자 등록·서버 저장/조회·WPF 전달·채점 전 구간에서 0이 유지되는지 검증 필요.
- 변경: `PopupAdminQuestionsTest.participationQuizPassingScoreZeroIsSavedAndDelivered` 추가(QUIZ passingScore 0 저장 명령 값 0, `WpfPopupItem` 응답 JSON에 `passingScore` 0 포함, 음수 저장 거절). PU001 TODO §4-2 Q3에 경로별 확인 결과·남은 작업 기록. 동작 코드 변경 없음.
- 확인 결과: 서버 저장 검증(0~총점)·DB(CHECK ≥ 0)·조회·WPF 응답(NON_NULL, 0 유지)·3117 샘플 규칙은 0 허용. WPF는 0이면 항상 통과해 실제 score·`passed=true`로 SUBMITTED 생성하나 통과 모달이 "평가를 통과했어요"라 참여형 문구와 다름. 관리자 웹 등록 화면은 퀴즈유형(기준 1~문항 수)만 있어 0을 입력할 수 없고, 0으로 저장된 팝업을 열어 다시 저장하면 커트라인 1개로 복원돼 1로 바뀜. 3111 단건 샘플은 컬럼이 없어 항상 null.
- 주요 파일: zero-rule-server/service/core/src/test/java/server/service/core/popup/PopupAdminQuestionsTest.java, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: `:service:core:test --tests *PopupAdminQuestionsTest` 18건 통과. 관리자 웹·WPF는 정적 추적(`popupQuizRule.ts` readQuizRule·withQuizRule·validateQuizRule, `PopupEditorDialog` hidePassingScore, `QuizGrader`, `PopupManager.SubmitSurveyResult`). 미실행: 원격 개발 DB 실DB 저장·조회(접속 불가), 관리자 웹 실화면, WPF 실기동.
- 상태: 커밋·원격 반영.

## 2026-11-03-22 — dev: 동영상+퀴즈 completionRatio 미설정 기본값 0.8 통일(PU001 B-7)

- 이유: PU001 B-7 결정. 동영상+퀴즈의 `completionRatio` 미설정 시 관리자 웹 미리보기·등록 화면은 0.8, WPF·서버 시청 완료 판정과 서버 샘플 기본값은 1.0으로 달라 같은 팝업의 완료 기준이 화면마다 달랐음.
- 변경:
  - 기준: 동영상+퀴즈(QUIZ + `content.videoEnabled=true`) 미설정(null·생략)은 0.8, VIDEO 단독 미설정은 1.0 유지, 명시 값은 그대로.
  - WPF: `VideoCompletion.DefaultVideoRatio`·`DefaultVideoQuizRatio`·`DefaultRatio(videoQuiz)` 추가, `PopupFactory`가 유형별 기본값으로 `VideoQuizPopupView`·`PopupOptions.CompletionRatio`를 채움. DemoPopupGateway(영상+퀴즈 제출 0.8·VIDEO 시청 1.0), DemoJsonValidator 기본값, Demo 옵션 입력 안내·3117 샘플 라벨 갱신.
  - 서버: `PopupService.saveVideoProgress` 미설정 기준을 문맥 유형(QUIZ=영상+퀴즈 0.8, VIDEO 1.0)으로 결정(`defaultCompletionRatio`). 3117 전체 JSON 샘플(`PopupFullJsonSampleService`·`PopupJsonValidator`, 정책 버전 `3117-REG-2026-11-03`)·3111 단건 샘플(`PopupSingleResponseAssembler`) 기본값을 영상+퀴즈 0.8로. 기본값 예시 파일 `DTIY3117-register-defaults-full.txt` 재생성(QUIZ_VIDEO 블록 0.8), 샘플 테스트 기대값 갱신. WPF 응답의 completionRatio는 기존처럼 null을 그대로 전달.
  - 웹: `PopupPreview` 미리보기 판정(`requiredRatio`)·영상 영역 완료 기준 문구가 미설정 영상+퀴즈를 0.8로 표시(기존 `withPreviewFallback`을 거치지 않는 호출도 같은 값).
  - 문서: `POPUP_INTERFACE_SPEC.md` 변경 기록·필드 표·§8 설명, `WPF_POPUP_ALL_SPEC.md`·`WPF_POPUP_MINIMAL_SPEC.md`(VIDEO+QUIZ 행만 0.8, VIDEO 행 1.0 유지), `POPUP_OPTION_GUIDE.md`, 서버 샘플 API 문서 2종, `DTIY3117-option-samples.md` 정책 버전, `db/oracle/01` POPUP_NOTICE.COMPLETION_RATIO 주석 문구, PU001 TODO B-7 완료 표기.
- 주요 파일: popup-frameWork/Popup/Services/VideoCompletion.cs, Factories/PopupFactory.cs, Services/DemoPopupGateway.cs, DemoJsonValidator.cs, zero-rule-server/service/core/src/main/java/server/service/core/popup/PopupService.java, sample/fulljson/PopupFullJsonSampleService.java·PopupJsonValidator.java, sample/PopupSingleResponseAssembler.java, zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx, scripts/verify-completion-ux-43.cjs, docs/interfaces/*, docs/POPUP_OPTION_GUIDE.md, db/oracle/01_popup_schema_oracle.sql, version-history/CHANGELOG.md.
- 검증: WPF Release 빌드 경고·오류 0, BehaviorTests 1,711·RecoveryTests 154(로컬 전용)·ApiDemoTests 71 통과. 서버 `gradlew test` 244건 통과·11 skip(Oracle 연동)·실패 0(샘플 기대값 5건 0.8로 갱신 후). 웹 `tsc --noEmit` 오류 0, 변경 파일 ESLint 0, `verify-completion-ux-43` 75건(미설정 VIDEO 100%·영상+퀴즈 80% 판정·문구 4건 추가)·`verify-popup-preview-61` 52·`verify-popup-transform-64` 77·`verify-popup-pick-fields` 34·`verify-popup-common-sample-69` 39 통과. 미실행: 원격 개발 DB 실DB 테스트(192.168.114.71:4004 접속 불가), DB 주석 변경 스크립트 적용(01 파일 문구만 수정), 원격 서버 배포, WPF 실기동·관리자 웹 실화면.
- 상태: 커밋·원격 반영.

## 2026-11-03-21 — dev: 서버 SURVEY 최소·최대 선택 수 제출 검증 추가(PU001 B-4)

- 이유: PU001 B-4 결정. SURVEY 복수 선택의 `minSelections`·`maxSelections`는 관리자 저장 시 범위만 검증하고 WPF·관리자 미리보기 화면에서만 제한했으며, 서버 결과 수신은 선택 수를 검사하지 않아 화면 제한을 벗어난 결과도 저장될 수 있었음.
- 변경: `PopupService.validateAnswer`에서 `validateSelectionCount` 호출 — MULTIPLE_CHOICE 문항의 선택 수가 최대 초과이거나 1개 이상 골랐는데 최소 미달이면 `IllegalArgumentException`("문항" 포함 → `WPF_INVALID_ANSWER`, REJECTED). 필수 문항 0개는 기존 필수 답안 검사로 거절되어 필수는 max(1, 최소) 기준과 같음. 값 null은 제한 없음, QUIZ는 저장 시 NULL이라 검사 대상 아님. `PopupQuestionRules` 주석, `POPUP_INTERFACE_SPEC.md` 변경 기록·maxSelections 행·REJECTED 코드 표, PU001 TODO B-4 완료 표기. JSON 계약·WPF·웹 변경 없음.
- 주요 파일: zero-rule-server/service/core/src/main/java/server/service/core/popup/PopupService.java, PopupQuestionRules.java, zero-rule-server/service/core/src/test/java/server/service/core/popup/PopupSubmitSelectionCountTest.java(신규), wpf/WpfPopupServiceTest.java, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test` 244건 통과·11 skip(Oracle 연동)·실패 0 — 최대 초과·최소 미달 거절(저장 0건), 경계값 2·3개 저장, 선택 문항 0개 허용·1개 거절, 필수 0개 기존 필수 검사, 제한 없음 전체 선택 허용, 거절 메시지 `WPF_INVALID_ANSWER` 분류. 미실행: 원격 개발 DB 실DB 테스트(192.168.114.71:4004 TCP 접속 실패), 원격 서버 배포, WPF 연동 실기동.
- 상태: 커밋·원격 반영.

## 2026-11-03-20 — dev: 서버 QUIZ 재채점 제거(PU001 B-1)

- 이유: PU001 B-1 결정(채점·합격 판단은 WPF 로컬 판정, 서버 독립 재채점·불일치 경고 제거). 서버는 문항별 채점 후 합계·통과를 계산했지만 저장 값은 WPF `score`·`passed`로 덮어써 결과는 경고 로그와 문항 상세의 진단값에만 쓰였고, 문항 상세 EARNED_SCORE·CORRECT_YN을 읽는 서버 코드는 없었음.
- 변경:
  - `PopupService.submitResponse`: `gradeAnswer` → `validateAnswer`(채점 없이 답안 형식만 검증: 서술형 선택지 제출·선택형 textAnswer·단일 선택 복수 응답·중복 선택지·문항에 없는 선택지 거절). 합계·통과 계산과 `logClientScoreMismatch`·Logger 제거. QUIZ는 WPF score(소수 2자리)·passed 저장, 누락·음수·비정상 수 거절 유지. SURVEY는 0점·통과 고정(이전에는 서버 계산값이었으나 SURVEY 문항은 비채점이라 결과 같음). 문항 상세 EARNED_SCORE·CORRECT_YN은 null 저장.
  - `PopupQuestionRules.matchesText`와 해당 테스트 2건 제거(재채점 전용, 다른 사용처 없음).
  - `PopupSubmitScoreTest`: 정답 선택에도 WPF 값 저장·문항 상세 null 저장 검증, 재채점 제거 후 답안 형식 검증 유지 검사 추가, SURVEY 0점 저장 확인.
  - 주석·문서: WpfResultType·WpfResultProcessor·DemoPopupGateway 주석, `POPUP_INTERFACE_SPEC.md` §10.6 및 변경 기록(JSON 계약 변경 없음), PU001 TODO B-1 완료 표기. WPF 동작·MINIMAL/ALL_SPEC 계약 변경 없음.
- 주요 파일: zero-rule-server/service/core/src/main/java/server/service/core/popup/PopupService.java, PopupQuestionRules.java, wpf/WpfResultProcessor.java, zero-rule-server/domain/src/main/java/server/domain/popup/wpf/WpfResultType.java, zero-rule-server/service/core/src/test/java/server/service/core/popup/PopupSubmitScoreTest.java·PopupQuestionRulesTest.java, popup-frameWork/Popup/Services/DemoPopupGateway.cs, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test` 238건 통과·11 skip(Oracle 연동)·실패 0. 로컬 XE(POPUP) 실DB 지정 `:service:core:test` 165건 중 163 통과, `WpfPopupDatabaseTest` 2건 실패(조회 popup=null) — 변경 전 HEAD 별도 작업 트리에서도 같은 2건 동일 실패로 로컬 샘플 데이터 상태 문제(2026-10 기록과 같음). `PopupQuestionDatabaseTest`(QUIZ 제출 저장 포함)·`WpfDeliveredResultDatabaseTest`는 로컬 XE에서 통과. 미실행: 원격 개발 DB 실DB 테스트(192.168.114.71:4004 리스너 없음 ORA-12541), 원격 서버 배포, WPF 연동 실기동.
- 상태: 커밋·원격 반영.

## 2026-11-03-19 — docs: WPF 최소 사양서 ShowLater 행 보완

- 이유: 정합성 보완(PU001 B-8 결정). 나중에 보기(`showLater`, TODO52-2)는 WPF·서버·ALL_SPEC·인터페이스 계약서에 구현·기재되어 있으나 최소 사양서 필드 표에만 행이 없었음.
- 변경: `WPF_POPUP_MINIMAL_SPEC.md` 공통 필드 표에 ShowLater 행 추가(기본 false, `ShowFooter=true`일 때만 표시, 결과 `LATER`·서버 재노출 유예, 완료 기준 전 유일한 화면 이탈 버튼). 최소 JSON 예시 파일은 생략 시 false로 동작하므로 변경하지 않음. PU001 정합성 검토 TODO B-8 후속 항목 완료 표기.
- 주요 파일: docs/interfaces/WPF_POPUP_MINIMAL_SPEC.md, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: `WPF_POPUP_ALL_SPEC.md` 55·81행, `POPUP_INTERFACE_SPEC.md` 321·961·964행 기재와 대조. 코드 변경 없음.
- 상태: 커밋·원격 반영.

## 2026-11-03-18 — docs: WPF 최소 사양서 QUIZ 배점 기본값 정정·통과 결과 전달 설명 추가

- 이유: 정합성 보완. 최소 사양서에 QUIZ 통과 여부(`passed`)가 결과로 어떻게 전달되는지 설명이 없었고, `QuestionScore` 누락 시 0점으로 적혀 있어 코드(`QuizGrader.DefaultQuestionScore`=1)·ALL_SPEC·인터페이스 계약서(1점, 3.7 보완 2026-10-21)와 달랐음.
- 변경: `WPF_POPUP_MINIMAL_SPEC.md` QuestionScore 행을 기본값 `null` → 1·누락 시 1점 계산으로 정정. API 흐름 절에 QUIZ 통과 판정(합계 ≥ passingScore)·불합격 시 미전송·통과 시 `SUBMITTED`에 `score`·`passed` 포함·누락 시 서버 `REJECTED`·서버는 값 그대로 저장 설명 추가(계약 변경 없음, 계약서 §10.6 연결). PU001 정합성 검토 TODO 결정 8번·§4-2 B-8 후속 항목에 정정 사실 기록(B-8 중 ShowLater 행 보완은 미반영).
- 주요 파일: docs/interfaces/WPF_POPUP_MINIMAL_SPEC.md, docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 기재 내용을 `QuizGrader.cs`(통과 계산·배점 기본 1점), `PopupManager.cs:260`(불합격 시 미전송), `PopupResultBuilder.cs:107-108`, `PopupService.java:611-620`(score·passed 누락 거절·그대로 저장), `POPUP_INTERFACE_SPEC.md` 896·1016·1148행과 대조. 코드 변경 없음.
- 상태: 커밋·원격 반영.

## 2026-11-03-17 — dev: 결과 큐 메모리 전용 전환(파일 접근 제거)

- 이유: A 실행 순서 5번. 2026-10-28 결정(VMware 환경의 로컬 드라이브 쓰기 제약으로 결과 미전송 큐를 메모리에만 보관, 종료 시 유실 수용)이 구현 대기였고, 코드에는 `pending-results.json` 읽기·쓰기·손상 백업이 남아 있었음.
- 변경:
  - `PopupResultQueue`: 파일 함수(Load/Save/TrySave/ReadFile)·`_unsaved`·`FileJsonOptions`·경로 인자를 제거하고 인스턴스 메모리 목록 `_pending` 하나로 통합. Enqueue는 resultId 중복 교체 후 적재, CountPending은 메모리 건수. Flush는 잠금 밖에서 전송하고 종결 시 **보낸 객체 참조만** 제거해 전송 중 같은 resultId 갱신 항목을 과거 응답으로 지우지 않음. 파일 사용 불가 때문의 Blocked 분기 삭제(미종결·전송 중단일 때만 Blocked). 400 격리·INTERNAL_ERROR 실행당 3회·426 중단·REJECTED 종결·다른 resultId 응답 보관은 유지. RetainForExit는 메모리 적재(예외 없음).
  - Demo: 데모 큐 임시 파일 경로 제거. API Demo: 연결별 파일(`%TEMP%/Popup/api-demo/pending-<해시>.json`) 대신 연결마다 새 메모리 큐, 연결 변경 시 미전송 결과가 버려진다는 확인 문구로 변경, `SafeCountPending`·"확인 불가" 표시 제거, 검증용 `ApiQueueFilePath` → `ApiQueue`.
  - PopupManager·PopupOptions·MainWindow·ClientVersion·PopupApiService 주석과 로그를 파일 저장 → 큐 적재·종료 시 유실 기준으로 정리(동작 변경 없음).
  - 테스트: RecoveryTests 큐 검사 재작성(파일·손상 백업·다음 실행 복원 검사 제거, 같은 실행 재전송 원본 객체 유지, 같은 resultId 갱신 보호, 재시작=새 인스턴스 0건, 생성자·필드에 경로 없음, 기존 `%LOCALAPPDATA%\Popup\pending-results.json` 미생성·미변경, Flush 중 8스레드×50건 동시 적재), RecoveryTests에 `PopupOptions.MinWindowSize` 테스트 전용 상수 추가(TODO68 이후 링크된 DTO가 WPF 모델을 참조해 빌드가 깨져 있던 문제), ApiDemoTests 큐 파일 검사 → 메모리 건수·연결별 새 인스턴스, BehaviorTests 큐 파일 경로·`FileJsonOptions` 왕복 검사 제거.
  - 문서: POL-12·POLICY(POL-12-01·02), popup-frameWork/README 결과 큐 절·API Demo 연결 경계, WPF_POPUP_ALL_SPEC·MINIMAL_SPEC·POPUP_INTERFACE_SPEC의 파일 큐·다음 실행 재전송·설계 39-1(큐 파일 읽기 불가 시 조회 보류) 설명을 메모리 전용 기준으로 갱신. 3117 후속 TODO 큐 설명 갱신. 결과 큐 TODO 체크(VMware 실환경 항목만 미체크), ACTIVE_TASKS A-1 5번 완료 표기. TODO53 큐 장애 정책 보류 기록은 변경하지 않음.
- 주요 파일: popup-frameWork/Popup/Services/PopupResultQueue.cs, popup-frameWork/Popup/DemoWindow.Api.cs, popup-frameWork/Popup/DemoWindow.xaml.cs, popup-frameWork/Popup/Managers/PopupManager.cs, popup-frameWork/Popup/Models/PopupOptions.cs, scripts/ApiDemoTests/Program.cs, popup-frameWork/README.md, docs/interfaces/*, docs/policies/POL-12.md·POLICY.md·ACTIVE_TASKS.md, docs/design/20261028_결과큐_메모리전용_파일접근제거_TODO.md, docs/design/20261028_DTIY3117_사번조회_최소구성_후속TODO.md, version-history/CHANGELOG.md. 로컬 전용(Git 제외): popup-frameWork/Popup.RecoveryTests/Program.cs·PopupOptionsStub.cs, popup-frameWork/Popup.BehaviorTests/Program.cs.
- 검증: WPF Release 빌드 경고·오류 0. `dotnet run --project popup-frameWork/Popup.RecoveryTests` 154건 통과, `dotnet run --project scripts/ApiDemoTests` 71건 통과, `dotnet run --project popup-frameWork/Popup.BehaviorTests` 1,711건 통과. PopupResultQueue·Demo 파일에서 File/Directory/Path/LocalApplicationData/TEMP 사용 grep 0건. `scripts/PopupWindowTests`는 기존 `CheckVideoQuizAspect60`에서 중단 — 원격 접속으로 주 모니터 작업 영역 1280×672(2026-11-03-13과 같은 환경 문제, 큐 변경과 무관). 미실행: VMware 실환경(쓰기 제약) 실행, 실제 프로세스 재시작·서버 도달 여부 구분(R1).
- 상태: 커밋·원격 반영.

## 2026-11-03-16 — PU001P01~P06 호출 경로 정적 추적 결과 기록

- 이유: A 실행 순서 4번. PU001 요구사항 TODO P1(WPF 코드/계약 정합성 점검) 5건이 미착수 상태여서 WPF·관리자 웹·서버의 호출 경로를 정적으로 추적해 Q1~Q7 대비 판정과 차이를 확정.
- 변경: PU001 TODO에 §4-1 추가 — 범위별 판정(푸터·닫기·LATER, QuizGrader, VideoCompletion은 일치, 웹 미리보기·서버 전달은 부분 일치)과 근거 파일·행, 결정 필요 8건(서버가 QUIZ 재채점 후에도 클라이언트 score·passed로 저장, passingScore 미설정 시 항상 통과·샘플 경로 null, 불합격 뒤 HIDDEN 가능, 서버 최소·최대 선택 수 미검증, LATER 수신 시 showLater 미확인, VIDEO+QUIZ 재생 실패 처리, 웹 fallback 0.8 vs 1.0, MINIMAL_SPEC의 ShowLater 누락·QuestionScore 0점 문구). P1 5건 체크(결과 화면 문구 대조는 기획서 원본 수신 후). ACTIVE_TASKS A-1 4번 완료 표기.
- 주요 파일: docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md, docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증: 정적 코드 읽기(WPF `PopupWindow`·`PopupManager`·`PopupResultBuilder`·`QuizGrader`·`VideoCompletion`·`VideoQuizPopupView`, 웹 `PopupPreview`·`popupPreviewFallback`·`popupQuizRule`·RgstPop, 서버 `PopupService`·`WpfPopupItem`·`WpfResultProcessor`·매퍼). 핵심 주장(나중에 보기 조건, passingScore 처리, 불합격 시 창 유지, 서버의 클라이언트 점수 저장, fallback 0.8, MINIMAL_SPEC 문구)은 해당 행을 직접 재확인. 실행·실화면·실DB 검증 없음. 코드·인터페이스 문서 변경 없음.
- 상태: 커밋·원격 반영. 결정 필요 8건은 미결.

## 2026-11-03-15 — dev: pickPopupFields JSON 직렬화 구별 검사 추가

- 이유: A 실행 순서 3번. WEB 책임 분리 TODO F-4의 "미설정(생략·null)과 명시 false·0·빈 문자열이 입력·추출·전송까지 구별" 항목에 추출 단계 검사만 있고 전송(JSON 직렬화) 단계 검사가 없었음.
- 변경: `scripts/verify-popup-pick-fields.cjs` §7 추가(9건) — 편집기의 입력 비움 동작(IS063M02Sample·PopupSampleEditor는 undefined, PopupQuestionEditor 배점·선택 수는 null)을 그대로 재현해 `pickPopupFields` → `JSON.stringify`/`parse` 결과 확인: 키 삭제·undefined는 본문에서 생략, null은 null로 유지, 0·false·빈 문자열 유지, 추출 단계에서 보존한 undefined 키도 전송 시 생략과 같아짐, 같은 필드의 미설정 본문과 명시 0 본문이 다름. 제품 코드 변경 없음. 원본 TODO F-4 해당 항목 체크, ACTIVE_TASKS A-1 3번 완료 표기.
- 주요 파일: scripts/verify-popup-pick-fields.cjs, docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md, docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증: `node scripts/verify-popup-pick-fields.cjs` 34건 통과(변경 전 HEAD 25건 통과). 서버 쪽 "유효하지 않은 명시값 거절·누락값만 기본값" 항목은 이번 범위 밖으로 미체크 유지. 실화면 확인 없음.
- 상태: 커밋·원격 반영.

## 2026-11-03-14 — D 추가 정정(A 실행판단 검토 §7) 원본 TODO 반영

- 이유: A 실행 순서 2번. 이미 끝났거나 후속 결정으로 대체된 항목이 원본 TODO에 미체크·낡은 서술로 남아 진행 현황을 왜곡. 근거가 확인된 항목만 정정하고 실환경 미실행 항목은 완료 처리하지 않음.
- 변경(항목 문구는 유지하고 체크와 줄 끝 `— 2026-11-03 대조:` 근거만 추가):
  - TODO14: 249·254·255·322·324·410·413·622~627 체크(MANIFEST 반입본 확인, 747행 DevUserId·prototype 반입 결정, WPF localhost는 주석·예시뿐, 개인 경로 grep 0건, Media EmbeddedResource, Services git mv 이후 빌드·테스트 통과). 323(pnpm store → node_modules 폴더 복사)·327(FIXED 제거 → TODO58) 대체 표기.
  - TODO18 168·196, TODO28 118·175, TODO24 56 대체 표기. TODO28 104 체크(폐쇄망 실제 글꼴 설치 확인은 R4 잔여). TODO19 114 체크(`WpfApiOracleHttpTest` Order(3)). TODO62 58·59·61 체크(RichTextTests 113건, 서버 gradle test 실패 0, C10 해소).
  - TODO53-11 본문의 "관리자 웹 서버는 개발계에서만 가능" 서술을 로컬 관리자 웹 + 원격 개발 DB 실화면 가능(2026-10-29-12)·R1 수행으로 정정. TODO45-7에 대조 완료(2026-10-17)·45-6 실행 뒤 닫는다는 상태 문구 추가(미체크 유지).
  - PopupCommonGuide 67행: `next build` 33페이지 성공(2026-10-30-29, 가이드 마지막 변경 이후) 반영, 로그인 실화면만 미실행으로 남김(미체크 유지).
  - WEB 책임 분리 21·82·83 체크(GuideStartTab·guideData 안내 문구, PopupcommonComponent fetch/axios/`/api/`·DTIY 0건), 81은 상시 원칙 표기.
  - ACTIVE_TASKS A-1 2번 완료 표기, A 실행판단 검토 §7에 반영 기록.
- 주요 파일: docs/design/14_*·18_*·19_*·24_*·28_*·45_*·53_*·62_* TODO, docs/design/20261030_PopupCommonGuide_화면정리_구현명세_TODO.md, docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md, docs/policies/ACTIVE_TASKS.md, docs/reviews/20261103_활성작업_A실행판단_검토.md, version-history/CHANGELOG.md.
- 검증: 각 근거를 현행 소스·CHANGELOG·CONFLICTS와 정적 재대조(grep·git log). 테스트 재실행·실화면·폐쇄망 확인은 하지 않음. 코드 변경 없음.
- 상태: 커밋·원격 반영.

## 2026-11-03-13 — dev: 56-8 같은 문구·다른 optionId 검사 추가

- 이유: 2026-11-03 D 대조에서 TODO56의 유일한 미구현 항목(56-8 동일 문구에 서로 다른 optionId가 있을 때 선택·결과가 ID로 구분되는지 확인)을 A 실행 순서 1번으로 처리. 제품 코드는 이미 optionId 기반이라 회귀 검사만 추가.
- 변경: `scripts/PopupWindowTests/Program.cs`에 `CheckSameTextOptionIds56` 추가 — QUIZ에 같은 문구("예") SINGLE(9001·9002·9003)·MULTIPLE(9201·9202·9203, 정답 9201·9202) 문항을 띄워 실제 RadioButton/CheckBox 선택 → `CollectAnswers` → `QuizGrader`(오답 조합 1점 불합격 → 정답 조합 2점 합격) → `PopupResultBuilder` 결과 DTO `OptionIds`가 모두 같은 ID를 쓰는지 확인. 원본 TODO56 56-8 체크·머리말 갱신, ACTIVE_TASKS A 행 완료 표기. Demo 샘플은 추가하지 않음.
- 주요 파일: scripts/PopupWindowTests/Program.cs, docs/design/56_SURVEY_QUIZ_선택상태_응답안내_UX_TODO.md, docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증: 새 검사를 단독 실행해 7건 통과. 처음 전체 실행은 기존 `CheckVideoQuizAspect60`의 "[TODO60] restoring the window width recalculates instead of holding (281.4, width 657)"에서 중단됐고 변경 전 HEAD 소스로도 같았음 — 원격 접속으로 주 모니터가 1280×720(작업 영역 높이 672)이어서 검사가 여는 760×860 창이 줄어든 환경 문제. 주 모니터를 2560×1440으로 되돌린 뒤 `dotnet run --project scripts/PopupWindowTests` 전체 **421건 통과**(기존 414 + 신규 7). 코드 결함 아님.
- 상태: 커밋·원격 반영. 참고: PopupWindowTests의 TODO60 창 크기 검사는 주 모니터 작업 영역이 창보다 작으면 실패하므로 실행 환경(주 모니터 해상도)을 함께 기록.

## 2026-11-03-12 — A 실행 판단 사용자 승인 7건 반영

- 이유: 20261103 활성작업 A 실행판단 검토 §8의 7개 결정을 사용자 승인에 따라 확정하고 ACTIVE_TASKS 실행 색인을 회차별로 정리.
- 변경: 검토 문서 §8 결정란 7건 확정. TODO56-8→D 정정→직렬화 하네스→PU001 정적 추적→메모리 큐→백그라운드 순서 승인. D 정정은 증거 확인 후 원본 별도 작업. R1은 로컬 서버+원격 개발 DB+Windows WPF+로컬 관리자 웹 통합 검증(메모리 큐 구현·단위 검증 이후), 원격 서버 배포와 구별. 보안팀 소프트웨어 매니저 배포는 미확정. 최초 사용자 실행 시 HKCU 1회 자동 시작 등록·사용자 해제 존중 확정. 상시 실행 모델로 일반 사용자 `--exit` 및 `--tray` 종료 메뉴 신규 개발은 C로 제외하되 선택적 `--tray` 상태·진단 및 OS/운영 종료 대응은 유지. ACTIVE_TASKS A를 착수 가능 / R1~R4 / 외부 입력 대기 / 기존 출처 색인으로 재편.
- 파일: docs/reviews/20261103_활성작업_A실행판단_검토.md, docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증 범위: 문서 정리만 수행. 원본 TODO 체크·정책 원문·코드·테스트·실DB·폐쇄망 실조작 미변경·미실행. 운영 배포 방식 미확정 유지.

## 2026-11-03-11 — 활성 작업 A(진행·검증) 실행 판단 검토 문서

- 이유: ACTIVE_TASKS A 항목이 구현 대기·실환경 검증·과거 UI TODO 잔여·외부 입력 대기를 섞어 담고 있어 실제로 지금 할 수 있는 일과 순서를 판단하기 어려움. 실행 전에 실제 잔여만 추리고 환경별로 묶기 위함.
- 변경: `docs/reviews/20261103_활성작업_A실행판단_검토.md` 추가 — 전제 사실(원격 개발 서버 배포 기록 없음, 로컬 관리자 웹 실화면 가능, 실SSO는 폐쇄망 전용, 결과 큐 메모리 전용 미구현), 지금 착수 가능 6건 순위(TODO56 56-8 검사, D 정정, pickPopupFields 직렬화 하네스, PU001 정적 추적, 결과 큐 메모리 전용 전환, `--tray` 1단계), 실행 회차 R1(로컬 서버+원격 개발 DB+WPF+관리자 웹)·R2(폐쇄망 실연계)·R3(장비·DPI·Horizon)·R4(폐쇄망 반입·FRONT)와 체크리스트, 외부 입력 대기 9건(역할별), 내부 설계 결정 4건(원격 서버 배포, 자동 시작 등록 시점, 트레이 없는 종료 수단, 관리자 웹 실조작 지시), D 추가 정정 후보, 결정란 7개. `docs/README.md` reviews 목록 연결.
- 결과 요약: 새 코드 작업은 결과 큐 메모리 전용·백그라운드/`--tray`·56-8 검사 3건뿐. 과거 UI TODO 19개 미체크 93건 중 코드 작업 0, 로컬 실화면 30·원격 13·폐쇄망 12·DPI 9·외부 3·대체 6·사실상 완료 18·판단 불가 2.
- 주요 파일: docs/reviews/20261103_활성작업_A실행판단_검토.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 현재 main 코드(`PopupResultQueue.cs`·`App.xaml.cs`·`LaunchArguments.cs`·`WindowsStartupService.cs` 등)·추적 테스트·CHANGELOG·원본 TODO 정적 대조, 문서 내 상대 링크 확인. 테스트 재실행·실화면·원격·폐쇄망 실행 없음. 원본 TODO·ACTIVE_TASKS·코드 변경 없음.
- 상태: 검토 대기(결정 후 반영). 커밋·원격 반영.

## 2026-11-03-10 — D 상태 대조 결정 반영(원본 TODO 체크·머리말 정정, RichTextTests 경로 수정)

- 이유: 2026-11-03-09 D 상태 대조 검토의 결정란 6개를 모두 제안대로 확정. 원본 TODO의 미체크·머리말이 후속 구현·결정과 어긋나 진행 상황을 왜곡하던 것을 정정.
- 변경:
  - 원본 TODO 7개 정정(항목 문구는 유지하고 체크와 끝 표기만 추가): TODO56 체크 0/60 → 57/60(실화면 잔여 9는 `— 실화면 잔여(2026-11-03 대조)` 표기, Front 인계 3·별도 버전 1·단계 비교 1은 `— 대체:` 표기, 56-8 동일 문구·다른 optionId는 미구현으로 남김), TODO52 머리말(52-1·2·4·5 구현, 52-3·6~8 계약·인계 대기), TODO57·58 머리말·등록 당시 문구 표시·검증절 4건 체크+실화면 잔여(58은 TODO68 하한 연결), CKEditor5 통합 미체크 29 → 0(잔여는 항목 끝 표기, Markdown 항목은 대체), 폐쇄망 FRONT 체크리스트(체크 10, pnpm store 항목 대체, 폐쇄망 보고 기준 4 표기, 폐쇄망 확인은 A 표기), 반입 당일 이슈(상태표 pnpm·배경 행 정정, @local 링크 행 추가, lockfile 절차 대체).
  - `docs/policies/ACTIVE_TASKS.md`: A에 TODO56 56-8 구현 대기와 「폐쇄망 FRONT 반영 확인」 묶음 추가, D·날짜형 행에 정리 완료 표기(TODO54·59·60은 미대조).
  - `scripts/RichTextTests/Program.cs`: 서식 글꼴 대조용 웹 파일 경로를 `features/RgstPop` → `features/PopupcommonComponent`로 수정(TODO69 이동 반영).
  - `popup-frameWork/README.md` 설문 디자인 설명: V2 설명에 섞인 V1 문구(옅은 회색 배경·문항 카드·항상 보이는 체크·SemiBold 선택)와 안내 위치(문항 아래 → 제목 끝)를 V2 기준으로 정리.
  - 검토 문서 결정란 체크, Trello TODO56 카드에 정리 내용 댓글 추가 후 "완료(검증완료)" → "검증대기" 이동.
- 주요 파일: docs/design/56_SURVEY_QUIZ_선택상태_응답안내_UX_TODO.md, 52_*·57_*·58_* TODO, docs/design/20261029_CKEditor5_전체통합_TODO.md, 20261030_폐쇄망_FRONT_단계별_반영_체크리스트.md, 20261030_폐쇄망_FRONT_반입_당일_이슈_정리.md, docs/policies/ACTIVE_TASKS.md, docs/reviews/20261103_활성작업_D상태대조_검토.md, scripts/RichTextTests/Program.cs, popup-frameWork/README.md, version-history/CHANGELOG.md.
- 검증: `dotnet run --project scripts/RichTextTests` 113건 통과(경로 수정 후). 원본 TODO 정정 후 미체크 수 TODO56 3·TODO52 4·TODO57 2·TODO58 4·CKEditor 0·체크리스트 21·당일 이슈 5로 대조표와 일치. 실화면·폐쇄망 확인은 하지 않음. TODO56 56-8 샘플·검사 추가는 A로만 등록(미착수).
- 상태: 커밋·원격 반영.

## 2026-11-03-09 — 활성 작업 D(원문 상태) 대조 검토 문서

- 이유: ACTIVE_TASKS D 분류(TODO56·52·57·58, 날짜형 CKEditor5 통합·폐쇄망 FRONT 체크리스트·반입 당일 이슈)의 미체크·머리말이 후속 구현·결정과 어긋나 진행 상황을 왜곡함. 원본을 고치기 전에 항목별 판정과 정리안을 확정하기 위함.
- 변경: `docs/reviews/20261103_활성작업_D상태대조_검토.md` 추가 — 판정 기준, 문서별 요약, 미체크 140건 항목별 판정·근거·제안(체크/체크+잔여/유지/대체), 머리말 제안 문구, 별도 문제(scripts/RichTextTests 웹 경로 오류, popup-frameWork/README.md 873행 V1 문구 혼재, Trello TODO56 카드 상태 불일치, 게시판/자료실 구분), 결정란 6개. `docs/README.md` reviews 목록에 연결.
- 결과 요약: 미구현은 TODO56 56-8(동일 문구·다른 optionId 사례) 1건. TODO56은 0/60 체크였으나 체크 제안 43·체크+실화면 잔여 9. TODO52 미체크 4건은 계약·인계 대기, 머리말의 52-1 대기 표기는 정정 대상. TODO57·58 미체크는 마지막 검증절의 실화면·통합 잔여. CKEditor 29건 중 20건 구현 완료 근거. 폐쇄망 체크리스트·당일 이슈의 pnpm store 항목 6건은 2026-11-02 폴더 복사 결정으로 대체.
- 주요 파일: docs/reviews/20261103_활성작업_D상태대조_검토.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 현재 main 코드·추적 테스트(scripts/PopupWindowTests, verify-*.cjs)·CHANGELOG·원본 TODO 정적 대조. 테스트 재실행·빌드·실화면·폐쇄망 확인은 하지 않음. 원본 TODO·ACTIVE_TASKS·정책·코드·Trello 변경 없음.
- 상태: 검토 대기(결정 후 원본 정정은 별도 커밋). 커밋·원격 반영.

## 2026-11-03-08 — 활성 작업 검토 5개 결정 확정 및 반영

- 이유: docs/reviews/20261103_활성작업_폐기대체_정리_검토.md §3-1~5의 사용자 결정(모두 권장안 동의, 3111은 백엔드 전달용 샘플이므로 우리 쪽 폐기)을 ACTIVE_TASKS에 반영.
- 변경: ACTIVE_TASKS C에 3111 백엔드 전달용 샘플의 우리 쪽 활성 범위 제외, 이미 폐기된 MSI offline-export, pnpm store 오프라인 설치 경로의 node_modules 복사 방식 대체를 추가. A에 WPF 백그라운드 기본 실행/자동 시작/--tray 구현 대기와 폴더 복사 실검증을 추가. 2026-10-29~11-02 날짜형 TODO를 A/B/D 및 완료 기록으로 구분하고 PU001 Q3 미확정 정의를 B에 연결. 검토 문서 §3 결정란 5개 모두 체크.
- 주요 파일: docs/policies/ACTIVE_TASKS.md, docs/reviews/20261103_활성작업_폐기대체_정리_검토.md, version-history/CHANGELOG.md.
- 범위: 원본 TODO·POLICY/POL-*·API 계약·WPF/서버/관리자 코드 변경 없음. 실제 빌드·실기기·폐쇄망 검증 미실행; 문서 분류 확정과 구현 완료는 구분.
- 상태: §3 사용자 결정 5건 반영 완료. D 원문 상태 대조·A 실환경 판정·B 잔여 정책 결정은 후속.

## 2026-11-03-07 — 활성 작업 폐기·대체 정리 검토 문서

- 이유: 2026-11-03-06 ACTIVE_TASKS 보완 내용과 추가로 판단이 필요한 항목을 한 문서로 모아 검토 후 결정할 수 있게 하기 위함.
- 변경: `docs/reviews/20261103_활성작업_폐기대체_정리_검토.md` 추가 — 확인 방법, 반영 완료 항목(기존 C 유지·새 C 이동·B/A/D 조정), 판단 필요 항목 결정란(3111 가이드 요청 userId — 저장소 3111·3117 샘플과 WPF API는 인증 사번 사용 확인, MSI offline-export 원문 폐기 미체크 12, 폐쇄망 pnpm store 설치 경로 vs 2026-11-02 폴더 복사 전용 결정, 2026-10-28 백그라운드 실행·--tray A 추가, ACTIVE_TASKS 미등재 날짜형 TODO 10건 권장 분류), 다음 단계. `docs/README.md` reviews 목록에 연결.
- 주요 파일: docs/reviews/20261103_활성작업_폐기대체_정리_검토.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 원본 TODO 머리말·미체크 줄과 서버 Controller 사용자 식별 코드를 정적으로 대조, 문서 내 상대 링크 대상 존재 확인. ACTIVE_TASKS·원본 TODO·정책·코드는 이번에 변경하지 않음.
- 상태: 검토 대기(결정 후 ACTIVE_TASKS 반영). 커밋·원격 반영.

## 2026-11-03-06 — ACTIVE_TASKS 폐기·대체(C) 항목 보완

- 이유: 2026-11-03-05 재분류는 TODO71 전수조사(2026-10-22 기준)를 근거로 해 이후 날짜형 TODO의 결정(2026-10-28 결과 큐 메모리 전용, 2026-10-28 3117 사번 조회 최소 구성, 2026-10-29 등록 시 공통 검증·기본값)으로 덮인 항목이 A·B에 남아 있었음. 활성 작업 정리 전에 실행 대상에서 빠져야 할 항목을 먼저 확정.
- 변경(`docs/policies/ACTIVE_TASKS.md`만):
  - C 추가: 결과 큐 디스크 보존 관련 항목(TODO35 §4 디스크 영속 여부, 45-4·53-17 디스크 보존·폐기, 53-9·45-6 앱 재시작 큐 복원·파일 삭제, 손상 백업·파일 저장 실패), TODO29 목록 API 회귀 검증, 삭제된 TODO40~42 제안(B에서 이동), 2026-10-27 3117 조회 시 기본값 보정·Config·popupId 직접 조회.
  - B: 결과 큐 행에서 보존 매체를 결정 완료(메모리 전용)로 정리하고 순차/일괄·결과 우선·400 격리·INTERNAL_ERROR 제한·본문 비교만 남김. 상시 재노출 행 삭제.
  - A: 결과 큐 메모리 전용 전환을 구현 대기 항목으로 추가(코드에는 pending-results.json 처리가 아직 남음), 53-8~9 행에서 재시작 복원 제외 표시.
  - D 추가: TODO62 배포 산출물 재생성(CONFLICTS C10 해소), TODO30·31·34 실화면 회귀의 TODO53-11~12 통합, TODO57 검증 4건 코드 검증 완료(2026-11-03-03)·실화면만 잔여, 2026-10-27 3111 가이드의 요청 userId 항목 확인 필요.
- 주요 파일: docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증: 각 항목을 원본 TODO 미체크 줄·대체 결정 문서·`PopupResultQueue.cs` 파일 경로 사용과 정적으로 대조. 추가한 상대 링크 대상 파일 존재 확인. 원본 TODO 체크박스·정책·코드는 변경하지 않음.
- 상태: 커밋·원격 반영.

## 2026-11-03-05 — ACTIVE_TASKS 미완료 항목 성격별 재분류

- 이유: 과거 TODO 원문 미체크 수가 실제 진행 작업·정책 미결·폐기 이력·상태 불일치와 혼재되어 활성 진행 현황을 왜곡.
- 변경: docs/policies/ACTIVE_TASKS.md를 A 진행·검증 판단, B 정책 정의 필요, C 폐기·후속 대체, D 원문 상태 정리로 재구성. TODO17·26·40~42 및 후속 대체 이력을 활성 실행과 분리하고 TODO56 체크 0/60과 구현 기록 충돌, TODO52 후속 구현, TODO45·47·50-D5의 미결 정책을 구분. 원본 체크 수는 TODO71 INVENTORY/inventory.json으로 연결. 최근 결과 큐 메모리 전용 전환 작업과 과거 디스크 큐 임시 정책의 대조 필요성 명시.
- 주요 파일: docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증: GitHub의 기존 활성 색인·TODO45·47·50·52·53·56·TODO71 원본 매핑 및 충돌표를 정적으로 대조. 원본 TODO·정책·API·소스는 변경하지 않음. 최신 실환경 실행/검증은 미수행.
- 상태: 활성 색인 재분류 완료. 세부 체크박스/코드 현행 상태의 재판정 및 정책 결정은 후속 작업.

## 2026-11-03-04 — 기존 16개 정책 단일 조회 파일 추가

- 이유: 정책별 개별 파일을 유지하면서 전체 정책을 한 문서에서 조회·검색할 수 있도록 통합본이 필요.
- 변경: `docs/policies/POLICY.md` 신규 작성. 기존 POL-01~POL-16의 정책 항목·원본 TODO·구현/계약 근거·검증 상태를 순서대로 포함하고 목차·계약 우선순위·충돌표 참조를 추가. 원본 정책 16개·TODO·코드·인터페이스 계약은 변경하지 않음.
- 주요 파일: docs/policies/POLICY.md, version-history/CHANGELOG.md.
- 검증: GitHub 원본 정책 파일 16개를 조회해 순서대로 통합. 문서 작성 외 코드·실행·실환경 검증 미실행. 정책 변경 또는 추가 확정 없음.
- 상태: 단일 정책 통합본 등록 완료. 원본 파일 유지.

## 2026-11-03-03 — 로컬 BehaviorTests 현행 계약 반영(컴파일 오류 6건·실행 실패 51건 정리)

- 이유: 로컬 검증 하네스 `Popup.BehaviorTests`(Git 제외)가 TODO52-5·55·56·57·58·63·68과 2026-10-29 푸터 문구 변경 이후 갱신되지 않아 컴파일 오류 6건으로 실행되지 않았고, 컴파일을 고친 뒤에도 실패 48건·예외 3건(통과 1,627)이 남음. 앱 동작을 바꾸지 않고 테스트 기대값을 현행 계약에 맞춤.
- 변경(테스트만):
  - TODO57 완료 전 닫기 허용 폐기: `AllowCloseBeforeComplete` 사용 제거. VIDEO 외부 닫기 검사를 Overlay 기준으로 재작성 — Overlay 꺼짐은 시청 전에도 닫힘, 켜짐은 시청 전·후·재생 실패에도 취소, 푸터가 없어 나가는 수단이 없으면 허용, 앱 종료는 항상 닫힘. VIDEO+QUIZ 잠금 Alt+F4 검사도 Overlay 켜짐/꺼짐 둘 다 확인. 정리 단계는 Overlay를 풀거나 재생 실패로 표시한 뒤 닫음.
  - TODO58 IMAGE 공통 크기: `ResolveDisplaySize` → `ResolveContentArea`(두 축 = 그대로, 한 축·미지정 + 비율 고정 = 원본 비율), FIT_TO_IMAGE 9999×300 기대 높이 300, Factory는 최상위 크기 우선·content 크기는 최상위가 없을 때만 읽음, Demo 옵션 편집기의 IMAGE 크기 입력을 최상위 width/height로 변경(ORIGINAL도 같은 한 쌍, keepAspectRatio 제거).
  - TODO68 최종 창 하한 300×300: 여백 계산 검사를 하한보다 큰 200×300 영역(창 306×398)으로 변경.
  - TODO55·56 설문 디자인 버전: 기존 스타일 검사 5개(카드·선택 행·체크 Path·hover·포커스·TextArea)는 V1 디자인 회귀 검사로 `SurveyDesign.Current = "V1"`에서 실행하고 복원. 기본 V2 검사(`CheckSurveyDesignV2`) 추가 — 문항 아래 구분선·반경 0·마지막 문항 구분선 없음, 선택 강조 #171717, 선택 시 링·체크 표시.
  - TODO52-5 QUIZ 복수 선택 한도: 정답 수(2개) 초과 행은 비활성·미선택, 수집 답안 {2201, 2202}.
  - TODO63 들여쓰기 단계 제한 없음: 표시 방어 기대값 indent 11 → 440, Demo 편집기 indent 12 허용·6 거절 기대 삭제.
  - 문구·경로·데이터: 기본 푸터 버튼 "확인", 진행 문구 "필수 응답 2/2 완료", 조회 로그 `[조회] (TEXT) → …`, 웹 서식 정의 경로 `features/PopupcommonComponent/popupRichText.ts`, Demo SURVEY 후보에서 `DEMO-SURVEY-PLAIN` 제외.
  - 실패 메시지에 실제 값을 함께 출력하도록 일부 보강.
- 주요 파일: popup-frameWork/Popup.BehaviorTests/Program.cs(Git 제외 — 커밋 대상 아님).
- 검증: BehaviorTests 빌드 경고·오류 0, 전체 실행(첫 실패에서 멈추는 원래 방식) 1,711건 통과·exit 0. 테스트 산출 PNG(`.offline-verify/demo-window`)는 Git 제외 경로. 앱 코드 변경 없음.
- 상태: 로컬 파일만 변경(커밋 없음). 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-03-01 — DTIY3117 저장 JSON 유형별·옵션별 가짓수 산정·샘플과 Demo JSON Validator 팝업 띄우기

- 이유: 3117 저장 JSON의 옵션 조합 범위를 수치로 정리하고, 유형·옵션 값마다 실제 저장 형태 샘플을 Demo JSON Validator(3117 모드)에서 검증하고 실제 팝업으로 확인할 수 있게 하기 위함. 기존 "팝업 미리보기"는 준비 중(비활성) 상태였음.
- 변경:
  - `DemoJsonSamples3117` 추가: 유형별 옵션 영역(공통 11·유형 고유) 정의, 이론 가짓수(영역 값 수의 곱, 숫자 옵션은 기본/지정 대표값 2개, 의존 값은 한 영역으로 묶음), 샘플 생성(유형별 기본 1건 + 옵션 값 하나씩만 바꾼 건 219건, 규칙 위반 13건), 미리보기 DTO 변환(deliveryId 미리보기 값, LOCAL_DEMO_IMAGE·VIDEO 토큰 → Demo 내장 미디어 경로).
  - 가짓수: TEXT 165,888 · IMAGE 414,720 · VIDEO 10,616,832 · SURVEY 228,096 · QUIZ 497,664 · VIDEO_QUIZ 254,803,968, 합계 266,727,168. 문항은 1개 기준 유효 조합(SURVEY 22, QUIZ 24).
  - JSON Validator: "3117 옵션 샘플" 창 추가(유형·규칙 위반 필터, 가짓수·산식 표시, JSON 보기·복사, 입력창 적용 시 3117 모드 전환, 검증 후 팝업 띄우기·더블클릭). "팝업 미리보기(준비 중)"를 "팝업 띄우기"로 활성화 — ERROR가 없을 때만 정규화 JSON을 PopupFactory·PopupManager로 표시하고 결과 훅을 연결하지 않아 결과 저장·전송·Demo 서버 상태 변경 없음.
  - `Popup.csproj`에 `InternalsVisibleTo Popup.BehaviorTests` 추가(로컬 BehaviorTests에서 Demo internal 형식 검증), ALL_SPEC 5장 실행 행에 샘플 창·팝업 띄우기 반영(MINIMAL은 Demo 도구라 변경 없음), 산정 문서 추가.
- 주요 파일: popup-frameWork/Popup/DemoJsonSamples3117.cs, popup-frameWork/Popup/DemoWindow.JsonValidator.cs, popup-frameWork/Popup/Popup.csproj, docs/interfaces/examples/DTIY3117-option-samples.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md.
- 검증: Popup 빌드 경고·오류 0. 로컬 BehaviorTests(Git 제외)에 `CheckJsonSamples3117` 추가 — 프로젝트 전체는 기존 오류 6건(`AllowCloseBeforeComplete`·`ResolveDisplaySize` 참조, 이번 변경과 무관)으로 컴파일되지 않아 같은 검사 메서드를 별도 하네스(빌드된 popupSample.dll 참조)로 실행해 685건 통과: 유형별 가짓수·샘플 수, ID 중복 없음, 정상 219건 3117 모드 ERROR 0·계약 외 키 경고 0·미리보기 DTO → PopupFactory 생성 성공, 규칙 위반 13건 모두 ERROR. 실제 창 표시(실화면) 확인은 미실행.
- 상태: 커밋·원격 반영.

## 2026-11-02-03 — CommonCKEditor를 폐쇄망과 같은 폴더 구조로 이동

- 이유: 폐쇄망 front_end에는 이전 판 공용 편집기 `components/CommonCKEditor/CommonCKEditor.tsx`(ckeditor5 직접 import, 같은 Props·`requestFocusToEditor`)와 보기 전용 `CommonCKEditorView.tsx`가 폴더로 있고, 반입본은 `components/CommonCKEditor.tsx`(최상위 파일)로 들어가 같은 편집기가 두 벌 생김. 폴더판을 반입본으로 대체하고 이후 반입에서 최상위 파일이 다시 생기지 않도록 저장소 경로를 폐쇄망 구조에 맞춤.
- 변경: `components/CommonCKEditor.tsx` → `components/CommonCKEditor/CommonCKEditor.tsx`(git mv, 내용 변경 없음 — import가 모두 `@/` 절대 경로라 이동 영향 없음). `BbsCKEditor.tsx` import를 `@/components/CommonCKEditor/CommonCKEditor`로 변경. 폴더에 `index.ts`는 두지 않음(폐쇄망 폴더 구조와 동일, `CommonCKEditorView.tsx`는 폐쇄망 자체 파일로 저장소에 넣지 않음). 하네스 별칭과 현행 경로를 적은 문서 4곳 갱신(과거 조사 기록의 파일명은 유지).
- 주요 파일: zero-rule-web/main/src/components/CommonCKEditor/CommonCKEditor.tsx, zero-rule-web/main/src/components/BbsCKEditor.tsx, scripts/verify-bbs-ckeditor-source.cjs, scripts/offline-npm/README-NPM.md, docs/design/20261029_CKEditor5_전체통합_TODO.md, docs/design/20261030_폐쇄망_FRONT_단계별_반영_체크리스트.md, docs/design/20261030_폐쇄망_pnpm_workspace_lockfile_불일치_해결_TODO.md.
- 검증: main `tsc --noEmit` 오류 0, eslint(BbsCKEditor·CommonCKEditor) 오류 0, `scripts/verify-bbs-ckeditor-source.cjs` 5건 통과. 로컬 관리자 웹 실화면 확인 미실행. 폐쇄망 반영 미실행 — 폐쇄망은 폴더판 `CommonCKEditor.tsx`를 이 파일로 교체하고 최상위 `CommonCKEditor.tsx`를 지우며 `CommonCKEditorView.tsx`는 유지(다음 반입본에서는 최상위 파일이 D로 집계됨).
- 상태: 커밋·원격 반영.
## 2026-11-02 — PU001P01~P06 요구사항 정의·정합성 검토 TODO

- 사용자 승인 Q1~Q7 기반으로 WPF proto 기존 구현 정적 대조. VIDEO 완료/QUIZ 채점/SURVEY 필수/VIDEO+QUIZ 잠금/ShowLater는 현행 재사용, QUIZ 참여형·만점형/푸터 배치·문구/실화면 검증은 부분 일치·후속 TODO.
- 파일: `docs/design/20261102_PU001P01-P06_요구사항정의_정합성검토_TODO.md`, `docs/README.md`, `version-history/CHANGELOG.md`.
- 상태: 정의·정적 검토 단계. **WPF·WEB·SERVER 코드 변경 없음, 신규 빌드·테스트 미실행.**

## 2026-11-02 — 기획서 PU001P01~P06의 proto 구현 대조·확인 요청

- TEXT·IMAGE·VIDEO·QUIZ·SURVEY·VIDEO+QUIZ의 기존 WPF 재사용 지점을 정적 검토, 완료 조건/제출 UX 충돌 및 승인 필요 항목 Q1~Q7 기록.
- 파일: `docs/design/20261102_기획서_PU001P01-P06_proto_반영_확인요청.md`, `docs/README.md`, `version-history/CHANGELOG.md`.
- 검증: 정적 코드·정책 문서 대조. **기획 미확정으로 동작 코드 변경 없음, 실기기 테스트 미실행.**

## 2026-11-02-02 — 20261102 폐쇄망 반입본 생성(Next.js 15.5.21 통일 포함)

- 최종본(재생성): 폐쇄망에 next·`@next/swc-*` 15.5.21이 이미 설치돼 있고 pnpm store 설치 방식을 쓰지 않으므로, next 제외 묶음(CKEditor만, 2026-11-02-01 후속 보완)과 store 제외(폴더 복사용만)로 같은 날짜 재생성(-Force, `-PreviousExport 20261030 -PreviousCommit 3429f01`). 변경 요약에서 next 반입·교체 안내를 빼고 "next 패키지는 반입하지 않음, 선언만 맞춤, main·sub 안 next 사본 잔존 여부·기동 화면 버전 확인"과 "store 미포함(폴더 복사 전용)"으로 수정.
  - 결과: 서버·웹·WPF 수 동일, 문서 166, 5-npm-ckeditor 5 파일(node_modules-ckeditor.tgz·NODE-MODULES.txt·copy-node-modules.cjs·PACKAGES.txt·README-NPM.md, 패키지 177개). 푸시 전 원격 문서 커밋(기획서 PU001P01~P06 대조 확인항목)과 rebase돼 소스 커밋이 바뀌어 HEAD 8986689 기준으로 다시 생성. TGZ 30,905,429바이트, SHA256 `e5d3d3ee60b65d98b5e473a45c7c190d97c25458dc1bf9ab5ed9ea0e064d825c`(1차본 `1835bcd9…`, 중간본 `fee02bbb…`·`314a6792…`(cd54cf4)는 대체).
  - 검증: TAR 5개 파일 수 대조, TGZ를 풀어 안 TAR 5개·cleanup-after-import.ps1·CKEDITOR-KEEP.txt SHA256 7건 통과. 5-npm-ckeditor.tar에 store·pnpm 설치 파일 없음, README-IMPORT에 store 설치 절차 없음. 2-zero-rule-web sub/eslint-config `next` 15.5.21. TGZ에서 꺼낸 copy-node-modules.cjs 미리보기를 가상 front_end에 실행 — next·@next/* 이동 없음, CKEditor 이동 62·복사 62·재사용 110. 폐쇄망 반영은 미실행.
- 이유: main·sub Next.js 15.5.21 통일(2026-11-02-01)과 20261030 반입본(3429f01) 이후의 관리자 웹 수정(next.config transpilePackages·@mui/material-nextjs, tsconfig 상대 경로 extends·css.d.ts)을 폐쇄망에 반입.
- 변경: `node scripts/prepare-offline-npm.cjs`로 npm 묶음(CKEditor + next 15.5.21) 재생성 후 `scripts/export-offline-package.ps1 -NpmBundleDir .offline-cache\npm-ckeditor\bundle -NotesFile <변경 요약>`로 offline-export/20261102 생성. 변경 요약에 Next 통일(세 package.json 동시 반영, copy-node-modules.cjs로 next 교체, SWC Windows·Linux 동봉, 기동 화면 버전 확인), next.config 두 항목(data-emotion 키 확인, NotReady.tsx 동시 반영), tsconfig·css.d.ts(폐쇄망 수동 적용분과 동일), 메뉴 아이콘 7개 재확인, 적용 순서 기재. Git 설치 파일 미동봉.
- 주요 파일: offline-export/20261102(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 151·M 10·D 0, 웹 A 49·M 24·D 5(baseline 누적), WPF 소스 95, 문서 165, 5-npm-ckeditor 10 파일(패키지 256개), CKEDITOR-KEEP 62. 소스 커밋 4924027, 직전 반입본 20261030(3429f01). TGZ 392,919,990바이트, SHA256 `1835bcd96111ae5fe126e0c27e61f035db1687c8277f94871aff469f168023da`.
- 검증: TAR 5개 파일 수 대조 통과, TGZ 체크섬 일치, TGZ를 풀어 안 TAR 5개·cleanup-after-import.ps1·CKEDITOR-KEEP.txt SHA256 대조 통과. 2-zero-rule-web의 세 package.json이 15.5.21, lockfile 15.5.21 반영, 5-npm-ckeditor의 copy-node-modules.cjs가 저장소 최신본과 동일. 묶음 동작은 2026-11-02-01의 폐쇄망 재현 검증으로 갈음. WPF 소스 변경 없어 빌드 확인 생략. 폐쇄망 반영은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-11-02-01 — main·sub Next.js 15.5.21 통일 및 폐쇄망 node_modules 교체 반입 도구 보완

- 이유: 폐쇄망 `sub/eslint-config`만 `next: 15.5.21`·`@next/eslint-plugin-next: ^15.5.21`이고 main은 `^15.5.18`이라 반입 lockfile(15.5.18)과 선언이 어긋남(`ERR_PNPM_OUTDATED_LOCKFILE` 사례). 저장소·이전 반입본에는 15.5.21 이력이 없어 폐쇄망 자체 수정으로 판단했고, main·sub를 15.5.21로 통일하기로 결정. 폐쇄망은 pnpm 설치 없이 node_modules 폴더를 복사해 쓰므로 next 15.5.21 실물과 교체 수단을 반입본에 넣어야 함.
- 변경:
  - `main/package.json`: `next`·`@next/eslint-plugin-next` `^15.5.18` → `^15.5.21`. `sub/eslint-config/package.json`: `next` `15.5.18` → `15.5.21`, `@next/eslint-plugin-next` → `^15.5.21`. `sub/ui/package.json`: devDependencies `next` → `^15.5.21`, dependencies `@next/eslint-plugin-next` → `15.5.21`. pnpm 9.15.2로 lockfile 갱신 — next·@next/env·@next/eslint-plugin-next·@next/swc-*(8종) 15.5.21과 @mui/material-nextjs snapshot의 next 참조만 바뀜(57줄 교체). 15.5.18 → 15.5.21 사이 next 의존성 변화는 @next/env·@next/swc-* 버전뿐.
  - `scripts/prepare-offline-npm.cjs`: 묶음 대상에 `next`·`@next/eslint-plugin-next` 추가. 플랫폼별 패키지는 Windows x64·Linux x64(glibc)만 받음(묶음 package.json `pnpm.supportedArchitectures`, lockfile os·cpu·libc 조건으로 대조용 tarball도 같은 범위만). 오프라인 설치 검사를 네 패키지 버전과 SWC win32·linux 존재 확인으로 확장(peer 접미사 제거 후 비교).
  - `scripts/prepare-offline-node-modules.cjs`: 로그를 묶음 대상 전체로 일반화, Windows 설치에서 걸러지지 않는 musl 전용 바이너리 제외.
  - `scripts/offline-npm/copy-node-modules.cjs`: Next.js 교체 추가 — 루트·main·sub/* node_modules의 `next`, `@next/swc-*`, 묶음에 있는 `@next/*`(env·eslint-plugin-next)를 백업으로 옮기고 루트에 묶음 버전 하나만 배치(묶음에 없는 다른 @next/*는 유지). 미리보기에 묶음 버전, 반영 후 루트·main·sub/*별 next 탐색 버전 출력. 파일 이름(`node_modules-ckeditor.tgz`, `5-npm-ckeditor`)은 호환을 위해 유지.
  - `scripts/offline-npm/README-NPM.md`, `scripts/export-offline-package.ps1`(README-IMPORT 5-npm 행·폴더 복사 안내), lockfile 불일치 TODO 문서 2단계 eslint-config 항목에 확인 결과·결정 기록.
- 주요 파일: zero-rule-web/main/package.json, zero-rule-web/sub/eslint-config/package.json, zero-rule-web/sub/ui/package.json, zero-rule-web/pnpm-lock.yaml, scripts/prepare-offline-npm.cjs, scripts/prepare-offline-node-modules.cjs, scripts/offline-npm/copy-node-modules.cjs, scripts/offline-npm/README-NPM.md, scripts/export-offline-package.ps1, docs/design/20261030_폐쇄망_pnpm_workspace_lockfile_불일치_해결_TODO.md, version-history/CHANGELOG.md.
- 검증:
  - 로컬: next 실물 1벌(node_modules/next 15.5.21)을 main·sub/eslint-config가 함께 해석. tsc main 0, sub/ui·util·validators 0, sub/domain 7(기존과 동일). eslint(main src·pages) 오류 0(경고 83). `next build`(webpack) 성공(33페이지). `next dev --turbopack` 기동 화면 `Next.js 15.5.21`, `/login/`·`/` 200.
  - 묶음: `prepare-offline-npm.cjs` 실행 — 패키지 256개(다른 플랫폼 제외 24개), tarball 무결성 = lockfile integrity, 묶음 store만으로 오프라인 설치 성공(ckeditor5 49.0.1, React 래퍼 12.0.0, next 15.5.21, @next/eslint-plugin-next 15.5.21, SWC win32·linux). node_modules 트리 213위치(SWC win32-x64-msvc·linux-x64-gnu, sharp win32·linux), node_modules-ckeditor.tgz 157,235,238바이트, pnpm-store-v3.tgz 224,481,578바이트.
  - 폐쇄망 재현: HEAD(15.5.18) 소스·lockfile로 hoisted 설치한 front_end에 `sub/eslint-config/node_modules/next`(15.5.18)를 추가하고 새 package.json·lockfile을 덮은 뒤 `copy-node-modules.cjs` 미리보기·반영 — 이동 67(ckeditor 계열 + next·@next/env·@next/eslint-plugin-next·@next/swc-win32-x64-msvc·sub/eslint-config의 next), 루트·main·sub/* 8곳 모두 next 15.5.21(node_modules\next). 반영 상태에서 `next build` 성공(Next.js 15.5.21), `next dev --turbopack` `/login/`·`/` 200. `--rollback` 후 next 15.5.18·sub/eslint-config 안 next 원위치 확인. export 스크립트 PowerShell 구문 검사 통과.
  - 미실행: 폐쇄망 실제 반영, Linux에서 linux SWC로 실행 확인.
- 후속 보완(Next 제외·store 제외 반입): 폐쇄망 node_modules에 next 15.5.21과 `@next/swc-*` 15.5.21이 이미 설치된 것으로 확인돼 next 실물 반입이 불필요. 또 폐쇄망 front_end는 node_modules 폴더 복사 방식만 쓰고 pnpm store 설치 방식은 workspace 구조 변경이 필요해 보류 중이라 store 반입도 불필요.
  - `prepare-offline-npm.cjs`: next·`@next/eslint-plugin-next`는 `--include-next`일 때만 넣음(기본 CKEditor만). 출력 폴더 인자와 옵션 분리.
  - `export-offline-package.ps1`: `-IncludePnpmStore` 스위치 추가. 기본은 5-npm-ckeditor에 폴더 복사용 파일(node_modules-ckeditor.tgz·NODE-MODULES.txt·copy-node-modules.cjs·PACKAGES.txt·README-NPM.md)만 넣고 pnpm 설치용 파일(pnpm-store-v3.tgz·install-pnpm-store.ps1·package.json·pnpm-lock.yaml·collect-workspace-manifest.ps1)은 제외. README-IMPORT의 5-npm 행·적용 절차를 copy-node-modules.cjs 기준으로 바꾸고, 묶음 PACKAGES.txt에 `next@`가 있을 때만 Next.js 포함·교체 문구 표시.
  - `README-NPM.md`: 폴더 복사 방식 기준으로 제목·설명 변경, next 기본 미포함과 store 미포함(옵션일 때만 포함) 명시.
  - `copy-node-modules.cjs`의 Next 교체는 묶음에 next가 있을 때만 동작하므로 그대로 유지.
  - 검증: next 제외 묶음 재생성 — 패키지 177개, tarball 무결성 일치, 오프라인 설치 성공(ckeditor5 49.0.1, React 래퍼 12.0.0), node_modules 위치 174개(SWC 없음), node_modules-ckeditor.tgz 17,838,099바이트. export 스크립트 PowerShell 구문 검사 통과. 반입본 결과는 2026-11-02-02.
- 상태: 커밋·원격 반영.

## 2026-10-30-29 — tsconfig extends 상대 경로화·일반 CSS 타입 선언 추가

- 이유: 폐쇄망 FRONT 당일 이슈 중 `@repo/typescript-config/nextjs.json not found`와 CSS side-effect import `ts(2882)`를 폐쇄망에서 각각 상대 경로 extends, `main/src/css.d.ts`로 해결. 수동 node_modules 복사 환경에는 workspace 링크가 없어 패키지 이름 extends가 실패하므로 저장소도 같은 방식으로 맞춰 다음 반입 시 차이가 생기지 않게 함. TypeScript `extends`는 대체 경로를 지원하지 않아 기존 패키지 이름 방식과 병행 불가.
- 변경:
  - `main/tsconfig.json` → `../sub/typescript-config/nextjs.json`, `sub/domain`·`sub/util` → `../typescript-config/base.json`, `sub/ui`·`sub/validators` → `../typescript-config/react-library.json`(가리키는 파일은 기존과 동일).
  - `main/src/css.d.ts` 추가(`declare module '*.css';`). Next 기본 타입은 `*.module.css`만 제공, 저장소는 `.module.css` 미사용으로 충돌 없음.
  - 당일 이슈 문서의 두 항목 해결 상태·근거 갱신.
- 주요 파일: zero-rule-web/main/tsconfig.json, zero-rule-web/sub/{domain,ui,util,validators}/tsconfig.json, zero-rule-web/main/src/css.d.ts, docs/design/20261030_폐쇄망_FRONT_반입_당일_이슈_정리.md, version-history/CHANGELOG.md.
- 검증: tsc — main 0, sub/ui·util·validators 0, sub/domain 7(변경 전과 동일한 기존 오류). eslint(main src·pages) 오류 0. `next build`(webpack) 성공(33페이지). `next dev --turbopack` `/login/`·`/` 200, 빌드 오류 없음. 로컬 TS 5.7.3에서 `noUncheckedSideEffectImports`를 켜도 ts(2882) 미재현(폐쇄망 에디터 TS 버전 차이로 추정). 폐쇄망 반영은 이미 수동 적용분, 반입본 재생성은 미실행.
- 상태: 커밋·원격 반영.

## 2026-10-30-28 — Turbopack 개발 서버에서 MUI CssBaseline이 전역 CSS body를 덮어쓰는 문제 수정

- 이유: 폐쇄망 관리자 웹을 `next dev --turbopack`으로 실행하면 전역 CSS의 `body` 규칙이 MUI `CssBaseline` 규칙에 덮여 적용되지 않음. 로컬에서 재현해 보니 Turbopack SSR이 `@mui/material-nextjs/v15-pagesRouter`를 외부(CJS) 모듈로 불러오고 `@mui/material`·`@emotion/react`는 번들(ESM)해 emotion 인스턴스가 둘로 갈림. 그 결과 `AppCacheProvider`/`documentGetInitialProps`의 `mui` 캐시가 무시되고 MUI 스타일이 기본 `css` 캐시로 `<body>` 안에 인라인 출력돼 `<head>`의 전역 CSS 링크보다 뒤에 놓임(같은 명시도에서 뒤 규칙 우선). webpack(`next build`·`next dev`)은 영향 없음.
- 변경: `next.config.mjs`의 `transpilePackages`에 `@mui/material-nextjs` 추가해 Turbopack에서도 같은 emotion 인스턴스로 번들되게 함. 원인 주석 추가.
- 주요 파일: zero-rule-web/main/next.config.mjs, docs/design/20261030_폐쇄망_FRONT_반입_당일_이슈_정리.md(3-1 원인·수정·폐쇄망 확인 방법 추가), version-history/CHANGELOG.md.
- 검증: 임시 전역 CSS(`body { background-color }`)를 `_app.tsx`에 넣고 `next dev --turbopack`의 `/login/` SSR HTML 비교 — 수정 전 `data-emotion="css-global …"`(CssBaseline)이 `<body>` 안에 인라인, 서버 청크에 `[externals]/@mui/material-nextjs/v15-pagesRouter (cjs)` 확인. 수정 후 `data-emotion="mui-global …"`이 `<head>`의 `emotion-insertion-point` 바로 뒤, 전역 CSS 링크(`data-n-g`) 앞에 위치하고 `css` 키 스타일 0건. 임시 CSS·import는 제거. `next build`(webpack) 성공. 브라우저 실화면·폐쇄망 적용은 미실행.
- 상태: 커밋·원격 반영.

## 2026-10-30 — 폐쇄망 FRONT 당일 반입 이슈 문서화

- 내용: pnpm workspace/lockfile 오류, 수동 node_modules 구조, MUI Icon 및 Turbopack 적용, SVG default import 해결, CSS side-effect import 오류, CssBaseline/Emotion과 기존 body 배경 충돌, SSR useLayoutEffect 경고를 해결·미해결 상태로 구분해 문서화.
- 주요 파일: `docs/design/20261030_폐쇄망_FRONT_반입_당일_이슈_정리.md`, `docs/README.md`, `version-history/CHANGELOG.md`.
- 상태: **문서만 반영. 폐쇄망 소스 수정·패키지 설치·최종 빌드 검증 미수행.**

## 2026-10-30-27 — workspace 패키지 이름 자동 transpile(Turbopack SVG 로더는 원복)

- 이유: 폐쇄망 관리자 웹 Turbopack 개발 서버에서 `NotReady.tsx`의 `import imgUnderConstruction from '@public/images/under_construction1.svg'`가 `Export default doesn't exist in target module`로 실패(Turbopack SVG 규칙이 svgr 이름 내보내기만 제공). 폐쇄망 자체 코드에도 같은 형태가 있을 수 있어 사용처 수정 대신 로더에서 webpack과 같은 내보내기 제공 필요. 함께 sub의 `@repo/*` 패키지를 인식하지 못하는 현상 보고 — 반입한 next.config.mjs의 transpilePackages가 `@local/*` 고정이라 이름이 다른 환경에서 빠질 수 있음.
- 변경:
  - `zero-rule-web/main/turbopack-svg-loader.cjs` 추가: svg-url-loader(기본 encoding) → @svgr/webpack을 한 로더 안에서 차례로 호출하고 svgr가 원본을 다시 읽는 `this.fs.readFile`만 Node fs로 제공. 결과는 운영 webpack 규칙(`['@svgr/webpack', 'svg-url-loader?noquotes']`)과 같이 `default` = data URI, `ReactComponent` = 컴포넌트.
  - `next.config.mjs`: `turbopack.rules['*.svg']`를 위 로더로 교체. `transpilePackages`에 `../sub/*/package.json`의 name을 자동 추가(eslint-config·typescript-config 제외, 기존 `@local/*` 4개 유지).
  - FRONT 단계별 반영 체크리스트에 로더·자동 transpile·폐쇄망 next.config 병합 주의 추가.
- 주요 파일: zero-rule-web/main/turbopack-svg-loader.cjs, zero-rule-web/main/next.config.mjs, docs/design/20261030_폐쇄망_FRONT_단계별_반영_체크리스트.md, version-history/CHANGELOG.md.
- 검증: NotReady.tsx를 기준 커밋(f66e8ed)의 SVG default import로 임시 복원하고 `next dev --turbopack` 실행 — `/` 200, 빌드 오류 없음, 컴파일 결과 SVG 모듈이 `ReactComponent`·`default`(data:image/svg+xml) 둘 다 내보냄. 복원 후 원래 파일로 되돌림. 가상 sub(`@repo/ui`·`@repo/util`·`@repo/eslint-config`·`@repo/typescript-config`)로 설정을 불러와 transpilePackages에 `@repo/ui`·`@repo/util`만 추가됨을 확인. `next build`(webpack) 성공(33페이지). 폐쇄망의 `@repo` 해석 실패 원인(이름 차이 외 node_modules 미연결·별도 alias 여부)은 오류 화면·설정 파일 미확인. 폐쇄망 적용·반입본 재생성은 미실행.
- 후속 정정(SVG 로더 원복): SVG 오류는 폐쇄망에서 반입본의 `NotReady.tsx` 수정본(public 경로 문자열)을 반영하지 않은 것이 원인으로 확인돼 `turbopack-svg-loader.cjs`를 삭제하고 `turbopack.rules['*.svg']`를 이전 svgr 이름 내보내기로 되돌림. `transpilePackages` 자동 추가(`@repo/*`)만 유지. 체크리스트에서 로더 항목을 빼고 `NotReady.tsx` 동시 반영 필수·폐쇄망 자체 SVG default import는 public 경로로 바꾸도록 명시. 검증: next.config.mjs가 867d69a 이전 대비 transpilePackages 자동 추가만 다름(git diff), 설정 로딩 시 Turbopack 규칙·transpilePackages 확인, `next dev --turbopack` `/` 200, `next build` 성공.
- 상태: 커밋·원격 반영. 폐쇄망 `@repo` 오류 내용 확인 대기.

## 2026-10-30-26 — 폐쇄망 CKEditor node_modules 폴더 복사 반입 도구

- 이유: 폐쇄망 front_end는 pnpm store·pnpm install을 쓰지 않고 node_modules에 패키지 폴더를 직접 복사해 사용(ckeditor5 44.3.0, @ckeditor/ckeditor5-react 5.1.0, 링크 없음)하는 것으로 확인돼 install-pnpm-store.ps1 방식이 적용되지 않음. lockfile 검사 없이 복사만 하므로 의존 패키지 버전 해석을 반입 도구가 직접 보장해야 함.
- 변경:
  - `scripts/prepare-offline-node-modules.cjs`(외부망, 인터넷 불필요): npm 묶음 store로 hoisted·복사 방식 설치를 해 링크 없는 node_modules 트리를 만들고, ckeditor5·React 래퍼에서 dependencies·optionalDependencies로 닿는 위치만 남김(react·loose-envify·js-tokens peer 제외). `node_modules-ckeditor.tgz`, `NODE-MODULES.txt`(174개 위치), `copy-node-modules.cjs`를 묶음 폴더에 생성. `prepare-offline-npm.cjs` 마지막 단계에서 자동 실행.
  - `scripts/offline-npm/copy-node-modules.cjs`(폐쇄망, Node): 기본 미리보기, `--apply` 반영, `--rollback <백업>` 되돌리기. 루트·main·sub/* node_modules의 이전 엔진(ckeditor5, @ckeditor/*)을 백업 폴더로 이동, 묶음 최상위 패키지는 없으면 복사·같은 버전 재사용·다른 버전은 덮지 않음. 복사한 패키지마다 Node 모듈 탐색 규칙으로 의존 버전을 계산해 묶음과 다르면 그 패키지 안 node_modules에 배치(변화 없을 때까지 반복). react(peer) 버전, 이전 엔진을 참조하는 다른 패키지를 표시. 백업 폴더에 plan.json·로그 기록, 반영 후 루트·main에서 찾는 버전 출력.
  - `scripts/export-offline-package.ps1`: 묶음에 복사본이 있으면 README-IMPORT 반입 절차에 폴더 복사 방법 안내 추가. `README-NPM.md`에 폴더 복사 설치 절차, TODO 문서 6-2에 도구 연결.
- 주요 파일: scripts/prepare-offline-node-modules.cjs, scripts/offline-npm/copy-node-modules.cjs, scripts/prepare-offline-npm.cjs, scripts/export-offline-package.ps1, scripts/offline-npm/README-NPM.md, docs/design/20261030_폐쇄망_pnpm_workspace_lockfile_불일치_해결_TODO.md, version-history/CHANGELOG.md.
- 검증: 로컬 묶음으로 복사본 생성(17.8MB, 위치 174개, ckeditor5 49.0.1·래퍼 12.0.0). 가상 폐쇄망 front_end(루트 ckeditor5 44.3.0·래퍼 5.1.0·core 44.3.0, main/node_modules 그림자 ckeditor5, 다른 버전 color-convert 2.0.1·debug 2.6.9, 같은 버전 es-toolkit 1.52.0, @cp949/ckeditor5-custom-build, react 18.3.1)에서 미리보기 → 이전 엔진 4개 이동·최상위 171개 복사·재사용 1·유지 2·패키지 안 배치 2(ckeditor5-ui→color-convert 3.1.0, micromark→debug 4.4.3) 표시. 반영 후 Next 내장 webpack으로 ckeditor5·React 래퍼·실제 `ckeditorEngine.ts`(한국어 번역)·`ckeditor5.css` 번들 — 오류 0, 44.x 모듈 0, 엔진 49.0.1 단일, 다른 버전 패키지는 의도한 위치에서 해석. 되돌리기 후 원래 버전·최상위 목록 동일(빈 scope 폴더 정리 보완 후 재확인). export 스크립트 PowerShell 구문 검사 통과. 폐쇄망 실제 실행·관리자 웹 화면 확인은 미실행. 반입본 재생성은 하지 않음.
- 상태: 커밋·원격 반영. 폐쇄망 적용 대기.

## 2026-10-30-25 — 폐쇄망 CKEditor node_modules 직접 복사 반입 경로 TODO 보완

- 이유: 폐쇄망에서 CKEditor 패키지가 node_modules의 일반 디렉터리로 확인되고 pnpm why 결과가 없어, 기존 수동 복사 방식도 설치 대안으로 검증할 필요.
- 변경: 기존 workspace/lockfile 불일치 TODO §6에 설치 상태 확인(ckeditor5 44.3.0, React 래퍼 5.1.0), 실제 모듈 경로·기존 사용처 조사, 백업, CKEditor 49.0.1/React 12.0.0 및 의존성 전체 복사, 새 엔진으로 관련 화면 동시 전환, 중복 모듈·빌드·화면 회귀 검사 기준을 추가. 직접 복사 방식은 추정이며 정상 배포로 검증된 것은 아님.
- 주요 파일: docs/design/20261030_폐쇄망_pnpm_workspace_lockfile_불일치_해결_TODO.md, version-history/CHANGELOG.md.
- 검증: 사용자가 제공한 폐쇄망 버전·LinkType·require.resolve 결과 기준 문서화. 실제 반입 및 검증 미실행.
- 상태: 문서만 반영, 설치/코드 변경 미실행.

## 2026-10-30-24 — 폐쇄망 workspace 의존성 수집·비교 스크립트

- 이유: 폐쇄망 lockfile 불일치(2026-10-30-23) 분석 결과 외부망 zero-rule-web은 workspace 7곳 package.json과 pnpm-lock.yaml importer specifier가 모두 일치(불일치 0). 원인은 폐쇄망 front_end의 package.json 선언이 반입 lockfile과 다른 것으로 보여, 폐쇄망 선언 파일을 모아 workspace·패키지 단위로 비교할 도구가 필요.
- 변경:
  - `scripts/offline-npm/collect-workspace-manifest.ps1`(폐쇄망): front_end 루트·main·sub/* package.json, pnpm-workspace.yaml, .npmrc, pnpm-lock.yaml과 pnpm·node 버전·store 경로(env.txt)를 zip으로 수집. 소스·node_modules 제외.
  - `scripts/offline-npm/compare-workspace-manifest.ps1`(외부망): 수집 zip(또는 폴더)과 zero-rule-web을 비교해 `workspace-diff.csv` 생성 — 폐쇄망/외부망 범위, 외부망·폐쇄망 lockfile specifier·해결 버전, 상태(동일/범위다름/폐쇄망만/외부망만), `ClosedLockOutdated`(반입 lockfile이 폐쇄망 선언과 달라 ERR_PNPM_OUTDATED_LOCKFILE을 일으키는 행). lockfile v9/v6 및 v5(specifiers 블록) 형식 지원. workspace별 요약 출력.
  - `scripts/prepare-offline-npm.cjs`: npm 묶음(5-npm-ckeditor)에 수집 스크립트 포함. `README-NPM.md`에 수집 스크립트와 OUTDATED_LOCKFILE 대응 절차 추가. TODO 문서 1·2단계에 스크립트 연결.
- 주요 파일: scripts/offline-npm/collect-workspace-manifest.ps1, scripts/offline-npm/compare-workspace-manifest.ps1, scripts/offline-npm/README-NPM.md, scripts/prepare-offline-npm.cjs, docs/design/20261030_폐쇄망_pnpm_workspace_lockfile_불일치_해결_TODO.md, version-history/CHANGELOG.md.
- 검증: 기준 커밋 f66e8ed의 zero-rule-web 선언 파일로 가상 폐쇄망 폴더를 만들고 sub/ui `@types/react`를 `^18.3.1`로 바꿔 수집→비교 실행. main 범위다름 1(@ckeditor/ckeditor5-react ^5.1.0↔^12.0.0)·폐쇄망만 4(@cp949/ckeditor5-custom-build, @types/ckeditor__ckeditor5-core, react-markdown, remark-gfm)·외부망만 1(ckeditor5), sub/ui 범위다름 1(@types/react)이 기준 이후 git diff·변경값과 일치, 잠금불일치 6행 표시. 8.3 짧은 경로(TEMP)에서 상대 경로가 어긋나던 문제와 lockfile 빈 줄 처리 오류를 수정 후 재확인. Windows PowerShell 5.1 한글 출력을 위해 UTF-8 BOM 저장. 이 PC pnpm 7.29.0은 lockfile v9를 다루지 못해 lockfile 재생성은 pnpm 9.15.2 필요. 폐쇄망 실제 수집·비교는 미실행.
- 상태: 커밋·원격 반영. 폐쇄망 수집 zip 대기(이후 2단계 비교표 작성).

## 2026-10-30-23 — 폐쇄망 pnpm workspace/lockfile 불일치 해결 TODO 작성

- 이유: CKEditor 오프라인 설치 중 ROOT/main/sub/ui package.json 선언과 pnpm-lock.yaml specifier 불일치(ERR_PNPM_OUTDATED_LOCKFILE), 오프라인 lockfile 갱신 중 레지스트리 메타데이터 부족(ERR_PNPM_NO_OFFLINE_META) 발생.
- 변경: 폐쇄망 기존 소스 백업 → 전체 workspace package.json과 lockfile 비교 → 외부망에서 최종 적용 구성의 lockfile 재생성 → 전체 오프라인 pnpm store 반입 → 설치·Turbopack·MUI·CKEditor·Common·빌드 검증 절차를 별도 TODO로 작성, docs/README.md 연결.
- 주요 파일: docs/design/20261030_폐쇄망_pnpm_workspace_lockfile_불일치_해결_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 오류 화면·반입본 MANIFEST 및 현재 repository 의존 설정 대조. 실제 폐쇄망 설치·빌드 미실행.
- 후속 확인(2026-10-30): `sub/eslint-config/package.json`도 `ERR_PNPM_OUTDATED_LOCKFILE` 발생. 화면에서 `next`와 `@next/eslint-plugin-next` 선언 차이 확인. TODO에 해당 workspace 및 나머지 `sub/*` 전체 비교를 추가(문서만 변경, 폐쇄망 검증 미실행).
- 상태: 문서 및 후속 오류 사례 반영. 설치 해결 작업 미완료.

## 2026-10-30-22 — 폐쇄망 FRONT 단계별 반영 체크리스트 문서화

- 이유: 폐쇄망 기존 프론트에 Turbopack, MUI Icon 로딩 개선, CKEditor 5 단일 엔진, PopupcommonComponent를 순서대로 적용하기 위한 파일·패키지·검증 항목 정리 필요.
- 변경: 사전 pnpm lockfile·오프라인 store 준비, Turbopack 개발 서버와 webpack 빌드 구분, MUI 아이콘 선택 목록/표시 맵 차이 7건 점검, CKEditor 오프라인 캐시 반입·양방향 화면 전환 검증, 공통 컴포넌트/샘플/Guide 단계별 반영·최종 빌드 체크리스트를 신규 문서에 정리. docs/README.md 색인 추가.
- 주요 파일: docs/design/20261030_폐쇄망_FRONT_단계별_반영_체크리스트.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: GitHub main의 package.json, next.config.mjs, MUI 아이콘 목록·맵, CKEditor 공통 엔진, PopupcommonComponent index 및 폐쇄망 npm 반입 스크립트 정적 확인. 폐쇄망 설치·빌드·실화면 검증은 미실행.
- 상태: **문서만 등록**, 구현·폐쇄망 반영 미실행.

## 2026-10-30-21 — 폐쇄망 반입 후 정리 스크립트(DELETE-SINCE 삭제 + 이전 CKEditor 제거)

- 이유: 폐쇄망에는 CKEditor 커스텀 빌드(0.0.15, 내장 34.1.0)·@ckeditor/* 48.x·@types/ckeditor__* 37.x·React 래퍼 5.1.0 등 이전 버전이 node_modules와 pnpm store에 남고, 반입본 DELETE-SINCE 목록의 파일도 손으로 지워야 했음. 49.0.1 세트만 남기고 한 번에 정리할 수단 필요.
- 변경:
  - `scripts/offline-import/cleanup-after-import.ps1`(폐쇄망): 기본 미리보기, `-Apply`로 실제 삭제, 로그 파일 기록. ① 같은 폴더의 DELETE-SINCE-*.txt를 취합해 반입 루트 기준 파일 삭제(`..`·절대 경로 거부, 비게 된 상위 폴더 정리) ② zero-rule-web node_modules(중첩 포함)에서 이름에 ckeditor가 들어간 패키지 중 `CKEDITOR-KEEP.txt`에 없는 이름@버전 삭제 ③ pnpm store(v3)에서 같은 기준의 패키지 색인을 지우고, 다른 패키지가 쓰지 않는 내용 파일만 삭제. `-SkipDelete`·`-SkipNodeModules`·`-SkipStore`·`-StoreDir` 옵션.
  - `scripts/export-offline-package.ps1`: `-NpmBundleDir`가 있으면 정리 스크립트와 `CKEDITOR-KEEP.txt`(npm 묶음의 CKEditor 계열 62개)를 반입본 루트·통합 TGZ·SHA256SUMS에 넣고 README 반입 절차 7번에 실행 방법 추가.
- 주요 파일: scripts/offline-import/cleanup-after-import.ps1, scripts/export-offline-package.ps1, version-history/CHANGELOG.md.
- 검증: 가짜 반입 루트로 미리보기·실제 삭제·재실행 — 삭제 목록 파일 삭제와 빈 폴더 정리, `../` 경로 거부, node_modules 이전 패키지 4개(중첩 1개 포함) 삭제·49.0.1과 일반 패키지 유지, store에서 이전 색인과 단독 내용 파일(일반·exec)만 삭제·공유 내용 파일 유지, 재실행 시 0개. 이 PC 실제 pnpm store(D:\.pnpm-store3) 미리보기 — 이전 CKEditor 180개 패키지·내용 파일 8,589개 대상, 49.0.1 세트 미포함, 10초(삭제는 하지 않음). PowerShell 구문 검사 통과. 폐쇄망 실행은 미실행.
- 후속 보완(폐쇄망 폴더 구조): 폐쇄망은 저장소 구조가 아니라 1-*(서버)·2-*(웹)·3-csAgent(WPF)·8-dev\backend(서버)·8-dev\front(웹) 구조라 위치 지정을 바꿈. `-Root` 하나로 저장소 구조(zero-rule-*)와 폐쇄망 구조를 자동 인식하고 있는 위치를 모두 사용(서버 zero-rule-server·1-*·8-dev\backend, 웹 zero-rule-web·2-*·8-dev\front, WPF popup-frameWork·3-*, 문서는 -Root 아래 docs가 있을 때만). `-ServerRoot`·`-WebRoot`·`-FrameworkRoot`·`-DocsRoot`는 여러 위치(쉼표) 지정 가능. 삭제 목록 앞부분(zero-rule-server/ 등)을 위치별로 바꿔 모든 위치에서 삭제, 웹 위치마다 node_modules 정리, store는 8-dev\front(없으면 첫 웹 위치)의 `pnpm store path` 사용, store를 못 찾으면 경고 후 그 단계만 건너뛰고 로그 저장. 상대 경로 허용. 검증: 가짜 폐쇄망 구조(1-server·2-web·3-csAgent·8-dev\front·8-dev\backend·대상 아닌 4-other)에서 `-Root` 하나로 위치 5곳 인식, 서버·웹 파일을 두 위치에서 각각 삭제, docs 항목 건너뜀, 2-web·8-dev\front node_modules의 이전 CKEditor 삭제, 유지 대상·4-other 보존. 저장소 구조·실제 store 미리보기(180개) 결과 동일.
- 상태: 커밋·원격 반영.

## 2026-10-30-20 — 20261030 폐쇄망 반입본 생성(CKEditor npm 오프라인 캐시 포함)

- 이유: 20261029 반입 이후의 CKEditor 5 공통 엔진 전환(npm 의존성 변경)·편집기 SourceEditing 수정·자료실 500 수정·팝업 미리보기/WPF 표시 변경·SURVEY 최소·최대 선택 수·가이드 화면을 폐쇄망에 반입하기 위해 새 반입본 필요. 폐쇄망에 사내 npm 저장소가 없어 pnpm store(오프라인 캐시)를 함께 넣음.
- 변경: `scripts/prepare-offline-npm.cjs`로 npm 묶음을 만든 뒤 `scripts/export-offline-package.ps1 -NpmBundleDir .offline-cache
pm-ckeditorundle -NotesFile <변경 요약>`로 offline-export/20261030 생성. 첫 생성(f1fcfbb, -VerifyBuild)에서 README 반입 절차의 npm 단계가 빠지고 3번 번호가 사라진 것을 확인해 스크립트를 고친 뒤(277c6af) 같은 날짜로 재생성(-Force). 이어 반입 후 정리 스크립트(2026-10-30-21)를 넣어 재생성(7e1bd11)하고, 폐쇄망 폴더 구조(1-·2-·3-csAgent·8-dev) 지원 후 다시 재생성(93b8e37). Git 설치 파일은 20261029 반입본에 동봉해 이번에는 미동봉.
- 주요 파일: offline-export/20261030(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 151·M 10·D 0, 웹 A 48·M 17·D 5(baseline 누적, package.json·pnpm-lock.yaml 포함), WPF 소스 95, 문서 162 파일, 5-npm-ckeditor(pnpm store v3, 패키지 177개) 6 파일, 루트에 cleanup-after-import.ps1·CKEDITOR-KEEP.txt(남길 CKEditor 62개). DELETE-SINCE-20260930.txt 누적. README-IMPORT.md에 변경 요약과 적용 순서(DB 19→20 → 서버 → 관리자 웹 + install-pnpm-store.ps1 → WPF) 작성(7번: 반입 후 정리, 폐쇄망 최상위 기준). 최종본 소스 커밋 93b8e37. 최종 TGZ 36,487,803바이트, SHA256 `0505149cd1a7c32588e68db9cb3207768e03f1bbc2f75b6c02f3b8018986660a`(이전 생성본 `774eb814…`·`44b9fc63…`·`0fac4382…`는 재생성으로 대체).
- 검증: TAR 5개 파일 수 대조 통과, TGZ 안 TAR 체크섬 대조 통과. 첫 생성에서 반입본 3-popup-frameWork + 20261006 NuGet 반입본만으로 restore·폴더형 publish·-SingleFile publish 성공(popupSample.exe 91,745,102바이트, 재생성은 WPF 소스 동일해 빌드 확인 생략). TGZ를 풀어 5-npm-ckeditor의 install-pnpm-store.ps1을 빈 store·최소 프로젝트로 실행해 오프라인 설치 성공(ckeditor5 49.0.1, pnpm 9.15.2). 최종본 TGZ를 풀어 cleanup-after-import.ps1이 옆의 DELETE-SINCE·CKEDITOR-KEEP을 찾아 미리보기로 동작함을 확인, SHA256SUMS에 두 파일 포함. 반입본 application-local.yml은 커밋 버전(개발 PC 영상 경로 미포함). 폐쇄망 기존 소스 병합·pnpm store 병합·빌드·실행은 미실행.
- 후속 재생성(node_modules 폴더 복사 반입): 폐쇄망 front_end가 pnpm 설치 없이 node_modules 폴더를 복사해 쓰는 것으로 확인돼(2026-10-30-26) 같은 날짜로 재생성(-Force). 1차본(93b8e37) 이후 코드 변경은 메뉴 아이콘 7개(535d6ed, MuiGenericIcon.tsx 한 파일)뿐이며 나머지는 반입 도구·문서. 변경 요약 맨 앞에 '1차 반입본 이후 추가' 절(아이콘, copy-node-modules.cjs 사용법·혼용 금지·전환 소스 동시 반영, collect-workspace-manifest.ps1)을 두고 적용 순서 3번을 두 설치 방식으로 갱신. 5-npm-ckeditor에 node_modules-ckeditor.tgz·NODE-MODULES.txt·copy-node-modules.cjs·collect-workspace-manifest.ps1·최신 README-NPM.md 포함(10 파일). README 표의 5-npm-ckeditor 행이 pnpm 방식만 안내해 폴더 복사 안내를 추가(3429f01). 결과: 서버·웹 수는 동일, 문서 164 파일, 소스 커밋 3429f01, TGZ 54,256,764바이트, SHA256 `d8711e6e99b2542418cf77b57f47e57c14d60d12b145ef54d93d85e58cdaf8d9`(중간 생성본 `6cfce6db…`, 1차본 `0505149c…`는 대체). 검증: TGZ 체크섬·안 TAR 7건 체크섬 통과, 2-zero-rule-web의 MuiGenericIcon.tsx가 HEAD와 동일, TGZ에서 꺼낸 copy-node-modules.cjs를 가상 폐쇄망 front_end에 미리보기 실행해 이전 엔진 이동 4·최상위 복사 171·재사용 1·유지 2·react 18.3.1 확인. WPF 소스 변경 없어 빌드 확인 생략. 폐쇄망 반영은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-10-30-19 — 폐쇄망 npm 오프라인 캐시(pnpm store) 묶음 스크립트

- 이유: CKEditor 5 공통 엔진 전환(ckeditor5 49.0.1 + @ckeditor/ckeditor5-react 12.0.0)으로 lockfile이 바뀌어 폐쇄망 pnpm store에 없는 패키지가 생김. 폐쇄망에는 사내 npm 저장소가 없어 pnpm store(오프라인 캐시)를 반입해야 함.
- 변경:
  - `scripts/prepare-offline-npm.cjs`: zero-rule-web `pnpm-lock.yaml`에서 두 패키지의 의존 범위(전이 포함 177개)를 lockfile 버전 그대로 뽑아 최소 lockfile을 만들고, pnpm 9.15.2(`packageManager`)로 store(v3)를 받아 `pnpm-store-v3.tgz`로 묶음. registry 원본 tarball(작업 폴더에서만 받음)의 sha512를 lockfile integrity와 대조하고, 묶음 store만으로 `pnpm install --offline` 설치를 확인. GNU tar의 드라이브 문자 해석 문제로 Windows 기본 tar 사용.
  - `scripts/offline-npm/install-pnpm-store.ps1`(폐쇄망): `pnpm store path`(또는 -StoreDir)에 없는 파일만 추가(robocopy /XC /XN /XO) 후 zero-rule-web에서 `pnpm install --offline --frozen-lockfile`. `README-NPM.md` 설치 안내.
  - `scripts/export-offline-package.ps1`: `-NpmBundleDir` 옵션 — 묶음을 `5-npm-ckeditor`로 복사·MANIFEST·TAR·체크섬·통합 TGZ에 포함하고 README-IMPORT.md에 묶음 행과 반입 절차 추가.
- 주요 파일: scripts/prepare-offline-npm.cjs, scripts/offline-npm/install-pnpm-store.ps1, scripts/offline-npm/README-NPM.md, scripts/export-offline-package.ps1, version-history/CHANGELOG.md.
- 검증: `prepare-offline-npm.cjs` 실행 — 177개 tarball 무결성 = lockfile integrity 모두 일치, 묶음 store만으로 오프라인 설치 성공(ckeditor5 49.0.1, 다운로드 0). `install-pnpm-store.ps1`을 빈 store·임시 프로젝트로 실행(pnpm 9.15.2) — store 추가·오프라인 설치 성공, 재실행 시 기존 파일 건너뜀. export 스크립트 PowerShell 구문 검사 통과. 폐쇄망 실제 store 병합·설치는 미실행.
- 후속 보완: 반입본 README 반입 절차에서 `$npmStep` 뒤 `3.`이 붙어 `$npmStep3`로 해석돼 npm 단계와 번호가 빠지던 문제를 `$($npmStep)`·`$($npmRow)` 표기로 수정(커밋 277c6af).
- 상태: 커밋·원격 반영.

## 2026-10-30-18 — 가이드 화면 문구·제목을 쉬운 말로 정리

- 이유: 가이드 설명이 설계 문서 용어(공개 경계·저장 경계·최종 권위·정규화·명시값·미설정·fallback 합성 등)로 쓰여 있어 컴포넌트를 가져다 쓰는 개발자가 한 번 더 해석해야 했음.
- 변경:
  - 탭 제목: 프로세스 → 사용 순서, 독립 재사용·필드 추출 → 다른 화면에서 사용하기, 변환·유틸 → 데이터 처리 함수. 범위 표시: 범용/proto 전용 → 공통 사용/기존 팝업 등록.
  - 컴포넌트 탭: 입력 props → 받는 값, 출력(콜백·화면) → 돌려주는 값, 다루는 값 → 다루는 데이터, 재사용 방법 → 사용 방법. 사용 순서 탭: 부모 화면이 하는 일 → 사용하는 화면에서 할 일, 참고 → 알아둘 점.
  - 시작하기 탭을 소개·알아둘 점·가져오기·가장 짧은 사용 예·기존 팝업 등록 화면 안내로 다시 씀. 사용 순서(공통 ①~⑥·기존 P1~P5), 컴포넌트 설명·받는 값/돌려주는 값 설명, 데이터 처리 함수 설명, 다른 화면에서 사용하기·실습·예시·공지 안내, 실행기 안내, 독립 샘플 라벨을 한 문장 한 가지·실제 동작 중심으로 정리. 함수명·Props 이름·코드 동작은 그대로.
  - `guideData.ts` 머리 주석에 화면 문구 작성 규칙 5가지 기록. 렌더 하네스 기대 문구 갱신과 시작하기·사용 순서 탭 설계 용어 재유입 검사 추가. 미리보기 컴포넌트 문서의 가이드 설명 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/GuideUi.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/PopupCommonGuide.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/GuideSavePartsTab.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideRunners.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/tabs/, zero-rule-web/main/src/features/PopupcommonComponent/sample/PopupIndependentSamples.tsx, scripts/verify-popup-guide-render.cjs, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, guide·sample eslint 0, guide-render 26건·guide-registry 207건·common-sample-69 39건 통과.
- 상태: 커밋·원격 반영. 실화면 확인 미실행.

## 2026-10-30-17 — 예시(IS063M02) pickPopupFields 버튼 추가

- 이유: 샘플 소스만 보고도 저장할 때 필요한 항목을 가져오는 방법을 알 수 있어야 함. 기존 저장 버튼은 `toSampleScreenValues`(유형별 항목 목록)를 거쳐 `pickPopupFields` 호출 모양이 드러나지 않았음.
- 변경: IS063M02 샘플에 'pickPopupFields로 가져오기' 버튼 추가. `pickForSave`에서 `pickPopupFields`를 직접 호출(팝업 항목·content·문항 항목 지정)하고, 결과 대화상자에 같은 호출 코드(`PICK_EXAMPLE_CODE`)와 결과를 표시(서버 미전송). 취소 시 결과 초기화. 하네스에 버튼 → 호출 코드·입력한 항목만 포함·입력하지 않은 항목 미포함 검사 추가. 샘플 인계 문서 저장 행 보완.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02Sample.tsx, scripts/verify-popup-common-sample-69.cjs, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, eslint 0, common-sample-69 39건 통과.
- 상태: 커밋·원격 반영. 실화면 확인 미실행.

## 2026-10-30-16 — SubTitleAndIcon labelTitle DOM 전달 경고 제거

- 이유: 팝업 등록 화면(RgstPop) 등에서 "React does not recognize the `labelTitle` prop on a DOM element" 경고. `SubTitleAndIcon`이 `labelTitle`을 나머지 props와 함께 `Stack`(DOM)으로 넘김.
- 변경: `labelTitle`을 구조 분해로 분리해 제목 글자로만 쓰고 `Stack`에는 넘기지 않음.
- 주요 파일: zero-rule-web/main/src/components/SubTitleAndIcon.tsx, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, eslint 0. 실화면 콘솔 재확인은 미실행.
- 상태: 커밋·원격 반영.

## 2026-10-30-15 — 게시판·자료실 편집기 SourceEditing 전환 처리 · CKEditor 49 로컬 검증

- 이유: 자료실 편집기(BbsCKEditor)에서 '소스' 버튼을 눌러도 화면이 바뀌지 않음. CKEditor 49 SourceEditing은 편집 영역이 외부 DOM 요소(`editable.hasExternalElement`, React 래퍼가 만든 요소에 DecoupledEditor를 붙인 구조)이면 모드 값만 바꾸고 화면은 바꾸지 않음.
- 변경: `CommonCKEditor`에 외부 편집 영역용 소스 편집 전환 추가 — 모드가 켜지면 뷰 루트에 `ck-hidden`, 같은 높이의 textarea(현재 HTML) 표시, 다른 편집 명령 잠금, 입력마다 `onContentChange`로 저장 값 갱신(소스 모드에서 바로 저장해도 수정 유지). 모드가 꺼지면 textarea 제거·잠금 해제 후 실행 취소 가능한 배치로 편집기에 반영. 편집 영역이 외부 요소가 아니면 동작하지 않음. 검증 하네스 `verify-bbs-ckeditor-source.cjs`(+entry, @local/ui 두 함수 대체 모듈) 추가. CKEditor 통합 TODO에 로컬 검증 결과 기록.
- 주요 파일: zero-rule-web/main/src/components/CommonCKEditor.tsx, scripts/verify-bbs-ckeditor-source.cjs, scripts/verify-bbs-ckeditor-source-entry.tsx, docs/design/20261029_CKEditor5_전체통합_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, eslint 0. `verify-bbs-ckeditor-source` 5건 통과(수정 전에는 소스 영역이 생기지 않아 실패), 회귀 rich-text-49 60·survey-rich-text-55 23건 통과. 한글 IME 조합 입력·붙여넣기는 로컬 관리자 웹에서 개발자 수동 확인 성공. 이미지 포함 저장 왕복은 2026-10-30-14 수정 후 API로 확인.
- 상태: 커밋·원격 반영. 미실행: 로그인 실화면에서 소스 편집 재확인, 폐쇄망 반입본 설치·첫 컴파일 실측·폐쇄망 브라우저 확인.

## 2026-10-30-14 — 자료실 상세·삭제·파일명 변경 500 오류 수정(@PathVariable 이름 명시)

- 이유: CKEditor 49 로컬 검증 중 자료실 글 저장 후 열기가 실패. `/api/pds/info/{pdsId}`가 500("Name for argument of type [long] not specified ... '-parameters' flag"). Spring Boot 3.4(Spring 6.2)는 `-parameters` 없이 파라미터 이름을 추측하지 않는데 `web/api`·`web/support` 모듈은 Boot 플러그인을 적용하지 않아 이 옵션이 없음.
- 변경: 이름 없이 선언된 `@PathVariable` 6곳에 이름 명시 — `PdsController`(info·delete의 pdsId, update-file-name의 fileId), `PublicFileDownloadController`(fileName, fileId·fileName). 다른 컨트롤러는 이미 이름을 명시해 해당 없음(검색 확인).
- 주요 파일: zero-rule-server/web/api/src/main/java/server/web/api/PdsController.java, zero-rule-server/web/support/src/main/java/server/web/support/PublicFileDownloadController.java, version-history/CHANGELOG.md.
- 검증: 로컬 백엔드 재기동(원격 개발 DB) 후 API — 본문 80KB(이미지 data URI)·3MB 글 생성 → info로 전체 본문 반환 → delete 정상. 검증용 글(10862·10863·10864)은 삭제. 공개 다운로드 엔드포인트 호출은 미실행(컴파일·기동만 확인).
- 상태: 커밋·원격 반영. 빌드 설정에 `-parameters`를 전역 추가하는 방안은 미적용(이름 명시로 해결).

## 2026-10-30-13 — 가이드 공지 대상 정리(컴포넌트·함수 동작 변경만)

- 이유: 가이드 공지는 공통 컴포넌트를 쓰는 화면이 알아야 할 동작·사용 흐름 변경만 전달하기로 정리. 가이드 화면 자체 변경·정책 정리·샘플 내부 변경·검증 예정 공지가 섞여 있었음.
- 변경: 공지 5건 삭제(가이드 화면 정리, 공통 샘플 미설정 전환, 가이드 코드 실행기, 가이드 화면 추가, CKEditor 49 남은 검증). 'WEB/SERVER 책임 분리' 공지를 '미리보기 입력 값 만들기 withPreviewFallback 추가'(미리보기에 넘기는 방법·동영상+퀴즈 완료 비율 80% 표시)로 바꿈. 남은 공지 8건: onRecommendedSize 호출 변경, withPreviewFallback, pickPopupFields·PopupScheduleFields value, Footer CLOSE '확인', TEXT 강조 문구 삭제, 미리보기 Header, CKEditor 49 전환, SURVEY 복수 선택 수. `guideNotices.ts` 주석에 공지 대상 기준 명시, 등록 정적 검사에 가이드·정책 제목과 예정(PLANNED) 공지 금지 검사 추가, 렌더 하네스 공지 검사 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, scripts/verify-popup-guide-registry.cjs, scripts/verify-popup-guide-render.cjs, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, eslint 0, guide-registry 207건 통과(변이 확인: 공지 제목에 '가이드'를 넣으면 실패), guide-render 24건 통과.
- 상태: 커밋·원격 반영. CKEditor 49 남은 검증(한글 IME·붙여넣기·폐쇄망 설치)은 2026-10-29-14 변경 이력의 미실행 항목으로 계속 관리.

## 2026-10-30-12 — 가이드 실습 독립 필드 추출: 추출 항목 선택·호출 코드 표시

- 이유: 실습의 독립 필드 추출이 고정 키 목록(toSampleScreenValues)으로만 결과를 보여 줘, 어떤 키를 어떻게 넘겨 호출하는지 확인할 수 없었음.
- 변경: 실습(범용) 모드에 '추출할 항목 고르기'(최상위·content·문항 키 칩, state에 없는 키는 "(state에 없음)" 표시)와 '호출 코드와 결과'(고른 키로 만든 실제 `pickPopupFields(state, { topLevelKeys, contentKeys, questionKeys })` 코드, 결과/state 전환) 추가. 영역에서 하나도 고르지 않으면 해당 옵션을 빼고 호출. 호출 코드는 선택지 순서로 표시. 가이드 공지 문구 보완. 렌더 하네스에 키 선택 → 호출 코드·결과 반영, state에 없는 키 미포함, 영역 해제 시 옵션 제외 검사 추가.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/guide/tabs/GuideLiveTab.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, scripts/verify-popup-guide-render.cjs, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, guide eslint 0, guide-render 24건 통과.
- 상태: 커밋·원격 반영. 실화면 확인 미실행.

## 2026-10-30-11 — 가이드 시작하기 최소 예제 미설정 기준 정리

- 이유: 미설정 키 생략 정책을 보여 주는 첫 예제가 입력하지 않은 `title: ''`·`questions: []`를 초기 state에 넣고 있었고, 가상 함수(`myApi`·`toMyRequest`)가 실제 API처럼 보일 수 있었음.
- 변경: 시작하기 최소 예제 초기 state를 `{ popupType: 'TEXT' }`(화면이 정한 필수 최소 구조)만으로 바꾸고 제목 입력·입력 전후 state·빈 문자열 명시값 설명 추가. `myApi`·`toMyRequest`를 [직접 구현] 가상 함수로 표시. 컴포넌트 탭 미리보기 예제(`PREVIEW_EXAMPLE`)·프로세스 ① 설명도 같은 기준으로 정리. 예제 흐름 타입 검사 `__typetests__/guideMinimalExample.typetest.ts`, 렌더 하네스 문구 검사 추가.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/guide/tabs/GuideStartTab.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts, zero-rule-web/main/src/features/PopupcommonComponent/__typetests__/guideMinimalExample.typetest.ts, scripts/verify-popup-guide-render.cjs, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0(타입 테스트 포함), eslint 0, guide-render 20건·guide-registry 211건 통과.
- 상태: 커밋·원격 반영. 실화면 확인 미실행.

## 2026-10-30-10 — PopupPreview onRecommendedSize 무한 반복 호출 수정

- 이유: 가이드 컴포넌트 탭 미리보기 실행기의 OUTPUT `onRecommendedSize` 호출 횟수가 계속 증가. 권장 크기 알림 effect가 콜백을 의존성에 두어, 부모가 인라인 콜백을 넘기고 그 안에서 state를 바꾸면 렌더 → 새 콜백 → effect 재실행 → 렌더가 무한 반복됨(등록 화면·샘플은 setState를 직접 넘겨 드러나지 않았음).
- 변경: `PopupPreview`가 콜백을 ref로 보관해 항상 최신 함수를 쓰고, 권장 너비·높이 값이 바뀔 때만 호출. 렌더 하네스에 InlinePopupPreview 실행기 호출 횟수 고정 검사 추가. 가이드 공지 추가.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, scripts/verify-popup-guide-render.cjs, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, eslint 0. 렌더 하네스 통과(변이 확인: 수정 전 코드에서는 4초 사이 1576회 → 2682회로 증가해 실패). 회귀 image-preview 34·preview-61 52·completion-ux-43 71·common-sample-69 38건, guide-registry 211건 통과.
- 상태: 커밋·원격 반영. 실화면 확인 미실행.

## 2026-10-30-09 — PopupCommonGuide 화면 정리(시작하기 탭·범용/proto 구분·탭 파일 분리·등록 검사)

- 이유: 화면 정리 구현 명세(2026-10-30-06) 반영. 가이드가 proto 전용 흐름(createDefaultPopup·toSaveRequest)을 공통 사용법처럼 설명하고, 탭 간 설명이 겹치며 화면 파일 하나가 모든 탭을 렌더해 유지보수가 어려웠음.
- 변경:
  - P0 정합성: `guideData.ts` 프로세스·함수에 `scope`(COMMON/PROTO) 추가. 프로세스를 범용 ①~⑥(독립 state·서식·문항·일정·미리보기 `withPreviewFallback`·선택 추출→화면별 저장 경계)과 proto P1~P5(신규 편집값·조회·템플릿·유형 변경·proto 저장)로 분리. 컴포넌트 예제를 독립 state 기준으로, 미리보기 예제를 `withPreviewFallback(state)`로 변경. 검사 함수 설명을 즉시 안내(최종 검증은 서버)로 정리. 독립 재사용 탭의 proto 비교 출력·content 키 표를 참고용으로 표시.
  - P1 탭 구성: 시작하기 탭 신설(첫 진입: 가져오기·최소 사용 코드·공통/부모/서버 경계·미설정/명시값 규칙·proto 경로), 공지는 맨 뒤로 옮기고 최근 게시 배지 유지. 실습 탭은 독립 필드 추출(미설정 state·pickPopupFields·withPreviewFallback)을 기본, proto 저장 변환을 토글로. 예시 탭에 연결 단계 요약.
  - P2 파일 분리: `PopupCommonGuide.tsx`를 컨테이너(탭 배치·선택·배지·탭 이동)로 축소, 탭을 `guide/tabs/`(GuideStartTab·GuideProcessTab·GuideComponentTab·GuideExampleTab·GuideFunctionTab·GuideLiveTab·GuideNoticeTab)로 분리, 공통 표시를 `guide/GuideUi.tsx`로 모으고 `GuideSavePartsTab` 중복 렌더러 제거.
  - P3 공지·검사: 공지 `tab` 링크와 영향 컴포넌트 칩(컴포넌트 탭 해당 항목·변환·유틸 탭으로 이동), `RECENT_NOTICE_DAYS`·`isRecentNotice`(게시일 기준, 완료 여부와 무관), 갱신 규칙 주석. 공지 2건 추가(가이드 정리, 샘플 미설정·완료 비율 0.8). 정적 검사 `verify-popup-guide-registry.cjs`(공개 컴포넌트↔COMPONENTS, FUNCTIONS 이름↔실제 export, scope, 범용 흐름의 proto 함수 사용 금지, 실행기, 공지 id·날짜·영향 이름·탭, 공통 소스→guide/sample 역참조 금지)와 렌더 스모크 `verify-popup-guide-render.cjs`(headless Edge, 로그인 없음) 추가.
  - 문서: 화면 정리 명세 TODO 체크·§7 구현 결과, 미리보기 컴포넌트 문서 가이드 설명, 문서 색인 상태.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/guide/PopupCommonGuide.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/GuideUi.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/tabs/, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/GuideSavePartsTab.tsx, scripts/verify-popup-guide-registry.cjs, scripts/verify-popup-guide-render.cjs, scripts/verify-popup-guide-render-entry.tsx, docs/design/20261030_PopupCommonGuide_화면정리_구현명세_TODO.md, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, guide eslint 오류 0. `verify-popup-guide-registry` 207건 통과(변이 확인: 컴포넌트 이름 오류·proto 함수 scope 오류·범용 흐름 proto actor를 넣으면 실패), `verify-popup-guide-render` 18건 통과(탭 8개 순서·시작하기 첫 진입·링크 이동·실습 모드·범용/proto 구분·공지 칩 이동·오류 0). 회귀 common-sample-69 38·pick-fields 25·rgstpop-quiz-rule 11·preview-61 52·transform-64 77건 통과.
- 상태: 커밋·원격 반영. 미실행: 운영 빌드(`next build`), 로그인 실화면 확인, 한글 조합 입력·브라우저 너비 변경 확인.

## 2026-10-30-08 — 동영상+퀴즈 미리보기 완료 비율 fallback 0.8

- 이유: 미설정 기준 샘플에서 동영상+퀴즈 완료 비율을 비워 두면 미리보기가 PopupPreview 기본값(100%)으로 표시돼 등록 화면 기본값(changePopupType 0.8)과 달랐음.
- 변경: `withPreviewFallback`이 동영상+퀴즈(QUIZ + content.videoEnabled)의 완료 비율이 미설정(키 없음·null)이면 `PREVIEW_VIDEO_QUIZ_COMPLETION_RATIO`(0.8)로 표시. 일반 VIDEO는 1.0(WPF 기본값) 유지, state·저장 값에는 넣지 않음. 하네스에 IS063 동영상+퀴즈 신규 폼 미리보기 '완료 기준 80%' 검사 추가.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/popupPreviewFallback.ts, scripts/verify-popup-common-sample-69.cjs, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, common-sample-69 38건 통과. 실화면 확인 미실행.
- 상태: 커밋·원격 반영. 서버(3117 검증기)의 동영상+퀴즈 완료 비율 기본값은 별도 확인 필요(WPF 미지정 시 1.0).

## 2026-10-30-07 — 기존 공통 샘플 state 미설정 기준 전환

- 이유: WEB/SERVER 책임 분리(2026-10-30-04) 미설정 표현 규칙을 기존 샘플(목록 샘플·IS063M02 샘플)에도 적용. 샘플 state가 createDefaultPopup 업무 기본값(창 560×420·content 옵션 전체 등)을 갖고 있어 입력하지 않은 값과 명시값이 구별되지 않았음.
- 변경:
  - `popupSampleData.ts`: 샘플 state 타입 `SamplePopupState`(ID·유형·제목·content·문항만 필수, 나머지는 입력 시에만) 추가. `newSamplePopup`은 ID·제목·TEXT만, `createSamplePopups`는 샘플별 지정 값만 담도록 변경하고 `SAMPLE_FULL_CONTENT_OPTIONS` 삭제. 샘플 유형 전환 `changeSampleType` 추가(공통 입력 유지, 창 크기·완료 비율·주관식 비교 방식 기본값 미채움, 새 유형에서 쓰지 않는 completionRatio·passingScore·videoEnabled 제거).
  - `PopupSampleEditor`·`IS063M02Sample`·`PopupListSample`: state를 `SamplePopupState`로, 유형 전환을 `changeSampleType`으로, 미리보기(InlinePopupPreview·PopupPreviewDialog)에 `withPreviewFallback` 적용. 미설정 content는 입력란에 빈 값으로만 표시.
  - `popupQuizRule.ts`: `readQuizRule`·`withQuizRule`·`validateQuizRule`·`usePopupQuizRule`이 `QuizRuleTarget`(popupType·questions·passingScore?)을 받도록 일반화(RgstPop 호출 변경 없음).
  - 하네스 `verify-popup-common-sample-69`: 신규 즉시 저장 시 미입력 값 키 없음, 미설정 상태 미리보기 표시, IS063 미입력 height·showLater·footerAction 미포함 검사 3건 추가.
  - 문서: 샘플 인계 가이드·미리보기 컴포넌트 문서·책임 분리 TODO 진행 표시, 가이드 독립 재사용 프로세스 문구(미리보기는 withPreviewFallback).
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/sample/popupSampleData.ts, zero-rule-web/main/src/features/PopupcommonComponent/sample/PopupSampleEditor.tsx, zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02Sample.tsx, zero-rule-web/main/src/features/PopupcommonComponent/sample/PopupListSample.tsx, zero-rule-web/main/src/features/PopupcommonComponent/popupQuizRule.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts, scripts/verify-popup-common-sample-69.cjs, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0, 변경 파일 eslint 오류 0. 하네스 common-sample-69 37건(신규 3건 포함)·rgstpop-quiz-rule 11건·preview-61 52건·transform-64 77건 통과. 실화면 확인은 미실행(가이드 예시 탭 IS063 동영상+퀴즈 폼 생성 미리보기 표시만 부분 확인, 예외 0건).
- 상태: 커밋·원격 반영. 미설정 상태 VIDEO+QUIZ 미리보기의 완료 기준이 표시용 fallback(100%)으로 보이며 서버 기본값(0.8)과 다를 수 있음. RgstPop 전환·서버 기본값 대응은 후속.
## 2026-10-30-06 — PopupCommonGuide 화면 정리 구현 명세 확정

- 이유: 가이드 내 범용 컴포넌트 계약과 proto 전용 저장 흐름·미리보기 기본값 설명의 혼재, 탭 간 중복 및 한 화면 파일의 과도한 역할을 정리할 구현 기준 필요.
- 변경: P0(공통/PROTO 범위·withPreviewFallback·WEB/SERVER 정책 정합성), P1(시작하기 포함 8개 탭별 역할), P2(탭 파일·공통 UI 분리), P3(공지 데이터 유지관리 및 변경 검증)의 파일별 구현안·완료 조건을 설계 문서로 추가하고 문서 색인 연결.
- 주요 파일: docs/design/20261030_PopupCommonGuide_화면정리_구현명세_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: GitHub main의 PopupCommonGuide.tsx, guideData.ts, GuideSavePartsTab.tsx, guideNotices.ts, scene-router.tsx 정적 확인. 타입 검사·빌드·브라우저 테스트 미실행.
- 상태: TODO 명세 및 색인 반영. 가이드 화면 코드 변경·테스트 미착수.

## 2026-10-30-05 — WEB 미리보기 fallback(withPreviewFallback)·가이드 개요 탭 삭제·예시 탭(IS063M02Sample)

- 이유: WEB/SERVER 책임 분리 확정(2026-10-30-04)에 따른 WEB 이행 1단계 — 화면 state에는 입력한 값만 두고 미리보기에 넘길 때만 표시용 값을 채우는 구조가 필요. 가이드 개요 탭은 다른 탭과 내용이 겹쳐 삭제하고 실제 화면 연결 예시를 가이드에서 바로 확인할 수 있게 함.
- 변경:
  - `popupPreviewFallback.ts` 추가(`PREVIEW_FALLBACK`·`withPreviewFallback`, index export): PopupPreview가 실제로 읽는 최상위 표시 필드만 채우고 업무 값(기간·반복·표시 순서·대상)·content 기본값은 채우지 않음, state 값(null·false·0·'' 포함) 우선.
  - 신규 독립 샘플 ④ state를 미설정(키 생략) 기준으로 바꾸고 미리보기에 `withPreviewFallback` 사용. 가이드 실행기 `samplePopup`도 fallback 기준으로, proto 저장 비교 줄만 `protoPopup`(createDefaultPopup 기반).
  - `PopupScheduleFields` 노출 일정 요약 문구를 안내용으로(최종 노출은 서버 판단), 주석 "확정 정책" 표현 정리.
  - 가이드: 개요 탭과 그 전용 데이터(`DATA_OBJECTS`·`BOUNDARY_RULES`·`RELATED_DOCS`) 삭제, '예시' 탭 추가(`sample/IS063M02Sample` 렌더), 변환·유틸 목록·공지·최소 입력 표 갱신.
  - 문서: F 문서 F-1·F-3·F-4 진행 표시, A~E 문서 운영 빌드 완료 표시.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/popupPreviewFallback.ts, zero-rule-web/main/src/features/PopupcommonComponent/index.ts, zero-rule-web/main/src/features/PopupcommonComponent/PopupScheduleFields.tsx, zero-rule-web/main/src/features/PopupcommonComponent/sample/PopupIndependentSamples.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/PopupCommonGuide.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideRunners.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/GuideSavePartsTab.tsx, docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md, docs/design/20261030_PopupcommonComponent_독립재사용_필드추출_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0·변경 파일 eslint 오류 0, 운영 빌드(`next build`) 성공. 회귀 하네스 transform-64 77·common-sample-69 34·rgstpop-quiz-rule 11·preview-61 52·completion-ux-43 71·rich-text-49 60·image-preview 34·survey-rich-text-55 23건, `verify-popup-pick-fields` 25건 통과. 로컬 관리자 웹 — 가이드 탭(공지·프로세스·컴포넌트·독립 재사용·예시·변환·유틸·실습, 개요 없음), 예시 탭 IS063M02Sample(폼 생성·미리보기) 표시, 독립 샘플 ④ 미리보기·추출 결과(fallback 필드 없음), PopupPreview 실행기, 예외 0건.
- 상태: 커밋·원격 반영. 기존 샘플·RgstPop state 전환과 서버 항목은 후속.

## 2026-10-30-04 — WEB 표시 기본값 / SERVER 업무 정책 책임 분리 TODO 정의

- 이유: 공통 컴포넌트 계약(독립 재사용·선택 필드 추출)과 별도로, WEB 공통 컴포넌트는 입력·표시·미리보기를, 최종 기본값·검증·저장 정합성은 서버가 맡는 책임 분리를 정의할 필요. 한 문서에 두면 서버 작업이 필요한 항목과 "서버/DB 변경 제외" 범위가 충돌해 문서를 나눔.
- 변경: `docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md` 추가 — 원칙·범위(서버 구현은 등록·수정 공통 JSON 검증 TODO로 연결, 서버 경로 proto 관리자 API / 3117 등록 경로 구분), F-1 WEB 책임(미리보기 fallback은 state에 넣지 않고 합성, 입력 단계 안내, 표시용 시뮬레이션, 미설정 표현 규칙 — 미설정 = 생략·null, 명시 = false·0·'', '' 의미는 필드별), F-2 SERVER 책임과 두 경로 현황 표, F-3 기존 구현 분류 초안(createDefaultPopup 기본값·toSaveRequestPopup 정규화·웹 검증·미리보기 문구 → UI 전용/proto 호환/서버 이관 후보)과 이행 원칙, F-4 WEB/SERVER 검증 구분. 독립 재사용 TODO에 분리 문서 링크, 정책 문서 P1을 "proto(RgstPop)만 toSaveRequest 기준, 그 밖의 화면은 pickPopupFields 값 그대로·각자 저장 경계"로 수정, 문서 색인 갱신.
- 주요 파일: docs/design/20261030_PopupcommonComponent_WEB표시기본값_SERVER정책_책임분리_TODO.md, docs/design/20261030_PopupcommonComponent_독립재사용_필드추출_TODO.md, docs/design/20261029_팝업JSON_가공_요청body_정책정리.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 문서 작업(코드 변경 없음). 현행 기술은 `popupEditorTransform.ts`(createDefaultPopup·toSaveRequestPopup)·`PopupScheduleFields.tsx`·`popupQuizRule.ts`·`SERVER_SAMPLE_FULL_JSON_API.md` §3·§10과 대조.
- 후속 확정: 미설정 표현 규칙(기본 키 생략, null은 명시적 초기화 의미를 갖되 현재는 3117 검증기와 같이 기본값 적용 대상으로 유지하고 초기화가 필요한 필드만 별도 계약, false·0은 그대로, ''는 필드별 — title 서버 오류·description 설명 없음·plainText 본문 없음/필수 여부는 유형별 서버 검증), F-3 분류 확정(창 크기·비율과 영상·오버레이 옵션 = WEB 미리보기 fallback/SERVER 기본값, 최소 창 크기·문항·퀴즈 = WEB 안내/SERVER 최종 검증, 게시 기간·반복 = WEB 입력/SERVER 정책·검증, URL 보정 = WEB 미리보기 편의/SERVER 정규화, 유형별 content 필터링 = SERVER 최종 정합성, 노출·완료 판정 = SERVER 정책/WEB 시뮬레이션, 날짜 ISO = proto 호환). 신규 독립 화면부터 적용하고 RgstPop은 서버 대응 구현 후 점진 전환. `withPreviewFallback()`은 미리보기 렌더에 필요한 필드만 합성(업무 값 제외) 조건 추가.
- 상태: 커밋·원격 반영. 정책 확정, WEB 이행 1단계는 2026-10-30-05, 서버 연결 미실행.

## 2026-10-30-03 — PopupcommonComponent 독립 재사용·선택 필드 추출

- 이유: 공통 모듈을 특정 테이블(3111/3117 포함)·API·저장 요청 형식과 관계없이 여러 업무 화면에서 쓰도록 컴포넌트 입출력을 독립화하고, 범용 선택 필드 추출을 proto 저장 변환(`toSaveRequestPopup`)과 분리.
- 변경:
  - `PopupScheduleFields`: 일정 전용 `value: PopupScheduleValue`(periodMode·repeatDayOfWeek·displayTimes·displayStartAt·displayEndAt) 추가·타입 export, `showPeriod`로 게시 기간 입력(입력란 문자열 그대로 onChange, 직렬화는 부모). 기존 `popup` prop은 호환용 유지(등록 화면 호출부 변경 없음).
  - `pickPopupFields`: `topLevelKeys` 추가(content·questions 제외 최상위 키). 키 판단을 own property 기준으로 바꿔 값이 undefined여도 키가 있으면 보존(2026-10-30-02의 "undefined 값 제외"에서 변경), 결과 타입을 `Partial<Pick<…>>`로 실제 동작과 맞춤, 입력은 부분 객체도 허용. 값 그대로·얕은 복사·변환 없음 원칙을 주석에 명시.
  - 서버 없는 샘플 `sample/PopupIndependentSamples.tsx` 4종(일정만 / RichText + content 일부 / 문항 일부 / 세 영역 조합 + 미리보기)과 붙이는 코드.
  - 가이드: 'content·문항 가공' 탭을 '독립 재사용·필드 추출'로 개편(원칙, 컴포넌트 최소 입력·출력 표, pickPopupFields 규칙·키 표, 샘플, 실행기), 프로세스 ⑩·컴포넌트 탭 PopupScheduleFields props·변환·유틸 목록·공지 갱신, 실행기 일정 입력을 value prop으로.
  - 문서: TODO `docs/design/20261030_PopupcommonComponent_독립재사용_필드추출_TODO.md`(진행 기록 포함), 정책 문서 상태 줄, `ADMIN_POPUP_EDITOR_TRANSFORM.md` 5-1, 문서 색인.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/PopupScheduleFields.tsx, zero-rule-web/main/src/features/PopupcommonComponent/popupEditorTransform.ts, zero-rule-web/main/src/features/PopupcommonComponent/index.ts, zero-rule-web/main/src/features/PopupcommonComponent/sample/PopupIndependentSamples.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/GuideSavePartsTab.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideRunners.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/PopupCommonGuide.tsx, zero-rule-web/main/src/features/PopupcommonComponent/__typetests__/pickPopupFields.typetest.ts, scripts/verify-popup-pick-fields.cjs, docs/design/20261030_PopupcommonComponent_독립재사용_필드추출_TODO.md, docs/design/20261029_팝업JSON_가공_요청body_정책정리.md, docs/interfaces/ADMIN_POPUP_EDITOR_TRANSFORM.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: `verify-popup-pick-fields` 25건(영역별 단독·조합, 미지정·빈 배열·누락 키, null·false·0·빈 문자열·undefined 키 보존, 문항 순서 유지, 원본 동결 객체 불변, 결과 컨테이너 새 객체·중첩 값 참조, options 참조, 부분 객체), 변이 확인(own property 판단을 `!== undefined`로 바꾸면 실패). 웹 `tsc` 0(타입 테스트 포함: 고르지 않은 키·content/questions를 topLevelKeys로·없는 키 오류), 변경 파일 eslint 오류 0. 회귀 하네스 transform-64 77·common-sample-69 32·rgstpop-quiz-rule 11·preview-61 52·completion-ux-43 71·rich-text-49 60건 통과. 로컬 관리자 웹 — 신규 등록 노출 일정 스위치(legacy popup prop) 동작, 가이드 샘플 ① 요일 토글 → 결과 갱신·② 본문 입력 → plainText 반영·④ 미리보기 표시, 실행기 결과(빈 문자열·0 보존), 예외 0건.
- 후속 보완(샘플 저장 값): 샘플 화면이 입력하지 않는 proto 저장 값(게시 기간·노출 일정·표시 순서·활성·대상 그룹)이 `toSaveRequest`를 거쳐 기본값으로 실리던 문제를 정리. `popupSampleData.ts`에 `toSampleScreenValues`(= `pickPopupFields`, 화면 입력 필드만: popupId·popupType·title·width·height·showLater, 문항형은 passingScore·questions, content는 유형별 화면 입력 키) 추가, `IS063M02Sample`·`PopupListSample` 저장 표시를 이 값으로 변경(`toSaveRequest` 미사용, 미리보기용 state는 그대로), 주석·`POPUP_FRONT_SAMPLE_HANDOVER.md`·`ADMIN_POPUP_PREVIEW_COMPONENTS.md` 갱신. `verify-popup-common-sample-69`를 평평한 저장 값 기준으로 바꾸고 기간·일정·활성·대상 그룹 미포함 검사 2건 추가 — 34건 통과. 웹 `tsc` 0·eslint 0.
- 상태: 커밋·원격 반영. 운영 빌드는 2026-10-30-05에서 성공 확인. TODO 문서는 2026-10-30-01에 등록된 `20261030_PopupcommonComponent_독립재사용_필드추출_TODO.md`를 구현 결과로 갱신(파일명 유지, 병합 시 변경 이력 번호 01~04를 02~05로 조정).

## 2026-10-30-02 — content·questions 선택 필드 추출 공통 함수 pickPopupFields

- 이유: `AdminPopupDetail`에서 content와 questions의 필요한 key:value만 골라 다른 API 요청 데이터로 쓰는 공통 함수 필요(작업 범위: 신규 함수 1개 + export + 테스트, 기존 `toSaveRequestPopup`·RichText 변환·API 요청 구조 변경 없음).
- 변경: `popupEditorTransform.ts`에 `pickPopupFields(popup, { contentKeys?, questionKeys? })`·`PickPopupFieldsOptions`·`PickedPopupFields` 추가(`index.ts`의 기존 `export *`로 공통 export). content에서 contentKeys의 키만, 각 문항에서 questionKeys의 키만 골라 새 객체로 반환. 옵션에 준 영역(빈 배열 포함)만 결과에 넣고, undefined 값·없는 키는 제외(null은 유지), content·questions가 없으면 빈 값. 결과 타입은 옵션에 준 영역만 속성으로 가지며 문항은 `Pick<PopupQuestion, K>`, questionKeys는 `keyof PopupQuestion`으로 검사. 저장 정리는 하지 않으므로 저장 기준 값이 필요하면 `toSaveRequestPopup(popup)` 결과를 넘긴다(주석 명시). 테스트: `scripts/verify-popup-pick-fields.cjs`(Node, TypeScript 변환 후 실제 모듈 실행), 타입 테스트 `__typetests__/pickPopupFields.typetest.ts`(웹 type-check가 `@ts-expect-error`로 검사).
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/popupEditorTransform.ts, zero-rule-web/main/src/features/PopupcommonComponent/__typetests__/pickPopupFields.typetest.ts, scripts/verify-popup-pick-fields.cjs, version-history/CHANGELOG.md.
- 검증: `verify-popup-pick-fields` 16건 통과(content만·questions만·함께, 옵션 없음·빈 배열·없는 키·undefined/null·빈/누락 questions, 원본 동결 객체 불변·새 객체 반환, toSaveRequestPopup 결과와 함께 사용). 웹 `tsc` 0(타입 테스트 포함), 변경 파일 eslint 0. 타입 변이 확인: 결과 문항 타입을 `PopupQuestion[]`로 느슨하게 바꾸면 타입 테스트가 실패하고 원복 후 통과. 기존 저장 변환 회귀 `verify-popup-transform-64` 77건 통과.
- 후속 정리: 중복되던 `popupSaveParts.ts`(contentForSave·questionsForSave·flattenQuestions·nestQuestions)를 제거하고 pickPopupFields로 통일. 가이드 'content·문항 가공' 탭·프로세스 ⑩·변환·유틸 목록·공지, 정책 문서 P1~P3·프로세스, `ADMIN_POPUP_EDITOR_TRANSFORM.md` 5-1, 문서 색인을 pickPopupFields 기준으로 갱신.
- 상태: 커밋·원격 반영.

## 2026-10-29-19 — 팝업 JSON 가공·요청 body 생성 정책 정리

- 이유: 게시정보·대상자 등 다른 테이블 API 요청 body를 만드는 방식이 정해지지 않아 공통 함수 범위를 정하기 전에 정책 정리가 필요. 검토 결과 최상위 필드는 입력값 수준이고 어려운 부분은 content·문항뿐이라 범위를 그 두 곳으로 확정.
- 변경: `docs/design/20261029_팝업JSON_가공_요청body_정책정리.md` 추가 — 배경(3117 본체 JSON과 별도 컬럼·테이블), 범위 결정(최상위 key/value, active·targetGroups는 저장 요청 최상위, content·문항만 공통 함수), 정책 P1~P6(원천 저장 기준 값, 최상위 구조 분해·얕은 복사 주의, content·문항은 pickPopupFields 하나로 — 키 단일 출처·저장 기준 값 전달·서식 짝·임시 ID·유형별 필드·passingScore, 저장 호출 단위, 조회 복원, 공지), 프로세스, 할 일, 확인 필요 정보. 문서 색인(`docs/README.md`) 갱신.
- 주요 파일: docs/design/20261029_팝업JSON_가공_요청body_정책정리.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 문서 작업. 현재 상태 기술은 `popupEditorTransform.ts`(pickPopupFields)·`SERVER_SAMPLE_FULL_JSON_API.md` §3과 대조.
- 상태: 커밋·원격 반영. 폐쇄망 테이블 구조·저장 호출 단위 확인 대기.

## 2026-10-29-18 — 관리자 웹 PopupcommonComponent 가이드 화면 추가

- 이유: 팝업 공통 컴포넌트를 다른 화면·프로젝트에서 재사용할 수 있도록 컴포넌트별 값·변환·재사용 방법을 프로세스별로 설명하고, 추가 예정·변경·삭제 사항을 같은 화면에서 공지할 필요.
- 변경:
  - `features/PopupcommonComponent/guide/` 추가 — `PopupCommonGuide.tsx`(탭: 공지·개요·프로세스·컴포넌트·변환·유틸·실습), `guideData.ts`(경계 규칙, 주고받는 객체 4종, 프로세스 9종, 공개 컴포넌트 9종의 props·출력·값·재사용·예시, 변환·유틸 함수 표, 관련 문서), `guideNotices.ts`(공지 데이터: 구분 추가·변경·삭제·추가 예정·안내, 상태, 영향 컴포넌트, 사용하는 쪽 조치. 최근 14일 NEW 표시). 공지는 코드 파일로 관리하며 서버·DB를 쓰지 않음.
  - 실습 탭은 실제 `createDefaultPopup`·`changePopupType`·`PopupRichTextEditor`·`toSaveRequest`·`InlinePopupPreview`·`PopupPreviewDialog`를 호출해 편집값과 저장 요청 JSON, 저장 시 빠지는 content 키를 보여 줌(서버 미전송).
  - `scene-router.tsx`에 `/popup-common-guide` 등록, 직접 접근용 `pages/popup-common-guide.tsx`.
  - 메뉴: `db/oracle/20_popup_common_guide_menu_oracle.sql`(페이지·NAV 항목, 멱등) 추가.
  - 문서: `db/oracle/README.md` 20 절, `docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md` 가이드 행·설명.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/guide/PopupCommonGuide.tsx, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideData.ts, zero-rule-web/main/src/features/PopupcommonComponent/guide/guideNotices.ts, zero-rule-web/main/src/scene/scene-router.tsx, zero-rule-web/main/pages/popup-common-guide.tsx, db/oracle/20_popup_common_guide_menu_oracle.sql, db/oracle/README.md, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 0·변경 파일 eslint 오류 0. 원격 개발 DB에 20 스크립트 실행 — 페이지 1(page_key 27)·NAV 항목 2. 로컬 관리자 웹(원격 개발 DB) master 로그인 후 사이드바 '팝업 관리 > PopupcommonComponent 가이드'로 열림, 6개 탭 표시, 공지 7건·NEW 표시, 컴포넌트 상세(PopupQuestionEditor props·import 예시), 실습 탭 본문 입력이 저장 요청 plainText에 반영·빠진 키 안내, 유형 이미지로 변경 시 저장 요청 content가 IMAGE 키만 남음, 예외 0건.
- 후속 보완(가독성): 브라우저 기본 monospace가 가늘고 넓게 보여 코드 글꼴을 Consolas·D2Coding 계열로 지정하고 본문 안 코드는 배경 있는 조각으로 표시. 본문 최대 폭 1120px, 글자 14~15px·줄 간격 1.7~1.8, 구획 제목 강조선. 개요 전체 흐름을 텍스트 화살표 그림에서 3단 상자 흐름으로, 주고받는 객체를 표에서 항목 목록으로, 프로세스를 단계 타임라인 + 오른쪽 '부모 화면이 하는 일' 상자와 상단 바로가기 칩으로, 변환·유틸을 좁은 5열 표에서 파일별 목록(설명·입력 → 반환)으로, 공지를 구분 색 강조선·'사용하는 쪽에서 할 일' 상자로 변경. 버튼·토글 대문자 변환 해제. 실화면 6개 탭 캡처와 실습 동작(본문 → plainText 반영, 유형 변경 시 키 정리) 재확인, 예외 0건.
- 후속 보완(content·문항 가공·코드 실행기): 다른 테이블 API 요청 데이터 생성 정책(2026-10-29-19)에 따라 최상위 필드는 `toSaveRequest` 결과에서 key/value로 꺼내고 content·문항만 공통 함수로 처리. 공통 함수는 2026-10-30-02 `pickPopupFields`로 통일(중간 안 `popupDataset.ts`·`popupSaveParts.ts`는 제거). content 키 표를 위해 `popupEditorTransform`의 `COMMON_CONTENT_KEYS`·`CONTENT_KEYS_BY_TYPE`를 읽기 전용으로 내보냄. 가이드에 'content·문항 가공' 탭(최상위 key/value 원칙, pickPopupFields 사용법, 실제 상수로 그리는 content 키 표, 문항 필드, pickPopupFields 실행기)과 프로세스 ⑩ 추가. 컴포넌트 탭을 가로 선택 + 설명 | 코드 실행기(INPUT JSON 편집 → 실행 결과에 실제 컴포넌트 → OUTPUT 콜백 값, Ctrl+Enter, 잘못된 입력은 오류 경계로 표시) 배치로 변경, 컴포넌트 8종 실행기(`guideRunners.tsx`, PopupRichTextMenu는 안내). 변환·유틸 목록·공지 갱신, `ADMIN_POPUP_EDITOR_TRANSFORM.md` 5-1 절. 검증: `tsc` 0·변경 파일 eslint 0, 로컬 관리자 웹 실화면 — 컴포넌트 탭 PopupRichTextEditor 실행기 입력 시 OUTPUT onChange 반영·입력 JSON 변경 후 실행 시 재마운트. 'content·문항 가공' 탭 pickPopupFields 실행기 — 편집값 그대로는 content에 다른 유형 키(plainText) 포함, toSaveRequestPopup 결과를 넘기면 SURVEY 키만, 문항은 고른 필드만(값 없는 minSelections 생략) 확인, 예외 0건.
- 상태: 커밋·원격 반영. 운영 빌드(`next build`)는 2026-10-30-05에서 성공 확인.

## 2026-10-29-17 — footerAction CLOSE 표시 이름 닫기 → 확인

- 이유: 하단 버튼 동작 CLOSE의 표시 이름을 "확인"으로 변경하기로 확정(값·동작은 그대로 닫기).
- 변경: WPF `FooterCloseButton` 기본 문구·`ApplyOptions` 문구, `PopupFooterAction` 주석. 관리자 웹 미리보기 하단 버튼, 편집 Dialog·공통 샘플 편집기·IS063M02 샘플의 푸터 동작 선택지 CLOSE 표시, VIDEO 완료 비율 안내 문구("확인 버튼이 비활성"). 보조 닫기 버튼(QUIZ 미달·VIDEO+QUIZ 재생 실패)과 Dialog 닫기 버튼은 CLOSE 동작이 아니므로 "닫기" 유지. 인터페이스 계약 3.7 보완 기록·§6.3·8 Footer 설명, MINIMAL·ALL 명세 FooterAction 행·Footer 버튼 이름, 옵션·사용자 가이드 갱신. 하네스 `verify-completion-ux-43`(VIDEO 주 버튼)·`verify-image-preview` 버튼 문구 기대값 변경.
- 주요 파일: popup-frameWork/Popup/Views/Windows/PopupWindow.xaml(.cs), popup-frameWork/Popup/Models/PopupOptions.cs, zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx, zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, zero-rule-web/main/src/features/PopupcommonComponent/sample/PopupSampleEditor.tsx, zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02Sample.tsx, zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02.tsx, scripts/verify-completion-ux-43.cjs, scripts/verify-image-preview.cjs, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/interfaces/WPF_POPUP_MINIMAL_SPEC.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/POPUP_OPTION_GUIDE.md, docs/POPUP_USER_OPTION_GUIDE.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 오류 0, `PopupWindowTests` 414건·`ApiDemoTests` 70건 통과. 웹 `tsc` 0, 하네스 completion-ux-43 71·preview-61 52·common-sample-69 32·image-preview 34·transform-64 77·rgstpop-quiz-rule 11건 통과. 로컬 관리자 웹 master 로그인 후 팝업 신규 등록에서 푸터 동작 선택 "확인"·미리보기 하단 버튼 "확인" 확인.
- 상태: 커밋·원격 반영. 미실행: WPF 실행 화면 육안 확인, 인터페이스 계약 Word·PDF·Excel 재생성 미실행.
## 2026-10-30-01 — PopupcommonComponent 독립 재사용·선택적 필드 추출 TODO

- 이유: 공통 UI·데이터 변환을 특정 테이블/API의 저장 포맷에서 분리하고, 일정·RichText·questions를 다른 화면에서도 필요한 필드만 사용하도록 재사용성 개선 계획 정리.
- 변경: 컴포넌트 value/onChange 독립화, topLevel/content/questions 각각 선택하는 pickPopupFields, 원본값 보존·얕은 복사, proto 전용 toSaveRequest 불변, API 비종속 샘플·Guide 연계, 회귀 검증 기준을 설계 TODO에 작성하고 문서 색인 추가.
- 주요 파일: docs/design/20261030_PopupcommonComponent_독립재사용_필드추출_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 기존 popupEditorTransform.ts의 proto 저장 변환 책임과 관련 인계 문서 정적 확인. 빌드·기능 테스트 미실행.
- 상태: TODO 등록 완료, 원격 반영. 구현은 2026-10-30-02·03, WEB/SERVER 책임 분리(F절)는 별도 문서로 분리(2026-10-30-04).
- 후속 보완(2026-10-30): WEB은 입력/UI 초기값·미리보기 전용 fallback 및 안내 검증, SERVER는 업무 정책·누락값 기본값·최종 타입/범위 검증·정규화/저장을 담당하는 경계를 F절에 정의. 기존 proto 호환 함수는 즉시 제거하지 않고 정책 이관 후보만 분류하도록 명시. 구현·연동 테스트 미실행.

## 2026-10-29-16 — TEXT 강조 문구(highlightText·showHighlight) 삭제

- 이유: TEXT 팝업에서 강조 문구를 사용하지 않기로 확정해 WPF·관리자 웹 표시·편집과 계약에서 제거.
- 변경:
  - WPF: `TextPopupView` 강조 영역·생성자 인자, `TextPopupContentDto.HighlightText`·`ShowHighlight`, `PopupFactory` 전달, Demo TEXT 시연 데이터·Demo JSON Validator 기본값·옵션 편집기 라벨 삭제. 서버 JSON에 키가 남아 있어도 무시.
  - 관리자 웹: 편집 Dialog '강조 문구' 입력란·'강조 문구 사용' 스위치, 미리보기 강조 영역, `popupEditorTransform` 기본값·TEXT 저장 키 목록(저장 시 기존 값도 보내지 않음), 샘플 기본 데이터 삭제.
  - 서버 인계 샘플: 3111 단건 응답 TEXT 기본값, 3117 기본값 규칙·YAML에서 삭제. 샘플 INSERT SQL·relay 테스트 응답·`db/oracle/02` 샘플 데이터에서 키 제거. 운영 경로는 CONTENT_OPTIONS를 그대로 전달하는 구조라 코드 변경 없음, DB DDL 변경 없음.
  - 테스트: 일반 content 옵션 예시로 쓰던 `showHighlight`를 `showBottomDescription`으로 교체(`PopupContentAssemblerTest`·`WpfPopupDatabaseTest`), 3111·3117 샘플 테스트에 삭제 키 미포함 검사 추가. `verify-popup-transform-64`는 분리 전 코드(legacy) 비교에서 두 키만 의도된 차이로 제외하고 저장 시 제거 검사 추가.
  - 문서: 인터페이스 계약 3.7 보완 기록·8.1 표·예제, MINIMAL·ALL 명세(4.1 TEXT 행 삭제·삭제 기록), 옵션 가이드·사용자 가이드, 3111·3117 인계 문서, 프런트 인계 문서, 비교 문서, `DTIY3117-register-defaults-full.txt`·`WPF-01-popup-types.json`·`api/examples/wpf-popups-response.json`, DB README·ERD 검토 메모. 과거 설계 문서와 적용된 `08` 보정 스크립트는 기록으로 유지.
- 주요 파일: popup-frameWork/Popup/Views/Contents/TextPopupView.xaml(.cs), popup-frameWork/Popup/Dtos/TextPopupContentDto.cs, popup-frameWork/Popup/Factories/PopupFactory.cs, popup-frameWork/Popup/Services/DemoPopupDataService.cs, popup-frameWork/Popup/DemoJsonValidator.cs, popup-frameWork/Popup/DemoOptionsWindow.Fields.cs, zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx, zero-rule-web/main/src/features/PopupcommonComponent/popupEditorTransform.ts, zero-rule-web/main/src/features/PopupcommonComponent/sample/popupSampleData.ts, zero-rule-server/service/core/src/main/java/server/service/core/popup/sample/PopupSingleResponseAssembler.java, zero-rule-server/service/core/src/main/java/server/service/core/popup/sample/fulljson/PopupFullJsonDefaults.java, zero-rule-server/service/core/src/main/resources/popup/sample/popup-full-json-defaults.yml, scripts/verify-popup-transform-64.cjs, scripts/verify-popup-transform-64-entry.tsx, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/interfaces/WPF_POPUP_MINIMAL_SPEC.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md, version-history/CHANGELOG.md 외 테스트·예제·문서.
- 검증: WPF 빌드 오류 0, `PopupWindowTests` 414건·`ApiDemoTests` 70건 통과(`RichTextTests`는 기존 경로 참조 실패로 미실행 상태 동일). 웹 `tsc` 0·eslint 오류 0, 하네스 transform-64 77건·preview-61 52건·common-sample-69 32건·completion-ux-43 71건 통과. 서버 popup 테스트(service:core·web:api) 224건 통과·건너뜀 7(DB 연결 필요). 로컬 관리자 웹 master 로그인 후 팝업 편집 Dialog에 강조 문구 입력·스위치 없음 확인. JSON 예제 2개 파싱 확인.
- 상태: 커밋·원격 반영. 미실행: WPF Demo 실행 화면 육안 확인, 인터페이스 계약 Word·PDF·Excel 산출물 재생성, 원격 개발 DB 기존 행의 CONTENT_OPTIONS 키 정리(표시·저장 경로에서 무시하므로 필수 아님).

## 2026-10-29-15 — 팝업 Header 로고 흰 글자·관리자 미리보기 Header 검정

- 이유: WPF Header는 검은 배경인데 고정 로고(CLOVER)의 글자가 검은색이라 심볼만 보였고, 관리자 웹 미리보기 Header는 흰색이라 WPF와 외형이 달랐음(설계 25 Header 정합성 보완).
- 변경: 기본 로고의 검은 글자 픽셀만 흰색으로 바꾼 그림으로 WPF `Resources/HeaderLogo.png`와 미리보기 사본 `public/images/popup-header-logo.png`를 함께 교체(투명도·심볼 색 유지, 2043×456 그대로). 미리보기 Header를 WPF `HeaderArea`·`PopupTitleText`와 같은 검은 배경·흰 제목으로 바꾸고 흰 Header용 구분선 제거. 비교 문서 Header 항목 갱신. MINIMAL·ALL 명세는 이미 "검은 배경·흰 제목·고정 로고"이며 옵션·계약 변경 없음. 별도 로고 이미지(`docs/interfaces/examples/hyundaiCi.*`)는 저장소에 넣지 않음(로컬·반입본 전용).
- 주요 파일: popup-frameWork/Popup/Resources/HeaderLogo.png, zero-rule-web/main/public/images/popup-header-logo.png, zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 오류 0. 하네스 verify-popup-preview-61 52건·verify-image-preview 34건·verify-popup-common-sample-69 32건 통과. 로컬 관리자 웹 master 로그인 후 팝업 신규 등록 미리보기 Header 검정·흰 제목·흰 글자 로고 확인.
- 상태: 커밋·원격 반영. WPF 실행 화면 확인은 미실행(리소스 이미지 교체만).

## 2026-10-29-14 — 관리자 웹 CKEditor 5 공통 엔진 전환(ckeditor5 49.0.1)

- 이유: 공통 에디터(CommonCKEditor·BbsCKEditor)와 팝업 서식 에디터(PopupRichTextEditor)가 패치가 끝난 온라인 빌더 커스텀 빌드(CKEditor 34.1.0)에 묶여 있고, 다른 엔진 출처가 섞이면 `ckeditor-duplicated-modules`가 나는 구조. 자료실 에디터의 `toolbarview-item-unavailable`·`widget-toolbar-no-items` 경고 해소 필요. 목표 버전은 GPL 조건이 44.3.0과 같고(47 LTS만 'GPL' 키 차단) 공식 지원 래퍼가 있는 `ckeditor5` 49.0.1 + `@ckeditor/ckeditor5-react` 12.0.0으로 재확정.
- 변경: `@cp949/ckeditor5-custom-build`·`@types/ckeditor__ckeditor5-core` 제거, `ckeditor5` ^49.0.1 추가, 래퍼 ^5.1.0 → ^12.0.0. 공통 엔진 `src/components/ckeditor/`(`ckeditorEngine.ts`: DecoupledEditor·플러그인·CSS·한국어 번역·`licenseKey: 'GPL'`, 화면별 `commonEditorConfig`·`popupRichEditorConfig` / `index.ts`: 래퍼 dynamic 컴포넌트·`loadCkeditorEngine()`) 추가. Common config는 커스텀 빌드 플러그인·툴바를 옮기고 LinkImage 추가·MediaEmbedToolbar 제외(경고 원인). PopupRich는 서식 본문 계약에 필요한 플러그인만 사용. 두 컴포넌트의 `require`·`@ts-nocheck` 제거. Common의 편집 영역 클래스(`CommonCKEditor-editor`·전달 className)를 뷰 루트에 실제로 붙임(이전 래퍼는 무시). PopupRich 서식 패널을 닫을 때 49의 포커스 처리로 선택 범위가 풀리던 문제를 선택 보관·복원으로 보완. 에디터를 띄우는 검증 하네스 5개에 엔진 별칭·CSS 로더(`scripts/verify-css-loader.cjs`)·포커스 에뮬레이션·확장 프로그램 오류 제외 추가, `verify-rich-text-49` 우클릭 위치를 선택 글자 위로 조정. TODO에 A-3 전수 조사·목표 버전 근거·구현 기록, 이식 문서 패키지 항목 갱신.
- 주요 파일: zero-rule-web/main/package.json, zero-rule-web/pnpm-lock.yaml, zero-rule-web/main/src/components/ckeditor/ckeditorEngine.ts, zero-rule-web/main/src/components/ckeditor/index.ts, zero-rule-web/main/src/components/CommonCKEditor.tsx, zero-rule-web/main/src/features/PopupcommonComponent/PopupRichTextEditor.tsx, zero-rule-web/main/src/features/PopupcommonComponent/popupRichText.ts, scripts/verify-css-loader.cjs, scripts/verify-rich-text-49.cjs, scripts/verify-survey-rich-text-55.cjs, scripts/verify-popup-transform-64.cjs, scripts/verify-rgstpop-quiz-rule.cjs, scripts/verify-popup-common-sample-69.cjs, docs/design/20261029_CKEditor5_전체통합_TODO.md, docs/interfaces/ADMIN_POPUP_EDITOR_TRANSFORM.md, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 오류 0, 변경 파일 eslint 오류 0, `next build`(webpack) 성공 — 엔진 청크 1개(`CKEDITOR_VERSION="49.0.1"`). 하네스 rich-text-49 60건·survey-rich-text-55 23건·popup-transform-64 77건·rgstpop-quiz-rule 11건·popup-common-sample-69 32건·completion-ux-43 71건 통과. 로컬 관리자 웹(로컬 서버 + 원격 개발 DB, Turbopack 개발 서버) master 로그인 후 Edge headless로 자료실 등록(툴바 분리·높이 동기화·한국어 UI·입력·굵게·실행 취소·표 삽입) → 같은 탭 팝업 등록 신규(서식 입력·미리보기·서식 패널 굵게·Esc 후 선택 유지) → 자료실 재마운트 입력 확인, 중복 모듈·라이선스·툴바 경고·예외 0건.
- 후속 보완(레이아웃): 49 기본 테마의 툴바·편집 영역 자체 테두리·둥근 모서리·포커스 그림자가 바깥 래퍼 테두리와 겹쳐 이중선·어긋남이 생김. PopupRichTextEditor·BbsCKEditor에서 CKEditor 테두리를 끄고 래퍼 테두리 하나로 맞춤, 포커스는 래퍼 테두리 색(`primary.main`)으로 표시. 팝업 서식 편집기는 안쪽 툴바·편집 영역 배경이 바깥 둥근 테두리 모서리를 덮지 않게 안쪽 곡률 3px로 맞춤(툴바 드롭다운이 잘리므로 overflow: hidden 미사용)(주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/PopupRichTextEditor.tsx, zero-rule-web/main/src/components/BbsCKEditor.tsx). 검증: `tsc` 0, eslint 오류 0, `verify-rich-text-49` 60건 통과, 로컬 관리자 웹 실화면에서 팝업 등록 서식 편집기·자료실 에디터 단일 테두리 확인.
- 상태: 커밋·원격 반영. 미실행: 한글 IME 조합 입력, 붙여넣기·SourceEditing·이미지 업로드 실조작, 게시판 저장 왕복, 폐쇄망 반입본 설치·실측. 49 기본 테마로 에디터 모양이 바뀜(legacy 테마 미적용), GPL 키 사용으로 편집 영역에 'Powered by CKEditor' 표시(MUI Dialog 안 편집기는 z-index 차이로 가려지고, 높이 50px·폭 350px 미만 편집 영역은 표시하지 않음).

## 2026-10-29-13 — 관리자 웹 메뉴 아이콘 MUI 전체 import 제거

- 이유: 개발 서버 화면 컴파일 모듈 27,681개 중 10,617개가 `@mui/icons-material` 전체였다. 사이드바가 쓰는 `MuiGenericIcon`의 `import * as icons`가 아이콘 1만여 개를 모든 화면 컴파일·번들에 넣어 폐쇄망 첫 컴파일 지연의 주원인이 됨.
- 변경: `MuiGenericIcon`을 실제 사용 아이콘 30개의 개별 경로 import 표로 교체(아이콘 선택 목록 `DEFAULT_ICON_LIST` 29개 + 원격 개발 DB `CLOVER_PAGE_SECTION`·`CLOVER_PAGE` 아이콘 값 중 목록 밖 `LocalPolice`). 등록되지 않은 이름은 그리지 않음(이전에는 undefined 컴포넌트 렌더링으로 화면 오류). `IconNames` 타입·`StringToMuiIcon` 사용처 변경 없음. 아이콘 추가 방법은 소스 주석에 기록.
- 주요 파일: zero-rule-web/main/src/components/StringToMuiIcon/MuiGenericIcon.tsx, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 오류 0, 변경 파일 eslint 오류 0. 개발 서버(Turbopack, 캐시 없음) `/` 첫 컴파일 15.4초 → 5.6초, `/pds/edit` 3.7초 → 1.1초. 운영 빌드(webpack) 성공, 컴파일 80초 → 46초, 화면별 First Load JS 1.9MB → 502kB. 로컬 관리자 웹(로컬 서버 + 원격 개발 DB) master 로그인 후 사이드바 메뉴 아이콘 전체 표시(LOCK관리 `LocalPolice` 포함) 확인.
- 후속 보완(누락 아이콘): `DEFAULT_ICON_LIST`는 29개가 아니라 37개였고, 표에서 `LightbulbCircle`·`Phone`·`PowerSettingsNew`·`QuestionMark`·`Search`·`Telegram`·`ThumbUp` 7개가 빠져 아이콘 선택 팝오버에서 해당 버튼이 빈 칸으로 보이고 선택 후 메뉴 아이콘도 그려지지 않았음. 7개를 개별 경로 import·표에 추가해 등록 아이콘 37개(선택 목록 37개 전부 포함, `LocalPolice`는 선택 목록에도 있음)(주요 파일: zero-rule-web/main/src/components/StringToMuiIcon/MuiGenericIcon.tsx). 검증: 웹 `tsc` 오류 0, 변경 파일 eslint 오류 0, 선택 목록 이름 전체가 표에 있는지 스크립트 대조(누락 0), 설치된 `@mui/icons-material`에 7개 모듈 존재 확인. 실화면 확인은 미실행.
- 상태: 커밋·원격 반영. 폐쇄망 DB에 위 37개 밖의 메뉴 아이콘 값이 있으면 해당 메뉴 아이콘이 비어 보이므로 반입 후 `CLOVER_PAGE_SECTION`·`CLOVER_PAGE`의 icon 값 확인 필요(미실행).

## 2026-10-29-12 — 관리자 웹 개발 서버 Turbopack 전환

- 이유: 폐쇄망에서 개발 서버 첫 컴파일이 오래 걸림. 캐시 없는 개발 서버 측정에서 webpack은 화면마다 20~30초(`/` 29.5초, `/pds/edit` 21초), Turbopack은 `/` 15.4초, `/pds/edit` 3.7초.
- 변경: `pnpm dev`를 `next dev --turbopack`으로 바꾸고 webpack 개발 서버는 `dev:webpack`으로 유지. `next.config.mjs`에 Turbopack SVG 규칙 추가(svgr 단독, `ReactComponent` 이름 내보내기). svgr + svg-url-loader 연결은 Turbopack 로더 실행기에서 svgr의 `this.fs.readFile`이 없어 실패하므로 SVG를 이미지 주소로 쓰던 `NotReady`는 public 경로 문자열로 변경. 운영 빌드(`next build`)는 기존 webpack 설정 그대로. `shell/start-dev.ps1` 설명 주석 갱신.
- 주요 파일: zero-rule-web/main/package.json, zero-rule-web/main/next.config.mjs, zero-rule-web/main/src/components/NotReady/NotReady.tsx, shell/start-dev.ps1, version-history/CHANGELOG.md.
- 검증: 웹 `tsc` 오류 0. 로컬 서버(원격 개발 DB) + Turbopack 개발 서버로 Edge headless 실화면 확인 — master 로그인, 사이드바 아이콘 표시, 팝업 등록 탭 → 신규 등록 다이얼로그 팝업 서식 에디터 입력·미리보기 반영, 클라이언트 라우팅으로 자료실 등록 CKEditor 입력·재진입, `ckeditor-duplicated-modules`·예외 없음(`CKEDITOR_VERSION` 34.1.0 유지). 운영 빌드(webpack) 성공. 실험으로 `next build --turbopack`도 `experimental.turbopackScopeHoisting: false` 조건에서 성공했으나 15.5 베타라 적용하지 않음.
- 상태: 커밋·원격 반영. 폐쇄망 PC 실측은 미실행. 자료실 CommonCKEditor에서 `toolbarview-item-unavailable`·`widget-toolbar-no-items` 경고가 나며 커스텀 빌드 설정 문제로 CKEditor 통합 TODO에서 다룸(번들러와 무관, webpack 대조는 미실행). Turbopack 개발 서버는 디스크 캐시가 정식 기능이 아니어서 재기동마다 다시 컴파일.

## 2026-10-29-11 — CKEditor5 통합 A-2 의존 트리·번들·중복 오류 재현 조사

- 이유: 공통 에디터와 팝업 서식 에디터를 같은 CKEditor 출처로 통일하기 전에 실제 설치 트리·운영 번들·로드 순서를 대조하고 `ckeditor-duplicated-modules` 발생 조건을 재현으로 확정할 필요. 목표 버전을 `ckeditor5` 44.3.0 + `@ckeditor/ckeditor5-react` 5.1.0으로 확정.
- 변경: TODO에 목표 버전과 A-2 결과 기록. lockfile 분석으로 개별 48.4.0 패키지 49개가 모두 `@types/ckeditor__ckeditor5-core` 경유 설치임을 확인. 소스의 CKEditor 로드 지점은 `CommonCKEditor.tsx`·`PopupRichTextEditor.tsx` 두 곳뿐(둘 다 커스텀 빌드). 운영 빌드의 엔진 청크는 34.1.0 한 개를 두 에디터가 공유해 현행 main은 중복 오류가 나지 않는 구조. React 래퍼 5.1.0은 `CKEDITOR_VERSION`을 읽기만 함. Edge headless 재현에서 같은 탭에 엔진 사본이 두 번 평가되면(커스텀 빌드↔개별 48.4.0 양방향, 같은 커스텀 빌드 이중 평가) 두 번째에서 오류 발생, 단일 번들 공유 시 에디터 2개 생성·입력 정상. 두 에디터를 같은 커밋에서 함께 전환해야 한다는 조건과 44.3.0 `licenseKey` 필수, 래퍼 5.1.0 유지 시 호환성 검증 항목으로 E 보완.
- 주요 파일: docs/design/20261029_CKEditor5_전체통합_TODO.md, version-history/CHANGELOG.md.
- 검증: `next build` 성공 후 청크 대조, lockfile 스크립트 분석, Edge headless 4개 시나리오 재현(재현 스크립트는 작업 폴더 밖 임시 경로, 저장소 미포함). 로컬 pnpm 7.29가 lockfile 9.0을 읽지 못해 `pnpm why`는 실패.
- 상태: 커밋·원격 반영. 개발 서버(HMR) 재현, 실제 앱 화면 이동 재현, 44.3.0 설치 후 `toolbarview-item-unavailable`·타이핑 불가 재현, 커스텀 빌드 플러그인 전수 조사는 미실행.

## 2026-10-29-10 — CKEditor5 Common·PopupRich 전체 통합 TODO 등록

- 이유: 공통·팝업 에디터의 CKEditor 의존성 통일 필요. 모듈 중복, 툴바 플러그인 경고, 전환 시 입력 불가 증상에 대한 원인 조사와 기능 회귀 방지 계획 수립.
- 변경: GitHub main 기준 Common과 PopupRich 모두 커스텀 빌드 require를 사용한다는 현행 사항을 반영. Common HTML 편집·포커스·링크 옵션·이벤트, Bbs 툴바 분리·높이 동기화, PopupRich textBlocks·서식 메뉴·들여쓰기를 상세 정리한 전체 통합 TODO와 문서 색인 추가.
- 주요 파일: docs/design/20261029_CKEditor5_전체통합_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 저장소 현행 소스 열람. 빌드·브라우저 재현·기능 테스트 미실행.
- 상태: TODO 문서 등록 완료. 실제 엔진 교체·의존성 제거·검증은 미착수.
- 후속 보완(2026-10-29): 설치본 조사에서 커스텀 빌드 내 34.1.0, React 래퍼 5.1.0, 타입 devDependency 경유 개별 48.4.0 설치가 확인됐다는 결과를 TODO A에 기록. React 래퍼 동반 업그레이드, 새 엔진 필수 설정·CSS 로드, 구형 타입 의존성 제거, 툴바 플러그인 대응, 팝업 등록↔게시판 양방향 이동 검증 추가. 조사 기록 기반 계획 보완이며 실제 엔진 전환·빌드 검증은 미실행.

프로젝트의 수정 내역과 검증 결과를 기록한다. 날짜는 한국 시간(KST)을 사용한다.

## 2026-10-29-09 — SURVEY 복수 선택 최소·최대 선택 수

- 이유: SURVEY 복수 선택 문항에서 응답자가 고를 수 있는 선택지 수를 관리자가 지정할 수 있어야 함. 최소·최대 모두 nullable(기본 제한 없음), QUIZ는 기존 정답 수 한도 유지, 서버 결과 수신은 선택 수를 거부하지 않음, 관리자 원본(DB)부터 WPF까지 적용으로 결정.
- 변경: DB `19_question_selection_limit_oracle.sql`(`POPUP_QUESTION.MIN_SELECTIONS`·`MAX_SELECTIONS` NUMBER(4) NULL, `CK_QUESTION_SELECTION_RANGE`)·`01` 스키마·README. 서버 엔티티·DTO(null이면 JSON 생략, 기존 생성자 유지)·Mapper INSERT/SELECT(QUIZ는 NULL 저장)·관리자 상세·WPF 응답(SURVEY 정답 제거 경로 포함) 전달·`PopupQuestionRules` 저장 검증(SURVEY 복수 선택만, 1~선택지 수, 최소 ≤ 최대)·3117 등록 검증기 동일 규칙. 관리자 웹 모델·편집기 최소/최대 입력과 저장 전 확인·미리보기 한도·최소 미달 제출 불가·안내 문구. WPF DTO·Factory·모델(`MaxSelections`는 QUIZ 정답 수 우선)·설문 화면 진행 문구·제출 가능 판정·제출 시 검증·안내 문구·Demo 샘플. 인터페이스 명세·ALL 명세·옵션 가이드 갱신(MINIMAL은 최초 제공 범위라 미변경).
- 주요 파일: db/oracle/19_question_selection_limit_oracle.sql, db/oracle/01_popup_schema_oracle.sql, db/oracle/README.md, zero-rule-server/domain/.../PopupQuestionEntity.java·PopupQuestionDto.java·wpf/WpfPopupItem.java, zero-rule-server/repo/core/.../PopupMapper.xml, zero-rule-server/service/core/.../PopupQuestionRules.java·PopupService.java·PopupSurveyRichText.java·sample/fulljson/PopupJsonValidator.java, zero-rule-web/sub/domain/src/model/PopupAdmin.ts, zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx·SurveyPreview.tsx·PopupPreview.tsx, popup-frameWork/Popup/Dtos/SurveyQuestionDto.cs·Factories/PopupFactory.cs·Models/SurveyQuestion.cs·Views/Contents/SurveyPopupView.xaml.cs·Services/DemoPopupDataService.cs, scripts/PopupWindowTests/Program.cs, scripts/verify-completion-ux-43.cjs, docs/design/20261029_SURVEY_복수선택_최소최대선택수_TODO.md, docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_POPUP_ALL_SPEC.md, docs/POPUP_OPTION_GUIDE.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 로컬 XE(꺼져 있던 OracleServiceXE 시작)에 19 적용 — 컬럼 2·제약 1, 재실행 SKIP. 서버 `gradlew test`(로컬 XE Oracle 포함) — 신규 `PopupQuestionRulesTest` 4건·`PopupJsonValidatorTest` 1건 통과, 실DB `PopupQuestionDatabaseTest` 통과, 실패 4건(`WpfPopupDatabaseTest` 2·`WpfApiOracleHttpTest` 2)은 변경 전 코드로도 동일 재현되는 로컬 데이터 의존 실패. 웹 tsc·eslint 오류 0, `verify-completion-ux-43` 71건(신규 6)·`verify-survey-rich-text-55` 23건 통과. WPF 빌드 경고·오류 0, `PopupWindowTests` 385건 통과(변경 전에도 실패하는 `CheckVideoQuizAspect60`만 실행 시 임시 제외 후 원복), `ApiDemoTests` 70건 통과, `RichTextTests`는 옮겨진 웹 파일 경로 참조로 기존 실패.
- 상태: 커밋·원격 반영. 원격 개발 DB는 당시 192.168.114.71:4004 TCP 연결 실패로 미적용이었고, 같은 날 후속으로 `apply-dev-db.ps1 19_question_selection_limit_oracle.sql` 실행(컬럼 2·제약 1 OK, 확인 쿼리 2·1). 관리자 웹 저장 → WPF 실화면 조작, Excel·Word·PDF 반영 미실행.

## 2026-10-29-08 — 20261029 폐쇄망 반입본 생성

- 이유: 20261022 반입 이후의 DTIY3117 전체 JSON 조회 샘플·등록 공통 검증 모듈(서버), 로그인 요청 키 lgonId·Demo JSON Validator(WPF), 관련 TODO·인계 문서를 폐쇄망에 반입하기 위해 새 반입본 필요. 관리자 웹·DB 스크립트 변경 없음.
- 변경: `scripts/export-offline-package.ps1`로 main을 깨끗한 worktree에서 꺼내 offline-export/20261029 생성(-VerifyBuild, 변경 요약 -NotesFile, 이 기록을 담은 CHANGELOG -UseWorkingChangelog). 처음 864de09로 Git 설치 파일 없이 생성한 뒤, Git for Windows 2.56.0.windows.4 x64 설치 파일(`Git-2.56.0.4-64-bit.exe`, 공식 GitHub 릴리스에서 받아 SHA-256 `4961a4a8…c2de80` 일치 확인)을 -GitInstallerPath로 동봉해 같은 날짜로 재생성(-Force).
- 주요 파일: offline-export/20261029(Git 제외), version-history/CHANGELOG.md.
- 결과: 서버 A 151·M 8·D 0, 웹 A 27·M 11·D 5(웹 baseline 대비 누적, 20261022 이후 웹 변경 없음), WPF 소스 95, 문서 154 파일. DELETE-SINCE-20260930.txt 누적 21개(20261022 이후 신규 삭제 0). README-IMPORT.md에 변경 요약과 서버 → WPF 적용 순서(관리자 웹·DB 변경 없음) 작성. 최종본 소스 커밋 d44f968(864de09 + 첫 생성 기록 커밋, 코드 차이 없음). TGZ 루트에 `Git-2.56.0.4-64-bit.exe` 포함, README-IMPORT.md에 Git 설치 안내·SHA-256 기재. 최종 TGZ 78,947,102바이트, SHA256 `2bbd871422bef5829364b0a65abc5dc0e7665f866c4c9d2ff6c195f5c2671efd`(Git 미동봉 첫 생성본 `edcc2a19…`는 재생성으로 대체).
- 검증: Git 설치 파일 SHA-256 스크립트 검증 통과, TAR 4개 파일 수 대조 통과, 반입본 3-popup-frameWork와 저장소 오프라인 NuGet만으로 restore·폴더형 publish·-SingleFile publish 성공(popupSample.exe 91,744,078바이트). 반입본 application-local.yml은 커밋 버전(개발 PC 영상 경로 미포함). 폐쇄망 기존 소스 병합·빌드·실행은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-10-29-07 — 등록·수정 공통 JSON 검증·기본값 생성 1단계(공통 모듈·3117 등록 샘플)

- 이유: 2026-10-29-05 TODO의 1단계로, 조회 단계 기본값 재조립 대신 등록·수정 단계에서 타입 오류를 차단하고 누락 선택값만 기본값으로 채운 전체 JSON을 저장하는 공통 모듈이 필요. 범위는 공통 모듈과 인계용 등록 샘플로 한정하고 기존 3111·3117 조회 경로는 변경하지 않기로 결정. 단일 등록 기본값은 3117 확정값(false)으로 명시 확정.
- 변경: `PopupJsonValidator`(오류 수집형 검증 + 누락/null 기본값 + 변경 이력 + 정책 버전, 멱등)와 결과 타입 `PopupJsonValidationResult`·`PopupJsonIssue`·`PopupJsonChange` 추가. 규칙·기본값은 `PopupFullJsonDefaults` 규칙 표·`popup-full-json-defaults.yml`을 공유하도록 `Rule.accepts`·`issueCode`·`describe` 추가(조회 샘플 동작 불변), 정규화 결과 키 순서를 조회 응답과 맞추려고 `OUTPUT_ORDER`를 패키지 공개로 변경. 인계용 `PopupFullJsonRegisterSampleService`(검증 오류 시 쓰기 0건, 통과 시 정규화 JSON 저장, 수정은 전체 교체)와 `PopupFullJsonRegisterSampleMapper`(DTIY3117 INSERT/UPDATE, CLOB 바인딩) 추가, `PopupFullJsonSampleConfig`에 Bean 등록. SURVEY 정답 키는 관리자 원본 왕복을 위해 저장 시 유지. 인계 문서 §10·TODO 체크·진행 기록·색인 갱신.
- 주요 파일: zero-rule-server/service/core/src/main/java/server/service/core/popup/sample/fulljson/PopupJsonValidator.java, PopupJsonValidationResult.java, PopupJsonIssue.java, PopupJsonChange.java, PopupFullJsonRegisterSampleService.java, PopupFullJsonDefaults.java, PopupFullJsonSampleService.java, PopupFullJsonSampleConfig.java, zero-rule-server/repo/core/src/main/java/server/repo/core/mapper/popup/sample/fulljson/PopupFullJsonRegisterSampleMapper.java, zero-rule-server/repo/core/src/main/resources/mappers/popup/sample/fulljson/PopupFullJsonRegisterSampleMapper.xml, 테스트 2종, docs/interfaces/SERVER_SAMPLE_FULL_JSON_API.md, docs/design/20261029_등록수정_공통JSON검증_기본값생성_3111직조회_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 로컬 `gradlew test` — `PopupJsonValidatorTest` 16건(유형별 최소 JSON 6종 정상·멱등, 확정 기본값, false/0 유지·null 보완, IMAGE 크기, `videoEnabled="videoEnabled"` 거절 재현, ENUM·범위 코드, 오류 수집, 구조 오류, 서버 소유 값·popupId, 원본 불변, 푸터, SURVEY 정답 유지, 중첩 문항, 등록 샘플 오류 시 쓰기 0건·수정 대상 없음)·`PopupFullJsonRegisterSampleMapperXmlTest` 3건 추가, 서버 전체 233건 실패 0·skip 11(Oracle 접속 정보가 필요한 기존 테스트). 실제 Oracle DTIY3117 INSERT/UPDATE(로컬·원격 개발 DB)는 접속 정보 미설정으로 미실행.
- 후속 보완: 유형별 기본값이 모두 채워진 전체 JSON 예시 텍스트 파일 `docs/interfaces/examples/DTIY3117-register-defaults-full.txt` 추가(TEXT·IMAGE·VIDEO·SURVEY·QUIZ·영상 QUIZ, POPU_BLTN_CN 저장 형태). 수기 작성이 아니라 `PopupJsonValidator` 정규화 결과로 생성하고, `PopupJsonDefaultsExampleFileTest`가 파일과 코드 기본값을 대조(기본값 변경 시 재생성 안내). 인계 문서 §10-2에 링크. 검증: 동기화 테스트 통과, service/core 161건 실패 0·skip 7.
- 상태: 커밋·원격 반영. 실제 관리자 저장 API 연결, 3117 조회 기본값 제거·기존 행 이행, 3111 저장 형식 결정, 등록→조회→WPF 왕복은 미완료.

## 2026-10-29-06 — 당일 반영분 정합성 점검 및 Demo JSON Validator 보완

- 이유: 2026-10-29-01~05 반영분 정합성 점검 중 Demo JSON Validator가 3117 서버 기본값(YAML)을 WPF 수신 모드에도 적용해 WPF DTO·ALL_SPEC 기본값과 어긋나고, 05 TODO의 재현 케이스(`content.videoEnabled="videoEnabled"`)를 PASS로 판정하는 문제 확인.
- 변경: 모드별 기본값 분리 — WPF 수신 모드는 WPF DTO 기본값(IMAGE·VIDEO `showDescription`, VIDEO `allowPlaybackRateChange`·`allowSeek` = true), 3117 저장 모드는 `popup-full-json-defaults.yml` 값(false) 유지. `sizeMode`는 WPF 수신 모드에서 `AUTO` 허용(PopupFactory 지원), 3117 모드는 FIXED/RATIO/FULLSCREEN. 3117 모드에서 서버 소유 `deliveryId`·`pollingIntervalSeconds`를 WARNING과 함께 보정 결과에서 제거(PopupFullJsonSampleService와 동일). content boolean·`defaultVolume` 명시값 타입 검사 추가(문자열 boolean ERROR). 전체 예시는 WPF 수신 계약 기준으로 생성하고 중복 ID 재지정 제거. ALL_SPEC 실행 항목에 JSON Validator 동작·한계 기재(MINIMAL_SPEC은 외부 제공 범위 변화 없어 미변경).
- 점검 결과: 05 TODO의 3111 Assembler(true)·3117 YAML(false) 기본값 차이 서술은 코드와 일치. 03 `scripts/export-offline-package.ps1` PowerShell 구문 파싱 오류 0건(실제 반입본 생성은 미실행). 당일 커밋은 모두 원격 반영 상태였고, `dev:` 커밋 일부(`Demo_JSON...`)는 TODO 번호 없이 작성됐으나 이미 푸시된 이력이라 재작성하지 않음.
- 주요 파일: popup-frameWork/Popup/DemoJsonValidator.cs, docs/interfaces/WPF_POPUP_ALL_SPEC.md, version-history/CHANGELOG.md.
- 검증: 로컬 `dotnet build Popup.csproj` 성공(경고 0·오류 0). Validator 소스를 컴파일한 임시 콘솔로 6개 유형 최소/전체 예시 WPF 모드 ERROR 0·PASS 확인, VIDEO `AUTO`(WPF 통과/3117 ERROR), 3117 모드 deliveryId 제거, `videoEnabled` 문자열 ERROR 확인. Validator 창 UI 수동 실행은 미수행.
- 상태: 커밋·원격 반영.

## 2026-10-29-05 — 등록·수정 공통 JSON 검증·기본값 생성 및 3111 직조회 전환 TODO

- 이유: 조회 단계의 기본값 재조립을 없애고 등록·수정 단계에서 타입 오류를 사전에 차단하여 WPF 수신 JSON의 정합성을 확보.
- 변경: 공통 Validator/Defaults 모듈, 엄격한 타입·필수값·ENUM·범위 검증, 누락/null 기본값, 경고·오류 구조화, 등록·수정 연결 및 3111 SingleResponseAssembler 호출 제거·3117 조회 보정 제거 계획을 문서화. 기존 3111/3117 기본값 충돌 해소·기등록 데이터 이행·동적 전달 식별자/인증/정답 보호 책임을 별도 확인하도록 명시.
- 주요 파일: docs/design/20261029_등록수정_공통JSON검증_기본값생성_3111직조회_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: main의 AGENTS.md, 3117 후속 TODO와 설계 정책 대조. 테스트·빌드·DB/API/WPF 연동 미실행.
- 상태: TODO 계획 등록 / 구현·검증 대기. 코드·SQL 수정 없음.

## 2026-10-29-04 — Demo JSON Validator 및 유형별 예시 창 추가

- 이유: Popup 전체 JSON 붙여넣기 검증 시 오류·누락 기본값 경고를 구분하고 유형별 작성 예시를 한 화면에서 확인할 필요.
- 변경: Demo 상단에 JSON Validator 진입 버튼 추가. 별도 창에서 WPF 수신/3117 저장 JSON 입력, Submit 로컬 검사, ERROR/WARNING/PASS 분류·필터, 경로별 항목 선택, 보정 JSON 보기·복사 및 예시 대화상자(유형별 최소/확장 JSON·복사·입력 적용) 지원. TEXT/IMAGE/VIDEO/SURVEY/QUIZ 및 영상 QUIZ를 구분하고 VIDEO_QUIZ 독립 타입은 사용하지 않음. 원본 입력은 보존하며 API/결과 큐를 호출하지 않음. 미리보기는 비활성(후속 구현).
- 주요 파일: popup-frameWork/Popup/DemoWindow.xaml, popup-frameWork/Popup/DemoWindow.JsonValidator.cs, popup-frameWork/Popup/DemoJsonValidator.cs, version-history/CHANGELOG.md.
- 검증: GitHub main 소스 및 화면 이벤트 정적 확인. Windows 빌드·실행·JSON 유형별 자동 테스트는 미실행. 현재 Validator는 계약 일부만 검사하며 모든 필드·채점·실제 렌더링을 보증하지 않음. 예시는 진단용 초안으로 계약 전체 필드 자동 생성과 대조 테스트는 후속 필요.
- 상태: 초기 UI/검증 기능 반영, 통합 검증·계약 보완 대기.

## 2026-10-29-03 — Git for Windows 설치파일 오프라인 반입 옵션 추가

- 이유: 폐쇄망 PC에서 사용할 Git for Windows 설치 프로그램을 기존 소스 반입 패키지에 선택적으로 동봉할 필요.
- 변경: `-GitInstallerPath`로 Git 2.56.0.windows.4 x64 EXE를 받으면 공식 SHA-256 검증 후 통합 TGZ 루트에 포함하고, 추출본 해시를 재검증하도록 확장. 반입 README에 버전·파일명·설치 안내를 추가. 기존 인자 미지정 동작과 WPF/MSI 구성은 유지.
- 주요 파일: scripts/export-offline-package.ps1, OFFLINE_WPF_BUILD.md, version-history/CHANGELOG.md.
- 검증: GitHub 공식 릴리스 파일명·해시 확인. Windows PowerShell에서 실제 스크립트 실행·설치파일 반입·TGZ 검증은 미수행.
- 상태: 스크립트·가이드 반영. 2026-10-29-08 반입본 생성에서 -GitInstallerPath 실제 실행·해시 검증·TGZ 동봉 확인(폐쇄망 PC 설치는 미실행).

## 2026-10-29-02 — MSI offline-export 신규 작업 폐기

- 이유: MSI 설치 패키지 offline-export 신규 추진 계획 종료.
- 변경: 20261029 MSI TODO 상태를 폐기로 변경하고 미완료 체크 항목을 활성 작업에서 제외. docs 색인도 폐기로 갱신. 기존 소스 반입용 `scripts/export-offline-package.ps1`, publish 절차 및 별도 백그라운드·결과 큐 TODO는 유지.
- 주요 파일: docs/design/20261029_MSI_offline-export_추가_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: GitHub main 문서 상태 확인. 코드·빌드·설치 검증 미수행(문서만 변경).
- 상태: 폐기 반영 / 별도 MSI 도구 선정·구현·설치 검증 진행하지 않음.

## 2026-10-29-01 — MSI 설치 패키지 offline-export 계획

- 이유: 인터넷 제한 PC/폐쇄망 배포에서 MSI와 명시적 필수 구성요소로 설치·실행을 재현할 절차가 필요.
- 변경: 현행 publish/MSI 확인, 지정 디렉터리 오프라인 산출 스크립트, .NET self-contained/WebView2 의존성, 앱·설정·자동 시작 패키징, 신규 PC 설치/실행/제거/재설치 검증 및 README TODO 추가. 제작 도구·CLI는 미정으로 유지하고 기존 자동 시작/큐 TODO와 범위 연결.
- 주요 파일: docs/design/20261029_MSI_offline-export_추가_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 요구 작업 6항목·완료 기준 및 상대 링크 대조, git diff --check 확인. 코드·스크립트 구현·MSI 생성·설치 검증 없음.
- 상태: 계획 문서 반영 / 구현 대기 / 커밋에 포함(커밋 직전 기록).

## 2026-10-28-03 — WPF 백그라운드 기본 실행·자동 시작·트레이 옵션 계획

- 이유: 기본 상주 UI를 없애고 로그인 자동 실행과 선택 트레이 실행을 분리할 필요.
- 변경: 트레이 없는 백그라운드 기본값, 로그인 자동 시작 기본값, --tray 선택, 환경변수 설정과 우선순위 제안, 사용자 해제 보존·종료·중복 실행·회귀 검증 TODO 및 문서 색인 추가.
- 주요 파일: docs/design/20261028_WPF_백그라운드기본_자동시작_TRAY옵션_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: TODO의 기본값·옵션 우선순위·미구현 상태 및 상대 링크 확인. 코드 구현·빌드·Windows 실행·레지스트리 변경 없음.
- 상태: 계획 문서 반영 / 구현 대기 / 커밋에 포함(커밋 직전 기록).

## 2026-10-28-02 — 결과 큐 메모리 전용 전환 계획

- 이유: VMware 환경의 로컬 쓰기 권한 제약으로 결과 큐 파일 영속화를 제거하고 프로세스 종료 시 미전송 유실을 수용하기로 결정.
- 변경: 결과 큐만 메모리 보관하도록 전 경로 디스크 접근 제거·단일 메모리 목록·전송/재시도/종결/동시성 유지·일반/API Demo 연결 분리 및 회귀 TODO 추가. 로그·WebView2·다른 파일은 범위 제외, 기존 큐 파일은 자동 삭제하지 않음. Trello 개발작업의 진행 확정 목록에 카드 등록(https://trello.com/c/s5pzEgeI).
- 주요 파일: docs/design/20261028_결과큐_메모리전용_파일접근제거_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: PopupResultQueue의 파일 IO·적재·종료·전송 경로 정적 확인, 문서 링크 및 git diff --check 확인. 코드 구현·빌드·VMware 실행은 미수행.
- 상태: 계획 문서·Trello 반영 / 구현 대기 / 커밋에 포함(커밋 직전 기록).

## 2026-10-28-01 — DTIY3117 사번 조회·최소 구성 후속 TODO

- 이유: 대상자 테이블 조인·인증 사번 사용 및 기본값 적용 책임을 등록 단계로 정리하고 결과 저장 생략 테스트의 범위를 명시할 필요.
- 변경: 3121 ENO JOIN·Mapper 매핑, RequestBody/popupId 입력 제거, @Service 구성·Default/Config/UserResolver 정리 조건, 기존 검증 보존, 관리자 왕복 범위·Orange CLOB 입력·결과 모의 응답·로컬 미전송 큐 확인 TODO 추가. 전일 문서에 대체 결정 안내와 색인 연결.
- 주요 파일: docs/design/20261028_DTIY3117_사번조회_최소구성_후속TODO.md, docs/design/20261027_DTIY3117_전체JSON_별도조회프로그램_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 대화 및 확인한 코드의 결과 DTO/큐 종결 조건 대조, 상대 링크·git diff --check 확인. Java/C#/SQL 구현·빌드·DB/API/WPF 실행 없음.
- 상태: 문서만 반영 / 구현·통합 검증 미완료 / 커밋에 포함(커밋 직전 기록).

## 2026-10-27-04 — 로그인 요청 키 lgonId 정합

- 이유: 폐쇄망은 로그인 API로 `p/api/ssoLogin`을 쓰며 요청 DTO의 사용자 식별 키가 `lgonId`라, WPF가 보내던 `logonId`와 맞지 않음(최소조회·로그인 연동 가이드 §4). 경로는 설정으로 바꿀 수 있어 키만 맞춤.
- 변경: WPF `WpfLoginRequestDto.LogonId`에 `[JsonPropertyName("lgonId")]` 지정(C# 내부 이름 유지), API Demo 기본 로그인 JSON·로그 표기·SSO 테스트 화면 라벨을 `lgonId`로 변경, API Demo 로그 사번 추출 키를 `lgonId`로 변경. 로컬 프로토타입 서버 `WpfLoginRequest`는 `@JsonProperty("lgonId")`로 받고 이전 키는 `@JsonAlias("logonId")`로 계속 받음. 계약서 §5.1·개정 기록, popup-frameWork README, 가이드 체크 갱신, Word·PDF 재생성. 응답 토큰 처리(`x-custom-authorization` 헤더)·만료 처리는 이번 범위가 아님.
- 주요 파일: popup-frameWork/Popup/Services/Auth/WpfLoginClient.cs, DemoWindow.Api.cs·DemoWindow.AuthTest.cs·DemoWindow.xaml·MainWindow.xaml.cs, scripts/ApiDemoTests/Program.cs, zero-rule-server/web/api/.../payload/popup/wpf/WpfLoginRequest.java·WpfAuthPrototypeControllerTest.java, docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_Popup_API_Interface_v3.7.docx·pdf, popup-frameWork/README.md, docs/design/20261027_DB조회_최소샘플_WPF로그인_연동_TODO_GUIDE.md, version-history/CHANGELOG.md.
- 검증: ApiDemoTests 70건(일반 모드 직렬화 `lgonId` 검사 신규, 모의 서버 수신 본문 `lgonId`), PopupWindowTests 403건, web/api 58건(`logonId` 별칭 로그인 테스트 신규, `lgonId` 로그인 후 사번 E1001 조회 확인) 통과. Word 재생성(표 46·제목 123), PDF 86쪽(직전 85쪽) 생성 — 페이지 렌더링 육안 확인은 미실행. 폐쇄망 `p/api/ssoLogin` 실제 호출·서버 DTO 바인딩은 미실행. ALL/MINIMAL 명세·Excel에는 로그인 키 표기가 없어 변경 없음.
- 상태: 커밋에 포함(커밋 직전 기록), 원격 반영.

## 2026-10-27-03 — DTIY3117 전체 JSON 단건 조회 샘플 구현

- 이유: 2026-10-27-02 계획에 따라 게시내용 CLOB의 popup 전체 JSON을 기존 WPF 단건 응답으로 돌려주는 별도 조회 프로그램이 필요. 기존 DTIY3111 샘플은 보존.
- 변경: `popup/sample/fulljson` 패키지에 조회 VO `PopupBulletinRow`, 매퍼 `PopupFullJsonSampleMapper`(POPU_ID 바인딩 조회, CLOB→String), `PopupFullJsonSampleService`(파싱 → popupId=DB 기준·불일치 거절, deliveryId·pollingIntervalSeconds 저장값 제거, 계약 외 최상위 키 제거, content 안 창·푸터 옵션 최상위 승격, 명시값 타입·ENUM·범위 검증, 기본값 전 필수 콘텐츠 검증, 누락/null 기본값, IMAGE 크기 미지정 유지·ORIGINAL 크기 필수, SURVEY·QUIZ SUBMIT, 영상 completionRatio 1.0·영상 QUIZ VIDEO 기본값 상속, SURVEY 정답 키 제거, 응답 키 순서 WpfPopupItem 기준, 테스트 deliveryId UUID), 3117 전용 기본값 `popup-full-json-defaults.yml`과 `PopupFullJsonDefaults`(기동 시 1회 로드, 키·타입·범위·footerAction·min/max 검증, 요청마다 깊은 복사), 조건부 Bean `PopupFullJsonSampleConfig`(`popup.sample.full-json.enabled`, 기본 false), API `POST /p/api/sample/wpf/popups/full-json/single?popupId=`와 전용 오류 핸들러(기존 WPF 오류 코드 재사용) 추가. 유형별 샘플 INSERT 6건(S17-*)과 인계 문서 작성, TODO 체크·진행 기록·문서 색인 갱신. 기존 3111 소스·SQL·경로·`PopupSampleException`은 변경 없음. WPF 응답 계약이 같아 ALL/MINIMAL 명세와 WPF 코드는 검토 후 변경하지 않음.
- 주요 파일: zero-rule-server/domain/.../popup/sample/fulljson/PopupBulletinRow.java, zero-rule-server/repo/core/.../popup/sample/fulljson/PopupFullJsonSampleMapper.java·mappers/popup/sample/fulljson/PopupFullJsonSampleMapper.xml, zero-rule-server/service/core/.../popup/sample/fulljson/(PopupFullJsonSampleService·PopupFullJsonDefaults·PopupFullJsonSampleConfig).java·resources/popup/sample/popup-full-json-defaults.yml, zero-rule-server/web/api/.../popup/sample/fulljson/(PopupFullJsonSampleController·PopupFullJsonSampleExceptionHandler).java, 테스트 3종·sample/full-json/DTIY3117_sample_insert_oracle.sql, docs/interfaces/SERVER_SAMPLE_FULL_JSON_API.md, docs/design/20261027_DTIY3117_전체JSON_별도조회프로그램_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 신규 22건(서비스 15·매퍼 XML 3·컨트롤러 4) 통과, service/core 144건(기존 DB 테스트 7건 건너뜀)·repo/core 7건·web/api 57건 전체 회귀 통과. 기본값 `allowSeek` true 변경·SURVEY `isCorrect` 제거 생략 변이를 각각 검출. 실제 Oracle DTIY3117 조회·DDL 대조, 서버 기동 후 HTTP 호출, API Demo·WPF 표시, 등록/수정·상세조회 왕복은 미실행.
- 상태: 커밋에 포함(커밋 직전 기록), 원격 반영. 실환경 검증 대기.

## 2026-10-27-02 — DTIY3117 전체 JSON 별도 조회 프로그램 계획

- 이유: 게시내용 CLOB 전체 JSON 조회 방식을 기존 DTIY3111 프로그램을 보존한 채 별도 추가할 필요.
- 변경: 사진 기반 DTIY3117 컬럼·미확인 사항, popup 전체 객체 저장 경계, 별도 Mapper/VO/Service/Controller/조립기, 기본값·문항·정답 처리, 관리자 저장/불러오기 및 WPF 검증 TODO 추가. 신규 URL과 API Demo 경로 설정은 미확정으로 유지.
- 주요 파일: docs/design/20261027_DTIY3117_전체JSON_별도조회프로그램_TODO.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 사진·대화 범위 대조, 문서 상대 링크 및 git diff --check 확인. Java/C#/SQL 구현·DB/API/WPF 실행 없음.
- 상태: 계획 문서 추가 / 구현 미착수 / 커밋에 포함(커밋 직전 기록). 기존 3111 프로그램 및 다른 작업의 변경 유지.

### 2026-10-27 후속 보완 — 3117 전용 기본값 설정 확정

- 이유: 신규 전체 JSON 조회에서 공통·유형별 기본값을 단일 설정으로 관리하고 적용 범위를 3117로 제한할 필요.
- 변경: 공통 기본값 표와 유형별 content 표 추가. IMAGE·VIDEO showDescription=false, VIDEO allowPlaybackRateChange/allowSeek=false 및 영상 QUIZ 상속 확정. 설정을 기동 시 읽고 3117 Service 내부에서만 누락/null을 보정하는 TODO로 조정. false/0·IMAGE 크기 미지정 보존과 설정 원본 불변 검증 추가.
- 주요 파일: docs/design/20261027_DTIY3117_전체JSON_별도조회프로그램_TODO.md, version-history/CHANGELOG.md.
- 검증: 확정값·서비스 내부 처리 방향 대조, git diff --check 확인. 실제 설정파일·Java/C# 구현 및 실행 검증 없음.
- 상태: TODO 후속 보완 / 커밋에 포함(커밋 직전 기록). 기존 3111 구현·기본값 변경 없음.

## 2026-10-27-01 — DB 조회 최소 샘플·WPF 로그인 연동 TODO 가이드

- 이유: 실환경 이식 중 중계 샘플의 불필요한 의존성과 실제 SSO 로그인 계약 차이를 확인해 최소 구성·검증 순서를 기록할 필요.
- 변경: DB Mapper/조회 VO/JSON 파싱/assembler 내부 파일 URL 구성, API Demo 실행·경로·요청 JSON, lgonId 요청 키·x-custom-authorization 응답 토큰·요청 인증 헤더 확인·만료 처리 TODO를 정리. 현장 적용 보고와 실행 미확인을 구분하고 문서 색인 연결.
- 주요 파일: docs/design/20261027_DB조회_최소샘플_WPF로그인_연동_TODO_GUIDE.md, docs/README.md, version-history/CHANGELOG.md.
- 검증: 대화·현장 코드/응답 화면 대조 및 문서 diff/상대 링크 확인. Java/C# 구현 변경·빌드·실제 DB/API/WPF 실행은 수행하지 않음.
- 상태: 가이드 문서 반영 / 통합 검증 미완료 / 커밋에 포함(커밋 직전 기록). 기존 다른 작업의 변경은 유지.

## 2026-10-22-29 — 20261022 폐쇄망 반입본 생성

- 이유: 20261018 반입 이후의 게시 일정(TODO52-1, DB 18)·설문·퀴즈 서식 저장(TODO55-3·4, DB 17)·퀴즈 점수 규칙·옵션 정리(TODO57~68)·공통 팝업 컴포넌트(TODO69)·서버 인계 샘플(TODO65·70·72)·정책 색인과 주석 정리(TODO71)를 폐쇄망에 반입하기 위해 새 반입본 필요. 서버·웹·WPF·문서가 모두 바뀌어 네 묶음을 모두 새로 만듦.
- 변경: 정비한 `scripts/export-offline-package.ps1`로 main c1acde9를 깨끗한 worktree에서 꺼내 offline-export/20261022 생성(-VerifyBuild, 변경 요약 -NotesFile, 이 기록을 담은 CHANGELOG -UseWorkingChangelog). 서버 A 128·M 8, 웹 A 27·M 11·D 5, WPF 소스 93, 문서 145 파일. DELETE-SINCE-20260930.txt 누적 21개(20261018 이후 새로 삭제 11개 — RgstPop 공통 폴더 이전분 등). README-IMPORT.md에 DB 17·18 → 서버 → 웹·WPF 순서와 20261018 이후 변경 요약 작성. 같은 날 먼저 만든 zip 형식 반입본은 형식이 달라 삭제 후 재생성.
- 주요 파일: offline-export/20261022/ (Git 제외), version-history/CHANGELOG.md.
- 검증: 반입본 3-popup-frameWork와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·폴더형 publish와 -SingleFile publish 성공(popupSample.exe 1개, 91,725,646바이트). 코드·설정 개인 PC 절대경로 검사, TAR 4개 파일 수·경로 대조, 제외 대상 누출 검사, TGZ 해제 후 TAR 체크섬 대조 통과. 반입본 application-local.yml은 커밋 버전. 폐쇄망 기존 소스 병합·빌드, 폐쇄망 DB 17·18 적용, 폐쇄망 PC 실행은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-10-22-28 — 폐쇄망 반입 스크립트 현행 반입 형식으로 정비

- 이유: `scripts/export-offline-package.ps1`이 초기 형식(A-docs·B-server·C-web·D-wpf, 묶음별 zip, 작업 트리 복사)으로 남아 있어, 2026-10-07 이후 반입본(번호 묶음·TAR·통합 TGZ·SHA256·삭제 목록, 깨끗한 사본 기준)과 형식이 달랐음. 실제 반입본은 Git 제외 보조 스크립트(.offline-verify/package-*·finalize-*)로 따로 정리하고 있었고, 작업 트리를 복사해 개발 PC 전용 미커밋 설정(application-local.yml)이 섞일 수 있었음.
- 변경: HEAD를 `.offline-verify/wt-<날짜>` worktree로 꺼내 그 사본에서 묶음을 만들도록 변경(미커밋 변경 미포함). 묶음 이름을 1-zero-rule-server·2-zero-rule-web·3-popup-frameWork·4-docs(선택 6-offline-packages)로 바꾸고 MockSso를 기본 포함(개인 launchSettings 제외). 누적 삭제 목록(DELETE-SINCE-20260930.txt)과 직전 반입본 이후 생겼다가 지워진 파일 구역 생성, 직전 반입본·기준 커밋 자동 인식. README-IMPORT.md 생성(묶음별 A/M/D·파일 수, 변경 요약 -NotesFile, 반입 절차), 묶음별 패치노트 -PatchNotesDir. 코드·설정 파일 개인 PC 절대경로 검사, 묶음별 TAR·파일 수·경로 대조·제외 대상 누출 검사, SHA256SUMS·SOURCE-SHA256SUMS, 통합 TGZ·체크섬과 해제 후 TAR 체크섬 대조, -VerifyBuild(20261006 NuGet 반입본만으로 폴더형·단일 EXE publish), -UseWorkingChangelog, -Force. zip 생성·-IncludeMockSso·-NoZip 제거. PowerShell 5.1에서 git 진행 메시지(stderr)를 오류로 처리하던 문제, git(UTF-8)·tar(CP949) 출력 인코딩 차이로 한글 경로가 깨질 수 있던 문제, -LiteralPath에서 -Include가 무시돼 문서까지 경로 검사하던 문제를 처리. OFFLINE_WPF_BUILD.md §4 사용법 갱신.
- 주요 파일: scripts/export-offline-package.ps1, OFFLINE_WPF_BUILD.md, version-history/CHANGELOG.md.
- 검증: 3988835 기준 시험 실행 — 서버 A 128·M 8, 웹 A 27·M 11·D 5, WPF 93, 문서 145 파일, TAR 4개 파일 수·경로 대조·누출 검사·TGZ 해제 후 체크섬 대조 통과. 반입본의 application-local.yml이 커밋 버전(`root: D:/popup-videos`)인 것 확인, MockSso launchSettings 미포함, 한글 파일명 TAR 대조 통과. -VerifyBuild는 반입본 생성 항목에서 실행.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-27 — TODO72 DTIY3111 사진 스키마 기준 단건 조회 샘플 구현

- 이유: 단건 조회 샘플의 가정 파일 컬럼·ID 길이·등록 필수값이 DTIY3111 사진 정의와 달라 인계 전에 SQL·VO·INSERT·문서를 사진 정의에 맞출 필요.
- 변경: VO에 이미지·영상 파일 경로/파일명과 첨부파일 ID 필드 분리, 매퍼 SELECT·resultMap을 IMG_FILE_PATH_CN·IMG_FILE_NM·VDO_FILE_PATH_CN·VDO_FILE_NM·APND_FILE_ID로 교체, DEL_YN 조건은 주석으로만 표시. 조립기는 IMAGE → 이미지 컬럼, VIDEO·영상+퀴즈 → 영상 컬럼으로 URL 생성(영상 없는 QUIZ 제외). FileUrlResolver는 파일명이 있어야 URL을 만들도록 계약을 정하고 첨부 ID 교체 지점 명시. 샘플 INSERT를 ID 10자·POPU_CNTN_NM·REG_USER_ID 'SAMPLE'·REG_DTTM SYSDATE로 바꾸고 DELETE를 샘플 ID 6건 IN으로 한정. 사진 정의 범위 검증·유형별 파일 컬럼 테스트 추가, 샘플 크기 테스트 정수화. 인계 문서 매핑표·기본값 역할·§3.2 길이·숫자·SQL·ID·응답 예시·교체 지점·검증 건수, TODO72 매핑표 표현·수정 대상(PopupPorts.java)·구현 결과, OCR 문서 반영 상태, 활성 작업 색인 갱신.
- 주요 파일: zero-rule-server/domain/.../popup/sample/PopupContentRow.java, zero-rule-server/repo/core/src/main/resources/mappers/popup/sample/PopupSingleQuerySampleMapper.xml, zero-rule-server/service/core/.../popup/sample/PopupPorts.java·PopupSingleResponseAssembler.java, zero-rule-server/service/core/src/test/resources/sample/single-query/DTIY3111_sample_insert_oracle.sql, PopupSingleQuerySampleTest.java, PopupSingleQuerySampleMapperXmlTest.java, docs/interfaces/SERVER_SAMPLE_SINGLE_QUERY_API.md·DTIY3111_SCHEMA_OCR.md, docs/design/72_DTIY3111_사진스키마_단건샘플정합성_TODO.md, docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test --offline` 191건 실패 0·skip 11(매퍼 XML 4건, 샘플 10건, 컨트롤러 3건 포함). 미실행: 실제 DTIY3111 대상 INSERT·SELECT, NUMBER(5) 스케일·BYTE/CHAR·DEFAULT·코드표 확인. 영상+퀴즈 videoUrl 필수 검증 누락·passingScore/completionRatio 원본 연결은 별도 보완 대상으로 미변경.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-26 — TODO72 파일 매핑·숫자 및 길이 검증 계획 보완

- 이유: 스키마 인계 계획에서 첨부 ID·파일 원본 선택·숫자 스케일·문자 길이 단위·등록 샘플 값의 기준을 구체화할 필요.
- 변경: APND_FILE_ID 미사용과 FileUrlResolver 교체 지점 추가, VO 이미지/영상 필드 분리 및 영상+퀴즈 영상 컬럼 사용·파일 우선순위 명시. 정수 크기 예시, NUMBER 스케일·BYTE/CHAR·DB 문자셋 확인, 삭제 필터 주석, REG_USER_ID=SAMPLE 계획 보완. 기존 푸시 커밋은 재작성하지 않고 후속 TODO 문서 커밋 제목에 dev: 규칙 적용.
- 주요 파일: docs/design/72_DTIY3111_사진스키마_단건샘플정합성_TODO.md, version-history/CHANGELOG.md.
- 검증: TODO72 체크 상태(근거 보관 1건 완료·구현 7건 미완료), 상대 링크 및 git diff --check 확인. 코드·SQL·DB·API 계약 변경 및 실행 검증 없음.
- 상태: 진행 프로세스 구체화 완료 / 구현 미착수. 문서 변경을 커밋에 포함(커밋 직전 기록).

## 2026-10-22-25 — TODO72 사진 스키마 기준 단건 조회 샘플 정합성 보완 계획

- 이유: DTIY3111 사진 정의와 샘플의 파일 컬럼·ID 길이·등록 필수값에 차이가 있어 인계 전 보완 범위와 근거를 기록할 필요.
- 변경: 사진의 20개 컬럼 OCR 문서 추가. TODO72에 실제 파일 컬럼 매핑·ID 10자·등록 필수값·기본값 책임·검증·인계 문서 동기화 계획과 서버 담당 범위를 정리. 문서/활성 작업 색인에 연결.
- 주요 파일: docs/design/72_DTIY3111_사진스키마_단건샘플정합성_TODO.md, docs/interfaces/DTIY3111_SCHEMA_OCR.md, docs/README.md, docs/policies/ACTIVE_TASKS.md, version-history/CHANGELOG.md.
- 검증: 사진 20개 컬럼과 OCR 대조, 신규 상대 링크·TODO 체크 상태·git diff --check 확인. SQL·Java·WPF 수정 및 실행 검증 없음.
- 상태: 진행 프로세스 구체화 완료 / 구현 미착수. 문서 변경을 커밋에 포함(커밋 직전 기록).

## 2026-10-22-24 — TODO65 단건 조회 샘플 유형별 INSERT SQL 추가

- 이유: 실테이블 단건 조회 샘플을 유형별로 바로 확인할 수 있도록 DTIY3111에 넣을 샘플 데이터가 필요.
- 변경: TEXT·IMAGE·VIDEO·SURVEY·QUIZ·영상+퀴즈 6건의 Oracle 11g INSERT 스크립트 추가(재실행용 DELETE, SET DEFINE OFF, 컬럼→응답 대응·미확인 교체 지점·문항 QuestionPort 안내 주석). 같은 파일을 읽어 유형별 응답 조립·IMAGE 파일 URL·창 옵션 이동·영상+퀴즈 completionRatio·문항 미연결 오류·CLOB 4000바이트 이하를 확인하는 테스트 추가. 인계 문서에 §4.1 유형별 샘플 INSERT와 파일 위치·검증 건수 반영.
- 주요 파일: zero-rule-server/service/core/src/test/resources/sample/single-query/DTIY3111_sample_insert_oracle.sql, zero-rule-server/service/core/src/test/java/server/service/core/popup/sample/PopupSingleQuerySampleTest.java, docs/interfaces/SERVER_SAMPLE_SINGLE_QUERY_API.md, version-history/CHANGELOG.md.
- 검증: `gradlew :service:core:test --offline --tests server.service.core.popup.sample.*` 8건 통과(신규 1건 포함). 미실행: 실제 DTIY3111 대상 INSERT·조회(테이블·확정 정의 미보유).
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-23 — TODO71 미완료 닫기 재노출 유예·강제종료 구분 정책 문서 보완

- 이유: 정합성 점검에서 재노출 유예가 LATER뿐 아니라 미완료 닫기에도 적용되는 것이 확인됐으나 정책 문서에는 LATER만 기재돼 있어, 미완료 닫기(CLOSED)와 결과가 남지 않는 강제종료를 구분해 정리할 필요.
- 변경: POL-10-03에 SURVEY·QUIZ·VIDEO의 미완료 CLOSED와 미완료 VIDEO_WATCHED도 완료·숨김을 바꾸지 않고 pollingIntervalSeconds 유예를 받는다는 점, 강제종료로 결과가 없으면 OPEN 전달 건이 유예 없이 같은 deliveryId로 다시 내려간다는 점 추가. POL-11-02 반복 유예 문구에 미완료 닫기 반영. CODE_CONSISTENCY.md 참고 항목을 반영 완료로 갱신. 코드 변경 없음.
- 주요 파일: docs/policies/POL-10.md, docs/policies/POL-11.md, docs/reviews/TODO71/CODE_CONSISTENCY.md, version-history/CHANGELOG.md.
- 검증: 근거 코드 대조(WpfResultProcessor.processOne의 completeDelivery 유예, WpfPopupService.getNextPopup의 OPEN 건 재사용, PopupManager Closing/Closed 결과 저장, PopupResultBuilder.BuildClosed 결과 분기). audit-policy-docs-71.py 810건 통과(링크 오류 0). 미실행: 실화면 강제종료 재현.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-22 — TODO71 전 파일 주석 정책 번호 반영 및 코드 정합성 점검

- 이유: 코드 주석이 내부 TODO·설계 번호를 근거로 하고 있어, 현행 정책 색인(docs/policies) 기준으로 주석을 통일하고 코드가 정책과 맞는지 점검할 필요.
- 변경: 팝업 관련 소스 243개 파일(WPF·서버 팝업/WPF/샘플·관리자 웹·scripts·db/oracle)의 주석에서 `[TODO..]`·`[설계 ..]`·`기준 N`·설계 절 번호를 `POL-xx-yy : 항목명` + 현재 동작 설명으로 대체하고, 클래스·컴포넌트·공개 진입점에 `■ / in / out / 설명` 머리 주석 적용. 사실과 달랐던 주석 10건 정정(GET→POST, resultType 5종, FIT_TO_IMAGE·ADAPTIVE 크기 기준, Demo QUIZ 거절, 환경 변수명, 매퍼 경로 등). Demo 상세옵션 안내 문구 3곳·WebView2 HTML 안 JS 주석 1곳의 내부 번호를 정책 번호로 교체. 주석 정리 중 빠졌던 공백 1곳(popupRichText.ts) 복원. 주석 외 코드 불변 검사 스크립트 `scripts/check-comment-only-71.py` 추가, 감사 스크립트에 진행 중 원본(TODO69) 후속 갱신 허용·UTF-8 읽기 보완. comments.csv 현 상태로 재작성(남은 218건은 문자열 리터럴 유지), 코드-정책 정합성 보고서 CODE_CONSISTENCY.md 작성, 정책 README·TODO71 갱신.
- 주요 파일: popup-frameWork/**, zero-rule-server/**(팝업·WPF·샘플), zero-rule-web/main/src/features/RgstPop/**·sub/domain(PopupAdmin·PopupAdminApi)·lib/popup-handle.ts·scene-router.tsx, scripts/**, db/oracle/*.sql, scripts/check-comment-only-71.py·audit-policy-docs-71.py, docs/reviews/TODO71/CODE_CONSISTENCY.md·comments.csv, docs/policies/README.md, docs/design/71_기존TODO_정책통폐합_정합성_주석정리_TODO.md, version-history/CHANGELOG.md.
- 검증: check-comment-only-71.py 243개 파일 일치(엄격 모드 240개 일치 + 의도한 문자열 변경 2개 파일, ps1 블록 주석은 diff 확인), audit-policy-docs-71.py 810건 통과. WPF Release 빌드 경고·오류 0, PopupWindowTests 403건, 서버 `gradlew test --offline` 187건 실패 0·skip 11, 웹 tsc·eslint 오류 0, 웹 검증 9종(49·55·61·image·64·43·template-picker·69·RgstPop 퀴즈 규칙) 통과. 코드-정책 어긋남 6건은 코드 미수정·결정 필요로 기록. 미실행: 실화면·원격 개발 DB·폐쇄망, Excel·Word·PDF(별도 진행).
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-21 — TODO69 퀴즈 점수 규칙 공통화 및 RgstPop 등록 화면 적용

- 이유: RgstPop은 전달 공통 컴포넌트를 검증하는 내부 테스트 화면이라, 전달 샘플(IS063M02)에 확정한 퀴즈 규칙을 같은 코드로 등록 화면에도 적용할 필요.
- 변경: 공통 `popupQuizRule.ts`(readQuizRule·withQuizRule·validateQuizRule·usePopupQuizRule)와 `PopupQuizRuleFields.tsx`(퀴즈유형·통과 기준 개수 입력) 추가, index.ts export. IS063M02 샘플의 중복 규칙 코드를 공통 모듈로 교체. RgstPop `PopupEditorDialog`에 퀴즈유형 입력·문항 1점 고정(배점·통과 점수 직접 입력 숨김)·규칙 적용값 미리보기/저장·유형 미선택·범위 밖 저장 거절 적용, 불러오기·템플릿 적용 시 통과 점수로 유형 복원. RgstPop 편집기를 가짜 관리자 API로 띄우는 검증 호스트 추가. 인계 가이드에 PopupQuizRuleFields 행 추가. 서버 저장 검증·WPF 채점·API 계약 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/popupQuizRule.ts·PopupQuizRuleFields.tsx·index.ts·sample/IS063M02Sample.tsx, zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, scripts/verify-rgstpop-quiz-rule(-entry), scripts/verify-popup-common-sample-69.cjs, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc·eslint 오류 0. 신규 verify-rgstpop-quiz-rule 11건(기존 배점 5점·통과 2 → 커트라인 2 복원·전 문항 1점 저장, 배점·통과 점수 입력 숨김, 만점 = 문항 수, 범위 밖 거절, 커트라인 1, 통과/실패 안내·N 저장, 통과 점수 없음 → 유형 미선택 거절). verify-popup-common-sample-69 32건 등 웹 검증 통과. 미실행: 실제 관리자 서버 연결 저장 왕복.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-20 — TODO69 공통 컴포넌트 주석 인계 형식·정책 번호 정리

- 이유: PopupcommonComponent는 외부 인계 대상이고 설계·TODO 번호는 내부 관리용이라, 받는 개발자가 번호 없이 이해하도록 주석을 정리하고 현행 정책 색인(docs/policies)과 연결할 필요.
- 변경: 공통 폴더·sample·RgstPop 컴포넌트의 주석만 수정. `[TODO..]`·`[설계 ..]`·설계 절 번호 등 내부 참조를 지우고 설명은 현재 동작 기준으로 다시 씀. 모든 export에 `정책번호 : 정책명`(docs/policies 항목명) 줄 + `■ 기능명 / - in / - out / - 무엇을 받아 무엇을 한다` 형식의 머리 주석(101개) 적용. 영어 주석 일부 한국어화. 인계 가이드 제목·본문의 TODO 번호 제거. RgstPop(내부 테스트 화면) 컴포넌트에도 같은 형식의 머리 주석을 추가(본문의 내부 TODO 참조는 유지).
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/**(index.ts·IS063M02Sample.tsx 제외 주석 변경), zero-rule-web/main/src/features/RgstPop/RgstPop.tsx·PopupTemplateDialog.tsx·PopupQuestionTemplatePicker.tsx, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, version-history/CHANGELOG.md.
- 검증: TypeScript printer(removeComments)로 HEAD와 작업본을 비교해 25개 파일 모두 주석 외 코드 변경 없음 확인. 공통 폴더 grep `TODO[0-9]|설계 ?[0-9]|\[설계|\[TODO` 0건. 웹 tsc 오류 0, eslint 오류 0, 웹 검증 9종(49·55·61·image·64·43·template-picker·69·RgstPop 퀴즈 규칙) 통과. 서버 샘플(TODO65·70) Java 주석의 내부 번호는 이번 범위 밖.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-19 — TODO71 Word PDF Excel 현행 계약 동기화

- 이유: 정책 통합 후 남은 생성 산출물을 현행 v3.7 Markdown 보완과 일치시킬 필요.
- 변경: Word 표지·헤더 동기화 날짜 및 생성 스크립트를 2026-10-22로 갱신, 현행 계약·MINIMAL·ALL을 포함한 Word와 PDF 재생성. Excel 기존 9개 시트 유지, minimumWidth/Height 300, 초기화 UI 삭제·취소선·SURVEY/QUIZ Blocks 필드·배점 1 기본값·IMAGE 크기 잔재 정정, TEXT 예시 취소선 추가. Markdown의 산출물 미반영 상태 갱신, Overlay 위치 오기 content.useBackgroundOverlay→popup.useBackgroundOverlay 정정. POL-06의 richText 객체 설명은 실제 계약의 평문 옆 Blocks 배열로 정정. TODO71·C10·POL-09에 동기화 완료와 실행 검증 잔여를 구분.
- 주요 파일: docs/interfaces/WPF_Popup_API_Interface_v3.7.docx·pdf, WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx, POPUP_INTERFACE_SPEC.md, scripts/export-interface-word.cjs, docs/policies/POL-06.md·POL-09.md, docs/reviews/TODO71/CONFLICTS.md, docs/design/71_기존TODO_정책통폐합_정합성_주석정리_TODO.md.
- 검증: Word 생성(46개 표·123개 제목) 및 LibreOffice 렌더 PDF 85쪽, 전체 페이지 배치·수정 페이지 확인. Excel Artifact Tool 편집·재계산·오류 검색 0, 변경 영역 렌더, OOXML 재읽기로 기존 시트 순서·기존 병합 보존, 기존 셀 삭제 0·미수정 RESULT_REQUEST/RESULT_RESPONSE 값 불변 확인. Word/PDF/XLSX의 최소 크기·서식 필드·ENUM 및 예시 JSON 대조. PDF는 동일 Word에서 출력. git diff --check 통과. 미실행: Microsoft Word/Excel 앱에서 직접 열기, WPF/서버/브라우저 실행, Oracle·폐쇄망 검증.
- 상태: 산출물 동기화 완료. 71-7 실환경 검증과 보류 정책 유지. 기능·API 계약·DB 변경 없음. 커밋에 포함(커밋 직전 기록).

## 2026-10-22-18 — TODO69 IS063M02 퀴즈 점수 규칙 확정 반영

- 이유: 퀴즈유형 → 점수 환산 규칙 확정(문항은 무조건 1점, 10문항 만점 10점, 7개 통과 = 7점)에 따라 샘플의 "확인 필요" 처리를 실제 규칙으로 교체.
- 변경: IS063M02 샘플에 퀴즈유형(만점 통과/커트라인 통과/통과·실패 제출)과 통과 기준 개수 입력 연결. `withQuizRule`이 미리보기·저장 값에 모든 문항 questionScore=1·isScored=true, passingScore(만점 = 문항 수, 커트라인·통과/실패 = N)를 적용하고, 불러온 퀴즈의 통과 점수로 유형을 복원. 유형 미선택·N 범위 밖 저장 거절. '통과/실패 제출'도 미달(실패)이면 제출 불가로 확정(현재 WPF 동작: 창 유지·재채점, 통과 시에만 SUBMITTED) — 후속 보완에서 경고를 동작 안내 문구로 변경. 공통 `PopupQuestionEditor`에 선택 props `fixedQuestionScore`·`hidePassingScore` 추가(기존 등록 화면 동작 변경 없음). 인계 가이드·이식 안내·TODO69 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/PopupQuestionEditor.tsx·sample/IS063M02Sample.tsx, scripts/verify-popup-common-sample-69.cjs, docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md·ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/design/69_PopupcommonComponent_공통화_샘플페이지_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc·eslint 오류 0. verify-popup-common-sample-69 32건(신규 점수 규칙 7건: 배점·통과 점수 입력 숨김, 불러온 커트라인 2 유지·전 문항 1점, 만점 = 문항 수, 커트라인 1, 문항 수 초과 거절, 통과/실패 안내), verify-survey-rich-text-55 23·verify-completion-ux-43 65·verify-popup-transform-64 77건 통과. 미실행: 실제 관리자 화면.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.
## 2026-10-22-17 — TODO71 정책 통합·원본 역추적·주석 정리

- 이유: 누적 설계의 대체·부분 폐기·미검증 상태를 현행 정책과 분리하고 Front/Server/WPF 인계 시 참조 기준을 명확히 할 필요.
- 변경: TODO01~70 전수 목록(현존 64개, 삭제·흡수/보류 번호 6개), Git 최초/최종 변경·체크 상태·대표 구현/계약·주/연관 정책 매핑, 요건/이력 색인 1,898행 작성. 기존 결정·코드·계약·DDL·CHANGELOG 및 저장소 Trello 대조 이력을 검토해 16개 정책/48개 경계 ID로 정리하고 대체·문구 충돌·정책 보류·산출물 미동기화 14건을 분리. 원본 TODO01~70의 내용·경로는 보존, 활성 작업 색인과 README 연결. 소스 주석 871행 분류(검색 결과 및 제거 이력 포함), 7개 파일의 계약 경계에 정책 ID 연결, 중복 완료 이력 문장 1개 제거. 기능·API·DB·기본값 변경 없음.
- 주요 파일: docs/policies/{README,ACTIVE_TASKS,POL-01~16}.md, docs/reviews/TODO71/{INVENTORY,CONFLICTS,LINKS}.md·inventory.json·requirements.csv·comments.csv, docs/design/71_기존TODO_정책통폐합_정합성_주석정리_TODO.md, docs/README.md, scripts/audit-policy-docs-71.py, WPF PopupRichText.cs·PopupResultQueue.cs, 웹 popupRichText.ts·popupRichTextFormat.ts·popupEditorTransform.ts, 서버 WpfNextPopupResponse.java·WpfResultResponse.java.
- 검증: `python3 scripts/audit-policy-docs-71.py` 통과 — 70개 번호/16개 정책/48개 ID·원본 불변·대표 근거 경로·주석 외 변경 줄 없음·신규 링크 오류 0 확인. 기존 docs Markdown 파일 링크 오류도 검사 범위 내 0. `git diff --check` 통과. WPF ALL/MINIMAL은 기능·계약 변경이 없어 내용 변경 없음. 미실행: WPF/웹/Java 빌드·동작 테스트, 실제 관리자 UI·Windows·Oracle·폐쇄망·현재 Trello 상태 조회, Word/PDF/Excel 재생성. 과거 테스트 수는 이번 수행 수로 재사용하지 않음.
- 병합 대조: 작업 중 반영된 `8f2346d`(TODO65·69·70 샘플 전체 옵션)는 보존. 샘플의 기본값 키 보완은 기존 정책 책임 경계를 바꾸지 않음을 관련 문서·diff로 확인. 전수 조사 기준 커밋은 원래 SHA로 유지.
- 상태: 71-1~6 정적 조사·문서 통합·색인·주석 정리 완료. 71-7 정적 검증 완료, 실환경·생성 산출물 대조는 미완료로 유지. 명시적 보류 정책 유지. 커밋에 포함(커밋 직전 기록).

## 2026-10-22-16 — TODO65·69·70 샘플 JSON 전체 옵션 포함

- 이유: 인계용 샘플은 응답·편집값 하나로 사용할 수 있는 옵션 전체를 확인할 수 있어야 해서, 저장된 값에 없던 옵션 키도 계약 기본값으로 채워 싣도록 보완.
- 변경: TODO65 `PopupSingleResponseAssembler`에 유형별 content 기본값 표(`CONTENT_DEFAULTS`, 명세 §8·WPF 콘텐츠 DTO와 같음)와 문항·선택지 선택 필드 기본값 추가, 폰트 크기·`hideDays`·`completionRatio`(VIDEO·영상+퀴즈 1.0)·`passingScore`(QUIZ) 키를 null 포함으로 항상 싣도록 변경. SURVEY 정답 키 제거, `footerLinkUrl`은 LINK_AND_CLOSE만(계약 유지). 필수 콘텐츠 검증을 기본값 적용 전으로 옮기고 TEXT 빈 plainText를 누락으로 판정. TODO70 mock 응답 `ok`·`survey`를 전체 옵션으로 확장하고 `image`·`video`·`quiz`·`video-quiz` 응답·시나리오 추가. TODO69 샘플 데이터에 `SAMPLE_FULL_CONTENT_OPTIONS`·`newSamplePopup()` 추가(실제 등록 화면 기본값 변경 없음). 서버 샘플 문서 2종·프론트 인계 가이드 갱신.
- 주요 파일: zero-rule-server/service/core/.../popup/sample/PopupSingleResponseAssembler.java·PopupSingleQuerySampleTest.java, zero-rule-server/web/api/src/test/.../sample/relay/MockBackendServer.java·PopupRelayIntegrationTest.java, web/api/src/test/resources/sample/relay/*.json, scripts/PopupWindowTests/Program.cs, zero-rule-web/main/src/features/PopupcommonComponent/sample/*, docs/interfaces/SERVER_SAMPLE_SINGLE_QUERY_API.md·SERVER_SAMPLE_BACKEND_RELAY_API.md·POPUP_FRONT_SAMPLE_HANDOVER.md, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test --offline` 186건 실패 0·skip 11(신규 전체 옵션 키 검사). web/api 중계 통합 10건(전체 옵션 응답 6종 무변환 전달). WPF PopupWindowTests 403건(6종 JSON WPF DTO 역직렬화·Factory 생성). 웹 tsc·eslint 오류 0, verify-popup-common-sample-69 25건 통과.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-15 — TODO65·69·70 샘플 인수인계 문서·주석 보강

- 이유: 샘플을 받는 개발자가 바로 사용·수정·실연동할 수 있도록 선언 이유·로직·조절 옵션·옵션 추가/삭제 예시·실연동 교체 지점을 문서와 코드 주석으로 남길 필요.
- 변경: 프론트 인수인계 가이드 `docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md` 신규(파일별 선언 이유, 편집 state→두 미리보기→toSaveRequest 흐름·editor key 정책·저장 정규화, 컴포넌트 props·편집값·코드 상수 옵션과 서버/WPF 동기화 대상, 입력 추가·content 키 추가 절차·유형 선택지 삭제·툴바/글자 크기 변경·샘플 데이터 추가 예시, 실연동 교체표). 샘플 TSX 4종에 가이드 링크와 `[옵션]`·`[실연동]` 표식 주석 추가(동작 변경 없음). 서버 샘플 문서 2종에 클래스별 선언 이유·옵션 추가/삭제 예시(컬럼 추가, 전달 헤더, 응답 구조, 오류 매핑)·실연동 교체표 추가, 샘플 Config Javadoc에 문서 링크 추가.
- 주요 파일: docs/interfaces/POPUP_FRONT_SAMPLE_HANDOVER.md, docs/interfaces/SERVER_SAMPLE_SINGLE_QUERY_API.md·SERVER_SAMPLE_BACKEND_RELAY_API.md, zero-rule-web/main/src/features/PopupcommonComponent/sample/*.ts(x), zero-rule-server/service/core/.../PopupSingleQuerySampleConfig.java, web/api/.../RelaySampleConfig.java, version-history/CHANGELOG.md.
- 검증: 문서의 API 호출 형태(`api.popupAdmin.list({ ctx })`·`info({ popupId })`·`save(...)`)와 상수 위치(서버 SIZES·FONTS, WPF Demo 목록)를 소스와 대조. 웹 tsc·eslint 오류 0, verify-popup-common-sample-69 25건 재통과, 서버 변경 모듈 컴파일 통과. 문서 예시 코드는 적용해 실행하지 않음.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-14 — TODO69 IS063M02 연동 샘플 구현(2차)

- 이유: 복원 퍼블리싱 IS063M02(컨텐츠 등록) 화면에 공통 에디터·미리보기·변환 기능을 연결한 이식 예제 필요(복원본 파일 수령).
- 변경: 복원본 `sample/IS063M02.tsx`를 대조용 원본으로 반입(첫 줄 `@ts-nocheck`만 추가). `sample/IS063M02Sample.tsx` 추가 — 원본 레이아웃·클래스 유지, BbsCKEditor 자리 공통 PopupRichTextEditor, 우측 InlinePopupPreview·모달 PopupPreviewDialog, 공통 문항 편집기, toSaveRequest 저장 요청 표시(서버 미전송). 공유 inputData·공유 라디오 state·숫자/문자열 Select 불일치·단독 label·미연결 버튼·최소 200 표기 정리. 컨텐츠 명·퀴즈유형 점수 환산은 정책 미확정으로 확인 필요 표시. 라우트 `/popup-common-sample/is063m02`. 이식 가이드·TODO69 갱신.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/sample/IS063M02.tsx·IS063M02Sample.tsx, zero-rule-web/main/src/scene/scene-router.tsx, scripts/verify-popup-common-sample-69(-entry), docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/design/69_PopupcommonComponent_공통화_샘플페이지_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc·eslint 오류 0, sample 폴더 ts6385 0건, verify-popup-common-sample-69 25건 통과(IS063M02 10건 신규). 미실행: next build, 실제 관리자 화면, 폐쇄망 전역 CSS 적용 상태의 원본 대비 시각 대조.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-13 — TODO69 PopupcommonComponent 공통 폴더 정리·목록 기반 샘플 구현(1차)

- 이유: 다른 프론트 화면에 에디터·우측/모달 미리보기를 이식할 수 있도록 공통 코드를 한 폴더로 모으고 서버 없이 확인 가능한 연결 예제 제공.
- 변경: RgstPop의 API 비의존 공통 파일 18개를 `features/PopupcommonComponent/`로 이동(git mv)하고 RgstPop·검증 호스트·가이드 경로 갱신, `index.ts` 진입점 추가. `sample/` 아래 목록 기반 샘플(PopupListSample·PopupSampleEditor·popupSampleData)과 라우트 `/popup-common-sample` 추가(기존 `/rgst-pop` 유지). 이식 가이드에 폴더 구성·타입/API 역할·데이터 흐름·단독 사용 예 추가. IS063M02 연동 샘플(69-5~7)은 복원본 파일 미보유로 미착수. 서버/DB/WPF 계약 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/PopupcommonComponent/**, zero-rule-web/main/src/features/RgstPop/*.tsx, zero-rule-web/main/src/scene/scene-router.tsx, scripts/verify-popup-common-sample-69(-entry), scripts/verify-*-entry.tsx·verify-popup-transform-64.cjs, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md·ADMIN_POPUP_EDITOR_TRANSFORM.md, docs/design/69_PopupcommonComponent_공통화_샘플페이지_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc 오류 0, eslint 오류 0. 신규 verify-popup-common-sample-69 15건, 기존 웹 검증 7종(49·55·61·image·64·43·template-picker) 모두 통과. 미실행: next build, 실제 관리자 화면 진입, 폐쇄망, IS063M02 연동.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-12 — TODO70 DB 없는 백엔드 HTTP 중계 조회 샘플 구현(서버 모듈 편입)

- 이유: 테이블을 직접 쓰지 않고 담당 백엔드 API를 호출해 조회 결과를 WPF 계약으로 전달하는 예제를 web-server 담당자 패키지로 제공할 필요.
- 변경: web/api `server.web.api.popup.sample.relay`에 설정(base-url·path·timeout·인증 헤더·전달 헤더·응답 구조), RestClient 호출(재시도 없음·민감값 미로그), 응답 파싱·검증·ENVELOPE 매핑, 컨트롤러 한정 오류 처리(400/401/403·426 전달, 그 밖 500 WPF_INTERNAL + 진단 헤더) 추가. 기본 비활성(`popup.sample.relay.enabled`). 테스트 소스에 mock 백엔드·DB 없는 최소 부트 구성·DevServer main. WPF PopupWindowTests에 mock 응답 WPF DTO 역직렬화 검사 추가. 작성 초기의 독립 Gradle 빌드(samples/)는 서버 모듈 편입 후 삭제. 인계 문서 작성.
- 주요 파일: zero-rule-server/web/api/src/main/java/server/web/api/popup/sample/relay/*, web/api/src/test/java/server/web/api/popup/sample/relay/*, web/api/src/test/resources/sample/relay/ok.json·survey.json, scripts/PopupWindowTests/Program.cs, docs/interfaces/SERVER_SAMPLE_BACKEND_RELAY_API.md, docs/design/70_DB없는_백엔드통신_Java조회API_TODO.md, version-history/CHANGELOG.md.
- 검증: web/api 중계 통합 9·단위 3건 통과(DataSource·MyBatis 없이 기동, mock 실제 HTTP). 서버 전체 테스트 실패 0. WPF PopupWindowTests 399건 통과. 독립 빌드 단계에서 bootJar + mock 실기동 호출 200 확인. 미실행: 실제 백엔드 연계, 이전 후 DevServer IDE 실행, WPF 실화면 연결.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-11 — TODO65 실테이블 단건 조회 샘플 API 구현(서버 모듈 편입)

- 이유: web-server 담당자가 실제 조회 API를 구현할 때 참고할 SQL·매핑·CLOB 파싱·기본값·응답 조립 샘플을 담당자 패키지 구조로 제공할 필요.
- 변경: domain VO, repo/core 매퍼 인터페이스·XML(정렬 후 ROWNUM 1, PK 보조 정렬, `#{}` 바인딩, CLOB→String), service/core 파서·조립기(컬럼 기준 매핑, 창 옵션 승격, 누락값 기본값·false/0 보존, 유형별 필수 콘텐츠 검증)·예시 코드표·전달 건/문항/파일 URL 포트·조건부 Bean 구성, web/api 샘플 API·한정 오류 처리(500 WPF_INTERNAL) 추가. 기본 비활성(`popup.sample.single-query.enabled`), 기존 WPF API·DB 변경 없음. 인계 문서 작성.
- 주요 파일: zero-rule-server/domain/.../popup/sample/PopupContentRow.java, repo/core/.../mapper/popup/sample/PopupSingleQuerySampleMapper.java·resources/mappers/popup/sample/PopupSingleQuerySampleMapper.xml, service/core/.../popup/sample/*, web/api/.../popup/sample/PopupSingleQuerySample*.java, 각 모듈 테스트, docs/interfaces/SERVER_SAMPLE_SINGLE_QUERY_API.md, docs/design/65_단건조회_공통매핑_CLOB파싱_샘플API_TODO.md, version-history/CHANGELOG.md.
- 검증: DB 없이 매퍼 XML 3·서비스 6·컨트롤러 3건 통과(SQL 주석 안 바인딩 결함 발견·수정). 서버 `gradlew test --offline` 185건 실패 0·skip 11. 미실행: 실제 DTIY3111 SQL 실행, 확정 코드표 대조, 전체 서버 enabled 기동.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-10 — TODO67 미리보기 Dialog deprecated 속성 slotProps 전환

- 이유: 폐쇄망 이식 중 PopupPreviewDialog의 BackdropProps 사용 중단 예정(ts6385) 안내가 확인되어 설치 버전이 지원하는 대체 API로 전환하고 표시·종료 동작 유지 검증 필요.
- 변경: 저장소 MUI 버전(선언 ^6.4.1, lock 6.5.0)과 Dialog slots 도입 버전(6.4.1) 확인. TS 언어 서비스 ts6385 진단으로 RgstPop 사용처 25건 조사 — PopupPreviewDialog `BackdropProps`·`PaperProps`를 하나의 `slotProps`(backdrop·paper, FULLSCREEN은 paper 미지정)로 전환, 편집 폼 TextField/Checkbox `inputProps`·`InputLabelProps` 23건은 현 버전 정상 동작하는 deprecated로 목록화하고 미전환. 미리보기 이식 안내에 검증 버전·최소 버전·변경 예시 추가. API/DB/WPF 계약 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/PopupPreviewDialog.tsx, scripts/verify-popup-preview-61.cjs, docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/design/67_MUIdeprecated속성_미리보기호환검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc·변경 파일 eslint 오류 0, PopupPreviewDialog ts6385 0건. verify-popup-preview-61 52건 통과(신규 Paper 슬롯 스타일·FULLSCREEN 분기 2건, 기존 Overlay ON/OFF·Esc·위치·크기 모드·resize 회귀 포함). 연속 실행 중 닫힘 대기 타이밍 간헐 실패 2회 후 3회 연속 통과. 미실행: next build, 폐쇄망 설치 버전 대조·IDE 안내 해소 확인, 실제 관리자 화면.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-09 — TODO68 팝업 최소 크기 300×300 공통화 구현

- 이유: 관리자 설정·미리보기·WPF 실제 팝업의 창 최소 크기 기준이 서로 달라(웹 1px/모달 320×260, 서버 0 초과, WPF 하한 없음·누락 480×320) 같은 기준 300×300으로 통일 필요.
- 변경: 웹·서버·WPF에 공통 상수 300 도입. 관리자 입력·저장 검증과 서버 저장 검증은 축별 300 미만 거절, 신규 편집·WPF 누락 기본 최소값 300×300. WPF `PopupWindow`와 미리보기 모달·IMAGE 권장 창 계산에 하한 300 → 설정 최대값(하한 미만이면 하한) → 작업 영역 상한 → 최소값 보정 순서 적용(기존 데이터 방어, min>max 예외 방지, RATIO 비IMAGE Clamp 예외 제거). IMAGE FIT_TO_IMAGE width/height 콘텐츠 의미·FULLSCREEN·기본 창 크기 유지. Demo 옵션 창 입력 하한 300. 인터페이스 명세·ALL·MINIMAL(고정 동작만, 필드 노출 없음)·옵션 가이드·미리보기 이식 안내 갱신. JSON 필드·DB DDL 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/popupCommon.ts·PopupEditorDialog.tsx·PopupPreview.tsx·imagePreviewLayout.ts·popupPreviewDialogLayout.ts·popupEditorTransform.ts, zero-rule-server/service/core/.../PopupService.java·PopupAdminQuestionsTest.java, popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs·Models/PopupOptions.cs·Dtos/PopupResponseDto.cs·DemoOptionsWindow.Fields.cs, scripts/PopupWindowTests/Program.cs·verify-popup-preview-61(-entry)·verify-image-preview.cjs·verify-popup-transform-64.cjs, docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_POPUP_ALL_SPEC.md·WPF_POPUP_MINIMAL_SPEC.md·ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/POPUP_USER_OPTION_GUIDE.md, docs/design/68_팝업최소크기_300x300_공통화_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF PopupWindowTests 396건 통과(신규 10), Popup Release 빌드 오류 0. 서버 `gradlew test --offline` 161건 중 실패 0·skip 11(신규 300 경계). 웹 tsc·eslint 오류 0, verify-popup-preview-61 50·verify-image-preview 34·verify-popup-transform-64 77·verify-completion-ux-43 65·verify-question-template-picker 7건 통과. Popup.BehaviorTests는 기존 TODO58 API 변경으로 컴파일 불가 상태라 미실행. 미실행: Windows DPI 배율·작은 작업 영역 실화면, 최소 창 버튼 접근 실화면, 관리자 저장 왕복, 폐쇄망, 인터페이스 Word·PDF·Excel 재생성.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-22-08 — TODO66 서식 초기화·색 초기화 버튼 삭제 구현

- 이유: 글자 서식만 지우는 일괄 초기화가 이름과 동작이 달라 혼동되어, 개별 서식 조작만 남기는 편집 UI 단순화 요건 반영.
- 변경: 팝업 공용 CKEditor 툴바의 `removeFormat`과 남는 구분자 제거. 우클릭/서식 패널의 `서식 초기화`·`색 초기화(기본 색)` 버튼과 전용 import·Divider 제거. `FormatAction.clear` 제거, 색 액션은 팔레트 색만 받도록 축소, removeFormat 방어용 `blockIndent`·`alignment` isFormatting 해제 코드 정리(붙여넣기 들여쓰기 정규화 유지). 옵션 가이드·인터페이스 명세(3.7 보완 TODO66) 정정, 검증 스크립트 기대값 갱신. JSON·서버·WPF 변경 없음, ALL/MINIMAL 명세는 해당 내용 없음을 확인.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/popupRichText.ts·popupRichTextFormat.ts·PopupRichTextMenu.tsx, scripts/verify-rich-text-49.cjs, docs/POPUP_USER_OPTION_GUIDE.md, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/66_서식초기화_버튼삭제_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc 오류 0, 변경 파일 eslint 오류 0(기존 경고 1). verify-rich-text-49 60건·verify-survey-rich-text-55 23건 통과. 미실행: 실제 관리자 화면·폐쇄망 확인, 인터페이스 Word·PDF·Excel 재생성.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.
## 2026-10-22-07 — TODO71 기존 TODO 정책 통폐합·정합성 검증 계획

- 이유: 누적된 TODO를 사실상 정책으로 참조하는 구조에서 후속 대체·부분 폐기·미구현 이력과 현행 계약의 혼동을 방지하고 정책별 관리 체계로 정리할 필요.
- 변경: TODO71 계획 등록. 01~70 번호별 전수조사, 16개 정책 카테고리 잠정 분류, 웹·Java·WPF·DB·인터페이스 정합성 검증, 정책 문서 16~18개 잠정 통합, 원본 TODO 이력 보존, 주석·링크·회귀 검증을 단계별로 정의. 71-1~71-3은 조사 전용이며 기존 코드·계약·TODO 변경 금지.
- 주요 파일: docs/design/71_기존TODO_정책통폐합_정합성_주석정리_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO70 이후 번호 중복 검색, AGENTS.md 및 기존 정책·이식 문서 검토. 문서 계획 등록만 수행했으며 TODO 전수조사·정합성 판정·코드/실행 검증 미실행.
- 상태: TODO 문서 등록 완료. 실제 조사·통폐합·주석 정리 미착수.

## 2026-10-22-06 — TODO70 DB 없는 백엔드 HTTP 조회 샘플 계획

- 이유: 테이블을 직접 사용하지 않고 백엔드와 통신해 조회 결과를 확인·전달하는 Java API 인계 예제 필요.
- 변경: TODO70 작성. DB 없는 기동 구성, HTTP 요청·인증/timeout 설정, 응답 객체 파싱·필요 매핑, 오류 구분·mock 및 실제 연계 검증·인계 범위 정의. TODO65 직접 DB 조회와 별도 관리.
- 주요 파일: docs/design/70_DB없는_백엔드통신_Java조회API_TODO.md, version-history/CHANGELOG.md.
- 검증: 합의한 HTTP 통신 샘플 범위와 기존 조회 계약 경계 검토. 문서 전용 변경이며 구현·기동·실통신 검증 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-22-05 — TODO69 공통 팝업 컴포넌트 폴더와 샘플 2종 계획

- 이유: 다른 프론트 화면에 에디터·우측/모달 미리보기를 이식할 때 공통 코드와 실제 연결 예제를 한 구조로 제공할 필요.
- 변경: TODO69 작성. PopupcommonComponent 공통 폴더와 내부 sample의 기존 목록 기반/IS063M02 연동 페이지 2종, 변환 모듈 재사용·독립 state·라우트·의존성 안내·검증 범위 정의. IMG_1445 대조 정정본을 퍼블리싱 기준으로 명시.
- 주요 파일: docs/design/69_PopupcommonComponent_공통화_샘플페이지_TODO.md, version-history/CHANGELOG.md.
- 검증: 현재 RgstPop 컴포넌트·TODO64 구현 상태 및 사진 복원본과 요구 범위 대조, 문서 검토. 문서 전용 변경이며 코드 이동·실행 검증 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-22-04 — TODO66 색 초기화 삭제 보완 및 TODO68 팝업 최소 크기 계획

- 이유: 우클릭 편집 UI를 단순화하고 관리자·실제 팝업의 최소 크기 기준 일치.
- 변경: TODO66에 우클릭/서식 패널의 색 초기화 버튼 삭제를 추가하고 유지 항목을 정정. TODO68에 최종 팝업 창 최소 300×300, 관리자 입력·변환·미리보기·WPF 하한 정합성, 이미지 모드 크기 의미·최대값/작업 영역 충돌·DPI 검증 계획 정의.
- 주요 파일: docs/design/66_서식초기화_버튼삭제_TODO.md, docs/design/68_팝업최소크기_300x300_공통화_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO66의 색 초기화 유지 문구와 추가 요건 충돌 정정, 문서 검토. 문서 전용 변경으로 코드·실행 검증 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-22-03 — TODO67 MUI deprecated 속성과 미리보기 호환 검증 계획

- 이유: 폐쇄망 미리보기 이식 중 BackdropProps deprecated 안내가 확인되어 버전별 대체 API와 전환 후 표시·종료 동작 검증 필요.
- 변경: TODO67 작성. 실제 MUI 버전 대조, 관련 속성 조사, slotProps 병합/전환 및 Overlay·모달 크기/위치·종료·인라인 표시·에디터 패널 회귀 기준 정의. PaperProps→slotProps.paper를 별도 67-6으로 명시하고 fullScreen 조건 및 Paper 크기·최대 크기·여백·overflow 보존 검증 추가. 패키지 업그레이드와 앱 전체 전환은 제외.
- 주요 파일: docs/design/67_MUIdeprecated속성_미리보기호환검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 제시된 ts6385 안내와 현행 미리보기 구성에 맞춰 점검 범위 검토. 문서 전용 변경이며 코드 전환·타입/빌드/브라우저 실행 검증 미실행.
- 상태: 진행 프로세스 구체화 완료. 점검·구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-22-02 — TODO66 공용 RichText 서식 초기화 버튼 삭제 계획

- 이유: 글자와 문단에 서로 다른 초기화 범위가 적용되어 발생하는 혼동을 없애고 개별 서식 조작으로 편집 UI 단순화.
- 변경: TODO66 작성. 팝업 CKEditor 툴바·우클릭 패널의 일괄 초기화 버튼과 전용 액션 정리, 불필요한 구분자·문서·검증 기대값 갱신 범위 정의. 개별 서식 조작과 색상/글꼴 기본값, undo/redo는 유지.
- 주요 파일: docs/design/66_서식초기화_버튼삭제_TODO.md, version-history/CHANGELOG.md.
- 검증: 합의한 버튼 삭제 범위와 공용 편집기 구조 대조, 문서 내용 검토. 문서 전용 변경으로 실행 테스트 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-22-01 — TODO65 실테이블 연계 단건 조회 샘플 API 계획

- 이유: 실제 서버 담당자에게 전달할 최소 조회 API 샘플의 범위와 조립·기본값 처리 기준 구체화.
- 변경: TODO65 작성. 정렬 후 ROWNUM 1 단건 조회, 공통 헤더/옵션 매핑, 콘텐츠 CLOB JSON 객체 파싱, 선택값 기본값과 오류 처리, 기존 단건 응답 조립 및 인계 검증 계획 정의. 실제 업무 후보 판단·전달 건/중복 처리는 담당 서버 구현과 구분.
- 주요 파일: docs/design/65_단건조회_공통매핑_CLOB파싱_샘플API_TODO.md, version-history/CHANGELOG.md.
- 검증: 제시된 테이블 정의와 합의된 샘플 제공 범위 대조, 문서 내용 검토. 문서 전용 변경이며 API·SQL·DB 실행 검증 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-21-11 — QUIZ 배점 기본값 1점(총점 = 문항 수)

- 이유: 배점 기본값을 1점으로 두어 별도 입력 없이 총점을 문항 수로 맞출 수 있게 하는 요구사항 반영. 기존에는 편집기 새 문항 10점, 서버는 배점 미입력 거부, WPF·미리보기는 누락 시 0점으로 기본값이 서로 달랐다.
- 변경: 서버 — `PopupQuestionRules.DEFAULT_QUESTION_SCORE = 1`, `withDefaultScores`로 QUIZ 저장 시 배점이 없는 문항을 1점으로 채운 뒤 검증·템플릿 비교(설문·입력값은 그대로), `PopupQuestionDto.withQuestionScore`. 관리자 웹 — 새 퀴즈 문항 기본 1점, 배점 입력 비움 허용(placeholder '기본 1', 입력한 값만 양수 검사), 총점 계산 시 비움 = 1점, '배점 모두 1점' 버튼과 총점 옆 '(문항 N개 × 1점)' 표시, 미리보기 채점 누락 = 1점. WPF — `QuizGrader.DefaultQuestionScore = 1`(누락/비유한 배점 = 1점). 채점 규칙(정답 집합 일치, 부분 점수 없음)과 API 필드 변경 없음. 인터페이스 명세(변경 기록·값 규칙·문항 표)·ALL 명세 기본값 갱신. MINIMAL은 서버가 배점을 반드시 제공하는 계약이라 수정 없음.
- 주요 파일: zero-rule-server/domain/.../PopupQuestionDto.java, service/core/.../PopupQuestionRules.java·PopupService.java·PopupQuestionRulesTest.java, zero-rule-web/main/src/features/RgstPop/PopupQuestionEditor.tsx·PopupPreview.tsx, popup-frameWork/Popup/Services/QuizGrader.cs, scripts/PopupWindowTests/Program.cs, docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_POPUP_ALL_SPEC.md, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test --offline` 전체 실패 0(신규 `quizMissingScoreDefaultsToOnePointSoTotalEqualsQuestionCount`: 미입력 2문항 + 2.5점 = 총점 4.5, 모두 미입력이면 총점 = 문항 수, 설문 불변). WPF PopupWindowTests 386건 통과(신규: 배점 없는 3문항 전부 정답 = 3점·통과, 2문항 정답 = 2점·미통과, 1점 + 2.5점 = 3.5점). 웹 tsc·eslint 오류 0, verify-completion-ux-43 65·survey-rich-text-55 23·question-template-picker 7·popup-transform-64 77건 통과. 미실행: 실제 관리자 화면 저장→WPF 채점 실화면, 인터페이스 Word·PDF·Excel 재생성.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-21-10 — TODO52-1 게시 기간 안 요일·시간대 노출 일정 구현

- 이유: 52-1 확정 정책(반복 = 미완료 팝업의 노출 가능 일정, 게시 기간 필수 + 기간 안 요일·시간대 지정, 시간대 개수·자정 초과 제한 없음, 요일 미지정 = 매일, 서버 KST, 결과 응답 후 재조회로 지나간 시간대는 놓침 허용, 기존 컬럼 재활용)을 서버 노출 판단과 관리자 입력에 반영.
- 변경: DB — `18_popup_display_time_oracle.sql`로 `POPUP_DISPLAY_TIME`(분 단위, 복합 키, 11g 호환) 추가, `PERIOD_MODE`(FIXED/SCHEDULE)·`REPEAT_DAY_OF_WEEK`(ISO 번호) 의미 주석, `01` 반영. 서버 — `PopupDisplaySchedule` 정규화·검증, `PopupDisplayTimeDto`, `PopupResponseDto.displayTimes`(기존 생성자 유지)·`withSchedule`, 저장 시 시간대 교체·상세 조회 첨부, 관리자 목록 요일·시간대 요약, WPF 후보 SQL(`eligiblePopupCte`)에 KST 요일·시간대 조건(자정 이후 부분은 어제 요일, WPF 조회·후속 후보 확인에만 적용, 결과 제출 재검증 제외). 매월·간격 반복 값은 저장 시 NULL. 관리자 웹 — `PopupScheduleFields`(스위치·요일 토글·시간대 행·자정 초과·놓침 안내·요약)와 저장 전 검증, 목록 '노출 일정' 열, 일정 요약 함수·기본값, 도메인 타입. WPF 코드·조회/결과 계약 변경 없음(ALL/MINIMAL 검토만, 수정 없음). 인터페이스 명세(변경 기록·백엔드 체크리스트), Word 부록 A·Excel 개요 메모, 옵션 가이드 2종, 이식 안내, DB README, TODO52·53·설계 09 갱신, Word·PDF 재생성.
- 주요 파일: db/oracle/18_popup_display_time_oracle.sql(신규)·01_popup_schema_oracle.sql·README.md, zero-rule-server/domain/.../PopupDisplayTimeDto.java(신규)·PopupResponseDto.java·AdminPopupListItemDto.java, repo/core/.../PopupMapper.java·PopupMapper.xml, service/core/.../PopupDisplaySchedule.java(신규)·PopupService.java, 테스트 PopupDisplayScheduleTest(신규)·PopupQuestionDatabaseTest, zero-rule-web/sub/domain/src/model/PopupAdmin.ts, zero-rule-web/main/src/features/RgstPop/PopupScheduleFields.tsx(신규)·PopupEditorDialog.tsx·RgstPop.tsx·popupEditorTransform.ts, scripts/verify-popup-transform-64(.cjs·-entry.tsx)·export-interface-word.cjs, docs/interfaces/POPUP_INTERFACE_SPEC.md·ADMIN_POPUP_EDITOR_TRANSFORM.md·WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx·WPF_Popup_API_Interface_v3.7.docx·.pdf, docs/POPUP_OPTION_GUIDE.md·POPUP_USER_OPTION_GUIDE.md, docs/design/09·52·53, version-history/CHANGELOG.md.
- 검증: 로컬 XE·원격 개발 DB에 18 실행(재실행 SKIP 확인, 원격 첫 시도 ORA-12170 후 재시도 성공), 로컬 03 재실행. 서버 `PopupDisplayScheduleTest` 5건, 실DB `PopupQuestionDatabaseTest` 4건(신규 일정 테스트: 요일 4종 × 시간대 5종 20조합을 Java 기준 판단과 비교·결과 재검증 경로 일정 무관·FIXED 전환·목록 요약)을 로컬 XE와 원격 개발 DB에서 각각 통과(롤백 전용), 서버 전체 159건 중 148 통과·11 skip·실패 0. 웹 tsc·eslint 오류 0, verify-popup-transform-64 77건 통과. 미실행: 실제 관리자 화면 저장→WPF 실조회 왕복(관리자 웹 서버는 PostgreSQL 전용 프레임워크), 원격 서버 배포, Excel 앱·PDF 쪽별 확인.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영. 배포 순서: DB 18 → 서버·관리자 웹.

## 2026-10-21-09 — TODO52-1 반복 일정의 완료·숨김·나중에 보기 정책 확정 기록

- 이유: 52-1 게시 시간·반복 요건 중 완료·숨김·나중에 보기 정책이 확정되어 구현 전 기준으로 기록할 필요.
- 변경: TODO52 52-1에 확정 정책 5항 기록 — 반복 설정 = 미완료 팝업의 노출 가능 일정(반복일마다 새 응답 아님), 완료 후 이후 반복일 재표시 없음, HIDDEN은 hideDays 동안 반복 일정 포함 제외, LATER는 다음 조회 주기까지 미루고 시간대 밖이면 다음 유효 게시 시간대에 포함, 표시 판단은 서버(WPF 일정 필터 없음), 날짜·시간대별 회차 관리 제외. 기존 완료·HIDDEN·hideDays·LATER 결과 계약은 변경 없음을 명시하고 남은 미확정 항목(게시 시간 정의, 복수·자정 초과 시간대, 반복 종류, 시간 기준, 경계 처리, 표시 지연, 관리자 입력·컬럼)을 분리. 설계 09 미결 4, TODO53 53-4에 연결.
- 주요 파일: docs/design/52_회의확정요건_게시반복_나중에보기_공통동작_TODO.md, docs/design/09_전환계획_및_미결사항.md, docs/design/53_프로젝트검증_후속구현_문서정합_통합검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 문서 전용 변경. 기존 결과 처리(완료·HIDDEN·LATER 유예)와 충돌 없음을 계약 문서 기준으로 대조. 실행 테스트 미실행. 구현 미착수(게시 시간 정의 확정 대기).
- 후속(2차 확정): 게시 기간 필수 + 기간 안 시간대·요일 지정, 시간대 복수·개수 제한 없음, 요일 미지정 = 매일·복수 선택·기존 컬럼 재활용, 서버 KST, 결과 응답 후 재조회(표시 중 조회 시점 건너뜀), 표시 지연 허용 2분 기록. 관리자 입력·컬럼 재사용은 설계안 피드백 후 확정. 확인 필요 2건(자정 초과 시간대 포함 여부, 2분 지연을 위한 조회 주기 1800~3600초 제한 변경과 재노출 유예 분리 여부)을 52-1에 기록.
- 후속(3차 확정): 자정 초과 시간대 허용(시간대 제한 없음, 세부 제한은 추후 피드백), 2분 지연 요건 폐기·표시 지연 요건 없음으로 조회 주기 1800~3600초 유지 기록.
- 상태: 문서 전용 커밋에 포함. 원격 반영.

## 2026-10-21-08 — TODO63·52-5 실DB 저장·재조회 검증 추가(TODO53-11 부분)

- 이유: TODO63(6단계 이상 들여쓰기)과 TODO52-5(정답 수 기반 선택 한도)가 실제 Oracle 저장·재조회에서도 유지되는지 확인할 필요. 관리자 웹 전체 서버는 PostgreSQL 전용 프레임워크라 로컬 Oracle로 화면 왕복을 할 수 없어 서비스·매퍼 수준으로 검증.
- 변경: `PopupQuestionDatabaseTest`에 롤백 전용 `deepIndentAndMultipleChoiceAnswerCountRoundTrip` 추가 — TEXT 본문 textBlocks 6·11단계, QUIZ 문항 제목 서식 7단계, MULTIPLE_CHOICE 정답 2개를 저장 후 관리자 재조회와 WPF 정답 키 포함 문항(`loadQuestionsWithAnswerKey`)에서 확인. TODO53-11·TODO63 문서에 부분 결과 기록.
- 주요 파일: zero-rule-server/service/core/src/test/java/server/service/core/popup/PopupQuestionDatabaseTest.java, docs/design/53_프로젝트검증_후속구현_문서정합_통합검증_TODO.md·63_문단들여쓰기_5회제한해제_TODO.md, version-history/CHANGELOG.md.
- 검증: 로컬 XE(XEPDB1/POPUP)에서 `PopupQuestionDatabaseTest` 3건 통과(신규 1, skip 0, 롤백). 미실행: 원격 개발 DB 실행, 실제 관리자 화면·IME·WPF 실화면 왕복.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-21-07 — 인터페이스 Excel·Word·PDF 산출물 TODO63·52-5 동기화

- 이유: TODO63(문단 들여쓰기 5단계 제한 해제)과 TODO52-5(QUIZ 복수 선택 정답 수 제한)가 Markdown 계약에만 반영되어 제공 산출물(Excel·Word·PDF)과 불일치(TODO53-1·53-2 후속).
- 변경: Excel `WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx` — TEXT `textBlocks[].indent` 설명·비고(0 이상 정수, 서버 0 이상 허용), TEXT 동작 메모의 표시 방어(400 상한 → 소수·음수·범위 초과만 0), SURVEY_QUIZ `questionType`·`isCorrect` 비고와 채점/제출 동작 메모에 정답 수 제한, 개요 핵심 변경에 TODO63·52-5 추가. openpyxl로 수정(기존 방식). Word — 표지 계약 보완·편집일 2026-10-21로 갱신 후 `export-interface-word.cjs`로 docx 재생성, `export-interface-pdf.vbs`로 필드·목차 갱신 후 PDF 출력.
- 주요 파일: docs/interfaces/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx, docs/interfaces/WPF_Popup_API_Interface_v3.7.docx·.pdf, scripts/export-interface-word.cjs, docs/design/53_프로젝트검증_후속구현_문서정합_통합검증_TODO.md·63_문단들여쓰기_5회제한해제_TODO.md, version-history/CHANGELOG.md.
- 검증: 수정 전 사본과 대조해 값 변경은 의도한 7셀뿐, 모든 셀 서식 ID 동일, 행·열 수와 패키지 파트 구성 동일. docx 표 46·제목 123, 본문에 TODO63·TODO52-5 반영 확인(남은 `0~5` 1건은 2026-10-14~15 보완 이력 문장). PDF 출력 성공(페이지 객체 85개). 미실행: Excel 앱 렌더링, PDF 쪽별 화면 확인.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-21-06 — TODO52-5 QUIZ 복수 선택 정답 수 제한

- 이유: 52-5 선택지 개수 제어의 대상을 '정답 개수만큼만 선택 가능'으로 확정. 정답이 2개면 관리자 미리보기와 WPF에서 두 개까지만 선택할 수 있어야 함.
- 변경: 별도 필드 없이 QUIZ에 이미 전달되는 `options[].isCorrect` 개수로 한도를 계산(서버 API·DB·채점 변경 없음, SURVEY는 무제한). WPF — `SurveyQuestion.MaxSelections`, `SurveyPopupView.ApplySelectionLimit`(한도 도달 시 남은 CheckBox 비활성·해제 시 복구·코드로 넘긴 체크 되돌림·비활성 선택지 Enter 무시), 안내 `최대 N개 선택`. 관리자 웹 — `SurveyPreview.maxSelectionsOf`와 `quiz` prop으로 같은 비활성·안내, `PopupPreview`가 QUIZ 여부 전달, 문항 편집기 QUIZ 복수 선택에 정답 수 안내. 테스트 추가(WPF 52-5 검사, 미리보기 하네스 5건)와 기존 안내 문구 검사 갱신. 인터페이스 명세·ALL·MINIMAL(QUIZ 복수 선택 고정 동작 한 줄)·옵션 가이드 2종·WPF README·TODO52·53 갱신.
- 주요 파일: popup-frameWork/Popup/Models/SurveyQuestion.cs·Views/Contents/SurveyPopupView.xaml.cs, zero-rule-web/main/src/features/RgstPop/SurveyPreview.tsx·PopupPreview.tsx·PopupQuestionEditor.tsx, scripts/PopupWindowTests/Program.cs·verify-completion-ux-43.cjs, docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_POPUP_ALL_SPEC.md·WPF_POPUP_MINIMAL_SPEC.md, docs/POPUP_OPTION_GUIDE.md·POPUP_USER_OPTION_GUIDE.md, popup-frameWork/README.md, docs/design/52_회의확정요건_게시반복_나중에보기_공통동작_TODO.md·53_프로젝트검증_후속구현_문서정합_통합검증_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF PopupWindowTests 385건 통과(신규 52-5 포함). 웹 tsc 오류 0, 변경 파일 eslint 오류 0, verify-completion-ux-43 65건(신규 5)·survey-rich-text-55 23건·popup-transform-64 71건 통과. verify-popup-preview-61은 대화상자 닫힘·창 크기 재계산 타이밍 검사에서 간헐 실패(5회 중 2회 통과) — 변경 전 미리보기 파일로 되돌려도 3회 모두 같은 종류로 실패해 기존 하네스 타이밍 문제로 판단. 미실행: 실제 관리자 저장→WPF 실화면 조작, 서버 결과 제출 시 초과 선택 거부(서버는 정답 집합 일치 채점 그대로), 인터페이스 Excel·Word·PDF 재생성.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영. Trello TODO52-5는 검증대기.

## 2026-10-21-05 — TODO64 팝업 데이터 변환 함수 분리와 에디터·미리보기 이식 안내

- 이유: 신규 콘텐츠·팝업 등록 화면에서 에디터와 우측/모달 미리보기를 재사용하려면 부모 `PopupEditorDialog`에 묶인 편집값 구성·저장 요청 조립을 화면과 분리할 필요(TODO64).
- 변경: `popupEditorTransform.ts` 추가 — 기본 편집값, 조회 응답·템플릿 → 편집값, 유형 변경, 편집값 → 저장 요청(`toSaveRequestPopup`·`toSaveRequest`)을 입력 불변 일반 함수로 정의(React·MUI·API 미참조). 부모는 state·key·모달·검증 메시지·API 호출만 남기고 함수 호출로 교체. `withDefaultAnswerMatchMode`를 `PopupQuestionEditor`에서 이동. 저장 요청의 IMAGE 키 정리를 `delete` 대신 새 객체 생성으로 변경(결과 동일). 미리보기는 편집값을 그대로 받으므로 변환 함수를 추가하지 않음. 이식 안내 `ADMIN_POPUP_EDITOR_TRANSFORM.md` 신규(객체 구분·함수·에디터 key 규칙·최소 부모 예시·의존성), 미리보기 안내에서 연결. 분리 전 코드 비교·최소 호스트 하네스 추가. API·DB·WPF 계약 변경 없음으로 ALL/MINIMAL 검토만 하고 수정하지 않음.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/popupEditorTransform.ts(신규)·PopupEditorDialog.tsx·PopupQuestionEditor.tsx, scripts/verify-popup-transform-64.cjs·-entry.tsx·-legacy.ts(신규), docs/interfaces/ADMIN_POPUP_EDITOR_TRANSFORM.md(신규)·ADMIN_POPUP_PREVIEW_COMPONENTS.md, docs/design/64_팝업데이터변환_함수분리_이식가이드_TODO.md, version-history/CHANGELOG.md.
- 검증: verify-popup-transform-64 71건 통과(모듈 단독 번들, 대표 10건 저장·불러오기·템플릿·유형 변경 결과가 분리 전 코드와 동일, 동결 입력 불변, 실제 CKEditor 연속 입력 커서 유지·두 미리보기·저장 요청 반영, 불러오기 재마운트, 모달 설문 응답 분리). 웹 tsc 오류 0, 변경 파일 eslint 오류 0. 기존 하네스 preview-61 42·survey-55 23·rich-text-49 59·completion-ux-43 60·image-preview 34·template-picker 7건 통과. 미실행: 실제 관리자 화면 저장→재조회 왕복, 다른 등록 화면·폐쇄망 프론트 실제 이식.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영. Trello TODO64는 검증대기.

## 2026-10-21-04 — TODO63 문단 들여쓰기 5단계 제한 해제

- 이유: 공용 RichText 문단 들여쓰기를 5단계 이후에도 쓸 수 있도록 편집기·변환·서버 검증·WPF 표시 방어의 상한을 제거(TODO63).
- 변경: 웹 — `RICH_MAX_INDENT` 제거, `RICH_INDENT_LIMIT`(서버 int 표현 범위, 횟수 제한 아님) 도입, `limitIndent`를 `normalizeIndent`로 바꾸고 최대 단계 clamp·`indentBlock` 비활성화 제거(40px 정규화·px 외 단위/범위 초과 제거·서식 초기화 시 정렬·들여쓰기 보존 유지), `indentFromCss`·`readTextBlocks`는 범위 밖 값을 0으로 처리, 우클릭 표기 `n / 5` → `n단계`. 서버 — `PopupRichText.MAX_INDENT` 제거, int로 손실 없이 바뀌는 0 이상 정수만 허용, 오류 문구 갱신(설문·퀴즈 공용). WPF — Demo `ServerRichMaxIndent` 제거·검증/도움말 갱신, `PopupRichText.MaxIndent=400` 제거로 11단계 이상이 0으로 돌아가던 표시 방어 수정(0 이상 정수·int 이하 적용). 테스트 기대값을 새 계약으로 바꾸고 6·7·11단계·범위 초과 사례 추가. 인터페이스 명세·ALL·옵션 가이드 2종 갱신, MINIMAL은 해당 항목 없음(최소 제공 범위 확장 없음). DB DDL·의존성 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/popupRichText.ts·popupRichTextFormat.ts·PopupRichTextMenu.tsx·PopupRichTextEditor.tsx, zero-rule-server/service/core/.../PopupRichText.java·PopupRichTextTest.java·PopupSurveyRichTextTest.java, popup-frameWork/Popup/Views/Contents/PopupRichText.cs·DemoOptionsWindow.cs, scripts/verify-rich-text-49.cjs·RichTextTests/Program.cs, docs/design/63_문단들여쓰기_5회제한해제_TODO.md, docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_POPUP_ALL_SPEC.md, docs/POPUP_OPTION_GUIDE.md·POPUP_USER_OPTION_GUIDE.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc 오류 0, 변경 파일 eslint 오류 0(기존 경고 2). verify-rich-text-49 59건(툴바 7·11단계, 우클릭 6단계 240px·버튼 활성, 10→11단계 왕복·서식 초기화·실행 취소, 붙여넣기 정규화, 미리보기 440px, 다중 문단 undo/redo)·verify-survey-rich-text-55 23건 통과. 서버 `gradlew test --offline` 152건 중 143 통과·9 skip(Oracle 연동)·실패 0. WPF RichTextTests 113건 통과(11단계 440 DIP, 20단계 여백 예외 없음, Demo 11단계 허용·int 초과 거부). 미실행: 실제 관리자 저장→재조회→WPF 실화면 왕복, 한글 IME, 좁은 팝업 실화면 캡처, 인터페이스 Excel·Word·PDF 재생성.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영. Trello TODO63은 검증대기.

## 2026-10-21-03 — TODO64 팝업 데이터 변환 분리와 이식 안내 계획

- 이유: 에디터와 우측/모달 미리보기를 신규 등록 화면에 이식할 때 부모에 묶인 데이터 구성 로직과 통합 사용 안내가 필요.
- 변경: TODO64 작성. popupRichText의 서식 변환 역할은 유지하고 부모의 편집 초기화·미리보기·저장 객체 구성을 일반 함수로 분리하는 범위 정의. 입력 불변성, 공통 구성 재사용, 기존 계약 유지, 에디터 key 초기화와 전체 연결 예제·가이드·검증 기준 포함.
- 주요 파일: docs/design/64_팝업데이터변환_함수분리_이식가이드_TODO.md, version-history/CHANGELOG.md.
- 검증: 현행 에디터·미리보기 컴포넌트, 부모 변환 위치와 기존 이식 안내의 제외 범위 확인. 문서 전용 변경이며 실행 테스트 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-21-02 — TODO63 문단 들여쓰기 5회 제한 해제 계획

- 이유: 공용 RichText의 문단 들여쓰기를 5단계 이후에도 사용할 수 있도록 제한 해제 범위 정의.
- 변경: TODO63 작성. 편집기 명령·정규화, JSON 변환, 우클릭 표시, 서버·Demo 검증의 상한 제거와 WPF 별도 400px 방어값 정합성 검토를 계획. 40px 단위·0 하한·문단 서식 보존 유지, 6단계/11단계 왕복 및 레이아웃 검증 기준 명시.
- 주요 파일: docs/design/63_문단들여쓰기_5회제한해제_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 최대 단계 및 WPF SafeIndent 제한 위치 확인, 문서 diff 검토. 문서 전용 변경으로 실행 테스트 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-21-01 — TODO62 취소선과 문단 서식 편집 메뉴

- 이유: 팝업 공용 서식 편집기의 취소선을 저장·표시 경로까지 지원하고, 툴바에만 있던 문단 들여쓰기·정렬을 우클릭 패널에서도 사용할 필요.
- 변경: TODO62 작성 및 구현. CKEditor 기존 빌드의 취소선 명령을 툴바·패널에 연결, 공용 Run `strikethrough` boolean 추가(누락/false = 없음), HTML↔Blocks·서버 검증·TEXT/설문/퀴즈 미리보기·WPF DTO/관용 변환기/밑줄 동시 표시·Demo 검증 반영. 우클릭에 문단 내어쓰기/들여쓰기(기존 40px씩 최대 5단계)·왼쪽/가운데/오른쪽 정렬·혼합/비활성 상태 제공. 서식 초기화를 별도 하단 행으로 이동하고 CKEditor Alignment의 초기화 제외 보완으로 글자 서식만 제거(문단 정렬·들여쓰기 유지). 글로벌 CSS·DB DDL·의존성 변경 없음. Markdown 계약·ALL/MINIMAL·가이드 갱신, 최소 제공 범위 확장 없음.
- 주요 파일: docs/design/62_취소선_문단서식_편집메뉴_TODO.md(신규), web RgstPop/popupRichText.ts·popupRichTextFormat.ts·PopupRichTextMenu.tsx·PopupRichBlocks.tsx·PopupPreview.tsx, 서버 PopupRichText.java·PopupRichTextTest.java, WPF PopupTextBlockDto.cs·PopupRichText.cs·DemoOptionsWindow.cs, scripts/verify-rich-text-49(.cjs·-entry.tsx)·RichTextTests/Program.cs·RichText62ServerTest.java(신규), docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_POPUP_ALL_SPEC.md·WPF_POPUP_MINIMAL_SPEC.md, docs/POPUP_OPTION_GUIDE.md·POPUP_USER_OPTION_GUIDE.md.
- 검증: 실제 CKEditor·우클릭·미리보기 Chromium 하네스 59건 통과(기존 40·신규 19), 변경 공용 TS/TSX 4파일 strict 타입 검사 오류 0, 실제 서버 공용 검증 클래스 Java17+ECJ 컴파일·독립 검사 12건 통과, diff 검사 통과. WPF 회귀 10건·서버 JUnit 2건 작성. 미실행: Windows/.NET SDK가 없어 WPF 빌드·회귀 실행, Gradle 다운로드 네트워크 오류로 전체 서버/JUnit, 전체 웹 빌드, 실제 관리자 저장→재조회→WPF 왕복·한글 IME, Word/Excel/PDF 재생성. Linux 캡처는 한글 글꼴 형상 검증 제외.
- 상태: 커밋에 포함(커밋 직전 기록). 코드 구현 완료·Windows 및 통합 검증 대기. Trello TODO62는 검증대기.

## 2026-10-20-02 — TODO61 관리자 인라인·실제 크기 미리보기 컴포넌트 분리

- 이유: 등록 화면 우측 미리보기와 '실제 크기로 보기' 모달이 PopupEditorDialog의 state·계산에 묶여 있어 다른 등록 화면에서 재사용할 수 없었다(TODO61).
- 변경: `InlinePopupPreview`(제목·확대 버튼·PopupPreview)와 `PopupPreviewDialog`(크기 모드·9개 위치·가장자리 여백·Overlay·배경 클릭 차단·Esc/종료 버튼) 추가. 모달 크기·위치·여백·Overlay 계산을 `popupPreviewDialogLayout.ts` 순수 함수로 이동(계산식 동일). 모달은 자체 PopupPreview의 IMAGE 권장 크기를 받아 단독 사용 가능하고(인라인 값은 첫 표시용 선택 props), 브라우저 창 resize 시 다시 계산. PopupEditorDialog는 두 컴포넌트로 교체하고 다시 열 때 모달 열림 상태 초기화. 공통 렌더러 PopupPreview는 변경 없음. 등록 화면 없이 샘플 객체로 두 컴포넌트를 쓰는 최소 호스트 하네스 추가. 사용·이식 안내 문서(props·예시·상태 규칙·의존성) 추가, 미리보기 정합 문서의 컴포넌트 이름 갱신, TODO61 구현·검증 기록. JSON 변환 분리·서버·DB·WPF 변경 없음. WPF 명세(ALL·MINIMAL)는 WPF 기능 변경이 없어 검토만 하고 수정하지 않음.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/InlinePopupPreview.tsx·PopupPreviewDialog.tsx·popupPreviewDialogLayout.ts(신규)·PopupEditorDialog.tsx, scripts/verify-popup-preview-61(.cjs·-entry.tsx, 신규), docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md(신규), docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/61_관리자_미리보기_컴포넌트화_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc 오류 0, 변경 파일 eslint 오류 0. 신규 verify-popup-preview-61 42건 통과(headless Edge — FIXED 중앙 560×420, TOP_LEFT 24px·VIDEO BOTTOM_RIGHT 0px 여백, 종료 버튼 위치, Overlay 0.45 배경·배경 클릭 무시·Esc 종료, Overlay 꺼짐 투명·배경 클릭 종료, RATIO와 창 크기 변경 재계산, FULLSCREEN, IMAGE FIT_TO_IMAGE 모달 크기가 인라인 값 전달 여부와 관계없이 동일, 설문 응답 모달·인라인 분리와 재열기 초기화, VIDEO+QUIZ 영상 영역 2개·종료 시 정리, 동결 popup 불변, 런타임 오류 0). 기존 verify-image-preview 34건·verify-completion-ux-43 60건·verify-survey-rich-text-55 23건·verify-question-template-picker 7건 통과. verify-rich-text-49는 처음 두 번 서식 메뉴 선택 상태 검사('Mixed bold selection is shown as mixed')에서 실패하고 세 번째 실행에서 40건 통과(미리보기 분리와 무관한 편집기 검사). 미실행: 실제 관리자 웹 로그인 화면에서 신규·수정·템플릿 적용 후 미리보기 확인, 다른 등록 화면 실제 이식.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-20-01 — TODO61 관리자 등록 화면 미리보기 컴포넌트화 계획

- 이유: 우측 인라인 미리보기와 실제 크기 모달을 다른 등록 화면에서 재사용할 수 있도록 화면 책임과 의존성을 정리.
- 변경: TODO61 문서 추가. 인라인 컨테이너·미리보기 모달 분리, 기존 PopupPreview 공유, props·상태 생명주기·타입 및 리소스 인계·회귀 확인 기준 정의. JSON 변환 로직 분리와 API·DB·WPF 변경은 범위에서 제외.
- 주요 파일: docs/design/61_관리자_미리보기_컴포넌트화_TODO.md, version-history/CHANGELOG.md.
- 검증: 현행 등록 화면과 미리보기 호출 구조 및 공용 타입 export 확인. 문서만 변경했으며 빌드·브라우저·Windows 실행 검증은 미실행.
- 상태: 진행 프로세스 구체화 완료. 구현 미착수. 문서 전용 커밋에 포함.

## 2026-10-19-14 — 2026-10-19 문서 전용 커밋 메시지 접두어 정리

- 이유: TODO 문서와 변경 이력만 바꾼 커밋이 `dev:` 접두어로 올라가 있어, 코드 변경 커밋과 구분되도록 `docs:`로 정리.
- 변경: 2026-10-19 커밋 중 TODO 문서·CHANGELOG만 바꾼 5건(57 TODO 추가, 58 TODO 추가, 57-58 상태 수정, 59 TODO 추가, 60 TODO 추가)의 메시지 접두어를 `dev:` → `docs:`로 바꾸도록 이력을 다시 쓰고 main에 강제 푸시(`--force-with-lease`). 파일 내용은 그대로이며 이후 커밋 ID가 모두 바뀌었다. 새 ID: 563e064·0255766·a8dd4fe·f6d5986·f9f6a91(문서), 27efb51(59)·b4e15b5(57)·6136498(60)·06f0c83(58)·b333eed(60-5)·0b2fd8f(55-4)·849a096(55-3)·85a949e(원격 DB). 문서에 남은 이전 ID(TODO58 기준 커밋, 변경 이력의 대조 HEAD)를 새 ID로 고쳤다. Trello TODO55·57·58·59·60 진행 기록의 커밋 ID도 새 값으로 교체.
- 주요 파일: docs/design/58_IMAGE_공통크기필드_모드별기준_TODO.md, version-history/CHANGELOG.md.
- 검증: 재작성 전 상태를 로컬 백업 브랜치 `backup/before-msg-rewrite-20261019`로 보존, 재작성 후 백업과 트리 차이 없음 확인, 강제 푸시 후 로컬·원격 일치.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-19-13 — TODO55-4 원격 개발 DB 17 스크립트 적용 및 적용 도구 추가

- 이유: TODO55-4 서버는 문항·선택지 서식 컬럼을 조회·저장하므로 원격 개발 DB에 17 스크립트가 먼저 있어야 함. 이후 이관 스크립트를 원격 개발 DB에 바로 적용할 수 있도록 실행 경로를 하나로 고정.
- 변경: `db/oracle/tools/apply-dev-db.ps1` 추가 — 원격 개발 DB(192.168.114.71 XE, `zero-rule`, 빈 스키마 접두어)에 `NN_*_oracle.sql` 1개를 실행. 비밀번호는 `application-dev_db.yml` 주석 줄에서 읽고 출력하지 않음, 다른 경로·파일 거부, PowerShell 5.1의 빈 인자·파이프 BOM 문제를 피하려고 `DEFINE 1 = ''` 임시 래퍼(BOM 없음)로 실행 후 삭제. 원격 개발 DB에 17 스크립트 적용. README 적용 현황·도구 절 추가.
- 주요 파일: db/oracle/tools/apply-dev-db.ps1(신규), db/oracle/README.md, version-history/CHANGELOG.md.
- 검증: 빈 접두어 래퍼 방식을 로컬 XE에서 먼저 확인(`SELECT '[&1]'` → `[]`, 파이프 방식은 BOM으로 SP2-0734 재현). 원격 개발 DB에서 17 실행 — 컬럼 3 OK·주석 3 OK·확인 쿼리 3. `PopupQuestionDatabaseTest` 2건(서식 저장·재조회·템플릿 재사용 포함)을 원격 개발 DB 대상으로 실행해 통과(롤백 전용). PowerShell에서 `POPUP_TEST_DB_SCHEMA=''` 설정은 변수 삭제가 되어 첫 실행이 ORA-00942로 실패했고, Git Bash에서 빈 값으로 다시 실행. 미실행: 원격 서버 반영(새 서버 배포).
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-19-12 — TODO55-3 설문·퀴즈 서식 관리자 편집·미리보기 반영

- 이유: 서버가 설문·퀴즈 서식을 저장하게 되어(2026-10-19-11) 관리자 웹에서 콘텐츠 제목·설명, 문항 제목·설명, 선택지 문구를 TEXT와 같은 서식 편집기로 작성하고 미리보기로 확인할 수 있어야 함.
- 변경: `PopupRichTextEditor`에 `compact` 모드(툴바 숨김·낮은 높이, 서식은 우클릭·'서식' 버튼 펼침 패널)와 placeholder 추가. `PopupQuestionEditor`의 문항 제목·설명·선택지 입력과 `PopupEditorDialog`의 설문·퀴즈 콘텐츠 제목·설명을 서식 편집기로 교체(편집기별 선택 범위·패널 분리, 선택지 key를 optionId로 바꿔 삭제 후 내용 섞임 방지, 새 문항·선택지 임시 ID 순번 추가, 문항 템플릿 불러오기 시 편집기 재생성, 글자가 없으면 서식 미전송, 저장 전 서버와 같은 길이 상한 검사). 저장 대상 content 키에 `surveyTitleBlocks`·`descriptionBlocks` 추가. 공용 `PopupRichBlocks`로 미리보기의 콘텐츠 제목·설명, 문항 제목(필수 `*`·선택 안내는 마지막 문단 끝)·설명, 선택지(접근 가능한 이름은 일반 문구) 서식 표시, VIDEO+QUIZ는 WPF와 같이 서식 설명을 퀴즈 머리말에서 숨기지 않음. 도메인 모델에 서식 필드 추가. TODO55 문서(상태·55-1/55-3/55-4 완료·반영 기록·남은 55-10), 인터페이스 명세 §8.4.1(초안 표기 제거·서버 저장 규칙), ALL 명세 갱신. MINIMAL 변경 없음.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/PopupRichBlocks.tsx(신규)·PopupRichTextEditor.tsx·PopupQuestionEditor.tsx·PopupEditorDialog.tsx·SurveyPreview.tsx·PopupPreview.tsx, zero-rule-web/sub/domain/src/model/PopupAdmin.ts, scripts/verify-survey-rich-text-55(.cjs·-entry.tsx, 신규), docs/design/55_SURVEY_QUIZ_FONT_EDIT_확장_TODO.md, docs/interfaces/POPUP_INTERFACE_SPEC.md·WPF_POPUP_ALL_SPEC.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc 오류 0, 변경 파일 eslint 오류 0(기존 CKEditor require 경고 1). 신규 verify-survey-rich-text-55 23건 통과(headless Edge에서 실제 CKEditor 5개 동시 편집 분리, 펼침 패널 색이 선택한 선택지 범위에만 적용, 선택지 삭제 후 ID 유지, 빈 서식 미전송, 제목 빈 값·1000자 초과 차단, 다중 문단, 임시 ID 중복 없음, 미리보기 서식·문단 정렬·들여쓰기·필수 표시 위치·접근성 이름, VIDEO+QUIZ 머리말 규칙). 기존 verify-completion-ux-43 60건·verify-question-template-picker 7건·verify-rich-text-49 40건·verify-image-preview 34건 통과. 미리보기 캡처 확인. 미실행: 실제 관리자 웹 로그인 화면 저장→재조회→WPF 표시 왕복, 인터페이스 Excel·Word·PDF 반영, WPF DPI·창 폭·키보드 실화면.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-19-11 — TODO55-4 설문·퀴즈 서식 서버 저장·API 반영

- 이유: SURVEY·QUIZ 서식(FONT EDIT)은 WPF 표시만 구현되어 있고 서버가 TEXT 외 유형의 서식을 저장·반환하지 않아, 관리자 저장부터 WPF 응답까지 서식이 이어지지 않았다. 55-1 초안의 필드 이름·위치를 확정해 서버 저장 경로를 구현.
- 변경: DB — `17_question_rich_text_oracle.sql`로 `POPUP_QUESTION.TITLE_BLOCKS`·`DESCRIPTION_BLOCKS`, `POPUP_OPTION.TEXT_BLOCKS`(CLOB, NULL = 서식 없음) 추가(멱등), `01` 신규 스키마·README 반영. 콘텐츠 제목·설명 서식은 기존 CONTENT_OPTIONS 저장(DDL 없음). 서버 — `PopupSurveyRichText`가 저장 전에 콘텐츠·문항·선택지 서식을 TEXT와 같은 규칙으로 검증하고 일반 문자열을 서식에서 파생, 필드별 상한(200·2000·1000·2000·1000) 검사, 빈 서식 제거, SURVEY·QUIZ 외 유형의 콘텐츠 서식 키 거부. 정규화 결과로 문항 템플릿 재사용을 비교해 서식만 바뀌어도 새 템플릿 생성. DTO·Entity에 서식 필드 추가(서식 없으면 JSON 키 생략, 기존 생성자 유지), 매퍼 insert·resultMap·select에 세 컬럼 추가, 저장 시 JSON 배열 문자열로 변환·조회 시 배열로 복원(손상 JSON은 문항·선택지 ID와 함께 실패). WPF 응답 정답 키 제거 사본에도 서식 유지.
- 주요 파일: db/oracle/17_question_rich_text_oracle.sql(신규)·01_popup_schema_oracle.sql·README.md, zero-rule-server/domain/.../PopupQuestionDto.java·PopupOptionDto.java·PopupQuestionEntity.java·PopupOptionEntity.java·PopupResponseDto.java·wpf/WpfPopupItem.java, repo/core/.../PopupMapper.java·PopupMapper.xml, service/core/.../PopupSurveyRichText.java(신규)·PopupService.java, 테스트 PopupSurveyRichTextTest(신규)·PopupQuestionDatabaseTest·PopupAdminQuestionsTest, version-history/CHANGELOG.md.
- 검증: 로컬 XE(POPUP)에 17 스크립트 실행 — 컬럼 3 생성, 재실행 시 SKIP. 서버 `gradlew cleanTest test --offline` 149건 중 140 통과·9 skip(Oracle 연동, 실패 0). `POPUP_TEST_DB_PASSWORD`로 실DB 실행 시 신규 서식 왕복 포함 `PopupQuestionDatabaseTest` 2건 통과. 같은 실DB 실행에서 `WpfPopupDatabaseTest` 2건·`WpfApiOracleHttpTest` 2건은 조회 결과 popup=null로 실패 — `WpfPopupDatabaseTest`는 변경 전 HEAD(a88bd22) 별도 작업 트리에서도 같은 2건이 같은 원인으로 실패해 로컬 샘플 데이터 상태 문제로 판단(HTTP 테스트 2건은 HEAD 대조 미실행). 미실행: 원격 개발 DB 17 스크립트 실행, 원격 서버 반영.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영. 배포 순서: DB 17 → 서버.

## 2026-10-19-10 — TODO60 VIDEO+QUIZ 스크롤바 경계 진동 방지 보완

- 이유: 코드 검토에서 TODO60-5 진동 방지 분기가 실행되지 않는 문제 확인. 너비 이력(_lastAspectWidth·_previousAspectWidth)이 NaN으로 시작해 `Math.Abs(width - NaN) >= 0.5`가 항상 false였고, 이력이 갱신되지 않아 본문 높이가 스크롤바 표시 경계에 걸리면 스크롤바 등장 → 영상 너비·높이 감소 → 스크롤바 사라짐 → 높이 증가가 반복될 수 있었다.
- 변경: 너비 이력 갱신을 RecordAspectWidth로 분리해 첫 유효 너비로 초기화. 직전 너비로 스크롤바 폭 이내(시스템 세로 스크롤바 폭 + 16, 설문 스크롤바 실측 차이 27)만큼 되돌아온 경우에만 마지막 높이를 유지하고, 그보다 큰 왕복(창 크기 조절 후 원래 너비 복귀)은 다시 계산해 이력 수정 후 정상 크기 변경이 막히지 않게 함. TODO60 문서 60-5 구현 기록·검증 항목 보완.
- 주요 파일: popup-frameWork/Popup/Views/Contents/VideoPopupView.AspectSizing.cs, scripts/PopupWindowTests/Program.cs, docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md, version-history/CHANGELOG.md.
- 검증: 수정 전 코드에 스크롤바 경계 테스트(짧은 문항 1개·설명 없음, 16:9·3:2, 경계 주변 창 높이 61개를 1 DIP 간격)를 적용해 3:2·창 높이 791 등 12개 높이에서 행 높이 348.93(스크롤바 표시) ↔ 360.42(숨김) 반복 재현. 수정 후 PopupWindowTests 376건 통과(너비 이력 단위 6건, 원래 너비 복귀 재계산, 두 비율 경계 수렴 포함), WPF 빌드 경고·오류 0. 미실행: 실제 Windows 화면에서 창 크기를 손으로 조절하는 재현, DPI 125~200%에서의 스크롤바 폭 차이.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-19-09 — TODO58 IMAGE 공통 크기 필드 통합 및 모드별 크기 기준

- 이유: IMAGE 크기 입력을 공통 popup.width/height 한 쌍으로 통합하고 ADAPTIVE·ORIGINAL은 창 전체, FIT_TO_IMAGE는 이미지 콘텐츠 영역으로 해석을 명확히 하기 위한 계약 변경(TODO58).
- 변경: WPF — PopupResponseDto Width/Height를 nullable로 바꿔 생략을 구분(IMAGE 외 900×620 유지), ImagePopupContentDto 크기 제거, Factory가 최상위 값을 모드별로 매핑(구 서버 content.width/height는 최상위 축이 없을 때만 임시로 읽음), ImagePopupView.ResolveContentArea로 FIT_TO_IMAGE 두 축 지정을 그대로 콘텐츠 영역으로 사용(비율 고정 Uniform·해제 Fill). Demo 샘플·상세옵션·요약 갱신. 서버 — 일반 IMAGE도 popup.width/height(축별 생략 가능)로 검증하고 content.width/height는 거절, 저장은 기존 CONTENT_OPTIONS width/height 그대로, 응답에서 최상위로 이동. 관리자 웹 — 모델 주석, 등록 화면 모드별 라벨·도움말, ORIGINAL 포함 같은 입력, 미리보기·레이아웃 계산을 최상위 크기와 새 영역 규칙으로 변경, 구 응답 content 크기 이관. 인터페이스 명세(§8.2 크기 필드 표·§15.2·필드 표·변경 요약), ALL/MINIMAL, 옵션 가이드 2종, 미리보기 정합 문서, 예제 JSON, Excel(개요·공통·IMAGE), Word 재생성·PDF 재출력(TODO59·60 문구 포함), TODO23 상단 참조·TODO58 구현 기록 갱신. DB 변경 없음.
- 주요 파일: popup-frameWork/Popup/Dtos/PopupResponseDto.cs·ImagePopupContentDto.cs, Factories/PopupFactory.cs, Views/Contents/ImagePopupView.xaml.cs, DemoOptionsWindow(.Fields).cs, DemoWindow.Settings.cs, Services/DemoPopupDataService.cs, scripts/PopupWindowTests/Program.cs, zero-rule-server/service/core/.../PopupService.java(+PopupAdminQuestionsTest), web/api/.../WpfPopupControllerTest.java, zero-rule-web/sub/domain/src/model/PopupAdmin.ts, zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx·PopupPreview.tsx·imagePreviewLayout.ts, scripts/verify-image-preview(.cjs·-entry.tsx), docs/interfaces/*, docs/POPUP_OPTION_GUIDE.md, docs/POPUP_USER_OPTION_GUIDE.md, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/23·58, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. PopupWindowTests 365건(영역 계산·매핑·구 값 호환·IMAGE 외 기본값·TEXT/ADAPTIVE/ORIGINAL 실창 크기 동일·FIT_TO_IMAGE 영역 유지와 설명 가산·Uniform/Fill), ApiDemoTests 69건, RichTextTests 102건 통과, CornerWindowTests 761건(첫 실행은 실제 모니터 배율 왕복 단계에서 1회 실패, 재실행 통과). 서버 `gradlew test --offline --continue` 140건 통과(Oracle 연동 8건 skip, 작성 중 응답 매핑의 Double 언박싱 NPE를 테스트로 발견해 수정). 웹 tsc 오류 0·변경 파일 eslint 통과, verify-image-preview 34건·verify-completion-ux-43 60건·verify-rich-text-49 40건(첫 실행 1회 타이밍 실패, 재실행 통과)·verify-question-template-picker 7건 통과. 명세 JSON 블록 37개·예제 JSON 3개 파싱, Excel 패키지 파트 손실 없음. 미실행: DPI·다중 모니터·FULLSCREEN 실화면, 실제 관리자 웹 저장·재조회, 원격 개발 서버 반영과 구 WPF 조합 확인.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영. 배포 순서: 새 WPF → 서버.

## 2026-10-19-08 — TODO60 VIDEO+QUIZ 원본 비율 기반 영상 영역 할당

- 이유: 영상 결합 화면이 제목·설명을 포함한 영상 뷰 전체를 300 DIP로 고정해 실제 재생 공간이 줄고 원본 비율과 맞지 않아, WPF와 관리자 미리보기에서 원본 비율·실제 가용 너비로 재생 영역을 배정(TODO60).
- 변경: WPF — VideoQuizPopupView의 고정 300 행을 Auto로 바꾸고 VideoPopupView 재생 행(VideoRow)만 W × h / w로 계산(VideoPopupView.AspectSizing.cs, 메타데이터 전·실패 16:9, 상한 = 부모 스크롤 높이 × 0.7, 하한 180, 스크롤바 진동 방지, 전체화면 중 계산 보류). WebView2 HTML 메시지에 videoWidth/videoHeight·문서 loadId와 resize 이벤트 추가(다른 문서 메시지 무시, resize는 재생 상태 계산 전 반환), MediaElement는 NaturalVideoWidth/Height 사용. 단독 VIDEO는 기존 * 행 유지. 관리자 웹 — VIDEO+QUIZ 미리보기 자리표시자를 AspectVideoArea(HTML video 메타데이터 + ResizeObserver, URL 변경 시 비율 초기화)로 교체. ALL 명세·미리보기 정합 문서·TODO60에 확정 초기값과 구현 기록 추가. API 필드 변경 없음.
- 주요 파일: popup-frameWork/Popup/Views/Contents/VideoPopupView.AspectSizing.cs(신규), Views/Contents/VideoPopupView.xaml(.cs), Views/Contents/VideoQuizPopupView.cs, scripts/PopupWindowTests/Program.cs, zero-rule-web/main/src/features/RgstPop/AspectVideoArea.tsx(신규)·PopupPreview.tsx, scripts/verify-completion-ux-43.cjs, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. PopupWindowTests 347건 통과(계산 예시 4종·상한·하한, 실창 16:9→4:3→9:16 전환, 잘못된 크기·다른 loadId 무시, 창 너비 재계산, 시청량·잠금 불변, 단독 VIDEO 유지), ApiDemoTests 69건·CornerWindowTests 761건·RichTextTests 102건 통과. Demo VIDEO+QUIZ 실창 캡처(푸터 ON/OFF)로 592×252 영상의 재생 행 348.93(너비 817)·레터박스 없음·제목/설명 분리 확인. 웹 tsc 오류 0·변경 파일 eslint 통과, verify-completion-ux-43 60건 통과(Demo 영상 실제 메타데이터 — Edge는 593×252 보고). 미실행: HTTP 영상(WebView2) 실재생 메타데이터 수신, 세로·정사각·회전 영상 파일, DPI·전체화면 왕복 실조작, 실제 관리자 웹 화면.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영. 상한·하한은 초기값으로 실제 세로 영상 비교 후 조정 가능.

## 2026-10-19-07 — TODO57 완료 전 닫기 옵션 폐기 및 Overlay·완료·나중에 보기 역할 분리

- 이유: 완료 전 이탈 허용(allowCloseBeforeComplete)과 나중에 보기의 역할 중복을 정리하고, 화면 버튼은 완료 기준, 외부 닫기는 Overlay, 완료 전 연기는 showLater로 판단하도록 책임 분리(TODO57).
- 변경: WPF — DTO·PopupOptions·Factory에서 필드 제거(구 JSON 필드는 무시). 일반 VIDEO 닫기 버튼은 시청 기준 전 항상 비활성, VIDEO+QUIZ 보조 닫기는 재생 실패 때만 표시. OnClosing의 시청 기준 창 닫기 취소를 없애 외부 닫기는 Overlay 정책(출구 없음·앱 종료 예외 유지)으로만 판단 — Overlay 꺼짐은 시청 전에도 닫히고 VIDEO_WATCHED로 기록, 켜짐은 시청 후에도 Alt+F4 차단. Demo 상세옵션 항목 삭제, VIDEO·VIDEO+QUIZ 샘플에 showLater 적용. 서버 — PopupResponseDto·WpfPopupItem·AdminPopupSaveCommand·PopupEntity·PopupService·PopupMapper에서 필드 제거, DB 컬럼 ALLOW_CLOSE_BEFORE_COMPLETE_YN은 존치·미사용(DROP 없음). 관리자 웹 — 모델·편집 스위치 삭제, 완료 비율·나중에 보기·배경 클릭 차단 설명을 새 역할로 변경, 미리보기 VIDEO 잠금 항상 적용·VIDEO+QUIZ 보조 닫기 제거. 명세(인터페이스·ALL·MINIMAL)·옵션 가이드 2종·미리보기 정합 문서·예제 JSON·Excel 정의서(폐기 표기·Sample JSON) 갱신, Word 재생성·PDF 재출력. TODO57에 영향 경로·구 클라이언트 호환(구 WPF는 필드 누락 시 true로 동작 → 새 WPF 배포 후 서버 반영) 기록.
- 주요 파일: popup-frameWork/Popup/Dtos/PopupResponseDto.cs, Models/PopupOptions.cs, Factories/PopupFactory.cs, Views/Windows/PopupWindow.xaml(.cs), Views/Contents/VideoPopupView.xaml.cs(주석), DemoOptionsWindow.Fields.cs, Services/DemoPopupDataService.cs, scripts/PopupWindowTests/Program.cs, zero-rule-server/domain/.../PopupResponseDto.java·PopupEntity.java·AdminPopupSaveCommand.java·wpf/WpfPopupItem.java, service/core/.../PopupService.java(+테스트 3종), repo/core/.../PopupMapper.xml, zero-rule-web/sub/domain/src/model/PopupAdmin.ts, zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx·PopupPreview.tsx, scripts/verify-completion-ux-43(.cjs·-entry.tsx), docs/interfaces/*, docs/POPUP_OPTION_GUIDE.md, docs/POPUP_USER_OPTION_GUIDE.md, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, api/examples/wpf-popups-response.json, docs/design/57_완료전닫기옵션_폐기_역할분리_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. PopupWindowTests 329건 통과(VIDEO·VIDEO+QUIZ × Overlay ON/OFF × 시청 전/후, 구 필드 true/false 무시, 재생 실패, 출구 없음, 앱 종료, Overlay 꺼짐 외부 닫기 결과 VIDEO_WATCHED, LATER 회귀), ApiDemoTests 69건·RichTextTests 102건·CornerWindowTests 761건 통과. 서버 `gradlew test --offline --continue` 139건 통과(Oracle 연동 8건 skip — DB 접속 정보 미설정). 웹 tsc 오류 0·변경 파일 eslint 통과, verify-completion-ux-43 56건 통과. 예제 JSON·Excel Sample JSON 파싱, Excel 패키지 파트 손실 없음 확인. 미실행: 실제 Windows 버튼·Alt+F4·시스템 메뉴 실조작, 관리자 웹 실화면 저장·재조회, 원격 개발 서버·DB 반영과 구 WPF 조합 확인, 로컬 전용 BehaviorTests 갱신.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-19-06 — TODO59 VIDEO+QUIZ 중간 notice 제거

- 이유: 영상 설명 아래·퀴즈 위의 시스템 안내가 하단 시청/제출 안내와 중복돼 제거(TODO59).
- 변경: VideoQuizPopupView의 _notice와 전용 행 제거(본문 영상·퀴즈 2행). 잠금 사유 문구를 VideoQuizPopupView.LockedReason으로 모아 PopupWindow 푸터가 사용. 푸터 숨김(showFooter=false) 조합은 본문 제출 영역 진행 문구·제출 HelpText에 잠금 사유를 표시하고 해제 후 필수 응답 문구로 복귀(SurveyPopupView.SetLockedReason). 잠금·해제·제출 로직은 유지. 관리자 웹 미리보기의 같은 중간 안내도 제거. ALL 명세·미리보기 정합 문서·TODO59 구현 기록 갱신.
- 주요 파일: popup-frameWork/Popup/Views/Contents/VideoQuizPopupView.cs, Views/Contents/SurveyPopupView.xaml.cs, Views/Windows/PopupWindow.xaml.cs, scripts/PopupWindowTests/Program.cs, zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx, scripts/verify-completion-ux-43.cjs, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/59_VIDEO_QUIZ_중간안내제거_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0, PopupWindowTests 305건 통과(TODO59 신규 포함), 웹 tsc 오류 0, verify-completion-ux-43 56건 통과. WPF 실화면·실제 관리자 웹 화면 확인은 미실행.
- 상태: 커밋에 포함(커밋 직전 기록). 원격 반영.

## 2026-10-19-05 — TODO60 VIDEO+QUIZ 원본 비율 영역 할당 등록

- 이유: 영상 결합 화면의 고정 300 DIP 영역을 원본 영상 비율·실제 가용 너비에 맞추고 관리자 미리보기와 일치시킬 필요.
- 변경: 브라우저 메타데이터 기반 크기 수집, WebView2→WPF 전달, 재생 화면/제목/설명 높이 분리, 창 크기 변경·세로 영상 상한·로딩/실패 예외 및 Front 인계를 TODO60에 기록. 기본 비율·최대 높이 수치는 구현 전 구체화 대상으로 구분.
- 주요 파일: docs/design/60_VIDEO_QUIZ_원본비율_영역할당_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 영상 결합 300 DIP 레이아웃과 논의 범위 대조. 문서만 작성, 실행 테스트 미실행.
- 상태: 진행 프로세스 구체화 완료 · 구현 대기. Trello 같은 목록에 등록.

## 2026-10-19-04 — TODO59 VIDEO+QUIZ 중간 notice 제거 등록

- 이유: 영상 설명 아래·퀴즈 위의 시스템 안내가 하단 시청/제출 안내와 중복됨.
- 변경: 중간 _notice 및 전용 여백 제거, 하단 안내·잠금 로직 유지, 푸터 숨김 조합 검증을 TODO59로 등록. Description 공통화는 명시적 보류로 기록하고 문항 설명 통합·영역별 설명·TEXT 링크 삭제와 작업 범위를 구분.
- 주요 파일: docs/design/59_VIDEO_QUIZ_중간안내제거_TODO.md, version-history/CHANGELOG.md.
- 검증: 현재 VideoQuizPopupView.cs의 notice 생성·완료 갱신과 PopupWindow의 하단 안내 확인. 문서만 변경, 실행 테스트 미실행.
- 상태: 진행 프로세스 구체화 완료 · 구현 대기. Trello 같은 목록에 등록.

## 2026-10-19-03 — TODO57·58 계획 작성 완료 상태 정정

- 이유: TODO 작성 완료와 구현 진행 상태를 구분하기 위한 상태 정합성 보완.
- 변경: TODO57·58 문서 상태를 진행 프로세스 구체화 완료·구현 대기로 정정하고 Trello 카드도 같은 목록으로 이동. TODO 작성만 완료된 항목은 구체화 완료로 분류한다.
- 주요 파일: docs/design/57_완료전닫기옵션_폐기_역할분리_TODO.md, docs/design/58_IMAGE_공통크기필드_모드별기준_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 문서에서 TODO57·58 미구현, TODO54~56 구현 기록 확인. 상태 변경만 수행했으며 실행 테스트는 해당 없음.
- 상태: 문서·Trello 상태 정정 완료. 구현은 미착수.

## 2026-10-19-02 — TODO58 IMAGE 공통 크기 필드 및 모드별 기준 등록

- 이유: 이미지 크기 입력을 공통 width/height 한 쌍으로 통합하고 모드별 창/콘텐츠 기준을 명확히 할 필요.
- 변경: ADAPTIVE·ORIGINAL은 창 전체 크기, FIT_TO_IMAGE는 이미지 콘텐츠 크기에 부가 영역을 더하는 계약을 TODO58에 기록. content.width/height 제거 계획, 등록 화면 라벨·도움말, 호환 전환·최소/최대·클리핑·Demo·검증·Front/Server 인계 포함. TODO23에 후속 계획 참조 추가.
- 주요 파일: docs/design/58_IMAGE_공통크기필드_모드별기준_TODO.md, docs/design/23_IMAGE_크기모드_단순화_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO23과 확정 방향 대조. 문서만 작성, 코드 변경·빌드·실화면 검증 미실행.
- 상태: 진행 확정 · 구현 대기. Trello 등록, TODO와 함께 커밋.

## 2026-10-19-01 — TODO57 완료 전 닫기 옵션 폐기 및 역할 분리 등록

- 이유: 완료 전 이탈 허용과 나중에 보기의 옵션 중복을 정리하고 완료 기준·외부 닫기·연기 동작의 책임을 명확히 할 필요.
- 변경: allowCloseBeforeComplete 폐기 계획과 일반 VIDEO 버튼의 completionRatio 기반 고정 잠금, Overlay 기반 외부 닫기, showLater 기반 연기를 TODO57로 등록. 영상 결합 QUIZ·재생 실패·앱 종료·시청 결과·구 클라이언트 호환 및 Front/Server 인계 범위 포함.
- 주요 파일: docs/design/57_완료전닫기옵션_폐기_역할분리_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 닫기 코드·계약과 합의된 행동 기준 대조. 문서만 작성했으며 코드 변경·빌드·실행 검증 미실행.
- 상태: 진행 확정 · 구현 대기. Trello 등록, TODO와 함께 커밋.

## 2026-10-18-15 — 20261018 폐쇄망 반입본 생성

- 이유: 20261017 반입 이후의 나중에 보기(TODO52-2, DB 16 포함)·Demo UI(TODO54)·설문·퀴즈 서식 표시(TODO55 초안)·설문 디자인 버전과 V2 화면(TODO56, WPF·관리자 웹 미리보기)·소유자 창 종료 결과 수정을 폐쇄망에 반입하기 위해 새 반입본 필요. 서버·웹·WPF가 모두 바뀌어 네 묶음을 모두 새로 만듦.
- 변경: main 62b755d를 깨끗한 worktree(.offline-verify/wt-20261018)로 꺼내 scripts/export-offline-package.ps1(-IncludeMockSso -NoZip)로 offline-export/20261018 생성(작업 트리의 개발 PC 전용 미커밋 application-local.yml 제외 목적). 기존 번호 체계(1-zero-rule-server·2-zero-rule-web·3-popup-frameWork·4-docs)로 정리. 서버 A 88·M 7, 웹 A 9·M 11·D 2, WPF 소스 93, 문서 95 파일. MockSso 개인 launchSettings 제외. DELETE-SINCE-20260930.txt 누적 목록 갱신과 함께 20260930 기준에 잡히지 않는 20261017 이후 삭제(Views/Contents/SurveyStyles.xaml)를 별도 구역으로 추가. README-IMPORT.md(DB 16 → 서버 → 웹·WPF 순서, 호환성, 설계 52~56 변경)와 묶음별 패치노트(README-PATCH-1·2·3) 작성. 묶음별 TAR·통합 TGZ·SHA256 생성.
- 주요 파일: offline-export/20261018/ (Git 제외), .offline-verify/package-20261018.ps1·finalize-20261018.ps1 (Git 제외), version-history/CHANGELOG.md.
- 검증: 반입본 WPF 소스와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·폴더형 publish와 -SingleFile publish 성공(popupSample.exe 1개, 91,721,038바이트). 반입 소스 개인 PC 절대경로 검사 통과. TAR별 파일 수·경로 대조, 제외 대상 누출 검사, TGZ 해제 후 TAR 체크섬 대조, 데모 영상 해시 대조. 폐쇄망 기존 소스 병합·빌드, 폐쇄망 DB 16 적용, 폐쇄망 PC 실행은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함.

## 2026-10-18-14 — TODO56 관리자 웹 미리보기 V2 반영

- 이유: 반입본 생성 전에 관리자 웹 미리보기도 WPF 디자인 V2(TODO56)와 같은 화면으로 맞추기로 결정(인계 대신 직접 반영).
- 변경: SurveyPreview.tsx 디자인 버전 객체에 V1·V2 동작 플래그(flatQuestions·choiceRadius·selectedBold·selectedRing·rowCheckAlways·choiceHint)와 색 추가. V2: 흰 본문, 문항 카드 없이 구분선(마지막 제외), 선택지 라운드 6, 라디오·체크박스 표시 없음, 선택 = #171717 2px 테두리(inset, 크기 불변) + 세로형만 선택 시 체크, 선택해도 굵기·색 불변, 포커스 바깥 점선, 제목 끝 "하나 선택"/"여러 개 선택 가능"(aria-describedby). V1은 기존 카드형 동작 유지. PopupPreview.tsx 필수 응답 문구를 WPF와 같게 변경. verify-completion-ux-43에 TODO56 V2 검증 6건 추가·문구 기대값 갱신. TODO56 진행 기록 갱신.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/SurveyPreview.tsx, zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx, scripts/verify-completion-ux-43.cjs, docs/design/56_SURVEY_QUIZ_선택상태_응답안내_UX_TODO.md, version-history/CHANGELOG.md.
- 검증: 웹 tsc 오류 0, eslint 경고 없음, headless Edge 하네스 56건 통과(신규 6), 하네스 캡처로 미리보기 화면 확인. 실제 관리자 웹(브라우저·Next 개발 서버) 화면은 미확인.
- 상태: 커밋에 포함(커밋 직전 기록).

## 2026-10-18-13 — TODO56 설문·퀴즈 선택 상태·응답 안내 UX(WPF, 디자인 V2 반영)

- 이유: 미선택 체크가 선택처럼 보이고 단일/복수 선택 외형이 같아 혼동(TODO56). 새 버전을 만들지 않고 최신 디자인 V2에 직접 반영하기로 결정, V1은 원복용으로 보존. 원/사각형 표시기를 1차 구현했으나 라디오·체크박스 표시기 없이 선택 후에만 체크를 보이는 방식으로 결정.
- 변경: SurveyStyles.V2.xaml 선택지 템플릿을 행·Chip 2개로 정리(단일·복수 공용, 표시기 없음). 선택 전 체크 숨김(행 오른쪽 28 자리 예약), 선택 = 2px 링 층(크기 불변) + 행만 #171717 체크(가로형 Chip은 체크 자리를 비우면 왼쪽 여백이 어색해 체크 없이 링만, 좌우 여백 동일, SurveyChipCheckWidth 0), 선택 시 SemiBold·Foreground 변경 제거, 포커스는 링 바깥 점선 FocusVisualStyle, 비활성은 선택 표시 유지. 디자인 키 SurveyReserveSelectedBold(V2 False — 굵은 글자 높이 예약 해제)·SurveyShowChoiceHint(V2 True)·SurveyIndicatorBorder 추가(V1은 키 없음 = 기존 동작). SurveyPopupView: 단일 "하나 선택"/복수 "여러 개 선택 가능" 안내 줄과 HelpText, 필수 응답 문구 "필수 응답 n/m · k문항 남음"/"필수 응답 m/m 완료"(버전 공통). TODO56 진행 기록, popup-frameWork README, 웹 SurveyPreview 인계 주석 갱신.
- 주요 파일: popup-frameWork/Popup/Views/Contents/SurveyDesigns/SurveyStyles.V2.xaml, Views/Contents/SurveyPopupView.xaml.cs, scripts/PopupWindowTests/Program.cs, scripts/RichTextTests/Program.cs, docs/design/56_SURVEY_QUIZ_선택상태_응답안내_UX_TODO.md, popup-frameWork/README.md, zero-rule-web/main/src/features/RgstPop/SurveyPreview.tsx(주석), version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. PopupWindowTests 260건 통과(SURVEY·QUIZ × 단일/복수 × 세로/가로 표시기 없음·선택 전 체크 없음·선택 체크·링·굵기/색/크기 불변·비활성·안내, V1 안내 없음). RichTextTests 102건(서식 선택지 선택 시 Run 서식 유지, V1 상속 경로), ApiDemoTests 69건 통과. Demo 설문 실화면으로 미선택·선택·키보드 포커스 동시 표시 확인. 방향키·Space 실조작, 화면 읽기 프로그램, DPI 125~200%, 최소 창, VIDEO+QUIZ 실화면은 미확인. 웹 미리보기는 미변경(Front 인계 — 현재 TODO56 이전 V2 표시·"필수 문항" 문구, verify-completion-ux-43은 웹 문구 기준이라 영향 없음).
- 보완(56-10~13, V2에 반영): 원격 후속 TODO(2026-10-18-12)의 별도 버전 제안 대신 V2를 수정. V2 본문 흰색, 문항 카드 표면·라운드·좌우 Padding 제거와 문항 사이 구분선(마지막 제외, BuildQuestions에서 제거), 선택지·링 라운드 6·포커스 9, 선택 방식 안내를 제목 끝 12 크기 보조색 Run으로 이동, Demo "설문 (디자인 평가)"(DEMO-SURVEY-PLAIN, 실제 문구·서식 없음) 추가와 Demo 화면·게이트웨이·테스트 유형 필터(SURVEY_PLAIN) 반영. 주요 파일 추가: Services/DemoPopupDataService.cs, Services/DemoPopupGateway.cs, DemoWindow.xaml, DemoWindow.Settings.cs. 검증: WPF 빌드 경고·오류 0, PopupWindowTests 298건·RichTextTests 102건·ApiDemoTests 69건 통과, 디자인 평가 샘플 실화면 캡처 확인. 웹 미리보기 미변경(Front 인계).
- 상태: 커밋에 포함(커밋 직전 기록). 웹 미리보기 Front 인계 대기.

## 2026-10-18-12 — TODO56 문항 카드 중첩 축소 및 디자인 비교 후속 등록

- 이유: 선택 UX 개선 후 반복되는 둥근 카드 구성과 서식 검증용 데이터가 실제 설문 화면 평가를 어렵게 해 후속 디자인 범위를 구체화.
- 변경: TODO56 기본 원형·사각형 표시기 기준을 제거 방향으로 정정. 56-10~14에 흰 본문·문항 카드 제거·구분선, 선택지 라운드 축소, 제목 옆 선택 안내, 실제 문구/서식 검증 샘플 분리, 기존 디자인 버전 보존과 비교 검증을 추가.
- 주요 파일: docs/design/56_SURVEY_QUIZ_선택상태_응답안내_UX_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main 문서·디자인 버전 이력·공유 화면과 요구 범위 대조. 문서만 수정, 코드·빌드·실화면 동작 검증 미실행.
- 상태: 후속 TODO 등록, 구현 대기. 기존 구현 완료 상태는 별도 검증 대상으로 유지.

## 2026-10-18-11 — SURVEY·QUIZ 문항 디자인 버전 관리(V1·V2, 설정으로 선택)

- 이유: 문항 디자인이 다시 바뀌거나 원복될 수 있어 디자인을 버전별로 보존하고 코드 수정 없이 고를 수 있게 함. 선택 위치는 WPF 설정 파일(앱 전체)로 결정, API 계약은 변경하지 않음.
- 변경: SurveyStyles.xaml을 버전별 완결 사본 Views/Contents/SurveyDesigns/SurveyStyles.V1.xaml(8a1db82 시점 무채색, 콘텐츠 배경 흰색·Chip 체크 폭 0 키만 추가)·V2.xaml(2026-10-18-09 색 규칙)로 분리. SurveyDesign.cs(버전 목록·Latest=V2·Current·Normalize·CreateResources) 추가, SurveyPopupView는 XAML 리소스 대신 생성자에서 InitializeComponent 전에 버전 리소스를 넣음. 가로형 서식 선택지 폭 계산은 버전 키 SurveyChipCheckWidth 사용. appsettings.json PopupApi.SurveyDesignVersion(기본 V2, 없거나 모르는 값은 최신 + Debug 로그) 추가, PopupClientSettings·MainWindow 설정 읽기 반영. 관리자 웹 미리보기 SurveyPreview.tsx에 surveyDesigns(V1·V2)와 SURVEY_DESIGN_VERSION 상수, 버전별 Chip 체크 표시. popup-frameWork README 설정 표·디자인 설명 갱신.
- 주요 파일: popup-frameWork/Popup/Views/Contents/SurveyDesign.cs, Views/Contents/SurveyDesigns/SurveyStyles.V1.xaml·V2.xaml(구 SurveyStyles.xaml), SurveyPopupView.xaml(.cs), Models/PopupClientSettings.cs, MainWindow.xaml.cs, appsettings.json, zero-rule-web/main/src/features/RgstPop/SurveyPreview.tsx, scripts/PopupWindowTests/Program.cs, popup-frameWork/README.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. PopupWindowTests 219건 통과(신규 4: 기본 버전 V2, 설정 값 정규화, V1 본문·문항 카드 색, V1 선택 색·Chip 체크 없음). RichTextTests 101건, ApiDemoTests 69건 통과. 웹 tsc 오류 0, verify-completion-ux-43 50건 통과. EXE 옆 appsettings.json에 V1을 지정해 Demo 설문 실화면이 기존 무채색으로 돌아오는 것 확인(확인 후 파일 삭제). 웹 미리보기 V1 브라우저 화면은 미확인.
- 상태: 커밋에 포함(커밋 직전 기록).

## 2026-10-18-10 — TODO56 설문·퀴즈 선택 상태 및 응답 안내 UX 등록

- 이유: 미선택 체크 표시와 단일/복수 선택의 공통 외형으로 인한 혼동을 줄이고 FONT EDIT 적용 후 선택·포커스·응답 안내를 명확하게 할 필요.
- 변경: TODO56에 표시기 분리, 선택 상태 조합, 서식·레이아웃 보존, 선택 방식 안내, 필수 응답/제출 안내, 키보드, 샘플·Front 인계, 회귀 검증을 9개 작업으로 구체화. 기존 흰 카드·회색 배경과 응답·채점·완료 정책 유지. Trello 진행 확정 등록.
- 주요 파일: docs/design/56_SURVEY_QUIZ_선택상태_응답안내_UX_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 TODO55·SurveyStyles.xaml·변경 이력과 범위 대조. 문서 작업만 수행했으며 코드 변경·빌드·실화면 검증은 미실행.
- 상태: TODO 작성 완료, 구현 대기. 이 기록은 TODO 문서와 같은 커밋에 포함.

## 2026-10-18-09 — SURVEY·QUIZ 화면 색 규칙 변경(콘텐츠 배경·문항·선택지·선택 강조)

- 이유: 설문·퀴즈 화면 영역별 색 규칙 정리. 콘텐츠 배경 옅은 회색 #F5F6F8, 문항 영역 흰색, 선택지 기본 흰색 + 연한 회색 테두리, 선택된 선택지 강조색 테두리 + 체크 표시, 기본 글자색 #222222. 강조색은 팝업 공통 강조색 #171717, 적용 범위는 SurveyPopupView를 쓰는 SURVEY·QUIZ·VIDEO+QUIZ로 결정.
- 변경: SurveyStyles.xaml 색 토큰(콘텐츠 배경 추가, 문항 카드 #FFFFFF, 글자 #222222, 선택 배경 흰색, 선택 테두리·체크 #171717). 가로형 Chip에 세로형과 같은 체크 표시 추가(선택 전에도 옅게 자리를 차지해 선택 시 폭 변화 없음), 서식 선택지 폭 계산에 Chip 체크 폭 22 반영. PopupWindow가 설문 콘텐츠면 본문 테두리 배경(여백·푸터 포함)을 콘텐츠 배경으로 칠함(영상 창 표면 복사 전). 관리자 웹 미리보기(SurveyPreview·PopupPreview)도 같은 색·Chip 체크로 맞춤. popup-frameWork README 설명 갱신(설계 20·22 문서는 당시 기록으로 유지).
- 주요 파일: popup-frameWork/Popup/Views/Contents/SurveyStyles.xaml, SurveyPopupView.xaml(.cs), popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs, zero-rule-web/main/src/features/RgstPop/SurveyPreview.tsx·PopupPreview.tsx, scripts/PopupWindowTests/Program.cs, popup-frameWork/README.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. PopupWindowTests 215건 통과(신규 12: SURVEY·QUIZ 본문·콘텐츠 배경, 문항 카드, 세로·가로 선택지 기본/선택 색·체크). RichTextTests 101건, ApiDemoTests 69건 통과. 웹 tsc 오류 0, verify-completion-ux-43 50건 통과. Demo 설문 샘플 실화면 캡처로 기본·선택 상태 확인. VIDEO+QUIZ 실화면, 웹 미리보기 브라우저 화면은 미확인.
- 상태: 커밋에 포함(커밋 직전 기록).

## 2026-10-18-08 — 소유자 창 종료 시 팝업 결과의 시청량·다시 보지 않기 누락 수정

- 이유: 소유자 창(MainWindow·DemoWindow)이 닫히면 Win32가 소유 팝업을 함께 파괴해 팝업의 Closing 없이 Closed만 발생. Closing에서 하던 영상 시청량 기록과 "다시 보지 않기" 체크 기록이 빠져 VIDEO_WATCHED·HIDDEN이 CLOSED로 저장되었다(설계 44 결함 1 후속, 이번 변경 이전부터 있던 결함).
- 변경: PopupManager가 Closing 발생 여부를 기록하고, Closing 없이 Closed만 온 경우 Closed 대체 저장 전에 시청량(GetFinalProgress)과 다시 보지 않기 체크(PopupWindow.RecordDoNotShowAgainChoice, internal로 변경)를 읽는다. Closing을 거친 기존 경로는 그대로.
- 주요 파일: popup-frameWork/Popup/Managers/PopupManager.cs, popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs, scripts/PopupWindowTests/Program.cs, version-history/CHANGELOG.md.
- 검증: PopupWindowTests 203건 통과(소유자 종료 VIDEO 시청량 30초·TEXT HIDDEN 신규). 수정 전 VIDEO가 CLOSED(시청량 없음)로 저장되어 실패함을 확인, 체크 기록 호출만 빼도 TEXT가 CLOSED로 실패(변이 확인). ApiDemoTests 69건 통과, WPF 빌드 경고·오류 0. 실제 앱 종료 화면 확인은 미실행.
- 상태: 커밋에 포함(커밋 직전 기록).

## 2026-10-18-07 — TODO55 설문·퀴즈 서식 계약 초안·WPF 표시

- 이유: TEXT 서식을 설문·퀴즈의 제목·설명·문항·선택지로 확장(TODO55). 서버 저장 경로 결정 전이라 계약 초안과 WPF 표시를 먼저 진행.
- 결정: 필드 이름 `<필드>Blocks`(surveyTitleBlocks·descriptionBlocks·titleBlocks·descriptionBlocks·options[].textBlocks), TEXT와 같은 문단·구간 구조. 서식이 없거나 깨지면 일반 문자열. 명세에는 초안으로 표시.
- 변경: 55-1 필드 매핑·우선순위·상한·저장 경로 인계를 TODO55에 기록. WPF DTO·모델·Factory·SurveyPopupView 서식 표시(머리말·문항 제목/설명·선택지, 필수 표시 위치, 접근성 이름 유지, 선택지 폭 제한). Demo 설문 샘플 서식 추가, 옵션 창 `*Blocks` JSON 편집과 저장 시 일반 문자열 파생·상한 검사. 인터페이스 명세 §8.4.1·§9 표(초안), ALL 명세 행 추가.
- 주요 파일: popup-frameWork/Popup/Dtos/Survey*Dto.cs, Models/SurveyQuestion.cs·SurveyOption.cs, Factories/PopupFactory.cs, Views/Contents/SurveyPopupView.xaml(.cs), Services/DemoPopupDataService.cs, DemoOptionsWindow(.Fields).cs, scripts/RichTextTests/Program.cs, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/design/55_SURVEY_QUIZ_FONT_EDIT_확장_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. RichTextTests 97건(신규 12), ApiDemoTests 69건, PopupWindowTests 197건 통과. 변이 확인(선택지 서식 표시 제거 시 실패). 처음 넣은 VIDEO+QUIZ 머리말 조건은 변이로도 결과가 같아 불필요함을 확인하고 제거(숨김 대상이 일반 문자열 TextBlock뿐). Demo 앱 설문 샘플 실화면 캡처 확인. 서버·관리자 웹·미리보기 미변경, Excel/Word/PDF 미반영(확정 후), MINIMAL 변경 없음.
- 상태: 커밋에 포함(커밋 직전 기록). 55-3·55-4 Front/Server 인계 대기.
- 보완(리뷰 반영): 서식 선택지가 문단에 기본 글꼴·크기·굵기·색을 고정해 bodyFontSize와 선택 강조(굵기·색 트리거)를 상속하지 못하던 문제 수정 — 선택지 문단은 글꼴 속성을 고정하지 않고 Run 지정 서식만 우선. ApplyBodyFontSize 후 문항 제목·설명·선택지 서식 문단의 기울임 여유를 다시 계산하고, 상속 크기가 정해지는 Loaded에서도 재계산. 검증: RichTextTests 101건 통과(신규 4: 크기 상속, 기울임 여유 재계산, 선택 강조 상속·Run 서식 유지, 제목 +4 유지), 변이 확인(상속 해제·재계산 제거 시 각각 실패). 실제 잘림 여부 Windows 화면 확인은 미실행. 커밋에 포함.

## 2026-10-18-06 — TODO54-6~11 Demo 연결·로그·실행 상태·초기화 구분

- 이유: API 모드 연결 입력이 작업 영역을 차지하고 현재 대상·인증 상태가 한눈에 보이지 않음. 로그 종류 구분과 실행 중 상태 표시가 없고 로컬 모드는 진행 중 버튼이 막히지 않음.
- 변경: 연결·인증 설정 접기 영역과 대상·인증 요약(토큰 값 미표시, 적용 시 접힘·입력 오류 시 펼침), 로컬 SSO·로그인 테스트 접기. 로그 `[조회]/[결과]/[로그인]` 구분, HTTP 기록 선택 시 상태·시간 요약, 퀴즈 점수의 결과 줄 통합·점수 상자 조건부 표시. 실행 상태 줄과 로컬 진행 중 실행 버튼 잠금. 초기화 3종 범위 안내. README 2곳 Demo 안내 갱신.
- 주요 파일: popup-frameWork/Popup/DemoWindow.xaml, DemoWindow.xaml.cs, DemoWindow.Api.cs, popup-frameWork/README.md, README.md, scripts/ApiDemoTests/Program.cs, docs/design/54_Demo_UI_UX_상세옵션_정리_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. ApiDemoTests 69건(신규 6: 로그 구분 판정, 연결 접힘·요약 내용·토큰 미노출, 팝업 표시 중·대기 상태, 로그 구분 표시, 로컬 초기 대기·버튼 활성), RichTextTests 85건, PopupWindowTests 197건 통과. 앱 실행 화면 캡처로 로컬 샘플 실행 중 상태 줄·버튼 잠금·로그 구분 확인. DPI·Tab 순서·키보드 조작 점검은 미실행(54-10 남음).
- 상태: 커밋에 포함(커밋 직전 기록).

## 2026-10-18-05 — TODO54-1~5 Demo 화면 구조·상세옵션 UX 정리

- 이유: Demo 기능 증가로 API 모드 주 실행이 스크롤 아래에 묻히고, 상세옵션이 섞인 그룹·비활성만으로 된 조건 표시·기본값/변경값 구분 부재로 탐색과 입력이 어려움.
- 결정: 모드는 실행 인자 유지 + 화면 표시. 상세옵션은 모달 유지·그룹 탭 정리. 복사본 편집 후 설정 적용 때만 반영, 취소 시 원본 유지. API 수신 원문은 편집하지 않음.
- 변경: 54-1 현행 기능 19개를 유지/통합/접기/이동으로 분류하고 옵션 창 문제·작은 창 문제를 TODO54에 기록. DemoWindow — 모드 배지·전환 안내, 왼쪽 패널 하단 고정 실행 영역(로컬: 샘플 실행·전체 실행·상태 초기화, API: 팝업 조회·미전송 재전송), 안내 문구 정정. DemoOptionsWindow — 그룹 탭 6종, 같은 탭 하위 입력 숨김·다른 탭/모드 의존 입력 비활성+사유, 범위·샘플 기본값 안내, 입력 즉시 검증·오류 위치 이동, 변경됨 표시·변경 개수, 탭별 기본값 복원, 숨김·비활성 입력 미적용. 기본값 기준으로 샘플 원본을 전달.
- 주요 파일: popup-frameWork/Popup/DemoWindow.xaml, DemoWindow.Api.cs, DemoWindow.Settings.cs, DemoOptionsWindow.cs, DemoOptionsWindow.Fields.cs, scripts/ApiDemoTests/Program.cs, docs/design/54_Demo_UI_UX_상세옵션_정리_TODO.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. ApiDemoTests 63건(신규 15), RichTextTests 85건, PopupWindowTests 197건 통과. 변이 확인(숨김 일수 조건부 표시 제거 시 실패). 빌드한 앱을 --demo/--demo --api로 실행해 기본 크기 메인·옵션 창, API 최소 크기(820×600) 화면 캡처 확인 — 처음 캡처에서 최소 크기 상단 문구 겹침을 발견해 모드 안내를 부제 아래로 옮김. Visual Studio가 프로젝트를 열고 있어 테스트·앱은 별도 중간 폴더(obj\cli·bin\cli)로 빌드. DPI·Tab 순서·키보드·실제 팝업 표시 왕복 화면 점검은 54-10에 남김.
- 상태: 커밋에 포함(커밋 직전 기록). 54-6~54-11 남음. 원격 푸시는 별도 확인.

## 2026-10-18-04 — TODO52-2 나중에 보기(showLater·결과 LATER) 추가

- 이유: 회의 확정 요건(나중에 보기는 다음 조회 주기에 다시 조회) 구현. 정합성 검토 결과 TEXT·IMAGE의 CLOSED는 완료 처리라 재표시가 되지 않고, HIDDEN은 hideDays 숨김이라 기존 결과 유형을 재사용할 수 없어 별도 결과 유형과 표시 필드가 필요함.
- 결정: 결과 `resultType=LATER` 신설(HIDDEN·hideDays·showDoNotShowAgain 의미 유지). 버튼 표시는 `showLater`(기본 false, showFooter=true일 때). 모든 유형 적용, 완료 전 닫기 잠금(VIDEO·VIDEO+QUIZ·QUIZ) 중에도 허용. LATER는 영상 시청량을 싣지 않으며 서버의 기존 시청 기록은 유지. 버튼으로 닫으면 다시 보지 않기 체크보다 LATER 우선.
- 변경:
  - DB: `POPUP_NOTICE.SHOW_LATER_YN`(기본 'N')·`CK_POPUP_YN_VALUES`, `WPF_RESULT_RECEIPT.CK_WPF_RESULT_TYPE`에 LATER. 신규 DB용 01 스키마와 기존 DB용 `16_popup_later_oracle.sql`(멱등, 서버 반영 전 실행) 추가.
  - 서버: `WpfResultType.LATER`·요청 검증 문구, `WpfResultProcessor.handleLater`(표시·닫기만 기록, 완료·숨김 없음 → 기존 전달 건 유예로 다음 조회 주기에 재표시). `showLater`를 관리자 저장·조회 DTO, 매퍼, WPF 조회 응답(`WpfPopupItem`)에 연결.
  - WPF: Footer `FooterLaterButton`, `PopupOptions.ShowLater`·`LaterRequested`, `PopupResultBuilder.BuildLater/BuildOnClose`, `WpfResultType.Later`. 잠금 중 닫기 취소를 LATER에서는 적용하지 않고, Overlay 화면 출구로 인정. 닫기가 취소되면 LATER 플래그를 되돌림. Demo 게이트웨이 LATER 처리(완료 없이 유예)·옵션 창 `showLater`.
  - 관리자 웹: 표시 옵션 "나중에 보기" 토글(푸터 끄면 함께 해제), 미리보기 Footer 버튼(설문·일반 공통).
  - 문서: 인터페이스 명세 §6.3·§10.2·§10.4.1(신설)·§10.8·§14, 전체 예제 JSON `showLater`, ALL 명세, 옵션 가이드 §9.1, DB README, TODO52(52-2 반영)·TODO53(53-5 진행). MINIMAL은 최소 제공 범위라 변경하지 않음.
- 주요 파일: db/oracle/01_popup_schema_oracle.sql, db/oracle/16_popup_later_oracle.sql, zero-rule-server/service/core/src/test/java/server/service/core/popup/wpf/WpfPopupDatabaseTest.java, zero-rule-server/(WpfResultType·WpfResultRequest·WpfResultProcessor·WpfPopupItem·PopupResponseDto·PopupEntity·AdminPopupSaveCommand·PopupService·PopupMapper.xml 및 테스트), popup-frameWork/Popup/(PopupWindow.xaml(.cs)·PopupManager·PopupResultBuilder·PopupOptions·PopupFactory·PopupResponseDto·WpfResultDtos·DemoPopupGateway·DemoOptionsWindow.Fields), zero-rule-web/(PopupEditorDialog·PopupPreview·PopupAdmin.ts), scripts/PopupWindowTests/Program.cs, scripts/verify-completion-ux-43.cjs, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/interfaces/examples/WPF-01-popup-types.json, docs/POPUP_OPTION_GUIDE.md, db/oracle/README.md, docs/design/52·53 TODO.
- 검증: 서버 `:service:core:test` 97건(DB 의존 4건 건너뜀)·`:web:api:test` 37건 통과 — 신규 4건(LATER 유형별 완료 없음·유예·영수증, TEXT CLOSED 대조, LATER 요청 수용, 응답 `showLater` 기본 false·분리). WPF 빌드 경고·오류 0, `scripts/PopupWindowTests` 197건(신규 41: 유형별 표시 규칙, LATER 우선·hideDays/video 미포함, 잠금 VIDEO·VIDEO+QUIZ·Overlay QUIZ에서 LATER 저장 후 닫힘, Overlay 출구 인정), ApiDemoTests 48건 통과. 변이 확인: OnClosing의 LATER 잠금 예외를 빼면 PopupWindowTests 실패. 관리자 웹 `tsc --noEmit` 오류 0, `verify-completion-ux-43` 50건(신규 20) 통과. 인터페이스 명세 JSON 블록 30개·예제 JSON 파싱 통과, `git diff --check` 통과. Visual Studio가 같은 WPF 프로젝트를 열고 있어 기본 obj 빌드가 XAML 생성 파일 충돌로 실패해 테스트는 별도 중간 폴더(`obj\cli`·`bin\cli`)로 빌드함. 실서버 HTTP 왕복·실제 Windows 화면 확인·Excel/Word/PDF 재생성은 미실행.
- 후속(로컬 DB 적용): 로컬 XE(`XEPDB1`, POPUP 계정)에 `16_popup_later_oracle.sql POPUP.` 실행 — 컬럼 추가·제약 2개 재생성 OK, 확인 쿼리 컬럼 1·제약 2. 재실행 시 컬럼 추가 SKIP·나머지 동일 결과로 멱등 확인. 적용 전후 팝업 4건(모두 `SHOW_LATER_YN='N'`)·영수증 12건 유지. `WpfPopupDatabaseTest.nextPopupAndResultRoundTripOnOracle`에 LATER 구간 추가(TEXT LATER 수용·완료/숨김 아님·LATER 영수증·전달 건 유예 1800초·유예 중 같은 팝업 제외·유예 만료 후 새 전달 건으로 재표시). 롤백 전용 실DB 테스트 3건(`PopupQuestionDatabaseTest`·위 메서드·`WpfDeliveredResultDatabaseTest`) 통과(건너뜀 0), 실행 후 영수증 12건·LATER 0건으로 잔여 행 없음. 원격 개발 DB 적용과 커밋 테스트(`queryAndResultAreSerializedPerUserOnOracle`·`WpfApiOracleHttpTest`)는 미실행.
- 후속(원격 개발 DB 적용·장애): 원격 11g XE(`zero-rule` 스키마)에 최초 16 스크립트(`ADD ... DEFAULT 'N' NOT NULL`) 적용 — 컬럼·제약 2개 OK, 팝업 4건·영수증 8건 유지. 롤백 전용 실DB 테스트 중 `PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest` 왕복(LATER 구간 포함)은 통과했으나 `WpfDeliveredResultDatabaseTest`가 `UPDATE POPUP_NOTICE SET ACTIVE_YN = 'N'`에서 ORA-00600 [qkebCreateConstantOpn1]로 세션이 끊김(ORA-17008, 재실행도 동일, 로컬 21c는 통과). 11g의 메타데이터 전용 기본값 컬럼을 CHECK 제약이 참조할 때의 내부 오류로 판단해 16 스크립트를 NULL 허용 추가 → 빈 값 채움 → NOT NULL 순서로 수정. 승인 후 원격 컬럼 재생성 실행(값 확인 가드 → 제약 삭제 → 컬럼 삭제 → NULL 허용 추가 → 채움 0행 → NOT NULL → 제약·주석 재생성): 오류가 났던 `UPDATE POPUP_NOTICE SET ACTIVE_YN = ACTIVE_YN` 1행 성공(롤백), 팝업 4건 모두 'N'·NOT NULL·기본값 'N'. 이후 원격 롤백 전용 실DB 테스트 3건 모두 통과(건너뜀 0), 실행 후 팝업 4·영수증 8·전달 건 0으로 잔여 행 없음. 수정한 16 스크립트를 로컬 XE에 재실행해 컬럼 추가·NOT NULL은 SKIP, 나머지 OK로 멱등 확인. 원격 테스트 실행 시 PowerShell에서 `POPUP_TEST_DB_SCHEMA=''`는 변수가 삭제되어 기본 `POPUP.`이 붙으므로 공백 한 칸(`' '`)으로 지정.
- 후속(산출물 동기화): Excel `WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx` — 공통 시트 showDoNotShowAgain 아래 `showLater` 행 추가(위 행 서식 복사, 아래 병합 범위 이동), RESULT_REQUEST F11 resultType에 LATER·A28 저장 정책에 LATER와 우선순위, 개요 A36 핵심 변경에 TODO52-2, Sample TEXT JSON에 `showLater`. Excel·Word COM은 PowerShell 조기 바인딩이 E_NOINTERFACE로 실패해 Excel은 openpyxl로 수정(TODO53-1과 같은 방식), Word·PDF는 기존 VBScript(늦은 바인딩)로 생성. 검증: 수정 전 사본과 대조해 값 변경은 의도한 4셀+신규 행뿐(공통 시트 32행 이후는 1행 이동 후 동일, 다른 시트 서식 ID 동일), 패키지 파트 구성 동일, 예제 JSON 9개 파싱 통과. Excel 앱 렌더링은 미실행. Word — 표지 편집일 2026-10-18로 갱신 후 `export-interface-word.cjs` 재생성(표 44·제목 121, §10.4.1 추가), `export-interface-pdf.vbs`로 필드·목차 갱신 후 PDF 80쪽 출력. Windows PDF 렌더러로 표지(1쪽)·공통 필드 표 showLater 행(14쪽)·resultType ENUM과 §10.4.1(31~32쪽) 확인. 주요 파일: docs/interfaces/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx, docs/interfaces/WPF_Popup_API_Interface_v3.7.docx·.pdf, scripts/export-interface-word.cjs.
- 상태: 커밋에 포함(커밋 직전 기록). 로컬 XE·원격 개발 DB 적용 완료. 원격 반영 여부는 원격 브랜치로 확인. 미적용 DB에서도 새 서버 기동은 되지만, `SHOW_LATER_YN`을 참조하는 쿼리(WPF 팝업 조회·관리자 상세·저장)가 실행 시 ORA-00904(부적합한 식별자)로 실패하고, LATER 결과 영수증은 `CK_WPF_RESULT_TYPE` 위반(ORA-02290)으로 거절된다. 관리자 목록은 영향 없음.

## 2026-10-18-03 — 로컬 영상 제공 root 경로를 popup-videos 폴더로 한정

- 이유: 로컬 `popup.video.root`가 기본값 `D:/popup-videos`(로컬 PC에 없는 폴더)에서 `zero-rule-server` 폴더 전체로 바뀌어 있어, 영상 주소에 `popup-videos/` 접두가 필요하고 서버 폴더 아래의 다른 영상 파일까지 제공 대상이 됨.
- 변경: `popup.video.root`를 `D:\work\PopupProject2026\WPF_WindowsPopupWithC_proto\zero-rule-server\popup-videos`로 지정. 영상 주소는 `/p/api/popups/video/demo-video.mp4` 형태가 됨. 이 경로는 로컬 PC 기준 절대경로라 반입본·다른 PC에는 그대로 맞지 않음.
- 주요 파일: zero-rule-server/app/src/main/resources-local/application-local.yml, version-history/CHANGELOG.md. 영상 폴더 `zero-rule-server/popup-videos/`(demo-video.mp4)는 Git 미추적 상태로 유지.
- 검증: 지정 폴더 존재와 demo-video.mp4 확인. 서버 기동·영상 HTTP 요청은 미실행.
- 상태: 이 PC 전용 절대경로라 yml 변경과 영상 폴더는 커밋하지 않음(작업 트리에만 유지). 이 기록만 2026-10-18-04 커밋에 함께 포함.

## 2026-10-18-02 — TODO55 SURVEY·QUIZ FONT EDIT 확장 등록

- 이유: TEXT 전용 서식 편집을 설문·퀴즈의 제목·설명·문항·선택지 표시까지 확장할 필요.
- 변경: 문단·Run 공통 모델/변환/팔레트 재사용, 필드별 계약, WPF 표시·선택지 레이아웃·답변/채점 분리·VIDEO+QUIZ 회귀·Demo/문서 갱신을 TODO55로 등록. Front/Server 인계와 WPF 검증 책임을 구분하고 과거 DB 컬럼 신설 가정을 최신 콘텐츠 JSON 계약으로 재검토하도록 명시.
- 주요 파일: docs/design/55_SURVEY_QUIZ_FONT_EDIT_확장_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main 및 Trello 중복 확인, TODO28 §10 확장 기록과 대조. 계획 등록으로 기능 코드·DDL 변경 및 실행 테스트 없음.
- 상태: 진행 확정·구현 대기. 커밋에 포함.

## 2026-10-18-01 — TODO54 Demo UI/UX 및 상세옵션 정리 계획

- 이유: Demo 기능 증가에 따라 로컬 샘플·실제 API 작업 흐름과 상세옵션 탐색·입력 UX를 정리할 필요.
- 변경: 현행 화면 조사, 모드 구분, 상세옵션 그룹/조건부 표시/기본값 복원, 인증·요청응답·실행 상태·초기화 구분, 실제 화면 검증 및 문서 갱신을 TODO54로 등록. TODO51·52·53과 책임 범위를 연결.
- 주요 파일: docs/design/54_Demo_UI_UX_상세옵션_정리_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main TODO 번호·작업 규칙 및 Trello 카드 중복 확인. TODO 문서 등록으로 코드 변경·빌드·화면 테스트 미수행.
- 상태: 진행 확정·구현 대기. 커밋에 포함.

## 2026-10-17-08 — 20261017 폐쇄망 반입본 생성

- 이유: 20261013 반입 이후의 단건 조회·결과 API(설계 35)와 TEXT 통합·복구 동시성·완료 조건 UX·Overlay 키보드 종료·TEXT 들여쓰기·구조 정합성 정리·API 호출형 Demo(설계 37~53)를 폐쇄망에 반입하기 위해 새 반입본 필요. 서버·웹·WPF 계약이 함께 바뀌어 네 묶음을 모두 새로 만듦.
- 변경: main(9924a52 소스 기준)에서 scripts/export-offline-package.ps1(-IncludeMockSso -NoZip)로 offline-export/20261017 생성 후 기존 번호 체계(1-zero-rule-server·2-zero-rule-web·3-popup-frameWork·4-docs)로 정리. 서버 A 88·M 7, 웹 A 9·M 11·D 2, WPF 소스 91, 문서 91 파일. MockSso 개인 launchSettings 제외, DELETE-SINCE-20260930.txt 누적 삭제 목록 갱신(20261013 이후 신규 삭제 5건). README-IMPORT.md에 20261013 이후 변경·DB 15 적용 순서(서버 교체 전)·동시 배포 필요성, 서버·웹·WPF 묶음별 TODO 패치노트(README-PATCH-*.md) 작성. 묶음별 TAR·통합 TGZ·SHA256 생성.
- 주요 파일: offline-export/20261017/ (Git 제외), .offline-verify/package-20261017.ps1·finalize-20261017.ps1 (Git 제외), version-history/CHANGELOG.md.
- 검증: 반입본 WPF 소스와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·폴더형 publish와 -SingleFile publish 성공(popupSample.exe 1개, 91,682,638바이트). TAR별 파일 수·경로 대조, 제외 대상(bin·obj·publish·node_modules·EXE/DLL/PDB·검증 하네스·개인 launchSettings) 누출 검사, TGZ 해제 후 TAR 체크섬 대조, 데모 영상 해시 대조. 소스 내 개인 PC 절대경로 없음. 폐쇄망 기존 소스 병합·빌드, 폐쇄망 DB 스크립트 적용, 폐쇄망 PC 실행은 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록은 커밋에 포함, 원격 반영.

## 2026-10-17-07 — TODO53-10 서버·Oracle DB 의존 테스트 로컬 실행

- 이유: 등록 전 기준선에서 건너뛴 DB 의존 테스트(서비스 4건)와 Oracle HTTP 통합 테스트를 준비된 로컬 개발 DB에서 실행해 게시중단 후 결과 수용·동시성·중복 제출·거절 롤백 동작을 확인할 필요.
- 변경: 코드 변경 없음. `db/oracle/README.md` 실DB 테스트 절차대로 로컬 XE(`XEPDB1`, `POPUP` 스키마)에서 실행하고 TODO53-10에 결과·커밋 범위·정리 결과를 기록.
- 주요 파일: docs/design/53_프로젝트검증_후속구현_문서정합_통합검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 롤백 전용 `PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest.nextPopupAndResultRoundTripOnOracle`·`WpfDeliveredResultDatabaseTest` 통과. 실제 커밋하는 `WpfPopupDatabaseTest.queryAndResultAreSerializedPerUserOnOracle`·`WpfApiOracleHttpTest` 4건 통과. 서버 팝업 범위 `:service:core:test` 95건(건너뜀 0)·`:web:api:test` 35건 통과. 커밋 테스트는 E1002·E1003의 WPF 상태만 앞뒤로 정리하며, 실행 전후 사용자별 상태·전달 건·영수증 행 수와 팝업 수가 같음을 조회로 확인. DDL 재적용 없음. 원격 개발 DB 재실행은 미실행.
- 상태: 로컬 검증 완료. 커밋에 포함, 원격 반영.

## 2026-10-17-06 — TODO50-D3·D4 VIDEO+QUIZ 머리말 중복·시청 비율 판정식 통일 (TODO53-16)

- 이유: 재현 결과 VIDEO+QUIZ에서 서버가 같은 제목·설명을 videoTitle·surveyTitle·description으로 보내 WPF는 제목·설명이, 관리자 미리보기는 설명이 두 번 표시됨. 일반 VIDEO만 시청 비율을 double로 비교해 decimal 비율이 기준 바로 아래일 때 서버(4자리 내림, 미완료)와 달리 닫기를 허용하는 경계 불일치가 있음.
- 변경: WPF 공통 `VideoCompletion`(서버 `PopupService`와 같은 `min(watched,duration)/duration` 4자리 내림, 1 상한, 기준 0~1 보정)을 추가해 일반 VIDEO 닫기 판정·VIDEO+QUIZ 잠금 해제·Demo 결과 판정에 사용. Demo의 VIDEO+QUIZ 시청 미달 code를 서버와 같은 `WPF_INVALID_VIDEO`로 정정. VIDEO+QUIZ 퀴즈 머리말은 영상 영역에 보인 제목·설명과 같으면 생략하고 값이 다르거나 영상 설명이 숨김이면 표시. 관리자 미리보기도 같은 설명 생략 규칙 적용(SurveyPreview는 빈 설명이면 줄을 그리지 않음). 계약서·ALL·미리보기 정합 문서·Excel 메모에 반영하고 Word/PDF 재생성(JSON 필드 변경 없음). TODO50 D3·D4 판단 결과와 TODO53-16 기록.
- 주요 파일: popup-frameWork/Popup/Services/VideoCompletion.cs, popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs, popup-frameWork/Popup/Views/Contents/VideoQuizPopupView.cs, popup-frameWork/Popup/Views/Contents/SurveyPopupView.xaml.cs, popup-frameWork/Popup/Services/DemoPopupGateway.cs, zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx, zero-rule-web/main/src/features/RgstPop/SurveyPreview.tsx, scripts/PopupWindowTests/Program.cs, scripts/verify-completion-ux-43.cjs, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/interfaces/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx, docs/interfaces/WPF_Popup_API_Interface_v3.7.docx·.pdf, scripts/export-interface-word.cjs, docs/design/50·53 TODO.
- 검증: WPF 빌드 경고·오류 0. `scripts/PopupWindowTests` 156건(신규 34: 경계 10케이스×공통 식·일반 VIDEO, VIDEO+QUIZ 잠금·Demo 판정/code, 머리말 3가지·단독 QUIZ), RichTextTests 85건, ApiDemoTests 48건, 로컬 BehaviorTests 1014건·RecoveryTests 158건 통과. 관리자 웹 `tsc --noEmit` 오류 0, 하네스 완료 UX 30(신규 3)/IMAGE 34/TEXT 40/문항 템플릿 7건 통과. 변이 확인: 일반 VIDEO를 double 비교로 되돌리면·WPF 머리말 생략을 빼면·미리보기 설명 생략을 빼면 각각 실패. Word 재생성 후 PDF 80쪽 렌더링 확인. MINIMAL은 해당 동작 서술이 없어 변경 없음. 실제 Windows 화면 육안 확인은 미실행(TODO53-12·53-13).
- 상태: 커밋에 포함, 원격 반영.

## 2026-10-17-05 — TODO53-1·53-2 Excel·Word/PDF 인터페이스 산출물 동기화

- 이유: Excel 정의서와 Word/PDF 산출물이 2026-10-13 생성본에 머물러 이후 설계 43·44·48·49·50의 계약 보완(`textBlocks[].indent`, 표시 방어, `isRequired`, `durationSeconds` 최소값, 결과 code)과 어긋남.
- 변경: Excel — TEXT 시트에 `textBlocks[].indent` 행 추가, textBlocks 한도·`runs[].color` 표시 방어·동작 메모(`popups[]`→`popup`, 설계 48 표시 방어 요약) 보완, VIDEO 메모 `popup` 최상위로 정정, 공통 `sizeMode` AUTO는 WPF 전용 명시, SURVEY_QUIZ `isRequired`를 `Y(서버가 항상 true/false 제공)`로 정정, RESULT_REQUEST `durationSeconds` 기본값 없음·0.001 이상, RESULT_RESPONSE code 비고를 status별 전체 code로 보완, Sample TEXT에 `textBlocks`(indent 1) 추가. 삭제 이력으로 남긴 개요 `popups[]`는 유지. 계약서 머리에 2026-10-14~15 보완 항목 추가(버전 번호 3.7 유지), Word 표지 문서 편집일 갱신 후 docx·PDF 재생성. TODO45-7·48·49·50의 산출물 재생성 남은 항목 표기를 정리하고 TODO53 53-1~3 결과·상태 기록.
- 주요 파일: docs/interfaces/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx, docs/interfaces/WPF_Popup_API_Interface_v3.7.docx, docs/interfaces/WPF_Popup_API_Interface_v3.7.pdf, docs/interfaces/POPUP_INTERFACE_SPEC.md, scripts/export-interface-word.cjs, docs/design/53_프로젝트검증_후속구현_문서정합_통합검증_TODO.md, docs/design/45·48·49·50 TODO, version-history/CHANGELOG.md.
- 검증: 서버 Java code 상수와 계약서 code 표 대조(`WPF_INVALID_HIDE_DAYS`는 서버 미발생으로 계약서와 일치). Excel 변경 셀 재확인, JSON 예제 셀 8개 파싱 통과, 패키지 파트 비교로 손실 없음 확인(Excel 앱 렌더링은 Excel 미설치로 미실행). Word 생성 표 44·제목 120개, Word 자동화로 필드·목차 갱신 후 PDF 79→80쪽 출력. Windows PDF 렌더러로 전 쪽 이미지화해 표지·목차·문서 안내·TEXT indent 표·결과 code 표·부록 예제를 확인, 잘림 없음. ALL/MINIMAL은 기능 변경이 없어 내용 변경 없음.
- 상태: 문서·산출물 동기화 완료. 커밋에 포함, 원격 반영. 기능 코드·API·DB 변경 없음.

## 2026-10-17-04 — TODO53-3 미결 사항·TODO 상태 표기 정정

- 이유: 설계09 미결 표와 일부 TODO 상태 줄이 현재 코드·확정 요건과 달라 남은 작업 판단을 흐림.
- 변경: 설계09 미결 13(WebView2 SDK 버전 불일치)을 해소로 정정 — csproj·`OFFLINE_WPF_BUILD.md`·오프라인 캐시/반입 nupkg 모두 `1.0.3124.44`. 미결 4·19(반복/기간 노출)를 확정 요건 TODO52-1·TODO53-4로 연결. TODO52 상태를 52-4 반영·나머지 상세 계약 대기로 정정. TODO51 구현 전 구조 설명에 당시 기록임을 명시. 체크가 모두 끝났으나 실서버 HTTP·실화면 확인이 남은 TODO32·33에 상태 줄 추가.
- 주요 파일: docs/design/09_전환계획_및_미결사항.md, docs/design/32_RESULT_responseStartedAt_제거_TODO.md, docs/design/33_RESULT_응답_score판정값_제거_TODO.md, docs/design/51_DEMO_API_수동호출_팝업검증_TODO.md, docs/design/52_회의확정요건_게시반복_나중에보기_공통동작_TODO.md, version-history/CHANGELOG.md.
- 검증: csproj·빌드 가이드·`.offline-cache`·`offline-export` nupkg 버전 대조. 전체 체크 완료 TODO(27·32·33·36·37·43·48·50)의 상태 줄과 남은 확인 항목을 대조. 문서 공백 검사 수행. 문서 작업으로 빌드·테스트 재실행 없음.
- 상태: 커밋에 포함, 원격 반영. TODO53 기록은 2026-10-17-05 커밋에 포함.

## 2026-10-17-03 — TODO53 프로젝트 검증 후속 작업 등록

- 이유: 구조·TODO 반영 점검에서 확인한 문서 불일치와 남은 구현·통합 검증·정책 결정을 기존 과제에 연결해 추적할 필요.
- 변경: 후속 TODO53에 18개 항목과 선행 조건·완료 증거·실행 순서를 등록. Excel/Word/PDF 및 상태 문서 정합, TODO52 확정 기능, API Demo·인증/복구·Oracle·관리자 편집·WPF 화면·영상·성능·로고, 재현 필요 항목과 기존 보류 정책을 구분. 폐쇄망 검증은 범위에서 제외하고 TODO17·26 폐기 및 TODO35·45·47 정책 보류는 유지. docs 색인과 루트 README 설계 범위 갱신.
- 보완: `net10.0-windows10.0.17763.0` 대상 WPF 폐쇄망 빌드·의존 패키지 검증 완료 확인에 따라 TODO14의 관련 3개 체크 항목을 완료로 정정하고, TODO53에서 재검증 대상을 제외한다는 점과 오프라인 빌드 가이드의 완료 상태를 명시. 타깃 프레임워크 설정은 유지.
- 주요 파일: docs/design/53_프로젝트검증_후속구현_문서정합_통합검증_TODO.md, docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md, OFFLINE_WPF_BUILD.md, docs/README.md, README.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO·현재 코드 기준 5242f7d의 점검 결과와 대조. 등록 전 기준선은 WPF 빌드 경고·오류 0, WPF 회귀 122/85/48건, 웹 타입 검사 및 하네스 27/34/40/7건, 서버 서비스 91건 통과·DB 의존 4건 건너뜀, 서버 API 35건 통과. 문서 등록 후 링크·항목 번호·공백 검사 수행. 문서 작업으로 빌드·테스트 재실행 없음. 실제 서버/DB/화면 후속 검증은 미실행.
- 검증 보완: WPF 폐쇄망 검증 완료 상태는 개발자 확인에 근거해 기록. 이번 작업에서 폐쇄망 restore/build를 재실행하지 않았으며 서버·웹·SSO·재부팅 검증 완료로 확대하지 않음. 문서 공백 검사 수행.
- 상태: TODO 등록 완료(커밋 `c360b2c`, 원격 반영). 후속 진행은 2026-10-17-04·05 참고. 기능 코드·API·DB 변경 없음.

## 2026-10-17-02 — TODO52-4 배경 차단 기본값 확인

- 이유: 확정 요건 '모든 팝업은 백그라운드 동작을 차단'을 `useBackgroundOverlay` 기본값 true 보장으로 반영하기로 범위를 확정해, 계층별 기본값을 대조하고 회귀 검증을 추가.
- 변경: 코드 변경 없음(WPF DTO·PopupOptions·서버 `DEFAULT_USE_OVERLAY`·관리자 웹 기본값이 모두 true). 명시 `false`는 정상 명시값으로 유지. `scripts/PopupWindowTests`에 필드 생략 응답의 유형별 Overlay 표시·해제와 명시 false 유지 검사 추가. 설계 52의 52-4에 범위·대조 결과 기록.
- 주요 파일: scripts/PopupWindowTests/Program.cs, docs/design/52_*, version-history/CHANGELOG.md.
- 검증: `scripts/PopupWindowTests` 122건 통과(25건 추가, DTO 기본값을 false로 바꾸면 실패 확인 후 원복). WPF 빌드 경고·오류 0. 서버 기본값은 기존 `PopupActionOptionsTest` 근거(이번에 재실행하지 않음). 실화면 다중 모니터 확인은 미실행.
- 상태: 커밋에 포함, 원격 반영.

## 2026-10-17-01 — TODO51 API 호출형 Demo 구현

- 이유: 개발계/검증계 실제 API의 요청·응답을 Demo 화면에서 확인하고 기존 WPF 팝업·결과 전송 경로로 샘플을 검증하기 위해 설계 51 구현.
- 변경:
  - 실행 모드: `LaunchArguments` 추가(`-`/`--`·대소문자 무시). `-Demo -Api`는 API Demo, `-Demo`/`--demo`는 기존 인메모리 Demo, `-Api` 단독은 무시. `PopupClientSettings.DemoApi`(인자 전용), `MainWindow.ApiDemoSettings`, App의 `--show-main` 판정도 같은 파서 사용.
  - API Demo 화면(`DemoWindow.Api.cs`, `DemoWindow.xaml` `ApiPanel`): Base URL·인증 방식(로그인 JSON 후 토큰/토큰 직접 입력/헤더 없음)·X-Dev-User-Id·단건 조회 요청 JSON 입력, `연결 적용`·`로그인`·`팝업 조회`·`미전송 결과 재전송`. 수동 조회만 하고 자동 폴링·nextStatus 연속 조회 없음, 호출 중·표시 중 버튼 잠금. 인메모리 전용 조작은 숨김. 트레이 `팝업 다시 조회`를 `RefreshFromTray`로 실제 조회에 연결.
  - HTTP 관찰: `HttpExchangeRecorder`(HttpClient 안쪽 DelegatingHandler)로 실제 요청·응답·소요 시간·오류 기록, 응답 본문 종류와 오류 단계(HTTP·통신·시간 초과·426·응답 해석·팝업 생성) 구분, Authorization·accessToken 기본 마스킹(화면 평문 표시 선택), 파일 로그 없음.
  - 공통 경로 재사용: `PopupApiService.GetNextPopupAsync(JsonElement)`·`BaseUrl`, `WpfLoginClient.LoginAsync(JsonElement)` 오버로드, `DemoApiAuthHeaderProvider`(로그인 방식 401 시 같은 본문으로 1회 재로그인), `PopupResultQueue.CountPending()` 추가. 결과 큐 파일을 연결(Base URL·인증 방식·인증 대상·X-Dev-User-Id) 해시별로 분리하고 미전송이 있으면 연결 변경 전 확인.
  - 검증 프로젝트 `scripts/ApiDemoTests` 추가(로컬 모의 HTTP 서버), `.gitignore`에 빌드 결과 제외.
  - 문서: 설계 51 상태·구현 결과, `popup-frameWork/README.md` "API Demo", 루트 README, ALL 정의서 5절 실행 행. MINIMAL은 검토 결과 변경 없음(개발 검증 도구, 외부 제공 범위 유지).
- 주요 파일: popup-frameWork/Popup/(Services/LaunchArguments.cs, Services/HttpExchangeRecorder.cs, Services/Auth/DemoApiAuthHeaderProvider.cs, Services/Auth/WpfLoginClient.cs, Services/PopupApiService.cs, Services/PopupResultQueue.cs, Models/PopupClientSettings.cs, MainWindow.xaml.cs, App.xaml.cs, DemoWindow.xaml(.cs), DemoWindow.Api.cs), scripts/ApiDemoTests/, .gitignore, docs/design/51_*, docs/interfaces/WPF_POPUP_ALL_SPEC.md, popup-frameWork/README.md, README.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. `scripts/ApiDemoTests` 48건 통과(조회 본문 오버로드를 되돌리면 실패 확인). 회귀: `scripts/PopupWindowTests` 97건, `scripts/RichTextTests` 85건, 로컬 행동 검증 1014건·복구 검증 158건 통과. API Demo 화면은 오프스크린 렌더링으로 배치 확인. 개발계/검증계 실제 서버 호출·실제 화면 조작 확인은 미실행.
- 상태: 개발계/검증계 확인(51-9) 대기. 커밋에 포함, 원격 반영.

-16-02 — TODO52 회의 확정 요건 반영 계획

- 이유: 최종 회의 요건의 미확정 분류를 정정하고 기존 Trello 제안과 중복 없이 구현 작업을 연결.
- 변경: 게시 시간·매일/요일 반복·다음 조회 주기 나중에 보기·닫기와 제출 동일 취급·전체 팝업 백그라운드 차단·선택지 개수 제어 및 TEXT 우선 인계를 진행 확정 TODO52로 등록. 요건 승인과 API 상세 계약 수신을 구분하고 WPF/Front/Server 책임을 명시.
- 주요 파일: docs/design/52_회의확정요건_게시반복_나중에보기_공통동작_TODO.md, version-history/CHANGELOG.md.
- 검증: 회의록 및 확정 정정 내용, Trello 제안/관련 TODO, 최신 main 번호와 작업 규칙 대조. 문서 작업으로 빌드·실행 테스트 미수행.
- 상태: 진행 확정·구현 대기. 코드·API·DB 및 구현 명세 변경 없음. 커밋에 포함.

## 2026-10-16-01 — TODO51 API 호출형 Demo 수동 요청·응답 검증 등록

- 이유: 개발계/검증계의 실제 API 요청·응답을 Demo 화면에서 확인하고 기존 WPF 팝업·결과 전송 경로로 샘플을 검증할 필요.
- 변경: -Demo -Api 진입, 요청 JSON·URL·인증 입력, HTTP 요청/응답 표시, 실제 단건 팝업 렌더링·결과 전송, 수동 조회·자동 폴링 OFF, ID 재사용·실패 복구·기존 Demo 회귀 및 WPF 담당 범위의 검증 기준을 TODO51로 등록. Trello 진행 확정 카드와 구현 체크리스트 연결.
- 주요 파일: docs/design/51_DEMO_API_수동호출_팝업검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main의 TODO 번호·작업 규칙·App/MainWindow/DemoWindow·IPopupGateway 구조 및 Trello 열린 카드 대조, 문서 내용·공백 확인. 문서 등록으로 빌드·실행 테스트 미수행.
- 상태: TODO 등록·구현 대기. 기능 코드·API·DB 변경 없음. 커밋에 포함.

## 2026-10-15-13 — TODO43 관리자 미리보기 완료 조건 버튼 UX 정합

- 이유: 관리자 미리보기가 일반 VIDEO 완료 전 닫기 차단·사유 문구, VIDEO+QUIZ 잠금 기준 %, QUIZ 오답 번호, 보조 닫기 규칙을 재현하지 않아 WPF(설계 43)와 다름.
- 변경: `PopupPreview.tsx`에 일반 VIDEO 시청 비율 슬라이더(정수 %)를 두어 `allowCloseBeforeComplete=false` 미달 시 Footer 버튼 비활성·사유 문구·도달 후 활성 재현, VIDEO+QUIZ 잠금 문구·본문 안내를 WPF와 같은 형식(기준 % 포함), QUIZ 미달 표시에 틀린 문항 번호, 보조 닫기 표시 규칙(VIDEO+QUIZ 완료 전 닫기 허용, QUIZ 미달 후 Overlay 꺼짐, `showFooter=false` 숨김), 사유 문구 `role="status"`·`aria-live`, 비활성 버튼 `aria-describedby`. 미리보기 대조 문서 갱신. 검증 하네스 `scripts/verify-completion-ux-43.cjs`(+entry) 추가.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx, scripts/(verify-completion-ux-43.cjs, verify-completion-ux-43-entry.tsx), docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/43_*, version-history/CHANGELOG.md.
- 검증: `tsc --noEmit` 통과, eslint 오류 없음, `verify-completion-ux-43.cjs` 27건·`verify-image-preview.cjs` 34건·`verify-rich-text-49.cjs` 40건·`verify-question-template-picker.cjs` 7건 통과(headless Edge). 실제 관리자 화면 확인은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-12 — TODO43·44 완료 조건 버튼 UX와 Background Overlay 키보드 종료 차단(WPF)

- 이유: 완료 조건 미달 상태가 버튼에서 드러나지 않고(일반 VIDEO는 누른 뒤 MessageBox), 화면에 닫을 수단이 없는 상태가 있으며, Background Overlay를 켜도 Alt+F4 등으로 바로 닫혀 강제 표시 의미가 약했음. 또 앱 종료·로그오프 중 미완료 VIDEO 결과가 사라지고, 팝업 생성 실패 시 Overlay가 남는 결함이 있었음. 결정: 버튼은 비활성 + 사유 표시, 보조 닫기는 정책상 허용될 때만, Overlay=true일 때 키보드 강제 종료 차단, Esc는 무시.
- 변경:
  - TODO43: `PopupWindow.RefreshFooterState()`로 푸터 상태 일원화. 일반 VIDEO(`allowCloseBeforeComplete=false`) 미달 시 닫기 버튼 비활성 + "영상 N% 시청 · 기준 M% 이상 시청하면 닫을 수 있습니다"(내림 표시), 도달·재생 실패 시 활성, MessageBox 삭제. VIDEO+QUIZ 잠금 중 제출·다시 보지 않기만 비활성하고 시청 사유 문구 표시, 해제 후 첫 문항 포커스. 사유 HelpText·LiveSetting. QUIZ 미달 안내에 틀린 문항 번호(`QuizGrader.Result.IncorrectQuestionNumbers`, 결과 계약 변경 없음). 보조 닫기 버튼(VIDEO+QUIZ는 완료 전 닫기 허용 또는 재생 실패, 영상 없는 QUIZ는 미달 1회 후 Overlay 꺼짐일 때, `showFooter=false`면 숨김).
  - TODO44: 앱이 시작한 닫기(`CloseByApp`)와 앱 종료만 허용하고 Overlay 켜짐에서는 Alt+F4·시스템 메뉴 닫기·외부 WM_CLOSE 취소. 화면에 닫기·제출 수단이 없으면 키보드 닫기를 막지 않음(교착 방지). Esc 무시 확정. 앱 종료·로그오프(`OnSessionEnding` → `BeginExit`) 중에는 취소하지 않고 결과(VIDEO_WATCHED·시청량 포함)를 저장, Closed 시점 재확인. 팝업 생성·표시 실패 시 Overlay 정리 후 예외 재전파. 창 Title을 팝업 제목으로, 첫 포커스를 본문 입력에(푸터 주 버튼 기본 포커스·IsDefault는 다른 작업 중 Enter 오입력 위험으로 미적용). 오래된 주석 정정.
  - 문서: 설계 43·44(결정·구현·검증·남은 항목), ALL 정의서 설계 43·44 절, 계약서 동작 설명, 옵션·사용자 가이드, MINIMAL의 Alt+F4 문장 정정(범위 확장 없음).
- 주요 파일: popup-frameWork/Popup/(Views/Windows/PopupWindow.xaml(.cs), Views/Windows/PopupStyles.xaml, Views/Contents/(VideoPopupView.xaml.cs, VideoQuizPopupView.cs, SurveyPopupView.xaml.cs), Services/QuizGrader.cs, Models/SurveySubmission.cs, Managers/PopupManager.cs, App.xaml.cs), scripts/PopupWindowTests/, docs/design/(43_*, 44_*), docs/interfaces/(WPF_POPUP_ALL_SPEC.md, POPUP_INTERFACE_SPEC.md, WPF_POPUP_MINIMAL_SPEC.md), docs/POPUP_OPTION_GUIDE.md, docs/POPUP_USER_OPTION_GUIDE.md, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. `scripts/PopupWindowTests` 97건 통과(74건 추가 — 비활성·사유·보조 닫기 규칙, Overlay 켜짐 Alt+F4 키·SendMessage WM_CLOSE/SC_CLOSE·외부 Close 취소, 출구 없을 때 허용, Esc 무시, 종료 중 결과 저장(PopupManager 연결), Overlay 정리 — 결함 1·2 보완을 되돌리면 실패 확인). `scripts/RichTextTests` 85건, 로컬 행동 검증 1014건(새 동작에 맞춰 기대 수정)·복구 검증 158건 통과. 실제 Windows 화면·Alt+Space 메뉴·다중 모니터·실제 로그오프·스크린리더 확인은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-11 — TODO50-C 문서·계약 정합 정리

- 이유: 설계 25·35·37·48·49와 계약 3.7 이후 바뀐 동작이 일부 설계·가이드·명세에 반영되지 않았거나 문서끼리 다르게 적혀 있어 코드 기준으로 정합성 보완.
- 변경: 설계 03·09·19·29에 설계 35(단건 조회·결과) 대체 표기와 뒤집힌 결정(serverTime·userId 제거) 연결, 설계 28 상태 줄과 WPF 표시 규칙(설계 48) 표기. 옵션 가이드 Header 높이 48 → 40, TEXT·IMAGE 구성 설명(이미지 클릭 링크 삭제), FULLSCREEN을 주 모니터 기준으로 통일(ALL·사용자 가이드 포함). 사용자 가이드 ORIGINAL 설명과 과거 FIXED 값 처리(관리자 화면만 ADAPTIVE로 불러오며 DB는 06 스크립트로 정리). MINIMAL의 폐기 키 `ImageWidth/ImageHeight` 정정, ALL 4.4에 SurveyTitle·Description, 4.5에 VideoEnabled 행 추가. 문항 isRequired(서버가 항상 제공)·선택지 value(선택) 필수 여부를 계약서·ALL·MINIMAL에서 통일, 계약서 durationSeconds를 서버 검증(0.001 이상)과 일치, §15.1 TEXT 예시에 indent 반영. README 설계 범위 01~50·검토 문서 목록, 오프라인 빌드 Demo 미디어(저장소 포함·EXE 내장) 안내, 10-13 검토 문서의 TODO35 상태 보완. 설계 50 상태를 `정리 구현 완료 · 실화면 확인 대기`로 갱신하고 남은 항목 정리. 이번 날짜 항목의 상태를 원격 반영으로 갱신.
- 주요 파일: docs/design/(03_*, 09_*, 19_*, 28_*, 29_*, 50_*), docs/POPUP_OPTION_GUIDE.md, docs/POPUP_USER_OPTION_GUIDE.md, docs/interfaces/(POPUP_INTERFACE_SPEC.md, WPF_POPUP_ALL_SPEC.md, WPF_POPUP_MINIMAL_SPEC.md), docs/reviews/20261013_*, docs/README.md, README.md, OFFLINE_WPF_BUILD.md, version-history/CHANGELOG.md.
- 검증: 문서 변경만 수행. 각 정정 값은 코드(PopupWindow.xaml HeaderRow 40, PopupWindow FULLSCREEN 주 모니터 우선, PopupQuestionDto `boolean isRequired`, WpfResultRequest `@DecimalMin("0.001")`, SurveyPopupContentDto 필드)와 대조. Word·Excel 산출물 재생성은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-10 — TODO50-B 서버 불필요 코드 정리와 주석 정정

- 이유: 설계 18·35·37 이후 도달하지 않는 분기, 읽지 않는 필드·보조 조회, 이관이 끝난 일회성 도구와 목록 시절 주석이 남아 있어 정리(삭제 전 MyBatis XML·리플렉션·HTTP 직렬화·다른 모듈 참조 확인, DB 스키마 변경 없음).
- 변경:
  - 삭제: `WpfPopupService`의 도달 불가 `WPF_INVALID_HIDE_DAYS` 판정(계약서 code 표를 "현재 발생하지 않음"으로 정정, Demo 게이트웨이도 `WPF_INVALID_RESULT`로 맞춤), `PopupService.loadQuestions` admin 인자, `contentTitleKey` 도달 불가 분기, `PopupEntity.useYn`과 매퍼 `ACTIVE_YN AS USE_YN`, `WpfPopupDelivery.open()`, `PopupQuestionEntity` 11인자 생성자, `PopupHideResponseDto`와 `selectHiddenUntil`·`selectVideoCompletedAt` 보조 조회(결과 DTO는 HTTP 응답이 아니라 필요한 값만 유지), `WpfResultItemResponse` 미사용 필드, `ImageContractMigration`·전용 테스트·gradle 태스크(이관 완료, 조회 변환은 유지).
  - 보정: 관리자 크기 검사의 popupType 비교를 `normalizeUpper`로 일관화.
  - 유지·주석 정정: `selectStatus`·`WpfUserPopupStatus`(테스트 검증용).
  - 주석·문서 정정: 목록·WPF-01 표현, LINK_URL 삭제 후 컬럼 수, 결과 유형 설명, QUIZ 정답 키 전달, 컨트롤러 날짜 설명, API_REQUEST_LOG 실제 기록 범위, 02 샘플 SQL 조회 방식, db/oracle README 실DB 테스트 명령(커밋하는 테스트 구분), 11 이관 문서에 도구 제거·복원 커밋, 이중 인코딩으로 깨진 한글 주석 7개 파일 복원.
- 주요 파일: zero-rule-server/(service/core, domain, repo/core, base, web/api, app/src/test), db/oracle/(02_popup_sample_oracle.sql, 10_zero_rule_common_schema_oracle.sql, 11_IMAGE_CONTRACT_TRANSITION.md, README.md), popup-frameWork/Popup/Services/DemoPopupGateway.cs, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/50_*, version-history/CHANGELOG.md.
- 검증: `compileJava compileTestJava` 성공. `:service:core:test` popup 95건 중 91 통과·실패 0·skip 4(DB 환경변수 미설정), `:web:api:test` popup 35건 통과, 로컬 XE 롤백 전용 DB 테스트 3건(`WpfPopupDatabaseTest` 왕복, `WpfDeliveredResultDatabaseTest`, `PopupQuestionDatabaseTest`) 통과. 커밋하는 동시성 테스트·HTTP 왕복 테스트는 미실행. Demo 변경 후 로컬 행동 검증 1012건 통과.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-09 — TODO50-B WPF 불필요 코드 정리와 주석 정정

- 이유: 설계 25·35·18 이후 동작하지 않는 그룹·동시 표시 경로, 값을 넣지 않는 옵션, 참조 없는 리소스·멤버와 목록 시절 주석이 남아 있어 정리(삭제 전 리플렉션·로컬 검증·XAML 문자열·계약 필드 참조 확인).
- 변경:
  - `PopupManager`: 그룹 큐·동시 표시·정렬 경로를 삭제하고 `Show(PopupOptions)` 1건 표시로 단순화, 미사용 생성자 매개변수와 중복 위치 메서드 삭제. `PopupOptions.DisplayMode`·`DisplayOrder`, `PopupDisplayMode`, `PopupFactory.ConvertPopupDisplayMode` 삭제 — 모르는 displayMode 값으로 팝업 생성이 실패하던 경로 제거(DTO `displayMode`는 계약 필드라 유지).
  - 삭제: `PopupOptions.IsCompleted`(설정 0건), XAML 리소스 `PopupButtonStyle`·`CommonSurfaceCardStyle`·`PopupBorderBrush`와 이에만 쓰이던 `PopupSurfaceBrush`·`PopupSoftBorderBrush`, `SurveyOption.Value`(모델), Demo의 삭제 필드 정리 코드, `DemoPopupDataService.CreatePopups` 유형 필터, `SsoAuthHeaderProvider.ExpiresAt`, 미사용 using. `PopupPollingRecovery.IsRecovering`은 로컬 복구 검증이 읽어 유지.
  - 주석 정정: 표시 중 조회 안 함·`_shownPopupIds` 삭제, 단건 조회·결과 응답, 삭제된 X 버튼·Header 48 → 40, 창이 놓인 모니터 WorkArea, TEXT 제목·FILL·RATING5·passingScore, 결과 전송 시점(닫힐 때마다), appsettings EmbeddedResource, `ImageFillPopupView`(ORIGINAL 뷰, 이름 유지), WPF README PopupManager 설명.
  - `scripts/PopupWindowTests`: Demo 후보 헬퍼로 교체, displayMode 무시 검증 5건 추가.
- 주요 파일: popup-frameWork/Popup/(Managers/PopupManager.cs, Models/PopupOptions.cs, Models/SurveyOption.cs, Factories/PopupFactory.cs, Dtos/PopupResponseDto.cs, MainWindow.xaml.cs, DemoWindow.xaml.cs, DemoOptionsWindow.cs, Services/*, Views/Windows/PopupWindow.xaml(.cs), Views/Windows/PopupStyles.xaml, Views/Contents/(SurveyPopupView.xaml.cs, IBodyFontSizeAware.cs, ImageFillPopupView.xaml.cs), Popup.csproj, Properties/PublishProfiles/FolderProfile.pubxml), popup-frameWork/README.md, scripts/PopupWindowTests/Program.cs, docs/design/50_*, version-history/CHANGELOG.md. ALL·MINIMAL 정의서 DisplayMode 행은 문서 정리 커밋에 포함.
- 검증: WPF 빌드 경고·오류 0. `scripts/RichTextTests` 85건, `scripts/PopupWindowTests` 23건, 로컬 전용 행동 검증 1012건(호출 변경에 맞춰 수정)·복구 검증 158건 통과, `scripts/CornerWindowTests` 빌드 성공. 실제 Windows 화면 육안 확인은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-08 — TODO50-B 관리자 웹 불필요 코드 정리

- 이유: 설계 18·23·37·49 이후 쓰이지 않게 된 분기·인자·export와 중복 구현이 남아 있어 정리(삭제 전 호출부·스크립트·계약 필드 참조 확인).
- 변경: `PopupPreview` `previewSize()`·`fitContainer` 미지정 경로 삭제(항상 부모 영역 채움), FILL 잔재 이름 정리·도달 불가 분기 삭제, `adaptiveMaximum` 인라인, QUIZ 저장 키 `videoTitle` 삭제, TEXT 콘텐츠 제목 분기 삭제, `applyFormat` `focusEditor` 인자 삭제, 파일 밖 미사용 export(`isAllowedColor`·`RichAlignment`·`positive`·`FORMAT_KEYS`·`FormatKey`) 제거, 문항 템플릿 선택을 유형 전환 시 초기화(후속 보완: 최초 구현은 선택을 고른 유형과 함께 보관해 다른 유형에서만 숨겨, SURVEY 선택 → QUIZ → SURVEY 복귀 시 이전 선택이 되살아났음 — 유형이 바뀌면 렌더 중 선택 상태를 실제로 비우도록 수정, 목록 재조회가 없도록 다시 마운트 방식은 쓰지 않음), 공용 `popupCommon.ts`(epoch 판별 `popupDateMillis`, `POPUP_TYPE_LABELS`, 글자 크기 10~40 `popupFontSize`) 추가 후 중복 3곳씩 대체(FIT_TO_IMAGE 설명 높이 계산에도 같은 보정), `PopupAdminApi` 수정 이력성 주석 정리. 계약 필드는 유지.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/(PopupPreview.tsx, PopupEditorDialog.tsx, PopupQuestionTemplatePicker.tsx, PopupRichTextEditor.tsx, PopupTemplateDialog.tsx, RgstPop.tsx, imagePreviewLayout.ts, popupRichText.ts, popupRichTextFormat.ts, popupCommon.ts), zero-rule-web/sub/domain/src/user-apis/PopupAdminApi.ts, scripts/(verify-image-preview-entry.tsx, verify-rich-text-49-entry.tsx), docs/design/50_*, version-history/CHANGELOG.md.
- 검증: `tsc --noEmit` 오류 0, 변경 파일 eslint 오류 0(기존 경고 3건), `verify-image-preview.cjs` 34건·`verify-rich-text-49.cjs` 40건 통과. 후속 보완 후 신규 `scripts/verify-question-template-picker.cjs`(headless Edge, 실제 MUI Select 조작) 7건 통과 — 보완 전 코드에서는 "SURVEY 복귀 시 이전 선택 복원"으로 실패함을 확인. 실제 관리자 화면 저장은 미확인.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-07 — TODO50-A 서버 게시중단 후 결과 수용(A9)·계약 sizeMode AUTO 표기(A5)

- 이유: 설계 47-4는 게시중단 전에 표시된 팝업의 결과(EXPIRED 전달 건 포함)를 수용하기로 확정했으나, 결과 처리가 신규 조회와 같은 게시 조건을 다시 검사해 활성 해제·기간 종료·대상 변경 후 결과를 거절하는 경로가 있었음(확정 정책과 구현 불일치). 계약서 sizeMode ENUM의 `AUTO`는 서버가 내려주지 않는 값인데 구분 표기가 없었음.
- 변경:
  - A9 서버: `PopupMapper.selectSubmissionContext`·`selectVideoPopupContext`에 `requirePublished` 매개변수 추가(true일 때만 활성·기간 조건). `countActiveUserAndPopup`에서 팝업 `ACTIVE_YN` 조건 제거(활성 사용자·팝업 행 존재만 확인). `PopupService`에 전달 건 결과용 `submitDeliveredResponse`·`saveDeliveredVideoProgress` 추가(노출 자격 재검사 없음, 문항·채점·저장 규칙은 공통), `WpfResultProcessor`가 제출·시청·VIDEO+QUIZ 판별을 이 경로로 처리. 전달 건 소유권·popupId 일치·DONE 거절·영수증 DUPLICATE·사용자 잠금은 유지, 신규 조회·nextStatus 쿼리는 변경 없음.
  - A5 계약서: sizeMode `AUTO`를 WPF 전용 값(서버·관리자 웹 미저장, 응답에 나오지 않음)으로 명시.
  - 계약서 WPF_NOT_ELIGIBLE 설명을 전달 건 기준 수용 규칙으로 보완, 설계 47-4에 당시 구현 불일치와 50 A9 수정 연결 기록.
- 주요 파일: zero-rule-server/repo/core/src/main/(java/server/repo/core/mapper/popup/PopupMapper.java, resources/mappers/popup/PopupMapper.xml), zero-rule-server/service/core/src/main/java/server/service/core/popup/(PopupService.java, wpf/WpfResultProcessor.java), 테스트(WpfResultProcessorTest, PopupMapperOracleStatementTest, PopupSubmitScoreTest, PopupActionOptionsTest, 신규 PopupDeliveredResultTest, 신규 WpfDeliveredResultDatabaseTest), docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/(47_*, 50_*), version-history/CHANGELOG.md.
- 검증: `:service:core:test --tests "server.service.core.popup.*"` 97건 중 93 통과·실패 0·skip 4(DB 환경변수 미설정). 로컬 XE에서 `WpfDeliveredResultDatabaseTest`(게시중단 3방식 × 결과 6종 18조합, 세이브포인트·롤백 전용)와 `WpfPopupDatabaseTest` 왕복 통과. `compileJava compileTestJava` 성공. 원격 개발 DB 실행·실제 WPF 왕복은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-06 — TODO50-A WPF 동작 불일치 수정(A1·A4·A10)

- 이유: 숨김 체크박스 문구가 실제 숨김 일수와 다르고, 결과 큐에 호출되지 않는 경로와 실제와 다른 종료 전송 주석이 남아 있으며, 일반 VIDEO는 `allowCloseBeforeComplete=false`여도 창 닫기(Alt+F4)로 시청 기준 전에 닫혀 계약과 불일치.
- 변경:
  - A1: `PopupResultBuilder.EffectiveHideDays`(서버 hideDays, 없으면 30)를 HIDDEN 결과와 `PopupWindow` 체크박스 문구(`{N}일간 보지 않기`)가 함께 사용. 관리자 미리보기 문구도 같은 규칙.
  - A4: `PopupResultQueue.EnqueueAsync`·`FlushInBackground`·큐 `ClientVersionRejected` 이벤트와 `MainWindow` 구독 삭제(426은 기존대로 `FlushAsync` 예외 → 조회 catch에서 처리). 큐·`PopupOptions`·`popup-frameWork/README.md`의 종료 직전 전송·RetainForExit 주석을 실제 동작(종료 시 전송 중단, 메모리 보관분은 유실 가능)으로 정정. 동작 변경 없음.
  - A10: `PopupWindow.OnClosing`이 일반 VIDEO도 푸터 버튼과 같은 조건(시청 기준 미달·재생 실패 아님)이면 닫기를 취소. 앱 종료(`Application.Shutdown`)는 취소를 무시하므로 기존 VIDEO+QUIZ와 같이 닫힌다.
  - 저장소 추적 검증 `scripts/PopupWindowTests` 추가(A1 4건·A10 14건), `.gitignore` bin/obj 추가. ALL 정의서 HideDays·AllowCloseBeforeComplete, 사용자 옵션 가이드 숨김 일수 설명 보완.
- 주요 파일: popup-frameWork/Popup/(Services/PopupResultBuilder.cs, Services/PopupResultQueue.cs, Models/PopupOptions.cs, MainWindow.xaml.cs, Views/Windows/PopupWindow.xaml, Views/Windows/PopupWindow.xaml.cs), popup-frameWork/README.md, zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx, scripts/PopupWindowTests/, .gitignore, docs/interfaces/WPF_POPUP_ALL_SPEC.md, docs/POPUP_USER_OPTION_GUIDE.md, docs/design/50_*, version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. `scripts/PopupWindowTests` 18건 통과. 로컬 전용 행동 검증 1012건(같은 18건 포함, 기존 모달 정리 경로는 닫기 허용 후 정리로 조정)·복구 검증 158건 통과. 관리자 웹 `tsc` 통과. 실제 Windows 화면 육안 확인은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-05 — TODO50-A 관리자 웹 동작 불일치 수정(A2·A3·A6·A7·A8)

- 이유: 전수 점검에서 관리자 웹 미리보기·편집 값이 WPF·서버 계약과 어긋난 경로 확인(정합성 보완).
- 변경:
  - A2 `imagePreviewLayout.ts`: IMAGE 크롬 상수를 WPF `PopupWindow` 실측과 일치(가로 28+28+24+24 = 104, 세로 24×4 = 96 + Header 40 + Footer 80, 본문 테두리 0, 이미지 테두리 2). 측정 폭·추천 폭이 같은 상수 사용(기존 106/108 불일치 해소). `PopupPreview.tsx` Header를 모든 유형 40(제목 한 줄 말줄임), IMAGE Paper 테두리 제거.
  - A3 `PopupEditorDialog.tsx`: 유형 변경 시 width/height가 비면 content 크기 또는 560×420으로 보정(일반 IMAGE를 불러와 다른 유형으로 바꿀 때 저장 거절 해소).
  - A6 `PopupQuestionEditor.tsx`·`PopupEditorDialog.tsx`·`PopupPreview.tsx`: QUIZ 주관식 `answerMatchMode` 미지정 시 EXACT를 실제 값으로 채움(상세 조회·팝업 템플릿·문항 템플릿·QUIZ 전환), 미리보기 채점도 같은 기본값.
  - A7 `RgstPop.tsx`: '최근 생성 10개'를 생성 시각 내림차순으로 선택·표시.
  - A8 `PopupEditorDialog.tsx`: 동영상 없는 유형으로 바꾸면 완료 비율 비움.
  - 검증 스크립트 `verify-image-preview.cjs`·entry: `@/lib/urls` alias 보완, 크롬 수치 4건·Header/테두리 DOM 3건 추가. 미리보기 대조 문서 Header·IMAGE 크롬 설명 보완.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/(imagePreviewLayout.ts, PopupPreview.tsx, PopupEditorDialog.tsx, PopupQuestionEditor.tsx, RgstPop.tsx), scripts/(verify-image-preview.cjs, verify-image-preview-entry.tsx), docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/50_*, version-history/CHANGELOG.md.
- 검증: `tsc --noEmit` 통과, 변경 파일 eslint 통과, `verify-image-preview.cjs` 34건·`verify-rich-text-49.cjs` 40건 통과(로컬 headless Edge). A3·A6·A8은 실제 관리자 화면 저장 미확인.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-04 — TODO50-S1 원격 개발 DB 평문 비밀번호 처리(제거 후 원복)

- 이유: 전수 점검에서 원격 개발 DB 비밀번호가 저장소 추적 파일(설정 주석, 서버 JNDI 기본값)에 평문으로 있음을 확인해 정리 대상으로 분류.
- 변경: `application-dev_db.yml` 비밀번호 주석 삭제, `JndiResource` 하드코딩 기본값 제거(환경변수 `ZERO_RULE_DB_PASSWORD`만 사용), README·`shell/start-dev.ps1` 안내를 한 번 적용. 이후 대상이 검증계(원격 개발) DB 계정이라 현행 유지로 결정해 네 파일을 이전 상태로 원복. 설계 50 S1을 "유지로 결정"으로 기록.
- 주요 파일: zero-rule-server/app/src/main/(java/server/app/config/JndiResource.java, resources/application-dev_db.yml), shell/start-dev.ps1, README.md, docs/design/50_*, version-history/CHANGELOG.md.
- 검증: 제거 적용 시 `:app:compileJava` 성공. 원복 후 네 파일이 제거 전 커밋과 동일함을 확인.
- 상태: 제거·원복 두 커밋에 포함(최종 결과는 변경 없음). 원격 반영. 자격 증명 교체·이력 재작성 없음.

## 2026-10-15-03 — TODO50-② TEXT 서식 WPF 회귀 검증 저장소 추적화

- 이유: 설계 48·49의 WPF 검증(981·994건 기록)이 Git 제외 로컬 전용 `Popup.BehaviorTests`에만 있어 다른 환경에서 관용 변환기·들여쓰기 회귀를 재현할 수 없음.
- 변경: `scripts/RichTextTests`(콘솔 검증 프로젝트, Popup.csproj 참조, Demo Media 복사) 추가. 설계 28 서식 표시·Demo 옵션 검증, 설계 38 기울임 오른쪽 여유, 설계 48 표시 방어·JSON 타입 오류 경계·구조 오류 plainText 대체·서버/웹 글꼴 ID 대조, 설계 49 들여쓰기(단계 × 40, 정렬·빈 문단, 기울임 여유 공존, 줄바꿈 모든 줄 시작 위치, 표시 방어, Demo 검증)를 로컬 전용 검증에서 옮김. `.gitignore`에 bin/obj 추가. 설계 48·49 문서의 검증 위치 갱신.
- 주요 파일: scripts/RichTextTests/(RichTextTests.csproj, Program.cs), .gitignore, docs/design/(48_*, 49_*, 50_*), version-history/CHANGELOG.md.
- 검증: `dotnet run --project scripts/RichTextTests` 85건 통과(로컬).
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-02 — TODO48·49 검증 상태 구분과 TODO50 재분류

- 이유: TODO48·49 완료 표시가 실제 검증 범위보다 넓었고(서버 저장 → 재조회 → WPF 왕복 미실행, DB 의존 테스트 skip, 독립 하네스·로컬 전용 WPF 검증), TODO50의 일부 항목이 확정 정책·계약과 구현의 불일치인데 정책 보류로 분류돼 정합성 보완.
- 변경:
  - 설계 49: 상태를 `코드 구현 완료 · 통합 검증 대기`로 정정. 저장 왕복 완료 기준을 미완료(통합 검증 대기)로 되돌리고, 실제 관리자 화면(편집 Dialog 안) 선택 유지·포커스·드롭다운 실제 조작·한글 IME 확인을 별도 미완료 기준으로 추가. 하네스 한계(Dialog 밖 단독 실행, 드롭다운은 값 설정 + change 이벤트, IME 미포함) 명시. 확정 결과에서 요구사항 확정값과 구현 전 확인에서 선택한 값(최대 5단계, 40색·8×5, 적용 후 유지, 서식 지우기 정책)을 구분.
  - 설계 48: 상태를 같은 기준으로 정정, WPF 행동 검증이 로컬 전용(Git 제외)임을 명시하고 저장소 추적화를 남은 항목에 추가.
  - 설계 50: D1(게시중단 후 결과 수용)을 A9, D2(일반 VIDEO 창 닫기 우회)를 A10 수정 대상으로 재분류하고 A9 수정 원칙(전달 건 소유권·popupId 일치·종료 여부 검증 유지, 신규 조회 게시 조건과 기전달 결과 수용 조건 분리) 기록. D6 평문 비밀번호를 50-S 보안 정리로 분리(현재 파일 정리와 자격 증명 교체 구분, Git 이력 잔존 명시). 50-B에 종류별 삭제 전 확인 기준(내부 모델·외부 DTO·공개 메서드·XAML 문자열·MyBatis) 추가. 진행 순서와 완료 기준(48·49 WPF 회귀 검증 저장소 추적화 포함) 갱신.
- 주요 파일: docs/design/(48_*, 49_*, 50_*), version-history/CHANGELOG.md.
- 검증: 문서 변경만 수행. 코드 수정·테스트 재실행 없음.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-15-01 — TODO50 구조 정합성 전수 점검 결과 등록

- 이유: TODO 1~49에서 조회 구조·콘텐츠 필드·헤더 치수·서식 정책이 여러 번 바뀌어, 경로 간 동작 불일치와 필요 없어진 코드·주석이 누적됐는지 전수 확인 필요.
- 변경: WPF·서버/DB·관리자 웹·문서 네 영역을 읽기 전용으로 점검한 결과를 설계 50으로 등록. 동작 불일치 8건(50-A), 삭제 대상 코드(50-B), 주석·문서 정정(50-C), 정책 결정이 필요한 항목(50-D: 게시중단 후 결과 수용, 일반 VIDEO 창 닫기, 완료 비율 계산 방식 등)으로 분류.
- 주요 파일: docs/design/50_구조정합성_전수점검_정리_TODO.md, version-history/CHANGELOG.md.
- 검증: 상위 항목(숨김 문구 고정, IMAGE 미리보기 헤더 48·여백 106/108, 결과 큐 미호출 경로, sizeMode AUTO, 게시중단 조건 ACTIVE_YN, 옵션 가이드 헤더 높이)은 코드에서 직접 재확인. 나머지는 점검 결과 기준이며 정리 단계에서 개별 확인.
- 상태: TODO 등록, 커밋에 포함. 원격 반영. 정리 구현은 후속 커밋.

## 2026-10-14-04 — TODO49 TEXT 문단 들여쓰기와 우클릭 펼침 서식 패널 구현

- 이유: TEXT 본문 문단 들여쓰기를 편집·저장·미리보기·WPF 팝업까지 같은 값으로 유지하고, 우클릭 서식 메뉴를 색 격자를 펼친 한 패널로 개편하는 TODO49 요건 반영. 구현 전 확인 항목은 단계 누적·최대 5단계, 색상 명도 단계 격자 확장, 적용 후 패널 유지로 확정.
- 변경(문단 들여쓰기):
  - 계약: 문단 필드 `textBlocks[].indent` 0~5 정수(1단계 = 40, 누락 0). 글자 서식(Run)과 분리된 문단 속성이며 plainText에 공백·탭을 넣지 않음.
  - 서버: `PopupRichText.java` 문단 키에 indent 추가·0~5 정수 검증(임의 CSS 키는 계속 거부).
  - 관리자 웹: 툴바 들여쓰기 늘리기·줄이기(IndentBlock 40px), `limitIndent`로 최대 5단계 제한(5단계에서 명령 비활성, 붙여넣기 여백을 40px 배수·200px 이하로 정규화, px 외 단위 제거), 서식 지우기가 들여쓰기를 지우지 않도록 `blockIndent`를 문단 속성으로 등록. `htmlToBlocks`·`blocksToHtml`·`readTextBlocks` 왕복, 미리보기 문단 왼쪽 여백.
  - WPF: `PopupTextBlockDto.Indent`, 렌더러 문단 왼쪽 여백 단계 × 40 DIP(줄바꿈된 모든 줄), 기울임 오른쪽 여유와 공존. 설계 48에 따라 서버 단계 목록은 복제하지 않고 정수·최대 400 DIP만 적용(밖이면 0), 타입 오류는 0. Demo 샘플 목록 문단 3개 1단계, Demo 검증에 indent 추가.
  - 문서: 인터페이스 계약 8.1(indent 행·WPF 표시 방어), ALL 정의서, 옵션 가이드, 미리보기 대조 문서, 예제 JSON(WPF-01). MINIMAL 범위 변경 없음.
- 변경(우클릭 펼침 서식 패널):
  - `PopupRichTextMenu`를 MUI Menu에서 비모달 Popper 패널로 개편. 색 격자(8계열 × 밝기 5단계 = 40색, 기존 8색·이름 유지)를 항상 펼쳐 두고 현재 색·혼합 표시, 색 초기화, 글꼴·크기 선택, 굵게·기울임·밑줄(혼합은 `aria-pressed=mixed`), 서식 지우기를 한 패널에 배치. CKEditor 색 드롭다운도 같은 팔레트·8열.
  - 적용 후 패널 유지(서식 상태 재조회), Esc(포커스 위치 무관)·바깥 클릭으로 닫으면 편집기 선택으로 복귀. 우클릭·'서식' 버튼·메뉴 키/Shift+F10 진입, Shift+우클릭 브라우저 메뉴, 화면 경계 보정, 색 격자 방향키·Home/End 이동, 읽기 전용 전환 시 닫힘. `applyFormat`에 편집기 포커스 이동 여부 인자 추가.
  - 문서: 설계 49 확정 결과·구현 결과·검증, 설계 28 §11에 후속 링크, 사용자 옵션 가이드 서식 편집 설명.
  - 검증 스크립트: `scripts/verify-rich-text-49.cjs`(+entry) — 실제 관리자 편집기 빌드를 headless Edge에서 띄워 들여쓰기·패널·미리보기를 확인.
- 주요 파일: zero-rule-server/.../popup/(PopupRichText.java, PopupRichTextTest.java), zero-rule-web/main/src/features/RgstPop/(popupRichText.ts, popupRichTextFormat.ts, PopupRichTextEditor.tsx, PopupRichTextMenu.tsx, PopupPreview.tsx), popup-frameWork/Popup/(Dtos/PopupTextBlockDto.cs, Views/Contents/PopupRichText.cs, Services/DemoPopupDataService.cs, DemoOptionsWindow.cs), scripts/(verify-rich-text-49.cjs, verify-rich-text-49-entry.tsx), docs/interfaces/*, docs/POPUP_OPTION_GUIDE.md, docs/POPUP_USER_OPTION_GUIDE.md, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/(28_*, 49_*), version-history/CHANGELOG.md.
- 검증: 서버 popup 패키지 테스트 86건 통과(들여쓰기 허용·거부 추가, DB 의존 3건은 로컬 XE 미기동으로 skip). WPF 빌드 경고·오류 0, 행동 검증 994건 통과(설계 49 전용 13건 — 단계 × 40·정렬·빈 문단·기울임 여유 공존·본문 크기 변경 후 유지·줄바꿈 모든 줄 시작 위치·표시 방어 범위·Demo 검증, 설계 38 기울임 잘림 검증 포함). 관리자 웹 `tsc --noEmit` 통과. 실제 편집기 하네스 40건 통과(변환 왕복, 저장값 재편집, 첫 들여쓰기 40px, 5단계 정지·명령 비활성, 내어쓰기, 서식 지우기 후 들여쓰기 유지, 실행 취소, 붙여넣기 정규화, 패널 8×5 격자·구성·포커스, 색 적용 후 유지·선택 구간만 적용·선택 유지, 굵게·크기·글꼴·기울임·밑줄·색 초기화·서식 지우기, 방향키·Enter·Esc, 혼합 표시, 바깥 클릭, 커서만 있을 때, '서식' 버튼·키보드 진입, Shift+우클릭, 화면 가장자리, 읽기 전용, 미리보기 줄바꿈 줄 여백). 하네스가 구현 중 결함 2건(v34에 없는 `getRoots()` 사용, `removeFormat`이 들여쓰기 삭제)을 발견해 수정 후 통과. 미실행: 로그인한 실제 관리자 화면 수동 확인(마우스·한글 IME), 실제 저장 → 원격 개발 DB → WPF 실화면 육안 확인, Word·Excel 인터페이스 산출물 재생성.
- 상태: 문단 들여쓰기·우클릭 패널 두 커밋에 나눠 포함. 원격 반영.

## 2026-10-14-03 — TODO48 TEXT 서버 정책과 C# 표시 방어 분리 구현

- 이유: 서버·C#이 같은 서식 허용 목록을 각각 관리하면 한쪽 변경 누락으로 정상 저장한 서식이 WPF에서 조용히 무시될 수 있어, 정책 검증은 서버에 두고 WPF는 표시 변환·최소 방어만 맡도록 분리.
- 변경:
  - WPF 렌더러(`PopupRichText.cs`): 크기 목록 검사(`Sizes`)와 대문자 색 검사(`IsAllowedColor`) 제거. 크기는 유한값·안전 범위 1~200 DIP만 적용하고 밖이면 기본 크기, 색은 `#RRGGBB` 대소문자 무관을 예외 없이 변환하고 실패한 구간만 기본 색. 글꼴 ID 매핑·정렬 변환·null 처리는 유지.
  - 입력 경계(`PopupTextBlockDto.cs`·`TextPopupContentDto.cs`): textBlocks 전용 `LenientTextBlocksConverter` 추가. 서식 값의 JSON 타입 오류는 그 값만 기본값으로 두고(이전에는 content 변환 예외로 팝업 전체 미표시), 글자를 읽을 수 없는 구조 오류는 서식 본문 대신 서버 파생 plainText 표시. plainText 자체의 타입 오류는 기존 content 변환 오류 경로 유지.
  - Demo: 저장 검증용 크기·글꼴·대문자 색 목록을 `DemoOptionsWindow`의 Demo 전용 사본으로 이동(운영 시점 Demo와 함께 제거 대상).
  - 문서·주석: 설계 48 구현 결과, 설계 36 상태, 설계 28 WPF 설명, 인터페이스 계약 8.1, ALL 정의서, 서버 `PopupRichText.java`·관리자 웹 `popupRichText.ts` 주석을 서버 정책 검증과 WPF 표시 방어로 구분해 갱신. MINIMAL 범위 변경 없음.
- 주요 파일: popup-frameWork/Popup/(Views/Contents/PopupRichText.cs, Dtos/PopupTextBlockDto.cs, Dtos/TextPopupContentDto.cs, DemoOptionsWindow.cs), zero-rule-server/.../popup/PopupRichText.java(주석), zero-rule-web/main/src/features/RgstPop/popupRichText.ts(주석), docs/design/(28_*, 36_*, 48_*), docs/interfaces/(POPUP_INTERFACE_SPEC.md, WPF_POPUP_ALL_SPEC.md), version-history/CHANGELOG.md.
- 검증: WPF 빌드 경고·오류 0. 행동 검증 981건 통과(로컬, 설계 48 전용 19건 추가 — 서버 목록 밖·안전 범위 안 크기 표시, 비정상 크기·색·글꼴·정렬 기본값, 타입 오류 값별 기본값, 구조 오류 8종 plainText 대체, 서버·관리자 웹 글꼴 ID와 WPF 매핑 원본 대조. 기존 설계 28 검증의 소문자 색·허용 밖 크기 무시 기대를 새 방향으로 변경). 복구 검증 158건 통과. 서버·관리자 웹은 주석만 변경해 빌드·테스트 미실행. 실제 Windows 팝업 육안 확인·원격 개발 DB 데이터 표시 확인·Word/Excel 산출물 재생성 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-14-02 — TODO49 TEXT 들여쓰기와 우클릭 펼침 팔레트 요구사항 등록

- 이유: TEXT 문단 들여쓰기의 편집·저장·팝업 표시 일관성과 우클릭 서식 패널 배치 요구사항을 정리할 필요.
- 변경: 문단 왼쪽 여백 40px, 문단 JSON 속성·HTML 왕복·서버 저장·WPF 표시 작업 등록. 우클릭 폐기·선택 툴바 대체 초안을 취소하고 우클릭을 유지하여 펼침 색상 격자와 글꼴·크기·굵게·기울임·밑줄을 함께 제공하도록 정의. 기존 기능 전체 유지 표와 49-10 누락 검증 추가. 반복 들여쓰기·최대 깊이·팔레트 구성·패널 닫힘 규칙은 구현 전 확인 항목으로 구분. Trello 진행 확정에 TODO49 등록(https://trello.com/c/GfIksO54).
- 주요 파일: docs/design/49_TEXT_들여쓰기_우클릭팔레트_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main의 TODO 번호·AGENTS.md·편집기·변환기·WPF 렌더러·TODO48 대조, Astra 설계 검토 및 로컬 문서 공백 검사. 문서 변경으로 빌드·실행 테스트 미수행.
- 상태: TODO 등록·구현 대기. 기능 코드·DB 변경 없음. 커밋에 포함.

## 2026-10-14-01 — TODO48 TEXT 서버 정책과 C# 표시 방어 분리 등록

- 이유: 서버·C# 허용 목록의 이중 관리로 정상 저장된 서식이 클라이언트에서 무시되는 변경 누락 위험을 줄이고, 운영 시점 제거 대상인 Demo를 검사 유지 근거에서 제외할 필요.
- 변경: TODO48에 정책 중복 제거, 크기 안전 범위·색상 변환 방어, 글꼴·정렬 매핑 유지, JSON 타입 오류 경계 및 회귀 검증 기준을 등록. TODO36에 기존 유지 결론을 대체하는 후속 과제 링크와 상태를 명시. Trello 진행 확정에 TODO48 카드와 작업 체크리스트 등록.
- 주요 파일: docs/design/48_TEXT_서버정책_CSharp_표시방어_분리_TODO.md, docs/design/36_TEXT_서식변환_타입검사_중복검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main의 TODO 번호와 작업 규칙 대조, 문서 링크·diff 및 공백 검사. 문서 변경만으로 빌드·실행 테스트 미수행.
- 상태: TODO 등록·구현 대기. 기능 코드·서버 허용 값 변경 없음. 커밋에 포함.

## 2026-10-13-31 — TODO46 API·WPF·관리자 웹 계약 대조 및 불일치 수정

- 이유: 단건 계약·유형별 저장/표시/결과가 서버·WPF·Demo·관리자 웹·명세·예제·Excel·Word·제안서 0.3 사이에서 일치하는지 대조하고 불일치를 정리.
- 변경:
  - 서버: 관리자 저장 시 hideDays를 1~3650으로 제한(`PopupService`, 기존은 1 이상만 — 3650 초과 저장 시 WPF HIDDEN 결과가 REJECTED로 종결되어 숨김 미적용). 단건 구조에 맞게 주석 정정(WpfPopupItem·PopupFooterAction·PopupWindowOptions·WpfPopupService·WpfResultItemResponse).
  - WPF·Demo: Demo 게이트웨이가 거절 시 영수증을 지워 서버 롤백 동작과 같게 하고 HIDDEN hideDays 3650 상한 검사. DisplayOrder를 Demo 정렬 전용(서버 응답에 없음)으로 주석·Demo 옵션 라벨 정정, Demo VIDEO+QUIZ videoTitle을 surveyTitle과 같게. 목록·popups[] 주석 정정.
  - 문서: POPUP_INTERFACE_SPEC(설계 35 이전 3.7 이력에 대체 표기, §6.4 날짜, §10.9 제안서 0.3과 구현 계약 차이 표, HIDDEN 우선·시청 기록 미저장 명시, VIDEO+QUIZ 제목 1개 저장, plainText 조건부, hideDays 1~3650), ALL/MINIMAL(hideDays·plainText·TextBlocks 최소 범위 의미·HIDDEN 우선), 옵션 가이드(TEXT 통합 규칙·hideDays), 예제 JSON 2종(VIDEO+QUIZ videoTitle), 설계34 sentAt 종결 표기, Excel(RESULT_REQUEST·RESPONSE G열 어긋난 비고 정정, 개요 버전·기준일·조회 API 문구, 공통 hideDays 범위, TEXT 통합 규칙, Sample 전 유형 deliveryId·VIDEO+QUIZ 제목), Word 생성 스크립트 날짜·부록 문구 수정 후 Word/PDF v3.7 재생성. 설계46 대조 결과 기록.
- 주요 파일: zero-rule-server/(service/core .../PopupService.java·wpf/WpfPopupService.java, domain .../PopupFooterAction.java·PopupWindowOptions.java·wpf/WpfPopupItem.java·wpf/WpfResultItemResponse.java, 테스트 PopupAdminQuestionsTest.java), popup-frameWork/Popup/(Services/DemoPopupGateway.cs·DemoPopupDataService.cs, Dtos/PopupResponseDto.cs·WpfResultDtos.cs, Models/PopupOptions.cs, Factories/PopupFactory.cs, DemoOptionsWindow.Fields.cs), docs/interfaces/*, docs/POPUP_OPTION_GUIDE.md, docs/design/(34_*, 46_*), scripts/export-interface-word.cjs, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test --offline --continue`(로컬 XE) 125건 통과·skip 0(hideDays 범위 테스트 추가). WPF BehaviorTests 962건(Demo 거절 후 같은 resultId 재처리, HIDDEN 3651 거절 추가)·RecoveryTests 158건(로컬). 명세 json 블록·예제 JSON 37건, Excel 예시 JSON 파싱, docx 본문 반영 확인. 관리자 웹 코드는 변경 없음. 미실행: 관리자 웹 등록·수정·미리보기 화면 왕복(로그인 필요), 원격 개발 서버 배포 후 확인.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-13-30 — TODO45·47 결정 기록 및 실환경 검증(로컬 새 서버 + 원격 개발 DB + WPF)

- 이유: 단건 RESULT 재전송·오류 정책(TODO45)과 팝업 유효성·전달 상태(TODO47)의 결정값을 기록하고 실제 서버·DB·WPF 연동 증거를 남길 필요.
- 결정: 45-3·45-4·47-7(최종 장애 복구 정책, resultId 본문 비교·보존 기간·전달 건 만료)은 현행 동작을 임시 기준으로 유지하고 주간회의까지 명시적 보류 — 검증 통과를 정책 확정으로 표시하지 않음. 47-4 이미 열린 팝업 강제 회수·긴급 공지 끼어들기는 범위 밖 확정(게시중단 전 표시 건 결과는 수용). 47-5 진행 단위는 사번 단위 유지(한 PC에서 완료하면 다른 PC 조회에서도 제외), 다중 PC 동시 표시 허용 여부와 다른 PC에 열린 팝업의 결과 수신 기준은 보류.
- 검증(실환경): 이 PC에서 새 서버(local 프로파일, 프로토타입 로그인)를 원격 개발 DB(11g XE)에 연결. HTTP 시나리오 21건 통과 — POST 조회 단건 구조, 원격 기존 TEXT 행 제목·설명 병합, 결과 전 재조회 같은 deliveryId, TEXT 닫기 ACCEPTED/AVAILABLE·완료, 같은 resultId DUPLICATE(+nextStatus), 같은 전달 건 다른 resultId WPF_DELIVERY_COMPLETED, VIDEO 미완료 닫기 유예 1800초, AVAILABLE 뒤 게시중단 시 popup=null, SURVEY 제출 EMPTY→null, OPEN 건 게시중단 시 EXPIRED 후 다음 후보, EXPIRED 건 결과 수용, 원격 DB 같은 결과 동시 제출 ACCEPTED 1·DUPLICATE 1, 401·426·400·WPF_INVALID_RESULT·WPF_INVALID_DELIVERY, 요청 로그. 실제 WPF exe(API 모드, 가짜 SSO, 사용자 E1003): 원격 TEXT 표시(합친 본문)→UI 자동화로 닫기→결과 저장(완료)→설문 즉시 표시, 표시 중 조회 요청 없음, 강제 종료·재실행 시 같은 OPEN 전달 건 재표시. 검증 스크립트의 SQL*Plus 한 줄 다중 문장 오류로 게시중단 UPDATE가 실행되지 않아 처음 2건이 실패했으나 스크립트 수정 후 통과(서버 문제 아님). 테스트 사용자 E1002·E1003의 기록과 게시 상태는 검증 후 정리(잔여 0), E1001 기존 기록은 미변경.
- 주요 파일: docs/design/(45_단건_RESULT_재전송오류_정책검증_TODO.md, 47_팝업유효성_게시중단_전달상태_정책검증_TODO.md), version-history/CHANGELOG.md.
- 미실행: 원격 개발 서버 배포, 실제 WPF의 401 재로그인·426 안내·5xx 복구 화면, 원격 DB의 조회·결과 경합 재현, 다중 PC, 폐쇄망.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-13-29 — TODO44 Background Overlay 키보드와 종료 동작 검토 진행 확정 정정

- 이유: Background Overlay 키보드와 종료 동작 검토를 보류 과제로 분류한 상태를 개발 진행 확정으로 정정할 필요.
- 변경: TODO44 문서를 다시 추가하고 구현 범위·기존 과제 대조·검증 기준을 기록. Trello 카드의 보류 표기를 제거하고 TODO 번호·Git 문서 링크 연결 후 진행 확정으로 이동.
- 주요 파일: docs/design/44_BackgroundOverlay_키보드종료_동작검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 Trello 카드와 대응 번호 대조. 이전 TODO43/44 번호 유지, 다른 보류 3건은 Git에 추가하지 않음. 문서 변경으로 빌드·실행 테스트 대상 없음.
- 상태: 개발 과제 확정·TODO 등록. 기능 코드·DB 변경 및 실행 테스트 미수행.

## 2026-10-13-28 — TODO43 passingScore와 completionRatio 버튼 활성화 UX 진행 확정 정정

- 이유: passingScore와 completionRatio 버튼 활성화 UX를 보류 과제로 분류한 상태를 개발 진행 확정으로 정정할 필요.
- 변경: TODO43 문서를 다시 추가하고 구현 범위·기존 과제 대조·검증 기준을 기록. Trello 카드의 보류 표기를 제거하고 TODO 번호·Git 문서 링크 연결 후 진행 확정으로 이동.
- 주요 파일: docs/design/43_완료조건_버튼활성화_UX_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 Trello 카드와 대응 번호 대조. 이전 TODO43/44 번호 유지, 다른 보류 3건은 Git에 추가하지 않음. 문서 변경으로 빌드·실행 테스트 대상 없음.
- 상태: 개발 과제 확정·TODO 등록. 기능 코드·DB 변경 및 실행 테스트 미수행.

## 2026-10-13-27 — 보류 과제 Git 제외 및 Trello 단계 구분 정정

- 이유: 보류·미확정 과제는 Trello TODO 구체화까지만 관리하고 확정된 과제만 Git에서 관리하는 기준 반영.
- 변경: 보류 제안의 TODO40~44 문서를 현재 main에서 제거하고 초기 등록 항목(19~23)을 정리. 보류 5건은 Trello 진행 프로세스 구체화 완료에서 관리하며 TODO45~47 확정 후속 정책·계약·전달 검증 과제는 Git에 유지하고 진행 확정으로 이동.
- 주요 파일: docs/design/40~44 문서 삭제, version-history/CHANGELOG.md.
- 검증: 제안 카드 5건·구체화 카드 3건 분류 대조. TODO45~47 유지 및 보류 5건 삭제 대상 확인. 문서·카드 작업으로 빌드·테스트 미실행.
- 상태: 현재 소스에서 보류 과제 제외. 기존 커밋 이력 재작성 없음, 구현 코드·DB 변경 없음.

## 2026-10-13-26 — TODO47 팝업 유효성 게시중단과 전달 상태 후속 검증 과제 등록

- 이유: Trello 진행 프로세스 구체화 완료 과제를 저장소에서 추적하고 진행 확정 착수 범위로 정리할 필요.
- 변경: TODO47 문서 추가. TODO35 전달 건과 TODO39 사용자 잠금·동시성의 구현·자동검증 완료 범위를 연결하고 남은 다중PC·만료·실환경 정책을 관리한다. 전달 건 테이블과 원격 DDL은 이미 반영되어 재적용 작업을 만들지 않는다. 원본 카드·기존 과제 연결, 정책 결정·구현·검증 기준을 구분.
- 주요 파일: docs/design/47_팝업유효성_게시중단_전달상태_정책검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main 221e9ff의 TODO1~39·Trello 두 목록의 열린 카드 8건과 대조해 번호 중복 없음. TODO35·39 구현/자동검증 완료 범위와 남은 정책·실환경 검증 분리. Astra 추가 검토로 상시 개념 미확정·제출버튼 교착·대상/로그 표현 구분 확인. 문서 변경만으로 빌드·테스트 대상 없음.
- 상태: TODO 문서 등록. Git 반영 후 카드에 TODO 번호·문서 링크를 연결하고 진행 확정으로 이동할 대상. 기능 코드 변경·새 DB 적용·실행 테스트 미수행.

## 2026-10-13-25 — TODO46 API WPF 관리자웹 계약 통합 검증 과제 등록

- 이유: Trello 진행 프로세스 구체화 완료 과제를 저장소에서 추적하고 진행 확정 착수 범위로 정리할 필요.
- 변경: TODO46 문서 추가. 새 단건 계약과 유형별 저장·표시·결과를 문서 및 실제 파일·연동 증거로 대조한다. 현재 원본 카드의 popups[]·nextPopup 및 IMAGE linkUrl ORIGINAL 전용 설명은 오래된 기준이므로 그대로 구현하지 않는다. 원본 카드·기존 과제 연결, 정책 결정·구현·검증 기준을 구분.
- 주요 파일: docs/design/46_API_WPF_관리자웹_계약통합검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main 221e9ff의 TODO1~39·Trello 두 목록의 열린 카드 8건과 대조해 번호 중복 없음. TODO35·39 구현/자동검증 완료 범위와 남은 정책·실환경 검증 분리. Astra 추가 검토로 상시 개념 미확정·제출버튼 교착·대상/로그 표현 구분 확인. 문서 변경만으로 빌드·테스트 대상 없음.
- 상태: TODO 문서 등록. Git 반영 후 카드에 TODO 번호·문서 링크를 연결하고 진행 확정으로 이동할 대상. 기능 코드 변경·새 DB 적용·실행 테스트 미수행.

## 2026-10-13-24 — TODO45 단건 RESULT 재전송과 오류 분류 후속 정책 검증 과제 등록

- 이유: Trello 진행 프로세스 구체화 완료 과제를 저장소에서 추적하고 진행 확정 착수 범위로 정리할 필요.
- 변경: TODO45 문서 추가. TODO34·35·39에서 구현한 결과 상태·큐·복구를 다시 구현하는 과제가 아니다. 단건 전환 후 남은 최종 장애 정책 결정과 실제 서버·WPF 오류 분기 증거를 관리한다. 원본 카드·기존 과제 연결, 정책 결정·구현·검증 기준을 구분.
- 주요 파일: docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main 221e9ff의 TODO1~39·Trello 두 목록의 열린 카드 8건과 대조해 번호 중복 없음. TODO35·39 구현/자동검증 완료 범위와 남은 정책·실환경 검증 분리. Astra 추가 검토로 상시 개념 미확정·제출버튼 교착·대상/로그 표현 구분 확인. 문서 변경만으로 빌드·테스트 대상 없음.
- 상태: TODO 문서 등록. Git 반영 후 카드에 TODO 번호·문서 링크를 연결하고 진행 확정으로 이동할 대상. 기능 코드 변경·새 DB 적용·실행 테스트 미수행.

## 2026-10-13-18 — TODO39 단건 API 복구·동시성·TEXT 정합성 보완 구현

- 이유: TODO39에서 확인한 5개 보완(큐 파일 읽기 실패 시 조회 허용, 복구 재전송 결과의 EMPTY 무시, 헤더 표시·본문 숨김 TEXT 행의 헤더 소실, 조회와 결과 커밋 경합, 동일 결과 동시 제출 판정) 구현. 39-3 규칙은 "헤더만 보이기"로 확정(보이던 제목·설명만 본문 문단으로, 숨긴 본문은 표시 응답에서 제외, 관리자 재저장 시 숨긴 본문 삭제 허용).
- 변경:
  - 39-1 WPF: `PopupResultQueue.FlushAsync`가 큐 파일을 읽거나 보존할 수 없으면 메모리 보관분 전송 후에도 Blocked 반환(파일 원본 유지).
  - 39-2 WPF: `MainWindow.LoadAndShowAvailablePopupsAsync`가 이번에 저장한 결과의 nextStatus=EMPTY면 조회 없이 최신 조회 간격 대기, `OnPopupFinished`는 같은 메서드로 위임(닫힘 직후·복구 경로 공통). AVAILABLE·nextStatus 생략·빈 큐 최초 조회는 즉시 조회 유지.
  - 39-3 서버: `PopupRichText.mergeLegacyHeader`에서 헤더 표시 + `showPlainText=false` 행은 헤더 문단만 보내고 `showPlainText=true`로 변경.
  - 39-4·39-5 서버: `WpfPopupMapper.lockActiveUser`(APP_USER 행 FOR UPDATE)를 조회 시작·결과 처리 시작에서 먼저 잡아 사용자 단위 직렬화. 결과 처리는 잠금 후 영수증 확인으로 동시 제출의 뒤 요청이 DUPLICATE. 잠금 순서 사용자 → 전달 건, 다른 사용자와 독립.
  - 39-6 문서: POPUP_INTERFACE_SPEC(3.7 이력에 설계 39, TEXT 변환 규칙, §12.1 임시 기준에 39-1·39-2 및 예외 이후 재표시·큐 비누적 설명), ALL/MINIMAL, popup-frameWork README, 설계35·37·39 갱신, Word/PDF v3.7 재생성. API 필드 계약 변경 없음(Excel 유지).
- 주요 파일: popup-frameWork/Popup/(MainWindow.xaml.cs, Services/PopupResultQueue.cs), zero-rule-server/(service/core .../popup/PopupRichText.java·wpf/WpfPopupService.java·wpf/WpfResultProcessor.java, repo/core mappers/popup/WpfPopupMapper.xml·WpfPopupMapper.java, 테스트 PopupContentAssemblerTest·WpfPopupServiceTest·WpfResultProcessorTest·WpfPopupDatabaseTest), docs/interfaces/(POPUP_INTERFACE_SPEC.md, WPF_POPUP_ALL_SPEC.md, WPF_POPUP_MINIMAL_SPEC.md, WPF_Popup_API_Interface_v3.7.docx·pdf), popup-frameWork/README.md, docs/design/(35_*, 37_*, 39_*), version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test --offline --continue`(로컬 XE) 124건 통과·skip 0 — 신규 Oracle 동시성 테스트(두 연결·실제 커밋: 결과 커밋 전 조회 잠금 대기 후 TEXT 완료·SURVEY 유예 각각 새 OPEN 미발급, 다른 사용자 즉시 처리, 동시 조회 OPEN 1건 재사용, 동일 결과 동시 제출 ACCEPTED 1·DUPLICATE 1·영수증 1·표시 횟수 1), TEXT 표시 조합 변환 테스트, 잠금 순서 단위 테스트. WPF BehaviorTests 960건(복구 ACCEPTED/EMPTY·DUPLICATE/EMPTY 조회 0회·2700초 예약, AVAILABLE·nextStatus 생략 즉시 조회, 빈 큐 최초 조회), RecoveryTests 158건(큐 파일 배타 잠금 시 조회 보류·잠금 해제 후 같은 resultId 전송). 첫 Oracle 테스트 실행에서 MyBatis `commit()`이 쓰기 없는 세션의 커밋을 건너뛰어 FOR UPDATE 잠금이 남아 대기하는 테스트 하네스 문제를 확인, `commit(true)`로 수정(운영 코드는 Spring 트랜잭션 관리자가 커밋해 해당 없음). 중단된 실행이 남긴 로컬 테스트 데이터(E1003)는 정리. 미실행: 원격 개발 환경 새 서버 반영 후 실제 서버+WPF 화면, 원격 DB 동시성, 폐쇄망 반입.
- 상태: 커밋에 포함. 원격 반영.
- 보완(동시성 검증 정확도·상태 표기): 첫 기록의 "동시 조회 OPEN 1건 재사용" 확인은 앞 요청이 커밋된 뒤 실행되어 실제로는 순차 재조회의 deliveryId 재사용만 검사했으므로 표현을 정정. 두 조회를 시작 latch로 같은 시점에 출발시키는 동시 조회 검증을 추가(5회 반복, 매회 같은 deliveryId·전달 건 1건). 잠금 대기 확인을 고정 대기(700ms) 대신 작업 진입 latch + 제3 연결 `FOR UPDATE NOWAIT`의 ORA-00054(잠금 보유) + 해제 전 미완료로 변경. `WpfPopupDatabaseTest` 2건 통과(로컬 XE). TODO39 연결 항목의 "진행 확정·개발 대기" 표기를 검증대기·구현 완료 상태로 정정하고 Trello 설명도 맞춤. 원격 반영.

## 2026-10-13-17 — TODO39 단건 API 복구·동시성·TEXT 후속 보완 계획 추가

- 이유: 7e7a56f 포함부터 76d50e6까지 TODO35·37 구현 검토의 복구 분기·동시성·기존 TEXT 표시 보존 누락을 후속 과제로 관리하고 문서 상태를 맞춤.
- 변경: TODO39에 큐 파일 읽기 실패 시 조회 보류, 복구 EMPTY 대기, TEXT 헤더 표시/본문 숨김 조합 보존, 조회·결과 커밋 경합 보호, 동일 결과 동시 요청 DUPLICATE 판정의 재현 조건·보완 방향·검증 기준 추가. TODO35의 기존 400 격리·INTERNAL_ERROR 상한 이후 조회 차단 해제 예외를 임시 동작으로 명시. TODO37의 TODO35 상태·popup 명칭 갱신 및 후속 검증 연결. Trello TODO39 진행 확정 등록·구현/회귀 체크리스트 연결.
- 주요 파일: docs/design/(39_단건_API_복구_동시성_TEXT_정합성_보완_TODO.md, 35_WPF_단건_팝업_조회_결과_API_흐름_TODO.md, 37_TEXT_EDITOR_BODY_통합검토_TODO.md), version-history/CHANGELOG.md.
- 검증: 검토 기준 및 최신 main 804cc00 대조(후속 변경은 원격 DB 적용 기록). TEXT 실제 Java 변환 메서드로 헤더 병합 후 showPlainText=false 유지 확인. 검토 범위 JSON/XML 파싱·diff 공백 검사 통과. 큐·복구·동시성은 코드 검토이며 Oracle 동시 요청·WPF 화면 재현·전체 테스트는 미실행(Gradle 다운로드 접근 불가·WPF 환경 없음). TODO 링크·체크리스트와 Git diff 확인.
- 상태: 계획·문서 보완만 반영. 코드 수정·새 검증 시나리오 실행 대기. TODO 문서와 변경 이력을 커밋에 함께 포함.

## 2026-10-13-16 — TODO35 단건 순차 조회·결과 1건 수신 API 구현(제안 0.3 기준)

- 이유: 팝업 순차 전달 API 제안 0.3(`docs/interfaces/popup_api_proposal_v0.3.docx`)의 정상 흐름(로그인 → 단건 조회 → 표시 → 결과 1건 수신 → nextStatus에 따른 다음 조회) 구현. 결정값: 기존 조회 경로를 POST로 교체, 전달 건(deliveryId) 포함, 결과 요청은 기존 필드 유지 + deliveryId, TEXT·IMAGE 닫기는 완료 처리, 설문·퀴즈·영상 미완료 결과는 저장 시각부터 pollingIntervalSeconds 동안 사용자·팝업 단위 재노출 유예(조회·nextStatus 공통 조건).
- 변경:
  - DB: `WPF_POPUP_DELIVERY` 신설(사용자당 OPEN 1건 함수 기반 유니크 인덱스, `DEFER_UNTIL_AT`). `01` §12 반영, 증분 `15_wpf_popup_delivery_oracle.sql` 추가.
  - 서버: `POST /p/api/wpf/popups` → `{pollingIntervalSeconds, popup|null}`(popup에 deliveryId, displayOrder·serverTime·userId·popups[] 삭제). OPEN 전달 건 재사용·대상 아님 시 만료·동시 조회 시 유니크 위반 재조회. `POST /p/api/wpf/popups/results` 결과 1건 → `{resultId, status, nextStatus}`(전달 건 소유·팝업 일치·미종료 검증, 처리 후 전달 건 종료·유예 기록, 후보 확인은 조회와 같은 SQL 조각 `eligiblePopupCte` + ROWNUM 1, 후보 확인 실패는 nextStatus 생략·`WPF_NEXT_STATUS_UNKNOWN`). 새 거절 코드 `WPF_INVALID_DELIVERY`·`WPF_DELIVERY_COMPLETED`. 일괄 envelope·results[] 삭제.
  - WPF: 게이트웨이 `GetNextPopupAsync`·`PostResultAsync`, 결과 대기열 저장 순서 1건씩 전송(미종결에서 멈춤 → `ResultFlushOutcome`), MainWindow 1건 표시 → 닫힘 → 결과 → AVAILABLE 즉시 조회·EMPTY 최신 간격 대기, 표시 중 조회 금지, `_shownPopupIds` 삭제, 빈 조회 대기를 기동 시점 경계 대신 최신 간격 전체로 변경. deliveryId를 PopupOptions·PopupResultBuilder로 전달. Demo 게이트웨이·Demo 화면도 단건 흐름.
  - 장애 복구(주간회의 결정 대기) 임시 기준: 기존 디스크 대기열 유지, 미전송 결과를 순서대로 1건씩 재전송, 미종결 결과가 남으면 다음 팝업을 조회하지 않고 복구 간격 뒤 재시도. 400 결과는 실행 중 격리, INTERNAL_ERROR는 실행당 3회 후 차단 해제.
  - 문서: POPUP_INTERFACE_SPEC(3.7 변경 이력에 설계 35, 버전 유지)·ALL/MINIMAL 명세·옵션 가이드 2종·popup-frameWork README·미리보기 대응 문서, 예제 JSON 5종(유형별 예제는 popup 카탈로그 구조), Excel 정의서(공통·유형별 경로 popup., deliveryId 행, RESULT_REQUEST/RESPONSE 단건·nextStatus, 개요·Sample), Word/PDF v3.7 재생성, DB README·설계05, 설계35 결정·구현·검증 기록. 제안 0.3 원본 문서 저장소 반영.
- 주요 파일: db/oracle/(01_popup_schema_oracle.sql, 15_wpf_popup_delivery_oracle.sql, README.md), zero-rule-server/(web/api .../wpf/WpfPopupController.java·payload/WpfResultRequest.java, service/core .../wpf/WpfPopupService.java·WpfResultProcessor.java, repo/core mappers/popup/PopupMapper.xml·WpfPopupMapper.xml 및 매퍼 인터페이스, domain .../wpf/WpfNextPopupResponse.java·WpfPopupDelivery.java·WpfResultResponse.java·WpfResultCommand.java·WpfPopupItem.java, 관련 테스트), popup-frameWork/Popup/(MainWindow.xaml.cs, Services/PopupApiService.cs·IPopupGateway.cs·PopupResultQueue.cs·PopupResultBuilder.cs·PopupPollingRecovery.cs·DemoPopupGateway.cs, Dtos/WpfNextPopupResponseDto.cs·WpfResultDtos.cs·PopupResponseDto.cs, DemoWindow.xaml(.cs), Factories/PopupFactory.cs, Models/PopupOptions.cs, Managers/PopupManager.cs), docs/interfaces/*, docs/design/(35_*, 05_*), api/examples/*, version-history/CHANGELOG.md.
- 검증: 로컬 XE(POPUP)에 15 스크립트 실행·재실행 SKIP 확인, 03 재실행으로 로컬 ZERO_RULE 권한 부여. 서버 `gradlew test --offline --continue`(POPUP_TEST_DB_PASSWORD 설정) 120건 통과·skip 0 — 단위·실DB 롤백(TEXT 닫기 완료 → 영상 미완료 유예 1800초 → QUIZ → SURVEY → EMPTY → popup=null, 다른 사용자 전달 건 거절)·실서버 HTTP 통합(POST 조회·재사용, 결과 순차·DUPLICATE·popup=null·커밋 확인). WPF 빌드 경고 0·오류 0, BehaviorTests 955건(실제 MainWindow + 가짜 HTTP: 1건 표시 → 닫힘 → deliveryId 결과 → AVAILABLE 즉시 조회 → EMPTY 2700초 대기, 결과 전송 실패 시 조회 보류·10초 복구 예약), RecoveryTests 153건(로컬, 테스트 프로젝트는 .gitignore 대상). 예제 JSON·명세 json 블록·Excel 예시 JSON 파싱, docx 본문 반영 확인. 미실행: 원격 개발 DB 15 스크립트 적용, 실제 서버+WPF 화면 연동, 관리자 웹 영향 확인(관리자 API 변경 없음), 폐쇄망 반입. 실서버 HTTP 테스트에서 JDK HttpURLConnection이 본문 있는 POST의 401 응답 본문을 읽지 못해 무헤더 401은 상태 코드만 확인(본문 코드는 MockMvc 테스트에서 확인).
- 상태: 커밋에 포함. 원격 반영. 원격 개발 DB에 15 스크립트 적용 전에는 새 서버의 조회·결과 API가 ORA-00942로 실패한다.
- 보완(원격 개발 DB 적용): 적용 대상(신규 테이블 1개·인덱스 2개, 기존 객체 변경 없음)을 확인하고 원격 개발 DB(11g XE, `ZERO-RULE` 스키마)에 `15_wpf_popup_delivery_oracle.sql` 실행 — 생성 OK, 행 0. 접속 시 하이픈 계정명은 대문자 `"ZERO-RULE"`로 인용해야 하며 서버 설정(JndiResource)의 접속 정보를 사용. db/oracle/README.md·설계35 적용 현황 갱신. 새 서버 반영·실제 연동 확인은 미실행. 원격 반영.

## 2026-10-13-15 — TODO37 TEXT 콘텐츠 제목·설명을 서식 본문(textBlocks)으로 통합

- 이유: 서식 본문으로 제목·설명 역할까지 표현할 수 있어 TEXT.content의 별도 제목·설명 영역을 본문으로 통합(진행 확정 과제). textBlocks 이름 유지, plainText는 서버 파생값으로 유지하기로 결정.
- 변경:
  - 서버: TEXT 저장 시 CONTENT_TITLE·DESCRIPTION을 NULL로 저장하고 `showContentHeader`를 저장하지 않음(`PopupService`). 조회 시 통합 전 행의 제목·설명을 본문 앞 문단(제목 굵게·24, 설명 기본)으로 합치고 plainText도 같은 순서로 앞에 붙임. textBlocks가 없던 행은 plainText 줄을 문단으로 변환. showContentHeader=false 행의 숨긴 값은 합치지 않음(`PopupRichText.mergeLegacyHeader`, `PopupContentAssembler`). DB 변환 스크립트·DDL 변경 없음(컬럼은 다른 유형이 계속 사용).
  - 관리자 웹: TEXT 편집의 콘텐츠 제목·설명 입력과 `콘텐츠 제목·설명` 스위치 제거, 미리보기의 TEXT 제목·설명 영역 제거.
  - WPF: `TextPopupContentDto`의 ContentTitle·Description·ShowContentHeader, TEXT 화면 제목·설명 영역과 미사용 TitleTextStyle 제거. Demo TEXT 샘플의 제목·설명을 본문 앞 두 문단으로 이동.
  - 문서·샘플: POPUP_INTERFACE_SPEC(3.7 변경 이력에 설계 37 추가, 버전 유지), WPF_POPUP_ALL_SPEC·WPF_POPUP_MINIMAL_SPEC(최소 범위는 세 필드 삭제만, textBlocks 미추가), 옵션 가이드 2종, 미리보기 대응 문서, 예제 JSON 3종, DB 샘플 SQL(SAMPLE-TEXT-001), 설계05 메모, Excel 정의서 TEXT 시트 3행 삭제·메모·Sample 갱신(XML 수준 편집), Word/PDF v3.7 재생성. 설계37 결정·구현·검증 기록 및 카드 대응표 상태 갱신.
- 주요 파일: zero-rule-server/service/core/.../popup/(PopupRichText.java, PopupContentAssembler.java, PopupService.java, PopupContentAssemblerTest.java), zero-rule-web/main/src/features/RgstPop/(PopupEditorDialog.tsx, PopupPreview.tsx), popup-frameWork/Popup/(Dtos/TextPopupContentDto.cs, Factories/PopupFactory.cs, Views/Contents/TextPopupView.xaml(.cs), Services/DemoPopupDataService.cs, DemoOptionsWindow.Fields.cs), docs/interfaces/*, docs/(POPUP_OPTION_GUIDE.md, POPUP_USER_OPTION_GUIDE.md), docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/design/(05_Oracle_DB_설계.md, 37_TEXT_EDITOR_BODY_통합검토_TODO.md), api/examples/wpf-popups-response.json, db/oracle/02_popup_sample_oracle.sql, version-history/CHANGELOG.md.
- 검증: 서버 `gradlew test --offline` 성공(최근 실행 112건, Oracle 연동 6건 skip) — 통합 전 행 합침(여러 줄·빈 줄·기존 textBlocks), 합친 본문의 저장 검증 통과·파생 plainText 일치, 숨김 행 미병합, 저장 옵션 정리 포함. 관리자 웹 `tsc --noEmit`·eslint(변경 파일)·`npm run build` 성공. WPF BehaviorTests 938건·RecoveryTests 146건 통과(로컬, 테스트 프로젝트는 .gitignore 대상), 렌더링 이미지에서 제목이 첫 문단으로 표시됨 확인. 예제 JSON·명세 예제·SQL 옵션 JSON 파싱, Excel TEXT 시트·Sample JSON, docx 본문 확인. 미실행: 브라우저 화면 확인, 실제 서버 연동 재편집 저장, 원격 개발 DB 기존 TEXT 행 조회·샘플 SQL 실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-13-14 — TODO35 착수 전 현행 대조 및 구현 보류 사유 기록

- 이유: 단건 조회·결과 수신 흐름 구현 전 현행 코드 대조에서 결정이 필요한 항목이 확인되어 구현 보류.
- 변경: 설계35 §4에 현행 구조(목록·배치 결과·디스크 대기열), 확정 사항(기존 `GET /api/wpf/popups` 응답을 단건 구조로 교체, 새 경로 없음), 미결 사항(결과 수신 요청 단건/배열, 닫기(CLOSED) 후 재노출 기준) 기록. CLOSED는 완료·숨김으로 기록되지 않아 단건 흐름에서 nextStatus=AVAILABLE → 같은 팝업 재조회가 반복될 수 있고, 현재는 클라이언트 `_shownPopupIds`로 걸러짐을 명시.
- 주요 파일: docs/design/35_WPF_단건_팝업_조회_결과_API_흐름_TODO.md, version-history/CHANGELOG.md.
- 검증: 서버 `selectAvailablePopups` 제외 조건(숨김·완료), WPF `MainWindow.xaml.cs`의 `_shownPopupIds` 사용 확인. 실행 코드 변경 없음.
- 상태: 커밋에 포함. 원격 반영. 구현 보류(결정 대기).

## 2026-10-13-13 — TODO36 C# 서식 화이트리스트 검토 완료(유지 결정)

- 이유: 서버·웹·C# 서식 허용 규칙 중복 여부와 C# 검사 제거 가능 범위 판단.
- 변경: 세 구현의 색·크기·글꼴·정렬·키·개수 규칙 대조표, 호출 경로별 검증 경계, 표시 변환과 정책 검사 구분, 결정 근거를 설계36에 기록. 서버 검증이 관리자 저장 시에만 실행되고 조회 응답·Demo 내장 샘플은 재검증하지 않아 C# 검사를 표시 단계 방어선으로 유지. 호출처가 없는 `PopupRichText.ToPlainText` 삭제, 클래스 주석에 유지 근거 추가. 허용 규칙·인터페이스 계약 변경 없음. JSON 형식 오류(예: `"bold":"true"`) 시 TEXT 팝업 생성 실패 위험은 범위 밖 잔여 위험으로 기록.
- 주요 파일: docs/design/36_TEXT_서식변환_타입검사_중복검토_TODO.md, popup-frameWork/Popup/Views/Contents/PopupRichText.cs, version-history/CHANGELOG.md.
- 검증: 서버 `validateAndDerivePlainText` 호출처가 `PopupService` 저장 경로뿐임을 grep으로 확인. `ToPlainText` 호출처 없음 확인. BehaviorTests 936건 통과(로컬). 형식 오류 시 예외 동작은 코드 확인만, 실행 재현 안 함.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-13-12 — TODO38 WPF TEXT 기울임 글자 우측 잘림 수정

- 이유: WPF 팝업 서식 본문에서 줄 끝 기울임 글자의 오른쪽 획이 잘리는 표시 오류 수정.
- 변경: 원인을 문단 TextBlock이 ScrollViewer 표시 영역 폭과 같아 기울어진 획 돌출분(글자 크기의 최대 약 33%)이 표시 영역 클리핑에 걸리는 것으로 확인. 외곽 클리핑은 유지하고 기울임 구간이 있는 문단에만 가장 큰 기울임 글자 크기 × 0.35(올림)의 오른쪽 Padding을 두는 `PopupRichText.ReserveItalicOverhang` 추가. 본문 기본 크기 적용(ApplyBodyFontSize) 후 다시 계산. 기울임이 없는 문단은 배치 변화 없음. 기울임 문단의 오른쪽 정렬 줄 끝·줄바꿈 위치가 여유 폭만큼 안쪽으로 이동.
- 주요 파일: popup-frameWork/Popup/Views/Contents/(PopupRichText.cs, TextPopupView.xaml.cs), docs/design/38_WPF_TEXT_기울임_우측잘림_TODO.md, version-history/CHANGELOG.md.
- 검증: BehaviorTests에 `CheckItalicOverhang38` 추가(로컬, .gitignore 대상이라 미커밋) — 폭 300px 오른쪽 정렬 기울임 문단을 경계 밖까지 렌더링해 잉크 위치 측정. 수정 전 실패(잉크 301px) 재현, 수정 후 글꼴 4종 × 크기 2종 × 문자열 3종·본문 크기 32 변경 모두 경계 안, 비기울임 문단 Padding 0. 전체 936건 통과. 실제 팝업 화면·고DPI·사용자 재현 문자열 확인은 미실행.
- 상태: 커밋에 포함. 원격 반영. 실제 화면 회귀 확인 남음. MINIMAL/ALL 명세는 표시 보정으로 계약 변경이 없어 유지.

## 2026-10-13-11 — TODO26 Header/Footer 분리 설계 폐기 상태 동기화

- 이유: Trello 상태와 현행 코드·설계 문서 정합성 보완.
- 변경: 설계26을 Trello와 동일한 폐기로 명시. 과거 체크리스트는 이력으로 보존하며 이미 구현된 PerMonitorV2·Win32 모서리 DPI/드래그 보완은 유지. 주요 파일: docs/design/26_VIDEO_팝업_HWND_구조_개선_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 main과 Trello 카드 대조, VideoPopupView.xaml의 CompositionControl 및 OpaqueWindowCorners.cs의 UpdateLayeredWindow 확인. ALL/MINIMAL 현행 구현 설명 확인, 기능 계약 변경 없어 유지.
- 상태: 문서·카드 정리. 실행 코드 변경·빌드·런타임 테스트 미실행.

## 2026-10-13-10 — TODO25 모서리 구현 설명 및 완료 이력 분류 정정

- 이유: Trello 상태와 현행 코드·설계 문서 정합성 보완.
- 변경: 설계25의 WPF HwndSource·지연 재생성·CompositionControl 미적용 설명을 현행 Win32 레이어드 창·HWND 재사용·적용 상태로 수정. docs/reviews/20261013_TRELLO_완료이력_현행구조_대조.md에 완료 카드의 대체·통합·부분 제거 구분 기록. 주요 파일: 설계25, 대조 문서, version-history/CHANGELOG.md.
- 검증: 최신 main과 Trello 카드 대조, VideoPopupView.xaml의 CompositionControl 및 OpaqueWindowCorners.cs의 UpdateLayeredWindow 확인. ALL/MINIMAL 현행 구현 설명 확인, 기능 계약 변경 없어 유지.
- 상태: 문서·카드 정리. 실행 코드 변경·빌드·런타임 테스트 미실행.

## 2026-10-13-09 — TODO38 WPF 기울임 글자 잘림 TODO 추가

- 이유: WPF 서식 텍스트 표시 오류 추적 필요.
- 변경: WPF 팝업 우측 끝 italic 글자 잘림 증상·원인 가설·재현 및 회귀 검증 과제 등록.
- 주요 파일: docs/design/38_WPF_TEXT_기울임_우측잘림_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO 번호·카드 대응 및 문서 상태 확인. 실행 코드 변경 없이 빌드·테스트 미실행.
- 상태: TODO만 등록, 진행예정. 세부 미전달 선택값은 임의 확정하지 않음.

## 2026-10-13-08 — TODO37 TEXT BODY 통합 진행 확정

- 이유: 협의 과제의 진행 확정을 저장소와 Trello에 일치시킬 필요.
- 변경: BODY 통합을 진행중으로 전환하고 개발 여부 보류 문구 및 세 카드 대응표 갱신.
- 주요 파일: docs/design/37_TEXT_EDITOR_BODY_통합검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO 번호·카드 대응 및 문서 상태 확인. 실행 코드 변경 없이 빌드·테스트 미실행.
- 상태: 과제 진행 확정, 구현 완료 아님. 세부 미전달 선택값은 임의 확정하지 않음.

## 2026-10-13-07 — TODO36 C# 화이트리스트 정리 진행 확정

- 이유: 협의 과제의 진행 확정을 저장소와 Trello에 일치시킬 필요.
- 변경: 화이트리스트 검토·정리 과제를 진행중으로 전환하고 제거 범위와 표시 방어 책임 구분 유지.
- 주요 파일: docs/design/36_TEXT_서식변환_타입검사_중복검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO 번호·카드 대응 및 문서 상태 확인. 실행 코드 변경 없이 빌드·테스트 미실행.
- 상태: 과제 진행 확정, 구현 완료 아님. 세부 미전달 선택값은 임의 확정하지 않음.

## 2026-10-13-06 — TODO35 API 흐름 진행 확정

- 이유: 협의 과제의 진행 확정을 저장소와 Trello에 일치시킬 필요.
- 변경: API 흐름 과제를 진행중으로 전환하고 복구 정책의 미전달 선택값을 분리.
- 주요 파일: docs/design/35_WPF_단건_팝업_조회_결과_API_흐름_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO 번호·카드 대응 및 문서 상태 확인. 실행 코드 변경 없이 빌드·테스트 미실행.
- 상태: 과제 진행 확정, 구현 완료 아님. 세부 미전달 선택값은 임의 확정하지 않음.

## 2026-10-13-05 — TODO37 TEXT BODY 통합 및 Trello 협의 과제 대조

- 이유: Trello 진행협의중의 TEXT BODY 통합 논의가 저장소 TODO에서 독립적으로 추적되지 않아 보완.
- 변경: TODO37 추가. TEXT.content 내부의 제목·설명 통합 검토, 공통 헤더와 다른 유형의 범위 구분, 서식 원본·파생 문자열·데이터 보존 검토를 기록. 진행협의중 세 카드와 TODO35~37의 대응표 및 원본 링크 추가.
- 주요 파일: docs/design/37_TEXT_EDITOR_BODY_통합검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 진행협의중 카드 3건과 TODO35~37을 대조해 누락·중복 없음 확인. 카드 상세 설명·체크리스트 없음 확인. 문서 내부 링크 대상 확인.
- 상태: 문서 반영. BODY 통합·화이트리스트 제거 개발 결정 보류, 실행 코드 변경·빌드·테스트 미실행. Trello 카드 상태 유지.

## 2026-10-13-04 — TODO36 TEXT 서식 변환·C# 화이트리스트 중복 검토

- 이유: 서버와 C#의 서식 정책 중복 여부 및 표시 변환·오류 방어 책임을 구분할 필요.
- 변경: 진행협의중 카드 `TEXT EDITOR 화이트리스트 CS쪽 제거 여부 체크`(https://trello.com/c/e9oWww78)를 연결. 기존 popupType 중복 분기 중심 설명을 실제 색상·크기 허용 검사와 글꼴 매핑 검토로 정정.
- 주요 파일: docs/design/36_TEXT_서식변환_타입검사_중복검토_TODO.md, version-history/CHANGELOG.md.
- 검증: 최신 원격 main의 popup-frameWork/Popup/Views/Contents/PopupRichText.cs에서 IsAllowedColor, Sizes.Contains, Fonts.TryGetValue 및 nullable 값 확인을 확인. 파일을 찾지 못했다는 기존 작업본 기준 기록을 정정.
- 상태: 검토 TODO만 수정. 화이트리스트 제거 여부 미결정, 코드 변경·실행 테스트 미실행.

## 2026-10-13-03 — TODO35 단건 팝업 API 흐름 및 응답 상태 정리

- Trello 대조 보완: 진행협의중 카드 `목록 조회,결과저장,결과수신 세단계`(https://trello.com/c/z0xv8TnE)를 TODO35에 연결. 실제 API 구분은 로그인·조회·결과 수신이며 결과 저장은 결과 수신 책임임을 명시. 카드 상태와 미결 정책을 유지하고 문서 링크·중복 과제 여부를 확인.

- 이유: 로그인·조회·결과 수신을 세 API로 분리하고 단건 순차 처리하는 합의 사항과 결과 후속 조회 상태를 구현 전 기준으로 보존할 필요.
- 변경: TODO35 추가. 조회 응답의 매 조회 pollingIntervalSeconds, 단건 nextPopup/null, userId·nextStatus 제외 및 C# 단건 DTO를 기록. 결과 응답의 처리 status와 nextStatus(AVAILABLE/EMPTY)를 구분하고 저장 후 후보 유무 확인 및 회의 미결 복구 정책을 분리.
- 주요 파일: docs/design/35_WPF_단건_팝업_조회_결과_API_흐름_TODO.md, version-history/CHANGELOG.md.
- 검증: 기존 TODO29~34 확인 후 번호 중복 없음. 설계 문서 추가만으로 실행 테스트 대상 없음.
- 상태: 요구사항·계약 TODO만 추가. 구현·계약 정의서 갱신·빌드·테스트 미실행.

## 2026-10-13-02 — 20261013 폐쇄망 반입본 생성

- 이유: 20261012 반입 이후의 Demo SSO·로그인 분리 테스트(2026-10-13-01)와 설계 17 폐기 문서(2026-10-12-25)를 폐쇄망에 반입하기 위해 새 반입본 필요.
- 변경: main(f4e768e 소스 기준)에서 scripts/export-offline-package.ps1(-IncludeMockSso -NoZip)로 offline-export/20261013 생성. 서버·웹 묶음은 20261012와 바이트 단위로 같아(6ac5375 이후 zero-rule-server·zero-rule-web 변경 없음) 제외하고 3-popup-frameWork·4-docs만 기존 번호로 구성. MockSso 개인 launchSettings 제외. DELETE-SINCE-20260930(20261012와 같은 목록, 머리글 인코딩만 정상화), MANIFEST, 반입 안내(README-IMPORT), 소스 SHA256, TAR·통합 TGZ 및 체크섬 생성. NuGet·SDK는 20261006 반입본 사용(패키지 참조 변경 없음).
- 주요 파일: offline-export/20261013/ (Git 제외), .offline-verify/package-20261013.ps1·finalize-20261013.ps1 (Git 제외), version-history/CHANGELOG.md.
- 검증: 20261012 대비 WPF 묶음은 DemoWindow.AuthTest.cs 1개 추가(86개), 문서 73개 동일 구성. 반입 WPF 소스와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·폴더형 publish와 -SingleFile publish 성공(popupSample.exe 1개, 91,637,582바이트). TAR·TGZ 항목 수·누출(exe·dll·bin/obj·검증 하네스) 검사 통과. 폐쇄망 PC 반입·실행·배포 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록과 2026-10-12-25·2026-10-13-01 항목은 같은 푸시로 원격 반영.
- 보완(20261012 병합): 20261012 반입본을 폐쇄망에 반입하지 못해 20261013 단독으로는 서버·웹 변경이 빠짐. 20261012의 1-zero-rule-server·2-zero-rule-web 묶음과 MANIFEST를 20261013에 합치고(diff -rq로 원본과 동일 확인), README-IMPORT를 20261007 기준 병합 안내(12 반입분·13 추가분·DB 스크립트 순서)로 재작성. 3·4 묶음은 20261012 파일을 모두 포함(WPF는 DemoWindow.AuthTest.cs만 추가, 문서 73개 동일)해 그대로 사용. finalize 스크립트로 4개 TAR·SHA256SUMS·SOURCE-SHA256SUMS·통합 TGZ 재생성. 20261012.tgz는 따로 반입하지 않음. 폐쇄망 반입·서버 병합 빌드·DB 적용 미실행. 병합 기록은 커밋에 포함해 원격 반영.
- 보완(TODO별 패치노트·AGENTS.md 제외): 묶음별 변경 내용과 확인 위치를 알 수 있도록 1·2·3 묶음 루트에 README-PATCH-<묶음>.md를 추가하고 20261007 이후 변경을 TODO별(10·27~34, IMAGE linkUrl 삭제, 관리자 웹 정합성, Demo 보완)로 파일 목록과 함께 정리. 반입 루트 README.md를 덮어쓰지 않도록 묶음별 고유 파일명 사용, 각 MANIFEST에 항목 추가. 20261012 README에서 누락된 설계 27(allowSeek, YouTube 임베드 제거)을 README-IMPORT 변경 목록에 보완. 개발 저장소 작업 규칙인 AGENTS.md를 4-docs·MANIFEST에서 빼고 scripts/export-offline-package.ps1 문서 묶음 ExtraFiles에서도 제외. finalize로 TAR·체크섬·통합 TGZ 재생성. 패치노트 내용은 adf2617..HEAD 커밋별 변경 파일·커밋 메시지와 대조. 미커밋.

## 2026-10-13-01 — TODO10 Demo SSO·로그인 분리 테스트

- 이유: 서버 팝업 API 연동 없이 SSO 사용자 정보 획득과 서버 로그인 API 호출을 각각 확인할 필요가 있어, 기존 관리 화면 "SSO 로그인 테스트"(SSO→로그인 일괄, DemoMode=false 전용)와 별도로 Demo 화면에 단계별 테스트를 추가.
- 변경: appsettings `PopupApi.DemoSsoLoginTest`(기본 false) 추가. true이고 DemoMode이면 Demo 화면에 `SSO · 로그인 테스트` 영역 표시 — `SSO 테스트`는 Auth.SsoUrl GET(Windows 통합 인증) 후 사번·구분 코드를 입력칸에 채우고, `로그인 테스트`는 입력칸 값으로 BaseUrl+Auth.LoginPath POST(직접 입력으로 단독 호출 가능). 결과칸에 주소·값·소요 시간·실패 예외 표시, 토큰은 길이만 표시하고 보관하지 않음. 팝업 조회·결과 전송·정기 재로그인은 Demo에서 계속 수행하지 않음. MainWindow가 설정을 `DemoAuthTestSettings`로 넘기고 App이 DemoWindow에 연결.
- 주요 파일: popup-frameWork/Popup/(DemoWindow.AuthTest.cs, DemoWindow.xaml, App.xaml.cs, MainWindow.xaml.cs, Models/PopupClientSettings.cs, appsettings.json), popup-frameWork/README.md.
- 검증: WPF 빌드(별도 출력 폴더) 경고 0·오류 0. 기본 출력 폴더는 실행 중인 popupSample.exe 잠금으로 복사 실패. 이후 앱 종료 뒤 DemoSsoLoginTest=true로 Debug 재빌드해 출력 DLL에 설정·버튼 영역 포함 확인(설정은 false로 원복, appsettings는 EXE 내장 리소스라 값 변경 시 재빌드 필요). BehaviorTests·실제 화면·MockSso/서버 연동 확인은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-25 — TODO17 단일 EXE 자동 업데이트 폐기

- 이유: 자동 업데이트 과제를 진행하지 않기로 확정해 착수 보류 상태였던 설계 17을 폐기로 정리하고 관련 문서의 상태 표기를 맞춤.
- 변경: 설계 17 상단 우선순위·상태를 폐기로 변경(설계 초안은 기록으로 유지). 설계 09 P3 항목, 설계 14 후속 TODO 항목을 폐기로 표기. WPF_POPUP_ALL_SPEC 미포함 기능 표의 설계 17 설명을 폐기로 갱신. MINIMAL 명세는 해당 항목이 없어 변경 없음.
- 주요 파일: docs/design/17_WPF_단일_EXE_자동업데이트_TODO.md, docs/design/09_전환계획_및_미결사항.md, docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md, docs/interfaces/WPF_POPUP_ALL_SPEC.md.
- 검증: 문서 변경만 있어 빌드·테스트 대상 없음. docs 내 설계 17 참조 문구 grep으로 확인.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-24 — 인터페이스 정의서 Word/PDF v3.7 생성

- 이유: Markdown 정의서 v3.7(설계 29~34, 문서 정합성 보완, IMAGE linkUrl 삭제 반영)에 맞는 Word/PDF 배포본이 없어 생성. 구버전 v2.0·v3.5·v3.6은 docs/interfaces/OLD(Git 제외)로 옮긴 상태.
- 변경: `scripts/export-interface-word.cjs`로 `docs/interfaces/WPF_Popup_API_Interface_v3.7.docx` 생성(표 42·제목 114), `scripts/export-interface-pdf.vbs`(Word COM)로 필드·목차 갱신 후 `WPF_Popup_API_Interface_v3.7.pdf` 생성.
- 주요 파일: docs/interfaces/WPF_Popup_API_Interface_v3.7.docx, docs/interfaces/WPF_Popup_API_Interface_v3.7.pdf.
- 검증: docx 본문에서 버전 3.7 표기·RETRYABLE_ERROR 포함, VERSION 3.6 표기 없음, linkUrl은 3.7 삭제 이력·ORIGINAL 설명에만 남음 확인. Word에서 PDF 내보내기 정상 완료. PDF 화면 검토는 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-23 — 관리자 웹 WPF 기준 미반영 항목 보완(최소·최대 크기, Header 로고, 표시 위치 미리보기)

- 이유: WPF(C#) DTO·창 동작과 관리자 웹을 대조한 결과 WPF가 사용하는 최소·최대 창 크기를 관리자 화면에서 편집할 수 없었고, 미리보기는 WPF에 없는 Header X 닫기 버튼을 그리며 실제 크기 미리보기에 popupPosition이 반영되지 않아 정합성 보완.
- 변경: 크기 설정에 최소·최대 너비/높이 입력 추가(WPF ApplyWindowSize·EffectiveMaximum 기준 — FULLSCREEN은 숨김, IMAGE는 최소만 표시하고 최대는 작업 영역 90% 안내, 그 밖은 네 값 표시, 서버 검증과 같은 양수·최대≥최소 보정). PopupDimensionField에 helperText 선택 prop 추가. 미리보기 Header의 X 버튼을 제거하고 WPF HeaderLogo.png 사본(`public/images/popup-header-logo.png`)을 같은 크기(100×24)·여백으로 클릭 불가 표시. 실제 크기로 보기 모달에 9방향 위치 정렬 적용(브라우저 창을 작업 영역으로 보고 가장자리 여백 일반 24px·영상 0px, FULLSCREEN 무시, 위쪽 배치 시 종료 버튼을 아래로 이동). 미리보기 대응 문서와 사용자 가이드 갱신.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/(PopupEditorDialog.tsx, PopupPreview.tsx), zero-rule-web/main/public/images/popup-header-logo.png, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, docs/POPUP_USER_OPTION_GUIDE.md.
- 검증: `npx tsc --noEmit -p .` 오류 없음, 변경 파일 eslint 통과, `npm run build` 성공(경고는 기존 미변경 파일에서만). 브라우저 화면 확인은 미실행. WPF DTO 대비 관리자 미편집 항목은 서버가 받지 않는 sizeMode AUTO만 남음(설계 09 미결 18).
- 상태: 커밋에 포함. 원격 반영. 남은 차이 — WPF Header 배경은 검정·미리보기 Header는 흰색, WPF 일반 창은 그림자 여백 24px가 창 크기에 포함, 설문·퀴즈 미리보기는 showFooter와 무관하게 제출 영역 표시.

## 2026-10-12-22 — IMAGE linkUrl(이미지 클릭 링크) 삭제

- 이유: IMAGE linkUrl은 WPF에서 ORIGINAL 모드에만 동작하고 관리자 화면은 모든 모드에서 입력·미리보기를 제공해 동작이 엇갈렸음. 이미지 클릭 링크 기능을 사용하지 않기로 확정해 모든 모드에서 제거하고 데이터·코드를 정규화(운영 버전이 없어 하위 호환 없이 처리).
- 변경: WPF — ImagePopupContentDto.LinkUrl, ImageFillPopupView 생성자 인자·손 모양 커서·ToolTip·클릭 처리기, Demo 옵션 창 linkUrl 항목 삭제. 서버 — AdminPopupSaveCommand·PopupEntity linkUrl, PopupMapper LINK_URL 조회·저장, PopupContentAssembler 응답 조립, PopupService 저장값 추출 삭제. 요청 content에 남은 linkUrl은 거부하지 않고 저장 사본 키 목록(폐기 키)으로 버리며 기존 CONTENT_OPTIONS 사본도 응답에 싣지 않음. DB — `db/oracle/14_drop_link_url_oracle.sql`(CONTENT_OPTIONS의 "linkUrl" 키 제거 후 POPUP_CONTENT.LINK_URL 컬럼 삭제, 재실행 시 SKIP), 01 스키마·README, ERD SQL 3종, export-popup-erwin 라벨 갱신. 관리자 웹 — IMAGE 기본값·저장 키·"클릭 연결 URL" 입력·미리보기 링크 삭제(다음 저장 때 기존 값 제거). 문서 — POPUP_INTERFACE_SPEC 3.7 변경 이력·IMAGE 표·ORIGINAL 설명, ALL/MINIMAL·옵션 가이드·사용자 가이드에서 linkUrl 행 삭제, Excel IMAGE 시트 linkUrl 행 삭제(시트 XML 직접 수정)·개요 핵심 변경 추가. footerLinkUrl·bottomDescriptionUrl은 유지.
- 주요 파일: popup-frameWork/Popup/(Dtos/ImagePopupContentDto.cs, Factories/PopupFactory.cs, Views/Contents/ImageFillPopupView.xaml(.cs), DemoOptionsWindow(.Fields).cs), zero-rule-server/(AdminPopupSaveCommand, PopupEntity, PopupMapper.xml, PopupContentAssembler, PopupService, PopupContentAssemblerTest), db/oracle/(14_drop_link_url_oracle.sql, 01_popup_schema_oracle.sql, README.md), ERD/(01~03 SQL), scripts/export-popup-erwin.cjs, docs/interfaces/*, docs/POPUP_OPTION_GUIDE.md.
- 검증: WPF 빌드 경고·오류 0, 로컬 BehaviorTests 910건 통과(ORIGINAL 이미지에 커서·ToolTip 없음 검사 추가), RecoveryTests 빌드 성공(미실행). 서버 service:core 71건·web:api 34건 통과(실DB 테스트 포함, 컬럼 삭제 후 실행), app 컴파일 성공. 로컬 XE에 14 스크립트 실행 — 값 있는 행 0, 키 있는 행 0, 컬럼 삭제 OK, 재실행 SKIP 확인. Excel은 IMAGE·개요 시트 XML만 바뀌고 파일 정상 열림 확인. ERD/model 스냅샷(2026-09-28)과 .erwin은 재생성하지 않음.
- 상태: 커밋에 포함. 원격 반영. 원격 개발 DB에도 14 스크립트 실행 완료(2026-10-12, 값·키 보유 행 0, 컬럼 삭제 OK, 잔여 0). 이전 버전 서버로 원격 DB를 쓰면 LINK_URL 조회 실패.

## 2026-10-12-21 — 불필요 문서 정리 및 문서 정합성 보완

- 이유: 설계 29~34 이후 docs에 이미 해결된 차이 목록·중복 안내·구버전 정의서가 남아 현행 계약과 다른 내용(Header X 닫기, 구 Demo 화면, IMAGE FILL·TEXT 카드, displayStartAt, v3.5·v3.6 표기, Popup.exe 등)을 안내하고 있어 정리 필요.
- 변경(정리): 삭제 — docs/POPUP_ADMIN_UI_GAP.md(미해결 2건 AUTO 크기 모드·기간/반복 정책은 설계 09 미결 18·19로 이관), docs/FOOTER_LINK_VIDEO_QUIZ.md(유효 내용은 POPUP_USER_OPTION_GUIDE §10~11로 흡수), docs/OPTION_LAYOUT_DEMO.md, docs/interfaces/popup-interface-examples.json(삭제된 구 WPF-01~06 예제), 설계 08·16·21(21은 설계 20 §6으로 통합), docs/reviews/20261007_커밋메시지_TODO_분류검토.md. 구버전 Word/PDF(v2.0·v3.5·v3.6)는 docs/interfaces/OLD/로 옮기고 .gitignore에 추가해 로컬에만 보관. zero-rule-web/POPUP_PREVIEW_WPF_PARITY.md는 docs/reviews/로 옮겨 현행 기준으로 재작성(미리보기 Header X 표시·IMAGE linkUrl 모든 모드 링크·popupPosition 미반영을 알려진 차이로 기록). 설계 03에는 대체됨 배너 추가.
- 변경(정합성): POPUP_INTERFACE_SPEC — IMAGE linkUrl ORIGINAL 전용, sentAt 서버 선택, 426 참조 §13.1, 400 의미(결과 API 항목 오류는 200 REJECTED), Header 닫기 서술, results[] 공통 표 보강, 항목 code 값 표 신설, 필수 여부 표기 기준, §15 TEXT textBlocks. ALL/MINIMAL — IMAGE 관리자 신규 기본 ADAPTIVE, 호환 필드 서술 제거, MINIMAL HideDays·DisplayOrder 행과 예시 displayOrder 추가. Excel RESULT_REQUEST VIDEO+QUIZ 예시를 Sample의 문항 301만 쓰도록 수정. Word 생성 스크립트 기본 출력·표지를 v3.7/2026.10.12로 갱신. 가이드 2종·docs/README·루트 README·OFFLINE_WPF_BUILD·popup-frameWork/README·db/oracle/README를 현행 코드(popupSample.exe, TargetFramework·WebView2 버전, Demo 7종, 최상위 공통 옵션, allowSeek, 서식 편집)에 맞춰 갱신. 반입 스크립트의 docs 묶음에서 OLD 제외. 설계 02·05·06·07·09·12·14·18·19·23·24·25·26·30·32에 상태 정정·날짜 메모 추가(23 DB 적용, 30·32 스크립트 13·12 적용, YouTube 제거, showCloseButton 별칭 삭제 등).
- 주요 파일: docs/(README.md, POPUP_OPTION_GUIDE.md, POPUP_USER_OPTION_GUIDE.md), docs/interfaces/(POPUP_INTERFACE_SPEC.md, WPF_POPUP_ALL_SPEC.md, WPF_POPUP_MINIMAL_SPEC.md, WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx), docs/design/*, docs/reviews/POPUP_PREVIEW_WPF_PARITY.md, README.md, OFFLINE_WPF_BUILD.md, popup-frameWork/README.md, db/oracle/README.md, scripts/(export-interface-word.cjs·.ps1, export-offline-package.ps1), .gitignore.
- 검증: 삭제·이동 문서를 가리키는 링크를 저장소 전체에서 검색해 정리(남은 언급은 이관·이동 이력 표기뿐). JSON 예제 5개와 SPEC의 json 블록 파싱 정상, MINIMAL §8 예시와 examples JSON 일치. Excel은 RESULT_REQUEST 시트 XML만 직접 수정하고 다른 엔트리·셀 텍스트 변화 없음 확인. node --check(export-interface-word.cjs), PowerShell 구문 검사(export-offline-package.ps1) 통과. git diff --check 통과. Word 생성기·반입 스크립트 실행, 앱 실행 확인은 미실행. 코드 변경 없음.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-20 — Excel 인터페이스 정의서(WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx) 대조·보완

- 이유: docs/interfaces에 추가된 Excel 인터페이스 정의서를 최신 main 계약과 대조한 결과 일부 비고가 현재 동작과 다르고 최근 결과 처리 규칙이 빠져 있었음. 또 원본에 예전 배치의 병합 영역이 남아 서로 겹치거나 데이터 행을 덮고 있어(TEXT showPlainText~description 4행, 공통 backgroundOverlayOpacity·content 행, SURVEY_QUIZ 영상+퀴즈 추가 필드 표 등) Excel에서 복구 안내가 뜨거나 덮인 행이 보이지 않을 수 있었음.
- 변경: 병합 정리 — 다른 값 셀을 덮는 병합, 겹치는 병합 중 시작 셀이 빈 병합, 남은 겹침 중 작은 범위를 제거(9개 시트, 제거 40건). 셀 값·서식은 유지. 내용 보완 — TEXT 정렬·글자색(대문자 #RRGGBB, 팔레트 제한 없음)·크기(12~32px 8종)·글꼴 ID 4종, IMAGE linkUrl은 ORIGINAL 전용, RESULT_REQUEST sentAt 서버 필수 아님·answers/optionIds null 요소 금지·HIDDEN 우선순위, RESULT_RESPONSE 예시 메시지를 실제 서버 문구로 바꾸고 오류 분류 기준 표(HTTP·항목 status·code·WPF 처리, 미확정 결과 비전송) 추가, 개요 핵심 변경에 설문·퀴즈 SUBMIT 전용·항목 오류 분류·큐 삭제 기준 추가. 설계 29~33의 Excel 반영 항목과 34-43 완료 처리.
- 주요 파일: docs/interfaces/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx, docs/design/(29_*·30_*·31_*·32_*·33_*·34_*).
- 검증: 편집 전 원본 백업. 첫 시도(openpyxl 저장)에서 겹친 병합에 덮인 셀 값이 지워지는 것을 확인해 즉시 원본으로 되돌리고(해시 일치), 시트 XML을 직접 편집하는 방식으로 다시 작업. 결과 파일에서 모든 XML 파싱 정상, 병합 겹침·데이터 덮음 0건, 원본 대비 셀 값 차이가 의도한 셀(14개 셀 수정·RESULT_RESPONSE 43~51행 추가)뿐임을 확인. openpyxl로 경고 없이 열리고 다시 저장해도 값 손실 없음. Excel 자동화(COM)는 이 PC에서 등록 오류(E_NOINTERFACE)로 실행할 수 없어 Excel 화면 확인 미실행.
- 상태: 커밋에 포함. 원격 반영. 20261012 반입본에는 이 Excel 정의서가 포함되지 않음.

## 2026-10-12-19 — TODO34 결과 항목 변환 예외 상태 분리

- 이유: 2026-10-12-15에서 추가한 검증 후 변환(toCommand) 예외 처리가 모든 RuntimeException을 REJECTED/WPF_INVALID_RESULT로 응답해, 서버 코드 결함 등 원인 미확정 오류도 WPF가 영구 오류로 보고 결과를 삭제할 수 있었음(보존 정책과 충돌).
- 변경: WpfPopupController의 항목 처리를 processItems로 분리하고, validationError()로 확인한 입력 오류만 REJECTED/WPF_INVALID_RESULT, 검증 통과 후 예상하지 못한 변환 예외는 INTERNAL_ERROR/WPF_INTERNAL(상세 비노출, error 로그)로 응답. 항목별 처리·요청 순서 유지는 그대로. 계약서 11장에 변환 예외 상태 추가, popup-frameWork/README의 메모리 보관 설명을 "이미 확정된 항목의 재기록 실패·앱 종료 중 결과만"으로 좁힘, 설계 34-19 보완 기록.
- 주요 파일: zero-rule-server/web/api/.../popup/wpf/WpfPopupController.java, WpfPopupControllerTest.java, docs/interfaces/POPUP_INTERFACE_SPEC.md, popup-frameWork/README.md, docs/design/34_*.
- 검증: 변환 예외를 강제로 발생시키는 항목(Mockito)과 정상 항목·형식 오류 항목을 함께 처리해 정상은 ACCEPTED, 변환 예외는 INTERNAL_ERROR(WPF_INTERNAL, 상세 비노출), 형식 오류는 REJECTED이며 응답 순서가 요청 순서와 같음을 확인. 로컬 XE DB 연동 포함 서버 105건 통과(skip 0), :app 컴파일 통과. WPF 코드 변경 없음(INTERNAL_ERROR 보관·제한 재시도는 기존 RecoveryTests로 확인됨).
- 상태: 커밋에 포함. 원격 반영. 20261012 반입본에는 포함되지 않음(반입 후 변경).

## 2026-10-12-18 — 20261012 폐쇄망 반입본 생성

- 이유: 20261007 반입 이후의 설계 28(TEXT 서식) 후속·29~34(WPF 목록·결과 계약 정리, Footer·공통 UI 옵션 최상위, WPF 판정값 저장, 결과 재전송 정합성)·DB 스크립트 12·13·단일 EXE 빌드 옵션을 폐쇄망에 반입하기 위해 새 반입본 필요. 서버·웹·WPF가 계약을 함께 바꿨으므로 세 묶음을 모두 포함.
- 변경: main(7d3d26a 소스 기준, 변경 이력은 이 기록 포함 커밋)에서 scripts/export-offline-package.ps1(-IncludeMockSso -NoZip)로 offline-export/20261012 생성 후 기존 번호 체계(1-zero-rule-server·2-zero-rule-web·3-popup-frameWork·4-docs)로 정리. MockSso 개인 launchSettings 제외. DELETE-SINCE-20260930(20261007과 같은 목록, adf2617 이후 신규 삭제 없음), MANIFEST, 반입 안내(README-IMPORT), 소스 SHA256, TAR·통합 TGZ 및 체크섬 생성. NuGet·SDK는 20261006 반입본 사용(adf2617 이후 csproj·package.json·Gradle 의존성 변경 없음). 20261006의 6-offline-packages에는 예전 scripts/build-wpf-offline.ps1이 들어 있어 의존 묶음을 먼저 풀고 3-popup-frameWork를 덮어써야 함을 반입 안내에 명시.
- 주요 파일: offline-export/20261012/ (Git 제외), .offline-verify/package-20261012.ps1·finalize-20261012.ps1 (Git 제외), version-history/CHANGELOG.md.
- 검증: 묶음 구성 확인(서버 A88·M7, 웹 A7·M9·D1, WPF 85, 문서 82). 실행 산출물(exe·dll·pdb)·bin/obj·검증 하네스 누출 없음. 반입 WPF 소스와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·폴더형 publish와 -SingleFile publish 성공(출력 폴더에 popupSample.exe 1개, 91,631,950바이트). 서버·웹 묶음은 git diff 기준 파일 목록이며 폐쇄망 기존 소스 병합·빌드는 미실행. 구현 검증은 2026-10-12-15 기준(서버 104·행동 905·복구 146, 이후 Demo 경로 변경으로 행동 906). 폐쇄망 PC 반입·실행·배포, 폐쇄망 DB 12·13 스크립트 적용 미실행.
- 상태: 반입본 생성·검증 완료. 이 기록과 2026-10-12-15~17 항목은 같은 푸시로 원격 반영.

  재생성: 최초 생성 이후의 결과 항목 변환 예외 상태 분리(2026-10-12-19)와 Demo 창 높이 미세 조정(7dcbbaa, DemoWindow.xaml 1줄)을 반영하기 위해 main 7dcbbaa 기준으로 offline-export/20261012를 지우고 같은 절차로 다시 생성(이 보완 기록 포함 커밋의 변경 이력으로 4-docs 교체). 묶음 구성은 같음(서버 A88·M7, 웹 A7·M9·D1, WPF 85, 문서 82). 서버 묶음의 WpfPopupController에 processItems 반영, WPF 묶음의 DemoWindow.xaml이 저장소와 같음을 확인. 반입 소스와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·폴더형 publish와 -SingleFile publish 성공(popupSample.exe 1개, 91,631,950바이트). 구현 검증은 서버 105건(로컬 XE DB 연동 포함). 재생성 기록 커밋은 원격 반영. 폐쇄망 PC 반입·실행·배포, 폐쇄망 DB 12·13 적용 미실행.

  재생성(2차): 문서 정리·정합성 보완(2026-10-12-21), IMAGE linkUrl 삭제·DB 14(2026-10-12-22), 관리자 웹 WPF 정합성 보완(2026-10-12-23), 정의서 Word/PDF v3.7(2026-10-12-24)을 반영하기 위해 main 6ac5375 소스 기준으로 offline-export/20261012를 지우고 같은 절차로 다시 생성(이 보완 기록 포함 커밋의 변경 이력으로 4-docs 교체). 묶음 구성: 서버 A88·M7, 웹 A8·M8·D2, WPF 85, 문서 73(구버전 Word/PDF는 docs/interfaces/OLD 제외 규칙으로 미포함, Excel 정의서·Word/PDF v3.7 포함). DELETE-SINCE-20260930에 이번 문서 정리 삭제분 14개 추가(반입 안내에 구버전 Word/PDF는 OLD로 옮겨 보관 가능하다고 명시). 반입 안내에 DB 적용 순서 13 → (서버 교체) → 12 → 14 반영. 반입 소스와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·폴더형 publish와 -SingleFile publish 성공(popupSample.exe 1개, 91,630,926바이트). 재생성 기록 커밋은 원격 반영. 폐쇄망 PC 반입·실행·배포, 폐쇄망 DB 12·13·14 적용 미실행.

## 2026-10-12-17 — 오프라인 빌드 스크립트 단일 EXE 옵션

- 이유: 폐쇄망 빌드 스크립트(build-wpf-offline.ps1)는 폴더형 게시만 지원했고, 단일 EXE 게시는 온라인 NuGet 원본을 쓰는 README 명령으로만 안내되어 있었음. 오프라인 패키지로 실행 파일 하나만 내보낼 수 있게 함.
- 변경: scripts/build-wpf-offline.ps1에 -SingleFile 스위치 추가 — FolderProfile.pubxml과 같은 설정(PublishSingleFile·IncludeNativeLibrariesForSelfExtract·EnableCompressionInSingleFile·DebugType=None·DebugSymbols=false)에 참조 설명서(.xml) 제외(AllowedReferenceRelatedFileExtensions=.pdb)를 더해 popup-frameWork\publish\win-x64-single에 게시. 옵션 없이 실행하면 기존 폴더형 게시(publish\win-x64)와 같음. restore·publish 종료 코드 확인 추가. OFFLINE_WPF_BUILD.md에 사용법·포함 범위·WebView2 Runtime 별도 설치 필요 기록.
- 주요 파일: scripts/build-wpf-offline.ps1, OFFLINE_WPF_BUILD.md.
- 검증: -SingleFile로 스크립트를 실행해 출력 폴더에 popupSample.exe(91,631,438바이트) 1개만 생성됨을 확인. 생성된 EXE 실행·폐쇄망 PC 확인과 옵션 없는 폴더형 게시 재실행은 미실행.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-16 — Demo 샘플 절대경로 구분자 '/' 치환

- 이유: Demo 요청·응답 JSON 로그에서 로컬 미디어 절대경로가 "C:\\Users\\...\\demo-video.mp4"처럼 JSON 이스케이프로 표시되어 읽기 어려움. 슬래시 구분자 절대경로가 실제 재생에 문제없음을 확인해 Demo 샘플 경로만 텍스트 치환.
- 변경: DemoPopupDataService가 Demo 샘플 content에 넣는 imageUrl·videoUrl(DemoMediaPathService 반환값)의 '\'를 '/'로 치환. 미디어 파일 위치·추출 로직, 서버·관리자 데이터, 실제 API 경로 처리는 변경 없음.
- 주요 파일: popup-frameWork/Popup/Services/DemoPopupDataService.cs, popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: 행동 검증 CheckDemoVideoPath를 '/' 구분자·파일 존재(영상·이미지)·JSON 왕복 검증으로 갱신해 906건 통과(Demo 이미지·영상을 쓰는 기존 렌더링·재생 검증 포함). 실행 중인 popupSample이 기본 출력 파일을 잠그고 있어 임시 출력 경로로 빌드·실행. 실제 Demo 화면 재생은 개발자 확인 완료로 전달받음.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-15 — TODO34 결과 큐 2차 검토 보완(미확정 결과 선전송·answers null 요소)

- 이유: 2026-10-12-14 변경 검토에서 두 가지 확인. ① 저장 실패로 닫기를 취소해도 항목이 큐 메모리(_unsaved)에 남아 다른 Flush(폴링·다른 팝업 종료)로 먼저 전송될 수 있었고, 사용자가 '다시 보지 않기' 등을 바꿔 다시 닫으면 같은 resultId가 DUPLICATE로 처리되어 최종 결과가 반영되지 않았음. 제출 저장 실패 경로도 같은 문제. ② 결과 요청 answers가 List<@Valid Answer>라 [null] 요소가 검증을 통과한 뒤 변환(Answer::toAnswer)에서 NullPointerException이 나, 같은 요청의 정상 항목까지 처리되지 않을 수 있었음. 또 계약서의 "HTTP 400은 envelope 오류에만" 설명은 JSON 역직렬화 오류(잘못된 날짜·숫자 자료형)가 여전히 전체 400인 구현과 맞지 않았음.
- 변경(WPF): PopupResultQueue.Enqueue는 디스크 저장에 실패하면 항목을 어디에도 남기지 않고 예외를 던짐(미확정 결과 비전송). 창은 상태를 유지하다 다음 닫기·제출 때 결과를 다시 만들어 같은 resultId로 저장. 앱 종료 중에만 RetainForExit(PopupOptions.RetainResultForExit)로 메모리에 남겨 종료 직전 전송을 시도(종료 후 유실 가능). 이미 파일에 있던 확정 항목의 재기록 실패만 메모리에 보관.
- 변경(서버): WpfResultRequest의 answers를 List<@NotNull @Valid Answer>, optionIds를 List<@NotNull Long>로 바꿔 null 요소를 항목 검증 오류로 처리. 컨트롤러는 검증 후 변환(toCommand)에서 예외가 나도 그 항목만 REJECTED(WPF_INVALID_RESULT)로 돌리고 로그를 남김.
- 문서: 계약서 11장 — "요청 외곽 구조 및 JSON 역직렬화 오류는 HTTP 400, 역직렬화 후 항목 검증 오류는 항목별 REJECTED"로 정정, 미확정 결과 비전송 규칙 추가. popup-frameWork/README 결과 큐, 설계 34-19·23 보완 기록.
- Demo videoUrl 확인: Demo 요청·응답 JSON 로그의 "C:\\Users\\Administrator\\AppData\\Local\\Popup\\DemoMedia\\<해시>\\demo-video.mp4"는 JSON 문자열 이스케이프(\\ = \)로 정상. 실제 값은 단일 백슬래시 로컬 경로이며 파일이 존재(9,403,080바이트)하고 JSON 왕복 시 같은 값으로 복원됨을 행동 검증으로 확인(CheckDemoVideoPath). 코드 변경 없음.
- 주요 파일: popup-frameWork/Popup/(Services/PopupResultQueue.cs, Managers/PopupManager.cs, Models/PopupOptions.cs, MainWindow.xaml.cs, DemoWindow.xaml.cs, README.md), zero-rule-server/web/api/.../payload/popup/wpf/WpfResultRequest.java, zero-rule-server/web/api/.../popup/wpf/WpfPopupController.java, WpfPopupControllerTest.java, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/34_*, popup-frameWork/Popup.BehaviorTests·Popup.RecoveryTests/(로컬 전용).
- 검증: 서버 컨트롤러 혼합 요청 테스트에 answers:[null]·optionIds:[null] 항목 추가(정상 항목 처리, 해당 항목만 REJECTED), 로컬 XE DB 연동 포함 서버 104건 통과(skip 0), :app 컴파일 통과. RecoveryTests: 저장 실패 결과 미전송, RetainForExit 항목만 메모리 전송, 손상 파일 사용 불가 시 실패 결과 미전송·종료 보관분 전송으로 갱신해 146건 통과. BehaviorTests: 닫기 저장 실패 후 '다시 보지 않기'를 바꿔 다시 닫으면 최종 상태(HIDDEN)로 1건 저장, Demo videoUrl 경로 검증 추가해 905건 통과. 실행 중인 popupSample(PID 35976)·Visual Studio가 Popup/bin 출력 파일을 잠그고 있어 WPF 테스트는 임시 출력 경로(-p:OutDir)로 빌드·실행(컴파일 경고·오류 없음 확인). 실제 디스크 장애·앱 종료 중 저장 실패는 미확인.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-14 — TODO34 결과 큐 검토 지적 보완(닫기 저장 실패·손상 파일 보존 실패·400 차단)

- 이유: 2026-10-12-10 구현 검토에서 세 가지 결함 확인. ① 일반 닫기 경로가 디스크 저장 실패를 로그로만 처리하고 창을 닫아, 전송도 실패한 채 프로그램이 종료되면 결과가 유실될 수 있었음(34-23 "영속 저장 후 닫기" 미충족 — 10번 항목의 완료 판정 정정). ② 손상 큐 파일을 .corrupt로 옮기지 못해도 빈 목록으로 진행해 이후 저장에서 원본이 삭제·덮어써질 수 있었음. ③ 서버가 항목 형식까지 @Valid로 검사해 한 항목의 형식 오류가 요청 전체 400이 되고, WPF는 4xx를 보관 후 같은 50건을 반복 전송해 뒤의 정상 결과까지 계속 대기할 수 있었음(결과 요청 javadoc의 "항목 형식 오류가 요청 전체를 400으로 만들지 않는다"는 설명과도 불일치).
- 변경(WPF): 일반 결과 저장 실패 시 안내('저장하지 못했어요') 후 닫기를 취소하고, 다시 닫으면 같은 resultId로 재시도(TryEnqueueBeforeClose). 앱 종료(App.IsExiting·Dispatcher 종료) 중에는 닫기를 막지 않으며 이때 메모리 보관분은 유실될 수 있음. 손상 파일 이동에 실패하면 IOException으로 중단해 원본을 덮어쓰지 않고, Enqueue는 저장 실패를 알리며(항목은 메모리 보관) Flush는 파일을 건드리지 않고 메모리 보관분만 전송·종결. HTTP 400이면 batch를 반으로 나눠 재전송해 원인 항목을 좁히고, 단독으로도 400인 항목은 이번 실행에서만 제외(파일 보관, 다음 실행 재시도).
- 변경(서버): 결과 요청은 envelope(clientRequestId·results 1~50개)만 @Valid로 400 처리하고, 항목 형식(Bean Validation 제약·resultType ENUM·score 유한값)은 Item.validationError()로 항목마다 검사해 실패 항목만 REJECTED(WPF_INVALID_RESULT)로 응답, 나머지는 처리하며 응답 순서는 요청 순서 유지. resultType은 문자열로 받아 대소문자 무시로 변환(알 수 없는 값은 항목 REJECTED).
- 문서: 계약서 11장 상황표(400 분리 처리, 항목 형식 오류 REJECTED), popup-frameWork/README 결과 큐, 설계 34-19·23·24 보완 기록.
- 주요 파일: popup-frameWork/Popup/(Services/PopupResultQueue.cs, Managers/PopupManager.cs, App.xaml.cs, README.md), zero-rule-server/web/api/.../payload/popup/wpf/WpfResultRequest.java, zero-rule-server/web/api/.../popup/wpf/WpfPopupController.java, WpfPopupControllerTest.java, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/34_*, popup-frameWork/Popup.BehaviorTests·Popup.RecoveryTests/(로컬 전용).
- 검증: 서버 컨트롤러 테스트에 정상 2건·형식 오류 4건(알 수 없는 resultType·hideDays 0·video 형식·빈 resultId) 혼합 요청이 200으로 정상 항목만 처리되고 오류 항목만 REJECTED되는지 추가, 로컬 XE DB 연동 포함 서버 104건 통과(skip 0), :app 컴파일 통과. RecoveryTests에 400 원인 항목 격리·같은 실행 미재전송·이후 결과 비차단·다음 실행 재시도, 손상 파일 이동 불가 시 Enqueue 실패 통지·메모리분 전송·원본 미변경 검증을 추가해 145건 통과. BehaviorTests에 닫기 중 디스크 저장 실패 시 안내·창 유지, 재시도 시 같은 resultId 1건 저장 검증을 추가해 902건 통과. WPF 앱 빌드 경고·오류 0. 실제 디스크 장애·앱 종료 중 저장 실패는 미확인.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-13 — TODO34-03 결과 응답 미사용 필드 제거

- 이유: 34-03 결정. 결과 응답의 ROOT receivedAt과 popupStatus·completed·completedAt·responseId는 WPF가 읽지 않고 서버·WPF 로그에도 쓰이지 않음을 확인(서버 요청 로그는 컨트롤러의 자체 수신 시각과 상태별 건수만 기록, WPF 큐 로그는 popupId·resultType·code·message만 사용)해 제거. popupId·resultType은 거절·미종결 로그 진단용으로 유지.
- 변경(서버): WpfResultItemResponse를 resultId·popupId·resultType·status·code·message만 남기고 Builder 제거(accepted/duplicate/rejected/failed 팩토리), WpfResultResponse에서 receivedAt 제거. WpfResultProcessor의 응답 조립용 상태 조회(selectStatus) 4곳 제거로 결과 항목당 조회 1회 감소(완료·숨김·시청·응답 저장은 그대로). 요청 로그 응답 요약을 상태별 실제 건수(accepted·duplicate·rejected·retryable_error·internal_error)로 바꾸고 success를 "모두 ACCEPTED·DUPLICATE"로 판정 — 2026-10-12-10 변경 후 일시·미확정 오류가 duplicate로 집계되던 문제 수정.
- 변경(WPF): WpfResultResponseDto.ReceivedAt, WpfResultItemResponseDto.PopupStatus·Completed·CompletedAt·ResponseId 삭제. Demo 게이트웨이 응답 설정 제거(완료·숨김 상태 관리는 유지).
- 문서: 계약서 11장 응답 예시·필드표·제거 필드 안내, 결과 응답 예제 JSON, 설계 34 §3.4 대조표·34-03 갱신.
- 주요 파일: zero-rule-server/domain/.../popup/wpf/(WpfResultItemResponse.java, WpfResultResponse.java, WpfUserPopupStatus.java), zero-rule-server/service/core/.../popup/wpf/(WpfResultProcessor.java, WpfPopupService.java), zero-rule-server/web/api/.../popup/wpf/WpfPopupController.java, 서버 테스트(WpfResultProcessorTest·WpfPopupServiceTest·WpfPopupDatabaseTest·WpfPopupControllerTest), popup-frameWork/Popup/(Dtos/WpfResultDtos.cs, Services/DemoPopupGateway.cs), api/examples/wpf-results-response.json, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/34_*, popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: 응답 필드 부재(서버 record·HTTP JSON·C# DTO) 검증 확대, DB 연동 테스트의 완료·숨김 확인을 응답 필드 대신 USER_POPUP_STATUS 조회로 변경, 요청 로그 요약 문자열 검증 추가. 로컬 XE DB 연동 포함 서버 103건 통과(skip 0), :app 컴파일 통과. WPF 행동 검증 900건(Demo 완료 확인을 다음 목록 제외 여부로 변경), 재전송 큐 137건 통과.
- 상태: 커밋에 포함. 원격 반영.

## 2026-10-12-12 — TODO34-39·41 모달 안내 흐름 자동 검증

- 이유: 완료 전 닫기 금지 VIDEO의 Footer 동작 우회 여부(34-39)와 QUIZ 미통과 후 재제출 흐름(34-41)은 Win32 MessageBox·PopupAlert 모달이 테스트 실행을 멈춰 실제 화면 확인 대상으로 남아 있었음.
- 변경: 로컬 전용 행동 검증에 같은 UI 스레드의 보이는 최상위 창을 제목으로 찾아 WM_CLOSE로 닫고 뜬 안내창을 기록하는 도우미를 추가하고 CheckModalFlows34 작성. VIDEO(완료 비율 0.8, 완료 전 닫기 금지)에서 CLOSE·LINK_AND_CLOSE 각각 Footer 클릭 시 '필수 영상 시청' 안내만 뜨고 창이 유지되며 바로가기가 실행되지 않음(차단이 뚫리면 잘못된 URL 안내가 떠 구분)을 확인. QUIZ는 PopupManager 경로로 오답 제출 → '다시 도전해 주세요'·창 유지·결과 미저장, 정답으로 고쳐 재제출 → '평가를 통과했어요'·창 닫힘·통과 SUBMITTED 1건(100점) 저장을 확인. 실제 창을 띄우므로 키보드 포커스에 민감한 기존 검증 뒤(마지막)에 실행. 제품 코드 변경 없음. 설계 34-39·41 체크.
- 주요 파일: popup-frameWork/Popup.BehaviorTests/Program.cs(로컬 전용, Git 제외), docs/design/34_*.
- 검증: 행동 검증 895건 통과(2회 연속 실행). 첫 배치에서는 새 검증을 앞쪽에 두어 뒤의 'Space 키 라디오 선택' 검증이 포커스 영향으로 실패했고, 실행 순서를 마지막으로 옮겨 해결.
- 상태: 문서 커밋에 포함(검증 프로젝트는 Git 제외). 원격 반영. 34-46(유형별 실제 화면 육안 확인) 미실행.

## 2026-10-12-11 — TODO34 공통 옵션 기본값·빈 값 정책 및 문서 정합성

- 이유: 34-31·32(false/0을 누락으로 취급하지 않음, null·빈 문자열·미지원 enum 처리의 서버·WPF·문서 일치)와 34-42(설계 29~33의 상충 문구 정리) 반영. 서버는 응답 조립에서 빈 문자열을 기본값으로 처리하면서 등록 검증에서는 Footer 동작·위치·폰트의 빈 문자열을 거부해 정책이 어긋나 있었음.
- 변경: PopupFooterAction.explicitValue 추가, 등록 검증(Footer 동작·Overlay·위치·폰트 크기)에서 null·빈 문자열을 생략(유형별 기본값)으로 처리. 미지원 값·유형에 맞지 않는 Action 거부는 유지. 계약서 §6.4에 빈 값·false/0·non-nullable 정책 명시. 설계 30·31 §8(단계별 호환)과 33 §5(응답 유지 목록)에 설계 34로 대체되었음을 안내하고, 설계 34 체크리스트를 구현·검증 결과로 갱신(41개 완료, 34-03·39·41·43·46·47 미완료 사유 기록).
- 주요 파일: zero-rule-server/domain/.../popup/PopupFooterAction.java, zero-rule-server/service/core/.../popup/PopupService.java, PopupActionOptionsTest.java, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/(30_*, 31_*, 33_*, 34_*), popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: 서버 빈 값·false/0 테스트 추가, 로컬 XE DB 연동 포함 :service:core popup·:web:api popup 103건 통과(skip 0), :app 컴파일 통과. WPF 행동 검증에 false/0 유지·빈/null enum 기본값 검증을 추가해 890건 통과. 최소 정의서는 기본값 기술이 그대로 맞아 변경 없음.
- 상태: 커밋에 포함. 원격 반영. 미완료: 34-03(응답 삭제 후보 5개 필드 확정), 34-39·41·46(실제 Windows 화면 확인), 34-43(Excel 정의서 저장소에 없음).

## 2026-10-12-10 — TODO34 RESULT 처리 상태별 큐 삭제·재전송 정합성

- 이유: 서버가 원인 미확정 오류까지 REJECTED/WPF_INTERNAL로 돌려주고 WPF 큐는 응답에 resultId만 있으면 상태와 무관하게 삭제해, 일시 장애로 저장 실패한 결과가 재시도 없이 소실될 수 있었음(34-19~24). 삭제 기준을 "서버 응답 수신"이 아니라 "항목 처리 종결"로 확정한 최종안 반영. 요청 데이터와 목록 조회 방식은 변경하지 않음.
- 변경(서버): WpfResultItemResponse.Status에 RETRYABLE_ERROR·INTERNAL_ERROR 추가, failed() 팩토리 추가. WpfPopupService.processResults는 IllegalArgumentException만 REJECTED로, 예외 형식(원인 체인 포함: TransientDataAccessException·RecoverableDataAccessException·DataAccessResourceFailureException·CannotCreateTransactionException·TransactionTimedOutException·SQLTransientException·SQLRecoverableException)으로 확인된 일시 장애는 RETRYABLE_ERROR(WPF_RETRYABLE), 그 밖은 INTERNAL_ERROR(WPF_INTERNAL, 상세 비노출)로 응답. 메시지 문자열로 판단하지 않음. 항목 처리와 영수증은 기존 REQUIRES_NEW 트랜잭션이라 실패 항목은 롤백 후 응답(확인).
- 변경(WPF): PopupResultQueue를 이번 batch의 resultId이면서 ACCEPTED·DUPLICATE·REJECTED인 항목만 제거하도록 변경. RETRYABLE_ERROR·알 수 없는 상태·응답 누락·다른 batch 응답은 보관, INTERNAL_ERROR는 실행당 3회(임시값)까지만 재시도하고 소진해도 삭제하지 않음(다음 실행에서 재시도). 파일 잠금과 전송 잠금을 분리해 전송 중에도 저장이 즉시 끝나고, 전송 후 최신 파일을 다시 읽어 종결 항목만 제거(전송 중 저장 항목 보존). 임시 파일 기록 후 교체, 손상 파일은 pending-results.corrupt-시각.json으로 보존, 디스크 저장 실패 항목은 실행 중 메모리에 보관했다가 재기록·전송. 일반 결과(CLOSED/HIDDEN/VIDEO_WATCHED)를 Closed 이후 비동기 저장에서 Closing(취소되지 않은 경우) 동기 저장으로 옮겨 제출 경로와 순서 통일(PopupOptions.EnqueueResultAsync → EnqueueResult, 제출 경로 동기화). 재시도 간격·최대 횟수·재개 시점은 기존 전송 시점을 유지하고 별도 확정 대상으로 남김.
- 문서: 계약서 3.7(status 5종, 상황별 HTTP·status·WPF 처리 표, 서버·WPF 기준, 백엔드 체크리스트), 전체 정의서 결과 행, popup-frameWork/README 결과 큐 흐름, 설계 34-19~24 갱신. 최소 정의서에는 결과 큐 기술이 없어 변경 없음.
- 주요 파일: zero-rule-server/domain/.../popup/wpf/WpfResultItemResponse.java, zero-rule-server/service/core/.../popup/wpf/WpfPopupService.java, 서버 테스트(WpfPopupServiceTest·WpfPopupDatabaseTest), popup-frameWork/Popup/(Services/PopupResultQueue.cs, Managers/PopupManager.cs, Models/PopupOptions.cs, MainWindow.xaml.cs, DemoWindow.xaml.cs, README.md), docs/interfaces/(POPUP_INTERFACE_SPEC.md, WPF_POPUP_ALL_SPEC.md), docs/design/34_*, popup-frameWork/Popup.BehaviorTests·Popup.RecoveryTests/(로컬 전용).
- 검증: 서버 분류 테스트(데드락·연결 불가·원인 체인 SQLRecoverableException → RETRYABLE_ERROR, 무결성 위반·메시지에 timeout/deadlock이 있는 IllegalStateException → INTERNAL_ERROR) 추가, DB 연동 테스트에 DUPLICATE 재전송 시 표시 횟수·영수증 미증가 검증 추가. 로컬 XE 대상 DB 연동 포함 :service:core popup·:web:api popup 102건 통과(skip 0), :app 컴파일 통과. RecoveryTests에 상태별 종결·보관, 다른 batch 응답 무시, INTERNAL_ERROR 실행당 3회·미삭제·다음 실행 재전송, RETRYABLE_ERROR 매번 재전송, 요청 전체 실패 보관, 전송 중 저장 보존, 손상 파일 보존·임시 파일 미잔존, 디스크 저장 실패 시 메모리 보관 후 전송 검증을 추가해 137건 통과. BehaviorTests에 CLOSED·HIDDEN이 Closed 이전에 한 번만 저장되는지 검증을 추가해 888건 통과. WPF 앱 빌드 경고·오류 0. 실제 서버 장애 상황(DB 중단)과 Windows 화면·프로세스 강제 종료 확인은 미실행.
- 상태: 커밋에 포함. 원격 반영. 재시도 간격·최대 횟수·재개 시점 정책 미확정.

## 2026-10-12-09 — TODO34 RESULT 응답 필드 추가 정리 및 대조표

- 이유: TODO34 §3.1 확정 사항 중 미반영이던 응답 hiddenUntil·watchedRatio·requiredRatio 제거와, 나머지 RESULT 필드의 사용처·필요성 기록(34-01~06), 체류 시간·문항별 점수 의미 문서화(34-09·16) 필요.
- 변경: Java WpfResultItemResponse에서 hiddenUntil·watchedRatio·requiredRatio와 Builder.video 제거(status()의 hiddenUntil 복사 제거), WpfResultProcessor의 영상 비율 응답 조립 제거(saveVideoProgress·hidePopup 내부 처리 유지). C# WpfResultItemResponseDto에서 HiddenUntil·WatchedRatio·RequiredRatio 삭제, Demo 게이트웨이 응답 설정 제거(Demo 숨김 상태는 유지). 결과 응답 예제 JSON·계약서 11장 갱신. TODO34 §3.4에 요청·응답 필드 대조표(WPF 생성·서버 사용·상태) 추가: receivedAt·popupStatus·completed·completedAt·responseId는 WPF 미사용으로 삭제 후보 표시(확정 대기), popupId·resultType은 거절 로그용으로 유지 권장, sentAt은 서버 미사용 기록. resultId(결과 멱등 키)와 responseId(서버 응답 레코드 ID) 구분 명시. closedAt - displayedAt을 화면 체류·처리 시간으로 정정(계약서·WpfResultCommand·설계 32), 서버가 USER_POPUP_STATUS에 사용자·팝업 단위 최신 시각만 보존함을 기록. 문항별 점수·정오답은 진단값이고 최종 점수·통과·완료는 WPF 값 기준임을 계약서 10.6에 명시. 실제 pending-results.json 없음 확인(34-10).
- 주요 파일: zero-rule-server/domain/.../popup/wpf/(WpfResultItemResponse.java, WpfResultCommand.java), zero-rule-server/service/core/.../popup/wpf/WpfResultProcessor.java, 서버 테스트(WpfResultProcessorTest·WpfPopupDatabaseTest), popup-frameWork/Popup/Dtos/WpfResultDtos.cs, popup-frameWork/Popup/Services/DemoPopupGateway.cs, api/examples/wpf-results-response.json, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/(32_*, 34_*), popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: 확정 삭제 5개 필드 부재 테스트(서버 record·C# DTO) 추가. :service:core popup·:web:api popup 101건 통과, 로컬 XE 대상 DB 연동 테스트 2건(PopupQuestionDatabaseTest·WpfPopupDatabaseTest) 별도 실행 통과, :app 컴파일 통과. WPF 행동 검증 884건 통과. 34-35 변경도 같은 실행에서 확인. 실제 서버 HTTP·Windows 화면 미확인. Excel 정의서 미반영(저장소에 없음).
- 상태: 커밋에 포함. 원격 반영. 34-03(삭제 후보 5개 필드 확정) 결정 대기.

## 2026-10-12-08 — TODO34-35 설문·퀴즈 Footer 동작 명시값 검증

- 이유: TODO34 §6.3(SURVEY/QUIZ는 SUBMIT만 허용, 생략과 잘못된 명시값 구분)이 TODO30의 정규화 수용 정책보다 우선. 기존 저장 데이터는 13번 스크립트로 로컬·원격 개발 DB 모두 정규형이라 거부로 바꿔도 재저장 실패 대상이 없음.
- 변경: PopupService.validateActionOptions가 SURVEY/QUIZ(동영상+퀴즈 포함)에 CLOSE·LINK_AND_CLOSE를 명시하면 거부. 생략·SUBMIT은 허용하고 저장 시 키를 남기지 않는 정규형은 유지. 관리자 웹은 설문·퀴즈 저장 시 두 키를 보내지 않으므로 변경 없음. WPF의 방어적 SUBMIT 처리 유지. 계약서 §6.3 footerAction 설명, 설계 30-17·34-35 갱신.
- 주요 파일: zero-rule-server/service/core/.../popup/PopupService.java, PopupActionOptionsTest.java, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/(30_*, 34_*).
- 검증: PopupActionOptionsTest(SURVEY/QUIZ × 생략·SUBMIT 허용, CLOSE·LINK_AND_CLOSE 거부, 저장 키 미보존) 통과. 전체 popup 테스트는 아래 34 후속 항목과 함께 실행.
- 상태: TODO34-35 커밋에 포함. 원격 반영.

## 2026-10-12-07 — TODO32·30 DB 스크립트 로컬 XE·원격 개발 DB 적용

- 이유: TODO34-35(설문·퀴즈의 잘못된 Footer 동작 명시값 거부) 반영 전에 기존 저장 데이터를 정규형으로 맞추고, 설계 32의 미사용 컬럼을 정리할 필요.
- 변경: 로컬 XE(POPUP 스키마)에 13_normalize_footer_action_oracle.sql(정리 대상 0행, 잔여 0)과 12_drop_response_started_at_oracle.sql(값이 있던 행 0, RESPONSE_STARTED_AT 삭제, 잔여 컬럼 0)을 실행. 실행 전 TNS 리스너가 중지되어 있어 로컬 서비스를 시작. 13번 정규식을 예시 문자열로 확인한 결과 값에 이스케이프된 따옴표가 있는 쌍이 맨 앞에 오면 지워지지 않는 제한(07과 동일)을 db/oracle/README에 기록.
- 주요 파일: db/oracle/README.md.
- 검증: 실행 전 조회(샘플 4행에 Footer 키 없음, RESPONSE_STARTED_AT 값 0행)와 스크립트 결과 확인. 실행 후 실DB 테스트 PopupQuestionDatabaseTest·WpfPopupDatabaseTest(롤백 전용)를 로컬 XE로 실행해 통과(기존에는 skip이던 테스트로, 컬럼 삭제 후 MERGE·WPF 점수 저장·결과 처리 경로 확인).
- 원격 개발 DB(zero-rule 스키마): 실행 전 조회로 콘텐츠 4행 중 Footer 키 보유 0행, RESPONSE_STARTED_AT 값 0행(POPUP_RESPONSE 0행) 확인. 12번 실행 — 컬럼 삭제 OK, 잔여 컬럼 0. 13번 실행 — 정리 대상 0행, 갱신 0행, 잔여 0. 원격에서 이전 버전 서버가 동작 중이면 응답 저장이 실패하므로 원격 서버는 설계 32 이후 코드로 실행해야 함.
- 상태: 로컬 XE·원격 개발 DB 적용 완료. 원격 대상 실DB 테스트는 미실행. 문서 커밋에 포함. 원격 반영.

## 2026-10-12-06 — TODO34 RESULT 계약 및 공통 옵션 정합성 보완 계획

- 이유: TODO 29~33 검토에서 RESULT 응답 추가 삭제 합의 누락, WPF 판정과 서버 저장 책임 불일치, 결과 실패 처리 및 공통 옵션 계약 보완 필요 확인.
- 변경: TODO34에 응답 5개 필드 제거, 요청 responseStartedAt 제거 및 score/passed 유지·서버 저장, 나머지 RESULT 항목 사용처 점검, 일시 실패 재전송, Footer 유형별 제약 및 공통 옵션 최상위 전환을 정리. 프로토타입 기준으로 구버전 호환·단계별 전환을 제외하고 다음 팝업 조회 요건은 보류로 명시. TODO 29~33과 충돌하는 경우 TODO34를 우선하는 기준 추가.
- 주요 파일: docs/design/34_RESULT_계약_및_공통옵션_정합성_보완_TODO.md, version-history/CHANGELOG.md.
- 검증: 기준 main de3a608의 TODO 29~33 및 앞선 소스 정적 검토 결과와 확정 범위 대조. 신규 TODO 번호 중복 없음 확인. 문서 변경만 수행하여 빌드·Windows 실행·DB 연동 테스트는 미실행.
- 상태: 계획 문서 추가 커밋에 포함. 기능 구현 및 구현 TODO 체크는 미완료. 다음 팝업 조회 방식은 요건 판단 단계로 보류.

## 2026-10-12-05 — TODO31 PopupWindow 공통 UI 옵션 최상위 계약 정리

- 이유: 설계 31 반영. Overlay·위치·Header/본문/Footer 글자 크기는 콘텐츠가 아니라 PopupWindow 전체 정책이므로 WPF 응답에서 popups[] 최상위로 분리해 content에는 유형별 콘텐츠·전용 옵션만 남김. 운영 배포 버전이 없어 content fallback 없이 즉시 전환.
- 정합성 확인: 설계 31의 현재 상태 기술(PopupFactory content lookup, opacity 0~1 보정, 위치 미지원 값 CENTER, PopupWindow 10~40 보정)은 코드와 일치. 서버는 폰트 크기만 저장 검증하고 Overlay·위치 값은 검증하지 않고 있었음.
- 변경(서버): domain에 PopupWindowOptions(6개 키·기본값·읽기 규칙) 추가. WpfPopupItem에 최상위 useBackgroundOverlay·backgroundOverlayOpacity(0~1 보정)·popupPosition(9개 값, 그 밖 CENTER)·header/body/footerFontSize(설정 시만)를 추가하고 content에서 6개 키 제거. 관리자 저장 검증에 validateWindowOptions(Overlay boolean, opacity 0~1 숫자, 위치 9개 값) 추가. opacity 범위는 서버 저장 검증 + WPF 보정 유지로 확정(31-10). 관리자 API·DB 저장 위치(CONTENT_OPTIONS)와 관리자 웹은 변경 없음(웹 입력 값 형식이 새 검증과 맞는 것 확인).
- 변경(WPF): PopupResponseDto에 UseBackgroundOverlay(true)·BackgroundOverlayOpacity(0.45)·PopupPosition("CENTER")·Header/Body/FooterFontSize 추가. PopupFactory의 content lookup(GetContentDouble·GetContentNullableDouble·GetPopupPosition) 삭제, 최상위 값 사용(opacity 0~1 보정, ConvertPopupPosition). Demo 옵션 창의 위치·Overlay·글자 크기 필드를 최상위로 이동.
- 문서: 인터페이스 계약 3.7(§6.3 최상위 필드 추가, §7을 PopupWindow 공통 옵션 안내로 교체, §8 유형별 content 예시에서 공통 옵션 제거, §15 예시에 최상위 값), 전체/최소 정의서, 예제 JSON(api/examples·docs/interfaces/examples/WPF-01-popup-types.json), 설계 31 체크리스트 갱신. zero-rule-web/POPUP_PREVIEW_WPF_PARITY.md는 관리자 content 기준 문서라 유지.
- 주요 파일: zero-rule-server/domain/.../popup/(PopupWindowOptions.java, wpf/WpfPopupItem.java), zero-rule-server/service/core/.../popup/PopupService.java, 서버 테스트(PopupActionOptionsTest·WpfPopupServiceTest·WpfPopupControllerTest), popup-frameWork/Popup/(Dtos/PopupResponseDto.cs, Factories/PopupFactory.cs, Models/PopupOptions.cs, DemoOptionsWindow.Fields.cs), api/examples/wpf-popups-response.json, docs/interfaces/, docs/design/31_PopupWindow_공통_UI_옵션_최상위_계약_TODO.md, popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: 저장 검증 테스트와 최상위 승격·기본값·보정 HTTP 테스트를 추가해 :service:core popup·:web:api popup 101건 통과(DB 연동 2건 기존대로 skip), :app 컴파일 통과. WPF 앱 빌드 경고·오류 0, 행동 검증에 content 키 미사용·최상위 값 반영·opacity 보정·위치 9개 값/미지원 값·생략 기본값 검증을 추가하고 Demo 글자 크기 편집 검증을 최상위 필드로 옮겨 880건 통과, 재전송 큐 122건 통과. Overlay·위치·폰트 실제 WPF 화면 수동 검증(31-23)과 실제 서버 HTTP 확인 미실행. Excel 정의서 미반영(저장소에 없음).
- 상태: TODO31 커밋에 포함. 원격 반영.

## 2026-10-12-04 — TODO30 Footer Action 최상위 계약 및 3모드 정리

- 이유: 설계 30 반영. Footer는 콘텐츠 속성이 아니라 PopupWindow 공통 영역의 동작이므로 WPF 응답에서 showFooter·showFooterButton과 같은 레벨(popups[] 최상위)로 정리하고 동작을 3값으로 명시. 운영 배포 버전이 없어 구버전 호환 단계(content 중복 전송·fallback) 없이 코드와 저장 데이터를 정규화.
- 정합성 확인: 기존 코드는 SURVEY/QUIZ/VIDEO+QUIZ에 LINK_AND_CLOSE를 설정하면 '제출 후 링크 열기'로 동작(PopupWindow.TryOpenSubmissionLink, docs/FOOTER_LINK_VIDEO_QUIZ.md)해 설계 30의 SUBMIT 고정 정책과 충돌. 3모드 정의(CLOSE '닫기' / LINK_AND_CLOSE '바로가기' / SUBMIT '제출')에 맞춰 제출 후 링크 경로를 제거. 관리자 미리보기는 이미 설문·퀴즈를 제출로만 처리해 변경 없음.
- 변경(서버): domain에 PopupFooterAction(3값, 유형별 실제 동작·저장 정규형) 추가. WpfPopupItem에 최상위 footerAction·footerLinkUrl(LINK_AND_CLOSE일 때만)을 추가하고 content에서 두 키 제거. SURVEY/QUIZ는 저장 값과 무관하게 SUBMIT. 관리자 저장 검증은 미지원 값과 일반 유형의 SUBMIT을 거부하고(LINK_AND_CLOSE URL 검증 유지), 저장 시 PopupService.storedOptions로 정규화(SURVEY/QUIZ는 두 키 미저장, 일반 유형은 LINK_AND_CLOSE일 때만 저장). 기존 행 정리용 db/oracle/13_normalize_footer_action_oracle.sql(07과 같은 정규식 방식, 멱등) 추가. 관리자 API·DB 저장 위치(CONTENT_OPTIONS)는 유지.
- 변경(WPF): PopupResponseDto.FooterAction("CLOSE")·FooterLinkUrl 추가, PopupFooterAction enum(Close/LinkAndClose/Submit)과 PopupOptions.FooterAction 추가(OpenFooterLinkAndClose는 파생 속성). PopupFactory는 content lookup을 제거하고 ConvertFooterAction으로 유형별 정규화(SURVEY/QUIZ Submit, 일반 유형은 LINK_AND_CLOSE만 바로가기·그 밖은 Close). PopupWindow.TryOpenSubmissionLink와 PopupManager 호출 삭제. Demo 샘플(DEMO-FOOTER-LINK)·옵션 창의 Footer 동작을 최상위로 옮기고 설문·퀴즈는 '제출 고정' 표시.
- 변경(관리자 웹): 설문·퀴즈는 푸터 버튼 동작을 '제출' 고정(비활성)으로 표시하고 저장 시 두 키를 보내지 않음. 일반 유형도 바로가기일 때만 동작·URL을 저장(서버 정규형과 동일).
- 문서: 인터페이스 계약 3.7(§6.3 최상위 필드 추가, §7 content 공통 필드에서 제거, 동영상+퀴즈 예시·설명, §15 예시에 footerAction), 전체/최소 정의서, 예제 JSON(api/examples·docs/interfaces/examples), FOOTER_LINK_VIDEO_QUIZ·옵션 가이드·사용자 옵션 가이드, db/oracle/README, 설계 30 체크리스트 갱신.
- 주요 파일: zero-rule-server/domain/.../popup/(PopupFooterAction.java, wpf/WpfPopupItem.java), zero-rule-server/service/core/.../popup/PopupService.java, 서버 테스트(PopupActionOptionsTest·WpfPopupControllerTest), db/oracle/(13_normalize_footer_action_oracle.sql, README.md), popup-frameWork/Popup/(Dtos/PopupResponseDto.cs, Models/PopupOptions.cs, Factories/PopupFactory.cs, Views/Windows/PopupWindow.xaml.cs, Managers/PopupManager.cs, Services/DemoPopupDataService.cs, DemoOptionsWindow(.Fields).cs), zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, docs/interfaces/, docs/(FOOTER_LINK_VIDEO_QUIZ.md, POPUP_OPTION_GUIDE.md, POPUP_USER_OPTION_GUIDE.md), api/examples/wpf-popups-response.json, docs/design/30_Footer_Action_최상위_계약_TODO.md, popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: 서버 유형별 정책·저장 정규형 테스트와 최상위 승격 HTTP 테스트를 추가해 :service:core popup·:web:api popup 99건 통과(DB 연동 2건 기존대로 skip), :app 컴파일 통과. WPF 앱 빌드 경고·오류 0, 행동 검증에 동작 변환·content 키 미사용·SURVEY/QUIZ/VIDEO+QUIZ 제출 고정·제출 후 링크 경로 삭제·Demo 설문 편집 SUBMIT 고정 검증을 추가해 873건 통과, 재전송 큐 122건 통과. 관리자 웹 tsc --noEmit 통과. 13번 SQL(로컬·원격 개발 DB), 실제 Windows 화면·브라우저 실행, 관리자 화면 수동 확인 미실행. Excel 정의서 미반영(저장소에 없음).
- 상태: TODO30 커밋에 포함. 원격 반영.

## 2026-10-12-03 — TODO33 결과 응답 totalScore/passed 제거 및 WPF 판정값 저장

- 이유: 설계 33 반영. QUIZ 채점·통과 판정 책임이 WPF에 있으므로 결과 응답에서 같은 의미의 totalScore/passed를 제거. 정합성 확인 중 설계 33 §2(서버는 WPF 판정 결과를 저장)와 달리 서버가 자체 채점값을 저장하고 WPF 값은 비교 로그에만 쓰는 것을 확인해 WPF 값 저장으로 일치시킴.
- 변경: 서버 WpfResultItemResponse에서 totalScore·passed와 Builder.score 제거, WpfResultProcessor의 QUIZ 점수 응답 조립·유형 재조회(popupTypeOf)·불일치 로그 제거. PopupService.submitResponse가 clientScore/clientPassed를 받아 QUIZ는 두 값을 필수로 검증(누락·음수·비정상 수는 IllegalArgumentException → REJECTED WPF_INVALID_RESULT)하고 POPUP_RESPONSE.TOTAL_SCORE·PASSED_YN과 완료 판정(markPopupCompleted)에 그대로 사용. 서버 계산값은 문항별 상세(POPUP_RESPONSE_ANSWER) 저장과 불일치 경고 로그(PopupService로 이동)에만 사용. SURVEY는 기존처럼 0점·통과 저장으로 제출 즉시 완료. C# WpfResultItemResponseDto.TotalScore·Passed 삭제, Demo 게이트웨이는 응답 점수 설정을 제거하고 서버와 같이 score/passed 없는 QUIZ 제출을 거절. 결과 요청·응답 예제 JSON, 계약서 10.6·11장, 설계 33 갱신. 전체/최소 정의서에는 응답 필드 기술이 없어 변경 없음.
- 주요 파일: zero-rule-server/domain/.../popup/wpf/(WpfResultItemResponse.java, WpfResultCommand.java), zero-rule-server/service/core/.../popup/(PopupService.java, wpf/WpfResultProcessor.java), zero-rule-server/web/api/.../payload/popup/wpf/WpfResultRequest.java, 서버 테스트(PopupSubmitScoreTest 신규·WpfResultProcessorTest·WpfPopupDatabaseTest·PopupQuestionDatabaseTest), popup-frameWork/Popup/Dtos/WpfResultDtos.cs, popup-frameWork/Popup/Services/DemoPopupGateway.cs, api/examples/(wpf-results-request.json, wpf-results-response.json), docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/33_RESULT_응답_score판정값_제거_TODO.md, popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: PopupSubmitScoreTest 3건(서버 계산과 다른 WPF 값 저장·완료 판정, score/passed 누락·음수·NaN 거절 및 미저장, SURVEY 기존 저장 유지) 추가, :service:core popup·:web:api popup 테스트 97건 통과(DB 연동 2건 기존대로 skip), :app 컴파일 통과. WPF 행동 검증에 응답 로그 totalScore/passed 미포함·score 없는 QUIZ 거절·응답 DTO 필드 부재 검증을 반영해 858건 통과, 재전송 큐 검증 122건 통과. DB 연동 테스트(로컬·원격 개발 DB)와 실제 서버 HTTP·Windows 화면 확인 미실행. Excel 정의서 미반영(저장소에 없음).
- 상태: TODO33 커밋에 포함. 원격 반영.

## 2026-10-12-02 — TODO32 결과 요청 responseStartedAt 제거

- 이유: 설계 32 반영. WPF가 SUBMITTED 결과의 responseStartedAt에 displayedAt을 그대로 복사해 보내 표시 시각과 의미가 중복. 응답·처리 소요 시간은 closedAt - displayedAt으로 계산 가능.
- 정합성 확인: 설계 32의 현재 상태 기술(`ResponseStartedAt = _displayedAt`)은 코드와 일치. 서버는 값을 POPUP_RESPONSE.RESPONSE_STARTED_AT에 저장만 하고 읽는 곳(통계·관리자 조회)은 없음.
- 변경: C# WpfResultItemDto.ResponseStartedAt과 PopupResultBuilder.BuildSubmitted 할당 삭제. 서버 WpfResultRequest.Item·WpfResultCommand에서 필드 제거(구 클라이언트가 보내도 ignoreUnknown으로 무시), PopupService.submitResponse·PopupMapper.upsertPopupResponse 인자와 MERGE의 RESPONSE_STARTED_AT 갱신·삽입 제거. DB 컬럼은 삭제하기로 하고 db/oracle/12_drop_response_started_at_oracle.sql(멱등, 서버 배포 후 실행) 추가, 01 스키마에서 컬럼 제거, db/oracle/README 절 추가. 결과 요청 예제 JSON·계약서 10.4/10.5·설계 32 갱신. 전체/최소 정의서에는 해당 필드 기술이 없어 변경 없음. 설계 03·07(당시 설계 기록)과 ERD 스냅샷(ERD/model, 2026-09-28)은 변경하지 않음.
- 주요 파일: popup-frameWork/Popup/Dtos/WpfResultDtos.cs, popup-frameWork/Popup/Services/PopupResultBuilder.cs, zero-rule-server/web/api/.../payload/popup/wpf/WpfResultRequest.java, zero-rule-server/domain/.../popup/wpf/WpfResultCommand.java, zero-rule-server/service/core/.../popup/(PopupService.java, wpf/WpfResultProcessor.java), zero-rule-server/repo/core/.../popup/(PopupMapper.java, PopupMapper.xml), 서버 테스트(WpfResultProcessorTest·WpfPopupServiceTest·WpfPopupDatabaseTest·PopupQuestionDatabaseTest·WpfPopupControllerTest), db/oracle/(01_popup_schema_oracle.sql, 12_drop_response_started_at_oracle.sql, README.md), api/examples/wpf-results-request.json, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/32_RESULT_responseStartedAt_제거_TODO.md.
- 검증: :service:core popup·:web:api popup 테스트 통과(94건, DB 연동 2건 기존대로 skip), 요청에 responseStartedAt이 있어도 정상 변환되는지 HTTP 테스트에 추가. :app 컴파일 통과. WPF 행동 검증에 생성 JSON 미포함·큐에 남은 구 형식 항목 역직렬화 검증을 추가해 856건 통과, 재전송 큐 검증(RecoveryTests) 122건 통과. 12번 SQL·DB 연동 테스트는 로컬·원격 개발 DB 모두 미실행. Excel 정의서 미반영(저장소에 없음).
- 상태: TODO32 커밋에 포함. 원격 반영.

## 2026-10-12-01 — TODO29 WPF 목록 API 응답 계약 정리

- 이유: 설계 29 반영. 노출 판정은 서버가 끝낸 최종 목록만 내려주므로 WPF가 쓰지 않는 서버 내부 판정 값을 목록 응답에서 제거하고, Footer 버튼 표시 이름의 서버·C# 불일치(showCloseButton ↔ showFooterButton)를 해소. 운영 배포 버전이 없어 구버전 호환 단계 없이 코드를 정규화.
- 정합성 확인: 설계 29~33을 코드와 대조. 설계 29의 현재 상태 기술은 코드와 일치(serverTime·userId는 WPF에서 읽는 곳 없음, Demo 게이트웨이만 값 설정). docs/interfaces/popup-interface-examples.json은 삭제된 legacy WPF-01~06 엔드포인트와 관리자 API 예제라 WPF 목록 계약 변경 대상에서 제외. 설계 문서의 'Excel 인터페이스 정의서'는 저장소에 없음(docx·pdf v3.6만 존재).
- 변경: 서버 WpfPopupItem에서 displayStartAt·displayEndAt·periodMode·repeatInterval·repeatDayOfWeek·repeatDayOfMonth 제거, showCloseButton을 showFooterButton으로 직렬화(관리자 API PopupResponseDto·DB SHOW_CLOSE_BUTTON_YN 이름은 유지). C# PopupResponseDto에서 DisplayStartAt·DisplayEndAt와 legacy showCloseButton 수신 별칭(LegacyShowCloseButton) 삭제. ROOT serverTime·userId는 진단용으로 유지하기로 확정하고 서버·C# 주석과 계약서에 용도 명시. 목록 응답 예제 JSON·인터페이스 계약 3.7·전체/최소 정의서·설계 29 체크리스트 갱신.
- 주요 파일: zero-rule-server/domain/.../popup/wpf/(WpfPopupItem.java, WpfPopupListResponse.java), zero-rule-server/web/api/src/test/.../WpfPopupControllerTest.java, zero-rule-server/service/core/src/test/.../WpfPopupDatabaseTest.java, popup-frameWork/Popup/Dtos/(PopupResponseDto.cs, WpfPopupListResponseDto.cs), api/examples/wpf-popups-response.json, docs/interfaces/(POPUP_INTERFACE_SPEC.md, WPF_POPUP_ALL_SPEC.md, WPF_POPUP_MINIMAL_SPEC.md), docs/design/29_WPF_목록_API_응답_계약_정리_TODO.md, popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: :service:core popup·:web:api popup 테스트 통과(94건, DB 연동 2건 기존대로 skip), 제거 필드 미출력·showFooterButton 직렬화 HTTP 테스트 추가. :app 컴파일 통과. WPF 행동 검증에 제거 필드 수신 무시·legacy showCloseButton 미반영·showFooterButton 반영·과거 종료 시각 무관 표시 검증을 추가해 854건 통과(빌드 경고·오류 0). 실제 서버 HTTP·Windows 화면 확인 미실행. Excel 정의서 미반영(저장소에 없음).
- 상태: TODO29 커밋에 포함. 원격 반영.

## 2026-10-09-04 — TODO28 TEXT 본문 서식 1차 구현

- 이유: 설계 28 1차 범위(TEXT 본문)의 서식 편집을 저장·조회·표시까지 반영. 저장 기준은 문단·Run JSON(content.textBlocks)이며 HTML은 저장하지 않음.
- 변경(서버): PopupRichText에서 textBlocks 구조·허용 값(정렬 3종, 색 8종, 크기 8종, 글꼴 ID 4종)·제한(500문단·2000구간·20000자·제어 문자)을 검증하고 허용 밖 키·값은 저장 거부. TEXT 외 유형의 textBlocks 거부. 저장 시 plainText(CONTENT_BODY)를 textBlocks에서 파생하며 textBlocks는 기존 CONTENT_OPTIONS에 저장(DB 변경 없음). textBlocks가 없으면 기존 plainText 저장 유지.
- 주요 파일: zero-rule-server/service/core/.../popup/PopupRichText.java, PopupService.java, PopupRichTextTest.java.
- 검증: PopupRichTextTest 6건(파생 문자열의 공백·줄바꿈·빈 문단 보존, 클라이언트 plainText 무시, 허용 밖 값·HTML 문자열 거부, 제한, 유형 제한, CONTENT_OPTIONS 저장·조회) 포함 :service:core popup 패키지 테스트 통과(DB 연동 2건 기존대로 skip).
- 상태: 서버·관리자 웹·WPF/Demo/문서·글자색·글꼴 정규형·우클릭 메뉴 커밋에 포함. 관리자 화면 수동 확인(서식 메뉴 마우스·키보드, 한글 IME·복사/붙여넣기·실제 저장→재편집), CKEditor 라이선스 배포 조건·보안 권고 확인 미완료.
  관리자 웹: 팝업 전용 서식 편집 컴포넌트(PopupRichTextEditor, 기존 CKEditor 빌드 사용, 툴바를 굵게·기울임·밑줄·글자색·크기·글꼴·정렬·서식 지우기·실행 취소/다시 실행으로 제한)로 TEXT 일반 본문 입력을 교체하고 변경 시 textBlocks와 파생 plainText를 함께 갱신. popupRichText.ts에 허용 값과 HTML↔Run 변환(허용 밖 서식 제거, script·style·이미지 제거, 제목·인용·목록·표 셀 글자는 일반 문단으로 보존, 공백·빈 문단 규칙, 재편집 HTML 이스케이프) 추가. 서식 본문 없는 기존 데이터는 plainText를 서식 없는 문단으로 열어 편집. 미리보기는 React 요소로 서식 본문 표시(innerHTML 미사용). 공용 CommonCKEditor는 변경하지 않음. 주요 파일: zero-rule-web/main/src/features/RgstPop/(popupRichText.ts, PopupRichTextEditor.tsx, PopupEditorDialog.tsx, PopupPreview.tsx). 검증: tsc --noEmit 통과. 변환 모듈을 실제 편집기 빌드(CKEditor 5 v34.1.0)와 WebView2 하네스(저장소 밖)에서 실행해 편집 명령 서식의 Run JSON 왕복 일치, 툴바 항목 제한, 붙여넣기 HTML 정리, 기존 plainText 변환 왕복, 저장 데이터의 허용 밖 값 필터링, 읽기 전용 전환 확인(표 셀 글자 누락을 발견해 수정). 관리자 화면 실행·수동 입력 확인 미실행.
  WPF·Demo·문서: TextPopupContentDto.TextBlocks(PopupTextBlockDto·PopupTextRunDto)와 PopupRichText 렌더러 추가. TextPopupView는 서식 본문이 있으면 문단별 TextBlock Inlines로 표시(허용 밖 서식 값 무시, 빈 문단 한 줄 유지, 큰 글자 구간은 줄 높이 확장)하고 없으면 기존 plainText 표시. bodyFontSize는 문단 기본 크기에 적용되고 구간 크기가 우선. Demo TEXT 샘플에 서식 본문 10문단 추가, 옵션 창에 textBlocks JSON 편집(서버와 같은 검증·plainText 파생, 비우면 일반 본문), 시나리오 요약에 서식 본문 문단 수 표시. 인터페이스 계약 8.1(textBlocks 표·허용 값)·전체 정의서·최소 정의서(미제공 표기)·옵션 가이드·전체 예제 JSON·설계 28 갱신. 주요 파일: popup-frameWork/Popup/Dtos/(TextPopupContentDto.cs, PopupTextBlockDto.cs), Views/Contents/(PopupRichText.cs, TextPopupView.xaml(.cs)), Factories/PopupFactory.cs, Services/DemoPopupDataService.cs, DemoOptionsWindow(.Fields).cs, DemoWindow.Settings.cs, docs/interfaces/, docs/POPUP_OPTION_GUIDE.md, docs/design/28_TEXT_FONT_EDITING_TODO.md, popup-frameWork/Popup.BehaviorTests/(로컬 전용). 검증: 빌드 경고·오류 0, 행동 검증 서식 표시·허용 밖 값 무시·plainText 대체·showPlainText·기본 크기·줄 높이·Demo 편집/거부/파생/요약 검증을 추가해 847건 통과(Demo는 서식 본문이 있으면 plainText를 다시 만들므로 기존 일반 본문 편집 검증은 서식 본문을 비운 뒤 수행하도록 조정), HTML5 브리지 95건 통과, 서식 본문 렌더링 이미지 확인. 실제 Windows 팝업·Demo 화면 육안 확인 미실행.
  글자 색 규칙 변경: 팔레트 8색 제한을 없애고 대문자 #RRGGBB 형식만 검사(서버 저장 검증·WPF 표시·관리자 변환·Demo 검증 공통). 형식 검사는 CSS·XAML 속성 주입 방지 목적이며 가독성(명도 대비)은 검사하지 않고 작성자가 판단. 관리자 편집기 팔레트는 선택지로 유지하고 붙여넣은 색은 hex로 바꿔 보존. 인터페이스 계약 8.1·설계 28 갱신. 검증: PopupRichTextTest 7건(임의 hex 허용, 소문자·짧은 형식·이름·rgb·덧붙인 문자열 거부) 포함 popup 테스트 통과, 행동 검증 849건 통과, 관리자 웹 tsc 통과, 실제 편집기 하네스 왕복 일치. 글자색 규칙 커밋에 포함.
  글꼴 정규형 수정: 관리자 웹 글꼴 CSS 중 굴림·돋움·바탕이 CKEditor 정규형(공백 있는 이름만 따옴표)이 아니어서 서식 명령과 저장 본문 재편집(setData) 시 글꼴이 오류 없이 사라지는 문제를 실제 편집기 검증에서 발견. RICH_FONTS CSS를 정규형으로 수정(저장 데이터는 글꼴 ID라 영향 없음)하고 설계 28 §9.3 설명 정정. 검증: 4개 글꼴 모두 명령 적용·HTML 출력·Run 왕복 유지 확인(저장소 밖 하네스), tsc 통과. 글꼴 정규형 커밋에 포함.
  우클릭 서식 메뉴(설계 28 §11): 서식 편집 영역 우클릭·'서식' 버튼·메뉴 키로 여는 서식 메뉴(굵게·기울임·밑줄, 글자 색·색 초기화, 크기, 글꼴, 서식 지우기) 추가. 선택 구간에만 적용하고 커서만 있으면 이후 입력에 적용, 적용·Esc 후 선택 범위로 복귀, 선택 값이 섞이면 '혼합' 표시, Shift+우클릭은 브라우저 기본 메뉴. 상태 읽기·적용 로직은 popupRichTextFormat.ts로 분리. 주요 파일: zero-rule-web/main/src/features/RgstPop/(PopupRichTextMenu.tsx, popupRichTextFormat.ts, PopupRichTextEditor.tsx), docs/design/28_TEXT_FONT_EDITING_TODO.md. 검증: tsc 통과, 로직 11건을 실제 편집기 빌드 하네스(저장소 밖)에서 확인. 메뉴 UI 관리자 화면 수동 확인 미실행.

## 2026-10-09-03 — TODO28 TEXT 본문 서식 편집 방향 정리

- 이유: 서식 편집 요구사항의 저장 형식·편집기·보안·적용 범위를 개발 결정 전에 확정할 필요.
- 변경: 1차 범위를 TEXT 일반 본문으로 확정하고 SURVEY·QUIZ는 공통 구조만 준비하는 것으로 정리. 저장·전달은 문단·Run JSON(content.textBlocks, CONTENT_OPTIONS 저장, DB 변경 없음), plainText는 서버 파생, HTML은 편집기 입출력 경계에서만 처리하는 방향과 방식 비교·변환 책임 표 추가. 서식 범위(굵게·기울임·밑줄, 허용 목록 색·크기, 제한된 글꼴), 보안 원칙(innerHTML 금지, 재편집 HTML 생성 시 이스케이프, 서버 재검증, style 값 별도 검증), 기존 CKEditor 빌드 확인 결과(@cp949/ckeditor5-custom-build 0.0.15 내장 CKEditor 5 v34.1.0, 서식 플러그인 포함·General HTML Support 미포함, GPL 사용 시 배포 조건 확인 필요), Demo 반영 항목, 문항·선택지 확장 시 DB·VARCHAR 제한, 개발 전 왕복 검증 계획 기록.
- 주요 파일: docs/design/28_TEXT_FONT_EDITING_TODO.md.
- 검증: 편집기 빌드 버전·플러그인과 DB 스키마(CONTENT_OPTIONS·CONTENT_BODY CLOB, 문항·선택지 VARCHAR2)를 저장소에서 확인. 제품 코드 변경이 없어 빌드·실행 검증 미실행.
- 상태: 문서 커밋에 포함. 개발 미착수.

  왕복 검증(spike): 실제 관리자 편집기 빌드(CKEditor 5 v34.1.0)를 WebView2에서 실행해 편집 명령으로 서식을 적용하고 HTML → Run JSON → HTML → 재편집 → Run JSON 왕복과 WPF TextBlock 렌더링을 확인. 한글·앞뒤/연속 공백·빈 문단·줄바꿈·정렬·혼합 서식·특수문자에서 Run JSON 왕복 일치, WPF 표시 정상, 비허용 입력은 허용 서식만 잔존. HTML 문자열은 왕복 후 달라져(nbsp 위치·태그 순서·이스케이프) Run JSON을 기준으로 저장하는 결정을 확인. 공백 글꼴명은 편집기 설정에서 따옴표가 없으면 무시되는 점, 크기 값이 'NNpx' 문자열인 점, 기본 툴바에 HTML 소스 편집 등이 포함된 점, 빈 문단·nbsp·붙여넣기 정리 규칙을 설계 28 §9에 기록. 검증 코드는 저장소 밖 임시 경로에서 실행했고 제품 코드 변경 없음. 한글 IME 수동 입력·서버 Java 구현 결과는 미검증.

## 2026-10-09-02 — VIDEO YouTube 임베드 재생 제거

- 이유: 영상 소스를 로컬 파일 경로와 HTTP(S) 직접 재생 URL(스트리밍)로 한정하기로 확정. YouTube 임베드는 공통 컨트롤·시청량 측정·음량 동기화·탐색 정책을 적용할 수 없는 별도 경로라 유지 비용만 발생.
- 변경: VideoPopupView에서 YouTube 주소 판별(TryGetYouTubeVideoId·전용 쿼리 파서)·embed URL 생성·YouTube 전용 분기(컨트롤·클릭·배속·진행 계산·로드 완료 처리·시스템 볼륨 연결 제외)를 삭제하고 미사용 using System.Web 제거. HTTP(S) URL은 모두 HTML5 video로 재생하며 YouTube 페이지 주소는 일반 URL로 취급되어 재생 실패 처리. 서버·관리자 웹의 동영상+퀴즈 YouTube URL 거부 검사와 해당 테스트 케이스 삭제(영상 URL 필수 검사는 유지). DTO 주석·README·옵션 가이드·사용자 옵션 가이드·인터페이스 계약·전체/최소 정의서·푸터 링크 문서·웹 미리보기 정합성 문서에서 YouTube 설명 제거. 설계·검토 이력 문서는 당시 기록으로 유지.
- 주요 파일: popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs, popup-frameWork/Popup/Dtos/VideoPopupContentDto.cs, zero-rule-server/service/core/.../PopupService.java·PopupActionOptionsTest.java, zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, popup-frameWork/README.md, docs/POPUP_OPTION_GUIDE.md, docs/POPUP_USER_OPTION_GUIDE.md, docs/FOOTER_LINK_VIDEO_QUIZ.md, docs/interfaces/(POPUP_INTERFACE_SPEC·WPF_POPUP_ALL_SPEC·WPF_POPUP_MINIMAL_SPEC), zero-rule-web/POPUP_PREVIEW_WPF_PARITY.md, docs/design/27_VIDEO_SEEK_ON_OFF_TODO.md.
- 검증: 아래 TODO27 항목과 같은 실행에서 확인(WPF 빌드·행동 검증·HTML5 브리지·서버 popup 테스트·웹 tsc). 실제 Windows 화면 재생 확인 미실행.
- 상태: YouTube 재생 제거 커밋에 포함, 원격 반영.

## 2026-10-09-01 — TODO27 영상 진행바 SEEK ON/OFF 구현

- 이유: 설계 27에 따라 영상 재생 위치 변경 허용 여부를 content 옵션으로 제어하고, 진행률 표시와 기존 재생 기능은 유지할 필요.
- 변경: content.allowSeek(boolean, 생략 시 true) 추가. WPF는 VideoPopupContentDto → PopupFactory → VideoPopupView 경로로 전달해 VIDEO·VIDEO+QUIZ에 같은 정책을 적용. OFF에서 진행바를 비활성(IsEnabled·IsTabStop false)으로 두어 마우스·키보드·UI Automation 입력을 막고, 진행바 누름 처리는 캡처·일시정지·탐색 상태 설정 전에 반환하며 FinishSeeking과 HTML5 seek 명령에서도 위치 변경을 거부. 종료 후 재시작·루프는 별도 경로로 유지. 진행률·시간 갱신 유지, 접근성 HelpText로 탐색 불가 상태 노출(진행바 외형 변경 없음). YouTube는 별도 처리 없이 재생 기능 자체를 제거(2026-10-09-02). 관리자 웹 '재생 위치 변경 허용' 스위치(기본 켜짐)·미리보기 '탐색 제한' 표시, Demo 옵션 라벨 추가. 서버는 기존 CONTENT_OPTIONS로 저장·조회하고 boolean 이외 값을 거부(DB 컬럼 추가 없음). 인터페이스 계약·전체/최소 정의서(최소 범위는 미제공으로 표기)·옵션 가이드·JSON 예제 갱신.
- 주요 파일: popup-frameWork/Popup/Dtos/VideoPopupContentDto.cs, popup-frameWork/Popup/Factories/PopupFactory.cs, popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs, popup-frameWork/Popup/DemoOptionsWindow.Fields.cs, zero-rule-server/service/core/.../PopupService.java·PopupActionOptionsTest.java, zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx·PopupPreview.tsx, docs/interfaces/(POPUP_INTERFACE_SPEC·WPF_POPUP_ALL_SPEC·WPF_POPUP_MINIMAL_SPEC·예제 JSON), docs/POPUP_OPTION_GUIDE.md, docs/design/27_VIDEO_SEEK_ON_OFF_TODO.md, popup-frameWork/Popup.BehaviorTests/(로컬 전용).
- 검증: 행동 검증 테스트를 임시 출력 경로로 빌드(경고·오류 0)하고 factory 전달(VIDEO·VIDEO_QUIZ × true/false/누락)·OFF 진행률 표시·누름 시 캡처 미발생·UI Automation SetValue 거부·HelpText 검증 12건을 추가해 816건 통과. HTML5 브리지 검증에 seek 차단·종료 후 재시작 유지를 추가해 95건 통과. 서버 :service:core popup 패키지 테스트 통과(DB 연동 2건은 기존대로 skip). 관리자 웹 tsc --noEmit 통과. 실제 Windows 화면에서 로컬/HTTP 영상·전체화면·VIDEO+QUIZ 조작 확인과 관리자 웹 화면 확인 미실행.
- 상태: TODO27 커밋에 포함, 원격 반영. 설계 27 §2·§3 완료.

  표시 정책 확정: 탐색 금지 시 진행바 외형은 허용 상태와 동일하게 두고 입력만 막는 것으로 결정(흐림·커서·툴팁 등 별도 시각 표시 없음, 접근성 HelpText만 유지). 코드 변경 없이 설계 27 §2 해당 항목 완료 처리. 후속 문서 커밋에 포함, 원격 반영.

  Demo 반영: Demo 샘플(DEMO-VIDEO-001·DEMO-VIDEO-QUIZ) content에 allowSeek=true를 명시하고 Demo 창 시나리오 요약에 영상 샘플의 '재생 위치 변경 허용/제한' 표시 추가. Demo 옵션 창은 DTO 속성에서 자동 생성되어 '재생 위치 변경 허용' 체크박스가 이미 표시됨. 행동 검증에 두 샘플의 옵션 창 기본값(체크)·해제 값의 DTO 반영·실제 팝업 진행바 비활성·Demo 요약 표시 검증 8건을 추가해 824건 통과, HTML5 브리지 95건 통과. 주요 파일: popup-frameWork/Popup/Services/DemoPopupDataService.cs, popup-frameWork/Popup/DemoWindow.Settings.cs. Demo 반영 커밋에 포함, 원격 반영. Demo 화면 동작 확인 완료.

  실제 Windows 화면 검증: 설계 27 §3 항목(true/false/누락 조합의 로컬·HTTP 영상, OFF 시 진행바 입력 차단과 진행률 갱신, ON 회귀, 재생 컨트롤·전체화면·루프·재오픈, VIDEO+QUIZ 시청 조건·결과 전송, 배속 옵션 독립성, 창 드래그·저사양 개선 유지)을 Windows에서 확인 완료. 설계 27 문서 체크 갱신 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인.

## 2026-10-08-02 — TODO28 TEXT 본문 서식 편집 요구사항 기록

- 이유: TEXT 선택 구간 서식 편집 요구사항의 범위와 구조 검토안을 개발 여부 결정 전 기록할 필요.
- 변경: 문단·Run 기반 전체 본문 저장, 동일 문자열의 위치별 편집, 서식 후보, 글꼴 설치·포함 정책 및 기존 plainText 호환 검토 항목 정리. 개발 여부 결정 보류와 API 미확정 상태 명시. 후속 검토로 단일 Run 배열/문단 구조 선택 기준, SURVEY·QUIZ 공통화 후보, 관리자 우클릭 팔레트·글꼴 메뉴 및 서식 버튼 권장안, 선택 범위 보존·접근성·회귀 검증 항목 추가.
- 주요 파일: docs/design/28_TEXT_FONT_EDITING_TODO.md.
- 검증: 문서 내용 및 diff 공백 검사. 제품 코드 변경이 없어 빌드·실행 검증 미실행.
- 상태: 요구사항 문서 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 개발 결정 보류·미구현.

## 2026-10-08-01 — TODO27 영상 진행바 SEEK ON/OFF 계획

- 이유: 영상 재생 위치 변경 허용 여부를 설정으로 제어하면서 진행률 표시와 기존 재생 기능을 유지할 필요.
- 변경: content.allowSeek(기본 true), OFF에서 진행바 클릭·드래그·키보드 탐색 차단, 로컬/HTTP 및 VIDEO+QUIZ/전체화면 공통 정책과 회귀 검증 TODO 작성. 창 이동은 변경 범위에서 제외.
- 주요 파일: docs/design/27_VIDEO_SEEK_ON_OFF_TODO.md.
- 검증: main 4a90327의 진행바 탐색 핸들러와 HTML5 seek 명령 경로 확인, 문서 diff 검사. 제품 코드 변경·빌드·Windows 검증 미실행.
- 상태: 문서 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 구현·배포 미실행.

## 2026-10-07-15 — Demo 목록 조회 요청·응답 JSON 로그

- 이유: Demo 모드에서 결과 전송만 JSON 로그로 남아 Header·Footer 표시·폰트·content 등 목록 응답으로 내려오는 팝업 설정을 확인할 곳이 없음.
- 변경: 목록 조회 시 로그 항목을 추가하고 요청 탭에 실제 모드와 같은 GET /api/wpf/popups(본문 없음, X-Client-Version 헤더), 응답 탭에 목록 응답 전체 JSON을 기록. 표시할 팝업이 없는 조회도 기록하고 조회 직후 응답 탭을 선택. Demo에는 인증 토큰이 없어 Authorization·X-Dev-User-Id는 기록하지 않으며 샘플 유형 선택은 Demo 전용 필터라 로그 줄에만 표시. 로그 제목을 '목록 조회 · 결과 전송 로그'로 변경. 전체 기능 정의서 실행 항목 갱신(최소 제공 범위·JSON 계약 변경 없음).
- 주요 파일: popup-frameWork/Popup/DemoWindow.xaml(.cs), docs/interfaces/WPF_POPUP_ALL_SPEC.md, popup-frameWork/Popup.BehaviorTests/Program.cs(로컬 전용).
- 검증: 실행 중인 앱이 기본 출력 파일을 잠그고 있어 임시 출력 경로로 빌드(경고·오류 0). 기존 행동 검증에 목록 조회 로그 선택·요청 method/URL/버전 헤더·응답의 showHeader/showFooter/content·응답 탭 선택·빈 목록 기록 검증 5건을 추가해 803건 통과. 실제 Demo 화면 육안 확인 미실행.
- 상태: Demo 목록 조회 JSON 로그 커밋에 포함, 원격 반영. 20261007 반입본에 포함.

  표시 보완: Demo 요청·응답 JSON 탭에서 한글이 \uXXXX로 이스케이프되어 읽기 어려운 문제 확인(System.Text.Json 기본 인코더 동작, JSON 값 자체는 정상). 표시·복사용 포맷에 UnsafeRelaxedJsonEscaping 인코더를 적용해 원문을 그대로 표시(TextBox 표시 전용, HTML·스크립트 삽입 없음). 결과 전송 로그에도 동일 적용. 한글 원문 표시 검증 추가해 행동 검증 804건 통과.

## 2026-10-07-14 — 20261007 폐쇄망 반입본 생성

- 이유: 20261006 반입 이후의 설계 25(Header·외곽 UI)·설계 26(PerMonitorV2, VIDEO 모서리 DPI·드래그 동기화)·Demo 창 조정·문서 정리를 폐쇄망에 반입하기 위해 새 반입본 필요.
- 변경: main의 Demo 목록 조회 JSON 로그 커밋(2026-10-07-15) 기준으로 offline-export/20261007 생성(4a90327 기준 최초 생성 후 Demo 변경을 포함해 재생성, WPF/MockSso·문서 묶음, MANIFEST, DELETE-SINCE-20260930, 반입 안내, 소스 SHA256, TAR·통합 TGZ 및 체크섬). 서버·웹 묶음은 20261006과 바이트 단위로 같아 제외하고, 기존 반입본과 같은 3·4 번호를 유지. MockSso 개인 launchSettings 제외. 이력 재작성으로 직전 기준 커밋과 조상 관계가 없어 삭제 목록은 rename 미적용 트리 비교로 산출해 popup-frameWork/Popup/Docs 5개(루트 docs 이동) 추가. NuGet·SDK는 20261006 반입본 사용(패키지 참조 변경 없음).
- 주요 파일: offline-export/20261007/ (Git 제외), .offline-verify/package-20261007.ps1·finalize-20261007.ps1 (Git 제외), version-history/CHANGELOG.md.
- 검증: 생성 단계에서 서버·웹 묶음이 20261006과 바이트 단위 동일함을 확인해 제외, WPF 묶음 차이는 Git 변경 파일과 일치. 새 worktree 체크아웃은 core.autocrlf로 줄바꿈이 달라져 사용하지 않고 정리된 main 작업 트리에서 생성. 반입 WPF 소스와 20261006 오프라인 NuGet만으로 외부 feed 없는 restore·win-x64 self-contained publish 성공, popupSample.exe의 PerMonitorV2 manifest 포함 확인. TAR 목록·제외 대상 누출·영상 원본 해시·TGZ 구성 검증, TGZ 추출 후 TAR·소스 SHA256 일치. 서버·웹은 소스 변경이 없어 포함·재빌드 미실행.
- 상태: 반입본 생성·검증 완료. 이 변경 이력 항목은 Demo 목록 조회 JSON 로그 커밋에 포함, 원격 반영. 폐쇄망 PC 반입·실행·배포 미실행.

## 2026-10-07-13 — TODO26 VIDEO 모서리 창 DPI 이동 동기화

- 이유: VIDEO 팝업을 배율이 다른 모니터로 드래그할 때 모서리 창 4개와 본 창이 어긋나는 현상 확인. manifest가 없어 앱이 System-aware로 실행되어 DWM이 본 창과 모서리 창을 HWND별로 서로 다른 시점에 확대했고, PerMonitorV2에서도 기존 코드는 본 창 DPI 변경 시 모서리를 숨긴 뒤 Loaded 우선순위에서 HWND를 재생성하고 모서리 자체 WM_DPICHANGED는 OS 권장 rect로 이동해 어긋남이 남는 구조.
- 변경: app.manifest와 ApplicationManifest로 PerMonitorV2 선언(WinForms 전용 WFO0003 경고 제외). OpaqueWindowCorners의 DPI 처리를 숨김·재생성 방식에서 HWND 재사용 방식으로 변경. 본 창 WM_DPICHANGED Hook 단계에서 wParam의 새 DPI로 모서리 물리 크기·Geometry를 다시 그리고 Region·위치를 즉시 갱신. 모서리 창 자체 WM_DPICHANGED는 권장 rect를 본 창 모서리 위치로 바꾸고 새 DPI로 다시 그림. 모서리 검증 프로젝트 scripts/CornerWindowTests 추가 및 bin/obj 제외. 전체 기능 정의서의 VIDEO 모서리 이동 항목 갱신(최소 제공 범위·JSON 계약 변경 없음).
- 주요 파일: popup-frameWork/Popup/Views/Windows/OpaqueWindowCorners.cs, popup-frameWork/Popup/app.manifest, popup-frameWork/Popup/Popup.csproj, scripts/CornerWindowTests/, docs/interfaces/WPF_POPUP_ALL_SPEC.md, .gitignore.
- 검증: 수정 전 모서리 검증에서 모서리 자체 DPI 변경 후 본 창 모서리 이탈 실패 재현. 수정 후 합성 WM_DPICHANGED(96/120/144) 기준 모서리 부착·물리 픽셀 크기·Geometry·표시 유지·HWND 재사용 388개 통과. WPF 빌드 경고·오류 0, 기존 로컬 행동 검증 798개 통과. 실제 배율이 다른 모니터 간 드래그, PerMonitorV2 전환에 따른 TEXT/IMAGE/SURVEY·MainWindow·트레이 표시 회귀, Horizon 검증 미실행.
- 상태: TODO26 dev 커밋 2건(PerMonitorV2 manifest, 모서리 DPI·드래그 동기화)에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미실행.

  드래그 동기화 보완: 영상 재생 중 드래그 시 모서리가 본체에서 쪼개져 보이는 현상 확인. 이동 루프가 본 창을 먼저 옮긴 뒤 WM_WINDOWPOSCHANGED에서 모서리 4개를 개별 SetWindowPos로 따라가게 해 그 사이 DWM 합성이 끼는 구조. 이동 루프(WM_ENTERSIZEMOVE~EXITSIZEMOVE) 중 본 창 WM_WINDOWPOSCHANGING의 제안 위치·크기로 본 창과 모서리 4개를 DeferWindowPos 한 묶음으로 이동하고 원래 제안은 NOMOVE/NOSIZE로 변경. 이동 루프·DPI 권장 rect 계산은 OS 기본 동작 유지, 묶음 실패 시 기존 추적 경로로 복귀. 모서리 검증에 이동 루프 중 위치·크기 변경 시 제안 좌표 유지 및 본 창 이동 통지 시점의 모서리 부착 검증 추가해 793개 통과, 묶음 이동을 끈 빌드에서 부착 검증 실패 확인 후 원복. 앱 빌드 경고·오류 0, 기존 행동 검증 798개 통과. 실제 영상 재생 중 드래그 육안 확인·Horizon 미실행.

  모서리 렌더 구조 변경: 150% 모니터를 다녀온 뒤 우상단 모서리가 6px 칸에 약 4px로 작게 그려지는 화면 캡처를 확인. 연결된 실제 100%/150% 모니터 사이 프로그램 이동으로 재현했으며 WPF HwndSource 레이어드 모서리의 렌더 내용이 창 DPI와 어긋나는 문제로 판단(크기·배율 값은 정상). HEAD의 숨김·재생성 방식도 같은 왕복에서 Region과 모서리가 어긋남을 확인. 모서리 창을 WPF HwndSource에서 DefWindowProc만 쓰는 Win32 레이어드 창으로 교체하고, 본 창 DPI 기준 물리 픽셀 quarter-circle을 RenderTargetBitmap(96 DPI)으로 만들어 UpdateLayeredWindow로 위치·크기·내용을 한 번에 적용. 모서리 창은 WM_DPICHANGED에 반응하지 않으며 크기가 바뀐 모서리는 묶음 이동에서 제외하고 WM_WINDOWPOSCHANGED에서 내용과 함께 갱신. CornerWindowTests를 새 구조 기준(레이어드·소유 관계·DPI별 물리 크기·HWND 재사용·묶음 이동·표시/종료)으로 갱신하고, 배율이 다른 모니터가 있으면 실제 드래그 왕복 3회 후 네 모서리 화면 픽셀(CAPTUREBLT)이 처음과 같은지 비교하도록 추가. 100%↔150% 실모니터 왕복 포함 761개 통과. 앱 빌드 경고·오류 0, 기존 행동 검증 798개 통과. 마우스 드래그·영상 재생 중 육안 확인, 125% 조합, Horizon 미실행.

## 2026-10-07-12 — 최소·전체 WPF 기능 정의서 동시 관리 및 바깥 문서 정리

- 이유: 최초 외부 제공 범위와 전체 구현 기능을 구분해 유지하고 저장소 바깥의 별도 문서 사본으로 인한 혼동 제거.
- 변경: MINIMAL과 같은 공통·유형별·주의사항·요약 구조의 WPF_POPUP_ALL_SPEC.md 추가. DTO·Factory·View 기준 전체 지원·기본값·전달 위치·고정 동작·미구현 및 미검증 범위를 명시. MINIMAL의 ShowFooterButton·상단 X 제거·계약상 필수값 설명을 정정하고 최소 제공 범위 유지. 두 문서의 공동 갱신 규칙을 AGENTS.md에 추가하고 상호 링크·문서 목록·옵션 가이드 연결. API 계약과 JSON 예제의 신규 Footer 필드명 정합성 보완, 이전 showCloseButton 수신 호환은 별도 명시. Word 생성에 전체 기능 부록 C 추가. 외부 D:\work\PopupProject2026\docs는 정확한 절대 경로 확인 후 삭제.
- 주요 파일: docs/interfaces/WPF_POPUP_MINIMAL_SPEC.md, WPF_POPUP_ALL_SPEC.md, POPUP_INTERFACE_SPEC.md, JSON 예제 2개, docs/README.md, docs/POPUP_OPTION_GUIDE.md, AGENTS.md, scripts/export-interface-word.cjs.
- 검증: 소스의 DTO·Factory·View와 주요 필드·기본값 대조. MINIMAL·ALL을 포함한 임시 Word 생성 성공(표 39개·제목 105개). 바깥 docs 삭제 후 Test-Path false 확인. JSON 예제 2개 구문 및 관련 로컬 문서 링크 21개 확인, git diff --check 통과. 코드 변경이 없어 앱 빌드·기능 테스트 미실행. 저장소 기존 Word/PDF 재생성 및 실환경 기능 검증 미실행.
- 상태: 최소·전체 기능 정의서 공동 관리 문서 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-11 — 프로젝트 문서를 루트 docs로 통합

- 이유: 저장소 루트와 WPF 내부에 분산된 문서의 위치와 참조 기준을 통일.
- 변경: 기존 루트 docs의 설계·인터페이스·검토 문서 38개는 루트 위치로 유지하고 WPF 내부 옵션 가이드 5개를 docs로 이동. 통합 문서 목록 docs/README.md 및 AGENTS.md 문서 위치 규칙 추가. WPF 내부 Docs 폴더 제거. 옵션 가이드의 상대 링크와 참조 경로, Word 생성 시 옵션 가이드 안내 경로 보정. 반입 스크립트의 docs 전체 포함으로 가이드까지 A-docs에 통합. 과거 변경 이력·커밋 검토 표의 당시 경로는 유지.
- 주요 파일: docs/, popup-frameWork/Popup/Docs/ 이동 항목, README.md, AGENTS.md, scripts/export-interface-word.cjs, scripts/export-offline-package.ps1.
- 검증: 루트 통합 시 정상 상대 링크 54개 대상 보존 확인, Word/PDF 5개 원본 보존. 루트 경로에서 임시 Word 생성 성공(표 29개·제목 89개). 반입 스크립트 구문 및 문서 복사 함수로 44개 문서 파일 복사 확인. WPF 내부 Docs 제거 및 git diff --check 확인. 문서 변경으로 앱 빌드·기능 테스트 미실행. 전체 반입본 재생성 미실행.
- 상태: 루트 docs 통합 문서 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 기존 Word/PDF 파일은 유지. 반입본·배포 미갱신.

## 2026-10-07-10 — TODO 커밋 제목 dev 접두사 적용

- 이유: TODO 개발 작업과 번호 없는 공통 문서 작업을 커밋 제목에서 구분할 필요.
- 변경: AGENTS.md 형식을 `dev: TODO번호_TODO작업_수정/추가/삭제`로 보완. TODO 관련 계획·검증·문서에도 dev 접두사 적용. 기존 TODO 형식 55개와 이후 설계 25 문서 현행화 1개의 제목을 변경하고 나머지 86개 제목 유지. 기존 main 142개 이력은 로컬 backup/main-before-dev-prefix에 보존. 공통 문서 docs 및 다른 작업 브랜치는 유지.
- 주요 파일: AGENTS.md, docs/reviews/20261007_커밋메시지_TODO_분류검토.md, version-history/CHANGELOG.md, main 커밋 메타데이터.
- 검증: 재작성 중 각 커밋의 파일 트리·작성자·커미터·작성 시각·본문 보존 확인. 부모 ID 연결에 맞춰 병합 구조 유지, 기존 커밋 수 142개 유지. 메시지 재작성 전후 main 최종 트리 동일. 코드 변경이 없어 빌드·테스트 미실행.
- 상태: 로컬 이력 재작성 완료. 규칙·검토 표 주석·변경 이력은 별도 공통 문서 커밋에 포함하며 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-09 — 기존 커밋 제목의 TODO 형식 정리

- 이유: 기존 개발 이력에서 TODO 번호와 구현 요건·변경 종류를 일관되게 식별할 필요.
- 변경: main의 기존 140개 커밋 제목·변경 파일·설계 문서·변경 이력을 검토해 TODO 연결이 확인되는 55개 제목을 `TODO번호_TODO작업_수정/추가/삭제` 형식으로 변경. 초기 반입·병합·공통 문서·번호 불명확 작업 85개는 제목 유지. 번호 없는 작업에 임의의 00을 사용하지 않는 예외를 AGENTS.md에 명시. 전체 검토 표 추가. 기존 이력은 로컬 backup/main-before-todo-message-rewrite 브랜치에 보존하고 다른 작업 브랜치는 변경하지 않음.
- 주요 파일: AGENTS.md, docs/reviews/20261007_커밋메시지_TODO_분류검토.md, version-history/CHANGELOG.md, main 커밋 메타데이터.
- 검증: 기존 140개와 재작성한 140개의 각 파일 트리·작성자·커미터·작성 시각 일치 확인. 본문 보존 및 새 부모 ID 연결로 병합 구조 유지. main 최종 트리 동일, 기존 커밋 수 140개 유지. 이전/새 ID 매핑은 Git 제외 .tmp/commit-message-rewrite-map.csv에 저장. 코드 변경이 없어 빌드·테스트 미실행.
- 상태: 로컬 이력 재작성 완료. 규칙·검토 표·변경 이력은 별도 문서 커밋에 포함하며 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-08 — TODO 기준 커밋 메시지 형식 고정

- 이유: 구현 요건과 변경 종류가 커밋 제목에서 일관되게 식별되도록 규칙 정리.
- 변경: AGENTS.md에 `TODO번호_TODO작업_수정/추가/삭제` 형식과 마지막 구분 선택 규칙, 요건별 커밋 분리 및 예시 추가. 이후 커밋부터 적용.
- 주요 파일: AGENTS.md, version-history/CHANGELOG.md.
- 검증: 문서 변경 내용 확인. 코드 변경이 없어 빌드·테스트 미실행.
- 상태: 규칙·검토 이력 문서 커밋에 포함. 기존 커밋 메시지의 후속 변경은 2026-10-07-09 참조. 원격 반영 여부는 Git 이력으로 확인.


## 2026-10-07-07 — chore(git): 임시 작업 폴더 제외

- 이유: 임시 빌드와 측정 산출물의 커밋 혼입 방지.
- 변경: 루트 /.tmp/ 제외. 6bc4678을 soft reset한 뒤 구현 요건별 재구성하여 임시 산출물을 새 커밋 이력에서 제외. 기존 커밋은 로컬 backup/6bc4678-before-split에 보존.
- 주요 파일: .gitignore.
- 검증: git ls-files .tmp 결과 0개, 제외 규칙·로컬 파일 보존 확인. .tmp·.gitignore·변경 이력을 제외한 최종 트리는 6bc4678과 동일. git diff --check 통과. 실행 중인 앱의 기본 출력 잠금으로 임시 출력 경로를 사용한 WPF 빌드 경고·오류 0. 행동 검증 재실행은 하지 않음.
- 상태: 구현 요건별 분할 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-06 — test(wpf): 저사양 PC 성능 측정 도구와 절차 추가

- 이유: 대상 PC에서 동일 조건의 성능 비교 준비.
- 변경: 앱 본체·WebView2 자손 CPU와 메모리 CSV, 요약·환경 JSON 기록. 구간별 측정 가이드 추가.
- 주요 파일: scripts/measure-popup-performance.ps1, docs/reviews/20261007_저사양_PC_VIDEO_측정_가이드.md.
- 검증: 로컬 PowerShell 대상 4초 측정·4개 샘플·파일 생성 확인. 실제 저사양·Horizon 측정 미실행.
- 상태: 구현 요건별 분할 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-05 — fix(wpf): VIDEO 모서리 좌표 및 드래그 표시 보완

- 이유: 모서리 돌출과 드래그 중 사라짐 보완.
- 변경: 물리 픽셀 영역에 대응하는 quarter-circle Geometry 사용. DPI 적용 후 재생성, 드래그 중 표시·위치 추적 유지, 이동 종료 시 위치만 갱신. VIDEO 불투명 창 유지.
- 주요 파일: popup-frameWork/Popup/Views/Windows/OpaqueWindowCorners.cs, docs/design/25_WPF_팝업_Header_외곽_UI_개선_TODO.md.
- 검증: 분할 전 드래그 숨김 제거 후 WPF 빌드 경고·오류 0. Horizon·다중 DPI·영상 CPU 실측 미실행.
- 상태: 구현 요건별 분할 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-04 — refactor(wpf): Footer 버튼 표시 옵션 이름 통일

- 이유: 버튼 표시 옵션을 실제 Footer 역할에 맞게 정리.
- 변경: ShowFooterButton으로 모델·DTO·Factory·Demo 옵션 변경. 기존 서버 showCloseButton JSON 수신 호환 유지.
- 주요 파일: popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs, popup-frameWork/Popup/Models/PopupOptions.cs, popup-frameWork/Popup/Dtos/PopupResponseDto.cs, popup-frameWork/Popup/Factories/PopupFactory.cs, popup-frameWork/Popup/Services/DemoPopupDataService.cs, popup-frameWork/Popup/DemoOptionsWindow.Fields.cs, popup-frameWork/Popup/Docs/POPUP_OPTION_GUIDE.md.
- 검증: 분할 전 행동 검증 798건 통과. 서버·웹 옵션 이름은 변경하지 않음.
- 상태: 구현 요건별 분할 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-03 — style(wpf): 팝업 외곽 테두리 제거 및 Radius 6 적용

- 이유: 공통 팝업 외곽 규격 통일.
- 변경: 외곽 테두리 0·Radius 6, Header 위쪽 Radius 6 적용. Fullscreen Radius 0과 Clip 계산 구조 유지.
- 주요 파일: popup-frameWork/Popup/Views/Windows/PopupWindow.xaml, popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs.
- 검증: 분할 전 새 창 크기·Clip 기준 행동 검증 798건 통과. 분할 커밋별 테스트는 미실행.
- 상태: 구현 요건별 분할 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-02 — feat(wpf): 검은 헤더와 고정 로고 적용

- 이유: 공통 헤더 외형 단순화.
- 변경: 검은 배경·흰 제목·높이 40과 고정 로고 Resource 적용. 상단 X 제거, Header 높이는 XAML 단일 기준 사용. 로고는 기존 웹 이미지 임시 사용.
- 주요 파일: popup-frameWork/Popup/Views/Windows/PopupWindow.xaml, popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs, popup-frameWork/Popup/Popup.csproj, popup-frameWork/Popup/Resources/HeaderLogo.png.
- 검증: 분할 전 WPF 빌드 경고·오류 0. 로고 최종 확정·실환경 표시 확인 미완료.
- 상태: 구현 요건별 분할 커밋에 포함. 원격 반영 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-07-01 — VIDEO 불투명 창 둥근 모서리를 Region 절단 + 모서리 레이어드 창으로 전환

- 이유: Horizon(VMware) 환경에서 DWM rounded corner가 동작하지 않고, 대안으로 시험한 CreateRoundRectRgn + SetWindowRgn은 픽셀 단위 경계라 곡선 계단이 남음(설계 25 2026-10-07 검증 결과). VIDEO 창 모서리 아래에는 영상이 오지 않고 항상 Header/본문 단색이라는 점을 이용해 AllowsTransparency=false를 유지하면서 일반 팝업과 같은 안티앨리어싱 곡선을 재현.
- 변경: Views/Windows/OpaqueWindowCorners 추가. 본 창 Region을 전체 사각형에서 네 모서리의 Radius 크기 정사각형만 뺀 직사각형 조합으로 설정하고, 그 자리에 본 창 소유의 per-pixel alpha HwndSource 4개(WS_EX_TOOLWINDOW·NOACTIVATE·TRANSPARENT·TOPMOST)를 띄워 같은 CornerRadius·테두리·배경의 WPF Border 모서리를 그림. WM_WINDOWPOSCHANGED에서 위치 추적·크기 변경 시에만 Region 재생성, DpiChanged에서 재생성, IsVisibleChanged로 표시 동기화, Closed에서 해제. SetWindowRgn 실패 시에만 HRGN 해제. PopupWindow는 0으로 바꾸기 전 PopupBodyBorder Radius를 기억해 FULLSCREEN 외 VIDEO/VIDEO+QUIZ에 적용하고, 위쪽 모서리 색은 ShowHeader에 따라 Header/본문 배경 사용. 기존 DWM rounded-corner 메서드·상수·PInvoke 제거. 설계 25에 방식·성능 판단·확인 항목 추가.
- 주요 파일: popup-frameWork/Popup/Views/Windows/OpaqueWindowCorners.cs, popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs, docs/design/25_WPF_팝업_Header_외곽_UI_개선_TODO.md.
- 검증: WPF 빌드 경고·오류 0, 행동 검증 798건 통과. 실제 화면의 모서리 품질, 드래그 중 모서리 추적, DPI·다중 모니터, Horizon 환경 표시, VIDEO 재생 CPU 실측 미실행.
- 상태: 로컬 반영, 미커밋. 반입본·배포 미갱신. 설계 25의 나머지 항목(Header 검은색·로고·ShowFooterButton·Radius 6 전환)은 미적용.

## 2026-10-06-10 — popupSample 전환 및 VIDEO 경량화 반입본 갱신

- 이유: 2026-10-06-06~09(출력 어셈블리 popupSample 전환, VIDEO 저사양 PC 부하 개선, DWM 둥근 모서리, 버퍼 막대 갱신 축소)를 20261006 폐쇄망 반입본에 포함.
- 변경: offline-export/20261006의 3-popup-frameWork에 a1d8a1e 이후 변경된 WPF 소스 9개, 4-docs에 설계 24와 변경 이력을 반영. MANIFEST-4-docs에 설계 24 추가, 반입 안내의 기준 커밋·변경 요약·실행 파일 이름(popupSample.exe) 갱신, 소스 SHA256·3/4번 TAR·통합 TGZ 및 체크섬 재생성. 서버·웹 묶음은 변경 없음. 이전 TGZ와 안내·체크섬은 Git 제외 검증 폴더에 백업.
- 주요 파일: offline-export/20261006/ (Git 제외), version-history/CHANGELOG.md.
- 검증: 3·4번 묶음 소스 145개와 저장소 파일 일치 확인. 새 3번 TAR만 새 폴더에 풀고 6-offline-packages의 NuGet만으로 build-wpf-offline.ps1 실행해 외부 feed 없이 restore·win-x64 self-contained publish 성공(popupSample.exe 생성). 통합 TGZ를 새 폴더에 풀어 개별 TAR SHA256과 추출 소스 SHA256 대조. 게시본 실행, 폐쇄망 PC 실행·배포 미실행.
- 상태: 반입본 갱신·검증 완료. 이 변경 이력 항목은 main 커밋·푸시 대상이며 완료 여부는 Git 이력으로 확인. 폐쇄망 PC 반입·배포 미실행.

## 2026-10-06-09 — VIDEO 버퍼 막대 갱신 축소 (렌더링 진단 로그는 측정 후 제거)

- 이유: 저사양 PC CPU 측정값이 WPF 소프트웨어 렌더링(원격 데스크톱·가상머신·오래된 드라이버) 상태에서 나온 것인지 구분할 근거가 없음. HTML5 재생 중 모든 메시지마다 버퍼 막대 요소를 지우고 새로 만드는 부분 정리. 로딩·버퍼링·재생 상태별 CPU 점유율과 컨트롤바 표시 지연을 현장에서 수치로 확인할 필요.
- 변경(보완): Services/VideoPerformanceMonitor 추가. 영상 팝업 Loaded~Unloaded 동안 1초마다 스레드 풀에서 앱·영상 전용 WebView2 프로세스(CoreWebView2Environment.GetProcessInfos)·시스템 CPU를 작업 관리자 기준(전체 코어 대비 %)으로 샘플링하고, 같은 시점에 Input 우선순위 작업의 UI 스레드 실행 지연을 측정. 상태(loading/buffering/playing/paused/idle/error/youtube)가 바뀌거나 30초가 지나면 구간별 CPU 평균/최대와 UI 지연 p50/p95/max를 render 로그에 기록. 숨겨진 컨트롤바를 마우스로 다시 띄운 경우 OS 입력 시각부터 다음 렌더 프레임까지의 지연을 기록.
- 변경: Services/RenderDiagnostics 추가. 단일 인스턴스 확정 후 `%LOCALAPPDATA%\Popup\logs\render-yyyyMMdd.log`에 RenderCapability Tier·원격 세션 여부·ProcessRenderMode를 기록하고 TierChanged 시 다시 기록. 영상이 열리면 엔진(MediaElement/WebView2-HTML5/WebView2-YouTube), 원본 해상도(HTML5는 메시지에 videoWidth/videoHeight 추가, YouTube는 0x0), 표시 영역 크기를 기록. 버퍼 구간·길이가 바뀐 경우에만 DrawBufferedTrack을 호출하고, 기존 Rectangle을 재사용하며 남는 막대만 제거.
- 변경(제거): 로컬 측정을 마친 뒤 진단 코드 전체 제거. RenderDiagnostics.cs·VideoPerformanceMonitor.cs 삭제, App 시작 시 호출, 영상 열림 로그 호출, HTML5 메시지의 videoWidth/videoHeight, 컨트롤바 표시 지연 측정용 래퍼를 되돌림. 버퍼 막대 갱신 축소(구간·길이 변경 시에만 다시 그리고 Rectangle 재사용)만 유지.
- 주요 파일: popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs (진단 단계에서 Services/RenderDiagnostics.cs, Services/VideoPerformanceMonitor.cs, App.xaml.cs를 수정했다가 제거).
- 검증: 진단 코드 포함 상태와 제거 후 모두 WPF 빌드 경고·오류 0, 행동 검증 798건 통과(실행 중인 popupSample.exe가 기본 출력 파일을 잠그고 있어 임시 출력 폴더로 빌드·실행). 진단 코드 포함 상태의 로컬 MediaElement 재생 로그(16코어, Tier 2, 592x252 영상): playing 구간 app CPU 평균 0.4~2.4%(최대 5.9%), system 4.0~11.7%, UI 지연 p95 23~36ms(최대 43ms). 컨트롤바 표시 지연은 모두 0ms로 기록되어 측정 방식의 신뢰성이 낮았음. 버퍼 막대 표시, HTML5·YouTube 경로, 저사양 PC CPU 실측 미실행.
- 상태: 로컬 반영. main 커밋·푸시 대상이며 완료 여부는 Git 이력으로 확인. 반입본·배포 미갱신. 측정 결과 파일 `%LOCALAPPDATA%\Popup\logs\render-20261006.log`는 로컬에 남아 있음.

## 2026-10-06-08 — VIDEO 불투명 창 둥근 모서리 DWM 적용

- 이유: 2026-10-06-06에서 CPU 부하 때문에 VIDEO 창을 불투명 창으로 바꾸면서 둥근 모서리가 사라짐. WPF Clip이나 레이어드 창을 다시 쓰지 않고, 영상 프레임마다 CPU 작업이 늘지 않는 방식으로 외형을 복원.
- 변경: VIDEO/VIDEO+QUIZ 창(FULLSCREEN 제외)의 SourceInitialized에서 DwmSetWindowAttribute(DWMWA_WINDOW_CORNER_PREFERENCE=ROUND)를 적용. DWM이 GPU 합성 단계에서 모서리를 자르므로 WPF 렌더링은 변하지 않음. 적용에 성공하면 모서리에서 끊기는 WPF 1px 테두리를 0으로 바꾸고, 같은 색(#E5E7EB)을 DWMWA_BORDER_COLOR로 지정. 속성을 지원하지 않는 OS(Windows 10 등)는 실패 HRESULT를 받아 기존 직각 창과 1px 테두리를 유지.
- 주요 파일: popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs.
- 검증: WPF 빌드 경고·오류 0(실행 중인 popupSample.exe가 기본 출력 파일을 잠그고 있어 임시 출력 폴더로 빌드). 실제 화면의 모서리·테두리 확인, Windows 10 fallback 확인, 저사양 PC CPU 실측, 행동 검증 미실행.
- 상태: 로컬 반영. main 커밋·푸시 대상이며 완료 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-06-07 — WPF 출력 어셈블리 이름 popupSample 전환

- 이유: WPF 실행 파일 이름을 popupSample로 바꾸려면 출력 어셈블리 이름과 XAML ResourceDictionary pack URI의 어셈블리 이름이 같아야 함. 다르면 공통 스타일 로드에 실패해 팝업 화면 생성 중 예외가 발생.
- 변경: Popup.csproj에 AssemblyName=popupSample 추가. PopupWindow·TextPopupView·ImagePopupView·VideoPopupView·SurveyPopupView XAML과 PopupAlert.cs의 `/Popup;component/` 참조를 `/popupSample;component/`로 변경. 루트 네임스페이스(Popup.*)와 포함 리소스 LogicalName(Popup.appsettings.json, Popup.DemoMedia.*)은 명시 값이라 유지.
- 주요 파일: popup-frameWork/Popup/Popup.csproj, Views/Windows/PopupWindow.xaml, Views/Windows/PopupAlert.cs, Views/Contents/{Text,Image,Video,Survey}PopupView.xaml.
- 검증: WPF 빌드 경고·오류 0, popupSample.exe/.dll 생성 확인. `--demo` 실행과 POPUP_DEV_USER_ID 지정 일반 실행 모두 15초 이상 종료 없이 유지. 행동 검증 798건·복구 122건 통과. 19:03~19:04 이벤트 로그의 Popup.dll 비정상 종료(0xe0434352, 스택 없음)는 원인 스택을 확보하지 못해 이번 변경과의 직접 관련은 미확인. 스크립트에는 Popup.exe 참조가 없으나 README·설계 문서의 `Popup.exe` 표기는 미갱신.
- 상태: 로컬 반영·검증 완료. main 커밋·푸시 대상이며 완료 여부는 Git 이력으로 확인. 반입본·배포 미갱신.

## 2026-10-06-06 — VIDEO 저사양 PC 렌더링 부하 개선

- 이유: 저사양 PC에서 영상 팝업 재생 중 CPU 약 90%, 일시정지 중 약 80%가 관찰됨. 현장 비교에서 무한 로딩 애니메이션, 영상 부모 Border의 DropShadowEffect, 레이어드(AllowsTransparency) 창이 주요 부하 요인으로 확인되어 설계 24로 정리하고 기능 유지 범위에서 반영.
- 변경: 설계 24(현장 비교 결과·수정 TODO) 작성. VideoPopupView의 Loaded 트리거 RepeatBehavior=Forever 회전 애니메이션을 제거하고 SetLoadingAnimation 단일 지점에서 로딩·버퍼링 동안만 실행. 안내 닫기·재생 차단·오류·일시정지·재생 종료·Unloaded에서 clock 제거, 중복 시작 방지. PopupWindow는 VIDEO/VIDEO+QUIZ 창만 핸들 생성 전에 AllowsTransparency=false, 흰 배경, 그림자 여백·DropShadowEffect·둥근 모서리 제거(1px 테두리 유지). 다른 팝업 유형·배경 오버레이·전체화면 창은 변경 없음. 장식용 그림자 대안은 실측 후 결정하도록 보류.
- 주요 파일: popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml/.cs, popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs, docs/design/24_VIDEO_저사양_PC_CPU_개선_TODO.md, Popup.BehaviorTests/Program.cs(Git 제외 검증 프로젝트).
- 검증: WPF 빌드 경고·오류 0. 행동 검증 798건 통과(신규 23건: 유형별 창 불투명·그림자 정책, 로딩/재버퍼링/일시정지/재생 차단/오류/Unloaded별 애니메이션 clock 유무). 복구 122건·HTML5 bridge 89건 통과. 기준 커밋에 임시 테스트 코드(OpenSimpleVideoTest 등)가 없음을 확인. 저사양 PC CPU 실측, 불투명 창 외형·드래그·다중 모니터/DPI·WebView2 표시의 실제 화면 확인 미실행.
- 상태: 로컬 구현·자동 검증 완료. main 커밋·푸시 대상이며 완료 여부는 Git 이력으로 확인. 반입본 갱신·배포 미실행.

## 2026-10-06-05 — Demo 옵션 및 IMAGE 화면 정책 반입본 갱신

- 이유: Demo 관리 화면·옵션 편집·JSON 복사와 IMAGE 작업 영역 90% 정책을 최신 폐쇄망 반입본에 포함.
- 변경: offline-export/20261006의 서버·웹·WPF·문서 소스를 현재 수정분으로 갱신하고 신규 Demo 설정 파일 3개 포함. 반입 안내·manifest·소스 SHA256·TAR/TGZ 및 체크섬 재생성. 이전 TGZ는 Git 제외 검증 폴더에 백업. NuGet/SDK는 기존 반입본 사용, 개인 MockSso 실행 설정과 검증 프로젝트·실행 산출물은 제외.
- 주요 파일: offline-export/20261006/ (Git 제외), version-history/CHANGELOG.md 및 2026-10-06-03/04의 코드·문서.
- 검증: 반입 소스 파일별 SHA256 일치 확인, 반입본만 새 폴더에 복사해 외부 feed 없이 restore·win-x64 self-contained publish 성공. TAR/TGZ 목록·실행 산출물 제외 및 추출 파일 SHA256 검증 완료. 기존 구현 검증은 WPF 775건·서버 85건·브라우저 27건 및 웹 type-check/build 통과.
- 상태: 반입본 갱신·검증 완료. main 커밋·푸시 대상이며 완료 여부는 Git 이력으로 확인. 폐쇄망 PC 실행·배포 미실행.

## 2026-10-06-04 — IMAGE 창 최대를 화면 작업 영역 기준으로 전환

- 이유: IMAGE 창에 고정 최대값 1200×900이 먼저 적용되어 큰 디스플레이에서 지정 크기보다 작게 표시되는 문제 개선.
- 변경: IMAGE(ORIGINAL 포함)의 일반 창 최대를 현재 모니터 작업 영역 너비·높이의 90%로 계산하고 고정 maximumWidth/maximumHeight 값을 상한으로 사용하지 않음. 최소는 화면 상한 이하로 보정. FIT_TO_IMAGE 지정 이미지 픽셀/DIP 크기를 유지하고 중앙 Clip, ADAPTIVE 비율 유지 표시, ORIGINAL 왼쪽 위 Clip, FULLSCREEN 전체 모니터 우선 유지. 모니터/작업 영역/DPI 변경 시 기존 이미지 추천 크기도 새 화면 상한으로 재적용. 다른 유형의 기존 최대값 정책 유지.
- 변경: Demo 이미지 고정 최대 입력 제거와 화면 정책 안내, 웹 미리보기/실제 크기 모달의 동일 90% 제한 및 ORIGINAL 크기 입력의 고정 최대 제약 제거. 서버/웹/Demo IMAGE 최소가 사용하지 않는 고정 최대보다 큰 경우의 비교 검증 제거(저장 컬럼의 유한 양수 검증 유지). 인터페이스 v3.6 MD/Word/PDF·설계 23·옵션 가이드 갱신.
- 주요 파일: PopupWindow.xaml.cs, DemoOptionsWindow.cs/.Fields.cs, imagePreviewLayout.ts, PopupPreview.tsx, PopupEditorDialog.tsx, PopupService.java, PopupAdminQuestionsTest.java, scripts/verify-image-preview*, 인터페이스 v3.6 및 IMAGE 문서.
- 검증: WPF 빌드 경고·오류 0, 행동 검증 775건 통과(고정 최대 무시·작업 영역 90%·4K 상한·ORIGINAL 및 최소 상한 보정·다른 유형 회귀 포함). 서버 core/API 85건 통과. 브라우저 IMAGE 검증 27건·웹 type-check/build 통과(기존 lint/runtimeConfig 경고 존재). 인터페이스 Word 갱신·PDF 내보내기 및 git diff --check 완료. 물리 다중 모니터/DPI 전환·폐쇄망 실행 미실행.
- 상태: 로컬 구현·검증 완료. DB 구조·저장 데이터 수정·배포 미실행. 반입본 갱신과 커밋·푸시 후속 결과는 2026-10-06-05 및 Git 이력 참조.

## 2026-10-06-03 — Demo 관리 화면·옵션 편집 및 요청·응답 JSON 복사

- 이유: 누적된 유형별 옵션과 실행 버튼을 정리하고 전송 결과 JSON의 확인·복사 편의 개선.
- 변경: 전체 실행·상태 초기화 상단 배치, 샘플 선택·실행·옵션 편집·선택 옵션 기본값 복원 분리. 설정창에서 공통 창/콘텐츠/문항·선택지를 편집하며 크기·비율·위치·표시 영역·숨김·완료 조건·푸터 링크·Overlay·폰트, 텍스트 문구, 이미지 표시 크기/비율, 영상 재생, 문항·선택지 문구/배치/필수·배점/정답 등을 지원. 비활성 옵션의 입력 검증 제외, 유한 숫자·범위·최소/최대·푸터 URL 검증, 설정 취소 시 원본 보존. 샘플별 편집 값을 실제 표시와 게이트웨이 결과 검증에 함께 적용하고 상태 초기화 후에도 유지(앱 종료 시 초기화).
- 변경: 결과 요약·점수·JSON 상세 구분. 결과 한 건당 로그 요약 한 줄 표시, 선택한 과거 결과의 Request/Response JSON을 들여쓰기해 표시. 읽기 전용 텍스트 선택·Ctrl+C 및 요청/응답별 복사 버튼 제공, 빈 상세 복사 비활성화와 클립보드 사용 실패 안내. 로그 초기화 시 JSON 상세·복사 상태·점수 초기화. Demo 설정 코드를 별도 partial 파일로 분리하고 목록 로딩 중 재진입 방지.
- 주요 파일: popup-frameWork/Popup/DemoWindow.xaml, DemoWindow.xaml.cs, DemoWindow.Settings.cs, DemoOptionsWindow.cs, DemoOptionsWindow.Fields.cs, Services/DemoPopupGateway.cs, popup-frameWork/README.md.
- 검증: WPF 빌드 경고·오류 0. 로컬 행동 검증 765건 통과. 기존 회귀, 결과 선택·JSON 보존·복사 버튼 상태·초기화, 두 화면 크기의 7개 샘플 배치, 모든 샘플 설정창/탭 배치, 편집 취소 원본 보존·실제 Factory 적용·영상 완료 비율의 게이트웨이 검증·상태 초기화 후 옵션 유지 검증. 렌더링 이미지 확인. 실제 시스템 클립보드 쓰기는 코드 검토 범위이며 자동 검증에서 실행하지 않음.
- 상태: 로컬 구현·검증 완료. 반입본 갱신과 커밋·푸시 후속 결과는 2026-10-06-05 및 Git 이력 참조. 배포 미실행. 로컬 검증 프로젝트는 기존 Git 제외 정책 유지.

## 2026-10-06-02 — IMAGE DB 전환 확인 및 폐쇄망 반입본 생성

- 이유: IMAGE v3.6 구현분의 개발 DB 정합성 확인과 최신 소스·문서의 폐쇄망 반입 준비.
- 변경: 로컬 OracleServiceXE 시작, 로컬 POPUP 및 원격 개발 DB zero-rule에서 전환 계획·원문 백업 생성 후 전환 SQL 실행·검증·COMMIT. 두 DB 모두 IMAGE 0행으로 UPDATE 0행. Gradle 전환 도구의 상대 출력 경로를 서버 루트 기준으로 고정. 20261006 반입본은 서버·웹 변경분, WPF/MockSso 소스와 기존 영상 교체분, 최신 문서의 4개 TAR 및 통합 TGZ로 구성. NuGet·SDK는 기존 반입본 사용, 개인 launchSettings와 검증 하네스·빌드 산출물 제외.
- 주요 파일: db/oracle/11_IMAGE_CONTRACT_TRANSITION.md, db/oracle/README.md, 설계 23, service/core/build.gradle.kts, offline-export/20261006/ (Git 제외), version-history/CHANGELOG.md.
- 검증: 두 DB 계획 생성·전환 SQL·COMMIT 성공, IMAGE 행 수 각각 0 확인. 반입본 소스만 새 폴더에 복사해 외부 feed 없이 restore·win-x64 self-contained publish 성공. Gradle 상대 출력 경로 검증 성공. TAR/TGZ 목록·실행 산출물 제외·영상 원본 SHA256 일치 및 압축 SHA256 검증 완료.
- 상태: DB 전환 확인 완료. 반입본 생성·검증 완료. 구현 커밋 6cb656e main 푸시 완료. 검증 결과 기록 보완은 후속 커밋에 포함. 배포·실제 IMAGE 저장/API 연계·물리 다중 모니터·폐쇄망 실행 미실행. MockSso 개인 실행 설정은 Git 제외 유지.
## 2026-10-06-01 — IMAGE 단일 크기 계약 및 비율 옵션 구현

- 이유: 설계 23의 창 우선/이미지 우선 구분, 비율 잠금, 최대 창 초과 Clip, 하단 설명 계약 반영.
- 변경: 일반 IMAGE 외부 크기를 content.width/height 한 쌍으로 통일하고 FIT_TO_IMAGE 전용 keepAspectRatio(기본 true)를 추가. 웹 모드별 라벨·비율 양방향 연동·독립 입력·왜곡 안내 및 미리보기 반영. WPF는 고정 시 너비 우선 원본 비율 정규화, 해제 시 지정 크기·누락 축 원본 DIP 사용, 최대 초과 시 표시 크기 유지/중앙 Clip. 창 계산은 제목·설명 측정, 표시 중인 헤더/푸터 행과 실제 여백/Border를 합산. 설명 하단 통일·30% 제한 스크롤, 빈 제목/설명 간격 제거, 모니터·작업 영역·DPI 재계산. ADAPTIVE 원본 초과 확대 제한 및 ORIGINAL/FULLSCREEN 계약 유지.
- 변경: 서버 DTO의 일반 IMAGE 최상위 크기 생략, 새 입력의 구 필드·FILL·중복 크기 지시·비율 모드·크기 검증, 기존 저장 행의 새 응답 변환. FILL 분기와 설명 배치/비율 계약 제거. Oracle 11g용 대상 조회 및 원문 백업·전환/복원 SQL 생성 도구 준비(SELECT만 실행하는 도구, 원문 비교·행 잠금·오류 시 ROLLBACK, 자동 COMMIT 없음). 최초 구현 검증 시 DB 미실행, 후속 적용 결과는 2026-10-06-02 참조.
- 주요 파일: PopupEditorDialog.tsx, PopupPreview.tsx, imagePreviewLayout.ts, ImagePopupContentDto.cs, PopupFactory.cs, ImagePopupView.xaml/.cs, PopupWindow.xaml.cs, PopupContentAssembler.java, PopupService.java, ImageContractMigration.java, db/oracle/11_IMAGE_CONTRACT_TRANSITION.md, 설계 23, 인터페이스 v3.6 Markdown/JSON/Word/PDF 및 가이드.
- 검증: WPF 빌드 경고·오류 0 및 로컬 행동 검증 699건, 서버 core 55건/API 29건(총 84건), headless Edge IMAGE 표시 23건 통과. 웹 type-check·build 성공(기존 lint/runtimeConfig 경고 존재). Word 목차 갱신·PDF 내보내기 완료. git diff --check 통과. 원격 DB·실제 API 저장 클릭·물리 다중 모니터/DPI 전환·폐쇄망 실행은 미실행.
- 상태: 로컬 구현·자동 검증 완료, 미커밋. DB 전환·반입·커밋·푸시 후속 결과는 2026-10-06-02 및 Git 이력 참조. 배포 미실행. 기존 영상/MockSso 및 반입 패키지 변경 이력 보존. WPF 로컬 검증 프로젝트는 기존 Git 제외 정책 유지.

## 2026-10-05-01 — IMAGE 크기 모드 단순화 구현 TODO

- 이유: 창 기준과 이미지 기준 표시를 명확히 구분하고 FIT_TO_IMAGE의 불필요한 여백·설명 배치·최소/최대 계산 정책을 정리.
- 변경: ADAPTIVE/FIT_TO_IMAGE 두 일반 모드, FILL 제거, 설명 선택 및 하단 통일, 모드별 크기 입력 분리(ADAPTIVE는 창/FIT_TO_IMAGE는 이미지), 표시 크기·비율 잠금, 등록·서버·WPF 크기 검증, 최소 크기 예외 여백, 최대 제한 시 이미지 자동 축소 없이 잘림, 기존 데이터 전환 및 회귀 검증 TODO 작성. FULLSCREEN/ORIGINAL 유지 및 서로 다른 크기 옵션 계층 명시.
- 주요 파일: docs/design/23_IMAGE_크기모드_단순화_TODO.md.
- 변경(최종): IMAGE 응답 크기를 content.width/height로 통일하고 수신 시 내부 창/이미지 크기로 변환하도록 명시. FIT_TO_IMAGE 전용 keepAspectRatio(기본 true), 고정 시 비율 연동·해제 시 지정 크기와 왜곡 허용, 최대 창 초과 시 자동 축소 없는 Clip, JSON 예시·기존 필드 전환·검증 항목으로 설계 23 재정리. 별도 stretch ENUM은 추가하지 않으며 DB 컬럼 통합은 전제하지 않음.
- 검증: 현행 ImagePopupView·PopupWindow·PopupFactory·관리자 편집기 및 설계 15 대조, 문서 diff 점검. 제품 코드 미변경으로 빌드·런타임 테스트·DB 전환 미실행.
- 상태: TODO 문서 커밋 대상. 구현·원격 푸시·배포 미실행. 커밋 여부는 Git 이력으로 확인.

## 2026-10-03-18 — 폐쇄망 반입 패키지 20261003 생성

- 이유: 최신 WPF·웹 UI, Demo 문항, VIDEO 및 백엔드 전달 정의서를 폐쇄망 반입용 소스로 정리.
- 변경: 기존 서버/웹 기준 커밋 대비 변경분, WPF 소스 및 MockSso, 최신 문서를 4개 묶음과 오늘자 TGZ로 구성. 기존 폐쇄망 의존성 반입본을 사용하므로 최종 TGZ에서 6-offline-packages와 해당 manifest·체크섬 항목 제외. 개발용 로컬 검증 프로젝트·캐시·별도 실행 설정·빌드 산출물 제외. 20260930 이후 삭제 목록과 manifest·SHA256 제공. 브라우저 끝부분 탐색 시 처음부터 재생되는 Demo 영상 이슈에 대해 libx264/yuv420p/High/AAC/faststart 재인코딩본으로 Media/demo-video.mp4 교체.
- 주요 파일: offline-export/20261003의 반입 패키지 및 README-IMPORT.md, MANIFEST, SHA256SUMS.txt, DELETE-SINCE-20260930.txt.
- 검증: 반입 파일만 새 폴더에 복사해 외부 feed 없이 restore·win-x64 self-contained publish 성공. 재인코딩 영상 전체 디코딩 오류 없음. headless Edge 중간/끝부분/되감기 탐색 4곳 및 끝부분 재생 확인(96.708초에서 97.008초로 진행, 오류 없음). TAR/TGZ 파일 목록 및 SHA256 확인. 기존 코드 검증 결과는 해당 변경 이력 참조.
- 상태: 로컬 반입 패키지 생성 완료. NuGet은 기존 반입본 사용, 이번 TGZ에 포함하지 않음. 패키지·FFmpeg 도구·로컬 검증은 Git 제외, 영상 소스 및 변경 이력 미커밋. 폐쇄망 PC 설치·실행·실제 API 연계 미실행.

## 2026-10-03-17 — 백엔드 전달용 유형별 JSON 및 필수값 누락 점검

- 이유: 백엔드 연동 시 실제 수신 기본값과 계약상 필수값을 구분하고 누락으로 인한 결과 전송·필수 응답·채점 오류를 예방.
- 변경: TEXT/IMAGE/VIDEO/SURVEY/QUIZ/VIDEO+QUIZ 전체 항목 예시 및 6종 Envelope JSON 추가. WPF DTO·Factory·결과 대기열·채점기와 Java 저장 검증을 대조해 필수값, 생략/null 차이, ID 양수/중복, isScored·passingScore 누락, 결과 status 미검증을 명시. 최소 정의서에서 예시/점검표 연결. 기존 v3.5 DOCX/PDF 갱신.
- 주요 파일: docs/interfaces/POPUP_INTERFACE_SPEC.md, WPF_POPUP_MINIMAL_SPEC.md, examples/WPF-01-popup-types.json, WPF_Popup_API_Interface_v3.5.docx/.pdf.
- 검증: 실제 C# DTO/QuizGrader를 링크한 로컬 제외 프로젝트 58건 통과(6종 JSON·ID/옵션/레이아웃·100점 정답/미응답·0점 통과 누락 재현·null 처리). Word 목차·페이지 갱신 및 PDF 52쪽 생성. 미디어 URL은 형식 예시이며 실제 원격 자원 재생/API 연동은 미실행.
- 상태: 문서 검증 완료, main 커밋·푸시 대상으로 확정. 개발용 로컬 테스트와 별도 MockSso 실행 설정은 Git 반영 제외. 제품 코드·수신 검증·서버 저장 로직 변경 없음. 필수값 보완 대상은 정의서 6.4절 TODO로 기록.

## 2026-10-03-16 — 문서·인터페이스 정의서 정합성 점검 및 통합 반영

- 이유: VIDEO·Survey·Quiz·웹 미리보기 수정분을 문서와 대조하고 커밋 가능한 최종 결과물로 정리.
- 변경: 인터페이스 v3.5에서 결합 화면의 영상/문항 Scroll과 하단 고정 제출 영역을 구분하고 공통 Footer의 제출 우선 동작·Row/Chip 표시·필수 진행 상태 명시. JSON 필드·ENUM·응답/점수 계약은 유지. 설계 20을 최종 무채색 UI 기준으로 통합하고 가이드·README의 오래된 스크롤 설명 보완. Word 생성기의 관리자 미리보기 부록 보완, DOCX 목차/페이지 갱신 및 PDF 43쪽 재생성. 앞선 변경 상태는 각 작업 시점의 기록이며 통합 반영은 Git 이력으로 확인한다.
- 주요 파일: 인터페이스 Markdown/최소 범위/DOCX/PDF, Word 생성기, 설계 19~22·WPF/웹 가이드, 앞선 VIDEO·Survey·Demo·웹 코드 및 검증 프로젝트 Git 제외 정책.
- 검증: WPF 최종 빌드 경고·오류 0, WPF 582건·HTML5 89건 재검증 통과. 웹 타입/production 빌드·변경 파일 lint·headless Edge 40건 통과 결과 유지. DOCX 실제 텍스트에 수정 내용 포함 확인, Word PDF 43쪽 생성. git diff --check 및 원격 main 동기화 확인. 로컬 검증 프로젝트·하네스 및 기존 별도 MockSso 실행 설정은 커밋 대상에서 제외.
- 상태: 검증 완료, main 통합 커밋·푸시 대상 확정. 실행 파일/dist 반입 패키지·배포 갱신 없음. 실제 물리 입력·DPI·원격 API·관리자 로그인 검증은 미실행으로 유지.

## 2026-10-03-15 — 웹 Survey·Quiz 미리보기 WPF UI 정합성 반영

- 이유: 관리자 웹 미리보기의 기본 Radio/Checkbox·스크롤 내부 제출 영역을 최종 WPF Survey·Quiz UI와 동일한 시각·동작 규칙으로 구성.
- 변경: SurveyPreview 공통 컴포넌트·무채색 토큰, 세로 전체 폭 Row/우측 Path·가로 공통 Chip·선택 높이 안정화·TextArea·고정 Footer·필수 진행 문구·진회색 Submit 적용. native 입력·Space/Enter·영상 완료 기준 잠금/해금 유지. WPF Demo SURVEY 6/QUIZ 5문항을 예제 전환으로 제공하며 원본 편집 데이터에 저장하지 않음. 응답·채점은 미리보기 로컬 상태에만 반영, API·서버·Payload 변경 없음.
- 주요 파일: PopupPreview.tsx, SurveyPreview.tsx, popupDemoQuestions.ts, 웹 README·설계 22. 검증 하네스·PNG Git 제외 유지.
- 검증: 웹 타입 검사·production 빌드 통과, 변경 세 파일 lint 경고·오류 없음. headless Edge 브라우저 40건 통과: native 선택/키보드·필수 응답·100점 채점·영상 해금·원본 데이터 불변·Footer 고정·버튼 색상·좁은 폭/긴 문장·크기 안정성. PNG 시각 확인. 기존 전체 프로젝트 lint 및 runtime config deprecation 경고 유지. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시·미배포. 실제 관리자 로그인·API 저장·물리 입력·DPI 검증 미실행. dist 반입 패키지 갱신 없음.

## 2026-10-03-14 — Demo Survey·Quiz Q&A 조합 확장

- 이유: 가로·세로 단일/복수 선택과 짧은/긴 보기의 UI를 세 Demo에서 충분히 확인할 수 있도록 사례 확장.
- 변경: SURVEY 6문항에 세로/가로 복수 선택·짧은/긴 가로 단일 선택 추가. QUIZ 5문항에 가로 단일·세로 복수·선택 주관식 추가, 객관식 4문항 각 25점·총점/통과점수 100 구성. 짧은 한글·긴 한글·긴 영문·공백 없는 문자열 혼합. VIDEO+QUIZ는 확장된 QUIZ를 복제하고 80% 시청 안내 추가. 기존 문항/선택지 ID·데이터 계약·채점/응답 로직 유지.
- 주요 파일: DemoPopupDataService.cs, 설계 21 Demo Q&A. 로컬 검증 소스 Git 제외 유지.
- 검증: WPF 빌드 경고·오류 0, WPF 582건 통과. 세 Demo의 네 조합·주관식·ID 중복 없음, 정답 100점 통과 및 한 문항 오답 75점 미통과, 기존 제출·영상 해금·응답 수집 회귀 확인. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 실제 Demo 물리 입력·다양한 모니터 확인 미실행. 원격 API·배포 갱신 없음.

## 2026-10-03-13 — MultipleChoice Row/Chip 스타일 분기 명확화

- 이유: 세로형 복수선택의 전체 폭 Outline Row 정책과 가로형 Chip 정책을 명시하고 긴 문장 렌더링 정합성 확인.
- 변경: SurveyCheckBoxStyle을 SurveyCheckBoxRowStyle로 명확히 명명하고 HorizontalOptions 분기에서 참조. 공통 Row 컨트롤·Template Border에 Stretch 명시, SingleChoice와 동일 Path·Padding·상태 유지. 기존 Margin·CheckBox 동작·응답 수집·채점·Payload 유지.
- 주요 파일: SurveyStyles.xaml, SurveyPopupView.xaml.cs, 설계 20. 로컬 검증 소스 Git 제외 유지.
- 검증: WPF 빌드 경고·오류 0, WPF 555건 통과. Factory 경로에서 복수선택 VERTICAL DTO의 짧은/긴 문장 전체 폭·Border Stretch·700/380/280 폭 Wrap·체크 중앙/비중첩·선택 높이·모든 OPTION_ID 수집 확인. 세로 복수선택 PNG 생성·시각 확인. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 실제 물리 입력·원격 API 검증 미실행. Demo 원본 배치 데이터·배포 변경 없음.

## 2026-10-03-12 — Survey·Quiz 가로형 복수선택 Chip 시각 통일

- 이유: 가로형 복수선택에 남아 있던 기존 체크박스 Indicator를 제거하고 단일선택 Chip과 시각 규칙 통일.
- 변경: SurveyOptionChipStyle 공통 ToggleButton Template을 RadioButton·CheckBox에서 공유. 복수선택 사각 Indicator·문자 체크 제거, 기존 Chip의 Selected/Hover/Pressed/Focus/Disabled 상태 유지. MaxWidth 계산에서 가로형 CheckBox 아이콘 폭 32 차감 제거. 세로형 우측 Path·단일/복수 선택·필수 검증·점수·Payload 유지.
- 주요 파일: SurveyStyles.xaml, SurveyPopupView.xaml.cs, 설계 20·설문 안내. 검증 소스 Git 제외 유지.
- 검증: WPF 빌드 경고·오류 0, WPF 524건 통과. Demo QUIZ·VIDEO+QUIZ의 Factory 경로에서 기본 glyph 제거·700/280 폭 긴 문장·복수 선택 및 원래 OPTION_ID 수집 확인. QUIZ PNG 생성·시각 확인. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 실제 물리 입력·원격 API 검증 미실행. 배포 갱신 없음.

## 2026-10-03-11 — Survey Submit 버튼 진회색 톤다운

- 이유: Submit의 과한 near-black 대비를 낮추고 설문 UI에 어울리는 무채색 CTA로 조정.
- 변경: SurveyButtonBackgroundBrush #4A4A4F, SurveySubmitHoverBrush #3D3D42, SurveySubmitPressedBrush #303035 적용. 흰 텍스트·SemiBold·Disabled·Focus·버튼 크기/Padding/Radius 유지. Header 닫기는 기존 투명 스타일 유지. 선택지·응답·검증·채점·Payload 변경 없음.
- 주요 파일: SurveyStyles.xaml, 설계 20·설문 안내. Git 제외 로컬 검증 코드 보완.
- 검증: WPF 빌드 경고·오류 0, WPF 496건 통과. 반복 Hover/Pressed/Disabled 전환·Enabled 복귀·Focus 및 크기 안정성 검증. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 물리 입력·모니터 대비 확인 미실행. 검증 프로젝트 Git 제외 유지, 배포 갱신 없음.

## 2026-10-03-10 — Survey 세로 선택지 Outline 및 우측 체크 Path

- 이유: Hover 이전에도 선택 영역을 구분하고, 무채색 체크 명도로 선택 상태를 전달하며 긴 문장 선택 시 레이아웃 흔들림 방지.
- 변경: 세로형 RadioButton·CheckBox 공통 Row Template에 고정 폭 28의 우측 체크 Path 적용. Normal White/#E5E5E5/#D4D4D4, Hover #F5F5F5/#D4D4D4/#A3A3A3, Selected #ECECEC/#AFAFAF/near-black 상태 적용. Padding 16/12·MinHeight 48·BorderThickness 1 유지, Focus는 border 색만 변경. 가로형 Chip Template 유지. 긴 텍스트 MaxWidth에서 체크 공간 확보하고 Normal/SemiBold 높이를 사전 측정해 선택 시 높이 변화 방지. 응답·필수 검증·점수·Payload 변경 없음.
- 주요 파일: SurveyStyles.xaml, SurveyPopupView.xaml.cs, 설계 20·README·설문 안내. 검증 소스는 Git 제외 유지.
- 검증: 최종 WPF 빌드 경고·오류 0, WPF 483건·HTML5 89건 통과. 756/380/280 폭의 체크 중앙·텍스트 비중첩·선택 크기·스크롤 안정성, Hover/Selected/Disabled 체크 명도, 단일/복수 선택·키보드·응답 ID·기존 채점/제출 회귀 확인. 기본·선택·좁은 창 렌더 PNG 확인. 추가 검증에서 발견한 SemiBold 줄바꿈 높이 변동을 수정하고 전체 재검증 통과. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 실제 물리 입력·스크린리더·DPI·원격 API 검증 미실행. 배포 갱신 없음.

## 2026-10-03-09 — Survey 가로·세로 옵션 간격 정합성 수정

- 이유: 가로형 옵션에 아래 Margin이 섞여 마지막 옵션과 세로 배치가 달라 보이고 마지막 오른쪽에 여백이 남는 문제 수정.
- 변경: 단일·복수 선택의 Margin 계산을 GetOptionMargin(horizontal, isLast)로 공통화. 가로형은 오른쪽 8px, 세로형은 아래 8px만 사용하고 마지막 항목은 Margin 0. 기존 스타일 높이·Padding·Selected BorderThickness·WrapPanel·MaxWidth 및 응답 로직 유지.
- 주요 파일: SurveyPopupView.xaml.cs, 설계 20. Git 제외 로컬 검증 코드 보완.
- 검증: WPF 빌드 경고·오류 0, WPF 416건 통과. 네 배치 조합의 동일 높이·실제 8px 간격·마지막 여백 제거, 이미지/설문 선택 전후 높이·BorderThickness 1, 좁은 폭 줄바꿈·선택 배타성·복수 선택·응답 OPTION_ID 검증. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 검증 프로젝트 Git 제외 유지. 실제 물리 입력·다중 행 간격의 주관적 시각 확인 미실행. 가로형 아래 Margin은 요구 규칙대로 0 유지.

## 2026-10-03-08 — Survey 무채색 테마 전환

- 이유: 최종 UI 구조를 유지하며 Survey·Quiz 상태 표현을 White/Gray/Near Black 명암 체계로 통일.
- 변경: Survey 전용 teal 제거. Card #F8F8F8·Hover #F1F1F1·Selected #EAEAEA/#AFAFAF·Focus #737373 적용. 번호·설명·진행 문구 muted gray, 활성 Submit near-black, Disabled 연회색 적용. 선택지·입력·스크롤바를 공통 리소스로 구성. 레이아웃·응답·필수 검증·점수·DTO·Payload 유지.
- 주요 파일: SurveyStyles.xaml, SurveyPopupView.xaml/.cs, PopupWindow.xaml, 설계 20·README·설문 안내.
- 검증: WPF 빌드 경고·오류 0, WPF 동작 362건·HTML5 89건 통과. 상태·긴 문장·좁은 창·고정 Footer·스크롤·Demo/DTO 왕복 회귀 및 렌더 PNG 확인. git diff --check 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 검증 프로젝트 Git 제외 유지. 물리 입력·스크린리더·DPI·실제 원격 API 검증 미실행. dist·배포 갱신 없음.

## 2026-10-03-07 — 설문 약한 그룹 카드 및 선택 Row/Chip 리디자인

- 이유: 비선택 상태의 세로 보기가 입력창처럼 보이는 형태를 정리하고, 문항 구분·선택 강조·키보드 포커스·고정 제출 영역을 동일한 시각 규칙으로 구성.
- 변경: #FAFBFB 배경·radius 11·border/shadow 없음·padding 20/20/20/18·간격 14의 약한 문항 그룹 복원, 문항 Divider 및 상단 설명 Divider 제거. 배경 없는 01 번호·Header 간격 16·입력 간격 14 적용. 세로 선택지는 비선택 배경/테두리를 투명하게 두고 선택 때만 공통 연한 teal 배경·soft teal border·teal text·SemiBold 표시. Chip은 매우 약한 기본 테두리와 흰 배경을 유지하며 동일 선택 토큰 사용. MinHeight 44·자동 높이·긴 한글/공백 없는 영문 Wrap 유지. Hover/Pressed/Focus/Disabled와 FocusVisualStyle 적용, disabled hover 제거·focus padding 보정. RadioButton IsChecked·GroupName·native 접근성·Space 및 Enter 선택 유지.
- 변경(입력/스크롤): TextArea 기본 테두리 약화·focus만 포인트 강조·padding 16/14·placeholder 유지. MinHeight 96 및 MaxHeight 180 이후 내부 스크롤 적용. Footer 진행 텍스트는 subdued gray, 버튼은 높이 46·radius 11 유지. VIDEO+QUIZ는 공통 Footer를 끈 경우에도 내부 제출 영역을 부모 ScrollViewer 밖 하단 Row로 옮겨 고정. 설문 최대폭 760 및 목록 Bottom 여백 20 적용. native ScrollContentPresenter/PART_Track/스크롤 명령을 유지하는 폭 8의 연한 ScrollBar/Thumb, 본문과 gap 10 적용. 스타일 색상·간격·Focus·카드 규칙은 SurveyStyles 공통 리소스로 분리. DTO·서버 모델·응답 저장·필수 검증·점수 계산·제출 JSON 변경 없음.
- 주요 파일: `SurveyStyles.xaml`, `SurveyPopupView.xaml/.cs`, `VideoQuizPopupView.cs`, `PopupWindow.xaml.cs`, 설계 20·README·설문/퀴즈 안내.
- 검증: .NET SDK 10.0.400 WPF 빌드 경고·오류 0, 로컬 WPF 동작 362건 및 HTML5 브리지 89건 통과. 기존 채점·답안·전송 JSON·Demo 회귀, API DTO JSON 왕복 후 Factory의 SURVEY 생성, 756/380/280 폭의 긴 영문·Chip·TextArea 경계, 상태 속성 주입, native 역할/SelectionItem·synthetic Space/Enter 선택·배타성, focus 높이 유지·disabled hover 제거, 실제 Thumb 폭 및 native Drag 이벤트, TextArea 내부 스크롤, 단독/결합 Footer 고정 검증 포함. 비선택·선택 완료·좁은 창 WPF PNG 생성·시각 확인. `git diff --check` 통과. 실패한 후속 검증은 native ScrollBar 명령을 거치도록 입력 주입을 보정하고 TextArea 높이 상한을 적용한 뒤 전체 재검증 통과.
- 상태: 로컬 반영, 미커밋·미푸시. 검증 프로젝트는 Git 제외 유지. PNG는 `.offline-verify/master-volume-build/bin/Popup.BehaviorTests/debug/survey-redesign-default.png`, `survey-redesign-selected.png`, `survey-redesign-narrow.png`. 실제 물리 클릭·Tab/키보드·휠/트랙 클릭·스크린리더·모니터 DPI·원격 API 조회/저장 검증은 미실행으로 상세 TODO에 유지. 기존 변경 유지, dist·반입 패키지·배포 갱신 없음.

## 2026-10-03-06 — 설문 문항 배경 제거 및 Divider 구분

- 이유: 문항을 감싸는 배경·라운드를 제거해 선택지 카드 중심으로 화면 밀도를 정리.
- 변경: 문항의 연회색 배경·CornerRadius·외곽 padding과 번호 배지 배경 제거. 문항 사이에만 1px Divider 및 위아래 합계 20px 간격 적용. 마지막 선택지 아래 여백을 제거해 문항 간 간격 중복 방지. 선택지의 포인트 색·카드 모양·선택/focus 상태는 유지하며 기본 높이 48→42, 세로 padding 12→9로 축소. focus padding도 보정해 높이 변화 방지. 긴 선택지는 자동 줄바꿈·높이 증가 유지. 주관식 입력 스타일과 답안·채점·제출 기능 유지.
- 주요 파일: `SurveyPopupView.xaml.cs`, `SurveyStyles.xaml`, 설계 20·README.
- 검증: WPF 빌드 경고·오류 0, 로컬 전용 WPF 동작 318건 통과. 기존 레이아웃 확인을 배경·라운드 제거 및 Divider·간격 기준으로 갱신. 실제 WPF 렌더 PNG를 재생성·시각 확인. `git diff --check` 통과. 물리 마우스·키보드 및 모니터 DPI 검증 미실행.
- 상태: 로컬 반영, 미커밋·미푸시. 검증 프로젝트 Git 제외 유지, 앞선 변경 유지. dist·반입 패키지 갱신 없음.

## 2026-10-03-05 — SURVEY·QUIZ 카드/Chip UI 및 필수 응답 진행 상태

- 이유: 긴 답변·가로형 짧은 보기·주관식 입력을 같은 시각 체계로 정리하고 필수 응답 완료 여부를 제출 전에 확인할 수 있도록 UI 개선.
- 변경: 설문 전용 스타일에서 틸 #0F766E를 선택·포커스·제출에 적용. 단일 선택은 RadioButton IsChecked·GroupName을 유지하며 원형/체크 아이콘 없이 전체 클릭 가능한 카드·가로 Choice Chip으로 렌더링. 배경·테두리·SemiBold로 선택 상태 구분, hover·focus·disabled 스타일 적용. 긴 문장의 줄바꿈·높이 증가·폭 방어·padding·줄 간격 반영. 복수 선택은 기존 CheckBox 기능 유지. 문항 테두리 제거·연한 배경·radius 14·padding 20·간격 20, 01 번호 배지·제목 25·문항 제목 16 적용. 주관식 radius 10·포인트 focus·placeholder 적용하며 안내를 답안으로 넣지 않음.
- 변경(제출): 기존 답안 수집 결과로 필수 완료/전체 수를 표시하고 미응답·공백·입력 삭제 및 영상 퀴즈 잠금에 맞춰 내부/공통 Footer 제출 버튼을 활성·비활성화. 높이 46·radius 11의 전용 제출 버튼 적용. 공통 Footer 사용 시 내부 안내·버튼 영역 숨김, Footer 높이는 Auto로 응답 상태·숨김 체크박스 줄바꿈에 대응. 기존 필수 응답 검증·점수 계산·제출 이벤트 데이터 구조 유지. 단일·복수 선택에서 Enter 선택 처리 및 자동화 이름 제공, 기존 native 접근성 역할·키보드 기능 유지.
- 주요 파일: `SurveyStyles.xaml`, `SurveyPopupView.xaml/.cs`, `PopupWindow.xaml/.cs`, `docs/design/20_SURVEY_QUIZ_UI_개선_TODO.md`, README·설문/퀴즈 안내. 로컬 Git 제외 검증 프로젝트에서 후속 UI 검증 추가.
- 검증: WPF 빌드 경고·오류 0, 기존 채점·제출·VIDEO+QUIZ 스크롤·시청 정책을 포함한 WPF 동작 318건 및 HTML5 브리지 89건 통과. 필수 응답 진행·Footer 활성·optional TextBox·공백/삭제·마지막 복수 선택 해제·영상 잠금·Radio 배타성·native 접근성 역할/SelectionItem·glyph 제거·620/300 폭의 긴 문장·Chip·선택 스타일·placeholder 검증 포함. WPF RenderTargetBitmap으로 응답 완료 및 미완료 화면 PNG를 생성·시각 확인. `git diff --check` 통과. 실제 물리 Tab/Space/Enter/방향키·전체 카드 클릭·스크린리더·모니터 DPI 검증은 미실행.
- 상태: 로컬 반영, 미커밋·미푸시. 검증 프로젝트는 Git 제외 유지. PNG는 `.offline-verify/master-volume-build/bin/Popup.BehaviorTests/debug/survey-card-preview.png` 및 `survey-card-incomplete-preview.png`에 생성. 기존 시스템 볼륨·전체화면 숨김·검증 프로젝트 Git 제외 변경 유지. dist·반입 패키지·배포 갱신 없음.

## 2026-10-03-04 — SURVEY·QUIZ 선택지 흑백 하이라이트

- 이유: 설문·퀴즈 선택지의 파란 강조색을 검은색 기본 강조와 회색 명암으로 통일.
- 변경: 공통 RadioButton·CheckBox의 기본 테두리를 회색 #737373, hover 테두리를 진회색 #404040·배경을 #F5F5F5, 선택 배경을 #E5E5E5·표시색을 #171717로 변경. 단일 선택 점·다중 선택 체크는 동일한 검정 계열을 사용하고 비활성 상태는 기존 불투명도 0.45 유지. 같은 SurveyPopupView를 쓰는 SURVEY·QUIZ·VIDEO+QUIZ에 공통 적용.
- 주요 파일: `popup-frameWork/Popup/Views/Windows/PopupStyles.xaml`.
- 검증: .NET SDK 10.0.400 WPF 빌드 경고·오류 0. 두 선택지 템플릿의 파란 색상 제거 및 기본/hover/선택 명암 구분 확인. `git diff --check` 통과. 실제 마우스 조작·GUI 시각 확인은 미실행.
- 상태: 로컬 반영, 미커밋·미푸시. 앞선 시스템 볼륨·전체화면 숨김·검증 프로젝트 Git 제외 변경 유지. dist·반입 패키지 갱신 없음.

## 2026-10-03-03 — VIDEO 전체화면 컨트롤 2초 자동 숨김

- 이유: 영상 전체화면에서 마우스가 영상 위에 머무를 때 컨트롤 자동 숨김 대기시간 단축.
- 변경: 컨트롤 표시·타이머 재예약 시 영상 전체화면은 2초, 일반 화면은 3초로 설정. 전체화면 진입·복귀와 마우스 이동 시 현재 모드의 시간을 적용. 일시정지·Seek·마우스/키보드 조작 중 표시 유지 및 마우스 이탈 즉시 숨김은 유지. 관련 인터페이스·옵션 안내·README·설계 19와 Word/PDF 갱신.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs`, `docs/design/19_WPF_운영_조회_및_VIDEO_UI_TODO.md`, 인터페이스 정의서·옵션 안내·README.
- 검증: .NET SDK 10.0.400 WPF 빌드 경고·오류 0. 전체화면 진입·복귀에서 공통 컨트롤 표시 메서드를 호출하는 경로 확인. Word 실제 열기·목차 갱신·PDF 출력 성공(43쪽). `git diff --check` 통과. 실제 마우스 hover·2초 경과·전체화면 왕복 GUI 확인은 미실행.
- 상태: 로컬 반영, 미커밋·미푸시. 앞선 검증 프로젝트 Git 제외 및 시스템 볼륨 수정 유지. dist·반입 패키지 갱신 없음.

## 2026-10-03-02 — WPF 검증 프로젝트 Git 추적 제외

- 이유: 개발용 독립 검증 프로젝트를 제품 소스·반입 대상과 분리하고 저장소 구성을 정리.
- 변경: `Popup.BehaviorTests`·`Popup.RecoveryTests`의 추적 파일 5개를 Git 인덱스에서 제거하고 `.gitignore`에서 두 디렉터리 전체 제외. 최신 로컬 검증 소스와 빌드 결과는 유지. README·결합 화면 안내에서 저장소에 없는 프로젝트 실행 명령을 제거하고 설계·리뷰 문서에는 검증 당시 기록임을 명시. 기존 검증 결과·변경 이력은 유지.
- 주요 파일: `.gitignore`, `popup-frameWork/README.md`, `Popup/Docs/FOOTER_LINK_VIDEO_QUIZ.md`, 설계 19·20261002 리뷰 문서, Git 인덱스의 검증 프로젝트 파일 5개.
- 검증: 솔루션은 기존부터 Popup·MockSso만 참조하며 검증 프로젝트 참조 없음. Git 추적 파일 0개·디렉터리 제외 규칙 적용·로컬 파일 5개 보존 확인. `git diff --check` 및 인덱스 변경 공백 검사 통과. 실행 코드 변경 없음으로 추가 빌드·테스트는 실행하지 않음.
- 상태: 로컬 정리 완료, 검증 프로젝트 삭제는 스테이징 상태. 미커밋·미푸시. 앞선 시스템 볼륨 구현·문서 변경과 기존 `MockSso/Properties/`는 유지. 기존 반입 패키지·dist 재생성 없음.

## 2026-10-03-01 — VIDEO Windows 시스템 볼륨 동기화 및 추가 변경 정합성 보완

- 이유: 설계 19 §9.8의 시스템 볼륨 0·Mute 상태에서도 플레이어에서 음량을 조절할 수 있도록 양방향 동기화 구현. 기존 Overlay 변경 이후 인터페이스·옵션 문서에 남은 고정 컨트롤 행 설명과 상태 기록의 불일치 해소.
- 변경: 외부 NuGet 없이 Core Audio COM 직접 연동. 기본 멀티미디어 출력 장치의 Master Volume/Mute 초기 조회·변경·외부 이벤트 수신, Dispatcher에서 COM 소유·해제, 2초 주기의 기본 장치 변경·연결 복구 적용. 로컬/HTML5 내부 음량을 1.0으로 유지해 이중 감쇠 방지. 슬라이더 증가 시 시스템 Mute 해제, 음소거 시 음량 값 유지. 장치 없음·연결 실패 시 내부 음량으로 전환하고 새 장치 연결 시 현재 Windows 값을 채택. 실패한 쓰기는 실제 상태로 UI 복원. 종료 시 콜백·타이머·COM 정리하며 시스템 값 복원 없음. YouTube는 기존 자체 플레이어 유지.
- 변경(문서): defaultVolume을 시스템 연결 전/실패 시 초기값으로 명시하고, Overlay·자동 숨김·시스템 음량 정책을 인터페이스 정의서·최소 정의서·옵션 안내·결합 화면 안내·README·설계 07/19에 반영. 설계 19의 중복 §9.9 번호와 이미 푸시된 Overlay의 미커밋 표기 수정. TODO는 자동 검증과 실제 장치 조작 검증을 분리. JSON 필드·ENUM 변경 없이 v3.5 유지, Word 생성 기준일 갱신 및 DOCX/PDF 재생성.
- 주요 파일: `popup-frameWork/Popup/Services/WindowsMasterVolume.cs`, `Views/Contents/VideoPopupView.xaml.cs`, `Popup.BehaviorTests/Program.cs`, `video-controls.test.cjs`, `docs/design/19_WPF_운영_조회_및_VIDEO_UI_TODO.md`, 인터페이스 정의서·옵션 안내·README, `scripts/export-interface-word.cjs`.
- 검증: .NET SDK 10.0.400에서 WPF 빌드 경고·오류 0, WPF 동작 292건·생성 HTML5 브리지 89건 통과. 시스템 초기 0·Mute·슬라이더/음소거·외부 알림 쓰기 루프 방지·실패한 쓰기의 UI 복원·장치 없음/복구·내부 unity gain·종료 후 늦은 이벤트 무시·최종 설정 미복원 검증 포함. 실제 Core Audio 초기 조회 성공(Windows 설정 변경 없이 읽기만 수행). 설치된 Word에서 실제 열기·목차 갱신·PDF 출력 성공(43쪽), DOCX XML/rels 파싱 및 시스템 볼륨·Overlay·기준일 문구 확인. `git diff --check` 통과. 격리 산출물은 `.offline-verify/master-volume-build/`에 생성. 기존 오프라인 NuGet 소스 부재로 이번 복원만 공식 NuGet 소스를 지정했으며 SDK/NuGet 설정 파일은 유지.
- 상태: 로컬 코드·문서 수정 완료, 미커밋·미푸시. 실제 Windows 볼륨 쓰기·외부 변경 알림·물리 출력 장치 교체·BackgroundOverlay에서 오디오 출력·전체화면 왕복·물리 입력·Runtime 134·원격 DB 검증 미실행. PDF 전체 페이지 시각 검토 미실행. dist·반입 패키지·배포 갱신 없음. 기존 미추적 `MockSso/Properties/` 유지. 자동 업데이트 설계 17의 P3 미착수 및 기존 수동/통합 검증 대기 상태 유지.

## 2026-10-02-05 — WPF framework 소스 반입 패키지 생성

- 이유: VIDEO Overlay·hover 수정이 반영된 framework 소스를 폐쇄망 저장소에 전달하기 위한 소스 전용 묶음 생성.
- 변경: origin/main 푸시 완료한 eaafad1 기준으로 추적 중인 popup-frameWork 파일 85개를 원본 경로 유지 ZIP 및 source 폴더로 추출. bin/obj/publish/dist·EXE/DLL/PDB·미커밋 데모 데이터/영상·서버/웹·SDK/NuGet 묶음 제외. 내장 리소스로 필요한 커밋된 데모 이미지·영상 포함. MANIFEST·SHA256SUMS·반입 안내 생성.
- 주요 파일: `offline-export/20261002-wpf-source/popup-framework-source-20261002.zip`(9,847,367 bytes), `source/popup-frameWork/`, `MANIFEST.txt`, `SHA256SUMS.txt`, `README-IMPORT.md`(Git 제외).
- 검증: Git 트리와 ZIP 파일 수 85개 일치, framework 외 경로·빌드 출력·실행 바이너리 0건. 추출된 XML/JSON 파싱 및 Overlay/hover 소스 포함 확인. SHA256 F53AD4924C45743BAAC603DFB452B844ECD9C6A2E8301D0485363A3F3ED65132. 실행 파일 생성·폐쇄망 빌드·배포는 수행하지 않음.
- 상태: 소스 묶음 생성 완료. 산출물은 Git 제외이며 변경 이력만 커밋·푸시 대상으로 정리. Windows SDK NuGet 의존성 재수집 및 Runtime 134 검증은 남아 있고 소스 묶음에 SDK/NuGet 바이너리는 포함하지 않음. 별도 SDK/NuGet 설정·미디어·데모 데이터·서버 로컬 설정·IDE 변경 유지.
## 2026-10-02-04 — VIDEO 공통 Overlay 및 자동 숨김 구현

- 이유: 설계 19 §9의 영상 위 컨트롤·중앙 재생 상태·로딩 피드백 요구사항 반영.
- 변경: 컨트롤 전용 행 제거, 로컬/URL 공통 WPF Overlay·영상 클릭 입력·700ms Play/Pause 피드백·중앙 Spinner 적용. 재생 중 3초 자동 숨김과 입력 시 재표시, Pause·Seek·마우스/키보드 조작 중 표시 유지, 종료 시 타이머 정리. HTML5 buffered 구간을 진행바에 표시하고 시청시간 계산과 분리. 전체화면은 동일 VideoContainer·Overlay를 이동해 재사용. YouTube 자체 플레이어 및 기존 옵션 정책 유지.
- 변경(의존성): 현행 WebView2 SDK의 CompositionControl로 HWND 겹침을 해소. 실제 초기화에 필요한 Windows SDK 런타임을 포함하도록 Popup·동작 검증 프로젝트를 net10.0-windows10.0.17763.0으로 변경. WebView2 패키지 버전 유지, 폐쇄망 의존성 재수집 필요 사항을 README에 기록.
- 주요 파일: `VideoPopupView.xaml/.cs`, `Popup.csproj`, `Popup.BehaviorTests/Popup.BehaviorTests.csproj`, `Program.cs`, `video-controls.test.cjs`, 설계 19, WPF README.
- 검증: Windows WPF 동작 245건·HTML5 64건 통과. 실제 MediaElement/WebView2 Runtime 154.0.4258.48·로컬 HTTP 자동 검증 37건 통과(자동 재생·지연 로딩·오류·이벤트 주입 Buffering·영상 클릭·3초 숨김·중앙 피드백 제거·Pause 표시 유지·Overlay 배치). 로컬/URL PNG를 렌더링·시각 확인해 영상 위 WPF 컨트롤 표시 확인. 기존 VIDEO+QUIZ 단일 스크롤·높이·잠금·시청시간 검증 유지. `git diff --check` 통과.
- 후속(hover 반응): 영상 MouseEnter 즉시 표시·MouseLeave 즉시 숨김 적용. 영상 내부 3초 무입력 정책 유지, Pause·Seek·마우스/키보드 조작 중 이탈은 표시 유지. 영상 밖에서 조작·키보드 포커스가 끝나면 즉시 숨김. 진입/이탈·Pause·드래그 유지 회귀 검증을 추가해 WPF 동작 253건 통과. 실제 물리 hover 입력 검증은 미실행.
- 상태: VIDEO Overlay·hover 수정은 ae4d017로 커밋하고 원격 문서를 통합한 eaafad1까지 origin/main 푸시 완료. 실제 전체화면 왕복·물리 입력·모니터 DPI·Runtime 134·YouTube·사용 서버 URL 미실행. Windows SDK 패키지 반입·dist·반입 묶음·배포 갱신 없음. 기존 SDK/NuGet·미디어·데모 데이터 별도 변경 유지.
## 2026-10-02-03 — URL 영상 자동 재생 및 로딩 안내 보완

- 이유: URL 영상에서 클릭 전 자동 재생이 원활하지 않은 현상과 영상 준비 중 안내가 조기에 사라지는 흐름을 보완.
- 변경: 영상 전용 WebView2 프로필의 자동 재생 정책 지정, HTML5 preload·canplay 시 1회 재생 요청 추가. 초기 로딩·버퍼링에 불확정 ProgressBar 및 안내 표시. 페이지 탐색 완료·메타데이터·음량 변경 시 로딩 유지, 실제 재생 준비/시작 시 해제. 정책 거절·실제 오류·재생 취소 구분, 수동 pause·autoPlay=false 유지. 자동 검증에 로딩 상태·정책 거절·재생 오류·자동 재생 1회 실행 추가.
- 주요 파일: `VideoPopupView.xaml/.cs`, `Popup.BehaviorTests/Program.cs`, `video-controls.test.cjs`, 설계 19.
- 검증: Windows WPF 동작 223건, 생성 HTML5 브리지 60건 통과. 임시 로컬 HTTP 서버와 실제 WebView2 Runtime 154.0.4258.48에서 20건 통과(응답 지연 중 안내, 소리 유지·클릭 없는 자동 재생, 자동 재생 끔·WPF 재생, pause 유지, 브라우저 버퍼링 이벤트 및 음량 변경·재개 표시, 실제 HTTP 404 오류). `git diff --check` 통과. 실제 사용 서버 URL·물리 네트워크 버퍼링·Runtime 134·YouTube 미실행.
- 상태: URL 영상 자동 재생·로딩 안내 및 검증 기록을 main 커밋·origin/main 푸시 대상으로 정리. 개발용 자동 재생 플래그는 프로토타입에 적용하며 정식 배포 전 대상 Runtime 정책 검토 필요. 기존 SDK/NuGet·미디어·데모 데이터 변경 유지. 기존 실행 앱·dist·반입 패키지·배포 변경 없음.
## 2026-10-02-02 — 설계 19 Windows 후속 검증 및 VIDEO 빌드 오류 수정

- 이유: 설계 19의 Windows 렌더링·HTML5 브리지 미실행 항목을 검증하고 실제 환경 확인과 자동 검증 범위를 구분.
- 변경: VIDEO 제목의 중복 Margin 제거(MC3000 해결). 현행 외곽 반경 16·두께 1에 맞춰 Clip 테스트 기대값을 15.5로 정정하고 주석 보완. 설계 19에 자동 검증 완료와 실제 GUI·네트워크·DB 미완료를 분리 기록.
- 주요 파일: `VideoPopupView.xaml`, `PopupWindow.xaml.cs`, `Popup.BehaviorTests/Program.cs`, `docs/design/19_WPF_운영_조회_및_VIDEO_UI_TODO.md`.
- 검증: Windows SDK 10.0.401·임시 artifacts 경로에서 WPF 빌드 및 동작 213건, HTML5 브리지 42건, 복구/HTTP/인증/큐 122건 통과. 4종 크기 모드·리사이즈·4종 렌더 DPI 및 결합 스크롤 포함. `git diff --check` 통과. SDK 고정·폐쇄망 설정 변경 없음. 오프라인 NuGet 폴더 부재로 이번 실행만 공식 소스 지정. 삭제된 데모 미디어는 HEAD에서 임시 테스트 출력에만 복사.
- 상태: 설계 19 후속 수정과 검증 기록은 edaef84로 커밋. 원격 b2f3ee0의 동일 Margin 수정은 속성 순서 차이만 있어 단일 Margin 형태로 병합하고 origin/main 푸시 대상으로 정리. 실제 영상 디코딩·GUI 입력·모니터 DPI·네트워크 재연결·서버 재기동 미실행. DB 검증 환경변수 부재로 원격 개발 DB 미실행. 검증 당시 미디어 삭제 상태를 유지했으며 별도 SDK/NuGet·미디어·데모 데이터 변경은 이번 커밋에서 제외. dist·반입 패키지·배포 변경 없음.
## 2026-10-02-01 — 공통 외곽 Clip 및 polling 장애 복구 구현

- 이유: 설계 19 §6·§7의 FILL 모서리 넘침, 통신 실패 시 장시간 조회 공백, 426 안내 후 에이전트 계속 실행을 현행 조회·인증·결과 큐 정책과 맞춰 보완.
- 변경: 공통 본문 Grid에 테두리 안쪽 반경(일반 11.5 / 전체화면 0) Clip 적용. 단일 조회 타이머/gate에서 10초×3회×5 Cycle, Cycle 사이 30분 휴식 후 첫 10초, 이후 60분 복구 구현. 400/403·최종 401 제외, 복구 성공 시 최신 서버 주기/기동 기준 복귀. 로그인 통신 오류 전파 및 정기 로그인 실패 후 주기 유지. 목록/결과/로그인 426 시 모든 추가 통신·정기 인증 중단, 안내 닫기 후 트레이와 같은 정상 종료, pending 파일 및 로컬 저장 유지. HTTP·인증 취소 토큰 전달.
- 주요 파일: `MainWindow.xaml.cs`, `App.xaml.cs`, `PopupPollingRecovery.cs`, `PopupApiService.cs`, `PopupResultQueue.cs`, `SsoAuthHeaderProvider.cs`, `WpfLoginClient.cs`, `PopupWindow.xaml/.cs`, `Popup.RecoveryTests`, `Popup.BehaviorTests/Program.cs`, 설계 19·인터페이스 정의서·README·줄별 설명.
- 검증: 임시 .NET SDK 10.0.100에서 WPF/동작 테스트 cross-target 빌드 경고 0·오류 0, 실제 복구/HTTP/인증/큐 코드 자동 검증 122건 통과. `global.json`의 10.0.400 및 폐쇄망 NuGet 설정 유지. Windows Clip 테스트는 추가·컴파일했지만 실행 미완료. HTML5 브리지 테스트는 WPF 생성 HTML 부재(ENOENT)로 실행 못 함. 실제 DPI/GUI/WebView2/서버·DB·사내 SSO 검증 미실행.
- 상태: main 커밋·origin/main 푸시 대상으로 구현/문서 정리. 실제 푸시 결과는 커밋 생성 이후 보고. dist·반입 패키지·Word/PDF 재생성 없음. 자동 업데이트 §17은 착수 보류 유지.

## 2026-09-30-06 — 제출 버튼 통일 및 제출 안내 UI 정리

- 이유: VIDEO+QUIZ 하단 닫기를 퀴즈 제출로 오인하는 흐름을 해소하고, 단독 설문·퀴즈와 제출 동작·버튼 디자인을 통일.
- 변경: SURVEY·QUIZ·VIDEO+QUIZ 하단 버튼을 제출로 연결하고, 푸터가 있으면 내부 버튼을 숨겨 제출 버튼 하나만 표시. 푸터 미표시 시 내부 제출 유지, 닫기 숨김 옵션과 제출 버튼 구분. 영상 잠금·필수 응답 검증·로컬 채점·통과 시 저장·전송 순서를 유지하고 바로가기 설정은 검증/통과 후 실행. 헤더 X·Alt+F4는 별도 종료 경로 유지. 흰 바탕·검은 테두리·둥근 모서리의 공통 버튼 및 채점·미응답·저장 오류 모달 적용. 관련 안내·인터페이스 정의서 및 Word/PDF 갱신.
- 주요 파일: `PopupWindow.xaml/.cs`, `SurveyPopupView.xaml/.cs`, `PopupManager.cs`, `PopupStyles.xaml`, `PopupAlert.cs`, `Popup.BehaviorTests/Program.cs`, 인터페이스 정의서 및 WPF 가이드.
- 검증: 별도 출력 경로에서 WPF 동작 검증 143건 통과(기존 Debug 실행 파일이 실행 중으로 잠김). 단독/결합 모드 및 푸터 표시/닫기 표시 조합의 단일 제출·실제 답안 수집·채점, 영상 잠금 경계, 모달 레이아웃·Enter/Escape 설정 검증. 안내창을 WPF 비트맵으로 렌더링해 시각 확인. Word에서 목차 갱신·PDF 재출력 성공(42쪽). 실제 GUI 클릭·영상 디코딩은 미실행.
- 상태: 문서 후속 수정·점수 로그 검증과 함께 main 커밋 및 origin/main 푸시 대상으로 정리. 실행 중인 기존 앱은 종료하거나 교체하지 않음.

## 2026-09-30-05 — DemoWindow 퀴즈 점수 반환·로그 검증

- 이유: VIDEO+QUIZ 제출 후 점수 반환과 DemoWindow 로그 표시 경로를 단독 QUIZ와 비교할 필요.
- 변경: 실제 DemoPopupGateway 및 DemoWindow 이벤트 처리기를 연결해 결합·단독 퀴즈의 응답 totalScore/passed, 요청 score/passed 로그, 응답 로그, 화면 점수 요약을 검증하는 8개 확인 추가. 실행 코드 변경 없음.
- 주요 파일: `popup-frameWork/Popup.BehaviorTests/Program.cs`.
- 검증: 전체 동작 검증 105건 통과. 두 모드 모두 점수 100·통과 true가 응답 및 로그에 유지됨. 실제 영상 재생·수동 제출 증상은 미재현. 조사 시 실행 중인 Popup.exe 프로세스 없음.
- 상태: 제출 UI 변경과 함께 main 커밋 및 origin/main 푸시 대상으로 정리.

## 2026-09-30-04 — WPF 조회 주기 및 VIDEO 공통 UI 구현

- 이유: 서버 기준 표시 대상 정책에 맞춰 조회 주기를 30~60분으로 제한하고, 로컬/URL 영상의 조작 UI 및 동영상+퀴즈 이중 스크롤을 통일.
- 변경: 서버 `custom.wpf-popup.polling-interval-seconds`가 조회 주기를 소유하고 응답·WPF fallback을 1800~3600초로 제한. 로그인 직후 최초 조회 경로를 유지하고 `Stopwatch` 경과시간으로 기동 기준 조회 경계를 계산해 응답 지연·PC 시계 변경에 따른 주기 이동을 방지. 열린 팝업도 조회하며 기존 ID 중복 제거 후 새 목록을 표시 큐에 합류. 단일 타이머·조회 gate 및 426/종료 이후 재시작·늦은 응답 표시 차단. 서버 SQL의 활성·기간·대상·숨김·완료 판단은 기존 구현과 정합성을 확인해 유지.
- 변경(UI): 로컬 MediaElement와 HTTP/HTTPS HTML5 영상이 동일한 고정 WPF 컨트롤 행을 사용. WebView2 HWND와 컨트롤 영역을 분리하고 Chromium 기본 controls·자동 숨김 타이머 제거. 공통 재생·일시정지·탐색·음량/음소거·배속·전체화면 명령, WebView 메시지 상태 동기화 및 버퍼링 안내 적용. 탐색 구간 시청시간 합산 방지, 배속 변경 금지 시 HTML5 1.0배 유지, URL 쿼리의 HTML 속성 인코딩 보완. YouTube iframe은 기존 별도 플레이어 정책 유지.
- 변경(스크롤): VIDEO+QUIZ 결합 모드에서 내부 SurveyPopupView ScrollViewer를 실제 계층에서 제거하고 고정 문항 높이를 Auto로 변경. 영상·전체 문항·제출 영역을 부모 단일 스크롤에 배치하고 공통 푸터는 창 하단에 유지. 단독 SURVEY/QUIZ 자체 스크롤 유지. 현재 계약에 VIDEO+SURVEY 모드가 없음을 확인. TODO·인터페이스 조회 정책·WPF README·영상+퀴즈 안내 갱신.
- 주요 파일: `popup-frameWork/Popup/MainWindow.xaml.cs`, `Views/Contents/VideoPopupView.xaml/.cs`, `VideoQuizPopupView.cs`, `SurveyPopupView.xaml/.cs`, `Popup.BehaviorTests/Program.cs`, `Popup.BehaviorTests/video-controls.test.cjs`, `zero-rule-server/base/src/main/java/server/base/props/WpfPopupProps.java`, `WpfPopupServiceTest.java`, `docs/design/19_WPF_운영_조회_및_VIDEO_UI_TODO.md`.
- 검증: WPF 빌드 경고·오류 0, 동작 검증 97건 통과(50문항·3종 viewport의 끝까지 스크롤 및 잠금 해제 높이 유지, 조회 경계, URL 상태·시청시간 포함). 실제 생성 HTML의 JavaScript를 영상/WebView 브리지 테스트 더블로 실행해 42건 통과. Gradle offline `:service:core:test --tests server.service.core.popup.wpf.WpfPopupServiceTest` 5개 테스트 통과. `git diff --check` 통과. 401 흐름은 단일 타이머·조회 gate·인증 재시도 경로 코드 점검. 실제 GUI·디코딩·전체화면 왕복·물리 입력 및 원격 개발 DB의 완료/숨김 후 HTTP 재조회는 미실행.
- 후속 문서: 설계 02·03·06·07·09, 전체/최소 인터페이스 정의서, 옵션·사용자 가이드, 웹 미리보기 정합성 문서를 현재 조회·VIDEO 컨트롤·결합 스크롤 동작에 맞춰 보완. JSON 계약 변경이 없어 v3.5 유지. Word 생성 스크립트 기준일 갱신 후 DOCX/PDF 재생성.
- 후속 검증: Word에서 실제 열기·목차 갱신·PDF 출력 성공(41쪽). DOCX XML/rels 15개 파싱 성공 및 고정 WPF 컨트롤바·30~60분·부모 단일 스크롤·기동 기준 문구 포함 확인. 전체 PDF 시각 검토는 미실행.
- 상태: 구현은 `944bf7b`로 origin/main 푸시 완료. 후속 문서 수정은 제출 UI 변경과 함께 main 커밋 및 푸시 대상으로 정리. 커밋 전 WPF 97건·HTML5 브리지 42건 재검증 통과, 서버 서비스 테스트는 Gradle `--rerun-tasks`로 재실행. 배포용 dist·반입 패키지·관리자 UI·DDL 갱신 없음. 실제 GUI·원격 DB 확인 항목은 TODO에 미완료로 유지.

## 2026-09-30-03 — 20260930 반입 폴더 전체 TGZ 압축

- 이유: 현재 반입 폴더 전체를 단일 파일로 전달하기 위한 압축본 생성.
- 변경: `offline-export/20260930/`의 현재 내용 전체(하위 폴더, 기존 tar, 안내·목록 파일)를 최상위 `20260930/` 경로를 유지해 `offline-export/20260930.tgz`로 압축. 원본 폴더 변경 및 최신 소스·문서 재수집은 수행하지 않음.
- 주요 파일: `offline-export/20260930.tgz`(20,630,341 bytes, Git 제외).
- 검증: tar 생성·전체 목록 읽기 성공, 원본 파일 수와 압축 내 파일 수 233개 일치.
- 상태: 로컬 압축본 생성 완료. 미커밋·미푸시.

## 2026-09-30-02 — Word 인터페이스 정의서 v3.5 최신화

- 이유: Word 정의서가 2026-09-22 v2.0에 남아 있어 최신 Markdown 계약 및 구현과 정합성 보완.
- 변경: 최신 `POPUP_INTERFACE_SPEC.md` v3.5 전체를 Word 본문으로 반영. 필수 여부·Default 표, IMAGE ORIGINAL, 푸터 바로가기, 동영상+퀴즈, 결과 JSON을 포함. 관리자 API 6개 및 구 WPF API 제거 현황을 부록 A, 최소 기능 정의서를 부록 B로 정리. 기존 링크 유지를 위해 파일명은 유지하고 문서 내부 버전·기준일 갱신. 외부 패키지 없이 재생성하는 PowerShell 스크립트 추가.
- 주요 파일: `docs/interfaces/WPF_Popup_API_Interface_v2.0.docx`, `scripts/export-interface-word.ps1`.
- 검증: 생성 스크립트 실행 성공. DOCX 내부 XML·관계 파일 17개 파싱, Word 표 27개 확인. 계약서와 최소 기능 정의서의 전체 비어 있지 않은 본문·표 셀을 Word 추출 텍스트와 대조해 누락 0건. `git diff --check` 통과. Word 앱에서 실제 페이지 배치 확인은 미실행.
- 상태: 로컬 문서 갱신, 미커밋·미푸시. 기존 Word 잠금 파일 삭제 상태는 유지. 기존 반입 패키지는 재생성하지 않음.
- 후속(Word 가독성 재편집): 단순 Markdown 전사 방식의 가독성을 보완해 표지·읽는 순서·클릭 가능한 자동 목차·머리말·페이지 번호·제목 계층을 구성. 5열 필드 표를 `필드/형식 · 필수/기본값 · 설명`의 3열로 재편하고 열 너비·셀 여백·교차 음영·반복 머리글·행 분할 방지를 적용. JSON은 고정폭 글꼴과 구문 색상으로 구분하고 불필요한 강제 페이지 구분을 제거. 생성기는 Node 표준 라이브러리 기반 `scripts/export-interface-word.cjs`로 교체하고 기존 PowerShell 진입점 유지.
- 후속 산출물: 기존 파일의 잠금으로 최종 편집본은 `docs/interfaces/WPF_Popup_API_Interface_v3.5.docx`로 저장. 동일 문서의 PDF도 함께 제공(`WPF_Popup_API_Interface_v3.5.pdf`).
- 후속 검증: 설치된 Word 2013에서 실제 열기·목차 갱신·저장·PDF 출력 성공(최종 40쪽). PDF 전체 페이지 이미지 생성 및 표지·목차·주요 필드 표·유형별 예제의 시각 검토 수행. 최종 DOCX의 XML 파싱 및 원문 본문·표 셀 대조 누락 0건, 표 28개 확인. 초기 PowerShell COM 연결 오류는 VBScript 자동화로 해결. 미커밋·미푸시·기존 반입 패키지 미갱신.

## 2026-09-30-01 — 폐쇄망 반입 패키지 20260930 생성

- 이유: 20260928 반입 이후 추가된 푸터 바로가기, 동영상+퀴즈, IMAGE ORIGINAL, 퀴즈 점수 전송, DemoWindow 보완, 계약서 v3.5·최소 기능 정의서를 폐쇄망에 반입하기 위한 패키지 생성. VS Code 확장·.NET SDK·NuGet 패키지는 신규 의존성이 없어 제외(20260922 반입분 사용).
- 생성: `scripts/export-offline-package.ps1 -IncludeMockSso -NoZip`(커밋 `5b58e59`, main 기준)로 묶음을 만든 뒤 20260928과 같은 구성으로 정리 — `1-zero-rule-server`(88: A 81·M 7)·`2-zero-rule-web`(9: A 1·M 8, D 1)·`3-popup-frameWork`(78, MockSso 포함)·`4-docs`(46) 폴더와 tar, `MANIFEST-*`, `SHA256SUMS.txt`, `README-IMPORT.md`, `DELETE-SINCE-20260928.txt`, 최종 `popup-offline-20260930.tgz`.
- 제외: 커밋 `b42613d`에 함께 들어간 Word 임시 잠금 파일 `docs/interfaces/~$F_Popup_API_Interface_v2.0.docx`가 4-docs에 복사되어 패키지와 MANIFEST에서 제거. 저장소의 해당 파일은 그대로 둠.
- 삭제 목록: 20260928 MANIFEST 대비 사라진 파일 0건이라 `DELETE-SINCE-20260928.txt`는 빈 목록으로 두고, 20260922 삭제 목록 미적용 시 먼저 적용하도록 README에 안내. DB는 20260928 이후 DDL 변경이 없어 신규 구축 순서를 그대로 유지하고, 계약서 3.5 동시 배포 조건과 `appsettings.json`의 `DemoMode` 기본값 `true` 변경(서버 연계 시 `false`)을 README에 기재.
- 위치: `offline-export/20260930/`(저장소 루트, git 제외 경로).
- 검증: tgz를 임시 폴더에 풀어 항목 11개 확인, tar 4개 SHA256 일치, 신규 파일(`VideoQuizPopupView.cs`, `WPF_POPUP_MINIMAL_SPEC.md`, `PopupActionOptionsTest.java`)과 최신 ORIGINAL Canvas 정리 반영 확인, WPF 묶음 exe/dll/pdb·bin/obj·개인 PC 절대경로·`~$` 임시 파일 0건, 4-docs CHANGELOG에 병합 충돌 표시 0건. `Popup.csproj`를 참조하는 임시 콘솔(저장소 외부)에서 `DemoPopupDataService` 팝업 7종을 실제 `PopupFactory.Create`로 변환해 모두 성공. 화면 표시(`Popup.exe --demo`)와 폐쇄망 빌드(`build-wpf-offline.ps1`)는 미실행.
- 상태: 반입 패키지는 `.gitignore` 대상이라 저장소에 포함되지 않음. 이 변경 이력만 main 커밋·푸시.

## 2026-09-29-07 — IMAGE ORIGINAL 레이아웃 정합성 점검

- 이유: ORIGINAL의 Canvas가 Grid만으로 충분한 클리핑에 대한 과한 중복 방어인지 점검. FIXED/RATIO/FULLSCREEN처럼 창 크기가 정해진 경우에는 Grid만으로도 잘리지만, `sizeMode=AUTO`는 `SizeToContent`로 무한 크기 측정을 하므로 Grid 안의 원본 크기 Image가 그대로 창 크기로 전달되어 "팝업 크기 유지" 계약이 깨짐. Canvas는 자식과 무관하게 DesiredSize 0을 반환하므로 유지가 맞다고 판단.
- 변경: Canvas는 유지하고 중복 설정만 제거. 바깥 Border의 `ClipToBounds`와 겹치는 Canvas `ClipToBounds`, 기본값과 같은 `Canvas.Left/Top=0` 삭제. Canvas를 쓰는 이유를 XAML 주석으로 기록. 무한 크기 측정 시 원본 이미지가 DesiredSize로 전달되지 않는지 확인하는 동작 검증 추가.
- 주요 파일: `popup-frameWork/Popup/Views/Contents/ImageFillPopupView.xaml`, `popup-frameWork/Popup.BehaviorTests/Program.cs`.
- 검증: `Popup.BehaviorTests` 54건 통과(기존 좌상단 고정·클리핑·흰 여백·창 크기 유지 포함). 같은 검증을 Canvas 대신 Grid로 임시 교체해 실행했을 때 신규 SizeToContent 검증이 실패함을 확인한 뒤 원복. 실제 GUI에서 AUTO+ORIGINAL 팝업 수동 확인은 미실행.
- 상태: 2026-09-29-06 충돌 정리와 함께 main 커밋·푸시.

## 2026-09-29-06 — DemoWindow 새 기능 실행 및 설정 영역

- 이유: 추가된 기능을 데모 화면에서 쉽게 찾고 설정을 바꾸며 확인할 수 있도록 시연 진입점 보완.
- 변경: 왼쪽 상단에 새 기능 확인 영역 추가. 바로가기 URL 입력·링크 열고 닫기 실행, 동영상+퀴즈 완료 비율 선택(0·25·50·80·100%), 퀴즈 푸터 바로가기 사용 체크, ORIGINAL 이미지 직접 실행 버튼 제공. 퀴즈 완료 시 오른쪽 상단에 score·passed 요약 표시하고 기존 요청·응답 JSON 로그 유지. 링크 검증·로그 초기화 처리 및 잘못된 정답 미제공 안내 문구 수정.
- 주요 파일: `popup-frameWork/Popup/DemoWindow.xaml`, `DemoWindow.xaml.cs`.
- 검증: WPF 빌드 및 기존 동작 검증 50건 통과. `git diff --check` 통과. 실제 GUI 버튼 클릭·브라우저 실행은 미실행.
- 상태: `b42613d` 커밋 후 문서 작업(2026-09-29-05)과 `a96056c`로 병합해 main 반영. 병합 시 남은 CHANGELOG 충돌 표시는 이후 정리(두 항목 모두 유지, 커밋 시각 순으로 순번 조정). Debug 실행 파일 빌드 완료. 배포용 dist·오프라인 패키지는 갱신하지 않음.

## 2026-09-29-05 — API/인터페이스 및 팝업 가이드 최신화

- 이유: 최신 main의 IMAGE ORIGINAL, 푸터 바로가기, 동영상+퀴즈 기능이 인터페이스 계약에는 일부 반영됐지만, 필드별 필수 여부·생략 시 기본값이 표마다 일관되지 않았고 옵션/사용자/미리보기 가이드에는 구 API·구 이미지 모드·과거 정책 설명이 남아 있어 연동 기준을 명확히 할 필요가 있음.
- 변경(인터페이스): `POPUP_INTERFACE_SPEC.md`를 v3.5로 올리고 로그인, 팝업 목록, 공통 content, TEXT/IMAGE/VIDEO, questions/options, 결과 요청·응답·영상 블록의 표를 `필수 여부 / Default / 설명` 기준으로 정리. 필수 필드에 C# fallback이 있더라도 신규 백엔드는 값을 명시해야 한다는 표 해석 원칙 추가. IMAGE enum 요약에 ORIGINAL을 포함하고 최신 v3.4 기능을 재점검.
- 변경(가이드): `POPUP_OPTION_GUIDE.md`의 PostgreSQL·구 이벤트 API·반복 정책 DTO 설명을 현재 Oracle + 3개 WPF API 구조로 정리하고 ORIGINAL, 기본 completionRatio 1.0, 푸터 바로가기, 동영상+퀴즈를 반영. 사용자 가이드의 이미지 모드·숨김 일수·퀴즈 채점·결과 전송 흐름과 미리보기 정합성 문서를 최신 main 기준으로 갱신. 동영상+퀴즈 전용 안내 문서의 계약 버전을 v3.5로 연결.
- 주요 파일: `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `popup-frameWork/Popup/Docs/POPUP_OPTION_GUIDE.md`, `POPUP_USER_OPTION_GUIDE.md`, `FOOTER_LINK_VIDEO_QUIZ.md`, `zero-rule-web/POPUP_PREVIEW_WPF_PARITY.md`.
- 검증: 최신 main의 `PopupResponseDto`, TEXT/IMAGE/VIDEO/Survey DTO, `PopupFactory`, 결과 DTO와 문서 기본값을 대조. 원격 반영 후 v3.5 표 구조와 가이드 링크를 재조회하고, 잔존 구문(RATIO 명칭 불일치·VIDEO 연결 미확정 표현·RATING5 문구)을 추가 정리. 문서 전용 변경으로 빌드·실행 테스트는 수행하지 않음.
- 상태: main 커밋·푸시 후 원격 내용 재조회로 확인.

## 2026-09-29-04 — IMAGE ORIGINAL 원본 크기 자르기 모드

- 이유: 팝업 크기에 이미지를 맞추거나 창 크기를 재계산하지 않고, 원본을 그대로 넣어 초과 영역만 자르는 기본 표시 방식 추가.
- 변경: `content.imageSizeMode=ORIGINAL` 지원. 헤더·푸터 사이 본문 왼쪽 위에 원본 픽셀 크기로 표시하고 오른쪽·아래 초과 부분을 자름. 확대·축소·스크롤·창 자동 크기 변경 없음. 작은 이미지의 남는 영역은 흰색. 이미지 메타데이터 DPI와 무관하게 1px를 1 DIP로 배치하며 OS 화면 배율은 적용. 제목·설명·요청 이미지 너비/높이는 사용하지 않고 이미지 클릭 링크는 유지. FILL의 로더·링크 처리를 재사용하되 Canvas로 원본 크기를 고정하여 잘라냄.
- 변경(웹·서버): 관리자 모드 선택 및 미리보기 추가, 신규 등록 기본 선택 ORIGINAL. 기존 저장값과 옵션 누락 시 ADAPTIVE 유지. 서버 허용값에 ORIGINAL 추가(기존 CONTENT_OPTIONS 사용, 신규 DDL 없음). WPF 데모 이미지 모드 선택 추가. 인터페이스 계약 v3.4 갱신.
- 주요 파일: `ImageFillPopupView.xaml/.cs`, `PopupFactory.cs`, `DemoWindow.xaml/.cs`, `PopupEditorDialog.tsx`, `PopupPreview.tsx`, `imagePreviewLayout.ts`, `PopupService.java`.
- 검증: WPF 빌드 및 동작 검증 총 50건 통과. 신규 원본 모드 16건은 80×60·400×300 이미지 × DPI 96·192 조합을 실제 RenderTargetBitmap으로 렌더링하여 좌상단 정렬, 확대·축소 없음, 큰 이미지 클리핑, 작은 이미지 흰 여백, 창 크기 유지 확인. 서버 관리자 저장 테스트 11건 통과(ORIGINAL 포함). 웹 타입 검사 및 `git diff --check` 통과.
- 상태: 2026-09-29-03 변경과 함께 이번 main 커밋에 포함하며 원격 푸시 후 동기화 확인. 실제 GUI·원격 이미지 다운로드·브라우저 화면 수동 검증, 배포·오프라인 패키지 재생성은 미실행.

## 2026-09-29-03 — 푸터 바로가기 및 동영상+퀴즈 모드

- 이유: 푸터에서 안내 링크를 열고 종료하는 동작과 영상 시청 후 퀴즈 응답을 활성화하는 교육 흐름 지원.
- 변경(WPF): `footerAction=LINK_AND_CLOSE`이면 하단 버튼을 바로가기로 표시하고 HTTP(S) 주소를 기본 브라우저로 연 뒤 닫음. 주소 오류·실행 실패 시 창 유지. `QUIZ`의 `content.videoEnabled=true`이면 영상 아래 퀴즈를 함께 표시하고, 누적 시청 비율이 최상위 `completionRatio` 이상일 때 퀴즈와 푸터 전체를 활성화. 완료 전 입력·푸터 클릭 차단, 완료 후 되감기에도 활성 유지, 작은 창에서는 본문 스크롤. 일반 종료와 제출 모두 영상 진행률을 수집하며 제출 항목에 답안·점수와 video를 함께 기록. 데모 화면에 두 모드 실행 버튼 추가.
- 변경(웹·서버): 관리자 유형 선택에 동영상+퀴즈 추가(저장은 QUIZ+videoEnabled), 푸터 동작·URL 편집과 시청 비율 미리보기 추가. 기존 MEDIA_URL·CONTENT_OPTIONS로 저장·복원하고 URL·모드 검증 추가. 서버는 시청 기준을 충족한 동영상+퀴즈 제출만 허용하며, 영상만 시청한 결과로 퀴즈를 완료 처리하지 않음. 신규 DDL 없음. 인터페이스 계약 v3.3 및 사용 가이드 추가.
- 주요 파일: `Popup/Views/Contents/VideoQuizPopupView.cs`, `VideoPopupView.xaml.cs`, `PopupWindow.xaml.cs`, `PopupFactory.cs`, `PopupManager.cs`, `PopupResultBuilder.cs`, `PopupEditorDialog.tsx`, `PopupPreview.tsx`, `PopupService.java`, `PopupContentAssembler.java`, `WpfResultProcessor.java`, `PopupMapper.xml`.
- 검증: WPF 빌드 성공 및 `Popup.BehaviorTests` 22건 통과(시청 경계 0·80·100%, 건너뛰기·되감기, 퀴즈·푸터 활성화, 필수 시청 종료 제한, 기본 닫기 유지, 통합 제출과 완료 판정). 서버 API·테스트 컴파일 및 service core popup 테스트 49건 중 47 통과·2 skip·실패 0. 웹 타입 검사·프로덕션 빌드 성공(기존 공통 lint·runtime config 경고 존재). `git diff --check` 통과.
- 한계·미실행: GUI에서 실제 영상 재생·외부 브라우저 실행, 실DB 왕복 검증 미실행. 동영상+퀴즈는 시청 비율을 제공하지 않는 YouTube 임베드를 지원하지 않으며 영상 파일·직접 재생 URL 사용. 새 모드 사용 시 WPF·서버 동시 갱신 필요.
- 상태: 2026-09-29-04 변경과 함께 이번 main 커밋에 포함하며 원격 푸시 후 동기화 확인. 배포·DB 적용·오프라인 패키지 재생성은 수행하지 않음.
- 후속(퀴즈 점수 JSON): 일반 퀴즈·동영상+퀴즈 모두 기존 `results[].score`·`passed` 경로로 완료 점수를 전달하는 것을 확인. 실제 API 직렬화 옵션과 재전송 큐 옵션으로 0점·87.5점·100점의 JSON 변환·복원 검증 12건 추가. WPF 동작 검증 총 34건 통과. 결과 전송 로직의 추가 변경은 필요하지 않았음.

## 2026-09-29-02 — 오프라인 패키지 작업 브랜치 main 병합

- 이유: 20260928 오프라인 패키지의 설계 18 후속 변경이 로컬 작업 브랜치에만 남아 있어 main과 정합성을 맞춤.
- 변경: `worktree-popup-l1-image-size-fixed`의 L-1~L-5, IMAGE 미리보기, DB 및 ERwin 갱신, 반입 문서를 병합. 중복 L-0 커밋의 충돌은 후속 작업 브랜치 기준으로 해결하고 main의 `DemoMode=true`, 오프라인 폴더 `.gitkeep` 삭제 및 기존 변경 이력은 유지.
- 주요 파일: WPF 팝업 DTO·Factory·설문·퀴즈·이미지 처리, 서버 popup 패키지, 웹 미리보기, `db/oracle`, `ERD/model`, 설계·반입 문서.
- 검증: WPF 솔루션 빌드 경고 0·오류 0, 서버 API 및 테스트 컴파일 성공, service core popup 테스트 44건 중 42 통과·2 skip·실패 0, 웹 타입 검사 통과. 미해결 충돌 없음. ERwin 생성 SQL의 기존 공백 6행을 제외한 스테이징 공백 검사 통과. 작업 브랜치 대비 차이는 기존 main 설정·gitkeep 삭제·변경 이력뿐임.
- 상태: 이번 병합 커밋에 포함하며 main 및 작업 브랜치를 원격에 푸시 후 확인. 오프라인 압축파일 재생성, DB 적용, 화면 실행은 수행하지 않음.

## 2026-09-29-01 — main 작업 내용 일괄 커밋

- 이유: 누적된 팝업 소스 정리와 ERwin 산출물 및 문서 변경을 원격 저장소에 반영하기 위해 현재 작업 내용을 확정.
- 변경: 아래 2026-09-28-03·04 및 2026-09-24-01의 미커밋 변경을 함께 포함. WPF `DemoMode=true` 설정과 `offline-packages/nuget/.gitkeep`, `offline-sdk/.gitkeep` 삭제도 포함.
- 주요 파일: WPF·서버·웹 팝업 소스, `ERD/model/*`, `scripts/export-popup-erwin.cjs`, 설계 문서, `db/oracle/README.md`.
- 검증: 기존 추적 파일의 공백 검사 통과. 전체 스테이징 후 ERwin 역공학 SQL의 공백만 있는 6개 행에서 trailing whitespace 확인; 생성 산출물은 원본 그대로 포함. 이번 작업에서는 빌드·테스트를 재실행하지 않음.
- 상태: 관련 변경 전체를 이번 main 커밋에 포함. 아래 항목의 미커밋 표시는 당시 상태이며, 푸시 결과는 원격 브랜치와 커밋을 대조하여 확인.

## 2026-09-28-12 — 폐쇄망 반입 패키지 20260928 생성

- 이유: 설계 18(L-0~L-5, D-6, W-10)과 DB 스크립트 정리분을 폐쇄망에 반입하기 위한 패키지 생성. VS Code 확장·.NET SDK·NuGet 패키지는 20260922에 반입 완료라 제외.
- 생성: `scripts/export-offline-package.ps1 -IncludeMockSso -NoZip`(커밋 `8ab4665` 기준, 작업 트리 브랜치)로 묶음을 만든 뒤 20260922와 같은 구성으로 정리 — `1-zero-rule-server`(87)·`2-zero-rule-web`(9)·`3-popup-frameWork`(76, MockSso 포함)·`4-docs`(45) 폴더와 tar, `MANIFEST-*`, `SHA256SUMS.txt`, `README-IMPORT.md`, 최종 `popup-offline-20260928.tgz`.
- 추가: `DELETE-SINCE-20260922.txt` — 20260922 반입분에는 있었지만 이번 소스에 없는 파일(서버 7: 구 `PopupController`·payload·DTO, WPF 8: `TextPopupWindow`·구 API DTO·`FlexibleDateTimeOffsetJsonConverter.cs` 등, 문서 1: `04_cleanup`의 `archive/` 이동). 베이스라인에도 없던 파일이라 git diff 기준 MANIFEST에 D로 나오지 않아 별도 목록으로 만듦. README에 계약서 3.2 동시 배포 조건 기재. 폐쇄망에는 팝업 DB가 아직 구축되지 않았으므로 DB 안내는 신규 구축 순서(`00`(방식 A) → `01` → `02`(선택) → `03`(방식 A) → `04_popup_web_menu`)로 작성하고, `06`~`09`·`archive/`는 기존 DB 마이그레이션용이라 실행하지 않는다고 명시(처음에는 마이그레이션 순서로 작성했다가 수정해 패키지를 다시 생성).
- 위치: `offline-export/20260928/`(저장소 루트, git 제외 경로).
- 검증: tgz를 임시 폴더에 풀어 항목 11개 확인, tar 4개 SHA256 일치, 각 tar 해제 후 신규 파일(`IsoDateTimeOffsetJsonConverter.cs`, `imagePreviewLayout.ts`, `09_drop_unused_columns_oracle.sql`, `archive/05_*`) 포함·삭제 파일(`PopupController.java`, `FlexibleDateTimeOffsetJsonConverter.cs`) 미포함, WPF 묶음 exe/dll/pdb·bin/obj 0건, 개인 PC 절대경로 0건. 첫 생성 시 패키징 스크립트 인코딩(BOM 없음)으로 README·삭제 목록 한글이 깨져 폴더를 지우고 다시 생성한 뒤 한글 정상 확인.
- 참고: `appsettings.json`은 로컬 값(localhost, `DevUserId` E1001)이며 README 체크리스트대로 폐쇄망에서 변경 필요(20260922와 동일).
- 폐쇄망 사용 범위 반영: 폐쇄망은 서버·관리자 웹·DB 연계 없이 WPF Demo Mode(`--demo` 또는 `PopupApi.DemoMode`)로만 테스트하므로, README 첫머리에 사용 범위를 명시하고 서버·웹·DB 스크립트는 소스 동기화용·연계 시점 적용으로, DB 절과 반입 전 확인의 연계 항목은 연계 시점 확인으로 표시해 패키지를 다시 생성.
- 데모 검증: `Popup.csproj`를 참조하는 임시 콘솔(STA, 저장소 외부)에서 `DemoPopupDataService` 팝업 5종(TEXT·IMAGE·VIDEO·SURVEY·QUIZ)을 실제 `PopupFactory.Create`로 변환 — 모두 성공(RATIO → ViewportRatio 매핑 포함), QUIZ 채점 전부 정답 100·통과 / 한 문항 오답 50·불합격. 데모 이미지·영상(`Media/`)이 3-popup-frameWork 묶음에 포함되고 EXE 내장 리소스로 빌드됨을 확인. 화면 표시(`Popup.exe --demo`) 자체는 미실행.
- 미실행 검증: 폐쇄망 신규 구축에 쓰일 `01_popup_schema_oracle.sql`(설계 18 L-4·L-5 제약·컬럼 변경 반영)을 빈 스키마에 처음부터 실행하는 확인. 로컬 XE에 새 스키마를 만들 DBA 계정 정보가 없어 수행하지 않음(ERwin 생성기의 DDL 파싱은 성공).
- 상태: 패키지 생성 완료(반입 전). 변경 이력은 작업 브랜치에 커밋, 미푸시.

## 2026-09-28-11 — 설계 18 DB 스크립트 로컬 XE·원격 개발 DB 적용

- 이유: 설계 18 L-1~L-5 코드가 전제하는 스키마·데이터 상태를 로컬 XE와 원격 개발 DB에 맞추기 위해 미적용 스크립트를 실행. 원격 개발 DB는 04(markdown 정리)·05(선택지 배치)도 미적용 상태였다.
- 실행 전 확인: 원격 개발 DB 포트 연결 확인 후 읽기 전용 조회 — `OPTION_LAYOUT` 없음, markdown 잔여 1행, 08 제약 없음, 09 대상 컬럼 존재, 팝업 4·템플릿 2, 비정상 DISPLAY_MODE·SIZE_MODE·문항 유형·FIXED 이미지 0행. `POPUP_CONTENT.CONTENT_OPTIONS`·`POPUP_NOTICE`·`QUESTION_TEMPLATE` 주요 값을 작업 로그용으로 스풀 백업(저장소 외부).
- 실행: 로컬 XE — `09`(컬럼 6개 삭제, 잔여 0). 원격 개발 DB(방식 B, 접두어 빈 값) — `04`(markdownMode=false 1행 정리) → `05`(OPTION_LAYOUT 추가, 기존 3문항 VERTICAL) → `06`(0행) → `07`(`SAMPLE-TEXT-001` 사본 키 제거 1행) → `08`(보정 0행, CHECK·NOT NULL 11건) → `09`(컬럼 6개 삭제, `CK_POPUP_YN_VALUES` 재생성).
- 변경(스크립트): `04`·`06`~`09`가 `DEFINE S = &1`로 접두어를 받아, README 안내대로 빈 값(`""`)을 넘기면 SP2-0137로 모든 문장이 실행되지 않는 문제를 원격 첫 실행에서 확인(04 첫 시도는 변경 없음). `COLUMN schema_prefix NEW_VALUE S` + `SELECT '&1'` 방식으로 바꿔 빈 값과 `POPUP.`을 모두 처리하도록 수정(원격·로컬에서 읽기 전용 확인 후 적용). 적용을 마친 `04_cleanup_markdown_fields_oracle.sql`·`05_question_option_layout_oracle.sql`은 `db/oracle/archive/`로 이동(설계 18 D-1·D-2)하고 참조 경로 수정.
- 문서: `db/oracle/README.md` 적용 현황·인자 안내, 설계 18 상태·D-1·D-2·L-1·L-4·D-6 체크리스트, `POPUP_ADMIN_UI_GAP.md`·`OPTION_LAYOUT_DEMO.md`의 05 경로.
- 검증: 스크립트별 결과 확인 조회 모두 0(잔여 FIXED·사본 키·비정상 값·삭제 대상 컬럼). 실DB 테스트(`PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest`, 롤백 전용)를 로컬 XE와 원격 개발 DB 각각에서 실행해 모두 통과. 원격 실행 후 팝업 4·템플릿 2·문항 3·선택지 4로 건수 변화 없음, `SAMPLE-TEXT-001` 제목·설명·본문 컬럼 값 유지 확인.
- 미실행: 서버 기동 후 WPF·관리자 화면 확인.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 커밋, main 미반영·미푸시. DB 변경은 로컬 XE·원격 개발 DB에 이미 반영됨(되돌릴 수 없는 컬럼 삭제 포함).

## 2026-09-28-10 — 데모 JSON v3 전환·설문/퀴즈 구형 분기 제거(설계 18 L-2) 및 관리자 IMAGE 미리보기 계약 반영(W-10)

- 이유: WPF 설문/퀴즈의 구형 분기(`content.questions`·`content.passingScore`·보기 value 목록 정답)는 Demo Mode 샘플만 쓰고 있어, 샘플을 계약서 v3 형태로 바꾼 뒤 분기를 제거. 관리자 미리보기는 IMAGE의 ADAPTIVE/FIT_TO_IMAGE 차이와 설명 배치를 재현하지 않아 WPF 표시와 달랐고, 설명 배치 옵션은 편집할 수 없었다.
- 변경(WPF, L-2): 데모 SURVEY/QUIZ를 최상위 `questions`·`passingScore`, `options[].isCorrect`, `questionScore`(각 50)로 변경. `PopupFactory`의 `content.questions`·`content.passingScore` fallback, `SurveyPopupContentDto.Questions/PassingScore`, `SurveyQuestionDto/SurveyQuestion.CorrectAnswers`, `QuizGrader`의 value 집합 채점 분기 삭제. 배점 없는 채점 문항은 0점(C-17 — 기존 100/문항 수 규칙 삭제). `SurveyAnswer.SelectedValues`를 삭제하고 필수 응답 검사를 `SelectedOptionIds` 기준으로 변경. 관련 주석 정리.
- 변경(웹, W-10): `imagePreviewLayout.ts` 추가 — WPF `ImagePopupView`·`PopupWindow`의 규칙과 상수(오른쪽 설명 260, 여백 56/190/300, 테두리 2, 작업 영역 90%/95%, 최소 창 280×300)로 설명 위치(AUTO는 가로/세로 0.8 이하면 오른쪽), 영역 비율(0.5~0.9, 그 외 0.75), ADAPTIVE 최대 크기(원본·요청 중 작은 값), FIT_TO_IMAGE 이미지·창 크기를 계산. `PopupPreview`는 이미지 원본 크기를 읽어 이 규칙으로 배치하고 FIT_TO_IMAGE 창 크기를 편집기에 알린다(FULLSCREEN 제외). 편집기에 모드별 안내 문구, 설명 위치·이미지 영역 비율 입력, 신규 기본값(AUTO·0.75), 저장 전 비율 범위 검사 추가, 실제 크기 모달은 FIT_TO_IMAGE 재계산 크기로 연다. 불러오기·저장 시 설명 위치 정규화.
- 변경(서버): IMAGE 저장 검증에 `descriptionPosition`(AUTO/RIGHT/BOTTOM)·`imageAreaRatio`(0.5~0.9) 검사 추가(값 없음은 통과), 테스트 1건 추가.
- 문서: 설계 18 L-2·W-10, 설계 15 §6, `zero-rule-web/POPUP_PREVIEW_WPF_PARITY.md`.
- 주요 파일: `popup-frameWork/Popup/Services/DemoPopupDataService.cs`, `Factories/PopupFactory.cs`, `Services/QuizGrader.cs`, `Models/SurveyAnswer.cs`, `Models/SurveyQuestion.cs`, `Dtos/SurveyPopupContentDto.cs`, `Dtos/SurveyQuestionDto.cs`, `Views/Contents/SurveyPopupView.xaml.cs`, `zero-rule-web/main/src/features/RgstPop/imagePreviewLayout.ts`, `PopupPreview.tsx`, `PopupEditorDialog.tsx`, `PopupService.java`.
- 검증: 데모 JSON을 node로 파싱해 구조 확인(SURVEY 3문항·QUIZ 2문항 최상위, content에는 제목·설명만). `Popup.csproj`를 참조하는 임시 콘솔(작업 폴더 밖)로 실제 데모 QUIZ를 `QuizGrader` 채점 — 전부 정답 100·통과, 복수 선택 일부 50·불합격, 단일 오답 50·불합격, 무응답 0·불합격. `dotnet build popup-frameWork/Popup.slnx --no-incremental` 경고 0·오류 0. `imagePreviewLayout.ts`를 TypeScript로 변환해 설계 15 §5 조건(팝업 400×700, 원본 750×1030, 요청 620×520, 설명 AUTO)에서 창 938×712로 WPF 측정값과 일치, 작업 영역 축소·최대 크기 보정·한 축만 지정한 경우도 확인. 서버 `:service:core:test --tests server.service.core.popup.*` 44건 — 42 통과, 2 skip(실DB), 실패 0. `pnpm --filter @zerorule/web build` 성공, 변경 파일 eslint 경고 없음.
- 미실행 검증: `--demo` 화면에서 SURVEY/QUIZ 제출·재도전, 관리자 편집기 브라우저에서 IMAGE 세 모드·설명 위치 미리보기 확인.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 커밋, main 미반영·미푸시.

## 2026-09-28-09 — 미사용 템플릿 버전·예약 표시 컬럼 삭제(설계 18 L-5 D-6)

- 이유: 문항 템플릿 버전 정책은 구현되지 않았고(저장마다 난수 그룹·버전 1·`CURRENT_YN='Y'`), 팝업의 로그인 시 표시·예약 표시 플래그와 예약 시각은 항상 N/NULL로만 쓰고 읽는 곳이 없다. 표시 시점은 노출 기간(`DISPLAY_START_AT`~`DISPLAY_END_AT`)과 WPF 폴링으로 정해지므로 정책 구현 대신 컬럼 삭제로 결정.
- 변경(DB): `QUESTION_TEMPLATE`에서 `TEMPLATE_GROUP_ID`·`TEMPLATE_VERSION`·`CURRENT_YN`과 `UK_QTEMPLATE_GROUP_VERSION`·`CK_QUESTION_TEMPLATE_VERSION`·`CK_QUESTION_TEMPLATE_CURRENT`·`UX_QUESTION_TEMPLATE_CURRENT` 삭제, `POPUP_NOTICE`에서 `SHOW_ON_LOGIN_YN`·`SHOW_ON_SCHEDULE_YN`·`SCHEDULED_AT`·`CK_POPUP_SCHEDULED_AT` 삭제, `CK_POPUP_YN_VALUES`는 나머지 Y/N 컬럼으로 재정의(`01`). 샘플 `02`는 템플릿을 이름으로 조회하도록 변경. 기존 DB용 `09_drop_unused_columns_oracle.sql` 추가(확인 조회 → `CURRENT_YN='N'` 템플릿 비활성화 → 인덱스·제약·컬럼 삭제 → YN CHECK 재생성, 멱등). 테이블은 삭제하지 않음.
- 변경(서버): `insertQuestionTemplate`에서 삭제 컬럼 제외, 팝업 MERGE INSERT에서 `SHOW_ON_*` 제외, 템플릿 목록 조회 조건에서 `CURRENT_YN` 제외. Java 코드 참조 없음.
- 변경(ERD): `scripts/export-popup-erwin.cjs`가 스냅샷 날짜를 인자로 받도록 바꾸고(기본 20260928) 누락된 `OPTION_LAYOUT` 한글명 추가. `ERD/model/popup_oracle_20260928_*`로 재생성(17 테이블, 224 컬럼, UNIQUE 11, CHECK 51, 인덱스 14)하고 2026-09-24 스냅샷 파일은 삭제(git 이력 보존), README를 0928 기준으로 갱신.
- 문서: `db/oracle/README.md` 09 절차, 설계 18 D-6.
- 주요 파일: `db/oracle/01_popup_schema_oracle.sql`, `02_popup_sample_oracle.sql`, `09_drop_unused_columns_oracle.sql`, `PopupMapper.xml`, `scripts/export-popup-erwin.cjs`, `ERD/model/*20260928*`.
- 검증: 서버 `compileJava compileTestJava` 및 `:service:core:test --tests server.service.core.popup.*` 43건 — 41 통과, 2 skip(실DB 테스트, 환경 변수 미지정), 실패 0. ERwin 생성기 실행 성공(컬럼 수 229 → 224 = 삭제 6 + `OPTION_LAYOUT` 1 반영 확인).
- 미실행: **`09`는 로컬 XE·원격 개발 DB 모두 미실행**(되돌릴 수 없는 컬럼 삭제라 개발자 실행으로 남김). 로컬 XE에 09를 실행하기 전까지 새 매퍼의 템플릿 저장과 실DB 테스트(`PopupQuestionDatabaseTest` 등)는 NOT NULL 위반으로 실패한다. `01`·`02`를 빈 스키마에 새로 실행하는 확인도 미실행.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 커밋, main 미반영·미푸시.

## 2026-09-28-08 — 크기 모드 이름·날짜 형식 단일화(설계 18 L-5 일부)

- 이유: 설계 18 L-5의 정책 항목 중 권장안이 분명한 항목을 확정. 서버·관리자 웹은 `RATIO`를 쓰는데 WPF와 데모 JSON은 `VIEWPORT_RATIO`도 받는 이중 이름, 서버 교체기에만 필요했던 epoch 초 날짜 허용이 남아 있었다.
- 결정: C-24 → `RATIO`로 단일화. C-22 → 날짜는 ISO 문자열만 허용. C-6 → `displayStartAt`/`displayEndAt` 선택 필드 유지. W-3 → L-0에서 완료된 것으로 정리. D-6(템플릿 버전 정책·미사용 컬럼 삭제)은 스키마 삭제를 동반해 결정 대기, W-10은 별도 기능 과제로 유지.
- 변경(WPF): `PopupFactory.ConvertPopupSizeMode`에서 `VIEWPORT_RATIO` 삭제(내부 enum `ViewportRatio` 유지), 데모 JSON 4건 `RATIO`로 변경, 관련 주석 수정. `FlexibleDateTimeOffsetJsonConverter` → `IsoDateTimeOffsetJsonConverter`로 이름을 바꾸고 숫자(epoch 초) 읽기 분기 삭제(쓰기 ISO "O" 유지).
- 변경(DB): `08_legacy_data_constraints_oracle.sql`에 SIZE_MODE 확인 조회(1-1), `VIEWPORT_RATIO → RATIO` 보정, `CK_POPUP_SIZE_MODE`(FIXED/RATIO/FULLSCREEN — 서버 `SIZE_MODES`와 동일) 추가. `01`에도 같은 CHECK 반영.
- 문서: 계약서 3.2 변경 항목에 `VIEWPORT_RATIO` 삭제 추가(sizeMode 표·ENUM·크기 처리 참고), `POPUP_OPTION_GUIDE.md` 크기 모드 표·주의 문구·§11, `db/oracle/README.md` 08 표, 설계 18 L-5 체크리스트.
- 주요 파일: `popup-frameWork/Popup/Factories/PopupFactory.cs`, `Services/DemoPopupDataService.cs`, `Dtos/IsoDateTimeOffsetJsonConverter.cs`, `Services/PopupApiService.cs`, `db/oracle/08_legacy_data_constraints_oracle.sql`, `db/oracle/01_popup_schema_oracle.sql`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`.
- 검증: 서버 WPF 응답 DTO의 날짜 필드가 모두 `@JsonFormat(STRING, WpfJson.DATE_TIME)`임을 확인. 로컬 XE에 `VIEWPORT_RATIO` 임시 행을 넣고 08 재실행 → RATIO 보정·`CK_POPUP_SIZE_MODE` 추가 OK, 기존 제약 SKIP, 결과 확인 0건, 임시 행 삭제. `dotnet build popup-frameWork/Popup.slnx`(`--no-incremental` 포함) 경고 0·오류 0. 서버·웹 코드 변경 없음.
- 미실행 검증: `--demo`에서 RATIO 크기 팝업 표시 확인, 원격 개발 DB 08 실행.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 커밋, main 미반영·미푸시.

## 2026-09-28-07 — 과거 데이터 기본값 분기 제거 및 DB 제약 추가(설계 18 L-4)

- 이유: 과거·이관 데이터를 위해 서버·WPF·관리자 웹에 흩어져 있던 기본값 보정(DISPLAY_MODE CASE, 크기 NULL 기본값, optionLayout null 보정, RATING5 매핑, TEXT 표시 플래그 추정)을 DB 보정과 제약으로 옮겨 코드 분기를 제거. 원격 개발 DB는 VPN 미연결로 조회할 수 없어, 보정·제약을 한 스크립트로 묶고 배포 전 실행 조건으로 둠.
- 변경(DB): `db/oracle/08_legacy_data_constraints_oracle.sql` 추가 — 확인 조회 4종 → DISPLAY_MODE 보정, 크기 NULL을 기존 서버 기본값으로 보정, RATING5를 SINGLE_CHOICE + HORIZONTAL로 이관(선택지 없으면 1~5 생성), TEXT `showHighlight`/`showBottomDescription`을 기존 fallback 규칙(문구 유무)으로 채움 → `CK_POPUP_DISPLAY_MODE`, 크기 8컬럼 NOT NULL, `CK_QUESTION_TYPE` 추가(이미 있으면 SKIP) → 표 주석 갱신. `01_popup_schema_oracle.sql`에 같은 제약 반영, L-0에서 보류한 `PASSING_SCORE` 주석 수정.
- 변경(서버): 매퍼 `popupEntityColumns`의 DISPLAY_MODE CASE 제거, `toResponseDto` 크기 기본값 제거, `PopupQuestionDto`의 null optionLayout → VERTICAL 보정 제거. `PopupQuestionRules`에 null 배치 명시 거부 조건 추가(`Set.of().contains(null)`이 NPE를 내던 문제 — 테스트로 발견). 테스트: null 배치·RATING5 거부 추가, 배치 누락 기본값 테스트를 거부 기대로 변경.
- 변경(WPF): `SurveyQuestionType.Rating5`와 `PopupFactory` RATING5 매핑·`SurveyPopupView` 분기·관련 주석 삭제. `TextPopupContentDto.ShowHighlight`/`ShowBottomDescription`을 `bool`(기본 false)로 바꾸고 `PopupFactory`의 문구 유무 추정 삭제.
- 변경(웹): `PopupEditorDialog`·`PopupPreview`의 TEXT 표시 플래그 null fallback 삭제(WPF와 동일하게 값이 없으면 숨김).
- 문서: 계약서 3.2(RATING5 삭제, TEXT 플래그 미지정 시 false), `db/oracle/README.md`(08 절차·적용 현황), 설계 18 L-4 체크리스트, `POPUP_OPTION_GUIDE.md`·`POPUP_USER_OPTION_GUIDE.md`·`OPTION_LAYOUT_DEMO.md`.
- 주요 파일: `db/oracle/08_legacy_data_constraints_oracle.sql`, `db/oracle/01_popup_schema_oracle.sql`, `PopupMapper.xml`, `PopupService.java`, `PopupQuestionDto.java`, `PopupQuestionRules.java`, `popup-frameWork/Popup/Factories/PopupFactory.cs`, `Dtos/TextPopupContentDto.cs`, `Models/SurveyQuestionType.cs`, `Views/Contents/SurveyPopupView.xaml.cs`, `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`, `PopupPreview.tsx`.
- 검증: 로컬 XE 현황 조회(DISPLAY_MODE 전부 SEQUENTIAL, 크기 NULL 0, RATING5 0, TEXT 플래그 보유) 후 임시 검증 행(비정상 DISPLAY_MODE, NULL 크기, 보기 없는/있는 RATING5, 플래그 없는 TEXT 3종 — `{}` 포함)을 넣고 08 실행 → 보정값·생성 선택지·플래그가 기존 fallback 결과와 일치, 제약 추가 OK, 재실행 시 0행·SKIP 확인, 임시 행 삭제(로컬 XE에는 제약이 남음). 서버 `:service:core:test --tests server.service.core.popup.*` 43건 전부 통과(로컬 XE 실DB 2건 포함). `dotnet build popup-frameWork/Popup.slnx` 경고 0·오류 0. `pnpm --filter @zerorule/web build` 성공.
- 미실행 검증: `01` 전체를 빈 스키마에 새로 실행하는 확인(변경은 컬럼 NOT NULL·CHECK 2개·주석), `--demo` 표시, 서버 기동 E2E.
- 주의: **원격 개발 DB에 08 미실행.** 크기 NULL 행이 있으면 L-4 서버 조회가 NPE로 실패하고, RATING5 문항이 있으면 L-4 WPF에서 해당 팝업 목록 변환이 실패하므로 08 실행 후 배포한다. D-1(`05`)·D-2(`04`) 원격 적용과 보관 이동도 미실행. ERwin 산출물(2026-09-24 스냅샷)은 변경 전 `01` 기준이다.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 커밋, main 미반영·미푸시.

## 2026-09-28-06 — content 중복 키 정리(설계 18 L-3)

- 이유: 관리자 저장 때 content 전체가 `CONTENT_OPTIONS`에 들어가고 조회 때 그 JSON이 정규 컬럼 위에 병합되어, 오래된 사본(특히 서버가 덧붙인 `completionRatio` 등 파생 키)이 실제 컬럼 값을 가리는 정합성 이슈. 모든 유형의 content 키가 모든 팝업에 저장되던 문제와 WPF가 읽지 않는 구 계약용 중복 키도 함께 정리.
- 변경(서버): `PopupContentAssembler`가 옵션 JSON을 먼저 넣고 정규 컬럼이 덮어쓰도록 순서를 바꾸고, `completionRatio`·`allowCloseBeforeCompletion`·`passingScore`·`validateRequiredQuestions`를 content에 만들지 않음. 컬럼 사본·파생 키 목록(`STORED_COPY_KEYS`)을 두어 조회 시 무시하고 저장 시 `CONTENT_OPTIONS`에서 제거(`withoutStoredCopies`). `toResponseDto`의 `content.questions` 중복 삽입과 `WpfPopupItem`의 content 키 제거 목록 삭제. `/apis/popup/info` 응답의 `adminQuestions`(웹 미사용, 요청마다 문항 쿼리 1회)와 `AdminPopupQuestion.correctValues`(`options[].isCorrect`와 중복) 삭제. 테스트는 새 조립 규칙·저장 형태로 수정하고 사본 무시·저장 필터 테스트 추가.
- 변경(웹): 저장 요청 content를 팝업 유형별 키(공통 Overlay·위치·폰트 + 유형별 WPF DTO·미리보기 키)만 남기도록 `contentForType` 추가. 편집 중 유형 전환 시 입력값은 유지. 타입에서 `AdminPopupInfo.adminQuestions`·`AdminPopupQuestion.correctValues` 제거.
- 변경(DB): `db/oracle/07_cleanup_content_option_copies_oracle.sql` 추가 — 11g 호환 정규식으로 `CONTENT_OPTIONS`의 사본·파생 키 쌍 제거(문자열·숫자·불리언·null 값만, 배열·객체 값은 남김), 멱등.
- 문서: 설계 18 L-3 체크리스트, `db/oracle/README.md`, `POPUP_OPTION_GUIDE.md`(SURVEY content 옵션), `POPUP_ADMIN_UI_GAP.md` §8.
- 주요 파일: `zero-rule-server/.../popup/PopupContentAssembler.java`, `PopupService.java`, `WpfPopupItem.java`, `AdminPopupQuestion.java`, `PopupAdminController.java`, `PopupAdminPayloads.java`, `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`, `zero-rule-web/sub/domain/src/model/PopupAdmin.ts`, `db/oracle/07_cleanup_content_option_copies_oracle.sql`.
- 검증: 서버 `gradlew --offline compileJava compileTestJava` 성공, `:service:core:test --tests server.service.core.popup.*` 42건 — 40 통과, 2 skip, 실패 0. 로컬 XE 실DB 테스트(`POPUP_TEST_DB_*` 지정) `PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest` 통과(롤백 전용). `pnpm --filter @zerorule/web build` 성공(변경 파일 lint 경고 없음). 07 치환식은 DUAL 샘플(이스케이프 따옴표·쉼표 포함 문자열, 값 안의 키 문자열, 배열 값, 첫 키 위치)로 확인 후 로컬 XE 실행 — 대상 0행(실행 전 `CONTENT_OPTIONS` 백업 스풀). WPF 코드 변경 없음(content 사본 참조 0건 확인).
- 미실행 검증: 관리자 수정 → 재조회 브라우저 확인, WPF 표시 E2E, 원격 개발 DB에서 07 실행.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 커밋, main 미반영·미푸시.

## 2026-09-28-05 — IMAGE 크기 모드 과거 값 FIXED 제거(설계 18 L-1)

- 이유: `imageSizeMode = FIXED`는 계약상 과거 호환 값인데 관리자 웹이 신규 IMAGE 팝업 기본값·메뉴로 계속 저장하고 있어, WPF 호환 매핑을 없애기 전에 생성 경로와 기존 데이터를 먼저 정리할 필요. 설계 18 L-1 순서(웹 → 서버 검증 → 데이터 → WPF → 문서)대로 반영.
- 변경(웹): `PopupEditorDialog` 신규 기본값을 `ADAPTIVE`로 바꾸고 "고정 영역" 메뉴 삭제. `normalizeImageSizeMode`로 IMAGE 팝업을 불러올 때·템플릿을 불러올 때·저장할 때 FIXED/빈 값/그 외 값을 `ADAPTIVE`로 정규화(선택 값이 메뉴 범위를 벗어나지 않게 표시 값도 같은 함수 사용).
- 변경(서버): `PopupService.validateAdminPopup`에 IMAGE `content.imageSizeMode` 검사 추가 — 값이 없으면 통과(WPF 기본 ADAPTIVE), ADAPTIVE/FIT_TO_IMAGE/FILL(대소문자 무관) 외 값은 거부. `PopupAdminQuestionsTest`에 FIXED 거부·현행 3값 허용 테스트 2건 추가.
- 변경(DB): `db/oracle/06_image_size_mode_adaptive_oracle.sql` 추가 — `CONTENT_OPTIONS`의 `"imageSizeMode":"FIXED"`(대소문자 무관)와 빈 값을 `ADAPTIVE`로 치환, 대상 목록·IMAGE 분포·잔여 건수 출력, 멱등. 팝업 창 `sizeMode`의 FIXED는 대상 아님. 샘플 SQL(`02`)에는 `imageSizeMode`가 없고 데모 JSON은 이미 ADAPTIVE라 수정 없음.
- 변경(WPF): `ImagePopupContentDto.ImageSizeMode` 기본값 `ADAPTIVE`, `PopupFactory.ConvertImagePopupSizeMode`의 `FIXED → Adaptive` 매핑 삭제(FIXED는 지원하지 않는 값으로 `ArgumentException`), `ImagePopupSizeMode.Adaptive` 주석 수정.
- 문서: 계약서 `POPUP_INTERFACE_SPEC.md` 3.1로 갱신(IMAGE 표·ENUM에서 FIXED 삭제, 미지정 시 ADAPTIVE·그 외 값은 변환 실패 명시), 설계 15, `POPUP_OPTION_GUIDE.md`, `db/oracle/README.md`(06 실행 절차·적용 현황), 설계 18 L-1 체크리스트 갱신.
- 주요 파일: `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`, `zero-rule-server/.../popup/PopupService.java`, `PopupAdminQuestionsTest.java`, `db/oracle/06_image_size_mode_adaptive_oracle.sql`, `popup-frameWork/Popup/Dtos/ImagePopupContentDto.cs`, `Factories/PopupFactory.cs`, `docs/interfaces/POPUP_INTERFACE_SPEC.md`.
- 검증: 서버 `gradlew --offline :service:core:test --tests server.service.core.popup.*` 39건 — 37 통과, 2 skip(실DB 필요), 실패 0(신규 IMAGE 테스트 2건 포함). `dotnet build popup-frameWork/Popup.slnx` 경고 0·오류 0. `pnpm --filter @zerorule/web build` 성공, `PopupEditorDialog.tsx` eslint 경고 없음. 로컬 XE(POPUP)에 06 실행 — 대상 0행(IMAGE 팝업 없음), 치환식은 DUAL 샘플 JSON으로 FIXED/fixed/빈 값만 ADAPTIVE로 바뀌고 FIT_TO_IMAGE·FILL·`sizeMode":"FIXED"`는 유지됨을 확인. `git diff --check` 통과.
- 미실행 검증: 관리자 웹에서 기존 FIXED 팝업 열기·저장 브라우저 확인, `--demo` IMAGE 팝업 표시, 서버 기동 후 FIXED 저장 요청 거부 HTTP 확인.
- 주의: **원격 개발 DB에는 06 미적용**(VPN 연결 필요). FIXED 행이 한 건이라도 남은 상태에서 이 WPF를 배포하면 해당 사용자의 팝업 목록 변환이 실패하므로, 원격 개발 DB에 06 실행 후 WPF를 배포한다.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 커밋, main 미반영·미푸시.

## 2026-09-28-04 — 팝업 미사용 소스 정리(설계 18 L-0)

- 이유: WPF 인터페이스가 3개 API로 통합된 뒤 남은 구 WPF-01~06 경로와 호출자 없는 코드를 제거. 특히 구 `PopupController`는 공개 경로(`/p/**`)에서 요청의 `userId`를 그대로 신뢰해 다른 사용자의 팝업 조회·숨김·응답 기록이 가능한 상태였다. 동작이 바뀌지 않는 삭제만 먼저 반영하고 구버전 데이터 분기는 이후 단계로 남김.
- 변경(서버): `PopupController`(`/p/api/popups` 목록·`/hide`·`/responses`·`/video-progress`·`/events`·`/statuses`)와 요청 payload 4개, `PopupService.getPopups`·`recordPopupEvent`·`getPopupStatuses`·`loadPublicQuestions`·1인자 `loadQuestions`, 매퍼 `upsertPopupEvent`·`selectPopupStatuses`, `PopupEventResponseDto`·`UserPopupStatusDto`, 호출자 없는 `WpfPopupItem.from(dto)`, 테스트 전용 호환 생성자(`WpfResultCommand` 9인자, `PopupQuestionDto` 11인자) 삭제. 테스트 호출부는 정식 생성자로 바꾸고, `PopupQuestionDatabaseTest`의 공개 목록 확인은 매퍼 노출 조회와 `WpfPopupItem.withoutAnswerKey`로 대체. `hidePopup`·`submitResponse`·`saveVideoProgress`는 `WpfResultProcessor`가 위임하므로 유지, 영상 스트리밍 `PopupVideoController`(`GET /p/api/popups/video`)도 유지. 매퍼 XML·WPF 서비스·컨트롤러·결과 요청 주석을 현행 구조로 수정.
- 변경(WPF): sample 베이스라인 `TextPopupWindow` 삭제. `PopupApiService`의 구 API 메서드 6개와 전용 헬퍼 4개, 구 요청/응답 DTO 파일 3개 삭제(`PopupSubmitAnswerRequestDto`는 `WpfResultDtos.cs`로 이동). 미사용 필드·멤버(`PopupResponseDto` 템플릿/반복 필드, VIDEO content의 완료 비율 사본, SURVEY `ValidateRequiredQuestions`, `PopupManager.Enqueue/Show/EnqueueRange`, `PendingCount`, `LastUser`/`HasToken`, `IsAccepted`, `IsVersionError`)와 주석 처리된 코드 삭제. 데모 게이트웨이의 구 클라이언트용 서버 재채점 `Grade()` 삭제(점수 누락 QUIZ 제출은 불합격). 설문 문자열 Tag 호환 분기 삭제, `SaveDoNotShowAgainAsync` 인라인, 영상 진행률의 no-op 인자를 없애고 `UpdateProgressSnapshot()`으로 이름 변경, 도달 불가 `goto case` 정리, `ImagePopupSizeMode.Adaptive` 주석을 확정 계약으로 수정. 구 API를 설명하던 `Popup/Docs/popup-json-mapping.md`·PostgreSQL DDL 삭제, `POPUP_OPTION_GUIDE.md`는 계약서 v3.0 안내로 교체.
- 변경(웹): 여는 코드가 없는 새 창 미리보기 페이지 `main/pages/popup-preview.tsx`와 `PopupPreview`의 `standalone` 분기 삭제. Markdown 제거 잔재(불필요한 괄호·들여쓰기·표식 주석) 정리, `PopupAdminApi.ts` 주석 위치 수정, `POPUP_PREVIEW_WPF_PARITY.md`를 현행 기준으로 재작성.
- 문서: 설계 18 L-0 상태 갱신, 설계 14 §3.2 반입 목록에서 미리보기 페이지 제거, `ERD/README.md`·`POPUP_ADMIN_UI_GAP.md`의 삭제 파일·메서드 언급 수정.
- 주요 파일: `zero-rule-server/.../popup/PopupService.java`, `PopupMapper.java/.xml`, `WpfPopupItem.java`, `WpfResultCommand.java`, `PopupQuestionDto.java`, 서버 popup 테스트, `popup-frameWork/Popup/Services/PopupApiService.cs`, `DemoPopupGateway.cs`, `Dtos/*`, `Views/**`, `zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx`, `PopupEditorDialog.tsx`.
- 검증: 서버 `gradlew --offline compileJava compileTestJava` 및 `:web:api`·`:service:core`·`:app` popup/wpf 테스트 66건 — 60 통과, 6 skip(실DB 필요), 실패 0(매퍼 메서드↔구문 1:1 검사 포함). `dotnet build popup-frameWork/Popup.slnx`(증분·`--no-incremental`) 경고 0·오류 0. `pnpm --filter @zerorule/web build` 성공(변경 파일 lint 경고 없음, 라우트 목록에서 `/popup-preview` 제거 확인). 삭제 심볼 잔존 참조 grep 0건(설명 주석 제외). `git diff --check` 통과.
- 미실행 검증: `--demo` 전체 팝업 표시·QUIZ 제출, 서버 기동 후 구 경로 404와 영상 스트리밍 확인, 관리자 미리보기 브라우저 확인.
- 보류: DDL `POPUP_NOTICE.PASSING_SCORE` 주석 수정은 미커밋 ERwin 산출물의 원본 DDL 해시와 충돌하므로 ERwin 작업 반영 후 진행. `offline-export/20260922`의 기존 반입 산출물은 삭제 파일을 포함하므로 반입 전 재생성 필요.
- 상태: 작업 브랜치 `worktree-popup-l1-image-size-fixed`에 ERwin 작업(2026-09-24-01)과 함께 커밋(L-1 작업의 기준 상태), main 미반영·미푸시. `popup-frameWork/Popup/appsettings.json`의 로컬 `DemoMode` 변경은 커밋에서 제외.

## 2026-09-28-03 — 팝업 구버전 분기·미사용 소스 조사 및 정리 TODO

- 이유: WPF 인터페이스가 3개 API(계약서 v3.0)로 통합되고 IMAGE 크기 모드·문항 구조·Markdown 제거 등이 확정된 뒤에도 구 계약용 코드와 과거 데이터 분기가 남아 있어, 폐쇄망 반입 전에 정리 대상과 순서를 확정할 필요.
- 변경: 팝업 소스(WPF `popup-frameWork/Popup`, 서버 popup/wpf 패키지·`PopupMapper.xml`, 관리자 웹 `features/RgstPop`·`PopupAdmin.ts`·`PopupAdminApi.ts`, `db/oracle`)를 조사해 미사용 소스와 구버전 데이터 분기를 `docs/design/18_팝업_구버전_분기_및_미사용_소스_정리_TODO.md`에 서버 S-1~20, 웹 W-1~10, DB D-1~6, WPF C-1~26으로 목록화하고, 변경 로직을 L-0(동작 변화 없는 삭제)~L-5(정책 결정) 단계로 정리. 설계 14 §8에 P1A 항목으로 연결. zero 공통 프레임워크는 대상에서 제외.
- 주요 확인 사항: ① 구 `PopupController`(`/p/api/popups?userId=`, `/hide`·`/responses`·`/video-progress`·`/events`·`/statuses`)가 공개 경로에서 `userId`를 신뢰하며 호출부 없음 — 우선 삭제 대상(`/p/api/popups/video`는 현행이라 유지). ② `imageSizeMode` FIXED는 계약상 과거 값이지만 관리자 웹 기본값·메뉴가 아직 생성하므로 WPF 매핑은 웹·데이터 정리 후 제거. ③ WPF의 `content.questions`·`content.passingScore`·`correctAnswers` 분기는 Demo Mode 샘플 JSON만 사용하므로 데모 JSON 전환이 선행 조건. ④ 서버가 `content` 전체를 `CONTENT_OPTIONS`에 저장하고 조회 시 덮어써 컬럼 값이 오래된 사본에 가려질 수 있는 정합성 이슈. ⑤ `05_question_option_layout_oracle.sql`은 원격 개발 DB 미적용이라 삭제 금지.
- 주요 파일: `docs/design/18_팝업_구버전_분기_및_미사용_소스_정리_TODO.md`, `docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md`.
- 검증: HEAD `5bfa543` 기준 참조 grep·호출 경로 추적과 CHANGELOG·설계 문서 대조로 수행한 정적 조사. 구 `PopupController` 매핑, 웹 FIXED 기본값, `TextPopupWindow` 무참조, 데모 JSON 구형 필드, `PopupFactory` FIXED/`content.passingScore` 분기는 직접 재확인. 소스 변경·빌드·실행 검증은 하지 않음.
- 상태: 문서만 작성, 코드 정리 미착수. 미커밋.

## 2026-09-28-02 — 문항별 선택지 가로·세로 배치 및 줄바꿈

- 이유: 설문·퀴즈 선택지는 직접 입력하고 각 문항에서 배치 방향을 개별 지정하도록 통일.
- 변경: 문항 편집기에 세로형(기본)/가로형 선택 추가. questions[].optionLayout을 문항 템플릿의 POPUP_QUESTION.OPTION_LAYOUT에 저장하고 관리자 조회·WPF 응답·정답 제거 경로에 유지. 웹 미리보기/WPF는 문항별 배치를 적용하고 가로형 너비 초과 시 줄바꿈. RATING5의 5열 전용 UI 및 자동 보기 생성 제거. DB 초기 스키마 및 기존 DB용 05_question_option_layout_oracle.sql 추가.
- 데모·문서: 1번/2번 문항 배치를 각각 선택하도록 데모 수정. 긴 문장·공백 없는 문자열·복수 선택 보기 포함. 사용자/옵션/JSON/API 계약 및 OPTION_LAYOUT_DEMO.md의 실행·확인 절차를 문항별 설정으로 정리.
- 주요 파일: PopupQuestionEditor.tsx, PopupPreview.tsx, PopupAdmin.ts, PopupQuestionDto/Entity.java, PopupMapper.xml, PopupService.java, WpfPopupItem.java, SurveyQuestionDto.cs, PopupFactory.cs, SurveyPopupView.xaml.cs, DemoWindow.xaml(.cs), DemoPopupDataService.cs, db/oracle/*.sql.
- 검증: 웹 타입 검사 및 WPF 빌드(경고 0/오류 0) 통과. 서버 관련 테스트 23건 통과/실DB 테스트 1건 생략(접속 정보 없음). JSON 왕복·문항별 혼합 배치·정답 제거 후 배치 유지·기본값/유효성·MyBatis 바인딩 검증. 로컬 .offline-verify/option-layout 하네스에서 설문·퀴즈 × 문항별 가로/세로 조합 × 폭 400/620/900 레이아웃 393건 통과. git diff --check 통과.
- 상태: 관련 코드·문서·SQL을 이번 main 커밋에 포함하며 푸시 결과는 원격 브랜치로 확인한다. DB SQL 적용·실제 DB 왕복·브라우저 화면·데모 창 버튼 클릭/제출·배포는 미실행. 서버 배포 전에 기존 DB에 컬럼 추가 SQL 적용 필요.
- 후속(기존 DB 적용): 로컬 XE(`//localhost:1521/XEPDB1`, POPUP 계정)에 `05_question_option_layout_oracle.sql` 실행(`NLS_LANG=KOREAN_KOREA.AL32UTF8`, `WHENEVER SQLERROR EXIT FAILURE`). 실행 전 컬럼 없음 확인 → 실행 후 `OPTION_LAYOUT VARCHAR2(10 CHAR) NOT NULL DEFAULT 'VERTICAL'`, 제약 `CK_QUESTION_OPTION_LAYOUT`(VERTICAL/HORIZONTAL) 생성, 기존 문항 3행 모두 VERTICAL. **원격 개발 DB(192.168.114.71:4004/XE)는 TCP 연결 불가(VPN 미연결)로 미실행** — 연결 후 `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @05_question_option_layout_oracle.sql` 실행 필요. 적용 후 서버 기동·실DB 왕복 테스트는 미실행. `db/oracle/README.md`에 적용 현황 기록.

## 2026-09-28-01 — 백엔드 독립형 WPF Client API 계약서 v3.0 정리

- 이유: 별도 백엔드가 기존 zero-rule-server 구현·DB·관리자 API를 재사용하지 않고 새로 구축되는 경우에도 제공되는 C# WPF 클라이언트와 연동할 수 있도록 인터페이스 문서의 책임 범위를 분리.
- 변경: `docs/interfaces/POPUP_INTERFACE_SPEC.md`를 v3.0으로 재구성. 관리자 API, DB 매핑, Java/Spring 내부 클래스, 기존 서버 설정·구형 WPF API 설명을 본문 계약에서 제거하고, WPF가 실제 사용하는 로그인·최종 팝업 조회·결과 일괄 전송 3개 API와 HTTP/JSON 규약만 남겼다. 백엔드가 활성·기간·대상·숨김·완료 판정을 끝낸 최종 목록을 반환해야 한다는 책임 경계를 명시하고, WPF의 로컬 QUIZ 채점·VIDEO 완료 판정·결과 큐 저장·재전송 규칙을 별도 절로 정리했다.
- 계약 보강: popupType별 TEXT/IMAGE/VIDEO/SURVEY/QUIZ content, popupPosition, IMAGE ADAPTIVE/FIT_TO_IMAGE/FILL 및 descriptionPosition/imageAreaRatio, 문항·정답 키, resultType, 결과 status, resultId 멱등 처리, 401 재인증 1회 재시도, 426 pending 보존 규칙, ENUM 요약과 신규 백엔드 구현 체크리스트를 포함했다.
- 기준 소스: `PopupApiService.cs`, `PopupResultQueue.cs`, `WpfLoginClient.cs`, `SsoAuthHeaderProvider.cs`, WPF DTO 및 `PopupFactory.cs`의 현재 main 구현을 기준으로 필드와 처리 흐름을 대조했다.
- 주요 파일: `docs/interfaces/POPUP_INTERFACE_SPEC.md`, `version-history/CHANGELOG.md`.
- 검증: 현재 main의 WPF 호출 경로·DTO·Factory·결과 큐 구현과 문서 내용을 대조. 문서 변경만 수행했으며 WPF 빌드, 서버 실행, 신규 백엔드 E2E 테스트는 수행하지 않음.
- 상태: 인터페이스 문서 변경 커밋 `218943c` main 반영 완료. 변경 이력까지 main에 반영하며 별도 배포 변경 없음.

## 2026-09-24-01 — 팝업 Oracle ERwin XML 초안 및 역공학 DDL 생성

- 이유: 현재 팝업 DB 구조를 ERwin에서 검토할 수 있는 교환 파일 준비. 기존 바이너리 모델은 현재 Oracle DDL과 자동 동기화되지 않음.
- 변경: Oracle 초기 DDL에서 팝업용 조직 마스터를 포함한 17개 테이블·229개 컬럼·PK 17개·FK 25개·UNIQUE 12개를 추출해 CA/신형 erwin 네임스페이스별 XML 초안 생성. 한글 논리명과 영문 물리명, 타입·NULL 여부·키 참조 포함. 삭제 후보와 템플릿 버전 컬럼은 보존. 전체 물리 정의용 역공학 SQL, 원본 해시·추출 결과 manifest, 재생성 스크립트와 안내 문서 추가.
- 주요 파일: `scripts/export-popup-erwin.cjs`, `ERD/model/popup_oracle_20260924_*`, `ERD/model/README_popup_oracle_20260924.md`.
- 검증: 생성기 실행 성공. 두 XML의 .NET XML 파싱, 객체 수, ID 중복 없음, 참조 해소, 추출 정의 대비 컬럼 타입·NULL 여부 대조 통과. `git diff --check` 통과. SQL에는 CHECK 50개·시퀀스 12개·인덱스 15개를 포함. DB 실행·접속은 하지 않음.
- 상태: 미커밋. ERwin 및 버전별 XSD가 없어 실제 가져오기 호환성 미검증. XML의 CHECK·기본값·ON DELETE는 설명으로 보존하며 전용 물리 메타모델 객체는 미구현; 전체 물리 정의는 동봉 SQL 기준. 다이어그램 배치 미포함. 기존 `.erwin` 파일과 애플리케이션·DB 변경 없음.

## 2026-09-23-05 — 단일 EXE 자동 업데이트 최하위 TODO 정리

- 이유: 런타임 포함 단일 EXE 교체와 서버 그룹별 순차 배포 방향을 후속 개선 과제로 보존하고 기존 반입·안정화 작업과 우선순위를 구분.
- 변경: 설계 17에 PowerShell 교체·백업·기동 확인·복구, MAJOR/MINOR/PATCH 기본 정책과 별도 긴급도, 그룹별 일정·재접속·재시도 분산, 트래픽 산정, 426 최소 버전과의 충돌 방지, 진행 중 팝업·미전송 큐 보존, CrashGuard·Mutex 연계, 검증 기준을 문서화. 설계 14에 P3(최하위·명시적 착수 요청 전 이행 금지), 설계 09에 후순위 링크 추가. 다른 TODO 완료·일반 개선/검증/배포 요청·방식 논의를 착수 근거로 삼지 않는 조건 명시. API 필드는 미구현 후보로 명시.
- 주요 파일: docs/design/17_WPF_단일_EXE_자동업데이트_TODO.md, docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md, docs/design/09_전환계획_및_미결사항.md.
- 검증: 기존 버전 검사·업데이트 안내·CrashGuard·Mutex 코드 및 TODO 우선순위 대조. 관련 문서 링크 존재, 세 문서의 명시적 착수 조건, 미완료 체크리스트 및 git diff --check 검증 통과. 문서 변경으로 빌드·실행 테스트는 수행하지 않음.
- 상태: 문서 작성, 기능 미구현·미착수. 이번 main 커밋에 포함하며 푸시 결과는 원격 브랜치로 확인한다. 이 작업에서 배포 변경 없음.

## 2026-09-23-04 — 주 모니터 팝업 표시 위치 옵션

- 이유: 부모 창 위치와 무관하게 주 모니터 지정 위치에 팝업을 표시하는 요구사항 반영.
- 변경: content.popupPosition으로 중앙 및 8방향 위치 선택. 누락·잘못된 값은 중앙. 관리자 웹 선택과 WPF 표시를 연결하고 순차·동시·이미지 크기 변경에 공통 적용. 전체 화면은 주 모니터 사용.
- 주요 파일: PopupOptions.cs, PopupFactory.cs, PopupManager.cs, PopupWindow.xaml.cs, PopupEditorDialog.tsx, docs/design/16_popup_position.md.
- 검증(WPF): 3모니터 환경(주 모니터 2560x1440, 작업 영역 2560x1392)에서 실제 WPF 창을 생성하고 Win32 GetWindowRect로 좌표 확인. 두 보조 모니터에 각각 부모 창을 배치하여 77개 검사씩 총 154개 통과. FIXED/RATIO/AUTO × 9개 위치, 창 크기 변경, 누락·null·숫자·미지원 값의 중앙 기본값, 대소문자·공백, PopupManager 순차/동시 표시, FULLSCREEN 주 모니터 전체 영역 확인. 검증 하네스는 로컬 .offline-verify/position에 보관(Git 제외). 주 모니터 배율 변경 검증은 미실행.
- 검증(웹): pnpm --filter @zerorule/web build 성공(타입 검사·페이지 생성 포함). 기존 파일의 lint 및 Next.js runtime config 폐기 예정 경고가 있으나 빌드 오류 없음. standalone 패키지를 임시 127.0.0.1:3107에서 실행해 /login/ 및 JS 정적 파일 HTTP 200 확인 후 종료. 실제 백엔드 저장·조회 왕복은 미실행.
- 배포(WPF): Release/win-x64/self-contained/single-file 게시 후 D:/work/PopupProject2026/dist/Popup.exe 갱신(85,666,721바이트). 기존 파일은 dist/Popup.before-position-20260923.exe로 백업. 게시본과 배포본 SHA256 일치: 55F930B61D4E18432277615C16C6CCB55C36749F8AA4B21A0981BADB8C620872. 배포본 --demo 기동 후 텍스트 버튼 실행, 실제 팝업 rect (790,286)-(1770,1106)이 주 모니터 작업 영역 중앙임을 확인하고 테스트 프로세스 종료. 최초 UI Automation 최상위 열거에서 소유 팝업이 누락되어 Win32 EnumWindows로 확인.
- 웹 패키지: D:/work/PopupProject2026/dist/admin-web-position-20260923 (standalone + static + public + start.cmd). 대상 서버 미지정으로 상시 웹 서비스 반영은 미실행. 기존 설정(API_BASE_URL 미지정)을 유지하며 실제 API 연동 시 해당 환경의 백엔드·프록시 필요.
- 상태: WPF 로컬 dist 배포 완료, 웹 배포 패키지 생성·기동 검증 완료. 관련 소스·문서·검증 이력을 이번 main 커밋에 포함하며 푸시 결과는 원격 브랜치로 확인한다. 배포 바이너리는 Git 제외 유지.

## 2026-09-23-03 — IMAGE 크기 모드 계약 정리(ADAPTIVE/FIT_TO_IMAGE/FILL), 트레이 재표시 작업 표시줄 복구

- 이유: `2026-09-23-02` 실행 검증에서 작은 팝업의 IMAGE ADAPTIVE가 이미지를 좌우로 자르는 것이 확인됐다. 원인을 추적한 결과 `imageSizeMode` 세 값이 "팝업 크기와 이미지 크기 중 무엇이 기준인가"를 다르게 정의하는데 WPF 구현이 그 구분을 지키지 않고 있었다. 함께 확인된 `RecommendedSizeChanged` 미구독 문제로 FIT_TO_IMAGE는 팝업 크기를 바꾸지 못하는 상태였다.
- 계약 확정: ADAPTIVE는 팝업 width/height가 기준이고 이미지는 배정된 영역 안에 맞춰지며 imageWidth/imageHeight는 최대 표시 크기로만 쓴다. FIT_TO_IMAGE는 imageWidth/imageHeight가 1순위이고 없으면 원본 크기를 쓴 뒤 그 결과로 팝업 크기를 재계산한다. FILL은 팝업 width/height가 기준이고 이미지가 영역을 꽉 채운다. 과거 값 FIXED는 ADAPTIVE와 동일하게 처리한다.
- 변경(크기 계산 분리): `ApplyAdaptiveLayout()`이 모드에 따라 경로를 나눈다. `TryApplyRequestedImageSize()`는 FIT_TO_IMAGE에서만 호출하고, ADAPTIVE는 신규 `ApplyAdaptiveImageSizing()`이 담당한다. 이전에는 모드와 무관하게 지정 크기가 먼저 절대값으로 적용돼, 지정 크기가 팝업이 내준 칸보다 크면 컨테이너가 칸을 넘쳐 잘렸다.
- 변경(ADAPTIVE): `PopupImage`·`ImageContainer`의 Width/Height를 해제하고 정렬을 Stretch로 되돌린 뒤, 신규 `ResolveAdaptiveMaximum()`으로 원본 크기와 요청 크기 중 작은 값을 MaxWidth/MaxHeight에 넣는다. 원본을 상한에 포함해 작은 이미지의 확대를 막는다. `ImagePopupView.xaml`의 `PopupImage` 기본 정렬도 Center에서 Stretch로 바꿨다 — Center이면 Uniform이어도 요소가 영역 크기와 무관하게 자기 크기를 유지해 넘친 부분이 잘린다.
- 변경(배치/크기 책임 분리): `ApplyLandscapeLayout()`·`ApplyPortraitLayout()`·`ApplySquareLayout()`에서 `PopupImage.MaxWidth/MaxHeight` 고정값(820x430 등)과 추천 팝업 크기 전달(920x680 등)을 제거했다. 배치 메서드는 행·열 구성과 여백만 담당한다.
- 변경(FIT_TO_IMAGE): 신규 `ApplyFitToImageGridSizing()`으로 이미지 칸을 Auto, 설명 칸을 팝업 크기 계산에 쓴 고정 값으로 맞춰 고정 크기 컨테이너가 비율 칸을 넘치지 않게 했다. `TryApplyRequestedImageSize()`에 작업 영역 90% 기준 축소를 추가했고(자동 계산 경로에만 있던 보정), `ApplyFitToImageSize()`의 세로형 판단을 비율 기준에서 `ResolveDescriptionPosition()` 기준으로 바꿔 배치와 크기 계산이 어긋나지 않게 했다.
- 변경(팝업 크기 반영): `PopupWindow`가 `ImagePopupView.RecommendedSizeChanged`를 구독한다. 이 이벤트는 저장소 어디에서도 구독되지 않아 FIT_TO_IMAGE 계산 결과가 버려지고 있었다. 핸들러는 `SizeToContent`를 Manual로 바꾼 뒤 `PopupOptions`의 Minimum/Maximum과 작업 영역 95%(설계 11과 같은 기준)로 보정해 적용하고 창을 다시 중앙에 맞춘다. FULLSCREEN은 제외한다.
- 변경(Demo Mode 창): `ShowMainWindowMenuItem_Click()`의 Demo 분기에서 `ShowInTaskbar`를 복구하고 최소화 상태도 되돌린다. `DemoWindow_Closing`이 창을 숨기며 `ShowInTaskbar=false`로 두기 때문에, X로 닫았다 트레이로 다시 연 Demo Mode 창은 화면에는 보이지만 작업 표시줄 버튼이 없었다. API 모드 분기에는 같은 복구가 이미 있었다.
- 문서: `docs/design/15_IMAGE_팝업_크기모드_정리.md` 추가. `ImagePopupContentDto`의 `ImageSizeMode`·`ImageWidth`·`ImageHeight` 주석을 확정된 계약으로 갱신(기존 주석은 FIXED/FIT_TO_IMAGE 두 값만 언급).
- 주요 파일: `popup-frameWork/Popup/Views/Contents/ImagePopupView.xaml(.cs)`, `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml.cs`, `popup-frameWork/Popup/Dtos/ImagePopupContentDto.cs`, `popup-frameWork/Popup/App.xaml.cs`, `docs/design/15_IMAGE_팝업_크기모드_정리.md`.
- 검증: `dotnet build popup-frameWork/Popup/Popup.csproj` 오류 0·경고 0. 로컬 `Popup.exe --demo`로 `DEMO-IMAGE-001`(팝업 FIXED 400x700, imageWidth 620·imageHeight 520, 원본 `Media/demo-image.jpg` 750x1030) 기준 세 모드 확인 — ADAPTIVE는 창 480x700 유지에 이미지 전체가 잘림 없이 표시, FIT_TO_IMAGE는 창이 938x712로 재계산·재중앙 배치되고 계산식(622+260+56, 522+190)과 일치, FILL은 창 480x700 유지에 이미지가 영역을 꽉 채움. FIT_TO_IMAGE·FILL은 데모 JSON의 `imageSizeMode`만 임시로 바꿔 확인한 뒤 되돌렸다(`git status` 기준 데모 파일 변경 없음). 트레이 재표시 후 창 확장 스타일에 `WS_EX_APPWINDOW`가 설정되고 작업 표시줄에 버튼이 표시되는 것도 확인.
- 미실행 검증: 외부 URL 이미지(다운로드 경로), VIEWPORT_RATIO·FULLSCREEN 팝업과의 조합, 폐쇄망 환경 재확인.
- 상태: main 반영.

## 2026-09-23-02 — IMAGE 설명 영역 분리·공통 배치 옵션 추가

- 이유: 작은 FIXED/VIEWPORT_RATIO 창에서 IMAGE ADAPTIVE 사용 시 이미지와 설명이 같은 가변 영역을 경쟁해 이미지가 좌우로 억지로 맞춰지는 것처럼 보이는 문제를 줄이고, 이미지 크기 모드와 설명 배치 정책의 책임을 분리.
- 변경(WPF DTO/모델): IMAGE content 공통 옵션 descriptionPosition(AUTO/RIGHT/BOTTOM, 기본 AUTO)과 imageAreaRatio(기본 0.75, 유효 범위 0.5~0.9) 추가. ImageDescriptionPosition 모델을 추가해 문자열 옵션을 화면 코드에서 직접 비교하지 않도록 구성.
- 변경(WPF 화면): ImagePopupView가 ADAPTIVE와 FIT_TO_IMAGE 모두 동일한 설명 배치 옵션을 사용하도록 변경. AUTO는 기존 의도대로 세로형(비율 <= 0.8)은 RIGHT, 그 외는 BOTTOM을 선택하고, 명시값은 이미지 비율과 무관하게 적용. 설명 표시 시 이미지/설명 영역을 imageAreaRatio로 먼저 분리하고 각 영역 안에서 이미지는 Stretch=Uniform으로 원본 비율을 유지. showDescription=false이면 설명 영역을 제거하고 이미지가 전체 영역을 사용.
- 변경(Demo Mode): IMAGE 샘플에 descriptionPosition: AUTO, imageAreaRatio: 0.75를 추가하고 설명 표시를 켜 공통 레이아웃을 바로 확인할 수 있게 변경.
- 호환성: 기존 JSON에 신규 필드가 없어도 AUTO/0.75 기본값으로 동작. FILL은 전체 배경형 전용 View라 설명 영역을 사용하지 않아 이번 옵션 적용 대상에서 제외.
- 주요 파일: popup-frameWork/Popup/Dtos/ImagePopupContentDto.cs, Models/ImageDescriptionPosition.cs, Views/Contents/ImagePopupView.xaml.cs, Factories/PopupFactory.cs, Services/DemoPopupDataService.cs.
- 검증: `dotnet build popup-frameWork/Popup/Popup.csproj` 성공(오류 0·경고 0). Demo Mode의 DEMO-IMAGE-001(팝업 sizeMode FIXED 400x700, 원본 `Media/demo-image.jpg` 750x1030 → 비율 0.728)을 로컬에서 실행해 확인 — AUTO가 의도대로 RIGHT로 해석되어 설명이 이미지 오른쪽에 배치되고 열 비율도 0.75/0.25로 적용됐다.
- 미해결(실행 중 확인된 이슈): 같은 조건에서 이미지가 좌우로 잘려 보인다. `TryApplyRequestedImageSize()`가 content의 `imageWidth`/`imageHeight`(620x520)를 `PopupImage.Width/Height`와 `ImageContainer.Width/Height`에 절대값으로 지정하는데, 이 적용이 레이아웃 계산 뒤에 일어나고 가용 폭으로 제한되지 않는다. 400폭 창에서 이미지 열은 약 300이라 622폭 컨테이너가 넘쳐 잘린다. `imageAreaRatio` 도입만으로는 해소되지 않으므로 지정 크기를 가용 공간 기준으로 축소하는 보정이 별도로 필요하다. 설명 열도 0.25 적용 시 약 75폭이라 문구가 3~4자 단위로 줄바꿈된다.
- 상태: main 반영.

## 2026-09-22-10 — 변경 이력 문체 규칙 적용(잔여 대화체 정리)·프로토타입 단계 역할 표현 기준 추가

- 이유: 2026-09-22에 정한 변경 이력 문체 규칙(AGENTS.md "변경 이력 문체")이 과거 항목 일부에 적용되지 않은 채 남아 있어 정리. 더불어 대화 주어를 걷어내는 과정에서 현재 존재하지 않는 역할(`운영 담당`)을 쓰는 문제가 드러나, 프로토타입 단계의 역할·환경 표현 기준을 규칙에 명시.
- 변경(`version-history/CHANGELOG.md`): 잔여 대화체 7곳을 기술 서술로 교체 — `2026-09-22-09` 이유·`.gitignore` 변경 사유, `2026-09-20-04` 이유, `2026-09-20-04` 검증의 작업 트리 표현, `2026-09-20-06`·`2026-09-20-05` 이유, `2026-09-20-05` 검증의 원격 DB 적용 문구. 요청 원문 인용 제거, 주체는 행위 중심 서술로 대체. 사실 관계·검증 결과·미실행 표시는 그대로 두었다.
- 변경(`AGENTS.md`): "변경 이력 문체" 절에 프로토타입 단계 기준 추가 — 개발자 1명·운영자 없음이므로 `운영 담당`·`운영 기준`·`운영 승인` 같은 없는 역할과 절차를 만들지 않고, 환경은 `로컬`/`원격 개발 DB`/`테스트`로 구분한다. `운영 토큰`·`운영 DB`처럼 장래 운영 환경을 가리키는 도메인 표현은 허용. 권장 이유 예시에서 `운영 기준 변경`을 빼고 `반입 준비`를 넣었으며, 같은 취지의 피함/권장 예시 한 쌍을 추가했다.
- 유지: `사용자 ID`, `사용자 식별 어댑터`, `사용자 모니터/PC`, `사용자가 기다리지 않도록`, `해당 사용자가 없습니다`처럼 시스템 도메인 용어로서의 "사용자"는 규칙대로 그대로 둔다(잔여 11곳).
- 검증: 문서만 수정했고 코드·설정 변경 없음(빌드·테스트 해당 없음). `git diff`로 두 파일의 변경 범위가 문구에 한정됨을 확인했고, 기존 항목에 `사용자 요청`·`사용자 지시`·`운영 담당` 표현이 남아 있지 않음을 검색으로 확인(이 항목이 규칙을 설명하며 인용한 것은 제외). 두 파일 모두 UTF-8·CRLF 유지.
- 후속(폐쇄망 반입 패키지 재생성): 기존 `offline-export/20260922/` 패키지가 커밋 `89e1e68` 시점 산출물이라 이후 변경(worktree 2개 병합분 + 이번 문체 수정)이 빠져 있어 현재 HEAD 기준으로 갱신했다. 갱신 파일 8개 — 4-docs: `AGENTS.md`, `version-history/CHANGELOG.md`, `db/oracle/README.md`, 신규 `db/oracle/04_popup_web_menu_oracle.sql`(MANIFEST-4-docs에도 추가) / 3-popup-frameWork: `VideoPopupContentDto.cs`, `PopupFactory.cs`, `VideoPopupView.xaml(.cs)` / 2-zero-rule-web: `PopupEditorDialog.tsx`. `1-zero-rule-server`·`5-offline-extention`·`6-offline-packages`는 변경 없어 기존 tar 그대로 재사용(SHA256 동일 확인). 두 README의 기준 커밋 표기를 `a37ff76`으로 갱신.
- 검증(패키지): `2·3·4-*.tar` 재생성 후 `SHA256SUMS.txt` 재작성 → `sha256sum -c` 6/6 OK. `popup-offline-20260922.tgz`(1~5, 189,582,119바이트)·`팝업프로젝트_초기세팅파일.tgz`(1~6, 289,577,340바이트) 재압축 후 구성 파일 목록이 이전과 동일함을 확인. 후자를 임시 폴더에 풀어 `sha256sum -c` 6/6 OK, 내부 4-docs·3-popup-frameWork·2-zero-rule-web의 갱신 파일 6개가 저장소 현재 내용과 바이트 단위로 일치함을 `cmp`로 확인. 미실행: 폐쇄망에서의 실제 빌드·반입.
- 상태: 문서 수정은 커밋 `a37ff76` 푸시 완료. 반입 패키지는 `.gitignore` 대상이라 저장소에 포함되지 않는다(로컬 `offline-export/20260922/`).

## 2026-09-23-01 — Demo Mode 관리 화면 재열기 예외 수정

- 이유: Demo Mode 선택 화면을 X 버튼으로 닫은 뒤 트레이의 "관리 화면 열기"를 선택하면, 이미 Close된 `DemoWindow` 인스턴스에 `Show()`를 다시 호출해 `InvalidOperationException`이 발생하는 문제 확인.
- 원인: API 모드 `MainWindow`는 `Closing` 이벤트에서 Close를 취소하고 `Hide()` 처리하지만, Demo Mode의 `DemoWindow`에는 같은 보호 로직이 없었다.
- 변경(WPF): `App.OnStartup()`에서 `DemoWindow.Closing`을 `DemoWindow_Closing`에 연결. 일반 X 버튼에서는 `e.Cancel=true` 후 `Hide()` 처리하고, 트레이의 실제 "종료"에서는 `_isExiting=true` 상태이므로 정상 Close되도록 구성.
- 영향 범위: 실서버/API 모드의 `MainWindow` 동작은 기존과 동일. 이번 예외는 Demo Mode 전용 경로에서 발생하던 문제를 수정.
- 주요 파일: `popup-frameWork/Popup/App.xaml.cs`.
- 검증: `dotnet build popup-frameWork/Popup/Popup.csproj` 성공(오류 0·경고 0). 로컬에서 `Popup.exe --demo` 실행 후 Demo Mode 창에 WM_CLOSE를 보내 X 버튼 경로를 재현했고, 창 핸들이 유지된 채 숨겨지며 프로세스가 살아 있음을 확인. 이어서 트레이 메뉴 `관리 화면 열기`로 같은 핸들의 창이 예외 없이 다시 표시되고 `이미지 팝업 열기`까지 정상 동작하는 것, 트레이 `종료`로 프로세스가 정상 종료되는 것을 확인.
- 후속 확인 필요: 재표시 경로에서 `ShowInTaskbar`가 복구되지 않는다. `DemoWindow_Closing`이 `ShowInTaskbar=false`로 두는데 `ShowMainWindowMenuItem_Click`의 Demo 분기는 `Show()`·`Activate()`만 호출해, X로 닫았다 다시 연 Demo Mode 창에는 작업 표시줄 버튼이 없다(재표시 후 확장 스타일에 WS_EX_APPWINDOW가 없음을 확인). API 모드 `_mainWindow` 분기에는 `ShowInTaskbar=true` 복구가 들어 있다.
- 상태: main 반영 완료.

## 2026-09-22-09 — worktree 브랜치 2개 main 병합, 확장 바이너리·worktree `.gitignore` 등록

- 이유: 미반영 변경과 미병합 브랜치가 남아 있는지 점검하고 저장소 상태를 정리. 확인 결과 main·두 worktree 브랜치 모두 작업 트리가 깨끗하고 origin과 동기화돼 있어 새로 푸시할 미커밋 변경은 없었고, 남은 것은 main에 병합되지 않은 브랜치 2개와 추적되지 않는 파일뿐이었다. 두 브랜치는 main에 병합하기로 결정했다.
- 병합 1 — `worktree-fix-start-dev-command-quote`(커밋 `6efc4fd`, 기록 2026-09-20-04): main에 이미 같은 `-Command` 괄호 수정이 들어가 있어 코드는 동일했다. `shell/start-dev.ps1` 주석만 충돌 — 파일의 다른 주석과 맞춰 한글 원인 설명을 남기고 영문본은 버렸다. 병합 커밋 `f9408ce`.
- 병합 2 — `worktree-popup-web-menu-data`(커밋 `497f1ad`·`f1eac89`·`4502089`, 기록 2026-09-20-05·-06): WPF·웹 코드(`PopupFactory`, `VideoPopupView.xaml(.cs)`, `VideoPopupContentDto`, `PopupEditorDialog.tsx`)는 main의 후속 작업(폰트 크기 `IBodyFontSizeAware`, QUIZ 정답 키)과 같은 파일을 건드렸으나 자동 병합됐다. 충돌 2건을 수동 해소: `db/oracle/README.md` 실행 순서 표에 `04_popup_web_menu_oracle.sql`·`04_cleanup_markdown_fields_oracle.sql` 두 행을 모두 두고 번호만 같고 서로 독립임을 주석으로 명시, `version-history/CHANGELOG.md`는 날짜별 순번 충돌(둘 다 2026-09-20-04)로 웹 메뉴 항목을 `-05`, 옵션 정합성 항목을 `-06`으로 재번호. 병합 커밋 `03da3b0`.
- 변경(`.gitignore`, 대용량 확장 바이너리·작업용 체크아웃 추적 제외): `offline-extention/`(VS Code 확장 `.vsix` 5개, 총 175MB — `ms-dotnettools.csharp` 하나가 131MB로 GitHub 파일 제한 초과), `.claude/worktrees/`(작업용 worktree 체크아웃) 추가. 두 경로 모두 커밋하지 않는다.
- 검증: WPF `dotnet build Popup/Popup.csproj -c Debug`(소스 `.offline-cache/packages`) 경고 0·오류 0. 웹 `npx tsc --noEmit -p main/tsconfig.json` 오류 0. `shell/start-dev.ps1` 파싱 오류 0. **미실행**: 병합된 기능의 실제 동작 확인(WPF 영상 재생 옵션 6개, 브라우저에서 숨김 일수 저장 왕복, 사이드바 "팝업 관리 > 팝업 등록" 표시), 서버 테스트, 웹 lint.
- 상태: main에 병합·커밋 후 origin/main 푸시. worktree 브랜치 2개는 삭제하지 않고 그대로 뒀다.

## 2026-09-22-08 — Word 인터페이스 정의서 v2.0 저장소 반입 (QUIZ 재채점 정책 반영)

- 이유: 설계 14 §1 "Word 인터페이스 정의서 최신화". `D:\work\PopupProject2026\docs\`에 전달된 v2.0 기준본(`WPF_Popup_API_Interface_Baseline_With_Admin_Content_Options.docx` — POPUP_INTERFACE_SPEC.md v2.0과 같은 구조·내용)을 저장소에 넣는다.
- 변경: `docs/interfaces/WPF_Popup_API_Interface_v2.0.docx` 추가. 기준본 `word/document.xml`에서 2026-09-22-07(QUIZ 미통과 시 창 유지·재채점, 통과 시에만 제출) 관련 문구 3곳만 텍스트 치환(4.2 WPF 처리 규칙, 4.3 score/passed 설명, 10 QUIZ 규칙). 구조·서식 변경 없음.
- 검증: 수정 후 `word/document.xml` XML well-formed 확인(PowerShell XmlDocument). 이 PC에 pandoc·LibreOffice·Word COM이 없어 렌더링 확인은 미수행 — Word에서 한 번 열어 확인 필요.
- 문서: 설계 14 P0 항목·상태 갱신.
- 상태: 커밋 `4a28283` (main) 푸시 완료.

## 2026-09-22-07 — QUIZ 미통과 시 창 유지·재채점 (통과할 때까지)

- 이유: QUIZ는 통과 시에만 닫고, 미통과 시 점수 안내 후 재응답할 수 있어야 한다는 요구사항 반영. 이전(2026-09-22-06)에는 미통과여도 답안을 제출하고 창을 닫았다.
- 변경(WPF): `PopupManager.SubmitSurveyResultAsync` — QUIZ `passed=false`면 점수·통과 점수 안내(MessageBox)만 하고 `return`(결과 생성·로컬 큐 저장·창 닫기 없음). 답안을 수정한 뒤 "채점"을 다시 실행할 수 있다. 통과(또는 SURVEY)일 때만 SUBMITTED를 큐에 저장하고 닫는다. 닫기 버튼으로 나가면 CLOSED만 전송되어 다음 조회 때 다시 노출된다(기존 동작). `SurveyPopupView` 주석 갱신.
- 변경(서버·웹): 없음. 결과 API 계약은 그대로이며 QUIZ SUBMITTED는 실제로 통과 점수 이상만 들어온다.
- 문서: 설계 12 §9 표, `popup-frameWork/README.md` §16, `POPUP_INTERFACE_SPEC.md` §3-A score 설명.
- 검증: `dotnet build Popup.slnx` 경고 0·오류 0. 실행 확인(미통과 → 창 유지 → 수정 → 통과 → 닫힘)은 미수행.
- 상태: 커밋 `191dca6` (main) 푸시 완료.

## 2026-09-22-06 — 설계 11·12·13·14 TODO 구현 (FIXED 방어, 결과 비동기·로컬 판정, 클라이언트 버전 검증, 폰트 크기, Services 폴더, 반입 패키지, 정의서 v2.0)

- 이유: 설계 11~14에 남아 있던 미수행 항목(코드 수정·반입 준비·정의서 최신화) 처리.
- **WPF 폴더 정리(설계 14 §5A)**: `git mv Popup/Service → Popup/Services`(namespace `Popup.Services` 그대로). README·정의서·설계 10/12/13의 경로 참조 갱신.
- **FIXED 화면 초과 방어(설계 11)**: `PopupWindow.ApplyWindowSize()` Fixed 분기 — WorkArea 95% 상한, 서버 Maximum 적용, Minimum > 상한 역전 보정, Window Min/Max도 보정값으로 재지정. 알 수 없는 SizeMode(default)도 Fixed 분기로 합류.
- **결과 제출 UX·로컬 판정(설계 12)**:
  - WPF: `PopupResultQueue` — `EnqueueAsync`(파일 저장만) / `FlushAsync` / `FlushInBackground`(예외 내부 처리)로 역할 분리, `EnqueueAndSendAsync`·`SendImmediateAsync` 삭제. `PopupOptions` 훅을 `EnqueueResultAsync`/`FlushResultsInBackground`로 교체(`ReportResult*` 삭제). `PopupManager` — 제출·닫기 모두 "로컬 큐 저장(await) → QUIZ 점수 안내 → 창 닫기 → 백그라운드 전송". `SurveyPopupView` — 필수 응답 검증 후 QUIZ는 새 `Services/QuizGrader`(서버 gradeAnswer와 같은 규칙: 선택 집합==정답 집합·EXACT/CONTAINS·부분 점수 없음, 구 데모 JSON correctAnswers 호환)로 즉시 채점, 이벤트 인자를 `Models/SurveySubmission`(answers/score/passed/passingScore)으로 변경, `passingScore` 매개변수 복원. DTO/모델에 `questionScore`/`correctAnswer`/`answerMatchMode`/`options[].isCorrect` 추가, `WpfResultItemDto.Score/Passed` 추가, `PopupResultBuilder.BuildSubmitted(SurveySubmission)`. `PopupFactory` — 정답 키·passingScore(최상위 우선, content 폴백) 전달. `DemoPopupGateway` — WPF가 보낸 score/passed 우선 사용. `MainWindow`/`DemoWindow` 훅 연결 교체.
  - 서버(popup 영역만): `WpfPopupService.getPopupsForUser` — `PopupService.loadQuestionsWithAnswerKey`(신규, admin=true 재사용)로 1회 조회 후 **QUIZ에만** 정답 키·최상위 `passingScore` 포함, 그 외는 `WpfPopupItem.withoutAnswerKey`로 제거. `WpfPopupItem`에 `passingScore` 필드·`from(dto, includeGradingInfo)`. `WpfResultRequest.Item`/`WpfResultCommand`에 `score`/`passed`(선택, 기존 9-인자 생성자 유지). `WpfResultProcessor.handleSubmitted` — 서버 저장 계산값과 WPF 값이 다르면 경고 로그만(재채점·거절 없음).
- **클라이언트 버전 서버 검증(설계 13)**:
  - WPF: `Popup.csproj` `<Version>1.0.0</Version>`(+Assembly/FileVersion), `Services/ClientVersion.cs`(InformationalVersion 읽기, `X-Client-Version`), `PopupApiService.SendWithAuthAsync`·`WpfLoginClient.LoginAsync`에 헤더 부착. 426 → `WpfClientVersionException`(401 재시도 경로와 분리) → `MainWindow.HandleClientVersionRejected`(주기 조회 중단, 업데이트 안내 1회, 수동 조회 시 재안내), `PopupResultQueue.FlushAsync`는 426이면 pending 보존·전파(`ClientVersionRejected` 이벤트), `SsoAuthHeaderProvider`는 로그인 426을 삼키지 않고 정기 재로그인 루프 중단.
  - 서버(신규 파일만, 공통 WebMvcConfig 미수정): `base/props/WpfClientVersionProps`(custom.wpf-client: latest-version / minimum-supported-version / require-header), `web/api/.../wpf/version/ClientSemver`(숫자 비교), `WpfClientVersionInterceptor`(/p/api/wpf/** 전용, 426 + `domain/.../WpfClientVersionErrorResponse` JSON), `WpfClientVersionWebConfig`(별도 WebMvcConfigurer). `application-common.yml`에 latest 1.0.0 / minimum 1.0.0 / require-header true.
- **폰트 크기(설계 14 §5)**: DB 컬럼 없이 content(CONTENT_OPTIONS)의 `headerFontSize`/`bodyFontSize`/`footerFontSize`(10~40, 없으면 기본). 웹 `PopupEditorDialog` "폰트 크기" 입력 3개(`PopupFontSizeField`, 비우면 null)·`PopupPreview` 반영. 서버 `PopupService.validateFontSizeOptions`(저장 시 범위 검사). WPF `PopupOptions.Header/Body/FooterFontSize` → `PopupFactory` → `PopupWindow.ApplyFontSizes`(Clamp; Header=제목, Footer=체크박스+닫기 버튼) → 본문은 새 `IBodyFontSizeAware`를 TEXT(본문 4개+LineHeight 비율)/IMAGE(설명)/VIDEO(설명)/SURVEY(선택지 상속 + 문항 제목 +4·설명 +1)가 구현.
- **폐쇄망 반입 준비(설계 14 §2·3·4·7)**: `scripts/export-offline-package.ps1` 신규 — A 문서 / B 서버(`git diff 0294d1e..HEAD`) / C 웹(`git diff f66e8ed..HEAD`) / D WPF 소스(bin·obj·publish·exe·dll·pdb 제외, 누출 검사) / E 개발 의존(옵션) 묶음·MANIFEST(A/M 상태)·README-IMPORT·zip 생성. `.gitignore`에 `offline-export/`.
- **인터페이스 정의서 최신화(설계 14 §1)**: `docs/interfaces/POPUP_INTERFACE_SPEC.md` v2.0 — §1.1 공통 헤더·인증 흐름, §1.2 WPF 오류(426 포함), §2 목록에 WPF2-00~02 추가·구형 표시, §3-A WPF2-00/01/02 IN/OUT 표·샘플, §3-B 구형 WPF-01~06 부록, §3-C 관리자, §5 폰트 크기 공통 필드, §6 정답 키 제공 범위·로컬 채점 규칙, §8·§9·§10 갱신. `api/examples/wpf-popups-response.json`(QUIZ isCorrect/passingScore/폰트 크기)·`wpf-results-request.json`(score/passed, 공통 헤더 주석) 갱신. **Word 기준본(.docx)은 이 PC·저장소에 없어 Word 파일 갱신은 미수행.**
- 문서: 설계 11·12·13·14 상태 절과 체크리스트 갱신, `popup-frameWork/README.md` §16·§17 흐름 갱신.
- 검증: `dotnet build Popup.slnx` 경고 0·오류 0. 서버 `gradle --offline :web:api:test --tests server.web.api.popup.wpf.* :service:core:test --tests server.service.core.popup.*` 55개 통과(DB 필요 2개 skip; 신규 `WpfClientVersionInterceptorTest` 8개, `WpfPopupServiceTest` SURVEY 정답 제거 케이스, `WpfPopupControllerTest` score/passed 전달 추가, `WpfPopupDatabaseTest` 기대값 갱신). RgstPop 8개 파일 한정 `tsc --noEmit` 오류 0. 예제 JSON 파싱 확인. 반입 스크립트 로컬 실행(A 34/B 87/C 4/D 79 파일, zip 생성) 확인.
- 미실행: WPF 실제 실행(FIXED 초과 값 화면, QUIZ 통과/미통과 안내, 네트워크 단절 pending, 426 안내, 폰트 크기 표시), 관리자 웹 화면 조작, 실제 서버 기동 E2E, 폐쇄망 PC `dotnet restore/build`, 원격 개발 DB 통합 테스트(`WpfPopupDatabaseTest`·`WpfApiOracleHttpTest`).
- 상태: 커밋 `78486d2`·`c83286b` (main) 푸시 완료.

## 2026-09-21-05 — TEXT 팝업 Markdown 모드 제거 (WPF·관리자 웹·예제·문서)

- 이유: TEXT 팝업에서 Markdown 기능을 사용하지 않기로 확정해 관련 코드와 의존성을 제거. TEXT 팝업은 콘텐츠 제목·설명, 일반 텍스트, 강조 문구, 하단 설명만 사용한다.
- 변경(WPF): `TextPopupView.xaml(.cs)` — 생성자 매개변수 `markdownMode`/`markdownContent`, `MarkdownPanel`, `RenderMarkdown`/`AddInlineMarkdown`(자체 렌더러) 삭제. `TextPopupContentDto` — `MarkdownMode`/`MarkdownContent` 삭제(서버 JSON에 남아 있어도 무시). `PopupFactory.CreateTextPopupView` 인자 정리. `DemoPopupDataService` — 데모 TEXT를 plainText/강조/하단 설명 구성으로 교체. `popup-frameWork/demo-text-notice.json`(markdown 데모, 코드 미참조) 삭제.
- 변경(관리자 웹, popup 영역): `PopupEditorDialog.tsx` — 기본 content의 markdown 필드, "Markdown 모드" 스위치, "Markdown 내용" 입력란 삭제(일반 텍스트·강조 문구 항상 표시). `PopupPreview.tsx` — `MarkdownView`·markdown 분기 삭제, `react-markdown`/`remark-gfm` import 제거. `main/package.json` — 두 의존성 제거(팝업 전용이었음, 다른 사용처 없음 확인). `pnpm-lock.yaml` — pnpm 9.15.2 `install --lockfile-only`로 재생성(삭제만 875줄, 추가 0줄; pnpm이 바꾼 무관한 glob deprecated 문구 1줄은 원복).
- 변경(서버): 없음 — content는 JSON 문자열로만 다루며 Java에 markdown 관련 코드 없음.
- 변경(예제·문서): `api/examples/wpf-popups-response.json`, `docs/interfaces/popup-interface-examples.json`·`POPUP_INTERFACE_SPEC.md`, `docs/design/03`, `db/oracle/02` 샘플 content JSON에서 두 필드 제거. `Popup/Docs/POPUP_OPTION_GUIDE.md`·`POPUP_USER_OPTION_GUIDE.md`·`POPUP_ADMIN_UI_GAP.md`, `ERD/STRUCTURE_REVIEW.md` 표기 갱신. 루트 설계본(`docs/03`, `api/examples`, `db/oracle/02`)도 동일 반영.
- 검증: `dotnet build Popup.slnx` 경고 0·오류 0. RgstPop 9개 파일 한정 `tsc --noEmit` 오류 0(전체 웹 type-check는 공통 MUI 타입 문제로 기존부터 미실행). `pnpm install --frozen-lockfile --offline` 성공(lockfile 정합). JSON 예제 파싱 확인. 소스 트리에 markdown 참조 없음(변경 이력·과거 검토표 제외). 미실행: 관리자 웹 화면 조작, 기존 DB에 markdownMode=true로 저장된 팝업의 표시 확인(해당 팝업은 plainText가 비어 있으면 본문이 비게 됨 — 운영 데이터 점검 필요).
- 상태: 커밋 `1a445ec` 푸시 완료(pull 시 CHANGELOG만 충돌 — 원격의 `2026-09-21-04` 항목과 번호가 겹쳐 이 항목을 `-05`로 조정, 코드 충돌 없음).
- **후속(DB 데이터 점검·정리)**: 로컬 XE `POPUP.POPUP_CONTENT` 4행 중 1행(`SAMPLE-TEXT-001`, `markdownMode:false` — 일반 텍스트 팝업)에만 두 필드가 남아 있어 JSON에서 필드만 제거(UPDATE 1행, COMMIT, 잔여 0행). `markdownMode=true` 팝업은 없음. 재실행 가능한 정리 스크립트 `db/oracle/04_cleanup_markdown_fields_oracle.sql`(인자: 스키마 접두어) 추가 — false 행은 필드 제거, true 행은 목록만 출력(삭제는 확인 후 수동). 로컬에서 재실행해 0행 확인. **원격 개발 DB(192.168.114.71)는 VPN 미연결로 미점검** — 연결 후 `sqlplus zero-rule/...@//192.168.114.71:4004/XE @04_cleanup_markdown_fields_oracle.sql ""` 실행 필요.
## 2026-09-22-05 — WPF Service 폴더와 namespace 정합성 TODO 추가

- 이유: 현재 물리 폴더는 `Popup/Service/`인데 namespace는 `Popup.Services`로 달라 IDE0130 스타일 진단과 소스 탐색 혼동이 발생할 수 있어 폐쇄망 반입 전 정리 필요.
- 문서 갱신: `docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md`
- 권장 방향:
  - 폴더 `Service` → `Services` rename.
  - 기존 namespace `Popup.Services`, `Popup.Services.Auth`는 유지.
  - csproj/README/스크립트/XAML 등 물리 경로 직접 참조 여부 확인.
  - rename 후 IDE0130 및 `dotnet build` 확인.
- 코드 변경: 없음.
- 빌드/실행 테스트: 문서 변경만 수행하여 미실행.
- 상태: TODO 반영 완료, 실제 폴더 rename은 후속 작업.

## 2026-09-22-04 — 폐쇄망 반입 및 WPF UI 보완 TODO 문서화

- 이유: 폐쇄망 반입 전 문서/Server/Web/WPF 소스 범위를 분리하고, 현재 확정된 후속 기능을 한 체크리스트로 관리하기 위함.
- 추가 문서: `docs/design/14_폐쇄망_반입_및_UI_보완_TODO.md`
- 주요 내용:
  - 기존 Word 기준본 `WPF_Popup_API_Interface_Baseline_With_Admin_Content_Options.docx`를 현재 WPF 전용 API/결과 구조 기준으로 최신화하는 TODO.
  - zero-rule-server는 popup 관련 domain/mapper/service/web-api와 최소 공통 의존 파일만 선별 반입.
  - zero-rule-web은 popup 관리자 UI/도메인/API 관련 소스만 선별 반입.
  - popup-frameWork는 EXE/DLL/PDB/bin/obj/publish 제외, 소스/XAML/csproj/slnx/설정/필요 리소스만 반입.
  - .NET SDK/NuGet/VSIX 등 개발 의존성은 소스 반입물과 별도 패키지로 관리.
  - Header/Footer/본문 폰트 크기를 관리자 설정 → Server → WPF로 전달하는 옵션 추가 계획.
  - 폰트 크기 기본값/Clamp/기존 데이터 호환 정책과 적용 대상 정리.
  - FIXED 화면 초과, 비동기 결과 제출, 로컬 판정, Client Version 검증 등 기존 설계 TODO를 폐쇄망 반입 전 점검 항목에 포함.
- 코드 변경: 없음.
- 빌드/실행 테스트: 문서 변경만 수행하여 미실행.
- 상태: TODO 문서 main 반영 완료, 실제 반입 패키지/폰트 기능 구현은 후속 작업.

## 2026-09-22-03 — WPF 클라이언트 버전 서버 검증 계획 문서화

- 이유: 오래된 WPF 클라이언트가 서버 API를 호출해 DTO/API 계약 불일치나 필수 수정 미적용 상태로 동작하는 것을 방지하기 위함.
- 추가 문서: `docs/design/13_WPF_클라이언트_버전_서버검증_계획.md`
- 주요 내용:
  - 서버가 `latestVersion`, `minimumSupportedVersion`을 보유.
  - WPF는 주요 요청마다 `X-Client-Version` Header 전달.
  - 로그인 API 포함 최초 서버 접점부터 버전 검증.
  - 최소 지원 버전 미만 요청은 비즈니스 처리 전에 차단.
  - 버전 비교는 문자열이 아닌 숫자 버전 비교.
  - 권장 응답은 `426 Upgrade Required`.
  - 426은 401 재로그인 로직과 분리.
  - pending 결과 전송 중 426이면 결과를 삭제하지 않고 유지.
  - 실행 중 서버 최소 지원 버전이 변경돼도 다음 요청에서 즉시 검증.
- 코드 변경: 없음.
- 빌드/실행 테스트: 문서 변경만 수행하여 미실행.
- 상태: 문서 main 반영 완료, 코드 구현은 후속 작업.

## 2026-09-22-02 — WPF 결과 제출 UX 및 로컬 판정 구조 문서화

- 이유: 팝업 닫기/제출 시 서버 결과 API 응답 대기로 사용자가 기다리지 않도록 UI 처리와 결과 전송을 분리하기 위함.
- 추가 문서: `docs/design/12_WPF_결과제출_UX_및_로컬판정_수정계획.md`
- 주요 내용:
  - CLOSED/HIDDEN/VIDEO_WATCHED/SURVEY/QUIZ 결과는 서버 응답을 기다리지 않는 방향.
  - 결과는 먼저 `pending-results.json`에 저장한 뒤 창을 닫고 백그라운드에서 Flush.
  - 설문 필수응답 검증은 WPF에서 즉시 처리.
  - 퀴즈 점수/통과 여부는 WPF에서 즉시 계산.
  - 신규 입사자 안내 영상 수준의 시청 확인은 WPF의 로컬 시청 비율 판정 유지.
  - 현재 사용 범위에서는 서버 재채점/재검증은 구현하지 않고 결과 저장과 resultId 멱등성에 집중.
- 코드 변경: 없음.
- 빌드/실행 테스트: 문서 변경만 수행하여 미실행.
- 상태: 문서 main 반영 완료, 코드 구현은 후속 작업.

## 2026-09-22-01 — WPF FIXED 크기 화면 초과 방어 수정 계획 문서화

- 이유: FIXED 픽셀 크기가 사용자 모니터 작업 영역보다 크게 설정될 경우 Header/Footer/닫기 버튼이 화면 밖으로 밀리고, Topmost + Overlay 조합에서 사용자 PC 조작을 방해할 수 있는 위험 확인.
- 추가 문서: `docs/design/11_WPF_FIXED_화면초과_방어_수정계획.md`
- 주요 내용:
  - 현재 SizeMode별 화면 초과 방어 상태 정리(FIXED만 미방어).
  - `PopupWindow.ApplyWindowSize()`의 `PopupSizeMode.Fixed`에서 WorkArea 기준 최종 clamp 적용안.
  - `MinimumWidth/MinimumHeight > 화면 최대값`일 때 최소/최대 역전 방어.
  - 다중 모니터 및 DPI 단위 주의사항.
  - 정상/초과/Minimum 역전/Overlay+Topmost/회귀 테스트 항목 정의.
- 코드 변경: 없음.
- 빌드/실행 테스트: 문서 변경만 수행하여 미실행.
- 상태: 문서 main 반영 완료, 코드 구현은 후속 작업.

## 2026-09-21-04 — WPF 실행 흐름 README 및 소스 길잡이 주석 보강

- 이유: 전체 프로젝트 설명이 방대해 WPF(`popup-frameWork`)만 프로그램 실행 순서대로 따라볼 수 있는 입문 문서와 소스 내 길잡이 주석을 요청.
- 변경:
  - `popup-frameWork/README.md`를 WPF 전용 실행 흐름 문서로 확장. `App → MainWindow → SSO → 로그인 → API → PopupFactory → PopupManager → PopupWindow → ResultBuilder/Queue` 순서와 파일 역할표, 추천 소스 읽기 순서 추가.
  - 핵심 소스에 `[실행 순서]`, `[인증 흐름]`, `[401 복구 지점]`, `[결과 전송 흐름]` 주석 추가.
  - 주석 추가 파일: `App.xaml.cs`, `MainWindow.xaml.cs`, `SsoAuthHeaderProvider.cs`, `PopupApiService.cs`, `PopupFactory.cs`, `PopupManager.cs`, `PopupResultQueue.cs`.
  - 기능 로직·API 계약·설정값은 변경하지 않음.
- 참고: README와 인증 주석에 현재 코드와 확정 설계의 차이(자동 재로그인 시 SSO 재호출 부분)를 명시해 후속 수정 위치를 찾기 쉽게 함.
- 검증: 변경 내용은 README/주석만이며 실행 코드 변경 없음. GitHub main에 각 파일 반영 확인. 별도 빌드·실행 테스트는 미수행.
- 상태: main 반영 완료.
- 후속(검토 반영, 2026-09-21): ① `SsoAuthHeaderProvider` `[401 복구 지점]`·README §8의 "현재 구현은 재로그인마다 SSO 재호출 → 후속 수정 대상" 문장은 `4fe59aa`에서 이미 구현돼 낡았으므로 구현 상태로 정정. ② `[실행 순서 3/6]`이 비어 있어 인증 진입점(`GetAuthorizationHeaderAsync`) 주석을 `3/6 — 인증 흐름`으로 번호 부여. ③ README §1에 "SSO·로그인은 첫 GET popups 직전에 지연 실행" 한 줄, §4 `DevUserId`에 서버 프로토타입 모드에서 무시됨(설계 10 §14) 명시, 섹션 헤딩 레벨 통일(`## N.` / `### 파일`). 코드 동작 변경 없음, WPF 빌드 경고 0·오류 0.

## 2026-09-21-03 — WPF SSO 재로그인 정책 확정 및 설계 10 보완

- 이유: SSO·토큰 프로토타입 구현 검토 후 실제 운영 의도에 맞는 재인증 정책을 확정.
- 확정:
  - 실제 사내 SSO 응답의 `ks_c_5601-1987`/CP949 인코딩 처리는 폐쇄망 실연동에서 확인 후 필요 시 보강.
  - **SSO GET은 WPF 프로세스 시작 후 최초 1회만 수행**. 이후 토큰 만료(401) 및 1시간 정기 갱신은 메모리에 보관한 `MAIN_USER_ID`/`MAIN_USER_CLASSI_CODE`로 Zero 로그인 API만 재호출.
  - `DevUserId`/`X-Dev-User-Id` 유지 여부는 별도 의사결정 대기.
  - 로깅 제외 범위는 DB 이벤트·DISPLAYED/CLOSED·video-progress 호출이며, 개발 진단 로그와 `PopupResultQueue`는 유지.
- 변경(문서): `docs/design/10_WPF_SSO_토큰_프로토타입_계획.md`의 1시간 갱신/401 재로그인 흐름을 SSO 재호출 없는 구조로 수정하고, 확정사항 및 폐쇄망 실연동 확인 항목 추가.
- 코드 변경: 없음. 현재 `SsoAuthHeaderProvider.LoginAsync()`는 재로그인마다 SSO를 다시 호출하므로 후속 구현 수정 필요.
- 검증: 현재 main 소스와 설계 문서를 대조해 변경 대상 확인. 실행/빌드 테스트는 문서 변경만 수행하여 미실행.
- 상태: main 반영 완료.
- **후속(같은 작업, 구현 반영)**: `popup-frameWork/Popup/Service/Auth/SsoAuthHeaderProvider.cs` `LoginAsync()` — §14.1대로 `_lastUser`가 없을 때만 `SsoClient.GetUserAsync()`를 호출하고, 있으면 그 값으로 `WpfLoginClient.LoginAsync()`만 호출(401 재로그인·정기 갱신 모두). 진단 로그에 "SSO 호출/재호출 없음" 표시. 관리 화면 "SSO 로그인 테스트"(`TestLoginAsync`)는 §14.1 단서대로 매번 SSO GET 유지. 헤더 주석 갱신.
  - 검증(MockSso Negotiate + 로컬 XE + TTL 20초, exe 자동 조회): 시작 시 SSO GET **1회**(20:28:02, NTLM) → `auth/login` → `GET popups` 200 → TEXT 팝업. 26초 후 닫기 → `POST results` 401(만료) → **SSO 재호출 없이** `auth/login` → 같은 resultId 재전송 → 영수증 ACCEPTED(TEXT). 다시 26초 후 VIDEO 닫기 → 401 → `auth/login`만 → 재전송 → ACCEPTED(VIDEO). MockSso 로그의 GET은 프로세스 전체에서 1건. `dotnet build Popup.slnx` 경고 0·오류 0.
  - 미실행: 1시간 정기 갱신에서의 SSO 미호출(코드 경로는 401과 동일한 `LoginAsync`), 실제 사내 SSO 인코딩 확인(§14.2).

## 기록 규칙

- 수정 작업 한 건마다 항목을 추가한다. 같은 작업의 후속 수정은 해당 항목에 보완한다.
- 최신 항목을 위에 적는다. 기록 ID는 `YYYY-MM-DD-NN` 형식으로 날짜별 순번을 사용한다.
- 변경 이유, 실제 변경 내용, 주요 파일, 검증 결과, 커밋 및 미완료 사항을 기록한다.
- 확인만 한 내용은 실제 수정과 구분하고, 미실행·실패·건너뛴 검증을 명시한다.
- 배포 버전과 기록 ID는 별개다. Git 커밋을 소스 버전 기준으로 사용하고, 배포하지 않은 작업을 배포 완료로 기록하지 않는다.
- 비밀번호, 토큰, 개인정보는 적지 않는다.
- zeroserver/zeroweb 변경은 추가/수정/삭제로 분류해 기존 구조 변경 여부를 함께 적는다.

## 2026-09-21-02 — 임시 SSO 프로그램(C#, Negotiate)·WPF "SSO 로그인 테스트" 버튼 — 로그인까지 단독 테스트 가능

- 이유: SSO XML 수신·파싱부터 로그인 API까지 독립적으로 검증할 수 있는 임시 프로그램이 필요해 구현. 필드는 협의된 기준대로 `classCode`(XML `MAIN_USER_CLASSI_CODE`) 유지 — 중간에 `userId/groupId`로 바꿨던 서버 변경은 커밋 전에 되돌림(설계 10 그대로 `logonId`/`classCode`).
- 변경(WPF·도구):
  - [추가] `popup-frameWork/MockSso`(콘솔, `HttpListener`, 외부 패키지 없음 → 폐쇄망 SDK로 빌드) — 실제 SSO처럼 **Windows 통합 인증(Negotiate) 도전**을 하고(`--anonymous`면 도전 없음) `MAIN_USER_ID`·`MAIN_USER_CLASSI_CODE`(+진단용 `WINDOWS_USER`/`AUTH_TYPE`) XML을 돌려준다. `--user E1001|windows`, `--class A1`, `--port 8099`, `--fail`(항상 401). `Popup.slnx`에 추가.
  - [삭제] `shell/mock-sso.js`(node) — WPF PC에 node가 없을 수 있어 C#으로 대체. `start-dev.ps1 -MockSso`는 `dotnet run --project popup-frameWork/MockSso`를 띄우고 `-MockSsoClassCode` 인자 추가.
  - [추가] 관리 화면 `MainWindow.xaml` "SSO 로그인 테스트" 버튼 → `SsoAuthHeaderProvider.TestLoginAsync()`(`SsoLoginTestResult`): SSO GET(URL·파싱된 logonId/classCode·소요 ms) → 로그인 API(URL·요청 필드·tokenType·토큰 길이·expiresAt·소요 ms)를 MessageBox로 표시, 실패 시 예외 종류·메시지로 단계 구분. 성공 토큰은 현재 토큰으로 교체. `SsoClient.SsoUrl` 속성 추가.
  - [추가] `App.xaml.cs` 실행 인자 `--show-main` — 관리 화면을 트레이로 숨기지 않고 띄운 채 시작(테스트 버튼을 바로 누르기 위함). 인자 없으면 기존 동작.
- 문서: README(임시 SSO 실행·`--show-main`·테스트 버튼), `docs/design/04 §6`(도구 행; 루트 docs/04 동일), `09` 진행 상태.
- 검증:
  - `curl` 무인증 → 401(`WWW-Authenticate: Negotiate`), `curl --negotiate -u :` → 200 XML(AUTH_TYPE=NTLM) — 실제 사내 SSO에서 확인한 조건과 동일.
  - **WPF exe(`--show-main`) + MockSso(Negotiate) + 전체 서버(로컬 XE)**: 시작 시 `UseDefaultCredentials`로 NTLM 인증 후 XML 수신 → `auth/login` → 팝업 GET 200. UI Automation으로 "SSO 로그인 테스트" 클릭 → MockSso 로그에 두 번째 GET(NTLM), 서버에 두 번째 `auth/login`, MessageBox "SSO 로그인 테스트 — 성공"(MAIN_USER_ID=E1001, MAIN_USER_CLASSI_CODE=A1, 토큰 64자, expiresAt +10분) 스크린샷 확인.
  - `dotnet build Popup.slnx` 경고 0·오류 0. 서버 소스는 2026-09-21-01 커밋과 동일(변경 없음). `start-dev.ps1` 구문 검사 통과(`-MockSso` 창 실제 기동은 미수행 — MockSso.exe를 직접 띄워 검증).
  - 미실행: `--fail`·`--user windows` 옵션의 WPF 연동, 실제 사내 SSO URL.
  - **세션(토큰) 만료 재검증(MockSso Negotiate 구성 + 서버 TTL 20초, 로컬 XE)**: exe 옆 appsettings로 `AutoLoadOnStartup=false`, `--show-main`. ① "SSO 로그인 테스트"로 토큰 발급(20:24:38) → 25초 대기 → "팝업 다시 조회" → `GET popups` 401(서버 "토큰 만료") → SSO GET(NTLM) → `auth/login` 재발급 → `GET popups` 200·팝업 표시(사용자 조작 없음). ② 새 토큰 만료 후 TEXT 팝업 닫기 → `POST results` 401 → SSO GET → `auth/login` → **같은 RESULT_ID(07183dd6…)로 재전송 → `WPF_RESULT_RECEIPT` INSERT 1건 CLOSED/ACCEPTED**(RESULT_ID 조회 1회 = 중복 없음). 만료마다 SSO·로그인 각 1회. 검증 후 exe 옆 appsettings 삭제.
- 상태: 커밋 `95300ea` 푸시 완료. 만료 재검증 기록은 후속 커밋.

## 2026-09-21-01 — WPF SSO·토큰 프로토타입 (설계 10): 서버 로그인 API·메모리 토큰 검사, WPF SSO→로그인→Bearer·401 재로그인·정기 재로그인

- 이유: `docs/10_WPF_SSO_토큰_프로토타입_계획.md`의 후속 구현 진행. 운영 토큰(타 팀 통합 토큰) 구현이 아니라 **통신 형태와 `401 → 재로그인 → 원 요청 재전송` 동작을 검증하는 프로토타입**. 04 문서의 범위(타 팀)는 유지하며 서버 기본값은 꺼짐.
- 변경(서버, 모두 popup·WPF 영역 — 공통 프레임워크 파일 무변경):
  - [추가] `base/.../props/WpfAuthPrototypeProps` — `custom.wpf-auth-prototype.enabled`(기본 false), `token-ttl-minutes`(Duration, 단위 없는 숫자=분, 기본 10; `20s` 처럼 초 지정 가능).
  - [추가] `web/api/.../popup/wpf/auth/WpfPrototypeTokenStore` — JVM 메모리 `ConcurrentHashMap`, 토큰 = SecureRandom 32B + logonId + 발급시각의 SHA-256 hex(64자), 발급 시 만료 항목 정리, `Clock` 주입. `WpfAuthController` — `POST /p/api/wpf/auth/login {logonId, classCode, linkYn}` → `{accessToken, tokenType, expiresAt}`(진위 검증 없음, 필수 값만). `PrototypeTokenWpfUserResolver` — `WpfUserResolver` 구현, `@Primary` + `@ConditionalOnProperty(enabled=true)`: Bearer 없음/미등록/만료 → `WpfUnauthorizedException`(401 `WPF_UNAUTHORIZED`). `WpfLoginRequest`(payload)·`WpfLoginResponse`(domain, ISO 날짜).
  - [수정] `WpfApiExceptionHandler` — `assignableTypes`에 `WpfAuthController` 추가. `application-local.yml` — `custom.wpf-auth-prototype.enabled: true, token-ttl-minutes: 10`(로컬 전용; 켜지면 `X-Dev-User-Id`는 무시됨). `application-common.yml` — 주석만(값은 local에만 두는 이유 기재).
  - [테스트 추가] `WpfPrototypeTokenStoreTest` 4개(TTL 경계·미등록·재로그인 시 이전 토큰 유지·만료 정리), `WpfAuthPrototypeControllerTest` 4개(T1 로그인→Bearer→200, T2 만료→401→재로그인→200, 헤더 없음/Basic/모르는 토큰/개발 헤더만 → 401, 필수 값 검증 400).
- 변경(WPF):
  - [추가] `Service/Auth/SsoClient.cs` — `HttpClientHandler.UseDefaultCredentials=true`(+PreAuthenticate)로 SSO GET, XML에서 `MAIN_USER_ID`·`MAIN_USER_CLASSI_CODE`를 대소문자·네임스페이스 무시로 추출. `WpfLoginClient.cs` — 로그인 API 호출(자격 증명 미전송). `SsoAuthHeaderProvider.cs` — `IAuthHeaderProvider` 구현: 토큰 없으면 최초 로그인, `OnUnauthorizedAsync`는 `SemaphoreSlim` 안에서 "현재 토큰 == 401 받은 토큰"일 때만 재로그인(동시 401 → 1회), `PeriodicTimer` 정기 재로그인(실패 시 기존 토큰 유지), `Dispose`로 루프 정지·토큰 폐기. 토큰은 메모리 필드에만.
  - [수정] `IAuthHeaderProvider.OnUnauthorizedAsync(string? failedAuthorizationHeader, ct)` — 실패한 헤더 값을 넘기도록 시그니처 변경(구현체 없던 기본 메서드). `PopupApiService.SendWithAuthAsync` — 그 값을 넘기고 진단 로그 1줄(재시도 구조·body 객체 재사용은 그대로 → resultId 유지). `PopupClientSettings` — `AuthSsoUrl/AuthLoginPath/AuthPeriodicLoginMinutes`. `MainWindow` — `Auth.Mode=SsoPrototype` 분기(+정기 루프 시작), `OnClosed`에서 Dispose, SsoUrl 필수 검증. `appsettings.json` — `Mode: SsoPrototype`, `SsoUrl`(기본 로컬 모의 SSO `http://localhost:8099/...`), `LoginPath`, `PeriodicLoginMinutes: 60`.
- 변경(도구·문서): [추가] `shell/mock-sso.js` — SSO 모의 서버(node, 의존성 없음, `MOCK_SSO_USER_ID`/`MOCK_SSO_FAIL`). `shell/start-dev.ps1` — `-MockSso`(세 번째 창), `-TokenTtl '20s'`(백엔드 환경변수). 문서: `docs/design/10` 반입, `04 §6`(프로토타입 추가/수정 목록; 루트 docs/04에도 동일 반영), `09`(진행 상태 2026-09-21, 미결 2·9), README(진행 상태 행·서버 실행 안내).
- 검증:
  - 서버 전체 테스트(로컬 XE, `POPUP_TEST_DB_*`) **59개 통과·skip 0**(신규 8 포함).
  - 전체 zeroserver를 로컬 XE + `CUSTOM_WPF_AUTH_PROTOTYPE_TOKEN_TTL_MINUTES=20s`로 기동: 헤더 없음 401, `X-Dev-User-Id`만 → 401("Bearer 토큰이 필요"), 로그인 200(64자 hex, expiresAt +20s), 토큰으로 팝업 GET 200(E1001 실DB 목록), 21초 후 같은 토큰 401("만료").
  - **WPF Debug exe + 모의 SSO + 전체 서버 E2E**(서버 로그·모의 SSO 로그로 확인): T1 시작 → SSO GET 200 → `POST auth/login` → `GET popups` Bearer 200(로그인 UI 없음). T2/T3 토큰 만료 후 TEXT 팝업 닫기(UI Automation `FooterCloseButton`) → `POST popups/results` 401(서버 "토큰 만료") → SSO GET → `auth/login` 재발급 → **같은 RESULT_ID로 재전송 → `WPF_RESULT_RECEIPT` INSERT 1건 ACCEPTED**(중복 없음). T4 exe 옆 appsettings로 `PeriodicLoginMinutes=1` → 정확히 1분 뒤 401 없이 `auth/login` 재발급. 구 이벤트/영상 진행률 API(`/events`, `/video-progress`) 호출 0건(`/p/api/popups/video?path=`는 VIDEO 팝업의 WebView2 영상 파일 요청).
  - WPF `dotnet build` 경고 0·오류 0. `start-dev.ps1` 구문 검사 통과(`-MockSso` 창 실제 기동은 미수행 — 모의 SSO는 직접 `node`로 띄워 검증).
  - 미실행: T5 동시 401(코드의 `SemaphoreSlim`+토큰 비교로 설계, 동시 실행 테스트 없음), T6 앱 재시작, T7 SSO 실패(`MOCK_SSO_FAIL=1` 미실행), **실제 사내 SSO(Negotiate 도전) 연결**, 원격 개발 DB(VPN 미연결).
- 상태: 커밋 후 푸시 예정. 로컬 XE 검증 행(`WPF_RESULT_RECEIPT`·`USER_POPUP_STATUS` E1001)은 정리하지 않음(로컬 전용 DB).

## 2026-09-20-04 — `shell/start-dev.ps1` 백엔드 창 즉시 종료 수정 (-Command 인자 괄호 누락)

- 이유: `.\start-dev.ps1` 실행 시 백엔드 창이 `문자열에 " 종결자가 없습니다`(TerminatorExpectedAtEndOfString)로 바로 죽어 8080이 뜨지 않았고, WPF·프런트가 8080 연결 오류를 냈다.
- 원인: 백엔드 `Start-DevWindow` 호출의 `-Command 'Write-Host "DB: ' + $dbLabel + '...'` 가 괄호 없이 쓰여, PowerShell 인자 모드에서 `-Command`에는 `Write-Host "DB: ` 까지만 바인딩되고 나머지(`+`, `$dbLabel`, …)는 `$args`로 흘러갔다(함수에 CmdletBinding이 없어 오류 없이 통과). 새 창은 닫히지 않은 큰따옴표 명령을 받아 파서 오류로 종료. 첫 커밋 `ee7d5e9`부터 있던 결함이며 프런트 쪽은 이미 괄호를 쓰고 있었다.
- 변경(수정, `shell/start-dev.ps1` 83행): 인자를 `-Command ('...' + $dbLabel + '...')`로 괄호 묶음 + 원인 주석 추가. 그 외 변경 없음(공통 서버·웹 파일 무변경).
- 검증: 스크립트 파싱 오류 0. `Start-DevWindow` 바인딩 시뮬레이션에서 수정 전 `-Command`=`Write-Host "DB: ` + 잔여 인자 4개 → 수정 후 전체 명령 1개·잔여 인자 0·생성 명령 파싱 오류 0 확인. 실제 스크립트로 두 창을 다시 띄우는 것은 이 세션에서 미수행(별도 창 생성 필요) — 개발자 로컬 작업 트리에서 `.\shell\start-dev.ps1` 재실행으로 확인 필요.
- 상태: 브랜치 `worktree-fix-start-dev-command-quote`에 커밋(`6efc4fd`) 후 푸시. **2026-09-22 main 병합 완료** — main에는 이미 같은 괄호 수정이 영문 주석과 함께 들어가 있어 코드 변경은 동일했고, 병합 시 파일의 다른 주석과 맞춰 이 한글 주석만 남겼다.

## 2026-09-20-06 — 관리자 웹 등록 화면 옵션 정합성 점검 및 보완 (VIDEO 재생 옵션 WPF 적용, 숨김 일수 입력 추가)

- 이유: 관리자 웹 등록 화면에 노출된 옵션이 전부 실제로 적용 가능한지 정합성 점검하고, 누락된 옵션은 기능 보완. `PopupEditorDialog`의 옵션 하나하나를 서버 저장(`PopupService.toAdminSaveCommand`·`PopupMapper.upsert*`) → DB 컬럼/`CONTENT_OPTIONS` → 조회(`PopupContentAssembler`·`WpfPopupItem`) → WPF 소비(`PopupFactory`·각 View·`PopupWindow`·`PopupManager`)까지 대조했다.
- 점검 결과(확인만, 수정 없음 — 모두 끝까지 적용됨): 팝업 유형 5종 / 표시 방식·우선순위 / 노출 기간 / 크기 모드(FIXED·RATIO·FULLSCREEN)·너비/높이·비율·최소/최대 / 헤더·닫기·푸터·다시 보지 않기 / 활성화 / 배경 오버레이 사용·어둡기 / 대상 조건(부서·직급·사번·입사일, 연산자, 하위 부서 포함) / TEXT(제목·설명 표시, 일반 텍스트, 강조 문구, 하단 설명·URL, Markdown) / IMAGE(URL, 크기 모드 FIXED·FIT_TO_IMAGE·ADAPTIVE·FILL, 너비/높이, 클릭 URL, 설명 표시) / VIDEO(URL, 설명 표시, 완료 비율, 완료 전 닫기 허용) / SURVEY·QUIZ(문항 3종, 필수·채점·배점, 선택지·정답, 주관식 정답·비교 방식, 통과 점수, 템플릿 불러오기).
- 불일치 1 — **VIDEO 재생 옵션 6개가 WPF에서 무시됨**: `showControls`·`allowFullScreen`·`allowPlaybackRateChange`·`autoPlay`·`isLoop`·`defaultVolume`는 웹에서 편집·저장되고 서버가 `content`로 내려주며 `VideoPopupContentDto`까지 파싱되지만 `PopupFactory.CreateVideoPopupView`가 제목·URL·설명·설명 표시만 넘겨 전부 버려졌다(배속 UI 자체도 없었음).
  - 변경(수정, WPF `popup-frameWork/Popup`): `Factories/PopupFactory.cs` — 옵션 6개를 `VideoPopupView` 생성자로 전달. `Views/Contents/VideoPopupView.xaml(.cs)` — 생성자 매개변수 6개 추가 및 적용: 컨트롤 표시 꺼짐이면 컨트롤바를 어떤 경로에서도 띄우지 않고(`ControlBarVisibility` 헬퍼) 영상 클릭으로 재생/일시정지; 전체화면·배속 버튼은 허용 여부에 따라 열 자체를 접음; **배속 버튼 신설**(0.5→0.75→1.0→1.25→1.5→2.0 순환, `MediaElement.SpeedRatio`); 자동 재생 꺼짐이면 첫 프레임에서 일시정지; 반복 재생이면 `MediaEnded`에서 처음부터 재생; 기본 음량을 볼륨 슬라이더·음소거 복원값에 적용. 웹 플레이어는 HTML5 `<video>` 속성(`controls`/`autoplay`/`loop`/`controlsList nofullscreen·noplaybackrate`/`video.volume`)과 YouTube 파라미터(`autoplay`/`controls`/`fs`/`loop&playlist`)로 반영(YouTube는 음량·배속 허용을 URL로 제어할 수 없어 미적용). `Dtos/VideoPopupContentDto.cs` 주석 갱신. JSON에 키가 없을 때 기본값은 웹 편집기 기본 표시와 동일(autoPlay·isLoop 꺼짐, 나머지 켜짐, 음량 0.7).
- 불일치 2 — **숨김 일수(hideDays) 입력란 없음**: DB(`POPUP_NOTICE.HIDE_DAYS`)·서버 검증(1 이상)·WPF(다시 보지 않기 체크 시 `HIDDEN` 결과의 hideDays, 없으면 30일)는 지원하는데 웹은 항상 null로 저장했다.
  - 변경(수정, 웹 popup 파일): `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx` — 표시 옵션에 "다시 보지 않기 숨김 일수" 숫자 입력 추가(푸터+다시 보지 않기가 켜진 경우만 활성, 비우면 WPF 기본 30일 안내), 저장 시 1~3650 정수 검증(WPF 숨김 API 범위와 동일).
- 확인만(변경 없음): `periodMode`/`repeatInterval`/`repeatDayOfWeek`/`repeatDayOfMonth`는 화면에 노출되지 않는 숨은 필드(항상 `FIXED`)이며 서버 노출 판정·WPF 어디에서도 쓰이지 않는다 — 화면 옵션이 아니므로 이번 범위 밖. 웹 문항 유형은 TEXT/SINGLE_CHOICE/MULTIPLE_CHOICE 3종이고 WPF가 추가로 아는 RATING5는 서버 규칙(`PopupQuestionRules`)이 거절하므로 등록 불가(불일치 아님).
- 검증: WPF `dotnet build Popup.csproj -c Debug`(오프라인 캐시 `.offline-cache/packages`를 소스로 지정) 오류 0·경고 0, 산출 DLL 타임스탬프 확인. 웹 `tsc --noEmit -p main/tsconfig.json` 및 `eslint PopupEditorDialog.tsx` 통과(워크트리에 node_modules 정션을 임시로 만들어 실행 후 제거). **실제 WPF 실행·영상 재생 동작(자동 재생 꺼짐·반복·배속·컨트롤 숨김) 및 브라우저에서 숨김 일수 저장 왕복은 미확인.**
- 상태: 커밋 `4502089`(브랜치 `worktree-popup-web-menu-data`) 푸시 후 **2026-09-22 main 병합 완료**. 병합 시 main의 후속 작업(폰트 크기 `IBodyFontSizeAware`, QUIZ 정답 키 전달)과 같은 파일을 건드렸으나 자동 병합됐다. 원래 기록 ID는 `2026-09-20-05`였으나 같은 날짜 순번이 `shell/start-dev.ps1` 항목과 겹쳐 `-06`으로 조정했다.

## 2026-09-20-05 — 관리자 웹 메뉴 데이터: 팝업 관리 폴더(NAV)·그룹(SECTION)·팝업 등록 페이지 (`db/oracle/04_popup_web_menu_oracle.sql`)

- 이유: 관리자 웹 사이드바에 팝업 등록 화면용 폴더·그룹 메뉴 추가(기능 개발이 아닌 메뉴 데이터 추가). zero-rule-web 사이드바는 DB 메뉴(`CLOVER_USER.nav_id` → `CLOVER_NAV`(폴더) → `CLOVER_NAV_ITEM` → `CLOVER_PAGE_SECTION`(그룹) → `CLOVER_PAGE`)를 쓰는데, 팝업 등록 화면(`/rgst-pop`, `features/RgstPop`)은 scene-router에만 있고 DB 메뉴에 없어 사이드바에 나오지 않았다. 원격 개발 DB 조회로 확인: NAV 2개(1 기본, 2 관리자 메뉴), `/rgst-pop` 페이지 없음, 사용자 3명.
- 변경(추가, 공통 테이블 *데이터만*, 코드·구조 무변경): `db/oracle/04_popup_web_menu_oracle.sql` — 멱등 PL/SQL 블록(이름·url로 존재 확인 후 없는 것만 삽입, ID는 공통 `CLOVERFRAMEWORK_SEQ`, 11g 호환).
  - `CLOVER_NAV` "팝업 관리"(폴더), `CLOVER_PAGE_SECTION` "팝업 관리"(그룹, 아이콘 `FolderOutlined`), `CLOVER_PAGE` "팝업 등록"(`/rgst-pop`, `page_key` = 기존 숫자 키 최대값+1, 아이콘 `NoteAlt`).
  - `CLOVER_NAV_ITEM`: 새 NAV에 CLOVER 메인(sort 100, 다른 NAV와 동일한 첫 항목) + 그룹/팝업 등록(sort 200); 기존 "관리자 메뉴"(nav 2, master) 끝(sort max+100)에도 같은 그룹/팝업 등록 추가.
  - 되돌리기 SQL을 파일 끝 주석으로 둠. `db/oracle/README.md` 실행 순서 표에 4번 행과 "04 — 관리자 웹 메뉴 데이터" 절 추가.
- 검증: 로컬 XE 21c(`ZERO_RULE@XEPDB1`, 공통 테이블 존재·거의 비어 있음)에서 04를 2회 실행 — 1회차 NAV/SECTION/PAGE/ITEM 추가, 2회차 전부 "기존 사용"으로 중복 없음(멱등 확인; 로컬엔 CLOVER 메인 페이지·관리자 메뉴 NAV가 없어 해당 분기는 건너뜀). 원격 개발 DB(192.168.114.71) **조회**(NAV·SECTION·PAGE·NAV_ITEM·USER·시퀀스) 후 적용 대상·영향 범위를 확인하고 **원격 개발 DB에 04 실행 완료**.
  - 1차 실행은 `ORA-12899`(CLOVER_NAV.EXPL 100바이트 초과 — 원격 11g는 BYTE 의미, 한글 3바이트)로 블록 전체 실패(삽입 0건). NAV 설명을 'WPF 팝업 시스템 관리자 메뉴'로 줄여 재실행 → NAV 376030, SECTION 376031, PAGE 376032(`/rgst-pop`), NAV_ITEM 3건(새 NAV: CLOVER 메인 sort 100·팝업 등록 sort 200 / 관리자 메뉴 nav 2: 팝업 등록 sort 2300) 추가·COMMIT.
  - `page_key`는 원격의 'test' 페이지 키 `11111` 때문에 `11112`로 채번됨. 웹은 4자리 패딩 조회라 동작에는 영향 없음. 스크립트는 이후 실행을 위해 4자리 이하 숫자 키만 최대값 계산 대상으로 수정(원격 행 정정 `UPDATE clover_page SET page_key='27' WHERE url='/rgst-pop'`은 미수행). 참고로 원격에 `page_key='26'` 중복(이메일송수신정보조회·OKSY)이 기존부터 있음.
  - 실행 후 `master` 로그인 → 사이드바 "팝업 관리 > 팝업 등록" 표시와 `/rgst-pop` 진입은 브라우저 미확인.
- 상태: 커밋 `497f1ad`·`f1eac89`(브랜치 `worktree-popup-web-menu-data`) 푸시 후 **2026-09-22 main 병합 완료**. 원래 기록 ID는 `2026-09-20-04`였으나 같은 날짜 순번이 `shell/start-dev.ps1` 항목과 겹쳐 `-05`로 조정했다. `db/oracle/README.md` 실행 순서 표에는 main의 `04_cleanup_markdown_fields_oracle.sql` 행과 나란히 두고, 두 `04_` 스크립트가 서로 독립임을 주석으로 적었다.

## 2026-09-20-03 — 백엔드·프런트엔드 동시 실행 스크립트 보강 (`shell/start-dev.ps1`)

- 후속 2(같은 작업, 2026-09-21 커밋): 백엔드 창의 `-Command` 인자에 괄호가 없어 `'Write-Host "DB: '` 까지만 바인딩되고 나머지가 `$args`로 새어 새 창이 `TerminatorExpectedAtEndOfString`으로 실패(8080 미기동). 프런트 호출과 같이 괄호로 감싸 수정(스크립트 주석에 기록). 구문 검사 통과, 이번 세션의 서버는 같은 환경변수로 직접 기동해 확인.
- 후속(같은 작업): 첫 커밋 `ee7d5e9`에 전역 pnpm 7.29가 다시 쓴 `zero-rule-web/pnpm-lock.yaml`(lockfile 9.0 → 6.0, 의존성 버전 변동)이 딸려 들어갔음을 발견 → 원본으로 되돌림(공통 웹 파일 무변경). 원인 제거: 스크립트가 `package.json`의 `packageManager`(pnpm@9.15.2)를 `npx --yes`로 실행하고 `install --frozen-lockfile`을 쓴다(corepack 0.29는 서명 키 오류로 사용 불가). 9.15.2로 재설치 후 lockfile 무변경·프런트 기동·`API_BASE_URL` 주입 재확인. `README.md` "서버 실행"에 스크립트 안내 추가.

- 이유: 백엔드·프런트엔드 동시 실행 스크립트가 필요해 보강. 기존 스크립트는 경로만 바뀐 상태라 새 구조(원격/로컬 DB 전환, 팝업 스키마 설정, 프런트 API 주소)를 반영하지 못했고, 프런트 `.env`가 없어 `API_BASE_URL`이 비어 있었다.
- 변경(수정, `shell/start-dev.ps1`): 백엔드·프런트 창을 각각 띄우는 구조는 유지하고
  - 옵션 `-LocalDb`(로컬 XE: `ZERO_RULE_DB_URL/USER/PASSWORD` + `CUSTOM_POPUP_SCHEMA=POPUP`을 창 환경변수로), `-ApiBaseUrl`(기본 `http://localhost:8080/zero-rule-server`), `-RouterBaseUrl`, `-SkipBackend`, `-SkipFrontend`.
  - JDK 17을 `JAVA_HOME` 또는 `C:\Program Files\Java\jdk-17*`에서 찾아 창에 지정. 프런트 `node_modules`가 없으면 `pnpm install`을 먼저 실행.
  - 프런트 창에 `API_BASE_URL`·`ROUTER_BASE_URL` 환경변수 주입 후 `pnpm run dev --env-mode=loose`. **turbo 2.x는 strict env 모드**라 turbo.json에 선언되지 않은 환경변수를 `next dev`에 넘기지 않으므로 `--env-mode=loose`가 필요(turbo.json은 공통 파일이라 미수정). `pnpm run dev -- --env-mode=loose`처럼 `--`를 넣으면 turbo가 그 뒤를 next에 통째로 넘겨 효과가 없었다.
- 검증: 스크립트로 두 창 기동 → 백엔드 `http://localhost:8080/zero-rule-server`(원격 DB) 401/200, 프런트 `http://localhost:3000/login/` 200이며 페이지 runtimeConfig에 `API_BASE_URL=http://localhost:8080/zero-rule-server`, `ROUTER_BASE_URL=/` 포함 확인. 브라우저와 같은 조건(Origin `http://localhost:3000`)의 preflight 200·로그인 POST에 `Access-Control-Allow-Origin` 반환·서버가 원격 DB 조회 응답("해당 사용자가 없습니다"). `-LocalDb`·`-SkipFrontend` 조합 기동 확인. 실제 브라우저 로그인·화면 조작은 미수행.
  - 참고: 확인 초기에 preflight가 403(`Invalid CORS request`)으로 보였으나 서버 재기동 후 재현되지 않음(기동 중 요청 또는 이전 프로세스 잔존으로 추정, 설정 변경 없음).
- 상태: 커밋 후 푸시.


## 2026-09-20-02 — 원격 개발 DB(Oracle 11g XE) 연동: 매퍼 PG 잔재 점검, DDL 11g 호환, 팝업 스키마 한정자 설정화, WPF↔서버↔원격 DB 왕복 확인

- 이유: PostgreSQL 잔여 매퍼를 Oracle 기준으로 정리하고 WPF ↔ Java ↔ 원격 DB 연동까지 검증. 팝업 계정 분리 검토 중 앱 계정에 CREATE USER 권한이 없어 별도 사용자 생성 대신 스키마 분리 방식으로 확정.
- 확인(읽기):
  - 서버 매퍼 XML에 PostgreSQL 구문 없음(`nextval(`·`::`·`LIMIT`·`ON CONFLICT`·`RETURNING` 등 검색 — `PopupMapper.xml` 변환 규칙 *주석*에만 존재). cloverframework 3.0.3 내장 매퍼도 Oracle. nav는 프레임워크 `CLNavApiController`(`/apis/cloverframework/nav/*`)가 제공하고 zero-rule-web(`sub/domain/src/api-url.ts`)이 그 경로를 호출 → sample의 `/apis/nav/*` 서버 코드는 웹이 쓰지 않던 사본. 미결 16 해소.
  - 원격 개발 DB `192.168.114.71:4004/XE`: **Oracle 11g XE 11.2.0.2**(설계 가정 19c와 다름). 앱 계정 `zero-rule`: 공통 테이블 53개, 권한 CONNECT/RESOURCE(+CREATE TABLE/SEQUENCE…), **CREATE USER 없음**. `POPUP` 계정 없음. 팝업 객체 17테이블·12시퀀스·제약/인덱스 이름은 기존 175개 객체와 충돌 없음. `ojdbc8 23.5.0.24.07`·`ojdbc6 11.2.0.4` 모두 11g 접속·`nowKst` 쿼리 정상.
- 변경(DDL, `db/oracle/`): `01` — 11g 호환: 30자 초과 제약명 3개 단축(`UK_QTEMPLATE_GROUP_VERSION`, `CK_TCOND_INCLUDE_CHILD`, `CK_TCOND_CHILD_DEPARTMENT`), `CK_CONTENT_OPTIONS_JSON (IS JSON)` 제거(JSON 유효성은 Java), 헤더 "대상 11g XE 이상", `ALTER SESSION SET CURRENT_SCHEMA=POPUP` 주석 처리(실행 계정 스키마에 생성), 주석 안 세미콜론 제거(SQL*Plus가 문장 끝으로 오해 → ORA-00907). `02` — CURRENT_SCHEMA 주석 처리. `03` — 권한 대상 계정을 인자(`&1`)로 받아 큰따옴표 식별자로 사용(`ZERO_RULE` / `ZERO-RULE`). `00` — 원격 실행 안내.
- 변경(서버, 스키마 분리 설정화):
  - `repo/core/.../popup/PopupSchema.java` [추가] — 설정 `custom.popup.schema` → MyBatis 변수 `popupSchemaPrefix`("POPUP." 또는 ""). `PopupMapper.xml`·`WpfPopupMapper.xml` — `POPUP.` 67곳 → `${popupSchemaPrefix}`(상수 치환, 설정값만 사용).
  - `app/.../config/MyBatisConfig.java` [공통, 추가 4줄] — `@Value custom.popup.schema`(기본 POPUP) → `factoryBean.setConfigurationProperties(PopupSchema.variables(...))`. 다른 매퍼는 변수를 쓰지 않아 영향 없음. 공통 파일 수정은 이제 6개(모두 추가형).
  - `application-dev_db.yml` [공통, 추가] — `custom.popup.schema: ""`(원격 개발 DB는 앱 계정 스키마). 로컬 XE(POPUP 계정)로 띄울 때는 `CUSTOM_POPUP_SCHEMA=POPUP` 환경변수.
  - 테스트 6개 — `POPUP_TEST_DB_SCHEMA`(기본 POPUP, 빈 값 = 접속 계정 스키마)로 같은 변수 주입(`Configuration.setVariables` / `mybatis.configuration-properties.*`), `WpfApiOracleHttpTest` 정리 SQL 접두어 변수화, `WpfApiDevServer` 동일.
- 문서: `db/oracle/README.md`(11g·원격 적용 절차·스키마 배치 A/B·원격에서 부딪힌 것 5건), `README.md`(서버 실행: 기본 원격/로컬 환경변수, 진행 상태 행), `docs/design/05`(전제 11g·스키마 배치 행), `06`(공통 파일 6개), `09`(진행 상태 2차, 미결 1·16·17 해소).
- 검증:
  - 로컬 XE(POPUP 계정, 접두어 "POPUP."): 서버 테스트 50개 통과·skip 0 (변경 후 회귀 확인).
  - 원격 11g에 `zero-rule`로 `01`·`02` 적용: 테이블 17·시퀀스 12·주석 37·샘플 36행 (`NLS_LANG=KOREAN_KOREA.AL32UTF8` 필요 — 없으면 한글 주석 따옴표가 깨져 ORA-01756. 1차 실행에서 7개 문장 실패 후 실패분만 재적용, COMMENT 37개는 UTF-8로 전부 덮어씀).
  - 원격으로 `cleanTest` 후 popup 테스트 38개(service:core 34 + app HTTP 4) 통과·skip 0 — 시퀀스 진행값(`SEQ_API_REQUEST_LOG` 101 등)으로 실제 원격 실행 확인, E1002 정리 확인.
  - **전체 zeroserver를 기본 설정(JNDI → 원격 11g, 접두어 "")으로 기동** → `PK_BATCH_NODE` 오류 없음(정식 공통 스키마). `/p/api/wpf/popups` 무헤더 401, E1001 200(팝업 4건).
  - **WPF Debug exe(`BaseUrl=localhost:8080/zero-rule-server/p`, `DevUserId=E1001`) 실행 → UI Automation으로 TEXT 팝업 "9월 시스템 점검 안내" 닫기(`FooterCloseButton`) → 서버 로그 `GET popups`·`POST popups/results` → 원격 DB `USER_POPUP_STATUS`(CLOSED, 표시 1회, 표시·닫힘 시각)·`WPF_RESULT_RECEIPT`(CLOSED/ACCEPTED)·`API_REQUEST_LOG`(200) 기록 확인.** 다음 팝업(VIDEO) 창 표시 확인. 로그 SQL `INSERT INTO WPF_RESULT_RECEIPT`(한정자 없음)로 설정 반영 확인. 검증 행 3건 삭제, 원격은 샘플만 남음.
  - 미수행: 관리자 웹 화면, VIDEO/SURVEY/QUIZ 팝업의 WPF 조작(자동화 범위 밖 — 서버 측은 HTTP 테스트로 커버), 운영 DB.
- 상태: 커밋 후 푸시 예정.


## 2026-09-20-01 — 서버 공통 베이스라인을 업스트림 zero-rule-server Oracle 버전으로 교체, popup 재적용, 전체 서버 Oracle 기동 확인

- 이유: Oracle 기준 zero-rule-server 업스트림(`git.labcl.net/clover/zero-rule-server` @`56bb0c5`)에 맞춰 정합성과 설정 정보를 재정리. 공통 영역은 기존 동작을 유지하고 추가·분기 방식으로만 반영. 기존 sample 서버는 PostgreSQL 전용 프레임워크라 전체 기동이 불가했음(미결 15).
- 정합성 확인(읽기): 업스트림은 Spring Boot 3.4.1 / Java 17 / cloverframework `3.0.3-SNAPSHOT`(repo.labcl.net 접근 확인) / 공통 매퍼 13개 Oracle SQL. 공통 보안·설정 파일(`SecurityConfig`·`CustomAuthenticationFilter`·`DefaultPublicUrls`·`MyBatisConfig`·`BasicConfig`·`WebMvcConfig`)은 기존과 내용 동일. popup 코드가 의존하는 공통 클래스는 `ApiBaseController`·`CLNewApiResponse` 뿐. 업스트림에 없는 것: popup/WPF 71개(우리 추가분), `nav` 기능 26개(sample 전용).
  - 처음 전달된 버전(`zero-server`, Spring Boot 2.7 / Java 8 / `/zero-server` 컨텍스트)은 다른 제품 계열이라 제품 계열이 다른 것으로 확인되어 두 번째 전달본으로 교체 후 진행.
- 변경(교체, 커밋 `0294d1e`): `zero-rule-server-main/` 제거 → `zero-rule-server/`(업스트림 원본 그대로). 업스트림 클론의 `.git`은 `zero-rule-server/.git-upstream-56bb0c5/`로 이름만 바꿔 보관(.gitignore). `.idea/`도 ignore. `.gitignore` 경로 갱신.
- 변경(재적용, 추가): popup·WPF 소스 71개(`domain/popup/**`, `repo/.../popup/**`, `service/.../popup/**`, `web/api/.../popup/**`, `base/props/WpfPopupProps`, 테스트 12개, `samples/popup-video-range/README.md`)를 이전 커밋에서 그대로 복원.
- 변경(공통 파일, 모두 추가형·분기):
  - `app/src/main/java/server/app/config/JndiResource.java` — 환경변수 `ZERO_RULE_DB_URL/USER/PASSWORD` 우선 분기 추가(없으면 업스트림 개발 DB 값 그대로). 드라이버(log4jdbc)·JNDI 이름 등 업스트림 유지. 이전 판의 `ALTER SESSION SET TIME_ZONE`은 popup 매퍼가 `SYSTIMESTAMP AT TIME ZONE 'Asia/Seoul'`로 세션 시간대와 무관하므로 넣지 않음.
  - `application-common.yml` — `custom.wpf-popup.polling-interval-seconds` 추가. **`dev-user-header: false`는 넣지 않음**: 전체 서버 기동 확인에서 `X-Dev-User-Id`가 무시됨 → 활성 프로파일 순서가 `local, common, springdoc, dev_db`라 common 값이 local의 `true`를 덮어쓰는 것이 원인. 기본값(false)은 `WpfPopupProps`가 가지므로 local에만 `true`를 둔다(주석에 기록).
  - `application-local.yml` — `popup.video.*`, `custom.wpf-popup.dev-user-header: true` 추가.
  - `service/core/build.gradle.kts` — `jackson-databind` 추가(PopupContentAssembler·PopupService). `app/build.gradle.kts` — `wpfDevServer` 태스크 재추가(주석을 "공통 DB 접속 불가 환경용"으로 수정).
- 문서·스크립트: `README.md`(베이스라인 교체 설명, 디렉터리·진행 상태 표, "서버 실행" 절 신설), `docs/design/06`(헤더·공통 파일 5개 명시), `docs/design/09`(진행 상태 2026-09-20, 미결 15 해소, 미결 16 nav·17 로컬 BATCH_NODE 추가), `db/oracle/README.md`·`docs/interfaces/POPUP_INTERFACE_SPEC.md`·`shell/start-dev.ps1` 경로 `zero-rule-server-main` → `zero-rule-server`. 01·02 설계 문서와 과거 이력의 옛 경로는 역사 기록으로 그대로 둠.
- 검증:
  - `gradlew compileJava compileTestJava -Pprofile=local` 성공(JDK 17, Gradle 8.11.1, cloverframework 3.0.3-SNAPSHOT 원격 해석).
  - 서버 테스트 50개 통과·실패 0·skip 0 (`service:core` 34, `web:api` 12, `app` 4 — 실DB `PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest`·HTTP `WpfApiOracleHttpTest` 포함, 로컬 XE `XEPDB1`).
  - **전체 zeroserver 기동**: `ZERO_RULE_DB_*`=로컬 XE로 `:app:bootRun -Pprofile=local` → `Started App`. 공통 `CustomAuthenticationFilter`를 거쳐 `GET /p/api/wpf/popups` 무헤더 401, `X-Dev-User-Id: E1001` 200(팝업 4건), `POST /p/api/wpf/popups/results` CLOSED → ACCEPTED, 재전송 → DUPLICATE. 검증 행(USER_POPUP_STATUS·WPF_RESULT_RECEIPT·API_REQUEST_LOG)은 sqlplus로 삭제.
  - 기동 로그에 `CLOVER_BATCH_NODE` INSERT `ORA-00001` 1건 — 로컬 공통 스키마(PG DDL 변환본) 이슈, 동작 영향 없음(미결 17). 개발 DB `192.168.114.71:4004`는 이 PC에서 접속 불가라 미확인.
  - WPF exe 실연동·관리자 웹은 이번에 재실행하지 않음(서버 API 계약 변경 없음).
- 상태: 커밋 후 푸시 예정. nav 기능 반입 여부는 별도 결정 대기.


## 2026-09-19-10 — 서버 확인: 실제 HTTP+Oracle 통합 테스트, 팝업 슬라이스 개발 서버, WPF 실연동

- 이유: Oracle 위에서 신규 WPF API를 실제 HTTP로 검증하고 WPF exe까지 연결해 서버 연동 상태를 확인한다.
- 확인된 제약: 전체 zeroserver를 Oracle로 기동하면 `SELECT nextval('cloverframework_seq')`(cloverframework_mappers/CLSequenceMapper.xml)에서 `ORA-00923` — 저장소의 zero 프레임워크가 `clover-* 0.0.1-POSTGRE-SNAPSHOT`이고 공통 매퍼 13개(`repo/core/mappers/*.xml`, popup 제외)도 PostgreSQL 전용. 공통 프레임워크 Oracle 빌드는 타 팀/운영 소관 → 미결 15로 기록. 공통 스키마 DDL은 참고용으로 변환해 둠(`db/oracle/10_zero_rule_common_schema_oracle.sql`, `tools/convert-zero-rule-ddl.pl`, ZERO_RULE에 53개 테이블·54 PK/UK·12 시퀀스 적용 성공).
- 변경(추가): `app/src/test/.../wpf/WpfApiOracleHttpTest.java` — 팝업·WPF 빈만 올린 `@SpringBootTest(RANDOM_PORT)` + 실제 Oracle: 401/403 코드, 목록(사용자 판정·ISO 날짜·정답 비노출·content.questions 제거), 결과 5항목(HIDDEN·SURVEY 완료·VIDEO 완료·대상 외 REJECTED·DUPLICATE)이 항목별 커밋(영수증 3·로그 1)되고 이후 목록이 비는 것, 400 코드. E1002 데이터 자동 정리. `WpfApiDevServer`(테스트 소스) + Gradle 태스크 `:app:wpfDevServer` — 같은 슬라이스를 8080으로 실행.
- 변경(수정): WPF 응답 DTO 5개에 `@JsonInclude(NON_NULL)` 명시 — 전역 BasicConfig 설정 없이도 계약 유지(HTTP 테스트에서 `totalScore: null` 노출로 발견). `app/build.gradle.kts` 태스크 추가(기존 빌드 설정 변경 없음).
- 주요 파일: app/src/test/java/server/app/wpf/*, app/build.gradle.kts, domain/.../popup/wpf/*.java, db/oracle/10_*.sql, db/oracle/tools/*, db/oracle/README.md, docs/design/09.
- 검증: 서버 테스트 50개 통과·skip 0(HTTP 통합 4 포함). `:app:wpfDevServer` 기동 후 `curl`로 목록 200/무헤더 401 확인. **WPF Debug 빌드(실서버 모드, DevUserId=E1001)를 붙여 UI Automation으로 첫 팝업(TEXT) 닫기 → Oracle `USER_POPUP_STATUS`(CLOSED, 표시 1회, 표시·닫힘 시각)·`WPF_RESULT_RECEIPT`(ACCEPTED)·`API_REQUEST_LOG`(200, accepted=1) 기록, 다음 팝업(VIDEO) 표시 확인.** 테스트 행 정리, 서버 종료.
- 상태: 커밋 후 푸시.

## 2026-09-19-09 — WPF 방어 로직: 전역 예외 처리·크래시 로그·자동 재시작

- 이유: 트레이 상주 프로그램이 처리되지 않은 예외로 죽으면 이후 팝업이 뜨지 않고 미전송 결과 큐도 멈춘다.
- 변경: `Service/CrashGuard.cs` 신규 — `DispatcherUnhandledException`(로그 후 Handled=true, 프로세스 유지·안내), `TaskScheduler.UnobservedTaskException`(로그·SetObserved), `AppDomain.UnhandledException`(로그 후 같은 인자로 자동 재시작, 10분 내 3회 제한, `--restarted` 인자). 로그 `%LOCALAPPDATA%\Popup\logs\crash-yyyyMMdd.log`. `App.OnStartup` — `CrashGuard.Install` 최우선 호출, `--restarted`이면 단일 인스턴스 Mutex 획득을 5초간 재시도(죽어 가는 부모와의 경합 대비).
- 주요 파일: popup-frameWork/Popup/Service/CrashGuard.cs, App.xaml.cs.
- 검증: 빌드 경고 0·오류 0. `--demo --restarted`로 기동 확인, 두 번째 인스턴스 즉시 종료 확인. 실제 예외 유발 경로(강제 크래시)는 미검증. 재게시 `dist/Popup.exe`.
- 상태: 커밋 후 푸시.

## 2026-09-19-08 — VIDEO 전체화면을 팝업 창이 있는 모니터에 표시

- 이유: 시연 중 확인된 이슈. 전체화면 창이 `WindowState.Maximized`만 지정되어 기본 위치(주 모니터/마지막 활성 모니터)에서 최대화되므로, 팝업이 보조 모니터에 있어도 전체화면은 다른 모니터에 떴다.
- 변경: `VideoPopupView.EnterFullScreen` — 팝업 창 HWND로 현재 모니터(`Forms.Screen.FromHandle`)를 구해 `WindowStartupLocation.Manual` + 그 모니터 영역으로 Left/Top/Width/Height 지정, `SourceInitialized`에서 `SetWindowPos(HWND_TOPMOST, 물리 픽셀 영역)`로 정확히 맞춤. `Topmost=true`(팝업·Overlay와 동일 층). `WindowState`는 Normal 유지.
- 주요 파일: popup-frameWork/Popup/Views/Contents/VideoPopupView.xaml.cs.
- 검증(UI Automation): Demo Mode에서 비디오 팝업을 열고 창을 오른쪽 모니터(3200,300)로 이동 후 전체화면 버튼 실행 → 전체화면 창 rect `(2560,0)-(5120,1440)` = 해당 모니터 전체. 빌드 경고 0·오류 0. 재게시 `publish/win-x64/Popup.exe`·`dist/Popup.exe`. 고DPI(150%) 모니터에서의 전체화면은 미검증.
- 상태: 커밋 후 푸시.

## 2026-09-19-07 — WPF 시연 피드백 반영: 창 목록 1개·팝업 항상 최상위·Overlay 수정

- 이유: 시연 결과 (1) 작업 관리자·작업 표시줄에 창이 여러 개 보임, (2) 배경을 누르면 팝업이 뒤로 가림, (3) 설문 시 메인 모니터에 배경(Overlay)이 안 보임.
- 변경:
  - `PopupWindow.xaml` — `ShowInTaskbar="False"`, `Topmost="True"`. `PopupManager` — 팝업은 Overlay 사용 여부와 무관하게 항상 Topmost, `Deactivated` 시 재확인, 열린 창 집합(`_openWindows`) 관리, Overlay 클릭 시 `BringPopupsToFront()`.
  - `BackgroundOverlayManager` — Overlay 창에 `WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW`, `WM_MOUSEACTIVATE → MA_NOACTIVATEANDEAT`(클릭은 삼키되 활성화 안 함 → 팝업 z-순서·포커스 유지), 제목 비움·소유자 지정(앱 창 목록 제외), Show/Loaded 뒤 `SetWindowPos`로 모니터 영역 재적용, `BackgroundClicked` 이벤트. **`AllowsTransparency=true` 추가** — 원본은 이 설정이 없어 `Opacity`가 무시되고 Overlay가 완전 불투명(검정)으로 떴음(실행 캡처로 확인).
  - 팝업 위에 뜨는 `MessageBox` 전부에 팝업 창을 owner로 지정(Topmost 팝업 뒤에 숨지 않도록): `PopupManager`, `PopupWindow`, `SurveyPopupView`, `ImageFillPopupView`, `TextPopupView`.
- 주요 파일: popup-frameWork/Popup/Managers/BackgroundOverlayManager.cs, Managers/PopupManager.cs, Views/Windows/PopupWindow.xaml(.cs), Views/Contents/SurveyPopupView.xaml.cs, ImageFillPopupView.xaml.cs, TextPopupView.xaml.cs.
- 검증(UI Automation으로 Demo Mode 실행·설문 팝업 열기·창 열거·화면 캡처, 3모니터 환경): Overlay가 3개 모니터(주 모니터 (0,0)-(2560,1440) 포함) 모두에 생성되고 툴창·NOACTIVATE·Topmost 확인. 주 모니터 배경 클릭 후에도 `PopupWindow`가 z-순서 최상단·포그라운드 유지. Overlay 어둡기: 흰 배경 픽셀 250→137(≈0.55, 설정 0.45 반영), 수정 전에는 순흑(불투명). 재게시 `publish/win-x64/Popup.exe`·`dist/Popup.exe`. **(3)의 "설문 시 메인 모니터 Overlay 미생성"은 수정 전 빌드로도 재현되지 않았고**(모든 모니터에 생성됨) 원인이 불투명 Overlay 또는 창 소유 관계로 추정되어 위 수정으로 함께 대응. 작업 관리자 목록은 자동 확인 불가 — 수동 확인 필요.
- 상태: 커밋 후 푸시.

## 2026-09-19-06 — WPF Demo Mode 재구성(결과 흐름 시뮬레이션) 및 단일 exe 게시

- 이유: 기존 Demo Mode는 샘플 팝업만 띄우고 결과를 버렸다. 새 구조(기준 3·4)의 핵심인 "종료 시 결과 항목 1회 전송"을 서버 없이도 확인할 수 있게 하고, 배포용 exe를 만든다.
- 변경(추가): `Service/IPopupGateway`(목록·결과 2개 메서드 추상화, `PopupApiService`가 구현), `Service/DemoPopupGateway`(인메모리 서버: 숨김·완료 상태 유지·다음 조회 제외, QUIZ는 샘플 JSON `correctAnswers`로 채점, SURVEY 즉시 완료, VIDEO 비율 판정, DUPLICATE, `ResultProcessed` 이벤트).
- 변경(수정): `PopupResultQueue` 생성자를 `IPopupGateway`로. `DemoWindow.xaml/.cs` — 실제 모드와 같은 `PopupResultQueue`·훅을 쓰고 오른쪽에 결과 요청/응답 JSON 로그, "서버 상태 초기화"·"로그 지우기" 버튼, 숨김·완료 카운트. `MainWindow` — 실행 인자 `--demo`로 Demo Mode 활성(설정 파일 수정 불필요). README에 실행·게시 방법.
- 주요 파일: popup-frameWork/Popup/Service/IPopupGateway.cs, DemoPopupGateway.cs, PopupResultQueue.cs, PopupApiService.cs, DemoWindow.xaml(.cs), MainWindow.xaml.cs, README.md.
- 검증: `dotnet build` 경고 0·오류 0. `dotnet publish`(Release, win-x64, self-contained, single-file) → `popup-frameWork/publish/win-x64/Popup.exe` 82MB(Git 제외, 사본 `D:\work\PopupProject2026\dist\Popup.exe`). 게시본을 `--demo`로 실행해 8초 후 프로세스 생존·창 제목 `Popup Demo Mode` 확인 후 종료. **팝업 버튼 클릭·결과 로그 표시·퀴즈 채점 등 화면 조작은 미검증**(자동화 불가, 수동 확인 필요).
- 상태: 커밋 후 푸시. 게시 결과물은 커밋하지 않음.

## 2026-09-19-05 — [단계 1] Oracle 스키마 실제 적용 및 실DB 검증

- 이유: 로컬 Oracle 21c XE(system 계정) 확보. 기준 5의 DDL과 단계 2~5의 매퍼·서비스를 실DB로 검증.
- 변경(DB): `db/oracle/00_create_schema_oracle.sql`(POPUP·ZERO_RULE 사용자 생성)·`03_grant_zero_rule_oracle.sql`(ZERO_RULE에 POPUP DML·시퀀스 권한) 신규, `db/oracle/README.md`(실행 순서·테스트 방법·실DB 특이사항). `01_popup_schema_oracle.sql`에서 UNIQUE 제약과 같은 컬럼의 인덱스 2개(`ix_question_template`, `ix_option_question`) 생략 — Oracle `ORA-01408`.
- 변경(서버): `KstTimestampTypeHandler` — null도 `setNull(Types.TIMESTAMP)`로 바인딩(`Types.NULL`은 CHAR로 추론되어 `COALESCE(?, TIMESTAMP)`에서 `ORA-00932`). `PopupQuestionDatabaseTest` Configuration에 `jdbcTypeForNull=NULL`(운영 mybatis-config와 동일, 없으면 `ORA-17004`). 신규 `WpfPopupDatabaseTest`(실DB 롤백 전용: 사용자 3명 기대 목록, HIDDEN/SUBMITTED QUIZ·SURVEY/VIDEO_WATCHED/DUPLICATE, 완료·숨김 제외, 구 WPF-01 계약 유지, 대상 외 REJECTED, 요청 로그).
- 변경(문서): `docs/design/05` §7 검증 결과, `docs/design/09` 진행 상태, README 단계 표.
- 주요 파일: db/oracle/00·01·03·README, zero-rule-server-main/repo/core/.../KstTimestampTypeHandler.java, service/core/src/test/.../PopupQuestionDatabaseTest.java, service/core/src/test/.../wpf/WpfPopupDatabaseTest.java.
- 검증: XEPDB1에 `POPUP` 스키마 적용(테이블 17·시퀀스 12·인덱스 15·주석 37·샘플 36행, 한글·`IS JSON` 정상). `ZERO_RULE` 계정에서 POPUP 테이블 조회·시퀀스 사용 확인. `POPUP_TEST_DB_PASSWORD` 설정으로 `:service:core:test :web:api:test` 46개 통과·skip 0. 롤백 후 잔여 행 0 확인(status/response/receipt/log). **zeroserver 기동·WPF HTTP 실연동은 미수행** — 공통 `ZERO_RULE` 스키마(PostgreSQL DDL만 존재)가 Oracle에 없어 앱이 뜨지 않으며, 이는 기준 범위(popup DB) 밖.
- 상태: 단계 1 완료. 커밋 후 푸시.

## 2026-09-19-04 — [단계 6] WPF 클라이언트를 신규 API(조회 1 + 결과 1)로 전환

- 이유: 기준 2(서버 판정 목록 그대로 렌더링), 3(API 2개), 4(종료 시 1회 전송·실시간 제거), 6(userId 미전송, 인증 헤더 확장 지점).
- 변경(추가): `Service/Auth/IAuthHeaderProvider`(+None/Static 구현) — Authorization 헤더 공급 확장 지점(SSO·통합 토큰은 타 팀, 지금은 동작 불필요). `Service/PopupResultQueue`(로컬 파일 큐 `%LOCALAPPDATA%\Popup\pending-results.json`, 즉시 전송·flush·항목 종결 시 제거), `Service/PopupResultBuilder`(창 생명주기 → 결과 항목 1개, resultId 창 생성 시 확정), `Dtos/WpfPopupListResponseDto`, `Dtos/WpfResultDtos`.
- 변경(수정): `PopupApiService` — `GetWpfPopupsAsync`·`PostResultsAsync`·`SendWithAuthAsync`(헤더 부착·401 1회 재시도·WPF 오류 JSON 해석), 생성자에 헤더 공급자·개발용 `X-Dev-User-Id`. 기존 6개 메서드는 호출부 없이 유지. `MainWindow` — UserId 제거, 시작·조회 전 큐 flush, 서버 `pollingIntervalSeconds` 우선, `HasOpenPopups`면 조회 건너뜀, `/statuses`·완료 필터 제거. `PopupManager` — 콜백 5개를 `PopupResultBuilder` 기반 결과 수집으로 교체(제출은 즉시 전송 후 QUIZ 통과/미통과·REJECTED 안내), `HasOpenPopups` 추가. `PopupOptions` — 콜백 → `ReportResultAsync`/`ReportResultImmediateAsync`, `DoNotShowAgainChecked`/`HideDays`/`PopupType`. `PopupWindow` — 숨김 API 직접 호출 제거, `OnClosing`에서 체크 기록, 완료 전 닫기 금지 판단을 `VideoPopupView.HasReachedCompletion` 로컬 추정으로. `VideoPopupView` — 10초 진행률 저장 타이머·`VideoProgressSaveRequested` 제거, `GetFinalProgress()`·`HasReachedCompletion()` 추가. `SurveyPopupView` — 로컬 퀴즈 채점(`CalculateScore`·`AreAnswersEqual`·`_passingScore`) 제거(서버 채점). `PopupFactory` — 최상위 `questions` 우선(없으면 `content.questions` 호환), `PopupType`·`HideDays` 전달. `PopupService` — 로컬 정책 제거. `PopupClientSettings`·`appsettings.json`·`launchSettings.json` — `UserId`/`POPUP_USER_ID` → `Auth.Mode/StaticHeader`, `DevUserId`/`POPUP_DEV_USER_ID`, 폴링 기본 1800.
- 변경(삭제): `Service/PopupPolicyService.cs`, `Service/PopupStorageService.cs`.
- 변경(문서): `docs/design/07` 구현 결과 요약 추가, `Popup/Docs/POPUP_OPTION_GUIDE.md` §8 신규 API 안내.
- 주요 파일: popup-frameWork/Popup/{MainWindow.xaml.cs, Managers/PopupManager.cs, Models/PopupOptions.cs, Models/PopupClientSettings.cs, Factories/PopupFactory.cs, Service/*, Dtos/Wpf*.cs, Views/Windows/PopupWindow.xaml.cs, Views/Contents/VideoPopupView.xaml.cs, Views/Contents/SurveyPopupView.xaml.cs, appsettings.json, Properties/launchSettings.json}.
- 검증: `dotnet build Popup.csproj -c Debug` 경고 0·오류 0 (SDK 10.0.400). 저장소 `NuGet.config`는 폐쇄망 오프라인 소스만 가리키고 nupkg는 저장소에 없어 `--source https://api.nuget.org/v3/index.json`으로 복원함(설정 파일 변경 없음). csproj의 WebView2 1.0.3124.44와 `OFFLINE_WPF_BUILD.md`의 1.0.4078.44가 베이스라인부터 불일치 — 미수정, 미결로 기록. **실서버 연동·화면 동작·데모 모드 실행은 미검증.**
- 상태: 단계 6 코드 완료. 다음 단계 7(관리자 웹 SURVEY 채점 입력 숨김, 선택) 및 실DB·실연동 검증.

## 2026-09-19-03 — [단계 3~5] 신규 WPF API: 사용자 식별 어댑터·조회 API·결과 API

- 이유: 기준 2(서버 노출 판단·완료 제외), 3(조회 1개 + 결과 1개 API), 4(종료 시점 1회 전송), 6(토큰 기준 사용자 식별, 토큰 자체는 타 팀).
- 변경(추가 21개 소스 + 테스트 3개):
  - `GET /p/api/wpf/popups`, `POST /p/api/wpf/popups/results` — `WpfPopupController`, `WpfApiExceptionHandler`(WPF 컨트롤러 한정 {code,message,timestamp}), 요청 DTO `WpfResultRequest`(본문 userId 무시).
  - 사용자 식별 어댑터 `WpfUserResolver` + `SecurityContextWpfUserResolver`(기본, 통합 토큰 필터 결과 사용·매핑 TBD) + `DevHeaderWpfUserResolver`(`custom.wpf-popup.dev-user-header=true`일 때만, `X-Dev-User-Id`).
  - `WpfPopupService`(목록 조립·결과 일괄·요청 로그), `WpfResultProcessor`(항목 REQUIRES_NEW, CLOSED/HIDDEN/SUBMITTED/VIDEO_WATCHED를 기존 `PopupService.hidePopup/submitResponse/saveVideoProgress`에 위임, `WPF_RESULT_RECEIPT` 멱등), `WpfPopupMapper`(+XML: mergeDisplayAndClose·countActiveUser·selectStatus·countReceipt·insertReceipt·insertApiRequestLog).
  - 도메인 DTO `server.domain.popup.wpf.*` 10개 (날짜는 `@JsonFormat` ISO 8601 — 전역 epoch 설정 미변경). `WpfPopupProps`(base/props).
- 변경(popup 소스 수정): `PopupMapper.selectAvailablePopups(userId, excludeCompleted)` + 호환 default, `PopupMapper.xml`에 `<if test="excludeCompleted"> OR COMPLETED_YN='Y'`, `PopupService`에 public `loadPublicQuestions`·`toPublicResponseDto`.
- 변경(설정): `application-common.yml` `custom.wpf-popup`(polling 1800, dev-user-header false), `application-local.yml` dev-user-header true.
- 변경(문서): `docs/design/06` 구현 반영 전면 갱신, `docs/design/03` REJECTED 코드 목록.
- 주요 파일: web/api/.../popup/wpf/*, web/api/.../payload/popup/wpf/WpfResultRequest.java, service/core/.../popup/wpf/*, repo/core/.../WpfPopupMapper.java·.xml, domain/.../popup/wpf/*, base/.../props/WpfPopupProps.java.
- 검증: `:service:core:test` + `:web:api:test` 45개 통과·1개 skip(실DB). 신규 `WpfResultProcessorTest`(7)·`WpfPopupServiceTest`(3)·`WpfPopupControllerTest`(4, MockMvc)·`PopupMapperOracleStatementTest`(+1: WPF 매퍼 바인딩·cross-namespace include·excludeCompleted 동적 SQL). `:app:compileJava` 통과. **Oracle 실DB·실연동 미검증.** 프레임워크 파일(SecurityConfig·필터·MyBatisConfig·WebMvcConfig·BasicConfig) 미수정.
- 상태: 단계 3~5 코드 완료. 통합 토큰 필터 적용 후 `SecurityContextWpfUserResolver` 매핑 확정 필요. 다음 단계 6(WPF 클라이언트).

## 2026-09-19-02 — [단계 2] 서버 popup 매퍼·데이터소스 Oracle 전환

- 이유: 기준 5(PostgreSQL popup 스키마 → Oracle). 관리자 API와 기존 WPF API가 Oracle POPUP 스키마에서 동작하도록 매퍼를 변환한다. popup 관련 소스는 이번 개발 범위에서 추가된 코드이므로 구조 수정을 허용하고, 프레임워크 파일은 접속 값·드라이버 토글만 바꿨다.
- 변경(popup 소스):
  - `PopupMapper.xml` 27개 구문 Oracle 변환 — RETURNING→selectKey(시퀀스), ON CONFLICT→MERGE, AT TIME ZONE→FROM_TZ, CURRENT_TIMESTAMP→공통 조각 `nowKst`, boolean 바인드 `= 1`, TO_CHAR/TO_DATE, CLOB jdbcType, WITH 재귀 컬럼 목록, BOOL_AND→MIN=1. 구문 ID·파라미터 유지. 콘텐츠 JSON은 SQL 조립을 제거하고 컬럼 6개를 반환.
  - `PopupMapper.java` — 키 반환 5개 메서드를 Map 파라미터 추상 메서드 + 기존 시그니처 default 어댑터로 분리(PopupService 호출부 변경 없음).
  - `PopupEntity` — `contentJson` 대신 콘텐츠 컬럼 6개 필드. `PopupService` — `PopupContentAssembler`로 content 조립, `parseContentJson` 제거.
  - 신규 `PopupContentAssembler`(원본 JSONB 조립 규칙 재현), `KstTimestampTypeHandler`(OffsetDateTime→KST TIMESTAMP 바인드).
  - `PopupQuestionDatabaseTest` 대상 DB를 Oracle(POPUP, SAMPLE-SURVEY-004)로 변경.
- 변경(프레임워크, 최소): `JndiResource` JNDI 데이터소스를 Oracle 드라이버·URL·계정(환경변수 우선)으로, 세션 TIME_ZONE 초기화 SQL 추가. `app/build.gradle.kts`·`service/core/build.gradle.kts` PostgreSQL→ojdbc 토글.
- 변경(DDL·문서): `db/oracle/01_popup_schema_oracle.sql`의 `DEFAULT SYSTIMESTAMP` 33곳을 KST 고정식으로. `docs/design/05` §3·§6·§7을 구현 결과로 갱신.
- 주요 파일: zero-rule-server-main/repo/core/src/main/resources/mappers/popup/PopupMapper.xml, repo/core/.../PopupMapper.java, repo/core/.../KstTimestampTypeHandler.java, domain/.../PopupEntity.java, service/core/.../PopupService.java, service/core/.../PopupContentAssembler.java, app/.../JndiResource.java, app/build.gradle.kts, service/core/build.gradle.kts, db/oracle/01_popup_schema_oracle.sql, docs/design/05_Oracle_DB_설계.md.
- 검증: `:app:compileJava` 등 전체 컴파일 통과. `:service:core:test --tests server.service.core.popup.*` 21개 통과·1개 skip — 기존 `PopupAdminQuestionsTest`(7)·`PopupQuestionRulesTest`(5) 회귀 없음, 신규 `PopupMapperOracleStatementTest`(4: 매퍼 메서드↔구문 1:1, selectKey keyProperty, 레코드 속성 경로, PG 문법 잔존 0)·`PopupContentAssemblerTest`(5). **Oracle 실DB 실행은 미수행**(로컬에 Oracle 없음). 관리자 웹·기존 WPF 실연동 미검증.
- 상태: 단계 2 코드 완료. 실DB 검증은 단계 1(스키마 적용) 환경 확보 후 `POPUP_TEST_DB_PASSWORD` 설정으로 `PopupQuestionDatabaseTest` 실행 예정. 커밋 후 푸시.

## 2026-09-19-01 — proto 저장소 베이스라인 구성 및 설계 문서 반입

- 이유: `WPF_WindowsPopupWithC_proto`를 개선 개발 저장소로 지정. sample 저장소 최신 소스(커밋 db0cc4c)를 베이스라인으로 두고 그 위에 설계(docs/design)에 따른 변경을 쌓기 위함.
- 변경: sample의 `zero-rule-server-main`, `zero-rule-web`, `popup-frameWork`, `ERD`, `docs/interfaces`, `scripts`, `shell`, 빌드 설정을 복사. 대용량 바이너리(offline-sdk exe, nupkg, dist)와 `popup-api/`(폐기), PG 데이터 스냅샷 2개, IDE 캐시는 제외하고 `.gitignore`에 추가. 설계 문서 9개와 기준 파일을 `docs/design/`, Oracle DDL·샘플을 `db/oracle/`, 신규 WPF API JSON 예제를 `api/examples/`에 반입. 저장소 README 신규 작성.
- 주요 파일: README.md, .gitignore, docs/design/*, db/oracle/*, api/examples/*, version-history/CHANGELOG.md.
- 검증: 복사 후 파일 1,616개·37MB. 2MB 초과 파일은 `popup-frameWork/Popup/Media/demo-video.mp4`(9.2MB, 데모용 유지)만 남음. 빌드·테스트 미실행(소스 변경 없음).
- 상태: 베이스라인 소스는 sample과 동일(제외 항목 외 수정 없음). 커밋·푸시는 변경 내용 확인 후 수행.

## 2026-09-16-08 — JSON 송수신 인터페이스 설계서 작성

- 이유: 시스템 간 JSON 송수신 기준을 명확히 하기 위해 인터페이스 설계서를 작성.
- 변경: 팝업 공개 API 6개와 관리자 API 6개 요청·응답, 공통 필드, 유형별 content, 문항·정답·대상 조건, 날짜/응답 래퍼/null 규칙 및 검증 한계 문서화. 복사 가능한 가상 JSON 예제 모음 추가.
- 주요 파일: docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/interfaces/popup-interface-examples.json, version-history/CHANGELOG.md.
- 검증: 실제 컨트롤러·DTO·서비스·매퍼·ObjectMapper·웹 API 클라이언트 대조. 문서 JSON 코드 블록 30개 파싱, API 예제 12개 경로·메서드 대조, 응답 DTO 7종 필드 대조 및 공개 예시 정답 비노출 검사 통과. git diff --check 통과. 서버 호출·배포 미실행.
- 상태: 이번 master 커밋에 포함(커밋 직전 기록). 푸시 결과는 원격 브랜치와 완료 응답으로 확인. 직전 편집 화면 배치 수정 유지.

## 2026-09-16-07 — 팝업 편집 입력과 표시 옵션 재배치

- 이유: 입력 항목이 길어 필수·주요 입력은 왼쪽, 토글 옵션은 오른쪽 아래로 정리하도록 요청함.
- 변경: 왼쪽을 기본 정보 → 콘텐츠 → 노출 대상으로 정리. 공통 활성화·헤더·닫기·푸터·다시 보지 않기·배경 차단 및 유형별 표시/재생 토글을 오른쪽 미리보기 아래로 이동. 크기 설정도 오른쪽 옵션에 배치. 미리보기와 옵션 영역을 나누고 옵션만 독립 스크롤. 좁은 화면은 한 열로 전환. 대상 조건에 종속된 하위 부서 포함 토글은 대상 입력 옆에 유지.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, version-history/CHANGELOG.md.
- 검증: TSX 구문 검사 및 git diff --check 통과. 변경 전후 AST 비교로 입력 변경 처리 50개 보존 확인(CRLF/LF 정규화). 전체 타입 검사 및 실제 브라우저 배치 검증은 미실행. 저장 데이터 구조와 기본값 변경 없음.
- 상태: 이번 master 커밋에 포함(커밋 직전 기록). 푸시 결과는 원격 브랜치와 완료 응답으로 확인. 배포 없음.

## 2026-09-16-06 — 실제 크기 미리보기 전용 종료 버튼 추가

- 이유: 헤더·닫기 표시를 끄고 배경 차단을 켜면 실제 크기 미리보기에서 마우스로 나갈 수 없음.
- 변경: 팝업 표시 옵션과 독립적인 미리보기 종료 버튼을 화면 오른쪽 위에 항상 표시. 고정·비율·전체화면에서 동일하게 동작하고 기존 Esc 종료도 유지. 팝업 자체 크기를 바꾸지 않는 고정 위치 버튼 사용.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx, version-history/CHANGELOG.md.
- 검증: TypeScript transpileModule TSX 구문 오류 0개 및 git diff --check 통과. 전체 타입 검사는 재실행하지 않음. 실제 브라우저 클릭 동작 미검증.
- 상태: 이번 master 커밋에 포함할 내용으로 확정(커밋 직전 기록). 푸시 결과는 원격 브랜치와 완료 응답으로 확인. 기존 작업 보존. 배포 없음.

## 2026-09-16-05 — 좌우 카드 제거 및 하단 설명 링크 추가

- 이유: 좌우 카드 기능을 제거하고 하단 설명에 URL 이동과 클릭·호버 동작을 제공하도록 요청함.
- 변경: 관리자 입력 및 웹/WPF 렌더링, DTO, 팩토리에서 좌우 카드와 추가 설명 제거. 서버 본문 저장·조회 필드를 plainText로 통일. bottomDescriptionUrl 입력 추가, HTTP/HTTPS 링크를 웹 새 창/WPF 기본 브라우저로 열고 호버·키보드 포커스 스타일 적용. URL이 없거나 유효하지 않은 경우 일반 설명 표시. Markdown 모드에도 하단 설명 표시.
- 주요 파일: PopupEditorDialog.tsx, PopupPreview.tsx, TextPopupContentDto.cs, TextPopupView.xaml 및 코드 비하인드, PopupFactory.cs, PopupService.java, PopupMapper.xml(주 서버 및 popup-api), DemoPopupDataService.cs, demo-text-notice.json, POPUP_OPTION_GUIDE.md, ERD/STRUCTURE_REVIEW.md.
- 후속 수정: 미리보기 URL 미적용 제보에 따라 https:// 생략 주소를 보정하는 공통 함수를 입력 저장·미리보기에 적용. 설명 없이 URL만 입력해도 링크 표시. 하단 설명 영역 전체를 클릭 가능한 링크로 변경. 주요 파일에 normalizePopupLink.ts 추가. WPF도 설명이 없으면 URL 표시. 후속 검증: URL 보정 6개 및 미리보기 정적 렌더링 5개(일반/Markdown 모드, URL 단독, 숨김) 통과. Markdown 렌더러는 테스트 대역 사용. 편집기 TSX 구문 및 diff 검사 통과. WPF 재빌드 경고·오류 0개. 전체 타입 검사 재실행 및 브라우저 실제 클릭은 미검증.
- 검증: WPF dotnet build --no-restore 경고·오류 0개. 서버 :service:core:compileJava 통과. 웹 전체 타입 검사에서 이전과 동일한 108개 오류 발생, 수정한 PopupPreview.tsx 및 PopupEditorDialog.tsx 오류 없음. 미리보기 페이지 HTTP 200 및 git diff --check 통과. 실제 브라우저/WPF 클릭·호버 동작 미검증. 기존 DB 및 SQL 스냅샷은 변경하지 않음. 과거 JSON의 카드 필드는 더 이상 표시하지 않으며 DB 데이터 변환은 미실행.
- 상태: 이번 master 커밋에 포함할 내용으로 확정(커밋 직전 기록). 푸시 결과는 원격 브랜치와 완료 응답으로 확인. 앞선 배경 미리보기 수정 유지. 운영 배포 없음.

## 2026-09-16-04 — 배경 차단 설정 미리보기 반영

- 이유: 배경 차단 사용 여부와 어둡기 설정이 미리보기 렌더링에 연결되지 않아 변경 효과가 보이지 않음.
- 변경: 편집기 미리보기에 배경 여백 및 설정값에 따른 검정 오버레이 표시. 실제 크기 창의 배경에도 사용 여부와 어둡기 적용. 차단 사용 시 배경 클릭으로 미리보기가 닫히지 않도록 처리. 실제 크기 창 내부에는 중복 배경을 표시하지 않음.
- 주요 파일: zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx, PopupEditorDialog.tsx, version-history/CHANGELOG.md.
- 검증: git diff --check 통과. 전체 웹 TypeScript 검사 실행 결과 공통 UI의 MUI SxProps 타입 충돌 등 108개 오류로 실패. 오류 목록에서 수정한 PopupPreview.tsx 및 PopupEditorDialog.tsx 오류 없음 확인. 개발 서버 /popup-preview/ HTTP 200 확인. 별도 창 미리보기의 기존 크기 유지. 브라우저 실제 배경색·클릭 동작 및 WPF 화면 미검증.
- 상태: 이번 master 커밋에 포함할 내용으로 확정(커밋 직전 기록). 푸시 결과는 원격 브랜치와 완료 응답으로 확인. 운영 배포 없음.

## 2026-09-16-03 — 남은 로컬 커밋 및 변경 이력 master 통합

- 이유: 미반영 브랜치의 커밋과 변경 이력을 master에 통합하고 원격 저장소에 반영.
- 변경: agent/wpf-7-user-configuration의 79f8910 커밋 이력을 master에 병합. 해당 launchSettings.json의 POPUP_USER_ID=E1002 설정은 이미 master에 동일하게 존재하여 소스 변경 없음. 오늘 작업 기록 2026-09-16-01 및 02를 함께 커밋 대상으로 포함.
- 주요 파일: version-history/CHANGELOG.md. 병합 대상 커밋의 파일은 popup-frameWork/Popup/Properties/launchSettings.json.
- 검증: 최신 origin/master와 동기화 상태 확인. 병합 충돌 및 소스 변경 없음. 실행 설정 JSON 파싱 성공. build/offline-wpf-dependencies와 feature/popup-video-db-samples의 커밋은 이미 master에 포함됨. 소스 변경이 없어 빌드 및 테스트는 추가 실행하지 않음.
- 상태: 병합 및 변경 이력 커밋 직전 기록. 앞선 두 항목의 미커밋·미푸시 표시는 최초 기록 당시 상태이며 이번 커밋에 함께 포함함. 푸시 결과는 작업 완료 응답과 실제 원격 브랜치로 확인. 운영 배포 없음.

## 2026-09-16-02 — 로컬 DB 문항 편집 및 표시 순서 마이그레이션 적용

- 이유: 미완료 상태였던 DB 변경을 마저 적용. 서버 JNDI 설정의 실제 대상은 localhost:5432/postgres이며 표시 순서·주관식 정답 관련 컬럼 3개가 누락되어 있었음.
- 변경: 기존 마이그레이션 3개를 단일 트랜잭션으로 실행하고 COMMIT 확인. popup.popup_notice.display_order(integer, NOT NULL, 기본값 100) 및 1 이상 제약, popup.popup_question.correct_answer(text), answer_match_mode(varchar(10), EXACT/CONTAINS 제약) 추가.
- 권한: 문항 템플릿 목록·상세 API 권한은 이미 존재하여 추가 행 0개. 기존 팝업 상세 권한 복사 SQL 실행 완료.
- 주요 파일: 실행한 ERD/popup_display_order_migration.sql, ERD/popup_question_answer_migration.sql, ERD/migrations/20260913_popup_question_template_permissions.sql. SQL 원본 변경 없음. 기록 파일 version-history/CHANGELOG.md 갱신.
- 검증: 적용 전후 팝업 5개·문항 3개 유지. 별도 연결에서 컬럼·제약 및 기존 표시 순서 기본값 100 확인. 실제 postgres DB에서 PopupQuestionDatabaseTest 1개 실행, 실패·오류·건너뜀 0개. 문항 저장·재조회·주관식/객관식 채점·공개 응답 정답 비노출·기존 템플릿 보존 검사 통과. 테스트 데이터 롤백 후 팝업/문항 수 유지 확인.
- 상태: 로컬 DB 반영 완료, 변경 이력 미커밋. 커밋·푸시·운영 배포 없음. 브라우저/WPF 화면 미검증. 템플릿 버전 증가·재제출 이력 정책·기존 설문 데이터 전환은 이번 마이그레이션 범위에 포함하지 않음.

## 2026-09-16-01 — 노트북 변경 반영 후 markdown 의존성 복구

- 이유: 최신 커밋에서 추가한 `react-markdown`, `remark-gfm`이 현재 PC에 설치되지 않아 모듈을 찾지 못하는 오류 발생.
- 확인: 프로젝트 지정 pnpm은 9.15.2이나 현재 전역 pnpm은 8.15.4. 두 패키지 모두 `MODULE_NOT_FOUND` 재현.
- 변경: `zero-rule-web`에서 `npx.cmd --yes pnpm@9.15.2 install --frozen-lockfile` 실행으로 로컬 의존성 복구. 소스, package.json, pnpm-lock.yaml 변경 없음. 전역 pnpm 버전 변경 없음.
- 주요 파일: `version-history/CHANGELOG.md`. 설치 대상은 Git 추적 제외된 `zero-rule-web/node_modules` 및 워크스페이스 의존성.
- 검증: 의존성 설치 종료 코드 0. Node ESM으로 두 패키지 import 성공. 설치 후 Git 추적 파일 변경 없음 확인. 전체 TypeScript 검사는 장시간 완료되지 않아 중단했으며 통과로 판단하지 않음. 실제 웹 화면 미검증.
- 상태: 변경 이력 미커밋. 커밋·푸시·배포 없음.

## 2026-09-15-05 — 로컬 작업 보존 및 최신 master 동기화

- 이유: 미커밋 로컬 변경이 있는 상태에서 원격 변경 반영이 막혀 Git 충돌 해결을 요청함.
- 변경: 로컬 수정 및 미추적 JSON을 stash에 백업하고 원격 13개 커밋을 fast-forward로 반영한 뒤 로컬 변경을 재적용. `Popup.csproj`와 서버 `PopupService.java`는 자동 병합됨.
- 보존: 미디어 내장·교체 이미지·데모 공지·영상 탐색·마크다운 미리보기·서비스 주석·로컬 설정 유지. 내부망에 맞춘 WebView2 SDK `1.0.3124.44` 고정과 원격 문항 편집 기능 유지.
- 주요 파일: `popup-frameWork/Popup/Popup.csproj`, `zero-rule-server-main/service/core/src/main/java/server/service/core/popup/PopupService.java`, 기존 로컬 수정 파일 및 `popup-frameWork/demo-text-notice.json`.
- 검증: 미해결 Git 항목 없음, HEAD와 origin/master 차이 0개, 자동 병합 외 로컬 수정 10개 파일은 stash와 동일. 지정 SDK 복원 후 WPF 빌드 경고·오류 0개. 전체 웹 `pnpm type-check` 통과. `git diff --check` 통과.
- 상태: 로컬 수정은 미커밋으로 유지. 추가 커밋·푸시·배포 없음. 백업 stash `backup before master sync 2026-09-15` 보존. 실제 UI 및 Java 테스트는 이번 동기화에서 실행하지 않음.

## 2026-09-15-04 — 실행 스크립트·이력 파일 커밋 및 master 반영 준비

- 이유: 작업 브랜치를 원격에 반영하고 master 병합·fetch·로컬 master 전환까지 정리.
- 변경: `shell/start-dev.ps1`, `AGENTS.md`, 변경 이력을 함께 커밋 대상으로 정리. 이전 항목의 미커밋·미푸시 표기는 최초 기록 시점의 상태임을 명시.
- 검증: 최신 origin/master의 추가 미반영 커밋 없음. PowerShell 구문 및 신규 파일 공백 검사 확인.
- 진행 상태: 이 항목은 커밋 직전에 작성함. 원격 반영 여부는 Git 원격 브랜치와 최종 작업 결과로 확인한다.
- 참고: MUI 참조 경로 수정과 실제 DB 마이그레이션은 이번 작업에 포함하지 않음.
## 2026-09-15-03 — 변경 이력 관리 시작

- 이유: 수정할 때마다 작업 내역을 누적하고 이후 작업에서도 기록을 유지하기 위함.
- 변경: `version-history/CHANGELOG.md`에 기록 규칙과 초기 이력 작성. 루트 `AGENTS.md`에 수정 시 이력 갱신 규칙 추가.
- 주요 파일: `version-history/CHANGELOG.md`, `AGENTS.md`.
- 검증: 문서 내용과 Git 변경 상태 확인.
- 상태(최초 기록 당시): 미커밋·미푸시.

## 2026-09-15-02 — master 병합 및 공통 UI 타입 오류 검증

- 이유: 현재 작업 브랜치에 없던 다중 모니터 배경 팝업과 관리자 설정을 반영하기 위함.
- 변경:
  - `origin/master`의 `7eec255`를 `feat/popup-question-editor-erd`에 병합.
  - 모니터별 배경창, 배경 클릭 차단, 관리자 배경 사용 여부·어둡기 설정 반영.
  - 최신 문항 편집 기능에 기존 문항 템플릿 조회·불러오기 기능 통합.
  - 중복 문항 저장 SQL 제거, 로컬 DB 설정 유지.
  - 통합 ERD에 표시 우선순위와 주관식 정답·비교 방식 컬럼 반영.
- 주요 파일:
  - `popup-frameWork/Popup/Managers/BackgroundOverlayManager.cs`
  - `zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx`
  - `zero-rule-web/main/src/features/RgstPop/PopupQuestionTemplatePicker.tsx`
  - `zero-rule-server-main/service/core/src/main/java/server/service/core/popup/PopupService.java`
  - `zero-rule-server-main/repo/core/src/main/resources/mappers/popup/PopupMapper.xml`
  - `ERD/01_schema.sql`
- 검증:
  - Java API 컴파일 성공, 서비스·영상 API 테스트 20개 통과.
  - DB 연결 테스트 1개는 연결 설정이 없어 건너뜀. 실제 DB 마이그레이션 미실행.
  - 지정 WebView2 SDK 복원 후 WPF 빌드 성공, 경고·오류 0개. 실제 다중 모니터 동작은 미검증.
  - 팝업 관련 9개 파일 타입 검사 오류 0개.
  - 원래 설정의 전체 프런트엔드 타입 검사는 공통 UI의 MUI 스타일 타입 충돌로 실패.
  - 후속 원인 검증: 대표 컴포넌트 2개에서 오류 재현. 메모리상으로 MUI 참조 경로를 통일하면 전체 885개 파일 검사 오류 0개.
- 커밋: `4e54d19` (부모: `d6a7b0f`, `7eec255`). 최초 기록 당시 원격 푸시 미실행.
- 남은 사항: MUI 경로 통일은 검증만 했으며 실제 `tsconfig.json` 수정은 아직 하지 않음.

## 2026-09-15-01 — 개발 서버 통합 실행 스크립트

- 이유: 한 번의 명령으로 Java 백엔드와 프런트엔드 개발 서버를 실행하기 위함.
- 변경: `shell/start-dev.ps1` 추가. 백엔드 `:app:bootRun -Pprofile=local`과 프런트엔드 `pnpm run dev`를 각각 별도 PowerShell 창에서 실행.
- 주요 파일: `shell/start-dev.ps1`.
- 실행: 프로젝트 루트에서 `powershell -ExecutionPolicy Bypass -File .\shell\start-dev.ps1`.
- 검증: PowerShell 구문 검사 통과. 스크립트를 통한 실제 서버 실행은 미검증.
- 상태(최초 기록 당시): 미커밋·미푸시. master 병합 커밋에는 포함하지 않음.
