# Migração dos dados do MySQL para o PostgreSQL

A API passou a usar PostgreSQL (EF Core 10 + Npgsql). As migrations antigas eram do MySQL e foram recriadas para o PostgreSQL, então o banco novo começa vazio. Este roteiro copia os dados do MySQL atual para ele.

Banco local novo (sem dados para trazer)? Não precisa de nada daqui: suba o `docker compose`, rode a API em Development e ela cria as tabelas.

## 1. Antes de começar

- Faça um backup do MySQL atual (`mysqldump` ou o backup do provedor).
- Pare a API ou deixe-a só leitura durante a cópia, para não perder gravações no meio.
- Tenha o PostgreSQL de destino criado e vazio.

## 2. Criar as tabelas no PostgreSQL

As tabelas vêm das migrations novas, não do MySQL. Com a string de conexão apontando para o PostgreSQL de destino:

```powershell
cd ApiProvaOnline\ApiProvaOnline
dotnet ef database update --connection "Host=<host>;Port=5432;Database=provaon;Username=<usuario>;Password=<senha>"
```

## 3. Copiar só os dados com o pgloader

O [pgloader](https://pgloader.readthedocs.io/) lê do MySQL e grava no PostgreSQL. Crie um arquivo `provaon.load`:

```
LOAD DATABASE
     FROM mysql://<usuario>:<senha>@<host-mysql>:3306/<banco-mysql>
     INTO postgresql://<usuario>:<senha>@<host-postgres>:5432/provaon

 WITH data only,
      quote identifiers,
      disable triggers,
      reset sequences

 EXCLUDING TABLE NAMES MATCHING '__EFMigrationsHistory'

 ALTER SCHEMA '<banco-mysql>' RENAME TO 'public';
```

E rode:

```bash
pgloader provaon.load
```

Pontos que importam:

- `data only`: não recria as tabelas, usa as que as migrations criaram.
- `quote identifiers`: o EF cria nomes com maiúsculas (`"Aluno"`, `"IdProva"`). Sem essa opção o pgloader procura tudo em minúsculas e não acha.
- `reset sequences`: ajusta os contadores de `Id` para continuar depois do maior Id copiado.
- `__EFMigrationsHistory` fica de fora: o histórico do PostgreSQL já foi gravado no passo 2.

O pgloader converte `tinyint(1)` para `boolean` (`IsDeleted`) sozinho.

## 4. Conferir

Compare a quantidade de linhas de cada tabela nos dois bancos:

```sql
SELECT 'Administrativo' AS tabela, COUNT(*) FROM "Administrativo"
UNION ALL SELECT 'Professor', COUNT(*) FROM "Professor"
UNION ALL SELECT 'Prova', COUNT(*) FROM "Prova"
UNION ALL SELECT 'Pergunta', COUNT(*) FROM "Pergunta"
UNION ALL SELECT 'PerguntaObjetiva', COUNT(*) FROM "PerguntaObjetiva"
UNION ALL SELECT 'Aluno', COUNT(*) FROM "Aluno"
UNION ALL SELECT 'AlunoResposta', COUNT(*) FROM "AlunoResposta"
UNION ALL SELECT 'AlunoRespostaObjetiva', COUNT(*) FROM "AlunoRespostaObjetiva";
```

Se o `reset sequences` não rodou, ajuste os contadores à mão, uma linha por tabela:

```sql
SELECT setval(pg_get_serial_sequence('"Aluno"', 'Id'), COALESCE(MAX("Id"), 1)) FROM "Aluno";
```

Depois entre no sistema, abra uma prova existente e confira horários de início e fim.

## 5. Horários

As colunas de data e hora agora são `timestamptz` e a API trata tudo como UTC. O MySQL guardava sem fuso: o pgloader copia o valor como está e o PostgreSQL o lê como UTC, que é o que a API já gravava desde a correção de fuso da auditoria.

Registros gravados antes dessa correção podem estar no horário de Brasília. Se os horários de provas antigas aparecerem 3 horas adiantados, corrija só essas linhas somando 3 horas, por exemplo:

```sql
UPDATE "Prova"
SET "DataHoraInicio" = "DataHoraInicio" + INTERVAL '3 hours',
    "DataHoraFim"    = "DataHoraFim"    + INTERVAL '3 hours'
WHERE "DataHoraRegistro" < '<data da correção de fuso>';
```

## 6. Trocar a string de conexão em produção

O formato muda de MySQL para Npgsql:

```
Host=<host>;Port=5432;Database=provaon;Username=<usuario>;Password=<senha>;SSL Mode=Require
```

Atualize `ConnectionStrings__DefaultConnection` no provedor de hospedagem. Use `SSL Mode=Require` quando o provedor exigir conexão criptografada.
