import SurveyPreview, {
  answerStateOf,
  surveyColors,
  type PreviewAnswer,
  type SurveyPreviewProps,
} from './SurveyPreview';
import AspectVideoArea, { FillVideoArea } from './AspectVideoArea';
import normalizePopupLink from './normalizePopupLink';
import PopupFooter, { PopupFooterButton } from './PopupFooter';
import { POPUP_COLORS, POPUP_LAYOUT } from './popupLayout';
import { readTextBlocks } from './popupRichText';
import PopupRichBlocks, { richBlocksOrNull } from './PopupRichBlocks';
import { POPUP_DEFAULT_FONT_SIZES, popupFontSize, popupWindowBounds, textBodyLineHeight } from './popupCommon';
import { POPUP_DEFAULTS } from './popupDefaults';
import { PREVIEW_WINDOW_SHADOW, previewShadowMargin, previewWindowShadow, readScreenWorkArea } from './popupPreviewDialogLayout';
import { buildQuizResultNotice, SURVEY_COMPLETED_MESSAGE } from './popupQuizResultNotice';
import { quizRequiresPassing } from './popupQuizRule';
import {
  fitToImageLayout,
  imageSizeMode,
  type FitToImageLayout,
  type Size,
} from './imagePreviewLayout';
import type { AdminPopupDetail } from '@local/domain';
import { routerUrlOf } from '@/lib/urls';
import { type SyntheticEvent, useEffect, useId, useRef, useState } from 'react';
import {
  Box,
  Button,
  Checkbox,
  FormControlLabel,
  Paper,
  Radio,
  Stack,
  Typography,
} from '@mui/material';

// 미리보기는 편집기 내 패널과 "실제 크기로 보기" 모달에서만 사용하며 둘 다 부모 영역을 채운다(별도 새 창 미리보기 없음).
interface PopupPreviewProps {
  popup: AdminPopupDetail;
  showBackground?: boolean;
  onClose?: () => void;
  /** IMAGE 권장 창 크기(FIT_TO_IMAGE, 또는 크기 미지정 ADAPTIVE에서 WPF가 다시 계산할 팝업 창 크기). 그 외에는 null. */
  onRecommendedSize?: (size: Size | null) => void;
  /** IMAGE 권장 창 크기 계산에 쓸 작업 영역(TODO61-23). 실제 크기 모달이 선택한 기준 화면을 넘긴다. 없으면 현재 모니터 작업 영역(screen.availWidth/availHeight). */
  workArea?: Size;
  /**
   * 예시 표시(값이 없는 항목의 입력 안내 문구·영상 영역 안내 문구). 기본 false(OFF): WPF와 같이 비워 둔다. 미첨부 영상 영역은 검정 + 재생 아이콘으로 자리만 유지.
   * 가이드·샘플처럼 빈 자리를 보여 줄 화면만 true로 켠다(2026-11-18, 20261110 후속 6).
   */
  showPlaceholders?: boolean;
  /** @deprecated showPlaceholders를 쓴다. false를 넘기면 showPlaceholders=true와 같다(이전 동작 호환). */
  hidePlaceholders?: boolean;
}


function text(value: unknown, fallback: string): string {
  return value == null || String(value).trim() === '' ? fallback : String(value);
}

/* WPF 체크박스와 같이 실제 숨김 일수(서버 hideDays, 비우면 WPF 기본 30일)를 표시한다. */
function doNotShowAgainLabel(hideDays?: number | null): string {
  return `${hideDays && hideDays > 0 ? hideDays : 30}일간 보지 않기`;
}

/**
 * POL-08-01 : 공통 렌더러
 * ■ 유형별 콘텐츠 제목 모양(TODO61-21)
 * - WPF CommonContentTitleStyle(22 SemiBold)을 기준으로 유형별 차이만 둔다. TEXT는 콘텐츠 제목이 없다.
 *   IMAGE: 제목 아래 16 · VIDEO: VideoPopupView 제목 아래 15 · SURVEY·QUIZ: 설문 머리말 25, Border Padding 위 4, 제목 아래 6 + 설명 위 2 = 8.
 *   굵기는 모두 600이다(2026-11-19 TODO61-20 실측에서 설문 제목만 800이던 차이를 WPF 기준으로 맞춤).
 */
const CONTENT_TITLE_SX = {
  IMAGE: { fontSize: 22, fontWeight: 600, mb: 2, flexShrink: 0 },
  VIDEO: { fontSize: 22, fontWeight: 600, mb: '15px', flexShrink: 0 },
  SURVEY: { fontSize: 25, fontWeight: 600, mb: 1, pt: '4px', color: surveyColors.text },
} as const;

/** 콘텐츠 제목. TEXT는 콘텐츠 제목이 본문(textBlocks)에 포함되어 별도 제목이 없다. */
function contentTitle(popup: AdminPopupDetail, hidePlaceholders: boolean): string {
  const content = popup.content;
  if (popup.popupType === 'TEXT') return '';
  if (popup.popupType === 'IMAGE') return String(content.imageTitle ?? '');
  if (popup.popupType === 'VIDEO') return text(content.videoTitle, hidePlaceholders ? '' : '콘텐츠 제목');
  return String(content.surveyTitle ?? '');
}

interface PopupBodyProps {
  popup: AdminPopupDetail;
  naturalImageSize: Size | null;
  fitLayout: FitToImageLayout | null;
  onImageLoad: (size: Size) => void;
  videoUnlocked?: boolean;
  /** VIDEO+QUIZ 결합 화면 안의 영상·퀴즈 부분. 영상은 설명을 그리지 않고, 퀴즈 머리말이 설명을 한 번(빈 설명은 자리 없이) 그린다. */
  videoQuizPart?: boolean;
  /** VIDEO+QUIZ의 영상 영역을 원본 비율 × 실제 너비 높이로 그린다(단독 VIDEO는 남은 높이를 채우는 고정 영역). */
  aspectVideo?: boolean;
  /** 값이 없는 항목의 입력 안내 문구를 숨긴다. */
  hidePlaceholders?: boolean;
  survey?: Omit<SurveyPreviewProps, 'description'>;
}

function PopupBody({
  popup,
  naturalImageSize,
  fitLayout,
  onImageLoad,
  videoUnlocked = false,
  videoQuizPart = false,
  aspectVideo = false,
  hidePlaceholders = false,
  survey,
}: PopupBodyProps) {
  const content = popup.content;
  const description = text(content.description, hidePlaceholders ? '' : '팝업 설명이 여기에 표시됩니다.');

  if (popup.popupType === 'QUIZ' && content.videoEnabled === true) {
    return (
      <Stack spacing={2}>
        <PopupBody
          popup={{ ...popup, popupType: 'VIDEO', completionRatio: popup.completionRatio ?? POPUP_DEFAULTS.video.videoQuizCompletionRatio }}
          naturalImageSize={null}
          fitLayout={null}
          onImageLoad={onImageLoad}
          aspectVideo
          videoQuizPart
          hidePlaceholders={hidePlaceholders}
          survey={survey}
        />
        {/* 영상과 퀴즈 사이 시스템 안내는 WPF와 같이 두지 않는다. 시청 %·기준 사유는 제출 영역 진행 문구에만 표시한다. */}
        <Box
          component="fieldset"
          disabled={!videoUnlocked}
          sx={{ border: 0, p: 0, m: 0, minWidth: 0 }}
        >
          <PopupBody
            popup={{ ...popup, content: { ...content, videoEnabled: false } }}
            naturalImageSize={null}
            fitLayout={null}
            onImageLoad={onImageLoad}
            // POL-05-03 : 결합 화면 — 설명은 퀴즈 머리말에 한 번만 그린다(내부 영상의 showDescription은 적용하지 않음, WPF VideoQuizPopupView와 같음).
            videoQuizPart
            hidePlaceholders={hidePlaceholders}
            survey={survey}
          />
        </Box>
      </Stack>
    );
  }

  if (popup.popupType === 'IMAGE') {
    // WPF ImagePopupView와 같은 규칙으로 크기 모드(ADAPTIVE·FIT_TO_IMAGE)·설명 배치를 재현한다.
    const imageUrl = text(content.imageUrl, '');
    const mode = imageSizeMode(popup);
    const showDescription = content.showDescription !== false && Boolean(String(content.description ?? '').trim());

    const fixedImage = mode === 'FIT_TO_IMAGE' ? fitLayout?.image : undefined;
    // ADAPTIVE는 원본보다 확대하지 않는다(별도 이미지 크기 상한 없음).
    const maximum: Partial<Size> = mode === 'ADAPTIVE' ? (naturalImageSize ?? {}) : {};

    const image = imageUrl ? (
      <Box
        component="img"
        src={imageUrl}
        alt="팝업 이미지 미리보기"
        onLoad={(event: SyntheticEvent<HTMLImageElement>) =>
          onImageLoad({
            width: event.currentTarget.naturalWidth,
            height: event.currentTarget.naturalHeight,
          })
        }
        sx={{
          display: 'block',
          width: fixedImage?.width ?? '100%',
          height: fixedImage?.height ?? '100%',
          maxWidth: fixedImage ? 'none' : (maximum.width ?? '100%'),
          maxHeight: fixedImage ? 'none' : (maximum.height ?? '100%'),
          minWidth: 0,
          minHeight: 0,
          objectFit: fixedImage && content.keepAspectRatio === false ? 'fill' : 'contain',
          objectPosition: 'center',
          flexShrink: fixedImage ? 0 : undefined,
        }}
      />
    ) : (
      <Box
        sx={{
          width: '100%',
          height: '100%',
          minHeight: 150,
          display: 'grid',
          placeItems: 'center',
          color: 'text.secondary',
        }}
      >
        {hidePlaceholders ? null : '이미지 URL을 입력하면 여기에 표시됩니다.'}
      </Box>
    );

    // 이미지 영역은 남은 공간에 맞춰 늘고 줄며, FIT_TO_IMAGE 이미지 크기는 영역이 잘라도 고정이다.
    const imageArea = (
      <Box
        sx={{
          flex: '1 1 0',
          width: '100%',
          minWidth: 0,
          minHeight: 0,
          maxWidth: '100%',
          maxHeight: '100%',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          border: '1px solid',
          borderColor: 'divider',
          borderRadius: 1,
          bgcolor: '#f4f6fa',
          overflow: 'hidden',
        }}
      >
        {image}
      </Box>
    );
    if (!showDescription) {
      return (
        <Stack alignItems="center" justifyContent="center" sx={{ height: '100%', width: '100%' }}>
          {imageArea}
        </Stack>
      );
    }

    const descriptionArea = (
      <Box
        sx={{
          minWidth: 0,
          minHeight: 0,
          overflowY: 'auto',
          flex: '0 1 auto',
          maxHeight: fixedImage ? `min(${fixedImage.height * 0.3}px, 30%)` : '30%',
          width: '100%',
          p: 2,
          border: '1px solid #EEF0F3',
        }}
      >
        <Typography color="text.secondary">{String(content.description ?? '')}</Typography>
      </Box>
    );

    return (
      <Stack
        direction="column"
        spacing={1.75}
        alignItems={fixedImage ? 'center' : 'stretch'}
        sx={{ height: '100%', width: '100%', minHeight: 0 }}
      >
        {imageArea}
        {descriptionArea}
      </Stack>
    );
  }

  if (popup.popupType === 'VIDEO') {
    // 결합 화면의 영상 부분은 설명을 그리지 않는다(퀴즈 머리말이 한 번 표시).
    const showDescription = !videoQuizPart && content.showDescription !== false;
    const videoUrl = String(content.videoUrl ?? '').trim();
    const videoDescriptionBlocks = richBlocksOrNull(content.descriptionBlocks);
    // 영상을 첨부하기 전에도 첨부 후와 같은 크기의 영상 영역(검정 + 재생 아이콘)을 잡아 두어 첨부해도 배치가 바뀌지 않는다.
    // 예시 표시 OFF면 '영상 재생 영역' 안내 문구만 숨긴다(2026-11-18, 20261110 후속 6 보완).
    // TODO61-17: WPF VideoPopupView와 같이 제목 → 영상(남은 높이를 채움) → 설명 순서. 영상 영역은 검정 배경·1px #D1D5DB 테두리·모서리 8.
    return (
      <Stack spacing={1.5} sx={aspectVideo ? undefined : { height: '100%' }}>
        {aspectVideo ? <AspectVideoArea url={videoUrl} showCaption={!hidePlaceholders} /> : <FillVideoArea url={videoUrl} showCaption={!hidePlaceholders} />}
        {/* 2026-11-24 영상 아래 컨트롤 모형 줄(▶ 00:00 / 00:00 · 1.0× · 전체화면) 삭제: 미리보기는 재생하지 않고, WPF 컨트롤은 영상 위에 겹쳐 그려 이 줄과 배치가 달랐다. */}
        {/* WPF DescriptionTextBlock: 영상 아래, 14px, #4B5563. 완료 기준·기본 음량 같은 미리보기 전용 안내는 WPF에 없어 그리지 않는다. */}
        {/* 2026-11-24 VIDEO 설명 서식(descriptionBlocks): 글자가 있으면 문단 정렬·서식을 살려 그리고, 없으면 일반 텍스트. WPF VideoPopupView DescriptionRich와 같다.
            고정 안내 문구는 등록 화면 effective(applyVideoFixedDescription)가 서식 맨 앞 문단(오른쪽 정렬)으로 넣는다. */}
        {showDescription && (videoDescriptionBlocks || description) && (
          // 2026-11-25 굵기를 400으로 고정: 지정이 없으면 폐쇄망 전역 CSS(body 700)를 이어받아 설명 전체가 굵게 보였다.
          // 글꼴은 창의 미리보기 기본 글꼴(POPUP_DEFAULTS.font.family)을 이어받는다(TODO61-24, 이전 테마 글꼴 고정 삭제).
          <Box sx={{ fontSize: POPUP_DEFAULT_FONT_SIZES.videoDescription, color: POPUP_COLORS.description, flexShrink: 0, fontWeight: 400 }}>
            {videoDescriptionBlocks ? <PopupRichBlocks blocks={videoDescriptionBlocks} />
              : <Typography sx={{ font: 'inherit', color: 'inherit', whiteSpace: 'pre-line' }}>{description}</Typography>}
          </Box>
        )}
      </Stack>
    );
  }

  if (popup.popupType === 'SURVEY' || popup.popupType === 'QUIZ') {
    // 결합 화면의 퀴즈 머리말은 빈 설명 자리를 두지 않는다(단독 SURVEY·QUIZ는 WPF와 같이 한 줄 자리 유지).
    return survey ? <SurveyPreview {...survey} description={description} reserveDescription={!videoQuizPart}
      descriptionBlocks={content.descriptionBlocks} /> : null;
  }

  const showPlainText = content.showPlainText !== false;
  // 서식 문단 줄 높이: 바깥 상자와 같은 TEXT 본문 규칙(WPF 서식 문단 LineHeight·MaxHeight, 2026-11-30).
  const textLineHeight = textBodyLineHeight(popupFontSize(popup, 'bodyFontSize') ?? POPUP_DEFAULT_FONT_SIZES.textBody);
  const richBlocks = readTextBlocks(content.textBlocks);
  // WPF TextPopupContentDto와 같이 플래그가 없으면 숨김. 강조 문구(highlightText)는 삭제되어 기존 데이터에 남아 있어도 그리지 않는다.
  const showBottomDescription = content.showBottomDescription === true;

  const bottomUrl = normalizePopupLink(content.bottomDescriptionUrl);
  const bottomLabel = String(content.bottomDescription ?? '').trim() || bottomUrl;
  const bottomDescription =
    showBottomDescription &&
    bottomLabel &&
    (bottomUrl ? (
      <Paper
        component="a"
        href={bottomUrl}
        target="_blank"
        rel="noopener noreferrer"
        variant="outlined"
        title={bottomUrl}
        sx={{
          display: 'block',
          p: 2,
          bgcolor: '#f8f9fc',
          whiteSpace: 'pre-wrap',
          color: '#2563eb',
          cursor: 'pointer',
          textDecoration: 'underline',
          overflowWrap: 'anywhere',
          '&:hover, &:focus-visible': { color: '#1d4ed8', bgcolor: '#eff6ff' },
        }}
      >
        {bottomLabel}
      </Paper>
    ) : (
      <Paper variant="outlined" sx={{ p: 2, bgcolor: '#f8f9fc', whiteSpace: 'pre-wrap' }}>
        {bottomLabel}
      </Paper>
    ));

  return (
    <Stack spacing={2}>
      {showPlainText && (richBlocks
        /* 서식 문단 그리기는 문항·선택지와 같은 PopupRichBlocks를 쓴다(TODO61-21). 문단마다 본문 Typography 줄 높이. */
        ? <PopupRichBlocks blocks={richBlocks} paragraph="div" lineHeight={textLineHeight} />
        : <Typography sx={{ whiteSpace: 'pre-wrap' }}>{String(content.plainText ?? '')}</Typography>
      )}
      {bottomDescription}
    </Stack>
  );
}

/**
 * POL-08-01 : 공통 렌더러
 * POL-08-02 : 미리보기 상태
 * ■ 팝업 미리보기
 * - in : popup(AdminPopupDetail) 미리 볼 팝업 설정 · showBackground?(boolean) 배경 여백·Overlay를 미리보기 안에 그릴지, 기본 true(모달은 false)
 *        · showPlaceholders?(boolean) 값이 없는 항목의 예시 문구·영상 영역 안내 문구 표시, 기본 false(WPF와 같이 비움, 영상 영역은 자리 유지)
 *        · workArea?(Size) IMAGE 권장 창 크기 계산 작업 영역, 없으면 현재 모니터 작업 영역(readScreenWorkArea)
 * - out: onClose?() 푸터 버튼·나중에 보기·보조 닫기로 팝업을 닫을 때 · onRecommendedSize?(size: Size | null) IMAGE 권장 창 크기(없으면 null) · 화면: 헤더(제목·로고)·콘텐츠 제목·본문(TEXT/IMAGE/VIDEO/SURVEY/QUIZ)·푸터(다시 보지 않기·나중에 보기·제출·닫기) 미리보기
 * - 팝업 설정을 받아 WPF 팝업 창과 같은 구성으로 그리고, 설문 응답·퀴즈 채점으로 완료 조건을 시연한다(VIDEO·VIDEO+QUIZ는 시청 기준 충족 상태로 그린다).
 *   서버 API를 호출하지 않으며 전달받은 popup을 바꾸지 않는다. 시연 상태는 이 컴포넌트 안에만 있고 팝업 ID·문항이 바뀌면 초기화된다.
 */
export default function PopupPreview({
  popup: configuredPopup,
  showBackground = true,
  showPlaceholders,
  hidePlaceholders: legacyHidePlaceholders,
  onClose,
  onRecommendedSize,
  workArea: requestedWorkArea,
}: PopupPreviewProps) {
  const [answers, setAnswers] = useState<Record<number, PreviewAnswer>>({});
  const [submissionStatus, setSubmissionStatus] = useState('');
  const namePrefix = useId();
  const isSurvey = configuredPopup.popupType === 'SURVEY' || configuredPopup.popupType === 'QUIZ';
  const popup = configuredPopup;
  const hidePlaceholders = !(showPlaceholders ?? legacyHidePlaceholders === false);
  const questionSignature = JSON.stringify(popup.questions);
  // QUIZ 미달 판정을 한 번이라도 받았는지(보조 닫기 버튼 표시 조건). 답을 고쳐도 유지한다.
  const [quizFailed, setQuizFailed] = useState(false);
  useEffect(() => {
    setAnswers({});
    setSubmissionStatus('');
    setQuizFailed(false);
  }, [configuredPopup.popupId, questionSignature]);
  const onAnswer = (id: number, answer: PreviewAnswer) => {
    setAnswers((previous) => ({ ...previous, [id]: answer }));
    setSubmissionStatus('');
  };
  const required = popup.questions.filter((question) => question.isRequired);
  const quizPopup = popup.popupType === 'QUIZ';
  // 필수 문항은 최소 선택 수(없으면 1) 이상이어야 완료(WPF와 같음).
  const completed = required.filter((question) =>
    answerStateOf(question, answers[question.questionId], quizPopup).answered,
  ).length;
  const remaining = required.length - completed;
  // POL-06-02 : 선택·제출 — 선택했지만 최소 선택 수에 못 미친 문항(필수·선택 모두)은 제출을 막는다.
  const belowMinimum = popup.questions.findIndex((question) =>
    answerStateOf(question, answers[question.questionId], quizPopup).belowMinimum);
  const progress = remaining
    ? `필수 응답 ${completed}/${required.length} · ${remaining}문항 남음`
    : belowMinimum >= 0
      ? `${belowMinimum + 1}번 문항은 최소 ${popup.questions[belowMinimum].minSelections}개를 선택해주세요.`
      : required.length
        ? `필수 응답 ${completed}/${required.length} 완료`
        : '선택 문항에 자유롭게 응답해주세요.';
  const submitPreview = () => {
    if (popup.popupType !== 'QUIZ') {
      setSubmissionStatus(SURVEY_COMPLETED_MESSAGE);
      return;
    }
    // WPF 미달 안내와 같이 틀린 채점 문항의 화면 번호(1부터)를 모은다.
    const wrongNumbers: number[] = [];
    const scoredQuestions = popup.questions.filter((question) => question.isScored);
    const score = popup.questions
      .reduce((total, question, index) => {
        if (!question.isScored) return total;
        const answer = answers[question.questionId];
        const correctIds = question.options
          .filter((option) => option.isCorrect)
          .map((option) => option.optionId);
        const correctText = question.correctAnswer?.trim();
        // 편집기와 같이 일치 방식이 비어 있으면 EXACT로 본다.
        const matchMode = question.answerMatchMode ?? 'EXACT';
        const correct =
          question.questionType === 'TEXT'
            ? Boolean(
                correctText &&
                (matchMode === 'CONTAINS'
                  ? answer?.text.trim().includes(correctText)
                  : matchMode === 'EXACT' && answer?.text.trim() === correctText),
              )
            : Boolean(
                answer &&
                answer.optionIds.length === correctIds.length &&
                correctIds.every((id) => answer.optionIds.includes(id)),
              );
        if (!correct) wrongNumbers.push(index + 1);
        // 배점이 없으면 기본 1점(서버·WPF와 같음).
        return total + (correct ? (question.questionScore ?? 1) : 0);
      }, 0);
    const rounded = Math.round(score * 100) / 100;
    // WPF QuizGrader와 같이 통과 점수가 없거나 0 이하·비정상이면 0(항상 통과)으로 본다.
    const passing = typeof popup.passingScore === 'number' && Number.isFinite(popup.passingScore) && popup.passingScore > 0 ? popup.passingScore : 0;
    const passed = scoredQuestions.length === 0 || rounded >= passing;
    // POL-06-02 : 선택·제출 — 합격 필요 여부는 WPF 조회 응답 requiresPassing과 같이 quizTypeCode에서 파생한다(참여형 '00' = false).
    // 코드가 없는 기존 데이터(null)는 점수 기준 판정(통과 점수 0 이하 = 항상 통과)을 그대로 쓴다.
    // 참여형은 기준 미달(passed=false)이어도 제출·완료이므로 미달 상태(다시 풀기·보조 닫기)로 들어가지 않는다.
    const requiresPassing = quizRequiresPassing(popup);
    const blocked = !passed && requiresPassing !== false;
    if (blocked) setQuizFailed(true);
    // POL-06-02 : 선택·제출 — WPF 결과 창(QuizResultNotice)과 같은 본문(커트라인형·만점형·참여형, PU001 Q3).
    // 보조 닫기는 영상 없는 QUIZ가 배경 어둡기를 끈 상태에서 미달 판정 뒤에만 보이므로(아래 showSecondaryClose) 같은 조건으로 안내한다.
    const notice = buildQuizResultNotice({
      passed,
      requiresPassing,
      passingScore: passing,
      correctCount: scoredQuestions.length - wrongNumbers.length,
      scoredCount: scoredQuestions.length,
      maxScore: Math.round(scoredQuestions.reduce((sum, question) => sum + (question.questionScore ?? 1), 0) * 100) / 100,
      unitScored: scoredQuestions.every((question) => (question.questionScore ?? 1) === 1),
      incorrectQuestionNumbers: wrongNumbers,
    }, popup.title, blocked && popup.showFooter && !(popup.content.videoEnabled === true) && popup.content.useBackgroundOverlay === false);
    setSubmissionStatus(notice.message);
  };
  const isVideoQuiz = popup.popupType === 'QUIZ' && popup.content.videoEnabled === true;
  /*
   * [2026-11-13] 상단 "미리보기 시청 비율" 슬라이더(재생 진행 상태에 따른 버튼 활성화 시연)를 삭제했다.
   * 미리보기는 실제 재생을 하지 않으므로 VIDEO·VIDEO+QUIZ를 시청 기준 충족 상태로 그려 퀴즈 입력·푸터 버튼을 바로 확인한다.
   * 시청 기준 전 잠금(퀴즈·제출·확인 비활성)은 WPF 실제 팝업에서만 동작하며 완료 기준 입력란 안내 문구로 설명한다.
   */
  const videoUnlocked = true;
  const linkAction = popup.content.footerAction === 'LINK_AND_CLOSE';
  const footerLink = normalizePopupLink(String(popup.content.footerLinkUrl ?? ''));
  const resetPreview = () => {
    setAnswers({});
    setSubmissionStatus('');
    setQuizFailed(false);
  };
  const handleFooter = () => {
    if (!videoUnlocked) return;
    if (linkAction) {
      if (!footerLink) return;
      window.open(footerLink, '_blank', 'noopener,noreferrer');
    }
    onClose?.();
  };
  const imageUrl = popup.popupType === 'IMAGE' ? String(popup.content.imageUrl ?? '').trim() : '';
  const [naturalImage, setNaturalImage] = useState<{ url: string; size: Size } | null>(null);
  const naturalImageSize = naturalImage && naturalImage.url === imageUrl ? naturalImage.size : null;
  // TODO61-23: IMAGE 권장 크기는 WPF처럼 모니터 작업 영역 기준이다(이전에는 브라우저 내부 크기라 F11 여부에 따라 달라졌다).
  // 호출자가 작업 영역(기준 화면 프리셋 등)을 넘기면 그 값을 쓰고, 없으면 현재 모니터 작업 영역을 읽어 창 이동·배율 변경(resize) 때 갱신한다.
  const [screenWorkArea, setScreenWorkArea] = useState<Size>(readScreenWorkArea);
  useEffect(() => {
    if (requestedWorkArea) return;
    const resize = () => setScreenWorkArea((previous) => {
      const next = readScreenWorkArea();
      return previous.width === next.width && previous.height === next.height ? previous : next;
    });
    resize();
    window.addEventListener('resize', resize);
    return () => window.removeEventListener('resize', resize);
  }, [requestedWorkArea]);
  const workArea = requestedWorkArea ?? screenWorkArea;
  const fitLayout =
    popup.popupType === 'IMAGE' && imageSizeMode(popup) === 'FIT_TO_IMAGE' && naturalImageSize
      ? fitToImageLayout(popup, naturalImageSize, workArea)
      : null;
  const naturalLayout = popup.popupType === 'IMAGE' && imageSizeMode(popup) === 'ADAPTIVE' && naturalImageSize
    && (popup.width == null || popup.height == null)
    ? fitToImageLayout({...popup, width: undefined, height: undefined, content: {...popup.content, keepAspectRatio: true}}, naturalImageSize, workArea)
    : null;
  // 설정 최소·최대를 300~작업 영역 90% 사이에서 반영(popupWindowBounds, WPF와 같은 규칙, 2026-11-25 IMAGE도 설정 최대 적용).
  const windowBounds = popupWindowBounds(popup, workArea);
  const clampWindowAxis = (value: unknown, fallback: number, minimum: number, maximum: number) =>
    Math.max(Math.min(minimum, maximum), Math.min(maximum, Number(value ?? fallback)));
  // WPF와 같이 FULLSCREEN 팝업은 창 크기를 바꾸지 않는다.
  const recommendedWidth =
    popup.sizeMode === 'FULLSCREEN' ? null : fitLayout?.window.width ?? (naturalLayout
      ? clampWindowAxis(popup.width, naturalLayout.window.width, windowBounds.minimum.width, windowBounds.maximum.width) : null);
  const recommendedHeight =
    popup.sizeMode === 'FULLSCREEN' ? null : fitLayout?.window.height ?? (naturalLayout
      ? clampWindowAxis(popup.height, naturalLayout.window.height, windowBounds.minimum.height, windowBounds.maximum.height) : null);
  // 권장 크기는 값(너비·높이)이 바뀔 때만 알린다. 콜백은 ref로 최신 것을 쓰고 의존성에서 뺀다:
  // 부모가 인라인 함수(onRecommendedSize={(s) => ...})를 넘기고 그 안에서 state를 바꾸면, 렌더마다 새 함수 → effect 재실행 → 다시 렌더가 무한 반복된다.
  const recommendedSizeCallback = useRef(onRecommendedSize);
  useEffect(() => { recommendedSizeCallback.current = onRecommendedSize; });
  useEffect(() => {
    recommendedSizeCallback.current?.(
      recommendedWidth != null && recommendedHeight != null
        ? { width: recommendedWidth, height: recommendedHeight }
        : null,
    );
  }, [recommendedWidth, recommendedHeight]);

  const overlayEnabled = popup.content.useBackgroundOverlay !== false;
  const requestedOpacity = Number(popup.content.backgroundOverlayOpacity ?? POPUP_DEFAULTS.overlay.backgroundOverlayOpacity);
  const overlayOpacity = Number.isFinite(requestedOpacity)
    ? Math.max(0, Math.min(1, requestedOpacity))
    : POPUP_DEFAULTS.overlay.backgroundOverlayOpacity;
  const title = contentTitle(popup, hidePlaceholders);
  // 설문·퀴즈 콘텐츠 제목 서식(content.surveyTitleBlocks).
  const richSurveyTitle = isSurvey ? richBlocksOrNull(popup.content.surveyTitleBlocks) : null;
  // 관리자 폰트 크기 미리보기. WPF와 같은 10~40 범위로 보정하고, 없으면 기존 미리보기 크기를 유지한다.
  const headerFontSize = popupFontSize(popup, 'headerFontSize');
  const bodyFontSize = popupFontSize(popup, 'bodyFontSize');
  const footerFontSize = popupFontSize(popup, 'footerFontSize');
  /* POL-01-02 : 기본값의 적용 — 값이 없는 영역도 WPF 기본값을 명시한다(테마 body1 0.85rem·Dialog 상속에 맡기지 않음, 2026-11-17).
     본문: TEXT 15, IMAGE·VIDEO 설명 14. SURVEY·QUIZ는 SurveyPreview가 영역별로 정한다. 헤더 17·푸터 14. */
  const bodyDefaultFontSize = popup.popupType === 'TEXT' ? POPUP_DEFAULT_FONT_SIZES.textBody
    : popup.popupType === 'IMAGE' ? POPUP_DEFAULT_FONT_SIZES.imageDescription : POPUP_DEFAULT_FONT_SIZES.videoDescription;
  const showContentTitle = Boolean(title.trim());
  // 완료 조건 미달 시 버튼은 비활성 + 사유 표시. 사유 문구는 role=status로 알리고 버튼 aria-describedby로 연결한다.
  const reasonId = `${namePrefix}-completion-reason`;
  /*
   * 보조 "닫기" 버튼: VIDEO+QUIZ는 WPF에서 재생 실패 때만 보이므로 미리보기에는 없다(완료 전 닫기 허용 옵션 없음),
   * QUIZ(영상 없음)는 미달 판정을 한 번 받은 뒤 배경 어둡기를 쓰지 않을 때만. SURVEY는 없고 showFooter=false면 숨긴다.
   * 미리보기에서는 응답을 초기화하고 "실제 크기로 보기" 모달이면 닫는다.
   */
  const showSecondaryClose =
    popup.showFooter &&
    !isVideoQuiz && popup.popupType === 'QUIZ' && quizFailed && !overlayEnabled;
  const submitDisabled = !videoUnlocked || remaining > 0 || belowMinimum >= 0 || !popup.questions.length;
  // "나중에 보기"는 푸터가 보일 때 showLater로만 표시하고, 완료 전 닫기 잠금(시청·제출 조건)과 관계없이 누를 수 있다.
  const showLaterButton = popup.showFooter && Boolean(popup.showLater);
  const laterPreview = () => {
    resetPreview();
    onClose?.();
  };
  const footerButtonDisabled = linkAction && !footerLink;
  const shadowMargin = previewShadowMargin(popup);

  return (
    <Box
      sx={{
        minHeight: 0,
        height: '100%',
        // WPF 일반 창은 창 크기 안에 그림자 여백 24px(FULLSCREEN 0)을 두고 흰 판을 그린다. 모든 유형에 같은 규칙(2026-11-17).
        // 영상 창도 WPF가 창을 사방 24씩 줄여 같은 판 크기·자리에 두므로 여백 24(그림자 없음, 2026-11-24).
        p: shadowMargin ? `${shadowMargin}px` : showBackground ? 2 : 0,
        flex: 1,
        boxSizing: 'border-box',
        position: 'relative',
        isolation: 'isolate',
        '&::before':
          showBackground && overlayEnabled
            ? {
                content: '""',
                position: 'absolute',
                inset: 0,
                bgcolor: `rgba(0, 0, 0, ${overlayOpacity})`,
                zIndex: -1,
              }
            : undefined,
        overflow: 'hidden',
        // 바깥 틀에 색을 칠하면 안쪽 창의 둥근 모서리로 비친다. 둥글기는 WPF 창과 같은 6(FULLSCREEN 0)이다.
        borderRadius: popup.sizeMode === 'FULLSCREEN' ? 0 : '6px',
        bgcolor: 'transparent',
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'flex-start',
      }}
    >
      <Paper
        elevation={0}
        sx={{
          // WPF DropShadowEffect와 같은 그림자. 영상 창·FULLSCREEN은 WPF와 같이 그림자 없음.
          boxShadow: previewWindowShadow(popup) ? PREVIEW_WINDOW_SHADOW : 'none',
          width: '100%',
          height: '100%',
          maxWidth: '100%',
          display: 'flex',
          flexDirection: 'column',
          position: 'relative',
          overflow: 'hidden',
          // 화면 CSS의 '.MuiDialog-root .MuiPaper-root'(우선순위 0,2,0)보다 높게 지정해 Dialog 안에서도 창 둥글기를 유지한다.
          '&&&': { borderRadius: popup.sizeMode === 'FULLSCREEN' ? 0 : '6px' },
          // SURVEY·QUIZ(VIDEO+QUIZ 포함)는 WPF와 같이 본문·푸터까지 설문 콘텐츠 배경(옅은 회색)이다.
          bgcolor: isSurvey ? surveyColors.content : 'white',
          // WPF PopupBodyBorder BorderThickness=0과 같이 IMAGE 창 테두리를 그리지 않는다.
          ...(popup.popupType === 'IMAGE' ? {boxSizing: 'border-box'} : {}),
          // 미리보기 기본 글꼴(TODO61-24): 창 안에만 POPUP_DEFAULTS.font.family를 두고, 테마 글꼴을 직접 선언하는 MUI 요소는 글꼴만 이 값을 상속하게 한다.
          // 테마 typography.fontFamily·폐쇄망 '&.MuiTypography-body1' 재정의(0,2,0)보다 높게 '&&'(0,3,0). 굵기·크기·줄 높이는 건드리지 않고,
          // 서식 구간(PopupRichBlocks Run)은 MUI 요소가 아닌 span이라 대상이 아니므로 고른 글꼴(richFontCss)이 그대로 우선한다.
          fontFamily: POPUP_DEFAULTS.font.family,
          '&& .MuiTypography-root, && .MuiButton-root, && .MuiFormControlLabel-label, && .MuiInputBase-root': { fontFamily: 'inherit' },
        }}
      >
        {popup.showHeader && (
          // WPF PopupWindow.xaml HeaderRow(Height=40)는 유형과 관계없는 공통 행이다. 제목은 TextTrimming처럼 한 줄 말줄임으로 그린다.
          // 배경·제목 색은 WPF HeaderArea(Background=Black)·PopupTitleText(Foreground=White)와 같다. 본문과 색이 달라 구분선은 두지 않는다.
          <Stack
            direction="row"
            alignItems="center"
            sx={{
              height: POPUP_LAYOUT.headerHeight,
              boxSizing: 'border-box',
              pl: `${POPUP_LAYOUT.headerPaddingLeft}px`,
              pr: 2,
              flexShrink: 0,
              bgcolor: '#000',
              color: '#fff',
            }}
          >
            <Typography
              fontWeight={600}
              sx={{
                flex: 1,
                minWidth: 0,
                whiteSpace: 'nowrap',
                overflow: 'hidden',
                textOverflow: 'ellipsis',
                // WPF PopupTitleText 기본 17 SemiBold(TODO61-17).
                // 폐쇄망 theme의 MuiTypography root '&.MuiTypography-body1'(12px)보다 우선하도록 '&&'로 선택자 우선순위를 올린다(TODO61-19).
                '&&': {fontSize: headerFontSize ?? POPUP_DEFAULT_FONT_SIZES.header},
              }}
            >
              {text(popup.title, hidePlaceholders ? '' : '팝업 제목')}
            </Typography>
            {/* WPF PopupWindow.xaml HeaderLogo와 같이 상단 닫기 버튼 없이 오른쪽에 고정 로고(100x24, Uniform, 오른쪽 여백 18)만 표시한다.
                닫기는 하단 버튼 또는 "실제 크기로 보기" 모달의 종료 버튼으로 한다. */}
            <Box
              component="img"
              src={routerUrlOf('/images/popup-header-logo.png')}
              alt=""
              aria-hidden
              draggable={false}
              sx={{ width: 100, height: 24, ml: 1.5, mr: '2px', objectFit: 'contain', flexShrink: 0, pointerEvents: 'none', userSelect: 'none' }}
            />
          </Stack>
        )}
        <Box
          sx={{
            flex: 1,
            minHeight: 0,
            minWidth: 0,
            overflowY: popup.popupType === 'IMAGE' ? 'hidden' : 'auto',
            // VIDEO도 IMAGE처럼 세로 flex로 두어 영상 영역이 남은 높이를 채운다(WPF VideoRow Height="*", TODO61-17).
            ...(popup.popupType === 'IMAGE' || popup.popupType === 'VIDEO' ? {display: 'flex', flexDirection: 'column'} : {}),
            overflowX: 'hidden',
            overflowWrap: 'anywhere',
            // WPF PopupContent Margin="28,24,28,24"는 유형 공통이다(TODO61-17).
            px: `${POPUP_LAYOUT.contentPaddingX}px`, py: `${POPUP_LAYOUT.contentPaddingY}px`,
            ...(isSurvey
              ? {
                  scrollbarWidth: 'thin',
                  scrollbarColor: `${surveyColors.check} transparent`,
                  '&::-webkit-scrollbar': { width: 8 },
                  '&::-webkit-scrollbar-thumb': {
                    bgcolor: surveyColors.check,
                    borderRadius: '4px',
                    '&:hover': { bgcolor: surveyColors.placeholder },
                  },
                }
              : {}),
          }}
        >
          {showContentTitle && (
            <Typography variant="h5" sx={CONTENT_TITLE_SX[isSurvey ? 'SURVEY' : popup.popupType === 'VIDEO' ? 'VIDEO' : 'IMAGE']}>
              {richSurveyTitle ? <PopupRichBlocks blocks={richSurveyTitle} /> : title}
            </Typography>
          )}
          {/* 본문 폰트 크기: 하위 Typography가 상속받도록 inherit 처리(콘텐츠 제목 h5는 제외 — WPF도 제목은 유지).
              SURVEY·QUIZ는 상속하지 않고 SurveyPreview가 WPF와 같은 영역별 크기(선택지 본문-2, 문항 제목 +4, 설명 +1)를 직접 정한다. */}
          <Box
            sx={{
              ...(popup.popupType === 'IMAGE' ? { flex: 1, minHeight: 0, height: '100%', overflow: 'hidden' } : {}),
              ...(popup.popupType === 'VIDEO' ? { flex: 1, minHeight: 0, height: '100%' } : {}),
              ...(!isSurvey
                ? { fontSize: bodyFontSize ?? bodyDefaultFontSize, '& .MuiTypography-root': { fontSize: 'inherit' },
                    // TEXT 본문 줄 높이는 WPF와 같은 round(크기 × 1.6)(2026-11-30). 테마 body1 줄 높이를 쓰지 않는다.
                    ...(popup.popupType === 'TEXT' ? { lineHeight: `${textBodyLineHeight(bodyFontSize ?? bodyDefaultFontSize)}px`, '& .MuiTypography-root': { fontSize: 'inherit', lineHeight: 'inherit' } } : {}) }
                : {}),
            }}
          >
            <PopupBody
              popup={popup}
              videoUnlocked={videoUnlocked}
              naturalImageSize={naturalImageSize}
              fitLayout={fitLayout}
              hidePlaceholders={hidePlaceholders}
              onImageLoad={(size) => setNaturalImage({ url: imageUrl, size })}
              survey={{
                questions: popup.questions,
                answers,
                onAnswer,
                disabled: !videoUnlocked,
                namePrefix,
                quiz: popup.popupType === 'QUIZ',
                bodyFontSize,
              }}
            />
          </Box>
        </Box>
        {/* POL-02-03 : 푸터 역할 — 일반·설문 푸터가 같은 PopupFooter(WPF FooterArea 배치)를 쓴다(TODO61-21).
            나중에 보기는 왼쪽 끝, 안내·다시 보지 않기는 가운데, 버튼은 오른쪽. 설문은 응답 진행 문구(WPF 12)가 길면 줄바꿈한다. */}
        {isSurvey && (
          <PopupFooter
            fontSize={footerFontSize ?? POPUP_DEFAULT_FONT_SIZES.footer}
            wrap="text"
            start={showLaterButton && <PopupFooterButton kind="secondary" onClick={laterPreview}>나중에 보기</PopupFooterButton>}
            status={
              <>
                <Typography id={reasonId} role="status" aria-live="polite" sx={{ color: surveyColors.muted, fontSize: 12 }}>
                  {progress}
                </Typography>
                {submissionStatus && (
                  <Typography role="status" aria-live="polite" sx={{ color: surveyColors.muted, fontSize: 13, whiteSpace: 'pre-line' }}>
                    {submissionStatus}
                  </Typography>
                )}
                {popup.showFooter && popup.showDoNotShowAgain && (
                  <FormControlLabel
                    disabled={!videoUnlocked}
                    control={<Checkbox size="small" sx={{ color: surveyColors.muted, '&.Mui-checked': { color: surveyColors.text } }} />}
                    label={doNotShowAgainLabel(popup.hideDays)}
                  />
                )}
              </>
            }
            end={
              <>
                {showSecondaryClose && (
                  <PopupFooterButton kind="secondary" onClick={() => { resetPreview(); onClose?.(); }}>닫기</PopupFooterButton>
                )}
                {/* 문항 0개는 편집기 저장 검증("문항을 한 개 이상 추가해 주세요.")이 막으므로 미리보기에서도 비활성으로 둔다.
                    필수 문항이 0개(선택 문항만)이면 WPF와 같이 바로 제출할 수 있다. */}
                <PopupFooterButton kind="submit" disabled={submitDisabled} aria-describedby={submitDisabled ? reasonId : undefined} onClick={submitPreview}>
                  제출
                </PopupFooterButton>
              </>
            }
          />
        )}
        {!isSurvey && popup.showFooter && (
          // 좁은 인라인 미리보기·확대 배율에서 줄이 바뀌어도 잘리지 않게 최소 높이로 두고, 확인 버튼은 오른쪽에 둔다(TODO61-18).
          <PopupFooter
            fontSize={footerFontSize ?? POPUP_DEFAULT_FONT_SIZES.footer}
            start={showLaterButton && <PopupFooterButton kind="secondary" onClick={laterPreview}>나중에 보기</PopupFooterButton>}
            status={popup.showDoNotShowAgain ? <FormControlLabel control={<Checkbox size="small" />} label={doNotShowAgainLabel(popup.hideDays)} /> : undefined}
            end={popup.showCloseButton && (
              <PopupFooterButton kind="primary" disabled={footerButtonDisabled} onClick={handleFooter}>
                {linkAction ? '바로가기' : '확인'}
              </PopupFooterButton>
            )}
          />
        )}
      </Paper>
    </Box>
  );
}
