[CmdletBinding()]
param()
. "$PSScriptRoot/ProjectBoundary.ps1"
$config = Get-MigrationConfig
$baseline = Get-Content -LiteralPath (Join-Path $script:DeliveryRoot 'docs/reports/source-baseline.json') -Raw | ConvertFrom-Json
$issues = [Collections.Generic.List[string]]::new()
$changed = [Collections.Generic.List[string]]::new()
$lost = [Collections.Generic.List[string]]::new()
$mediaChanged = [Collections.Generic.List[string]]::new()
foreach ($source in $baseline.files) {
    $file = Assert-DeliveryPath (Join-Path $script:ProjectRoot $source.path)
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { $lost.Add($source.path); continue }
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ine $source.sha256) {
        $changed.Add($source.path)
        if ([IO.Path]::GetExtension($file) -in @('.png','.ogg','.wav','.otf','.ttf','.meta','.unity','.prefab')) { $mediaChanged.Add($source.path) }
    }
}
$free = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($script:DeliveryRoot)).AvailableFreeSpace / 1GB
if ($free -lt 20) { $issues.Add(('Disk space {0:N2} GiB; minimum 20 GiB before Unity import/build.' -f $free)) }
if (-not $config.appId) { $issues.Add('Real WeChat AppID is not configured.') }
if (-not $config.httpsBaseUrl) { $issues.Add('HTTPS resource domain is not configured.') }
$lock = Get-Content -LiteralPath (Join-Path $script:DeliveryRoot 'docs/sdk-lock.json') -Raw | ConvertFrom-Json
if ($lock.compatibility -ne 'verified') { $issues.Add('SDK/Unity 6000.5.0f1 compatibility probe has not passed.') }
$issues.Add('Art catalog strong-reference splitting and Resources migration are not yet applied; remote loader is deliberately NOT enabled in Bootstrap.')
$issues.Add('No real Addressables build, converter export, WeChat developer-tools or device validation has been run.')
$expectedChanges = @(
    'Assets/Persistence/Runtime/SaveCoordinator.cs',
    'Assets/Persistence/Unity/GameSaveComposition.cs',
    'Assets/Persistence/Unity/InkStone.Persistence.Unity.asmdef',
    'Assets/Feedback/Runtime/AndroidHaptics.cs',
    'Packages/manifest.json',
    'ProjectSettings/ProjectSettings.asset'
)
$unexpected = @($changed | Where-Object { $_ -notin $expectedChanges })
foreach ($entry in Get-ChildItem -LiteralPath $script:ProjectRoot -Recurse -Force) {
    if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Independent project contains a link: $($entry.FullName)" }
}
$integrity = Assert-OriginalUnchanged
$safe = $lost.Count -eq 0 -and $mediaChanged.Count -eq 0 -and $unexpected.Count -eq 0
$report = [ordered]@{
    checkedUtc = [DateTime]::UtcNow.ToString('o'); preparationIntegrity = $(if ($safe) { 'passed' } else { 'failed' })
    originalSourceUnchanged = $integrity.sourceUnchanged; originalSavesUnchanged = $integrity.savesUnchanged
    sourceFiles = $baseline.files.Count; missingCopiedFiles = @($lost); modifiedCopyFiles = @($changed)
    sourceMediaGuidOrLayoutChanges = @($mediaChanged); unexpectedCopyChanges = $unexpected
    readyForExport = $false; readyForCloudUpload = $false; blockers = @($issues)
}
Write-DeliveryJson (Join-Path $script:DeliveryRoot 'docs/reports/migration-status.json') $report
$report | ConvertTo-Json -Depth 10
if (-not $safe) { throw 'Preparation integrity failed. Do not automatically revert source or copy edits.' }
