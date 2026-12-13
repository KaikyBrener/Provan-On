using ApiProvaOnline.Application.DTOs;
using ApiProvaOnline.Application.DTOs.Responses;
using ApiProvaOnline.Models;

namespace ApiProvaOnline.Application.Mappings
{
    /// <summary>
    /// Conversão das entidades para os DTOs de resposta. Substitui o AutoMapper:
    /// são poucos mapeamentos, e escritos à mão fica explícito o que sai na API
    /// (a senha, por exemplo, nunca é copiada).
    /// </summary>
    public static class Mapeamentos
    {
        public static ProvaDTO ToDto(this Prova p) => new()
        {
            Id = p.Id,
            IdProfessor = p.IdProfessor,
            Titulo = p.Titulo,
            Codigo = p.Codigo,
            DataHoraInicio = p.DataHoraInicio,
            DataHoraFim = p.DataHoraFim,
            DataHoraRegistro = p.DataHoraRegistro
        };

        public static ProfessorDTO ToDto(this Professor p) => new()
        {
            Id = p.Id,
            Nome = p.Nome,
            Email = p.Email,
            DataHoraRegistro = p.DataHoraRegistro
        };

        public static AdministrativoDTO ToDto(this Administrativo a) => new()
        {
            Id = a.Id,
            Nome = a.Nome,
            Email = a.Email,
            DataHoraRegistro = a.DataHoraRegistro
        };

        public static PerguntaDTO ToDto(this Pergunta p) => new()
        {
            Id = p.Id,
            Titulo = p.Titulo,
            Descricao = p.Descricao,
            Pontuacao = p.Pontuacao,
            IdProva = p.IdProva,
            DataHoraRegistro = p.DataHoraRegistro
        };

        public static PerguntaObjetivaDTO ToDto(this PerguntaObjetiva p) => new()
        {
            Id = p.Id,
            Titulo = p.Titulo,
            Descricao = p.Descricao,
            OpcaoA = p.OpcaoA,
            OpcaoB = p.OpcaoB,
            OpcaoC = p.OpcaoC,
            OpcaoD = p.OpcaoD,
            OpcaoCorreta = p.OpcaoCorreta.ToString(),
            Pontuacao = p.Pontuacao,
            IdProva = p.IdProva,
            DataHoraRegistro = p.DataHoraRegistro
        };

        /// <summary>Versão para o aluno durante a prova: sem a alternativa correta.</summary>
        public static ListarPerguntarProvaDTO ToDtoAluno(this PerguntaObjetiva p) => new()
        {
            Id = p.Id,
            Titulo = p.Titulo,
            Descricao = p.Descricao,
            Enunciado = p.Descricao,
            OpcaoA = p.OpcaoA,
            OpcaoB = p.OpcaoB,
            OpcaoC = p.OpcaoC,
            OpcaoD = p.OpcaoD,
            Pontuacao = p.Pontuacao,
            Alternativas = new List<string> { p.OpcaoA, p.OpcaoB, p.OpcaoC, p.OpcaoD }
        };

        public static AlunoRespostaDTO ToDto(this AlunoResposta r) => new()
        {
            Id = r.Id,
            IdAluno = r.IdAluno,
            IdPergunta = r.IdPergunta,
            Resposta = r.Resposta,
            PontuacaoFinal = r.PontuacaoFinal,
            DataHoraRegistro = r.DataHoraRegistro
        };

        public static AlunoRespostaObjetivaDTO ToDto(this AlunoRespostaObjetiva r) => new()
        {
            Id = r.Id,
            IdAluno = r.IdAluno,
            IdPerguntaObjetiva = r.IdPerguntaObjetiva,
            Resposta = r.Resposta.ToString(),
            PontuacaoFinal = r.PontuacaoFinal,
            DataHoraRegistro = r.DataHorRegistro
        };

        public static AlunoDTO ToDto(this Aluno a) => new()
        {
            Id = a.Id,
            Nome = a.Nome,
            DataNascimento = a.DataNascimento,
            DataHoraRegistro = a.DataHoraRegistro,
            IdProva = a.IdProva
        };
    }
}
