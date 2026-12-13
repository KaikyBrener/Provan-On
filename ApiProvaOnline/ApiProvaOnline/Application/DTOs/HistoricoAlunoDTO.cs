namespace ApiProvaOnline.Application.DTOs
{
    public class HistoricoAlunoDTO
    {

        public int id { get; set; }
        public string nome { get; set; } = string.Empty;
        public string prova { get; set; } = string.Empty;
        public string pergunta { get; set; } = string.Empty;
        public char opcaocorreta { get; set; }
        public double pontuacaofinal { get; set; }

    }
}


