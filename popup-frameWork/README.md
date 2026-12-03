# Popup WPF Client

이 문서는 `popup-frameWork` WPF 프로그램을 **실제 실행 순서대로** 따라가기 위한 입문용 README다.

처음 소스를 볼 때는 아래 순서대로 읽으면 된다.

```text
1. Popup/App.xaml.cs
2. Popup/MainWindow.xaml.cs
3. Popup/Services/Auth/SsoClient.cs
4. Popup/Services/Auth/WpfLoginClient.cs
5. Popup/Services/Auth/SsoAuthHeaderProvider.cs
6. Popup/Services/PopupApiService.cs
7. Popup/Services/PopupService.cs
8. Popup/Factories/PopupFactory.cs
9. Popup/Managers/PopupManager.cs
10. Popup/Views/Windows/PopupWindow.xaml.cs
11. Popup/Services/PopupResultBuilder.cs
12. Popup/Services/PopupResultQueue.cs
```

---

## 1. 전체 실행 흐름

```text
popupSample.exe 실행
    ↓
App.xaml.cs
    ↓
MainWindow 생성
    ↓
appsettings.json 읽기
    ↓
인증 객체 생성
    ↓
SSO 사용자 정보 조회
    ↓
Zero 로그인 API 호출
    ↓
Bearer Token 메모리 보관
    ↓
팝업 조회 API 호출 (팝업 1건 또는 null)
    ↓
서버 JSON 수신
    ↓
PopupService
    ↓
PopupFactory
    ↓
PopupOptions
    ↓
PopupManager
    ↓
PopupWindow 표시
    ↓
사용자 닫기 / 숨김 / 설문 / 영상 시청
    ↓
PopupResultBuilder
    ↓
PopupResultQueue
    ↓
결과 API 전송 (결과 1건)
    ↓
nextStatus=AVAILABLE이면 즉시 다음 조회, EMPTY면 조회 간격 대기
```

SSO 조회와 로그인 API 호출은 별도 시작 단계가 아니라 **첫 `POST /p/api/wpf/popups` 를 보내기 직전**에
`SsoAuthHeaderProvider.GetAuthorizationHeaderAsync()` 안에서 지연 실행된다(위 흐름도의 순서는 같다).

WPF는 **누가 어떤 팝업을 봐야 하는지 판단하지 않는다.**

서버의:

```text
POST /p/api/wpf/popups
```

응답이 이미 서버가 고른 표시 대상 1건(`popup`, 없으면 `null`)이므로, WPF는 받은 팝업을 화면으로 변환해서 표시하는 역할에 집중한다([설계 35] 단건 순차 흐름).

---

## 2. 프로그램 시작

### 파일

```text
Popup/App.xaml
Popup/App.xaml.cs
```

### App.xaml

```xml
<Application ...
             ShutdownMode="OnExplicitShutdown">
```

백그라운드 상주 프로그램이므로 MainWindow가 숨겨지거나 팝업 창이 모두 닫혀도 프로그램이 자동 종료되지 않게 한다.

### App.xaml.cs

실제 WPF 프로그램 시작점은:

```csharp
protected override void OnStartup(StartupEventArgs e)
```

이다.

실행 순서:

```text
popupSample.exe
↓
CrashGuard 설치
↓
Mutex로 중복 실행 방지
↓
시작 옵션 결정(StartupOptions: --tray > 환경변수 > 기본값)
↓
MainWindow 생성
↓
트레이 아이콘 생성 — --tray / WPF_POPUP_TRAY_ENABLED=true / Demo 모드일 때만
↓
MainWindow.Show() — 일반 실행은 화면 밖·비활성·작업 표시줄 없음
↓
Loaded 이벤트 발생(자동 조회 시작)
↓
API 모드면 MainWindow.Hide() 후 가운데 위치로 복원
↓
최초 실행이면 HKCU 자동 시작 1회 등록(WindowsStartupService.ApplyFirstRunPolicy)
```

MainWindow를 잠깐 `Show()` 하는 이유는 화면을 보여주기 위해서가 아니라
`MainWindow.Loaded` 이벤트를 발생시켜 자동 팝업 조회를 시작하기 위해서다. 일반 실행에서는 화면 밖에서 띄웠다 숨겨 깜빡이지 않는다.

**개발 빌드의 기본 실행은 백그라운드 전용**이다(A-1 6번). 트레이 아이콘 없이 조회·결과 재전송·업무 팝업을 표시한다. **운영 빌드(2026-12-02부터)는 트레이를 항상 표시**하되 메뉴는 `버전정보` 한 개이며, 관리 화면은 백그라운드로 숨긴다.

```text
popupSample.exe 실행 중
MainWindow 숨김
트레이 아이콘 없음 (--tray일 때만 표시 — 상태·진단용, 메뉴: 관리 화면 열기·팝업 다시 조회·Windows 시작 시 자동 실행·종료)
```

| 설정 | 명령행 | 환경변수 | appsettings | 기본값 |
|---|---|---|---|---|
| 트레이 표시(개발) | `--tray`(아래 값의 false보다 우선) | `WPF_POPUP_TRAY_ENABLED` | `Startup.TrayEnabled` | false |
| 트레이 표시(운영) | 자동 활성 | 무시 | false여도 true | **true** |
| 로그인 자동 시작 | 없음 | `WPF_POPUP_AUTOSTART_ENABLED` | `Startup.AutostartEnabled` | true |

- 환경변수 열은 개발 빌드에서만 읽는다(운영 빌드는 명령행 > appsettings > 기본값, 설계 75).
- 환경변수 bool 값은 true/false·1/0·yes/no·on/off, 그 밖의 값이면 appsettings·기본값 순으로 쓴다.
- 자동 시작: 사용자 세션의 첫 일반 실행에서 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`의 `OksyPopupClient`에 `"<EXE 전체 경로>"`(따옴표, `--tray` 없음)를 등록하고 이력 `HKCU\Software\OksyPopupClient\AutostartInitialized=1`을 남긴다. 이후에는 다시 등록하지 않아 사용자가 지우거나 작업 관리자에서 끈 설정을 되돌리지 않는다. `WPF_POPUP_AUTOSTART_ENABLED=false`면 이 앱 값만 지운다. `%TEMP%`·빌드 출력(`in\` 아래)·SYSTEM 계정 실행은 등록하지 않는다(설치 위치에서 실행될 때 등록).
- 시작 직후 자동 조회가 실패해도(서버 연결 실패 등) 안내 창을 띄우지 않고 복구 간격으로 다시 조회한다. `--show-main` 실행과 수동 '팝업 다시 조회'는 오류를 안내하고, 426 업데이트 안내는 항상 띄운다.
- 일반 사용자용 종료 명령(`--exit`)은 두지 않는다(2026-11-03 결정). 종료는 `--tray` 트레이 메뉴·Windows 종료/로그오프·426 업데이트 안내.

실행 인자:

```text
--show-main
```

을 주면 개발/테스트용 관리 화면을 숨기지 않는다. `--tray`를 함께 주면 트레이 메뉴도 쓸 수 있다.

---

## 3. MainWindow에서 프로그램 구성

### 파일

```text
Popup/MainWindow.xaml
Popup/MainWindow.xaml.cs
```

`MainWindow`는 실제 팝업 그 자체가 아니라 **WPF 클라이언트 전체를 조립하는 관리 창**이다.

생성자:

```csharp
public MainWindow()
```

에서 다음 객체들을 만든다.

```text
PopupManager
PopupService
IAuthHeaderProvider
PopupApiService
PopupResultQueue
```

관계:

```text
MainWindow
 ├─ PopupManager
 ├─ PopupService
 ├─ PopupApiService
 │    └─ IAuthHeaderProvider
 └─ PopupResultQueue
      └─ PopupApiService
```

---

## 4. appsettings.json

### 파일

```text
Popup/appsettings.json
```

**[설계 75] 개발·운영 빌드 설정 분리** — 외부 설정 허용 여부는 컴파일 시 정한다(`Popup.csproj`의 `PopupAllowExternalConfig`, `Services/BuildProfile.cs`).

| 설정 경로 | 개발 빌드 | 운영 빌드 |
|---|---|---|
| EXE 옆 `appsettings.json` | 있으면 우선 적용 | 읽지 않음 |
| 앱 설정용 환경변수(`POPUP_DEV_USER_ID`·`WPF_POPUP_TRAY_ENABLED`·`WPF_POPUP_AUTOSTART_ENABLED`) | 기존 우선순위 유지 | 읽지 않음 |
| 내장 `appsettings.json` | 외부 파일이 없을 때 적용 | 항상 적용(배포 환경별 빌드 시 확정) |
| 탈출키 `Ctrl+Alt+Shift+Q`(앱 종료) | 등록(`Services/DevEscapeHotkey.cs`) | 없음 |

- Debug 구성은 기본 개발 빌드, Release 구성(게시)은 기본 운영 빌드다. Release 개발 EXE는 `-p:PopupAllowExternalConfig=true` 또는 `scripts/build-wpf-offline.ps1 -DevConfig`(출력 폴더 `win-x64-dev`·`win-x64-single-dev`)로만 만든다.
- 운영 설정 변경은 내장 `appsettings.json` 수정 후 재빌드·재배포로 반영한다. 내장 설정에 비밀번호·고정 토큰을 넣지 않는다.
- 실행 인자(`-Demo`·`-Api`·`--tray`)는 분리 대상이 아니며 운영 빌드에서도 그대로 동작한다.
- 탈출키(2026-11-23): 개발 빌드는 `Ctrl+Alt+Shift+Q`를 전역 단축키로 등록해 포커스와 무관하게 앱을 종료한다. Overlay·시청 기준·화면 출구 없는 팝업 때문에 테스트 중 빠져나갈 수 없을 때 쓴다. 트레이 `종료`와 같은 `App.ExitAgent` 경로라 닫기 제한을 풀고 닫힘 결과를 큐에 보관한다. 다른 프로그램이 같은 조합을 쓰면 등록하지 않는다(Debug 출력만).

개발 빌드는 EXE 옆에 `appsettings.json`이 있으면 그 파일을, 없으면 빌드 때 EXE에 넣은 파일(내장 리소스)을 읽는다. 단일 EXE도 같다.
파일 안의 `//` 주석과 끝 쉼표를 허용한다. 저장소 `Popup/appsettings.json`에는 모든 항목·실행 인자·환경변수 설명이 주석으로 들어 있다.
우선순위: 실행 인자 > 환경변수(개발 빌드만) > appsettings > 기본값.

대표 설정(주석 생략):

```json
{
  "PopupApi": {
    "DemoMode": false,
    "DemoSsoLoginTest": false,
    "BaseUrl": "http://localhost:8080/zero-rule-server",
    "AutoLoadOnStartup": true,
    "PollingIntervalSeconds": 1800,
    "SurveyDesignVersion": "V2",
    "Auth": {
      "Mode": "SsoPrototype",
      "StaticHeader": "",
      "SsoUrl": "http://localhost:8099/sso/encriptloginprocess.aspx",
      "LoginPath": "/p/api/wpf/auth/login",
      "PeriodicLoginMinutes": 60
    },
    "DevUserId": "E1001",
    "DemoApiTargets": {
      "Local": { "BaseUrl": "http://localhost:8080/zero-rule-server", "LoginPath": "/p/api/wpf/auth/login" },
      "Dev": { "BaseUrl": "", "LoginPath": "/p/api/auth/sso/login" }
    },
    "DemoMedia": {
      "ImageUrl": "",
      "VideoUrl": "http://localhost:8080/zero-rule-server/p/api/popups/video/demo-video.mp4"
    }
  },
  "Startup": {
    "TrayEnabled": false,
    "AutostartEnabled": true
  }
}
```

의미:

| 설정 | 역할 |
|---|---|
| `DemoMode` | Java 서버 없이 WPF 화면만 테스트 |
| `DemoType` | `DemoMode=true`일 때 Demo 종류. `InMemory`(기본, 내장 샘플)·`Api`(API Demo, 실행 인자 없이 설정만으로 진입). `DemoMode=false`에 `Api`·모르는 값이면 설정 오류. 실행 인자가 우선(설계 51-11) |
| `DemoSsoLoginTest` | `DemoMode`에서 Demo 화면에 SSO 테스트·로그인 테스트 버튼을 따로 표시(기본 false). `Auth.SsoUrl`·`BaseUrl`+`Auth.LoginPath` 사용. API Demo(`-Demo -Api`)에서는 표시하지 않음 |
| `BaseUrl` | Zero Spring 서버 주소(컨텍스트 경로까지, `/p` 제외). API 경로 `/p/api/...`를 뒤에 붙인다 |
| `QueryPath`·`ResultPath` | `BaseUrl` 뒤에 붙는 단건 조회·결과 저장 경로(기본 `/p/api/wpf/popups`·`/p/api/wpf/popups/results`, 빈 값이면 기본값). 폐쇄망처럼 경로가 다른 환경은 이 두 값만 바꾼다(코드 수정 불필요). 실제 호출과 Demo 화면(API Demo 로그 구분·단계 표시·장애 주입 헤더, 장애 샘플 창)이 함께 따른다 |
| `AutoLoadOnStartup` | 프로그램 시작 시 자동 팝업 조회 |
| `PollingIntervalSeconds` | 기본 팝업 재조회 간격 |
| `SurveyDesignVersion` | SURVEY·QUIZ(VIDEO+QUIZ 포함) 문항 디자인 버전. `V1` 무채색, `V2` 색 규칙(기본·최신). 없거나 모르는 값이면 최신. 다시 빌드하지 않고 바꾸려면 EXE 옆 `appsettings.json`에 지정 |
| `Auth.Mode` | None / Static / SsoPrototype |
| `Auth.SsoUrl` | SSO 사용자 정보 조회 주소 |
| `Auth.LoginPath` | 로그인 API. 로컬 프로토타입 `/p/api/wpf/auth/login`, 폐쇄망 `/p/api/auth/sso/login` |
| `Auth.PeriodicLoginMinutes` | 정기 로그인 API 호출 주기 |
| `DemoApiTargets.Local`·`Dev` | API Demo(`-Demo -Api`)의 `로컬 서버 사용` 체크박스가 채울 `BaseUrl`·`LoginPath`(체크 = Local, 해제 = Dev). 선택 항목이며 없으면 Local은 위 값, Dev는 주소 빈 값·`/p/api/auth/sso/login`. 일반 실행·인메모리 Demo에서는 쓰지 않음 |
| `DemoMedia.ImageUrl`·`VideoUrl` | 인메모리 Demo 샘플·JSON 검증기 미리보기의 IMAGE·VIDEO(동영상+퀴즈 포함)가 쓸 외부 미디어 URL. 값이 있으면 그대로 쓰고, 빈 값·생략이면 로컬 데모 미디어(EXE 옆 `Media` → 내장 리소스)를 쓴다. 둘 다 없으면 팝업은 뜨고 미디어 영역에 오류를 표시. 기본은 빈 값(개발 파일은 `VideoUrl`에 로컬 서버 영상 경로 `/p/api/popups/video/demo-video.mp4`). 일반 실행·API Demo에서는 쓰지 않음 |
| `Startup.TrayEnabled` | 트레이 아이콘 표시(기본 false). `--tray`·`WPF_POPUP_TRAY_ENABLED`가 우선. Demo 모드는 항상 표시 |
| `Startup.AutostartEnabled` | 로그인 자동 시작(기본 true, 최초 실행 1회 등록·사용자 해제 존중, false면 이 앱 값 삭제). `WPF_POPUP_AUTOSTART_ENABLED`가 우선 |
| `Logging.CrashLogEnabled` | 오류 로그 `%LOCALAPPDATA%\Popup\logs\crash-yyyyMMdd.log` 기록(기본 true). false여도 예외 처리·자동 재시작·`restart-history.txt`는 그대로. 설정을 읽기 전 시작 직후 예외는 기록될 수 있음 |
| `Logging.DisplayDiagnosticsEnabled` | 화면 변경 진단 로그 `display-yyyyMMdd.log` 기록(기본 true, 설계 76). 팝업 표시 중 해상도·모니터 변경·잠금 해제·연결 전환 때 모니터·팝업·Overlay 좌표·`userPlacement`를 남김. false여도 재배치는 그대로 |
| `DevUserId` | 개발용 `X-Dev-User-Id` 헤더 값. 서버가 프로토타입 토큰 모드(`custom.wpf-auth-prototype.enabled=true`)이면 **무시**되고 Bearer 토큰만 통한다. 유지/제거는 별도 결정(설계 10 §14) |

현재 로컬 테스트의 SSO URL:

```text
http://localhost:8099/sso/encriptloginprocess.aspx
```

는 실제 사내 SSO가 아니라 `popup-frameWork/MockSso` 테스트 서버다.

폐쇄망 실연동에서는 이 값을 실제 SSO 주소로 바꾼다.

---

## 4-1. API 주소·경로 설정 (로컬 / 폐쇄망)

로컬과 폐쇄망은 서버 주소와 API 경로가 다르다. 코드는 고치지 않고 `Popup/appsettings.json`의 아래 다섯 값만 바꾼다.

| appsettings 항목 | 뜻 | 로컬 기본값 |
|---|---|---|
| `PopupApi.BaseUrl` | 서버 주소(컨텍스트 경로까지, `/p` 제외) | `http://localhost:8080/zero-rule-server` |
| `PopupApi.QueryPath` | 단건 조회 경로(BaseUrl 뒤에 붙음) | `/p/api/wpf/popups` |
| `PopupApi.ResultPath` | 결과 저장 경로 | `/p/api/wpf/popups/results` |
| `PopupApi.Auth.LoginPath` | 로그인 경로 | `/p/api/wpf/auth/login` (폐쇄망 `/p/api/auth/sso/login`) |
| `PopupApi.Auth.SsoUrl` | SSO 주소(SsoPrototype 인증) | `http://localhost:8099/sso/encriptloginprocess.aspx` |

- 실제 조회·저장 호출과 Demo 화면(API Demo 로그 구분·단계 표시·장애 주입, Error Sample 표시)이 모두 `QueryPath`·`ResultPath`를 따른다(`PopupApiService.QueryPath`·`ResultPath`).
- 빈 값이면 기본 경로. 앞의 `/`는 없으면 붙이고 끝의 `/`는 뗀다.
- **Release(폐쇄망 반입 EXE)는 빌드 때 넣은 appsettings만 읽는다(설계 75).** 값을 바꾼 뒤 반드시 다시 빌드한다. Debug 실행은 EXE 옆 appsettings.json이 있으면 그 파일이 우선.

### 설정 스크립트 `scripts/set-wpf-api-target.ps1`

appsettings.json의 주석·배치는 그대로 두고 위 다섯 줄의 값만 바꾼다. 환경별 값은 `scripts/wpf-api-targets.json`에 한 번 적어 두고 이름으로 고른다.

**실행 위치: 저장소 루트**(`WPF_WindowsPopupWithC_proto`, `scripts`·`popup-frameWork` 폴더가 있는 곳. 예: `D:\work\PopupProject2026\WPF_WindowsPopupWithC_proto`). Windows PowerShell 5.1에서 검증했다(PowerShell 7은 미확인).

| 파일 | 위치(저장소 루트 기준) |
|---|---|
| 스크립트 | `scripts\set-wpf-api-target.ps1` |
| 환경별 값(프리셋) | `scripts\wpf-api-targets.json` |
| 바뀌는 설정 파일 | `popup-frameWork\Popup\appsettings.json` |

- 스크립트는 자기 위치(`$PSScriptRoot`) 기준으로 위 두 파일을 찾으므로, 다른 폴더에서 `D:\...\WPF_WindowsPopupWithC_proto\scripts\set-wpf-api-target.ps1`처럼 전체 경로로 실행해도 같은 파일을 바꾼다. 다른 appsettings를 바꾸려면 `-SettingsPath`, 다른 프리셋은 `-PresetPath`.
- 아래 예시의 `.\scripts\...`·`dotnet run --project scripts/ApiDemoTests`는 저장소 루트에서 실행하는 기준이다.

```powershell
cd D:\work\PopupProject2026\WPF_WindowsPopupWithC_proto   # 저장소 루트
Set-ExecutionPolicy -Scope Process Bypass

.\scripts\set-wpf-api-target.ps1 -Show            # 현재 값 보기
.\scripts\set-wpf-api-target.ps1 -Target Closed   # 폐쇄망 값으로 바꾸기(wpf-api-targets.json의 Closed)
.\scripts\set-wpf-api-target.ps1 -Target Local    # 로컬 값으로 되돌리기
.\scripts\set-wpf-api-target.ps1 -Target Closed -WhatIf   # 바뀔 값만 출력(파일 미변경)

# 프리셋 없이 값 직접 지정(지정한 값이 프리셋보다 우선)
.\scripts\set-wpf-api-target.ps1 -BaseUrl http://10.1.2.3:8080/zero -QueryPath /p/api/xxx/popups -ResultPath /p/api/xxx/results

.\scripts\build-wpf-offline.ps1 -SingleFile        # 바꾼 값으로 다시 빌드
```

- 처음 한 번: `scripts/wpf-api-targets.json`의 `Closed`에 폐쇄망 `BaseUrl`·`QueryPath`·`ResultPath`(필요하면 `SsoUrl`)를 채운다. 비어 있으면 `-Target Closed`는 바꾸지 않고 오류로 멈춘다(로컬 주소가 남은 채 빌드되는 것 방지). `LoginPath`·`SsoUrl`이 비어 있으면 현재 값을 유지하고 그렇다고 출력한다.
- `BaseUrl`은 `http://`·`https://`로 시작해야 하고 끝의 `/`는 뗀다. 경로 값은 앞 `/`를 붙이고 끝 `/`를 뗀다.
- 파일은 UTF-8(BOM 없음)·원래 줄바꿈으로 저장한다. Git으로 바뀐 줄을 확인할 수 있다.
- 경로를 바꾼 채 자동 검사: `$env:WPF_TEST_QUERY_PATH='...'; $env:WPF_TEST_RESULT_PATH='...'; dotnet run --project scripts/ApiDemoTests`(모의 서버도 같은 경로로 받음).
- 참고 서버(`wpf-api-reference`)를 같은 경로로 띄우기: `.\scripts\run-wpf-api-reference.ps1`(appsettings의 조회·저장·로그인 경로를 실행 인자로 넘김, Java 재빌드 불필요). 단계별 설명은 `wpf-api-reference/README.md`의 'WPF appsettings 경로로 실행하기'.

---

## 5. 인증 방식 선택

### 파일

```text
Popup/MainWindow.xaml.cs
```

`Auth.Mode`에 따라 인증 객체를 선택한다.

```text
None
  → NoAuthHeaderProvider

Static
  → StaticAuthHeaderProvider

SsoPrototype
  → SsoAuthHeaderProvider
```

현재 기본 테스트 흐름은:

```text
SsoPrototype
```

이다.

---

## 6. SSO 사용자 정보 조회

### 파일

```text
Popup/Services/Auth/SsoClient.cs
```

역할:

```text
Windows 로그인 사용자
↓
SSO 서버
↓
XML
↓
MAIN_USER_ID
MAIN_USER_CLASSI_CODE
```

Windows 통합 인증은:

```csharp
HttpClientHandler handler = new()
{
    UseDefaultCredentials = true
};
```

로 처리한다.

명령행 테스트의:

```text
curl.exe --negotiate -u : SSO_URL
```

과 같은 목적이다.

SSO 응답에서 찾는 XML 태그:

```text
MAIN_USER_ID
MAIN_USER_CLASSI_CODE
```

결과:

```csharp
SsoUserInfo
{
    LogonId,
    ClassCode
}
```

> 실제 사내 SSO의 `ks_c_5601-1987`/CP949 응답 처리는 폐쇄망 실연동에서 확인 후 보강한다.

---

## 7. Zero 로그인 API 호출

### 파일

```text
Popup/Services/Auth/WpfLoginClient.cs
```

SSO에서 얻은 정보를 Zero 서버로 전달한다.

```text
SsoUserInfo
↓
WpfLoginClient
↓
POST /p/api/wpf/auth/login
```

요청:

```json
{
  "lgonId": "E1001",
  "classCode": "A1",
  "linkYn": "N"
}
```

응답: 토큰은 응답 헤더 `x-custom-authorization`(폐쇄망 `/p/api/auth/sso/login`)을 먼저 읽고, 없으면 본문 `accessToken`(로컬 프로토타입)을 쓴다. 본문 형식은 다음과 같다.

```json
{
  "accessToken": "...",
  "tokenType": "Bearer",
  "expiresAt": "..."
}
```

토큰 값은 로그에 출력하지 않는다.

---

## 8. 토큰 메모리 관리

### 파일

```text
Popup/Services/Auth/SsoAuthHeaderProvider.cs
```

이 클래스가 WPF 인증 상태를 관리한다.

대표 메모리 상태:

```text
_accessToken
_expiresAt
_lastUser
```

토큰은 파일이나 Registry에 저장하지 않는다.

`PopupApiService`가 API를 호출하기 전에:

```csharp
GetAuthorizationHeaderAsync()
```

를 호출하면:

```text
Bearer {token}
```

형태의 헤더를 돌려준다.

서버가 401을 반환하면:

```csharp
OnUnauthorizedAsync(...)
```

가 호출되고 토큰 갱신 기회를 가진다.

## 현재 코드와 확정 정책

설계상 확정한 목표는:

```text
프로세스 시작
→ SSO GET 1회
→ logonId/classCode 메모리 보관

이후 401 또는 1시간 주기
→ 저장된 사용자 정보로 로그인 API만 재호출
→ SSO GET 재호출 없음
```

이다.

구현 상태(2026-09-21, 커밋 `4fe59aa`): `SsoAuthHeaderProvider.LoginAsync()`가 `_lastUser`가 없을 때만 `SsoClient.GetUserAsync()`를
호출하고, 401 재로그인·정기 갱신은 `WpfLoginClient.LoginAsync(_lastUser)`만 호출한다. 임시 SSO(`MockSso`) + 토큰 TTL 20초로
만료 2회를 겪는 동안 SSO GET이 프로세스 전체에서 1회만 발생하는 것을 확인했다.

관리 화면의 **SSO 로그인 테스트** 버튼은 실제 SSO 연결 확인용이므로 강제 SSO GET을 수행해도 된다.

---

## 9. 서버 API 호출

### 파일

```text
Popup/Services/PopupApiService.cs
```

신규 WPF의 핵심 API는 두 개다([설계 35] 단건 조회·결과 1건 전송).

```text
POST /p/api/wpf/popups           (본문 {}, 응답 pollingIntervalSeconds + popup 1건 또는 null)
POST /p/api/wpf/popups/results   (결과 1건, 응답 resultId·status·nextStatus)
```

### 팝업 조회

```csharp
GetNextPopupAsync()
```

호출 흐름:

```text
PopupApiService
↓
IAuthHeaderProvider.GetAuthorizationHeaderAsync()
↓
Authorization: Bearer ...
↓
POST /p/api/wpf/popups
```

### 결과 전송

```csharp
PostResultAsync(WpfResultItemDto item)
```

호출 흐름:

```text
WpfResultItemDto (resultId·deliveryId·popupId·resultType …)
↓
Authorization: Bearer ...
↓
POST /p/api/wpf/popups/results
```

---

## 10. 401 발생 시 원 요청 재전송

### 파일

```text
Popup/Services/PopupApiService.cs
```

공통 전송 메서드:

```csharp
SendWithAuthAsync(...)
```

흐름:

```text
API 요청
↓
401 Unauthorized
↓
OnUnauthorizedAsync()
↓
새 Authorization 헤더 획득
↓
동일 method / URL / body
↓
1회 재전송
```

결과 POST의 경우 기존 `WpfResultItemDto` 객체를 그대로 다시 직렬화하므로
`resultId`·`deliveryId`는 바뀌지 않는다.

---

## 11. 자동 팝업 조회

### 파일

```text
Popup/MainWindow.xaml.cs
```

`MainWindow.Loaded`에서:

```csharp
LoadAndShowAvailablePopupsAsync(...)
```

를 호출한다.

순서:

```text
1. PopupResultQueue.FlushAsync()   — 미전송 결과를 순서대로 1건씩 전송. 미종결 결과가 남으면 조회하지 않고 복구 간격 뒤 재시도
2. POST /p/api/wpf/popups          — popup 1건 또는 null
3. pollingIntervalSeconds 적용      — 가장 최근 값
4. popup=null이면 조회 간격 대기
5. PopupService.CreatePopupOptions()
6. PopupManager.Show()             — 1건 표시
7. 창 닫힘 → OnPopupFinished()     — 결과 전송 후 nextStatus로 다음 단계 결정
```

[설계 35] 팝업이 표시 중이면 주기·수동 조회를 하지 않는다. 창이 닫혀 결과가 저장되면 `nextStatus`=AVAILABLE이면 즉시 다음 조회, EMPTY면 가장 최근 조회 간격만큼 기다린다. `nextStatus`가 없으면(후보 확인 실패 등) 즉시 조회하며 `popup=null`은 정상 처리한다. REJECTED 결과는 종결이므로 다음 조회를 막지 않는다. [설계 39] 닫힘 직후와 복구 타이머 경로가 같은 메서드(`LoadAndShowAvailablePopupsAsync`)에서 결과를 보내고 nextStatus를 판단하며, 결과 큐 파일을 읽을 수 없으면 조회를 보류한다. 이전의 실행 중 표시 ID 기억(`_shownPopupIds`)은 서버가 완료·재노출 유예로 판단하므로 삭제했다. 미전송 결과를 먼저 보내고 다음 조회를 미루는 동작은 주간회의 결정 전 임시 기준이다.

---

## 12. 서버 DTO → WPF 화면 설정 변환

### 파일

```text
Popup/Services/PopupService.cs
```

이 클래스는 복잡한 판단을 하지 않는다.

```text
PopupResponseDto
↓
PopupFactory.Create()
↓
PopupOptions
```

서버가 최종 표시 대상을 결정하므로 클라이언트에서 기간/대상/완료 여부를 다시 판단하지 않는다.

---

## 13. 팝업 종류별 View 생성

### 파일

```text
Popup/Factories/PopupFactory.cs
```

`popupType`에 따라 실제 Content View를 만든다.

```text
TEXT
  → TextPopupView

IMAGE
  → ImagePopupView (ADAPTIVE / FIT_TO_IMAGE. ORIGINAL·ImageFillPopupView는 2026-11-22 삭제)

VIDEO
  → VideoPopupView

SURVEY
  → SurveyPopupView

QUIZ
  → SurveyPopupView (Quiz Mode)
```

그리고 공통 창 옵션을 `PopupOptions`에 넣는다.

대표 값:

```text
PopupId
DeliveryId
Title
ShowHeader
ShowFooterButton
ShowFooter
FooterAction / FooterLinkUrl
ShowDoNotShowAgain
UseBackgroundOverlay / BackgroundOverlayOpacity
Position
HeaderFontSize / BodyFontSize / FooterFontSize
SizeMode
Width / Height
WidthRatio / HeightRatio
```

---

## 14. 실제 팝업 표시

### 파일

```text
Popup/Managers/PopupManager.cs
```

역할:

```text
PopupOptions 1건
↓
배경 Overlay 설정
↓
PopupWindow 생성
↓
화면 표시
↓
Closed → Overlay 닫기 → 결과 처리 훅(FlushResultsInBackground)
```

[설계 35·50-B] 서버 조회 응답이 1건이고 MainWindow·DemoWindow 모두 표시 중에는 다음 팝업을 요청하지 않으므로 `PopupManager.Show()`는 1건만 받는다(표시 중 다시 부르면 예외). DisplayOrder 정렬·그룹 큐·동시 표시(SIMULTANEOUS) 경로는 삭제했다. 계약 필드 `displayMode`는 DTO에 남지만 WPF는 읽지 않으며 모르는 값이 와도 팝업 생성을 실패시키지 않는다. 표시 순서는 서버가 `DISPLAY_ORDER`로 정렬해 정하며 조회 응답에는 `displayOrder`가 없다(Demo는 DemoPopupGateway가 후보 정렬에 사용).

Overlay도 이 클래스에서 관리한다.

---

## 15. 공통 팝업 창

### 파일

```text
Popup/Views/Windows/PopupWindow.xaml
Popup/Views/Windows/PopupWindow.xaml.cs
```

`PopupWindow`는 TEXT/IMAGE/VIDEO/SURVEY별 내용 자체보다 **공통 외곽 창**을 담당한다.

`PopupOptions`를 받아:

```text
제목
Header
닫기 버튼
Footer
다시 보지 않기
창 크기
전체화면
본문 Content
```

를 적용한다.

본문에는 `PopupFactory`가 만든 View가 들어간다.

---

## 16. 사용자 행동을 결과 하나로 수집

### 파일

```text
Popup/Services/PopupResultBuilder.cs
Popup/Managers/PopupManager.cs
```

팝업 창 하나가 만들어질 때 `PopupResultBuilder`도 하나 생성된다.

이때:

```text
ResultId = GUID
```

가 만들어진다.

결과 종류:

```text
CLOSED
HIDDEN
SUBMITTED
VIDEO_WATCHED
```

### 일반 닫기

```text
창 닫기
→ CLOSED
```

### 다시 보지 않기

```text
체크 후 닫기
→ HIDDEN
```

### 설문/퀴즈

```text
제출
→ 필수 응답 검증 (WPF 즉시)
→ QUIZ 채점: QuizGrader (WPF 즉시, 정답 키·배점·통과 점수는 서버 조회 응답 popup에 포함)
→ passed = score >= passingScore (유형과 무관한 실제 채점 합불)
→ 통과 또는 참여형: SUBMITTED (score/passed 포함, 참여형 미달은 passed=false) → 유형별 안내(커트라인형·만점형·참여형, QuizResultNotice) → 확인 → 닫기
→ 합격 필요 퀴즈 미통과: 유형별 안내만 하고 창 유지 → "다시 풀기" → 다시 "제출" (통과할 때까지 SUBMITTED 결과 없음)
   유형: 조회 requiresPassing=false 참여형, true면 passingScore 만점 이상 = 만점형·그 밖 = 커트라인형 (PU001 §7)
         requiresPassing 없음(구 서버): passingScore 0 이하 = 참여형, 만점 이상 = 만점형, 그 밖 = 커트라인형 (PU001 Q3)
```

[설계 12] 예전에는 서버 채점 응답을 기다렸지만, 이제 설문/퀴즈도 다른 결과와 똑같이
"로컬 큐 저장 → 결과 안내(QUIZ 유형별, SURVEY '설문조사가 완료되었습니다.') → 창 닫기 → 백그라운드 전송" 순서다. 서버는 결과 저장만 한다.

### 영상

예전처럼 주기적으로 진행률을 보내지 않는다.

```text
창 닫기 직전
→ GetFinalProgress()
→ VIDEO_WATCHED
```

한 번만 만든다.

---

## 17. 결과 유실 방지 큐

### 파일

```text
Popup/Services/PopupResultQueue.cs
```

이 클래스는 로그가 아니라 **업무 결과 재전송 큐**다.

흐름 ([설계 12] 사용자 화면과 서버 전송 분리):

```text
결과 생성
↓
Enqueue()  → 메모리 결과 큐에 적재 (동기. 일반 결과도 창이 닫히기 전 Closing에서 적재. 프로세스가 끝나면 미전송분은 사라짐)
↓
창 닫기 (서버 응답을 기다리지 않음)
↓
FlushAsync() → POST /p/api/wpf/popups/results (적재 순서대로 1건씩)
↓
status가 ACCEPTED / DUPLICATE / REJECTED(종결)
↓
큐에서 제거 (RETRYABLE_ERROR·INTERNAL_ERROR·응답 누락은 보관 후 같은 resultId로 재전송하고, 그동안 다음 조회를 미룸)
```

[메모리 전용 — 2026-10-28 결정] VMware 환경의 로컬 드라이브 쓰기 제약 때문에 결과 큐는 파일을 쓰지 않고 메모리에만 둔다.
정상 종료·강제 종료·장애·재시작 때 서버가 종결하지 않은 결과는 사라진다(수용한 유실). 예전 버전이 남긴 `%LOCALAPPDATA%\Popup\pending-results.json`은 읽거나 지우지 않는다.
INTERNAL_ERROR 항목은 3회까지만 재시도하며, 상한에 이르면 큐에서 지우고(로그) 다음 결과 전송과 조회를 막지 않는다(45-3 확정 — 저장되지 않을 결과를 들고 있지 않음).
HTTP 2xx인데 응답 내용이 잘못된 결과(빈 본문·JSON 오류·응답 resultId 불일치·status 누락/모르는 값)도 3회까지만 같은 resultId로 재전송하고, 3회째에 큐에서 지운 뒤 다음 결과 전송과 조회를 막지 않는다(TODO45, 2026-11-11 — 복구 무한 루프 방지). 응답 없음·5xx·401·RETRYABLE_ERROR는 상한 없이 복구 주기로 재전송한다. 상한에 걸린 결과가 서버에 저장되지 않았다면 그 전달 건은 열린 상태라 다음 조회에서 같은 팝업이 다시 내려올 수 있다.
[장애 결과 — TODO45, 2026-11-11] HTTP 200 조회 응답을 처리하지 못하면(빈 본문·JSON 구문/형식 오류·받은 팝업의 표시 변환·표시 실패) `PopupErrorResult.Create()`로 장애 결과(`resultCode=400`, `resultDesc` UTF-8 1,000 Byte 이하·문자 중간 자르지 않음, 확보한 `deliveryId`·`popupId`만, `resultType` 없음)를 만들어 큐에 넣고 바로 보낸다. 응답 본문 오류는 `PopupApiService`가 `WpfResponseFormatException`(위치 Path·Line·BytePosition, 읽을 수 있으면 `popup.deliveryId`·`popupId`)으로 올린다. deliveryId를 보낸 장애 결과가 저장되면 서버가 그 전달 건을 오류로 닫아 저장 응답 `nextStatus`를 따르고, deliveryId 없이 저장됐거나 저장되지 못하고 종결되면 같은 깨진 응답을 바로 다시 받지 않도록 조회 간격을 기다린다(`ResultFlushOutcome.HoldNextQuery`). 서버는 `db/oracle/24_wpf_error_result_oracle.sql` 적용이 선행돼야 한다(계약서 §10.10).
HTTP 400(요청 JSON 문법·역직렬화 오류)인 결과는 다시 보내도 같으므로 종결로 보고 큐에서 지운 뒤(로그만 남김) 뒤의 결과 전송과 조회를 막지 않는다(TODO45 45-3, 2026-11-11 확정). [설계 35] 배열·일괄 재전송은 없으며 결과 1건씩 순서대로 보낸다(임시 기준).
전송 중 같은 resultId가 다시 들어오면 과거 응답으로 새 항목을 지우지 않는다(보낸 그 항목만 제거). 앱 종료 중 결과(RetainForExit)도 같은 메모리 목록에 들어가지만, 종료 경로가 이미 전송을 멈췄고(StopTransmission) 종료 직전 전송도 하지 않으므로 서버에 보내지 못한 채 프로세스 종료와 함께 사라질 수 있다.

서버가 426(클라이언트 버전 미지원, [설계 13])을 주면 전송을 멈추고 항목을 이번 실행 동안 보관한다. 업데이트로 다시 시작하면 남지 않는다.

전송 실패:

```text
네트워크 오류
또는
서버 오류
↓
메모리 큐에 보관
↓
같은 실행의 다음 FlushAsync()에서 같은 resultId로 재전송
```

결과 큐는 파일·폴더를 만들지 않는다(토큰·사번도 디스크에 남지 않음).

---

## 18. 주기 조회

### 파일

```text
Popup/MainWindow.xaml.cs
```

`DispatcherTimer`를 사용한다.

기본값은 appsettings의:

```text
PollingIntervalSeconds
```

지만 서버의 조회 응답에:

```text
pollingIntervalSeconds
```

가 양수이면 서버 값이 우선한다(매 응답의 가장 최근 값). 서버 설정과 WPF 로컬 fallback은 모두 1800~3600초(30~60분)로 제한한다. [설계 35] 대기는 기동 시점 기준 경계가 아니라 빈 조회(`popup=null`)·EMPTY 응답 시점부터 그 간격만큼 센다. 팝업 표시 중에는 타이머를 걸지 않는다. 기본 `AutoLoadOnStartup=true`로 로그인 직후 최초 조회한다.

흐름:

```text
Timer Tick
↓
조회 진행 중이거나 팝업 표시 중인가?
 ├─ Yes → 조회 생략
 └─ No → Flush pending results (미종결 결과가 남으면 조회 보류·복구 간격 뒤 재시도)
            ↓
          POST /p/api/wpf/popups
            ↓
          popup 있음 → 1건 표시 / null → 조회 간격 대기
```

---

조회 실패가 DNS/연결 오류·Timeout·500/502/503/504이면 같은 타이머로 10초 간격 3회씩 3사이클(총 9회) 복구한다. 사이클 사이에는 30분 휴식 후 첫 10초를 기다린다. 이후 계속 실패하면 60분 간격으로 확인한다. 성공하면 복구 횟수를 초기화하고 응답의 최신 주기를 적용한다. 미전송 결과 때문에 조회를 보류한 경우(결과 전송 401·5xx·연결 실패 포함)도 같은 복구 간격으로 재시도한다. 1회 재인증 후에도 실패한 401(SSO·로그인 실패로 토큰을 얻지 못한 경우 포함)도 같은 복구 사이클로 다시 조회한다(TODO45, 2026-11-11). 미전송 결과 재전송이 저장에 성공하면 `nextStatus`와 관계없이 복구 횟수를 초기화하고, 이어진 조회가 실패하면 1회(10초)부터 다시 센다. 400/403은 복구 대상에서 제외하고 426은 업데이트 안내 후 종료한다.

`PopupWindow`의 공통 `PopupBodyContent` Grid가 모든 WPF 콘텐츠를 테두리 안쪽 둥근 영역으로 자른다. IMAGE도 같은 Clip을 사용한다. 실제 DPI 및 WebView2 네이티브 영상 경계는 Windows 검증이 필요하다.

WPF 화면 동작 및 복구/HTTP/인증/큐 검증 프로젝트는 2026-10-03부터 로컬 전용으로 관리하며 Git·소스 반입 대상에서 제외한다. 저장소의 일반 빌드에는 필요하지 않다. 실행한 검증 결과는 `version-history/CHANGELOG.md`와 설계 19에 기록한다.

문항 디자인은 버전별 완결 사본(`Views/Contents/SurveyDesigns/SurveyStyles.V1.xaml`·`V2.xaml`)으로 관리하고 `SurveyDesignVersion`으로 고른다(`SurveyDesign.cs`). 지난 버전 파일은 고치지 않고 새 버전을 추가하며, 관리자 웹 미리보기는 `SurveyPreview.tsx`의 `SURVEY_DESIGN_VERSION`을 같은 값으로 맞춘다. 아래는 V2 기준이며 V1은 흰 콘텐츠·#F8F8F8 문항 카드·#ECECEC 선택 배경·#AFAFAF 선택 테두리·SemiBold 선택·체크 없는 가로형 Chip이다. V2에는 TODO56 화면 정리가 들어 있다: 흰 본문, 문항 카드 없이 간격과 문항 사이 얇은 구분선, 선택지 라운드 6, 제목 끝의 작은 선택 방식 안내.
선택 UX: 라디오·체크박스 표시기 없음, 선택 전에는 체크 없음(자리만 예약), 선택 = 2px 링(크기 불변) + 세로형만 오른쪽 #171717 체크(가로형 Chip은 좌우 여백을 같게 두고 링만), 선택해도 굵기·글자색 불변, 키보드 포커스는 링 바깥 점선, 문항 제목 끝에 작은 "하나 선택"/"여러 개 선택 가능" 안내(QUIZ 복수 선택은 정답 수만큼만 선택 가능하며 "최대 N개 선택" 안내, TODO52-5). SURVEY·QUIZ(VIDEO+QUIZ 포함)는 흰 본문에 문항 카드 없이 문항 아래 얇은 구분선(#E5E5E5, 마지막 문항 제외)을 두고 세로 선택 Row와 가로 Choice Chip을 배치한다. 기본 글자색은 #222222다. RadioButton·CheckBox 기능은 유지하고 선택지는 흰 배경·연한 회색 테두리(#E5E5E5)·라운드 6으로 표시하고, 선택하면 흰 배경 그대로 팝업 공통 강조색 #171717 링(세로형은 오른쪽 체크 추가)으로 강조한다(글자 굵기·색 불변). 배경 없는 01 번호·제목 25·줄바꿈·포커스 outline을 적용하며 세로형 MinHeight는 48이다. 선택 상태는 별도 링 층으로 그려 선택 시 크기·줄바꿈 높이가 변하지 않는다. 주관식은 radius 10·placeholder·약한 테두리·focus 강조를 사용하고 96~180 높이에서 입력을 스크롤한다. 필수 응답 상태와 #4A4A4F Submit은 하단에 고정하고 VIDEO+QUIZ의 내부 제출 영역도 공통 푸터를 끈 상태에서 고정한다. 스크롤바 폭은 8이며 본문과 10 간격을 둔다. 상세 구현·검증 범위는 `docs/design/20_SURVEY_QUIZ_UI_개선_TODO.md`에 기록한다. Demo SURVEY 6문항·QUIZ/VIDEO+QUIZ 5문항과 정답·배점은 설계 20 §6, 웹 미리보기 정합성은 설계 22를 참조한다.

## 19. 프로그램 종료

`--tray` 실행의 트레이 메뉴 **종료**, 426 업데이트 안내 닫기, Windows 종료·로그오프에서 실제로 끝난다(기본 실행은 트레이가 없다).

`MainWindow.OnClosed()`에서:

```text
polling/복구 timer 정지
HTTP/인증 요청 취소 및 결과 전송 중단(미전송 결과는 메모리와 함께 사라짐)
SSO periodic login 정지
메모리 token 제거
```

그 후 `App.OnExit()`에서 Mutex를 해제한다.

---

## 20. 처음 소스를 볼 때 추천 순서

### 1단계 — 프로그램 시작만 보기

```text
App.xaml.cs
→ MainWindow.xaml.cs
```

### 2단계 — 인증만 보기

```text
SsoClient.cs
→ WpfLoginClient.cs
→ SsoAuthHeaderProvider.cs
→ IAuthHeaderProvider.cs
```

### 3단계 — 팝업 조회만 보기

```text
MainWindow.LoadAndShowAvailablePopupsAsync()
→ PopupApiService.GetNextPopupAsync()
→ PopupService.CreatePopupOptions()
→ PopupFactory.Create()
```

### 4단계 — 화면 표시만 보기

```text
PopupManager.Show()
→ PopupWindow
→ Text/Image/Video/Survey View
```

### 5단계 — 결과 전송만 보기

```text
PopupManager.AttachResultCollection()
→ PopupResultBuilder
→ PopupResultQueue
→ PopupApiService.PostResultAsync()
```

이 다섯 흐름을 따로 보면 전체 코드가 훨씬 읽기 쉽다.

---

## 21. 한 줄 역할표

| 파일 | 역할 |
|---|---|
| `App.xaml.cs` | 프로그램 시작/종료, (선택)트레이, 단일 실행, 최초 실행 자동 시작 등록 호출 |
| `Services/StartupOptions.cs` | `--tray`·`WPF_POPUP_TRAY_ENABLED`·`WPF_POPUP_AUTOSTART_ENABLED` 해석 |
| `Services/WindowsStartupService.cs` | HKCU Run 자동 시작 등록·최초 1회 정책 |
| `MainWindow.xaml.cs` | 전체 객체 조립, 자동 조회, polling |
| `SsoClient.cs` | Windows 통합 인증으로 SSO XML 조회 |
| `WpfLoginClient.cs` | SSO 사용자 정보로 Zero 로그인 API 호출 |
| `SsoAuthHeaderProvider.cs` | Bearer Token 메모리 관리, 401 재인증 |
| `PopupApiService.cs` | WPF HTTP API 호출 |
| `PopupService.cs` | 서버 DTO를 화면 옵션으로 변환하는 입구 |
| `PopupFactory.cs` | TEXT/IMAGE/VIDEO/SURVEY/QUIZ View 생성 |
| `PopupManager.cs` | 팝업 순서/동시성/Overlay/창 생명주기 관리 |
| `PopupWindow.xaml.cs` | 공통 팝업 창 UI 적용 |
| `PopupResultBuilder.cs` | 팝업 하나의 최종 결과 DTO 생성 |
| `PopupResultQueue.cs` | 결과 파일 보관 및 재전송 |

---

## WPF Demo Mode

`Popup/appsettings.json`에서 `PopupApi.DemoMode`를 `true`로 설정하면
Java API와 DB 없이 WPF 화면만 시연할 수 있다.

```json
{
  "PopupApi": {
    "DemoMode": true
  }
}
```

Demo Mode에서는 프로그램 시작 시 Demo 관리 화면이 표시된다(실행 인자 `--demo`·`-Demo`로도 켤 수 있다. 실제 API를 수동 호출하는 `-Demo -Api`는 아래 "API Demo" 참고). 상단 모드 배지 옆 `API 모드로 전환`/`로컬 샘플로 전환` 버튼은 확인 후 반대 모드 인자로 EXE를 다시 실행한다(로그·입력값·메모리 결과 큐 초기화, 그 밖의 실행 인자는 유지).
`시연할 샘플` 목록에서 텍스트·이미지·동영상·설문·퀴즈·동영상 + 퀴즈·푸터 바로가기 7종 중 하나를 골라
`선택한 샘플 실행`으로 열거나, `전체 실행`으로 모두 확인할 수 있다. 세부 버튼은 아래 "Demo 관리 화면"을 참고한다.

실제 API 연동 모드로 돌아가려면 `DemoMode`를 `false`로 변경한다.

### Demo SSO·로그인 테스트

`PopupApi.DemoSsoLoginTest`를 `true`로 두면 Demo 화면 왼쪽 아래에 `SSO · 로그인 테스트` 영역이 나타난다.
팝업 조회·결과 전송은 Demo 그대로 서버 없이 동작하고, 이 영역의 버튼만 실제로 통신한다.

- `SSO 테스트`: `Auth.SsoUrl`을 Windows 통합 인증으로 GET 해 `MAIN_USER_ID`·`MAIN_USER_CLASSI_CODE`를 읽고 입력칸에 채운다.
- `로그인 테스트`: 입력칸의 사번·사용자 구분 코드로 `BaseUrl`+`Auth.LoginPath`(`POST /p/api/wpf/auth/login`)를 호출한다. SSO 없이 값을 직접 입력해 단독으로 호출할 수 있다.
- 결과칸에 호출 주소·값·소요 시간 또는 실패 예외를 표시한다. 발급 토큰은 길이만 표시하고 보관하지 않는다.

### API Demo (`-Demo -Api` 또는 `DemoType=Api`, 설계 51)

개발계/검증계 실제 API를 Demo 화면에서 **수동으로** 호출해 요청·응답과 실제 팝업·결과 전송을 확인한다.
실제 전달 건·결과 데이터가 서버에 생성되므로 개발계/검증계에서만 쓴다.

```text
popupSample.exe -Demo -Api
```

- 실행 인자: 단일·이중 하이픈과 대소문자를 구분하지 않는다(`-demo -api`, `--Demo --Api` 동일, 순서 무관).
  `-Demo`(또는 `--demo`) 단독은 기존 인메모리 Demo, `-Api` 단독은 효과 없음(일반 실행). appsettings `DemoMode=true`에 `-Api`만 붙여도 API Demo가 된다.
- 상세 보기: HTTP 로그 줄을 고르면 `HTTP 포함` 체크(기본 켜짐)로 요청줄·헤더·본문 원문, 해제하면 본문 JSON(들여쓰기)만 보여 준다.
- 설정만으로 실행(51-11): appsettings `PopupApi.DemoMode=true` + `PopupApi.DemoType="Api"`이면 인자 없이 API Demo. 실행 인자가 우선한다(`-Demo`만 주면 `DemoType=Api`여도 인메모리).
  `DemoMode=false` + `DemoType="Api"`, 또는 `InMemory`·`Api` 외의 값은 설정 오류로 시작하지 않는다(오설정 방지). 운영 빌드는 내장 설정만 읽으므로 이 값도 재빌드로 바꾼다(설계 75).
- 연결 대상 전환: `로컬 서버 사용` 체크박스를 체크하면 `Base URL`·`로그인 경로`를 appsettings `DemoApiTargets.Local` 값으로, 해제하면 `Dev` 값으로 함께 채운다.
  입력칸은 그 뒤에도 직접 고칠 수 있고, 바뀐 연결은 `연결 적용`·`팝업 조회` 때 적용된다(팝업 표시 중에는 바꾸지 않음). 시작할 때는 appsettings `BaseUrl`·`Auth.LoginPath`를 그대로 두고,
  `BaseUrl`이 Local 주소와 같을 때만 체크 상태로 표시한다. `Dev.BaseUrl`이 비어 있으면 해제 시 `Base URL`을 비우고 직접 입력하라고 안내한다.
- 입력: `Base URL`(초기값 appsettings `BaseUrl`), `인증 방식`(입력 모드 / SSO 프로세스 모드 — 초기 선택은 `Auth.Mode=SsoPrototype`이면 SSO, 그 밖은 입력 모드), `로그인 경로`(두 모드 공통),
  입력 모드의 `로그인 요청 JSON`(`{"lgonId","classCode","linkYn"}` 그대로 전송, 폐쇄망 `/p/api/auth/sso/login` 요청 키와 같음),
  SSO 프로세스 모드의 `SSO 주소`(appsettings `Auth.SsoUrl` 읽기 전용 표시, 설정이 없으면 연결 적용 시 입력 오류). 토큰 직접 입력 방식은 51-12에서 제거했다.
  `단건 조회 요청 JSON`(기본 `{}`, 평소에는 접혀 있고 입력 오류 시 펼침). API Demo는 `X-Dev-User-Id`를 보내지 않는다(appsettings `DevUserId`도 사용하지 않음).
- 흐름: `팝업 조회` → (바뀐 연결 입력 적용) → 미전송 결과 먼저 전송(남으면 조회 보류) → `POST /p/api/wpf/popups` → 응답 `popup`을 일반 실행과 같은 경로로 표시
  → 창 닫기·제출 → 결과를 `POST /p/api/wpf/popups/results`로 실제 전송 → `status`·`nextStatus`를 로그에 표시.
  **자동 폴링은 없고** `nextStatus=AVAILABLE`이어도 다음 조회는 버튼으로 실행한다. `pollingIntervalSeconds`는 로그·상태줄에만 표시한다.
  `popup=null`은 정상적인 표시 대상 없음으로 기록한다. 호출 중·팝업 표시 중에는 조회·연결 변경 버튼이 잠긴다.
- 화면(TODO54-6): 연결·인증 입력은 `연결·인증 설정` 접기 영역에 있고, 그 위 요약에 현재 대상·인증 방식·토큰 보관 여부·미전송 건수가 항상 보인다(토큰 값은 표시하지 않음). 연결을 적용하면 설정 영역이 접히고 연결 입력 오류가 나면 다시 펼쳐진다.
- 로그: 실제로 보낸 method·URL·헤더·본문과 HTTP 상태·본문·소요 시간·오류가 한 줄씩 남고, 선택하면 Request·Response JSON으로 볼 수 있다.
  실패는 `HTTP 오류 N`·`통신 실패`·`시간 초과`·`클라이언트 버전 차단(426)`·`응답 해석 실패(빈 응답/잘못된 JSON/구조 불일치)`·`팝업 생성` 단계로 구분한다.
  `Authorization` 헤더와 응답의 `accessToken`은 기본 마스킹하며 `토큰 평문 표시(화면만)`로만 볼 수 있다. 토큰은 메모리에만 두고 파일 로그에 남기지 않는다.
- 인증: 첫 요청 직전 로그인하고, 401이면 1회 재로그인 후 같은 요청을 재전송한다. 입력 모드는 같은 로그인 본문으로, SSO 프로세스 모드는 처음 SSO로 확인한 사용자 정보로 로그인 API만 다시 호출한다(SSO 재호출 없음, 일반 실행과 같은 정책).
  `로그인` 버튼은 지금 로그인해 토큰을 교체하며 SSO 프로세스 모드는 SSO GET부터 다시 한다. SSO 모드에서는 입력 JSON을 인증에 쓰지 않는다.
- SSO 프로세스 모드(51-12): `SSO GET(Windows 통합 인증) → MAIN_USER_ID·MAIN_USER_CLASSI_CODE → 로그인 API → 토큰`. SSO GET은 HTTP 로그에 `[SSO]`로, 로그인은 `[로그인]`으로 따로 남고 진행 표시에 `SSO` 단계가 추가된다.
  실패는 `SSO 인증 실패(HTTP 401·403)`·`SSO 호출 실패(HTTP n)`·`SSO 통신 실패`·`SSO 시간 초과`·`SSO 응답 해석 실패(XML·필수 태그)`와 로그인 API 실패(`로그인 실패`·`HTTP 오류`·`426`)로 구분한다.
  모드를 바꾸면 다른 연결로 보고 결과 큐를 새로 만든다(SSO 연결 키는 SSO 주소·로그인 경로).
- 재시도: 결과의 `resultId`는 생성 시 확정되며 `미전송 결과 재전송`(또는 다음 조회 전 자동 전송)은 같은 ID·본문으로 보낸다. 종결(ACCEPTED·DUPLICATE·REJECTED) 판정·400 제외·INTERNAL_ERROR 재시도 상한은 일반 실행의 결과 큐와 같다.
- 연결 경계: 결과 큐(메모리 전용)는 `Base URL·인증 방식·인증 대상(로그인 본문 또는 토큰)` 연결마다 새로 만든다.
  연결을 바꾸면 이전 연결의 미전송 결과는 버린다(미전송이 있으면 변경 전 확인). 다른 연결이나 일반 실행의 결과 큐로 보내지 않는다.
- 트레이 `팝업 다시 조회`는 API Demo에서 `팝업 조회`와 같은 실제 조회로 동작한다. 이 모드의 관리 화면(MainWindow)은 API 서비스·주기 조회를 만들지 않아 자동 조회 루프와 겹치지 않는다.
- 인메모리 전용 조작(샘플 선택·옵션 설정·상태 초기화·전체 실행·SSO·로그인 테스트)은 API Demo에서 숨긴다.
- 로그인 검증: `로그인 요청 JSON`은 `{"lgonId":"...","classCode":"...","linkYn":"N"}`이다. 에이전트 로그인에는 비밀번호가 없다. 토큰은 응답 헤더 `x-custom-authorization`(없으면 본문 `accessToken`)으로 받아 `Authorization: Bearer`로 보내고, 실패도 HTTP 200일 수 있어 토큰 유무로 판단한다. 입력한 JSON은 HTTP 상세에 그대로 표시되므로 비밀번호 같은 민감값을 넣지 않는다.
  - 서버 조건: `custom.wpf-auth-prototype.enabled=false`, `custom.wpf-popup.dev-user-header=false`(아니면 팝업 API가 401). 계정은 `APP_USER`에 활성 사번으로 있어야 한다(아니면 403 `E4030(USER_INACTIVE)`).
- 진행 표시: 조회 버튼 위에 `연결 → 로그인 → 인증 준비 → 팝업 조회 → 표시 → 결과 전송` 상태와 최근 HTTP 상태·소요 시간을 보여 준다. 입력 오류는 입력란 아래에 표시하고 요청을 보내지 않는다.
- 회귀 검증: `dotnet run --project scripts/ApiDemoTests` (로컬 모의 HTTP 서버, 실제 창을 잠깐 띄움).

### 폐쇄망 Demo 미디어

인메모리 Demo 샘플의 IMAGE·VIDEO 주소는 다음 순서로 정한다(`Services/DemoMediaPathService.cs`).

1. appsettings `PopupApi.DemoMedia.ImageUrl`·`VideoUrl`에 값이 있으면 그 외부 URL을 그대로 쓴다.
2. 빈 값이면 EXE 옆 `Media/demo-image.jpg`·`Media/demo-video.mp4`.
3. 없으면 빌드에 내장된 미디어를 사용자 캐시에 풀어 쓴다.
4. 그것도 없으면 예외 없이 EXE 옆 `Media` 경로를 넘기고, 팝업은 미디어 영역에 "불러올 수 없음" 오류를 표시한다.

데모 미디어 파일은 선택이다. `Popup/Media` 폴더나 파일이 없어도 빌드 오류가 나지 않는다(`Popup.csproj`의 EmbeddedResource가 포함할 파일이 없을 뿐).
단, `scripts/PopupWindowTests`의 VIDEO 시청 기준 검사(설계 43)는 재생 가능한 로컬 데모 영상이 있어야 통과한다.

다음 파일명으로 미디어를 추가하면 빌드 시 내장 리소스로 포함된다.

```text
Popup/Media/demo-image.jpg
Popup/Media/demo-video.mp4
```

실행 시 `%LOCALAPPDATA%/Popup/DemoMedia/<콘텐츠 해시>/`에 내장 미디어를 추출한다.
캐시 파일의 해시가 일치하면 재사용하며, EXE 옆 `Media/demo-image.jpg` 또는
`Media/demo-video.mp4`가 있으면 해당 외부 파일을 우선 사용한다.

### VIDEO Overlay 컨트롤

직접 HTTP/HTTPS 영상과 로컬·UNC 경로 영상(둘 다 WebView2 HTML5. 로컬은 파일 폴더를 가상 호스트 `popup-local-video.example`에 연결해 회전 메타데이터까지 반영, WebView2 초기화 실패 시에만 MediaElement)은 영상 하단의 반투명 WPF Overlay 컨트롤을 사용한다. 마우스가 영상에 들어오면 즉시 표시하고 재생 중 영상 밖으로 나가면 즉시 숨긴다. 영상 안에서 입력이 없으면 기존처럼 일반 화면 3초·영상 전체화면 2초 후 숨기고 이동/클릭 시 다시 표시한다. 일시정지 및 Seek/음량/키보드 조작 중에는 표시를 유지한다. 영상 클릭은 재생/일시정지를 전환하고 중앙 아이콘을 700ms 표시한다. showControls=false이면 컨트롤은 숨기지만 영상 클릭은 사용할 수 있다. 로딩·버퍼링은 중앙 Spinner, 오류는 별도 안내로 표현한다. URL 진행바의 회색 구간은 다운로드 확보 범위이며 시청 완료율과 구분된다.

음량·음소거는 Core Audio COM API로 Windows 기본 멀티미디어 출력 장치의 Master Volume/Mute와 양방향 동기화한다(추가 NuGet 없음). 시작 시 현재 시스템 값을 읽으며 내부 MediaElement/HTML5 음량은 1.0으로 유지한다. `defaultVolume`은 시스템 연결 전/실패 시 내부 플레이어 초기값이다. 외부 볼륨 변경은 이벤트로 반영하고 기본 장치 변경·장치 없음은 2초 주기로 확인한다. 슬라이더를 올리면 Windows 음소거도 해제하며 음소거 버튼은 음량 값을 유지한다. 다른 프로그램의 출력에도 영향을 주고 종료 시 이전 값으로 복원하지 않는다. 장치 복구 시 새 장치의 현재 값을 읽는다.

URL은 WebView2CompositionControl을 사용해 WPF 컨트롤이 영상 위에 표시된다. Windows SDK 런타임을 포함하려고 대상 프레임워크를 net10.0-windows10.0.17763.0으로 지정했다. WebView2 1.0.3124.44는 유지한다. 폐쇄망 반입 전 Microsoft.Windows.SDK.NET.Ref 등 Windows SDK 패키지를 `scripts/prepare-offline-packages.ps1`로 수집하고, 반입 묶음은 `scripts/export-offline-package.ps1`로 만든다(절차는 루트 `OFFLINE_WPF_BUILD.md`).

## Demo 관리 화면

Demo 관리 화면에서 텍스트·이미지·동영상·설문·퀴즈·동영상+퀴즈·푸터 바로가기 샘플을 선택해 `선택한 샘플 실행`으로 열거나 `옵션 설정`으로 옵션을 편집한다. `전체 실행`은 데모 단건 조회 흐름으로 숨김·완료·재노출 유예되지 않은 샘플을 1건씩 표시하고, 결과 저장 응답이 AVAILABLE이면 다음 1건을 이어서 표시한다. 설정창(TODO54)은 탭 `창·배치`·`헤더·푸터`·`콘텐츠`·`완료·동작`·`문항·선택지`(설문·퀴즈)·`고급`으로 나뉜다. 같은 탭에서 상위 옵션을 끄면 하위 입력이 숨겨지고, 다른 탭 설정이나 창 크기 방식 때문에 쓰지 않는 입력은 비활성 + 사유로 표시된다. 각 입력에는 범위·샘플 기본값이 표시되고 잘못된 값은 입력 즉시 안내하며, 샘플 기본값과 다른 항목에 `변경됨`과 하단 변경 개수가 나온다. `이 탭 기본값 복원`은 그 탭만 되돌린다. 설정창은 복사본을 편집하므로 `취소`하면 바뀌지 않고 `설정 적용` 때만 샘플별 다음 실행과 데모 결과 검증에 반영되며, 앱 종료 시 초기화된다.

메인 화면 제목 옆 배지가 현재 모드(`로컬 샘플`/`API 연결`)를 보여 주며 모드는 실행 인자로 고른다. 주 실행 버튼은 왼쪽 패널 아래에 고정된다 — 로컬: `선택한 샘플 실행`·`전체 실행`·`상태 초기화`, API: `팝업 조회`·`미전송 결과 재전송`. 그 위 상태 줄은 대기·조회/요청 중·팝업 표시 중·결과 전송 중·실패를 표시하고, 진행 중에는 실행 버튼을 막는다. 로그 줄은 `[조회]`·`[결과]`·`[로그인]`으로 구분되며 퀴즈 점수는 결과 줄과(점수가 있을 때만 보이는) 점수 상자에 표시된다. 초기화는 세 가지로 구분한다 — `선택한 샘플 옵션 전체 기본값 복원`(그 샘플 옵션만), `상태 초기화`(숨김·완료·재노출 유예·전달 건·영수증, 옵션과 로그 유지), `로그 지우기`(화면 로그·상세만).

오른쪽 결과 로그를 선택하면 해당 결과의 Request·Response JSON이 들여쓰기된 읽기 전용 텍스트로 표시되며, 각 탭의 복사 버튼 또는 텍스트 선택·Ctrl+C로 복사할 수 있다. 로그 지우기는 로그·상세 JSON·점수 표시를 지우며 숨김/완료 상태는 유지한다.

## IMAGE 계약 (설계 23)

일반 모드는 ADAPTIVE(창 우선)와 FIT_TO_IMAGE(이미지 우선)이며 외부 크기는 content.width/height 한 쌍만 사용한다. FIT_TO_IMAGE는 keepAspectRatio 기본 true, 해제 시 지정 너비·높이로 왜곡을 허용한다. IMAGE 창 최대는 다른 유형과 같이 설정 최대(maximumWidth/Height)와 작업 영역 너비·높이 90% 중 작은 값이다(2026-11-25, 이전에는 고정 최대 미사용). 최소는 화면 상한 이하로 보정하며 최대 초과 이미지는 축소 없이 중앙에서 자른다. 설명은 하단 선택 표시와 세로 스크롤을 사용한다. 계약·예제는 docs/interfaces/WPF/POPUP_INTERFACE_SPEC.md v3.7, 기존 DB 전환은 db/oracle/11_IMAGE_CONTRACT_TRANSITION.md를 참조한다.

### 운영 빌드 트레이·버전정보 (2026-12-02)

- Release 기본(`PopupAllowExternalConfig=false`)은 `StartupOptions.Resolve()`에서 `TrayEnabled=true`를 고정한다. 앱 설정 파일의 `Startup.TrayEnabled=false`를 변경할 필요가 없다.
- 운영 일반 실행의 트레이 우클릭 메뉴에는 **버전정보**만 보이며 트레이 더블클릭도 같은 안내창을 연다. 운영 빌드에서 명시적으로 `-Demo` 시연을 실행하면 기존 진단 메뉴를 유지한다(맨 위에 버전정보 포함). 관리 화면·수동 조회·자동 실행 변경·종료 메뉴는 **운영에서 노출하지 않는다**.
- `VersionInfoDialog.xaml`: Window 기본 알림에 가까운 각진 창(검정 Header, 상단 X, 하단 닫기 32 DIP/좌우 24 DIP, 로고 없음). 본문은 제품명(`AssemblyProductAttribute`/어셈블리명)과 버전(`ClientVersion.Value`)만 표시한다.
- 레퍼런스 `i-oneNet` / `FTC`는 참고 자료이며 실행 제품명으로 사용하지 않는다.
- 개발·Demo 트레이는 기존 진단 메뉴(관리 화면·재조회·자동 실행·종료) 맨 위에 같은 「버전정보」 항목을 둔다(2026-12-03, 개발 빌드에서도 안내창 확인). 더블클릭은 개발·Demo에서 관리 화면을 연다. 창의 닫기 동작은 안내창만 종료하며 상주 Agent·로그인·조회 타이머는 유지한다.
- 제품명·레지스트리명은 개발 저장소에서 정하지 않고 **폐쇄망에서 직접 수정**한다. 수정 위치는 아래 「폐쇄망에서 바꾸는 이름」 절.

#### 폐쇄망에서 바꾸는 이름 (제품명·레지스트리명)

개발 저장소 값은 임시 이름이다. 폐쇄망에서 배포 이름이 정해지면 아래 위치만 고친 뒤 다시 빌드한다(`scripts/build-wpf-offline.ps1`). 다른 코드·설정·서버 API는 바꿀 필요가 없다.

| 무엇 | 현재 값 | 수정 위치 | 화면·동작 영향 |
|---|---|---|---|
| 제품명(버전정보 창·파일 속성 「제품 이름」) | 없음 → 어셈블리 이름 `popupSample` 표시 | `Popup/Popup.csproj`의 첫 `<PropertyGroup>`에 `<Product>배포 제품명</Product>` 한 줄 추가 | 트레이 「버전정보」 창과 EXE 파일 속성의 제품 이름이 바뀐다. 버전(`X-Client-Version`)·EXE 이름은 그대로 |
| 자동 시작 등록 이름 | `OksyPopupClient` | `Popup/Services/WindowsStartupService.cs`의 `StartupValueName` | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 아래 값 이름(작업 관리자 시작 앱 목록) |
| 자동 시작 이력 키 | `Software\OksyPopupClient` | 같은 파일의 `DefaultStateRegistryKeyPath` | `HKCU\<키>\AutostartInitialized=1`(첫 실행 1회 등록 기록) |
| 중복 실행 방지 이름(선택) | `Local\OksyPopupClient.SingleInstance` | `Popup/App.xaml.cs`의 `SingleInstanceMutexName` | 화면 영향 없음. 레지스트리명과 맞추고 싶을 때만 바꾼다 |


##### EXE 파일 속성(속성 > 자세히)에 보이는 값

어셈블리 이름(`<AssemblyName>`)은 아래 칸들의 **기본값**이다. 「원래 파일 이름·내부 이름」을 뺀 나머지는 어셈블리 이름을 바꾸지 않고 `Popup.csproj` 첫 `<PropertyGroup>`에 속성을 추가해 바꾼다(2026-12-02 Release 빌드 실측).

| 속성 > 자세히 | 현재 값 | 바꾸는 csproj 속성 |
|---|---|---|
| 파일 설명(작업 관리자 프로세스 표시 이름) | `popupSample` | `<AssemblyTitle>` |
| 제품 이름 | `popupSample` | `<Product>` (버전정보 창과 같은 값) |
| 회사 | `popupSample` | `<Company>` |
| 저작권 | 비어 있음 | `<Copyright>` |
| 파일 버전 | `1.0.0.0` | `<FileVersion>` |
| 제품 버전 | `1.0.0+<Git 커밋>` | `<Version>`. 뒤의 `+커밋`을 빼려면 `<IncludeSourceRevisionInInformationalVersion>false</IncludeSourceRevisionInInformationalVersion>` (서버로 보내는 `X-Client-Version`은 이미 `+` 앞만 씀) |
| 원래 파일 이름·내부 이름 | `popupSample.dll` | **`<AssemblyName>`** — 아래 절차 |

##### 어셈블리 이름(`<AssemblyName>`) 변경 절차

EXE 파일 이름만 바꾸면 되는 경우에는 이 절차 없이 **배포 때 `popupSample.exe` 파일 이름만 바꿔도** 정상 실행된다(내부 어셈블리 이름은 유지). 이 경우에도 6번(자동 시작 정리)은 필요하다.

어셈블리 이름은 출력 파일 이름이면서 XAML 리소스 경로(`/popupSample;component/...`)에 들어 있다. csproj만 바꾸면 빌드는 되지만 팝업을 여는 순간 스타일·로고를 찾지 못해 오류가 난다.

1. `Popup/Popup.csproj`: `<AssemblyName>popupSample</AssemblyName>` → `<AssemblyName>새이름</AssemblyName>`.
2. 리소스 경로 8곳(6개 파일)의 `/popupSample;component/` → `/새이름;component/`:
   `Views/Windows/PopupWindow.xaml` 2곳(스타일·헤더 로고 `HeaderLogo.png`), `Views/Contents/SurveyDesign.cs` 2곳, `Views/Contents/TextPopupView.xaml`·`ImagePopupView.xaml`·`VideoPopupView.xaml`·`Views/Windows/PopupAlert.cs` 각 1곳.
   `Popup` 폴더에서 한 번에 바꾸기:
   ```powershell
   Get-ChildItem -Recurse -Include *.xaml,*.cs | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
     ForEach-Object { $t = [IO.File]::ReadAllText($_.FullName); if ($t.Contains('/popupSample;component/')) {
       [IO.File]::WriteAllText($_.FullName, $t.Replace('/popupSample;component/', '/새이름;component/'), (New-Object Text.UTF8Encoding $true)) } }
   ```
   바꾼 뒤 `popupSample;component`가 0건인지 검색한다.
3. 선택(동작 영향 없음): `app.manifest`의 `assemblyIdentity name="popupSample.app"`, Demo 화면 안내 글자 `popupSample.exe --demo`(`DemoWindow.xaml`·`DemoWindow.Api.cs`).
4. `Popup/bin`·`Popup/obj`를 지우고 `scripts/build-wpf-offline.ps1`(단일 EXE는 `-SingleFile`)로 다시 빌드한다. 결과는 `publish\win-x64\새이름.exe`.
5. 확인: TEXT·IMAGE·VIDEO·설문 팝업을 한 번씩 연다(경로가 하나라도 남으면 그 팝업을 열 때 오류), 헤더 로고 표시, 트레이 「버전정보」 제품명(`<Product>`가 없으면 새 어셈블리 이름), 파일 속성.
6. 이미 실행한 PC의 자동 시작 정리: Run 값에 옛 EXE 경로가 남고, 이력 키(`AutostartInitialized=1`)가 있으면 새 EXE가 다시 등록하지 않아 **자동 시작이 끊긴다**. 아래 `reg delete` 두 줄로 옛 값을 지운 뒤 새 EXE를 한 번 실행하면 다시 등록된다. 프로세스 이름도 바뀌므로 이름으로 종료·감시하는 도구가 있으면 함께 고친다.

바꾸지 않아도 되는 것: 서버 API, `X-Client-Version`(csproj `<Version>`), 내장 appsettings, 중복 실행 방지 이름, 테스트 프로젝트 `InternalsVisibleTo`(폐쇄망 미반입).

##### 레지스트리 이름을 바꿀 때
- 레지스트리 이름을 바꾸면 이미 실행한 PC에는 옛 값(`Run\OksyPopupClient`, `HKCU\Software\OksyPopupClient`)이 남는다. 새 이름으로는 첫 실행 때 다시 1회 등록되므로, 옛 Run 값이 남아 있으면 로그인 때 두 번 시작을 시도한다(중복 실행 방지 이름을 함께 바꿨다면 실제로 두 개가 뜰 수 있다). 개발·시험 PC에서 실행한 적이 있으면 옛 값 두 개를 지운다: `reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v OksyPopupClient /f`, `reg delete "HKCU\Software\OksyPopupClient" /f`.
- `appsettings.json`·`WindowsStartupService.cs` 주석에 적힌 `OksyPopupClient`는 설명 글이라 빌드에 영향이 없다. 필요하면 같이 고친다.
- 검사 코드(`scripts/PopupWindowTests`)는 시험 전용 키를 써서 이름 변경과 무관하다(폐쇄망에는 반입하지 않음).
