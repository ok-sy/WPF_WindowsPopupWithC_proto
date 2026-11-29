using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Popup.Dtos;
using Popup.Factories;
using Popup.Views.Windows;

/*
 * POL-16-02 : 재현 가능한 검증
 * ■ 본문 줄바꿈·줄 높이 측정(2026-11-30, TODO61-23 글꼴 렌더링 차이)
 * - in : args = --lines <WPF 응답 형식 팝업 배열 JSON> <출력 폴더> <배율 목록(쉼표, 예: 1,1.25,1.5,1.75)>
 * - out: <출력 폴더>/<popupId>.lines.<배율>.json — 본문(PopupContent) 안 보이는 TextBlock마다
 *        { text, top, height, lines: [{ text, top, bottom }] } (흰 판 기준 DIP)
 * - 배율은 VisualTreeHelper.SetRootDpi로 창 루트에 적용한다(Windows 배율 125%·150% 등에서 WPF가 쓰는 픽셀 맞춤·글자 렌더링 조건).
 *   레이아웃 단위는 DIP라 웹 CSS px와 같은 기준으로 비교한다.
 * - 줄은 글자마다 TextPointer.GetCharacterRect의 위쪽 좌표가 바뀌는 곳(또는 LineBreak)에서 나눈다.
 */
internal static class LineCapture
{
    public static int Run(string popupsJson, string outDir, string scales)
    {
        var json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var popups = JsonSerializer.Deserialize<List<PopupResponseDto>>(File.ReadAllText(popupsJson), json)!;
        Directory.CreateDirectory(outDir);
        var scaleList = scales.Split(',').Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToList();
        foreach (var dto in popups)
        foreach (double scale in scaleList)
        {
            var options = PopupFactory.Create(dto);
            options.UseBackgroundOverlay = false;
            var window = new PopupWindow(options) { ShowActivated = false, Left = 0, Top = 0 };
            window.Show();
            VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
            window.InvalidateMeasure();
            window.UpdateLayout();
            for (int i = 0; i < 5; i++)
            {
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                Thread.Sleep(60);
            }
            window.UpdateLayout();
            var outer = (FrameworkElement)window.FindName("PopupOuterGrid");
            var content = (FrameworkElement)window.FindName("PopupContent");
            var blocks = Descendants(content).OfType<TextBlock>()
                .Where(t => t.IsVisible && t.ActualWidth > 0)
                .Select(t => Measure(t, outer))
                .Where(b => b.text.Trim().Length > 0)
                .ToList();
            string name = dto.PopupId + ".lines." + scale.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json";
            File.WriteAllText(Path.Combine(outDir, name), JsonSerializer.Serialize(new
            {
                dpi = VisualTreeHelper.GetDpi(window).DpiScaleX,
                content = Box(content, outer),
                blocks,
            }));
            window.Close();
        }
        Console.WriteLine($"WPF lines captured {popups.Count} × {scaleList.Count}");
        return 0;
    }

    private sealed record Line(string text, double top, double bottom);
    private sealed record Block(string text, double top, double height, double width, List<Line> lines, List<string> runs);

    /* 글자마다 위치를 재어 줄로 묶는다. LineBreak는 강제 줄바꿈으로 본다. */
    private static Block Measure(TextBlock block, FrameworkElement outer)
    {
        var origin = block.TransformToAncestor(outer).Transform(new Point(0, 0));
        var lines = new List<Line>();
        var current = new System.Text.StringBuilder();
        double? lineTop = null, lineBottom = null;
        void Flush()
        {
            if (lineTop != null) lines.Add(new Line(current.ToString(), Math.Round(lineTop.Value + origin.Y, 2), Math.Round(lineBottom!.Value + origin.Y, 2)));
            current.Clear(); lineTop = null; lineBottom = null;
        }
        TextPointer? pointer = block.ContentStart;
        var all = new System.Text.StringBuilder();
        while (pointer != null && pointer.CompareTo(block.ContentEnd) < 0)
        {
            var context = pointer.GetPointerContext(LogicalDirection.Forward);
            if (context == TextPointerContext.Text)
            {
                string run = pointer.GetTextInRun(LogicalDirection.Forward);
                for (int i = 0; i < run.Length; i++)
                {
                    var at = pointer.GetPositionAtOffset(i, LogicalDirection.Forward)!;
                    Rect rect = at.GetCharacterRect(LogicalDirection.Forward);
                    // 크기가 다른 글자가 섞인 줄도 한 줄로 보도록, 지금 줄 상자와 세로로 겹치지 않을 때만 새 줄로 본다.
                    if (lineTop != null && !rect.IsEmpty && rect.Top >= lineBottom!.Value - 0.5) Flush();
                    lineTop ??= rect.Top;
                    lineBottom = Math.Max(lineBottom ?? rect.Bottom, rect.Bottom);
                    current.Append(run[i]);
                    all.Append(run[i]);
                }
                pointer = pointer.GetPositionAtOffset(run.Length, LogicalDirection.Forward);
                continue;
            }
            if (context == TextPointerContext.ElementStart && pointer.GetAdjacentElement(LogicalDirection.Forward) is LineBreak)
            {
                Flush();
                all.Append('\n');
            }
            pointer = pointer.GetNextContextPosition(LogicalDirection.Forward);
        }
        Flush();
        var runs = block.Inlines.OfType<Run>().Select(r => $"{r.FontSize}/{r.FontWeight.ToOpenTypeWeight()}/{r.FontFamily.Source}:{(r.Text.Length > 8 ? r.Text[..8] : r.Text)}").ToList();
        return new Block(all.ToString(), Math.Round(origin.Y, 2), Math.Round(block.ActualHeight, 2), Math.Round(block.ActualWidth, 2), lines, runs);
    }

    private static object? Box(FrameworkElement? element, FrameworkElement outer)
    {
        if (element == null || !element.IsVisible) return null;
        var p = element.TransformToAncestor(outer).Transform(new Point(0, 0));
        return new { x = Math.Round(p.X, 2), y = Math.Round(p.Y, 2), w = Math.Round(element.ActualWidth, 2), h = Math.Round(element.ActualHeight, 2) };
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
}
