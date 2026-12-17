using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VentaController : ControllerBase
    {
        private readonly IMediator _mediator;

        public VentaController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarVenta.Ejecuta data)
        {
            try
            {
                var venta = await _mediator.Send(data);
                return Ok(venta);
            }
            catch (VentaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (ComprobanteSerieInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Ventas del mes frente al tope del Nuevo RUS (solo aviso): GET api/venta/tope-rus?fecha=2026-10-27</summary>
        [HttpGet("tope-rus")]
        public async Task<IActionResult> TopeRus([FromQuery] DateTime fecha)
        {
            return Ok(await _mediator.Send(new ConsultaTopeRus.Ejecuta { Fecha = fecha }));
        }

        /// <summary>Anulación interna (no avisa a SUNAT): devuelve el stock y guarda el motivo.</summary>
        [HttpPost("{idVenta:long}/anular")]
        public async Task<IActionResult> Anular(long idVenta, AnularVentaPeticion peticion)
        {
            try
            {
                var venta = await _mediator.Send(new AnularVenta.Ejecuta
                {
                    IdVenta = idVenta,
                    Motivo = peticion.Motivo,
                    CodUsuario = peticion.CodUsuario
                });
                return Ok(venta);
            }
            catch (VentaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Busca una venta por serie y número para cambiarle una prenda: GET api/venta/cambio/buscar?serie=B001&amp;numero=12</summary>
        [HttpGet("cambio/buscar")]
        public async Task<IActionResult> BuscarParaCambio([FromQuery] string? serie, [FromQuery] int numero)
        {
            try
            {
                var venta = await _mediator.Send(new ConsultaVentaParaCambio.Ejecuta { Serie = serie, Numero = numero });
                return venta is null ? NotFound(new { mensaje = "No existe un comprobante con esa serie y número" }) : Ok(venta);
            }
            catch (CambioInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Cambia una línea de la venta por otra prenda de igual o mayor precio (la diferencia entra a la caja abierta).</summary>
        [HttpPost("{idVenta:long}/cambio")]
        public async Task<IActionResult> RegistrarCambio(long idVenta, CambioPeticion peticion)
        {
            try
            {
                return Ok(await _mediator.Send(new RegistrarCambio.Ejecuta
                {
                    IdVenta = idVenta,
                    Item = peticion.Item,
                    Cantidad = peticion.Cantidad,
                    IdProducto = peticion.IdProducto,
                    IdMaterial = peticion.IdMaterial,
                    IdTalla = peticion.IdTalla,
                    PrecioNuevo = peticion.PrecioNuevo,
                    CodTipoPago = peticion.CodTipoPago,
                    Motivo = peticion.Motivo,
                    CodUsuario = peticion.CodUsuario
                }));
            }
            catch (CambioInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Cambios de prenda por fecha: GET api/venta/cambios?desde=2026-10-01&amp;hasta=2026-10-30</summary>
        [HttpGet("cambios")]
        public async Task<IActionResult> Cambios([FromQuery] DateTime desde, [FromQuery] DateTime hasta)
        {
            try
            {
                return Ok(await _mediator.Send(new ConsultaCambios.Ejecuta { Desde = desde, Hasta = hasta }));
            }
            catch (CambioInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Comprobantes por fecha para cambiar prendas: GET api/venta/comprobantes?desde=2026-10-31&amp;hasta=2026-10-31</summary>
        [HttpGet("comprobantes")]
        public async Task<IActionResult> Comprobantes([FromQuery] DateTime desde, [FromQuery] DateTime hasta)
        {
            try
            {
                return Ok(await _mediator.Send(new ConsultaComprobantesCambio.Ejecuta { Desde = desde, Hasta = hasta }));
            }
            catch (CambioInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        public class CambioPeticion
        {
            public int Item { get; set; }
            public int Cantidad { get; set; }
            public string? IdProducto { get; set; }
            public string? IdMaterial { get; set; }
            public string? IdTalla { get; set; }
            public decimal PrecioNuevo { get; set; }
            public string? CodTipoPago { get; set; }
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class AnularVentaPeticion
        {
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }
    }
}
