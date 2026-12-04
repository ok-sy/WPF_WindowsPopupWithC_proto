# WPF_WindowsPopupWithC_proto — WPF 팝업 시스템 개선 개발 저장소

`ok-sy/WPF_WindowsPopupWithC_sample` (커밋 `db0cc4c`, 2026-09-16)을 **베이스라인**으로 두고, [docs/design](docs/design) 설계에 따라 개선 기능을 개발한다.

**버전 1.0.0 정식 채택 (2026-12-04, Git 태그 `v1.0.0`)**: 프로토타입 단계를 마치고 현재 웹(관리자 팝업 공통 컴포넌트·미리보기)·WPF 팝업 클라이언트를 1.0.0 정식 버전으로 채택했다. 이 저장소는 1.0.0 제공(폐쇄망 반입본 `20261205`)까지를 맡고, 운영자·운영 단계는 폐쇄망 담당자가 폐쇄망에서 진행한다. 버전 번호는 WPF `Popup.csproj`(`Version`·`AssemblyVersion`·`FileVersion`, `X-Client-Version` 헤더·버전정보 창 표시값)와 웹 `zero-rule-web/main/package.json`이 같은 1.0.0이다. 저장소 이름의 `_proto`는 기존 원격 주소 유지를 위해 그대로 둔다.

**서버 베이스라인 교체 (2026-09-20)**: sample의 `zero-rule-server-main`(PostgreSQL 전용 cloverframework `0.0.1-POSTGRE-SNAPSHOT`)은 업스트림 **`git.labcl.net/clover/zero-rule-server` @`56bb0c5` Oracle 버전**(Spring Boot 3.4.1 / Java 17 / cloverframework `3.0.3-SNAPSHOT`, 공통 매퍼 Oracle SQL)으로 교체했다(`zero-rule-server/`, 커밋 `0294d1e`가 업스트림 원본). 공통 프레임워크 대비 우리 변경은 `git diff 0294d1e..HEAD -- zero-rule-server` 로 확인한다.

## 개발 원칙

1. **기존 구조 변경 최소화, 기능 추가 방식** — `zero-rule-server`(zeroserver)과 `zero-rule-web`(zeroweb)의 기존 클래스·필터·매퍼·화면은 재구성하지 않고 새 파일을 추가한다. 기존 파일 수정은 설계 문서의 자체 점검표에 명시된 최소 범위로 한정한다. 베이스라인 커밋과의 diff로 확인한다.
2. **상세 주석** — 추가·수정한 모든 소스 파일 헤더에 `[역할] / [추가 이유 — 기준 항목] / [기존 구조와의 관계]`를, 주요 메서드에 동작·예외·주의사항을 적는다.
3. **변경 이력** — 파일을 수정하면 [version-history/CHANGELOG.md](version-history/CHANGELOG.md)를 갱신한다 ([AGENTS.md](AGENTS.md) 규칙).
4. **인증 범위** — 서버 토큰 인증(웹·WPF 통합 토큰)은 타 팀이 개발한다. 이 저장소는 WPF `IAuthHeaderProvider` 확장 지점과 서버 `WpfUserResolver` 어댑터만 구현한다 ([docs/design/04](docs/design/04_인증설계.md)).

## 디렉터리

문서는 저장소 루트 [docs](docs/README.md)에서 통합 관리한다. 설계·TODO, 인터페이스·예제, 검토·측정 가이드와 기존 WPF 옵션 가이드를 같은 문서 루트에 둔다.

| 경로 | 내용 | 출처 |
|---|---|---|
| `docs/design/` | 설계 기준(`기준0.1.txt`)과 설계·TODO 문서 01~53(삭제·통합으로 일부 번호 결번) | 신규 |
| `db/oracle/` | Oracle DDL·샘플 (`POPUP` 스키마) | 신규 |
| `api/examples/` | 신규 WPF API JSON 예제 | 신규 |
| `zero-rule-server/` | 주 서버 (Spring Boot 3.4.1, MyBatis, Oracle) | 업스트림 zero-rule-server @56bb0c5 (2026-09-20 교체) |
| `zero-rule-web/` | 관리자 웹 (Next.js) | 베이스라인 |
| `popup-frameWork/` | WPF 클라이언트 (.NET 10) | 베이스라인 |
| `ERD/` | PostgreSQL 기준 DDL·검토 문서 (Oracle 전환 원본 참조용) | 베이스라인 |
| `docs/interfaces/` | `WPF/`: WPF Client API 계약서 `POPUP_INTERFACE_SPEC.md`(v3.7)·WPF 에이전트 사양서·전체 기능 정의서·Excel 정의서 `WPF_SPEC_v<버전>.xlsx`(생성: `scripts/export-wpf-spec-xlsx.py`)·Word/PDF. `Web/`: 관리자 웹 문서. `Server/`: 서버 샘플 문서. `examples/`: 예제 JSON. 구버전 Word/PDF는 Git 제외 로컬 폴더 `docs/interfaces/OLD/`에만 둔다 | 신규(베이스라인 문서 대체) |
| `docs/reviews/` | 미리보기·WPF 정합성, 저사양 PC VIDEO 측정 가이드, TODO 변경 라인별 설명, Trello 완료 이력·현행 구조 대조 | 신규 |
| `scripts/`, `shell/`, `OFFLINE_WPF_BUILD.md` | 빌드·실행 스크립트 | 베이스라인 |

## 베이스라인에서 제외한 항목

저장소 용량을 위해 다음은 커밋하지 않는다 (`.gitignore`). 필요하면 sample 저장소에서 복사한다.

| 항목 | 크기 | 비고 |
|---|---|---|
| `offline-sdk/dotnet-sdk-10.0.400-win-x64.exe` | 215MB | 폐쇄망 빌드용. `OFFLINE_WPF_BUILD.md` 참조 |
| `offline-packages/nuget/*.nupkg` | 97MB | 동일 |
| `popup-frameWork/dist/` | 146MB | 게시 결과물 |
| `popup-api/` | – | 별도 팝업 서버. 설계상 폐기(주 서버 단일화) |
| `ERD/2026hyundaicard_popup_data_insert.sql`, `popup-frameWork/Popup/Docs/2026hyundaicard_popup_data_insert.sql` | 14MB×2 | PostgreSQL 데이터 스냅샷. Oracle 전환 후 불필요 |
| `.vs/`, `zero-rule-server/.idea/` | – | IDE 캐시 |
| `zero-rule-server/.git-upstream-56bb0c5/` | – | 업스트림 클론의 .git을 이름만 바꿔 보관(별도 저장소 이력) |

## 구현 순서·진행 상태

[docs/design/09_전환계획_및_미결사항.md](docs/design/09_전환계획_및_미결사항.md) §1 을 따른다: Oracle 스키마 → 서버 매퍼 Oracle 변환 → 사용자 식별 어댑터 → WPF 조회 API → WPF 결과 API → WPF 클라이언트 → 관리자 웹(선택).

아래 표는 2026-09-20 시점 스냅샷이다. 이후 변경은 다음과 같다.

- 관리자 웹: 팝업 편집기·미리보기를 개편했다(IMAGE 크기 모드·TEXT 서식 편집·VIDEO 재생 옵션·배경/위치/폰트 등, 설계 14·22·23·27·28 등).
- 구 사용자 API(`/p/api/popups?userId=` 등 WPF-01~06)는 설계 18 L-0(2026-09-28)에서 삭제했다. 남은 API는 관리자 `/apis/popup/*`, WPF `/p/api/wpf/auth/login`·`/p/api/wpf/popups`(+`/results`), 영상 `/p/api/popups/video`다.
- 최신 진행 상태는 `docs/design/`의 각 TODO 문서와 [version-history/CHANGELOG.md](version-history/CHANGELOG.md)를 기준으로 한다.

| 단계 | 상태 (2026-09-20 스냅샷) | 검증 |
|---|---|---|
| 1 Oracle 스키마 | 완료 — 21c XE `XEPDB1`에 `db/oracle/00~03` 적용 | 테이블 17·시퀀스 12·샘플 적재 |
| 2 서버 Oracle 전환 | 완료 `74456d2` | **실DB 롤백 테스트 통과**(`PopupQuestionDatabaseTest`) |
| 3~5 신규 WPF API | 완료 `8697300` | 단위·MockMvc + **실DB 롤백 테스트**(`WpfPopupDatabaseTest`) 46개 통과 |
| 6 WPF 클라이언트 | 완료 `65247b7` | `dotnet build` 경고 0·오류 0. 실연동 확인(`1f9eabc`) |
| 7 관리자 웹 | 변경 불필요(베이스라인이 이미 SURVEY 채점 입력 숨김) | 코드 확인 |
| 서버 베이스라인 교체 | 완료 `0294d1e` + popup 재적용 — **전체 zeroserver가 Oracle에서 기동**(로컬 XE, `ZERO_RULE_DB_*` 환경변수) | 서버 테스트 50개 통과·skip 0. 전체 서버로 `/p/api/wpf/popups` 401/200, 결과 ACCEPTED·DUPLICATE 확인 |
| 원격 개발 DB 연동 | 완료 — Oracle **11g XE**(192.168.114.71) `zero-rule` 스키마에 팝업 DDL·샘플 적용, 매퍼 스키마 한정자 설정화(`custom.popup.schema`) | 원격 실DB·HTTP 테스트 통과. **WPF exe → 전체 서버 → 원격 DB** 왕복(TEXT 팝업 닫기 → USER_POPUP_STATUS·영수증·로그) 확인 |
| SSO·토큰 프로토타입 (설계 10) | 완료 — WPF `SsoClient`(Windows 통합 인증)→`POST /p/api/wpf/auth/login`→메모리 Bearer 토큰, 서버 메모리 토큰 저장소(TTL 10분)·토큰 검사 식별기(로컬 프로파일 `custom.wpf-auth-prototype.enabled=true`) | 서버 테스트 59개 통과·skip 0. **WPF exe + 임시 SSO 프로그램(`popup-frameWork/MockSso`, Negotiate 도전) + 전체 서버(TTL 20초)**: 최초 로그인 → 팝업 GET 200, 만료 후 결과 POST 401 → 재로그인 → 같은 resultId 재전송 → 영수증 1건 ACCEPTED, 1분 정기 재로그인 확인 |
| 8 구 API 제거 | (스냅샷 당시 미수행) → 설계 18 L-0(2026-09-28)에서 구 사용자 API 삭제 | 설계 18 참조 |

## 서버 실행 (zero-rule-server)

- **SSO·토큰 프로토타입(설계 10)**: 로컬 프로파일은 `custom.wpf-auth-prototype.enabled=true`라 `/p/api/wpf/**`가 **Bearer 토큰만** 통과한다(`X-Dev-User-Id`는 무시). WPF `appsettings.json`의 `Auth.Mode=SsoPrototype`·`Auth.SsoUrl`(기본 `http://localhost:8099/...` = 모의 SSO)로 자동 로그인한다. 사내 SSO 없이 확인하려면 임시 SSO 프로그램 `dotnet run --project popup-frameWork/MockSso`(또는 `shell\start-dev.ps1 -MockSso`)를 띄운다 — 실제 SSO처럼 Windows 통합 인증(Negotiate) 도전을 하고 `MAIN_USER_ID`/`MAIN_USER_CLASSI_CODE` XML을 돌려준다(`--user`/`--class`/`--anonymous`/`--fail`). 로그인만 따로 확인하려면 `popupSample.exe --show-main`으로 관리 화면을 띄운 채 시작해 **"SSO 로그인 테스트"** 버튼을 누른다(SSO GET → XML 파싱 값 → 로그인 API → 토큰 만료 시각을 단계별로 표시). 만료→401→재로그인을 빨리 보려면 `-TokenTtl 20s`(환경변수 `CUSTOM_WPF_AUTH_PROTOTYPE_TOKEN_TTL_MINUTES=20s`). 개발용 헤더 모드로 돌아가려면 `application-local.yml`에서 `enabled: false`, WPF `Auth.Mode=None`.

- 요구: JDK 17, Gradle wrapper 8.11.1, `repo.labcl.net`(cloverframework `3.0.3-SNAPSHOT`) 접근.
- **기본(원격 개발 DB, VPN 필요)**: 업스트림 `JndiResource`의 공통 개발 DB(`192.168.114.71:4004/XE`, **Oracle 11g XE 11.2.0.2**, 계정 `zero-rule`). 팝업 테이블은 이 계정 스키마 안에 있고(`application-dev_db.yml`의 `custom.popup.schema: ""`), `db/oracle/01·02`가 적용돼 있다(2026-09-20). 비밀번호는 저장소에 두지 않으므로 환경변수 `ZERO_RULE_DB_PASSWORD`로 넣는다(설계 50 S1).
  ```powershell
  # 비밀번호: shell/dev-db.local.env.example을 shell/dev-db.local.env로 복사해 채우면 start-dev.ps1이 읽는다(Git 제외). 직접 실행할 때는 아래 환경변수를 설정한다.
  $env:ZERO_RULE_DB_PASSWORD='<원격 개발 DB 비밀번호>'
  cd zero-rule-server; .\gradlew :app:bootRun -Pprofile=local     # http://localhost:8080/zero-rule-server
  ```
- **로컬 XE 21c로 띄우기**(VPN 없이): 환경변수로 DB와 팝업 스키마를 지정한다(추가한 분기, 없으면 업스트림 값 그대로):
  ```powershell
  $env:ZERO_RULE_DB_URL='jdbc:log4jdbc:oracle:thin:@//localhost:1521/XEPDB1'; $env:ZERO_RULE_DB_USER='ZERO_RULE'; $env:ZERO_RULE_DB_PASSWORD='<pw>'
  $env:CUSTOM_POPUP_SCHEMA='POPUP'     # 로컬은 별도 POPUP 계정(설계 기본) → 매퍼 한정자 "POPUP."
  cd zero-rule-server; .\gradlew :app:bootRun -Pprofile=local
  ```
  로컬 DB에는 `db/oracle/00~03`(POPUP 스키마·ZERO_RULE 권한)과 공통 스키마(`db/oracle/10_*`, 참고용 변환본)가 있어야 한다. 스키마 배치 두 방식(별도 POPUP 계정 / 앱 계정 스키마)은 [db/oracle/README.md](db/oracle/README.md) 참조.
- **백엔드+프런트 동시 실행**: `powershell -ExecutionPolicy Bypass -File .\shell\start-dev.ps1` (기본 원격 DB; `-LocalDb`로 로컬 XE, `-SkipFrontend`/`-SkipBackend`). 프런트는 `http://localhost:3000`, `API_BASE_URL`을 창 환경변수로 주입하고 pnpm은 `packageManager` 버전을 npx로 실행한다.
- 팝업 슬라이스만 띄우기(공통 DB 불필요): `.\gradlew :app:wpfDevServer` (`POPUP_TEST_DB_*` 환경변수, 테스트 소스).
- 테스트: `.\gradlew :service:core:test :web:api:test :app:test --tests 'server.*popup*' --tests 'server.app.wpf.*'` — 실DB 테스트는 `POPUP_TEST_DB_PASSWORD`가 없으면 skip. 원격으로 돌리려면 `POPUP_TEST_DB_URL/USER/PASSWORD/SCHEMA=""`. 환경변수만 바꿔 다시 돌릴 때는 `cleanTest`를 앞에 붙인다(Gradle UP-TO-DATE).

## WPF 실행·빌드

- **Demo Mode** (서버·DB 없이 시연): `popupSample.exe --demo` 또는 `appsettings.json`의 `PopupApi.DemoMode: true`. 샘플 7종(텍스트·이미지·동영상·설문·퀴즈·동영상+퀴즈·푸터 바로가기) 중 하나를 골라 "선택한 샘플 실행"하거나 "전체 실행"하고, "옵션 설정"(그룹 탭·조건부 표시·즉시 검증·탭별 기본값 복원, 취소 시 원본 유지)으로 샘플별 옵션을 바꾼다. 창이 닫힐 때 만들어지는 결과 항목과 인메모리 서버(`DemoPopupGateway`)의 응답을 화면 오른쪽 로그에 JSON으로 보여 준다. 숨김·완료는 실서버처럼 다음 조회에서 제외되며 "상태 초기화"로 되돌린다.
- **API Demo** (개발계/검증계 수동 호출, 설계 51): `popupSample.exe -Demo -Api`. Demo 화면에서 Base URL·인증(로그인 JSON 또는 토큰)·조회 요청 JSON을 입력해 실제 API를 버튼으로 호출하고, 응답 팝업 표시·결과 실제 전송과 HTTP 요청·응답(토큰 마스킹)을 확인한다. 자동 폴링 없음. 상세는 `popup-frameWork/README.md`의 "API Demo".
- **로컬/폐쇄망 주소·경로 전환**: 저장소 루트에서 `.\scripts\set-wpf-api-target.ps1 -Target Local|Closed`(BaseUrl·조회/저장/로그인 경로·SSO 주소, 값은 `scripts/wpf-api-targets.json`). 설명은 `popup-frameWork/README.md` 4-1.
- **실서버 모드**: `appsettings.json`의 `BaseUrl`(예: `http://localhost:8080/zero-rule-server`, `/p`는 API 경로 쪽), 개발 단계에서는 `DevUserId`(서버 `custom.wpf-popup.dev-user-header=true` 필요).
- **단일 exe 게시** (self-contained, win-x64. 2026-10-12 오프라인 `-SingleFile` 빌드 기준 91,631,438바이트 — `OFFLINE_WPF_BUILD.md`):
  ```powershell
  cd popup-frameWork
  dotnet publish Popup/Popup.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None --source https://api.nuget.org/v3/index.json -o publish/win-x64
  ```
  결과: `popup-frameWork/publish/win-x64/popupSample.exe` (Git 제외). 폐쇄망은 `OFFLINE_WPF_BUILD.md`·`scripts/build-wpf-offline.ps1 -SingleFile`(결과 `publish/win-x64-single/popupSample.exe`) 참조. 폐쇄망 반입 묶음은 `scripts/export-offline-package.ps1`로 만든다.

로컬 빌드 시 NuGet: 저장소 `NuGet.config`는 폐쇄망 오프라인 소스만 가리키고 nupkg는 커밋하지 않으므로, 온라인 환경에서는 `dotnet restore --source https://api.nuget.org/v3/index.json` 로 복원한다.
