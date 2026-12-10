using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
using ApiProvaOnline.Application.DTOs;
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

        private async Task<IActionResult?> ValidarPosseDaProvaAsync(int provaId)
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
        public async Task<IActionResult> CadastrarPerguntaObjetiva([FromBody] PerguntaObjetivaRequest request)
        {
            var erro = await ValidarPosseDaProvaAsync(request.IdProva);
            if (erro != null) return erro;

            var perguntaObjetiva = ParaEntidade(request);

            await _service.CadastrarPerguntaObjetivaAsync(perguntaObjetiva);
            return Created("", perguntaObjetiva);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<IActionResult> RemoverPerguntaObjetiva(int id)
        {
            var pergunta = await _service.BuscarPerguntaObjetivaAsync(id);
            if (pergunta == null)
                return NotFound("PerguntaObjetiva não encontrada");

            var erro = await ValidarPosseDaProvaAsync(pergunta.IdProva);
            if (erro != null) return erro;

            var resultado = await _service.RemoverPerguntaObjetivaAsync(id);
            if (resultado) return Ok("PerguntaObjetiva removida com sucesso");

            return NotFound("PerguntaObjetiva não encontrada");
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<IActionResult> BuscarPerguntaObjetiva(int id)
        {
            var pergunta = await _service.BuscarPerguntaObjetivaAsync(id);
            if (pergunta == null) return NotFound();

            var erro = await ValidarPosseDaProvaAsync(pergunta.IdProva);
            if (erro != null) return erro;

            return Ok(pergunta);
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> ListarPerguntasObjetivas()
        {
            var perguntas = await _service.ListarPerguntasObjetivasAsync();
            return Ok(perguntas);
        }

        [HttpGet("Prova/{provaId}")]
        [Authorize(Roles = "aluno,admin,professor")]
        public async Task<IActionResult> ListarPorProva(int provaId)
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
            var dto = perguntas.Select(p => new ListarPerguntarProvaDTO
            {
                id = p.Id,
                titulo = p.Titulo,
                descricao = p.Descricao,
                enunciado = p.Descricao,
                OpcaoA = p.OpcaoA,
                OpcaoB = p.OpcaoB,
                OpcaoC = p.OpcaoC,
                OpcaoD = p.OpcaoD,
                pontuacao = p.Pontuacao,
                alternativas = new List<string> { p.OpcaoA, p.OpcaoB, p.OpcaoC, p.OpcaoD }
            });

            return Ok(dto);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<IActionResult> AtualizarPerguntaObjetiva(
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

            return Ok(existente);
        }
    }
}
