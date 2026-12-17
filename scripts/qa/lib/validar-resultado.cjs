// Valida o resultado.json gravado pelo agente nesta execução.
// Uso: node validar-resultado.cjs <config.json>
//   config: { pasta, runId, branch, commit, modo, inicioMs, origens[] }
// Códigos: 0 ok, 1 resultado inválido, 4 válido mas com bug crítico.
"use strict";
const fs = require("node:fs");
const path = require("node:path");

const cfg = JSON.parse(fs.readFileSync(process.argv[2], "utf8"));
const arquivo = path.join(cfg.pasta, "resultado.json");
const erros = [];

function sair() {
  if (erros.length) {
    for (const e of erros) process.stdout.write(`  - ${e}\n`);
    process.exit(1);
  }
}

const info = fs.statSync(arquivo, { throwIfNoEntry: false });
if (!info) { erros.push("resultado.json não foi produzido nesta execução"); sair(); }
if (info.mtimeMs < cfg.inicioMs) erros.push("resultado.json é anterior ao início desta execução");

let r;
try { r = JSON.parse(fs.readFileSync(arquivo, "utf8")); }
catch (e) { erros.push(`resultado.json não é JSON válido: ${e.message}`); sair(); }
if (!r || typeof r !== "object" || Array.isArray(r)) { erros.push("resultado.json não é um objeto"); sair(); }

const esquema = {
  runId: "string", branch: "string", commit: "string", modo: "string",
  iniciadoEm: "string", concluidoEm: "string", concluido: "boolean",
  criticos: "inteiro", altos: "inteiro", medios: "inteiro", baixos: "inteiro",
  errosConsole: "inteiro", requisicoesComFalha: "inteiro", fluxosComFalha: "inteiro",
  origensAcessadas: "lista", relatorio: "string",
};
for (const [campo, tipo] of Object.entries(esquema)) {
  const v = r[campo];
  const ok =
    tipo === "inteiro" ? Number.isInteger(v) && v >= 0 :
    tipo === "lista" ? Array.isArray(v) && v.every((x) => typeof x === "string") :
    typeof v === tipo;
  if (!ok) erros.push(`campo ${campo} ausente ou com tipo errado (esperado ${tipo})`);
}
sair();

for (const campo of ["runId", "branch", "commit", "modo"]) {
  if (r[campo] !== cfg[campo]) erros.push(`${campo} diferente do desta execução (esperado ${cfg[campo]}, veio ${r[campo]})`);
}
if (r.concluido !== true) erros.push("concluido não é true: o agente não terminou o roteiro");
for (const campo of ["iniciadoEm", "concluidoEm"]) {
  if (Number.isNaN(Date.parse(r[campo]))) erros.push(`${campo} não é uma data ISO válida`);
}

const relatorio = path.resolve(cfg.pasta, r.relatorio);
const dentro = path.relative(path.resolve(cfg.pasta), relatorio);
if (dentro.startsWith("..") || path.isAbsolute(dentro)) erros.push("relatorio aponta para fora da pasta da execução");
else if (!fs.existsSync(relatorio)) erros.push(`relatório ${r.relatorio} não existe na pasta da execução`);
else if (fs.statSync(relatorio).mtimeMs < cfg.inicioMs) erros.push("relatório é anterior ao início desta execução");

const permitidas = new Set(cfg.origens);
const estranhas = r.origensAcessadas.filter((o) => !permitidas.has(o));
if (estranhas.length) erros.push(`origens fora do ambiente de QA: ${estranhas.join(", ")}`);

sair();
process.stdout.write(
  `  críticos ${r.criticos}, altos ${r.altos}, médios ${r.medios}, baixos ${r.baixos}; ` +
  `erros de console ${r.errosConsole}, requisições com falha ${r.requisicoesComFalha}, fluxos com falha ${r.fluxosComFalha}\n`,
);
process.exit(r.criticos > 0 ? 4 : 0);
