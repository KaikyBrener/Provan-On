using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
using ApiProvaOnline.Application.DTOs;
using ApiProvaOnline.Application.DTOs.Responses;
using ApiProvaOnline.Application.Services;
using ApiProvaOnline.Application.Mappings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ApiProvaOnline.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin,professor")]
    public class AlunoController : ControllerBase
    {
        private readonly AlunoService _service;
        private readonly ProvaService _provaService;

        public AlunoController(AlunoService service, ProvaService provaService)
        {
            _service = service;
            _provaService = provaService;
        }

        private async Task<ActionResult?> ValidarPosseDaProvaAsync(int provaId)
        {
            if (!User.IsInRole("professor")) return null;

            if (!int.TryParse(User.FindFirstValue("Id"), out var tokenProfessorId))
                return Unauthorized();

            var prova = await _provaService.BuscarProvaAsync(provaId);
            if (prova == null)
                return NotFound(new { message = "Prova não encontrada." });

            if (prova.IdProfessor != tokenProfessorId)
                return Forbid();

            return null;
        }

        [HttpPost]
        public async Task<ActionResult<AlunoDTO>> CadastrarAluno([FromBody] AlunoRequest request)
        {
            if (request.IdProva is not > 0)
                return BadRequest(new { message = "A prova é obrigatória." });

            var erro = await ValidarPosseDaProvaAsync(request.IdProva.Value);
            if (erro != null) return erro;

            var aluno = new Aluno
            {
                Nome = request.Nome,
                DataNascimento = request.DataNascimento.Date,
                IdProva = request.IdProva.Value
            };

            await _service.CadastrarAlunoAsync(aluno);
            return Created("", aluno.ToDto());
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<bool>> RemoverAluno(int id)
        {
            var aluno = await _service.BuscarAlunoAsync(id);
            if (aluno == null)
                return NotFound(new { message = "O aluno não foi encontrado." });

            var erro = await ValidarPosseDaProvaAsync(aluno.IdProva);
            if (erro != null) return erro;

            var resultado = await _service.RemoverAlunoAsync(id);
            if (!resultado)
                return NotFound(new { message = "O aluno não foi encontrado." });

            return Ok(true);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<AlunoDTO>> BuscarAluno(int id)
        {
            var aluno = await _service.BuscarAlunoAsync(id);
            if (aluno == null) return NotFound();

            var erro = await ValidarPosseDaProvaAsync(aluno.IdProva);
            if (erro != null) return erro;

            return Ok(aluno.ToDto());
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<IEnumerable<AlunoDTO>>> ListarAlunos()
        {
            var alunos = await _service.ListarAlunoAsync();
            return Ok(alunos.Select(x => x.ToDto()));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<AlunoDTO>> AtualizarAluno(int id, [FromBody] AlunoRequest request)
        {
            var existente = await _service.BuscarAlunoAsync(id);
            if (existente == null) return NotFound();

            var erro = await ValidarPosseDaProvaAsync(existente.IdProva);
            if (erro != null) return erro;

            var idProva = request.IdProva ?? existente.IdProva;
            if (User.IsInRole("professor") && idProva != existente.IdProva)
            {
                var erroNovaProva = await ValidarPosseDaProvaAsync(idProva);
                if (erroNovaProva != null) return erroNovaProva;
            }

            var aluno = new Aluno
            {
                Id = id,
                Nome = request.Nome,
                DataNascimento = request.DataNascimento.Date,
                IdProva = idProva
            };
            var result = await _service.AtualizarAlunoAsync(aluno);
            if (!result) return NotFound();

            return Ok(existente.ToDto());
        }

        [HttpGet("{id}/Historico")]
        public async Task<ActionResult<IEnumerable<HistoricoAlunoDTO>>> ObterHistorico(int id)
        {
            var aluno = await _service.BuscarAlunoAsync(id);
            if (aluno == null)
                return NotFound(new { message = "Nenhum histórico encontrado para o aluno." });

            var erro = await ValidarPosseDaProvaAsync(aluno.IdProva);
            if (erro != null) return erro;

            var lista = (await _service.HistoricoDeAlunoAsync(id)).ToList();
            if (lista.Count == 0)
                return NotFound(new { message = "Nenhum histórico encontrado para o aluno." });

            return Ok(lista);
        }

        [HttpGet("Prova/{provaId}")]
        public async Task<ActionResult<IEnumerable<AlunoDTO>>> ListarAlunosPorProva(int provaId)
        {
            var erro = await ValidarPosseDaProvaAsync(provaId);
            if (erro != null) return erro;

            var alunos = await _service.ListarPorProvaAsync(provaId);
            return Ok(alunos.Select(x => x.ToDto()));
        }
    }
}
