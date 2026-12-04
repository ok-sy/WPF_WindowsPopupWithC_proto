using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Popup.Views.Windows
{
    /*
     * POL-02-01 : 창 구조
     * ■ 팝업 공통 스크롤바 치수(TODO61-23 후속, 2026-12-04)
     * - 폐쇄망 웹 전역 CSS(globalStyle.ts)의 스크롤바를 기준으로 한다. 원문:
     *     ::-webkit-scrollbar { width: 15px; }
     *     ::-webkit-scrollbar-thumb { background-color: #c4c4c4; border: 4px solid transparent; border-radius: 8px; background-clip: padding-box; }
     * - Edge(Chromium) 100% 실측: 세로 폭·가로 높이 15, Thumb 채색 7(사방 4 투명), 위아래 화살표·트랙 색 없음,
     *   hover·active 변화 없음, Thumb 최소 길이 17(채색 9). 관리자 웹 미리보기 popupScrollbar.ts와 같은 값이다.
     * - 스타일은 PopupStyles.xaml PopupScrollBarStyle(팝업 리소스 범위의 암시적 ScrollBar 스타일)이다.
     */
    public static class PopupScrollBar
    {
        public const double Thickness = 15;
        public const double ThumbInset = 4;
        public const double MinThumbLength = 17;

        /* PopupWindow.xaml PopupContent Margin(28,24,28,24)과 같은 본문 여백. 웹 POPUP_LAYOUT.contentPaddingX·Y. */
        public const double BodyPaddingX = 28;
        public const double BodyPaddingY = 24;

        /*
         * ■ 스크롤 영역을 본문 끝까지 넓히기(웹 구조와 같게, 2026-12-04)
         * - in : scroll 넓힐 ScrollViewer · content 스크롤 안 내용 · top/bottom 위·아래도 본문 끝에 닿는지(위아래에 고정 영역이 없을 때 true)
         * - out: scroll.Margin을 본문 여백만큼 음수로, content.Margin에 같은 값을 더한다. 여러 번 불러도 결과가 같다.
         * - 웹 미리보기는 본문 상자 하나가 padding 28/24를 안에 품고 스크롤한다. 그래서 스크롤바가 본문 오른쪽 끝에 붙고
         *   여백도 내용과 함께 스크롤된다(내용이 머리글 아래 24 지점에서 끊기지 않음). WPF도 같은 모양이 되도록
         *   PopupContent 여백(28,24)은 그대로 두고 스크롤 영역만 그 여백 밖까지 넓힌 뒤 내용에 여백을 되돌려 준다.
         *   좌우는 항상, 위아래는 고정 영역(설문 머리말·제출 영역, TEXT 하단 설명 등)이 없는 쪽만 넓힌다.
         */
        public static void BleedToBody(System.Windows.Controls.ScrollViewer scroll, FrameworkElement content, bool top, bool bottom)
        {
            Thickness baseMargin = BaseMargins.GetValue(content, c => new BleedBase(c.Margin)).Margin;
            double y0 = top ? BodyPaddingY : 0, y1 = bottom ? BodyPaddingY : 0;
            scroll.Margin = new Thickness(-BodyPaddingX, -y0, -BodyPaddingX, -y1);
            content.Margin = new Thickness(baseMargin.Left + BodyPaddingX, baseMargin.Top + y0,
                baseMargin.Right + BodyPaddingX, baseMargin.Bottom + y1);
        }

        // 처음 넓힐 때의 내용 여백(XAML 값). 다시 불러도 여백이 겹쳐 더해지지 않게 보관한다.
        private sealed record BleedBase(Thickness Margin);
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FrameworkElement, BleedBase> BaseMargins = new();
    }

    /*
     * ■ Thumb 최소 길이 보정
     * - in : values[0] ScrollBar.ViewportSize · values[1] Maximum - Minimum(스크롤 가능 거리) · values[2] Track 길이(ActualHeight/Width)
     * - out: Track에 넘길 ViewportSize. Thumb가 MinThumbLength보다 짧아질 때만 키운다.
     * - WPF Track은 Thumb 길이 = 트랙 × 뷰포트 / (거리 + 뷰포트)로 정하고 최소값을 시스템 값(약 8)으로 둔다.
     *   뷰포트를 키워 Thumb 길이를 17로 맞추면 위치 계산·끌기도 같은 길이 기준으로 함께 맞춰진다(웹 Chromium과 같은 방식).
     */
    public sealed class PopupScrollViewportConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 3 || values[0] is not double viewport || values[1] is not double range || values[2] is not double track)
                return values.Length > 0 && values[0] is double v ? v : 0d;
            return Inflate(viewport, range, track);
        }

        public static double Inflate(double viewport, double range, double track)
        {
            double min = PopupScrollBar.MinThumbLength;
            if (!double.IsFinite(viewport) || !double.IsFinite(range) || range <= 0 || track <= min) return viewport;
            return Math.Max(viewport, min * range / (track - min));
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
