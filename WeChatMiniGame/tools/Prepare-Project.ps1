[CmdletBinding()]
param()
. "$PSScriptRoot/ProjectBoundary.ps1"

$baselinePath = Join-Path $script:DeliveryRoot 'docs/reports/source-baseline.json'
foreach ($directory in @('unity-project','mini-game','cloud-release','docs/reports','tools/vendor')) {
    [IO.Directory]::CreateDirectory((Assert-DeliveryPath (Join-Path $script:DeliveryRoot $directory))) | Out-Null
}
if (-not (Test-Path -LiteralPath $baselinePath)) {
    $baseline = [ordered]@{ capturedUtc = [DateTime]::UtcNow.ToString('o'); sourceRoot = $script:SourceRoot; files = @(Get-SourceFingerprint); playerSaves = Get-PlayerSaveFingerprint }
    Write-DeliveryJson $baselinePath $baseline
}
Assert-OriginalUnchanged | Out-Null
$baseline = Get-Content -LiteralPath $baselinePath -Raw | ConvertFrom-Json
$receiptPath = Join-Path $script:DeliveryRoot 'docs/reports/copy-receipt.json'
if (Test-Path -LiteralPath $receiptPath) {
    Write-Output 'Independent copy already prepared; no existing file overwritten.'
    return
}
$copied = 0
foreach ($file in $baseline.files) {
    $source = Join-Path $script:SourceRoot $file.path
    $target = Assert-DeliveryPath (Join-Path $script:ProjectRoot $file.path)
    if (Test-Path -LiteralPath $target) {
        if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ine $file.sha256) { throw "Existing copy differs; refusing overwrite: $target" }
        continue
    }
    [IO.Directory]::CreateDirectory((Split-Path $target -Parent)) | Out-Null
    Copy-Item -LiteralPath $source -Destination $target
    if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ine $file.sha256) { throw "Copy hash mismatch: $target" }
    $copied++
}
Write-DeliveryJson $receiptPath ([ordered]@{ copiedUtc = [DateTime]::UtcNow.ToString('o'); files = $baseline.files.Count; bytes = ($baseline.files | Measure-Object bytes -Sum).Sum; verifiedAtCopy = $true; excluded = @('Library','Builds','Logs','TestResults','UserSettings','Player saves'); })
Assert-OriginalUnchanged | Out-Null
Write-Output "Prepared independent copy: $copied files copied. No original source or save modified."
