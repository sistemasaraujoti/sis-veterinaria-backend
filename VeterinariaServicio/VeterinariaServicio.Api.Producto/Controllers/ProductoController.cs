using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductoController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ProductoController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarProducto.Ejecuta data)
        {
            if (data.Items.Count == 0)
            {
                return BadRequest(new { mensaje = "No hay productos para registrar" });
            }

            if (data.Items.Any(i => string.IsNullOrWhiteSpace(i.IdMaterial)))
            {
                return BadRequest(new { mensaje = "Falta el material de uno o más productos" });
            }

            try
            {
                var filas = await _mediator.Send(data);
                return Ok(new { filasInsertadas = filas });
            }
            catch (ProductoDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Actualizar(ActualizarProducto.Ejecuta data)
        {
            if (string.IsNullOrWhiteSpace(data.IdProducto)
                || string.IsNullOrWhiteSpace(data.IdCategoria)
                || string.IsNullOrWhiteSpace(data.IdMaterial)
                || string.IsNullOrWhiteSpace(data.IdTalla))
            {
                return BadRequest(new { mensaje = "Falta el código, la categoría, el material o la talla del producto" });
            }

            if (data.DescripcionCambio && string.IsNullOrWhiteSpace(data.Descripcion))
            {
                return BadRequest(new { mensaje = "La descripción no puede estar vacía" });
            }

            if (data.PrecioCompra < 0 || data.PrecioVenta < 0 || data.PrecioVentaMayor < 0
                || data.PrecioVentaOferta < 0 || data.Stock < 0 || data.StockMinimo < 0)
            {
                return BadRequest(new { mensaje = "Los precios y el stock no pueden ser negativos" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Producto actualizado" });
            }
            catch (ProductoNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        [HttpPut("stock")]
        public async Task<IActionResult> AjustarStock(AjustarStock.Ejecuta data)
        {
            if (string.IsNullOrWhiteSpace(data.IdProducto) || string.IsNullOrWhiteSpace(data.IdMaterial) || string.IsNullOrWhiteSpace(data.IdTalla))
            {
                return BadRequest(new { mensaje = "Falta el código, el material o la talla del producto" });
            }

            if (data.Cantidad <= 0)
            {
                return BadRequest(new { mensaje = "La cantidad debe ser mayor que 0" });
            }

            if (data.Operacion != "A" && data.Operacion != "D")
            {
                return BadRequest(new { mensaje = "La operación debe ser 'A' (aumentar) o 'D' (disminuir)" });
            }

            try
            {
                var nuevoStock = await _mediator.Send(data);
                return Ok(new { nuevoStock });
            }
            catch (ProductoNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (StockInsuficienteException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}/foto")]
        public async Task<IActionResult> GuardarFoto(string id, [FromForm] IFormFile? archivo, [FromForm] string? codUsuario)
        {
            if (archivo is null || archivo.Length == 0)
            {
                return BadRequest(new { mensaje = "Seleccione una imagen" });
            }

            var tiposPermitidos = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!tiposPermitidos.Contains(archivo.ContentType))
            {
                return BadRequest(new { mensaje = "La imagen debe ser JPG, PNG o WEBP" });
            }

            using var memoria = new MemoryStream();
            await archivo.CopyToAsync(memoria);

            try
            {
                await _mediator.Send(new GuardarFotoProducto.Ejecuta
                {
                    IdProducto = id,
                    CodUsuario = codUsuario,
                    Foto = memoria.ToArray(),
                    TipoContenido = archivo.ContentType
                });
                return Ok(new { mensaje = "Foto actualizada" });
            }
            catch (ProductoNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpDelete("{id}/foto")]
        public async Task<IActionResult> EliminarFoto(string id)
        {
            try
            {
                await _mediator.Send(new EliminarFotoProducto.Ejecuta { IdProducto = id });
                return Ok(new { mensaje = "Foto eliminada" });
            }
            catch (ProductoNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        [HttpGet("{id}/foto")]
        public async Task<IActionResult> ObtenerFoto(string id)
        {
            var foto = await _mediator.Send(new ConsultaFotoProducto.Ejecuta { IdProducto = id });
            if (foto is null)
            {
                return NotFound();
            }

            return File(foto.Foto, foto.TipoContenido);
        }

        [HttpGet("duplicado")]
        public async Task<IActionResult> BuscarDuplicado(
            [FromQuery] string idProducto,
            [FromQuery] string idCategoria,
            [FromQuery] string idMaterial,
            [FromQuery] string idTalla,
            [FromQuery] string descripcion)
        {
            if (string.IsNullOrWhiteSpace(idProducto) || string.IsNullOrWhiteSpace(idCategoria)
                || string.IsNullOrWhiteSpace(idMaterial) || string.IsNullOrWhiteSpace(idTalla)
                || string.IsNullOrWhiteSpace(descripcion))
            {
                return BadRequest(new { mensaje = "Faltan datos para buscar el producto" });
            }

            var codigo = await _mediator.Send(new ConsultaProductoDuplicado.Ejecuta
            {
                IdProducto = idProducto,
                IdCategoria = idCategoria,
                IdMaterial = idMaterial,
                IdTalla = idTalla,
                Descripcion = descripcion
            });

            return Ok(new { existe = codigo is not null, idProducto = codigo });
        }

        [HttpGet("movimientos")]
        public async Task<IActionResult> ListarMovimientos([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta)
        {
            var (d, h) = ResolverRango(desde, hasta);
            if (d > h)
            {
                return BadRequest(new { mensaje = "La fecha 'desde' no puede ser mayor que 'hasta'" });
            }

            return Ok(await _mediator.Send(new ConsultaMovimientos.Ejecuta { Desde = d, Hasta = h }));
        }

        [HttpGet("{id}/movimientos")]
        public async Task<IActionResult> ListarMovimientosProducto(string id, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] string? idMaterial = null)
        {
            var (d, h) = ResolverRango(desde, hasta);
            if (d > h)
            {
                return BadRequest(new { mensaje = "La fecha 'desde' no puede ser mayor que 'hasta'" });
            }

            return Ok(await _mediator.Send(new ConsultaMovimientosProducto.Ejecuta { IdProducto = id, IdMaterial = idMaterial, Desde = d, Hasta = h }));
        }

        /// <summary>Si no se envían fechas: del primer día del mes actual hasta hoy (hora de Perú, UTC-5).</summary>
        private static (DateOnly desde, DateOnly hasta) ResolverRango(DateOnly? desde, DateOnly? hasta)
        {
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
            return (desde ?? new DateOnly(hoy.Year, hoy.Month, 1), hasta ?? hoy);
        }

        [HttpGet]
        public async Task<ActionResult<List<ProductoListaDto>>> Listar()
        {
            return await _mediator.Send(new ConsultaProducto.Ejecuta());
        }

        /// <summary>Buscador de la pantalla de ventas: código (empieza con) o descripción, material o categoría (contiene). Mínimo 2 caracteres.</summary>
        [HttpGet("buscar")]
        public async Task<ActionResult<List<ProductoListaDto>>> Buscar([FromQuery] string? texto, [FromQuery] int limite = BuscarProducto.LimitePorDefecto)
        {
            return await _mediator.Send(new BuscarProducto.Ejecuta { Texto = texto ?? string.Empty, Limite = limite });
        }

        [HttpGet("{id}/tallas")]
        public async Task<ActionResult<List<TallaStockDto>>> ListarTallas(string id, [FromQuery] string? idMaterial = null)
        {
            return await _mediator.Send(new ConsultaTallasProducto.Ejecuta { IdProducto = id, IdMaterial = idMaterial });
        }

        [HttpGet("{id}/detalle")]
        public async Task<ActionResult<List<ProductoDetalleDto>>> ListarDetalle(string id)
        {
            return await _mediator.Send(new ConsultaProductoDetalle.Ejecuta { IdProducto = id });
        }
    }
}
