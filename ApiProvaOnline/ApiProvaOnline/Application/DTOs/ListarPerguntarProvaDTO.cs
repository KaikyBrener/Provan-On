namespace ApiProvaOnline.Application.DTOs
{
    /// <summary>Pergunta objetiva vista pelo aluno durante a prova: sem a alternativa correta.</summary>
    public class ListarPerguntarProvaDTO
    {
        public int Id { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Descricao { get; set; } = string.Empty;

        /// <summary>Mesmo texto de Descricao.</summary>
        public string Enunciado { get; set; } = string.Empty;

        public string OpcaoA { get; set; } = string.Empty;

        public string OpcaoB { get; set; } = string.Empty;

        public string OpcaoC { get; set; } = string.Empty;

        public string OpcaoD { get; set; } = string.Empty;

        public double Pontuacao { get; set; }

        /// <summary>As quatro alternativas, na ordem A, B, C, D.</summary>
        public List<string> Alternativas { get; set; } = new();
    }
}
