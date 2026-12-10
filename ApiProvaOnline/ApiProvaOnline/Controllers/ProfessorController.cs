using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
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

        // POST: api/Professor
        [HttpPost]
        public async Task<IActionResult> CadastrarProfessor([FromBody] Professor professor)
        {
            await _service.CadastrarProfessorAsync(professor);
            var dto = professor.ToDto();
            return Created("", dto);
        }

        // DELETE: api/Professor/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> RemoverProfessor(int id)
        {
            var result = await _service.RemoverProfessorAsync(id);
            if (!result) return NotFound();
            return Ok(result);
        }

        // GET: api/Professor/5
        [HttpGet("{id}")]
        public async Task<IActionResult> BuscarProfessor(int id)
        {
            var professor = await _service.BuscarProfessorAsync(id);
            if (professor == null) return NotFound();
            var dto = professor.ToDto();
            return Ok(dto);
        }

        // GET: api/Professor
        [HttpGet]
        public async Task<IActionResult> ListarProfessor()
        {
            var professores = await _service.ListarProfessoresAsync();
            var dtos = professores.Select(x => x.ToDto());
            return Ok(dtos);
        }

        // PUT: api/Professor/5
        [HttpPut("{id}")]
        public async Task<IActionResult> AtualizarProfessor(int id, [FromBody] Professor professor)
        {
            // Garante que o Id no corpo é igual ao da rota
            professor.Id = id; 
            var result = await _service.AtualizarProfessorAsync(professor);
            if (!result) return NotFound();
            var dto = professor.ToDto();
            return Ok(dto);
        }
    }
}
