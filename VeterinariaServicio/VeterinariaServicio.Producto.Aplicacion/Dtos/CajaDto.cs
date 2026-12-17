namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Totales de una caja. Efectivo esperado = inicial + ventas en efectivo + ingresos - egresos.</summary>
    public class CajaResumenDto
    {
        public long IdCaja { get; set; }
        /// <summary>A abierta, C cerrada.</summary>
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaApertura { get; set; }
        public string UsuarioApertura { get; set; } = string.Empty;
        public decimal MontoInicial { get; set; }
        public decimal VentasEfectivo { get; set; }
        public decimal TotalVentas { get; set; }
        public long CantidadVentas { get; set; }
        public decimal Ingresos { get; set; }
        public decimal Egresos { get; set; }
        public decimal EfectivoEsperado { get; set; }
        /// <summary>Ventas anuladas después del cierre (solo en cajas cerradas; el cierre no se corrige).</summary>
        public long AnuladasCantidad { get; set; }
        public decimal AnuladasMonto { get; set; }
        /// <summary>Ventas de la caja anuladas dentro de la misma caja (devolución de dinero + anulación).</summary>
        public long DevolucionesCantidad { get; set; }
        public decimal DevolucionesMonto { get; set; }
        public decimal DevolucionesEfectivo { get; set; }
        /// <summary>Diferencias cobradas por cambios de prenda (ya incluidas en las ventas y en el efectivo esperado).</summary>
        public long CambiosCantidad { get; set; }
        public decimal CambiosMonto { get; set; }
        /// <summary>Ingresos y egresos manuales en medios digitales (no están en el cajón: no afectan el efectivo esperado).
        /// Ingresos y Egresos de arriba son solo en efectivo.</summary>
        public decimal IngresosDigital { get; set; }
        public decimal EgresosDigital { get; set; }
    }

    /// <summary>Por medio de pago: ventas (cantidad y total) más los ingresos y egresos manuales vigentes.</summary>
    public class CajaVentaMedioPagoDto
    {
        public string CodTipoPago { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public long Cantidad { get; set; }
        public decimal Total { get; set; }
        public decimal Ingresos { get; set; }
        public decimal Egresos { get; set; }
    }

    public class CajaMovimientoDto
    {
        public long IdMovimiento { get; set; }
        /// <summary>I ingreso, E egreso.</summary>
        public string Tipo { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string Concepto { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string CodUsuario { get; set; } = string.Empty;
        /// <summary>E vigente, A anulado.</summary>
        public string Estado { get; set; } = string.Empty;
        public string? MotivoAnulacion { get; set; }
        /// <summary>Medio de pago del movimiento (01 efectivo, 02 yape, ...).</summary>
        public string CodTipoPago { get; set; } = "01";
        public string MedioDescripcion { get; set; } = string.Empty;
        /// <summary>true si el medio se cambió después de registrarlo.</summary>
        public bool MedioCorregido { get; set; }
    }

    /// <summary>La caja abierta con todo lo que muestra la pantalla; Abierta = false si no hay ninguna.</summary>
    public class CajaActualDto
    {
        public bool Abierta { get; set; }
        public CajaResumenDto? Resumen { get; set; }
        public List<CajaVentaMedioPagoDto> VentasPorMedio { get; set; } = new();
        public List<CajaMovimientoDto> Movimientos { get; set; } = new();
        public List<CajaDevolucionDto> Devoluciones { get; set; } = new();
    }

    /// <summary>Venta de la caja que se anuló: dentro de la caja es una devolución; después del cierre, una observación.</summary>
    public class CajaDevolucionDto
    {
        public long IdVenta { get; set; }
        public string Comprobante { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public string CodTipoPago { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaAnulacion { get; set; }
        public string? UsuarioAnulacion { get; set; }
        public string? MotivoAnulacion { get; set; }
        /// <summary>true = se anuló después de cerrar la caja (el cierre no se corrigió).</summary>
        public bool DespuesCierre { get; set; }
    }

    /// <summary>Detalle de una caja (abierta o cerrada) para el historial.</summary>
    public class CajaDetalleDto
    {
        public List<CajaVentaMedioPagoDto> VentasPorMedio { get; set; } = new();
        public List<CajaMovimientoDto> Movimientos { get; set; } = new();
        public List<CajaDevolucionDto> Devoluciones { get; set; } = new();
    }

    public class CajaAbiertaDto
    {
        public long IdCaja { get; set; }
    }

    public class CajaMovimientoRegistradoDto
    {
        public long IdMovimiento { get; set; }
    }

    /// <summary>Foto del cierre: lo que el sistema esperaba, lo contado y la diferencia (contado - esperado).</summary>
    public class CajaCierreDto
    {
        public decimal EfectivoEsperado { get; set; }
        public decimal EfectivoContado { get; set; }
        public decimal Diferencia { get; set; }
    }

    /// <summary>Fila del historial de cajas.</summary>
    public class CajaHistorialDto
    {
        public long IdCaja { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaApertura { get; set; }
        public string UsuarioApertura { get; set; } = string.Empty;
        public decimal MontoInicial { get; set; }
        public DateTime? FechaCierre { get; set; }
        public string? UsuarioCierre { get; set; }
        public decimal TotalVentas { get; set; }
        public decimal VentasEfectivo { get; set; }
        public decimal Ingresos { get; set; }
        public decimal Egresos { get; set; }
        public decimal EfectivoEsperado { get; set; }
        public decimal? EfectivoContado { get; set; }
        public decimal? Diferencia { get; set; }
        public string? ObservacionCierre { get; set; }
        public long AnuladasCantidad { get; set; }
        public decimal AnuladasMonto { get; set; }
        public long DevolucionesCantidad { get; set; }
        public decimal DevolucionesMonto { get; set; }
    }
}
