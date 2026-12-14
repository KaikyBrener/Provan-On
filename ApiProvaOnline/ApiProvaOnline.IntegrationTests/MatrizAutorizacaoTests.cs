using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using ApiProvaOnline.IntegrationTests.Infra;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ApiProvaOnline.IntegrationTests;

/// <summary>
/// Matriz endpoint × papel: todo endpoint protegido responde 401 sem token,
/// 403 com papel errado, 403 ao professor que não é dono da prova e 403 ao
/// aluno que tenta dados de outra prova ou de outro aluno.
/// As chamadas negadas não chegam à action, então não alteram o banco semeado.
/// </summary>
[Collection(ColecaoApi.Nome)]
public sealed class MatrizAutorizacaoTests
{
    private readonly ApiFactory _api;

    public MatrizAutorizacaoTests(ApiFactory api) => _api = api;

    private static readonly (Perfil Perfil, string Papel)[] PerfisComPapel =
    [
        (Perfil.Admin, "admin"),
        (Perfil.ProfessorDono, "professor"),
        (Perfil.AlunoDaProva, "aluno"),
    ];

    public static TheoryData<string> Protegidos() =>
        new(Endpoints.Todas.Where(e => !e.Anonimo).Select(e => e.Nome));

    public static TheoryData<string, Perfil> PapelErrado()
    {
        var dados = new TheoryData<string, Perfil>();
        foreach (var e in Endpoints.Todas.Where(e => !e.Anonimo))
            foreach (var (perfil, papel) in PerfisComPapel)
                if (!e.Papeis.Contains(papel))
                    dados.Add(e.Nome, perfil);
        return dados;
    }

    public static TheoryData<string> DoDono() =>
        new(Endpoints.Todas.Where(e => e.ConfereDono).Select(e => e.Nome));

    public static TheoryData<string> DaProva() =>
        new(Endpoints.Todas.Where(e => e.ConfereProva).Select(e => e.Nome));

    public static TheoryData<string> DoAluno() =>
        new(Endpoints.Todas.Where(e => e.ConfereAluno).Select(e => e.Nome));

    [TheoryComBanco]
    [MemberData(nameof(Protegidos))]
    public async Task Sem_token_responde_401(string endpoint)
    {
        var resposta = await Chamar(Endpoints.Por(endpoint), Perfil.Anonimo);
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [TheoryComBanco]
    [MemberData(nameof(PapelErrado))]
    public async Task Papel_errado_responde_403(string endpoint, Perfil perfil)
    {
        var resposta = await Chamar(Endpoints.Por(endpoint), perfil);
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [TheoryComBanco]
    [MemberData(nameof(DoDono))]
    public async Task Professor_que_nao_e_dono_responde_403(string endpoint)
    {
        var resposta = await Chamar(Endpoints.Por(endpoint), Perfil.ProfessorOutro);
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [TheoryComBanco]
    [MemberData(nameof(DaProva))]
    public async Task Aluno_de_outra_prova_responde_403(string endpoint)
    {
        var resposta = await Chamar(Endpoints.Por(endpoint), Perfil.AlunoOutraProva);
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [TheoryComBanco]
    [MemberData(nameof(DoAluno))]
    public async Task Outro_aluno_da_mesma_prova_responde_403(string endpoint)
    {
        var resposta = await Chamar(Endpoints.Por(endpoint), Perfil.AlunoMesmaProva);
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    // Garante que os 403 acima vêm da checagem de dono, e não de um bloqueio geral.
    [TheoryComBanco]
    [InlineData("GET Prova/Professor/{professorId}")]
    [InlineData("GET Aluno/{id}")]
    [InlineData("GET Aluno/Prova/{provaId}")]
    [InlineData("GET Pergunta/{id}")]
    [InlineData("GET PerguntaObjetiva/{id}")]
    [InlineData("GET Pergunta/Prova/{provaId}")]
    [InlineData("GET PerguntaObjetiva/Prova/{provaId}")]
    [InlineData("GET AlunoResposta/BuscarAlunoResposta/{id}")]
    [InlineData("GET AlunoRespostaObjetiva/BuscarAlunoRespostaObjetiva/{id}")]
    [InlineData("GET AlunoRespostaObjetiva/PontuacaoAluno")]
    [InlineData("GET AlunoRespostaObjetiva/ListarPontuacoesProva/{provaId}")]
    public async Task Professor_dono_e_admin_conseguem_ler(string endpoint)
    {
        var e = Endpoints.Por(endpoint);
        Assert.Equal(HttpStatusCode.OK, (await Chamar(e, Perfil.ProfessorDono)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Chamar(e, Perfil.Admin)).StatusCode);
    }

    [TheoryComBanco]
    [InlineData("GET Pergunta/Prova/{provaId}")]
    [InlineData("GET PerguntaObjetiva/Prova/{provaId}")]
    public async Task Aluno_le_as_perguntas_da_propria_prova(string endpoint)
    {
        var resposta = await Chamar(Endpoints.Por(endpoint), Perfil.AlunoDaProva);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    // Garante que a matriz não esquece endpoint novo. Não precisa de banco.
    [Fact]
    public void Todo_endpoint_da_API_esta_na_matriz()
    {
        var naApi = typeof(Program).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>())
                .Select(a =>
                {
                    var controller = t.Name[..^"Controller".Length];
                    var rota = string.IsNullOrEmpty(a.Template) ? controller : $"{controller}/{a.Template}";
                    return $"{a.HttpMethods.Single()} {rota}";
                }))
            .OrderBy(n => n)
            .ToList();

        var naMatriz = Endpoints.Todas.Select(e => e.Nome).OrderBy(n => n).ToList();

        Assert.Equal(naApi, naMatriz);
    }

    private async Task<HttpResponseMessage> Chamar(Endpoint e, Perfil perfil)
    {
        using var cliente = _api.CreateClient();
        using var pedido = new HttpRequestMessage(e.Metodo, e.Rota(_api.Dados));

        var token = _api.Token(perfil);
        if (token != null)
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var corpo = e.Corpo(_api.Dados);
        if (corpo != null)
            pedido.Content = JsonContent.Create(corpo);

        return await cliente.SendAsync(pedido);
    }
}
