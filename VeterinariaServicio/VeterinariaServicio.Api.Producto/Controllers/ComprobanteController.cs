using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ComprobanteController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ComprobanteController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<ComprobanteDto>>> Listar([FromQuery] bool soloHabilitados = false)
        {
            return await _mediator.Send(new ConsultaComprobante.Ejecuta { SoloHabilitados = soloHabilitados });
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarComprobante.Ejecuta data)
        {
            try
            {
                var codigo = await _mediator.Send(data);
                return Ok(new { codigo });
            }
            catch (ComprobanteInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ComprobanteDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{codigo}")]
        public async Task<IActionResult> Actualizar(string codigo, ActualizarComprobante.Ejecuta data)
        {
            data.Codigo = codigo;

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Comprobante actualizado" });
            }
            catch (ComprobanteInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ComprobanteNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ComprobanteDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{codigo}/estado")]
        public async Task<IActionResult> CambiarEstado(string codigo, CambiarEstadoComprobante.Ejecuta data)
        {
            data.Codigo = codigo;

            if (data.Estado != "0" && data.Estado != "1")
            {
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Comprobante habilitado" : "Comprobante deshabilitado" });
            }
            catch (ComprobanteNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }
    }
}
