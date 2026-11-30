# 팝업 공통 컴포넌트 프론트 샘플 인수인계 가이드

기준일: 2026-10-22 (KST) · 대상 폴더: `zero-rule-web/main/src/features/PopupcommonComponent/`
관련 문서: 미리보기 이식 안내 `ADMIN_POPUP_PREVIEW_COMPONENTS.md`, 변환 함수 `ADMIN_POPUP_EDITOR_TRANSFORM.md`, 서버 샘플 `SERVER_SAMPLE_SINGLE_QUERY_API.md`·`SERVER_SAMPLE_BACKEND_RELAY_API.md`

이 문서를 받은 사람이 샘플을 실행하고, 옵션을 바꾸고, 실제 화면에 붙일 수 있도록 다섯 가지를 정리한다.
1) 각 파일을 왜 이렇게 선언했는지 2) 로직 흐름 3) 조절할 수 있는 옵션 4) 옵션을 추가·삭제하는 예시 5) 실제 연동할 때 바뀌는 부분

## 1. 파일과 선언 이유

| 파일 | 선언 이유 |
|---|---|
| `sample/PopupListSample.tsx` | 기존 등록 화면(`RgstPop`)의 "목록 → 신규/수정 → 편집 → 미리보기 → 저장" 흐름을 **서버 없이** 재현하는 예제. 실제 화면에서 API 호출만 바꿔 끼우면 되도록 데이터 공급(목록·저장)을 이 파일 한 곳에 모았다 |
| `sample/PopupSampleEditor.tsx` | 공통 컴포넌트만으로 만든 최소 편집 Dialog. 실제 `PopupEditorDialog`는 일정·대상 그룹·템플릿·API까지 섞여 있어 이식 예제로 읽기 어렵기 때문에, **편집값(state) 하나 → 두 미리보기** 구조만 남긴 축소판을 따로 뒀다 |
| `sample/IS063M02.tsx` | 사진 복원 퍼블리싱 원본. **대조용으로만 보존**(첫 줄 `// @ts-nocheck`만 추가). 저장소에 없는 `IS035Info` 타입·폐쇄망 전역 `n*` CSS에 의존해 그대로는 컴파일되지 않는다 |
| `sample/IS063M02Sample.tsx` | 원본 레이아웃·클래스를 유지하고 공통 기능을 연결한 실제 이식 예제. 원본과 나란히 비교하며 무엇이 바뀌었는지 볼 수 있게 별도 파일로 뒀다 |
| `sample/popupSampleData.ts` | 서버 대신 공급하는 **편집값(`SamplePopupState`)** 6종(TEXT·IMAGE·VIDEO·SURVEY·QUIZ·영상+퀴즈). 조회 응답 형태가 아니라 화면에 바로 넣는 값이라는 점을 분리해 두려고 별도 파일로 뒀다. 2026-10-30부터 **미설정 기준**: 샘플마다 보여 주려는 값만 싣고, 신규 `newSamplePopup()`은 팝업 ID·제목·TEXT만 담는다(`createDefaultPopup()` 업무 기본값 미사용). 유형 전환은 `changeSampleType()`(기본값 채우지 않음), 미리보기는 `withPreviewFallback(state)`. 예외로 IS063M02 샘플의 '폼 생성'(`newPopup()`)은 가로·세로만 기본 창 크기(`POPUP_DEFAULTS.window`, 0101 WIDTH·HEIGHT 반영)로 한 번 채운다. IMAGE는 가로만 채우고 세로는 '세로 자동'이 계산한다(2026-11-26, TODO68). 실제 등록 화면(RgstPop) 기본값(`createDefaultPopup`)은 바꾸지 않았다 |
| 공통 폴더 나머지 | 에디터(`PopupRichTextEditor`·`PopupRichTextMenu`·`PopupQuestionEditor`·`PopupScheduleFields`), 표시·미리보기(`InlinePopupPreview`·`PopupPreviewDialog`·`PopupPreview`·`SurveyPreview`·`AspectVideoArea`·`PopupRichBlocks`), 변환·계산(`popupEditorTransform`·`popupRichText`·`popupRichTextFormat`·`popupPreviewDialogLayout`·`imagePreviewLayout`·`popupCommon`·`normalizePopupLink`·`popupDemoQuestions`). **관리자 API·등록 부모·sample을 참조하지 않는다**(그래서 다른 화면에 복사해도 따라오는 의존이 없다) |

라우트(`scene/scene-router.tsx`): `/popup-common-sample`(목록 샘플), `/popup-common-sample/is063m02`(IS063M02 샘플). 기존 `/rgst-pop`은 개발 저장소의 프로토타입에만 있고 폐쇄망에는 반입하지 않는다(2026-11-04부터). 문서의 `RgstPop`은 저장 연동 참고 예시로 읽고, 폐쇄망 실제 등록 화면은 폐쇄망 프론트에서 개발한다. 메뉴 노출은 기존 메뉴 등록 절차가 따로 필요하다.

## 2. 로직 흐름

```text
[데이터 공급]  createSamplePopups()  ──(실연동: api.popupAdmin.list({ ctx }) / info({ popupId }) → toEditorPopup(body.popup))
      │
      ▼
[편집 state]   popup: AdminPopupDetail  ← 화면이 가진 유일한 원본(단일 소유자 = 부모 화면)
      │  입력 → setPopup(새 객체)          (입력 객체를 직접 바꾸지 않는다)
      ├──────────► InlinePopupPreview popup={popup}     (우측, 축소 표시)
      ├──────────► PopupPreviewDialog popup={popup}     (버튼으로 여는 실제 크기)
      ▼
[저장]         샘플: toSampleScreenValues(popup) → 화면이 입력하는 필드만(서버 미전송, JSON 표시)
               └ 실연동: 이 값을 각 화면의 저장 API 형식으로 바꿔 호출(proto 등록 화면 RgstPop은 자기 저장 변환 toSaveRequest 사용)
```

핵심 규칙:
- **편집값은 하나다.** 우측·모달 미리보기는 같은 `popup`을 받기만 하고 값을 바꾸지 않는다. 설문 응답·퀴즈 채점·영상 시청 비율 같은 미리보기 시연 상태는 각 미리보기 내부에만 있고 저장값에 섞이지 않는다.
- **에디터 key 정책.** `PopupRichTextEditor`는 `initialBlocks`를 처음 마운트할 때만 읽는다(입력 중 커서 유지). 그래서 신규 폼 생성·불러오기·유형 전환에서만 `editorKey`를 올려 다시 마운트하고, 글자 입력 중에는 key를 바꾸지 않는다.
- **유형 전환은 `changePopupType`(proto RgstPop) / `changeSampleType`(샘플).** 둘 다 공통 입력값(제목·크기 등)은 유지한다. proto는 유형별 필수 값(창 크기·완료 비율·정답 비교 방식)을 채우고, 샘플은 미설정 기준이라 채우지 않는다(서버 기본값·검증). 편집 중에는 다른 유형의 content 키도 남겨 두고, 저장 요청을 만들 때(`toSaveRequestPopup`) 해당 유형 키만 남긴다.
- **본문 서식.** 에디터 `onChange(blocks, plainText)` → `content.textBlocks`(서식 기준)와 `content.plainText`(서식 없는 문자열)를 함께 갱신한다. 설문·퀴즈의 제목·설명은 `surveyTitleBlocks/surveyTitle`, `descriptionBlocks/description` 쌍이다.
- **샘플 저장 값(2026-10-30).** 샘플은 proto 저장 변환을 쓰지 않고 `toSampleScreenValues(popup)`(= `pickPopupFields`)로 화면이 입력하는 필드만 담는다. 게시 기간·노출 일정·표시 순서·활성·대상 그룹은 샘플에 입력이 없으므로 결과에 없다(미리보기에 필요 없는 정책을 화면이 떠안지 않음). 입력을 추가하면 `popupSampleData.ts`의 키 목록에도 더한다. state도 미설정 기준이라 입력하지 않은 창 크기·나중에 보기·푸터 동작 등은 저장 값에 키가 없다. 영상 키(`videoEnabled`·`videoUrl`)는 동영상+퀴즈(`videoEnabled === true`)일 때만 담는다 — 일반 퀴즈로 바꾸면 편집값은 남겨 두고(다시 바꾸면 복원) 저장 값에서만 뺀다(2026-12-01).
- **proto 저장 정규화(RgstPop 전용).** `toSaveRequestPopup`이 ID·제목 공백 제거, 유형별 content 키 화이트리스트, URL 정규화, 푸터 정규형(설문·퀴즈는 SUBMIT 고정이라 `footerAction`을 저장하지 않고, 그 밖에는 바로가기일 때만 `footerAction`·`footerLinkUrl` 저장), 날짜 ISO 변환을 한다. 입력 검증(필수값·범위)은 하지 않으므로 부모가 저장 전에 검사한다(샘플: 제목·크기 300 이상).

## 3. 조절 가능한 옵션

### 3.1 공통 컴포넌트 props

| 컴포넌트 | props | 설명 |
|---|---|---|
| `PopupRichTextEditor` | `label`, `initialBlocks`, `onChange(blocks, plainText)`, `disabled?`, `compact?`, `inlineLabel?`, `hideToolbar?`, `hideLabel?`, `hideFormatButton?`, `placeholder?`, `maxPlainBytes?` | `compact`는 툴바를 숨긴 짧은 입력(문항·선택지·설명, 입력칸 최소 높이 34). `inlineLabel`을 주면 짧은 표시·입력칸·서식 버튼을 한 줄에 두고 `label`은 묶음의 접근 이름으로 쓴다. `hideToolbar`는 본문 높이를 유지한 채 상단 툴바만 숨김(값을 바꿔도 입력 내용 유지). `hideLabel`은 위 라벨 글자만 숨기고 라벨을 묶음 접근 이름으로 유지, `hideFormatButton`은 '서식' 버튼을 숨김(둘 다 주면 라벨 줄 없음, 기본 false). 서식은 우클릭/'서식' 버튼 패널로 지정. `maxPlainBytes`를 주면 서식 없는 문자열의 UTF-8 바이트가 넘는 편집을 되돌리고 안내한다(한글 조합은 끝날 때 확인, 되돌리면 실행 취소 기록이 비워짐) |
| `InlinePopupPreview` | `popup`, `onOpenPreview?`, `onRecommendedSize?`, `title?` | `onOpenPreview`가 있으면 "실제 크기로 보기" 버튼 표시. `title` 기본 "팝업 미리보기"(빈 문자열이면 제목 생략). 제목과 버튼 사이에 "실제 팝업 크기와 다를 수 있습니다." 안내를 작게 표시(좁으면 줄바꿈, 실제 크기 모달에는 없음) |
| `PopupPreviewDialog` | `popup`, `open`, `onClose`, `recommendedSize?` | `recommendedSize`는 인라인이 계산한 IMAGE 권장 창 크기(첫 표시용, 선택) |
| `PopupQuestionEditor` | `questions`, `quiz`, `passingScore?`, `onChange`, `onPassingScoreChange`, `hidePassingScore?`, `answerTypeOptions?`, `richQuestionText?`, `maxQuestions?` | `quiz=true`면 정답·통과 점수 입력 및 총점 표시. OX형 정답은 폭을 나눈 높이 44의 O·X 칸 2개에서 고른다(칸 전체 클릭·화살표 키, 저장은 기존 O·X 선택지와 `isCorrect`). 큰 칸 표시는 편집기가 아니라 `PopupPreview` 미리보기·WPF 실제 팝업에 적용된다. 퀴즈 등록·수정에는 채점 문항이 최소 1개 필요하다. 채점 문항은 각 1점이고 비채점 주관식은 총점에서 제외한다. `hidePassingScore`면 통과 점수 입력을 숨김(부모가 계산). 퀴즈 문항은 단일 객관식만 만든다. 답안 유형은 `answerTypeOptions?`(공통코드 0089 조회 결과)이고 OX형은 O·X 선택지를 채우는 프리셋이라 저장 형식이 일반 객관식과 같음. 설문은 응답 유형·레이아웃·응답 수 입력. 문항 제목은 설문·퀴즈, OX 여부와 무관하게 서식 편집기로 입력한다(2026-11-17). 선택지는 기본 일반 텍스트(여러 줄) 입력이며 고치면 `textBlocks`를 비운다(`richQuestionText=true`면 선택지도 서식 편집기). 선택지 입력칸 앞에 자동 번호를 표시하지 않는다(접근성 이름은 유지). `richQuestionText`(기본 false)가 true면 설문 제목과 모든 선택지도 서식 편집기로 입력. 문항은 최대 `maxQuestions`(기본 30, `QUESTION_MAX`)개, 넘는 자료는 자르지 않고 안내하며 `validatePopupQuestions(…, maxQuestions?)`가 저장을 막는다. 선택지(퀴즈·설문, 설문은 2026-11-11부터)는 UTF-8 300 Byte(한글 약 100자)까지만 입력되고(일반 입력칸·서식 편집기 모두, 붙여넣기·한글 조합 포함) 넘는 입력은 반영하지 않는다. 이미 넘은 기존 값은 그대로 보여 주며 줄이는 편집만 받고 `validatePopupQuestions`가 저장을 막는다. 문항 제목(CLOB)은 제한 없음(TODO73-36) |
| `PopupQuizRuleFields` | `questionCount`, `rule`, `count`, `passingScore`, `onRuleChange`, `onCountChange`, `options?`, `className?`, `titlePrefix?` | 퀴즈유형(공통코드 0090 조회 결과 `options`: 참여형/만점형/컷트라인형)과 통과 기준 개수 입력. 참여형도 합격 기준 개수 N을 입력하며 제출하면 항상 완료(기준 미달이면 결과 `passed=false`로 기록), 컷트라인형·만점형은 미달이면 제출되지 않는다(2026-11-09 PU001 §7). 계산은 `popupQuizRule`(`usePopupQuizRule`·`withQuizRule`·`validateQuizRule`)이 한다. 채점 문항 1점 고정, 만점 = 채점 문항 수, 커트라인·참여형 = N점. 유형은 `quizTypeCode`(0090: 00 참여형·01 만점형·02 컷트라인형)로 저장·복원하고, 코드가 없는 기존 자료는 점수로 복원(0 = 참여형). 미리보기 합격 필요 여부는 `quizRequiresPassing`. 전달 샘플(IS063M02Sample)과 내부 등록 화면(RgstPop)이 같은 코드를 쓴다 |
| `PopupScheduleFields` | `popup`, `onChange` | 게시 기간 안 노출 일정(요일·시간대). 샘플에는 넣지 않았다 |

### 3.2 값으로 조절하는 옵션(편집값 `AdminPopupDetail`)

| 위치 | 키 | 비고 |
|---|---|---|
| 최상위 | `title`, `popupType`, `sizeMode`, `width`/`height`, `widthRatio`/`heightRatio`, `minimumWidth`/`minimumHeight`(300 이상), `maximumWidth`/`maximumHeight`, `showHeader`, `showCloseButton`(푸터 버튼 표시), `showFooter`, `showDoNotShowAgain`, `showLater`, `hideDays`, `completionRatio`, `passingScore`, `questions` | 기본값은 `createDefaultPopup()` |
| `content` 공통 | `useBackgroundOverlay`, `backgroundOverlayOpacity`, `popupPosition`, `headerFontSize`/`bodyFontSize`/`footerFontSize`, `footerAction`, `footerLinkUrl` | |
| `content` 유형별 | `CONTENT_KEYS_BY_TYPE`(popupEditorTransform.ts) 참조. 예: TEXT `plainText`·`textBlocks`·`bottomDescription`…, IMAGE `imageUrl`·`imageSizeMode`…, QUIZ `videoEnabled`·`videoUrl`… | **이 목록에 없는 키는 저장 요청에서 빠진다** |

### 3.3 코드 상수로 조절하는 옵션

| 상수 | 파일 | 함께 맞춰야 하는 곳 |
|---|---|---|
| `richEditorConfig.toolbar.items` | `popupRichText.ts` | 없음(화면 전용). 일괄 서식 초기화(`removeFormat`)는 두지 않는다 |
| `RICH_SIZES`(12~32) | `popupRichText.ts` | 서버 `PopupRichText.SIZES`, WPF 표시·Demo(`DemoOptionsWindow.ServerRichSizes`). 웹만 바꾸면 서버 저장 검증에서 거절된다 |
| `RICH_FONTS`(기존 4종) | `popupRichText.ts` | 서버 `PopupRichText.FONTS`, WPF 글꼴 매핑 |
| `registerPopupRichFonts`·`isRichFontName`(사용자 지정 글꼴, TODO28 후속) | `popupRichText.ts` | 서버 `PopupRichText.FONT_NAME`, WPF `PopupRichText.IsFontName` 같은 이름 규칙. 웹 표시는 `css`(전역 별칭) 또는 `faces: { regular, bold? }`(일반·굵게 실제 서체 지정 → 팝업 전용 `@font-face`, 2026-11-24) |
| `RICH_COLORS`(8계열×5단계) | `popupRichText.ts` | 서버 색 규칙(대문자 `#RRGGBB`)만 맞으면 됨 |
| `POPUP_MIN_WINDOW_SIZE`(300) | `popupCommon.ts` | 서버 `PopupService.POPUP_MIN_WINDOW_SIZE`, WPF `PopupOptions.MinWindowSize` |
| `FONT_SIZE_MIN/MAX`(10~40) | `popupCommon.ts` | 서버 `validateFontSizeOptions`, WPF `PopupOptions.FontSizeMin/Max` |
| `TYPE_OPTIONS` | `sample/IS063M02Sample.tsx` | 화면 선택지만. 유형 자체를 추가하려면 서버·WPF 계약 변경이 필요 |
| `createSamplePopups()`, `newSamplePopup()`, `changeSampleType()`, `SamplePopupState` | `sample/popupSampleData.ts` | 샘플 전용(미설정 기준). 화면 입력을 더하면 `toSampleScreenValues`의 키 목록(`SAMPLE_CONTENT_KEYS` 등)도 함께 맞춘다 |

## 4. 옵션을 추가·삭제하는 예시

### 4.1 화면에 기존 옵션 입력 추가 — "다시 보지 않기" 스위치를 IS063M02 샘플에 넣기

계약에 이미 있는 최상위 값이므로 입력만 추가하면 저장·미리보기에 바로 반영된다.

```tsx
// IS063M02Sample.tsx — '나중에 보기' Stack 아래에 추가
<Stack className="nConSectionDiv" direction="row" alignItems="center">
  <Typography className="nConSectionTitle"><Required not />다시 보지 않기</Typography>
  <Switch className="ios-switch" disableRipple checked={popup?.showDoNotShowAgain ?? false} disabled={!popup}
    onChange={(event) => update('showDoNotShowAgain', event.target.checked)} />
</Stack>
```

### 4.2 content 옵션 입력 추가 — 배경 Overlay 불투명도

```tsx
<TextField type="number" label="배경 불투명도(0~1)" value={popup ? contentValue(popup, 'backgroundOverlayOpacity') : ''}
  slotProps={{ htmlInput: { min: 0, max: 1, step: 0.05 } }}
  onChange={(event) => updateContent('backgroundOverlayOpacity', Number(event.target.value))} />
```

`backgroundOverlayOpacity`는 `COMMON_CONTENT_KEYS`에 있으므로 저장된다. **새 content 키**(계약에 없는 키)를 만들 때는 아래 순서가 모두 필요하다.
1. `popupEditorTransform.ts`의 `COMMON_CONTENT_KEYS` 또는 `CONTENT_KEYS_BY_TYPE[유형]`에 키 추가(빠뜨리면 저장 요청에서 조용히 빠진다).
2. 서버 저장 검증·WPF DTO·인터페이스 명세(`POPUP_INTERFACE_SPEC.md`, ALL/MINIMAL)에 추가. 화면 값만으로 계약이 생기지 않는다.
3. 미리보기에 보여야 하면 `PopupPreview.tsx`에서 읽는다.

### 4.3 옵션 빼기 — 유형 선택지에서 "동영상 + 퀴즈" 제거

```ts
// IS063M02Sample.tsx — TYPE_OPTIONS에서 해당 줄 삭제
// { value: 'VIDEO_QUIZ', label: '동영상 + 퀴즈 팝업', title: '동영상 + 퀴즈 컨텐츠' },
```

선택지만 숨기는 것이므로 기존 저장 데이터(영상+퀴즈)를 불러오면 여전히 표시·편집된다. 화면 입력 하나를 빼고 싶을 때(예: 나중에 보기)는 해당 JSX만 지우면 되고, 값은 `createDefaultPopup()` 기본값(false)으로 저장된다.

### 4.4 서식 옵션 추가·삭제

```ts
// popupRichText.ts — 툴바에서 취소선 빼기
toolbar: { items: ['bold', 'italic', 'underline', '|', 'fontColor', 'fontSize', 'fontFamily', '|', 'alignment', 'outdent', 'indent', '|', 'undo', 'redo'] },
// 글자 크기 36 추가: RICH_SIZES에 36 추가 + 서버 PopupRichText.SIZES + WPF/Demo 목록 동시 변경(§3.3)
export const RICH_SIZES = [12, 14, 16, 18, 20, 24, 28, 32, 36];
```

툴바에서 빼도 우클릭/'서식' 패널(`PopupRichTextMenu.tsx`)에는 남는다. 두 곳 모두에서 빼야 기능이 사라진다. 기존 저장 데이터의 해당 서식은 계속 표시된다.

### 4.5 샘플 데이터 추가

```ts
// popupSampleData.ts — createSamplePopups() 배열에 추가
sample('SAMPLE-TEXT-LINK', '바로가기 공지', { popupType: 'TEXT' },
  { plainText: '자세히 보기', textBlocks: plainTextToBlocks('자세히 보기'), footerAction: 'LINK_AND_CLOSE', footerLinkUrl: 'https://example.com' }),
```

## 5. 실제 연동할 때 바뀌는 부분

| 지점 | 샘플 | 실제 연동 | 참고 구현 |
|---|---|---|---|
| 목록 | `createSamplePopups()` | `api.popupAdmin.list({ ctx })`의 `body`(목록 항목) | `RgstPop.tsx` |
| 편집 시작 | 목록 행 객체 그대로 | `api.popupAdmin.info({ popupId })` → `toEditorPopup(body.popup)` + `body.targetGroups` | `PopupEditorDialog.tsx` |
| 불러오기(템플릿) | 샘플 메뉴 | `PopupTemplateDialog` → `toEditorPopupFromTemplate` | `PopupEditorDialog.tsx` |
| 저장 | `toSampleScreenValues(popup)` JSON 표시(화면 입력 필드만). IS063M02 샘플은 설문·퀴즈 저장 전 `validatePopupQuestions`로 빈 설문·제목 없는 문항·정답 없는 객관식 퀴즈를 막는다(등록 화면과 같은 문구, 2026-12-01). IS063M02 샘플은 'pickPopupFields로 가져오기' 버튼으로 `pickPopupFields` 호출 코드와 결과도 보여 준다(2026-10-30) | 그 화면의 저장 API 형식으로 바꿔 호출 + 성공/실패 처리(`handleError`, toast). proto 등록 화면은 `api.popupAdmin.save(toSaveRequest(popup, active, targetGroups))` | `PopupEditorDialog.tsx`(proto) |
| 팝업 기본값·입력 범위(공통코드 0101) | IS063M02 샘플: 받아 둔 0101 목록을 `defaultCodes` prop으로 받아 `applyPopupDefaultCodes`로 적용한다(샘플·공통 모듈은 조회 API를 부르지 않음, 2026-11-26 통일). 로컬 라우트(`scene-router.tsx`)는 스토어 대신 0101을 한 번 받아 넘긴다. 창 최대(MAXW·MAXH)·가로·세로 입력 하한(기본 창 최소 크기 MINW·MINH, `popupSizeInputMin`)·미리보기 기본값이 코드 값으로 바뀐다. 가이드 예시 탭처럼 넘기지 않으면 `popupDefaults.ts` 파일 값(2026-11-25) | 업무 화면은 공통코드 스토어의 `code0101` 목록을 `applyPopupDefaultCodes(code0101)`에 넘긴 뒤 다시 그리고 폼을 만든다(샘플은 `defaultCodes={code0101}` prop, 로딩 전 `undefined`면 파일 값 유지, 키별 filter 불필요, TODO68). 입력칸 min/max와 저장 검사는 `POPUP_INPUT_RANGES`를 읽는다. 폐쇄망 코드 등록은 `db/oracle/27_popup_default_code_closednet_oracle.sql` | `sample/IS063M02Sample.tsx`, `scene/scene-router.tsx` |
| 입력 검증 | 제목, 가로·세로 필수(모든 유형 — 서버는 IMAGE 외만 필수, 이 화면은 IMAGE도 필수. 신규 폼은 생성 시 기본 창 크기로 한 번 채우고(IMAGE는 가로만), 비우면 '가로·세로를 입력해 주세요' — 저장 때 기본값으로 다시 채우지 않음), 가로·세로 하한(기본 창 최소 크기 — 0101 MINW·MINH, 없으면 300)·정수 | `validatePopupSchedule`, `validatePopupQuestions`, 최소·최대 크기, 숨김 일수 등 | `PopupEditorDialog.tsx`의 save |
| 파일 첨부 | `URL.createObjectURL` 미리보기 | 서버 업로드 API → 서버 경로 URL을 `imageUrl`/`videoUrl`에 저장(영상은 `samples/popup-video-range` Range API 규칙) | 서버 구현 필요 |
| 팝업 ID | 고정 `N2609001`/`LOCAL-n` | 서버 채번 또는 입력 규칙 | 확인 필요 |
| 컨텐츠 명(IS063M02) | 화면 값만, 요청에 미포함 | 저장 계약 필드 확정 후 추가(§4.2 절차) | 확인 필요 |
| 퀴즈유형(만점/커트라인/통과·실패/참여형) | [확정] 채점 문항당 1점, 만점형의 통과 점수 = 채점 문항 수(채점 10문항 → 10점), 커트라인 통과 = N개 이상(7개 → 7점), 통과/실패 제출도 통과 점수 N, 참여형 = 합격 기준 N(2026-11-09 PU001 §7, 이전 2026-11-03 Q3의 0점 고정 대체). 유형은 `quizTypeCode`로 저장. `withQuizRule`이 미리보기·저장 값에 적용 | 그대로 사용. [확정] 미달(실패)이면 제출하지 못한다(WPF: 창 유지·재채점, 통과 시에만 SUBMITTED). 참여형은 기준 미달이어도 제출·완료되고 결과 `passed`로 합불을 남긴다. 저장 값은 passingScore + quizTypeCode | `sample/IS063M02Sample.tsx` |
| 스타일 | `n*` 클래스(전역 CSS 없음) + sx 3단 배치 | 폐쇄망 전역 CSS 적용 후 sx 중복 여부 정리 | 폐쇄망 확인 |
| 권한·메뉴 | 라우트만 등록 | 메뉴 DB 등록·권한 | 기존 절차 |

이식할 때 복사하는 범위: 공통 폴더 전체(`sample` 제외 가능) + `@local/domain` 타입 + `@/lib/urls`(`routerUrlOf`) + 로고 `public/images/popup-header-logo.png` + CKEditor 커스텀 빌드. 자세한 의존성 표는 `ADMIN_POPUP_PREVIEW_COMPONENTS.md` §4.

## 6. 실행·검증

- 화면: 웹 개발 서버에서 `/popup-common-sample`, `/popup-common-sample/is063m02`.
- 자동 검증: `node scripts/verify-popup-common-sample-69.cjs`(서버·라우터 없이 headless Edge, 25건).
