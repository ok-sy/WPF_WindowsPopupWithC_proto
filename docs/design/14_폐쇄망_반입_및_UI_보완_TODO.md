# 14. 폐쇄망 반입 준비 및 WPF UI 보완 TODO

## 0. 목적

현재 팝업 시스템 프로토타입을 폐쇄망 개발/검증 환경으로 옮기기 전에
문서, 서버/웹 소스, WPF 소스 반입 범위를 정리하고
추가 UI 요구사항(폰트 크기 설정)을 함께 관리한다.

이번 TODO의 범위는 다음 네 가지다.

1. 기존 Word 인터페이스 정의서를 현재 구현 기준으로 최신화
2. zero-rule-server는 팝업 관련 소스만 선별하여 폐쇄망 반입 준비
3. zero-rule-web은 팝업 관련 소스만 선별하여 폐쇄망 반입 준비
4. popup-frameWork는 빌드 산출물(EXE/DLL 등) 제외, 소스만 폐쇄망 반입 준비
5. Header / Footer / 본문 폰트 크기를 관리자 설정으로 조절 가능하게 보완

---

## 1. 기존 Word 인터페이스 정의서 최신화

### 1.1 기준 파일

기존 편집용 기준본:

```text
WPF_Popup_API_Interface_Baseline_With_Admin_Content_Options.docx
```

현재 구현과 차이가 있으므로
최종 폐쇄망 반입 전에 지금 기준으로 다시 정리한다.

### 1.2 반영해야 할 현재 구조

기존 개별 API 중심 구조를 현재 WPF 전용 인터페이스 기준으로 갱신한다.

현재 핵심 API 방향:

```text
POST /p/api/wpf/auth/login
GET  /p/api/wpf/popups
POST /p/api/wpf/popups/results
```

기존 문서에 남아 있을 수 있는 아래 개별 호출은
현재 사용 여부를 다시 확인하고 구형/참고 인터페이스로 구분한다.

```text
/popups/{popupId}/hide
/popups/{popupId}/responses
/popups/{popupId}/video-progress
/popups/{popupId}/events
/popups/statuses
```

현재 방향은 팝업 결과를
`/api/wpf/popups/results`로 통합하는 구조다.

### 1.3 인증/공통 Header 반영

문서에 현재 WPF 인증 흐름을 포함한다.

```text
WPF 시작
→ 사내 SSO 사용자 정보 획득
→ WPF 로그인 API
→ 메모리 토큰 발급
→ Authorization: Bearer ...
```

추가 계획으로 확정된 Client Version도 공통 Header에 반영한다.

예:

```http
Authorization: Bearer <token>
X-Client-Version: 1.4.2
```

서버 최소 지원 버전 미달 시
`426 Upgrade Required` 처리 계획도 인터페이스 정의서에 포함한다.

### 1.4 결과 API 최신화

현재 결과 유형 기준으로 IN/OUT 표와 Sample을 다시 작성한다.

```text
CLOSED
HIDDEN
SUBMITTED
VIDEO_WATCHED
```

공통:

```text
resultId
popupId
resultType
displayedAt
closedAt
```

유형별:

```text
HIDDEN
- hideDays

SUBMITTED
- answers
- score
- passed

VIDEO_WATCHED
- durationSeconds
- watchedSeconds
- positionSeconds 등 현재 DTO 기준 필드
```

실제 DTO 명칭은 코드 구현 완료 후 최종 확인하여 Word와 일치시킨다.

### 1.5 설문/퀴즈 판정 정책 반영

현재 확정 방향:

```text
필수 응답 검증 → WPF
점수 계산       → WPF
통과 여부       → WPF
서버            → 결과 저장 중심
```

현재 용도는 신규 입사자 안내 영상,
간단 설문/퀴즈 수준이므로 서버 재채점은 현재 범위에서 제외한다.

### 1.6 영상 시청 정책 반영

현재 목적:

```text
신규 입사자 안내 영상 등의 시청 완료 여부 확인
```

WPF가 시청 비율과 완료 여부를 판단하고
최종 결과만 서버에 전송하는 방향으로 문서화한다.

---

## 2. zero-rule-server 폐쇄망 반입 준비

### 2.1 원칙

zero-rule-server 전체 소스를 반입하지 않고
이번 팝업 기능에 직접 관련된 변경 범위만 선별한다.

단, 팝업 코드가 기존 공통 클래스/설정에 의존하는 경우
컴파일에 꼭 필요한 최소 공통 파일은 별도 목록으로 추가한다.

### 2.2 우선 반입 대상

#### Domain

```text
zero-rule-server/domain/src/main/java/server/domain/popup/**
```

포함 예:

```text
popup/wpf/**
PopupResponseDto
PopupQuestionDto
PopupSubmit*
Video*
AdminPopup*
```

#### Repository / Mapper

```text
zero-rule-server/repo/core/src/main/java/server/repo/core/mapper/popup/**
zero-rule-server/repo/core/src/main/resources/mappers/popup/**
```

#### Service

```text
zero-rule-server/service/core/src/main/java/server/service/core/popup/**
```

포함 예:

```text
PopupService
PopupContentAssembler
PopupQuestionRules
wpf/WpfPopupService
wpf/WpfResultProcessor
```

#### Web API

```text
zero-rule-server/web/api/src/main/java/server/web/api/popup/**
zero-rule-server/web/api/src/main/java/server/web/api/payload/popup/**
```

포함 예:

```text
PopupAdminController
WpfPopupController
WpfApiExceptionHandler
WpfUserResolver 계열
auth/WpfAuthController
auth/WpfPrototypeTokenStore
WpfResultRequest
WpfLoginRequest
```

#### 설정

팝업 전용 설정 클래스 확인:

```text
zero-rule-server/base/src/main/java/server/base/props/WpfPopupProps.java
```

추가로 실제 폐쇄망 서버에서 필요한
DB/JNDI/프로파일 설정 변경분이 있는지 최종 점검한다.

### 2.3 제외 원칙

팝업과 관계없는 기존 Zero Rule 업무 기능은 반입 대상에서 제외한다.

예:

```text
기존 Rule Interface 기능
기존 비팝업 Controller
기존 비팝업 화면/API
팝업 작업과 무관한 도메인
```

### 2.4 반입 전 체크

- [x] 팝업 관련 변경 파일 목록 생성 (scripts/export-offline-package.ps1 → MANIFEST-B-server.txt)
- [x] 신규 파일 / 수정 파일 구분 (MANIFEST A/M 상태)
- [x] 공통 의존 파일 확인 — 2026-11-03 대조: 공통 의존 파일은 반입 스크립트 MANIFEST로 반입본마다 확인
- [ ] Oracle 대상 SQL/Mapper 확인
- [ ] 테스트 코드 중 팝업 관련 항목 별도 보관
- [ ] 폐쇄망 기존 프로젝트와 충돌 파일 확인
- [ ] 절대경로/개발 DB 주소/로컬 설정 제거 또는 환경화
- [x] 개발용 `DevUserId` 최종 처리 결정 — 2026-11-03 대조: 반입 직전 DevUserId 비우기로 결정(747행)
- [x] SSO Prototype 코드를 운영 반입할지 최종 결정 — 2026-11-03 대조: prototype 설정 false로 반입 결정(747행)
- [x] Client Version 검증 구현 반영 여부 확인 (설계 13 구현 완료)

---

## 3. zero-rule-web 폐쇄망 반입 준비

### 3.1 원칙

zero-rule-web 전체 프론트 소스가 아니라
팝업 관리자 기능에 해당하는 소스만 선별한다.

기존 프로젝트의 공통 Layout, API Client, MUI Theme 등에 의존하는 부분은
폐쇄망 기존 소스에 이미 존재하는지 확인하고
없는 것만 최소 추가한다.

### 3.2 우선 반입 대상

관리자 팝업 등록/수정 UI:

```text
zero-rule-web/main/src/features/RgstPop/**
```

현재 확인되는 주요 파일:

```text
PopupEditorDialog.tsx
PopupPreview.tsx
PopupQuestionEditor.tsx
PopupQuestionTemplatePicker.tsx
PopupTemplateDialog.tsx
normalizePopupLink.ts
```

팝업 관련 공통 유틸:

```text
zero-rule-web/main/src/lib/popup-handle.ts
```

도메인/API:

```text
zero-rule-web/sub/domain/src/model/PopupAdmin.ts
zero-rule-web/sub/domain/src/user-apis/PopupAdminApi.ts
```

새 창 미리보기 페이지 `zero-rule-web/main/pages/popup-preview.tsx`는 편집기 내 "실제 크기로 보기" 모달로 대체되어 삭제했다(설계 18 W-2).

### 3.3 제외 원칙

```text
InterfaceMgmt
기존 Zero Rule 관리 기능
팝업과 무관한 페이지/도메인/API
node_modules
빌드 산출물
.next
dist
coverage
```

### 3.4 반입 전 체크

- [x] 팝업 UI 변경 파일 목록 확정 (MANIFEST-C-web.txt)
- [x] 신규/수정 파일 구분 (MANIFEST A/M 상태)
- [x] pnpm dependency 추가 여부 확인 — 2026-11-03 대조: 반입본 생성 시 package 변경 여부 확인(npm 변경 없으면 묶음 미포함)
- [ ] 폐쇄망 package store에 필요한 npm package 존재 여부 확인 — 2026-11-03 대조: 대체: pnpm store 오프라인 설치는 node_modules 폴더 복사 방식으로 대체(2026-11-02)
- [x] API base URL 하드코딩 확인 — 2026-11-03 대조: WPF 소스의 localhost는 주석·예시뿐, BaseUrl은 appsettings
- [ ] PopupAdmin DTO와 서버 DTO 최신 일치 확인
- [x] Header/Footer/본문 폰트 크기 설정 UI 추가 (PopupEditorDialog, 2026-09-22)
- [ ] FIXED 크기 화면 초과 방어와 관리자 입력 범위 정합성 확인 — 2026-11-03 대조: 대체: FIXED 크기 모드 제거(TODO18)·IMAGE 공통 크기 TODO58로 대체
- [ ] Preview와 실제 WPF 렌더링 차이 확인

---

## 4. popup-frameWork 폐쇄망 반입 준비

### 4.1 원칙

WPF는 빌드 완료 EXE를 반입하는 것이 아니라
폐쇄망에서 직접 빌드할 수 있도록 **소스만 반입**한다.

즉 외부망 산출물을 실행 파일 형태로 가져가지 않는다.

### 4.2 반입 대상

```text
popup-frameWork/Popup.slnx
popup-frameWork/Popup/**
popup-frameWork/README.md
```

소스/설정/리소스 포함:

```text
*.cs
*.xaml
*.csproj
*.json
*.pubxml (필요 시)
Media 리소스
Docs
```

MockSso가 폐쇄망 SSO 확인에 필요하면 별도 포함:

```text
popup-frameWork/MockSso/**
```

실제 사내 SSO만 테스트할 예정이면 MockSso는 선택 항목으로 둔다.

### 4.3 반입 제외

반입 패키지에 아래 빌드 산출물을 포함하지 않는다.

```text
bin/**
obj/**
publish/**
*.exe
*.dll
*.pdb
*.deps.json
*.runtimeconfig.json
```

단,
NuGet 패키지 자체는 WPF 소스 산출물이 아니므로
폐쇄망 빌드 의존성 패키지로 별도 관리한다.

### 4.4 별도 준비해야 할 개발환경 의존성

소스 반입과 별개로 폐쇄망 PC에 준비:

```text
.NET SDK 10
필요 NuGet packages
VS Code C# VSIX
.NET Install Tool VSIX
WPF/XAML 지원 VSIX
필요 시 SharpDbg
WebView2 NuGet/Runtime (실제 사용 기능이 있을 경우)
```

### 4.5 반입 전 체크

- [x] `dotnet restore`가 외부 인터넷 없이 가능한 패키지 구성 확인 — `net10.0-windows10.0.17763.0` 대상 폐쇄망 검증 완료 확인 반영(2026-10-17, 개발자 확인 기준).
- [x] `dotnet build` 폐쇄망 성공 확인 — 같은 대상 프레임워크의 검증 완료 확인 반영(2026-10-17). 이번 문서 정리에서 재실행한 결과는 아님.
- [ ] DemoMode=true 구동 확인
- [ ] 실제 API Mode 구동 확인
- [ ] appsettings의 외부망 주소 제거/변경
- [ ] SSO URL 폐쇄망 실제 주소 적용
- [x] 소스에 개인 PC 절대경로가 없는지 확인 — 2026-11-03 대조: popup-frameWork .cs/.csproj/.xaml 개인 경로 grep 0건
- [x] bin/obj/publish 삭제 후 반입 패키지 생성 (스크립트가 제외 복사)
- [x] EXE/DLL/PDB 미포함 확인 (스크립트 누출 검사)
- [x] Media 파일 반입 필요 여부 확인 — 2026-11-03 대조: Media는 EmbeddedResource로 EXE에 포함(Popup.csproj)
- [ ] Windows 시작프로그램 Registry 이름 최종 확정
- [x] Client Version 생성 기준 확정 (csproj <Version> = InformationalVersion, 1.0.0)

---

## 5. Header / Footer / 본문 폰트 크기 설정

### 5.1 요구사항

관리자 화면에서 팝업의 다음 영역별 폰트 크기를 설정할 수 있게 한다.

```text
Header
Footer
본문(Content)
```

각 영역은 독립적으로 설정 가능해야 한다.

예:

```text
HeaderFontSize  = 18
BodyFontSize    = 15
FooterFontSize  = 13
```

### 5.2 데이터 전달 방향

관리자 Web:

```text
폰트 크기 입력
↓
Server 저장
↓
WPF Popup API 응답
↓
PopupFactory
↓
PopupOptions
↓
PopupWindow / Content View
```

### 5.3 권장 필드

공통 Popup 옵션에 다음 필드를 추가하는 방향을 검토한다.

```text
headerFontSize
bodyFontSize
footerFontSize
```

WPF:

```csharp
public double HeaderFontSize { get; set; } = 16;
public double BodyFontSize { get; set; } = 14;
public double FooterFontSize { get; set; } = 12;
```

정확한 기본값은 현재 XAML 스타일 값을 확인한 뒤
기존 화면과 동일하게 결정한다.

### 5.4 Header 적용 대상

예:

```text
PopupWindow 상단 제목
```

대상 후보:

```text
PopupTitleText.FontSize
```

### 5.5 Footer 적용 대상

예:

```text
닫기 버튼
다시 보지 않기
Footer 안내문구
```

Footer 내 모든 글자에 동일 옵션을 적용할지,
버튼/체크박스를 별도 크기로 둘지는 구현 시 현재 XAML 구조를 확인한다.

현재 요구사항에서는 우선 **Footer 공통 FontSize** 하나로 처리한다.

### 5.6 본문 적용 대상

본문은 타입마다 View가 다르므로 공통 처리 범위를 정의해야 한다.

```text
TEXT
IMAGE 설명
VIDEO 제목/설명
SURVEY/QUIZ 질문/설명
```

1차 정책:

```text
bodyFontSize = 각 콘텐츠 View의 기본 본문 텍스트 크기
```

단,
퀴즈/설문의 선택지나 강조문구처럼
기존에 의도적으로 크기가 다른 요소는
상대적 계층을 유지할지 추가 검토한다.

### 5.7 입력 방어

관리자에서 비정상적으로 큰/작은 폰트가 들어오는 것을 막는다.

예시 권장 범위:

```text
최소 10
최대 40
```

실제 범위는 시연 후 조정한다.

WPF에서도 서버값을 그대로 신뢰하지 않고
최종 Clamp를 두는 것이 안전하다.

예:

```csharp
double fontSize =
    Math.Clamp(
        options.BodyFontSize,
        10,
        40);
```

### 5.8 기존 데이터 호환

기존 DB 데이터에 폰트 크기 값이 없더라도
현재 화면과 동일하게 표시되어야 한다.

즉 필드는 nullable 또는 기본값 처리한다.

```text
값 있음 → 관리자 설정값 사용
값 없음 → 기존 기본 FontSize 사용
```

---


## 5A. WPF Service 폴더 / namespace 정합성 정리

### 5A.1 현재 상태

현재 WPF 프로젝트에는 다음과 같은 불일치가 있다.

```text
폴더명: popup-frameWork/Popup/Service/
namespace: Popup.Services
```

C# 문법상 폴더 구조와 namespace는 강제로 일치할 필요가 없으므로 컴파일은 가능하다.
하지만 IDE0130 같은 namespace/folder structure 스타일 진단이 발생할 수 있고,
소스를 처음 보는 사람이 파일 위치와 namespace 관계를 헷갈릴 수 있다.

### 5A.2 권장 정리 방향

특별한 호환성 이유가 없다면 폴더명과 namespace를 맞춘다.

권장안:

```text
폴더: popup-frameWork/Popup/Services/
namespace: Popup.Services
```

현재 서비스 클래스가 여러 개이므로 단수형 `Service`보다 복수형 `Services`가 자연스럽다.

대상 예:

```text
PopupService.cs
PopupApiService.cs
PopupResultQueue.cs
PopupResultBuilder.cs
WindowsStartupService.cs
DemoPopupGateway.cs
DemoPopupDataService.cs
DemoMediaPathService.cs
CrashGuard.cs
Auth/**
```

### 5A.3 변경 시 확인사항

폴더명만 `Service` → `Services`로 변경하고 각 파일의 namespace가 이미 `Popup.Services` 또는 `Popup.Services.Auth`라면
대부분의 C# 코드 수정은 필요하지 않다.

다만 다음은 확인한다.

- [x] csproj에 특정 파일 경로를 직접 Include/Remove 하고 있는지 — 2026-11-03 대조: Services 이동(2026-09-22-06 git mv) 후 빌드·테스트 통과
- [x] 문서/README에 `Popup/Service/` 경로가 하드코딩되어 있는지 — 2026-11-03 대조: 같은 이동 작업에서 확인
- [x] 테스트/스크립트가 기존 경로를 참조하는지 — 2026-11-03 대조: 같은 이동 작업에서 확인
- [x] XAML이나 리소스 경로에 물리 경로가 직접 연결되어 있는지 — 2026-11-03 대조: 같은 이동 작업에서 확인
- [x] Git 이동 후 IDE0130이 사라지는지 — 2026-11-03 대조: 같은 이동 작업에서 확인
- [x] `dotnet build` 성공 여부 — 2026-11-03 대조: 이후 WPF 빌드·PopupWindowTests 반복 통과

### 5A.4 폐쇄망 반입 관점

폐쇄망 반입 전에 이 정리를 끝내면
새 환경에서 소스를 처음 열었을 때 namespace 경고와 폴더 혼동을 줄일 수 있다.

반입 기준도 다음처럼 단순해진다.

```text
Popup/Services/**
→ namespace Popup.Services

Popup/Services/Auth/**
→ namespace Popup.Services.Auth
```

### 5A.5 상태

```text
문서화: 완료
폴더 rename: 완료 (2026-09-22, git mv Popup/Service → Popup/Services)
코드 namespace 변경: 불필요 확인 (Popup.Services / Popup.Services.Auth 그대로)
경로 참조 갱신: popup-frameWork/README.md, docs/interfaces/POPUP_INTERFACE_SPEC.md, docs/design/10·12·13 (CHANGELOG 과거 이력은 그대로 둠)
csproj 직접 Include 없음, XAML 물리 경로 없음, 스크립트 참조 없음
빌드 테스트: dotnet build Popup.slnx 경고 0·오류 0 (IDE0130 경고 없음)
```

## 6. 관련 기존 TODO/설계와 함께 확인

폐쇄망 반입 전에 아래 문서의 후속 코드 변경도 같이 확인한다.

```text
docs/design/11_WPF_FIXED_화면초과_방어_수정계획.md
docs/design/12_WPF_결과제출_UX_및_로컬판정_수정계획.md
docs/design/13_WPF_클라이언트_버전_서버검증_계획.md
```

특히 다음은 반입 직전에 코드와 문서 일치 여부를 재검증한다.

- [x] FIXED 화면 초과 방어 — 구현 완료(설계 11 §11), 실제 초과 값 화면 확인은 미수행
- [x] 결과 로컬 저장 후 UI 즉시 종료 — 구현 완료(설계 12 §14)
- [x] 설문/퀴즈 WPF 로컬 판정 — 구현 완료(QuizGrader, 서버는 QUIZ에만 정답 키 제공)
- [x] 영상 시청 완료 로컬 판정 — 기존 로직 유지 확인(PopupWindow.CloseButton_Click → HasReachedCompletion)
- [x] 서버 Client Version 검증 — 구현 완료(설계 13 §15), WPF 1.0.0 / 서버 minimum 1.0.0
- [x] SSO 최초 1회 조회 / 토큰 재발급 정책 — 기존 구현(설계 10 §14) 유지, 426 시 정기 재로그인 루프 중단 추가
- [x] Header/Footer/본문 폰트 크기 옵션 — 구현 완료(§5, 아래 상태 참고)

---

## 7. 최종 폐쇄망 반입 산출물 구분

최종적으로 반입 자료를 다음처럼 분리한다.

### A. 문서

```text
최신 Word 인터페이스 정의서
DB/ERD 관련 필요한 문서
WPF 실행/빌드 README
폐쇄망 빌드 절차
```

### B. Server 팝업 소스

```text
zero-rule-server의 popup 관련 신규/수정 소스
필수 공통 의존 소스
관련 SQL/Mapper
```

### C. Web 팝업 소스

```text
zero-rule-web의 팝업 관리자 기능 신규/수정 소스
필수 공통 의존 소스
```

### D. WPF 소스

```text
popup-frameWork 소스
XAML
csproj/slnx
설정
필요 리소스
```

빌드 산출물은 제외:

```text
EXE 제외
DLL 제외
PDB 제외
bin/obj/publish 제외
```

### E. 폐쇄망 개발 의존 패키지

```text
.NET SDK
NuGet offline packages
VSIX
필요 Runtime
```

소스 반입물과 개발도구/의존 패키지는 별도 묶음으로 관리한다.

---

## 8. 우선순위

### P0 — 폐쇄망 반입 전 필수

- [x] 인터페이스 정의서 현재 기준 최신화 — `docs/interfaces/POPUP_INTERFACE_SPEC.md` v2.0(WPF2-00~02·헤더·426·결과 통합·로컬 판정·폰트 크기 반영, 구형 WPF-01~06은 부록). Word: 사용자가 전달한 v2.0 기준본(`D:workPopupProject2026docsWPF_Popup_API_Interface_Baseline_With_Admin_Content_Options.docx`, 같은 구조)에 QUIZ 재채점 정책(2026-09-22-07)만 반영해 `docs/interfaces/WPF_Popup_API_Interface_v2.0.docx`로 저장소에 보관.
  > 2026-10-12: 구 Word/PDF 정의서(v2.0·v3.5·v3.6)는 로컬 전용 `docs/interfaces/OLD/`(Git 제외)로 옮겼다. 현행 계약은 `docs/interfaces/POPUP_INTERFACE_SPEC.md` v3.7과 Excel 정의서 `docs/interfaces/WPF_POPUP_INTERFACE_LATEST_MAIN.xlsx`.
- [x] Server 팝업 변경 파일 목록 확정 — `scripts/export-offline-package.ps1` 이 `git diff 0294d1e..HEAD -- zero-rule-server` 로 MANIFEST-B-server.txt(A=신규/M=수정) 생성. 공통 파일 수정분(M)은 7개: app/build.gradle.kts, JndiResource, MyBatisConfig, application-common/local/dev_db.yml, service/core/build.gradle.kts
- [x] Web 팝업 변경 파일 목록 확정 — 같은 스크립트가 `git diff f66e8ed..HEAD -- zero-rule-web` 로 MANIFEST-C-web.txt 생성(RgstPop 2개 + package.json/pnpm-lock.yaml)
- [x] WPF 소스-only 반입 패키지 생성 — 같은 스크립트 D-wpf(bin/obj/publish/.exe/.dll/.pdb 제외, 산출물 누출 검사 포함, `-IncludeMockSso` 선택). 로컬 실행 확인: A 34 / B 87 / C 4 / D 79(+MockSso 2) 파일
- [x] WPF 폐쇄망 빌드 의존 패키지 확인 — `net10.0-windows10.0.17763.0` 대상 폐쇄망 검증 완료 확인 반영(2026-10-17, §4.5). `-IncludeDevDependencies` 로 E 묶음 생성 가능. 서버·웹 의존성 및 실제 API/SSO 연동 검증과는 별도.
- [ ] appsettings / URL / 환경별 설정 확인 — 반입 직전 작업(BaseUrl·SsoUrl·DevUserId 비우기, 서버 dev-user-header/prototype false, wpf-client 버전)

### P1 — 기능 보완 후 반입 권장

- [x] FIXED 화면 초과 방어 (설계 11)
- [x] 결과 비동기 전송 UX (설계 12)
- [x] 로컬 설문/퀴즈 판정 (설계 12)
- [x] Client Version 검증 (설계 13)
- [x] Header/Footer/본문 폰트 크기 설정 (§5)

### P2 — 최종 검증

- [ ] DemoMode 전체 팝업 실행
- [ ] 실제 사내 SSO
- [ ] API 로그인
- [ ] Popup 조회
- [ ] 결과 저장/재전송
- [ ] 관리자 등록 → WPF 표시 E2E
- [ ] 폐쇄망 PC 재부팅 후 자동 실행

### P1A — 팝업 구버전 분기·미사용 소스 정리

- [x] [팝업 구버전 분기 및 미사용 소스 정리](18_팝업_구버전_분기_및_미사용_소스_정리_TODO.md) — 구 WPF-01~06 서버 엔드포인트(`/p/api/popups?userId=` 공개 경로, 인증 없음)·WPF 구 API 메서드·`TextPopupWindow` 등 미사용 소스 삭제, `imageSizeMode` FIXED(관리자 웹이 아직 생성)·데모 JSON 구형 문항/정답 키·content 중복 키·RATING5 등 구버전 데이터 분기를 웹→데이터→WPF 순서로 제거. 반입 패키지(§7) 재생성 전에 L-0(동작 변화 없는 삭제) 완료 권장.
  > 2026-10-12: 설계 18 L-0~L-5 코드 반영과 DB 스크립트 04~09 로컬 XE·원격 개발 DB 적용은 2026-09-28 완료. 화면 실행 검증(`--demo`, 서버 기동 후 HTTP, 관리자 브라우저)은 설계 18 기준 미실행으로 남아 있다.

### P3 — 최하위 우선순위 / 명시적 착수 요청 전 이행 금지

- ~~[WPF 단일 EXE 자동 업데이트](17_WPF_단일_EXE_자동업데이트_TODO.md)~~ — **폐기(2026-10-12)**. 설계 초안만 남기고 구현하지 않는다. 배포는 수동 EXE 교체를 유지한다.

---

## 후속 — 2026-12-02 운영 반입 소스 주석 간략화 (TODO14)

**상태: 구현·반입 스크립트 시험 생성 완료 / 다음 실제 반입본 생성·폐쇄망 확인 대기.** 2026-10-22 TODO71의 로컬 주석 정리와는 별개인 **반입본 표시·제공 방식** 작업이다.

### 확정 요구사항

- **로컬·기준 Git 원본의 상세 주석을 유지한다.** 설계 근거, 예외, 정책 및 개발·검증 이력은 기존 소스/문서에서 계속 추적할 수 있어야 한다.
- 운영 환경에 전달하는 **소스 주석은 기능 중심의 간결한 설명(원칙적으로 주석 위치당 1~2줄)** 을 목표로 한다. 상세 설계 배경·협의 과정·중복 설명은 반입본에서 최소화한다.
- 주석 간략화는 **소스 설명만 대상으로 하며 기능 코드·설정·API 계약·빌드 결과와 동작을 바꾸지 않는다.** 권한·보안 주의, 라이선스 표기, 특수 지시어, 예외 처리의 필수 설명은 일괄 삭제 대상으로 보지 않는다.
- **실행 EXE에는 일반 C# 소스 주석이 포함되지 않는다.** 이 요구는 폐쇄망 전달 *소스*를 대상으로 한다.

### 결정 (2026-12-02)

| 항목 | 결정 | 영향 |
|---|---|---|
| 변환 시점 | **반입 패키지 사본에서 생성.** `export-offline-package.ps1`이 worktree에서 복사한 묶음 폴더만 고친다 | 로컬 작업 트리·Git 원본 불변 |
| 적용 범위 | **웹·WPF 함께.** 2-zero-rule-web·3-popup-frameWork의 `.cs`·`.xaml`·`.ts`·`.tsx` | 설정(json)·스크립트(ps1)·문서·4-docs는 대상 아님 |
| Git Bundle 처리 | **번들 반입 폐기.** `-GitHistoryDir`·`scripts/export-git-history-bundle.sh` 삭제, 마지막으로 반입된 번들은 20261126(20261202 반입본은 미반입·삭제) | 폐쇄망 웹·WPF 폴더는 **폐쇄망 로컬 수정본을 기준으로 이어 간다**(반입 TAR를 diff로 비교해 반영, 폐쇄망 수정 유지, 통째 덮어쓰기 금지). 간략화된 주석 차이도 같은 방식으로 반영 |
| 축약 원칙·예외 | **기본 1~2줄, 필수 예외 유지(추천안 B)** | 아래 규칙 |
| 자동화 방식 | **파서 기반 + 검증 동반(A·B).** TS/TSX는 TypeScript 파서, C#·XAML은 문자열 보호 스캐너, 결과는 별도 방법으로 검증 | 불일치 시 패키지 생성 중단 |

### 구현 — `scripts/simplify-export-comments.cjs`

- 주석 덩어리 단위: 한 줄 전체인 `//` 주석이 이어진 줄들, `///` 문서 주석 줄들, 여러 줄 블록 주석(`/* */`, `<!-- -->`) 하나. 코드 뒤에 붙은 주석은 건드리지 않는다.
- 내용 줄이 2줄 이하이면 그대로 둔다. 넘으면 **기능 설명 줄을 앞에서부터 2줄** 남긴다. 정책 번호만 적힌 줄(`POL-xx : 이름`)·입출력 줄(`- in`/`- out`)·구분선은 다른 설명이 없을 때만 남긴다.
- 블록 주석의 여는 줄·닫는 줄, `///` 문서 주석의 XML 태그 줄은 구문 보존을 위해 항상 남긴다.
- 예외: `[실연동]`·`[옵션]`·`[주의]`·`[보안]`·`[필수]` 표식과 보안·라이선스·저작권·특허가 든 줄은 남긴다. eslint·`@ts-`·prettier·ReSharper·auto-generated·`/// <reference>` 등 도구 지시어가 든 덩어리는 통째로 둔다.
- 웹 M(수정) 파일은 baseline(`f66e8ed`)에 원래 있던 주석 덩어리를 고치지 않는다(폐쇄망 diff 최소화). 인계 샘플 `features/PopupcommonComponent/sample/`은 주석이 곧 인계 설명이라 고치지 않는다(`-CommentKeepPaths`).
- 반입 스크립트 옵션: `-KeepFullComments`(간략화 안 함), `-CommentMaxLines`(기본 2), `-CommentKeepPaths`. 결과 목록 `COMMENTS-<묶음>.txt`를 통합 TGZ에 넣고 README-IMPORT에 안내한다.

### 구현 시 확인할 사항

- [x] 대상 소스 및 주석 유형 조사 — WPF `.cs` 81·`.xaml` 11, 웹 `.ts` 32·`.tsx` 39(20261202 기준). `///` 1,409줄·`//` 5,274줄(WPF). 지시어는 반입 대상 웹 파일에 없음(있으면 통째 보존).
- [x] `Export-TreeBundle()`·`Export-GitDiffBundle()` 결과 묶음 폴더를 고치므로 **원본 작업 트리 불변**. 시험 생성 전후 `git status`로 `popup-frameWork`·`zero-rule-web` 변경 없음 확인.
- [x] Git Bundle 경로 — 번들 반입 폐기로 해당 없음(위 결정).
- [x] **주석 제외 코드 동등성 검사**: TS/TSX는 TypeScript 파서 잎 토큰 열 비교, C#·XAML은 주석 제거 후 비교, 대상이 아닌 파일은 바이트 비교·파일 목록 비교. 추가로 WPF는 원본·간략화 소스를 각각 Release·Debug(`DebugType=none`, `XamlDebuggingInformation=false`)로 빌드해 `popupSample.dll` SHA256 동일 확인. 문자열(일반·verbatim·raw·보간)·문자 리터럴·CDATA·JSX 텍스트 보호. BOM·줄바꿈 형식 유지 검사.
- [x] 특허·저작권·라이선스·보안·표식 줄 보존, 도구 지시어 덩어리 보존.
- [x] 변환 대상 목록·변경 요약(`COMMENTS-*.txt`)·MANIFEST·SOURCE-SHA256SUMS 생성.
- [x] 실패 시 **패키지 생성 중단**(해석 실패·검증 불일치·DLL 해시 불일치 모두 `throw`). 원본 사본은 `.offline-verify\comments-<날짜>`에만 둔다.

### 완료 기준 및 검증

- [x] 로컬/Git 원본 주석·파일 불변 — 묶음 사본만 수정, 시험 생성 전후 작업 트리 변경 없음.
- [x] 선택 범위 반입 소스의 일반 설명이 덩어리당 1~2줄, 예외 유지 규칙은 스크립트 머리 주석·이 문서에 기록.
- [x] 주석 제외 코드 동일·WPF 빌드 산출물(DLL) 동일 — 시험 생성(HEAD 71cc241)에서 확인.
- [x] Git Bundle 연속성 — 번들 폐기로 해당 없음. 반입 패키지 무결성(TAR·TGZ 체크섬) 기존 검사 통과.
- [ ] 다음 실제 반입본 생성(`-VerifyBuild` 포함)과 폐쇄망 적용 후 빌드·실행 확인. 폐쇄망 측 기존 subtree 연결 정리.

**2026-12-02 시험 생성(HEAD 71cc241, 임시 출력 폴더):** 웹 대상 63개 중 54개 파일·덩어리 211개·801줄, WPF 대상 94개 중 83개 파일·덩어리 363개·1,675줄 삭제. 검증 불일치 0, WPF Release·Debug DLL 해시 원본과 동일, TAR·TGZ 검사 통과. 실제 `offline-export` 반입본은 생성하지 않음.

## 후속 — 2026-12-04 데모 샘플 미디어 EXE 제외 (TODO14)

- **배경:** 1.0.0 반입 후 배포 용량 점검. 단일 EXE 91.9MB 중 데모 샘플 미디어(내장 `demo-video.mp4` 9.4MB·`demo-image.jpg` 0.12MB)가 약 9.9MB, 데모 코드는 압축 후 약 0.08MB(압축 전 IL 83KB·문자열 약 75KB·Demo 창 BAML 15KB), 나머지 약 82MB는 self-contained .NET·WPF 런타임. 런타임 설치형(framework-dependent)은 모든 사용자 PC에 .NET 설치·패치 관리가 필요해 채택하지 않고 런타임 포함 배포를 유지.
- **결정:** 데모 기능(인메모리 Demo·JSON 검증기 등)은 유지하고 샘플 미디어만 EXE·반입 소스에서 뺀다.
- **구현:** `Popup/Media/*`를 `scripts/fixtures/media/`로 이동(반입 제외), `Popup.csproj` EmbeddedResource 삭제 → Debug 빌드만 출력 폴더 `Media\`로 복사. `DemoMediaPathService`의 내장 리소스 추출(사용자 캐시) 단계 삭제(설정 URL → EXE 옆 Media → 오류 표시). 하네스 미디어 경로 변경.
- **결과:** Release 단일 EXE 91,915,598 → 82,009,948 Byte(−9.9MB), 반입본 WPF 묶음 약 9.5MB 감소. 폐쇄망 Demo IMAGE·VIDEO는 `DemoMedia` URL 또는 EXE 옆 Media 파일이 있어야 재생(없으면 미디어 오류 화면, 예외 없음).

---

## 9. 현재 상태

```text
TODO 문서화: 완료
인터페이스 정의서 최신화: Markdown v2.0 완료 / Word v2.0 docs/interfaces/WPF_Popup_API_Interface_v2.0.docx 보관(QUIZ 재채점 정책 반영)
  (2026-10-12: 구 Word/PDF는 로컬 전용 docs/interfaces/OLD/로 이동·Git 제외. 현행은 POPUP_INTERFACE_SPEC.md v3.7)
Server·Web·WPF 반입 패키지 생성: scripts/export-offline-package.ps1 작성·로컬 실행 확인 (2026-09-22)
Service → Services 폴더 정리: 완료
폰트 크기 기능 구현: 완료 (2026-09-22)
  Web   : PopupEditorDialog "폰트 크기" 입력 3개(헤더/본문/푸터, 10~40px, 비우면 기본) → content.headerFontSize/bodyFontSize/footerFontSize
          PopupPreview 헤더 제목·본문·푸터에 반영
  Server: DB 컬럼 없음(CONTENT_OPTIONS JSON). PopupService.validateFontSizeOptions 로 저장 시 10~40 검사
  WPF   : PopupOptions.HeaderFontSize/BodyFontSize/FooterFontSize(null=기본) → PopupFactory(content) → PopupWindow.ApplyFontSizes(Clamp 10~40)
  (2026-10-12, 설계 31-04~06: WPF API에서는 글꼴 크기 3개를 content가 아닌 popups[] 최상위로 내려주고 WPF는 content 키를 읽지 않음.
   관리자 API·DB CONTENT_OPTIONS 저장 위치는 유지)
          Header=PopupTitleText, Footer=다시 보지 않기 체크박스+닫기 버튼, 본문=IBodyFontSizeAware(TEXT 본문 4개·IMAGE 설명·VIDEO 설명·설문 선택지/문항)
빌드/테스트: dotnet build 경고 0·오류 0, 서버 popup.* 단위 테스트 통과, RgstPop tsc --noEmit 오류 0
실행 테스트: 미수행 — 관리자 화면에서 폰트 크기 저장 → WPF 표시 확인 필요(P2 E2E)
```
