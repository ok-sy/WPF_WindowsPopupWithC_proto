using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Popup.Services
{
    /// <summary>
    /// POL-14-02 : Demo 모드 (TODO51 장애 주입, 2026-11-30)
    /// ■ API Demo 장애 주입 선택값
    /// - Query: 조회 응답 시나리오(empty·empty-body·bad-json·wrong-type·invalid-popup·http401·http500), null = 주입 안 함
    /// - Result: 결과 저장 응답 시나리오(retryable·internal·next-unknown·reject-R4000~R4006·http400·http401·http500), null = 주입 안 함
    /// - OmitCode: 결과 응답 code·message 생략
    /// </summary>
    public sealed record DemoFaultSelection(string? Query, string? Result, bool OmitCode)
    {
        public static readonly DemoFaultSelection None = new(null, null, false);

        public bool IsActive => Query != null || Result != null || OmitCode;

        /// <summary>화면 표시용 요약. 예: "조회 bad-json · 결과 retryable · code 생략"</summary>
        public string Describe()
        {
            if (!IsActive) return "꺼짐";
            string text = string.Join(" · ", new[]
            {
                Query == null ? null : "조회 " + Query,
                Result == null ? null : "결과 " + Result,
                OmitCode ? "code 생략" : null
            }.Where(part => part != null));
            return text;
        }
    }

    /*
     * POL-14-02 : Demo 모드 (TODO51 장애 주입, 2026-11-30)
     * ■ 장애 주입 헤더 부착
     * - in : innerHandler(HTTP 기록 핸들러) · current(지금 고른 장애 주입 값, 요청마다 읽음)
     * - out: 응답은 그대로 호출자에게 전달
     * - 참고 서버(wpf-api-reference)의 호출별 시나리오 헤더를 붙인다. 조회 POST …/popups → X-Reference-Query,
     *   결과 저장 POST …/popups/results → X-Reference-Result·X-Reference-Omit-Code. 로그인·SSO 요청에는 붙이지 않는다.
     * - HTTP 기록 핸들러(HttpExchangeRecorder)보다 바깥에 두어, 붙인 헤더가 요청 로그에 그대로 보인다.
     *   응답을 클라이언트에서 지어내지 않는다: 오류 응답은 서버가 실제로 돌려준 것이다. 실제 개발계·검증계 서버는 이 헤더를 무시한다.
     * - 401 재로그인 후 재요청·미전송 결과 재전송도 그 시점에 고른 값으로 다시 붙인다(같은 헤더를 두 번 붙이지 않음).
     */
    public sealed class DemoFaultHeaderHandler : DelegatingHandler
    {
        public const string QueryHeader = "X-Reference-Query";
        public const string ResultHeader = "X-Reference-Result";
        public const string OmitCodeHeader = "X-Reference-Omit-Code";

        private readonly Func<DemoFaultSelection> _current;

        public DemoFaultHeaderHandler(HttpMessageHandler innerHandler, Func<DemoFaultSelection> current) : base(innerHandler)
        {
            _current = current;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Headers.Remove(QueryHeader);
            request.Headers.Remove(ResultHeader);
            request.Headers.Remove(OmitCodeHeader);
            DemoFaultSelection fault = _current();
            string path = request.RequestUri?.AbsolutePath.TrimEnd('/') ?? string.Empty;
            if (path.EndsWith(PopupApiService.ResultPath, StringComparison.OrdinalIgnoreCase))
            {
                if (fault.Result != null) request.Headers.TryAddWithoutValidation(ResultHeader, fault.Result);
                if (fault.OmitCode) request.Headers.TryAddWithoutValidation(OmitCodeHeader, "true");
            }
            else if (path.EndsWith(PopupApiService.QueryPath, StringComparison.OrdinalIgnoreCase) && fault.Query != null)
            {
                request.Headers.TryAddWithoutValidation(QueryHeader, fault.Query);
            }
            return base.SendAsync(request, cancellationToken);
        }
    }
}
