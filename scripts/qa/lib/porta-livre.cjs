// Sai com 0 se a porta está livre em 127.0.0.1 (ninguém responde e dá para escutar nela).
// Uso: node porta-livre.cjs <porta>
"use strict";
const net = require("node:net");

const porta = Number(process.argv[2]);
if (!Number.isInteger(porta)) process.exit(2);

const conexao = net.connect({ host: "127.0.0.1", port: porta });
conexao.setTimeout(1500);
conexao.on("connect", () => { conexao.destroy(); process.exit(1); });
conexao.on("timeout", () => { conexao.destroy(); process.exit(1); });
conexao.on("error", () => {
  const servidor = net.createServer();
  servidor.once("error", () => process.exit(1));
  servidor.listen({ host: "127.0.0.1", port: porta, exclusive: true }, () => servidor.close(() => process.exit(0)));
});
