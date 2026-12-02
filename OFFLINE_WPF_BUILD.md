# WPF 폐쇄망 빌드 준비

검증 상태(2026-10-17 반영): `net10.0-windows10.0.17763.0` 대상의 폐쇄망 빌드·의존 패키지 검증 완료(개발자 확인 기준). 아래는 재빌드 시 참고하는 절차이며, 이번 문서 정리에서 검증을 재실행하지 않았다.

## 고정 환경

- .NET SDK: `10.0.400`
- Target Framework: `net10.0-windows10.0.17763.0` (WebView2CompositionControl용 Windows SDK 런타임 포함)
- 실행 파일: `popupSample.exe` (`AssemblyName` = `popupSample`)
- Runtime: `win-x64`
- 배포 방식: Self-contained
- 외부 NuGet 패키지: `Microsoft.Web.WebView2 1.0.3124.44`
- Windows SDK 참조 패키지: `Microsoft.Windows.SDK.NET.Ref` 등 (대상 프레임워크의 Windows 버전 지정으로 restore 시 함께 필요)

## 저장소 구성

```text
global.json                         SDK 10.0.400 고정
NuGet.config                        저장소 내부 NuGet 피드만 사용
offline-sdk/                        .NET SDK Windows 설치 파일 위치 (*.exe는 Git 제외)
offline-packages/nuget/             .nupkg 파일 위치 (*.nupkg는 Git 제외)
scripts/prepare-offline-packages.ps1 온라인 PC 패키지 수집·검증
scripts/build-wpf-offline.ps1        폐쇄망 restore·publish
scripts/export-offline-package.ps1   폐쇄망 반입 묶음(문서·서버·웹·WPF 소스, 선택 시 개발 의존) 생성
```

## 1. 인터넷 가능 Windows PC에서 준비

저장소 루트의 PowerShell에서 실행한다.

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\prepare-offline-packages.ps1
```

이 스크립트는 WebView2·Windows SDK 참조 패키지뿐 아니라 `win-x64` Self-contained 게시에 필요한
Runtime Pack까지 솔루션 restore 결과 전체를 `offline-packages\nuget`에 수집한 후 오프라인 복원을 검증한다.
대상 프레임워크나 패키지 버전이 바뀌면 다시 실행한다.

`offline-packages/nuget/*.nupkg`는 용량 때문에 `.gitignore`로 Git에서 제외한다. 저장소에 커밋하지 않고
아래 "4. 반입 묶음 만들기"의 개발 의존 묶음(E-dev-deps)으로 따로 반입한다.

## 2. SDK 설치 파일

Microsoft의 `.NET SDK 10.0.400 Windows x64 Installer`를 받아 다음 위치에 넣는다.

```text
offline-sdk\dotnet-sdk-10.0.400-win-x64.exe
```

`offline-sdk/*.exe`도 `.gitignore`로 Git에서 제외한다(`.gitattributes`에 Git LFS 지정이 남아 있지만 현재 커밋하지 않는다).
SDK 설치 파일은 개발 의존 묶음(E-dev-deps)으로 포함하거나 저장소와 별도로 보안 반입한다.

## 3. 폐쇄망에서 빌드

SDK 설치 후 저장소 루트에서 실행한다. Release EXE는 빌드 때의 `appsettings.json`만 읽으므로, 빌드 전에 폐쇄망 서버 주소·API 경로를 맞춘다(`.\scripts\set-wpf-api-target.ps1 -Target Closed`, 값은 `scripts/wpf-api-targets.json`의 `Closed`. 설명: `popup-frameWork/README.md` 4-1).

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\build-wpf-offline.ps1
```

게시 결과는 다음 위치에 만들어진다.

```text
popup-frameWork\publish\win-x64
```

실행 파일 하나만 만들려면 `-SingleFile` 옵션을 준다. .NET 런타임·`appsettings.json`·Demo 이미지·영상이 `popupSample.exe` 안에 포함된다(2026-10-12 기준 91,631,438바이트).

```powershell
.\scripts\build-wpf-offline.ps1 -SingleFile
```

```text
popup-frameWork\publish\win-x64-single\popupSample.exe
```

- 설정은 `popup-frameWork\Popup\Properties\PublishProfiles\FolderProfile.pubxml`과 같다(PublishSingleFile, 네이티브 라이브러리 포함, 압축, 디버그 기호 제외). 참조 설명서(.xml) 파일은 내보내지 않는다.
- WebView2 Runtime은 포함되지 않으므로 대상 PC에 따로 설치되어 있어야 한다.
- 첫 실행 때 포함된 네이티브 라이브러리를 사용자 임시 폴더에 풀어 쓴다. 실행 중 EXE 옆에 WebView2 사용자 데이터 폴더(`popupSample.exe.WebView2`)가 만들어진다.

실행 전 다음 파일도 확인한다.

```text
appsettings.json           DemoMode가 true인지 확인
appsettings.json           PopupApi.DemoMedia.ImageUrl·VideoUrl — 값이 있으면 Demo IMAGE·VIDEO가 그 외부 URL을 쓴다(아래 Media 파일보다 우선)
Media\demo-image.jpg       선택(URL이 빈 값일 때 사용. EmbeddedResource로 exe에 내장. EXE 옆 Media 폴더에 같은 이름 파일이 있으면 그 파일을, 없으면 내장본을 사용자 폴더에 풀어 사용)
Media\demo-video.mp4       선택(위와 같음). 파일이 없어도 빌드는 된다 — URL도 파일도 없으면 Demo 팝업의 미디어 영역에 오류 표시
```

## 4. 반입 묶음 만들기

외부망 PC의 저장소 루트에서 실행한다. 반입본은 **HEAD 커밋을 깨끗한 worktree로 꺼내** 만들므로 반입할 변경은 먼저 커밋한다(작업 트리의 미커밋 변경은 들어가지 않는다).

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\export-offline-package.ps1                                   # offline-export\<오늘 날짜>
.\scripts\export-offline-package.ps1 -NotesFile notes.md -PatchNotesDir patch\   # README-IMPORT 변경 요약·묶음별 패치노트
.\scripts\export-offline-package.ps1 -UseWorkingChangelog -VerifyBuild -Force     # 생성 기록을 적은 CHANGELOG 반영·오프라인 빌드 확인·같은 날짜 재생성
.\scripts\export-offline-package.ps1 -IncludeDevDependencies          # 6-offline-packages(offline-packages·offline-sdk)도 생성
```

- Git 이력 번들(9-git-history)은 2026-12-02에 폐기했다(`-GitHistoryDir`·`scripts/export-git-history-bundle.sh` 삭제, 마지막으로 반입된 번들은 20261126, 20261202 반입본은 미반입·삭제). 폐쇄망 웹·WPF Git 폴더는 폐쇄망 로컬 수정본을 기준으로 이어 간다 — 반입 TAR를 별도 폴더에 풀어 MANIFEST·diff로 비교해 바뀐 부분만 반영하고, 폐쇄망에서 고친 내용은 유지한 채 폐쇄망 Git에 커밋한다(통째 덮어쓰기 금지).

- 묶음: `1-zero-rule-server`·`2-zero-rule-web`(베이스라인 대비 변경분), `3-popup-frameWork`(WPF 소스, EXE/DLL/PDB·검증 하네스 제외. 개발용 MockSso·`Popup.slnx`는 2026-11-03부터 제외 — `build-wpf-offline.ps1`은 `Popup.csproj`를 직접 복원·게시. 이전 반입분 MockSso 파일·`Popup.slnx`는 DELETE 목록에 넣어 `cleanup-after-import.ps1`로 지움), `4-docs`(docs·db·api·README·변경 이력), 선택 `6-offline-packages`.
- 같은 날짜 반입은 폴더 하나·TGZ 하나로 합친다(날짜 뒤에 이름을 붙인 별도 폴더·압축 금지).
- 소스 주석 간략화(TODO14, 2026-12-02): 2-zero-rule-web·3-popup-frameWork의 `.cs`·`.xaml`·`.ts`·`.tsx`는 묶음 사본에서 주석 덩어리마다 기능 설명 1~2줄만 남긴다(`scripts/simplify-export-comments.cjs`). 저장소 원본은 그대로다. 주석을 뺀 코드 비교와 WPF 원본·결과 DLL 해시 비교(Release·Debug)를 통과해야 패키지가 만들어진다. Node.js·`zero-rule-web/node_modules/typescript`·NuGet 반입본(20261006)이 필요하다. `-KeepFullComments`로 끌 수 있고, 결과 목록은 `COMMENTS-<묶음>.txt`.
- 프로토타입 등록 화면 `features/RgstPop`과 `/rgst-pop` 경로는 반입하지 않는다(저장소에는 유지). 폐쇄망 실제 등록 화면은 폐쇄망 프론트에서 개발하며, 이전 반입분은 DELETE 목록으로 지운다.
- 묶음별 TAR, 통합 `<날짜>.tgz`(+`.sha256`), `MANIFEST-*.txt`, `DELETE-SINCE-20260930.txt`(누적 삭제 + 직전 반입본 이후 생겼다가 지워진 파일), `SHA256SUMS.txt`(TAR)·`SOURCE-SHA256SUMS.txt`(파일별), `README-IMPORT.md`를 만든다.
- 직전 반입본은 `offline-export` 아래 가장 최근 반입본의 README에서 기준 커밋을 읽는다(`-PreviousExport`·`-PreviousCommit`로 지정 가능).
- 생성 중 검사: 코드·설정 파일의 개인 PC 절대경로, TAR 파일 수·경로 대조, 제외 대상 누출, TGZ 해제 후 TAR 체크섬 대조. `-VerifyBuild`는 20261006 NuGet 반입본과 3-popup-frameWork만으로 폴더형·단일 EXE publish를 확인한다.
- Git for Windows 설치파일도 함께 반입하려면 공식 릴리스의 `Git-2.56.0.4-64-bit.exe`를 외부망 PC에 준비한 후 다음과 같이 실행한다. 다운로드는 스크립트가 수행하지 않으며 SHA-256을 검사한다. 파일은 묶음 TAR에 넣지 않고 통합 TGZ의 루트에 포함한다. 옵션 미지정 시 기존 결과는 유지된다.

```powershell
.\\scripts\\export-offline-package.ps1 -GitInstallerPath "C:\\installers\\Git-2.56.0.4-64-bit.exe"
```

- Git 설치파일 SHA-256: `4961a4a8cc778d8b6e00a5819e5fe4d078b754555aff7aedc2d77a5d74c2de80` (공식 2026-10-26 릴리스). TGZ 안 설치파일도 동일 해시로 검증한다. Git 설치파일은 Git 저장소에 커밋하지 않는다.
- `offline-export/`는 Git 제외 대상이다.
