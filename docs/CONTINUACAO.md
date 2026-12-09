# Continuação das correções da auditoria

Contexto para retomar o trabalho da branch `fix/auditoria`. Os achados citados (D1–D14, F1–F7, M1–M14) estão em `docs/RELATORIO_AUDITORIA_PROVAN_ON.md`.

## Regras do trabalho

- Um commit por correção, mensagem em português, sem coautor nem linha de atribuição.
- Não reescrever: corrigir a base da branch `dev`, mantendo a arquitetura atual.
- Descrições de PR sem menção a IA.
- Não fazer merge: abrir PR para revisão.

## Branches

| Branch | Base | Estado |
| --- | --- | --- |
| `fix/main-criticos` | `main` | 12 commits: UPDATE sem WHERE, `Open()` duplicado, PUT de resposta objetiva, `DELETE *`, senha apagada ao editar professor, coluna do UPDATE de administrador, stack trace devolvido ao cliente, CORS do ProvaController, Swagger só em Development, endereço da API em `scripts/config.js`, links quebrados do fluxo do aluno, `CloseConnection` (commit de `fix/connection-string-env`). **Ainda não compilado.** |
| `fix/auditoria` | `dev` | `.gitignore` e limpeza de `bin/obj/Logs`; `DevelopmentSeeder` (migrations + primeiro admin em Development); `docker-compose.yml` com MySQL 8.4; F1–F7 do frontend (URL base, login, rotas de resposta, CorrigirProva). Frontend passa no `tsc`. **Backend ainda não compilado.** |

## Falta fazer (nesta ordem)

1. Rodar `dotnet build` e `dotnet test` nas duas branches e corrigir o que quebrar.
2. **D3**: `CadastrarAlunoRespostaObjetiva` não pode devolver a entidade (vaza a pontuação e, pelo fixup do EF, provavelmente o gabarito). Devolver só `{ ok: true }`.
3. **D4**: `UseForwardedHeaders` e o rate limit de entrada na prova particionado por código de prova + IP, com limite maior. Hoje uma turma atrás do mesmo IP da escola é bloqueada a partir do 11º aluno.
4. **D5**: trocar `DateTime.Now` por UTC na validação da janela da prova (`ProvaController.Entrar` e `AlunoRespostaObjetivaController`).
5. **D8**: falha fatal no `Program.cs` deve sair com código 1. **D9**: Serilog só no console (o disco do container é efêmero).
6. **D10**: remover o AutoMapper (licença) e mapear à mão; são 4 mapeamentos.
7. **D6**: DTOs de entrada no lugar das entidades nos POST/PUT de Prova, Aluno, Pergunta, PerguntaObjetiva e respostas. Manter os nomes de campo que o frontend já envia (ver `frontend-next/src/services`).
8. **D13**: bloquear `CorrigirProva` e `PontuacaoAluno` para o aluno antes do fim da prova.
9. Frontend:
   - `npm audit fix` (o `next` precisa sair da faixa 16.0.0–16.4.4);
   - corrigir os 14 erros do eslint;
   - trocar `next/font/google` por fonte local;
   - antes de mexer em APIs do Next, ler `frontend-next/AGENTS.md`.
10. `dev.ps1` (sobe o banco, a API e o frontend) e uma seção "Como rodar localmente" no README.
11. Validar de ponta a ponta: `docker compose up -d` + API + frontend, com o fluxo professor cria prova → aluno responde → nota aparece. Só depois abrir os PRs.

Fica para a próxima etapa, porque muda o modelo de dados e precisa de migration:

- **D2**: identidade do aluno, hoje só nome + data de nascimento + código.
- **D7**: entidade de tentativa, com início, fim e status.
- **D11**: índice único em `Professor.Email`.

## Configuração local (user-secrets da API)

```bash
cd ApiProvaOnline/ApiProvaOnline
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=provaon;User=provaon;Password=<DB_PASSWORD do .env>"
dotnet user-secrets set "Jwt:Key" "<32+ caracteres aleatórios>"
dotnet user-secrets set "AllowedOrigins:0" "http://localhost:3000"
dotnet user-secrets set "Seed:AdminEmail" "admin@local.test"
dotnet user-secrets set "Seed:AdminPassword" "<senha local, 6+ caracteres>"
```

No frontend: copiar `frontend-next/.env.example` para `.env.local`.

## Pendências que só o dono do projeto resolve

- Trocar a senha do MySQL no Railway (está no histórico do Git do `main`).
- Confirmar que a chave JWT versionada na branch `DEV` nunca foi usada em nenhum ambiente.
