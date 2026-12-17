// Fotografia do repositório para provar que a execução não escreveu fora da pasta dela.
// Lista todo arquivo (inclusive ignorados, como node_modules e .env) com tamanho e data de
// modificação, menos .git e as pastas excluídas (a pasta da execução e a worktree temporária).
// Uso: node estado-repo.cjs <raiz> <saida> [pasta excluída]...
"use strict";
const fs = require("node:fs");
const path = require("node:path");

const [raiz, saida, ...excluidas] = process.argv.slice(2);
const fora = new Set(excluidas.map((p) => path.resolve(p).toLowerCase()));
fora.add(path.resolve(raiz, ".git").toLowerCase());

const linhas = [];
(function andar(dir) {
  let entradas;
  try { entradas = fs.readdirSync(dir, { withFileTypes: true }); } catch { return; }
  for (const e of entradas) {
    const p = path.join(dir, e.name);
    if (fora.has(path.resolve(p).toLowerCase())) continue;
    if (e.isDirectory()) { linhas.push(`d ${path.relative(raiz, p)}`); andar(p); continue; }
    let s;
    try { s = fs.lstatSync(p); } catch { continue; }
    linhas.push(`f ${path.relative(raiz, p)} ${s.size} ${Math.trunc(s.mtimeMs)}`);
  }
})(path.resolve(raiz));

linhas.sort();
fs.writeFileSync(saida, linhas.join("\n") + "\n");
