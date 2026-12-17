namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Línea de la venta. El precio es el unitario con IGV incluido.</summary>
    public class VentaItemDto
    {
        public string IdProducto { get; set; } = string.Empty;
        public string IdMaterial { get; set; } = string.Empty;
        public string IdTalla { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal Precio { get; set; }
    }

    /// <summary>Venta registrada: número del comprobante, total y vuelto.</summary>
    public class VentaRegistradaDto
    {
        public long IdVenta { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public int Numero { get; set; }
        public decimal Total { get; set; }
        public decimal? Vuelto { get; set; }
    }

    /// <summary>
    /// Ventas del mes frente al tope mensual del Nuevo RUS. Solo es un aviso: no bloquea ventas.
    /// </summary>
    public class TopeRusDto
    {
        /// <summary>true si la empresa está en el Nuevo RUS (si no, no hay tope que avisar).</summary>
        public bool Aplica { get; set; }
        public int Categoria { get; set; }
        /// <summary>Tope mensual en soles de la categoría.</summary>
        public decimal Tope { get; set; }
        /// <summary>Suma de las ventas vigentes (no anuladas) del mes.</summary>
        public decimal Acumulado { get; set; }
        /// <summary>AAAA-MM</summary>
        public string Mes { get; set; } = string.Empty;
    }

    /// <summary>Venta anulada: el comprobante afectado.</summary>
    public class VentaAnuladaDto
    {
        public long IdVenta { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public int Numero { get; set; }
        public decimal Total { get; set; }
    }
}
