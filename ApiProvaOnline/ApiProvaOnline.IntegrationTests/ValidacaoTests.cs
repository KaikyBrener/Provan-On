using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ApiProvaOnline.IntegrationTests.Infra;

namespace ApiProvaOnline.IntegrationTests;

/// <summary>
/// Corpo inválido responde 400 no formato ValidationProblemDetails do ASP.NET Core
/// ({ status: 400, errors: { Campo: [mensagens] } }), com as mensagens dos validadores
/// do FluentValidation. Cobre o ValidacaoFilter, que substituiu o FluentValidation.AspNetCore.
/// </summary>
[Collection(ColecaoApi.Nome)]
public sealed class ValidacaoTests
{
    private readonly ApiFactory _api;

    public ValidacaoTests(ApiFactory api) => _api = api;

    public static TheoryData<string, string, string, string> CorposInvalidos() => new()
    {
        // rota, perfil, corpo JSON, campo com erro
        { "/api/Prova", nameof(Perfil.ProfessorDono), """{"titulo":"","dataHoraInicio":"2030-01-01T10:00:00Z","dataHoraFim":"2030-01-01T09:00:00Z"}""", "Titulo" },
        { "/api/Prova", nameof(Perfil.ProfessorDono), """{"titulo":"Prova","dataHoraInicio":"2030-01-01T10:00:00Z","dataHoraFim":"2030-01-01T09:00:00Z"}""", "DataHoraFim" },
        { "/api/Pergunta", nameof(Perfil.ProfessorDono), """{"titulo":"T","descricao":"D","pontuacao":0,"idProva":1}""", "Pontuacao" },
        { "/api/PerguntaObjetiva", nameof(Perfil.ProfessorDono), """{"titulo":"T","descricao":"D","opcaoA":"a","opcaoB":"b","opcaoC":"c","opcaoD":"d","opcaoCorreta":"E","pontuacao":1,"idProva":1}""", "OpcaoCorreta" },
        { "/api/Aluno", nameof(Perfil.ProfessorDono), """{"nome":"","dataNascimento":"2005-05-10","idProva":1}""", "Nome" },
        { "/api/Professor", nameof(Perfil.Admin), """{"nome":"Novo","email":"nao-e-email","senha":"senha123"}""", "Email" },
        { "/api/Professor", nameof(Perfil.Admin), """{"nome":"Novo","email":"novo@teste.local","senha":"123"}""", "Senha" },
        { "/api/AlunoResposta/CadastrarAlunoResposta", nameof(Perfil.AlunoDaProva), """{"idAluno":1,"idPergunta":1,"resposta":""}""", "Resposta" },
        { "/api/Prova/Entrar", nameof(Perfil.Anonimo), """{"nome":"A","dataNascimento":"2005-05-10","codigoProva":"ABERTA"}""", "Nome" },
        { "/api/Auth/login", nameof(Perfil.Anonimo), """{"email":"","senha":""}""", "Email" },
    };

    [TheoryComBanco]
    [MemberData(nameof(CorposInvalidos))]
    public async Task Corpo_invalido_responde_400_com_o_campo(string rota, string perfil, string json, string campo)
    {
        using var cliente = _api.CreateClient();
        using var pedido = new HttpRequestMessage(HttpMethod.Post, rota)
        {
            Content = new StringContent(json, MediaTypeHeaderValue.Parse("application/json")),
        };
        var token = _api.Token(Enum.Parse<Perfil>(perfil));
        if (token != null)
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resposta = await cliente.SendAsync(pedido);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(400, corpo.GetProperty("status").GetInt32());
        var erros = corpo.GetProperty("errors");
        Assert.True(erros.TryGetProperty(campo, out var mensagens), $"Esperava erro em {campo}: {erros}");
        Assert.NotEqual(0, mensagens.GetArrayLength());
    }

    [FactComBanco]
    public async Task Validacao_roda_depois_da_autorizacao()
    {
        // Sem token, corpo inválido ainda responde 401: a validação não revela regras a quem não entrou.
        using var cliente = _api.CreateClient();
        var resposta = await cliente.PostAsJsonAsync("/api/Prova", new { titulo = "" });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [FactComBanco]
    public async Task Corpo_valido_chega_na_action()
    {
        using var cliente = _api.CreateClient();
        using var pedido = new HttpRequestMessage(HttpMethod.Post, "/api/Prova")
        {
            Content = JsonContent.Create(new
            {
                titulo = "Prova válida",
                dataHoraInicio = DateTime.UtcNow.AddDays(1),
                dataHoraFim = DateTime.UtcNow.AddDays(1).AddHours(2),
            }),
        };
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _api.Token(Perfil.ProfessorDono));

        var resposta = await cliente.SendAsync(pedido);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
    }
}
