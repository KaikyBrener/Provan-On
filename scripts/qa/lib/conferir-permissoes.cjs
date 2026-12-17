// As regras "allow" das configurações do usuário e do projeto se somam às da execução.
// Uma regra que pré-aprove escrita (Edit/Write/NotebookEdit) furaria a restrição de escrita
// só na pasta da execução; uma que pré-aprove ferramentas do servidor "playwright" furaria a
// lista de ferramentas. Este script falha se encontrar alguma.
// Uso: node conferir-permissoes.cjs <arquivo de settings>...
"use strict";
const fs = require("node:fs");

const problemas = [];
const avisos = [];
for (const arquivo of process.argv.slice(2)) {
  if (!fs.existsSync(arquivo)) continue;
  let cfg;
  try { cfg = JSON.parse(fs.readFileSync(arquivo, "utf8")); }
  catch { problemas.push(`${arquivo}: JSON inválido`); continue; }
  for (const regra of cfg.permissions?.allow ?? []) {
    if (/^(Edit|Write|NotebookEdit|MultiEdit)\b/.test(regra)) problemas.push(`${arquivo}: allow "${regra}" pré-aprova escrita`);
    if (/^mcp__playwright/.test(regra)) problemas.push(`${arquivo}: allow "${regra}" pré-aprova ferramenta do Playwright`);
    if (regra === "*" || regra === "mcp__*") problemas.push(`${arquivo}: allow "${regra}" pré-aprova tudo`);
  }
  if (cfg.permissions?.defaultMode === "bypassPermissions") problemas.push(`${arquivo}: defaultMode bypassPermissions`);
  if (cfg.hooks && Object.keys(cfg.hooks).length) avisos.push(`${arquivo}: tem hooks; eles rodam também na sessão do QA`);
}
for (const a of avisos) process.stdout.write(`  aviso: ${a}\n`);
if (problemas.length) {
  for (const p of problemas) process.stdout.write(`  - ${p}\n`);
  process.exit(1);
}
