using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ApiProvaOnline.IntegrationTests.Infra;

namespace ApiProvaOnline.IntegrationTests;

/// <summary>
/// Regras de "dados sensíveis" do CLAUDE.md, checadas na resposta HTTP real:
/// nota só depois do fim, gabarito nunca para o aluno, código da prova nunca para anônimo.
/// </summary>
[Collection(ColecaoApi.Nome)]
public sealed class RegrasDeAcessoTests
{
    private readonly ApiFactory _api;

    public RegrasDeAcessoTests(ApiFactory api) => _api = api;

    [FactComBanco]
    public async Task Aluno_nao_ve_a_nota_antes_do_fim_da_prova()
    {
        var d = _api.Dados;
        var resposta = await Get($"/api/AlunoRespostaObjetiva/PontuacaoAluno?alunoId={d.AlunoId}&provaId={d.ProvaAbertaId}", Perfil.AlunoDaProva);

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        var corpo = await Json(resposta);
        Assert.True(corpo.TryGetProperty("disponivelEm", out _));
        Assert.False(corpo.TryGetProperty("notaParcial", out _));
    }

    [FactComBanco]
    public async Task Aluno_ve_a_nota_depois_do_fim_da_prova()
    {
        var d = _api.Dados;
        var resposta = await Get($"/api/AlunoRespostaObjetiva/PontuacaoAluno?alunoId={d.AlunoProvaEncerradaId}&provaId={d.ProvaEncerradaId}", Perfil.AlunoProvaEncerrada);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [FactComBanco]
    public async Task Aluno_nao_recebe_o_gabarito_das_objetivas()
    {
        var resposta = await Get($"/api/PerguntaObjetiva/Prova/{_api.Dados.ProvaAbertaId}", Perfil.AlunoDaProva);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("opcaoCorreta", texto, StringComparison.OrdinalIgnoreCase);
        var perguntas = await Json(resposta);
        Assert.Equal(1, perguntas.GetArrayLength());
    }

    [FactComBanco]
    public async Task Anonimo_nao_recebe_o_codigo_da_prova()
    {
        var resposta = await Get($"/api/Prova/{_api.Dados.ProvaAbertaId}", Perfil.Anonimo);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("", (await Json(resposta)).GetProperty("codigo").GetString());
    }

    [FactComBanco]
    public async Task Professor_dono_recebe_o_codigo_da_prova()
    {
        var resposta = await Get($"/api/Prova/{_api.Dados.ProvaAbertaId}", Perfil.ProfessorDono);

        Assert.Equal(_api.Dados.ProvaAbertaCodigo, (await Json(resposta)).GetProperty("codigo").GetString());
    }

    [FactComBanco]
    public async Task Respostas_nao_expoem_senha_de_professor()
    {
        var resposta = await Get($"/api/Professor/{_api.Dados.ProfessorDonoId}", Perfil.Admin);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("senha", texto, StringComparison.OrdinalIgnoreCase);
    }

    [FactComBanco]
    public async Task Entrar_na_prova_devolve_token_que_le_as_perguntas()
    {
        using var cliente = _api.CreateClient();
        var entrada = await cliente.PostAsJsonAsync("/api/Prova/Entrar", new
        {
            nome = "Aluno Novo",
            dataNascimento = "2006-01-02",
            codigoProva = _api.Dados.ProvaAbertaCodigo,
        });
        Assert.Equal(HttpStatusCode.OK, entrada.StatusCode);
        var token = (await Json(entrada)).GetProperty("token").GetString();

        using var pedido = new HttpRequestMessage(HttpMethod.Get, $"/api/Pergunta/Prova/{_api.Dados.ProvaAbertaId}");
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var perguntas = await cliente.SendAsync(pedido);

        Assert.Equal(HttpStatusCode.OK, perguntas.StatusCode);
    }

    [FactComBanco]
    public async Task Entrar_numa_prova_encerrada_e_recusado()
    {
        using var cliente = _api.CreateClient();
        var entrada = await cliente.PostAsJsonAsync("/api/Prova/Entrar", new
        {
            nome = "Atrasado",
            dataNascimento = "2006-01-02",
            codigoProva = "FECHAD",
        });

        Assert.Equal(HttpStatusCode.BadRequest, entrada.StatusCode);
    }

    private async Task<HttpResponseMessage> Get(string rota, Perfil perfil)
    {
        using var cliente = _api.CreateClient();
        using var pedido = new HttpRequestMessage(HttpMethod.Get, rota);
        var token = _api.Token(perfil);
        if (token != null)
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await cliente.SendAsync(pedido);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage resposta) =>
        JsonDocument.Parse(await resposta.Content.ReadAsStringAsync()).RootElement;
}
