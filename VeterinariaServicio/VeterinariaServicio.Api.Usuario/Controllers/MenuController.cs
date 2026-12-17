using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Usuario.Aplicacion;
using VeterinariaServicio.Usuario.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Usuario.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MenuController : ControllerBase
    {
        private readonly IMediator _mediator;

        public MenuController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<MenuDto>>> Listar()
        {
            return await _mediator.Send(new ConsultaMenu.Ejecuta());
        }
        [HttpGet("usuario/{codUsuario}")]
        public async Task<ActionResult<List<MenuDto>>> ListarPorUsuario(string codUsuario)
        {
            return await _mediator.Send(new ConsultaMenuUsuario.Ejecuta { CodUsuario = codUsuario });
        }
    }
}
