[CmdletBinding()]
param()
. "$PSScriptRoot/ProjectBoundary.ps1"
$reports = Assert-DeliveryPath (Join-Path $script:DeliveryRoot 'docs/reports')
[IO.Directory]::CreateDirectory($reports) | Out-Null
Push-Location $PSScriptRoot
try {
    & node --test --test-reporter=spec --test-reporter-destination=stdout --test-reporter=junit "--test-reporter-destination=$reports/tool-tests.xml" 'tests/*.test.mjs'
    if ($LASTEXITCODE -ne 0) { throw 'Node migration tool tests failed.' }
    & dotnet run --project (Join-Path $PSScriptRoot 'tests/LocalStoreHarness/LocalStoreHarness.csproj') -- (Join-Path $reports 'local-store-standalone.xml')
    if ($LASTEXITCODE -ne 0) { throw 'C# local-store fault-injection harness failed.' }
    [xml]$nodeXml = Get-Content -LiteralPath (Join-Path $reports 'tool-tests.xml') -Raw
    [xml]$storeXml = Get-Content -LiteralPath (Join-Path $reports 'local-store-standalone.xml') -Raw
    $tests = @($nodeXml.SelectNodes('//testcase'))
    if ($tests.Count -lt 1 -or $nodeXml.SelectNodes('//failure | //error').Count -ne 0) { throw 'Missing or failed actual Node XML.' }
    if ($storeXml.'test-run'.result -ne 'Passed' -or [int]$storeXml.'test-run'.total -lt 1) { throw 'Missing or failed actual standalone C# XML.' }
    Write-Output "Read actual XML: $($tests.Count) Node checks and $($storeXml.'test-run'.total) C# checks passed. These are NOT Unity or device tests."
}
finally { Pop-Location }
