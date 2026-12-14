namespace ApiProvaOnline.IntegrationTests.Infra;

/// <summary>
/// Uma única API e um único banco para todas as classes de teste, rodando em sequência.
/// A ApiFactory define variáveis de ambiente do processo; duas ao mesmo tempo se atrapalhariam.
/// </summary>
[CollectionDefinition(Nome)]
public sealed class ColecaoApi : ICollectionFixture<ApiFactory>
{
    public const string Nome = "API com PostgreSQL";
}
