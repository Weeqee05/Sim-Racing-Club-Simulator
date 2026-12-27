# Run from a coordinator checkout against one committed worktree at a time.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Project,
    [Parameter(Mandatory)][string] $Editor,
    [Parameter(Mandatory)][string] $ExpectedHead
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $Project).Path
$exe = (Resolve-Path -LiteralPath $Editor).Path
$sha = git -C $root rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $ExpectedHead -cne $sha) { throw 'Checkout does not match the reviewed revision.' }
if ((git -C $root status --porcelain -- Assets Packages) -or $LASTEXITCODE -ne 0) { throw 'Check uncommitted assets or packages.' }
$folder = Join-Path $root ('Logs/QA-' + $sha.Substring(0,7) + '-' + (Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $folder | Out-Null
$gate = [System.Threading.Mutex]::new($false,'Local\SimRacingClubUnityQA')
$owned = $false
try {
    $owned = $gate.WaitOne(0)
    if (!$owned) { throw 'Another club QA run is active.' }
    foreach ($mode in 'EditMode','PlayMode') {
        if ((Get-Process -Name Unity -ErrorAction SilentlyContinue) -or
            (Test-Path -LiteralPath (Join-Path $root 'Temp/UnityLockfile'))) { throw 'Editor in use. Leave the running editor untouched.' }
        $log = Join-Path $folder "$mode.log"
        $xml = Join-Path $folder "$mode.xml"
        $opts = @('-batchmode','-projectPath',('"{0}"' -f $root),'-runTests','-testPlatform',$mode,
                  '-assemblyNames',"Club.$mode",'-testResults',('"{0}"' -f $xml),'-logFile',('"{0}"' -f $log))
        Write-Output "$sha $mode -> $folder"
        $proc = Start-Process -FilePath $exe -ArgumentList $opts -WorkingDirectory $root -WindowStyle Hidden -PassThru
        $proc.WaitForExit()
        if (!(Test-Path -LiteralPath $xml)) { throw "No test report. Exit $($proc.ExitCode). Inspect $log" }
        $report = ([xml](Get-Content -LiteralPath $xml -Raw)).'test-run'
        Write-Output "$mode $($report.result) $($report.passed)/$($report.total)"
        if ($proc.ExitCode -ne 0 -or $report.result -ne 'Passed' -or [int]$report.passed -le 0 -or
            $report.total -ne $report.passed -or (git -C $root rev-parse HEAD) -cne $sha) {
            throw "Review $mode results before proceeding."
        }
        if ((git -C $root status --porcelain -- Assets Packages) -or $LASTEXITCODE -ne 0) {
            throw "Unity changed assets or packages during $mode. Inspect the checkout."
        }
    }
} finally {
    if ($owned) { $gate.ReleaseMutex() }
    $gate.Dispose()
}
git -C $root status --short
