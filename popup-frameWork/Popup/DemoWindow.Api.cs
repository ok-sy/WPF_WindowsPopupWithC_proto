using Popup.Dtos;
using Popup.Models;
using Popup.Services;
using Popup.Services.Auth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Popup
{
    /*
     * POL-14-02 : Demo 모드
     * POL-09-01 : 3 API 순서
     * ■ API Demo(-Demo -Api). Demo 화면에서 개발계/검증계 실제 API를 수동으로 호출한다.
     *
     *   팝업 조회 버튼 → (바뀐 연결 입력 적용) → 미전송 결과 전송 → POST /p/api/wpf/popups(입력한 JSON 본문)
     *     → popup 1건을 일반 실행과 같은 PopupService·PopupManager 경로로 표시
     *     → 창 닫힘 → PopupResultBuilder 결과가 결과 큐에 저장 → 실제 결과 API로 전송 → nextStatus 표시
     *     → 다음 조회는 다시 버튼으로(자동 폴링·nextStatus 기반 연속 조회 없음)
     *   조회 응답을 처리하지 못하면(HTTP 2xx 빈 본문·JSON 구문/타입 오류, 받은 팝업의 변환·표시 실패) 일반 실행과 같은
     *     PopupErrorResult.FromQueryFailure로 장애 결과(resultCode=400)를 이 연결의 큐에 넣고 바로 전송한다(TODO51 2026-11-30).
     *     HTTP 오류·통신 실패·popup=null은 장애 결과를 만들지 않는다. 다음 조회는 그래도 버튼으로만 한다.
     *
     * [재사용] PopupApiService(인증 헤더·401 1회 재시도·426·DTO 역직렬화), PopupResultQueue(resultId 고정·재전송·종결 판정),
     *   PopupService/PopupFactory/PopupManager, PopupResultBuilder를 그대로 쓴다. Demo 전용으로 추가한 것은
     *   입력 JSON 본문을 보내는 오버로드, HttpClient 안쪽의 관찰 지점(HttpExchangeRecorder), 입력값 기반 인증 공급자뿐이다.
     *   응답 구조 재작성·별도 렌더러·가짜 deliveryId 생성은 하지 않는다.
     *
     * [경계] 결과 큐(메모리 전용)는 "Base URL·인증 방식·인증 대상" 연결마다 새로 만든다. 연결을 바꾸면 이전 연결의
     *   미전송 결과는 확인 후 버리며 다른 연결로는 보내지 않는다. 일반 실행의 결과 큐와도 섞이지 않는다(파일을 쓰지 않음).
     * [동시 실행] 이 모드에서 MainWindow는 API 서비스·주기 조회를 만들지 않으므로 자동 조회 루프와 겹치지 않는다.
     */
    public partial class DemoWindow
    {
        private readonly Dictionary<int, HttpExchangeRecord> _httpDetails = new();
        private PopupClientSettings? _apiSettings;
        private HttpClient? _apiHttpClient;
        private PopupApiService? _apiService;
        private PopupResultQueue? _apiQueue;
        private DemoApiAuthHeaderProvider? _apiAuth;
        private string? _apiConnectionKey;
        private string _apiAuthModeLabel = string.Empty;
        private int _apiBusyCount;
        private string? _lastNextStatus;
        private int? _lastPollingIntervalSeconds;
        /* 마지막 HTTP 기록. 응답 해석 실패를 빈 응답·잘못된 JSON·구조 불일치로 나눌 때 쓴다(관찰 스레드에서 기록). */
        private HttpExchangeRecord? _lastExchange;
        /* POL-14-02 : Demo 모드 (TODO51 장애 주입) — 화면에서 고른 값. 요청 스레드(DemoFaultHeaderHandler)가 요청마다 읽는다. */
        private DemoFaultSelection _fault = DemoFaultSelection.None;
        internal DemoFaultSelection ApiFault => Volatile.Read(ref _fault);
        /* 참고 서버(wpf-api-reference)가 모든 응답에 붙이는 식별 헤더. 이 헤더를 받은 연결에서만 '장애 주입' 칸을 보여 준다. */
        internal const string ReferenceServerHeader = "X-Reference-Server";
        private bool _referenceServerConnected;
        /* 참고 서버 헤더를 확인한 Base URL. 같은 주소에서 인증 대상만 바꾼 연결은 장애 주입 표시·선택을 유지한다. */
        private string? _referenceServerBaseUrl;
        // 현재 연결에 적용한 로그인 경로. 로그 구분(HttpCategory)이 '/auth/'가 없는 변경 경로(예: /p/api/closed/login)도 [로그인]으로 표시하게 한다.
        private string? _apiLoginPath;
        /* POL-14-02 : Demo 모드 — 단계별 상태(○ 대기 · ✓ 성공 · ✕ 실패 · - 해당 없음)와 마지막 HTTP 상태 */
        /* "SSO" 단계는 SSO 프로세스 모드에서만 표시한다(설계 51-12). */
        private static readonly string[] ApiSteps = { "연결", "SSO", "로그인", "인증 준비", "팝업 조회", "표시", "결과 전송" };
        private readonly Dictionary<string, char> _apiStepStates = new();
        private string _apiLastHttp = "-";

        private bool IsApiDemo => _apiSettings != null;
        private bool IsApiBusy => _apiBusyCount > 0;
        private bool ApiRevealSecrets => ApiRevealSecretsCheck.IsChecked == true;

        /// <summary>현재 연결의 결과 큐(연결 미적용이면 null). 연결을 바꾸면 새 인스턴스가 된다. 검증용.</summary>
        internal PopupResultQueue? ApiQueue => _apiQueue;

        private void InitializeApiDemo(PopupClientSettings settings)
        {
            _apiSettings = settings;
            // 장애 주입 헤더 → HTTP 기록 → 실제 전송 순서. 붙인 헤더가 요청 로그에 그대로 남는다(TODO51 장애 주입).
            _apiHttpClient = new HttpClient(new DemoFaultHeaderHandler(NewRecorder(new HttpClientHandler()), () => Volatile.Read(ref _fault)))
            { Timeout = TimeSpan.FromSeconds(10) };

            Title = "Popup Demo Mode — API";
            HeaderSubtitleText.Text = "개발계/검증계 API를 수동으로 호출해 실제 응답 팝업과 결과 전송을 확인합니다. 자동 조회는 하지 않습니다.";
            LeftPanelTitle.Text = "API 호출";
            InMemoryPanel.Visibility = InMemoryActionBar.Visibility = Visibility.Collapsed;
            ApiPanel.Visibility = ApiActionBar.Visibility = Visibility.Visible;
            // POL-14-02 : Demo 모드 — 현재 모드 표시
            ModeBadgeText.Text = "API 연결";
            ModeBadge.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE7, 0xEE, 0xF8));
            ModeBadgeText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1F, 0x4E, 0x8C));
            ModeHintText.Text = "로컬 샘플로 확인하려면 popupSample.exe --demo 로 실행";
            QuizScoreText.Text = "결과 전송 후 status·nextStatus가 로그에 표시됩니다. 다음 조회는 '팝업 조회' 버튼으로 실행합니다.";

            ApiBaseUrlText.Text = settings.BaseUrl;
            ApiLoginPathText.Text = settings.AuthLoginPath;
            // 시작 값은 appsettings BaseUrl·LoginPath 그대로 두고, 체크박스는 BaseUrl이 Local 대상과 같을 때만 체크해 표시만 맞춘다.
            _syncingApiTarget = true;
            ApiLocalTargetCheck.IsChecked = SameBaseUrl(settings.BaseUrl, settings.DemoLocalBaseUrl);
            _syncingApiTarget = false;
            ApiLoginBodyText.Text = "{\n  \"lgonId\": \"\",\n  \"classCode\": \"\",\n  \"linkYn\": \"N\"\n}";
            ApiSsoUrlText.Text = settings.AuthSsoUrl.Length == 0 ? "(설정 없음 — appsettings PopupApi.Auth.SsoUrl)" : settings.AuthSsoUrl;
            // appsettings Auth.Mode를 초기 선택으로만 쓴다: SsoPrototype → SSO 프로세스 모드, 그 밖(None·Static) → 입력 모드(설계 51-12).
            ApiAuthModeCombo.SelectedIndex = settings.AuthMode.Trim().Equals("SsoPrototype", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            ApplyAuthModeVisibility();
            AppendLog("--- API Demo: 수동 호출 모드(자동 폴링 OFF). 입력 후 '팝업 조회'를 누르세요 ---");
            UpdateApiState();
        }

        private bool _syncingApiTarget;

        /* API·SSO 요청을 같은 HTTP 로그로 남기는 관찰 지점. SSO는 Windows 통합 인증 핸들러 바깥에 둔다(인증 헤더는 기록되지 않음). */
        private HttpExchangeRecorder NewRecorder(HttpMessageHandler inner)
        {
            HttpExchangeRecorder recorder = new(inner);
            recorder.Recorded += record =>
            {
                Volatile.Write(ref _lastExchange, record);
                Dispatcher.BeginInvoke(() => AppendHttpLog(record));
            };
            return recorder;
        }

        private static bool SameBaseUrl(string a, string b)
            => a.Trim().TrimEnd('/').Equals(b.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

        /*
         * POL-14-02 : Demo 모드
         * ■ "로컬 서버 사용" 체크 변경 → Base URL·로그인 경로 입력칸을 appsettings DemoApiTargets 값으로 채운다.
         * - in : 체크 = Local, 해제 = Dev
         * - out: 입력칸만 바꾼다. 연결은 '연결 적용'·'팝업 조회' 때 기존 규칙(표시 중 팝업이 있으면 바꾸지 않음)으로 적용된다.
         * - Dev.BaseUrl이 비어 있으면 Base URL을 비우고 직접 입력하라고 안내한다(로컬 주소가 남아 잘못 호출하지 않게).
         */
        private void ApiLocalTargetCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_syncingApiTarget || _apiSettings == null) return;
            bool local = ApiLocalTargetCheck.IsChecked == true;
            string baseUrl = local ? _apiSettings.DemoLocalBaseUrl : _apiSettings.DemoDevBaseUrl;
            ApiBaseUrlText.Text = baseUrl;
            ApiLoginPathText.Text = local ? _apiSettings.DemoLocalLoginPath : _apiSettings.DemoDevLoginPath;
            string label = local ? "로컬 서버" : "개발 서버";
            if (baseUrl.Length == 0)
            {
                ApiConnectionExpander.IsExpanded = true;
                // 안내는 Base URL 바로 아래(ApiTargetHintText)에 둔다. 아래쪽 오류 칸은 입력칸에 포커스가 가면 화면 밖에 있어 보이지 않는다.
                ShowApiInputError(ApiTargetHintText, $"{label} 주소가 설정에 없습니다. Base URL을 직접 입력하거나 appsettings.json PopupApi.DemoApiTargets.{(local ? "Local" : "Dev")}.BaseUrl에 넣으세요.");
                ApiBaseUrlText.Focus();
                return;
            }
            ShowApiInputError(ApiTargetHintText, null);
            AppendLog($"[연결] {label} 주소로 입력을 바꿨습니다({baseUrl}). '연결 적용' 또는 '팝업 조회' 때 적용됩니다.");
        }

        /* 주소를 직접 입력하면 "주소가 설정에 없습니다" 안내를 숨긴다. */
        private void ApiBaseUrlText_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ApiTargetHintText != null && ApiTargetHintText.Visibility == Visibility.Visible && ApiBaseUrlText.Text.Trim().Length > 0)
            {
                ApiTargetHintText.Visibility = Visibility.Collapsed;
            }
        }

        private string SelectedAuthMode => (ApiAuthModeCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "LOGIN";

        private void ApiAuthModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyAuthModeVisibility();

        /* 입력 모드는 로그인 요청 JSON, SSO 프로세스 모드는 고정 SSO 주소만 보여 준다. SSO 모드에서 입력 JSON은 인증에 쓰지 않는다. */
        private void ApplyAuthModeVisibility()
        {
            if (ApiLoginPanel == null || ApiSsoPanel == null) return;   // XAML 로드 중
            ApiLoginPanel.Visibility = SelectedAuthMode == "LOGIN" ? Visibility.Visible : Visibility.Collapsed;
            ApiSsoPanel.Visibility = SelectedAuthMode == "SSO" ? Visibility.Visible : Visibility.Collapsed;
            if (ApiStepText != null) RenderApiSteps();
        }

        private void ApiRevealSecretsCheck_Changed(object sender, RoutedEventArgs e) => ResultLogList_SelectionChanged(sender, null!);

        /*
         * POL-14-02 : Demo 모드 (TODO51 장애 주입, 2026-11-30)
         * ■ 장애 주입 선택 변경 — 다음 요청부터 참고 서버 시나리오 헤더로 보낸다(이미 보낸 요청은 바꾸지 않음).
         * 머리글에 현재 값을 보여 접혀 있어도 주입 중인지 알 수 있게 하고, 로그에 바뀐 값을 남긴다.
         */
        private void ApiFault_Changed(object sender, RoutedEventArgs e)
        {
            if (ApiFaultQueryCombo == null || ApiFaultResultCombo == null || ApiFaultOmitCodeCheck == null || ApiFaultExpander == null) return;   // XAML 로드 중
            static string? Tag(ComboBox combo) => (combo.SelectedItem as ComboBoxItem)?.Tag as string is { Length: > 0 } tag ? tag : null;
            DemoFaultSelection fault = new(Tag(ApiFaultQueryCombo), Tag(ApiFaultResultCombo), ApiFaultOmitCodeCheck.IsChecked == true);
            Volatile.Write(ref _fault, fault);
            ApiFaultExpander.Header = new TextBlock
            {
                Text = "장애 주입: " + fault.Describe(),
                Foreground = fault.IsActive ? System.Windows.Media.Brushes.Firebrick : System.Windows.SystemColors.ControlTextBrush,
                FontWeight = fault.IsActive ? FontWeights.SemiBold : FontWeights.Normal
            };
            if (IsApiDemo) AppendLog($"[장애 주입] {fault.Describe()} — 다음 요청부터 참고 서버 시나리오 헤더(X-Reference-*)로 보냅니다.");
        }

        private async void ApiApplyButton_Click(object sender, RoutedEventArgs e)
            => await RunApiAsync(() => Task.FromResult(EnsureApiConnection(forceLog: true)));

        private async void ApiQueryButton_Click(object sender, RoutedEventArgs e) => await QueryApiAsync();

        private async void ApiLoginButton_Click(object sender, RoutedEventArgs e)
        {
            await RunApiAsync(async () =>
            {
                if (!EnsureApiConnection(forceLog: false) || _apiAuth is not { } auth) return;
                try
                {
                    WpfLoginResponseDto login = await auth.LoginNowAsync();
                    if (auth.LastSsoUser is { } user) AppendLog($"[SSO] 사용자 확인 · MAIN_USER_ID={user.LogonId} · MAIN_USER_CLASSI_CODE={user.ClassCode}");
                    AppendLog($"[로그인] 성공 · tokenType={login.TokenType} · 토큰 {login.AccessToken.Length}자(메모리 보관)"
                              + (login.ExpiresAt == default ? string.Empty : $" · expiresAt={login.ExpiresAt.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz}"));
                    ApiConnectionExpander.IsExpanded = false;
                }
                catch (Exception exception)
                {
                    LogApiError("로그인", exception);
                }
            });
        }

        private async void ApiFlushButton_Click(object sender, RoutedEventArgs e)
        {
            await RunApiAsync(async () =>
            {
                if (!EnsureApiConnection(forceLog: false)) return;
                await FlushApiResultsAsync(_apiQueue!, "재전송");
            });
        }

        /// <summary>
        /// POL-12-02 : 현행 임시 복구
        /// ■ API Demo 단건 조회 1회 — in : 없음(화면 입력값 사용) · out: Task(결과·오류는 로그에 기록)
        /// 단건 조회 1회. 호출 중·표시 중에는 중복 조회하지 않는다. 미전송 결과가 남으면 일반 실행과 같이 조회하지 않는다.
        /// </summary>
        internal async Task QueryApiAsync()
        {
            if (!IsApiDemo) return;
            if (IsApiBusy)
            {
                AppendLog("[조회] 호출 중이라 요청을 무시했습니다.");
                return;
            }
            if (_popupManager.HasOpenPopups)
            {
                MessageBox.Show(this, "표시 중인 팝업을 먼저 닫아 주세요. 닫힌 뒤 결과를 보내고 다음 조회는 버튼으로 실행합니다.",
                    "API Demo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!TryParseJsonObject(ApiQueryBodyText.Text, "단건 조회 요청 JSON", ApiQueryErrorText, out JsonElement body))
            {
                ApiQueryExpander.IsExpanded = true;   // 접혀 있어도 오류 위치가 보이게 펼친다.
                return;
            }

            await RunApiAsync(async () =>
            {
                if (!EnsureApiConnection(forceLog: false)) return;
                PopupApiService service = _apiService!;
                PopupResultQueue queue = _apiQueue!;

                // 일반 실행(MainWindow)과 같이 미전송 결과를 먼저 보낸다. 남으면 조회하지 않는다(미전송 결과 우선).
                ResultFlushOutcome flushed = await FlushApiResultsAsync(queue, "조회 전");
                if (flushed.Blocked)
                {
                    AppendLog("[조회] 미전송 결과가 남아 조회하지 않았습니다. '미전송 결과 재전송'으로 같은 resultId를 다시 보내세요.");
                    return;
                }

                SetApiStep("표시", '○');
                SetApiStep("결과 전송", '○');
                WpfNextPopupResponseDto response;
                try
                {
                    response = await service.GetNextPopupAsync(body);
                }
                catch (Exception exception)
                {
                    LogApiError("단건 조회", exception);
                    await SendQueryErrorResultAsync(queue, exception, null);
                    return;
                }

                _lastPollingIntervalSeconds = response.PollingIntervalSeconds;
                if (response.Popup == null)
                {
                    AppendLog($"[조회] popup=null — 표시 대상 없음(정상) · pollingIntervalSeconds={response.PollingIntervalSeconds} (수동 모드, 타이머 미시작)");
                    SetApiStep("표시", '-');
                    SetApiStep("결과 전송", '-');
                    return;
                }
                AppendLog($"[조회] {response.Popup.PopupId} · {response.Popup.PopupType} · deliveryId={response.Popup.DeliveryId} · "
                          + $"pollingIntervalSeconds={response.PollingIntervalSeconds} (수동 모드, 타이머 미시작)");

                // 팝업 생성·표시 실패는 HTTP·응답 해석 오류와 구분해 기록한다.
                try
                {
                    PopupOptions options = _popupService.CreatePopupOptions(new List<PopupResponseDto> { response.Popup }).Single();
                    // 일반 실행과 같은 결과 훅. 결과는 이 연결의 큐에 저장되고, 창이 닫히면 그 큐를 전송한다.
                    options.EnqueueResult = queue.Enqueue;
                    options.RetainResultForExit = queue.RetainForExit;
                    options.FlushResultsInBackground = () => _ = OnApiPopupClosedAsync(queue);
                    _popupManager.Show(options);
                    SetApiStep("표시", '✓');
                }
                catch (Exception exception)
                {
                    SetApiStep("표시", '✕');
                    _lastApiFailure = "팝업 생성";
                    AppendLog($"[오류] 팝업 생성 — 응답은 정상 수신했지만 WPF 팝업을 만들지 못했습니다: {exception.GetType().Name}: {exception.Message}");
                    await SendQueryErrorResultAsync(queue, exception, response);
                }
            });
        }

        /*
         * POL-12-04 : 통합 복구 주기 (TODO45 장애 결과 · TODO51 API Demo, 2026-11-30)
         * ■ API Demo 장애 결과 적재·전송
         * - in : queue(이 연결의 결과 큐) · exception(조회·표시 단계 예외) · response(역직렬화까지 성공한 조회 응답, 없으면 null)
         * - out: Task(적재·전송 결과는 로그에 기록)
         * - 일반 실행(MainWindow)과 같은 판정(PopupErrorResult.FromQueryFailure)으로 장애 결과 대상일 때만 만든다.
         *   resultType 없이 resultCode=400·resultDesc(UTF-8 1,000 Byte 이하)·확보한 deliveryId/popupId만 담는다.
         *   전송 실패 시 같은 resultId·본문으로 보관되고 '미전송 결과 재전송'·다음 조회 전 재전송으로 보낸다(기존 큐 규칙).
         */
        private async Task SendQueryErrorResultAsync(PopupResultQueue queue, Exception exception, WpfNextPopupResponseDto? response)
        {
            WpfResultItemDto? errorResult = PopupErrorResult.FromQueryFailure(exception, response);
            if (errorResult == null) return;
            queue.Enqueue(errorResult);
            AppendLog($"[장애 결과] resultCode={errorResult.ResultCode} · deliveryId={errorResult.DeliveryId ?? "(없음)"} · popupId={errorResult.PopupId ?? "(없음)"}"
                      + $" · resultId={errorResult.ResultId} — {errorResult.ResultDesc}");
            await FlushApiResultsAsync(queue, "장애 결과");
        }

        /// <summary>POL-09-03 : 저장 응답 — 창이 닫히면(결과는 이미 큐에 저장됨) 실제 결과 API로 보내고 nextStatus를 보여 준다. 다음 조회는 하지 않는다.</summary>
        private async Task OnApiPopupClosedAsync(PopupResultQueue queue)
        {
            _apiBusyCount++;
            _lastApiFailure = null;
            SetRunState("결과 전송 중…");
            UpdateApiControls();
            try
            {
                ResultFlushOutcome outcome = await FlushApiResultsAsync(queue, "닫힘 후");
                if (!outcome.Blocked && outcome.LastSaved != null)
                {
                    AppendLog($"[결과] nextStatus={outcome.LastSaved.NextStatus ?? "(없음)"} — 다음 조회는 '팝업 조회' 버튼으로 실행합니다(수동 모드).");
                }
            }
            finally
            {
                _apiBusyCount--;
                UpdateApiControls();
                UpdateApiState();
                SetApiIdleState();
            }
        }

        /// <summary>결과 큐를 전송하고 요약을 남긴다. 426은 기록 후 Blocked로 돌려준다(큐는 전송 중단, 항목 보관).</summary>
        private async Task<ResultFlushOutcome> FlushApiResultsAsync(PopupResultQueue queue, string stage)
        {
            int before = queue.CountPending();
            ResultFlushOutcome outcome;
            try
            {
                outcome = await queue.FlushAsync();
            }
            catch (WpfClientVersionException exception)
            {
                LogApiError($"결과 전송({stage})", exception);
                return new ResultFlushOutcome(true, null);
            }
            int after = queue.CountPending();
            if (outcome.LastSaved != null) _lastNextStatus = outcome.LastSaved.NextStatus;
            if (before == 0 && after == 0 && outcome.LastSaved == null && !outcome.Blocked) return outcome;   // 보낼 것이 없었다.
            AppendLog($"[결과 전송 · {stage}] 보관 {Describe(before)} → {Describe(after)}"
                      + (outcome.LastSaved is { } saved ? $" · 마지막 저장 {saved.Status} nextStatus={saved.NextStatus ?? "(없음)"}" : string.Empty)
                      + (outcome.Blocked ? " · 미종결 결과 있음(보관, 같은 resultId로 재전송 가능)" : string.Empty));
            if (outcome.Blocked) _lastApiFailure = $"결과 전송({stage}) — 미종결 결과 보관";
            return outcome;
        }

        /*
         * 입력한 연결 값이 바뀌었으면 API 서비스·인증 공급자·결과 큐를 새로 만든다. 같으면 그대로 쓴다.
         * 현재 연결에 미전송 결과가 있으면 확인을 받는다(결과 큐는 메모리 전용이라 바꾸면 그 결과는 버리고 다른 연결로 보내지 않는다).
         */
        private bool EnsureApiConnection(bool forceLog)
        {
            if (_apiHttpClient == null) return false;
            ShowApiInputError(ApiInputErrorText, null);
            if (_popupManager.HasOpenPopups)
            {
                AppendLog("[연결] 표시 중인 팝업이 있어 연결을 바꾸지 않았습니다.");
                return _apiService != null;
            }

            string baseUrl = ApiBaseUrlText.Text.Trim().TrimEnd('/');
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return RejectConnectionInput("Base URL은 http:// 또는 https://로 시작하는 절대 주소여야 합니다.", ApiBaseUrlText);
            }
            string mode = SelectedAuthMode;
            string loginPath = ApiLoginPathText.Text.Trim();
            string identity;
            JsonElement loginBody = default;
            string ssoUrl = string.Empty;
            switch (mode)
            {
                case "LOGIN":
                    if (!TryParseJsonObject(ApiLoginBodyText.Text, "로그인 요청 JSON", ApiInputErrorText, out loginBody)) { ApiConnectionExpander.IsExpanded = true; SetApiStep("연결", '✕'); return false; }
                    identity = loginPath + "\n" + loginBody.GetRawText();
                    break;
                default:
                    // SSO 프로세스 모드: SSO 주소는 appsettings 고정. 사용자는 SSO 응답으로 정해지므로 연결 대상은 SSO 주소·로그인 경로다.
                    ssoUrl = _apiSettings?.AuthSsoUrl.Trim() ?? string.Empty;
                    if (!Uri.TryCreate(ssoUrl, UriKind.Absolute, out Uri? ssoUri) || (ssoUri.Scheme != Uri.UriSchemeHttp && ssoUri.Scheme != Uri.UriSchemeHttps))
                        return RejectConnectionInput("SSO 프로세스 모드에는 appsettings PopupApi.Auth.SsoUrl(http/https 절대 주소)이 필요합니다.", null);
                    identity = loginPath + "\nSSO\n" + ssoUrl;
                    break;
            }

            string key = ComputeConnectionKey(baseUrl, mode, identity);
            if (key == _apiConnectionKey && _apiService != null)
            {
                if (forceLog) AppendLog("[연결] 입력값이 같아 현재 연결을 유지합니다.");
                return true;
            }

            if (_apiQueue != null)
            {
                int pending = _apiQueue.CountPending();
                if (pending != 0
                    && MessageBox.Show(this,
                        $"현재 연결에 미전송 결과 {Describe(pending)}이 있습니다.\n\n결과 큐는 메모리에만 있어 연결을 바꾸면 " +
                        "이 결과는 버려집니다. 다른 연결로는 보내지 않습니다.\n\n연결을 바꿀까요?",
                        "API Demo 연결 변경", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                {
                    AppendLog("[연결] 변경을 취소했습니다(현재 연결 유지).");
                    return false;
                }
                _apiQueue.StopTransmission();
                _apiService?.StopRequests();
            }

            DemoApiAuthHeaderProvider auth;
            try
            {
                auth = mode switch
                {
                    "LOGIN" => DemoApiAuthHeaderProvider.ForLogin(new WpfLoginClient(baseUrl, loginPath, _apiHttpClient), loginBody),
                    _ => DemoApiAuthHeaderProvider.ForSso(new SsoClient(ssoUrl, NewRecorder), new WpfLoginClient(baseUrl, loginPath, _apiHttpClient))
                };
            }
            catch (ArgumentException exception)
            {
                return RejectConnectionInput(exception.Message, null);
            }

            _apiAuth = auth;
            _apiService = new PopupApiService(baseUrl, auth, null, _apiHttpClient);
            _apiQueue = new PopupResultQueue(_apiService);
            _apiConnectionKey = key;
            _apiLoginPath = loginPath;
            // 다른 서버로 바뀌면 참고 서버 응답을 받기 전까지 장애 주입을 숨긴다(같은 주소에서 인증 대상만 바꾸면 유지).
            if (_referenceServerBaseUrl == null || !SameBaseUrl(baseUrl, _referenceServerBaseUrl)) SetReferenceServerConnected(false);
            _apiAuthModeLabel = mode == "LOGIN" ? "입력 모드 로그인 토큰" : "SSO 프로세스 로그인 토큰";
            _apiStepStates.Clear();
            _apiLastHttp = "-";
            SetApiStep("연결", '✓');
            _lastNextStatus = null;
            _lastPollingIntervalSeconds = null;
            ApiConnectionExpander.IsExpanded = false;   // POL-14-02 : Demo 모드 — 적용한 연결은 요약만 남기고 접는다
            AppendLog($"--- 연결 적용: {baseUrl} · {_apiAuthModeLabel}"
                      + $" · 이 연결의 미전송 {Describe(_apiQueue.CountPending())} ---");
            UpdateApiState();
            return true;
        }

        /// <summary>■ 연결 키 계산 — in : baseUrl·mode·identity(string) · out: string SHA-256 소문자 16진수.
        /// Base URL·인증 방식·인증 대상 조합의 해시. 토큰 원문은 남기지 않고 연결 변경 판단에만 쓴다.</summary>
        internal static string ComputeConnectionKey(string baseUrl, string mode, string identity)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(
                $"{baseUrl.Trim().TrimEnd('/').ToLowerInvariant()}\n{mode}\n{identity}"));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private async Task RunApiAsync(Func<Task> action)
        {
            if (IsApiBusy) return;
            _apiBusyCount++;
            _lastApiFailure = null;
            SetRunState("요청 중…");
            UpdateApiControls();
            try
            {
                await action();
            }
            catch (Exception exception)
            {
                LogApiError("API Demo", exception);
            }
            finally
            {
                _apiBusyCount--;
                UpdateApiControls();
                UpdateApiState();
                SetApiIdleState();
            }
        }

        /* POL-14-02 : Demo 모드 — 요청이 끝난 뒤 상태: 실패 > 팝업 표시 중 > 대기 */
        private string? _lastApiFailure;
        private void SetApiIdleState()
        {
            if (_lastApiFailure != null) SetRunState("실패 · " + _lastApiFailure, failed: true);
            else if (_popupManager.HasOpenPopups) SetRunState("팝업 표시 중 — 닫으면 결과를 전송합니다(다음 조회는 버튼으로)");
            else SetRunState("대기");
        }

        /*
         * 실패 단계를 구분해 남긴다. HTTP 오류(상태 코드)·통신 실패·시간 초과·버전 차단(426)·
         * 응답 해석 실패(빈 응답 / 잘못된 JSON / 응답 구조 불일치)는 팝업 생성 오류와 다른 줄로 보인다.
         */
        private void LogApiError(string stage, Exception exception)
        {
            string detail = exception switch
            {
                WpfClientVersionException version =>
                    $"클라이언트 버전 차단(426) — {version.UserMessage} 결과 전송을 멈췄습니다(항목 보관, 연결을 다시 적용하면 재개).",
                DemoSsoException sso => sso.Message,
                WpfLoginFailedException failed => "로그인 실패 — " + failed.Message,
                HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } http =>
                    $"인증 실패(401){(_apiAuth?.UsesSso == true ? " — 확인한 SSO 사용자로 재로그인 1회 후에도 실패" : " — 재로그인 1회 후에도 실패")}: {http.Message}",
                HttpRequestException { StatusCode: HttpStatusCode.Forbidden } http when http.Message.Contains("E4030", StringComparison.Ordinal) =>
                    $"HTTP 오류 403: 로그인은 됐지만 이 계정이 활성 팝업 사용자가 아닙니다. {http.Message}",
                HttpRequestException { StatusCode: { } status } http => $"HTTP 오류 {(int)status}: {http.Message}",
                HttpRequestException http => $"통신 실패(응답 없음): {http.Message}",
                WpfResponseFormatException format => ResponseParseFailure(format.InnerException ?? format),
                JsonException json => ResponseParseFailure(json),
                OperationCanceledException => "시간 초과(10초) 또는 취소 — 응답을 받지 못했습니다.",
                _ => $"{exception.GetType().Name}: {exception.Message}"
            };
            AppendLog($"[오류] {stage} — {detail}");
            _lastApiFailure = stage;
            if (exception is WpfLoginFailedException)
            {
                SetApiStep("로그인", '✕');
                ApiConnectionExpander.IsExpanded = true;   // 로그인 입력을 바로 고칠 수 있게 펼친다.
            }
            else if (exception is DemoSsoException)
            {
                SetApiStep("SSO", '✕');
                ApiConnectionExpander.IsExpanded = true;
            }
        }

        private string ResponseParseFailure(Exception exception)
        {
            HttpExchangeRecord? last = Volatile.Read(ref _lastExchange);
            string kind = last == null ? "UNKNOWN" : HttpExchangeRecord.BodyKind(last.ResponseBody, last.StatusCode);
            return kind switch
            {
                "EMPTY" => "응답 해석 실패 — 빈 응답 본문",
                "INVALID_JSON" => "응답 해석 실패 — 잘못된 JSON: " + exception.Message,
                _ => "응답 해석 실패 — JSON 구조가 계약 DTO와 맞지 않음: " + exception.Message
            };
        }

        /// <summary>POL-14-02 : Demo 모드 — in : url(string) · out: string 로그 구분.
        /// 로그 구분: 조회·결과 저장·로그인을 경로로 나눈다(그 밖은 HTTP).
        /// 로그인은 현재 연결의 LoginPath(loginPath)와 경로 끝을 비교하고, 경로를 모를 때만 '/auth/' 포함으로 판단한다.</summary>
        internal static string HttpCategory(string url, string? loginPath = null)
        {
            string path = Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ? uri.AbsolutePath.TrimEnd('/') : url;
            if (path.EndsWith(PopupApiService.ResultPath, StringComparison.OrdinalIgnoreCase)) return "[결과]";
            if (path.EndsWith(PopupApiService.QueryPath, StringComparison.OrdinalIgnoreCase)) return "[조회]";
            string login = (loginPath ?? string.Empty).Trim().TrimEnd('/');
            if (login.Length > 0 && path.EndsWith(login.StartsWith('/') ? login : "/" + login, StringComparison.OrdinalIgnoreCase)) return "[로그인]";
            if (path.Contains("/auth/", StringComparison.OrdinalIgnoreCase)) return "[로그인]";
            return "[HTTP]";
        }

        /*
         * POL-14-02 : Demo 모드 (TODO51 장애 주입, 2026-11-30)
         * ■ 장애 주입 칸 표시 — 참고 서버 응답(X-Reference-Server)을 받으면 보이고, 다른 Base URL로 연결을 바꾸면 숨긴다.
         * 숨길 때 고른 장애를 '꺼짐'으로 되돌려 실서버 요청에 시나리오 헤더(X-Reference-*)가 붙지 않게 한다.
         */
        private void SetReferenceServerConnected(bool connected)
        {
            if (_referenceServerConnected == connected && ApiFaultExpander.Visibility == (connected ? Visibility.Visible : Visibility.Collapsed)) return;
            _referenceServerConnected = connected;
            _referenceServerBaseUrl = connected ? _apiService?.BaseUrl : null;
            ApiFaultExpander.Visibility = connected ? Visibility.Visible : Visibility.Collapsed;
            if (connected)
            {
                AppendLog("[장애 주입] 참고 서버(wpf-api-reference) 응답 확인 — '장애 주입' 칸을 표시합니다.");
                return;
            }
            ApiFaultExpander.IsExpanded = false;
            if (!ApiFault.IsActive) return;
            ApiFaultQueryCombo.SelectedIndex = 0;
            ApiFaultResultCombo.SelectedIndex = 0;
            ApiFaultOmitCodeCheck.IsChecked = false;
        }

        private static bool FromReferenceServer(HttpExchangeRecord record)
            => record.ResponseHeaders?.Any(h => h.Key.Equals(ReferenceServerHeader, StringComparison.OrdinalIgnoreCase)) == true;

        private void AppendHttpLog(HttpExchangeRecord record)
        {
            if (!_referenceServerConnected && FromReferenceServer(record) && _apiService != null
                && record.Url.StartsWith(_apiService.BaseUrl, StringComparison.OrdinalIgnoreCase))
                SetReferenceServerConnected(true);
            int index = ResultLogList.Items.Count;
            _httpDetails[index] = record;
            ApplyHttpStep(record);
            string category = IsSsoRequest(record.Url) ? "[SSO]" : HttpCategory(record.Url, _apiLoginPath);
            // POL-09-03 : 저장 응답 (TODO51) — 결과 저장은 HTTP 상태 옆에 업무 status를 따로 적는다(HTTP 200 ≠ 저장 성공).
            string business = record.IsResultRequest && record.StatusCode is >= 200 and < 300 ? " · 업무 " + record.ReadResultOutcome().Text : string.Empty;
            // TODO51 장애 주입 — 이 요청에 시나리오 헤더를 붙였으면 로그 줄에 표시한다.
            string injected = string.Join(",", record.RequestHeaders
                .Where(h => h.Key.Equals(DemoFaultHeaderHandler.QueryHeader, StringComparison.OrdinalIgnoreCase)
                            || h.Key.Equals(DemoFaultHeaderHandler.ResultHeader, StringComparison.OrdinalIgnoreCase)
                            || h.Key.Equals(DemoFaultHeaderHandler.OmitCodeHeader, StringComparison.OrdinalIgnoreCase))
                .Select(h => h.Key.Equals(DemoFaultHeaderHandler.OmitCodeHeader, StringComparison.OrdinalIgnoreCase) ? "code 생략" : h.Value));
            if (injected.Length > 0) injected = " · [주입 " + injected + "]";
            AppendLog($"[{record.StartedAt:HH:mm:ss}] {category} {record.Summary(_apiService?.BaseUrl ?? string.Empty)}{business}{injected}");
            ResultLogList.SelectedIndex = index;
            DetailTabs.SelectedIndex = 1;
        }

        /*
         * HTTP 기록으로 단계 상태를 갱신한다. 로그인 성공은 토큰 보관 여부(UpdateApiState)로 판단한다(폐쇄망 로그인은 실패도 200일 수 있다).
         * POL-14-02 : Demo 모드 (TODO51 HTTP 상태·업무 결과 분리, 2026-11-30)
         *   - 결과 전송: HTTP 2xx라도 업무 status가 ACCEPTED·DUPLICATE이고 resultId가 같을 때만 ✓. REJECTED·RETRYABLE_ERROR·INTERNAL_ERROR·잘못된 응답은 ✕.
         *   - 팝업 조회: HTTP 2xx이고 본문이 JSON일 때만 ✓(빈 본문·잘못된 JSON은 ✕). 구조·변환 오류는 '표시' 단계에서 ✕.
         *   - "최근 HTTP" 줄은 HTTP 상태와 업무 결과를 나눠 적는다.
         */
        private void ApplyHttpStep(HttpExchangeRecord record)
        {
            _apiLastHttp = (record.StatusCode?.ToString() ?? "응답 없음") + $" · {record.ElapsedMs}ms";
            bool success = record.StatusCode is >= 200 and < 300;
            string path = Uri.TryCreate(record.Url, UriKind.Absolute, out Uri? uri) ? uri.AbsolutePath : record.Url;
            if (IsSsoRequest(record.Url)) SetApiStep("SSO", success ? '✓' : '✕');
            else if (path.TrimEnd('/').EndsWith(PopupApiService.ResultPath, StringComparison.OrdinalIgnoreCase))
            {
                var (saved, text) = record.ReadResultOutcome();
                if (success) _apiLastHttp += " · 업무 " + text;
                SetApiStep("결과 전송", success && saved ? '✓' : '✕');
            }
            else if (path.TrimEnd('/').EndsWith(PopupApiService.QueryPath, StringComparison.OrdinalIgnoreCase))
                SetApiStep("팝업 조회", success && HttpExchangeRecord.BodyKind(record.ResponseBody, record.StatusCode) == "JSON" ? '✓' : '✕');
            else if (!success) SetApiStep("로그인", '✕');
            else RenderApiSteps();
        }

        private void SetApiStep(string step, char state)
        {
            _apiStepStates[step] = state;
            RenderApiSteps();
        }

        /* SSO 프로세스 모드 연결의 SSO GET 요청인지(쿼리 문자열 제외 주소 비교). */
        private bool IsSsoRequest(string url)
        {
            string sso = _apiSettings?.AuthSsoUrl.Trim() ?? string.Empty;
            if (sso.Length == 0 || !Uri.TryCreate(url, UriKind.Absolute, out Uri? actual) || !Uri.TryCreate(sso, UriKind.Absolute, out Uri? expected)) return false;
            return Uri.Compare(actual, expected, UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private void RenderApiSteps()
        {
            bool sso = SelectedAuthMode == "SSO";
            ApiStepText.Text = string.Join(" → ", ApiSteps.Where(step => sso || step != "SSO").Select(step => $"{(_apiStepStates.TryGetValue(step, out char state) ? state : '○')} {step}"))
                + $"\n최근 HTTP {_apiLastHttp}";
        }

        /* 입력 오류는 입력란 가까이에 표시하고 로그에도 남긴다. message=null이면 지운다. */
        private void ShowApiInputError(TextBlock target, string? message)
        {
            target.Text = message ?? string.Empty;
            target.Visibility = message == null ? Visibility.Collapsed : Visibility.Visible;
            if (message != null) AppendLog("[입력 오류] " + message);
        }

        private bool RejectConnectionInput(string message, Control? focus)
        {
            ApiConnectionExpander.IsExpanded = true;   // POL-14-02 : Demo 모드 — 연결 입력 오류는 설정을 펼쳐 보여 준다.
            ShowApiInputError(ApiInputErrorText, message);
            SetApiStep("연결", '✕');
            focus?.Focus();
            return false;
        }

        private bool TryParseJsonObject(string text, string label, TextBlock errorTarget, out JsonElement element)
        {
            element = default;
            ShowApiInputError(errorTarget, null);
            try
            {
                using JsonDocument document = JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    ShowApiInputError(errorTarget, $"{label}은 JSON 객체({{...}})여야 합니다.");
                    return false;
                }
                element = document.RootElement.Clone();
                return true;
            }
            catch (JsonException exception)
            {
                ShowApiInputError(errorTarget, $"{label} 형식이 잘못됐습니다(요청을 보내지 않음): {exception.Message}");
                return false;
            }
        }

        private void UpdateApiControls()
        {
            if (!IsApiDemo) return;
            bool idle = !IsApiBusy && !_popupManager.HasOpenPopups;
            ApiApplyButton.IsEnabled = ApiLoginButton.IsEnabled = ApiQueryButton.IsEnabled = ApiFlushButton.IsEnabled = idle;
        }

        private void UpdateApiState()
        {
            if (!IsApiDemo) return;
            if (_apiService == null || _apiQueue == null)
            {
                ServerStateText.Text = "연결 미적용 · 수동 모드(자동 폴링 OFF)";
                ApiConnectionSummaryText.Text = "연결 미적용 · 아래 설정을 입력하고 '연결 적용' 또는 '팝업 조회'를 누르세요.";
                RenderApiSteps();
                return;
            }
            string token = _apiAuth == null ? string.Empty : (_apiAuth.HasAuthorization ? " (토큰 보관)" : " (토큰 없음)");
            // POL-14-02 : Demo 모드 — 현재 대상 환경·인증 상태 요약(토큰 값은 표시하지 않음)
            if (_apiAuth != null)
            {
                if (_apiAuth.HasAuthorization) { _apiStepStates["로그인"] = '✓'; _apiStepStates["인증 준비"] = '✓'; }
                else _apiStepStates["인증 준비"] = '○';
            }
            RenderApiSteps();
            ApiConnectionSummaryText.Text = $"대상 {_apiService.BaseUrl}\n인증 {_apiAuthModeLabel}{token}"
                + $"\n미전송 {Describe(_apiQueue.CountPending())}";
            ServerStateText.Text = $"{_apiService.BaseUrl} · {_apiAuthModeLabel}{token} · 미전송 {Describe(_apiQueue.CountPending())}"
                + $" · nextStatus {_lastNextStatus ?? "-"} · pollingIntervalSeconds {_lastPollingIntervalSeconds?.ToString() ?? "-"}(미사용)";
            UpdateApiControls();
        }

        private static string Describe(int count) => $"{count}건";
    }
}
