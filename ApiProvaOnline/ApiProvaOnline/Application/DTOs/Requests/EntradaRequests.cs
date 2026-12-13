namespace ApiProvaOnline.Application.DTOs.Requests
{
    // Corpos aceitos nos POST/PUT. Só trazem o que o cliente pode definir:
    // Id, datas de registro, código de acesso e pontuação calculada ficam com o servidor.
    // Os nomes seguem o que o frontend já envia (camelCase no JSON).

    public class ProvaRequest
    {
        public string Titulo { get; set; } = string.Empty;
        public DateTime DataHoraInicio { get; set; }
        public DateTime DataHoraFim { get; set; }

        /// <summary>Usado só pelo admin. Para o professor, vale o Id do token.</summary>
        public int IdProfessor { get; set; }
    }

    public class AlunoRequest
    {
        public string Nome { get; set; } = string.Empty;
        public DateTime DataNascimento { get; set; }

        /// <summary>Obrigatório ao cadastrar. Na edição, ausente mantém a prova atual.</summary>
        public int? IdProva { get; set; }
    }

    public class PerguntaRequest
    {
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public double Pontuacao { get; set; }
        public int IdProva { get; set; }
    }

    public class PerguntaObjetivaRequest
    {
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string OpcaoA { get; set; } = string.Empty;
        public string OpcaoB { get; set; } = string.Empty;
        public string OpcaoC { get; set; } = string.Empty;
        public string OpcaoD { get; set; } = string.Empty;
        public string OpcaoCorreta { get; set; } = string.Empty;
        public double Pontuacao { get; set; }
        public int IdProva { get; set; }
    }

    public class CadastrarRespostaDiscursivaRequest
    {
        public int IdAluno { get; set; }
        public int IdPergunta { get; set; }
        public string Resposta { get; set; } = string.Empty;
    }

    /// <summary>Cadastro de professor ou administrador.</summary>
    public class CadastrarUsuarioRequest
    {
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
    }

    /// <summary>Edição de professor ou administrador. Senha vazia ou ausente mantém a atual.</summary>
    public class AtualizarUsuarioRequest
    {
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Senha { get; set; }
    }

    /// <summary>Correção manual pelo professor: só a nota muda, nunca a resposta do aluno.</summary>
    public class AtualizarPontuacaoRequest
    {
        public double PontuacaoFinal { get; set; }
    }
}
