# Prova-On

Sistema de provas online. O professor cria a prova e compartilha um código; o aluno entra com nome, data de nascimento e o código, responde e vê a nota depois do fim da prova.

## Mapa

| Pasta | O que é |
| --- | --- |
| `ApiProvaOnline/ApiProvaOnline/` | API ASP.NET Core 10: Controllers → Services → Repositories, EF Core 10 + PostgreSQL (Npgsql), JWT |
| `ApiProvaOnline/ApiProvaOnline.Tests/` | Testes xUnit + Moq |
| `frontend-next/` | Next.js 16 + React 19 + TypeScript (App Router). Tem o próprio `CLAUDE.md`, gerado pelo `next dev` |
| `docs/` | Auditoria, roteiro de continuação e migração para o PostgreSQL |
| `.claude/rules/` | Regras de backend e de frontend, carregadas ao mexer em cada pasta |
| `.claude/agents/` | Agentes do projeto (ver abaixo) |

Como subir o ambiente local: seção "Como rodar localmente" do `README.md` (`dev.ps1`, `docker-compose.yml`, user-secrets).

## Comandos

```powershell
# API (na raiz do repositório)
dotnet build ApiProvaOnline\ApiProvaOnline.sln
dotnet test ApiProvaOnline\ApiProvaOnline.sln

# Frontend (em frontend-next)
npm ci
npm run typecheck
npm run lint
npm run build

# Contrato da API (na raiz): regenera ApiProvaOnline/openapi.json e
# frontend-next/src/lib/api/schema.d.ts depois de mudar rota ou DTO
.\scripts\gerar-openapi.ps1
```

Antes de abrir PR, os quatro precisam passar: `dotnet test`, `npm run typecheck`, `npm run lint`, `npm run build`. É o mesmo que a CI (`.github/workflows/ci.yml`) roda. Regra de negócio nova vem com teste.

## Git e PR

- Nunca commitar direto na `main`: trabalhar numa branch e abrir PR.
- Um commit por mudança, com mensagem em português explicando o porquê.
- Sem coautor nem linha de atribuição nos commits, e sem menção a IA na descrição do PR.
- Não fazer merge de PR sem o dono do projeto pedir.

## Invariantes

- **Acesso:** todo endpoint tem `[Authorize]` com papel ou `[AllowAnonymous]` explícito; professor só mexe nas próprias provas; aluno só nos próprios dados. Detalhes em `.claude/rules/backend.md`.
- **Dados sensíveis:** a API nunca devolve entidade, senha, gabarito ou nota antes do fim da prova; devolve DTO.
- **Contrato:** o OpenAPI gerado (`ApiProvaOnline/openapi.json` → `frontend-next/src/lib/api/schema.d.ts`) é a fonte da verdade entre API e frontend. Os dois arquivos são gerados; não editar à mão.
- **Datas:** instantes em UTC (`timestamptz`, JSON com `Z`); data sem hora como `date` (ex.: `DataNascimento`). O navegador converte para o fuso do usuário.
- **Banco:** schema só muda por migration do EF. Nunca rodar `dotnet ef database update` fora do banco local (o Claude não roda esse comando: está bloqueado em `.claude/settings.json`).
- **Segredos:** connection string, `Jwt:Key` e senhas ficam em user-secrets ou variáveis de ambiente, nunca no repositório.

## Agentes

| Agente | Quando usar |
| --- | --- |
| `revisor-autorizacao` | Antes de abrir PR que altere arquivos em `Controllers/`, `Services/`, `Application/DTOs/` ou `Repositories/` da API. Só aponta problemas; a correção é feita na sessão principal. |
| `revisor-migrations` | Antes de abrir PR que crie ou altere migration, `DbContext`, configuração do EF ou entidade. Lê o SQL gerado sem conectar em banco. Só aponta problemas. |
| `qa-frontend` | QA exploratório de interface num navegador. Roda pelo `scripts/qa/qa.sh rapido\|completo` (e pelo hook `pre-push`, se ativado), ou quando pedirem QA de interface. Só reporta; detalhes em "QA de interface" no `README.md`. |
