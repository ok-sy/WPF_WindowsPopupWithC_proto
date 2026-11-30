using Popup.Dtos;
using Popup.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Popup
{
    /*
     * POL-14-02 : Demo 모드 (TODO51 장애 샘플, 2026-11-30)
     * ■ 장애 샘플 — 결과 수신(조회 응답)·결과 저장(결과 응답) 장애를 WPF·Server 각각의 요청·수신으로 보여 준다. API 미호출.
     * - in : Build(createPopupOptions) — 조회 응답을 실제 표시 변환 경로(PopupService.CreatePopupOptions)로 시험할 함수
     * - out: Scenario 목록. 한 시나리오 = HTTP 교환 1번을 네 칸으로 나눈 것
     *     WPF 요청(WPF가 보낸 요청) · Server 수신(서버가 받은 요청 + 서버 처리) · Server 응답(서버가 보낸 응답) · WPF 수신(WPF가 받은 응답 + WPF 처리)
     *
     * [결과 수신] WPF 수신 칸은 고정 문장이 아니라 실제 코드로 계산한다: 일반 실행과 같은 역직렬화 옵션 → 표시 변환 →
     *   PopupErrorResult.FromQueryFailure. 그래서 장애 결과 대상 여부·확보 ID·resultDesc가 실제 Agent와 같다. JSON Validator 판정도 함께 적는다.
     * [결과 저장] 서버 응답은 참고 서버(wpf-api-reference)·서버 결과 계약 규칙, WPF 처리는 PopupResultQueue 종결/보관 규칙을 옮겨 적은 것이다.
     *   규칙을 바꾸면 이 문장도 같이 고친다.
     */
    internal static class DemoFaultScenarios
    {
        internal const string ReceiveCategory = "결과 수신 (조회 응답)";
        internal const string SaveCategory = "결과 저장 (결과 응답)";
        internal static readonly string[] Categories = { ReceiveCategory, SaveCategory };

        /* RequestJson·ResponseJson: 'JSON만 보기'용 요청·응답 본문(HTTP 줄·헤더·처리 설명 제외). 본문이 없으면 안내 문구. */
        internal sealed record Scenario(string Category, string Id, string Label,
            string WpfRequest, string ServerReceived, string ServerResponse, string WpfReceived,
            string RequestJson, string ResponseJson)
        {
            public override string ToString() => $"{Id}  {Label}";
        }

        private static string QueryPath => PopupApiService.QueryPath;
        private static string ResultPath => PopupApiService.ResultPath;
        private const string DeliveryId = "11111111-1111-4111-8111-111111111111";
        private const string PopupId = "DEMO-001";
        private const string ResultId = "7f3c2a10-5b6e-4c1d-9a8f-0e2d4b6c8a01";

        private static readonly JsonSerializerOptions Indented = new()
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /* 일반 실행 PopupApiService와 같은 역직렬화 옵션 */
        private static readonly JsonSerializerOptions ReceiveOptions = CreateReceiveOptions();
        private static JsonSerializerOptions CreateReceiveOptions()
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            options.Converters.Add(new IsoDateTimeOffsetJsonConverter());
            return options;
        }

        private static string HttpRequest(string path, string body)
            => $"POST {path} HTTP/1.1\nAuthorization: Bearer ********\n{ClientVersion.HeaderName}: {ClientVersion.Value}\n"
               + $"Content-Type: application/json; charset=utf-8\n\n{body}";

        private static string HttpResponse(int status, string reason, string? body)
            => $"HTTP/1.1 {status} {reason}\n" + (body == null ? "Content-Length: 0\n\n(본문 없음)" : $"Content-Type: application/json\n\n{(body.Length == 0 ? "(빈 본문)" : body)}");

        private static string ServerSide(string path, string body, string handling)
            => $"POST {path} 수신 · Authorization 토큰 확인\n본문: {body}\n\n[서버 처리]\n{handling}";

        /*
         * ■ 응답 코드표 — 서버 WpfResponseCodes(E = HTTP 오류 본문, R = HTTP 200 결과 응답)와 결과 status·장애 결과 resultCode.
         *   WPF는 code를 판정에 쓰지 않고(로그 전용) HTTP 상태와 결과 status로만 분기한다. 처리 열은 그 분기를 요약한 것이다.
         *   서버 코드표(WpfResponseCodes)·PopupResultQueue 규칙을 바꾸면 이 표도 같이 고친다.
         */
        internal sealed record CodeRow(string Status, string Kind, string Code, string Name, string Response, string Situation, string WpfHandling);

        internal static IReadOnlyList<CodeRow> CodeTable() => new List<CodeRow>
        {
            new("-", "HTTP 오류", "E4000", "BAD_REQUEST", "HTTP 400", "본문 JSON 구문·역직렬화 실패, 로그인 요청 형식 오류", "조회: 조회 실패(장애 결과 없음) · 결과: 같은 본문은 다시 보내도 400이라 종결·삭제"),
            new("-", "HTTP 오류", "E4010", "UNAUTHORIZED", "HTTP 401", "토큰 없음·만료, 사번 확인 실패", "재로그인 후 같은 요청 1회 재전송. 다시 실패하면 조회 실패 / 결과 보관(상한 없음)"),
            new("-", "HTTP 오류", "E4030", "USER_INACTIVE", "HTTP 403", "사용자 없음·비활성", "조회 실패(장애 결과 없음) / 결과 보관·재전송"),
            new("-", "HTTP 오류", "E4260", "CLIENT_VERSION_NOT_SUPPORTED", "HTTP 426", "클라이언트 버전 미지원·버전 헤더 없음", "재시도 없이 전송 중단·결과 보관, 버전 안내(재로그인 경로 아님)"),
            new("-", "HTTP 오류", "E5000", "INTERNAL", "HTTP 500", "그 밖의 요청 처리 실패(조회 처리 오류 등)", "조회: 복구 주기로 재조회(장애 결과 없음) · 결과: 보관·재전송(상한 없음)"),
            new("ACCEPTED", "결과 status", "-", "ACCEPTED", "HTTP 200", "저장 성공", "종결·큐 제거. nextStatus AVAILABLE → 바로 조회, EMPTY → 조회 간격 대기"),
            new("DUPLICATE", "결과 status", "-", "DUPLICATE", "HTTP 200", "같은 resultId가 이미 저장됨(재전송)", "ACCEPTED와 같게 종결·큐 제거"),
            new("ACCEPTED·DUPLICATE", "결과 응답", "R2001", "NEXT_STATUS_UNKNOWN", "HTTP 200", "저장은 됐으나 다음 후보 확인 실패(nextStatus 생략)", "종결·큐 제거. nextStatus가 EMPTY가 아니므로 바로 조회"),
            new("REJECTED", "결과 응답", "R4000", "INVALID_RESULT", "HTTP 200", "결과 형식 오류, 그 밖의 업무 검증 실패", "종결·큐 제거(사유 로그), 재전송 안 함"),
            new("REJECTED", "결과 응답", "R4001", "INVALID_DELIVERY", "HTTP 200", "유효한 전달 건이 아님", "종결·큐 제거(사유 로그)"),
            new("REJECTED", "결과 응답", "R4002", "DELIVERY_COMPLETED", "HTTP 200", "다른 resultId 결과가 이미 저장된 전달 건", "종결·큐 제거(사유 로그). 같은 resultId면 DUPLICATE"),
            new("REJECTED", "결과 응답", "R4003", "NOT_ELIGIBLE", "HTTP 200", "제출·기록 가능한 팝업이 아님", "종결·큐 제거(사유 로그)"),
            new("REJECTED", "결과 응답", "R4004", "TYPE_MISMATCH", "HTTP 200", "팝업 유형과 결과 유형 불일치", "종결·큐 제거(사유 로그)"),
            new("REJECTED", "결과 응답", "R4005", "INVALID_ANSWER", "HTTP 200", "문항·선택지·답안 검증 실패", "종결·큐 제거(사유 로그)"),
            new("REJECTED", "결과 응답", "R4006", "INVALID_VIDEO", "HTTP 200", "영상 시청 정보 검증 실패", "종결·큐 제거(사유 로그)"),
            new("INTERNAL_ERROR", "결과 응답", "R5000", "RESULT_INTERNAL", "HTTP 200", "원인 미확정 내부 오류(롤백)", $"보관·같은 resultId 재전송, 세션당 {PopupResultQueue.MaxInternalErrorAttemptsPerSession}회 상한 후 삭제"),
            new("RETRYABLE_ERROR", "결과 응답", "R5030", "RETRYABLE", "HTTP 200", "확인된 일시 장애(롤백)", "보관·같은 resultId 재전송(상한 없음), 그동안 새 조회 보류"),
            new("-", "장애 결과", "resultCode 400", "응답 처리 불가", "WPF → 결과 API", "조회 응답을 처리 못함(빈 본문·JSON 오류·표시 변환 실패)", "WPF가 보내는 값. resultType 없음, 확보한 deliveryId·popupId만 포함"),
        };

        internal static List<Scenario> Build(Func<PopupResponseDto, object> createPopupOptions)
        {
            var list = new List<Scenario>();
            list.AddRange(ReceiveScenarios(createPopupOptions));
            list.AddRange(SaveScenarios());
            return list;
        }

        /* ■ 결과 수신 — 조회 요청 {} 에 서버가 장애 응답을 돌려준 경우 */
        private static IEnumerable<Scenario> ReceiveScenarios(Func<PopupResponseDto, object> createPopupOptions)
        {
            string wpfRequest = HttpRequest(QueryPath, "{}");
            var serverCause = new Dictionary<string, string>
            {
                ["FAULT-01"] = "HTTP 200인데 응답 본문을 쓰지 못함 (참고 서버 X-Reference-Query: empty-body)",
                ["FAULT-02"] = "응답 본문이 중간에 잘림 (참고 서버 X-Reference-Query: bad-json)",
                ["FAULT-03"] = "popup.width를 숫자가 아닌 객체로 직렬화 (참고 서버 X-Reference-Query: wrong-type)",
                ["FAULT-04"] = "지원하지 않는 popupType 저장 데이터 응답 (참고 서버 X-Reference-Query: invalid-popup)",
                ["FAULT-05"] = "전달 건(deliveryId)을 만들지 못한 채 popup 응답",
                ["FAULT-06"] = "content 없이 popup 응답(저장 데이터 누락)",
                ["FAULT-07"] = "showHeader를 불리언이 아닌 문자열로 직렬화"
            };
            foreach (var (id, label, body) in DemoJsonValidator.FaultSamples())
            {
                string cause = serverCause.TryGetValue(id, out string? c) ? c : label;
                yield return new(ReceiveCategory, id, label, wpfRequest,
                    ServerSide(QueryPath, "{}", "조회 대상 TEXT 1건 확보 → 응답 생성 단계 장애\n" + cause),
                    HttpResponse(200, "OK", body),
                    ProcessQueryBody(body, createPopupOptions),
                    "{}", body.Length == 0 ? "(빈 본문)" : body);
            }
            yield return new(ReceiveCategory, "FAULT-08", "HTTP 401 (토큰 만료·없음)", wpfRequest,
                ServerSide(QueryPath, "{}", "토큰 검증 실패 → 조회하지 않고 401 (참고 서버 X-Reference-Query: http401)"),
                HttpResponse(401, "Unauthorized", null),
                "HTTP 401 수신\n\n[WPF 처리]\n인증 갱신(재로그인) 후 같은 요청을 1회만 다시 보낸다.\n"
                + "다시 401이면 조회 실패로 끝나고 팝업을 띄우지 않는다.\n장애 결과 대상 아님(HTTP 오류는 응답 처리 실패가 아님) — 조회 복구 주기로 다시 조회.",
                "{}", "(본문 없음 · HTTP 401)");
            yield return new(ReceiveCategory, "FAULT-09", "HTTP 500 (서버 조회 처리 오류)", wpfRequest,
                ServerSide(QueryPath, "{}", "조회 처리 중 예외 → 500 (참고 서버 X-Reference-Query: http500)"),
                HttpResponse(500, "Internal Server Error", null),
                "HTTP 500 수신\n\n[WPF 처리]\n조회 실패(HttpRequestException) — 팝업을 띄우지 않는다.\n"
                + "장애 결과 대상 아님 — 조회 복구 주기(점증 지연)로 다시 조회.",
                "{}", "(본문 없음 · HTTP 500)");
        }

        /*
         * 조회 응답 본문 → 실제 Agent 처리. 빈 본문·역직렬화 실패는 PopupApiService와 같은 WpfResponseFormatException,
         * 역직렬화된 팝업은 표시 변환을 시도하고, 실패하면 FromQueryFailure로 장애 결과를 만든다.
         */
        internal static string ProcessQueryBody(string body, Func<PopupResponseDto, object> createPopupOptions)
        {
            var lines = new List<string> { "[JSON Validator 판정 · WPF 수신]" };
            var issues = DemoJsonValidator.Validate(body, true).Issues.Where(i => i.Severity == "ERROR").ToList();
            lines.AddRange(issues.Count == 0 ? new[] { "ERROR 없음" } : issues.Take(5).Select(i => $"ERROR {i.Path} — {i.Description}"));

            WpfNextPopupResponseDto? response = null;
            Exception? failure = null;
            if (string.IsNullOrWhiteSpace(body))
                failure = new WpfResponseFormatException("응답 본문이 비어 있습니다.", null, null);
            else
            {
                try { response = JsonSerializer.Deserialize<WpfNextPopupResponseDto>(body, ReceiveOptions); }
                catch (Exception exception) when (exception is JsonException or FormatException or NotSupportedException
                                                      or InvalidOperationException or OverflowException)
                {
                    var (deliveryId, popupId) = WpfResponseFormatException.TryReadPopupIds(body);
                    string location = exception is JsonException json
                        ? $"Path={json.Path ?? "(없음)"} Line={json.LineNumber?.ToString() ?? "-"} BytePos={json.BytePositionInLine?.ToString() ?? "-"}"
                        : "위치 확인 불가";
                    failure = new WpfResponseFormatException(
                        $"JSON 형식 오류({location}): {exception.GetType().Name}: {exception.Message}", deliveryId, popupId, exception);
                }
            }
            if (failure == null && response?.Popup != null)
            {
                try { createPopupOptions(response.Popup); }
                catch (Exception exception) { failure = exception; }
            }

            lines.Add("");
            lines.Add("[WPF 처리 · 실제 코드 실행 결과]");
            if (failure == null)
            {
                lines.Add(response?.Popup == null
                    ? "popup=null — 표시 대상 없음(정상), 장애 결과 없음."
                    : "역직렬화·표시 변환 통과 — 장애 결과 없음, 팝업 표시로 진행한다(실제 창 표시 단계는 여기서 실행하지 않음).\n※ Validator ERROR(계약 위반)여도 Agent는 거르지 않는다.");
                return string.Join("\n", lines);
            }
            lines.Add($"{(failure is WpfResponseFormatException ? "응답 처리 실패" : "표시 변환 실패")}: {failure.GetType().Name}");
            lines.Add("팝업을 띄우지 않고 장애 결과(resultCode=400)를 결과 큐에 넣어 바로 전송한다.");
            WpfResultItemDto? error = PopupErrorResult.FromQueryFailure(failure, response);
            if (error == null)
            {
                lines.Add("(장애 결과 대상 아님)");
                return string.Join("\n", lines);
            }
            error.ResultId = ResultId;
            error.ClosedAt = null;
            lines.Add("");
            lines.Add($"[후속 요청] POST {ResultPath}");
            lines.Add(JsonSerializer.Serialize(error, Indented));
            lines.Add(error.DeliveryId == null
                ? "deliveryId 미확보 — 서버는 전달 건을 건드리지 않고 영수증만 남김, WPF는 다음 조회를 조회 간격까지 보류."
                : "확보한 deliveryId의 전달 건만 오류로 종료(완료·숨김 아님, 유예).");
            return string.Join("\n", lines);
        }

        /* ■ 결과 저장 — 정상 팝업을 닫은 결과(CLOSED)에 서버가 장애 응답을 돌려준 경우 */
        private static IEnumerable<Scenario> SaveScenarios()
        {
            string requestBody = new JsonObject
            {
                ["resultId"] = ResultId, ["deliveryId"] = DeliveryId, ["popupId"] = PopupId, ["resultType"] = "CLOSED",
                ["displayedAt"] = "2026-11-30T10:00:00+09:00", ["closedAt"] = "2026-11-30T10:00:12+09:00"
            }.ToJsonString(Indented);
            string wpfRequest = HttpRequest(ResultPath, requestBody);
            string Body(string status, string? nextStatus, string? code, string? message)
            {
                var o = new JsonObject { ["resultId"] = ResultId, ["status"] = status };
                if (nextStatus != null) o["nextStatus"] = nextStatus;
                if (code != null) o["code"] = code;
                if (message != null) o["message"] = message;
                return o.ToJsonString(Indented);
            }
            Scenario Save(string id, string label, string handling, int status, string reason, string? body, string wpf)
                => new(SaveCategory, id, label, wpfRequest, ServerSide(ResultPath, $"resultId={ResultId} resultType=CLOSED", handling),
                    HttpResponse(status, reason, body), (body == null ? $"HTTP {status} 수신" : $"HTTP {status} 수신\n{body}") + "\n\n[WPF 처리]\n" + wpf,
                    requestBody, body ?? $"(본문 없음 · HTTP {status})");

            const string Held = "미종결 → 큐에 보관. 다음 전송 때 같은 resultId·같은 본문으로 재전송(서버는 DUPLICATE로 중복 저장 방지).\n미전송 결과가 남아 있어 새 팝업 조회를 보류한다.";
            yield return Save("SAVE-01", "RETRYABLE_ERROR (R5030, 일시 장애)", "저장 전 일시 장애(DB 연결 등) → 롤백, 영수증 없음 (X-Reference-Result: retryable)",
                200, "OK", Body("RETRYABLE_ERROR", null, "R5030", "일시적인 서버 오류로 처리하지 못했습니다. 다시 전송해 주세요."), Held);
            yield return Save("SAVE-02", "INTERNAL_ERROR (R5000, 원인 미확정)", "원인 미확정 내부 오류 → 롤백, 영수증 없음 (X-Reference-Result: internal)",
                200, "OK", Body("INTERNAL_ERROR", null, "R5000", "서버 처리 중 오류가 발생했습니다."),
                $"미종결 → 보관하고 같은 resultId로 재전송. 단 세션당 {PopupResultQueue.MaxInternalErrorAttemptsPerSession}회까지만 —\n상한에 이르면 큐에서 지우고 다음 결과·조회로 넘어간다.");
            yield return Save("SAVE-03", "REJECTED R4001 (유효하지 않은 전달 건)", "deliveryId·popupId 조회 실패 → 저장 거절 (X-Reference-Result: reject-R4001)",
                200, "OK", Body("REJECTED", null, "R4001", "유효하지 않은 전달 건"),
                "종결(영구 업무 오류) → 큐에서 제거, 사유(code·message)는 로그로만 남긴다. 재전송하지 않는다.\n다음 조회는 그대로 진행.");
            yield return Save("SAVE-04", "DUPLICATE (같은 resultId 재전송)", "같은 resultId 영수증이 이미 있음 → 다시 저장하지 않고 DUPLICATE\n(전달 건 상태는 보지 않음. 응답 유실·RETRYABLE 뒤 재전송의 정상 결과)",
                200, "OK", Body("DUPLICATE", "AVAILABLE", null, null),
                "저장 성공과 같게 종결 → 큐에서 제거. nextStatus로 다음 조회를 정한다(AVAILABLE이면 바로 조회, EMPTY면 조회 간격 대기).\n재전송은 항상 같은 resultId·같은 본문이라 정상 복구 경로다.");
            yield return Save("SAVE-05", "REJECTED R4002 (다른 resultId로 재저장)", "같은 전달 건에 다른 resultId 결과가 이미 저장됨 → 거절 (X-Reference-Result: reject-R4002)\n※ 같은 resultId 재전송이면 SAVE-04 DUPLICATE",
                200, "OK", Body("REJECTED", null, "R4002", "이미 결과가 저장된 전달 건"),
                "종결 → 큐에서 제거(로그만). 재전송하지 않는다.\n정상 흐름에서는 나오지 않는다(재전송은 같은 resultId라 DUPLICATE). 같은 전달 건에 결과를 새로 만들어 보낸 경우(클라이언트 결함·수동 호출)의 신호.");
            yield return Save("SAVE-06", "REJECTED R4004 (팝업·결과 유형 불일치)", "TEXT 팝업에 SUBMITTED 등 맞지 않는 결과 유형 → 거절 (X-Reference-Result: reject-R4004)",
                200, "OK", Body("REJECTED", null, "R4004", "팝업 유형과 결과 유형이 맞지 않습니다."),
                "종결 → 큐에서 제거(로그만). 재전송하지 않는다.");
            yield return Save("SAVE-07", "ACCEPTED + R2001 (nextStatus 생략)", "저장 성공, 다음 후보 확인 실패 → nextStatus 생략 (X-Reference-Result: next-unknown)",
                200, "OK", Body("ACCEPTED", null, "R2001", "결과는 저장했으나 다음 팝업 유무를 확인하지 못했습니다."),
                "저장 종결 → 큐에서 제거. nextStatus가 EMPTY가 아니므로 바로 다음 조회를 한다.");
            yield return Save("SAVE-08", "응답 resultId 불일치", "다른 결과의 응답을 돌려줌(서버 버그 모사)",
                200, "OK", Body("ACCEPTED", "AVAILABLE", null, null).Replace(ResultId, "00000000-0000-4000-8000-000000000000"),
                $"이번에 보낸 resultId와 달라 종결로 보지 않는다(잘못된 응답) → 보관·재전송.\n세션당 {PopupResultQueue.MaxInvalidResponseAttemptsPerSession}회 상한에 이르면 큐에서 지운다.");
            yield return Save("SAVE-09", "HTTP 400 (요청 JSON 오류)", "본문 JSON 구문·역직렬화 실패 → 400, 저장 없음 (X-Reference-Result: http400)",
                400, "Bad Request", null,
                "같은 본문은 다시 보내도 400이므로 종결로 보고 큐에서 지운다(로그만). 뒤 결과·조회를 막지 않는다.");
            yield return Save("SAVE-10", "HTTP 401 (토큰 만료)", "토큰 검증 실패 → 401, 저장 없음 (X-Reference-Result: http401)",
                401, "Unauthorized", null,
                "인증 갱신(재로그인) 후 같은 요청 1회 재전송. 다시 실패하면 보관하고 다음 전송에서 재시도(상한 없음).");
            yield return Save("SAVE-11", "HTTP 500 (서버 오류)", "결과 저장 처리 예외 → 500, 저장 없음 (X-Reference-Result: http500)",
                500, "Internal Server Error", null,
                "보관 → 다음 전송에서 같은 resultId로 재전송(5xx·타임아웃·연결 끊김은 상한 없이 복구 주기로 계속).\n미전송 결과가 남아 새 팝업 조회를 보류한다.");
        }
    }
}
