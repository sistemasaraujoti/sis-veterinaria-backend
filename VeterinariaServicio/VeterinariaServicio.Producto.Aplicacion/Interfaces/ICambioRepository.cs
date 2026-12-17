using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    /// <summary>
    /// Cambio de prenda: una línea de una venta se cambia por otra prenda de igual o mayor precio (la diferencia
    /// entra a la caja abierta). Lanza CambioInvalidoException (U0016) cuando la base lo rechaza.
    /// </summary>
    public interface ICambioRepository
    {
        /// <summary>La venta (por serie y número) con sus líneas y si todavía admite cambios; null si no existe.</summary>
        Task<CambioVentaDto?> BuscarVenta(string serie, int numero);

        /// <summary>Registra el cambio: mueve el stock y deja la diferencia (si hay) en la caja abierta.</summary>
        Task<CambioRegistradoDto> Registrar(long idVenta, int item, int cantidad, string idProducto, string idMaterial,
            string idTalla, decimal precioNuevo, string? codTipoPago, string motivo, string codUsuario);

        /// <summary>Cambios hechos entre las fechas (inclusive), el más reciente primero.</summary>
        Task<List<CambioListadoDto>> Listar(DateTime desde, DateTime hasta);

        /// <summary>Comprobantes emitidos entre las fechas (inclusive), con su plazo de cambio; el filtro lo hace la base.</summary>
        Task<List<CambioComprobanteDto>> ListarComprobantes(DateTime desde, DateTime hasta);
    }
}
