using System.Globalization;
using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Genera el archivo (Excel o PDF) de un reporte. Usa el mismo <see cref="ConsultaReporte"/> que la pantalla,
    /// así que lo que se descarga es exactamente lo que se ve.
    /// </summary>
    public class ExportarReporte
    {
        public class Ejecuta : IRequest<ArchivoReporte>
        {
            public ConsultaReporte.Ejecuta Consulta { get; set; } = new();

            /// <summary>"xlsx" o "pdf".</summary>
            public string Formato { get; set; } = "xlsx";

            /// <summary>DNI de quien descarga (sale como "Emitido por" en el PDF).</summary>
            public string? EmitidoPor { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, ArchivoReporte>
        {
            private readonly IMediator _mediator;
            private readonly IEmpresaRepository _empresa;
            private readonly IReporteRepository _reportes;

            public Manejador(IMediator mediator, IEmpresaRepository empresa, IReporteRepository reportes)
            {
                _mediator = mediator;
                _empresa = empresa;
                _reportes = reportes;
            }

            public async Task<ArchivoReporte> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var formato = (r.Formato ?? string.Empty).Trim().ToLowerInvariant();
                if (formato != "xlsx" && formato != "pdf")
                {
                    throw new ReporteInvalidoException("Formato no válido: use xlsx o pdf");
                }

                var tabla = await _mediator.Send(r.Consulta, cancellationToken);
                var nombreBase = NombreArchivo(tabla.Nombre, r.Consulta);

                if (formato == "xlsx")
                {
                    return new ArchivoReporte(ReporteExcel.Generar(tabla), ReporteExcel.TipoContenido, nombreBase + ".xlsx");
                }

                var empresa = await _empresa.Obtener();
                byte[]? logo = null;
                if (empresa?.TieneLogo == true)
                {
                    logo = (await _empresa.ObtenerLogo())?.Logo;
                }

                var encabezado = new EncabezadoReporte(
                    string.IsNullOrWhiteSpace(empresa?.NombreComercial) ? empresa?.RazonSocial ?? "Empresa" : empresa!.NombreComercial!,
                    empresa?.Ruc ?? string.Empty,
                    empresa?.Direccion ?? string.Empty,
                    logo);

                var emitidoPor = string.IsNullOrWhiteSpace(r.EmitidoPor) ? "-" : await _reportes.NombreUsuario(r.EmitidoPor.Trim());
                return new ArchivoReporte(ReportePdf.Generar(tabla, encabezado, emitidoPor), ReportePdf.TipoContenido, nombreBase + ".pdf");
            }

            private static string NombreArchivo(string nombre, ConsultaReporte.Ejecuta c)
            {
                var inv = CultureInfo.InvariantCulture;
                if (nombre == "caja-detalle" && c.IdCaja is not null)
                {
                    return $"{nombre}_{c.IdCaja}";
                }
                if (c.Desde is null || c.Hasta is null)
                {
                    // Reportes de stock (foto de hoy): sin rango, el archivo lleva la fecha de emisión.
                    return $"{nombre}_{DateTime.UtcNow.AddHours(-5).ToString("yyyyMMdd", inv)}";
                }
                return $"{nombre}_{c.Desde.Value:yyyyMMdd}_{c.Hasta.Value:yyyyMMdd}";
            }
        }
    }
}
