<#
.SYNOPSIS
    Gera o contrato da API (ApiProvaOnline/openapi.json) e os tipos do frontend
    (frontend-next/src/lib/api/schema.d.ts).

.DESCRIPTION
    Rode depois de mudar rota, DTO ou tipo de retorno de controller, e versione
    os dois arquivos gerados. A CI regenera e falha se estiverem desatualizados.

    O documento sai da CLI do Swashbuckle, que monta o host sem executá-lo:
    não precisa de banco nem da API rodando. A string de conexão e a chave JWT
    abaixo são fictícias e só existem para o Program.cs não parar antes do Build.

.PARAMETER SoApi
    Gera só o openapi.json (a CI usa no job da API).
#>
param(
    [switch]$SoApi
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$projeto = Join-Path $raiz 'ApiProvaOnline/ApiProvaOnline/ApiProvaOnline.csproj'
$dll = Join-Path $raiz 'ApiProvaOnline/ApiProvaOnline/bin/Release/net10.0/ApiProvaOnline.dll'
$saida = Join-Path $raiz 'ApiProvaOnline/openapi.json'

Push-Location $raiz
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore falhou.' }

    dotnet build $projeto -c Release
    if ($LASTEXITCODE -ne 0) { throw 'O build da API falhou.' }

    $env:ConnectionStrings__DefaultConnection = 'Host=localhost;Database=openapi'
    $env:Jwt__Key = 'gerar-openapi-sem-uso-0123456789abcdef'
    # A CLI 6.6.2 é publicada para versões anteriores do .NET.
    $env:DOTNET_ROLL_FORWARD = 'Major'

    dotnet swagger tofile --output $saida $dll v1
    if ($LASTEXITCODE -ne 0) { throw 'A geração do openapi.json falhou.' }
    Write-Host "Gerado: ApiProvaOnline/openapi.json"

    if (-not $SoApi) {
        Push-Location (Join-Path $raiz 'frontend-next')
        try {
            npm run api:tipos
            if ($LASTEXITCODE -ne 0) { throw 'A geração dos tipos do frontend falhou.' }
        }
        finally {
            Pop-Location
        }
    }
}
finally {
    Pop-Location
}
