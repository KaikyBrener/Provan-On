using ApiProvaOnline.Infrastructure.Data;
using ApiProvaOnline.Infrastructure.Security;
using ApiProvaOnline.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ApiProvaOnline.IntegrationTests.Infra;

/// <summary>Quem faz a chamada nos testes.</summary>
public enum Perfil
{
    Anonimo,
    Admin,
    /// <summary>Professor dono da prova aberta.</summary>
    ProfessorDono,
    /// <summary>Professor sem relação com a prova aberta.</summary>
    ProfessorOutro,
    /// <summary>Aluno 1 da prova aberta, dono das respostas semeadas.</summary>
    AlunoDaProva,
    /// <summary>Aluno 2 da mesma prova aberta.</summary>
    AlunoMesmaProva,
    /// <summary>Aluno de uma prova do outro professor.</summary>
    AlunoOutraProva,
    /// <summary>Aluno de uma prova do professor dono que já encerrou.</summary>
    AlunoProvaEncerrada,
}

/// <summary>Ids gravados no banco de teste.</summary>
public sealed record Dados(
    int AdminId,
    int ProfessorDonoId,
    int ProfessorOutroId,
    int ProvaAbertaId,
    string ProvaAbertaCodigo,
    int ProvaDoOutroId,
    int ProvaEncerradaId,
    int PerguntaId,
    int PerguntaObjetivaId,
    int AlunoId,
    int AlunoMesmaProvaId,
    int AlunoOutraProvaId,
    int AlunoProvaEncerradaId,
    int RespostaId,
    int RespostaObjetivaId);

/// <summary>
/// Sobe a API inteira em memória (TestServer) contra um PostgreSQL real, num banco
/// criado só para esta execução. Os tokens são gerados pelo TokenService da própria
/// API, com a mesma chave, então passam pela validação JWT de verdade.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ChaveJwt = "testes-de-integracao-0123456789abcdef0123";

    private readonly string _banco = "provaon_testes_" + Guid.NewGuid().ToString("N")[..12];
    private readonly Dictionary<Perfil, string> _tokens = new();

    public Dados Dados { get; private set; } = null!;

    public ApiFactory()
    {
        if (!BancoDeTeste.Disponivel) return;

        // Variáveis de ambiente vencem o appsettings.json, que traz Jwt:Key vazia.
        // Precisam existir antes do Program ler a configuração.
        var conexao = new NpgsqlConnectionStringBuilder(BancoDeTeste.Conexao) { Database = _banco };
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", conexao.ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__Key", ChaveJwt);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Nem Development (que roda o seeder) nem Production.
        builder.UseEnvironment("Testing");
    }

    public string? Token(Perfil perfil) =>
        perfil == Perfil.Anonimo ? null : _tokens[perfil];

    public async Task InitializeAsync()
    {
        if (!BancoDeTeste.Disponivel) return;

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProvaOnDbContext>();
        await db.Database.MigrateAsync();

        var agora = DateTime.UtcNow;
        var senha = BCrypt.Net.BCrypt.HashPassword("senha-de-teste");

        var admin = new Administrativo { Nome = "Admin Teste", Email = "admin@teste.local", Senha = senha, DataHoraRegistro = agora };
        var dono = new Professor { Nome = "Professor Dono", Email = "dono@teste.local", Senha = senha, DataHoraRegistro = agora };
        var outro = new Professor { Nome = "Professor Outro", Email = "outro@teste.local", Senha = senha, DataHoraRegistro = agora };
        db.AddRange(admin, dono, outro);
        await db.SaveChangesAsync();

        var aberta = new Prova
        {
            Titulo = "Prova aberta", Codigo = "ABERTA", IdProfessor = dono.Id, DataHoraRegistro = agora,
            DataHoraInicio = agora.AddHours(-1), DataHoraFim = agora.AddHours(2),
        };
        var doOutro = new Prova
        {
            Titulo = "Prova do outro", Codigo = "OUTRAP", IdProfessor = outro.Id, DataHoraRegistro = agora,
            DataHoraInicio = agora.AddHours(-1), DataHoraFim = agora.AddHours(2),
        };
        var encerrada = new Prova
        {
            Titulo = "Prova encerrada", Codigo = "FECHAD", IdProfessor = dono.Id, DataHoraRegistro = agora,
            DataHoraInicio = agora.AddHours(-3), DataHoraFim = agora.AddHours(-1),
        };
        db.AddRange(aberta, doOutro, encerrada);
        await db.SaveChangesAsync();

        var pergunta = new Pergunta
        {
            Titulo = "Discursiva", Descricao = "Explique.", Pontuacao = 2, IdProva = aberta.Id, DataHoraRegistro = agora,
        };
        var objetiva = new PerguntaObjetiva
        {
            Titulo = "Objetiva", Descricao = "Escolha.", OpcaoA = "a", OpcaoB = "b", OpcaoC = "c", OpcaoD = "d",
            OpcaoCorreta = 'B', Pontuacao = 1, IdProva = aberta.Id, DataHoraRegistro = agora,
        };
        var nascimento = new DateTime(2005, 5, 10, 0, 0, 0, DateTimeKind.Utc);
        var aluno = new Aluno { Nome = "Aluno Um", DataNascimento = nascimento, IdProva = aberta.Id, DataHoraRegistro = agora };
        var alunoMesma = new Aluno { Nome = "Aluno Dois", DataNascimento = nascimento, IdProva = aberta.Id, DataHoraRegistro = agora };
        var alunoOutra = new Aluno { Nome = "Aluno Outra", DataNascimento = nascimento, IdProva = doOutro.Id, DataHoraRegistro = agora };
        var alunoEncerrada = new Aluno { Nome = "Aluno Encerrada", DataNascimento = nascimento, IdProva = encerrada.Id, DataHoraRegistro = agora };
        db.AddRange(pergunta, objetiva, aluno, alunoMesma, alunoOutra, alunoEncerrada);
        await db.SaveChangesAsync();

        var resposta = new AlunoResposta
        {
            IdAluno = aluno.Id, IdPergunta = pergunta.Id, Resposta = "Minha resposta", DataHoraRegistro = agora,
        };
        var respostaObjetiva = new AlunoRespostaObjetiva
        {
            IdAluno = aluno.Id, IdPerguntaObjetiva = objetiva.Id, Resposta = 'B', DataHorRegistro = agora,
        };
        db.AddRange(resposta, respostaObjetiva);
        await db.SaveChangesAsync();

        Dados = new Dados(
            admin.Id, dono.Id, outro.Id,
            aberta.Id, aberta.Codigo, doOutro.Id, encerrada.Id,
            pergunta.Id, objetiva.Id,
            aluno.Id, alunoMesma.Id, alunoOutra.Id, alunoEncerrada.Id,
            resposta.Id, respostaObjetiva.Id);

        var tokens = scope.ServiceProvider.GetRequiredService<TokenService>();
        _tokens[Perfil.Admin] = tokens.GenerateTokenAdministrativo(admin);
        _tokens[Perfil.ProfessorDono] = tokens.GenerateTokenProfessor(dono);
        _tokens[Perfil.ProfessorOutro] = tokens.GenerateTokenProfessor(outro);
        _tokens[Perfil.AlunoDaProva] = tokens.GenerateTokenAluno(aluno.Id, aberta.Id, aluno.Nome);
        _tokens[Perfil.AlunoMesmaProva] = tokens.GenerateTokenAluno(alunoMesma.Id, aberta.Id, alunoMesma.Nome);
        _tokens[Perfil.AlunoOutraProva] = tokens.GenerateTokenAluno(alunoOutra.Id, doOutro.Id, alunoOutra.Nome);
        _tokens[Perfil.AlunoProvaEncerrada] = tokens.GenerateTokenAluno(alunoEncerrada.Id, encerrada.Id, alunoEncerrada.Nome);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        if (BancoDeTeste.Disponivel)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ProvaOnDbContext>();
            await db.Database.EnsureDeletedAsync();
        }
        await base.DisposeAsync();
    }
}
