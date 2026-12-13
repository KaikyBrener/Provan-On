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
    [Authorize]
    public class AlunoRespostaController : ControllerBase
    {
        private readonly AlunoRespostaService _service;
        private readonly PerguntaService _perguntaService;
        private readonly ProvaService _provaService;

        public AlunoRespostaController(
            AlunoRespostaService service,
            PerguntaService perguntaService,
            ProvaService provaService)
        {
            _service = service;
            _perguntaService = perguntaService;
            _provaService = provaService;
        }

        [HttpPost("CadastrarAlunoResposta")]
        [Authorize(Roles = "aluno")]
        public async Task<ActionResult<OkResponse>> CadastrarAlunoResposta([FromBody] CadastrarRespostaDiscursivaRequest request)
        {
            if (!int.TryParse(User.FindFirstValue("AlunoId"), out var tokenAlunoId) ||
                !int.TryParse(User.FindFirstValue("ProvaId"), out var tokenProvaId))
                return Unauthorized(new { message = "Token de aluno inválido ou ausente." });

            if (tokenAlunoId != request.IdAluno)
                return Forbid();

            var prova = await _provaService.BuscarProvaAsync(tokenProvaId);
            if (prova == null)
                return NotFound(new { message = "Prova não encontrada." });

            if (DateTime.UtcNow > prova.DataHoraFim)
                return BadRequest(new { message = "O período da prova encerrou." });

            // O aluno só responde perguntas da prova do próprio token.
            var pergunta = await _perguntaService.BuscarPerguntaAsync(request.IdPergunta);
            if (pergunta == null)
                return NotFound(new { message = "Pergunta não encontrada." });

            if (pergunta.IdProva != tokenProvaId)
                return Forbid();

            var alunoResposta = new AlunoResposta
            {
                IdAluno = tokenAlunoId,
                IdPergunta = request.IdPergunta,
                Resposta = request.Resposta
            };

            var jaRespondeu = await _service.ExisteRespostaAsync(alunoResposta.IdAluno, alunoResposta.IdPergunta);
            if (jaRespondeu)
                return Conflict(new { message = "O aluno já respondeu esta questão." });

            try
            {
                await _service.CadastrarAlunoRespostaAsync(alunoResposta);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }

            return Ok(new OkResponse());
        }

        /// <summary>
        /// Admin passa direto. Professor só acessa respostas de perguntas das provas dele.
        /// </summary>
        private async Task<ActionResult?> ValidarPosseDaRespostaAsync(AlunoResposta resposta)
        {
            if (!User.IsInRole("professor")) return null;

            if (!int.TryParse(User.FindFirstValue("Id"), out var tokenProfessorId))
                return Unauthorized();

            var pergunta = await _perguntaService.BuscarPerguntaAsync(resposta.IdPergunta);
            if (pergunta == null)
                return NotFound(new { message = "Pergunta não encontrada." });

            var prova = await _provaService.BuscarProvaAsync(pergunta.IdProva);
            if (prova == null)
                return NotFound(new { message = "Prova não encontrada." });

            return prova.IdProfessor == tokenProfessorId ? null : Forbid();
        }

        [HttpDelete("RemoverAlunoResposta/{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<bool>> RemoverAlunoResposta(int id)
        {
            var resposta = await _service.BuscarAlunoRespostaAsync(id);
            if (resposta == null) return NotFound(new { message = "Resposta não encontrada." });

            var erro = await ValidarPosseDaRespostaAsync(resposta);
            if (erro != null) return erro;

            bool resultado = await _service.RemoverAlunoRespostaAsync(id);
            if (resultado)
                return Ok(resultado);
            else
                return NotFound(new { message = "Resposta não encontrada." });
        }

        [HttpGet("BuscarAlunoResposta/{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<AlunoRespostaDTO>> BuscarAlunoResposta(int id)
        {
            var resposta = await _service.BuscarAlunoRespostaAsync(id);
            if (resposta == null) return NotFound();

            var erro = await ValidarPosseDaRespostaAsync(resposta);
            if (erro != null) return erro;

            return Ok(resposta.ToDto());
        }

        [HttpPut("AtualizarAlunoResposta/{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<bool>> AtualizarAlunoResposta(int id, [FromBody] AtualizarPontuacaoRequest request)
        {
            var resposta = await _service.BuscarAlunoRespostaAsync(id);
            if (resposta == null) return NotFound(new { message = "Resposta não encontrada." });

            var erro = await ValidarPosseDaRespostaAsync(resposta);
            if (erro != null) return erro;

            bool resultado = await _service.AtualizarPontuacaoAsync(id, request.PontuacaoFinal);
            if (resultado)
                return Ok(resultado);
            else
                return NotFound(new { message = "Resposta não encontrada." });
        }
    }
}
