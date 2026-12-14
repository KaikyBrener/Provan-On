---
paths:
  - "ApiProvaOnline/**"
---

# Regras do backend (ApiProvaOnline)

## Camadas

- Controller → Service → Repository. Controller não acessa o `DbContext` nem um repository direto; chama o service.
- Regra de negócio fica no service. Controller só autoriza, converte DTO ↔ entidade e escolhe o status HTTP.
- Não criar projeto novo na solução sem motivo explícito.

## DTOs

- Entrada: DTOs em `Application/DTOs/Requests` (POST/PUT nunca recebem entidade). Id, datas de registro, código de acesso e pontuação calculada são definidos pelo servidor.
- Saída: DTOs em `Application/DTOs/Responses`, mapeados à mão em `Application/Mappings/Mapeamentos.cs`. Nunca devolver entidade: o fixup do EF pode trazer navegações (pergunta com `OpcaoCorreta`, aluno com respostas).
- Validação com FluentValidation, em `Application/Validators`, sobre o DTO de entrada. Limites de tamanho iguais aos da coluna. O `ValidacaoFilter` (`Infrastructure/Validation`) roda o validador antes da action e responde 400 (`ValidationProblemDetails`); não há validação dentro do controller nem o pacote `FluentValidation.AspNetCore`.
- Nomes de propriedade em PascalCase; o JSON sai em camelCase. O nome no JSON é contrato com o frontend: renomear é mudança que quebra.
- Toda action declara o tipo da resposta com `ActionResult<T>`. Propriedade que pode faltar é anulável (`string?`, `int?`); o OpenAPI marca as demais como obrigatórias.
- Mudou rota, DTO ou tipo de retorno? Rodar `./scripts/gerar-openapi.ps1` na raiz e versionar `ApiProvaOnline/openapi.json` e os tipos do frontend. A CI falha se estiverem desatualizados.
- Erro para o cliente sai como `{ message: "..." }`. Nunca devolver exceção ou stack trace.

## Autorização

- Todo endpoint tem `[Authorize]` com papel (`admin`, `professor`, `aluno`) ou `[AllowAnonymous]` explícito.
- Papéis na classe e na action se somam como E. Se uma action precisa de um papel que a classe não inclui, a classe fica só com `[Authorize]` e cada action declara o seu.
- Professor: conferir que a prova (ou a pergunta/resposta da prova) é dele (`prova.IdProfessor == claim Id`).
- Aluno: conferir `AlunoId` e `ProvaId` do token contra o pedido; pergunta respondida tem que ser da prova do token.
- Antes de `DataHoraFim`: aluno não vê nota, acertos nem gabarito.
- Revisão: agente `revisor-autorizacao` antes de abrir PR que mexa em controllers, services, DTOs ou repositories.

## Banco e migrations

- PostgreSQL via Npgsql. Instantes em `timestamptz` (UTC); `DataNascimento` como `date`. O `ProvaOnDbContext` converte `DateTime` sem fuso para UTC.
- Schema só muda por migration do EF (`dotnet ef migrations add <Nome>`). Ler o SQL gerado (`dotnet ef migrations script --idempotent`) antes do PR.
- Nunca `dotnet ef database update` fora do banco local. Em Development a API aplica as migrations sozinha.
- Cuidado com: `NOT NULL` sem padrão em tabela com dados, índice único sobre dados que podem estar duplicados, renomeação que o EF transforma em apagar e criar, `Down()` que não desfaz o `Up()`.
- O `dotnet-ef` está no manifesto (`dotnet tool restore`). A CI roda `dotnet ef migrations has-pending-model-changes`: mudou entidade ou configuração do EF, a migration vem no mesmo PR.
- Revisão: agente `revisor-migrations` antes de abrir PR com migration nova.

## Testes

- xUnit + Moq em `ApiProvaOnline.Tests`, testando services com repositories mockados.
- `ApiProvaOnline.IntegrationTests`: API inteira (WebApplicationFactory) contra PostgreSQL real, num banco criado por execução. Precisa de `PROVAON_TESTES_POSTGRES`; sem ela, os testes saem como ignorados. Na CI, sair como ignorado é falha.
- Endpoint novo entra em `IntegrationTests/Infra/Endpoints.cs` com os papéis e as checagens de dono/aluno; o teste `Todo_endpoint_da_API_esta_na_matriz` falha se ficar de fora.
- Regra de negócio nova ou corrigida vem com teste.
- `dotnet test ApiProvaOnline/ApiProvaOnline.sln` precisa passar antes do PR.
