<#
POL-15-01 : 배포 범위
■ 폐쇄망 반입 패키지 생성
- in : 저장소 HEAD 커밋(작업 트리가 아니라 커밋 기준), 직전 반입본, 선택 패치노트·변경 요약
- out: offline-export\<날짜>\ — 묶음 폴더·TAR, 통합 TGZ, MANIFEST, DELETE 목록, SHA256, README-IMPORT.md
- HEAD를 깨끗한 worktree로 꺼내 팝업 관련 소스만 묶는다. 작업 트리의 미커밋 변경(개발 PC 전용 설정 등)은 들어가지 않는다.

  1-zero-rule-server  (선택 -IncludeServer) 서버 — 공통 베이스라인(업스트림 56bb0c5 = 커밋 0294d1e) 대비 추가·수정 파일(git diff)
  2-zero-rule-web     관리자 웹 — sample 베이스라인(커밋 f66e8ed) 대비 추가·수정 파일(git diff). 프로토타입 등록 화면 features/RgstPop과 /rgst-pop 경로는 제외(저장소에는 유지)
  3-popup-frameWork   WPF 소스, 오프라인 빌드 스크립트(bin/obj/publish/EXE/DLL/PDB·검증 하네스 제외). 개발용 MockSso·Popup.slnx는 2026-11-03부터 넣지 않는다
  4-docs              docs·api·README·변경 이력(db는 -IncludeDb일 때만)

2026-11-11부터 서버(1-zero-rule-server)와 DB 스크립트(db)는 기본으로 넣지 않는다. 폐쇄망 DB 구조가 개발 DB와 많이 달라
쿼리는 개념 참고 이상으로 쓰이지 않고 서버도 같은 이유로 그대로 반영되지 않는다. 필요할 때만 -IncludeServer·-IncludeDb로 넣는다.
폐쇄망용으로 맞춘 스크립트만 넣을 때는 -DbFiles(저장소 기준 경로 목록, 예: db/oracle/27_popup_default_code_closednet_oracle.sql)를 쓴다(2026-11-25).
삭제 목록(DELETE-SINCE)도 넣은 범위만 적는다.
  5-npm-ckeditor      (선택 -NpmBundleDir) 관리자 웹 npm 오프라인 반입 — scripts/prepare-offline-npm.cjs로 만든 폴더 중 node_modules 폴더 복사본(copy-node-modules.cjs). -IncludePnpmStore면 pnpm store도 포함. 통합 TGZ에 포함
  cleanup-after-import.ps1 + CKEDITOR-KEEP.txt  (-NpmBundleDir와 함께) 폐쇄망 반입 후 정리: DELETE-SINCE 삭제 + 이전 CKEditor 제거(node_modules·pnpm store)
  6-offline-packages  (선택 -IncludeDevDependencies) NuGet·SDK 개발 의존 — 통합 TGZ에는 넣지 않는다
  9-git-history       2026-12-02 폐기. Git 이력 번들은 더 이상 만들지 않는다(-GitHistoryDir·export-git-history-bundle.sh 삭제).

소스 주석 간략화(TODO14 후속, 2026-12-02): 2-zero-rule-web·3-popup-frameWork의 .cs·.xaml·.ts·.tsx는 묶음 사본에서
주석 덩어리마다 기능 설명 1~2줄만 남긴다(scripts/simplify-export-comments.cjs). 저장소 작업 트리·Git 원본의 상세 주석은 그대로다.
  - 웹 M 파일은 baseline에 이미 있던 주석을 고치지 않는다. -CommentKeepPaths 아래(인계 샘플)는 고치지 않는다.
  - 검증: 주석을 뺀 코드 비교(TS는 TypeScript 토큰), 대상 외 파일 바이트 동일, WPF는 원본·결과를 Release·Debug로 각각 빌드해 DLL 해시 동일.
    하나라도 어긋나면 패키지 생성을 중단한다. 결과 목록은 COMMENTS-<묶음>.txt. -KeepFullComments면 간략화하지 않는다.

같은 날짜 반입은 폴더 하나·TGZ 하나로 합친다. 날짜 뒤에 이름을 붙인 별도 폴더·압축을 만들지 않고, 같은 날 추가분은 옵션을 모두 지정해 -Force로 다시 만든다.

이유: 폐쇄망에는 zero-rule-server/zero-rule-web 전체가 이미 있으므로 팝업 관련 변경분만 반입하고,
WPF는 외부망 산출물(EXE)이 아니라 폐쇄망에서 직접 빌드할 수 있게 소스만 가져간다.
MANIFEST(A=신규/M=수정/D=삭제/S=소스 복사)는 폐쇄망 기존 프로젝트와의 충돌 확인에 쓴다.

[사용] 저장소 루트에서, 반입할 변경을 커밋한 뒤
  .\scripts\export-offline-package.ps1                                  # offline-export\<오늘 날짜>
  .\scripts\export-offline-package.ps1 -NotesFile notes.md -PatchNotesDir patch\   # 변경 요약·묶음별 패치노트 포함
  .\scripts\export-offline-package.ps1 -UseWorkingChangelog              # 반입본 생성 기록을 적은(미커밋) CHANGELOG로 교체
  .\scripts\export-offline-package.ps1 -VerifyBuild                      # 20261006 NuGet 반입본만으로 WPF 오프라인 빌드 확인
  .\scripts\export-offline-package.ps1 -Force                            # 같은 날짜 폴더가 있으면 지우고 다시 생성
  .\scripts\export-offline-package.ps1 -NpmBundleDir .offline-cache
pm-ckeditorundle   # npm 오프라인 캐시(5-npm-ckeditor) 포함

[출력] <OutputRoot>\
  1-zero-rule-server\ 2-zero-rule-web\ 3-popup-frameWork\ 4-docs\ 와 각 .tar  — 원본 경로 구조 유지
  <날짜>.tgz / <날짜>.tgz.sha256                                         — README·체크섬·DELETE·TAR·MANIFEST 통합본
  MANIFEST-<묶음>.txt, DELETE-SINCE-<기준>.txt, SHA256SUMS.txt(TAR), SOURCE-SHA256SUMS.txt(파일별), README-IMPORT.md
#>
param(
    [string]$Date = (Get-Date -Format "yyyyMMdd"),
    [string]$OutputRoot = "",
    [string]$ServerBaseline = "0294d1e",
    [string]$WebBaseline = "f66e8ed",
    # 삭제 목록 누적 기준(20260930 반입본 소스)
    [string]$DeleteBaseline = "5b58e59",
    [string]$DeleteBaselineName = "20260930",
    # 직전 반입본 이름·소스 커밋. 비우면 offline-export 아래 가장 최근 반입본의 README-IMPORT.md에서 읽는다.
    [string]$PreviousExport = "",
    [string]$PreviousCommit = "",
    [string]$NotesFile = "",
    [string]$PatchNotesDir = "",
    [string]$NuGetBundle = "",
    # 선택: Git for Windows 공식 x64 설치 파일을 반입 TGZ에 동봉(자동 다운로드 없음)
    [string]$GitInstallerPath = "",
    # 선택: scripts/prepare-offline-npm.cjs 출력 폴더(pnpm store 묶음). 지정하면 5-npm-ckeditor 묶음으로 통합 TGZ에 넣는다.
    [string]$NpmBundleDir = "",
    # 소스 주석 간략화(TODO14 후속): 고치지 않을 경로 접두사(주석이 곧 인계 설명인 웹 샘플). -KeepFullComments면 간략화 자체를 하지 않는다.
    [string[]]$CommentKeepPaths = @("zero-rule-web/main/src/features/PopupcommonComponent/sample/"),
    [int]$CommentMaxLines = 2,
    [switch]$KeepFullComments,
    [switch]$UseWorkingChangelog,
    [switch]$IncludeDevDependencies,
    # 5-npm-ckeditor에 pnpm 설치용 파일(pnpm-store-v3.tgz·install-pnpm-store.ps1·package.json·pnpm-lock.yaml·collect-workspace-manifest.ps1)도 넣는다.
    # 기본은 넣지 않는다 — 폐쇄망 front_end는 node_modules 폴더 복사 방식만 쓰고, pnpm 설치 방식은 workspace 구조 변경이 필요해 보류.
    [switch]$IncludePnpmStore,
    [switch]$VerifyBuild,
    [switch]$Force,
    [switch]$IncludeServer,
    [switch]$IncludeDb,
    # 선택: db 전체 대신 넣을 DB 스크립트(저장소 기준 경로). 4-docs에 원래 경로로 들어간다.
    [string[]]$DbFiles = @()
)

$ErrorActionPreference = "Stop"
# git은 UTF-8로, Windows tar(bsdtar)는 시스템 코드 페이지(CP949)로 목록을 출력한다 — 한글 경로를 읽을 때 각각 맞춘다.
$utf8 = New-Object System.Text.UTF8Encoding $false
$cp949 = [System.Text.Encoding]::GetEncoding(949)
[Console]::OutputEncoding = $utf8
$repositoryRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repositoryRoot
$exportsRoot = Join-Path $repositoryRoot "offline-export"
if ([string]::IsNullOrWhiteSpace($OutputRoot)) { $OutputRoot = Join-Path $exportsRoot $Date }
if (Test-Path -LiteralPath $OutputRoot) {
    if (-not $Force) { throw "이미 있습니다: $OutputRoot (다시 만들려면 -Force)" }
    Remove-Item -LiteralPath $OutputRoot -Recurse -Force
}
New-Item -ItemType Directory -Force $OutputRoot | Out-Null

$head = (& git rev-parse --short HEAD).Trim()
foreach ($dbFile in $DbFiles) { if (-not (Test-Path -LiteralPath (Join-Path $repositoryRoot $dbFile))) { throw "-DbFiles 파일이 없습니다: $dbFile" } }
$dirty = @(& git status --porcelain -- zero-rule-server zero-rule-web popup-frameWork docs db api | Where-Object { $_ })
if ($dirty) {
    Write-Warning "커밋되지 않은 변경은 반입본에 들어가지 않습니다(HEAD $head 기준):"
    $dirty | ForEach-Object { Write-Warning "  $_" }
}

# 직전 반입본: 지정이 없으면 가장 최근 반입본 README에서 소스 커밋을 읽는다("기준 커밋: <sha>" 또는 "기준: main / <sha> 소스").
if ([string]::IsNullOrWhiteSpace($PreviousExport)) {
    $previous = Get-ChildItem -LiteralPath $exportsRoot -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^\d{8}$' -and $_.Name -lt $Date -and (Test-Path (Join-Path $_.FullName "README-IMPORT.md")) } |
        Sort-Object Name | Select-Object -Last 1
    if ($previous) { $PreviousExport = $previous.Name }
}
if ($PreviousExport -and [string]::IsNullOrWhiteSpace($PreviousCommit)) {
    $readme = Get-Content -Encoding UTF8 (Join-Path $exportsRoot "$PreviousExport\README-IMPORT.md") -TotalCount 5
    $match = [regex]::Match(($readme -join "`n"), '기준 커밋: ([0-9a-f]{7,40})|기준: main / ([0-9a-f]{7,40})')
    if ($match.Success) { $PreviousCommit = ($match.Groups[1].Value + $match.Groups[2].Value) }
}
if ($PreviousCommit) { $PreviousCommit = (& git rev-parse --short $PreviousCommit).Trim() }

# HEAD 깨끗한 사본
$worktree = Join-Path $repositoryRoot ".offline-verify\wt-$Date"
# git 진행 메시지(stderr)를 PowerShell 5.1이 오류로 바꾸지 않도록 이 구간만 Continue로 둔다.
$ErrorActionPreference = "Continue"
if (Test-Path -LiteralPath $worktree) { & git worktree remove --force $worktree 2>&1 | Out-Null; if (Test-Path -LiteralPath $worktree) { Remove-Item -LiteralPath $worktree -Recurse -Force } }
& git worktree prune 2>&1 | Out-Null
& git worktree add --quiet --detach $worktree HEAD 2>&1 | Out-Null
$ErrorActionPreference = "Stop"
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $worktree "zero-rule-server"))) { throw "worktree 생성 실패" }

function Copy-Preserve {
    param([string]$RelativePath, [string]$BundleRoot)
    $source = Join-Path $worktree $RelativePath
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { return $false }
    $target = Join-Path $BundleRoot $RelativePath
    New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null
    Copy-Item -LiteralPath $source -Destination $target -Force
    return $true
}

function Test-Excluded {
    param([string]$Path, [string[]]$Patterns)
    foreach ($pattern in $Patterns) { if ($Path -like $pattern) { return $true } }
    return $false
}

function Export-GitDiffBundle {
    param([string]$Name, [string]$Baseline, [string]$PathSpec, [string[]]$ExcludePatterns)
    $bundleRoot = Join-Path $OutputRoot $Name
    New-Item -ItemType Directory -Force $bundleRoot | Out-Null
    $lines = & git -C $worktree -c core.quotepath=false diff --name-status --no-renames "$Baseline..HEAD" -- $PathSpec
    $manifest = New-Object System.Collections.Generic.List[string]
    $manifest.Add("# $Name — baseline $Baseline..$head ($PathSpec)")
    $manifest.Add("# 상태: A=신규(폐쇄망에 없음, 그대로 추가)  M=수정(폐쇄망 기존 파일과 diff 확인 후 반영)  D=삭제")
    $counts = @{ A = 0; M = 0; D = 0 }
    foreach ($line in $lines) {
        if ([string]::IsNullOrWhiteSpace($line)) { continue }
        $parts = $line -split "`t"
        $status = $parts[0].Substring(0, 1)
        $path = $parts[-1]
        if (Test-Excluded $path $ExcludePatterns) { continue }
        if ($status -eq "D") { $manifest.Add("D`t$path"); $counts.D++; continue }
        if (Copy-Preserve -RelativePath $path -BundleRoot $bundleRoot) { $manifest.Add("$status`t$path"); $counts[$status]++ }
    }
    $manifest | Set-Content -Encoding UTF8 (Join-Path $OutputRoot "MANIFEST-$Name.txt")
    Write-Host "[$Name] A $($counts.A) / M $($counts.M) / D $($counts.D)"
    return $counts
}

function Export-TreeBundle {
    param([string]$Name, [string[]]$Roots, [string[]]$ExcludeDirs, [string[]]$ExcludeExtensions, [string[]]$ExcludePatterns, [string[]]$ExtraFiles)
    $bundleRoot = Join-Path $OutputRoot $Name
    New-Item -ItemType Directory -Force $bundleRoot | Out-Null
    $manifest = New-Object System.Collections.Generic.List[string]
    $manifest.Add("# $Name — 소스 트리 복사(커밋 $head) (제외 디렉터리: $($ExcludeDirs -join ', ') / 제외 확장자: $($ExcludeExtensions -join ', ') / 제외 경로: $($ExcludePatterns -join ', '))")
    foreach ($root in $Roots) {
        $rootPath = Join-Path $worktree $root
        if (-not (Test-Path -LiteralPath $rootPath)) { continue }
        Get-ChildItem -LiteralPath $rootPath -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
            $relative = $_.FullName.Substring($worktree.Length + 1) -replace "\\", "/"
            $segments = $relative -split "/"
            foreach ($dir in $ExcludeDirs) { if ($segments -contains $dir) { return } }
            if ($ExcludeExtensions -contains $_.Extension.ToLowerInvariant()) { return }
            if ($_.Name -eq ".gitkeep" -or $_.Name -like '~$*') { return }
            if (Test-Excluded $relative $ExcludePatterns) { return }
            if (Copy-Preserve -RelativePath $relative -BundleRoot $bundleRoot) { $manifest.Add("S`t$relative") }
        }
    }
    foreach ($file in $ExtraFiles) {
        if (Copy-Preserve -RelativePath $file -BundleRoot $bundleRoot) { $manifest.Add("S`t$file") }
    }
    $manifest | Set-Content -Encoding UTF8 (Join-Path $OutputRoot "MANIFEST-$Name.txt")
    $count = $manifest.Count - 1
    Write-Host "[$Name] S $count"
    return $count
}

try {
    $server = $null
    if ($IncludeServer) {
        $server = Export-GitDiffBundle -Name "1-zero-rule-server" -Baseline $ServerBaseline -PathSpec "zero-rule-server" `
            -ExcludePatterns @("*/build/*", "zero-rule-server/.git-upstream-*/*", "*.class", "zero-rule-server/popup-videos/*")
    }
    else { Write-Host "[1-zero-rule-server] 넣지 않음(-IncludeServer 없음)" }
    $web = Export-GitDiffBundle -Name "2-zero-rule-web" -Baseline $WebBaseline -PathSpec "zero-rule-web" `
        -ExcludePatterns @("*/node_modules/*", "*/.next/*", "*/dist/*", "*/coverage/*", "zero-rule-web/main/src/features/RgstPop/*",
            # 폐쇄망 전역 CSS 로컬 재현본과 이를 적용하는 _app.tsx(2026-11-24). 폐쇄망 원본 globalStyle.ts·_app.tsx를 덮어쓰지 않게 뺀다(삭제 목록에도 넣지 않음).
            "zero-rule-web/main/styles/globalStyle.ts", "zero-rule-web/main/pages/_app.tsx")
    # 폐쇄망 실제 등록 화면은 폐쇄망 프론트에서 개발한다. 프로토타입 RgstPop은 반입하지 않으므로 반입 scene-router에서도 참조 2줄을 뺀다.
    $routerPath = Join-Path $OutputRoot "2-zero-rule-web\zero-rule-web\main\src\scene\scene-router.tsx"
    $routerText = [System.IO.File]::ReadAllText($routerPath, $utf8)
    # 샘플 설명을 겸하는 주석은 남기고 /rgst-pop 문장만 지운다.
    $routerText = $routerText.Replace(" 기존 '/rgst-pop' 경로는 그대로 둔다.", "")
    $routerPattern = '(?m)^.*(features/RgstPop|''/rgst-pop'').*\n'
    if ([regex]::Matches($routerText, $routerPattern).Count -ne 2) { throw "scene-router의 RgstPop 참조가 2줄이 아닙니다. 반입 처리를 확인하세요." }
    $routerText = [regex]::Replace($routerText, $routerPattern, "")
    if ($routerText -match "RgstPop|rgst-pop") { throw "반입 scene-router에 RgstPop 참조가 남았습니다." }
    [System.IO.File]::WriteAllText($routerPath, $routerText, $utf8)
    # WPF: Popup 소스만. 검증 하네스(Popup.BehaviorTests·Popup.RecoveryTests·scripts/*Tests)는 넣지 않는다.
    # 개발용 임시 SSO 서버(MockSso)와 그것을 포함한 솔루션(Popup.slnx)은 폐쇄망에 필요 없어 2026-11-03부터 제외한다.
    # 폐쇄망 빌드(build-wpf-offline.ps1)는 Popup.csproj를 직접 복원·게시한다.
    # 빌드 전 API 주소·경로 반영(set-wpf-api-target.ps1 + wpf-api-targets.json, OFFLINE_WPF_BUILD.md 3절)도 함께 넣는다(2026-12-01).
    # 폐쇄망 글꼴 서체·취소선 값 확인(list-wpf-font-faces.ps1, TODO28·62-5)도 넣는다(2026-12-03, 20261203 이후 반입부터).
    $wpf = Export-TreeBundle -Name "3-popup-frameWork" -Roots @("popup-frameWork/Popup") `
        -ExcludeDirs @("bin", "obj", "publish", ".vs") `
        -ExcludeExtensions @(".exe", ".dll", ".pdb", ".deps.json", ".runtimeconfig.json", ".cache", ".user") `
        -ExcludePatterns @() `
        -ExtraFiles @("global.json", "NuGet.config", "scripts/build-wpf-offline.ps1", "scripts/set-wpf-api-target.ps1", "scripts/wpf-api-targets.json", "scripts/list-wpf-font-faces.ps1")
    # 소스 주석 간략화(TODO14 후속): 묶음 사본만 고친다. 원본 사본·기준 파일·검증 빌드는 .offline-verify\comments-<날짜> 아래에 둔다.
    $commentReports = @()
    if (-not $KeepFullComments) {
        $node = Get-Command node -ErrorAction SilentlyContinue
        if (-not $node) { throw "주석 간략화에 Node.js가 필요합니다(-KeepFullComments로 건너뛸 수 있음)" }
        $tsModule = Join-Path $repositoryRoot "zero-rule-web\node_modules\typescript"
        if (-not (Test-Path -LiteralPath (Join-Path $tsModule "package.json"))) { throw "TypeScript 모듈 없음: $tsModule (zero-rule-web 의존성 설치 필요)" }
        if ([string]::IsNullOrWhiteSpace($NuGetBundle)) { $NuGetBundle = Join-Path $exportsRoot "20261006\6-offline-packages" }
        if (-not (Test-Path -LiteralPath $NuGetBundle)) { throw "NuGet 반입본 없음(주석 간략화 빌드 비교용): $NuGetBundle" }
        $simplifier = Join-Path $repositoryRoot "scripts\simplify-export-comments.cjs"
        $commentWork = Join-Path $repositoryRoot ".offline-verify\comments-$Date"
        if (Test-Path -LiteralPath $commentWork) { Remove-Item -LiteralPath $commentWork -Recurse -Force }
        New-Item -ItemType Directory -Force (Join-Path $commentWork "orig") | Out-Null
        # 웹 M 파일의 baseline 원본(업스트림에 이미 있던 주석은 고치지 않기 위해)
        $baselineDir = Join-Path $commentWork "baseline"
        New-Item -ItemType Directory -Force $baselineDir | Out-Null
        $modified = @(Get-Content -Encoding UTF8 (Join-Path $OutputRoot "MANIFEST-2-zero-rule-web.txt") | Where-Object { $_ -match "^M`t" } | ForEach-Object { ($_ -split "`t")[1] })
        if ($modified) {
            $baselineTar = Join-Path $commentWork "baseline.tar"
            & git -C $worktree archive --format=tar -o $baselineTar $WebBaseline -- @modified
            if ($LASTEXITCODE -ne 0) { throw "웹 baseline 파일 추출 실패" }
            & tar -xf $baselineTar -C $baselineDir
            if ($LASTEXITCODE -ne 0) { throw "웹 baseline 파일 풀기 실패" }
        }
        $keepArgs = @(); foreach ($keepPath in $CommentKeepPaths) { $keepArgs += @("--keep", $keepPath) }
        foreach ($bundle in @("2-zero-rule-web", "3-popup-frameWork")) {
            $bundlePath = Join-Path $OutputRoot $bundle
            Copy-Item -LiteralPath $bundlePath -Destination (Join-Path $commentWork "orig\$bundle") -Recurse
            $report = Join-Path $OutputRoot "COMMENTS-$bundle.txt"
            $extra = @(); if ($bundle -eq "2-zero-rule-web") { $extra = @("--baseline", $baselineDir) }
            & node $simplifier simplify --root $bundlePath --report $report --max $CommentMaxLines --ts $tsModule @keepArgs @extra
            if ($LASTEXITCODE -ne 0) { throw "주석 간략화 실패: $bundle" }
            & node $simplifier verify --orig (Join-Path $commentWork "orig\$bundle") --root $bundlePath --ts $tsModule
            if ($LASTEXITCODE -ne 0) { throw "주석 간략화 검증 실패: $bundle" }
            $commentReports += "COMMENTS-$bundle.txt"
        }
        # WPF: 원본·간략화 소스를 각각 빌드해 DLL이 같은지 확인한다(주석은 IL에 들어가지 않는다).
        # Debug는 #if 개발 전용 코드·Debug 전용 호출까지 보려고 함께 빌드하며, XAML 줄 번호 정보(BAML)는 끈다. PDB는 만들지 않는다.
        $dllHashes = @{}
        foreach ($variant in @("orig", "new")) {
            $buildRoot = Join-Path $commentWork "build-$variant"
            New-Item -ItemType Directory -Force $buildRoot | Out-Null
            Copy-Item -Path (Join-Path $NuGetBundle "*") -Destination $buildRoot -Recurse -Force
            $sourceBundle = if ($variant -eq "orig") { Join-Path $commentWork "orig\3-popup-frameWork" } else { Join-Path $OutputRoot "3-popup-frameWork" }
            Copy-Item -Path (Join-Path $sourceBundle "*") -Destination $buildRoot -Recurse -Force
            $project = Join-Path $buildRoot "popup-frameWork\Popup\Popup.csproj"
            foreach ($configuration in @("Release", "Debug")) {
                & dotnet build $project -c $configuration -p:DebugType=none -p:XamlDebuggingInformation=false -nologo -v q | Out-Null
                if ($LASTEXITCODE -ne 0) { throw "주석 비교 빌드 실패: $variant $configuration" }
                $dll = Get-ChildItem -LiteralPath (Join-Path $buildRoot "popup-frameWork\Popup\bin\$configuration") -Recurse -Filter "popupSample.dll" | Select-Object -First 1
                $dllHashes["$variant-$configuration"] = (Get-FileHash -LiteralPath $dll.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        }
        foreach ($configuration in @("Release", "Debug")) {
            if ($dllHashes["orig-$configuration"] -ne $dllHashes["new-$configuration"]) { throw "주석 간략화 후 WPF $configuration DLL이 다릅니다" }
            Write-Host "[comments] WPF $configuration DLL 동일 $($dllHashes["new-$configuration"].Substring(0, 12))"
        }
    }
    else { Write-Host "[comments] 간략화하지 않음(-KeepFullComments)" }
    # 문서: docs/interfaces/OLD는 Git 제외 로컬 보관, AGENTS.md는 개발 저장소 작업 규칙이라 넣지 않는다.
    $docRoots = @("docs", "api")
    if ($IncludeDb) { $docRoots = @("docs", "db", "api") } else { Write-Host "[4-docs] db 넣지 않음(-IncludeDb 없음)" }
    $docs = Export-TreeBundle -Name "4-docs" -Roots $docRoots -ExcludeDirs @("OLD") -ExcludeExtensions @() -ExcludePatterns @() `
        -ExtraFiles (@("README.md", "OFFLINE_WPF_BUILD.md", "version-history/CHANGELOG.md", "popup-frameWork/README.md") + $(if ($IncludeDb) { @() } else { $DbFiles }))
    if ($UseWorkingChangelog) {
        # 반입본 생성 기록을 적은 최신 변경 이력으로 교체(커밋 전 기록용)
        Copy-Item -LiteralPath (Join-Path $repositoryRoot "version-history\CHANGELOG.md") -Destination (Join-Path $OutputRoot "4-docs\version-history\CHANGELOG.md") -Force
    }
    # 선택: 관리자 웹 npm 오프라인 반입(폐쇄망에 사내 npm 저장소가 없어 node_modules 폴더 복사본을 반입)
    $npmCount = 0
    if (-not [string]::IsNullOrWhiteSpace($NpmBundleDir)) {
        $npmSource = (Resolve-Path -LiteralPath $NpmBundleDir).Path
        $pnpmOnly = @("pnpm-store-v3.tgz", "install-pnpm-store.ps1", "package.json", "pnpm-lock.yaml", "collect-workspace-manifest.ps1")
        $required = @("README-NPM.md", "PACKAGES.txt", "node_modules-ckeditor.tgz", "NODE-MODULES.txt", "copy-node-modules.cjs")
        if ($IncludePnpmStore) { $required += $pnpmOnly }
        foreach ($file in $required) {
            if (-not (Test-Path -LiteralPath (Join-Path $npmSource $file) -PathType Leaf)) { throw "npm 묶음 파일 없음: $file (scripts/prepare-offline-npm.cjs로 생성)" }
        }
        $npmTarget = Join-Path $OutputRoot "5-npm-ckeditor"
        New-Item -ItemType Directory -Force -Path $npmTarget | Out-Null
        Get-ChildItem -LiteralPath $npmSource -File | Where-Object { $IncludePnpmStore -or ($pnpmOnly -notcontains $_.Name) } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $npmTarget -Force }
        $npmKind = if ($IncludePnpmStore) { "node_modules 폴더 복사본 + pnpm store v3" } else { "node_modules 폴더 복사본" }
        $npmManifest = @("# 5-npm-ckeditor: 관리자 웹 npm 오프라인 반입($npmKind). S=묶음 파일")
        Get-ChildItem -LiteralPath $npmTarget -Recurse -File | Sort-Object FullName | ForEach-Object { $npmManifest += "S`t$($_.FullName.Substring($npmTarget.Length + 1).Replace('\', '/'))" }
        $npmManifest | Set-Content -Encoding UTF8 (Join-Path $OutputRoot "MANIFEST-5-npm-ckeditor.txt")
        $npmCount = @(Get-Content -Encoding UTF8 (Join-Path $npmTarget "PACKAGES.txt") | Where-Object { $_.Trim() }).Count
        Write-Host "[5-npm-ckeditor] npm 패키지 $npmCount"
        # 반입 후 정리 스크립트와 남길 CKEditor 목록(이 묶음의 CKEditor 계열 패키지 이름@버전). 반입 루트에 둔다.
        Copy-Item -LiteralPath (Join-Path $repositoryRoot "scripts\offline-import\cleanup-after-import.ps1") -Destination (Join-Path $OutputRoot "cleanup-after-import.ps1") -Force
        $keepLines = @(Get-Content -Encoding UTF8 (Join-Path $npmTarget "PACKAGES.txt") | ForEach-Object { ($_ -split "`t")[0] } | Where-Object { $_ -match 'ckeditor' })
        (@("# 남길 CKEditor 패키지(이름@버전). cleanup-after-import.ps1이 이 목록에 없는 CKEditor 계열 패키지를 지운다.") + $keepLines) | Set-Content -Encoding UTF8 (Join-Path $OutputRoot "CKEDITOR-KEEP.txt")
        Write-Host "[cleanup] 남길 CKEditor $($keepLines.Count)"
    }
    if ($IncludeDevDependencies) {
        $null = Export-TreeBundle -Name "6-offline-packages" -Roots @("offline-packages", "offline-sdk") -ExcludeDirs @() -ExcludeExtensions @() -ExcludePatterns @() `
            -ExtraFiles @("global.json", "NuGet.config", "scripts/prepare-offline-packages.ps1", "scripts/build-wpf-offline.ps1", "OFFLINE_WPF_BUILD.md")
    }

    # 선택: 폐쇄망 Git for Windows 설치 파일(기존 소스·WPF 산출 방식과 분리)
    $gitInstallerName = "Git-2.56.0.4-64-bit.exe"
    $gitInstallerHash = "4961a4a8cc778d8b6e00a5819e5fe4d078b754555aff7aedc2d77a5d74c2de80"
    $gitInstallerIncluded = $false
    if (-not [string]::IsNullOrWhiteSpace($GitInstallerPath)) {
        if (-not (Test-Path -LiteralPath $GitInstallerPath -PathType Leaf)) { throw "Git 설치 파일 없음: $GitInstallerPath" }
        if ([IO.Path]::GetFileName($GitInstallerPath) -ne $gitInstallerName) { throw "Git 설치 파일명 불일치 (필요: $gitInstallerName)" }
        $actualHash = (Get-FileHash -LiteralPath $GitInstallerPath -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actualHash -ne $gitInstallerHash) { throw "Git 설치 파일 SHA256 불일치: $actualHash" }
        Copy-Item -LiteralPath $GitInstallerPath -Destination (Join-Path $OutputRoot $gitInstallerName) -Force
        $gitInstallerIncluded = $true
        Write-Host "[Git for Windows] $gitInstallerName SHA256 verified"
    }

    # 삭제 목록: 누적(기준 반입본 이후) + 직전 반입본 이후 생겼다가 지워진 파일(누적 diff에 안 잡힘)
    $deleteName = "DELETE-SINCE-$DeleteBaselineName.txt"
    $deleteScope = @("popup-frameWork", "zero-rule-web", "docs", "api")
    if ($IncludeServer) { $deleteScope += "zero-rule-server" }
    if ($IncludeDb) { $deleteScope += "db" }
    $cumulative = @(& git -C $worktree -c core.quotepath=false diff --no-renames --name-only --diff-filter=D $DeleteBaseline HEAD -- $deleteScope)
    $deleteLines = @("# $DeleteBaselineName ($DeleteBaseline) 이후 삭제 파일(누적). 기존 반입 소스에 있으면 삭제.") + $cumulative
    $sincePrevious = @()
    if ($PreviousCommit) {
        $sincePrevious = @(& git -C $worktree -c core.quotepath=false diff --no-renames --name-only --diff-filter=D $PreviousCommit HEAD -- $deleteScope)
        $extra = @($sincePrevious | Where-Object { $cumulative -notcontains $_ })
        if ($extra) {
            $deleteLines += ""
            $deleteLines += "# $PreviousExport ($PreviousCommit) 이후 삭제 파일 중 위 누적 목록에 없는 것($DeleteBaselineName 뒤에 생겼다가 지워짐). $PreviousExport 반입 상태라면 삭제."
            $deleteLines += $extra
        }
    }
    # 반입하지 않게 된 개발용 파일(저장소에는 남아 있어 git diff 삭제로 잡히지 않음): 임시 SSO 서버 MockSso와 이를 포함한 Popup.slnx.
    # 이전 반입본에 들어갔던 파일만 적는다(개인 launchSettings.json은 반입한 적 없음).
    $retired = @(& git -C $worktree -c core.quotepath=false ls-files -- "popup-frameWork/MockSso" "popup-frameWork/Popup.slnx" |
        Where-Object { $_ -notlike "*/Properties/launchSettings.json" -and $cumulative -notcontains $_ })
    if ($retired) {
        $deleteLines += ""
        $deleteLines += "# 2026-11-03부터 반입하지 않는 개발용 파일(임시 SSO 서버 MockSso, 이를 포함한 Popup.slnx). 이전 반입분이 있으면 삭제."
        $deleteLines += $retired
    }
    # 프로토타입 등록 화면: 저장소에는 유지하고 폐쇄망에서만 뺀다(git diff 삭제로 잡히지 않아 ls-files로 적는다).
    $protoOnly = @(& git -C $worktree -c core.quotepath=false ls-files -- "zero-rule-web/main/src/features/RgstPop" | Where-Object { $cumulative -notcontains $_ })
    if ($protoOnly) {
        $deleteLines += ""
        $deleteLines += "# 2026-11-04부터 반입하지 않는 프로토타입 등록 화면(features/RgstPop). 폐쇄망 실제 등록 화면으로 대체. 이전 반입분이 있으면 삭제."
        $deleteLines += $protoOnly
    }
    $deleteLines | Set-Content -Encoding UTF8 (Join-Path $OutputRoot $deleteName)

    # 묶음별 패치노트(선택): <PatchNotesDir>\README-PATCH-<묶음>.md → 묶음 루트
    $bundles = @("2-zero-rule-web", "3-popup-frameWork", "4-docs")
    if ($IncludeServer) { $bundles = @("1-zero-rule-server") + $bundles }
    if ($npmCount -gt 0) { $bundles += "5-npm-ckeditor" }
    if ($PatchNotesDir) {
        foreach ($bundle in $bundles) {
            $note = Join-Path $PatchNotesDir "README-PATCH-$bundle.md"
            if (Test-Path -LiteralPath $note) { Copy-Item -LiteralPath $note -Destination (Join-Path $OutputRoot $bundle) }
        }
    }

    # 개인 PC 절대경로 누출 검사(코드·설정 파일)
    # -LiteralPath에서는 -Include가 적용되지 않아 확장자로 거른다. 문서·변경 이력은 과거 경로를 기록으로 담고 있어 검사하지 않는다.
    $codeExtensions = @(".cs", ".xaml", ".json", ".yml", ".yaml", ".properties", ".ps1", ".java", ".ts", ".tsx", ".xml")
    $leak = @(Get-ChildItem -LiteralPath $OutputRoot -Recurse -File | Where-Object { $codeExtensions -contains $_.Extension.ToLowerInvariant() } |
        Select-String -Pattern 'D:\\work|C:\\Users\\Administrator|D:/work' -List)
    if ($leak) { throw "개인 PC 절대경로 포함: $($leak.Path -join ', ')" }

    # README-IMPORT.md
    $npmRow = ""
    $npmStep = ""
    $npmCleanup = ""
    if ($npmCount -gt 0) {
        # prepare-offline-npm.cjs --include-next로 만든 묶음이면 Next.js 포함을 표시
        $npmNextLine = @(Get-Content -Encoding UTF8 (Join-Path $npmTarget "PACKAGES.txt") | Where-Object { $_ -match '^next@' }) | Select-Object -First 1
        $npmNext = ""
        $npmNextMove = ""
        if ($npmNextLine) {
            $npmNext = "·Next.js $((($npmNextLine -split "`t")[0]) -replace '^next@', '')(SWC Windows x64·Linux x64 glibc)"
            $npmNextMove = "와 next·@next/swc-*·@next/env·@next/eslint-plugin-next"
        }
        $npmRow = "| 5-npm-ckeditor.tar | 관리자 웹 npm 오프라인 반입($npmKind) — CKEditor 5 49.0.1·React 래퍼 12.0.0$($npmNext)과 의존 패키지 $npmCount 개 | 2-zero-rule-web 반영 후 5-npm-ckeditor의 copy-node-modules.cjs(node_modules-ckeditor.tgz) 실행(README-NPM.md) |`n"
        $npmCleanup = "7. 정리(선택이지만 권장): 반입본을 푼 폴더에서 ``.\cleanup-after-import.ps1 -Root <폐쇄망 최상위>``로 미리보기한 뒤 ``-Apply``로 실행한다. 1-*·8-dev\backend(서버), 2-*·8-dev\front(웹), 3-*(WPF, 3-csAgent)를 자동으로 찾아 $deleteName 의 파일을 모든 위치에서 지우고, 49.0.1 세트(CKEDITOR-KEEP.txt)가 아닌 이전 CKEditor를 웹 위치의 node_modules와 pnpm store에서 지운다. 미리보기 맨 위에 찾은 위치가 나오니 먼저 확인한다.`n"
        # 폐쇄망 front_end는 pnpm install 없이 node_modules 폴더를 복사해 쓴다 → copy-node-modules.cjs가 기본 절차
        $npmStep = "   - 관리자 웹: 2-zero-rule-web 반영 후 5-npm-ckeditor.tar를 풀고 ``node copy-node-modules.cjs --web-root <front_end 경로>``로 미리보기 후 ``--apply``(이전 CKEditor$($npmNextMove)는 루트·main·sub/*에서 백업 폴더로 이동, ``--rollback <백업 폴더>``로 되돌리기). 같은 버전 세트를 이미 반영했다면 건너뛴다.`n"
        if ($IncludePnpmStore) {
            $npmRow = $npmRow.Replace("copy-node-modules.cjs(node_modules-ckeditor.tgz) 실행(README-NPM.md) |", "copy-node-modules.cjs(node_modules-ckeditor.tgz) 실행, pnpm 설치 환경은 install-pnpm-store.ps1 실행(README-NPM.md) |")
            $npmStep += "     pnpm으로 설치하는 환경이면 대신 ``.\install-pnpm-store.ps1 -WebRoot <zero-rule-web 경로>``(pnpm store 추가 + ``pnpm install --offline``). 두 방법 중 하나만 쓴다.`n"
        }
    }
    $gitReadme = "Git for Windows 설치 파일 미동봉. 필요하면 -GitInstallerPath로 공식 x64 설치 파일을 지정하여 재생성."
    if ($gitInstallerIncluded) {
        $gitReadme = "Git for Windows 2.56.0.windows.4 (x64): $gitInstallerName 동봉. 압축 해제 후 폐쇄망 PC에서 실행. SHA256: $gitInstallerHash"
    }
    $notes = "(변경 요약 미작성 — -NotesFile로 직전 반입본 이후 변경·DB 적용 순서·호환성을 넣는다)"
    if ($NotesFile) { $notes = (Get-Content -Encoding UTF8 -Raw $NotesFile).TrimEnd() }
    $previousText = "직전 반입본 없음"
    $previousDeletes = ""
    $commentNote = "소스 주석: 개발 원본 그대로(-KeepFullComments)."
    if (-not $KeepFullComments) {
        $commentNote = "소스 주석: 2-zero-rule-web·3-popup-frameWork의 .cs·.xaml·.ts·.tsx는 반입용으로 주석 덩어리마다 기능 설명 1~$($CommentMaxLines)줄만 남겼다(코드·설정·빌드 결과 동일 확인, 목록 COMMENTS-*.txt). 상세 설계 근거·이력은 개발 저장소 원본과 4-docs 문서에 있다. 인계 샘플($($CommentKeepPaths -join ', '))과 웹 baseline에 원래 있던 주석은 고치지 않았다."
    }
    $gitHistoryNote = "Git 이력 번들(9-git-history)은 2026-12-02부터 만들지 않는다. 폐쇄망 웹·WPF Git 폴더는 폐쇄망 로컬 수정본을 기준으로 이어 간다 — 반입 TAR를 별도 폴더에 풀어 MANIFEST·diff로 비교해 바뀐 부분만 반영하고, 폐쇄망에서 고친 내용은 유지한 채 폐쇄망 Git에 커밋한다(통째 덮어쓰기 금지)."
    $serverRow = "| (서버) | 넣지 않음 — 서버·DB는 폐쇄망 구조가 달라 요청 시에만 반입. 필요하면 이전 반입본에서 복원 | - |`n"
    if ($server) {
        $serverRow = "| 1-zero-rule-server.tar | 서버 팝업 관련 신규(A $($server.A))·수정(M $($server.M))·삭제(D $($server.D)) (baseline $ServerBaseline) | MANIFEST의 A는 추가, M은 폐쇄망 기존 파일과 비교 후 반영, D는 삭제 |`n"
    }
    $docsLabel = "docs·api 예제·README·변경 이력(db 스크립트 미포함)"
    $dbStep = "4. DB 스크립트는 이번 반입에 넣지 않았다(요청 시에만 반입)."
    if ($IncludeDb) {
        $docsLabel = "docs·db/oracle·api 예제·README·변경 이력"
        $dbStep = "4. DB 스크립트는 4-docs의 db/oracle/README.md 순서로 적용한다."
    }
    elseif ($DbFiles.Count -gt 0) {
        $docsLabel = "docs·api 예제·README·변경 이력 + 폐쇄망용 DB 스크립트 $($DbFiles.Count)개"
        $dbStep = "4. DB 스크립트는 폐쇄망용으로 맞춘 다음 파일만 넣었다(4-docs 아래 같은 경로). 각 파일 머리 주석의 확인 사항을 보고 순서대로 실행한다: " + (($DbFiles | ForEach-Object { '`' + $_ + '`' }) -join ', ') + "."
    }
    if ($PreviousExport) {
        $previousText = "직전 반입본 $PreviousExport($PreviousCommit)"
        $previousDeletes = " $PreviousExport 이후 새로 삭제할 파일 $($sincePrevious.Count)개."
    }
    @"
# 폐쇄망 반입 패키지 — $Date

기준 커밋: $head (main, 깨끗한 worktree에서 생성 — 작업 트리의 미커밋 변경 미포함). 서버 baseline $ServerBaseline, 웹 baseline $WebBaseline. $previousText.

| 묶음 | 내용 | 반입 |
|---|---|---|
$($serverRow)| 2-zero-rule-web.tar | 관리자 웹 팝업 기능 신규(A $($web.A))·수정(M $($web.M))·삭제(D $($web.D)) (baseline $WebBaseline). 프로토타입 features/RgstPop·/rgst-pop 경로 제외 | 위와 같음. package.json·pnpm-lock.yaml이 바뀌었으면 폐쇄망 node_modules 버전 확인 |
| 3-popup-frameWork.tar | WPF 소스 $wpf 파일, 오프라인 빌드 스크립트 | 폐쇄망 로컬 수정본 기준으로 diff 비교 후 반영(폐쇄망에서 고친 부분 유지, 통째 덮어쓰기 금지). MockSso·Popup.slnx는 반입하지 않으며 이전 반입분은 DELETE 목록으로 삭제. EXE/DLL/PDB/bin/obj/publish·검증 하네스·개인 launchSettings 제외 |
| 4-docs.tar | $docsLabel $docs 파일 | 계약 문서 확인 |
$($npmRow)
$commentNote

$gitHistoryNote

삭제: $deleteName(누적 $($cumulative.Count)개).$previousDeletes

## 이번 변경

$notes

## Git 설치 파일

$gitReadme

## 반입 절차

1. ``tar -xzf $Date.tgz`` 후 SHA256SUMS.txt로 TAR 체크섬을 확인한다.
2. 1(있을 때)·2·4 TAR을 반입 루트에 풀고 MANIFEST와 $deleteName 에 따라 병합·삭제한다.
$($npmStep)3. NuGet·SDK(20261006의 6-offline-packages)를 먼저 반입 루트에 푼 다음, 3-popup-frameWork.tar는 별도 폴더에 풀어 폐쇄망 WPF 폴더와 비교해 반영한다(scripts/build-wpf-offline.ps1은 3-popup-frameWork의 것이 남아야 한다).
$dbStep
5. 서버(1-zero-rule-server를 넣었을 때): custom.wpf-popup.dev-user-header는 운영 프로파일에서 false, custom.wpf-auth-prototype.enabled는 로컬 전용, custom.wpf-client 버전 값은 반입 WPF 버전과 맞춘다.
6. WPF: appsettings.json의 BaseUrl·Auth.SsoUrl을 폐쇄망 주소로(BaseUrl은 컨텍스트 경로까지, /p 제외. Auth.LoginPath=/p/api/auth/sso/login), DevUserId는 비운다. Popup/Properties/launchSettings.json은 개발용 POPUP_DEV_USER_ID를 담고 있어 폐쇄망 실행 설정과 맞춰 조정한다. scripts/build-wpf-offline.ps1(폴더형) 또는 -SingleFile로 빌드한다. WebView2 Runtime은 대상 PC에 별도 설치.
$($npmCleanup)
SOURCE-SHA256SUMS.txt는 반입 소스 파일별, SHA256SUMS.txt는 개별 TAR, $Date.tgz.sha256은 통합 TGZ 체크섬이다.
"@ | Set-Content -Encoding UTF8 (Join-Path $OutputRoot "README-IMPORT.md")

    # TAR·체크섬·TGZ
    $sums = @()
    foreach ($bundle in $bundles) {
        $bundlePath = Join-Path $OutputRoot $bundle
        $tarPath = Join-Path $OutputRoot "$bundle.tar"
        & tar -cf $tarPath -C $bundlePath .
        if ($LASTEXITCODE -ne 0) { throw "tar 실패: $bundle" }
        [Console]::OutputEncoding = $cp949
        $listed = @(& tar -tf $tarPath)
        [Console]::OutputEncoding = $utf8
        $entries = @($listed | Where-Object { -not $_.EndsWith('/') } | ForEach-Object { $_.Substring(2) })
        $files = @(Get-ChildItem -LiteralPath $bundlePath -Recurse -File)
        if ($entries.Count -ne $files.Count) { throw "TAR 파일 수 불일치: $bundle ($($entries.Count) / $($files.Count))" }
        foreach ($file in $files) {
            $relative = $file.FullName.Substring($bundlePath.Length + 1).Replace('\', '/')
            if ($entries -notcontains $relative) { throw "TAR 누락: $bundle $relative" }
        }
        if ($entries -match '(^|/)(bin|obj|publish|build|node_modules|\.next|Popup\.BehaviorTests|Popup\.RecoveryTests|popup-videos|MockSso|features/RgstPop)/|\.(exe|dll|pdb|class)$|Popup\.slnx$') {
            throw "제외 대상 포함: $bundle"
        }
        $sums += "$((Get-FileHash -LiteralPath $tarPath -Algorithm SHA256).Hash.ToLower())  $bundle.tar"
        Write-Host "$bundle.tar : $($files.Count) files verified"
    }
    $sums | Set-Content -Encoding ASCII (Join-Path $OutputRoot "SHA256SUMS.txt")
    $sourceSums = foreach ($bundle in $bundles) {
        Get-ChildItem -LiteralPath (Join-Path $OutputRoot $bundle) -Recurse -File | Sort-Object FullName | ForEach-Object {
            "$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLower())  $($_.FullName.Substring($OutputRoot.Length + 1).Replace('\', '/'))"
        }
    }
    $sourceSums | Set-Content -Encoding UTF8 (Join-Path $OutputRoot "SOURCE-SHA256SUMS.txt")

    $payload = @("README-IMPORT.md", "SHA256SUMS.txt", "SOURCE-SHA256SUMS.txt", $deleteName) + $commentReports
    if ($npmCount -gt 0) {
        foreach ($extra in @("cleanup-after-import.ps1", "CKEDITOR-KEEP.txt")) {
            $sums += "$((Get-FileHash -LiteralPath (Join-Path $OutputRoot $extra) -Algorithm SHA256).Hash.ToLower())  $extra"
            $payload += $extra
        }
        $sums | Set-Content -Encoding ASCII (Join-Path $OutputRoot "SHA256SUMS.txt")
    }
    foreach ($bundle in $bundles) { $payload += "$bundle.tar"; $payload += "MANIFEST-$bundle.txt" }
    if ($gitInstallerIncluded) {
        $sums += "$gitInstallerHash  $gitInstallerName"
        $sums | Set-Content -Encoding ASCII (Join-Path $OutputRoot "SHA256SUMS.txt")
        $payload += $gitInstallerName
    }
    $tgz = Join-Path $OutputRoot "$Date.tgz"
    & tar -czf $tgz -C $OutputRoot @payload
    if ($LASTEXITCODE -ne 0) { throw "tgz 실패" }
    if (@(& tar -tzf $tgz).Count -ne $payload.Count) { throw "TGZ 항목 수 불일치" }
    $tgzHash = (Get-FileHash -LiteralPath $tgz -Algorithm SHA256).Hash.ToLower()
    "$tgzHash  $Date.tgz" | Set-Content -Encoding ASCII (Join-Path $OutputRoot "$Date.tgz.sha256")

    # TGZ를 풀어 TAR 체크섬 대조
    $check = Join-Path $repositoryRoot ".offline-verify\tgz-check-$Date"
    if (Test-Path -LiteralPath $check) { Remove-Item -LiteralPath $check -Recurse -Force }
    New-Item -ItemType Directory -Path $check | Out-Null
    & tar -xzf $tgz -C $check
    foreach ($line in $sums) {
        $parts = $line -split '  '
        if ((Get-FileHash -LiteralPath (Join-Path $check $parts[1]) -Algorithm SHA256).Hash.ToLower() -ne $parts[0]) { throw "TGZ 안 TAR 체크섬 불일치: $($parts[1])" }
    }
    if ($gitInstallerIncluded) {
        $extractedGit = Join-Path $check $gitInstallerName
        if (-not (Test-Path -LiteralPath $extractedGit -PathType Leaf)) { throw "TGZ 안 Git 설치 파일 누락" }
        if ((Get-FileHash -LiteralPath $extractedGit -Algorithm SHA256).Hash.ToLowerInvariant() -ne $gitInstallerHash) { throw "TGZ 안 Git 설치 파일 SHA256 불일치" }
    }
    Remove-Item -LiteralPath $check -Recurse -Force

    # 선택: 반입 소스 + NuGet 반입본만으로 외부 feed 없이 WPF 빌드
    if ($VerifyBuild) {
        if ([string]::IsNullOrWhiteSpace($NuGetBundle)) { $NuGetBundle = Join-Path $exportsRoot "20261006\6-offline-packages" }
        if (-not (Test-Path -LiteralPath $NuGetBundle)) { throw "NuGet 반입본 없음: $NuGetBundle" }
        $verify = Join-Path $repositoryRoot (".offline-verify\package-$Date-" + (Get-Date -Format "HHmmss"))
        New-Item -ItemType Directory -Path $verify -Force | Out-Null
        Copy-Item -Path (Join-Path $NuGetBundle "*") -Destination $verify -Recurse -Force
        Copy-Item -Path (Join-Path $OutputRoot "3-popup-frameWork\*") -Destination $verify -Recurse -Force
        & (Join-Path $verify "scripts\build-wpf-offline.ps1")
        if (-not (Test-Path -LiteralPath (Join-Path $verify "popup-frameWork\publish\win-x64\popupSample.exe"))) { throw "폴더형 publish 실패" }
        & (Join-Path $verify "scripts\build-wpf-offline.ps1") -SingleFile
        $single = @(Get-ChildItem -LiteralPath (Join-Path $verify "popup-frameWork\publish\win-x64-single") -File)
        if ($single.Count -ne 1 -or $single[0].Name -ne "popupSample.exe") { throw "단일 EXE publish 결과: $($single.Name -join ', ')" }
        Write-Host "VERIFY_BUILD ok: $verify (single $($single[0].Length) bytes)"
    }

    Write-Host "TGZ SHA256: $tgzHash"
    Write-Host "Done: $OutputRoot (커밋 $head)"
}
finally {
    $ErrorActionPreference = "Continue"
    & git worktree remove --force $worktree 2>&1 | Out-Null
    & git worktree prune 2>&1 | Out-Null
}
