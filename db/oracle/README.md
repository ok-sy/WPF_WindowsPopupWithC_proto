# POPUP 스키마 — Oracle 스크립트

IMAGE 계약 v3.6의 대상 조회·전환 및 복원 SQL 생성은 [11_IMAGE_CONTRACT_TRANSITION.md](11_IMAGE_CONTRACT_TRANSITION.md)를 따른다. 2026-10-06 로컬·원격 개발 DB에서 실행 완료(IMAGE 대상 0행)했으며 서버 조회 변환은 정리 전 저장 행도 새 계약으로 제공한다. 계획 생성 도구(`ImageContractMigration`)는 2026-10-15 서버 소스에서 제거했다(복원 방법은 같은 문서).

기준 5(PostgreSQL popup 스키마 → Oracle). 검증 환경: **로컬 Oracle 21c XE `XEPDB1`**(2026-09-19, POPUP 계정) 및 **원격 개발 DB Oracle 11g XE 11.2.0.2 `192.168.114.71:4004/XE`**(2026-09-20, `zero-rule` 계정 스키마). DDL은 11g 호환으로 작성되어 있다(식별자 30자 이하, `IS JSON` 체크 없음).

## 스키마 배치 — 두 가지 방식 (2026-09-20 스키마 분리 설정화)

매퍼 XML의 테이블·시퀀스 앞 `${popupSchemaPrefix}`는 서버 설정 `custom.popup.schema`로 정해진다(`MyBatisConfig` → `PopupSchema`).

| 방식 | DB | `custom.popup.schema` | DDL 실행 계정 | 비고 |
|---|---|---|---|---|
| A. 별도 POPUP 계정(설계 기본) | 로컬 XE 21c | `POPUP`(기본값) | `popup` | 0→1→2→3 순서. 03으로 앱 계정에 권한 부여 |
| B. 앱 계정 스키마 안에 팝업 테이블 | 원격 개발 DB 11g XE | `""` (application-dev_db.yml) | `zero-rule` | 앱 계정에 CREATE USER 권한이 없어 POPUP 계정을 만들 수 없음. 1→2만 실행(0·3 불필요). 팝업 테이블 17개 이름은 공통 53개와 충돌 없음 |

원격(B) 적용 절차 (2026-09-20 실행 완료 — 테이블 17·시퀀스 12·주석 37·샘플 36행):
```powershell
$env:NLS_LANG = "KOREAN_KOREA.AL32UTF8"     # 필수 — 없으면 한글 주석의 따옴표가 깨져 ORA-01756
cd db\oracle
sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @01_popup_schema_oracle.sql
sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @02_popup_sample_oracle.sql
```

## 실행 순서

| 순서 | 파일 | 실행 계정 | 내용 |
|---|---|---|---|
| 0 | `00_create_schema_oracle.sql` | SYSTEM(DBA) | `POPUP` 사용자(=스키마) 생성, 없으면 앱 접속 계정 `ZERO_RULE`도 생성 |
| 1 | `01_popup_schema_oracle.sql` | POPUP | 테이블 18개(원본 16 + `WPF_RESULT_RECEIPT` + `WPF_POPUP_DELIVERY`), 시퀀스 12개, 인덱스, 주석 |
| 2 | `02_popup_sample_oracle.sql` | POPUP | 개발 샘플(사용자 3·팝업 4·대상 조건 6·문항 3). 운영 금지 |
| 3 | `03_grant_zero_rule_oracle.sql <앱계정>` | POPUP | 인자로 준 앱 계정(`ZERO_RULE` 또는 `ZERO-RULE`)에 POPUP 테이블 DML·시퀀스 SELECT 권한 (방식 A에서만) |
| 4 | `04_popup_web_menu_oracle.sql` | 앱 계정(zero-rule) | **관리자 웹 메뉴 데이터**: 공통 테이블에 폴더(`CLOVER_NAV` "팝업 관리")·그룹(`CLOVER_PAGE_SECTION` "팝업 관리")·페이지(`CLOVER_PAGE` "팝업 등록" `/rgst-pop`)·항목(`CLOVER_NAV_ITEM`: 새 NAV + 기존 "관리자 메뉴" 끝)을 추가. 코드 변경 없음, 멱등, 되돌리기 SQL은 파일 끝 주석 |
| 보관 | `archive/04_cleanup_markdown_fields_oracle.sql <스키마접두어>` | 팝업 테이블 소유/접근 계정 | (2026-09-21 이후 기존 DB에만) TEXT `markdownMode`/`markdownContent` 제거에 따른 정리 — `markdownMode=false` 행은 필드만 제거, `true` 행은 목록 출력(삭제는 수동). 로컬 XE·원격 개발 DB 모두 적용 완료(원격 2026-09-28, 1행)라 `archive/`로 이동 |
| 이관 | `06`~`09`, `12`~`19`, `23` `<스키마접두어>` | 팝업 테이블 소유/접근 계정 | 기존 DB 전용 정리 스크립트. 신규 DB는 `01`만 실행. `06` IMAGE `imageSizeMode` FIXED·빈 값 → ADAPTIVE, `07` CONTENT_OPTIONS 사본·파생 키 제거, `08` 과거 데이터 보정·제약 추가, `09` 미사용 컬럼 삭제, `12` `POPUP_RESPONSE.RESPONSE_STARTED_AT` 삭제, `13` Footer 동작 키 정규화, `14` `POPUP_CONTENT.LINK_URL` 삭제, `15` `WPF_POPUP_DELIVERY` 신설(서버 반영 전 실행), `16` 나중에 보기 `POPUP_NOTICE.SHOW_LATER_YN`·결과 `LATER` 제약(서버 반영 전 실행. 로컬 XE 2026-10-18 적용. 원격 개발 DB도 2026-10-18 적용 — 최초 버전(DEFAULT·NOT NULL 동시 추가)이 11g에서 POPUP_NOTICE UPDATE ORA-00600 [qkebCreateConstantOpn1]을 일으켜 컬럼을 재생성했고, 현재 스크립트는 NULL 허용 추가 → 채움 → NOT NULL 순서), `17` 문항·선택지 서식 CLOB `POPUP_QUESTION.TITLE_BLOCKS`·`DESCRIPTION_BLOCKS`·`POPUP_OPTION.TEXT_BLOCKS`(서버 반영 전 실행, TODO55-4), `18` 노출 시간대 `POPUP_DISPLAY_TIME`(서버 반영 전 실행, TODO52-1), `19` SURVEY 복수 선택 최소·최대 선택 수 `POPUP_QUESTION.MIN_SELECTIONS`·`MAX_SELECTIONS`(서버 반영 전 실행), `23` 퀴즈 유형 코드 `POPUP_NOTICE.QUIZ_TYPE_CD`·기존 QUIZ 유형 복원(서버 반영 전 실행), `24` WPF 장애 결과 영수증 `WPF_RESULT_RECEIPT.POPUP_ID` NULL 허용·`RESULT_DESC`·`ERROR` 유형(서버 반영 전 실행, TODO45). 상세·적용 현황은 아래 각 절 |
| 개발 | `21_dev_master_app_user_oracle.sql <스키마접두어>` | 팝업 테이블 소유/접근 계정 | 테스트 계정 `master` 활성 등록. 로컬·원격 개발 DB 전용, 폐쇄망·운영 실행 금지 |
| 개발 | `22_popup_question_code_oracle.sql` | 공통 테이블 접근 앱 계정 | 답안 유형(0089)·퀴즈 유형(0090) 공통코드 등록. 로컬·원격 개발 DB 전용, 폐쇄망은 이미 있어 실행하지 않음 |
| 조회 | `11_image_contract_candidates_oracle.sql` | 팝업 테이블 접근 계정 | IMAGE 계약 전환 대상 조회(읽기 전용, UPDATE 없음). 전환·복원 SQL 생성 절차는 [11_IMAGE_CONTRACT_TRANSITION.md](11_IMAGE_CONTRACT_TRANSITION.md) |
| 참고 | `10_zero_rule_common_schema_oracle.sql` | 로컬 `ZERO_RULE` | 공통 스키마 변환본(로컬 XE에서 전체 서버 기동용, 정식 DDL 아님) |

> 마이그레이션 스크립트 `04`(정리)·`05`는 알려진 DB(로컬 XE·원격 개발 DB) 적용을 마쳐 `archive/`로 옮겼다. 신규 DB는 `01`만으로 같은 구조가 된다.
> 스키마 접두어 인자는 로컬 방식 A `POPUP.`, 원격 방식 B는 빈 값 `""`이다. 2026-09-28부터 `04`·`06`~`09`는 `DEFINE S = &1` 대신 `COLUMN ... NEW_VALUE`로 인자를 받아 빈 값도 처리한다(이전 형태는 빈 값에서 SP2-0137로 아무 문장도 실행하지 않았다).

```powershell
$env:NLS_LANG = "KOREAN_KOREA.AL32UTF8"     # 한글 주석·샘플이 UTF-8이므로 지정
sqlplus system/<pw>@//localhost:1521/XEPDB1 @00_create_schema_oracle.sql
sqlplus popup/popup@//localhost:1521/XEPDB1  @01_popup_schema_oracle.sql
sqlplus popup/popup@//localhost:1521/XEPDB1  @02_popup_sample_oracle.sql
sqlplus popup/popup@//localhost:1521/XEPDB1  @03_grant_zero_rule_oracle.sql ZERO_RULE
```

01은 신규 스키마용이다. 다시 적용하려면 `DROP USER POPUP CASCADE` 후 0부터 실행한다.

### 로컬 XE 재구성 (2026-12-05)

로컬 DB를 새로 만들 때는 `00 → 01 → 02 → 21(POPUP.) → 10(ZERO_RULE) → 03(ZERO_RULE) → 04 → 20 → 22 → 27(ZERO_RULE)` 순서로 실행한다. 01에 이관 스크립트(06~26) 반영분이 모두 들어 있어 이관 스크립트는 실행하지 않는다.

- 설치: Oracle 21c XE `OracleXE213_Win64.zip`, `INSTALLDIR=E:\Server\Oracle\`, 리스너 1521, EM Express 5550, `AL32UTF8`. 무인 설치는 관리자 권한 필요(`setup.exe /s /v"RSP_FILE=<rsp>" /v"/qn"`).
- 주의: 응답 파일의 `DB_DOMAIN=`을 빈 값으로 두면 한국어 Windows에서 `-gdbName XE.<깨진 문자>`로 넘어가 dbca가 실패한다(`DBT-10325`, `Invalid char (Unicode: 0x10)`). 이때 바이너리·리스너만 설치되고 `OracleServiceXE`가 없다. 재설치 없이 관리자 권한으로 `dbhomeXE\bin\dbca.bat -silent -createDatabase -gdbName XE -templateName XE_Database.dbc -characterSet AL32UTF8 -createAsContainerDatabase true -numberOfPDBs 1 -pdbName XEPDB1 -sid XE ...`(설치 로그 `setup.log`의 원래 인자에서 도메인만 뺌, 비밀번호는 `-sysPassword`·`-systemPassword`·`-pdbAdminPassword`)를 실행하면 된다. 이후 `ALTER PLUGGABLE DATABASE XEPDB1 SAVE STATE`.

### 04 — 관리자 웹 메뉴 데이터 (2026-09-20)

zero-rule-web 사이드바는 `lib/side-menu-list.tsx`가 아니라 DB 메뉴를 쓴다: 로그인 사용자 `CLOVER_USER.nav_id` → `CLOVER_NAV`(웹 "Nav 관리"의 폴더) → `CLOVER_NAV_ITEM` → `CLOVER_PAGE_SECTION`(메뉴 편집의 "새 그룹 추가") → `CLOVER_PAGE`(url = scene-router 경로). 팝업 등록 화면(`/rgst-pop`)은 라우터에는 있으나 DB 메뉴에 없어 사이드바에 보이지 않았다. 04는 공통 테이블에 **데이터만** 넣는다(ID는 공통 `CLOVERFRAMEWORK_SEQ`).

```powershell
$env:NLS_LANG = "KOREAN_KOREA.AL32UTF8"
cd db\oracle
sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @04_popup_web_menu_oracle.sql
```

- 결과: `master`(nav 2 "관리자 메뉴") 로그인 시 사이드바 맨 끝에 "팝업 관리 > 팝업 등록"이 보인다. 팝업 메뉴만 보이게 하려면 해당 사용자의 `CLOVER_USER.nav_id`를 새 NAV "팝업 관리" id로 바꾼다(웹 사용자 관리 화면 또는 UPDATE).
- 실행 전 조회 스냅샷(2026-09-20): NAV 2개(1 기본, 2 관리자 메뉴), 사용자 3명(nav 2/1/2), `/rgst-pop` 페이지 없음, `CLOVERFRAMEWORK_SEQ` ≈ 376030.
- 원격 적용 완료(2026-09-20): NAV 376030 · SECTION 376031 · PAGE 376032(`page_key` 11112) · NAV_ITEM 3건. 원격 11g는 `VARCHAR2(n)`이 BYTE 의미라 `CLOVER_NAV.EXPL`(100)에 한글 설명을 길게 넣으면 `ORA-12899`가 난다 — 스크립트의 설명은 짧게 유지한다.

## 실DB 테스트 (롤백 전용)

```powershell
$env:POPUP_TEST_DB_PASSWORD = "popup"
$env:POPUP_TEST_DB_URL = "jdbc:oracle:thin:@//localhost:1521/XEPDB1"   # 기본값과 같으면 생략 가능
$env:POPUP_TEST_DB_USER = "POPUP"
$env:POPUP_TEST_DB_SCHEMA = "POPUP"   # 방식 B(원격, 앱 계정 스키마)면 "" — 매퍼의 ${popupSchemaPrefix}. 원격 예: URL=...@//192.168.114.71:4004/XE, USER=zero-rule, SCHEMA=""
cd zero-rule-server
.\gradlew :service:core:test --tests "server.service.core.popup.PopupQuestionDatabaseTest" --tests "server.service.core.popup.wpf.WpfPopupDatabaseTest.nextPopupAndResultRoundTripOnOracle" --tests "server.service.core.popup.wpf.WpfDeliveredResultDatabaseTest"
```

- `PopupQuestionDatabaseTest`: 관리자 저장(템플릿·문항·MERGE·selectKey) → 재조회 → 노출 후보 조회(매퍼)·비QUIZ 정답 키 제거 → 제출·채점·재제출 왕복
- `WpfPopupDatabaseTest.nextPopupAndResultRoundTripOnOracle`: 단건 조회(사용자별 첫 후보·OPEN 전달 건 재사용) → 결과 CLOSED(TEXT 완료)/DUPLICATE/VIDEO 미완료 닫기(재노출 유예)/SUBMITTED(QUIZ·SURVEY)/HIDDEN → nextStatus·완료·숨김 제외 → 전달 건 불일치 REJECTED → 요청 로그
- `WpfDeliveredResultDatabaseTest`: 게시중단 3방식(활성 해제·기간 종료·대상 변경) 뒤 이미 전달한 건의 결과 수용(설계 47-4). 조합마다 savepoint로 되돌린다.
- 위 세 테스트는 `session.rollback(true)`로 끝나 샘플 외 행을 남기지 않는다. 같은 클래스의 `WpfPopupDatabaseTest.queryAndResultAreSerializedPerUserOnOracle`(설계 39-4·39-5 동시성)은 두 세션의 잠금 대기를 확인하려고 **실제 커밋**하며, 앞뒤로 E1002·E1003의 WPF 상태(영수증·전달 건·USER_POPUP_STATUS)를 지운다. 클래스 이름만 지정하면 함께 실행되므로 롤백 전용만 돌릴 때는 위처럼 메서드를 지정한다.

## 실DB에서 확인된 Oracle 특이사항 (DDL·매퍼에 반영됨)

| 현상 | 조치 |
|---|---|
| `ORA-01408` UNIQUE 제약과 같은 컬럼 목록의 인덱스 중복 불가 | `ix_question_template`, `ix_option_question` 생략 (UNIQUE 제약 인덱스가 대신함) |
| `ORA-17004` NULL 바인드에 `Types.OTHER`(1111) 거부 | MyBatis `jdbcTypeForNull=NULL` (운영 `mybatis-config.xml`에 이미 설정, 테스트 Configuration에도 지정) |
| `ORA-00932` `Types.NULL` 바인드를 CHAR로 추론해 `COALESCE(?, TIMESTAMP)` 타입 충돌 | `KstTimestampTypeHandler`가 null도 `setNull(Types.TIMESTAMP)`로 바인딩 |

## 개발 서버(팝업 슬라이스)로 WPF 실연동

2026-09-20부터 **전체 zeroserver가 Oracle에서 기동된다**(업스트림 zero-rule-server Oracle 버전, 루트 README "서버 실행" 참조). 아래 슬라이스 서버는 공통 DB 없이 팝업 API만 띄울 때 쓴다. `POPUP_TEST_DB_SCHEMA`로 방식 A/B를 고른다.

```powershell
cd zero-rule-server
$env:POPUP_TEST_DB_PASSWORD = "popup"
.\gradlew :app:wpfDevServer        # http://localhost:8080/zero-rule-server/p/api/wpf/** , X-Dev-User-Id 헤더로 사용자 지정
```

WPF는 `appsettings.json`의 `BaseUrl=http://localhost:8080/zero-rule-server/p`, `DevUserId=E1001`로 실행한다(인자 없이). 저장소 기본 `appsettings.json`은 `DemoMode: true`·`Auth.Mode: SsoPrototype`이므로 슬라이스 서버와 연동할 때는 `DemoMode: false`, `Auth.Mode: None`(개발용 `X-Dev-User-Id` 헤더 모드)으로 바꾼다. 슬라이스 서버(`WpfApiDevServer`)는 `custom.wpf-popup.dev-user-header=true`로 기동한다.
HTTP 계약 자동 검증: `.\gradlew :app:test --tests server.app.wpf.WpfApiOracleHttpTest` (E1002 데이터는 테스트가 정리).

- `10_zero_rule_common_schema_oracle.sql` — `ERD/01_schema.sql`의 공통 스키마 53개 테이블을 `tools/convert-zero-rule-ddl.pl`로 변환한 것. 로컬 XE의 `ZERO_RULE` 계정에 적용해 전체 서버를 로컬 DB로 띄울 때 쓰지만 정식 공통 DDL은 아니다(기동 시 `CLOVER_BATCH_NODE` PK 충돌 로그 1건 — 원격 정식 스키마에서는 없음). 참고용.

## 원격 11g XE에서 실제로 부딪힌 것 (2026-09-20)

| 현상 | 조치 |
|---|---|
| 식별자 30바이트 제한 (`ORA-00972`) | 제약명 3개 단축: `UK_QTEMPLATE_GROUP_VERSION`, `CK_TCOND_INCLUDE_CHILD`, `CK_TCOND_CHILD_DEPARTMENT` |
| `IS JSON` 체크 미지원 (12.1+) | `POPUP_CONTENT.CONTENT_OPTIONS`의 CHECK 제거. JSON 유효성은 `PopupContentAssembler`가 보장 |
| `NLS_LANG` 미지정 시 한글 주석 따옴표 깨짐 (`ORA-01756`) | 실행 전 `KOREAN_KOREA.AL32UTF8` 지정 |
| DDL 주석 안의 `;`를 SQL*Plus가 문장 끝으로 처리 (`ORA-00907`) | 주석에서 세미콜론 제거 |
| 앱 계정에 `CREATE USER` 없음 | 방식 B(앱 계정 스키마) + `custom.popup.schema=""` |

## 문항별 선택지 배치 추가 (2026-09-28)

기존 DB는 서버 배포 전에 POPUP 소유 계정에서 `archive/05_question_option_layout_oracle.sql`을 한 번 실행한다. `POPUP_QUESTION.OPTION_LAYOUT` 기본값은 VERTICAL이며 HORIZONTAL도 허용한다. 신규 DB는 `01_popup_schema_oracle.sql`에 포함되어 있으므로 추가 SQL을 중복 실행하지 않는다.

- 적용 현황: 로컬 XE(POPUP) 2026-09-28 적용 완료(기존 문항 3행 VERTICAL). 원격 개발 DB 2026-09-28 적용 완료(기존 문항 3행 VERTICAL). `archive/`로 이동.

## IMAGE 크기 모드 FIXED 정리 (2026-09-28, 설계 18 L-1)

기존 DB는 **WPF 배포 전에** `06_image_size_mode_adaptive_oracle.sql <스키마접두어>`를 한 번 실행한다. `POPUP_CONTENT.CONTENT_OPTIONS`의 `"imageSizeMode":"FIXED"`(대소문자 무관)와 빈 값을 `ADAPTIVE`로 바꾼다. WPF는 L-1 이후 FIXED를 지원하지 않는 값으로 오류 처리하므로, 남아 있으면 해당 사용자의 팝업 목록 변환이 실패한다. 팝업 창 크기 `sizeMode`의 FIXED는 대상이 아니다. 멱등.

- 적용 현황: 로컬 XE(POPUP) 2026-09-28 실행 — 대상 0행(IMAGE 팝업 없음). 원격 개발 DB 2026-09-28 실행 — 대상 0행.
  원격 명령: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @06_image_size_mode_adaptive_oracle.sql ""`

## CONTENT_OPTIONS 사본 키 정리 (2026-09-28, 설계 18 L-3)

`07_cleanup_content_option_copies_oracle.sql <스키마접두어>` — `CONTENT_OPTIONS`에 함께 저장돼 있던 정규 컬럼 사본(`contentTitle`·`imageTitle`·`videoTitle`·`surveyTitle`·`description`·`plainText`·`imageUrl`·`videoUrl`·`linkUrl`)과 서버 파생 키(`completionRatio`·`allowCloseBeforeCompletion`·`passingScore`·`validateRequiredQuestions`·`questions`)를 지운다. L-3 서버는 저장 시 이 키를 빼고 조회 시에도 무시하므로 **실행 순서 제약은 없다**(기존 행 정리용). 11g 호환 정규식 방식이며 배열·객체 값은 지우지 않고 4번 조회에 남긴다. 멱등.

- 적용 현황: 로컬 XE(POPUP) 2026-09-28 실행 — 대상 0행. 원격 개발 DB 2026-09-28 실행 — `SAMPLE-TEXT-001`의 사본 키 제거 1행(컬럼 값 유지 확인).
  원격 명령: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @07_cleanup_content_option_copies_oracle.sql ""`

## 과거 데이터 보정·제약 추가 (2026-09-28, 설계 18 L-4)

기존 DB는 **L-4 서버·WPF 배포 전에** `08_legacy_data_constraints_oracle.sql <스키마접두어>`를 한 번 실행한다(전제: 05 적용). 확인 조회 → 보정 → 제약 순서이며 멱등이다.

| 대상 | 보정 | 제약 | 제거된 코드 분기 |
|---|---|---|---|
| `POPUP_NOTICE.DISPLAY_MODE` | SEQUENTIAL/SIMULTANEOUS 외 → SEQUENTIAL | `CK_POPUP_DISPLAY_MODE` | 매퍼 CASE fallback |
| `POPUP_NOTICE` 크기 컬럼 8개 | NULL → 900/620/0.7/0.75/480/320/1200/900 | NOT NULL | 서버 `toResponseDto` 기본값 |
| `POPUP_QUESTION` RATING5 | SINGLE_CHOICE + HORIZONTAL, 선택지 없으면 1~5 생성 | `CK_QUESTION_TYPE` | WPF RATING5 매핑 |
| TEXT `CONTENT_OPTIONS` | `showHighlight`/`showBottomDescription` 없으면 문구 유무로 채움(`showHighlight`는 2026-10-29 강조 문구 삭제로 미사용, 남은 값은 무시) | — | WPF·웹 null fallback |
| `POPUP_NOTICE.SIZE_MODE` (L-5 추가) | `VIEWPORT_RATIO` → `RATIO` | `CK_POPUP_SIZE_MODE` (FIXED/RATIO/FULLSCREEN) | WPF `VIEWPORT_RATIO` 매핑 |

`AUTO` 등 그 외 SIZE_MODE 값이 남아 있으면 `CK_POPUP_SIZE_MODE` 추가가 ORA-02293으로 실패하고 스크립트가 멈춘다(앞선 보정은 커밋됨). 1-1번 조회 결과를 보고 값을 정한 뒤 다시 실행한다.

RATING5가 QUIZ에 속해 있었다면 이관 후 정답 선택지가 없으므로 관리자 화면에서 정답을 지정해야 재저장할 수 있다(3번 조회에 소속 팝업이 표시됨). 스크립트는 `POPUP_QUESTION` 표 주석과 `POPUP_NOTICE.PASSING_SCORE` 주석도 현행 기준으로 바꾼다. 신규 DB는 `01`에 같은 제약이 포함되어 있다.

- 적용 현황: 로컬 XE(POPUP) 2026-09-28 실행 — 기존 샘플 데이터 보정 대상 0행, 제약 추가 완료. 임시 검증 행(비정상 DISPLAY_MODE·NULL 크기·보기 없는/있는 RATING5·플래그 없는 TEXT 3종)으로 보정 결과와 재실행 시 SKIP을 확인한 뒤 임시 행은 삭제. 원격 개발 DB 2026-09-28 실행 — 보정 대상 0행, 제약 11건 추가.
  원격 명령: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @08_legacy_data_constraints_oracle.sql ""`

## 미사용 컬럼 삭제 (2026-09-28, 설계 18 L-5 / D-6)

`09_drop_unused_columns_oracle.sql <스키마접두어>` — **되돌릴 수 없는 컬럼 삭제.** 테이블은 삭제하지 않는다.

| 테이블 | 삭제 컬럼 | 함께 삭제 |
|---|---|---|
| `QUESTION_TEMPLATE` | `TEMPLATE_GROUP_ID`, `TEMPLATE_VERSION`, `CURRENT_YN` (버전 정책 미구현 — 항상 난수 그룹·1·Y) | `UK_QTEMPLATE_GROUP_VERSION`, `CK_QUESTION_TEMPLATE_VERSION`, `CK_QUESTION_TEMPLATE_CURRENT`, `UX_QUESTION_TEMPLATE_CURRENT` |
| `POPUP_NOTICE` | `SHOW_ON_LOGIN_YN`, `SHOW_ON_SCHEDULE_YN`, `SCHEDULED_AT` (항상 N/NULL, 읽는 곳 없음. 표시 시점은 `DISPLAY_START_AT`~`DISPLAY_END_AT` 노출 기간과 WPF 폴링으로 정해짐) | `CK_POPUP_SCHEDULED_AT`. `CK_POPUP_YN_VALUES`는 나머지 Y/N 컬럼으로 다시 만듦 |

- 순서: **L-5 서버 배포와 같은 시점에 실행.** 삭제 전 DB에서는 새 서버의 템플릿 INSERT가 NOT NULL 위반으로 실패하고, 삭제 후에는 이전 서버의 저장이 실패한다.
- 실행 전 1번 조회로 의미 있는 값(`Y`·예약 시각·버전 2 이상·`CURRENT_YN='N'`)을 확인한다. `CURRENT_YN='N'` 템플릿은 목록에서 계속 숨도록 `ACTIVE_YN='N'`으로 바꾼 뒤 삭제한다.
- 적용 현황: 로컬 XE·원격 개발 DB 모두 2026-09-28 실행 완료(의미 있는 값 0행, 잔여 컬럼 0). 실행 전 원격 데이터는 작업 로그용으로 스풀 백업했다. 실행 후 두 DB에서 실DB 테스트(`PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest`, 롤백 전용) 통과.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @09_drop_unused_columns_oracle.sql POPUP.`
  - 원격: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @09_drop_unused_columns_oracle.sql ""`

## 응답 시작 시각 컬럼 삭제 (2026-10-12, 설계 32)

`12_drop_response_started_at_oracle.sql <스키마접두어>` — **되돌릴 수 없는 컬럼 삭제.** `POPUP_RESPONSE.RESPONSE_STARTED_AT`만 삭제한다.

- 배경: WPF가 `responseStartedAt`에 `displayedAt`을 복사해 보내던 중복 값이라 결과 요청·서버 저장에서 제거했다. 읽는 곳이 없다. `01_popup_schema_oracle.sql`에서도 컬럼을 뺐다.
- 순서: 설계 32 서버 배포 후 실행. 새 서버는 이 컬럼을 쓰지 않아 실행 전후 모두 동작하며, 실행 후에는 이전 서버의 응답 저장이 실패한다.
- 적용 현황: 로컬 XE(POPUP) 2026-10-12 실행 — 값이 있던 행 0, 컬럼 삭제 OK, 잔여 컬럼 0. 실행 후 실DB 테스트(`PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest`, 롤백 전용) 통과. 원격 개발 DB(zero-rule) 2026-10-12 실행 — 값이 있던 행 0(응답 0행), 컬럼 삭제 OK, 잔여 컬럼 0.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @12_drop_response_started_at_oracle.sql POPUP.`
  - 원격: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @12_drop_response_started_at_oracle.sql ""`

## Footer 동작 저장 정규화 (2026-10-12, 설계 30)

`13_normalize_footer_action_oracle.sql <스키마접두어>` — CONTENT_OPTIONS의 `footerAction`·`footerLinkUrl`을 저장 정규형으로 맞춘다(07과 같은 정규식 방식, 멱등).

- 정규형: SURVEY/QUIZ는 두 키를 저장하지 않음(SUBMIT 고정). TEXT/IMAGE/VIDEO는 `LINK_AND_CLOSE`일 때만 두 키를 저장하고 CLOSE·생략은 저장하지 않음. 서버 저장 로직(`PopupService.storedOptions`)과 같다.
- 서버 WPF 응답은 저장 값과 무관하게 같은 규칙으로 최상위 `footerAction`을 만들므로 기능상 필수는 아니다(관리자 재편집 시 이전 URL이 남아 보이지 않게 하는 정리).
- 제한: 07과 같이 값에 이스케이프된 따옴표(`\"`)가 있는 쌍이 JSON 맨 앞에 오면 지워지지 않는다(일반 URL에는 없음). 3번 잔여 행 수로 확인한다. 정규식은 로컬 XE에서 예시 문자열로 확인했다(맨 앞·중간·끝 키, 빈 값, 키만 있는 객체).
- 적용 현황: 로컬 XE(POPUP) 2026-10-12 실행 — 정리 대상 0행(샘플 데이터에 Footer 키 없음), 잔여 0. 원격 개발 DB(zero-rule) 2026-10-12 실행 — 정리 대상 0행(Footer 키 보유 행 없음), 갱신 0행, 잔여 0.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @13_normalize_footer_action_oracle.sql POPUP.`
  - 원격: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @13_normalize_footer_action_oracle.sql ""`

## IMAGE 클릭 링크 컬럼 삭제 (2026-10-12)

`14_drop_link_url_oracle.sql <스키마접두어>` — **되돌릴 수 없는 컬럼 삭제.** CONTENT_OPTIONS에 남은 `linkUrl` 키를 지운 뒤(07과 같은 정규식 방식) `POPUP_CONTENT.LINK_URL`을 삭제한다. 멱등.

- 배경: IMAGE 이미지 클릭 시 URL을 여는 기능(`content.linkUrl`)을 ORIGINAL 포함 모든 모드에서 폐기했다. `LINK_URL`은 이 기능 전용 컬럼이라 다른 유형·통계·조회에서 읽는 곳이 없다. 서버는 요청에 `linkUrl`이 남아 있어도 저장하지 않고 예전 옵션 사본도 응답에 싣지 않는다(`PopupContentAssembler.STORED_COPY_KEYS`). `01_popup_schema_oracle.sql`에서도 컬럼을 뺐다. Footer `footerLinkUrl`·하단 안내 `bottomDescriptionUrl`은 별개 기능이라 그대로다.
- 순서: 서버 반영 후 실행. 새 서버는 이 컬럼을 쓰지 않아 실행 전후 모두 동작하며, 실행 후에는 이전 서버의 팝업 조회·저장이 ORA-00904로 실패한다.
- 적용 현황: 로컬 XE(POPUP) 2026-10-12 실행 — `LINK_URL` 값이 있던 행 0, `linkUrl` 키 보유 행 0(갱신 0행), 컬럼 삭제 OK, 잔여 컬럼·키 0. 재실행 시 SKIP 확인. 실행 후 실DB 테스트(`PopupQuestionDatabaseTest`·`WpfPopupDatabaseTest`, 롤백 전용) 통과. 원격 개발 DB(11g XE, `zero-rule` 스키마) 2026-10-12 실행 — `LINK_URL` 값이 있던 행 0, 키 보유 행 0(갱신 0행), 컬럼 삭제 OK, 잔여 컬럼·키 0. 비밀번호에 `!`가 있어 sqlplus에서 비밀번호를 큰따옴표로 감싸 접속(`zero-rule/"<pw>"@...`).
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @14_drop_link_url_oracle.sql POPUP.`
  - 원격: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @14_drop_link_url_oracle.sql ""`
## WPF 팝업 전달 건 테이블 신설 (2026-10-13, 설계 35)

`15_wpf_popup_delivery_oracle.sql <스키마접두어>` — `WPF_POPUP_DELIVERY` 테이블과 인덱스 2개(사용자당 OPEN 1건 함수 기반 유니크, 재노출 유예 조회용)를 만든다. 이미 있으면 SKIP(멱등). `01_popup_schema_oracle.sql` §12에도 같은 정의를 넣었다.

- 배경: WPF 조회 API를 단건 순차 전달(`POST /p/api/wpf/popups` → popup 1건 또는 null)로 바꿨다. 조회 API가 전달 건(`deliveryId`)을 만들거나 재사용하고, 결과 수신 API가 소유·팝업 일치·미종료를 확인한 뒤 전달 건을 종료한다. `DEFER_UNTIL_AT`(결과 저장 시각 + pollingIntervalSeconds)으로 미완료로 닫힌 팝업의 재노출을 유예하며, 조회와 후속 후보 확인(nextStatus)이 같은 조건을 쓴다.
- 순서: **서버 반영 전에 실행.** 새 서버는 조회·결과 처리에서 이 테이블을 사용하므로 없으면 ORA-00942로 실패한다. 이전 서버는 이 테이블을 쓰지 않아 실행 후에도 동작한다. 팝업 테이블 소유 계정과 앱 계정이 다르면(방식 A) `03_grant_zero_rule_oracle.sql`을 다시 실행해 권한을 준다.
- 적용 현황: 로컬 XE(POPUP) 2026-10-13 실행 — 테이블·인덱스 생성 OK, 재실행 시 SKIP 확인. `03`을 다시 실행해 로컬 `ZERO_RULE`에 권한 부여. 실행 후 실DB 테스트(`WpfPopupDatabaseTest` 롤백 전용, `WpfApiOracleHttpTest`) 통과. 원격 개발 DB(11g XE, `ZERO-RULE` 스키마) 2026-10-13 실행 — 테이블·인덱스 2개·주석 생성 OK, 행 0. 앱 계정 소유라 권한 부여 불필요.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @15_wpf_popup_delivery_oracle.sql POPUP.`
  - 원격: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @15_wpf_popup_delivery_oracle.sql ""`

## 문항·선택지 서식 컬럼 추가 (2026-10-19, TODO55-4)

`17_question_rich_text_oracle.sql <스키마접두어>` — `POPUP_QUESTION.TITLE_BLOCKS`·`DESCRIPTION_BLOCKS`, `POPUP_OPTION.TEXT_BLOCKS`(CLOB, NULL = 서식 없음)를 추가한다. 이미 있으면 SKIP(멱등). `01_popup_schema_oracle.sql` §4에도 같은 정의를 넣었다.

- 배경: SURVEY·QUIZ의 문항 제목·설명과 선택지 표시 문구에 TEXT와 같은 문단·구간 서식(JSON 배열)을 둔다. 문항 템플릿은 변경 시 새 버전 행으로 저장되므로 서식도 같은 행에 두어 버전과 함께 보존한다. 일반 문자열 컬럼은 서버가 서식에서 파생해 함께 저장한다. 콘텐츠 제목·설명 서식은 기존 `CONTENT_OPTIONS`에 저장하므로 DDL이 없다.
- 순서: **서버 반영 전에 실행.** 새 서버는 세 컬럼을 조회·저장하므로 없으면 ORA-00904로 실패한다. 이전 서버는 이 컬럼을 쓰지 않아 실행 후에도 동작한다(서식은 저장·반환되지 않음).
- 적용 현황: 로컬 XE(POPUP) 2026-10-19 실행 — 컬럼 3·주석 3 OK, 재실행 시 컬럼 SKIP 확인. 실DB 테스트 `PopupQuestionDatabaseTest`(서식 저장·재조회·템플릿 재사용, 롤백 전용) 통과. 원격 개발 DB(11g XE, `ZERO-RULE` 스키마) 2026-10-19 실행 — 컬럼 3·주석 3 OK, 같은 테스트 2건을 원격 개발 DB 대상(`POPUP_TEST_DB_SCHEMA=""`)으로 실행해 통과(롤백 전용, 잔여 행 없음).
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @17_question_rich_text_oracle.sql POPUP.`
  - 원격: `sqlplus zero-rule/<pw>@//192.168.114.71:4004/XE @17_question_rich_text_oracle.sql ""`
    또는 `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 17_question_rich_text_oracle.sql`

## SURVEY 복수 선택 최소·최대 선택 수 컬럼 추가 (2026-10-29)

`19_question_selection_limit_oracle.sql <스키마접두어>` — `POPUP_QUESTION.MIN_SELECTIONS`·`MAX_SELECTIONS`(NUMBER(4), NULL = 제한 없음)와 `CK_QUESTION_SELECTION_RANGE`(1 이상·최소 ≤ 최대)를 추가한다. 이미 있으면 SKIP(멱등). `01_popup_schema_oracle.sql` §4에도 같은 정의를 넣었다.

- 배경: SURVEY `MULTIPLE_CHOICE`의 최소·최대 선택 수를 관리자가 지정한다. QUIZ는 정답 수가 한도라 서버가 NULL로 저장한다. 선택지 수 이하 여부는 서버 저장 검증(`PopupQuestionRules`)이 맡는다.
- 순서: **서버 반영 전에 실행.** 새 서버는 두 컬럼을 조회·저장하므로 없으면 ORA-00904로 실패한다. 이전 서버는 이 컬럼을 쓰지 않아 실행 후에도 동작한다.
- 적용 현황: 로컬 XE(POPUP) 2026-10-29 실행 — 컬럼 2·제약 1 OK, 재실행 시 SKIP 확인. 실DB 테스트 `PopupQuestionDatabaseTest` 통과. 원격 개발 DB는 2026-10-29 이 PC에서 192.168.114.71:4004 접속 불가(TCP 연결 실패)로 **미적용** — 서버 배포 전 적용 필요.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @19_question_selection_limit_oracle.sql POPUP.`
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 19_question_selection_limit_oracle.sql`

## PopupcommonComponent 가이드 메뉴 등록 (2026-10-29)

`20_popup_common_guide_menu_oracle.sql` — 앱 계정(zero-rule) 공통 메뉴 테이블에 페이지 `PopupcommonComponent 가이드`(`/popup-common-guide`, 아이콘 `Description`)를 추가하고, `/rgst-pop` 항목이 있는 모든 NAV에 같은 그룹("팝업 관리")·팝업 등록 바로 뒤 순서(sort_no + 10)로 넣는다. 데이터만 추가하며 멱등이다.

- 전제: `04_popup_web_menu_oracle.sql` 실행 완료. 화면 코드는 `zero-rule-web` scene-router `/popup-common-guide`(features/PopupcommonComponent/guide).
- 적용 현황: 원격 개발 DB 2026-10-29 실행 — 페이지 1건(page_key 27), NAV 항목 2건("관리자 메뉴" sort 2310, "팝업 관리" sort 210). 로컬 XE POPUP 계정에는 공통 메뉴 테이블이 없어 대상 아님.
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 20_popup_common_guide_menu_oracle.sql`

## 개발 테스트 계정 master 등록 (2026-11-04)

`21_dev_master_app_user_oracle.sql <스키마접두어>` — API Demo 로그인 회귀용 계정 `master`를 `APP_USER` 활성 사용자로 등록한다(부서 `D110`, 직위 `P01`). 재실행해도 결과가 같다. **로컬 XE·원격 개발 DB 전용이며 폐쇄망·운영 DB에는 실행하지 않는다.**

- 적용 현황: 로컬 XE(POPUP) 2026-11-04 실행(재실행 확인), 원격 개발 DB 2026-11-04 실행. 로컬 서버에서 `master` 조회 200(`popup=null`) 확인.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @21_dev_master_app_user_oracle.sql POPUP.`
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 21_dev_master_app_user_oracle.sql`

## 퀴즈·설문 공통코드 등록 (2026-11-05)

`22_popup_question_code_oracle.sql` — 답안 유형(`0089`)·퀴즈 유형(`0090`) 공통코드를 없을 때만 넣는다. 이미 있는 값은 바꾸지 않는다. **폐쇄망은 이 코드가 이미 있어 실행하지 않는다.**

- 적용 현황: 원격 개발 DB 2026-11-05 실행 — 코드 그룹 2건, 코드 5건(`0089` OX형·선다형, `0090` 참여형·만점형·컷트라인형), 새 연결로 조회 확인.
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 22_popup_question_code_oracle.sql`

## 팝업 기본값·입력 범위 공통코드 등록 (2026-11-25)

`27_popup_default_code_oracle.sql` — 공통코드 그룹 `0101`(팝업 기본값)과 코드 23건(기본값 11: `WIDTH`·`HEIGHT`·`WRATIO`·`HRATIO`·`MINW`·`MINH`·`MAXW`·`MAXH`·`OVERLAY`·`VOLUME`·`VQRATIO`, 입력 범위 12: `RATIOMIN/MAX`·`FONTMIN/MAX`·`OVERLAYMIN/MAX`·`VOLUMEMIN/MAX`·`VQRATIOMIN/MAX`·`HIDEDAYSMIN/MAX`)을 없을 때만 넣는다. CODE = 키, CODE_NM = 값(숫자 문자열), DTL_EXPL = 설명. 값은 웹 `popupDefaults.ts` 파일 기본값과 같다. 창 크기 입력 하한 코드는 없다 — 기본 창 최소 크기 `MINW`·`MINH`가 가로·세로 입력 하한을 겸한다(2026-11-25 `SIZEMIN` 삭제). 관리자 웹이 `applyPopupDefaultCodes`로 읽고, 계약 범위를 넓히는 값·숫자 아닌 값은 무시한다.

- 적용 현황: 원격 개발 DB 2026-11-25 실행 — 코드 그룹 1건, 코드 24건(기존 `0101` 없음). 같은 날 `SIZEMIN`을 빼기로 해 `28_popup_default_code_sizemin_delete_oracle.sql`로 1건 삭제 → 23건(새 연결로 확인). 로컬 XE(`ZERO_RULE` 계정, 0101 없음 확인)에는 2026-11-25 23건 27을 바로 실행(28 불필요) → 그룹 1·코드 23건, SIZEMIN 0건 확인.
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 27_popup_default_code_oracle.sql`
- 폐쇄망: `27_popup_default_code_closednet_oracle.sql`을 쓴다. 같은 23건에 폐쇄망에만 있는 `SORT_SEQ`(1~23)를 함께 넣는다. `0101` 그룹이 비어 있는 것은 확인했고(2026-11-25), 2026-11-25 반입본에 이 파일만 넣었다(`export-offline-package.ps1 -DbFiles`). 폐쇄망 실행 결과 대기.
  - 실행 후 확인: `SELECT code, code_nm, sort_seq FROM CLOVER_CODE WHERE code_type = '0101' ORDER BY sort_seq;` → 23건. 2026-11-25 반입본에 넣은 이전 파일(24건, `SIZEMIN` 포함)은 아직 실행 전이라 다음 반입본의 23건 파일로 바꿔 실행한다(28 삭제 스크립트 불필요).
  - 관리자 웹은 컨텐츠 등록 샘플(`/popup-common-sample/is063m02`)이 라우트에서 `api.clCode.search`를 받아 0101을 적용한다.

## 퀴즈 유형 코드 컬럼 추가 (2026-11-09, PU001 §7)

`23_popup_quiz_type_oracle.sql <스키마접두어>` — `POPUP_NOTICE.QUIZ_TYPE_CD`(VARCHAR2(2 CHAR), NULL 허용)와 `CK_POPUP_QUIZ_TYPE_CD`(NULL 또는 `00`·`01`·`02`)를 추가하고, 유형 코드가 빈 기존 QUIZ 행을 점수 기준으로 채운다. 이미 있으면 SKIP·이미 값이 있는 행은 유지(멱등). `01_popup_schema_oracle.sql` POPUP_NOTICE에도 같은 정의를 넣었다.

- 배경: 참여형 퀴즈도 양수 기준 점수를 둘 수 있게 되어 `PASSING_SCORE`만으로는 유형을 구분할 수 없다. 공통코드 그룹 `0090`(`00` 참여형·`01` 만점형·`02` 컷트라인형)을 저장한다. QUIZ 외 유형은 NULL. WPF 조회 응답은 코드 대신 `requiresPassing`(`00`=false, `01`·`02`=true)을 받는다.
- 이관 기준: `PASSING_SCORE` NULL·0 이하 → `00`, 문항 배점 합계(`POPUP_QUESTION.QUESTION_SCORE`) 이상 → `01`(만점 기준 컷트라인은 만점형과 구분할 수 없어 만점형으로 본다), 그 밖 → `02`.
- 순서: **서버 반영 전에 실행.** 새 서버는 이 컬럼을 조회·저장하므로 없으면 ORA-00904로 실패한다. 이전 서버는 쓰지 않아 실행 후에도 동작한다.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @23_popup_quiz_type_oracle.sql POPUP.`
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 23_popup_quiz_type_oracle.sql`
- 적용 현황: 로컬 XE 2026-11-09 적용(QUIZ 1행 `01`). 원격 개발 DB 2026-11-09 적용(첫 시도 ORA-12170 접속 시간 초과 후 재실행, QUIZ 1행 `01`, 유형 없는 QUIZ 0).

`24_wpf_error_result_oracle.sql <스키마접두어>` — WPF 장애 결과(TODO45) 영수증을 받도록 `WPF_RESULT_RECEIPT.POPUP_ID`를 NULL 허용으로 바꾸고 `RESULT_DESC VARCHAR2(1000 BYTE)`를 추가하며 `CK_WPF_RESULT_TYPE`에 `ERROR`를 넣는다. 이미 반영됐으면 SKIP(멱등). `01_popup_schema_oracle.sql` §11에도 같은 정의를 넣었다.

- 배경: WPF가 받은 조회 응답을 처리하지 못하면 `resultCode=400`·`resultDesc`(UTF-8 1,000 Byte 이하) 장애 결과를 보낸다. resultType이 없고 JSON이 깨지면 popupId·deliveryId도 모를 수 있다. 서버는 영수증에 `RESULT_TYPE='ERROR'`·`RESULT_CODE='400'`·`RESULT_DESC`를 남기고, deliveryId가 있으면 그 전달 건만 `RESULT_TYPE='ERROR'`로 종료한다(`WPF_POPUP_DELIVERY.RESULT_TYPE`은 제약 없음).
- 순서: **서버 반영 전에 실행.** 새 서버의 장애 결과 저장이 이 컬럼·제약을 쓴다(없으면 ORA-00904·ORA-02290 → INTERNAL_ERROR). 일반 결과 처리는 영향 없음.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @24_wpf_error_result_oracle.sql POPUP.`
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 24_wpf_error_result_oracle.sql`
- 적용 현황: 원격 개발 DB 2026-11-11 적용(컬럼 1, POPUP_ID NULL 허용 Y, 제약에 ERROR 포함). 로컬 XE(21c, `POPUP` 스키마)도 2026-11-11 적용(같은 확인 결과). 11g는 `SEARCH_CONDITION`이 LONG이라 확인 쿼리는 제약 조건문을 목록으로 출력한다.

`25_delete_original_image_popups_oracle.sql <스키마접두어>` — IMAGE 크기 모드 `ORIGINAL` 삭제(2026-11-22)에 맞춰 `POPUP_TYPE='IMAGE'`이고 `CONTENT_OPTIONS`의 `imageSizeMode`가 `ORIGINAL`(대소문자 무관)인 팝업을 삭제한다. 변환하지 않는다. 멱등(두 번째부터 0행).

`26_rich_font_id_to_name_oracle.sql <스키마접두어>` — 서식 글꼴 ID 삭제(2026-11-24)에 맞춰 `POPUP_CONTENT.CONTENT_OPTIONS`, `POPUP_QUESTION.TITLE_BLOCKS`·`DESCRIPTION_BLOCKS`, `POPUP_OPTION.TEXT_BLOCKS`의 `"font":"MALGUN_GOTHIC"` 등 4종을 Windows 글꼴 이름(`Malgun Gothic`·`Gulim`·`Dotum`·`Batang`)으로 치환한다. 웹·서버·WPF 반영과 같은 시점에 실행. 멱등(두 번째부터 0행). 원격 개발 DB 적용 2026-11-24(대상 0행).

- 배경: 서버는 ORIGINAL 저장을 거절하지만 조회 조립은 저장값을 그대로 내려 주고, WPF는 지원하지 않는 모드로 보고 팝업 변환에 실패한다. 관리자 웹은 ADAPTIVE로 바꿔 보여 주어 화면과 실제 표시가 어긋난다.
- 처리: CASCADE가 없는 `POPUP_RESPONSE`·`API_REQUEST_LOG`와 FK가 없는 `WPF_RESULT_RECEIPT`·`WPF_POPUP_DELIVERY`를 먼저 지우고 `POPUP_NOTICE`를 지운다. 콘텐츠·대상 그룹/조건·사용자 상태·영상 시청 상태·노출 시간대·응답 답변/값은 CASCADE로 함께 삭제된다. 되돌리기 스크립트는 없다(실행 전 1번 목록 참고).
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @25_delete_original_image_popups_oracle.sql POPUP.`
  - 원격: `powershell -NoProfile -ExecutionPolicy Bypass -File db\oracle\tools\apply-dev-db.ps1 25_delete_original_image_popups_oracle.sql`
- 적용 현황: 로컬 XE(`POPUP` 스키마) 2026-11-23 실행 — 대상 0행(IMAGE 팝업 없음), 삭제 0행, 잔여 0. 원격 개발 DB 2026-11-23 실행 — 대상 0행, 삭제 0행, IMAGE 크기 모드 분포 비어 있음, 잔여 0.

## 원격 개발 DB 적용 도구 (2026-10-19)

`tools/apply-dev-db.ps1 <NN_..._oracle.sql>` — 원격 개발 DB(192.168.114.71 XE, 앱 계정 `zero-rule`, 방식 B 빈 스키마 접두어)에 이관 스크립트 1개를 실행한다.

- 비밀번호는 환경변수 `ZERO_RULE_DB_PASSWORD`, 없으면 Git 제외 파일 `shell/dev-db.local.env`에서 읽고 출력하지 않는다.
- `db/oracle` 아래 `NN_*_oracle.sql` 이름만 받는다(경로·다른 파일 실행 방지).
- PowerShell 5.1은 빈 인자(`""`)를 네이티브 프로그램에 넘기지 못하고 파이프 입력에는 BOM이 붙어 첫 줄을 sqlplus가 알아보지 못한다(SP2-0734). 그래서 `DEFINE 1 = ''`과 스크립트 호출만 담은 임시 래퍼(BOM 없음)를 만들어 실행하고 지운다.
- 실DB 테스트를 원격으로 돌릴 때 `POPUP_TEST_DB_SCHEMA=""`는 PowerShell에서 빈 값 설정이 변수 삭제가 되어 기본 `POPUP.`로 돌아간다(ORA-00942). Git Bash 등 빈 값을 넘길 수 있는 셸에서 실행한다.

## 노출 시간대 테이블 추가 (2026-10-21, TODO52-1)

`18_popup_display_time_oracle.sql <스키마접두어>` — `POPUP_DISPLAY_TIME`(PK `POPUP_ID`+`SORT_ORDER`, `START_MINUTE`·`END_MINUTE` 0~1439, 시작≠종료, `POPUP_NOTICE` 삭제 시 함께 삭제)을 만들고 `PERIOD_MODE`·`REPEAT_DAY_OF_WEEK` 주석을 새 의미로 바꾼다. 이미 있으면 SKIP(멱등). `01_popup_schema_oracle.sql` §12 뒤에도 같은 정의를 넣었다.

- 배경: 게시 기간 안에서 요일·시간대를 지정해 미완료 팝업의 노출 가능 일정을 정한다. `PERIOD_MODE`는 `FIXED`(기간 내 상시)·`SCHEDULE`(요일·시간대 지정)로, 요일은 기존 `REPEAT_DAY_OF_WEEK`(ISO 번호 `1,3,5`, NULL=매일)를 재사용한다. 시간대는 개수 제한이 없어 하위 테이블에 분 단위로 둔다(END < START는 자정 초과, 요일은 시작 기준, 행 없음 = 종일). 기존 데이터는 모두 `FIXED`라 이관이 없다. `REPEAT_INTERVAL`·`REPEAT_DAY_OF_MONTH`는 사용하지 않고 저장 시 NULL로 둔다. 11g 호환을 위해 시퀀스·IDENTITY 없이 복합 키를 쓴다.
- 순서: **서버 반영 전에 실행.** 새 서버는 저장·상세 조회·목록·WPF 후보 선정에서 이 테이블을 쓰므로 없으면 ORA-00942로 실패한다. 이전 서버는 쓰지 않아 실행 후에도 동작한다. 방식 A면 `03_grant_zero_rule_oracle.sql`을 다시 실행한다.
- 적용 현황: 로컬 XE(POPUP) 2026-10-21 실행 — 테이블 생성 OK, 재실행 시 SKIP 확인, `03` 재실행으로 로컬 `ZERO_RULE` 권한 부여. 원격 개발 DB(11g XE, `zero-rule`) 2026-10-21 `tools/apply-dev-db.ps1`로 실행 — 테이블 생성 OK(첫 시도는 ORA-12170 접속 시간 초과, 재시도 성공). 두 DB에서 `PopupQuestionDatabaseTest` 4건(롤백 전용) 통과.
  - 로컬: `sqlplus popup/popup@//localhost:1521/XEPDB1 @18_popup_display_time_oracle.sql POPUP.`
  - 원격: `powershell -NoProfile -File db/oracle/tools/apply-dev-db.ps1 18_popup_display_time_oracle.sql`
