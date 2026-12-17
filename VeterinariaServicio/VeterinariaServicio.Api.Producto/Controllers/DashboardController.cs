using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DashboardController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Cifras y gráficos del Dashboard. GET api/dashboard?codUsuario=12345678&amp;anio=2026&amp;periodoUsuario=M&amp;mesOffset=0
        /// El Administrador (perfil 01) ve todo el negocio; los demás perfiles, solo sus ventas.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Obtener([FromQuery] string? codUsuario, [FromQuery] int? anio,
            [FromQuery] string? periodoUsuario, [FromQuery] int mesOffset)
        {
            try
            {
                return Ok(await _mediator.Send(new ConsultaDashboard.Ejecuta
                {
                    CodUsuario = codUsuario,
                    Anio = anio,
                    PeriodoUsuario = periodoUsuario,
                    MesOffset = mesOffset
                }));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
