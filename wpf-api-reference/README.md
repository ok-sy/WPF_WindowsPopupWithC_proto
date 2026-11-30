# WPF API 독립 참고 프로젝트 (DB 없음)

기준 원본: main 7875b2d, WPF_SPEC_v3.11, TODO45/51. **격리 로컬 교육/계약 검증용**. 기존 서버 빌드와 분리. 조회·결과 저장만 제공하고 Oracle/관리자/실제 SSO/게시·등록·수정·삭제 제외. TEXT 샘플 2건으로 검증하며 설문·퀴즈·영상 실제 업무 저장은 제외. 서버 재시작 시 메모리 초기화.

## 실행

Java 17 이상, Maven 3.6.3 이상, Spring Boot 3.4.1 의존성 필요. 폐쇄망은 사전 준비한 Maven 캐시 또는 사내 저장소 사용. 이 폴더만 복사해 독립 빌드하도록 구성.

```sh
cd wpf-api-reference
mvn test
mvn spring-boot:run
```

또는 mvn package 후 java -jar target/wpf-api-reference-0.1.0.jar. 기본 주소 http://127.0.0.1:18080 (루프백 전용). 2026-11-30 로컬 검증: JDK 17.0.12·Maven 3.9.16으로 `mvn test`(7건)·`mvn package`·jar 기동, curl 시나리오, WPF API Demo 연동(ApiDemoTests `WPF_REFERENCE_BASE_URL=http://127.0.0.1:18080`) 통과. 연동 검사는 메모리 상태를 쓰므로 서버를 새로 시작한 직후 1회 실행.

## 두 업무 API

- POST /p/api/wpf/popups: 단건 조회. 대상 없음은 HTTP 200 + {"pollingIntervalSeconds":1800,"popup":null}. 반복 조회는 열린 deliveryId 재사용.
- POST /p/api/wpf/popups/results: 단건 결과 저장. 메모리 영수증에 보관하며 콘솔에 resultId/status/영수증 수 표시.

IDE HTTP Client에서 api-test.http 실행. 조회 응답의 실제 deliveryId/popupId를 결과 요청에 복사하고 결과별 고유 resultId 사용. 인증 헤더 Authorization: Bearer reference-local-only.

정상 요청:
```json
{"resultId":"r1","deliveryId":"실제 조회 ID","popupId":"REF-TEXT-001","resultType":"CLOSED"}
```
응답 (HTTP 200):
```json
{"resultId":"r1","status":"ACCEPTED","nextStatus":"AVAILABLE"}
```
장애 요청:
```json
{"resultId":"r2","resultCode":400,"resultDesc":"JSON 구문 오류"}
```
저장 성공 시 HTTP 200 + ACCEPTED. 정상 요청은 resultCode/resultDesc 생략. 응답 resultId/status 필수, code/message 선택. code 누락 자체는 계약 오류 아님. nextStatus는 저장 성공 시 제공, R2001 후보 확인 실패 시 생략.

## 장애 재현

HTTP Client에서 X-Reference-Query / X-Reference-Result / X-Reference-Omit-Code 헤더로 호출별 제어. **샘플 전용 헤더로 실제 계약 아님.** Agent는 기동 옵션으로 지정:
```sh
mvn spring-boot:run -Dspring-boot.run.arguments="--reference.result=retryable --reference.omit-code=true"
```
jar 실행 시에도 동일 옵션. 기동 설정 변경은 서버 재시작(메모리 초기화), 동일 ID 복구는 HTTP 헤더로 테스트.

| 설정 | 값 | 결과 |
|---|---|---|
| query | normal / empty | 단건 / popup=null |
| query | empty-body / bad-json / wrong-type / invalid-popup | HTTP 200 조회 응답 처리 장애 |
| query | http401 / http500 | HTTP 오류 |
| result | normal | ACCEPTED / DUPLICATE / 검증 거절 |
| result | retryable / internal | HTTP 200 RETRYABLE_ERROR R5030 / INTERNAL_ERROR R5000, 저장 없음 |
| result | reject-R4000 ~ reject-R4006 | HTTP 200 REJECTED + 지정 코드(강제 모사) |
| result | next-unknown | 저장 성공 + R2001, nextStatus 생략 |
| result | http400 / http401 / http500 | 해당 HTTP 오류, 저장 없음 |
| omit-code | true / false | true: code/message 생략 |

JSON 해석 실패는 HTTP 400, 형식/업무 검증 실패는 HTTP 200 REJECTED. 예외 타입 분류는 원본 WpfResultFailures.isTransient 재사용. 강제 reject는 실제 DB 업무 검증이 아니다.

## Agent API Demo

Popup.exe -Demo -Api, Base URL http://127.0.0.1:18080 (/p 제외), 입력 모드 로그인, LoginPath /p/api/wpf/auth/login, 로그인 JSON {"lgonId":"REF","classCode":"","linkYn":"N"}, 조회 JSON {}. 로그인은 고정 테스트 토큰 발급 stub만 제공(실인증 없음).

API Demo의 '장애 주입' 칸(2026-11-30, TODO51)에서 조회·결과 시나리오와 code 생략을 고르면 Demo가 위 `X-Reference-*` 헤더를 해당 요청에 붙인다. 서버 재시작 없이 호출별로 장애를 바꿀 수 있고, 요청·응답은 Demo 로그에서 'HTTP 원문'(요청줄·헤더·본문 원문)과 'JSON'(본문 들여쓰기)으로 볼 수 있다. 조회 응답을 처리하지 못하면 Demo도 일반 실행과 같이 장애 결과(resultCode=400)를 보낸다.

## 읽는 순서

1. ReferenceController.java — HTTP 요청/응답
2. WpfResultRequest / WpfResultResponse / WpfResponseCodes — 원본 DTO/코드표
3. MemoryPopupService.java — 메모리 조회·저장·장애 분기
4. WpfResultFailures.java — 원본 예외 분류
5. ReferenceApiTest.java / api-test.http — 자동/수동 검증

원본 복사: server/domain/popup/wpf DTO 7개, PopupSubmitAnswer, WpfResultRequest, WpfResultFailures. 원본 변경 시 재대조. [TODO45](../docs/design/45_단건_RESULT_재전송오류_정책검증_TODO.md), [백엔드 가이드](../docs/interfaces/Server/SERVER_WPF_ERROR_BRANCH_GUIDE.md). 실제 Oracle 트랜잭션, 다중 사용자 권한, 모든 업무 검증을 대체하지 않는다.
