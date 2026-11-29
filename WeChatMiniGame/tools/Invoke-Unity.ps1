[CmdletBinding()]
param([ValidateSet('Import','EditMode','PlayMode','ConfigureCloud','BuildCloud','CompatibilityProbe','Export')][string] $Action = 'Import')
. "$PSScriptRoot/ProjectBoundary.ps1"
Assert-BuildPrerequisites
$config = Get-MigrationConfig
$reports = Assert-DeliveryPath (Join-Path $script:DeliveryRoot 'docs/reports')
[IO.Directory]::CreateDirectory($reports) | Out-Null
$arguments = @('-batchmode','-force-d3d11','-projectPath',$script:ProjectRoot,'-logFile', (Join-Path $reports "$Action.log"))
switch ($Action) {
    'Import' { $arguments += '-quit' }
    'EditMode' { $arguments += @('-runTests','-testPlatform','EditMode','-testResults',(Join-Path $reports 'EditMode.xml')) }
    'PlayMode' { $arguments += @('-runTests','-testPlatform','PlayMode','-testResults',(Join-Path $reports 'PlayMode.xml')) }
    'ConfigureCloud' { $arguments += @('-quit','-executeMethod','InkStone.WeChat.Editor.CloudProjectBuilder.Configure') }
    'BuildCloud' {
        $gatePath = Join-Path $script:DeliveryRoot 'docs/reports/sdk-compatibility.json'
        if (-not (Test-Path -LiteralPath $gatePath)) { throw 'Cloud build blocked: run the SDK/editor compatibility probe first.' }
        $gate = Get-Content -LiteralPath $gatePath -Raw | ConvertFrom-Json
        $lock = Get-Content -LiteralPath (Join-Path $script:DeliveryRoot 'docs/sdk-lock.json') -Raw | ConvertFrom-Json
        if ($gate.status -cne 'passed' -or $gate.unityVersion -cne '6000.5.0f1' -or $gate.sdkCommit -cne $lock.commit) { throw 'Cloud build blocked: compatibility probe does not match the pinned SDK/editor.' }
        $arguments += @('-quit','-buildTarget','WebGL','-executeMethod','InkStone.WeChat.Editor.CloudProjectBuilder.Build')
    }
    'CompatibilityProbe' { throw 'No passing Unity 6000.5.0f1 SDK probe exists. Run the documented SDK probe interactively in the COPY and record evidence before export.' }
    'Export' {
        $gatePath = Join-Path $script:DeliveryRoot 'docs/reports/sdk-compatibility.json'
        if (-not (Test-Path -LiteralPath $gatePath)) { throw 'Export blocked: SDK compatibility report missing.' }
        $gate = Get-Content -LiteralPath $gatePath -Raw | ConvertFrom-Json
        $lock = Get-Content -LiteralPath (Join-Path $script:DeliveryRoot 'docs/sdk-lock.json') -Raw | ConvertFrom-Json
        if ($gate.unityVersion -cne '6000.5.0f1' -or $gate.sdkCommit -cne $lock.commit -or $gate.status -cne 'passed') { throw 'Export blocked: SDK/editor probe not passed for this pin.' }
        throw 'Use pinned official SDK export panel in the COPY after remote-content audit passes. No unverified converter API is invoked by this wrapper.'
    }
}
try {
    & $config.unityEditor @arguments
    if ($LASTEXITCODE -ne 0) { throw "Unity exited with code $LASTEXITCODE" }
    if ($Action -in @('EditMode','PlayMode')) {
        $xmlPath = Join-Path $reports "$Action.xml"
        if (-not (Test-Path -LiteralPath $xmlPath)) { throw "Unity did not produce $Action XML." }
        [xml]$xml = Get-Content -LiteralPath $xmlPath -Raw
        $run = $xml.SelectSingleNode('/test-run')
        if ($null -eq $run -or $run.result -ne 'Passed' -or [int]$run.total -lt 1) { throw "$Action tests failed, were skipped, or report is empty: $xmlPath" }
        Write-Output "$Action actual XML: $($run.passed)/$($run.total) passed."
    }
}
finally { Assert-OriginalUnchanged | Out-Null }
