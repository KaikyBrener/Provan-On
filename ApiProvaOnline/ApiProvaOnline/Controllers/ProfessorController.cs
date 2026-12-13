using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
using ApiProvaOnline.Application.DTOs.Responses;
using ApiProvaOnline.Application.Services;
using ApiProvaOnline.Application.Mappings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ApiProvaOnline.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin")]
    public class ProfessorController : ControllerBase
    {
        private readonly ProfessorService _service;

        public ProfessorController(ProfessorService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<ActionResult<ProfessorDTO>> CadastrarProfessor([FromBody] CadastrarUsuarioRequest request)
        {
            var professor = new Professor { Nome = request.Nome, Email = request.Email, Senha = request.Senha };
            await _service.CadastrarProfessorAsync(professor);
            return Created("", professor.ToDto());
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<bool>> RemoverProfessor(int id)
        {
            var result = await _service.RemoverProfessorAsync(id);
            if (!result) return NotFound();
            return Ok(true);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ProfessorDTO>> BuscarProfessor(int id)
        {
            var professor = await _service.BuscarProfessorAsync(id);
            if (professor == null) return NotFound();
            return Ok(professor.ToDto());
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProfessorDTO>>> ListarProfessor()
        {
            var professores = await _service.ListarProfessoresAsync();
            return Ok(professores.Select(x => x.ToDto()));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ProfessorDTO>> AtualizarProfessor(int id, [FromBody] AtualizarUsuarioRequest request)
        {
            var professor = new Professor { Id = id, Nome = request.Nome, Email = request.Email, Senha = request.Senha ?? string.Empty };
            var result = await _service.AtualizarProfessorAsync(professor);
            if (!result) return NotFound();
            var atualizado = await _service.BuscarProfessorAsync(id);
            return Ok(atualizado!.ToDto());
        }
    }
}
