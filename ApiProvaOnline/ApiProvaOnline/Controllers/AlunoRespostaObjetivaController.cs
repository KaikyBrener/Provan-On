using ApiProvaOnline.Application.Interfaces;
using ApiProvaOnline.Application.DTOs;
using ApiProvaOnline.Application.DTOs.Requests;
using ApiProvaOnline.Application.DTOs.Responses;
using ApiProvaOnline.Application.Mappings;
using ApiProvaOnline.Models;
using ApiProvaOnline.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ApiProvaOnline.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AlunoRespostaObjetivaController : ControllerBase
    {
        private readonly AlunoRespostaObjetivaService _service;
        private readonly ICorrecaoService _correcaoService;
        private readonly ProvaService _provaService;
        private readonly PerguntaObjetivaService _perguntaObjetivaService;

        public AlunoRespostaObjetivaController(
            AlunoRespostaObjetivaService service,
            ICorrecaoService correcaoService,
            ProvaService provaService,
            PerguntaObjetivaService perguntaObjetivaService)
        {
            _service = service;
            _correcaoService = correcaoService;
            _provaService = provaService;
            _perguntaObjetivaService = perguntaObjetivaService;
        }

        [HttpPost("CadastrarAlunoRespostaObjetiva")]
        [Authorize(Roles = "aluno")]
        public async Task<ActionResult<OkResponse>> CadastrarAlunoRespostaObjetiva(
            [FromBody] CadastrarRespostaObjetivaRequest request)
        {
            if (!int.TryParse(User.FindFirstValue("AlunoId"), out var tokenAlunoId) ||
                !int.TryParse(User.FindFirstValue("ProvaId"), out var tokenProvaId))
                return Unauthorized(new { message = "Token de aluno inválido ou ausente." });

            if (tokenAlunoId != request.AlunoId || tokenProvaId != request.ProvaId)
                return Forbid();

            if (request.AlternativaSelecionada < 0 || request.AlternativaSelecionada > 3)
                return BadRequest(new { message = "Alternativa selecionada inválida (use 0=A, 1=B, 2=C, 3=D)." });

            var prova = await _provaService.BuscarProvaAsync(tokenProvaId);
            if (prova == null)
                return NotFound(new { message = "Prova não encontrada." });

            if (DateTime.UtcNow > prova.DataHoraFim)
                return BadRequest(new { message = "O período da prova encerrou." });

            var pergunta = await _perguntaObjetivaService.BuscarPerguntaObjetivaAsync(request.PerguntaObjetivaId);
            if (pergunta == null)
                return NotFound(new { message = "Pergunta não encontrada." });

            if (pergunta.IdProva != tokenProvaId)
                return Forbid();

            var jaRespondeu = await _service.ExisteRespostaAsync(tokenAlunoId, request.PerguntaObjetivaId);
            if (jaRespondeu)
                return Conflict(new { message = "O aluno já respondeu esta questão." });

            var respostaChar = (char)('A' + request.AlternativaSelecionada);

            var alunoRespostaObjetiva = new AlunoRespostaObjetiva
            {
                IdAluno = tokenAlunoId,
                IdPerguntaObjetiva = request.PerguntaObjetivaId,
                Resposta = respostaChar
            };

            try
            {
                await _service.CadastrarAlunoRespostaObjetivaAsync(alunoRespostaObjetiva);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }

            // Não devolve a entidade: ela carrega a pontuação e, pelo fixup do EF,
            // pode trazer a pergunta com a alternativa correta.
            return Ok(new OkResponse());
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

        private async Task<ActionResult?> ValidarPosseDaRespostaAsync(AlunoRespostaObjetiva resposta)
        {
            if (!User.IsInRole("professor")) return null;

            var pergunta = await _perguntaObjetivaService.BuscarPerguntaObjetivaAsync(resposta.IdPerguntaObjetiva);
            if (pergunta == null)
                return NotFound(new { message = "Pergunta não encontrada." });

            return await ValidarPosseDaProvaAsync(pergunta.IdProva);
        }

        [HttpDelete("RemoverAlunoRespostaObjetivo/{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<bool>> RemoverAlunoRespostaObjetiva(int id)
        {
            var resposta = await _service.BuscarAlunoRespostaObjetivaAsync(id);
            if (resposta == null) return NotFound(new { message = "Resposta não encontrada." });

            var erro = await ValidarPosseDaRespostaAsync(resposta);
            if (erro != null) return erro;

            var resultado = await _service.RemoverAlunoRespostaObjetivaAsync(id);
            if (!resultado) return NotFound(new { message = "Resposta não encontrada." });

            return Ok(true);
        }

        [HttpGet("BuscarAlunoRespostaObjetiva/{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<AlunoRespostaObjetivaDTO>> BuscarAlunoRespostaObjetiva(int id)
        {
            var resposta = await _service.BuscarAlunoRespostaObjetivaAsync(id);
            if (resposta == null) return NotFound();

            var erro = await ValidarPosseDaRespostaAsync(resposta);
            if (erro != null) return erro;

            return Ok(resposta.ToDto());
        }

        [HttpPut("AtualizarAlunoRespostaObjetiva/{id}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<OkResponse>> AtualizarAlunoRespostaObjetiva(
            int id, [FromBody] AtualizarPontuacaoRequest request)
        {
            var existente = await _service.BuscarAlunoRespostaObjetivaAsync(id);
            if (existente == null) return NotFound();

            var erro = await ValidarPosseDaRespostaAsync(existente);
            if (erro != null) return erro;

            await _service.AtualizarPontuacaoAsync(id, request.PontuacaoFinal);
            return Ok(new OkResponse());
        }

        /// <summary>
        /// Recalcula a nota das objetivas de um aluno (por exemplo, depois de corrigir o gabarito).
        /// O aluno não precisa chamar: a nota de cada resposta é calculada quando ela é gravada.
        /// </summary>
        [HttpPost("CorrigirProva")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<OkResponse>> CorrigirProva(int alunoId, int provaId)
        {
            var erro = await ValidarPosseDaProvaAsync(provaId);
            if (erro != null) return erro;

            await _correcaoService.CorrigirProvaAsync(alunoId, provaId);
            return Ok(new OkResponse());
        }

        /// <summary>
        /// Nota parcial do aluno. Para o próprio aluno, só depois do fim da prova:
        /// antes disso responde 403 com o horário de liberação (NotaIndisponivelResponse).
        /// </summary>
        [HttpGet("PontuacaoAluno")]
        [Authorize(Roles = "aluno,admin,professor")]
        [ProducesResponseType(typeof(ResultadoParcialDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(NotaIndisponivelResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ResultadoParcialDTO>> CalcularPontuacao(int alunoId, int provaId)
        {
            if (User.IsInRole("aluno"))
            {
                if (!int.TryParse(User.FindFirstValue("AlunoId"), out var tokenAlunoId) ||
                    !int.TryParse(User.FindFirstValue("ProvaId"), out var tokenProvaId) ||
                    tokenAlunoId != alunoId || tokenProvaId != provaId)
                    return Forbid();

                // Antes do fim, a nota revelaria quais alternativas estão certas,
                // e o aluno poderia repassar isso para quem ainda está fazendo a prova.
                var prova = await _provaService.BuscarProvaAsync(provaId);
                if (prova == null)
                    return NotFound(new { message = "Prova não encontrada." });

                if (DateTime.UtcNow <= prova.DataHoraFim)
                    return StatusCode(StatusCodes.Status403Forbidden, new NotaIndisponivelResponse
                    {
                        Message = "A nota fica disponível depois que a prova encerrar.",
                        DisponivelEm = prova.DataHoraFim
                    });
            }
            else if (User.IsInRole("professor"))
            {
                var erro = await ValidarPosseDaProvaAsync(provaId);
                if (erro != null) return erro;
            }

            var pontuacao = await _correcaoService.CalcularPontuacaoAsync(alunoId, provaId);
            return Ok(pontuacao);
        }

        [HttpGet("ListarPontuacoesProva/{provaId}")]
        [Authorize(Roles = "admin,professor")]
        public async Task<ActionResult<IEnumerable<AlunoPontuacaoDTO>>> ListarPontuacoesProva(int provaId)
        {
            var erro = await ValidarPosseDaProvaAsync(provaId);
            if (erro != null) return erro;

            var pontuacoes = await _correcaoService.ListarPontuacoesProvaAsync(provaId);
            return Ok(pontuacoes);
        }
    }
}
