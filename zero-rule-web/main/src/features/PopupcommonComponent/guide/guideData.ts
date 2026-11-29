/*
 * POL-14-01 : 공통 프론트 경계
 * ■ PopupcommonComponent 가이드 화면의 설명 데이터
 * - 화면(PopupCommonGuide.tsx)과 분리해 컴포넌트·함수·프로세스 설명만 둔다. 코드가 바뀌면 이 파일을 함께 고친다.
 * - 이름·props·반환값은 실제 소스(../index.ts가 내보내는 것)와 같아야 한다. 새 컴포넌트를 index.ts에 추가하면 COMPONENTS에도 추가한다.
 * - 공지(추가 예정·변경·삭제)는 guideNotices.ts에 따로 둔다.
 * - 범위(scope): COMMON = 어느 업무 화면이든 쓰는 범용 계약, PROTO = proto 등록 화면(RgstPop)의 편집값 생성·저장 흐름.
 *   PROTO 함수(createDefaultPopup·toSaveRequest 등)를 독립 화면의 필수 사전 처리로 설명하지 않는다.
 * ■ 개발 가이드 갱신 규칙(docs/design/20261030_PopupCommonGuide_화면정리_구현명세_TODO.md §4)
 *  1) 컴포넌트 추가: index.ts export → COMPONENTS(props·출력·예제) → guideRunners 실행기(가능하면) → guideNotices 공지 순으로 함께 고친다.
 *  2) 함수 추가: FUNCTIONS에 scope와 함께 등록한다. 등록 누락·이름 오류는 scripts/verify-popup-guide-registry.cjs가 검사한다.
 *  3) props 변경·삭제: 공지 action에 영향 화면·바꾸는 방법을 적는다. 정책 상세는 docs/design TODO가 단일 근거이고 여기엔 요약만 둔다.
 * ■ 화면 문구 작성 규칙(가이드에 보이는 모든 글)
 *  1) 한 문장에 한 가지만 설명한다.  2) 개발 용어보다 실제 동작을 설명한다(예: '미설정은 키 생략' → '입력하지 않은 항목은 서버에 보내지 않습니다').
 *  3) pickPopupFields()·withPreviewFallback()처럼 개발자가 호출하는 함수명·Props 이름은 그대로 쓴다.
 *  4) 설계 배경·정책 상세는 docs 문서에 두고 화면에는 사용 방법과 주의사항만 쓴다.  5) 다른 탭에서 이미 설명한 내용은 반복하지 않는다.
 */

import { POPUP_LAYOUT, POPUP_MIN_WINDOW_SIZE, POPUP_SCREEN_SAFE_AREA_RATIO } from '@/features/PopupcommonComponent';

/** 설명 범위: COMMON = 범용, PROTO = proto(RgstPop) 전용 */
export type GuideScope = 'COMMON' | 'PROTO';

/** props·콜백·반환값 한 줄 설명 */
export interface GuideField {
  name: string;
  type: string;
  /** 필수 여부. 생략하면 선택 */
  required?: boolean;
  description: string;
}

/** 컴포넌트 설명 */
export interface GuideComponent {
  name: string;
  /** features/PopupcommonComponent 기준 파일 경로 */
  file: string;
  summary: string;
  /** 입력 props */
  props: GuideField[];
  /** 콜백·화면 출력 */
  outputs: GuideField[];
  /** 다루는 값(데이터 형식)과 저장 위치 */
  values: string[];
  /** 재사용 방법·주의 */
  reuse: string[];
  /** 사용 예시 코드 */
  example: string;
  /** 관련 프로세스 ID(PROCESSES의 id) */
  processes: string[];
}

/** 변환·유틸 함수 설명 */
export interface GuideFunction {
  name: string;
  file: string;
  scope: GuideScope;
  input: string;
  output: string;
  description: string;
}

/** 프로세스 한 단계 */
export interface GuideStep {
  /** 호출하는 컴포넌트·함수 */
  actor: string;
  description: string;
}

/** 등록 화면 프로세스 */
export interface GuideProcess {
  id: string;
  scope: GuideScope;
  title: string;
  summary: string;
  steps: GuideStep[];
  /** 부모(등록 화면)가 맡는 일 */
  parent: string[];
  notes?: string[];
}

/** 팝업 레이아웃 최소·최대 한 줄(사용 순서 탭 표) */
export interface GuideLayoutLimit {
  /** 창 모드·유형·화면 */
  target: string;
  min: string;
  max: string;
  note?: string;
}

const MIN = POPUP_MIN_WINDOW_SIZE;
/** 화면(작업 영역) 상한 비율 표시. 정책이 바뀌면 상수만 고치면 되고, verify-popup-guide-registry가 숫자 직접 기재를 막는다. */
const SAFE = `${Math.round(POPUP_SCREEN_SAFE_AREA_RATIO * 100)}%`;
const BUTTON = POPUP_LAYOUT.button;

/*
 * POL-14-01 : 공통 프론트 경계
 * ■ 팝업 레이아웃 최소·최대(가이드 사용 순서 탭 「팝업 크기 최소·최대」)
 * - 근거 문서: docs/design/61_POPUP_LAYOUT_GUIDE.md 「최소·최대 크기 — 전체 레이아웃」. 수치를 바꾸면 문서와 이 표를 함께 고친다.
 * - 창 최소(300)·화면 상한(90%)·푸터·버튼 값은 실제 상수(POPUP_MIN_WINDOW_SIZE·POPUP_SCREEN_SAFE_AREA_RATIO·POPUP_LAYOUT)에서 읽는다. WPF 전용 값은 문서 기준 숫자다.
 */
export const LAYOUT_LIMITS: { windows: GuideLayoutLimit[]; types: GuideLayoutLimit[]; preview: GuideLayoutLimit[] } = {
  windows: [
    { target: 'FIXED', min: `${MIN}×${MIN} (입력한 최소값이 더 크면 그 값)`, max: `입력한 최대값과 화면의 ${SAFE} 중 작은 값`, note: '입력한 너비·높이로 열고 최소·최대 사이로 맞춥니다.' },
    { target: 'RATIO', min: `${MIN}×${MIN}`, max: `입력한 최대값과 화면의 ${SAFE} 중 작은 값`, note: `화면 크기에 비율(0.1~1.0)을 곱합니다. 비율 1.0도 화면의 ${SAFE}로 줄어듭니다.` },
    { target: 'AUTO', min: `${MIN}×${MIN}`, max: `입력한 최대값과 화면의 ${SAFE} 중 작은 값`, note: '내용 크기에 맞춥니다.' },
    { target: 'FULLSCREEN', min: '제한 없음', max: '모니터 전체', note: '최소·최대 값을 쓰지 않습니다.' },
    { target: 'IMAGE 유형', min: `${MIN}×${MIN}`, max: `입력한 최대값과 화면의 ${SAFE} 중 작은 값`, note: '다른 유형과 같습니다. 이미지 우선은 헤더·푸터를 더한 최종 창 기준입니다.' },
  ],
  types: [
    { target: 'TEXT', min: '본문 자체 최소 없음', max: '없음', note: '창 안에서 줄을 바꾸고, 넘치면 세로로 스크롤합니다.' },
    { target: 'IMAGE', min: '—', max: '원본 크기(ADAPTIVE는 확대하지 않음)', note: '이미지 설명 영역은 최대 30%입니다(WPF).' },
    { target: 'VIDEO', min: '미리보기 영상 높이 170', max: '남는 높이', note: 'WPF는 남는 높이를 모두 쓰고 별도 최소가 없습니다.' },
    { target: 'SURVEY · QUIZ', min: `선택지 높이 32 · 주관식 높이 ${POPUP_LAYOUT.textAnswer.minHeight}`, max: `콘텐츠 너비 760 · 주관식 높이 ${POPUP_LAYOUT.textAnswer.maxHeight}`, note: '760은 창 너비가 아니라 문항 영역의 최대 너비입니다. 주관식 칸은 내용에 맞춰 커지고 최대를 넘으면 칸 안에서 스크롤합니다(웹·WPF 같음).' },
    { target: '동영상 + 퀴즈', min: '영상 높이 180', max: '영상 높이: 남는 높이의 70%(180보다 작으면 180)', note: '영상 아래 퀴즈는 760 너비 규칙을 따릅니다.' },
    { target: '푸터·버튼', min: `푸터 높이 ${POPUP_LAYOUT.footerHeight} · 버튼 ${BUTTON.minWidth}×${BUTTON.height}(제출 ${BUTTON.submitMinWidth}×${BUTTON.height})`, max: '없음', note: '안내 문구가 길면 푸터가 위로 늘어납니다.' },
  ],
  preview: [
    { target: 'InlinePopupPreview', min: '미리보기 높이 320', max: '부모 영역', note: '실제 팝업 창의 최소 높이가 아닙니다.' },
    { target: 'PopupPreviewDialog', min: `${MIN}×${MIN}`, max: `설정 최대와 작업 영역의 ${SAFE} 중 작은 값(모든 유형·RATIO 공통)`, note: '작업 영역은 선택한 기준 화면(해상도 × 배율)에서 작업 표시줄을 뺀 영역입니다. 화면이 브라우저보다 크면 스크롤로 봅니다.' },
  ],
};

export const PROCESSES: GuideProcess[] = [
  // ── 공통 사용: 입력값 받기 → 미리보기 → 필요한 항목만 가져와 저장 ──
  {
    id: 'state', scope: 'COMMON', title: '① 입력값 담기', summary: '사용자가 입력한 값만 화면 state에 담습니다.',
    steps: [
      { actor: '화면 state', description: '필요한 값만 useState에 담습니다. 일정만 쓰면 `PopupScheduleValue`, 본문만 쓰면 `{ textBlocks, plainText }`면 됩니다.' },
      { actor: '처음 값', description: '팝업 모양이 필요하면 `{ popupType }` 하나로 시작합니다. 제목·본문·문항은 사용자가 입력할 때 추가됩니다.' },
      { actor: '입력하지 않은 항목', description: '입력하지 않은 항목은 state에 넣지 않습니다. 그래야 서버에 보내지 않고, 서버가 기본값을 적용합니다.' },
      { actor: '사용자가 비운 값', description: '사용자가 일부러 비우거나 끈 값(`false`·`0`·빈 문자열)은 그대로 유지합니다.' },
      { actor: '유형 바꾸기', description: '유형을 바꿀 때는 `popupType`만 바꿉니다. 창 크기 같은 기본값은 채우지 않습니다. 예시: `sample/popupSampleData.ts`의 `changeSampleType`.' },
    ],
    parent: ['입력값을 state에 담기', '값을 새로 넣을 때 편집기 key 바꾸기', '팝업 ID·대상 같은 업무 값 정하기'],
  },
  {
    id: 'richtext', scope: 'COMMON', title: '② 서식 본문 입력', summary: '서식이 있는 본문을 입력받습니다.',
    steps: [
      { actor: 'readTextBlocks(value) ?? plainTextToBlocks(plainText)', description: '편집기에 처음 보여 줄 본문을 만듭니다. 서식이 없으면 일반 글자로 보여 줍니다.' },
      { actor: 'PopupRichTextEditor', description: '입력할 때마다 onChange(blocks, plainText)로 서식 본문과 일반 글자를 함께 돌려줍니다.' },
      { actor: 'htmlToBlocks / blocksToPlainText', description: '편집기 HTML을 저장용 서식 본문으로 바꿉니다. 지원하지 않는 서식은 빼고 글자는 남깁니다.' },
      { actor: 'PopupRichBlocks', description: '저장된 서식 본문을 화면에 그립니다.' },
    ],
    parent: ['onChange로 받은 두 값을 함께 저장하기', '본문을 바꿔 넣을 때 편집기 key 바꾸기'],
    notes: ['쓸 수 있는 서식: 굵게·기울임·밑줄·취소선, 색 40가지, 글자 크기, 글꼴(기본 4가지 + registerPopupRichFonts로 등록한 글꼴), 정렬, 들여쓰기.',
      '회사 글꼴을 쓰려면 앱 시작 시 registerPopupRichFonts를 한 번 호출합니다. 저장되는 값은 family(Windows 글꼴 패밀리 이름)이고, 편집기·미리보기는 css(전역 @font-face 별칭)로 그립니다.'],
  },
  {
    id: 'question', scope: 'COMMON', title: '③ 설문·퀴즈 문항 입력', summary: '문항·선택지·정답·통과 점수를 입력받습니다.',
    steps: [
      { actor: 'PopupQuestionEditor', description: '문항을 추가·수정할 때마다 전체 문항 목록을 onChange로 돌려줍니다.' },
      { actor: 'PopupQuizRuleFields + usePopupQuizRule', description: '퀴즈 유형과 기준 개수를 고르면 통과 점수(passingScore)와 퀴즈 유형 코드(quizTypeCode)를 계산합니다.' },
      { actor: 'validatePopupQuestions(questions, quiz, passingScore)', description: '저장 전에 입력 오류를 확인합니다. 오류가 없으면 null을 돌려줍니다.' },
    ],
    parent: ['문항 목록을 state에 담기', '오류가 있으면 저장하지 않고 안내하기'],
    notes: ['입력할 때 오류를 확인할 수 있지만, 실제 저장 가능 여부는 서버에서 확인합니다.'],
  },
  {
    id: 'schedule', scope: 'COMMON', title: '④ 게시 기간·노출 일정 입력', summary: '게시 기간과 노출 요일·시간대를 입력받습니다.',
    steps: [
      { actor: 'PopupScheduleFields(value)', description: '바뀐 항목만 onChange(patch)로 돌려줍니다. showPeriod를 주면 게시 기간도 함께 입력받습니다.' },
      { actor: 'validatePopupSchedule(value) / describeSchedule', description: '저장 전에 시간대 오류를 확인하고, 일정 요약 문구를 만듭니다.' },
    ],
    parent: ['patch를 state에 합치기', '게시 기간을 저장 API 날짜 형식으로 바꾸기'],
    notes: ['실제로 언제 보일지는 서버가 한국 시간으로 판단합니다.'],
  },
  {
    id: 'preview', scope: 'COMMON', title: '⑤ 미리보기', summary: '미리보기에 필요한 기본값만 채워서 보여줍니다.',
    steps: [
      { actor: 'withPreviewFallback(state)', description: '창 크기 같은 미리보기용 기본값을 채운 새 객체를 돌려줍니다. 입력한 값은 변경하지 않습니다.' },
      { actor: 'InlinePopupPreview', description: '화면 옆에 미리보기를 보여 줍니다. onOpenPreview를 주면 "실제 크기로 보기" 버튼이 생깁니다.' },
      { actor: 'PopupPreviewDialog', description: '실제 크기로 띄워 봅니다. 닫으면 미리보기 안에서 고른 답은 지워집니다.' },
      { actor: 'PopupPreview', description: 'WPF 팝업과 같은 모양으로 그립니다.' },
    ],
    parent: ['실제 크기 미리보기 열림 상태 관리하기'],
    notes: ['미리보기에 표시되는 기본값은 실제 저장값과 다를 수 있습니다.'],
  },
  {
    id: 'extract', scope: 'COMMON', title: '⑥ 필요한 항목만 가져와 저장', summary: '저장할 항목만 골라서 저장 API로 보냅니다.',
    steps: [
      { actor: 'pickPopupFields(source, { topLevelKeys?, contentKeys?, questionKeys? })', description: '고른 항목의 값만 가져옵니다. 값은 바꾸지 않습니다.' },
      { actor: '저장 API 형식으로 바꾸기', description: '날짜 형식·항목 이름 등을 저장할 때 사용하는 API 형식에 맞게 바꿉니다.' },
      { actor: '서버', description: '입력하지 않은 항목의 기본값과 최종 적용 여부는 서버에서 결정합니다.' },
    ],
    parent: ['저장 API 형식으로 바꿔 호출하기', '저장 실패 안내하기'],
    notes: ["'다른 화면에서 사용하기' 탭에서 예제 4가지와 실행기를 볼 수 있습니다."],
  },
  // ── 기존 팝업 등록(RgstPop): 기존 팝업 등록 화면에서 사용하는 방식 ──
  {
    id: 'proto-create', scope: 'PROTO', title: 'P1 새 팝업 만들기', summary: '기존 팝업 등록 화면은 기본값이 모두 채워진 값으로 시작합니다.',
    steps: [
      { actor: 'applyPopupDefaultCodes(code0101)', description: '받아 둔 공통코드 0101(팝업 기본값·입력 범위) 목록으로 기본값을 맞춥니다(조회는 화면 쪽 — 폐쇄망은 공통코드 스토어). 없거나 실패하면 파일 기본값(창 560×420·최대 1200×900 등)을 씁니다.' },
      { actor: 'createDefaultPopup(now?)', description: '창 크기·최소·최대, 게시 기간 한 달 등 기본값이 채워진 팝업 값을 만듭니다.' },
      { actor: '등록 화면 state', description: '만든 값을 state에 담고 편집기 key를 새로 만듭니다.' },
      { actor: 'InlinePopupPreview', description: '값이 모두 채워져 있어 그대로 미리보기에 넘깁니다.' },
    ],
    parent: ['팝업 ID 정하기', '활성 여부·대상 그룹 처음 값 정하기'],
  },
  {
    id: 'proto-load', scope: 'PROTO', title: 'P2 불러와서 수정하기', summary: '서버에서 받은 팝업을 편집할 수 있는 값으로 바꿉니다.',
    steps: [
      { actor: 'api.popupAdmin.info({ popupId })', description: '등록 화면이 팝업을 조회합니다.' },
      { actor: 'toEditorPopup(body.popup)', description: '편집에 필요한 값을 정리합니다(표시 순서·정답 비교 방식 등).' },
      { actor: 'usePopupQuizRule(popup, resetKey)', description: '퀴즈면 저장된 퀴즈 유형 코드(quizTypeCode)로 유형을 다시 보여 줍니다. 코드가 없는 기존 데이터는 통과 점수로 추정합니다.' },
    ],
    parent: ['대상 그룹·활성 여부 따로 보관하기', '편집기 key 바꾸기'],
  },
  {
    id: 'proto-template', scope: 'PROTO', title: 'P3 템플릿 불러오기', summary: '다른 팝업 설정을 현재 팝업으로 복사합니다.',
    steps: [
      { actor: 'toEditorPopupFromTemplate(template, currentPopupId)', description: '현재 팝업 ID는 그대로 두고 설정만 복사합니다.' },
    ],
    parent: ['템플릿 목록 보여 주기', '편집기 key 바꾸기'],
  },
  {
    id: 'proto-type', scope: 'PROTO', title: 'P4 유형 바꾸기', summary: '입력값은 두고 유형에 필요한 기본값을 채웁니다.',
    steps: [
      { actor: 'changePopupType(previous, selection)', description: "유형을 바꾸면서 창 크기·완료 비율 같은 기본값을 채웁니다. 'VIDEO_QUIZ'는 퀴즈 + 동영상입니다." },
    ],
    parent: ['유형 선택 화면'],
  },
  {
    id: 'proto-save', scope: 'PROTO', title: 'P5 저장하기', summary: '기존 팝업 등록 화면의 저장 API 형식으로 바꿔 저장합니다.',
    steps: [
      { actor: 'validate* 함수', description: '문항·일정·퀴즈 입력 오류를 확인합니다.' },
      { actor: 'toSaveRequest(popup, active, targetGroups)', description: '유형에 맞는 항목만 남기고, 날짜·URL을 저장 형식으로 바꿉니다.' },
      { actor: 'api.popupAdmin.save(request)', description: '등록 화면이 저장 API를 호출합니다.' },
    ],
    parent: ['저장 API 호출과 결과 안내하기'],
    notes: ['다른 화면은 ⑥ 방식으로 저장합니다.'],
  },
];

const PREVIEW_EXAMPLE = `// 입력한 값만 담습니다. 처음에는 화면에서 정한 popupType 하나면 됩니다.
const [state, setState] = useState<Partial<AdminPopupDetail>>({ popupType: 'TEXT' });
const [open, setOpen] = useState(false);
const [size, setSize] = useState<Size | null>(null);
const preview = withPreviewFallback(state); // 미리보기용 기본값만 채웁니다(state는 그대로)

<InlinePopupPreview popup={preview} onOpenPreview={() => setOpen(true)} onRecommendedSize={setSize} />
<PopupPreviewDialog popup={preview} open={open} onClose={() => setOpen(false)} recommendedSize={size} />`;

export const COMPONENTS: GuideComponent[] = [
  {
    name: 'PopupRichTextEditor', file: 'PopupRichTextEditor.tsx',
    summary: '서식이 있는 글을 입력하는 편집기입니다. 본문·제목·설명·문항·선택지에 씁니다.',
    props: [
      { name: 'label', type: 'string', required: true, description: '입력칸 위 제목' },
      { name: 'initialBlocks', type: 'RichBlock[]', required: true, description: '처음 보여 줄 본문. 처음 한 번만 읽습니다. 바꾸려면 key를 바꿉니다.' },
      { name: 'disabled', type: 'boolean', description: '읽기 전용으로 보여 줍니다.' },
      { name: 'compact', type: 'boolean', description: '툴바를 숨긴 짧은 입력칸입니다. 서식은 우클릭으로 엽니다.' },
      { name: 'inlineLabel', type: 'string', description: 'compact일 때 짧은 표시(선택지 번호 등)·입력칸·서식 버튼을 한 줄에 둡니다.' },
      { name: 'baseFontSize', type: 'number', description: '크기를 지정하지 않은 글자의 기본 크기(px). 생략하면 optionSize 12, compact 14(설명), 그 밖 15(TEXT 본문)로 실제 팝업 기본값과 같습니다. 서식에 지정한 크기가 우선하며 데이터에 저장하지 않습니다.' },
      { name: 'optionSize', type: 'boolean', description: 'compact일 때 설문·퀴즈 선택지 크기(한 줄 높이 32px·기본 글자 12px)로 그립니다. 서식에 지정한 글자 크기는 그대로입니다. 문항 제목·본문에는 쓰지 않습니다.' },
      { name: 'hideToolbar', type: 'boolean', description: '상단 툴바만 숨깁니다. 본문 높이는 그대로이고, 값을 바꿔도 입력 내용이 유지됩니다.' },
      { name: 'hideLabel', type: 'boolean', description: '입력칸 위 라벨 글자를 숨깁니다. 기본값 false. 라벨은 화면 낭독기용 이름으로 계속 씁니다.' },
      { name: 'hideFormatButton', type: 'boolean', description: "'서식' 버튼을 숨깁니다. 기본값 false. 서식은 우클릭·키보드 서식 패널과 상단 툴바(켜져 있으면)로 지정합니다. 라벨도 숨기면 라벨 줄이 없어집니다." },
      { name: 'placeholder', type: 'string', description: '비어 있을 때 안내 문구' },
      { name: 'maxPlainBytes', type: 'number', description: '서식 없는 문자열(plainText)의 UTF-8 바이트 상한. 넘는 편집은 onChange로 보내지 않고 직전 내용·커서로 되돌리며 안내 문구를 띄웁니다(한글 조합은 끝날 때 확인). 생략하면 제한 없음. PopupQuestionEditor가 선택지(퀴즈·설문)에 300을 넘깁니다.' },
    ],
    outputs: [{ name: 'onChange', type: '(blocks: RichBlock[], plainText: string) => void', required: true, description: '입력할 때마다 서식 본문과 일반 글자를 돌려줍니다.' }],
    values: ['TEXT: content.textBlocks + content.plainText', '설문·퀴즈: content.surveyTitleBlocks·descriptionBlocks', 'VIDEO: content.descriptionBlocks(2026-11-24)', '문항: question.titleBlocks·descriptionBlocks, 선택지: option.textBlocks'],
    reuse: ['HTML은 저장하지 않습니다. onChange로 받은 두 값을 함께 저장합니다.', '툴바를 켜고 끄려면 화면의 state를 hideToolbar에 넘깁니다. 입력 내용은 유지됩니다.', '툴바·라벨·서식 버튼을 모두 끄면 서식은 우클릭(또는 키보드)으로만 열려 눈에 띄지 않습니다. 화면에 안내를 두세요.', '편집기를 여러 개 두어도 서로 영향을 주지 않습니다.', 'ckeditor5를 직접 import하지 말고 이 컴포넌트를 쓰세요.'],
    example: `const [body, setBody] = useState<{ textBlocks: RichBlock[]; plainText: string }>({ textBlocks: [], plainText: '' });
<PopupRichTextEditor key={editorKey} label="본문" initialBlocks={body.textBlocks}
  onChange={(textBlocks, plainText) => setBody({ textBlocks, plainText })} />`,
    processes: ['richtext'],
  },
  {
    name: 'PopupRichTextMenu', file: 'PopupRichTextMenu.tsx',
    summary: '우클릭하면 열리는 서식 패널입니다. PopupRichTextEditor 안에서 씁니다.',
    props: [
      { name: 'position', type: 'PopoverPosition | null', required: true, description: '패널을 열 위치. null이면 닫힙니다.' },
      { name: 'state', type: 'FormatState | null', required: true, description: '선택한 글자의 현재 서식' },
    ],
    outputs: [
      { name: 'onApply', type: '(action: FormatAction) => void', required: true, description: '서식을 고르면 호출됩니다(패널은 열린 채로 둡니다).' },
      { name: 'onClose', type: '() => void', required: true, description: 'Esc나 바깥을 누르면 호출됩니다.' },
    ],
    values: ['readFormatState(editor) → FormatState', 'applyFormat(editor, action)'],
    reuse: ['보통은 직접 쓰지 않고 PopupRichTextEditor를 씁니다.'],
    example: `<PopupRichTextMenu position={pos} state={readFormatState(editor)} onApply={(a) => applyFormat(editor, a)} onClose={close} />`,
    processes: ['richtext'],
  },
  {
    name: 'PopupRichBlocks', file: 'PopupRichBlocks.tsx',
    summary: '저장된 서식 본문(RichBlock[])을 화면에 그립니다.',
    props: [
      { name: 'blocks', type: 'RichBlock[]', required: true, description: '그릴 본문' },
      { name: 'trailing', type: 'ReactNode', description: '마지막 줄 끝에 붙일 요소(필수 표시 * 등)' },
      { name: 'id', type: 'string', description: '바깥 요소 id' },
    ],
    outputs: [{ name: '화면', type: 'span', description: '정렬·들여쓰기·글자 서식이 적용된 본문' }],
    values: ['richBlocksOrNull(value): 글자가 있으면 RichBlock[], 없으면 null'],
    reuse: ['HTML을 직접 넣지 않아 서버 값을 그대로 넘겨도 안전합니다.'],
    example: `const blocks = richBlocksOrNull(question.titleBlocks);
{blocks ? <PopupRichBlocks blocks={blocks} trailing={<b>*</b>} /> : question.title}`,
    processes: ['richtext', 'preview'],
  },
  {
    name: 'PopupQuestionEditor', file: 'PopupQuestionEditor.tsx',
    summary: '설문·퀴즈 문항을 입력합니다. 문항 제목·유형·선택지·정답·선택 개수를 다룹니다. 퀴즈는 답안 유형(공통코드 0089), 설문은 응답 유형·레이아웃·응답 수로 입력합니다. 문항은 최대 30개(QUESTION_MAX)입니다. 문항 제목은 설문·퀴즈 모두 서식 편집기로 입력하고, 선택지는 기본 일반 텍스트(여러 줄)로 입력하며 앞에 자동 번호를 붙이지 않습니다.',
    props: [
      { name: 'questions', type: 'PopupQuestion[]', required: true, description: '문항 목록' },
      { name: 'quiz', type: 'boolean', required: true, description: 'true면 퀴즈입니다. 저장하려면 1점짜리 채점 문항이 최소 1개 필요합니다. 비채점 주관식은 총점에서 제외합니다.' },
      { name: 'passingScore', type: 'number | null', description: '퀴즈 통과 점수' },
      { name: 'hidePassingScore', type: 'boolean', description: '통과 점수 입력칸을 숨깁니다.' },
      { name: 'richQuestionText', type: 'boolean', description: '선택지 입력 방식만 정합니다. true면 모든 선택지를 서식 편집기로 입력하고 textBlocks를 저장합니다. 기본 false(선택지는 일반 텍스트 입력). 문항 제목은 이 값·quiz와 무관하게 항상 서식 편집기입니다.' },
      { name: 'maxQuestions', type: 'number', description: '최대 문항 수(1 이상 정수). 기본 30(QUESTION_MAX). 저장 전 validatePopupQuestions에도 같은 값을 넘깁니다.' },
      { name: 'answerTypeOptions', type: 'PopupCodeOption[]', description: '공통코드 0089 조회 결과. loadPopupQuestionCodes(api.clCode.search)의 answerTypes를 넘깁니다. DB에 0089 코드가 있어야 하며 없으면 빈 배열이 됩니다. 생략하면 샘플용 목록, 빈 배열이면 변경을 막습니다.' },
    ],
    outputs: [
      { name: 'onChange', type: '(questions: PopupQuestion[]) => void', required: true, description: '바뀐 문항 목록 전체' },
      { name: 'onPassingScoreChange', type: '(score: number | null) => void', required: true, description: '통과 점수 입력' },
    ],
    values: ['questions(PopupQuestion[])', 'passingScore(퀴즈)', '설문 복수 선택의 minSelections·maxSelections(비우면 제한 없음)'],
    reuse: ['저장 전에 validatePopupQuestions(questions, quiz, passingScore, maxQuestions?)로 입력 오류를 확인합니다. 최대 문항 수(기본 30)를 넘는 문항도 여기서 막습니다.', '퀴즈 선택지는 UTF-8 300 Byte(한글 약 100자)까지만 입력됩니다(DB VARCHAR2(300 BYTE)). 넘는 입력·붙여넣기는 반영하지 않고, 이미 넘은 기존 값은 그대로 보여 주며 줄이는 편집만 받고 validatePopupQuestions가 저장을 막습니다. 설문 선택지도 같은 기준이며(2026-11-11), 문항 제목은 이 제한이 없습니다.', '새 문항 ID는 음수 임시 값입니다. 저장하면 서버가 번호를 줍니다.',
      '일반 입력칸에서 고친 선택지는 textBlocks가 null이 됩니다. 열기만 한 문항의 서식은 그대로 둡니다. 문항 제목은 설문·퀴즈, OX 여부와 무관하게 서식 편집기를 쓰며, richQuestionText로 모든 선택지도 서식 편집기로 바꿀 수 있습니다.'],
    example: `const [questions, setQuestions] = useState<PopupQuestion[]>([]);
const [passingScore, setPassingScore] = useState<number | null>(null);
<PopupQuestionEditor questions={questions} quiz passingScore={passingScore}
  onChange={setQuestions} onPassingScoreChange={setPassingScore} />`,
    processes: ['question'],
  },
  {
    name: 'PopupQuizRuleFields', file: 'PopupQuizRuleFields.tsx',
    summary: '퀴즈 유형(공통코드 0090: 참여형·만점형·컷트라인형)과 기준 개수를 입력합니다.',
    props: [
      { name: 'questionCount', type: 'number', required: true, description: '채점 문항 수' },
      { name: 'rule', type: "QuizRule('' | 'FULL' | 'CUTOFF' | 'PARTICIPATION')", required: true, description: '고른 퀴즈 유형' },
      { name: 'count', type: 'number', required: true, description: '기준 개수(참여형·컷트라인형, 1~채점 문항 수). 참여형은 통계용 합격 기준이라 미달이어도 제출하면 완료됩니다.' },
      { name: 'passingScore', type: 'number | null', description: '계산된 통과 점수(안내용)' },
      { name: 'options', type: 'PopupCodeOption[]', description: '공통코드 0090 조회 결과. loadPopupQuestionCodes(api.clCode.search)의 quizTypes를 넘깁니다. DB에 0090 코드가 있어야 하며 없으면 빈 배열이 됩니다. 생략하면 샘플용 목록, 빈 배열이면 선택을 막습니다.' },
      { name: 'className / titlePrefix', type: 'string / ReactNode', description: '퍼블리싱 클래스·제목 앞 표시' },
    ],
    outputs: [
      { name: 'onRuleChange', type: '(rule: QuizRule) => void', required: true, description: '유형을 고르면 호출됩니다.' },
      { name: 'onCountChange', type: '(count: number) => void', required: true, description: '개수를 입력하면 호출됩니다.' },
    ],
    values: ['usePopupQuizRule(target, resetKey) → { rule, count, setRule, setCount, effective, error }', '저장할 통과 점수는 effective.passingScore, 퀴즈 유형 코드는 effective.quizTypeCode(00 참여형·01 만점형·02 컷트라인형)입니다.'],
    reuse: ['입력칸만 그립니다. 점수 계산은 usePopupQuizRule이 합니다.'],
    example: `const quizRule = usePopupQuizRule(popup, resetKey);
<PopupQuizRuleFields questionCount={popup.questions.length} rule={quizRule.rule} count={quizRule.count}
  passingScore={quizRule.effective?.passingScore} onRuleChange={quizRule.setRule} onCountChange={quizRule.setCount} />`,
    processes: ['question'],
  },
  {
    name: 'PopupNumberField', file: 'PopupNumberField.tsx',
    summary: '숫자 입력칸입니다. 입력 중 글자를 따로 들고 있어 마지막 자리까지 지울 수 있고, 빈 칸 처리 방식을 고릅니다.',
    props: [
      { name: 'value', type: 'number | null | undefined', required: true, description: '저장된 값' },
      { name: 'empty', type: "'commit' | 'onBlur' | 'keep'", description: "빈 칸 처리. commit(기본) 비우는 즉시 null · onBlur 입력을 마칠 때 null · keep 반영하지 않고 이전 값으로 되돌림" },
      { name: 'integer', type: 'boolean', description: '정수만 받기(기본 false). 소수점·지수 키(. , e E + -)를 막고, 붙여 넣은 소수는 반영하지 않습니다. 창 크기·우선순위·개수 칸에 씁니다.' },
      { name: '그 밖의 TextField props', type: 'TextFieldProps', description: 'label·size·sx·slotProps 등(type·value·onChange·onBlur 제외)' },
    ],
    outputs: [
      { name: 'onChange', type: '(value: number | null) => void', required: true, description: '숫자로 읽히면 바로 호출합니다. 범위 보정은 부모가 합니다.' },
    ],
    values: ['입력 중에는 입력한 글자를, 입력을 마치면 저장된 값을 보여 줍니다.'],
    reuse: ['Number(e.target.value)를 바로 넣으면 빈 칸이 0이 되어 마지막 자리가 지워지지 않습니다. 필수 숫자는 keep, 비우면 다른 값으로 채워지는 칸(이미지 너비 등)은 onBlur를 씁니다.', '정수 칸은 integer를 켜고, 저장 검사에서도 Number.isInteger로 한 번 더 확인합니다(불러온 값 대비).'],
    example: `<PopupNumberField integer label="표시 우선순위" value={popup.displayOrder} empty="keep"
  onChange={(value) => { if (value != null) update('displayOrder', value); }} />`,
    processes: ['state'],
  },
  {
    name: 'PopupScheduleFields', file: 'PopupScheduleFields.tsx',
    summary: '게시 기간과 노출 요일·시간대를 입력합니다.',
    props: [
      { name: 'value', type: 'PopupScheduleValue { periodMode, repeatDayOfWeek?, displayTimes?, displayStartAt?, displayEndAt? }', description: '현재 일정 값. 팝업 값 전체가 없어도 됩니다.' },
      { name: 'popup', type: 'PopupScheduleValue', description: '예전 이름입니다. 새 코드는 value를 쓰세요.' },
      { name: 'showPeriod', type: 'boolean', description: '게시 기간(시작·종료) 입력칸도 보여 줍니다.' },
    ],
    outputs: [{ name: 'onChange', type: '(patch: Partial<PopupScheduleValue>) => void', required: true, description: '바뀐 항목만 돌려줍니다. 게시 기간은 입력칸 글자 그대로입니다.' }],
    values: ['periodMode: FIXED(항상) / SCHEDULE(요일·시간 지정)', 'repeatDayOfWeek: 요일 번호(1=월, 쉼표로 구분)', 'displayTimes: [{ startTime, endTime }]', 'displayStartAt·displayEndAt: showPeriod일 때 게시 기간'],
    reuse: ['저장 전에 validatePopupSchedule(value)로 오류를 확인합니다. 요약 문구는 describeSchedule로 만듭니다.'],
    example: `const [schedule, setSchedule] = useState<PopupScheduleValue>({ periodMode: 'FIXED' });
<PopupScheduleFields value={schedule} showPeriod onChange={(patch) => setSchedule((p) => ({ ...p, ...patch }))} />`,
    processes: ['schedule'],
  },
  {
    name: 'InlinePopupPreview', file: 'InlinePopupPreview.tsx',
    summary: '화면 옆에 놓는 미리보기입니다. "실제 크기로 보기" 버튼을 붙일 수 있습니다.',
    props: [
      { name: 'popup', type: 'AdminPopupDetail', required: true, description: '미리 볼 값. withPreviewFallback(state)로 만들어 넘깁니다.' },
      { name: 'title', type: 'string', description: "제목. 기본값 '팝업 미리보기'" },
      { name: 'showPlaceholders', type: 'boolean', description: '값이 없는 자리의 예시 문구·영상 영역 안내 문구 표시. 기본값 false(실제 팝업처럼 비움)' },
    ],
    outputs: [
      { name: 'onOpenPreview', type: '() => void', description: '주면 "실제 크기로 보기" 버튼이 생깁니다.' },
      { name: 'onRecommendedSize', type: '(size: Size | null) => void', description: '이미지 팝업에 맞는 창 크기를 알려 줍니다.' },
    ],
    values: ['popup 전체(값을 바꾸지 않음)'],
    reuse: ['API를 호출하지 않습니다.', 'state에 기본값을 넣지 말고, 넘길 때만 withPreviewFallback을 쓰세요.'],
    example: PREVIEW_EXAMPLE,
    processes: ['preview'],
  },
  {
    name: 'PopupPreviewDialog', file: 'PopupPreviewDialog.tsx',
    summary: '실제 크기로 띄워 보는 미리보기 창입니다. 상단에서 기준 화면(해상도)·배율을 골라 그 화면에서 WPF와 같은 크기·위치로 봅니다. 위치·배경 어둡게 처리도 WPF와 같습니다. 표시 모드는 화면 비율 확인(기본, 가상 화면 전체를 가로·세로 각각 확대·축소해 브라우저를 꽉 채움)과 레이아웃 확인(실제 크기 1:1) 두 가지입니다.',
    props: [
      { name: 'popup', type: 'AdminPopupDetail', required: true, description: '미리 볼 값. withPreviewFallback(state)로 만들어 넘깁니다.' },
      { name: 'open', type: 'boolean', required: true, description: '열림 여부' },
      { name: 'recommendedSize', type: 'Size | null', description: '(호환용, 쓰지 않음) 예전에 옆 미리보기의 이미지 창 크기를 넘기던 값. 지금은 선택한 기준 화면으로 다시 계산합니다' },
      { name: 'showPlaceholders', type: 'boolean', description: '값이 없는 자리의 예시 문구·영상 영역 안내 문구 표시. 기본값 false' },
    ],
    outputs: [{ name: 'onClose', type: '() => void', required: true, description: '닫기 버튼·Esc를 누르면 호출됩니다.' }],
    values: ['popup 전체(값을 바꾸지 않음)', '기준 화면: 해상도 13종 × 배율 100·125·150·175%. 내 모니터와 같은 항목에 * 표시, 처음 선택', '크기·위치: 작업 영역(해상도 ÷ 배율, 작업 표시줄 40 제외) 기준', '표시 모드: 화면 비율 확인(기본, 같은 배치를 가로·세로 각각 확대·축소해 브라우저를 꽉 채움. 예: 2560 모니터에서 1920×1080도 화면 전체, 브라우저 비율이 다르면 그만큼 늘어나 보임) / 레이아웃 확인(1:1 — 브라우저보다 크면 스크롤). 닫으면 화면 비율 확인으로 돌아갑니다', '브라우저 전체 화면: 열 때 자동 요청, Esc 한 번에 전체 화면과 미리보기가 함께 닫힘, 막히면 \'전체 화면\' 버튼', '안내 문구: 현재 모드·해상도·배율과 "실제 모니터 크기·확대 설정에 따라 표시 크기가 다를 수 있음"'],
    reuse: ['미리보기 안에서 고른 답·기준 화면 선택은 닫아도 저장 값에 들어가지 않습니다.'],
    example: PREVIEW_EXAMPLE,
    processes: ['preview'],
  },
  {
    name: 'PopupPreview', file: 'PopupPreview.tsx',
    summary: 'WPF 팝업과 같은 모양(헤더·본문·하단 버튼)으로 그리는 기본 미리보기입니다.',
    props: [
      { name: 'popup', type: 'AdminPopupDetail', required: true, description: '미리 볼 값. withPreviewFallback(state)로 만들어 넘깁니다.' },
      { name: 'showBackground', type: 'boolean', description: '바깥 배경까지 그릴지. 기본값 true' },
      { name: 'showPlaceholders', type: 'boolean', description: '값이 없는 자리의 예시 문구·영상 영역 안내 문구 표시. 기본값 false' },
      { name: 'workArea', type: 'Size', description: '이미지 권장 창 크기를 계산할 작업 영역. 없으면 현재 모니터 작업 영역' },
    ],
    outputs: [
      { name: 'onClose', type: '() => void', description: '하단 버튼으로 닫을 때 호출됩니다.' },
      { name: 'onRecommendedSize', type: '(size: Size | null) => void', description: '이미지 팝업에 맞는 창 크기를 알려 줍니다(값이 바뀔 때만).' },
    ],
    values: ['헤더: 검은 배경·흰 제목·고정 로고', "하단 버튼: CLOSE '확인', LINK_AND_CLOSE '바로가기', 설문·퀴즈 '제출'"],
    reuse: ['보통은 InlinePopupPreview나 PopupPreviewDialog를 씁니다. 다른 배치가 필요할 때만 직접 씁니다.'],
    example: `<PopupPreview popup={withPreviewFallback(state)} showBackground={false} />`,
    processes: ['preview'],
  },
];

export const FUNCTIONS: GuideFunction[] = [
  // 공통 사용
  { name: 'pickPopupFields', scope: 'COMMON', file: 'popupEditorTransform.ts', input: 'popup, { topLevelKeys?, contentKeys?, questionKeys? }', output: '{ ...고른 항목, content?, questions? }', description: '고른 항목의 값만 가져옵니다. 값은 바꾸지 않고, 입력하지 않은 항목은 결과에 없습니다.' },
  { name: 'withPreviewFallback', scope: 'COMMON', file: 'popupPreviewFallback.ts', input: 'state: Partial<AdminPopupDetail>', output: 'AdminPopupDetail(미리보기용)', description: '미리보기에 필요한 기본값(POPUP_DEFAULTS, 공통코드 0101을 적용했으면 그 값)만 채워서 돌려줍니다. 입력한 값은 변경하지 않습니다. 저장에는 쓰지 않습니다.' },
  { name: 'POPUP_DEFAULTS', scope: 'COMMON', file: 'popupDefaults.ts', input: '-', output: '{ window, chrome, overlay, video }', description: '웹이 쓰는 팝업 기본값(창 560×420·비율 0.7×0.75·최소 300·최대 1200×900, 헤더·푸터 표시, 배경 어둡기 0.45, 음량 0.7, 동영상+퀴즈 완료 0.8)을 한곳에 둡니다. 미리보기 대체값·신규 초기값이 이 값을 읽습니다. 나중에 서버(공통코드)가 정하면 이 파일만 바꿉니다.' },
  { name: 'applyPopupDefaultCodes', scope: 'COMMON', file: 'popupDefaults.ts', input: 'codes: {code, codeNm}[] (공통코드 0101 목록 — 폐쇄망 useCommonCodeStore의 code0101)', output: '{ applied, ignored }', description: '공통코드 0101(팝업 기본값·입력 범위)로 POPUP_DEFAULTS·POPUP_INPUT_RANGES를 덮어씁니다. 범위는 계약 범위(POPUP_CONTRACT_RANGES) 안에서만 좁히고, 숫자 아닌 값·범위 밖 값·최소 > 최대는 무시합니다. 매번 파일 값에서 다시 시작합니다.' },
  { name: 'POPUP_INPUT_RANGES / POPUP_CONTRACT_RANGES', scope: 'COMMON', file: 'popupDefaults.ts', input: '-', output: '{ size, ratio, font, overlay, volume, completion, hideDays }', description: '화면 입력 허용 범위(코드로 좁힌 값)와 서버·WPF 계약 범위(창 300 이상, 비율 0.1~1, 글자 10~40, 0~1, 숨김 1~3650)입니다. 입력칸 min/max와 저장 전 검사에 씁니다.' },
  { name: 'contentValue', scope: 'COMMON', file: 'popupEditorTransform.ts', input: 'popup, key', output: 'string', description: 'content 값을 입력칸에 넣을 글자로 바꿉니다(없으면 "").' },
  { name: 'toDateTimeLocal', scope: 'COMMON', file: 'popupEditorTransform.ts', input: 'value: PopupDateValue', output: 'string', description: '서버 날짜를 날짜·시간 입력칸 형식으로 바꿉니다.' },
  { name: 'describeSchedule / parseWeekdays', scope: 'COMMON', file: 'popupEditorTransform.ts', input: 'periodMode, repeatDayOfWeek, displayTimes', output: 'string / number[]', description: '노출 일정 요약 문구를 만들고, 요일 번호를 읽습니다.' },
  { name: 'htmlToBlocks / blocksToHtml', scope: 'COMMON', file: 'popupRichText.ts', input: 'html / RichBlock[]', output: 'RichBlock[] / html', description: '편집기 HTML과 저장용 서식 본문을 서로 바꿉니다.' },
  { name: 'blocksToPlainText / plainTextToBlocks', scope: 'COMMON', file: 'popupRichText.ts', input: 'RichBlock[] / string', output: 'string / RichBlock[]', description: '서식 본문과 일반 글자를 서로 바꿉니다.' },
  { name: 'registerPopupRichFonts', scope: 'COMMON', file: 'popupRichText.ts', input: '{ family, css?, faces?, label? }[]', output: 'RichFontOption[](실제 등록된 글꼴)', description: '회사 글꼴을 편집기·서식 패널·미리보기 선택지에 추가합니다. 앱 시작 시 한 번 호출하고, 호출할 때마다 목록을 바꿉니다. family = 저장·WPF 전달 값(Windows 글꼴 패밀리 이름), label = 선택지 이름(없으면 family). 웹 표시는 css(전역 @font-face 별칭) 또는 faces({ regular, bold? } = 일반·굵게에 쓸 실제 서체 이름) 중 하나로 정합니다. faces를 쓰면 팝업 전용 @font-face를 만들어 WPF가 고르는 Regular·Bold와 같은 서체로 그립니다(전역 별칭이 굵기마다 다른 디자인을 섞거나 400이 없을 때 사용). 이름 형식이 틀리거나 기본 4종(Malgun Gothic·Gulim·Dotum·Batang)과 같은 family·중복 family·빈 css/틀린 faces는 빠집니다.' },
  { name: 'richFonts', scope: 'COMMON', file: 'popupRichText.ts', input: 'extra?: unknown[](본문에 있는 글꼴 값)', output: 'RichFontOption[]', description: '현재 글꼴 선택지(기본 4종 + 등록 글꼴)를 돌려줍니다. extra에 등록되지 않은 이름이 있으면 "이름 (미등록)"으로 덧붙여, 다시 편집해도 값이 지워지지 않습니다.' },
  { name: 'isRichFontName', scope: 'COMMON', file: 'popupRichText.ts', input: 'value: unknown', output: 'boolean', description: '글꼴 이름 형식을 확인합니다. 1~64자, 앞뒤 공백 없음, 제어 문자와 , ; : \' " \\ / < > { } ( ) # & = ? * | 제외. 서버·WPF와 같은 규칙이며 PC 설치 여부는 확인하지 않습니다.' },
  { name: 'readTextBlocks', scope: 'COMMON', file: 'popupRichText.ts', input: 'value: unknown', output: 'RichBlock[] | null', description: '서버 값을 서식 본문으로 읽습니다. 형식이 맞지 않으면 null입니다.' },
  { name: 'readQuizRule / withQuizRule / validateQuizRule / quizRequiresPassing', scope: 'COMMON', file: 'popupQuizRule.ts', input: '{ popupType, questions, passingScore?, quizTypeCode? }, rule, count', output: '{ rule, count } / 같은 타입 / string | null / boolean | null', description: '퀴즈 유형으로 통과 점수·퀴즈 유형 코드를 계산하고 입력 오류를 확인합니다. quizRequiresPassing은 미리보기용 합격 필요 여부(참여형 false)입니다.' },
  { name: 'validatePopupQuestions', scope: 'COMMON', file: 'PopupQuestionEditor.tsx', input: 'questions, quiz, passingScore?, maxQuestions?(기본 30)', output: 'string | null', description: '문항 입력 오류를 확인합니다. 선택지(퀴즈·설문) UTF-8 300 Byte 초과도 막습니다.' },
  { name: 'richBlocksOrNull', scope: 'COMMON', file: 'PopupRichBlocks.tsx', input: 'value: unknown(titleBlocks·textBlocks 등)', output: 'RichBlock[] | null', description: '서식 값이 유효하고 글자가 있으면 문단 배열, 아니면 null(일반 문자열로 표시)입니다. 저장 전 서식 블록 정리와 표시 분기에 씁니다.' },
  { name: 'POPUP_TYPE_LABELS', scope: 'COMMON', file: 'popupCommon.ts', input: '(상수)', output: 'Record<PopupType, string>', description: '팝업 유형의 한국어 이름입니다. 선언 순서가 선택 목록 순서라 목록·유형 선택·템플릿 화면에서 그대로 씁니다.' },
  { name: 'FONT_SIZE_MIN / FONT_SIZE_MAX', scope: 'COMMON', file: 'popupCommon.ts', input: '(상수)', output: 'number(10 / 40)', description: '헤더·본문·푸터 글자 크기 입력 범위(px)입니다. 서버·WPF와 같은 값이라 입력칸 min·max와 저장 전 확인에 씁니다.' },
  { name: 'POPUP_MIN_WINDOW_SIZE', scope: 'COMMON', file: 'popupCommon.ts', input: '(상수)', output: 'number(300)', description: '팝업 창 너비·높이의 하한(px)입니다. 서버·WPF와 같은 값입니다(WPF는 DIP 기준).' },
  { name: 'popupDateMillis', scope: 'COMMON', file: 'popupCommon.ts', input: 'value: PopupDateValue(ISO 문자열·epoch 초·밀리초)', output: 'number(epoch 밀리초, 해석 불가면 NaN)', description: '서버 일시를 형식과 관계없이 밀리초로 바꿉니다. 목록 정렬·게시 기간 비교에 씁니다.' },
  { name: 'isSubmitPopupType', scope: 'COMMON', file: 'popupEditorTransform.ts', input: 'popupType: string', output: 'boolean', description: '설문·퀴즈처럼 푸터가 제출 버튼으로 고정되는 유형인지 확인합니다. 푸터 동작을 SUBMIT으로 고정하거나 푸터 버튼 입력칸을 숨길 때 씁니다.' },
  { name: 'withDefaultAnswerMatchMode', scope: 'COMMON', file: 'popupEditorTransform.ts', input: 'questions: PopupQuestion[]', output: 'PopupQuestion[]', description: "주관식 문항의 비어 있는 정답 비교 방식을 'EXACT'로 채웁니다. 서버가 퀴즈 주관식에 값을 요구하므로 서버 응답·템플릿·설문→퀴즈 전환으로 null이 들어올 때 씁니다." },
  { name: 'normalizeImageSizeMode', scope: 'COMMON', file: 'popupEditorTransform.ts', input: 'value: unknown', output: "'ADAPTIVE' | 'FIT_TO_IMAGE'", description: '이미지 크기 모드를 대문자로 맞추고 허용 값이 아니면 ADAPTIVE로 바꿉니다(ORIGINAL은 2026-11-22 삭제).' },
  { name: 'loadPopupQuestionCodes', scope: 'COMMON', file: 'popupQuestionCodes.ts', input: 'search: PopupCodeSearch(예: api.clCode.search)', output: 'Promise<{ answerTypes, quizTypes }>', description: '공통코드 0089(답안 유형)·0090(퀴즈 유형)을 조회해 PopupQuestionEditor answerTypeOptions·PopupQuizRuleFields options로 넘길 목록을 만듭니다. 조회 실패 그룹은 빈 배열입니다.' },
  { name: 'usePopupQuizRule', scope: 'COMMON', file: 'popupQuizRule.ts', input: 'popup, resetKey: number', output: '{ rule, count, setRule, setCount, effective, error }', description: '퀴즈 유형·기준 개수를 화면 상태로 관리하는 hook입니다. 저장에는 effective(통과 점수·퀴즈 유형 코드 반영)를 쓰고 error가 있으면 막습니다. 신규·불러오기·템플릿 적용 때 resetKey를 바꿉니다.' },
  { name: 'isScoredQuizQuestion / scoredQuestionCount', scope: 'COMMON', file: 'popupQuizRule.ts', input: 'question / questions', output: 'boolean / number', description: '채점 문항(isScored=true)인지, 채점 문항이 몇 개인지 셉니다. 만점은 채점 문항 수(문항당 1점)이고 비채점 주관식은 빠집니다.' },
  { name: 'QUIZ_QUESTION_SCORE / SCORED_QUESTION_REQUIRED', scope: 'COMMON', file: 'popupQuizRule.ts', input: '(상수)', output: 'number(1) / string', description: '채점 문항당 배점(1점)과 채점 문항이 없을 때의 안내 문구입니다. 퀴즈·영상 퀴즈는 채점 문항이 한 개 이상 있어야 저장됩니다.' },
  { name: 'QUESTION_MAX', scope: 'COMMON', file: 'PopupQuestionEditor.tsx', input: '(상수)', output: 'number(30)', description: '설문·퀴즈 최대 문항 수 기본값입니다. PopupQuestionEditor maxQuestions·validatePopupQuestions에 다른 값을 넘기지 않으면 이 값을 씁니다.' },
  { name: 'applyVideoFixedDescription / stripVideoFixedDescription', scope: 'COMMON', file: 'videoFixedDescription.ts', input: 'popup(popupType, content)', output: '같은 타입(새 객체)', description: '동영상·동영상+퀴즈 설명 맨 앞에 고정 안내 문구를 오른쪽 정렬 문단으로 붙이거나(미리보기·저장 값), 불러온 값에서 뗍니다(에디터 표시). 여러 번 붙여도 하나만 남고 다른 유형은 그대로입니다.' },
  { name: 'VIDEO_FIXED_DESCRIPTION', scope: 'COMMON', file: 'videoFixedDescription.ts', input: '(상수)', output: 'string', description: '동영상 고정 안내 문구입니다. 바꾸면 이전 문구를 PREVIOUS_VIDEO_FIXED_DESCRIPTIONS에 넣어 기존 데이터도 떼어 냅니다.' },
  { name: 'adaptiveWindowForImage', scope: 'COMMON', file: 'imagePreviewLayout.ts', input: 'popup, natural: Size, width?: number | null', output: '{ window, image, limited, cappedByMaximum } | null', description: '이미지 ADAPTIVE(창 우선)에서 이미지 바깥 띠가 생기지 않는 창 크기를 구합니다. 가로를 주면 세로를 계산하고, 가로가 원본보다 크면 원본 기준으로 줄이고 limited=true입니다. 결과가 창 최대 크기(maximumWidth/Height)를 넘으면 띠가 생기지 않게 가로·세로를 함께 줄이고 cappedByMaximum=true입니다.' },
  { name: 'useNaturalImageSize', scope: 'COMMON', file: 'useNaturalImageSize.ts', input: 'url', output: 'Size | null', description: '이미지 원본 크기를 읽는 hook입니다. 주소가 없거나 읽는 중·실패면 null입니다.' },
  { name: 'validatePopupSchedule', scope: 'COMMON', file: 'PopupScheduleFields.tsx', input: 'value: PopupScheduleValue', output: 'string | null', description: '노출 시간대 입력 오류를 확인합니다.' },
  { name: 'popupFontSize / popupMinimumSize', scope: 'COMMON', file: 'popupCommon.ts', input: 'popup, key', output: 'number | null / { width, height }', description: '글자 크기(10~40)와 최소 창 크기(300)를 읽습니다.' },
  { name: 'popupMaximumSize / popupWindowBounds', scope: 'COMMON', file: 'popupCommon.ts', input: 'popup / popup, workArea: Size', output: '{ width, height } / { minimum, maximum }', description: '설정 최대 창 크기(최소 이상으로 보정)와, 설정 최소·최대를 하한 300·상한 작업 영역 90% 사이에서 반영한 실제 창 범위를 구합니다(WPF와 같은 규칙, IMAGE·RATIO 포함).' },
  // 기존 팝업 등록(RgstPop)
  { name: 'createDefaultPopup', scope: 'PROTO', file: 'popupEditorTransform.ts', input: 'now?: Date', output: 'AdminPopupDetail', description: '기본값이 모두 채워진 새 팝업 값을 만듭니다. 창 크기·최소·최대·비율 등은 POPUP_DEFAULTS(공통코드 0101 반영)에서 읽습니다. 다른 화면의 state에는 쓰지 않습니다.' },
  { name: 'toEditorPopup', scope: 'PROTO', file: 'popupEditorTransform.ts', input: 'loaded: AdminPopupDetail', output: 'AdminPopupDetail', description: '서버에서 받은 팝업을 편집할 값으로 바꿉니다.' },
  { name: 'toEditorPopupFromTemplate', scope: 'PROTO', file: 'popupEditorTransform.ts', input: 'template, currentPopupId', output: 'AdminPopupDetail', description: '템플릿 설정을 현재 팝업으로 복사합니다.' },
  { name: 'changePopupType', scope: 'PROTO', file: 'popupEditorTransform.ts', input: "previous, selection(PopupType | 'VIDEO_QUIZ')", output: 'AdminPopupDetail', description: '유형을 바꾸면서 필요한 기본값을 채웁니다.' },
  { name: 'toSaveRequestPopup', scope: 'PROTO', file: 'popupEditorTransform.ts', input: 'popup: AdminPopupDetail', output: 'AdminPopupDetail', description: '저장할 팝업 값을 만듭니다(유형에 맞는 항목만, 날짜·URL 형식 정리).' },
  { name: 'toSaveRequest', scope: 'PROTO', file: 'popupEditorTransform.ts', input: 'popup, active, targetGroups', output: 'PopupSaveRequest', description: '기존 팝업 등록 화면의 저장 API 요청을 만듭니다.' },
  { name: 'COMMON_CONTENT_KEYS / CONTENT_KEYS_BY_TYPE', scope: 'PROTO', file: 'popupEditorTransform.ts', input: '(상수)', output: 'string[] / Record<유형, string[]>', description: '기존 팝업 등록 화면이 저장할 때 남기는 content 항목 목록입니다.' },
];
