using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
using ApiProvaOnline.Application.DTOs;
using ApiProvaOnline.Application.DTOs.Responses;
using ApiProvaOnline.Application.Mappings;
using ApiProvaOnline.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ApiProvaOnline.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Os papéis ficam em cada action: com Roles na classe, o [Authorize] da action
    // seria somado (E) e o aluno nunca acessaria ListarPorProva.
    [Authorize]
    public class PerguntaObjetivaController : ControllerBase
    {
        private readonly PerguntaObjetivaService _service;
        private readonly ProvaService _provaService;

        public PerguntaObjetivaController(PerguntaObjetivaService service, ProvaService provaService)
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

        private static PerguntaObjetiva ParaEntidade(PerguntaObjetivaRequest r, int id = 0) => new()
        {
            Id = id,
            Titulo = r.Titulo,
            Descricao = r.Descricao,
            OpcaoA = r.OpcaoA,
            OpcaoB = r.OpcaoB,
            OpcaoC = r.OpcaoC,
            OpcaoD = r.OpcaoD,
            OpcaoCorreta = char.ToUpperInvariant(r.OpcaoCorreta.Trim()[0]),
            Pontuacao = r.Pontuacao,
            IdProva = r.IdProva
        };

        [HttpPost]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<PerguntaObjetivaDTO>> CadastrarPerguntaObjetiva([FromBody] PerguntaObjetivaRequest request)
        {
            var erro = await ValidarPosseDaProvaAsync(request.IdProva);
            if (erro != null) return erro;

            var perguntaObjetiva = ParaEntidade(request);

            await _service.CadastrarPerguntaObjetivaAsync(perguntaObjetiva);
            return Created("", perguntaObjetiva.ToDto());
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<bool>> RemoverPerguntaObjetiva(int id)
        {
            var pergunta = await _service.BuscarPerguntaObjetivaAsync(id);
            if (pergunta == null)
                return NotFound(new { message = "Pergunta não encontrada." });

            var erro = await ValidarPosseDaProvaAsync(pergunta.IdProva);
            if (erro != null) return erro;

            var resultado = await _service.RemoverPerguntaObjetivaAsync(id);
            if (!resultado)
                return NotFound(new { message = "Pergunta não encontrada." });

            return Ok(true);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<PerguntaObjetivaDTO>> BuscarPerguntaObjetiva(int id)
        {
            var pergunta = await _service.BuscarPerguntaObjetivaAsync(id);
            if (pergunta == null) return NotFound();

            var erro = await ValidarPosseDaProvaAsync(pergunta.IdProva);
            if (erro != null) return erro;

            return Ok(pergunta.ToDto());
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<IEnumerable<PerguntaObjetivaDTO>>> ListarPerguntasObjetivas()
        {
            var perguntas = await _service.ListarPerguntasObjetivasAsync();
            return Ok(perguntas.Select(p => p.ToDto()));
        }

        /// <summary>Lista as perguntas da prova sem a alternativa correta (é o que o aluno vê).</summary>
        [HttpGet("Prova/{provaId}")]
        [Authorize(Roles = "aluno,admin,professor")]
        public async Task<ActionResult<IEnumerable<ListarPerguntarProvaDTO>>> ListarPorProva(int provaId)
        {
            if (User.IsInRole("aluno"))
            {
                if (!int.TryParse(User.FindFirstValue("ProvaId"), out var tokenProvaId))
                    return Unauthorized(new { message = "Token de sessão inválido." });

                if (provaId != tokenProvaId)
                    return Forbid();
            }
            else
            {
                var erro = await ValidarPosseDaProvaAsync(provaId);
                if (erro != null) return erro;
            }

            var perguntas = await _service.ListarPorProvaAsync(provaId);
            return Ok(perguntas.Select(p => p.ToDtoAluno()));
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<PerguntaObjetivaDTO>> AtualizarPerguntaObjetiva(
            int id, [FromBody] PerguntaObjetivaRequest request)
        {
            var existente = await _service.BuscarPerguntaObjetivaAsync(id);
            if (existente == null) return NotFound();

            var erro = await ValidarPosseDaProvaAsync(existente.IdProva);
            if (erro != null) return erro;

            if (User.IsInRole("professor") && request.IdProva != existente.IdProva)
            {
                var erroNovaProva = await ValidarPosseDaProvaAsync(request.IdProva);
                if (erroNovaProva != null) return erroNovaProva;
            }

            var result = await _service.AtualizarPerguntaObjetivaAsync(ParaEntidade(request, id));
            if (!result) return NotFound();

            return Ok(existente.ToDto());
        }
    }
}
