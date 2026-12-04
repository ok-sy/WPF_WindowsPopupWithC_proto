using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Popup;
using Popup.Dtos;
using Popup.Models;
using Popup.Services;
using Popup.Services.Auth;
using Popup.Views.Windows;

/*
 * POL-14-02 : Demo 모드
 * POL-16-02 : 재현 가능한 검증
 * ■ API Demo(-Demo -Api) 회귀 검증(저장소 추적)
 * - in : 없음(실행 인자 사용 안 함)
 * - out: 콘솔 PASS 검사 건수 · 실패 시 Exception("FAIL: 메시지")
 * - 검사 항목(앞 번호는 검사 메시지의 태그와 같다):
 *  51-1 실행 인자 해석(-Demo·--demo·-Api 단독·대소문자·순서·모르는 인자)
 *  51-3 HTTP 기록 마스킹(Authorization·accessToken)·응답 본문 종류(EMPTY·INVALID_JSON·JSON·NO_RESPONSE)
 *  51-4~7 로컬 모의 HTTP 서버(HttpListener, localhost 임의 포트)에 실제 DemoWindow·PopupApiService·PopupResultQueue 경로로
 *       로그인→수동 조회(입력 JSON 본문)→TEXT 팝업 표시→닫기→결과 실제 전송→자동 다음 조회 없음,
 *       401 재로그인 1회 후 같은 요청 재전송, 결과 전송 실패 시 같은 resultId·본문 재전송·미전송 시 조회 보류,
 *       popup=null·빈 응답·잘못된 JSON·HTTP 500·팝업 생성 오류의 구분 기록, 연결별 결과 큐 파일 분리
 *  51-8 인메모리 Demo 화면 구성 유지
 *  51 후속(2026-11-30, TODO51 T01~T30 중 모의 서버로 가능한 것) 조회 응답 처리 실패(빈 본문·JSON 구문·HTML·타입 오류·표시 변환 실패)의
 *       장애 결과(resultCode=400, resultType 없음, 확보한 ID만) 실제 전송, popup=null·HTTP 오류는 장애 결과 없음,
 *       결과 저장 업무 status(ACCEPTED·DUPLICATE·REJECTED·RETRYABLE_ERROR·INTERNAL_ERROR, code 생략, status 숫자·누락, resultId 불일치)와
 *       HTTP 상태 분리 표시, 요청·응답 보기(HTTP 원문: 요청줄·헤더·빈 줄·본문 원문 / JSON: 본문 들여쓰기, 토큰 값만 마스킹)·요약 칸,
 *       장애 주입(참고 서버 시나리오 헤더 X-Reference-* 부착, 로그 표시, 로그인 요청에는 없음)
 *  참고 서버 연동(선택): 환경변수 WPF_REFERENCE_BASE_URL(예: http://127.0.0.1:18080)이 있으면 새로 띄운 wpf-api-reference에
 *       실제 DemoWindow로 정상·장애 주입 시나리오를 실행한다(서버를 새로 시작한 상태에서 1회만 통과한다: 메모리 상태 사용).
 *  54-2 모드 표시·모드별 하단 고정 실행 영역, 54-3~5 상세옵션 그룹 탭·조건부 표시(숨김/비활성+사유)·즉시 검증·변경 표시·탭별 기본값 복원,
 *       숨김 입력은 적용하지 않고 값 보존, 복사본 편집(원본 DTO 불변)
 *  54-6 연결 적용 후 연결 설정 접힘·대상/인증 요약, 54-7 로그 구분([조회]/[결과]/[로그인]), 54-8 실행 상태 표시
 *  target "로컬 서버 사용" 체크박스: appsettings DemoApiTargets 읽기, 시작 값 유지·체크 표시, 체크/해제 시 Base URL·로그인 경로 전환,
 *       Dev 주소가 빈 설정이면 Base URL을 비우고 안내
 * 개발계/검증계 실제 서버 확인은 이 검증의 범위가 아니다(수동 확인 항목).
 *   실행: dotnet run --project scripts/ApiDemoTests
 *   경로 변경 검증: WPF_TEST_QUERY_PATH·WPF_TEST_RESULT_PATH 환경변수(모의 서버도 같은 경로로 받음). 참고 서버 연동(WPF_REFERENCE_BASE_URL)을
 *     다른 경로로 띄운 서버에 돌릴 때는 WPF_TEST_LOGIN_PATH도 함께 준다(scripts/run-wpf-api-reference.ps1로 같은 appsettings 경로로 기동).
 * 내부(internal·private) 멤버는 리플렉션으로 접근하므로 이름을 바꾸면 이 검증도 함께 고친다. 실제 창을 잠깐 띄운다.
 */
internal static class Program
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static int _checks;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("FAIL: " + message);
        _checks++;
    }

    [STAThread]
    private static void Main()
    {
        // 창 이벤트·await 이후 코드가 UI 스레드에서 이어지도록 WPF 동기화 컨텍스트를 둔다(Application 없이 실행).
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        // 2026-11-30: WPF_TEST_QUERY_PATH·WPF_TEST_RESULT_PATH를 주면 그 경로로 실제 호출·모의 서버·판정을 모두 돌린다(폐쇄망 경로 가정 검증).
        string? testQueryPath = Environment.GetEnvironmentVariable("WPF_TEST_QUERY_PATH"), testResultPath = Environment.GetEnvironmentVariable("WPF_TEST_RESULT_PATH");
        if (!string.IsNullOrWhiteSpace(testQueryPath) || !string.IsNullOrWhiteSpace(testResultPath))
        {
            PopupApiService.ConfigurePaths(testQueryPath, testResultPath);
            Console.WriteLine($"PATHS: query={PopupApiService.QueryPath} result={PopupApiService.ResultPath}");
        }
        CheckLaunchArguments();
        CheckRecordMasking();
        CheckLoginFailureText();
        CheckConnectionKey();
        CheckLoginRequestKey();
        CheckHttpCategory54();
        CheckInMemoryDemoLayout();
        CheckDemoOptions54();
        CheckApiTargetSwitch();
        CheckDemoMediaUrl();
        using MockServer server = new();
        CheckApiDemoFlow(server);
        CheckErrorResultsAndRaw51(server);
        CheckFaultInjection51(server);
        CheckFaultHiddenWithoutReferenceServer(server);
        string? referenceUrl = Environment.GetEnvironmentVariable("WPF_REFERENCE_BASE_URL");
        if (!string.IsNullOrWhiteSpace(referenceUrl)) CheckReferenceServer51(referenceUrl.Trim().TrimEnd('/'));
        else Console.WriteLine("SKIP: reference server checks (set WPF_REFERENCE_BASE_URL to run against wpf-api-reference)");
        CheckDemoLoginFlow(server);
        CheckLoginTokenSources(server);
        CheckDemoHeaderTokenLogin(server);
        CheckDemoSsoProcessMode(server);
        // 경로를 바꿔 돌렸으면 끝까지 그 경로였는지 확인한다(중간에 설정 읽기 등으로 기본값으로 덮이면 검증이 무의미해진다).
        if (!string.IsNullOrWhiteSpace(testQueryPath))
            Check(PopupApiService.QueryPath == testQueryPath.Trim().TrimEnd('/'), "[paths] the test path stayed in effect for the whole run: " + PopupApiService.QueryPath);
        CheckAppScrollBars61_23();
        Console.WriteLine($"PASS: {_checks} API demo checks (design 51, TODO54)");
    }

    /*
     * TODO61-23 후속(2026-12-04): App.xaml이 공통 스크롤바 사전을 합쳐 Demo 등 앱의 모든 창 스크롤바가 팝업과 같은 모양이다.
     * 다른 검사는 Application 없이 돌므로 맨 끝에서 App 리소스를 올리고 Demo 창 안 모든 ScrollBar를 확인한다.
     */
    private static void CheckAppScrollBars61_23()
    {
        var app = new App(); app.InitializeComponent();
        foreach (Window window in new Window[] { new DemoWindow(), new DemoOptionsWindow(DemoPopupDataService.CreatePopups().First(p => p.PopupId == "DEMO-QUIZ-001")) })
        {
            window.Show(); window.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            var bars = new List<System.Windows.Controls.Primitives.ScrollBar>();
            void Walk(DependencyObject node)
            {
                if (node is System.Windows.Controls.Primitives.ScrollBar bar) bars.Add(bar);
                for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(node); i++) Walk(System.Windows.Media.VisualTreeHelper.GetChild(node, i));
            }
            Walk(window);
            var vertical = app.Resources["PopupVerticalScrollBarTemplate"]; var horizontal = app.Resources["PopupHorizontalScrollBarTemplate"];
            Check(bars.Count > 0 && bars.All(b => b.Template == (b.Orientation == Orientation.Vertical ? vertical : horizontal)
                                                  && (b.Orientation == Orientation.Vertical ? b.Width : b.Height) == 15),
                $"[61-23 app] {window.GetType().Name}: all {bars.Count} scroll bars use the common popup scroll bar (15, no arrows)");
            window.Close();
        }
    }

    private static void CheckLaunchArguments()
    {
        LaunchArguments Parse(params string[] args) => LaunchArguments.Parse(args);
        Check(Parse() == new LaunchArguments(false, false, false), "[51-1] no arguments");
        Check(Parse("--demo") == new LaunchArguments(true, false, false), "[51-1] --demo keeps in-memory demo");
        Check(Parse("-Demo", "-Api") == new LaunchArguments(true, true, false), "[51-1] -Demo -Api");
        Check(Parse("-API", "--DEMO") == new LaunchArguments(true, true, false), "[51-1] order and case are ignored");
        Check(Parse("-Api") == new LaunchArguments(false, true, false), "[51-1] -Api alone is parsed but not demo");
        Check(Parse("--restarted", "-demo", "C:\\path\\api", "api") == new LaunchArguments(true, false, false),
            "[51-1] unknown arguments and non-dash values are ignored");
        // 2026-11-30 모드 전환 버튼: 모드 인자·--restarted를 바꾸고 나머지 인자는 유지한다.
        string Join(string[] args) => string.Join(" ", args);
        string[] Flip(string[] args, bool toApi) => (string[])typeof(DemoWindow).GetMethod("ModeSwitchArguments", Flags)!.Invoke(null, new object[] { args, toApi })!;
        Check(Join(Flip(new[] { "--demo", "--tray" }, true)) == "--tray -Demo -Api --restarted"
              && Join(Flip(new[] { "-Demo", "-API", "--restarted" }, false)) == "--demo --restarted",
            "[mode switch] arguments flip the demo mode and keep other arguments");
        Check(Parse("-show-main").ShowMain && Parse("--show-main").ShowMain, "[51-1] show-main accepts single and double dash");
        // 51-11: 설정(DemoMode·DemoType)만으로 API Demo. 인자가 우선, 설정 충돌·모르는 값은 예외.
        (bool, bool) Resolve(bool demoMode, string? type, params string[] args) => Parse(args).ResolveDemo(demoMode, type);
        bool Throws(Action action) { try { action(); return false; } catch (InvalidOperationException) { return true; } }
        Check(Resolve(true, "Api") == (true, true) && Resolve(true, "api") == (true, true), "[51-11] DemoMode=true + DemoType=Api enters API Demo without arguments");
        Check(Resolve(true, "InMemory") == (true, false) && Resolve(true, null) == (true, false) && Resolve(true, "  ") == (true, false),
            "[51-11] DemoType InMemory/blank keeps in-memory demo");
        Check(Resolve(false, null) == (false, false) && Resolve(false, "InMemory") == (false, false), "[51-11] DemoMode=false stays normal run");
        Check(Resolve(false, null, "-Demo", "-Api") == (true, true) && Resolve(false, null, "-Demo") == (true, false),
            "[51-11] legacy -Demo / -Demo -Api unchanged");
        Check(Resolve(true, "Api", "-Demo") == (true, false), "[51-11] -Demo argument wins over DemoType=Api");
        Check(Resolve(true, null, "-Api") == (true, true) && Resolve(false, null, "-Api") == (false, false),
            "[51-11] DemoMode=true + -Api is API Demo, -Api alone is ignored");
        Check(Throws(() => Resolve(false, "Api")) && Throws(() => Resolve(false, "Api", "-Api")), "[51-11] DemoMode=false + DemoType=Api is a configuration error");
        Check(!Throws(() => Resolve(false, "Api", "-Demo")), "[51-11] -Demo argument overrides conflicting settings");
        Check(Throws(() => Resolve(true, "Hybrid")), "[51-11] unknown DemoType is a configuration error");
    }

    /// <summary>일반 모드 로그인 본문은 폐쇄망 /p/api/auth/sso/login 요청 DTO와 같은 lgonId 키로 보낸다(C# 속성 이름 LogonId와 무관).</summary>
    private static void CheckLoginRequestKey()
    {
        string body = JsonSerializer.Serialize(new WpfLoginRequestDto { LogonId = "E1001", ClassCode = "A1" },
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        Check(body == "{\"lgonId\":\"E1001\",\"classCode\":\"A1\",\"linkYn\":\"N\"}", "[login] typed login body uses lgonId: " + body);
    }

    private static void CheckRecordMasking()
    {
        const string responseBody = "{ \"tokenType\" : \"Bearer\",\n  \"accessToken\":\"tok-SECRET\", \"extra\": null }";
        HttpExchangeRecord record = new(DateTimeOffset.Now, "POST", "http://h/p/api/wpf/auth/login",
            new[] { new KeyValuePair<string, string>("Authorization", "Bearer secret-token-123") },
            "{\"lgonId\":\"E1\"}", 200, "OK", responseBody, 5, null,
            new[] { new KeyValuePair<string, string>("x-custom-authorization", "hdr-SECRET-9") });
        var (request, response) = record.ToDetailView(revealSecrets: false, HttpViewFormat.Http);
        Check(request.Body.StartsWith("POST /p/api/wpf/auth/login HTTP/1.1\nHost: h\nAuthorization: Bearer ******** (토큰 16자, 마스킹)\n")
              && request.Body.EndsWith("\n\n{\"lgonId\":\"E1\"}") && !request.Body.Contains("secret-token-123"),
            "[51 HTTP] request is shown as an HTTP message (request line, Host, masked Authorization, blank line, raw body): " + request.Body);
        Check(response.Body.StartsWith("HTTP/1.1 200 OK\nx-custom-authorization: ******** (토큰 12자, 마스킹)\n\n{ \"tokenType\" : \"Bearer\",\n  \"accessToken\":\"")
              && response.Body.EndsWith("\", \"extra\": null }") && !response.Body.Contains("tok-SECRET") && !response.Body.Contains("hdr-SECRET-9")
              && response.Metadata.Contains("원문과 다름"),
            "[51 T29·T30] HTTP view: status line, masked token header, raw body with only the token value masked in place (spacing, key order, null kept): " + response.Body);
        var (revealedRequest, revealedResponse) = record.ToDetailView(revealSecrets: true, HttpViewFormat.Http);
        Check(revealedRequest.Body.Contains("Bearer secret-token-123") && revealedResponse.Body.EndsWith("\n\n" + responseBody) && revealedResponse.Body.Contains("hdr-SECRET-9")
              && !revealedResponse.Metadata.Contains("원문과 다름"),
            "[51-3] reveal shows the exact raw body and plain header values on screen");
        var (jsonRequest, jsonResponse) = record.ToDetailView(revealSecrets: false, HttpViewFormat.Json);
        Check(jsonResponse.Body == "{\n  \"tokenType\": \"Bearer\",\n  \"accessToken\": \"******** (10자, 마스킹)\",\n  \"extra\": null\n}"
              && jsonRequest.Body == "{\n  \"lgonId\": \"E1\"\n}" && jsonResponse.Metadata.Contains("JSON 보기") && jsonResponse.Metadata.Contains("마스킹 1곳"),
            "[51 JSON] JSON view indents the body, masks the token and says it is a formatted view: " + jsonResponse.Body);
        Check(response.Metadata.StartsWith("HTTP 200 OK · 5 ms") && request.Metadata.StartsWith("POST http://h/p/api/wpf/auth/login"),
            "[51 T29] metadata holds method/URL and HTTP status separately from the body");
        // 본문 없음 · 빈 본문 · 응답 없음 · HTML 본문을 구분한다.
        HttpExchangeRecord NoBody(string? requestBody, int? status, string? body, string? error)
            => new(DateTimeOffset.Now, "POST", "http://h" + PopupApiService.QueryPath, Array.Empty<KeyValuePair<string, string>>(), requestBody, status, status == null ? null : "OK", body, 1, error);
        var (noContent, emptyResponse) = NoBody(null, 200, "", null).ToDetailView(false, HttpViewFormat.Http);
        var (_, noResponse) = NoBody("{}", null, null, "시간 초과 또는 취소").ToDetailView(false, HttpViewFormat.Http);
        var (_, html) = NoBody("{}", 200, "<html><body>err</body></html>", null).ToDetailView(false, HttpViewFormat.Http);
        var (_, htmlJson) = NoBody("{}", 200, "<html><body>err</body></html>", null).ToDetailView(false, HttpViewFormat.Json);
        Check(noContent.Metadata.Contains("본문 없음(전송하지 않음)") && noContent.Body.EndsWith("\n\n") && emptyResponse.Metadata.Contains("비어 있음(0자)") && emptyResponse.Metadata.Contains("EMPTY")
              && emptyResponse.Body == "HTTP/1.1 200 OK\n\n"
              && noResponse.Metadata.StartsWith("응답 없음 — 시간 초과") && noResponse.Body == "(응답 없음 — 시간 초과 또는 취소)"
              && html.Body.EndsWith("\n\n<html><body>err</body></html>") && html.Metadata.Contains("INVALID_JSON")
              && htmlJson.Body == "<html><body>err</body></html>" && htmlJson.Metadata.Contains("JSON 아님"),
            "[51 T29] no request body, empty response, no response and HTML body are told apart; HTML stays as-is in both views");
        // 결과 저장 업무 판정(HTTP 200 ≠ 저장 성공)
        (bool, string) Outcome(string body, int status = 200)
            => new HttpExchangeRecord(DateTimeOffset.Now, "POST", "http://h" + PopupApiService.ResultPath, Array.Empty<KeyValuePair<string, string>>(),
                "{\"resultId\":\"R1\",\"resultType\":\"CLOSED\"}", status, "OK", body, 1, null).ReadResultOutcome();
        Check(Outcome("{\"resultId\":\"R1\",\"status\":\"ACCEPTED\",\"nextStatus\":\"EMPTY\"}") == (true, "ACCEPTED · nextStatus EMPTY")
              && Outcome("{\"resultId\":\"R1\",\"status\":\"DUPLICATE\"}").Item1
              && Outcome("{\"resultId\":\"R1\",\"status\":\"ACCEPTED\",\"code\":\"R2001\"}") == (true, "ACCEPTED · code R2001"),
            "[51 T13·T14·T25] ACCEPTED/DUPLICATE (with or without code/nextStatus) are saved");
        Check(Outcome("{\"resultId\":\"R1\",\"status\":\"REJECTED\",\"code\":\"R4001\",\"message\":\"m\"}") == (false, "REJECTED · code R4001 · m")
              && Outcome("{\"resultId\":\"R1\",\"status\":\"REJECTED\"}") == (false, "REJECTED")
              && Outcome("{\"resultId\":\"R1\",\"status\":\"RETRYABLE_ERROR\"}") == (false, "RETRYABLE_ERROR")
              && Outcome("{\"resultId\":\"R1\",\"status\":\"INTERNAL_ERROR\",\"code\":\"R5000\"}") == (false, "INTERNAL_ERROR · code R5000"),
            "[51 T15~T17] REJECTED/RETRYABLE_ERROR/INTERNAL_ERROR are not shown as saved, code is optional");
        Check(Outcome("{\"resultId\":\"R1\",\"status\":200}").Item2.Contains("문자열 아님") && Outcome("{\"resultId\":\"R1\"}").Item2.Contains("status 없음")
              && Outcome("{\"status\":\"ACCEPTED\"}").Item2.Contains("resultId 없음") && Outcome("{\"resultId\":\"R2\",\"status\":\"ACCEPTED\"}").Item2.Contains("불일치")
              && Outcome("{\"resultId\":\"R1\",\"status\":\"OK\"}").Item2.Contains("지원하지 않는") && Outcome("").Item2.Contains("빈 본문")
              && Outcome("{bad").Item2.Contains("JSON 아님") && Outcome("{}", 500).Item2.Contains("HTTP 500"),
            "[51 T21~T23] numeric 200 status, missing status, missing/mismatched resultId, unknown status, empty/broken body are invalid responses, not saves");
        Check(record.Summary("http://h") == "POST /p/api/wpf/auth/login → 200 OK (5 ms)", "[51-3] summary uses path after base URL");
        Check(HttpExchangeRecord.BodyKind("", 200) == "EMPTY" && HttpExchangeRecord.BodyKind("{x", 200) == "INVALID_JSON"
              && HttpExchangeRecord.BodyKind("{}", 200) == "JSON" && HttpExchangeRecord.BodyKind(null, null) == "NO_RESPONSE",
            "[51-3] response body kind");
    }

    private static void CheckHttpCategory54()
    {
        string Category(string url, string? login = null) => (string)typeof(DemoWindow).GetMethod("HttpCategory", Flags)!.Invoke(null, new object?[] { url, login })!;
        Check(Category("http://h" + PopupApiService.QueryPath) == "[조회]" && Category("http://h" + PopupApiService.ResultPath) == "[결과]"
              && Category("http://h/p/api/wpf/auth/login") == "[로그인]" && Category("http://h/p/api/auth/sso/login") == "[로그인]" && Category("http://h/p/other") == "[HTTP]",
            "[54-7] request kind is derived from the path");
        // 2026-12-01: '/auth/'가 없는 변경 로그인 경로도 현재 연결의 LoginPath로 [로그인] 구분.
        Check(Category("http://h/ctx/p/api/closed/login", "/p/api/closed/login") == "[로그인]" && Category("http://h/ctx/p/api/closed/login", "p/api/closed/login/") == "[로그인]"
              && Category("http://h/ctx/p/api/closed/login") == "[HTTP]" && Category("http://h/p/api/wpf/auth/login", "/p/api/closed/login") == "[로그인]"
              && Category("http://h/p/other", "/p/api/closed/login") == "[HTTP]",
            "[login-path] configured login path drives the [로그인] category");

        // 2026-11-30 경로 설정화: appsettings QueryPath·ResultPath가 실제 호출과 Demo 판정에 같이 적용된다.
        string savedQuery = PopupApiService.QueryPath, savedResult = PopupApiService.ResultPath;
        PopupApiService.ConfigurePaths("p/api/closed/popup/next/", "/p/api/closed/popup/result");
        Check(PopupApiService.QueryPath == "/p/api/closed/popup/next" && PopupApiService.ResultPath == "/p/api/closed/popup/result"
              && Category("http://h/ctx/p/api/closed/popup/next") == "[조회]" && Category("http://h/ctx/p/api/closed/popup/result") == "[결과]"
              && Category("http://h" + PopupApiService.DefaultQueryPath) == "[HTTP]",
            "[paths] configured query/result paths drive the demo log category");
        PopupApiService.ConfigurePaths(null, "  ");
        Check(PopupApiService.QueryPath == PopupApiService.DefaultQueryPath && PopupApiService.ResultPath == PopupApiService.DefaultResultPath,
            "[paths] empty settings fall back to the default paths");
        PopupApiService.ConfigurePaths(savedQuery, savedResult);
    }

    private static void CheckConnectionKey()
    {
        string Key(string url, string mode, string identity)
            => (string)typeof(DemoWindow).GetMethod("ComputeConnectionKey", Flags)!.Invoke(null, new object[] { url, mode, identity })!;
        string baseKey = Key("http://h/p", "LOGIN", "body");
        Check(baseKey == Key("HTTP://H/p/", "LOGIN", "body"), "[51-7] trailing slash and host case do not split the queue");
        Check(baseKey != Key("http://h2/p", "LOGIN", "body"), "[51-7] other base URL uses another queue");
        Check(baseKey != Key("http://h/p", "SSO", "body"), "[51-7] other auth mode uses another queue");
        Check(baseKey != Key("http://h/p", "LOGIN", "other"), "[51-7] other account uses another queue");
    }

    private static void CheckInMemoryDemoLayout()
    {
        DemoWindow window = new();
        Check(((FrameworkElement)window.FindName("ApiPanel")).Visibility == Visibility.Collapsed
              && ((FrameworkElement)window.FindName("InMemoryPanel")).Visibility == Visibility.Visible,
            "[51-8] in-memory demo keeps its panel and hides the API panel");
        Check(((FrameworkElement)window.FindName("InMemoryActionBar")).Visibility == Visibility.Visible
              && ((FrameworkElement)window.FindName("ApiActionBar")).Visibility == Visibility.Collapsed
              && ((TextBlock)window.FindName("ModeBadgeText")).Text == "로컬 샘플",
            "[54-2] in-memory demo shows its fixed action bar and the local mode badge");
        Check(((TextBlock)window.FindName("RunStateText")).Text == "대기" && ((Button)window.FindName("LocalRunButton")).IsEnabled,
            "[54-8] local demo starts idle with the run button enabled");
        window.Close();
    }

    /* POL-14-02 : Demo 모드 — API Demo "로컬 서버 사용" 체크박스: 체크 = DemoApiTargets.Local, 해제 = Dev 값으로 입력칸을 채운다. */
    /* POL-14-02 : Demo 모드 — Demo 샘플 IMAGE·VIDEO 미디어 주소: appsettings DemoMedia URL 우선, 빈 값이면 로컬, 로컬도 없으면 예외 없이 경로 반환. */
    private static void CheckDemoMediaUrl()
    {
        MethodInfo load = typeof(MainWindow).GetMethod("LoadPopupClientSettings", Flags)!;
        PopupClientSettings loaded = (PopupClientSettings)load.Invoke(null, null)!;
        Check(loaded.DemoImageUrl == string.Empty
              && loaded.DemoVideoUrl == "http://localhost:8080/zero-rule-server/p/api/popups/video/demo-video.mp4",
            "[media] appsettings PopupApi.DemoMedia is read (ImageUrl empty, VideoUrl local server video path)");
        Check(new PopupClientSettings().DemoImageUrl == string.Empty && new PopupClientSettings().DemoVideoUrl == string.Empty,
            "[media] DemoMedia URLs default to empty");

        string originalImage = DemoMediaPathService.ImageUrl, originalVideo = DemoMediaPathService.VideoUrl;
        try
        {
            const string imageUrl = "https://media.example/demo/image.jpg", videoUrl = "https://media.example/demo/video.mp4";
            DemoMediaPathService.ImageUrl = "  " + imageUrl + " ";
            DemoMediaPathService.VideoUrl = videoUrl;
            List<PopupResponseDto> popups = DemoPopupDataService.CreatePopups();
            static string Field(PopupResponseDto p, string name)
                => p.Content.ValueKind == JsonValueKind.Object && p.Content.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
            static bool HasVideo(PopupResponseDto p)
                => p.PopupType == "VIDEO" || (p.Content.ValueKind == JsonValueKind.Object && p.Content.TryGetProperty("videoEnabled", out JsonElement v) && v.ValueKind == JsonValueKind.True);
            Check(popups.Where(p => p.PopupType == "IMAGE").All(p => Field(p, "imageUrl") == imageUrl)
                  && popups.Any(p => p.PopupType == "IMAGE"),
                "[media] configured ImageUrl (trimmed) is used for every demo IMAGE popup");
            Check(popups.Where(HasVideo).All(p => Field(p, "videoUrl") == videoUrl)
                  && popups.Any(p => p.PopupType == "VIDEO"),
                "[media] configured VideoUrl is used for every demo VIDEO and video+quiz popup");

            DemoMediaPathService.ImageUrl = string.Empty;
            DemoMediaPathService.VideoUrl = "   ";
            string image = DemoMediaPathService.GetImageSource(), video = DemoMediaPathService.GetVideoSource();
            Check(Path.IsPathRooted(image) && image.EndsWith(DemoMediaPathService.ImageFileName)
                  && Path.IsPathRooted(video) && video.EndsWith(DemoMediaPathService.VideoFileName),
                "[media] empty URL falls back to a local demo media path without throwing (EXE Media, embedded or missing)");
        }
        finally
        {
            DemoMediaPathService.ImageUrl = originalImage;
            DemoMediaPathService.VideoUrl = originalVideo;
        }
    }

    private static void CheckApiTargetSwitch()
    {
        MethodInfo load = typeof(MainWindow).GetMethod("LoadPopupClientSettings", Flags)!;
        PopupClientSettings loaded = (PopupClientSettings)load.Invoke(null, null)!;
        Check(loaded.DemoLocalBaseUrl == "http://localhost:8080/zero-rule-server" && loaded.DemoLocalLoginPath == "/p/api/wpf/auth/login"
              && loaded.DemoDevBaseUrl == string.Empty && loaded.DemoDevLoginPath == "/p/api/auth/sso/login",
            "[target] appsettings DemoApiTargets are read (Local localhost·/p/api/wpf/auth/login, Dev empty·/p/api/auth/sso/login)");
        Check(loaded.CrashLogEnabled && loaded.DisplayDiagnosticsEnabled, "[logging] appsettings Logging flags are read (both true)");
        Check(new PopupClientSettings().CrashLogEnabled && new PopupClientSettings().DisplayDiagnosticsEnabled, "[logging] Logging flags default to true");

        const string devUrl = "http://dev-host:8080/zero-rule-server";
        PopupClientSettings settings = new()
        {
            DemoMode = true, DemoApi = true, BaseUrl = "http://localhost:8080/zero-rule-server/", AuthMode = "SsoPrototype",
            AuthLoginPath = "/custom/login", DemoDevBaseUrl = devUrl
        };
        DemoWindow window = new(settings);
        CheckBox local = (CheckBox)window.FindName("ApiLocalTargetCheck");
        TextBox baseUrl = (TextBox)window.FindName("ApiBaseUrlText");
        TextBox loginPath = (TextBox)window.FindName("ApiLoginPathText");
        TextBlock error = (TextBlock)window.FindName("ApiTargetHintText");
        Check(local.IsChecked == true && baseUrl.Text == "http://localhost:8080/zero-rule-server/" && loginPath.Text == "/custom/login",
            "[target] start keeps the appsettings BaseUrl·LoginPath and marks the box when BaseUrl is the local target");
        local.IsChecked = false;
        Check(baseUrl.Text == devUrl && loginPath.Text == "/p/api/auth/sso/login" && error.Visibility != Visibility.Visible
              && Logs(window).Any(l => l.Contains("[연결] 개발 서버 주소로")),
            "[target] unchecking switches Base URL and login path to the dev target together");
        local.IsChecked = true;
        Check(baseUrl.Text == "http://localhost:8080/zero-rule-server" && loginPath.Text == "/p/api/wpf/auth/login",
            "[target] checking switches back to the local target");
        window.Close();

        PopupClientSettings noDev = new() { DemoMode = true, DemoApi = true, BaseUrl = devUrl, AuthMode = "None" };
        window = new DemoWindow(noDev);
        local = (CheckBox)window.FindName("ApiLocalTargetCheck");
        baseUrl = (TextBox)window.FindName("ApiBaseUrlText");
        error = (TextBlock)window.FindName("ApiTargetHintText");
        Check(local.IsChecked == false && baseUrl.Text == devUrl, "[target] a non-local start address leaves the box unchecked without changing the input");
        local.IsChecked = true;
        local.IsChecked = false;
        Check(baseUrl.Text.Length == 0 && error.Visibility == Visibility.Visible && error.Text.Contains("개발 서버 주소가 설정에 없습니다")
              && ((Expander)window.FindName("ApiConnectionExpander")).IsExpanded,
            "[target] an empty dev target clears Base URL and asks for direct input right under the Base URL box");
        baseUrl.Text = devUrl;
        Check(error.Visibility != Visibility.Visible, "[target] typing an address hides the empty-target hint");
        window.Close();
    }

    /* POL-14-02 : Demo 모드 — 상세옵션 창: 그룹 탭, 조건부 표시, 즉시 검증, 변경 표시, 탭별 복원, 복사본 편집. */
    private static void CheckDemoOptions54()
    {
        PopupResponseDto Sample(string id) => DemoPopupDataService.CreatePopups().Single(p => p.PopupId == id);
        string[] Tabs(DemoOptionsWindow editor) => ((TabControl)typeof(DemoOptionsWindow).GetField("_tabs", Flags)!.GetValue(editor)!)
            .Items.Cast<TabItem>().Select(t => (string)t.Header).ToArray();
        Check(Tabs(new DemoOptionsWindow(Sample("DEMO-TEXT-001"))).SequenceEqual(new[] { "창·배치", "헤더·푸터", "콘텐츠", "완료·동작", "고급" }),
            "[54-3] TEXT options are grouped into tabs");
        Check(Tabs(new DemoOptionsWindow(Sample("DEMO-QUIZ-001"))).SequenceEqual(new[] { "창·배치", "헤더·푸터", "콘텐츠", "완료·동작", "문항·선택지", "고급" }),
            "[54-3] QUIZ adds the question tab");
        // 실화면 점검(2026-11-10): 입력칸 이름 = 라벨, Tab은 탭 내용 → 하단 버튼, 비활성 칸은 배경으로 구분
        {
            var named = new DemoOptionsWindow(Sample("DEMO-TEXT-001"));
            var namedDraft = (System.Text.Json.Nodes.JsonObject)typeof(DemoOptionsWindow).GetField("_draft", Flags)!.GetValue(named)!;
            var namedInputs = (System.Collections.IDictionary)typeof(DemoOptionsWindow).GetField("_inputs", Flags)!.GetValue(named)!;
            var widthBox = (TextBox)namedInputs[(namedDraft, "width")]!;
            var ratioBox = (TextBox)namedInputs[(namedDraft, "widthRatio")]!;
            Check(System.Windows.Automation.AutomationProperties.GetName(widthBox).StartsWith("고정 창 너비"), "[54-10] option inputs are named by their labels");
            Check(!widthBox.IsEnabled && widthBox.Background != ratioBox.Background, "[54-10] a disabled empty input looks different from an enabled one");
            var namedTabs = (TabControl)typeof(DemoOptionsWindow).GetField("_tabs", Flags)!.GetValue(named)!;
            Check(System.Windows.Input.KeyboardNavigation.GetTabIndex(namedTabs) < System.Windows.Input.KeyboardNavigation.GetTabIndex((DependencyObject)namedTabs.Parent is DockPanel dock ? dock.Children[1] : namedTabs),
                "[54-10] Tab order visits the tab content before the footer buttons");
        }
        // 실화면 점검(2026-11-10): 값이 없는(null) 문자열 칸(선택형 문항의 주관식 정답)을 비워 둔 상태를 '변경'으로 세지 않는다.
        foreach (string id in new[] { "DEMO-QUIZ-001", "DEMO-VIDEO-QUIZ" })
        {
            var fresh = new DemoOptionsWindow(Sample(id), Sample(id));
            var summary = (TextBlock)typeof(DemoOptionsWindow).GetField("_changeSummary", Flags)!.GetValue(fresh)!;
            Check(summary.Text == "모든 항목이 샘플 기본값과 같습니다.", $"[54-5] an untouched {id} shows no changed fields: {summary.Text}");
            var unchanged = (PopupResponseDto)typeof(DemoOptionsWindow).GetMethod("ReadResult", Flags)!.Invoke(fresh, null)!;
            Check(unchanged.Questions.All(q => q.CorrectAnswer == Sample(id).Questions.Single(o => o.QuestionId == q.QuestionId).CorrectAnswer),
                $"[54-5] applying an untouched {id} keeps empty answers as null");
        }

        PopupResponseDto sample = Sample("DEMO-TEXT-001");
        var editor = new DemoOptionsWindow(sample, Sample("DEMO-TEXT-001"));
        var draft = (System.Text.Json.Nodes.JsonObject)typeof(DemoOptionsWindow).GetField("_draft", Flags)!.GetValue(editor)!;
        var inputs = (System.Collections.IDictionary)typeof(DemoOptionsWindow).GetField("_inputs", Flags)!.GetValue(editor)!;
        Control Input(string key) => (Control)inputs[(draft, key)]!;
        StackPanel Row(string key) => (StackPanel)Input(key).Parent;
        TextBlock Note(string key) => (TextBlock)Row(key).Children[^1];
        TextBlock Changed(string key) => (TextBlock)((DockPanel)Row(key).Children[0]).Children[0];
        PopupResponseDto Read() => (PopupResponseDto)typeof(DemoOptionsWindow).GetMethod("ReadResult", Flags)!.Invoke(editor, null)!;
        bool ReadFails()
        {
            try { Read(); return false; }
            catch (TargetInvocationException exception) when (exception.InnerException is ArgumentException) { return true; }
        }

        // 같은 탭 상위 옵션 → 하위 숨김, 창 크기 방식 → 비활성 + 사유
        Check(Row("hideDays").Visibility == Visibility.Collapsed, "[54-4] hide days is hidden while do-not-show-again is off");
        Check(!Row("width").IsEnabled && Note("width").Visibility == Visibility.Visible && Note("width").Text.Contains("FIXED"),
            "[54-4] fixed width is disabled with a reason under RATIO");
        ((ComboBox)Input("sizeMode")).SelectedItem = "FIXED";
        Check(Row("width").IsEnabled && !Row("widthRatio").IsEnabled && Note("width").Visibility == Visibility.Collapsed,
            "[54-4] switching to FIXED enables width and disables the ratio");
        ((CheckBox)Input("showDoNotShowAgain")).IsChecked = true;
        Check(Row("hideDays").Visibility == Visibility.Visible, "[54-4] hide days appears right under do-not-show-again");

        // 즉시 검증·변경 표시
        ((TextBox)Input("hideDays")).Text = "0";
        Check(Note("hideDays").Visibility == Visibility.Visible && Note("hideDays").Text.Contains("1~3650") && ReadFails(),
            "[54-5] invalid hide days is reported while typing and blocks apply");
        ((TextBox)Input("hideDays")).Text = "9";
        Check(Note("hideDays").Visibility == Visibility.Collapsed && Changed("hideDays").Visibility == Visibility.Visible
              && Changed("sizeMode").Visibility == Visibility.Visible && Changed("title").Visibility == Visibility.Collapsed,
            "[54-5] valid input clears the error and changed fields are marked");

        // 숨긴 입력은 적용하지 않지만 값은 보존
        ((CheckBox)Input("showDoNotShowAgain")).IsChecked = false;
        PopupResponseDto hidden = Read();
        Check(hidden.HideDays == sample.HideDays && !hidden.ShowDoNotShowAgain && hidden.SizeMode == "FIXED",
            "[54-4] a hidden child input is not applied");
        ((CheckBox)Input("showDoNotShowAgain")).IsChecked = true;
        Check(((TextBox)Input("hideDays")).Text == "9", "[54-4] hiding keeps the typed child value");

        // 다른 탭 설정 → 비활성 + 사유, 같은 탭 하위 → 숨김
        ((CheckBox)Input("showFooter")).IsChecked = false;
        Check(!Row("showLater").IsEnabled && Note("showLater").Text.Contains("푸터 표시") && Row("footerAction").Visibility == Visibility.Collapsed,
            "[54-4] footer off disables cross-tab footer actions with a reason and hides same-tab footer inputs");
        ((CheckBox)Input("showFooter")).IsChecked = true;

        // 탭별 기본값 복원: 완료·동작만 되돌리고 창·배치 변경은 유지
        var tabs = (TabControl)typeof(DemoOptionsWindow).GetField("_tabs", Flags)!.GetValue(editor)!;
        TabItem completion = tabs.Items.Cast<TabItem>().Single(t => (string)t.Header == "완료·동작");
        typeof(DemoOptionsWindow).GetMethod("ResetTab", Flags)!.Invoke(editor, new object[] { completion });
        Check(((CheckBox)Input("showDoNotShowAgain")).IsChecked == sample.ShowDoNotShowAgain
              && ((TextBox)Input("hideDays")).Text == (sample.HideDays?.ToString() ?? "")
              && Changed("showDoNotShowAgain").Visibility == Visibility.Collapsed
              && (string)((ComboBox)Input("sizeMode")).SelectedItem == "FIXED",
            "[54-5] tab reset restores only that tab's fields");

        // 복사본 편집: 원본 DTO는 그대로
        Check(sample.SizeMode == "RATIO" && !sample.ShowDoNotShowAgain, "[54-5] editing never touches the original sample");
        editor.Close();
    }

    private static string Describe(string? body) => (string)typeof(WpfLoginClient).GetMethod("DescribeFailure", Flags)!.Invoke(null, new object?[] { body })!;

    private static void CheckLoginFailureText()
    {
        string business = Describe("{\"msgId\":\"FW00000009\",\"msgCn\":\"불일치\"}");
        Check(business.Contains("FW00000009") && business.Contains("계정 권한"), "[R-08] business failure with HTTP 200 shows the server message");
        Check(Describe("").Contains("빈 응답"), "[R-08] empty login response is identified");
        Check(Describe("{\"a\":1}").Contains("형식 불일치"), "[R-08] unexpected login response shape is identified");
        Check(Describe("<html>").Contains("JSON이 아닌"), "[R-08] non-JSON login response is identified");
    }

    /* 일반 실행 로그인: 폐쇄망 SSO 로그인처럼 토큰이 응답 헤더로 와도, 프로토타입처럼 본문으로 와도 동작해야 한다. */
    private static void CheckLoginTokenSources(MockServer server)
    {
        WpfLoginResponseDto Login(string mode, string path = "/p/api/auth/sso/login")
        {
            server.SsoLoginMode = mode;
            return Task.Run(() => new WpfLoginClient(server.BaseUrl, path).LoginAsync(new SsoUserInfo("E1001", "A1"))).GetAwaiter().GetResult();
        }
        WpfLoginResponseDto header = Login("HEADER");
        Check(header.AccessToken == server.ValidToken && header.TokenType == "Bearer" && header.ExpiresAt == default, "[login-token] token is read from the response header with a profile body");
        Check(server.SsoLoginBodies[^1].Contains("\"lgonId\":\"E1001\"") && server.SsoLoginBodies[^1].Contains("\"classCode\":\"A1\"") && server.SsoLoginBodies[^1].Contains("\"linkYn\":\"N\""), "[login-token] sso login receives lgonId, classCode and linkYn");
        Check(Login("BOTH").AccessToken == server.ValidToken, "[login-token] header token wins over the body token");
        Check(Login("BEARER").AccessToken == server.ValidToken, "[login-token] a Bearer prefix in the header is not doubled");
        WpfLoginResponseDto body = Login("BODY");
        Check(body.AccessToken == server.ValidToken && body.ExpiresAt != default, "[login-token] body accessToken still works without the header");
        foreach (string mode in new[] { "NONE", "EMPTY", "INVALID" })
        {
            try { Login(mode); Check(false, $"[login-token] {mode} must fail"); }
            catch (WpfLoginFailedException failed) { Check(failed.Message.Contains("토큰이 없습니다"), $"[login-token] {mode} reports a missing token"); }
        }
        // 일반 실행 경로: SSO 1회 → 로그인 → 헤더 토큰, 401은 SSO 없이 재로그인
        server.SsoLoginMode = "HEADER";
        int ssoBefore = server.SsoGetCount;
        SsoAuthHeaderProvider provider = new(new SsoClient(server.BaseUrl + "/sso"), new WpfLoginClient(server.BaseUrl, "/p/api/auth/sso/login"));
        string? first = Task.Run(() => provider.GetAuthorizationHeaderAsync()).GetAwaiter().GetResult();
        Check(first == "Bearer " + server.ValidToken && server.SsoGetCount == ssoBefore + 1, "[login-token] SSO provider sends the header token as Bearer");
        Task.Run(() => provider.OnUnauthorizedAsync(first)).GetAwaiter().GetResult();
        string? renewed = Task.Run(() => provider.GetAuthorizationHeaderAsync()).GetAwaiter().GetResult();
        Check(renewed != first && renewed == "Bearer " + server.ValidToken && server.SsoGetCount == ssoBefore + 1, "[login-token] 401 logs in again with the header token and no second SSO call");
    }

    /* API Demo 로그인 방식도 같은 클라이언트라 폐쇄망 SSO 로그인 경로와 헤더 토큰으로 조회까지 이어진다. */
    private static void CheckDemoHeaderTokenLogin(MockServer server)
    {
        server.SsoLoginMode = "HEADER";
        server.PopupMode = "NULL";
        DemoWindow window = new(new PopupClientSettings { DemoMode = true, DemoApi = true, BaseUrl = server.BaseUrl, AuthMode = "None", AuthLoginPath = "/p/api/auth/sso/login" });
        window.Show();
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E1001\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
        Query(window);
        Check(server.PopupRequests[^1].Authorization == "Bearer " + server.ValidToken && Logs(window).Any(l => l.Contains("popup=null")), "[login-token] API demo login mode queries with the header token");
        Check(((TextBlock)window.FindName("ApiStepText")).Text.Contains("✓ 로그인"), "[login-token] API demo marks the header token login as success");
        window.Close();
    }

    /* 인증 방식은 입력 모드(로그인 JSON)·SSO 프로세스 모드 2가지(51-12). 일반 로그인 → 조회 → 표시 → 결과 → 수동 다음 조회와 입력·오류·마스킹·연결 변경을 본다. */
    private static void CheckDemoLoginFlow(MockServer server)
    {
        string LoginJson(string id) => JsonSerializer.Serialize(new { lgonId = id, classCode = "A1", linkYn = "N" });
        server.PopupMode = "TEXT";
        server.ResultMode = "ACCEPTED";
        server.CredentialMode = "OK";
        int popupRequestsBefore = server.PopupRequests.Count;
        int resultsBefore = server.ResultBodies.Count;
        PopupClientSettings settings = new()
        {
            DemoMode = true, DemoApi = true, BaseUrl = server.BaseUrl, AuthMode = "None", AuthLoginPath = "/p/api/demo/login"
        };
        DemoWindow window = new(settings);
        window.Show();
        ComboBox mode = (ComboBox)window.FindName("ApiAuthModeCombo");
        Check(mode.Items.Cast<ComboBoxItem>().Select(item => (string)item.Tag).SequenceEqual(new[] { "LOGIN", "SSO" }) && mode.SelectedIndex == 0, "[51-12] only input and SSO process modes remain, input selected when settings say None");
        TextBox loginBody = (TextBox)window.FindName("ApiLoginBodyText");
        TextBlock error = (TextBlock)window.FindName("ApiInputErrorText");
        TextBlock steps = (TextBlock)window.FindName("ApiStepText");
        Expander queryExpander = (Expander)window.FindName("ApiQueryExpander");
        bool Shown(string name) => ((FrameworkElement)window.FindName(name)).Visibility == Visibility.Visible;
        Check(Shown("ApiLoginPanel") && !Shown("ApiSsoPanel") && Shown("ApiLoginButton") && !((TextBlock)window.FindName("ApiStepText")).Text.Contains("SSO"),
            "[U-02] input mode shows its inputs and no SSO step");
        Check(!queryExpander.IsExpanded && ((TextBox)window.FindName("ApiQueryBodyText")).Text == "{}", "[query-json] query JSON is collapsed with the empty object default");

        // 입력 검증은 요청 없이 입력란 근처에 표시한다.
        int loginsBefore = server.CredentialBodies.Count;
        loginBody.Text = "{ broken";
        ClickLogin(window);
        Check(error.Visibility == Visibility.Visible && error.Text.Contains("로그인 요청 JSON") && server.CredentialBodies.Count == loginsBefore, "[U-05] invalid login JSON is rejected before any request");
        int popupsBeforeInvalid = server.PopupRequests.Count;
        ((TextBox)window.FindName("ApiQueryBodyText")).Text = "[1]";
        Query(window);
        Check(queryExpander.IsExpanded && ((TextBlock)window.FindName("ApiQueryErrorText")).Visibility == Visibility.Visible && server.PopupRequests.Count == popupsBeforeInvalid, "[query-json] invalid query JSON expands the section and shows the error");
        ((TextBox)window.FindName("ApiQueryBodyText")).Text = "{}";

        // 거절된 계정: HTTP 200이어도 실패로 구분하고 입력을 펼친다.
        loginBody.Text = LoginJson("wrong-user");
        ClickLogin(window);
        Pump(() => server.CredentialBodies.Count == loginsBefore + 1 && !IsBusy(window));
        Pump(() => false, 100);
        Check(error.Visibility == Visibility.Collapsed && Logs(window).Any(l => l.Contains("로그인 실패") && l.Contains("FW00000009")), "[R-08] rejected account shows a login failure, not success");
        Check(((Expander)window.FindName("ApiConnectionExpander")).IsExpanded && steps.Text.Contains("✕ 로그인"), "[U-06] failed login is marked and its inputs stay open");
        server.CredentialMode = "500";
        ClickLogin(window);
        Pump(() => server.CredentialBodies.Count == loginsBefore + 2 && !IsBusy(window));
        Pump(() => false, 100);
        Check(Logs(window).Any(l => l.Contains("HTTP 오류 500")), "[R-08] login HTTP 500 is identified");
        server.CredentialMode = "NO_TOKEN";
        loginBody.Text = LoginJson("master");
        ClickLogin(window);
        Pump(() => server.CredentialBodies.Count == loginsBefore + 3 && !IsBusy(window));
        Pump(() => false, 100);
        Check(Logs(window).Any(l => l.Contains("토큰이 없습니다")), "[R-08] missing token header is identified");

        // 정상 로그인
        server.CredentialMode = "OK";
        ClickLogin(window);
        Pump(() => server.CredentialBodies.Count == loginsBefore + 4 && !IsBusy(window));
        Pump(() => false, 100);
        Check(server.CredentialBodies[^1].Contains("\"lgonId\":\"master\"") && server.CredentialBodies[^1].Contains("\"classCode\":\"A1\""), "[R-02] login posts the entered JSON");
        Check(Logs(window).Any(l => l.Contains("[로그인] 성공")) && !((Expander)window.FindName("ApiConnectionExpander")).IsExpanded, "[U-07] login collapses the settings");
        Check(Logs(window).Any(l => l.Contains("] [로그인] POST /p/api/demo/login")) && !Logs(window).Any(l => l.Contains("[HTTP] POST /p/api/demo/login")),
            "[login-path] HTTP log of a custom login path (no /auth/) is categorized as [로그인]: " + string.Join(" | ", Logs(window).Where(l => l.Contains("/p/api/demo/login")).Take(2)));
        Check(steps.Text.Contains("✓ 연결") && steps.Text.Contains("✓ 로그인") && steps.Text.Contains("✓ 인증 준비") && steps.Text.Contains("최근 HTTP 200"), "[U-06] steps show login success and the last HTTP status: " + steps.Text);

        // 조회 → 표시 → 결과 → 다음 조회는 수동
        Query(window);
        var request = server.PopupRequests[^1];
        Check(request.Authorization == "Bearer " + server.ValidToken && string.IsNullOrEmpty(request.DevUserId), "[R-03] query sends the login token and no dev user header");
        Check(OpenPopups(window).Count == 1 && steps.Text.Contains("✓ 팝업 조회") && steps.Text.Contains("✓ 표시"), "[R-05] popup is shown and the steps follow: " + steps.Text);
        CloseShownPopup(window);
        Pump(() => server.ResultBodies.Count == resultsBefore + 1 && !IsBusy(window));
        Pump(() => ((TextBlock)window.FindName("ApiStepText")).Text.Contains("✓ 결과 전송"));
        Check(steps.Text.Contains("✓ 결과 전송") && server.PopupRequests.Count == popupRequestsBefore + 1, "[R-07] AVAILABLE does not trigger an automatic next query");
        server.PopupMode = "NULL";
        Query(window);
        Check(server.PopupRequests.Count == popupRequestsBefore + 2 && Logs(window).Any(l => l.Contains("popup=null")) && steps.Text.Contains("- 표시"), "[R-04] popup=null is a normal result");

        // 401 → 같은 로그인 본문으로 1회 재로그인 후 재시도
        int loginsBeforeRetry = server.CredentialBodies.Count;
        server.InvalidateToken();
        Query(window);
        Check(server.CredentialBodies.Count == loginsBeforeRetry + 1 && server.PopupRequests[^1].Authorization == "Bearer " + server.ValidToken, "[R-09] 401 logs in once and retries");

                Dictionary<int, HttpExchangeRecord> details = (Dictionary<int, HttpExchangeRecord>)typeof(DemoWindow).GetField("_httpDetails", Flags)!.GetValue(window)!;
        Check(details.Values.Any(r => r.Url.EndsWith("/p/api/demo/login")), "[R-11] login exchange is recorded");
        Check(Logs(window).All(l => !l.Contains(server.ValidToken!)), "[U-04] logs do not contain the token");

        // 연결 변경: 이전 인증 초기화(재로그인), 새 큐
        object? queue = typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window);
        int loginsBeforeChange = server.CredentialBodies.Count;
        loginBody.Text = LoginJson("other-user");
        Query(window);
        Check(server.CredentialBodies.Count == loginsBeforeChange + 1 && server.CredentialBodies[^1].Contains("other-user"), "[U-08] changing the account logs in again");
        Check(!ReferenceEquals(queue, typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window)), "[U-08] changing the account replaces the result queue");

        // SSO 프로세스 모드로 바꾸면 SSO 주소 설정이 없으므로 요청 없이 입력 오류
        int popupsBeforeSso = server.PopupRequests.Count;
        mode.SelectedItem = mode.Items.Cast<ComboBoxItem>().Single(item => (string)item.Tag == "SSO");
        Pump(() => true);
        Check(!Shown("ApiLoginPanel") && Shown("ApiSsoPanel") && Shown("ApiLoginButton"), "[51-12] SSO mode hides the login JSON and shows the fixed SSO address");
        Query(window);
        Check(server.PopupRequests.Count == popupsBeforeSso && error.Visibility == Visibility.Visible && error.Text.Contains("PopupApi.Auth.SsoUrl"),
            "[51-12] SSO mode without Auth.SsoUrl is rejected before any request");
        window.Close();
    }

    /*
     * 51-12 SSO 프로세스 모드: Auth.SsoUrl GET → 사용자 → 로그인 API → 토큰. 입력 JSON은 쓰지 않는다.
     * 401은 확인한 사용자로 로그인 API만, '로그인' 버튼은 SSO부터. SSO 인증 실패·응답 필드 누락·로그인 실패·426을 구분한다.
     */
    private static void CheckDemoSsoProcessMode(MockServer server)
    {
        server.SsoLoginMode = "HEADER";
        server.SsoMode = "OK";
        server.PopupMode = "NULL";
        PopupClientSettings settings = new()
        {
            DemoMode = true, DemoApi = true, BaseUrl = server.BaseUrl, AuthMode = "SsoPrototype",
            AuthSsoUrl = server.BaseUrl + "/sso", AuthLoginPath = "/p/api/auth/sso/login"
        };
        DemoWindow window = new(settings);
        window.Show();
        bool Shown(string name) => ((FrameworkElement)window.FindName(name)).Visibility == Visibility.Visible;
        ComboBox mode = (ComboBox)window.FindName("ApiAuthModeCombo");
        TextBox ssoUrl = (TextBox)window.FindName("ApiSsoUrlText");
        TextBlock steps = (TextBlock)window.FindName("ApiStepText");
        Check(mode.SelectedIndex == 1 && Shown("ApiSsoPanel") && !Shown("ApiLoginPanel") && ssoUrl.IsReadOnly && ssoUrl.Text == settings.AuthSsoUrl
              && steps.Text.Contains("○ SSO"), "[51-12] Auth.Mode=SsoPrototype starts in SSO mode with the read-only configured address");

        // 입력 JSON이 깨져 있어도 SSO 모드 인증에는 섞이지 않는다.
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{ broken";
        int ssoBefore = server.SsoGetCount;
        int loginsBefore = server.SsoLoginBodies.Count;
        Query(window);
        Check(server.SsoGetCount == ssoBefore + 1 && server.SsoLoginBodies.Count == loginsBefore + 1 && server.SsoLoginBodies[^1].Contains("\"lgonId\":\"E1001\"")
              && server.PopupRequests[^1].Authorization == "Bearer " + server.ValidToken, "[51-12] SSO GET → login API → token → query");
        Pump(() => steps.Text.Contains("✓ SSO"));
        Check(steps.Text.Contains("✓ SSO") && steps.Text.Contains("✓ 로그인") && Logs(window).Any(l => l.Contains("[SSO] GET")) && Logs(window).Any(l => l.Contains("[로그인] POST")),
            "[51-12] SSO GET and login POST are logged as separate steps: " + steps.Text);
        Check(Logs(window).All(l => !l.Contains(server.ValidToken!)), "[51-12] logs do not contain the token");

        // 401 → SSO 재호출 없이 확인한 사용자로 로그인 API만
        server.InvalidateToken();
        Query(window);
        Check(server.SsoGetCount == ssoBefore + 1 && server.SsoLoginBodies.Count == loginsBefore + 2 && server.PopupRequests[^1].Authorization == "Bearer " + server.ValidToken,
            "[51-12] 401 re-logs in with the cached SSO user and no second SSO call");

        // '로그인' 버튼은 SSO부터 다시
        ClickLogin(window);
        Pump(() => server.SsoLoginBodies.Count == loginsBefore + 3 && !IsBusy(window));
        Check(server.SsoGetCount == ssoBefore + 2 && Logs(window).Any(l => l.Contains("[SSO] 사용자 확인") && l.Contains("E1001")), "[51-12] login button calls SSO again");

        // 실패 구분: SSO 인증 실패 / 응답 필드 누락 / 로그인 API 실패 / 426
        string Fail(Action arrange)
        {
            arrange();
            int count = Logs(window).Count;
            ClickLogin(window);
            Pump(() => !IsBusy(window) && Logs(window).Count > count && Logs(window).Skip(count).Any(l => l.StartsWith("[오류]")));
            server.SsoMode = "OK";
            server.SsoLoginMode = "HEADER";
            return Logs(window).Skip(count).LastOrDefault(l => l.StartsWith("[오류]")) ?? string.Empty;
        }
        string ssoAuth = Fail(() => server.SsoMode = "401");
        Check(ssoAuth.Contains("SSO 인증 실패(HTTP 401)") && steps.Text.Contains("✕ SSO"), "[51-12] SSO 401 is an SSO authentication failure: " + ssoAuth);
        string missing = Fail(() => server.SsoMode = "MISSING");
        Check(missing.Contains("SSO 응답 해석 실패") && missing.Contains("MAIN_USER_CLASSI_CODE"), "[51-12] missing SSO field is identified: " + missing);
        string loginFail = Fail(() => server.SsoLoginMode = "NONE");
        Check(loginFail.Contains("로그인 실패") && !loginFail.Contains("SSO"), "[51-12] login API failure is not reported as SSO: " + loginFail);
        string version = Fail(() => server.SsoLoginMode = "426");
        Check(version.Contains("클라이언트 버전 차단(426)"), "[51-12] 426 from the login API is identified: " + version);

        // 입력 모드로 바꾸면 다른 연결(새 결과 큐)
        object? queue = typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window);
        mode.SelectedIndex = 0;
        Pump(() => true);
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E1001\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
        int ssoBeforeSwitch = server.SsoGetCount;
        Query(window);
        Check(!ReferenceEquals(queue, typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window)) && server.SsoGetCount == ssoBeforeSwitch
              && !steps.Text.Contains("SSO"), "[51-12] switching to input mode replaces the queue and stops calling SSO");
        window.Close();
    }

    private static bool IsBusy(DemoWindow window) => (bool)typeof(DemoWindow).GetProperty("IsApiBusy", Flags)!.GetValue(window)!;

    private static void ClickLogin(DemoWindow window)
    {
        ((Button)window.FindName("ApiLoginButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(() => true);
    }

    private static void CheckApiDemoFlow(MockServer server)
    {
        PopupClientSettings settings = new()
        {
            DemoMode = true, DemoApi = true, BaseUrl = server.BaseUrl, AuthMode = "None", AuthLoginPath = "/p/api/wpf/auth/login", DevUserId = "E-SETTINGS"
        };
        DemoWindow window = new(settings);
        window.Show();
        Check(((FrameworkElement)window.FindName("ApiPanel")).Visibility == Visibility.Visible
              && ((FrameworkElement)window.FindName("InMemoryPanel")).Visibility == Visibility.Collapsed,
            "[51-8] API demo shows the API panel and hides in-memory controls");
        Check(((FrameworkElement)window.FindName("ApiActionBar")).Visibility == Visibility.Visible
              && ((FrameworkElement)window.FindName("InMemoryActionBar")).Visibility == Visibility.Collapsed
              && ((TextBlock)window.FindName("ModeBadgeText")).Text == "API 연결",
            "[54-2] API demo shows the query action bar outside the scroll area and the API mode badge");
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E1001\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
        Check(window.FindName("ApiDevUserIdText") == null, "[dev-header] API demo has no X-Dev-User-Id input");
        ((TextBox)window.FindName("ApiQueryBodyText")).Text = "{\"probe\":1}";

        // 1) 로그인 → 수동 조회(입력 JSON 본문 그대로) → 팝업 표시
        Query(window);
        PopupResultQueue queue = (PopupResultQueue)typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window)!;
        Check(queue.CountPending() == 0, "[메모리 큐] a newly applied connection starts with an empty in-memory queue");
        Check(server.LoginBodies.Count == 1 && server.LoginBodies[0].Contains("\"lgonId\":\"E1001\""), "[51-2] login API receives the entered login JSON");
        Check(server.PopupRequests.Count == 1 && server.PopupRequests[0].Body == "{\"probe\":1}", "[51-2] query sends the entered JSON body as-is");
        Check(server.PopupRequests[0].Authorization == "Bearer tok-1" && server.PopupRequests[0].ClientVersion == ClientVersion.Value,
            "[51-4] query uses the login token and the client version header");
        Check(OpenPopups(window).Count == 1, "[51-5] the response popup is shown through PopupManager");
        Check(!((Button)window.FindName("ApiQueryButton")).IsEnabled, "[51-5] query button is disabled while a popup is shown");
        Check(Logs(window).Any(l => l.Contains("deliveryId=DLV-1") && l.Contains("pollingIntervalSeconds=1800") && l.Contains("타이머 미시작")),
            "[51-5] query log shows ids and pollingIntervalSeconds without starting a timer");
        Check(TokenMaskedInDetails(window), "[51-3] login response token is masked in the HTTP log details");
        Check(!((Expander)window.FindName("ApiConnectionExpander")).IsExpanded
              && ((TextBlock)window.FindName("ApiConnectionSummaryText")).Text.Contains(server.BaseUrl)
              && ((TextBlock)window.FindName("ApiConnectionSummaryText")).Text.Contains("토큰 보관")
              && !((TextBlock)window.FindName("ApiConnectionSummaryText")).Text.Contains("tok-1"),
            "[54-6] applied connection collapses its settings and the summary shows target and auth state without the token");
        Check(((TextBlock)window.FindName("RunStateText")).Text.StartsWith("팝업 표시 중"), "[54-8] run state shows the popup is open");
        Check(Logs(window).Any(l => l.Contains("[로그인] POST")) && Logs(window).Any(l => l.Contains("[조회] POST")),
            "[54-7] HTTP log lines are labeled by request kind");

        // 2) 닫기 → 결과 실제 전송, nextStatus=AVAILABLE이어도 자동 다음 조회 없음
        CloseShownPopup(window);
        Pump(() => server.ResultBodies.Count == 1);
        using (JsonDocument result = JsonDocument.Parse(server.ResultBodies[0]))
        {
            Check(result.RootElement.GetProperty("deliveryId").GetString() == "DLV-1"
                  && result.RootElement.GetProperty("popupId").GetString() == "API-TEXT-1"
                  && result.RootElement.GetProperty("resultType").GetString() == "CLOSED",
                "[51-6] CLOSED result is sent with the server popupId/deliveryId");
        }
        Pump(() => Logs(window).Any(l => l.Contains("nextStatus=AVAILABLE") && l.Contains("수동 모드")));
        Pump(() => false, 800);
        Check(server.PopupRequests.Count == 1, "[51-6] AVAILABLE does not start an automatic next query");
        Check(((Button)window.FindName("ApiQueryButton")).IsEnabled, "[51-5] query button is enabled again after close");
        Check(Logs(window).Any(l => l.Contains("[결과] POST")) && ((TextBlock)window.FindName("RunStateText")).Text == "대기",
            "[54-7·8] result request is labeled and the run state returns to idle");

        // 3) 401 → 같은 로그인 본문으로 재로그인 1회 → 같은 요청 재전송
        server.InvalidateToken();
        Query(window);
        Check(server.LoginBodies.Count == 2 && server.PopupRequests.Count == 3
              && server.PopupRequests[1].Authorization == "Bearer tok-1" && server.PopupRequests[2].Authorization == "Bearer tok-2"
              && server.PopupRequests[2].Body == "{\"probe\":1}",
            "[51-7] 401 re-login once and resend the same query body");
        Check(OpenPopups(window).Count == 1, "[51-7] popup is shown after the re-login retry");

        // 4) 결과 전송 실패 → 보관 → 다음 조회 전 같은 resultId·본문 재전송, 미전송이면 조회 보류
        server.ResultMode = "500";
        CloseShownPopup(window);
        Pump(() => server.ResultBodies.Count == 2);
        Pump(() => Logs(window).Any(l => l.Contains("미종결 결과 있음")));
        Check(queue.CountPending() == 1, "[51-7] failed result stays in the connection's in-memory queue");
        int popupRequests = server.PopupRequests.Count;
        Query(window);
        Check(server.ResultBodies.Count == 3 && server.ResultBodies[2] == server.ResultBodies[1],
            "[51-7] retry sends the same resultId and body");
        Check(server.PopupRequests.Count == popupRequests && Logs(window).Any(l => l.Contains("조회하지 않았습니다")),
            "[51-7] query is held while an unsettled result remains");
        server.ResultMode = "ACCEPTED";
        typeof(DemoWindow).GetMethod("ApiFlushButton_Click", Flags)!.Invoke(window, new object?[] { null, new RoutedEventArgs() });
        Pump(() => server.ResultBodies.Count == 4);
        Pump(() => queue.CountPending() == 0);
        Check(server.ResultBodies[3] == server.ResultBodies[1] && queue.CountPending() == 0,
            "[51-7] manual resend uses the same body and settles the queue");

        // 5) 정상 대상 없음·빈 응답·잘못된 JSON·HTTP 500·팝업 생성 오류를 구분해 기록
        foreach ((string mode, string expected) in new[]
                 {
                     ("NULL", "popup=null — 표시 대상 없음(정상)"), ("EMPTY", "빈 응답 본문"), ("INVALID", "잘못된 JSON"),
                     ("500", "HTTP 오류 500"), ("BADTYPE", "[오류] 팝업 생성")
                 })
        {
            server.PopupMode = mode;
            Query(window);
            Check(Logs(window).Any(l => l.Contains(expected)), $"[51-3] {mode} response is logged as '{expected}'");
            Check(OpenPopups(window).Count == 0, $"[51-5] {mode} response shows no popup");
        }

        // 6) 잘못된 입력 JSON은 요청을 보내지 않는다
        int before = server.PopupRequests.Count;
        ((TextBox)window.FindName("ApiQueryBodyText")).Text = "[1,2]";
        Query(window);
        Check(server.PopupRequests.Count == before && Logs(window).Any(l => l.Contains("JSON 객체")), "[51-2] non-object query JSON is not sent");

        // 7) 연결 변경(사용자 변경, 미전송 없음) → 새 메모리 결과 큐
        ((TextBox)window.FindName("ApiQueryBodyText")).Text = "{}";
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E2002\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
        server.PopupMode = "NULL";
        Query(window);
        var otherQueue = (PopupResultQueue)typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window)!;
        Check(!ReferenceEquals(otherQueue, queue) && otherQueue.CountPending() == 0
              && server.LoginBodies.Count == 3 && server.LoginBodies[^1].Contains("E2002")
              && server.PopupRequests.All(r => string.IsNullOrEmpty(r.DevUserId)),
            "[51-7] changed connection uses a new in-memory queue and token, and API demo never sends X-Dev-User-Id");
        window.Close();
    }

    /*
     * TODO51 후속(2026-11-30): API Demo 장애 결과 전송 · 본문 원문 표시 · HTTP 상태와 업무 status 분리.
     * 모의 서버로 확인 가능한 시나리오만 본다(T06~T12·T13~T18·T21~T23·T27·T29). 개발계 실제 서버·T26(정상 표시 뒤 로컬 실패)은 범위 밖.
     */
    private static void CheckErrorResultsAndRaw51(MockServer server)
    {
        server.PopupMode = "NULL";
        server.ResultMode = "ACCEPTED";
        DemoWindow window = new(new PopupClientSettings { DemoMode = true, DemoApi = true, BaseUrl = server.BaseUrl, AuthMode = "None", AuthLoginPath = "/p/api/wpf/auth/login" });
        window.Show();
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E1001\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
        TextBlock steps = (TextBlock)window.FindName("ApiStepText");
        PopupResultQueue Queue() => (PopupResultQueue)typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window)!;

        // T06 정상 popup=null, T27 조회 HTTP 오류: 장애 결과 없음
        int results = server.ResultBodies.Count;
        Query(window);
        foreach (string mode in new[] { "500", "403" })
        {
            server.PopupMode = mode;
            Query(window);
        }
        Pump(() => false, 300);
        Check(server.ResultBodies.Count == results && Logs(window).All(l => !l.Contains("[장애 결과]")),
            "[51 T06·T27] popup=null and query HTTP 500/403 do not create an error result");

        // T07~T12 조회 응답 처리 실패 → 장애 결과 400 전송(확보한 ID만, resultType 없음)
        foreach ((string mode, string? deliveryId, string? popupId, string desc) in new (string, string?, string?, string)[]
                 {
                     ("EMPTY", null, null, "응답 처리 실패"), ("INVALID", null, null, "응답 처리 실패"), ("HTML", null, null, "응답 처리 실패"),
                     ("TYPE", null, null, "응답 처리 실패"), ("TYPE_IDS", "DLV-9", "P-9", "응답 처리 실패"), ("BADTYPE", "DLV-1", "API-TEXT-1", "표시 변환 실패")
                 })
        {
            server.PopupMode = mode;
            int before = server.ResultBodies.Count;
            Query(window);
            Pump(() => server.ResultBodies.Count == before + 1);
            using JsonDocument sent = JsonDocument.Parse(server.ResultBodies[^1]);
            JsonElement root = sent.RootElement;
            string? Text(string name) => root.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            Check(root.GetProperty("resultCode").GetInt32() == 400 && !root.TryGetProperty("resultType", out _)
                  && Text("deliveryId") == deliveryId && Text("popupId") == popupId
                  && (Text("resultDesc") ?? "").Contains(desc) && Encoding.UTF8.GetByteCount(Text("resultDesc") ?? "") <= 1000
                  && !string.IsNullOrEmpty(Text("resultId")),
                $"[51 T07~T12] {mode}: error result 400 without resultType, only the ids it could read: " + server.ResultBodies[^1]);
            Pump(() => Queue().CountPending() == 0);
            Check(Logs(window).Any(l => l.Contains("[장애 결과] resultCode=400")) && OpenPopups(window).Count == 0 && server.PopupRequests.Count > 0,
                $"[51 T07~T12] {mode}: the error result is logged, sent and settled; no popup is shown");
        }
        Check(steps.Text.Contains("✕ 표시") || steps.Text.Contains("✓ 팝업 조회"), "[51] BADTYPE marks the display step: " + steps.Text);
        server.PopupMode = "EMPTY";
        Query(window);
        Pump(() => steps.Text.Contains("✕ 팝업 조회"));
        Check(steps.Text.Contains("✕ 팝업 조회") && steps.Text.Contains("최근 HTTP"), "[51 ④] HTTP 200 with an empty body is not a successful query step: " + steps.Text);

        // 장애 결과 전송 실패 → 같은 resultId·본문 보관 후 재전송(T28)
        server.ResultMode = "500";
        server.PopupMode = "INVALID";
        int beforeFail = server.ResultBodies.Count;
        Query(window);
        Pump(() => server.ResultBodies.Count == beforeFail + 1);
        Pump(() => Queue().CountPending() == 1);
        string failedBody = server.ResultBodies[^1];
        server.ResultMode = "ACCEPTED";
        typeof(DemoWindow).GetMethod("ApiFlushButton_Click", Flags)!.Invoke(window, new object?[] { null, new RoutedEventArgs() });
        Pump(() => server.ResultBodies.Count == beforeFail + 2 && Queue().CountPending() == 0);
        Check(server.ResultBodies[^1] == failedBody, "[51 T28] a failed error result is kept and resent with the same resultId and body");

        // T13~T17·T21~T23 결과 저장 업무 status: HTTP 200이라도 저장 성공일 때만 ✓
        server.PopupMode = "TEXT";
        foreach ((string mode, bool saved, string text) in new[]
                 {
                     ("ACCEPTED", true, "업무 ACCEPTED · nextStatus AVAILABLE"), ("DUPLICATE", true, "업무 DUPLICATE · nextStatus EMPTY"),
                     ("REJECTED", false, "업무 REJECTED · code R4001"), ("REJECTED_NOCODE", false, "업무 REJECTED"),
                     ("RETRYABLE", false, "업무 RETRYABLE_ERROR"), ("INTERNAL", false, "업무 INTERNAL_ERROR · code R5000"),
                     ("STATUS200", false, "문자열 아님"), ("MISMATCH", false, "resultId 불일치")
                 })
        {
            server.ResultMode = mode;
            Query(window);
            if (OpenPopups(window).Count == 0) { Check(false, $"[51 T13~T23] {mode}: popup was not shown (queue held?) " + string.Join(" | ", Logs(window).TakeLast(4))); }
            int before = server.ResultBodies.Count;
            CloseShownPopup(window);
            Pump(() => server.ResultBodies.Count > before && !IsBusy(window));
            Pump(() => false, 200);
            string line = Logs(window).Last(l => l.Contains("[결과] POST"));
            Check(line.Contains("→ 200") && line.Contains(text) && steps.Text.Contains(saved ? "✓ 결과 전송" : "✕ 결과 전송") && steps.Text.Contains("최근 HTTP 200"),
                $"[51 T13~T23 ④] {mode}: HTTP 200 and the business result are shown separately ({(saved ? "saved" : "not saved")}): {line} / {steps.Text}");
            // 미종결(RETRYABLE·INTERNAL·잘못된 응답)은 보관되므로 다음 조회 전에 정리한다.
            server.ResultMode = "ACCEPTED";
            if (Queue().CountPending() > 0)
            {
                typeof(DemoWindow).GetMethod("ApiFlushButton_Click", Flags)!.Invoke(window, new object?[] { null, new RoutedEventArgs() });
                Pump(() => Queue().CountPending() == 0 && !IsBusy(window));
            }
        }

        // T29 원문 표시: 공백·줄바꿈·키 순서 그대로, 메타데이터 칸은 따로, 토큰은 메타데이터에서도 가림
        server.PopupMode = "RAW";
        Query(window);
        var details = (Dictionary<int, HttpExchangeRecord>)typeof(DemoWindow).GetField("_httpDetails", Flags)!.GetValue(window)!;
        int rawIndex = details.Last(pair => pair.Value.Url.EndsWith(PopupApiService.QueryPath) && pair.Value.ResponseBody == MockServer.RawNullBody).Key;
        ListBox list = (ListBox)window.FindName("ResultLogList");
        list.SelectedIndex = -1;
        list.SelectedIndex = rawIndex;
        Pump(() => false, 100);
        TextBox responseBody = (TextBox)window.FindName("ResponseJsonText"), responseMeta = (TextBox)window.FindName("ResponseMetaText");
        TextBox requestBody = (TextBox)window.FindName("RequestJsonText"), requestMeta = (TextBox)window.FindName("RequestMetaText");
        Check(((FrameworkElement)window.FindName("HttpViewBar")).Visibility == Visibility.Visible && ((CheckBox)window.FindName("HttpIncludeCheck")).IsChecked == true,
            "[51 view] an HTTP log entry shows the HTTP include checkbox, checked first");
        Check(responseBody.Text.StartsWith("HTTP/1.1 200 OK\n") && responseBody.Text.EndsWith("\n\n" + MockServer.RawNullBody)
              && requestBody.Text.StartsWith("POST " + PopupApiService.QueryPath + " HTTP/1.1\nHost: localhost:") && requestBody.Text.EndsWith("\n\n{}")
              && requestBody.Text.Contains("Authorization: Bearer ********") && !requestBody.Text.Contains("Bearer tok-")
              && responseMeta.Visibility == Visibility.Visible && responseMeta.Text.StartsWith("HTTP 200") && requestMeta.Text.StartsWith("POST http://"),
            "[51 T29·T30] HTTP view shows the real request/response messages with the body exactly as received and the token masked: " + responseBody.Text);
        Check(!responseBody.Text.Contains("\"request\"") && !responseBody.Text.Contains("\"bodyKind\""), "[51 T29] no display wrapper fields are added to the body");
        CheckBox reveal = (CheckBox)window.FindName("ApiRevealSecretsCheck");
        reveal.IsChecked = true;
        Pump(() => false, 100);
        Check(requestBody.Text.Contains("Bearer tok-"), "[51 T30] reveal shows the token on screen only");
        reveal.IsChecked = false;
        ((CheckBox)window.FindName("HttpIncludeCheck")).IsChecked = false;
        Pump(() => false, 100);
        Check(responseBody.Text == "{\n  \"popup\": null,\n  \"pollingIntervalSeconds\": 1800\n}" && requestBody.Text == "{}" && responseMeta.Text.Contains("JSON 보기"),
            "[51 view] JSON view shows the indented response body: " + responseBody.Text);
        ((CheckBox)window.FindName("HttpIncludeCheck")).IsChecked = true;
        Pump(() => false, 100);
        Check(responseBody.Text.EndsWith(MockServer.RawNullBody), "[51 view] switching back shows the raw HTTP message again");
        window.Close();
    }

    private static void SelectTag(DemoWindow window, string comboName, string tag)
    {
        ComboBox combo = (ComboBox)window.FindName(comboName);
        combo.SelectedItem = combo.Items.Cast<ComboBoxItem>().Single(item => (string)item.Tag == tag);
        Pump(() => false, 50);
    }

    private static string FaultHeader(DemoWindow window)
    {
        object? header = ((Expander)window.FindName("ApiFaultExpander")).Header;
        return header is TextBlock text ? text.Text : header?.ToString() ?? string.Empty;
    }

    /* TODO51 장애 주입(2026-11-30): 고른 값이 해당 요청에만 시나리오 헤더로 붙고, 로그·요청 보기에 그대로 보인다. 로그인 요청에는 붙지 않는다. */
    private static void CheckFaultInjection51(MockServer server)
    {
        server.PopupMode = "NULL";
        server.ResultMode = "ACCEPTED";
        DemoWindow window = new(new PopupClientSettings { DemoMode = true, DemoApi = true, BaseUrl = server.BaseUrl, AuthMode = "None", AuthLoginPath = "/p/api/wpf/auth/login" });
        window.Show();
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E3003\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
        Check(FaultHeader(window) == "장애 주입: 꺼짐" && !((Expander)window.FindName("ApiFaultExpander")).IsExpanded,
            "[51 fault] fault injection starts off and collapsed: " + FaultHeader(window));
        Expander faultPanel = (Expander)window.FindName("ApiFaultExpander");
        Check(faultPanel.Visibility == Visibility.Collapsed, "[51 fault] fault injection is hidden until the reference server answers");
        int before = server.FaultHeaders.Count;
        Query(window);
        Check(server.FaultHeaders.Skip(before).All(h => h.Query == null && h.Result == null && h.OmitCode == null), "[51 fault] no scenario header is sent while injection is off");
        Check(faultPanel.Visibility == Visibility.Visible && Logs(window).Any(l => l.StartsWith("[장애 주입] 참고 서버")),
            "[51 fault] a reference server response (X-Reference-Server) shows fault injection");

        SelectTag(window, "ApiFaultQueryCombo", "bad-json");
        SelectTag(window, "ApiFaultResultCombo", "retryable");
        ((CheckBox)window.FindName("ApiFaultOmitCodeCheck")).IsChecked = true;
        Pump(() => false, 50);
        Check(FaultHeader(window) == "장애 주입: 조회 bad-json · 결과 retryable · code 생략" && Logs(window).Any(l => l.StartsWith("[장애 주입] 조회 bad-json · 결과 retryable · code 생략")),
            "[51 fault] the header and the log show the chosen injection: " + FaultHeader(window));
        // 새 연결(로그인) → 조회: 로그인에는 헤더 없음, 조회에는 X-Reference-Query만
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E3004\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
        before = server.FaultHeaders.Count;
        Query(window);
        var sent = server.FaultHeaders.Skip(before).ToList();
        Check(sent.Any(h => h.Path == "/p/api/wpf/auth/login" && h.Query == null && h.Result == null)
              && sent.Any(h => h.Path == PopupApiService.QueryPath && h.Query == "bad-json" && h.Result == null && h.OmitCode == null),
            "[51 fault] login has no scenario header, the query carries only X-Reference-Query");
        Check(((Expander)window.FindName("ApiFaultExpander")).Visibility == Visibility.Visible,
            "[51 fault] changing only the login user on the same reference server keeps fault injection");
        Check(Logs(window).Any(l => l.Contains("[조회] POST") && l.Contains("[주입 bad-json]")), "[51 fault] the HTTP log line marks the injected request");
        var details = (Dictionary<int, HttpExchangeRecord>)typeof(DemoWindow).GetField("_httpDetails", Flags)!.GetValue(window)!;
        HttpExchangeRecord injected = details.Values.Last(r => r.Url.EndsWith(PopupApiService.QueryPath));
        Check(injected.ToDetailView(false, HttpViewFormat.Http).Request.Body.Contains("X-Reference-Query: bad-json"), "[51 fault] the injected header is visible in the HTTP request view");

        // 결과 저장에는 X-Reference-Result·Omit-Code만
        SelectTag(window, "ApiFaultQueryCombo", "");
        server.PopupMode = "TEXT";
        Query(window);
        before = server.FaultHeaders.Count;
        CloseShownPopup(window);
        Pump(() => server.FaultHeaders.Skip(before).Any(h => h.Path == PopupApiService.ResultPath) && !IsBusy(window));
        var result = server.FaultHeaders.Skip(before).First(h => h.Path == PopupApiService.ResultPath);
        Check(result.Result == "retryable" && result.OmitCode == "true" && result.Query == null, "[51 fault] the result request carries X-Reference-Result and X-Reference-Omit-Code");

        // 끄면 헤더가 다시 붙지 않는다
        SelectTag(window, "ApiFaultResultCombo", "");
        ((CheckBox)window.FindName("ApiFaultOmitCodeCheck")).IsChecked = false;
        Pump(() => false, 50);
        server.PopupMode = "NULL";
        before = server.FaultHeaders.Count;
        Query(window);
        Check(FaultHeader(window) == "장애 주입: 꺼짐" && server.FaultHeaders.Skip(before).All(h => h.Query == null && h.Result == null && h.OmitCode == null),
            "[51 fault] turning injection off stops sending scenario headers");
        window.Close();
    }

    /*
     * 참고 서버(wpf-api-reference) 실제 연동(2026-11-30, 선택 실행). 새로 시작한 서버(TEXT 2건, 메모리 상태)에 실제 DemoWindow로:
     * 대상 없음 주입 → HTTP 500 주입 → 깨진 JSON 주입(장애 결과, ID 없음) → 정상 표시·닫기 + RETRYABLE(code 생략) 주입 후 복구 재전송
     * → 정상 표시·닫기 + REJECTED R4001 → 타입 오류 주입(장애 결과, ID 확보) → 남은 대상 없음.
     */
    private static void CheckReferenceServer51(string baseUrl)
    {
        // 참고 서버를 다른 로그인 경로로 띄웠으면 WPF_TEST_LOGIN_PATH로 맞춘다(scripts/run-wpf-api-reference.ps1은 appsettings Auth.LoginPath를 넘김).
        string loginPath = Environment.GetEnvironmentVariable("WPF_TEST_LOGIN_PATH") is { Length: > 0 } login ? login : "/p/api/wpf/auth/login";
        DemoWindow window = new(new PopupClientSettings { DemoMode = true, DemoApi = true, BaseUrl = baseUrl, AuthMode = "None", AuthLoginPath = loginPath });
        window.Show();
        ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"REF\",\"classCode\":\"\",\"linkYn\":\"N\"}";
        TextBlock steps = (TextBlock)window.FindName("ApiStepText");
        PopupResultQueue Queue() => (PopupResultQueue)typeof(DemoWindow).GetProperty("ApiQueue", Flags)!.GetValue(window)!;
        var details = (Dictionary<int, HttpExchangeRecord>)typeof(DemoWindow).GetField("_httpDetails", Flags)!.GetValue(window)!;
        List<HttpExchangeRecord> Results() => details.Values.Where(r => r.IsResultRequest).ToList();
        string Last() => string.Join(" | ", Logs(window).TakeLast(6));

        SelectTag(window, "ApiFaultQueryCombo", "empty");
        Query(window);
        Check(Logs(window).Any(l => l.Contains("popup=null")) && Results().Count == 0, "[ref] injected popup=null is a normal empty result: " + Last());

        SelectTag(window, "ApiFaultQueryCombo", "http500");
        Query(window);
        Check(Logs(window).Any(l => l.Contains("HTTP 오류 500")) && Results().Count == 0, "[ref] injected query HTTP 500 creates no error result: " + Last());

        SelectTag(window, "ApiFaultQueryCombo", "bad-json");
        Query(window);
        Pump(() => Results().Count == 1 && !IsBusy(window));
        HttpExchangeRecord badJson = Results()[^1];
        Check(badJson.RequestBody!.Contains("\"resultCode\":400") && !badJson.RequestBody.Contains("deliveryId") && !badJson.RequestBody.Contains("resultType")
              && badJson.ReadResultOutcome().Saved && Queue().CountPending() == 0,
            "[ref T08] broken JSON from the real server → error result 400 without ids, saved by the server: " + badJson.RequestBody + " → " + badJson.ResponseBody);

        SelectTag(window, "ApiFaultQueryCombo", "");
        SelectTag(window, "ApiFaultResultCombo", "retryable");
        ((CheckBox)window.FindName("ApiFaultOmitCodeCheck")).IsChecked = true;
        Query(window);
        Check(OpenPopups(window).Count == 1, "[ref] the real TEXT sample is shown: " + Last());
        CloseShownPopup(window);
        Pump(() => Results().Count == 2 && !IsBusy(window));
        HttpExchangeRecord retry = Results()[^1];
        Check(retry.ResponseBody == "{\"resultId\":\"" + JsonDocument.Parse(retry.RequestBody!).RootElement.GetProperty("resultId").GetString() + "\",\"status\":\"RETRYABLE_ERROR\"}"
              && Queue().CountPending() == 1 && steps.Text.Contains("✕ 결과 전송"),
            "[ref T16] RETRYABLE_ERROR without code is kept for resend and not shown as saved: " + retry.ResponseBody + " / " + steps.Text);
        SelectTag(window, "ApiFaultResultCombo", "");
        ((CheckBox)window.FindName("ApiFaultOmitCodeCheck")).IsChecked = false;
        typeof(DemoWindow).GetMethod("ApiFlushButton_Click", Flags)!.Invoke(window, new object?[] { null, new RoutedEventArgs() });
        Pump(() => Results().Count == 3 && Queue().CountPending() == 0 && !IsBusy(window));
        Check(Results()[^1].RequestBody == retry.RequestBody && Results()[^1].ReadResultOutcome().Saved && steps.Text.Contains("✓ 결과 전송"),
            "[ref T16·T24] resend uses the same resultId and body and is saved: " + Results()[^1].ResponseBody);

        SelectTag(window, "ApiFaultResultCombo", "reject-R4001");
        Query(window);
        Check(OpenPopups(window).Count == 1, "[ref] the second TEXT sample is shown: " + Last());
        CloseShownPopup(window);
        Pump(() => Results().Count == 4 && !IsBusy(window));
        Check(Results()[^1].ReadResultOutcome().Text.StartsWith("REJECTED · code R4001") && Queue().CountPending() == 0 && steps.Text.Contains("✕ 결과 전송")
              && Logs(window).Any(l => l.Contains("업무 REJECTED · code R4001") && l.Contains("[주입 reject-R4001]")),
            "[ref T15] REJECTED R4001 is final (queue cleared) and marked as not saved: " + Results()[^1].ResponseBody);

        SelectTag(window, "ApiFaultResultCombo", "");
        SelectTag(window, "ApiFaultQueryCombo", "wrong-type");
        Query(window);
        Pump(() => Results().Count == 5 && !IsBusy(window));
        HttpExchangeRecord wrongType = Results()[^1];
        Check(wrongType.RequestBody!.Contains("\"resultCode\":400") && wrongType.RequestBody.Contains("\"deliveryId\"") && wrongType.RequestBody.Contains("\"popupId\":\"REF-TEXT-002\"")
              && wrongType.ReadResultOutcome().Saved && OpenPopups(window).Count == 0,
            "[ref T09·T12] a field type error keeps the readable ids in the error result and the server saves it: " + wrongType.RequestBody + " → " + wrongType.ResponseBody);

        SelectTag(window, "ApiFaultQueryCombo", "");
        Query(window);
        Check(Logs(window).Last(l => l.StartsWith("[조회]")).Contains("popup=null"), "[ref] after completion and the error deferral no popup is left: " + Last());
        window.Close();
        Console.WriteLine($"[ref] wpf-api-reference {baseUrl}: {Results().Count} result requests checked");
    }

    /* 2026-11-30: 참고 서버 헤더가 없는 서버(개발계·검증계)에서는 장애 주입 칸이 보이지 않는다. */
    private static void CheckFaultHiddenWithoutReferenceServer(MockServer server)
    {
        server.ReferenceHeader = false;
        server.PopupMode = "NULL";
        try
        {
            DemoWindow window = new(new PopupClientSettings { DemoMode = true, DemoApi = true, BaseUrl = server.BaseUrl, AuthMode = "None", AuthLoginPath = "/p/api/wpf/auth/login" });
            window.Show();
            ((TextBox)window.FindName("ApiLoginBodyText")).Text = "{\"lgonId\":\"E3009\",\"classCode\":\"A1\",\"linkYn\":\"N\"}";
            Query(window);
            Check(((Expander)window.FindName("ApiFaultExpander")).Visibility == Visibility.Collapsed && Logs(window).Any(l => l.Contains("popup=null")),
                "[51 fault] a server without X-Reference-Server keeps fault injection hidden");
            // 참고 서버 확인 후 다른 Base URL로 바꾸면 숨기고 고른 장애를 끈다.
            server.ReferenceHeader = true;
            Query(window);
            Expander panel = (Expander)window.FindName("ApiFaultExpander");
            SelectTag(window, "ApiFaultQueryCombo", "bad-json");
            Check(panel.Visibility == Visibility.Visible && FaultHeader(window).Contains("bad-json"), "[51 fault] reference server confirmed, injection chosen");
            ((TextBox)window.FindName("ApiBaseUrlText")).Text = server.BaseUrl.Replace("localhost", "127.0.0.1");
            typeof(DemoWindow).GetMethod("EnsureApiConnection", Flags)!.Invoke(window, new object[] { false });
            Pump(() => false, 100);
            Check(panel.Visibility == Visibility.Collapsed && FaultHeader(window) == "장애 주입: 꺼짐",
                "[51 fault] switching to another base URL hides fault injection and turns it off: " + FaultHeader(window));
            window.Close();
        }
        finally { server.ReferenceHeader = true; }
    }

    private static void Query(DemoWindow window)
    {
        Task task = (Task)typeof(DemoWindow).GetMethod("QueryApiAsync", Flags)!.Invoke(window, null)!;
        Pump(() => task.IsCompleted, 15000);
        task.GetAwaiter().GetResult();
        Pump(() => false, 100);   // 관찰 로그(BeginInvoke) 반영
    }

    private static HashSet<PopupWindow> OpenPopups(DemoWindow window)
    {
        object manager = typeof(DemoWindow).GetField("_popupManager", Flags)!.GetValue(window)!;
        return (HashSet<PopupWindow>)manager.GetType().GetField("_openWindows", Flags)!.GetValue(manager)!;
    }

    private static void CloseShownPopup(DemoWindow window)
    {
        PopupWindow popup = OpenPopups(window).Single();
        Pump(() => false, 200);   // ContentRendered(표시 시각) 반영
        typeof(PopupWindow).GetMethod("CloseByApp", Flags)!.Invoke(popup, null);
        Pump(() => OpenPopups(window).Count == 0);
    }

    private static List<string> Logs(DemoWindow window)
        => ((ListBox)window.FindName("ResultLogList")).Items.Cast<object>().Select(i => i.ToString() ?? string.Empty).ToList();

    private static bool TokenMaskedInDetails(DemoWindow window)
    {
        var details = (Dictionary<int, HttpExchangeRecord>)typeof(DemoWindow).GetField("_httpDetails", Flags)!.GetValue(window)!;
        HttpExchangeRecord login = details.Values.First(r => r.Url.EndsWith("/auth/login"));
        HttpExchangeRecord query = details.Values.First(r => r.Url.EndsWith(PopupApiService.QueryPath));
        var (_, loginResponse) = login.ToDetailView(false, HttpViewFormat.Http);
        var (queryRequest, _) = query.ToDetailView(false, HttpViewFormat.Http);
        var (_, loginJson) = login.ToDetailView(false, HttpViewFormat.Json);
        return !loginResponse.Body.Contains("tok-1") && !loginJson.Body.Contains("tok-1") && !queryRequest.Body.Contains("tok-1") && queryRequest.Body.Contains("마스킹");
    }

    private static void Pump(Func<bool> until, int timeoutMs = 8000)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!until())
        {
            if (stopwatch.ElapsedMilliseconds > timeoutMs)
            {
                if (timeoutMs >= 1000) throw new TimeoutException("조건 대기 시간 초과");
                return;
            }
            DispatcherFrame frame = new();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
            Thread.Sleep(10);
        }
    }

    /* 계약서 3.x 형태의 응답만 흉내 내는 로컬 모의 서버. 판정 로직은 없다. */
    private sealed class MockServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly object _lock = new();
        private int _loginCount;
        private string? _validToken;

        public MockServer()
        {
            int port = FreePort();
            _listener.Prefixes.Add($"http://localhost:{port}/");
            _listener.Start();
            BaseUrl = $"http://localhost:{port}";
            _ = Task.Run(LoopAsync);
        }

        public string BaseUrl { get; }
        public List<string> LoginBodies { get; } = new();
        public List<(string Body, string? Authorization, string? ClientVersion, string? DevUserId)> PopupRequests { get; } = new();
        public List<string> ResultBodies { get; } = new();
        /* 장애 주입 헤더 기록(경로, X-Reference-Query, X-Reference-Result, X-Reference-Omit-Code). 모의 서버는 값에 반응하지 않는다. */
        public List<(string Path, string? Query, string? Result, string? OmitCode)> FaultHeaders { get; } = new();
        public volatile string PopupMode = "TEXT";
        public volatile string ResultMode = "ACCEPTED";
        public volatile string CredentialMode = "OK";
        public List<string> CredentialBodies { get; } = new();
        public string? ValidToken { get { lock (_lock) return _validToken; } }
        public volatile string SsoLoginMode = "HEADER";
        public List<string> SsoLoginBodies { get; } = new();
        public int SsoGetCount;
        public volatile string SsoMode = "OK";
        /* 참고 서버 식별 헤더(X-Reference-Server)를 붙일지. 기본은 참고 서버처럼 붙인다(장애 주입 칸 표시). */
        public volatile bool ReferenceHeader = true;

        public void InvalidateToken()
        {
            lock (_lock) _validToken = null;
        }

        private async Task LoopAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await _listener.GetContextAsync(); }
                catch { return; }
                try { Handle(context); }
                catch (Exception exception) { Console.Error.WriteLine("mock server: " + exception); }
            }
        }

        private void Handle(HttpListenerContext context)
        {
            string body = new StreamReader(context.Request.InputStream, Encoding.UTF8).ReadToEnd();
            string path = context.Request.Url!.AbsolutePath;
            if (ReferenceHeader) context.Response.Headers["X-Reference-Server"] = "wpf-api-reference";
            string authorization = context.Request.Headers["Authorization"] ?? string.Empty;
            lock (_lock) FaultHeaders.Add((path, context.Request.Headers["X-Reference-Query"], context.Request.Headers["X-Reference-Result"], context.Request.Headers["X-Reference-Omit-Code"]));
            // 조회·저장 경로는 PopupApiService 설정값(appsettings QueryPath·ResultPath 또는 WPF_TEST_*_PATH)을 따른다.
            string route = path == PopupApiService.QueryPath ? "QUERY" : path == PopupApiService.ResultPath ? "RESULT" : path;
            switch (route)
            {
                case "/p/api/wpf/auth/login":
                    lock (_lock)
                    {
                        LoginBodies.Add(body);
                        _loginCount++;
                        _validToken = $"tok-{_loginCount}";
                        Write(context, 200, JsonSerializer.Serialize(new
                        {
                            accessToken = _validToken, tokenType = "Bearer", expiresAt = DateTimeOffset.Now.AddMinutes(10)
                        }));
                    }
                    return;
                case "/sso":
                    Interlocked.Increment(ref SsoGetCount);
                    if (SsoMode == "401") { Write(context, 401, string.Empty); return; }
                    context.Response.StatusCode = 200;
                    context.Response.ContentType = "text/xml";
                    byte[] xml = Encoding.UTF8.GetBytes(SsoMode == "MISSING"
                        ? "<RESULT><MAIN_USER_ID>E1001</MAIN_USER_ID></RESULT>"
                        : "<RESULT><MAIN_USER_ID>E1001</MAIN_USER_ID><MAIN_USER_CLASSI_CODE>A1</MAIN_USER_CLASSI_CODE></RESULT>");
                    context.Response.OutputStream.Write(xml);
                    context.Response.Close();
                    return;
                case "/p/api/auth/sso/login":
                    {
                        string token;
                        lock (_lock)
                        {
                            SsoLoginBodies.Add(body);
                            _loginCount++;
                            token = $"sso-{_loginCount}";
                            if (SsoLoginMode is "HEADER" or "BOTH" or "BEARER" or "BODY") _validToken = token;
                        }
                        string headerValue = SsoLoginMode == "BEARER" ? "Bearer " + token : token;
                        if (SsoLoginMode is "HEADER" or "BOTH" or "BEARER") context.Response.Headers["x-custom-authorization"] = headerValue;
                        switch (SsoLoginMode)
                        {
                            case "BOTH": Write(context, 200, "{\"accessToken\":\"body-token\"}"); return;
                            case "BODY": Write(context, 200, JsonSerializer.Serialize(new { accessToken = token, tokenType = "Bearer", expiresAt = DateTimeOffset.Now.AddMinutes(10) })); return;
                            case "EMPTY": Write(context, 200, string.Empty); return;
                            case "INVALID": Write(context, 200, "<html>"); return;
                            case "NONE": Write(context, 200, "{\"msgId\":\"FW00000009\",\"msgCn\":\"fail\"}"); return;
                            case "426": Write(context, 426, "{\"code\":\"CLIENT_VERSION_UNSUPPORTED\",\"message\":\"update\"}"); return;
                            default: Write(context, 200, "{\"msgId\":\"BE00000006\",\"body\":{\"profile\":{}}}"); return;
                        }
                    }
                case "/p/api/demo/login":
                    lock (_lock) CredentialBodies.Add(body);
                    if (CredentialMode == "500") { Write(context, 500, "{}"); return; }
                    using (JsonDocument login = JsonDocument.Parse(body))
                    {
                        if (CredentialMode == "OK" && login.RootElement.GetProperty("lgonId").GetString() != "wrong-user")
                        {
                            lock (_lock)
                            {
                                _loginCount++;
                                _validToken = $"cred-{_loginCount}";
                                context.Response.Headers["x-custom-authorization"] = _validToken;
                            }
                            Write(context, 200, "{\"msgId\":\"BE00000006\"}");
                        }
                        else if (CredentialMode == "NO_TOKEN") Write(context, 200, "{}");
                        else Write(context, 200, "{\"msgId\":\"FW00000009\",\"msgCn\":\"mismatch\"}");
                    }
                    return;
                case "QUERY":
                    lock (_lock)
                    {
                        PopupRequests.Add((body, context.Request.Headers["Authorization"], context.Request.Headers[ClientVersion.HeaderName],
                            context.Request.Headers["X-Dev-User-Id"]));
                        if (_validToken == null || authorization != "Bearer " + _validToken)
                        {
                            Write(context, 401, "{\"code\":\"E4010\",\"message\":\"token expired\"}");
                            return;
                        }
                    }
                    switch (PopupMode)
                    {
                        case "NULL": Write(context, 200, "{\"pollingIntervalSeconds\":1800,\"popup\":null}"); return;
                        case "EMPTY": Write(context, 200, string.Empty); return;
                        case "INVALID": Write(context, 200, "{\"popup\": {"); return;
                        case "500": Write(context, 500, "{\"code\":\"E5000\",\"message\":\"boom\"}"); return;
                        case "403": Write(context, 403, "{\"code\":\"E4030\",\"message\":\"not active\"}"); return;
                        case "HTML": Write(context, 200, "<html><body>maintenance</body></html>"); return;
                        case "TYPE": Write(context, 200, "{\"pollingIntervalSeconds\":\"abc\",\"popup\":null}"); return;
                        case "TYPE_IDS": Write(context, 200, "{\"pollingIntervalSeconds\":1800,\"popup\":{\"deliveryId\":\"DLV-9\",\"popupId\":\"P-9\",\"width\":\"wide\"}}"); return;
                        case "RAW": Write(context, 200, RawNullBody); return;
                        default: Write(context, 200, PopupJson(PopupMode == "BADTYPE" ? "UNKNOWN_TYPE" : null)); return;
                    }
                case "RESULT":
                    lock (_lock) ResultBodies.Add(body);
                    if (ResultMode == "500")
                    {
                        Write(context, 500, "{\"code\":\"E5000\",\"message\":\"down\"}");
                        return;
                    }
                    string resultId = JsonDocument.Parse(body).RootElement.GetProperty("resultId").GetString()!;
                    switch (ResultMode)
                    {
                        case "REJECTED": Write(context, 200, JsonSerializer.Serialize(new { resultId, status = "REJECTED", code = "R4001", message = "invalid delivery" })); return;
                        case "REJECTED_NOCODE": Write(context, 200, JsonSerializer.Serialize(new { resultId, status = "REJECTED" })); return;
                        case "RETRYABLE": Write(context, 200, JsonSerializer.Serialize(new { resultId, status = "RETRYABLE_ERROR" })); return;
                        case "INTERNAL": Write(context, 200, JsonSerializer.Serialize(new { resultId, status = "INTERNAL_ERROR", code = "R5000" })); return;
                        case "STATUS200": Write(context, 200, JsonSerializer.Serialize(new { resultId, status = 200 })); return;
                        case "MISMATCH": Write(context, 200, JsonSerializer.Serialize(new { resultId = "OTHER", status = "ACCEPTED" })); return;
                        case "DUPLICATE": Write(context, 200, JsonSerializer.Serialize(new { resultId, status = "DUPLICATE", nextStatus = "EMPTY" })); return;
                        default: Write(context, 200, JsonSerializer.Serialize(new { resultId, status = "ACCEPTED", nextStatus = "AVAILABLE" })); return;
                    }
                default:
                    Write(context, 404, string.Empty);
                    return;
            }
        }

        /* 공백·줄바꿈·키 순서가 직렬화기 출력과 다른 정상 응답(원문 표시 확인용). */
        public const string RawNullBody = "{ \"popup\" : null ,\n    \"pollingIntervalSeconds\":1800 }";

        private static string PopupJson(string? overrideType)
        {
            PopupResponseDto popup = DemoPopupDataService.CreatePopups().First(p => p.PopupType == "TEXT");
            popup.PopupId = "API-TEXT-1";
            popup.DeliveryId = "DLV-1";
            popup.UseBackgroundOverlay = false;
            if (overrideType != null) popup.PopupType = overrideType;
            return JsonSerializer.Serialize(new { pollingIntervalSeconds = 1800, popup },
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        }

        private static void Write(HttpListenerContext context, int status, string body)
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            context.Response.ContentLength64 = bytes.Length;
            context.Response.OutputStream.Write(bytes);
            context.Response.Close();
        }

        private static int FreePort()
        {
            var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        public void Dispose()
        {
            _listener.Stop();
            _listener.Close();
        }
    }
}
