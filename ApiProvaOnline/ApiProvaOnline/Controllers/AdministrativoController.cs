using Microsoft.AspNetCore.Authorization;
using ApiProvaOnline.Models;
using ApiProvaOnline.Application.DTOs.Requests;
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
        public async Task<IActionResult> CadastrarAdministrativo([FromBody] CadastrarUsuarioRequest request)
        {
            var administrativo = new Administrativo { Nome = request.Nome, Email = request.Email, Senha = request.Senha };
            await _service.CadastrarAdministrativoAsync(administrativo);
            var dto = administrativo.ToDto();
            return Created("", dto);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> RemoverAdministrativo(int id)
        {
            bool resultado = await _service.RemoverAdministrativoAsync(id);
            if (resultado)
                return Ok("Alteração realizada com sucesso!");
            else
                return NotFound("Administrador não encontrado.");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> BuscarAdministrativo(int id)
        {
            var administrativo = await _service.BuscarAdministrativoAsync(id);
            if (administrativo == null) return NotFound();
            var dto = administrativo.ToDto();
            return Ok(dto);
        }

        [HttpGet]
        public async Task<IActionResult> ListarAdministrativo()
        {
            var administrativos = await _service.ListarAdministrativoAsync();
            var dtos = administrativos.Select(x => x.ToDto());
            return Ok(dtos);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> AtualizarAdministrativo(int id, [FromBody] AtualizarUsuarioRequest request)
        {
            var administrativo = new Administrativo { Id = id, Nome = request.Nome, Email = request.Email, Senha = request.Senha ?? string.Empty };
            var result = await _service.AtualizarAdministrativoAsync(administrativo);
            if (!result) return NotFound();
            var atualizado = await _service.BuscarAdministrativoAsync(id);
            return Ok(atualizado!.ToDto());
        }
    }
}
