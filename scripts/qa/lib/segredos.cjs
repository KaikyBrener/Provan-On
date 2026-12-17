// Segredos da execução: os valores vêm da variável QA_SEGREDOS (um por linha), nunca da linha de comando.
//
//   node segredos.cjs higienizar <log-bruto> <log-final>
//     Copia o log trocando cada segredo, todo JWT (eyJ...), "Bearer <valor>" e os valores de
//     cabeçalhos Authorization/Cookie por [REDACTED].
//
//   node segredos.cjs procurar <pasta>
//     Procura no relatório, no resultado e nos nomes de arquivo da pasta: os segredos, JWT,
//     "Bearer ", "Authorization" e "Cookie". Sai com 1 se achar (sem imprimir o valor).
"use strict";
const fs = require("node:fs");
const path = require("node:path");

const segredos = (process.env.QA_SEGREDOS ?? "").split("\n").map((s) => s.trim()).filter((s) => s.length >= 6);
const JWT = /eyJ[A-Za-z0-9_-]{8,}(?:\.[A-Za-z0-9_-]*){0,2}/g;

const [comando, a, b] = process.argv.slice(2);

if (comando === "higienizar") {
  let texto = fs.readFileSync(a, "utf8");
  for (const s of segredos) texto = texto.split(s).join("[REDACTED]");
  texto = texto
    .replace(JWT, "[REDACTED]")
    .replace(/Bearer\s+[A-Za-z0-9._~+/=-]+/g, "Bearer [REDACTED]")
    .replace(/((?:authorization|cookie|set-cookie)\\?"?\s*[:=]\s*\\?"?)[^"\\\n]+/gi, "$1[REDACTED]");
  fs.writeFileSync(b, texto);
  process.exit(0);
}

if (comando === "procurar") {
  const achados = [];
  const arquivos = [];
  (function andar(dir) {
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
      const p = path.join(dir, e.name);
      arquivos.push(p);
      if (e.isDirectory()) andar(p);
    }
  })(a);

  const regras = [
    ["JWT", (t) => /eyJ[A-Za-z0-9_-]{8,}/.test(t)],
    ["Bearer", (t) => t.includes("Bearer ")],
    ["Authorization", (t) => t.includes("Authorization")],
    ["Cookie", (t) => t.includes("Cookie")],
    ["senha ou chave da execução", (t) => segredos.some((s) => t.includes(s))],
  ];

  for (const p of arquivos) {
    const nome = path.relative(a, p);
    for (const [rotulo, teste] of regras) if (teste(nome)) achados.push(`${rotulo} no nome de arquivo ${nome}`);
  }
  for (const nome of ["relatorio.md", "resultado.json"]) {
    const p = path.join(a, nome);
    if (!fs.existsSync(p)) continue;
    const t = fs.readFileSync(p, "utf8");
    for (const [rotulo, teste] of regras) if (teste(t)) achados.push(`${rotulo} em ${nome}`);
  }
  if (achados.length) {
    for (const x of achados) process.stdout.write(`  - ${x}\n`);
    process.exit(1);
  }
  process.exit(0);
}

process.stderr.write("uso: segredos.cjs higienizar <in> <out> | procurar <pasta>\n");
process.exit(2);
