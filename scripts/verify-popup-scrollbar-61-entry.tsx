import { createRoot } from 'react-dom/client';
import { Global } from '@emotion/react';
import { ThemeProvider, createTheme, CssBaseline } from '@mui/material';
import PopupPreview from '../zero-rule-web/main/src/features/PopupcommonComponent/PopupPreview';
import { closedNetGlobalStyle } from '../zero-rule-web/main/styles/globalStyle';
// POL-02-01 : 창 구조
// ■ 팝업 공통 스크롤바 검증 진입점(TODO61-23 후속, 2026-12-04). window.scenario로 스크롤이 생기는 팝업을 고정 크기 상자에 그린다.
const root = createRoot(document.getElementById('root')!);
const theme = createTheme({typography: {fontFamily: '"Malgun Gothic", Arial, sans-serif'}});
const lines = (count: number, label: string) => Array.from({length: count}, (_, i) => `${i + 1}${label}`).join('\n');
const option = (optionId: number, text: string) => ({optionId, value: String(optionId), text, sortOrder: optionId, isCorrect: false});
const surveyQuestions = Array.from({length: 6}, (_, i) => ({questionId: i + 1, title: `문항 ${i + 1}`, questionType: 'SINGLE_CHOICE',
  optionLayout: 'VERTICAL', isRequired: false, isScored: false, sortOrder: i + 1, options: [option(i * 10 + 1, '매우 그렇다'), option(i * 10 + 2, '보통이다'), option(i * 10 + 3, '아니다')]}));
(window as any).scenario = (name: string, globalStyle: boolean) => {
  const base = {popupId: 'SB-' + name, title: '스크롤 확인', sizeMode: 'FIXED', width: 600, height: 420, widthRatio: .5, heightRatio: .5,
    minimumWidth: 300, minimumHeight: 300, maximumWidth: 1200, maximumHeight: 900, showHeader: true, showCloseButton: true, showFooter: true,
    showDoNotShowAgain: false, showLater: false, questions: [] as any[]};
  const popups: Record<string, any> = {
    text: {...base, popupType: 'TEXT', content: {showPlainText: true, plainText: lines(60, '번째 줄 스크롤 확인용 본문입니다.')}},
    textVeryLong: {...base, popupType: 'TEXT', content: {showPlainText: true, plainText: lines(1500, '')}},
    survey: {...base, popupType: 'SURVEY', width: 640, height: 460, questions: surveyQuestions, content: {surveyTitle: '설문', description: '설명'}},
    image: {...base, popupType: 'IMAGE', width: 640, height: 560, content: {imageSizeMode: 'ADAPTIVE', showDescription: true, imageTitle: '',
      imageUrl: 'data:image/svg+xml,' + encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" width="400" height="300"><rect width="400" height="300" fill="#0090ff"/></svg>'),
      description: Array.from({length: 200}, (_, i) => `설명${i + 1}`).join(' ')}},
  };
  const popup = popups[name];
  root.render(<ThemeProvider theme={theme}><CssBaseline/>{globalStyle && <Global styles={closedNetGlobalStyle('on')}/>}
    <div data-testid="frame" style={{width: popup.width, height: popup.height}}>
      <PopupPreview key={name + globalStyle} popup={popup} showBackground={false}/>
    </div></ThemeProvider>);
};
