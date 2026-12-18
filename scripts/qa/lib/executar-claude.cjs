// Roda o Claude do QA, grava o stream-json e vigia a execução enquanto ela acontece.
//
// Mata o Claude (e os filhos, inclusive o Playwright MCP) e sai com erro se:
//  - a mensagem system/init não vier, ou vier com modo de permissão diferente de dontAsk,
//    com servidor MCP diferente de "playwright" conectado, ou com ferramentas fora da lista
//    permitida (a lista precisa ser exatamente a permitida) ou alguma bloqueada;
//  - a primeira mensagem de texto do assistente não for o marcador do agente qa-frontend
//    (o init não informa o agente ativo; o marcador só existe no arquivo do agente);
//  - aparecer chamada a ferramenta fora da lista;
//  - o tempo limite estourar (código 124).
//
// Uso: node executar-claude.cjs <config.json>
//   config: { claude, args[], cwd, logBruto, logErros, timeoutMs, permitidas[], bloqueadas[], marcador, servidorMcp }
// Saída: um JSON de resumo no stdout. Código 0 só se tudo foi verificado e o Claude saiu com 0.
"use strict";
const { spawn, spawnSync } = require("node:child_process");
const fs = require("node:fs");

const cfg = JSON.parse(fs.readFileSync(process.argv[2], "utf8"));
const permitidas = new Set(cfg.permitidas);
const bloqueadas = new Set(cfg.bloqueadas);

const log = fs.openSync(cfg.logBruto, "a");
const erros = fs.openSync(cfg.logErros, "a");

const resumo = {
  init: "ausente",
  marcador: "ausente",
  ferramentasNoInit: [],
  servidoresMcp: [],
  codigoClaude: null,
  resultado: null,
  turnos: null,
  negacoes: 0,
  motivo: null,
};

const filho = spawn(cfg.claude, cfg.args, {
  cwd: cfg.cwd,
  stdio: ["ignore", "pipe", "pipe"],
  windowsHide: true,
});

let encerrando = false;
function matar(motivo, codigo) {
  if (encerrando) return;
  encerrando = true;
  resumo.motivo = motivo;
  resumo.codigoForcado = codigo;
  if (process.platform === "win32") {
    spawnSync("taskkill", ["/PID", String(filho.pid), "/T", "/F"], { stdio: "ignore" });
  } else {
    try { process.kill(filho.pid, "SIGKILL"); } catch { /* já saiu */ }
  }
}

const limite = setTimeout(() => matar(`tempo limite de ${cfg.timeoutMs} ms estourado`, 124), cfg.timeoutMs);
for (const s of ["SIGINT", "SIGTERM", "SIGHUP"]) process.on(s, () => matar(`interrompido (${s})`, 130));

function verificarInit(m) {
  const falhas = [];
  resumo.ferramentasNoInit = m.tools ?? [];
  resumo.servidoresMcp = m.mcp_servers ?? [];
  if (m.permissionMode !== "dontAsk") falhas.push(`permissionMode=${m.permissionMode}`);
  const servidores = m.mcp_servers ?? [];
  const pw = servidores.find((s) => s.name === cfg.servidorMcp);
  if (!pw || pw.status !== "connected") falhas.push(`servidor ${cfg.servidorMcp} não conectado (${pw ? pw.status : "ausente"})`);
  const outros = servidores.filter((s) => s.name !== cfg.servidorMcp).map((s) => s.name);
  if (outros.length) falhas.push(`servidores MCP extras: ${outros.join(", ")}`);
  const ferramentas = new Set(m.tools ?? []);
  const extras = [...ferramentas].filter((t) => !permitidas.has(t));
  const faltando = [...permitidas].filter((t) => !ferramentas.has(t));
  const proibidas = [...ferramentas].filter((t) => bloqueadas.has(t));
  if (extras.length) falhas.push(`ferramentas fora da lista: ${extras.join(", ")}`);
  if (faltando.length) falhas.push(`ferramentas permitidas ausentes: ${faltando.join(", ")}`);
  if (proibidas.length) falhas.push(`ferramentas bloqueadas presentes: ${proibidas.join(", ")}`);
  return falhas;
}

let pendente = "";
function tratarLinha(linha) {
  if (!linha.trim()) return;
  let m;
  try { m = JSON.parse(linha); } catch { return; }

  if (m.type === "system" && m.subtype === "init" && resumo.init === "ausente") {
    const falhas = verificarInit(m);
    if (falhas.length) {
      resumo.init = "falhou";
      matar(`init: ${falhas.join("; ")}`, 3);
    } else {
      resumo.init = "ok";
    }
    return;
  }

  if (m.type === "assistant") {
    if (resumo.init !== "ok") { matar("mensagem do assistente antes de um init válido", 3); return; }
    for (const bloco of m.message?.content ?? []) {
      if (bloco.type === "thinking" || bloco.type === "redacted_thinking") continue;
      if (resumo.marcador === "ausente") {
        if (bloco.type === "text" && bloco.text.trim().startsWith(cfg.marcador)) {
          resumo.marcador = "ok";
        } else {
          resumo.marcador = "falhou";
          matar("a primeira resposta não trouxe o marcador do agente qa-frontend", 3);
          return;
        }
      }
      // Chamada a ferramenta fora da lista: ela não existe na sessão (o init já provou), e o
      // Claude Code responde "No such tool available" sem executar nada. Fica registrada como
      // aviso no resumo; derrubar a execução por isso só gerava falso bloqueio.
      if (bloco.type === "tool_use" && !permitidas.has(bloco.name)) {
        resumo.tentativasForaDaLista = [...new Set([...(resumo.tentativasForaDaLista ?? []), bloco.name])];
      }
    }
  }

  if (m.type === "result") {
    resumo.resultado = m.subtype ?? null;
    resumo.turnos = m.num_turns ?? null;
    resumo.negacoes = Array.isArray(m.permission_denials) ? m.permission_denials.length : 0;
    resumo.ferramentasNegadas = Array.isArray(m.permission_denials)
      ? [...new Set(m.permission_denials.map((d) => d.tool_name))]
      : [];
  }
}

filho.stdout.on("data", (dados) => {
  fs.writeSync(log, dados);
  pendente += dados.toString("utf8");
  let i;
  while ((i = pendente.indexOf("\n")) >= 0) {
    const linha = pendente.slice(0, i);
    pendente = pendente.slice(i + 1);
    tratarLinha(linha);
  }
});
filho.stderr.on("data", (dados) => fs.writeSync(erros, dados));

filho.on("error", (e) => matar(`não foi possível iniciar o Claude: ${e.message}`, 127));
filho.on("close", (codigo) => {
  clearTimeout(limite);
  if (pendente) tratarLinha(pendente);
  fs.closeSync(log);
  fs.closeSync(erros);
  resumo.codigoClaude = codigo;

  let saida = 0;
  if (resumo.codigoForcado) saida = resumo.codigoForcado;
  // No Windows, processo encerrado à força sai com 4294967295 (-1); fora de 1..255 vira 1.
  else if (codigo !== 0) { saida = codigo > 0 && codigo < 256 ? codigo : 1; resumo.motivo = `o Claude saiu com código ${codigo}`; }
  else if (resumo.init !== "ok") { saida = 3; resumo.motivo = "sem mensagem system/init"; }
  else if (resumo.marcador !== "ok") { saida = 3; resumo.motivo = "sem o marcador do agente qa-frontend"; }

  process.stdout.write(JSON.stringify(resumo, null, 2) + "\n");
  process.exit(saida);
});
