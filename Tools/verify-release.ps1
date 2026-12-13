param(
    [Parameter(Mandatory = $true)]
    [string]$UnityPath
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$UnityPath = (Resolve-Path $UnityPath).Path
if ([System.IO.Path]::GetFileName($UnityPath) -ne 'Unity.exe') {
    throw 'UnityPath must point to Unity.exe.'
}

$results = Join-Path $root 'ValidationResults'
New-Item -ItemType Directory -Path $results -Force | Out-Null
$steps = @()
function Complete-Step([string]$name) {
    $script:steps += $name
    Write-Output "PASS $name"
}

& (Join-Path $root 'Tools\validate-five-times.ps1')
Complete-Step 'Five offline validation rounds'

& (Join-Path $root 'Tools\run-unity-tests.ps1') -UnityPath $UnityPath
Complete-Step 'Native EditMode and PlayMode tests'

$buildLog = Join-Path $results 'release-build.log'
$arguments = @('-batchmode', '-projectPath', $root, '-executeMethod', 'FpsPractice.EditorTools.ProjectBuildPipeline.BuildWindows64', '-quit', '-logFile', $buildLog)
$process = Start-Process -FilePath $UnityPath -ArgumentList $arguments -Wait -PassThru -NoNewWindow
if ($process.ExitCode -ne 0) { throw "Unity build failed with exit code $($process.ExitCode). See $buildLog" }
Complete-Step 'Windows x64 build'

$exe = Join-Path $root 'Build\FPS_Practice_Demo\FPS_Practice_Demo.exe'
$buildInfoPath = Join-Path $root 'Build\FPS_Practice_Demo\BUILD_INFO.json'
if (-not (Test-Path $exe -PathType Leaf)) { throw "Build executable is missing: $exe" }
if (-not (Test-Path $buildInfoPath -PathType Leaf)) { throw "Build metadata is missing: $buildInfoPath" }
$buildInfo = Get-Content $buildInfoPath -Raw | ConvertFrom-Json
Complete-Step "Build metadata (Unity $($buildInfo.unityVersion), version $($buildInfo.version), scenes $($buildInfo.sceneCount))"

$smokeLog = Join-Path $results 'release-standalone-smoke.log'
$smoke = Start-Process -FilePath $exe -ArgumentList @('-batchmode', '-nographics', '-logFile', $smokeLog) -PassThru -NoNewWindow
$finished = $smoke.WaitForExit(8000)
if (-not $finished) {
    Stop-Process -Id $smoke.Id -Force
}
elseif ($smoke.ExitCode -ne 0) {
    throw "Standalone smoke test exited with code $($smoke.ExitCode). See $smokeLog"
}
if (Test-Path $smokeLog) {
    $fatal = Select-String -Path $smokeLog -Pattern 'NullReferenceException|InvalidOperationException|ArgumentOutOfRangeException|error CS'
    if ($fatal) { throw "Standalone smoke test reported an exception. See $smokeLog" }
}
Complete-Step 'Standalone startup smoke test (headless; process stopped after timeout if needed)'

$summary = @(
    'RELEASE VERIFICATION PASS',
    "Unity editor: $UnityPath",
    "Build: $exe",
    "Unity version in build metadata: $($buildInfo.unityVersion)",
    "Product version: $($buildInfo.version)",
    "Scene count: $($buildInfo.sceneCount)",
    'Offline validation: 5 rounds passed',
    'Native tests: EditMode and PlayMode passed',
    'Standalone smoke: initialized without script exceptions'
)
[System.IO.File]::WriteAllLines((Join-Path $results 'release-verification.txt'), $summary, [System.Text.UTF8Encoding]::new($false))
$summary | ForEach-Object { Write-Output $_ }
