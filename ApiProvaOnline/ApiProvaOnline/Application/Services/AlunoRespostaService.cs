using ApiProvaOnline.Application.Interfaces;
using ApiProvaOnline.Models;

namespace ApiProvaOnline.Application.Services
{
    public class AlunoRespostaService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAlunoRespostaRepository _repository;

        public AlunoRespostaService(IUnitOfWork unitOfWork, IAlunoRespostaRepository repository)
        {
            _unitOfWork = unitOfWork;
            _repository = repository;
        }

        public async Task<bool> ExisteRespostaAsync(int alunoId, int perguntaId)
        {
            return await _repository.ExisteRespostaAsync(alunoId, perguntaId);
        }

        public async Task CadastrarAlunoRespostaAsync(AlunoResposta alunoResposta)
        {
            var jaRespondeu = await _repository.ExisteRespostaAsync(
                alunoResposta.IdAluno, alunoResposta.IdPergunta);
            if (jaRespondeu)
                throw new InvalidOperationException("O aluno já respondeu esta questão.");

            alunoResposta.DataHoraRegistro = DateTime.UtcNow;
            await _repository.AddAsync(alunoResposta);
            await _unitOfWork.CommitAsync();
        }

        public async Task<bool> RemoverAlunoRespostaAsync(int id)
        {
            var resposta = await _repository.GetByIdAsync(id);
            if (resposta == null) return false;

            _repository.Remove(resposta);
            await _unitOfWork.CommitAsync();
            return true;
        }

        public async Task<AlunoResposta?> BuscarAlunoRespostaAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        /// <summary>Correção da resposta discursiva pelo professor. A resposta do aluno não muda.</summary>
        public async Task<bool> AtualizarPontuacaoAsync(int id, double pontuacaoFinal)
        {
            var existente = await _repository.GetByIdAsync(id);
            if (existente == null) return false;

            existente.PontuacaoFinal = pontuacaoFinal;

            _repository.Update(existente);
            await _unitOfWork.CommitAsync();
            return true;
        }
    }
}


