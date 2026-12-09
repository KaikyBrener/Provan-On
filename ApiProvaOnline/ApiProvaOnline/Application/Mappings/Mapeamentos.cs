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
