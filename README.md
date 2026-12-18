# Prova-On

Sistema de provas online. O professor cria a prova e compartilha um código de acesso; o aluno entra com nome, data de nascimento e o código, responde e vê a nota depois que a prova encerra.

| Pasta | O que é |
| --- | --- |
| `ApiProvaOnline/` | API em ASP.NET Core 8, EF Core e MySQL (detalhes no [README da API](ApiProvaOnline/README.md)) |
| `frontend-next/` | Frontend em Next.js (React + TypeScript) |
| `docker-compose.yml` | MySQL 8.4 para desenvolvimento local |
| `dev.ps1` | Sobe banco, API e frontend de uma vez |
| `docs/` | Relatório de auditoria e roteiro das correções |

## Como rodar localmente

### Pré-requisitos

- [SDK do .NET 8](https://dotnet.microsoft.com/download) ou mais novo
- [Node.js 20](https://nodejs.org) ou mais novo
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), para o banco. Sem Docker, veja [Usando um MySQL já instalado](#usando-um-mysql-já-instalado).

### 1. Senhas do banco

```powershell
Copy-Item .env.example .env
```

Troque as duas senhas no `.env`. Ele não vai para o Git.

### 2. Segredos da API (uma vez por máquina)

Ficam nos user-secrets do .NET, fora do repositório:

```powershell
cd ApiProvaOnline\ApiProvaOnline
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=provaon;User=provaon;Password=<DB_PASSWORD do .env>"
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

O script sobe o MySQL, confere os segredos, prepara o frontend (`npm ci` e `.env.local`) e abre a API e o frontend em duas janelas. Se o Windows bloquear o script, use `powershell -ExecutionPolicy Bypass -File .\dev.ps1`.

| Serviço | Endereço |
| --- | --- |
| Frontend | http://localhost:3000 |
| API (Swagger) | http://localhost:5150/swagger |

### 4. Primeiro acesso

1. Entre em http://localhost:3000/login com o admin do passo 2 e cadastre um professor.
2. Entre como professor, crie uma prova com início, fim e questões, e copie o código de acesso.
3. Em http://localhost:3000/aluno, entre com nome, data de nascimento e o código.
4. A nota do aluno aparece depois do horário de fim da prova.

### Usando um MySQL já instalado

Crie o banco e o usuário (MySQL 8 recomendado):

```sql
CREATE DATABASE provaon;
CREATE USER 'provaon'@'localhost' IDENTIFIED BY '<senha>';
GRANT ALL PRIVILEGES ON provaon.* TO 'provaon'@'localhost';
```

Use essa senha na string de conexão do passo 2 e rode `.\dev.ps1 -SemBanco`.

### Testes

```powershell
dotnet test ApiProvaOnline\ApiProvaOnline.sln
cd frontend-next; npx tsc --noEmit; npm run lint
```

## Funcionalidades

| Perfil | O que faz |
| --- | --- |
| Administrador | Entra com e-mail e senha; cadastra, edita e lista professores e alunos; painel administrativo |
| Professor | Cria provas com início, fim e perguntas (objetivas e discursivas), lista as próprias provas e vê um painel com a média das notas |
| Aluno | Entra com nome, data de nascimento e o código da prova (sem conta), responde e consulta a nota depois do horário de fim |

A API usa JWT com papéis (`admin`, `professor`), senhas com BCrypt, validação com FluentValidation e limite de 60 tentativas de entrada na prova por minuto por IP.

## Estado atual

Em desenvolvimento. A `main` recebeu em 09/12/2026 a versão da branch `dev` com as correções da auditoria ([relatório](docs/RELATORIO_AUDITORIA_PROVAN_ON.md) e [roteiro](docs/CONTINUACAO.md)) e a nova página inicial. Segundo o roteiro, o fluxo professor cria a prova → aluno responde → nota aparece foi testado de ponta a ponta com MySQL 8.4, e os 15 testes da API passam.

Está aberto o pull request #4, que migra a API para .NET 10, EF Core 10 e PostgreSQL. Ele também altera este README nas seções de pré-requisitos e configuração.

## Pendências

1. **Revisar e integrar o PR #4 (.NET 10 + PostgreSQL).** A `main` ainda usa .NET 8, que deixou de receber correções de segurança em 10/11/2026. Os dados de produção em MySQL precisam ser migrados à parte (roteiro em `docs/MIGRACAO_POSTGRES.md`, dentro do PR).
2. **Trocar a senha do banco MySQL antigo**, se ele ainda existir: versões de agosto de 2025 do `DbConnection.cs` tinham a string de conexão com senha no código, e elas continuam no histórico do Git. O código atual lê a conexão de configuração.
3. O frontend não tem testes automatizados; a verificação é por `tsc` e `eslint`.
4. Limpar a raiz e a pasta da API de arquivos de trabalho (`Design Ux e IU.png`, `Pesquisa BD Respostas Perguntas.txt`, `ApiProvaOnline/SQL TEXT BANCO`), movendo o que for documentação para `docs/`.
5. Encerrar as branches antigas (`DEV`, `fix/connection-string-env`, `fix/auditoria`) e atualizar a `dev` a partir da `main`, que já recebeu o conteúdo dela e tem alterações a mais (página inicial e Dockerfile).
6. Não há CI: um workflow com `dotnet test` e o build do frontend evitaria regressões.
