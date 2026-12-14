namespace ApiProvaOnline.IntegrationTests.Infra;

/// <summary>
/// Um endpoint da API e quem pode chamá-lo.
/// </summary>
/// <param name="Papeis">Papéis aceitos ("admin", "professor", "aluno"); vazio = anônimo.</param>
/// <param name="ConfereDono">Professor só acessa se for dono da prova envolvida.</param>
/// <param name="ConfereProva">Aluno só acessa a prova do próprio token.</param>
/// <param name="ConfereAluno">Aluno só acessa os próprios dados, mesmo dentro da mesma prova.</param>
public sealed record Endpoint(
    string Nome,
    HttpMethod Metodo,
    Func<Dados, string> Rota,
    Func<Dados, object?> Corpo,
    string[] Papeis,
    bool ConfereDono = false,
    bool ConfereProva = false,
    bool ConfereAluno = false)
{
    public bool Anonimo => Papeis.Length == 0;
    public override string ToString() => Nome;
}

/// <summary>
/// Todos os endpoints da API. Endpoint novo entra aqui; o teste
/// <c>TodoEndpointDaApiEstaNaMatriz</c> falha se algum ficar de fora.
/// Os corpos são válidos, para que a resposta venha da autorização e não da validação.
/// </summary>
public static class Endpoints
{
    private static readonly string[] Admin = ["admin"];
    private static readonly string[] AdminProfessor = ["admin", "professor"];
    private static readonly string[] Aluno = ["aluno"];
    private static readonly string[] Todos = ["aluno", "admin", "professor"];
    private static readonly string[] Anonimo = [];

    private static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post, Put = HttpMethod.Put, Delete = HttpMethod.Delete;

    private static object Usuario() => new { nome = "Novo Usuário", email = $"novo{Guid.NewGuid():N}@teste.local", senha = "senha123" };
    private static object Prova(Dados d) => new
    {
        titulo = "Prova editada",
        dataHoraInicio = DateTime.UtcNow.AddHours(-1),
        dataHoraFim = DateTime.UtcNow.AddHours(3),
        idProfessor = d.ProfessorDonoId,
    };
    private static object AlunoReq(Dados d) => new { nome = "Aluno Editado", dataNascimento = "2005-05-10", idProva = d.ProvaAbertaId };
    private static object PerguntaReq(Dados d) => new { titulo = "Editada", descricao = "Texto", pontuacao = 1, idProva = d.ProvaAbertaId };
    private static object ObjetivaReq(Dados d) => new
    {
        titulo = "Editada", descricao = "Texto", opcaoA = "a", opcaoB = "b", opcaoC = "c", opcaoD = "d",
        opcaoCorreta = "A", pontuacao = 1, idProva = d.ProvaAbertaId,
    };
    private static object Pontuacao(Dados _) => new { pontuacaoFinal = 1 };
    private static object? SemCorpo(Dados _) => null;

    public static readonly Endpoint[] Todas =
    [
        // Auth
        new("POST Auth/login", Post, _ => "/api/Auth/login", _ => new { email = "ninguem@teste.local", senha = "errada" }, Anonimo),

        // Administrativo: só admin
        new("POST Administrativo", Post, _ => "/api/Administrativo", _ => Usuario(), Admin),
        new("GET Administrativo", Get, _ => "/api/Administrativo", SemCorpo, Admin),
        new("GET Administrativo/{id}", Get, d => $"/api/Administrativo/{d.AdminId}", SemCorpo, Admin),
        new("PUT Administrativo/{id}", Put, d => $"/api/Administrativo/{d.AdminId}", _ => Usuario(), Admin),
        new("DELETE Administrativo/{id}", Delete, d => $"/api/Administrativo/{d.AdminId}", SemCorpo, Admin),

        // Professor: só admin
        new("POST Professor", Post, _ => "/api/Professor", _ => Usuario(), Admin),
        new("GET Professor", Get, _ => "/api/Professor", SemCorpo, Admin),
        new("GET Professor/{id}", Get, d => $"/api/Professor/{d.ProfessorDonoId}", SemCorpo, Admin),
        new("PUT Professor/{id}", Put, d => $"/api/Professor/{d.ProfessorDonoId}", _ => Usuario(), Admin),
        new("DELETE Professor/{id}", Delete, d => $"/api/Professor/{d.ProfessorDonoId}", SemCorpo, Admin),

        // Prova
        new("POST Prova", Post, _ => "/api/Prova", Prova, AdminProfessor),
        new("GET Prova", Get, _ => "/api/Prova", SemCorpo, Admin),
        new("GET Prova/{id}", Get, d => $"/api/Prova/{d.ProvaAbertaId}", SemCorpo, Anonimo),
        new("PUT Prova/{id}", Put, d => $"/api/Prova/{d.ProvaAbertaId}", Prova, AdminProfessor, ConfereDono: true),
        new("DELETE Prova/{id}", Delete, d => $"/api/Prova/{d.ProvaAbertaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("GET Prova/Professor/{professorId}", Get, d => $"/api/Prova/Professor/{d.ProfessorDonoId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("GET Prova/Codigo/{codigo}", Get, d => $"/api/Prova/Codigo/{d.ProvaAbertaCodigo}", SemCorpo, AdminProfessor),
        new("POST Prova/Entrar", Post, _ => "/api/Prova/Entrar", _ => new { nome = "Ninguém", dataNascimento = "2005-05-10", codigoProva = "NAOEXI" }, Anonimo),

        // Aluno: admin e professor dono
        new("POST Aluno", Post, _ => "/api/Aluno", AlunoReq, AdminProfessor, ConfereDono: true),
        new("GET Aluno", Get, _ => "/api/Aluno", SemCorpo, Admin),
        new("GET Aluno/{id}", Get, d => $"/api/Aluno/{d.AlunoId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("PUT Aluno/{id}", Put, d => $"/api/Aluno/{d.AlunoId}", AlunoReq, AdminProfessor, ConfereDono: true),
        new("DELETE Aluno/{id}", Delete, d => $"/api/Aluno/{d.AlunoId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("GET Aluno/{id}/Historico", Get, d => $"/api/Aluno/{d.AlunoId}/Historico", SemCorpo, AdminProfessor, ConfereDono: true),
        new("GET Aluno/Prova/{provaId}", Get, d => $"/api/Aluno/Prova/{d.ProvaAbertaId}", SemCorpo, AdminProfessor, ConfereDono: true),

        // Pergunta discursiva
        new("POST Pergunta", Post, _ => "/api/Pergunta", PerguntaReq, AdminProfessor, ConfereDono: true),
        new("GET Pergunta", Get, _ => "/api/Pergunta", SemCorpo, Admin),
        new("GET Pergunta/{id}", Get, d => $"/api/Pergunta/{d.PerguntaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("PUT Pergunta/{id}", Put, d => $"/api/Pergunta/{d.PerguntaId}", PerguntaReq, AdminProfessor, ConfereDono: true),
        new("DELETE Pergunta/{id}", Delete, d => $"/api/Pergunta/{d.PerguntaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("GET Pergunta/Prova/{provaId}", Get, d => $"/api/Pergunta/Prova/{d.ProvaAbertaId}", SemCorpo, Todos, ConfereDono: true, ConfereProva: true),

        // Pergunta objetiva
        new("POST PerguntaObjetiva", Post, _ => "/api/PerguntaObjetiva", ObjetivaReq, AdminProfessor, ConfereDono: true),
        new("GET PerguntaObjetiva", Get, _ => "/api/PerguntaObjetiva", SemCorpo, Admin),
        new("GET PerguntaObjetiva/{id}", Get, d => $"/api/PerguntaObjetiva/{d.PerguntaObjetivaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("PUT PerguntaObjetiva/{id}", Put, d => $"/api/PerguntaObjetiva/{d.PerguntaObjetivaId}", ObjetivaReq, AdminProfessor, ConfereDono: true),
        new("DELETE PerguntaObjetiva/{id}", Delete, d => $"/api/PerguntaObjetiva/{d.PerguntaObjetivaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("GET PerguntaObjetiva/Prova/{provaId}", Get, d => $"/api/PerguntaObjetiva/Prova/{d.ProvaAbertaId}", SemCorpo, Todos, ConfereDono: true, ConfereProva: true),

        // Respostas discursivas
        new("POST AlunoResposta/CadastrarAlunoResposta", Post, _ => "/api/AlunoResposta/CadastrarAlunoResposta",
            d => new { idAluno = d.AlunoId, idPergunta = d.PerguntaId, resposta = "Outra resposta" }, Aluno, ConfereProva: true, ConfereAluno: true),
        new("GET AlunoResposta/BuscarAlunoResposta/{id}", Get, d => $"/api/AlunoResposta/BuscarAlunoResposta/{d.RespostaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("PUT AlunoResposta/AtualizarAlunoResposta/{id}", Put, d => $"/api/AlunoResposta/AtualizarAlunoResposta/{d.RespostaId}", Pontuacao, AdminProfessor, ConfereDono: true),
        new("DELETE AlunoResposta/RemoverAlunoResposta/{id}", Delete, d => $"/api/AlunoResposta/RemoverAlunoResposta/{d.RespostaId}", SemCorpo, AdminProfessor, ConfereDono: true),

        // Respostas objetivas e notas
        new("POST AlunoRespostaObjetiva/CadastrarAlunoRespostaObjetiva", Post, _ => "/api/AlunoRespostaObjetiva/CadastrarAlunoRespostaObjetiva",
            d => new { alunoId = d.AlunoId, perguntaObjetivaId = d.PerguntaObjetivaId, alternativaSelecionada = 1, provaId = d.ProvaAbertaId }, Aluno, ConfereProva: true, ConfereAluno: true),
        new("GET AlunoRespostaObjetiva/BuscarAlunoRespostaObjetiva/{id}", Get, d => $"/api/AlunoRespostaObjetiva/BuscarAlunoRespostaObjetiva/{d.RespostaObjetivaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("PUT AlunoRespostaObjetiva/AtualizarAlunoRespostaObjetiva/{id}", Put, d => $"/api/AlunoRespostaObjetiva/AtualizarAlunoRespostaObjetiva/{d.RespostaObjetivaId}", Pontuacao, AdminProfessor, ConfereDono: true),
        new("DELETE AlunoRespostaObjetiva/RemoverAlunoRespostaObjetivo/{id}", Delete, d => $"/api/AlunoRespostaObjetiva/RemoverAlunoRespostaObjetivo/{d.RespostaObjetivaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("POST AlunoRespostaObjetiva/CorrigirProva", Post, d => $"/api/AlunoRespostaObjetiva/CorrigirProva?alunoId={d.AlunoId}&provaId={d.ProvaAbertaId}", SemCorpo, AdminProfessor, ConfereDono: true),
        new("GET AlunoRespostaObjetiva/PontuacaoAluno", Get, d => $"/api/AlunoRespostaObjetiva/PontuacaoAluno?alunoId={d.AlunoId}&provaId={d.ProvaAbertaId}", SemCorpo, Todos, ConfereDono: true, ConfereProva: true, ConfereAluno: true),
        new("GET AlunoRespostaObjetiva/ListarPontuacoesProva/{provaId}", Get, d => $"/api/AlunoRespostaObjetiva/ListarPontuacoesProva/{d.ProvaAbertaId}", SemCorpo, AdminProfessor, ConfereDono: true),
    ];

    public static Endpoint Por(string nome) => Todas.Single(e => e.Nome == nome);
}
