using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TipoPagoController : ControllerBase
    {
        private readonly IMediator _mediator;

        public TipoPagoController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<TipoPagoDto>>> Listar([FromQuery] bool soloHabilitados = false)
        {
            return await _mediator.Send(new ConsultaTipoPago.Ejecuta { SoloHabilitados = soloHabilitados });
        }
    }
}
