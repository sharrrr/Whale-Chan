$ErrorActionPreference = 'Stop'
$runtime = Join-Path $PSScriptRoot 'runtime'
dotnet publish (Join-Path $PSScriptRoot 'app\WhaleChan.csproj') -c Release -o $runtime --nologo
if ($LASTEXITCODE) { throw 'Build failed.' }
foreach ($case in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'tests') -Filter '*.cjs') {
  node.exe $case.FullName
  if ($LASTEXITCODE) { throw $case.Name }
}
$exe = Join-Path $runtime 'WhaleChan.exe'
& $exe --doctor | Out-String
if ($LASTEXITCODE) { throw 'Doctor failed.' }
