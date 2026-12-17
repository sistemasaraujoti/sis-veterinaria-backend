using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ComprobanteSerieController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ComprobanteSerieController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>Series de un tipo de comprobante (?codigo=01) o de todos.</summary>
        [HttpGet]
        public async Task<ActionResult<List<ComprobanteSerieDto>>> Listar(
            [FromQuery] string? codigo = null, [FromQuery] bool soloHabilitadas = false)
        {
            return await _mediator.Send(new ConsultaComprobanteSerie.Ejecuta
            {
                Codigo = codigo,
                SoloHabilitadas = soloHabilitadas
            });
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarComprobanteSerie.Ejecuta data)
        {
            try
            {
                var serie = await _mediator.Send(data);
                return Ok(new { serie });
            }
            catch (ComprobanteSerieInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Cambia el nombre de la serie y/o el último correlativo usado.</summary>
        [HttpPut("{codigo}/{serie}")]
        public async Task<IActionResult> Actualizar(string codigo, string serie, ActualizarComprobanteSerie.Ejecuta data)
        {
            data.Codigo = codigo;
            data.Serie = serie;

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Serie actualizada" });
            }
            catch (ComprobanteSerieInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ComprobanteSerieNoEncontradaException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{codigo}/{serie}/estado")]
        public async Task<IActionResult> CambiarEstado(string codigo, string serie, CambiarEstadoComprobanteSerie.Ejecuta data)
        {
            data.Codigo = codigo;
            data.Serie = serie;

            if (data.Estado != "0" && data.Estado != "1")
            {
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Serie habilitada" : "Serie deshabilitada" });
            }
            catch (ComprobanteSerieNoEncontradaException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }
    }
}
