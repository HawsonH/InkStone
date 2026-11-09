[CmdletBinding()]
param()
. "$PSScriptRoot/ProjectBoundary.ps1"
$assets = Assert-DeliveryPath (Join-Path $script:ProjectRoot 'Assets')
$count = 0
foreach ($entry in Get-ChildItem -LiteralPath $assets -Recurse -Force) {
    if ($entry.Extension -eq '.meta') { continue }
    $meta = Assert-DeliveryPath ($entry.FullName + '.meta')
    if (Test-Path -LiteralPath $meta) { continue }
    $relative = $entry.FullName.Substring($script:ProjectRoot.Length + 1).Replace('\','/')
    $hasher = [Security.Cryptography.MD5]::Create()
    try { $guid = [BitConverter]::ToString($hasher.ComputeHash([Text.Encoding]::UTF8.GetBytes('InkStone.WeChat:' + $relative))).Replace('-','').ToLowerInvariant() }
    finally { $hasher.Dispose() }
    $header = "fileFormatVersion: 2`nguid: $guid`n"
    if ($entry.PSIsContainer) { $body = "folderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    elseif ($entry.Extension -eq '.cs') { $body = "MonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    elseif ($entry.Extension -eq '.asmdef') { $body = "AssemblyDefinitionImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    elseif ($entry.Extension -eq '.jslib') { $body = "PluginImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  iconMap: {}`n  executionOrder: {}`n  defineConstraints: []`n  isPreloaded: 0`n  isOverridable: 0`n  isExplicitlyReferenced: 0`n  validateReferences: 1`n  platformData:`n  - first:`n      Any: `n    second:`n      enabled: 0`n      settings: {}`n  - first:`n      WebGL: WebGL`n    second:`n      enabled: 1`n      settings: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    else { throw "Unsupported new asset type requires explicit metadata: $relative" }
    [IO.File]::WriteAllText($meta, $header + $body, [Text.UTF8Encoding]::new($false))
    $count++
}
Write-Output "Added metadata only for $count new copy assets; existing GUIDs untouched."
