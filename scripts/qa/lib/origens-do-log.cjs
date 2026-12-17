// Segunda verificação de origens, independente do que o agente declarou:
// lê o stream-json e junta as URLs que aparecem nas chamadas e respostas do Playwright MCP
// (URL navegada, "Page URL" e a lista de requisições de rede).
// Uso: node origens-do-log.cjs <log.jsonl> <origem permitida>...
// Imprime as origens vistas. Sai com 1 se alguma não for permitida.
"use strict";
const fs = require("node:fs");

const [arquivo, ...permitidasArg] = process.argv.slice(2);
const permitidas = new Set(permitidasArg);
const vistas = new Set();
const idsPlaywright = new Set();

function origem(url) {
  try {
    const u = new URL(url);
    if (u.protocol === "about:" || u.protocol === "data:" || u.protocol === "blob:") return null;
    return u.origin;
  } catch { return null; }
}

function registrar(url) {
  const o = origem(url);
  if (o) vistas.add(o);
}

function textos(conteudo) {
  if (typeof conteudo === "string") return [conteudo];
  if (Array.isArray(conteudo)) return conteudo.flatMap((c) => (c && c.type === "text" ? [c.text] : []));
  return [];
}

for (const linha of fs.readFileSync(arquivo, "utf8").split("\n")) {
  if (!linha.trim()) continue;
  let m;
  try { m = JSON.parse(linha); } catch { continue; }
  for (const bloco of m.message?.content ?? []) {
    if (bloco.type === "tool_use" && String(bloco.name).startsWith("mcp__playwright__")) {
      idsPlaywright.add(bloco.id);
      if (bloco.input?.url) registrar(bloco.input.url);
    }
    if (bloco.type === "tool_result" && idsPlaywright.has(bloco.tool_use_id)) {
      for (const t of textos(bloco.content)) {
        for (const l of t.split("\n")) {
          const pagina = l.match(/Page URL:\s*(\S+)/);
          if (pagina) registrar(pagina[1]);
          const req = l.match(/^\s*(?:\d+\.\s*)?\[?(GET|POST|PUT|DELETE|PATCH|HEAD|OPTIONS)\]?\s+(\S+)/);
          if (req) registrar(req[2]);
        }
      }
    }
  }
}

const lista = [...vistas].sort();
process.stdout.write(`  origens no log: ${lista.join(", ") || "(nenhuma)"}\n`);
const estranhas = lista.filter((o) => !permitidas.has(o));
if (estranhas.length) {
  process.stdout.write(`  origens fora do ambiente de QA: ${estranhas.join(", ")}\n`);
  process.exit(1);
}
