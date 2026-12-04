/**
 * POL-02-01 : 창 구조
 * POL-08-01 : 공통 렌더러
 * ■ 팝업 공통 스크롤바(TODO61-23 후속, 2026-12-04)
 * - in : 없음
 * - out: POPUP_SCROLLBAR(px·색) · popupScrollbarSx(팝업 창 루트에 넣는 MUI sx)
 * - 폐쇄망 웹 전역 CSS(globalStyle.ts)의 스크롤바를 팝업 안 모든 스크롤 영역(본문·이미지 설명·주관식 입력 등)에 같게 적용한다.
 *   원문: `::-webkit-scrollbar { width: 15px }`, `::-webkit-scrollbar-thumb { background-color: #c4c4c4; border: 4px solid transparent;
 *   border-radius: 8px; background-clip: padding-box }`. 전역 규칙이 바뀌거나 없는 화면에서도 팝업 모양이 WPF와 같도록 팝업 루트에 다시 둔다.
 * - Edge 100% 실측: 세로 폭·가로 높이 15, Thumb 채색 7(사방 4 투명), 화살표·트랙 색·hover/active 변화 없음, Thumb 최소 길이 17.
 *   WPF PopupStyles.xaml PopupScrollBarStyle·PopupScrollBar.cs와 같은 값이다.
 * - scrollbar-width·scrollbar-color(표준 속성)는 쓰지 않는다. Chromium은 표준 속성이 있으면 ::-webkit-scrollbar 규칙을 무시한다.
 * - 관리자 화면·CKEditor·실제 크기 미리보기의 가상 화면 바깥 스크롤은 대상이 아니다(팝업 창 안쪽만).
 */
export const POPUP_SCROLLBAR = {
  /** 세로 막대 폭(가로 막대는 같은 높이) */
  thickness: 15,
  /** Thumb 둘레 투명 테두리. 채색 폭 = 15 - 4 × 2 = 7 */
  thumbInset: 4,
  thumbRadius: 8,
  thumbColor: '#C4C4C4',
  /** Chromium 실측 최소 Thumb 길이(WPF PopupScrollBar.MinThumbLength) */
  minThumbLength: 17,
} as const;

export const popupScrollbarSx = {
  '& ::-webkit-scrollbar': { width: POPUP_SCROLLBAR.thickness },
  '& ::-webkit-scrollbar-thumb': {
    backgroundColor: POPUP_SCROLLBAR.thumbColor,
    border: `${POPUP_SCROLLBAR.thumbInset}px solid transparent`,
    borderRadius: `${POPUP_SCROLLBAR.thumbRadius}px`,
    backgroundClip: 'padding-box',
  },
} as const;
