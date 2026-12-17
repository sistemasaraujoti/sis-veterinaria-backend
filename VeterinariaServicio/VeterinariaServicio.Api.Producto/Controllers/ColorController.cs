using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ColorController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ColorController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<ColorDto>>> Listar([FromQuery] bool soloHabilitados = false)
        {
            return await _mediator.Send(new ConsultaColor.Ejecuta { SoloHabilitados = soloHabilitados });
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarColor.Ejecuta data)
        {
            var error = ColorReglas.Validar(data.Descripcion, data.Hex, data.Familia);
            if (error is not null)
            {
                return BadRequest(new { mensaje = error });
            }

            try
            {
                return Ok(await _mediator.Send(data));
            }
            catch (ColorDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
            catch (ColorLimiteException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Actualizar(string id, ActualizarColor.Ejecuta data)
        {
            data.IdColor = id;

            var error = ColorReglas.Validar(data.Descripcion, data.Hex, data.Familia);
            if (error is not null)
            {
                return BadRequest(new { mensaje = error });
            }

            try
            {
                return Ok(await _mediator.Send(data));
            }
            catch (ColorNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ColorDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(string id, CambiarEstadoColor.Ejecuta data)
        {
            data.IdColor = id;

            if (data.Estado != "0" && data.Estado != "1")
            {
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Color habilitado" : "Color deshabilitado" });
            }
            catch (ColorNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }
    }
}
