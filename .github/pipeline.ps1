param(
    [Parameter(Mandatory)]
    [ValidateSet('Restore','Build','Test','Summary','Publish')]
    [string]$Task
)

$ErrorActionPreference = 'Stop'
if (!$env:RUNNER_TEMP) { throw 'Set RUNNER_TEMP to an isolated build directory.' }
Set-Location (Split-Path $PSScriptRoot -Parent)
$results = Join-Path $env:RUNNER_TEMP 'TestResults'
$trx = Join-Path $results 'unit.trx'

if ($Task -eq 'Summary') {
    $branch = if ($env:GITHUB_HEAD_REF) { $env:GITHUB_HEAD_REF } else { $env:GITHUB_REF_NAME }
    $lines = @('## WebBanSach CI', "- SHA: $env:GITHUB_SHA", "- Branch: $([Net.WebUtility]::HtmlEncode($branch))", "- Release + Razor: $env:BUILD_STATUS")
    if (Test-Path $trx) {
        $run = ([xml](Get-Content $trx -Raw)).TestRun
        $c = $run.ResultSummary.Counters
        $lines += @('', '| Total | Passed | Failed | Skipped |', '|---|---|---|---|',
                    "| $($c.total) | $($c.passed) | $($c.failed) | $($c.notExecuted) |")
        if ($run.Times.start -and $run.Times.finish) {
            $time = [DateTimeOffset]::Parse($run.Times.finish) - [DateTimeOffset]::Parse($run.Times.start)
            $lines += "Test time: $time"
        }
    } else { $lines += '- Test results unavailable (no TRX).' }
    Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value $lines
    return
}

$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\MSBuild.exe'
$vstest = Join-Path $vs 'Common7\IDE\Extensions\TestPlatform\vstest.console.exe'
$sln = '.\webstie_BanSach\webstie_BanSach.sln'
$web = 'webstie_BanSach'
$dir = 'webstie_BanSach.Tests\bin\Release\net481'
$dll = Join-Path $dir 'webstie_BanSach.Tests.dll'

function Require-Files($base, $files) {
    foreach ($file in $files) {
        if (!(Test-Path -LiteralPath (Join-Path $base $file) -PathType Leaf)) { throw "Missing $file" }
    }
}

if ($Task -eq 'Restore') {
    $pack = Join-Path "${env:ProgramFiles(x86)}" 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8.1'
    Require-Files $pack @('mscorlib.dll','System.Data.Linq.dll')
    foreach ($tool in $msbuild,$vstest) { if (!(Test-Path $tool)) { throw "Missing $tool" } }
    # Use the NuGet targets bundled with Visual Studio for both package formats.
    & $msbuild $sln /t:Restore /p:RestorePackagesConfig=true /p:Configuration=Release /v:minimal /nologo
    exit $LASTEXITCODE
}

if ($Task -eq 'Test') {
    $dir = (Resolve-Path $dir).Path
    $dll = (Resolve-Path $dll).Path
    if (Test-Path $trx) { throw 'Use a fresh RUNNER_TEMP to prevent stale results.' }
    $list = & $vstest $dll "/TestAdapterPath:$dir" /ListTests
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    $count = @($list | Where-Object { $_ -match '^\s*webstie_BanSach\.Tests\.' }).Count
    Write-Host "Discovered $count"
    if (!$count) { throw 'No tests discovered' }
    & $vstest $dll "/TestAdapterPath:$dir" "/ResultsDirectory:$results" "/Logger:trx;LogFileName=unit.trx" '/Logger:console;verbosity=quiet'
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    $trx = [xml](Get-Content $trx -Raw)
    $c = $trx.TestRun.ResultSummary.Counters
    if ([int]$c.total -ne $count -or [int]$c.passed -ne $count) { throw 'Missing, failed or skipped tests' }
    return
}

$required = @('bin\webstie_BanSach.dll','bin\System.Web.Mvc.dll','bin\roslyn\csc.exe',
              'Global.asax','Web.config','Views\Web.config','Views\Home\Index.cshtml')
if ($Task -eq 'Build') {
    & $msbuild $sln /t:Build /p:Configuration=Release /m /v:minimal /nologo
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    Require-Files $web $required
    Require-Files $dir @('webstie_BanSach.Tests.dll','xunit.core.dll','Moq.dll','xunit.runner.visualstudio.testadapter.dll')
    $razor = New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP 'razor')
    Copy-Item "$web\bin","$web\Views","$web\Global.asax","$web\Web.config" -Destination $razor.FullName -Recurse
    Set-Content "$razor\ConnectionStrings.local.config" '<connectionStrings><clear /></connectionStrings>'
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\aspnet_compiler.exe" -v / -p $razor.FullName -nologo
    exit $LASTEXITCODE
}

$publish = Join-Path $env:RUNNER_TEMP 'wpp'
$site = Join-Path $env:RUNNER_TEMP 'website'
if ((Test-Path $publish) -or (Test-Path $site)) { throw 'Publish directories must be new.' }
& $msbuild webstie_BanSach\webstie_BanSach.csproj '/t:Build;WebPublish' /p:Configuration=Release /p:WebPublishMethod=FileSystem "/p:PublishUrl=$publish" /v:minimal /nologo
if ($LASTEXITCODE) { exit $LASTEXITCODE }

# The legacy project omits a tracked book cover. Keep the supplement explicit.
$cover = 'Content\covers\00000000000001.jpg'
if (!(Test-Path "$publish\$cover") -and (Test-Path "$web\$cover")) {
    Copy-Item -LiteralPath "$web\$cover" -Destination "$publish\$cover"
}
# Only copy runtime files from WPP. Exclude App_Data, DBML, local settings and debug symbols.
$allowed = '^(Global\.asax|favicon\.ico|Web\.config|Views\\(Web\.config|.+\.cshtml)|Content\\.+\.(css|jpg|png|woff2?)|Scripts\\.+\.js|bin\\[^\\]+\.dll|bin\\roslyn\\.+\.(dll|exe|exe\.config|rsp|targets))$'
foreach ($file in Get-ChildItem $publish -File -Recurse) {
    $relative = [IO.Path]::GetRelativePath($publish, $file.FullName)
    if ($relative -notmatch $allowed) { continue }
    if ($relative -match '(^|\\)(\.|obj\\|.*\.Tests\.dll$|uploads?\\)') { throw "Unexpected path $relative" }
    $dest = Join-Path $site $relative
    [IO.Directory]::CreateDirectory((Split-Path $dest)) | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $dest
}
Require-Files $site ($required + @('Content\Site.css','Scripts\jquery-3.7.0.min.js'))
foreach ($folder in 'Views','Content','Scripts') {
    foreach ($file in Get-ChildItem "$web\$folder" -Recurse -File) {
        $relative = [IO.Path]::GetRelativePath((Resolve-Path $web).Path, $file.FullName)
        if ($relative -match $allowed -and $relative -notmatch '(\.intellisense|-vsdoc)\.js$') {
            Require-Files $site @($relative)
        }
    }
}
$config = ([xml](Get-Content "$site\Web.config" -Raw)).configuration
if ($config.connectionStrings.configSource -ne 'ConnectionStrings.local.config' -or
    $config.'system.web'.compilation.debug -eq 'true' -or $config.'system.net'.mailSettings) {
    throw 'Unexpected Release configuration.'
}
foreach ($file in Get-ChildItem $site -Recurse -Filter '*.config') {
    if (Select-String -LiteralPath $file.FullName -Quiet -Pattern '(?i)\b(password|pwd|connectionString|smtp|privateKey|machineKey|apiKey|secret|token)\s*=|<smtp\b|<machineKey\b|key="[^"]*(password|smtp|secret|token|key)"') {
        throw "Check sensitive settings in $($file.Name)"
    }
}
Write-Host "Verified $(@(Get-ChildItem $site -Recurse -File).Count) website files."
