using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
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
    [Authorize(Roles = "aluno,admin,professor")]
    public class PerguntaController : ControllerBase
    {
        private readonly PerguntaService _service;
        private readonly ProvaService _provaService;

        public PerguntaController(PerguntaService service, ProvaService provaService)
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
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<PerguntaDTO>> CadastrarPergunta([FromBody] PerguntaRequest request)
        {
            var erro = await ValidarPosseDaProvaAsync(request.IdProva);
            if (erro != null) return erro;

            var pergunta = new Pergunta
            {
                Titulo = request.Titulo,
                Descricao = request.Descricao,
                Pontuacao = request.Pontuacao,
                IdProva = request.IdProva
            };

            await _service.CadastrarPerguntaAsync(pergunta);
            return Created("", pergunta.ToDto());
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<bool>> RemoverPergunta(int id)
        {
            var pergunta = await _service.BuscarPerguntaAsync(id);
            if (pergunta == null)
                return NotFound(new { message = "Pergunta não encontrada." });

            var erro = await ValidarPosseDaProvaAsync(pergunta.IdProva);
            if (erro != null) return erro;

            var resultado = await _service.RemoverPerguntaAsync(id);
            if (!resultado)
                return NotFound(new { message = "Pergunta não encontrada." });

            return Ok(true);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<PerguntaDTO>> BuscarPergunta(int id)
        {
            var pergunta = await _service.BuscarPerguntaAsync(id);
            if (pergunta == null) return NotFound();

            var erro = await ValidarPosseDaProvaAsync(pergunta.IdProva);
            if (erro != null) return erro;

            return Ok(pergunta.ToDto());
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<IEnumerable<PerguntaDTO>>> ListarPergunta()
        {
            var perguntas = await _service.ListarPerguntaAsync();
            return Ok(perguntas.Select(p => p.ToDto()));
        }

        [HttpGet("Prova/{provaId}")]
        [Authorize(Roles = "aluno,admin,professor")]
        public async Task<ActionResult<IEnumerable<PerguntaDTO>>> ListarPorProva(int provaId)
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
            return Ok(perguntas.Select(p => p.ToDto()));
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<PerguntaDTO>> AtualizarPergunta(int id, [FromBody] PerguntaRequest request)
        {
            var existente = await _service.BuscarPerguntaAsync(id);
            if (existente == null) return NotFound();

            var erro = await ValidarPosseDaProvaAsync(existente.IdProva);
            if (erro != null) return erro;

            if (User.IsInRole("professor") && request.IdProva != existente.IdProva)
            {
                var erroNovaProva = await ValidarPosseDaProvaAsync(request.IdProva);
                if (erroNovaProva != null) return erroNovaProva;
            }

            var pergunta = new Pergunta
            {
                Id = id,
                Titulo = request.Titulo,
                Descricao = request.Descricao,
                Pontuacao = request.Pontuacao,
                IdProva = request.IdProva
            };
            var result = await _service.AtualizarPerguntaAsync(pergunta);
            if (!result) return NotFound();

            return Ok(existente.ToDto());
        }
    }
}
