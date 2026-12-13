namespace ApiProvaOnline.Application.DTOs.Responses
{
    /// <summary>Resposta de POST /api/Prova/Entrar: sessão do aluno na prova.</summary>
    public class EntrarProvaResponse
    {
        public int AlunoId { get; set; }
        public int ProvaId { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public int TotalQuestoes { get; set; }
        /// <summary>JWT de sessão do aluno, vinculado ao aluno e à prova.</summary>
        public string Token { get; set; } = string.Empty;
    }
}
