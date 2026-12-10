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
| `fix/main-criticos` | `main` | 12 commits com as correções baratas do que está em produção. Compila. Não tem testes automatizados nem foi testado rodando. |
| `fix/auditoria` | `dev` | Correções da auditoria (lista abaixo). Compila, 15 testes passam, `tsc` e `eslint` sem erros, `next build` passa e o fluxo professor cria prova → aluno responde → nota aparece foi testado de ponta a ponta com MySQL 8.4. |

## Feito na `fix/auditoria`

Ambiente local: `.gitignore`, `DevelopmentSeeder` (migrations + primeiro admin), `docker-compose.yml`, `dev.ps1` e a seção "Como rodar localmente" no README.

Auditoria:

- **D3**: gravar resposta objetiva devolve só `{ ok: true }`.
- **D4**: `UseForwardedHeaders` e limite de entrada na prova de 60/min por IP. A partição continua só por IP: com o código da prova na chave, cada código chutado ganharia um contador novo.
- **D5**: horários em UTC; o EF marca os `DateTime` lidos como UTC (menos `DataNascimento`).
- **D6**: DTOs de entrada nos POST/PUT de Prova, Aluno, Pergunta, PerguntaObjetiva e respostas. Os PUT de resposta só mudam a nota.
- **D8**: falha fatal sai com código 1. **D9**: Serilog só no console.
- **D10**: AutoMapper removido, mapeamento manual em `Application/Mappings/Mapeamentos.cs`.
- **D13**: nota liberada ao aluno só depois do fim da prova; `CorrigirProva` só para admin/professor.
- Frontend: Next.js 16.4.6 (`npm audit` sem vulnerabilidades), `eslint` sem erros, fonte Inter local.

Encontrado e corrigido durante o trabalho:

- A API não gerava o código de acesso da prova, e o formulário não enviava início/fim (o professor não conseguia criar prova).
- As telas do professor liam `codigoAcesso` (a API manda `codigo`), e o link copiado apontava para uma rota inexistente.
- A migration `AddUniqueConstraints` falhava em banco novo ("needed in a foreign key constraint").
- `PerguntaObjetivaController` dava 403 ao aluno (dois `[Authorize]` com papéis somam como E).
- O texto das alternativas não aparecia (`opcaoa` × `opcaoA`).
- `AlunoRespostaController` deixava qualquer token ler, editar e apagar respostas de outros alunos.
- `ListarProvasProfessor` dependia de um mapeamento do AutoMapper que não existia.
- `ListarPontuacoesProva` mandava a nota como texto ("1,00") e sem nome/prova; o painel mostrava média NaN.
- Datas "Invalid Date" nas listas do admin.

## Falta fazer

Muda o modelo de dados e precisa de migration:

- **D2**: identidade do aluno, hoje só nome + data de nascimento + código.
- **D7**: entidade de tentativa, com início, fim e status.
- **D11**: índice único em `Professor.Email`.

Outros pontos vistos e não tratados:

- A correção das discursivas não tem tela: o endpoint `PUT AlunoResposta/AtualizarAlunoResposta/{id}` existe, mas o professor não tem onde usá-lo.
- O token do aluno vale 4 horas; se a prova terminar depois disso, ele não consegue ver a nota com o mesmo token.
- O gráfico "Desempenho Médio" do painel do professor usa dados fixos de exemplo.
- `FluentAssertions` 8 exige licença comercial para uso comercial (aviso nos testes).

## Configuração local (user-secrets da API)

Veja "Como rodar localmente" no `README.md`.

## Pendências que só o dono do projeto resolve

- Trocar a senha do MySQL no Railway (está no histórico do Git do `main`).
- Confirmar que a chave JWT versionada na branch `DEV` nunca foi usada em nenhum ambiente.
