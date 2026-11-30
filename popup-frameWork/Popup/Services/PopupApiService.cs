using Popup.Dtos;
using Popup.Services.Auth;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Popup.Services
{
    /*
     * POL-09-01 : 3 API 순서
     * POL-15-02 : 인증·버전
     * ■ 팝업 API 클라이언트
     * - in : baseUrl(string) 서버 주소(컨텍스트 경로까지, /p 제외) · authHeaderProvider(IAuthHeaderProvider?) · devUserId(string?) 개발용 사번 · httpClient(HttpClient?)
     * - out: GetNextPopupAsync → WpfNextPopupResponseDto · PostResultAsync → WpfResultResponseDto · 예외: WpfClientVersionException(426), HttpRequestException(비성공)
     * - Java Spring Boot 팝업 API와 통신하는 서비스다.
     *
     * 이 클래스는 다음 역할만 담당한다.
     *
     * 1. Java 서버에 HTTP 요청을 보낸다.
     * 2. 서버가 반환한 JSON을 받는다.
     * 3. JSON을 단건 조회 응답(WpfNextPopupResponseDto)·결과 응답(WpfResultResponseDto)으로 변환한다.
     *
     * PopupWindow를 만들거나 화면에 표시하는 역할은
     * PopupService와 PopupManager가 담당한다.
     *
     * WPF Client API 계약은 WPF가 쓰는 API를 로그인·단건 조회·결과 수신 3개로 둔다
     * (docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md). 구 동작별 API(/api/popups?userId= 계열)는 두지 않는다.
     * 공개 메서드는 GetNextPopupAsync·PostResultAsync 두 개이며 로그인 API는 SsoAuthHeaderProvider가 호출한다.
     */
    public class PopupApiService : IPopupGateway
    {
        /*
         * Java Spring Boot 서버의 기본 주소다.
         *
         * 개발·테스트·운영 환경마다
         * 다른 주소를 사용할 수 있도록
         * 생성자에서 값을 전달받는다.
         */
        private readonly string
            _baseUrl;


        private readonly CancellationTokenSource _requestLifetime = new();

        /* 이 인스턴스가 쓰는 HttpClient. 생성자에서 주입받지 않으면 아래 공용 static HttpClient를 쓴다. */
        private readonly HttpClient _httpClient;

        // 426/종료 이후 새 요청과 진행 중 HTTP·재인증을 함께 취소한다.
        public void StopRequests() => _requestLifetime.Cancel();

        /*
         * 서버에 HTTP 요청을 보내는 공용 객체다.
         *
         * HttpClient를 요청마다 새로 만들면
         * 네트워크 연결이 불필요하게 계속 생성될 수 있다.
         *
         * 따라서 프로그램 전체에서 같은 객체를
         * 재사용할 수 있도록 static으로 선언한다.
         */
        private static readonly HttpClient HttpClient =
            new HttpClient
            {
                /*
                 * 서버가 응답하지 않을 때
                 * 무한정 기다리지 않도록 제한 시간을 설정한다.
                 */
                // [변경 지점] 요청 제한 시간. 게이트웨이를 거쳐 느려지면 조정한다. 설정값이 아니라 코드 상수다.
                Timeout =
                    TimeSpan.FromSeconds(10)
            };

        /*
         * POL-09-01 : 3 API 순서
         * ■ 단건 조회·결과 저장 API 경로(BaseUrl 뒤에 붙음) — appsettings PopupApi.QueryPath·ResultPath(2026-11-30 설정화)
         * - 설정을 읽을 때 ConfigurePaths로 한 번 정한다. 빠지거나 빈 값이면 아래 기본값(로컬 Git 서버 경로).
         * - 실제 호출과 Demo 화면(API Demo 로그 구분·단계 표시·장애 주입 헤더·HTTP 기록 판정, 장애 샘플 창, 로컬 Demo 조회 로그)이
         *   모두 QueryPath·ResultPath를 참조하므로 설정만 바꾸면 함께 바뀐다. 폐쇄망·로컬처럼 경로가 다른 환경은 appsettings만 고친다.
         */
        public const string DefaultQueryPath = "/p/api/wpf/popups";
        public const string DefaultResultPath = "/p/api/wpf/popups/results";
        public static string QueryPath { get; private set; } = DefaultQueryPath;
        public static string ResultPath { get; private set; } = DefaultResultPath;

        /// <summary>조회·저장 경로를 정한다. 앞에 / 를 붙이고 끝의 / 는 뗀다. null·빈 값은 기본값.</summary>
        public static void ConfigurePaths(string? queryPath, string? resultPath)
        {
            QueryPath = NormalizePath(queryPath, DefaultQueryPath);
            ResultPath = NormalizePath(resultPath, DefaultResultPath);
        }

        private static string NormalizePath(string? path, string fallback)
        {
            string value = (path ?? string.Empty).Trim().TrimEnd('/');
            if (value.Length == 0) return fallback;
            return value.StartsWith('/') ? value : "/" + value;
        }

        /*
         * 서버 JSON을 C# DTO로 변환할 때 사용하는 옵션이다.
         */
        private readonly JsonSerializerOptions
            _jsonOptions;

        /*
 * PopupApiService 생성자다.
 *
 * baseUrl
 * → Java Spring Boot 팝업 API의 기본 주소
 *
 * 예:
 * http://localhost:8080/zero-rule-server
 * https://zero-rule.company.com/zero-rule-server
 *
 * /p는 서버 컨트롤러 매핑(/p/api/wpf/**)에 속하므로 API 경로 쪽에 붙는다.
 */
        /*
         * POL-15-02 : 인증·버전 — Authorization 헤더 값을 공급하는 확장 지점이다.
         * 통합 토큰(타 팀)·사내 SSO 규격이 확정되면 구현체만 교체한다. 이 클래스는 토큰 획득 방법을 모른다.
         */
        private readonly IAuthHeaderProvider _authHeaderProvider;

        /*
         * [추가 — 개발 전용] 서버 개발 프로파일(custom.wpf-popup.dev-user-header=true)에서만 의미가 있는
         * X-Dev-User-Id 헤더 값이다. 통합 토큰 필터 적용 전 사용자를 지정해 조회·결과 API를 검증한다.
         * 운영 배포 시 비워 두며, 비어 있으면 헤더를 붙이지 않는다.
         */
        private readonly string? _devUserId;

        public PopupApiService(
            string baseUrl,
            IAuthHeaderProvider? authHeaderProvider = null,
            string? devUserId = null,
            HttpClient? httpClient = null)
        {
            _httpClient = httpClient ?? HttpClient;
            _authHeaderProvider = authHeaderProvider ?? new NoAuthHeaderProvider();
            _devUserId = string.IsNullOrWhiteSpace(devUserId) ? null : devUserId.Trim();
            /*
             * API 주소가 없으면
             * 서버 요청 주소를 만들 수 없으므로
             * 객체 생성을 중단한다.
             */
            if (string.IsNullOrWhiteSpace(
                    baseUrl))
            {
                throw new ArgumentException(
                    "팝업 API 주소가 필요합니다.",
                    nameof(baseUrl));
            }

            /*
             * 전달받은 API 주소의 앞뒤 공백과
             * 마지막 슬래시를 제거한다.
             *
             * 예:
             * http://localhost:8080/zero-rule-server/
             *
             * 변경:
             * http://localhost:8080/zero-rule-server
             *
             * 이후 /p/api/wpf/popups 등을 붙였을 때
             * //p/api/wpf/popups가 되는 것을 방지한다.
             */
            _baseUrl =
                baseUrl
                    .Trim()
                    .TrimEnd('/');

            /*
             * Java JSON은 camelCase를 사용하고
             * C# DTO 속성은 PascalCase를 사용한다.
             *
             * JSON:
             * popupId
             *
             * C#:
             * PopupId
             */
            _jsonOptions =
                new JsonSerializerOptions
                {
                    /*
                     * Java 서버가 보내는 camelCase JSON과
                     * C#의 PascalCase 속성을 연결한다.
                     */
                    PropertyNameCaseInsensitive =
                        true,

                    /*
                     * C# DTO를 Java 서버로 보낼 때
                     * 속성명을 camelCase로 변환한다.
                     *
                     * ResultId
                     * → resultId
                     *
                     * ClientRequestId
                     * → clientRequestId
                     */
                    PropertyNamingPolicy =
                        JsonNamingPolicy.CamelCase
                };

            /*
             * POL-09-01 : 3 API 순서
             * WPF API(계약서 v3.x)의 날짜는 ISO 8601(+오프셋) 문자열이다. epoch 초 숫자는 받지 않는다.
             */
            _jsonOptions.Converters.Add(
                new IsoDateTimeOffsetJsonConverter());
        }

        /*
         * =====================================================================
         * POL-09-01 : 3 API 순서
         * [WPF API] /p/api/wpf/**
         *
         * 아래 두 메서드가 WPF 클라이언트가 호출하는 팝업 API의 전부다(로그인 API는 SsoAuthHeaderProvider).
         * 사용자 ID를 보내지 않는다. 서버가 인증 헤더(IAuthHeaderProvider가 준 값)로 사용자를 식별한다.
         * =====================================================================
         */

        /// <summary>
        /// POL-09-02 : 조회 응답
        /// POL-11-01 : 노출 판단 소유
        /// ■ 단건 조회 — 서버가 노출 판단(활성·기간·대상·숨김·완료·재노출 유예)과 정렬을 끝낸 팝업 최대 1건을 조회한다.
        /// 서버가 전달 건(deliveryId)을 만들거나 재사용하므로 POST이며 본문은 {}다.
        /// 공통 옵션·content·문항·선택지가 한 응답에 들어 있어 추가 호출이 없다. 대상이 없으면 Popup=null(정상).
        /// </summary>
        public Task<WpfNextPopupResponseDto> GetNextPopupAsync()
            => SendWithAuthAsync<WpfNextPopupResponseDto>(
                HttpMethod.Post, _baseUrl + QueryPath, new { });

        /// <summary>
        /// POL-14-02 : Demo 모드
        /// ■ API Demo 단건 조회 — 입력한 JSON 객체를 단건 조회 요청 본문으로 그대로 보낸다(기본은 {}).
        /// 인증 헤더·401 재시도·426·응답 역직렬화는 위 기본 조회와 같은 경로를 쓴다.
        /// </summary>
        public Task<WpfNextPopupResponseDto> GetNextPopupAsync(JsonElement requestBody)
        {
            if (requestBody.ValueKind != JsonValueKind.Object)
                throw new ArgumentException("단건 조회 요청 본문은 JSON 객체여야 합니다.", nameof(requestBody));
            return SendWithAuthAsync<WpfNextPopupResponseDto>(
                HttpMethod.Post, _baseUrl + QueryPath, requestBody);
        }

        /// <summary>이 인스턴스가 요청하는 서버 기본 주소(끝 슬래시 제거). API Demo 로그의 경로 표시에 쓴다.</summary>
        public string BaseUrl => _baseUrl;

        /// <summary>
        /// POL-09-03 : 저장 응답
        /// POL-10-01 : 전달과 제출 식별
        /// ■ 결과 1건 전송 — 팝업 처리 결과(닫기·숨김·제출·영상 시청) 1건을 전송한다. PopupResultQueue가 순서대로 호출한다.
        /// HTTP 성공만으로 저장 성공을 판단하지 않고 응답 status를 보며, 저장 성공이면 nextStatus로 다음 조회 여부를 정한다.
        /// </summary>
        public Task<WpfResultResponseDto> PostResultAsync(WpfResultItemDto item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return SendWithAuthAsync<WpfResultResponseDto>(
                HttpMethod.Post, _baseUrl + ResultPath, item);
        }

        /// <summary>
        /// POL-15-02 : 인증·버전 — 공통 전송 경로. 인증 헤더 부착과 401 재시도를 한 곳에서 처리한다.
        ///  1. IAuthHeaderProvider.GetAuthorizationHeaderAsync() 값이 있으면 Authorization 헤더로 붙인다.
        ///  2. 개발용 사번(_devUserId)이 설정되어 있으면 X-Dev-User-Id 헤더를 붙인다.
        ///  3. 401이면 OnUnauthorizedAsync(실패한 헤더)로 토큰 갱신 기회를 준 뒤 같은 method/url/body로 1회만 재시도한다.
        ///     body 객체(예: WpfResultItemDto)를 그대로 다시 직렬화하므로 resultId·deliveryId가 유지된다.
        ///     실패한 헤더 값을 넘기는 이유: 동시 401에서 구현체가 "이미 갱신된 토큰인지" 비교해 재로그인을 1회로 줄인다.
        /// 응답 본문이 WPF 오류 JSON({code,message})이면 메시지에 코드를 포함해 예외를 만든다.
        /// </summary>
        private async Task<TResponse> SendWithAuthAsync<TResponse>(
            HttpMethod method,
            string requestUrl,
            object? body,
            bool retried = false)
        {
            /*
             * [실행 순서 4/6]
             * 신규 WPF API의 공통 HTTP 전송 지점.
             *
             * 흐름:
             *   IAuthHeaderProvider
             *     → Authorization 헤더 생성
             *     → 서버 요청
             *     → 401이면 OnUnauthorizedAsync()
             *     → 동일 method / URL / body를 딱 1회 재전송
             *
             * 결과 전송에서 body 객체를 그대로 재사용하므로
             * WpfResultItemDto.ResultId도 유지된다.
             */
            CancellationToken cancellationToken = _requestLifetime.Token;
            cancellationToken.ThrowIfCancellationRequested();
            using HttpRequestMessage request = new(method, requestUrl);
            if (body != null)
            {
                request.Content = JsonContent.Create(body, options: _jsonOptions);
            }

            /*
             * POL-15-02 : 인증·버전
             * 모든 WPF → 서버 요청에 실행 버전을 붙인다. 서버 인터셉터가 최소 지원 버전과 비교해
             * 미달이면 426으로 차단한다(Authorization 확인과 별개). 화면 코드는 이 헤더를 모른다.
             */
            request.Headers.TryAddWithoutValidation(ClientVersion.HeaderName, ClientVersion.Value);

            string? authorization = await _authHeaderProvider.GetAuthorizationHeaderAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(authorization))
            {
                // [변경 지점] 인증 요청 헤더. 서버 인증 필터가 읽는 이름·Bearer 규칙이 바뀌면 함께 바꾼다.
                request.Headers.TryAddWithoutValidation("Authorization", authorization);
            }
            if (_devUserId != null)
            {
                request.Headers.TryAddWithoutValidation("X-Dev-User-Id", _devUserId);
            }

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            /*
             * POL-15-02 : 인증·버전
             * 426은 401 재로그인 경로에 넣지 않는다. 재시도 없이 전용 예외로 올려
             * 호출자(MainWindow·PopupResultQueue)가 업데이트 안내·전송 중단(pending은 실행 동안 메모리 보존)을 하게 한다.
             */
            if (response.StatusCode == HttpStatusCode.UpgradeRequired)
            {
                string errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw WpfClientVersionException.TryCreate(response, errorBody)!;
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized && !retried)
            {
                Debug.WriteLine($"[API] 401 {method} {requestUrl} → 인증 갱신 후 1회 재전송");
                await _authHeaderProvider.OnUnauthorizedAsync(authorization, cancellationToken);
                return await SendWithAuthAsync<TResponse>(method, requestUrl, body, retried: true);
            }

            await EnsureWpfSuccessAsync(response, cancellationToken);

            /*
             * POL-12-04 : 통합 복구 주기 (TODO45 장애 결과)
             * 2xx 본문을 문자열로 읽은 뒤 역직렬화한다. 빈 본문·JSON 구문/형식 오류는 위치 정보와
             * (읽을 수 있으면) popup.deliveryId·popupId를 담은 WpfResponseFormatException으로 올린다.
             */
            string responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(responseText))
            {
                throw new WpfResponseFormatException("응답 본문이 비어 있습니다.", null, null);
            }
            TResponse? parsed;
            try
            {
                parsed = JsonSerializer.Deserialize<TResponse>(responseText, _jsonOptions);
            }
            catch (Exception exception) when (exception is JsonException or FormatException or NotSupportedException
                                                  or InvalidOperationException or OverflowException)
            {
                var (deliveryId, popupId) = WpfResponseFormatException.TryReadPopupIds(responseText);
                string location = exception is JsonException json
                    ? $"Path={json.Path ?? "(없음)"} Line={json.LineNumber?.ToString() ?? "-"} BytePos={json.BytePositionInLine?.ToString() ?? "-"}"
                    : "위치 확인 불가";
                throw new WpfResponseFormatException(
                    $"JSON 형식 오류({location}): {exception.GetType().Name}: {exception.Message}", deliveryId, popupId, exception);
            }
            return parsed ?? throw new WpfResponseFormatException("응답 본문이 null입니다.", null, null);
        }

        /// <summary>WPF API 오류 본문 {code, message, timestamp}를 읽어 HttpRequestException에 담는다.</summary>
        private static async Task EnsureWpfSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            string errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            string detail = errorBody;
            try
            {
                WpfErrorResponseDto? error = JsonSerializer.Deserialize<WpfErrorResponseDto>(
                    errorBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (error != null && !string.IsNullOrWhiteSpace(error.Code))
                {
                    detail = $"[{error.Code}] {error.Message}";
                }
            }
            catch (JsonException)
            {
                // 오류 본문이 JSON이 아니면 원문 그대로 사용한다.
            }

            throw new HttpRequestException(
                $"WPF 팝업 API 요청 실패: {(int)response.StatusCode} {response.ReasonPhrase}\n{detail}",
                null,
                response.StatusCode);
        }
    }
}
