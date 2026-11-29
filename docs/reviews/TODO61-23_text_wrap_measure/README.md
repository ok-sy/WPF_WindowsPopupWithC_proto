# TEXT 본문 줄바꿈·줄 높이 웹·WPF 측정 (TODO61-23, 2026-11-30)

같은 글꼴을 지정해도 관리자 미리보기(브라우저)와 실제 팝업(WPF)의 글자가 다르게 보이는 원인을 수치로 확인하고, 차이가 큰 곳만 웹 미리보기를 WPF에 맞췄다.

## 측정 방법

- 도구: `node scripts/measure-text-wrap-61.cjs`(저장소 루트, 웹 의존성 설치 후). WPF 쪽은 `scripts/PopupParityCapture --lines`.
- 같은 데이터(한글 공지 문장 + 영문·숫자·괄호·메일 주소)를 웹 `PopupPreview`와 WPF `PopupWindow`에 그려, 본문 문단마다 글자 위치로 줄을 나눠 비교한다.
  - 일반 본문·서식 본문(기본) × 창 너비 360·560·720·1000
  - 서식 글꼴 6종(미지정·맑은 고딕·굴림·돋움·바탕·Noto Sans KR, 16px) × 560·720
  - 서식 크기(12·20·16 굵게·32, 가운데 정렬 14 + 24 굵게 섞임) × 560·720
  - 설문 제목·설명·문항 제목·선택지 × 560·720
- Windows 배율 100·125·150·175%: 웹은 `deviceScaleFactor`, WPF는 `VisualTreeHelper.SetRootDpi`. 단위는 둘 다 DIP(CSS px).
- 결과 원본: `report-before.json·md`(수정 전), `report-after.json·md`(수정 후). 판정 없이 측정만 하는 도구다.

## 결과

| 항목 | 수정 전 | 수정 후 |
|---|---|---|
| 배율별 차이 | 100~175% 모두 같은 결과(웹·WPF 각각 배율에 따라 줄바꿈·높이가 바뀌지 않음) → 차이는 해상도·배율과 무관하게 일정 | 같음 |
| 줄바꿈 위치 | 42문단 중 41문단 일치. Noto Sans KR 1문단만 줄 끝 한 글자 차이 | 같음(미수정) |
| 설문·퀴즈 줄 간격 | 일치(이미 줄 높이를 숫자로 고정) | 같음 |
| TEXT 본문 줄 간격(15px) | WPF 24 / 웹 22.5 — 줄마다 1.5px 짧아 8줄이면 12px | 24 / 24 |
| 서식 큰 글자 줄 간격 | 20px 26.6/30, 32px 42.6/48, 24px 굵게 31.9/36 | 20px 26.6/28, 32px 42.6/43, 24px 31.9/32 |
| 문단 높이 차 2px 초과 | 168건 중 72건 | 16건(20px·32px·Noto Sans KR 문단) |

## 원인과 수정

- WPF TEXT 본문은 `LineHeight = round(본문 크기 × 1.6)`(기본 24, `TextPopupView.ApplyBodyFontSize`·`BodyTextStyle`)이고, 서식 문단은 `LineStackingStrategy.MaxHeight`라 더 큰 글자 구간이 있으면 그 글꼴의 기본 줄 높이까지 늘어난다.
- 웹은 테마 body1 줄 높이(1.5)를 써서 15px 본문이 22.5px, 크기 지정 구간은 그 크기의 1.5배였다.
- 수정(웹만): `popupCommon.ts` `textBodyLineHeight(size) = round(size × 1.6)`. TEXT 본문 상자(일반 본문·하단 설명)와 서식 문단(`PopupRichBlocks` `lineHeight`)에 px로 지정하고, 크기를 지정한 구간은 `line-height: normal`로 글꼴 기본 줄 높이까지 늘린다. 빈 문단도 같은 높이.

## 남은 차이(미수정, 작음)

- 20px만 있는 문단 줄당 +1.4px, 32px 줄당 +0.4~0.6px: CSS 줄 상자는 문단 기본 줄(24px)과 큰 글자 상자를 기준선에 맞춰 합치므로 WPF의 '둘 중 큰 값'보다 조금 크다.
- Noto Sans KR(16px) 줄당 +1px, 줄 끝 한 글자 차이: 글꼴 폭·줄 높이 메트릭 차이.
- 폐쇄망 글꼴(Youandi 등)은 이 PC에 없어 측정하지 않았다.
