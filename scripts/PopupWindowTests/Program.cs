using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Popup.Factories;
using Popup.Models;
using Popup.Services;
using Popup.Views.Contents;
using Popup.Views.Windows;

/*
 * POL-02-02 : 종료 제어
 * POL-05-02 : 완료·화면 이탈
 * POL-05-03 : 결합 화면
 * POL-04-01 : 공통 크기 입력
 * POL-01-03 : 최소 크기
 * POL-16-02 : 재현 가능한 검증
 * ■ PopupWindow 회귀 검증(저장소 추적)
 * - in : 없음
 * - out: 콘솔 PASS 검사 건수 · 실패 시 Exception(메시지)
 * - 검사 항목(앞 표식은 검사 메시지 태그와 대응한다):
 * A1  '{N}일간 보지 않기' 문구가 실제 숨김 일수(서버 hideDays, 없으면 30)와 같은지,
 * A10 외부 닫기(Alt+F4 등)는 시청 기준이 아니라 Overlay로만 판단: Overlay 꺼짐이면 시청 전에도 닫히고,
 *     켜짐이면 시청 후에도 막히며 앱 종료(Application.Shutdown과 같은 InternalClose(shutdown, ignoreCancel))는 항상 닫히는지.
 *     구 서버가 보낸 allowCloseBeforeComplete는 무시되는지
 * 50-B displayMode(효과 없는 계약 필드)가 모르는 값·null이어도 팝업 생성이 실패하지 않는지
 * 43  완료 조건 버튼 표현: VIDEO 미달 닫기 비활성·사유 문구·도달/재생 실패 후 활성, VIDEO+QUIZ 잠금 사유 문구,
 *     보조 닫기 표시 규칙, QUIZ 미달 안내의 틀린 문항 번호
 * 52-4 useBackgroundOverlay를 생략한 서버 응답(JSON)이 기본 true로 해석되어 모든 유형에서 Overlay가 표시되는지(명시 false는 그대로)
 * 53-16 시청 비율 경계(일반 VIDEO·VIDEO+QUIZ·Demo가 서버와 같은 4자리 내림 판정·code)와 VIDEO+QUIZ 퀴즈 머리말 중복 숨김(50-D3·D4)
 * 57  완료 전 닫기 옵션 폐기: 화면 버튼은 completionRatio, 외부 닫기는 Overlay, 완료 전 연기는 showLater
 * 58  IMAGE 공통 popup.width/height: ADAPTIVE는 창 전체, FIT_TO_IMAGE는 이미지 콘텐츠 영역(부가 영역은 더함),
 *     생략 축·구 서버 content.width/height 임시 호환(최상위 우선), 다른 유형 기본 900×620 유지
 * 60  VIDEO+QUIZ 재생 영역 = 원본 비율 × 실제 너비(메타데이터 전 16:9, 세로 영상 상한, 잘못된 크기·이전 문서 메시지 무시,
 *     크기 갱신이 시청량·잠금에 영향 없음, 단독 VIDEO는 기존 * 행)
 * 59  VIDEO+QUIZ 영상·퀴즈 사이 시스템 안내 제거(전용 행 없음), 푸터 숨김 시 본문 제출 영역의 잠금 사유
 * 52-2 나중에 보기: showFooter·showLater 표시 규칙, 버튼으로 닫으면 LATER(다시 보지 않기·영상 시청량보다 우선),
 *      완료 전 닫기 잠금(VIDEO·VIDEO+QUIZ) 중에도 닫힘, Overlay 출구로 인정
 * 44  Background Overlay 켜짐: Alt+F4·시스템 메뉴 닫기·외부 WM_CLOSE 취소, 앱 닫기 경로 허용, 화면 출구가 없으면 허용,
 *     Overlay 꺼짐 기존 동작, Esc 무시, 창 제목, 앱 종료 시 결과 저장(결함 1), 생성 실패 시 Overlay 정리(결함 2)
 * 실제 PopupFactory·PopupWindow·PopupManager 경로로 확인한다. 로컬 전용 Popup.BehaviorTests의 같은 검증을 옮겨
 * 다른 환경에서도 같은 명령으로 재현할 수 있게 둔다. 실제 창을 잠깐 띄운다.
 *   실행: dotnet run --project scripts/PopupWindowTests
 * 내부(internal·private) 멤버는 리플렉션으로 접근하므로 이름을 바꾸면 이 검증도 함께 고친다.
 */
internal static class Program
{
    /* POL-14-02 : Demo 모드 — DemoPopupDataService.CreatePopups의 유형 필터를 삭제해 테스트에서 같은 기준(DemoPopupGateway.Candidates와 동일)으로 고른다. */
    private static List<Popup.Dtos.PopupResponseDto> DemoPopups(string type) => DemoPopupDataService.CreatePopups()
        .Where(p => DemoPopupDataService.MatchesFilter(p, type))
        .ToList();

    private static int _checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++;
    }

    /* POL-02-02 : 종료 제어 — 구 서버 응답처럼 폐기된 allowCloseBeforeComplete를 넣은 JSON을 실제 조회와 같은 옵션으로 역직렬화한다(무시되어야 한다). */
    private static Popup.Dtos.PopupResponseDto WithLegacyAllowClose(Popup.Dtos.PopupResponseDto dto, bool allowClose)
    {
        var json = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
        var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(dto, json))!.AsObject();
        node["allowCloseBeforeComplete"] = allowClose;
        return System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.PopupResponseDto>(node.ToJsonString(), json)!;
    }

    private static Popup.Dtos.PopupResponseDto WithContent(Popup.Dtos.PopupResponseDto dto, Action<System.Text.Json.Nodes.JsonObject> change)
    {
        var json = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
        var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(dto, json))!.AsObject();
        change(node["content"]!.AsObject());
        return System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.PopupResponseDto>(node.ToJsonString(), json)!;
    }

    private static VideoProgressSnapshot Snapshot(decimal watched, decimal position = 100) => new()
    {
        DurationSeconds = 100, PositionSeconds = position, MaximumPositionSeconds = position, WatchedSeconds = watched
    };

    [STAThread]
    private static void Main(string[] args)
    {
        // 인자로 검사 이름 일부를 주면 그 검사만 실행한다(예: QuizResult). 인자가 없으면 전체를 순서대로 실행한다.
        if (args.Length > 0)
        {
            var selected = typeof(Program).GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
                .Where(m => m.Name.StartsWith("Check") && m.GetParameters().Length == 0 && args.Any(a => m.Name.Contains(a, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            foreach (var method in selected)
            {
                try { method.Invoke(null, null); }
                catch (TargetInvocationException e) when (e.InnerException != null) { throw e.InnerException; }
            }
            Console.WriteLine($"PASS: {_checks} popup window checks ({string.Join(", ", selected.Select(m => m.Name))})");
            return;
        }
        CheckHideDaysLabel50();
        CheckVideoClose50();
        CheckDisplayModeIgnored50();
        CheckVideoFooter43();
        CheckVideoQuizFooter43();
        CheckVideoQuizNotice59();
        CheckVideoQuizAspect60();
        CheckImageSize58();
        CheckMinimumSize68();
        CheckCloseButtonAfterDisplayChange();
        CheckServerSampleResponses();
        CheckAuxClose43();
        CheckQuizFailedMessage43();
        CheckQuizResultNoticeQ3();
        CheckRequiresPassingS7();
        CheckOxQuestion73();
        CheckAreaFontSizes20261117();
        CheckOverlayKeyboardClose44();
        CheckShutdownSavesResult44();
        CheckOwnerCloseSavesResult();
        CheckRegressionB2356();
        CheckSurveyCompletedNotice();
        CheckBackgroundStartupA16();
        CheckVersionInfo20261202();
        CheckOverlayCleanupOnFailure44();
        CheckDisplayChangeRecovery76();
        CheckOverlayDefault52();
        CheckVideoCompletion53();
        CheckLater52();
        CheckSurveyColors();
        CheckFooterButtonHeight61_18();
        CheckQuizSelectionLimit();
        CheckSameTextOptionIds56();
        CheckTextLayoutDemos61_23();
        CheckPopupScrollBar61_23();
        Console.WriteLine($"PASS: {_checks} popup window checks (design 50 A1·B, 43, 44, 52-2, 52-4, 52-5, 53-16, 57, 58, 59, 60, 65·70, 68, 76)");
    }

    /*
     * POL-14-02 : Demo 모드 — 글자 배치 비교용 TEXT 샘플(2026-11-30, TODO61-23).
     * 선택했을 때만 그 샘플이 나오고(TEXT 유형 필터에는 빠짐), 설정한 창 크기·본문 줄 높이(round(크기 × 1.6))·서식 문단 수로 뜬다.
     */
    private static void CheckTextLayoutDemos61_23()
    {
        var all = DemoPopupDataService.CreatePopups();
        var ids = new[] { "DEMO-TEXT-PLAIN-LONG", "DEMO-TEXT-BODY18", "DEMO-TEXT-FONTS", "DEMO-TEXT-SIZES", "DEMO-TEXT-NARROW" };
        Check(ids.All(id => all.Count(p => p.PopupId == id) == 1) && ids.All(id => DemoPopups(id).Single().PopupId == id)
              && DemoPopups("TEXT").Select(p => p.PopupId).SequenceEqual(new[] { "DEMO-TEXT-001" })
              && all.Where(p => DemoPopupDataService.MatchesFilter(p, null)).Count() == all.Count,
            "[61-23 demo] text layout samples are selectable one by one and stay out of the TEXT type filter");
        var expected = new Dictionary<string, (double w, double h, double font, double line, int paragraphs)>
        {
            ["DEMO-TEXT-PLAIN-LONG"] = (560, 520, 15, 24, 0), ["DEMO-TEXT-BODY18"] = (640, 560, 18, 29, 0),
            ["DEMO-TEXT-FONTS"] = (720, 640, 15, 24, 6), ["DEMO-TEXT-SIZES"] = (720, 820, 15, 24, 9), ["DEMO-TEXT-NARROW"] = (360, 520, 15, 24, 0),
        };
        foreach (var (id, e) in expected)
        {
            var opened = OpenPopup(id);
            try
            {
                opened.Window.UpdateLayout();
                var view = (FrameworkElement)opened.Options.Content!;   // 본문 이름은 TextPopupView 이름 범위에 있다.
                var plain = (TextBlock)view.FindName("PlainTextBlock");
                var rich = (StackPanel)view.FindName("RichTextPanel");
                var paragraphs = rich.Children.OfType<TextBlock>().ToList();
                var body = e.paragraphs == 0 ? new List<TextBlock> { plain } : paragraphs;
                Check(Math.Abs(opened.Window.Width - e.w) < 0.5 && Math.Abs(opened.Window.Height - e.h) < 0.5
                      && paragraphs.Count == e.paragraphs && (e.paragraphs == 0 ? plain.IsVisible && plain.Text.Length > 0 : !plain.IsVisible)
                      && body.All(t => t.FontSize == e.font && t.LineHeight == e.line),
                    $"[61-23 demo] {id} opens {e.w}x{e.h} with {e.paragraphs} rich paragraphs and body {e.font}/{e.line}: "
                    + $"{opened.Window.Width}x{opened.Window.Height}, {paragraphs.Count}, {string.Join(",", body.Select(t => t.FontSize + "/" + t.LineHeight))}");
            }
            finally { opened.Window.Close(); }
        }
    }

    /* POL-09-02 : 조회 응답 — displayMode는 효과 없는 계약 필드라 WPF가 읽지 않는다. 모르는 값·null이어도 팝업 생성이 실패하지 않는다. */
    private static void CheckDisplayModeIgnored50()
    {
        foreach (string? mode in new[] { "SEQUENTIAL", "SIMULTANEOUS", "UNKNOWN", "", null })
        {
            var dto = DemoPopups("TEXT").Single();
            dto.DisplayMode = mode!;
            Exception? error = null;
            try { PopupFactory.Create(dto); } catch (Exception exception) { error = exception; }
            Check(error == null, $"[설계 50-B] displayMode '{mode ?? "null"}' does not fail popup creation: {error?.Message}");
        }
    }

    /* POL-10-03 : 완료·숨김·연기 — 체크박스 문구와 HIDDEN 결과의 hideDays가 같은 값(서버 값, 없으면 30)이다. */
    private static void CheckHideDaysLabel50()
    {
        foreach ((int? days, int expected) in new (int?, int)[] { (7, 7), (null, 30) })
        {
            var dto = DemoPopups("TEXT").Single();
            dto.HideDays = days;
            dto.ShowFooter = true;
            dto.ShowDoNotShowAgain = true;
            var options = PopupFactory.Create(dto);
            var window = new PopupWindow(options);
            var checkBox = (CheckBox)window.FindName("DoNotShowAgainCheckBox");
            Check((string)checkBox.Content == $"{expected}일간 보지 않기" && checkBox.Visibility == Visibility.Visible,
                $"[설계 50 A1] hideDays {days?.ToString() ?? "null"} label is '{checkBox.Content}'");
            var hidden = new PopupResultBuilder(options.PopupId, options.HideDays).BuildClosed(DateTimeOffset.Now, true);
            Check(hidden.HideDays == expected, $"[설계 50 A1] HIDDEN hideDays {hidden.HideDays} matches label {expected}");
            window.Close();
        }
    }

    /*
     * POL-02-02 : 종료 제어
     * 외부 닫기(Alt+F4·Window.Close 등 OnClosing 경로)는 시청 기준이 아니라 Background Overlay로만 판단한다.
     * (이전의 allowCloseBeforeComplete=false 시청 전 창 닫기 취소 동작을 대체한다.)
     *  - Overlay 꺼짐: VIDEO·VIDEO+QUIZ 모두 시청 전에도 닫힌다.
     *  - Overlay 켜짐(화면 출구 있음): 시청 전·후, 재생 실패 모두 외부 닫기를 막는다(시청을 마쳐도 Alt+F4 자동 허용 없음).
     *  - 앱 종료는 항상 닫힌다. 구 서버의 allowCloseBeforeComplete 값은 결과를 바꾸지 않는다.
     */
    private static void CheckVideoClose50()
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var onClosing = typeof(PopupWindow).GetMethod("OnClosing", flags)!;
        var internalClose = typeof(Window).GetMethod("InternalClose", flags, null, new[] { typeof(bool), typeof(bool) }, null);
        Check(internalClose != null, "[TODO57] WPF Window.InternalClose(shutdown, ignoreCancel) is available for the shutdown check");
        var latest = typeof(VideoPopupView).GetField("_latestProgress", flags)!;
        (PopupWindow Window, VideoPopupView Video, Func<bool> Closed) Open(string type, bool overlay, bool? legacyAllowClose = null)
        {
            var dto = DemoPopups(type).Single();
            dto.CompletionRatio = 0.8;
            dto.ShowFooter = true;
            dto.ShowLater = false;
            if (legacyAllowClose is bool allow) dto = WithLegacyAllowClose(dto, allow);
            var options = PopupFactory.Create(dto);
            options.UseBackgroundOverlay = overlay;
            var video = options.Content as VideoPopupView ?? ((VideoQuizPopupView)options.Content!).Video;
            var window = new PopupWindow(options);
            bool closed = false;
            window.Closed += (_, _) => closed = true;
            window.Show();
            typeof(VideoPopupView).GetProperty("HasPlaybackFailed")!.SetValue(video, false);
            return (window, video, () => closed);
        }
        bool CancelledByOnClosing(PopupWindow window)
        {
            var args = new CancelEventArgs();
            onClosing.Invoke(window, new object[] { args });
            return args.Cancel;
        }

        foreach (string type in new[] { "VIDEO", "VIDEO_QUIZ" })
        {
            // Overlay 꺼짐: 시청 전에도 외부 닫기가 된다(구 allowCloseBeforeComplete=false를 보내도 같다).
            foreach (bool? legacy in new bool?[] { null, false })
            {
                var off = Open(type, overlay: false, legacy);
                latest.SetValue(off.Video, Snapshot(10));
                Check(!CancelledByOnClosing(off.Window), $"[TODO57] {type} overlay off: external close before watching is allowed (legacy {legacy?.ToString() ?? "none"})");
                off.Window.Close();
                Check(off.Closed(), $"[TODO57] {type} overlay off: Window.Close before watching closes (legacy {legacy?.ToString() ?? "none"})");
            }

            // Overlay 켜짐: 시청 전·후 모두 외부 닫기를 막는다(구 allowCloseBeforeComplete=true여도 같다).
            foreach (bool? legacy in new bool?[] { null, true })
            {
                var on = Open(type, overlay: true, legacy);
                Check(CancelledByOnClosing(on.Window), $"[TODO57] {type} overlay on: external close before watching is cancelled (legacy {legacy?.ToString() ?? "none"})");
                on.Window.Close();
                Check(!on.Closed() && on.Window.IsVisible, $"[TODO57] {type} overlay on: Window.Close before watching keeps the window");
                Report(on.Video, Snapshot(80));
                Check(CancelledByOnClosing(on.Window), $"[TODO57] {type} overlay on: watching does not auto-allow external close");
                // 앱 종료(Application.Shutdown → InternalClose(true, true))는 Overlay·시청과 관계없이 닫힌다.
                internalClose!.Invoke(on.Window, new object[] { true, true });
                Check(on.Closed(), $"[TODO57] {type} overlay on: application shutdown closes");
            }
        }

        // Overlay 켜짐 + 재생 실패: 화면 닫기 수단이 생기므로 외부 닫기는 계속 막고 버튼으로 닫는다.
        var failed = Open("VIDEO", overlay: true);
        FailPlayback(failed.Video);
        Check(CancelledByOnClosing(failed.Window), "[TODO57] VIDEO overlay on: playback failure keeps the overlay rule for external close");
        Click(failed.Window, (Button)failed.Window.FindName("FooterCloseButton"));
        Check(failed.Closed(), "[TODO57] VIDEO overlay on: playback failure closes from the enabled footer button");
    }

    /* ───────────────────────── 공통 도우미(완료 조건 버튼·Overlay 키보드 종료) ───────────────────────── */

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    private const uint WM_CLOSE = 0x0010;
    private const uint WM_SYSCOMMAND = 0x0112;
    private static readonly IntPtr SC_CLOSE = new(0xF060);

    private sealed record Opened(PopupWindow Window, PopupOptions Options, Func<bool> Closed)
    {
        public T Find<T>(string name) => (T)Window.FindName(name);
        public VideoPopupView? Video => Options.Content as VideoPopupView ?? (Options.Content as VideoQuizPopupView)?.Video;
    }

    private static Opened OpenPopup(string type, Action<Popup.Dtos.PopupResponseDto>? configure = null, bool overlay = false,
        Func<Popup.Dtos.PopupResponseDto, Popup.Dtos.PopupResponseDto>? transform = null)
    {
        var dto = DemoPopups(type).Single();
        configure?.Invoke(dto);
        if (transform != null) dto = transform(dto);
        var options = PopupFactory.Create(dto);
        options.UseBackgroundOverlay = overlay;   // PopupWindow 단독 검증이라 실제 Overlay 창은 띄우지 않는다(정책 판단만 이 값을 본다)
        var window = new PopupWindow(options);
        bool closed = false;
        window.Closed += (_, _) => closed = true;
        window.Show();
        var opened = new Opened(window, options, () => closed);
        if (opened.Video != null) SetPlaybackFailed(opened.Video, false);
        return opened;
    }

    /*
     * POL-02-01 : 창 구조 — 영상 창 크기 맞춤(2026-11-24).
     * 일반 창은 창 안쪽 24 DIP 그림자 여백 안에 흰 판(창 - 48)을 그리고, 영상 창은 여백 없는 불투명 창이다.
     * 영상 창은 사방 24씩 작게 만들고 위치도 그만큼 안쪽으로 옮겨, 같은 설정이면 보이는 판이 TEXT 흰 판과 같은 크기·자리에 놓인다.
     * FIXED·RATIO·AUTO 최대(작업 영역 90%) 모두 같은 규칙, FULLSCREEN은 그대로 화면 전체.
     */
    private static void CheckVideoWindowInset()
    {
        Rect PlateOnScreen(PopupWindow window)
        {
            window.UpdateLayout();
            var plate = (FrameworkElement)window.FindName("PopupBodyBorder");
            var origin = plate.TranslatePoint(new Point(0, 0), window);
            return new Rect(window.Left + origin.X, window.Top + origin.Y, plate.ActualWidth, plate.ActualHeight);
        }
        bool Near(Rect a, Rect b) => Math.Abs(a.X - b.X) < 1 && Math.Abs(a.Y - b.Y) < 1 && Math.Abs(a.Width - b.Width) < 1 && Math.Abs(a.Height - b.Height) < 1;
        foreach (var (mode, position, w, h) in new[] { ("FIXED", "CENTER", 800, 600), ("FIXED", "TOP_LEFT", 800, 600), ("FIXED", "BOTTOM_RIGHT", 800, 600), ("RATIO", "CENTER", 800, 600), ("FIXED", "CENTER", 720, 900) })
        {
            void Configure(Popup.Dtos.PopupResponseDto dto)
            {
                dto.SizeMode = mode; dto.Width = w; dto.Height = h; dto.WidthRatio = 0.5; dto.HeightRatio = 0.6;
                dto.PopupPosition = position; dto.ShowFooter = true;
                dto.MinimumWidth = 300; dto.MinimumHeight = 300; dto.MaximumWidth = 1200; dto.MaximumHeight = 900;   // 데모 데이터의 유형별 최소·최대 차이를 없앤다
            }
            var text = OpenPopup("TEXT", Configure);
            Rect textPlate = PlateOnScreen(text.Window);
            foreach (var type in new[] { "VIDEO", "VIDEO_QUIZ" })
            {
                var video = OpenPopup(type, Configure);
                Rect videoPlate = PlateOnScreen(video.Window);
                Check(Near(videoPlate, textPlate) && Math.Abs(video.Window.ActualWidth - (text.Window.ActualWidth - 48)) < 1,
                    $"[video inset] {type} {mode} {position} {w}x{h}: video plate {videoPlate} matches TEXT plate {textPlate} (window {video.Window.ActualWidth} vs {text.Window.ActualWidth})");
                // 표시된 창의 재계산(배율·작업 영역 변경 경로)에서도 두 번 줄지 않는다. 요청 높이 = 최대 높이(900)일 때 WPF가 MaxHeight 축소에 맞춰
                // Height를 먼저 낮추던 문제(900 → 804) 회귀 검사.
                var refresh = typeof(PopupWindow).GetMethod("RefreshForDisplayChange", BindingFlags.Instance | BindingFlags.NonPublic)!;
                refresh.Invoke(video.Window, null); refresh.Invoke(text.Window, null);
                Rect refreshed = PlateOnScreen(video.Window);
                Check(Near(refreshed, PlateOnScreen(text.Window)), $"[video inset] {type} {mode} {position} {w}x{h}: plate stays after a display refresh ({refreshed})");
                ShutdownClose(video.Window);
            }
            ShutdownClose(text.Window);
        }
        // 최대 크기: 작업 영역 90% 상한에서도 영상 판 = TEXT 판.
        Rect area = SystemParameters.WorkArea;
        var bigText = OpenPopup("TEXT", dto => { dto.SizeMode = "FIXED"; dto.Width = 9000; dto.Height = 9000; dto.MinimumWidth = 300; dto.MinimumHeight = 300; dto.MaximumWidth = 9000; dto.MaximumHeight = 9000; dto.ShowFooter = true; });
        var bigVideo = OpenPopup("VIDEO", dto => { dto.SizeMode = "FIXED"; dto.Width = 9000; dto.Height = 9000; dto.MinimumWidth = 300; dto.MinimumHeight = 300; dto.MaximumWidth = 9000; dto.MaximumHeight = 9000; dto.ShowFooter = true; });
        Check(Near(PlateOnScreen(bigVideo.Window), PlateOnScreen(bigText.Window)) && bigVideo.Window.ActualWidth <= area.Width * 0.9 - 48 + 1,
            $"[video inset] capped size: video plate {PlateOnScreen(bigVideo.Window)} matches TEXT plate {PlateOnScreen(bigText.Window)}");
        ShutdownClose(bigVideo.Window); ShutdownClose(bigText.Window);
        // 최소 크기 300: 영상 창 252(= TEXT 흰 판).
        var smallVideo = OpenPopup("VIDEO", dto => { dto.SizeMode = "FIXED"; dto.Width = 100; dto.Height = 100; dto.MinimumWidth = 300; dto.MinimumHeight = 300; dto.ShowFooter = true; });
        smallVideo.Window.UpdateLayout();
        Check(Math.Abs(smallVideo.Window.MinWidth - 252) < 1 && Math.Abs(smallVideo.Window.ActualWidth - 252) < 1,
            $"[video inset] minimum 300 window becomes a 252 video window ({smallVideo.Window.ActualWidth}, min {smallVideo.Window.MinWidth})");
        ShutdownClose(smallVideo.Window);
        // WebView2 합성 화면 다시 그리기(2026-11-25): 크기가 자리 잡은 뒤 실행되고, 너비를 원래(자동)로 되돌리며, 스스로 다시 예약하며 반복하지 않는다.
        var composed = OpenPopup("VIDEO_QUIZ", dto => { dto.SizeMode = "FIXED"; dto.Width = 720; dto.Height = 900; dto.ShowFooter = true; });
        var web = (FrameworkElement)composed.Video!.FindName("VideoWebView");
        void Pump(int ms) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (sw.ElapsedMilliseconds < ms) { composed.Window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); System.Threading.Thread.Sleep(20); } }
        Pump(2500);
        var countProperty = typeof(VideoPopupView).GetProperty("CompositionRefreshCount", BindingFlags.Instance | BindingFlags.NonPublic)!;
        int Count() => (int)countProperty.GetValue(composed.Video)!;
        int settled = Count();
        Pump(1500);
        Check(web.Visibility != Visibility.Visible || (settled >= 1 && settled <= 4 && Count() == settled && double.IsNaN(web.Width)),
            $"[video composition] refresh runs after the size settles, restores the width and does not loop (count {settled} → {Count()}, width {web.Width}, visible {web.Visibility})");
        ShutdownClose(composed.Window);
        // FULLSCREEN은 줄이지 않는다.
        var full = OpenPopup("VIDEO", dto => { dto.SizeMode = "FULLSCREEN"; dto.ShowFooter = true; });
        full.Window.UpdateLayout();
        Check(full.Window.ActualWidth >= SystemParameters.PrimaryScreenWidth - 1, $"[video inset] FULLSCREEN video keeps the full screen ({full.Window.ActualWidth})");
        ShutdownClose(full.Window);
    }

    private static void SetPlaybackFailed(VideoPopupView video, bool failed) =>
        typeof(VideoPopupView).GetProperty("HasPlaybackFailed")!.SetValue(video, failed);

    /* 재생 진행 틱과 같은 경로: 마지막 스냅샷을 바꾸고 ProgressUpdated 구독자(VideoQuizPopupView·PopupWindow)를 부른다. */
    private static void Report(VideoPopupView video, VideoProgressSnapshot progress)
    {
        typeof(VideoPopupView).GetField("_latestProgress", Flags)!.SetValue(video, progress);
        var callback = (EventHandler<VideoProgressSnapshot>?)typeof(VideoPopupView).GetField("ProgressUpdated", Flags)!.GetValue(video);
        callback?.Invoke(video, progress);
    }

    /* 재생 실패 경로(ShowVideoError가 HasPlaybackFailed를 세우고 PlaybackFailed를 올린다). */
    private static void FailPlayback(VideoPopupView video)
    {
        SetPlaybackFailed(video, true);
        var callback = (EventHandler?)typeof(VideoPopupView).GetField("PlaybackFailed", Flags)!.GetValue(video);
        callback?.Invoke(video, EventArgs.Empty);
    }

    private static void Click(PopupWindow window, Button button) =>
        typeof(PopupWindow).GetMethod("CloseButton_Click", Flags)!
            .Invoke(window, new object[] { button, new RoutedEventArgs(Button.ClickEvent) });

    /* Application.Shutdown이 남은 창을 닫는 경로와 같은 InternalClose(shutdown, ignoreCancel). */
    private static void ShutdownClose(Window window) =>
        typeof(Window).GetMethod("InternalClose", Flags, null, new[] { typeof(bool), typeof(bool) }, null)!
            .Invoke(window, new object[] { true, true });

    private static IntPtr Hwnd(Window window) => new System.Windows.Interop.WindowInteropHelper(window).Handle;

    private static System.Windows.Input.KeyEventArgs Key(Window window, System.Windows.Input.Key key, RoutedEvent routedEvent) =>
        new(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, key) { RoutedEvent = routedEvent };

    /* Alt+F4 키 입력(Key.System + SystemKey F4)을 창에 올리고 PopupWindow가 처리(Handled)했는지 돌려준다. */
    private static bool AltF4Handled(Window window)
    {
        var args = Key(window, System.Windows.Input.Key.F4, System.Windows.Input.Keyboard.PreviewKeyDownEvent);
        var markSystem = typeof(System.Windows.Input.KeyEventArgs).GetMethod("MarkSystem", Flags);
        if (markSystem != null) markSystem.Invoke(args, null);
        else typeof(System.Windows.Input.KeyEventArgs).GetField("_key", Flags)!.SetValue(args, System.Windows.Input.Key.System);
        Check(args.Key == System.Windows.Input.Key.System && args.SystemKey == System.Windows.Input.Key.F4,
            "[설계 44] simulated key event is Alt+F4 (Key.System + SystemKey F4)");
        window.RaiseEvent(args);
        return args.Handled;
    }

    private static void PressEscape(Window window)
    {
        window.RaiseEvent(Key(window, System.Windows.Input.Key.Escape, System.Windows.Input.Keyboard.PreviewKeyDownEvent));
        window.RaiseEvent(Key(window, System.Windows.Input.Key.Escape, System.Windows.Input.Keyboard.KeyDownEvent));
    }

    private static HashSet<PopupWindow> OpenWindows(Popup.Managers.PopupManager manager) =>
        (HashSet<PopupWindow>)typeof(Popup.Managers.PopupManager).GetField("_openWindows", Flags)!.GetValue(manager)!;

    private static Popup.Managers.BackgroundOverlayManager Overlay(Popup.Managers.PopupManager manager) =>
        (Popup.Managers.BackgroundOverlayManager)typeof(Popup.Managers.PopupManager).GetField("_backgroundOverlayManager", Flags)!.GetValue(manager)!;

    private static Window NewOwner()
    {
        var owner = new Window { Width = 10, Height = 10, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
        owner.Show();
        return owner;
    }

    /* ───────────────────────── POL-05-02 : 완료·화면 이탈 — 완료 조건 버튼 표현 ───────────────────────── */

    /* 일반 VIDEO: 미달이면 닫기 비활성 + 시청 %·기준 사유, 도달·재생 실패면 활성. 구 allowCloseBeforeComplete=true여도 같다(POL-02-02 : 종료 제어). */
    private static void CheckVideoFooter43()
    {
        void Configure(Popup.Dtos.PopupResponseDto dto)
        {
            dto.CompletionRatio = 0.8;
            dto.ShowFooter = true;
            dto.ShowFooterButton = true;
        }
        var watching = OpenPopup("VIDEO", Configure);
        var button = watching.Find<Button>("FooterCloseButton");
        var reason = watching.Find<TextBlock>("FooterResponseProgressText");
        Check(!button.IsEnabled && reason.Visibility == Visibility.Visible
            && reason.Text == "영상 0% 시청 · 기준 80% 이상 시청하면 닫을 수 있습니다",
            $"[설계 43] VIDEO before watching: close disabled with reason ({reason.Text})");
        Check(System.Windows.Automation.AutomationProperties.GetLiveSetting(reason) == System.Windows.Automation.AutomationLiveSetting.Polite
            && System.Windows.Automation.AutomationProperties.GetHelpText(button) == reason.Text,
            "[설계 43] reason text is a polite live region and the disabled button carries it as HelpText");
        Report(watching.Video!, Snapshot(50));
        Check(!button.IsEnabled && reason.Text.StartsWith("영상 50% 시청"), $"[설계 43] reason follows progress ({reason.Text})");
        Report(watching.Video!, Snapshot(79.99m));
        Check(!button.IsEnabled && reason.Text.StartsWith("영상 79% 시청"),
            $"[설계 43] shown percent is floored so a disabled button never shows the threshold ({reason.Text})");
        Click(watching.Window, button);   // 방어 가드: 안내창 없이 창 유지(예전 '필수 영상 시청' MessageBox 제거)
        Check(!watching.Closed() && watching.Window.IsVisible, "[설계 43] click guard keeps the window without a modal");
        Report(watching.Video!, Snapshot(80));
        Check(button.IsEnabled && reason.Text == "시청 기준을 충족했습니다. 닫을 수 있습니다."
            && System.Windows.Automation.AutomationProperties.GetHelpText(button) == string.Empty,
            $"[설계 43] reaching the ratio enables close ({reason.Text})");
        Click(watching.Window, button);
        Check(watching.Closed(), "[설계 43] footer close works after reaching the ratio");

        var failed = OpenPopup("VIDEO", Configure);
        var failedButton = failed.Find<Button>("FooterCloseButton");
        var failedReason = failed.Find<TextBlock>("FooterResponseProgressText");
        Check(!failedButton.IsEnabled, "[설계 43] VIDEO starts disabled before playback failure");
        FailPlayback(failed.Video!);
        Check(failedButton.IsEnabled && failedReason.Text == "영상을 재생할 수 없어 시청 기준과 관계없이 닫을 수 있습니다.",
            $"[설계 43] playback failure enables close with a reason ({failedReason.Text})");
        Click(failed.Window, failedButton);
        Check(failed.Closed(), "[설계 43] VIDEO with playback failure closes from the footer");

        // POL-02-02 : 종료 제어 — 구 서버가 allowCloseBeforeComplete=true를 보내도 무시하고 시청 기준 전 닫기는 비활성이다.
        var legacy = OpenLegacy("VIDEO", Configure, allowClose: true);
        var legacyButton = legacy.Find<Button>("FooterCloseButton");
        Check(!legacyButton.IsEnabled && legacy.Find<TextBlock>("FooterResponseProgressText").Text.StartsWith("영상 0% 시청"),
            "[TODO57] legacy allowCloseBeforeComplete=true VIDEO still disables close before watching");
        Click(legacy.Window, legacyButton);
        Check(!legacy.Closed(), "[TODO57] legacy allowCloseBeforeComplete=true VIDEO click guard keeps the window");
        ShutdownClose(legacy.Window);
    }

    private static Opened OpenLegacy(string type, Action<Popup.Dtos.PopupResponseDto> configure, bool allowClose, bool overlay = false) =>
        OpenPopup(type, null, overlay, dto => { configure(dto); return WithLegacyAllowClose(dto, allowClose); });

    /* VIDEO+QUIZ 잠금 중: 제출·'보지 않기' 비활성(기존 계약) + 시청 사유 문구, 해제 뒤에는 문항 진행 문구. */
    private static void CheckVideoQuizFooter43()
    {
        var locked = OpenPopup("VIDEO_QUIZ", dto => { dto.CompletionRatio = 0.8; dto.ShowFooter = true; });
        var view = (VideoQuizPopupView)locked.Options.Content!;
        var submit = locked.Find<Button>("FooterCloseButton");
        var reason = locked.Find<TextBlock>("FooterResponseProgressText");
        var aux = locked.Find<Button>("FooterAuxCloseButton");
        var hide = locked.Find<CheckBox>("DoNotShowAgainCheckBox");
        Report(view.Video, Snapshot(30));
        Check(!view.IsUnlocked && !submit.IsEnabled && !hide.IsEnabled && aux.Visibility == Visibility.Collapsed
            && reason.Text == "영상 30% 시청 · 기준 80% 이상 시청하면 퀴즈와 제출이 활성화됩니다",
            $"[설계 43] locked VIDEO+QUIZ shows the watch reason ({reason.Text})");
        Check(System.Windows.Automation.AutomationProperties.GetHelpText(submit) == reason.Text,
            "[설계 43] locked submit carries the watch reason as HelpText");
        Report(view.Video, Snapshot(80));
        Check(view.IsUnlocked && hide.IsEnabled && reason.Text == view.Quiz.ResponseProgressText && reason.Text.StartsWith("필수 응답"),
            $"[설계 43] unlocking switches back to the question progress text ({reason.Text})");
        ShutdownClose(locked.Window);

        // 잠금 중 재생 실패: 보조 닫기가 보이고(제출 전 이탈 허용) 누르면 닫힌다.
        var failed = OpenPopup("VIDEO_QUIZ", dto => { dto.CompletionRatio = 0.8; dto.ShowFooter = true; });
        var failedAux = failed.Find<Button>("FooterAuxCloseButton");
        Check(failedAux.Visibility == Visibility.Collapsed, "[설계 43] aux close hidden while watching");
        FailPlayback(failed.Video!);
        Check(failedAux.Visibility == Visibility.Visible && failedAux.IsEnabled
            && failed.Find<TextBlock>("FooterResponseProgressText").Text.Contains("닫기 버튼으로 닫을 수 있습니다"),
            "[설계 43] playback failure shows the aux close for locked VIDEO+QUIZ");
        Click(failed.Window, failedAux);
        Check(failed.Closed(), "[설계 43] aux close closes locked VIDEO+QUIZ after playback failure");

        // POL-02-02 : 종료 제어 — 완료 전 닫기 허용 기반 보조 닫기는 없다: 구 allowCloseBeforeComplete=true여도 정상 재생 중에는 잠금 전·후 모두 숨김.
        var legacy = OpenLegacy("VIDEO_QUIZ", dto => { dto.CompletionRatio = 0.8; dto.ShowFooter = true; }, allowClose: true);
        var legacyView = (VideoQuizPopupView)legacy.Options.Content!;
        var legacyAux = legacy.Find<Button>("FooterAuxCloseButton");
        Check(!legacyView.IsUnlocked && legacyAux.Visibility == Visibility.Collapsed && !legacy.Find<Button>("FooterCloseButton").IsEnabled,
            "[TODO57] legacy allowCloseBeforeComplete=true VIDEO+QUIZ shows no aux close while locked");
        Click(legacy.Window, legacyAux);
        Check(!legacy.Closed(), "[TODO57] a bypassed aux close click does not close a locked VIDEO+QUIZ during normal playback");
        Report(legacyView.Video, Snapshot(100));
        Check(legacyView.IsUnlocked && legacyAux.Visibility == Visibility.Collapsed, "[TODO57] aux close stays hidden after unlocking");
        ShutdownClose(legacy.Window);
        var noFooter = OpenPopup("VIDEO_QUIZ", dto => { dto.ShowFooter = false; });
        FailPlayback(noFooter.Video!);
        Check(noFooter.Find<Button>("FooterAuxCloseButton").Visibility == Visibility.Collapsed, "[설계 43] showFooter=false hides the aux close");
        ShutdownClose(noFooter.Window);
    }

    /* POL-05-03 : 결합 화면 — 영상과 퀴즈 사이 시스템 안내가 없고, 푸터를 숨기면 본문 제출 영역이 잠금 사유 → 필수 응답 진행 문구를 보여 준다. */
    private static void CheckVideoQuizNotice59()
    {
        foreach (bool showFooter in new[] { true, false })
        {
            var opened = OpenPopup("VIDEO_QUIZ", dto => { dto.CompletionRatio = 0.8; dto.ShowFooter = showFooter; });
            var view = (VideoQuizPopupView)opened.Options.Content!;
            var scroll = ((Grid)view.Content).Children.OfType<ScrollViewer>().Single();
            var body = (Grid)scroll.Content;
            Check(body.RowDefinitions.Count == 2 && body.Children.Count == 2
                && body.Children.Contains(view.Video) && body.Children.Contains(view.Quiz) && Grid.GetRow(view.Quiz) == 1,
                $"[TODO59] VIDEO+QUIZ body has only video and quiz rows without a notice (footer {showFooter})");
            var inline = (TextBlock)view.Quiz.FindName("RequiredProgressText");
            var area = (FrameworkElement)view.Quiz.FindName("SubmissionArea");
            Report(view.Video, Snapshot(30));
            if (showFooter)
            {
                Check(area.Visibility == Visibility.Collapsed
                    && opened.Find<TextBlock>("FooterResponseProgressText").Text.StartsWith("영상 30% 시청"),
                    "[TODO59] footer ON: the footer alone shows the watch reason");
            }
            else
            {
                Check(area.Visibility == Visibility.Visible
                    && inline.Text == "영상 30% 시청 · 기준 80% 이상 시청하면 퀴즈와 제출이 활성화됩니다",
                    $"[TODO59] footer OFF: the inline submission area shows the watch reason ({inline.Text})");
                Check(System.Windows.Automation.AutomationProperties.GetHelpText((Button)view.Quiz.FindName("SubmitButton")) == inline.Text,
                    "[TODO59] footer OFF: the locked inline submit carries the watch reason as HelpText");
                Report(view.Video, Snapshot(80));
                Check(view.IsUnlocked && inline.Text == view.Quiz.ResponseProgressText && inline.Text.StartsWith("필수 응답"),
                    $"[TODO59] footer OFF: unlocking switches the inline text to the question progress ({inline.Text})");
            }
            ShutdownClose(opened.Window);
        }
        var failed = OpenPopup("VIDEO_QUIZ", dto => { dto.CompletionRatio = 0.8; dto.ShowFooter = false; });
        var failedView = (VideoQuizPopupView)failed.Options.Content!;
        FailPlayback(failedView.Video);
        Check(((TextBlock)failedView.Quiz.FindName("RequiredProgressText")).Text == "영상을 재생할 수 없어 퀴즈를 진행할 수 없습니다.",
            "[TODO59] footer OFF: playback failure shows the failure reason in the inline area");
        ShutdownClose(failed.Window);
    }

    /* POL-04-01 : 공통 크기 입력 — IMAGE 크기는 최상위 popup.width/height 한 쌍이며 imageSizeMode에 따라 창 전체 또는 이미지 콘텐츠 영역이다. */
    private static void CheckImageSize58()
    {
        // 콘텐츠 영역 계산: 두 축 지정은 그대로(비율 고정이어도 영역은 지정 크기), 한 축은 비율 또는 원본 길이, 미지정은 원본.
        var natural = new Size(400, 200);
        Check(ImagePopupView.ResolveContentArea(natural, 300, 300, true) == new Size(300, 300), "[TODO58] two axes are the content area even when the ratio is kept");
        Check(ImagePopupView.ResolveContentArea(natural, 300, null, true) == new Size(300, 150), "[TODO58] one axis with a kept ratio derives the other axis");
        Check(ImagePopupView.ResolveContentArea(natural, null, 100, true) == new Size(200, 100), "[TODO58] height only with a kept ratio derives the width");
        Check(ImagePopupView.ResolveContentArea(natural, 300, null, false) == new Size(300, 200), "[TODO58] unlocked missing axis uses the original length");
        Check(ImagePopupView.ResolveContentArea(natural, null, null, true) == natural, "[TODO58] no size uses the original DIP size");

        Popup.Dtos.PopupResponseDto Image(string mode, double? width, double? height, Action<System.Text.Json.Nodes.JsonObject>? content = null)
        {
            var dto = DemoPopups("IMAGE").Single();
            var json = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
            var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(dto, json))!.AsObject();
            var body = node["content"]!.AsObject();
            body["imageSizeMode"] = mode;
            body.Remove("width"); body.Remove("height");
            content?.Invoke(body);
            node.Remove("width"); node.Remove("height");
            if (width is double w) node["width"] = w;
            if (height is double h) node["height"] = h;
            return System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.PopupResponseDto>(node.ToJsonString(), json)!;
        }
        double? Requested(PopupOptions options, string field) =>
            (double?)typeof(ImagePopupView).GetField(field, Flags)!.GetValue((ImagePopupView)options.Content!);

        // 매핑: ADAPTIVE는 창 크기, FIT_TO_IMAGE는 이미지 콘텐츠 영역(창은 로딩 후 부가 영역을 더해 계산, 그 전 임시 560×420).
        var adaptive = PopupFactory.Create(Image("ADAPTIVE", 600, 400));
        Check(adaptive.Width == 600 && adaptive.Height == 400, "[TODO58] ADAPTIVE popup.width/height is the window size");
        var fit = PopupFactory.Create(Image("FIT_TO_IMAGE", 600, 400));
        Check(fit.Width == 560 && fit.Height == 420 && Requested(fit, "_requestedWidth") == 600 && Requested(fit, "_requestedHeight") == 400,
            "[TODO58] FIT_TO_IMAGE popup.width/height goes to the image content area, not the window");
        // 임시 호환: 구 서버의 content.width/height는 최상위 축이 없을 때만 읽는다(최상위 우선).
        var legacy = PopupFactory.Create(Image("ADAPTIVE", null, null, c => { c["width"] = 500; c["height"] = 300; }));
        Check(legacy.Width == 500 && legacy.Height == 300, "[TODO58] legacy content.width/height is read when the top-level size is missing");
        var mixed = PopupFactory.Create(Image("ADAPTIVE", 600, null, c => { c["width"] = 500; c["height"] = 300; }));
        Check(mixed.Width == 600 && mixed.Height == 300, "[TODO58] top-level size wins over legacy content size per axis");
        var none = PopupFactory.Create(Image("FIT_TO_IMAGE", null, null));
        Check(Requested(none, "_requestedWidth") == null && Requested(none, "_requestedHeight") == null, "[TODO58] omitted size stays unspecified (original size)");
        // 다른 유형은 생략 시 예전 기본 900×620을 유지한다.
        var text = DemoPopups("TEXT").Single();
        text.SizeMode = "FIXED"; text.Width = null; text.Height = null;
        var textOptions = PopupFactory.Create(text);
        Check(textOptions.Width == 900 && textOptions.Height == 620, "[TODO58] non-image types keep the 900x620 default when the size is omitted");

        // 실제 창: 같은 600×400에서 TEXT·ADAPTIVE 창 크기가 같다.
        Opened Show(Popup.Dtos.PopupResponseDto dto)
        {
            var options = PopupFactory.Create(dto);
            options.UseBackgroundOverlay = false;
            var window = new PopupWindow(options);
            bool closed = false;
            window.Closed += (_, _) => closed = true;
            window.Show();
            window.UpdateLayout();
            return new Opened(window, options, () => closed);
        }
        var sameText = DemoPopups("TEXT").Single();
        sameText.SizeMode = "FIXED"; sameText.Width = 600; sameText.Height = 400; sameText.MinimumWidth = 100; sameText.MinimumHeight = 100;
        var t = Show(sameText);
        {
            var dto = Image("ADAPTIVE", 600, 400); dto.MinimumWidth = 100; dto.MinimumHeight = 100;
            var w = Show(dto);
            Check(Math.Abs(w.Window.ActualWidth - t.Window.ActualWidth) < 1 && Math.Abs(w.Window.ActualHeight - t.Window.ActualHeight) < 1,
                $"[TODO58] ADAPTIVE window equals TEXT with the same width/height ({w.Window.ActualWidth}x{w.Window.ActualHeight} vs {t.Window.ActualWidth}x{t.Window.ActualHeight})");
            ShutdownClose(w.Window);
        }
        ShutdownClose(t.Window);

        // FIT_TO_IMAGE: 이미지 콘텐츠 영역은 설명 ON/OFF와 관계없이 지정 크기, 설명은 창에 더해진다(영역을 줄이지 않음).
        (double Area, double AreaHeight, Size Image, double WindowHeight, System.Windows.Media.Stretch Stretch) Fit(bool description, bool keep)
        {
            var dto = Image("FIT_TO_IMAGE", 320, 200, c => { c["showDescription"] = description; c["keepAspectRatio"] = keep; });
            dto.MinimumWidth = 100; dto.MinimumHeight = 100;
            var w = Show(dto);
            for (int i = 0; i < 5; i++) { w.Window.UpdateLayout(); System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background); }
            var view = (ImagePopupView)w.Options.Content!;
            var image = (System.Windows.Controls.Image)view.FindName("PopupImage");
            var container = (System.Windows.Controls.Border)view.FindName("ImageContainer");
            // 콘텐츠 영역 = 이미지 테두리 안쪽(ImageContainer − 테두리). 실제 이미지는 비율 유지 시 그 안에서 더 작을 수 있다.
            var result = (container.ActualWidth - 2, container.ActualHeight - 2, new Size(image.ActualWidth, image.ActualHeight), w.Window.ActualHeight, image.Stretch);
            ShutdownClose(w.Window);
            return result;
        }
        var plain = Fit(false, true);
        var described = Fit(true, true);
        Check(Math.Abs(plain.Area - 320) < 0.6 && Math.Abs(plain.AreaHeight - 200) < 0.6 && Math.Abs(described.Area - 320) < 0.6 && Math.Abs(described.AreaHeight - 200) < 0.6,
            $"[TODO58] FIT_TO_IMAGE content area keeps 320x200 with or without a description ({plain.Area}x{plain.AreaHeight}, {described.Area}x{described.AreaHeight})");
        Check(described.WindowHeight > plain.WindowHeight + 10, $"[TODO58] the description adds to the window instead of shrinking the area ({plain.WindowHeight} -> {described.WindowHeight})");
        // Demo 이미지(750×1030 세로)는 비율 고정 시 320×200 영역 안에서 약 145.6×200으로 표시되고 좌우 여백이 생긴다.
        Check(plain.Stretch == System.Windows.Media.Stretch.Uniform && plain.Image.Width < 320 && Math.Abs(plain.Image.Height - 200) < 0.6
            && Math.Abs(plain.Image.Width / plain.Image.Height - 750.0 / 1030) < 0.01,
            $"[TODO58] kept ratio fits the image inside the area with margins ({plain.Image})");
        var filled = Fit(false, false);
        Check(filled.Stretch == System.Windows.Media.Stretch.Fill && Math.Abs(filled.Image.Width - 320) < 0.6 && Math.Abs(filled.Image.Height - 200) < 0.6,
            $"[TODO58] unlocked ratio fills the content area ({filled.Image})");
    }

    /*
     * POL-02-03 : 푸터 역할 — 배율 변경 뒤에도 닫기 버튼이 작업 영역 안에 있어야 한다.
     * 실제 배율은 테스트에서 바꿀 수 없어, 배율 상승으로 실제 크기가 커진 상태를 창 크기·위치로 만들고 DPI 변경 경로를 호출한다.
     */
    private static void CheckCloseButtonAfterDisplayChange()
    {
        void Refresh(Window window)
        {
            typeof(Window).GetMethod("OnDpiChanged", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(window, new object[] { new DpiScale(1, 1), new DpiScale(2, 2) });
            for (int i = 0; i < 5; i++)
            {
                window.UpdateLayout();
                System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            }
        }
        void CheckButton(Opened opened, Rect limit, string label)
        {
            var button = opened.Find<Button>("FooterCloseButton");
            Rect inWindow = button.TransformToAncestor(opened.Window).TransformBounds(new Rect(button.RenderSize));
            Rect onScreen = new(opened.Window.Left + inWindow.Left, opened.Window.Top + inWindow.Top, inWindow.Width, inWindow.Height);
            limit.Inflate(0.5, 0.5);
            Check(button.Visibility == Visibility.Visible && inWindow.Width > 0 && limit.Contains(onScreen),
                $"[display-change] {label}: close button stays on screen ({onScreen} in {limit})");
        }

        Rect area = SystemParameters.WorkArea;
        foreach (var (type, mode) in new[] { ("TEXT", "FIXED"), ("TEXT", "RATIO"), ("TEXT", "AUTO"), ("SURVEY", "FIXED"), ("QUIZ", "FIXED"), ("VIDEO", "FIXED"), ("IMAGE", "FIXED") })
        {
            // 큰 창: 이전 배율 상한으로 화면을 넘은 상태. 상한을 다시 계산해야 버튼이 돌아온다.
            var large = OpenPopup(type, dto => { dto.SizeMode = mode; dto.Width = 640; dto.Height = 480; dto.WidthRatio = 0.5; dto.HeightRatio = 0.5; dto.ShowFooter = true; });
            large.Window.UpdateLayout();
            large.Window.MaxWidth = double.PositiveInfinity; large.Window.MaxHeight = double.PositiveInfinity;
            large.Window.SizeToContent = SizeToContent.Manual;
            large.Window.Width = area.Width * 2; large.Window.Height = area.Height * 2;
            large.Window.Left = area.Left; large.Window.Top = area.Top;
            Refresh(large.Window);
            CheckButton(large, area, $"{type} {mode} oversized");
            ShutdownClose(large.Window);

            // 작은 창: 크기는 그대로인데 왼쪽 위 기준으로 커져 화면 아래로 밀린 상태. 위치를 되돌려야 한다.
            var pushed = OpenPopup(type, dto => { dto.SizeMode = mode; dto.Width = 640; dto.Height = 480; dto.WidthRatio = 0.5; dto.HeightRatio = 0.5; dto.ShowFooter = true; });
            pushed.Window.UpdateLayout();
            pushed.Window.Left = area.Right - 100; pushed.Window.Top = area.Bottom - 100;
            Refresh(pushed.Window);
            CheckButton(pushed, area, $"{type} {mode} pushed off screen");
            ShutdownClose(pushed.Window);
        }

        // 화면 안에 있으면 사용자가 옮긴(끌어 놓은) 위치를 유지한다.
        var moved = OpenPopup("TEXT", dto => { dto.SizeMode = "FIXED"; dto.Width = 500; dto.Height = 400; dto.ShowFooter = true; });
        moved.Window.UpdateLayout();
        moved.Window.Left = area.Left + 7; moved.Window.Top = area.Top + 9;
        SetUserPlacement(moved.Window, new Point(area.Left + 7, area.Top + 9));
        Refresh(moved.Window);
        Check(Math.Abs(moved.Window.Left - (area.Left + 7)) < 0.6 && Math.Abs(moved.Window.Top - (area.Top + 9)) < 0.6,
            $"[display-change] a window inside the work area keeps its dragged position ({moved.Window.Left}, {moved.Window.Top})");
        ShutdownClose(moved.Window);

        // 설계 76: VM 복귀처럼 해상도가 잠시 줄어 Windows가 좌상단으로 밀어 넣은 창(사용자가 옮기지 않음)은 설정 위치(가운데)로 돌아온다.
        var shoved = OpenPopup("TEXT", dto => { dto.SizeMode = "FIXED"; dto.Width = 500; dto.Height = 400; dto.ShowFooter = true; });
        shoved.Window.UpdateLayout();
        double centerLeft = shoved.Window.Left, centerTop = shoved.Window.Top;
        shoved.Window.Left = area.Left; shoved.Window.Top = area.Top;
        Refresh(shoved.Window);
        Check(Math.Abs(shoved.Window.Left - centerLeft) < 0.6 && Math.Abs(shoved.Window.Top - centerTop) < 0.6 && centerLeft > area.Left + 1,
            $"[설계 76] a window pushed to the top-left without dragging returns to its configured position ({shoved.Window.Left}, {shoved.Window.Top} → {centerLeft}, {centerTop})");
        // 끌어 놓은 창이 밀렸으면 끌어 놓은 위치로 되돌린다.
        SetUserPlacement(shoved.Window, new Point(area.Left + 40, area.Top + 30));
        shoved.Window.Left = area.Left; shoved.Window.Top = area.Top;
        Refresh(shoved.Window);
        Check(Math.Abs(shoved.Window.Left - (area.Left + 40)) < 0.6 && Math.Abs(shoved.Window.Top - (area.Top + 30)) < 0.6,
            $"[설계 76] a dragged window pushed by the OS returns to the dragged position ({shoved.Window.Left}, {shoved.Window.Top})");
        // 끌어 놓은 위치가 지금 작업 영역에 들어가지 않으면 설정 위치로 둔다.
        SetUserPlacement(shoved.Window, new Point(area.Right - 10, area.Bottom - 10));
        Refresh(shoved.Window);
        Check(Math.Abs(shoved.Window.Left - centerLeft) < 0.6 && Math.Abs(shoved.Window.Top - centerTop) < 0.6,
            $"[설계 76] a dragged position that no longer fits falls back to the configured position ({shoved.Window.Left}, {shoved.Window.Top})");
        ShutdownClose(shoved.Window);

        // FULLSCREEN은 화면 전체 크기를 다시 맞춘다.
        var full = OpenPopup("TEXT", dto => { dto.SizeMode = "FULLSCREEN"; dto.ShowFooter = true; });
        full.Window.UpdateLayout();
        full.Window.Width = SystemParameters.PrimaryScreenWidth * 2; full.Window.Height = SystemParameters.PrimaryScreenHeight * 2;
        Refresh(full.Window);
        CheckButton(full, new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight), "TEXT FULLSCREEN");
        ShutdownClose(full.Window);

        // 최소 크기 창에서 푸터 버튼이 모두 보여도 닫기 버튼이 창 밖으로 잘리지 않는다.
        var narrow = OpenPopup("TEXT", dto => { dto.SizeMode = "FIXED"; dto.Width = 300; dto.Height = 300; dto.ShowFooter = true; dto.ShowLater = true; });
        narrow.Window.UpdateLayout();
        CheckButton(narrow, new Rect(narrow.Window.Left, narrow.Window.Top, narrow.Window.ActualWidth, narrow.Window.ActualHeight), "minimum window with later button");
        ShutdownClose(narrow.Window);
    }

    /* POL-01-03 : 최소 크기 — 팝업 창 최소 300 x 300: 누락 기본값, 299/300/301 경계, 기존 데이터(최소 100·최대 200 모순) 방어, IMAGE 최종 창 하한. */
    private static void CheckMinimumSize68()
    {
        var json = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
        var missing = System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.PopupResponseDto>("{}", json)!;
        Check(missing.MinimumWidth == 300 && missing.MinimumHeight == 300 && new PopupOptions().MinimumWidth == 300,
            "[TODO68] missing minimumWidth/Height defaults to 300 x 300");
        (double Width, double Height, double MinWidth, double MinHeight) Fixed(double width, double height, double min, double maxWidth = 1200, string mode = "FIXED")
        {
            var opened = OpenPopup("TEXT", dto =>
            {
                dto.SizeMode = mode; dto.Width = width; dto.Height = height; dto.WidthRatio = 0.01; dto.HeightRatio = 0.01;
                dto.MinimumWidth = min; dto.MinimumHeight = min; dto.MaximumWidth = maxWidth; dto.MaximumHeight = maxWidth;
            });
            opened.Window.UpdateLayout();
            var result = (opened.Window.ActualWidth, opened.Window.ActualHeight, opened.Window.MinWidth, opened.Window.MinHeight);
            ShutdownClose(opened.Window);
            return result;
        }
        foreach (double axis in new[] { 299.0, 300.0, 301.0 })
        {
            var size = Fixed(axis, axis, 300);
            double expected = Math.Max(300, axis);
            Check(Math.Abs(size.Width - expected) < 0.6 && Math.Abs(size.Height - expected) < 0.6,
                $"[TODO68] FIXED {axis} x {axis} becomes {expected} x {expected} ({size.Width} x {size.Height})");
        }
        var legacy = Fixed(200, 200, 100);
        Check(Math.Abs(legacy.Width - 300) < 0.6 && Math.Abs(legacy.Height - 300) < 0.6 && legacy.MinWidth == 300 && legacy.MinHeight == 300,
            $"[TODO68] stored minimum 100 is raised to the 300 floor ({legacy})");
        var contradictory = Fixed(250, 250, 100, maxWidth: 200);
        Check(Math.Abs(contradictory.Width - 300) < 0.6 && Math.Abs(contradictory.Height - 300) < 0.6,
            $"[TODO68] a stored maximum below 300 is raised to the floor without a min > max exception ({contradictory})");
        var ratio = Fixed(0, 0, 100, maxWidth: 200, mode: "RATIO");
        Check(Math.Abs(ratio.Width - 300) < 0.6 && Math.Abs(ratio.Height - 300) < 0.6, $"[TODO68] RATIO result below 300 uses the floor ({ratio})");
        var larger = Fixed(640, 480, 300);
        Check(Math.Abs(larger.Width - 640) < 0.6 && Math.Abs(larger.Height - 480) < 0.6, "[TODO68] sizes above the floor are unchanged");
        // 2026-11-24 화면 상한 통일(ScreenSafeAreaRatio 0.90): 비IMAGE FIXED도 AUTO·IMAGE와 같이 작업 영역 90%(이전 95%). 설정 최대값이 더 커도 화면 상한이 이긴다.
        var huge = Fixed(20000, 20000, 300, maxWidth: 30000);
        var area = SystemParameters.WorkArea;
        Check(Math.Abs(huge.Width - area.Width * 0.9) < 1 && Math.Abs(huge.Height - area.Height * 0.9) < 1,
            $"[screen cap] FIXED non-IMAGE is capped at 90% of the work area ({huge.Width} x {huge.Height} / {area.Width} x {area.Height})");
        // 2026-11-25 RATIO도 90%로 통일: 비율 1.0·설정 최대가 커도 작업 영역 90%를 넘지 않는다(이전 100%).
        var fullRatio = OpenPopup("TEXT", dto => { dto.SizeMode = "RATIO"; dto.WidthRatio = 1.0; dto.HeightRatio = 1.0; dto.MaximumWidth = 30000; dto.MaximumHeight = 30000; });
        fullRatio.Window.UpdateLayout();
        Check(Math.Abs(fullRatio.Window.ActualWidth - area.Width * 0.9) < 1 && Math.Abs(fullRatio.Window.ActualHeight - area.Height * 0.9) < 1,
            $"[screen cap] RATIO 1.0 is capped at 90% of the work area ({fullRatio.Window.ActualWidth} x {fullRatio.Window.ActualHeight})");
        ShutdownClose(fullRatio.Window);
        // 2026-11-25 IMAGE도 설정 최소·최대를 300~작업 영역 90% 사이에서 반영(이전에는 설정 최대 무시, 작업 영역 90%만).
        var cappedImage = OpenPopup("IMAGE", dto => { dto.SizeMode = "FIXED"; dto.Width = 800; dto.Height = 700; dto.MinimumWidth = 300; dto.MinimumHeight = 300; dto.MaximumWidth = 500; dto.MaximumHeight = 450; });
        for (int i = 0; i < 5; i++) { cappedImage.Window.UpdateLayout(); System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background); }
        Check(cappedImage.Window.ActualWidth <= 500.5 && cappedImage.Window.ActualHeight <= 450.5 && cappedImage.Window.MaxWidth <= 500.5,
            $"[image max] IMAGE honors the stored maximum 500 x 450 ({cappedImage.Window.ActualWidth} x {cappedImage.Window.ActualHeight})");
        ShutdownClose(cappedImage.Window);
        var screenCappedImage = OpenPopup("IMAGE", dto => { dto.SizeMode = "FIXED"; dto.Width = 20000; dto.Height = 20000; dto.MaximumWidth = 30000; dto.MaximumHeight = 30000; });
        for (int i = 0; i < 5; i++) { screenCappedImage.Window.UpdateLayout(); System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background); }
        Check(screenCappedImage.Window.ActualWidth <= area.Width * 0.9 + 1 && screenCappedImage.Window.ActualHeight <= area.Height * 0.9 + 1,
            $"[image max] IMAGE with a larger stored maximum is still capped at 90% of the work area ({screenCappedImage.Window.ActualWidth} x {screenCappedImage.Window.ActualHeight})");
        ShutdownClose(screenCappedImage.Window);

        // IMAGE FIT_TO_IMAGE: 콘텐츠 50 x 50이어도 헤더·푸터를 더한 최종 창은 300 이상이고 width/height는 콘텐츠 영역 의미를 유지한다.
        var image = DemoPopups("IMAGE").Single();
        var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(image, json))!.AsObject();
        node["content"]!["imageSizeMode"] = "FIT_TO_IMAGE"; node["content"]!.AsObject().Remove("width"); node["content"]!.AsObject().Remove("height");
        node["width"] = 50; node["height"] = 50; node["minimumWidth"] = 100; node["minimumHeight"] = 100; node["showFooter"] = false;
        var options = PopupFactory.Create(System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.PopupResponseDto>(node.ToJsonString(), json)!);
        options.UseBackgroundOverlay = false;
        var window = new PopupWindow(options);
        window.Show();
        for (int i = 0; i < 5; i++) { window.UpdateLayout(); System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background); }
        Check(window.ActualWidth >= 299.5 && window.ActualHeight >= 299.5 && window.MinWidth == 300,
            $"[TODO68] FIT_TO_IMAGE final window keeps the 300 floor ({window.ActualWidth} x {window.ActualHeight})");
        Check((double?)typeof(ImagePopupView).GetField("_requestedWidth", Flags)!.GetValue(options.Content) == 50
            && (double?)typeof(ImagePopupView).GetField("_requestedHeight", Flags)!.GetValue(options.Content) == 50,
            "[TODO68] FIT_TO_IMAGE width/height stays the 50 x 50 content size");
        ShutdownClose(window);
    }

    /* POL-14-03 : 서버 인계 예제 — 서버 샘플이 내려주는 단건 조회 JSON(web/api 테스트 자원)이 실제 WPF 조회 DTO·Factory로 열린다. */
    private static void CheckServerSampleResponses()
    {
        var json = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
        string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "zero-rule-server", "web", "api", "src", "test", "resources", "sample", "relay"));
        foreach (var (file, type, questions) in new[] { ("ok.json", "TEXT", 0), ("image.json", "IMAGE", 0), ("video.json", "VIDEO", 0),
            ("survey.json", "SURVEY", 3), ("quiz.json", "QUIZ", 3), ("video-quiz.json", "QUIZ", 1) })
        {
            var response = System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.WpfNextPopupResponseDto>(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, file)), json)!;
            var popup = response.Popup!;
            var options = PopupFactory.Create(popup);
            Check(response.PollingIntervalSeconds > 0 && popup.PopupType == type && popup.Questions.Count == questions && !string.IsNullOrEmpty(popup.DeliveryId)
                && options.Content != null, $"[TODO70] {file} deserializes into the WPF DTO and PopupFactory creates {type}");
        }
        var text = System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.WpfNextPopupResponseDto>(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "ok.json")), json)!.Popup!;
        Check(!text.UseBackgroundOverlay && text.BackgroundOverlayOpacity == 0 && !text.ShowLater, "[TODO70] explicit false/0 survive WPF deserialization");
    }

    /* POL-05-03 : 결합 화면 — 영상 결합 화면의 재생 행 높이는 원본 비율과 실제 가용 너비로 정해지고 제목·설명은 별도 행이다. */
    private static void CheckVideoQuizAspect60()
    {
        var calc = typeof(VideoPopupView).GetMethod("CalculateAspectHeight", BindingFlags.Static | BindingFlags.NonPublic)!;
        double Calc(double width, Size? natural, double available) =>
            (double)calc.Invoke(null, new object?[] { width, new Thickness(1), natural, available })!;
        // POL-05-03 : 결합 화면 — 검증 예시(가용 너비 640 + 테두리 2): 16:9 360, 4:3 480, 정사각 640, 세로 9:16은 상한 전 약 1137.8.
        Check(Math.Abs(Calc(642, new Size(1920, 1080), 0) - 362) < 0.01, "[TODO60] 1920x1080 at width 640 is 360 (+border)");
        Check(Math.Abs(Calc(642, new Size(1440, 1080), 0) - 482) < 0.01, "[TODO60] 1440x1080 at width 640 is 480 (+border)");
        Check(Math.Abs(Calc(642, new Size(1080, 1080), 0) - 642) < 0.01, "[TODO60] 1080x1080 at width 640 is 640 (+border)");
        Check(Math.Abs(Calc(642, new Size(1080, 1920), 0) - (640 * 1920 / 1080.0 + 2)) < 0.01, "[TODO60] 1080x1920 without a cap is about 1137.8 (+border)");
        Check(Math.Abs(Calc(642, new Size(1080, 1920), 800) - 560) < 0.01, "[TODO60] tall video is capped at 70% of the available height");
        Check(Math.Abs(Calc(642, null, 0) - 362) < 0.01, "[TODO60] before metadata the default ratio is 16:9");
        Check(Calc(100, new Size(1920, 1080), 0) == 180, "[TODO60] a narrow area keeps the minimum video height");

        var opened = OpenPopup("VIDEO_QUIZ", dto => { dto.CompletionRatio = 0.8; dto.ShowFooter = true; dto.Width = 760; dto.Height = 860; });
        var view = (VideoQuizPopupView)opened.Options.Content!;
        var video = view.Video;
        var row = (RowDefinition)video.FindName("VideoRow");
        var root = (FrameworkElement)video.FindName("VideoLayoutRoot");
        var container = (FrameworkElement)video.FindName("VideoContainer");
        var title = (FrameworkElement)video.FindName("TitleTextBlock");
        var scroll = ((Grid)view.Content).Children.OfType<ScrollViewer>().Single();
        var update = typeof(VideoPopupView).GetMethod("UpdateNaturalVideoSize", Flags)!;
        void Natural(double w, double h) { update.Invoke(video, new object[] { w, h }); opened.Window.UpdateLayout(); }
        // 2026-12-04: 공용 스크롤은 본문 위 여백(24)까지 넓어졌고, 영상 높이 상한은 그 여백을 뺀 기존 가용 높이로 계산한다.
        double available = 0;
        double Expected(Size? natural) { available = scroll.ActualHeight - Popup.Views.Windows.PopupScrollBar.BodyPaddingY; return Calc(root.ActualWidth, natural, available); }
        opened.Window.UpdateLayout();
        Check(root.ActualWidth > 0 && row.Height.IsAbsolute && Math.Abs(row.Height.Value - Expected(null)) < 0.6,
            $"[TODO60] before metadata the video row uses 16:9 of the real width ({row.Height}, width {root.ActualWidth})");
        Check(Math.Abs(container.ActualHeight - row.Height.Value) < 0.6 && Grid.GetRow(title) == 0 && Grid.GetRow(container) == 1,
            "[TODO60] title is a separate row and does not take the playback height");
        // 2026-11-17: 영상 엔진(사각형)이 둥근 테두리 모서리를 검정 직각으로 덮지 않도록 VideoSurface를 안쪽 반경(8 - 1/2)으로 자른다.
        var surface = (FrameworkElement)video.FindName("VideoSurface");
        Check(surface.Clip is System.Windows.Media.RectangleGeometry clip && Math.Abs(clip.RadiusX - 7.5) < 0.01 && Math.Abs(clip.RadiusY - 7.5) < 0.01
            && Math.Abs(clip.Rect.Width - surface.ActualWidth) < 0.6 && Math.Abs(clip.Rect.Height - surface.ActualHeight) < 0.6,
            $"[61-17] video surface is clipped to the rounded inner border (radius 7.5, size {surface.ActualWidth}x{surface.ActualHeight})");

        Report(video, Snapshot(30));
        var before = video.LatestProgress;
        Natural(1440, 1080);
        Check(Math.Abs(row.Height.Value - Expected(new Size(1440, 1080))) < 0.6, $"[TODO60] 4:3 metadata resizes the video row ({row.Height})");
        Check(ReferenceEquals(before, video.LatestProgress) && !view.IsUnlocked && video.LatestProgress!.WatchedSeconds == 30,
            "[TODO60] a size update does not change the watched progress or unlock the quiz");
        Natural(1080, 1920);
        Check(Math.Abs(row.Height.Value - Expected(new Size(1080, 1920))) < 0.6 && row.Height.Value <= Math.Max(180, available * 0.7) + 0.6,
            $"[TODO60] a tall video is capped by the available height ({row.Height}, viewport {available})");
        double capped = row.Height.Value;
        Natural(0, 1080);
        Natural(double.NaN, 720);
        Check(Math.Abs(row.Height.Value - capped) < 0.01, "[TODO60] zero or invalid sizes keep the last valid size");

        // WebView2 메시지: 다른 문서(loadId 불일치)의 크기는 무시, 현재 문서의 resize만 반영한다.
        var apply = typeof(VideoPopupView).GetMethod("ApplyWebPlaybackState", Flags)!;
        string loadId = (string)typeof(VideoPopupView).GetField("_webLoadId", Flags)!.GetValue(video)!;
        void Web(string id, int w, int h)
        {
            using var json = System.Text.Json.JsonDocument.Parse($"{{\"type\":\"resize\",\"loadId\":\"{id}\",\"videoWidth\":{w},\"videoHeight\":{h}}}");
            apply.Invoke(video, new object[] { json.RootElement });
            opened.Window.UpdateLayout();
        }
        Web("stale", 1920, 1080);
        Check(Math.Abs(row.Height.Value - capped) < 0.01, "[TODO60] a late message from another document does not resize the video");
        Web(loadId, 1920, 1080);
        Check(Math.Abs(row.Height.Value - Expected(new Size(1920, 1080))) < 0.6 && ReferenceEquals(before, video.LatestProgress),
            $"[TODO60] the current document's resize message updates only the size ({row.Height})");

        // 창 너비가 바뀌면 실제 가용 너비로 다시 계산한다.
        double oldWidth = root.ActualWidth;
        opened.Window.Width -= 120;
        opened.Window.UpdateLayout();
        Check(root.ActualWidth < oldWidth && Math.Abs(row.Height.Value - Expected(new Size(1920, 1080))) < 0.6,
            $"[TODO60] a narrower window recalculates the height from the real width ({row.Height}, width {root.ActualWidth})");
        // 창을 원래 너비로 되돌리면(스크롤바 폭보다 큰 왕복) 진동 방지에 걸리지 않고 다시 계산한다.
        opened.Window.Width += 120;
        opened.Window.UpdateLayout();
        Check(Math.Abs(root.ActualWidth - oldWidth) < 0.6 && Math.Abs(row.Height.Value - Expected(new Size(1920, 1080))) < 0.6,
            $"[TODO60] restoring the window width recalculates instead of holding ({row.Height}, width {root.ActualWidth})");
        Report(video, Snapshot(80));
        Check(view.IsUnlocked, "[TODO60] the completion ratio still unlocks the quiz");
        ShutdownClose(opened.Window);

        CheckVideoQuizScrollBarBoundary60();
        CheckLocalVideoWebPlayer60();
        CheckVideoWindowInset();
        CheckVideoKeyboardAccess();

        var single = OpenPopup("VIDEO", dto => dto.ShowFooter = true);
        var singleRow = (RowDefinition)single.Video!.FindName("VideoRow");
        update.Invoke(single.Video, new object[] { 1080.0, 1920.0 });
        single.Window.UpdateLayout();
        Check(singleRow.Height.IsStar, "[TODO60] a single VIDEO keeps the star video row");
        ShutdownClose(single.Window);
    }

    /*
     * POL-05-03 : 결합 화면
     * 본문 높이가 스크롤바 표시 경계에 걸리는 창 높이에서 재생 행 높이·스크롤바 표시가 한 값으로 수렴한다
     * (스크롤바 등장 → 너비·높이 감소 → 스크롤바 사라짐 → 높이 증가를 반복하지 않는다).
     * 줄바꿈 변화가 영상 높이 변화를 상쇄하지 않도록 짧은 문항 1개·설명 없음으로 두고, 원본 비율별로 경계 주변을 1 DIP 간격으로 훑는다.
     */
    /*
     * POL-05-01 : 재생 경로
     * 로컬·UNC 경로 영상도 WebView2 HTML5 video로 재생한다(MediaElement는 회전 메타데이터를 무시해 2026-11-10 엔진 통일).
     * 파일 폴더를 가상 호스트에 연결하고 video src는 가상 호스트 + URL 인코딩한 파일 이름이다. HTTP URL은 그대로 쓴다.
     * 경로로 해석할 수 없는 값도 생성자에서 예외를 내지 않는다(재생 시 '파일 없음'으로 실패 처리).
     */
    /*
     * POL-05-01 : 재생 경로 — 키보드 접근(2026-11-10 실화면 점검 보완)
     * 본문 그릇·영상 영역은 Tab 포커스를 받지 않고, 컨트롤 버튼·슬라이더는 화면 읽기 이름을 갖는다.
     * 재생 중 숨겨진 컨트롤바는 Tab 입력에 다시 보이고, 진행바 키보드 탐색은 allowSeek=true일 때만 위치를 바꾼다.
     */
    private static void CheckVideoKeyboardAccess()
    {
        System.Windows.Input.KeyEventArgs Press(UIElement target, System.Windows.Input.Key key, RoutedEvent routed)
        {
            var args = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(target)!, 0, key) { RoutedEvent = routed };
            target.RaiseEvent(args);
            return args;
        }
        foreach (bool allowSeek in new[] { true, false })
        {
            var opened = OpenPopup("VIDEO_QUIZ", dto => dto.ShowFooter = true,
                transform: dto => WithContent(dto, content => content["allowSeek"] = allowSeek));
            var video = ((VideoQuizPopupView)opened.Options.Content!).Video;
            var web = (Control)video.FindName("VideoWebView");
            var content = opened.Find<ContentControl>("PopupContent");
            Check(!web.Focusable && !web.IsTabStop && !content.Focusable && !content.IsTabStop,
                "[키보드] video surface and popup content holder are not Tab stops");
            foreach (var (id, name) in new[] { ("PlayPauseButton", "재생"), ("ProgressSlider", "재생 위치"), ("MuteButton", "음소거"),
                ("VolumeSlider", "음량"), ("PlaybackRateButton", "재생 속도"), ("FullScreenButton", "전체 화면") })
                Check(System.Windows.Automation.AutomationProperties.GetName((DependencyObject)video.FindName(id)) == name, $"[키보드] {id} is named '{name}'");

            typeof(VideoPopupView).GetField("_isMediaOpened", Flags)!.SetValue(video, true);
            var controls = (Border)video.FindName("LocalVideoControlArea");
            controls.Visibility = Visibility.Collapsed;
            Press(opened.Window, System.Windows.Input.Key.Tab, System.Windows.Input.Keyboard.PreviewKeyDownEvent);
            Check(controls.Visibility == Visibility.Visible, "[키보드] Tab reveals the hidden control bar so it is reachable");

            var slider = (Slider)video.FindName("ProgressSlider");
            slider.Maximum = 100; slider.Value = 10;
            var right = Press(slider, System.Windows.Input.Key.Right, System.Windows.Input.Keyboard.PreviewKeyDownEvent);
            Check(right.Handled && slider.Value == (allowSeek ? 15 : 10) && slider.IsEnabled == allowSeek,
                $"[키보드] → on the progress bar seeks only when allowSeek={allowSeek} ({slider.Value})");
            Press(slider, System.Windows.Input.Key.End, System.Windows.Input.Keyboard.PreviewKeyDownEvent);
            Check(slider.Value == (allowSeek ? 100 : 10), $"[키보드] End seeks only when allowed ({slider.Value})");
            ShutdownClose(opened.Window);
        }
    }

    private static void CheckLocalVideoWebPlayer60()
    {
        var html = typeof(VideoPopupView).GetMethod("BuildWebVideoHtml", Flags)!;
        var web = typeof(VideoPopupView).GetField("_useWebPlayer", Flags)!;
        var local = typeof(VideoPopupView).GetField("_localVideoPath", Flags)!;
        string host = (string)typeof(VideoPopupView).GetField("LocalVideoHost", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;

        var file = new VideoPopupView("T", @"C:\영상 폴더\세로 영상 #1.mp4", "");
        Check((bool)web.GetValue(file)! && (string?)local.GetValue(file) == @"C:\영상 폴더\세로 영상 #1.mp4",
            "[TODO60] a local path plays in the WebView2 player");
        Check(((string)html.Invoke(file, null)!).Contains($"src=\"https://{host}/%EC%84%B8%EB%A1%9C%20%EC%98%81%EC%83%81%20%231.mp4\""),
            "[TODO60] the local file is served from the virtual host with an encoded file name");

        var unc = new VideoPopupView("T", @"\\server\share\video.mp4", "");
        Check((bool)web.GetValue(unc)! && (string?)local.GetValue(unc) == @"\\server\share\video.mp4", "[TODO60] a UNC path plays in the WebView2 player");

        var relative = new VideoPopupView("T", @"Media\demo.mp4", "");
        Check((string?)local.GetValue(relative) == System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"Media\demo.mp4")),
            "[TODO60] a relative path resolves from the app folder as before");

        var url = new VideoPopupView("T", "https://example.com/a b.mp4?x=1&y=2", "");
        Check(local.GetValue(url) == null && ((string)html.Invoke(url, null)!).Contains("src=\"https://example.com/a b.mp4?x=1&amp;y=2\""),
            "[TODO60] an HTTP URL is used as is");

        Check(new VideoPopupView("T", "bad\0path.mp4", "") != null, "[TODO60] an unparsable path does not throw at construction");
    }

    private static void CheckVideoQuizScrollBarBoundary60()
    {
        // 너비 이력: 첫 유효 너비로 초기화, 스크롤바 폭 이내 왕복만 높이 유지, 창 크기 조절 왕복은 다시 계산.
        // 단독 VIDEO는 비율 높이를 쓰지 않아 너비 이력이 초기 상태(NaN)로 남아 있다.
        var single = OpenPopup("VIDEO");
        var record = typeof(VideoPopupView).GetMethod("RecordAspectWidth", Flags)!;
        bool Record(double width) => (bool)record.Invoke(single.Video, new object[] { width })!;
        double bar = (double)typeof(VideoPopupView).GetProperty("ScrollBarWidthTolerance", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)! - 6;
        Check(!Record(800), "[TODO60-5] the first valid width only initializes the history");
        Check(!Record(800 - bar), "[TODO60-5] the scrollbar appearing (narrower) recalculates once");
        Check(Record(800), "[TODO60-5] returning to the previous width within the scrollbar width holds the height");
        Check(Record(800 - bar), "[TODO60-5] the repeated scrollbar toggle keeps holding");
        Check(!Record(680) && !Record(800 - bar), "[TODO60-5] a window resize round trip larger than the scrollbar recalculates");
        Check(!Record(800 - bar + 0.2), "[TODO60-5] a sub-pixel width change keeps the history");
        ShutdownClose(single.Window);

        var update = typeof(VideoPopupView).GetMethod("UpdateNaturalVideoSize", Flags)!;
        foreach (Size natural in new[] { new Size(1920, 1080), new Size(1500, 1000) })
        {
            var opened = OpenPopup("VIDEO_QUIZ", dto =>
            {
                dto.CompletionRatio = 0.8; dto.ShowFooter = true; dto.Width = 760; dto.Height = 700;
                dto.Questions.RemoveRange(1, dto.Questions.Count - 1);
                dto.Questions[0].Title = "Q"; dto.Questions[0].Description = ""; dto.Questions[0].TitleBlocks = null; dto.Questions[0].DescriptionBlocks = null;
            }, transform: dto => WithContent(dto, content => { content["description"] = ""; content["videoTitle"] = "T"; content["surveyTitle"] = "T"; }));
            var view = (VideoQuizPopupView)opened.Options.Content!;
            var row = (RowDefinition)view.Video.FindName("VideoRow");
            var scroll = ((Grid)view.Content).Children.OfType<ScrollViewer>().Single();
            update.Invoke(view.Video, new object[] { natural.Width, natural.Height });
            (double Row, Visibility Bar) Settle()
            {
                for (int i = 0; i < 6; i++)
                {
                    opened.Window.UpdateLayout();
                    System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                }
                return (row.Height.Value, scroll.ComputedVerticalScrollBarVisibility);
            }
            // 스크롤바가 사라지는 창 높이를 찾아 그 주변을 1 DIP 간격으로 훑는다.
            double boundary = double.NaN;
            for (double height = 300; height <= opened.Window.MaxHeight; height += 10)
            {
                opened.Window.Height = height;
                if (Settle().Bar != Visibility.Visible) { boundary = height; break; }
            }
            Check(!double.IsNaN(boundary), $"[TODO60-5] {natural}: a window height without the quiz scrollbar exists");
            int unstable = 0, checkedHeights = 0;
            string detail = "";
            for (double h = boundary - 40; h <= boundary + 20; h += 1)
            {
                opened.Window.Height = h;
                var first = Settle();
                var second = Settle();
                var third = Settle();
                checkedHeights++;
                if (Math.Abs(first.Row - second.Row) >= 0.5 || Math.Abs(second.Row - third.Row) >= 0.5 || first.Bar != second.Bar || second.Bar != third.Bar)
                {
                    unstable++;
                    if (detail.Length == 0) detail = $"; height {h}: {first} -> {second} -> {third}";
                }
            }
            Check(unstable == 0, $"[TODO60-5] {natural}: row height and scrollbar settle near the scrollbar boundary ({unstable}/{checkedHeights} unstable{detail})");
            ShutdownClose(opened.Window);
        }
    }

    /* 보조 닫기: QUIZ는 미달 1회 이후 + Overlay 꺼짐 + 푸터 표시일 때만, SURVEY·TEXT는 표시하지 않는다. */
    private static void CheckAuxClose43()
    {
        var notifyFailed = typeof(PopupWindow).GetMethod("NotifyQuizFailed", Flags)!;
        foreach ((bool overlay, bool showFooter, bool expected) in new[] { (false, true, true), (true, true, false), (false, false, false) })
        {
            var quiz = OpenPopup("QUIZ", dto => dto.ShowFooter = showFooter, overlay);
            var aux = quiz.Find<Button>("FooterAuxCloseButton");
            Check(aux.Visibility == Visibility.Collapsed, $"[설계 43] QUIZ aux close hidden before a failed attempt (overlay {overlay}, footer {showFooter})");
            notifyFailed.Invoke(quiz.Window, null);
            Check((aux.Visibility == Visibility.Visible) == expected,
                $"[설계 43] QUIZ aux close after failure is {(expected ? "shown" : "hidden")} (overlay {overlay}, footer {showFooter})");
            if (expected)
            {
                Click(quiz.Window, aux);
                Check(quiz.Closed(), "[설계 43] QUIZ aux close closes the window (CLOSED path)");
            }
            else
            {
                ShutdownClose(quiz.Window);
            }
        }
        foreach (string type in new[] { "SURVEY", "TEXT" })
        {
            var other = OpenPopup(type, dto => dto.ShowFooter = true);
            notifyFailed.Invoke(other.Window, null);
            Check(other.Find<Button>("FooterAuxCloseButton").Visibility == Visibility.Collapsed, $"[설계 43] {type} never shows the aux close");
            ShutdownClose(other.Window);
        }
    }

    private static SurveySubmission ToSubmission(List<SurveyAnswer> answers, QuizGrader.Result graded) => new()
    {
        Answers = answers, Score = graded.Score, Passed = graded.Passed, PassingScore = graded.PassingScore,
        IncorrectQuestionNumbers = graded.IncorrectQuestionNumbers, CorrectCount = graded.CorrectCount,
        ScoredCount = graded.ScoredCount, MaxScore = graded.MaxScore, UnitScored = graded.UnitScored
    };

    /* QuizResultNotice.Build(internal)를 reflection으로 호출해 (Title, Message, ButtonText)를 돌려준다. */
    private static (string Title, string Message, string ButtonText) QuizNotice(SurveySubmission submission, string? name, bool aux)
    {
        var type = typeof(Popup.Managers.PopupManager).Assembly.GetType("Popup.Managers.QuizResultNotice")!;
        object notice = type.GetMethod("Build", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, new object?[] { submission, name, aux })!;
        string Get(string property) => (string)notice.GetType().GetProperty(property)!.GetValue(notice)!;
        return (Get("Title"), Get("Message"), Get("ButtonText"));
    }

    /*
     * POL-06-02 : 선택·제출 — PU001 Q3 QUIZ 결과 안내 3유형(기획서 106·109). 10문항 1점 기준:
     * 커트라인 6 → 7/10 성공 "통과하여 … 종료"+확인, 3/10 실패 "통과 기준: 6개 이상"+다시 풀기 / 만점 10 → 10/10 성공 "모두 맞추셨습니다", 9/10 실패 /
     * 참여형 0 → 2/10도 passed=true "완료하여 … 종료"+2/10개+확인. 배점이 1점이 아니면 통과 기준을 점수로 적는다.
     */
    /* TODO73: 가로 배치 O·X 단일 선택은 크게 표시하고, 다른 문항 크기는 그대로다. 선택은 일반 라디오와 같다. */
    /*
     * [2026-11-17 후속 5] 영역별 글자 크기: 헤더·본문·푸터는 각자 키만 따른다. bodyFontSize만 주면 헤더는 기본 17, 푸터는 기본 14다.
     * 관리자 미리보기(verify-survey-rich-text-55)와 같은 값으로 확인한다.
     */
    private static void CheckAreaFontSizes20261117()
    {
        (double header, double body, double footer) Sizes(Opened opened)
        {
            var window = opened.Window;
            window.UpdateLayout();
            var title = (System.Windows.Controls.TextBlock)window.FindName("PopupTitleText");
            var close = (System.Windows.Controls.Button)window.FindName("FooterCloseButton");
            var view = FindDescendant<Popup.Views.Contents.TextPopupView>(window)!;
            var plain = (System.Windows.Controls.TextBlock)view.FindName("PlainTextBlock");
            var rich = (System.Windows.Controls.StackPanel)view.FindName("RichTextPanel");
            double bodySize = plain.Visibility == Visibility.Visible ? plain.FontSize : rich.Children.OfType<System.Windows.Controls.TextBlock>().First().FontSize;
            return (title.FontSize, bodySize, close.FontSize);
        }
        var defaults = OpenPopup("TEXT", dto => { dto.HeaderFontSize = null; dto.BodyFontSize = null; dto.FooterFontSize = null; });
        var d = Sizes(defaults);
        Check(d == (17, 15, 14), $"[2026-11-17 5] TEXT defaults: header 17, body 15, footer 14 ({d})");
        ShutdownClose(defaults.Window);
        var bodyOnly = OpenPopup("TEXT", dto => { dto.HeaderFontSize = null; dto.BodyFontSize = 18; dto.FooterFontSize = null; });
        var b = Sizes(bodyOnly);
        Check(b == (17, 18, 14), $"[2026-11-17 5] bodyFontSize alone leaves header 17 and footer 14 ({b})");
        ShutdownClose(bodyOnly.Window);
        var all = OpenPopup("TEXT", dto => { dto.HeaderFontSize = 22; dto.BodyFontSize = 12; dto.FooterFontSize = 16; });
        var a = Sizes(all);
        Check(a == (22, 12, 16), $"[2026-11-17 5] header, body and footer each use their own value ({a})");
        ShutdownClose(all.Window);
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T found) return found;
            if (FindDescendant<T>(child) is T nested) return nested;
        }
        return null;
    }

    private static void CheckOxQuestion73()
    {
        var opened = OpenPopup("QUIZ", dto =>
        {
            var question = dto.Questions.First(q => q.QuestionType == "SINGLE_CHOICE");
            question.OptionLayout = "HORIZONTAL";
            question.Options = question.Options.Take(2).ToList();
            question.Options[0].Text = "O";
            question.Options[1].Text = "X";
            question.Options.ForEach(option => option.TextBlocks = null);
        });
        opened.Window.UpdateLayout();
        var radios = new List<System.Windows.Controls.RadioButton>();
        void Walk(DependencyObject root)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is System.Windows.Controls.RadioButton radio) radios.Add(radio);
                Walk(child);
            }
        }
        Walk(opened.Window);
        string NameOf(System.Windows.Controls.RadioButton radio) => System.Windows.Automation.AutomationProperties.GetName(radio);
        var ox = radios.Where(radio => NameOf(radio) is "O" or "X").ToList();
        // 2026-11-17: OX도 일반 선택지와 같은 한 줄 높이 32·글자 본문 - 2(기본 12). 두 칸 같은 폭·같은 줄, 굵게·가운데는 유지.
        Check(ox.Count == 2 && ox[0].ActualWidth == ox[1].ActualWidth && ox[0].ActualWidth > 96 && ox.All(radio => Math.Abs(radio.ActualHeight - 32) < 0.5)
            && Math.Abs(ox[0].TranslatePoint(new Point(0, 0), opened.Window).Y - ox[1].TranslatePoint(new Point(0, 0), opened.Window).Y) < 1, $"[2026-11-17] OX options split the width at the 32 one-line height ({string.Join(",", ox.Select(r => $"{r.ActualWidth}x{r.ActualHeight}"))})");
        Check(ox.All(radio => radio.FontSize == 12 && radio.Content is System.Windows.Controls.TextBlock { FontSize: 12, LineHeight: 18, TextAlignment: TextAlignment.Center } label && label.FontWeight == FontWeights.Bold),
            "[2026-11-17] OX text is the option default 12 (line 18), bold and centered");
        var others = radios.Except(ox).ToList();
        Check(others.Count > 0 && others.All(radio => radio.MinHeight == 32 && radio.FontSize == 12), "[2026-11-17] Other choices use the 32 minimum height and 12 font");
        Check(others.Where(radio => radio.Content is System.Windows.Controls.TextBlock label && label.ActualHeight <= 18.5).All(radio => Math.Abs(radio.ActualHeight - 32) < 0.5),
            $"[2026-11-17] One-line choices are 32 high ({string.Join(",", others.Select(r => r.ActualHeight))})");
        // bodyFontSize를 바꾸면 선택지 = 본문 - 2, 줄 높이 = × 1.5로 함께 바뀐다.
        Popup.Views.Contents.SurveyPopupView? surveyView = null;
        void FindView(DependencyObject root)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root) && surveyView == null; i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is Popup.Views.Contents.SurveyPopupView found) surveyView = found; else FindView(child);
            }
        }
        FindView(opened.Window);
        surveyView!.ApplyBodyFontSize(18);
        opened.Window.UpdateLayout();
        Check(radios.All(radio => radio.FontSize == 16) && others.Concat(ox).Select(radio => radio.Content).OfType<System.Windows.Controls.TextBlock>().All(label => label.LineHeight == 24),
            "[2026-11-17] bodyFontSize 18 makes choices 16 with line height 24");
        surveyView.ApplyBodyFontSize(14);
        opened.Window.UpdateLayout();
        ox[1].IsChecked = true;
        Check(ox[1].IsChecked == true && ox[0].IsChecked != true, "[TODO73] OX options stay one radio group");
        ShutdownClose(opened.Window);
    }

    private static void CheckQuizResultNoticeQ3()
    {
        var questions = Enumerable.Range(1, 10).Select(i => new SurveyQuestion
        {
            QuestionId = i, QuestionType = SurveyQuestionType.SingleChoice, Title = $"문항 {i}", IsScored = true,
            Options = new List<SurveyOption> { new() { OptionId = i * 10 + 1, IsCorrect = true }, new() { OptionId = i * 10 + 2, IsCorrect = false } }
        }).ToList();
        List<SurveyAnswer> Answers(int correct) => questions.Select((q, index) =>
        {
            var answer = new SurveyAnswer { QuestionId = q.QuestionId };
            answer.SelectedOptionIds.Add(q.Options[index < correct ? 0 : 1].OptionId);
            return answer;
        }).ToList();
        (bool Passed, (string Title, string Message, string ButtonText) Notice, QuizGrader.Result Graded) Run(int correct, double? passing, string? name = "보안 퀴즈")
        {
            var answers = Answers(correct);
            var graded = QuizGrader.Grade(questions, answers, passing);
            return (graded.Passed, QuizNotice(ToSubmission(answers, graded), name, false), graded);
        }

        var cutPass = Run(7, 6);
        Check(cutPass.Passed && cutPass.Notice.Message.StartsWith("퀴즈를 통과하여 보안 퀴즈를 종료합니다.") && cutPass.Notice.Message.Contains("7/10개")
            && cutPass.Notice.ButtonText == "확인", $"[Q3] cutoff pass notice ({cutPass.Notice})");
        var cutFail = Run(3, 6);
        Check(!cutFail.Passed && cutFail.Notice.Message.StartsWith("퀴즈를 통과하지 못하였습니다.\n문제를 다시 풀어주세요.\n(통과 기준: 6개 이상)")
            && cutFail.Notice.Message.Contains("3/10개") && cutFail.Notice.ButtonText == "다시 풀기", $"[Q3] cutoff fail notice ({cutFail.Notice})");
        var fullPass = Run(10, 10);
        Check(fullPass.Passed && fullPass.Notice.Message == "퀴즈를 모두 맞추셨습니다.\n보안 퀴즈를 종료합니다." && fullPass.Notice.ButtonText == "확인",
            $"[Q3] full-score pass notice ({fullPass.Notice})");
        var fullFail = Run(9, 10);
        Check(!fullFail.Passed && fullFail.Notice.Message.StartsWith("문제를 모두 맞춰야 퀴즈를 종료할 수 있습니다.\n다시 풀어주세요.")
            && fullFail.Notice.Message.Contains("틀린 문항: 10번") && fullFail.Notice.ButtonText == "다시 풀기", $"[Q3] full-score fail notice ({fullFail.Notice})");
        var join = Run(2, 0);
        Check(join.Passed && join.Graded.Score == 2 && join.Notice.Message == "퀴즈를 완료하여 보안 퀴즈를 종료합니다.\n\n2/10개"
            && join.Notice.Title == "퀴즈를 완료했어요" && join.Notice.ButtonText == "확인", $"[Q3] participation notice keeps the real score ({join.Notice})");
        // 받침 있는 이름은 "을", 이름이 없으면 "퀴즈를", 비한글은 "을(를)".
        Check(Run(2, 0, "안전 교육").Notice.Message.StartsWith("퀴즈를 완료하여 안전 교육을 종료합니다.")
            && Run(2, 0, "  ").Notice.Message.StartsWith("퀴즈를 완료하여 퀴즈를 종료합니다.")
            && Run(2, 0, "Quiz").Notice.Message.StartsWith("퀴즈를 완료하여 Quiz을(를) 종료합니다."), "[Q3] object particle follows the quiz name");
        // 퀴즈 결과 창은 제목을 화면에 그리지 않는다(창 이름으로만 남음). 기본 호출은 제목을 그대로 그린다.
        var create = typeof(PopupAlert).GetMethod("CreateDialog", BindingFlags.Static | BindingFlags.NonPublic)!;
        List<string> Texts(Window dialog) => ((StackPanel)((Grid)dialog.Content).Children.OfType<Border>().Skip(1).First().Child).Children.OfType<TextBlock>().Select(t => t.Text).ToList();
        var hidden = (Window)create.Invoke(null, new object?[] { null, join.Notice.Message, join.Notice.Title, join.Notice.ButtonText, false })!;
        var shown = (Window)create.Invoke(null, new object?[] { null, "본문", "제목", "확인", true })!;
        Check(Texts(hidden).SequenceEqual(new[] { join.Notice.Message }) && hidden.Title == "퀴즈를 완료했어요"
            && Texts(shown).SequenceEqual(new[] { "제목", "본문" }), "[Q3] quiz result dialog hides the heading but keeps the window title");
        // 모든 공통 안내창(2026-11-24): 검은 외곽선 없이 흰 판에만 섀도우, 본문은 효과 없는 형제 레이어, 그림자 여백만큼 창을 넓혀 흰 판 430 유지.
        var completion = (Window)create.Invoke(null, new object?[] { null, join.Notice.Message, join.Notice.Title, join.Notice.ButtonText, false })!;
        var root = completion.Content as Grid;
        var plate = root?.Children.OfType<Border>().FirstOrDefault();
        var body = root?.Children.OfType<Border>().Skip(1).FirstOrDefault();
        var shadow = plate?.Effect as System.Windows.Media.Effects.DropShadowEffect;
        Check(root != null && plate != null && body != null && shadow != null
            && plate.BorderThickness == new Thickness(0) && body.BorderThickness == new Thickness(0)
            && plate.Background == System.Windows.Media.Brushes.White && plate.CornerRadius == new CornerRadius(22) && body.CornerRadius == new CornerRadius(22)
            && body.Effect == null && body.Child is StackPanel bodyPanel
            && bodyPanel.Children.OfType<TextBlock>().Select(t => t.Text).SequenceEqual(new[] { join.Notice.Message })
            && shadow.Color == System.Windows.Media.Colors.Black && shadow.Opacity == 0.16 && shadow.BlurRadius == 20 && shadow.ShadowDepth == 4
            && root.Margin == new Thickness(24) && completion.Width == 430 + 48 && shown.Width == 430 + 48 && completion.Title == "퀴즈를 완료했어요"
            && shown.Content is Grid shownRoot && shownRoot.Children.OfType<Border>().First().Effect is System.Windows.Media.Effects.DropShadowEffect
            && shownRoot.Children.OfType<Border>().All(b => b.BorderThickness == new Thickness(0)),
            "[Q3] every common alert uses a shadow instead of the black border and keeps the 430 plate");
        // 확인 버튼이 Enter/Esc 기본·취소 버튼이며 누르면 닫힌다.
        var completionButton = ((StackPanel)body!.Child).Children.OfType<Button>().Single();
        bool completionClosed = false;
        completion.Closed += (_, _) => completionClosed = true;
        completion.Show();
        completionButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Check(completionButton.IsDefault && completionButton.IsCancel && completionClosed, "[Q3] quiz completion alert closes with the confirm button (Enter/Esc)");
        // 배점이 1점이 아니면 통과 기준을 점수로 안내한다.
        foreach (var question in questions) question.QuestionScore = 10;
        var points = Run(3, 60);
        Check(!points.Passed && points.Notice.Message.Contains("(통과 기준: 60점 이상)") && points.Notice.Message.Contains("3/10개"),
            $"[Q3] non-unit scores show the criterion in points ({points.Notice})");
    }

    /*
     * POL-06-02 : 선택·제출 — PU001 §7 참여형 채점 결과와 완료 상태 분리(조회 requiresPassing).
     *  - passed는 유형과 무관한 실제 채점 합불(score >= passingScore). 참여형(false) 기준 5에서 3점 → passed=false·score=3 SUBMITTED 적재,
     *    참여 완료 안내 후 닫힘, 실패·재응시 경로(NotifyQuizFailed) 미진입. 기준과 같은 점수는 passed=true.
     *  - requiresPassing=true 커트라인 미달 → 전송 차단·재응시 안내(기존과 같음), 만점형은 만점 기준 안내.
     *  - 필드 없음(구 서버) → passingScore 0 참여형, 양수 커트라인형(기존 판정).
     *  - 조회 JSON 역직렬화·QUIZ/VIDEO+QUIZ 전달, Demo 게이트웨이의 passed=false 제출 완료 처리.
     */
    private static void CheckRequiresPassingS7()
    {
        var questions = Enumerable.Range(1, 10).Select(i => new SurveyQuestion
        {
            QuestionId = i, QuestionType = SurveyQuestionType.SingleChoice, Title = $"문항 {i}", IsScored = true,
            Options = new List<SurveyOption> { new() { OptionId = i * 10 + 1, IsCorrect = true }, new() { OptionId = i * 10 + 2, IsCorrect = false } }
        }).ToList();
        SurveySubmission Submit(int correct, double? passing, bool? requiresPassing)
        {
            var answers = questions.Select((q, index) =>
            {
                var answer = new SurveyAnswer { QuestionId = q.QuestionId };
                answer.SelectedOptionIds.Add(q.Options[index < correct ? 0 : 1].OptionId);
                return answer;
            }).ToList();
            var graded = QuizGrader.Grade(questions, answers, passing);
            return new SurveySubmission
            {
                Answers = answers, Score = graded.Score, Passed = graded.Passed, PassingScore = graded.PassingScore, RequiresPassing = requiresPassing,
                IncorrectQuestionNumbers = graded.IncorrectQuestionNumbers, CorrectCount = graded.CorrectCount,
                ScoredCount = graded.ScoredCount, MaxScore = graded.MaxScore, UnitScored = graded.UnitScored
            };
        }
        var noticeType = typeof(Popup.Managers.PopupManager).Assembly.GetType("Popup.Managers.QuizResultNotice")!;
        bool RequiresPassing(SurveySubmission s) => (bool)noticeType.GetMethod("RequiresPassing", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, new object[] { s })!;

        // 1) 채점·안내·차단 판정
        var join = Submit(3, 5, false);
        var joinNotice = QuizNotice(join, "보안 퀴즈", false);
        Check(join.Passed == false && join.Score == 3 && !RequiresPassing(join)
            && joinNotice.Message == "퀴즈를 완료하여 보안 퀴즈를 종료합니다.\n\n3/10개" && joinNotice.ButtonText == "확인",
            $"[§7] participation below threshold keeps passed=false·score 3 and shows the completion notice ({joinNotice})");
        var joinEqual = Submit(5, 5, false);
        Check(joinEqual.Passed == true && QuizNotice(joinEqual, "보안 퀴즈", false).Message.StartsWith("퀴즈를 완료하여"),
            "[§7] participation at the threshold is passed=true");
        var cut = Submit(3, 5, true);
        var cutNotice = QuizNotice(cut, "보안 퀴즈", false);
        Check(cut.Passed == false && RequiresPassing(cut) && cutNotice.Message.Contains("(통과 기준: 5개 이상)") && cutNotice.ButtonText == "다시 풀기",
            $"[§7] requiresPassing=true cutoff below threshold asks for a retry ({cutNotice})");
        Check(QuizNotice(Submit(6, 5, true), "보안 퀴즈", false).Message.StartsWith("퀴즈를 통과하여"), "[§7] requiresPassing=true cutoff pass notice");
        var fullFail = QuizNotice(Submit(9, 10, true), "보안 퀴즈", false);
        var fullPass = QuizNotice(Submit(10, 10, true), "보안 퀴즈", false);
        Check(fullFail.Message.StartsWith("문제를 모두 맞춰야 퀴즈를 종료할 수 있습니다.") && fullFail.ButtonText == "다시 풀기"
            && fullPass.Message == "퀴즈를 모두 맞추셨습니다.\n보안 퀴즈를 종료합니다.", $"[§7] requiresPassing=true full-score notices ({fullFail} / {fullPass})");
        var legacyJoin = Submit(2, 0, null);
        Check(legacyJoin.Passed == true && !RequiresPassing(legacyJoin) && QuizNotice(legacyJoin, "보안 퀴즈", false).Message.StartsWith("퀴즈를 완료하여"),
            "[§7] missing requiresPassing with passingScore 0 falls back to participation");
        var legacyCut = Submit(3, 5, null);
        Check(legacyCut.Passed == false && RequiresPassing(legacyCut) && QuizNotice(legacyCut, "보안 퀴즈", false).ButtonText == "다시 풀기",
            "[§7] missing requiresPassing with a positive passingScore falls back to cutoff");
        Check(RequiresPassing(Submit(9, 10, null)) && QuizNotice(Submit(9, 10, null), "보안 퀴즈", false).Message.StartsWith("문제를 모두 맞춰야"),
            "[§7] missing requiresPassing with passingScore = max falls back to full-score");

        // 2) PopupManager.SubmitSurveyResult 경로: 참여형 미달은 적재 후 닫힘, 합격 필요 미달은 차단·창 유지
        var submit = typeof(Popup.Managers.PopupManager).GetMethod("SubmitSurveyResult", BindingFlags.Static | BindingFlags.NonPublic)!;
        var failedOnce = typeof(PopupWindow).GetField("_quizFailedOnce", Flags)!;
        foreach (string type in new[] { "QUIZ", "VIDEO_QUIZ" })
        {
            var opened = OpenPopup(type, dto => dto.ShowFooter = true);
            var saved = new List<Popup.Dtos.WpfResultItemDto>();
            opened.Options.EnqueueResult = saved.Add;
            var seen = CloseDialogs("퀴즈를 완료했어요", () => submit.Invoke(null, new object[]
                { opened.Window, opened.Options, new PopupResultBuilder("P7", null, "D-7"), Submit(3, 5, false) }));
            Check(seen.Count == 1 && seen[0].StartsWith("퀴즈를 완료하여") && seen[0].EndsWith("3/10개"),
                $"[§7] {type} participation below threshold shows the completion notice ({string.Join(" / ", seen)})");
            Check(s_closedDialogShadow.SequenceEqual(new[] { true }), $"[§7] {type} completion notice uses the shadow style without the black border");
            Check(opened.Closed() && saved.Count == 1 && saved[0].ResultType == Popup.Dtos.WpfResultType.Submitted
                && saved[0].Score == 3 && saved[0].Passed == false && !(bool)failedOnce.GetValue(opened.Window)!,
                $"[§7] {type} participation below threshold enqueues SUBMITTED(score 3, passed false) and never enters the retry path ({saved.Count})");

            foreach (bool? requires in new bool?[] { true, null })
            {
                var blocked = OpenPopup(type, dto => dto.ShowFooter = true);
                var blockedSaved = new List<Popup.Dtos.WpfResultItemDto>();
                blocked.Options.EnqueueResult = blockedSaved.Add;
                var retry = CloseDialogs("다시 풀어 주세요", () => submit.Invoke(null, new object[]
                    { blocked.Window, blocked.Options, new PopupResultBuilder("P7", null, "D-7"), Submit(3, 5, requires) }));
                Check(retry.Count == 1 && retry[0].Contains("(통과 기준: 5개 이상)") && !blocked.Closed() && blockedSaved.Count == 0
                    && (bool)failedOnce.GetValue(blocked.Window)!,
                    $"[§7] {type} requiresPassing {requires?.ToString() ?? "null"} cutoff below threshold blocks submission and asks for a retry");
                Check(s_closedDialogShadow.SequenceEqual(new[] { true }), $"[§7] {type} retry notice also uses the shadow style");
                ShutdownClose(blocked.Window);
            }
        }

        // 3) 조회 JSON → 팝업 화면: requiresPassing을 QUIZ·VIDEO+QUIZ 화면까지 전달, 없으면 null
        var json = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
        var requiresField = typeof(SurveyPopupView).GetField("_requiresPassing", Flags)!;
        foreach (string type in new[] { "QUIZ", "VIDEO_QUIZ" })
        {
            foreach (bool? value in new bool?[] { false, true, null })
            {
                var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(DemoPopups(type).Single(), json))!.AsObject();
                node.Remove("requiresPassing");
                if (value is bool flag) node["requiresPassing"] = flag;
                var dto = System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.PopupResponseDto>(node.ToJsonString(), json)!;
                var content = PopupFactory.Create(dto).Content;
                var view = content as SurveyPopupView ?? ((VideoQuizPopupView)content!).Quiz;
                Check(dto.RequiresPassing == value && (bool?)requiresField.GetValue(view) == value,
                    $"[§7] {type} requiresPassing {value?.ToString() ?? "absent"} reaches the quiz view");
            }
        }
        Check(DemoPopups("QUIZ").Single().RequiresPassing == true && DemoPopups("VIDEO_QUIZ").Single().RequiresPassing == null,
            "[§7] demo samples: QUIZ declares requiresPassing=true, VIDEO+QUIZ omits it (fallback)");

        // 4) Demo 게이트웨이: 유효한 QUIZ 제출은 passed=false여도 완료
        var gateway = new DemoPopupGateway();
        var next = gateway.GetNextPopupAsync("QUIZ").GetAwaiter().GetResult().Popup!;
        var item = new PopupResultBuilder(next.PopupId, null, next.DeliveryId).BuildSubmitted(Submit(3, 5, false), DateTimeOffset.Now);
        var response = gateway.PostResultAsync(item).GetAwaiter().GetResult();
        Check(response.IsSaved && gateway.CompletedCount == 1 && gateway.GetNextPopupAsync("QUIZ").GetAwaiter().GetResult().Popup == null,
            $"[§7] demo gateway completes a QUIZ SUBMITTED with passed=false ({response.Status} {response.Code})");
    }

    /* QUIZ 미달 안내의 틀린 문항 번호(화면 번호). 결과 항목에는 담지 않는다. */
    private static void CheckQuizFailedMessage43()
    {
        var dto = DemoPopups("QUIZ").Single();
        var options = PopupFactory.Create(dto);
        var view = (SurveyPopupView)options.Content!;
        var questions = (List<SurveyQuestion>)typeof(SurveyPopupView).GetField("_questions", Flags)!.GetValue(view)!;
        var scoredNumbers = questions.Select((question, index) => (question, index)).Where(x => x.question.IsScored)
            .Select(x => x.index + 1).ToList();
        Check(scoredNumbers.Count >= 2, "[설계 43] demo QUIZ has at least two scored questions");

        var none = QuizGrader.Grade(questions, new List<SurveyAnswer>(), dto.PassingScore);
        Check(!none.Passed && none.IncorrectQuestionNumbers.SequenceEqual(scoredNumbers),
            "[설계 43] unanswered scored questions are all listed as incorrect");

        var first = questions.First(question => question.IsScored);
        var correct = new SurveyAnswer { QuestionId = first.QuestionId };
        if (first.QuestionType == SurveyQuestionType.Text) correct.TextAnswer = first.CorrectAnswer ?? string.Empty;
        else correct.SelectedOptionIds.AddRange(first.Options.Where(option => option.IsCorrect == true).Select(option => option.OptionId));
        var answers = new List<SurveyAnswer> { correct };
        var graded = QuizGrader.Grade(questions, answers, dto.PassingScore);
        var expectedWrong = scoredNumbers.Skip(1).ToList();
        Check(graded.IncorrectQuestionNumbers.SequenceEqual(expectedWrong), "[설계 43] a correct answer is removed from the incorrect list");

        var submission = ToSubmission(answers, graded);
        string noAux = QuizNotice(submission, "보안 퀴즈", false).Message;
        Check(noAux.Contains($"틀린 문항: {string.Join(", ", expectedWrong)}번") && noAux.Contains("다시 풀어주세요")
            && !noAux.Contains("'닫기'"), $"[설계 43] failed QUIZ notice lists wrong question numbers ({noAux})");
        string withAux = QuizNotice(submission, "보안 퀴즈", true).Message;
        Check(withAux.Contains("하단 '닫기'로 닫을 수 있습니다"), "[설계 43] the notice mentions the aux close only when it is shown");

        // 안내의 보조 닫기 문장은 창의 실제 표시 조건(HasAuxClose)을 따른다: Overlay 꺼진 QUIZ는 표시, 정상 재생 중 VIDEO+QUIZ는 미표시.
        var hasAux = typeof(PopupWindow).GetProperty("HasAuxClose", Flags)!;
        var notifyFailed = typeof(PopupWindow).GetMethod("NotifyQuizFailed", Flags)!;
        var quiz = OpenPopup("QUIZ", d => d.ShowFooter = true, overlay: false);
        notifyFailed.Invoke(quiz.Window, null);
        var videoQuiz = OpenPopup("VIDEO_QUIZ", d => { d.ShowFooter = true; }, overlay: false);
        notifyFailed.Invoke(videoQuiz.Window, null);
        Check((bool)hasAux.GetValue(quiz.Window)! && !(bool)hasAux.GetValue(videoQuiz.Window)!,
            "[설계 43] aux close notice follows the window's actual aux close state");
        ShutdownClose(quiz.Window);
        ShutdownClose(videoQuiz.Window);

        var item = new PopupResultBuilder("Q43", null).BuildSubmitted(submission, DateTimeOffset.Now);
        string json = System.Text.Json.JsonSerializer.Serialize(item);
        Check(!json.Contains("ncorrect", StringComparison.OrdinalIgnoreCase) && item.Score == graded.Score && item.Passed == graded.Passed,
            "[설계 43] result contract (score·passed) is unchanged and carries no wrong-question list");
    }

    /* ───────────────────────── POL-02-02 : 종료 제어 — Background Overlay 키보드 종료 ───────────────────────── */

    private static void CheckOverlayKeyboardClose44()
    {
        var closeByApp = typeof(PopupWindow).GetMethod("CloseByApp", Flags)!;

        // Overlay 켜짐 + 화면에 닫기 버튼: 앱 닫기만 허용
        var text = OpenPopup("TEXT", dto => { dto.ShowFooter = true; dto.ShowFooterButton = true; dto.Title = "공지 제목 44"; }, overlay: true);
        Check(text.Window.Title == "공지 제목 44", $"[설계 44] window title is the popup title ({text.Window.Title})");
        Check(AltF4Handled(text.Window), "[설계 44] Overlay on: Alt+F4 is swallowed at the key level");
        SendMessage(Hwnd(text.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(!text.Closed() && text.Window.IsVisible, "[설계 44] Overlay on: external WM_CLOSE (Alt+F4 path) is cancelled");
        SendMessage(Hwnd(text.Window), WM_SYSCOMMAND, SC_CLOSE, IntPtr.Zero);
        Check(!text.Closed(), "[설계 44] Overlay on: system menu close (SC_CLOSE) is cancelled");
        text.Window.Close();
        Check(!text.Closed(), "[설계 44] Overlay on: external Window.Close is cancelled");
        PressEscape(text.Window);
        Check(!text.Closed(), "[설계 44] Esc does nothing");
        Click(text.Window, text.Find<Button>("FooterCloseButton"));
        Check(text.Closed(), "[설계 44] Overlay on: footer close (app path) is allowed");

        var direct = OpenPopup("TEXT", dto => { dto.ShowFooter = true; dto.ShowFooterButton = true; }, overlay: true);
        closeByApp.Invoke(direct.Window, null);
        Check(direct.Closed(), "[설계 44] Overlay on: CloseByApp (submit/flow close) is allowed");

        // 화면에 닫기 수단이 없으면(showFooter=false 또는 showFooterButton=false) 키보드 닫기를 막지 않는다(교착 방지).
        foreach ((bool footer, bool button) in new[] { (false, true), (true, false) })
        {
            var bare = OpenPopup("TEXT", dto => { dto.ShowFooter = footer; dto.ShowFooterButton = button; }, overlay: true);
            Check(!AltF4Handled(bare.Window), $"[설계 44] no visible exit (footer {footer}, button {button}): Alt+F4 is not swallowed");
            SendMessage(Hwnd(bare.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            Check(bare.Closed(), $"[설계 44] no visible exit (footer {footer}, button {button}): keyboard close is allowed");
        }

        // POL-02-02 : 종료 제어 — VIDEO도 화면 출구가 없으면 Overlay 예외로 키보드 닫기를 허용한다(시청 기준으로 다시 막지 않는다).
        var video = OpenPopup("VIDEO", dto => { dto.ShowFooter = false; dto.CompletionRatio = 0.8; }, overlay: true);
        Check(!AltF4Handled(video.Window), "[TODO57] Overlay on VIDEO without a visible exit: Alt+F4 is not swallowed");
        SendMessage(Hwnd(video.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(video.Closed(), "[TODO57] Overlay on VIDEO without a visible exit closes by keyboard before watching");

        // POL-02-02 : 종료 제어 — Overlay 켜짐 + 푸터 닫기 표시 VIDEO: 시청 전·후 모두 Alt+F4·WM_CLOSE를 막고 화면 버튼은 시청 기준을 따른다.
        var guarded = OpenPopup("VIDEO", dto => { dto.ShowFooter = true; dto.ShowFooterButton = true; dto.ShowLater = false; dto.CompletionRatio = 0.8; }, overlay: true);
        Check(AltF4Handled(guarded.Window), "[TODO57] Overlay on VIDEO with a footer: Alt+F4 is swallowed before watching");
        SendMessage(Hwnd(guarded.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(!guarded.Closed(), "[TODO57] Overlay on VIDEO with a footer: WM_CLOSE is cancelled before watching");
        Report(guarded.Video!, Snapshot(80));
        Check(AltF4Handled(guarded.Window), "[TODO57] Overlay on VIDEO with a footer: Alt+F4 stays swallowed after watching");
        Click(guarded.Window, guarded.Find<Button>("FooterCloseButton"));
        Check(guarded.Closed(), "[TODO57] Overlay on VIDEO with a footer: the footer close works after watching");

        // POL-02-02 : 종료 제어 — Overlay 꺼짐 VIDEO: 시청 전에도 Alt+F4·WM_CLOSE가 닫는다(화면 닫기 버튼은 계속 비활성).
        var loose = OpenPopup("VIDEO", dto => { dto.ShowFooter = true; dto.ShowFooterButton = true; dto.CompletionRatio = 0.8; }, overlay: false);
        Check(!loose.Find<Button>("FooterCloseButton").IsEnabled && !AltF4Handled(loose.Window),
            "[TODO57] Overlay off VIDEO before watching: close button disabled but Alt+F4 is not swallowed");
        SendMessage(Hwnd(loose.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(loose.Closed(), "[TODO57] Overlay off VIDEO before watching closes by WM_CLOSE");

        // QUIZ Overlay 켜짐: 제출 버튼이 보이므로 키보드 닫기 차단(통과해야 닫힘).
        var quiz = OpenPopup("QUIZ", null, overlay: true);
        SendMessage(Hwnd(quiz.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(!quiz.Closed(), "[설계 44] Overlay on QUIZ blocks keyboard close (submit is visible)");
        ShutdownClose(quiz.Window);

        // VIDEO+QUIZ 잠금 + 푸터 없음 + 재생 실패: 제출에 도달할 수 없으므로 키보드 닫기를 허용한다.
        var stuck = OpenPopup("VIDEO_QUIZ", dto => { dto.ShowFooter = false; dto.CompletionRatio = 0.8; }, overlay: true);
        SendMessage(Hwnd(stuck.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(!stuck.Closed(), "[설계 44] locked VIDEO+QUIZ blocks keyboard close while the video can play");
        FailPlayback(stuck.Video!);
        SendMessage(Hwnd(stuck.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(stuck.Closed(), "[설계 44] locked VIDEO+QUIZ without a reachable exit allows keyboard close after playback failure");

        // Overlay 꺼짐: 기존 동작(Alt+F4·WM_CLOSE 허용), Esc는 무시.
        var off = OpenPopup("TEXT", dto => { dto.ShowFooter = true; dto.ShowFooterButton = true; }, overlay: false);
        Check(!AltF4Handled(off.Window), "[설계 44] Overlay off: Alt+F4 is not swallowed");
        PressEscape(off.Window);
        Check(!off.Closed(), "[설계 44] Overlay off: Esc does nothing");
        SendMessage(Hwnd(off.Window), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        Check(off.Closed(), "[설계 44] Overlay off: keyboard close is allowed");
    }

    /* POL-02-02 : 종료 제어 — (결함 1) 앱 종료(InternalClose(true, true))로 닫히면 사용자 닫기가 취소되는 상태여도 PopupManager가 결과를 저장한다. */
    private static void CheckShutdownSavesResult44()
    {
        var owner = NewOwner();
        try
        {
            foreach ((string type, bool overlay) in new[] { ("VIDEO", false), ("VIDEO_QUIZ", false), ("VIDEO", true), ("VIDEO_QUIZ", true) })
            {
                var manager = new Popup.Managers.PopupManager(owner);
                var dto = DemoPopups(type).Single();
                dto.CompletionRatio = 0.8;
                dto.ShowFooter = true;
                dto.ShowLater = false;
                var options = PopupFactory.Create(dto);
                options.UseBackgroundOverlay = overlay;
                var saved = new List<Popup.Dtos.WpfResultItemDto>();
                options.EnqueueResult = saved.Add;
                manager.Show(options);
                var window = OpenWindows(manager).Single();
                var video = options.Content as VideoPopupView ?? ((VideoQuizPopupView)options.Content!).Video;
                SetPlaybackFailed(video, false);
                Report(video, Snapshot(30, 30));
                window.Close();
                if (!overlay)
                {
                    // POL-02-02 : 종료 제어 — Overlay 꺼짐: 시청 전 외부 닫기가 허용되고 기존 결과 생성기의 시청 기록으로 남는다(LATER로 바꾸지 않음).
                    Check(saved.Count == 1 && saved[0].ResultType == Popup.Dtos.WpfResultType.VideoWatched && saved[0].Video?.WatchedSeconds == 30,
                        $"[TODO57] {type} overlay off: external close before watching saves VIDEO_WATCHED with watched seconds ({saved.Count})");
                    Check(!manager.HasOpenPopups, $"[TODO57] {type} overlay off: external close cleans up the window");
                    continue;
                }
                Check(saved.Count == 0 && window.IsVisible, $"[설계 44] {type} (overlay {overlay}) user close before watching saves nothing");
                ShutdownClose(window);
                Check(saved.Count == 1 && saved[0].ResultType == Popup.Dtos.WpfResultType.VideoWatched && saved[0].Video?.WatchedSeconds == 30,
                    $"[설계 44 결함 1] {type} (overlay {overlay}) shutdown close saves VIDEO_WATCHED with watched seconds ({saved.Count})");
                Check(!manager.HasOpenPopups && !Overlay(manager).IsVisible, $"[설계 44] {type} (overlay {overlay}) shutdown cleans up window and overlay");
            }
        }
        finally { owner.Close(); }
    }

    /*
     * SURVEY·QUIZ 디자인 V2: 흰 본문(여백·푸터 포함), 문항 카드 없이 간격·구분선(마지막 문항 제외), 선택지 흰색 + 연한 테두리·라운드 6,
     * 기본 글자 #222222.
     * POL-06-03 : 표현·수명 — 라디오·체크박스 표시기 없음. 선택 전에는 체크 없음(자리만 예약), 선택 = 체크 + #171717 2px 링(크기 불변),
     * 선택해도 굵기·글자색 불변, 단일/복수는 선택 방식 안내로 구분.
     */
    private static void CheckSurveyColors()
    {
        static string Hex(System.Windows.Media.Brush? brush) => ((System.Windows.Media.SolidColorBrush)brush!).Color.ToString();
        static IEnumerable<DependencyObject> Visuals(DependencyObject root)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                yield return child;
                foreach (DependencyObject nested in Visuals(child)) yield return nested;
            }
        }
        foreach (string type in new[] { "SURVEY", "QUIZ", "SURVEY_PLAIN" })
        {
            var opened = OpenPopup(type);
            opened.Window.UpdateLayout();
            var view = (SurveyPopupView)opened.Options.Content!;
            Check(Hex(opened.Find<Border>("PopupBodyBorder").Background) == "#FFFFFFFF" && Hex(((Grid)view.Content).Background) == "#FFFFFFFF",
                $"[56-10] {type} body and content background is white");
            var cards = Visuals(view).OfType<Border>().Where(b => b.Style == view.FindResource("SurveyQuestionCardStyle")).ToList();
            Check(cards.All(c => Hex(c.Background) == "#00FFFFFF" && c.CornerRadius.TopLeft == 0 && c.Padding.Left == 0)
                  && cards.Take(cards.Count - 1).All(c => c.BorderThickness == new Thickness(0, 0, 0, 1) && Hex(c.BorderBrush) == "#FFE5E5E5")
                  && cards[^1].BorderThickness == new Thickness(0),
                $"[56-10] {type} questions have no card surface and a separator only between questions ({cards.Count})");
            var choices = Visuals(view).OfType<System.Windows.Controls.Primitives.ToggleButton>()
                .GroupBy(c => (c is RadioButton, c.Parent is StackPanel)).Select(g => g.First()).ToList();
            Check(choices.Count == 4, $"[56] {type} sample has single/multiple x vertical/horizontal choices ({choices.Count})");
            foreach (var choice in choices)
            {
                choice.ApplyTemplate();
                var cardBorder = (Border)choice.Template.FindName("Card", choice);
                var ring = (Border)choice.Template.FindName("SelectionRing", choice);
                bool chip = choice.Parent is WrapPanel;
                var mark = (System.Windows.Shapes.Path?)choice.Template.FindName("CheckMark", choice);
                string kind = $"{(choice is RadioButton ? "single" : "multiple")} {(choice.Parent is StackPanel ? "vertical" : "horizontal")}";
                Check(cardBorder.CornerRadius.TopLeft == 6 && ring.CornerRadius.TopLeft == 6, $"[56-11] {type} {kind} choice corner radius is 6");
                Check(Hex(cardBorder.Background) == "#FFFFFFFF" && Hex(cardBorder.BorderBrush) == "#FFE5E5E5" && Hex(choice.Foreground) == "#FF222222",
                    $"[survey colors] {type} {kind} choice is white with a light border and #222222 text");
                Check((chip ? mark == null : mark!.Visibility == Visibility.Hidden) && ring.Visibility == Visibility.Hidden
                      && choice.Template.FindName("IndicatorFrame", choice) == null,
                    $"[56-2] {type} {kind} shows no radio/checkbox indicator and no check before selection");
                if (chip)
                {
                    var presenter = Visuals(choice).OfType<ContentPresenter>().First();
                    double left = presenter.TranslatePoint(new Point(0, 0), cardBorder).X;
                    double right = cardBorder.ActualWidth - left - presenter.ActualWidth;
                    Check(Math.Abs(left - right) < 1, $"[56-2] {type} {kind} chip has equal left/right padding ({left:0.#}/{right:0.#})");
                }
                choice.UpdateLayout();
                Size before = choice.RenderSize;
                choice.IsChecked = true;
                choice.UpdateLayout();
                Check((chip || (mark!.Visibility == Visibility.Visible && Hex(mark.Stroke) == "#FF171717")) && ring.Visibility == Visibility.Visible
                      && Hex(ring.BorderBrush) == "#FF171717" && ring.BorderThickness.Left == 2 && Hex(cardBorder.Background) == "#FFFFFFFF",
                    $"[56-3] {type} selected {kind} shows the #171717 ring{(chip ? "" : " and check")}");
                Check(choice.FontWeight == FontWeights.Normal && Hex(choice.Foreground) == "#FF222222" && choice.RenderSize == before,
                    $"[56-4] {type} selecting {kind} keeps weight, color and size ({before} -> {choice.RenderSize})");
                choice.IsEnabled = false;
                Check(ring.Visibility == Visibility.Visible && (chip || mark!.Visibility == Visibility.Visible),
                    $"[56-3] {type} disabled {kind} still shows its selection");
                choice.IsEnabled = true;
            }
            // POL-06-03 : 표현·수명 — 선택 방식 안내는 제목 끝(필수 표시 뒤)에 12 크기 보조색 Run으로 붙는다. 주관식은 없음.
            // POL-06-02 : 선택·제출 — 정답 수로 제한된 QUIZ 복수 선택은 "최대 N개 선택", SURVEY 최소·최대 선택 수는 "N~M개 선택"·"최소 N개 선택"·"N개 선택"이다.
            static bool MultipleHint(string text) => text == "여러 개 선택 가능"
                || System.Text.RegularExpressions.Regex.IsMatch(text, "^((최대|최소) [0-9]+|[0-9]+~[0-9]+|[0-9]+)개 선택$");
            var hintRuns = Visuals(view).OfType<TextBlock>().SelectMany(t => t.Inlines.OfType<System.Windows.Documents.Run>()
                .Where(r => r.Text.Trim() == "하나 선택" || MultipleHint(r.Text.Trim())).Select(r => (Block: t, Run: r))).ToList();
            int choiceQuestions = opened.Options.Content is SurveyPopupView sv ? cards.Count(c => Visuals(c).OfType<System.Windows.Controls.Primitives.ToggleButton>().Any()) : 0;
            Check(hintRuns.Count == choiceQuestions && hintRuns.Any(h => h.Run.Text.Trim() == "하나 선택") && hintRuns.Any(h => MultipleHint(h.Run.Text.Trim()))
                  && hintRuns.All(h => h.Run.FontSize == 12 && h.Run.FontWeight == FontWeights.Normal && Hex(h.Run.Foreground) == "#FF737373"
                                       && h.Block.Inlines.LastInline == h.Run),
                $"[56-12] {type} the single/multiple hint follows each choice title as a small muted run ({hintRuns.Count}/{choiceQuestions})");
            ShutdownClose(opened.Window);
        }

        // 2026-12-04 설문 디자인 V2 고정: V1 리소스·버전 선택이 남아 있지 않다.
        bool v1Removed;
        try { Application.LoadComponent(new Uri("/popupSample;component/Views/Contents/SurveyDesigns/SurveyStyles.V1.xaml", UriKind.Relative)); v1Removed = false; }
        catch (Exception) { v1Removed = true; }
        Check(typeof(SurveyDesign).GetProperty("Current") == null && v1Removed,
            "[survey design] design is fixed (no version switch, no V1 resource)");
    }

    /*
     * POL-06-02 : 선택·제출
     * QUIZ 복수 선택은 정답 수만큼만 고를 수 있다. 한도에 닿으면 남은 선택지가 비활성화되고 해제하면 풀린다.
     * SURVEY 복수 선택(정답 없음)은 제한이 없다.
     */
    /*
     * [56-8] 같은 문구·다른 optionId: 선택지 문구가 같아도 선택·응답·결과·채점은 optionId로 구분된다.
     * SINGLE(9001·9002·9003 중 9001·9002가 "예")과 MULTIPLE(9201·9202·9203 모두 "예", 정답 9201·9202)을 띄워
     * 실제 컨트롤 선택 → CollectAnswers → PopupResultBuilder 결과 DTO → QuizGrader까지 같은 ID를 쓰는지 본다.
     */
    private static void CheckSameTextOptionIds56()
    {
        static IEnumerable<DependencyObject> Visuals(DependencyObject root)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                yield return child;
                foreach (DependencyObject nested in Visuals(child)) yield return nested;
            }
        }
        static Popup.Dtos.SurveyOptionDto Option(long id, string text, bool correct) =>
            new() { OptionId = id, Value = "V" + id, Text = text, IsCorrect = correct };
        var quiz = OpenPopup("QUIZ", dto =>
        {
            dto.PassingScore = 2;
            dto.Questions = new()
            {
                new() { QuestionId = 9100, Title = "같은 문구 단일 선택", QuestionType = "SINGLE_CHOICE", IsRequired = true, IsScored = true, QuestionScore = 1,
                    Options = new() { Option(9001, "예", false), Option(9002, "예", true), Option(9003, "아니오", false) } },
                new() { QuestionId = 9200, Title = "같은 문구 복수 선택", QuestionType = "MULTIPLE_CHOICE", IsRequired = true, IsScored = true, QuestionScore = 1,
                    Options = new() { Option(9201, "예", true), Option(9202, "예", true), Option(9203, "예", false) } }
            };
        });
        quiz.Window.UpdateLayout();
        var view = (SurveyPopupView)quiz.Options.Content!;
        static long Id(System.Windows.Controls.Primitives.ToggleButton toggle) => ((Popup.Models.SurveyOption)toggle.Tag).OptionId;
        var radios = Visuals(view).OfType<RadioButton>().Where(r => r.Tag is Popup.Models.SurveyOption).ToList();
        var boxes = Visuals(view).OfType<CheckBox>().Where(b => b.Tag is Popup.Models.SurveyOption).ToList();
        Check(radios.Select(Id).SequenceEqual(new long[] { 9001, 9002, 9003 }) && boxes.Select(Id).SequenceEqual(new long[] { 9201, 9202, 9203 }),
            "[56-8] same-text options render as separate controls in optionId order");
        Check(((Popup.Models.SurveyOption)radios[0].Tag).Text == ((Popup.Models.SurveyOption)radios[1].Tag).Text
              && boxes.Select(b => ((Popup.Models.SurveyOption)b.Tag).Text).Distinct().Count() == 1,
            "[56-8] the compared options really share the same visible text");

        List<SurveyAnswer> Collect() => (List<SurveyAnswer>)typeof(SurveyPopupView).GetMethod("CollectAnswers", Flags)!.Invoke(view, null)!;
        var questions = (List<Popup.Models.SurveyQuestion>)typeof(SurveyPopupView).GetField("_questions", Flags)!.GetValue(view)!;

        radios[1].IsChecked = true;   // 두 번째 "예"(9002)
        boxes[1].IsChecked = true;    // 9202
        boxes[2].IsChecked = true;    // 9203 (오답)
        var answers = Collect();
        Check(answers.Single(a => a.QuestionId == 9100).SelectedOptionIds.SequenceEqual(new long[] { 9002 }),
            "[56-8] single choice records the selected same-text option by its own id (9002, not 9001)");
        Check(answers.Single(a => a.QuestionId == 9200).SelectedOptionIds.OrderBy(i => i).SequenceEqual(new long[] { 9202, 9203 }),
            "[56-8] multiple choice records each same-text option id separately");
        var wrong = QuizGrader.Grade(questions, answers, 2);
        Check(wrong.Score == 1 && !wrong.Passed, $"[56-8] grading uses option ids: 9002 correct, {{9202,9203}} wrong → score 1 ({wrong.Score})");

        boxes[2].IsChecked = false;
        boxes[0].IsChecked = true;    // 9201 + 9202 = 정답 집합
        answers = Collect();
        var right = QuizGrader.Grade(questions, answers, 2);
        Check(right.Score == 2 && right.Passed, "[56-8] switching to the other same-text ids changes the graded result (9201+9202 → pass)");
        var item = new PopupResultBuilder("DEMO-QUIZ-56-8", null).BuildSubmitted(new SurveySubmission { Answers = answers }, DateTimeOffset.Now);
        Check(item.Answers!.Single(a => a.QuestionId == 9100).OptionIds.SequenceEqual(new long[] { 9002 })
              && item.Answers!.Single(a => a.QuestionId == 9200).OptionIds.OrderBy(i => i).SequenceEqual(new long[] { 9201, 9202 }),
            "[56-8] result DTO carries the same option ids (no text-based mapping)");
        ShutdownClose(quiz.Window);
    }

    private static void CheckQuizSelectionLimit()
    {
        static IEnumerable<DependencyObject> Visuals(DependencyObject root)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                yield return child;
                foreach (DependencyObject nested in Visuals(child)) yield return nested;
            }
        }
        var quiz = OpenPopup("QUIZ");
        quiz.Window.UpdateLayout();
        var view = (SurveyPopupView)quiz.Options.Content!;
        var all = Visuals(view).OfType<CheckBox>().ToList();
        var two = all.Where(b => ((Popup.Models.SurveyOption)b.Tag).OptionId is >= 2401 and <= 2499).ToList();
        var other = all.Where(b => ((Popup.Models.SurveyOption)b.Tag).OptionId is >= 2201 and <= 2299).ToList();
        Check(two.Count >= 3 && other.Count >= 3, $"[52-5] QUIZ demo has two multiple-choice questions with 2 correct answers ({two.Count}/{other.Count})");
        two[0].IsChecked = true;
        Check(two.All(b => b.IsEnabled), "[52-5] below the limit every option stays enabled");
        two[1].IsChecked = true;
        Check(two.Where(b => b.IsChecked != true).All(b => !b.IsEnabled) && two.Where(b => b.IsChecked == true).All(b => b.IsEnabled),
            "[52-5] reaching 2 correct answers disables the remaining options, selected ones stay enabled to uncheck");
        two[2].IsChecked = true;
        Check(two[2].IsChecked != true && two.Count(b => b.IsChecked == true) == 2, "[52-5] a programmatic third check is reverted");
        two[1].IsChecked = false;
        Check(two.All(b => b.IsEnabled), "[52-5] unchecking one re-enables the options");
        other[0].IsChecked = true;
        Check(other.All(b => b.IsEnabled), "[52-5] the limit is counted per question");
        Check(Visuals(view).OfType<TextBlock>().SelectMany(t => t.Inlines.OfType<System.Windows.Documents.Run>()).Select(r => r.Text.Trim())
                .Where(t => t.StartsWith("최대 ")).SequenceEqual(new[] { "최대 2개 선택", "최대 2개 선택" }),
            "[52-5] limited questions show the maximum selection hint");
        static Popup.Models.SurveyQuestion Question(global::SurveyQuestionType type, params bool?[] correct) => new()
        {
            QuestionType = type,
            Options = correct.Select((c, i) => new Popup.Models.SurveyOption { OptionId = i + 1, Text = "o" + i, IsCorrect = c }).ToList()
        };
        var M = global::SurveyQuestionType.MultipleChoice;
        Check(Question(M, true, false, false).MaxSelections == 1 && Question(M, true, true, false).MaxSelections == 2
              && Question(M, null, null).MaxSelections == null && Question(M, false, false).MaxSelections == null
              && Question(global::SurveyQuestionType.SingleChoice, true, false).MaxSelections == null,
            "[52-5] MaxSelections = correct option count for multiple choice; no correct keys (SURVEY) or single choice = no limit");
        // 배점이 없으면 기본 1점: 모두 비우면 총점 = 문항 수(서버 기본값과 같음). 입력한 배점은 그대로.
        static Popup.Models.SurveyQuestion Scored(long id, double? score) => new()
        {
            QuestionId = id, QuestionType = global::SurveyQuestionType.MultipleChoice, IsScored = true, QuestionScore = score,
            Options = new() { new Popup.Models.SurveyOption { OptionId = id * 10, Text = "o", IsCorrect = true }, new Popup.Models.SurveyOption { OptionId = id * 10 + 1, Text = "x", IsCorrect = false } }
        };
        static SurveyAnswer Right(long id) => new() { QuestionId = id, SelectedOptionIds = new() { id * 10 } };
        var defaults = new List<Popup.Models.SurveyQuestion> { Scored(1, null), Scored(2, null), Scored(3, null) };
        var withOpinion = new List<SurveyQuestion> { Scored(1, 1), Scored(2, 1), new() { QuestionId = 3, QuestionType = SurveyQuestionType.Text, IsScored = false } };
        var opinionAnswers = new List<SurveyAnswer> { Right(1), Right(2), new() { QuestionId = 3, TextAnswer = "추가 의견" } };
        var opinionGrade = QuizGrader.Grade(withOpinion, opinionAnswers, 2);
        Check(opinionGrade.Passed && opinionGrade.Score == 2 && opinionGrade.MaxScore == 2 && opinionGrade.ScoredCount == 2, "unscored text excluded from quiz grade");
        var full = QuizGrader.Grade(defaults, defaults.Select(q => Right(q.QuestionId)).ToList(), 3);
        var partial = QuizGrader.Grade(defaults, new List<SurveyAnswer> { Right(1), Right(2) }, 3);
        var mixed = QuizGrader.Grade(new List<Popup.Models.SurveyQuestion> { Scored(1, null), Scored(2, 2.5) }, new List<SurveyAnswer> { Right(1), Right(2) }, null);
        Check(QuizGrader.DefaultQuestionScore == 1 && full.Score == 3 && full.Passed && partial.Score == 2 && !partial.Passed && mixed.Score == 3.5,
            "[score default] missing question score counts as 1 point so total = question count; explicit scores are kept");
        ShutdownClose(quiz.Window);

        var survey = OpenPopup("SURVEY");
        survey.Window.UpdateLayout();
        var surveyBoxes = Visuals((SurveyPopupView)survey.Options.Content!).OfType<CheckBox>()
            .GroupBy(b => b.Parent).OrderByDescending(g => g.Count()).First().ToList();
        foreach (CheckBox box in surveyBoxes) box.IsChecked = true;
        Check(surveyBoxes.Count >= 3 && surveyBoxes.All(b => b.IsChecked == true && b.IsEnabled), "[52-5] SURVEY multiple choice has no selection limit");
        ShutdownClose(survey.Window);

        // POL-06-02 : 선택·제출 — SURVEY 복수 선택 최소·최대 선택 수(minSelections·maxSelections).
        static Popup.Models.SurveyQuestion Limited(int? min, int? max, params bool?[] correct) => new()
        {
            QuestionType = global::SurveyQuestionType.MultipleChoice, ConfiguredMinSelections = min, ConfiguredMaxSelections = max,
            Options = correct.Select((c, i) => new Popup.Models.SurveyOption { OptionId = i + 1, Text = "o" + i, IsCorrect = c }).ToList()
        };
        Check(Limited(2, 3, null, null, null, null).MaxSelections == 3 && Limited(2, 3, null, null, null, null).MinSelections == 2
              && Limited(1, 3, true, true, false).MaxSelections == 2 && Limited(1, 3, true, true, false).MinSelections == null
              && Limited(null, null, null, null).MaxSelections == null,
            "[선택 수] SURVEY uses configured min/max; QUIZ (correct keys) keeps the correct-count limit and ignores min");
        var optional = Limited(2, null, null, null, null);
        Check(optional.IsAnsweredBy(2, null) && !optional.IsAnsweredBy(1, null) && optional.IsBelowMinimum(1)
              && !optional.IsBelowMinimum(0) && !optional.IsBelowMinimum(2) && Limited(null, null, null, null).IsAnsweredBy(1, null),
            "[선택 수] answered = count >= max(1, min); below minimum = 0 < count < min");
        Check(SurveyPopupView.MultipleChoiceHint(2, 3) == "2~3개 선택" && SurveyPopupView.MultipleChoiceHint(3, 3) == "3개 선택"
              && SurveyPopupView.MultipleChoiceHint(2, null) == "최소 2개 선택" && SurveyPopupView.MultipleChoiceHint(null, 3) == "최대 3개 선택"
              && SurveyPopupView.MultipleChoiceHint(null, null) == "여러 개 선택 가능",
            "[선택 수] multiple choice hint wording matches the admin preview");

        foreach (bool required in new[] { true, false })
        {
            var limited = OpenPopup("SURVEY", transform: dto =>
            {
                var multi = dto.Questions.First(q => q.QuestionType == "MULTIPLE_CHOICE" && q.Options.Count >= 4);
                multi.IsRequired = required;
                multi.MinSelections = 2;
                multi.MaxSelections = 3;
                dto.Questions = new() { multi };
                return dto;
            });
            limited.Window.UpdateLayout();
            var limitedView = (SurveyPopupView)limited.Options.Content!;
            var boxes = Visuals(limitedView).OfType<CheckBox>().ToList();
            Check(required ? !limitedView.CanSubmit : limitedView.CanSubmit, $"[선택 수] no answer: required={required} → submit {(required ? "disabled" : "enabled")}");
            boxes[0].IsChecked = true;
            Check(!limitedView.CanSubmit && limitedView.ResponseProgressText.Contains(required ? "1문항 남음" : "최소 2개"),
                $"[선택 수] one option below the minimum blocks submit (required={required}): {limitedView.ResponseProgressText}");
            boxes[1].IsChecked = true;
            Check(limitedView.CanSubmit, $"[선택 수] reaching the minimum enables submit (required={required})");
            boxes[2].IsChecked = true;
            Check(boxes.Count(b => b.IsChecked == true) == 3 && boxes.Where(b => b.IsChecked != true).All(b => !b.IsEnabled),
                $"[선택 수] reaching the maximum disables remaining options (required={required})");
            ShutdownClose(limited.Window);
        }
    }

    /*
     * 소유자 창이 닫히면 Win32가 소유 창을 함께 파괴해 팝업의 Closing 없이 Closed만 온다.
     * 이 경로에서도 Closing에서 읽던 영상 시청량·다시 보지 않기 체크가 결과에 실려야 한다.
     */
    /*
     * PU001 B-2/B-3/B-6 현행 유지 경로 회귀(B-5 LATER는 CheckLater52).
     *  B-2: passingScore 누락·0 이하·비정상이면 기준 0 → 전부 틀려도 통과(항상 통과 fallback), 안내는 참여형.
     *  B-3: QUIZ 불합격 뒤 '다시 보지 않기' 체크 + 보조 닫기 → HIDDEN(hideDays) 1건만 저장, SUBMITTED 없음.
     *  B-6: VIDEO+QUIZ 재생 실패 → 퀴즈 잠금 유지(자동 활성화 없음)·제출 비활성, 보조 닫기로 닫으면 시청 기록(VIDEO_WATCHED)만 저장.
     *  서버 쪽(HIDDEN·CLOSED·영상+퀴즈 시청은 완료 아님, 숨김 만료 후 재노출)은 WpfResultProcessorTest·PopupDeliveredResultTest·WpfQuizRegressionDatabaseTest.
     */
    private static void CheckRegressionB2356()
    {
        // B-2
        var quizDto = DemoPopups("QUIZ").Single();
        var questions = (List<SurveyQuestion>)typeof(SurveyPopupView).GetField("_questions", Flags)!
            .GetValue((SurveyPopupView)PopupFactory.Create(quizDto).Content!)!;
        foreach (double? passing in new double?[] { null, 0, -5, double.NaN })
        {
            var graded = QuizGrader.Grade(questions, new List<SurveyAnswer>(), passing);
            Check(graded.Passed && graded.Score == 0 && graded.PassingScore == 0 && graded.CorrectCount == 0,
                $"[B-2] passingScore {passing?.ToString() ?? "null"} falls back to always pass with the real score 0");
            Check(QuizNotice(ToSubmission(new List<SurveyAnswer>(), graded), "보안 퀴즈", false).Message.StartsWith("퀴즈를 완료하여"),
                $"[B-2] passingScore {passing?.ToString() ?? "null"} shows the participation notice");
        }

        var owner = NewOwner();
        try
        {
            // B-3
            var manager = new Popup.Managers.PopupManager(owner);
            var dto = DemoPopups("QUIZ").Single();
            dto.ShowFooter = true;
            dto.ShowDoNotShowAgain = true;
            dto.HideDays = 7;
            var options = PopupFactory.Create(dto);
            options.UseBackgroundOverlay = false;
            var saved = new List<Popup.Dtos.WpfResultItemDto>();
            options.EnqueueResult = saved.Add;
            manager.Show(options);
            var window = OpenWindows(manager).Single();
            typeof(PopupWindow).GetMethod("NotifyQuizFailed", Flags)!.Invoke(window, null);   // 불합격 판정 1회(창 유지·결과 없음)
            ((CheckBox)window.FindName("DoNotShowAgainCheckBox")).IsChecked = true;
            var aux = (Button)window.FindName("FooterAuxCloseButton");
            Check(aux.Visibility == Visibility.Visible && saved.Count == 0, "[B-3] failed QUIZ keeps the window with the aux close and no result yet");
            Click(window, aux);
            Check(!manager.HasOpenPopups && saved.Count == 1 && saved[0].ResultType == Popup.Dtos.WpfResultType.Hidden && saved[0].HideDays == 7
                && saved[0].Score == null && saved[0].Passed == null,
                $"[B-3] do-not-show-again after a failed QUIZ saves HIDDEN only ({saved.Count}, {saved.FirstOrDefault()?.ResultType})");

            // B-6
            var videoManager = new Popup.Managers.PopupManager(owner);
            var videoDto = DemoPopups("VIDEO_QUIZ").Single();
            videoDto.ShowFooter = true;
            videoDto.ShowDoNotShowAgain = true;
            videoDto.CompletionRatio = 0.8;
            var videoOptions = PopupFactory.Create(videoDto);
            videoOptions.UseBackgroundOverlay = false;
            var videoSaved = new List<Popup.Dtos.WpfResultItemDto>();
            videoOptions.EnqueueResult = videoSaved.Add;
            videoManager.Show(videoOptions);
            var videoWindow = OpenWindows(videoManager).Single();
            var view = (VideoQuizPopupView)videoOptions.Content!;
            SetPlaybackFailed(view.Video, false);
            Report(view.Video, Snapshot(30, 30));
            FailPlayback(view.Video);
            var submit = (Button)videoWindow.FindName("FooterCloseButton");
            var videoAux = (Button)videoWindow.FindName("FooterAuxCloseButton");
            Check(!view.IsUnlocked && !submit.IsEnabled && videoAux.Visibility == Visibility.Visible
                && !((CheckBox)videoWindow.FindName("DoNotShowAgainCheckBox")).IsEnabled,
                "[B-6] playback failure keeps the quiz locked (no auto unlock), submit disabled, aux close shown");
            Click(videoWindow, videoAux);
            Check(!videoManager.HasOpenPopups && videoSaved.Count == 1 && videoSaved[0].ResultType == Popup.Dtos.WpfResultType.VideoWatched
                && videoSaved[0].Video?.WatchedSeconds == 30 && videoSaved[0].Answers == null,
                $"[B-6] closing after playback failure saves the watch record only ({videoSaved.Count}, {videoSaved.FirstOrDefault()?.ResultType})");
        }
        finally { owner.Close(); }
    }

    /*
     * action 실행 중 뜨는 모달(ShowDialog의 중첩 메시지 루프)에서 창 이름이 title인 창을 찾아 본문 TextBlock 문구를 모으고 닫는다.
     * Application 없이도 HwndSource 목록으로 찾는다.
     */
    /// <summary>마지막 CloseDialogs에서 닫은 안내창마다 퀴즈 완료 형식(섀도우·외곽선 없음)이었는지.</summary>
    private static readonly List<bool> s_closedDialogShadow = new();

    private static List<string> CloseDialogs(string title, Action action)
    {
        var seen = new List<string>();
        s_closedDialogShadow.Clear();
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        timer.Tick += (_, _) =>
        {
            foreach (var source in PresentationSource.CurrentSources.OfType<System.Windows.Interop.HwndSource>().ToList())
            {
                if (source.RootVisual is not Window dialog || dialog.Title != title || !dialog.IsVisible) continue;
                // 기본 형식은 Border(외곽선)→StackPanel, 퀴즈 완료 형식은 Grid[섀도우 판, 본문 Border]→StackPanel.
                var frame = dialog.Content as Border ?? ((Grid)dialog.Content).Children.OfType<Border>().Last();
                s_closedDialogShadow.Add(dialog.Content is Grid grid && grid.Children.OfType<Border>().First().Effect is System.Windows.Media.Effects.DropShadowEffect);
                var texts = ((StackPanel)frame.Child).Children.OfType<TextBlock>().Select(t => t.Text);
                seen.Add(string.Join("|", texts));
                dialog.Close();
            }
        };
        timer.Start();
        try { action(); }
        finally { timer.Stop(); }
        return seen;
    }

    /* POL-06-02 : 선택·제출 — SURVEY 제출: 결과(SUBMITTED)를 큐에 넣은 뒤 제목 없는 "설문조사가 완료되었습니다." 안내를 띄우고 확인하면 닫힌다. */
    private static void CheckSurveyCompletedNotice()
    {
        var opened = OpenPopup("SURVEY", dto => dto.ShowFooter = true);
        var saved = new List<Popup.Dtos.WpfResultItemDto>();
        opened.Options.EnqueueResult = saved.Add;
        var builder = new PopupResultBuilder("P1", null, "D-1");
        var submit = typeof(Popup.Managers.PopupManager).GetMethod("SubmitSurveyResult", BindingFlags.Static | BindingFlags.NonPublic)!;
        var seen = CloseDialogs("설문조사 완료", () => submit.Invoke(null, new object[]
            { opened.Window, opened.Options, builder, new SurveySubmission { Answers = new List<SurveyAnswer>() } }));
        Check(seen.SequenceEqual(new[] { "설문조사가 완료되었습니다." }), $"SURVEY submission shows the completion notice without a heading ({string.Join(" / ", seen)})");
        Check(s_closedDialogShadow.SequenceEqual(new[] { true }), "SURVEY completion notice also uses the shadow style");
        Check(opened.Closed() && saved.Count == 1 && saved[0].ResultType == Popup.Dtos.WpfResultType.Submitted,
            $"SURVEY submission saves SUBMITTED and closes after the notice ({saved.Count})");
    }

    /*
     * POL-15 : 배포·실행 환경 — A-1 6번 백그라운드 기본 실행·자동 시작·--tray.
     *  시작 옵션: --tray > WPF_POPUP_TRAY_ENABLED > 기본 false, WPF_POPUP_AUTOSTART_ENABLED 기본 true, 잘못된 값은 기본값.
     *  자동 시작: 최초 1회 등록(따옴표 경로·--tray 없음)·이력 기록, 이후 사용자 해제 존중, false면 이 앱 값만 삭제, 임시·빌드 경로·SYSTEM 제외.
     *  숨김 시작: 화면 밖·비활성으로 Show 후 숨기고 가운데로 되돌린다.
     *  레지스트리는 HKCU\Software\OksyPopupClient.Tests 아래 테스트 키만 쓰고 끝나면 지운다(실제 Run 키는 건드리지 않음).
     */
    /// <summary>운영 버전정보 창은 공통 PopupAlert와 독립이며 모든 모서리·버튼이 직각이다.</summary>
    private static void CheckVersionInfo20261202()
    {
        var dialog = new VersionInfoDialog();
        Check(dialog.WindowStyle == WindowStyle.None && dialog.ResizeMode == ResizeMode.NoResize
            && !dialog.ShowInTaskbar && dialog.Width == 360, "[20261202] version window is small, fixed and has custom chrome");
        var border = (Border)dialog.FindName("VersionOuterBorder");
        Check(border.CornerRadius == new CornerRadius(0), "[20261202] version window has square corners");
        var footer = (Button)dialog.FindName("VersionCloseButton");
        Check(footer.Height == 32 && footer.MinWidth == 88
            && footer.Padding.Left == 24 && footer.Padding.Right == 24,
            "[20261202] footer button height 32, horizontal padding 24, minimum width 88");
        var header = (Button)dialog.FindName("VersionHeaderCloseButton");
        Check(header.Width == 40 && header.Height == 40, "[20261202] titlebar close button has 40 DIP target");
        var product = (TextBlock)dialog.FindName("ProductNameText");
        var version = (TextBlock)dialog.FindName("VersionText");
        Check(!string.IsNullOrWhiteSpace(product.Text) && version.Text == ClientVersion.Value,
            "[20261202] product metadata and actual API client version are shown");
        // 운영 트레이는 false 설정과 무관하게 켜지고, 개발 환경의 명시 false는 유지한다.
        bool expected = !BuildProfile.AllowsExternalConfiguration;
        Check(StartupOptions.Resolve(LaunchArguments.Parse(Array.Empty<string>()), _ => null, false, true).TrayEnabled == expected,
            "[20261202] production forces tray; development respects configured false");
        dialog.Close();
    }

    private static void CheckBackgroundStartupA16()
    {
        Check(Popup.Services.LaunchArguments.Parse(new[] { "--tray" }).Tray && Popup.Services.LaunchArguments.Parse(new[] { "-Tray" }).Tray
            && !Popup.Services.LaunchArguments.Parse(Array.Empty<string>()).Tray && !Popup.Services.LaunchArguments.Parse(new[] { "--show-main" }).Tray,
            "[A-1 6] --tray is parsed case-insensitively with single or double hyphen");
        Popup.Services.StartupOptions Resolve(string[] args, string? tray, string? autostart) =>
            Popup.Services.StartupOptions.Resolve(Popup.Services.LaunchArguments.Parse(args),
                name => name == Popup.Services.StartupOptions.TrayEnvironmentVariable ? tray
                    : name == Popup.Services.StartupOptions.AutostartEnvironmentVariable ? autostart : null);
        bool prodTray = !Popup.Services.BuildProfile.AllowsExternalConfiguration;
        Check(Resolve(Array.Empty<string>(), null, null) == new Popup.Services.StartupOptions(prodTray, true), "[A-1 6] developer: no tray; production: tray required; autostart on");
        Check(Resolve(new[] { "--tray" }, "false", null).TrayEnabled, "[A-1 6] --tray wins over WPF_POPUP_TRAY_ENABLED=false");
        Check(Resolve(Array.Empty<string>(), " TRUE ", null).TrayEnabled && Resolve(Array.Empty<string>(), "1", null).TrayEnabled
            && Resolve(Array.Empty<string>(), "maybe", null).TrayEnabled == prodTray && Resolve(Array.Empty<string>(), "", null).TrayEnabled == prodTray,
            "[A-1 6] tray env accepts true/1, invalid or empty falls back to false");
        Check(!Resolve(Array.Empty<string>(), null, "false").AutostartEnabled && !Resolve(Array.Empty<string>(), null, "off").AutostartEnabled
            && Resolve(Array.Empty<string>(), null, "yes").AutostartEnabled && Resolve(Array.Empty<string>(), null, "maybe").AutostartEnabled,
            "[A-1 6] autostart env false/off disables, invalid falls back to true");

        // appsettings(Startup)은 환경변수 다음 순위: 명령행 > 환경변수 > appsettings > 기본값.
        Popup.Services.StartupOptions Configured(string[] args, string? tray, string? autostart, bool? configuredTray, bool? configuredAutostart) =>
            Popup.Services.StartupOptions.Resolve(Popup.Services.LaunchArguments.Parse(args),
                name => name == Popup.Services.StartupOptions.TrayEnvironmentVariable ? tray
                    : name == Popup.Services.StartupOptions.AutostartEnvironmentVariable ? autostart : null,
                configuredTray, configuredAutostart);
        Check(Configured(Array.Empty<string>(), null, null, true, false) == new Popup.Services.StartupOptions(true, false),
            "[A-1 6] appsettings Startup values apply when there is no argument or environment variable");
        Check(Configured(Array.Empty<string>(), "false", "true", true, false) == new Popup.Services.StartupOptions(prodTray, true),
            "[A-1 6] environment variables win over appsettings");
        Check(Configured(new[] { "--tray" }, null, null, false, null).TrayEnabled
            && Configured(Array.Empty<string>(), "maybe", "maybe", true, false) == new Popup.Services.StartupOptions(true, false)
            && Configured(Array.Empty<string>(), null, null, null, null) == new Popup.Services.StartupOptions(prodTray, true),
            "[A-1 6] --tray wins over appsettings false, invalid environment values fall back to appsettings, nothing set uses defaults");
        // 주석·끝 쉼표가 있는 실제 appsettings.json(EXE 옆 파일 또는 내장 리소스)을 읽고 Startup 항목을 가져온다.
        var load = typeof(Popup.MainWindow).GetMethod("LoadPopupClientSettings", BindingFlags.Static | BindingFlags.NonPublic)!;
        var loaded = (PopupClientSettings)load.Invoke(null, null)!;
        Check(loaded.TrayEnabled == false && loaded.AutostartEnabled == true && loaded.BaseUrl.Length > 0 && loaded.AuthLoginPath == "/p/api/wpf/auth/login",
            $"[A-1 6] commented appsettings.json parses with Startup values (tray {loaded.TrayEnabled}, autostart {loaded.AutostartEnabled})");

        const string testRoot = @"Software\OksyPopupClient.Tests";
        string runKey = testRoot + @"\Run", stateKey = testRoot + @"\State";
        const string installed = @"C:\Program Files\Oksy Popup\popupSample.exe";
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(testRoot, throwOnMissingSubKey: false);
        try
        {
            string? path = installed; bool system = false;
            var service = new Popup.Services.WindowsStartupService(runKey, stateKey, () => path, () => system);
            string? RunValue() { using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKey); return key?.GetValue("OksyPopupClient") as string; }
            using (var other = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(runKey)) other.SetValue("OtherApp", "\"C:\\Other\\other.exe\"");

            Check(service.ApplyFirstRunPolicy(true) == Popup.Services.WindowsStartupService.AutostartOutcome.Registered
                && RunValue() == "\"" + installed + "\"" && service.IsInitialized() && service.IsEnabled(),
                $"[A-1 6] first run registers the quoted EXE path without --tray ({RunValue()})");
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKey, writable: true)) key!.DeleteValue("OksyPopupClient");   // 사용자가 해제
            Check(service.ApplyFirstRunPolicy(true) == Popup.Services.WindowsStartupService.AutostartOutcome.AlreadyInitialized && RunValue() == null,
                "[A-1 6] a user's removal is respected on later runs (no forced re-registration)");
            service.SetEnabled(true);
            Check(RunValue() == "\"" + installed + "\"", "[A-1 6] the tray toggle can register again by user choice");
            Check(service.ApplyFirstRunPolicy(false) == Popup.Services.WindowsStartupService.AutostartOutcome.Removed && RunValue() == null,
                "[A-1 6] WPF_POPUP_AUTOSTART_ENABLED=false removes only this app's value");
            using (var other = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKey))
                Check(other?.GetValue("OtherApp") as string == "\"C:\\Other\\other.exe\"", "[A-1 6] other Run entries are untouched");

            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(stateKey, throwOnMissingSubKey: false);
            foreach ((string? candidate, bool asSystem, Popup.Services.WindowsStartupService.AutostartOutcome expected) in new[]
            {
                (System.IO.Path.Combine(System.IO.Path.GetTempPath(), "x", "popupSample.exe"), false, Popup.Services.WindowsStartupService.AutostartOutcome.SkippedTemporaryPath),
                (@"D:\src\popup-frameWork\Popup\bin\Release\popupSample.exe", false, Popup.Services.WindowsStartupService.AutostartOutcome.SkippedTemporaryPath),
                ((string?)null, false, Popup.Services.WindowsStartupService.AutostartOutcome.SkippedTemporaryPath),
                (installed, true, Popup.Services.WindowsStartupService.AutostartOutcome.SkippedSystemAccount),
            })
            {
                path = candidate; system = asSystem;
                Check(service.ApplyFirstRunPolicy(true) == expected && RunValue() == null && !service.IsInitialized(),
                    $"[A-1 6] {candidate ?? "(no path)"} (system {asSystem}) is not registered and leaves no history ({expected})");
            }
        }
        finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(testRoot, throwOnMissingSubKey: false); }

        // 숨김 시작: 화면 밖·비활성·작업 표시줄 없음으로 Show → Hide 후 작업 영역 가운데로 복귀.
        var prepare = typeof(Popup.App).GetMethod("PrepareHiddenStartup", BindingFlags.Static | BindingFlags.NonPublic)!;
        var restore = typeof(Popup.App).GetMethod("RestoreStartupPosition", BindingFlags.Static | BindingFlags.NonPublic)!;
        var window = new Window { Width = 420, Height = 270, ShowInTaskbar = true };
        prepare.Invoke(null, new object[] { window });
        window.Show();
        // WPF가 -32000을 -16384로 보정하므로 화면 밖(-10000 미만) 여부만 본다.
        bool offscreen = window.Left < -10000 && window.Top < -10000 && !window.ShowActivated && !window.ShowInTaskbar && !window.IsActive;
        string shownState = $"left {window.Left}, top {window.Top}, activated {window.ShowActivated}, taskbar {window.ShowInTaskbar}, active {window.IsActive}";
        window.Hide();
        restore.Invoke(null, new object[] { window });
        Rect area = SystemParameters.WorkArea;
        Check(offscreen && window.Left >= area.Left && window.Top >= area.Top && window.Left + 420 <= area.Right + 1 && window.ShowActivated && !window.IsVisible,
            $"[A-1 6] hidden startup shows off-screen without activation, then returns to the work area ({window.Left}, {window.Top}; shown: {shownState})");
        window.Close();
    }

    private static void CheckOwnerCloseSavesResult()
    {
        foreach (string type in new[] { "VIDEO", "TEXT" })
        {
            var owner = NewOwner();
            var manager = new Popup.Managers.PopupManager(owner);
            var dto = DemoPopups(type).Single();
            dto.ShowFooter = true;
            dto.ShowDoNotShowAgain = type == "TEXT";
            var options = PopupFactory.Create(dto);
            options.UseBackgroundOverlay = false;
            var saved = new List<Popup.Dtos.WpfResultItemDto>();
            options.EnqueueResult = saved.Add;
            bool closing = false;
            manager.Show(options);
            var window = OpenWindows(manager).Single();
            window.Closing += (_, _) => closing = true;
            Check(window.Owner == owner, $"[owner close] {type} popup is owned by the owner window");
            if (options.Content is VideoPopupView video)
            {
                SetPlaybackFailed(video, false);
                Report(video, Snapshot(30, 30));
            }
            else
                ((CheckBox)window.FindName("DoNotShowAgainCheckBox")).IsChecked = true;
            owner.Close();
            Check(!manager.HasOpenPopups && saved.Count == 1, $"[owner close] {type} popup closes with its owner and saves one result (closing raised: {closing})");
            if (type == "VIDEO")
                Check(saved[0].ResultType == Popup.Dtos.WpfResultType.VideoWatched && saved[0].Video?.WatchedSeconds == 30,
                    $"[owner close] VIDEO keeps the watched seconds ({saved[0].ResultType}, {saved[0].Video?.WatchedSeconds})");
            else
                Check(saved[0].ResultType == Popup.Dtos.WpfResultType.Hidden && saved[0].HideDays > 0,
                    $"[owner close] TEXT keeps the do-not-show-again choice ({saved[0].ResultType})");
        }
    }

    /*
     * POL-02-03 : 푸터 역할
     * 나중에 보기. 모든 유형에서 showFooter·showLater가 모두 true일 때만 버튼이 보이고, 누르면 결과 LATER로 닫힌다.
     * 다시 보지 않기 체크·영상 시청량이 있어도 LATER이며 hideDays·video를 싣지 않는다. 완료 전 닫기 잠금 중에도 닫힌다.
     */
    private static void CheckLater52()
    {
        foreach (string type in new[] { "TEXT", "IMAGE", "VIDEO", "SURVEY", "QUIZ", "VIDEO_QUIZ", "FOOTER_LINK" })
        {
            foreach ((bool footer, bool showLater, bool expected) in new[] { (true, true, true), (true, false, false), (false, true, false) })
            {
                var opened = OpenPopup(type, dto => { dto.ShowFooter = footer; dto.ShowLater = showLater; });
                Check((opened.Find<Button>("FooterLaterButton").Visibility == Visibility.Visible) == expected,
                    $"[52-2] {type} later button {(expected ? "shown" : "hidden")} (footer {footer}, showLater {showLater})");
                ShutdownClose(opened.Window);
            }
        }
        Check(!new Popup.Dtos.PopupResponseDto().ShowLater, "[52-2] ShowLater defaults to false");

        // 나중에 보기는 Footer 왼쪽 끝, 다시 보지 않기·확인/제출은 그 오른쪽이다.
        foreach (string type in new[] { "TEXT", "IMAGE", "VIDEO", "SURVEY", "QUIZ", "VIDEO_QUIZ", "FOOTER_LINK" })
        {
            var opened = OpenPopup(type, dto => { dto.ShowFooter = true; dto.ShowLater = true; dto.ShowDoNotShowAgain = true; });
            opened.Window.UpdateLayout();
            var footerArea = opened.Find<Grid>("FooterArea");
            var laterButton = opened.Find<Button>("FooterLaterButton");
            double LeftOf(FrameworkElement element) => element.TranslatePoint(new System.Windows.Point(0, 0), footerArea).X;
            double laterRight = LeftOf(laterButton) + laterButton.ActualWidth;
            Check(Math.Abs(LeftOf(laterButton)) < 0.5 && laterButton.ActualWidth > 0, $"[later-left] {type} later button is at the left end ({LeftOf(laterButton)})");
            Check(LeftOf(opened.Find<CheckBox>("DoNotShowAgainCheckBox")) >= laterRight && LeftOf(opened.Find<Button>("FooterCloseButton")) >= laterRight,
                $"[later-left] {type} do-not-show-again and main button stay right of later");
            ShutdownClose(opened.Window);
        }

        var builder = new PopupResultBuilder("P1", 7, "D-1");
        builder.SetVideoProgress(Snapshot(30));
        var later = builder.BuildOnClose(DateTimeOffset.Now, true, true);
        Check(later.ResultType == Popup.Dtos.WpfResultType.Later && later.HideDays == null && later.Video == null && later.DeliveryId == "D-1",
            $"[52-2] later wins over do-not-show-again and video ({later.ResultType})");
        Check(builder.BuildOnClose(DateTimeOffset.Now, false, true).ResultType == Popup.Dtos.WpfResultType.Hidden,
            "[52-2] without later the do-not-show-again choice still produces HIDDEN");

        var owner = NewOwner();
        try
        {
            foreach ((string type, bool overlay) in new[] { ("TEXT", false), ("VIDEO", false), ("VIDEO_QUIZ", false), ("QUIZ", true), ("VIDEO", true) })
            {
                var manager = new Popup.Managers.PopupManager(owner);
                var dto = DemoPopups(type).Single();
                dto.ShowFooter = true;
                dto.ShowLater = true;
                dto.ShowDoNotShowAgain = true;
                dto.CompletionRatio = 0.8;
                var options = PopupFactory.Create(dto);
                options.UseBackgroundOverlay = overlay;
                var saved = new List<Popup.Dtos.WpfResultItemDto>();
                options.EnqueueResult = saved.Add;
                manager.Show(options);
                var window = OpenWindows(manager).Single();
                var video = options.Content as VideoPopupView ?? (options.Content as VideoQuizPopupView)?.Video;
                if (video != null)
                {
                    SetPlaybackFailed(video, false);
                    Report(video, Snapshot(30, 30));
                }
                ((CheckBox)window.FindName("DoNotShowAgainCheckBox")).IsChecked = true;
                if (overlay)
                    Check((bool)typeof(PopupWindow).GetProperty("BlocksExternalClose", Flags)!.GetValue(window)!, $"[52-2] {type} overlay counts the later button as a visible exit");
                var button = (Button)window.FindName("FooterLaterButton");
                Check(button.IsEnabled, $"[52-2] {type} later button stays enabled while closing is locked");
                typeof(PopupWindow).GetMethod("LaterButton_Click", Flags)!
                    .Invoke(window, new object[] { button, new RoutedEventArgs(Button.ClickEvent) });
                Check(!window.IsVisible && saved.Count == 1 && saved[0].ResultType == Popup.Dtos.WpfResultType.Later
                    && saved[0].HideDays == null && saved[0].Video == null,
                    $"[52-2] {type} (overlay {overlay}) later closes a locked popup and saves LATER only ({saved.Count}, {saved.FirstOrDefault()?.ResultType})");
                Check(!manager.HasOpenPopups, $"[52-2] {type} (overlay {overlay}) later cleans up the window");
            }
        }
        finally { owner.Close(); }
    }

    /* POL-02-02 : 종료 제어 — (결함 2) Overlay를 띄운 뒤 팝업 생성이 실패하면 Overlay를 닫고 예외를 그대로 올린다. */
    /*
     * POL-01-02 : 기본값의 적용
     * 모든 팝업은 백그라운드 동작을 차단한다 — useBackgroundOverlay 기본값 true를 보장한다.
     * 서버 응답 JSON에서 필드를 뺐을 때(PopupApiService와 같은 역직렬화 옵션) DTO·PopupOptions가 true이고
     * PopupManager가 실제로 Overlay를 띄우는지 유형별로 확인한다. 명시 false는 정상 명시값이라 그대로 따른다.
     */
    private static void CheckOverlayDefault52()
    {
        var json = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
        Popup.Dtos.PopupResponseDto FromServerJson(Popup.Dtos.PopupResponseDto dto, bool? overlay)
        {
            var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(dto, json))!.AsObject();
            node.Remove("useBackgroundOverlay");
            if (overlay is bool value) node["useBackgroundOverlay"] = value;
            return System.Text.Json.JsonSerializer.Deserialize<Popup.Dtos.PopupResponseDto>(node.ToJsonString(), json)!;
        }
        var owner = NewOwner();
        try
        {
            var closeByApp = typeof(PopupWindow).GetMethod("CloseByApp", Flags)!;
            foreach (string type in new[] { "TEXT", "IMAGE", "VIDEO", "SURVEY", "QUIZ", "VIDEO_QUIZ" })
            {
                var dto = FromServerJson(DemoPopups(type).First(), overlay: null);
                Check(dto.UseBackgroundOverlay, $"[설계 52-4] {type}: omitted useBackgroundOverlay deserializes as true");
                var options = PopupFactory.Create(dto);
                Check(options.UseBackgroundOverlay, $"[설계 52-4] {type}: PopupOptions default keeps the overlay on");
                var manager = new Popup.Managers.PopupManager(owner);
                manager.Show(options);
                Check(Overlay(manager).IsVisible, $"[설계 52-4] {type}: PopupManager shows the background overlay by default");
                closeByApp.Invoke(OpenWindows(manager).Single(), null);
                Check(!Overlay(manager).IsVisible && !manager.HasOpenPopups, $"[설계 52-4] {type}: overlay closes with the popup");
            }
            var explicitOff = PopupFactory.Create(FromServerJson(DemoPopups("TEXT").Single(), overlay: false));
            Check(!explicitOff.UseBackgroundOverlay, "[설계 52-4] explicit false is a valid value and is kept");
        }
        finally
        {
            owner.Close();
        }
    }

    private static void SetUserPlacement(PopupWindow window, Point? placement) =>
        typeof(PopupWindow).GetField("_userPlacement", Flags)!.SetValue(window, placement);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int width, int height, uint flags);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint command);

    /*
     * 설계 76: 화면 변경·세션 전환 뒤 Overlay를 현재 모니터 영역으로 다시 맞추고, 팝업 위치를 다시 정하고, 팝업을 Overlay 위로 올린다.
     * 실제 VM 해상도 변화는 만들 수 없어 Overlay를 줄여 좌상단에 둔 상태·팝업이 밀린 상태를 만든 뒤 PopupManager.HandleDisplayChange를 직접 부른다.
     */
    private static void CheckDisplayChangeRecovery76()
    {
        string logDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "popup-display-test-" + Guid.NewGuid().ToString("N"));
        var logProperty = typeof(Popup.Services.DisplayDiagnostics).GetProperty("LogDirectory", BindingFlags.Static | BindingFlags.NonPublic)!;
        object? previousLog = logProperty.GetValue(null);
        logProperty.SetValue(null, logDirectory);
        var owner = NewOwner();
        try
        {
            var manager = new Popup.Managers.PopupManager(owner);
            var options = PopupFactory.Create(DemoPopups("TEXT").Single());
            options.UseBackgroundOverlay = true;
            options.SizeMode = PopupSizeMode.Fixed;
            manager.Show(options);
            var popup = OpenWindows(manager).Single();
            popup.UpdateLayout();
            double centerLeft = popup.Left, centerTop = popup.Top;
            var overlays = (System.Collections.Generic.IReadOnlyList<Window>)typeof(Popup.Managers.BackgroundOverlayManager)
                .GetProperty("Windows", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Overlay(manager))!;
            var screens = System.Windows.Forms.Screen.AllScreens;
            Check(overlays.Count == screens.Length, $"[설계 76] one overlay per monitor ({overlays.Count}/{screens.Length})");

            // 해상도가 잠시 줄었을 때처럼 Overlay를 작게 좌상단으로, 팝업을 좌상단으로 밀어 둔다.
            IntPtr overlayHandle = new System.Windows.Interop.WindowInteropHelper(overlays[0]).Handle;
            SetWindowPos(overlayHandle, IntPtr.Zero, screens[0].Bounds.Left, screens[0].Bounds.Top, 200, 150, 0x0010 | 0x0004);
            popup.Left = SystemParameters.WorkArea.Left; popup.Top = SystemParameters.WorkArea.Top;

            typeof(Popup.Managers.PopupManager).GetMethod("HandleDisplayChange", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(manager, new object[] { "test" });
            popup.UpdateLayout();
            GetWindowRect(overlayHandle, out NativeRect rect);
            var bounds = screens[0].Bounds;
            Check(rect.Left == bounds.Left && rect.Top == bounds.Top && rect.Right - rect.Left == bounds.Width && rect.Bottom - rect.Top == bounds.Height,
                $"[설계 76] overlay is refit to the monitor bounds ({rect.Left},{rect.Top} {rect.Right - rect.Left}x{rect.Bottom - rect.Top} vs {bounds})");
            Check(Math.Abs(popup.Left - centerLeft) < 0.6 && Math.Abs(popup.Top - centerTop) < 0.6,
                $"[설계 76] the shown popup returns to its configured position ({popup.Left}, {popup.Top})");

            // 팝업이 Overlay보다 z-순서 위(먼저 나오는 창)에 있다.
            IntPtr popupHandle = new System.Windows.Interop.WindowInteropHelper(popup).Handle;
            bool popupAbove = false;
            for (IntPtr walk = GetWindow(overlayHandle, 3 /* GW_HWNDPREV */); walk != IntPtr.Zero; walk = GetWindow(walk, 3))
                if (walk == popupHandle) { popupAbove = true; break; }
            Check(popupAbove, "[설계 76] the popup stays above the refit overlay");

            string logText = System.IO.File.ReadAllText(System.IO.Directory.GetFiles(logDirectory, "display-*.log").Single());
            Check(logText.Contains("test (보정 전)") && logText.Contains("test (보정 후)") && logText.Contains("overlay#0") && logText.Contains("popup ")
                  && logText.Contains("screen ") && logText.Contains("px=") && logText.Contains("userPlacement=none"),
                "[설계 76] display diagnostics log records monitors and popup/overlay rectangles before and after");

            // 1초 뒤 한 번 더 맞춘다(VM 복귀처럼 화면이 단계적으로 바뀌는 경우).
            popup.Left = SystemParameters.WorkArea.Left; popup.Top = SystemParameters.WorkArea.Top;
            DateTime until = DateTime.Now.AddSeconds(2.5);
            while (DateTime.Now < until && !System.IO.File.ReadAllText(System.IO.Directory.GetFiles(logDirectory, "display-*.log").Single()).Contains("test +1s (보정 후)"))
                System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => System.Threading.Thread.Sleep(20), System.Windows.Threading.DispatcherPriority.Background);
            Check(Math.Abs(popup.Left - centerLeft) < 0.6 && Math.Abs(popup.Top - centerTop) < 0.6,
                $"[설계 76] a second pass one second later fixes a window moved after the first pass ({popup.Left}, {popup.Top})");

            // 끌어 옮긴 위치가 있으면 그 값을 로그에 남긴다.
            SetUserPlacement(popup, new Point(SystemParameters.WorkArea.Left + 40, SystemParameters.WorkArea.Top + 30));
            typeof(Popup.Managers.PopupManager).GetMethod("HandleDisplayChange", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(manager, new object[] { "dragged" });
            logText = System.IO.File.ReadAllText(System.IO.Directory.GetFiles(logDirectory, "display-*.log").Single());
            string expectedPlacement = $"userPlacement={SystemParameters.WorkArea.Left + 40:0.#},{SystemParameters.WorkArea.Top + 30:0.#}";
            Check(logText.Contains("dragged (보정 후)") && logText.Contains(expectedPlacement),
                $"[설계 76] display diagnostics log records the dragged position ({expectedPlacement})");

            // Logging.DisplayDiagnosticsEnabled=false: 파일은 쓰지 않고 재배치는 그대로 한다.
            Popup.Services.DisplayDiagnostics.Enabled = false;
            try
            {
                SetUserPlacement(popup, null);
                popup.Left = SystemParameters.WorkArea.Left; popup.Top = SystemParameters.WorkArea.Top;
                typeof(Popup.Managers.PopupManager).GetMethod("HandleDisplayChange", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(manager, new object[] { "disabled-log" });
                popup.UpdateLayout();
                logText = System.IO.File.ReadAllText(System.IO.Directory.GetFiles(logDirectory, "display-*.log").Single());
                Check(!logText.Contains("disabled-log") && Math.Abs(popup.Left - centerLeft) < 0.6 && Math.Abs(popup.Top - centerTop) < 0.6,
                    $"[설계 76] DisplayDiagnosticsEnabled=false writes no log but still repositions ({popup.Left}, {popup.Top})");
            }
            finally { Popup.Services.DisplayDiagnostics.Enabled = true; }

            ShutdownClose(popup);
            Check(!Overlay(manager).IsVisible && !(bool)typeof(Popup.Managers.PopupManager).GetField("_displayEventsAttached", Flags)!.GetValue(manager)!,
                "[설계 76] closing the popup detaches the display events");
        }
        finally
        {
            owner.Close();
            logProperty.SetValue(null, previousLog);
            try { System.IO.Directory.Delete(logDirectory, true); } catch { }
        }
    }

    private static void CheckOverlayCleanupOnFailure44()
    {
        var owner = NewOwner();
        try
        {
            var manager = new Popup.Managers.PopupManager(owner);
            var broken = PopupFactory.Create(DemoPopups("TEXT").Single());
            broken.UseBackgroundOverlay = true;
            broken.SizeMode = (PopupSizeMode)999;   // PopupWindow 생성자(ApplyWindowSize)가 예외를 던진다
            Exception? error = null;
            try { manager.Show(broken); } catch (Exception exception) { error = exception; }
            Check(error is InvalidOperationException && !Overlay(manager).IsVisible && !manager.HasOpenPopups,
                $"[설계 44 결함 2] creation failure rethrows and closes the overlay ({error?.GetType().Name})");

            var ok = PopupFactory.Create(DemoPopups("TEXT").Single());
            ok.UseBackgroundOverlay = true;
            manager.Show(ok);
            Check(Overlay(manager).IsVisible && manager.HasOpenPopups, "[설계 44] the next popup shows with its overlay");
            ShutdownClose(OpenWindows(manager).Single());
            Check(!Overlay(manager).IsVisible, "[설계 44] overlay closes with the popup");
        }
        finally { owner.Close(); }
    }

    /*
     * POL-05-02 : 완료·화면 이탈
     * POL-05-03 : 결합 화면
     * VIDEO+QUIZ 중복 머리말(D3)과 시청 비율 경계(D4).
     * D4: 일반 VIDEO·VIDEO+QUIZ·Demo 결과 판정이 서버(PopupService: min(watched,duration)/duration 4자리 내림)와 같은 식을 쓴다.
     * D3: 서버가 videoTitle=surveyTitle·같은 description을 내려주면 퀴즈 머리말에서 반복하지 않는다.
     */
    private static void CheckVideoCompletion53()
    {
        // 기준 바로 아래 decimal 비율(double 변환 시 0.8로 올라가던 값), 정확한 도달, 직후, 상한·비정상 기준.
        decimal justBelow = 0.7999999999999999999999999999m * 100m;
        var cases = new (decimal Watched, decimal Duration, double Required, bool Expected, string Label)[]
        {
            (justBelow, 100m, 0.8, false, "decimal 0.79999… just below 0.8"),
            (79.99m, 100m, 0.8, false, "0.7999 below 0.8"),
            (80m, 100m, 0.8, true, "exactly 0.8"),
            (80.01m, 100m, 0.8, true, "0.8001 above 0.8"),
            (5.6m, 7m, 0.8, true, "5.6/7 = 0.8 exact"),
            (80.009m, 100m, 0.80005, false, "5-digit required: floor 0.8000 < 0.80005"),
            (150m, 100m, 1.0, true, "watched over duration is clamped to 1"),
            (99.99m, 100m, double.NaN, false, "NaN required falls back to 1.0"),
            (10m, 100m, -1, true, "negative required clamps to 0"),
            (10m, 0m, 0, false, "zero duration never completes"),
        };
        foreach (var c in cases)
        {
            bool helper = VideoCompletion.IsReached(c.Watched, c.Duration, c.Required);
            Check(helper == c.Expected, $"[설계 53-16 D4] VideoCompletion {c.Label}: {helper}");
            var snapshot = new VideoProgressSnapshot { DurationSeconds = c.Duration, PositionSeconds = 0, MaximumPositionSeconds = 0, WatchedSeconds = c.Watched };
            Check(VideoPopupView.IsCompletionReached(snapshot, c.Required) == c.Expected,
                $"[설계 53-16 D4] plain VIDEO close rule matches server formula: {c.Label}");
        }
        Check(VideoCompletion.WatchedRatio(justBelow, 100m) == 0.7999m, "[설계 53-16 D4] watched ratio floors to 4 digits like the server");

        // VIDEO+QUIZ 잠금 해제와 Demo 결과 판정(서버 code)이 같은 경계를 쓴다.
        var owner = NewOwner();
        try
        {
            foreach (var (watched, unlocked) in new[] { (justBelow, false), (80m, true) })
            {
                var dto = DemoPopups("VIDEO_QUIZ").Single();
                dto.CompletionRatio = 0.8;
                var view = (VideoQuizPopupView)PopupFactory.Create(dto).Content!;
                typeof(VideoQuizPopupView).GetMethod("UpdateProgress", Flags)!.Invoke(view,
                    new object[] { new VideoProgressSnapshot { DurationSeconds = 100, PositionSeconds = 100, MaximumPositionSeconds = 100, WatchedSeconds = watched } });
                Check(view.IsUnlocked == unlocked, $"[설계 53-16 D4] VIDEO+QUIZ unlock at {watched}/100 is {unlocked}");
                Check(VideoPopupView.IsCompletionReached(new VideoProgressSnapshot { DurationSeconds = 100, WatchedSeconds = watched }, 0.8) == view.IsUnlocked,
                    $"[설계 53-16 D4] VIDEO and VIDEO+QUIZ agree at {watched}/100");

                var gateway = new DemoPopupGateway();
                var source = DemoPopups("VIDEO_QUIZ").Single();
                source.CompletionRatio = 0.8;
                gateway.ConfigurePopup(source);
                var delivered = gateway.GetNextPopupAsync("VIDEO_QUIZ").Result.Popup!;
                var question = delivered.Questions.First();
                var response = gateway.PostResultAsync(new Popup.Dtos.WpfResultItemDto
                {
                    DeliveryId = delivered.DeliveryId, PopupId = delivered.PopupId, ResultType = Popup.Dtos.WpfResultType.Submitted,
                    Answers = new() { new Popup.Dtos.PopupSubmitAnswerRequestDto { QuestionId = question.QuestionId, OptionIds = new() { question.Options.First().OptionId } } },
                    Score = 100, Passed = true,
                    Video = new Popup.Dtos.WpfVideoProgressDto { DurationSeconds = 100, PositionSeconds = 100, MaximumPositionSeconds = 100, WatchedSeconds = watched }
                }).Result;
                Check(unlocked ? response.Status == "ACCEPTED" : response.Status == "REJECTED" && response.Code == "R4006",
                    $"[설계 53-16 D4] Demo VIDEO+QUIZ submit at {watched}/100 → {response.Status}/{response.Code} (server code R4006(INVALID_VIDEO))");
            }

            // D3: 서버 형태(같은 제목)는 퀴즈 머리말 제목을 숨기고, 다른 제목은 그대로 보인다.
            // [20261110 후속 7] 설명은 영상 아래에 그리지 않고(showDescription 무시) 퀴즈 머리말에 한 번만 표시한다.
            // 서식 설명이 있으면 서식(SurveyDescriptionRich), 없으면 일반 description, 빈 설명은 접는다.
            var richDescription = System.Text.Json.Nodes.JsonNode.Parse("[{\"alignment\":\"LEFT\",\"runs\":[{\"text\":\"서식 설명\",\"bold\":true}]}]")!;
            (string Label, Action<Popup.Dtos.PopupResponseDto> Edit, bool TitleShown, bool PlainShown, bool RichShown)[] headers =
            {
                ("server shape (same title/description)", _ => { }, false, true, false),
                ("video description hidden", d => d.Content = WithContent(d, "showDescription", false), false, true, false),
                ("different survey title", d => d.Content = WithContent(d, "surveyTitle", "퀴즈 별도 제목"), true, true, false),
                ("empty description", d => d.Content = WithContent(d, "description", ""), false, false, false),
                ("rich description", d => d.Content = WithContent(d, "descriptionBlocks", richDescription.DeepClone()), false, false, true),
                ("rich description, video description hidden", d =>
                {
                    d.Content = WithContent(d, "descriptionBlocks", richDescription.DeepClone());
                    d.Content = WithContent(d, "showDescription", false);
                }, false, false, true),
            };
            foreach (var h in headers)
            {
                var dto = DemoPopups("VIDEO_QUIZ").Single();
                h.Edit(dto);
                var view = (VideoQuizPopupView)PopupFactory.Create(dto).Content!;
                var title = (TextBlock)view.Quiz.FindName("SurveyTitleText");
                var description = (TextBlock)view.Quiz.FindName("SurveyDescriptionText");
                var rich = (StackPanel)view.Quiz.FindName("SurveyDescriptionRich");
                var videoDescription = (TextBlock)view.Video.FindName("DescriptionTextBlock");
                Check((title.Visibility == Visibility.Visible) == h.TitleShown, $"[설계 53-16 D3] {h.Label}: quiz title visible={title.Visibility}");
                Check((description.Visibility == Visibility.Visible) == h.PlainShown, $"[20261110 후속 7] {h.Label}: quiz plain description visible={description.Visibility}");
                Check((rich.Visibility == Visibility.Visible) == h.RichShown, $"[20261110 후속 7] {h.Label}: quiz rich description visible={rich.Visibility}");
                Check(videoDescription.Visibility == Visibility.Collapsed, $"[20261110 후속 7] {h.Label}: video description is not shown above the quiz");
            }
            // 단독 VIDEO는 기존과 같이 showDescription으로 설명을 표시한다.
            var plainVideo = (VideoPopupView)PopupFactory.Create(DemoPopups("VIDEO").First()).Content!;
            Check(((TextBlock)plainVideo.FindName("DescriptionTextBlock")).Visibility == Visibility.Visible,
                "[20261110 후속 7] standalone VIDEO keeps its description");
            // 2026-11-24 VIDEO 설명 서식(descriptionBlocks): 글자가 있으면 문단 정렬을 살려 그리고 일반 텍스트는 숨긴다. 없으면 일반 텍스트.
            var richBlocks = new List<Popup.Dtos.PopupTextBlockDto>
            {
                new() { Alignment = "RIGHT", Runs = new() { new() { Text = "※ 소리 안내" } } },
                new() { Runs = new() { new() { Text = "사용자 설명", Bold = true } } }
            };
            var richVideo = new VideoPopupView("T", @"Mediademo.mp4", "※ 소리 안내" + System.Environment.NewLine + "사용자 설명", descriptionBlocks: richBlocks);
            var richHost = (StackPanel)richVideo.FindName("DescriptionRich");
            var richParagraphs = richHost.Children.OfType<TextBlock>().ToList();
            Check(richHost.Visibility == Visibility.Visible && ((TextBlock)richVideo.FindName("DescriptionTextBlock")).Visibility == Visibility.Collapsed
                && richParagraphs.Count == 2 && richParagraphs[0].TextAlignment == TextAlignment.Right && richParagraphs[1].TextAlignment == TextAlignment.Left
                && richParagraphs[1].Inlines.OfType<System.Windows.Documents.Run>().Any(r => r.FontWeight == FontWeights.Bold),
                "[VIDEO description] rich description blocks keep paragraph alignment and run formatting");
            richVideo.ApplyBodyFontSize(18);
            Check(richParagraphs.All(p => p.FontSize == 18), "[VIDEO description] body font size applies to rich paragraphs");
            var blankRich = new VideoPopupView("T", @"Mediademo.mp4", "일반 설명", descriptionBlocks: new List<Popup.Dtos.PopupTextBlockDto> { new() { Runs = new() } });
            Check(((TextBlock)blankRich.FindName("DescriptionTextBlock")).Visibility == Visibility.Visible
                && ((StackPanel)blankRich.FindName("DescriptionRich")).Visibility == Visibility.Collapsed, "[VIDEO description] blank blocks fall back to the plain description");
            var quizOnly = (SurveyPopupView)PopupFactory.Create(DemoPopups("QUIZ").First()).Content!;
            Check(((TextBlock)quizOnly.FindName("SurveyTitleText")).Visibility == Visibility.Visible
                && ((TextBlock)quizOnly.FindName("SurveyDescriptionText")).Visibility == Visibility.Visible,
                "[설계 53-16 D3] plain QUIZ keeps its title and description");
            // [20261110 후속 8] 문항 제목 앞 자동 번호(01·02)를 만들지 않는다(관리자 미리보기와 같음).
            var questionList = (Panel)quizOnly.FindName("QuestionListPanel");
            static IEnumerable<DependencyObject> Tree(DependencyObject node) =>
                new[] { node }.Concat(LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>().SelectMany(Tree));
            var numbered = Tree(questionList).OfType<TextBlock>().Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.Text ?? "", @"^\d{2}$")).ToList();
            Check(questionList.Children.Count > 0 && numbered.Count == 0,
                $"[20261110 후속 8] QUIZ question cards render no automatic number: {string.Join(",", numbered.Select(t => t.Text))}");
        }
        finally { owner.Close(); }
    }

    /*
     * POL-02-01 : 창 구조 — 팝업 공통 스크롤바(TODO61-23 후속, 2026-12-04).
     * 폐쇄망 웹 CSS 기준 모양(폭 15, #C4C4C4 채색 7·사방 4 투명·반원 끝, 화살표 없음, 최소 Thumb 17)과
     * 웹과 같은 구조(스크롤 영역이 본문 끝까지 넓어져 스크롤바가 본문 오른쪽 끝에 붙고, 여백 28/24는 내용과 함께 스크롤)를 확인한다.
     */
    private static void CheckPopupScrollBar61_23()
    {
        // 최소 Thumb 길이 보정(뷰포트 확대) 계산: 트랙 300·뷰포트 300·거리 299,700이면 Thumb = 17.
        double inflated = PopupScrollViewportConverter.Inflate(300, 299700, 300);
        Check(Math.Abs(300 * inflated / (299700 + inflated) - 17) < 0.01 && PopupScrollViewportConverter.Inflate(300, 300, 300) == 300,
            "[61-23 scroll] min thumb 17 only inflates the viewport when the thumb would be shorter");

        void Configure(Popup.Dtos.PopupResponseDto dto, int width, int height, bool footer)
        {
            dto.SizeMode = "FIXED"; dto.Width = width; dto.Height = height; dto.ShowFooter = footer; dto.PopupPosition = "CENTER";
            dto.MinimumWidth = 300; dto.MinimumHeight = 300; dto.MaximumWidth = 1200; dto.MaximumHeight = 900;
        }
        Rect R(FrameworkElement e, Window w) => new(e.TranslatePoint(new Point(0, 0), w), new Size(e.ActualWidth, e.ActualHeight));
        System.Windows.Controls.Primitives.ScrollBar Bar(DependencyObject root) => VisualTree(root).OfType<System.Windows.Controls.Primitives.ScrollBar>()
            .Single(b => b.Orientation == Orientation.Vertical && b.IsVisible);
        void CheckShape(System.Windows.Controls.Primitives.ScrollBar bar, ScrollViewer viewer, string label)
        {
            var thumb = bar.Track.Thumb;
            var paint = VisualTree(thumb).OfType<Border>().Single(b => b.Margin == new Thickness(4));
            double expected = Math.Max(17, bar.ActualHeight * viewer.ViewportHeight / viewer.ExtentHeight);
            Check(Math.Abs(bar.ActualWidth - 15) < 0.01 && Math.Abs(thumb.ActualWidth - 15) < 0.01
                  && ((System.Windows.Media.SolidColorBrush)paint.Background).Color.ToString() == "#FFC4C4C4" && paint.CornerRadius.TopLeft == 3.5
                  && Math.Abs(paint.ActualWidth - 7) < 0.01 && Math.Abs(thumb.ActualHeight - expected) < 0.6
                  && VisualTree(bar).OfType<System.Windows.Controls.Primitives.RepeatButton>().All(r => r == bar.Track.DecreaseRepeatButton || r == bar.Track.IncreaseRepeatButton),
                $"[61-23 scroll] {label}: width 15, #C4C4C4 paint 7 with round ends, no arrows, thumb {thumb.ActualHeight:0.#} = max(17, {expected:0.#})");
        }

        // TEXT: 스크롤바가 본문 오른쪽·위·아래 끝에 붙고, 글자 시작 위치(28·24)는 그대로이며 여백이 내용과 함께 스크롤된다.
        string longText = string.Join("\n", Enumerable.Range(1, 60).Select(i => $"{i}번째 줄 스크롤 확인용 본문입니다."));
        foreach (bool bottomDescription in new[] { false, true })
        {
            var text = OpenPopup("TEXT", dto => Configure(dto, 600, 420, true), transform: dto => WithContent(dto, c =>
            {
                c["showPlainText"] = true; c["plainText"] = longText; c["textBlocks"] = null;
                c["showBottomDescription"] = bottomDescription; c["bottomDescription"] = "하단 설명"; c["bottomDescriptionUrl"] = null;
            }));
            text.Window.UpdateLayout();
            var view = (FrameworkElement)text.Options.Content!;
            Rect content = R(text.Find<FrameworkElement>("PopupContent"), text.Window);
            var bar = Bar(view);
            var viewer = (ScrollViewer)view.FindName("BodyScrollViewer");
            Rect b = R(bar, text.Window);
            var plain = (FrameworkElement)view.FindName("PlainTextBlock");
            Rect p = R(plain, text.Window);
            // 하단 설명도 같은 스크롤 안(웹과 같음): 설명은 스크롤 내용의 마지막 요소다.
            var bottom = (Border)view.FindName("BottomDescriptionBox");
            Check(System.Windows.Media.VisualTreeHelper.GetParent(bottom) == view.FindName("BodyContentPanel") && bottom.IsVisible == bottomDescription,
                $"[61-23 scroll] TEXT bottom description scrolls with the body (visible {bottomDescription})");
            // 웹과 같은 간격: 본문 끝 아래 여백은 공통 24뿐(본문 자체 아래 여백 0), 하단 설명은 본문과 16 간격·안쪽 16·테두리 1.
            var panel = (FrameworkElement)view.FindName("BodyContentPanel");
            double last = bottomDescription ? R(bottom, text.Window).Bottom : p.Bottom;
            // 공통 여백 24는 BleedToBody가 내용 패널 Margin으로 넣는다: 마지막 요소 = 패널 끝, 그 아래 스크롤 끝까지 24.
            double below = viewer.ExtentHeight - (R(panel, text.Window).Top - R(viewer, text.Window).Top + viewer.VerticalOffset) - (last - R(panel, text.Window).Top);
            Check(Math.Abs(R(panel, text.Window).Bottom - last) < 0.6 && Math.Abs(below - 24) < 0.6,
                $"[61-23 spacing] TEXT (bottom description {bottomDescription}): only the common 24 below the last element ({below:0.#})");
            if (bottomDescription)
                Check(Math.Abs(R(bottom, text.Window).Top - p.Bottom - 16) < 0.6 && bottom.Padding == new Thickness(16) && bottom.BorderThickness == new Thickness(1) && bottom.CornerRadius == new CornerRadius(4),
                    $"[61-23 spacing] TEXT bottom description: gap 16 ({R(bottom, text.Window).Top - p.Bottom:0.#}), padding 16, border 1, radius 4 (web outlined Paper p:2)");
            Check(Math.Abs(b.Right - (content.Right + 28)) < 0.6 && Math.Abs(b.Top - (content.Top - 24)) < 0.6 && Math.Abs(b.Bottom - (content.Bottom + 24)) < 0.6
                  && Math.Abs(p.Left - content.Left) < 0.6 && Math.Abs(p.Top - content.Top) < 0.6
                  && Math.Abs(p.Width - (content.Width - 15)) < 0.6,
                $"[61-23 scroll] TEXT (bottom description {bottomDescription}): bar at the body edge {b}, text starts at the content origin {p} (width = content - 15)");
            CheckShape(bar, viewer, $"TEXT bottomDescription={bottomDescription}");
            viewer.ScrollToVerticalOffset(10); text.Window.UpdateLayout();
            Check(Math.Abs(R(plain, text.Window).Top - (content.Top - 10)) < 0.6, "[61-23 scroll] TEXT top padding scrolls with the text (no clip line 24 below the header)");
            viewer.ScrollToTop(); text.Window.UpdateLayout();
            System.Windows.Controls.Primitives.ScrollBar.PageDownCommand.Execute(null, bar); text.Window.UpdateLayout();
            double afterPage = viewer.VerticalOffset;
            bar.Track.Thumb.RaiseEvent(new System.Windows.Controls.Primitives.DragDeltaEventArgs(0, 20)); text.Window.UpdateLayout();
            Check(afterPage > 0 && viewer.VerticalOffset > afterPage, $"[61-23 scroll] TEXT track page-down ({afterPage:0.#}) and thumb drag ({viewer.VerticalOffset:0.#}) still scroll");
            ShutdownClose(text.Window);
        }

        // 아주 긴 본문은 Thumb 최소 길이 17을 지킨다(위치·끌기도 같은 길이 기준).
        var veryLong = OpenPopup("TEXT", dto => Configure(dto, 600, 420, true), transform: dto => WithContent(dto, c =>
        {
            c["showPlainText"] = true; c["plainText"] = string.Join("\n", Enumerable.Range(1, 1500).Select(i => $"{i}")); c["textBlocks"] = null;
            c["showBottomDescription"] = false;
        }));
        veryLong.Window.UpdateLayout();
        var longView = (FrameworkElement)veryLong.Options.Content!;
        var longBar = Bar(longView);
        var longViewer = (ScrollViewer)longView.FindName("BodyScrollViewer");
        CheckShape(longBar, longViewer, "TEXT very long");
        longViewer.ScrollToEnd(); veryLong.Window.UpdateLayout();
        Check(Math.Abs(R(longBar.Track.Thumb, veryLong.Window).Bottom - R(longBar, veryLong.Window).Bottom) < 0.6,
            "[61-23 scroll] min-length thumb reaches the track end at the last offset");
        ShutdownClose(veryLong.Window);

        // SURVEY: 머리말(제목·설명)도 스크롤 안이라 위는 머리글 바로 아래부터. 공통 푸터가 제출하면 아래까지, 본문 제출 영역이 있으면 그 위에서 끝난다.
        foreach (bool footer in new[] { true, false })
        {
            var survey = OpenPopup("SURVEY", dto => Configure(dto, 640, 460, footer));
            survey.Window.UpdateLayout();
            var view = (SurveyPopupView)survey.Options.Content!;
            Rect content = R(survey.Find<FrameworkElement>("PopupContent"), survey.Window);
            var viewer = (ScrollViewer)view.FindName("QuestionScrollViewer");
            var bar = Bar(viewer);
            Rect b = R(bar, survey.Window);
            Rect list = R((FrameworkElement)view.FindName("QuestionListPanel"), survey.Window);
            Rect scroll = R(viewer, survey.Window);
            double bottomLimit = footer ? content.Bottom + 24 : R((FrameworkElement)view.FindName("SubmissionArea"), survey.Window).Top;
            Rect title = R((FrameworkElement)view.FindName("SurveyTitleText"), survey.Window);
            Check(Math.Abs(b.Right - (content.Right + 28)) < 0.6 && Math.Abs(scroll.Left - (content.Left - 28)) < 0.6 && Math.Abs(b.Top - (content.Top - 24)) < 0.6
                  && Math.Abs(b.Bottom - bottomLimit) < 0.6 && Math.Abs(list.Left - content.Left) < 0.6 && Math.Abs(list.Width - (content.Width - 15)) < 0.6
                  && Math.Abs(title.Left - content.Left) < 0.6 && Math.Abs(title.Top - (content.Top + 4)) < 0.6,
                $"[61-23 scroll] SURVEY footer={footer}: bar at the body edge {b}, questions keep the content origin {list}");
            CheckShape(bar, viewer, $"SURVEY footer={footer}");
            ShutdownClose(survey.Window);
        }

        // VIDEO+QUIZ: 영상·퀴즈 공용 스크롤도 본문 오른쪽·위 끝까지.
        var videoQuiz = OpenPopup("VIDEO_QUIZ", dto => { Configure(dto, 640, 520, true); dto.CompletionRatio = 0.8; });
        videoQuiz.Window.UpdateLayout();
        {
            var view = (VideoQuizPopupView)videoQuiz.Options.Content!;
            var viewer = ((Grid)view.Content).Children.OfType<ScrollViewer>().Single();
            Rect content = R(videoQuiz.Find<FrameworkElement>("PopupContent"), videoQuiz.Window);
            var bar = Bar(viewer);
            Rect b = R(bar, videoQuiz.Window);
            Rect video = R(view.Video, videoQuiz.Window);
            Check(Math.Abs(b.Right - (content.Right + 28)) < 0.6 && Math.Abs(b.Top - (content.Top - 24)) < 0.6
                  && Math.Abs(video.Left - content.Left) < 0.6 && Math.Abs(video.Top - content.Top) < 0.6,
                $"[61-23 scroll] VIDEO+QUIZ: bar at the body edge {b}, video keeps the content origin {video}");
            CheckShape(bar, viewer, "VIDEO+QUIZ");
        }
        ShutdownClose(videoQuiz.Window);

        // IMAGE 설명: 스크롤바는 설명 상자 안쪽 오른쪽 끝(테두리 1 안), 글자는 여백 16 안쪽.
        var image = OpenPopup("IMAGE", dto => Configure(dto, 640, 560, true), transform: dto => WithContent(dto, c =>
        {
            c["showDescription"] = true; c["description"] = string.Join(" ", Enumerable.Range(1, 200).Select(i => $"설명{i}"));
        }));
        image.Window.UpdateLayout();
        {
            var view = (FrameworkElement)image.Options.Content!;
            var box = (FrameworkElement)view.FindName("DescriptionContainer");
            var bar = Bar(box);
            Rect b = R(bar, image.Window), outer = R(box, image.Window);
            Rect textBox = R((FrameworkElement)view.FindName("ImageDescriptionText"), image.Window);
            Check(Math.Abs(b.Right - (outer.Right - 1)) < 0.6 && Math.Abs(b.Top - (outer.Top + 1)) < 0.6
                  && Math.Abs(textBox.Left - (outer.Left + 1 + 16)) < 0.6 && Math.Abs(textBox.Top - (outer.Top + 1 + 16)) < 0.6,
                $"[61-23 scroll] IMAGE description: bar at the inner box edge {b}, text inside padding 16 {textBox}");
            CheckShape(bar, VisualTree(box).OfType<ScrollViewer>().Single(), "IMAGE description");
        }
        ShutdownClose(image.Window);
    }

    private static IEnumerable<DependencyObject> VisualTree(DependencyObject node)
    {
        yield return node;
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(node); i++)
            foreach (var child in VisualTree(System.Windows.Media.VisualTreeHelper.GetChild(node, i))) yield return child;
    }

    /*
     * POL-02-03 : 푸터 역할
     * TODO61-18(2026-11-18): 푸터 버튼(나중에 보기·확인·바로가기·제출)과 본문 제출 버튼은 높이 34, 푸터 행은 64(진행 문구가 있으면 자동·최소 64). 나중에 보기는 보조 버튼 모양·최소 너비 118을 유지하고
     * 주 버튼과 세로 중앙이 같다. 결과 안내창(PopupAlert)이 공유하는 ActionButtonStyle 높이 44는 그대로다.
     */
    private static void CheckFooterButtonHeight61_18()
    {
        var owner = NewOwner();
        try
        {
            foreach (double? footerSize in new double?[] { null, 18 })
            foreach (bool footer in new[] { true, false })
            foreach (var dto in Popup.Services.DemoPopupDataService.CreatePopups())
            {
                dto.ShowLater = true; dto.ShowFooter = footer; dto.FooterFontSize = footerSize;
                var options = PopupFactory.Create(dto);
                options.UseBackgroundOverlay = false;
                var window = new PopupWindow(options) { ShowActivated = false, Left = -3000, Top = 0 };
                window.Show(); window.UpdateLayout();
                try
                {
                    var buttons = VisualTree(window).OfType<Button>()
                        .Where(b => b.IsVisible && b.ActualWidth > 0 && b.Content is "나중에 보기" or "확인" or "바로가기" or "제출").ToList();
                    var later = buttons.FirstOrDefault(b => Equals(b.Content, "나중에 보기"));
                    var main = buttons.FirstOrDefault(b => !Equals(b.Content, "나중에 보기"));
                    var footerRow = (RowDefinition)window.FindName("FooterRow");
                    var footerArea = (FrameworkElement)window.FindName("FooterArea");
                    if (footer)
                    {
                        bool fixedRow = dto.PopupType is "TEXT" or "IMAGE";
                        Check(fixedRow ? Math.Abs(footerRow.ActualHeight - 64) < 0.6 : footerRow.ActualHeight >= 64 - 0.5,
                            $"[TODO61-18] {dto.PopupId} fs={footerSize}: footer row {(fixedRow ? "is" : "is at least")} 64 ({footerRow.ActualHeight:0.#})");
                        Check(footerArea.ActualHeight + 30 <= footerRow.ActualHeight + 0.6,
                            $"[TODO61-18] {dto.PopupId} fs={footerSize}: footer content ({footerArea.ActualHeight:0.#}) fits the row ({footerRow.ActualHeight:0.#}) with 15 above and below");
                    }
                    double Center(Button b) => b.TranslatePoint(new Point(0, b.ActualHeight / 2), window).Y;
                    Check((buttons.Count > 0 || !footer) && buttons.All(b => Math.Abs(b.ActualHeight - 34) < 0.6)
                        && (later == null || later.ActualWidth >= 118 - 0.5) && (later == null || main == null || Math.Abs(Center(later) - Center(main)) < 1),
                        $"[TODO61-18] {dto.PopupId} footer={footer} fs={footerSize}: footer buttons are 34 high and aligned: "
                        + string.Join(", ", buttons.Select(b => $"{b.Content}={b.ActualWidth:0.#}x{b.ActualHeight:0.#}")));
                }
                finally { window.Close(); }
            }
            var probe = new PopupWindow(PopupFactory.Create(DemoPopups("TEXT").First()));
            var shared = (Style)probe.FindResource("ActionButtonStyle");
            probe.Close();
            Check(shared.Setters.OfType<Setter>().Any(x => x.Property == FrameworkElement.HeightProperty && Equals(x.Value, 44.0)),
                "[TODO61-18] shared ActionButtonStyle (result dialog) keeps height 44");
        }
        finally { owner.Close(); }
    }

    private static System.Text.Json.JsonElement WithContent(Popup.Dtos.PopupResponseDto dto, string key, System.Text.Json.Nodes.JsonNode value)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(dto.Content.GetRawText())!.AsObject();
        node[key] = value;
        return System.Text.Json.JsonDocument.Parse(node.ToJsonString()).RootElement.Clone();
    }
}
