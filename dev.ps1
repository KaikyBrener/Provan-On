<#
.SYNOPSIS
    Sobe o ambiente local do Prova-On: banco (Docker), API e frontend.

.DESCRIPTION
    1. Sobe o PostgreSQL do docker-compose.yml e espera ele ficar saudável.
    2. Confere os user-secrets da API (string de conexão e chave JWT).
    3. Prepara o frontend (npm ci e .env.local, se faltarem).
    4. Abre duas janelas: API com "dotnet watch" e frontend com "npm run dev".

    Funciona no Windows PowerShell 5.1 e no PowerShell 7.

.PARAMETER SemBanco
    Não sobe o container. Use quando o PostgreSQL já roda na máquina por outro meio.

.EXAMPLE
    .\dev.ps1
    .\dev.ps1 -SemBanco

    Se a política de execução bloquear o script:
    powershell -ExecutionPolicy Bypass -File .\dev.ps1
#>
param(
    [switch]$SemBanco
)

$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
$projetoApi = Join-Path $raiz 'ApiProvaOnline\ApiProvaOnline'
$pastaFrontend = Join-Path $raiz 'frontend-next'

function Falhar([string]$mensagem) {
    Write-Host ''
    Write-Host $mensagem -ForegroundColor Red
    exit 1
}

function Exigir([string]$comando, [string]$comoInstalar) {
    if (-not (Get-Command $comando -ErrorAction SilentlyContinue)) {
        Falhar "Não encontrei '$comando'. $comoInstalar"
    }
}

# --- Pré-requisitos -----------------------------------------------------------
Exigir 'dotnet' 'Instale o SDK do .NET 10 ou mais novo: https://dotnet.microsoft.com/download'
Exigir 'npm' 'Instale o Node.js 20 ou mais novo: https://nodejs.org'

# --- 1. Banco -----------------------------------------------------------------
if ($SemBanco) {
    Write-Host '[1/4] Banco: pulando o Docker (-SemBanco).' -ForegroundColor Yellow
}
else {
    Exigir 'docker' 'Instale o Docker Desktop, ou rode com -SemBanco se já tiver um PostgreSQL local.'

    if (-not (Test-Path (Join-Path $raiz '.env'))) {
        Falhar ("Falta o arquivo .env na raiz. Copie o .env.example para .env e troque a senha:`n" +
                "    Copy-Item .env.example .env")
    }

    Write-Host '[1/4] Subindo o PostgreSQL (docker compose)...' -ForegroundColor Cyan
    Push-Location $raiz
    try {
        docker compose up -d --wait db
        if ($LASTEXITCODE -ne 0) { Falhar 'O docker compose falhou. Veja a mensagem acima.' }
    }
    finally {
        Pop-Location
    }
}

# --- 2. User-secrets da API ---------------------------------------------------
Write-Host '[2/4] Conferindo os user-secrets da API...' -ForegroundColor Cyan
$segredos = (dotnet user-secrets list --project $projetoApi 2>$null) -join "`n"
$faltando = @('ConnectionStrings:DefaultConnection', 'Jwt:Key') |
    Where-Object { $segredos -notmatch [regex]::Escape($_) }

if ($faltando) {
    Falhar ("Faltam user-secrets da API: $($faltando -join ', ').`n" +
            "Configure uma vez (veja ""Como rodar localmente"" no README):`n" +
            "    cd ApiProvaOnline\ApiProvaOnline`n" +
            "    dotnet user-secrets set ""ConnectionStrings:DefaultConnection"" ""Host=localhost;Port=5432;Database=provaon;Username=provaon;Password=<DB_PASSWORD do .env>""`n" +
            "    dotnet user-secrets set ""Jwt:Key"" ""<32 ou mais caracteres aleatórios>""")
}
if ($segredos -notmatch 'Seed:AdminEmail') {
    Write-Host '      Aviso: sem Seed:AdminEmail/Seed:AdminPassword, nenhum admin é criado e não dá para entrar.' -ForegroundColor Yellow
}

# --- 3. Frontend --------------------------------------------------------------
Write-Host '[3/4] Preparando o frontend...' -ForegroundColor Cyan
if (-not (Test-Path (Join-Path $pastaFrontend '.env.local'))) {
    Copy-Item (Join-Path $pastaFrontend '.env.example') (Join-Path $pastaFrontend '.env.local')
    Write-Host '      Criei frontend-next\.env.local a partir do .env.example.'
}
if (-not (Test-Path (Join-Path $pastaFrontend 'node_modules'))) {
    Push-Location $pastaFrontend
    try {
        npm ci
        if ($LASTEXITCODE -ne 0) { Falhar 'O npm ci falhou. Veja a mensagem acima.' }
    }
    finally {
        Pop-Location
    }
}

# --- 4. API e frontend em janelas separadas -----------------------------------
Write-Host '[4/4] Abrindo a API e o frontend em janelas separadas...' -ForegroundColor Cyan
$shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }

Start-Process $shell -ArgumentList '-NoExit', '-Command',
    "Set-Location '$projetoApi'; dotnet watch run --launch-profile http"
Start-Process $shell -ArgumentList '-NoExit', '-Command',
    "Set-Location '$pastaFrontend'; npm run dev"

Write-Host ''
Write-Host 'Pronto:' -ForegroundColor Green
Write-Host '  API:      http://localhost:5150/swagger'
Write-Host '  Frontend: http://localhost:3000'
if (-not $SemBanco) {
    Write-Host '  Para parar o banco: docker compose stop db'
}
