using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IVentaRepository
    {
        /// <summary>
        /// Registra la venta completa (correlativo, cabecera, detalle y salida de stock) en una sola
        /// transacción de la base. Lanza VentaInvalidaException (U0014) o ComprobanteSerieInvalidaException (U0013).
        /// </summary>
        Task<VentaRegistradaDto> Registrar(string codigo, string serie, DateTime fechaEmision, long idCliente,
            string codTipoPago, decimal? montoRecibido, string? observacion, string? codUsuario,
            List<VentaItemDto> items);

        /// <summary>
        /// Anulación interna (no avisa a SUNAT): devuelve el stock y deja el motivo, el usuario y la fecha.
        /// Lanza VentaInvalidaException (U0014) si no se puede anular.
        /// </summary>
        Task<VentaAnuladaDto> Anular(long idVenta, string motivo, string codUsuario);

        /// <summary>
        /// Régimen, categoría del RUS y total de ventas vigentes del mes de <paramref name="fecha"/> (fecha de emisión).
        /// Devuelve Aplica = false si no hay datos de la empresa o no está en el Nuevo RUS; el tope lo pone el caso de uso.
        /// </summary>
        Task<TopeRusDto> ObtenerVentasDelMes(DateTime fecha);
    }
}
