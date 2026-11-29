$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$files = Get-ChildItem -LiteralPath (Join-Path $root 'Assets/SceneModules'), (Join-Path $root 'Assets/Shared') -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notmatch '\\(Editor|Tests|PlayModeTests|Localization)\\' }
$assignment = [regex]'(?<target>\b[A-Za-z_]\w*(?:\[[^\r\n\]]+\])?!?)\.text\s*=\s*(?<value>(?:"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''|[^;"''])+);'
foreach ($file in $files) {
    $source = [IO.File]::ReadAllText($file.FullName)
    $updated = $assignment.Replace($source, {
        param($match)
        'InkStone.Shared.LocalizedText.Set(' + $match.Groups['target'].Value + ', ' + $match.Groups['value'].Value.Trim() + ');'
    })
    if ($source -ne $updated) { [IO.File]::WriteAllText($file.FullName, $updated) }
}
$path = Join-Path $root 'Assets/Shared/Localization/LocalizationService.cs'
$source = [IO.File]::ReadAllText($path)
$source = [regex]::Replace($source, '(?s)    private static readonly \(string Chinese, string English\)\[\] PhraseReplacements =.*?\n    \};\r?\n', '')
$source = $source.Replace("        var value = source;`n        foreach (var pair in PhraseReplacements)`n            value = value.Replace(pair.Chinese, pair.English);`n        return value;", '        return LocalizationMessages.TranslateLegacy(source);')
$source = $source.Replace("        var value = source;`r`n        foreach (var pair in PhraseReplacements)`r`n            value = value.Replace(pair.Chinese, pair.English);`r`n        return value;", '        return LocalizationMessages.TranslateLegacy(source);')
[IO.File]::WriteAllText($path, $source)
