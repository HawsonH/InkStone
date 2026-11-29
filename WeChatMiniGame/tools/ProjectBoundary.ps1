Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:DeliveryRoot = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent))
$script:SourceRoot = [IO.Path]::GetFullPath((Split-Path $script:DeliveryRoot -Parent))
$script:ProjectRoot = Join-Path $script:DeliveryRoot 'unity-project'

function Assert-DeliveryPath([string] $Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (-not $full.StartsWith($script:DeliveryRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Write target escapes WeChatMiniGame: $full"
    }
    $cursor = $full
    while ($cursor.Length -ge $script:DeliveryRoot.Length) {
        if (Test-Path -LiteralPath $cursor) {
            $item = Get-Item -LiteralPath $cursor -Force
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Link not allowed: $cursor" }
        }
        $cursor = Split-Path $cursor -Parent
    }
    return $full
}

function Write-DeliveryJson([string] $Path, $Value) {
    $full = Assert-DeliveryPath $Path
    [IO.Directory]::CreateDirectory((Split-Path $full -Parent)) | Out-Null
    $json = ConvertTo-Json -InputObject $Value -Depth 30
    [IO.File]::WriteAllText($full, $json, [Text.UTF8Encoding]::new($false))
}

function Get-MigrationConfig {
    $path = Join-Path $PSScriptRoot 'config.local.json'
    if (-not (Test-Path -LiteralPath $path)) { $path = Join-Path $PSScriptRoot 'config.example.json' }
    return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
}

function Get-SourceFingerprint {
    $records = [Collections.Generic.List[object]]::new()
    foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
        $root = Join-Path $script:SourceRoot $directory
        foreach ($item in Get-ChildItem -LiteralPath $root -Recurse -Force) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Source link not allowed: $($item.FullName)" }
            if ($item.PSIsContainer) { continue }
            $records.Add([ordered]@{
                path = $item.FullName.Substring($script:SourceRoot.Length + 1).Replace('\', '/')
                bytes = $item.Length
                sha256 = (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            })
        }
    }
    return @($records | Sort-Object { $_.path })
}

function Get-PlayerSaveFingerprint {
    $settings = Get-Content -LiteralPath (Join-Path $script:SourceRoot 'ProjectSettings/ProjectSettings.asset') -Raw
    $company = [regex]::Match($settings, '(?m)^  companyName: (.+)$').Groups[1].Value.Trim()
    $product = [regex]::Match($settings, '(?m)^  productName: (.+)$').Groups[1].Value.Trim()
    if (-not $company -or -not $product) { throw 'Cannot resolve original player save directory.' }
    $directory = [IO.Path]::GetFullPath((Join-Path $env:USERPROFILE "AppData/LocalLow/$company/$product"))
    $base = [IO.Path]::GetFullPath((Join-Path $env:USERPROFILE 'AppData/LocalLow'))
    if (-not $directory.StartsWith($base + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid player save directory.' }
    $records = @()
    if (Test-Path -LiteralPath $directory) {
        $records = @(Get-ChildItem -LiteralPath $directory -Recurse -File -Force |
            Where-Object { $_.Extension -in @('.dat','.bak','.tmp') } |
            Sort-Object FullName | ForEach-Object {
                [ordered]@{ path = $_.FullName; bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
            })
    }
    return [ordered]@{ directory = $directory; files = $records }
}

function Assert-OriginalUnchanged {
    $baseline = Get-Content -LiteralPath (Join-Path $script:DeliveryRoot 'docs/reports/source-baseline.json') -Raw | ConvertFrom-Json
    $current = Get-SourceFingerprint
    $before = @($baseline.files | ForEach-Object { "$($_.path)|$($_.bytes)|$($_.sha256)" })
    $after = @($current | ForEach-Object { "$($_.path)|$($_.bytes)|$($_.sha256)" })
    $differences = @(Compare-Object $before $after)
    $saveBefore = $baseline.playerSaves | ConvertTo-Json -Depth 10 -Compress
    $saveAfter = Get-PlayerSaveFingerprint | ConvertTo-Json -Depth 10 -Compress
    $report = [ordered]@{ checkedUtc = [DateTime]::UtcNow.ToString('o'); sourceUnchanged = ($differences.Count -eq 0); savesUnchanged = ($saveBefore -ceq $saveAfter); differences = $differences }
    Write-DeliveryJson (Join-Path $script:DeliveryRoot 'docs/reports/source-verification.json') $report
    if (-not $report.sourceUnchanged -or -not $report.savesUnchanged) { throw 'Original source or saves changed; see source-verification.json. Do not auto-restore.' }
    return $report
}

function Assert-BuildPrerequisites {
    $config = Get-MigrationConfig
    $disk = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($script:DeliveryRoot))
    $required = [Math]::Max(20, [double]$config.minimumFreeGiB)
    if ($disk.AvailableFreeSpace -lt $required * 1GB) { throw ('Build blocked: {0:N2} GiB free; require {1} GiB. No source files will be deleted.' -f ($disk.AvailableFreeSpace / 1GB), $required) }
    $version = Get-Content -LiteralPath (Join-Path $script:ProjectRoot 'ProjectSettings/ProjectVersion.txt') -Raw
    if ($version -notmatch '(?m)^m_EditorVersion: 6000\.5\.0f1\s*$') { throw 'Only Unity 6000.5.0f1 is approved.' }
    if (-not (Test-Path -LiteralPath $config.unityEditor -PathType Leaf)) { throw 'Configured Unity editor not found.' }
    $editorVersion = (Get-Item -LiteralPath $config.unityEditor).VersionInfo.ProductVersion
    if ($editorVersion -cne '6000.5.0f1_88b47c5e7076') { throw "Unexpected editor binary version: $editorVersion" }
    Assert-OriginalUnchanged | Out-Null
}
