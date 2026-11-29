import type { AdminPopupDetail, PopupDateValue, PopupType } from '@local/domain';

/**
 * POL-07-01 : 부모의 데이터 소유
 * ■ 팝업 유형 표시 이름
 * - in : 없음
 * - out: Record<PopupType, string> 유형별 한국어 이름
 * - 목록·편집기·템플릿 불러오기에서 함께 쓰는 유형 이름이다. 선언 순서가 선택 목록 순서다.
 */
export const POPUP_TYPE_LABELS: Record<PopupType, string> = {
  TEXT: '텍스트',
  IMAGE: '이미지',
  VIDEO: '영상',
  SURVEY: '설문',
  QUIZ: '퀴즈',
};

/**
 * POL-11-03 : 시간 경계
 * ■ 서버 일시 → epoch 밀리초
 * - in : value(PopupDateValue) ISO 문자열 또는 epoch 초·밀리초
 * - out: number epoch 밀리초. 해석할 수 없으면 NaN
 * - 서버 일시를 받아 형식(문자열·초·밀리초)에 관계없이 epoch 밀리초로 바꾼다.
 */
export function popupDateMillis(value: PopupDateValue): number {
  return new Date(typeof value === 'number' && value < 1_000_000_000_000 ? value * 1000 : value).getTime();
}

/**
 * POL-01-01 : 공통 옵션의 위치
 * ■ 폰트 크기 범위(px)
 * - in : 없음
 * - out: FONT_SIZE_MIN(10) · FONT_SIZE_MAX(40) · PopupFontSizeKey(폰트 크기 content 키)
 * - Header/본문/Footer 폰트 크기의 허용 범위다. 서버 PopupService.validateFontSizeOptions·WPF PopupOptions.FontSizeMin/Max와 같다.
 */
export const FONT_SIZE_MIN = 10;
export const FONT_SIZE_MAX = 40;
export type PopupFontSizeKey = 'headerFontSize' | 'bodyFontSize' | 'footerFontSize';

/**
 * POL-01-02 : 기본값의 적용
 * ■ 영역별 기본 글자 크기(px) — WPF XAML 기본값과 같다(2026-11-17).
 * - 값이 없는 영역은 상위 CSS(테마 body1·Dialog·CKEditor 기본값) 상속에 맡기지 않고 이 값을 명시한다.
 * - header 17(PopupTitleText) · footer 14(푸터 버튼·체크박스) · textBody 15(TEXT BodyTextStyle)
 *   imageDescription 14 · videoDescription 14 · surveyDescription 14(설문 콘텐츠 설명)
 *   questionTitle 16 · questionDescription 13 · option 12(선택지 = 설문 본문 14 - 2) · surveyBody 14(주관식)
 * - bodyFontSize·headerFontSize·footerFontSize가 있으면 그 값(설문은 SurveyPreview 매핑)이 우선한다.
 */
/**
 * POL-08-01 : 공통 렌더러
 * ■ TEXT 본문 줄 높이(2026-11-30, TODO61-23 글꼴 렌더링 측정)
 * - in : fontSize(number) TEXT 본문 크기(bodyFontSize, 기본 15)
 * - out: number 줄 높이(px) = round(크기 × 1.6). 기본 15 → 24
 * - WPF TextPopupView.ApplyBodyFontSize·BodyTextStyle(LineHeight 24)와 같은 규칙이다. 일반 본문·서식 본문·하단 설명에 쓴다.
 *   측정(measure-text-wrap-61) 전 웹은 테마 body1 줄 높이(1.5 = 22.5)를 써서 줄마다 1.5px씩 짧았다.
 */
export const textBodyLineHeight = (fontSize: number) => Math.round(fontSize * 1.6);

export const POPUP_DEFAULT_FONT_SIZES = {
  header: 17,
  footer: 14,
  textBody: 15,
  imageDescription: 14,
  videoDescription: 14,
  surveyDescription: 14,
  questionTitle: 16,
  questionDescription: 13,
  option: 12,
  surveyBody: 14,
} as const;

/**
 * POL-01-01 : 공통 옵션의 위치
 * ■ 폰트 크기 읽기
 * - in : popup(AdminPopupDetail) 편집값 · key(PopupFontSizeKey) 폰트 크기 키
 * - out: number | null 10~40으로 보정한 크기. 없거나 숫자가 아니면 null(기본 크기)
 * - 편집값과 키를 받아 content의 폰트 크기를 허용 범위로 보정해 읽는다.
 */
export function popupFontSize(popup: AdminPopupDetail, key: PopupFontSizeKey): number | null {
  const value = popup.content[key];
  if (value == null || value === '') return null;
  const number = Number(value);
  return Number.isFinite(number) ? Math.max(FONT_SIZE_MIN, Math.min(FONT_SIZE_MAX, number)) : null;
}

/**
 * POL-01-03 : 최소 크기
 * ■ 팝업 창 최소 크기(px)
 * - in : 없음
 * - out: number 300
 * - 팝업 창 너비·높이의 하한이다. 서버 PopupService.POPUP_MIN_WINDOW_SIZE·WPF PopupOptions.MinWindowSize와 같다.
 * 관리자 미리보기는 CSS px, WPF는 논리 단위(DIP) 기준이라 DPI 배율에 따라 실제 물리 픽셀 수는 다를 수 있다. */
export const POPUP_MIN_WINDOW_SIZE = 300;

/**
 * POL-01-03 : 최소 크기
 * ■ 창 최소 크기 계산
 * - in : popup(minimumWidth·minimumHeight) 저장된 최소 크기
 * - out: { width, height } 300 하한을 적용한 최소 크기
 * - 저장된 최소 크기를 받아 300 하한을 적용한다(기존 저장 데이터 방어, WPF RequestedMinimumWidth/Height와 같다).
 */
export function popupMinimumSize(popup: Pick<AdminPopupDetail, 'minimumWidth' | 'minimumHeight'>): { width: number; height: number } {
  const floor = (value: number) => Math.max(POPUP_MIN_WINDOW_SIZE, Number.isFinite(value) ? value : 0);
  return { width: floor(popup.minimumWidth), height: floor(popup.minimumHeight) };
}

/** WPF PopupWindow.ScreenSafeAreaRatio와 같은 에이전트 화면 상한(작업 영역 90%). FULLSCREEN을 뺀 모든 유형·모드 공통(2026-11-25 RATIO·IMAGE 포함). */
export const POPUP_SCREEN_SAFE_AREA_RATIO = 0.90;

/**
 * POL-04-03 : 비율·상한
 * ■ 창 최대 크기 계산(설정값)
 * - in : popup(minimumWidth·minimumHeight·maximumWidth·maximumHeight) 저장된 최소·최대 크기
 * - out: { width, height } 최소 크기 이상으로 보정한 설정 최대 크기(값이 없으면 Infinity)
 * - 창 최대 크기는 관리자 화면이 정하는 정책값이다(기본 1200 x 900: 서버 저장 기본값, 웹은 popupDefaults.ts). 최소보다 작은 모순 값은 최소까지 올린다
 *   (WPF RequestedMaximumWidth/Height와 같다). 2026-11-25부터 IMAGE도 같은 값을 쓴다.
 */
export function popupMaximumSize(popup: Pick<AdminPopupDetail, 'minimumWidth' | 'minimumHeight' | 'maximumWidth' | 'maximumHeight'>): { width: number; height: number } {
  const minimum = popupMinimumSize(popup);
  const ceiling = (value: number, floor: number) => Math.max(floor, Number.isFinite(value) && value > 0 ? value : Infinity);
  return { width: ceiling(popup.maximumWidth, minimum.width), height: ceiling(popup.maximumHeight, minimum.height) };
}

/**
 * POL-01-03 : 최소 크기 · POL-04-03 : 비율·상한
 * ■ 에이전트가 실제로 쓰는 창 최소·최대 크기
 * - in : popup 저장된 최소·최대 크기 · workArea({ width, height }) 작업 영역
 * - out: { minimum, maximum } 각 { width, height }
 * - 설정 최소·최대를 보호선(하한 300, 상한 작업 영역 90%) 사이에서만 반영한다. 최대 = min(설정 최대, 작업 영역 90%),
 *   최소 = min(설정 최소(300 이상), 최대). WPF PopupWindow EffectiveMaximumWidth/Height·safeMin과 같은 규칙(2026-11-25, IMAGE·RATIO 포함).
 */
export function popupWindowBounds(
  popup: Pick<AdminPopupDetail, 'minimumWidth' | 'minimumHeight' | 'maximumWidth' | 'maximumHeight'>,
  workArea: { width: number; height: number },
): { minimum: { width: number; height: number }; maximum: { width: number; height: number } } {
  const requestedMinimum = popupMinimumSize(popup);
  const requestedMaximum = popupMaximumSize(popup);
  const maximum = {
    width: Math.min(requestedMaximum.width, workArea.width * POPUP_SCREEN_SAFE_AREA_RATIO),
    height: Math.min(requestedMaximum.height, workArea.height * POPUP_SCREEN_SAFE_AREA_RATIO),
  };
  return { minimum: { width: Math.min(requestedMinimum.width, maximum.width), height: Math.min(requestedMinimum.height, maximum.height) }, maximum };
}
