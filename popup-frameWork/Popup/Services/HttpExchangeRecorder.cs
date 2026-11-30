using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Popup.Services
{
    /// <summary>
    /// POL-14-02 : Demo 모드
    /// ■ HTTP 교환 기록 1건
    /// - in : 요청 시각·메서드·URL·헤더·본문, 응답 상태·헤더·본문, 소요 시간, 통신 오류
    /// - out: Summary(baseUrl) 한 줄 요약 · ToRawView(revealSecrets) 본문 원문 + 메타데이터 · ReadResultOutcome() 결과 저장 업무 판정
    /// - 실제로 주고받은 HTTP 요청·응답 1건. 값은 원문 그대로 두고, 화면 표시 때 <see cref="ToRawView"/>가 마스킹한다.
    /// StatusCode가 null이면 응답을 받지 못한 경우(연결 실패·시간 초과·취소)이며 Error에 원인이 있다.
    /// 원문은 HttpClient가 읽은 문자열 기준이다(압축 해제·문자 디코딩 뒤, 패킷 바이트 보장 아님).
    /// </summary>
    public sealed record HttpExchangeRecord(
        DateTimeOffset StartedAt,
        string Method,
        string Url,
        IReadOnlyList<KeyValuePair<string, string>> RequestHeaders,
        string? RequestBody,
        int? StatusCode,
        string? ReasonPhrase,
        string? ResponseBody,
        long ElapsedMs,
        string? Error,
        IReadOnlyList<KeyValuePair<string, string>>? ResponseHeaders = null)
    {
        /* 마스킹 대상. 헤더는 이름(로그인 토큰 응답 헤더 x-custom-authorization 포함), 본문은 JSON 문자열 속성 이름(대소문자 무시)으로 찾는다. */
        private static readonly HashSet<string> SecretHeaders = new(StringComparer.OrdinalIgnoreCase) { "Authorization", "x-custom-authorization" };
        private static readonly Regex SecretPropertyPattern = new(
            @"(""(?:accessToken|refreshToken)""\s*:\s*"")((?:[^""\\]|\\.)*)("")",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>결과 저장 응답 status 허용 값(계약서). 숫자 200 등 그 밖의 값은 잘못된 응답이다.</summary>
        private static readonly HashSet<string> ResultStatuses = new(StringComparer.Ordinal)
            { "ACCEPTED", "DUPLICATE", "REJECTED", "RETRYABLE_ERROR", "INTERNAL_ERROR" };

        /// <summary>목록 한 줄 요약. 예: "POST /p/api/wpf/popups → 200 (35 ms)"</summary>
        public string Summary(string baseUrl)
        {
            string path = !string.IsNullOrEmpty(baseUrl) && Url.StartsWith(baseUrl, StringComparison.OrdinalIgnoreCase)
                ? Url[baseUrl.Length..] : Url;
            string outcome = StatusCode is int status ? $"{status} {ReasonPhrase}".Trim() : "응답 없음 — " + Error;
            return $"{Method} {path} → {outcome} ({ElapsedMs} ms)";
        }

        /*
         * POL-14-02 : Demo 모드 (TODO51 원문 표시, 2026-11-30)
         * ■ 요청·응답 원문 보기
         * - in : revealSecrets(false = 인증 헤더·토큰 값 가림)
         * - out: 요청·응답 각각 HttpRawText(Metadata 메서드·URL·상태·헤더·시간·오류·본문 종류·업무 status, Body 본문 원문)
         * - 본문은 파싱·재직렬화·들여쓰기·wrapper 없이 받은 문자열 그대로다. 공백·줄바꿈·키 순서·null·HTML·깨진 JSON도 그대로 보인다.
         *   예외는 마스킹뿐이다: accessToken·refreshToken 문자열 값만 같은 자리에서 바꾸고 메타데이터에 "원문과 다름"을 적는다.
         * - 본문 없음(Content 미전송)·빈 본문(0자)·응답 없음을 메타데이터에서 구분한다.
         */
        public (HttpRawText Request, HttpRawText Response) ToRawView(bool revealSecrets)
        {
            var (requestBody, requestMasked) = MaskBody(RequestBody, revealSecrets);
            StringBuilder request = new();
            request.AppendLine($"{Method} {Url}");
            request.AppendLine($"시각 {StartedAt:yyyy-MM-dd HH:mm:ss.fff zzz}");
            AppendHeaders(request, "요청 헤더", RequestHeaders, revealSecrets);
            request.Append("본문 ").Append(RequestBody == null ? "없음(전송하지 않음)" : DescribeLength(RequestBody));
            AppendMaskNote(request, requestMasked);

            var (responseBody, responseMasked) = MaskBody(ResponseBody, revealSecrets);
            StringBuilder response = new();
            if (StatusCode is int status)
            {
                response.AppendLine($"HTTP {status} {ReasonPhrase}".TrimEnd() + $" · {ElapsedMs} ms");
                if (ResponseHeaders != null) AppendHeaders(response, "응답 헤더", ResponseHeaders, revealSecrets);
                response.Append("본문 ").Append(DescribeLength(ResponseBody ?? string.Empty)).Append(" · 종류 ").Append(BodyKind(ResponseBody, StatusCode));
                if (IsResultRequest) response.AppendLine().Append("업무 결과 ").Append(ReadResultOutcome().Text);
            }
            else
            {
                response.Append($"응답 없음 — {Error} · {ElapsedMs} ms");
            }
            AppendMaskNote(response, responseMasked);
            return (new HttpRawText(request.ToString(), requestBody ?? string.Empty),
                    new HttpRawText(response.ToString(), responseBody ?? string.Empty));
        }

        /// <summary>결과 저장 요청(…/popups/results)인지.</summary>
        public bool IsResultRequest
            => (Uri.TryCreate(Url, UriKind.Absolute, out Uri? uri) ? uri.AbsolutePath : Url).TrimEnd('/')
                .EndsWith("/popups/results", StringComparison.OrdinalIgnoreCase);

        /*
         * POL-09-03 : 저장 응답 (TODO51 HTTP 상태·업무 status 분리, 2026-11-30)
         * ■ 결과 저장 응답의 업무 판정(화면 표시용)
         * - in : 없음(이 기록의 요청 resultId·응답 상태·본문)
         * - out: Saved(ACCEPTED·DUPLICATE이고 resultId가 요청과 같음) · Text(표시 문구)
         * - HTTP 200은 통신 성공일 뿐 저장 성공이 아니다. status 필수·허용 값·문자열, resultId 필수·요청과 같음을 본다.
         *   code·message는 선택이라 없어도 status대로 판정한다. 큐의 실제 종결·재전송 판정은 PopupResultQueue가 한다.
         */
        public (bool Saved, string Text) ReadResultOutcome()
        {
            if (StatusCode is not int status) return (false, "확인 불가 — 응답 없음");
            if (status is < 200 or >= 300) return (false, $"확인 불가 — HTTP {status}");
            if (string.IsNullOrWhiteSpace(ResponseBody)) return (false, "잘못된 응답 — 빈 본문");
            try
            {
                using JsonDocument document = JsonDocument.Parse(ResponseBody);
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object) return (false, "잘못된 응답 — JSON 객체 아님");
                if (!root.TryGetProperty("status", out JsonElement statusElement)) return (false, "잘못된 응답 — status 없음");
                if (statusElement.ValueKind != JsonValueKind.String) return (false, $"잘못된 응답 — status {statusElement.GetRawText()}(문자열 아님)");
                string statusText = statusElement.GetString() ?? string.Empty;
                if (!ResultStatuses.Contains(statusText)) return (false, $"잘못된 응답 — 지원하지 않는 status {statusText}");
                string? responseId = ReadString(root, "resultId");
                string? requestId = ReadRequestResultId();
                if (string.IsNullOrEmpty(responseId)) return (false, $"잘못된 응답 — resultId 없음(status {statusText})");
                if (requestId != null && responseId != requestId) return (false, $"잘못된 응답 — resultId 불일치({responseId}, 요청 {requestId})");
                StringBuilder text = new(statusText);
                if (ReadString(root, "code") is { } code) text.Append(" · code ").Append(code);
                if (ReadString(root, "nextStatus") is { } next) text.Append(" · nextStatus ").Append(next);
                if (ReadString(root, "message") is { } message) text.Append(" · ").Append(message);
                return (statusText is "ACCEPTED" or "DUPLICATE", text.ToString());
            }
            catch (JsonException)
            {
                return (false, "잘못된 응답 — JSON 아님");
            }
        }

        private static string? ReadString(JsonElement element, string name)
            => element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

        private string? ReadRequestResultId()
        {
            if (string.IsNullOrWhiteSpace(RequestBody)) return null;
            try
            {
                using JsonDocument document = JsonDocument.Parse(RequestBody);
                return document.RootElement.ValueKind == JsonValueKind.Object ? ReadString(document.RootElement, "resultId") : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// 응답 본문 종류(NO_RESPONSE/EMPTY/JSON/INVALID_JSON). 빈 응답·잘못된 JSON을 팝업 생성 오류와 구분해 화면에 보이기 위한 값이다.
        /// </summary>
        public static string BodyKind(string? body, int? statusCode)
        {
            if (statusCode == null) return "NO_RESPONSE";
            if (string.IsNullOrWhiteSpace(body)) return "EMPTY";
            try
            {
                using JsonDocument _ = JsonDocument.Parse(body);
                return "JSON";
            }
            catch (JsonException)
            {
                return "INVALID_JSON";
            }
        }

        internal static string MaskAuthorization(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;
            int space = value.IndexOf(' ');
            string scheme = space > 0 ? value[..space] + " " : string.Empty;
            int length = space > 0 ? value.Length - space - 1 : value.Length;
            return $"{scheme}******** (토큰 {length}자, 마스킹)";
        }

        private static void AppendHeaders(StringBuilder target, string title, IReadOnlyList<KeyValuePair<string, string>> headers, bool revealSecrets)
        {
            target.AppendLine(headers.Count == 0 ? title + " 없음" : title);
            foreach (var header in headers)
            {
                string value = !revealSecrets && SecretHeaders.Contains(header.Key) ? MaskAuthorization(header.Value) : header.Value;
                target.AppendLine($"  {header.Key}: {value}");
            }
        }

        private static string DescribeLength(string body) => body.Length == 0 ? "비어 있음(0자)" : $"{body.Length}자";

        private static void AppendMaskNote(StringBuilder target, int masked)
        {
            if (masked > 0) target.AppendLine().Append($"마스킹 {masked}곳 — 토큰 값만 가려 본문 원문과 다름('토큰 평문 표시'로 원문 확인)");
        }

        /* 토큰 문자열 값만 같은 자리에서 바꾼다. 나머지 글자(공백·줄바꿈·키 순서)는 그대로 둔다. */
        private static (string? Body, int Masked) MaskBody(string? body, bool revealSecrets)
        {
            if (revealSecrets || string.IsNullOrEmpty(body)) return (body, 0);
            int masked = 0;
            string result = SecretPropertyPattern.Replace(body, match =>
            {
                masked++;
                return $"{match.Groups[1].Value}******** ({match.Groups[2].Value.Length}자, 마스킹){match.Groups[3].Value}";
            });
            return (result, masked);
        }
    }

    /// <summary>원문 보기 한쪽(요청 또는 응답): 메타데이터(메서드·URL·상태·헤더 등)와 본문 원문.</summary>
    public sealed record HttpRawText(string Metadata, string Body);

    /*
     * POL-14-02 : Demo 모드
     * ■ HTTP 관찰 핸들러
     * - in : innerHandler(HttpMessageHandler) 실제 전송 핸들러
     * - out: Recorded 이벤트(HttpExchangeRecord) · 응답/예외는 호출자에게 그대로 전달
     * - API Demo의 HTTP 관찰 지점. PopupApiService·WpfLoginClient가 받는 HttpClient 안쪽에 끼워
     * 기존 요청 경로(헤더 부착·401 재시도·426 처리·DTO 역직렬화)를 바꾸지 않고 실제로 전송한 요청과 받은 응답을 그대로 기록한다.
     * 응답 본문은 버퍼에 읽어 둔 뒤 호출자가 다시 읽을 수 있게 한다. 기록은 메모리 이벤트로만 넘기고 파일에 쓰지 않는다(토큰 평문 보호).
     */
    public sealed class HttpExchangeRecorder : DelegatingHandler
    {
        public HttpExchangeRecorder(HttpMessageHandler innerHandler) : base(innerHandler) { }

        /// <summary>요청 1건이 끝날 때마다(성공·HTTP 오류·통신 실패 모두) 발생한다. 스레드 풀에서 올 수 있다.</summary>
        public event Action<HttpExchangeRecord>? Recorded;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            DateTimeOffset startedAt = DateTimeOffset.Now;
            string? requestBody = request.Content == null ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            List<KeyValuePair<string, string>> headers = request.Headers
                .Concat(request.Content?.Headers ?? Enumerable.Empty<KeyValuePair<string, IEnumerable<string>>>())
                .Select(h => new KeyValuePair<string, string>(h.Key, string.Join(", ", h.Value)))
                .ToList();
            Stopwatch stopwatch = Stopwatch.StartNew();
            try
            {
                HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
                await response.Content.LoadIntoBufferAsync(cancellationToken);
                string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                List<KeyValuePair<string, string>> responseHeaders = response.Headers
                    .Concat(response.Content.Headers)
                    .Select(h => new KeyValuePair<string, string>(h.Key, string.Join(", ", h.Value)))
                    .ToList();
                Publish(new HttpExchangeRecord(startedAt, request.Method.Method, request.RequestUri?.ToString() ?? string.Empty,
                    headers, requestBody, (int)response.StatusCode, response.ReasonPhrase, responseBody, stopwatch.ElapsedMilliseconds, null,
                    responseHeaders));
                return response;
            }
            catch (Exception exception)
            {
                // HttpClient.Timeout도 이 토큰의 취소로 들어오므로 여기서는 시간 초과와 취소를 구분하지 않는다.
                string error = exception is OperationCanceledException
                    ? "시간 초과 또는 취소" : $"{exception.GetType().Name}: {exception.Message}";
                Publish(new HttpExchangeRecord(startedAt, request.Method.Method, request.RequestUri?.ToString() ?? string.Empty,
                    headers, requestBody, null, null, null, stopwatch.ElapsedMilliseconds, error));
                throw;
            }
        }

        private void Publish(HttpExchangeRecord record)
        {
            try
            {
                Recorded?.Invoke(record);
            }
            catch (Exception exception)
            {
                // 관찰 실패가 실제 요청 흐름을 바꾸지 않게 한다.
                Debug.WriteLine($"[API-DEMO] HTTP 기록 실패: {exception.Message}");
            }
        }
    }
}
