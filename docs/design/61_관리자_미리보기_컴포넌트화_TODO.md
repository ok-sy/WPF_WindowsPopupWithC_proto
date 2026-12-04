# 61. 관리자 등록 화면 인라인·모달 미리보기 컴포넌트화 TODO

기준일: 2026-10-20 (KST)
상태: **구현 완료(61-1~61-11) · 실제 관리자 웹 로그인 화면 회귀 미실행**

## 목적

기존 팝업 등록 화면의 우측 인라인 미리보기와 ‘실제 크기로 보기’ 버튼으로 여는 모달을 다른 등록 화면에서도 사용할 수 있도록 분리한다.
기존 PopupPreview.tsx는 공통 렌더러로 재사용하고, PopupEditorDialog.tsx에 묶여 있는 미리보기 배치·크기 계산·모달 제어의 책임을 정리한다.

## 범위

| 구분 | 이번 범위 |
|---|---|
| 우측 인라인 미리보기 | 컨테이너·배치·크기 안내·확대 진입 UI를 독립 컴포넌트로 분리 |
| 버튼으로 여는 미리보기 | 모달의 열기·닫기·표시 위치·크기·배경 및 종료 UI를 독립 컴포넌트로 분리 |
| 팝업 내용 렌더링 | 기존 PopupPreview 및 SurveyPreview·AspectVideoArea 등 하위 컴포넌트 공유 |
| 부모 등록 화면 | 입력 폼·편집 원본 데이터·저장·상세 조회를 담당 |
| JSON 변환 | 제외. 저장 요청 정규화·직렬화·HTML↔Blocks 변환 모듈 분리는 수행하지 않음 |
| 서버·WPF | 이번 범위에서 코드·API 계약·DB 변경 없음 |

컴포넌트 이름은 아래 초안대로 확정했다(InlinePopupPreview.tsx·PopupPreviewDialog.tsx, 계산 함수 popupPreviewDialogLayout.ts).

## 컴포넌트 책임 초안

### InlinePopupPreview
- 편집 중인 팝업 객체를 props로 받는다.
- 우측 패널의 배치·미리보기 표시 및 현재 크기 안내를 담당한다.
- 필요 시 onOpenPreview 콜백으로 확대 모달 열기를 요청한다.
- 자체 저장 API나 등록 화면 조회 API를 호출하지 않는다.
- 팝업 콘텐츠 렌더링은 기존 PopupPreview로 위임한다.

### PopupPreviewDialog
- popup, open, onClose 등을 받아 실제 크기 미리보기를 표시한다.
- 창 크기 모드·작업 영역·표시 위치·배경 Overlay·닫기 UI를 처리한다.
- 뷰포트 변경·콘텐츠 권장 크기 변화에 따른 재계산을 처리한다.
- 입력 폼과 저장 API에 직접 의존하지 않는다.
- 모달을 닫아도 등록 중인 본문·설문 답안 설정 등 편집 원본을 변경하지 않는다.

### 공통 PopupPreview
- 헤더·콘텐츠·푸터 및 TEXT/IMAGE/VIDEO/SURVEY/QUIZ 유형별 표시를 공유한다.
- 인라인용과 모달용으로 렌더러를 복사하지 않는다.
- 모달 전용 배치·배경 처리와 콘텐츠 렌더러의 책임을 구분한다.

## 데이터·의존성 원칙

- 부모가 편집 원본의 단일 소유자이며 두 미리보기는 같은 최신 데이터를 받는다.
- 설문 선택·미리보기 시청 비율 등 시연 상태는 편집 원본과 분리한다.
- API나 등록 폼 없이 샘플 객체를 전달해 미리보기를 렌더링할 수 있어야 한다.
- onRecommendedSize 등 기존 계산 결과 콜백의 소유·초기화 시점을 정리한다.
- 크기·배치 계산 함수의 최소한의 추출은 UI 분리를 위한 범위에 포함한다. JSON 변환 재설계로 확대하지 않는다.
- 현행 AdminPopupDetail 공용 타입을 우선 사용하고 동일 타입을 새로 복제하지 않는다. API 전용 정보가 표시 컴포넌트에 불필요하게 결합되어 있으면 필요한 props 범위만 좁힌다.
- 다른 프로젝트 이식에 필요한 @local/domain 타입 정의·export, @ 별칭, MUI·아이콘, 공용 표시 모듈·로고·스타일 의존성을 목록으로 남긴다.
- normalizePopupLink 등 기존 보조 모듈은 현재 사용 관계를 문서화하며, URL 정책 변경이나 JSON 변환 모듈 분리를 이번 작업으로 수행하지 않는다.

## TODO

- [x] **61-1 현행 경계 조사**: PopupEditorDialog의 우측 패널, 실제 크기 버튼, previewOpen·fitWindow 상태, previewDialogSize·위치 정렬·Overlay 계산, PopupPreview 호출부를 구분한다.
  - 구현: PopupEditorDialog의 우측 패널 제목·버튼·PopupPreview(onRecommendedSize=setFitWindow), previewOpen 상태, fitWindow를 쓰는 IMAGE 크기 안내와 previewDialogSize, PREVIEW_POSITION_ALIGN·가장자리 여백·Overlay 값, 모달 Dialog·종료 버튼을 경계로 구분.
- [x] **61-2 입력·콜백 계약**: popup·열림 상태·종료·확대 요청·권장 크기 전달의 최소 props와 책임을 정의한다. 데이터 복사·API 호출을 불필요하게 요구하지 않는다.
  - 구현: 인라인 `popup`·`onOpenPreview?`·`onRecommendedSize?`·`title?`, 모달 `popup`·`open`·`onClose`·`recommendedSize?`로 확정. 열림 상태와 권장 크기 보관은 부모 소유, 두 컴포넌트는 popup을 복사·변경하지 않는다.
- [x] **61-3 인라인 분리**: 우측 미리보기 컨테이너와 관련 UI를 독립 컴포넌트로 옮기고 등록 화면에 다시 연결한다.
  - 구현: InlinePopupPreview.tsx 추가, 편집기 우측 패널을 교체.
- [x] **61-4 모달 분리**: 실제 크기 미리보기 Dialog와 배경·위치·크기·종료 UI를 독립 컴포넌트로 옮긴다.
  - 구현: PopupPreviewDialog.tsx 추가. 크기·위치·여백·Overlay 계산은 popupPreviewDialogLayout.ts 순수 함수로 이동(계산식 동일). 모달은 자체 PopupPreview의 권장 크기를 받아 단독 사용 가능하고, 브라우저 창 resize에서 다시 계산한다(기존에는 다른 렌더 때만 반영).
- [x] **61-5 렌더러 공유**: 두 표시 방식이 같은 PopupPreview를 사용하고 유형별 UI·판정 로직이 중복되지 않도록 한다.
  - 구현: 두 컴포넌트 모두 기존 PopupPreview를 그대로 사용. 유형별 UI·채점·잠금 로직 복제 없음, PopupPreview 변경 없음.
- [x] **61-6 상태 생명주기**: 모달 열기·닫기·재열기, 팝업 변경·유형 변경·템플릿 불러오기에서 이전 미리보기 상태·원본 크기가 섞이지 않도록 초기화 기준을 정의한다. 두 미리보기가 동시에 존재할 때 이벤트·미디어 리소스도 확인한다.
  - 구현: 모달 내용은 닫히면 언마운트되어 재열기 시 시연 상태 초기화, 닫을 때 모달이 측정한 권장 크기도 초기화. 편집기를 다시 열면 previewOpen을 닫힘으로 초기화. 유형 변경·템플릿 적용 시 권장 크기는 PopupPreview가 다시 보고(null 포함). 동시 표시 시 AspectVideoArea가 각각 메타데이터만 읽고(음소거·자동 재생 없음) 모달 종료 시 모달 쪽만 정리됨을 확인.
- [x] **61-7 기존 표시 보존**: FIXED/RATIO/FULLSCREEN, IMAGE ADAPTIVE/FIT_TO_IMAGE/ORIGINAL, 원본 비율, 헤더·푸터·설명 표시, 위치·Overlay·폰트 서식·기울임·들여쓰기·긴 콘텐츠 스크롤을 확인한다.
  - 구현: FIXED·RATIO·FULLSCREEN, 9개 위치 중 CENTER·TOP_LEFT·BOTTOM_RIGHT, 일반 24px·영상 0px 여백, Overlay ON/OFF, IMAGE FIT_TO_IMAGE 크기를 새 하네스로 확인. 렌더러 표시(IMAGE 모드·서식·스크롤 등)는 PopupPreview 미변경이며 기존 하네스로 회귀 확인.
- [x] **61-8 설문·영상 보존**: 설문 선택·필수 안내·퀴즈 제출 시연·VIDEO+QUIZ 원본 비율 할당과 시청 기준 시연이 양쪽에서 유지되는지 확인한다. 관리자 미리보기와 실제 WPF의 차이를 기존 문서와 맞춘다.
  - 구현: 설문 선택이 모달에만 반영되고 재열기 시 초기화, VIDEO+QUIZ 시청 잠금 안내 유지 확인. 퀴즈 채점·VIDEO+QUIZ 비율 할당은 기존 verify-completion-ux-43 회귀로 확인. WPF와의 차이 문서(POPUP_PREVIEW_WPF_PARITY.md)는 컴포넌트 이름만 갱신.
- [x] **61-9 연결·이식 검증**: 신규 등록·수정·템플릿 적용에서 최신 입력이 양쪽에 반영되고, 미리보기 조작이 저장 데이터에 섞이지 않는지 확인한다. 등록 모달 밖의 최소 호스트에서도 샘플 props로 표시할 수 있는 예시를 만든다.
  - 구현: scripts/verify-popup-preview-61(.cjs·-entry.tsx)에 등록 화면 없는 최소 호스트를 두고 동결한 샘플 popup으로 표시·조작 후 객체 불변 확인. 실제 등록 화면의 신규·수정·템플릿 적용 흐름은 브라우저 실화면 미실행.
- [x] **61-10 의존성·인계**: 필요한 파일·타입 export·별칭·패키지·리소스와 최소 사용 예시를 문서화한다. 폐쇄망 반입 시 RgstPop 폴더만 복사하면 부족할 수 있음을 명시한다.
  - 구현: docs/interfaces/ADMIN_POPUP_PREVIEW_COMPONENTS.md에 props·사용 예시·상태 규칙·이식 의존성(같은 폴더 12개 파일, @local/domain 타입 export 경로, @/ 별칭, routerUrlOf, 로고 리소스, MUI·아이콘 패키지) 기록. RgstPop 일부 복사만으로 부족함을 명시.
- [x] **61-11 검증 기록**: 변경 파일 타입 검사와 필요한 화면 회귀를 수행하고, 실제 브라우저 검증·미실행 항목을 구분한다. 이번 TODO 작성 시점에는 구현·실행 검증을 완료로 표기하지 않는다.
  - 구현: 아래 검증 기록 참조.

## 완료 기준

- 등록 화면 외부에서도 전달한 팝업 객체로 인라인·모달 미리보기를 사용할 수 있다.
- 부모 등록 폼의 내부 state·상세 조회·저장 API를 가져오지 않아도 된다.
- 공통 렌더러를 복제하지 않고 기존 기능과 표시를 유지한다.
- 모달 종료 후 편집 데이터가 유지되며 샘플 시연 값이 저장 요청으로 유입되지 않는다.
- JSON 변환 로직 분리는 후속 검토로 남기며 본 TODO 완료 조건에 포함하지 않는다.

## 주요 확인 파일

- zero-rule-web/main/src/features/RgstPop/PopupEditorDialog.tsx
- zero-rule-web/main/src/features/RgstPop/PopupPreview.tsx
- zero-rule-web/main/src/features/RgstPop/SurveyPreview.tsx
- zero-rule-web/main/src/features/RgstPop/AspectVideoArea.tsx
- zero-rule-web/main/src/features/RgstPop/imagePreviewLayout.ts
- zero-rule-web/sub/domain/src/model/PopupAdmin.ts 및 타입 export 진입점
- docs/reviews/POPUP_PREVIEW_WPF_PARITY.md

## 검증 기록 (2026-10-20)

- 웹 `tsc --noEmit` 오류 0, 변경 파일 eslint 오류 0.
- 신규 `node scripts/verify-popup-preview-61.cjs` 42건 통과(headless Edge, 최소 호스트).
- 기존 하네스: verify-image-preview 34건, verify-completion-ux-43 60건, verify-survey-rich-text-55 23건, verify-question-template-picker 7건 통과. verify-rich-text-49는 처음 두 번 'Mixed bold selection is shown as mixed'(서식 메뉴 선택 상태, 미리보기 분리와 무관)에서 실패하고 세 번째 실행에서 40건 통과.
- 미실행: 실제 관리자 웹 로그인 화면에서 신규·수정·템플릿 적용 후 미리보기 확인, 다른 등록 화면에 실제 이식.


## 추가 TODO — IMAGE 실제 크기 미리보기 모서리/그림자 충돌 (2026-11-06)

상태: **로컬 재현·수정 완료(61-13·14) / 폐쇄망 CSS 원본 추적·실화면 확인 대기(61-12·15·16 일부)**

### 재현 조건과 범위

- 폐쇄망 관리자 웹에서 **팝업 타입 IMAGE**, **실제 크기로 보기** 모달을 열었을 때 모서리 둥글기(`border-radius`)가 기대값과 다르게 **0으로 강제 적용**되고, 그림자가 **이중으로 보이는** 현상을 확인.
- TEXT/VIDEO/SURVEY/QUIZ 등 다른 타입에서 동일 현상은 현재 관찰되지 않음. IMAGE 한정 분기와 전역 CSS 간 충돌을 우선 조사하며 원인을 IMAGE 자체로 단정하지 않는다.
- 관련 사진의 **깨진 이미지 표시는 잘못된 테스트 파일 경로로 발생한 별도 상황**이며 이번 수정 범위에서 **제외**. 이미지 URL·업로드·리소스 경로를 이 결함의 원인으로 연결하지 않는다.

### 현행 코드 기반 점검 지점

| 위치 | 현행 설정/단서 | 확인 사항 |
| --- | --- | --- |
| `PopupcommonComponent/PopupPreviewDialog.tsx` | 모달 `Dialog`의 `slotProps.paper.sx`에 `borderRadius: '6px'`, `bgcolor: 'transparent'`, `overflow: 'hidden'` | 해당 스타일이 폐쇄망에서 실제 적용되는지, 다른 선택자의 `border-radius: 0`에 덮이는지 확인 |
| `PopupcommonComponent/PopupPreview.tsx` | 외부 렌더러 Box 및 내부 `Paper`에 FULLSCREEN이 아니면 `borderRadius: '6px'`; `Paper elevation={isSurvey ? 0 : 8}` | IMAGE에서 내부 Paper 그림자(elevation 8)가 적용되며 모달 Dialog Paper의 기본 그림자와 겹치는지 확인 |
| 폐쇄망 DevTools Styles | `.MuiDialog-root .MuiPaper-root` 계열 규칙에서 `border-radius: 0` 표시됨 | **선택자 선언 원본 CSS/스타일 주입 위치**, 우선순위·로드 순서 및 어떤 DOM Paper에 매칭되는지 확인. GitHub 소스에서 해당 정확한 선언 위치는 미확인 |
| MUI Dialog 구조 | 바깥 Dialog Paper 내부에 미리보기용 Paper 중첩 | Paper 각각의 `box-shadow` 계산값 및 실제 그림자 소유자 추적; 사진의 `--Paper-shadow` CSS 변수와 `box-shadow`가 적용된 노드 확인 |

### 구현 전·후속 검증 TODO

- [ ] **61-12 원인 CSS 추적** (폐쇄망 확인 필요): IMAGE 실제 크기 모달의 Dialog Paper와 PopupPreview Paper를 각각 DevTools로 선택하여 `border-radius` Computed 값·적용/취소된 Style·선택자 출처(파일/행)·상속이 아닌 우선순위를 기록한다. `MuiDialog-root` 하위 Paper 전체를 대상으로 하는 폐쇄망 스타일인지 확인.
- [x] **61-13 radius 복원**: 원인 규칙의 적용 범위를 정리하여 IMAGE 일반 창의 **6px 모서리**를 유지하고 FULLSCREEN의 0px 동작은 유지한다. 무조건적인 `!important` 덮어쓰기는 우선 해결책으로 사용하지 않는다.
- [x] **61-14 그림자 소유자 단일화**: 외부 Dialog Paper와 내부 PopupPreview Paper 각각의 `box-shadow` 및 `--Paper-shadow` 값을 확인한다. IMAGE 실제 크기 미리보기에서 시각적 그림자가 한 번만 적용되도록 책임을 한 계층으로 정리하되, 기본 Dialog/인라인 다른 타입의 그림자 정책을 임의 변경하지 않는다.
- [ ] **61-15 IMAGE 조건별 검증** (radius·shadow·24px 여백은 하네스 확인, 폐쇄망 화면 대기): IMAGE의 ADAPTIVE/FIT_TO_IMAGE/ORIGINAL, FIXED/RATIO/FULLSCREEN 및 인라인/실제 크기 미리보기를 비교해 radius·shadow·이미지 표시 영역·푸터·스크롤·크기 계산의 변화를 검증한다.
- [ ] **61-16 회귀·환경 비교** (로컬 TEXT/VIDEO/SURVEY/QUIZ·샘플 하네스 회귀 확인, 폐쇄망 비교 대기): 동일 HTML/CSS 노드를 로컬과 폐쇄망 브라우저에서 비교하고, 프로젝트 MUI 및 전역 CSS 로드 순서 차이를 기록한다. TEXT/VIDEO/SURVEY/QUIZ와 기존 등록·샘플 화면도 회귀 확인한다. 변경 시 관련 웹 타입 검사·미리보기 검증을 별도로 수행한다.

**변경 제한(정의 시점):** TODO 정의 커밋은 정의서만 갱신했다. 수정 범위는 아래 구현 결과와 같다.

### 재현·구현 결과 (2026-11-06)

- 재현: 저장소에 없는 폐쇄망 규칙을 `.MuiDialog-root .MuiPaper-root { border-radius: 0 }`으로 가정해 headless Edge에 주입. 다른 유형은 계산값이 0이어도 내부 Paper가 틀을 채워 6px 틀(`overflow: hidden`)에 잘려 둥글게 보이고, IMAGE는 틀 패딩 24px로 안쪽에 있어 직각이 드러난다. 그림자 이중 표시는 규칙이 없어도 재현되어 저장소 코드 문제로 확인했다.
- 24px 패딩은 WPF `PopupOuterGrid Margin="24"`(그림자 여백)에 대응하므로 유지한다.
- 수정: IMAGE 일반 창의 Dialog Paper `boxShadow: none`, 내부 Paper 둥글기 `'&&&'`(우선순위 0,3,0)로 지정. `!important`와 폐쇄망 CSS 변경 없음. Dialog Paper 자체의 계산값은 규칙이 있으면 0으로 남지만 IMAGE는 투명·그림자 없음이라 보이지 않는다. 다른 유형의 Dialog 그림자는 유지한다.
- 미확인: 폐쇄망 규칙 원본·전체 내용, 폐쇄망 실화면, 로컬 관리자 웹 실화면.

## 추가 TODO — VIDEO 및 전체 유형 미리보기 레이아웃 회귀 검증 (2026-11-16)

- [x] (코드 대조·수정 완료, 캡처 비교 대기) **61-17 실제 크기 미리보기 Dialog와 WPF 팝업 대조.** 관리자 화면에서 VIDEO 미리보기의 레이아웃이 실제 팝업과 다르다는 피드백이 있었다. 차이가 발생한 영역, 화면 크기·배율 및 원인은 재현 후 기록한다.

### 구현 시 확인할 사항

- 관리자 웹의 `PopupPreviewDialog.tsx`, `popupPreviewDialogLayout.ts`, `PopupPreview.tsx`와 WPF의 `PopupWindow.xaml(.cs)`, VIDEO 콘텐츠 뷰의 크기·여백 계산을 대조한다. 기존 [미리보기·WPF 대조 기록](../reviews/POPUP_PREVIEW_WPF_PARITY.md)을 비교 기준으로 사용한다.
- 동일 설정·콘텐츠를 실제 크기 미리보기와 WPF에 적용하고 화면 캡처를 나란히 비교한다. 뷰포트, 브라우저 확대율, Windows 해상도·DPI, 팝업 크기 모드를 기록하고, 바깥쪽 Dialog 여백과 팝업 자체의 레이아웃 차이를 구분한다.
- VIDEO를 먼저 확인한다. 가로·세로 원본 비율, 영상 영역 높이와 잘림, 제목·설명 및 헤더·푸터 배치, 패딩과 스크롤을 비교한다. 미리보기가 시청 기준 충족 상태를 표시하는 기존 정책을 고려한다.
- TEXT, IMAGE(지원 크기 모드 및 채움 표시), SURVEY, QUIZ, VIDEO+QUIZ도 비교한다. 공통 헤더·본문·푸터, 모서리·그림자·Overlay, 긴 콘텐츠 스크롤을 점검하고, VIDEO+QUIZ는 영상 영역과 문항 배분을 추가 확인한다.
- 완료 기준은 유형별 캡처와 차이 기록을 남기고, 문서상 허용된 차이와 수정 대상 차이를 구분하는 것이다. 수정 대상은 같은 조건에서 다시 비교하고 다른 유형과 인라인 미리보기에 회귀가 없는지 확인한다. 현재는 피드백 기록 및 검증 계획 단계다.

### 구현 전에 결정할 사항

현재 미결 정책은 없다. 비교 결과 기존 사양에서 허용 여부를 정하지 않은 레이아웃 차이가 확인되면 해당 차이만 별도로 판단한다.

### 61-17 결과 (2026-11-16)

- 방법: 웹 `PopupPreview.tsx`·`PopupPreviewDialog.tsx`·`popupPreviewDialogLayout.ts`·`AspectVideoArea.tsx`와 WPF `PopupWindow.xaml(.cs)`·`PopupStyles.xaml`·`VideoPopupView.xaml`·`VideoQuizPopupView.cs`·`AspectSizing.cs`를 코드로 대조했다. 화면 캡처 비교는 아직 하지 않았다.
- 가장 유력한 피드백 원인: 단독 VIDEO 영상 영역이 남은 높이를 채우지 못하고 `minHeight: 170`에 머물렀다(상위 래퍼에 높이가 IMAGE만 있어 `height: 100%`가 auto로 계산). WPF는 `VideoRow Height="*"`로 창을 채운다. 760 높이 창에서 WPF 약 370 대 웹 170.
- 결정: 미기록 차이 전체를 수정하기로 했다(공통 Header·Footer 포함).
- 수정
  - VIDEO: 본문을 세로 flex로 두고 영상 영역이 남은 높이를 채움. 순서를 제목 → 영상 → 컨트롤 모형 → 설명으로 변경(설명은 영상 아래 14px `#4B5563`). 웹 전용 "완료 기준·기본 음량" 안내 삭제. 영상 영역 검정 배경·1px `#D1D5DB` 테두리·모서리 8. 콘텐츠 제목 22/600·아래 여백 15.
  - 동영상+퀴즈: 같은 순서·영상 영역 스타일. 높이 식을 WPF `AspectSizing`과 같이 테두리 포함 `(폭 − 2) × 세로/가로 + 2`로 바꾸고 폭은 테두리를 포함한 바깥 폭으로 측정.
  - 공통: Header 제목 기본 17/600, 본문 여백 28/24, Footer 높이 80(IMAGE 외 최소 높이)·여백 28/8/28/16·구분선 제거·확인 버튼 118×44.
- 허용 차이로 남긴 것: 컨트롤바 텍스트 모형, 실제 재생 안 함, 동영상+퀴즈 제목 생략 방식, 글꼴·DPI(PARITY 문서 기존 항목). 영향 낮은 미기록 차이(모달 상한 0.96, RATIO 보정, 동영상+퀴즈 상한의 패딩 포함)는 PARITY 문서에 기록하고 미수정.
- 검증: `tsc --noEmit` 통과, 변경 파일 eslint 경고·오류 없음. 하네스 `TODO61 preview` 126건(61-17 4건 추가: 영상 영역 채움·설명 위치, 영상·설명 스타일·안내 삭제, 제목·헤더·본문 여백, 푸터 80·버튼 44·구분선 없음), `completion UX 43` 76건(동영상+퀴즈 높이 식 기대값을 테두리 포함으로 갱신), `TODO69 sample` 62건(삭제한 완료 기준 안내 대신 영상 영역 표시 확인), `IMAGE preview` 54건, `survey rich text 55` 67건, `guide render` 31건, `guide registry` 296건, `rich text 49` 75건, `RgstPop quiz rule` 25건, `TODO64 transform` 78건, `quiz option byte 73` 44건, `question template picker` 7건, `pickPopupFields` 34건 통과.
- 보완(2026-11-16): 단독 VIDEO 미리보기에도 실제 영상을 넣었다. `AspectVideoArea.tsx`의 `FillVideoArea`가 남은 높이를 채운 검정 영역 안에 음소거·메타데이터만 읽은 video를 contain으로 그린다(WPF `Stretch=Uniform`). 재생하지 않으며 영역 높이를 영상 비율로 계산하지 않는다(WPF 단독 VIDEO도 `EnableAspectSizing` 미사용). 주소 없음·읽기 실패는 재생 아이콘과 안내 문구. 영상 레터박스 배경은 WPF와 같은 검정으로 통일(동영상+퀴즈 포함). 하네스 `completion UX 43` 78건(신규 2건: Demo 영상 contain·음소거·정지, 읽기 실패 안내). 1회 실행에서 동영상+퀴즈 메타데이터 검사가 대기 시간 안에 응답을 받지 못해 실패했고 이후 2회 연속 통과(이번 변경과 무관한 경로).
- 미실행: 관리자 웹 실화면과 WPF 캡처 나란히 비교(유형별), TEXT·IMAGE·SURVEY·QUIZ 공통 헤더·푸터 변경의 실화면 확인.

### 61-18 나중에 보기 버튼 크기 정렬과 푸터 회귀 검증

- 상태: 구현·자동 검증 완료(2026-11-18), 폐쇄망 실화면 확인 대기.
- 이슈: 폐쇄망 VIDEO 실제 크기 미리보기에서 ‘나중에 보기’가 브라우저 검사 기준 93.45 × 32px로 표시돼 ‘확인’보다 작다. Git main `1ee96e5`의 `PopupPreview.tsx`는 일반·설문 푸터에서 ‘나중에 보기’를 크기 지정 없는 MUI 텍스트 버튼으로 그린다. 일반 푸터의 ‘확인’은 최소 너비 118px, 높이 44px을 지정한다.
- WPF 기준: `PopupWindow.xaml`의 `FooterLaterButton`은 `PopupStyles.xaml`의 `SecondaryActionButtonStyle`을 적용한다. 이 스타일은 `ActionButtonStyle`의 최소 너비 118 DIP와 높이 44 DIP를 상속하고 밝은 배경과 테두리로 보조 버튼을 구분한다.
- [x] 관리자 웹 `PopupPreview.tsx`의 일반·설문 푸터에서 ‘나중에 보기’를 최소 너비 118px, 높이 44px로 맞추고 보조 버튼 스타일을 적용한다. 용도별 버튼 구분과 기존 클릭 핸들러를 유지한다. WPF 스타일을 비교 기준으로 사용한다.
- [x] 브라우저 100%에서 동일 데이터로 인라인·실제 크기 Dialog와 WPF를 비교한다. TEXT·IMAGE(푸터 사용 시)·VIDEO·SURVEY·QUIZ·VIDEO+QUIZ에서 ‘나중에 보기’ 크기와 좌측 배치, ‘확인’ 또는 ‘제출’과의 세로 정렬을 확인한다.
- [x] 좁은 인라인 폭과 확대 배율에서 푸터 문구·체크박스·버튼의 겹침·잘림을 확인한다. `showFooter`·`showLater` 조합, 시청·제출 잠금 중 ‘나중에 보기’ 동작, 활성·비활성 상태를 회귀 검증한다.
- [ ] 웹 타입 검사와 관련 미리보기·완료 동작 검증을 실행하고, 웹·WPF 비교 및 폐쇄망 실화면 결과를 기록한다. (웹 검사·WPF 비교 완료, 폐쇄망 실화면 대기)
- 구현(2026-11-18): `PopupPreview.tsx`에 `SECONDARY_FOOTER_BUTTON_SX`(WPF `SecondaryActionButtonStyle`: 최소 너비 118·높이 44·좌우 여백 22·모서리 9·SemiBold·배경 #F3F4F6·테두리 #D1D5DB, hover #E5E7EB·누름 #D1D5DB)를 두고 일반·설문 푸터의 ‘나중에 보기’와 설문 푸터 보조 ‘닫기’(WPF `FooterAuxCloseButton`과 같은 스타일)에 적용. 클릭 핸들러·표시 조건·‘확인’·‘제출’ 버튼은 변경 없음. WPF 변경 없음.
- 비교(브라우저 100%, 같은 데이터): 웹 ‘나중에 보기’ 120.9×44, ‘확인’·‘바로가기’ 118×44, 설문·퀴즈·VIDEO+QUIZ ‘제출’ 132×46 — WPF 실측(Demo 8종, 96 DPI)과 모든 값 일치.
- 회귀(preview-61 신규 34건): TEXT·IMAGE·VIDEO·SURVEY·QUIZ·VIDEO+QUIZ × 인라인·실제 크기 Dialog에서 크기·모양·왼쪽 끝 배치·‘확인’/‘제출’과 세로 중앙 일치(차이 1 이하)·푸터 요소 겹침/잘림 없음, 좁은 인라인(520)·확대 배율(150% 상당 CSS 폭 667) + 푸터 글자 18, `showFooter`·`showLater` 조합 3종 숨김, 클릭 시 Dialog 닫힘.
- 확인된 기존 동작(이번 변경 무관): IMAGE 푸터는 높이 80 고정이라 좁은 인라인(520) + 푸터 글자 18 + 다시 보지 않기 체크에서 줄이 3줄로 바뀌면 아래가 잘린다. 변경 전 코드도 같은 결과(전후 비교)라 별도 판단 대상으로 남긴다.
- 해당 없음: 관리자 미리보기는 시청·제출 잠금을 시연하지 않아(2026-11-13 슬라이더 삭제) 잠금 중 ‘나중에 보기’ 동작과 비활성 상태는 WPF 테스트 범위다.
- 검증: 웹 `tsc --noEmit`·eslint 통과, preview-61 192·completion-ux-43 82·common-sample-69 63·image-preview 54·survey-rich-text-55 74·guide-render 31 통과. 남은 항목: 폐쇄망 실화면.
- 후속(2026-11-18): 푸터 버튼 높이를 ‘나중에 보기’·‘확인’·‘바로가기’·‘제출’(본문 제출 영역 포함)·보조 ‘닫기’ 모두 **32**로 통일하고 WPF에도 반영. 너비 하한(118·제출 132)·색·모서리는 유지.
  - WPF: `PopupWindow.xaml`의 `FooterLaterButton`·`FooterAuxCloseButton`·`FooterCloseButton`, `SurveyPopupView.xaml`의 `SubmitButton`에 `Height=32`·위아래 여백 0을 직접 지정. 결과 안내창(`PopupAlert`)이 공유하는 `ActionButtonStyle` 높이 44는 변경하지 않음.
  - 웹: `PopupPreview.tsx` `FOOTER_BUTTON_HEIGHT`(32)를 확인·바로가기·제출·나중에 보기·보조 닫기에 적용.
  - 실측(같은 데이터, 96 DPI·브라우저 100%): 웹·WPF 모두 ‘나중에 보기’ 120.9×32, ‘확인’·‘바로가기’ 118×32, ‘제출’ 132×32.
  - 검증: WPF 빌드 경고·오류 0, PopupWindowTests 563(신규 `CheckFooterButtonHeight61_18` 33건: 데모 8종 × 푸터 표시/숨김 × 글자 기본/18의 높이 32·세로 정렬, 공유 스타일 44 유지, `CheckVideoQuizAspect60` 제외), BehaviorTests 1,740(제출 높이 고정값 46→32). 웹 tsc·eslint, preview-61 192(높이 기대값 32)·completion-ux-43 82·common-sample-69 63·image-preview 54·survey-rich-text-55 74·guide-render 31 통과. 폐쇄망 실화면 미실행.
- 후속 2(2026-11-18): 32·34·36 버튼 높이와 80·72·64·56 푸터 높이를 실제 WPF 화면으로 비교(이미지 `docs/reviews/TODO61-18_footer_button_size/`, 반입 문서에 포함)한 뒤 **버튼 34·푸터 64(위아래 15)**로 확정.
  - WPF: 푸터 버튼 3종·본문 제출 버튼 `Height=34`. `FooterRow` 64·`MinHeight` 64(푸터 숨김 시 0), `FooterArea` 여백 28,15,28,15. VIDEO 푸터는 시청 진행 문구 때문에 설문과 같이 자동 높이(최소 64). IMAGE 창 크기 계산은 `FooterRow` 값을 그대로 써 64 반영.
  - 웹: `FOOTER_BUTTON_HEIGHT` 34, `POPUP_FOOTER_HEIGHT` 64(IMAGE 권장 크기 계산 포함), 일반 푸터 위아래 15·최소 64, 설문 푸터 위아래 15·최소 64. IMAGE 푸터도 고정 높이 대신 최소 높이로 바꿔 줄바꿈 시 잘림을 없앰(줄바꿈이 없으면 64 그대로). → 위 ‘확인된 기존 동작’(IMAGE 좁은 폭 잘림)도 해소.
  - 실측(같은 데이터): 웹·WPF 모두 ‘나중에 보기’ 120.9×34, ‘확인’·‘바로가기’ 118×34, ‘제출’ 132×34.
  - 검증: WPF 빌드 경고·오류 0, PopupWindowTests 595(`CheckFooterButtonHeight61_18` 65건: 버튼 34·세로 정렬, TEXT·IMAGE 푸터 64, 진행 문구 푸터 64 이상·내용이 위아래 15 안에 들어감, 공유 스타일 44 유지 / `CheckVideoQuizAspect60` 제외), BehaviorTests 1,740(제출 높이 34, FIT_TO_IMAGE 헤더·푸터 창 높이 318 → 302). 웹 tsc·eslint, preview-61 192(IMAGE 좁은 폭 잘림 예외 제거)·image-preview 54(헤더·푸터 크롬 418 → 402)·completion-ux-43 82·common-sample-69 63·survey-rich-text-55 74·guide-render 31 통과. 폐쇄망 실화면 미실행.

#### 61-18 후속 — 설문·텍스트 푸터 하단 여백 통일 (2026-11-19)

- 폐쇄망 화면에서 설문 ‘제출’과 텍스트 ‘확인’의 버튼 아래 여백 차이를 관찰했다. 캡처상 차이이며 실제 치수와 적용 버전은 구현 시 확인한다.
- [ ] 웹 미리보기의 `PopupPreview.tsx` 설문·일반 푸터와 WPF `PopupWindow.xaml`의 `FooterArea`, `PopupWindow.xaml.cs`의 `FooterRow`를 같은 기준으로 맞춘다. 한 줄 기준 푸터 최소 높이 64, 좌우 여백 28, 상하 기본 여백 15, 버튼 높이 34를 사용한다. 웹 설문 분기의 `px: 3` 및 가운데 정렬과 WPF 텍스트의 고정 행 높이를 확인한다.
- [ ] 필수 응답·제출 상태 안내나 체크박스가 줄바꿈되면 푸터를 위로 확장하고, 버튼은 푸터 하단 기준으로 정렬한다. 실제 버튼 하단과 팝업 내부 하단 사이가 15px(웹) 또는 15 DIP(WPF)인지 확인한다.
- [ ] 같은 데이터로 TEXT·SURVEY 기본 한 줄, 긴 안내 문구·체크박스, 좁은 인라인·실제 크기 Dialog·확대 배율을 검증한다. 공통 푸터를 공유하는 VIDEO·IMAGE·QUIZ·VIDEO+QUIZ도 버튼 잘림·겹침과 본문 스크롤 회귀를 확인한다. 푸터 숨김 시 빈 공간이 남는지, 설문 본문 제출 경로가 동작하는지도 확인한다.
- [ ] TEXT 560×750에서 웹 미리보기가 WPF보다 하단이 약 15px 더 크게 보인다는 폐쇄망 관찰을 재현한다. 같은 크기 모드와 배율에서 창 외곽 높이, 그림자 여백을 제외한 패널 높이, 푸터 높이, 버튼 하단부터 패널 하단까지의 거리를 각각 비교한다. 웹 푸터의 `padding-bottom: 15px`과 WPF `FooterArea`의 하단 15 DIP가 각 레이아웃에 한 번만 반영되는지 확인한다. 관찰된 차이의 원인은 실측으로 확정한다.
- 추가 관찰(폐쇄망 인라인 DevTools): `pb: 0` 확인 상태에서 선택한 푸터 `Stack`의 상하 패딩은 0px, 좌우는 28px, 계산된 높이는 64px이었다. Git의 일반 푸터는 `minHeight`와 `alignItems="center"`를 사용하므로, 34px 버튼이 64px 푸터 안에 가운데 정렬되면 패딩이 0이어도 위아래가 각각 15px 남을 수 있다. 인라인·실제 크기 Dialog·WPF에서 버튼 하단과 내부 패널 하단을 각각 실측해 기존 15px 차이와의 관계를 확인한다.
- [ ] 웹 타입 검사·미리보기 회귀 검증, WPF 빌드·화면 대조, 폐쇄망 실화면 결과를 기록한다. 이번 후속 항목은 구현·검증 대기다.

## 추가 TODO — 61-19 폐쇄망 미리보기 헤더 글자 크기 (2026-11-19)

- **상태** · 폐쇄망 DevTools에서 원인 확인. 2026-11-19 웹 코드 적용·하네스 검증 완료. 폐쇄망 실화면 재검증 대기.
- **현상과 원인** · 폐쇄망 관리자 미리보기의 헤더 제목이 기본 17px에서 12px로 표시됐다. 폐쇄망 `theme/index.ts`의 `MuiTypography.styleOverrides.root['&.MuiTypography-body1']`가 제목의 `sx.fontSize`보다 높은 선택자 우선순위로 적용됐다. 전역 규칙의 12px 선언을 주석 처리했을 때 17px로 표시됐다. Git 기준 [PopupPreview.tsx](../../zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx#L669)의 헤더 `Typography`는 `headerFontSize ?? POPUP_DEFAULT_FONT_SIZES.header`를 직접 지정한다.

### 구현 시 확인할 사항

- [x] 관리자 웹 공통 `PopupPreview`의 헤더 제목 한 곳에 `sx['&&'].fontSize`로 기존 값을 적용한다. 전역 `body1` 12px 규칙을 켠 상태에서 검증한다.
- [x] `&&`와 전역 규칙은 CSS 우선순위가 같으므로, 인라인과 실제 크기 Dialog 양쪽에서 생성 CSS의 적용 순서와 Computed `font-size`를 확인한다. 기본 17px과 명시값(예: 14px, 22px)이 그대로 표시되고, `showHeader=false`이면 헤더가 숨겨져야 한다.
- [ ] TEXT·IMAGE·VIDEO·SURVEY·QUIZ·VIDEO+QUIZ에서 공통 헤더와 로고·말줄임, 본문·푸터 및 전역 `body1` 적용 화면을 회귀 확인한다. 웹 타입 검사·변경 파일 eslint·미리보기 하네스와 폐쇄망 실화면 결과를 기록한다.
  - 2026-11-19 로컬: `verify-popup-preview-61.cjs`에 전역 body1 12px 테마를 추가해 여섯 유형 × 기본 17/14/22의 인라인·모달 헤더가 기대값으로 계산됨을 확인(수정 전 코드는 12px로 실패). 전역 규칙 활성·`showHeader=false` 숨김 확인, `tsc`·eslint·`verify-popup-parity.cjs` 통과. 로고·말줄임·본문·푸터 회귀는 기존 하네스 검사 범위. 폐쇄망 실화면은 미실행이라 미체크로 둔다.

## 61-20 팝업 UI 기본값 캡처 및 회귀 검증

**상태** · 기본값 사양 초판 작성. 2026-11-19 로컬 동일 데이터 캡처·실측 완료([결과](../reviews/TODO61-20_popup_ui_parity/README.md)). 편집기 비교·폐쇄망 배율·차이 2건 반영 여부 대기.  
**기준** · [팝업 UI 기본값 사양](61_POPUP_UI_DEFAULTS_SPEC.md)의 영역별 수치, 적용 조건 및 캡처 표를 사용한다.

### 구현 시 확인할 사항

- [ ] `PopupEditorDialog` → `InlinePopupPreview` / `PopupPreviewDialog` → `PopupPreview`와 실제 WPF `PopupWindow`에 같은 Demo 데이터를 적용한다. (2026-11-19 공통 렌더러 `PopupPreview` 기준 11세트 완료 — 등록 Dialog 경유 캡처는 남음) 기존 비교 하네스를 재사용하고, 표의 TEXT·SURVEY·QUIZ·IMAGE·VIDEO·VIDEO+QUIZ, 좁은 폭·긴 문구·헤더와 푸터 숨김·미디어 미첨부를 캡처한다.
- [x] 헤더·본문·푸터 및 유형별 구성마다 글자 크기·패밀리·굵기, CSS margin/padding 또는 WPF Margin/Padding, 너비·높이·최소 높이를 기록한다. TEXT 560×750은 창·패널·푸터·버튼 하단을 따로 측정한다. 최초 비교는 브라우저 100%·Windows 96 DPI로 하고, 폐쇄망 배율에서 추가 확인한다.
- [ ] `PopupQuestionEditor`·`PopupRichTextEditor`의 일반/서식 선택지와 제목·설명·본문을 미리보기와 비교한다. 한 줄·여러 줄, 기본 크기·명시 크기, 실제 글꼴·대체 글꼴을 확인한다. `textarea`와 `MuiInputBase`의 높이와 여백은 따로 측정한다.
- [ ] `PopupWindow.ApplyFontSizes`, `SurveyPopupView.ApplyBodyFontSize`와 웹 영역별 보정을 대조한다. 기존 저장 데이터 중 크기·글꼴 미지정, 지정값, Run 서식 값이 있는 샘플을 포함한다. 캡처는 기존 데이터 구조를 사용한다.
- [x] 푸터 15px 차이와 헤더 12px 충돌의 수정은 각각 61-18·61-19에서 추적한다. 이 항목에는 비교 캡처·실측을 연결한다. 다른 차이가 나오면 해당 요소의 선언·실측값과 적용 환경을 기록한다.

### 2026-11-19 로컬 실측 결과

- `scripts/verify-popup-parity.cjs`를 확장해 TEXT 560×750·좁은 폭 긴 문구·헤더/푸터 숨김·IMAGE·VIDEO·VIDEO+QUIZ를 추가(기존 5종 포함 11세트). WPF 캡처(`scripts/PopupParityCapture`)는 보이는 TextBlock·Run의 크기·굵기·패밀리·위치와 헤더·푸터·버튼 상자를 남기고, 같은 글자끼리 웹과 대조한다. 자동 판정 54건 통과.
- 일치: 헤더 40·제목 17/600, 주 버튼 118×34(제출 132×34)·글자 14, 버튼 아래 간격 15(TEXT 560×750 포함), TEXT 본문, 선택지. 글꼴 패밀리는 웹·WPF 모두 맑은 고딕(웹 테마 지정, WPF 시스템 기본).
- 차이: ① SURVEY·QUIZ 콘텐츠 제목 굵기 웹 800 / WPF 600. ② 설문·퀴즈 푸터 응답 진행 문구 웹 13px·왼쪽 24 / WPF 12·왼쪽 28. → 61-21에서 WPF 기준으로 반영. 기존 기록된 차이: VIDEO+QUIZ 상단 제목(웹 퀴즈 제목 1회, WPF 영상 제목).
- 캡처·표: [docs/reviews/TODO61-20_popup_ui_parity](../reviews/TODO61-20_popup_ui_parity/README.md). 미실행: 등록 편집기 비교, 브라우저 확대·Windows 배율, 폐쇄망.

### 구현 전에 결정할 사항

현재 사양은 기존 선언값·관찰 결과를 근거로 하며 새 디자인 값은 확정하지 않는다. 웹과 WPF의 실제 선택 글꼴이나 여백에 차이가 있으면 실측 결과를 바탕으로 해당 변경 범위를 검토한다.

### 완료 기준

여섯 대표 유형의 동일 데이터 캡처와 등록 편집기 증거를 Git에서 찾아볼 수 있고, 각 수치는 소스 선언·웹 Computed·WPF 실측 중 근거가 표시되어야 한다. 실화면에서 확인하지 못한 칸과 환경별 차이는 별도로 남긴다. 코드 변경이 필요한 후속 작업의 타입 검사·빌드·회귀 검증 결과는 각 수정 작업에 기록한다.

## 61-21 미리보기 레이아웃 공통화 (2026-11-19)

**상태** · 로컬 구현·검증 완료. 폐쇄망 실화면 확인 대기.
**배경** · 61-17~61-20으로 웹 미리보기와 WPF의 버튼·푸터·여백이 거의 같아져, 같은 값과 모양을 한곳에서 관리하도록 정리한다. 61-20 실측 차이 2건(설문 제목 굵기, 설문 푸터 진행 문구)은 WPF 기준으로 맞춘다.

- [x] 서식 문단 그리기 중복 제거: TEXT 본문도 `PopupRichBlocks`(`paragraph="div"`)를 쓴다. 문항·선택지는 기존 `span`.
- [x] 레이아웃 수치·색 상수: `popupLayout.ts`의 `POPUP_LAYOUT`(창 여백 24·헤더 40·본문 28/24·푸터 64·푸터 여백 28/15·묶음 간격 16·버튼 간격 10·버튼 34/118/132/22/9), `POPUP_COLORS`. `imagePreviewLayout.ts`·`popupPreviewDialogLayout.ts`·`AspectVideoArea.tsx`·`PopupPreview.tsx`가 이 값을 쓴다.
- [x] 푸터 공통화: `PopupFooter.tsx`의 `PopupFooter`(나중에 보기 → 안내·체크박스 → 오른쪽 버튼, WPF `FooterArea` 배치)와 `PopupFooterButton kind="primary|secondary|submit"`. 일반·설문 푸터 두 분기를 하나의 틀로 합쳤다. 푸터 글자 크기는 한 번 계산해 버튼·체크박스가 이어받는다.
- [x] 61-20 차이 반영: 설문·퀴즈 콘텐츠 제목 굵기 800 → 600, 설문 푸터 좌우 여백 24 → 28, 응답 진행 문구 13 → 12(WPF `FooterResponseProgressText`, 푸터 글자 크기 미적용). 콘텐츠 제목은 유형별 표(`CONTENT_TITLE_SX`)로 정리.
- [x] 체크박스 위치: MUI `FormControlLabel` 기본 여백(왼쪽 -11·오른쪽 16)을 푸터 안에서 0으로 두어 '다시 보지 않기' 글자 위치가 WPF와 같다(좁은 폭 세트 202.9 = 202.9).
- [x] WPF 푸터 버튼 스타일: `PopupStyles.xaml`에 `FooterActionButtonStyle`·`FooterSecondaryButtonStyle`(높이 34·여백 22,0), 설문 디자인 V1·V2에 `SurveyFooterSubmitButtonStyle`(높이 34·여백 24,0)을 두고 버튼별 `Height`·`Padding` 직접 지정을 없앴다. 결과 안내창 `ActionButtonStyle`(44)은 그대로.
- [ ] 폐쇄망 실화면(전역 CSS·배율)에서 푸터·제목 확인.

검증 · 웹 `tsc`·변경 파일 eslint 오류 0. 하네스 preview-61 234, completion-ux-43 82, common-sample-69 63, image-preview 54, survey-rich-text-55 74, rich-text-49 94, guide-render 31, guide-registry 313, transform-64 78, quiz-option-byte-73 44, rgstpop-quiz-rule 25, template-picker 7, pick-fields 34건 통과. `verify-popup-parity.cjs` 54건 통과, 글자 대조 차이 8건 → 1건(기존 기록된 VIDEO+QUIZ 상단 제목). WPF 빌드 경고·오류 0, BehaviorTests 1,740·RichTextTests 116·RecoveryTests 255·ApiDemoTests 150 통과, PopupWindowTests는 `CheckCloseButtonAfterDisplayChange`를 뺀 602건 통과(이 검사는 변경 전 코드에서도 현재 주 모니터 작업 영역 2561×1393에서 같은 위치로 실패하는 환경 문제).

## 61-22 팝업 레이아웃 가이드 (2026-11-19)

**상태** · 로컬 작성 완료. 폐쇄망 배율·전역 CSS 반영 캡처는 대기.
**결과** · [팝업 레이아웃 가이드](61_POPUP_LAYOUT_GUIDE.md)

- [x] `scripts/verify-popup-parity.cjs` 6단계: 웹 흰 판 캡처 위에 헤더·본문 여백·푸터·버튼 영역과 글자 번호를 표시한 `<ID>.guide.png`와 유형별 번호표(`guide-figures.md`, 웹·WPF 실측)를 생성한다.
- [x] 7세트(TEXT 560×750, TEXT 좁은 폭·긴 문구, SURVEY, QUIZ OX, IMAGE, VIDEO, VIDEO+QUIZ) 가이드 그림과 웹·WPF 나란히 캡처를 `docs/design/61_popup_layout_guide/`에 반입.
- [x] 공통 창 구조 표(값 · 웹 상수 `POPUP_LAYOUT`·`PopupFooterButton` · WPF 선언·스타일), 푸터 배치 규칙, 알려진 차이, 레이아웃 변경 절차를 정리했다.
- [x] (2026-11-23) 최소·최대 표시: 가이드 그림 아래에 유형별 창·콘텐츠 최소·최대 칸을 추가하고, 설문·퀴즈 콘텐츠 너비(최대 760)와 영상 높이(VIDEO+QUIZ 최소 180·최대 70%, 단독 웹 최소 170) 실측 상자를 그린다. 문서 유형별 절에도 같은 목록을 넣었다. 관리자 웹 가이드 「사용 순서」 탭에 「팝업 크기 최소·최대」 표(창 모드 5행·유형 6행·미리보기 2행, `guideData.LAYOUT_LIMITS`, 300·푸터·버튼 값은 실제 상수 참조)를 추가했다.
- [ ] 폐쇄망 배율·전역 CSS 환경 캡처 추가.

검증 · `verify-popup-parity.cjs` 54건 통과, 가이드 그림 7장 육안 확인(TEXT·좁은 폭·SURVEY·VIDEO+QUIZ).

## 61-23 실제 크기 미리보기 작업 영역 차이 재현 및 유형별 회귀 검증

### 확인된 현상과 기준

2026-11-24(KST) 관리자 실측. IMAGE 요청 크기 730×900, 관리자 「실제 크기로 보기」, 브라우저 F11 전후에 모달의 `getBoundingClientRect()`를 각각 다시 측정했다. 비교한 Git 기준은 `main` `30e2b57`이다.

| 브라우저 상태 | 브라우저 내부 높이 | 웹 모달 실측 |
|---|---:|---:|
| F11 전체화면 | 1080px | 730×900px |
| 일반 모드 | 945px | 730×851px |

- 웹 일반 IMAGE 분기에서 `945 × 0.90`을 반올림한 851px가 일반 모드 실측과 일치한다. 브라우저 상태에 따라 창 높이가 49px 바뀌었다. F11에서 실팝업과 더 비슷하게 보였으나 이 관찰에 대응하는 WPF 외곽·본문 실측, 사용 모니터 작업 영역, IMAGE 세부 모드는 추가 확인한다.
- 확정 기준은 [POL-04](../policies/POL-04.md), [POL-08](../policies/POL-08.md), [WPF 인터페이스](../interfaces/WPF/POPUP_INTERFACE_SPEC.md)다. ADAPTIVE의 width/height는 창 크기, FIT_TO_IMAGE의 width/height는 이미지 콘텐츠 영역이다. WPF 일반 IMAGE는 모니터 작업 영역의 90% 상한을 사용한다. 브라우저 F11과 팝업의 FULLSCREEN 설정을 각각 검증한다.
- 현행 웹에서 `PopupPreviewDialog.tsx`의 `readViewport()`는 `innerWidth/innerHeight`를 사용한다. `previewDialogSize()`는 일반 IMAGE에 90%, IMAGE 권장 크기 전달 경로와 일반 비IMAGE에 별도의 96% 제한을 적용하며, 모달 Paper에도 `96vw/96vh` 제한이 있다. WPF 비IMAGE의 창 모드별 화면 제한은 [레이아웃 가이드](61_POPUP_LAYOUT_GUIDE.md)와 `ApplyWindowSize()`를 대조한다.

### 표시 요구사항

- 배경 오버레이는 기존 브라우저 뷰포트에 고정한다. Windows 작업 영역은 팝업 외곽의 목표 크기 계산에만 사용한다. 오버레이와 바깥 레이아웃에는 페이지·모달 래퍼 스크롤이 생기지 않아야 한다.
- IMAGE는 정상 최대화 환경에서 Windows 작업 영역 90% 상한을 적용한 목표 크기가 브라우저에 들어가면 그대로 표시한다. 팝업 콘텐츠 자체의 기존 스크롤은 유형별로 검증한다. 브라우저에 목표 크기가 들어가지 않는 사례는 재현 후 처리 방식을 결정한다.

### 구현 시 확인할 사항

- [ ] 동일 이미지와 동일 설정으로 730×900 회귀 사례를 재현한다. F11 전후, 브라우저 창 축소, 확대율 100%와 비기본값, Windows 배율 100%와 확대 환경, 작업 영역이 다른 다중 모니터를 확인한다. `innerWidth/innerHeight`, `screen.availWidth/availHeight`, 브라우저 확대율·DPI, WPF 창 대상 모니터 작업 영역(DIP)을 기록한다. 브라우저 CSS px와 WPF DIP 및 캡처 물리 픽셀을 대응시켜 비교한다.
- [x] 관리자 웹 `PopupPreviewDialog.tsx`의 `readViewport()`·Paper 제한, `popupPreviewDialogLayout.ts`의 `previewDialogSize()`, `imagePreviewLayout.ts`의 `fitToImageLayout()`, `PopupPreview.tsx`의 권장 크기 보고·본문 렌더링, `InlinePopupPreview.tsx`의 모달 연결을 확인한다. `RgstPop`과 `IS063M02Sample`이 어떤 옵션·권장 크기를 넘기는지도 대조한다.
- [ ] WPF `Views/Windows/PopupWindow.xaml.cs`의 `ApplyWindowSize()`·`CurrentWorkArea()`와 `Views/Contents/ImagePopupView.xaml.cs`의 `UpdateLayoutForImage()`를 기준으로 같은 데이터를 비교한다. 요청 크기, 화면 보정 후 창 크기, 흰 판·헤더·푸터·본문 및 이미지 박스 크기를 순서대로 기록한다. 창 크기를 맞춘 뒤에도 차이가 남으면 리사이즈·패딩·설명 높이 등 해당 영역의 계산을 확인한다.
- [ ] 아래 유형별 검증에서 재현된 차이와 원인을 기록한 다음 수정한다. 웹 작업 영역 계산은 확인된 범위에 적용하고, WPF 동작이나 API·DB 변경은 증거상 필요할 때 영향과 하위 호환성을 먼저 확인한다. 구 응답의 IMAGE 축별 대체 읽기와 누락값 처리, 저장 데이터 및 미리보기 입력 객체의 불변성을 검증한다.

| 대상 | 회귀 확인 항목 |
|---|---|
| IMAGE | 730×900, ADAPTIVE·FIT_TO_IMAGE, 축 생략·원본 비율 고정/해제, 설명·헤더·푸터 표시, 이미지 중심·클리핑. 모달 첫 열기·재열기·리사이즈 후 권장 크기 수렴 |
| TEXT | 긴 본문 줄바꿈·세로 스크롤, 헤더·푸터 숨김 및 고정 배치 |
| VIDEO | 종횡비, 영상 영역·제어부·푸터 접근성 |
| SURVEY·QUIZ | 긴 문항·선택지·주관식, 본문 스크롤·제출 푸터 접근성 |
| VIDEO+QUIZ | 영상·문항 배분, 시청 잠금·해제, 스크롤, 높이 600px 전후에서 크기 진동 또는 스크롤 반복 여부 |
| 공통 창 모드 | 지원되는 FIXED·RATIO·AUTO·FULLSCREEN, 최소·최대값 경계, 배치·종료·오버레이, 인라인과 실제 크기 모달 간 회귀 |

### 오류·경계 재현 항목

| 상황 | 재현과 확인 기준 |
|---|---|
| 뷰포트 이중 제한 | 브라우저 내부 높이 945px에서 IMAGE 730×900을 확인한다. Windows 작업 영역 높이가 1040인 예에서는 상한 936px도 실제 가용 높이에 들어가는 경우 확인한다. 기존 `90%` 브라우저 상한이나 `96vh`(907.2px), 가로 `96vw`, Dialog 여백이 목표 크기를 추가로 줄이는지 Computed와 외곽 실측으로 대조한다. |
| 오버레이·페이지 스크롤 | 모달 열기·닫기, 휠·키보드 탐색, 리사이즈 시 배경이 뷰포트 끝까지 유지되고 관리자 페이지 및 모달 래퍼에 가로·세로 스크롤이 생기지 않는지 확인한다. 기존 팝업 본문 스크롤과 구분한다. |
| 브라우저 가용 영역 부족 | 창 축소, 브라우저 확대 또는 도킹한 DevTools, 너비 또는 높이 한 축만 부족한 상태에서 팝업·닫기·푸터가 잘리는지 확인한다. 기존 위치·정렬과 종료 수단을 검증하고, 처리 방식 결정에 실측을 사용한다. |
| 배율·모니터 이동 | 브라우저 확대율, Windows 고DPI, 작업 표시줄 숨김, 크기·배율이 다른 모니터 이동, F11 전환 시 화면 정보가 갱신되는지 확인한다. 잘못된 모니터 값이나 가용 크기 0·누락의 대체값으로 비정상 크기가 생기지 않아야 한다. |
| 권장 크기 갱신 | IMAGE FIT_TO_IMAGE의 인라인 권장값과 실제 모달 계산 기준이 충돌하는지 확인한다. 이미지 로드 전후·교체·재열기·연속 리사이즈에서 기존 크기 잔류, 깜빡임, 크기 계산 반복을 확인한다. |

### 구현 전에 결정할 사항

| 결정 항목 | 이유와 선택지 | 추천 및 영향 |
|---|---|---|
| 미리보기 목표 크기 기준 | 브라우저 여유 공간과 WPF 모니터 작업 영역이 다르다. A. 현행 브라우저 기준을 유지하고 제한을 안내한다. B. `screen.availWidth/availHeight`를 WPF 작업 영역의 근사값으로 사용하고 브라우저 내부 크기는 모달 표시 한계로 사용한다. | B 우선 검증. IMAGE 기본 모달과 FIT_TO_IMAGE 권장 크기가 같은 기준을 쓰도록 대조한다. 화면 가용 크기를 읽을 수 없으면 현행 브라우저 가용 크기를 대체값으로 사용하는 방안을 검증한다. 멀티 모니터·DPI와 작업 표시줄 숨김 조건은 실측으로 판단한다. 다른 유형은 개별 재현 결과로 적용 범위를 확정한다. |
| 목표 크기가 브라우저 표시 영역을 넘는 경우 | 크기를 줄이면 내부 줄바꿈·이미지 배치가 바뀔 수 있다. A. 기존처럼 모달 크기를 제한한다. B. 목표 크기로 내부 레이아웃을 계산하고 전체를 균일하게 축소해 표시한다. | 먼저 A로 730×900 재현 조건을 해결할 수 있는지 확인한다. 실제로 공간이 부족한 사례에서만 재배치(A)와 균일 축소(B)의 가독성·푸터 도달성을 비교한다. 바깥 스크롤은 표시 요구사항에서 제외하며 축소 동작은 검증 후 결정한다. |

### 기준 화면 선택박스

관리자 「실제 크기로 보기」에서 현재 모니터와 해상도 프리셋을 바꿔 같은 팝업의 창 크기와 레이아웃을 비교한다.

- [x] 모달 상단 도구 영역에 `기준 화면` 선택박스를 둔다. 초기값은 `현재 모니터`이며, 프리셋 후보는 `1920×1080`과 `2560×1440`이다. 프리셋의 표시 해상도와 실제 계산에 사용하는 가상 작업 영역을 구분해 보여준다. 예를 들어 `1920×1080`에서 작업 영역 높이 1040은 작업 표시줄을 가정한 검증값이다.
- [x] `PopupPreviewDialog.tsx`의 `previewDialogSize()` 호출부와 `PopupPreview.tsx`의 `fitToImageLayout()` 경로에 모달에서 선택한 동일 작업 영역을 전달한다. 선택을 바꾸면 모달 크기와 IMAGE 권장 크기를 일관되게 다시 계산한다. RgstPop과 IS063 샘플에서 같은 UI를 사용하고, 선택은 미리보기 상태로 유지한다.
- [x] 선택값은 팝업 크기 계산에만 사용한다. 배경은 실제 브라우저 뷰포트를 덮고 페이지·모달 래퍼는 스크롤 없이 표시한다. 도구 영역을 포함한 실제 표시 공간에 목표 크기가 들어갈 때 1:1로 표시한다. 공간 부족 시 1:1 표시가 어려움을 안내하며, 검증 결과로 축소 표시 여부를 결정한다.
- [ ] 일반 모드에서 IMAGE 730×900, 현재 모니터와 프리셋 전환, `FIT_TO_IMAGE` 이미지 로드 전후, 모달 닫고 재열기, 창 크기·브라우저 확대 변경을 확인한다. 팝업 외곽 치수와 오버레이, 닫기·푸터 도달성, 바깥 스크롤 여부를 기록한다. 기존 유형별 회귀 검증에 최소 한 번의 프리셋 전환을 포함한다.

**구현 전 결정** · 프리셋의 작업 영역과 배율을 고정값으로 제공할지, 사용자가 작업 영역을 별도로 입력하게 할지 결정한다. 동일 조건을 반복 재현하기 쉬운 100% 배율 고정 프리셋부터 검증하는 안을 추천한다. 직접 입력을 허용하면 비표준 화면을 비교할 수 있고, 치수·배율 검증과 UI가 추가된다.

### 구현 기록 (2026-11-24, 웹)

결정(구현 전 결정 사항 반영)

- 목표 크기 기준은 B: 작업 영역 = 현재 모니터 `screen.availWidth/availHeight`(0·누락이면 브라우저 표시 영역, 그것도 없으면 1920×1040) 또는 기준 화면 프리셋. 브라우저 내부 크기는 표시 한계로만 쓴다.
- 브라우저 표시 영역을 넘는 경우는 A: 넘치는 축만 표시 영역까지 줄이고 도구 영역에 '1:1로 표시하지 못했습니다 (목표 W×H)'를 안내한다. 균일 축소(B)는 실측 후 재검토.
- 프리셋은 배율 100% 고정 2종: 1920×1080(작업 영역 1920×1040), 2560×1440(작업 영역 2560×1400). 작업 영역 높이는 작업 표시줄 40을 가정한 검증값. 직접 입력은 두지 않음.
- 적용 범위는 모든 유형(FULLSCREEN 제외: 기준 화면과 무관하게 브라우저 화면을 채우고 선택박스를 두지 않음).
- 정합성 보완: 비IMAGE 화면 상한을 브라우저 96%에서 WPF `ApplyWindowSize()`와 같은 작업 영역 FIXED 95%·RATIO 100%로 바꾸고, RATIO 비율을 WPF처럼 0.1~1.0으로 보정(IMAGE 포함). IMAGE는 작업 영역 90% 그대로.
- 도구 묶음(1:1 안내·기준 화면·종료 버튼)은 기존 종료 버튼처럼 화면 위에 떠 있어 팝업 표시 공간을 줄이지 않는다(위쪽 배치 팝업이면 아래로 이동). 따라서 1:1 판정은 브라우저 표시 영역 전체 기준이다.

변경

- `popupPreviewDialogLayout.ts`: `PreviewScreenKey`·`PREVIEW_SCREEN_PRESETS`·`readBrowserViewport()`·`readScreenWorkArea()`·`previewWorkArea()`·`previewDisplaySize()` 추가. `previewDialogSize()`는 작업 영역 기준 목표 크기만 계산(권장 크기 fitWindow는 그대로 사용, 표시 한계는 `previewDisplaySize()`).
- `PopupPreviewDialog.tsx`: `readViewport()` 제거, 브라우저 표시 영역·현재 모니터 작업 영역을 resize 때 갱신(같은 값이면 상태 유지). '기준 화면' 선택박스와 1:1 안내 추가. Paper `96vw/96vh` 이중 제한을 `100vw/100vh`로 변경. 인라인 권장 크기(recommendedSize)는 현재 모니터 선택일 때만 첫 표시에 사용.
- `PopupPreview.tsx`: 선택 prop `workArea` 추가. 없으면 현재 모니터 작업 영역(인라인 권장 크기도 같은 기준). 모달은 선택한 작업 영역을 넘겨 FIT_TO_IMAGE·크기 미지정 ADAPTIVE 권장 크기를 다시 계산.
- RgstPop·IS063 샘플·샘플 편집기는 같은 `PopupPreviewDialog`를 쓰므로 호출부 변경 없이 같은 UI. 선택은 모달 컴포넌트 상태로만 남고 popup·저장 데이터에 들어가지 않는다.
- 가이드 표시(`guide/guideData.ts`)와 레이아웃 가이드·UI 기본값 사양·미리보기 컴포넌트 인터페이스·WPF 대조 기록의 '브라우저 96%' 표기를 작업 영역 기준으로 갱신.

검증

- `verify-popup-preview-61.cjs` 255건 통과(기존 226 + 61-23 29건): 일반 모드(뷰포트 1920×945·작업 영역 1920×1040)와 F11(1920×1080)에서 IMAGE 730×900이 모두 1:1 730×900, 작업 영역 90% 상한 936, 배경 뷰포트 전체·페이지/모달 래퍼 스크롤 없음, 프리셋 전환(TEXT RATIO 500×450 → 960×520 → 목표 1200×700이 폭 1000으로 제한되며 1:1 아님 안내 → 현재 모니터로 복귀), 종료 버튼 도달성, FIT_TO_IMAGE 권장 크기가 프리셋·현재 작업 영역을 따르는지, FIXED 95%·설정 최대·RATIO 100%·비율 0.1 하한·IMAGE 90%, `screen.availWidth` 0일 때 대체값. 기존 기대값 3건 갱신(Paper 최대 1000×900, 작은 작업 영역 FIXED 266×247, 종료 버튼을 도구 묶음 기준으로 측정).
- `tsc --noEmit` 통과, 변경 파일 eslint 오류 없음. `verify-image-preview` 48, `verify-popup-guide-render` 33, `verify-completion-ux-43` 82, `verify-popup-transform-64` 78, `verify-survey-rich-text-55` 81, `verify-rich-text-49` 107, `verify-popup-common-sample-69` 63, `verify-popup-parity` 54건 통과.
- 하네스의 화면 조건은 CDP 에뮬레이션(배율 1)이다. 미실행: 실제 브라우저 확대율·Windows 고DPI·다중 모니터·작업 표시줄 숨김에서 `screen.avail*` 실측, 같은 데이터의 WPF 창·흰 판·이미지 박스 실측 비교(구현 시 확인 1·3번), 전 유형 실화면 회귀, `next build`, 로그인 관리자 화면, 폐쇄망.

### 후속 — 화면 상한 90% 통일 (2026-11-24, WPF·웹)

- 배경: 대조 중 WPF 화면 상한이 FIXED 95%·AUTO 90%·IMAGE 90%로 나뉘어 있고, 값이 다른 근거가 설계 11·15·23에 없음을 확인. RATIO 100%는 '작업 영역 × 비율(0.1~1.0)' 정의에서 나온 값이라 유지.
- 결정: FIXED·AUTO·IMAGE를 90%로 통일. 동작이 바뀌는 범위는 FIXED에서 작업 영역 90%를 넘는 요청뿐이고, 화면 가장자리 여유(1040 높이 기준 위아래 약 52)를 남겨 Overlay·닫기 버튼 가시성과 VM 복귀·해상도 변경 시 안전성을 높인다.
- 변경: WPF `PopupWindow.xaml.cs` `FixedSizeSafeAreaRatio`(0.95)·`ImageSafeAreaRatio`(0.90)·AUTO 리터럴 0.9를 `ScreenSafeAreaRatio = 0.90` 하나로 통합. 웹 `previewDialogSize()` FIXED 상한 90%(`PREVIEW_SCREEN_SAFE_AREA_RATIO`), RgstPop 최대 크기 입력 안내·가이드 표시 문구, 레이아웃 가이드 그림·문서, WPF 인터페이스·정책 사양 갱신.
- 검증: `PopupWindowTests` 660건(FIXED 20000×20000 → 작업 영역 90% 검사 추가), 로컬 `Popup.BehaviorTests` 1644건, `verify-popup-preview-61` 255(FIXED 기대값 950×760 → 900×720, 작은 작업 영역 266×247 → 252×234), guide-render 33, image-preview 48, popup-parity 54, `tsc --noEmit`·eslint 통과. 실화면 미실행.

### 후속 — 기준 화면 프리셋을 가상 화면으로 표시 (2026-11-24, 웹)

- 배경: 프리셋을 바꿔도 FIXED 팝업(예: 560×420)은 어느 해상도에서든 90% 상한 아래라 크기가 같고, 모달을 브라우저에 1:1로 그려 화면 대비 크기 차이가 보이지 않았다.
- 변경: 프리셋을 고르면 그 해상도의 가상 화면(작업 영역 + 작업 표시줄 높이 40, 바탕 무채색)을 그리고 팝업을 WPF와 같은 크기·9방향 위치로 놓은 뒤, 가상 화면 전체를 같은 축척(`previewVirtualScale`, 최대 1)으로 줄여 브라우저에 넣는다. 팝업 내부는 실제 크기로 배치한 뒤 화면과 함께 축소하므로 줄바꿈·이미지 배치는 그 해상도의 실제 팝업과 같다. Overlay는 가상 화면 전체를 덮고, FULLSCREEN은 작업 표시줄까지 덮는 표시 해상도 크기. 도구 묶음은 위쪽 64px 자리에 고정하고 '가상 화면 W×H · 팝업 W×H · 축척 N%'를 표시한다. 상한으로 실제로 줄어드는 경우를 보기 위해 프리셋 1366×768(작업 영역 1366×728)을 추가했다. '현재 모니터'는 기존대로 1:1(넘치는 축만 제한·안내).
- 검증: `verify-popup-preview-61` 273건(가상 화면 축척·위치, RATIO 50% 960×520·1200×700·683×364, FIXED 1300×900이 1366×768에서 1229×655로 줄고 큰 화면일수록 화면 대비 비율이 작아짐, FULLSCREEN 1920×1080, FIT_TO_IMAGE 가상 작업 영역 추종, 현재 모니터 복귀·1:1 제한 안내, 바깥 스크롤 없음, 종료 버튼 도달성)과 프리셋별 캡처 육안 확인. image-preview 48·guide-render 33·completion-ux-43 82·common-sample-69 63·parity 54, `tsc --noEmit`·eslint 통과. 로그인 관리자 실화면 미확인.

### 후속 — 축소 대신 실제 크기 + 스크롤 (2026-11-24, 웹)

- 배경: 축소 표시는 해상도별 비교는 되지만 1920 화면에서 2560 화면을 실제 크기로 볼 수 없었다. 브라우저보다 큰 화면·팝업은 스크롤을 허용하기로 결정(앞의 '바깥 스크롤 금지'·'1:1 아님 안내' 결정을 대체).
- 변경: 해상도 프리셋 화면(작업 영역 + 작업 표시줄)을 축소 없이 실제 크기로 그리고, 브라우저보다 크면 화면 영역(`preview-virtual-scroll`)에 가로·세로 스크롤. 해상도를 바꾸거나 팝업 크기가 바뀌면 처음 스크롤을 팝업 가운데로 맞춘다. 현재 모니터도 목표 크기가 브라우저보다 크면 줄이지 않고 모달 컨테이너가 스크롤(넘치는 축은 시작점 정렬로 잘림 방지). '1:1' 표기·1:1 안내 문구, '가상 화면'·축척 표시 문구, `previewDisplaySize()`·`previewVirtualScale()` 제거. Paper 최대 크기 제한 없음.
- 보완(같은 날): 2560 모니터에서 2560×1440을 골라도 가로 스크롤이 생김. 원인은 스크롤 영역 좌우 여백 16(2560 + 32)과, 도구 자리 64를 따로 잡아 생긴 세로 스크롤바 폭. 여백·도구 자리를 없애고 도구를 화면 위에 띄우며(위쪽 배치 팝업이면 아래), 화면 폭이 브라우저에 들어가면 가로 스크롤을 만들지 않는다(세로 스크롤바가 있으면 오른쪽 끝 그 폭만큼 가려짐). 2560 브라우저 F11은 스크롤 없음, 일반 모드는 세로만. 하네스 280건.
- 보완(같은 날): 해상도 화면 바깥 배경(0.92)과 회색 바탕이 관리자 화면을 가려 현재 모니터 모드와 이질감. 배경을 현재 모니터와 같은 팝업 Background Overlay(기본 0.45, 끄면 투명)로 바꾸고 해상도 화면 바탕을 투명하게 해 관리자 화면이 비치게 했다. 화면 경계는 점선 테두리(2px)와 작업 표시줄로 표시. 하네스 283건.
- 검증: `verify-popup-preview-61` 278건(해상도 화면 실제 크기·팝업 크기, 브라우저보다 큰 화면 스크롤·오른쪽 아래 끝 도달, 해상도 전환 시 팝업 가운데 스크롤, 현재 모니터 큰 팝업 세로 스크롤·잘림 없음, 관리자 페이지 자체 스크롤 없음, 문구 제거). image-preview 48·guide-render 33·completion-ux-43 82·common-sample-69 63, `tsc --noEmit`·eslint 통과. 로그인 관리자 실화면 미확인.

### 후속 — 기준 화면 해상도·배율 프리셋으로 정리 (2026-11-24, 웹)

- 결정: '현재 모니터' 항목과 1:1 표시 분기를 없애고 항상 선택한 해상도의 가상 데스크톱 위에 팝업을 그린다. 축소 표시 대신 실제 크기로 그리고 브라우저보다 크면 스크롤한다(앞의 '바깥 스크롤 금지'·'1:1 안내'·축척 표시 결정을 대체).
- 기준 화면: 해상도 13종(1280×720·1280×1024·1366×768·1440×900·1600×900·1680×1050·1920×1080·1920×1200·2560×1080·2560×1440·2560×1600·3440×1440·3840×2160) × Windows 배율(100·125·150·175%). 화면 = 해상도 ÷ 배율(DIP), 작업 영역 = 화면 높이 - 작업 표시줄 40. 작업 표시줄을 뺀 작업 영역 기준은 WPF `CurrentWorkArea()`(Screen.WorkingArea)와 같다(일반 팝업은 작업 영역, Overlay·FULLSCREEN은 화면 전체).
- 표시: 바깥 검정 30%(관리자 화면이 어둡게 비침), 작업 영역 흰색, 작업 표시줄 검정, 테두리 없음. 팝업 Overlay는 가상 데스크톱 위에서 재현. 배율을 올리면 화면 크기(물리 해상도 ÷ 내 devicePixelRatio)는 그대로이고 안쪽이 확대된다. 선택박스 문구는 해상도·배율만(작업 영역 문구 없음).
- 처음 선택은 내 모니터와 같은 해상도(screen × devicePixelRatio)·배율, 없으면 1920×1080·100%. 같은 항목에 `*` 표시.
- 도구 패널(기준 화면·배율·종료)은 흰 바탕(라벨 가시성)이고 세로·가로 스크롤바만큼 안쪽에 둔다. 해상도·팝업 크기가 바뀌면 처음 스크롤은 팝업 가운데.
- 검증: `verify-popup-preview-61` 290건(기존 Dialog 크기·위치 검사를 해상도 화면 안 팝업 기준으로 재작성, 배율 125%·`*` 표시·스크롤바 회피·흰 도구 패널·데스크톱 색 검사 추가). 로그인 관리자 실화면·폐쇄망 미확인.

### 완료 기준

- [ ] 730×900 사례와 전체 유형의 동일 데이터·동일 조건 결과가 남아 있고, 차이가 발생한 단계와 수정 근거를 확인할 수 있다. 목표 크기가 브라우저에 들어가는 조건에서는 F11 전환만으로 모달 크기가 달라지던 사례를 재검증한다.
- [ ] 확인된 차이 수정 후 해당 유형과 전체 유형을 다시 검증해 모달 열기·리사이즈·재열기, 콘텐츠 스크롤·이미지 클리핑·닫기 버튼과 푸터 도달성에 회귀가 없는지 확인한다. 배경은 브라우저 뷰포트를 덮고 바깥 스크롤이 발생하지 않아야 한다.
- [ ] `scripts/verify-popup-preview-61.cjs`, `scripts/verify-image-preview.cjs`, `scripts/verify-popup-parity.cjs`, `scripts/PopupParityCapture` 중 기존 경로를 활용한다. 정적 검토, 웹 타입 검사·빌드, 로컬 웹·Windows 실행 비교, 폐쇄망 실화면을 각각 기록하고 미실행 항목은 완료 처리하지 않는다.

## 후속 61-23 — 해상도 오인 방지·스크롤 재귀검증 (2026-11-27)

**상태: 해상도 UI 설계 사용자 승인 / 취소선·스크롤 재귀 테스트 정의 완료 / 구현·실측 대기.** 기존 61-23의 2026-11-24 가상 데스크톱 구현을 대체·폐기하지 않는다. 이번 추가 항목은 미리보기 UI 설계 및 검증만이며 저장 데이터·API 계약 변경은 없다.

### 승인된 추가 요구사항 — 해상도와 실제 화면의 차이

- 큰 모니터(예: 1920×1080)에서 더 작은 해상도(예: 1320×1080)를 선택하면 가상 데스크톱이 브라우저에서 **작거나 일부 잘린 채 정상으로 보이는 것**을 관리자가 실제 단말에서의 물리적 팝업 크기·가독성과 혼동할 수 있다. 프리셋은 대상 해상도·배율의 **논리 레이아웃 시뮬레이션**이며 대상 패널의 물리 크기나 GPU/모니터 확대 방식까지 재현하지 않는다.
- **승인안 B+A:** 관리자 「실제 크기로 보기」에 **레이아웃 확인 / 화면 비율 확인** 표시 모드를 제공하고 오인 방지 안내를 병행한다.
- **레이아웃 확인:** 기존 가상 데스크톱·팝업 1:1 렌더링 및 화면보다 클 때의 스크롤을 유지한다. 가상 화면 일부만 보인다는 사실을 명확히 표시하고, 잘린 미리보기 영역과 실제 팝업 본문 잘림·스크롤을 혼동하지 않도록 구분한다.
- **화면 비율 확인:** 선택한 가상 화면 **전체를 하나의 동일 축척**으로 브라우저에 맞춰 표현한다. 렌더된 화면 전체를 균일 축소하므로 글자 줄바꿈·본문 배치는 선택한 해상도에서 계산된 그대로이며, 가로·세로를 따로 늘려 왜곡하지 않는다. 이 모드는 원래 크기 표시가 아니라 **화면 전체에서 팝업이 차지하는 비율을 확인**하는 모드다.
- 안내: 「선택한 해상도·Windows 배율의 가상 화면입니다. 실제 모니터 크기·확대 설정에 따라 표시 크기가 다를 수 있습니다.」 등 간결하고 항상 이해 가능한 표현을 사용한다. 두 모드에서 현재 모드/해상도/배율이 분명해야 한다. '실제 크기' 용어의 유지 여부와 안내 배치는 UI 구현 시 검증한다.

### 구현 시 확인할 사항 — UI

- [x] zero-rule-web/main/src/features/PopupcommonComponent/PopupPreviewDialog.tsx에서 두 표시 모드와 안내를 제공한다. 선택 해상도/배율, 9방향 팝업 위치, Overlay, 작업 표시줄, 종료(Esc) UI를 보존한다.
- [x] popupPreviewDialogLayout.ts의 previewScreenPreset(), previewDialogSize()로 만든 **목표 작업 영역(DIP)과 팝업 레이아웃 계산을 그대로 재사용**한다. 비율 확인 모드는 레이아웃을 다시 계산하지 않고 **최종 가상 화면을 균일 transform**하여 시각적으로만 축소한다.
- [x] 화면 비율 모드는 화면 전체가 브라우저 표시 영역에 들어오게 하고 ~~가로·세로 독립 stretch를 금지한다~~ (2026-11-30 변경: 가로·세로를 각각 맞춰 브라우저를 채운다). 브라우저 리사이즈·배율 변경·프리셋 전환 시 화면 맞춤만 갱신하고 팝업 저장 객체는 불변이어야 한다.
- [ ] 레이아웃 확인 모드에서 preview-virtual-scroll의 가로/세로 스크롤과 PopupPreview의 본문 스크롤을 분리한다. 표시는 작거나 클 수 있지만 팝업 내부 줄바꿈·본문 스크롤 발생은 WPF의 동일 작업 영역 조건을 따른다.
- [ ] (2026-11-28 하네스 UX-01·02·04·05 통과, UX-03 배율×모드 조합·브라우저 줌·실화면 미실행) 시나리오 UX-01: 1920×1080 모니터에서 더 작은 1366×768 프리셋 및 1320×1080 **합성 테스트 작업 영역**(프리셋 추가 여부는 별도 결정) 비교. UX-02: 2560×1440·3840×2160처럼 브라우저보다 큰 화면. UX-03: 100/125/150/175% Windows 배율. UX-04: 화면 전체 대비 팝업 비율, 9방향 위치, FULLSCREEN, Overlay. UX-05: 두 모드 전환·재열기·모니터 변경·F11·브라우저 줌·Esc·화면 스크롤 접근성.
- [x] RgstPop/PopupEditorDialog.tsx와 샘플/공통 호출부가 같은 컴포넌트를 사용하는지 확인하고, 일반 팝업 등록의 별도 API·DB 변경 없이 반영한다.

### 재귀검증 — 실제 크기 모달 vs WPF TEXT 스크롤

- 증거 기준: 2026-11-27 제공 사진 중 **웹 「실제 크기로 보기」**와 **WPF 실제 팝업**을 비교한다. 이전 인라인 우측 미리보기 사진은 정밀 비교 기준이 아니다. 글꼴 패밀리 자체는 대체로 맞아 보이며, 기본폰트 12/16/32는 **글꼴 미지정** 케이스다.
- [ ] SCR-01: 동일 TEXT JSON·창 크기·상단 scroll=0으로 시작 위치, Header/Footer 고정, 스크롤 발생 여부 확인.
- [ ] SCR-02: 본문 scroll 50%/100%에서 마지막 줄·버튼 접근성·클리핑 및 잘림을 확인.
- [ ] SCR-03: 웹 본문 scrollHeight/clientHeight/scrollTop, WPF ScrollViewer의 ExtentHeight/ViewportHeight/VerticalOffset 및 화면 좌표를 동일 DIP/CSS px 기준으로 기록. 외곽 가상 화면 스크롤과 본문 스크롤은 별도 필드로 보관.
- [ ] SCR-04: 브라우저 기본 스크롤바와 WPF 기본 ScrollViewer의 트랙·Thumb·화살표·폭·위치·휠/드래그를 확인. **2026-12-04 변경: 폐쇄망 웹 스크롤바 디자인을 기준으로 WPF와 웹 미리보기의 외형 통일을 필수 완료 조건으로 한다.** 아래 후속 요건을 적용하며, 플랫폼 기본 외형 차이 허용 결정은 대체한다.
- [ ] SCR-05: 가상 화면과 팝업 본문 양쪽에 스크롤이 있는 경우 휠·키보드·포커스·Esc·종료·푸터 접근성 확인.
- [ ] SCR-06: 1366×768 / 1920×1080, Windows 배율 100/125/150/175%, 장문 및 큰 글자 32, 경계 높이에서 스크롤 출현/소멸·줄바꿈·선 위치·본문 높이 회귀.
- [ ] ALL-01: TEXT 수정 후 IMAGE·VIDEO·SURVEY·QUIZ·VIDEO+QUIZ 대표 1건씩을 같은 환경에서 확인. ALL-02: 모달 재열기, WPF 재기동, 브라우저 확대·작업 표시줄·다중 모니터 조건 재현.

### 구현 전에 결정할 사항

| 항목 | 필요한 이유·선택지 | 추천 및 영향 |
|---|---|---|
| 표시 모드 전환 UI | A. 토글/Segmented B. 별도 Dialog | **A 추천.** 한 모달에서 비교하고 프리셋 상태 유지; 구체적 위치/용어는 화면 테스트로 확정 |
| 비표준 1320×1080 지원 | A. 합성 하네스 케이스만 B. 사용자 지정 해상도 입력 추가 | **A 추천.** 기존 13종 프리셋 유지, UI 복잡도 증가 없이 위험 상황 회귀 검증 |
| 스크롤 외형 통일 | 기존 A. WPF 기준 B. 플랫폼 고유 외형 유지 | **2026-12-04 확정: 폐쇄망 WEB 기준으로 WPF를 맞춤(필수).** 상세 템플릿·미측정 상태값은 아래 후속에서 결정. |

### 반복 수행 절차 및 완료 기준

1. **입력 고정:** 같은 content.textBlocks, popup 설정, 폰트 누락 여부, 해상도·DPI·브라우저 줌, 스크롤 시작/중간/끝. 서버 왕복을 테스트하면 전달 JSON 변형도 별도 확인.
2. **측정/캡처:** 웹 PopupPreviewDialog·PopupRichBlocks/PopupPreview와 WPF TextPopupView.xaml·PopupRichText.CreateRun/ScrollViewer에서 렌더 캡처 및 서식/위치/스크롤 수치 수집. scripts/verify-popup-preview-61.cjs, scripts/verify-rich-text-49.cjs, scripts/PopupParityCapture, scripts/RichTextTests 우선 확장.
3. **원인 분리:** 전달값 → CSS/Run 서식 → 폰트 메트릭·줄 높이 → 스크롤 표시 영역/Thumb → 화면 모드 스케일을 단계별 비교.
4. **최소 수정 후 재실행:** 한 원인만 수정하고 해당 STR/SCR/UX 케이스 및 기존 전체 유형 하네스를 다시 실행한다. 수정 전 실패/수정 후 통과 증거와 잔여 차이를 기록해, 미해결 시 동일 절차를 반복한다.
5. **완료:** UX-01~05·SCR-01~06·STR-01~06·ALL-01~02 검사, 동일 데이터 화면 비교와 실제 사용자의 작은 화면 오인 방지 안내가 모두 확인된 상태. 색·장식 픽셀 완전 동일을 성공 기준으로 자동 설정하지 않고 위치/가독성 허용 오차는 측정 후 확정한다.

**2026-11-28 구현 기록(UX 표시 모드):**
- 결정: 표시 모드 전환은 추천안 A(한 모달 안 토글), 1320×1080은 추천안 A(합성 하네스 케이스만, 프리셋 13종 유지)로 진행. 스크롤 외형 통일은 실측 전이라 보류.
- 구현: `PopupPreviewDialog.tsx`에 `ToggleButtonGroup`(레이아웃 확인 기본 / 화면 비율 확인)과 안내 문구(`preview-display-notice`: 모드·해상도·배율 + 물리 크기 오인 방지 문구, 레이아웃 확인에서 잘림 시 "가상 화면 일부만 보임·본문 스크롤과 별개") 추가. 화면 비율 확인은 `previewFitScale(1:1 화면, 브라우저, 여백 16)` = `min(1, 가로비, 세로비)` 한 축척을 기존 `visualScale`에 곱해 transform만 바꾼다(DIP 레이아웃·`previewDialogSize` 재계산 없음, 확대 없음, 바깥 스크롤 없음). 닫으면 모드는 기본으로, 해상도·배율 선택은 유지. 호출부(RgstPop·IS063 샘플·가이드)는 같은 컴포넌트라 변경 없음.
- 함께 수정: 가운데 스크롤·스크롤바 폭 측정을 rAF `useEffect`에서 콜백 ref + `useLayoutEffect`로 변경. rAF는 보이지 않는 탭에서 돌지 않고, 처음 열 때 Dialog Portal이 붙기 전에 지나가 해상도가 그대로면 다시 재지 않았다(도구 패널이 스크롤바와 겹치던 경로).
- 하네스: `verify-popup-preview-61.cjs` 327 → 343건. UX-01(작은 화면·합성 1320×1080 축척), UX-02(2560·3840 전체 표시·스크롤 없음), UX-04(화면·팝업 동일 축척), UX-05(모드 전환 시 레이아웃 불변·1:1 복귀·재열기 기본 모드) 추가. Edge 158 headless 환경 대응: 화면(screen)보다 큰 뷰포트 에뮬레이션 시 페이지가 hidden이 되어 프레임·resize·스크린샷이 멈추므로 화면을 최소 뷰포트 크기로 주고 hidden이면 `Page.bringToFront`, 남은 프로필 삭제, 페이지·번들 외 경로 404, CDP 호출 30초 제한.
- 검증: `tsc --noEmit` 통과, eslint 오류 0. preview-61 343(3회 연속)·image-preview 49·popup-parity 149·guide-registry 649·guide-render 34·common-sample-69 81 통과. UX-03(배율 4종 × 두 모드)은 기존 배율 검사 범위만, 브라우저 줌 혼합(devicePixelRatio)·Windows 고DPI·로컬 실화면·폐쇄망 확인은 미실행.

**2026-11-30 변경 기록(화면 비율 확인 확대 허용):**
- 이유: 2560×1440 모니터에서 1920×1080을 고르면 화면 비율 확인 모드가 확대 없이 1:1(브라우저의 약 75%)로 보여, 실제 1920×1080 모니터에서 팝업이 화면을 차지하는 비율을 그대로 보기 어려웠다. 브라우저 안에 작업 영역을 실제 크기로 그리는 것은 레이아웃 확인 모드의 역할로 정리.
- 변경: `previewFitScale(1:1 화면, 브라우저)` = `min(가로비, 세로비)`(상한 1·여백 16 제거, `PREVIEW_FIT_INSET` 삭제). 브라우저보다 작은 화면은 확대, 큰 화면은 축소해 브라우저를 채운다. 안내 문구는 축척에 따라 "균일 확대 / 균일 축소". 기존 승인안의 "확대 없음"(UX-01 물리 크기 오인 방지 근거)을 이 결정으로 대체하며, 실제 크기는 레이아웃 확인 모드가 담당한다.
- 하네스: UX-01을 '작은 화면 확대해 채움(1366×768 → 141%)'·'같은 크기 1:1'·합성 축척(1320×900 → 1080/900 확대)으로 교체, UX-02는 여백 없이 한 축이 브라우저와 같은지 확인. preview-61 344 통과.
- 후속(같은 날): 가로·세로 중 작은 비율 하나로 맞추면 브라우저 비율이 화면과 다를 때 한쪽에 빈 영역이 남아 가로까지 채워지지 않았다. `previewFitScale`이 `{ x: 브라우저 폭/화면 폭, y: 브라우저 높이/화면 높이 }`를 돌려주고 transform을 `scale(x, y)`로 바꿔 가로·세로를 각각 채운다. 이 결정으로 61-23 UI 항목의 '가로·세로 독립 stretch 금지'를 대체한다(브라우저 비율이 다르면 그만큼 늘어나 보이며, F11 전체 화면이면 모니터 비율과 같아 왜곡 없음). 안내 문구는 '가로 N% · 세로 N%'. 하네스 UX-02는 화면이 브라우저 1000×900과 같은지, UX-04는 팝업이 화면과 같은 축별 배율인지 확인. preview-61 344 통과.

**2026-11-30 변경 기록(브라우저 전체 화면):**
- 이유: 브라우저 표시 영역 기준이라 주소창·탭·작업 표시줄만큼 화면이 줄어, 모니터 전체로 보려면 F11을 따로 눌러야 했다.
- 변경: `PopupPreviewDialog`가 열릴 때 Fullscreen API로 브라우저 전체 화면을 요청(버튼 클릭 직후라 사용자 동작으로 인정), 닫을 때 이 모달이 켠 전체 화면만 해제, 사용자가 Esc·F11로 전체 화면을 끄면 미리보기도 닫음(Esc 한 번으로 종료). 거부되면 도구 패널 '전체 화면' 버튼으로 재요청. 안내 문구의 F11 안내 삭제.
- 하네스: 전체 화면 대체(요청·해제 횟수·상태, 거부 재현)로 FS 검사 6건 — 열 때 1회 요청, 닫을 때 해제, 전체 화면 해제 시 미리보기 닫힘, 거부 시 버튼 표시, 버튼 재요청, 버튼 후 닫기 해제. preview-61 353 통과. 실제 브라우저 전체 화면 전환·폐쇄망(iframe 여부) 미확인.

**2026-11-30 변경 기록(기본 모드 화면 비율 확인):**
- 변경: `DEFAULT_PREVIEW_DISPLAY_MODE`를 `fit`으로, 토글 순서를 화면 비율 확인 → 레이아웃 확인으로(`PREVIEW_DISPLAY_MODE_LABEL` 키 순서). 닫으면 화면 비율 확인으로 복귀. 2026-11-28 결정(레이아웃 확인 기본)을 대체한다.
- 하네스: 열 때 기본 모드·토글 순서 검사 추가, 1:1을 재는 기존 검사는 열고 나서 레이아웃 확인으로 전환해 실행, 재열기는 화면 비율 확인으로 시작하는지 확인.

**2026-11-30 측정·수정 기록(TEXT 본문 줄 높이):**
- 측정: `scripts/measure-text-wrap-61.cjs`(+`PopupParityCapture --lines`)로 일반·서식 본문, 서식 글꼴 6종·크기 4종, 설문을 창 너비 360~1000 × Windows 배율 100~175%에서 웹·WPF 줄 단위 비교. 배율별 결과 동일(차이는 해상도·배율과 무관). 줄바꿈 위치 42문단 중 41 일치(Noto Sans KR 한 글자 차이), 설문 일치. 큰 차이는 TEXT 본문 줄 간격(WPF 24 / 웹 22.5)과 큰 글자 구간(20px 26.6/30, 32px 42.6/48).
- 수정(웹): `textBodyLineHeight` = round(크기 × 1.6)를 TEXT 본문 상자·서식 문단에 px로, 크기 지정 구간은 `line-height: normal`(WPF `MaxHeight`). 문단 높이 차 2px 초과 72 → 16건. 남은 차이(20px 줄당 +1.4, 32px +0.5, Noto +1)는 작아 미수정.
- 결과: `docs/reviews/TODO61-23_text_wrap_measure/`. 하네스 preview-61에 줄 높이 검사 4건(기본·본문 20, 폐쇄망 body1 규칙 포함). 폐쇄망 글꼴(Youandi) 측정은 미실행.

**2026-11-30 Demo 비교 샘플:**
- WPF 로컬 Demo 선택 목록에 TEXT 글자 배치 비교 샘플 5종 추가(측정과 같은 문장): 긴 일반 본문(560×520, 줄 간격), 본문 크기 18(640×560, 줄 높이 29), 서식 글꼴 6종(720×640), 서식 크기 12~32·정렬·장식·빈 문단(720×820), 좁은 창(360×520). 같은 값을 관리자 「실제 크기로 보기」에 넣어 나란히 비교한다.
- 시나리오 전용 판정을 `DemoPopupDataService.ScenarioFilters`·`MatchesFilter`로 모아 게이트웨이·테스트 중복 제거. PopupWindowTests `CheckTextLayoutDemos61_23`(6건).

**2026-11-27 검증 기록:** Git main 88e2f11의 UI·스크롤·서식 코드 정적 대조 및 제공 사진 관찰만 수행. 해상도 표시 모드 구현, 신규 회귀 테스트 코드, 웹 빌드·WPF 실행·폐쇄망 실측은 미실행. Astra 도구는 현재 환경에서 사용할 수 없어 표시 모드와 브라우저 줌 혼합(devicePixelRatio) 및 Windows 고DPI 정합성은 구현 전 별도 재검토 필요.

### 2026-12-04 후속 — 폐쇄망 웹 기준 팝업 스크롤바 공통화 (구현 대기)

**확정 요구사항:** 스크롤바 디자인 일치는 필수이며 플랫폼 기본 외형 차이 허용(기존 SCR-04 및 2026-11-28 보류 결정)을 대체한다. 폐쇄망 WEB의 실제 적용 스타일을 기준으로 WPF Agent를 맞춘다. 인라인 미리보기는 부모 영역 크기가 달라 보이는 줄 수·Thumb 길이가 실제 팝업과 다를 수 있으므로, 정밀 비교는 동일 JSON·창 크기·해상도·배율의 '실제 크기로 보기 → 레이아웃 확인'과 WPF를 사용한다. 스크롤 외형과 본문 영역·줄 높이 정합성은 별도 측정한다.

**폐쇄망 관찰 근거(2026-12-04):** 제공된 DevTools Elements/Styles 캡처에서 TEXT 미리보기의 스크롤 컨테이너(MuiBox)에 적용되는 pseudo-element 규칙과 폐쇄망 `main/styles/globalStyle.ts` 79~80행 소스 캡처가 일치한다. CKEditor CSS 변수는 상속된 값이며 해당 미리보기 스크롤바의 적용 규칙은 전역 CSS이다. 제공 사진의 경로/행 번호는 폐쇄망 기준으로 Git 경로와 동일하다고 가정하지 않는다. 사진에서 확인된 원문:

```css
::-webkit-scrollbar { width: 15px; }
::-webkit-scrollbar-thumb {
  background-color: #c4c4c4;
  border: 4px solid transparent;
  border-radius: 8px;
  background-clip: padding-box;
}
```

| 항목 | 기준 |
|---|---|
| 세로 스크롤바 전체 폭 | 15 CSS px / WPF 15 DIP |
| Thumb 표시 색상 | #C4C4C4 |
| Thumb 투명 테두리 | 사방 4 CSS px / DIP (클릭·드래그 영역은 15 폭 유지) |
| Thumb 실제 채색 폭 | 15 - 4 × 2 = 7 (CSS 기하 기준; WPF 실측) |
| 모서리 | CSS 외곽 radius 8, padding-box clip; 실제 채색 모서리는 안쪽 반경/폭으로 보정하고 캡처로 비교 |
| 상하 화살표 | 제공 웹 화면에서 보이지 않음; WPF 화살표 없이 재현 |
| Track·hover·active·최소 Thumb 길이 | 별도 선언은 제공 범위에서 확인되지 않음; 실제 브라우저 계산/동작 실측 후 확정 |
| 표시·동작 | 기존 유형별 Auto/Hidden/Disabled 등 정책 유지. Thumb 길이/위치는 실제 viewport·extent·offset 비율에 따라 계산. 가로 스크롤 높이는 제공 CSS에 없음 |

**현재 구현 대조(Git main c8a38a5):**
- WEB `zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview.tsx` 666~690행: TEXT 포함 본문 스크롤 Box에 padding 28/24와 overflowY:auto를 함께 적용(IMAGE는 hidden). SURVEY·QUIZ에만 thin, 8px, surveyColors 스크롤바 재정의가 있어 폐쇄망 공통 스타일과 충돌 가능. IMAGE 설명의 별도 overflowY:auto(234~244행), `SurveyPreview.tsx` 주관식 및 중첩 스크롤, `InlinePopupPreview.tsx` 50~52행과 `PopupPreviewDialog.tsx` 255~258행 공통 렌더러 호출을 확인.
- WPF `popup-frameWork/Popup/Views/Windows/PopupWindow.xaml` 208~216행: PopupContent 외부 Margin=28,24,28,24. `Views/Contents/TextPopupView.xaml` 72~93행: 안쪽 ScrollViewer(Auto/Disabled), RichTextPanel/PlainTextBlock 하단 Margin 16. WEB은 padding이 스크롤 컨테이너 내부여서 트랙 위치·길이/스크롤 범위가 다를 수 있고 단독 서식 본문에 동일한 16 여백이 명시되지 않는다. 이를 외형 변경과 분리해 SCR-03으로 측정한다.
- 11-30 기존 줄 높이 보정(`popupCommon.ts:textBodyLineHeight`, `PopupPreview.tsx` 296/338/706행, `PopupRichBlocks.tsx` 56/64행, `TextPopupView.ApplyBodyFontSize`, `PopupRichText.CreateParagraphs`)은 유지한다. Youandi 폐쇄망 실측은 미완료. 12-04 제공 화면에서 글꼴 이슈 해소는 실환경 관찰이며, 전체 글꼴 회귀 완료를 뜻하지 않는다.

#### 구현 시 확인할 사항
- [ ] WEB: 공통 팝업 전용 스크롤 스타일 정의(`popupLayout.ts` 또는 같은 폴더의 전용 스타일 모듈 검토). 폐쇄망 15px/4px/#C4C4C4/8px/clip 규칙을 로컬에서 동일하게 재현하고 실제 적용 우선순위를 확인한다. `PopupPreview.tsx`, `SurveyPreview.tsx` 등 기존 8px/색/hover 재정의를 대조해 팝업 내부만 통합한다. 전역 globalStyle.ts·관리자 페이지·CKEditor·가상 데스크톱 외부 스크롤을 변경하지 않는다. 인라인/모달이 같은 공통 스타일을 사용한다.
- [ ] WPF: `Views/Windows/PopupStyles.xaml`의 팝업 범위 공통 ScrollBar 스타일/ControlTemplate 검토. 세로 Track/Thumb, PART_Track·방향·Minimum/Maximum/Value/ViewportSize, 드래그/페이지 이동 명령 및 투명 클릭 영역 보존; 상하 화살표만 제거. ScrollViewer 전체 기능을 새로 구현하지 않는다. 리소스 적용 범위와 SurveyStyles.V1/V2.xaml의 SurveyScrollViewerStyle, 템플릿 내부 ScrollBar 우선순위를 대조한다. 실제 채색 폭 7 DIP와 radius를 캡처로 맞추고 고DPI·최소 Thumb·포커스·고대비/가독성 확인.
- [ ] 적용 범위는 팝업 내부 TEXT 본문, IMAGE 설명, VIDEO 설명/본문(실제 스크롤이 있는 경우), SURVEY·QUIZ 문항, VIDEO+QUIZ 부모 문항 스크롤, 주관식 입력 내부 스크롤. `TextPopupView.xaml`, `ImagePopupView.xaml`, `VideoPopupView.xaml(.cs)`, `SurveyPopupView.xaml(.cs)`, `VideoQuizPopupView.cs` 및 SurveyStyles의 실제 스크롤 경로를 확인하고 스크롤이 없는 영역에 새로 만들지 않는다. `SurveyPopupView.UseParentScrolling`의 이중 스크롤 방지, 이미지 클리핑, 영상 크기/재생, 주관식 최소·최대 높이 및 키보드 접근성을 보존한다. WPF 관리/Demo 목록 등 팝업 밖 UI는 변경 제외.
- [ ] SCR-01~06: 동일 TEXT JSON(12/16/28/32 및 YouandiNewKr/YouandiModern/Noto Sans/Noto Serif, 기본 글꼴, 빈 문단·장문·혼합 서식), 같은 옵션(showLater/헤더/푸터 포함)·창 크기·DPI에서 비교. WEB scrollHeight/clientHeight/scrollTop, WPF ExtentHeight/ViewportHeight/VerticalOffset, 스크롤바 시작/끝 좌표·폭·Thumb 폭/높이·색을 기록. 인라인은 외형·동작 확인, 레이아웃 확인 모드는 WPF와 치수 비교. 0/50/100% 위치에서 마지막 줄/푸터 접근 및 줄바꿈·여백/스크롤 범위 확인. 스크롤이 없을 때 빈 공간 발생 여부와 임계 높이/내용 변경/리사이즈를 검사.
- [ ] 스크롤 위치/여백 구조: WEB 스크롤 Box의 내부 padding과 WPF 외부 Margin 차이, TEXT 하단 16, 하단 설명의 고정/스크롤 위치 차이를 분리 실측한다. 필요하면 최소 범위에서 수정하되 WPF의 기존 창 크기/본문 줄 높이/글꼴을 임의 변경하지 않는다. 스크롤바 외형이 동일해도 본문 잘림 또는 이동 범위 불일치가 남으면 SCR 미완료 유지.
- [ ] 검증: `scripts/verify-popup-preview-61.cjs`, `scripts/verify-popup-parity.cjs`, `scripts/measure-text-wrap-61.cjs`, `scripts/PopupParityCapture`, WPF PopupWindowTests 등 실제 검사 경로를 확장한다. 변경 전후 캡처·실측, 전 유형 장문/짧은 본문·중첩 스크롤, 100/125/150/175% 배율·브라우저 확대, 휠/Thumb 드래그/트랙 클릭/Tab/방향키/PageUp/PageDown/자동 표시, 입력·영상·제출·닫기 회귀. 웹 tsc/eslint 및 빌드, WPF Debug/Release·관련 테스트, 로컬 실화면과 폐쇄망 실제 반입본 확인을 분리 기록한다. 구현 후 WPF ALL/AGENT 사양과 WEB 미리보기 인터페이스·레이아웃 가이드의 실제 반영 내용을 갱신한다.
- [ ] 완료 기준: 공통 팝업 내부 스크롤바 디자인은 WEB 기준 치수·색·모서리·화살표 없음과 일치하고 스크롤 기능 유지, 동일 레이아웃에서 본문/스크롤 차이를 측정·해결 또는 별도 승인된 허용 오차로 기록한다. 플랫폼 기본 외형 차이를 이유로 완료 처리하지 않는다. 기존 DB·API·저장 JSON 변경 없음, 구버전과 데이터 호환 유지. 구현/실환경 검증 전 완료 표시 금지.

#### 구현 전에 결정할 사항(미확정)
| 결정 항목 | 이유 및 선택지 | 추천안·영향 |
|---|---|---|
| Track/hover/active·최소 Thumb 길이 | 사진에는 별도 선언 없음. A. 브라우저 실측값/동작 재현 B. 새로운 상태별 디자인 정의 | A 추천: 확인된 WEB 디자인 유지, 필요 시 추가 캡처/Computed로 확정. B는 신규 디자인 승인 필요. |
| 공통 WPF 리소스 적용 방식 | A. 팝업 범위 공통 ScrollBar 스타일/기존 ScrollViewer 기능 유지 B. 각 ScrollViewer별 템플릿 | A 추천: 중복과 회귀 범위 감소. 단 Survey V1/V2 및 TextBox 내부 템플릿 상속 확인 후 필요한 명시적 적용만 추가. |
| 스크롤 영역 위치 및 여백 | A. WEB padding을 WPF 외부 Margin 구조에 맞춤 B. WPF 스크롤 영역을 WEB 구조에 맞춤 C. 외형만 우선 통일하고 위치는 기능상 허용 | 외형은 WEB 기준 확정. A/B/C는 동일 치수 실측 후 결정; A는 WEB 본문/설명 레이아웃, B는 WPF 기존 표시와 창 크기, C는 위치/Thumb 길이 차이 잔존 영향. |
| 수치 허용 오차·특수 접근성 모드 | A. 96 DPI 논리 치수 일치, 픽셀 반올림 및 고대비 예외는 실측 후 승인 B. 물리 픽셀 완전 일치 | A 추천: DPI·브라우저 안티앨리어싱 차이를 기능/디자인 실패와 분리. 디자인 불일치 자체는 필수 해결 유지. |
| 가로 스크롤 스타일 | 원문은 width만 지정. A. 기존 가로 스크롤 정책 유지 B. 높이까지 신규 공통화 | A 추천: 이번 세로 디자인 범위 밖 변경 방지. B는 적용 범위와 수치 별도 승인. |

#### 2026-12-04 결정·구현 결과
- 결정: Track/hover/active·최소 Thumb = 브라우저 실측 재현(A), WPF 적용 = 팝업 범위 공통 ScrollBar 스타일(A), 허용 오차 = 96 DPI 논리 치수(A), 가로 스크롤 정책 유지(가로 막대도 웹과 같은 15·같은 Thumb). 스크롤 영역 위치·여백은 UI/UX 기준으로 **B(WPF를 웹 구조에 맞춤)**: 스크롤바가 본문 오른쪽 끝·머리글 바로 아래부터 붙어 잡기 쉽고, 여백이 내용과 함께 스크롤되어 글자가 머리글 아래 24 지점에서 끊겨 보이지 않는다. 같은 이유로 SURVEY/QUIZ 제목·설명과 TEXT 하단 설명도 스크롤 안으로 옮김(웹과 같음). 설문 디자인 V2 고정·V1 삭제(커밋 `dev: 56_설문디자인V1_삭제`).
- Edge 100% 실측(오버레이 스크롤바 끔): 폭·가로 높이 15, 채색 7(x 4~10)·#C4C4C4, 반원 끝, 화살표·트랙 색·hover 없음, 최소 Thumb 17(채색 9).
- 구현: WEB `popupScrollbar.ts`(팝업 루트 `& ::-webkit-scrollbar` 규칙, 설문 전용 thin·8px 삭제, 표준 scrollbar-width 미사용), 로컬 `styles/globalStyle.ts`에 확인된 전역 규칙 추가. WPF `PopupStyles.xaml` `PopupScrollBarStyle`(암시적, 팝업 리소스 범위)·`PopupScrollBar.cs`(치수·최소 Thumb 뷰포트 보정·`BleedToBody`), SurveyStyles 설문 전용 스크롤바 삭제, TEXT·SURVEY/QUIZ·VIDEO+QUIZ 스크롤 영역 확장, IMAGE 설명 여백을 스크롤 안으로.
- 검증: `verify-popup-scrollbar-61`(웹 46건, 전역 CSS 유무 동일), PopupWindowTests `CheckPopupScrollBar61_23`(WPF 21건 — 같은 관계: 폭 15·채색 7·최소 17·본문 끝·글자 시작 28/24·페이지/끌기). 남은 확인: 실화면·배율 125%+·폐쇄망 반입본, SCR-01~06 본문 치수 실측.
- 후속(2026-12-04, TEXT 본문 간격 웹 기준 통일): WPF 본문(일반·서식) 아래 Margin 16 삭제 → 본문 끝 아래는 공통 여백 24뿐(웹 같음, 기존 WPF 40). 하단 설명은 본문과 간격 16(기존 32)·안쪽 16·테두리 1(#1F000000)·모서리 4·배경 #F8F9FC로 웹 MUI outlined Paper `p:2`와 같게(기존 Padding 14·테두리 없음·#FAFAFB). 거의 꽉 찬 본문에서 WPF만 16 넘쳐 스크롤바가 생기던 경계 차이도 함께 해소. 같은 날 PPT·가이드 그림 갱신: 스크롤바 공통화로 웹 캡처가 바뀌어 「화면 기본값」 판 1~8장을 생성 스크립트로 다시 만들고(문항 너비 446 → 441), 예시판은 1~3장 그림 본문만 새 캡처로 교체(헤더 제목·치수선 유지), 레이아웃 가이드 그림 6장 교체. PPT는 웹 미리보기 캡처라 이번 WPF 간격 변경 자체로 바뀌는 그림은 없음.
- 후속(2026-12-04, 적용 범위 확대): 결정 2(팝업 범위)를 **앱 전체**로 확대. 스크롤바 리소스를 `Views/Windows/PopupScrollBarStyles.xaml`로 분리해 `App.xaml`과 `PopupStyles.xaml`이 함께 합친다 → Demo·옵션 설정·JSON 검증기·관리 화면 등 앱의 모든 창(ScrollViewer·TextBox·ListBox·ComboBox 기본 템플릿 포함) 스크롤바가 팝업과 같은 모양. App 리소스가 없는 테스트·외부 호스트에서도 팝업은 PopupStyles 병합으로 같은 모양. 검증: ApiDemoTests `CheckAppScrollBars61_23`(Demo 창·옵션 설정 창의 모든 ScrollBar가 공통 템플릿·폭 15).

**상태:** 요구사항/폐쇄망 CSS 증거 정리 완료. 2026-12-04 구현·로컬 검증 완료(위 결과), 실화면·폐쇄망 확인 대기. Astra 자문 도구 미제공으로 교차 모듈 설계 자문은 미실행; 구현 전 템플릿 리소스 범위·중첩 스크롤·레이아웃 변경 영향 별도 검토. 코드·빌드·테스트·폐쇄망 변경 및 반입은 이번 문서 작업에 포함하지 않는다.

## 61-24 우측·실제 크기 미리보기 기본 글꼴 공통화 (2026-11-30, 구현 완료 — 로컬 하네스 검증, 폐쇄망 재검증 대기)

**목적:** 폐쇄망 웹의 `YouandiModern` 전역 CSS 별칭을 팝업 미리보기 기본 글꼴로 쓰되, 등록 화면별 하드코딩을 없애고 두 미리보기에 동일하게 적용한다. 기존 Run 별도 지정 글꼴은 보존한다.

**승인된 작업 방향(이번 TODO 범위):** 기본 표시 글꼴을 `popupDefaults.ts` 한 곳의 `POPUP_DEFAULTS.font.family`로 정의하고, 공통 렌더러 `PopupPreview.tsx`가 읽는다. `InlinePopupPreview.tsx`는 크기·배치·버튼만 처리하고 등록 화면(`IS063M02` 등)에서 중복 지정하지 않는다.

**2026-11-30 구현 기록(선택지 A, 웹만):**
- `POPUP_DEFAULTS.font.family = '"YouandiModern", "Malgun Gothic", sans-serif'`. TODO 초안의 `"YouandiModern", sans-serif`에 맑은 고딕을 대체 글꼴로 추가: YouandiModern이 없는 로컬에서 `sans-serif`만 두면 Chrome이 Arial 등으로 그려 WPF(한글 대체 글꼴 맑은 고딕)와 글자 폭이 달라져 popup-parity(버튼 폭 118 vs 120.9)·strike-62가 실패했다. 폐쇄망은 별칭이 있어 영향 없음. 공통코드 0101·`applyPopupDefaultCodes`·저장 데이터와 무관.
- `PopupPreview.tsx` 팝업 창 `<Paper>`: `fontFamily: POPUP_DEFAULTS.font.family`와 `'&& .MuiTypography-root, && .MuiButton-root, && .MuiFormControlLabel-label, && .MuiInputBase-root': { fontFamily: 'inherit' }`(0,3,0 — 테마 `typography.fontFamily`·폐쇄망 `&.MuiTypography-body1`(0,2,0)보다 우선). **글꼴 속성만** 상속시키고 굵기·크기·줄 높이는 건드리지 않는다. 서식 Run은 MUI 요소가 아닌 `span`이라 선택자 대상이 아니므로 `richFontCss(run.font)`가 그대로 우선한다(아래 '금지/예외'의 `& .MuiTypography-root` 일괄 덮어쓰기와 달리 글꼴 하나만, Run 제외 — 하네스로 확인).
- VIDEO 설명·`SurveyPreview` 선택지의 `fontFamily: (theme) => theme.typography.fontFamily` 삭제(창 글꼴 상속). VIDEO 설명 `fontWeight: 400`은 유지. 전역 `createTheme`·`theme/typography.ts`·`globalStyle.ts`, `InlinePopupPreview.tsx`, 등록 화면은 수정하지 않음.
- 검증: `verify-popup-preview-61` 486건(신규 13건 — TEXT/IMAGE/VIDEO/SURVEY/QUIZ/VIDEO+QUIZ × body1 규칙 꺼짐·켜짐, 인라인·모달 창 안 글자가 모두 기본 글꼴이고 모달 도구 줄 등 창 바깥은 하네스 테마 글꼴 유지 / 서식 Run 미지정 → 기본 글꼴, 바탕 지정 → 바탕, 굵게 700 유지), `verify-rich-text-49` 116(미지정 Run 기대값을 기본 글꼴로 갱신), popup-parity 149, strike-62 343, survey-rich-text-55 81, image-preview 49, common-sample-69 81, completion-ux-43 86, guide-registry 674, guide-render 34, `tsc`·eslint 통과. `measure-text-wrap-61`(배율 100%) 줄바꿈 차이 1·높이 차 2px 초과 4건으로 61-23 수정 후와 같음. `verify-closed-net-global-style`은 변경 전 코드에서도 같은 4건 실패(하네스 환경, 이번 변경과 무관).
- 후속(2026-11-30, 편집기 포함으로 범위 확대): 측정 결과 CK 에디터 편집 본문은 테마·미리보기와도 다른 CKEditor 자체 글꼴(`Helvetica, Arial, Tahoma, Verdana, sans-serif`)이라, 아래 '금지/예외'의 'CKEditor 편집 글꼴 제외'를 바꿔 `PopupRichTextEditor.tsx` 편집 본문(`.ck.ck-editor__editable`)에도 같은 `POPUP_DEFAULTS.font.family`를 지정. 툴바·메뉴(`ck-reset_all`)는 그대로, 서식에서 고른 글꼴은 span 인라인 style이라 우선. `verify-rich-text-49` 117(신규 1: 편집 본문 = 미리보기 기본 글꼴, 바탕 구간 유지, 툴바 미변경), survey-rich-text-55 81·strike-62 343·common-sample-69 81·transform-64 79·rgstpop-quiz-rule 52·quiz-option-byte-73 44·completion-ux-43 86·bbs-ckeditor-source 5·guide-render 34, `tsc`·eslint 통과. 등록 화면의 다른 CKEditor(`BbsCKEditor` 등 공통 팝업 편집기 밖)는 대상 아님.
- 미실행: 폐쇄망 DevTools Computed·Rendered Fonts 재검증(전역 테마 원상 복구 상태, 미리보기·편집기), 로컬 실화면, 폰트 미설치 PC 대체 확인. WPF 기본 글꼴(선택지 B)은 미승인으로 그대로.

### 폐쇄망 확인 — 전역 MUI 테마 글꼴과 미리보기 상속 충돌 (2026-11-30)

- **실환경에서 확인된 증상:** 우측 미리보기에 기본 `fontFamily`를 지정해도 일부 글자에 적용되지 않음. 폐쇄망 `main/src/theme/index.ts`의 `createTheme({ typography: { fontFamily: 'YouandiModern', ... } })` 설정을 **일시 주석 처리해 비교한 결과** 해당 글꼴 적용 문제가 해소됨(사용자 실화면 확인). 원인 분류는 **MUI 테마의 Typography 자체 글꼴 선언이 `PopupPreview`의 부모 기본 글꼴 상속보다 우선하는 충돌**. 실험용 주석 처리 상태를 운영 반영안으로 간주하지 않는다.
- **Git 코드 대조:** `PopupPreview.tsx`의 `<Paper>`는 공통 창 콘텐츠 영역이고, 하위에 MUI `Typography`가 반복된다. `SurveyPreview.tsx` 선택지와 `PopupPreview.tsx` VIDEO 설명에는 `fontFamily: (theme) => theme.typography.fontFamily` 명시가 있다. `PopupRichBlocks.tsx`는 문단에 `Typography`, 각 Run에 `richFontCss(run.font)`를 사용한다. 별도 폰트를 지정한 Run은 보존해야 한다.
- **구현 지침:** 전역 `createTheme`·`theme/typography.ts`·`overrides`·`globalStyle.ts`는 수정하지 않는다. `POPUP_DEFAULTS.font.family`를 `PopupPreview`의 콘텐츠 범위에만 적용하고, 실제 충돌하는 하위 `Typography`는 **미리보기 내부에서만** 기본 글꼴 상속(`fontFamily: 'inherit'`) 또는 공통 기본값을 명시해 해소한다. `SurveyPreview` 선택지·VIDEO 설명 등 테마를 직접 참조하는 곳은 필요한 위치만 수정한다. 선택자 우선순위는 DevTools의 적용 규칙과 Computed 값으로 먼저 확인하고, `&&` 등 우선순위 보정은 해당 요소에 한정한다.
- **금지/예외:** `PopupPreview` 최상위에서 `& .MuiTypography-root` 등 모든 후손을 강제로 덮어쓰면 `PopupRichBlocks`의 **Run 별도 글꼴·굵기·크기**까지 깨질 수 있으므로 사용하지 않는다. 관리자 등록 폼·다른 업무 화면·CKEditor 편집 글꼴·미리보기 바깥 제목/도구 UI는 영향 대상이 아니다.
- **검증/완료 기준:** 전역 MUI `typography.fontFamily`를 **원상 복구한 상태**에서 TEXT/IMAGE/VIDEO/SURVEY/QUIZ의 기본 텍스트가 `YouandiModern`으로 렌더링되어야 한다. 인라인과 실제 크기 모달에서 DevTools **Computed + Rendered Fonts** 모두 확인하고, Run에 개별 글꼴이 있는 경우 기본 글꼴로 덮이지 않음을 확인한다. 테마 적용·주석 해제/재적용 전후 회귀, 폰트 미설치 fallback, 글자 크기·줄바꿈 비교를 포함한다. 폐쇄망 원인 확인은 증적이며 **수정 후 재검증은 미실행**이다.

### 폐쇄망 임시 적용 결과 — 헤더·TEXT 본문 위치 확인 (2026-11-30)

- **확인 범위:** 사용자가 폐쇄망 관리자 웹에서 임시로 `YouandiNewKr` 글꼴을 적용해 비교함. `PopupPreview.tsx` **644행 부근 헤더 `Typography`의 `'&&&'` 우선순위 보정**으로 헤더에 `YouandiNewKr`가 적용됐음을 확인. 이어서 **폐쇄망 697행 TEXT 본문 `<Box>`의 유형별 스타일 분기**에 글꼴을 지정했을 때 TEXT 본문에도 적용됐음을 확인(사용자 실화면·진술 기준).
- **해석:** 헤더 `Typography`와 TEXT 본문은 서로 다른 스타일 적용 경로를 사용하므로, 공통 `<Paper>`의 상속만으로 모든 글꼴이 바뀌지 않는다는 현상을 재현. `&&&`는 국소 임시 재현 수단이지 모든 영역에 일괄 적용할 확정 구현은 아니다.
- **파일·위치 주의:** 행 번호 644/697은 **폐쇄망 실험 기준**이다. 현재 Git `main`의 697행은 VIDEO 스타일이며 TEXT 분기 로직은 701행 부근이므로 실제 구현 시 폐쇄망 소스의 분기 위치를 확인한다. Git `main`의 해당 범위에는 아직 본 임시 `YouandiNewKr` 변경이 반영되지 않았다. 실제 구현 시 행 번호 대신 헤더 `Typography`의 `sx`와 `popup.popupType === 'TEXT'` 본문 스타일 분기를 찾아 수정한다.
- **기본값 정책 유지:** `YouandiNewKr`는 **CSS 우선순위 충돌 확인용 시험 글꼴**로 사용했으며, TODO61-24의 웹 미리보기 기본값 `YouandiModern` 변경 승인으로 해석하지 않는다. 최종 적용에서는 `POPUP_DEFAULTS.font.family`를 참조해 고정 문자열을 없앤다.
- **잔여 확인:** TEXT 내부 서식 Run(`PopupRichBlocks.tsx`의 `richFontCss(run.font)`)이 명시적 글꼴을 유지하는지, 미지정 Run은 기본 글꼴을 따르는지, 헤더/본문 400·600·700 굵기와 글자 크기를 확인한다. IMAGE·VIDEO·SURVEY·QUIZ, 푸터, 실제 크기 모달 및 WPF 표시 일치 여부는 **미검증**. 최종 수정 후 브라우저 실화면·타입 검사·회귀 검증을 별도로 실시한다.


### 구현 시 확인할 사항

- [x] **기본값 출처:** `zero-rule-web/main/src/features/PopupcommonComponent/popupDefaults.ts`의 `POPUP_DEFAULTS`에 `font: { family: '"YouandiModern", sans-serif' }` 추가. 웹 미리보기 기본 표시 전용 값이며 공통코드 0101, 편집값 `AdminPopupDetail`, 저장 API·DB 필드를 추가하지 않는다. 기존 `POPUP_BASE_DEFAULTS` 및 `applyPopupDefaultCodes()`의 객체 복제·갱신 경로와 충돌하지 않는지 확인한다.
- [x] **렌더러 적용:** 같은 폴더의 `PopupPreview.tsx`에서 팝업 내부 `<Paper>`에 `fontFamily: POPUP_DEFAULTS.font.family` 적용. `InlinePopupPreview.tsx`와 `PopupPreviewDialog.tsx`가 동일 `PopupPreview`를 쓰는 경로를 확인한다. 미리보기 바깥쪽 제목·버튼이나 관리자 등록 폼의 글꼴은 건드리지 않는다.
- [x] **명시적 상속 방해 확인(로컬 하네스, 폐쇄망 재검증 대기):** MUI `Typography`의 `theme.typography.fontFamily` 지정과 선택자 우선순위 때문에 `<Paper>` 설정만으로 안쪽 글꼴이 바뀌지 않을 수 있다. `PopupPreview.tsx` 헤더·TEXT·IMAGE·VIDEO 본문·푸터, `SurveyPreview.tsx` 선택지(`fontFamily: (theme) => theme.typography.fontFamily`), `PopupRichBlocks.tsx` 문단을 실제 Computed/Rendered Fonts로 확인하고 기본 글꼴이 필요한 부분에만 국소적으로 `inherit` 또는 기본값을 적용한다. `& .MuiTypography-root` 전역 강제 지정처럼 구간별 서식까지 덮는 방식은 피한다.
- [x] **서식 우선순위:** `PopupRichBlocks.tsx`의 `richFontCss(run.font)`가 적용되는 Run은 기본 글꼴보다 우선. 별도 폰트 미지정 Run·일반 제목·본문·버튼은 기본 글꼴을 쓰도록 비교하고 Bold·Italic·폰트 크기·줄바꿈·WPF와의 글자 배치에 영향이 없는지 확인한다. `registerPopupRichFonts()`는 선택 글꼴 등록 경로이지 미리보기 기본 글꼴의 저장 경로가 아님을 유지한다.
- [x] **회귀·검증(로컬 하네스, 폐쇄망 실화면 미실행):** `scripts/verify-popup-preview-61.cjs`에서 인라인과 모달의 TEXT/IMAGE/VIDEO/SURVEY/QUIZ 기본 글꼴, 서식 미지정·지정 Run, 굵기 400/700 및 미설치 대체, 테마·전역 CSS 우선순위를 확인한다. 필요시 `scripts/verify-rich-text-49.cjs`의 명시 글꼴 왕복 테스트를 보완한다. 웹 타입 검사·린트·브라우저 실화면과 폐쇄망 DevTools Rendered Fonts는 별도 결과로 기록하며, 실제 WPF 팝업과의 차이는 기존 TODO61-20/23 및 TODO28 정합성 항목에 연결한다.

### 구현 전에 결정할 사항

- **D61-24-1 · 웹 미리보기 기본 글꼴과 WPF 기본 글꼴의 일치 범위**
  - **이유:** 현재 WPF 기본 글꼴은 웹 전역 `YouandiModern` 별칭과 동일하다고 보장되지 않는다. 미리보기만 변경하면 글자 폭·줄바꿈이 달라질 수 있다.
  - **선택지 A:** 이번에 합의한 웹 미리보기 기본값 `YouandiModern`만 분리·적용하고 WPF 기본값은 유지한다. **추천/현재 TODO 범위.** 구현 및 검증 대상은 관리자 웹이고 API 계약·서버·DB·WPF 코드 변경은 없다. WPF와 일치하지 않는 부분은 실측 후 별도 판단한다.
  - **선택지 B:** WPF 기본 글꼴도 동일 계열로 바꾸어 양쪽의 기본 표시를 통일한다. WPF 변경·실기기 배포·기존 표시 회귀가 추가되어 별도 정책 승인 없이는 이번 구현에 포함하지 않는다.
  - **결정 상태:** A로 구현(2026-11-30). B는 미승인.

**완료 기준:** 인라인·실제 크기 미리보기가 같은 기본 `YouandiModern` 계열을 사용하고(실제 로드되지 않는 환경은 대체 폰트 확인), 등록 화면의 테마·전역 CSS에 의해 달라지지 않으며, 명시적 Run 글꼴과 저장값은 변하지 않는다. `tsx` 수정·타입 검사·로컬 실행·폐쇄망 실화면은 구현 단계에서 별도로 검증한다.
