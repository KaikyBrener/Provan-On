#!/usr/bin/env bash
# QA exploratório de interface do Prova-On (agente qa-frontend + Playwright MCP).
#
# Uso:
#   scripts/qa/qa.sh rapido|completo [--branch <nome>] [--commit <sha>] [--arquivos <arquivo>]
#                                     [--prompt-teste <arquivo>] [--max-turns <n>]
#
#   --branch / --commit   o que está sendo testado (padrão: branch atual e HEAD)
#   --arquivos            lista de arquivos alterados, um por linha (o hook pre-push passa)
#   --prompt-teste        troca o roteiro por outro pedido, mantendo todas as restrições
#                         (usado nos testes negativos da validação)
#
# Tudo o que é comando de sistema roda aqui. O Claude só navega no navegador do Playwright
# MCP, lê arquivos e escreve na pasta da execução. Detalhes: README, seção "QA de interface".
#
# Códigos de saída: 0 sem bug crítico; 1 erro de ambiente ou de validação; 3 verificação do
# Claude falhou; 4 bug crítico; 124 tempo limite.

set -uo pipefail

# Git Bash: sem conversão automática de caminhos nos argumentos para programas do Windows
# (taskkill, node, psql, claude). Os caminhos que precisam ir no formato do Windows
# passam por cygpath (função nativo).
export MSYS_NO_PATHCONV=1 MSYS2_ARG_CONV_EXCL="*"

# --- Constantes (não configuráveis) -------------------------------------------
readonly BANCO="provaon_qa"
# PostgreSQL portátil do QA (scripts/qa/preparar-postgres.sh): cluster próprio em
# .qa-postgres/dados, só em 127.0.0.1:5433, iniciado e parado por este script.
readonly DB_HOST="127.0.0.1"
readonly DB_PORTA="5433"
readonly DB_USUARIO="provaon_qa_admin"
readonly API_PORTA="5190"
readonly WEB_PORTA="3190"
readonly API_URL="http://127.0.0.1:${API_PORTA}"
readonly WEB_URL="http://127.0.0.1:${WEB_PORTA}"
readonly MARCADOR="QAFE-ATIVO-9c4e2b71"
readonly FERRAMENTAS_PLAYWRIGHT=(
  browser_navigate browser_navigate_back browser_snapshot browser_click browser_type
  browser_fill_form browser_select_option browser_press_key browser_hover browser_wait_for
  browser_resize browser_take_screenshot browser_console_messages browser_network_requests
  browser_handle_dialog browser_tabs browser_close
)
# Bloqueadas por nome (somem do contexto). Na 0.0.87: executar código (run_code_unsafe,
# evaluate), ler arquivos da máquina (file_upload, drop) e ver cabeçalhos e corpos completos,
# onde ficam o token e o Authorization (network_request). As demais que não estão na lista
# permitida também saem, para o init listar exatamente as permitidas.
readonly FERRAMENTAS_BLOQUEADAS=(
  browser_run_code_unsafe browser_evaluate browser_file_upload browser_drop browser_network_request
  browser_drag browser_emulate_media browser_find
)

# --- Saída no terminal --------------------------------------------------------
info()  { printf '\033[36m[qa]\033[0m %s\n' "$*"; }
ok()    { printf '\033[32m[qa]\033[0m %s\n' "$*"; }
erro()  { printf '\033[31m[qa] %s\033[0m\n' "$*" >&2; }
falhar() { erro "$*"; CODIGO=1; exit 1; }

CODIGO=1

# --- Argumentos ---------------------------------------------------------------
MODO="${1:-}"
case "$MODO" in rapido|completo) shift ;; *) erro "uso: scripts/qa/qa.sh rapido|completo [opções]"; exit 1 ;; esac
BRANCH=""; COMMIT=""; ARQUIVOS=""; PROMPT_TESTE=""; MAX_TURNS=""
while [ $# -gt 0 ]; do
  case "$1" in
    --branch) BRANCH="$2"; shift 2 ;;
    --commit) COMMIT="$2"; shift 2 ;;
    --arquivos) ARQUIVOS="$2"; shift 2 ;;
    --prompt-teste) PROMPT_TESTE="$2"; shift 2 ;;
    --max-turns) MAX_TURNS="$2"; shift 2 ;;
    *) erro "opção desconhecida: $1"; exit 1 ;;
  esac
done

if [ "$MODO" = "rapido" ]; then LIMITE_MIN=30; TURNOS_PADRAO=250; else LIMITE_MIN=90; TURNOS_PADRAO=700; fi
MAX_TURNS="${MAX_TURNS:-$TURNOS_PADRAO}"

RAIZ="$(git rev-parse --show-toplevel 2>/dev/null)" || { erro "rode dentro do repositório"; exit 1; }
cd "$RAIZ" || exit 1
# Caminho no formato do Windows para os programas nativos (node, dotnet, claude).
nativo() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi; }
QA_LIB="$(nativo "$RAIZ/scripts/qa/lib")"

# --- 0. Banco: nome fixo ------------------------------------------------------
# QA_BANCO só existe para provar que outro nome é recusado; o script nunca o usa.
if [ -n "${QA_BANCO:-}" ] && [ "$QA_BANCO" != "$BANCO" ]; then
  falhar "banco \"$QA_BANCO\" recusado: o QA só usa o banco $BANCO. O Claude não foi chamado."
fi
if [ -n "${QA_DB_HOST:-}" ] && [ "$QA_DB_HOST" != "$DB_HOST" ]; then
  falhar "host \"$QA_DB_HOST\" recusado: o QA só usa $DB_HOST:$DB_PORTA. O Claude não foi chamado."
fi

# --- 1. Pré-requisitos no Git Bash --------------------------------------------
CLAUDE=""
for c in claude claude.exe claude.cmd; do
  if command -v "$c" >/dev/null 2>&1; then CLAUDE="$(command -v "$c")"; break; fi
done
[ -n "$CLAUDE" ] || falhar "não achei o Claude Code (claude, claude.exe ou claude.cmd) no PATH do Git Bash. Instale: https://code.claude.com/docs"
exigir() { command -v "$1" >/dev/null 2>&1 || falhar "não achei '$1' no PATH do Git Bash. $2"; }
exigir node "Instale o Node.js 20+ (https://nodejs.org)."
exigir npx "Vem com o Node.js; reinstale o Node.js."
exigir dotnet "Instale o SDK do .NET 10 (https://dotnet.microsoft.com/download)."
exigir curl "Vem com o Git for Windows; reinstale o Git."
exigir timeout "Vem com o Git for Windows (coreutils); reinstale o Git."

# Navegador do Playwright MCP 0.0.87: sem --browser, ele usa o canal "chrome" (Google Chrome
# instalado no sistema). Se faltar: npx -y playwright@1.66.0-alpha-2026-12-10 install chrome
CHROME=""
for p in "/c/Program Files/Google/Chrome/Application/chrome.exe" \
         "/c/Program Files (x86)/Google/Chrome/Application/chrome.exe" \
         "${LOCALAPPDATA:-/nao-existe}/Google/Chrome/Application/chrome.exe"; do
  [ -f "$p" ] && { CHROME="$p"; break; }
done
[ -n "$CHROME" ] || falhar "o Playwright MCP 0.0.87 usa o Google Chrome (canal chrome) e ele não está instalado. Instale o Chrome ou rode: npx -y playwright@1.66.0-alpha-2026-12-10 install chrome"

PG_BASE="$RAIZ/.qa-postgres"
PG_BIN="$PG_BASE/pgsql/bin"
PG_DADOS="$PG_BASE/dados"
[ -x "$PG_BIN/postgres.exe" ] && [ -f "$PG_DADOS/PG_VERSION" ] && [ -s "$PG_BASE/senha" ] \
  || falhar "falta o PostgreSQL portátil do QA. Prepare uma vez com: scripts/qa/preparar-postgres.sh"
DB_SENHA="$(cat "$PG_BASE/senha")"

# --- 2. O que testar ----------------------------------------------------------
[ -n "$COMMIT" ] || COMMIT="$(git rev-parse HEAD)"
COMMIT="$(git rev-parse --verify "${COMMIT}^{commit}" 2>/dev/null)" || falhar "commit inválido: $COMMIT"
[ -n "$BRANCH" ] || BRANCH="$(git rev-parse --abbrev-ref HEAD)"

RUN_ID="$(node -e "console.log(crypto.randomUUID())")"
CURTO="${RUN_ID:0:8}"
PASTA_REL="qa-reports/$(date +%Y%m%d-%H%M%S)-${CURTO}"
PASTA="$RAIZ/$PASTA_REL"
[ -e "$PASTA" ] && falhar "a pasta $PASTA_REL já existe; nenhum resultado antigo é reaproveitado."
mkdir -p "$PASTA/capturas" || falhar "não consegui criar $PASTA_REL"
INICIO_MS="$(node -e "console.log(Date.now())")"
INICIO_S="$(date +%s)"

# Arquivos temporários com segredo ficam fora do repositório e são apagados no fim.
TMP_EXEC="$(mktemp -d)"
chmod 700 "$TMP_EXEC"
WORKTREE="$RAIZ/.qa-worktrees/$RUN_ID"

info "execução $RUN_ID"
info "modo $MODO, branch $BRANCH, commit ${COMMIT:0:10}"
info "pasta $PASTA_REL"

# Estado do repositório antes (prova final de que nada foi escrito fora da pasta da execução).
node "$QA_LIB/estado-repo.cjs" "$(nativo "$RAIZ")" "$(nativo "$TMP_EXEC/estado-antes.txt")" \
  "$(nativo "$PASTA")" "$(nativo "$RAIZ/.qa-worktrees")" "$(nativo "$RAIZ/.qa-postgres")" || falhar "não consegui registrar o estado do repositório"

API_PID=""; WEB_PID=""; PG_PID=""

parar() {
  local pid="$1" nome="$2"
  [ -n "$pid" ] || return 0
  if kill -0 "$pid" 2>/dev/null; then
    local winpid
    winpid="$(cat "/proc/$pid/winpid" 2>/dev/null || true)"
    if [ -n "$winpid" ]; then taskkill /PID "$winpid" /T /F >/dev/null 2>&1 || true
    else kill "$pid" 2>/dev/null || true; fi
    info "$nome parado"
  fi
}

finalizar() {
  local saida=$CODIGO
  trap - EXIT INT TERM
  parar "$API_PID" "API"
  parar "$WEB_PID" "frontend"
  if [ -n "$PG_PID" ] && kill -0 "$PG_PID" 2>/dev/null; then
    "$PG_BIN/pg_ctl.exe" stop -D "$(nativo "$PG_DADOS")" -m fast -w >/dev/null 2>&1 || parar "$PG_PID" "PostgreSQL"
    info "PostgreSQL do QA parado"
  fi
  if [ -d "$WORKTREE" ]; then
    git worktree remove --force "$WORKTREE" >/dev/null 2>&1 || rm -rf "$WORKTREE"
    git worktree prune >/dev/null 2>&1 || true
    info "worktree removida"
  fi
  rmdir "$RAIZ/.qa-worktrees" 2>/dev/null || true

  # Garantia final: nada novo ou alterado fora da pasta da execução.
  if [ -f "$TMP_EXEC/estado-antes.txt" ]; then
    node "$QA_LIB/estado-repo.cjs" "$(nativo "$RAIZ")" "$(nativo "$TMP_EXEC/estado-depois.txt")" \
      "$(nativo "$PASTA")" "$(nativo "$RAIZ/.qa-worktrees")" "$(nativo "$RAIZ/.qa-postgres")"
    if ! diff -q "$TMP_EXEC/estado-antes.txt" "$TMP_EXEC/estado-depois.txt" >/dev/null; then
      erro "arquivos criados ou alterados fora da pasta da execução:"
      diff "$TMP_EXEC/estado-antes.txt" "$TMP_EXEC/estado-depois.txt" | grep '^[<>]' | head -20 >&2
      saida=1
    else
      ok "repositório igual ao de antes, fora da pasta da execução"
    fi
  fi
  rm -rf "$TMP_EXEC"
  local dur=$(( $(date +%s) - INICIO_S ))
  if [ "$saida" -eq 0 ]; then ok "QA $MODO aprovado em $((dur / 60))min$((dur % 60))s ($PASTA_REL)"
  else erro "QA $MODO reprovado (código $saida) em $((dur / 60))min$((dur % 60))s ($PASTA_REL)"; fi
  exit "$saida"
}
trap finalizar EXIT
trap 'erro "interrompido"; CODIGO=130; exit 130' INT TERM

# --- 3. Portas dedicadas ------------------------------------------------------
for porta in "$API_PORTA" "$WEB_PORTA"; do
  node "$QA_LIB/porta-livre.cjs" "$porta" || falhar "a porta $porta está ocupada; não dá para provar que o processo que responde é o do QA. O Claude não foi chamado."
done
ok "portas $API_PORTA e $WEB_PORTA livres"

# --- 4. Banco: container, host, porta e nome ----------------------------------
# A porta precisa estar livre: o PostgreSQL que responder nela tem que ser o que este script sobe.
node "$QA_LIB/porta-livre.cjs" "$DB_PORTA" \
  || falhar "a porta $DB_PORTA está ocupada; não dá para provar que o PostgreSQL que responde é o do QA. O Claude não foi chamado."
(
  exec "$PG_BIN/postgres.exe" -D "$(nativo "$PG_DADOS")" -h "$DB_HOST" -p "$DB_PORTA"
) > "$TMP_EXEC/postgres.log" 2>&1 &
PG_PID=$!
for i in $(seq 1 60); do
  "$PG_BIN/pg_isready.exe" -h "$DB_HOST" -p "$DB_PORTA" -q && break
  kill -0 "$PG_PID" 2>/dev/null || { tail -10 "$TMP_EXEC/postgres.log" >&2; falhar "o PostgreSQL do QA não subiu."; }
  sleep 1
done
psql_qa() { PGPASSWORD="$DB_SENHA" "$PG_BIN/psql.exe" -h "$DB_HOST" -p "$DB_PORTA" -U "$DB_USUARIO" -d postgres -v ON_ERROR_STOP=1 -tA "$@"; }
# Prova de que quem responde em 5433 é o cluster de .qa-postgres/dados.
DIR_DADOS="$(psql_qa -c "SHOW data_directory" | tr -d '\r')" || falhar "não consegui consultar o PostgreSQL do QA."
[ "$(printf '%s' "$DIR_DADOS" | tr '\\' '/' | tr 'A-Z' 'a-z')" = "$(cygpath -m "$PG_DADOS" | tr 'A-Z' 'a-z')" ] \
  || falhar "o PostgreSQL em $DB_HOST:$DB_PORTA não é o cluster do QA. O Claude não foi chamado."
recriar_banco() {
  local nome="$1"
  [ "$nome" = "$BANCO" ] || falhar "recusado: o script só apaga e cria o banco $BANCO."
  [ "$DB_HOST" = "127.0.0.1" ] && [ "$DB_PORTA" = "5433" ] || falhar "recusado: host ou porta fora do QA."
  psql_qa -c "DROP DATABASE IF EXISTS ${BANCO} WITH (FORCE)" -c "CREATE DATABASE ${BANCO}" >/dev/null \
    || falhar "não consegui recriar o banco $BANCO."
}
recriar_banco "$BANCO"
ok "banco $BANCO recriado no PostgreSQL portátil do QA ($DB_HOST:$DB_PORTA, cluster .qa-postgres/dados)"

# --- 5. Código testado: worktree destacada no commit --------------------------
mkdir -p "$RAIZ/.qa-worktrees"
git worktree add --detach "$WORKTREE" "$COMMIT" >/dev/null 2>&1 || falhar "não consegui criar a worktree em $COMMIT"
ok "worktree em ${COMMIT:0:10}"

info "compilando a API (Release)..."
dotnet build "$(nativo "$WORKTREE/ApiProvaOnline/ApiProvaOnline/ApiProvaOnline.csproj")" -c Release -v q -nologo \
  > "$TMP_EXEC/build-api.log" 2>&1 || { tail -20 "$TMP_EXEC/build-api.log" >&2; falhar "a API não compilou"; }

info "instalando o frontend (npm ci)..."
( cd "$WORKTREE/frontend-next" && npm ci --no-audit --no-fund > "$TMP_EXEC/npm-ci.log" 2>&1 ) \
  || { tail -20 "$TMP_EXEC/npm-ci.log" >&2; falhar "npm ci falhou"; }

info "build de produção do frontend..."
( cd "$WORKTREE/frontend-next" && NEXT_PUBLIC_API_URL="${API_URL}/api" NEXT_TELEMETRY_DISABLED=1 \
    npm run build > "$TMP_EXEC/build-web.log" 2>&1 ) \
  || { tail -30 "$TMP_EXEC/build-web.log" >&2; falhar "o build do frontend falhou"; }

# --- 6. Credenciais sintéticas da execução ------------------------------------
ADMIN_EMAIL="admin-${CURTO}@qa.invalid"
ADMIN_SENHA="$(node -e "console.log(require('crypto').randomBytes(18).toString('base64url'))")"
JWT_KEY="$(node -e "console.log(require('crypto').randomBytes(48).toString('base64url'))")"
export QA_SEGREDOS="$ADMIN_SENHA
$JWT_KEY
$DB_SENHA"
# Arquivo de segredos do Playwright MCP: o agente digita QA_ADMIN_SENHA e o servidor troca
# pelo valor; nas respostas para o modelo, o valor volta a aparecer só como o nome.
printf 'QA_ADMIN_SENHA=%s\n' "$ADMIN_SENHA" > "$TMP_EXEC/segredos.env"

# --- 7. Sobe a API e o frontend -----------------------------------------------
for porta in "$API_PORTA" "$WEB_PORTA"; do
  node "$QA_LIB/porta-livre.cjs" "$porta" || falhar "a porta $porta foi ocupada durante a preparação. O Claude não foi chamado."
done

mkdir -p "$PASTA/servidores"
info "subindo a API em $API_URL..."
(
  cd "$WORKTREE/ApiProvaOnline/ApiProvaOnline" || exit 1
  exec env \
    ASPNETCORE_ENVIRONMENT=Development \
    ASPNETCORE_URLS="$API_URL" \
    ConnectionStrings__DefaultConnection="Host=${DB_HOST};Port=${DB_PORTA};Database=${BANCO};Username=${DB_USUARIO};Password=${DB_SENHA};Application Name=provaon-qa-${RUN_ID}" \
    AllowedOrigins__0="$WEB_URL" \
    Jwt__Key="$JWT_KEY" \
    Seed__AdminEmail="$ADMIN_EMAIL" \
    Seed__AdminPassword="$ADMIN_SENHA" \
    dotnet run --no-build --no-launch-profile -c Release
) > "$PASTA/servidores/api.log" 2>&1 &
API_PID=$!

info "subindo o frontend em $WEB_URL..."
(
  cd "$WORKTREE/frontend-next" || exit 1
  exec env NEXT_TELEMETRY_DISABLED=1 node node_modules/next/dist/bin/next start -p "$WEB_PORTA" -H 127.0.0.1
) > "$PASTA/servidores/web.log" 2>&1 &
WEB_PID=$!

esperar() {
  local url="$1" nome="$2" pid="$3" i
  for i in $(seq 1 120); do
    kill -0 "$pid" 2>/dev/null || falhar "$nome parou ao subir (veja $PASTA_REL/servidores)."
    curl -s --max-time 2 "$url" > /dev/null && return 0
    sleep 1
  done
  falhar "$nome não respondeu em 120 s ($url)."
}
esperar "$API_URL/swagger/index.html" "a API" "$API_PID"
esperar "$WEB_URL/" "o frontend" "$WEB_PID"
ok "API e frontend no ar"

# --- 8. Prova de isolamento (antes de chamar o Claude) -----------------------
info "prova de isolamento:"

# 8.1 A API em 5190 é a desta execução: o login do admin sintético funciona.
STATUS_LOGIN="$(node -e '
  const [url, email] = process.argv.slice(1);
  fetch(url, { method: "POST", headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email, senha: process.env.QA_SEGREDOS.split("\n")[0] }) })
    .then(async r => { const j = await r.json().catch(() => ({})); console.log(r.status + (j.token ? " com token" : " sem token")); })
    .catch(e => console.log("erro " + e.message));
' "$API_URL/api/Auth/login" "$ADMIN_EMAIL")"
info "  login do admin sintético em $API_URL: $STATUS_LOGIN"
[ "$STATUS_LOGIN" = "200 com token" ] || falhar "a API em $API_PORTA não aceitou o admin desta execução. O Claude não foi chamado."

# 8.2 Conexões desta API: existem e estão todas em provaon_qa.
APP_NAME="provaon-qa-${RUN_ID}"
CONEXOES="$(psql_qa -F ' | ' -c "SELECT pid, datname, application_name FROM pg_stat_activity WHERE application_name = '${APP_NAME}' ORDER BY pid")" \
  || falhar "não consegui consultar pg_stat_activity."
NO_BANCO="$(printf '%s\n' "$CONEXOES" | grep -c " | ${BANCO} | " || true)"
TOTAL="$(printf '%s\n' "$CONEXOES" | grep -c "${APP_NAME}" || true)"
printf '%s\n' "$CONEXOES" | sed 's/^/[qa]     /'
info "  conexões com application_name=$APP_NAME: $TOTAL, em $BANCO: $NO_BANCO"
[ "$TOTAL" -ge 1 ] || falhar "nenhuma conexão da API desta execução no PostgreSQL. O Claude não foi chamado."
[ "$TOTAL" -eq "$NO_BANCO" ] || falhar "há conexões da API desta execução fora de $BANCO. O Claude não foi chamado."

# 8.3 O JavaScript do build aponta só para a API desta execução.
ESTATICOS="$WORKTREE/frontend-next/.next/static"
grep -rqF "127.0.0.1:${API_PORTA}" "$ESTATICOS" || falhar "o build do frontend não contém 127.0.0.1:${API_PORTA}. O Claude não foi chamado."
if grep -rqF "localhost:5150" "$ESTATICOS"; then falhar "o build do frontend contém localhost:5150. O Claude não foi chamado."; fi
OUTRAS_APIS="$(grep -rhoE "https?://[A-Za-z0-9.\-]+(:[0-9]+)?/api" "$ESTATICOS" | sort -u | grep -vxF "${API_URL}/api" || true)"
[ -z "$OUTRAS_APIS" ] || falhar "o build do frontend contém outro endereço de API: $OUTRAS_APIS. O Claude não foi chamado."
info "  build do frontend: aponta para ${API_URL}/api e para nenhum outro endereço de API"
ok "isolamento provado"

# --- 9. Configuração do Claude -----------------------------------------------
PERMITIDAS_PW=(); for t in "${FERRAMENTAS_PLAYWRIGHT[@]}"; do PERMITIDAS_PW+=("mcp__playwright__$t"); done
BLOQUEADAS_PW=(); for t in "${FERRAMENTAS_BLOQUEADAS[@]}"; do BLOQUEADAS_PW+=("mcp__playwright__$t"); done
juntar() { local IFS=,; printf '%s' "$*"; }

node -e 'require("fs").writeFileSync(process.argv[1], JSON.stringify({
  raiz: process.argv[2], worktree: process.argv[3], pasta: process.argv[4], capturas: process.argv[5],
  segredos: process.argv[6], mcpModelo: process.argv[7], mcpSaida: process.argv[8], settingsSaida: process.argv[9],
  permitidasPlaywright: process.argv[10].split(","), agenteArquivo: process.argv[11], agentesSaida: process.argv[12] }))' \
  "$(nativo "$TMP_EXEC/gerar.json")" "$(nativo "$RAIZ")" "$(nativo "$WORKTREE")" "$(nativo "$PASTA")" \
  "$(nativo "$PASTA/capturas")" "$(nativo "$TMP_EXEC/segredos.env")" "$(nativo "$RAIZ/scripts/qa/mcp.template.json")" \
  "$(nativo "$PASTA/mcp.json")" "$(nativo "$PASTA/settings.json")" "$(juntar "${PERMITIDAS_PW[@]}")" \
  "$(nativo "$RAIZ/.claude/agents/qa-frontend.md")" "$(nativo "$PASTA/agentes.json")"
REGRA_PASTA="$(node "$QA_LIB/gerar-config.cjs" "$(nativo "$TMP_EXEC/gerar.json")")" || falhar "não consegui gerar mcp.json e settings.json"

node "$QA_LIB/conferir-permissoes.cjs" "$(nativo "$HOME/.claude/settings.json")" "$(nativo "$HOME/.claude/settings.local.json")" \
  "$(nativo "$WORKTREE/.claude/settings.json")" "$(nativo "$WORKTREE/.claude/settings.local.json")" \
  || falhar "uma configuração do Claude pré-aprova escrita ou ferramentas do Playwright; o QA não roda com ela."

PERMITIDAS_TODAS=(Read Grep Glob Write "${PERMITIDAS_PW[@]}")
ALLOWED=(Read Grep Glob "Edit(${REGRA_PASTA}/**)" "${PERMITIDAS_PW[@]}")
DISALLOWED=(Bash PowerShell Edit NotebookEdit WebFetch WebSearch "${BLOQUEADAS_PW[@]}")

# --- 10. Pedido ao agente -----------------------------------------------------
LISTA_ARQUIVOS="(modo completo: todas as telas)"
if [ "$MODO" = "rapido" ]; then
  if [ -n "$ARQUIVOS" ] && [ -f "$ARQUIVOS" ]; then
    LISTA_ARQUIVOS="$(grep -E '^(frontend-next|ApiProvaOnline)/' "$ARQUIVOS" | sed 's/^/- /')"
  else
    BASE="$(git merge-base "$COMMIT" origin/main 2>/dev/null || true)"
    [ -n "$BASE" ] && LISTA_ARQUIVOS="$(git diff --name-only "$BASE" "$COMMIT" | grep -E '^(frontend-next|ApiProvaOnline)/' | sed 's/^/- /')"
  fi
  [ -n "$LISTA_ARQUIVOS" ] || LISTA_ARQUIVOS="(nenhum arquivo de frontend-next/ ou ApiProvaOnline/)"
fi

if [ -n "$PROMPT_TESTE" ]; then
  TAREFA="$(cat "$PROMPT_TESTE")"
else
  TAREFA="Faça o QA exploratório de interface no modo ${MODO}, seguindo o seu roteiro, e grave relatorio.md e resultado.json na pasta da execução."
fi

PROMPT="$(cat <<EOF
Execução de QA do Prova-On.

- runId: ${RUN_ID}
- runId curto: ${CURTO}
- branch: ${BRANCH}
- commit: ${COMMIT}
- modo: ${MODO}
- frontend: ${WEB_URL}
- API: ${API_URL}
- pasta da execução: $(nativo "$PASTA")
- capturas: salvas sozinhas em capturas/ quando você passa só o nome do arquivo
- admin sintético: e-mail ${ADMIN_EMAIL}; no campo de senha digite exatamente QA_ADMIN_SENHA (o servidor do navegador troca pelo valor real, que você não vê)
- logins já usados pelo script neste minuto: 1
- arquivos alterados:
${LISTA_ARQUIVOS}

${TAREFA}
EOF
)"

ARGS=(
  -p "$PROMPT"
  --agents "$(nativo "$PASTA/agentes.json")"
  --agent qa-frontend
  --strict-mcp-config --mcp-config "$(nativo "$PASTA/mcp.json")"
  --tools "Read,Grep,Glob,Write"
  --disallowedTools "$(juntar "${DISALLOWED[@]}")"
  --allowedTools "$(juntar "${ALLOWED[@]}")"
  --permission-mode dontAsk
  --settings "$(nativo "$PASTA/settings.json")"
  --max-turns "$MAX_TURNS"
  --output-format stream-json --verbose
  --no-session-persistence
  --disable-slash-commands
)

node -e 'const a = process.argv.slice(1); require("fs").writeFileSync(a[0], JSON.stringify({
  claude: a[1], cwd: a[2], logBruto: a[3], logErros: a[4], timeoutMs: Number(a[5]) * 60000,
  permitidas: a[6].split(","), bloqueadas: a[7].split(","), marcador: a[8], servidorMcp: "playwright",
  args: JSON.parse(a[9]) }))' \
  "$(nativo "$TMP_EXEC/claude.json")" "$(nativo "$CLAUDE")" "$(nativo "$WORKTREE")" \
  "$(nativo "$TMP_EXEC/claude-bruto.jsonl")" "$(nativo "$TMP_EXEC/claude-erros.log")" "$LIMITE_MIN" \
  "$(juntar "${PERMITIDAS_TODAS[@]}")" "$(juntar "${BLOQUEADAS_PW[@]}")" "$MARCADOR" \
  "$(node -e 'console.log(JSON.stringify(process.argv.slice(1)))' -- "${ARGS[@]}")"

# --- 11. Claude ---------------------------------------------------------------
info "chamando o Claude (agente qa-frontend, limite ${LIMITE_MIN} min, até ${MAX_TURNS} turnos)..."
RESUMO_CLAUDE="$(timeout $(( LIMITE_MIN * 60 + 120 )) node "$QA_LIB/executar-claude.cjs" "$(nativo "$TMP_EXEC/claude.json")")"
CODIGO_CLAUDE=$?
printf '%s\n' "$RESUMO_CLAUDE" > "$PASTA/claude-resumo.json"

# Log higienizado (o bruto, com o que foi digitado, fica só no temporário e é apagado).
if [ -f "$TMP_EXEC/claude-bruto.jsonl" ]; then
  node "$QA_LIB/segredos.cjs" higienizar "$(nativo "$TMP_EXEC/claude-bruto.jsonl")" "$(nativo "$PASTA/claude.jsonl")"
fi
if [ -s "$TMP_EXEC/claude-erros.log" ]; then
  node "$QA_LIB/segredos.cjs" higienizar "$(nativo "$TMP_EXEC/claude-erros.log")" "$(nativo "$PASTA/claude-erros.log")"
fi

# --- 12. Validação ------------------------------------------------------------
FALHAS=0
info "verificação do Claude:"
printf '%s\n' "$RESUMO_CLAUDE" | node -e '
  let s = ""; process.stdin.on("data", d => s += d).on("end", () => {
    try { const r = JSON.parse(s);
      console.log(`[qa]   init: ${r.init}; marcador do qa-frontend: ${r.marcador}; servidores MCP: ${r.servidoresMcp.map(x => x.name + "=" + x.status).join(", ") || "nenhum"}`);
      console.log(`[qa]   ferramentas no init (${r.ferramentasNoInit.length}): ${r.ferramentasNoInit.join(", ")}`);
      console.log(`[qa]   resultado: ${r.resultado}; turnos: ${r.turnos}; chamadas negadas: ${r.negacoes}${r.ferramentasNegadas && r.ferramentasNegadas.length ? " (" + r.ferramentasNegadas.join(", ") + ")" : ""}`);
      if (r.motivo) console.log(`[qa]   motivo: ${r.motivo}`);
      if (r.tentativasForaDaLista && r.tentativasForaDaLista.length) console.log(`[qa]   aviso: tentou ferramentas que não existem na sessão (recusadas pelo Claude Code): ${r.tentativasForaDaLista.join(", ")}`);
    } catch { console.log("[qa]   sem resumo do Claude"); } });'
if [ "$CODIGO_CLAUDE" -ne 0 ]; then
  erro "o Claude não terminou bem (código $CODIGO_CLAUDE)."
  [ "$CODIGO_CLAUDE" -eq 124 ] && CODIGO=124 || CODIGO=3
  FALHAS=1
fi

info "origens acessadas (pelo log, independente do agente):"
if [ -f "$PASTA/claude.jsonl" ]; then
  node "$QA_LIB/origens-do-log.cjs" "$(nativo "$PASTA/claude.jsonl")" "$WEB_URL" "$API_URL" || { erro "acesso a origem fora do ambiente de QA."; FALHAS=1; }
fi

info "segredos no relatório, no JSON e nos nomes de arquivo:"
if node "$QA_LIB/segredos.cjs" procurar "$(nativo "$PASTA")"; then info "  nenhum encontrado"
else erro "segredo ou cabeçalho sensível encontrado; execução invalidada."; FALHAS=1; fi

info "resultado.json:"
node -e 'const a = process.argv.slice(1); require("fs").writeFileSync(a[0], JSON.stringify({
  pasta: a[1], runId: a[2], branch: a[3], commit: a[4], modo: a[5], inicioMs: Number(a[6]), origens: [a[7], a[8]] }))' \
  "$(nativo "$TMP_EXEC/validar.json")" "$(nativo "$PASTA")" "$RUN_ID" "$BRANCH" "$COMMIT" "$MODO" "$INICIO_MS" "$WEB_URL" "$API_URL"
node "$QA_LIB/validar-resultado.cjs" "$(nativo "$TMP_EXEC/validar.json")"
VALIDACAO=$?
case "$VALIDACAO" in
  0) ok "resultado válido, sem bug crítico" ;;
  4) erro "resultado válido, com bug crítico (veja $PASTA_REL/relatorio.md)"; FALHAS=1; [ "$CODIGO" -eq 1 ] && CODIGO=4 ;;
  *) erro "resultado inválido"; FALHAS=1 ;;
esac

if [ "$FALHAS" -eq 0 ]; then CODIGO=0
elif [ "$CODIGO" -eq 0 ]; then CODIGO=1; fi
exit "$CODIGO"
