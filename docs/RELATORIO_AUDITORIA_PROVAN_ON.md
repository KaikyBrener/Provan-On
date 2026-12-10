# Relatório de Auditoria — Provan-On

**Data:** 09/12/2026
**Repositório:** `KaikyBrener/Provan-On`. Foram analisadas as branches `main` (commit `4381d1d`, 04/11/2026), `dev` (`9cd0b10`, 15/08/2026), `DEV` (`9eeb6c4`, 13/08/2026) e `fix/connection-string-env` (`88f35f9`, 04/11/2026).
**Aplicação publicada:** https://provan-on.vercel.app/
**Escopo:** só auditoria. Nenhum arquivo do projeto foi alterado, nada foi commitado ou publicado, nenhuma migration foi executada e nenhum banco foi acessado. Este relatório é o único arquivo criado.

Convenções usadas nos achados:

- **Comprovado**: verificado no código ou executado. A evidência está citada.
- **Provável**: a leitura do código indica o problema, mas a confirmação depende de executar a API contra um banco, o que não foi possível (seção 2.4).
- **Não verificado**: depende de algo a que não tive acesso, como o painel do Railway ou o banco de produção.

Credenciais encontradas são citadas por arquivo e linha, nunca pelo valor.

---

## 1. Resumo executivo

O Provan-On tem **duas bases de código diferentes no mesmo repositório**, e essa é a descoberta mais importante desta auditoria.

| | `main` (o que está publicado) | `dev` / `DEV` (não publicada, não mesclada) |
| --- | --- | --- |
| Backend | ASP.NET Core 8, SQL montado à mão com `MySql.Data`, 8 controllers sem autenticação | ASP.NET Core 8, EF Core 8 + Pomelo (MySQL), JWT com perfis, BCrypt, FluentValidation, rate limiting, middleware de erro, migrations, 13 testes unitários |
| Frontend | HTML/CSS/JS puro (21 páginas), boa parte é maquete | Next.js 16 + React 19 + TypeScript + Tailwind + React Query (`frontend-next/`, 27 telas/componentes) |
| Estado | Protótipo publicado com falhas críticas de segurança | Refatoração bem encaminhada, mas o frontend não conversa com o backend (contratos quebrados) |

As branches `dev` e `DEV` têm **histórico independente** do `main` (`git merge-base` não encontra ancestral comum). A correção feita em novembro (`e233141`, string de conexão em variável de ambiente) entrou só no `main`, e a correção do `CloseConnection` (`88f35f9`) ficou numa branch não mesclada. O trabalho está fragmentado em quatro lugares.

**Estágio atual:**

- `main`: protótipo publicado.
- `dev`: desenvolvimento inicial avançado. O backend está próximo de um MVP; o frontend ainda não integra.

Nenhuma das duas está pronta para instituições reais.

**Pontos fortes:**

- O backend da `dev` já resolve a maior parte das falhas críticas do `main`: SQL parametrizado via EF Core, hash de senha, JWT com papéis e checagem de dono da prova.
- O modelo de dados é coerente com o domínio.
- O frontend da `dev` é componentizado e tipado, e passa no `tsc` sem erros.

**Problemas principais:**

1. **Produção (`main`) insegura**:
   - 37 SQLs vulneráveis a injeção;
   - 40 endpoints sem autenticação;
   - senhas em texto puro;
   - credencial do banco no histórico do Git (não sei se foi trocada);
   - .NET 8 sem suporte desde 10/11/2026.
2. **Frontend e backend da `dev` não se falam**: login, envio de respostas e correção chamam rotas e campos que não existem.
3. **Segurança das avaliações na `dev`**:
   - a identidade do aluno depende só de nome + data de nascimento;
   - a resposta da API provavelmente revela o gabarito;
   - o rate limit bloqueia uma turma inteira que esteja atrás do mesmo IP da escola.
4. **Dependências**:
   - o npm audit do frontend aponta 1 vulnerabilidade crítica (Next.js) e 5 altas;
   - o provedor MySQL do EF Core (Pomelo) não tem versão para EF Core 10;
   - AutoMapper 16 exige licença.

**Recomendação central:** não reescrever. Adotar a `dev` como base, corrigir seus problemas, migrar para .NET 10 e substituir o `main` só depois de testes de integração passarem. Em paralelo, conter os riscos do que está em produção.

---

## 2. Diagnóstico atual

### 2.1 O que funciona (comprovado)

- O site do Vercel responde. Em 09/12/2026 a raiz retornou a página "Redirecionando...", e em 10/2026 as páginas `Cadastroaluno.html` e `Prova.html` abriram.
- `main`:
  - o login de professor aponta para a API no Railway (`Prova-On-Web/scripts/login.js:22`);
  - a string de conexão saiu do código (`ApiProvaOnline/ApiProvaOnline/DbConnection.cs:10-13`).
- `dev`:
  - o TypeScript compila sem erros (`npx tsc --noEmit`, exit 0);
  - `npm ci` instala as 422 dependências.

### 2.2 O que está incompleto ou errado

- **`main`**: o fluxo do aluno grava as respostas só no navegador (`Prova-On-Web/scripts/prova.js:54`), o cadastro do aluno envia para `jsonplaceholder.typicode.com` (`cadastraraluno.js:26`), e a criação de prova e a correção são telas de demonstração.
- **`dev`**: o backend é funcionalmente completo para provas objetivas, mas o frontend chama rotas e campos errados (seção 7.3). Na prática, nenhum fluxo da `dev` funciona de ponta a ponta.

### 2.3 Comandos executados e resultados

| Comando ou verificação | Resultado |
| --- | --- |
| `git clone` + `git fetch` de todas as branches | 15 commits no `main`, 1 em `dev`, 1 em `DEV`, 2 em `fix/connection-string-env`; `dev`/`DEV` sem ancestral comum com `main` |
| Varredura de segredos no histórico de todas as branches (valores mascarados) | Senhas de banco em 4 commits do `main` (2025) e senha local + chave JWT em `DEV:ApiProvaOnline/ApiProvaOnline/appsettings.json:10,13` |
| `grep` de padrões no `main` | 37 SQLs por interpolação, 0 `[Authorize]`, 11 URLs `localhost:7141` em 9 scripts |
| `npm ci` em `frontend-next/` (dev) | OK, 422 pacotes |
| `npx tsc --noEmit` | 0 erros |
| `npx eslint .` | 22 problemas: 14 erros (10 `no-explicit-any`, 4 `set-state-in-effect`) e 8 avisos |
| `npx next build` | Falhou porque `next/font/google` não alcançou `fonts.googleapis.com` (bloqueio de rede deste ambiente, não do código) |
| `npm audit --omit=dev` | 6 vulnerabilidades: `next` 16.3.1 crítica; `axios` 1.19.0, `zod` 4.4.3, `sharp`, `follow-redirects` e `source-map-js` altas. Todas com correção disponível |
| `dotnet restore`/`build`/`test` (SDK 8.0.134 e 10.0.115 instalados) | **Não executado**: `api.nuget.org` está bloqueado pela rede deste ambiente, então não há como restaurar pacotes |
| WebFetch da API no Railway (`/swagger/index.html`) | Falhou, então não foi possível confirmar se a API está no ar |
| Verificador de links do frontend `main` (script próprio) | 5 destinos quebrados: `CadastroAluno.html`, `prova.html` (diferença de maiúsculas), `pagina_agradecimento.html`, `Perfil.html`, `Cadastro.html` |

### 2.4 Limitações desta auditoria

- **Backend sem compilar e sem testes executados**: o NuGet está bloqueado neste ambiente. Para liberar, autorize `api.nuget.org` em claude.ai → Settings → Capabilities, ou rode `dotnet build` e `dotnet test` na sua máquina.
- **Nenhum teste em navegador nem contra banco real.** Itens de comportamento em tempo de execução estão marcados como "Provável".
- **Sem acesso ao Railway**: não verifiquei se a senha vazada foi trocada nem a versão real do MySQL.

---

## 3. Stack identificada

| Camada | `main` | `dev` | Evidência |
| --- | --- | --- | --- |
| Runtime | .NET 8 (`net8.0`) | .NET 8 | `ApiProvaOnline.csproj:4` nas duas |
| Acesso a dados | `MySql.Data` 9.3.0, SQL manual | EF Core 8.0.13 + `Pomelo.EntityFrameworkCore.MySql` 8.0.2 | `.csproj` |
| Autenticação | nenhuma | JWT Bearer 8.0.11, BCrypt.Net-Next 4.2.0 | `dev: Program.cs:91-117` |
| Validação | nenhuma | FluentValidation 11.3.0 | `dev: Program.cs:151-152` |
| Mapeamento | — | AutoMapper 16.1.1 | `dev: .csproj:11` |
| Logs | console padrão | Serilog 10 (console + arquivo) | `dev: Program.cs:15-18` |
| API docs | Swashbuckle 6.6.2, sempre ligado | Swashbuckle 6.6.2, só em Development | `main: Program.cs:31-32`; `dev: Program.cs:201-205` |
| Testes | nenhum | xUnit 2.9.3, Moq, FluentAssertions; 13 testes | `ApiProvaOnline.Tests` |
| Banco | MySQL (Railway; versão não verificada) | MySQL, com `ServerVersion.Parse("8.0.21-mysql")` | `dev: Program.cs:66` |
| Frontend | HTML/CSS/JS + Bootstrap + axios via CDN sem versão | Next.js 16.3.1, React 19.2.8, TS 5, Tailwind 4, React Query 5, RHF + Zod | `frontend-next/package.json` |
| Infra | Dockerfile multi-stage (só no `main`), API no Railway, site no Vercel | sem Dockerfile, sem CI | `Dockerfile` |

---

## 4. Skills disponíveis e utilizadas

### 4.1 Inventário inicial

- `./.claude/skills/` no repositório: **não existe**.
- `~/.claude/skills/`: só skills sincronizadas da conta (documentos, navegador, pesquisa, `skill-front-end` e outras). Nenhuma era de engenharia de backend, segurança, banco ou DevOps.
- Plugins já instalados: `design` (acessibilidade, crítica de design, design system), `marketing` e `figma`.
- O caminho `C:\Users\<usuario>\.claude\skills\` não se aplica: este ambiente é Linux, na nuvem.

### 4.2 Marketplace oficial e instalação

Adicionei o marketplace `anthropics/claude-plugins-official` (316 plugins no commit `4f1a475`, de 09/12/2026) e instalei os plugins abaixo com `--scope user`.

Para cada plugin conferi a origem, o `plugin.json`, os hooks, o `.mcp.json` e os scripts. Os de repositórios externos foram inspecionados no SHA fixado pelo marketplace.

| Plugin | Origem | O que traz | Riscos observados | Instalado |
| --- | --- | --- | --- | --- |
| `claude-security` 0.13.1 | Anthropic (`./plugins/claude-security`) | Skill de varredura de segurança com agentes verificadores | Hooks em `PreToolUse(Bash)` que **bloqueiam** comandos perigosos dos próprios agentes; scripts Python locais; sem rede além do GitHub CLI opcional | Sim |
| `feature-dev` 1.0.1 | Anthropic | Agentes `code-explorer`, `code-architect`, `code-reviewer` | Só prompts (Markdown) | Sim |
| `pr-review-toolkit` 1.0.1 | Anthropic | Agentes `silent-failure-hunter`, `pr-test-analyzer`, `type-design-analyzer` etc. | Só prompts | Sim |
| `csharp-lsp` 1.0.0 | Anthropic | Configura o language server `csharp-ls` | Exige o binário `csharp-ls` (dotnet tool) | Sim, sem o binário |
| `typescript-lsp` 1.0.0 | Anthropic | Configura `typescript-language-server` | Exige o binário | Sim, com o binário 6.1.0 |
| `playwright` | Microsoft (via marketplace oficial) | Servidor MCP `@playwright/mcp@latest` via `npx` | Baixa o pacote na primeira execução (`@latest`, sem versão fixa) | Sim |
| `cloudflare` 1.0.4 | Cloudflare (`cloudflare/skills` @ `cbf893b`) | 24 skills (Workers, Containers, Hyperdrive, R2, Next.js) + MCP remoto `mcp.cloudflare.com` | Os scripts de `turnstile-spin` usam token da Cloudflare, mas só se invocados; nenhum hook | Sim |
| `microsoft-docs` 0.3.1 | Microsoft (`MicrosoftDocs/mcp` @ `f0a9478`) | MCP remoto `learn.microsoft.com/api/mcp` + 3 skills | Só leitura de documentação | Sim |

Avaliados e **não instalados**:

- `security-guidance` (Anthropic): roda hooks em toda edição e no `Stop`, e instala o Agent SDK via pip no `SessionStart`. Serve para revisar código que o Claude escreve, não para auditar. Seria redundante nesta etapa.
- `neon` (Neon): específico do fornecedor e exige login no MCP. Para comparar provedores, usei a documentação oficial de cada um.
- `frontend-design` (Anthropic): já disponível como skill da conta.
- `railway`, `supabase`: úteis só se você escolher esses provedores.

Dependências complementares:

- `typescript-language-server` 6.1.0: instalado via npm.
- .NET SDK 8.0.134 e 10.0.115: instalados via apt (pacotes do Ubuntu 24.04).
- `csharp-ls`: **não instalado**, porque `api.nuget.org` está bloqueado.

Todos os 8 plugins aparecem como `√ enabled` em `claude plugin list`.

### 4.3 Uso efetivo

| Skill ou plugin | Instalado | Usado | Onde | Contribuição | Manter? |
| --- | --- | --- | --- | --- | --- |
| `design:accessibility-review` | Sim (prévio) | Sim, via ferramenta Skill | Seção 17 | Checklist WCAG 2.1 AA aplicado às páginas | Sim |
| `cloudflare` (`cloudflare`, `nextjs-on-cloudflare`, `frameworks-on-cloudflare`; referências de `containers` e `hyperdrive`) | Sim | Instruções lidas dos arquivos instalados e aplicadas | Seções 8 e 12 | Recomendação Workers + Static Assets; vinext/OpenNext para Next.js; Hyperdrive só para Workers | Sim |
| `claude-security` | Sim | Parcial: apliquei os princípios do `role.md` (risco prático, verificação adversarial dos achados, não expor credenciais) | Seção 14 | Separação comprovado/provável; credenciais citadas sem valor | Sim |
| `feature-dev` (`code-architect`) | Sim | Método lido e aplicado | Seções 6 e 13 | Arquitetura derivada dos padrões já existentes, com arquivo:linha | Sim |
| `pr-review-toolkit` (`silent-failure-hunter`, `pr-test-analyzer`) | Sim | Método lido e aplicado | Seções 6 e 16 | Achados de erros engolidos (`catch { throw; }`, fatal com exit 0) e cobertura de testes | Sim |
| `microsoft-docs` | Sim | Não; o servidor MCP só carrega na próxima sessão | — | Usei WebFetch direto em `dotnet.microsoft.com` | Sim |
| `playwright`, `csharp-lsp`, `typescript-lsp` | Sim | Não; ferramentas MCP/LSP só carregam numa nova sessão | — | — | Sim |

**Por que o fluxo automático do `claude-security` não foi executado:** a varredura dele exige a ferramenta Workflow, que não existe nesta sessão. O próprio `role.md` proíbe simular a varredura com subagentes. Rode `/claude-security` numa sessão nova do Claude Code na sua máquina, depois de instalar o plugin.

**Especialidades analisadas manualmente**, sem skill dedicada no marketplace:

- C#/.NET (backend e migração);
- PostgreSQL/MySQL (modelagem e migração entre bancos);
- QA (estratégia de testes);
- DevOps/CI;
- arquitetura SaaS.

### 4.4 Como reproduzir na sua máquina

```bash
/plugin marketplace add anthropics/claude-plugins-official
/plugin install claude-security@claude-plugins-official
/plugin install feature-dev@claude-plugins-official
/plugin install pr-review-toolkit@claude-plugins-official
/plugin install csharp-lsp@claude-plugins-official     # depois: dotnet tool install -g csharp-ls
/plugin install typescript-lsp@claude-plugins-official # depois: npm i -g typescript-language-server typescript
/plugin install cloudflare@claude-plugins-official
/plugin install microsoft-docs@claude-plugins-official
/plugin install playwright@claude-plugins-official
/reload-plugins
```

### 4.5 Skills próprias recomendadas (para criar depois)

Recomendo criá-las **depois** da Fase 2, quando as convenções estiverem estáveis. Se forem criadas antes, vão registrar padrões que ainda vão mudar.

| Skill | Conteúdo |
| --- | --- |
| `.claude/skills/provan-architecture/SKILL.md` | Camadas da `dev` (Controllers → Services → Repositories/EF), regra "não criar projeto novo sem necessidade", onde fica cada coisa |
| `.claude/skills/provan-security/SKILL.md` | Checklist por endpoint: `[Authorize]` com papel, checagem de dono, DTO de entrada (nunca a entidade), resposta sem gabarito, horário em UTC |
| `.claude/skills/provan-dotnet-audit/SKILL.md` | Comandos `dotnet build`, `dotnet test`, `dotnet list package --vulnerable`, padrão de testes de integração |
| `.claude/skills/provan-database/SKILL.md` | Regras de migration (sempre via EF, revisar o SQL gerado), índices obrigatórios, convenção de horários |
| `.claude/skills/provan-testing/SKILL.md` | Pirâmide de testes do projeto, Testcontainers, como rodar os testes E2E |
| `.claude/skills/provan-frontend-audit/SKILL.md` e `provan-ux` | Contrato do cliente HTTP, padrões de tela (Loading/Empty/Error), regras de acessibilidade |
| `.claude/skills/provan-cloudflare/SKILL.md` | Só se a Fase 5 for aprovada: Wrangler, Static Assets, variáveis de ambiente, rollback |

---

## 5. Arquitetura atual

```mermaid
flowchart LR
  subgraph Produção hoje (main)
    U[Navegador] --> V[Vercel: HTML/JS estático]
    V -- "login.js → HTTPS" --> R[Railway: API ASP.NET Core 8\n40 endpoints sem auth]
    V -. "9 scripts → https://localhost:7141" .-> X[(inacessível)]
    V -. "cadastraraluno.js" .-> J[jsonplaceholder.typicode.com]
    R -- "SQL interpolado" --> M[(MySQL no Railway)]
  end
  subgraph Branch dev (não publicada)
    N[Next.js 16 frontend-next] -- "axios, rotas sem /api, campos divergentes" --> A[API .NET 8\nEF Core + JWT + papéis]
    A --> M2[(MySQL via Pomelo)]
  end
```

**Separação de responsabilidades:**

- `main`: controller → service com SQL manual (`Service/*.cs`) → `DbConnection` estático. Não há injeção de dependência: os controllers instanciam os services com `new`.
- `dev`: Controllers → Services (`Application/Services`) → Repositories + UnitOfWork (`Infrastructure/Repositories`, `Infrastructure/Data/UnitOfWork.cs`) → `ProvaOnDbContext`. A injeção de dependência está em `Program.cs:69-88`.

O README da `dev` chama isso de "Clean Architecture", mas é um único projeto organizado em pastas, o que é adequado ao tamanho do sistema.

---

## 6. Auditoria do backend

### 6.1 `main` (produção)

A auditoria de outubro continua válida, exceto pela string de conexão, que foi corrigida em `e233141`.

| # | Título | Local | Natureza | Gravidade | Correção | Esforço |
| --- | --- | --- | --- | --- | --- | --- |
| M1 | Credenciais do MySQL no histórico do Git: commits `e8dfc9a`, `77b0e56` (inclui o host público do proxy TCP), `303a0a3`, `15c668d` | histórico de `DbConnection.cs` | Comprovado; a troca da senha não foi verificada | **Crítico** até confirmar a troca | Trocar a senha no Railway, desativar o proxy TCP público se não for usado, verificar acessos | Baixo |
| M2 | SQL injection: 37 SQLs montados por interpolação, inclusive o login (`WHERE Email = '{email}' AND Senha = '{senha}'`) | `Service/ProfessorService.cs:207` e demais `Service/*.cs` | Comprovado (leitura) | **Crítico** | Desativar o `main` em favor da `dev` (EF parametriza) ou parametrizar | Médio |
| M3 | 40 endpoints sem autenticação nem autorização | `Controllers/*.cs`; `Program.cs` sem `AddAuthentication` | Comprovado | **Crítico** | Idem M2 | Médio a alto |
| M4 | Senhas em texto puro | `ProfessorService.cs:170,207`; `AdministrativoService.cs:163` | Comprovado | Alto | BCrypt (já existe na `dev`) | Baixo, via `dev` |
| M5 | `UPDATE` sem `WHERE` sobrescreve todas as respostas | `AlunoRespostaService.cs:132`; `AlunoRespostaObjetivaService.cs:124` | Comprovado | **Crítico** (perda de dados) | `WHERE Id = @id` | Baixo |
| M6 | `connection.Open()` numa conexão já aberta | `AlunoRespostaObjetivaService.cs:16` + `DbConnection.cs:22` | Provável | Alto | Remover o `Open()` | Baixo |
| M7 | Editar professor apaga a senha | `ProfessorService.cs:170` | Comprovado | Alto | Atualizar a senha só quando enviada | Baixo |
| M8 | `DELETE * FROM` (sintaxe inválida no MySQL) | `AlunoRespostaService.cs:41`; `AlunoRespostaObjetivaService.cs:38` | Comprovado | Médio | `DELETE FROM` | Baixo |
| M9 | Coluna `DataHora` inexistente no UPDATE de administrador | `AdministrativoService.cs:163` | Comprovado (contra o script SQL) | Médio | `DataHoraRegistro` | Baixo |
| M10 | Exceção completa com stack trace devolvida ao cliente (10 pontos) | `ProvaController.cs:30,59,84,...`; `PerguntaController.cs` | Comprovado | Médio | Middleware de erro | Baixo |
| M11 | Swagger público em produção e `AllowedHosts: "*"` | `Program.cs:31-32`; `appsettings.json:8` | Comprovado | Médio | Só em Development | Baixo |
| M12 | `[EnableCors("PermitirLocalhost")]` aponta para uma política que não existe | `ProvaController.cs:12` | Provável | Médio | Remover o atributo | Baixo |
| M13 | `CloseConnection` invertido: fecha só conexões já fechadas | `DbConnection.cs:39`; correção pronta em `88f35f9`, não mesclada | Comprovado | Médio | Mesclar `fix/connection-string-env` | Baixo |
| M14 | .NET 8 fora de suporte desde 10/11/2026 | `.csproj:4`; `Dockerfile:2,21` | Comprovado ([Microsoft](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)) | Alto | .NET 10 (seção 9) | Baixo a médio |

**Erros engolidos** (método do `silent-failure-hunter`): o `main` tem 38 blocos `catch (Exception) { throw; }` que não fazem nada, e nenhum log. Os erros só aparecem como `BadRequest` com o texto da exceção.

### 6.2 `dev` (alvo recomendado)

**Pontos fortes comprovados:**

- `[Authorize(Roles=...)]` em todos os controllers.
- Checagem de dono da prova, por exemplo `ProvaController.cs:41-46, 56-62, 102-109, 121-125` e `ValidarPosseDaProvaAsync` em `AlunoRespostaObjetivaController.cs:86-101`.
- Hash BCrypt testado (`ProfessorServiceTests.CadastrarProfessorAsync_DeveHashearSenhaEChamarCommit`).
- Código de acesso escondido de anônimos (`ProvaController.cs:77-80`).
- Pergunta para o aluno sem `OpcaoCorreta` (`PerguntaObjetivaController.cs:87-120`).
- Índices únicos em `(IdAluno, IdPerguntaObjetiva)` e `Prova.Codigo` (migration `20260815120000_AddUniqueConstraints`).
- CORS por configuração e Swagger só em Development (`Program.cs:28-57, 201-205`).
- Segredos obrigatórios via configuração (`Program.cs:60-63, 91-94`).

**Achados:**

| # | Título | Arquivo:linha | Evidência e descrição | Natureza | Gravidade | Correção | Esforço | Dependências |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| D1 | Senha de banco local e chave JWT versionadas | `DEV:ApiProvaOnline/ApiProvaOnline/appsettings.json:10,13` | Repositório público. A `dev` esvaziou os campos, mas o histórico da `DEV` mantém os valores. Se a chave JWT for reutilizada em algum ambiente, qualquer pessoa forja tokens de admin | Comprovado | Crítico se a chave for usada; senão Alto | Nunca reutilizar a chave; gerar uma nova com 32+ bytes aleatórios e guardar em segredo de ambiente; trocar a senha local se ela for usada em outro lugar | Baixo | — |
| D2 | Identidade do aluno = nome + data de nascimento + código | `ProvaController.cs:153-166`; `AlunoRepository.cs` (`BuscarPorNomeDataNascimentoProvaAsync`) | Quem souber nome, data de nascimento e código entra **como aquele aluno** e recebe o token dele (o registro existente é reutilizado) | Comprovado (design) | Alto | Ao entrar, criar uma "tentativa" com um segredo próprio (token de sessão único, sem reentrada por nome), ou matrícula/convite por aluno | Médio | Modelo de tentativa (seção 15) |
| D3 | Resposta da API revela acerto e provavelmente o gabarito | `AlunoRespostaObjetivaController.cs:83`; `AlunoRespostaObjetivaService.cs:35-39` | `return Ok(alunoRespostaObjetiva)` devolve a entidade com `PontuacaoFinal` já calculada (comprovado). Como a pergunta e a prova estão rastreadas no mesmo `DbContext` (`FindAsync`), o *relationship fixup* do EF provavelmente preenche `PerguntaObjetiva` (com `OpcaoCorreta`) e `Prova` (com `Codigo`) no JSON | Acerto: comprovado. Gabarito: provável | Alto | Devolver um DTO mínimo (`{ ok: true }`); nunca serializar entidades | Baixo | — |
| D4 | Rate limit por `RemoteIpAddress` sem `ForwardedHeaders` | `Program.cs:126-147` | Uma turma na rede da escola (mesmo IP público por NAT) divide o limite de 10 entradas por minuto, então o 11º aluno recebe 429. Atrás do proxy do Railway ou da Cloudflare, sem `UseForwardedHeaders`, todos os usuários provavelmente dividem o IP do proxy (login limitado a 5 por minuto para o mundo todo) | NAT: comprovado (design). Proxy: provável | Alto no dia da prova | `UseForwardedHeaders` com proxies confiáveis; particionar a entrada por código de prova + IP com limite maior, ou por tentativa | Baixo | Hospedagem definida |
| D5 | Horário local (`DateTime.Now`) para validar a janela da prova | `ProvaController.cs:149`; `AlunoRespostaObjetivaController.cs:51` | Containers rodam em UTC. Se o professor cadastra 14:00 de Brasília, a janela fica deslocada 3 horas | Provável | Alto | Gravar em UTC (`DateTimeOffset` ou `DateTime.UtcNow`) e converter na interface | Baixo | Migration de dados |
| D6 | Entidades usadas como entrada (mass assignment) | `ProvaController.cs:35,95`; `AlunoController` (`[FromBody] Aluno`); `AlunoRespostaObjetivaController.cs:146`; `PerguntaObjetivaController.cs` (PUT) | O cliente controla `Id`, navegações e `PontuacaoFinal`. Em `AtualizarAlunoRespostaObjetiva`, o dono é checado só no registro existente: um professor pode trocar `IdPerguntaObjetiva` para uma pergunta de outra prova | Comprovado | Médio | DTOs de entrada por operação, validados | Médio | — |
| D7 | Sem conceito de tentativa nem de encerramento | Modelo (`Models/*.cs`) | Não há entidade "tentativa/submissão". Depois de "Enviar", o aluno ainda pode responder questões em branco até `DataHoraFim`. A duração individual não é controlada no servidor (o cronômetro é `setInterval` no cliente, `prova/[id]/page.tsx:36`) | Comprovado | Médio | Entidade `Tentativa` (início, fim, status) e regras no servidor | Médio | D2 |
| D8 | Falha fatal na inicialização termina com código de saída 0 | `Program.cs:224-227` | O `catch` registra o erro e engole a exceção, então o processo sai "com sucesso" e o orquestrador não percebe a falha | Comprovado | Médio | `return 1;` ou relançar depois do log | Baixo | — |
| D9 | Log em arquivo dentro do container | `Program.cs:17` | O disco é efêmero (Railway e [Cloudflare Containers](https://developers.cloudflare.com/containers/faq/)), então os logs se perdem a cada reinício. Há uma pasta `Logs/` versionada | Comprovado | Baixo | Só console (stdout), coletado pela plataforma | Baixo | — |
| D10 | AutoMapper 16 tem licença dupla (RPL-1.5 ou comercial, com edição Community gratuita e chave) | `.csproj:11` | São só 4 mapeamentos (`AutoMapperProfile.cs`) | Comprovado ([automapper.io](https://automapper.io/)) | Médio (legal) | Mapear à mão e remover o pacote | Baixo | — |
| D11 | E-mail de professor sem índice único | `ProfessorConfiguration.cs:14` | O login tenta primeiro a tabela de professor e depois a de admin (`AuthController.cs:26-56`). E-mails repetidos tornam o login ambíguo | Comprovado | Médio | Índice único + checagem entre as duas tabelas | Baixo | Migration |
| D12 | Soft delete pela metade | `Models/BaseEntity.cs:8`; `ProvaOnDbContext.cs:33` | `IsDeleted` existe, mas o `Remove` apaga de verdade e não há filtro de consulta | Comprovado | Baixo | Escolher um caminho: remover o campo ou implementar o filtro | Baixo | — |
| D13 | Aluno pode chamar `CorrigirProva` e `PontuacaoAluno` durante a prova | `AlunoRespostaObjetivaController.cs:159-195` | A nota parcial fica visível antes do encerramento | Comprovado | Médio (regra de produto) | Liberar o resultado só depois do fim da tentativa ou da prova, conforme configuração do professor | Baixo | D7 |
| D14 | Repositório com `bin/`, `obj/` (322 arquivos), `Logs/`, `.csproj.user` | branch `dev` | `.gitignore` ausente na `dev` | Comprovado | Baixo | `.gitignore` padrão do .NET | Baixo | — |

**Organização (método do `code-architect`):** Repository + UnitOfWork em cima do EF Core é uma camada redundante, porque o `DbContext` já é unidade de trabalho. Mas já está escrito e testado. **Não recomendo remover agora nem expandir.**

Também não recomendo CQRS nem MediatR: o volume de regras não justifica, e o MediatR também passou a ter licença comercial.

### 6.3 Estrutura de diretórios recomendada

Reaproveita a `dev`. Os únicos acréscimos são o que falta (testes de integração, Dockerfile, CI, frontend em pasta própria).

```
Provan-On/
├── ApiProvaOnline/
│   ├── ApiProvaOnline/              # mantém Application/, Infrastructure/, Controllers/, Models/
│   │   ├── Application/DTOs/Requests/   # um DTO de entrada por operação (D6)
│   │   └── Infrastructure/Data/Migrations/
│   ├── ApiProvaOnline.Tests/        # Unit/ (existente) + Integration/ (novo, WebApplicationFactory + Testcontainers)
│   └── ApiProvaOnline.sln
├── frontend/                        # app React (seção 8); o HTML legado vai para legacy/ e depois é removido
├── docs/                            # decisões (ADR curtos), contrato da API, runbook
├── Dockerfile                       # vindo do main, atualizado para .NET 10
└── .github/workflows/ci.yml
```

---

## 7. Auditoria do frontend

### 7.1 `main` (HTML/CSS/JS)

- **URLs fixas**: 11 URLs `https://localhost:7141` em 9 scripts, então quase todas as telas publicadas falham. Só o login aponta para o Railway (`login.js:22`).
- **Fluxo do aluno quebrado no Vercel**:
  - `codigodeacessoprova.js:14` redireciona para `CadastroAluno.html`, mas o arquivo se chama `Cadastroaluno.html`;
  - `cadastraraluno.js:36` vai para `prova.html`, mas o arquivo é `Prova.html`;
  - `prova.js:72` aponta para `pagina_agradecimento.html`, que não existe;
  - o Vercel diferencia maiúsculas: em 10/2026, `CadastroAluno.html` e `prova.html` falharam e `Cadastroaluno.html` e `Prova.html` abriram.
- **Dados que não persistem**: as respostas ficam no `localStorage` (`prova.js:54`) e o cadastro do aluno vai para o `jsonplaceholder` (`cadastraraluno.js:26`).
- **Sem sessão**: os painéis abrem por URL direta.
- **XSS armazenado**: 25 atribuições a `innerHTML`, várias com dados vindos da API.
- **Dependências sem versão**: `axios` e `imask` vêm de CDN sem versão fixa e sem SRI.
- **CSS repetido**: 21 páginas com CSS inline duplicado.

**Conclusão:** a estrutura não escala (sem componentes nem estado), e o Next.js da `dev` já cobre as mesmas telas. **Substituir, não evoluir.**

### 7.2 `dev` (Next.js)

**Pontos fortes:**

- Componentes reutilizáveis: `DashboardLayout`, `ConfirmDialog`, `EmptyState`, `LoadingState`, `PageHeader`.
- Camada de serviços HTTP separada (`src/services/*.service.ts`).
- React Query para chamadas à API; React Hook Form + Zod em formulários.
- Interceptor de 401 que limpa a sessão (`src/lib/axios.ts:22-47`).
- Tipagem passa no `tsc`.

**Coupling com o Next.js, medido:** 20 de 27 arquivos `.tsx` são `"use client"`. Não há route handlers, middleware, `generateStaticParams` nem renderização no servidor. Os imports do Next se resumem a `next/link` (12), `next/navigation` (11), `next/font/google` (1) e `next/image` (1).

**É, na prática, uma SPA.** Isso pesa na seção 8.

### 7.3 Contratos quebrados entre o frontend e o backend da `dev` (comprovado, análise estática)

| # | Frontend envia | Backend espera | Efeito |
| --- | --- | --- | --- |
| F1 | `baseURL = NEXT_PUBLIC_API_URL ou 'http://localhost:5240'`, rotas sem `/api` (`src/lib/axios.ts:3`) | Rotas `api/[controller]`; portas 5150/7141/8159 (`launchSettings.json`) | Toda chamada dá 404, a menos que a variável de ambiente inclua `/api` |
| F2 | Login com `{ email, senhaHash }` (`auth.service.ts:5`) | `LoginRequest.Senha`, mínimo de 6 caracteres (`LoginRequestValidator.cs`) | 400: "A senha é obrigatória" |
| F3 | Lê `response.data.user` (`auth.service.ts:10`) | Devolve `Usuario`, serializado como `usuario` (`LoginResponse.cs`) | Usuário e papel ficam indefinidos |
| F4 | `router.push("/dashboard")` (`login/page.tsx:35`) | Só existem `/admin/dashboard` e `/professor/dashboard` | 404 depois do login |
| F5 | `POST /AlunoRespostaObjetiva` (`aluno-resposta-objetiva.service.ts:19`) | `POST /api/AlunoRespostaObjetiva/CadastrarAlunoRespostaObjetiva` | Nenhuma resposta é gravada |
| F6 | `POST /AlunoResposta` (`aluno-resposta.service.ts:5`) | `POST /api/AlunoResposta/CadastrarAlunoResposta` | Nenhuma discursiva é gravada |
| F7 | `CorrigirProva` com `{alunoId, provaId}` no corpo (`aluno-resposta-objetiva.service.ts:23`) | Parâmetros simples vindos da query string (`CorrigirProva(int alunoId, int provaId)`) | `alunoId = 0` → 403 |

Outros pontos da `dev`:

- **Dependências vulneráveis** (`npm audit`): `next` 16.3.1 está na faixa 16.0.0–16.4.4, com avisos críticos (inclusive RCE na Image Optimization API sob certas condições). `axios`, `zod` e outros têm avisos altos.
- **Lint**: 14 erros (`any` explícito, `setState` dentro de efeito).
- **Fonte externa no build**: `next/font/google` (`layout.tsx:2`) depende de rede durante o build. O ideal é hospedar a fonte junto do app.
- **Tokens no `sessionStorage`** (`auth.service.ts:24-25`): é aceitável, mas sem Content-Security-Policy, um XSS rouba o token. O Next já escapa o conteúdo por padrão, e não encontrei `dangerouslySetInnerHTML`.

---

## 8. Comparação: React e alternativas

**Contexto decisivo:** o React **já foi adotado** na `dev`. A pergunta real não é "migrar para React?", e sim "Next.js ou Vite?" e "o que fazer com o HTML legado?".

| Critério | A. HTML/JS atual | B. React + TS + Vite (SPA) | C. Next.js (o que já existe na `dev`) | D. Blazor WASM |
| --- | --- | --- | --- | --- |
| Desempenho | Bom, mas sem cache ou estado | Bom; bundle estático | Bom; os recursos de servidor não são usados | Download inicial pesado (runtime .NET) |
| Componentização e manutenção | Ruim (21 páginas, CSS duplicado) | Boa | Boa | Boa, em C# |
| Segurança | XSS via `innerHTML` | Escape por padrão; superfície só estática | Escape por padrão; servidor Next = mais superfície (aviso crítico atual) | Escape por padrão |
| Integração com C# | Manual | Via OpenAPI (gerar tipos) | Igual a B | Nativa (compartilha DTOs) |
| Deploy na Cloudflare | Static Assets | **Static Assets nativo** (guia "React + Vite" da Cloudflare) | Exige o adaptador vinext (recomendado pela Cloudflare) ou OpenNext; vinext reimplementa a API do Next sem paridade garantida | Static Assets |
| Custo de desenvolvimento | Alto para crescer | Baixo: migração mecânica da `dev` | Zero agora; risco no deploy na Cloudflare | Alto: reescrever tudo |

**Respostas diretas:**

1. **Vale a pena usar React?** Sim, e isso já está feito na `dev`. Os motivos são a quantidade de telas, o estado compartilhado e o uso de formulários.
2. **O frontend atual (`main`) precisa ser substituído?** Sim. Ele não tem estado, sessão nem componentes, e o Next.js da `dev` já cobre as mesmas telas.
3. **React + TS + Vite é a melhor escolha?**
   - *Se a Cloudflare for o destino* (seção 12): sim. O app é uma SPA sem uso de servidor, e o Vite publica direto em Workers Static Assets, sem adaptador.
   - *Se o frontend continuar no Vercel*: manter o Next.js é aceitável. Nesse caso, atualize o `next` para uma versão fora da faixa vulnerável e corrija F1–F7.
4. **O backend C# deve continuar independente?** Sim. A API já separa responsabilidades e serve a qualquer cliente. Não há ganho em acoplar o backend ao frontend.
5. **Migração gradual:**
   1. Corrigir F1–F7 no Next.js e fazer os fluxos funcionarem.
   2. Gerar o cliente da API a partir do OpenAPI.
   3. Criar o projeto Vite e mover `src/components`, `src/services`, `src/lib` e `src/providers` sem mudanças.
   4. Trocar `next/link` por `react-router` `Link`, `next/navigation` por `useNavigate`/`useParams`, `next/font` por fonte local e `next/image` por `<img>`.
   5. Converter as páginas de `src/app/**/page.tsx` para rotas do React Router.
   6. Publicar o Vite em paralelo, trocar o DNS e só então apagar `frontend-next` e o HTML legado.
6. **O que pode ser reaproveitado:**
   - quase todo o `frontend-next/src`: componentes, serviços, schemas Zod, providers e Tailwind;
   - do HTML legado, só a identidade visual (`imagens/`, cores) e o conteúdo de texto.

---

## 9. Análise de atualização do .NET

- **Situação de suporte**: .NET 8 e 9 estão fora de suporte desde 10/11/2026. Hoje os suportados são .NET 10 (LTS, até 14/11/2028) e .NET 11 (STS) ([política da Microsoft](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)).
- **Recomendação: .NET 10**, por ser LTS. O .NET 11 vale só se você aceitar migrar de novo em 2028.
- **EF Core**: o EF Core 9 segue o ciclo do .NET 9 e também está fora de suporte. O alvo é o EF Core 10.

Bloqueio para quem fica no MySQL:

- **Pomelo**: a última versão estável do `Pomelo.EntityFrameworkCore.MySql` é a **9.0.0**, que só aceita EF Core 9.0.x ([NuGet](https://www.nuget.org/packages/Pomelo.EntityFrameworkCore.MySql)). Não há versão para EF Core 10.
- **Alternativas para MySQL**:
  - `MySql.EntityFrameworkCore` (da Oracle), que declara suporte a EF Core 8, 9 e 10;
  - o fork comunitário `Microting.EntityFrameworkCore.MySql` 10.x, que renomeia os namespaces;
  - ficar no EF Core 9 rodando em .NET 10, ou seja, com uma biblioteca sem suporte.
- **PostgreSQL**: o `Npgsql.EntityFrameworkCore.PostgreSQL` acompanha cada versão do EF Core. A mais recente é a 11.0.0, de 20/11/2026 ([NuGet](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL)).

Outros pacotes:

- `Microsoft.AspNetCore.Authentication.JwtBearer` deve ir para 10.x, acompanhando o runtime.
- `Swashbuckle` 6.6.2: no .NET 10, avalie o `Microsoft.AspNetCore.OpenApi` nativo, ou atualize o Swashbuckle.
- `Serilog.AspNetCore` 10 já está alinhado.
- O AutoMapper deve ser removido (D10).
- Docker: `mcr.microsoft.com/dotnet/sdk:10.0` e `aspnet:10.0`.

**Plano seguro (sem executar nesta etapa):**

1. Antes de mudar a versão, criar os testes de integração (Fase 7 adiantada) para ter uma base de comparação.
2. Mudar `TargetFramework` para `net10.0` nos dois `.csproj` e subir os pacotes Microsoft para 10.x.
3. Escolher o provedor de banco (seção 10) e trocar o pacote.
4. Rodar `dotnet build -warnaserror`, os testes e `dotnet ef migrations script`, e comparar o SQL gerado.
5. Ler as notas de *breaking changes* do ASP.NET Core 10 e do EF Core 10 nos pontos usados: JWT, CORS, rate limiting, `ReferenceHandler`.
6. Atualizar o Dockerfile e subir em homologação antes de produção.

---

## 10. Comparativo MySQL × PostgreSQL

**Dependências específicas do MySQL no código:**

- `main`: todo o SQL é manual. Mas o `main` vai ser descartado.
- `dev`:
  - `ServerVersion.Parse("8.0.21-mysql")` (`Program.cs:66`);
  - `HasColumnType("char(1)")` (`AlunoRespostaObjetivaConfiguration.cs:13`, `PerguntaObjetivaConfiguration.cs:19`);
  - as 2 migrations geradas para MySQL.
- Não encontrei procedures, views ou SQL bruto na `dev`.

**A troca de banco na `dev` se resume a provedor + migrations + dados.**

| Aspecto | MySQL 8.x | PostgreSQL |
| --- | --- | --- |
| Suporte da versão | O MySQL 8.0 chegou ao fim de vida em abril de 2026; a 8.4 é LTS ([Oracle](https://docs.oracle.com/cd/E17952_01/mysql-8.0-relnotes-en/index.html)). A versão do Railway não foi verificada | Versões anuais com 5 anos de suporte |
| Integridade e transações | InnoDB: FKs e transações ACID | Igual, mais *check constraints* e tipos ricos |
| Concorrência | MVCC | MVCC |
| JSON | `JSON` | `JSONB` indexável (útil para banco de questões e configurações) |
| Provedor EF Core para .NET 10 | Pomelo sem versão para EF Core 10; Oracle ou fork | Npgsql, de primeira linha |
| Gerenciado com região em São Paulo | Railway (atual, região não verificada) | Neon `aws-sa-east-1` ([Neon](https://neon.com/docs/introduction/regions)); Supabase; AWS RDS |
| Integração com a Cloudflare | Hyperdrive suporta, mas só a partir de Workers | Idem |

Desempenho, backup e segurança: para o volume do Provan-On (milhares de linhas), os dois bancos se equivalem. A diferença prática está no **suporte do ecossistema .NET** e nas **opções gerenciadas**.

### 10.1 Parecer

- **A. Manter o MySQL**: viável usando o `MySql.EntityFrameworkCore` da Oracle no .NET 10. Exige subir para MySQL 8.4 se a instância atual for 8.0, e continuar no Railway, ou contratar outro MySQL gerenciado.
- **B. Migrar integralmente para PostgreSQL**: custo baixo **na `dev`** (EF Core, sem SQL manual, pouca massa de dados) e resolve de vez o problema do provedor do EF Core 10. Risco: a migração dos dados e as diferenças de collation e maiúsculas em comparações de texto, por exemplo `Codigo` e `Email`.
- **C. Preparar e decidir depois**: manter o acesso a dados 100% via EF, testes de integração que rodem nos dois bancos, horários em UTC.

**Recomendação: C agora, B na Fase 3** (no mesmo ciclo da migração para .NET 10 e antes de sair do Railway).

Justificativa:

- o provedor atual do MySQL não acompanha o EF Core 10;
- se a infraestrutura sair do Railway, o banco vai precisar de um novo provedor gerenciado de qualquer forma;
- o Npgsql e os provedores com região em São Paulo reduzem atrito;
- a `dev` já não tem dependência relevante de MySQL.

Se a migração para a Cloudflare não for aprovada, a opção A com o provedor da Oracle é aceitável.

### 10.2 Plano de migração do banco (se B for aprovado)

1. Congelar o esquema na `dev`, depois de corrigir D5 (UTC) e D11 (índices), para não migrar duas vezes.
2. Trocar o provedor (`UseNpgsql`), remover os `char(1)` específicos e **gerar uma migration inicial nova** para PostgreSQL. Migrations de MySQL não se convertem.
3. Script de cópia (ETL) tabela por tabela, na ordem das FKs: Professor/Administrativo → Prova → Pergunta/PerguntaObjetiva → Aluno → Respostas. Depois, conferir as contagens e somar as notas por prova nas duas pontas.
4. Ajustar as sequências (`setval`) depois da cópia.
5. Rodar os testes de integração contra o PostgreSQL (Testcontainers) e uma prova-piloto em homologação.
6. Janela de corte com a API em modo somente leitura; rollback = voltar a string de conexão para o MySQL, que permanece intacto por 30 dias.

---

## 11. Sistema de provas

| Fluxo | `main` | `dev` (backend) | `dev` (frontend) |
| --- | --- | --- | --- |
| Admin: professores (CRUD) | Endpoints sem auth; tela chama `localhost` | Implementado, só admin | Telas existem; o login não funciona (F2–F4) |
| Admin: alunos | Parcial | Implementado | Telas existem |
| Admin: instituições, configurações, relatórios | **Não existem** | **Não existem** | **Não existem** |
| Professor: criar prova e questões | Maquete (`cadastrarprova.js` só monta `<li>`) | Implementado (prova + objetiva + discursiva), com dono | Tela existe (`professor/provas/cadastrar`) |
| Professor: publicação e agendamento | Campos de data não usados | Janela `DataHoraInicio`/`Fim` validada na entrada e no envio (fuso: D5) | Não verificado |
| Professor: resultados | Dados fixos no código | `ListarPontuacoesProva`, histórico por aluno | Serviço existe |
| Aluno: entrar com código | Sem validação | `POST /api/Prova/Entrar` gera um token de aluno | Tela existe |
| Aluno: realizar (temporizador) | Cronômetro no cliente | Sem duração por aluno no servidor (D7) | `setInterval` no cliente |
| Aluno: salvamento | Só `localStorage` | Cada resposta é gravada ao enviar; sem rascunho | Rota errada (F5) |
| Aluno: envio, correção e resultado | Página de destino inexistente | Correção objetiva no servidor (`AlunoRespostaObjetivaService.cs:35-39`) | Rota errada (F7) |
| Aluno: histórico | — | Endpoint para professor e admin | — |
| Tentativas, encerramento | — | Sem conceito (D7) | — |
| Discursivas | Parcial | Gravação + nota manual; a nota 0 também significa "não corrigida" (`CorrecaoService.cs:38`) | Rota errada (F6) |

**Conclusão:** o backend da `dev` cobre o ciclo mínimo de uma prova objetiva. O que falta para chamar de "implementado" é a integração com o frontend e o conceito de tentativa.

---

## 12. Auditoria da arquitetura Cloudflare-first

### 12.1 Frontend: Workers Static Assets × Pages

A Cloudflare recomenda **Workers + Static Assets para projetos novos**, inclusive SPAs. O Pages continua só para quem já o usa (skill oficial `cloudflare`, linha 29).

- **Custo**: requisições a arquivos estáticos são gratuitas e ilimitadas ([preços dos Workers](https://developers.cloudflare.com/workers/platform/pricing/)).
- **SPA**: no Workers é preciso configurar `not_found_handling: "single-page-application"`. No Pages isso é detectado automaticamente ([guia de migração](https://developers.cloudflare.com/workers/static-assets/migration-guides/migrate-from-pages/)).
- **Domínio**: o Pages aceita domínio fora de uma zona Cloudflare; o Workers exige o domínio na Cloudflare, o que já está previsto no plano.
- **Variáveis de ambiente**: `VITE_API_URL` entra no build (Workers Builds ou GitHub Actions).

**Veredito:** Vite SPA em Workers Static Assets. Custo zero no plano Free para o frontend.

### 12.2 Backend C# em Cloudflare Containers

**Compatibilidade:** um container Linux com ASP.NET Core é suportado. O Containers ficou disponível para todos (GA) em abril de 2026 ([InfoQ](https://infoq.com/news/2026/04/cloudflare-sandboxes-ga)), mas snapshots e algumas políticas de agendamento ainda estão em beta.

| Aspecto | O que a documentação diz | Impacto no Provan-On |
| --- | --- | --- |
| Acesso | Toda requisição passa por um Worker + Durable Object ([FAQ](https://developers.cloudflare.com/containers/faq/)) | Exige um Worker roteador (pouco código) |
| Escalonamento | **Ainda não há autoscaling** para apps stateless; instâncias nomeadas ou um pool fixo | Para picos de prova, é preciso dimensionar o pool manualmente |
| Persistência | Disco efêmero; a instância pode ser parada a qualquer momento | A API já é stateless (bom). Logs em arquivo se perdem (D9) |
| Partida a frio | 1–3 s | Configurar o timeout de inatividade alto em horário de prova |
| Tamanhos | `lite` (1/16 vCPU, 256 MiB) a `standard-4` (4 vCPU, 12 GiB) ([limites](https://developers.cloudflare.com/containers/platform/limits/)) | `basic` (1/4 vCPU, 1 GiB) atende a um piloto |
| Rede de saída | Internet liberada por padrão; com `enableInternet=false`, só as portas 80/443 ([outbound](https://developers.cloudflare.com/containers/configuration/outbound-traffic/)) | Conexão TCP 5432/3306 com o banco externo **precisa de prova de conceito** |
| Segredos | Worker Secrets ou Secrets Store | Compatível com `ConnectionStrings__Default` e `Jwt__Key` |
| Logs | Workers Logs, 7 dias, cobrados pela tabela de Observability a partir de 01/12/2026 | Valor não consultado |
| Plano | Exige Workers Paid (US$ 5/mês) | — |

### 12.3 Hyperdrive

O Hyperdrive faz pooling e cache para PostgreSQL 9–18 e MySQL 5.7–8.x, e os exemplos documentados são todos com drivers de Workers (`pg`, `postgres.js`, `mysql2`) ([bancos suportados](https://developers.cloudflare.com/hyperdrive/reference/supported-databases-and-features/)). A documentação não mostra uso a partir de containers.

Os containers alcançam *bindings* só por meio de handlers HTTP de saída ([Workers connections](https://developers.cloudflare.com/containers/configuration/workers-connections/)), e isso não é o protocolo do PostgreSQL. **Logo, o Npgsql dentro do container não usa o Hyperdrive.** O container conecta direto no banco, e o pooling fica a cargo do Npgsql e do pooler do provedor (Neon e Supabase têm).

O Hyperdrive só faria sentido se parte da API fosse reescrita em Workers (TypeScript), e isso **não é recomendado**.

### 12.4 Comparação de hospedagem do backend

| Opção | Prós | Contras |
| --- | --- | --- |
| Railway (atual) | Já funciona; Docker; preço por uso ([Railway](https://railway.com/pricing)); MySQL e Postgres no mesmo lugar | Fora da Cloudflare; egress a US$ 0,05/GB |
| Cloudflare Containers | Um só fornecedor; rede global; WAF na frente | Sem autoscaling; dependência de Worker/DO; conexão com banco externo não validada |
| VPS com Docker, Azure App Service, AWS, Render, Fly.io | Maduros, com autoscaling (Azure, AWS) | **Preços não consultados nesta auditoria**; avaliar se a PoC na Cloudflare falhar |

**Veredito:**

- **Agora**: Cloudflare para DNS, TLS, WAF, frontend (Static Assets) e R2.
- **Backend**: continua no Railway até uma prova de conceito no Containers validar a conexão com o banco, a latência a partir de São Paulo e o comportamento sob pico com o pool fixo.
- **Depois**: migrar o backend só se a PoC passar. Não migrar só para concentrar fornecedor.

### 12.5 Comunicação entre serviços

- `app.dominio.com`: Worker com os arquivos da SPA.
- `api.dominio.com`: com proxy da Cloudflare (WAF e rate limiting de borda) apontando para o Railway, ou para o Worker roteador do Containers.
- CORS: `AllowedOrigins = ["https://app.dominio.com"]`, configuração que a `dev` já suporta (`Program.cs:28-41`).
- Autenticação: JWT em `Authorization: Bearer`. Não há cookies entre domínios, então o risco de CSRF é mínimo.
- HTTPS de ponta a ponta. A conexão com o banco usa TLS obrigatório (`SslMode=Require` no Npgsql).
- O backend precisa de `UseForwardedHeaders` confiando nos IPs da Cloudflare, por causa do D4.

---

## 13. Arquitetura futura recomendada

```mermaid
flowchart LR
  A[Aluno / Professor / Admin] -->|HTTPS| CF[Cloudflare: DNS + TLS + WAF + rate limit de borda]
  CF --> APP[app.dominio.com\nWorker + Static Assets\nReact + TS + Vite]
  CF --> API[api.dominio.com\nASP.NET Core 10 em Docker\nRailway hoje → Containers se a PoC passar]
  APP -->|fetch + JWT| API
  API -->|Npgsql + TLS| PG[(PostgreSQL gerenciado\nNeon ou Supabase, região São Paulo)]
  API -->|S3 API| R2[(R2: anexos de questões, exportações)]
  GH[GitHub Actions] -->|wrangler deploy| APP
  GH -->|imagem Docker| API
```

**Persistência:** PostgreSQL via EF Core 10. R2 só quando houver arquivos (imagens de questões, exportações CSV/PDF). Hoje não há uso de arquivos.

**Escalabilidade:** a API é stateless (JWT, sem sessão em memória), então escala horizontalmente. O gargalo previsível é o pico de entrada e envio no início e no fim da prova, por causa do D4 e do pool do banco.

**Segurança:** WAF e limites na borda, `[Authorize]` com papéis, checagem de dono, DTOs de entrada, segredos só em variáveis de ambiente e UTC em todos os horários.

**Deploy:** cada PR roda CI; o merge na `main` publica a imagem e o frontend. O rollback é feito pela versão anterior da imagem e com `wrangler rollback`.

---

## 14. Segurança (OWASP Top 10:2025)

Categorias conforme a [lista de 2025](https://top10.owasp.org/2025/).

| Categoria | `main` | `dev` |
| --- | --- | --- |
| A01 Controle de acesso | **Crítico**: 40 endpoints públicos (M3); gabarito e código expostos | Bom (papéis + dono). Pendências: D2 (identidade do aluno), D6 (troca de prova via PUT) |
| A02 Configuração | Swagger público, `AllowedHosts *`, CORS inconsistente (M11, M12) | Bom; `AllowedHosts *` permanece |
| A03 Cadeia de suprimentos | CDNs sem versão nem SRI | npm audit: 1 crítica + 5 altas; AutoMapper com licença; Pomelo sem versão para EF10 |
| A04 Criptografia | Senhas em texto puro | BCrypt; chave JWT simétrica (ok se aleatória e secreta) |
| A05 Injeção | **Crítico**: 37 SQLs (M2); XSS via `innerHTML` | EF parametriza; React escapa |
| A06 Design inseguro | Correção no cliente | D2, D4, D7, D13 |
| A07 Autenticação | Inexistente | JWT de 2 h (staff) e 4 h (aluno), sem revogação; rate limit (D4) |
| A08 Integridade | `UPDATE` sem `WHERE` (M5) | Índices únicos evitam respostas duplicadas |
| A09 Logs e alertas | Nenhum log | Serilog presente; sem alertas; arquivo efêmero (D9) |
| A10 Condições excepcionais | Stack trace ao cliente (M10) | Middleware genérico; exit 0 na falha fatal (D8) |

**Segredos:** remover um segredo do código não o apaga do histórico. As credenciais de M1 e D1 devem ser tratadas como comprometidas. Não reescreva o histórico sem necessidade: **trocar as credenciais resolve.**

**LGPD:** o sistema guarda nome e data de nascimento de alunos (`Models/Aluno.cs`), possivelmente menores de idade. Faltam:

- base legal e termo de uso;
- prazo de retenção;
- exclusão a pedido;
- registro de acesso aos dados.

No `main`, esses dados estão expostos publicamente (M3).

**CSRF:** risco baixo na `dev`, porque o token vai no header e não em cookie.

---

## 15. Banco de dados e integridade

O esquema tem 8 tabelas: `Professor`, `Administrativo`, `Prova`, `Pergunta`, `PerguntaObjetiva`, `Aluno`, `AlunoResposta`, `AlunoRespostaObjetiva`.

- **Normalização**: está adequada.
- **Duplicação**: `Professor` e `Administrativo` repetem colunas. Uma tabela `Usuario` com papel simplificaria, mas **não é urgente**.

Problemas e lacunas:

| Item | Situação | Recomendação |
| --- | --- | --- |
| Integridade referencial | FKs nas migrations da `dev` | Manter; revisar o `OnDelete` (cascata apagando respostas?) antes de produção |
| Índices | Únicos em `Prova.Codigo` e `(IdAluno, IdPerguntaObjetiva)`; falta em `Professor.Email` | Adicionar índice único em e-mail (D11) |
| Tentativa e encerramento | Não existe | Tabela `Tentativa` (Id, IdAluno, IdProva, IniciadaEm, FinalizadaEm, Status, IP) e a nota consolidada nela |
| Consistência da nota | Calculada na gravação e recalculada em `CorrigirProva` | Calcular só no servidor, em transação, ao finalizar |
| Horários | `DateTime` local | UTC (D5) |
| Discursivas | Nota 0 = "não corrigida" | Coluna `CorrigidaEm` (nula = pendente) |
| Histórico e auditoria | `CreatedAt`/`UpdatedAt` existem | Registrar quem alterou notas |
| Backup e recuperação | Não verificado no Railway | Provedor com backup diário + PITR; testar a restauração a cada trimestre |
| Concorrência | O índice único impede resposta duplicada; a checagem antes de inserir cria uma corrida, mas o banco segura | Tratar a violação de índice único como 409 |

---

## 16. Testes e garantia de qualidade

**Estado atual (método do `pr-test-analyzer`):**

- `main`: 0 testes.
- `dev`: 13 testes unitários com Moq, cobrindo só `ProvaService` (6) e `ProfessorService` (7). Não há testes de controller, de autorização, de integração com banco, de contrato com o frontend nem E2E.

Os testes não foram executados (seção 2.4).

| Tipo | Ferramenta | Prioridade | O que cobrir primeiro |
| --- | --- | --- | --- |
| Integração da API | xUnit + `WebApplicationFactory` + Testcontainers (MySQL e depois PostgreSQL) | **Alta** | Login, Entrar, envio de resposta, correção, autorização por papel e por dono |
| Autorização (regressão de segurança) | Idem, tabela de endpoint × papel | **Alta** | Cada endpoint sem token retorna 401, papel errado 403, dono errado 403 |
| Contrato | OpenAPI gerado + cliente TS gerado | Alta | Evita F1–F7 |
| Unitários | xUnit/Moq (existente) | Média | `CorrecaoService`, regras de janela e tentativa |
| E2E | Playwright (plugin instalado) | Média | Professor cria prova → aluno faz → professor vê a nota |
| Concorrência e carga | k6 ou NBomber | Média, antes do piloto | 300 alunos entrando no mesmo minuto (valida D4 e o pool do banco) |
| Frontend | Vitest + Testing Library | Baixa | Formulários e estados de erro |

---

## 17. UI/UX e acessibilidade

Usei a skill `design:accessibility-review` como checklist WCAG 2.1 AA, em análise estática, sem navegador. Contraste, teclado e leitor de tela **não foram testados** e precisam de checagem manual com NVDA ou VoiceOver.

| # | Problema | Critério WCAG | Onde | Gravidade | Recomendação |
| --- | --- | --- | --- | --- | --- |
| 1 | Nenhum atributo `aria-*` no app Next.js | 4.1.2 | `frontend-next/src` (0 ocorrências) | Média | Rotular botões só com ícone (lucide), `aria-live` para mensagens de erro e sucesso |
| 2 | Limite de tempo sem aviso acessível nem extensão | 2.2.1 | `aluno/prova/[id]/page.tsx:36` | Alta (prova) | Avisar com antecedência via `aria-live`; permitir tempo extra configurável por aluno (acomodação) |
| 3 | `alert()` e `confirm` nativos para erros | 3.3.1 | `prova/[id]/page.tsx` (`alert("Erro ao enviar...")`) | Baixa | Mensagens inline associadas ao campo e ao formulário |
| 4 | HTML legado: 2 fragmentos sem `lang` e 10 de 21 páginas sem `viewport` (parte são fragmentos) | 3.1.1, responsividade | `Prova-On-Web/*.html` | Baixa | Resolvido ao descontinuar o legado |
| 5 | Saída da tela cheia redireciona e perde a prova | 2.1.1 / usabilidade | `main: prova.js:85-89` | Alta | Registrar como evento, nunca descartar respostas |

**Design system:** a `dev` tem a base (Tailwind 4, `cn()` em `lib/utils.ts`, componentes `ui/`).

Para consolidar:

- tokens de cor e tipografia em `globals.css`;
- os estados Loading/Empty/Error padronizados (já existem os componentes);
- uma biblioteca de componentes acessíveis prontos, como Radix ou shadcn/ui, só quando os formulários crescerem. **Não é necessário agora.**

Painéis: hoje são CRUDs simples. Gráficos (`recharts` já está nas dependências) fazem sentido no painel do professor (distribuição de notas por questão).

---

## 18. Funcionalidades recomendadas

| Funcionalidade | Prioridade | Utilidade | Esforço | Impacto |
| --- | --- | --- | --- | --- |
| Tentativa com início, fim e status (base para o resto) | Alta | Alta | Médio | Alto |
| Salvamento automático + recuperação após queda (respostas no servidor a cada questão, com rascunho local) | Alta | Alta | Médio | Alto |
| Temporizador por aluno validado no servidor | Alta | Alta | Baixo | Alto |
| Limite de tentativas | Alta | Média | Baixo | Médio |
| Resultado liberado conforme configuração do professor | Alta | Alta | Baixo | Alto |
| Relatório individual e por prova (com CSV) | Média | Alta | Médio | Alto |
| Gestão de turmas (substitui identidade por nome + data de nascimento) | Média | Alta | Médio | Alto |
| Ordem aleatória de questões e alternativas | Média | Média | Baixo | Médio |
| Banco de questões com categorias | Média | Alta | Alto | Alto |
| Estatísticas por questão (índice de acerto) | Média | Média | Médio | Médio |
| Importação de questões (CSV) | Baixa | Média | Médio | Médio |
| Gestão de instituições (multi-tenant) | Baixa agora; Alta para SaaS | Alta | **Alto** | Alto |
| Notificações por e-mail | Baixa | Média | Médio | Baixo |

**Multi-tenant** exige `IdInstituicao` em todas as tabelas + filtro global no EF. **Não fazer** antes de existir a primeira instituição pagante; é decisão de produto.

---

## 19. DevOps e CI/CD

**Estado atual:**

- não há `.github/workflows`;
- não há `docker-compose`;
- não há health check;
- o Dockerfile existe só no `main`, com .NET 8, sem `.dockerignore` e sem `USER` não-root;
- o deploy no Railway e no Vercel é feito pelos painéis.

**Pipeline proposto** (GitHub Actions; as etapas 1–6 rodam em todo PR e as 7–9 só na `main`):

1. **Restaurar dependências**: `dotnet restore` + `npm ci`, com cache.
2. **Build do backend**: `dotnet build -c Release -warnaserror`.
3. **Testes**: `dotnet test` (Testcontainers sobe o banco).
4. **Build do frontend**: `npm run lint && npx tsc --noEmit && npm run build`.
5. **Qualidade**: `dotnet format --verify-no-changes`, `dotnet list package --vulnerable`, `npm audit --audit-level=high`; CodeQL é opcional e gratuito para repositório público.
6. **Docker**: `docker build` a partir do Dockerfile atualizado.
7. **Publicação**: push da imagem para o GHCR com a tag do SHA.
8. **Deploy**:
   - backend: Railway por CLI/token, ou `wrangler deploy` do Worker roteador, se for Containers;
   - frontend: `wrangler deploy`.
9. **Verificação de saúde**: `curl -f https://api.dominio.com/health` (endpoint `MapHealthChecks` a criar); se falhar, reverter para a imagem anterior.

**O que fica na Cloudflare:** frontend, DNS, WAF e R2; backend opcional (Containers). **O que fica fora:** banco gerenciado, registro de imagens (GHCR) e CI (GitHub).

---

## 20. Custos estimados (USD/mês)

Valores das páginas oficiais consultadas em 09/12/2026. **São estimativas com premissas declaradas, não orçamentos.**

Não estimados:

- domínio (depende do registrador e da extensão);
- Workers Logs (tabela de Observability não consultada);
- VPS, Azure, AWS, Render e Fly.io (preços não consultados).

Premissas:

- **A. Pequeno**: 1–3 escolas, até ~50 alunos simultâneos.
- **B. Crescimento**: ~20 escolas, picos de ~500 simultâneos.
- **C. Alto volume**: picos de milhares de simultâneos.
- Containers ligados 730 h/mês. O CPU é cobrado só quando ativo (estimei 10% / 25% / 40% de uso).

| Item | A | B | C | Fonte |
| --- | --- | --- | --- | --- |
| Frontend (Workers Static Assets) | 0 | 0 | 0 | Requisições estáticas gratuitas ([Workers](https://developers.cloudflare.com/workers/platform/pricing/)) |
| Workers Paid (exigido para Containers) | 5 | 5 | 5 + requisições acima de 10 milhões (US$ 0,30/milhão) | idem |
| Containers | ~7,90 (1× `basic`) | ~67,90 (2× `standard-1`) | ~375 (6× `standard-2`) + Durable Objects | idem; cálculo: memória US$ 0,0000025/GiB-s, CPU US$ 0,00002/vCPU-s, disco US$ 0,00000007/GB-s, descontadas as franquias |
| **ou** backend no Railway | ~12 (API + MySQL pequenos) | ~56 | não estimado | US$ 0,00000386/GB-s de memória, US$ 0,00000772/vCPU-s ([Railway](https://railway.com/pricing)) |
| PostgreSQL Neon | ~5,65 (Launch: 0,25 CU × 200 h + 1 GB); o Free também atende | ~80,90 (1 CU contínuo + 10 GB) | ~666 (Scale: 4 CU + 50 GB) | US$ 0,106 e 0,222/CU-h; US$ 0,35/GB-mês ([Neon](https://neon.com/pricing)) |
| **ou** Supabase | 0 (Free, pausa após 7 dias inativo) | 30 (Pro 25 + Small 15 − crédito 10); PITR +100 | não estimado | ([Supabase](https://supabase.com/pricing)) |
| R2 | 0 (dentro de 10 GB) | ~0,74 (50 GB) | ~9 (500 GB) | US$ 0,0185/GB-mês para novas contas a partir de 01/01/2027 ([R2](https://developers.cloudflare.com/r2/pricing/)) |
| **Total aproximado** | **~US$ 18–25** | **~US$ 100–155** | **~US$ 1.050+** | — |

**Limitações das estimativas:**

- **Pico de prova**: concentra carga em minutos. Sem autoscaling no Containers, o custo C depende do pool fixo dimensionado para o pico.
- **Tamanho do banco (Neon)**: o valor de C supõe banco grande sempre ligado. Medir antes de contratar.
- **Vercel**: a página de planos consultada não esclarece se o Hobby permite uso comercial. Confira os termos antes de cobrar de instituições.

---

## 21. Roadmap

| Fase | Objetivos | Problemas resolvidos | Arquivos envolvidos | Dependências | Riscos | Esforço | Pronto quando |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **1. Segurança e correções críticas** | Conter a produção e unificar o código | M1, D1, M5, D14; branches divergentes | Railway (senha), `DbConnection.cs` (mesclar `88f35f9`), `.gitignore` da `dev` | Acesso ao Railway | Quebrar a produção ao trocar a senha (atualize a variável junto) | Baixo (1–2 dias) | Senha antiga não conecta; chave JWT da `DEV` nunca usada (confirmado por você); `fix/connection-string-env` mesclada; branch `dev` declarada como base e `DEV` arquivada; `bin/obj/Logs` fora da `dev` |
| **2. Modernização do backend e .NET** | Backend da `dev` pronto para piloto | D2–D13, M14 | `Program.cs`, controllers (DTOs), `TokenService.cs`, `.csproj` (net10.0), Dockerfile | Fase 1; NuGet acessível | Mudança de comportamento sem testes, por isso os testes de integração vêm no começo da fase | Médio a alto (2–4 semanas) | `dotnet build/test` verdes em .NET 10; testes de autorização por endpoint; resposta de envio sem entidade; UTC; `ForwardedHeaders`; AutoMapper removido |
| **3. Decisão MySQL/PostgreSQL** | Executar o parecer da seção 10 | Provedor sem EF Core 10; MySQL 8.0 fim de vida | `Program.cs:65-66`, `Configuration/*.cs`, nova migration | Fase 2 | Perda ou divergência de dados no ETL | Médio (1 semana) | Mesmas contagens e somas de nota nos dois bancos; testes contra PostgreSQL verdes; rollback ensaiado |
| **4. Modernização do frontend** | Fluxos funcionando de ponta a ponta | F1–F7, npm audit, lint, a11y 1–3 | `frontend-next/src/services/*`, `lib/axios.ts`, `login/page.tsx`; depois o projeto Vite | Fase 2 (contrato estável) | Retrabalho se o contrato mudar | Médio (2–3 semanas) | Professor cria prova → aluno faz → nota aparece, em homologação; `npm audit` sem críticas e altas; lint limpo; HTML legado removido |
| **5. Infraestrutura na Cloudflare** | DNS, WAF, frontend em Static Assets; PoC do backend em Containers | Dependência do Vercel; rate limit e WAF na borda | `wrangler.jsonc`, workflow de deploy | Domínio próprio; Fase 4 | PoC do Containers falhar (o backend fica no Railway) | Médio (1–2 semanas) | `app.` e `api.` com TLS; WAF ativo; relatório da PoC (conexão com banco, latência p95 a partir de São Paulo, pico com pool fixo) com decisão registrada |
| **6. Evolução de funcionalidades** | Tentativa, salvamento automático, temporizador no servidor, relatórios, turmas | D7, D13 e seção 18 | Models + migrations + telas | Fases 2–4 | Escopo crescer | Alto (contínuo) | Cada funcionalidade com teste de integração e E2E |
| **7. Testes, automação e monitoramento** | CI completo, E2E, carga | Ausência de testes e CI | `.github/workflows/ci.yml`, `ApiProvaOnline.Tests/Integration`, Playwright | Começa na Fase 2 e se completa aqui | Testes instáveis | Médio | Pipeline obrigatório para merge; teste de carga com 300 entradas por minuto sem 429 indevido; alerta de erro 5xx |
| **8. Operação profissional** | LGPD, backup, runbook, suporte | Seções 14 e 15 | `docs/`, termos de uso | Fases 1–7 | Jurídico | Médio | Política de privacidade publicada; restauração de backup testada; runbook de incidente; piloto com 1 escola concluído |

---

## 22. Parecer técnico final

1. **Não reescreva.** A `dev` já contém a arquitetura que o `main` precisaria construir: EF Core, JWT, papéis, BCrypt, validação, migrations e testes. O caminho de menor custo é **consolidar a `dev`**, corrigir D1–D14 e F1–F7, e aposentar o `main` (backend e HTML).
2. **Antes de tudo**, trate o que está público: troque a senha do MySQL (M1), confirme que a chave JWT da `DEV` (D1) não é usada em lugar nenhum e reúna o trabalho espalhado em quatro branches numa só linha de desenvolvimento.
3. **.NET 10 não é opcional**: o .NET 8 está sem correções de segurança desde 10/11/2026. A migração puxa a decisão do banco, porque o Pomelo não acompanha o EF Core 10.
4. **PostgreSQL**: recomendado na Fase 3, pela compatibilidade do ecossistema .NET e pela saída do Railway, não por desempenho.
5. **Frontend**: React já é a escolha. Vite em vez de Next.js se justifica **só** pelo alvo Cloudflare e por o app ser 100% cliente. Se o frontend ficar no Vercel, mantenha o Next.js e só atualize.
6. **Cloudflare**: adote já para DNS, WAF, frontend e R2. O backend em Containers fica **condicionado a uma PoC**, porque ainda não há autoscaling e a conexão com banco externo não está validada. O Hyperdrive não se aplica a um backend .NET em container.
7. **Avaliações**: o maior risco de produto não é técnico de infraestrutura, e sim de integridade: identidade do aluno (D2), vazamento de acerto e gabarito (D3), bloqueio da turma no rate limit (D4) e fuso horário (D5). Resolva esses quatro antes de qualquer piloto com alunos reais.

**Três primeiros passos:**

1. Trocar a senha do MySQL no Railway e confirmar que a chave JWT da `DEV` nunca foi usada.
2. Mesclar `fix/connection-string-env`, declarar a `dev` como base e limpar `bin/obj/Logs`.
3. Liberar o NuGet (na sua máquina ou neste ambiente), rodar `dotnet build` e `dotnet test` na `dev` e escrever os primeiros testes de integração de autorização. É o que torna seguras todas as mudanças seguintes.

---

### Fontes consultadas

- Microsoft: [Política de suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- NuGet:
  - [Pomelo.EntityFrameworkCore.MySql](https://www.nuget.org/packages/Pomelo.EntityFrameworkCore.MySql)
  - [Npgsql.EntityFrameworkCore.PostgreSQL](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL)
  - [MySql.EntityFrameworkCore](https://www.nuget.org/packages/MySql.EntityFrameworkCore)
- Cloudflare:
  - [Containers: limites](https://developers.cloudflare.com/containers/platform/limits/), [preços](https://developers.cloudflare.com/containers/pricing/), [FAQ](https://developers.cloudflare.com/containers/faq/), [tráfego de saída](https://developers.cloudflare.com/containers/configuration/outbound-traffic/), [conexão com Workers](https://developers.cloudflare.com/containers/configuration/workers-connections/)
  - [Preços dos Workers](https://developers.cloudflare.com/workers/platform/pricing/)
  - [Hyperdrive: bancos suportados](https://developers.cloudflare.com/hyperdrive/reference/supported-databases-and-features/)
  - [Migrar de Pages para Workers](https://developers.cloudflare.com/workers/static-assets/migration-guides/migrate-from-pages/)
  - [R2: preços](https://developers.cloudflare.com/r2/pricing/)
  - Skill oficial `cloudflare/skills` @ `cbf893b`
- [InfoQ: GA do Cloudflare Containers](https://infoq.com/news/2026/04/cloudflare-sandboxes-ga)
- Oracle: [notas de versão do MySQL 8.0 (fim de vida)](https://docs.oracle.com/cd/E17952_01/mysql-8.0-relnotes-en/index.html)
- Neon: [preços](https://neon.com/pricing), [regiões](https://neon.com/docs/introduction/regions)
- [Supabase: preços](https://supabase.com/pricing)
- [Railway: preços](https://railway.com/pricing)
- [Vercel: plano Hobby](https://vercel.com/docs/plans/hobby)
- [OWASP Top 10:2025](https://top10.owasp.org/2025/)
- [AutoMapper: licenciamento](https://automapper.io/)
- [Vite 8](https://vite.dev/blog/announcing-vite8)
