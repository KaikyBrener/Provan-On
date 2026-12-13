namespace ApiProvaOnline.Application.DTOs.Responses
{
    // DTOs de saída que substituem entidades nas respostas da API.
    // O JSON sai em camelCase; os nomes são contrato com o frontend.

    /// <summary>Pergunta discursiva.</summary>
    public class PerguntaDTO
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public double Pontuacao { get; set; }
        public int IdProva { get; set; }
        public DateTime DataHoraRegistro { get; set; }
    }

    /// <summary>Pergunta objetiva vista por admin ou professor: inclui a alternativa correta.</summary>
    public class PerguntaObjetivaDTO
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string OpcaoA { get; set; } = string.Empty;
        public string OpcaoB { get; set; } = string.Empty;
        public string OpcaoC { get; set; } = string.Empty;
        public string OpcaoD { get; set; } = string.Empty;
        /// <summary>"A", "B", "C" ou "D".</summary>
        public string OpcaoCorreta { get; set; } = string.Empty;
        public double Pontuacao { get; set; }
        public int IdProva { get; set; }
        public DateTime DataHoraRegistro { get; set; }
    }

    /// <summary>Resposta discursiva de um aluno.</summary>
    public class AlunoRespostaDTO
    {
        public int Id { get; set; }
        public int IdAluno { get; set; }
        public int IdPergunta { get; set; }
        public string Resposta { get; set; } = string.Empty;
        public double PontuacaoFinal { get; set; }
        public DateTime DataHoraRegistro { get; set; }
    }

    /// <summary>Resposta objetiva de um aluno.</summary>
    public class AlunoRespostaObjetivaDTO
    {
        public int Id { get; set; }
        public int IdAluno { get; set; }
        public int IdPerguntaObjetiva { get; set; }
        /// <summary>"A", "B", "C" ou "D".</summary>
        public string Resposta { get; set; } = string.Empty;
        public double PontuacaoFinal { get; set; }
        public DateTime DataHoraRegistro { get; set; }
    }

    /// <summary>Usuário devolvido no login.</summary>
    public class UsuarioLogadoDTO
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        /// <summary>"admin" ou "professor".</summary>
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>403 de PontuacaoAluno quando a prova ainda não encerrou.</summary>
    public class NotaIndisponivelResponse
    {
        public string Message { get; set; } = string.Empty;
        /// <summary>Fim da prova (UTC): a partir daí a nota fica disponível.</summary>
        public DateTime DisponivelEm { get; set; }
    }

    /// <summary>Confirmação sem dados, usada quando a resposta não deve trazer o registro gravado.</summary>
    public class OkResponse
    {
        public bool Ok { get; set; } = true;
    }
}
