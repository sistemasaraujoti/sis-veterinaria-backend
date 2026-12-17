using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Un XML de SUNAT ya armado (sin firmar), en ISO-8859-1.</summary>
    public class XmlSunatGenerado
    {
        public string NombreArchivo { get; set; } = string.Empty;
        public byte[] Contenido { get; set; } = Array.Empty<byte>();
    }

    /// <summary>XML de una boleta (Fase 1: solo para revisarlo; no se envía nada a SUNAT).</summary>
    public class GenerarXmlBoleta
    {
        public class Ejecuta : IRequest<XmlSunatGenerado>
        {
            public long IdVenta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, XmlSunatGenerado>
        {
            private readonly ISunatRepository _repositorio;
            public Manejador(ISunatRepository repositorio) => _repositorio = repositorio;

            public async Task<XmlSunatGenerado> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var c = await _repositorio.ObtenerComprobante(r.IdVenta)
                    ?? throw new SunatInvalidoException("La venta no existe o faltan los datos de la empresa");

                if (c.Codigo == "00")
                {
                    throw new SunatInvalidoException("La nota de venta no se envía a SUNAT");
                }
                if (c.Codigo != "03")
                {
                    throw new SunatInvalidoException("Por ahora solo se genera el XML de boletas (03)");
                }
                if (c.Estado != "E")
                {
                    throw new SunatInvalidoException("El comprobante está anulado");
                }

                return new XmlSunatGenerado
                {
                    NombreArchivo = GeneradorXmlBoleta.NombreArchivo(c) + ".xml",
                    Contenido = GeneradorXmlBoleta.Generar(c)
                };
            }
        }
    }

    /// <summary>XML del Resumen Diario de las boletas de un día (Fase 1: solo para revisarlo).</summary>
    public class GenerarXmlResumen
    {
        // El manual pide enviar los resúmenes en bloques de 500 líneas
        private const int MaximoLineas = 500;

        public class Ejecuta : IRequest<XmlSunatGenerado>
        {
            public DateTime Fecha { get; set; }
            public int Correlativo { get; set; } = 1;
            public IReadOnlyCollection<long>? IdVentas { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, XmlSunatGenerado>
        {
            private readonly ISunatRepository _repositorio;
            public Manejador(ISunatRepository repositorio) => _repositorio = repositorio;

            public async Task<XmlSunatGenerado> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.Correlativo < 1 || r.Correlativo > 99999)
                {
                    throw new SunatInvalidoException("El correlativo del resumen debe estar entre 1 y 99999");
                }

                var resumen = await _repositorio.ObtenerResumenDiario(r.Fecha.Date, r.IdVentas)
                    ?? throw new SunatInvalidoException("Faltan los datos de la empresa");

                if (resumen.Boletas.Count == 0)
                {
                    throw new SunatInvalidoException("No hay boletas emitidas ese día");
                }
                if (resumen.Boletas.Count > MaximoLineas)
                {
                    throw new SunatInvalidoException(
                        $"Hay {resumen.Boletas.Count} boletas ese día: SUNAT admite hasta {MaximoLineas} por resumen (falta dividirlo en bloques)");
                }

                resumen.Correlativo = r.Correlativo;
                return new XmlSunatGenerado
                {
                    NombreArchivo = GeneradorXmlResumen.NombreArchivo(resumen) + ".xml",
                    Contenido = GeneradorXmlResumen.Generar(resumen)
                };
            }
        }
    }
}
