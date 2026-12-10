namespace ApiProvaOnline.Application.DTOs
{
    public class AlunoPontuacaoDTO
    {
        public int IdAluno { get; set; }

        public string aluno { get; set; } = string.Empty;

        public string Titulo { get; set; } = string.Empty;

        /// <summary>Soma das objetivas. Número, e não texto: o painel do professor soma esses valores.</summary>
        public double PontuacaoFinal { get; set; }
    }
}
