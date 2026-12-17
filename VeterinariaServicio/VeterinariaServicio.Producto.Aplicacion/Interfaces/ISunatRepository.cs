using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface ISunatRepository
    {
        /// <summary>Venta + detalle + emisor. Devuelve null si el idventa no existe o no hay datos de la empresa.</summary>
        Task<ComprobanteSunatDto?> ObtenerComprobante(long idVenta);

        /// <summary>
        /// Boletas (03) emitidas ese día, sin anuladas, más el emisor. Null si no hay datos de la empresa.
        /// <paramref name="idVentas"/> limita a esas ventas; <paramref name="soloPendientes"/> deja solo las que
        /// SUNAT aún no tiene (documento_sunat en P, R o X).
        /// </summary>
        Task<ResumenDiarioDto?> ObtenerResumenDiario(DateTime fechaEmision, IReadOnlyCollection<long>? idVentas = null, bool soloPendientes = false);

        /// <summary>Siguiente correlativo libre del RC de ese día de generación.</summary>
        Task<int> SiguienteCorrelativoResumen(DateTime fechaGeneracion);

        /// <summary>Registra el resumen (estado X hasta que SUNAT entregue ticket) y devuelve su id.</summary>
        Task<long> CrearResumen(ResumenDiarioDto resumen, string nombreArchivo, string xmlFirmado);

        /// <summary>SUNAT entregó el ticket: el resumen pasa a T y sus boletas a T.</summary>
        Task MarcarResumenEnviado(long idResumen, string ticket, IReadOnlyCollection<long> idVentas);

        /// <summary>El envío falló (no hay ticket): se guarda el mensaje; las boletas siguen como estaban.</summary>
        Task MarcarResumenError(long idResumen, string mensaje);

        Task<ResumenSunatDto?> ObtenerResumen(long idResumen);

        /// <summary>Respuesta final de SUNAT: estado E o R en el resumen y en todas sus boletas.</summary>
        Task GuardarResultadoResumen(long idResumen, string estado, string? codigo, string? mensaje, byte[]? cdr);

        /// <summary>XML firmado y CDR guardados de un resumen. Null si el resumen no existe.</summary>
        Task<ArchivosResumenSunatDto?> ObtenerArchivosResumen(long idResumen);

        /// <summary>Boletas y facturas con su estado SUNAT, por fecha de emisión (ambas incluidas), de la más reciente a la más antigua.</summary>
        Task<List<BoletaSunatDto>> ListarBoletas(DateTime desde, DateTime hasta);

        /// <summary>Hash (DigestValue) guardado de la firma del XML de la boleta. Null si aún no se firmó.</summary>
        Task<string?> ObtenerHashBoleta(long idVenta);

        /// <summary>Guarda la firma de la boleta una sola vez (no pisa una ya guardada).</summary>
        Task GuardarFirmaBoleta(long idVenta, string nombreArchivo, string hash, string xmlFirmado);

        /// <summary>Id del resumen en el que se informó la boleta. Null si la venta no está en ningún resumen.</summary>
        Task<long?> ObtenerIdResumenDeBoleta(long idVenta);

        /// <summary>Datos para validar la baja de una boleta. Null si la venta no existe.</summary>
        Task<EstadoBajaDto?> ObtenerEstadoBaja(long idVenta);

        /// <summary>
        /// SUNAT entregó el ticket de una baja: el resumen pasa a T y la boleta queda con baja en proceso
        /// (guarda el motivo y el usuario para devolver el stock cuando SUNAT acepte).
        /// </summary>
        Task MarcarBajaEnviada(long idResumen, string ticket, long idVenta, string motivo, string codUsuario);
    }
}
