#!/usr/bin/env bash
# Prepara o PostgreSQL portátil do QA (uma vez por máquina). Não precisa de Docker nem de
# administrador. Tudo fica em .qa-postgres/, fora do Git:
#   download/   o zip oficial da EnterpriseDB (conferido pelo SHA-256 abaixo)
#   pgsql/      os binários (sem pgAdmin, documentação, símbolos e cabeçalhos)
#   dados/      o cluster do QA, só em 127.0.0.1:5433, com autenticação scram-sha-256
#   senha       a senha do superusuário do cluster (nunca impressa)
#
# Uso: scripts/qa/preparar-postgres.sh
# Rodar de novo não apaga nada que já exista.

set -euo pipefail
export MSYS_NO_PATHCONV=1 MSYS2_ARG_CONV_EXCL="*"

readonly VERSAO="17.9-1"
readonly ZIP="postgresql-${VERSAO}-windows-x64-binaries.zip"
readonly URL="https://get.enterprisedb.com/postgresql/${ZIP}"
readonly SHA256="e4b31879202d87894375eee6cfc88adf5afbb030687a3674361d78e427357f24"
readonly SUPERUSUARIO="provaon_qa_admin"

RAIZ="$(git rev-parse --show-toplevel)"
BASE="$RAIZ/.qa-postgres"
nativo() { cygpath -w "$1"; }

mkdir -p "$BASE/download"
if [ ! -f "$BASE/download/$ZIP" ]; then
  echo "[qa] baixando $ZIP (~320 MB)..."
  curl -fSL -o "$BASE/download/$ZIP.parcial" "$URL"
  mv "$BASE/download/$ZIP.parcial" "$BASE/download/$ZIP"
fi
echo "$SHA256 *$BASE/download/$ZIP" | sha256sum -c --quiet - || {
  echo "[qa] SHA-256 do $ZIP não confere; apague $BASE/download e rode de novo." >&2; exit 1; }

if [ ! -x "$BASE/pgsql/bin/postgres.exe" ]; then
  echo "[qa] extraindo os binários..."
  rm -rf "$BASE/extracao"
  mkdir -p "$BASE/extracao"
  unzip -q "$BASE/download/$ZIP" -d "$BASE/extracao"
  # Só o servidor e o psql: sem pgAdmin, StackBuilder, documentação, símbolos e cabeçalhos.
  rm -rf "$BASE/extracao/pgsql/pgAdmin 4" "$BASE/extracao/pgsql/StackBuilder" "$BASE/extracao/pgsql/doc" \
    "$BASE/extracao/pgsql/symbols" "$BASE/extracao/pgsql/include"
  mv "$BASE/extracao/pgsql" "$BASE/pgsql"
  rmdir "$BASE/extracao"
fi
"$BASE/pgsql/bin/postgres.exe" --version

if [ ! -f "$BASE/dados/PG_VERSION" ]; then
  echo "[qa] criando o cluster em .qa-postgres/dados..."
  umask 077
  node -e "process.stdout.write(require('crypto').randomBytes(24).toString('base64url'))" > "$BASE/senha"
  "$BASE/pgsql/bin/initdb.exe" -D "$(nativo "$BASE/dados")" -U "$SUPERUSUARIO" \
    --pwfile="$(nativo "$BASE/senha")" --auth=scram-sha-256 -E UTF8 --locale=C > "$BASE/initdb.log" 2>&1 \
    || { tail -20 "$BASE/initdb.log" >&2; exit 1; }
  {
    echo ""
    echo "# QA do Prova-On: só loopback, porta própria."
    echo "listen_addresses = '127.0.0.1'"
    echo "port = 5433"
  } >> "$BASE/dados/postgresql.conf"
fi
echo "[qa] PostgreSQL portátil pronto (127.0.0.1:5433, superusuário $SUPERUSUARIO)."
