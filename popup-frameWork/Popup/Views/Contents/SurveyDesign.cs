using System;
using System.Windows;

namespace Popup.Views.Contents
{
    /*
     * POL-06-03 : 표현·수명
     * ■ 설문 디자인 리소스
     * - in : 없음
     * - out: CreateResources() 공통 스타일(PopupStyles) + 설문 스타일(SurveyStyles.xaml)을 합친 ResourceDictionary
     * - SURVEY·QUIZ(VIDEO+QUIZ 포함) 문항 디자인. 표현만 정하며 답변 계약은 바꾸지 않는다.
     *   흰 콘텐츠, 문항 카드 없이 아래 구분선, 선택 = 공통 강조 #171717 테두리(세로형 행은 + 체크), 글자 #222222.
     * - 2026-12-04 V2 디자인 고정: V1 파일과 appsettings SurveyDesignVersion 선택을 삭제했다.
     *   관리자 웹 미리보기 SurveyPreview.tsx의 surveyDesign과 같은 값이다.
     * - 반드시 정의할 키: SurveyContentBackground(본문·푸터 배경, PopupWindow도 읽음), SurveyChipCheckWidth.
     */
    public static class SurveyDesign
    {
        internal static ResourceDictionary CreateResources()
        {
            var resources = new ResourceDictionary();
            resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/popupSample;component/Views/Windows/PopupStyles.xaml", UriKind.Relative)
            });
            resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/popupSample;component/Views/Contents/SurveyStyles.xaml", UriKind.Relative)
            });
            return resources;
        }
    }
}
