using ApiProvaOnline.Models;
using ApiProvaOnline.Application.Services;
using ApiProvaOnline.Application.DTOs.Requests;
using ApiProvaOnline.Application.DTOs.Responses;
using ApiProvaOnline.Infrastructure.Security;
using Microsoft.AspNetCore.Cors;
using ApiProvaOnline.Application.Mappings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace ApiProvaOnline.Controllers
{
    [EnableCors("PermitirLocalhost")]
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin,professor")]
    public class ProvaController : ControllerBase
    {
        private readonly ProvaService _service;
        private readonly AlunoService _alunoService;
        private readonly TokenService _tokenService;

        public ProvaController(ProvaService service, AlunoService alunoService,
            TokenService tokenService)
        {
            _service = service;
            _alunoService = alunoService;
            _tokenService = tokenService;
        }

        [HttpPost]
        public async Task<ActionResult<ProvaDTO>> CadastrarProva([FromBody] ProvaRequest request)
        {
            var prova = new Prova
            {
                Titulo = request.Titulo,
                DataHoraInicio = request.DataHoraInicio,
                DataHoraFim = request.DataHoraFim,
                IdProfessor = request.IdProfessor
            };

            // Professor só pode criar prova para si mesmo
            if (User.IsInRole("professor"))
            {
                if (!int.TryParse(User.FindFirstValue("Id"), out var profId))
                    return Unauthorized();
                prova.IdProfessor = profId;
            }
            else if (prova.IdProfessor <= 0)
            {
                return BadRequest(new { message = "Informe o professor da prova." });
            }

            await _service.CadastrarProvaAsync(prova);
            var dto = prova.ToDto();
            return Created("", dto);
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<bool>> RemoverProva(int id)
        {
            if (User.IsInRole("professor"))
            {
                var prova = await _service.BuscarProvaAsync(id);
                if (prova == null) return NotFound();
                if (!int.TryParse(User.FindFirstValue("Id"), out var professorId) || prova.IdProfessor != professorId)
                    return Forbid();
            }

            bool resultado = await _service.RemoverProvaAsync(id);
            if (resultado) return Ok(resultado);
            return NotFound();
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<ProvaDTO>> BuscarProva(int id)
        {
            var prova = await _service.BuscarProvaAsync(id);
            if (prova == null) return NotFound();
            var dto = prova.ToDto();
            
            if (User.Identity?.IsAuthenticated != true || User.IsInRole("aluno"))
            {
                dto.Codigo = ""; // Não expor o código de acesso
            }

            return Ok(dto);
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<IEnumerable<ProvaDTO>>> ListarProva()
        {
            var provas = await _service.ListarProvaAsync();
            var dtos = provas.Select(x => x.ToDto());
            return Ok(dtos);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ProvaDTO>> AtualizarProva(int id, [FromBody] ProvaRequest request)
        {
            var existente = await _service.BuscarProvaAsync(id);
            if (existente == null) return NotFound();

            var idProfessor = request.IdProfessor > 0 ? request.IdProfessor : existente.IdProfessor;
            if (User.IsInRole("professor"))
            {
                if (!int.TryParse(User.FindFirstValue("Id"), out var professorId) || existente.IdProfessor != professorId)
                    return Forbid();
                idProfessor = professorId; // Não permite trocar o professor dono
            }

            var prova = new Prova
            {
                Id = id,
                Titulo = request.Titulo,
                DataHoraInicio = request.DataHoraInicio,
                DataHoraFim = request.DataHoraFim,
                IdProfessor = idProfessor
            };

            var result = await _service.AtualizarProvaAsync(prova);
            if (!result) return NotFound();
            var atualizada = await _service.BuscarProvaAsync(id);
            return Ok(atualizada!.ToDto());
        }

        [HttpGet("Professor/{professorId}")]
        public async Task<ActionResult<IEnumerable<ProvaDTO>>> ListarProvasProfessor(int professorId)
        {
            // Professor só pode listar suas próprias provas
            if (User.IsInRole("professor"))
            {
                if (!int.TryParse(User.FindFirstValue("Id"), out var jwtProfId) || jwtProfId != professorId)
                    return Forbid();
            }

            var provas = await _service.ListarProvasProfessorAsync(professorId);
            var dtos = provas.Select(x => x.ToDto());
            return Ok(dtos);
        }

        [HttpGet("Codigo/{codigo}")]
        public async Task<ActionResult<ProvaDTO>> BuscarProvaPorCodigo(string codigo)
        {
            var prova = await _service.BuscarProvaPorCodigoAsync(codigo);
            if (prova == null) return NotFound(new { message = "Código de acesso inválido." });
            var dto = prova.ToDto();
            return Ok(dto);
        }

        [HttpPost("Entrar")]
        [AllowAnonymous]
        [EnableRateLimiting("entrar-prova")]
        public async Task<ActionResult<EntrarProvaResponse>> Entrar([FromBody] EntrarProvaRequest request)
        {
            var prova = await _service.BuscarProvaPorCodigoAsync(request.CodigoProva);
            if (prova == null) return NotFound(new { message = "Código de prova inválido." });

            var agora = DateTime.UtcNow;
            if (agora < prova.DataHoraInicio || agora > prova.DataHoraFim)
                return BadRequest(new { message = "A prova não está no período de realização." });

            var aluno = await _alunoService.BuscarPorNomeDataNascimentoProvaAsync(
                request.Nome, request.DataNascimento, prova.Id);

            if (aluno == null)
            {
                aluno = new Aluno
                {
                    Nome = request.Nome,
                    DataNascimento = request.DataNascimento,
                    IdProva = prova.Id,
                    DataHoraRegistro = DateTime.UtcNow
                };
                await _alunoService.CadastrarAlunoAsync(aluno);
            }

            // Gera token JWT de sessão para o aluno (vinculado ao alunoId e provaId)
            var token = _tokenService.GenerateTokenAluno(aluno.Id, prova.Id, aluno.Nome);

            return Ok(new EntrarProvaResponse
            {
                AlunoId = aluno.Id,
                ProvaId = prova.Id,
                Titulo = prova.Titulo,
                TotalQuestoes = prova.PerguntasObjetivas.Count,
                Token = token
            });
        }
    }
}
