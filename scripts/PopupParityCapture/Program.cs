using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Popup.Dtos;
using Popup.Factories;
using Popup.Views.Windows;

/*
 * POL-16-02 : 재현 가능한 검증
 * ■ 관리자 미리보기·WPF 나란히 비교용 WPF 캡처(2026-11-17)
 * - in : args[0] WPF 응답 형식 팝업 배열 JSON 파일, args[1] 출력 폴더
 * - out: <출력 폴더>/<popupId>.wpf.png(창 내용, 96 DPI = 100% 논리 크기), <popupId>.wpf.json(창 크기·주요 요소 크기,
 *         texts = 보이는 글자 요소별 글자·크기·굵기·패밀리·흰 판 기준 위치, regions = 헤더·본문·푸터·버튼 상자, TODO61-20)
 * - 서버 응답과 같은 JSON을 PopupFactory로 만들고 실제 PopupWindow를 띄워 그린다. Overlay·Demo 미디어는 쓰지 않는다.
 *   주 모니터 배율과 관계없이 96 DPI로 렌더링해 웹 CSS px(deviceScaleFactor 1)와 같은 논리 크기로 비교한다.
 */
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--alerts") return AlertCapture.Run(args[1]);
        if (args.Length == 4 && args[0] == "--lines") return LineCapture.Run(args[1], args[2], args[3]);
        if (args.Length < 2) { Console.Error.WriteLine("usage: PopupParityCapture <popups.json> <outDir> | --alerts <outDir>"); return 2; }
        var json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var popups = JsonSerializer.Deserialize<List<PopupResponseDto>>(File.ReadAllText(args[0]), json)!;
        Directory.CreateDirectory(args[1]);
        foreach (var dto in popups)
        {
            var options = PopupFactory.Create(dto);
            options.UseBackgroundOverlay = false;
            var window = new PopupWindow(options) { ShowActivated = false, Left = 0, Top = 0 };
            window.Show();
            window.UpdateLayout();
            // 레이아웃·지연 로드(서식 문단 기울임 여유, 로컬 이미지 디코딩 등)가 끝나도록 대기열을 비운다.
            for (int i = 0; i < 5; i++)
            {
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                Thread.Sleep(100);
            }
            window.UpdateLayout();
            // 영상 창: WebView2 합성 화면이 새 크기로 다시 그려질 때까지(VideoPopupView.CompositionRefreshDelay 250ms 뒤 실행) 더 기다리고,
            // 캡처 직전 영상 영역 위쪽 60%의 밝은 픽셀 비율(videoFill)을 남긴다. 작은 프레임이 남으면 낮게 나온다(2026-11-25).
            var videoHost = FindWebViewHost(window);
            double? videoFill = null, videoFillEarly = null;
            int? videoTop = null, videoBottom = null;
            if (videoHost != null)
            {
                videoFillEarly = VideoFill(videoHost);   // 원래 캡처 시점(표시 후 약 0.5초) 값. 참고용.
                var waited = System.Diagnostics.Stopwatch.StartNew();
                while (waited.ElapsedMilliseconds < 1500) { window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); Thread.Sleep(20); }
                window.UpdateLayout();
                videoFill = VideoFill(videoHost);
                (videoTop, videoBottom) = VideoMargins(videoHost);
            }
            var root = (FrameworkElement)window.Content;
            // 창 전체(그림자용 바깥 여백 포함)를 그대로 그린 뒤 흰 판(PopupOuterGrid 안쪽)만 잘라 낸다. 배율 변환 없음.
            var outer = (FrameworkElement)window.FindName("PopupOuterGrid");
            int windowWidth = (int)Math.Ceiling(window.ActualWidth), windowHeight = (int)Math.Ceiling(window.ActualHeight);
            var full = new RenderTargetBitmap(windowWidth, windowHeight, 96, 96, PixelFormats.Pbgra32);
            full.Render(window);
            var m = outer.Margin;
            int width = (int)Math.Round(outer.ActualWidth), height = (int)Math.Round(outer.ActualHeight);
            BitmapSource bitmap = new CroppedBitmap(full, new Int32Rect((int)m.Left, (int)m.Top, Math.Min(width, windowWidth - (int)m.Left), Math.Min(height, windowHeight - (int)m.Top)));
            // 영상 창(불투명, 2026-11-25): 실제 화면의 둥근 모서리는 OpaqueWindowCorners가 별도 Win32 모서리 창 4개로 덧그려
            // 본 창만 그리는 RenderTargetBitmap에는 빠진다(모서리가 직각으로 캡처됨). 같은 반지름으로 모서리 밖을 투명하게 잘라 실제 모습과 맞춘다.
            if (!window.AllowsTransparency && options.SizeMode != Popup.Models.PopupSizeMode.Fullscreen)
                bitmap = RoundCorners(bitmap, DefaultWindowRadius());
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(Path.Combine(args[1], dto.PopupId + ".wpf.png"))) encoder.Save(file);
            File.WriteAllText(Path.Combine(args[1], dto.PopupId + ".wpf.json"), JsonSerializer.Serialize(new
            {
                window = new { width = window.ActualWidth, height = window.ActualHeight },
                videoFill,
                videoFillEarly,
                videoTop,
                videoBottom,
                content = new { width, height, margin = m.Left },
                choices = Descendants(root).OfType<System.Windows.Controls.Primitives.ToggleButton>()
                    .Select(c => new { name = System.Windows.Automation.AutomationProperties.GetName(c), c.ActualWidth, c.ActualHeight, c.FontSize }),
                // TODO61-20: 같은 글자끼리 웹과 대조할 수 있도록 보이는 TextBlock 전부(흰 판 기준 좌표).
                // 서식 문단(Inlines)은 Text가 비어 있으므로 Run 글자를 이어 붙이고, Run이 여럿이면 Run마다도 남긴다(웹 span과 대조).
                texts = Descendants(outer).OfType<System.Windows.Controls.TextBlock>()
                    .Where(t => t.IsVisible && t.ActualWidth > 0)
                    .SelectMany(t =>
                    {
                        var runs = t.Inlines.OfType<System.Windows.Documents.Run>().ToList();
                        string text = string.IsNullOrEmpty(t.Text) ? string.Concat(t.Inlines.Select(i => i is System.Windows.Documents.Run r ? r.Text : i is System.Windows.Documents.LineBreak ? "\n" : "")) : t.Text;
                        // Run이 하나뿐이면 그 Run의 실제 크기·굵기·패밀리가 표시값이다(문단 TextBlock 값은 본문 기본값).
                        var style = runs.Count == 1 ? (System.Windows.Documents.TextElement)runs[0] : null;
                        var own = new[] { new { text = text.Trim(), size = style?.FontSize ?? t.FontSize, weight = (style?.FontWeight ?? t.FontWeight).ToOpenTypeWeight(),
                            family = (style?.FontFamily ?? t.FontFamily).Source, box = Box(t, outer) } };
                        return runs.Count > 1
                            ? own.Concat(runs.Select(r => new { text = r.Text.Trim(), size = r.FontSize, weight = r.FontWeight.ToOpenTypeWeight(), family = r.FontFamily.Source, box = Box(t, outer) }))
                            : own;
                    })
                    .Where(t => t.text.Length > 0),
                regions = new
                {
                    header = Box(window.FindName("HeaderArea") as FrameworkElement, outer),
                    title = Box(window.FindName("PopupTitleText") as FrameworkElement, outer),
                    content = Box(window.FindName("PopupContent") as FrameworkElement, outer),
                    footer = Box(window.FindName("FooterArea") as FrameworkElement, outer),
                    buttons = Descendants(outer).OfType<System.Windows.Controls.Button>().Where(x => x.IsVisible && x.ActualWidth > 0)
                        .Select(x => new { text = (x.Content as string) ?? System.Windows.Automation.AutomationProperties.GetName(x), x.FontSize, enabled = x.IsEnabled,
                            // 버튼 크기·상태 표(2026-11-25): 템플릿 Body 테두리의 실제 배경색과 글자색(비활성 트리거 반영 후).
                            bg = ((x.Template?.FindName("Body", x) as System.Windows.Controls.Border)?.Background as SolidColorBrush)?.Color.ToString(),
                            color = (x.Foreground as SolidColorBrush)?.Color.ToString(), box = Box(x, outer) }).ToList(),
                },
            }));
            window.Close();
        }
        Console.WriteLine($"WPF captured {popups.Count}");
        return 0;
    }

    /* 일반 팝업 창의 모서리 반지름(PopupWindow.xaml PopupBodyBorder). 영상 창은 표시 때 0으로 바꾸고 같은 값을 모서리 창에 넘기므로 XAML 값을 읽는다. */
    private static double? s_windowRadius;
    private static double DefaultWindowRadius()
    {
        if (s_windowRadius is double cached) return cached;
        var probe = new PopupWindow(new Popup.Models.PopupOptions { Content = new System.Windows.Controls.TextBlock() });
        double radius = ((System.Windows.Controls.Border)probe.FindName("PopupBodyBorder")).CornerRadius.TopLeft;
        probe.Close();
        return (s_windowRadius = radius).Value;
    }

    /* 비트맵 네 모서리를 반지름 radius로 둥글게 자른다(모서리 밖 투명). */
    private static BitmapSource RoundCorners(BitmapSource source, double radius)
    {
        int w = source.PixelWidth, h = source.PixelHeight;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), radius, radius));
            dc.DrawImage(source, new Rect(0, 0, w, h));
            dc.Pop();
        }
        var rounded = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rounded.Render(visual);
        return rounded;
    }

    /// <summary>흰 판(PopupOuterGrid) 기준 위치·크기. 보이지 않으면 null.</summary>
    private static object? Box(FrameworkElement? element, FrameworkElement outer)
    {
        if (element == null || !element.IsVisible || element.ActualWidth <= 0) return null;
        var p = element.TransformToAncestor(outer).Transform(new Point(0, 0));
        return new { x = Math.Round(p.X, 1), y = Math.Round(p.Y, 1), w = Math.Round(element.ActualWidth, 1), h = Math.Round(element.ActualHeight, 1) };
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    /* 영상 창의 WebView2 합성 컨트롤(보이는 것만). 없으면 null. */
    private static FrameworkElement? FindWebViewHost(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement element && element.GetType().Name.Contains("WebView2") && element.IsVisible) return element;
            var found = FindWebViewHost(child);
            if (found != null) return found;
        }
        return null;
    }

    /*
     * 영상 프레임의 위·아래 검은 여백(px). WebView2 컨트롤만 그려 WPF 컨트롤바 겹침은 빠진다.
     * 한 줄의 절반 넘는 픽셀이 밝으면 영상 줄로 보고 첫·마지막 영상 줄로 여백을 잰다. 영상 줄이 없으면(작은 프레임 고착) (-1, -1).
     * 중앙 정렬(contain)이면 위·아래가 같고, 이전 크기 프레임이 위에 붙으면 위 0·아래 큰 값이 된다(2026-11-25).
     */
    private static (int top, int bottom) VideoMargins(FrameworkElement host)
    {
        int w = (int)Math.Ceiling(host.ActualWidth), h = (int)Math.Ceiling(host.ActualHeight);
        if (w <= 0 || h <= 0) return (-1, -1);
        var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(host);
        var pixels = new byte[w * h * 4];
        bitmap.CopyPixels(pixels, w * 4, 0);
        int first = -1, last = -1;
        for (int y = 0; y < h; y++)
        {
            int lit = 0;
            for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; if (pixels[i] + pixels[i + 1] + pixels[i + 2] > 60) lit++; }
            if (lit > w / 2) { if (first < 0) first = y; last = y; }
        }
        return first < 0 ? (-1, -1) : (first, h - 1 - last);
    }

    /* 영상 영역 위쪽 60%(컨트롤바 위)의 밝은 픽셀 비율. 플레이어를 채운 프레임은 0.7 이상, 왼쪽 위 작은 프레임은 0.1 아래. */
    private static double? VideoFill(FrameworkElement host)
    {
        int w = (int)Math.Ceiling(host.ActualWidth), h = (int)Math.Ceiling(host.ActualHeight);
        if (w <= 0 || h <= 0) return null;
        var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(host);
        var pixels = new byte[w * h * 4];
        bitmap.CopyPixels(pixels, w * 4, 0);
        int lit = 0, total = 0;
        for (int y = 0; y < h * 6 / 10; y++)
            for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; total++; if (pixels[i] + pixels[i + 1] + pixels[i + 2] > 60) lit++; }
        return Math.Round((double)lit / total, 2);
    }
}
