namespace ApiProvaOnline.IntegrationTests.Infra;

/// <summary>
/// Os testes de integração precisam de um PostgreSQL. A conexão vem da variável
/// PROVAON_TESTES_POSTGRES, sem o nome do banco (ex.: "Host=localhost;Username=postgres;Password=postgres").
/// Cada execução cria um banco provaon_testes_xxx, aplica as migrations e apaga o banco no fim.
/// Sem a variável, os testes aparecem como ignorados, e não como falha.
/// </summary>
public static class BancoDeTeste
{
    public const string Variavel = "PROVAON_TESTES_POSTGRES";

    public static string? Conexao => Environment.GetEnvironmentVariable(Variavel);

    public static bool Disponivel => !string.IsNullOrWhiteSpace(Conexao);

    public const string MotivoIgnorado =
        "Defina " + Variavel + " com a conexão de um PostgreSQL de teste para rodar os testes de integração.";
}

public sealed class FactComBancoAttribute : FactAttribute
{
    public FactComBancoAttribute()
    {
        if (!BancoDeTeste.Disponivel) Skip = BancoDeTeste.MotivoIgnorado;
    }
}

public sealed class TheoryComBancoAttribute : TheoryAttribute
{
    public TheoryComBancoAttribute()
    {
        if (!BancoDeTeste.Disponivel) Skip = BancoDeTeste.MotivoIgnorado;
    }
}
