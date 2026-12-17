namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    /// <summary>
    /// Consultas de los reportes (funciones fn_rep_* de Postgres). Cada método devuelve las filas tal como
    /// las entrega la función, en el MISMO orden de columnas que está documentado en el script
    /// (Scripts\reportes-*.sql): el caso de uso decide qué columnas muestra y cómo.
    /// Lanzan ReporteInvalidoException (U0021) si los filtros no son válidos.
    /// </summary>
    public interface IReporteRepository
    {
        // ---- Ventas y utilidad (Scripts\reportes-ventas.sql) ----
        Task<List<object?[]>> VentasPorProducto(DateTime desde, DateTime hasta, string? idCategoria, string? codUsuario);
        Task<List<object?[]>> VentasPorMedioPago(DateTime desde, DateTime hasta);
        Task<List<object?[]>> VentasPorPeriodo(DateTime desde, DateTime hasta, char agrupar);
        Task<List<object?[]>> VentasPorUsuario(DateTime desde, DateTime hasta);
        Task<List<object?[]>> VentasPorCliente(DateTime desde, DateTime hasta);
        Task<List<object?[]>> VentasPorCategoria(DateTime desde, DateTime hasta);
        Task<List<object?[]>> VentasAnuladas(DateTime desde, DateTime hasta);
        Task<List<object?[]>> MargenUtilidad(DateTime desde, DateTime hasta, char nivel);

        // ---- Inventario (Scripts\reportes-inventario.sql) ----
        /// <summary>filtro: T todos, A agotados, B bajos.</summary>
        Task<List<object?[]>> StockBajo(char filtro, string? idCategoria);
        /// <summary>nivel: P producto, T producto, material y talla.</summary>
        Task<List<object?[]>> StockValorizado(char nivel, string? idCategoria);
        Task<List<object?[]>> SinMovimiento(int dias, DateTime hoy);
        Task<List<object?[]>> MovimientosPorOrigen(DateTime desde, DateTime hasta);
        Task<List<object?[]>> Kardex(string idProducto, DateTime desde, DateTime hasta, string? idMaterial, string? idTalla);

        // ---- Caja (Scripts\reportes-caja.sql) ----
        Task<List<object?[]>> CajaCierres(DateTime desde, DateTime hasta, string? codUsuario, bool soloDiferencias);
        Task<List<object?[]>> CajaPorMedio(DateTime desde, DateTime hasta);
        /// <summary>tipo: I ingresos, E egresos, null ambos. codTipoPago: código de tipo_pago o null.</summary>
        Task<List<object?[]>> CajaMovimientos(DateTime desde, DateTime hasta, char? tipo, string? codTipoPago);

        // ---- Caja, segunda tanda (Scripts\reportes-caja-2.sql) ----
        Task<List<object?[]>> CajaMensual(DateTime desde, DateTime hasta);
        /// <summary>Detalle de UNA caja (sin fechas). Lanza ReporteInvalidoException si la caja no existe.</summary>
        Task<List<object?[]>> CajaDetalle(long idCaja);
        Task<List<object?[]>> CambiosPrenda(DateTime desde, DateTime hasta);

        // ---- Auxiliares para el texto de los filtros y del PDF ----
        /// <summary>Descripción del producto, o null si no existe.</summary>
        Task<string?> NombreProducto(string idProducto);

        /// <summary>Descripción de la categoría, o null si no existe.</summary>
        Task<string?> NombreCategoria(string idCategoria);

        /// <summary>"Nombre Apellido" del usuario (si no existe, el mismo DNI).</summary>
        Task<string> NombreUsuario(string dni);
    }
}
