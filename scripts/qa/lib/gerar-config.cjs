// Gera o mcp.json e o settings.json de uma execução a partir dos modelos versionados.
// Uso: node gerar-config.cjs <entrada.json>
//   entrada: { raiz, worktree, pasta, capturas, segredos, mcpModelo, mcpSaida, settingsSaida,
//              permitidasPlaywright[] }
"use strict";
const fs = require("node:fs");
const path = require("node:path");

const e = JSON.parse(fs.readFileSync(process.argv[2], "utf8"));

// Caminho no formato das regras de permissão: no Windows o Claude normaliza para POSIX
// (C:\Users\x vira /c/Users/x) e "//" no começo marca caminho absoluto.
function regra(p) {
  let s = path.resolve(p).replace(/\\/g, "/");
  const drive = s.match(/^([A-Za-z]):\/(.*)$/);
  if (drive) s = `/${drive[1].toLowerCase()}/${drive[2]}`;
  return `/${s}`;
}

// --- mcp.json ---------------------------------------------------------------
const substituicoes = {
  __NODE__: process.execPath,
  __LANCADOR__: path.join(e.raiz, "scripts", "qa", "lib", "iniciar-mcp.cjs"),
  __CAPTURAS__: e.capturas,
  __SEGREDOS__: e.segredos,
};
const mcp = JSON.parse(fs.readFileSync(e.mcpModelo, "utf8"), (_k, v) =>
  typeof v === "string" && v in substituicoes ? substituicoes[v] : v,
);
fs.writeFileSync(e.mcpSaida, JSON.stringify(mcp, null, 2));

// --- settings.json ----------------------------------------------------------
// Escrita: só a pasta da execução. Deny explícito para todo o resto do repositório (cada
// entrada da raiz, menos qa-reports/), para a worktree testada e para as configurações do
// Claude. A pasta da execução fica dentro de qa-reports/, que não é negada; as outras
// execuções em qa-reports/ são cobertas pela comparação do estado do repositório no fim.
// Arquivo novo na raiz não tem regra própria (um "raiz/*" casaria com qa-reports/ inteira);
// esse caso fica com o dontAsk + allow único e com a comparação do estado no fim.
const negadas = fs
  .readdirSync(e.raiz, { withFileTypes: true })
  .filter((d) => d.name !== "qa-reports")
  .map((d) => `Edit(${regra(path.join(e.raiz, d.name))}${d.isDirectory() ? "/**" : ""})`);
negadas.push(`Edit(${regra(e.worktree)}/**)`);
negadas.push("Edit(~/.claude/**)", "Edit(~/.claude.json)");
negadas.push("Read(//**/.env)", "Read(//**/.env.*)", "Read(~/.claude/**)", "Read(~/.claude.json)");
negadas.push(`Read(${regra(e.segredos)})`);
// Senha e dados do PostgreSQL portátil do QA.
negadas.push(`Read(${regra(path.join(e.raiz, ".qa-postgres"))}/**)`);
negadas.push("Bash", "PowerShell", "WebFetch", "WebSearch", "NotebookEdit");

const settings = {
  permissions: {
    defaultMode: "dontAsk",
    allow: ["Read", "Grep", "Glob", `Edit(${regra(e.pasta)}/**)`, ...e.permitidasPlaywright],
    deny: negadas,
  },
};
fs.writeFileSync(e.settingsSaida, JSON.stringify(settings, null, 2));

// --- agentes.json -------------------------------------------------------------
// O agente vem da versão do script (raiz), e não do commit testado: um commit antigo pode
// não ter .claude/agents/qa-frontend.md, ou ter outra versão dele. Vai por --agents.
const md = fs.readFileSync(e.agenteArquivo, "utf8").replace(/\r\n/g, "\n");
const partes = md.match(/^---\n([\s\S]*?)\n---\n([\s\S]*)$/);
if (!partes) throw new Error(`frontmatter inválido em ${e.agenteArquivo}`);
const campo = (nome) => (partes[1].match(new RegExp(`^${nome}:\\s*(.*)$`, "m")) || [])[1]?.trim();
const nomeAgente = campo("name");
fs.writeFileSync(
  e.agentesSaida,
  JSON.stringify({
    [nomeAgente]: {
      description: campo("description"),
      tools: campo("tools").split(",").map((t) => t.trim()).filter(Boolean),
      prompt: partes[2].trim(),
    },
  }, null, 2),
);
process.stdout.write(regra(e.pasta) + "\n");
