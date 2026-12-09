using ApiProvaOnline.Application.Interfaces;
using ApiProvaOnline.Application.DTOs;
using ApiProvaOnline.Models;

namespace ApiProvaOnline.Application.Services
{
    public class ProvaService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IProvaRepository _repository;

        public ProvaService(IUnitOfWork unitOfWork, IProvaRepository repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        // Sem 0/O e 1/I/L, para o aluno não confundir ao digitar.
        private const string AlfabetoCodigo = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        private const int TamanhoCodigo = 6;

        public async Task CadastrarProvaAsync(Prova prova)
        {
            prova.DataHoraRegistro = DateTime.UtcNow;
            if (string.IsNullOrWhiteSpace(prova.Codigo))
                prova.Codigo = await GerarCodigoUnicoAsync();
            await _repository.AddAsync(prova);
            await _unitOfWork.CommitAsync();
        }

        public async Task<bool> RemoverProvaAsync(int id)
        {
            var prova = await _repository.GetByIdAsync(id);
            if (prova == null) return false;

            _repository.Remove(prova);
            await _unitOfWork.CommitAsync();
            return true;
        }

        public async Task<Prova?> BuscarProvaAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<IEnumerable<Prova>> ListarProvaAsync()
        {
            var provas = await _repository.GetAllAsync();
            return provas.OrderBy(p => p.Titulo);
        }

        public async Task<bool> AtualizarProvaAsync(Prova prova)
        {
            var existente = await _repository.GetByIdAsync(prova.Id);
            if (existente == null) return false;

            existente.Titulo = prova.Titulo;
            existente.DataHoraInicio = prova.DataHoraInicio;
            existente.DataHoraFim = prova.DataHoraFim;
            existente.DataHoraRegistro = prova.DataHoraRegistro;
            existente.Codigo = prova.Codigo;
            existente.IdProfessor = prova.IdProfessor;

            _repository.Update(existente);
            await _unitOfWork.CommitAsync();
            return true;
        }

        public async Task<IEnumerable<Prova>> ListarProvasProfessorAsync(int professorId)
        {
            return await _repository.GetByProfessorIdAsync(professorId);
        }

        public async Task<Prova?> BuscarProvaPorCodigoAsync(string codigo)
        {
            return await _repository.GetByCodigoAsync(codigo);
        }

        private async Task<string> GerarCodigoUnicoAsync()
        {
            for (var tentativa = 0; tentativa < 10; tentativa++)
            {
                var codigo = System.Security.Cryptography.RandomNumberGenerator.GetString(AlfabetoCodigo, TamanhoCodigo);
                if (await _repository.GetByCodigoAsync(codigo) == null)
                    return codigo;
            }
            throw new InvalidOperationException("Não foi possível gerar um código de acesso único.");
        }
    }
}



