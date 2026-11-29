[CmdletBinding()]
param()
. "$PSScriptRoot/ProjectBoundary.ps1"

$commit = '915d4bf4f60ef0cd1c29316a8d67257185d609a7'
$repository = 'https://github.com/wechat-miniprogram/minigame-tuanjie-transform-sdk'
$vendor = Assert-DeliveryPath (Join-Path $PSScriptRoot 'vendor')
[IO.Directory]::CreateDirectory($vendor) | Out-Null
$archive = Assert-DeliveryPath (Join-Path $vendor "wechat-sdk-$commit.zip")
$uri = "https://codeload.github.com/wechat-miniprogram/minigame-tuanjie-transform-sdk/zip/$commit"
if (-not (Test-Path -LiteralPath $archive)) { Invoke-WebRequest -Uri $uri -OutFile $archive -TimeoutSec 180 }
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ine '3370c85f7484bf82d9304f6c5c6933bd042efa8232606548e720b47eba37295f') {
    throw 'Official SDK archive differs from the pinned SHA-256. Refusing extraction.'
}
$packageRoot = Assert-DeliveryPath (Join-Path $script:ProjectRoot 'Packages/com.qq.weixin.minigame')
if (-not (Test-Path -LiteralPath $packageRoot)) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($archive)
    try {
        foreach ($entry in $zip.Entries) {
            $slash = $entry.FullName.IndexOf('/')
            if ($slash -lt 0 -or $entry.FullName.EndsWith('/')) { continue }
            $relative = $entry.FullName.Substring($slash + 1)
            $target = Assert-DeliveryPath (Join-Path $packageRoot $relative)
            if (-not $target.StartsWith($packageRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'SDK archive path traversal.' }
            if (($entry.ExternalAttributes -shr 16 -band 0xF000) -eq 0xA000) { throw 'SDK archive contains a symbolic link.' }
            [IO.Directory]::CreateDirectory((Split-Path $target -Parent)) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $false)
        }
    }
    finally { $zip.Dispose() }
}
$package = Get-Content -LiteralPath (Join-Path $packageRoot 'package.json') -Raw | ConvertFrom-Json
$changelog = Get-Content -LiteralPath (Join-Path $packageRoot 'CHANGELOG.md') -Raw
$latestHeading = [regex]::Match($changelog, '(?m)^## .+$').Value
$sdkFiles = @(Get-ChildItem -LiteralPath $packageRoot -Recurse -File | Sort-Object FullName | ForEach-Object {
    [ordered]@{ path = $_.FullName.Substring($packageRoot.Length + 1).Replace('\','/'); sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
})
$sdkReceipt = Join-Path $script:DeliveryRoot 'docs/sdk-source-files.json'
if (Test-Path -LiteralPath $sdkReceipt) {
    $previous = Get-Content -LiteralPath $sdkReceipt -Raw | ConvertFrom-Json
    $difference = @(Compare-Object @($previous | ForEach-Object { "$($_.path)|$($_.sha256)" }) @($sdkFiles | ForEach-Object { "$($_.path)|$($_.sha256)" }))
    if ($difference.Count -ne 0) { throw 'Pinned SDK source has changed; existing files were not overwritten.' }
}
else { Write-DeliveryJson $sdkReceipt $sdkFiles }
Write-DeliveryJson (Join-Path $script:DeliveryRoot 'docs/sdk-lock.json') ([ordered]@{
    repository = $repository; commit = $commit; downloadedUtc = [DateTime]::UtcNow.ToString('o')
    archiveSha256 = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    packageVersion = $package.version; changelogHeading = $latestHeading
    unityVersion = '6000.5.0f1'; compatibility = 'unverified'; importedInUnity = $false
    note = 'Official package metadata version and changelog version differ; commit is the immutable pin. Unity 6 is described as preview. No export compatibility claim.'
})
Assert-OriginalUnchanged | Out-Null
Write-Output 'Official SDK source pinned in independent Packages directory; Unity compatibility has NOT been tested.'
