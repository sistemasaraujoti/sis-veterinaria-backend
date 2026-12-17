using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CajaController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CajaController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>La caja abierta con su resumen, ventas por medio de pago y movimientos (abierta = false si no hay).</summary>
        [HttpGet("actual")]
        public async Task<IActionResult> Actual()
        {
            return Ok(await _mediator.Send(new ConsultaCajaActual.Ejecuta()));
        }

        /// <summary>Abre la caja con el sencillo inicial.</summary>
        [HttpPost("abrir")]
        public async Task<IActionResult> Abrir(AbrirCaja.Ejecuta data)
        {
            try
            {
                return Ok(await _mediator.Send(data));
            }
            catch (CajaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Ingreso o egreso manual en la caja abierta.</summary>
        [HttpPost("movimientos")]
        public async Task<IActionResult> RegistrarMovimiento(RegistrarMovimientoCaja.Ejecuta data)
        {
            try
            {
                return Ok(await _mediator.Send(data));
            }
            catch (CajaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Anula un movimiento (solo mientras su caja sigue abierta).</summary>
        [HttpPost("movimientos/{idMovimiento:long}/anular")]
        public async Task<IActionResult> AnularMovimiento(long idMovimiento, PeticionAnularMovimiento peticion)
        {
            try
            {
                await _mediator.Send(new AnularMovimientoCaja.Ejecuta
                {
                    IdMovimiento = idMovimiento,
                    Motivo = peticion.Motivo,
                    CodUsuario = peticion.CodUsuario
                });
                return NoContent();
            }
            catch (CajaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Corrige el medio de pago de un movimiento (solo mientras su caja sigue abierta).</summary>
        [HttpPost("movimientos/{idMovimiento:long}/medio")]
        public async Task<IActionResult> CambiarMedioMovimiento(long idMovimiento, PeticionCambiarMedio peticion)
        {
            try
            {
                await _mediator.Send(new CambiarMedioMovimientoCaja.Ejecuta
                {
                    IdMovimiento = idMovimiento,
                    CodTipoPago = peticion.CodTipoPago,
                    CodUsuario = peticion.CodUsuario
                });
                return NoContent();
            }
            catch (CajaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Cierra la caja con el efectivo contado (observación obligatoria si hay diferencia).</summary>
        [HttpPost("{idCaja:long}/cerrar")]
        public async Task<IActionResult> Cerrar(long idCaja, PeticionCerrarCaja peticion)
        {
            try
            {
                return Ok(await _mediator.Send(new CerrarCaja.Ejecuta
                {
                    IdCaja = idCaja,
                    EfectivoContado = peticion.EfectivoContado,
                    Observacion = peticion.Observacion,
                    CodUsuario = peticion.CodUsuario
                }));
            }
            catch (CajaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Historial por fecha de apertura: GET api/caja/historial?desde=2026-10-01&amp;hasta=2026-10-28</summary>
        [HttpGet("historial")]
        public async Task<IActionResult> Historial([FromQuery] DateTime desde, [FromQuery] DateTime hasta)
        {
            try
            {
                return Ok(await _mediator.Send(new ConsultaHistorialCajas.Ejecuta { Desde = desde, Hasta = hasta }));
            }
            catch (CajaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Ventas de una caja (abierta o cerrada) por medio de pago: GET api/caja/5/medios</summary>
        [HttpGet("{idCaja:long}/medios")]
        public async Task<IActionResult> VentasPorMedio(long idCaja)
        {
            return Ok(await _mediator.Send(new ConsultaVentasPorMedioCaja.Ejecuta { IdCaja = idCaja }));
        }

        /// <summary>Ingresos y egresos de una caja (abierta o cerrada): GET api/caja/5/movimientos</summary>
        [HttpGet("{idCaja:long}/movimientos")]
        public async Task<IActionResult> Movimientos(long idCaja)
        {
            return Ok(await _mediator.Send(new ConsultaMovimientosCaja.Ejecuta { IdCaja = idCaja }));
        }

        /// <summary>Detalle de una caja (ventas por medio, movimientos y devoluciones): GET api/caja/5/detalle</summary>
        [HttpGet("{idCaja:long}/detalle")]
        public async Task<IActionResult> Detalle(long idCaja)
        {
            return Ok(await _mediator.Send(new ConsultaDetalleCaja.Ejecuta { IdCaja = idCaja }));
        }

        public class PeticionAnularMovimiento
        {
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class PeticionCambiarMedio
        {
            public string? CodTipoPago { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class PeticionCerrarCaja
        {
            public decimal EfectivoContado { get; set; }
            public string? Observacion { get; set; }
            public string? CodUsuario { get; set; }
        }
    }
}
