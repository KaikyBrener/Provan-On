using Microsoft.AspNetCore.Authorization;
using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
using ApiProvaOnline.Application.DTOs.Responses;
using ApiProvaOnline.Application.Services;
using ApiProvaOnline.Application.Mappings;
using Microsoft.AspNetCore.Mvc;

namespace ApiProvaOnline.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin")]
    public class AdministrativoController : ControllerBase
    {
        private readonly AdministrativoService _service;

        public AdministrativoController(AdministrativoService service)
        {
            _service = service;
        }

        [HttpPost]
        public async Task<ActionResult<AdministrativoDTO>> CadastrarAdministrativo([FromBody] CadastrarUsuarioRequest request)
        {
            var administrativo = new Administrativo { Nome = request.Nome, Email = request.Email, Senha = request.Senha };
            await _service.CadastrarAdministrativoAsync(administrativo);
            return Created("", administrativo.ToDto());
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<bool>> RemoverAdministrativo(int id)
        {
            bool resultado = await _service.RemoverAdministrativoAsync(id);
            if (!resultado) return NotFound(new { message = "Administrador não encontrado." });
            return Ok(true);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<AdministrativoDTO>> BuscarAdministrativo(int id)
        {
            var administrativo = await _service.BuscarAdministrativoAsync(id);
            if (administrativo == null) return NotFound();
            return Ok(administrativo.ToDto());
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<AdministrativoDTO>>> ListarAdministrativo()
        {
            var administrativos = await _service.ListarAdministrativoAsync();
            return Ok(administrativos.Select(x => x.ToDto()));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<AdministrativoDTO>> AtualizarAdministrativo(int id, [FromBody] AtualizarUsuarioRequest request)
        {
            var administrativo = new Administrativo { Id = id, Nome = request.Nome, Email = request.Email, Senha = request.Senha ?? string.Empty };
            var result = await _service.AtualizarAdministrativoAsync(administrativo);
            if (!result) return NotFound();
            var atualizado = await _service.BuscarAdministrativoAsync(id);
            return Ok(atualizado!.ToDto());
        }
    }
}
