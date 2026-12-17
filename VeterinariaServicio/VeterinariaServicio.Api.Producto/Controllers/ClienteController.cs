using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClienteController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ClienteController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<ClienteDto>>> Listar([FromQuery] bool soloHabilitados = false)
        {
            return await _mediator.Send(new ConsultaCliente.Ejecuta { SoloHabilitados = soloHabilitados });
        }

        /// <summary>Buscador de la pantalla de ventas: habilitados por documento (empieza con) o nombre (contiene). Mínimo 3 caracteres.</summary>
        [HttpGet("buscar")]
        public async Task<ActionResult<List<ClienteDto>>> Buscar([FromQuery] string? texto, [FromQuery] int limite = BuscarClientes.LimitePorDefecto)
        {
            return await _mediator.Send(new BuscarClientes.Ejecuta { Texto = texto ?? string.Empty, Limite = limite });
        }

        /// <summary>Búsqueda exacta por documento (la usa el vendedor en caja).</summary>
        [HttpGet("documento/{tipo}/{numero}")]
        public async Task<IActionResult> BuscarPorDocumento(string tipo, string numero)
        {
            var cliente = await _mediator.Send(new BuscarClienteDocumento.Ejecuta { TipoDocumento = tipo, NumeroDocumento = numero });
            return cliente is null
                ? NotFound(new { mensaje = "No existe un cliente con ese documento" })
                : Ok(cliente);
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarCliente.Ejecuta data)
        {
            try
            {
                var id = await _mediator.Send(data);
                return Ok(new { idCliente = id, codigo = $"CLI{id:D7}" });
            }
            catch (ClienteInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ClienteDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> Actualizar(long id, ActualizarCliente.Ejecuta data)
        {
            data.IdCliente = id;

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Cliente actualizado" });
            }
            catch (ClienteInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ClienteNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ClienteGenericoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id:long}/estado")]
        public async Task<IActionResult> CambiarEstado(long id, CambiarEstadoCliente.Ejecuta data)
        {
            data.IdCliente = id;

            if (data.Estado != "0" && data.Estado != "1")
            {
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Cliente habilitado" : "Cliente deshabilitado" });
            }
            catch (ClienteNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ClienteGenericoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }
    }
}
