# Run on an interactive Windows desktop with the .NET 10 SDK.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build XUI.slnx --configuration Release -m:1
    if ($LASTEXITCODE -ne 0) {
        throw 'The XUI solution build failed.'
    }

    dotnet run --project Checks/SmartTags.csproj --configuration Release
    if ($LASTEXITCODE -ne 0) {
        throw 'The Smart Tag descriptor checks failed.'
    }

    dotnet run --project XUI.Showcase/XUI.Showcase.csproj --configuration Release --no-build -- --smoke
    if ($LASTEXITCODE -ne 0) {
        throw "The showcase checks failed. See $env:TEMP\XUI.Showcase.error.log if the app started."
    }

    Write-Host 'XUI passed the build, Smart Tag descriptor checks and Windows rendering checks.'
}
finally {
    Pop-Location
}
