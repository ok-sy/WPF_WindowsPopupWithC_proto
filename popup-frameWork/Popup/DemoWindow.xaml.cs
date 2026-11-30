using Popup.Dtos;
using Popup.Managers;
using Popup.Models;
using Popup.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace Popup
{
    /// <summary>
    /// POL-14-02 : Demo 모드
    /// ■ Demo Mode 화면 — Java API·DB 없이 샘플 팝업과 결과 전송 흐름을 확인한다.
    ///
    /// [Demo Mode — 결과 항목 1건 전송 흐름 재현]
    ///   실제 모드와 같은 PopupResultQueue·PopupResultBuilder·PopupManager를 쓰고, 서버만
    ///   <see cref="DemoPopupGateway"/>(인메모리)로 바꾼다. 팝업이 닫힐 때 만들어지는 결과 항목과
    ///   "서버" 응답을 오른쪽 로그에 JSON으로 보여 주므로 실제 전송 본문을 그대로 검토할 수 있다.
    ///   결과 큐 파일은 실제 모드와 섞이지 않도록 임시 폴더의 demo 전용 파일을 쓴다.
    ///
    /// [API Demo] -Demo -Api로 시작하면 같은 창에서 인메모리 서버 대신 실제 개발계/검증계 API를 수동 호출한다
    ///   (DemoWindow.Api.cs). 인메모리 전용 조작(샘플·옵션·상태 초기화·인증 테스트)은 숨긴다.
    /// </summary>
    public partial class DemoWindow : Window
    {
        // 화면 표시·복사용. 기본 인코더는 한글 등 비 ASCII를 \uXXXX로 이스케이프하므로 원문 그대로 쓴다.
        // TextBox에만 표시하고 HTML/스크립트에 넣지 않으므로 완화된 이스케이프를 사용한다.
        private static readonly JsonSerializerOptions DisplayJsonOptions = new()
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static readonly JsonSerializerOptions LogJsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        private readonly PopupManager _popupManager;
        private readonly PopupService _popupService;
        private readonly DemoPopupGateway _gateway;
        private readonly PopupResultQueue _resultQueue;
        private readonly Dictionary<int, (string Request, string Response)> _resultDetails = new();
        private bool _isLoading;
        private const string EmptyScoreText = "퀴즈 완료 후 점수와 통과 여부가 표시됩니다.";
        private const string EmptyDetailText = "로그를 선택하면 요청·응답 원문을 확인하고 복사할 수 있습니다.";

        /*
         * ■ Demo 화면 생성
         * - in : apiDemoSettings(PopupClientSettings?) -Demo -Api일 때 API Demo 설정, null이면 인메모리 Demo
         * - out: 없음(인메모리 게이트웨이·demo 전용 결과 큐 준비)
         */
        public DemoWindow(PopupClientSettings? apiDemoSettings = null)
        {
            InitializeComponent();
            _popupManager = new PopupManager(this);
            _popupService = new PopupService();
            _gateway = new DemoPopupGateway();
            _gateway.ResultProcessed += Gateway_ResultProcessed;
            _resultQueue = new PopupResultQueue(_gateway);   // 메모리 전용(창을 닫으면 미전송 결과도 사라짐)
            InitializeDemoSettings();
            UpdateServerState();
            if (apiDemoSettings != null) InitializeApiDemo(apiDemoSettings);
            InitializeModeSwitch();
        }

        /// <summary>
        /// POL-14-02 : Demo 모드 — 트레이 "팝업 다시 조회". API Demo는 실제 단건 조회 경로(수동 조회와 같은 처리)로, 인메모리 Demo는 기존 샘플 실행으로 연결한다.
        /// </summary>
        public void RefreshFromTray()
        {
            if (IsApiDemo) _ = QueryApiAsync();
            else ShowDemoPopups();
        }

        private void OpenAllPopupsButton_Click(object sender, RoutedEventArgs e) => ShowDemoPopups();

        private void ResetServerButton_Click(object sender, RoutedEventArgs e)
        {
            _gateway.Reload();
            foreach (var popup in _configuredPopups.Values) _gateway.ConfigurePopup(popup);
            UpdateServerState();
            AppendLog("--- 서버 상태 초기화 (숨김·완료·유예·전달 건·영수증 삭제) ---");
        }

        private void ClearLogButton_Click(object sender, RoutedEventArgs e)
        {
            ResultLogList.Items.Clear();
            _resultDetails.Clear();
            _httpDetails.Clear();
            ShowResultDetails(null);
            QuizScoreText.Text = EmptyScoreText;
            QuizScoreBorder.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// POL-09-01 : 3 API 순서
        /// ■ 인메모리 Demo 실행 — in : popupType(string?) 샘플 유형 필터 · out: 없음
        /// 실제 모드의 MainWindow.LoadAndShowAvailablePopupsAsync와 같은 순서(단건 순차):
        /// 미전송 큐 flush → 1건 조회(숨김·완료·유예 제외, deliveryId 발급) → PopupOptions 변환 → 결과 훅 연결 → 표시
        /// → 닫힘 → 결과 전송 → nextStatus=AVAILABLE이면 같은 샘플 유형으로 다음 1건을 이어서 표시.
        /// </summary>
        public void ShowDemoPopups(string? popupType = null) => ShowNextDemoPopup(popupType, showEmptyMessage: true);

        /// <summary>POL-09-03 : 저장 응답 — 창이 닫히면 결과를 보내고 AVAILABLE이면 같은 유형의 다음 1건을 표시한다(EMPTY·거절·실패면 멈춤).</summary>
        private async void ContinueAfterResult(string? popupType)
        {
            SetRunState("결과 전송 중…");
            ResultFlushOutcome outcome = await _resultQueue.FlushAsync();
            UpdateServerState();
            SetRunState(outcome.Blocked ? "실패 · 미종결 결과가 남았습니다(다음 실행 때 다시 보냄)" : "대기", outcome.Blocked);
            if (!outcome.Blocked && string.Equals(outcome.LastSaved?.NextStatus, "AVAILABLE", StringComparison.OrdinalIgnoreCase))
                ShowNextDemoPopup(popupType, showEmptyMessage: false);
        }

        private async void ShowNextDemoPopup(string? popupType, bool showEmptyMessage)
        {
            if (_isLoading) return;
            try
            {
                if (_popupManager.HasOpenPopups)
                {
                    MessageBox.Show("표시 중인 팝업이 있습니다. 먼저 닫아 주세요.", "Demo Mode",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                _isLoading = true;
                SetRunState("조회 중…");
                await _resultQueue.FlushAsync();
                WpfNextPopupResponseDto response = await _gateway.GetNextPopupAsync(popupType);
                LogNextQuery(popupType, response);
                if (response.Popup == null)
                {
                    if (showEmptyMessage)
                    {
                        MessageBox.Show(
                            "표시할 팝업이 없습니다. (숨김·완료·재노출 유예 상태이면 '서버 상태 초기화'를 누르세요)",
                            "Demo Mode", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    _isLoading = false;
                    SetRunState("대기 · 표시할 팝업 없음");
                    return;
                }

                PopupOptions options = _popupService.CreatePopupOptions(new List<PopupResponseDto> { response.Popup }).Single();
                // POL-12-02 : 현행 임시 복구 — 운영 코드(MainWindow)와 같은 훅: 로컬 큐 저장 → 창 닫기 → 결과 전송 후 nextStatus에 따라 다음 1건
                options.EnqueueResult = _resultQueue.Enqueue;
                options.RetainResultForExit = _resultQueue.RetainForExit;
                options.FlushResultsInBackground = () => ContinueAfterResult(popupType);
                _popupManager.Show(options);
                _isLoading = false;
                SetRunState($"팝업 표시 중 · {response.Popup.PopupId} — 닫으면 결과를 전송합니다");
            }
            catch (Exception exception)
            {
                _isLoading = false;
                SetRunState("실패 · 팝업 생성 오류", failed: true);
                MessageBox.Show(
                    "Demo Mode 팝업을 만드는 중 오류가 발생했습니다.\n\n" + exception.Message,
                    "Demo Mode 오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void Gateway_ResultProcessed(object? sender, (WpfResultItemDto Item, WpfResultResponseDto Response) e)
        {
            Dispatcher.Invoke(() =>
            {
                string request = JsonSerializer.Serialize(e.Item, LogJsonOptions);
                string response = JsonSerializer.Serialize(e.Response, LogJsonOptions);
                int firstIndex = ResultLogList.Items.Count;
                _resultDetails[firstIndex] = (request, response);
                AppendLog($"[{DateTime.Now:HH:mm:ss}] [결과] {e.Item.ResultType,-13} {e.Item.PopupId} → {e.Response.Status}"
                          + (e.Response.Code != null ? $" {e.Response.Code}" : string.Empty)
                          + (e.Response.NextStatus != null ? $" · next {e.Response.NextStatus}" : string.Empty)
                          + (e.Item.Score is double logged ? $" · score {logged:0.##} · passed {e.Item.Passed?.ToString().ToLowerInvariant()}" : string.Empty));
                ResultLogList.SelectedIndex = firstIndex;
                if (e.Item.Score is double score)
                {
                    QuizScoreBorder.Visibility = Visibility.Visible;
                    QuizScoreText.Text = $"{e.Item.PopupId} · score: {score:0.##} · passed: {e.Item.Passed?.ToString().ToLowerInvariant()}";
                }
                UpdateServerState();
            });
        }

        /// <summary>
        /// 조회도 결과 전송처럼 로그 항목으로 남긴다. Header·Footer·폰트·content 등 서버가 내려주는
        /// 팝업 설정은 조회 응답에만 있으므로 응답 탭에서 확인·복사할 수 있게 한다.
        /// 요청은 실제 모드(PopupApiService)와 같은 POST /p/api/wpf/popups이며 본문은 {}다.
        /// Demo에는 인증 토큰이 없어 Authorization·X-Dev-User-Id 헤더는 기록하지 않는다.
        /// 샘플 유형 선택은 Demo 화면 전용 필터라 요청 JSON이 아니라 로그 줄에만 표시한다.
        /// </summary>
        private void LogNextQuery(string? popupType, WpfNextPopupResponseDto response)
        {
            string request = JsonSerializer.Serialize(new
            {
                method = "POST",
                url = PopupApiService.QueryPath,
                headers = new Dictionary<string, string> { [ClientVersion.HeaderName] = ClientVersion.Value },
                body = new { }
            });
            int index = ResultLogList.Items.Count;
            _resultDetails[index] = (request, JsonSerializer.Serialize(response, LogJsonOptions));
            string ids = response.Popup == null ? "표시할 팝업 없음" : $"{response.Popup.PopupId} ({response.Popup.DeliveryId})";
            AppendLog($"[{DateTime.Now:HH:mm:ss}] [조회]{(popupType == null ? string.Empty : $" ({popupType})")} → {ids}");
            ResultLogList.SelectedIndex = index;
            DetailTabs.SelectedIndex = 1;
        }

        private void ResultLogList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_httpDetails.TryGetValue(ResultLogList.SelectedIndex, out HttpExchangeRecord? record))
            {
                // POL-14-02 : Demo 모드 (TODO51 원문 표시) — 본문은 받은 문자열 그대로(토큰 값만 마스킹), 상태·헤더·시간은 위 메타데이터 칸.
                // 보기 전환(TODO51, 2026-11-30): 'HTTP 포함' 체크 = HTTP 원문(요청줄·헤더·빈 줄·본문 원문), 해제 = JSON(본문 들여쓰기).
                HttpViewFormat format = HttpIncludeCheck.IsChecked == false ? HttpViewFormat.Json : HttpViewFormat.Http;
                var (request, response) = record.ToDetailView(ApiRevealSecrets, format);
                ShowHttpDetails(request, response);
                CopyStatusText.Text = $"{HttpCategory(record.Url, _apiLoginPath)} {record.Summary(_apiService?.BaseUrl ?? string.Empty)}"
                    + (ApiRevealSecrets ? " · 토큰 평문 표시 중" : " · 토큰 가림")
                    + (format == HttpViewFormat.Http ? " · HTTP 포함(본문은 받은 그대로)" : " · HTTP 미포함 · JSON 보기(들여쓰기 표시)");
            }
            else if (_resultDetails.TryGetValue(ResultLogList.SelectedIndex, out var details))
                ShowResultDetails(details);
            else
                ShowResultDetails(null);
        }

        /* 로컬 샘플(HTTP 아님) 로그: 화면용 JSON을 들여쓰기해 보여 준다. 메타데이터 칸은 숨긴다. */
        private void HttpView_Changed(object sender, RoutedEventArgs e)
        {
            if (ResultLogList != null && RequestMetaText != null) ResultLogList_SelectionChanged(sender, null!);
        }

        private void ShowResultDetails((string Request, string Response)? details)
        {
            RequestMetaText.Visibility = ResponseMetaText.Visibility = HttpViewBar.Visibility = Visibility.Collapsed;
            RequestJsonText.Text = details.HasValue ? FormatJson(details.Value.Request) : string.Empty;
            ResponseJsonText.Text = details.HasValue ? FormatJson(details.Value.Response) : string.Empty;
            CopyRequestButton.IsEnabled = CopyResponseButton.IsEnabled = details.HasValue;
            CopyStatusText.Text = details.HasValue ? "선택한 결과 · 텍스트 선택과 Ctrl+C로도 복사할 수 있습니다." : EmptyDetailText;
        }

        /* API Demo HTTP 기록: 메타데이터 칸 + 본문 원문 칸. 본문이 비어도 복사 버튼은 메타데이터가 있으니 선택 표시만 바꾼다. */
        private void ShowHttpDetails(Popup.Services.HttpRawText request, Popup.Services.HttpRawText response)
        {
            RequestMetaText.Visibility = ResponseMetaText.Visibility = HttpViewBar.Visibility = Visibility.Visible;
            RequestMetaText.Text = request.Metadata;
            ResponseMetaText.Text = response.Metadata;
            RequestJsonText.Text = request.Body;
            ResponseJsonText.Text = response.Body;
            CopyRequestButton.IsEnabled = request.Body.Length > 0;
            CopyResponseButton.IsEnabled = response.Body.Length > 0;
        }

        private static string FormatJson(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(document.RootElement, DisplayJsonOptions);
        }

        private void CopyJsonButton_Click(object sender, RoutedEventArgs e)
        {
            bool isRequest = sender is Button { Tag: "REQUEST" };
            string json = isRequest ? RequestJsonText.Text : ResponseJsonText.Text;
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                Clipboard.SetText(json);
                CopyStatusText.Text = isRequest ? "요청 내용을 복사했습니다(지금 보기 형식)." : "응답 내용을 복사했습니다(지금 보기 형식).";
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                CopyStatusText.Text = "클립보드를 사용할 수 없습니다. 텍스트를 선택해 Ctrl+C로 다시 복사하세요.";
            }
        }

        private void AppendLog(string line)
        {
            ResultLogList.Items.Add(line);
            ResultLogList.ScrollIntoView(line);
        }

        /*
         * POL-14-02 : Demo 모드
         * 실행 상태 표시. 로컬 샘플은 조회 중·팝업 표시 중에 실행·초기화 버튼을 막는다(API는 UpdateApiControls).
         * 실패 상태는 다음 실행을 시작할 때까지 유지한다.
         */
        private void SetRunState(string text, bool failed = false)
        {
            RunStateText.Text = text;
            RunStateText.Foreground = failed ? System.Windows.Media.Brushes.Firebrick
                : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x37, 0x41, 0x51));
            UpdateLocalControls();
        }

        private void UpdateLocalControls()
        {
            if (IsApiDemo) return;
            bool idle = !_isLoading && !_popupManager.HasOpenPopups;
            LocalRunButton.IsEnabled = LocalRunAllButton.IsEnabled = LocalResetStateButton.IsEnabled = idle;
        }

        private void UpdateServerState()
        {
            ServerStateText.Text = $"숨김 {_gateway.HiddenCount} · 완료 {_gateway.CompletedCount} · 유예 {_gateway.DeferredCount}";
        }
    }
}
