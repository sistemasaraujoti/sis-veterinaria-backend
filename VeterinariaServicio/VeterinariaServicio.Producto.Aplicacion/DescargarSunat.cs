using System.Text;
using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>XML firmado de un resumen, tal como se envió a SUNAT (mismos bytes: ISO-8859-1).</summary>
    public class DescargarXmlResumenSunat
    {
        public class Ejecuta : IRequest<XmlSunatGenerado>
        {
            public long IdResumen { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, XmlSunatGenerado>
        {
            private readonly ISunatRepository _repositorio;
            public Manejador(ISunatRepository repositorio) => _repositorio = repositorio;

            public async Task<XmlSunatGenerado> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var archivos = await _repositorio.ObtenerArchivosResumen(r.IdResumen)
                    ?? throw new SunatInvalidoException("El resumen no existe");

                if (string.IsNullOrEmpty(archivos.XmlFirmado))
                {
                    throw new SunatInvalidoException("El resumen no tiene XML guardado");
                }

                return new XmlSunatGenerado
                {
                    NombreArchivo = archivos.NombreArchivo + ".xml",
                    // El texto se guardó con Latin1 (un carácter por byte): se devuelve exactamente lo firmado.
                    Contenido = Encoding.Latin1.GetBytes(archivos.XmlFirmado)
                };
            }
        }
    }

    /// <summary>CDR (constancia de SUNAT, ZIP) de un resumen, pedido por el resumen o por una de sus boletas.</summary>
    public class DescargarCdrSunat
    {
        public class Ejecuta : IRequest<XmlSunatGenerado>
        {
            public long? IdResumen { get; set; }
            public long? IdVenta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, XmlSunatGenerado>
        {
            private readonly ISunatRepository _repositorio;
            public Manejador(ISunatRepository repositorio) => _repositorio = repositorio;

            public async Task<XmlSunatGenerado> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var idResumen = r.IdResumen;
                if (idResumen is null)
                {
                    idResumen = await _repositorio.ObtenerIdResumenDeBoleta(r.IdVenta ?? 0)
                        ?? throw new SunatInvalidoException("La boleta todavía no se incluyó en ningún resumen enviado a SUNAT");
                }

                var archivos = await _repositorio.ObtenerArchivosResumen(idResumen.Value)
                    ?? throw new SunatInvalidoException("El resumen no existe");

                if (archivos.Cdr is not { Length: > 0 })
                {
                    throw new SunatInvalidoException(archivos.Estado == "T"
                        ? "El resumen aún no tiene respuesta de SUNAT; consúltalo primero"
                        : "El resumen no tiene CDR (SUNAT no llegó a responder)");
                }

                return new XmlSunatGenerado
                {
                    NombreArchivo = "R-" + archivos.NombreArchivo + ".zip",
                    Contenido = archivos.Cdr
                };
            }
        }
    }
}
