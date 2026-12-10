using ApiProvaOnline.Application.Interfaces;
using ApiProvaOnline.Infrastructure.Data;
using ApiProvaOnline.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiProvaOnline.Infrastructure.Repositories
{
    public class AlunoRespostaObjetivaRepository : BaseRepository<AlunoRespostaObjetiva>, IAlunoRespostaObjetivaRepository
    {
        public AlunoRespostaObjetivaRepository(ProvaOnDbContext context) : base(context) { }

        public async Task<IEnumerable<AlunoRespostaObjetiva>> GetByAlunoIdAsync(int alunoId)
        {
            return await _context.AlunoRespostasObjetivas
                .Where(ar => ar.IdAluno == alunoId)
                .Include(ar => ar.PerguntaObjetiva)
                .ToListAsync();
        }

        public async Task<IEnumerable<AlunoRespostaObjetiva>> GetByProvaIdAsync(int provaId)
        {
            // Aluno e Prova entram para a lista de notas mostrar o nome e o título.
            return await _context.AlunoRespostasObjetivas
                .Include(ar => ar.Aluno)
                .Include(ar => ar.PerguntaObjetiva)
                    .ThenInclude(p => p!.Prova)
                .Where(ar => ar.PerguntaObjetiva!.IdProva == provaId)
                .ToListAsync();
        }

        public async Task<IEnumerable<AlunoRespostaObjetiva>> GetByAlunoEProvaIdAsync(int alunoId, int provaId)
        {
            return await _context.AlunoRespostasObjetivas
                .Include(ar => ar.PerguntaObjetiva)
                .Where(ar => ar.IdAluno == alunoId && ar.PerguntaObjetiva!.IdProva == provaId)
                .ToListAsync();
        }

        public async Task<double> GetPontuacaoTotalAsync(int alunoId, int provaId)
        {
            return await _context.AlunoRespostasObjetivas
                .Include(ar => ar.PerguntaObjetiva)
                .Where(ar => ar.IdAluno == alunoId && ar.PerguntaObjetiva!.IdProva == provaId)
                .SumAsync(ar => ar.PontuacaoFinal);
        }

        public async Task<bool> ExisteRespostaAsync(int alunoId, int perguntaObjetivaId)
        {
            return await _context.AlunoRespostasObjetivas
                .AnyAsync(ar => ar.IdAluno == alunoId && ar.IdPerguntaObjetiva == perguntaObjetivaId);
        }
    }
}


