# Prova-On

Sistema de provas online. O professor cria a prova e compartilha um código de acesso; o aluno entra com nome, data de nascimento e o código, responde e vê a nota depois que a prova encerra.

| Pasta | O que é |
| --- | --- |
| `ApiProvaOnline/` | API em ASP.NET Core 10, EF Core e PostgreSQL (detalhes no [README da API](ApiProvaOnline/README.md)) |
| `frontend-next/` | Frontend em Next.js (React + TypeScript) |
| `docker-compose.yml` | PostgreSQL 17 para desenvolvimento local |
| `dev.ps1` | Sobe banco, API e frontend de uma vez |
| `docs/` | Relatório de auditoria e roteiro das correções |

## Como rodar localmente

### Pré-requisitos

- [SDK do .NET 10](https://dotnet.microsoft.com/download) ou mais novo
- [Node.js 20](https://nodejs.org) ou mais novo
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), para o banco. Sem Docker, veja [Usando um PostgreSQL já instalado](#usando-um-postgresql-já-instalado).

### 1. Senha do banco

```powershell
Copy-Item .env.example .env
```

Troque a senha no `.env`. Ele não vai para o Git.

### 2. Segredos da API (uma vez por máquina)

Ficam nos user-secrets do .NET, fora do repositório:

```powershell
cd ApiProvaOnline\ApiProvaOnline
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=provaon;Username=provaon;Password=<DB_PASSWORD do .env>"
dotnet user-secrets set "Jwt:Key" "<32 ou mais caracteres aleatórios>"
dotnet user-secrets set "AllowedOrigins:0" "http://localhost:3000"
dotnet user-secrets set "Seed:AdminEmail" "admin@local.test"
dotnet user-secrets set "Seed:AdminPassword" "<senha local, 6 ou mais caracteres>"
cd ..\..
```

Em Development, a API aplica as migrations sozinha e cria esse administrador se não houver nenhum.

### 3. Subir tudo

```powershell
.\dev.ps1
```

O script sobe o PostgreSQL, confere os segredos, prepara o frontend (`npm ci` e `.env.local`) e abre a API e o frontend em duas janelas. Se o Windows bloquear o script, use `powershell -ExecutionPolicy Bypass -File .\dev.ps1`.

| Serviço | Endereço |
| --- | --- |
| Frontend | http://localhost:3000 |
| API (Swagger) | http://localhost:5150/swagger |

### 4. Primeiro acesso

1. Entre em http://localhost:3000/login com o admin do passo 2 e cadastre um professor.
2. Entre como professor, crie uma prova com início, fim e questões, e copie o código de acesso.
3. Em http://localhost:3000/aluno, entre com nome, data de nascimento e o código.
4. A nota do aluno aparece depois do horário de fim da prova.

### Usando um PostgreSQL já instalado

Crie o usuário e o banco (PostgreSQL 14 ou mais novo):

```sql
CREATE USER provaon WITH PASSWORD '<senha>';
CREATE DATABASE provaon OWNER provaon;
```

Use essa senha na string de conexão do passo 2 e rode `.\dev.ps1 -SemBanco`.

### Testes

```powershell
dotnet test ApiProvaOnline\ApiProvaOnline.sln
cd frontend-next; npm run typecheck; npm run lint; npm run build
```

A CI (`.github/workflows/ci.yml`) roda o mesmo em todo PR para a `main`.

Os testes de integração (`ApiProvaOnline.IntegrationTests`) sobem a API inteira contra um PostgreSQL e conferem a autorização de todos os endpoints. Sem banco, aparecem como ignorados. Para rodá-los, aponte a variável `PROVAON_TESTES_POSTGRES` para um servidor PostgreSQL, sem o nome do banco, com um usuário que possa criar bancos. Cada execução cria um banco `provaon_testes_...` e o apaga no fim. Com o `docker-compose.yml`, o usuário `provaon` já pode criar bancos:

```powershell
$env:PROVAON_TESTES_POSTGRES = "Host=localhost;Username=provaon;Password=<senha do .env>"
dotnet test ApiProvaOnline\ApiProvaOnline.sln
```

Nunca aponte essa variável para o banco de produção.

#### E2E (Playwright)

`frontend-next/e2e/` tem o fluxo completo no navegador: o admin cadastra o professor, o professor cria a prova, o aluno responde e a nota aparece depois do fim. A prova encerra cerca de 2 minutos depois de criada, então o teste leva uns 3 minutos. O Playwright sobe a API em `http://localhost:5080` e o build de produção do frontend em `http://localhost:3080`, sem conflitar com o `dev.ps1`.

Use um banco só para o E2E, porque o teste grava professor, prova e aluno a cada execução. Na primeira vez, instale o Chromium do Playwright:

```powershell
cd frontend-next
npx playwright install chromium
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Database=provaon_e2e;Username=provaon;Password=<senha do .env>"
$env:Jwt__Key = "uma-chave-local-com-pelo-menos-32-caracteres"
$env:Seed__AdminEmail = "admin@e2e.local"
$env:Seed__AdminPassword = "senha-e2e-123"
npm run e2e
```

Na CI, o job "E2E" roda depois de "API" e "Web", com um PostgreSQL descartável.

### QA de interface

O agente `qa-frontend` (`.claude/agents/qa-frontend.md`) faz QA exploratório num navegador, como um usuário de verdade: percorre os fluxos do admin ao aluno e procura bugs de funcionamento, lógica, console, rede, UI e UX. Ele **só reporta**: não corrige código, não roda comandos e só escreve na pasta da execução. Ele não substitui o E2E, que é determinístico. Roda na sua máquina, com o Claude Code já logado, sem GitHub Actions nem token.

**Pré-requisitos no Git Bash:**

- `claude` logado (rode `claude` uma vez e use `/login` se pedir);
- `node`, `npx`, `dotnet`, `curl`, `timeout` e `docker`;
- Google Chrome instalado, que o Playwright MCP 0.0.87 usa por padrão. Sem ele, instale com `npx -y playwright@1.66.0-alpha-2026-12-10 install chrome`;
- o container do banco rodando (`docker compose up -d`) e o `.env` com `DB_PASSWORD`;
- portas 5190 e 3190 livres.

**Como rodar:**

```bash
scripts/qa/qa.sh rapido
```

```bash
scripts/qa/qa.sh completo
```

- **Rápido** (até 30 min): o caminho feliz dos fluxos em 1280×800 e todas as checagens nas telas ligadas aos arquivos alterados, nas duas resoluções.
- **Completo** (até 90 min): o roteiro inteiro, com as entradas erradas e os valores-limite.

Cada execução:

1. Cria uma worktree destacada no commit testado (`.qa-worktrees/`).
2. Recria o banco `provaon_qa` no container, e só ele.
3. Sobe a API em `127.0.0.1:5190` e o build de produção do frontend em `127.0.0.1:3190`, com um admin sintético e uma `Jwt:Key` aleatória.
4. Prova o isolamento antes de chamar o Claude: as conexões da API estão só em `provaon_qa`, o build aponta só para 5190, e o login do admin desta execução funciona.
5. Roda o Claude com as ferramentas restritas e valida o resultado.
6. Limpa os processos e a worktree.

**Hook de pre-push** (bloqueia o push se o QA rápido achar bug crítico ou falhar):

```bash
git config core.hooksPath .githooks
```

Ele testa só as referências com commits novos que mexem em `frontend-next/` ou `ApiProvaOnline/`. Para pular uma vez:

```bash
git push --no-verify
```

Para desativar:

```bash
git config --unset core.hooksPath
```

**Relatórios:** `qa-reports/<data>-<runId>/`, fora do Git. Cada pasta tem:

- `relatorio.md`, com a cobertura, os bugs e o console e a rede;
- `resultado.json`;
- `capturas/`;
- `claude.jsonl`, o log da sessão com senhas e tokens trocados por `[REDACTED]`;
- `servidores/`, com os logs da API e do frontend.

### Contrato entre a API e o frontend

O frontend usa tipos gerados do OpenAPI da API. Depois de mudar uma rota, um DTO ou o tipo de retorno de um controller, rode na raiz:

```powershell
.\scripts\gerar-openapi.ps1
```

Ele regenera `ApiProvaOnline/openapi.json` e `frontend-next/src/lib/api/schema.d.ts` sem precisar de banco nem da API rodando. Versione os dois arquivos: a CI falha se estiverem desatualizados.
