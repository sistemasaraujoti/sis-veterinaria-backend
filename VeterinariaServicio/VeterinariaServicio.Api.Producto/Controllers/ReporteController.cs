using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    /// <summary>
    /// Reportes del menú J01. Un solo endpoint: el nombre del reporte va en la ruta y el formato en la consulta.
    /// Por el Gateway: GET /api/reportes/{nombre}?desde=&amp;hasta=&amp;formato=json|xlsx|pdf
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class ReporteController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ReporteController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Nombres: ventas-por-producto, ventas-por-medio-pago, ventas-por-periodo, ventas-por-usuario, ventas-por-cliente,
        /// ventas-por-categoria, ventas-anuladas, margen-utilidad. Filtros opcionales según el reporte:
        /// idCategoria y codUsuario (ventas-por-producto), agrupar D|M (ventas-por-periodo), nivel P|T (margen-utilidad).
        /// Inventario: stock-bajo (filtro T|A|B, idCategoria), stock-valorizado (nivel P|T, idCategoria; sin fechas),
        /// sin-movimiento (dias 1-3650; sin fechas), movimientos-por-origen, kardex (idProducto obligatorio; idMaterial, idTalla).
        /// Caja: caja-cierres (codUsuario, soloDiferencias), caja-por-medio, caja-movimientos (tipo I|E, codTipoPago),
        /// caja-mensual, caja-detalle (idCaja obligatorio; sin fechas), cambios-prenda.
        /// formato: json (por defecto, para la pantalla), xlsx o pdf (descarga). emitidoPor = DNI de quien descarga (PDF).
        /// </summary>
        [HttpGet("{nombre}")]
        public async Task<IActionResult> Obtener(
            string nombre,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] string? idCategoria,
            [FromQuery] string? codUsuario,
            [FromQuery] string? agrupar,
            [FromQuery] string? nivel,
            [FromQuery] string? filtro,
            [FromQuery] int? dias,
            [FromQuery] string? idProducto,
            [FromQuery] string? idMaterial,
            [FromQuery] string? idTalla,
            [FromQuery] bool? soloDiferencias,
            [FromQuery] string? tipo,
            [FromQuery] string? codTipoPago,
            [FromQuery] long? idCaja,
            [FromQuery] string? formato,
            [FromQuery] string? emitidoPor)
        {
            var consulta = new ConsultaReporte.Ejecuta
            {
                Nombre = nombre,
                Desde = desde,
                Hasta = hasta,
                IdCategoria = idCategoria,
                CodUsuario = codUsuario,
                Agrupar = agrupar,
                Nivel = nivel,
                Filtro = filtro,
                Dias = dias,
                IdProducto = idProducto,
                IdMaterial = idMaterial,
                IdTalla = idTalla,
                SoloDiferencias = soloDiferencias ?? false,
                Tipo = tipo,
                CodTipoPago = codTipoPago,
                IdCaja = idCaja
            };

            try
            {
                if (string.IsNullOrWhiteSpace(formato) || formato.Equals("json", StringComparison.OrdinalIgnoreCase))
                {
                    return Ok(await _mediator.Send(consulta));
                }

                var archivo = await _mediator.Send(new ExportarReporte.Ejecuta
                {
                    Consulta = consulta,
                    Formato = formato,
                    EmitidoPor = emitidoPor
                });
                return File(archivo.Contenido, archivo.TipoContenido, archivo.NombreArchivo);
            }
            catch (ReporteNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (ReporteInvalidoException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
