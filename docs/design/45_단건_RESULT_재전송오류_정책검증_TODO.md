# 45. 단건 RESULT 재전송과 오류 분류 후속 정책 검증 TODO

기준일: 2026-10-13 (KST).  
상태: **진행중 · 2026-11-11 통합 복구 주기·결과 우선(A안) 확정·WPF 반영(3사이클, 401·로그인 실패 복구 진입), 예외 정책(45-3)·실환경 검증 대기**.

Trello: [TODO45 단건 RESULT 재전송과 오류 분류 후속 정책 검증](https://trello.com/c/SJnAYy3F/51-%EC%A0%95%EC%B1%85-%EA%B5%AC%EC%B2%B4%ED%99%94-result-%EC%9E%AC%EC%A0%84%EC%86%A1%ED%95%AD%EB%AA%A9%EB%B3%84-%EC%98%A4%EB%A5%98-%EB%B6%84%EB%A5%98). 원본 목록: 진행 프로세스 구체화 완료. Git 반영 후 진행 확정 목록으로 이동한다.

## 범위와 기존 과제 구분

TODO34·35·39에서 구현한 결과 상태·큐·복구를 다시 구현하는 과제가 아니다. 단건 전환 후 남은 최종 장애 정책 결정과 실제 서버·WPF 오류 분기 증거를 관리한다.

이번 반영은 TODO 문서와 카드 관리만 수행한다. 코드 변경·새 DB 적용·환경 배포·테스트 실행은 포함하지 않는다. 원본 카드의 아이디어/보류 표기는 제안 당시 이력이며 현재는 구체화·검토 착수를 진행 확정으로 관리한다. 숫자·필드·정책 선택이 필요한 항목은 아래에서 결정한다.

## 작업 목록

- [x] 45-1 HTTP 오류/네트워크·타임아웃과 HTTP 2xx의 status/code를 최신 단건 계약으로 대조한다. results[] 배치 계약을 전제로 하지 않는다.
- [x] 45-2 ACCEPTED/DUPLICATE·REJECTED·RETRYABLE_ERROR/INTERNAL_ERROR별 큐 종결·보존·재시도·조회 진행 기준을 확인한다.
- [x] **결정(2026-11-11)** 45-3 HTTP400 실행중 격리, INTERNAL_ERROR 실행당3회 소진 뒤 조회 허용 등 현재 임시 예외를 최종 정책으로 채택/변경할지 결정한다. 기간·횟수·간격·보존기간을 임의 확정하지 않는다.
- [x] **정책 결정** 45-4 결과 우선(A안): 복구 대상 미종결 결과가 남으면 결과 재전송을 우선하고 다음 단건 팝업 조회를 보류한다. 단건 순차·메모리 전용·종료 시 유실 수용은 기존 결정 유지. **코드·실환경 정합성은 별도 미완료**.
- [x] 45-5 저장 성공·후보 확인 실패(WPF_NEXT_STATUS_UNKNOWN), 응답 유실·중복 제출·같은 ID 다른 본문 및 유예시각 미연장의 정책/검증 범위를 구분한다.
- [ ] 45-6 실제 서버와 WPF에서401·426·5xx·업무 오류의 분기/로그/메모리 큐 보관·소멸을 확인한다. TODO39 자동검증 완료 항목은 그 증거를 재사용하고 실환경 미확인만 보완한다.
- [ ] 45-7 코드·명세·예제·Excel·Word/PDF의 최신 code/message와 동작을 대조하고 결정·구현·실행검증 상태를 각각 기록한다. — 2026-11-03 대조: code/message 대조 자체는 2026-10-17 완료, 45-6 실환경 실행 뒤 상태 기록하고 닫음.
  - 2026-10-17(TODO53-1·53-2): 서버 Java code 상수와 계약서 code 표를 대조하고 Excel RESULT_RESPONSE·Word/PDF를 같은 기준으로 동기화. 45-3·45-4 정책 결정과 실서버 실행 검증(45-6)이 남아 열린 상태 유지.
  - 2026-11-11 산출물 동기화: 복구 3사이클·401 복구·장애 결과(§10.10)·45-3(400 종결·상한 도달 삭제)을 Word·PDF(Markdown에서 재생성, Word로 PDF 내보내기)·Excel(개요·RESULT_REQUEST에 resultCode/resultDesc 행·RESULT_RESPONSE 처리 기준·잘못된 2xx 응답 행)·ERD 스냅샷 20261111(19 테이블·245 컬럼)에 반영. 45-6 실환경 검증이 남아 열린 상태 유지.

## 추가 결정 (2026-11-11) — 복구 사이클 최대 3회 (2회 결정 대체)

- **확정:** 아래 2사이클 결정을 3사이클로 다시 변경한다. 10초 간격 3회 → 30분 → 10초 간격 3회 → 30분 → 10초 간격 3회(복구 재시도 총 9회), 이후 1시간마다 1회 재시도하며 처음 사이클로 자동 복귀하지 않는다.
- 다음 복구 요청까지의 대기 순서: `10초 → 10초 → 10초 → 1,810초 → 10초 → 10초 → 1,810초 → 10초 → 10초 → 3,600초 → 3,600초 → …`. 사이클 사이 대기는 기존 계산(30분+10초, 30분 휴식 뒤 다음 사이클의 첫 10초)을 유지한다.
- 최초 정상 요청 실패 미포함, 해당 API 단계 성공 시 초기화, 복구 중 일반 조회 보류 등 아래 2사이클 결정의 나머지 기준은 그대로다.
- **구현:** `PopupPollingRecovery.MaxCycles` 5→3, 주석 갱신. `Popup.RecoveryTests`에 12회 대기 순서(3·4회, 6·7회, 9·10회 경계와 1시간 반복)와 0~11단계 성공 초기화 검증. `POL-12.md`·`POLICY.md`·`POPUP_INTERFACE_SPEC.md`·`popup-frameWork/README.md`의 5사이클 설명도 3사이클로 정합화했다.
- **남은 구현:** 조회 401 재인증 실패·로그인 실패·결과 전송 401 실패의 통합 복구 진입(아래 '현행과의 차이')은 이번 변경 범위가 아니며 대기 상태다. → 같은 날 아래 '구현 (2026-11-11) — 401·로그인 실패 통합 복구 진입'에서 반영.

## 구현 (2026-11-11) — 401·로그인 실패 통합 복구 진입

- **코드 경로 확인:** 로그인 실패는 두 갈래로 올라온다. 연결 오류·5xx·타임아웃은 `SsoAuthHeaderProvider.LoginAsync()`가 그대로 전파해 기존 `IsTransient` 복구로 들어간다. SSO 거절·필수 태그 없음·로그인 API 4xx는 토큰 없이 요청을 보내고, 서버 401 → `OnUnauthorizedAsync` 재로그인 1회 → 다시 401이면 `HttpRequestException(401)`로 올라온다. 따라서 조회 단계의 "1회 재인증 후 401"을 복구 대상으로 넣으면 로그인 실패도 같은 사이클을 탄다.
- **결과 전송 401:** `PopupResultQueue.FlushAsync()`는 400 외 전송 예외를 모두 미종결(Blocked)로 보관하고, `MainWindow`는 Blocked면 조회를 보류하고 `NextDelay()`로 복구 예약한다. 401도 이 경로라 코드 변경 없이 통합 주기가 적용된다(같은 resultId 유지).
- **변경:** `PopupPollingRecovery.IsRecoverable()` 추가(`IsTransient` + HTTP 401). `MainWindow.LoadAndShowAvailablePopupsAsync()`의 조회 예외 분기를 `IsRecoverable`로 바꿨다. 로그인 단계의 실패 전파 기준(`IsTransient`)은 바꾸지 않는다. 400·403·데이터 오류는 정상 조회 간격, 426은 기존 업데이트 안내·종료.
- **중복·무한 재시도 방지:** 별도 타이머를 만들지 않고 기존 일회성 `_pollingTimer` 하나로 다음 요청만 예약한다. 401 재인증은 요청당 1회(`SendWithAuthAsync` retried 플래그) 그대로다. 조회 성공 시 `Reset()`.
- **결과→조회 단계 횟수 분리(같은 날 보완):** 결과 재전송이 저장에 성공하면(`nextStatus`가 EMPTY·AVAILABLE·생략 모두) 결과 단계 복구 성공으로 보고 횟수를 초기화한다. 이어지는 조회가 실패하면 조회 단계 복구를 1회(10초)부터 따로 센다. 이전에는 EMPTY만 초기화하고 AVAILABLE·생략은 조회 성공까지 결과 단계 횟수를 이어 셌다. 저장한 결과가 없는 빈 큐는 조회 복구 횟수를 건드리지 않으며, 미종결 결과가 있으면 조회하지 않으므로 '결과 전송 성공만으로 조회 복구 초기화 금지'와 충돌하지 않는다.
- **검증:** `Popup.csproj` 빌드 경고·오류 0. `Popup.RecoveryTests` 210건(반복 401 응답 예외가 복구 대상, HTTP 상태별 복구 분류, 426·JSON 제외), `Popup.BehaviorTests` 1,730건(실제 `MainWindow` 흐름에서 조회 401 → 10초 복구 예약, 403·400 → 정상 간격, 결과 전송 401 → 조회 보류·10초 복구 예약, 결과 단계 3회 소진 후 AVAILABLE·nextStatus 생략 저장 성공 → 이어진 조회 실패가 1,810초가 아닌 10초), `ApiDemoTests` 124건 통과. 두 검증 프로젝트는 Git 제외 로컬 프로젝트다. 실제 SSO·서버로 401·로그인 실패를 만드는 실환경 실행과 폐쇄망 확인은 미실행.

## 추가 결정·구현 (2026-11-11) — 잘못된 2xx 결과 응답 실행당 3회 상한

- **배경:** 결과 전송에서 HTTP 2xx인데 응답 내용이 잘못된 경우(빈 본문·JSON 오류·응답 resultId 불일치·status 누락/미지원 값)는 미종결로 보관하고 조회를 보류했다. 상한이 없어 서버 응답 오류가 계속되면 그 실행 동안 1시간 주기 재전송만 반복하고 새 팝업을 받지 못한다(복구 무한 루프).
- **즉시 무시안 기각:** 서버가 저장하지 못한 상태에서 바로 무시하면 전달 건이 OPEN으로 남아(POL-10-03) 유예 없이 다음 조회에서 같은 팝업이 다시 내려오고, 닫을 때마다 같은 오류가 나면 사용자 화면에서 같은 팝업이 반복된다. 결과도 유실된다.
- **확정:** 같은 resultId를 실행당 3회(`PopupResultQueue.MaxInvalidResponseAttemptsPerSession`)까지만 재전송한다. 3번째 잘못된 응답에서 이번 실행의 전송 대상에서 빼고(메모리 보관 유지) 그 Flush에서 바로 다음 결과로 넘어가며 조회를 막지 않는다. 일시 오류면 재전송으로, 서버가 이미 저장했다면 DUPLICATE로 정상 종결된다. 상한 도달 시 resultId·deliveryId·popupId와 응답 요지를 로그로 남긴다.
- **상한 미적용:** 응답 없음(타임아웃·연결 끊김)·5xx·401·RETRYABLE_ERROR는 일시 장애라 상한 없이 통합 복구 주기로 계속 재전송한다. HTTP 400 격리·INTERNAL_ERROR 3회 상한(45-3 임시 예외)은 그대로다.
- **남는 위험:** 상한에 걸린 결과가 서버에 저장되지 않았다면 같은 팝업이 다시 내려올 수 있다(서버 응답 오류가 원인이라 클라이언트에서 막을 수 없음). 팝업 조회 응답이 비거나 깨진 경우는 기존대로 복구 대상이 아니며 정상 조회 간격을 기다린다.
- **구현:** `PopupResultQueue`에 resultId별 잘못된 응답 횟수(`_invalidResponseAttempts`)와 `CountInvalidResponse()` 추가. `FlushAsync()`에서 `JsonException`·`InvalidOperationException`(빈 본문)을 이 횟수로 세고, `Settle()`에서 resultId 불일치·응답 null·status 누락/미지원 값을 센다. 종결 시 횟수를 지운다.
- **검증:** `Popup.csproj` 빌드 경고·오류 0. `Popup.RecoveryTests` 231건(유형 6종 각각 3회 재전송·2회 보류 후 3회째 조회 허용·보관 유지·뒤 결과 전송, RETRYABLE_ERROR·503은 5회 모두 재전송, 잘못된 응답 뒤 ACCEPTED 정상 종결), `Popup.BehaviorTests` 1,730건, `ApiDemoTests` 124건 통과. 실제 서버 응답 오류 재현·폐쇄망 확인은 미실행.

## 결정 (2026-11-11) — 45-3 임시 예외 최종 정책

- **HTTP 400 결과: 종결·삭제(변경).** 결과 API의 400은 요청 JSON 문법·역직렬화 오류라 같은 본문을 다시 보내도 같다. 이전에는 이번 실행에서만 전송 제외하고 메모리에 남겼으나, 종결로 보고 큐에서 지운다(resultId·deliveryId·popupId 로그). 뒤 결과 전송·조회를 막지 않는다. 장애 결과가 400이면 기존대로 다음 조회는 조회 간격 대기(HoldNextQuery).
- **INTERNAL_ERROR: 실행당 3회 후 조회 허용(현행 확정).** 복구 주기 간격으로 3회 재전송, 넘으면 이번 실행에서 빼고(실행 동안 보관, 종료 시 유실) 조회 허용. 잘못된 2xx 응답 3회 상한과 같은 기준.
- **보완(같은 날): 상한 도달 시 삭제.** INTERNAL_ERROR 3회·잘못된 2xx 응답 3회 상한에 이르면 이전처럼 실행 동안 메모리에 남기지 않고 큐에서 지운다(로그). 저장되지 않을 결과를 다시 보내지도 않으면서 들고 있을 이유가 없어 400과 같은 기준(저장되거나 지운다)으로 맞췄다. 3번째 응답을 받은 그 Flush에서 지우고 다음 결과·조회로 넘어가므로 이전보다 보류가 한 번 줄어든다. `PopupResultQueue.Discard()`·`ReachedRetryLimit()`, 전송 대상 필터 제거. RecoveryTests 255건(INTERNAL_ERROR 2회 보류 후 3회째 삭제·조회 허용, 잘못된 응답 6종 상한 삭제)·BehaviorTests 1,736건·ApiDemoTests 124건 통과.
- **같은 resultId 다른 본문: 비교 없이 DUPLICATE(현행 확정).** WPF는 재전송 때 본문을 다시 만들지 않는다. 서버·DB 변경 없음.
- 보존 기간은 2026-10-28 메모리 전용 결정을 따른다. 다중 PC 정책은 이 결정 범위 밖(미결 유지).
- **구현:** `PopupResultQueue` 400 분기에서 `_quarantined` 집합을 없애고 항목·횟수 기록을 지운다. 주석·인터페이스 명세 §12.1·WPF_POPUP_ALL_SPEC·POL-12·POLICY·WPF README 정합화.
- **검증:** `Popup.csproj` 빌드 경고·오류 0, `Popup.RecoveryTests` 254건(400 결과 종결·삭제, 뒤 결과 종결, 재전송 없음, 이후 결과 막지 않음), `Popup.BehaviorTests` 1,736건, `ApiDemoTests` 124건 통과. 실환경 미실행.

## 추가 결정·구현 (2026-11-11) — 조회 응답 처리 실패 시 장애 결과(resultCode=400) 전송

- **결정:** HTTP 200 조회 응답을 WPF가 처리하지 못하면(빈 본문·JSON 구문/형식 오류·받은 팝업의 표시 변환·표시 실패) 아래 '장애 결과 식별·설명 길이' 정책대로 장애 결과를 결과 API로 보낸다. HTTP 오류(400·401·403·5xx)는 대상이 아니다.
- **다음 조회(결정):** deliveryId를 확보해 보낸 장애 결과가 저장되면 서버가 그 전달 건을 오류로 닫으므로 저장 응답 `nextStatus`를 따른다. deliveryId 없이 저장됐거나 저장되지 못하고 종결(REJECTED·HTTP 400 격리·잘못된 응답 상한)되면 같은 깨진 응답을 바로 다시 받지 않도록 `nextStatus`와 관계없이 최신 조회 간격을 기다린다. 전송 실패는 일반 결과와 같은 보관·조회 보류·통합 복구 주기.
- **서버(결정: Git 서버도 수용):** `WpfResultRequest`에 `resultCode`·`resultDesc` 추가, `resultCode`가 있으면 장애 결과 검사(400만, `resultDesc` 필수·UTF-8 1,000 Byte 이하, `resultType` 동봉 금지, deliveryId·popupId 선택). `WpfResultProcessor.processError()`가 완료·숨김·표시 정보를 바꾸지 않고, deliveryId가 있으면 소유·팝업 일치·미종료 확인 후 그 전달 건만 `RESULT_TYPE=ERROR`로 종료(재노출 유예), 없으면 영수증만 남긴다. 영수증은 `insertErrorReceipt`(`RESULT_TYPE=ERROR`·`RESULT_CODE=400`·`RESULT_DESC`). 응답·nextStatus 규칙은 일반 결과와 같다.
- **DB:** `db/oracle/24_wpf_error_result_oracle.sql` — `WPF_RESULT_RECEIPT.POPUP_ID` NULL 허용, `RESULT_DESC VARCHAR2(1000 BYTE)` 추가, `CK_WPF_RESULT_TYPE`에 `ERROR`. `01_popup_schema_oracle.sql`에도 반영. 원격 개발 DB 2026-11-11 적용(확인 쿼리: 컬럼 1·POPUP_ID NULL 허용·제약에 ERROR).
- **WPF:** `PopupApiService.SendWithAuthAsync()`가 2xx 본문을 문자열로 읽어 역직렬화하고, 빈 본문·JSON 오류는 위치(Path·Line·BytePosition)와 (구문이 맞으면) `popup.deliveryId`·`popupId`를 담은 `WpfResponseFormatException`(InvalidOperationException 상속)으로 올린다. `MainWindow.BuildErrorResult()`가 이 예외 또는 표시 변환·표시 실패에서 `PopupErrorResult.Create()`로 장애 결과를 만들어 큐에 넣고 바로 전송한다. `PopupErrorResult.TruncateUtf8()`은 문자(서로게이트 쌍 포함)를 중간에서 자르지 않고 1,000 Byte 안으로 앞쪽을 남긴다. `WpfResultItemDto`에 `ResultCode`·`ResultDesc`(null이면 생략), `ResultType`·`DeliveryId`·`PopupId`는 null이면 생략. `PopupResultQueue`는 `ResultFlushOutcome.HoldNextQuery`로 다음 조회 보류를 알린다. Demo 게이트웨이도 같은 처리.
- **검증:** 서버 `:service:core:test` 197건(DB 실연동 9건 건너뜀)·`:web:api:test` 64건 통과(처리기: 전달 건 오류 종료·완료 미변경, deliveryId 없음 영수증만, 멱등·남의/다른 팝업/종료 전달 건 거절 / 컨트롤러: 식별자 미확보 장애 결과 통과, 코드≠400·resultType 동봉·설명 없음·1,002 Byte 거절, 1,000 Byte 통과). WPF `Popup.csproj` 빌드 경고·오류 0, `Popup.RecoveryTests` 254건(UTF-8 999/1,000/1,001·한글·이모지 경계, 장애 결과 직렬화, 빈 본문·형식·구문 오류의 위치·식별자·원본 미포함, HoldNextQuery), `Popup.BehaviorTests` 1,736건(실제 MainWindow: 구문 오류 → deliveryId 없는 장애 결과 1건·재조회 없이 조회 간격, 형식 오류 + EMPTY → deliveryId 포함·대기, 형식 오류 + AVAILABLE → 즉시 1회 재조회), `ApiDemoTests` 124건, `PopupWindowTests` 547건 통과. 실제 서버 기동 상태의 장애 결과 왕복·폐쇄망 서버 수용 여부는 미실행.
- **실서버 왕복(2026-11-11):** 로컬 서버(74ddaf2) + 원격 개발 DB, E1001 프로토타입 로그인. 표시 대상 팝업이 없어 임시 OPEN 전달 건(`E2E-DLV-ERR-1`, `SAMPLE-TEXT-001`)으로 확인. deliveryId 있는 장애 결과 ACCEPTED → 전달 건 DONE·`ERROR`·30분 유예, 영수증 `ERROR`·`400`·한글 설명 정상, 팝업 완료 `N` 유지. 재전송 DUPLICATE, 종료 전달 건 `WPF_DELIVERY_COMPLETED`, 팝업 불일치 `WPF_INVALID_DELIVERY`, 식별자 없음 ACCEPTED(`POPUP_ID` NULL), 1,000 Byte ACCEPTED·1,002 Byte·resultType 동봉·코드 500 REJECTED. 테스트 행 삭제(잔여 0). WPF 실행 파일이 실서버의 깨진 응답을 받는 흐름은 재현 불가로 미실행(가짜 HTTP 동작 테스트로 대체).
- **남은 확인:** 폐쇄망 결과 저장의 식별 필드명(`requestId`)·nullable·UTF-8 Byte 수용 여부 대조, (Excel·Word·PDF·ERD 반영은 2026-11-11 완료, 45-7 참고).

## 추가 결정 (2026-11-11) — 복구 사이클 최대 2회 (3회 결정으로 대체됨)

- **확정:** 기존 최대 5사이클을 최대 2사이클로 변경한다. 최초 정상 요청 실패는 복구 횟수에 포함하지 않으며, 각 사이클은 10초 간격 3회로 총 6회 복구 재시도한다.
- 1사이클과 2사이클 사이의 대기는 한 번이며 기존 계산인 30분+10초(1,810초)를 유지한다. 2사이클 소진 후에는 60분마다 1회 재시도하고 처음 2사이클로 자동 복귀하지 않는다.
- 다음 복구 요청까지의 대기 순서: `10초 → 10초 → 10초 → 1,810초 → 10초 → 10초 → 3,600초 → 3,600초 → …`. 각 값은 직전 시도 실패 후의 대기 시간이며 API 실행 시간은 별도다.
- 해당 API 단계의 복구 성공 시 초기화, 결과 전송 성공만으로 조회 복구 초기화 금지, 복구 중 일반 조회 보류, 수동 실패·신규 결과 적재 시 기존 자동 예약·카운터 유지 기준은 변경하지 않는다.
- **현재 구현과 차이:** 정적 검토 기준 `popup-frameWork/Popup/Services/PopupPollingRecovery.cs`의 `MaxCycles=5`는 아직 변경하지 않았다. 이번 반영은 TODO·변경 이력만이며 구현 완료가 아니다.
- **구현 시 확인:** `PopupPollingRecovery.NextDelay()`의 상한을 2로 조정하고 `Reset()` 및 `MainWindow.LoadAndShowAvailablePopupsAsync()`의 호출 경로에서 6회 소진 이후 60분 유지와 단계별 성공 초기화를 확인한다. 3·4회 경계와 6·7회 경계, 60분 반복, 성공 후 첫 10초 복귀를 가짜 시계/단위 테스트로 검증한다.
- **영향:** WPF 복구 상한 변경. API 필드·응답 상태·DB 변경은 필요 없다. 구버전 Agent는 5사이클 동작을 유지한다. `POLICY.md`·`POL-12.md`·`POPUP_INTERFACE_SPEC.md`의 기존 5사이클 설명은 후속 정합화 대상이며 이번 확정값은 2사이클이다.
- **구현 전 결정:** 추가 결정 없음. Astra 자문으로 사이클 수·대기 경계를 확인했다. 빌드·자동 테스트·실행·폐쇄망 검증은 미실행.

## 추가 결정 (2026-11-11) — 장애 결과 식별·설명 길이

상태: **정책 확정 / 2026-11-11 WPF·Git 서버·API 계약·원격 개발 DB 반영(위 '조회 응답 처리 실패 시 장애 결과' 절), 실서버 왕복·폐쇄망 대조 대기**. 이번 보완은 통합 정합성 검토 후 확정한 조회 추적 ID 제외와 resultDesc 길이를 기록한다. 아래 두 항목은 구현 전 미결 사항으로 다시 올리지 않는다.

### 확정 정책

- **별도 조회 추적 ID를 추가하지 않는다.** 현재 조회 응답은 requestId를 제공하지 않는다. 확보 가능한 `popup.deliveryId`로 전달 건을 식별하므로 조회 시 requestId 채번·요청 전달·응답 헤더 추가는 이번 범위에서 제외한다.
- `deliveryId`를 확보하면 장애 결과에 포함한다. 식별 가능한 전달 건은 오류 종결로 처리하며 사용자 완료로 기록하지 않는다.
- JSON 파싱 실패 등으로 `popupId`·`deliveryId`를 식별할 수 없으면 null 또는 생략한다. 식별자 미확보만으로 장애 결과 전송을 막지 않으며, 임의의 전달 건을 완료시키지 않는다.
- 결과 자체의 식별자는 WPF에서 생성하고 같은 결과 재전송 시 동일 ID·본문을 유지한다. Git 계약의 `resultId`와 폐쇄망 결과 저장에서 사용하는 `requestId` 명칭을 구분하며, 이번 결정으로 필드를 개명하거나 조회 추적 ID로 혼용하지 않는다.
- **`resultDesc`는 UTF-8 최대 1,000 Byte이며 저장 규격은 `VARCHAR2(1000 BYTE)`다.** 오류 내용과 확보 가능한 JSON 위치 정보를 담고 원본 JSON 전체는 넣지 않는다. 문자 수 1,000자 제한으로 해석하지 않는다.
- 장애 결과의 `resultId`·`resultCode=400`·`resultDesc` 필수, `resultType` null/생략 허용 및 임의 CLOSED 생성 금지라는 확정 정책을 유지한다.

### 구현 시 확인할 사항

- [x] `popup-frameWork/Popup/Services/PopupApiService.cs`의 `GetNextPopupAsync()`·`SendWithAuthAsync()`, `MainWindow.xaml.cs`의 `LoadAndShowAvailablePopupsAsync()`: 파싱·변환·표시 실패 단계에서 확보한 popupId·deliveryId만 장애 결과 생성 경로에 넘긴다. 조회 추적 ID를 새로 요구하지 않는다. — 2026-11-11 반영(위 '조회 응답 처리 실패 시 장애 결과' 절).
- [x] `popup-frameWork/Popup/Dtos/WpfResultDtos.cs`와 결과 생성 경로: 장애 결과의 nullable 식별자·resultType 및 resultCode·resultDesc를 연결한다. 현재 DTO의 기본 CLOSED가 장애 결과에 들어가지 않는지 확인한다. — 2026-11-11 반영(위 '조회 응답 처리 실패 시 장애 결과' 절).
- [x] 오류 설명은 핵심 오류·JSON 위치를 우선해 UTF-8 1,000 Byte 안으로 구성한다. 초과 설명을 제한할 때 UTF-8 문자 중간이 잘리지 않고 필수 설명이 남는지 확인한다. 최초 적재 전에 본문을 확정하며 재전송 때 설명·ID를 다시 만들지 않는다. — 2026-11-11 반영(위 '조회 응답 처리 실패 시 장애 결과' 절).
- [x] `PopupResultQueue.Enqueue()`·`FlushAsync()`·`Settle()`: 식별자 없는 장애 결과도 기존 결과 전송 정책을 적용하고, 동일 결과 재전송의 ID·본문이 유지되는지 확인한다. — 2026-11-11 반영(위 '조회 응답 처리 실패 시 장애 결과' 절).
- [x] API 계약 영향: `docs/interfaces/POPUP_INTERFACE_SPEC.md`에는 장애 결과 필드·nullable 예외·1,000 Byte 제한의 후속 반영이 필요하다. 폐쇄망 결과 식별 필드명은 실제 계약과 대조한다. 기존 일반 결과의 필수조건을 임의로 완화하지 않는다. — 2026-11-11 반영(위 '조회 응답 처리 실패 시 장애 결과' 절).
- [ ] 구버전 영향: 현재 Git DTO·계약은 장애 결과를 지원하지 않으므로 구서버의 수용을 가정하지 않는다. 실제 서버의 nullable 필드·UTF-8 Byte 수용 여부를 확인하되 Oracle DDL·SQL·서버 내부 업무 설계는 이 작업에서 다루지 않는다. — 2026-11-11: Git 서버는 수용하도록 반영. 폐쇄망 서버의 수용 여부는 확인 대기.
- 완료 기준·검증 방법: 식별자 확보/일부 확보/전부 미확보 사례, JSON 위치 미확보 사례, ASCII·한글·이모지가 섞인 999/1,000/1,001 Byte 경계를 검증한다. 전송 직전 resultDesc가 1,000 Byte 이하이고 문자 손상이 없어야 하며, 원본 JSON 전체·임의 CLOSED·신규 조회 추적 ID가 없어야 한다. 같은 장애 결과를 재전송할 때 ID·본문이 동일해야 한다.

### 구현 전 결정할 사항 및 검증 상태

- 위 두 항목의 추가 정책 결정은 없다. 실제 폐쇄망 필드명·수신 호환성 대조는 구현 시 확인할 사항으로 관리한다.
- 기준 소스: `857cc82885237db2dd2f89de259983c8e6e64641`. 정적 검토와 Astra 자문 후 확정한 내용을 문서에만 반영한다.
- 코드·API 명세·DB 변경 없음. 빌드·자동 테스트·로컬 실행·원격 DB·폐쇄망 실화면 검증은 미실행이며 구현 완료로 표시하지 않는다.

## 결정 (2026-10-13)

- 45-3·45-4의 **2026-10-13 당시 기록**: 디스크 큐를 포함한 당시 동작은 임시 기준이었고 최종 정책을 보류했다. 이후 2026-10-28 메모리 전용으로 변경했으며 2026-11-11에는 결과 우선(A안)·복구 주기를 확정했다. HTTP 400 격리·INTERNAL_ERROR 3회 예외는 여전히 미결이다.
- 같은 resultId 다른 본문 판정·보존 기간(45-5 정책 부분)도 같은 보류 대상이다(현재: 본문 비교 없이 DUPLICATE, 보존 기간 없음).

## 결정 (2026-11-11) — 확정 정책과 미결 예외

- **확정: A안 결과 전송 우선.** 복구 대상 결과 전송 장애(HTTP 401 재인증 실패, 5xx, 응답 없음·타임아웃, RETRYABLE_ERROR, 재시도 대상 INTERNAL_ERROR 등)에서는 미처리 결과를 메모리에 유지하고 **다음 단건 팝업 조회를 보류**한다. 같은 resultId·deliveryId·본문으로 재전송하며 종결 후 다음 조회 흐름을 재개한다. 정상 저장 응답 ACCEPTED/DUPLICATE에서 nextStatus=AVAILABLE은 즉시 조회, EMPTY는 정상 간격 대기, nextStatus 생략은 즉시 조회한다. REJECTED는 종결로 처리한다. nextStatus 누락만으로 장애를 판정하지 않는다.
- **확정: 통합 복구 주기.** 로그인 실패와 조회·결과 전송의 401 재인증 1회 실패를 포함한 복구 대상 장애는 10초 간격 3회 × 최대 3사이클(복구 재시도 총 9회, 2026-11-11 2사이클 결정 대체), 사이클 간 30분(현행 타이머 계산은 30분+10초), 소진 뒤 60분마다 1회 재시도한다. **소진 뒤 60분 주기를 유지하며 처음 사이클로 자동 복귀하지 않는다.** 복구 성공 시 횟수를 초기화한다. HTTP 400·426 등 복구 비대상 오류는 기존 별도 처리한다.
- **현행과의 차이(2026-11-11 반영):** `MainWindow.LoadAndShowAvailablePopupsAsync()`의 조회 401 재인증 실패는 정상 폴링 간격으로 돌아가던 것을 통합 복구 진입으로 바꿨다(`PopupPollingRecovery.IsRecoverable`). 로그인 실패는 같은 401 경로, 결과 전송 401은 기존 Blocked 경로로 통합 주기가 적용됨을 코드·테스트로 확인했다. `PopupPollingRecovery.NextDelay()`의 사이클 상한은 추가 결정에 따라 5에서 3으로 변경했다(2026-11-11).
- **미결(45-3) → 2026-11-11 확정(아래 '45-3 결정' 절):** HTTP 400 결과는 종결·삭제, INTERNAL_ERROR resultId별 실행당 3회 상한 후 조회 허용 유지, 같은 resultId 다른 본문은 비교 없이 DUPLICATE. 보존 기간은 2026-10-28 메모리 전용 결정(종료 시 유실 수용)을 따른다.
- **검증 상태:** 이번 결정은 정책·TODO 문서만 반영한다. WPF·서버·DB 코드 변경 없음, 빌드·자동 테스트·로컬 실행·원격 DB·폐쇄망 실화면 검증 미실행.

### 구현 시 확인할 사항 (별도 승인 후)

- `popup-frameWork/Popup/MainWindow.xaml.cs`의 `LoadAndShowAvailablePopupsAsync()`와 로그인 시작·재로그인 경로: 401 1회 재인증 실패 또는 로그인 실패 시 통합 복구 타이머 예약, 중복 타이머·무한 즉시 재시도 방지, 인증 회복 후 정상 조회 확인.
- `popup-frameWork/Popup/Services/PopupApiService.cs`의 `SendWithAuthAsync()`, `PopupResultQueue.cs`의 `FlushAsync()`·`Settle()`: 결과 전송 401 실패 후 동일 resultId 유지·큐 보관·조회 보류, 400 격리·INTERNAL_ERROR 상한 임시 예외 유지 여부 확인.
- `popup-frameWork/Popup/Services/PopupPollingRecovery.cs`의 `NextDelay()`·`Reset()`: 10초 3회×3사이클, 사이클 간 30분+10초, 총 9회 소진 후 60분 1회, 성공 시 초기화. `MaxCycles` 5→3 변경과 단위 테스트는 2026-11-11 반영 완료.
- API 계약/서버·DB: 이번 결정으로 필드·상태·DB 스키마 변경 없음. 결과 저장 멱등성과 nextStatus(저장 성공 후에만 제공) 기존 계약 유지. 구버전 Agent는 새 인증 복구 정책 미적용 상태로 남으므로 배포 버전별 동작을 구분한다.
- 완료 기준: 인증·조회·결과 전송의 복구 대상 오류에 통합 주기 적용, 복구 중 조회 보류 및 종결 후 재개, 400/426 별도 처리와 미결 예외의 보존을 자동 테스트로 확인하고 실환경 검증 여부를 별도 기록한다.

## 검증 결과 (2026-10-13)

실환경: 이 PC의 새 서버(local 프로파일, 프로토타입 로그인) + **원격 개발 DB(11g XE)** + 실제 WPF exe(API 모드, 가짜 SSO). 테스트 사용자 E1002·E1003만 쓰고 끝난 뒤 해당 기록과 게시 상태를 정리했다(잔여 0). 원격 개발 서버 배포는 하지 않았다.

| 항목 | 결과 | 근거 |
|---|---|---|
| 45-1 | HTTP 401(잘못된 토큰, WPF_UNAUTHORIZED)·426(최소 버전 미만)·400(배열 본문, WPF_BAD_REQUEST)과 HTTP 200의 REJECTED(WPF_INVALID_RESULT·WPF_INVALID_DELIVERY·WPF_DELIVERY_COMPLETED)·ACCEPTED·DUPLICATE가 단건 계약대로 응답 | 실환경 HTTP. 5xx·타임아웃·연결 끊김은 RecoveryTests(가짜 HTTP)로 확인, 실환경 장애 유발은 미실행 |
| 45-2 | ACCEPTED·DUPLICATE·REJECTED는 큐에서 제거(종결), RETRYABLE_ERROR·INTERNAL_ERROR(상한 전)·응답 없음·다른 resultId 응답은 보관 후 조회 보류, 400은 실행 중 격리 후 진행, 저장 결과의 nextStatus로 조회 진행(AVAILABLE 즉시·EMPTY 대기·생략 즉시) | RecoveryTests 158건·BehaviorTests 960건(TODO39), 실환경 ACCEPTED/AVAILABLE→다음 팝업 표시 |
| 45-5 | 저장 성공·후보 확인 실패는 status=ACCEPTED·nextStatus 생략·WPF_NEXT_STATUS_UNKNOWN(EMPTY 아님, 즉시 조회) / 응답 유실 후 재조회는 같은 deliveryId / 같은 resultId 재전송은 DUPLICATE(+nextStatus)이며 종료된 전달 건 오류로 판정하지 않음 / DUPLICATE는 처리 전에 반환되어 재노출 유예 시각을 연장하지 않음 / 같은 resultId 다른 본문은 정책 보류 | 서버 단위 테스트, 실환경 HTTP(재조회 deliveryId 동일, DUPLICATE+AVAILABLE, 다른 resultId WPF_DELIVERY_COMPLETED) |
| 45-6 | 실환경 HTTP로 401·426·400·업무 오류 분기와 API_REQUEST_LOG 기록 확인. 실제 WPF로 표시→닫기→결과 저장(TEXT 완료)→다음 팝업, 표시 중 조회 없음(요청 로그) 확인 | **남음**: 실제 WPF에서 401 재로그인·426 안내·5xx 복구 화면, 큐 파일 복원·삭제의 실화면 확인 |
| 45-7 | TODO46 계약 대조와 함께 정리 | TODO46 참조 |
## 완료 기준

최종 장애 결정값과 현재 임시 예외의 처리 여부가 명시되고 단건 결과 상태와 큐/조회 동작이 실제 연동 증거와 일치한다.

구현한 부분과 자동검증·실제 화면/원격 환경 확인을 구분하여 변경 이력과 Trello에 근거를 남긴다. 체크되지 않은 작업은 완료로 표시하지 않는다.

## 2026-11-30 후속 TODO — 백엔드 결과 API 구현 기준 및 연동 검증

상태: **문서화 완료 대상 · 구현/실환경 검증 대기**. 기존 계약 및 확정 정책 변경 없음. 기준 main `5825d2c`, 실제 Excel `docs/interfaces/WPF/WPF_SPEC_v3.11.xlsx` RESULT_REQUEST 16~17행/33행, RESULT_RESPONSE 6~10행/35행. 상세 원본: [계약서 §10.10·11·12·13](../interfaces/WPF/POPUP_INTERFACE_SPEC.md), [백엔드 장애 분기 정의서](../interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md), [POL-09](../policies/POL-09.md), [POL-12](../policies/POL-12.md). API Demo 보완 및 검증은 [TODO51 후속](51_DEMO_API_수동호출_팝업검증_TODO.md)과 함께 진행한다.

### 백엔드 담당자 전달용 핵심 계약 (확정)

HTTP 상태 코드, Agent 요청 resultCode, 서버 응답 status/code는 별개의 값이다. Agent는 HTTP 요청을 보내므로 서버에 HTTP 200/400을 반환하지 않는다. 정상 팝업 조회는 HTTP 200 + pollingIntervalSeconds + popup 객체 또는 명시 null(대상 없음은 정상), 조회 응답에 status/resultCode 없음.

| 방향/항목 | 필수 여부 및 처리 |
|---|---|
| Agent → 결과 API resultId | 필수, 재전송 시 동일 ID·본문 |
| Agent → 결과 API resultType | 일반 결과 필수(CLOSED/HIDDEN/LATER/SUBMITTED/VIDEO_WATCHED), 장애 결과에는 생략 |
| Agent → 결과 API resultCode/resultDesc | 일반 결과 둘 다 생략(200을 보내지 않음). HTTP 200 조회 응답 해석·변환·표시 실패 시에만 정수 400 및 설명(UTF-8 최대 1,000 Byte), 확보한 deliveryId/popupId만 전송 |
| 서버 → Agent resultId | 필수, 요청과 동일 |
| 서버 → Agent status | 필수 string, ACCEPTED/DUPLICATE/REJECTED/RETRYABLE_ERROR/INTERNAL_ERROR만. 숫자 200은 status 값이 아님 |
| 서버 → Agent code, message | 선택, 진단용. 둘 다 없어도 resultId/status가 유효하면 status대로 처리. 장애 status라도 code 없음 자체는 응답 형식 오류가 아님. 가능한 한 정의된 code 반환 권장 |
| 서버 → Agent nextStatus | ACCEPTED/DUPLICATE 시 AVAILABLE 또는 EMPTY. 후보 확인 실패는 생략(+R2001 권장), WPF는 즉시 재조회(실패로 판단하지 않음). 그 외 status는 보내지 않음. API Demo는 수동 조회 유지 |

간략 예시(전체 요청 필드는 계약서/Excel 참조):
- 일반 요청: `{"resultId":"R001","deliveryId":"D001","popupId":"P001","resultType":"CLOSED"}`
- 장애 요청: `{"resultId":"R002","deliveryId":"D002","popupId":"P002","resultCode":400,"resultDesc":"팝업 표시 실패"}`
- 일반/장애 결과 저장 성공 응답: HTTP 200 + `{"resultId":"R001","status":"ACCEPTED","nextStatus":"EMPTY"}` (장애 요청의 경우 R002 그대로 반환)
- code 없는 유효한 장애 응답: HTTP 200 + `{"resultId":"R001","status":"RETRYABLE_ERROR"}`. 큐 보관/재전송, code 누락을 이유로 잘못된 2xx 응답 상한을 적용하지 않음.
- 잘못된 응답: HTTP 200 + `{"status":"ACCEPTED"}` 또는 요청과 다른 resultId, status 누락/미지원 값(숫자 200 포함), 빈 본문/잘못된 JSON. 정상 저장으로 오인하지 말고 기존 3회 상한 정책 적용.
- 정상 표시 완료 이후 결과 생성·큐 적재 실패나 서버 저장 실패는 resultCode=400으로 변환하지 않는다. 일반 결과의 기존 처리/재전송을 유지한다. Show() 중 일부 화면 표시 직후 예외는 표시 실패 경로에 해당할 수 있다.

### 서버 분기 및 코드 매핑

| HTTP | status | code | 조건 |
|---|---|---|---|
| 200 | ACCEPTED | 생략 | 정상/장애 결과 저장 성공 |
| 200 | DUPLICATE | 생략 | 동일 resultId 처리 완료(본문 비교 없이 중복 처리) |
| 200 | ACCEPTED/DUPLICATE | R2001 | 저장/기처리 성공, 다음 후보 확인 실패(nextStatus 생략) |
| 200 | REJECTED | R4000 | 결과 형식 오류/기타 업무 검증 오류 |
| 200 | REJECTED | R4001 | 유효하지 않은 전달 건/소유·popupId 불일치 |
| 200 | REJECTED | R4002 | 다른 resultId로 이미 처리된 전달 건 |
| 200 | REJECTED | R4003 | 대상자/제출 가능 여부 검증 실패 |
| 200 | REJECTED | R4004 | 팝업과 결과 유형 불일치 |
| 200 | REJECTED | R4005 | 문항·선택지·답안 검증 실패 |
| 200 | REJECTED | R4006 | 영상 정보 검증 실패 |
| 200 | RETRYABLE_ERROR | R5030 | 확인된 일시 장애(연결·잠금·데드락·타임아웃 등) |
| 200 | INTERNAL_ERROR | R5000 | 분류되지 않은 내부 오류 |
| 400 | - | E4000 선택 | 결과 요청 본문 JSON 해석/역직렬화 실패 |
| 401 | - | E4010 선택 | 인증 실패 |

HTTP 400/401은 상태 코드 필수, 본문 선택. 426 버전 검사 사용 시 기존 계약 적용, 나머지 403·5xx 등 기존 처리기 유지. JSON 해석 성공 후 형식/업무 검증 실패는 HTTP 200 REJECTED. 장애 결과 요청에 400이 들어 있다는 이유로 HTTP 400을 반환하지 않는다. status는 업무 판정, code는 5 ASCII Byte 진단 값이며 서로 대체하지 않는다.

### 구현 시 확인할 사항

- [ ] **백엔드 인계·수신 검증**: 정상 요청의 resultCode 생략 허용, 장애 요청 resultType 생략 및 400/설명 검증, 확보한 ID만 처리. 400 외 resultCode·일반 resultType과 장애 코드 혼재·설명 길이 초과는 기존 검증 계약 대조. `WpfPopupController.java`, `WpfPopupService.java`, `WpfResultFailures.java`, `WpfResponseCodes.java`, `WpfApiExceptionHandler.java` 참고. 실제 폐쇄망 DTO/식별자(requestId 등), 전역 예외 처리기 대조.
- [ ] **저장·멱등·예외**: 결과/영수증/전달 종료·유예를 동일 트랜잭션으로 저장하고 장애 시 롤백. 장애 결과는 완료·숨김·표시 정보를 바꾸지 않으며 deliveryId가 있으면 소유/팝업/미종료 검증 후 해당 전달 건만 ERROR 종료·재노출 유예, 없으면 영수증만. 동일 ID 중복 저장/유예 연장 금지. 일시 장애는 예외 타입·원인 체인으로 분류, SQL/스택은 서버 내부 로그만. `db/oracle/24_wpf_error_result_oracle.sql` 기존 적용 여부 확인(새 DDL 작업/실DB 적용은 별도).
- [ ] **응답 필수/선택 검증**: 위 표 모든 status와 code 생략 사례, 동일/누락/불일치 resultId, 잘못된 status, nextStatus AVAILABLE/EMPTY/생략, R2001, 400/401/426/5xx를 검증한다. ACCEPTED/DUPLICATE/REJECTED는 종결, RETRYABLE_ERROR는 상한 없이 복구, INTERNAL_ERROR와 잘못된 2xx는 실행 중 3회 상한, HTTP 400 결과는 종결. 기존 수동/자동 재시도 정책과 메모리 큐 유지.
- [ ] **계약 전달·완료 기준**: 담당자와 요청/응답 예제 및 매핑을 대조하고, 기존 백엔드 장애 분기 가이드/Excel 설명 보강 필요 여부 확인(계약 필드/ENUM/DB 변경 없음). 모의 HTTP/서버 테스트, 원격 개발 DB, 폐쇄망 실제 API/Agent 검증 증거 각각 기록. 개발계 전용 사용자·데이터와 승인된 장애 재현으로 수행. 새 endpoint/관리자 웹/구버전 계약 변경 없음; 기존 구버전의 장애 결과 지원 여부 확인. 실제 서버 변경·DB 적용·배포는 별도 작업.

### 구현 전에 결정할 사항

- 폐쇄망 실제 식별 필드·공통 응답 래퍼: 기존 계약 그대로 맞추는 안(A)과 별도 매핑 변경(B). 추천 A(Agent/구버전 영향 최소); 실제 계약이 다르면 차이를 기록하고 변경 승인 후 B 진행. 현재는 계약 수신/확인 대기.
- 장애 테스트 환경: 격리 모의 서버(A)와 실제 개발계 제어된 테스트(B). 추천 A 우선 후 승인된 B(실제 백엔드/DB 증거 확보), 임의 운영 장애 주입 금지. API Demo의 세부 구현 결정은 TODO51 참조.

본 후속은 문서/TODO 등록만 수행한다. 구현·테스트·DB·배포 완료 표시는 금지.

### 2026-11-30 추가 승인 — 독립 API 참고 프로젝트

- [x] 소스 등록: [wpf-api-reference](../../wpf-api-reference/README.md). 조회/결과 저장 두 업무 API, TEXT JSON 2건, 메모리 결과·영수증·중복·장애 분기. Java 17/Spring Boot 3.4.1 독립 Maven, 원본 DTO/코드/예외 분류 복사. Agent API Demo 연결을 위한 고정 토큰 stub만 제공(실인증 없음). 기존 서버/DB/관리자 변경 없음. 테스트 전용 헤더/기동 설정은 실제 계약에 포함하지 않음.
- [x] Maven 빌드·MockMvc 테스트, 실제 curl/Agent API Demo 연계(2026-11-30, 로컬): JDK 17.0.12 + Maven 3.9.16(IntelliJ 포함본), 저장소 캐시 `D:\Apps\maven-repo`. `mvn test` ReferenceApiTest 7건 통과, `mvn package` 후 jar 기동(127.0.0.1:18080). curl: 조회·ACCEPTED·DUPLICATE·ID 없는 장애 결과 ACCEPTED·bad-json·RETRYABLE(code 생략)·REJECTED R4001·JSON 해석 실패 HTTP 400·인증 없음 401 확인. API Demo(ApiDemoTests `WPF_REFERENCE_BASE_URL`) 실제 DemoWindow 연동 10건 통과(TODO51 후속 기록).
- [ ] 폐쇄망 담당자 인계 확인. (이전 기록: 등록 당시 환경은 Maven 미설치·외부 Maven 저장소 접근 불가로 실행 검증 미실행.) 기존 TODO45·51 구현/실환경 검증 완료 처리 금지. Astra 자문 도구 부재로 미실행; 샘플/업무 경계와 장애 재현 검토 필요.
