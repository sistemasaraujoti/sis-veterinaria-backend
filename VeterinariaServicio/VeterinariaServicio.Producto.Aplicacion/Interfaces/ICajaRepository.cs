using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    /// <summary>
    /// Caja única del negocio. Todas las operaciones lanzan CajaInvalidaException (U0015) cuando la base las rechaza.
    /// </summary>
    public interface ICajaRepository
    {
        /// <summary>Abre la caja con el monto inicial (solo puede haber una abierta). Devuelve su id.</summary>
        Task<long> Abrir(decimal montoInicial, string codUsuario);

        /// <summary>La caja abierta con su resumen, ventas por medio de pago y movimientos (Abierta = false si no hay).</summary>
        Task<CajaActualDto> ObtenerActual();

        /// <summary>Ingreso ('I') o egreso ('E') en la caja abierta. Devuelve el id del movimiento.</summary>
        Task<long> RegistrarMovimiento(string tipo, decimal monto, string concepto, string codUsuario, string codTipoPago);

        /// <summary>Corrige el medio de pago de un movimiento vigente (solo mientras su caja sigue abierta).</summary>
        Task CambiarMedioMovimiento(long idMovimiento, string codTipoPago, string codUsuario);

        /// <summary>Anula un movimiento (solo mientras su caja sigue abierta).</summary>
        Task AnularMovimiento(long idMovimiento, string motivo, string codUsuario);

        /// <summary>Cierra la caja con el efectivo contado; si hay diferencia, la observación es obligatoria.</summary>
        Task<CajaCierreDto> Cerrar(long idCaja, decimal efectivoContado, string? observacion, string codUsuario);

        /// <summary>Historial de cajas abiertas entre las fechas (inclusive), la más reciente primero.</summary>
        Task<List<CajaHistorialDto>> Listar(DateTime desde, DateTime hasta);

        /// <summary>Ventas de una caja (abierta o cerrada) agrupadas por medio de pago.</summary>
        Task<List<CajaVentaMedioPagoDto>> ListarVentasPorMedio(long idCaja);

        /// <summary>Ingresos y egresos de una caja (abierta o cerrada), incluidos los anulados.</summary>
        Task<List<CajaMovimientoDto>> ListarMovimientos(long idCaja);

        /// <summary>Ventas por medio de pago, movimientos y devoluciones de una caja (abierta o cerrada).</summary>
        Task<CajaDetalleDto> ObtenerDetalle(long idCaja);
    }
}
