using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProveedorController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ProveedorController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<ProveedorDto>>> Listar([FromQuery] bool soloHabilitados = false)
        {
            return await _mediator.Send(new ConsultaProveedor.Ejecuta { SoloHabilitados = soloHabilitados });
        }

        /// <summary>Búsqueda exacta por RUC (la usarán las compras).</summary>
        [HttpGet("ruc/{ruc}")]
        public async Task<IActionResult> BuscarPorRuc(string ruc)
        {
            var proveedor = await _mediator.Send(new BuscarProveedorRuc.Ejecuta { Ruc = ruc });
            return proveedor is null
                ? NotFound(new { mensaje = "No existe un proveedor con ese RUC" })
                : Ok(proveedor);
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarProveedor.Ejecuta data)
        {
            try
            {
                var codigo = await _mediator.Send(data);
                return Ok(new { codProveedor = codigo });
            }
            catch (ProveedorInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ProveedorDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{codigo}")]
        public async Task<IActionResult> Actualizar(string codigo, ActualizarProveedor.Ejecuta data)
        {
            data.CodProveedor = codigo;

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Proveedor actualizado" });
            }
            catch (ProveedorInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ProveedorNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ProveedorGenericoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{codigo}/estado")]
        public async Task<IActionResult> CambiarEstado(string codigo, CambiarEstadoProveedor.Ejecuta data)
        {
            data.CodProveedor = codigo;

            if (data.Estado != "0" && data.Estado != "1")
            {
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Proveedor habilitado" : "Proveedor deshabilitado" });
            }
            catch (ProveedorNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ProveedorGenericoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }
    }
}
