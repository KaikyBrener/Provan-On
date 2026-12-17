// Sobe o Playwright MCP com o diretório de trabalho na pasta de capturas da execução.
//
// Por quê: na 0.0.87, arquivo com nome explícito (screenshot, snapshot, console, rede)
// é resolvido contra a "workspace root", e não contra o --output-dir. Com --ignore-roots,
// a raiz passa a ser o diretório de trabalho do servidor; mudando para capturas/, o acesso
// a arquivos do MCP fica preso a essa pasta (sem --allow-unrestricted-file-access).
//
// Uso: node iniciar-mcp.cjs <pasta-capturas> <argumentos do @playwright/mcp...>
"use strict";
const { spawn } = require("node:child_process");
const fs = require("node:fs");
const path = require("node:path");

const [pasta, ...args] = process.argv.slice(2);
if (!pasta || !fs.statSync(pasta, { throwIfNoEntry: false })?.isDirectory()) {
  process.stderr.write(`iniciar-mcp: pasta de capturas inexistente: ${pasta}\n`);
  process.exit(2);
}
process.chdir(pasta);

const npxCli = path.join(path.dirname(process.execPath), "node_modules", "npm", "bin", "npx-cli.js");
if (!fs.existsSync(npxCli)) {
  process.stderr.write(`iniciar-mcp: npx-cli.js não encontrado em ${npxCli}\n`);
  process.exit(2);
}

const filho = spawn(process.execPath, [npxCli, "-y", "@playwright/mcp@0.0.87", ...args], {
  stdio: "inherit",
  windowsHide: true,
});
filho.on("exit", (codigo, sinal) => process.exit(codigo ?? (sinal ? 1 : 0)));
for (const s of ["SIGINT", "SIGTERM"]) process.on(s, () => filho.kill(s));
