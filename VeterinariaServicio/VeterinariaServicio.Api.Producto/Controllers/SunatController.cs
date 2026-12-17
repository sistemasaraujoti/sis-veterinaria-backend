using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    /// <summary>SUNAT (ambiente beta): XML de revisión (sin firmar) y envío/consulta del Resumen Diario de boletas.</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class SunatController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SunatController(IMediator mediator)
        {
            _mediator = mediator;
        }

        private FileContentResult Xml(XmlSunatGenerado r)
        {
            Response.Headers["X-Nombre-Archivo"] = r.NombreArchivo;
            return File(r.Contenido, "application/xml; charset=ISO-8859-1");
        }

        /// <summary>Boletas con su estado SUNAT: GET api/sunat/boletas?desde=2026-10-01&amp;hasta=2026-10-31</summary>
        [HttpGet("boletas")]
        public async Task<IActionResult> Boletas([FromQuery] DateTime desde, [FromQuery] DateTime hasta)
        {
            try
            {
                return Ok(await _mediator.Send(new ListarBoletasSunat.Ejecuta { Desde = desde, Hasta = hasta }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Datos de la boleta impresa (con QR y hash): GET api/sunat/boleta/{idVenta}/impresion</summary>
        [HttpGet("boleta/{idVenta:long}/impresion")]
        public async Task<IActionResult> Impresion(long idVenta)
        {
            try
            {
                return Ok(await _mediator.Send(new ObtenerImpresionBoleta.Ejecuta { IdVenta = idVenta }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>XML de una boleta: GET api/sunat/boleta/{idVenta}/xml</summary>
        [HttpGet("boleta/{idVenta:long}/xml")]
        public async Task<IActionResult> Boleta(long idVenta)
        {
            try
            {
                return Xml(await _mediator.Send(new GenerarXmlBoleta.Ejecuta { IdVenta = idVenta }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>XML del Resumen Diario de un día: GET api/sunat/resumen/2026-10-23/xml?correlativo=1</summary>
        [HttpGet("resumen/{fecha:datetime}/xml")]
        public async Task<IActionResult> Resumen(DateTime fecha, [FromQuery] int correlativo = 1, [FromQuery] long[]? idVentas = null)
        {
            try
            {
                return Xml(await _mediator.Send(new GenerarXmlResumen.Ejecuta { Fecha = fecha, Correlativo = correlativo, IdVentas = idVentas }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Firma y envía a SUNAT (beta) el resumen de las boletas pendientes de ese día:
        /// POST api/sunat/resumen/2026-10-23/enviar  (opcional: ?idVentas=3&amp;idVentas=4)
        /// </summary>
        [HttpPost("resumen/{fecha:datetime}/enviar")]
        public async Task<IActionResult> EnviarResumen(DateTime fecha, [FromQuery] long[]? idVentas = null)
        {
            try
            {
                return Ok(await _mediator.Send(new EnviarResumenSunat.Ejecuta { Fecha = fecha, IdVentas = idVentas }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Da de baja ante SUNAT una boleta ya aceptada: POST api/sunat/boleta/{idVenta}/baja con {motivo, codUsuario}.
        /// La venta se anula (y vuelve el stock) cuando SUNAT acepte la baja al consultar el ticket.
        /// </summary>
        [HttpPost("boleta/{idVenta:long}/baja")]
        public async Task<IActionResult> BajaBoleta(long idVenta, BajaBoletaPeticion peticion)
        {
            try
            {
                return Ok(await _mediator.Send(new DarBajaBoletaSunat.Ejecuta
                {
                    IdVenta = idVenta,
                    Motivo = peticion.Motivo,
                    CodUsuario = peticion.CodUsuario
                }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        public class BajaBoletaPeticion
        {
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }

        /// <summary>Pregunta a SUNAT por el ticket y guarda el CDR: POST api/sunat/resumen/{idResumen}/consultar</summary>
        [HttpPost("resumen/{idResumen:long}/consultar")]
        public async Task<IActionResult> ConsultarResumen(long idResumen)
        {
            try
            {
                return Ok(await _mediator.Send(new ConsultarResumenSunat.Ejecuta { IdResumen = idResumen }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        private FileContentResult Zip(XmlSunatGenerado r)
        {
            Response.Headers["X-Nombre-Archivo"] = r.NombreArchivo;
            return File(r.Contenido, "application/zip", r.NombreArchivo);
        }

        /// <summary>XML firmado tal como se envió: GET api/sunat/resumen/{idResumen}/xml</summary>
        [HttpGet("resumen/{idResumen:long}/xml")]
        public async Task<IActionResult> XmlResumen(long idResumen)
        {
            try
            {
                var r = await _mediator.Send(new DescargarXmlResumenSunat.Ejecuta { IdResumen = idResumen });
                Response.Headers["X-Nombre-Archivo"] = r.NombreArchivo;
                return File(r.Contenido, "application/xml; charset=ISO-8859-1", r.NombreArchivo);
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>CDR (ZIP) de un resumen: GET api/sunat/resumen/{idResumen}/cdr</summary>
        [HttpGet("resumen/{idResumen:long}/cdr")]
        public async Task<IActionResult> CdrResumen(long idResumen)
        {
            try
            {
                return Zip(await _mediator.Send(new DescargarCdrSunat.Ejecuta { IdResumen = idResumen }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>CDR del resumen en que se informó la boleta: GET api/sunat/boleta/{idVenta}/cdr</summary>
        [HttpGet("boleta/{idVenta:long}/cdr")]
        public async Task<IActionResult> CdrBoleta(long idVenta)
        {
            try
            {
                return Zip(await _mediator.Send(new DescargarCdrSunat.Ejecuta { IdVenta = idVenta }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>Estado guardado de un resumen (no consulta a SUNAT): GET api/sunat/resumen/{idResumen}</summary>
        [HttpGet("resumen/{idResumen:long}")]
        public async Task<IActionResult> ObtenerResumen(long idResumen)
        {
            try
            {
                return Ok(await _mediator.Send(new ObtenerResumenSunat.Ejecuta { IdResumen = idResumen }));
            }
            catch (SunatInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
