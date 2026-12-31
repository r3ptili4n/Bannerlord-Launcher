$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$project = Join-Path $root 'src\r3ptili4nLauncher.csproj'
$output = Join-Path $root 'src\bin\Release\net472'

dotnet build $project -c Release --nologo
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Copy-Item -LiteralPath (Join-Path $output 'r3ptili4nLauncher.new.exe') -Destination (Join-Path $root 'r3ptili4nLauncher.exe') -Force
Copy-Item -LiteralPath (Join-Path $output 'r3ptili4nLauncher.new.exe.config') -Destination (Join-Path $root 'r3ptili4nLauncher.exe.config') -Force

Write-Host "Built: $(Join-Path $root 'r3ptili4nLauncher.exe')"
